using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core;
using SecondFace.Core.Combat;
using SecondFace.Core.Content;
using SecondFace.Core.Dialogue;
using SecondFace.Core.Inventory;
using SecondFace.Core.Npc;
using SecondFace.Core.Quest;
using SecondFace.Core.Scene;
using SecondFace.Core.State;
using SecondFace.Core.Stats;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>
    /// Every rank in a faction does what the notebook says it does: each is tried with the rank and with the one below it (or none),
    /// so that nothing but the rank is between the two, and once more after it is lost. (That no flag is granted which nothing asks for
    /// is <see cref="PerksTests.EveryFlagIsAskedForSomewhere"/>.)
    /// </summary>
    public class RanksTests
    {
        [SetUp] public void Load() => ContentFixture.Db();
        [TearDown] public void Clean() { var g = States.NewGame("shale", 1, 1); Jobs.Register(g); Ruins.Register(g); }

        // ---- helpers

        private static IEnumerable<(FactionDef F, RankDef R, RankDef Below)> All() =>
            Registry.Factions.Values.SelectMany(f => f.Ranks.Select((r, i) => (f, r, i > 0 ? f.Ranks[i - 1] : null)));

        /// <summary>A game with these ranks held ("faction/rank"), and nothing else about the player.</summary>
        private static GameState Of(params string[] ranks) => At("shale", ranks);

        private static GameState At(string place, params string[] ranks)
        {
            var g = States.NewGame(place, 1, 1);
            g.Pc.Sheet = Sheet.Empty(); g.Pc.Inventory = Inv.Empty();
            foreach (var r in ranks) if (r != null) Do(g, $"{{'enlist':'{r.Split('/')[0]}','rank':'{r.Split('/')[1]}'}}");
            return g;
        }

        private static void Do(GameState g, params string[] effects) => Logic.Apply(new JArray(effects.Select(JObject.Parse)), g, LogicHost.None);

        /// <summary>The rank one below, as <see cref="Of"/> takes it; null for the first.</summary>
        private static string Under(string rank)
        {
            var p = rank.Split('/'); var f = Registry.Factions[p[0]]; var i = Factions.RankIndex(f, p[1]);
            Assert.That(i, Is.GreaterThanOrEqualTo(0), rank);
            return i == 0 ? null : p[0] + "/" + f.Ranks[i - 1].Id;
        }

        /// <summary>That something is so at a rank, not so at the one below it, and not so any more when the player is thrown out.</summary>
        private static void OnlyAt(string rank, Func<GameState, bool> so, string place = "shale", Action<GameState> also = null)
        {
            GameState G(string r) { var g = At(place, r); also?.Invoke(g); return g; }
            Assert.That(so(G(Under(rank))), Is.False, "below " + rank);
            var with = G(rank);
            Assert.That(so(with), Is.True, rank);
            Do(with, $"{{'expel':'{rank.Split('/')[0]}'}}");
            Assert.That(so(with), Is.False, rank + ", lost");
        }

        private static JObject Content(string name) => JObject.Parse(File.ReadAllText(Path.Combine(ContentFixture.ContentDir(), name + ".json")));

        /// <summary>A conversation opened in one of its nodes.</summary>
        private static DialogueRunner In(GameState g, string tree, string node)
        {
            var d = Registry.Dialogues[tree];
            Assert.That(d.Nodes.ContainsKey(node), Is.True, $"{tree}/{node}");
            return new DialogueRunner(new DialogueDef { Id = d.Id, Owner = d.Owner, Start = new List<StartDef> { new() { Node = node } }, Nodes = d.Nodes }, g, new Told());
        }

        private static OptionView Asked(GameState g, string tree, string node, string option) => In(g, tree, node).View().Options.Find(o => o.Id == option && !o.Locked);

        private sealed class Told : DialogueHost
        {
            public readonly List<(string Name, JToken Data)> Events = new();
            public override void Event(string name, JToken data) => Events.Add((name, data));
        }

        // ---- what is written

        [Test]
        public void EveryRankSaysWhatItGivesAndHowItIsComeBy()
        {
            foreach (var (f, r, below) in All())
            {
                var id = f.Id + "/" + r.Id;
                Assert.That(r.Gives, Is.Not.Null.And.Not.Empty, id); Assert.That(r.How, Is.Not.Null.And.Not.Empty, id);
                Assert.That((r.Mods?.Count ?? 0) + (r.Flags?.Count ?? 0) + (r.Access?.Count ?? 0) + (r.PriceMul != null ? 1 : 0), Is.GreaterThan(0), id + " gives something");
                Assert.That(r.Mods?.Count ?? 0, Is.LessThanOrEqualTo(1), id + ": one flat number");
                foreach (var m in r.Mods ?? new List<Modifier>())
                {
                    var skill = m.Target.Substring("skill:".Length);
                    Assert.That(r.Gives, Does.Contain($"+{m.Add} {Rules.SkillInfos[skill].Name}"), id);
                    var g = Of(id); var no = Of(below == null ? null : f.Id + "/" + below.Id);
                    Assert.That(Sheet.Skill(g.Pc.Sheet, skill), Is.EqualTo(Sheet.Skill(no.Pc.Sheet, skill) + m.Add), id);
                }
                if (r.PriceMul is { } mul) Assert.That(r.Gives, Does.Contain($"{Math.Round((1 - mul) * 100)}% discount"), id);
            }
            Assert.That(Registry.Factions["shale_militia"].Ranks.Last().Gives, Does.Contain($"{Ranks.BountyEach} Tolls bounty for each raider"));
            Assert.That(Registry.Factions["the_shift"].Ranks.Last().Gives, Does.Contain($"{Math.Round((Talents.More - 1) * 100)}% more"));
        }

        [Test]
        public void EveryPriceHasSomebodyWhoTakesIt()
        {
            foreach (var (f, r, _) in All().Where(x => x.R.PriceMul != null))
            {
                var traders = Registry.Npcs.Values.Where(n => n.Merchant?.Faction == f.Id).ToList();
                Assert.That(traders, Is.Not.Empty, f.Id + ": somebody sells for it");
                double Mul(GameState g) => Barter.Context(g, traders[0].Merchant, null).FactionMul;
                Assert.That(Mul(Of()), Is.EqualTo(1));
                Assert.That(Mul(Of(f.Id + "/" + r.Id)), Is.EqualTo(r.PriceMul.Value), f.Id + "/" + r.Id);
            }
        }

        [Test]
        public void EveryRankIsGivenBySomebodyAndEveryDoorIsAskedFor()
        {
            var given = new HashSet<string>(); var asked = new HashSet<string>(); var held = Registry.Factions.Values.SelectMany(f => f.Ranks).SelectMany(r => r.Access ?? new List<string>()).ToList();
            foreach (var name in new[] { "dialogues", "quests", "maps", "npcs", "world_events", "road_encounters" })
                foreach (var o in Tokens(name))
                {
                    if (o["enlist"] is JValue f && o["cover"] == null) given.Add(f + "/" + (o["rank"] ?? Registry.Factions[(string)f].Ranks[0].Id));
                    if (o["promote"] is JObject p) given.Add(p["faction"] + "/" + p["rank"]);
                    if (o["access"] is JValue a) asked.Add((string)a);
                }
            Assert.That(All().Select(x => x.F.Id + "/" + x.R.Id).Where(x => !given.Contains(x)), Is.Empty, "a rank nobody gives");
            Assert.That(held.Where(x => !asked.Contains(x)), Is.Empty, "given, and nothing asks for it");
            Assert.That(asked.Where(x => !held.Contains(x)), Is.Empty, "asked for, and no rank gives it");
            Assert.That(held, Is.Unique);
        }

        private static IEnumerable<JObject> Tokens(string name)
        {
            var root = JToken.Parse(File.ReadAllText(Path.Combine(ContentFixture.ContentDir(), name + ".json")));
            return root is JContainer c ? c.DescendantsAndSelf().OfType<JObject>() : Enumerable.Empty<JObject>();
        }

        // ---- stores

        [Test]
        public void StoresOpenWithTheRankAndCloseWithIt()
        {
            var n = 0;
            foreach (var (f, r, _) in All())
                foreach (var id in r.Access ?? new List<string>())
                    foreach (var map in Registry.Maps.Values.Where(m => m.Containers != null))
                        foreach (var kv in map.Containers.Where(kv => kv.Value.YoursIf != null && Regex.IsMatch(kv.Value.YoursIf.ToString(), "\"access\":\\s*\"" + id + "\"")))
                        {
                            var owners = Owners.Of(map, PlacePlan.Build(map));
                            OnlyAt(f.Id + "/" + r.Id, g => Ranks.Opens(g, id) && !Containers.Locked(g, map.Id, kv.Key, kv.Value) && Owners.Now(g, map, kv.Key, owners) == null, map.Id);
                            var member = At(map.Id, f.Id + "/" + r.Id);
                            Assert.That(Containers.Open(member, map.Id, kv.Key, kv.Value, new Rng(5)).Open, Is.True, map.Id + "/" + kv.Key);
                            Assert.That(member.Flags.Keys.Any(k => k.StartsWith("unlocked:", StringComparison.Ordinal)), Is.False, "with the key, not by picking it");
                            n++;
                        }
            Assert.That(n, Is.GreaterThanOrEqualTo(20));
        }

        // ---- a fight

        [Test]
        public void WhoeverGivesTheOrdersIsNotAlone()
        {
            var foe = Registry.Npcs.Values.First(x => x.Faction == null && x.Role == "raider");
            var led = 0;
            foreach (var (f, r, _) in All().Where(x => x.R.Flags?.Any(Ranks.Commands.Contains) == true))
            {
                var theirs = Registry.Npcs.Values.Where(x => x.Faction == f.Id).ToList();
                OnlyAt(f.Id + "/" + r.Id, g => theirs.Any(x => Ranks.StandsWith(g, x, new[] { foe })));
                var h = Of(f.Id + "/" + r.Id);
                var come = theirs.Where(x => Ranks.StandsWith(h, x, new[] { foe })).ToList();
                Assert.That(come.All(x => x.Courage >= Ranks.Brave && x.Equip.Count > 0), Is.True, f.Id);
                Assert.That(come.Where(x => x.Dialogue != null && x.Minor != true && x.Musters != true), Is.Empty, "nobody with a story is ordered about");
                Assert.That(theirs.Any(x => Ranks.StandsWith(h, x, new[] { foe, theirs[0] })), Is.False, "nor against their own");
                Assert.That(Registry.Npcs.Values.Where(x => x.Faction != f.Id && Ranks.StandsWith(h, x, new[] { foe })), Is.Empty, "nor anybody else's people");
                led++;
            }
            Assert.That(led, Is.EqualTo(9));
            // (a cover does not give orders)
            var spy = Of("shale_militia/volunteer"); Do(spy, "{'enlist':'rust_dogs','rank':'lieutenant','cover':'shale_militia'}");
            Assert.That(Ranks.Leads(spy, "rust_dogs"), Is.False);
        }

        [Test]
        public void ABadgeIsAWordPeopleStopFor()
        {
            OnlyAt("shale_militia/deputy", Ranks.Word, "shale");
            OnlyAt("wardens/warden", Ranks.Word, "md_precinct");
            Assert.That(Ranks.Word(At("md_precinct", "shale_militia/deputy")), Is.False, "Shale's badge is nothing in the city");
            Assert.That(Ranks.Word(At("shale", "wardens/warden")), Is.False);
            var me = Arena.Unit("pc", 10, 14, false, "w_pistol9", "a_9mm", true, 60); var foe = Arena.Unit("foe", 20, 14, true, "w_pistol9", "a_9mm");
            Assert.That(Battle.Parleys(me), Is.False);
            me.C.Lawful = true;
            Assert.That(Battle.Parleys(me), Is.True);
            me.C.Sheet.SkillBought["speech"] = 60;
            var b = new Battle(Arena.Field("open"), new Rng(3)); b.Start(new[] { me, foe }, ourMove: true);
            for (var i = 0; i < 3 && b.Current != me; i++) { if (b.Current != null) b.EndTurn(); b.NextTurn(); }
            foe.C.Morale = 10;
            Assert.That(b.Parley(me), Is.True);
            Assert.That(b.Outcome, Is.EqualTo("truce"));
        }

        [Test]
        public void ShalePaysItsHandForRaiders()
        {
            var raiders = Registry.Npcs.Values.Where(n => n.Role == "raider" && n.Faction != "shale_militia").Take(2).Select(n => n.Id).ToList();
            var beaten = raiders.Concat(raiders).Append("npc_sh_12").Append("nobody").ToList();
            int Paid(GameState g) { var had = g.Pc.Inventory.Tolls; var said = Ranks.Bounty(g, beaten); Assert.That(g.Pc.Inventory.Tolls - had, Is.EqualTo(said)); return said; }
            Assert.That(Paid(Of("shale_militia/hand")), Is.EqualTo(2 * Ranks.BountyEach), "a head once, and nobody who is no raider");
            OnlyAt("shale_militia/hand", g => Paid(g) > 0);
            Assert.That(Paid(At("md_precinct", "shale_militia/hand")), Is.EqualTo(0), "not in the city");
        }

        // ---- the road

        [Test]
        public void TheWireHearsWhoWaits()
        {
            var m = Registry.WorldMap;
            OnlyAt("saints/crew", g => Ranks.Forewarned(g, m, "ninebridge", "meridian"));
            OnlyAt("saints/captain", g => Ranks.Forewarned(g, m, "shale", "drywells"));
            bool? Spotted(string rank)
            {
                for (var s = 1u; s < 80; s++)
                {
                    var g = Of(rank); g.Minutes = 10 * 1440 + 12 * 60;
                    var r = Journey.Go(g, m, "drywells", new Trip { Legs = new List<TripLeg> { new() { From = "shale", To = "drywells", Mode = "foot", Hours = 4, Risk = 1, Enter = 0, Leave = 1 } } }, new Rng(s));
                    if (r.Stop is { Npcs: { Count: > 0 } }) return Journey.Stopped(g).Spotted;
                }
                return null;
            }
            Assert.That(Spotted("saints/crew"), Is.False); Assert.That(Spotted("saints/captain"), Is.True);
        }

        [Test]
        public void TheScoutsKnowADog()
        {
            var d = Registry.Dialogues["d_re_scouts"];
            OnlyAt("rust_dogs/dog", g => new DialogueRunner(d, g, new Told()).Node == "known");
        }

        [Test]
        public void TheGateTheLineTheWagonsAndTheTrams()
        {
            void Rich(GameState g) => g.Pc.Inventory.Tolls = 500;
            // the Tollhouse
            OnlyAt("tollmen/ticket", g => Asked(g, "d_th_gate", "intro", "gate.ticket") != null, "tollhouse");
            var t = At("tollhouse", "tollmen/ticket"); var r = In(t, "d_th_gate", "intro"); r.Choose("gate.ticket");
            Assert.That(t.FlagTruthy("th_passed") && Inv.CountItem(t.Pc.Inventory, "k_pass_stamped") == 1 && t.Pc.Inventory.Tolls == 0, Is.True, "through, for nothing");
            // the guild's caravan
            void Told(GameState g) { Rich(g); Do(g, "{'learn':'loc_tollhouse'}"); }
            OnlyAt("tollmen/hand", g => Asked(g, "d_caravan_shale", "post", "d_caravan_shale.tollhouse.free") != null, also: Told);
            OnlyAt("tollmen/hand", g => Asked(g, "d_caravan_shale", "post", "d_caravan_shale.tollhouse.fare") == null, also: Told);
            // a berth at Four Ways
            OnlyAt("tollmen/factor", g => new DialogueRunner(Registry.Dialogues["d_rc_berth"], g, new Told()).Node == "mine", "rc_fourways");
            // the Wheel's wagons, from both its fires
            foreach (var (tree, node) in new[] { ("d_wh_sefa", "again"), ("d_sh_ruth", "intro") })
            {
                OnlyAt("wheel/roadkin", g => Asked(g, tree, node, "wheel.ride") != null);
                var g = Of("wheel/roadkin"); Do(g, "{'learn':'loc_ninebridge'}");
                var ride = In(g, tree, node); ride.Choose("wheel.ride");
                var to = ride.View().Options.Single(o => o.Id != null && o.Id.EndsWith(".ninebridge", StringComparison.Ordinal));
                var before = g.Minutes; ride.Choose(to.Id);
                Assert.That(((Told)ride.Host).Events.Any(e => e.Name == "goto" && (string)e.Data["location"] == "ninebridge"), Is.True);
                Assert.That(g.Minutes - before, Is.GreaterThan(24 * 60), "it is still a road"); Assert.That(ride.Ended, Is.True);
            }
            // the trams
            var n = 0;
            foreach (var d in Registry.Dialogues.Values)
                foreach (var (node, def) in d.Nodes)
                    foreach (var o in def.Options.Where(o => o.Id != null && Regex.IsMatch(o.Id, @"(loop|tram)\.\w+\.citizen$")))
                    {
                        void City(GameState g) { Rich(g); Do(g, "{'set':'md_market_open'}", "{'set':'md_inside'}"); }
                        var fare = o.Id.Substring(0, o.Id.Length - ".citizen".Length);
                        OnlyAt("wardens/citizen", g => Asked(g, d.Id, node, o.Id) != null && Asked(g, d.Id, node, fare) == null, also: City);
                        var g1 = Of("wardens/citizen"); City(g1); In(g1, d.Id, node).Choose(o.Id);
                        Assert.That(g1.Pc.Inventory.Tolls, Is.EqualTo(500), o.Id);
                        var g2 = Of(); City(g2); In(g2, d.Id, node).Choose(fare);
                        Assert.That(g2.Pc.Inventory.Tolls, Is.InRange(496, 498), fare);
                        n++;
                    }
            Assert.That(n, Is.EqualTo(32));
            OnlyAt("tenured/client", g => Asked(g, "d_md_loop", "board", "loop.crown") != null);
            OnlyAt("pale/runner", g => Asked(g, "d_bw_hatch", "hatch", "pale.hatch.down") != null);
            OnlyAt("rustmouths/runner", g => Asked(g, "d_bw_chain", "chain", "chain.member") != null);
            OnlyAt("concern/probationary", g => Asked(g, "d_hc_gate", "arch", "arch.term") != null);
            OnlyAt("concern/tenure", g => Asked(g, "d_hc_chairdoor", "door", "cd.tenure") != null);
            OnlyAt("rust_dogs/prospect", g => Asked(g, "d_rd_gate", "intro", "gate.dog") != null);
        }

        // ---- beds and healing

        [Test]
        public void BedsAndHealers()
        {
            void Event(string rank, string tree, string node, string option, string what, params string[] first)
            {
                OnlyAt(rank, g => Asked(g, tree, node, option) != null, also: g => Do(g, first));
                var h = Of(rank); Do(h, first); var r = In(h, tree, node); r.Choose(option);
                Assert.That(((Told)r.Host).Events.Any(e => e.Name == what), Is.True, $"{tree}/{option}: {what}");
            }
            Event("choir/sibling", "d_of_petra", "again", "petra.bed", "camp");
            Event("choir/sibling", "d_sh_calla", "menu", "calla.rite", "heal", "{'set':'calla_healed_today'}");
            Event("choir/sibling", "d_of_imre", "again", "imre.rite", "heal", "{'set':'imre_healed_today'}");
            Event("saints/runner", "d_bw_shrine", "shrine", "shrine.bed", "camp");
            foreach (var (tree, node) in new[] { ("d_bw_nell", "again"), ("d_sk_dray", "again") }) { Event("pale/crew", tree, node, "pale.heal", "heal"); Event("pale/crew", tree, node, "pale.bed", "camp"); }
            Event("concern/contract", "d_hs_lisle", "again", "concern.clinic", "heal"); Event("concern/contract", "d_hc_arata", "again", "concern.clinic", "heal");
            Event("wheel/guest", "d_wh_sefa", "again", "sefa.fire", "camp");
            foreach (var (tree, node) in new[] { ("d_wh_sefa", "again"), ("d_sh_ruth", "intro"), ("d_re_wheel", "trough") }) Event("wheel/wheelborn", tree, node, "wheel.rite", "heal");
        }

        // ---- a voice

        [Test]
        public void SomePeopleAreHeardBetter()
        {
            void Easier(string rank, string tree, string node, string option, int by)
            {
                int Dc(GameState g) { var o = In(g, tree, node).View().Options.Single(x => x.Id == option); return int.Parse(Regex.Match(o.CheckLabel, @"\d+").Value); }
                int below = Dc(Of(Under(rank))), with = Dc(Of(rank));
                Assert.That(below - with, Is.EqualTo(Math.Min(by, below)), $"{rank}: {option}");
            }
            foreach (var (node, def) in Registry.Dialogues["d_ca_court"].Nodes)
                foreach (var o in def.Options.Where(o => o.Check != null && o.If == null)) Easier("wardens/deputy_assessor", "d_ca_court", node, o.Id, 30);
            Easier("tenured/retainer", "d_cr_lectern", "vote", "vote.vane", 50); Easier("tenured/retainer", "d_cr_lectern", "vote", "vote.ashby", 50);
        }

        [Test]
        public void SotoSignsForTenure()
        {
            var d = Registry.Dialogues["d_hc_soto"]; var n = 0;
            foreach (var (node, def) in d.Nodes) foreach (var o in def.Options.Where(o => o.Id == "soto.linh"))
                {
                    var mod = o.Check.Mods.Single(m => (string)m.If["ability"] == "board_audience");
                    Assert.That(o.Check.Dc + mod.Dc, Is.LessThanOrEqualTo(0));
                    Assert.That((Logic.Test(mod.If, Of("concern/contract")), Logic.Test(mod.If, Of("concern/tenure"))), Is.EqualTo((false, true)));
                    n++;
                }
            Assert.That(n, Is.EqualTo(1));
        }

        [Test]
        public void WhatTheUnwrittenTakeDoesNotTravel()
        {
            var seen = new List<string> { "npc_sh_10" };
            OnlyAt("choir/unwritten", g => Theft.Taken(g, "shale", "Shale", "npc_sh_03", seen, 60) == null);
            var g = Of("choir/unwritten"); var trust = g.World.RelationWith("npc_sh_10").Trust;
            Theft.Taken(g, "shale", "Shale", "npc_sh_03", seen, 60);
            Assert.That(g.World.RelationWith("npc_sh_10").Trust, Is.LessThan(trust), "who saw it saw it");
        }

        // ---- work and money

        [Test]
        public void BoardsKeepAPaperForThoseTheyListenTo()
        {
            foreach (var (rank, board, other) in new[] { ("tollmen/factor", "tollhouse", "skirts"), ("the_shift/steward", "skirts", "tollhouse") })
            {
                OnlyAt(rank, g => Jobs.Papers(g, board) == Registry.Jobs.Papers + 1);
                Assert.That(Jobs.Papers(Of(rank), other), Is.EqualTo(Registry.Jobs.Papers), "only their own");
                int Up(GameState g) { Jobs.Sync(g); return g.World.Boards[board].Count(n => n.Paper != null); }
                var g = Of(rank); var with = Up(g);
                Assert.That(with, Is.EqualTo(Up(Of(Under(rank))) + 1), rank);
                Do(g, $"{{'expel':'{rank.Split('/')[0]}'}}");
                Assert.That(Up(g), Is.EqualTo(with - 1), "and it comes down with the rank");
            }
        }

        [Test]
        public void TheUnionSetsTheRate()
        {
            OnlyAt("the_shift/committee", g => Ranks.Raise(g, "skirts") > 0 && Ranks.Raise(g, "number_four") > 0);
            Assert.That(Ranks.Raise(Of("the_shift/committee"), "shale"), Is.EqualTo(0));
            foreach (var (rank, raise) in new[] { ("the_shift/steward", (double?)null), ("the_shift/committee", Talents.More) })
            {
                var g = Of(rank); Jobs.Sync(g);
                var paper = g.World.Boards["skirts"].First(n => n.Paper != null).Paper;
                Assert.That(Jobs.Take(g, paper.Id), Is.True);
                Assert.That(paper.Raise == null ? 1 : paper.Raise.Value, Is.EqualTo(raise ?? 1).Within(1e-9), rank);
            }
        }

        [Test]
        public void CorvoKeepsAShare()
        {
            OnlyAt("rustmouths/crew", g => Asked(g, "d_bw_corvo", "member", "corvo.share") != null);
            var g = Of("rustmouths/crew"); In(g, "d_bw_corvo", "member").Choose("corvo.share");
            Assert.That(g.Pc.Inventory.Tolls, Is.EqualTo(40)); Assert.That(Registry.Factions["rustmouths"].Ranks[1].Gives, Does.Contain("40 Tolls"));
            Assert.That(Asked(g, "d_bw_corvo", "member", "corvo.share"), Is.Null, "not twice");
            g.Minutes += 60 * 1440; Logic.RunTimers(g);
            Assert.That(Asked(g, "d_bw_corvo", "member", "corvo.share"), Is.Not.Null, "it waits for whoever comes for it, however late");
            Do(g, "{'set':'bw_turf','value':'gilt'}");
            Assert.That(Asked(g, "d_bw_corvo", "member", "corvo.share"), Is.Null, "no chain, no share");
        }

        [Test]
        public void PipBuysAnythingFromTheCrew()
        {
            var pip = Registry.Npcs["npc_lr_06"].Merchant;
            var odd = Registry.Items.Values.First(i => i.Value > 0 && !pip.Buys.Contains(i.Category)).Id;
            OnlyAt("gilt/crew", g => Barter.MerchantBuys(pip, odd, Barter.Context(g, pip, "meridian")));
            Assert.That(Barter.MerchantBuys(Registry.Npcs["npc_md_14"].Merchant, "w_pistol9", Barter.Context(Of("gilt/crew"), Registry.Npcs["npc_md_14"].Merchant, "meridian")), Is.False, "nobody else does");
        }

        [Test]
        public void MendersDoNotChargeMenders()
        {
            var piece = Registry.Chrome.Values.First(c => c.Surgery != null);
            foreach (var id in new[] { "npc_sh_08", "npc_sk_01", "npc_hs_08" })
            {
                var n = Registry.Npcs[id];
                OnlyAt("menders/mender", g => Surgery.FitFee(n, piece, g) == 0 && Surgery.RepairFee(n, 0.5, g) == 0 && Surgery.RemoveFee(n, g) == 0);
            }
            Assert.That(Surgery.FitFee(Registry.Npcs["npc_hs_07"], piece, Of("menders/mender")), Is.GreaterThan(0), "the Concern sends a bill");
        }

        // ---- rivals

        [Test]
        public void RivalsAskMoreAndAPaperIsNobodysEnemy()
        {
            double Mul(GameState g, string faction) => Factions.FactionPriceMul(g, Registry.Factions, faction);
            foreach (var f in Registry.Factions.Values)
                foreach (var c in f.Conflicts ?? new List<string>())
                {
                    var sworn = Registry.Factions[c].Ranks.Last().Id;
                    Assert.That(Mul(Of(c + "/" + sworn), f.Id), Is.EqualTo(Ranks.RivalMul), $"{f.Id} to one of {c}");
                }
            Assert.That(Mul(Of("choir/lay"), "wheel"), Is.EqualTo(1));
            Assert.That((Mul(Of("tollmen/ticket"), "choir"), Mul(Of("wardens/citizen"), "choir")), Is.EqualTo((1.0, 1.0)));
            // let through the city's gate, nobody is thrown out of anything, in either order
            foreach (var paper in new[] { "tollmen/ticket", "wardens/citizen" })
                foreach (var order in new[] { new[] { "choir/sibling", paper }, new[] { paper, "choir/sibling" } })
                {
                    var g = Of(order);
                    Assert.That(Factions.IsMember(g, Registry.Factions, "choir", "sibling") && Factions.IsMember(g, Registry.Factions, paper.Split('/')[0]), Is.True, string.Join(", ", order));
                    Assert.That(g.World.Decisions, Is.Empty);
                }
            // the coat is another matter
            var h = Of("choir/sibling", "wardens/citizen"); Do(h, "{'promote':{'faction':'wardens','rank':'warden'}}");
            Assert.That(h.World.MembershipOf["choir"].Status, Is.EqualTo("expelled"));
            Assert.That(h.World.Decisions.Single().Id, Is.EqualTo("expelled_choir_for_wardens"));
            Assert.That(Sheet.HasFlag(h.Pc.Sheet, "sky_rite"), Is.False);
        }

        // ---- told, and kept

        [Test]
        public void ARankReachedOrLostIsSaid()
        {
            string W(string key, object[] a) => key + ":" + string.Join(",", a);
            var g = Of(); var host = new Told();
            void Go(string fx) { host.Events.Clear(); Logic.Apply(new JArray(JObject.Parse(fx)), g, host); }
            List<string> Said() => host.Events.Where(e => e.Name == Ranks.Event).Select(e => Ranks.Line((string)e.Data["faction"], (string)e.Data["rank"], (string)e.Data["how"], W)).ToList();
            Go("{'enlist':'shale_militia','rank':'deputy'}");
            Assert.That(Said(), Is.EqualTo(new[] { "rank.joined:Shale Militia,Deputy " + Registry.Factions["shale_militia"].Ranks[1].Gives }));
            Go("{'enlist':'shale_militia','rank':'volunteer'}");
            Assert.That(Said(), Is.Empty, "asked in again: nothing changed"); Assert.That(Factions.IsMember(g, Registry.Factions, "shale_militia", "deputy"), Is.True, "and nobody is sent back to the bottom by it");
            Go("{'promote':{'faction':'shale_militia','rank':'hand'}}"); Assert.That(Said().Single(), Does.StartWith("rank.raised:"));
            Go("{'promote':{'faction':'shale_militia','rank':'volunteer'}}"); Assert.That(Said().Single(), Is.EqualTo("rank.lowered:Shale Militia,Volunteer"));
            Go("{'enlist':'rust_dogs'}");
            Assert.That(Said().Select(x => x.Split(':')[0]), Is.EqualTo(new[] { "rank.expelled", "rank.joined" }), "what it cost comes first");
            Go("{'expel':'rust_dogs','status':'left'}"); Assert.That(Said().Single(), Is.EqualTo("rank.left:Rust Dogs,Prospect"));
            Assert.That(Ranks.Line("nobody", "x", "joined", W), Is.Null);
        }

        [Test]
        public void TheNotebookKeepsTheRanksWithWhatTheyGive()
        {
            string W(string key, object[] a) => key + ":" + string.Join("|", a);
            var g = Of("shale_militia/volunteer", "wheel/guest"); Do(g, "{'expel':'wheel','status':'left'}");
            var e = Ranks.Entries(g, W);
            Assert.That(e.Select(x => (x.Title, x.Where, x.Closed, x.Status)), Is.EqualTo(new[] { ("Shale Militia", "Volunteer", false, ""), ("Wheel", "", true, "left") }));
            var ranks = Registry.Factions["shale_militia"].Ranks;
            Assert.That(e[0].Items.Select(i => i.Done), Is.EqualTo(new[] { true, false }), "the one held and the next, no further");
            Assert.That(e[0].Items[0].Text, Is.EqualTo($"rank.row:Volunteer|{ranks[0].Gives}"));
            Assert.That(e[0].Body.Last(), Is.EqualTo($"rank.next:Deputy|{ranks[1].How}"));
            Assert.That(Ranks.Entries(Of(), W), Is.Empty);
        }

        // ---- those who give them

        private static readonly (string Rank, string Tree, string Node, string Option, string[] First)[] Givers =
        {
            ("shale_militia/volunteer", "d_sh_issa", "intro", "issa.join", new[] { "{'set':'militia_drilled'}" }),
            ("shale_militia/deputy", "d_sh_ada", "again", "ada.deputy", new[] { "{'set':'tribute_resolved'}" }),
            ("shale_militia/deputy", "d_a3_ada", "again", "ada.deputy", new[] { "{'set':'tribute_resolved'}" }),
            ("shale_militia/hand", "d_sh_ada", "again", "ada.hand", new[] { "{'set':'jonah_lived'}" }),
            ("rust_dogs/prospect", "d_rd_kessler", "menu", "kessler.join", new[] { "{'set':'rd_terms_carried'}" }),
            ("rust_dogs/prospect", "d_rd_vasha", "menu", "vasha.join", new[] { "{'set':'rd_raid_agreed'}" }),
            ("rust_dogs/prospect", "d_rd_vasha", "after_coup", "vasha.join.after_coup", new[] { "{'set':'rd_coup'}" }),
            ("rust_dogs/dog", "d_rd_kessler", "menu", "dogs.dog", new[] { "{'set':'th_raided'}" }),
            ("rust_dogs/dog", "d_rd_vasha", "after_coup", "dogs.dog.after_coup", new[] { "{'rep':{'faction':'rust_dogs','respect':25}}" }),
            ("rust_dogs/lieutenant", "d_rd_kessler", "menu", "kessler.lieutenant", new[] { "{'set':'warned_kessler'}" }),
            ("rust_dogs/lieutenant", "d_rd_vasha", "after_coup", "vasha.lieutenant", new string[0]),
            ("tollmen/factor", "d_nb_sarr", "again", "sarr.factor", new[] { "{'set':'nb_packet_served'}" }),
            ("tollmen/circle", "d_nb_sarr", "again", "sarr.circle", new[] { "{'rep':{'faction':'tollmen','respect':50}}" }),
            ("choir/unwritten", "d_of_petra", "again", "petra.unwritten", new[] { "{'set':'unwritten_met'}" }),
            ("wardens/warden", "d_md_lowe", "again", "lowe.warden", new[] { "{'set':'md_fines_paid'}" }),
            ("wardens/sergeant", "d_md_lowe", "again", "lowe.sergeant", new[] { "{'learn':'lowe_heard_ruling'}" }),
            ("wardens/deputy_assessor", "d_ca_court", "bench", "three.deputy", new[] { "{'set':'ca_cases_heard','value':3}" }),
            ("tenured/house", "d_cr_celestine", "after", "celestine.house", new[] { "{'set':'cr_chair','value':'vane'}" }),
            ("tenured/house", "d_cr_honora", "after", "honora.house", new[] { "{'set':'cr_chair','value':'ashby'}" }),
            ("gilt/captain", "d_bw_jax", "after", "jax.captain", new[] { "{'set':'bw_turf','value':'gilt'}" }),
            ("saints/crew", "d_bw_verity", "after", "verity.voice", new[] { "{'set':'bw_static','value':'kept'}" }),
            ("saints/captain", "d_bw_verity", "after", "verity.choirmaster", new[] { "{'learn':'verity_season'}" }),
            ("pale/crew", "d_bw_nell", "again", "pale.kin", new[] { "{'set':'bw_turf','value':'peace'}" }),
            ("pale/crew", "d_sk_dray", "held", "pale.kin", new[] { "{'set':'sk_pumps','value':'seized'}" }),
            ("pale/captain", "d_bw_nell", "again", "pale.elder", new[] { "{'set':'bw_turf','value':'peace'}" }),
            ("rustmouths/captain", "d_bw_dagmar", "after", "dagmar.captain", new[] { "{'set':'bw_turf','value':'rustmouths'}" }),
            ("the_shift/committee", "d_hs_maren", "won", "maren.committee", new[] { "{'set':'hs_nils','value':'freed'}" }),
            ("concern/tenure", "d_hc_soto", "again", "soto.tenure", new[] { "{'set':'hc_offer','value':'accepted'}" }),
            ("concern/tenure", "d_hc_soto", "chairs", "soto.tenure.chairs", new[] { "{'set':'hc_offer','value':'accepted'}" }),
            ("wheel/roadkin", "d_wh_sefa", "again", "sefa.kin", new[] { "{'rep':{'faction':'wheel','respect':10}}" }),
            ("wheel/wheelborn", "d_wh_sefa", "again", "sefa.born", new[] { "{'learn':'sefa_son'}", "{'learn':'axle_fixed'}" }),
            ("menders/mender", "d_sk_ocho", "again", "ocho.mender", new[] { "{'set':'sk_organ_fitted'}" }),
        };

        [Test]
        public void WhoeverGivesARankGivesItToWhoeverEarnedItAndToNobodyElse()
        {
            foreach (var (rank, tree, node, option, first) in Givers)
            {
                var p = rank.Split('/'); var what = $"{tree}/{option}";
                bool Has(GameState g) => Factions.IsMember(g, Registry.Factions, p[0], p[1]);
                Assert.That(Asked(Of(Under(rank)), tree, node, option), first.Length == 0 ? Is.Not.Null : Is.Null, what + ": the deed comes first");
                var g = Of(Under(rank)); g.Pc.Sheet.SkillBought["medicine"] = 60; Do(g, first);
                if (Under(rank) != null) { var no = Of(); Do(no, first); Assert.That(Asked(no, tree, node, option), Is.Null, what + ": and the rank below it"); }
                Assert.That(Asked(g, tree, node, option), Is.Not.Null, what);
                var r = In(g, tree, node); r.Choose(option);
                if (!Has(g))
                {
                    // (offered: it can be put off, and it is there the next time)
                    var later = r.View().Options.Last(); Assert.That(later.Id, Does.Not.EndWith(".yes"));
                    r.Choose(later.Id); Assert.That(r.Ended && !Has(g), Is.True, what);
                    r = In(g, tree, node); Assert.That(r.View().Options.Any(o => o.Id == option && !o.Locked), Is.True, what + ": still offered");
                    r.Choose(option); r.Choose(r.View().Options[0].Id);
                }
                Assert.That(Has(g), Is.True, what);
                Assert.That(((Told)r.Host).Events.Count(e => e.Name == Ranks.Event && (string)e.Data["rank"] == p[1]), Is.EqualTo(1), what + ": and it is told");
                Assert.That(r.View().Text, Is.Not.Null.And.Not.Empty); Assert.That(r.View().Options, Is.Not.Empty);
                Assert.That(Asked(g, tree, node, option), Is.Null, what + ": once");
            }
        }

        [Test]
        public void TheCoatIsNotOfferedToTheChoirsOwn()
        {
            var g = Of("choir/sibling", "wardens/citizen"); Do(g, "{'set':'md_fines_paid'}");
            Assert.That(Asked(g, "d_md_lowe", "again", "lowe.warden"), Is.Null);
        }
    }
}
