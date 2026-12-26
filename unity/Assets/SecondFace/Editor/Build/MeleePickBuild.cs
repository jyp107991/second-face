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
    /// TEMP fists pick (never to land): the editor's part of the MenPick tests, before play mode. The trial clips (those of
    /// <see cref="Trials"/> the table has: none on the arm that plays today's) come with the .meta they were exported with, so each is configured from its own T-pose as every fight clip is
    /// (<see cref="MotionImportPostprocessor.Configure"/>, for these alone); its stance block is computed from Unity's own playback
    /// (<see cref="StanceWidthBuild.Sample"/>) by the definition in tools/unity/motion/stance_sidecar.py and put into its sidecar; then the
    /// fight's layers and set are built as a landing builds them (Rebuild, then RefreshFacts). What it made is written to
    /// test-results/melee_pick_build.txt, "OK" its first word only if every step went through: the tests stop at once without it.
    /// </summary>
    public static class MeleePickBuild
    {
        private const string Report = "test-results/melee_pick_build.txt";
        private static readonly string[] Trials = { "guard_k_m_built", "fist_onetwo_m_kyo", "surrender_enter_guard_k_m_built", "surrender_hold_guard_k_m_built" };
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
            var trials = Trials.Where(t => CombatMotion.Clips.Any(c => c.Name == t)).ToArray();
            if (trials.Length == 0) { log.AppendLine("no trial clip in the table: today's fists, nothing built"); return; }
            if (trials.Length != Trials.Length) throw new InvalidDataException($"{trials.Length} of the {Trials.Length} trial clips are in the table");
            foreach (var trial in trials)
            {
                var path = $"{CombatMotion.Folder}/{trial}.fbx";
                log.AppendLine($"{trial}: configured now: {MotionImportPostprocessor.Configure(path)}");
                if (StanceWidthBuild.BlockOf(path) == null)
                {
                    Block(path, trial, log);
                    AssetDatabase.ImportAsset(Path.ChangeExtension(path, ".json"), ImportAssetOptions.ForceUpdate);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                }
                if (!StanceWidthBuild.CurvesMatch(path, out var why)) throw new InvalidDataException($"{path}: its stance curves are not its block's: {why}");
            }
            CombatAnimatorBuild.Rebuild();
            CombatAnimatorBuild.RefreshFacts();
            var set = AssetDatabase.LoadAssetAtPath<CombatSet>(CombatAnimatorBuild.SetPath);
            var ctl = set != null ? set.Controller as AnimatorController : null;
            if (ctl == null) throw new InvalidDataException("no set or controller after the build");
            var states = ctl.layers.First(l => l.name == CombatMotion.FullLayer).stateMachine.states.Select(s => s.state).ToDictionary(s => s.name, s => s);
            foreach (var (state, clip) in new[] { ("unarmed_idle", Trials[0]), ("unarmed_onetwo", Trials[1]), ("yield_enter_guard", Trials[2]), ("yield_hold_guard", Trials[3]), ("unarmed_idle_f", "guard_f2_built"), ("unarmed_cross", "fist_cross_c_f_built"), ("yield_enter_guard_f", "surrender_enter_guard_f_built"), ("yield_hold_guard_f", "surrender_hold_guard_f_built") })
            {
                var want = CombatAnimatorBuild.Clip(clip);
                if (want == null || !states.TryGetValue(state, out var s) || s.motion != want) throw new InvalidDataException($"the controller's {state} does not play {clip}");
                var f = set.Clips.FirstOrDefault(c => c.Name == clip);
                if (f == null || f.Turns.Length == 0) throw new InvalidDataException($"{clip}: no facts or no turns in the set");
                log.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0}: {1}, {2:0.0000} s, {3} skeletons' turns, beats {4}", state, clip, f.Length, f.Turns.Length,
                    string.Join(" ", f.Events.Select((e, i) => e + "@" + f.Times[i].ToString("0.000", CultureInfo.InvariantCulture)))));
            }
            log.AppendLine($"turn stamp {set.TurnStamp}");
        }

        /// <summary>stance_sidecar.py's block for one clip, appended to its sidecar as that tool appends it.</summary>
        private static void Block(string path, string trial, StringBuilder log)
        {
            var s = StanceWidthBuild.Sample(path, CombatAnimatorBuild.Clip(trial), out var hs, out var n);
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
