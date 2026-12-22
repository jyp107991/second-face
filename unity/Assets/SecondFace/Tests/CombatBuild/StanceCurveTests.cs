#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.EditorTools;
using SecondFace.Game.People;
using UnityEditor;
using UnityEngine;

namespace SecondFace.Tests
{
    /// <summary>
    /// The fight's stance curves (RF, <see cref="StanceWidth"/>) are what the clips' sidecars say: each clip whose sidecar carries a
    /// "stance_width" block plays that block as its Animator curves, and no other clip carries any
    /// (<see cref="StanceWidthBuild.CurvesMatch"/>). A clip imported from an older sidecar would play the old curves; this catches it.
    /// Each block also covers the clip's own keys: as many keys as the clip is sampled at by the build (n = round(length x frame
    /// rate) + 1), the first at 0 and the last at 1 of the clip. And a sidecar is an input of its clip's import
    /// (<see cref="CombatImportPostprocessor"/>, version 10): <see cref="ASidecarIsAnImportInputOfItsClip"/>.
    /// </summary>
    public class StanceCurveTests
    {
        [Test]
        public void TheStanceCurvesAreTheSidecarsBlocks()
        {
            var wrong = new List<string>();
            var clips = StanceWidthBuild.Clips();
            foreach (var path in clips)
                if (!StanceWidthBuild.CurvesMatch(path, out var why)) wrong.Add($"{path}: {why}");
            var scope = StanceWidthBuild.Scope();
            foreach (var path in scope)
            {
                var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
                var tn = (JArray)StanceWidthBuild.BlockOf(path)["tn"];
                var n = Mathf.Max(2, Mathf.RoundToInt(clip.length * clip.frameRate) + 1);
                if (tn.Count != n) wrong.Add($"{path}: the block has {tn.Count} keys, the clip is sampled at {n}");
                else if ((double)tn[0] != 0.0 || System.Math.Abs((double)tn[n - 1] - 1.0) > 1e-6) wrong.Add($"{path}: the block's keys run {(double)tn[0]} to {(double)tn[n - 1]}, not 0 to 1");
            }
            Debug.Log($"StanceCurveTests: {clips.Count} fight clips, {scope.Count} with stance curves; {wrong.Count} wrong");
            Assert.That(scope.Count, Is.GreaterThan(0), "no fight clip carries stance curves");
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }

        /// <summary>What the check below adds to one value of a block: any change a float keeps would do.</summary>
        private const double Delta = 0.0123;

        /// <summary>
        /// A sidecar is an input of its clip's import (<see cref="CombatImportPostprocessor"/>, version 10): a changed sidecar imports
        /// its clip again at the next refresh, with no forced import, so no Library keeps a clip's curves from an older sidecar. The
        /// first clip RF covers (ordinal order of its path) has one value of its block changed on disk (wL at its middle key, plus
        /// <see cref="Delta"/>) and the project is refreshed: the clip's StanceL curve carries the new value at that key, and every
        /// other key of its four stance curves is as it was, exactly. Then the sidecar's own bytes are put back and the project is
        /// refreshed again: the sidecar is byte for byte as it was, and every key is as it was, exactly. The sidecar is put back
        /// whether or not the check passes.
        /// </summary>
        [Test]
        public void ASidecarIsAnImportInputOfItsClip()
        {
            var path = StanceWidthBuild.Scope().First();
            var json = Path.ChangeExtension(path, ".json");
            var bytes = File.ReadAllBytes(json);
            var before = Keys(path);
            var wL = (JArray)StanceWidthBuild.BlockOf(path)["wL"];
            var k = wL.Count / 2;
            var was = (double)wL[k];
            Assert.That(before[StanceWidth.LeftParam].Length, Is.EqualTo(wL.Count), $"{path}: its curves are not its block before the check");
            double now;
            List<string> changed, restored;
            float moved;
            try
            {
                var side = JObject.Parse(new UTF8Encoding(false).GetString(bytes));
                ((JArray)side[StanceWidthBuild.Block]["wL"])[k] = was + Delta;
                File.WriteAllText(json, side.ToString(Formatting.None), new UTF8Encoding(false));
                AssetDatabase.Refresh();
                now = (double)((JArray)StanceWidthBuild.BlockOf(path)["wL"])[k];
                var after = Keys(path);
                moved = after[StanceWidth.LeftParam].Length > k ? after[StanceWidth.LeftParam][k].V : float.NaN;
                changed = Differences(before, after, StanceWidth.LeftParam, k, (float)now);
            }
            finally
            {
                File.WriteAllBytes(json, bytes);
                AssetDatabase.Refresh();
            }
            var same = File.ReadAllBytes(json).SequenceEqual(bytes);
            restored = Differences(before, Keys(path), null, -1, 0f);
            string F(double x, string f) => x.ToString(f, CultureInfo.InvariantCulture);
            Debug.Log($"StanceCurveTests: sidecar input: {Path.GetFileNameWithoutExtension(path)} wL[{k}] {F(was, "F7")} -> {F(now, "F7")}; " +
                      $"refreshed: StanceL[{k}] {F(moved, "F9")}, {changed.Count} keys not as forecast; " +
                      $"put back: sidecar {(same ? "byte for byte" : "differs")}, {restored.Count} keys not as before");
            Assert.That((float)now, Is.Not.EqualTo((float)was), "the change is not one a float keeps");
            Assert.That(changed, Is.Empty, $"{path}: after its sidecar changed and a refresh, the clip's curves are not the new block " +
                                           "(its sidecar is not an input of its import): " + string.Join("; ", changed.Take(10)));
            Assert.That(same, Is.True, $"{json}: not byte for byte as it was after the check");
            Assert.That(restored, Is.Empty, $"{path}: after the sidecar was put back and a refresh, the clip's curves are not as they were: " +
                                            string.Join("; ", restored.Take(10)));
        }

        /// <summary>The clip's four stance curves' keys (time, value), each curve's empty if the clip has none.</summary>
        private static Dictionary<string, (float T, float V)[]> Keys(string path)
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
            var keys = new Dictionary<string, (float T, float V)[]>();
            foreach (var p in new[] { StanceWidth.OnParam, StanceWidth.LeftParam, StanceWidth.RightParam, StanceWidth.WeightParam })
            {
                var cv = AnimationUtility.GetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), p));
                keys[p] = cv == null ? new (float T, float V)[0] : cv.keys.Select(x => (T: x.time, V: x.value)).ToArray();
            }
            return keys;
        }

        /// <summary>Each key of <paramref name="b"/> that is not <paramref name="a"/>'s exactly (time and value), except that
        /// <paramref name="param"/>'s key <paramref name="k"/> is wanted at <paramref name="value"/> (none when param is null).</summary>
        private static List<string> Differences(Dictionary<string, (float T, float V)[]> a, Dictionary<string, (float T, float V)[]> b,
                                                string param, int k, float value)
        {
            var bad = new List<string>();
            foreach (var p in a.Keys)
            {
                if (a[p].Length != b[p].Length) { bad.Add($"{p}: {b[p].Length} keys, {a[p].Length} wanted"); continue; }
                for (var i = 0; i < a[p].Length; i++)
                {
                    (float T, float V) want = p == param && i == k ? (T: a[p][i].T, V: value) : a[p][i];
                    if (b[p][i].T != want.T || b[p][i].V != want.V)
                        bad.Add($"{p}[{i}]: ({b[p][i].T:R}, {b[p][i].V:R}), wanted ({want.T:R}, {want.V:R})");
                }
            }
            return bad;
        }
    }
}
#endif
