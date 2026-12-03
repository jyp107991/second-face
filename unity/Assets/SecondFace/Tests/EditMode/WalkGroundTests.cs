using System;
using System.Collections.Generic;
using NUnit.Framework;
using SecondFace.Core.Combat;

namespace SecondFace.Tests
{
    /// <summary>
    /// Core's <see cref="WalkGround"/> (the walkable ground as baked, moved from the fight's own field unchanged but for its search's marks,
    /// ruled 2026-12-03 21:5xZ and 22:0xZ) on a small field built by hand: a sloped grid of triangles with a hole and a notch, a raised
    /// triangle over it out of a low unit's reach, a triangle with no area on the ground and triangles that cross the field's box. (1) Every
    /// query, each one asked twice back to back and the whole set twice over, answers bit for bit what the old search answered: the old
    /// field's code with its set made per query, kept below as the reference oracle. (2) A query off the ground allocates nothing: 1,000 such
    /// queries with GC.GetAllocatedBytesForCurrentThread unchanged where that read works (it must see a known 4 KB allocation; under dotnet
    /// it does), else, where it does not (Unity's Mono read 0, r50p), GC.CollectionCount(0) calibrated on the oracle: its search run until it
    /// raised 2 gen-0 collections (at most 2,000,000 queries, else inconclusive), then as many stamped queries raising none; the proof that
    /// ran is written to the test's output, with the oracle's own reading beside it.
    /// </summary>
    public sealed class WalkGroundTests
    {
        private static readonly double X0 = -0.5, Z0 = -0.5, X1 = 9.5, Z1 = 9.5;

        /// <summary>The hand-built mesh: corners (world x, y, z) and three indices a triangle.</summary>
        private static ((double X, double Y, double Z)[] V, int[] I) Mesh()
        {
            var v = new List<(double X, double Y, double Z)>(); var ix = new List<int>();
            for (var i = 0; i <= 5; i++) for (var j = 0; j <= 5; j++) v.Add((2.0 * i, 0.1 * i + 0.03 * j, 2.0 * j));
            int P(int i, int j) => i * 6 + j;
            for (var i = 0; i < 5; i++)
                for (var j = 0; j < 5; j++)
                {
                    if ((i == 2 && j == 2) || (i == 2 && j == 3) || (i == 3 && j == 2) || (i == 4 && j >= 3)) continue;   // a hole and a notch
                    ix.AddRange(new[] { P(i, j), P(i + 1, j), P(i + 1, j + 1) });
                    ix.AddRange(new[] { P(i, j), P(i + 1, j + 1), P(i, j + 1) });
                }
            var k = v.Count;
            v.Add((1.0, 4.0, 1.0)); v.Add((3.0, 4.0, 1.0)); v.Add((1.0, 4.0, 3.0));            // raised, over the grid
            v.Add((5.0, 0.2, 5.0)); v.Add((6.0, 0.2, 6.0)); v.Add((7.0, 0.2, 7.0));            // no area on the ground
            v.Add((9.0, 0.3, -3.0)); v.Add((12.0, 0.3, -1.0)); v.Add((10.0, 0.3, 1.0));       // across the box's edge
            v.Add((20.0, 0.0, 20.0)); v.Add((21.0, 0.0, 20.0)); v.Add((20.0, 0.0, 21.0));     // outside it
            for (var t = 0; t < 4; t++) ix.AddRange(new[] { k + 3 * t, k + 3 * t + 1, k + 3 * t + 2 });
            return (v.ToArray(), ix.ToArray());
        }

        private static IEnumerable<(double X, double Z, double Y)> Queries()
        {
            foreach (var y in new[] { 0.2, 4.1, 7.5 })
                for (var x = -4.0; x <= 14.0; x += 0.53)
                    for (var z = -4.0; z <= 14.0; z += 0.47)
                        yield return (x, z, y);
        }

        [Test]
        public void TheStampedSearchAnswersWhatTheOldSetSearchAnswered()
        {
            var (v, ix) = Mesh();
            var ground = new WalkGround(ix, v.Length, i => v[i], X0, Z0, X1, Z1);
            var oracle = new OldWalkField(ix, v, X0, Z0, X1, Z1);
            Assert.That(ground.Triangles, Is.EqualTo(oracle.Triangles), "the same triangles kept");
            var wrong = new List<string>(); int on = 0, off = 0, none = 0, asked = 0;
            for (var round = 0; round < 2; round++)
                foreach (var (x, z, y) in Queries())
                    for (var twice = 0; twice < 2; twice++)
                    {
                        asked++;
                        var a = ground.Standable(x, z, y, out var ax, out var az, out var ao);
                        var b = oracle.Standable(x, z, y, out var bx, out var bz, out var bo);
                        if (a != b || BitConverter.DoubleToInt64Bits(ax) != BitConverter.DoubleToInt64Bits(bx) || BitConverter.DoubleToInt64Bits(az) != BitConverter.DoubleToInt64Bits(bz)
                            || BitConverter.DoubleToInt64Bits(ao) != BitConverter.DoubleToInt64Bits(bo))
                        { if (wrong.Count < 20) wrong.Add($"({x}, {z}, {y}): {a} ({ax}, {az}, {ao}) against the oracle's {b} ({bx}, {bz}, {bo})"); }
                        if (b == true) on++; else if (b == false) off++; else none++;
                    }
            TestContext.WriteLine($"WalkGround: {asked} queries, {on} on the ground, {off} off it and snapped, {none} not judged; {wrong.Count} unlike the oracle");
            Assert.That(on, Is.GreaterThan(0), "queries on the ground (else this proves nothing)");
            Assert.That(off, Is.GreaterThanOrEqualTo(100), "queries off it, snapped by the search (else this proves too little)");
            Assert.That(none, Is.GreaterThan(0), "queries the field cannot judge");
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }

        [Test]
        public void AQueryOffTheGroundAllocatesNothing()
        {
            var (v, ix) = Mesh();
            var ground = new WalkGround(ix, v.Length, i => v[i], X0, Z0, X1, Z1);
            var oracle = new OldWalkField(ix, v, X0, Z0, X1, Z1);
            var offs = new List<(double X, double Z, double Y)>();
            foreach (var q in Queries()) if (oracle.Standable(q.X, q.Z, q.Y, out _, out _, out _) == false) offs.Add(q);
            Assert.That(offs.Count, Is.GreaterThanOrEqualTo(100), "queries off the ground (the path that searched)");
            var qs = offs.ToArray();
            const int N = 1000;
            void Ground(int count = N) { for (var k = 0; k < count; k++) { var q = qs[k % qs.Length]; ground.Standable(q.X, q.Z, q.Y, out _, out _, out _); } }
            void Oracle(int count = N) { for (var k = 0; k < count; k++) { var q = qs[k % qs.Length]; oracle.Standable(q.X, q.Z, q.Y, out _, out _, out _); } }
            Ground(); Oracle();   // (warmed: compiled before anything is read)
            // (does this runner's allocated-bytes read work? it must see a known allocation)
            var p0 = GC.GetAllocatedBytesForCurrentThread();
            var probe = new byte[4096];
            var p1 = GC.GetAllocatedBytesForCurrentThread();
            GC.KeepAlive(probe);
            if (p1 - p0 >= 4096)
            {
                var b0 = GC.GetAllocatedBytesForCurrentThread(); Ground(); var b1 = GC.GetAllocatedBytesForCurrentThread();
                var o0 = GC.GetAllocatedBytesForCurrentThread(); Oracle(); var o1 = GC.GetAllocatedBytesForCurrentThread();
                TestContext.WriteLine($"WalkGround allocation proof: GC.GetAllocatedBytesForCurrentThread (it read the 4 KB probe as {p1 - p0} B): {N} queries off the ground allocated {b1 - b0} B; the oracle's {o1 - o0} B");
                // (the positive control, ruled 2026-12-03: the read must see the oracle's per-query set, or it is blind and proves nothing)
                Assert.That(o1 - o0, Is.GreaterThan(0), $"the control: the oracle's {N} queries allocated {o1 - o0} B (the stamped search's {b1 - b0} B): a read that sees nothing proves nothing");
                Assert.That(b1 - b0, Is.EqualTo(0), $"bytes allocated by {N} stamped queries off the ground: {b1 - b0} B, where the oracle's allocated {o1 - o0} B (GC.GetAllocatedBytesForCurrentThread)");
            }
            else
            {
                // (ruled 2026-12-03 after r51e: a proof that cannot tell the two searches apart proves nothing, and 1,000 queries of the oracle
                // raised no collection in Unity's Mono either. Calibrated: the oracle's search in batches until gen-0 collections rose by 2,
                // capped at 2,000,000 queries (else inconclusive, never a pass); then as many stamped queries, which must raise none)
                const int Batch = 1000; const long Cap = 2000000;
                GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                var d0 = GC.CollectionCount(0); long n = 0;
                while (GC.CollectionCount(0) - d0 < 2 && n < Cap) { Oracle(Batch); n += Batch; }
                var oc = GC.CollectionCount(0) - d0;
                if (oc < 2) Assert.Inconclusive($"GC.CollectionCount(0) (the allocated-bytes read does not work here: the 4 KB probe read as {p1 - p0} B): the oracle's {n} queries raised {oc} gen-0 collection(s) within the cap of {Cap}: this runner cannot tell the searches apart");
                GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                var c0 = GC.CollectionCount(0);
                for (long k = 0; k < n; k += Batch) Ground(Batch);
                var c1 = GC.CollectionCount(0);
                TestContext.WriteLine($"WalkGround allocation proof: GC.CollectionCount(0), calibrated (the allocated-bytes read does not work here: the 4 KB probe read as {p1 - p0} B): N = {n} queries off the ground; the oracle's raised {oc} gen-0 collection(s), the stamped search's {c1 - c0}");
                Assert.That(c1 - c0, Is.EqualTo(0), $"gen-0 collections over {n} stamped queries off the ground, where the oracle's raised {oc} (GC.CollectionCount(0), calibrated)");
            }
        }

        /// <summary>THE REFERENCE ORACLE: the fight's own walkable field as it was before the move to Core (Game's Combat.WalkField, 2026-12-03),
        /// its search's set made per query, its build reading the same corners (the old read the mesh's own; the world's are the same values,
        /// the origin added). Kept only to check <see cref="WalkGround"/> against; never used by the game.</summary>
        private sealed class OldWalkField
        {
            public const float Reach = 3f;
            private const double Cell = 1.0, Inset = 0.001, Eps = 1e-9;
            private readonly List<double> _v = new();
            private readonly List<int> _t = new();
            private readonly Dictionary<long, List<int>> _cells = new();
            private readonly double _x0, _z0, _x1, _z1;
            public int Triangles => _t.Count / 3;

            public OldWalkField(int[] ix, (double X, double Y, double Z)[] vs, double x0, double z0, double x1, double z1)
            {
                _x0 = x0; _z0 = z0; _x1 = x1; _z1 = z1;
                var map = new Dictionary<int, int>();
                int Corner(int i)
                {
                    if (map.TryGetValue(i, out var k)) return k;
                    k = _v.Count / 3; map[i] = k;
                    _v.Add(vs[i].X); _v.Add(vs[i].Y); _v.Add(vs[i].Z);
                    return k;
                }
                for (var i = 0; i + 2 < ix.Length; i += 3)
                {
                    var a = vs[ix[i]]; var b = vs[ix[i + 1]]; var c = vs[ix[i + 2]];
                    double mnx = Math.Min(a.X, Math.Min(b.X, c.X)), mxx = Math.Max(a.X, Math.Max(b.X, c.X));
                    double mnz = Math.Min(a.Z, Math.Min(b.Z, c.Z)), mxz = Math.Max(a.Z, Math.Max(b.Z, c.Z));
                    if (mxx < x0 || mnx > x1 || mxz < z0 || mnz > z1) continue;
                    var n = _t.Count / 3;
                    _t.Add(Corner(ix[i])); _t.Add(Corner(ix[i + 1])); _t.Add(Corner(ix[i + 2]));
                    for (var cx = Key1(System.Math.Max(mnx, x0)); cx <= Key1(System.Math.Min(mxx, x1)); cx++)
                    for (var cz = Key1(System.Math.Max(mnz, z0)); cz <= Key1(System.Math.Min(mxz, z1)); cz++)
                    {
                        var key = Key(cx, cz);
                        if (!_cells.TryGetValue(key, out var l)) _cells[key] = l = new List<int>(4);
                        l.Add(n);
                    }
                }
            }


            private static int Key1(double v) => (int)System.Math.Floor(v / Cell);
            private static long Key(int cx, int cz) => ((long)cx << 32) ^ (uint)cz;

            private (double X, double Y, double Z) V(int corner) => (_v[3 * corner], _v[3 * corner + 1], _v[3 * corner + 2]);

            /// <summary>The point's barycentric weights in the triangle's ground plane (false when the triangle has no area there).</summary>
            private bool Bary(int n, double x, double z, out double wa, out double wb, out double wc)
            {
                var (ax, _, az) = V(_t[3 * n]); var (bx, _, bz) = V(_t[3 * n + 1]); var (cx, _, cz) = V(_t[3 * n + 2]);
                var den = (bz - cz) * (ax - cx) + (cx - bx) * (az - cz);
                wa = wb = wc = 0;
                if (System.Math.Abs(den) < 1e-12) return false;
                wa = ((bz - cz) * (x - cx) + (cx - bx) * (z - cz)) / den;
                wb = ((cz - az) * (x - cx) + (ax - cx) * (z - cz)) / den;
                wc = 1 - wa - wb;
                return true;
            }

            private double HeightAt(int n, double wa, double wb, double wc) => wa * V(_t[3 * n]).Y + wb * V(_t[3 * n + 1]).Y + wc * V(_t[3 * n + 2]).Y;

            private static (double X, double Z) OnSegment(double px, double pz, double ax, double az, double bx, double bz)
            {
                double dx = bx - ax, dz = bz - az, l2 = dx * dx + dz * dz;
                var s = l2 < 1e-18 ? 0 : System.Math.Clamp(((px - ax) * dx + (pz - az) * dz) / l2, 0, 1);
                return (ax + s * dx, az + s * dz);
            }

            /// <summary>True: standable where it is. False: off the ground (<paramref name="sx"/>, <paramref name="sz"/> its nearest point on it,
            /// 1 mm inside; <paramref name="off"/> how far). Null: the field cannot judge it (outside the field, or no ground within reach).</summary>
            public bool? Standable(double x, double z, double y, out double sx, out double sz, out double off)
            {
                sx = x; sz = z; off = 0;
                if (x < _x0 || x > _x1 || z < _z0 || z > _z1) return null;
                if (_cells.TryGetValue(Key(Key1(x), Key1(z)), out var here))
                    foreach (var n in here)
                        if (Bary(n, x, z, out var wa, out var wb, out var wc) && wa >= -Eps && wb >= -Eps && wc >= -Eps
                            && System.Math.Abs(HeightAt(n, wa, wb, wc) - y) <= Reach) return true;
                var best = double.PositiveInfinity; int bn = -1; double bx0 = x, bz0 = z;
                var seen = new HashSet<int>();
                for (var cx = Key1(x - Reach); cx <= Key1(x + Reach); cx++)
                for (var cz = Key1(z - Reach); cz <= Key1(z + Reach); cz++)
                {
                    if (!_cells.TryGetValue(Key(cx, cz), out var l)) continue;
                    foreach (var n in l)
                    {
                        if (!seen.Add(n)) continue;
                        var (ax, _, az) = V(_t[3 * n]); var (bx, _, bz) = V(_t[3 * n + 1]); var (ccx, _, ccz) = V(_t[3 * n + 2]);
                        (double X, double Z) q;
                        if (Bary(n, x, z, out var wa, out var wb, out var wc) && wa >= -Eps && wb >= -Eps && wc >= -Eps) q = (x, z);
                        else
                        {
                            q = OnSegment(x, z, ax, az, bx, bz);
                            var q2 = OnSegment(x, z, bx, bz, ccx, ccz); if (D2(q2) < D2(q)) q = q2;
                            var q3 = OnSegment(x, z, ccx, ccz, ax, az); if (D2(q3) < D2(q)) q = q3;
                        }
                        var d = System.Math.Sqrt(D2(q));
                        if (d > Reach || d >= best) continue;
                        if (!Bary(n, q.X, q.Z, out wa, out wb, out wc) || System.Math.Abs(HeightAt(n, wa, wb, wc) - y) > Reach) continue;
                        best = d; bn = n; bx0 = q.X; bz0 = q.Z;
                    }
                }
                double D2((double X, double Z) q) => (q.X - x) * (q.X - x) + (q.Z - z) * (q.Z - z);
                if (bn < 0) return null;
                // (1 mm inside, toward the triangle's middle)
                var (mx, _, mz) = V(_t[3 * bn]); var (nx, _, nz) = V(_t[3 * bn + 1]); var (ox, _, oz) = V(_t[3 * bn + 2]);
                double gx = (mx + nx + ox) / 3 - bx0, gz = (mz + nz + oz) / 3 - bz0, gl = System.Math.Sqrt(gx * gx + gz * gz);
                var s = gl > 1e-12 ? System.Math.Min(Inset, gl) / gl : 0;
                sx = bx0 + gx * s; sz = bz0 + gz * s; off = best;
                return false;
            }
        }
    }
}
