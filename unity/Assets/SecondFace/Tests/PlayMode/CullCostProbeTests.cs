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
    /// <summary>TEMP probe (relaunch 24, u30; never committed): the fighters' Animator cost off-screen, culled only in their transforms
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
            var want = named.Where(x => x.D.Name == "PreLateUpdate.DirectorUpdateAnimationBegin" || x.D.Name == "PreLateUpdate.DirectorUpdateAnimationEnd"
                                        || x.D.Name.StartsWith("Animators.") || x.D.Name.StartsWith("Animator.")).GroupBy(x => x.D.Name).Select(g => g.First()).Take(16).ToList();
            var recs = want.Select(x => new ProfilerRecorder(x.H, 1, ProfilerRecorderOptions.Default)).ToList();
            foreach (var r in recs) r.Start();
            var cams = Camera.allCameras.Where(x => x != null && x.enabled).ToList();
            var rows = new List<string>();
            IEnumerator Window(string name, bool camsOn, bool complete)
            {
                foreach (var x in changed) x.A.cullingMode = complete ? AnimatorCullingMode.CullCompletely : AnimatorCullingMode.CullUpdateTransforms;
                foreach (var cam in cams) if (cam != null) cam.enabled = camsOn;
                for (var i = 0; i < 10; i++) yield return null;
                var sums = new double[recs.Count]; var off = 0.0; var dt = 0.0; const int n = 120;
                for (var i = 0; i < n; i++)
                {
                    yield return null;
                    for (var k = 0; k < recs.Count; k++) sums[k] += recs[k].LastValue / 1e6;
                    off += changed.Count(x => !x.R.Any(r => r != null && r.isVisible));
                    dt += Time.unscaledDeltaTime * 1000.0;
                }
                var line = $"CULLPROBE window {name}: cameras {(camsOn ? "on" : "off")}, changed fighters {(complete ? "CullCompletely" : "CullUpdateTransforms")}, off-screen of them {off / n:0.00} of {changed.Count}, frame {dt / n:0.00} ms; " +
                           string.Join("; ", Enumerable.Range(0, recs.Count).Select(k => $"{want[k].D.Name} {sums[k] / n:0.0000} ms"));
                rows.Add(line); Debug.Log(line);
            }
            yield return Window("A", true, false);
            yield return Window("B", true, true);
            yield return Window("C", false, false);
            yield return Window("D", false, true);
            foreach (var x in changed) x.A.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            foreach (var cam in cams) if (cam != null) cam.enabled = true;
            foreach (var r in recs) r.Dispose();
            Assert.That(recs.Count, Is.GreaterThan(0), "an animation marker to read");
        }
    }
}
