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
    // TEMP probe v3 = v2 + leave-one-out (the decision on held-out residuals) + per-frame dump (relaunch 28, ruled 2026-12-02 on (i) after run A: never committed; not gate-hashed). v1 + (1) the slowest point
    // within the heading change's window (turn start..end by heading rate: the span round the peak heading rate where it is at least a
    // tenth of the peak), (2) two sourced candidates fitted across the valid captures and compared on min speed and path deviation:
    // (A) proportional, min = approach x f(theta), f = 1 - c (1 - cos theta) / 2, c by least squares on the min speeds; (B) the speed-
    // curvature power law v = K kappa^(-1/3) (Vieilledent et al. 2001; Hicheur et al. 2004/5), capped at the approach, K by least squares
    // in linear space on per-frame speed against curvature in the windows (Matic 2022: tangential speed vs curvature; Fraser et al. 2025:
    // no log regression). The geometry holds whatever wins (outside corner, w bound): (A) radius v^2/a capped by w; (B) the widest radius
    // the w bound allows unless the approach speed already fits, speed K r^(1/3). Decision: smaller RMS residual on BOTH min speed and
    // deviation; split: F2 stays. Output test-results/turn_capture_probe_v2.txt (v1's lines kept in turn_capture_probe.txt's place).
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

        private sealed class Cap
        {
            public string Name, Set, Side, Why; public float Len; public bool Valid;
            public double Appr, Dep, Theta, VMin, VMinRaw, VMinClip, TMin, TMinClip, W0, W1, Peak, Dev;
            public List<(double V, double K)> Frames;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator CapturedWalkingTurnsSpeedAndPath()
        {
            var caps = new List<Cap>();
            const float dt = 1f / 60f; const double a = 6.0, w = 0.28;
            var keep = Time.captureDeltaTime; Time.captureDeltaTime = dt;
            yield return BootTests.Clear();
            var sb = new StringBuilder();
            sb.AppendLine("turn capture probe v2: per clip: window (heading rate >= 0.1 peak), theta over it, approach (max 0.5s-avg before the slowest in the window), the slowest in the window (0.5s-avg; per frame), the whole clip's slowest (v1), deviation of the 0.5s-smoothed path from the legs and its side; each model's min speed and deviation. a 6 m/s^2, w 0.28 m.");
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
                var P = mv.Body; var m = P.Count; const int k = 15; const int hd = 5;
                Object.DestroyImmediate(go);
                if (m < 2 * 60 + 2 * k) { sb.AppendLine($"{name}: too short ({m} frames)"); continue; }
                double Sp(int i, int h) { var i1 = Mathf.Clamp(i - h, 0, m - 1); var i2 = Mathf.Clamp(i + h, 0, m - 1); return (P[i2] - P[i1]).magnitude / ((i2 - i1) * dt); }
                // the path smoothed over 0.5 s (one step: the body's sway), its velocity, heading and curvature by centred differences
                var S = new Vector3[m];
                for (var i = 0; i < m; i++) { int a0 = System.Math.Max(0, i - k), a1 = System.Math.Min(m - 1, i + k); var sum = Vector3.zero; for (var q = a0; q <= a1; q++) sum += P[q]; S[i] = sum / (a1 - a0 + 1); }
                var spd = new double[m]; var psi = new double[m]; var kap = new double[m]; var okf = new bool[m];
                double last = double.NaN;
                for (var i = hd; i < m - hd; i++)
                {
                    var vel = (S[i + hd] - S[i - hd]) / (2 * hd * dt); var acc = (S[i + hd] - 2 * S[i] + S[i - hd]) / ((hd * dt) * (hd * dt));
                    spd[i] = vel.magnitude; okf[i] = spd[i] >= 0.1;
                    var hh = okf[i] ? System.Math.Atan2(vel.x, vel.z) : last;
                    if (double.IsNaN(hh)) hh = 0;
                    if (!double.IsNaN(last)) { while (hh - last > System.Math.PI) hh -= 2 * System.Math.PI; while (hh - last < -System.Math.PI) hh += 2 * System.Math.PI; }
                    psi[i] = hh; last = hh;
                    kap[i] = okf[i] ? System.Math.Abs(vel.x * acc.z - vel.z * acc.x) / System.Math.Pow(spd[i], 3) : 0;
                }
                // the heading change's window: round the peak heading rate, where it is at least a tenth of the peak
                var om = new double[m]; var pk = 0; double peak = 0;
                for (var i = hd + 1; i < m - hd - 1; i++) { om[i] = (psi[i + 1] - psi[i - 1]) / (2 * dt); if (System.Math.Abs(om[i]) > peak) { peak = System.Math.Abs(om[i]); pk = i; } }
                int w0 = pk, w1 = pk;
                while (w0 > hd + 1 && System.Math.Abs(om[w0 - 1]) >= 0.1 * peak) w0--;
                while (w1 < m - hd - 2 && System.Math.Abs(om[w1 + 1]) >= 0.1 * peak) w1++;
                var thetaW = System.Math.Abs(psi[w1] - psi[w0]) * 180 / System.Math.PI;
                // the slowest point within the window (0.5 s-averaged as v1, and per frame); v1's over the whole clip kept for comparison
                int iMin = w0; double vMin = double.MaxValue, vMinRaw = double.MaxValue, vMinClip = double.MaxValue; var iMinClip = k;
                for (var i = w0; i <= w1; i++) { var v = Sp(i, k); if (v < vMin) { vMin = v; iMin = i; } vMinRaw = System.Math.Min(vMinRaw, Sp(i, 1)); }
                for (var i = k; i < m - k; i++) { var v = Sp(i, k); if (v < vMinClip) { vMinClip = v; iMinClip = i; } }
                double appr = 0, dep = 0;
                for (var i = k; i < iMin; i++) appr = System.Math.Max(appr, Sp(i, k));
                for (var i = iMin; i < m - k; i++) dep = System.Math.Max(dep, Sp(i, k));
                // the legs: the approach's heading at the window's start, the departure's at its end; their corner (a reversal: the apex
                // projected on the approach line); the deviation of the smoothed path in the window from the two legs, and its side
                var h0 = new Vector3((float)System.Math.Sin(psi[w0]), 0f, (float)System.Math.Cos(psi[w0]));
                var h1 = new Vector3((float)System.Math.Sin(psi[w1]), 0f, (float)System.Math.Cos(psi[w1]));
                Vector3 corner; var cross = h0.x * h1.z - h0.z * h1.x; var reversal = !(thetaW < 170 && Mathf.Abs(cross) > 1e-3f);
                if (!reversal) { var d = S[w1] - S[w0]; var t = (d.x * h1.z - d.z * h1.x) / cross; corner = S[w0] + h0 * t; }
                else { var apex = Enumerable.Range(w0, w1 - w0 + 1).Select(i => S[i]).OrderByDescending(p => Vector3.Dot(p - S[w0], h0)).First(); corner = S[w0] + h0 * Vector3.Dot(apex - S[w0], h0); }
                double RayDist(Vector3 p, Vector3 o, Vector3 dir) { var u = Mathf.Max(0f, Vector3.Dot(p - o, dir)); return (p - (o + dir * u)).magnitude; }
                double dev = 0; var devAt = corner;
                for (var i = w0; i <= w1; i++) { var dd = System.Math.Min(RayDist(S[i], corner, -h0), RayDist(S[i], corner, h1)); if (dd > dev) { dev = dd; devAt = S[i]; } }
                var side = "n/a";
                if (!reversal) { var q = devAt - corner; var det = -h0.x * h1.z + h0.z * h1.x; var aa = (q.x * h1.z - q.z * h1.x) / det; var bb = (-h0.x * q.z + h0.z * q.x) / det; side = aa > 0 && bb > 0 ? "inside" : "outside"; }
                var valid = thetaW >= 30 && appr >= 0.5 && w1 > w0 && peak > 0;
                var why = thetaW < 30 ? "theta under 30" : appr < 0.5 ? "approach under 0.5 m/s" : w1 <= w0 ? "no window" : "";
                var frames = new List<(double V, double K)>();
                for (var i = w0; i <= w1; i++) if (okf[i] && kap[i] > 1e-3) frames.Add((spd[i], kap[i]));
                caps.Add(new Cap { Name = name, Set = mc.Set, Len = clip.length, Appr = appr, Dep = dep, Theta = thetaW, VMin = vMin, VMinRaw = vMinRaw, VMinClip = vMinClip,
                                   TMin = iMin * dt, TMinClip = iMinClip * dt, W0 = w0 * dt, W1 = w1 * dt, Peak = peak * 180 / System.Math.PI, Dev = dev, Side = side, Valid = valid, Why = why, Frames = frames });
            }
            // the fits across the valid captures
            const double A = a, W = w;
            var vc = caps.Where(x => x.Valid).ToList();
            double G(double th) => (1 - System.Math.Cos(th * System.Math.PI / 180)) / 2;
            double FitC(List<Cap> on) { double num = 0, den = 0; foreach (var x in on) { var ag = x.Appr * G(x.Theta); num += (x.Appr - x.VMin) * ag; den += ag * ag; } return den > 0 ? num / den : 0; }
            double LossOn(List<Cap> on, double K, double beta) { double l = 0; foreach (var x in on) foreach (var (v, kk) in x.Frames) { var p = System.Math.Min(x.Appr, K * System.Math.Pow(kk, -beta)); l += (v - p) * (v - p); } return l; }
            double FitK(List<Cap> on) { double kb = 0, lb = double.MaxValue; for (var q = 0; q <= 4000; q++) { var K = 0.05 * System.Math.Pow(100, q / 4000.0); var l = LossOn(on, K, 1.0 / 3); if (l < lb) { lb = l; kb = K; } } return kb; }
            double Loss(double K, double beta) => LossOn(vc, K, beta);
            var cA = FitC(vc);
            var kB = FitK(vc); var lB = Loss(kB, 1.0 / 3);
            double kF = 0, bF = 0, lF = double.MaxValue;
            for (var bq = 0; bq <= 50; bq++) { var beta = 0.1 + bq * 0.01; for (var q = 0; q <= 800; q++) { var K = 0.05 * System.Math.Pow(100, q / 800.0); var l = Loss(K, beta); if (l < lF) { lF = l; kF = K; bF = beta; } } }
            var nFr = vc.Sum(x => x.Frames.Count);
            sb.AppendLine(string.Format(Iv, "fits over {0} valid captures ({1} window frames): (A) c {2:0.000} (f(90) {3:0.00}, f(180) {4:0.00}); (B) beta 1/3, K {5:0.000} m^(2/3)/s; info only: free beta {6:0.00} K {7:0.000} (loss {8:0.000} vs {9:0.000})",
                vc.Count, nFr, cA, 1 - cA * G(90), 1 - cA * G(180), kB, bF, kF, lF, lB));
            double sAv = 0, sAd = 0, sBv = 0, sBd = 0, sFv = 0, sFd = 0;
            foreach (var x in caps)
            {
                var g = G(x.Theta); var omc = 2 * g;
                var vt = omc > 1e-6 ? System.Math.Sqrt(2 * A * W / omc) : double.PositiveInfinity;
                var vA = System.Math.Min(System.Math.Max(0, x.Appr * (1 - cA * g)), x.Appr); vA = System.Math.Min(vA, vt); var dA = vA * vA * omc / (2 * A);
                var rw = omc > 1e-6 ? 2 * W / omc : double.PositiveInfinity; var rp = System.Math.Pow(x.Appr / kB, 3); var rs = System.Math.Min(rw, rp);
                var vB = System.Math.Min(x.Appr, kB * System.Math.Pow(rs, 1.0 / 3)); var dB = rs * omc / 2;
                var vF = System.Math.Min(x.Appr, vt); var dF = vF * vF * omc / (2 * A);
                if (x.Valid) { sAv += (x.VMin - vA) * (x.VMin - vA); sAd += (x.Dev - dA) * (x.Dev - dA); sBv += (x.VMin - vB) * (x.VMin - vB); sBd += (x.Dev - dB) * (x.Dev - dB); sFv += (x.VMin - vF) * (x.VMin - vF); sFd += (x.Dev - dF) * (x.Dev - dF); }
                sb.AppendLine(string.Format(Iv, "{0,-18} {1} {2:0.00}s {3} | window {4:0.00}-{5:0.00}s (peak {6:0} deg/s) theta {7:0.0} | approach {8:0.00} departure {9:0.00} | min in window {10:0.00} (frame {11:0.00}) = {12:0.00} of approach at {13:0.00}s; whole clip {14:0.00} at {15:0.00}s | dev {16:0.000} {17} | A: v {18:0.00} dev {19:0.000} | B: v {20:0.00} dev {21:0.000} r {22:0.00} | F2: v {23:0.00} dev {24:0.000}",
                    x.Name, x.Set, x.Len, x.Valid ? "valid" : "INVALID (" + x.Why + ")", x.W0, x.W1, x.Peak, x.Theta, x.Appr, x.Dep, x.VMin, x.VMinRaw, x.Appr > 0 ? x.VMin / x.Appr : 0, x.TMin, x.VMinClip, x.TMinClip,
                    x.Dev, x.Side, vA, dA, vB, dB, rs, vF, dF));
            }
            var nv = System.Math.Max(1, vc.Count);
            double R(double s2) => System.Math.Sqrt(s2 / nv);
            var aV = R(sAv) < R(sBv); var aD = R(sAd) < R(sBd);
            var verdict = aV && aD ? "A wins both" : !aV && !aD ? "B wins both" : "SPLIT (A " + (aV ? "speed" : "deviation") + ", B " + (aV ? "deviation" : "speed") + "): F2 stays";
            sb.AppendLine(string.Format(Iv, "in-sample RMS (info) over {0} valid: min speed A {1:0.000} B {2:0.000} (F2 {3:0.000}) m/s; deviation A {4:0.000} B {5:0.000} (F2 {6:0.000}) m -> {7}",
                vc.Count, R(sAv), R(sBv), R(sFv), R(sAd), R(sBd), R(sFd), verdict));
            // leave-one-out (ruled 2026-12-02 after run B's launch): each valid capture predicted by c and K fitted on the others; the decision
            // is taken on these held-out residuals
            (double VA, double DA, double VB, double DB) Pred(Cap x, double c, double K)
            {
                var g = G(x.Theta); var omc = 2 * g;
                var vt = omc > 1e-6 ? System.Math.Sqrt(2 * A * W / omc) : double.PositiveInfinity;
                var va = System.Math.Min(System.Math.Min(System.Math.Max(0, x.Appr * (1 - c * g)), x.Appr), vt);
                var rw = omc > 1e-6 ? 2 * W / omc : double.PositiveInfinity; var rs = System.Math.Min(rw, System.Math.Pow(x.Appr / K, 3));
                return (va, va * va * omc / (2 * A), System.Math.Min(x.Appr, K * System.Math.Pow(rs, 1.0 / 3)), rs * omc / 2);
            }
            double lAv = 0, lAd = 0, lBv = 0, lBd = 0;
            foreach (var x in vc)
            {
                var rest = vc.Where(y => y != x).ToList();
                var c1 = FitC(rest); var k1 = FitK(rest);
                var (va, da, vb, db) = Pred(x, c1, k1);
                lAv += (x.VMin - va) * (x.VMin - va); lAd += (x.Dev - da) * (x.Dev - da); lBv += (x.VMin - vb) * (x.VMin - vb); lBd += (x.Dev - db) * (x.Dev - db);
                sb.AppendLine(string.Format(Iv, "held out {0,-18}: c {1:0.000} K {2:0.000} | measured min {3:0.00} dev {4:0.000} | A: v {5:0.00} (res {6:+0.00;-0.00}) dev {7:0.000} (res {8:+0.000;-0.000}) | B: v {9:0.00} (res {10:+0.00;-0.00}) dev {11:0.000} (res {12:+0.000;-0.000})",
                    x.Name, c1, k1, x.VMin, x.Dev, va, x.VMin - va, da, x.Dev - da, vb, x.VMin - vb, db, x.Dev - db));
            }
            var hAV = R(lAv) < R(lBv); var hAD = R(lAd) < R(lBd);
            var hVerdict = vc.Count < 3 ? "too few valid captures" : hAV && hAD ? "A wins both" : !hAV && !hAD ? "B wins both" : "SPLIT (A " + (hAV ? "speed" : "deviation") + ", B " + (hAV ? "deviation" : "speed") + "): F2 stays";
            sb.AppendLine(string.Format(Iv, "HELD-OUT RMS over {0} valid (the decision): min speed A {1:0.000} B {2:0.000} m/s; deviation A {3:0.000} B {4:0.000} m -> {5}",
                vc.Count, R(lAv), R(lBv), R(lAd), R(lBd), hVerdict));
            // the per-frame window data (offline re-fits)
            var fr = new StringBuilder();
            foreach (var x in caps) foreach (var (v, kk) in x.Frames) fr.AppendLine(string.Format(Iv, "{0} {1} {2:0.000} {3:0.0000} {4:0.000} {5:0.000} {6:0.0000} {7}", x.Name, x.Valid ? 1 : 0, x.Appr, v, kk, x.Theta, x.Dev, x.VMin));
            var fdir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results")); Directory.CreateDirectory(fdir);
            File.WriteAllText(Path.Combine(fdir, "turn_capture_frames.txt"), fr.ToString());
            sb.AppendLine("caveat: the captures walk (approach 1.3-1.5 m/s); the fight's movers jog up to 3.2 m/s: any fit here is extrapolated to the jog (captured jogging turns queued, licence first).");
            Time.captureDeltaTime = keep;
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results")); Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "turn_capture_probe.txt"), sb.ToString());
            Debug.Log("TurnCaptureProbe done");
        }
    }
}
#endif
