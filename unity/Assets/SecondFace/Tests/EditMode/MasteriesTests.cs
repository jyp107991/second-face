using System;
using System.Collections.Generic;
using System.Linq;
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
    /// Every skill mastery and every trait does what its description says: a mastery is tried a point of its skill short of it and
    /// with that point, so that nothing but the mastery is between the two; a trait against nobody's. (That nothing is granted which
    /// no rule asks for is <see cref="PerksTests.EveryFlagIsAskedForSomewhere"/>.)
    /// </summary>
    public class MasteriesTests
    {
        [SetUp] public void Load() => ContentFixture.Db();
        [TearDown] public void Clean()
        {
            var g = States.NewGame("shale", 1, 1);
            Jobs.Register(g); Ruins.Register(g); Debts.Register(g, (k, a) => k);
            Registry.Dialogues.Remove("d_t"); Registry.Npcs.Remove("npc_t");
        }

        // ---- helpers

        /// <summary>A sheet's skill bought to exactly this.</summary>
        private static CharacterSheet At(CharacterSheet s, string skill, int value)
        {
            s.SkillBought[skill] = 0;
            s.SkillBought[skill] = value - Sheet.Skill(s, skill);
            Assert.That(Sheet.Skill(s, skill), Is.EqualTo(value));
            return s;
        }

        private static GameState Game(string skill = null, int value = 0, params string[] traits)
        {
            var g = States.NewGame("shale", 0, 0);
            g.Pc.Sheet = Sheet.Empty(); g.Pc.Inventory = Inv.Empty();
            foreach (var t in traits) { Assert.That(Registry.Traits.ContainsKey(t), Is.True, t); g.Pc.Sheet.Traits.Add(t); }
            if (skill != null) At(g.Pc.Sheet, skill, value);
            return g;
        }

        private static GameState Born(params string[] traits) => Game(null, 0, traits);
        private static void Give(GameState g, params (string Item, int Count)[] things) { foreach (var (item, n) in things) Inv.AddItem(g.Pc.Inventory, Inv.MakeItem(item, n)); }
        private static int Has(GameState g, string item) => Inv.CountItem(g.Pc.Inventory, item);
        private static ItemInst Hold(GameState g, string weapon, double cond = 1)
        {
            Inv.AddItem(g.Pc.Inventory, Inv.MakeItem(weapon, 1, cond));
            Inv.Equip(g.Pc.Inventory, g.Pc.Inventory.Items.FindIndex(i => i.Def == weapon));
            return g.Pc.Inventory.EquippedAt("primary");
        }

        private static CharacterSheet Joined(GameState g, string id = "npc_t")
        {
            g.World.Party.Add(id);
            g.Companions ??= new Dictionary<string, CompanionSave>();
            g.Companions[id] = new CompanionSave { Sheet = Sheet.Empty(id), Inv = Inv.Empty() };
            return g.Companions[id].Sheet;
        }

        private static BattleUnit Me(string weapon, string ammo, string skill = null, int value = 0)
        {
            var u = Arena.Unit("pc", 10, 14, false, weapon, ammo, true, 60);
            if (skill != null) At(u.C.Sheet, skill, value);
            return u;
        }

        private static BattleUnit Foe(double x, double z, string weapon = null, string ammo = null, string armour = null, string id = "foe") => Arena.Unit(id, x, z, true, weapon, ammo, armour: armour);

        private static Battle Fight(string field, uint seed, params BattleUnit[] us)
        {
            var b = new Battle(Arena.Field(field), new Rng(seed));
            b.Start(us, ourMove: true);
            Assert.That(To(b, us[0]), Is.True);
            return b;
        }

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

        private static string Raw(string key, params object[] args) => key;
        private static List<string> Verbs(Battle b, BattleUnit me, BattleUnit t) => CombatActions.OnTarget(b, me, t, Raw).Where(v => v.Action.Open).Select(v => v.Action.Id).ToList();

        // ---- guns, arcs, blades

        [Test]
        public void SteadyHandsAndDeadEye()
        {
            int Aimed(int skill) { var me = Me("w_carbine556", "a_556", "firearms", skill); return Fight("open", 3, me, Foe(20, 14)) is var b ? b.AttackAp(me, b.Units[1], "head") : 0; }
            Assert.That(Aimed(50), Is.EqualTo(Aimed(49) - 1));
            var foe = Foe(38, 14); foe.C.Sheet.Hp = 5000;
            var green = Me("w_pistol9", "a_9mm", "firearms", 99);
            Assert.That(Verbs(Fight("open", 3, green, foe), green, foe), Does.Not.Contain("deadeye"));
            var hits = 0;
            for (uint s = 1; s <= 40; s++)
            {
                var me = Me("w_pistol9", "a_9mm", "firearms", 100); var far = Foe(38, 14); far.C.Sheet.Hp = 5000;
                var b = Fight("open", s, me, far);
                Assert.That(Verbs(b, me, far), Does.Contain("deadeye"));
                Assert.That(b.Preview(me, far, ShotOptions.Snap).Chance, Is.LessThan(60), "a long shot");
                var pv = b.Preview(me, far, new ShotOptions { Aimed = CombatRules.DeadEye });
                Assert.That((pv.Chance, pv.Ap), Is.EqualTo((100, b.AttackAp(me, far))), "certain, and no dearer than any shot");
                Assert.That(pv.Hit.Reasons.Any(r => r.Key == "deadeye"), Is.True, "the card says why");
                if (b.Attack(me, far, CombatRules.DeadEye).Result.Hits.All(h => h.Hit)) hits++;
                me.C.Ap = 8;
                Assert.That(b.Preview(me, far, new ShotOptions { Aimed = CombatRules.DeadEye }).Ok, Is.False, "once a fight");
            }
            Assert.That(hits, Is.EqualTo(40));
        }

        [Test]
        public void OverchargeDoublesTheHarmAndMayBurnOutTheWeapon()
        {
            var no = Me("w_arc_pistol", "a_cell", "arc", 49); var foe = Foe(16, 14);
            Assert.That(Verbs(Fight("open", 3, no, foe), no, foe), Does.Not.Contain("overcharge"));
            int burnt = 0, tried = 300;
            for (uint s = 1; s <= tried; s++)
            {
                var me = Me("w_arc_pistol", "a_cell", "arc", 50); var t = Foe(16, 14); t.C.Sheet.Hp = 5000;
                var b = Fight("open", s, me, t);
                if (s == 1)
                {
                    Assert.That(Verbs(b, me, t), Does.Contain("overcharge"));
                    var plain = CombatRules.DamageRange(me.C, t.C); var over = CombatRules.DamageRange(me.C, t.C, new AttackOpts { Aimed = CombatRules.Overcharge });
                    Assert.That(over.Max, Is.InRange(plain.Max * 2 - 1, plain.Max * 2 + 1 + (int)Sheet.Derived(t.C.Sheet).Dt));
                }
                b.Attack(me, t, CombatRules.Overcharge);
                if (me.C.Inv.EquippedAt("primary").Cond == 0) { burnt++; Assert.That(CombatRules.CanAttack(me.C).Ok, Is.False); }
            }
            Assert.That(burnt / (double)tried, Is.InRange(0.12, 0.28));
        }

        [Test]
        public void ArcsLeapToASecondEnemy()
        {
            foreach (var skill in new[] { 99, 100 })
            {
                var me = Me("w_arc_pistol", "a_cell", "arc", skill);
                BattleUnit a = Foe(14, 14, id: "a"), near = Foe(16, 14, id: "near"), far = Foe(24, 14, id: "far");
                foreach (var u in new[] { a, near, far }) u.C.Sheet.Hp = 500;
                var b = Fight("open", 3, me, a, near, far);
                BattleHit hit = null;
                for (var i = 0; i < 20 && hit?.Result.Damage is null or 0; i++) { me.C.Ap = 8; near.C.Sheet.Hp = 500; hit = b.Attack(me, a); }
                if (!hit.Splash.Any()) Assert.That(b.Leap(hit), Is.EqualTo(skill == 100));
                Assert.That(500 - near.C.Sheet.Hp, Is.EqualTo(skill == 100 ? Math.Max(1, Num.RoundInt(hit.Result.Damage * Battle.LeapShare)) : 0));
                Assert.That(far.C.Sheet.Hp, Is.EqualTo(500), "out of its reach");
                Assert.That(hit.Splash.Any(x => x.Item1 == near), Is.EqualTo(skill == 100), "and it is shown");
            }
        }

        [Test]
        public void DisarmTakesTheWeaponFromTheirHands()
        {
            var no = Me("w_machete", null, "melee", 49); var t = Foe(11.4, 14, "w_pistol9", "a_9mm");
            Assert.That(Fight("open", 3, no, t).Disarm(no, t, out _, out _), Is.False);
            int loose = 0;
            for (uint s = 1; s <= 60; s++)
            {
                var me = Me("w_machete", null, "melee", 50); var foe = Foe(11.4, 14, "w_pistol9", "a_9mm");
                var b = Fight("open", s, me, foe);
                Assert.That(Verbs(b, me, foe), Does.Contain("disarm"));
                var ap = me.C.Ap;
                Assert.That(b.Disarm(me, foe, out var got, out _), Is.True);
                Assert.That(ap - me.C.Ap, Is.EqualTo(Battle.DisarmAp));
                Assert.That(CombatRules.WeaponOf(foe.C).item == null, Is.EqualTo(got));
                Assert.That(foe.C.Inv.Items.Any(i => i.Def == "w_pistol9"), Is.EqualTo(got), "it is on them still, for whoever looks after");
                if (got) { loose++; Assert.That(Verbs(b, me, foe), Does.Not.Contain("disarm")); }
            }
            Assert.That(loose / 60.0, Is.InRange(0.4, 0.8));
            // (whoever has another weapon takes it up)
            var armed = Foe(16, 14, "w_pistol9", "a_9mm"); Inv.AddItem(armed.C.Inv, Inv.MakeItem("w_machete")); Inv.Equip(armed.C.Inv, armed.C.Inv.Items.FindIndex(i => i.Def == "w_machete"), "secondary");
            var c = Fight("open", 3, Me("w_machete", null), armed);
            Inv.Unequip(armed.C.Inv, "primary"); armed.C.Ap = 8;
            Assert.That(c.Ai.Choose(armed).Kind, Is.EqualTo("swap"));
            var gun = Me("w_pistol9", "a_9mm", "melee", 60); var far = Foe(11.4, 14, "w_pistol9", "a_9mm");
            Assert.That(Fight("open", 3, gun, far).CanDisarm(gun, far).Ok, Is.False, "not with a gun in the hand");
        }

        // ---- charges

        [Test]
        public void SappersMakeChargesAndSpareTheirOwn()
        {
            foreach (var skill in new[] { 49, 50 })
            {
                var g = Game("explosives", skill); Give(g, ("j_powder", 3), ("j_scrap", 4), ("j_wiring", 2));
                Assert.That(Craft.Known(g, "m_expl_sapper").Count > 0, Is.EqualTo(skill == 50));
                Assert.That(Craft.Make(g, Craft.Recipes.Single(r => r.Item == "w_frag")), Is.EqualTo(skill == 50));
                Assert.That(Has(g, "w_frag"), Is.EqualTo(skill == 50 ? 1 : 0));
            }
            int Harm(int skill, bool hostile)
            {
                var sum = 0;
                for (uint s = 1; s <= 40; s++)
                {
                    var me = Me("w_carbine556", "a_556", "explosives", skill); var o = Arena.Unit("o", 20, 14, hostile); o.C.Sheet.Hp = 500;
                    var b = Fight("open", s, me, o, Foe(38, 28, id: "other"));
                    sum += b.BlastHit(o, 20, 14, 2, new[] { 20, 20 }, me, "blast");
                }
                return sum;
            }
            Assert.That(Harm(50, true), Is.EqualTo(Harm(49, true)));
            Assert.That(Harm(50, false), Is.InRange(Harm(49, false) * 0.4, Harm(49, false) * 0.55));
        }

        [Test]
        public void ShapedChargesGoThroughCoverAndLocks()
        {
            int Harm(int skill)
            {
                // (a wall between them and the blast: x 15-16, z 8-9)
                var me = Me("w_carbine556", "a_556", "explosives", skill); var o = Foe(17.4, 9, armour: "r_riot"); o.C.Sheet.Hp = 500;
                return Fight("cover", 5, me, o).BlastHit(o, 14.4, 9, 4, new[] { 40, 40 }, me, "blast");
            }
            Assert.That(Harm(100), Is.GreaterThan(Harm(99) * 1.8));
            var def = new ContainerDef { Name = "Safe", Lock = 90 };
            foreach (var skill in new[] { 99, 100 })
            {
                var g = Game("explosives", skill); Give(g, ("w_frag", 1), ("w_molotov", 1));
                Assert.That(Containers.Open(g, "shale", "t_safe", def, new Rng(1)).Open, Is.False);
                var o = Containers.Blow(g, "shale", "t_safe", def, new Rng(1));
                Assert.That(o?.Open == true, Is.EqualTo(skill == 100));
                Assert.That((Has(g, "w_frag"), Has(g, "w_molotov")), Is.EqualTo((skill == 100 ? 0 : 1, 1)), "a charge, not a bottle");
                if (skill == 100) Assert.That(Containers.Open(g, "shale", "t_safe", def, new Rng(1)).Check, Is.Null, "open for good");
            }
        }

        // ---- wounds

        [Test]
        public void TriageAndTheSurgeon()
        {
            foreach (var skill in new[] { 49, 50 })
            {
                var g = Game("medicine", skill); var mate = Joined(g);
                mate.Hp = 0; Party.ReviveDowned(mate, (int)g.Minutes);
                Assert.That(Camp.Triage(g), Is.EqualTo(skill == 50 ? 1 : 0));
                Assert.That(mate.Effects.Any(e => e.Id == "downed"), Is.EqualTo(skill == 49));
                g.Pc.Sheet.Crippled["legL"] = true; mate.Crippled["armR"] = true;
                Assert.That(Camp.Rest(g, 3).Set, Is.EqualTo(0), "not in an hour or two");
                Assert.That(Camp.Rest(g, 6).Set, Is.EqualTo(skill == 50 ? 2 : 0));
                Assert.That(Camp.Crippled(g).Count, Is.EqualTo(skill == 50 ? 0 : 2));
            }
            // (one of the company knowing how will do)
            var led = Game(); At(Joined(led), "medicine", 50); led.Pc.Sheet.Crippled["legL"] = true;
            Assert.That(Camp.Rest(led, 6).Set, Is.EqualTo(1));

            Assert.That(Surgery.Self(Game("medicine", 99)), Is.Null);
            var own = Game("medicine", 100); Give(own, ("ci_ch_eye_scope", 1));
            var me = Surgery.Self(own);
            var offer = Surgery.Offers(own, Surgery.Own, me).Single();
            Assert.That((offer.Total, own.Pc.Inventory.Tolls), Is.EqualTo((0, 0)));
            Assert.That(offer.Risk, Is.EqualTo(Chrome.SurgeryRisk(offer.Def, 100, Sheet.Attr(own.Pc.Sheet, "grit"))), "at their own Medicine");
            Assert.That(Surgery.Perform(own, Surgery.Own, me, offer, 1, 0.9).Outcome, Is.EqualTo("clean"));
            own.Pc.Sheet.Chrome["eyes"].Condition = 0.5;
            Assert.That(Surgery.Repair(own, me, "eyes").Ok, Is.True);
            Assert.That(own.Pc.Sheet.Chrome["eyes"].Condition, Is.EqualTo(1));
            Assert.That(Surgery.Remove(own, me, "eyes").Ok, Is.True);
            Assert.That(Has(own, "ci_ch_eye_scope"), Is.EqualTo(1));
        }

        // ---- gear and machines

        [Test]
        public void JuryRigsAndMachinists()
        {
            foreach (var skill in new[] { 49, 50 })
            {
                var g = Game("mechanics", skill); Give(g, ("j_scrap", 9)); var w = Hold(g, "w_pistol9", 0.35);
                Assert.That(Camp.Mend(g, "primary"), Is.EqualTo(skill == 50));
                Assert.That((w.Cond.Value, Has(g, "j_scrap")), Is.EqualTo(skill == 50 ? (0.55, 6) : (0.35, 9)).Within(1e-9));
                if (skill < 50) continue;
                Assert.That(Camp.Mend(g, "primary"), Is.True); Assert.That(w.Cond, Is.EqualTo(Camp.ScrapUpTo).Within(1e-9));
                Assert.That(Camp.Mend(g, "primary"), Is.False, "as far as scrap goes");
                Give(g, ("t_repair", 1)); Assert.That(Camp.Mend(g, "primary"), Is.True);
                Assert.That((w.Cond.Value, Has(g, "j_scrap")), Is.EqualTo((1.0, 3)), "a kit before scrap");
            }
            foreach (var skill in new[] { 99, 100 })
            {
                var g = Game("mechanics", skill); Give(g, ("t_repair", 2), ("j_scrap", 4)); var w = Hold(g, "w_pistol9", 0.2);
                Assert.That(Camp.Mend(g, "primary"), Is.True);
                Assert.That(w.Cond.Value, Is.EqualTo(skill == 100 ? 1 : 0.55).Within(1e-9));
                w.Cond = 1; Inv.Wear(g.Pc.Sheet, w, 10);
                Assert.That(1 - w.Cond.Value, Is.EqualTo((skill == 100 ? 5.0 : 10.0) / Items.Def("w_pistol9").Weapon.Durability).Within(1e-9));
                var value = Inv.ItemValue(w);
                Assert.That(Camp.Rework(g, "primary"), Is.EqualTo(skill == 100));
                Assert.That(Inv.ItemValue(w), Is.EqualTo(value), "worth no more to a trader");
                Assert.That(Camp.CanRework(g, "primary"), Is.False, "once");
                if (skill == 100) Assert.That(w.Clone().Worked, Is.EqualTo(Inv.Reworked), "and it stays so");
            }
            var me = Me("w_bolt308", "a_308"); var foe = Foe(16, 14);
            var was = CombatRules.DamageRange(me.C, foe.C); me.C.Inv.EquippedAt("primary").Worked = Inv.Reworked;
            Assert.That(CombatRules.DamageRange(me.C, foe.C).Max, Is.GreaterThan(was.Max * 1.1));
            var card = Pack.Stats(me.C.Inv.EquippedAt("primary")).Single(s => s.Key == "damage");
            Assert.That(card.To, Is.EqualTo(Items.Def("w_bolt308").Weapon.Dmg[1] * Inv.Reworked).Within(1e-9), "the pack says so");
        }

        [Test]
        public void MachinesHideNothingAndLocksOpenToScience()
        {
            var def = new ContainerDef { Name = "Safe", Lock = 45 };
            foreach (var skill in new[] { 49, 50 })
            {
                var g = Game("science", skill);
                Assert.That(Containers.Open(g, "shale", "t_lock", def, new Rng(1)).Picked, Is.EqualTo(skill == 50));
                foreach (var (what, sees) in new[] { (new PassiveDef { Skill = "mechanics", Dc = 90 }, true), (new PassiveDef { Skill = "science", Dc = 90 }, true), (new PassiveDef { Attr = "senses", Dc = 90 }, false) })
                    Assert.That(Talents.Notices(g, "narrator", what, 10), Is.EqualTo(skill == 50 && sees), what.Skill ?? what.Attr);
                Assert.That(Talents.Notices(g, Registry.Npcs.Keys.First(), new PassiveDef { Skill = "science", Dc = 90 }, 10), Is.False, "people are not machines");
            }
            foreach (var skill in new[] { 99, 100 })
            {
                var g = Game("science", skill);
                Assert.That(Talents.Skill(g, "narrator", "mechanics"), skill == 100 ? Is.EqualTo(100) : Is.LessThan(40));
                Assert.That(Talents.Skill(g, "narrator", "security"), skill == 100 ? Is.EqualTo(100) : Is.LessThan(40));
                Assert.That(Talents.Skill(g, Registry.Npcs.Keys.First(), "mechanics"), Is.LessThan(40), "nobody's knee is a lock");
                g.Pc.Sheet.Chrome = new Dictionary<string, InstalledChrome> { ["legs"] = new() { Id = "ch_legs_spring", Condition = 1, UpkeepDue = 1 }, ["neural"] = new() { Id = "ch_neural_reflex", Condition = 1, UpkeepDue = 1 } };
                Assert.That(Chrome.TickUpkeep(g.Pc.Sheet, 9, _ => false).Count == 0, Is.EqualTo(skill == 100));
            }
            var worn = new Dictionary<string, InstalledChrome> { ["neural"] = new() { Id = "ch_neural_regent", Condition = 0, UpkeepDue = 1 }, ["legs"] = new() { Id = "ch_legs_spring", Condition = 0 } };
            CharacterSheet before = At(Sheet.Empty(), "science", 99), after = At(Sheet.Empty(), "science", 100); before.Chrome = after.Chrome = worn;
            Assert.That(Chrome.DriftBaseline(after, 5), Is.InRange(Chrome.DriftBaseline(before, 5) / 2.0 - 1, Chrome.DriftBaseline(before, 5) / 2.0 + 1));
        }

        [Test]
        public void SalvagersTakeTheLockAndTrapsmithsTurnTraps()
        {
            foreach (var skill in new[] { 49, 50 })
            {
                var g = Game("security", skill);
                var o = Containers.Open(g, "shale", "t_a", new ContainerDef { Name = "Box", Lock = 20 }, new Rng(1));
                Assert.That((o.Parts.Count, Has(g, "j_scrap"), Has(g, "j_wiring"), Has(g, "j_electronics")), Is.EqualTo(skill == 50 ? (2, 1, 1, 0) : (0, 0, 0, 0)));
            }
            Assert.That(Containers.PartsOf(60).Any(p => p.Item == "j_electronics"), Is.True, "a good lock has boards in it");
            foreach (var skill in new[] { 99, 100 })
            {
                var me = Me("w_carbine556", "a_556", "security", skill); BattleUnit near = Foe(22, 14, id: "near"), next = Foe(10, 26, id: "next"), far = Foe(38, 14, id: "far");
                near.C.Sheet.Hp = 500;
                var b = new Battle(Arena.Field("open"), new Rng(3)); b.Start(new[] { me, near, next, far });
                b.SetTraps();
                Assert.That(b.Mines.Count, Is.EqualTo(skill == 100 ? 2 : 0));
                if (skill < 100) continue;
                Assert.That(b.Mines.Select(m => Math.Round(Tactics.Dist(m.X, m.Z, 10, 14))), Is.EquivalentTo(new[] { 6.0, 6.0 }), "half way to each of the two nearest");
                var again = new Battle(Arena.Field("open"), new Rng(3)); again.Restore(b.Snapshot(), new[] { me, near, next, far });
                Assert.That(again.Mines.All(m => m.Rigged), Is.True, "kept with the fight");
                near.C.Ap = 12; b.WalkTo(near, 11, 14);
                Assert.That(near.C.Sheet.Hp, Is.LessThan(500));
                b.LiftMines();
                Assert.That(Inv.CountItem(me.C.Inv, Battle.TrapItem), Is.EqualTo(0), "they were never the player's to carry off");
            }
        }

        // ---- out of sight

        [Test]
        public void PlantedChargesGoOffOnThem()
        {
            foreach (var skill in new[] { 49, 50 })
            {
                var me = Me("w_pistol9", "a_9mm", "stealth", skill); Inv.AddItem(me.C.Inv, Inv.MakeItem("w_frag", 2));
                var foe = Foe(11.4, 14, "w_pistol9", "a_9mm"); foe.C.Sheet.Hp = 500;
                var b = new Battle(Arena.Field("open"), new Rng(3)); b.Start(new[] { me, foe }, ourMove: true);
                Assert.That(To(b, me), Is.True);
                Assert.That(b.CanPlant(me, foe).Ok, Is.False, "they are looking");
                b.Surprise(new[] { foe });
                Assert.That(Verbs(b, me, foe).Contains("plant"), Is.EqualTo(skill == 50));
                Assert.That(b.Plant(me, foe), Is.EqualTo(skill == 50));
                Assert.That(Inv.CountItem(me.C.Inv, "w_frag"), Is.EqualTo(skill == 50 ? 1 : 2));
                Assert.That(b.CanPlant(me, foe).Ok, Is.False, "one is enough");
                b.EndTurn(); b.NextTurn();
                Assert.That(foe.C.Sheet.Hp < 500 - 15, Is.EqualTo(skill == 50));
                var hp = foe.C.Sheet.Hp;
                Assert.That(Status.Has(foe.C, Status.Planted), Is.False);
                To(b, me); To(b, me);
                Assert.That(foe.C.Sheet.Hp, Is.EqualTo(hp), "once");
            }
        }

        [Test]
        public void VanishingFromAFight()
        {
            foreach (var skill in new[] { 99, 100 })
            {
                // (a wall between them: x 15-16, z 8-9)
                var me = Me("w_pistol9", "a_9mm", "stealth", skill); me.Place(13.5, 9);
                var foe = Foe(19, 9, "w_pistol9", "a_9mm");
                var b = Fight("cover", 3, me, foe);
                Assert.That(CombatActions.StanceChoices(b, me, Raw).Any(a => a.Id == "hide" && a.Open), Is.EqualTo(skill == 100));
                Assert.That(b.Hide(me), Is.EqualTo(skill == 100), "out of sight");
                if (skill < 100) continue;
                b.Reveal(me); me.C.Ap = 8; me.Place(13.5, 14); foe.Place(24, 14); b.ClearTurnCaches();
                Assert.That(b.Sees(foe, me), Is.True);
                Assert.That(b.Hide(me), Is.True, "in plain view, once");
                b.Reveal(me); me.C.Ap = 8;
                Assert.That(b.Hide(me), Is.False);
                var near = Me("w_pistol9", "a_9mm", "stealth", 100); Assert.That(Fight("open", 3, near, Foe(12, 14)).Hide(near), Is.False, "not under their noses");
            }
        }

        // ---- talk

        /// <summary>A person, with one node of choices, the first of them a Speech check.</summary>
        private static DialogueRunner Talk(GameState g, int dc = 20, string fail = null)
        {
            Registry.Npcs["npc_t"] = new NpcDef { Id = "npc_t", Name = "T" };
            JArray Fx(string json) => json == null ? null : JArray.Parse(json);
            var d = new DialogueDef
            {
                Id = "d_t", Owner = "npc_t", Start = new List<StartDef> { new() { Node = "a" } },
                Nodes = new Dictionary<string, NodeDef>
                {
                    ["a"] = new()
                    {
                        Text = "a", Options = new List<OptionDef>
                        {
                            new() { Id = "ask", Text = "ask", Check = new CheckDef { Skill = "speech", Dc = dc }, Effects = Fx("[{\"trust\":{\"npc\":\"npc_t\",\"by\":10}}]"), FailEffects = Fx(fail), Next = "b", Fail = "b" },
                            new() { Id = "kind", Text = "kind", Next = "b" },
                            new() { Id = "bye", Text = "bye", Exit = true },
                        },
                    },
                    ["b"] = new()
                    {
                        Text = "b", Effects = Fx("[{\"approval\":{\"companion\":\"npc_c\",\"by\":-5}},{\"approval\":{\"companion\":\"npc_away\",\"by\":5}}]"),
                        Options = new List<OptionDef> { new() { Id = "back", Text = "back", Next = "a", Repeat = true } },
                    },
                },
            };
            Registry.Dialogues["d_t"] = d;
            return new DialogueRunner(d, g);
        }

        [Test]
        public void ReadingTheRoom()
        {
            var no = Game("speech", 49); Joined(no, "npc_c");
            Assert.That(Talk(no).View().Options.All(o => o.Taken == null), Is.True);
            var g = Game("speech", 50); Joined(g, "npc_c");
            var o = Talk(g).View().Options;
            Assert.That(o[0].Taken, Is.EqualTo(new[] { ("npc_t", 10.0), ("npc_c", -5.0) }), "the one spoken to, and whoever is there; not whoever is not");
            Assert.That(o[1].Taken, Is.EqualTo(new[] { ("npc_c", -5.0) }));
            Assert.That(o[2].Taken, Is.Empty);
            var hard = Talk(g, 90, "[{\"trust\":{\"npc\":\"npc_t\",\"by\":-3}}]").View().Options[0];
            Assert.That(hard.Taken[0], Is.EqualTo(("npc_t", -3.0)), "as the check stands");
        }

        [Test]
        public void TheLastWordAndWhatAParleyTakes()
        {
            foreach (var skill in new[] { 99, 100 })
            {
                var me = Me("w_pistol9", "a_9mm", "speech", skill); BattleUnit a = Foe(20, 14, "w_pistol9", "a_9mm", id: "a"), c = Foe(20, 16, "w_pistol9", "a_9mm", id: "c");
                var b = Fight("open", 3, me, a, c);
                var ap = me.C.Ap;
                Assert.That(Verbs(b, me, a).Contains("parley"), Is.EqualTo(skill == 100));
                Assert.That(b.Parley(me), Is.EqualTo(skill == 100));
                Assert.That((me.C.Ap, b.Outcome), Is.EqualTo((ap, skill == 100 ? "truce" : null)), "free");
            }
            // (with the perk: 90 for ordinary people fresh to a fight, 60 or less once it goes badly for them)
            int Need(int foes, int ours, double hp)
            {
                var us = new List<BattleUnit> { Me("w_pistol9", "a_9mm") }; us[0].C.Sheet.Perks["peacemaker"] = 1;
                for (var i = 1; i < ours; i++) us.Add(Arena.Unit("mate" + i, 8, 10 + i * 2, false));
                for (var i = 0; i < foes; i++) { var f = Foe(20, 10 + i * 2, "w_pistol9", "a_9mm", id: "f" + i); f.C.Morale = CombatRules.InitialMorale(); f.C.Sheet.Hp = (int)(Sheet.Derived(f.C.Sheet).MaxHp * hp); us.Add(f); }
                return Fight("open", 3, us.ToArray()).CanParley(us[0]).Need;
            }
            Assert.That(Need(2, 1, 1), Is.EqualTo(90)); Assert.That(Need(2, 2, 1), Is.EqualTo(90));
            Assert.That(Need(2, 3, 1), Is.EqualTo(60), "outnumbered");
            Assert.That(Need(2, 1, 0.4), Is.EqualTo(60), "badly hurt");
            Assert.That(Need(1, 3, 0.4), Is.EqualTo(30), "both");
        }

        // ---- trade and work

        [Test]
        public void AppraisersSellAnythingToAnybody()
        {
            var picky = new MerchantDef(new[] { "junk" }, 500, 3);
            foreach (var skill in new[] { 49, 50 })
            {
                var g = Game("barter", skill); Give(g, ("c_knitkit", 1));
                var c = Barter.Context(g, picky, null);
                Assert.That(Barter.Appraises(g.Pc.Sheet), Is.EqualTo(skill == 50));
                Assert.That(Barter.MerchantBuys(picky, "c_knitkit", c), Is.EqualTo(skill == 50));
                var deal = new Deal(); deal.Sell.Add(new DealLine(0, 1));
                Assert.That(Barter.Execute(g.Pc.Inventory, new MerchantState { Cash = 500 }, picky, deal, c, 1).Ok, Is.EqualTo(skill == 50));
                Assert.That(g.Pc.Inventory.Tolls > 0, Is.EqualTo(skill == 50));
            }
        }

        [Test]
        public void ContractsPayMoreAndThereIsOneMoreOfThem()
        {
            var papers = new List<int>();
            foreach (var (skill, perk, raise) in new[] { (99, false, (double?)null), (100, false, 1.25), (100, true, 1.5) })
            {
                var g = Game("barter", skill); if (perk) g.Pc.Sheet.Perks["negotiator"] = 1;
                Jobs.Sync(g);
                var nails = g.World.Boards.Values.First();
                papers.Add(nails.Count(n => n.Paper != null));
                var paper = nails[0].Paper;
                Assert.That(Jobs.Take(g, paper.Id), Is.True);
                Assert.That(paper.Raise, Is.EqualTo(raise));
                foreach (var r in Jobs.TwistOf(paper).Results.Values.Where(r => r.Pay != null))
                {
                    var got = Jobs.PayOf(paper, r); paper.Raise = null; var anybody = Jobs.PayOf(paper, r); paper.Raise = raise;
                    Assert.That(got, Is.EqualTo((int)Math.Round(anybody * (raise ?? 1), MidpointRounding.AwayFromZero)));
                }
            }
            Assert.That(papers[1], Is.EqualTo(papers[0] + 1));
        }

        // ---- the road

        [Test]
        public void TrackersFindWhatIsOffTheRoadAndSeeWhoWaits()
        {
            var m = Registry.WorldMap; var most = 0;
            foreach (var road in m.Routes)
            {
                List<Discovery> Seen(int skill) => Roads.DiscoveriesOnLeg(Game("survival", skill), m, new TripLeg { From = road.A, To = road.B, Mode = "foot" }, _ => false);
                var with = Seen(50); var without = Seen(49);
                Assert.That(without.All(d => with.Any(x => x.Id == d.Id)), Is.True);
                Assert.That(with.All(d => d.Km <= Roads.TracksKm), Is.True);
                most = Math.Max(most, with.Count - without.Count);
            }
            Assert.That(most, Is.GreaterThan(0), "something more is found somewhere");
            foreach (var skill in new[] { 49, 50 })
            {
                var g = Game("survival", skill); g.Minutes = 10 * 1440 + 12 * 60;
                var spotted = false;
                for (uint s = 1; s < 80 && !spotted; s++)
                {
                    var r = Journey.Go(g, m, "drywells", new Trip { Legs = new List<TripLeg> { new() { From = "shale", To = "drywells", Mode = "foot", Hours = 4, Risk = 1, Enter = 0, Leave = 1 } } }, new Rng(s));
                    if (r.Stop is not { Npcs: { Count: > 0 } }) continue;
                    Assert.That(r.Stop.Spotted, Is.EqualTo(skill == 50));
                    spotted = true;
                }
                Assert.That(spotted, Is.True, "somebody waited on one of the roads");
            }
        }

        [Test]
        public void TheWastebornLiveOffTheLand()
        {
            foreach (var skill in new[] { 99, 100 })
            {
                var g = Game("survival", skill); var mate = Joined(g); Give(g, ("c_water", 1), ("c_jerky", 1));
                g.Pc.Sheet.Hp = mate.Hp = 1;
                var leg = new TripLeg { From = "shale", To = "drywells", Mode = "foot", Hours = 6, Risk = 0, Enter = 0, Leave = 1 };
                Journey.Go(g, Registry.WorldMap, "drywells", new Trip { Legs = new List<TripLeg> { leg } }, new Rng(1), quiet: true);
                var mended = Math.Min(Sheet.Derived(mate).MaxHp, 1 + Num.RoundInt(Sheet.Derived(mate).HealRate * 6));
                Assert.That(mate.Hp, Is.EqualTo(skill == 100 ? mended : 1)); Assert.That(g.Pc.Sheet.Hp > 1, Is.EqualTo(skill == 100));
                var r = Camp.Rest(g, 8);
                Assert.That(r.Water && r.Food, Is.True);
                Assert.That((Has(g, "c_water"), Has(g, "c_jerky")), Is.EqualTo(skill == 100 ? (1, 1) : (0, 0)));
            }
        }

        // ---- traits

        [Test]
        public void WhatWearsOffWearsOff()
        {
            var g = Game(); var mate = Joined(g); Give(g, ("c_kick", 1));
            Inv.UseConsumable(g.Pc.Inventory, 0, g.Pc.Sheet, (int)g.Minutes, () => 1);
            mate.Hp = 0; Party.ReviveDowned(mate, (int)g.Minutes);
            g.Minutes += 59; Elapsed.Step(g);
            Assert.That(g.Pc.Sheet.Effects.Any(e => e.Id == "kick"), Is.True);
            g.Minutes += 1; Elapsed.Step(g);
            Assert.That(g.Pc.Sheet.Effects.Any(e => e.Id == "kick"), Is.False);
            Assert.That(mate.Effects.Any(e => e.Id == "downed"), Is.True);
            g.Minutes += 24 * 60; Elapsed.Step(g);
            Assert.That(mate.Effects, Is.Empty);
        }

        [Test]
        public void NightOwlsAndTheCisternPale()
        {
            (int Senses, int Wits, int Reflex) At(string trait, int hour, bool indoors, bool mate = false)
            {
                var g = Born(); var s = mate ? Joined(g) : g.Pc.Sheet; s.Traits.Clear(); if (trait != null) s.Traits.Add(trait);
                g.Minutes = 5 * 1440 + (hour + 12) % 24 * 60; Elapsed.Step(g, null, !indoors);   // (from the other half of the day)
                g.Minutes = 6 * 1440 + hour * 60; Elapsed.Step(g, null, indoors); Elapsed.Step(g, null, indoors);
                Assert.That(s.Effects.Count, Is.LessThanOrEqualTo(1));
                return (Sheet.Attr(s, "senses"), Sheet.Attr(s, "wits"), Sheet.Attr(s, "reflex"));
            }
            Assert.That(At(null, 12, false), Is.EqualTo((5, 5, 5)));
            Assert.That(At("night_owl", 23, false), Is.EqualTo((6, 6, 5)));
            Assert.That(At("night_owl", 12, true), Is.EqualTo((4, 4, 5)));
            Assert.That(At("night_owl", 23, false, true), Is.EqualTo((6, 6, 5)), "a companion's nature is their own");
            Assert.That(At("cistern_pale", 12, false), Is.EqualTo((4, 5, 4)), "under the open sky");
            Assert.That(At("cistern_pale", 12, true), Is.EqualTo((6, 5, 5)), "under a roof");
            Assert.That(At("cistern_pale", 23, false), Is.EqualTo((5, 5, 5)), "at night, as anybody");
            int Aim(bool indoor, bool pale)
            {
                var me = Me("w_pistol9", "a_9mm"); if (pale) me.C.Sheet.Traits.Add("cistern_pale");
                return CombatRules.HitChance(me.C, Foe(16, 14).C, new AttackOpts { Distance = 20, Ctx = new CombatContext { Indoor = indoor } });
            }
            Assert.That(Aim(true, true) - Aim(true, false), Is.EqualTo(10));
            Assert.That(Aim(false, true), Is.EqualTo(Aim(false, false)));
        }

        [Test]
        public void GluttonsEatTwiceAndQuickBloodIsQuick()
        {
            int Eaten(int hours, params string[] traits) { var g = Born(traits); Give(g, ("c_jerky", 5), ("c_water", 5)); Camp.Rest(g, hours); return 5 - Has(g, "c_jerky"); }
            Assert.That((Eaten(2), Eaten(3), Eaten(6), Eaten(12)), Is.EqualTo((0, 0, 1, 1)));
            Assert.That((Eaten(2, "glutton"), Eaten(3, "glutton"), Eaten(6, "glutton"), Eaten(12, "glutton")), Is.EqualTo((0, 1, 2, 2)));
            var starved = Born("glutton"); Give(starved, ("c_jerky", 1), ("c_water", 1));
            Assert.That(Camp.Rest(starved, 6).Food, Is.False, "one is half of what they need");
            int Heals(string item, params string[] traits) { var g = Born(traits); g.Pc.Sheet.Hp = 1; Give(g, (item, 1)); return Inv.UseConsumable(g.Pc.Inventory, 0, g.Pc.Sheet, 0, () => 1).Healed; }
            Assert.That(Heals("c_dk_soup", "glutton"), Is.EqualTo(Num.RoundInt(Heals("c_dk_soup") * 1.5)));
            Assert.That(Heals("c_knitkit", "glutton"), Is.EqualTo(Heals("c_knitkit")), "food, not dressings");
            int Until(string trait, string perk) { var g = Born(trait == null ? Array.Empty<string>() : new[] { trait }); if (perk != null) g.Pc.Sheet.Perks[perk] = 1; Give(g, ("c_kick", 1)); Inv.UseConsumable(g.Pc.Inventory, 0, g.Pc.Sheet, 0, () => 1); return g.Pc.Sheet.Effects.Single(e => e.Id == "kick").Until.Value; }
            Assert.That((Until(null, null), Until("fast_metabolism", null), Until("fast_metabolism", "chemist")), Is.EqualTo((60, 30, 60)));
        }

        [Test]
        public void SweetTalkersAreRememberedForIt()
        {
            (double Trust, double Approval, int Next) Fail(params string[] traits)
            {
                var g = Born(traits); At(g.Pc.Sheet, "speech", 30); Joined(g, "npc_c");
                var r = Talk(g, 60, "[{\"trust\":{\"npc\":\"npc_t\",\"by\":-4}},{\"approval\":{\"companion\":\"npc_c\",\"by\":-6}}]");
                Assert.That(r.Choose("ask"), Is.False);
                var again = Talk(g, 60).View().Options[0].CheckLabel;
                return (g.World.RelationWith("npc_t").Trust, g.World.Approval["npc_c"], int.Parse(again.Split(' ').Last()));
            }
            var (t, a, n) = Fail(); var (tt, ta, tn) = Fail("sweet_talker");
            Assert.That((tt - t, ta - a, tn - n), Is.EqualTo((-4 - Talents.Caught, -6.0, Talents.Remembered)));
            var liar = Born("sweet_talker"); liar.Pc.Sheet.Perks["liar"] = 1; At(liar.Pc.Sheet, "speech", 30);
            Assert.That(Talk(liar, 60, "[{\"trust\":{\"npc\":\"npc_t\",\"by\":-4}}]").Choose("ask"), Is.False);
            Assert.That(liar.World.Memories.ContainsKey("npc_t"), Is.False, "one who does it for a living leaves nothing to remember");
        }

        [Test]
        public void ColdHeartsAndSoftTouches()
        {
            (double Trust, double Theirs, double Approval, double Lost) Gains(params string[] traits)
            {
                var g = Born(traits); Joined(g, "npc_c"); g.World.Approval["npc_away"] = 0;
                Logic.Apply(JArray.Parse("[{\"trust\":{\"npc\":\"npc_t\",\"by\":10}},{\"trust\":{\"npc\":\"npc_c\",\"by\":10}},{\"approval\":{\"companion\":\"npc_c\",\"by\":10}},{\"approval\":{\"companion\":\"npc_d\",\"by\":-10}}]"), g);
                return (g.World.RelationWith("npc_t").Trust, g.World.RelationWith("npc_c").Trust, g.World.Approval["npc_c"], g.World.Approval["npc_d"]);
            }
            Assert.That(Gains(), Is.EqualTo((10.0, 10.0, 10.0, -10.0)));
            Assert.That(Gains("cold_heart"), Is.EqualTo((10.0, 6.0, 6.0, -10.0)), "companions, and only what is won");
            Assert.That(Gains("soft_touch"), Is.EqualTo((12.5, 12.5, 12.5, -10.0)));
            int Aim(double morale, bool creature, bool soft)
            {
                var me = Me("w_pistol9", "a_9mm"); if (soft) me.C.Sheet.Traits.Add("soft_touch"); var foe = Foe(16, 14); foe.C.Morale = morale; if (creature) foe.C.Natural = Arena.Bite;
                return CombatRules.HitChance(me.C, foe.C, new AttackOpts { Distance = 20 });
            }
            Assert.That(Aim(10, false, true) - Aim(10, false, false), Is.EqualTo(-10), "somebody running or begging");
            Assert.That(Aim(60, false, true), Is.EqualTo(Aim(60, false, false)));
            Assert.That(Aim(10, true, true), Is.EqualTo(Aim(10, true, false)), "an animal is not somebody");
        }

        [Test]
        public void ScroungersFindMoreOfTheirOwn()
        {
            int Found(string trait, string perk)
            {
                var n = 0;
                for (uint s = 1; s <= 30; s++) { var g = Born(trait == null ? Array.Empty<string>() : new[] { trait }); if (perk != null) g.Pc.Sheet.Perks[perk] = 1; var inv = Inv.Empty(); Containers.Scavenge(g, inv, new Rng(s)); n += Inv.CountItem(inv, "j_scrap"); }
                return n;
            }
            Assert.That(Found(null, null), Is.EqualTo(0));
            Assert.That(Found("scrounger", null), Is.GreaterThanOrEqualTo(30));
            Assert.That(Found("scrounger", "scavenger"), Is.GreaterThanOrEqualTo(60), "the perk is worth having to one who has the trait");
        }

        [Test]
        public void AnOldDebtGivesFirstAndIsAskedForLater()
        {
            string W(string k, object[] a) => k + string.Concat(a.Select(x => " " + x));
            GameState Start(string trait, int level)
            {
                var g = trait == null ? Born() : Born(trait);
                Debts.Start(g); g.Pc.Sheet.Level = level; Debts.Register(g, W);
                return g;
            }
            Assert.That((Start(null, 5).Pc.Inventory.Tolls, Start(null, 5).Pc.Inventory.Items.Count), Is.EqualTo((0, 0)));
            Assert.That(Start("old_debts", 1).Pc.Inventory.Tolls, Is.EqualTo(40)); Assert.That(Has(Start("old_debts", 1), "c_knitkit"), Is.EqualTo(1));

            var leg = new TripLeg { From = "shale", To = "drywells", Mode = "foot", Hours = 4, Risk = 0, Enter = 0, Leave = 1 };
            RoadEncounterDef Meet(GameState g) { for (uint s = 1; s < 30; s++) if (Roads.Roll(g, Registry.WorldMap, leg, Registry.RoadEncounters, new Rng(s)) is { } e) return e; return null; }
            Assert.That(Meet(Start(null, 9)), Is.Null); Assert.That(Meet(Start("old_debts", Debts.From - 1)), Is.Null, "not yet anybody worth finding");
            var debtor = Start("old_debts", 7);
            var met = Meet(debtor);
            Assert.That(met?.Id, Is.EqualTo(Debts.Encounter)); Assert.That(met.Npcs.Count, Is.EqualTo(2));
            Assert.That(met.Map, Is.Not.Null); Assert.That(met.Npcs.All(n => Registry.Maps[met.Map].Spots.ContainsKey(n.Spot)), Is.True, "they stand somewhere");
            var they = met.Npcs.Select(n => Registry.Npcs[n.Def]).ToList();
            Assert.That(they.All(n => n.Level == 7 && n.Equip.Count > 0 && !Logic.Test(n.HostileIf, debtor)), Is.True, "armed, and not at once hostile");
            var names = they.Select(n => n.Name).ToList(); Assert.That(names.Distinct().Count(), Is.EqualTo(2));
            debtor.Pc.Sheet.Level = 12; Debts.Register(debtor, W);
            Assert.That(met.Npcs.Select(n => (Registry.Npcs[n.Def].Name, Registry.Npcs[n.Def].Level)), Is.EqualTo(names.Select(n => (n, 7))), "the same two after a load");

            (int Tolls, bool Fight) Settle(string option, int tolls, int speech)
            {
                var g = Start("old_debts", 7); g.Pc.Inventory.Tolls = tolls; At(g.Pc.Sheet, "speech", speech);
                var r = new DialogueRunner(Registry.Dialogues[Debts.Tree], g); r.Choose(option);
                Assert.That(Meet(g), Is.Null, "once met, never again");
                return (g.Pc.Inventory.Tolls, Logic.Test(Registry.Npcs["npc_debt_1"].HostileIf, g));
            }
            Assert.That(Settle("debt_pay", 200, 20), Is.EqualTo((200 - Debts.Owed, false)));
            Assert.That(Settle("debt_half", 200, Debts.TalkDc), Is.EqualTo((200 - Debts.Owed / 2, false)));
            Assert.That(Settle("debt_half", 200, Debts.TalkDc - 1), Is.EqualTo((200, false)));
            Assert.That(Settle("debt_refuse", 200, 20), Is.EqualTo((200, true)));
            var poor = Start("old_debts", 7); poor.Pc.Inventory.Tolls = 10;
            Assert.That(new DialogueRunner(Registry.Dialogues[Debts.Tree], poor).View().Options.Select(o => o.Id), Is.EqualTo(new[] { "debt_refuse" }), "with nothing to pay with there is always the other way");
        }

        [Test]
        public void OneHandedPeopleFightOneHanded()
        {
            int Aim(string weapon, string ammo, bool one) { var me = Me(weapon, ammo, "firearms", 60); if (one) me.C.Sheet.Traits.Add("one_hand"); return CombatRules.HitChance(me.C, Foe(16, 14).C, new AttackOpts { Distance = 6 }); }
            Assert.That(Aim("w_pistol9", "a_9mm", true) - Aim("w_pistol9", "a_9mm", false), Is.EqualTo(15));
            Assert.That(Aim("w_carbine556", "a_556", true) - Aim("w_carbine556", "a_556", false), Is.EqualTo(-40));
        }
    }
}
