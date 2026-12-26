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
        private struct Entry { public int Frame; public bool Written, Culled, Again; public int Wrote; }   // (Wrote: the last frame it wrote in while time ran, one on)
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

        /// <summary>The last frame in which <paramref name="a"/> wrote its bones and time ran; -1: in none (<see cref="Standstill"/>).</summary>
        public static int WroteAt(Animator a) => a != null && Of.TryGetValue(a, out var e) ? e.Wrote - 1 : -1;

        /// <summary>The pose <paramref name="a"/> wrote this frame is none (a bone at no number): from here on in the frame it counts as one it
        /// wrote nothing in, so every pass that asks leaves the body be, and the next frame's eased states start at their targets.</summary>
        public static void Lost(Animator a)
        {
            if (a == null) return;
            Read(a);
            Of[a] = new Entry { Frame = Time.frameCount, Culled = true };   // (and none of its poses to keep: Wrote)
        }

        private static Entry Read(Animator a)
        {
            if (a == null) return default;
            var f = Time.frameCount;
            var had = Of.TryGetValue(a, out var e);
            if (had && e.Frame == f) return e;
            // (no time passes: nothing written, nothing corrected, and what it was before stands for when time runs on)
            if (Standstill.Holds(a)) { e.Frame = f; e.Written = e.Again = false; Of[a] = e; return e; }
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
            e = new Entry { Frame = f, Written = written, Culled = !written && a.isActiveAndEnabled, Again = again, Wrote = written && Time.deltaTime > 0f ? f + 1 : e.Wrote };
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
    }
}
