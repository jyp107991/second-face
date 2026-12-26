using System;
using System.Collections.Generic;
using System.Linq;

namespace SecondFace.Core.World
{
    /// <summary>
    /// What stops a shot and an eye in a built place, as boxes: one rule for all that stands there, no list of names. What a body
    /// has to walk round, is solid, <see cref="High"/> or more over the ground and <see cref="Wide"/> or more across, stops them;
    /// what is lower, thinner or soft (cloth, leaves, net, a wire fence) does not. The walls with their windows open, the
    /// masses, the pieces the city's and the regions' kits make, a tree's trunk, and what lies about (<see cref="PlaceDress"/>); the
    /// kits' own models bring a collider with them. Only what stands within a person's reach of the walk counts, and boxes that lie
    /// in each other or go on from each other are one.
    /// </summary>
    public static class PlaceCover
    {
        /// <summary>The least that stops a shot (m): the fight looks for cover at 0.7 and at 1.45, an eye is at 1.5.</summary>
        public const float High = 0.8f, Wide = 0.6f;
        /// <summary>Nothing whose foot is over this is in a shot's way.</summary>
        private const float Eye = 1.5f;
        /// <summary>The walk within this of a box makes it count.</summary>
        private const float Beside = 0.9f;

        /// <summary>The boxes of a map as it is built. <paramref name="walk"/> is the walk without dressing.</summary>
        public static List<DressKit.Solid> Of(PlacePlan plan, PlaceReach walk, CityKit.City city, RegionKit.Region country, IEnumerable<CityKit.Piece> gates, IEnumerable<DressKit.Solid> dressing)
        {
            var all = new List<DressKit.Solid>();
            void Add(float x, float z, float sx, float sz, float yaw, float y0, float y1)
            {
                if (y1 < High || y0 > Eye || Math.Max(sx, sz) < Wide) return;
                y0 = Math.Max(y0 < 0.3f ? 0f : y0, 0f); y1 = Math.Min(y1, 4f);
                // (its turn to a quarter: a box and its quarter turn are the same box)
                yaw = ((yaw % 180f) + 180f) % 180f; if (yaw >= 90f) { yaw -= 90f; (sx, sz) = (sz, sx); } if (yaw > 89.5f) { yaw = 0f; (sx, sz) = (sz, sx); } else if (yaw < 0.5f) yaw = 0f;
                var s = new DressKit.Solid { X = x, Z = z, Y = (y0 + y1) / 2, Sx = Math.Max(sx, 0.06f), Sz = Math.Max(sz, 0.06f), Sy = y1 - y0, Yaw = yaw, Walk = true };
                if (Met(walk, s)) all.Add(s);
            }
            foreach (var m in plan.Masses) Add((m.X0 + m.X1) / 2, (m.Z0 + m.Z1) / 2, m.X1 - m.X0, m.Z1 - m.Z0, 0, 0, m.Height);
            if (city == null)
                foreach (var w in plan.Walls)
                {
                    float l = w.Length, half = CityKit.Thickness(w.Kind) / 2; if (l < 1e-3f) continue;
                    float dx = (w.Bx - w.Ax) / l, dz = (w.Bz - w.Az) / l; var yaw = (float)(Math.Atan2(-dz, dx) * 180 / Math.PI); var from = -half;
                    void Part(float s0, float s1, float y0, float y1) { if (s1 - s0 > 0.05f) Add(w.Ax + dx * (s0 + s1) / 2, w.Az + dz * (s0 + s1) / 2, s1 - s0, half * 2, yaw, y0, y1); }
                    foreach (var o in w.Openings.OrderBy(o => o.At))
                    {
                        Part(from, o.At - o.Width / 2, 0, w.Height);
                        if (o.Kind == PlacePlan.OpeningKind.Window) Part(o.At - o.Width / 2, o.At + o.Width / 2, 0, o.Sill);
                        from = o.At + o.Width / 2;
                    }
                    Part(from, l + half, 0, w.Height);
                }
            if (country == null && city == null)
                foreach (var f in plan.Fences.Where(f => f.Room < 0 && f.Kind is "concrete" or "brick" or "metal"))
                {
                    float l = Math.Max(1e-3f, f.Length), dx = (f.Bx - f.Ax) / l, dz = (f.Bz - f.Az) / l; var yaw = (float)(Math.Atan2(-dz, dx) * 180 / Math.PI);
                    foreach (var (s0, s1) in f.Stretches()) Add(f.Ax + dx * (s0 + s1) / 2, f.Az + dz * (s0 + s1) / 2, s1 - s0, 0.3f, yaw, 0, f.Height);
                }
            // (the scanned models of the country bring no collider: a rock by its box, a tree by its trunk, as the walk has them)
            for (var k = 0; city == null && k < plan.Items.Count; k++)
            {
                var it = plan.Items[k]; var model = PlaceKinds.For(plan.Id, it.Kind, it.Id);
                if (model == null || !model.Path.StartsWith(PlaceKinds.Nature, StringComparison.Ordinal)) continue;
                var (x, z, yaw) = country != null && country.Items.TryGetValue(k, out var moved) ? (moved.X, moved.Z, moved.Yaw) : (it.X, it.Z, it.Yaw); var s = model.Scale * it.Scale;
                float c = (float)Math.Cos(yaw * Math.PI / 180), n = (float)Math.Sin(yaw * Math.PI / 180), mx = (model.X0 + model.X1) / 2 * s, mz = (model.Z0 + model.Z1) / 2 * s;
                Add(x + mx * c + mz * n, z - mx * n + mz * c, (model.X1 - model.X0) * s, (model.Z1 - model.Z0) * s, yaw, 0, model.Height * s);
            }
            foreach (var e in country?.Extras ?? new List<RegionKit.Extra>()) if (e.Library is "pine" or "fir" or "broadleaf") Add(e.X, e.Z, 0.6f, 0.6f, 0, 0, 3f);
            foreach (var p in (city != null ? city.Pieces : country != null ? country.Pieces : new List<CityKit.Piece>()).Concat(gates ?? Enumerable.Empty<CityKit.Piece>()))
            {
                if (p.Y1 < High || p.Y0 > Eye || Thin(p)) continue;
                if (Math.Abs(p.Pitch) > 0.1f) { var b = p.Bounds(); Add((b.X0 + b.X1) / 2, (b.Z0 + b.Z1) / 2, b.X1 - b.X0, b.Z1 - b.Z0, 0, b.Y0, b.Y1); continue; }
                Add(p.X, p.Z, p.SX, p.SZ, p.Yaw, p.Y0, p.Y1);
            }
            foreach (var d in dressing ?? Enumerable.Empty<DressKit.Solid>())
                if (d.Walk && !d.Soft) Add(d.X, d.Z, d.Sx, d.Sz, d.Yaw, d.Y - d.Sy / 2, d.Y + d.Sy / 2);
            return Joined(all);
        }

        /// <summary>What is seen through (a wire mesh, a lit pane, a single face): what a kit's piece is made of says it.</summary>
        private static bool Thin(CityKit.Piece p) => p.Hung || p.Key == "grate" || p.Pattern == CityKit.Pattern.Pane || p.Shape == CityKit.Shape.Quad;

        /// <summary>Whether anybody can stand beside it.</summary>
        private static bool Met(PlaceReach walk, in DressKit.Solid s)
        {
            float c = Math.Abs((float)Math.Cos(s.Yaw * Math.PI / 180)), n = Math.Abs((float)Math.Sin(s.Yaw * Math.PI / 180));
            float hx = (s.Sx * c + s.Sz * n) / 2 + Beside, hz = (s.Sx * n + s.Sz * c) / 2 + Beside;
            var (ox, oz) = walk.Middle(0); const float G = PlaceReach.Cell;
            int i0 = Math.Max(0, (int)Math.Ceiling((s.X - hx - ox) / G)), i1 = Math.Min(walk.Columns - 1, (int)Math.Floor((s.X + hx - ox) / G));
            int j0 = Math.Max(0, (int)Math.Ceiling((s.Z - hz - oz) / G)), j1 = Math.Min(walk.Rows - 1, (int)Math.Floor((s.Z + hz - oz) / G));
            for (var j = j0; j <= j1; j++)
                for (var i = i0; i <= i1; i++)
                {
                    var k = j * walk.Columns + i; if (walk.ZoneAt(k) == 0) continue;
                    var (x, z) = walk.Middle(k); if (DressKit.Off(s, x, z) <= Beside) return true;
                }
            return false;
        }

        /// <summary>The same with what lies in another left out and what goes on from another joined to it.</summary>
        public static List<DressKit.Solid> Joined(List<DressKit.Solid> boxes)
        {
            const float Slack = 0.08f, Cell = 4f;
            var live = boxes.OrderByDescending(b => b.Sx * b.Sz * b.Sy).ToList(); var again = true;
            for (var round = 0; again && round < 8; round++)
            {
                again = false;
                var by = new Dictionary<(int, int), List<int>>(); var gone = new bool[live.Count];
                IEnumerable<(int, int)> Cells(DressKit.Solid b)
                {
                    float r = (float)Math.Sqrt(b.Sx * b.Sx + b.Sz * b.Sz) / 2 + Slack;
                    for (var j = (int)Math.Floor((b.Z - r) / Cell); j <= (int)Math.Floor((b.Z + r) / Cell); j++) for (var i = (int)Math.Floor((b.X - r) / Cell); i <= (int)Math.Floor((b.X + r) / Cell); i++) yield return (i, j);
                }
                for (var k = 0; k < live.Count; k++)
                {
                    var b = live[k]; var taken = false;
                    foreach (var o in Cells(b).SelectMany(c => by.TryGetValue(c, out var l) ? l : Enumerable.Empty<int>()).Distinct().ToList())
                    {
                        if (gone[o]) continue;
                        // (a window's ledge, a hand high, stands out of its wall by ten centimetres. It is left out on purpose: the wall under it
                        // stops the same shot, and counted beside it the ledges were 1 to 113 boxes on fifteen maps, 83 in one cell of the
                        // terraces where 80 is the most. Nothing a body can stand behind went with them; docs/COMBAT.md, Geometry)
                        if (Within(b, live[o], b.Sy < 0.1f ? 0.12f : Slack)) { taken = true; break; }
                        if (!Join(live[o], b, Slack, out var one)) continue;
                        gone[o] = true; b = one; again = true;
                    }
                    if (taken) { gone[k] = true; continue; }
                    live[k] = b;
                    foreach (var c in Cells(b)) { if (!by.TryGetValue(c, out var l)) by[c] = l = new List<int>(); l.Add(k); }
                }
                live = live.Where((_, k) => !gone[k]).ToList();
            }
            return live;
        }

        // --- kept with a place ---------------------------------------------------------------------------------------------

        /// <summary>A box in 14 bytes: its middle and its size in centimetres, its turn in hundredths of a degree.</summary>
        public const int Bytes = 14;

        public static byte[] Pack(IReadOnlyList<DressKit.Solid> boxes)
        {
            var b = new byte[boxes.Count * Bytes];
            for (var k = 0; k < boxes.Count; k++)
            {
                var t = boxes[k]; var at = k * Bytes;
                void S(int i, float v) { var n = (int)Math.Round(v); b[at + i] = (byte)n; b[at + i + 1] = (byte)(n >> 8); }
                S(0, t.X * 100); S(2, t.Y * 100); S(4, t.Z * 100); S(6, t.Sx * 100); S(8, t.Sy * 100); S(10, t.Sz * 100); S(12, t.Yaw * 100);
            }
            return b;
        }

        public static DressKit.Solid Unpack(byte[] b, int k)
        {
            var at = k * Bytes; int U(int i) => b[at + i] | b[at + i + 1] << 8; float S(int i) => (short)U(i) / 100f;
            return new DressKit.Solid { X = S(0), Y = S(2), Z = S(4), Sx = U(6) / 100f, Sy = U(8) / 100f, Sz = U(10) / 100f, Yaw = U(12) / 100f, Walk = true };
        }

        private static bool Within(in DressKit.Solid a, in DressKit.Solid b, float slack)
        {
            if (a.Y + a.Sy / 2 > b.Y + b.Sy / 2 + slack || a.Y - a.Sy / 2 < b.Y - b.Sy / 2 - slack) return false;
            float c = (float)Math.Cos(a.Yaw * Math.PI / 180), s = (float)Math.Sin(a.Yaw * Math.PI / 180);
            foreach (var (u, v) in new[] { (-1, -1), (-1, 1), (1, -1), (1, 1) })
            {
                float x = u * a.Sx / 2, z = v * a.Sz / 2;
                if (DressKit.Off(b, a.X + x * c + z * s, a.Z - x * s + z * c) > slack) return false;
            }
            return true;
        }

        /// <summary>Two boxes of one turn, as wide and as high as each other, that touch end to end.</summary>
        private static bool Join(in DressKit.Solid a, in DressKit.Solid b, float slack, out DressKit.Solid one)
        {
            one = a;
            if (Math.Abs(a.Yaw - b.Yaw) > 0.5f) return false;
            // (over the eye how high it goes on makes no difference)
            float ta = Math.Min(a.Y + a.Sy / 2, 2f), tb = Math.Min(b.Y + b.Sy / 2, 2f), fa = a.Y - a.Sy / 2, fb = b.Y - b.Sy / 2;
            if (Math.Abs(ta - tb) > slack || Math.Abs(fa - fb) > slack) return false;
            float c = (float)Math.Cos(a.Yaw * Math.PI / 180), s = (float)Math.Sin(a.Yaw * Math.PI / 180), dx = b.X - a.X, dz = b.Z - a.Z, lx = dx * c - dz * s, lz = dx * s + dz * c;
            float x0 = -a.Sx / 2, x1 = a.Sx / 2, z0 = -a.Sz / 2, z1 = a.Sz / 2, u0 = lx - b.Sx / 2, u1 = lx + b.Sx / 2, v0 = lz - b.Sz / 2, v1 = lz + b.Sz / 2;
            var alongX = Math.Abs(z0 - v0) <= slack && Math.Abs(z1 - v1) <= slack && u0 <= x1 + slack && u1 >= x0 - slack;
            var alongZ = Math.Abs(x0 - u0) <= slack && Math.Abs(x1 - u1) <= slack && v0 <= z1 + slack && v1 >= z0 - slack;
            if (!alongX && !alongZ) return false;
            x0 = Math.Min(x0, u0); x1 = Math.Max(x1, u1); z0 = Math.Min(z0, v0); z1 = Math.Max(z1, v1);
            float mx = (x0 + x1) / 2, mz = (z0 + z1) / 2, y0 = Math.Min(fa, fb), y1 = Math.Max(a.Y + a.Sy / 2, b.Y + b.Sy / 2);
            one.X = a.X + mx * c + mz * s; one.Z = a.Z - mx * s + mz * c; one.Sx = x1 - x0; one.Sz = z1 - z0; one.Y = (y0 + y1) / 2; one.Sy = y1 - y0;
            return true;
        }
    }
}
