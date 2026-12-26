using System;
using System.Collections.Generic;
using System.Linq;

namespace SecondFace.Core.World
{
    /// <summary>
    /// What people walk round, as outlines on the ground. What lies about in a place is some hundred boxes, many of them a hand's breadth
    /// apart: given to the NavMesh one by one they left it ragged with crannies nobody fits into (four times the triangles, and walks that
    /// caught on them). Boxes nobody can pass between are one outline here, drawn tight round what sticks out: a way past
    /// them is as wide as it was.
    /// </summary>
    public sealed class PlaceRound
    {
        /// <summary>A person's half width (as the NavMesh has it), and how much nearer to a box a body beside an outline could have come (m): a notch
        /// between two things that both stick out as far, which is no way to anywhere.</summary>
        public const float Radius = PlaceReach.Radius, Give = 0.2f;
        /// <summary>Things whose feet are further apart than this do not stand on one ground (m).</summary>
        private const float Step = 0.3f;

        /// <summary>The corners, x and z in turn, against the clock seen from above; the ground it stands on.</summary>
        public float[] P; public float Foot;

        private sealed class Group { public readonly List<int> Of = new(); public float[] P; public float Foot; public float X0, Z0, X1, Z1; public bool Gone; }

        /// <summary>The outlines of what is walked round of these boxes.</summary>
        public static List<PlaceRound> Of(IEnumerable<DressKit.Solid> boxes, float give = Give)
        {
            const float Cell = 4f, Apart = 2 * Radius + 0.05f;
            var all = boxes.Where(b => b.Walk).ToList(); var by = new Dictionary<(int, int), List<int>>();
            var groups = new List<Group>();
            for (var k = 0; k < all.Count; k++)
            {
                var g = new Group { P = Corners(all[k]), Foot = all[k].Y - all[k].Sy / 2 }; g.Of.Add(k); Bound(g); groups.Add(g);
                for (var i = At(g.X0); i <= At(g.X1); i++) for (var j = At(g.Z0); j <= At(g.Z1); j++) { if (!by.TryGetValue((i, j), out var l)) by[(i, j)] = l = new List<int>(); l.Add(k); }
            }
            int At(float v) => (int)Math.Floor(v / Cell);
            // how far a point is from the nearest box
            float Off(float x, float z)
            {
                var least = 9f;
                for (var i = At(x - 1f); i <= At(x + 1f); i++) for (var j = At(z - 1f); j <= At(z + 1f); j++) if (by.TryGetValue((i, j), out var l)) foreach (var k in l) least = Math.Min(least, DressKit.Off(all[k], x, z));
                return least;
            }
            // the nearest two first, again and again, until no two make one
            for (var again = true; again;)
            {
                again = false;
                var near = new List<(float D, int A, int B)>(); var cells = new Dictionary<(int, int), List<int>>();
                for (var a = 0; a < groups.Count; a++)
                    for (var i = At(groups[a].X0 - Apart); i <= At(groups[a].X1 + Apart); i++)
                        for (var j = At(groups[a].Z0 - Apart); j <= At(groups[a].Z1 + Apart); j++) { if (!cells.TryGetValue((i, j), out var l)) cells[(i, j)] = l = new List<int>(); l.Add(a); }
                var seen = new HashSet<(int, int)>();
                foreach (var l in cells.OrderBy(c => c.Key).Select(c => c.Value))
                    for (var i = 0; i < l.Count; i++)
                        for (var j = i + 1; j < l.Count; j++)
                        {
                            Group a = groups[l[i]], b = groups[l[j]];
                            if (a.X0 > b.X1 + Apart || b.X0 > a.X1 + Apart || a.Z0 > b.Z1 + Apart || b.Z0 > a.Z1 + Apart || Math.Abs(a.Foot - b.Foot) > Step || !seen.Add((l[i], l[j]))) continue;
                            var d = Between(a.P, b.P); if (d < Apart) near.Add((d, l[i], l[j]));
                        }
                foreach (var (_, i, j) in near.OrderBy(n => n.D).ThenBy(n => n.A).ThenBy(n => n.B))
                {
                    Group a = groups[i], b = groups[j]; if (a.Gone || b.Gone) continue;
                    var hull = Hull(a.P.Concat(b.P).ToArray()); if (!Fits(hull, Off, give)) continue;
                    var one = new Group { P = hull, Foot = Math.Min(a.Foot, b.Foot) }; one.Of.AddRange(a.Of); one.Of.AddRange(b.Of); Bound(one);
                    // (its place among the rest is a's: the next round goes on from it)
                    a.Gone = b.Gone = true; groups.Add(one); again = true;
                }
                groups.RemoveAll(g => g.Gone);
            }
            return groups.Select(g => new PlaceRound { P = g.P, Foot = g.Foot }).ToList();
        }

        /// <summary>No body goes in anywhere over the outline's sides (they are within its half width of a box all along), and one that stands off a side
        /// by its half width could have come no nearer to a box than <see cref="Give"/>.</summary>
        private static bool Fits(float[] p, Func<float, float, float> off, float give)
        {
            for (int k = 0, n = p.Length; k < n; k += 2)
            {
                float ax = p[k], az = p[k + 1], bx = p[(k + 2) % n], bz = p[(k + 3) % n], dx = bx - ax, dz = bz - az, l = (float)Math.Sqrt(dx * dx + dz * dz);
                if (l < 0.02f) continue;
                float ox = dz / l * Radius, oz = -dx / l * Radius; var steps = Math.Max(2, (int)Math.Ceiling(l / 0.08f));
                for (var s = 0; s <= steps; s++) { float x = ax + dx * s / steps, z = az + dz * s / steps; if (off(x, z) > Radius || off(x + ox, z + oz) > Radius + give) return false; }
            }
            return true;
        }

        private static void Bound(Group g)
        {
            g.X0 = g.Z0 = float.MaxValue; g.X1 = g.Z1 = float.MinValue;
            for (var k = 0; k < g.P.Length; k += 2) { g.X0 = Math.Min(g.X0, g.P[k]); g.X1 = Math.Max(g.X1, g.P[k]); g.Z0 = Math.Min(g.Z0, g.P[k + 1]); g.Z1 = Math.Max(g.Z1, g.P[k + 1]); }
        }

        private static float[] Corners(in DressKit.Solid b)
        {
            float c = (float)Math.Cos(b.Yaw * Math.PI / 180), n = (float)Math.Sin(b.Yaw * Math.PI / 180), hx = b.Sx / 2, hz = b.Sz / 2; var p = new float[8]; var at = 0; var (x, z) = (b.X, b.Z);
            void Add(float lx, float lz) { p[at++] = x + lx * c + lz * n; p[at++] = z - lx * n + lz * c; }
            Add(-hx, -hz); Add(hx, -hz); Add(hx, hz); Add(-hx, hz);
            return p;
        }

        /// <summary>The least convex outline round points (x and z in turn), corners that turn by next to nothing left out.</summary>
        public static float[] Hull(float[] p)
        {
            var q = Enumerable.Range(0, p.Length / 2).Select(k => (X: p[k * 2], Z: p[k * 2 + 1])).OrderBy(v => v.X).ThenBy(v => v.Z).ToList(); var h = new List<(float X, float Z)>();
            void Half(IEnumerable<(float X, float Z)> way)
            {
                var from = h.Count;
                foreach (var v in way)
                {
                    while (h.Count >= from + 2 && Turn(h[^2], h[^1], v) <= 1e-5f) h.RemoveAt(h.Count - 1);
                    h.Add(v);
                }
                h.RemoveAt(h.Count - 1);
            }
            Half(q); Half(Enumerable.Reverse(q));
            return h.SelectMany(v => new[] { v.X, v.Z }).ToArray();
        }

        private static float Turn((float X, float Z) a, (float X, float Z) b, (float X, float Z) c) => (b.X - a.X) * (c.Z - a.Z) - (b.Z - a.Z) * (c.X - a.X);

        /// <summary>Whether a point lies in the outline.</summary>
        public bool Holds(float x, float z) => Holds(P, x, z);
        private static bool Holds(float[] p, float x, float z)
        {
            for (int k = 0, n = p.Length; k < n; k += 2) if ((p[(k + 2) % n] - p[k]) * (z - p[k + 1]) - (p[(k + 3) % n] - p[k + 1]) * (x - p[k]) < 0) return false;
            return true;
        }

        /// <summary>How far a point is from the outline (0 in it).</summary>
        public float Off(float x, float z) => Holds(P, x, z) ? 0f : Edge(P, x, z);
        private static float Edge(float[] p, float x, float z)
        {
            var least = float.MaxValue;
            for (int k = 0, n = p.Length; k < n; k += 2)
            {
                float ax = p[k], az = p[k + 1], dx = p[(k + 2) % n] - ax, dz = p[(k + 3) % n] - az, l = dx * dx + dz * dz, s = l < 1e-9f ? 0 : Math.Clamp(((x - ax) * dx + (z - az) * dz) / l, 0f, 1f);
                float ex = ax + dx * s - x, ez = az + dz * s - z; least = Math.Min(least, ex * ex + ez * ez);
            }
            return (float)Math.Sqrt(least);
        }

        /// <summary>How far two outlines are apart (0 when they meet).</summary>
        private static float Between(float[] a, float[] b)
        {
            // (between two that do not meet the least way ends at a corner of one of them; two that cross with no corner in the other are 0 by their sides)
            var least = float.MaxValue;
            for (var k = 0; k < a.Length; k += 2) { if (Holds(b, a[k], a[k + 1])) return 0; least = Math.Min(least, Edge(b, a[k], a[k + 1])); }
            for (var k = 0; k < b.Length; k += 2) { if (Holds(a, b[k], b[k + 1])) return 0; least = Math.Min(least, Edge(a, b[k], b[k + 1])); }
            return Apart(a, b) || Apart(b, a) ? least : 0f;
        }
        private static bool Apart(float[] a, float[] b)
        {
            for (int k = 0, n = a.Length; k < n; k += 2)
            {
                var outside = true;
                for (var j = 0; outside && j < b.Length; j += 2) outside = (a[(k + 2) % n] - a[k]) * (b[j + 1] - a[k + 1]) - (a[(k + 3) % n] - a[k + 1]) * (b[j] - a[k]) < 0;
                if (outside) return true;
            }
            return false;
        }

        // ---- kept with the place ------------------------------------------------------------------------------------

        /// <summary>Outlines in centimetres: the foot, the number of corners, the corners.</summary>
        public static byte[] Pack(IEnumerable<PlaceRound> all)
        {
            var b = new List<byte>();
            void S(float v) { var n = (short)Math.Clamp((int)Math.Round(v * 100), short.MinValue, short.MaxValue); b.Add((byte)n); b.Add((byte)(n >> 8)); }
            // (the outline taken anew of the rounded corners: a centimetre may dent it)
            foreach (var r in all) { var p = Hull(r.P.Select(v => (float)Math.Round(v * 100) / 100f).ToArray()); S(r.Foot); b.Add((byte)(p.Length / 2)); foreach (var v in p) S(v); }
            return b.ToArray();
        }

        public static IEnumerable<PlaceRound> Unpack(byte[] b)
        {
            for (var o = 0; o + 2 < b.Length;)
            {
                float S(int i) => (short)(b[i] | b[i + 1] << 8) / 100f;
                var r = new PlaceRound { Foot = S(o), P = new float[b[o + 2] * 2] }; o += 3;
                for (var k = 0; k < r.P.Length; k++, o += 2) r.P[k] = S(o);
                yield return r;
            }
        }
    }
}
