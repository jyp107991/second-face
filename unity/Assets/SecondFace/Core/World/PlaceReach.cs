using System;
using System.Collections.Generic;
using System.Linq;

namespace SecondFace.Core.World
{
    /// <summary>
    /// Where a person can walk in a built map, worked out from the plan the builder builds from (no engine): the ground on a
    /// quarter-metre grid less what stands on it (walls with their doorways cut, fences with their gates, masses, the props'
    /// own boxes, the kit's pieces, deep water, drops), less a person's half width round each. Close to what the engine's
    /// NavMesh gives (the same radius and step), so a post nobody can get to, a door behind a cupboard or a spawn in a wall is
    /// found before anything is built.
    /// </summary>
    public sealed class PlaceReach
    {
        public const float Cell = 0.25f, Radius = 0.3f, Height = 1.8f;
        /// <summary>What a person steps up onto (the agent's climb, a little under it).</summary>
        public const float Climb = 0.7f;
        /// <summary>How near a person must get to use a thing (its middle: a table is a metre across), and to stand on a point.</summary>
        public const float UseWithin = 2.0f, StandWithin = 0.75f;

        private readonly int _n, _m;
        private readonly float _x0, _z0;
        private readonly bool[] _solid;
        private readonly int[] _zone;
        public int Zones { get; private set; }

        /// <summary>The walk over a map. <paramref name="outside"/>: open ground goes on past the map's edge (a place of the
        /// surface); without it the edge is a wall (a cell). <paramref name="decks"/>: tiles over water or a drop that carry a
        /// floor. <paramref name="skip"/>: the plan's items that stand off the walk (afloat, hung).
        /// <paramref name="at"/>: where an item stands when not at its tile. <paramref name="extras"/>: what the look puts about.</summary>
        public PlaceReach(PlacePlan plan, bool outside, IEnumerable<CityKit.Piece> pieces = null, bool[] decks = null, ICollection<int> skip = null,
            IReadOnlyDictionary<int, (float X, float Z, float Yaw)> at = null, bool walls = true, IEnumerable<RegionKit.Extra> extras = null)
        {
            var margin = outside ? 6f : 0f;
            _x0 = -plan.Width / 2 - margin; _z0 = -plan.Depth / 2 - margin;
            _n = (int)Math.Round((plan.Width + 2 * margin) / Cell); _m = (int)Math.Round((plan.Depth + 2 * margin) / Cell);
            _solid = new bool[_n * _m];
            for (var j = 0; j < plan.Rows; j++)
                for (var i = 0; i < plan.Columns; i++)
                {
                    var k = j * plan.Columns + i;
                    if (!(plan.Void[k] || plan.Water[k] == 2) || (decks != null && decks[k])) continue;
                    var (cx, cz) = plan.Centre(i, j);
                    Block(cx, cz, PlacePlan.Tile / 2, PlacePlan.Tile / 2, 0);
                }
            foreach (var mass in plan.Masses)
                Block((mass.X0 + mass.X1) / 2, (mass.Z0 + mass.Z1) / 2, (mass.X1 - mass.X0) / 2, (mass.Z1 - mass.Z0) / 2, 0);
            if (walls)
                foreach (var w in plan.Walls)
                    Line(w.Ax, w.Az, w.Bx, w.Bz, CityKit.Thickness(w.Kind) / 2, w.Openings.Where(o => o.Kind != PlacePlan.OpeningKind.Window));
            foreach (var f in plan.Fences) Line(f.Ax, f.Az, f.Bx, f.Bz, 0.1f, f.Gates);
            for (var k = 0; k < plan.Items.Count; k++)
            {
                if (skip != null && skip.Contains(k)) continue;
                var it = plan.Items[k];
                var model = PlaceKinds.For(plan.Id, it.Kind, it.Id);
                if (model == null || model.Afloat) continue;
                var s = model.Scale * it.Scale;
                if (model.Height * s <= Climb) continue;
                var (x, z, yaw) = at != null && at.TryGetValue(k, out var moved) ? moved : (it.X, it.Z, it.Yaw);
                Turned(x, z, model.X0 * s, model.Z0 * s, model.X1 * s, model.Z1 * s, yaw);
            }
            foreach (var e in extras ?? Enumerable.Empty<RegionKit.Extra>())
            {
                // (a tree by its trunk, a bush not at all)
                if (e.Library != null) { if (e.Library is "pine" or "fir" or "broadleaf") Block(e.X, e.Z, 0.3f, 0.3f, 0); continue; }
                var model = PlaceKinds.Own[e.Own];
                if (!model.Afloat && model.Height * e.Scale > Climb) Turned(e.X, e.Z, model.X0, model.Z0, model.X1, model.Z1, e.Yaw);
            }
            if (pieces != null)
                foreach (var p in pieces)
                {
                    if (p.Y1 <= Climb || p.Y0 >= Height) continue;
                    if (Math.Abs(p.Pitch) > 0.1f)
                    {
                        // a leaning piece: by its box
                        var b = p.Bounds();
                        if (b.Y1 > Climb && b.Y0 < Height) Block((b.X0 + b.X1) / 2, (b.Z0 + b.Z1) / 2, (b.X1 - b.X0) / 2, (b.Z1 - b.Z0) / 2, 0);
                        continue;
                    }
                    Turned(p.X, p.Z, -p.SX / 2, -p.SZ / 2, p.SX / 2, p.SZ / 2, p.Yaw);
                }
            Widen();
            _zone = new int[_n * _m];
            Flood();
        }

        // --- what stands on the ground -----------------------------------------------------------------------------------

        private void Block(float cx, float cz, float hx, float hz, float yaw) => Turned(cx, cz, -hx, -hz, hx, hz, yaw);

        /// <summary>A box about a point, turned (degrees, Unity's yaw: +z towards +x): every grid cell whose middle is in it.</summary>
        private void Turned(float cx, float cz, float x0, float z0, float x1, float z1, float yaw)
        {
            float c = (float)Math.Cos(yaw * Math.PI / 180), s = (float)Math.Sin(yaw * Math.PI / 180);
            var reach = (float)Math.Sqrt(Math.Max(x0 * x0, x1 * x1) + Math.Max(z0 * z0, z1 * z1));
            // (a thin piece still marks the cells its line runs through)
            if (x1 - x0 < Cell) { var mid = (x0 + x1) / 2; x0 = mid - Cell / 2; x1 = mid + Cell / 2; }
            if (z1 - z0 < Cell) { var mid = (z0 + z1) / 2; z0 = mid - Cell / 2; z1 = mid + Cell / 2; }
            int i0 = Math.Max(0, I(cx - reach) - 1), i1 = Math.Min(_n - 1, I(cx + reach) + 1), j0 = Math.Max(0, J(cz - reach) - 1), j1 = Math.Min(_m - 1, J(cz + reach) + 1);
            for (var j = j0; j <= j1; j++)
                for (var i = i0; i <= i1; i++)
                {
                    float dx = _x0 + (i + 0.5f) * Cell - cx, dz = _z0 + (j + 0.5f) * Cell - cz;
                    float lx = dx * c - dz * s, lz = dx * s + dz * c;
                    if (lx >= x0 && lx <= x1 && lz >= z0 && lz <= z1) _solid[j * _n + i] = true;
                }
        }

        private void Line(float ax, float az, float bx, float bz, float half, IEnumerable<PlacePlan.Opening> gaps)
        {
            float dx = bx - ax, dz = bz - az;
            var len = (float)Math.Sqrt(dx * dx + dz * dz);
            if (len < 1e-3f) { Block(ax, az, Math.Max(half, 0.1f), Math.Max(half, 0.1f), 0); return; }
            dx /= len; dz /= len;
            var from = -half;
            foreach (var o in gaps.OrderBy(o => o.At))
            {
                Part(from, o.At - o.Width / 2);
                from = o.At + o.Width / 2;
            }
            Part(from, len + half);
            void Part(float s0, float s1)
            {
                if (s1 - s0 < 0.01f) return;
                var mid = (s0 + s1) / 2; var h = (s1 - s0) / 2;
                var along = Math.Abs(dx) > 0.5f;
                Block(ax + dx * mid, az + dz * mid, along ? h : half, along ? half : h, 0);
            }
        }

        /// <summary>Everything solid grown by a person's radius: what is left is where their middle can be.</summary>
        private void Widen()
        {
            var r = (int)Math.Ceiling(Radius / Cell);
            var near = new List<(int, int)>();
            for (var dj = -r; dj <= r; dj++)
                for (var di = -r; di <= r; di++)
                    // (measured between cells' middles: a doorway keeps the width the engine's mesh leaves it)
                    if ((di != 0 || dj != 0) && Math.Sqrt(di * di + dj * dj) * Cell <= Radius) near.Add((di, dj));
            var was = (bool[])_solid.Clone();
            for (var j = 0; j < _m; j++)
                for (var i = 0; i < _n; i++)
                {
                    if (!was[j * _n + i]) continue;
                    foreach (var (di, dj) in near)
                    {
                        int a = i + di, b = j + dj;
                        if (a >= 0 && b >= 0 && a < _n && b < _m) _solid[b * _n + a] = true;
                    }
                }
        }

        private void Flood()
        {
            var stack = new Stack<int>();
            for (var k = 0; k < _solid.Length; k++)
            {
                if (_solid[k] || _zone[k] != 0) continue;
                Zones++;
                _zone[k] = Zones; stack.Push(k);
                while (stack.Count > 0)
                {
                    var c = stack.Pop(); int i = c % _n, j = c / _n;
                    if (i > 0) Go(c - 1);
                    if (i < _n - 1) Go(c + 1);
                    if (j > 0) Go(c - _n);
                    if (j < _m - 1) Go(c + _n);
                }
            }
            void Go(int k) { if (!_solid[k] && _zone[k] == 0) { _zone[k] = Zones; stack.Push(k); } }
        }

        private int I(float x) => (int)Math.Floor((x - _x0) / Cell);
        private int J(float z) => (int)Math.Floor((z - _z0) / Cell);

        // --- asking ------------------------------------------------------------------------------------------------------

        /// <summary>The connected stretch of walk a point is on (0: nobody can stand there).</summary>
        public int Zone(float x, float z) { int i = I(x), j = J(z); return i < 0 || j < 0 || i >= _n || j >= _m ? 0 : _zone[j * _n + i]; }

        /// <summary>The stretches of walk within a reach of a point (the box's half sizes: an area's).</summary>
        public HashSet<int> Round(float x, float z, float within, float hx = 0, float hz = 0)
        {
            var found = new HashSet<int>();
            int i0 = Math.Max(0, I(x - hx - within)), i1 = Math.Min(_n - 1, I(x + hx + within)), j0 = Math.Max(0, J(z - hz - within)), j1 = Math.Min(_m - 1, J(z + hz + within));
            for (var j = j0; j <= j1; j++)
                for (var i = i0; i <= i1; i++)
                {
                    var zone = _zone[j * _n + i];
                    if (zone == 0) continue;
                    float dx = Math.Max(0, Math.Abs(_x0 + (i + 0.5f) * Cell - x) - hx), dz = Math.Max(0, Math.Abs(_z0 + (j + 0.5f) * Cell - z) - hz);
                    if (dx * dx + dz * dz <= within * within) found.Add(zone);
                }
            return found;
        }

        /// <summary>A marker's stretches: an area's own ground, a thing within a person's reach, a point they stand on.</summary>
        public HashSet<int> At(PlacePlan.Marker m) => m.Kind switch
        {
            "exit" or "trigger" => Round(m.X, m.Z, m.Kind == "exit" ? 0.6f : 0.3f, m.W / 2, m.D / 2),
            "talk" or "container" or "fire" or "seat" => Round(m.X, m.Z, UseWithin),
            _ => Round(m.X, m.Z, StandWithin),
        };

        /// <summary>The share of the grid a person can stand on in a stretch (m²).</summary>
        public float Area(int zone) => _zone.Count(z => z == zone) * Cell * Cell;
    }
}
