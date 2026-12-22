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
            Mark(g, person);
            if (post != person) Mark(g, post);
            if (!string.IsNullOrEmpty(map)) Mark(g, map + "/" + (string.IsNullOrEmpty(post) ? person : post));
        }

        private static void Mark(GameState g, string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (!g.Npcs.TryGetValue(id, out var s)) g.Npcs[id] = s = new NpcSave();
            s.Dead = true;
        }

        public static bool Is(GameState g, string id) => id != null && g.Npcs.TryGetValue(id, out var s) && s.Dead == true;
    }
}
