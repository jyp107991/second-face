using System;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Scene;
using SecondFace.Core.State;

namespace SecondFace.Core.World
{
    /// <summary>
    /// The weather a scene's own words tell of. The regions' weather is drawn by the day (<see cref="Weather"/>), so a page that tells of
    /// rain was read on a dry night three times in four (found in the pictures of the story's third stretch, 2026-12-28). While such a page
    /// is open, or while what it tells of is still to come at a place, that weather comes over whatever the region has, and goes again with it.
    /// </summary>
    public static class StoryWeather
    {
        /// <summary>By the talk: the weather it is held in, and in which of its nodes (none named: in all).</summary>
        public static readonly IReadOnlyDictionary<string, (WeatherKind Kind, string[] Nodes)> Pages = new Dictionary<string, (WeatherKind, string[])>
        {
            ["d_c9_tamsin"] = (WeatherKind.Rain, new[] { "r2", "r2_yes", "r2_not", "r2_no" }),
            ["d_rr_table"] = (WeatherKind.Rain, null),
            ["d_rr_coffin"] = (WeatherKind.Rain, null),
            ["d_re_rc_holdup"] = (WeatherKind.Rain, null),
            ["d_nw_aurelio"] = (WeatherKind.Rain, null),
            ["d_nw_hedda"] = (WeatherKind.Rain, new[] { "audit" }),
            ["d_nw_inspect"] = (WeatherKind.Rain, null),
            ["d_rr_door"] = (WeatherKind.Snow, null),
            ["d_re_tm_runaway"] = (WeatherKind.Snow, null),
            ["d_tm_traps"] = (WeatherKind.Snow, null),
            ["d_tm_family"] = (WeatherKind.Snow, null),
            ["d_tm_switchback"] = (WeatherKind.Snow, null),
            ["d_tm_drift"] = (WeatherKind.Snow, null),
        };

        /// <summary>By the place: its weather for as long as somebody stands there of whom it is told.</summary>
        public static readonly IReadOnlyList<(string Map, string Who, WeatherKind Kind)> While = new[] { ("nw_dam", "npc_nw_04", WeatherKind.Rain) };

        /// <summary>The weather told of now, or null: by the page that is open (its talk and node), else by the map the player is on.</summary>
        public static WeatherKind? Of(string tree, string node, string map, GameState g)
        {
            if (tree != null && Pages.TryGetValue(tree, out var p) && (p.Nodes == null || Array.IndexOf(p.Nodes, node) >= 0)) return p.Kind;
            if (map == null || g == null || !Registry.Maps.TryGetValue(map, out var m) || m.Npcs == null) return null;
            foreach (var w in While)
                if (w.Map == map && m.Npcs.Any(n => n.Def == w.Who && Logic.Test(n.If, g))) return w.Kind;
            return null;
        }
    }
}
