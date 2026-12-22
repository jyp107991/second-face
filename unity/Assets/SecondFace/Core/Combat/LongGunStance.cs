using System;

namespace SecondFace.Core.Combat
{
    /// <summary>
    /// How far a body stands turned behind a long gun, over and above what its clips give it (degrees about up, + clockwise from above;
    /// docs/qa/motion_calibration.md §11). The long gun's clips share one frame, built on the line between the actor's wrists; the game
    /// lays the gun from the main shoulder's pocket to the supporting PALM, and on that line the actor stood further round. The turn is put
    /// on the finished pose at run time (Fighter.TurnOntoTheActor), in every state played while a long gun is held, because the hits, slips,
    /// ducks, throws, cover and get-ups are the other weapons' clips too: turned in the clips it would turn a pistol's and a club's hand-overs,
    /// and turned in the ready alone it would turn the ready away from every state it hands over to.
    /// </summary>
    public static class LongGunStance
    {
        /// <summary>The ready and every state it hands over to: 5.626, the clip's actor (CMU 79_96) onto the palm line, and 5.236: he is the
        /// squarest of the shooters measured, so the game's ready stands halfway from his median to the shooters' (hips 17.7, chest
        /// 10.9; hips and chest together: the twist between them is his own).</summary>
        public const double Ready = 10.862;
        /// <summary>The aim: his hips and chest over the loop's own frames (4.10-5.80 s of the take) on the palm line he held in them; the
        /// body is turned away by <see cref="AimBlades"/> for the line between the hands, which comes back on top.</summary>
        public const double AimOnLine = 2.735;
        /// <summary>The hip joints' line, lost between the actor and the body (the chest loses nothing and is held): where the skeleton's
        /// thighs hang from the spine (64 of the 79 bodies) the spine's bend and twist carry them; where they hang from the pelvis, hardly.</summary>
        public const double ReadyHipsOnSpine = 2.09, ReadyHipsOnPelvis = 0.43, AimHipsOnSpine = -7.54, AimHipsOnPelvis = 0.06;

        /// <summary>Walking off and stopping: the hips and the trunk come round over two steps (s), while the legs go with the layer. The actor of
        /// 100STYLE's Swat turns his hips 20-21 degrees as he starts out of the ready at 47 and 65 deg/s at most, and stops at 35; the layer's own
        /// fade would turn ours 17.7 at 106 and 76. His stride, two steps, is 1.13 s: 24 deg/s.</summary>
        public const double TwoSteps = 1.13;

        /// <summary>Off: the clips as they are (what measures a clip's own line, AimBladeTableTests, sets it for as long as it measures).</summary>
        public static bool Off;
        /// <summary>TEMP (wip/pick-rifle5, arm C): the aim left as its clip has it, the rest turned.</summary>
        public static bool AimAsClip;
        /// <summary>TEMP (wip/pick-rifle6, arm B): the ready hold as main places it. And the turn's cost, timed.</summary>
        public static bool NoStandOff;
        public static long Ticks, Calls;

        public static bool Holds(Arms arms) => arms == Arms.Rifle && !Off;

        private static double Smooth(double x) { x = Math.Max(0.0, Math.Min(1.0, x)); return x * x * (3.0 - 2.0 * x); }
        private static double Through(MotionState s, double t) => Smooth((t - s.From) / Math.Max(1e-6, s.Cut - s.From));

        /// <summary>The turn and the hip line's in a state at its normalized time <paramref name="t"/>: the aim's in the aim, the ready's in
        /// every other, eased from the one to the other over the raise and the lower as they are played; a get-up starts on the pose the
        /// body lies in (none) and comes to the ready's as it stands; a body lying prone has none.</summary>
        public static void Of(MotionState s, bool female, bool thighsOnSpine, double t, out double yaw, out double hips)
        {
            yaw = hips = 0.0;
            if (s == null) return;
            var ready = s.Name == "rifle_aim" ? 0.0 : s.Name == "rifle_raise" ? 1.0 - Through(s, t) : s.Name == "rifle_lower" ? Through(s, t) : 1.0;
            var up = s.Gate != "rise" ? 1.0 : s.Loop ? 0.0 : Through(s, t);
            var aim = AimOnLine + AimBlades.Of("rifle_aim", female);
            double hr = thighsOnSpine ? ReadyHipsOnSpine : ReadyHipsOnPelvis, ha = thighsOnSpine ? AimHipsOnSpine : AimHipsOnPelvis;
            if (AimAsClip) aim = ha = 0.0;
            yaw = up * (aim + (Ready - aim) * ready);
            hips = up * (ha + (hr - ha) * ready);
        }

        /// <summary>The turn on the way a state's clip carries the body (its root's path, <see cref="AppliedSteps"/>): the pose's own, so that the
        /// feet travel the way they point. None for a get-up, whose way is the lying body's.</summary>
        public static double Path(Arms arms, MotionState s) => Holds(arms) && s != null && s.Gate != "rise" ? Ready : 0.0;
    }
}
