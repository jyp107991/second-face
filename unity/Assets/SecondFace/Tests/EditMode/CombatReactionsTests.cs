using System.Linq;
using NUnit.Framework;
using SecondFace.Core;
using SecondFace.Core.Combat;
using SecondFace.Core.Stats;

namespace SecondFace.Tests
{
    /// <summary>COMBAT.md C3 (overwatch, ambush, interrupts from perks) and C7 (suppression, cover fire).</summary>
    public class CombatReactionsTests
    {
        [SetUp] public void Load() => ContentFixture.Db();

        private static Battle Start(GridField g, uint seed, params BattleUnit[] us)
        {
            var b = new Battle(g, new Rng(seed));
            b.Start(us);
            foreach (var u in us) u.C.Ap = CombatRules.MaxAp(u.C);
            return b;
        }

        [Test]
        public void OverwatchFiresOnceOnWhoeverMovesInSightAtAPenalty()
        {
            var g = new GridField(40, 30);
            var w = Arena.Unit("w", 5.5, 15.5, false, "w_pistol9", "a_9mm", skill: 40);
            var m = Arena.Unit("m", 18.5, 3.5, true, "w_pistol9", "a_9mm");
            m.C.Sheet.Hp = 500;
            var b = Start(g, 1, w, m);
            Assert.That(b.Overwatch(w), Is.True);
            Assert.That(w.C.Ap, Is.Zero, "holding a shot ends the turn");
            m.C.Ap = 10;
            var o = b.Moved(m, 18.5, 12.5, 9);
            Assert.That(o.Reactions.Count, Is.EqualTo(1));
            Assert.That(o.Reactions[0].Attacker, Is.SameAs(w));
            Assert.That(o.Reactions[0].Kind, Is.EqualTo("reaction"));
            Assert.That(w.Watch, Is.Null, "one shot");
            var opts = b.OptsFor(w, m); opts.Reaction = true;
            Assert.That(CombatRules.Breakdown(w.C, m.C, opts).Of("reaction"), Is.EqualTo(-Tactics.ReactionPenalty));
            Assert.That(b.Moved(m, 18.5, 20.5, 8).Reactions, Is.Empty, "spent");
        }

        [Test]
        public void OverwatchKeepsToItsConeAndItsSight()
        {
            var g = new GridField(40, 30).Rect(10, 0, 10, 12, GridField.Wall);
            var w = Arena.Unit("w", 5.5, 15.5, false, "w_pistol9", "a_9mm");
            var m = Arena.Unit("m", 18.5, 25.5, true, "w_pistol9", "a_9mm");
            var hid = Arena.Unit("h", 15.5, 2.5, true, "w_pistol9", "a_9mm");
            var b = Start(g, 1, w, m, hid);
            Assert.That(b.Overwatch(w, 1, -1, 30), Is.True, "a cone to the south-east");
            m.C.Ap = 10;
            Assert.That(b.Moved(m, 22.5, 25.5, 4).Reactions, Is.Empty, "outside the cone");
            hid.C.Ap = 10;
            Assert.That(b.Moved(hid, 15.5, 8.5, 6).Reactions, Is.Empty, "behind the wall");
            Assert.That(w.Watch, Is.Not.Null, "still held");
        }

        [Test]
        public void TheOverwatchPerkHoldsByItselfAndShootsSteady()
        {
            var g = new GridField(40, 30);
            var w = Arena.Unit("w", 5.5, 15.5, false, "w_pistol9", "a_9mm", player: true);
            w.C.Sheet.Perks["overwatch"] = 1;
            var m = Arena.Unit("m", 18.5, 3.5, true, "w_pistol9", "a_9mm");
            var b = new Battle(g, new Rng(2));
            b.Start(new[] { w, m });
            var u = b.NextTurn();
            for (var i = 0; i < 4 && u != w; i++) { b.EndTurn(); u = b.NextTurn(); }
            Assert.That(u, Is.SameAs(w));
            b.EndTurn();
            Assert.That(w.Watch, Is.Not.Null, "4+ AP left: it watches");
            Assert.That(w.C.Evasion, Is.Zero, "the AP is held, not banked");
            m.C.Ap = 10; m.C.Sheet.Hp = 500;
            var o = b.Moved(m, 18.5, 14.5, 11);
            Assert.That(o.Reactions.Count, Is.EqualTo(1));
            Assert.That(b.History.Last(h => h.Kind == "reaction").Attacker, Is.SameAs(w));
            // what it held lapses at its own next turn
            b.Overwatch(w); Assert.That(w.Watch, Is.Null, "no AP left to hold another");
        }

        [Test]
        public void HeldShotsLapseAtTheHoldersNextTurn()
        {
            var g = new GridField(40, 30);
            var w = Arena.Unit("w", 5.5, 15.5, false, "w_pistol9", "a_9mm", player: true);
            var m = Arena.Unit("m", 30.5, 15.5, true, "w_pistol9", "a_9mm");
            var b = new Battle(g, new Rng(2));
            b.Start(new[] { w, m });
            for (var u = b.NextTurn(); u != null; u = b.NextTurn())
            {
                if (u == w) { if (b.Round > 1) { Assert.That(w.Watch, Is.Null); break; } b.Overwatch(w); }
                b.EndTurn();
            }
        }

        [Test]
        public void AnAmbushFiresSteadyFromHidingAndSpringsTogether()
        {
            var g = new GridField(40, 30);
            var a1 = Arena.Unit("a1", 25.5, 10.5, true, "w_pistol9", "a_9mm", skill: 40);
            var a2 = Arena.Unit("a2", 25.5, 20.5, true, "w_pistol9", "a_9mm", skill: 40);
            a1.C.Sheet.Perks["shadow_strike"] = 1;
            var m = Arena.Unit("m", 5.5, 2.5, false, "w_pistol9", "a_9mm", player: true);
            m.C.Sheet.Hp = 500;
            var b = new Battle(g, new Rng(3));
            b.Start(new[] { m, a1, a2 });
            b.Ambush(a1, 1, -1, 0, 60); b.Ambush(a2, 1, -1, 0, 60);
            Assert.That(a1.Hidden && a2.Hidden, Is.True);
            Assert.That(b.Watches().Any(v => v.Unit.Hostile), Is.False, "the UI does not show a hidden ambush");
            m.C.Ap = 10;
            var o = b.Moved(m, 12.5, 10.5, 11);
            Assert.That(o.Reactions.Select(r => r.Attacker), Does.Contain(a1));
            Assert.That(a1.Hidden || a2.Hidden, Is.False, "the group is sprung");
            var shot = o.Reactions.First(r => r.Attacker == a1);
            Assert.That(shot.Result.Hits.Where(h => h.Hit).All(h => h.Crit), Is.True, "Shadow Strike: from hiding, every hit a crit");
        }

        [Test]
        public void CoverFireAnswersAnAttackFirstAndPinsTheAttacker()
        {
            var g = new GridField(40, 30);
            var cover = Arena.Unit("c", 5.5, 20.5, false, "w_carbine556", "a_556", skill: 70);
            var friend = Arena.Unit("f", 5.5, 10.5, false, "w_pistol9", "a_9mm", player: true);
            var att = Arena.Unit("e", 18.5, 12.5, true, "w_pistol9", "a_9mm");
            att.C.Sheet.Hp = 500; friend.C.Sheet.Hp = 500;
            var b = Start(g, 4, cover, friend, att);
            Assert.That(b.CoverFire(cover, friend), Is.True);
            var pv = b.Preview(att, friend, ShotOptions.Snap);
            Assert.That(pv.Answered, Does.Contain(cover), "the preview warns");
            var hit = b.Attack(att, friend);
            Assert.That(hit.Interrupts.Count, Is.EqualTo(1));
            Assert.That(hit.Interrupts[0].Attacker, Is.SameAs(cover));
            if (hit.Interrupts[0].Result.Hits.Any(h => h.Hit)) Assert.That(Status.Has(att.C, Status.Suppressed), Is.True, "a hit pins");
            Assert.That(b.History.IndexOf(hit.Interrupts[0]), Is.LessThan(b.History.IndexOf(hit)), "the answer comes first");
        }

        [Test]
        public void SuppressionPinsTakesAPAndAimAndAMoveDrawsTheShot()
        {
            var g = new GridField(40, 30);
            var s = Arena.Unit("s", 5.5, 15.5, false, "w_smg9", "a_9mm", player: true, skill: 50);
            var t = Arena.Unit("t", 20.5, 15.5, true, "w_pistol9", "a_9mm");
            t.C.Sheet.Hp = 500;
            var b = new Battle(g, new Rng(5));
            b.Start(new[] { s, t }, ourMove: true);
            var u = b.NextTurn();
            Assert.That(u, Is.SameAs(s));
            var loaded = s.C.Inv.EquippedAt("primary").Loaded;
            var morale = t.C.Morale;
            var hit = b.Suppress(s, t);
            Assert.That(hit, Is.Not.Null);
            Assert.That(s.C.Inv.EquippedAt("primary").Loaded, Is.EqualTo(loaded - 6), "a burst's rounds");
            Assert.That(Status.Has(t.C, Status.Suppressed), Is.True);
            Assert.That(t.C.Morale, Is.LessThan(morale), "it shakes the nerve");
            b.EndTurn();
            u = b.NextTurn();
            Assert.That(u, Is.SameAs(t));
            Assert.That(t.C.Ap, Is.EqualTo(CombatRules.MaxAp(t.C) - 1), "pinned: an AP less");
            Assert.That(b.Preview(t, s, ShotOptions.Snap).Hit.Of("status"), Is.EqualTo(-15), "and 15 aim");
            var o = b.Moved(t, 20.5, 20.5, 5);
            Assert.That(o.Reactions.Count, Is.EqualTo(1));
            Assert.That(o.Reactions[0].Kind, Is.EqualTo("suppression"));
            b.EndTurn();
            Assert.That(Status.Has(t.C, Status.Suppressed), Is.False, "it lasts through the target's next turn");
            // the perk pins harder
            s.C.Sheet.Perks["suppressing_fire"] = 1;
            SecondFace.Core.Inventory.Inv.Reload(s.C.Inv);
            s.C.Ap = 10; s.Watch = null;
            b.Suppress(s, t);
            Assert.That(Status.Get(t.C, Status.Suppressed).Power, Is.EqualTo(2));
        }

        [Test]
        public void ARiposteAnswersAMissedBlowAndAFollowThroughCarriesAKill()
        {
            var g = new GridField(30, 20);
            // a missed blow at a master of blades is answered
            BattleHit hit = null;
            for (uint seed = 1; seed < 60 && (hit == null || hit.Followups.Count == 0); seed++)
            {
                var att = Arena.Unit("a", 10.5, 10.5, true, "w_pipe", skill: 0);
                var def = Arena.Unit("d", 11.5, 10.5, false, "w_machete", player: true, skill: 100);
                att.C.Sheet.Hp = 500;
                var b = Start(g, seed, att, def);
                Assert.That(Sheet.HasFlag(def.C.Sheet, "m_melee_riposte"), Is.True);
                hit = b.Attack(att, def);
                if (hit.Result.Hits.Any(h => h.Hit)) hit = null;
            }
            Assert.That(hit, Is.Not.Null, "a miss in sixty tries");
            Assert.That(hit.Followups.Single().Kind, Is.EqualTo("riposte"));
            // a kill with a blade carries on to the next within reach
            var k = Arena.Unit("k", 10.5, 10.5, false, "w_machete", player: true, skill: 200);
            k.C.Sheet.Perks["cleave"] = 1;
            var v1 = Arena.Unit("v1", 11.5, 10.5, true); v1.C.Sheet.Hp = 1;
            var v2 = Arena.Unit("v2", 10.5, 11.5, true); v2.C.Sheet.Hp = 300;
            var bc = Start(g, 9, k, v1, v2);
            BattleHit kh = null;
            for (var i = 0; i < 10 && v1.Alive; i++) { k.C.Ap = 10; kh = bc.Attack(k, v1); }
            Assert.That(v1.Alive, Is.False);
            Assert.That(kh.Followups.Any(f => f.Kind == "cleave" && f.Defender == v2), Is.True);
        }

        [Test]
        public void GuardsStrikeWhoeverStepsWithinReach()
        {
            var g = new GridField(30, 20);
            var gd = Arena.Unit("g", 10.5, 10.5, false, "w_machete", skill: 60);
            var m = Arena.Unit("m", 20.5, 10.5, true, "w_pistol9", "a_9mm");
            m.C.Sheet.Hp = 500;
            var b = Start(g, 1, gd, m);
            Assert.That(b.Overwatch(gd), Is.True);
            Assert.That(gd.Watch.Mode, Is.EqualTo(Watch.Guard));
            m.C.Ap = 10;
            Assert.That(b.Moved(m, 15.5, 10.5, 5).Reactions, Is.Empty, "out of reach");
            Assert.That(b.Moved(m, 11.5, 10.5, 4).Reactions.Count, Is.EqualTo(1), "steps within reach");
        }

        /// <summary>The step mechanism (ruled 2026-12-02): a place taken from the body at the end of a clip that applies its root
        /// (<see cref="Battle.Shifted"/>) costs no AP, draws no held shot though it steps into their sight, and leaves every held shot as it
        /// was; the sight, cover and paths asked after it are what a battle with the unit there from the start gives; a shift is recorded
        /// from a millimetre.</summary>
        [Test]
        public void AShiftCostsNoApDrawsNoHeldShotAndIsAskedAfresh()
        {
            // a wall (x 10, z 0-13) hides the mover's place from the watchers; its new place is in the open, beside a low wall (x 20)
            Battle Make(double mx, double mz, out BattleUnit w, out BattleUnit a, out BattleUnit m, out BattleUnit h)
            {
                var g = new GridField(40, 30).Rect(10, 0, 10, 12, GridField.Wall).Rect(20, 14, 20, 17, GridField.Low);
                w = Arena.Unit("w", 5.5, 15.5, false, "w_pistol9", "a_9mm", skill: 40);
                a = Arena.Unit("a", 5.5, 20.5, false, "w_pistol9", "a_9mm", skill: 40);
                m = Arena.Unit("m", mx, mz, true, "w_pistol9", "a_9mm");
                h = Arena.Unit("h", 30.5, 25.5, true, "w_pistol9", "a_9mm");
                m.C.Sheet.Hp = 500;
                var b = Start(g, 1, w, a, m, h);
                Assert.That(b.Overwatch(w), Is.True); Assert.That(b.Overwatch(a), Is.True); Assert.That(b.Overwatch(h), Is.True);
                m.C.Ap = 5;
                return b;
            }
            var bt = Make(14.5, 5.5, out var w1, out var a1, out var m1, out var h1);
            // (the turn's caches filled from the old place)
            Assert.That(bt.SeesPoint(w1, m1.PX, m1.PZ), Is.False, "the precondition: the old place is hidden from the watcher");
            Assert.That(bt.Sees(w1, m1), Is.False);
            bt.CoverAt(w1, w1.PX, w1.PZ, m1, m1.PX, m1.PZ);
            bt.MoveCost(m1, 25.5, 20.5);
            var ap = bt.Units.Select(u => u.C.Ap).ToList();
            var held = bt.Units.Select(u => (u.Watch, u.Watch?.Mode, u.Watch?.Shots, u.Watch?.HalfAngle, u.Watch?.DirX, u.Watch?.DirZ)).ToList();
            int hist = bt.History.Count, log = bt.Log.Count, hp = m1.C.Sheet.Hp;

            // (A1, ruled 2026-12-03 19:40Z) the place is taken where the battle orders the clip, at resolution (Battle.OrderPlay), not from the
            // body: a heavy hit's own row, turned (the facing) onto the way to the new place and scaled (the body's scale) to reach it, so the
            // same properties are read across the wall. A real body's travel is centimetres; the facing and the scale are the test's levers, the
            // formula is the game's.
            double Toward(BattleUnit u, double tx, double tz, out double scale)
            {
                Assert.That(AppliedSteps.TryGet("hit_front_torso_built", "hit_front", out var row), Is.True, "the heavy hit's row");
                double rx = row.X, rz = row.Z, dx = tx - u.PX, dz = tz - u.PZ;
                scale = System.Math.Sqrt(dx * dx + dz * dz) / System.Math.Sqrt(rx * rx + rz * rz) * row.HumanScale;
                // (the end is the place plus the row turned by minus the facing: the facing that turns it onto the way)
                return Battle.Wrap((System.Math.Atan2(rz, rx) - System.Math.Atan2(dz, dx)) * 180.0 / System.Math.PI);
            }
            m1.Facing = Toward(m1, 21.5, 15.5, out var big); m1.BodyScale = big;
            var play = bt.OrderPlay(m1, "hit_front");
            Assert.That(play != null && play.Shifts && play.Snap == 0, Is.True, "the heavy hit's clip applies its root, its end standable");
            Assert.That((play.FromX, play.FromZ), Is.EqualTo((14.5, 5.5)), "(ruling 1a) the play starts on the battle's place before it");
            var d = bt.Shifts.Count > 0 ? bt.Shifts[^1].Metres : 0;

            Assert.That(d, Is.EqualTo(Tactics.Dist(14.5, 5.5, 21.5, 15.5)).Within(1e-6));
            Assert.That(m1.PX, Is.EqualTo(21.5).Within(1e-6), "the place"); Assert.That(m1.PZ, Is.EqualTo(15.5).Within(1e-6), "the place");
            Assert.That((m1.C.X, m1.C.Y), Is.EqualTo(((int)System.Math.Round(m1.PX), (int)System.Math.Round(m1.PZ))), "its cell with it");
            Assert.That(bt.Units.Select(u => u.C.Ap), Is.EqualTo(ap), "no AP spent by anyone");
            Assert.That(bt.Units.Select(u => (u.Watch, u.Watch?.Mode, u.Watch?.Shots, u.Watch?.HalfAngle, u.Watch?.DirX, u.Watch?.DirZ)), Is.EqualTo(held),
                        "every held shot as it was: none fired, none spent");
            Assert.That(bt.History.Count, Is.EqualTo(hist), "no shot");
            Assert.That(m1.C.Sheet.Hp, Is.EqualTo(hp));
            Assert.That(bt.Log.Count, Is.EqualTo(log), "nothing said in the fight's log");
            Assert.That(bt.Shifts.Count, Is.EqualTo(1));
            var sh = bt.Shifts[0];
            Assert.That((sh.Unit, sh.FromX, sh.FromZ, sh.Why), Is.EqualTo((m1, 14.5, 5.5, "hit_front")));
            Assert.That(sh.X, Is.EqualTo(21.5).Within(1e-6)); Assert.That(sh.Z, Is.EqualTo(15.5).Within(1e-6));

            // asked afresh: as a battle with the mover there from the start
            var bf = Make(21.5, 15.5, out var w2, out var a2, out var m2, out var h2);
            Assert.That(bf.SeesPoint(w2, m2.PX, m2.PZ), Is.True, "the precondition: the new place is in the watcher's sight");
            Assert.That(bt.SeesPoint(w1, m1.PX, m1.PZ), Is.EqualTo(bf.SeesPoint(w2, m2.PX, m2.PZ)));
            Assert.That(bt.Sees(w1, m1), Is.EqualTo(bf.Sees(w2, m2)));
            Assert.That(bt.Sees(m1, w1), Is.EqualTo(bf.Sees(m2, w2)));
            Assert.That(bt.Sees(a1, m1), Is.EqualTo(bf.Sees(a2, m2)));
            Assert.That(bt.SeesPoint(m1, h1.PX, h1.PZ), Is.EqualTo(bf.SeesPoint(m2, h2.PX, h2.PZ)));
            var c1 = bt.CoverAt(w1, w1.PX, w1.PZ, m1, m1.PX, m1.PZ); var c2 = bf.CoverAt(w2, w2.PX, w2.PZ, m2, m2.PX, m2.PZ);
            Assert.That((c1.Level, c1.Flanked, c1.HighGround), Is.EqualTo((c2.Level, c2.Flanked, c2.HighGround)), "cover against the watcher");
            Assert.That(c1.Level, Is.Not.EqualTo("none"), "the precondition: the low wall covers the new place");
            Assert.That(bt.MoveCost(m1, 25.5, 20.5), Is.EqualTo(bf.MoveCost(m2, 25.5, 20.5)), "the walk's cost from the new place");

            // under a millimetre: taken, not recorded
            double px0 = m1.PX, pz0 = m1.PZ;
            m1.Facing = Toward(m1, px0 + 0.0005, pz0, out var tiny); m1.BodyScale = tiny;
            Assert.That(bt.OrderPlay(m1, "hit_front").Shifts, Is.True);
            Assert.That(Tactics.Dist(px0, pz0, m1.PX, m1.PZ), Is.EqualTo(0.0005).Within(1e-9));
            Assert.That(bt.Shifts.Count, Is.EqualTo(1));
        }
    }
}
