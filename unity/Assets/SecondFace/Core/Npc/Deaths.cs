using System;
using System.Collections.Generic;
using SecondFace.Core.State;

namespace SecondFace.Core.Npc
{
    /// <summary>The dead. A person of the content may stand at several posts as the story goes (<c>npc_sg_01</c>, and
    /// <c>npc_sg_01_a3</c> later), and its conditions ask for either (<c>{ "dead": id }</c>): someone who falls is dead by their own
    /// name and by the post they fell at, which a condition may give with its map (<c>signalhill/npc_sg_01</c>).</summary>
    public static class Deaths
    {
        public static void Fell(GameState g, string person, string post = null, string map = null)
        {
            foreach (var s in Of(g, person, post, map)) s.Dead = true;
        }

        /// <summary>Beaten and alive: gave up, was let go in a parley, or got away from a fight that was lost. No fight with them starts
        /// by itself again, and the story takes them for out of it (<c>{ "out": id }</c>), at the post they stood at as well.</summary>
        public static void Yielded(GameState g, string person, string post = null, string map = null)
        {
            foreach (var s in Of(g, person, post, map)) if (s.Dead != true) s.Yielded = true;
        }

        /// <summary>They gave up at this post and the story has not turned them since. (By the person alone where the post is not known: a
        /// save made before posts were kept.)</summary>
        public static bool HasYielded(GameState g, string person, string post = null, string map = null) =>
            g.Npcs.TryGetValue(Post(person, post, map), out var s) ? s.Yielded == true : string.IsNullOrEmpty(map) && person != null && g.Npcs.TryGetValue(person, out s) && s.Yielded == true;

        /// <summary>The story turns them on the player again: their yield is over.</summary>
        public static void TurnedAgain(GameState g, string person, string post = null, string map = null)
        {
            foreach (var id in new[] { person, post, Post(person, post, map) }) if (id != null && g.Npcs.TryGetValue(id, out var s)) s.Yielded = null;
        }

        private static string Post(string person, string post, string map)
        {
            var at = string.IsNullOrEmpty(post) ? person : post;
            return string.IsNullOrEmpty(map) ? at ?? "" : map + "/" + at;
        }

        private static IEnumerable<NpcSave> Of(GameState g, string person, string post, string map)
        {
            var ids = new HashSet<string> { person, post, string.IsNullOrEmpty(map) ? null : Post(person, post, map) };
            foreach (var id in ids)
            {
                if (string.IsNullOrEmpty(id)) continue;
                if (!g.Npcs.TryGetValue(id, out var s)) g.Npcs[id] = s = new NpcSave();
                yield return s;
            }
        }

        public static bool Is(GameState g, string id) => id != null && g.Npcs.TryGetValue(id, out var s) && s.Dead == true;

        // ---- where they fell (ruled 2026-12-22): who falls in a fight lies there, and goes when nobody is looking

        /// <summary>A body goes once the player is further off than this (m), and at most so many lie at once.</summary>
        public const double Far = 60;
        public const int Most = 12;

        /// <summary>When a place where people live has cleared somebody who died at <paramref name="died"/> (minutes of the game): the next
        /// morning at six.</summary>
        public static double Cleared(double died) => (Math.Floor((died - 360) / 1440) + 1) * 1440 + 360;

        /// <summary>Whether a body goes now: never while it is <paramref name="seen"/>, unless the clock has <paramref name="jumped"/> over the
        /// morning a place where people live (<paramref name="kept"/>) has cleared it by.</summary>
        public static bool Goes(double away, bool elsewhere, bool seen, bool kept, double died, double now, bool jumped)
        {
            if (kept && now >= Cleared(died) && (jumped || !seen)) return true;
            return !seen && (elsewhere || away > Far);
        }

        /// <summary>Which go because more than <see cref="Most"/> lie (their places in the list, which is oldest first): the oldest of those
        /// out of sight.</summary>
        public static List<int> TooMany(IReadOnlyList<bool> seen)
        {
            var go = new List<int>();
            for (var i = 0; i < seen.Count && seen.Count - go.Count > Most; i++) if (!seen[i]) go.Add(i);
            return go;
        }
    }
}
