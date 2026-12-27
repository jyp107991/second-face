using System;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Scene;

namespace SecondFace.Core.Npc
{
    /// <summary>A body that can stand in for a person: its id, sex, age and trade (the cast, P4.1).</summary>
    public sealed class CastBody
    {
        public string Id;
        public bool Male;
        public double Age;
        public string Role;
    }

    /// <summary>
    /// The people's days in the world (P6.2; port of game.ts updateSchedules): whose routine applies (the placement's
    /// own, else the person's), the entry in force at an hour, whether it keeps them out of sight (away, or asleep at
    /// home), and which of the cast's bodies each person of a place wears (the same sex, the nearest age, each body once
    /// while there are bodies left).
    /// </summary>
    public static class Routine
    {
        public static List<ScheduleEntry> Of(NpcPlacement placement, NpcDef def) =>
            placement?.Schedule ?? def?.Schedule;

        private static readonly ScheduleEntry Gone = new ScheduleEntry { From = 0, To = 24, Activity = "away" };

        /// <summary>The entry in force at an hour (null: the person stays where they were placed). The dead of the game being played
        /// (<see cref="Extras.Playing"/>) keep no hours and are none of the place's people, the unnamed as the named: an unnamed one killed in a
        /// fight went on with their day when it had ended, a lying body drawn along to its post, where it stood in the next fight's ways
        /// unseen, and stood up alive once the player had been away. (Who fell in a fight lies where they fell: the game's LyingDead.)</summary>
        public static ScheduleEntry Now(NpcPlacement placement, NpcDef def, double hour)
        {
            var g = Extras.Playing?.Invoke();
            if (g != null && Deaths.Is(g, def?.Id)) return Gone;
            var day = Of(placement, def); var e = Schedule.At(day, hour % 24);
            // (whoever the place still has a word to speak through stays up for it)
            return g != null && e?.Activity == "sleep" && KeptUp.Is(def?.Id, g) ? KeptUp.Before(day, e) ?? e : e;
        }

        /// <summary>Out of sight: away from the place, or asleep (gone in to bed once at home).</summary>
        public static bool Hidden(ScheduleEntry e) => e != null && (e.Activity == "away" || e.Activity == "sleep");

        /// <summary>When someone out of sight now is about again (an hour of the day; null: they are about now, or never on such a day).</summary>
        public static double? Back(NpcPlacement placement, NpcDef def, double hour)
        {
            hour %= 24;
            if (!Hidden(Now(placement, def, hour)) || Of(placement, def) is not { } day) return null;
            // (the hours at which anything of theirs begins or ends, from now on round the clock)
            return day.SelectMany(e => new[] { e.From % 24, e.To % 24 }).Where(h => !Hidden(Now(placement, def, h)))
                .OrderBy(h => (h - hour + 24) % 24).Select(h => (double?)h).FirstOrDefault();
        }

        /// <summary>A person's sex from their look: a beard says a man; else the frame (broad a man, narrow a woman, as the
        /// web game's figures had it).</summary>
        public static bool Male(LookDef look)
        {
            var beard = look?.Over?["facialHair"]?.ToString();
            if (!string.IsNullOrEmpty(beard) && beard != "none") return true;
            return look?.Frame == "broad";
        }

        /// <summary>Gives each person a body: the same sex and the nearest age, each body once while any of that sex are
        /// left (then again, the nearest age). People are taken in the order given; ties by role.</summary>
        public static Dictionary<string, string> Assign(IList<(string Id, bool Male, double Age, string Role)> people, IList<CastBody> bodies)
        {
            var out_ = new Dictionary<string, string>();
            var used = new HashSet<string>();
            foreach (var p in people)
            {
                var same = bodies.Where(b => b.Male == p.Male).ToList();
                if (same.Count == 0) same = bodies.ToList();
                if (same.Count == 0) break;
                var free = same.Where(b => !used.Contains(b.Id)).ToList();
                var pool = free.Count > 0 ? free : same;
                var best = pool.OrderBy(b => Math.Abs(b.Age - p.Age) + (b.Role == p.Role ? -5 : 0)).ThenBy(b => b.Id, StringComparer.Ordinal).First();
                used.Add(best.Id);
                out_[p.Id] = best.Id;
            }
            return out_;
        }
    }
}
