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
        /// <summary>The aim's hips, on the line from the pocket to the supporting palm (deg about up; ruled 2026-12-22): the middle of the three men
        /// measured there (38.60, 41.28, 50.19: each one's median; the clip's own actor is the first and the squarest). Every body comes to it from its
        /// own hips in the clip as this set has them baked, over the feet they have; the chest stays.</summary>
        public const double AimHipsAt = 41.28;
        /// <summary>TEMP (picks): the aim's hips brought there.</summary>
        public static bool HipsOfTheMen;
        /// <summary>What a body's hips turn in the aim to stand at <see cref="AimHipsAt"/>: <paramref name="own"/>, its hip joints' line in the aim's
        /// clip, the median over the loop (deg about up, + clockwise from above, the root's frame); the body itself is turned away by the blade.</summary>
        public static double HipsInTheAim(double own, bool female) => AimHipsAt - (own - AimBlades.Of("rifle_aim", female));
        /// <summary>The hip joints' line, lost between the actor and the body (the chest loses nothing and is held): where the skeleton's
        /// thighs hang from the spine (64 of the 79 bodies) the spine's bend and twist carry them; where they hang from the pelvis, hardly.</summary>
        public const double ReadyHipsOnSpine = 2.09, ReadyHipsOnPelvis = 0.43, AimHipsOnSpine = -7.54, AimHipsOnPelvis = 0.06;

        /// <summary>Walking off and stopping: the hips and the trunk come round over two steps (s), while the legs go with the layer. The actor of
        /// 100STYLE's Swat turns his hips 20-21 degrees as he starts out of the ready at 47 and 65 deg/s at most, and stops at 35; the layer's own
        /// fade would turn ours 17.7 at 106 and 76. His stride, two steps, is 1.13 s: 24 deg/s.</summary>
        public const double TwoSteps = 1.13;

        /// <summary>Off: the clips as they are (what measures a clip's own line, AimBladeTableTests, sets it for as long as it measures).</summary>
        public static bool Off;
        /// <summary>TEMP (picks): the aim left as its clip has it, the rest turned (pick 7: on, the aim's turn waits).</summary>
        public static bool AimAsClip = true;
        /// <summary>TEMP (picks): the ready hold as main places it (pick 7: on, but in arm F). And the turn's cost, timed.</summary>
        public static bool NoStandOff = true;
        public static long Ticks, Calls;

        /// <summary>TEMP (pick 8): the family without the ready's turn: the hold on the clip's shoulders, the long gun's own hits and their entry.</summary>
        public static bool NoTurn = true;
        /// <summary>TEMP (pick 13): the turn laid on every state's clip too, as pick 12 had it; false: only where the body stands on the ready's feet
        /// (<see cref="OnTheReadysFeet"/>), over them, and it comes and goes at the actor's own rate (<see cref="BackToReady"/>).</summary>
        public static bool TurnsEveryState = true;
        public static bool Holds(Arms arms) => arms == Arms.Rifle && !Off && (!NoTurn || HipsOfTheMen);

        /// <summary>The states the clips' actor plays without moving his feet from the ready's places: ready, raise, aim, lower, reload, hands up,
        /// the long gun's two front hits. In his take he turns his hips 27.6 degrees over feet that stay within 1.1 cm, so the turn is laid
        /// over the feet as the clip has them; turned with the pose, they moved 3.6-4.3 cm more between the ready and the aim and stepped in
        /// the raise (the more bent knee 20 degrees up). In every other state (a kneel, a throw, a slip, a duck, a get-up) the feet are 5-36 cm
        /// away, stepped to, and turn with the whole body. (The game's own ankles in the aim stand up to 3.4 cm off the ready's on the bodies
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
        /// <summary>TEMP (pick 8, arm T): the ready's turn unwound over the raise as the clips' actor brings his own hips round, not on a plain ease.</summary>
        public static bool ActorsUnwinding;
        /// <summary>The actor's hips in the raise (CMU 79_96, from the state's start to its cut, even steps): the share of their way done. He holds the
        /// ready's hips through the first quarter and comes round over the rest.</summary>
        private static readonly double[] HisWay =
        {
            0, 0.001, 0.001, 0.001, 0.001, 0.001, 0.001, 0.001, 0.001, 0.001, 0.001, 0.016, 0.033, 0.058,
            0.088, 0.118, 0.151, 0.186, 0.226, 0.272, 0.323, 0.371, 0.422, 0.464, 0.504, 0.546, 0.588, 0.626,
            0.665, 0.712, 0.753, 0.789, 0.827, 0.865, 0.898, 0.926, 0.949, 0.969, 0.983, 0.992, 1
        };
        private static double Unwound(MotionState s, double t)
        {
            if (!ActorsUnwinding) return Through(s, t);
            var x = Math.Max(0.0, Math.Min(1.0, (t - s.From) / Math.Max(1e-6, s.Cut - s.From))) * (HisWay.Length - 1); var i = Math.Min((int)x, HisWay.Length - 2);
            return HisWay[i] + (HisWay[i + 1] - HisWay[i]) * (x - i);
        }
        private static double Through(MotionState s, double t) => Smooth((t - s.From) / Math.Max(1e-6, s.Cut - s.From));

        /// <summary>The turn and the hip line's in a state at its normalized time <paramref name="t"/>: the aim's in the aim, the ready's in
        /// every other, eased from the one to the other over the raise and the lower as they are played; a get-up starts on the pose the
        /// body lies in (none) and comes to the ready's as it stands; a body lying prone has none. <paramref name="feet"/>: how much of the turn the feet take with the
        /// body (<see cref="OnTheReadysFeet"/>). <paramref name="aimHips"/>: this body's own turn of the hips in the aim (<see cref="HipsInTheAim"/>).</summary>
        public static void Of(MotionState s, bool female, bool thighsOnSpine, double aimHips, double t, out double yaw, out double hips, out double feet)
        {
            yaw = hips = feet = 0.0;
            if (s == null) return;
            // (the turn and the hips' loss are the ready clip's own, measured on it. Laid on a kneel, bent well forward, the 2.1 degrees of the hips carried the
            // chest and the gun about 1.1 cm across the thighs, and the feet, turned there and not in the ready, had another way to step)
            if (!TurnsEveryState && !OnTheReadysFeet(s)) return;
            var ready = s.Name == "rifle_aim" ? 0.0 : s.Name == "rifle_raise" ? 1.0 - Unwound(s, t) : s.Name == "rifle_lower" ? Through(s, t) : 1.0;
            var up = s.Gate != "rise" ? 1.0 : s.Loop ? 0.0 : Through(s, t);
            var aim = AimOnLine + AimBlades.Of("rifle_aim", female);
            double hr = thighsOnSpine ? ReadyHipsOnSpine : ReadyHipsOnPelvis, ha = thighsOnSpine ? AimHipsOnSpine : AimHipsOnPelvis;
            if (AimAsClip) aim = ha = 0.0;
            if (HipsOfTheMen) ha = aimHips;
            var stand = Ready; if (NoTurn) stand = hr = 0.0;
            yaw = up * (aim + (stand - aim) * ready);
            hips = up * (ha + (hr - ha) * ready);
            feet = OnTheReadysFeet(s) ? 0.0 : yaw;
        }

        /// <summary>The turn on the way a state's clip carries the body (its root's path, <see cref="AppliedSteps"/>): the pose's own, so that the
        /// feet travel the way they point: as far as the feet turn. None for a get-up, whose way is the lying body's.</summary>
        public static double Path(Arms arms, MotionState s) => Holds(arms) && !NoTurn && TurnsEveryState && s != null && s.Gate != "rise" && !OnTheReadysFeet(s) ? Ready : 0.0;
    }
}
