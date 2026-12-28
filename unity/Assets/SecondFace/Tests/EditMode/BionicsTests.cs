using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core;
using SecondFace.Core.Combat;
using SecondFace.Core.Content;
using SecondFace.Core.Inventory;
using SecondFace.Core.Npc;
using SecondFace.Core.Scene;
using SecondFace.Core.State;
using SecondFace.Core.Stats;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>
    /// The implants in a fight and Drift as their price (COMBAT.md C8): every ability the catalogue sells acts, each rule with the piece
    /// against the same rule without it; what a use costs, what an episode is and is not; the AI that uses them; the saves that keep
    /// them. <see cref="EveryAbilityInTheCatalogueActs"/> fails when a piece is sold for something nothing does.
    /// </summary>
    public class BionicsTests
    {
        [SetUp] public void Load() { ContentFixture.Db(); Arena.Kit(); }
        [TearDown] public void Clean() => Arena.Forget("w_smoke_t", "w_flash_t", "w_chem_t");

        // ---- the scene: a field, the player at (10, 14), whoever else -------------------------------------------------------

        private static BattleUnit Wire(BattleUnit u, params string[] pieces)
        {
            foreach (var id in pieces)
            {
                Assert.That(Registry.Chrome.ContainsKey(id), Is.True, id);
                Assert.That(Chrome.Install(u.C.Sheet, id, 1, 100, 5, 0.99), Is.EqualTo("clean"));
            }
            return u;
        }

        private static BattleUnit Me(string weapon, string ammo, params string[] pieces) => Wire(Arena.Unit("pc", 10, 14, false, weapon, ammo, true, 60), pieces);
        private static BattleUnit Foe(double x, double z, string weapon = null, string ammo = null, string armour = null, string id = "foe", string kind = null) => Arena.Unit(id, x, z, true, weapon, ammo, armour: armour, archetype: kind);

        private static Battle Fight(GridField field, uint seed, params BattleUnit[] us)
        {
            var b = new Battle(field, new Rng(seed));
            b.Start(us, ourMove: true);
            Assert.That(To(b, us[0]), Is.True);
            us[0].C.Ap = 8;
            return b;
        }

        private static Battle Fight(string field, uint seed, params BattleUnit[] us) => Fight(Arena.Field(field), seed, us);

        private static bool To(Battle b, BattleUnit u)
        {
            for (var i = 0; i <= b.Units.Count; i++)
            {
                if (b.Current != null) b.EndTurn();
                var n = b.NextTurn();
                if (n == null) return false;
                if (n == u) return true;
            }
            return false;
        }

        private static double DriftOf(BattleUnit u) => u.C.Sheet.Drift ?? 0;

        // ---- the verbs ------------------------------------------------------------------------------------------------------

        [Test]
        public void OverclockIsApNowAndLessNextTurnOnceATurn()
        {
            var me = Me("w_pistol9", "a_9mm", "ch_neural_reflex"); var foe = Foe(20, 14);
            var b = Fight("open", 3, me, foe);
            var full = b.TurnAp(me);
            Assert.That(b.UseBionic(me, "overclock").Done, Is.True);
            Assert.That((me.C.Ap, DriftOf(me)), Is.EqualTo((8 + Wired.OverclockAp, 6.0)));
            var again = b.PlanBionic(me, "overclock");
            Assert.That((again.Ok, again.Reason), Is.EqualTo((false, "Used this turn")));
            Assert.That(To(b, me), Is.True);
            Assert.That(me.C.Ap, Is.EqualTo(full - Wired.OverclockDebt), "the turn after pays for it");
            Assert.That(b.UseBionic(me, "overclock").Done, Is.True, "and may do it again");
            Assert.That(To(b, me) && To(b, me), Is.True);
            Assert.That(me.C.Ap, Is.EqualTo(full), "two turns on it is over");
            Assert.That(b.PlanBionic(Arena.Unit("x", 1, 1, false), "overclock").Ok, Is.False, "nobody else can");
        }

        [Test]
        public void ADashGoesNineMetresForItsApAndOnlyTheNearCatchIt()
        {
            // a held shot at twelve metres and more from all of the way: a walk draws it, a dash does not
            BattleHit Drawn(bool dash, double fz)
            {
                var me = Me("w_pistol9", "a_9mm", "ch_legs_spring"); var foe = Foe(14.5, fz, "w_carbine556", "a_556");
                var b = Fight("open", 3, me, foe);
                foe.Watch = new Watch { Shots = 1 };
                me.C.Sheet.Hp = Sheet.Derived(me.C.Sheet).MaxHp;
                var plan = b.PlanDash(me, 18.5, 14);
                Assert.That(plan.Ok, Is.True, plan.Reason);
                Assert.That(plan.Metres, Is.EqualTo(8.5).Within(0.6));
                Assert.That(b.PlanMove(me, 18.5, 14).Reactions.Count, Is.EqualTo(1), "a walk would draw it");
                var before = b.History.Count;
                if (dash) { Assert.That(b.Dash(me, 18.5, 14).Done, Is.True); Assert.That(me.C.Ap, Is.EqualTo(6), "two AP, whatever the length"); Assert.That(plan.Reactions.Count, Is.EqualTo(b.History.Count - before), "as the plan said"); }
                else b.WalkTo(me, 18.5, 14);
                Assert.That(me.PX, Is.GreaterThan(17.5));
                return b.History.Skip(before).FirstOrDefault(h => h.Kind == "reaction");
            }
            Assert.That(Drawn(false, 26), Is.Not.Null);
            Assert.That(Drawn(true, 26), Is.Null, "out of reach of it");
            Assert.That(Drawn(true, 18), Is.Not.Null, "near enough");
            var u = Me("w_pistol9", "a_9mm", "ch_legs_spring"); var c = Fight("open", 3, u, Foe(35, 14));
            Assert.That(c.PlanDash(u, 25, 14).Reason, Is.EqualTo("Too far to dash"));
            Assert.That(c.Dash(u, 16, 14).Done && !c.PlanDash(u, 20, 14).Ok, Is.True, "once a turn");
            Assert.That(To(c, u) && c.PlanDash(u, 20, 14).Ok, Is.True, "and again the next");
        }

        [Test]
        public void AScanFindsTheHiddenAndSeesThroughWallsAndSmoke()
        {
            var me = Me("w_pistol9", "a_9mm", "ch_eye_heat");
            var hidden = Foe(20, 14, id: "hidden"); hidden.Hidden = hidden.C.Unseen = true;
            var far = Foe(38, 14, id: "far"); far.Hidden = far.C.Unseen = true;
            var field = Arena.Field("open"); field.Rect(14, 4, 14, 8, GridField.Wall);
            var walled = Foe(18, 6, id: "walled");
            me.Place(10, 6);
            var b = Fight(field, 3, me, hidden, far, walled);
            Assert.That(b.Sees(me, walled), Is.False);
            Assert.That(b.SeenThrough(), Is.Empty);
            var r = b.UseBionic(me, "scan");
            Assert.That((me.C.Ap, DriftOf(me)), Is.EqualTo((6, 4.0)));
            Assert.That(r.Found, Is.EqualTo(new[] { hidden }), "whoever hides within its reach");
            Assert.That(hidden.Hidden || hidden.C.Unseen, Is.False);
            Assert.That(far.Hidden, Is.True, "not beyond it");
            Assert.That(b.SeenThrough(), Is.EqualTo(new[] { walled }), "and who stands behind the wall");
            Assert.That(b.Preview(me, walled).Reason, Is.EqualTo("No line of sight"), "a wall is still a wall to a bullet");
            Assert.That(b.PlanBionic(me, "scan").Reason, Is.EqualTo("Already scanning"));
            To(b, me); b.EndTurn();
            Assert.That(b.SeenThrough(), Is.Empty, "over with their next turn");
            // smoke hides nothing warm from it; the dark and the smoke cost its aim nothing at any time
            var one = Me("w_pistol9", "a_9mm", "ch_eye_heat"); var foe = Foe(18, 14); var s = Fight("open", 3, one, foe);
            s.Surfaces.Cloud("smoke", 14, 14, 2, 4, null); s.ClearTurnCaches();
            Assert.That(s.Preview(one, foe).Reason, Is.EqualTo("No line of sight"));
            s.UseBionic(one, "scan");
            Assert.That(s.Preview(one, foe).Ok, Is.True, "through the smoke");
            int Aim(BattleUnit who, AttackOpts o) => CombatRules.HitChance(who.C, foe.C, o);
            var dark = new AttackOpts { Distance = 6, Smoke = true, Ctx = new CombatContext { Darkness = 1 } };
            Assert.That(Aim(one, dark), Is.EqualTo(Aim(one, new AttackOpts { Distance = 6 })));
            var bare = Me("w_pistol9", "a_9mm");
            Assert.That(Aim(bare, dark), Is.LessThan(Aim(bare, new AttackOpts { Distance = 6 }) - 25));
            // cover seen through is cover all the same
            Assert.That(Aim(one, new AttackOpts { Distance = 6, Cover = "full" }), Is.EqualTo(Aim(one, new AttackOpts { Distance = 6 }) - 40));
        }

        [Test]
        public void AReadHalvesTheirArmourForTheNextAimedShot()
        {
            var me = Me("w_carbine556", "a_556", "ch_eye_scope"); var foe = Foe(18, 14, armour: "r_riot"); var mate = Arena.Unit("mate", 10, 16, false, "w_carbine556", "a_556");
            var b = Fight("open", 3, me, foe, mate);
            foe.C.Sheet.Hp = 400;
            var aimed = new ShotOptions { Aimed = "torso" };
            var was = b.Preview(me, foe, aimed); var snap = b.Preview(me, foe); var his = b.Preview(mate, foe, aimed);
            Assert.That(b.UseBionic(me, "read", foe).Done, Is.True);
            Assert.That((me.C.Ap, DriftOf(me)), Is.EqualTo((7, 3.0)));
            var now = b.Preview(me, foe, aimed);
            Assert.That(now.DamageMin, Is.GreaterThan(was.DamageMin)); Assert.That(now.DamageMax, Is.GreaterThan(was.DamageMax));
            Assert.That(now.Hit.Reasons.Any(r => r.Key == "read"), Is.True, "the card says so");
            Assert.That((b.Preview(me, foe).Chance, b.Preview(mate, foe, aimed).DamageMax), Is.EqualTo((snap.Chance, his.DamageMax)), "no snap shot, and nobody else's");
            Assert.That(b.PlanBionic(me, "read", foe).Reason, Is.EqualTo("Read already"));
            // the harm is what the card says, and the shot uses it up
            b.Rng.State = 1;
            var hit = b.Attack(me, foe, "torso");
            Assert.That(Status.Has(foe.C, Status.Read), Is.False);
            foreach (var h in hit.Result.Hits.Where(h => h.Hit && !h.Crit)) Assert.That(h.Damage, Is.InRange(now.DamageMin, now.DamageMax));
            // over many shots: half the plate is half the plate
            double Mean(bool read)
            {
                double sum = 0; var n = 0;
                for (uint i = 0; i < 300; i++)
                {
                    foe.C.Sheet.Hp = 400; Status.Remove(foe.C, Status.Read);
                    if (read) Status.Add(foe.C, Status.Read, 2, 0, "pc");
                    CombatRules.WeaponOf(me.C).item.Loaded = 5; CombatRules.WeaponOf(me.C).item.Cond = 1;
                    foreach (var h in CombatRules.ResolveAttack(new Rng(i * 7919), me.C, foe.C, new AttackOpts { Aimed = "torso", Distance = 8 }).Hits.Where(h => h.Hit && !h.Crit)) { sum += h.Damage; n++; }
                }
                return sum / n;
            }
            Assert.That(Mean(true) - Mean(false), Is.EqualTo((now.DamageMin + now.DamageMax - was.DamageMin - was.DamageMax) / 2.0).Within(1.0));
            // the eye by itself: five more in the hundred on any aimed shot
            var o = new AttackOpts { Aimed = "torso" };
            Assert.That(CombatRules.CritChance(me.C, o) - CombatRules.CritChance(mate.C, o), Is.EqualTo(Wired.OpticsCrit + CombatRules.CritChance(me.C) - CombatRules.CritChance(mate.C)));
        }

        [Test]
        public void ALinkStopsAMachineAndJamsWhatReportsHome()
        {
            // the odds: Science, against the grit of whoever wears it
            var me = Me("w_pistol9", "a_9mm", "ch_neural_link"); me.C.Sheet.SkillBought["science"] = 40;
            var wired = Wire(Foe(18, 14, "w_carbine556", "a_556", id: "wired"), "ch_arm_contract"); var turret = Foe(18, 18, "w_smg9", "a_9mm", id: "turret", kind: Archetypes.Machine); var plain = Foe(18, 10, id: "plain");
            var b = Fight("open", 5, me, wired, turret, plain);
            Assert.That(b.PlanBionic(me, "link", plain).Reason, Is.EqualTo("Nothing to link"));
            var p = b.PlanBionic(me, "link", wired);
            var science = Sheet.Skill(me.C.Sheet, "science"); Assert.That(science, Is.InRange(40, 70));
            var odds = 35 + Num.RoundInt(science * 0.6);
            Assert.That((p.Ok, p.Ap, p.Drift, p.Chance), Is.EqualTo((true, 3, 5, (int?)(odds - 3 * Sheet.Attr(wired.C.Sheet, "grit")))));
            Assert.That(b.PlanBionic(me, "link", turret).Chance, Is.EqualTo(odds), "a machine has no grit");
            wired.Watch = new Watch(); turret.Watch = new Watch();
            var aim = b.Preview(wired, me).Chance;
            b.Rng.State = 11;
            while (!b.UseBionic(me, "link", wired).Took) me.C.Ap = 8;
            Assert.That(wired.Watch, Is.Null, "the shot they held is lost");
            Assert.That(b.Preview(wired, me).Chance, Is.EqualTo(Math.Max(5, aim - Wired.LinkAim)));
            Assert.That(b.PlanBionic(wired, "break", me).Reason, Is.EqualTo("Implants jammed"));
            me.C.Ap = 8;
            while (!b.UseBionic(me, "link", turret).Took) me.C.Ap = 8;
            Assert.That((turret.Watch, turret.C.Stunned), Is.EqualTo(((Watch)null, true)));
            var turns = new List<BattleUnit>();
            for (var i = 0; i < 4; i++) { b.EndTurn(); var n = b.NextTurn(); if (n == me) break; turns.Add(n); }
            Assert.That(turns, Has.No.Member(turret), "the machine's turn is gone");
            Assert.That(turns, Has.Member(wired));
            Assert.That(Status.Has(wired.C, Status.Linked), Is.False, "over with their turn");
            // a hopeless hand at it is never quite hopeless, and it can be done to the player
            var other = Wire(Arena.Unit("pc", 10, 14, false, null, null, true, 0), "ch_arm_contract"); other.C.Sheet.BaseAttrs["grit"] = 10;
            var hacker = Wire(Foe(14, 14), "ch_neural_lattice");
            Assert.That(Battle.LinkChance(hacker, other), Is.InRange(10, 30));
            Assert.That(Fight("open", 3, other, hacker).PlanBionic(hacker, "link", other).Reason, Is.EqualTo(hacker.C.Ap < 3 ? "Needs 3 AP" : null));
        }

        [Test]
        public void TheArmBreaksThroughArmourAndPutsThemOnTheirHeels()
        {
            var me = Me("w_carbine556", "a_556", "ch_arm_breaker"); me.C.Sheet.SkillBought["melee"] = 300;
            var foe = Foe(11.2, 14, "w_machete", armour: "r_riot"); foe.C.Sheet.Hp = 300; foe.Watch = new Watch { Mode = Watch.Guard };
            var b = Fight("open", 3, me, foe);
            var p = b.PlanBionic(me, "break", foe);
            Assert.That((p.Ok, p.Ap, p.Drift, p.Chance), Is.EqualTo((true, 4, 4, (int?)(100 - 2 * Sheet.Attr(foe.C.Sheet, "reflex")))));
            var r = b.UseBionic(me, "break", foe);
            Assert.That((r.Took, r.Hit.Kind, me.C.Ap), Is.EqualTo((true, "break", 4)));
            Assert.That(r.Hit.Result.Damage, Is.InRange(p.Min, p.Max)); Assert.That(300 - foe.C.Sheet.Hp, Is.EqualTo(r.Hit.Result.Damage));
            Assert.That(foe.Watch, Is.Null);
            Assert.That(r.Hit.Strikes.Count, Is.EqualTo(1), "a strike to show");
            var full = CombatRules.MaxAp(foe.C);
            b.EndTurn(); Assert.That(b.NextTurn(), Is.EqualTo(foe));
            Assert.That(foe.C.Ap, Is.EqualTo(full - Wired.StaggerAp));
            // half the plate: the same blow on one without any is not twice the harm
            var bare = Foe(11.2, 14); var thick = Foe(11.2, 14, armour: "r_riot");
            var dd = Sheet.Derived(thick.C.Sheet);
            Assert.That(dd.Dt + dd.Dr, Is.GreaterThan(5), "armour worth the name");
            Assert.That(b.PlanBionic(me, "break", Foe(20, 14)).Reason, Is.EqualTo("Out of reach"));
            var on = new[] { bare, thick }.Select(t => { var f = Fight("open", 3, Wire(Arena.Unit("pc", 10, 14, false, null, null, true, 60), "ch_arm_breaker"), t); return f.PlanBionic(f.Units[0], "break", t).Max; }).ToArray();
            var after = Num.RoundInt((on[0] - dd.Dt * 0.5) * (1 - dd.Dr * 0.5 / 100));
            Assert.That(on[1], Is.EqualTo(after).Within(1));
        }

        // ---- what works by itself -------------------------------------------------------------------------------------------

        [Test]
        public void AHeavyGunIsNoWeightToAHauler()
        {
            var heavy = Registry.Items.Values.First(i => i.Weapon?.MinBrawn >= 7);
            var me = Me(heavy.Id, null); var hauler = Me(heavy.Id, null, "ch_spine_load"); var foe = Foe(16, 14);
            foreach (var u in new[] { me, hauler }) u.C.Sheet.BaseAttrs["brawn"] = 1;
            Assert.That(CombatRules.CanAttack(me.C).Reason, Is.EqualTo("Too heavy to use"));
            Assert.That(CombatRules.CanAttack(hauler.C).Ok, Is.True);
            bool Weighs(BattleUnit u) => CombatRules.Breakdown(u.C, foe.C, new AttackOpts { Distance = 1 }).Reasons.Any(r => r.Key == "heavy");
            Assert.That((Weighs(me), Weighs(hauler)), Is.EqualTo((true, false)));
        }

        [Test]
        public void FilteredLungsDoNotChoke()
        {
            foreach (var has in new[] { false, true })
            {
                var me = Me(null, null); var foe = has ? Wire(Foe(16, 14), "ch_org_lungs") : Foe(16, 14);
                var b = Fight("open", 3, me, foe);
                b.Surfaces.Cloud("chem", 16, 14, 2, 4, "pc");
                var hp = foe.C.Sheet.Hp;
                b.EndTurn(); Assert.That(b.NextTurn(), Is.EqualTo(foe));
                Assert.That((Status.Has(foe.C, Status.Choking), foe.C.Sheet.Hp < hp), Is.EqualTo((!has, !has)));
            }
        }

        [Test]
        public void ASecondHeartOnceADay()
        {
            var g = States.NewGame("shale", 0, 0); g.Pc.Sheet = Sheet.Empty(); g.Pc.Inventory = Inv.Empty();
            Chrome.Install(g.Pc.Sheet, "ch_org_heart", 1, 100, 5, 0.99);
            var max = Sheet.Derived(g.Pc.Sheet).MaxHp;
            Combatant Pc() { g.Pc.Sheet.Hp = 0; g.Pc.Sheet.Drift = 20; return new Combatant { Id = "pc", Name = "pc", Sheet = g.Pc.Sheet, Inv = g.Pc.Inventory, IsPlayer = true }; }
            var c = Pc(); OnceADay.Enter(g, c);
            Assert.That(CombatRules.SavedBy(c), Is.EqualTo("second_heart"));
            Assert.That((c.Sheet.Hp, c.Sheet.Drift), Is.EqualTo((Math.Max(5, Num.RoundInt(max * 0.1)), (double?)30)));
            c.Sheet.Hp = 0;
            Assert.That(CombatRules.SavedBy(c), Is.Null, "once");
            OnceADay.Leave(g, c);
            c = Pc(); OnceADay.Enter(g, c);
            Assert.That(CombatRules.Spared(c), Is.False, "the same day, another fight");
            g.Minutes += 1440; c = Pc(); OnceADay.Enter(g, c);
            Status.Add(c, Status.CutOut, 1);
            Assert.That(CombatRules.Spared(c), Is.True, "tomorrow, and though the rest is cut out");
            // a shot is a blow, and the hit says what kept them up
            var foe = Wire(Foe(12, 14), "ch_org_heart"); foe.C.Sheet.Hp = 1;
            var me = Me("w_carbine556", "a_556"); var b = Fight("open", 3, me, foe);
            for (var i = 0; i < 20 && foe.Alive && !foe.C.Used.Contains(Wired.SecondHeart); i++) { me.C.Ap = 8; CombatRules.WeaponOf(me.C).item.Loaded = 5; var h = b.Attack(me, foe)?.Result.Hits.FirstOrDefault(x => x.Hit); if (h != null) Assert.That(h.Saved, Is.EqualTo("second_heart")); }
            Assert.That(foe.Alive && foe.C.Used.Contains(Wired.SecondHeart), Is.True);
        }

        // ---- the price --------------------------------------------------------------------------------------------------------

        [Test]
        public void EveryUseSaysItsPriceBeforeAndTakesIt()
        {
            foreach (var v in Bionics.All.Where(v => v.Active))
            {
                Assert.That(v.Drift, Is.GreaterThan(0), v.Id + " costs something");
                var piece = Registry.Chrome.Values.First(c => c.Abilities?.Contains(v.Ability) == true).Id;
                var me = Me("w_pistol9", "a_9mm", piece);
                var foe = Wire(Foe(11.2, 14), "ch_arm_contract"); foe.C.Sheet.Hp = 300;
                var b = Fight("open", 3, me, foe); me.C.Sheet.Drift = 80; me.C.Statuses.Clear(); me.C.Ap = 8;
                var t = v.Kind == "foe" ? foe : null;
                var p = b.PlanBionic(me, v.Id, t);
                Assert.That(p.Ok, Is.True, v.Id + ": " + p.Reason);
                Assert.That(p.Episode, Is.EqualTo(Chrome.EpisodeChance(80 + p.Drift)).Within(1e-9), "the risk it leaves them with");
                var r = v.Kind == "ground" ? b.Dash(me, 16, 14) : b.UseBionic(me, v.Id, t);
                Assert.That(r.Done, Is.True, v.Id);
                Assert.That(DriftOf(me), Is.EqualTo(80 + p.Drift - (r.Episode != null ? Episodes.Discharge : 0)), v.Id);
                // one whose implants answer to them pays half
                var own = Me("w_pistol9", "a_9mm", piece); own.C.Sheet.SkillBought["science"] = 300;
                Assert.That(Wired.DriftOf(own.C, v), Is.EqualTo((v.Drift + 1) / 2), v.Id);
            }
        }

        [Test]
        public void AWalkIsNotTakenBackAfterAnImplantWasUsed()
        {
            var me = Me("w_pistol9", "a_9mm", "ch_neural_reflex"); var field = Arena.Field("open"); field.Rect(20, 0, 20, 29, GridField.Wall);
            var b = Fight(field, 3, me, Foe(30, 14));
            var m = b.BeginMove(me); var o = b.WalkTo(me, 12, 14); b.EndMove(m, o);
            Assert.That(b.CanUndo(m), Is.True);
            b.UseBionic(me, "overclock");
            Assert.That(b.CanUndo(m), Is.False, "its AP would come back and its Drift would not");
        }

        [Test]
        public void NoDieIsThrownUnderSeventyFive()
        {
            var me = Me("w_pistol9", "a_9mm", "ch_neural_reflex", "ch_eye_heat"); var b = Fight("open", 3, me, Foe(20, 14));
            me.C.Sheet.Drift = 60;
            var dice = b.Rng.State;
            Assert.That(b.PlanBionic(me, "overclock").Episode, Is.EqualTo(0));
            Assert.That(b.UseBionic(me, "overclock").Episode, Is.Null);
            Assert.That(To(b, me), Is.True);
            Assert.That(b.Rng.State, Is.EqualTo(dice), "the dice are where they were");
            // nor for one with nothing in them, whatever the number says
            var bare = Me("w_pistol9", "a_9mm"); bare.C.Sheet.Drift = 100; var c = Fight("open", 3, bare, Foe(20, 14)); dice = c.Rng.State;
            Assert.That(To(c, bare) && c.Rng.State == dice, Is.True);
        }

        [Test]
        public void AnEpisodeIsFeltAndNeverMore()
        {
            var seen = new Dictionary<string, int>(); var turns = 0; var had = 0;
            for (uint seed = 1; seed <= 400; seed++)
            {
                var me = Me("w_pistol9", "a_9mm", "ch_neural_reflex", "ch_org_heart"); var foe = Foe(20, 14);
                var b = Fight("open", seed, me, foe);
                me.C.Statuses.Clear(); me.C.Sheet.Drift = 90; var hp = me.C.Sheet.Hp; var full = b.TurnAp(me);
                Assert.That(To(b, me), Is.True, "their turn comes, whatever happens");
                turns++;
                var kind = new[] { Status.Shakes, Status.LockUp, Status.CutOut }.Where(k => Status.Has(me.C, k)).ToList();
                Assert.That(me.C.Sheet.Hp, Is.EqualTo(hp), "no harm by itself");
                if (kind.Count == 0) { Assert.That((me.C.Ap, DriftOf(me)), Is.EqualTo((full, 90.0))); continue; }
                had++;
                Assert.That(kind.Count, Is.EqualTo(1), "one at a time");
                seen[kind[0]] = seen.TryGetValue(kind[0], out var n) ? n + 1 : 1;
                Assert.That(DriftOf(me), Is.EqualTo(90 - Episodes.Discharge), "it lets some of it off");
                Assert.That(Episodes.Chance(me.C, 50), Is.EqualTo(0), "no second while it lasts");
                Assert.That(me.C.Ap, Is.EqualTo(kind[0] == Status.LockUp ? full - full / 2 : full), "half a turn at the worst");
                Assert.That(Status.AimPenalty(me.C, false), Is.EqualTo(kind[0] == Status.Shakes ? Episodes.ShakesAim : 0));
                Assert.That(b.PlanBionic(me, "overclock").Reason, Is.EqualTo(kind[0] == Status.CutOut ? "Implants cut out" : null));
                Assert.That(Wired.Has(me.C, Bionics.Heart), Is.True, "the heart goes on by itself");
                b.EndTurn();
                Assert.That(Episodes.Lasts(me.C), Is.False, "over with the turn it came in");
            }
            Assert.That(had / (double)turns, Is.EqualTo(Chrome.EpisodeChance(90)).Within(0.08), "as often as the button says");
            Assert.That(seen.Count, Is.EqualTo(3)); foreach (var n in seen.Values) Assert.That(n, Is.GreaterThan(had / 6));
        }

        [Test]
        public void AnEpisodeOnAUseLastsToTheEndOfTheNextTurnAtMost()
        {
            var kinds = new HashSet<string>();
            for (uint seed = 1; seed <= 200 && kinds.Count < 3; seed++)
            {
                var me = Me("w_pistol9", "a_9mm", "ch_neural_reflex", "ch_eye_heat"); var b = Fight("open", seed, me, Foe(30, 14));
                me.C.Statuses.Clear(); me.C.Sheet.Drift = 98; me.C.Ap = 8;
                var kind = b.UseBionic(me, "scan").Episode;
                if (kind == null) continue;
                kinds.Add(kind);
                Assert.That(me.C.Ap, Is.EqualTo(kind == Status.LockUp ? 3 : 6), "half of what was left");
                me.C.Sheet.Drift = 0;
                Assert.That(To(b, me), Is.True);
                Assert.That(Status.Has(me.C, kind), Is.EqualTo(kind != Status.LockUp), "a lock-up is paid on the spot, the others last through the next turn");
                Assert.That(me.C.Ap, Is.EqualTo(b.TurnAp(me)));
                b.EndTurn();
                Assert.That(Episodes.Lasts(me.C), Is.False);
            }
            Assert.That(kinds.Count, Is.EqualTo(3));
        }

        [Test]
        public void ASavedFightKeepsThem()
        {
            var me = Me("w_pistol9", "a_9mm", "ch_neural_reflex", "ch_eye_heat", "ch_arm_breaker"); var foe = Foe(11.2, 14); foe.C.Sheet.Hp = 300;
            var b = Fight("open", 3, me, foe);
            b.UseBionic(me, "overclock"); b.UseBionic(me, "scan"); b.UseBionic(me, "break", foe);
            var save = JsonConvert.DeserializeObject<BattleSave>(JsonConvert.SerializeObject(b.Snapshot()));
            me.C.Statuses.Clear(); me.C.Used.Clear(); foe.C.Statuses.Clear();
            var c = new Battle(Arena.Field("open"), new Rng(1)); c.Restore(save, new[] { me, foe });
            Assert.That(me.C.Statuses.Select(s => s.Id), Is.EquivalentTo(new[] { Status.Overclocked, Status.Scanning }));
            Assert.That(c.PlanBionic(me, "overclock").Reason, Is.EqualTo("Used this turn"));
            Assert.That(Wired.TimesUsed(me.C, Bionics.Of("overclock")), Is.EqualTo(1));
            Assert.That(b.Rng.State, Is.EqualTo(c.Rng.State));
            // the body's part of it is the game's: the pieces and the Drift go with the sheet
            var sheet = JsonConvert.DeserializeObject<CharacterSheet>(JsonConvert.SerializeObject(me.C.Sheet));
            Assert.That((sheet.Drift, sheet.Chrome.Count), Is.EqualTo((me.C.Sheet.Drift, 3)));
        }

        // ---- the others ---------------------------------------------------------------------------------------------------------

        [Test]
        public void SomeoneWrittenWithImplantsHasThem()
        {
            var d = JsonConvert.DeserializeObject<NpcDef>("{\"id\":\"x\",\"name\":\"X\",\"level\":5,\"chrome\":[\"ch_arm_breaker\",\"ch_eye_scope\"],\"drift\":70}");
            var (s, _) = NpcStats.Build(d);
            Assert.That(Sheet.HasFlag(s, Bionics.Break) && Sheet.HasFlag(s, Bionics.Read), Is.True);
            Assert.That(s.Drift, Is.EqualTo(70));
            d.Drift = null;
            Assert.That(NpcStats.Build(d).sheet.Drift, Is.EqualTo((double)Chrome.DriftBaseline(s, 5)), "what the pieces weigh");
            d.Chrome = null;
            Assert.That(NpcStats.Build(d).sheet.Drift, Is.Null);
        }

        private static List<string> Turn(Battle b, BattleUnit u) => b.RunAiTurn(u).Select(a => a.Kind).ToList();

        [Test]
        public void TheAiUsesWhatIsInIt()
        {
            // a gun that takes most of the turn: overclocked for one more shot
            var shooter = Wire(Arena.Unit("s", 20, 14, true, "w_carbine556", "a_556", skill: 70, archetype: Archetypes.Raider), "ch_neural_reflex");
            var me = Arena.Unit("pc", 10, 14, false, "w_pistol9", "a_9mm", true, 60, armour: "r_riot"); me.C.Sheet.BaseAttrs["grit"] = 10; me.C.Sheet.Hp = Sheet.Derived(me.C.Sheet).MaxHp;
            var b = Fight("open", 3, me, shooter); b.EndTurn(); Assert.That(b.NextTurn(), Is.EqualTo(shooter));
            shooter.C.Ap = CombatRules.AttackAp(shooter.C) * 2 - 2;
            var did = Turn(b, shooter);
            Assert.That(did, Has.Member("overclock"), string.Join(", ", did) + " then " + string.Join(", ", b.Ai.LastOptions.Select(a => a.Kind + " " + a.Score.ToString("0.0"))) + " with " + shooter.C.Ap);
            // an arm in reach of somebody
            var brute = Wire(Arena.Unit("a", 11.2, 14, true, "w_pipe", skill: 60, archetype: Archetypes.Raider), "ch_arm_breaker");
            b = Fight("open", 3, Me("w_pistol9", "a_9mm"), brute); b.EndTurn(); b.NextTurn();
            Assert.That(Turn(b, brute), Has.Member("break"));
            // a lattice, and a player who carries what reports home
            var guard = Wire(Arena.Unit("g", 18, 14, true, "w_pistol9", "a_9mm", skill: 20, archetype: Archetypes.Guard), "ch_neural_lattice"); guard.C.Sheet.SkillBought["science"] = 80;
            var target = Me("w_carbine556", "a_556", "ch_arm_contract"); target.Watch = null;
            b = Fight("cover", 3, target, guard); b.EndTurn(); b.NextTurn();
            Assert.That(new[] { b.Choose(guard) }.Concat(b.Ai.LastOptions).Select(a => a.Kind), Has.Member("link"));
            // nobody in view, and eyes that need none
            var eyes = Wire(Arena.Unit("e", 20, 14, true, "w_pistol9", "a_9mm"), "ch_eye_heat");
            var gone = Me("w_pistol9", "a_9mm"); b = Fight("open", 3, gone, eyes); gone.Hidden = gone.C.Unseen = true;
            gone.C.Sheet.SkillBought["stealth"] = 200; b.EndTurn(); b.NextTurn();
            Assert.That(b.Choose(eyes).Kind, Is.EqualTo("scan"));
            Assert.That(b.Execute(eyes, b.Choose(eyes)).Bionic.Found, Is.EqualTo(new[] { gone }));
        }

        [Test]
        public void TheAiDashesPastHeldShotsAndNeverOverAnEpisodeItDoesNotNeed()
        {
            var dashes = 0;
            for (uint seed = 1; seed <= 12; seed++)
            {
                var ours = Arena.Party(); var theirs = Arena.Squad(Archetypes.Raider);
                foreach (var t in theirs) Wire(t, "ch_legs_spring");
                var b = Arena.New(Arena.Field(seed % 2 == 0 ? "cover" : "yard"), seed);
                b.Start(ours.Concat(theirs));
                var st = Arena.Play(b);
                Assert.That(st.Breaches, Is.Empty, "the hard rules hold with them");
                dashes += (int)st.Get(Archetypes.Raider, "dash");
            }
            Assert.That(dashes, Is.GreaterThan(3));
        }

        [Test]
        public void FightsBetweenTheWiredKeepTheRulesAndTheirSeeds()
        {
            var pieces = new[] { "ch_neural_reflex", "ch_arm_breaker", "ch_eye_scope", "ch_eye_heat", "ch_neural_lattice", "ch_legs_spring" };
            List<string> Fought(uint seed)
            {
                var ours = Arena.Party(); var theirs = Arena.Squad(seed % 2 == 0 ? Archetypes.Raider : Archetypes.Warden); var i = 0;
                foreach (var u in ours.Concat(theirs)) { Wire(u, pieces[i % 6]); if (pieces[i % 6] != pieces[(i + 2) % 6]) Wire(u, pieces[(i + 2) % 6]); u.C.Sheet.Drift = 60; i++; }
                var b = Arena.New(Arena.Field(Arena.Fields[seed % 5]), seed);
                b.Start(ours.Concat(theirs));
                Arena.Context = "wired " + seed;
                var st = Arena.Play(b);
                Assert.That(st.Breaches, Is.Empty);
                foreach (var u in b.Units) Assert.That(DriftOf(u), Is.InRange(0, 100));
                return b.Log.ToList();
            }
            for (uint s = 1; s <= 10; s++) Assert.That(Fought(s), Is.EqualTo(Fought(s)));
        }

        // ---- in words -------------------------------------------------------------------------------------------------------------

        private static readonly Dictionary<string, string> Rows = new();

        private static string W(string key, params object[] args)
        {
            if (Rows.Count == 0)
                foreach (var line in File.ReadAllLines(Path.Combine(Root(), "UI", "Strings", "ui.tsv")))
                    if (line.IndexOf('\t') is var t && t > 0) Rows[line.Substring(0, t)] = line.Substring(t + 1);
            Assert.That(Rows.ContainsKey(key), Is.True, "no words for " + key);
            return string.Format(Rows[key], args);
        }

        [Test]
        public void EveryUseAndEveryRefusalHasWords()
        {
            foreach (var v in Bionics.All) Assert.That(BionicView.Name(v, W).Length > 0 && !BionicView.Does(v, W).Contains("{"), Is.True, v.Id);
            // the reasons as the rules give them, straight from the source
            var src = File.ReadAllText(Path.Combine(Root(), "Core", "Combat", "BattleChrome.cs"));
            var why = System.Text.RegularExpressions.Regex.Matches(src, "(?:return|Reason \\?\\?=|Reason =|[?:])\\s+\"([A-Z][a-zA-Z ]+)\"").Cast<System.Text.RegularExpressions.Match>().Select(m => m.Groups[1].Value).Distinct().ToList();
            Assert.That(why.Count, Is.GreaterThan(12), string.Join("|", why));
            foreach (var r in why) { var t = ShotCard.WhyText(r, W); if (t == r) Assert.That(Rows.Values, Has.Member(r), "not in the table: " + r); }
            foreach (var st in Status.All) W("combat.status." + st);
            foreach (var st in new[] { Status.Shakes, Status.LockUp, Status.CutOut }) W("combat.episode." + st, 20);

            // a button says what it costs and what it risks before it is pressed
            var me = Me("w_pistol9", "a_9mm", "ch_neural_reflex", "ch_eye_scope"); var foe = Foe(20, 14); var b = Fight("open", 3, me, foe);
            var cards = BionicView.Cards(b, me, W);
            Assert.That(cards.Select(c => c.Id), Is.EqualTo(new[] { "overclock", "read" }));
            Assert.That((cards[0].Cost, cards[0].Risk, cards[0].Why), Is.EqualTo(("0 AP · Drift +6", "No episode risk", (string)null)));
            Assert.That(cards[0].Does, Does.Contain("3 AP").And.Contain("−1 AP"));
            me.C.Sheet.Drift = 84;
            cards = BionicView.Cards(b, me, W);
            Assert.That(cards[0].Risk, Is.EqualTo($"Episode {Num.RoundInt(Chrome.EpisodeChance(90) * 100)}%"));
            b.UseBionic(me, "overclock"); me.C.Statuses.RemoveAll(x => x.Id != Status.Overclocked);
            Assert.That(BionicView.Cards(b, me, W)[0].Why, Is.EqualTo("Already used this turn"));
            Assert.That(BionicView.Cards(b, foe, W), Is.Empty, "nothing for most people");
            // the radial over a foe has what reaches one, with its price, and the body to aim at once they are read
            List<string> Ids() => CombatActions.OnTarget(b, me, foe, W).Select(v => v.Action.Id).ToList();
            me.C.Sheet.Drift = 0; me.C.Ap = 8;
            var read = CombatActions.OnTarget(b, me, foe, W).First(v => v.Action.Id == "read").Action;
            Assert.That((read.Open, read.Note), Is.EqualTo((true, "1 AP\nDrift +3")));
            var plan = b.PlanBionic(me, "read", foe);
            Assert.That((BionicView.Headline(plan, W), string.Join("|", BionicView.Lines(plan, W))), Is.EqualTo(("Analyse", "1 AP · Drift +3|No episode risk")));
            Assert.That(Ids(), Has.No.Member("aim_body"));
            b.UseBionic(me, "read", foe);
            Assert.That(Ids(), Has.Member("aim_body"));

            // a bolt on the ground: how far, the price, who is near enough to fire
            var legs = Me("w_pistol9", "a_9mm", "ch_legs_spring"); var guard = Foe(14.5, 17, "w_carbine556", "a_556"); var c = Fight("open", 3, legs, guard); guard.Watch = new Watch { Shots = 1 };
            var (head, lines) = BionicView.Dash(c.PlanDash(legs, 18.5, 14), MoveCard.From(c.PlanMove(legs, 18.5, 14), c.ThreatsAt(legs, 18.5, 14), W), W);
            Assert.That(head, Does.StartWith("Dash · ")); Assert.That(lines, Has.Member("foe is in reaction range").And.Member("2 AP · Drift +4").And.Member("Exposed to 1"));
            // what kept someone up is said over them
            var ev = new List<FloatEvent>();
            Floats.FromHit(new BattleHit { Attacker = legs, Defender = guard, Kind = "attack", Result = new AttackResult { Hits = { new HitResult { Hit = true, Damage = 9, Part = "torso", Saved = Wired.SecondHeart } } } }, ev, W);
            Assert.That(ev.Select(e => e.Text), Is.EqualTo(new[] { "9", "Second Heart" }));

            // and outside a fight the body says how it stands: the level, the risk to come, what brings it down
            var s = me.C.Sheet; var at = Chrome.DriftBaseline(s, 5);
            s.Drift = 80; var (level, risk) = BionicView.Drift(s, at, W);
            Assert.That(level, Is.EqualTo("Drift 80 (critical)"));
            Assert.That(risk, Does.Contain($"{Num.RoundInt(Chrome.EpisodeChance(80) * 100)}%").And.Contain(at.ToString()));
            s.Drift = 60; Assert.That(BionicView.Drift(s, at, W).Risk, Does.StartWith("15 more Drift before episodes"));
            Assert.That(BionicView.Drift(Me(null, null).C.Sheet, 0, W).Risk, Is.Null);
            foreach (var def in Registry.Chrome.Values.Where(d => d.Abilities?.Count > 0)) Assert.That(BionicView.OfPiece(def, W).Count, Is.EqualTo(def.Abilities.Count), def.Id);
        }

        // ---- the edge of the view (B12) -------------------------------------------------------------------------------------

        [Test]
        public void AThreatOutOfViewHasAMarkAtTheEdgeTowardIt()
        {
            const double w = 1280, h = 720;
            var into = new List<EdgeMarks.Placed>();
            var order = new List<(double X, double Y, double W, double H)> { (280, 84, 720, 110) };                    // the turn order's portraits
            var buttons = new List<(double X, double Y, double W, double H)> { (812, 490, 448, 210), (812, 370, 448, 90), order[0] };
            void Put(params (int, double, double)[] at) => EdgeMarks.Place(at, w, h, (40, 0, 40, 0), buttons, into);
            // straight out to the left, the right, up: at that edge, inside the safe area, turned to it
            Put((0, -400, 360), (1, 2000, 300), (2, 640, -500));
            Assert.That(into.Select(m => m.Id), Is.EqualTo(new[] { 0, 1, 2 }));
            Assert.That((into[0].X, into[0].Y), Is.EqualTo((40 + EdgeMarks.Margin + EdgeMarks.Size / 2, 360.0)));
            Assert.That(Math.Abs(into[0].Angle), Is.EqualTo(180).Within(1));
            Assert.That(into[1].X, Is.EqualTo(w - 40 - EdgeMarks.Margin - EdgeMarks.Size / 2)); Assert.That(Math.Abs(into[1].Angle), Is.LessThan(8));
            Assert.That((into[2].Y, into[2].Angle), Is.EqualTo((EdgeMarks.Margin + EdgeMarks.Size / 2, -90.0)));
            // never over the order, the plate or the buttons, never over one another, all in reach, whatever is asked
            var rng = new Rng(5);
            for (var i = 0; i < 400; i++)
            {
                var at = Enumerable.Range(0, 1 + i % 6).Select(k => (k, rng.Next() * 6000 - 2300, rng.Next() * 4000 - 1600)).ToArray();
                Put(at);
                Assert.That(into.Count, Is.EqualTo(Math.Min(EdgeMarks.Max, at.Length)));
                for (var k = 0; k < into.Count; k++)
                {
                    const double half = EdgeMarks.Size / 2;
                    var m = into[k];
                    Assert.That(m.X - half >= 40 && m.X + half <= w - 40 && m.Y - half >= 0 && m.Y + half <= h, Is.True, "in the safe area");
                    foreach (var b in buttons) Assert.That(m.X + half <= b.X || m.X - half >= b.X + b.W || m.Y + half <= b.Y || m.Y - half >= b.Y + b.H, Is.True, "clear of what is there");
                    foreach (var o in into.Take(k)) Assert.That(Math.Abs(o.X - m.X) >= EdgeMarks.Size || Math.Abs(o.Y - m.Y) >= EdgeMarks.Size, Is.True, "clear of one another");
                }
            }
            Assert.That(EdgeMarks.Size, Is.GreaterThanOrEqualTo(48), "a finger's");

            // who has a reason for one: a held shot, the next to act; nobody of ours, nobody hidden, nobody down
            var me = Me("w_pistol9", "a_9mm"); var one = Foe(20, 14, "w_pistol9", "a_9mm", id: "one"); var two = Foe(20, 16, "w_pistol9", "a_9mm", id: "two"); var three = Foe(20, 18, "w_pistol9", "a_9mm", id: "three");
            var f = Fight("open", 3, me, one, two, three);
            var slots = new List<TurnSlot>();
            Dictionary<string, string> Why() { var n = TurnOrder.Fill(f, slots); return Enumerable.Range(0, n).ToDictionary(i => slots[i].Unit.C.Id, i => EdgeMarks.Threat(slots, n, i)); }
            var next = f.Order[(f.Order.IndexOf(me) + 1) % 4].C.Id;
            Assert.That(Why().Where(k => k.Value != null).Select(k => (k.Key, k.Value)), Is.EqualTo(new[] { (next, "next") }));
            var held = f.Units.Last(u => u.Hostile && u.C.Id != next); held.Watch = new Watch();
            Assert.That(Why()[held.C.Id], Is.EqualTo("watching"));
            held.Hidden = true;
            Assert.That(Why()[held.C.Id], Is.Null, "never one nobody has seen");
        }

        // ---- nothing sold for nothing ---------------------------------------------------------------------------------------------

        private static string Root([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", ".."));

        /// <summary>Outside a fight too: an option that asks for an implant that costs Drift takes that Drift, passed or failed, and says how
        /// much before it is chosen.</summary>
        [Test]
        public void EveryOptionThatUsesAnImplantPaysItsDrift()
        {
            static IEnumerable<string> Asks(JToken c) => c switch
            {
                JObject o => o.Properties().Where(p => p.Name != "not").SelectMany(p => p.Name == "ability" ? new[] { (string)p.Value } : Asks(p.Value)),
                JArray a => a.SelectMany(Asks),
                _ => Array.Empty<string>(),
            };
            static double Paid(JToken fx) => fx is JArray l ? l.OfType<JObject>().Sum(e => (double?)e["drift"] ?? 0) : 0;
            var wrong = new List<string>(); var used = new Dictionary<string, int>();
            foreach (var d in ((JObject)ContentFixture.Db().Table("dialogues")).Properties())
                foreach (var o in d.Value["nodes"].Children<JProperty>().SelectMany(n => n.Value["options"]?.OfType<JObject>() ?? Enumerable.Empty<JObject>()))
                    foreach (var v in Asks(o["if"]).Select(Bionics.Of).Where(v => v != null))
                    {
                        used[v.Id] = used.TryGetValue(v.Id, out var n) ? n + 1 : 1;
                        var ok = Paid(o["effects"]) == v.Drift && (o["check"] == null || Paid(o["failEffects"]) == v.Drift) && (v.Drift == 0 || ((string)o["text"]).Contains($"Drift +{v.Drift})"));
                        if (!ok) wrong.Add($"{(string)o["id"]}: {(string)o["text"]}");
                    }
            Assert.That(wrong, Is.Empty);
            foreach (var id in new[] { "link", "break", "faces", "voice" }) Assert.That(used.TryGetValue(id, out var n) ? n : 0, Is.GreaterThanOrEqualTo(4), id + ": there are places for it");
        }

        [Test]
        public void AUseOutsideAFightIsOnTheBodyInTheNextOne()
        {
            var g = States.NewGame("shale", 1, 1); var s = g.Pc.Sheet; s.Drift = 72;
            var ask = JObject.Parse("{\"ability\":\"chrome_grid_link\"}");
            Assert.That(Logic.Test(ask, g), Is.False);
            Chrome.Install(s, "ch_neural_regent", 1, 100, 5, 0.99);
            Assert.That(Logic.Test(ask, g), Is.True, "whatever the make");
            s.Chrome["neural"].Condition = 0.1;
            Assert.That(Logic.Test(ask, g), Is.False, "not a dead one");
            s.Chrome["neural"].Condition = 1;
            Assert.That(Bionics.Risk(s), Is.EqualTo(0));
            Logic.Apply(JArray.Parse("[{\"drift\":5}]"), g);
            Assert.That(s.Drift, Is.EqualTo(77).Within(1e-9)); Assert.That(Bionics.Risk(s), Is.GreaterThan(0));
            Logic.Apply(JArray.Parse("[{\"drift\":50}]"), g);
            Assert.That(s.Drift, Is.EqualTo(100), "and no further");
        }

        [Test]
        public void ABreakerArmTearsALockOffAndPaysForIt()
        {
            var g = States.NewGame("shale", 1, 1); var s = g.Pc.Sheet;
            var locker = new ContainerDef { Name = "Locker", Lock = Containers.TearLimit, Tolls = 5 }; var vault = new ContainerDef { Name = "Vault", Lock = Containers.TearLimit + 5 };
            Assert.That(Containers.CanTear(g, locker), Is.False); Assert.That(Containers.Tear(g, "shale", "t_locker", locker, new Rng(1)), Is.Null);
            Chrome.Install(s, "ch_arm_breaker", 1, 100, 5, 0.99); var before = s.Drift ?? 0;
            Assert.That(Containers.CanTear(g, vault), Is.False, "a vault holds against an arm");
            var o = Containers.Tear(g, "shale", "t_locker", locker, new Rng(1));
            Assert.That(o?.Open, Is.True); Assert.That(o.Inv.Tolls, Is.EqualTo(5)); Assert.That(s.Drift - before, Is.EqualTo(Bionics.Of(Bionics.Break).Drift));
            Assert.That(Containers.Locked(g, "shale", "t_locker", locker), Is.False, "open for good");
            Assert.That(Containers.Tear(g, "shale", "t_locker", locker, new Rng(1)), Is.Null); Assert.That(s.Drift - before, Is.EqualTo(Bionics.Of(Bionics.Break).Drift), "and paid for once");
        }

        /// <summary>Every piece can be come by: a surgeon somewhere on the maps has it on the shelf, or somebody sells it in its box.</summary>
        [Test]
        public void EveryPieceInTheCatalogueIsSoldSomewhere()
        {
            var placed = Registry.Maps.Values.Where(m => m.Npcs != null).SelectMany(m => m.Npcs).Select(p => p.Def).ToHashSet();
            var sold = Registry.Npcs.Values.Where(n => placed.Contains(n.Id)).SelectMany(n => (n.Surgeon?.Stock ?? new List<string>()).Concat(n.Merchant?.Stock?.Select(s => s.item.Replace("ci_", "")) ?? Enumerable.Empty<string>())).ToHashSet();
            Assert.That(Registry.Chrome.Keys.Where(c => !sold.Contains(c)), Is.Empty);
        }

        [Test]
        public void EveryAbilityInTheCatalogueActs()
        {
            var sold = Registry.Chrome.Values.SelectMany(c => c.Abilities ?? new List<string>()).Distinct().ToList();
            Assert.That(sold.Count, Is.GreaterThan(8));
            Assert.That(Idle(sold), Is.Empty, "sold, and it does nothing");
            Assert.That(Idle(new[] { "chrome_made_up" }), Is.Not.Empty, "(one that does nothing is caught)");
            foreach (var v in Bionics.All) Assert.That(sold, Has.Member(v.Ability), v.Ability + " can be had");
        }

        private static List<string> Idle(IEnumerable<string> abilities)
        {
            var talk = File.ReadAllText(Path.Combine(ContentFixture.ContentDir(), "dialogues.json"));
            var idle = new List<string>();
            foreach (var a in abilities)
            {
                var v = Bionics.Of(a);
                if (v == null) { idle.Add(a + ": no rule"); continue; }
                if (v.Kind == "talk") { if (!System.Text.RegularExpressions.Regex.IsMatch(talk, "\"ability\":\\s*\"" + a + "\"")) idle.Add(a + ": no conversation asks for it"); continue; }
                // (the same scene with the piece and without it must not come to the same thing)
                var piece = Registry.Chrome.Values.First(c => c.Abilities?.Contains(a) == true).Id;
                if (Scene(v, piece) == Scene(v, null)) idle.Add(a + ": nothing changes");
            }
            return idle;
        }

        /// <summary>What a fight comes to for someone with a piece (or none) at their verb's moment, as one line.</summary>
        private static string Scene(Bionic v, string piece)
        {
            var me = Me("w_carbine556", "a_556"); if (piece != null) Wire(me, piece);
            var foe = Wire(Foe(11.2, 14, armour: "r_riot"), "ch_arm_contract"); foe.C.Sheet.Hp = 300;
            var b = Fight("open", 7, me, foe);
            if (v.Active) { if (v.Kind == "ground") b.Dash(me, 16, 14); else b.UseBionic(me, v.Id, v.Kind == "foe" ? foe : null); return string.Join("|", b.Log); }
            switch (v.Ability)
            {
                case Bionics.Bearer: return CombatRules.CanAttack(Heavy(me).C).Reason;
                case Bionics.Lungs: return (Status.Add(me.C, Status.Choking, 1) == null).ToString();
                case Bionics.Heart: me.C.Sheet.Hp = 0; return CombatRules.SavedBy(me.C);
                default: return "";
            }
        }

        private static BattleUnit Heavy(BattleUnit u)
        {
            var w = Registry.Items.Values.Where(i => i.Weapon?.MinBrawn >= 7).OrderByDescending(i => i.Weapon.MinBrawn).First();
            Inv.AddItem(u.C.Inv, Inv.MakeItem(w.Id)); Inv.Equip(u.C.Inv, u.C.Inv.Items.FindIndex(i => i.Def == w.Id)); u.C.Sheet.BaseAttrs["brawn"] = 1;
            if (w.Weapon.Magazine != null) CombatRules.WeaponOf(u.C).item.Loaded = 1;
            return u;
        }
    }
}
