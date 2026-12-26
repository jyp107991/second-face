using System;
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
            City(map.Id) ? PlacePlan.Build(CityKit.Prepare(map), 0, CityKit.ReadsFor(map.Id)) : PlacePlan.Build(map, 0, RegionKit.ReadsFor(map.Id));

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
            {
                var own = CityKit.Build(plan, map, style, Seed(map), aloft: cell is { Below: false }); if (cell == null) own.Beside = Beside(map.Id, plan, layout);
                return own;
            }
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
            var built = CityKit.Build(plan, map, style, Seed(map), Area(me), city, keepOut, ways); built.Beside = Beside(map.Id, plan, layout);
            return built;
        }

        private static readonly Dictionary<string, List<PlaceSight.Tall>> Tops = new();

        /// <summary>What stands within 30 m of a district in those that abut it, as high as their own kit raises it.</summary>
        private static List<PlaceSight.Tall> Beside(string map, PlacePlan plan, WorldLayout layout)
        {
            const float Reach = 30f; var list = new List<PlaceSight.Tall>();
            var me = layout?.Places.Values.Where(p => p.Map == map && p.Centre != null).OrderBy(p => p.Id, System.StringComparer.Ordinal).FirstOrDefault(); if (me == null) return list;
            foreach (var p in layout.Places.Values.OrderBy(p => p.Id, System.StringComparer.Ordinal))
            {
                if (p == me || p.Map == null || p.Centre == null || p.Size == null || !City(p.Map) || !Registry.Maps.TryGetValue(p.Map, out var other)) continue;
                float dx = (float)(p.Centre[0] - me.Centre[0]), dz = (float)(p.Centre[1] - me.Centre[1]);
                if (System.Math.Abs(dx) > (p.Size[0] + plan.Width) / 2 + Reach || System.Math.Abs(dz) > (p.Size[1] + plan.Depth) / 2 + Reach) continue;
                if (!Tops.TryGetValue(p.Map, out var tops)) Tops[p.Map] = tops = PlaceSight.Fronts(CityKit.Build(Plan(other), other, CityKit.StyleFor(p.Map), Seed(other))).ToList();
                list.AddRange(tops.Select(t => t.By(dx, dz)).Where(t => t.X1 > -plan.Width / 2 - Reach && t.X0 < plan.Width / 2 + Reach && t.Z1 > -plan.Depth / 2 - Reach && t.Z0 < plan.Depth / 2 + Reach));
            }
            return list;
        }

        /// <summary>The walk over a map as it is built.</summary>
        public static PlaceReach Walk(MapDef map, out PlacePlan plan, string region = null, WorldLayout layout = null, IEnumerable<DressKit.Solid> dressing = null) =>
            Walk(map, out plan, out _, out _, region, layout, dressing);

        /// <summary>The same, and what its kit made of it (one of the two, or neither: the frontier's own).</summary>
        public static PlaceReach Walk(MapDef map, out PlacePlan plan, out CityKit.City city, out RegionKit.Region country, string region = null, WorldLayout layout = null, IEnumerable<DressKit.Solid> dressing = null)
        {
            city = null; country = null;
            plan = Plan(map);
            var cell = PlaceCells.For(map.Id);
            var outside = cell == null;
            var gates = PlaceGates.Of(map, plan, layout).Where(g => !g.Opens).SelectMany(g => g.Pieces).ToList();
            if (City(map.Id))
            {
                var c = city = District(map, plan, null, layout);
                return new PlaceReach(plan, outside, c.Pieces.Concat(gates), c.Bridge, c.Afloat, null, walls: false, dressing: dressing);
            }
            var look = Look(map.Id, region);
            if (look == null) return new PlaceReach(plan, outside, gates, dressing: dressing);
            outside &= !look.Offshore;   // (the open sea: nobody walks in)
            var r = country = RegionKit.Build(plan, map, look, Seed(map), cell);
            var at = r.Items.ToDictionary(kv => kv.Key, kv => (kv.Value.X, kv.Value.Z, kv.Value.Yaw));
            return new PlaceReach(plan, outside, r.Pieces.Concat(gates), r.Deck, null, at, extras: r.Extras, dressing: dressing);
        }

        /// <summary>The scenes in a map's yards (the city's from its kit; none in a room under the ground, nor in a ruin).</summary>
        public static List<PlaceYards.Vignette> Yards(MapDef map, PlacePlan plan, CityKit.City city, RegionKit.Region country, bool ruin)
        {
            if (city != null) return city.Yards;
            var cell = PlaceCells.For(map.Id);
            if (ruin || (cell != null && cell.Kind != PlaceCells.Kind.Roof)) return new List<PlaceYards.Vignette>();
            var weights = country?.Look.Yards;
            return PlaceYards.For(plan, Seed(map) * 7 + 13, weights == null || weights.Count == 0 ? null : k => weights.TryGetValue(k, out var w) ? w : 0);
        }

        /// <summary>What stands before the doors that open onto a street: an awning over it, or, along a timber hall's whole front,
        /// a porch in lengths of four metres, each with what is kept on it (<see cref="DressKit"/> makes them, by their kind). On a
        /// wall's outer face, turned to it.</summary>
        public static List<(bool Porch, float X, float Z, float OutX, float OutZ, string Kind)> Fronts(MapDef map, PlacePlan plan, RegionKit.Region country, bool ruin)
        {
            var list = new List<(bool, float, float, float, float, string)>();
            if (ruin || City(map.Id) || PlaceCells.For(map.Id) != null) return list;
            string GroundAt(float x, float z) { var k = plan.TileAt(x, z); return k < 0 || plan.Ground[k] == "water" || plan.Water[k] > 0 || plan.Void[k] ? null : plan.Ground[k]; }
            // (on the narrow walks of a place on piles, and by its track, nothing stands out from a wall)
            bool Room(float x, float z, PlacePlan.Wall w) => country == null || (GroundAt(x + w.OutX * 2f, z + w.OutZ * 2f) != null && !country.Tracks.Any(t =>
                t.AlongX ? Math.Abs(z - t.Az) < 2.2f && x > Math.Min(t.Ax, t.Bx) && x < Math.Max(t.Ax, t.Bx) : Math.Abs(x - t.Ax) < 2.2f && z > Math.Min(t.Az, t.Bz) && z < Math.Max(t.Az, t.Bz)));
            for (var wi = 0; wi < plan.Walls.Count; wi++)
            {
                var w = plan.Walls[wi];
                if (!w.Exterior || w.Room < 0 || w.Length < 1f) continue;
                float dx = (w.Bx - w.Ax) / w.Length, dz = (w.Bz - w.Az) / w.Length;
                foreach (var o in w.Openings.Where(o => o.Kind == PlacePlan.OpeningKind.Door))
                {
                    float x = w.Ax + dx * o.At, z = w.Az + dz * o.At;
                    if (GroundAt(x + w.OutX * 3f, z + w.OutZ * 3f) != "dirt" || !Room(x + w.OutX * 1.5f, z + w.OutZ * 1.5f, w)) continue;
                    if (w.Kind == "wood" && plan.Rooms[w.Room].Roof == "pitched" && country != null) continue;   // (a cabin's eaves are its porch)
                    if (w.Kind == "wood")
                    {
                        // (laid from the door: a length has a post at each end, and two of them met before the orchard cabin's door)
                        var s0 = o.At; while (s0 - 6f > -0.01f) s0 -= 4f;
                        if (s0 < 1.99f) s0 += 4f;
                        for (var s = s0; s <= w.Length - 2f + 0.01f; s += 4f)
                        {
                            // (before a door it is bare, and a step goes up to it; along the rest somebody sits or keeps something)
                            var at = s; var door = w.Openings.Any(q => q.Kind != PlacePlan.OpeningKind.Window && Math.Abs(q.At - at) < 2f + q.Width / 2);
                            list.Add((true, w.Ax + dx * s, w.Az + dz * s, w.OutX, w.OutZ, door ? "porch_door" : Hash.Hash2(wi, (int)s, Seed(map) + 5) < 0.5 ? "porch_bench" : "porch_store"));
                        }
                        break;
                    }
                    if (w.Kind is "adobe" or "brick" or "scrap" && Hash.Hash2(wi, (int)(o.At * 10), Seed(map)) < 0.6) list.Add((false, x, z, w.OutX, w.OutZ, "door_awning"));
                }
            }
            return list;
        }
    }
}
