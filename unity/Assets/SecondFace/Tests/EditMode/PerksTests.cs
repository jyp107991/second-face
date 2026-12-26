using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core;
using SecondFace.Core.Combat;
using SecondFace.Core.Content;
using SecondFace.Core.Dialogue;
using SecondFace.Core.Inventory;
using SecondFace.Core.Quest;
using SecondFace.Core.Scene;
using SecondFace.Core.State;
using SecondFace.Core.Stats;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>
    /// Every perk does what its description says: each rule with the perk against the same rule without it. The last tests
    /// read the sources and the content, so that no perk can be granted again that nothing asks for.
    /// </summary>
    public class PerksTests
    {
        [SetUp] public void Load() => ContentFixture.Db();
        [TearDown] public void Clean() { var g = States.NewGame("shale", 1, 1); Jobs.Register(g); Ruins.Register(g); Arena.Forget("w_smoke_t", "w_flash_t"); }

        private static readonly string[] None = Array.Empty<string>();

        private static CharacterSheet With(CharacterSheet s, params string[] perks)
        {
            foreach (var p in perks) { Assert.That(Registry.Perks.ContainsKey(p), Is.True, p); s.Perks[p] = 1; }
            return s;
        }

        private static GameState Game(params string[] perks)
        {
            var g = States.NewGame("shale", 0, 0);
            g.Pc.Sheet = With(Sheet.Empty(), perks);
            g.Pc.Inventory = Inv.Empty();
            return g;
        }

        private static void Give(GameState g, params (string Item, int Count)[] things) { foreach (var (item, n) in things) Inv.AddItem(g.Pc.Inventory, Inv.MakeItem(item, n)); }
        private static int Has(GameState g, string item) => Inv.CountItem(g.Pc.Inventory, item);
        private static UseResult Use(GameState g, string item) => Inv.UseConsumable(g.Pc.Inventory, g.Pc.Inventory.Items.FindIndex(i => i.Def == item), g.Pc.Sheet, (int)g.Minutes, () => 1);

        [Test]
        public void GunslingersPistolsCostOneLess()
        {
            int Ap(string weapon, params string[] perks) { var u = Arena.Unit("x", 1, 1, false, weapon); With(u.C.Sheet, perks); return CombatRules.AttackAp(u.C); }
            Assert.That(Ap("w_pistol9", "gunslinger"), Is.EqualTo(Ap("w_pistol9") - 1));
            Assert.That(Ap("w_carbine556", "gunslinger"), Is.EqualTo(Ap("w_carbine556")), "a rifle as ever");
        }

        // ---- food, chems, wounds ----------------------------------------------------------------------------------------------

        [Test]
        public void IronStomachAndRadEater()
        {
            int Rads(int resist, params string[] perks)
            {
                var g = Game(perks);
                g.Pc.Sheet.Effects.Add(new ActiveEffect { Id = "t", Name = "t", Mods = new List<Modifier> { new("derived:radResist", resist - 10) } });   // (Grit 5 resists 10)
                Give(g, ("c_dirtywater", 10));
                for (var i = 0; i < 10; i++) Use(g, "c_dirtywater");
                return g.Pc.Sheet.Rads;
            }
            Assert.That(Rads(0), Is.EqualTo(100), "ten wells' water");
            Assert.That(Rads(0, "iron_stomach"), Is.EqualTo(0));
            Assert.That(Rads(-25, "rad_eater"), Is.EqualTo(50), "half the dose");
            Assert.That(Rads(20), Is.EqualTo(80), "resistance takes its share of a dose");
            Assert.That(Rads(0, "rad_eater"), Is.LessThan(50), "and the perk's own 25 comes on top of the half");
            Assert.That(Inv.Dose(With(Sheet.Empty(), "iron_stomach"), 100), Is.EqualTo(Inv.Dose(Sheet.Empty(), 100)), "a hot place is not food");
            Assert.That(Inv.Dose(With(Sheet.Empty(), "rad_eater"), -150), Is.EqualTo(-150), "a purge is whole");
        }

        [Test]
        public void ChemistsChemsLastTwiceAsLong()
        {
            int Until(string chem, string effect, params string[] perks) { var g = Game(perks); Give(g, (chem, 1)); Use(g, chem); return g.Pc.Sheet.Effects.Find(e => e.Id == effect).Until.Value - (int)g.Minutes; }
            Assert.That(Until("c_kick", "kick"), Is.EqualTo(60));
            Assert.That(Until("c_kick", "kick", "chemist"), Is.EqualTo(120));
            Assert.That(Until("c_iodine", "iodine", "chemist"), Is.EqualTo(720));
            Assert.That(Until("c_radflush", "flush_weak", "chemist"), Is.EqualTo(Until("c_radflush", "flush_weak")), "the bad of one lasts no longer");
        }

        [Test]
        public void WhatIsMadeAtACampNeverPaysForItself()
        {
            foreach (var r in Craft.Recipes)
            {
                Assert.That(Items.Has(r.Item) && r.Needs.All(n => Items.Has(n.Item)), Is.True, r.Item);
                var dearest = new PriceContext { Barter = 100, Standing = 100, SellMul = 1.1, Haggle = 0.1 };
                var cheapest = new PriceContext { Barter = 100, Standing = 100, BuyMul = 0.9, FactionMul = 0.8, Markup = 1.05, Haggle = 0.1 };
                var costs = r.Needs.Sum(n => n.Count * Barter.BuyPrice(Items.Def(n.Item).Value, cheapest));
                var fetches = r.Count * Barter.SellPrice(Items.Def(r.Item).Value, dearest);
                TestContext.WriteLine($"{r.Item} x{r.Count}: costs {costs} at the least, fetches {fetches} at the most");
                Assert.That(fetches, Is.LessThanOrEqualTo(costs), r.Item);
            }
        }

        [TestCase("handloader", "handload", "a_38")]
        [TestCase("chemist", "brew", "c_kick")]
        public void MadeByTheFire(string perk, string flag, string item)
        {
            foreach (var knows in new[] { false, true })
            {
                var g = Game(knows ? new[] { perk } : None);
                var r = Craft.Recipes.Single(x => x.Item == item);
                foreach (var n in r.Needs) Give(g, n);
                Assert.That(Craft.Known(g, flag).Count > 0, Is.EqualTo(knows));
                var at = g.Minutes;
                Assert.That(Craft.Make(g, r), Is.EqualTo(knows));
                Assert.That(Has(g, item), Is.EqualTo(knows ? r.Count : 0));
                Assert.That(g.Minutes - at, Is.EqualTo(knows ? r.Minutes : 0));
                if (!knows) continue;
                Assert.That(r.Needs.All(n => Has(g, n.Item) == 0), Is.True, "used up");
                Assert.That(Craft.Make(g, r), Is.False, "nothing left to make it of");
            }
            var brass = Game("handloader");
            Give(brass, ("j_powder", 1), ("j_scrap", 1), ("j_casings", 12));
            Assert.That(Craft.Make(brass, Craft.Recipes[0]), Is.True, "spent casings stand in for scrap");
            Assert.That((Has(brass, "j_scrap"), Has(brass, "j_casings")), Is.EqualTo((0, 2)));
        }

        [Test]
        public void SparesAreStrippedForParts()
        {
            List<(string Item, int Count)> Strip(string item, double cond, params string[] perks)
            {
                var g = Game(perks);
                Give(g, (item, 1));
                g.Pc.Inventory.Items[0].Cond = cond;
                return Craft.Strip(g, 0);
            }
            Assert.That(Strip("w_revolver38", 1), Is.Null);
            Assert.That(Strip("w_revolver38", 1, "salvager_perk").Any(p => p.Item == "t_repair"), Is.True, "a good one gives a repair kit");
            Assert.That(Strip("w_revolver38", 0.3, "salvager_perk").Select(p => p.Item), Is.EqualTo(new[] { "j_scrap" }), "a wreck only scrap");
            Assert.That(Strip("w_arc_pistol", 1, "salvager_perk").Any(p => p.Item == "a_cell"), Is.True);
            // never worth more than the piece would fetch from the same merchant
            foreach (var d in Registry.Items.Values.Where(d => (d.Weapon != null || d.Armor != null) && Inv.MakeItem(d.Id).Cond != null))
                Assert.That(Craft.PartsOf(Inv.MakeItem(d.Id)).Sum(p => p.Count * Items.Def(p.Item).Value), Is.LessThanOrEqualTo(Math.Max(d.Value, 12)), d.Id);
            var worn = Game("salvager_perk");
            Give(worn, ("w_revolver38", 1), ("c_water", 1));
            Inv.Equip(worn.Pc.Inventory, 0);
            Assert.That(Craft.Spare(worn), Is.Empty, "not what is in the hand, nor a bottle");
        }

        [Test]
        public void FieldMedicSetsLimbsWithoutAKit()
        {
            GameState Broken(params string[] perks) { var g = Game(perks); g.Pc.Sheet.Crippled["armL"] = true; g.Pc.Sheet.Crippled["legR"] = true; Give(g, ("c_bandage", 1)); return g; }
            var plain = Broken(); var medic = Broken("field_medic");
            Use(plain, "c_bandage"); Use(medic, "c_bandage");
            Assert.That((plain.Pc.Sheet.Crippled.Count, medic.Pc.Sheet.Crippled.Count), Is.EqualTo((2, 1)), "a dressing does for one");
            Assert.That(Camp.SetLimbs(plain), Is.False);
            Assert.That(Camp.SetLimbs(medic), Is.True);
            Assert.That(medic.Pc.Sheet.Crippled, Is.Empty);
            Assert.That(Camp.SetLimbs(medic), Is.False, "nobody needs it");
        }

        // ---- the road and the camp --------------------------------------------------------------------------------------------

        [Test]
        public void ForagersCampAndTravelOnTheLand()
        {
            Rested Night(GameState g) { g.Pc.Sheet.Hp = 3; return Camp.Rest(g, 8); }
            var plain = Game(); var forager = Game("forager");
            Give(forager, ("c_water", 1), ("c_jerky", 1));
            var a = Night(plain); var b = Night(forager);
            Assert.That(a.Water || a.Food, Is.False);
            Assert.That(b.Water && b.Food, Is.True);
            Assert.That(b.Healed, Is.GreaterThan(a.Healed));
            Assert.That((Has(forager, "c_water"), Has(forager, "c_jerky")), Is.EqualTo((1, 1)), "nothing leaves the pack");

            int Found(params string[] perks)
            {
                var g = Game(perks);
                var trip = Journey.Plan(g, Registry.WorldMap, "shale", "ninebridge", 8);
                var r = Journey.Go(g, Registry.WorldMap, "ninebridge", trip, new Rng(3), null, true);
                Assert.That(r.Foraged.Values.Sum(), Is.EqualTo(Has(g, "c_water") + Has(g, "c_fruit")));
                return r.Foraged.Values.Sum();
            }
            Assert.That(Found(), Is.EqualTo(0));
            Assert.That(Found("forager"), Is.InRange(1, 12));
        }

        [Test]
        public void PathfindersAreQuickerAndSeeWhoWaits()
        {
            Trip Way(params string[] perks) => Journey.Plan(Game(perks), Registry.WorldMap, "shale", "ninebridge", 8);
            Trip slow = Way(), quick = Way("pathfinder");
            Assert.That(quick.Hours * 1.25, Is.EqualTo(slow.Hours).Within(0.15));
            Assert.That(quick.Legs.Sum(l => l.Risk), Is.LessThan(slow.Legs.Sum(l => l.Risk)), "less time on the road, less of its trouble");
            bool? Spotted(params string[] perks)
            {
                for (var s = 1u; s < 60; s++)
                {
                    var g = Game(perks);
                    var r = Journey.Go(g, Registry.WorldMap, "ninebridge", Journey.Plan(g, Registry.WorldMap, "shale", "ninebridge", 8), new Rng(s * 104729));
                    if (r.Stop is { Npcs: { Count: > 0 } }) return Journey.Stopped(g).Spotted;
                }
                return null;
            }
            Assert.That(Spotted(), Is.False);
            Assert.That(Spotted("pathfinder"), Is.True, "and it is kept with the stop");
        }

        [Test]
        public void StrangeLuckFillsTheQuietRoads()
        {
            int Odd(params string[] perks)
            {
                var n = 0; var g = Game(perks);
                var leg = new TripLeg { From = "shale", To = "tollhouse", Mode = "foot", Hours = 8, Risk = 0 };
                for (var s = 1u; s <= 400; s++)
                {
                    var e = Roads.Roll(g, Registry.WorldMap, leg, Registry.RoadEncounters, new Rng(s * 7919));
                    if (e == null) continue;
                    Assert.That(e.Once, Is.True, "the odd ones, not the common run");
                    n++;
                }
                return n;
            }
            Assert.That(Odd(), Is.EqualTo(0));
            Assert.That(Odd("strange_luck"), Is.InRange(60, 140), "one quiet stretch in four");
        }

        [Test]
        public void BeastFriendsHuntBetter()
        {
            int Meat(params string[] perks) { var n = 0; for (var s = 1u; s <= 50; s++) n += Hunting.Hunt(Skilled("survival", 40, perks), 0.4, new Rng(s), 12).Meat; return n; }
            int Hides(params string[] perks) { var n = 0; for (var s = 1u; s <= 50; s++) n += Hunting.Hunt(Skilled("survival", 40, perks), 0.4, new Rng(s), 12).Hides; return n; }
            Assert.That(Meat("beast_friend"), Is.GreaterThanOrEqualTo(Meat() + 50));
            Assert.That(Hides("beast_friend"), Is.EqualTo(50));
            var line = new TrapLine { MapId = "x", SetAt = 0, Count = 2 };
            Assert.That(Hunting.TrapYield(line, 24 * 60, 0.4, With(Sheet.Empty(), "beast_friend")), Is.EqualTo(Hunting.TrapYield(line, 24 * 60, 0.4, Sheet.Empty()) + 2));
            Assert.That(Hunting.TrapYield(line, 60, 0.4, With(Sheet.Empty(), "beast_friend")), Is.EqualTo(0), "not in an hour");
        }

        private static CharacterSheet Skilled(string skill, int to, params string[] perks)
        {
            var s = With(Sheet.Empty(), perks);
            s.SkillBought[skill] = Math.Max(0, to - Sheet.Skill(s, skill));
            return s;
        }

        [Test]
        public void ScholarsLearnFromEveryPlace()
        {
            int Xp(params string[] perks)
            {
                var g = Game(perks);
                Assert.That(Discoveries.Visit(g, null, "somewhere", "its_map"), Is.True);
                Assert.That(Discoveries.Visit(g, null, "somewhere"), Is.False, "once");
                return g.Pc.Sheet.Xp;
            }
            Assert.That(Xp(), Is.EqualTo(0));
            Assert.That(Xp("old_world_scholar"), Is.EqualTo(Discoveries.Xp));
        }

        // ---- what is found ----------------------------------------------------------------------------------------------------

        private static Inventory Opened(GameState g, string place, string id, uint seed) =>
            Containers.Open(g, place, id, new ContainerDef { Name = "Crate" }, new Rng(seed)).Inv;

        [Test]
        public void ScavengersFindMoreInRuins()
        {
            var ruin = Registry.Maps.Values.First(m => m.Settlement == null && m.Containers is { Count: > 0 }).Id;
            double Worth(string place, params string[] perks)
            {
                var sum = 0.0;
                for (var s = 1u; s <= 40; s++) sum += Opened(Game(perks), place, "crate", s).Items.Sum(i => Items.Def(i.Def).Value * i.Qty);
                return sum / 40;
            }
            Assert.That(Worth(ruin), Is.EqualTo(0));
            Assert.That(Worth(ruin, "scavenger"), Is.InRange(3, 12), "a little");
            Assert.That(Worth("shale", "scavenger"), Is.EqualTo(0), "not in the cupboards of a town");
            double Site(params string[] perks) { var g = Game(perks); g.RngState = 5; Ruins.Arrive(g, Registry.Ruins.Sites[0].Id); return Ruins.Worth(g, Registry.Ruins.Sites[0].Id); }
            Assert.That(Site("scavenger"), Is.GreaterThan(Site()), "and in the ruins by the roads");
        }

        [Test]
        public void LuckyFindsOneThingInEveryPlace()
        {
            var plain = Game(); var lucky = Game("lucky_find");
            Assert.That(Opened(plain, "shale", "a", 1).Items, Is.Empty);
            var first = Opened(lucky, "shale", "a", 1);
            Assert.That(first.Items.Count, Is.EqualTo(1));
            Assert.That(Containers.Oddities.Any(o => o.Item == first.Items[0].Def), Is.True);
            Assert.That(Opened(lucky, "shale", "b", 2).Items, Is.Empty, "once a place");
            Assert.That(Opened(lucky, "saltpan", "a", 3).Items, Is.Not.Empty);
            foreach (var (item, n) in Containers.Oddities) Assert.That(Items.Def(item).Value * n, Is.InRange(20, 60), item);
        }

        // ---- talk -------------------------------------------------------------------------------------------------------------

        private const string Someone = "npc_sh_03";

        private static DialogueDef Talk(string owner, string skill, int dc, JArray effects = null, JArray fail = null, PassiveDef passive = null) => new()
        {
            Id = "d_t", Owner = owner, Start = new List<StartDef> { new() { Node = "a" } },
            Nodes = new Dictionary<string, NodeDef>
            {
                ["a"] = new()
                {
                    Text = "x", Passives = passive == null ? null : new List<PassiveDef> { passive },
                    Options = new List<OptionDef> { new() { Id = "try", Text = "t", Check = skill == null ? null : new CheckDef { Skill = skill, Dc = dc }, Effects = effects, FailEffects = fail, Next = "won", Fail = "lost" } },
                },
                ["won"] = new() { Text = "won" }, ["lost"] = new() { Text = "lost" },
            },
        };

        private static JArray Fx(string json) => JArray.Parse(json);

        [TestCase("silver_tongue", "npc_sh_03", "speech")]
        [TestCase("hacker", "narrator", "science")]
        public void OneMoreTry(string perk, string owner, string skill)
        {
            foreach (var has in new[] { false, true })
            {
                var g = Game(has ? new[] { perk } : None);
                var dc = Checks.EffectiveSkill(g.Pc.Sheet, g.Pc.Inventory, skill) + 8;
                var r = new DialogueRunner(Talk(owner, skill, dc, null, Fx("[{\"set\":\"burnt\"}]")), g);
                Assert.That(r.Choose("try"), Is.False);
                Assert.That(g.FlagTruthy("burnt"), Is.EqualTo(!has), "the first failure costs nothing");
                Assert.That(r.Node, Is.EqualTo(has ? "a" : "lost"));
                if (!has) { Assert.That(r.Notes, Is.Empty); continue; }
                Assert.That(r.Notes.Single().Kind, Is.EqualTo("again"));
                var o = r.View().Options.Single();
                Assert.That(o.CheckMet && !o.Seen, Is.True, "put another way it is easier");
                Assert.That(r.Choose("try"), Is.True);
                // and only once
                var hard = new DialogueRunner(Talk(owner, skill, 100, null, Fx("[{\"set\":\"burnt\"}]")), Game(perk));
                hard.Choose("try");
                hard.Choose("try");
                Assert.That(hard.Node, Is.EqualTo("lost"));
            }
        }

        [Test]
        public void BackdoorsShowWhatIsWanting()
        {
            OptionView View(string owner, params string[] perks) => new DialogueRunner(Talk(owner, "science", 90, null, Fx("[{\"set\":\"burnt\"}]")), Game(perks)).View().Options.Single();
            Assert.That(View("narrator").Short, Is.Null);
            Assert.That(View("narrator", "hacker").Short, Is.EqualTo(90 - Sheet.Skill(Sheet.Empty(), "science")));
            Assert.That(View("narrator", "hacker").Costly, Is.True);
            Assert.That(View(Someone, "hacker").Short, Is.Null, "a person is no terminal");
        }

        private static int Dc(GameState g, string owner, string skill)
        {
            var label = new DialogueRunner(Talk(owner, skill, 60), g).View().Options.Single().CheckLabel;
            return int.Parse(label.Substring(label.LastIndexOf(' ') + 1));
        }

        [Test]
        public void MachinesAnswerThoseWhoSpeakToThem()
        {
            Assert.That(Dc(Game(), "narrator", "science"), Is.EqualTo(60));
            Assert.That(Dc(Game("machine_tongue"), "narrator", "science"), Is.EqualTo(45));
            Assert.That(Dc(Game("machine_tongue"), "narrator", "mechanics"), Is.EqualTo(45));
            Assert.That(Dc(Game("machine_tongue"), Someone, "science"), Is.EqualTo(60), "a person is no machine");
        }

        [Test]
        public void LiarsAreNotHeldToIt()
        {
            Assert.That(Dc(Game("liar"), Someone, "speech"), Is.EqualTo(Dc(Game(), Someone, "speech") - Talents.Glib));
            Assert.That(Dc(Game("liar"), Someone, "barter"), Is.EqualTo(60));
            double Trust(params string[] perks)
            {
                var g = Game(perks);
                var r = new DialogueRunner(Talk(Someone, "speech", 100, null, Fx($"[{{\"trust\":{{\"npc\":\"{Someone}\",\"by\":-10}}}},{{\"set\":\"told\"}}]")), g);
                r.Choose("try");
                Assert.That(g.FlagTruthy("told") && r.Node == "lost", Is.True, "it failed all the same");
                return g.World.RelationWith(Someone).Trust;
            }
            Assert.That(Trust(), Is.EqualTo(-10));
            Assert.That(Trust("liar"), Is.EqualTo(0));
        }

        [Test]
        public void InterrogatorsLeanOnThem()
        {
            foreach (var has in new[] { false, true })
            {
                var g = Game(has ? new[] { "interrogator" } : None);
                g.Pc.Sheet.BaseAttrs["brawn"] = 7;
                var r = new DialogueRunner(Talk(Someone, "speech", 65), g);
                var o = r.View().Options.Single();
                Assert.That((o.CheckMet, o.Forced), Is.EqualTo((has, has)));
                Assert.That(r.Choose("try"), Is.EqualTo(has));
                Assert.That(g.World.RelationWith(Someone).Trust, Is.EqualTo(has ? -Talents.Frightened : 0), "and they do not forget it");
            }
            var smooth = Game("interrogator"); smooth.Pc.Sheet.BaseAttrs["brawn"] = 9; smooth.Pc.Sheet.SkillBought["speech"] = 80;
            var talked = new DialogueRunner(Talk(Someone, "speech", 65), smooth);
            talked.Choose("try");
            Assert.That(smooth.World.RelationWith(Someone).Trust, Is.EqualTo(0), "words where words will do");
        }

        [Test]
        public void NegotiatorsArePaidMore()
        {
            int Got(string owner, string effects, params string[] perks)
            {
                var g = Game(perks);
                Give(g, ("tolls", 100));
                var r = new DialogueRunner(Talk(owner, null, 0, Fx(effects)), g);
                r.Choose("try");
                Assert.That(r.Notes.Count(n => n.Kind == "more"), Is.EqualTo(g.Pc.Inventory.Tolls > 160 ? 1 : 0));
                return g.Pc.Inventory.Tolls - 100;
            }
            const string pay = "[{\"give\":\"tolls\",\"count\":60}]";
            Assert.That(Got(Someone, pay), Is.EqualTo(60));
            Assert.That(Got(Someone, pay, "negotiator"), Is.EqualTo(75));
            Assert.That(Got("narrator", pay, "negotiator"), Is.EqualTo(60), "a purse on the ground does not bargain");
            Assert.That(Got(Someone, "[{\"take\":\"tolls\",\"count\":50},{\"give\":\"tolls\",\"count\":60}]", "negotiator"), Is.EqualTo(10), "nor is change a payment");

            int Job(params string[] perks)
            {
                var g = Game(perks);
                g.World.JobSeed = 7;
                Jobs.Sync(g);
                var p = g.World.Boards["shale"][0].Paper;
                Assert.That(Jobs.Take(g, p.Id), Is.True);
                return Jobs.PayOf(p, new JobResultDef { Pay = 1 });
            }
            Assert.That(Job("negotiator"), Is.EqualTo((int)Math.Round(Job() * 1.25, MidpointRounding.AwayFromZero)));
        }

        [Test]
        public void ColdReadersMissNothing()
        {
            NodeView View(string owner, params string[] perks)
            {
                var g = Game(perks);
                g.World.RelationWith(owner).Trust = -20;
                g.World.Memories[owner] = new List<Memory> { new() { Tag = "x", Valence = -40, Strength = 60 }, new() { Tag = "y", Valence = 10, Strength = 60 } };
                return new DialogueRunner(Talk(owner, null, 0, null, null, new PassiveDef { Attr = "senses", Dc = 8, Text = "He looks away." }), g).View();
            }
            Assert.That(View(Someone).Regard, Is.Null);
            Assert.That(View(Someone).Passives, Is.Empty);
            var read = View(Someone, "cold_reader");
            Assert.That((read.Regard.Trust, read.Regard.Against, read.Regard.For), Is.EqualTo((-20.0, 40.0, 10.0)));
            Assert.That(read.Passives.Count, Is.EqualTo(1), "a tell at Senses 8, read with 5");
            Assert.That(View("narrator", "cold_reader").Passives, Is.Empty, "a thing has no tells");
        }

        [Test]
        public void ScholarsReadTheOldRecords()
        {
            int Read(string owner, params string[] perks) => new DialogueRunner(Talk(owner, null, 0, null, null, new PassiveDef { Skill = "science", Dc = 90, Text = "It says." }), Game(perks)).View().Passives.Count;
            Assert.That(Read("narrator"), Is.EqualTo(0));
            Assert.That(Read("narrator", "old_world_scholar"), Is.EqualTo(1));
            Assert.That(Read(Someone, "old_world_scholar"), Is.EqualTo(0));
        }

        [Test]
        public void ConfessorsAreToldOneSecretEach()
        {
            string Told(double trust, params string[] perks)
            {
                var g = Game(perks);
                g.World.RelationWith(Someone).Trust = trust;
                var r = new DialogueRunner(Talk(Someone, null, 0), g);
                var place = r.Notes.FirstOrDefault(n => n.Kind == "secret")?.Place;
                if (place != null) Assert.That(Registry.WorldMap.Locations[place].Hidden == true && Journey.Known(g, place), Is.True);
                Assert.That(new DialogueRunner(Talk(Someone, null, 0), g).Notes, Is.Empty, "once");
                return place;
            }
            Assert.That(Told(60), Is.Null);
            Assert.That(Told(40, "confessor"), Is.Null, "not to somebody they half trust");
            Assert.That(Told(60, "confessor"), Is.Not.Null);
            // when every place is on the map, what they tell still teaches
            var all = Game("confessor");
            foreach (var l in Registry.WorldMap.Locations.Keys) all.World.KnownLocations.Add(l);
            all.World.RelationWith(Someone).Trust = 60;
            Assert.That(new DialogueRunner(Talk(Someone, null, 0), all).Notes.Single().Place, Is.Null);
            Assert.That(all.Pc.Sheet.Xp, Is.EqualTo(Talents.SecretXp));
        }

        [Test]
        public void CharmersAreWarmedTo()
        {
            foreach (var has in new[] { false, true })
            {
                var g = Game(has ? new[] { "charmer" } : None);
                Logic.Apply(Fx($"[{{\"trust\":{{\"npc\":\"{Someone}\",\"by\":10}}}},{{\"affection\":{{\"npc\":\"{Someone}\",\"by\":20}}}}]"), g);
                var r = g.World.RelationWith(Someone);
                Assert.That((r.Trust, r.Affection), Is.EqualTo(has ? (15.0, 30.0) : (10.0, 20.0)));
                r.Trust = 20; r.Affection = 25;
                Assert.That(Logic.Test(JObject.Parse($"{{\"trust\":{{\"npc\":\"{Someone}\",\"gte\":40}}}}"), g), Is.EqualTo(has), "affection counts as trust");
                Assert.That(Logic.Test(JObject.Parse($"{{\"trust\":{{\"npc\":\"{Someone}\",\"lte\":20}}}}"), g), Is.True, "and makes nobody harder to reach");
                Logic.Apply(Fx($"[{{\"trust\":{{\"npc\":\"{Someone}\",\"by\":-10}}}}]"), g);
                Assert.That(r.Trust, Is.EqualTo(10), "lost as anybody's is");
            }
        }

        [Test]
        public void BondsHold()
        {
            double[] Losses(params string[] perks)
            {
                var g = Game(perks); var l = new List<double>();
                foreach (var by in new[] { -10, -40, -40, 10 })
                {
                    g.World.Approval["c"] = 0;
                    Logic.Apply(Fx($"[{{\"approval\":{{\"companion\":\"c\",\"by\":{by}}}}}]"), g);
                    l.Add(g.World.Approval["c"]);
                }
                return l.ToArray();
            }
            Assert.That(Losses(), Is.EqualTo(new[] { -10.0, -40, -40, 10 }));
            Assert.That(Losses("loyalty"), Is.EqualTo(new[] { -5.0, 0, -20, 10 }), "halved, and the first red line forgiven");
        }

        // ---- hands and feet ---------------------------------------------------------------------------------------------------

        [Test]
        public void QuickFingersLightStepsAndNightWalkers()
        {
            Assert.That(Theft.Sees(Sheet.Empty(), 12), Is.True);
            Assert.That(Theft.Sees(With(Sheet.Empty(), "quick_fingers"), 12), Is.False);
            Assert.That(Theft.Sees(With(Sheet.Empty(), "quick_fingers"), 2), Is.True, "but not from under their nose");
            Assert.That(Stealth.Tread(With(Sheet.Empty(), "light_step")), Is.EqualTo(Stealth.Tread(Sheet.Empty()) / 2));
            int at(double hour, params string[] perks) => Stealth.SkillAt(With(Sheet.Empty(), perks), hour) - Stealth.SkillAt(Sheet.Empty(), hour);
            Assert.That((at(23, "night_walker"), at(3, "night_walker"), at(12, "night_walker")), Is.EqualTo((15, 15, 0)));
        }

        // ---- company -------------------------------------------------------------------------------------------------------------

        private sealed class Heard : LogicHost
        {
            public readonly List<string> Events = new();
            public override void Event(string name, Newtonsoft.Json.Linq.JToken data) => Events.Add(name);
        }

        [Test]
        public void PastTheLimitSomebodyWaits()
        {
            var who = Registry.Npcs.Values.Where(n => !string.IsNullOrEmpty(n.Dialogue)).Take(4).Select(n => n.Id).ToList();
            GameState Four(Heard host, params string[] perks)
            {
                var g = Game(perks);
                foreach (var id in who) Logic.Apply(Fx("[{\"join\":\"" + id + "\"}]"), g, host);
                Assert.That(g.World.Party, Is.EquivalentTo(who), "whoever the story has join, joins");
                return g;
            }
            var heard = new Heard(); var plain = Four(heard); var led = Four(new Heard(), "leader");
            Assert.That(Company.Limit(led), Is.EqualTo(Company.Limit(plain) + 1), "one more for a leader");
            Assert.That(Company.Over(plain), Is.EqualTo(4 - Company.Limit(plain)).And.GreaterThan(0));
            Assert.That(heard.Events.Count(e => e == Company.Full), Is.EqualTo(Company.Over(plain)));
            Assert.That(Company.Owed(plain), Is.True);
            while (Company.Owed(plain))
            {
                var d = Company.Ask(plain, "who", n => n + " waits");
                var n = plain.World.Party.Count; var last = plain.World.Party[n - 1];
                var r = new DialogueRunner(d, plain);
                Assert.That(r.View().Options.Count, Is.EqualTo(n), "each of them, the newcomer too, and no other way out");
                r.Choose(r.View().Options[n - 1].Id);
                Assert.That((plain.World.Party.Count, SecondFace.Core.Npc.Party.StateOf(plain, last)), Is.EqualTo((n - 1, SecondFace.Core.Npc.CompanionState.Waiting)));
            }
            Assert.That(plain.World.Party.Count, Is.EqualTo(Company.Limit(plain)));
            Assert.That(plain.Flags.ContainsKey(Company.Full), Is.False);
            // one inside the limit is not a question
            var one = new Heard(); var g1 = Game(); Logic.Apply(Fx("[{\"join\":\"" + who[0] + "\"}]"), g1, one);
            Assert.That(one.Events, Is.Empty);
        }

        [Test]
        public void ExperienceIsThePlayersAlone()
        {
            var id = Registry.Npcs.Values.First(n => !string.IsNullOrEmpty(n.Dialogue)).Id;
            int Gain(params string[] perks)
            {
                var g = Game(perks); Logic.Apply(Fx("[{\"join\":\"" + id + "\"}]"), g, LogicHost.None);
                var was = g.Companions[id].Sheet.Xp;
                Logic.Apply(Fx("[{\"xp\":100}]"), g, LogicHost.None);
                Discoveries.Found(g, LogicHost.None);
                Assert.That(g.Companions[id].Sheet.Xp, Is.EqualTo(was), "a companion follows the player's level, and gains nothing of their own here");
                return g.Pc.Sheet.Xp;
            }
            Assert.That(Gain("quick_learner"), Is.GreaterThan(Gain()));
            Assert.That(Gain("old_world_scholar"), Is.EqualTo(Gain() + Discoveries.Xp));
        }

        // ---- in a fight -------------------------------------------------------------------------------------------------------

        /// <summary>A fight on a field with these units, the first of them on their turn.</summary>
        private static Battle Fight(string field, uint seed, params BattleUnit[] us)
        {
            var b = new Battle(Arena.Field(field), new Rng(seed));
            b.Start(us, ourMove: true);
            Assert.That(To(b, us[0]), Is.True);
            return b;
        }

        /// <summary>On to a unit's next turn, everyone else passing theirs (false: the fight ended, or a round went by without one).</summary>
        private static bool To(Battle b, BattleUnit u)
        {
            for (var i = 0; i <= b.Units.Count; i++)
            {
                if (b.Current != null) b.EndTurn();
                var n = b.NextTurn();
                if (n == null || n == u) return n != null;
            }
            return false;
        }

        private static BattleUnit Me(string weapon, string ammo, params string[] perks) { var u = Arena.Unit("pc", 10, 14, false, weapon, ammo, true, 60); With(u.C.Sheet, perks); return u; }
        private static BattleUnit Foe(double x, double z, string weapon = null, string ammo = null, string armour = null, string id = "foe") => Arena.Unit(id, x, z, true, weapon, ammo, armour: armour);
        private static string Raw(string key, params object[] args) => key;
        private static List<string> Verbs(Battle b, BattleUnit me, BattleUnit t) => CombatActions.OnTarget(b, me, t, Raw).Where(v => v.Action.Open).Select(v => v.Action.Id).ToList();

        [Test]
        public void TunedArcsGoThroughArmour()
        {
            var foe = Foe(14, 14, armour: "r_riot");
            (int Min, int Crit) Of(string weapon, params string[] perks)
            {
                var me = Me(weapon, null, perks);
                return (CombatRules.DamageRange(me.C, foe.C).Max, CombatRules.CritChance(me.C));
            }
            Assert.That(Sheet.Derived(foe.C.Sheet).Dt, Is.GreaterThanOrEqualTo(CombatRules.ArcDt), "armour worth the name");
            var (plain, crit) = Of("w_arc_pistol"); var (tuned, sharper) = Of("w_arc_pistol", "arc_tuner");
            Assert.That(tuned, Is.GreaterThan(plain)); Assert.That(sharper, Is.EqualTo(crit + CombatRules.ArcCrit));
            Assert.That(Of("w_pistol9", "arc_tuner"), Is.EqualTo(Of("w_pistol9")), "nothing for powder and lead");
            // and in the blow itself: the same dice, less armour
            int Dealt(params string[] perks)
            {
                var sum = 0;
                for (uint s = 1; s < 40; s++) { var t = Foe(12, 14, armour: "r_riot"); var me = Me("w_arc_pistol", "a_cell", perks); sum += CombatRules.ResolveAttack(new Rng(s), me.C, t.C, new AttackOpts { Distance = 2 }).Damage; }
                return sum;
            }
            Assert.That(Dealt("arc_tuner"), Is.GreaterThan(Dealt()));
        }

        [Test]
        public void MarksmenShootFurther()
        {
            var range = Items.Def("w_pistol9").Weapon.Range;
            int At(double far, params string[] perks) => CombatRules.Breakdown(Me("w_pistol9", "a_9mm", perks).C, Foe(0, 0).C, new AttackOpts { Distance = range + far }).Reasons.Find(r => r.Key == "range")?.Value ?? 0;
            foreach (var far in new[] { 0, 2, 4, 9 }) Assert.That(At(far + 4, "marksman"), Is.EqualTo(At(far)), "everything four further out");
            Assert.That(At(4, "marksman"), Is.GreaterThan(At(4) + 32 - 1), "the weapon's reach and the eye's both");
        }

        [Test]
        public void ARevolverIsEmptiedInOneAction()
        {
            var foe = Foe(13, 14); var me = Me("w_revolver38", "a_38", "fan_the_hammer");
            var b = Fight("open", 3, me, foe);
            var fan = new ShotOptions { Aimed = CombatRules.Fan };
            Assert.That(Verbs(b, me, foe), Does.Contain("fan"));
            var snap = b.Preview(me, foe, ShotOptions.Snap); var pv = b.Preview(me, foe, fan);
            Assert.That((pv.Ok, pv.Rounds, pv.Ap - snap.Ap), Is.EqualTo((true, 6, CombatRules.FanAp)));
            Assert.That(pv.Hit.Raw, Is.EqualTo(snap.Hit.Raw - CombatRules.FanPenalty));
            foe.C.Sheet.Hp = 500;
            var ap = me.C.Ap;
            var hit = b.Attack(me, foe, CombatRules.Fan);
            Assert.That((hit.Result.RoundsFired, CombatRules.WeaponOf(me.C).item.Loaded ?? 0, ap - me.C.Ap), Is.EqualTo((6, 0, pv.Ap)));
            Assert.That(b.Preview(Me("w_revolver38", "a_38"), foe, fan).Ok, Is.False, "not without the knack");
            Assert.That(b.Preview(Me("w_pistol9", "a_9mm", "fan_the_hammer"), foe, fan).Ok, Is.False, "nor with an automatic");
        }

        [Test]
        public void MechanicsSeeAndJamAWornWeapon()
        {
            foreach (var has in new[] { false, true })
            {
                var foe = Foe(13, 14, "w_pistol9", "a_9mm"); var me = Me("w_carbine556", "a_556", has ? new[] { "mechanics_eye" } : None);
                foe.C.Inv.EquippedAt("primary").Cond = 0.55; foe.C.Sheet.Hp = 500;
                var b = Fight("open", 3, me, foe);
                Assert.That(Verbs(b, me, foe).Contains("aim_weapon"), Is.EqualTo(has));
                var card = ShotCard.From(b.Preview(me, foe, ShotOptions.Snap), Raw);
                Assert.That(card.Lines.Any(l => l.Key == "their_weapon"), Is.EqualTo(has));
                var jammed = false; var rounds = Inv.CountItem(foe.C.Inv, "a_9mm") + CombatRules.WeaponOf(foe.C).item.Loaded.Value;
                for (uint s = 1; s < 60 && !jammed; s++) jammed = CombatRules.ResolveAttack(new Rng(s), me.C, foe.C, new AttackOpts { Distance = 2, Aimed = "weapon", HitMod = 60 }).Hits.Any(h => h.Jammed);
                Assert.That(jammed, Is.EqualTo(has));
                if (has) Assert.That((CombatRules.WeaponOf(foe.C).item.Loaded ?? 0, Inv.CountItem(foe.C.Inv, "a_9mm")), Is.EqualTo((0, rounds)), "to be loaded again, nothing lost");
            }
        }

        [Test]
        public void BrutesShoveThemDown()
        {
            var foe = Foe(11.3, 14, "w_pistol9", "a_9mm"); var me = Me(null, null, "brute");
            var b = Fight("open", 3, me, foe);
            foe.Watch = new Watch();
            Assert.That(Verbs(b, me, foe), Does.Contain("shove"));
            var ap = me.C.Ap; var before = b.Preview(me, foe, ShotOptions.Snap).Hit.Raw;
            Assert.That(b.Shove(me, foe, out var push, out _), Is.True);
            Assert.That((ap - me.C.Ap, foe.C.Stance, foe.Watch == null, push != null), Is.EqualTo((Battle.ShoveAp, Stances.Prone, true, true)));
            Assert.That(b.Preview(me, foe, ShotOptions.Snap).Hit.Raw, Is.EqualTo(before + 20), "easier to hit there");
            Assert.That(b.Shove(me, foe, out _, out _), Is.False, "down already");
            var weak = Me(null, null); var c = Fight("open", 3, weak, Foe(11.3, 14));
            Assert.That(c.Shove(weak, c.Units[1], out _, out _), Is.False);
        }

        [Test]
        public void AHeldEnemyLosesTheirTurnsAndTakesTheFire()
        {
            var foe = Foe(11.3, 14, "w_pistol9", "a_9mm"); var other = Foe(20, 14, "w_pistol9", "a_9mm", id: "other"); var me = Me(null, null, "grappler");
            foe.C.Sheet.Hp = other.C.Sheet.Hp = me.C.Sheet.Hp = 500; me.C.Sheet.BaseAttrs["brawn"] = 9;
            var b = Fight("open", 9, me, foe, other);
            var open = b.Preview(other, me, ShotOptions.Snap).Hit.Raw;
            var held = false;
            for (var i = 0; i < 12 && !held; i++) { Assert.That(b.CanGrab(me, foe).Ok, Is.True, b.CanGrab(me, foe).Reason); b.Grab(me, foe, out held); if (!held) To(b, me); }
            Assert.That(held && Status.Has(foe.C, Status.Grabbed), Is.True);
            Assert.That(b.Preview(other, me, ShotOptions.Snap).Hit.Raw, Is.EqualTo(open - 40), "somebody stands in front of them");
            var lost = 0;
            for (var i = 0; i < 40 && Status.Has(foe.C, Status.Grabbed); i++)
            {
                for (var n = b.NextTurn(); n != null && n != me; n = b.NextTurn()) { Assert.That(n == foe && Status.Has(foe.C, Status.Grabbed), Is.False, "the held do nothing"); b.EndTurn(); }
                if (Status.Has(foe.C, Status.Grabbed)) lost++;
                b.EndTurn();
            }
            Assert.That(Status.Has(foe.C, Status.Grabbed), Is.False, "nobody is held for ever");
            Assert.That(me.C.Holds, Is.Null);
            TestContext.WriteLine($"turns lost: {lost}");
            Assert.That(b.Preview(other, me, ShotOptions.Snap).Hit.Raw, Is.GreaterThan(open - 40));
            // walking off lets go
            To(b, me);
            for (var i = 0; i < 12 && !Status.Has(foe.C, Status.Grabbed); i++) { b.Grab(me, foe, out held); if (!held) To(b, me); }
            me.C.Ap = 6; b.WalkTo(me, 6, 14);
            Assert.That((Status.Has(foe.C, Status.Grabbed), me.C.Holds == null), Is.EqualTo((false, true)));
            Assert.That(Fight("open", 5, Me(null, null), Foe(11.3, 14)) is var c && c.CanGrab(c.Units[0], c.Units[1]).Ok, Is.False);
            var free = 0;
            for (uint s = 1; s <= 400; s++)
            {
                var c1 = Foe(11, 14).C; Status.Add(c1, Status.Grabbed, 99, 5, "pc"); c1.HeldBy = me.C;
                Status.TurnStart(new Rng(s), c1);
                Assert.That(c1.Stunned, Is.EqualTo(Status.Has(c1, Status.Grabbed)), "held, the turn is lost; free, it is theirs");
                if (!c1.Stunned) free++;
            }
            Assert.That(free / 4.0, Is.EqualTo(35).Within(8));
            Assert.That((Status.BreakChance(5, 5), Status.BreakChance(9, 5), Status.BreakChance(2, 8)), Is.EqualTo((35, 75, 10)));
        }

        [Test]
        public void ChargingIsOneActionAndHitsHarder()
        {
            var foe = Foe(16.5, 14); var me = Me("w_machete", null, "charge");
            foe.C.Sheet.Hp = 500;
            var b = Fight("open", 3, me, foe);
            Assert.That(Verbs(b, me, foe), Does.Contain("charge"));
            var p = b.PlanCharge(me, foe); var ap = me.C.Ap; var blow = b.AttackAp(me, foe);
            Assert.That(p.Ap, Is.EqualTo(blow + 1)); Assert.That(p.Metres, Is.InRange(4.5, 6));
            Assert.That(b.MoveCost(me, p.X, p.Z), Is.GreaterThan(1), "walked, it would be more");
            var hit = b.Charge(me, foe);
            Assert.That(hit, Is.Not.Null);
            Assert.That((ap - me.C.Ap, me.C.Run), Is.EqualTo((p.Ap, 0.0)));
            Assert.That(Battle.Distance(me, foe), Is.LessThanOrEqualTo(Battle.Near));
            var standing = CombatRules.DamageRange(me.C, foe.C); me.C.Run = p.Metres;
            // (a practised hand makes more of the run, as of the rest of the blow)
            var run = (int)(p.Metres / Battle.MetresPerAp) * CombatRules.Practised(me.C.Sheet, CombatRules.WeaponOf(me.C).def);
            Assert.That(CombatRules.DamageRange(me.C, foe.C).Min, Is.EqualTo(standing.Min + run).Within(1).And.GreaterThan(standing.Min));
            me.C.Run = 0;
            var no = Me("w_machete", null); Assert.That(Fight("open", 3, no, Foe(16.5, 14)) is var c && c.PlanCharge(no, c.Units[1]).Ok, Is.False);
            var shut = Me("w_machete", null, "charge"); shut.Place(13.5, 9); var wall = Fight("cover", 3, shut, Foe(18.5, 9));
            Assert.That(wall.PlanCharge(shut, wall.Units[1]).Reason, Is.Not.Null.And.Not.EqualTo("Not now"), "not through what stands between");
        }

        [Test]
        public void MinesGoOffUnderThem()
        {
            var me = Me("w_carbine556", "a_556", "mine_layer"); Inv.AddItem(me.C.Inv, Inv.MakeItem("w_frag", 2));
            var foe = Foe(20, 14); foe.C.Sheet.Hp = 500; var friend = Arena.Unit("friend", 4, 14, false);
            var b = Fight("open", 3, me, foe, friend);
            var ap = me.C.Ap;
            Assert.That(b.LayMine(me, "w_frag"), Is.True);
            Assert.That((ap - me.C.Ap, Inv.CountItem(me.C.Inv, "w_frag"), b.Mines.Count), Is.EqualTo((Battle.MineAp, 1, 1)));
            Assert.That(b.CanLay(me).Ok, Is.False, "one in a place");
            me.Place(10, 20); friend.C.Ap = 8; friend.Place(6, 14);
            b.WalkTo(friend, 13, 14);
            Assert.That(b.Mines.Count, Is.EqualTo(1), "ours know where it is");
            friend.Place(4, 4);
            foe.C.Ap = 10; b.WalkTo(foe, 6, 14);
            Assert.That(b.Mines, Is.Empty);
            Assert.That(foe.C.Sheet.Hp, Is.LessThan(500));
            Assert.That(foe.PX, Is.InRange(10.5, 11.6), "stopped where it went off");
            me.C.Ap = 8; Assert.That(b.LayMine(me, "w_frag"), Is.True); b.LiftMines();
            Assert.That(Inv.CountItem(me.C.Inv, "w_frag"), Is.EqualTo(1), "what never went off is taken up again");
            var no = Me("w_carbine556", "a_556"); Inv.AddItem(no.C.Inv, Inv.MakeItem("w_frag", 2));
            Assert.That(Fight("open", 3, no, Foe(20, 14)).LayMine(no, "w_frag"), Is.False);
        }

        [Test]
        public void PeacemakersStopAFight()
        {
            var me = Me("w_pistol9", "a_9mm", "peacemaker"); me.C.Sheet.SkillBought["speech"] = 40; me.C.Sheet.BaseAttrs["presence"] = 7;
            var foe = Foe(20, 14, "w_pistol9", "a_9mm");
            var b = Fight("open", 3, me, foe);
            var (ok, reason, need) = b.CanParley(me);
            Assert.That((ok, need), Is.EqualTo((false, Num.RoundInt(foe.C.Morale) + Battle.ParleyOver)), reason);
            foe.C.Morale = 20;
            Assert.That(Verbs(b, me, foe), Does.Contain("parley"));
            Assert.That(b.Parley(me), Is.True);
            Assert.That((b.Active, b.Outcome, b.Parleyed), Is.EqualTo((false, "truce", true)));
            var no = Me("w_pistol9", "a_9mm"); no.C.Sheet.SkillBought["speech"] = 60; var c = Fight("open", 3, no, Foe(20, 14)); c.Units[1].C.Morale = 0;
            Assert.That(c.Parley(no), Is.False);
        }

        [Test]
        public void TacticiansOpenWithTheirCompanionsInPlace()
        {
            foreach (var has in new[] { false, true })
            {
                var me = Me("w_pistol9", "a_9mm", has ? new[] { "tactician" } : None);
                var mate = Arena.Unit("mate", 8, 14, false, "w_pistol9", "a_9mm"); var foe = Foe(20, 14); foe.C.Sheet.BaseAttrs["reflex"] = 10;
                var b = new Battle(Arena.Field("open"), new Rng(3));
                b.Start(new[] { me, foe, mate });
                var full = b.TurnAp(mate);
                b.TakePlaces();
                var first = b.NextTurn();
                Assert.That(first == mate, Is.EqualTo(has));
                if (!has) continue;
                Assert.That(mate.C.Ap, Is.EqualTo(full + Battle.PlacesAp));
                To(b, mate);
                Assert.That(mate.C.Ap, Is.EqualTo(full), "the opening round only");
            }
        }

        [Test]
        public void GhostsHideAndStrikeFromHiding()
        {
            // (a wall between them: x 15-16, z 8-9)
            var me = Me("w_pistol9", "a_9mm", "ghost_step", "shadow_strike"); me.Place(13.5, 9); me.C.Sheet.SkillBought["stealth"] = 60;
            var foe = Foe(19, 9, "w_pistol9", "a_9mm"); foe.C.Sheet.Hp = 500;
            var b = Fight("cover", 3, me, foe);
            Assert.That(b.Sees(foe, me), Is.False);
            Assert.That(CombatActions.StanceChoices(b, me, Raw).Any(a => a.Id == "hide" && a.Open), Is.True);
            Assert.That(b.Hide(me), Is.True);
            var step = b.Ai.Choose(foe.C.Ap > 0 ? foe : Ready(foe));
            Assert.That((step.Kind, step.Why), Is.EqualTo(("move", "looking for them")), "it goes to where they were");
            // in view but far off: not noticed; near, noticed
            me.Place(13.5, 14); foe.Place(24, 14); b.ClearTurnCaches();
            Assert.That(b.Sees(foe, me), Is.True);
            Assert.That(b.Notices(foe, me), Is.False);
            var pv = b.Preview(me, foe, ShotOptions.Snap);
            Assert.That(pv.Crit, Is.EqualTo(100));
            for (uint s = 1; s < 20; s++)
            {
                me.C.Unseen = true;
                var r = CombatRules.ResolveAttack(new Rng(s), me.C, Foe(12, 14).C, new AttackOpts { Distance = 2 });
                Assert.That(r.Hits.Where(h => h.Hit).All(h => h.Crit), Is.True);
                Assert.That(me.C.Unseen, Is.False, "once");
            }
            me.Hidden = me.C.Unseen = true; foe.Place(17, 14); b.ClearTurnCaches();
            b.Ai.Choose(Ready(foe));
            Assert.That(me.Hidden, Is.False, "found");
            var no = Me("w_pistol9", "a_9mm"); no.Place(13.5, 9); Assert.That(Fight("cover", 3, no, Foe(19, 9)).Hide(no), Is.False);
        }

        private static BattleUnit Ready(BattleUnit u) { u.C.Ap = 8; return u; }

        [Test]
        public void DemolitionsByTheRank()
        {
            var w = Items.Def("w_frag").Weapon;
            double Radius(int rank) { var me = Me(null, null); if (rank > 0) me.C.Sheet.Perks["demolitions"] = rank; return Battle.ThrowRadius(me.C, w); }
            Assert.That((Radius(1) - Radius(0), Radius(2) - Radius(0)), Is.EqualTo((1.5, 3.0)));
            int Dealt(int rank)
            {
                var me = Me(null, null); if (rank > 0) me.C.Sheet.Perks["demolitions"] = rank;
                me.C.Sheet.SkillBought["explosives"] = 200; Inv.AddItem(me.C.Inv, Inv.MakeItem("w_frag", 1));
                var foe = Foe(20, 14); foe.C.Sheet.Hp = 500;
                Fight("open", 3, me, foe).Throw(me, "w_frag", 20, 14);
                return 500 - foe.C.Sheet.Hp;
            }
            Assert.That(Dealt(1), Is.GreaterThan(Dealt(0))); Assert.That(Dealt(2), Is.GreaterThan(Dealt(1)));
        }

        [Test]
        public void NotTodayIsOnceADayWhateverTheBlow()
        {
            var g = Game("second_chance");
            Combatant Pc() { g.Pc.Sheet.Hp = 0; return new Combatant { Id = "pc", Name = "pc", Sheet = g.Pc.Sheet, Inv = g.Pc.Inventory, IsPlayer = true }; }
            var c = Pc(); OnceADay.Enter(g, c);
            Assert.That((CombatRules.Spared(c), c.Sheet.Hp), Is.EqualTo((true, 1)));
            OnceADay.Leave(g, c);
            c = Pc(); OnceADay.Enter(g, c);
            Assert.That(CombatRules.Spared(c), Is.False, "the same day, another fight");
            g.Minutes += 1440; c = Pc(); OnceADay.Enter(g, c);
            Assert.That(CombatRules.Spared(c), Is.True, "tomorrow");
            // a blast is a blow too
            foreach (var has in new[] { false, true })
            {
                var me = Me(null, null); Inv.AddItem(me.C.Inv, Inv.MakeItem("w_frag", 1)); me.C.Sheet.SkillBought["explosives"] = 200;
                var foe = Foe(16, 14); if (has) With(foe.C.Sheet, "second_chance"); foe.C.Sheet.Hp = 1;
                Fight("open", 3, me, foe).Throw(me, "w_frag", 16, 14);
                Assert.That(foe.Alive, Is.EqualTo(has));
            }
        }

        [Test]
        public void TheTerrifyingAreHeardAndThePinnedStayDown()
        {
            double Lost(params string[] perks)
            {
                var me = Me(null, null, perks); var foe = Foe(16, 14); var b = Fight("open", 3, me, foe); var was = foe.C.Morale;
                Assert.That(b.Shout(me), Is.True); return was - foe.C.Morale;
            }
            Assert.That(Lost("terrifying"), Is.EqualTo(Lost() * 1.5).Within(1e-9));
            // (behind the low wall at x 19, z 13; shot at from the west; a blade in hand, so it wants to come on)
            foreach (var has in new[] { false, true })
            {
                var me = Me("w_carbine556", "a_556", has ? new[] { "suppressing_fire" } : None); me.Place(10, 13.5);
                var foe = Foe(20.4, 13.5, "w_machete"); var b = Fight("cover", 3, me, foe);
                foe.C.Sheet.Hp = Sheet.Derived(foe.C.Sheet).MaxHp;
                Assert.That(b.CoverAt(me, me.PX, me.PZ, foe, foe.PX, foe.PZ).Level, Is.EqualTo("half"));
                Assert.That(b.Suppress(me, foe), Is.Not.Null);
                Assert.That(Status.Get(foe.C, Status.Suppressed).Power, Is.EqualTo(has ? 2 : 1));
                var step = b.Ai.Choose(Ready(foe));
                TestContext.WriteLine($"{(has ? "with" : "without")}: {step}");
                Assert.That(step.Kind == "move" || step.Kind == "flee", Is.EqualTo(!has));
            }
        }

        // ---- nothing granted that nothing asks for ----------------------------------------------------------------------------

        private static string Root([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here), "..", ".."));

        private static IEnumerable<string> Sources(params string[] of) =>
            of.SelectMany(d => Directory.GetFiles(Path.Combine(Root(), d), "*.cs", SearchOption.AllDirectories));

        /// <summary>Flags whose rule is on its way in files of its own (each must go from here when it lands).</summary>
        private static readonly HashSet<string> Coming = new() { "fast_sneak" };

        [Test]
        public void EveryFlagIsAskedForSomewhere()
        {
            var asked = new HashSet<string>();
            foreach (var f in Sources("Core", "Game"))
                foreach (Match m in Regex.Matches(File.ReadAllText(f), "(?:HasFlag|Sources)\\([^;]*?\"(\\w+)\"\\)|PerkRank\\(\"(\\w+)\"\\)|Knows\\(\\w+, \"(\\w+)\"\\)|Knows = \"(\\w+)\"|Has\\(g, \"(\\w+)\"\\)|Can\\(\\w*, \"(\\w+)\"\\)|Now\\(s, \"(\\w+)\""))
                    foreach (Group x in m.Groups.Cast<Group>().Skip(1)) if (x.Success) asked.Add(x.Value);
            foreach (var f in Directory.GetFiles(Path.Combine(Root(), "..", "StreamingAssets", "content"), "*.json"))
                foreach (Match m in Regex.Matches(File.ReadAllText(f), "\"ability\":\\s*\"(\\w+)\"")) asked.Add(m.Groups[1].Value);
            // (a rank's flag is asked for by faction, or stands in one of the lists of those who give orders and whose word is the law)
            foreach (var f in Sources("Core", "Game"))
                foreach (Match m in Regex.Matches(File.ReadAllText(f), "Holds\\(\\w+, [\\w.]+, \"(\\w+)\"\\)")) asked.Add(m.Groups[1].Value);
            asked.UnionWith(Ranks.Commands); asked.UnionWith(Ranks.Laws);
            Assert.That(asked.Count, Is.GreaterThan(30), "the scan reads the sources");
            var granted = Registry.Perks.Values.Select(p => (p.Id, p.Flags, p.Mods)).Concat(Registry.Traits.Values.Select(t => (t.Id, t.Flags, t.Mods)))
                .Concat(Rules.Masteries.SelectMany(s => s.Value.Select(m => (Id: s.Key + "/" + m.Name, Flags: new List<string> { m.Flag }, Mods: (List<Modifier>)null))))
                .Concat(Registry.Factions.Values.SelectMany(f => f.Ranks.Where(r => r.Flags != null).Select(r => (Id: f.Id + "/" + r.Id, r.Flags, r.Mods)))).ToList();
            Assert.That(Rules.Masteries.Count == Rules.SkillInfos.Count && Rules.Masteries.Values.All(m => m.Length == 2), Is.True, "two masteries a skill");
            var dead = granted.SelectMany(p => (p.Flags ?? new List<string>()).Select(f => (p.Id, Flag: f))).Where(x => !asked.Contains(x.Flag) && !Coming.Contains(x.Flag)).ToList();
            Assert.That(dead, Is.Empty, "granted, and nothing asks for them");
            foreach (var p in granted) Assert.That(p.Flags is { Count: > 0 } || p.Mods is { Count: > 0 }, Is.True, p.Id + " does something");
            // (an origin gives attributes, skills and traits, and is remembered: all of them the game's own)
            var content = string.Concat(Directory.GetFiles(Path.Combine(Root(), "..", "StreamingAssets", "content"), "*.json").Select(File.ReadAllText));
            foreach (var o in Creation.Origins())
            {
                Assert.That(o.Traits.All(Registry.Traits.ContainsKey) && o.Tagged.All(Rules.SkillInfos.ContainsKey), Is.True, o.Id);
                Assert.That(Regex.IsMatch(content, "\"origin\":\\s*\"" + o.Id + "\""), Is.True, o.Id + " is asked about");
            }
        }

        [Test]
        public void CoreThrowsNoUnseededDice()
        {
            var loose = new Regex(@"new (System\.)?Random\(\)|new Rng\(\)|Guid\.NewGuid|DateTime\.(Utc)?Now|Environment\.TickCount|UnityEngine\.Random");
            var l = new List<string>();
            foreach (var f in Sources("Core"))
                foreach (var line in File.ReadAllLines(f))
                    if (loose.IsMatch(Regex.Replace(line, "//.*", ""))) l.Add($"{Path.GetFileName(f)}: {line.Trim()}");
            // (a new game's seed is the one thing drawn from the clock: every roll after it is the seed's)
            l.RemoveAll(x => x.StartsWith("Rng.cs", StringComparison.Ordinal) || x == "GameState.cs: RngState = new Rng().State,");
            Assert.That(l, Is.Empty);
        }
    }
}
