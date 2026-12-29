using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Combat;
using SecondFace.Game.People;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SecondFace.Tests
{
    /// <summary>
    /// The arm clearance's job (ArmClearance.Job.cs) against the managed step it was written from: each body twice, at the same
    /// place near the world's origin, played alike frame for frame (the same controller, the same parameters and states, every
    /// runtime system on), one clone's clearance by the managed step and the other's by the job; after every frame each bone
    /// the clearance turns (the upper arms, the forearms, the hands) within <see cref="Deg"/>° in its local turn and
    /// <see cref="M"/> m in its place about the root, and every report and trace the gate reads (Diag, DiagAt, PushAt, the
    /// stages' depths and angles, Hold) at its own tolerance; through the town's states (standing, the walk, the jog, the
    /// gestures, the sneak) and the fight's (its whole-body states, the arms held), with the gate's traces off and on. A pass
    /// with both clones on the managed step first shows the twins themselves move alike (nothing else apart). The job's clone
    /// never falls back to the managed step.
    /// </summary>
    public class ClearanceJobTests
    {
        public const float Deg = 0.01f, M = 1e-5f;
        // (two ways of reckoning the same sum differ in its last digit, and where two ways out lie equally near that digit chooses: for a frame or two one twin's arm goes over and
        // the other's under, and they meet again. That is no other rule, and no test of ours can ask it away; it can ask that it is rare, short and hardly to be seen, and that
        // the job's hands are no jumpier than the managed step's. Until 2026-12-27 it asked for the last digit on every frame; run 52154886361: another choice
        // in 4 of the town's 4,350 pair-frames and in 52 of a fight's 3,750, and together again at the end. The bounds here were written before any count by them.
        // The first count by them, run 52159613801: nothing to be seen in a fight (0.24 degrees and 1.1 mm at most), yet 752 of its 3,750 pair-frames past the last digits' bounds, where 2 in 100
        // may be. Each twin goes on from its own last frame, so a choice one step made may be carried on by the ones after it, and that count cannot tell how many steps differ from how long one is carried on. So the
        // rare bound is asked where it means a step: in a pass in which both twins begin every frame from the same memory; what may be seen, and that they meet again, of twins left to themselves.
        // The first count by that, run 52162483372: 122 of the town's 4,350 pair-frames and 334 of a fight's 3,750 (0.07 degrees and 0.25 mm at most there), where 2 in 100 may be. So it was not memory alone:
        // a step's own last digits do it. How often they may is nothing to be guessed at, and 2 in 100 was a guess. It is measured instead: the managed step against itself, the second twin's upper arms
        // turned beforehand by what a float's last digits are worth here (Nudge), from the same memory every frame. If the job parts from the managed step more than twice as often as that one parts
        // from itself, it is not rounding, and the job is wrong. Twice, since the job rounds anew in its sums as well as in what it is given. Written 2026-12-27 before any count of the nudged twins.)
        /// <summary>What an eye could catch (degrees, m); how many of the pairs' frames may lie past these; how long that may last (frames); how many may lie past the two bounds above whatever the nudged twins do.</summary>
        private const float SeenDeg = 0.5f, SeenM = 0.002f, RareSeen = 0.002f, Always = 0.005f; private const int Short = 6;
        /// <summary>A millionth of a radian (degrees): six tenths of a thousandth of a millimetre at the hand, the last digit of a float six metres from the origin, where these twins stand; a 170th of <see cref="Deg"/>.</summary>
        private const float Nudge = 5.73e-5f;
        private static readonly string[] Bodies = { "Female_Adult_01", "Business_Female_02", "Male_Adult_08", "Construction_Male_03" };
        /// <summary>A body without its skin (as the players and the base bodies are): the torso's sections' step (SectionsJob).</summary>
        private const string NoSkin = "Female_Adult_09";
        /// <summary>Two in a shoulder cape over the clothes the gate dresses them in: loose cloth has a rule of its own (ArmClearance.Drape), which nobody above ever met (2026-12-28).
        /// Both are of those whose arm hangs into a cape (RbLayers.CapeOnArm): without that rule its edge holds the one's upper arm 22.2 degrees out at rest (the middle of the measured idle,
        /// cape pick 11's form C), past the 19 where it begins, so both copies have to bring it back: that they did is asked, and the report says how far.</summary>
        private static readonly string[] Caped = { "cap_Police_Male_01n", "Construction_Male_05" };
        private readonly List<GameObject> _made = new();

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            foreach (var g in _made) if (g != null) Object.Destroy(g);
            _made.Clear();
            ArmClearance.ManagedStep = false;
            yield return null;
        }

        private sealed class Pair
        {
            public string Id; public Animator A, B; public ArmClearance CA, CB;
            // (the furthest a resting arm was brought back in under a cape by each copy, and in how many frames)
            public float DrapedA, DrapedB; public int FramesA, FramesB;
            // (the branch state the twins were in last frame, and each twin's hands a frame ago, root-relative)
            public int Seen; public bool Apart, HasPrev; public readonly Vector3[] PA = new Vector3[2], PB = new Vector3[2]; public readonly Quaternion[] QA = new Quaternion[2], QB = new Quaternion[2];
        }

        /// <summary>The largest differences seen and where.</summary>
        private sealed class Worst
        {
            public float Deg, M, Diag, Trace; public string WhereDeg = "", WhereM = "", WhereDiag = "", WhereTrace = ""; public int IdxDiff, Frames, Fallbacks;
            // the branch flips: an index the step chose (DiagAt, resting) differing between the twins where it did not the frame before
            public int FirstFlip = -1, Flips, Rejoins, PairFramesApart, EndApart; public string FirstFlipWho = "";
            public float DegBefore, MBefore, EndDeg, EndM;
            // the pairs' frames past the bounds, and past what an eye could catch; the longest of those without a break
            public int Over, Seen, Longest;
            /// <summary>The pairs' frames in which the twins stood alike and one reported something else (where it was deepest, between two places as deep).</summary>
            public int Told;
            // at a flip or a rejoin: how far one twin's hand moved that frame beyond the other's (cm, degrees), and each hand's own step
            public float PopCm, PopDeg; public string PopWhere = ""; public readonly List<float> StepCm = new(), StepDeg = new(), StepCmB = new(), StepDegB = new();
            private static float P98(List<float> x) { if (x.Count == 0) return 0f; var a = x.ToArray(); System.Array.Sort(a); return a[(int)(0.98f * (a.Length - 1))]; }
            /// <summary>The second twin's hands (the job's) step no further from frame to frame than the first's, by the 98th in a hundred.</summary>
            public bool AsCalm => P98(StepCmB) <= 1.02f * P98(StepCm) + 0.01f && P98(StepDegB) <= 1.02f * P98(StepDeg) + 0.01f;
            public string Note(string what) => $"{what}: past the bounds in {Over} of {Frames} of the pairs' frames, past what an eye could catch in {Seen}, {Longest} on end at most; told of otherwise in {Told}; bones {Deg:0.00000}° ({WhereDeg}), {M * 1000f:0.0000} mm ({WhereM}); reports {Diag:0.000000} ({WhereDiag}); traces {Trace:0.000000} ({WhereTrace}); index differences {IdxDiff}; frames {Frames}; the job's clone fell back {Fallbacks}"
                + $"; flips {Flips} (first at the sequence's frame {FirstFlip} {FirstFlipWho}), rejoins {Rejoins}, pair-frames apart {PairFramesApart}; before the first flip {DegBefore:0.00000}° {MBefore * 1000f:0.0000} mm; at the end {EndApart} pairs apart, {EndDeg:0.00000}° {EndM * 1000f:0.0000} mm"
                + $"; at a flip a hand moved {PopCm:0.000} cm {PopDeg:0.000}° beyond its twin ({PopWhere}); a hand's own step a frame p98 {P98(StepCm):0.000} cm {P98(StepDeg):0.000}°, max {(StepCm.Count > 0 ? StepCm.Max() : 0f):0.000} cm {(StepDeg.Count > 0 ? StepDeg.Max() : 0f):0.000}° (twin B: p98 {P98(StepCmB):0.000} cm {P98(StepDegB):0.000}°, p90 {P90(StepDeg):0.000}° / {P90(StepDegB):0.000}°)";
            private static float P90(List<float> x) { if (x.Count == 0) return 0f; var a = x.ToArray(); System.Array.Sort(a); return a[(int)(0.9f * (a.Length - 1))]; }
        }

        /// <summary>The angle between two turns (degrees), in double from their relative turn: Quaternion.Angle reads any angle
        /// under 0.162° as 0 (it returns 0 once |dot| passes 1 - 1e-6), blind at this test's tolerance.</summary>
        public static double Ang(Quaternion a, Quaternion b)
        {
            double ax = a.x, ay = a.y, az = a.z, aw = a.w, bx = b.x, by = b.y, bz = b.z, bw = b.w;
            // inverse(a) * b, for unit a: conjugate(a) * b
            double rw = aw * bw + ax * bx + ay * by + az * bz;
            double rx = aw * bx - ax * bw - ay * bz + az * by;
            double ry = aw * by + ax * bz - ay * bw - az * bx;
            double rz = aw * bz - ax * by + ay * bx - az * bw;
            return 2.0 * System.Math.Atan2(System.Math.Sqrt(rx * rx + ry * ry + rz * rz), System.Math.Abs(rw)) * 180.0 / System.Math.PI;
        }

        private static readonly HumanBodyBones[] Turned = { HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand };

        // (where the twins first part: the frame and every field of the clearance's own state that differs then, for the report)
        private static readonly System.Reflection.FieldInfo[] StateFields = typeof(ArmClearance).GetFields(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            .Where(f => (f.FieldType == typeof(float) || f.FieldType == typeof(int) || f.FieldType == typeof(bool) || f.FieldType == typeof(Vector3)) && f.Name != "_takenFrame").ToArray();
        private static string Parted(Pair p)
        {
            var d = new List<string>();
            foreach (var f in StateFields)
            {
                var a = f.GetValue(p.CA); var b = f.GetValue(p.CB);
                if (a is float fa && b is float fb) { if (!(fa == fb || (float.IsNaN(fa) && float.IsNaN(fb))) && Mathf.Abs(fa - fb) > 1e-6f) d.Add($"{f.Name} {fa} / {fb}"); }
                else if (a is Vector3 va && b is Vector3 vb) { if ((va - vb).magnitude > 1e-6f) d.Add($"{f.Name} {va} / {vb}"); }
                else if (!Equals(a, b)) d.Add($"{f.Name} {a} / {b}");
            }
            for (var i = 0; i < p.CA.Diag.Length; i++) if (Mathf.Abs(p.CA.Diag[i] - p.CB.Diag[i]) > 1e-6f) d.Add($"Diag[{i}] {p.CA.Diag[i]} / {p.CB.Diag[i]}");
            for (var i = 0; i < p.CA.DiagAt.Length; i++) if (p.CA.DiagAt[i] != p.CB.DiagAt[i]) d.Add($"DiagAt[{i}] {p.CA.DiagAt[i]} / {p.CB.DiagAt[i]}");
            foreach (var hb in Turned)
            {
                var a = p.A.GetBoneTransform(hb); var b = p.B.GetBoneTransform(hb);
                if (a != null && b != null && Ang(a.localRotation, b.localRotation) > 1e-6) d.Add($"{hb} {Ang(a.localRotation, b.localRotation):0.000000}°");
            }
            return string.Join("; ", d);
        }
        private static readonly Dictionary<Pair, string> FirstParted = new();
        public static readonly List<string> PartedLog = new();

        private static void Compare(Pair p, Worst w, bool trace)
        {
            w.Frames++;
            if (!FirstParted.ContainsKey(p))
            {
                var why = Parted(p);
                if (why.Length > 0) { FirstParted[p] = why; PartedLog.Add($"{p.Id} first parts at frame {Time.frameCount} (Speed {p.A.GetFloat("Speed"):0.0}, resting {p.CA.DiagResting}, restW {typeof(ArmClearance).GetField("_restW", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(p.CA)}): {why}"); }
            }
            if (p.CB.FallbackWhy != null) w.Fallbacks++;
            float fDeg = 0f, fM = 0f;
            foreach (var hb in Turned)
            {
                var a = p.A.GetBoneTransform(hb); var b = p.B.GetBoneTransform(hb);
                if (a == null || b == null) continue;
                var d = (float)Ang(a.localRotation, b.localRotation);
                if (d > w.Deg) { w.Deg = d; w.WhereDeg = $"{p.Id} {hb}"; }
                var ra = a.position - p.A.transform.position; var rb = b.position - p.B.transform.position;
                var m = (ra - rb).magnitude;
                if (m > w.M) { w.M = m; w.WhereM = $"{p.Id} {hb}"; }
                fDeg = Mathf.Max(fDeg, d); fM = Mathf.Max(fM, m);
            }
            var over = fDeg > Deg || fM > M; if (over) w.Over++;
            if (fDeg > SeenDeg || fM > SeenM) { w.Seen++; w.Longest = Mathf.Max(w.Longest, ++p.Seen); } else p.Seen = 0;
            // the branch state: apart when an index the step chose differs
            var apart = p.CA.DiagResting != p.CB.DiagResting;
            for (var i = 0; i < p.CA.DiagAt.Length && !apart; i++) apart = p.CA.DiagAt[i] != p.CB.DiagAt[i];
            var changed = apart != p.Apart;
            if (apart && !p.Apart) { w.Flips++; if (w.FirstFlip < 0) { w.FirstFlip = w.Frames; w.FirstFlipWho = p.Id; } }
            if (!apart && p.Apart) w.Rejoins++;
            if (apart) w.PairFramesApart++;
            if (w.FirstFlip < 0) { w.DegBefore = Mathf.Max(w.DegBefore, fDeg); w.MBefore = Mathf.Max(w.MBefore, fM); }
            p.Apart = apart;
            // each twin's hands this frame, root-relative; their step against the frame before, and one twin's beyond the other's
            for (var h = 0; h < 2; h++)
            {
                var hb = h == 0 ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand;
                var ta = p.A.GetBoneTransform(hb); var tb = p.B.GetBoneTransform(hb);
                if (ta == null || tb == null) continue;
                var pa = Quaternion.Inverse(p.A.transform.rotation) * (ta.position - p.A.transform.position);
                var pb = Quaternion.Inverse(p.B.transform.rotation) * (tb.position - p.B.transform.position);
                var qa = Quaternion.Inverse(p.A.transform.rotation) * ta.rotation; var qb = Quaternion.Inverse(p.B.transform.rotation) * tb.rotation;
                if (p.HasPrev)
                {
                    w.StepCm.Add((pa - p.PA[h]).magnitude * 100f); w.StepDeg.Add((float)Ang(p.QA[h], qa));
                    w.StepCmB.Add((pb - p.PB[h]).magnitude * 100f); w.StepDegB.Add((float)Ang(p.QB[h], qb));
                    if (changed)
                    {
                        var cm = ((pa - p.PA[h]) - (pb - p.PB[h])).magnitude * 100f;
                        var dg = (float)Ang(Quaternion.Inverse(p.QA[h]) * qa, Quaternion.Inverse(p.QB[h]) * qb);
                        if (cm > w.PopCm) { w.PopCm = cm; w.PopWhere = $"{p.Id} {hb} at the sequence's frame {w.Frames}{(apart ? " (flip)" : " (rejoin)")}"; }
                        w.PopDeg = Mathf.Max(w.PopDeg, dg);
                    }
                }
                p.PA[h] = pa; p.PB[h] = pb; p.QA[h] = qa; p.QB[h] = qb;
            }
            p.HasPrev = true;
            if (over || apart) return;   // (what they report of two ways is of two ways: compared where the twins stand alike)
            var told = false;
            // the reports: the gaps in m (Diag 0-3), every other Diag in degrees; the indices exactly
            for (var i = 0; i < p.CA.Diag.Length; i++)
            {
                var d = Mathf.Abs(p.CA.Diag[i] - p.CB.Diag[i]) / (i < 4 ? M : Deg); told |= d > 1f;
                if (d > w.Diag) { w.Diag = d; w.WhereDiag = $"{p.Id} Diag[{i}] {p.CA.Diag[i]} / {p.CB.Diag[i]}"; }
            }
            for (var i = 0; i < p.CA.DiagAt.Length; i++) if (p.CA.DiagAt[i] != p.CB.DiagAt[i]) w.IdxDiff++;
            if (p.CA.DiagResting != p.CB.DiagResting) w.IdxDiff++;
            for (var i = 0; i < 2; i++)
            {
                var d = ((p.CA.PushAt[i] - p.A.transform.position) - (p.CB.PushAt[i] - p.B.transform.position)).magnitude / M; told |= d > 1f;
                if (d > w.Diag) { w.Diag = d; w.WhereDiag = $"{p.Id} PushAt[{i}]"; }
            }
            if (!trace) { if (told) w.Told++; return; }
            void T(float[] x, float[] y, string name, float tol)
            {
                for (var i = 0; i < x.Length && i < y.Length; i++)
                {
                    var d = Mathf.Abs(x[i] - y[i]) / tol; told |= d > 1f;
                    if (d > w.Trace) { w.Trace = d; w.WhereTrace = $"{p.Id} {name}[{i}] {x[i]} / {y[i]}"; }
                }
            }
            T(p.CA.HandDepth, p.CB.HandDepth, "HandDepth", M); T(p.CA.ForearmDepth, p.CB.ForearmDepth, "ForearmDepth", M);
            T(p.CA.StageA1, p.CB.StageA1, "StageA1", Deg); T(p.CA.Hold, p.CB.Hold, "Hold", M * 100f); T(p.CA.SwingTrace, p.CB.SwingTrace, "SwingTrace", Deg);
            T(p.CA.PushDeg, p.CB.PushDeg, "PushDeg", Deg); T(p.CA.RestDeg, p.CB.RestDeg, "RestDeg", Deg);
            // (cm, as MotionProbe's trace reads them)
            T(p.CA.HoldFlank, p.CB.HoldFlank, "HoldFlank", M * 100f); T(p.CA.RestDepth, p.CB.RestDepth, "RestDepth", M * 100f);
            T(p.CA.RestBodyY, p.CB.RestBodyY, "RestBodyY", M * 100f); T(p.CA.PushDepth, p.CB.PushDepth, "PushDepth", M * 100f);
            // the skin's flank weights MotionProbe's trace reads (0-1: a weight 1e-4 apart moves a flank's point under 1e-5 m)
            var sa = p.A.GetComponent<BodySkin>(); var sb = p.B.GetComponent<BodySkin>();
            if (sa != null && sb != null) T(new[] { sa.FlankL, sa.FlankR }, new[] { sb.FlankL, sb.FlankR }, "skin's Flank", 1e-4f);
            for (var i = 0; i < 2; i++) if (p.CA.PushPart[i] != p.CB.PushPart[i] || p.CA.RestPart[i] != p.CB.RestPart[i] || p.CA.RestBody[i] != p.CB.RestBody[i]) w.IdxDiff++;
            if (told) w.Told++;
        }

        /// <summary>The second twin's step begins its next frame from the first one's memory (what the step itself carries from frame to frame, <c>ArmClearance.State</c>): what then differs, this frame's step made.</summary>
        private static void Level(Pair p) => FromState.Invoke(p.CB, new[] { ToState.Invoke(p.CA, null) });
        private static readonly System.Reflection.MethodInfo ToState = typeof(ArmClearance).GetMethod("ToState", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance),
            FromState = typeof(ArmClearance).GetMethod("FromState", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        [DefaultExecutionOrder(10000)]
        private sealed class Watcher : MonoBehaviour
        {
            public List<Pair> Pairs; public Worst W; public bool Trace, On, Levels;
            private void LateUpdate() { if (On) foreach (var p in Pairs) { Compare(p, W, Trace); if (Trace) Draped(p); if (Levels) Level(p); } }
            private static void Draped(Pair p)
            {
                float a = Mathf.Max(p.CA.DrapeDeg), b = Mathf.Max(p.CB.DrapeDeg);
                p.DrapedA = Mathf.Max(p.DrapedA, a); p.DrapedB = Mathf.Max(p.DrapedB, b); if (a > 0f) p.FramesA++; if (b > 0f) p.FramesB++;
            }
        }

        /// <summary>The second twin's upper arms turned by <see cref="Nudge"/>, after everything that poses them and before the clearance reads them.</summary>
        [DefaultExecutionOrder(8)]
        private sealed class Nudger : MonoBehaviour
        {
            public List<Pair> Pairs; public bool On;
            private void LateUpdate()
            {
                if (!On) return;
                foreach (var p in Pairs)
                    foreach (var hb in new[] { HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm })
                    {
                        var t = p.B.GetBoneTransform(hb);
                        if (t != null) t.rotation = Quaternion.AngleAxis(Nudge, hb == HumanBodyBones.LeftUpperArm ? Vector3.forward : Vector3.right) * t.rotation;
                    }
            }
        }

        private IEnumerator Make(List<Pair> pairs)
        {
#if UNITY_EDITOR
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>("Assets/SecondFace/People/Locomotion.controller");
#else
            RocketboxCatalog cat = null; RuntimeAnimatorController controller = null;
#endif
            if (cat == null || controller == null) { Assert.Ignore("the cast's catalogue or the locomotion controller are not built"); yield break; }
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube); _made.Add(ground);
            ground.transform.localScale = new Vector3(20f, 1f, 20f); ground.transform.position = new Vector3(0f, -0.5f, 0f);
            // (the grounds' colliders where they were put before anyone stands on them: with the physics' auto-sync off, the first
            // frames' foot rays found a cube at its creation pose, MRC §19.3)
            Physics.SyncTransforms();
            var x = 0f;
            foreach (var id in Bodies.Append(NoSkin).Concat(Caped))
            {
                var prefab = cat.Get(id);
                Assert.That(prefab, Is.Not.Null, id + " in the catalogue");
                var p = SecondFace.Core.Npc.RbPeople.Of(id);
                var pair = new Pair { Id = id };
                var caped = Caped.Contains(id); var at = new Vector3(caped ? -1.6f * (1 + System.Array.IndexOf(Caped, id)) : x, 0f, 0f); if (!caped) x += 1.6f;
                for (var k = 0; k < 2; k++)
                {
                    var walker = SecondFace.Game.Play.Walker.Create(prefab, controller, at, 0f, p?.Male ?? id.Contains("Male"));
                    walker.gameObject.name = "clearance twin " + id;   // (alike: the same name, the same seeds)
                    _made.Add(walker.gameObject);
                    var worn = SecondFace.Core.Npc.RbPeople.DyesFor(p, (caped ? "gate_" : "walker_") + id, p?.Roles?.FirstOrDefault() ?? "settler", null);
                    if (caped) worn.Layers = SecondFace.Core.Npc.RbLayers.All.Where(l => l == "cape" || worn.Layers.Contains(l)).ToArray();
                    RbDress.Apply(walker.gameObject, worn);
                    // (still, by hand: no agent to push the twins apart, no walker to set the pace)
                    if (walker.Agent != null) walker.Agent.enabled = false;
                    walker.enabled = false;
                    var a = walker.Animator;
                    if (id == NoSkin && Bodies.Contains(id) == false)
                    {
                        // (the skin taken off: the clearance on the torso's sections, as for a body made without one)
                        var skin = a.GetComponent<BodySkin>();
                        if (skin != null) Object.DestroyImmediate(skin);
                        a.GetComponent<ArmClearance>().Bind();
                        walker.gameObject.name = "clearance twin no skin " + id;
                    }
                    if (k == 0) { pair.A = a; pair.CA = a.GetComponent<ArmClearance>(); } else { pair.B = a; pair.CB = a.GetComponent<ArmClearance>(); }
                }
                if (id == NoSkin) { pair.Id = id + " (no skin)"; Assert.That(pair.CA.Ready && !pair.CA.SkinReady && pair.CB.Ready && !pair.CB.SkinReady, Is.True, "the no-skin twins on the torso's sections"); }
                pairs.Add(pair);
            }
            yield return null;
            foreach (var p in pairs) if (Caped.Contains(p.Id)) Assert.That(p.A.GetComponent<BodySkin>().AnyLoose && p.B.GetComponent<BodySkin>().AnyLoose, Is.True, p.Id + " wears a cape");
        }

        private static IEnumerator Frames(int n) { for (var i = 0; i < n; i++) yield return null; }

        private static void Set(List<Pair> pairs, System.Action<Animator, ArmClearance> f) { foreach (var p in pairs) { f(p.A, p.CA); f(p.B, p.CB); } }

        private static IEnumerator Town(List<Pair> pairs)
        {
            foreach (var speed in new[] { 0f, 1.4f, 3.2f, 0f })
            {
                Set(pairs, (a, c) => { a.SetFloat("Speed", speed); a.SetBool("Sneak", false); });
                yield return Frames(90);
            }
            foreach (var g in new[] { "talk", "wave", "argue" })
            {
                Set(pairs, (a, c) => a.GetComponent<Ambient>()?.Gesture(g));
                yield return Frames(120);
            }
            Set(pairs, (a, c) => { a.SetBool("Sneak", true); a.SetFloat("Speed", 1f); });
            yield return Frames(90);
            Set(pairs, (a, c) => { a.SetBool("Sneak", false); a.SetFloat("Speed", 0f); });
            yield return Frames(60);
        }

        /// <summary>The town's states past the skin's range of the camera (ArmClearance.Step's far branch; the job's SectionsJob).</summary>
        private static IEnumerator Far(List<Pair> pairs)
        {
            var made = Camera.main == null;
            var cam = made ? new GameObject("clearance twins' far camera") { tag = "MainCamera" }.AddComponent<Camera>() : Camera.main;
            var was = cam.transform.position;
            cam.transform.position = new Vector3(2.4f, 3f, -8f);
            var keep = pairs.Select(p => p.CA.SkinRange).ToList();
            Set(pairs, (a, c) => c.SkinRange = 0.5f);
            try { yield return Town(pairs); }
            finally
            {
                for (var i = 0; i < pairs.Count; i++) { pairs[i].CA.SkinRange = keep[i]; pairs[i].CB.SkinRange = keep[i]; }
                if (made) Object.Destroy(cam.gameObject); else cam.transform.position = was;
            }
        }

        private static IEnumerator Fight(List<Pair> pairs)
        {
            var layer = pairs[0].A.GetLayerIndex(CombatMotion.FullLayer);
            Assert.That(layer, Is.GreaterThan(0), "the fight's whole-body layer");
            Set(pairs, (a, c) => { a.SetLayerWeight(layer, 1f); c.Holding = true; });
            foreach (var s in CombatMotion.States.Where(s => s.Layer == CombatMotion.FullLayer && (s.Gate == "guard" || s.Gate == "ready" || s.Gate == "aim" || s.Gate == "strike" || s.Gate == "crouch")).Take(12))
            {
                foreach (var p in pairs)
                {
                    var female = p.A.GetComponent<BodySkin>() != null && !(SecondFace.Core.Npc.RbPeople.Of(p.Id)?.Male ?? p.Id.Contains("Male"));
                    if (s.Only == (female ? "m" : "f")) continue;
                    var h = Animator.StringToHash(s.Name);
                    if (!p.A.HasState(layer, h)) continue;
                    p.A.CrossFadeInFixedTime(s.Name, 0.1f, layer); p.B.CrossFadeInFixedTime(s.Name, 0.1f, layer);
                }
                yield return Frames(60);
            }
            Set(pairs, (a, c) => { a.SetLayerWeight(layer, 0f); c.Holding = false; });
            yield return Frames(30);
        }

        /// <summary>
        /// The gate's own people run on the job: the cast made as HumanMotionGateTests makes them (the prefab, its dyes, the
        /// townsfolk's or the player's animation, every runtime system on, culling off), the gate's traces on for some
        /// (TraceStages, as MotionProbe sets it), standing and walking: no one's clearance falls back to the managed step, so the
        /// gate measures the job and not the reference.
        /// </summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator TheGatesPeopleRunOnTheJob()
        {
#if UNITY_EDITOR
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var assets = AssetDatabase.LoadAssetAtPath<SecondFace.Game.World.WorldAssets>("Assets/SecondFace/World/WorldAssets.asset");
#else
            RocketboxCatalog cat = null; SecondFace.Game.World.WorldAssets assets = null;
#endif
            if (cat == null || assets == null || assets.Locomotion == null) { Assert.Ignore("the cast's catalogue or the world's assets are not built"); yield break; }
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube); _made.Add(ground);
            ground.transform.localScale = new Vector3(30f, 1f, 30f); ground.transform.position = new Vector3(0f, -0.5f, 0f);
            var ids = new[] { "Female_Adult_01", "Male_Adult_08", "Business_Female_02", "Construction_Male_03", "Female_Adult_09", "Male_Adult_03" };
            var people = new List<(Animator A, ArmClearance C)>();
            for (var i = 0; i < ids.Length; i++)
            {
                var prefab = cat.Get(ids[i]);
                Assert.That(prefab, Is.Not.Null, ids[i]);
                var go = Object.Instantiate(prefab, new Vector3((i - 2.5f) * 1.5f, 0f, 0f), Quaternion.identity); _made.Add(go);
                go.name = "gate_" + ids[i];
                var p = SecondFace.Core.Npc.RbPeople.Of(ids[i]);
                RbDress.Apply(go, SecondFace.Core.Npc.RbPeople.DyesFor(p, "gate_" + ids[i], p?.Roles?.FirstOrDefault() ?? "settler", null));
                var a = go.GetComponentInChildren<Animator>();
                if (i == ids.Length - 1) SecondFace.Game.Play.Walker.Animate(a, assets.Locomotion, p?.Male ?? true);
                else SecondFace.Game.Play.PeopleService.Animate(a, assets.Locomotion, ids[i], p?.Male ?? true);
                a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var c = a.GetComponent<ArmClearance>();
                Assert.That(c, Is.Not.Null, ids[i] + "'s arm clearance");
                c.TraceStages = i % 2 == 0;
                people.Add((a, c));
            }
            yield return Frames(20);
            var from = new Dictionary<string, int>(ArmClearance.Fallbacks);
            var fell = new List<string>();
            foreach (var speed in new[] { 0f, 1.4f, 0f })
            {
                foreach (var (a, _) in people) a.SetFloat("Speed", speed);
                for (var f = 0; f < 90; f++)
                {
                    yield return null;
                    foreach (var (a, c) in people) if (c.Ready && c.FallbackWhy != null) fell.Add($"{a.name}: {c.FallbackWhy}");
                }
            }
            var delta = ArmClearance.Fallbacks.Where(kv => kv.Value > (from.TryGetValue(kv.Key, out var w) ? w : 0)).Select(kv => $"{kv.Key} x{kv.Value - (from.TryGetValue(kv.Key, out var w2) ? w2 : 0)}").ToList();
            Assert.That(people.All(x => x.C.SkinReady), Is.True, "every one of them on the skin");
            Assert.That(fell.Distinct().ToList(), Is.Empty, "no one fell back: " + string.Join("; ", fell.Distinct()));
            Assert.That(delta, Is.Empty, "no fall back counted: " + string.Join("; ", delta));
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator TheJobStepsAsTheManagedStepDoes()
        {
            var keep = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;   // (the same step every frame for both twins; it is the same frame for both anyway)
            try
            {
                var pairs = new List<Pair>();
                yield return Make(pairs);
                var host = new GameObject("clearance twins' watcher"); _made.Add(host);
                var watch = host.AddComponent<Watcher>();
                watch.Pairs = pairs;
                var nudger = host.AddComponent<Nudger>(); nudger.Pairs = pairs;
                var floor = new Dictionary<string, int>();   // (by sequence: in how many of the pairs' frames the managed step parts from itself, nudged)
                yield return Frames(30);
                var report = new List<string>(); var wrong = new List<string>();
                float Hang(Animator a, HumanBodyBones u, HumanBodyBones l) => Vector3.Angle(a.GetBoneTransform(l).position - a.GetBoneTransform(u).position, Vector3.down);
                foreach (var p in pairs) if (Caped.Contains(p.Id)) report.Add($"{p.Id} in a cape, at rest: the upper arms hang {Hang(p.A, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm):0.0} and {Hang(p.A, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm):0.0} degrees from the vertical");
                // (the last two from the same memory every frame, and with the traces: the managed step against itself nudged, then against the job)
                foreach (var (control, trace) in new[] { (true, false), (false, false), (true, true), (false, true) })
                {
                    foreach (var p in pairs) { p.Apart = false; p.HasPrev = false; p.DrapedA = p.DrapedB = 0f; p.FramesA = p.FramesB = 0; }   // (a pass's twins counted from level)
                    foreach (var p in pairs) { p.CA.ForceManaged = true; p.CB.ForceManaged = control; p.CA.TraceStages = trace; p.CB.TraceStages = trace; }
                    foreach (var (what, seq) in new (string, System.Func<List<Pair>, IEnumerator>)[] { ("town", Town), ("fight", Fight), ("town past the skin's range", Far) })
                    {
                        var w = new Worst();
                        var nudged = control && trace;
                        watch.W = w; watch.Trace = trace; watch.Levels = trace; watch.On = true; nudger.On = nudged;
                        long skin0 = ArmClearance.JobSkinSteps, sec0 = ArmClearance.JobSectionSteps;
                        yield return seq(pairs);
                        watch.On = false; nudger.On = false;
                        foreach (var p in pairs)
                        {
                            if (p.Apart) w.EndApart++;
                            foreach (var hb in Turned)
                            {
                                var a = p.A.GetBoneTransform(hb); var b = p.B.GetBoneTransform(hb);
                                if (a == null || b == null) continue;
                                w.EndDeg = Mathf.Max(w.EndDeg, (float)Ang(a.localRotation, b.localRotation));
                                w.EndM = Mathf.Max(w.EndM, ((a.position - p.A.transform.position) - (b.position - p.B.transform.position)).magnitude);
                            }
                        }
                        var label = $"{(nudged ? "both managed, one nudged" : control ? "control (both managed)" : "managed against the job")}, {(trace ? "each step from the same memory, traces on" : "each from its own memory")}, {what}";
                        long skinN = ArmClearance.JobSkinSteps - skin0, secN = ArmClearance.JobSectionSteps - sec0;
                        report.Add(w.Note(label) + $"; the job's steps: {skinN} on the skin, {secN} on the sections");
                        // (each way taken where it should be: near the camera whoever has a skin on it and the no-skin twin on the sections, far off everyone on the sections. w.Frames counts every
                        // pair's frames; until 2026-12-27 it was asked of the sections whole, near the camera too, which only the no-skin pair's fifth of it could ever have been)
                        var bare = what == "town past the skin's range" ? w.Frames : w.Frames / pairs.Count * pairs.Count(p => !p.CB.SkinReady);
                        if (!control && (secN < bare || skinN < w.Frames - bare || (bare == w.Frames && skinN > 0)))
                            wrong.Add($"{label}: the job's ways not as Step forks: {skinN} skin steps, {secN} sections steps over {w.Frames} frames of which {bare} without a skin");
                        foreach (var line in PartedLog) report.Add("  " + line);
                        PartedLog.Clear(); FirstParted.Clear();
                        // (the yardstick: told, not judged)
                        if (nudged) { floor[what] = w.Over + w.Told; continue; }
                        // (the same way twice is the same to the last digit, and so is the way without a choice, on the sections)
                        var exact = control || what == "town past the skin's range";
                        if ((!control && w.Fallbacks > 0) || w.EndApart > 0 || w.EndDeg > Deg || w.EndM > M
                            || (exact ? w.Deg > Deg || w.M > M || w.Flips > 0 || w.Diag > 1f || w.Trace > 1f || w.IdxDiff > 0
                                : w.Seen > RareSeen * w.Frames || w.Longest > Short || !w.AsCalm || (trace && w.Over + w.Told > Mathf.Max(Always * w.Frames, 2f * floor[what])))) wrong.Add(w.Note(label) + (trace ? $" (the managed step nudged parts from itself in {floor[what]})" : ""));
                    }
                }
                // (the last pass was the managed step against the job, with the traces: what each did for an arm under a cape)
                foreach (var p in pairs) if (Caped.Contains(p.Id)) report.Add($"{p.Id} in a cape: brought back in by up to {p.DrapedA:0.0} degrees in {p.FramesA} frames by the managed step, by {p.DrapedB:0.0} in {p.FramesB} by the job");
                foreach (var p in pairs) if (!Caped.Contains(p.Id) && (p.FramesA > 0 || p.FramesB > 0)) wrong.Add($"{p.Id} wears no cape, and an arm of theirs was brought back in under one");
                if (!pairs.Any(p => Caped.Contains(p.Id) && p.FramesA > 0 && p.FramesB > 0)) wrong.Add("no arm was brought back in under a cape by both copies: the rule was never met");
                Debug.Log("ClearanceJobTests: " + string.Join("\n", report));
                Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
            }
            finally { Time.captureDeltaTime = keep; }
        }
    }
}
