using System;
using System.Collections.Generic;

namespace SecondFace.Core.World
{
    /// <summary>
    /// What the sun sees of everything in a place that never moves: the walls, roofs, doors, fences and pieces of a map's layer gathered
    /// by their corners alone (no materials, no normals), a mesh for each cell of <see cref="Cell"/> m. Drawn one by one, each of them cast
    /// its shadow once for every material it has: half of all the draws of a view (measured 2026-12-10: 57 to 156 of them). Left out is what makes no shadow
    /// anyone sees: a face turned to the ground, and a loose part less than <see cref="Least"/> m long.
    /// </summary>
    public sealed class SunMesh
    {
        /// <summary>Corners nearer than this are one (m); a loose part no longer than this casts nothing; the side of a cell; a part longer
        /// than this is parted among the cells it goes through.</summary>
        public const float Grain = 0.01f, Least = 0.25f, Cell = 24f, Long = 36f;
        /// <summary>The most corners a mesh has (its indices are two bytes each).</summary>
        public const int Most = 65000;

        private readonly float _least;
        public SunMesh(float least = Least) => _least = least;

        private readonly List<float> _v = new();
        private readonly List<int> _i = new();
        private readonly Dictionary<(int, int, int), int> _at = new();

        /// <summary>A mesh of what stands in one cell (or, for <see cref="Whole"/>, of all of it): corners, three numbers each, and faces.</summary>
        public sealed class Part { public int X, Z; public float[] V; public int[] I; }

        /// <summary>Triangles given, and of them what was left out.</summary>
        public int Given { get; private set; }
        public int LeftOut { get; private set; }

        /// <summary>A corner's number.</summary>
        public int Corner(float x, float y, float z)
        {
            var key = ((int)Math.Round(x / Grain), (int)Math.Round(y / Grain), (int)Math.Round(z / Grain));
            if (_at.TryGetValue(key, out var k)) return k;
            _at[key] = k = _v.Count / 3; _v.Add(x); _v.Add(y); _v.Add(z);
            return k;
        }

        /// <summary>A face by its corners' numbers, clockwise seen from outside.</summary>
        public void Face(int a, int b, int c)
        {
            Given++;
            // (a sliver, or turned down: the sun, and the moon, stand over the ground)
            if (a == b || b == c || a == c || Normal(a, b, c).Y < -0.99f) { LeftOut++; return; }
            _i.Add(a); _i.Add(b); _i.Add(c);
        }

        private (float X, float Y, float Z) Normal(int a, int b, int c)
        {
            float ax = _v[b * 3] - _v[a * 3], ay = _v[b * 3 + 1] - _v[a * 3 + 1], az = _v[b * 3 + 2] - _v[a * 3 + 2];
            float bx = _v[c * 3] - _v[a * 3], by = _v[c * 3 + 1] - _v[a * 3 + 1], bz = _v[c * 3 + 2] - _v[a * 3 + 2];
            float x = ay * bz - az * by, y = az * bx - ax * bz, z = ax * by - ay * bx, l = (float)Math.Sqrt(x * x + y * y + z * z);
            return l < 1e-9f ? (0, 0, 0) : (x / l, y / l, z / l);
        }

        /// <summary>All of it as one mesh (a roof's, which is lifted by itself), or as more when it is too much for one.</summary>
        public List<Part> Whole() => Parted(false);
        /// <summary>By cells.</summary>
        public List<Part> Cells() => Parted(true);

        private List<Part> Parted(bool cells)
        {
            // loose parts: what hangs together by its corners
            var n = _v.Count / 3; var root = new int[n]; for (var k = 0; k < n; k++) root[k] = k;
            int Root(int k) { while (root[k] != k) k = root[k] = root[root[k]]; return k; }
            for (var t = 0; t < _i.Count; t += 3) { int a = Root(_i[t]), b = Root(_i[t + 1]); if (a != b) root[Math.Max(a, b)] = Math.Min(a, b); a = Root(_i[t]); b = Root(_i[t + 2]); if (a != b) root[Math.Max(a, b)] = Math.Min(a, b); }
            var box = new Dictionary<int, float[]>();
            for (var t = 0; t < _i.Count; t++)
            {
                var r = Root(_i[t]); if (!box.TryGetValue(r, out var b)) box[r] = b = new[] { float.MaxValue, float.MaxValue, float.MaxValue, float.MinValue, float.MinValue, float.MinValue };
                for (var d = 0; d < 3; d++) { var v = _v[_i[t] * 3 + d]; if (v < b[d]) b[d] = v; if (v > b[d + 3]) b[d + 3] = v; }
            }
            var by = new SortedDictionary<(int, int), List<int>>();
            for (var t = 0; t < _i.Count; t += 3)
            {
                var b = box[Root(_i[t])];
                if (Math.Max(b[3] - b[0], Math.Max(b[4] - b[1], b[5] - b[2])) < _least) { LeftOut++; continue; }
                float x = (b[0] + b[3]) / 2, z = (b[2] + b[5]) / 2;
                if (Math.Max(b[3] - b[0], b[5] - b[2]) > Long) { x = (_v[_i[t] * 3] + _v[_i[t + 1] * 3] + _v[_i[t + 2] * 3]) / 3; z = (_v[_i[t] * 3 + 2] + _v[_i[t + 1] * 3 + 2] + _v[_i[t + 2] * 3 + 2]) / 3; }
                var cell = cells ? ((int)Math.Floor(x / Cell), (int)Math.Floor(z / Cell)) : (0, 0);
                if (!by.TryGetValue(cell, out var list)) by[cell] = list = new List<int>();
                list.Add(t);
            }
            var parts = new List<Part>();
            foreach (var (cell, faces) in by)
            {
                var own = new Dictionary<int, int>(); var v = new List<float>(); var ix = new List<int>();
                void Done() { if (ix.Count > 0) parts.Add(new Part { X = cell.Item1, Z = cell.Item2, V = v.ToArray(), I = ix.ToArray() }); own.Clear(); v.Clear(); ix.Clear(); }
                foreach (var t in faces)
                {
                    if (v.Count / 3 > Most - 3) Done();
                    for (var d = 0; d < 3; d++)
                    {
                        var k = _i[t + d];
                        if (!own.TryGetValue(k, out var o)) { own[k] = o = v.Count / 3; v.Add(_v[k * 3]); v.Add(_v[k * 3 + 1]); v.Add(_v[k * 3 + 2]); }
                        ix.Add(o);
                    }
                }
                Done();
            }
            return parts;
        }
    }
}
