using SecondFace.Core.State;
using UnityEngine;

namespace SecondFace.Game.World
{
    /// <summary>
    /// The world clock (BUILD_PLAN §6.A.6): game minutes since the start of day 1, advanced by real time while the player
    /// is out in the world (a day in 72 real minutes of walking, the measure open-world RPGs have settled on: slow enough
    /// that a street does not change its people while one crosses it; travel, work and rest move it in jumps). It stands while a
    /// page, a talk, a trade or a fight is on (<see cref="Held"/>). Nothing in the world waits on it with a deadline
    /// (CLAUDE.md §2): it drives the light, the weather and who is where.
    /// </summary>
    public sealed class TimeService : MonoBehaviour
    {
        /// <summary>Game minutes per real second (a third: a day in 72 minutes).</summary>
        public float MinutesPerSecond = 1f / 3f;
        public double Minutes = Clock.StartMinutes;
        /// <summary>Stopped by whoever has set its hour: the stage before a game begins, photo mode, captures, tests.</summary>
        public bool Paused;
        /// <summary>Held by the walk while the player is in the middle of something (set every frame by the walkabout).</summary>
        public bool Held;
        /// <summary>The save's seed for the weather (the same day in the same save has the same sky).</summary>
        public int Seed;

        public double Hour => Clock.HourOf(Minutes);
        public int Day => Clock.DayOf(Minutes);

        /// <summary>Sets the clock to an hour of the current day (tests, captures, rest until).</summary>
        public void SetHour(double hour) => Minutes = (Day - 1) * 1440.0 + hour * 60.0;

        private void Update()
        {
            if (!Paused && !Held) Minutes += Time.deltaTime * MinutesPerSecond;
        }
    }
}
