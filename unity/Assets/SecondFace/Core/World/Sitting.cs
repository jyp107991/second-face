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

        /// <summary>The pelvis bone over the seat (m) for a body whose own depth is not known: of most it stands some 11 cm over the underside of the thighs, and flesh
        /// gives a little.</summary>
        public const float Pelvis = 0.10f;
        /// <summary>How far into the seat's top the underside comes (m): flesh and cloth give.</summary>
        public const float Gives = 0.015f;
        /// <summary>How much higher everybody's pelvis is put over the chair than over the stool (m): with one depth for both, half the cast read on each sat 2.0 cm
        /// down in the chair and 1.3 cm in the stool (sit record 2, runs 52343857180 and 52344169378).</summary>
        public const float OverChair = 0.005f;

        /// <summary>The pelvis over the seat for one body (m): as far as its own underside hangs under the bone, less what gives. By one height for everybody a woman
        /// of slight build sat 3 cm over her stool and a heavy man 5 cm down in his chair (docs/qa/picks/sitrec2.txt).</summary>
        public static float PelvisOf(string body) => body != null && Depths.TryGetValue(body, out var d) ? Math.Min(0.15f, Math.Max(0.055f, d - Gives)) : Pelvis;

        // How far the underside of each body hangs under its pelvis bone as it sits (cm): the mean of a chair and a stool, read on everybody with the women's
        // pelvis tilted back and the feet where the form has them (SitFiveDepth, runs 52404317591 and 52404847105 for the children, 2026-12-28;
        // docs/qa/picks/sit5.txt). Twelve have the mean of the others of their sex: under them hangs a skirt, a tunic or a coat, not the body.
        private static readonly Dictionary<string, float> Depths = Read(
            "Business_Female_01:13.7 Business_Female_02:13.7 Business_Female_03:12.8 Business_Female_04:11.8 Business_Male_01:14.5 Business_Male_02:14.3 " +
            "Business_Male_03:15.5 Business_Male_04:14.5 Business_Male_05:15.3 Business_Male_06:15.1 Business_Male_07:14.6 Construction_Female_01:14.9 " +
            "Construction_Male_02:15.4 Construction_Male_03:13.1 Construction_Male_05:14.3 Construction_Male_06:15.7 Construction_Male_07:13.4 " +
            "Construction_Male_08:13.9 Female_Adult_01:12.4 Female_Adult_02:12.8 Female_Adult_03:12.8 Female_Adult_04:13.3 Female_Adult_05:12.7 Female_Adult_07:12.6 " +
            "Female_Adult_08:12.2 Female_Adult_09:12.8 Female_Adult_11:12.8 Female_Adult_12:12.7 Female_Adult_13:11.8 Female_Adult_14:12.6 Female_Adult_15:12.8 " +
            "Female_Adult_17:12.6 Female_Child_01:14.1 Gardener_Male_01:14.9 Male_Adult_01:14.8 Male_Adult_02:14.0 Male_Adult_03:13.5 Male_Adult_04:14.7 " +
            "Male_Adult_05:15.8 Male_Adult_06:13.4 Male_Adult_07:13.7 Male_Adult_08:12.7 Male_Adult_09:14.3 Male_Adult_10:13.4 Male_Adult_11:13.0 Male_Adult_12:13.5 " +
            "Male_Adult_13:13.7 Male_Adult_14:12.8 Male_Adult_16:13.2 Male_Adult_20:12.5 Male_Child_01:14.3 Male_Child_02:15.1 Medical_Female_01:12.8 " +
            "Medical_Female_02:12.8 Medical_Female_03:12.8 Medical_Male_01:14.3 Medical_Male_02:15.8 Medical_Male_03:14.3 Police_Male_06:13.7 Police_Male_07:13.0 " +
            "Sports_Female_02:13.6 Sports_Male_04:13.3 Wood_Male_01:12.8 cap_DM01s:15.4 cap_Fire_Male_07n:15.1 cap_MA17k:15.3 cap_Military_Male_02n:15.7 " +
            "cap_Military_Male_03n:14.6 cap_Military_Male_05n:15.4 cap_PM01i:15.5 cap_PM02m:15.8 cap_Pilot_Male_03n:13.8 cap_Police_Male_01n:13.8 " +
            "cap_Police_Male_03n:13.8 cap_Police_Male_04n:16.1 cap_Police_Male_05n:13.8 cap_Security_Male_01n:13.8 rel_FA06k:12.8 rel_FA10k:11.9 rel_MA15s:15.7 " +
            "rel_MA19k:13.6 rel_MA21pk:15.4");
        private static Dictionary<string, float> Read(string rows) => rows.Split(' ').Select(r => r.Split(':'))
            .ToDictionary(r => r[0], r => float.Parse(r[1], System.Globalization.CultureInfo.InvariantCulture) / 100f);
        /// <summary>Whether a body's own depth was read.</summary>
        public static bool Knows(string body) => body != null && Depths.ContainsKey(body);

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
