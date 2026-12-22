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
    /// TEMP melee pick (never to land): the editor's part of MeleePickA and MeleePickB, before play mode. The trial clip comes with
    /// the .meta it was exported with, so it is configured from its own T-pose as every fight clip is
    /// (<see cref="MotionImportPostprocessor.Configure"/>, for this clip alone); its stance block is computed from Unity's own playback
    /// (<see cref="StanceWidthBuild.Sample"/>) by the definition in tools/unity/motion/stance_sidecar.py and put into its sidecar; then the
    /// fight's layers and set are built as a landing builds them (Rebuild, then RefreshFacts). What it made is written to
    /// test-results/melee_pick_build.txt, "OK" its first word only if every step went through: the tests stop at once without it.
    /// </summary>
    public static class MeleePickBuild
    {
        private const string Trial = "club_cut_f_cmu", Report = "test-results/melee_pick_build.txt";
        // (stance_sidecar.py's FULL and ZERO, B79 ruling (1))
        private const double Full = 35.3017906572796, Zero = 30.568655819183846;

        [MenuItem("Second Face/TEMP melee pick")]
        public static void Run()
        {
            var log = new StringBuilder();
            var ok = false;
            try { Steps(log); ok = true; }
            catch (Exception e) { log.AppendLine(e.ToString()); Debug.LogException(e); }
            Directory.CreateDirectory(Path.GetDirectoryName(Report));
            File.WriteAllText(Report, (ok ? "OK\n" : "FAILED\n") + log);
            Debug.Log("TEMP melee pick, the editor's part: " + (ok ? "OK\n" : "FAILED\n") + log);
        }

        private static void Steps(StringBuilder log)
        {
            var path = $"{CombatMotion.Folder}/{Trial}.fbx";
            log.AppendLine($"configured now: {MotionImportPostprocessor.Configure(path)}");
            if (StanceWidthBuild.BlockOf(path) == null)
            {
                Block(path, log);
                AssetDatabase.ImportAsset(Path.ChangeExtension(path, ".json"), ImportAssetOptions.ForceUpdate);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            if (!StanceWidthBuild.CurvesMatch(path, out var why)) throw new InvalidDataException($"{path}: its stance curves are not its block's: {why}");
            CombatAnimatorBuild.Rebuild();
            CombatAnimatorBuild.RefreshFacts();
            var set = AssetDatabase.LoadAssetAtPath<CombatSet>(CombatAnimatorBuild.SetPath);
            var ctl = set != null ? set.Controller as AnimatorController : null;
            if (ctl == null) throw new InvalidDataException("no set or controller after the build");
            var states = ctl.layers.First(l => l.name == CombatMotion.FullLayer).stateMachine.states.Select(s => s.state).ToDictionary(s => s.name, s => s);
            foreach (var (state, clip) in new[] { ("club2_strike_f", "club_thrust_f_built"), ("club2_strike_b_f", "club_thrust_f_built"), ("club2_strike_t_f", Trial), ("club2_strike_b_t_f", Trial), ("club2_strike_s_f", Trial), ("club2_strike_b_s_f", Trial) })
            {
                var want = CombatAnimatorBuild.Clip(clip);
                if (want == null || !states.TryGetValue(state, out var s) || s.motion != want) throw new InvalidDataException($"the controller's {state} does not play {clip}");
                var f = set.Clips.FirstOrDefault(c => c.Name == clip);
                if (f == null || f.Turns.Length == 0) throw new InvalidDataException($"{clip}: no facts or no turns in the set");
                log.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0}: {1}, {2:0.0000} s, {3} skeletons' turns, beats {4}", state, clip, f.Length, f.Turns.Length,
                    string.Join(" ", f.Events.Select((e, i) => e + "@" + f.Times[i].ToString("0.000", CultureInfo.InvariantCulture)))));
            }
            // TEMP way back: every one-shot's way out as built, by body: 0.25 s for everyone but the women's trial blow, 0.45 s
            var ways = 0; var slow = new System.Collections.Generic.List<string>();
            foreach (var s in CombatMotion.States.Where(s => s.Layer == CombatMotion.FullLayer && !s.Loop))
                foreach (var female in new[] { false, true })
                {
                    if (!states.TryGetValue(s.AnimName(female), out var st)) continue;
                    foreach (var t in st.transitions)
                    {
                        ways++;
                        if (!t.hasFixedDuration || Mathf.Abs(t.duration - s.BackFor(female)) > 1e-4f) throw new InvalidDataException($"{st.name}'s way back is {t.duration}, not {s.BackFor(female)}");
                        if (t.duration != CombatMotion.Back && !slow.Contains(st.name)) slow.Add(st.name);
                    }
                }
            log.AppendLine($"ways back: {ways}; not {CombatMotion.Back.ToString(CultureInfo.InvariantCulture)} s: {string.Join(" ", slow.OrderBy(x => x, StringComparer.Ordinal))}");
            if (slow.Count != 2 || slow.Any(x => !x.EndsWith("_s_f"))) throw new InvalidDataException("the slow ways back are not arm c's two trial blows alone");
            log.AppendLine($"turn stamp {set.TurnStamp}");
        }

        /// <summary>stance_sidecar.py's block for one clip, appended to its sidecar as that tool appends it.</summary>
        private static void Block(string path, StringBuilder log)
        {
            var s = StanceWidthBuild.Sample(path, CombatAnimatorBuild.Clip(Trial), out var hs, out var n);
            if (s == null) throw new InvalidDataException($"{path}: no clip, model or human avatar to play");
            var c = CultureInfo.InvariantCulture;
            string List(Func<int, double> f, int places) => "[" + string.Join(", ", Enumerable.Range(0, n).Select(i => Math.Round(f(i), places).ToString("0.0######", c))) + "]";
            // (0 hips, 1 left hip joint, 2 right hip joint, 3 left ankle, 4 right ankle: StanceWidthBuild.Read)
            double Across(int i, int foot)
            {
                double ex = (double)s[i, 1].x - s[i, 2].x, ez = (double)s[i, 1].z - s[i, 2].z, len = Math.Sqrt(ex * ex + ez * ez);
                if (len < 1e-6) throw new InvalidDataException($"{path}: key {i}: no level hip line");
                double mx = ((double)s[i, 1].x + s[i, 2].x) / 2, mz = ((double)s[i, 1].z + s[i, 2].z) / 2;
                return ((s[i, foot].x - mx) * ex + (s[i, foot].z - mz) * ez) / len / hs;
            }
            double W(int i) => Math.Min(1.0, Math.Max(0.0, (100.0 * s[i, 0].y / hs - Zero) / (Full - Zero)));
            var json = Path.ChangeExtension(path, ".json");
            var text = File.ReadAllText(json);
            var end = text.LastIndexOf('}');
            var block = "{\"schema\": \"b107.stance.v1\", \"source\": \"own-actor playback (TEMP melee pick, Unity " + Application.unityVersion + "): " + path + ", " + n.ToString(c) + " keys; weight: own hipsN, B79 (1) band\", "
                + "\"humanScale_own\": " + hs.ToString("G9", c) + ", \"tn\": " + List(i => i / (double)(n - 1), 7) + ", \"wL\": " + List(i => Across(i, 3), 7) + ", \"wR\": " + List(i => Across(i, 4), 7) + ", \"w\": " + List(W, 6) + "}";
            text = text.Substring(0, end).TrimEnd() + ",\n \"stance_width\": " + block + "\n}\n";
            JObject.Parse(text);
            File.WriteAllText(json, text, new UTF8Encoding(false));
            log.AppendLine($"stance block: {n} keys, humanScale {hs.ToString("G9", c)}: {block}");
        }
    }
}
