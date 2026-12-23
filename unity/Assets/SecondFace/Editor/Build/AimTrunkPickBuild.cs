// TEMP pick 11 (m2rifle, 2026-12-22; wip/pick-rifle11 only, never to land).
using System;
using System.Collections.Generic;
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
    /// TEMP pick 11, the editor's part, before play mode: what the landing of the men's long-gun throw and of the long gun's two hits does. The set
    /// as main has it is copied first (its facts stay every arm's); the new throw is configured and its stance block made from Unity's own
    /// playback (stance_sidecar.py's definition; the same block made for today's throw as the check); the controller and the set are built again
    /// with the three new states. What it did is in test-results/riflepick11/build.txt, "OK" its first line only if every step went through: the
    /// tests stop without it.
    /// </summary>
    public static class AimTrunkPickBuild
    {
        public const string Throw = "throw_long_m_cmu", Common = "throw_full_m_cmu", Folder = "Assets/SecondFace/Combat/Pick11", SetToday = Folder + "/CombatSet_today.asset";
        private const string MainSet = "e36836f3fe556b6331b46d900ca115d18c86c0efc46c8d8be7915d755ee8a278", Dir = "test-results/riflepick11";
        private const double Full = 35.3017906572796, Zero = 30.568655819183846;   // (stance_sidecar.py's FULL and ZERO)
        private static readonly (string State, string Clip)[] States = { ("throw_long", Throw), ("hit_front_long", "hit_front_torso_long_u_built"), ("hit_head_long", "hit_front_head_long_u_built") };

        /// <summary>The women's throw where it is not main's: her clip as the state names it, configured and built in with the three.</summary>
        private static readonly string Hers = CombatMotion.State("throw").ClipFor(true); private const string HersToday = "throw_full_f_cmu";

        [MenuItem("Second Face/TEMP aim trunk pick")]
        public static void Run()
        {
            var log = new StringBuilder(); var ok = false;
            try { Steps(log); ok = true; }
            catch (Exception e) { log.AppendLine(e.ToString()); }
            Directory.CreateDirectory(Dir);
            File.WriteAllText(Dir + "/build.txt", (ok ? "OK\n" : "FAILED\n") + log);
            Debug.Log("TEMP pick11, the editor's part: " + (ok ? "OK\n" : "FAILED\n") + log);
        }

        // (names: this block has no Unity in it, so that it runs offline against the same table)
        /// <summary>What leaves the fight's set in this composition, and nothing else may: the women's throw as main has it, whose state plays Hers here (amendment 4).</summary>
        private static readonly string[] Leaves = { HersToday };
        private static string Named(IEnumerable<string> names) => names.Any() ? string.Join(", ", names) : "none";

        /// <summary>The rebuilt set against today's, by name and by the number of skeletons: exactly Leaves leaves it, and no state plays that; exactly the new clips come in, each on as many skeletons as the clip whose place it takes.</summary>
        private static void SetClips((string Name, int Skeletons)[] today, (string Name, int Skeletons)[] now, StringBuilder log)
        {
            string[] Sorted(IEnumerable<string> n) => n.OrderBy(s => s, StringComparer.Ordinal).ToArray(); var had = today.Select(c => c.Name).ToArray(); var has = now.Select(c => c.Name).ToArray();
            log.AppendLine($"the set: {had.Length} clips today, {has.Length} now");
            foreach (var (n, which) in new[] { (had, "today's"), (has, "the rebuilt") }) { var twice = Sorted(n.GroupBy(x => x).Where(g => g.Count() > 1).Select(g => g.Key)); Need(twice.Length == 0, $"twice in {which} set: {Named(twice)}"); }
            var gone = Sorted(had.Except(has)); log.AppendLine($"leave the set: {Named(gone)}; registered: {Named(Leaves)}");
            Need(gone.SequenceEqual(Sorted(Leaves)), $"other clips leave the set than registered: not registered: {Named(gone.Except(Leaves))}; registered and still there: {Named(Leaves.Except(gone))}");
            var played = CombatMotion.States.SelectMany(s => new[] { (s.Name, Clip: s.ClipFor(false)), (s.Name, Clip: s.ClipFor(true)) }).Distinct().ToArray();
            Need(!played.Any(p => Leaves.Contains(p.Clip)), "a clip that leaves is still played: " + Named(played.Where(p => Leaves.Contains(p.Clip)).Select(p => p.Name + " plays " + p.Clip)));
            Need(played.All(p => has.Contains(p.Clip)), "a state's clip has no facts: " + Named(played.Where(p => !has.Contains(p.Clip)).Select(p => p.Name + " plays " + p.Clip)));
            var fresh = now.Where(c => !had.Contains(c.Name)).ToArray(); log.AppendLine("new facts: " + Named(fresh.Select(c => $"{c.Name} ({c.Skeletons} skeletons)")));
            var due = Sorted(States.Select(s => s.Clip).Append(Hers).Where(n => !had.Contains(n)));
            Need(Sorted(fresh.Select(c => c.Name)).SequenceEqual(due), $"the new facts are not the new clips': not expected: {Named(fresh.Select(c => c.Name).Except(due))}; missing: {Named(due.Except(fresh.Select(c => c.Name)))}");
            int Should(string n) { var place = n == Hers ? HersToday : Common; Need(had.Contains(place), "not in today's set: " + place); return today.First(c => c.Name == place).Skeletons; }
            var few = fresh.Where(c => c.Skeletons <= 0 || c.Skeletons != Should(c.Name)).ToArray(); Need(few.Length == 0, "not on every skeleton: " + Named(few.Select(c => $"{c.Name} on {c.Skeletons} of {Should(c.Name)}")));
        }
        // (names end)

        private static string Fbx(string n) => $"{CombatMotion.Folder}/{n}.fbx";
        private static string Sha(string p) { using var s = System.Security.Cryptography.SHA256.Create(); return string.Concat(s.ComputeHash(File.ReadAllBytes(p)).Select(b => b.ToString("x2"))); }
        private static void Need(bool ok, string what) { if (!ok) throw new InvalidDataException(what); }
        private static string N(double v, string f = "0.######") => v.ToString(f, CultureInfo.InvariantCulture);

        private static void Steps(StringBuilder log)
        {
            log.AppendLine($"processor: {SystemInfo.processorType}, {SystemInfo.processorCount}");
            // 1. the set as main has it, before anything is baked
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/SecondFace/Combat", "Pick11");
            if (AssetDatabase.LoadAssetAtPath<CombatSet>(SetToday) == null)
            {
                Need(Sha(CombatAnimatorBuild.SetPath) == MainSet, "the set is not main's: " + Sha(CombatAnimatorBuild.SetPath));
                Need(AssetDatabase.CopyAsset(CombatAnimatorBuild.SetPath, SetToday), "the set was not copied");
            }
            // 2. the stance block's maker, on today's throw
            var was = StanceWidthBuild.BlockOf(Fbx(Common)); Need(was != null, "today's throw has no stance block");
            var off = Off(Block(Common, ""), was);
            log.AppendLine($"stance control, today's block made again: off by at most {N(off, "0.0e0")}"); Need(off <= 1e-5, "today's stance block is not given back");
            // 3. the new clips: configured, the throw's stance block made, imported again and read back
            var json = Path.ChangeExtension(Fbx(Throw), ".json");
            log.AppendLine($"the women's throw: {Hers}, fbx {Sha(Fbx(Hers))}"); if (Hers != HersToday) log.AppendLine($"{Hers}: configured now: {MotionImportPostprocessor.Configure(Fbx(Hers))}");
            foreach (var (_, n) in States) log.AppendLine($"{n}: configured now: {MotionImportPostprocessor.Configure(Fbx(n))}");
            if (StanceWidthBuild.BlockOf(Fbx(Throw)) == null)
            {
                Append(json, Block(Throw, $"own-actor playback (StanceWidthBuild.Sample, Unity {Application.unityVersion}): {Fbx(Throw)}, .fbx {Sha(Fbx(Throw)).Substring(0, 16)}, .meta {Sha(Fbx(Throw) + ".meta").Substring(0, 16)}, {{0}} keys; weight: own hipsN, B79 (1) band"));
                AssetDatabase.ImportAsset(json, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                AssetDatabase.ImportAsset(Fbx(Throw), ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            }
            foreach (var (_, n) in States)
            {
                Need(StanceWidthBuild.CurvesMatch(Fbx(n), out var why), $"{n}: its stance curves are not its block's: {why}");
                var c = CombatAnimatorBuild.Clip(n); Need(c != null && c.humanMotion && !c.isLooping, n + ": no humanoid clip played once");
                log.AppendLine($"{n}: {N(c.length)} s, fbx {Sha(Fbx(n))}, meta {Sha(Fbx(n) + ".meta")}, json {Sha(Path.ChangeExtension(Fbx(n), ".json"))}");
            }
            // (the new aim clip, pick 9's, for its own arms alone: as Unity configured it there, its stance block in its record; no state plays it)
            foreach (var n in new[] { "rifle_aim_new" })
            {
                Need(!MotionImportPostprocessor.Configure(Fbx(n)), n + ": configured again: its meta is not pick 9's");
                Need(StanceWidthBuild.BlockOf(Fbx(n)) != null && StanceWidthBuild.CurvesMatch(Fbx(n), out var why), n + ": its stance curves are not its block's");
                var c = CombatAnimatorBuild.Clip(n); Need(c != null && c.humanMotion && c.isLooping, n + ": no looping humanoid clip");
                log.AppendLine($"{n}: {N(c.length)} s, fbx {Sha(Fbx(n))}, meta {Sha(Fbx(n) + ".meta")}, json {Sha(Path.ChangeExtension(Fbx(n), ".json"))}");
            }
            // 4. the controller and the set, as a landing builds them
            CombatAnimatorBuild.Rebuild();
            var set = AssetDatabase.LoadAssetAtPath<CombatSet>(CombatAnimatorBuild.SetPath); var today = AssetDatabase.LoadAssetAtPath<CombatSet>(SetToday);
            var ctl = set != null ? set.Controller as AnimatorController : null; Need(ctl != null && today != null, "no set or controller after the build");
            foreach (var l in ctl.layers.Where(l => l.name == CombatMotion.FullLayer || l.name == CombatMotion.ArmsLayer)) log.AppendLine($"layer {l.name}: {l.stateMachine.states.Length} states");
            foreach (var (name, clip) in States.Append(("throw", Common)))
            {
                var st = ctl.layers.First(l => l.name == CombatMotion.FullLayer).stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == CombatMotion.State(name).AnimName(false));
                Need(st != null && st.motion == CombatAnimatorBuild.Clip(clip), $"the controller's {name} does not play {clip}: {(st == null ? "no such state" : st.motion != null ? st.motion.name : "no motion")}");
            }
            // 5. what the build changed beside them: the pools are the record's, so a clip outside it changes no other clip's facts
            SetClips(today.Clips.Select(c => (c.Name, c.Turns.Length)).ToArray(), set.Clips.Select(c => (c.Name, c.Turns.Length)).ToArray(), log);
            log.AppendLine("the new facts' lengths: " + string.Join(", ", set.Clips.Where(c => today.Clips.All(d => d.Name != c.Name)).Select(c => $"{c.Name} {N(c.Length)} s")));
            static float Turned(Quaternion p, Quaternion q) { var d = Quaternion.Inverse(p) * q; return 2f * Mathf.Atan2(new Vector3(d.x, d.y, d.z).magnitude, Mathf.Abs(d.w)) * Mathf.Rad2Deg; }
            int changed = 0, real = 0;
            foreach (var a in today.Clips.Where(c => !Leaves.Contains(c.Name)))
            {
                var b = set.Clips.First(c => c.Name == a.Name); if (JsonUtility.ToJson(a) == JsonUtility.ToJson(b)) continue;
                changed++; float yaw = 0f, turn = 0f, foot = 0f; var shape = a.Turns.Length != b.Turns.Length || !a.Turns.Select(t => t.Skeleton).SequenceEqual(b.Turns.Select(t => t.Skeleton));
                for (var j = 0; j <= 200; j++) foreach (var left in new[] { true, false }) if (a.Yaw(left, j / 200f, false, out var ya) && b.Yaw(left, j / 200f, false, out var yb)) yaw = Mathf.Max(yaw, Mathf.Abs(ya - yb));
                for (var k = 0; k < Math.Min(a.Turns.Length, b.Turns.Length); k++)
                    for (var j = 0; j <= 200; j++)
                    {
                        a.Turns[k].At(j / 200f, out var h0, out var l0, out var r0, out _); b.Turns[k].At(j / 200f, out var h1, out var l1, out var r1, out _); turn = Mathf.Max(turn, Turned(h0, h1), Mathf.Max(Turned(l0, l1), Turned(r0, r1)));
                        foreach (var left in new[] { true, false }) if (a.Turns[k].Foot(left, j / 200f, out var fa) && b.Turns[k].Foot(left, j / 200f, out var fb)) foot = Mathf.Max(foot, (fa - fb).magnitude);
                    }
                var past = shape || Mathf.Max(yaw, turn) > 0.01f || foot > 1e-4f; if (past) real++;
                log.AppendLine($"facts {(past ? "CHANGED" : "changed in the last digits")}: {b.Name}: feet's yaw {N(yaw, "0.0e0")} deg, hips' and thighs' turns {N(turn, "0.0e0")} deg, ankles {N(foot * 100f, "0.0e0")} cm{(shape ? ", THE SKELETONS" : "")}");
            }
            log.AppendLine($"facts changed in {changed} of {today.Clips.Length} clips, {real} of them past the last digits; turn stamp {today.TurnStamp} -> {set.TurnStamp}");
            // 6. what a landing takes from this run
            var land = Dir + "/land"; Directory.CreateDirectory(land);
            File.Copy(CombatAnimatorBuild.SetPath, land + "/CombatSet.asset.txt", true);
            File.Copy(Fbx(Throw) + ".meta", land + "/" + Throw + ".fbx.meta.txt", true); File.Copy(json, land + "/" + Throw + ".json", true);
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
