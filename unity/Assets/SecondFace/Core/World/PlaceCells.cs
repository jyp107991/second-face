using System;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Scene;

namespace SecondFace.Core.World
{
    /// <summary>
    /// The maps that lie under, over or beside a place of the open world: a shelter under its mouth, a city under its city, a
    /// mine's level, the top of a tower. Each belongs to one place (its prefab holds it) and stands at a fixed offset from it,
    /// so an interior opens at once: there is nothing to load. The player comes to a cell by a marked way (a stair, a cage, a
    /// lift, a shelter's door) or by what is said and done there, with a short fade.
    ///
    /// Where they stand: a cell below lies far enough down and off that nothing of it is ever seen from the surface or from
    /// another cell (<see cref="Apart"/>), and a cell above is the top of a tower that really stands there, so the city is
    /// seen round it. The offsets were found by search over the world's terrain, places, roads and rivers
    /// (tests hold them to it). Pure: the builder puts the cells where this says, the game asks which one a point is in.
    /// </summary>
    public static class PlaceCells
    {
        /// <summary>How a cell is built: rooms under one ceiling that open together (Rooms); roofed rooms on a tower's top, each
        /// opening as its own building (Tower); a tower's open roof (Roof); a city district (District: the megacity kit's).</summary>
        public enum Kind { Rooms, Tower, Roof, District }

        public sealed class Cell
        {
            /// <summary>The map, and the world's place that holds it.</summary>
            public string Map, Place;
            public Kind Kind;
            /// <summary>Under the ground: the surface is not drawn while the player is in it.</summary>
            public bool Below;
            /// <summary>The cell's middle in the place's own metres (x east, z north), and its floor's height over the place's
            /// ground.</summary>
            public float X, Y, Z;
        }

        /// <summary>A cell below lies at least this far (flat) from any place, so nobody of the one stands about in
        /// the other (people are gathered by flat distance), and from any other cell on its side of the ground.</summary>
        public const float Apart = 130f, BetweenCells = 50f;
        /// <summary>A tower goes on down this far under its place's ground (its foot is never seen hanging on a slope).</summary>
        public const float TowerFoot = 15f;
        /// <summary>How far over a cell's floor, and under it, a point still counts as in it (m).</summary>
        public const float Headroom = 14f, Under = 5f;

        private static Cell C(string place, string map, Kind kind, float x, float y, float z) =>
            new() { Place = place, Map = map, Kind = kind, Below = y < 0, X = x, Y = y, Z = z };

        public static readonly Cell[] All =
        {
            // the shelters
            C("cistern9", "cistern9", Kind.Rooms, 0, -24, -208), C("sump", "cistern4", Kind.Rooms, 0, -24, 208),
            // Meridian: the city under the city, the towers' insides and tops
            C("meridian", "md_sink", Kind.District, 0, -24, 384), C("meridian", "md_crown", Kind.District, 0, 44, -248),
            C("site_md_stacks", "md_stacks_9", Kind.Rooms, 0, -24, -272), C("site_md_stacks", "md_stacks_roof", Kind.Roof, 40, 30, -136),
            C("site_md_spire", "md_vault", Kind.Rooms, -248, -24, 104), C("site_md_spire", "md_spire_top", Kind.Tower, 0, 72, 136),
            // the Teeth
            C("skirts", "hs_six", Kind.Rooms, 0, -24, 240), C("mine_teeth", "tm_level", Kind.Rooms, 0, -24, -216),
            C("halcyon", "hc_board", Kind.Tower, -8, 44, 128), C("halcyon", "hc_clinic", Kind.Rooms, -256, -24, 0), C("halcyon", "hc_works", Kind.Rooms, 256, -32, 0),
            // the shore, the Wet, the Ashlands
            C("rigs", "ds_rig_leg", Kind.Rooms, 0, -24, 208), C("dam", "nw_gallery", Kind.Rooms, 0, -24, -192), C("lm_ash_01", "an_hall", Kind.Rooms, 0, -24, -208),
        };

        /// <summary>The cells a place holds (none for most).</summary>
        public static IEnumerable<Cell> Of(string place) => All.Where(c => c.Place == place);

        /// <summary>The cell a map is (null: it is a place's own surface map, or not in the world). A map that shares its place's
        /// name (<c>cistern9</c>, the shelter under the place of that name) is the cell.</summary>
        public static Cell For(string map) => All.FirstOrDefault(c => c.Map == map);

        public static (float W, float D) Size(MapDef map) => (map.Layout.Max(r => r.Length) * PlacePlan.Tile, map.Layout.Count * PlacePlan.Tile);

        /// <summary>The cell a point is in, the point in the place's own metres (its height over the place's ground); null in none.</summary>
        public static string CellAt(string place, float x, float y, float z, Func<string, MapDef> maps)
        {
            foreach (var cell in All)
            {
                if (cell.Place != place) continue;
                var map = maps(cell.Map);
                if (map == null) continue;
                var (w, d) = Size(map);
                if (Math.Abs(x - cell.X) > w / 2 + 1f || Math.Abs(z - cell.Z) > d / 2 + 1f || y < cell.Y - Under || y > cell.Y + Headroom) continue;
                return cell.Map;
            }
            return null;
        }

        /// <summary>The map a point of a place is in: a cell's when it stands in one, else the place's surface map. Null when it
        /// is over neither.</summary>
        public static string MapAt(string place, string surfaceMap, float x, float y, float z, Func<string, MapDef> maps, float margin = 4f)
        {
            var cell = CellAt(place, x, y, z, maps);
            if (cell != null) return cell;
            var surface = surfaceMap != null ? maps(surfaceMap) : null;
            if (surface == null) return null;
            var (sw, sd) = Size(surface);
            return Math.Abs(x) <= sw / 2 + margin && Math.Abs(z) <= sd / 2 + margin ? surfaceMap : null;
        }
    }
}
