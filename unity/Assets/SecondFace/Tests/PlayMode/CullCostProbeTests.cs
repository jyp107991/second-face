using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Game;
using SecondFace.Game.Play;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>TEMP probe v2 (relaunch 24, after u30; never committed): the fighters' Animator cost off-screen, culled only in their transforms
    /// (the fight's setting, ruled 2026-12-02) against culled completely (a townsperson's own), at the player's turn of Shale's raiders'
    /// fight: the animation's player-loop markers per frame over 120 frames each way, with the cameras as they are and with them off.</summary>
    public class CullCostProbeTests
    {
        [UnityTearDown]
        public IEnumerator TearDown() { Combat.Recentres = true; yield return BootTests.Clear(); }

        private const System.Reflection.BindingFlags Np = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;

        [UnityTest, Timeout(900000)]
        public IEnumerator TheFightersAnimatorCostOffScreen()
        {
            LogAssert.ignoreFailingMessages = true;
            Walkabout walk = null;
            var tf = typeof(FightMoveTests).GetMethod("TributeFight", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            yield return (IEnumerator)tf.Invoke(null, new object[] { (System.Action<Walkabout>)(w => walk = w) });
            var c = walk.Combat;
            var t0 = Time.realtimeSinceStartup;
            while (c.Active && !c.PlayersTurn && Time.realtimeSinceStartup - t0 < 300f) yield return null;
            Assert.That(c.PlayersTurn, Is.True, "the player's turn");
            for (var i = 0; i < 60; i++) yield return null;
            var people = (IDictionary)typeof(Combat).GetField("_people", Np).GetValue(c);
            var culls = (IDictionary)typeof(Combat).GetField("_culls", Np).GetValue(c);
            var anims = new List<(Animator A, Renderer[] R)>();
            foreach (var v in people.Values) if (v is Townsperson p && p != null && p.Animator != null) anims.Add((p.Animator, p.Animator.GetComponentsInChildren<Renderer>()));
            var changed = anims.Where(x => culls.Contains(x.A)).ToList();
            Debug.Log($"CULLPROBE fighters with a townsperson's Animator {anims.Count}; changed by the fight {changed.Count}; modes {string.Join(",", anims.Select(x => x.A.cullingMode))}");
            var handles = new List<ProfilerRecorderHandle>(); ProfilerRecorderHandle.GetAvailable(handles);
            var named = handles.Select(h => (H: h, D: ProfilerRecorderHandle.GetDescription(h))).Where(x => x.D.Name != null && (x.D.Name.Contains("Animat") || x.D.Name.Contains("Director"))).ToList();
            Debug.Log("CULLPROBE markers: " + string.Join("; ", named.Select(x => $"{x.D.Name} [{x.D.Category.Name}]").Take(80)));
            // (v2: the animators' whole update and its jobs by name; v1 took the first 16 "Animator." markers and missed them)
            var names = new[] { "Animators.Update", "Animators.PrepareFirstPass", "Animators.PrepareSecondPass", "Animators.ProcessGraphJob", "Animators.ProcessAnimationsJob",
                                "Animator.ProcessGraph", "Animator.ProcessAnimations", "Animators.WriteJob", "Animators.RetargeterJob", "Animators.IKAndTwistBoneJob",
                                "Animators.FireAnimationEventsAndBehaviours", "Animators.ApplyOnAnimatorMove", "Animators.WriteProperties", "Director.ProcessFrame", "Director.PrepareFrame" };
            // (and skinning, ruled 2026-12-02: the markers whose names hold "Skin")
            var skin = handles.Select(h => (H: h, D: ProfilerRecorderHandle.GetDescription(h))).Where(x => x.D.Name != null && x.D.Name.Contains("Skin")).ToList();
            Debug.Log("CULLPROBE skinning markers: " + string.Join("; ", skin.Select(x => $"{x.D.Name} [{x.D.Category.Name}]").Take(40)));
            var want = named.Where(x => names.Contains(x.D.Name)).Concat(skin.Where(x => x.D.Name.StartsWith("Skin") || x.D.Name.StartsWith("MeshSkinning") || x.D.Name.Contains("SkinnedMesh")).Take(8))
                            .GroupBy(x => x.D.Name).Select(g => g.First()).ToList();
            Debug.Log("CULLPROBE recording: " + string.Join(", ", want.Select(x => x.D.Name)) + $" (asked {names.Length})");
            var recs = want.Select(x => new ProfilerRecorder(x.H, 1, ProfilerRecorderOptions.Default)).ToList();
            foreach (var r in recs) r.Start();
            var cams = Camera.allCameras.Where(x => x != null && x.enabled).ToList();
            var rows = new List<string>();
            // (three modes for the changed fighters, ruled 2026-12-02: CullCompletely, CullUpdateTransforms, AlwaysAnimate; each twice, in the
            // order 1 2 3 3 2 1 against drift; the cameras as they are: under the test runner no renderer is ever visible, u30's v1)
            var sums = new Dictionary<AnimatorCullingMode, double[]>(); var offs = new Dictionary<AnimatorCullingMode, double>(); var dts = new Dictionary<AnimatorCullingMode, double>(); var ns = new Dictionary<AnimatorCullingMode, int>();
            IEnumerator Window(AnimatorCullingMode mode)
            {
                foreach (var x in changed) x.A.cullingMode = mode;
                for (var i = 0; i < 10; i++) yield return null;
                if (!sums.ContainsKey(mode)) { sums[mode] = new double[recs.Count]; offs[mode] = 0; dts[mode] = 0; ns[mode] = 0; }
                const int n = 120;
                for (var i = 0; i < n; i++)
                {
                    yield return null;
                    for (var k = 0; k < recs.Count; k++) sums[mode][k] += recs[k].LastValue / 1e6;
                    offs[mode] += changed.Count(x => !x.R.Any(r => r != null && r.isVisible));
                    dts[mode] += Time.unscaledDeltaTime * 1000.0; ns[mode] += 1;
                }
            }
            foreach (var m in new[] { AnimatorCullingMode.CullCompletely, AnimatorCullingMode.CullUpdateTransforms, AnimatorCullingMode.AlwaysAnimate, AnimatorCullingMode.AlwaysAnimate, AnimatorCullingMode.CullUpdateTransforms, AnimatorCullingMode.CullCompletely })
                yield return Window(m);
            foreach (var m in sums.Keys)
            {
                var off = offs[m] / ns[m];
                var line = $"CULLPROBE mode {m}: {ns[m]} frames, off-screen fighters {off:0.00} of {changed.Count}, frame {dts[m] / ns[m]:0.00} ms; " +
                           string.Join("; ", Enumerable.Range(0, recs.Count).Select(k => $"{want[k].D.Name} {sums[m][k] / ns[m]:0.0000} ms ({(sums[m][k] - sums[AnimatorCullingMode.CullCompletely][k]) / ns[m] / System.Math.Max(1.0, off):+0.0000;-0.0000} per off-screen fighter vs CullCompletely)"));
                Debug.Log(line);
            }
            foreach (var x in changed) x.A.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            foreach (var r in recs) r.Dispose();
            Assert.That(recs.Count, Is.GreaterThan(0), "an animation marker to read");
        }
    }
}
