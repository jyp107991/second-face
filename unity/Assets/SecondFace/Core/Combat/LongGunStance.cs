using System;

namespace SecondFace.Core.Combat
{
    /// <summary>
    /// How far a body stands turned behind a long gun, over and above what its clips give it (degrees about up, + clockwise from above;
    /// docs/qa/motion_calibration.md §11). The long gun's clips share one frame, built on the line between the actor's wrists; the game
    /// lays the gun from the main shoulder's pocket to the supporting PALM, and on that line the actor stood further round. The turn is put
    /// on the finished pose at run time (Fighter.TurnOntoTheActor), over the standing feet, in the states he plays on the ready's feet
    /// (<see cref="OnTheReadysFeet"/>). The slips, ducks, throws, cover and get-ups are the other weapons' clips too and stay as they are: the turn
    /// and the hips' loss are the ready clip's own, and laid on a kneel, bent well forward, they carried the gun over the thighs and the feet
    /// another way (docs/qa/picks/rifle13.txt). Between the two the turn comes and goes at the actor's own rate (<see cref="BackToReady"/>).
    /// </summary>
    public static class LongGunStance
    {
        /// <summary>The ready: 5.626, the clip's actor (CMU 79_96) onto the palm line, and 5.236: he is the
        /// squarest of the shooters measured, so the game's ready stands halfway from his median to the shooters' (hips 17.7, chest
        /// 10.9; hips and chest together: the twist between them is his own).</summary>
        public const double Ready = 10.862;
        /// <summary>Whether the ready is turned so. Not yet: in its trial (docs/qa/picks/rifle13.txt, Q2) it mended the ready and
        /// broke five readings in three women's crouch behind a long gun, whose feet are not steady yet. It comes with the crouch's feet; until then
        /// the ready is the clip's own, and only the aim's hips are turned.</summary>
        public static bool ReadyTurned = false;   // TEMP rifle pick 17: a switch
        /// <summary>The aim's hips, on the line from the pocket to the supporting palm (deg about up; ruled 2026-12-22): the middle of the three men
        /// measured there (38.60, 41.28, 50.19: each one's median; the clip's own actor is the first and the squarest). Every body comes to it from its
        /// own hips in the clip as this set has them baked, over the feet they have; the chest stays.</summary>
        public const double AimHipsAt = 41.28;
        /// <summary>What a body's hips turn in the aim to stand at <see cref="AimHipsAt"/>: <paramref name="own"/>, its hip joints' line in the aim's
        /// clip, the median over the loop (deg about up, + clockwise from above, the root's frame); the body itself is turned away by the blade.</summary>
        public static double HipsInTheAim(double own, bool female) => AimHipsAt - (own - AimBlades.Of("rifle_aim", female));
        /// <summary>The hip joints' line, lost between the actor and the body (the chest loses nothing and is held): where the skeleton's
        /// thighs hang from the spine (64 of the 79 bodies) the spine's bend and twist carry them; where they hang from the pelvis, hardly.</summary>
        public const double ReadyHipsOnSpine = 2.09, ReadyHipsOnPelvis = 0.43;

        /// <summary>Walking off and stopping: the hips and the trunk come round over two steps (s), while the legs go with the layer. The actor of
        /// 100STYLE's Swat turns his hips 20-21 degrees as he starts out of the ready at 47 and 65 deg/s at most, and stops at 35; the layer's own
        /// fade would turn ours 17.7 at 106 and 76. His stride, two steps, is 1.13 s: 24 deg/s.</summary>
        public const double TwoSteps = 1.13;

        /// <summary>Off: the clips as they are (what measures a clip's own line, AimBladeTableTests, sets it for as long as it measures).</summary>
        public static bool Off;
        /// <summary>Whether a body stands behind these arms so.</summary>
        public static bool Holds(Arms arms) => arms == Arms.Rifle && !Off;

        /// <summary>The states the clips' actor plays without moving his feet from the ready's places: ready, raise, aim, lower, reload, hands up,
        /// the long gun's two front hits. In his take he turns his hips 27.6 degrees over feet that stay within 1.1 cm, so the turn is laid
        /// over the feet as the clip has them; turned with the pose, they moved 3.6-4.3 cm more between the ready and the aim and stepped in
        /// the raise (the more bent knee 20 degrees up). In every other state (a kneel, a throw, a slip, a duck, a get-up) the feet are 5-36 cm
        /// away, stepped to. (The game's own ankles in the aim stand up to 3.4 cm off the ready's on the bodies
        /// whose thighs hang from the spine, 1.5 on the others: main's, untouched here.)</summary>
        public static bool OnTheReadysFeet(MotionState s) => s != null && (s.Gate == "ready" || s.Gate == "aim" || s.Gate == "reload" || s.Gate == "yield" || HitRise(s) > 0.0);

        /// <summary>How long a long gun's front hits take to their peak (s; the clips' own record, layer_hit.t_pk); 0: another state.</summary>
        public static double HitRise(MotionState s) => s?.Name == "hit_front_long" ? 0.19 : s?.Name == "hit_head_long" ? 0.13 : 0.0;
        /// <summary>The clips' actor bringing his hips back to the ready (rifle_lower_cmu on the body), at most (deg/s).</summary>
        public const double BackToReady = 54.0;
        /// <summary>A hit's fade (s) with the hips <paramref name="gap"/> degrees off its start: at the actor's own rate back to the ready, never
        /// longer than the flinch takes to its peak (it is whole there), never shorter than the state's own. (The throw's end stands 9.7-12.2
        /// off: in 0.06 s the hips swung 154-193 deg/s.)</summary>
        public static double HitFade(MotionState s, double gap) => Math.Max(s.Fade, Math.Min(HitRise(s), Math.Abs(gap) / BackToReady));

        private static double Smooth(double x) { x = Math.Max(0.0, Math.Min(1.0, x)); return x * x * (3.0 - 2.0 * x); }
        /// <summary>How far a long gun has come from the aim's line to the ready's at the normalized time <paramref name="t"/> of the lowering, as its actor
        /// brings it down (rifle_lower_cmu, 2.067 s: still on the target until 0.7 s, a sixth of the way at 0.8, half at 0.9). He lets it fall ten degrees past
        /// the ready and catches it; ours comes to rest there, by 1.1 s.</summary>
        public static double Fall(double t) => Smooth((t * 2.067 - 0.7) / 0.4);
        /// <summary>How far a long gun has come from the ready's line to the aim's at the normalized time <paramref name="t"/> of the raise's clip, as its actor brings it up (rifle_raise_cmu, 2.67 s: from where the raise
        /// sets in, at 0.42 of it, his gun waits a moment, turns onto the target with his shoulders and is there at the clip's cut).</summary>
        public static double Rise(double t) => Smooth((t - 0.47) / 0.48);
        private static double Through(MotionState s, double t) => Smooth((t - s.From) / Math.Max(1e-6, s.Cut - s.From));

        /// <summary>The turn and the hip line's in a state at its normalized time <paramref name="t"/>: the aim's in the aim, the ready's in the
        /// other states on the ready's feet, eased from the one to the other over the raise and the lower as they are played; none in any other
        /// state. <paramref name="come"/>: the share of the ready's turn that has come (0 until both feet stand on its places: Fighter.TurnAfterTheFeet).
        /// <paramref name="aimHips"/>: this body's own turn of the hips in the aim (<see cref="HipsInTheAim"/>).</summary>
        public static void Of(MotionState s, bool female, bool thighsOnSpine, double aimHips, double t, out double yaw, out double hips, double come = 1.0)
        {
            yaw = hips = 0.0;
            if (!OnTheReadysFeet(s)) return;
            var ready = s.Name == "rifle_aim" ? 0.0 : s.Name == "rifle_raise" ? 1.0 - Through(s, t) : s.Name == "rifle_lower" ? Through(s, t) : 1.0;
            yaw = ReadyTurned ? Ready * ready * come : 0.0;
            hips = aimHips + ((!ReadyTurned ? 0.0 : come * (thighsOnSpine ? ReadyHipsOnSpine : ReadyHipsOnPelvis)) - aimHips) * ready;
        }
    }
}
