using System;
using System.Collections.Generic;
using System.Linq;

namespace SecondFace.Core.World
{
    /// <summary>
    /// Where the people of a place sit (V197): a spot whose name says so (<c>*_sit</c>) has the chair nearest it in the same room, each chair
    /// to one spot; where no chair is near, a stool stands on the spot itself (<see cref="PlaceDress"/> puts it there), turned to what one would
    /// sit by: a fire, a table, somebody else, else out from the wall behind. To 2026-12-28 nobody of a place ever sat: they stood at their
    /// sitting spots as at any other.
    /// </summary>
    public static class Sitting
    {
        /// <summary>How far a spot's chair may be from it (m), and how near what a stool is turned to.</summary>
        public const float ChairWithin = 3f, ByWithin = 4f, WallWithin = 3f;
        /// <summary>How high one sits over the floor (m): the maps' one chair (its mesh), and the dressing's stool (<see cref="DressKit"/>).</summary>
        public const float ChairTop = 0.48f, StoolTop = 0.44f;

        public sealed class Seat
        {
            /// <summary>The spot it is for, and its chair's marker (null: a stool of its own).</summary>
            public string Spot, Chair;
            /// <summary>The seat's middle, and the way the sitter faces (degrees, as a body's: 0 is +z).</summary>
            public float X, Z, Yaw;
            public bool Stool => Chair == null;
        }

        /// <summary>Whether a spot is one to sit at, by its name.</summary>
        public static bool Is(string spot) => spot != null && spot.EndsWith("_sit", StringComparison.Ordinal);

        private static readonly HashSet<string> By = new() { "table", "counter", "stove", "campfire", "fire_barrel", "desk", "workbench", "terminal" };

        /// <summary>Every seat of a place's sitting spots, the same every time.</summary>
        public static List<Seat> Of(PlacePlan plan)
        {
            var spots = plan.Markers.Where(m => m.Kind == "spot" && Is(m.Id)).OrderBy(m => m.Id, StringComparer.Ordinal).ToList();
            var seats = new List<Seat>();
            if (spots.Count == 0) return seats;
            int Room(float x, float z) { var k = plan.TileAt(x, z); return k < 0 ? -1 : plan.RoomAt[k]; }
            // (a chair the story has something to say about is that story's)
            var told = new HashSet<string>(plan.Markers.Where(m => m.Kind is "talk" or "container").Select(m => m.Id));
            var chairs = plan.Markers.Where(m => m.Kind == "seat" && !told.Contains(m.Id)).ToList();
            var pairs = new List<(float D, int S, int C)>();
            for (var s = 0; s < spots.Count; s++)
                for (var c = 0; c < chairs.Count; c++)
                {
                    var d = Far(spots[s].X, spots[s].Z, chairs[c].X, chairs[c].Z);
                    if (d <= ChairWithin && Room(spots[s].X, spots[s].Z) == Room(chairs[c].X, chairs[c].Z)) pairs.Add((d, s, c));
                }
            var given = new Dictionary<int, int>(); var taken = new HashSet<int>();
            foreach (var (_, s, c) in pairs.OrderBy(p => p.D).ThenBy(p => p.S).ThenBy(p => p.C))
                if (!given.ContainsKey(s) && taken.Add(c)) given[s] = c;
            for (var s = 0; s < spots.Count; s++)
                seats.Add(given.TryGetValue(s, out var c)
                    ? new Seat { Spot = spots[s].Id, Chair = chairs[c].Id, X = chairs[c].X, Z = chairs[c].Z, Yaw = Turn(chairs[c].Yaw + 180f) }
                    : new Seat { Spot = spots[s].Id, X = spots[s].X, Z = spots[s].Z, Yaw = Facing(plan, spots[s], Room) });
            return seats;
        }

        private static float Facing(PlacePlan plan, PlacePlan.Marker spot, Func<float, float, int> room)
        {
            var here = room(spot.X, spot.Z);
            (float X, float Z)? Nearest(IEnumerable<(float X, float Z)> of) =>
                of.Select(p => (P: p, D: Far(p.X, p.Z, spot.X, spot.Z))).Where(p => p.D > 0.3f && p.D <= ByWithin && room(p.P.X, p.P.Z) == here)
                    .OrderBy(p => p.D).ThenBy(p => p.P.X).ThenBy(p => p.P.Z).Select(p => ((float, float)?)p.P).FirstOrDefault();
            var to = Nearest(plan.Items.Where(i => By.Contains(i.Kind)).Select(i => (i.X, i.Z)))
                     ?? Nearest(plan.Markers.Where(m => m != spot && m.Kind is "npc" or "spot").Select(m => (m.X, m.Z)));
            if (to is { } t) return Turn(Deg(t.X - spot.X, t.Z - spot.Z));
            // out from the nearest wall
            var least = WallWithin; var yaw = 180f;
            foreach (var w in plan.Walls)
            {
                float dx = w.Bx - w.Ax, dz = w.Bz - w.Az, l = dx * dx + dz * dz;
                var k = l < 1e-6f ? 0f : Math.Clamp(((spot.X - w.Ax) * dx + (spot.Z - w.Az) * dz) / l, 0f, 1f);
                float x = w.Ax + dx * k, z = w.Az + dz * k, d = Far(x, z, spot.X, spot.Z);
                if (d < least && d > 0.05f) { least = d; yaw = Turn(Deg(spot.X - x, spot.Z - z)); }
            }
            return yaw;
        }

        private static float Far(float ax, float az, float bx, float bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));
        private static float Deg(float x, float z) => (float)(Math.Atan2(x, z) * 180 / Math.PI);
        private static float Turn(float a) { a %= 360f; return a < 0 ? a + 360f : a; }
    }
}
