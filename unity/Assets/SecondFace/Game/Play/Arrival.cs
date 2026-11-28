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

        /// <summary>The fastest a body <paramref name="left"/> metres from its spot may go: no faster than <paramref name="top"/>, slow
        /// enough to stop there at <see cref="Deceleration"/> (sqrt(2 a d)), and no further in a frame of the last frame's time
        /// <paramref name="dt"/> than what is left (it never steps past the spot while the frames hold their length).</summary>
        public static float Top(float top, float left, float dt)
        {
            left = Mathf.Max(0f, left);
            return Mathf.Min(top, Mathf.Min(Mathf.Sqrt(2f * Deceleration * left), left / Mathf.Max(1e-4f, dt)));
        }

        /// <summary>The speed a body's legs are given while it stops (the locomotion's Speed is eased over <paramref name="damp"/>
        /// seconds behind it): the profile's speed that far ahead, so the eased legs come to a stand with the body rather than
        /// <paramref name="damp"/> after it; while it is not braking, its own speed <paramref name="speed"/>.</summary>
        public static float Legs(float speed, float left, float damp) =>
            Mathf.Min(speed, Mathf.Sqrt(2f * Deceleration * Mathf.Max(0f, left - speed * damp)));
    }
}
