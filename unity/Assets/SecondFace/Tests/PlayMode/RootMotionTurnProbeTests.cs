#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using SecondFace.Core.Combat;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    // TEMP probe (relaunch 27, ruled 2026-12-02 on (i): the captured check before the reversal rule; never committed; not gate-hashed).
    // The captured walking turns (ACCAD B15 walk-turn-around, B9/B12 walk-turn-90), each on its own actor at 1/60 s, speed 1, no foot IK,
    // its root applied as Fighter.OnAnimatorMove applies it: the body's centre of mass (Animator.bodyPosition) across the ground per frame.
    // Per clip: the approach speed (the most of the 0.5 s-averaged speed before the slowest point) and the departure's, the turn's angle
    // (the heading of the first second against the last's), the slowest speed (per frame and 0.5 s-averaged; m/s and as a fraction of
    // the approach) and when, the path's largest deviation from the two legs (the approach line to the corner, the corner along the
    // departure's heading; a reversal's corner: the apex projected on the approach line), and both models' predictions: two-arc
    // min speed min(approach, v_t), deviation v^2 (1 - cos theta) / (2 a), v_t = sqrt(2 a w / (1 - cos theta)), a 6 m/s^2, w 0.28 m;
    // stop-and-pivot 0 and 0. Output: test-results/turn_capture_probe.txt.
    public class RootMotionTurnProbeTests
    {
        private static readonly CultureInfo Iv = CultureInfo.InvariantCulture;
        private static readonly string[] Turns = { "turn_180_b_accad", "turn_180_f_accad", "turn_l90_accad", "turn_l90_b_accad", "turn_l90_f_accad", "turn_r90_accad", "turn_r90_f_accad" };

        private sealed class Mover : MonoBehaviour
        {
            public Animator A; public bool Turn, On; public readonly List<Vector3> Body = new();
            private void OnAnimatorMove()
            {
                if (A == null) return;
                var d = A.deltaPosition; d.y = 0f; transform.position += d;
                if (Turn) { var yaw = A.deltaRotation.eulerAngles.y; if (yaw > 180f) yaw -= 360f; transform.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * transform.rotation; }
            }
            private void LateUpdate() { if (On) { var b = A.bodyPosition; Body.Add(new Vector3(b.x, 0f, b.z)); } }
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator CapturedWalkingTurnsSpeedAndPath()
        {
            const float dt = 1f / 60f; const double a = 6.0, w = 0.28;
            var keep = Time.captureDeltaTime; Time.captureDeltaTime = dt;
            yield return BootTests.Clear();
            var sb = new StringBuilder();
            sb.AppendLine("turn capture probe: clip set length | approach (max 0.5s-avg before the slowest) / first-1s mean, departure m/s | theta deg | min speed frame / 0.5s-avg m/s, fraction of approach, at t | deviation m | two-arc: v_t, min, dev | stop-pivot: 0, 0 | nearer by speed / by deviation");
            var i0 = 0;
            foreach (var name in Turns)
            {
                var path = $"{CombatMotion.Folder}/{name}.fbx";
                var assets = AssetDatabase.LoadAllAssetsAtPath(path);
                var clip = assets.OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
                var own = assets.OfType<Avatar>().FirstOrDefault();
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var mc = CombatMotion.Clip(name);
                if (clip == null || own == null || model == null || mc == null) { sb.AppendLine($"{name}: not found"); continue; }
                var go = (GameObject)Object.Instantiate(model, new Vector3(i0++ * 20f, 0f, 0f), Quaternion.identity);
                var an = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
                an.avatar = own; an.runtimeAnimatorController = null; an.applyRootMotion = true; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.Rebind();
                var mv = go.AddComponent<Mover>(); mv.A = an; mv.Turn = mc.Turn;
                var g = PlayableGraph.Create("turn_" + name); g.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
                var o = AnimationPlayableOutput.Create(g, "o", an);
                var cp = AnimationClipPlayable.Create(g, clip); cp.SetApplyFootIK(false); cp.SetSpeed(1f); cp.SetTime(0f); cp.SetDuration(clip.length);
                o.SetSourcePlayable(cp); g.Play();
                yield return null;
                mv.On = true;
                var n = Mathf.FloorToInt(clip.length / dt);
                for (var i = 0; i < n; i++) yield return null;
                mv.On = false; g.Destroy();
                var P = mv.Body; var m = P.Count; const int k = 15;
                Object.DestroyImmediate(go);
                if (m < 2 * 60 + 2 * k) { sb.AppendLine($"{name}: too short ({m} frames)"); continue; }
                double Sp(int i, int h) { var i1 = Mathf.Clamp(i - h, 0, m - 1); var i2 = Mathf.Clamp(i + h, 0, m - 1); return (P[i2] - P[i1]).magnitude / ((i2 - i1) * dt); }
                int iMin = k; double vMin = double.MaxValue, vMinRaw = double.MaxValue;
                for (var i = k; i < m - k; i++) { var v = Sp(i, k); if (v < vMin) { vMin = v; iMin = i; } vMinRaw = System.Math.Min(vMinRaw, Sp(i, 1)); }
                double appr = 0, dep = 0;
                for (var i = k; i < iMin; i++) appr = System.Math.Max(appr, Sp(i, k));
                for (var i = iMin; i < m - k; i++) dep = System.Math.Max(dep, Sp(i, k));
                var first = P[60] - P[0]; var last = P[m - 1] - P[m - 61];
                var h0 = first.normalized; var h1 = last.normalized;
                var theta = Vector3.Angle(h0, h1);
                // the corner: the approach line against the departure line; near a reversal, the apex projected on the approach line
                Vector3 corner;
                var cross = h0.x * h1.z - h0.z * h1.x;
                if (theta < 170f && Mathf.Abs(cross) > 1e-3f)
                {
                    var d = P[m - 1] - P[0];
                    var t = (d.x * h1.z - d.z * h1.x) / cross;
                    corner = P[0] + h0 * t;
                }
                else
                {
                    var apex = P.OrderByDescending(p => Vector3.Dot(p - P[0], h0)).First();
                    corner = P[0] + h0 * Vector3.Dot(apex - P[0], h0);
                }
                double SegDist(Vector3 p, Vector3 s0, Vector3 s1) { var s = s1 - s0; var u = s.sqrMagnitude < 1e-8f ? 0f : Mathf.Clamp01(Vector3.Dot(p - s0, s) / s.sqrMagnitude); return (p - (s0 + s * u)).magnitude; }
                var farEnd = corner + h1 * 100f;
                var dev = P.Max(p => System.Math.Min(SegDist(p, P[0], corner), SegDist(p, corner, farEnd)));
                var oneMinusCos = 1 - System.Math.Cos(theta * System.Math.PI / 180.0);
                var vt = oneMinusCos > 1e-6 ? System.Math.Sqrt(2 * a * w / oneMinusCos) : double.PositiveInfinity;
                var arcMin = System.Math.Min(appr, vt); var arcDev = arcMin * arcMin * oneMinusCos / (2 * a);
                var bySpeed = System.Math.Abs(vMin - arcMin) < System.Math.Abs(vMin - 0) ? "two-arc" : "stop-pivot";
                var byDev = System.Math.Abs(dev - arcDev) < System.Math.Abs(dev - 0) ? "two-arc" : "stop-pivot";
                sb.AppendLine(string.Format(Iv, "{0,-18} {1} {2:0.00}s | approach {3:0.00} / {4:0.00}, departure {5:0.00} | theta {6:0.0} | min {7:0.00} / {8:0.00} ({9:0.00} of approach) at {10:0.00}s | dev {11:0.000} | two-arc v_t {12:0.00} min {13:0.00} dev {14:0.000} | stop-pivot 0 0 | speed: {15}, deviation: {16}{17}",
                    name, mc.Set, clip.length, appr, first.magnitude / 1.0, dep, theta, vMinRaw, vMin, appr > 0 ? vMin / appr : 0, iMin * dt, dev, vt, arcMin, arcDev, bySpeed, byDev, bySpeed != byDev ? "  DISAGREE" : ""));
            }
            Time.captureDeltaTime = keep;
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results")); Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "turn_capture_probe.txt"), sb.ToString());
            Debug.Log("TurnCaptureProbe done");
        }
    }
}
#endif
