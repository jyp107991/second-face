using System;
using System.Collections.Generic;

namespace SecondFace.Core.Combat
{
    /// <summary>
    /// The walkable ground as baked (A1, ruling 3 of 2026-12-03): a navigation mesh's own triangles (exact: no sampling) over a box, in world
    /// coordinates (a rebase leaves it true), bucketed by metre. An end is standable on a triangle under it whose height is within
    /// <see cref="Reach"/> of the unit's ground (the nearest such); off it, its nearest point on such a triangle within <see cref="Reach"/>,
    /// 1 mm inside. Pure geometry (ruled 2026-12-03 22:0xZ: moved here unchanged from the fight's own field, Game's Combat, so it is tested
    /// under Unity and dotnet alike; the same arithmetic in the same order). A query allocates nothing (ruled 21:5xZ: the triangles it has
    /// looked at are marked by a generation stamp, allocated once with the field, where a set was made per query). Queries run on the main
    /// thread only, one at a time (the fight's): the stamps are the field's own.
    /// </summary>
    public sealed class WalkGround
    {
        /// <summary>How far an off end looks for ground, and how far above or below the unit's ground a floor counts (MeshUnder's reach).</summary>
        public const float Reach = 3f;
        private const double Cell = 1.0, Inset = 0.001, Eps = 1e-9;
        private readonly List<double> _v = new();   // x, y, z per corner (world x and z, the mesh's y)
        private readonly List<int> _t = new();       // three corners per triangle
        private readonly Dictionary<long, List<int>> _cells = new();
        private readonly double _x0, _z0, _x1, _z1;
        /// <summary>Each triangle's stamp: the last query that looked at it (see the summary).</summary>
        private readonly int[] _seen;
        private int _q;
        public int Triangles => _t.Count / 3;

        /// <summary>(R2, ruled 2026-12-03 21:05Z) Managed sizes on Unity's 64-bit Mono, for structural estimates: an object's header 16 B; an
        /// array's 32 B (its header, bounds and length); a List's object 32 B; a Dictionary's 80 B, its entries counted at its count (a floor:
        /// its capacity is the next prime up).</summary>
        public const long ObjBytes = 16, ArrayHeadBytes = 32, ListObjBytes = 32, DictObjBytes = 80;
        public static long ArrayBytes(long n, long each) => ArrayHeadBytes + n * each;
        public static long ListBytes(int capacity, long each) => ListObjBytes + ArrayBytes(capacity, each);

        /// <summary>(R2) The field's structure and its managed size, estimated: the corners (3 doubles each), the triangles (3 ints each), the
        /// buckets (the dictionary's entries, 24 B each with the bucket's 4 B, and each bucket's list), the stamps (an int a triangle), all kept;
        /// and the corner map its build left as garbage (16 B an entry with its bucket's 4 B).</summary>
        public int Corners => _v.Count / 3;
        public int Cells => _cells.Count;
        public int CellEntries { get; }
        public long CornerBytes => ListBytes(_v.Capacity, 8);
        public long TriangleBytes => ListBytes(_t.Capacity, 4);
        public long CellBytes { get; }
        public long StampBytes => ArrayBytes(_seen.Length, 4);
        public long KeptBytes => CornerBytes + TriangleBytes + CellBytes + StampBytes;
        public long MapBytes { get; }

        /// <summary>The field over the box (<paramref name="x0"/>, <paramref name="z0"/>)-(<paramref name="x1"/>, <paramref name="z1"/>), world
        /// coordinates: the triangles of <paramref name="indices"/> (three a triangle) whose ground box meets it, their corners read through
        /// <paramref name="corner"/> (corner i of <paramref name="vertexCount"/>: world x, the mesh's y, world z).</summary>
        public WalkGround(int[] indices, int vertexCount, Func<int, (double X, double Y, double Z)> corner, double x0, double z0, double x1, double z1)
        {
            _x0 = x0; _z0 = z0; _x1 = x1; _z1 = z1;
            var ix = indices;
            var map = new Dictionary<int, int>();
            int Corner(int i, (double X, double Y, double Z) p)
            {
                if (map.TryGetValue(i, out var k)) return k;
                k = _v.Count / 3; map[i] = k;
                _v.Add(p.X); _v.Add(p.Y); _v.Add(p.Z);
                return k;
            }
            for (var i = 0; i + 2 < ix.Length; i += 3)
            {
                int ia = ix[i], ib = ix[i + 1], ic = ix[i + 2];
                if ((uint)ia >= (uint)vertexCount || (uint)ib >= (uint)vertexCount || (uint)ic >= (uint)vertexCount)
                    throw new ArgumentOutOfRangeException(nameof(indices), $"triangle {i / 3}: a corner past the {vertexCount} given");
                var a = corner(ia); var b = corner(ib); var c = corner(ic);
                // (the min and max of the world coordinates: the world's x is the mesh's plus the origin's, so they are the old field's
                // world coordinates of the mesh's min and max, bit for bit)
                double mnx = Math.Min(a.X, Math.Min(b.X, c.X)), mxx = Math.Max(a.X, Math.Max(b.X, c.X));
                double mnz = Math.Min(a.Z, Math.Min(b.Z, c.Z)), mxz = Math.Max(a.Z, Math.Max(b.Z, c.Z));
                if (mxx < x0 || mnx > x1 || mxz < z0 || mnz > z1) continue;
                var n = _t.Count / 3;
                _t.Add(Corner(ia, a)); _t.Add(Corner(ib, b)); _t.Add(Corner(ic, c));
                for (var cx = Key1(Math.Max(mnx, x0)); cx <= Key1(Math.Min(mxx, x1)); cx++)
                for (var cz = Key1(Math.Max(mnz, z0)); cz <= Key1(Math.Min(mxz, z1)); cz++)
                {
                    var key = Key(cx, cz);
                    if (!_cells.TryGetValue(key, out var l)) _cells[key] = l = new List<int>(4);
                    l.Add(n);
                }
            }
            _seen = new int[_t.Count / 3];
            // (R2: the estimate, once, from the structure built)
            long cells = DictObjBytes + _cells.Count * (24L + 4L); var entries = 0;
            foreach (var l in _cells.Values) { cells += ListBytes(l.Capacity, 4); entries += l.Count; }
            CellBytes = cells; CellEntries = entries;
            MapBytes = DictObjBytes + map.Count * (16L + 4L);
        }


        private static int Key1(double v) => (int)Math.Floor(v / Cell);
        private static long Key(int cx, int cz) => ((long)cx << 32) ^ (uint)cz;

        private (double X, double Y, double Z) V(int corner) => (_v[3 * corner], _v[3 * corner + 1], _v[3 * corner + 2]);

        /// <summary>The point's barycentric weights in the triangle's ground plane (false when the triangle has no area there).</summary>
        private bool Bary(int n, double x, double z, out double wa, out double wb, out double wc)
        {
            var (ax, _, az) = V(_t[3 * n]); var (bx, _, bz) = V(_t[3 * n + 1]); var (cx, _, cz) = V(_t[3 * n + 2]);
            var den = (bz - cz) * (ax - cx) + (cx - bx) * (az - cz);
            wa = wb = wc = 0;
            if (Math.Abs(den) < 1e-12) return false;
            wa = ((bz - cz) * (x - cx) + (cx - bx) * (z - cz)) / den;
            wb = ((cz - az) * (x - cx) + (ax - cx) * (z - cz)) / den;
            wc = 1 - wa - wb;
            return true;
        }

        private double HeightAt(int n, double wa, double wb, double wc) => wa * V(_t[3 * n]).Y + wb * V(_t[3 * n + 1]).Y + wc * V(_t[3 * n + 2]).Y;

        private static (double X, double Z) OnSegment(double px, double pz, double ax, double az, double bx, double bz)
        {
            double dx = bx - ax, dz = bz - az, l2 = dx * dx + dz * dz;
            var s = l2 < 1e-18 ? 0 : Math.Clamp(((px - ax) * dx + (pz - az) * dz) / l2, 0, 1);
            return (ax + s * dx, az + s * dz);
        }

        /// <summary>True: standable where it is. False: off the ground (<paramref name="sx"/>, <paramref name="sz"/> its nearest point on it,
        /// 1 mm inside; <paramref name="off"/> how far). Null: the field cannot judge it (outside the field, or no ground within reach).</summary>
        public bool? Standable(double x, double z, double y, out double sx, out double sz, out double off)
        {
            // (the query's generation: the first query is 1, so the zeroed stamps never read as seen; on the wrap, the stamps cleared)
            if (++_q == int.MaxValue) { Array.Clear(_seen, 0, _seen.Length); _q = 1; }
            sx = x; sz = z; off = 0;
            if (x < _x0 || x > _x1 || z < _z0 || z > _z1) return null;
            if (_cells.TryGetValue(Key(Key1(x), Key1(z)), out var here))
                foreach (var n in here)
                    if (Bary(n, x, z, out var wa, out var wb, out var wc) && wa >= -Eps && wb >= -Eps && wc >= -Eps
                        && Math.Abs(HeightAt(n, wa, wb, wc) - y) <= Reach) return true;
            var best = double.PositiveInfinity; int bn = -1; double bx0 = x, bz0 = z;
            for (var cx = Key1(x - Reach); cx <= Key1(x + Reach); cx++)
            for (var cz = Key1(z - Reach); cz <= Key1(z + Reach); cz++)
            {
                if (!_cells.TryGetValue(Key(cx, cz), out var l)) continue;
                foreach (var n in l)
                {
                    if (_seen[n] == _q) continue;
                    _seen[n] = _q;
                    var (ax, _, az) = V(_t[3 * n]); var (bx, _, bz) = V(_t[3 * n + 1]); var (ccx, _, ccz) = V(_t[3 * n + 2]);
                    (double X, double Z) q;
                    if (Bary(n, x, z, out var wa, out var wb, out var wc) && wa >= -Eps && wb >= -Eps && wc >= -Eps) q = (x, z);
                    else
                    {
                        q = OnSegment(x, z, ax, az, bx, bz);
                        var q2 = OnSegment(x, z, bx, bz, ccx, ccz); if (D2(q2) < D2(q)) q = q2;
                        var q3 = OnSegment(x, z, ccx, ccz, ax, az); if (D2(q3) < D2(q)) q = q3;
                    }
                    var d = Math.Sqrt(D2(q));
                    if (d > Reach || d >= best) continue;
                    if (!Bary(n, q.X, q.Z, out wa, out wb, out wc) || Math.Abs(HeightAt(n, wa, wb, wc) - y) > Reach) continue;
                    best = d; bn = n; bx0 = q.X; bz0 = q.Z;
                }
            }
            double D2((double X, double Z) q) => (q.X - x) * (q.X - x) + (q.Z - z) * (q.Z - z);
            if (bn < 0) return null;
            // (1 mm inside, toward the triangle's middle)
            var (mx, _, mz) = V(_t[3 * bn]); var (nx, _, nz) = V(_t[3 * bn + 1]); var (ox, _, oz) = V(_t[3 * bn + 2]);
            double gx = (mx + nx + ox) / 3 - bx0, gz = (mz + nz + oz) / 3 - bz0, gl = Math.Sqrt(gx * gx + gz * gz);
            var s = gl > 1e-12 ? Math.Min(Inset, gl) / gl : 0;
            sx = bx0 + gx * s; sz = bz0 + gz * s; off = best;
            return false;
        }
    }
}
