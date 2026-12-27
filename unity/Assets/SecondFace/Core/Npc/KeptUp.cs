using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Dialogue;
using SecondFace.Core.Scene;
using SecondFace.Core.State;
using SecondFace.Core.World;

namespace SecondFace.Core.Npc
{
    /// <summary>
    /// Whoever a place still has a word to speak through does not go to bed on it (V155). A talk that opens as the player walks into an area
    /// (<see cref="TriggerDef"/>, "dialogue") says where its speaker is: the sergeant at the gate turns you back at the gate. Ten of the sixteen
    /// who speak so slept through part of the night all the same, and whoever came by then read their words over an empty yard. While such a talk
    /// can still open they keep the last post of their day; once it has been had, or can no longer come, their nights are their own. So a scene
    /// waits for the player and not the other way about (CLAUDE.md §2, no time limits).
    /// </summary>
    public static class KeptUp
    {
        private static object _of;
        private static Dictionary<string, List<(string Flag, TriggerDef Def)>> _by = new();

        /// <summary>The talks the places open through each person who has a place on the same map: who they belong to, and who may speak first.</summary>
        private static Dictionary<string, List<(string Flag, TriggerDef Def)>> By()
        {
            if (ReferenceEquals(_of, Registry.Maps)) return _by;
            var by = new Dictionary<string, List<(string Flag, TriggerDef Def)>>();
            foreach (var map in Registry.Maps.Values)
                foreach (var t in map.Triggers ?? new List<TriggerDef>())
                    foreach (var e in t.Effects ?? new Newtonsoft.Json.Linq.JArray())
                    {
                        if ((string)e["event"] != "dialogue" || (string)e["data"]?["tree"] is not { } tree || !Registry.Dialogues.TryGetValue(tree, out var d)) continue;
                        var first = (d.Start ?? new List<StartDef>()).Select(s => d.Nodes.TryGetValue(s.Node, out var n) ? n.Speaker : null).Append(null).Select(s => s ?? d.Owner);
                        foreach (var id in first.Where(id => id != null && map.Npcs != null && map.Npcs.Any(p => p.Def == id)).Distinct())
                        {
                            if (!by.TryGetValue(id, out var l)) by[id] = l = new();
                            l.Add(($"trg.{map.Id}.{t.Id}", t));
                        }
                    }
            _by = by; _of = Registry.Maps;
            return by;
        }

        /// <summary>Everyone a place speaks through (the tests').</summary>
        public static IEnumerable<string> All => By().Keys;

        /// <summary>Whether a place can still open a talk through them, as the world stands.</summary>
        public static bool Is(string npc, GameState g) =>
            npc != null && g != null && By().TryGetValue(npc, out var l)
            && l.Any(x => !((x.Def.Once ?? true) && g.Flags.ContainsKey(x.Flag)) && (x.Def.If == null || Logic.Test(x.Def.If, g)));

        /// <summary>The last entry of a day before one that would put them to bed (null: they do nothing but sleep).</summary>
        public static ScheduleEntry Before(IList<ScheduleEntry> day, ScheduleEntry bed) =>
            day.Where(e => !Routine.Hidden(e)).OrderBy(e => (bed.From - e.To + 48) % 24).FirstOrDefault();
    }
}
