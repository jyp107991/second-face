using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Scene;

namespace SecondFace.Core.World
{
    /// <summary>
    /// Which places are built, from which maps, by which kit: the one list the editor's PlaceBuilder, the game and the offline
    /// tests share. A map is raised by the megacity kit (<see cref="CityKit"/>: Meridian's districts, Halcyon's terrace), by the
    /// frontier's builder in its region's look (<see cref="RegionKit"/>), or as the frontier is (the Sallow, the Glass Flats).
    /// </summary>
    public static class PlaceWorks
    {
        /// <summary>The story's places, region by region; the maps under, over or beside them are <see cref="PlaceCells"/>.</summary>
        public static readonly string[] Ids =
        {
            // the Sallow (Act 1)
            "shale", "cistern9", "rustdogs", "tollhouse", "signalhill", "drywells", "orchard", "wheel", "lm_sallow_01", "lm_sallow_02",
            // the Glass Flats
            "ninebridge", "openfield", "sump",
            // Meridian and the ring round it
            "meridian", "site_md_market", "site_md_lantern", "site_md_bridgeward", "site_md_stacks", "site_md_spire", "site_md_ring", "site_md_docks",
            // the Teeth, and Halcyon over it
            "skirts", "halcyon", "mine_teeth",
            // the rail corridor
            "junction", "halt_w", "halt_e", "depot", "lm_rc_kettle",
            // the Drowned Shore
            "hamlet_shore", "rigs", "lm_shore_01",
            // the Northern Wet
            "timber", "dam", "riverdock",
            // the Ashlands
            "spindle", "lm_ash_01", "lm_ash_02", "lm_ash_03",
        };

        /// <summary>The ruins beside the roads: every place of that kind the world's layout has, a set of its own.</summary>
        public static IEnumerable<string> Ruins(WorldLayout layout) =>
            layout.Places.Values.Where(p => p.Kind == "ruin").Select(p => p.Id).OrderBy(id => id, System.StringComparer.Ordinal);

        /// <summary>Whether the megacity kit raises a map.</summary>
        public static bool City(string map) => CityKit.StyleFor(map) != null;

        /// <summary>A map's look when the frontier's builder raises it in a region's (null: as the frontier is).</summary>
        public static RegionKit.Look Look(string map, string region = null) => City(map) ? null : RegionKit.LookFor(map, region);

        /// <summary>A map read for building.</summary>
        public static PlacePlan Plan(MapDef map) =>
            City(map.Id) ? PlacePlan.Build(CityKit.Prepare(map)) : PlacePlan.Build(map, 0, RegionKit.ReadsFor(map.Id));

        /// <summary>Whether a player walks into a map's place from the country round it (not a cell, not a deck out at sea).</summary>
        public static bool WalkedInto(string map, string region = null) => PlaceCells.For(map) == null && Look(map, region) is not { Offshore: true };

        public static int Seed(MapDef map) => (int)(map.Seed ?? 1909);

        /// <summary>A district as the megacity kit raises it: on the ground, its skyline over the city round it, off the other places,
        /// the towers whose tops are places of their own (<see cref="PlaceCells"/>), the roads, rails and rivers. A district under
        /// or over the city has no skyline (the city is it).</summary>
        public static CityKit.City District(MapDef map, PlacePlan plan, string place = null, WorldLayout layout = null)
        {
            var cell = PlaceCells.For(map.Id);
            var style = CityKit.StyleFor(map.Id);
            if (cell != null || layout == null || place == null || !layout.Places.TryGetValue(place, out var me))
                return CityKit.Build(plan, map, style, Seed(map), aloft: cell is { Below: false });
            CityKit.Area Area(PlaceInfo p) => new(p.Id, p.Centre[0], p.Centre[1], p.Size[0], p.Size[1]);
            var city = new List<CityKit.Area>();
            var keepOut = new List<CityKit.Area>();
            var ways = new List<CityKit.Way>();
            foreach (var p in layout.Places.Values.OrderBy(p => p.Id, System.StringComparer.Ordinal))
            {
                if (p.Centre == null || p.Size == null) continue;
                keepOut.Add(Area(p));
                if (p.Region == me.Region && p.Map != null && City(p.Map)) city.Add(Area(p));
                foreach (var c in PlaceCells.Of(p.Id))
                {
                    if (c.Below || !Registry.Maps.TryGetValue(c.Map, out var top)) continue;
                    var (w, d) = PlaceCells.Size(top);
                    keepOut.Add(new CityKit.Area(c.Map, p.Centre[0] + c.X, p.Centre[1] + c.Z, w, d));
                }
            }
            foreach (var w in layout.Roads.Concat(layout.Rails).Concat(layout.Rivers))
                for (var k = 0; k + 1 < w.Points.Count; k++)
                    ways.Add(new CityKit.Way(w.Points[k][0], w.Points[k][1], w.Points[k + 1][0], w.Points[k + 1][1], w.Width / 2));
            return CityKit.Build(plan, map, style, Seed(map), Area(me), city, keepOut, ways);
        }

        /// <summary>The walk over a map as it is built.</summary>
        public static PlaceReach Walk(MapDef map, out PlacePlan plan, string region = null, WorldLayout layout = null)
        {
            plan = Plan(map);
            var cell = PlaceCells.For(map.Id);
            var outside = cell == null;
            var gates = PlaceGates.Of(map, plan, layout).Where(g => !g.Opens).SelectMany(g => g.Pieces).ToList();
            if (City(map.Id))
            {
                var c = District(map, plan);
                return new PlaceReach(plan, outside, c.Pieces.Concat(gates), c.Bridge, c.Afloat, null, walls: false);
            }
            var look = Look(map.Id, region);
            if (look == null) return new PlaceReach(plan, outside, gates);
            outside &= !look.Offshore;   // (the open sea: nobody walks in)
            var r = RegionKit.Build(plan, map, look, Seed(map), cell);
            var at = r.Items.ToDictionary(kv => kv.Key, kv => (kv.Value.X, kv.Value.Z, kv.Value.Yaw));
            return new PlaceReach(plan, outside, r.Pieces.Concat(gates), r.Deck, null, at, extras: r.Extras);
        }
    }
}
