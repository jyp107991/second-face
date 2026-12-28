using System;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Scene;

namespace SecondFace.Core.World
{
    /// <summary>
    /// What stands at an exit that leads to another map of the world (<see cref="PlaceExits"/>): a shut gate or a door on the wall
    /// at its back, lit, so the way reads as a way and nobody walks out of the map's edge there; a stairhead over one in open
    /// ground; a painted threshold under one in a room. And the ways that are simply walked: two districts that touch, their
    /// openings facing, are one street (docs: one open world); such a way has a gate only while the story keeps it shut.
    ///
    /// Pure, in the megacity kit's pieces: the builder draws them, the offline tests walk them.
    /// </summary>
    public static class PlaceGates
    {
        public sealed class Gate
        {
            public PlaceExits.Area Area;
            public readonly List<CityKit.Piece> Pieces = new();
            /// <summary>A street the story keeps shut for now: this gate goes when the exit's condition holds.</summary>
            public bool Opens;
            /// <summary>What it blocks while shut (metres of the map).</summary>
            public float X, Z, W, D, H;
        }

        /// <summary>The exit is walked: its map and the other are places side by side, and the other's exit back faces it across
        /// their common edge.</summary>
        public static bool Walked(PlaceExits.Area area, WorldLayout layout)
        {
            var here = PlaceOf(area.Map, layout); var there = PlaceOf(area.Exit.To.Location, layout);
            if (here == null || there == null || !Registry.Maps.TryGetValue(there.Map, out var map)) return false;
            foreach (var back in PlaceExits.Of(map))
            {
                if (back.Exit.To.Location != area.Map) continue;
                float dx = Math.Abs(there.Centre[0] + back.X - here.Centre[0] - area.X) - (back.W + area.W) / 2;
                float dz = Math.Abs(there.Centre[1] + back.Z - here.Centre[1] - area.Z) - (back.D + area.D) / 2;
                // edge to edge, and two tiles or more of the openings in line
                if (dx < 0.5f && dz < -2 * PlacePlan.Tile + 0.1f || dz < 0.5f && dx < -2 * PlacePlan.Tile + 0.1f) return true;
            }
            return false;
        }

        private static PlaceInfo PlaceOf(string map, WorldLayout layout) => layout == null ? null : layout.Places.Values.FirstOrDefault(p => p.Map == map && p.Centre != null);

        /// <summary>The exits that take the walker through (not walked).</summary>
        public static List<PlaceExits.Area> Ways(MapDef map, WorldLayout layout) => PlaceExits.Of(map).Where(a => !Walked(a, layout)).ToList();

        private static Rgb C(int hex) => new(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f);

        /// <summary>The gates of a map.</summary>
        public static List<Gate> Of(MapDef map, PlacePlan plan, WorldLayout layout)
        {
            var list = new List<Gate>();
            var city = CityKit.StyleFor(map.Id);
            var clean = city?.Id is "halcyon" or "spire" or "crown" || RegionKit.LookFor(map.Id)?.Climate == "clean";
            var lamp = city != null ? city.Neon[0] : clean ? C(0xf4f8ff) : C(0xffb060);
            foreach (var area in PlaceExits.Shown(map))
            {
                var walked = Walked(area, layout);
                if (walked && area.Exit.If == null) continue;
                // (the shelters' great doors stand there already)
                if (plan.Items.Any(i => i.Kind == "vault_door" && area.Holds(i.X, i.Z))) continue;
                var gate = new Gate { Area = area, Opens = walked };
                var side = PlaceExits.Side(map, area.Exit);
                var tile = (I: (int)((area.X + plan.Width / 2) / PlacePlan.Tile), J: (int)((plan.Depth / 2 - area.Z) / PlacePlan.Tile));
                var room = plan.RoomAt[Math.Clamp(tile.J, 0, plan.Rows - 1) * plan.Columns + Math.Clamp(tile.I, 0, plan.Columns - 1)];
                var floor = room >= 0 ? CityKit.FloorTop(plan.Rooms[room]) : 0f;
                if (side == 0) { if (room >= 0) Threshold(gate, plan, floor, lamp); else Stairhead(gate, map, plan, lamp, clean); }
                else Door(gate, plan, side, floor, lamp, clean, city != null);
                list.Add(gate);
            }
            return list;
        }

        private static CityKit.Piece Box(Gate g, string key, float x, float y, float z, float sx, float sy, float sz, Rgb tint, float a = 0.6f)
        {
            var p = new CityKit.Piece { Key = key, X = x, Y = y, Z = z, SX = sx, SY = sy, SZ = sz, Tint = tint, A = a, Bottom = true };
            g.Pieces.Add(p);
            return p;
        }

        private static void Tube(Gate g, float x, float y, float z, float sx, float sy, float sz, Rgb tint) => Box(g, "light", x, y, z, sx, sy, sz, tint, 1f).Pattern = CityKit.Pattern.Tube;

        /// <summary>A shut door at the area's back: a frame, a leaf of slats (a street's gate) or a steel door in two leaves, a lamp over it.</summary>
        private static void Door(Gate g, PlacePlan plan, int side, float floor, Rgb lamp, bool clean, bool city)
        {
            var a = g.Area;
            var alongX = side is 1 or 3;
            float outX = side == 2 ? 1 : side == 4 ? -1 : 0, outZ = side == 1 ? 1 : side == 3 ? -1 : 0;
            float line = alongX ? a.Z + outZ * a.D / 2 : a.X + outX * a.W / 2, sign = alongX ? outZ : outX;
            // against the wall's face when one stands behind it, else on the ground's edge
            var at = line - sign * 0.14f;
            foreach (var w in plan.Walls)
            {
                var along = Math.Abs(w.Bx - w.Ax) >= Math.Abs(w.Bz - w.Az);
                if (along != alongX) continue;
                float c = alongX ? w.Az : w.Ax, from = alongX ? Math.Min(w.Ax, w.Bx) : Math.Min(w.Az, w.Bz), to = alongX ? Math.Max(w.Ax, w.Bx) : Math.Max(w.Az, w.Bz), mid = alongX ? a.X : a.Z;
                if ((c - line) * sign is > -0.2f and < 1.6f && from <= mid && to >= mid) at = c - sign * (CityKit.Thickness(w.Kind) / 2 + 0.14f);
            }
            float width = Math.Max(1.4f, (alongX ? a.W : a.D) - 0.3f), middle = alongX ? a.X : a.Z;
            var wide = width > 4.5f;
            if (!wide) width = Math.Min(width, 3f);
            var h = wide ? 3.3f : 2.5f;
            var steel = clean ? C(0xe4e8e6) : C(0x4a4c4e); var leaf = clean ? C(0xd4dcd8) : city ? C(0x6a7276) : C(0x7a5a44);
            void Put(string key, float s, float y, float off, float len, float high, float thick, Rgb tint, float wear = 0.8f) =>
                Box(g, key, alongX ? middle + s : at - sign * off, floor + y, alongX ? at - sign * off : middle + s, alongX ? len : thick, high, alongX ? thick : len, tint, wear);
            foreach (var s in new[] { -1f, 1f }) Put("metal", s * (width / 2 + 0.09f), h / 2, 0.02f, 0.22f, h, 0.3f, steel);
            Put("metal", 0, h + 0.13f, 0.02f, width + 0.42f, 0.26f, 0.3f, steel);
            Put(clean ? "painted" : "metal", 0, h / 2, 0, width, h, 0.08f, leaf, 1f);
            if (wide) for (var y = 0.3f; y < h - 0.1f; y += 0.3f) Put("metal", 0, y, 0.05f, width - 0.02f, 0.05f, 0.05f, leaf * 0.8f, 1f);
            else { Put("metal", 0, h / 2, 0.05f, 0.05f, h - 0.1f, 0.03f, steel); foreach (var s in new[] { -0.18f, 0.18f }) Put("metal", s, 1.05f, 0.09f, 0.04f, 0.4f, 0.05f, C(0xb8b4a8), 0.3f); }
            var tube = Math.Min(width * 0.7f, 5f);
            Tube(g, alongX ? middle : at - sign * 0.22f, floor + h + 0.13f, alongX ? at - sign * 0.22f : middle, alongX ? tube : 0.07f, 0.09f, alongX ? 0.07f : tube, lamp);
            g.X = alongX ? middle : at; g.Z = alongX ? at : middle; g.W = alongX ? width : 0.5f; g.D = alongX ? 0.5f : width; g.H = h;
        }

        /// <summary>A door of the map's own (<see cref="MapDef.Doors"/>): a steel leaf on its hinge in its doorway, and the trim round it on the wall.</summary>
        public sealed class Leaf
        {
            public DoorDef Def;
            /// <summary>In its hinge's own metres: x along the leaf, y up from its sill, its front at −z.</summary>
            public readonly List<CityKit.Piece> Pieces = new();
            /// <summary>In the map's.</summary>
            public readonly List<CityKit.Piece> Trim = new();
            /// <summary>The hinge (metres of the map; its yaw in Unity's degrees).</summary>
            public float X, Y, Z, Yaw;
            public float Width, Height;
        }

        /// <summary>How far such a door swings, away from its front (degrees about its hinge).</summary>
        public const float Swing = -96f;

        /// <summary>The map's own doors that stand in a doorway of its plan.</summary>
        public static List<Leaf> Doors(MapDef map, PlacePlan plan)
        {
            var list = new List<Leaf>();
            foreach (var d in map.Doors ?? new List<DoorDef>())
            {
                if (plan.Doorway(d.X, d.Y) is not { } way) continue;
                var (w, o) = way;
                float yaw = -90f * (((d.Rot % 4) + 4) % 4), turn = yaw * (float)Math.PI / 180f, ax = (float)Math.Cos(turn), az = -(float)Math.Sin(turn);
                float cx = w.Ax + (w.Bx - w.Ax) * o.At / w.Length, cz = w.Az + (w.Bz - w.Az) * o.At / w.Length;
                var floor = w.Room >= 0 ? CityKit.FloorTop(plan.Rooms[w.Room]) : 0f;
                var leaf = new Leaf { Def = d, X = cx - ax * o.Width / 2, Y = floor, Z = cz - az * o.Width / 2, Yaw = yaw, Width = o.Width, Height = o.Top };
                void Put(string key, float x, float y, float z, float sx, float sy, float sz, Rgb tint, float wear = 0.8f) =>
                    leaf.Pieces.Add(new CityKit.Piece { Key = key, X = x, Y = y, Z = z, SX = sx, SY = sy, SZ = sz, Tint = tint, A = wear, Bottom = true });
                var steel = C(0x6f7a74); var rail = C(0x565f5b); var iron = C(0x3a3d3f); var brass = C(0xc09a48); var paint = C(0xd8cda8);
                float wide = o.Width - 0.05f, mid = o.Width / 2, high = o.Top - 0.03f;
                Put("metal", mid, high / 2 + 0.01f, 0, wide, high, 0.06f, steel, 1f);
                foreach (var side in new[] { -1f, 1f })
                {
                    // rails round it, a kick plate gone to rust, the lock's brass and its lever
                    foreach (var s in new[] { -1f, 1f }) Put("metal", mid + s * (wide / 2 - 0.05f), high / 2 + 0.01f, side * 0.035f, 0.1f, high, 0.016f, rail);
                    foreach (var y in new[] { 0.36f, 1.32f, high - 0.05f }) Put("metal", mid, y, side * 0.035f, wide - 0.2f, 0.1f, 0.016f, rail);
                    Put("metal", mid, 0.17f, side * 0.034f, wide - 0.2f, 0.28f, 0.012f, C(0x7a5238), 1f);
                    Put("metal", wide - 0.02f, 1.02f, side * 0.047f, 0.075f, 0.26f, 0.012f, brass, 0.4f);
                    Put("metal", wide - 0.02f, 0.965f, side * 0.054f, 0.014f, 0.04f, 0.004f, C(0x101010), 0f);
                    Put("metal", wide - 0.02f, 1.08f, side * 0.07f, 0.03f, 0.03f, 0.05f, brass, 0.4f);
                    Put("metal", wide - 0.085f, 1.08f, side * 0.095f, 0.16f, 0.026f, 0.022f, brass, 0.4f);
                }
                foreach (var y in new[] { 0.25f, 1.05f, high - 0.2f }) Put("metal", 0.025f, y, -0.035f, 0.05f, 0.16f, 0.05f, iron);
                // the number, worn to a shape: what the stencil left of a 4 (below where a wall is cut away before the player)
                const float face = -0.0325f, thin = 0.005f;
                Put("painted", mid + 0.075f, 0.86f, face, 0.07f, 0.5f, thin, paint, 1f);
                Put("painted", mid - 0.02f, 0.80f, face, 0.115f, 0.065f, thin, paint, 1f);
                Put("painted", mid - 0.13f, 0.80f, face, 0.06f, 0.065f, thin, paint, 1f);
                Put("painted", mid + 0.14f, 0.80f, face, 0.05f, 0.065f, thin, paint, 1f);
                Put("painted", mid - 0.13f, 0.93f, face, 0.06f, 0.13f, thin, paint, 1f);
                Put("painted", mid - 0.085f, 1.045f, face, 0.055f, 0.08f, thin, paint, 1f);
                // the trim: outside the gap, a little proud of the wall
                var t = CityKit.Thickness(w.Kind) + 0.08f; var alongX = Math.Abs(ax) > 0.5f;
                void Round(float s, float y, float len, float tall) => leaf.Trim.Add(new CityKit.Piece
                {
                    Key = "metal", X = cx + ax * s, Y = floor + y, Z = cz + az * s, SX = alongX ? len : t, SY = tall, SZ = alongX ? t : len, Tint = iron, A = 0.8f, Bottom = true,
                });
                foreach (var s in new[] { -1f, 1f }) Round(s * (o.Width / 2 + 0.05f), o.Top / 2, 0.1f, o.Top);
                Round(0, o.Top + 0.06f, o.Width + 0.2f, 0.12f);
                list.Add(leaf);
            }
            return list;
        }

        /// <summary>The side a way is entered from: the nearest spawn's.</summary>
        private static int Open(PlaceExits.Area a, PlacePlan plan)
        {
            var spawn = plan.Markers.Where(m => m.Kind == "spawn").OrderBy(m => (m.X - a.X) * (m.X - a.X) + (m.Z - a.Z) * (m.Z - a.Z)).FirstOrDefault();
            float dx = spawn != null ? spawn.X - a.X : 0, dz = spawn != null ? spawn.Z - a.Z : -1;
            return Math.Abs(dx) - a.W / 2 > Math.Abs(dz) - a.D / 2 ? dx > 0 ? 2 : 4 : dz > 0 ? 1 : 3;
        }

        /// <summary>Steps painted on its floor, darker the farther in (the ground is not cut).</summary>
        private static void Steps(Gate g, int open, float floor, Rgb tint)
        {
            var a = g.Area; float ox = open == 2 ? 1 : open == 4 ? -1 : 0, oz = open == 1 ? 1 : open == 3 ? -1 : 0;
            var deep = ox != 0 ? a.W : a.D; var n = (int)(deep / 0.32f);
            for (var s = 0; s < n; s++)
            {
                var u = deep / 2 - (s + 0.5f) * deep / n;
                Box(g, "concrete", a.X + ox * u, floor + 0.05f, a.Z + oz * u, ox != 0 ? deep / n - 0.05f : a.W - 0.3f, 0.02f, ox != 0 ? a.D - 0.3f : deep / n - 0.05f, tint * (0.85f - 0.8f * s / n), 0.3f);
            }
        }

        /// <summary>A stairhead in open ground: three low-walled sides under a canopy, open towards the spawn the way comes back to (its
        /// steps down painted dark on its floor: the ground is not cut).</summary>
        private static void Stairhead(Gate g, MapDef map, PlacePlan plan, Rgb lamp, bool clean)
        {
            var a = g.Area;
            var open = Open(a, plan);
            var body = clean ? "painted" : "concrete"; var tint = clean ? C(0xeef0ec) : C(0x9a968c); var steel = C(0x3e4042);
            const float h = 2.7f;
            foreach (var side in new[] { 1, 2, 3, 4 })
            {
                if (side == open) continue;
                var alongX = side is 1 or 3;
                float x = a.X + (side == 2 ? a.W / 2 : side == 4 ? -a.W / 2 : 0), z = a.Z + (side == 1 ? a.D / 2 : side == 3 ? -a.D / 2 : 0);
                Box(g, body, x, 0.55f, z, alongX ? a.W + 0.24f : 0.24f, 1.1f, alongX ? 0.24f : a.D + 0.24f, tint, 1f);
                Box(g, "metal", x, 1.13f, z, alongX ? a.W + 0.3f : 0.3f, 0.06f, alongX ? 0.3f : a.D + 0.3f, steel);
            }
            foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f }) Box(g, "metal", a.X + sx * a.W / 2, h / 2, a.Z + sz * a.D / 2, 0.14f, h, 0.14f, steel);
            Box(g, clean ? "painted" : "tin", a.X, h + 0.06f, a.Z, a.W + 0.7f, 0.12f, a.D + 0.7f, tint);
            float ox = open == 2 ? 1 : open == 4 ? -1 : 0, oz = open == 1 ? 1 : open == 3 ? -1 : 0;
            Tube(g, a.X + ox * (a.W / 2 + 0.36f), h + 0.06f, a.Z + oz * (a.D / 2 + 0.36f), ox != 0 ? 0.07f : a.W * 0.7f, 0.1f, ox != 0 ? a.D * 0.7f : 0.07f, lamp);
            Steps(g, open, 0f, C(0x8a867e));
            g.X = a.X; g.Z = a.Z; g.W = a.W; g.D = a.D; g.H = h;
        }

        /// <summary>A way inside a room: its floor edged in warning paint, its steps between, a lamp at each of its far corners.</summary>
        private static void Threshold(Gate g, PlacePlan plan, float floor, Rgb lamp)
        {
            var a = g.Area; var paint = C(0xb8902c); var open = Open(a, plan);
            foreach (var s in new[] { -1f, 1f })
            {
                Box(g, "painted", a.X, floor + 0.015f, a.Z + s * (a.D / 2 - 0.12f), a.W, 0.03f, 0.14f, paint, 1f);
                Box(g, "painted", a.X + s * (a.W / 2 - 0.12f), floor + 0.015f, a.Z, 0.14f, 0.03f, a.D, paint, 1f);
            }
            Steps(g, open, floor - 0.02f, C(0x8a867e));
            float ox = open == 2 ? 1 : open == 4 ? -1 : 0, oz = open == 1 ? 1 : open == 3 ? -1 : 0;
            foreach (var s in new[] { -1f, 1f })
            {
                float x = a.X - ox * (a.W / 2 - 0.12f) + (ox == 0 ? s * (a.W / 2 - 0.12f) : 0), z = a.Z - oz * (a.D / 2 - 0.12f) + (oz == 0 ? s * (a.D / 2 - 0.12f) : 0);
                Box(g, "metal", x, floor + 0.5f, z, 0.1f, 1f, 0.1f, C(0x3e4042));
                Tube(g, x, floor + 1.06f, z, 0.12f, 0.12f, 0.12f, lamp);
            }
            g.X = a.X; g.Z = a.Z; g.W = a.W; g.D = a.D; g.H = 0.1f;
        }
    }
}
