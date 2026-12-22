using Newtonsoft.Json.Linq;
using SecondFace.Core.State;
using SecondFace.Core.Stats;

namespace SecondFace.Core.World
{
    /// <summary>First sight of a place: it is marked as visited, and one who studies the old world (<c>scholar</c>) learns something
    /// from every place they had not stood in, or made out from the road, before.</summary>
    public static class Discoveries
    {
        /// <summary>What a place never stood in before is worth; everything else a talent teaches in passing is counted in it
        /// (<see cref="Dialogue.Talents.SecretXp"/>), so this is the one number to change.</summary>
        public const int Xp = 40;

        /// <summary>The player stands in a place, by whatever ids it goes (its own, its map's); true when any of them is new.</summary>
        public static bool Visit(GameState g, ILogicHost host, params string[] ids)
        {
            var fresh = false;
            foreach (var id in ids)
            {
                if (string.IsNullOrEmpty(id) || g.Flags.ContainsKey("visited_" + id)) continue;
                g.Flags["visited_" + id] = true;
                fresh = true;
            }
            if (fresh) Found(g, host);
            return fresh;
        }

        /// <summary>What a discovery teaches.</summary>
        public static void Found(GameState g, ILogicHost host)
        {
            if (Sheet.HasFlag(g.Pc.Sheet, "scholar")) Logic.Apply(new JArray { new JObject { ["xp"] = Xp } }, g, host ?? LogicHost.None);
        }
    }
}
