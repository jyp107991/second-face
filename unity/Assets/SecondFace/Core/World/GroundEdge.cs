using System;

namespace SecondFace.Core.World
{
    /// <summary>
    /// Where one ground gives way to another. A map is drawn in 2 m tiles, and a surface that ends with its last tile ends on a
    /// ruler's line. Earth, rubble and sand run out into whatever lies beside them: over the edge of paving by half a metre to two,
    /// down a bank to the water's line, and away to nothing before the map's own edge, where the country's ground takes over. Paving
    /// is broken along loose ground, and where two pavings meet, dirt lies along the joint. The builder writes it into the
    /// patches' vertices (alpha and grime), so it costs no draw and no object; walking, cover and sight never ask here.
    /// </summary>
    public sealed class GroundEdge
    {
        private const float T = PlacePlan.Tile;
        private readonly PlacePlan _p;
        private readonly string[] _floor;
        private readonly bool[] _shut;
        private readonly Func<string, bool> _loose;
        private readonly int _seed;
        private readonly bool _inside;
        /// <summary>Every floor lies whole on its own tiles (indoors, in a cell) and what runs out of one is laid over the next: neither goes under the other.</summary>
        public bool Whole;
        /// <summary>A poured yard in open country breaks off before the map's edge, a slab here and a slab there (a town's street goes on).</summary>
        public bool Frayed;

        /// <param name="wet">The tiles the look puts under water, and <paramref name="deck"/> those under boards (null: none).</param>
        /// <param name="loose">Which floors are loose ground on this map (<see cref="Loose"/>).</param>
        public GroundEdge(PlacePlan plan, bool[] wet, bool[] deck, Func<string, bool> loose)
            : this(plan, plan.Ground, k => plan.RoomAt[k] >= 0 || plan.Void[k] || (wet != null && wet[k]) || (deck != null && deck[k]), loose, false) { }

        /// <summary>The floors of the rooms, among themselves: rough ground runs out over the paved ways of a market's court as it does in a street.</summary>
        public static GroundEdge Indoors(PlacePlan plan) => new(plan,
            Array.ConvertAll(System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Range(0, plan.RoomAt.Length)), k => plan.RoomAt[k] < 0 ? null : plan.Floors[k] ?? plan.Rooms[plan.RoomAt[k]].Floor),
            k => plan.RoomAt[k] < 0 || plan.Void[k] || plan.Water[k] > 0, f => Loose(f, false), true);

        private GroundEdge(PlacePlan plan, string[] floor, Func<int, bool> shut, Func<string, bool> loose, bool inside)
        {
            _p = plan; _floor = floor; _loose = loose; _inside = Whole = inside;
            _shut = new bool[plan.RoomAt.Length]; for (var k = 0; k < _shut.Length; k++) _shut[k] = shut(k);
            unchecked { var h = 2166136261u; foreach (var ch in plan.Id ?? "") { h ^= ch; h *= 16777619u; } _seed = (int)(h & 0x7fffffff); }
        }

        /// <summary>Earth, rubble, sand; on the frontier its poured yards too, which are half gone. A rich quarter's lawns are kept in kerbs.</summary>
        public static bool Loose(string floor, bool frontier, bool lawns = false) =>
            floor == null || floor == "rubble" || floor == "sand" || (floor == "dirt" && !lawns) || (frontier && floor == "concrete");

        private bool In(int i, int j) => i >= 0 && j >= 0 && i < _p.Columns && j < _p.Rows;
        /// <summary>Nothing of the ground's is laid here: a room, a drop, water, boards (of the rooms' floors: anything outdoors).</summary>
        public bool Shut(int k) => _shut[k];
        public string Floor(int k) => _floor[k];
        private bool On(int k, string floor) => _floor[k] == floor && !Shut(k);
        /// <summary>Paving, which loose ground beside it runs out over.</summary>
        public bool Laid(int k) => !Shut(k) && !_loose(_floor[k]);

        private static float Smooth(float t) { t = Math.Clamp(t, 0f, 1f); return t * t * (3 - 2 * t); }

        /// <summary>Value noise, 0..1.</summary>
        private float Noise(int salt, float x, float z)
        {
            int ix = (int)Math.Floor(x), iz = (int)Math.Floor(z); float fx = Smooth(x - ix), fz = Smooth(z - iz);
            float H(int a, int b) => CityKit.Hash(_seed, salt, a, b);
            float near = H(ix, iz) + (H(ix + 1, iz) - H(ix, iz)) * fx, far = H(ix, iz + 1) + (H(ix + 1, iz + 1) - H(ix, iz + 1)) * fx;
            return near + (far - near) * fz;
        }

        /// <summary>The tile a point lies in, and by how much it is off the map (0 on it).</summary>
        private (int I, int J) TileAt(float x, float z) => ((int)Math.Floor((x + _p.Width / 2) / T), (int)Math.Floor((_p.Depth / 2 - z) / T));

        /// <summary>From a point to the nearest tile of a kind, up to <paramref name="most"/> m.</summary>
        private float To(float x, float z, float most, Func<int, int, bool> kind) => Nearest(x, z, most, kind).Off;

        private (float Off, int I, int J) Nearest(float x, float z, float most, Func<int, int, bool> kind)
        {
            var (ci, cj) = TileAt(x, z); var reach = (int)Math.Ceiling(most / T); var best = (Off: most, I: -1, J: -1);
            for (var j = cj - reach; j <= cj + reach; j++)
                for (var i = ci - reach; i <= ci + reach; i++)
                {
                    float tx = -_p.Width / 2 + i * T, tz = _p.Depth / 2 - j * T;
                    float ex = Math.Max(0, Math.Max(tx - x, x - tx - T)), ez = Math.Max(0, Math.Max(tz - T - z, z - tz));
                    var d = (float)Math.Sqrt(ex * ex + ez * ez);
                    if (d < best.Off && kind(i, j)) best = (d, i, j);
                }
            return best;
        }

        /// <summary>Of two loose grounds the lower runs on a little way under the other: where their edge wanders nothing else shows between them.</summary>
        private static int Rank(string floor) => floor switch { null => 0, "sand" => 1, "dirt" => 2, "concrete" => 3, _ => 4 };

        /// <summary>How much of a loose surface lies at a point, 0..1. <paramref name="share"/>: how much of the place it covers
        /// at all (the country's own ground shows through the rest). Between two loose grounds the edge wanders by a metre to either
        /// side of the tiles' line and is mixed over another; walls, water's edges and paving do not thin it.</summary>
        public float LooseAt(string floor, float x, float z, float share = 1f)
        {
            var own = To(x, z, 3f, (i, j) => In(i, j) && On(j * _p.Columns + i, floor));
            if (own >= 3f) return 0f;
            var (ti, tj) = TileAt(x, z); var here = In(ti, tj) ? tj * _p.Columns + ti : -1; float a = 0f, off; int by;
            if (own <= 0f) { var (d, i, j) = Nearest(x, z, 3f, (i, j) => In(i, j) && !Shut(j * _p.Columns + i) && _floor[j * _p.Columns + i] != floor && _loose(_floor[j * _p.Columns + i])); off = d; by = i < 0 ? -1 : j * _p.Columns + i; if (by < 0) a = 1f; }
            else { off = -own; by = here >= 0 && !Shut(here) && _loose(_floor[here]) ? here : -1; }
            if (by >= 0)
            {
                var up = Rank(floor) - Rank(_floor[by]); var w = (Noise(1, x / 3.1f, z / 3.1f) * 2 - 1) * 1.1f + (Noise(2, x / 1.3f, z / 1.3f) * 2 - 1) * 0.45f;
                a = Smooth(0.5f + (off + (up < 0 ? (Whole ? 0f : 0.55f) - w : w)) / 0.9f);
            }
            var worn = share >= 1f ? 1f : Smooth((Noise(3, x / 7.5f, z / 7.5f) - (0.85f - share * 0.7f)) / 0.3f); a *= worn;
            // out over the paving beside it
            if (own > 0f && here >= 0 && Laid(here)) a = Math.Max(a, Smooth(1f - own / (0.3f + 2.6f * Noise(4, x / 2.7f, z / 2.7f))) * worn);
            if (_inside) return a;
            // away to nothing before the map ends
            var edge = Math.Min(Math.Min(x + _p.Width / 2, _p.Width / 2 - x), Math.Min(z + _p.Depth / 2, _p.Depth / 2 - z));
            return a * Smooth((edge - 0.1f - 2.4f * Noise(5, x / 3.7f, z / 3.7f)) / 1.3f);
        }

        /// <summary>How much of a paving is left at a point, 0..1: broken for a metre along loose ground and at the map's edge, whole
        /// at a wall, a quay and where another paving begins.</summary>
        public float PavedAt(string floor, float x, float z)
        {
            var left = 1f;
            if (Frayed && floor is ("concrete" or "tiles"))   // (a road or a railway runs on into the country)
            {
                var edge = Math.Min(Math.Min(x + _p.Width / 2, _p.Width / 2 - x), Math.Min(z + _p.Depth / 2, _p.Depth / 2 - z));
                if (edge < 4.2f) left = Smooth((edge - 0.1f - 2.2f * Noise(9, x / 2.9f, z / 2.9f) - 0.7f * Noise(10, x / 1.1f, z / 1.1f)) / 1.1f);
            }
            var d = To(x, z, 1.3f, (i, j) => !In(i, j) || (!Shut(j * _p.Columns + i) && _loose(_floor[j * _p.Columns + i])));
            if (d >= 1.3f) return left;
            var n = Noise(6, x / 2.3f, z / 2.3f);
            return Math.Min(left, d < 0.05f ? 0.15f + 0.6f * n : Math.Min(1f, 0.72f + 0.5f * n));
        }

        /// <summary>The dirt along a paving's joint with other ground, 0..1.</summary>
        public float SeamAt(string floor, float x, float z)
        {
            var other = To(x, z, 0.05f, (i, j) => In(i, j) && !Shut(j * _p.Columns + i) && _floor[j * _p.Columns + i] != floor);
            return other >= 0.05f ? 0f : 0.5f + 0.4f * Noise(7, x / 1.9f, z / 1.9f);
        }

        /// <summary>How far a loose bank runs down into the shallows at a metre from the water's edge, 0..1.</summary>
        public float ShoreAt(float x, float z) => Smooth((Noise(8, x / 2.1f, z / 2.1f) - 0.3f) * 1.9f) * 0.85f;
    }
}
