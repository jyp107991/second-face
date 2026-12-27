using System;
using System.Collections.Generic;

namespace SecondFace.Core.World
{
    /// <summary>
    /// What people stand on in a built place that is not the country's own ground: its rooms' floors, which lie over it, a deck or
    /// a bridge over water, the floor of a pool that is waded, and in a map standing clear of the world (<see cref="PlaceCells"/>) all of its ground, for there is no other. As flat
    /// sheets, each of one floor, at the height it is drawn: what a foot, a fallen body, a dropped thing and a finger come to rest on.
    /// (Until 2026-12-27 nothing in a room was solid: the feet found the earth under the boards and stood 15 cm in the floor.)
    /// </summary>
    public static class PlaceFloor
    {
        /// <summary>How high a deck's boards lie over the place's ground (Core RegionKit.Decks: a slab 26 cm thick about -11 cm).</summary>
        public const float Deck = 0.02f;
        /// <summary>A city's bridge, its grating flush with the street (Core CityKit, the tiles over a channel).</summary>
        public const float Bridge = -0.03f;
        /// <summary>A pool no deeper than this is waded: people stand on its floor.</summary>
        private const float Waded = 0.6f;

        /// <summary>A sheet: of what the map calls its floor, its corners in the map's metres and how high its top is.</summary>
        public readonly struct Sheet
        {
            public readonly string Floor; public readonly float X0, Z0, X1, Z1, Top;
            public Sheet(string floor, float x0, float z0, float x1, float z1, float top) { Floor = floor; X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; Top = top; }
        }

        /// <summary>The sheets of a map as it is built (<paramref name="cell"/> null on the world's surface).</summary>
        public static List<Sheet> Of(PlacePlan plan, CityKit.City city, RegionKit.Region country, PlaceCells.Cell cell)
        {
            var list = new List<Sheet>();
            foreach (var room in plan.Rooms)
                foreach (var (floor, x0, z0, x1, z1) in plan.Floored(room))
                    if (floor != "water") list.Add(new Sheet(floor, x0, z0, x1, z1, CityKit.FloorTop(room)));
            bool Is(bool[] of, int k) => of != null && of[k];
            bool Open(int k) => plan.RoomAt[k] < 0 && !plan.Void[k];
            Sheets(plan, k => Open(k) && Is(country?.Deck, k) ? plan.Floors[k] ?? plan.Ground[k] ?? "wood" : null, Deck, list);
            Sheets(plan, k => Open(k) && Is(city?.Bridge, k) ? "grate" : null, Bridge, list);
            if (city != null) foreach (var p in city.Pools) if (!p.Void && p.Floor > -Waded) list.Add(new Sheet("water", p.X0, p.Z0, p.X1, p.Z1, p.Floor));
            // (under the ground every tile but water stands on the slab, a wall's too; over it only what is floored)
            if (cell != null)
                Sheets(plan, k => !Open(k) || plan.Water[k] > 0 || Is(country?.Deck, k) || Is(country?.Wet, k) || Is(city?.Wet, k) || Is(city?.Bridge, k) || plan.Ground[k] == "water" ? null
                    : plan.Ground[k] ?? (cell.Below ? "concrete" : null), 0f, list);
            return list;
        }

        /// <summary>The tiles of one floor side by side as the fewest rectangles found row by row.</summary>
        private static void Sheets(PlacePlan plan, Func<int, string> floor, float top, List<Sheet> into)
        {
            int n = plan.Columns, m = plan.Rows; var of = new string[n * m];
            for (var k = 0; k < of.Length; k++) of[k] = floor(k);
            for (var j = 0; j < m; j++)
                for (var i = 0; i < n; i++)
                {
                    var f = of[j * n + i]; if (f == null) continue;
                    var i1 = i; while (i1 + 1 < n && of[j * n + i1 + 1] == f) i1++;
                    var j1 = j;
                    for (; j1 + 1 < m; j1++) { var whole = true; for (var x = i; x <= i1 && whole; x++) whole = of[(j1 + 1) * n + x] == f; if (!whole) break; }
                    for (var y = j; y <= j1; y++) for (var x = i; x <= i1; x++) of[y * n + x] = null;
                    var (ax, az) = plan.Centre(i - 0.5, j1 + 0.5); var (bx, bz) = plan.Centre(i1 + 0.5, j - 0.5);
                    into.Add(new Sheet(f, ax, az, bx, bz, top));
                }
        }
    }
}
