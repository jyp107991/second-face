using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Scene;

namespace SecondFace.Core.World
{
    /// <summary>
    /// The maps' exits in the open world. Most of the web game's exits are the open world's ground now (a map's edge onto the
    /// country); what is left are the ways into, out of and between the maps a place holds: a stair, a cage, a lift, a loop's
    /// halt, a shelter's door. Such an exit takes the walker through when they come into its area and its condition holds.
    ///
    /// Pure: the game's Exits component asks each tick with what the walker stands in; the offline tests walk the same rules.
    /// </summary>
    public sealed class PlaceExits
    {
        /// <summary>One exit's area on its map, in the map's own metres (its middle, its sizes across and along).</summary>
        public sealed class Area
        {
            public string Key, Map;
            /// <summary>Its ground (two exits that share it, one for each state of a door, share this).</summary>
            public string Ground => $"{Map}@{X},{Z}";
            public ExitDef Exit;
            public float X, Z, W, D;
            /// <summary>A point of the map in its area (a hand's breadth round it counts, as with the triggers).</summary>
            public bool Holds(float x, float z) => Math.Abs(x - X) <= W / 2 + 0.3f && Math.Abs(z - Z) <= D / 2 + 0.3f;
        }

        /// <summary>A map's exits that lead to a map (not to the open country), in the map's order.</summary>
        public static List<Area> Of(MapDef map)
        {
            var list = new List<Area>();
            for (var k = 0; k < (map?.Exits?.Count ?? 0); k++)
            {
                var e = map.Exits[k];
                if (string.IsNullOrEmpty(e.To?.Location) || !Registry.Maps.ContainsKey(e.To.Location)) continue;
                int w = e.W ?? 1, h = e.H ?? 1;
                var (x, z) = PlacePlan.TileCentre(map, e.X + (w - 1) / 2.0, e.Y + (h - 1) / 2.0);
                list.Add(new Area { Key = $"{map.Id}#{k}", Map = map.Id, Exit = e, X = x, Z = z, W = w * PlacePlan.Tile, D = h * PlacePlan.Tile });
            }
            return list;
        }

        /// <summary>What is said of a way while it is shut: the place's own line, or the line of its kind (<paramref name="told"/> reads the
        /// app's strings).</summary>
        public static string ShutLine(ExitDef e, Func<string, string> told) =>
            !string.IsNullOrEmpty(e?.Shut) ? e.Shut : told("way.shut." + (string.IsNullOrEmpty(e?.Kind) ? "road" : e.Kind));

        /// <summary>The areas the walker was set down in, or has gone through: quiet until they step out.</summary>
        private readonly HashSet<string> _quiet = new();

        /// <summary>The walker was set down (a move, a load, a new game): what they stand in then does not take them on.</summary>
        public void Landed() => _landed = true;
        private bool _landed = true;

        /// <summary>The exit that takes the walker now (null: none). <paramref name="inside"/> says whether they stand in an
        /// area, <paramref name="holds"/> whether a condition does.</summary>
        public Area Step(IEnumerable<Area> areas, Func<Area, bool> inside, Func<JObject, bool> holds)
        {
            Area taken = null;
            var landed = _landed; _landed = false;
            foreach (var a in areas)
            {
                if (!inside(a)) { _quiet.Remove(a.Ground); continue; }
                if (landed) _quiet.Add(a.Ground);
                if (taken != null || _quiet.Contains(a.Ground) || (a.Exit.If != null && !holds(a.Exit.If))) continue;
                _quiet.Add(a.Ground);
                taken = a;
            }
            return taken;
        }

        /// <summary>The exits a person can see and tap: one for each ground.</summary>
        public static IEnumerable<Area> Shown(MapDef map) => Of(map).GroupBy(a => a.Ground).Select(g => g.First());

        /// <summary>Which side of an exit's ground is shut, by the map's edge or a wall along all of it (0 none, 1 north, 2 east,
        /// 3 south, 4 west; the longer sides first): the builder stands the way's door there, since what lies beyond it is
        /// another map, not the ground behind the wall.</summary>
        public static int Side(MapDef map, ExitDef e)
        {
            int cols = map.Layout.Max(r => r.Length), rows = map.Layout.Count, w = e.W ?? 1, h = e.H ?? 1;
            // 2: off the map, 1: walled, 0: open ground
            int Shut(int i, int j)
            {
                if (i < 0 || j < 0 || i >= cols || j >= rows) return 2;
                var c = i < map.Layout[j].Length ? map.Layout[j][i].ToString() : " ";
                return map.Legend.TryGetValue(c, out var t) && t.Wall == null && t.Floor != "void" ? 0 : 1;
            }
            int Along(int side) => side switch
            {
                1 => Enumerable.Range(e.X, w).Min(i => Shut(i, e.Y - 1)),
                3 => Enumerable.Range(e.X, w).Min(i => Shut(i, e.Y + h)),
                2 => Enumerable.Range(e.Y, h).Min(j => Shut(e.X + w, j)),
                _ => Enumerable.Range(e.Y, h).Min(j => Shut(e.X - 1, j)),
            };
            var sides = w >= h ? new[] { 1, 3, 2, 4 } : new[] { 2, 4, 1, 3 };
            return sides.Where(s => Along(s) > 0).OrderByDescending(Along).FirstOrDefault();
        }
    }
}
