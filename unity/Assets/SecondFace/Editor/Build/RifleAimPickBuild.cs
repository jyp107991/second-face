// TEMP pick 9 (m2rifle, 2026-12-22; wip/pick-rifle9 only, never to land).
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;
using SecondFace.Core.Combat;
using SecondFace.Game.Fighting;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SecondFace.EditorTools
{
    /// <summary>
    /// TEMP pick 9, the editor's part, before play mode: what the landing of the new rifle_aim_cmu does. The set as main has it is copied
    /// first (arm A's facts); the clip is configured, its stance block made from Unity's own playback (stance_sidecar.py's definition, the same
    /// block made for today's clip as the check); the controller and the set are built again. Today's clip stands beside it as
    /// rifle_aim_today, for arm A alone. What it did is in test-results/riflepick9/build.txt, "OK" its first line only if every step went
    /// through: the tests stop without it.
    /// </summary>
    public static class RifleAimPickBuild
    {
        public const string New = "rifle_aim_cmu", Today = "rifle_aim_today", Folder = "Assets/SecondFace/Combat/Pick9", SetToday = Folder + "/CombatSet_today.asset";
        private const string MainSet = "e36836f3fe556b6331b46d900ca115d18c86c0efc46c8d8be7915d755ee8a278", Dir = "test-results/riflepick9";
        private const double Full = 35.3017906572796, Zero = 30.568655819183846;   // (stance_sidecar.py's FULL and ZERO)

        [MenuItem("Second Face/TEMP rifle aim pick")]
        public static void Run()
        {
            var log = new StringBuilder(); var ok = false;
            try { Steps(log); ok = true; }
            catch (Exception e) { log.AppendLine(e.ToString()); }
            Directory.CreateDirectory(Dir);
            File.WriteAllText(Dir + "/build.txt", (ok ? "OK\n" : "FAILED\n") + log);
            Debug.Log("TEMP pick9, the editor's part: " + (ok ? "OK\n" : "FAILED\n") + log);
        }

        private static string Fbx(string n) => $"{CombatMotion.Folder}/{n}.fbx";
        private static string Sha(string p) { using var s = System.Security.Cryptography.SHA256.Create(); return string.Concat(s.ComputeHash(File.ReadAllBytes(p)).Select(b => b.ToString("x2"))); }
        private static void Need(bool ok, string what) { if (!ok) throw new InvalidDataException(what); }
        private static string N(double v, string f = "0.######") => v.ToString(f, CultureInfo.InvariantCulture);

        private static void Steps(StringBuilder log)
        {
            log.AppendLine($"processor: {SystemInfo.processorType}, {SystemInfo.processorCount}");
            // 1. the set as main has it, before anything is baked
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/SecondFace/Combat", "Pick9");
            if (AssetDatabase.LoadAssetAtPath<CombatSet>(SetToday) == null)
            {
                Need(Sha(CombatAnimatorBuild.SetPath) == MainSet, "the set is not main's: " + Sha(CombatAnimatorBuild.SetPath));
                Need(AssetDatabase.CopyAsset(CombatAnimatorBuild.SetPath, SetToday), "the set was not copied");
            }
            // 2. today's clip under its other name, imported as main has it
            Need(!MotionImportPostprocessor.Configure(Fbx(Today)), "today's clip was configured again: its meta is not main's");
            var was = StanceWidthBuild.BlockOf(Fbx(Today)); Need(was != null, "today's clip has no stance block");
            var off = Off(Block(Today, ""), was);
            log.AppendLine($"stance control, today's block made again: off by at most {N(off, "0.0e0")}"); Need(off <= 1e-5, "today's stance block is not given back");
            // 3. the new clip: configured, its stance block made, both imported again and read back
            log.AppendLine($"configured now: {MotionImportPostprocessor.Configure(Fbx(New))}");
            var json = Path.ChangeExtension(Fbx(New), ".json");
            if (StanceWidthBuild.BlockOf(Fbx(New)) == null)
            {
                Append(json, Block(New, $"own-actor playback (StanceWidthBuild.Sample, Unity {Application.unityVersion}): {Fbx(New)}, .fbx {Sha(Fbx(New)).Substring(0, 16)}, .meta {Sha(Fbx(New) + ".meta").Substring(0, 16)}, {{0}} keys; weight: own hipsN, B79 (1) band"));
                AssetDatabase.ImportAsset(json, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                AssetDatabase.ImportAsset(Fbx(New), ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            }
            foreach (var n in new[] { Today, New })
            {
                Need(StanceWidthBuild.CurvesMatch(Fbx(n), out var why), $"{n}: its stance curves are not its block's: {why}");
                var c = CombatAnimatorBuild.Clip(n); Need(c != null && c.humanMotion && c.isLooping, n + ": no looping humanoid clip");
                log.AppendLine($"{n}: {N(c.length)} s, fbx {Sha(Fbx(n))}, meta {Sha(Fbx(n) + ".meta")}, json {Sha(Path.ChangeExtension(Fbx(n), ".json"))}");
            }
            // 4. the controller and the set, as a landing builds them
            CombatAnimatorBuild.Rebuild();
            var set = AssetDatabase.LoadAssetAtPath<CombatSet>(CombatAnimatorBuild.SetPath); var today = AssetDatabase.LoadAssetAtPath<CombatSet>(SetToday);
            var ctl = set != null ? set.Controller as AnimatorController : null; Need(ctl != null && today != null, "no set or controller after the build");
            foreach (var l in ctl.layers.Where(l => l.name == CombatMotion.FullLayer || l.name == CombatMotion.ArmsLayer)) log.AppendLine($"layer {l.name}: {l.stateMachine.states.Length} states");
            var aim = CombatMotion.State("rifle_aim");
            foreach (var female in new[] { false, true })
            {
                var st = ctl.layers.First(l => l.name == CombatMotion.FullLayer).stateMachine.states.Select(s => s.state).First(s => s.name == aim.AnimName(female));
                Need(st.motion == CombatAnimatorBuild.Clip(New), "the controller's aim does not play the new clip");
            }
            CombatSet.ClipFacts F(CombatSet s) => s.Clips.First(c => c.Name == New);
            log.AppendLine($"facts: today {N(F(today).Length)} s, {F(today).Turns.Length} skeletons; new {N(F(set).Length)} s, {F(set).Turns.Length} skeletons");
            Need(Math.Abs(F(today).Length - 1.7f) < 1e-3 && Math.Abs(F(set).Length - 31f / 30f) < 1e-3 && F(set).Turns.Length == F(today).Turns.Length && F(set).Turns.Length > 0, "the aim's facts are not today's and the new clip's");
            // 5. what the build changed beside the aim itself (its standing foot is pooled with its take's other clips)
            Need(set.Clips.Select(c => c.Name).SequenceEqual(today.Clips.Select(c => c.Name)), "the two sets' clips are not the same");
            var changed = 0; var real = 0;
            // (two quaternions apart, in degrees, true near nothing; Quaternion.Angle reads 0 under a sixth of a degree)
            static float Turned(Quaternion p, Quaternion q) { var d = Quaternion.Inverse(p) * q; return 2f * Mathf.Atan2(new Vector3(d.x, d.y, d.z).magnitude, Mathf.Abs(d.w)) * Mathf.Rad2Deg; }
            static float Most(float[] x, float[] y) => x.Length != y.Length ? float.PositiveInfinity : x.Length == 0 ? 0f : x.Zip(y, (p, q) => Mathf.Abs(p - q)).Max();
            for (var i = 0; i < set.Clips.Length; i++)
            {
                var a = today.Clips[i]; var b = set.Clips[i];
                if (JsonUtility.ToJson(a) == JsonUtility.ToJson(b)) continue;
                changed++; if (b.Name == New) { log.AppendLine($"facts changed: {b.Name} (the aim itself)"); continue; }
                float pitch = 0f, foot = 0f, hip = 0f, yaw = 0f, turn = 0f, shift = 0f; var what = new System.Collections.Generic.List<string>();
                var marks = new[] { Most(a.Times, b.Times), Most(a.DownL, b.DownL), Most(a.DownR, b.DownR), Most(a.RollL, b.RollL), Most(a.RollR, b.RollR), Mathf.Abs(a.Length - b.Length) }.Max();
                if (a.YawL != b.YawL || a.YawR != b.YawR) what.Add("the feet's yaw"); if (marks > 0f) what.Add("the marks");
                if (a.Turns.Length != b.Turns.Length || !a.Turns.Select(t => t.Skeleton).SequenceEqual(b.Turns.Select(t => t.Skeleton))) what.Add("THE SKELETONS");
                else if (!a.Turns.Select(t => t.Data).SequenceEqual(b.Turns.Select(t => t.Data))) what.Add("the hips' and thighs' turns");
                for (var j = 0; j <= 200; j++) foreach (var left in new[] { true, false }) if (a.Yaw(left, j / 200f, false, out var ya) && b.Yaw(left, j / 200f, false, out var yb)) yaw = Mathf.Max(yaw, Mathf.Abs(ya - yb));
                var other = a.Length != b.Length || a.YawL != b.YawL || a.YawR != b.YawR || a.Turns.Length != b.Turns.Length || !a.DownL.SequenceEqual(b.DownL) || !a.DownR.SequenceEqual(b.DownR);
                for (var k = 0; k < Math.Min(a.Turns.Length, b.Turns.Length); k++)
                {
                    other |= a.Turns[k].Skeleton != b.Turns[k].Skeleton || a.Turns[k].Data != b.Turns[k].Data;
                    for (var j = 0; j <= 200; j++)
                    {
                        a.Turns[k].At(j / 200f, out var h0, out var l0, out var r0, out var s0); b.Turns[k].At(j / 200f, out var h1, out var l1, out var r1, out var s1);
                        turn = Mathf.Max(turn, Turned(h0, h1), Mathf.Max(Turned(l0, l1), Turned(r0, r1))); shift = Mathf.Max(shift, (s0 - s1).magnitude);
                        foreach (var left in new[] { true, false })
                        {
                            if (a.Turns[k].Pitch(left, j / 200f, out var pa) && b.Turns[k].Pitch(left, j / 200f, out var pb)) pitch = Mathf.Max(pitch, Mathf.Abs(pa - pb));
                            if (a.Turns[k].Foot(left, j / 200f, out var fa) && b.Turns[k].Foot(left, j / 200f, out var fb)) foot = Mathf.Max(foot, (fa - fb).magnitude);
                            if (a.Turns[k].Hip(left, j / 200f, out var ha) && b.Turns[k].Hip(left, j / 200f, out var hb)) hip = Mathf.Max(hip, (ha - hb).magnitude);
                        }
                    }
                }
                // (beyond what a bake on another machine moves, as the feet lane reads it: 0.01 degrees, 0.1 mm, 1e-5 of the clip)
                var past = Mathf.Max(pitch, yaw, turn) > 0.01f || Mathf.Max(foot, hip, shift) > 1e-4f || marks > 1e-5f || what.Contains("THE SKELETONS"); if (past) real++;
                log.AppendLine($"facts {(past ? "CHANGED" : "changed in the last digits")}: {b.Name}: sole pitch {N(pitch, "0.0e0")} deg, ankles {N(foot * 100f, "0.0e0")} cm, hip joints {N(hip * 100f, "0.0e0")} cm, feet's yaw {N(yaw, "0.0e0")} deg, hips' and thighs' turns {N(turn, "0.0e0")} deg, shift {N(shift * 100f, "0.0e0")} cm, marks {N(marks, "0.0e0")}; strings: {(what.Count > 0 ? string.Join(", ", what) : other ? "other" : "pitch, ankles or hip joints")}");
            }
            log.AppendLine($"facts changed in {changed} of {set.Clips.Length} clips, {real} of them past the last digits (the aim itself not counted); turn stamp {today.TurnStamp} -> {set.TurnStamp}; seat stamp {(today.SeatStamp == set.SeatStamp ? "the same" : "changed")}");
            // (the control: the same facts baked a second time in this launch, nothing changed between; were they to differ too, the bake itself would not repeat, on whatever machine)
            var again = CombatAnimatorBuild.Facts(); var stamp = CombatAnimatorBuild.Turns(again);
            log.AppendLine($"facts baked twice in this launch: {set.Clips.Zip(again, (p, q) => JsonUtility.ToJson(p) == JsonUtility.ToJson(q) ? 0 : 1).Sum()} of {set.Clips.Length} clips differ; stamp {stamp}");
            // 6. what a landing takes from this run
            var land = Dir + "/land"; Directory.CreateDirectory(land);
            File.Copy(CombatAnimatorBuild.SetPath, land + "/CombatSet.asset.txt", true);
            File.Copy(Fbx(New) + ".meta", land + "/" + New + ".fbx.meta.txt", true); File.Copy(json, land + "/" + New + ".json", true);
        }

        /// <summary>stance_sidecar.py's block for a clip, on StanceWidthBuild.Sample's own reading of it (0 hips, 1 left hip joint, 2 right hip joint, 3 left ankle, 4 right ankle).</summary>
        private static JObject Block(string name, string source)
        {
            var s = StanceWidthBuild.Sample(Fbx(name), CombatAnimatorBuild.Clip(name), out var hs, out var n);
            Need(s != null && n >= 2, name + ": not played on its own actor");
            JArray tn = new(), wl = new(), wr = new(), w = new();
            for (var k = 0; k < n; k++)
            {
                double ex = (double)s[k, 1].x - s[k, 2].x, ez = (double)s[k, 1].z - s[k, 2].z; var l = Math.Sqrt(ex * ex + ez * ez); Need(l > 1e-6, $"{name}: key {k}: no level hip line"); ex /= l; ez /= l;
                double mx = 0.5 * ((double)s[k, 1].x + s[k, 2].x), mz = 0.5 * ((double)s[k, 1].z + s[k, 2].z);
                tn.Add(Math.Round(k / (double)(n - 1), 7));
                wl.Add(Math.Round(((s[k, 3].x - mx) * ex + (s[k, 3].z - mz) * ez) / hs, 7)); wr.Add(Math.Round(((s[k, 4].x - mx) * ex + (s[k, 4].z - mz) * ez) / hs, 7));
                w.Add(Math.Round(Math.Min(1.0, Math.Max(0.0, (100.0 * s[k, 0].y / hs - Zero) / (Full - Zero))), 6));
            }
            return new JObject { ["schema"] = "b107.stance.v1", ["source"] = source.Replace("{0}", n.ToString(CultureInfo.InvariantCulture)), ["humanScale_own"] = (double)hs, ["tn"] = tn, ["wL"] = wl, ["wR"] = wr, ["w"] = w };
        }

        private static double Off(JObject a, JObject b)
        {
            var worst = 0.0;
            foreach (var k in new[] { "tn", "wL", "wR", "w" })
            {
                var x = (JArray)a[k]; var y = (JArray)b[k]; if (x.Count != y.Count) return double.PositiveInfinity;
                for (var i = 0; i < x.Count; i++) worst = Math.Max(worst, Math.Abs((double)x[i] - (double)y[i]));
            }
            return worst;
        }

        /// <summary>The block as the sidecar's last key, as stance_sidecar.py puts it.</summary>
        private static void Append(string json, JObject block)
        {
            var text = File.ReadAllText(json).TrimEnd(); Need(text.EndsWith("}"), json + ": not one object");
            var made = text.Substring(0, text.Length - 1).TrimEnd() + ",\n \"stance_width\": " + block.ToString(Newtonsoft.Json.Formatting.None) + "\n}\n";
            Need(JObject.Parse(made).Properties().Last().Name == "stance_width", json);
            File.WriteAllText(json, made, new UTF8Encoding(false));
        }
    }
}
