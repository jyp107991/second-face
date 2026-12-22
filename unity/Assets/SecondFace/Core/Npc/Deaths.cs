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
    }
}
