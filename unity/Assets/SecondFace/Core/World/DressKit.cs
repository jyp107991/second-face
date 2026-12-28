using System;
using System.Collections.Generic;

namespace SecondFace.Core.World
{
    /// <summary>
    /// What lies about in a lived-in or a ruined place, made of few triangles from a seed (docs/DESIGN_UNITY.md §3: salvaged,
    /// coloured, worked with): crates, sacks, drums, sheets and pipes, stalls and their goods, washing, mats, rubble, wrecked
    /// furniture, weeds, litter. Everything is drawn by one material (SecondFace/Dress: a stack of surfaces, one <see cref="Skin"/>
    /// a slice, the colour in the vertices), so a cell of a place is one draw however much lies in it. The game makes the meshes
    /// when a place comes in (Game PlaceDressing) from the list <see cref="PlaceDress"/> planned: nothing of it is stored but
    /// kinds and points. Pure: the tests count and measure the same pieces the game draws. A thing's back is its +z (a wall is
    /// behind it), its front its −z.
    /// </summary>
    public static partial class DressKit
    {
        /// <summary>The surfaces (slices of the texture arrays, in this order; the editor's DressBuild bakes them).</summary>
        public enum Skin { Planks, Timber, Bark, Rust, Tin, Scrap, Steel, Paint, Concrete, Brick, Canvas, Burlap, Tile, Earth, Rubble, Plaster, Plain, Print, Carton, Net, Grass, Leaf, Clipped }

        /// <summary>Where a surface comes from: a library texture (null: drawn by DressBuild), the metres one tile covers, how
        /// far its colour is the vertex's (0: its own, the vertex colour <see cref="Own"/> leaves it as it is; 1: the texture is
        /// only detail), its metal, its smoothness scale.</summary>
        public readonly struct Source
        {
            public readonly string Library; public readonly float Metres, Recolour, Metal, Smooth;
            public Source(string library, float metres, float recolour, float metal = 0, float smooth = 1) { Library = library; Metres = metres; Recolour = recolour; Metal = metal; Smooth = smooth; }
        }

        public static readonly Source[] Skins =
        {
            new("planks", 1.6f, 0.75f), new("wood_floor", 1.6f, 0.85f), new("bark_brown", 1.2f, 0.5f), new("rust", 1.4f, 0f, 0.35f, 0.7f), new("tin", 1f, 0.8f, 0.55f, 0.8f),
            new("scrap", 1.5f, 0f, 0.4f, 0.8f), new("steel", 1.5f, 0.8f, 0.7f), new(null, 1.5f, 1f, 0.1f), new("concrete", 1.6f, 0.9f), new("brick", 2f, 0.85f),
            new("canvas", 0.8f, 1f), new("burlap", 0.7f, 0.7f), new("tiles", 3f, 0.6f), new("scrub_soil", 3f, 0.8f), new("rubble", 2.4f, 0.8f), new("adobe", 1.6f, 0.9f),
            new(null, 1f, 1f, 0, 1), new(null, 1f, 1f), new(null, 0.8f, 1f), new(null, 0.6f, 1f), new(null, 1f, 1f), new(null, 1f, 1f), new(null, 0.8f, 1f),
        };

        /// <summary>Drawn with holes in it (nets, grass, leaves): in the mesh of cut-out faces.</summary>
        public static bool CutOut(Skin s) => s is Skin.Net or Skin.Grass or Skin.Leaf;

        public struct Vert
        {
            public float X, Y, Z, Nx, Ny, Nz, Tx, Ty, Tz, U, V;
            /// <summary>The colour (sRGB) and how much light reaches it (1 open, less where it meets the ground).</summary>
            public float R, G, B, Ao;
            public float Slice;
            /// <summary>Over 0: it glows by so much; under 0: it sways in the wind by so many metres.</summary>
            public float Life;
        }

        /// <summary>A box of something solid (turned about y): it casts the shadow and, where <see cref="Walk"/>, is walked round;
        /// what is <see cref="Soft"/> (cloth, leaves, net) stops no shot (<see cref="PlaceCover"/>); one <see cref="Unseen"/> casts
        /// nothing (<see cref="Enclose"/>).</summary>
        public struct Solid { public float X, Y, Z, Sx, Sy, Sz, Yaw; public bool Walk, Soft, Unseen; }

        /// <summary>Nothing whose top is this high or higher is walked through (m: a knee), unless all of it hangs over
        /// <see cref="Chest"/>.</summary>
        public const float Knee = 0.45f, Chest = 1.7f;
        /// <summary>A person's middle keeps 0.3 m off what is walked round: what stands out from it no further than this is not met.</summary>
        public const float Spare = 0.2f;

        /// <summary>The rule for every maker alike: whatever of a thing (unturned) is at a knee's height or over it and stands out from
        /// the boxes it is walked round by gets a box of its own.</summary>
        public static void Enclose(Made m)
        {
            const float C = 0.25f;
            var top = new Dictionary<(int, int), (float X0, float Z0, float X1, float Z1, float Y)>();
            foreach (var v in m.V)
            {
                if (v.Y < Knee || v.Y > Chest || m.Solids.Exists(s => s.Walk && Off(s, v.X, v.Z) <= Spare)) continue;
                var at = ((int)Math.Floor(v.X / C), (int)Math.Floor(v.Z / C));
                top[at] = top.TryGetValue(at, out var b) ? (Math.Min(b.X0, v.X), Math.Min(b.Z0, v.Z), Math.Max(b.X1, v.X), Math.Max(b.Z1, v.Z), Math.Max(b.Y, v.Y)) : (v.X, v.Z, v.X, v.Z, v.Y);
            }
            while (top.Count > 0)
            {
                // (what lies together, a quarter metre's gap at most, is one box)
                var order = new List<(int X, int Z)>(top.Keys); order.Sort(); var heap = new Stack<(int X, int Z)>(); heap.Push(order[0]);
                var all = top[order[0]]; top.Remove(order[0]);
                while (heap.Count > 0)
                {
                    var k = heap.Pop();
                    for (var dz = -2; dz <= 2; dz++)
                        for (var dx = -2; dx <= 2; dx++)
                            if (top.Remove((k.X + dx, k.Z + dz), out var b)) { all = (Math.Min(all.X0, b.X0), Math.Min(all.Z0, b.Z0), Math.Max(all.X1, b.X1), Math.Max(all.Z1, b.Z1), Math.Max(all.Y, b.Y)); heap.Push((k.X + dx, k.Z + dz)); }
                }
                m.Solids.Add(new Solid { X = (all.X0 + all.X1) / 2, Y = all.Y / 2, Z = (all.Z0 + all.Z1) / 2, Sx = Math.Max(0.12f, all.X1 - all.X0), Sy = all.Y, Sz = Math.Max(0.12f, all.Z1 - all.Z0), Walk = true, Unseen = true });
            }
        }

        /// <summary>How far a point on the ground is from a box (0 in it).</summary>
        public static float Off(in Solid s, float x, float z)
        {
            float c = (float)Math.Cos(s.Yaw * Math.PI / 180), n = (float)Math.Sin(s.Yaw * Math.PI / 180), dx = x - s.X, dz = z - s.Z;
            float lx = Math.Max(0, Math.Abs(dx * c - dz * n) - s.Sx / 2), lz = Math.Max(0, Math.Abs(dx * n + dz * c) - s.Sz / 2);
            return (float)Math.Sqrt(lx * lx + lz * lz);
        }

        /// <summary>A stain or a mark on the ground, drawn over it.</summary>
        public struct Blot { public Mark Mark; public float X, Y, Z, Sx, Sz, Yaw; public Rgb Tint; public float A; }

        /// <summary>The marks, cells of the overlay's sheet (4 × 4).</summary>
        public enum Mark { Contact, Stain, Oil, Soot, Puddle, Cracks, Drift, Gravel, Stripes, Arrow, Number, Leaves, Splash, Track, Tread, Moss }

        /// <summary>The light a sign, a screen or a tube of the city throws on the street (a "glow": light alone, its look the
        /// colour here times four, and how far it reaches).</summary>
        public static readonly Rgb[] Glows =
        {
            C(0xe4f0ff), C(0xffecc8), C(0xffc040), C(0xff8a30), C(0xff3a20), C(0xff5c9a), C(0xff2a8a), C(0xa040ff), C(0x40a0ff), C(0x20e0ff), C(0x50ff90), C(0xa0ffd0),
        };

        /// <summary>The look of a glow of a colour and a sign's size (m²).</summary>
        public static int GlowOf(Rgb tint, float area)
        {
            int best = 0; var least = 9f;
            for (var k = 0; k < Glows.Length; k++)
            {
                float r = Glows[k].R - tint.R, g = Glows[k].G - tint.G, b = Glows[k].B - tint.B, d = r * r + g * g + b * b;
                if (d < least) { least = d; best = k; }
            }
            return best * 4 + Math.Clamp((int)(area * 0.8f), 0, 3);
        }

        /// <summary>A lamp's light at night: where it is, how far it reaches, its colour and strength.</summary>
        public struct Pool { public float X, Y, Z, R; public Rgb Tint; public float A; }

        /// <summary>What a cell of a place is made of.</summary>
        public sealed class Made
        {
            public readonly List<Vert> V = new(); public readonly List<int> I = new();
            public readonly List<Vert> CutV = new(); public readonly List<int> CutI = new();
            public readonly List<Solid> Solids = new();
            public readonly List<Blot> Blots = new();
            public readonly List<Pool> Pools = new();
            /// <summary>What is long and thin in it (boards, beams, poles; no wires), where that is asked for.</summary>
            public List<Beam> Beams;
            public int Triangles => (I.Count + CutI.Count) / 3;
        }

        /// <summary>A board, a beam or a pole from end to end, and half its thickness.</summary>
        public readonly struct Beam
        {
            public readonly float X0, Y0, Z0, X1, Y1, Z1, R;
            public Beam(float x0, float y0, float z0, float x1, float y1, float z1, float r) { X0 = x0; Y0 = y0; Z0 = z0; X1 = x1; Y1 = y1; Z1 = z1; R = r; }
        }

        /// <summary>One thing put down: its kind, its place, its turn, and the seed everything about it comes from.</summary>
        public struct Thing
        {
            public string Kind;
            public float X, Y, Z, Yaw, Scale;
            public int Seed;
            /// <summary>Whose cloths and paints colour it (<see cref="Cloths"/>); over that, for what is strung overhead, its length
            /// (<see cref="Long"/>).</summary>
            public int Colours;
        }

        // --- colours -----------------------------------------------------------------------------------------------------

        public static Rgb C(int hex) => new(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f);
        private static Rgb[] P(params int[] hex) { var r = new Rgb[hex.Length]; for (var k = 0; k < hex.Length; k++) r[k] = C(hex[k]); return r; }

        /// <summary>The vertex colour that leaves a surface its own.</summary>
        public static readonly Rgb Own = new(0.735f, 0.735f, 0.735f);

        /// <summary>Cloth and paint by people: 0 the frontier's sun-bleached dyes, 1 a camp's drab with a loud thing in it, 2 the
        /// shore's oilskins, 3 the timber's plaids, 4 a shelter's issue, 5 the city's plastics, 6 the rich quarter's whites, 7 a
        /// ruin's faded nothing.</summary>
        public static readonly Rgb[][] Cloths =
        {
            P(0xb5533c, 0xd9a441, 0x3f7f86, 0x8c4a5e, 0xe3d3b0, 0x6e8f5a, 0x4a6a9a, 0xc97b4a),
            P(0x6b6a4a, 0x8a7a55, 0xa83a2a, 0x3d4a42, 0x9a8a70, 0xc9a030, 0x54483c),
            P(0xe0a030, 0x2f6f8f, 0xc8502f, 0xd8d4c4, 0x3f8f7f, 0x7f3f3f, 0x4a5a6a),
            P(0xa03a30, 0x3f5f45, 0xd0b070, 0x31506e, 0x7a4a34, 0xcfc6b0),
            P(0x6f8f9f, 0xc9c2b0, 0xa87a4a, 0x5f7f6a, 0xd2a05a, 0x8a8f94),
            P(0xe0402f, 0x2f8fd0, 0xf0b030, 0x3faf6a, 0xd05090, 0x7050b0, 0xe8e4da, 0x30b8b0),
            P(0xf0ece2, 0xb8c4c8, 0x9fb39a, 0xd8c8a0, 0x7f8f9a, 0xc0a890),
            P(0x8f8a7c, 0x7a7466, 0x9a8f7a, 0x6f7a78, 0x8a6f5a),
        };
        private static readonly Rgb[] Drums = P(0x2f6a8f, 0xb0402f, 0x4f7a4a, 0xd0982f, 0x6a5a50, 0x7f8a8c, 0x9a5a34);
        private static readonly Rgb[] Woods = P(0xa88a64, 0x8a6f50, 0x9f9282, 0x74604a, 0xb89a72);
        private static readonly Rgb[] Goods = P(0xc8402f, 0xd9a02f, 0x7a9a3a, 0xa8553a, 0xe0c890, 0x8a4a6a, 0xd87a30, 0x5f7f3f);
        private static readonly Rgb[] Glass = P(0x3f6f4f, 0x6a4a2a, 0x9fb8b0, 0x2f4f6f, 0xc0b890);
        private static readonly Rgb[] Lights = P(0xffb060, 0xffc070, 0xff9a50);
        private static readonly Rgb[] Neons = P(0xff2a8a, 0x20e8ff, 0xa040ff, 0xff5030, 0xffc040, 0x40ff9a);
        private static readonly Rgb[] Greens = P(0x6f8246, 0x5f7a40, 0x87894a, 0xa3985a, 0x587644);
        /// <summary>What the wind leaves in the corners, by the same eight: dust, soot and mud.</summary>
        private static readonly Rgb[] Drifts = P(0xb09468, 0x9c8160, 0xc2ad86, 0x6a5840, 0x857c6e, 0x4c463e, 0x96907f, 0x9a8668);

        // --- making ------------------------------------------------------------------------------------------------------

        /// <summary>Makes a thing into a cell's meshes.</summary>
        public static void Make(in Thing t, Made into) => new Maker(into, t).Run(t.Kind);

        /// <summary>A thing's reach from its middle, its height, its triangles, and whether it is walked round (for the planner
        /// and the tests).</summary>
        /// <summary>What stands on crossed braces: the only things in which boards cross.</summary>
        public static readonly HashSet<string> Braced = new() { "water_tower", "hoist", "cable_tower" };

        /// <summary>Where two boards, beams or poles of a thing lie across one another in an X: they touch well inside both, at a
        /// slant, or squarely and by themselves (many squarely over many are joinery: a pallet, a stack; so is what crosses an upright: a
        /// window, a frame). What is braced has its braces (<see cref="Braced"/>).</summary>
        public static List<(float X, float Y, float Z)> Crosses(in Thing t)
        {
            var m = new Made { Beams = new List<Beam>() }; Make(t, m); var at = new List<(float, float, float)>(); var b = m.Beams; var square = new List<(int I, int J, (float, float, float) At)>(); var times = new int[b.Count];
            for (var i = 0; i < b.Count; i++)
                for (var j = i + 1; j < b.Count; j++)
                {
                    Beam p = b[i], q = b[j]; double ux = p.X1 - p.X0, uy = p.Y1 - p.Y0, uz = p.Z1 - p.Z0, vx = q.X1 - q.X0, vy = q.Y1 - q.Y0, vz = q.Z1 - q.Z0, wx = p.X0 - q.X0, wy = p.Y0 - q.Y0, wz = p.Z0 - q.Z0;
                    double a = ux * ux + uy * uy + uz * uz, c = vx * vx + vy * vy + vz * vz, e = ux * vx + uy * vy + uz * vz, d = ux * wx + uy * wy + uz * wz, f = vx * wx + vy * wy + vz * wz, den = a * c - e * e;
                    var cos = Math.Abs(e) / Math.Sqrt(a * c); if (cos > 0.94) continue;   // (within 20° of one line)
                    double s = (e * f - c * d) / den, r = (a * f - e * d) / den; if (s < 0.14 || s > 0.86 || r < 0.14 || r > 0.86) continue;
                    double x = wx + s * ux - r * vx, y = wy + s * uy - r * vy, z = wz + s * uz - r * vz;
                    if (x * x + y * y + z * z >= (p.R + q.R + 0.06) * (p.R + q.R + 0.06)) continue;
                    var here = ((float)(p.X0 + s * ux), (float)(p.Y0 + s * uy), (float)(p.Z0 + s * uz)); if (cos > 0.09) at.Add(here); else if (Math.Max(uy * uy / a, vy * vy / c) < 0.7) { square.Add((i, j, here)); times[i]++; times[j]++; }
                }
            foreach (var (i, j, here) in square) if (times[i] == 1 && times[j] == 1) at.Add(here);
            return at;
        }

        public static (float Radius, float Height, int Triangles, bool Blocks) Measure(string kind, int seed = 1)
        {
            var m = new Made();
            Make(new Thing { Kind = kind, Scale = 1, Seed = seed, Colours = 0 }, m);
            float r = 0, h = 0;
            foreach (var v in m.V) { r = Math.Max(r, (float)Math.Sqrt(v.X * v.X + v.Z * v.Z)); h = Math.Max(h, v.Y); }
            foreach (var v in m.CutV) { r = Math.Max(r, (float)Math.Sqrt(v.X * v.X + v.Z * v.Z)); h = Math.Max(h, v.Y); }
            var blocks = false;
            foreach (var s in m.Solids) blocks |= s.Walk;
            return (r, h, m.Triangles, blocks);
        }

        private readonly struct Turn
        {
            // columns: where x, y and z go
            public readonly float Xx, Xy, Xz, Yx, Yy, Yz, Zx, Zy, Zz;
            public Turn(float xx, float xy, float xz, float yx, float yy, float yz, float zx, float zy, float zz) { Xx = xx; Xy = xy; Xz = xz; Yx = yx; Yy = yy; Yz = yz; Zx = zx; Zy = zy; Zz = zz; }
            public static readonly Turn None = new(1, 0, 0, 0, 1, 0, 0, 0, 1);
            private const float D = (float)Math.PI / 180f;
            /// <summary>About y: +z towards +x (Unity's yaw).</summary>
            public static Turn Yaw(float a) { float c = (float)Math.Cos(a * D), s = (float)Math.Sin(a * D); return new Turn(c, 0, -s, 0, 1, 0, s, 0, c); }
            /// <summary>About x: +z down, the top towards +z (Unity's pitch).</summary>
            public static Turn Pitch(float a) { float c = (float)Math.Cos(a * D), s = (float)Math.Sin(a * D); return new Turn(1, 0, 0, 0, c, s, 0, -s, c); }
            /// <summary>About z: +x up, the top towards −x.</summary>
            public static Turn Roll(float a) { float c = (float)Math.Cos(a * D), s = (float)Math.Sin(a * D); return new Turn(c, s, 0, -s, c, 0, 0, 0, 1); }
            public (float X, float Y, float Z) Go(float x, float y, float z) => (Xx * x + Yx * y + Zx * z, Xy * x + Yy * y + Zy * z, Xz * x + Yz * y + Zz * z);
            public static Turn operator *(Turn a, Turn b)
            {
                var x = a.Go(b.Xx, b.Xy, b.Xz); var y = a.Go(b.Yx, b.Yy, b.Yz); var z = a.Go(b.Zx, b.Zy, b.Zz);
                return new Turn(x.X, x.Y, x.Z, y.X, y.Y, y.Z, z.X, z.Y, z.Z);
            }
        }

        /// <summary>The shapes everything is made of; the things themselves are in DressKit.Things.</summary>
        private sealed partial class Maker
        {
            private readonly Made _m;
            private readonly Rng _r;
            private readonly int _look;
            private readonly float _scale, _long;
            private readonly Rgb[] _cloths;
            private int _n;
            private Turn _t;
            private float _x, _y, _z;
            private readonly Stack<(Turn T, float X, float Y, float Z)> _stack = new();
            private readonly float _ground;
            private float _life;

            public Maker(Made m, in Thing t)
            {
                _m = m; _look = t.Seed; _r = new Rng(unchecked((uint)t.Seed * 2654435761u + 977u)); _scale = t.Scale <= 0 ? 1 : t.Scale;
                _n = t.Colours < 0 ? 0 : t.Colours % Cloths.Length; _cloths = Cloths[_n]; _long = LengthOf(Math.Max(0, t.Colours));
                _t = Turn.Yaw(t.Yaw); _x = t.X; _y = t.Y; _z = t.Z; _ground = t.Y;
            }

            private float R(float a, float b) => (float)_r.Range(a, b);
            private bool Half(double p = 0.5) => _r.Chance(p);
            private T Pick<T>(params T[] of) => of[Math.Min(of.Length - 1, (int)(_r.Next() * of.Length))];
            private Rgb Cloth() => Shade(Pick(_cloths), R(0.82f, 1.08f));
            private Rgb Wood() => Shade(Pick(Woods), R(0.85f, 1.1f));
            private static Rgb Shade(Rgb c, float k) => new(Math.Min(1, c.R * k), Math.Min(1, c.G * k), Math.Min(1, c.B * k));
            private static readonly Rgb Dark = C(0x2c2a28), Pale = C(0xcfc8ba), Iron = C(0x6a6660);

            private void Push(float x, float y, float z, Turn? turn = null)
            {
                _stack.Push((_t, _x, _y, _z));
                var (a, b, c) = _t.Go(x * _scale, y * _scale, z * _scale);
                _x += a; _y += b; _z += c;
                if (turn != null) _t = _t * turn.Value;
            }
            private void Pop() => (_t, _x, _y, _z) = _stack.Pop();
            private void In(float x, float y, float z, float yaw, Action a) { Push(x, y, z, Turn.Yaw(yaw)); a(); Pop(); }

            /// <summary>What years of sun, dust and hands make of a colour: the dye gone out of it and neither white nor black left; paler
            /// with dust where it faces up, the ground's own colour at its foot, and darker in patches where it is handled and rained
            /// on. The rich quarter's things are washed. What shines is left as it is.</summary>
            private Rgb Worn(Rgb c, Skin skin, float x, float y, float z, float up)
            {
                if (skin is Skin.Grass or Skin.Leaf or Skin.Clipped or Skin.Print) return c;
                // (brick that has lain in the sun is brown and pale, not red)
                if (skin == Skin.Brick) c = new Rgb(c.R + (0.60f - c.R) * 0.6f, c.G + (0.51f - c.G) * 0.6f, c.B + (0.43f - c.B) * 0.6f);
                var rich = _n == 6; float most = Math.Max(c.R, Math.Max(c.G, c.B)), grey = 0.3f * c.R + 0.59f * c.G + 0.11f * c.B;
                if (skin is not (Skin.Rust or Skin.Scrap))
                {
                    // (how long this one has stood out: some are newer)
                    var old = 0.5f + 0.5f * ((_look * 37 + 11) % 48) / 47f; var bare = skin is Skin.Planks or Skin.Timber or Skin.Bark or Skin.Brick or Skin.Burlap or Skin.Carton or Skin.Tin or Skin.Earth or Skin.Rubble;
                    var dye = rich ? 0.86f : 1f - (bare ? 0.2f : 0.46f) * old * (_n == 5 ? 0.8f : 1f); var top = (rich ? 0.1f + 0.74f * most : bare ? 0.09f + 0.8f * most : 0.115f + 0.66f * most) / Math.Max(0.02f, most);
                    c = new Rgb((grey + (c.R - grey) * dye) * top, (grey + (c.G - grey) * dye) * top, (grey + (c.B - grey) * dye) * top);
                }
                var dust = Drifts[_n]; float foot = Math.Max(0f, 1f - (y - _ground) / 0.32f), lies = (rich ? 0.05f : 0.17f) * Math.Max(0f, up) + (rich ? 0.12f : 0.36f) * foot * foot;
                var hand = 1f - (rich ? 0.08f : 0.26f) * Blotch(x * 1.9f + y * 1.3f, z * 1.9f - y * 0.7f);
                return new Rgb((c.R + (dust.R * 0.82f - c.R) * lies) * hand, (c.G + (dust.G * 0.82f - c.G) * lies) * hand, (c.B + (dust.B * 0.82f - c.B) * lies) * hand);
            }

            private static float Blotch(float x, float z)
            {
                int i = (int)Math.Floor(x), j = (int)Math.Floor(z); float u = x - i, v = z - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
                float H(int a, int b) => (float)Hash.Hash2(a, b, 911);
                return (H(i, j) * (1 - u) + H(i + 1, j) * u) * (1 - v) + (H(i, j + 1) * (1 - u) + H(i + 1, j + 1) * u) * v;
            }

            /// <summary>Light falls off towards the ground things stand on.</summary>
            private float Ao(float y) => 0.62f + 0.38f * Math.Min(1f, Math.Max(0f, (y - _ground) / 0.45f));

            private int V(bool cut, float x, float y, float z, float nx, float ny, float nz, float tx, float ty, float tz, float u, float v, Skin skin, Rgb tint, float ao = 1, float life = 0)
            {
                var p = _t.Go(x * _scale, y * _scale, z * _scale); var n = _t.Go(nx, ny, nz); var t = _t.Go(tx, ty, tz);
                var list = cut ? _m.CutV : _m.V;
                var wy = _y + p.Y;
                if (life <= 0 && _life <= 0) tint = Worn(tint, skin, _x + p.X, wy, _z + p.Z, n.Y);
                list.Add(new Vert
                {
                    X = _x + p.X, Y = wy, Z = _z + p.Z, Nx = n.X, Ny = n.Y, Nz = n.Z, Tx = t.X, Ty = t.Y, Tz = t.Z, U = u, V = v,
                    R = tint.R, G = tint.G, B = tint.B, Ao = Ao(wy) * ao, Slice = (int)skin, Life = life != 0 ? life : _life,
                });
                return list.Count - 1;
            }

            // (corners clockwise seen from outside: Unity's front face)
            private void Quad(bool cut, int a, int b, int c, int d) { var i = cut ? _m.CutI : _m.I; i.Add(a); i.Add(b); i.Add(c); i.Add(a); i.Add(c); i.Add(d); }
            private void Tri(int a, int b, int c) { _m.I.Add(a); _m.I.Add(b); _m.I.Add(c); }

            /// <summary>A box about a point, narrower at the top by <paramref name="taper"/>; no underside unless asked.</summary>
            private void Box(float x, float y, float z, float sx, float sy, float sz, Skin skin, Rgb tint, float taper = 1, bool along = false, bool bottom = false)
            {
                float hx = sx / 2, hy = sy / 2, hz = sz / 2, m = Skins[(int)skin].Metres;
                if (_m.Beams != null) { if (sx >= sy && sx >= sz) Beamed(x - hx, y, z, x + hx, y, z, Math.Max(sy, sz)); else if (sy >= sz) Beamed(x, y - hy, z, x, y + hy, z, Math.Max(sx, sz)); else Beamed(x, y, z - hz, x, y, z + hz, Math.Max(sx, sy)); }
                float u0 = R(0, 1), v0 = R(0, 1);
                void Face(float nx, float ny, float nz, float tx, float ty, float tz, (float X, float Y, float Z) a, (float X, float Y, float Z) b, (float X, float Y, float Z) c, (float X, float Y, float Z) d, float w, float h)
                {
                    w /= m; h /= m;
                    int At((float X, float Y, float Z) q, float u, float v) => V(false, x + q.X, y + q.Y, z + q.Z, nx, ny, nz, tx, ty, tz, along ? v0 + v : u0 + u, along ? u0 + u : v0 + v, skin, tint);
                    Quad(false, At(a, 0, 0), At(b, 0, h), At(c, w, h), At(d, w, 0));
                }
                float kx = hx * taper, kz = hz * taper;
                Face(0, 1, 0, 1, 0, 0, (-kx, hy, -kz), (-kx, hy, kz), (kx, hy, kz), (kx, hy, -kz), sx, sz);
                Face(0, 0, -1, 1, 0, 0, (-hx, -hy, -hz), (-kx, hy, -kz), (kx, hy, -kz), (hx, -hy, -hz), sx, sy);
                Face(0, 0, 1, -1, 0, 0, (hx, -hy, hz), (kx, hy, kz), (-kx, hy, kz), (-hx, -hy, hz), sx, sy);
                Face(1, 0, 0, 0, 0, 1, (hx, -hy, -hz), (kx, hy, -kz), (kx, hy, kz), (hx, -hy, hz), sz, sy);
                Face(-1, 0, 0, 0, 0, -1, (-hx, -hy, hz), (-kx, hy, kz), (-kx, hy, -kz), (-hx, -hy, -hz), sz, sy);
                if (bottom) Face(0, -1, 0, 1, 0, 0, (-hx, -hy, hz), (-hx, -hy, -hz), (hx, -hy, -hz), (hx, -hy, hz), sx, sz);
            }

            /// <summary>A round thing about its own y from rings (radius, height), capped at the top; <paramref name="open"/>: a hole
            /// that deep, with its bottom.</summary>
            private void Lathe(float x, float y, float z, (float R, float Y)[] rings, int sides, Skin skin, Rgb tint, bool cap = true, float open = 0, Rgb? inside = null)
            {
                if (_m.Beams != null) Beamed(x, y + rings[0].Y, z, x, y + rings[^1].Y, z, 2 * rings[0].R);
                float m = Skins[(int)skin].Metres, round = 2 * (float)Math.PI * rings[0].R / m, u0 = R(0, 1), turn = R(0, 1);
                (float C, float S) Round(int s) { var t = (s + turn) * 2 * Math.PI / sides; return ((float)Math.Cos(t), (float)Math.Sin(t)); }
                var prev = -1;
                for (var k = 0; k < rings.Length; k++)
                {
                    var (r, h) = rings[k];
                    // the slope of the side at this ring
                    var a = rings[Math.Max(0, k - 1)]; var b = rings[Math.Min(rings.Length - 1, k + 1)];
                    float dy = b.Y - a.Y, dr = a.R - b.R, l = (float)Math.Sqrt(dy * dy + dr * dr); if (l < 1e-5f) { l = 1; dy = 1; }
                    var first = -1;
                    for (var s = 0; s <= sides; s++)
                    {
                        var (c, q) = Round(s);
                        var v = V(false, x + c * r, y + h, z + q * r, c * dy / l, dr / l, q * dy / l, -q, 0, c, u0 + s * round / sides, h / m, skin, tint);
                        if (s == 0) first = v;
                    }
                    if (prev >= 0) for (var s = 0; s < sides; s++) Quad(false, prev + s, first + s, first + s + 1, prev + s + 1);
                    prev = first;
                }
                if (!cap) return;
                var (tr, ty) = rings[rings.Length - 1];
                if (open > 0) tr *= 0.92f;
                var top = ty - open; var fill = inside ?? tint;
                var mid = V(false, x, y + top, z, 0, 1, 0, 1, 0, 0, 0.5f, 0.5f, skin, fill, open > 0 ? 0.55f : 1);
                var rim = _m.V.Count;
                for (var s = 0; s <= sides; s++) { var (c, q) = Round(s); V(false, x + c * tr, y + top, z + q * tr, 0, 1, 0, 1, 0, 0, 0.5f + c * tr / m, 0.5f + q * tr / m, skin, fill, open > 0 ? 0.6f : 1); }
                for (var s = 0; s < sides; s++) Tri(mid, rim + s + 1, rim + s);
                if (open <= 0) return;
                // the inner side
                var lip = _m.V.Count;
                for (var s = 0; s <= sides; s++) { var (c, q) = Round(s); V(false, x + c * tr, y + ty, z + q * tr, -c, 0, -q, q, 0, -c, u0 + s * round / sides, ty / m, skin, tint, 0.9f); }
                var low = _m.V.Count;
                for (var s = 0; s <= sides; s++) { var (c, q) = Round(s); V(false, x + c * tr, y + top, z + q * tr, -c, 0, -q, q, 0, -c, u0 + s * round / sides, top / m, skin, tint, 0.5f); }
                for (var s = 0; s < sides; s++) Quad(false, low + s + 1, lip + s + 1, lip + s, low + s);
            }

            private void Beamed(float x0, float y0, float z0, float x1, float y1, float z1, float thick)
            {
                float l = (float)Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0) + (z1 - z0) * (z1 - z0)); if (l < 0.6f || thick > 0.36f || thick < 0.03f || l < thick * 4) return;
                var (ax, ay, az) = _t.Go(x0 * _scale, y0 * _scale, z0 * _scale); var (bx, by, bz) = _t.Go(x1 * _scale, y1 * _scale, z1 * _scale);
                _m.Beams.Add(new Beam(_x + ax, _y + ay, _z + az, _x + bx, _y + by, _z + bz, thick * _scale / 2));
            }

            private void Cyl(float x, float y, float z, float r, float h, int sides, Skin skin, Rgb tint, bool cap = true) => Lathe(x, y, z, new[] { (r, 0f), (r, h) }, sides, skin, tint, cap);

            /// <summary>A tube through points.</summary>
            private void Tube((float X, float Y, float Z)[] p, float r, int sides, Skin skin, Rgb tint)
            {
                var m = Skins[(int)skin].Metres; float run = 0; var prev = -1;
                if (_m.Beams != null && p.Length == 2) Beamed(p[0].X, p[0].Y, p[0].Z, p[1].X, p[1].Y, p[1].Z, 2 * r);
                for (var k = 0; k < p.Length; k++)
                {
                    var a = p[Math.Max(0, k - 1)]; var b = p[Math.Min(p.Length - 1, k + 1)];
                    float dx = b.X - a.X, dy = b.Y - a.Y, dz = b.Z - a.Z, l = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz); if (l < 1e-5f) { l = 1; dx = 1; }
                    dx /= l; dy /= l; dz /= l;
                    // across: level and square to the run; up: square to both
                    float ax = -dz, az = dx, al = (float)Math.Sqrt(ax * ax + az * az); if (al < 1e-3f) { ax = 1; az = 0; al = 1; }
                    ax /= al; az /= al;
                    float ux = -dy * az, uy = dx * az - dz * ax, uz = dy * ax;
                    if (k > 0) { var q = p[k - 1]; run += (float)Math.Sqrt((p[k].X - q.X) * (p[k].X - q.X) + (p[k].Y - q.Y) * (p[k].Y - q.Y) + (p[k].Z - q.Z) * (p[k].Z - q.Z)); }
                    var first = _m.V.Count;
                    for (var s = 0; s <= sides; s++)
                    {
                        var t = s * 2 * Math.PI / sides; float c = (float)Math.Cos(t), n = (float)Math.Sin(t);
                        float nx = ax * c + ux * n, ny = uy * n, nz = az * c + uz * n;
                        V(false, p[k].X + nx * r, p[k].Y + ny * r, p[k].Z + nz * r, nx, ny, nz, dx, dy, dz, run / m, s * 0.25f, skin, tint);
                    }
                    if (prev >= 0) for (var s = 0; s < sides; s++) Quad(false, prev + s, first + s, first + s + 1, prev + s + 1);
                    prev = first;
                }
            }

            private void Pole(float x0, float y0, float z0, float x1, float y1, float z1, float r, Skin skin, Rgb tint, int sides = 5) => Tube(new[] { (x0, y0, z0), (x1, y1, z1) }, r, sides, skin, tint);

            /// <summary>A sheet over a grid of points (cloth, tarpaulin, a hull), its normals from its own shape.</summary>
            private void Sheet(int nu, int nv, Func<float, float, (float X, float Y, float Z)> at, float w, float h, Skin skin, Func<float, float, Rgb> tint, Func<float, float, float> life = null, bool both = false)
            {
                float m = Skins[(int)skin].Metres, u0 = R(0, 1), v0 = R(0, 1); var cut = CutOut(skin);
                // which way it faces: a cloth lies face up; one that hangs is drawn on both sides (nets and leaves always are)
                var (ma, mb, mc, md) = (at(0.4f, 0.5f), at(0.6f, 0.5f), at(0.5f, 0.4f), at(0.5f, 0.6f));
                float fx = (md.Y - mc.Y) * (mb.Z - ma.Z) - (md.Z - mc.Z) * (mb.Y - ma.Y), fy = (md.Z - mc.Z) * (mb.X - ma.X) - (md.X - mc.X) * (mb.Z - ma.Z), fz = (md.X - mc.X) * (mb.Y - ma.Y) - (md.Y - mc.Y) * (mb.X - ma.X);
                var up = fy / Math.Max(1e-9f, (float)Math.Sqrt(fx * fx + fy * fy + fz * fz));
                for (var side = cut || up > 0.5f && !both ? 1 : -1; side <= (cut || up > -0.5f || both ? 1 : -1); side += 2)
                {
                    var first = cut ? _m.CutV.Count : _m.V.Count;
                    for (var j = 0; j <= nv; j++)
                        for (var i = 0; i <= nu; i++)
                        {
                            float u = i / (float)nu, v = j / (float)nv, e = 0.5f / Math.Max(nu, nv);
                            var p = at(u, v); var a = at(Math.Min(1, u + e), v); var b = at(Math.Max(0, u - e), v); var c = at(u, Math.Min(1, v + e)); var d = at(u, Math.Max(0, v - e));
                            float ax = a.X - b.X, ay = a.Y - b.Y, az = a.Z - b.Z, bx = c.X - d.X, by = c.Y - d.Y, bz = c.Z - d.Z;
                            float nx = by * az - bz * ay, ny = bz * ax - bx * az, nz = bx * ay - by * ax, l = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz); if (l < 1e-9f) { l = 1; ny = 1; }
                            var tl = (float)Math.Sqrt(ax * ax + ay * ay + az * az); if (tl < 1e-9f) { tl = 1; ax = 1; }
                            V(cut, p.X, p.Y, p.Z, side * nx / l, side * ny / l, side * nz / l, ax / tl, ay / tl, az / tl, u0 + u * w / m, v0 + v * h / m, skin, tint(u, v), 1, life?.Invoke(u, v) ?? 0);
                        }
                    for (var j = 0; j < nv; j++)
                        for (var i = 0; i < nu; i++) { var a = first + j * (nu + 1) + i; if (side > 0) Quad(cut, a, a + nu + 1, a + nu + 2, a + 1); else Quad(cut, a, a + 1, a + nu + 2, a + nu + 1); }
                }
            }

            /// <summary>A flat piece lying at a height, turned, one edge a little up; its part of the surface when given.</summary>
            private void Flat(float x, float y, float z, float sx, float sz, float yaw, float lift, Skin skin, Rgb tint, float u0 = -1, float v0 = -1, float us = -1, float vs = -1)
            {
                Push(x, y, z, Turn.Yaw(yaw) * Turn.Pitch(-lift));
                float m = Skins[(int)skin].Metres, hx = sx / 2, hz = sz / 2; var cut = CutOut(skin);
                if (u0 < 0) { u0 = R(0, 1); v0 = R(0, 1); us = sx / m; vs = sz / m; }
                Quad(cut, V(cut, -hx, 0, -hz, 0, 1, 0, 1, 0, 0, u0, v0, skin, tint), V(cut, -hx, 0, hz, 0, 1, 0, 1, 0, 0, u0, v0 + vs, skin, tint),
                    V(cut, hx, 0, hz, 0, 1, 0, 1, 0, 0, u0 + us, v0 + vs, skin, tint), V(cut, hx, 0, -hz, 0, 1, 0, 1, 0, 0, u0 + us, v0, skin, tint));
                Pop();
            }

            /// <summary>An upright printed face, its front to −z: dark on light, or, lit, light on dark (the sheet's right half).</summary>
            private void Printed(float x, float y, float z, float w, float h, Rgb tint, float glow = 0)
            {
                float u0 = glow > 0 ? 0.5f : 0, v0 = _r.Int(0, 1) * 0.5f;
                int At(float a, float b) => V(false, x + a * w / 2, y + b * h / 2, z, 0, 0, -1, 1, 0, 0, u0 + (a + 1) * 0.25f, v0 + (b + 1) * 0.25f, Skin.Print, tint, 1, glow);
                Quad(false, At(-1, -1), At(-1, 1), At(1, 1), At(1, -1));
            }

            /// <summary>A soft lump (a sack, a bag, a bundle): a squashed ball, flat underneath, twice <paramref name="ry"/> high.</summary>
            private void Lump(float x, float y, float z, float rx, float ry, float rz, float yaw, Skin skin, Rgb tint, int sides = 7, int rows = 3, float rough = 0.08f)
            {
                Push(x, y, z, Turn.Yaw(yaw));
                var m = Skins[(int)skin].Metres;
                var j = new float[sides]; for (var s = 0; s < sides; s++) j[s] = 1 + R(-rough, rough);
                var prev = -1;
                for (var k = 0; k <= rows; k++)
                {
                    // from the ground up to the crown
                    var lat = -0.35 + (Math.PI / 2 + 0.35) * k / rows;
                    float cr = (float)Math.Cos(lat), sr = (float)Math.Sin(lat);
                    var first = _m.V.Count;
                    for (var s = 0; s <= sides; s++)
                    {
                        var t = s * 2 * Math.PI / sides; float c = (float)Math.Cos(t), n = (float)Math.Sin(t), w = j[s % sides];
                        float nx = c * cr / rx, ny = sr / ry, nz = n * cr / rz, l = Math.Max(1e-6f, (float)Math.Sqrt(nx * nx + ny * ny + nz * nz));
                        V(false, c * cr * rx * w, (sr + 0.34f) * ry * 1.49f, n * cr * rz * w, nx / l, ny / l, nz / l, -n, 0, c, (float)(t * rx) / m, (float)(lat * ry * 2) / m, skin, tint);
                    }
                    if (prev >= 0) for (var s = 0; s < sides; s++) Quad(false, prev + s, first + s, first + s + 1, prev + s + 1);
                    prev = first;
                }
                Pop();
            }

            /// <summary>A broken chunk: a box with its corners knocked about, flat faces.</summary>
            private void Chunk(float x, float y, float z, float sx, float sy, float sz, Skin skin, Rgb tint, float rough = 0.28f)
            {
                Push(x, y, z, Turn.Yaw(R(0, 360)) * Turn.Pitch(R(-22, 22)) * Turn.Roll(R(-22, 22)));
                var q = new (float X, float Y, float Z)[8];
                for (var k = 0; k < 8; k++) q[k] = (((k & 1) * 2 - 1) * sx / 2 * (1 - R(0, rough)), ((k >> 1 & 1) * 2 - 1) * sy / 2 * (1 - R(0, rough)), ((k >> 2) * 2 - 1) * sz / 2 * (1 - R(0, rough)));
                float m = Skins[(int)skin].Metres, u0 = R(0, 1);
                void F(int a, int b, int c, int d)
                {
                    float ax = q[b].X - q[a].X, ay = q[b].Y - q[a].Y, az = q[b].Z - q[a].Z, bx = q[d].X - q[a].X, by = q[d].Y - q[a].Y, bz = q[d].Z - q[a].Z;
                    float nx = ay * bz - az * by, ny = az * bx - ax * bz, nz = ax * by - ay * bx, l = Math.Max(1e-6f, (float)Math.Sqrt(nx * nx + ny * ny + nz * nz));
                    float bl = Math.Max(1e-5f, (float)Math.Sqrt(bx * bx + by * by + bz * bz)), al = (float)Math.Sqrt(ax * ax + ay * ay + az * az);
                    int At(int k, float u, float v) => V(false, q[k].X, q[k].Y, q[k].Z, nx / l, ny / l, nz / l, bx / bl, by / bl, bz / bl, u0 + u / m, u0 + v / m, skin, tint);
                    Quad(false, At(a, 0, 0), At(b, 0, al), At(c, bl, al), At(d, bl, 0));
                }
                F(2, 6, 7, 3); F(0, 2, 3, 1); F(5, 7, 6, 4); F(1, 3, 7, 5); F(4, 6, 2, 0);
                Pop();
            }

            /// <summary>A low heap with a ragged skirt.</summary>
            private void Mound(float x, float z, float rx, float rz, float h, Skin skin, Rgb tint, int sides = 9)
            {
                var j = new float[sides]; for (var s = 0; s < sides; s++) j[s] = R(0.75f, 1.12f);
                var m = Skins[(int)skin].Metres;
                var top = V(false, x, h, z, 0, 1, 0, 1, 0, 0, x / m, z / m, skin, tint); var prev = -1;
                foreach (var (r, y) in new[] { (0.45f, 0.72f), (0.8f, 0.26f), (1.05f, -0.03f) })
                {
                    var first = _m.V.Count;
                    for (var s = 0; s <= sides; s++)
                    {
                        var t = s * 2 * Math.PI / sides; float c = (float)Math.Cos(t), n = (float)Math.Sin(t), w = j[s % sides] * r;
                        float nx = c * h / rx, nz = n * h / rz, l = (float)Math.Sqrt(nx * nx + 1 + nz * nz);
                        V(false, x + c * rx * w, y * h * j[(s * 5 + 2) % sides], z + n * rz * w, nx / l, 1 / l, nz / l, 1, 0, 0, (x + c * rx * w) / m, (z + n * rz * w) / m, skin, tint);
                    }
                    for (var s = 0; s < sides; s++) if (prev < 0) Tri(top, first + s + 1, first + s); else Quad(false, prev + s, prev + s + 1, first + s + 1, first + s);
                    prev = first;
                }
            }

            /// <summary>An upright card of grass or leaves, its foot on the ground, one of the sheet's four plants.</summary>
            private void Card(float x, float y, float z, float w, float h, float yaw, Skin skin, Rgb tint, int plant, float lean = 0)
            {
                Push(x, y, z, Turn.Yaw(yaw) * Turn.Pitch(lean));
                float u = plant % 2 * 0.5f + 0.01f, b = plant % 4 / 2 * 0.5f + 0.005f, sway = -0.05f * h;
                // (lit from above whichever way it faces: grass is a field, not a wall)
                Quad(true, V(true, -w / 2, 0, 0, 0, 0.9f, 0.43f, 1, 0, 0, u, b, skin, tint, 0.75f), V(true, -w / 2, h, 0, 0, 0.9f, 0.43f, 1, 0, 0, u, b + 0.49f, skin, tint, 1, sway),
                    V(true, w / 2, h, 0, 0, 0.9f, 0.43f, 1, 0, 0, u + 0.48f, b + 0.49f, skin, tint, 1, sway), V(true, w / 2, 0, 0, 0, 0.9f, 0.43f, 1, 0, 0, u + 0.48f, b, skin, tint, 0.75f));
                Pop();
            }

            private float Heading => (float)(Math.Atan2(_t.Zx, _t.Zz) * 180 / Math.PI);

            /// <summary>A part that casts a shadow and is walked round: always from the knee up (<see cref="Knee"/>), and lower where
            /// <paramref name="walk"/> says so (left out: from the shin).</summary>
            private void Solid(float x, float y, float z, float sx, float sy, float sz, float yaw = 0, bool? walk = null, bool soft = false)
            {
                var p = _t.Go(x * _scale, y * _scale, z * _scale); float top = p.Y + sy * _scale / 2, foot = p.Y - sy * _scale / 2;
                _m.Solids.Add(new Solid { X = _x + p.X, Y = _y + p.Y, Z = _z + p.Z, Sx = sx * _scale, Sy = sy * _scale, Sz = sz * _scale, Yaw = Heading + yaw, Soft = soft,
                    Walk = (top >= Knee && foot < Chest) || (walk ?? (top > 0.3f && foot < 0.5f)) });
            }

            private void Blot(Mark mark, float x, float z, float sx, float sz, Rgb tint, float a, float yaw = float.NaN)
            {
                var p = _t.Go(x * _scale, 0, z * _scale);
                _m.Blots.Add(new Blot { Mark = mark, X = _x + p.X, Y = _ground, Z = _z + p.Z, Sx = sx * _scale, Sz = sz * _scale, Yaw = float.IsNaN(yaw) ? R(0, 360) : Heading + yaw, Tint = tint, A = a });
            }

            /// <summary>The dark under a thing that stands on the ground.</summary>
            private void Under(float x, float z, float sx, float sz, float a = 0.55f, float yaw = 0) => Blot(Mark.Contact, x, z, sx * 1.35f, sz * 1.35f, new Rgb(0.05f, 0.045f, 0.04f), a, yaw);

            private void Lamp(float x, float z, float r, Rgb tint, float a = 1, float h = 1.6f)
            {
                var p = _t.Go(x * _scale, 0, z * _scale);
                _m.Pools.Add(new Pool { X = _x + p.X, Y = _ground + h, Z = _z + p.Z, R = r, Tint = PlaceDress.Thrown(tint), A = a });
            }
            private void Glow(float x, float y, float z, float s, Rgb tint, float glow = 1) { var was = _life; _life = glow; Box(x, y, z, s, s, s, Skin.Plain, tint); _life = was; }
        }
    }
}
