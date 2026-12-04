using System.Collections.Generic;
using UnityEngine;

namespace SecondFace.Game.People
{
    /// <summary>
    /// Whether the Animator wrote a body's bones this frame: the one per-body signal every pass that corrects the Animator's pose after
    /// its pass reads (L3, L4, ruled 2026-12-04): the sit's turn (SeatTurn), the fight clip's turn onto its actor (Fighter), the foot
    /// plant, the get-up's blend (Ragdoll), the gaze, the hands (HandPose), the arms' clearance and the fighter's own feet, springs and
    /// hands. An Animator that culls its transforms' update (any culling mode but AlwaysAnimate) writes none while none of its body's
    /// renderers is visible; then the bones keep the pose last drawn, and a pass that corrects the pose corrects its own last correction
    /// again (the townsfolk's hips climbed 0.15 m a frame under the foot plant's sink, r57). Computed once a frame, at its first read,
    /// which is after the Animator's pass (every reader is a LateUpdate): read at a script's Update it missed a culling mode or a
    /// renderer changed later in the frame (26 of T57's 30 disagreements). An Animator switched off (a ragdoll's fall) writes nothing
    /// and none of these passes runs on its bones.
    /// </summary>
    public static class Drawn
    {
        private struct Entry { public int Frame; public bool Written, Culled, Again; }
        private static readonly Dictionary<Animator, Entry> Of = new();
        private static readonly List<Renderer> Shown = new();
        private static readonly List<Animator> Gone = new();
        private static int _swept = -1;

        /// <summary>Whether <paramref name="a"/> wrote its bones this frame (false for none, or one switched off).</summary>
        public static bool Written(Animator a) => Read(a).Written;

        /// <summary>Whether this is the first frame written after the Animator culled its update (switched on, its body out of sight): every
        /// eased state of a pass starts at its target on it (nothing was seen in between). Not after it was switched off (a ragdoll's fall and
        /// the get-up's own blend are their own transition).</summary>
        public static bool Again(Animator a) => Read(a).Again;

        private static Entry Read(Animator a)
        {
            if (a == null) return default;
            var f = Time.frameCount;
            var had = Of.TryGetValue(a, out var e);
            if (had && e.Frame == f) return e;
            var written = a.isActiveAndEnabled;
            if (written && a.cullingMode != AnimatorCullingMode.AlwaysAnimate)
            {
                written = false;
                a.GetComponentsInChildren(false, Shown);
                foreach (var r in Shown) if (r != null && r.isVisible) { written = true; break; }
                Shown.Clear();
            }
            // (again: written now, and the last frame read was culled)
            var again = written && had && e.Culled;
            e = new Entry { Frame = f, Written = written, Culled = !written && a.isActiveAndEnabled, Again = again };
            Of[a] = e;
            Sweep(f);
            return e;
        }

        /// <summary>Bodies destroyed are let go of now and then.</summary>
        private static void Sweep(int f)
        {
            if (f - _swept < 600) return;
            _swept = f;
            foreach (var k in Of.Keys) if (k == null) Gone.Add(k);
            foreach (var k in Gone) Of.Remove(k);
            Gone.Clear();
        }

        // TEMP r58 (L4): each pass's cost per run and its frames skipped, logged every 600 frames (TRACE58S)
        public static readonly SortedDictionary<string, (long Runs, long Skips, long Ticks)> T58Cost = new();
        private static int _t58Logged = -1;
        public readonly struct T58Scope : System.IDisposable
        {
            private readonly string _pass; private readonly long _t0;
            public T58Scope(string pass) { _pass = pass; _t0 = System.Diagnostics.Stopwatch.GetTimestamp(); }
            public void Dispose()
            {
                if (_pass == null) return;
                T58Cost.TryGetValue(_pass, out var c);
                T58Cost[_pass] = (c.Runs + 1, c.Skips, c.Ticks + System.Diagnostics.Stopwatch.GetTimestamp() - _t0);
                T58Log();
            }
        }
        public static void T58Add(string pass, long runs, long ticks)
        {
            T58Cost.TryGetValue(pass, out var c);
            T58Cost[pass] = (c.Runs + runs, c.Skips, c.Ticks + ticks);
            T58Log();
        }
        public static void T58Skip(string pass)
        {
            T58Cost.TryGetValue(pass, out var c);
            T58Cost[pass] = (c.Runs, c.Skips + 1, c.Ticks);
            T58Log();
        }
        private static void T58Log()
        {
            var f = Time.frameCount;
            if (f - _t58Logged < 600) return;
            _t58Logged = f;
            var sb = new System.Text.StringBuilder($"TRACE58S: f{f}");
            foreach (var kv in T58Cost)
            {
                var ms = kv.Value.Ticks * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                sb.Append($" | {kv.Key} runs {kv.Value.Runs} skips {kv.Value.Skips} ms {ms:0.000} per run {(kv.Value.Runs > 0 ? ms / kv.Value.Runs : 0):0.00000}");
            }
            Debug.Log(sb.ToString());
        }
    }
}
