using System.Collections.Generic;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// How a body comes to a stop on a spot (F1, ruled 2026-11-28): at a person's own deceleration, never at the agent's. The
    /// NavMeshAgent slows only within about two of its radii of its destination whatever its speed, so a fight's jog (3.2 m/s)
    /// stopped at 9-14 m/s² in its last 0.4 m, stepped past the spot and back at the editor's 45-100 ms frames, or stopped dead
    /// from 1.6-2.6 m/s in one frame while the legs, eased from its speed, still walked (the fight-move trace, u9, MRC §19.5).
    /// <para>The deceleration is a jog's comfortable stop over two to three of its steps (2.5): preferred running, 2.9 m/s at 172.6
    /// steps a minute (Heiderscheit et al. 2011, Med Sci Sports Exerc 43(2):296-302), so 2.5 steps take 0.87 s and a 3.2 m/s jog
    /// sheds its speed at 3.68 m/s². For scale: a maximal-effort stop from a run takes 0.72 s over 2.89 m (Cesar and Sigward 2015,
    /// Hum Mov Sci 43:138-145), about 11 m/s² from its approach; a walk stops in under two steps (Hase and Stein 1998,
    /// J Neurophysiol 80:255-261), which this deceleration does from 1.4 m/s in 0.38 s, within one.</para>
    /// </summary>
    public static class Arrival
    {
        /// <summary>A jog's step rate (steps a minute; Heiderscheit et al. 2011, preferred running at 2.9 ± 0.5 m/s).</summary>
        public const float JogStepsPerMinute = 172.6f;
        /// <summary>A comfortable stop from a jog, in its steps (two to three).</summary>
        public const float StopSteps = 2.5f;
        /// <summary>The deceleration of a stop (m/s²): the fight's jog shed over <see cref="StopSteps"/> of its steps, 3.68.</summary>
        public static readonly float Deceleration = Walker.JogSpeed / (StopSteps * 60f / JogStepsPerMinute);

        /// <summary>The fastest a body <paramref name="left"/> metres from its spot may go in the next frame's step: no faster than
        /// <paramref name="top"/>; slow enough to stop on the spot at <see cref="Deceleration"/> from here (sqrt(2 a d)); and no further
        /// in a frame of the last frame's time <paramref name="dt"/> than what is left (it never steps past the spot while the frames
        /// hold their length). The command acts on the next step: a fight's move sets it as the agent's velocity, which the agent
        /// applies in its next step (CombatPresenter.Profile). Set as the agent's speed alone it acted two frames late and then at
        /// the agent's acceleration (the bare-agent probe, u19), so the stops ran 0.0-3.3 mm past this profile, and F1's look-ahead
        /// of one frame, from that diagnosis, was short of the lag (MRC §19.6).</summary>
        public static float Top(float top, float left, float dt)
        {
            left = Mathf.Max(0f, left); dt = Mathf.Max(1e-4f, dt);
            return Mathf.Min(top, Mathf.Min(Mathf.Sqrt(2f * Deceleration * left), left / dt));
        }

        /// <summary>
        /// The fastest a body at <paramref name="at"/> on a planned path may go for the corners still ahead (F2, ruled 2026-11-28): slow
        /// enough at each corner that its turn swings no wider than <paramref name="width"/> outside the planned line, braking to that at
        /// <see cref="Deceleration"/>. A body turning at its lateral limit <paramref name="turnAccel"/> rounds a corner at radius
        /// v²/turnAccel and comes out of a turn of angle θ that radius times (1 - cos θ) outside the new line, so at a corner
        /// v = sqrt(turnAccel × width / (1 - cos θ)): a right angle at 6 m/s² within 0.28 m, 1.30 m/s (a walk); 45°, 2.21 m/s; under about 25°
        /// a jog goes straight on (the fight-move trace, u9: a 2.13 m path walked 3.65 m, 1.13 m wide of it, at a jog round a corner).
        /// <para>The agent's 6 m/s² lies within what people turn at: walking turns, about 1.2 m/s² at a 1 m radius and 2.4 at 0.25 m
        /// (Hicheur et al. 2005, Exp Brain Res 162:145-154: V = K R^β, β 0.25, log K 0.04, on a cloverleaf), and running flat curves at
        /// maximal effort, over 10 m/s² on circles of 1-6 m (Chang and Kram 2007, J Exp Biol 210:971-982).</para>
        /// </summary>
        public static float Corners(float top, IReadOnlyList<Vector3> path, Vector3 at, float turnAccel, float width)
        {
            if (path == null || path.Count < 3 || turnAccel <= 0f || width <= 0f) return top;
            return CornersFrom(top, path, Along(path, at, out _), turnAccel, width);
        }

        /// <summary><see cref="Corners"/> for a body <paramref name="along"/> metres along the path on the ground.</summary>
        public static float CornersFrom(float top, IReadOnlyList<Vector3> path, float along, float turnAccel, float width)
        {
            if (path == null || path.Count < 3 || turnAccel <= 0f || width <= 0f) return top;
            float limit = top, run = 0f;
            for (var k = 1; k < path.Count - 1; k++)
            {
                var inn = Flat(path[k]) - Flat(path[k - 1]); var outn = Flat(path[k + 1]) - Flat(path[k]);
                run += inn.magnitude;
                if (run <= along || inn.sqrMagnitude < 1e-8f || outn.sqrMagnitude < 1e-8f) continue;
                var turn = 1f - Vector3.Dot(inn.normalized, outn.normalized);   // 1 - cos θ
                if (turn < 1e-4f) continue;
                var v = Mathf.Sqrt(turnAccel * width / turn);
                limit = Mathf.Min(limit, Mathf.Sqrt(v * v + 2f * Deceleration * (run - along)));
            }
            return limit;
        }

        /// <summary>
        /// The distance a body at <paramref name="at"/> has left to walk on a planned path (ruled 2026-11-28): on the ground, from the
        /// body's nearest point on the path along the path's corners to its end. It is the one definition of a fight move's distance left,
        /// read by the stop's profile (<see cref="Top"/>, <see cref="Legs"/>, through CombatPresenter) and, in its own code, by the fight's
        /// move tests' judge. The agent's remainingDistance is not it: that is the length of the agent's own path in 3D, longer on a slope
        /// and round corners, and with the game braking on it and the judge reading the straight distance to the goal on the ground, 33 of
        /// 72 moves stepped 0.1-4 mm past the profile the judge read in their last half metre (u14).
        /// </summary>
        public static float Left(IReadOnlyList<Vector3> path, Vector3 at)
        {
            if (path == null || path.Count == 0) return 0f;
            if (path.Count == 1) return (Flat(path[0]) - Flat(at)).magnitude;
            var along = Along(path, at, out var total);
            return Mathf.Max(0f, total - along);
        }

        /// <summary>Where a body is along a planned path, on the ground: the distance along it to the path's nearest point to
        /// <paramref name="at"/>; <paramref name="total"/>, the path's own length on the ground.</summary>
        public static float Along(IReadOnlyList<Vector3> path, Vector3 at, out float total)
        {
            float best = float.MaxValue, along = 0f, run = 0f;
            for (var i = 1; i < path.Count; i++)
            {
                var a = Flat(path[i - 1]); var ab = Flat(path[i]) - a; var len = ab.magnitude;
                var t = len > 1e-6f ? Mathf.Clamp01(Vector3.Dot(Flat(at) - a, ab) / (len * len)) : 0f;
                var d = (Flat(at) - (a + ab * t)).sqrMagnitude;
                if (d < best) { best = d; along = run + t * len; }
                run += len;
            }
            total = run;
            return along;
        }

        /// <summary>A planned path's length on the ground.</summary>
        public static float Length(IReadOnlyList<Vector3> path)
        {
            var run = 0f;
            if (path != null) for (var i = 1; i < path.Count; i++) run += (Flat(path[i]) - Flat(path[i - 1])).magnitude;
            return run;
        }

        private static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

        /// <summary>The speed a body's legs are given while it stops (the locomotion's Speed is eased over <paramref name="damp"/>
        /// seconds behind it): the profile's speed that far ahead, so the eased legs come to a stand with the body rather than
        /// <paramref name="damp"/> after it; while it is not braking, its own speed <paramref name="speed"/>.</summary>
        public static float Legs(float speed, float left, float damp) =>
            Mathf.Min(speed, Mathf.Sqrt(2f * Deceleration * Mathf.Max(0f, left - speed * damp)));
    }
}
