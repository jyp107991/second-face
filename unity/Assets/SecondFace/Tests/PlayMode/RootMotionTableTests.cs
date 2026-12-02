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
    /// commit the table it writes.
    /// </summary>
    public class RootMotionTableTests
    {
        private static readonly CultureInfo Iv = CultureInfo.InvariantCulture;
        private const float Dt = 1f / 60f;
        /// <summary>The gate's foot contact (MotionProbe F4) and the step event's landing (ruled 2026-12-02).</summary>
        private const float DownM = 0.02f, StepM = 0.01f;
        /// <summary>Clips played side by side at once (each on its own actor and graph, 4 m apart).</summary>
        private const int Batch = 8;

        private sealed class Fr { public float T; public Vector3 L, R, BL, BR, Root, D; public float Yaw; public Quaternion Rot; }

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
                Frames.Add(new Fr { T = (float)Cp.GetTime(), L = FL.position, R = FR.position, BL = TL.position, BR = TR.position, Root = transform.position, D = _d, Yaw = _yaw, Rot = transform.rotation });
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
            if (loop)
            {
                var om = Vector3.zero; foreach (var x in f) om += Off((x.L + x.R) * 0.5f, x.Root, x.Rot);
                w["offMean"] = new JArray(Xz(om / f.Count));
            }
            return w;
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
            var missing = new List<string>();
            for (var b0 = 0; b0 < clips.Count; b0 += Batch)
            {
                var runs = new List<(MotionClip C, AnimationClip Clip, Mover M, PlayableGraph G, GameObject Go, bool Loop, float Scale)>();
                foreach (var mc in clips.Skip(b0).Take(Batch))
                {
                    var path = $"{CombatMotion.Folder}/{mc.Name}.fbx";
                    var assets = AssetDatabase.LoadAllAssetsAtPath(path);
                    var clip = assets.OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
                    var own = assets.OfType<Avatar>().FirstOrDefault();
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (clip == null || own == null || !own.isHuman || model == null) { missing.Add(mc.Name); continue; }
                    var side = JObject.Parse(File.ReadAllText($"{CombatMotion.Folder}/{mc.Name}.json"));
                    var go = (GameObject)Object.Instantiate(model, new Vector3(runs.Count * 4f, 0f, 0f), Quaternion.identity, holder.transform);
                    var a = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
                    a.avatar = own; a.runtimeAnimatorController = null; a.applyRootMotion = true; a.cullingMode = AnimatorCullingMode.AlwaysAnimate; a.enabled = true; a.Rebind();
                    var mv = go.AddComponent<Mover>();
                    mv.A = a; mv.Turn = mc.Turn;
                    mv.FL = a.GetBoneTransform(HumanBodyBones.LeftFoot); mv.FR = a.GetBoneTransform(HumanBodyBones.RightFoot);
                    mv.TL = a.GetBoneTransform(HumanBodyBones.LeftToes); mv.TR = a.GetBoneTransform(HumanBodyBones.RightToes);
                    if (mv.TL == null || mv.TR == null) { missing.Add(mc.Name + " (no toes)"); Object.DestroyImmediate(go); continue; }
                    var g = PlayableGraph.Create("rmt_" + mc.Name); g.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
                    var o = AnimationPlayableOutput.Create(g, "o", a);
                    var cp = AnimationClipPlayable.Create(g, clip); cp.SetApplyFootIK(false); cp.SetSpeed(1f); cp.SetTime(0f); cp.SetDuration(clip.length);
                    o.SetSourcePlayable(cp);
                    mv.Cp = cp;
                    g.Play();
                    runs.Add((mc, clip, mv, g, go, side.Value<bool?>("loop") ?? false, a.humanScale));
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
                    foreach (var grp in states.GroupBy(s => s.Loop ? (0f, 1f) : (s.From, s.Cut)))
                        windows.Add(Window(r.M.Frames, string.Join("+", grp.Select(s => s.Name)), grp.Key.Item1, grp.Key.Item2, len, r.Loop));
                    if (states.Count == 0) windows.Add(Window(r.M.Frames, "(no state: whole)", 0f, 1f, len, r.Loop));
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
            var sb = new StringBuilder();
            sb.Append("{\n");
            sb.Append(" \"what\": \"The combat clips' step events, for the step rule (docs/COMBAT.md, Root motion: the step rule): a one-shot whose played windows have no step event bakes its travel (RootXZ.Bake); one with step events applies it (RootXZ.Apply). Read by CombatMotionTests.RootMotionAgreesWithEachClipsTravel; a row whose fbx_sha256 is not its clip's .fbx is stale.\",\n");
            sb.Append(" \"generator\": \"SecondFace.Tests.RootMotionTableTests.WriteTheRootMotionStepTable (PlayMode, Explicit: run by name, commit the result)\",\n");
            sb.Append(" \"generated\": \"" + System.DateTime.UtcNow.ToString("yyyy-MM-dd", Iv) + "\",\n");
            sb.Append(" \"method\": \"each clip on its own actor (the .fbx's model and avatar), 1/60 s steps, speed 1, no foot IK, root XZ (and yaw where it turns) applied as Fighter.OnAnimatorMove does; per window (state From..Cut; a loop or a clip no state plays: whole). Contact (the gate's, MotionProbe F4): a foot is down while its ankle is within 2 cm of the lowest it has been in the window; a step event: a foot lifts and lands 1 cm or more, flat, from where it lifted; open: lifted, not landed by the window's end. ball*: the same on the toe joints (the balls of the feet). Lengths in cm on the clip's own actor (humanScale given); off*: the feet's midpoint minus the transform, flat, in the transform's frame (x right, z forward): at the window's start, its end, its end had the transform stayed (baked), a loop's mean. steps/open/ballOpen per clip: the most over its windows. xz: the import when measured (rootNet and offEnd depend on it; the steps do not).\",\n");
            sb.Append(" \"clips\": {\n");
            var k = 0;
            foreach (var (name, row) in rows) sb.Append("  ").Append(JsonConvert.ToString(name)).Append(": ").Append(row.ToString(Formatting.None)).Append(++k < rows.Count ? ",\n" : "\n");
            sb.Append(" }\n}\n");
            var outPath = Path.Combine(tools, "root_motion_steps.json");
            File.WriteAllText(outPath + ".tmp", sb.ToString());
            if (File.Exists(outPath)) File.Delete(outPath);
            File.Move(outPath + ".tmp", outPath);
            var txt = new StringBuilder();
            foreach (var (name, row) in rows)
                txt.AppendLine(string.Format(Iv, "{0,-34} {1,-5} loop {2,-5} steps {3} open {4} ballOpen {5} | {6}", name, row["xz"], row["loop"], row["steps"], row["open"], row["ballOpen"],
                    string.Join(" ; ", row["windows"].Select(w => $"{w["state"]} {w["from"]}-{w["cut"]}: steps {w["steps"]} max {w["stepMax"]} [{w["stepList"]}] ballOpen {w["ballOpen"]} off0 {w["offStart"]?.ToString(Formatting.None)} offE {w["offEnd"]?.ToString(Formatting.None)} kept {w["offEndKept"]?.ToString(Formatting.None)} mean {w["offMean"]?.ToString(Formatting.None)}"))));
            var res = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results"));
            Directory.CreateDirectory(res);
            File.WriteAllText(Path.Combine(res, "root_motion_steps.txt"), txt.ToString());
            Debug.Log($"RootMotionTable: {rows.Count} clips written to {outPath}; not probed: {string.Join(", ", missing)}");
            Assert.That(missing, Is.Empty, "every clip probed on its own humanoid actor with toes");
        }
    }
}
#endif
