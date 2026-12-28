#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SecondFace.Core.Combat;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>
    /// The generator of the root-motion step table, tools/unity/motion/root_motion_steps.json (ruled 2026-12-02 on the root-motion
    /// probe: the step rule is read from measured data, never from a list of names; docs/COMBAT.md, "Root motion: the step rule").
    /// Every clip of the combat set (CombatMotion Clips and Spare) is played on its own actor (the clip file's own model and avatar) at
    /// the fixed 1/60 s step, at speed 1, with no foot IK, its root motion applied as Fighter.OnAnimatorMove applies it (XZ, and the yaw
    /// where the clip turns). Over each window a state plays it in (From..Cut; a loop, or a clip no state plays, whole) it reads:
    /// the step events by the gate's foot contact (MotionProbe F4: a foot is down while its ankle is within 2 cm of the lowest it has
    /// been in the window; a step event is a foot that lifts and lands 1 cm or more, flat, from where it lifted; open: lifted and not
    /// landed by the window's end), the same on the balls of the feet (the toe joints: a foot kneeling onto its toes keeps its ball
    /// down), each foot's and the feet's midpoint's net travel, the root's applied travel and yaw, and the feet's midpoint's offset
    /// from the transform in the transform's frame (x right, z forward) at the window's start, at its end, at its end had the
    /// transform stayed (the clip baked), and, for a loop, its mean. Each row carries the SHA-256 of the clip's .fbx: a row whose hash
    /// is not the file's is stale (CombatMotionTests fails it). Explicit: run it by name whenever a clip is added or changed, and
    /// commit the table it writes. Each clip is played alone (with its in-memory copy), and a window is the clip's first pass: its frames
    /// end where the clip's time stops advancing (TD 2026-12-22).
    /// </summary>
    public class RootMotionTableTests
    {
        private static readonly CultureInfo Iv = CultureInfo.InvariantCulture;
        private const float Dt = 1f / 60f;
        /// <summary>The gate's foot contact (MotionProbe F4) and the step event's landing (ruled 2026-12-02).</summary>
        private const float DownM = 0.02f, StepM = 0.01f;
        /// <summary>Clips played at once: one, with its in-memory copy (each on its own actor and graph, 4 m apart). Each row, window and
        /// path then depends on its own clip alone (coord_1127.md l.4227-4229, TD 2026-12-22): played 8 at a time, in name order, a clip's
        /// frames ran until its batch's longest clip ended and its actor stood at its place in the batch, 4 m a place, so adding a clip
        /// changed the 'frames' of every later batch's full windows and, at the fifth decimal, the paths of the clips it moved.</summary>
        private const int Batch = 1;

        private sealed class Fr { public float T; public Vector3 L, R, BL, BR, Root, D, Body; public float Yaw; public Quaternion Rot; }

        private sealed class Mover : MonoBehaviour
        {
            public Animator A; public bool Turn; public AnimationClipPlayable Cp; public bool On;
            public Transform FL, FR, TL, TR;
            private Vector3 _d; private float _yaw;
            public readonly List<Fr> Frames = new();
            private void OnAnimatorMove()
            {
                if (A == null) return;
                var d = A.deltaPosition; d.y = 0f;
                var yaw = A.deltaRotation.eulerAngles.y; if (yaw > 180f) yaw -= 360f;
                _d = d; _yaw = yaw;
                transform.position += d;
                if (Turn) transform.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * transform.rotation;
            }
            private void LateUpdate()
            {
                if (!On) return;
                Frames.Add(new Fr { T = (float)Cp.GetTime(), L = FL.position, R = FR.position, BL = TL.position, BR = TR.position, Root = transform.position, Body = A.bodyPosition, D = _d, Yaw = _yaw, Rot = transform.rotation });
                _d = Vector3.zero; _yaw = 0f;
            }
        }

        private static float Flat(Vector3 a) => new Vector2(a.x, a.z).magnitude;
        private static double R1(float v) => System.Math.Round(v, 1);
        private static double[] Xz(Vector3 v) => new[] { R1(v.x * 100f), R1(v.z * 100f) };

        /// <summary>The gate's contact on one series of points per foot: step events (count, the longest in cm, a short list), feet open
        /// at the end, how high a foot rose over its lowest (cm) and whether both are down at the window's last frame.</summary>
        private static (int Steps, float Max, int Open, string List, float Up, bool DownEnd) Contact(List<Fr> f, bool ball)
        {
            int steps = 0, open = 0; var max = 0f; var up = 0f; var downEnd = true; var list = new List<string>();
            for (var side = 0; side < 2; side++)
            {
                var min = float.MaxValue; var wasDown = true; var lifted = false; var lift = Vector3.zero; var first = true; var down = true;
                foreach (var x in f)
                {
                    var a = ball ? (side == 0 ? x.BL : x.BR) : (side == 0 ? x.L : x.R);
                    min = Mathf.Min(min, a.y);
                    up = Mathf.Max(up, a.y - min);
                    down = a.y <= min + DownM;
                    if (!first && wasDown && !down) lifted = true;
                    if (!first && down && !wasDown && lifted)
                    {
                        var d = Flat(a - lift);
                        if (d >= StepM) { steps++; max = Mathf.Max(max, d); if (list.Count < 6) list.Add(string.Format(Iv, "{0}{1:0.00}s:{2:0.0}", side == 0 ? "L" : "R", x.T, d * 100f)); }
                        lifted = false;
                    }
                    if (down) lift = a;
                    wasDown = down; first = false;
                }
                if (lifted) open++;
                if (!down) downEnd = false;
            }
            return (steps, max * 100f, open, string.Join(" ", list), up * 100f, downEnd);
        }

        private static JObject Window(List<Fr> all, string state, float from, float cut, float length, bool loop)
        {
            var t0 = from * length; var t1 = cut * length;
            var f = all.Where(x => x.T >= t0 - 1e-4f && x.T <= t1 + 1e-4f).ToList();
            // (TD 2026-12-22) the clip's first pass, as PathOf reads it: a frame whose clip time does not advance (the playable held at its
            // duration) is not the clip's, so a one-shot's held end does not count and a loop's window is exactly one cycle
            var keep = 1;
            while (keep < f.Count && f[keep].T > f[keep - 1].T + 1e-5f) keep++;
            if (keep < f.Count) f.RemoveRange(keep, f.Count - keep);
            var w = new JObject { ["state"] = state, ["from"] = System.Math.Round(from, 3), ["cut"] = System.Math.Round(cut, 3), ["frames"] = f.Count };
            if (f.Count < 3) return w;
            var (st, smax, open, slist, _, _) = Contact(f, false);
            var (bst, bmax, bopen, _, bup, bdown) = Contact(f, true);
            w["steps"] = st; w["stepMax"] = R1(smax); w["stepList"] = slist; w["open"] = open;
            w["ballSteps"] = bst; w["ballStepMax"] = R1(bmax); w["ballOpen"] = bopen; w["ballUp"] = R1(bup); w["ballsDownAtEnd"] = bdown;
            var mid0 = (f[0].L + f[0].R) * 0.5f; var mid1 = (f[^1].L + f[^1].R) * 0.5f;
            var root = Vector3.zero; var yaw = 0f;
            for (var i = 1; i < f.Count; i++) { root += f[i].D; yaw += f[i].Yaw; }
            w["feetL"] = R1(Flat(f[^1].L - f[0].L) * 100f); w["feetR"] = R1(Flat(f[^1].R - f[0].R) * 100f); w["feetMid"] = R1(Flat(mid1 - mid0) * 100f);
            w["rootNet"] = R1(Flat(root) * 100f); w["yaw"] = R1(yaw);
            Vector3 Off(Vector3 mid, Vector3 at, Quaternion rot) { var o = mid - at; o.y = 0f; return Quaternion.Inverse(rot) * o; }
            w["offStart"] = new JArray(Xz(Off(mid0, f[0].Root, f[0].Rot)));
            w["offEnd"] = new JArray(Xz(Off(mid1, f[^1].Root, f[^1].Rot)));
            w["offEndKept"] = new JArray(Xz(Off(mid1, f[0].Root, f[0].Rot)));
            // the end had the root been applied, whatever the import: the transform carried by the body's centre of mass across the ground
            // (Unity's humanoid root motion, "based upon the centre of mass"); for a clip imported applied it is the measured end (applyCheck)
            var bodyTravel = f[^1].Body - f[0].Body; bodyTravel.y = 0f;
            w["offEndApplied"] = new JArray(Xz(Off(mid1, f[0].Root + bodyTravel, f[0].Rot)));
            w["applyCheck"] = R1(Flat(Off(mid1, f[^1].Root, f[^1].Rot) - Off(mid1, f[0].Root + bodyTravel, f[0].Rot)) * 100f);
            if (loop)
            {
                var om = Vector3.zero; foreach (var x in f) om += Off((x.L + x.R) * 0.5f, x.Root, x.Rot);
                w["offMean"] = new JArray(Xz(om / f.Count));
            }
            return w;
        }

        /// <summary>The per-frame path of an applied window (ruled 2026-12-03, P4: the body follows the clip's data): from the window's first
        /// frame, the transform's travel in that frame (x right, z forward, metres, on the clip's own actor) and its turn (degrees, Unity's
        /// Euler y, the deltas summed as the window's yaw is; only where the clip turns), one sample per 1/60 s step of the clip's time; t0 the
        /// first sample's normalized time, dt the step's. Core's AppliedSteps is generated from it (tools/unity/motion/export_applied_steps.py).</summary>
        private static JObject PathOf(List<Fr> all, float from, float cut, float length, bool turn, List<string> wrong, string key)
        {
            var t0 = from * length; var t1 = cut * length;
            var f = all.Where(x => x.T >= t0 - 1e-4f && x.T <= t1 + 1e-4f).ToList();
            // (a clip held at its duration keeps its last time while the frames go on: its path ends at the first, as its Window does)
            var keep = 1;
            while (keep < f.Count && f[keep].T > f[keep - 1].T + 1e-5f) keep++;
            if (keep < f.Count) f.RemoveRange(keep, f.Count - keep);
            if (f.Count < 3) { wrong.Add($"{key}: {f.Count} frames"); return null; }
            if (f[^1].T < t1 - Dt - 1e-4f) wrong.Add($"{key}: the path ends at {f[^1].T:0.0000} s, before its cut {t1:0.0000} s");
            var inv = Quaternion.Inverse(f[0].Rot);
            var xs = new JArray(); var zs = new JArray(); var ys = new JArray(); var yaw = 0f;
            for (var i = 0; i < f.Count; i++)
            {
                if (i > 0)
                {
                    yaw += f[i].Yaw;
                    if (Mathf.Abs(f[i].T - f[i - 1].T - Dt) > 1e-4f) wrong.Add($"{key}: frame {i} at {f[i].T:0.0000} s, {f[i].T - f[i - 1].T:0.0000} s after the last (not 1/60)");
                }
                var d = inv * (f[i].Root - f[0].Root);
                xs.Add(System.Math.Round(d.x, 5)); zs.Add(System.Math.Round(d.z, 5));
                if (turn) ys.Add(System.Math.Round(yaw, 3));
            }
            var o = new JObject
            {
                ["from"] = System.Math.Round(from, 3), ["cut"] = System.Math.Round(cut, 3), ["t0"] = System.Math.Round(f[0].T / length, 6),
                ["dt"] = System.Math.Round(Dt / length, 8), ["n"] = f.Count, ["x"] = xs, ["z"] = zs,
            };
            if (turn) o["yaw"] = ys;
            return o;
        }

        /// <summary>The reference body's hip height (m): offsets compared across actors at it (each actor's offset over its humanScale).</summary>
        private const double RefHip = CombatMotion.StepHip;

        private static (double X, double Z) Norm(JToken v, double hs) => (v[0].Value<double>() / hs * RefHip, v[1].Value<double>() / hs * RefHip);

        /// <summary>The states each arms class and sex can be given by the fight's choosers (Idle, Cover, StandUp, Aim, Carry, Reload, Yield,
        /// Strike, Miss, Heavy, Throw, Rise).</summary>
        private static HashSet<string> Chosen(Arms a, bool female)
        {
            var h = new HashSet<string> { CombatMotion.Idle(a), CombatMotion.Cover(a), CombatMotion.StandUp(a), CombatMotion.Aim(a), CombatMotion.Carry(a), CombatMotion.Reload(a), CombatMotion.Yield(a, female),
                CombatMotion.Heavy(a, true, "torso"), CombatMotion.Heavy(a, false, "head"), CombatMotion.Heavy(a, false, "torso"), CombatMotion.Throw(a, female), CombatMotion.Rise(1, false), CombatMotion.Rise(-1, false), CombatMotion.Rise(0, false), CombatMotion.Rise(0, true) };
            for (var n = 0; n < 12; n++) h.Add(CombatMotion.Strike(a, female, n));
            for (var n = 0; n < 4; n++) foreach (var left in new[] { true, false }) { var m = CombatMotion.Miss(a, female, left, n); h.Add(m); h.Add(CombatMotion.Yield(a, female, m)); }
            h.Remove(null);
            return h;
        }

        /// <summary>The min-residual rule's columns (ruled 2026-12-02 after u33b): for each one-shot, over every state that plays it, each sex
        /// that plays it there and each arms class that state is played with (the choosers'; a state no chooser gives takes the arms of the
        /// states of its gate that one does; none: every arms class), the state it enters standing and crouched (CombatMotion.Next; ruled
        /// 2026-12-02: every state a clip actually enters, the cover hold when it is played crouched) and the offset that
        /// state expects (a loop's mean, a one-shot's start): residualApply = |the end applied - it|, residualBake = |the end baked - it|,
        /// each the worst over them, at the reference body (cm). choice: the smaller; a clip that turns: Apply; nothing entered: none.
        /// Each residual is read under its own mode (item (i), 2026-12-19): the end applied from the clip played applied, the end baked
        /// from the clip played baked, the import and its in-memory copy with Root Transform Position (XZ) Bake Into Pose the other way
        /// (under a 'take' root basis the transform's start against the pose moves with that setting, so an end read under the other
        /// mode is not that mode's end); applyEnd and bakeEnd record them. A clip with no copy (a turn) reads both from its import.</summary>
        private static void Residuals(SortedDictionary<string, JObject> rows, Dictionary<string, JArray> otherMode)
        {
            var arms = ((Arms[])System.Enum.GetValues(typeof(Arms))).ToList();
            var chosen = new Dictionary<(Arms, bool), HashSet<string>>();
            foreach (var a in arms) foreach (var fe in new[] { false, true }) chosen[(a, fe)] = Chosen(a, fe);
            List<Arms> ArmsOf(MotionState s, bool fe)
            {
                var l = arms.Where(a => chosen[(a, fe)].Contains(s.Name)).ToList();
                if (l.Count == 0) l = arms.Where(a => CombatMotion.States.Any(o => o.Gate == s.Gate && o != s && chosen[(a, fe)].Contains(o.Name))).ToList();
                return l.Count > 0 ? l : arms;
            }
            (double X, double Z)? Expected(MotionState e, bool fe)
            {
                var clip = e.ClipFor(fe);
                if (clip == null || !rows.TryGetValue(clip, out var er)) return null;
                var hs = er.Value<double>("humanScale");
                foreach (JObject w in er["windows"])
                {
                    if (!w["state"].Value<string>().Split('+').Contains(e.Name)) continue;
                    var v = e.Loop ? w["offMean"] : w["offStart"];
                    if (v != null) return Norm(v, hs);
                }
                return null;
            }
            foreach (var (name, row) in rows)
            {
                if (row.Value<bool>("loop")) continue;
                var hs = row.Value<double>("humanScale"); var set = row.Value<string>("set");
                double ra = -1, rb = -1; var enters = new SortedSet<string>(System.StringComparer.Ordinal);
                var mine = (JArray)row["windows"]; otherMode.TryGetValue(name, out var oth);
                var applied = row.Value<string>("xz") == nameof(RootXZ.Apply);
                for (var wi = 0; wi < mine.Count; wi++)
                {
                    var w = (JObject)mine[wi];
                    if (w["offEndApplied"] == null) continue;
                    var wo = oth == null ? w : (JObject)oth[wi];
                    if (wo.Value<string>("state") != w.Value<string>("state") || wo["offEndApplied"] == null) throw new System.InvalidOperationException($"{name}: the copy's windows are not the import's");
                    var wa = applied ? w : wo; var wb = applied ? wo : w;
                    if (oth != null) { w["applyEnd"] = wa["offEndApplied"]; w["bakeEnd"] = wb["offEndKept"]; }
                    var ap = Norm(wa["offEndApplied"], hs); var bk = Norm(wb["offEndKept"], hs);
                    foreach (var sn in w["state"].Value<string>().Split('+'))
                    {
                        var s = CombatMotion.State(sn);
                        if (s == null || s.Loop) continue;
                        foreach (var fe in new[] { false, true })
                        {
                            if (s.Only == "m" && fe || s.Only == "f" && !fe || set == "m" && fe || set == "f" && !fe || s.ClipFor(fe) != name) continue;
                            foreach (var a in ArmsOf(s, fe))
                            foreach (var crouched in new[] { false, true })
                            {
                                var e = CombatMotion.State(CombatMotion.Next(s, a, crouched));
                                if (e == null || Expected(e, fe) is not { } x) continue;
                                enters.Add($"{e.Name}:{e.ClipFor(fe)}");
                                ra = System.Math.Max(ra, System.Math.Sqrt((ap.X - x.X) * (ap.X - x.X) + (ap.Z - x.Z) * (ap.Z - x.Z)));
                                rb = System.Math.Max(rb, System.Math.Sqrt((bk.X - x.X) * (bk.X - x.X) + (bk.Z - x.Z) * (bk.Z - x.Z)));
                            }
                        }
                    }
                }
                row["enters"] = new JArray(enters);
                row["residualApply"] = ra < 0 ? null : System.Math.Round(ra, 1);
                row["residualBake"] = rb < 0 ? null : System.Math.Round(rb, 1);
                row["choice"] = row.Value<bool>("turn") ? "Apply" : ra < 0 ? null : ra < rb ? "Apply" : "Bake";
            }
        }

        private static string Sha256(string assetPath)
        {
            var full = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            using var sha = System.Security.Cryptography.SHA256.Create();
            return string.Concat(sha.ComputeHash(File.ReadAllBytes(full)).Select(b => b.ToString("x2")));
        }

        [UnityTest, Explicit("writes tools/unity/motion/root_motion_steps.json; run by name when a clip is added or changed"), Timeout(3600000)]
        public IEnumerator WriteTheRootMotionStepTable()
        {
            var tools = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "tools", "unity", "motion"));
            Assert.That(Directory.Exists(tools), Is.True, tools);
            var keep = Time.captureDeltaTime;
            Time.captureDeltaTime = Dt;
            yield return BootTests.Clear();
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) { cam.enabled = false; cam.tag = "Untagged"; }
            var holder = new GameObject("root motion table");
            var clips = CombatMotion.Clips.Concat(CombatMotion.Spare).GroupBy(c => c.Name).Select(g => g.First()).OrderBy(c => c.Name, System.StringComparer.Ordinal).ToList();
            var rows = new SortedDictionary<string, JObject>(System.StringComparer.Ordinal);
            var paths = new SortedDictionary<string, JObject>(System.StringComparer.Ordinal);
            var pathWrong = new List<string>();
            var missing = new List<string>();
            var otherMode = new Dictionary<string, JArray>(System.StringComparer.Ordinal);
            for (var b0 = 0; b0 < clips.Count; b0 += Batch)
            {
                var runs = new List<(MotionClip C, AnimationClip Clip, Mover M, PlayableGraph G, GameObject Go, bool Loop, float Scale, bool Other)>();
                foreach (var mc in clips.Skip(b0).Take(Batch))
                {
                    var path = $"{CombatMotion.Folder}/{mc.Name}.fbx";
                    var assets = AssetDatabase.LoadAllAssetsAtPath(path);
                    var clip = assets.OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
                    var own = assets.OfType<Avatar>().FirstOrDefault();
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (clip == null || own == null || !own.isHuman || model == null) { missing.Add(mc.Name); continue; }
                    var side = JObject.Parse(File.ReadAllText($"{CombatMotion.Folder}/{mc.Name}.json"));
                    var loop = side.Value<bool?>("loop") ?? false;
                    // (item (i), 2026-12-19) a one-shot that does not turn plays twice: as imported, and as an in-memory copy with its Root
                    // Transform Position (XZ) Bake Into Pose the other way, so that each residual is read under its own mode (Residuals)
                    var plays = new List<(AnimationClip Clip, bool Other)> { (clip, false) };
                    if (!loop && !mc.Turn)
                    {
                        var oc = Object.Instantiate(clip); var os = AnimationUtility.GetAnimationClipSettings(oc);
                        os.loopBlendPositionXZ = !os.loopBlendPositionXZ; AnimationUtility.SetAnimationClipSettings(oc, os);
                        plays.Add((oc, true));
                    }
                    foreach (var (pc, other) in plays)
                    {
                        var go = (GameObject)Object.Instantiate(model, new Vector3(runs.Count * 4f, 0f, 0f), Quaternion.identity, holder.transform);
                        var a = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
                        a.avatar = own; a.runtimeAnimatorController = null; a.applyRootMotion = true; a.cullingMode = AnimatorCullingMode.AlwaysAnimate; a.enabled = true; a.Rebind();
                        var mv = go.AddComponent<Mover>();
                        mv.A = a; mv.Turn = mc.Turn;
                        mv.FL = a.GetBoneTransform(HumanBodyBones.LeftFoot); mv.FR = a.GetBoneTransform(HumanBodyBones.RightFoot);
                        mv.TL = a.GetBoneTransform(HumanBodyBones.LeftToes); mv.TR = a.GetBoneTransform(HumanBodyBones.RightToes);
                        if (mv.TL == null || mv.TR == null)
                        {
                            missing.Add(mc.Name + " (no toes)"); Object.DestroyImmediate(go);
                            foreach (var (xc, xo) in plays) if (xo) Object.DestroyImmediate(xc);
                            break;
                        }
                        var g = PlayableGraph.Create("rmt_" + mc.Name + (other ? "_other" : "")); g.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
                        var o = AnimationPlayableOutput.Create(g, "o", a);
                        var cp = AnimationClipPlayable.Create(g, pc); cp.SetApplyFootIK(false); cp.SetSpeed(1f); cp.SetTime(0f); cp.SetDuration(pc.length);
                        o.SetSourcePlayable(cp);
                        mv.Cp = cp;
                        g.Play();
                        runs.Add((mc, pc, mv, g, go, loop, a.humanScale, other));
                    }
                }
                yield return null;
                foreach (var r in runs) r.M.On = true;
                var n = runs.Count == 0 ? 0 : Mathf.CeilToInt(runs.Max(r => r.Clip.length) / Dt) + 1;
                for (var i = 0; i < n; i++) yield return null;
                foreach (var r in runs)
                {
                    r.M.On = false;
                    var name = r.C.Name; var len = r.Clip.length;
                    var windows = new JArray();
                    var states = CombatMotion.States.Where(s => s.Clip == name || s.ClipF == name).ToList();
                    foreach (var grp in states.GroupBy(s => s.Loop ? (0f, 1f) : (s.From, s.CutFor(s.Clip != name))))
                        windows.Add(Window(r.M.Frames, string.Join("+", grp.Select(s => s.Name)), grp.Key.Item1, grp.Key.Item2, len, r.Loop));
                    if (states.Count == 0) windows.Add(Window(r.M.Frames, "(no state: whole)", 0f, 1f, len, r.Loop));
                    // (item (i)) the copy played the other way: its windows feed Residuals only
                    if (r.Other) { otherMode[name] = windows; r.G.Destroy(); Object.DestroyImmediate(r.Go); Object.DestroyImmediate(r.Clip); continue; }
                    // (ruled 2026-12-03, P4) each state that applies this clip's root: its window's per-frame path
                    if (r.C.XZ == RootXZ.Apply)
                        foreach (var grp in states.GroupBy(s => s.Loop ? (0f, 1f) : (s.From, s.CutFor(s.Clip != name))))
                        {
                            var key = name + "|" + string.Join("+", grp.Select(s => s.Name));
                            var po = PathOf(r.M.Frames, grp.Key.Item1, grp.Key.Item2, len, r.C.Turn, pathWrong, key);
                            if (po == null) continue;
                            var pr = new JObject { ["fbx_sha256"] = Sha256($"{CombatMotion.Folder}/{name}.fbx"), ["humanScale"] = System.Math.Round(r.Scale, 4), ["turn"] = r.C.Turn, ["length"] = System.Math.Round(len, 4) };
                            foreach (var kv in po) pr[kv.Key] = kv.Value;
                            paths[key] = pr;
                        }
                    var ws = windows.Cast<JObject>().ToList();
                    rows[name] = new JObject
                    {
                        ["fbx_sha256"] = Sha256($"{CombatMotion.Folder}/{name}.fbx"),
                        ["loop"] = r.Loop, ["xz"] = r.C.XZ.ToString(), ["turn"] = r.C.Turn, ["set"] = r.C.Set,
                        ["length"] = System.Math.Round(len, 3), ["humanScale"] = System.Math.Round(r.Scale, 4),
                        ["steps"] = ws.Max(w => w.Value<int?>("steps") ?? 0),
                        ["open"] = ws.Max(w => w.Value<int?>("open") ?? 0),
                        ["ballOpen"] = ws.Max(w => w.Value<int?>("ballOpen") ?? 0),
                        ["windows"] = windows,
                    };
                    r.G.Destroy(); Object.DestroyImmediate(r.Go);
                }
            }
            Object.Destroy(holder);
            Time.captureDeltaTime = keep;
            Residuals(rows, otherMode);
            var sb = new StringBuilder();
            sb.Append("{\n");
            sb.Append(" \"what\": \"The combat clips' step events, for the root-motion rule (docs/COMBAT.md, Root motion: the min-residual rule): each one-shot is baked or applied by whichever leaves the transform nearer where the state it enters expects it (choice, from residualApply and residualBake); loops bake; a clip that turns applies. Read by CombatMotionTests.RootMotionAgreesWithEachClipsTravel; a row whose fbx_sha256 is not its clip's .fbx is stale.\",\n");
            sb.Append(" \"generator\": \"SecondFace.Tests.RootMotionTableTests.WriteTheRootMotionStepTable (PlayMode, Explicit: run by name, commit the result)\",\n");
            sb.Append(" \"generated\": \"" + System.DateTime.UtcNow.ToString("yyyy-MM-dd", Iv) + "\",\n");
            sb.Append(" \"method\": \"each clip on its own actor (the .fbx's model and avatar), 1/60 s steps, speed 1, no foot IK, root XZ (and yaw where it turns) applied as Fighter.OnAnimatorMove does; per window (state From..Cut; a loop or a clip no state plays: whole). Contact (the gate's, MotionProbe F4): a foot is down while its ankle is within 2 cm of the lowest it has been in the window; a step event: a foot lifts and lands 1 cm or more, flat, from where it lifted; open: lifted, not landed by the window's end. ball*: the same on the toe joints (the balls of the feet). Lengths in cm on the clip's own actor (humanScale given); off*: the feet's midpoint minus the transform, flat, in the transform's frame (x right, z forward): at the window's start, its end, its end had the transform stayed (baked), a loop's mean. steps/open/ballOpen per clip: the most over its windows. offEndApplied: the end had the root been applied, the transform carried by the body's centre of mass (import-independent; applyCheck: its distance from the measured end, 0 for a clip imported applied); offEndKept: the end baked. residualApply/residualBake (cm at the reference body, 0.935 m hips: each offset over its actor's humanScale): the end against the offset the entered state expects (a loop's offMean, a one-shot's offStart), the worst over every state, sex and arms class that plays the clip (the choosers'; a state no chooser gives: its gate's; else all), standing and crouched (CombatMotion.Next); enters: those states. choice: the smaller (turn: Apply; nothing entered: null). xz: the import when measured (rootNet and offEnd depend on it). Each residual under its own mode (2026-12-19): residualApply from the clip played applied, residualBake from it played baked, the import and an in-memory copy with Root Transform Position (XZ) Bake Into Pose the other way (a turn: both from its import); applyEnd/bakeEnd: the ends they are read from.\",\n");
            sb.Append(" \"clips\": {\n");
            var k = 0;
            foreach (var (name, row) in rows) sb.Append("  ").Append(JsonConvert.ToString(name)).Append(": ").Append(row.ToString(Formatting.None)).Append(++k < rows.Count ? ",\n" : "\n");
            sb.Append(" }\n}\n");
            var outPath = Path.Combine(tools, "root_motion_steps.json");
            File.WriteAllText(outPath + ".tmp", sb.ToString());
            if (File.Exists(outPath)) File.Delete(outPath);
            File.Move(outPath + ".tmp", outPath);
            var pb = new StringBuilder();
            pb.Append("{\n");
            pb.Append(" \"what\": \"The applied clips' per-frame root paths (ruled 2026-12-03, P4: for a state whose clip's root is applied, the body follows the clip's data, never the animator's deltas): per clip|state window, the transform's travel from the window's first frame in that frame (x right, z forward, metres, on the clip's own actor of humanScale) and its turn (degrees, where the clip turns), one sample per 1/60 s of the clip's time from normalized t0 in steps of dt. Core's AppliedSteps is generated from it (tools/unity/motion/export_applied_steps.py); AppliedStepsTests checks the two agree and each row's fbx_sha256 against its clip's .fbx.\",\n");
            pb.Append(" \"generator\": \"SecondFace.Tests.RootMotionTableTests.WriteTheRootMotionStepTable (PlayMode, Explicit: run by name, commit the result)\",\n");
            pb.Append(" \"generated\": \"" + System.DateTime.UtcNow.ToString("yyyy-MM-dd", Iv) + "\",\n");
            pb.Append(" \"method\": \"as root_motion_steps.json: each clip on its own actor, 1/60 s steps, speed 1, no foot IK, root XZ (and yaw where it turns) applied as Fighter.OnAnimatorMove did; the window's frames (T from From x length to Cut x length) as its Window reads them.\",\n");
            pb.Append(" \"paths\": {\n");
            var pk = 0;
            foreach (var (key, row) in paths) pb.Append("  ").Append(JsonConvert.ToString(key)).Append(": ").Append(row.ToString(Formatting.None)).Append(++pk < paths.Count ? ",\n" : "\n");
            pb.Append(" }\n}\n");
            var pathsOut = Path.Combine(tools, "root_motion_paths.json");
            File.WriteAllText(pathsOut + ".tmp", pb.ToString());
            if (File.Exists(pathsOut)) File.Delete(pathsOut);
            File.Move(pathsOut + ".tmp", pathsOut);
            Debug.Log($"RootMotionTable: {paths.Count} applied windows' paths ({paths.Values.Sum(v => v.Value<int>("n"))} frames) written to {pathsOut}");
            var txt = new StringBuilder();
            foreach (var (name, row) in rows)
                txt.AppendLine(string.Format(Iv, "{0,-34} {1,-5} loop {2,-5} steps {3} open {4} ballOpen {5} | rA {7} rB {8} choice {9} enters {10} | {6}", name, row["xz"], row["loop"], row["steps"], row["open"], row["ballOpen"],
                    string.Join(" ; ", row["windows"].Select(w => $"{w["state"]} {w["from"]}-{w["cut"]}: steps {w["steps"]} max {w["stepMax"]} [{w["stepList"]}] ballOpen {w["ballOpen"]} off0 {w["offStart"]?.ToString(Formatting.None)} offE {w["offEnd"]?.ToString(Formatting.None)} kept {w["offEndKept"]?.ToString(Formatting.None)} applied {w["offEndApplied"]?.ToString(Formatting.None)} check {w["applyCheck"]} mean {w["offMean"]?.ToString(Formatting.None)}")),
                    row["residualApply"], row["residualBake"], row["choice"], row["enters"]?.ToString(Formatting.None)));
            var res = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results"));
            Directory.CreateDirectory(res);
            File.WriteAllText(Path.Combine(res, "root_motion_steps.txt"), txt.ToString());
            // (a run on a runner hands back its results and nothing else: the two tables with them)
            foreach (var its in new[] { outPath, pathsOut }) File.Copy(its, Path.Combine(res, Path.GetFileName(its)), true);
            Debug.Log($"RootMotionTable: {rows.Count} clips written to {outPath}; not probed: {string.Join(", ", missing)}");
            Assert.That(missing, Is.Empty, "every clip probed on its own humanoid actor with toes");
            Assert.That(pathWrong, Is.Empty, "every applied window's path in 1/60 s steps: " + string.Join("; ", pathWrong.Take(10)));
        }
    }
}
#endif
