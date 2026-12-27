using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core;
using SecondFace.Core.Combat;
using SecondFace.Core.Stats;

namespace SecondFace.Tests
{
    /// <summary>The step before a blow (COMBAT.md C11; Core <see cref="Battle.StepIn"/>): every blow is struck from contact, or says why not.</summary>
    public class CombatStepInTests
    {
        [SetUp] public void Load() => ContentFixture.Db();

        /// <summary>Every kind of weapon a blow is struck with, by content id (null: bare hands).</summary>
        private static readonly string[] Blades = { null, "w_knuckles", "w_shiv", "w_pipe", "w_machete", "w_sabre", "w_filament", "w_spear", "w_sledge", "w_ram" };

        private static Battle Start(GridField g, uint seed, params BattleUnit[] us)
        {
            var b = new Battle(g, new Rng(seed));
            b.Start(us);
            foreach (var u in us) { u.C.Ap = 20; u.C.Sheet.Hp = Math.Max(u.C.Sheet.Hp, 500); }
            return b;
        }
        private static BattleUnit At(string id, double x, double z, bool hostile, string weapon = null, bool female = false, int skill = 60, string ammo = null)
        {
            var u = Arena.Unit(id, x, z, hostile, weapon, ammo, skill: skill);
            u.Female = female;
            return u;
        }
        private static double From(AppliedPlay p, BattleUnit t) => Tactics.Dist(p.FromX, p.FromZ, t.PX, t.PZ);
        private static double Reach(BattleUnit u) => CombatRules.MeleeReach(CombatRules.WeaponOf(u.C).def);

        [Test]
        public void EveryKindOfBlowIsStruckFromContactForTheSameApAtTheSameOdds()
        {
            foreach (var w in Blades)
                foreach (var female in new[] { false, true })
                    foreach (var share in new[] { 0.55, 0.8, 1.0 })
                        foreach (var deg in new[] { 0, 37, 200 })
                            for (uint seed = 1; seed <= 3; seed++)
                            {
                                var who = $"{(female ? "a woman" : "a man")} with {w ?? "bare hands"}, {share:0.00} of the reach, {deg} deg, seed {seed}";
                                var a = At("a", 15.3, 10.6, false, w, female); var t = At("t", 0, 0, true);
                                var d = Reach(a) * share - 1e-9; t.Place(a.PX + Math.Sin(deg * Math.PI / 180) * d, a.PZ + Math.Cos(deg * Math.PI / 180) * d);
                                double tx = t.PX, tz = t.PZ;
                                var b = Start(new GridField(30, 20), seed, a, t);
                                var pv = b.Preview(a, t); var ap = a.C.Ap;
                                var hit = b.Blow(a, t);
                                var s = b.StepsIn.Single(); var from = Tactics.Dist(hit.Strikes[0].FromX, hit.Strikes[0].FromZ, tx, tz);
                                Assert.That(s.Reason, Is.Null, who + ": nothing in the way");
                                Assert.That(from, Is.LessThanOrEqualTo(Battle.Touches(a) + 1e-6).And.EqualTo(s.Taken ? Battle.Contact(a) : d).Within(1e-6), who);
                                Assert.That(from, Is.GreaterThanOrEqualTo(Math.Min(d, Battle.Apart) - 1e-6), who + ": never into them");
                                Assert.That(Math.Abs(Battle.Wrap(Battle.Heading(s.FromX, s.FromZ, tx, tz) - Battle.Heading(s.X, s.Z, tx, tz))), Is.LessThan(1e-6), who + ": on the line to the target");
                                Assert.That(ap - a.C.Ap, Is.EqualTo(pv.Ap), who + ": no AP for the step");
                                // (the same dice, the same odds: the blow as it would have come from the old place)
                                var a2 = At("a", 15.3, 10.6, false, w, female); var t2 = At("t", tx, tz, true);
                                var old = Start(new GridField(30, 20), seed, a2, t2).Attack(a2, t2);
                                Assert.That((hit.Result.Damage, hit.Result.Hits[0].Hit, hit.Result.Hits[0].Part), Is.EqualTo((old.Result.Damage, old.Result.Hits[0].Hit, old.Result.Hits[0].Part)), who);
                            }
        }

        [Test]
        public void ContactIsWithinWhatTheBlowCarriesAndNeverNearerThanTwoPeopleStand()
        {
            foreach (var w in Blades)
                foreach (var female in new[] { false, true })
                {
                    var u = At("u", 1, 1, false, w, female);
                    Assert.That(Battle.Contact(u), Is.InRange(Battle.Apart, 1.35), w);
                    Assert.That(Battle.Touches(u), Is.InRange(Battle.Contact(u) + 0.05 - 1e-9, Math.Min(Reach(u), Battle.Contact(u) + 0.15 + 1e-9)), w);
                }
            Assert.That(Battle.Contact(At("m", 1, 1, false, "w_machete")), Is.GreaterThan(Battle.Contact(At("p", 1, 1, false, "w_pipe"))).And.GreaterThan(Battle.Contact(At("f", 1, 1, false, "w_machete", true))));
            Assert.That(Battle.Contact(At("m", 1, 1, false, "w_machete"), hands: true), Is.EqualTo(Battle.Apart), "a grip is the hands', whatever they hold");
        }

        [Test]
        public void NoStepIntoFireNorOntoAMineNorThroughAWall()
        {
            Battle Make(GridField g, out BattleUnit a, out BattleUnit t) { a = At("a", 10.1, 10.5, false, "w_shiv"); t = At("t", 11.85, 10.5, true); return Start(g, 4, a, t); }
            void Stays(Battle b, BattleUnit a, BattleUnit t, string why)
            {
                double x = a.PX, z = a.PZ;
                var hit = b.Blow(a, t);
                Assert.That(hit, Is.Not.Null, why + ": the blow is struck all the same");
                Assert.That((b.StepsIn.Single().Taken, b.StepsIn.Single().Reason, hit.Strikes[0].FromX, hit.Strikes[0].FromZ), Is.EqualTo((false, why, x, z)));
            }
            var fire = Make(new GridField(30, 20), out var a1, out var t1);
            for (var j = 8; j <= 12; j++) fire.Surfaces.At(11, j).Fire = 3;
            Stays(fire, a1, t1, "a hazard");
            Assert.That(Status.Has(a1.C, Status.Burning), Is.False);
            var mine = Make(new GridField(30, 20), out var a2, out var t2);
            mine.Mines.Add(new Mine { Item = "w_frag", X = 11.4, Z = 10.5, By = t2 });
            Stays(mine, a2, t2, "a mine");
            Assert.That(mine.Mines.Count, Is.EqualTo(1), "not trodden on");
            var wall = Make(new GridField(30, 20).Rect(11, 6, 11, 14, GridField.Low), out var a3, out var t3);
            t3.Place(12.1, 10.5); a3.Place(10.4, 10.5);
            Stays(wall, a3, t3, "a wall or low cover between");
        }

        [Test]
        public void ACrowdIsSteppedRoundNobodyIsPushedAndNobodyIsStoodOn()
        {
            foreach (var (ox, oz) in new[] { (11.0, 11.2), (11.0, 9.8), (11.6, 11.1), (12.0, 11.2) })
                foreach (var w in Blades)
                {
                    var a = At("a", 10.2, 10.5, false, w); var t = At("t", 11.95, 10.5, true);
                    var o = At("o", ox, oz, false, "w_pistol9", ammo: "a_9mm"); var gave = At("g", 12.6, 9.6, true);
                    var b = Start(new GridField(30, 20), 2, a, t, o, gave);
                    b.Surrender(gave);
                    var now = Battle.Distance(a, o);
                    var s = b.StepIn(a, t);
                    var who = $"{w ?? "bare hands"}, somebody at ({ox}, {oz}): {s}";
                    Assert.That((o.PX, o.PZ, gave.PX, gave.PZ, t.PX, t.PZ), Is.EqualTo((ox, oz, 12.6, 9.6, 11.95, 10.5)), "nobody is moved");
                    Assert.That(Battle.Distance(a, o), Is.GreaterThanOrEqualTo(Math.Min(Battle.Apart, now) - 1e-6), who);
                    Assert.That(Battle.Distance(a, gave), Is.GreaterThanOrEqualTo(Battle.Apart - 1e-6), who + ": one who gave up stands there still");
                    Assert.That(Battle.Distance(a, t), Is.GreaterThanOrEqualTo(Battle.Apart - 1e-6), who);
                    Assert.That(Battle.Distance(a, t) <= Battle.Touches(a) + 1e-6 || s.Reason != null, Is.True, who);
                }
        }

        [Test]
        public void TheSpearComesUpItsWholeReachAndRoundWhoeverStandsInIt()
        {
            var a = At("a", 10.2, 10.5, false, "w_spear"); var t = At("t", 13.55, 10.5, true);
            var b = Start(new GridField(30, 20), 2, a, t);
            Assert.That(b.StepIn(a, t).Metres, Is.EqualTo(3.35 - Battle.Contact(a)).Within(1e-6));
            // (a friend square in the way: as it was before there was a step, from where they stand)
            var a2 = At("a", 10.2, 10.5, false, "w_spear"); var t2 = At("t", 13.55, 10.5, true); var o = At("o", 11.8, 10.5, false);
            var b2 = Start(new GridField(30, 20), 2, a2, t2, o);
            var s = b2.StepIn(a2, t2);
            Assert.That(s.Reason, Is.Not.Null);
            Assert.That(Tactics.SegmentDistance(s.FromX, s.FromZ, s.X, s.Z, o.PX, o.PZ, out _), Is.GreaterThanOrEqualTo(0.6 - 1e-6), "never through them");
            Assert.That(b2.Preview(a2, t2).Ok, Is.True, "still in reach");
        }

        [Test]
        public void TheStepDrawsNoShotTheBlowWouldNotHaveDrawn()
        {
            // a wall hides the striker's place, not the step's end, from the one giving cover and from the guard's side
            var g = new GridField(40, 30).Rect(11, 11, 11, 20, GridField.Wall);
            BattleUnit a = null, t = null, c = null, o = null;
            Battle Make(double ax)
            {
                a = At("a", ax, 10.5, true, "w_shiv"); t = At("t", 13.0, 10.5, false);
                c = At("c", 11.5 + 4, 20.5, false, "w_pistol9", ammo: "a_9mm"); o = At("o", 12.6, 9.0, false, "w_shiv");
                var b = Start(g, 3, a, t, c, o);
                Assert.That(b.CoverFire(c), Is.True);
                Assert.That(b.Overwatch(o), Is.True);
                return b;
            }
            var b1 = Make(11.25);
            Assert.That((b1.SeesPoint(c, a.PX, a.PZ), Battle.Distance(o, a) <= Reach(o)), Is.EqualTo((false, false)), "neither could answer from there");
            var hit = b1.Blow(a, t); var s = b1.StepsIn[0];
            Assert.That((s.Taken, b1.SeesPoint(c, s.X, s.Z), Tactics.Dist(o.PX, o.PZ, s.X, s.Z) <= Reach(o)), Is.EqualTo((true, true, true)), "both could from the step's end (else this proves nothing)");
            Assert.That(hit.Interrupts, Is.Empty);
            Assert.That((c.Watch?.Mode, o.Watch?.Mode), Is.EqualTo((Watch.Cover, Watch.Guard)), "still held");
        }

        [Test]
        public void AGuardStepsUpToWhoeverSetItOffAndStrikesBeforeTheBlowItAnswers()
        {
            // someone walks up within reach
            var gd = At("g", 10.5, 10.5, false, "w_shiv"); var m = At("m", 20.5, 10.5, true, "w_pistol9", ammo: "a_9mm");
            var b = Start(new GridField(30, 20), 1, gd, m);
            Assert.That(b.Overwatch(gd), Is.True);
            var r = b.Walked(m, 12.2, 10.5, 8.3).Reactions.Single();
            Assert.That(From(r.Strikes.Single(), m), Is.EqualTo(Battle.Contact(gd)).Within(1e-6));
            Assert.That((gd.PX, gd.PZ), Is.EqualTo((r.Strikes[0].X, r.Strikes[0].Z)), "their place is the blow's end");
            // someone walks by and is gone: struck at from the post
            var g2 = At("g", 10.5, 10.5, false, "w_shiv"); var m2 = At("m", 10.5, 2.5, true, "w_pistol9", ammo: "a_9mm"); m2.Place(11.5, 2.5);
            var b2 = Start(new GridField(30, 20), 1, g2, m2);
            Assert.That(b2.Overwatch(g2), Is.True);
            var r2 = b2.Walked(m2, 11.5, 18.5, 16).Reactions.Single();
            Assert.That((b2.StepsIn.Single().Reason, r2.Strikes[0].FromX, r2.Strikes[0].FromZ), Is.EqualTo(("gone by", 10.5, 10.5)));
            // the guard is the one attacked: its blow comes first, its answer to theirs starts where that left it
            for (uint seed = 1; seed <= 20; seed++)
            {
                var g3 = At("g", 10.5, 10.5, false, "w_machete"); var a = At("a", 12.2, 10.5, true, "w_shiv", skill: 0);
                var b3 = Start(new GridField(30, 20), seed, g3, a);
                Assert.That(b3.Overwatch(g3), Is.True);
                var plays = new List<AppliedPlay>(); b3.PlayResolved += plays.Add;
                var ap = a.C.Ap; var cost = b3.Preview(a, g3).Ap;
                var hit = b3.Blow(a, g3);
                Assert.That(hit.Interrupts.Single().Attacker, Is.SameAs(g3)); Assert.That(g3.Watch, Is.Null, "one blow");
                Assert.That(ap - a.C.Ap, Is.EqualTo(cost));
                Assert.That(plays[0], Is.SameAs(hit.Interrupts[0].Strikes[0]), "shown in the order they are ordered");
                foreach (var chain in plays.GroupBy(p => p.Unit))
                    foreach (var (p, q) in chain.Zip(chain.Skip(1), (p, q) => (p, q)))
                        Assert.That(Tactics.Dist(p.X, p.Z, q.FromX, q.FromZ), Is.LessThan(1e-9), $"seed {seed}: each of {chain.Key}'s plays starts on the end of the one before");
            }
        }

        [Test]
        public void AnAnswerAndABlowCarriedOnAreStruckFromContactToo()
        {
            int ripostes = 0, stepped = 0;
            for (uint seed = 1; seed < 80; seed++)
            {
                var a = At("a", 10.2, 10.5, true, "w_machete", skill: 0); var d = At("d", 11.9, 10.5, false, "w_shiv", skill: 100);
                var b = Start(new GridField(30, 20), seed, a, d);
                var hit = b.Blow(a, d);
                if (hit.Followups.Count == 0) continue;
                ripostes++;
                var p = hit.Followups[0].Strikes[0]; var s = b.StepsIn.Last();
                stepped += s.Taken ? 1 : 0;
                Assert.That(s.Unit, Is.SameAs(d));
                Assert.That(From(p, a), Is.LessThanOrEqualTo(Battle.Touches(d) + 1e-6), $"seed {seed}: {s}");
                Assert.That((d.PX, d.PZ), Is.EqualTo((p.X, p.Z)), "the place is the blow's end");
                Assert.That(Battle.Wrap(p.FromFacing - Battle.Heading(p.FromX, p.FromZ, a.PX, a.PZ) + (Battle.AimState(d) is string aim ? AimBlades.Of(aim, false) : BlowTurns.Of(p.State, false))), Is.EqualTo(0).Within(1e-6), "turned to them, less the blow's own angle");
            }
            Assert.That(ripostes, Is.GreaterThan(3)); Assert.That(stepped, Is.GreaterThan(0), "one of them had to step");
            var carried = 0;
            for (uint seed = 1; seed < 40; seed++)
            {
                var k = At("k", 10.5, 10.5, false, "w_shiv", skill: 200); k.C.Sheet.Perks["cleave"] = 1;
                var v1 = At("v1", 11.5, 10.5, true); var v2 = At("v2", 11.0, 12.0, true);
                var b = Start(new GridField(30, 20), seed, k, v1, v2);
                v1.C.Sheet.Hp = 1;
                var hit = b.Blow(k, v1);
                var f = hit.Followups.FirstOrDefault(x => x.Kind == "cleave");
                if (f == null) continue;
                carried++;
                Assert.That(From(f.Strikes[0], v2), Is.LessThanOrEqualTo(Battle.Touches(k) + 1e-6));
                Assert.That((k.PX, k.PZ), Is.EqualTo((f.Strikes[0].X, f.Strikes[0].Z)));
            }
            Assert.That(carried, Is.GreaterThan(3));
        }

        [Test]
        public void AnImplantsArmStrikesFromContactToo()
        {
            var a = At("a", 10.2, 10.5, false); var t = At("t", 0, 0, true);
            Assert.That(Chrome.Install(a.C.Sheet, "ch_arm_breaker", 1, 100, 5, 0.99), Is.EqualTo("clean"));
            var b = Start(new GridField(30, 20), 3, a, t);
            t.Place(11.9, 10.5);
            var plan = b.PlanBionic(a, "break", t); var ap = a.C.Ap;
            Assert.That(plan.Ok, Is.True, plan.Reason);
            Assert.That(b.Execute(a, new AiStep { Kind = "break", Target = t }).Done, Is.True);
            Assert.That((b.StepsIn.Single().Taken, ap - a.C.Ap), Is.EqualTo((true, plan.Ap)));
            Assert.That(Tactics.Dist(b.StepsIn[0].X, b.StepsIn[0].Z, t.PX, t.PZ), Is.EqualTo(Battle.Contact(a)).Within(1e-6));
        }

        [Test]
        public void ARunEndsWhereItsBlowIsStruckFrom()
        {
            var a = At("a", 10.5, 10.5, false, "w_machete"); a.C.Sheet.Perks["charge"] = 1;
            var t = At("t", 16.5, 10.5, true);
            var b = Start(new GridField(30, 20), 3, a, t);
            var hit = b.Charge(a, t);
            Assert.That(From(hit.Strikes[0], t), Is.LessThanOrEqualTo(Battle.Touches(a) + 1e-6));
            Assert.That(b.StepsIn.Single().Taken, Is.False, "no second step");
        }

        [Test]
        public void TheSameSeedIsTheSameFightAndEveryBlowOfItIsFromContactOrSaysWhy()
        {
            (string Course, int Blows, int Stepped) Fight(uint seed, string w)
            {
                var us = new List<BattleUnit>();
                for (var i = 0; i < 3; i++) { us.Add(At($"p{i}", 12.5, 10.5 + 4 * i, false, w, i == 1)); us.Add(At($"h{i}", 26.5, 10.5 + 4 * i, true, w, i == 2)); }
                us[0].C.IsPlayer = true;
                var b = new Battle(Arena.Field("cover"), new Rng(seed));
                b.Start(us);
                var sb = new System.Text.StringBuilder(); var blows = 0; var bad = new List<string>();
                b.PlayResolved += p => sb.Append($"{p.Unit} {p.State} {p.FromX:R} {p.FromZ:R} {p.X:R} {p.Z:R};");
                Arena.Play(b, 40, null, false);
                foreach (var s in b.StepsIn) { blows++; if (s.Distance > Battle.Touches(s.Unit) + 1e-6 && s.Reason == null) bad.Add(s.ToString()); }
                Assert.That(b.StepsIn.Count, Is.EqualTo(b.History.Count(h => h.Strikes.Any(p => p != null))), "a step asked for before every blow");
                Assert.That(bad, Is.Empty);
                return (sb.ToString(), blows, b.StepsIn.Count(s => s.Taken));
            }
            foreach (var w in new[] { null, "w_shiv", "w_machete", "w_spear" })
                for (uint seed = 1; seed <= 3; seed++)
                {
                    var one = Fight(seed, w); var two = Fight(seed, w);
                    Assert.That(two.Course, Is.EqualTo(one.Course), $"{w ?? "bare hands"}, seed {seed}");
                    Assert.That(one.Blows, Is.GreaterThan(5)); Assert.That(one.Stepped, Is.GreaterThan(0));
                }
        }

        /// <summary>A hand-to-hand fighter who struck and is not hurt does not walk off with what AP are left: the foe's further blows were
        /// weighed at contact and not a step back, though they follow for an AP and strike as often (2026-12-23: 41 % of blows with the
        /// fists were followed by a walk off, 9 % before there was a step to contact).</summary>
        [Test]
        public void WhoeverStruckAndIsNotHurtStaysInTheFight()
        {
            foreach (var w in new[] { null, "w_knuckles", "w_shiv" })
                foreach (var who in new[] { Archetypes.Raider, Archetypes.Companion })
                {
                    int blows = 0, off = 0;
                    for (uint seed = 1; seed <= 12; seed++)
                    {
                        var a = Arena.Unit("a", 10.5, 10.5, who == Archetypes.Raider, w, skill: 60, archetype: who); var t = Arena.Unit("t", 12.2, 10.5 + seed % 4 * 0.1, who != Archetypes.Raider, w, skill: 60);
                        var b = Start(new GridField(30, 20), seed, a, t);
                        for (var round = 0; round < 3; round++)
                        {
                            a.C.Ap = 7;
                            while (a.C.Ap > 0)
                            {
                                foreach (var u in new[] { a, t }) u.C.Sheet.Hp = Sheet.Derived(u.C.Sheet).MaxHp;
                                var s = b.Choose(a);
                                if (s.Kind == "move" && s.Why == "close in") { b.WalkTo(a, s.X, s.Z); continue; }
                                if (s.Kind == "move" && Battle.Distance(a, t) <= Reach(a)) off++;
                                if (s.Kind != "attack") break;
                                Assert.That(b.Execute(a, s).Done, Is.True);
                                blows++;
                            }
                        }
                    }
                    Assert.That(blows, Is.GreaterThan(30), $"{who}, {w ?? "bare hands"}: blows struck");
                    TestContext.WriteLine($"{who}, {w ?? "bare hands"}: {blows} blows, {off} walks off after them");
                    Assert.That(off, Is.Zero, $"{who}, {w ?? "bare hands"}: walked off after {blows} blows");
                }
        }

        /// <summary>They still leave for a reason: badly hurt, or the ground burning under them.</summary>
        [Test]
        public void WhoeverIsBadlyHurtOrStandsInFireStillDrawsBack()
        {
            AiStep Next(double hp, bool fire, uint seed)
            {
                var a = Arena.Unit("a", 10.5, 10.5, false, null); var t = Arena.Unit("t", 11.3, 10.5, true, null, skill: 90);
                var b = Start(new GridField(30, 20), seed, a, t);
                t.C.Sheet.Hp = Sheet.Derived(t.C.Sheet).MaxHp;
                a.C.Sheet.Hp = Math.Max(1, (int)(Sheet.Derived(a.C.Sheet).MaxHp * hp)); a.C.Ap = 2;
                if (fire) b.Surfaces.At(10, 10).Fire = 3;
                return b.Choose(a);
            }
            for (uint seed = 1; seed <= 6; seed++)
            {
                Assert.That(Next(1, false, seed).Kind, Is.Not.EqualTo("move"), "unhurt, on good ground: stays");
                Assert.That(Next(0.15, false, seed).Kind, Is.EqualTo("move"), "badly hurt");
                Assert.That(Next(1, true, seed).Kind, Is.EqualTo("move"), "in a fire");
            }
        }

        /// <summary>What stops blows short of contact, by weapon and reason, in the output: people crowding round, or cover that is really there
        /// (read again here off the field by points 2 cm apart, not by the step's own line).</summary>
        [Test]
        public void WhatStopsABlowShortOfContactIsCountedAndIsReallyThere()
        {
            var bad = new List<string>(); var all = new List<BlowStep>();
            foreach (var w in new[] { null, "w_shiv", "w_pipe", "w_machete", "w_spear", "w_sledge" })
            {
                var steps = new List<BlowStep>();
                foreach (var name in Arena.Fields)
                    for (uint seed = 1; seed <= 6; seed++)
                    {
                        var us = new List<BattleUnit>();
                        for (var i = 0; i < 3; i++) { us.Add(At($"p{i}", 12.5, 10.5 + 4 * i, false, w, i == 1)); us.Add(At($"h{i}", 28.5, 10.5 + 4 * i, true, w, i == 2)); }
                        us[0].C.IsPlayer = true;
                        var g = Arena.Field(name); var b = new Battle(g, new Rng(seed));
                        b.Start(us);
                        Arena.Play(b, 40, null, false);
                        steps.AddRange(b.StepsIn);
                        foreach (var s in b.StepsIn.Where(s => s.Reason == "a wall or low cover between"))
                        {
                            double d = Tactics.Dist(s.FromX, s.FromZ, s.TargetX, s.TargetZ), far = d - s.Contact; var open = true;
                            bool Ground(double x, double z) => g.CellAt((int)Math.Floor(x), (int)Math.Floor(z)) == GridField.Open;
                            for (var m = 0.0; m <= d && open; m += 0.02)
                                open = Ground(s.FromX + (s.TargetX - s.FromX) * m / d, s.FromZ + (s.TargetZ - s.FromZ) * m / d) || m > far && m > d - 0.05;
                            if (open) bad.Add($"{w ?? "bare hands"}, {name}, seed {seed}: {s}");
                        }
                    }
                var shorts = steps.Where(s => s.Distance > Battle.Touches(s.Unit) + 1e-6).ToList();
                bad.AddRange(shorts.Where(s => s.Reason == null).Select(s => $"no reason: {s}"));
                all.AddRange(shorts);
                TestContext.WriteLine($"{w ?? "bare hands"}: {steps.Count} blows, {shorts.Count / (double)steps.Count:0.0%} struck from beyond contact: "
                                      + string.Join(", ", shorts.GroupBy(s => s.Reason).OrderByDescending(r => r.Count()).Select(r => $"{r.Key} {r.Count() / (double)steps.Count:0.0%}")));
            }
            TestContext.WriteLine("all: " + string.Join(", ", all.GroupBy(s => s.Reason).OrderByDescending(r => r.Count()).Select(r => $"{r.Key} {r.Count() / (double)all.Count:0%}")));
            Assert.That(bad, Is.Empty, string.Join("\n", bad.Take(10)));
        }

        [Test]
        public void AfterABlowTheFightSavesItsPlacesAndReadsItsCoverFromThem()
        {
            var g = new GridField(40, 30).Rect(12, 9, 12, 9, GridField.Low);
            var a = At("a", 10.3, 10.5, false, "w_shiv"); var t = At("t", 12.05, 10.5, true, "w_shiv"); var s = At("s", 30.5, 10.5, true, "w_pistol9", ammo: "a_9mm");
            var b = Start(g, 5, a, t, s);
            _ = b.Preview(s, a);   // (what was read of the old place is not read again)
            b.Blow(a, t);
            Assert.That(b.StepsIn[0].Taken, Is.True);
            var fresh = new Battle(g, new Rng(1)); fresh.Start(new[] { a, t, s });
            Assert.That((b.CoverAt(s, s.PX, s.PZ, a, a.PX, a.PZ).Level, b.Preview(s, a).Chance, b.SeesPoint(s, a.PX, a.PZ)), Is.EqualTo((fresh.CoverAt(s, s.PX, s.PZ, a, a.PX, a.PZ).Level, fresh.Preview(s, a).Chance, fresh.SeesPoint(s, a.PX, a.PZ))));
            var kept = b.Snapshot().Units.Single(u => u.Id == "a");
            Assert.That((kept.PX, kept.PZ, kept.Facing ?? double.NaN), Is.EqualTo((a.PX, a.PZ, a.Facing)));
        }
    }
}
