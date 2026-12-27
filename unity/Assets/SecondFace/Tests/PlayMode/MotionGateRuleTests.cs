using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace SecondFace.Tests
{
    /// <summary>
    /// The owner's answers of 2026-12-16 (docs/PEOPLE_MOTION.md §4) as the gate implements them: <see cref="MotionProbe"/>'s
    /// rules and the gate's own limits and judgement (<see cref="HumanMotionGateTests.LimitsFor"/>, <see cref="HumanMotionGateTests.Judge"/>),
    /// on synthetic motion at 60 fps. Each answer: (i) the real pattern the owner named passes; (ii) the real faults still fail.
    /// </summary>
    public class MotionGateRuleTests
    {
        private const float Dt = 1f / 60f;

        private static List<string> Why(string state, string measure, List<float> vals)
        {
            var lim = HumanMotionGateTests.LimitsFor(state).First(l => l.M == measure);
            return HumanMotionGateTests.Judge(lim, vals, out _, out _, out _, out _, out _, out _, out _);
        }
        private static void Pass(string state, string m, List<float> v, string what) { var w = Why(state, m, v); Assert.IsEmpty(w, $"{what}: {m} {string.Join("; ", w)}"); }
        private static void Fail(string state, string m, List<float> v, string what) => Assert.IsNotEmpty(Why(state, m, v), $"{what}: {m} passed");

        // ---------------------------------------------------------------- Q4: the feet (F4, F1)
        // A foot: the heel's sole point 8 cm under and 5 cm behind the ankle, the ball's 8 cm under and 15 cm ahead (rigid on the foot).
        private static readonly Vector3 HeelLoc = new(0f, -0.08f, -0.05f), BallLoc = new(0f, -0.08f, 0.15f);
        private const string Stand = "combat:ready:rifle";   // a state held to F4 (and F1)

        /// <summary>The probe's F4 samples of a motion given as the foot's pose per frame (ankle, rotation), on flat ground at y 0.</summary>
        private static List<float> F4(IList<(Vector3 A, Quaternion R)> poses)
        {
            var visit = new List<MotionProbe.Foot>();
            for (var i = 1; i < poses.Count; i++)
            {
                Vector3 H(int j) => MotionProbe.OnFoot(poses[j].A, poses[j].R, HeelLoc);
                Vector3 B(int j) => MotionProbe.OnFoot(poses[j].A, poses[j].R, BallLoc);
                float V(Vector3 a, Vector3 b) { var d = a - b; d.y = 0f; return d.magnitude / Dt * 100f; }
                visit.Add(new MotionProbe.Foot(H(i).y, V(H(i), H(i - 1)), B(i).y, V(B(i), B(i - 1)), 0, Mathf.Min(H(i).y, B(i).y), poses[i].A.x, poses[i].A.z));
            }
            var into = new List<float>();
            MotionProbe.F4Samples(visit, into, 60f);
            return into;
        }
        /// <summary>The rule before 2026-12-16: the ankle's speed while it is within 2 cm of its lowest in the visit.</summary>
        private static List<float> AnkleF4(IList<(Vector3 A, Quaternion R)> poses)
        {
            var low = poses.Min(p => p.A.y);
            var o = new List<float>();
            for (var i = 1; i < poses.Count; i++)
                if (poses[i].A.y <= low + 0.02f) { var d = poses[i].A - poses[i - 1].A; d.y = 0f; o.Add(d.magnitude / Dt * 100f); }
            return o;
        }
        /// <summary>A foot turned by <paramref name="rot"/> about a fixed world point, the sole point <paramref name="local"/> kept there.</summary>
        private static (Vector3, Quaternion) About(Vector3 at, Vector3 local, Quaternion rot) => (at - rot * local, rot);
        private static List<(Vector3, Quaternion)> Motion(int frames, System.Func<float, (Vector3, Quaternion)> pose)
            => Enumerable.Range(0, frames).Select(i => pose(Mathf.Clamp01(i / (frames * 0.5f)))).ToList();   // moves over the first half, holds

        [Test]
        public void TheFeetBearOnTheBallOrTheHeel()
        {
            var ball = new Vector3(0f, 0f, 0.15f);
            var heel = new Vector3(0f, 0f, -0.05f);
            // (Unity's +x turn lifts what is behind the turning point) (i) a heel raised 20° over a fixed ball (the ball's sole point stays on the ground): planted
            var raise = Motion(60, t => About(ball, BallLoc, Quaternion.Euler(20f * t, 0f, 0f)));
            Pass(Stand, "F4", F4(raise), "a heel raised over a fixed ball");
            // (i) a pivot on a fixed ball, 60° in half a second (flat foot): planted; the ankle swings round at 31 cm/s
            var pivot = Motion(60, t => About(ball, BallLoc, Quaternion.Euler(0f, 60f * t, 0f)));
            Pass(Stand, "F4", F4(pivot), "a pivot on a fixed ball");
            Fail(Stand, "F4", AnkleF4(pivot), "the same pivot read at the ankle (the rule before 2026-12-16)");
            // (i) heel-only contact, toes raised 20°, the heel fixed: planted (read at the heel)
            var toesUp = Motion(60, t => About(heel, HeelLoc, Quaternion.Euler(-20f * t, 0f, 0f)));
            Pass(Stand, "F4", F4(toesUp), "toes raised over a fixed heel");
            // (ii) the planted ball sliding 15 cm/s under a raised heel
            var slide = Enumerable.Range(0, 60).Select(i => About(ball + Vector3.forward * 0.15f * i * Dt, BallLoc, Quaternion.Euler(20f, 0f, 0f))).ToList();
            Fail(Stand, "F4", F4(slide), "the planted ball sliding under a raised heel");
            // (ii) a flat foot sliding 12 cm/s
            var flat = Enumerable.Range(0, 60).Select(i => (Vector3.up * 0.08f + Vector3.right * 0.12f * i * Dt, Quaternion.identity)).ToList();
            Fail(Stand, "F4", F4(flat), "a flat foot sliding");
            // (ii) heel-only contact, the heel sliding 15 cm/s (toes up: read at the heel)
            var heelSlide = Enumerable.Range(0, 60).Select(i => About(heel + Vector3.forward * 0.15f * i * Dt, HeelLoc, Quaternion.Euler(-20f, 0f, 0f))).ToList();
            Fail(Stand, "F4", F4(heelSlide), "the heel sliding under raised toes");
            // (ii) a flat foot turning on its heel: the ball scrubs across the ground (the owner named the ball's pivot only)
            var heelPivot = Motion(60, t => About(heel, HeelLoc, Quaternion.Euler(0f, 60f * t, 0f)));
            Fail(Stand, "F4", F4(heelPivot), "a flat foot turning on its heel");
        }

        [Test]
        public void TheSoleIsReadWhereItBears()
        {
            List<float> F1(float heel, float ball) => Enumerable.Repeat(MotionProbe.ContactHeight(heel, ball), 40).ToList();
            const string fight = "combat:strike:unarmed";
            // (i) a heel 8 cm up over a ball on the ground; raised toes over a heel on the ground
            Pass(fight, "F1", F1(8f, 0.2f), "a heel raised over a planted ball");
            Fail(fight, "F1", Enumerable.Repeat(8f, 40).Concat(Enumerable.Repeat(0.2f, 40)).ToList(), "the same read at both points (the rule before 2026-12-16)");
            Pass(fight, "F1", F1(0.1f, 6f), "toes raised over a planted heel");
            // (ii) the ball sunk 3.5 cm under a raised heel; the heel sunk under raised toes; a flat foot floating 2.8 cm
            Fail(fight, "F1", F1(8f, -3.5f), "a ball sunk into the ground");
            Fail(fight, "F1", F1(-3.5f, 6f), "a heel sunk into the ground");
            Fail(fight, "F1", F1(2.8f, 2.9f), "a flat foot floating");
            // (ii) quiet standing's tiptoe is still F2's: a heel 3 cm up over the ball fails standing
            Fail("idle", "F2", Enumerable.Repeat(3f, 40).ToList(), "a standing heel raised 3 cm");
        }

        // ---------------------------------------------------------------- the owner's answers of 2026-12-21: Q1, Q3, Q4
        /// <summary>Q1: a planted foot as the calibration defines one (measures.contacts); a swing leaves F4.</summary>
        [Test]
        public void ASwingingFootIsNotASlide()
        {
            // a foot's frames at 60 fps: low (m) and the ankle's level place (m)
            List<float> low = new(); List<Vector2> an = new();
            void Run(int n, float h, float speed) { for (var i = 0; i < n; i++) { low.Add(h); an.Add((an.Count > 0 ? an[^1] : Vector2.zero) + Vector2.right * speed * Dt); } }
            Run(30, 0f, 0f); Run(30, 0.05f, 2f); Run(30, 0f, 0f);   // stance, a swing 5 cm up at 2 m/s, stance
            var p = MotionProbe.Planted(low, an, 60f);
            Assert.IsTrue(p.Take(29).All(x => x), "the first stance"); Assert.IsTrue(p.Skip(61).All(x => x), "the second stance");
            Assert.IsTrue(p.Skip(31).Take(29).All(x => !x), "the swing");
            // a lift-off at speed (the sole still under 2.5 cm, the ankle at 1.5 m/s) is the swing's, not the stance's
            low.Clear(); an.Clear(); Run(30, 0f, 0f); Run(6, 0.01f, 1.5f); Run(30, 0.08f, 2f);
            p = MotionProbe.Planted(low, an, 60f);
            Assert.IsTrue(p.Skip(31).Take(5).All(x => !x), "the lift-off at speed");
            // a blip of 2 frames off the ground inside a stance is joined (round(0.025 x 60) = 2); 3 frames are not
            low.Clear(); an.Clear(); Run(20, 0f, 0f); Run(2, 0.03f, 0f); Run(20, 0f, 0f);
            Assert.IsTrue(MotionProbe.Planted(low, an, 60f).All(x => x), "a 2-frame blip");
            low.Clear(); an.Clear(); Run(20, 0f, 0f); Run(3, 0.03f, 0f); Run(20, 0f, 0f);
            Assert.AreEqual(40, MotionProbe.Planted(low, an, 60f).Count(x => x), "a 3-frame lift");
            // a touch of 2 frames alone is not a stance
            low.Clear(); an.Clear(); Run(10, 0.05f, 0f); Run(2, 0f, 0f); Run(10, 0.05f, 0f);
            Assert.IsTrue(MotionProbe.Planted(low, an, 60f).All(x => !x), "a 2-frame touch");
            // F4: a step's skim at 1 cm and 150 cm/s while the ankle moves 1.5 m/s was a slide before 2026-12-21; now the swing's
            var visit = new List<MotionProbe.Foot>();
            for (var i = 0; i < 60; i++) visit.Add(new MotionProbe.Foot(0f, 0.5f, 0f, 0.5f, 0, 0f, 0f, 0f));
            for (var i = 0; i < 8; i++) visit.Add(new MotionProbe.Foot(0.01f, 150f, 0.01f, 150f, 0, 0.01f, 0.025f * (i + 1), 0f));
            var f4 = new List<float>(); MotionProbe.F4Samples(visit, f4, 60f);
            Pass(Stand, "F4", f4, "a step's skim at its lift-off");
            Assert.AreEqual(60, f4.Count, "the skim's frames left out");
        }

        /// <summary>Q3: the stance's width across the pelvis's front, smoothed over 3 s (measures.body_front 'stand').</summary>
        [Test]
        public void TheStanceIsMeasuredAcrossTheHips()
        {
            Assert.AreEqual(180, MotionProbe.FrontFrames(60f), "moving_avg's w at 60 fps");
            // moving_avg on fronts turning 0 -> 90 deg over 9 frames, w 4: frame 0 averages frames 0..2, frame 4 frames 2..6
            var fronts = Enumerable.Range(0, 9).Select(i => Quaternion.Euler(0f, 90f * i / 8f, 0f) * Vector3.forward).ToList();
            var sx = new List<double> { 0d }; var sz = new List<double> { 0d };
            foreach (var f in fronts) { sx.Add(sx[^1] + f.x); sz.Add(sz[^1] + f.z); }
            Vector3 Mean(int a, int b) { var m = Vector3.zero; for (var i = a; i < b; i++) m += fronts[i]; return m.normalized; }
            Assert.Less((MotionProbe.Smoothed(sx, sz, 0, 9, 4) - Mean(0, 3)).magnitude, 1e-5f, "the window shrinks at the start");
            Assert.Less((MotionProbe.Smoothed(sx, sz, 4, 9, 4) - Mean(2, 7)).magnitude, 1e-5f, "a whole window");
            Assert.Less((MotionProbe.Smoothed(sx, sz, 8, 9, 4) - Mean(6, 9)).magnitude, 1e-5f, "and at the end");
            // feet 30 cm apart across a pelvis turned 20 deg from the root: 30 across the hips; 28.2 across the root (the rule before)
            var front = Quaternion.Euler(0f, 20f, 0f) * Vector3.forward;
            var d = Vector3.Cross(Vector3.up, front) * 0.30f;   // the ankles' line, 30 cm across the pelvis
            Assert.AreEqual(30f, MotionProbe.StanceWidth(d, front), 1e-3f);
            Assert.AreEqual(28.19f, MotionProbe.StanceWidth(d, Vector3.forward), 0.01f);
        }

        // ---------------------------------------------------------------- Q3: the working arm (A1, A2)
        private static Dictionary<string, List<float>> Arms(string state, IEnumerable<(float A1L, float A1R, float A2L, float A2R)> frames)
        {
            var d = new Dictionary<string, List<float>> { ["A1"] = new(), ["A2"] = new() };
            foreach (var f in frames) MotionProbe.ArmSamples(MotionProbe.WorkingArm(state), f.A1L, f.A1R, f.A2L, f.A2R, (m, v) => d[m].Add(v));
            return d;
        }

        [Test]
        public void AFightIsJudgedByTheWorkingArm()
        {
            const string fight = "combat:strike:unarmed";   // A1 ≤ 88.5 (112), A2 100.4 … 149.3 (41.1 … 161.3)
            var jab = Enumerable.Range(0, 60).Select(i => (20f + 50f * Mathf.Sin(i * 0.1f) * Mathf.Sin(i * 0.1f), 12f, 105f + 30f * Mathf.Sin(i * 0.1f) * Mathf.Sin(i * 0.1f), 18f)).ToList();
            // (i) a working arm jabbing with the off arm idle at the side
            var w = Arms(fight, jab);
            Pass(fight, "A1", w["A1"], "a jab, the off arm idle"); Pass(fight, "A2", w["A2"], "a jab, the off arm idle");
            Fail(fight, "A2", Arms("idle", jab)["A2"], "the same arms pooled (the rule before 2026-12-16)");
            // (ii) the working elbow folded past the real fighters' cap; the working arm raised past it
            Fail(fight, "A2", Arms(fight, jab.Select(f => (f.Item1, f.Item2, 150f, f.Item4)))["A2"], "a working elbow folded to 150°");
            Fail(fight, "A1", Arms(fight, jab.Select(f => (f.Item1, 120f, f.Item3, f.Item4)))["A1"], "an arm raised to 120°");
            // (ii) standing keeps both arms: one arm held out fails as before
            Fail("idle", "A1", Arms("idle", Enumerable.Repeat((8f, 45f, 15f, 15f), 60))["A1"], "a standing arm held out");
            // (ii) an arm through the torso is C1's, which the working arm does not touch: a forearm point 2 cm under a drawn surface
            var v = new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(-0.5f, 0f, 0.5f) };
            var t = new[] { 0, 2, 1, 0, 3, 2 };   // facing up (+y): below it is inside
            var c1 = Enumerable.Repeat(MotionProbe.DrawnDepth(new Vector3(0.05f, -0.02f, 0.05f), v, t, null, null, 0.2f) * 100f, 20).ToList();
            Assert.AreEqual(2f, c1[0], 0.05f, "the depth a forearm 2 cm inside reads");
            Fail(fight, "C1", c1, "an arm 2 cm through the torso");
        }

        // ---------------------------------------------------------------- Q2: the crouch held, and the throw's own limits
        [Test]
        public void ACrouchCountsOnceItIsHeld()
        {
            const string crouch = "combat:crouch:rifle";
            foreach (var arms in new[] { "pistol", "melee", "unarmed", "club2" })
            {
                Assert.IsTrue(MotionProbe.Crouch($"combat:cover:{arms}"), arms + ": the other weapons' crouch is read as the long gun's");
                Assert.That(HumanMotionGateTests.LimitsFor($"combat:cover:{arms}").Select(l => (l.M, l.Lo, l.Hi)), Is.EqualTo(HumanMotionGateTests.LimitsFor(crouch).Select(l => (l.M, l.Lo, l.Hi))));
                Assert.IsFalse(MotionProbe.Crouch($"combat:cover_up:{arms}"), "the way up counts from its first frame");
            }
            // the crouch's held measures are its calibrated limits (CrouchLimits), every other holds over the whole state
            var all = HumanMotionGateTests.LimitsFor(crouch).Select(l => l.M).ToList();
            CollectionAssert.AreEquivalent(all.Where(MotionProbe.HeldOnly), new[] { "K1", "Kb", "H1", "H2", "H3", "F2", "F3w", "A1", "A2" });
            CollectionAssert.AreEquivalent(all.Where(m => !MotionProbe.HeldOnly(m)), new[] { "F1", "F4", "C1", "WG1", "WG2" });
            // held as the calibration defines its crouch (motion_calibration.md §7): hips <= 0.70 h0, hips under 0.2 m/s, both feet down
            // (each foot's lower sole point under 3 cm); standing 1 m here, so the hips' heights are shares of it
            Assert.IsTrue(MotionProbe.Held(0.69f, 1f, 0f, 0f, 0f)); Assert.IsTrue(MotionProbe.Held(0.70f, 1f, 0f, 0f, 0f));
            Assert.IsFalse(MotionProbe.Held(0.71f, 1f, 0f, 0f, 0f), "not low enough");
            Assert.IsTrue(MotionProbe.Held(0.6f, 1f, 0.19f, 0.029f, 0.029f)); Assert.IsTrue(MotionProbe.Held(0.6f, 1f, -0.19f, 0f, 0f));
            Assert.IsFalse(MotionProbe.Held(0.6f, 1f, 0.2f, 0f, 0f), "still going down"); Assert.IsFalse(MotionProbe.Held(0.6f, 1f, -0.25f, 0f, 0f), "rising");
            Assert.IsFalse(MotionProbe.Held(0.6f, 1f, 0f, 0.03f, 0f), "the left foot up"); Assert.IsFalse(MotionProbe.Held(0.6f, 1f, 0f, 0f, 0.05f), "the right foot up");
            // down from standing (hips 1.0 -> 0.55 of standing over 0.6 s, 0.75 m/s) and held 3 s: the straighter knee 3° -> 125°;
            // footUp(i): frames on which one foot is lifted 5 cm (a step within the crouch)
            Dictionary<string, List<float>> Run(System.Func<float, float> c1, System.Func<float, float> knee, System.Func<int, bool> footUp = null)
            {
                var d = new Dictionary<string, List<float>> { ["K1"] = new(), ["C1"] = new() };
                var prev = 1f;
                for (var i = 0; i < 216; i++)
                {
                    var t = Mathf.Clamp01(i / 36f); var hips = Mathf.Lerp(1f, 0.55f, t);
                    var held = MotionProbe.Held(hips, 1f, (hips - prev) / Dt, footUp != null && footUp(i) ? 0.05f : 0f, 0f);
                    prev = hips;
                    if (MotionProbe.Counts(crouch, "K1", held)) d["K1"].Add(knee(t));
                    if (MotionProbe.Counts(crouch, "C1", held)) d["C1"].Add(c1(t));
                }
                return d;
            }
            var good = Run(_ => 0.1f, t => Mathf.Lerp(3f, 125f, t));
            Pass(crouch, "K1", good["K1"], "a held crouch"); Pass(crouch, "C1", good["C1"], "a held crouch");
            Assert.AreEqual(216, good["C1"].Count, "C1 counts the way down too");
            Assert.AreEqual(216 - 37, good["K1"].Count, "K1 counts from the first frame still and low");
            // a step within the held crouch (one foot 5 cm up for 20 frames) is not held: those frames leave K1's samples (the
            // calibration's both-feet clause), the rest of the hold still counts
            Assert.AreEqual(216 - 37 - 20, Run(_ => 0.1f, t => Mathf.Lerp(3f, 125f, t), i => i is >= 100 and < 120)["K1"].Count, "a step in the crouch");
            Fail(crouch, "K1", Enumerable.Range(0, 216).Select(i => Mathf.Lerp(3f, 125f, Mathf.Clamp01(i / 36f))).ToList(), "the way down counted (the rule before 2026-12-16)");
            // (ii) a clipping hold; an arm through the body on the way down only; a held crouch on a straight knee
            Fail(crouch, "C1", Run(t => t >= 1f ? 2f : 0.1f, t => Mathf.Lerp(3f, 125f, t))["C1"], "a clipping crouch hold");
            Fail(crouch, "C1", Run(t => t is > 0.3f and < 0.6f ? 2f : 0.1f, t => Mathf.Lerp(3f, 125f, t))["C1"], "clipping on the way down");
            Fail(crouch, "K1", Run(_ => 0.1f, _ => 10f)["K1"], "a held crouch on a straight knee");
        }

        [Test]
        public void AThrowHasItsOwnLimits()
        {
            const string thr = "combat:throw:rifle";
            List<float> Seq(float a, float b) => Enumerable.Range(0, 60).Select(i => Mathf.Lerp(a, b, i / 59f)).ToList();
            // (i) a stepping throw: the feet pass 8 cm apart and stride to 70, the back knee 90°, the head turned 80° on the chest
            Pass(thr, "F3w", Seq(8f, 70f), "a stepping throw's stance"); Pass(thr, "Kb", Seq(30f, 90f), "a throw's back knee");
            Pass(thr, "H2", Seq(0f, 80f), "a throw's head on the chest");
            // (ii) outside the real throwers' band: a stance past 90.4 cm, the head turned 120° or dropped 30°, a heel lifted 12 cm, the
            // knee past 113
            Fail(thr, "F3w", Seq(20f, 95f), "a stance past the throwers' cap"); Fail(thr, "H2", Seq(0f, 120f), "the head wrenched past it");
            Fail(thr, "H1", Seq(0f, -30f), "the head dropped past it");
            Fail(thr, "F2", Seq(0f, 12f), "a heel lifted past it"); Fail(thr, "Kb", Seq(30f, 118f), "a knee folded past it");
            // a hit keeps the strike's (only the throw has its own)
            Assert.AreEqual(16.4f, HumanMotionGateTests.LimitsFor("combat:hit:rifle").First(l => l.M == "F3w").Lo, 1e-4f);
        }

        [Test]
        public void TheAimsElbowMovesWithEachBody()
        {
            const string aim = "combat:aim:rifle";
            var a2 = HumanMotionGateTests.LimitsFor(aim).First(l => l.M == "A2");
            // the trigger elbow at the shot (Wan Din & Rambely 2012): 118 -+ 2.054 x 8.63, the caps the limits
            Assert.AreEqual(100.3f, a2.Lo, 0.05f); Assert.AreEqual(135.7f, a2.Hi, 0.05f);
            Assert.AreEqual(a2.Lo, a2.CapLo, 1e-4f); Assert.AreEqual(a2.Hi, a2.CapHi, 1e-4f);
            // the paper's actor (166.3 cm, Drillis & Contini's segments, ANSUR's grip): his d, and no shift for him
            const float H = HumanMotionGateTests.AimPaperStatureCm;
            float up = HumanMotionGateTests.DcUpperArm * H, eg = (HumanMotionGateTests.DcForearm + HumanMotionGateTests.AnsurGripShare * HumanMotionGateTests.DcHand) * H;
            Assert.AreEqual(31.76f, HumanMotionGateTests.AimPaperD, 0.02f);
            Assert.AreEqual(0f, HumanMotionGateTests.AimDelta(up, eg), 0.01f);
            // (i) the flexion puts the grip at d (the law of cosines)
            var f = HumanMotionGateTests.AimFlexAt(30f, 32f, 35f);
            Assert.AreEqual(35f, Mathf.Sqrt(30f * 30f + 32f * 32f - 2f * 30f * 32f * Mathf.Cos((180f - f) * Mathf.Deg2Rad)), 1e-3f);
            // (ii) on the same rifle a longer arm bends its elbow more, a shorter less: the actor's arm 10 % longer +6.2°, 10 % shorter -7.8°
            Assert.AreEqual(6.2f, HumanMotionGateTests.AimDelta(up * 1.1f, eg * 1.1f), 0.2f);
            Assert.AreEqual(-7.8f, HumanMotionGateTests.AimDelta(up * 0.9f, eg * 0.9f), 0.2f);
            // (iii) an arm that cannot reach the paper's grip is out (NaN), never clamped to a straight arm
            Assert.IsTrue(float.IsNaN(HumanMotionGateTests.AimDelta(15f, 15f)));
            Assert.IsTrue(float.IsNaN(HumanMotionGateTests.AimFlexAt(30f, 1f, 20f)));
        }

        // ---------------------------------------------------------------- a guard after a throw (ruled 2026-12-22)

        /// <summary>The arms' limits, read from held guards, wait for the crossfade's end in a guard after a throw; nothing else there
        /// waits, and no other state's reading changes.</summary>
        [Test]
        public void AThrownGuardsArmsCountOnceItsCrossfadeIsOver()
        {
            foreach (var arms in new[] { "melee", "unarmed" })
            {
                var st = $"combat:after_throw:{arms}";
                foreach (var m in new[] { "A1", "A2" }) { Assert.IsFalse(MotionProbe.Counts(st, m, true, false), m + " in the crossfade"); Assert.IsTrue(MotionProbe.Counts(st, m, true, true), m + " after it"); }
                foreach (var m in new[] { "K1", "Kb", "H1", "F1", "F2", "F3w", "F4", "C1", "A1.first", "A2.first", "GH" }) Assert.IsTrue(MotionProbe.Counts(st, m, true, false), m + ": from the first frame");
                Assert.That(HumanMotionGateTests.LimitsFor(st).Select(l => l.M), Is.EqualTo(HumanMotionGateTests.LimitsFor($"combat:guard:{arms}").Select(l => l.M).Append("GH")), "the guard's own limits, and the hold's");
            }
            foreach (var st in new[] { "combat:guard:melee", "combat:guard:unarmed", "combat:ready:rifle", "combat:after_throw:rifle", "combat:crouch:rifle", "combat:cover:melee", "combat:throw:rifle", "combat:strike:melee", "stand" })
                foreach (var m in new[] { "A1", "A2", "K1", "F4" })
                    foreach (var held in new[] { false, true })
                        Assert.That(MotionProbe.Counts(st, m, held, false), Is.EqualTo(MotionProbe.Counts(st, m, held)), $"{st} {m}: as before");
        }

        /// <summary>A guard held later than the longest real raise fails on its own line.</summary>
        [Test]
        public void AThrownGuardHeldTooLateFails()
        {
            Pass("combat:after_throw:melee", "GH", new List<float> { 0.23f }, "the arms up as the crossfade ends");
            Pass("combat:after_throw:melee", "GH", new List<float> { 0.8f }, "as slow as the slowest real raise");
            Fail("combat:after_throw:melee", "GH", new List<float> { 0.85f }, "slower than any real raise found");
            Assert.IsTrue(HumanMotionGateTests.GuardArmsIn(60f, 130f)); Assert.IsFalse(HumanMotionGateTests.GuardArmsIn(20f, 47f), "the arms hanging"); Assert.IsFalse(HumanMotionGateTests.GuardArmsIn(125f, 130f), "an arm past the cap");
        }

        // ---------------------------------------------------------------- 2026-12-26: three readings from real fighters (docs/qa/motion_calibration.md §15)
        [Test]
        public void ABlowsElbowBendsAsRealFightersBendIt()
        {
            const string blow = "combat:strike:unarmed";
            List<float> Elbow(float guard) => Enumerable.Range(0, 120).Select(i => guard - 32f * Mathf.Pow(Mathf.Sin(i / 119f * Mathf.PI), 8)).ToList();
            Pass(blow, "A2", Elbow(144f), "a punch out of a guard bent to 144° (12 of 14 fighters bend past 140.5)");
            Fail(blow, "A2", Elbow(152f), "a guard folded past them");
            Fail(blow, "A2", Elbow(120f), "an arm that stays open");
            Fail(blow, "A2", Elbow(144f).Select((v, i) => i == 5 ? 165f : v).ToList(), "one frame folded past any of them");
            // what the fighters did not ask for stays: how high the arm is raised, and the guard's own elbow
            Fail(blow, "A1", Enumerable.Repeat(90f, 60).ToList(), "an arm raised past the limit there was");
            Assert.AreEqual(146.9f, HumanMotionGateTests.LimitsFor("combat:guard:unarmed").First(l => l.M == "A2").Hi, 1e-4f);
        }

        /// <summary>A foot that stands, steps <paramref name="far"/> m in a swing of 18 frames, slides on for <paramref name="settle"/> frames at 60 cm/s as it lands, and stands.</summary>
        private static List<MotionProbe.Foot> Step(float far, int settle, float height = 0.08f, int stand = 60)
        {
            var visit = new List<MotionProbe.Foot>(); var x = 0f;
            void Add(float h, float v) { x += v / 100f * Dt; visit.Add(new MotionProbe.Foot(h, v, h, v, 0, h, x, 0f)); }
            for (var i = 0; i < stand; i++) Add(0f, 0f);
            for (var i = 0; i < 18; i++) Add(height, far * 100f / (18 * Dt));
            for (var i = 0; i < settle; i++) Add(0f, 60f);
            for (var i = 0; i < stand; i++) Add(0f, 0f);
            return visit;
        }
        private static List<float> Slides(List<MotionProbe.Foot> visit, bool steps) { var o = new List<float>(); MotionProbe.F4Samples(visit, o, 60f, steps); return o; }

        [Test]
        public void AStepsLandingIsNotAStandingFootsSlide()
        {
            const string fight = "combat:after_throw:melee";
            // five frames from landing to rest, as the middle one of 123 real landings: a fault by the reading before, none by this
            Fail(fight, "F4", Slides(Step(0.4f, 5), false), "a real landing (the reading before 2026-12-26)");
            Pass(fight, "F4", Slides(Step(0.4f, 5), true), "a real landing");
            // a foot that slides on after it is down still fails: ten frames, five of them past the landing
            Fail(fight, "F4", Slides(Step(0.4f, 10), true), "a foot that slides on after landing");
            // no step, no landing: a foot that flickers off the floor and comes down where it was, or that is dragged along the floor
            Fail(fight, "F4", Slides(Step(0.02f, 5), true), "a flicker taken for a step");
            Fail(fight, "F4", Slides(Step(0.4f, 5, 0f), true), "a foot dragged along the floor");
            // the state's own first frames are no landing: nothing before them was read
            var begins = Slides(Step(0.4f, 5).Skip(78).ToList(), true);
            Assert.AreEqual(5, begins.Count(v => v > 10f), "a state that begins on a sliding foot");
            // both ends of the step: 5 frames after it lands, 3 before it lifts, no more
            var planted = Enumerable.Range(0, 100).Select(i => i < 40 || i >= 58).ToList();
            var at = Enumerable.Range(0, 100).Select(i => new Vector2(i < 40 ? 0f : i >= 58 ? 0.4f : 0.2f, 0f)).ToList();
            CollectionAssert.AreEqual(new[] { 37, 38, 39, 58, 59, 60, 61, 62 }, MotionProbe.StepEdges(planted, at, planted.Select(p => p ? 0f : 0.05f).ToList(), 60f).Select((e, i) => e ? i : -1).Where(i => i >= 0));
            CollectionAssert.DoesNotContain(MotionProbe.StepEdges(planted, at, planted.Select(_ => 0.01f).ToList(), 60f), true, "a foot that never left the floor");
            // and only in a fight: everyday feet are read as they were
            Fail("idle", "F4", Slides(Step(0.4f, 5), false), "an everyday foot");
        }

        [Test]
        public void AFrameBetweenTwoMovesIsHeldToEither()
        {
            const string thr = "combat:throw_more:melee";   // the head's tilt: a throw's ≤ 8.7 (9.2), a guard's ≤ 19.5
            var lim = HumanMotionGateTests.LimitsFor(thr).First(l => l.M == "H3");
            List<float> Read(float tilt, string shown, int frames = 12)
            {
                var v = Enumerable.Range(0, 100).Select(i => i < frames ? tilt : 4f).ToList();
                return MotionProbe.ByWhatIsShown(v, v.Select((_, i) => i < frames ? shown : null).ToList(), set => HumanMotionGateTests.BandOf(set, "H3"), lim.Lo, lim.Hi);
            }
            Pass(thr, "H3", Read(15f, "guard|throw"), "the guard's own tilt while the throw blends in");
            Fail(thr, "H3", Read(15f, null), "the same tilt once the throw alone is shown");
            Fail(thr, "H3", Read(15f, "throw"), "the same tilt in the throw");
            Fail(thr, "H3", Read(25f, "guard|throw"), "a tilt neither allows");
            Fail(thr, "H3", Read(20.5f, "guard|throw"), "a tilt within the guard's cap and past its limit");
            Assert.AreEqual(100, Read(15f, "guard|throw").Count, "every frame is still judged");
            // no set lends what it was not measured for, and contact, the soles, the slide and the hands are never lent
            foreach (var m in new[] { "C1", "F1", "F2", "F4", "WG1", "WG2" }) Assert.IsFalse(MotionProbe.Carriage(m), m);
            Assert.IsNull(HumanMotionGateTests.BandOf("aim", "A2")); Assert.IsNull(HumanMotionGateTests.BandOf("step", "K1")); Assert.IsNull(HumanMotionGateTests.BandOf("rise", "K1"));
        }
    }
}
