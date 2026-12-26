using System;

namespace SecondFace.Core.Combat
{
    /// <summary>How a long gun's own heavy hits from the front are entered (hit_front_long, hit_head_long).</summary>
    public static class LongGunStance
    {
        /// <summary>How long a long gun's front hits take to their peak (s; the clips' own record, layer_hit.t_pk); 0: another state.</summary>
        public static double HitRise(MotionState s) => s?.Name == "hit_front_long" ? 0.19 : s?.Name == "hit_head_long" ? 0.13 : 0.0;
        /// <summary>The clips' actor bringing his hips back to the ready (rifle_lower_cmu on the body), at most (deg/s).</summary>
        public const double BackToReady = 54.0;
        /// <summary>A hit's fade (s) with the hips <paramref name="gap"/> degrees off its start: at the actor's own rate back to the ready, never
        /// longer than the flinch takes to its peak (it is whole there), never shorter than the state's own. (The common throw's end stands 9.7-12.2
        /// off on a man: in 0.06 s the hips swung 154-193 deg/s.)</summary>
        public static double HitFade(MotionState s, double gap) => Math.Max(s.Fade, Math.Min(HitRise(s), Math.Abs(gap) / BackToReady));
    }
}
