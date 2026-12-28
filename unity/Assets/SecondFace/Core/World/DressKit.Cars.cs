using System;
using System.Collections.Generic;

namespace SecondFace.Core.World
{
    public static partial class DressKit
    {
        /// <summary>The cars left where they stopped: a saloon, an estate, a van, a pickup, each a body of pressed sheet over its wheels, not boxes.</summary>
        private sealed partial class Maker
        {
            private static Rgb Mix(Rgb a, Rgb b, float k) => new(a.R + (b.R - a.R) * k, a.G + (b.G - a.G) * k, a.B + (b.B - a.B) * k);
            private static float Clamp01(float x) => Math.Min(1f, Math.Max(0f, x));
            private static float Ease(float t) { t = Clamp01(t); return t * t * (3 - 2 * t); }
            private static float Sin(float x) => (float)Math.Sin(x);
            private static float Cos(float x) => (float)Math.Cos(x);
            private static float Root(float x) => (float)Math.Sqrt(Math.Max(0f, x));

            /// <summary>One kind of car: where the cabin ends at the belt (rear, front) and at the roof, how high the roof is, how far the nose and
            /// the tail fall.</summary>
            private readonly struct Car
            {
                public readonly float C0, C1, R0, R1, Top, Nose, Tail;
                public Car(float c0, float c1, float r0, float r1, float top, float nose, float tail) { C0 = c0; C1 = c1; R0 = r0; R1 = r1; Top = top; Nose = nose; Tail = tail; }
            }

            private static readonly Car[] Cars =
            {
                new(-1.32f, 0.74f, -0.80f, 0.12f, 1.36f, 0.12f, 0.05f), new(-1.92f, 0.74f, -1.72f, 0.14f, 1.39f, 0.12f, 0.02f),
                new(-1.96f, 1.24f, -1.90f, 0.74f, 1.86f, 0.16f, 0f), new(-0.62f, 0.80f, -0.46f, 0.22f, 1.45f, 0.10f, 0f),
            };

            private const float CarLong = 4.1f, CarHalf = 0.81f, WheelRear = -CarLong / 2 + 0.8f, WheelFront = CarLong / 2 - 0.82f, Arch = 0.355f, WheelHigh = 0.29f, Belt = 0.895f;

            /// <summary>The shoulder's height along the car, falling to the nose and the tail and rounded over at both.</summary>
            private static float BeltAt(in Car car, float x)
            {
                var y = 0.90f; const float E = CarLong / 2;
                if (x > car.C1) y -= car.Nose * (float)Math.Pow((x - car.C1) / (E - car.C1), 1.6);
                if (x < car.C0) y -= car.Tail * (float)Math.Pow(Math.Max(0f, car.C0 - x) / (E + car.C0 + 0.01f), 1.5);
                var e = Clamp01((Math.Abs(x) - (E - 0.16f)) / 0.16f);
                return y - (x > 0 ? 0.13f : 0.07f) * (1 - Root(1 - e * e));
            }

            /// <summary>Half its width along the car: the corners are rounded in plan.</summary>
            private static float HalfAt(float x) { var e = Clamp01((Math.Abs(x) - (CarLong / 2 - 0.42f)) / 0.42f); return CarHalf * (1 - 0.02f * Ease(Math.Abs(x) / 1.6f) - 0.13f * (1 - Root(1 - e * e * 0.96f))); }

            /// <summary>The lower edge of the side: the sill, and up and round over each wheel.</summary>
            private static float SillAt(float x)
            {
                var y = 0.2f + 0.07f * Ease((Math.Abs(x) - 1.55f) / 0.4f);
                foreach (var w in new[] { WheelRear, WheelFront }) { var d = Math.Abs(x - w); if (d < Arch) y = Math.Max(y, WheelHigh + Root(Arch * Arch - d * d)); }
                return y;
            }

            /// <summary>How far the side stands out at a height: fullest at the middle, in at the sill and under the glass.</summary>
            private static float Bulge(float y) => y < 0.42f ? 0.93f + 0.07f * Ease((y - 0.16f) / 0.26f) : 1 - 0.05f * Ease((y - 0.55f) / 0.33f);

            /// <summary>A flat piece from four corners, bottom left, top left, top right, bottom right as it is looked at.</summary>
            private void Pane((float X, float Y, float Z) a, (float X, float Y, float Z) b, (float X, float Y, float Z) c, (float X, float Y, float Z) d, Skin skin, Rgb low, Rgb high, float ao = 1)
            {
                float ux = d.X - a.X, uy = d.Y - a.Y, uz = d.Z - a.Z, vx = b.X - a.X, vy = b.Y - a.Y, vz = b.Z - a.Z;
                float nx = vy * uz - vz * uy, ny = vz * ux - vx * uz, nz = vx * uy - vy * ux, l = Math.Max(1e-9f, Root(nx * nx + ny * ny + nz * nz)), w = Math.Max(1e-6f, Root(ux * ux + uy * uy + uz * uz)), h = Root(vx * vx + vy * vy + vz * vz), m = Skins[(int)skin].Metres, u0 = a.X / m;
                int At((float X, float Y, float Z) p, float u, float v, Rgb tint, float dark) => V(false, p.X, p.Y, p.Z, nx / l, ny / l, nz / l, ux / w, uy / w, uz / w, u0 + u / m, v / m, skin, tint, dark);
                Quad(false, At(a, 0, 0, low, ao), At(b, 0, h, high, 1), At(c, w, h, high, 1), At(d, w, 0, low, ao));
            }

            /// <summary>An upright wall along the car, seen from its middle.</summary>
            private void Lining(float x0, float x1, float z, float y0, float y1, Skin skin, Rgb tint)
            {
                if (z > 0) Pane((x0, y0, z), (x0, y1, z), (x1, y1, z), (x1, y0, z), skin, tint, tint, 0.6f); else Pane((x1, y0, z), (x1, y1, z), (x0, y1, z), (x0, y0, z), skin, tint, tint, 0.6f);
            }

            /// <summary>A car where it stopped: stripped, sunk on its rims, weeds up through it.</summary>
            private void CarWreck()
            {
                const float L = CarLong, W = 2 * CarHalf; var kind = _covered ? 0 : Pick(0, 0, 0, 1, 1, 2, 3, 3); var car = Cars[kind]; bool van = kind == 2, bed = kind == 3, burnt = !_covered && Half(0.25);
                float c0 = car.C0, c1 = car.C1, r0 = car.R0, r1 = car.R1, top = car.Top, ph = R(0, 9);
                // (what has burnt is the rust sheet's own colours; the rest its paint, rusted from the sills up)
                var skin = burnt ? Skin.Rust : Skin.Paint; var paint = burnt ? Shade(Pick(C(0xb4a8a0), C(0x9c8e86)), R(0.85f, 1.05f)) : Shade(Pick(Drums), R(0.72f, 1f)); var rust = Shade(C(0x86583f), R(0.85f, 1.1f));
                var black = Shade(Dark, 0.7f); var trim = burnt ? C(0x4a3a30) : C(0x3a3632); var seat = burnt ? C(0x4a4038) : Pick(C(0x5a4a3c), C(0x4a4c4e), C(0x6a5a48));
                float Dirt(float x, float y, float z) => burnt ? 0 : Clamp01((0.46f - y) * 3 + 0.7f * (0.5f + 0.5f * Sin(x * 5.1f + ph) * Cos(y * 7.3f + z * 2.1f + ph * 2) + 0.35f * Sin(x * 13 + ph * 3 + y * 9)) - 0.35f) * 0.9f;
                bool bonnet = !_covered && !van && Half(0.4), lid = kind == 0 && Half(0.15);
                Push(0, R(-0.09f, -0.04f), 0, Turn.Roll(R(-2, 2)) * Turn.Pitch(R(-1.5f, 1.5f)));

                if (_covered) BonnetCloth(car);
                // --- the body: cross-sections along it, each from the sill up over the shoulder to the middle ---
                var at = new SortedSet<float> { -L / 2, -L / 2 + 0.03f, -L / 2 + 0.09f, -L / 2 + 0.18f, c0, c1, -0.62f, -0.05f, 0.36f, L / 2 - 0.18f, L / 2 - 0.09f, L / 2 - 0.03f, L / 2 };
                foreach (var w in new[] { WheelRear, WheelFront }) foreach (var d in new[] { -Arch - 0.001f, -Arch + 0.004f, -0.28f, -0.15f, 0, 0.15f, 0.28f, Arch - 0.004f, Arch + 0.001f }) at.Add(w + d);
                var xs = new List<float>(); foreach (var x in at) if (Math.Abs(x) <= L / 2 + 1e-4f && (xs.Count == 0 || x - xs[xs.Count - 1] > 0.004f)) xs.Add(x);
                const int Up = 4, Rows = 7; var up = new[] { 0f, 0.4f, 0.86f, 1f }; var over = new[] { 0.97f, 0.8f, 0f };
                (float X, float Y, float Z) On(float x, int j, int s)
                {
                    float w = HalfAt(x), lo = SillAt(x), be = BeltAt(car, x);
                    if (j < Up) { var y = lo + (be - 0.035f - lo) * up[j]; return (x, y, s * w * Bulge(y) * (j == Up - 1 ? 0.985f : 1)); }
                    var t = over[j - Up]; return (x, be + (1 - t * t) * (x > c1 || x < c0 ? 0.035f : 0), s * w * Bulge(be) * 0.965f * t);
                }
                var n = xs.Count; var m = Skins[(int)skin].Metres;
                foreach (var s in new[] { -1, 1 })
                {
                    var id = new int[n, Rows];
                    for (var i = 0; i < n; i++)
                    {
                        var run = 0f;
                        for (var j = 0; j < Rows; j++)
                        {
                            var p = On(xs[i], j, s); if (j > 0) { var q = On(xs[i], j - 1, s); run += Root((p.Y - q.Y) * (p.Y - q.Y) + (p.Z - q.Z) * (p.Z - q.Z)); }
                            var a = On(xs[Math.Min(n - 1, i + 1)], j, s); var b = On(xs[Math.Max(0, i - 1)], j, s); var c = On(xs[i], Math.Min(Rows - 1, j + 1), s); var d = On(xs[i], Math.Max(0, j - 1), s);
                            // (the arch's lip steps along the car: the side's own slope is what lights it)
                            float ax = a.X - b.X, ay = j < 3 ? 0 : a.Y - b.Y, az = a.Z - b.Z, by = c.Y - d.Y, bz = c.Z - d.Z;
                            float nx = ay * bz - az * by, ny = -ax * bz, nz = ax * by, l = Math.Max(1e-9f, Root(nx * nx + ny * ny + nz * nz)) * s;
                            nx /= l; ny /= l; nz /= l; if (j == Rows - 1) nz = 0; if (i == 0) nx -= 0.8f; if (i == n - 1) nx += 0.8f; l = Math.Max(1e-9f, Root(nx * nx + ny * ny + nz * nz));
                            id[i, j] = V(false, p.X, p.Y, p.Z, nx / l, ny / l, nz / l, 1, 0, 0, xs[i] / m + s * 0.31f + ph, run / m, skin, Mix(paint, rust, Dirt(p.X, p.Y, p.Z)));
                        }
                    }
                    for (var i = 0; i + 1 < n; i++)
                        for (var j = 0; j + 1 < Rows; j++)
                        {
                            var x = (xs[i] + xs[i + 1]) / 2;
                            // (open: the cabin, and what lies under a lid that is up or gone, and the bed)
                            if (j >= Up && (x > c0 && x < c1 || bonnet && x > c1 + 0.05f && x < L / 2 - 0.17f || lid && x < c0 - 0.04f && x > -L / 2 + 0.17f || bed && x > -L / 2 + 0.1f && x < c0 - 0.06f)) continue;
                            if (s < 0) Quad(false, id[i, j], id[i, j + 1], id[i + 1, j + 1], id[i + 1, j]); else Quad(false, id[i + 1, j], id[i + 1, j + 1], id[i, j + 1], id[i, j]);
                        }
                }
                foreach (var s in new[] { -1, 1 })
                {
                    var x = s * L / 2; var mid = V(false, x + s * 0.012f, 0.56f, 0, s, 0, 0, 0, 0, s, 0.3f, 0.4f, skin, paint); var rim = _m.V.Count; var k = 0;
                    void Edge((float X, float Y, float Z) p) { V(false, p.X, p.Y, p.Z, s * 0.9f, p.Y > 0.7f ? 0.43f : 0, 0, 0, 0, s, p.Z / m, p.Y / m, skin, Mix(paint, rust, Dirt(p.X, p.Y, p.Z))); k++; }
                    for (var j = 0; j < Rows; j++) Edge(On(x, j, -1));
                    for (var j = Rows - 2; j >= 0; j--) Edge(On(x, j, 1));
                    for (var i = 0; i < k; i++) if (s < 0) Tri(mid, rim + (i + 1) % k, rim + i); else Tri(mid, rim + i, rim + (i + 1) % k);
                }

                // --- under the skin: the dark of the arches, the floor, the insides of the doors, what is left of the seats ---
                Box(0, 0.31f, 0, L - 0.3f, 0.2f, 1.1f, Skin.Plain, Dark);
                foreach (var w in new[] { WheelRear, WheelFront }) foreach (var s in new[] { -1, 1 }) Box(w, 0.46f, s * 0.5f, 0.8f, 0.5f, 0.06f, Skin.Plain, Shade(Dark, 0.8f));
                foreach (var s in new[] { -1, 1 }) Lining(c0, c1, s * CarHalf * 0.905f, 0.4f, 0.905f, Skin.Plain, trim);
                Box((c0 + c1) / 2, 0.41f, 0, c1 - c0, 0.02f, 1.46f, Skin.Plain, Shade(trim, 0.8f)); Box(c1 - 0.13f, 0.72f, 0, 0.3f, 0.34f, 1.44f, Skin.Plain, Shade(trim, 0.9f));
                foreach (var s in new[] { -1, 1 })
                {
                    if (Half(0.2)) continue;   // (somebody sits on it by a fire)
                    Push(c1 - (van ? 0.95f : 0.86f), 0.42f, s * 0.36f); Box(0, 0.08f, 0, 0.5f, 0.18f, 0.5f, Skin.Plain, seat, 0.92f); Push(-0.24f, 0.14f, 0, Turn.Roll(14)); Box(0, 0.28f, 0, 0.13f, 0.58f, 0.48f, Skin.Plain, Shade(seat, 1.08f), 0.88f); Pop(); Pop();
                }
                if (kind < 2) { Box(c0 + (kind == 1 ? 0.95f : 0.36f), 0.5f, 0, 0.5f, 0.2f, 1.3f, Skin.Plain, seat, 0.95f); Push(c0 + (kind == 1 ? 0.7f : 0.1f), 0.56f, 0, Turn.Roll(16)); Box(0, 0.22f, 0, 0.13f, 0.46f, 1.28f, Skin.Plain, Shade(seat, 1.05f), 0.95f); Pop(); }
                if (bed)
                {
                    float b0 = -L / 2 + 0.1f, b1 = c0 - 0.06f; Box((b0 + b1) / 2, 0.56f, 0, b1 - b0, 0.04f, 1.42f, Skin.Rust, Own); foreach (var s in new[] { -1, 1 }) Lining(b0, b1, s * CarHalf * 0.9f, 0.56f, 0.9f, skin, Shade(paint, 0.85f));
                    Pane((b0 + 0.02f, 0.56f, -0.72f), (b0 + 0.02f, 0.9f, -0.72f), (b0 + 0.02f, 0.9f, 0.72f), (b0 + 0.02f, 0.56f, 0.72f), skin, Shade(paint, 0.8f), Shade(paint, 0.8f), 0.6f); Box(c0 - 0.03f, 0.76f, 0, 0.04f, 0.4f, 1.44f, skin, Shade(paint, 0.9f));
                }
                if (lid) Box((c0 - L / 2) / 2, 0.5f, 0, L / 2 + c0 - 0.2f, 0.06f, 1.3f, Skin.Plain, Dark);

                // --- the cabin: the roof, rounded at its edges, on its posts, and what is left of the glass ---
                float zb = CarHalf * 0.9f, zr = CarHalf * (van ? 0.86f : 0.72f), yr = top - 0.045f;
                {
                    var us = new[] { 0f, 0.06f, 0.25f, 0.5f, 0.75f, 0.94f, 1f }; var vs = new[] { 0f, 0.05f, 0.22f, 0.5f, 0.78f, 0.95f, 1f }; var first = _m.V.Count;
                    foreach (var v in vs)
                        foreach (var u in us)
                        {
                            float a = v * 2 - 1, b = u * 2 - 1, x = r0 + (r1 - r0) * u, z = a * zr, dx = 0.05f * 5 * b * b * b * b * 2 / (r1 - r0), dz = 0.055f * 4 * a * a * a / zr, l = Root(1 + dx * dx + dz * dz);
                            V(false, x, top - 0.055f * a * a * a * a - 0.05f * Math.Abs(b * b * b * b * b) + 0.012f, z, dx / l, 1 / l, dz / l, 1, 0, 0, x / m + ph, z / m, skin, burnt ? paint : Mix(Shade(paint, 1.04f), rust, Clamp01(0.5f * Sin(x * 4 + ph) * Cos(z * 5 + ph) + 0.1f) * 0.8f));
                        }
                    for (var j = 0; j < 6; j++) for (var i = 0; i < 6; i++) { var a = first + j * 7 + i; Quad(false, a, a + 7, a + 8, a + 1); }
                }
                float ZAt(float y, float off) => zb + (zr - zb) * (y - Belt) / (yr - Belt) + off;
                // between two places at the belt and two at the roof, on one side: what is seen from outside, or from within
                void Side(float b0, float b1, float t0, float t1, int s, float off, Skin k, Rgb low, Rgb high, bool within = false)
                {
                    (float, float, float) a = (b0, Belt, s * ZAt(Belt, off)), b = (t0, yr, s * ZAt(yr, off)), c = (t1, yr, s * ZAt(yr, off)), d = (b1, Belt, s * ZAt(Belt, off));
                    if (s < 0 != within) Pane(a, b, c, d, k, low, high); else Pane(d, c, b, a, k, low, high);
                }
                (Rgb, Rgb) Glass() => (Shade(C(0x8f9088), R(0.85f, 1.05f)), Shade(C(0x4a5250), R(0.9f, 1.2f)));   // (years of dust, thickest at the foot)
                // (each post: where it stands at the belt and at the roof, how wide; which way it widens: the first back, the last on, one between both)
                var posts = van ? new[] { (c1 - 0.02f, r1 - 0.02f, 0.1f), (c1 - 0.98f, r1 - 0.62f, 0.09f) } : bed ? new[] { (c1 - 0.02f, r1 - 0.02f, 0.08f), (c0 + 0.03f, r0 + 0.03f, 0.13f) }
                    : kind == 1 ? new[] { (c1 - 0.02f, r1 - 0.02f, 0.08f), (c1 - 1f, -0.42f, 0.09f), (c0 + 0.62f, c0 + 0.66f, 0.08f), (c0 + 0.03f, r0 + 0.03f, 0.11f) } : new[] { (c1 - 0.02f, r1 - 0.02f, 0.08f), (c1 - 1f, -0.38f, 0.09f), (c0 + 0.03f, r0 + 0.03f, 0.15f) };
                foreach (var s in new[] { -1, 1 })
                {
                    for (var i = 0; i < posts.Length; i++)
                    {
                        var (b, t, w) = posts[i]; bool fore = i == 0, aft = i == posts.Length - 1 && !van;
                        float b0 = aft ? b : b - w * (fore ? 1.25f : 0.6f), b1 = aft ? b + w * 1.25f : fore ? b : b + w * 0.6f, t0 = aft ? t : t - w * (fore ? 1f : 0.5f), t1 = aft ? t + w : fore ? t : t + w * 0.5f;
                        Side(b0, b1, t0, t1, s, 0.012f, skin, Shade(paint, 0.97f), paint); Side(b0, b1, t0, t1, s, -0.03f, Skin.Plain, trim, trim, true);
                    }
                    if (van) { Side(c0, posts[1].Item1 - 0.03f, r0, posts[1].Item2 - 0.03f, s, 0.012f, skin, Shade(paint, 0.95f), paint); Lining(c0, posts[1].Item1, s * (zr - 0.01f), 0.9f, yr, Skin.Plain, Shade(trim, 1.3f)); }
                    for (var i = 0; i + 1 < posts.Length; i++) if (Half(0.42)) { var (low, high) = Glass(); Side(posts[i + 1].Item1, posts[i].Item1, posts[i + 1].Item2, posts[i].Item2, s, -0.006f, Skin.Plain, low, high); }
                }
                void Screen(float xb, float xt, int s, bool glass)
                {
                    void Part(float k0, float k1, float y0, float y1, Skin k, Rgb low, Rgb high, float off)
                    {
                        (float, float, float) P(float q, float y) => (xb + (xt - xb) * (y - Belt) / (yr - Belt) + s * off, y, q * ZAt(y, 0));
                        if (s > 0) Pane(P(k0, y0), P(k0, y1), P(k1, y1), P(k1, y0), k, low, high); else Pane(P(k1, y0), P(k1, y1), P(k0, y1), P(k0, y0), k, low, high);
                    }
                    Part(-1, -0.93f, Belt, yr, skin, paint, paint, 0.012f); Part(0.93f, 1, Belt, yr, skin, paint, paint, 0.012f); Part(-1, 1, yr - 0.05f, yr, skin, paint, paint, 0.014f); Part(-1, 1, Belt, Belt + 0.03f, skin, paint, paint, 0.014f);
                    if (glass) { var (low, high) = Glass(); Part(-0.95f, 0.95f, Belt, yr, Skin.Plain, low, high, -0.002f); }
                }
                Screen(c1, r1, 1, Half(0.6)); Screen(c0, r0, -1, !van && Half(0.55));

                // --- shut lines, handles, bumpers, lamps, the grille ---
                (float, float, float) Skinned(float x, float y, int s) => (x, y, s * (HalfAt(x) * Bulge(y) + 0.004f));
                var doors = van ? new[] { c1 - 0.02f, c1 - 0.98f } : bed ? new[] { c1 - 0.02f, c0 + 0.12f } : new[] { c1 - 0.02f, c1 - 1f, c1 - 1.86f };
                foreach (var s in new[] { -1, 1 })
                {
                    foreach (var x in doors)
                    {
                        float lo = SillAt(x) < 0.3f ? 0.24f : SillAt(x) + 0.02f, half = (lo + 0.86f) / 2;
                        foreach (var (y0, y1) in new[] { (lo, half), (half, 0.86f) }) { var (a, b, c, d) = (Skinned(x - 0.009f, y0, s), Skinned(x - 0.009f, y1, s), Skinned(x + 0.009f, y1, s), Skinned(x + 0.009f, y0, s)); if (s < 0) Pane(a, b, c, d, Skin.Plain, black, black); else Pane(d, c, b, a, Skin.Plain, black, black); }
                    }
                    for (var k = 0; k + 1 < doors.Length; k++) { var x = doors[k + 1] + 0.13f; Box(x, 0.74f, s * (HalfAt(x) * Bulge(0.74f) + 0.012f), 0.15f, 0.03f, 0.025f, Skin.Steel, Iron); }
                }
                void Seam(float x0, float x1)
                {
                    float Z(float x) => 0.8f * HalfAt(x) * Bulge(BeltAt(car, x)) * 0.965f; float Y(float x) => BeltAt(car, x) + 0.0166f; const float H = 0.007f;
                    foreach (var k in new[] { -1, 1 })
                        for (var i = 0; i < 3; i++) { float a = Math.Min(x0, x1) + Math.Abs(x1 - x0) * i / 3, b = a + Math.Abs(x1 - x0) / 3; Pane((a, Y(a), k * Z(a) - H), (a, Y(a), k * Z(a) + H), (b, Y(b), k * Z(b) + H), (b, Y(b), k * Z(b) - H), Skin.Plain, black, black); }
                    var e = Math.Abs(x0) > Math.Abs(x1) ? x0 : x1; Pane((e - H, Y(e), -Z(e)), (e - H, Y(e) + 0.018f, 0), (e + H, Y(e) + 0.018f, 0), (e + H, Y(e), -Z(e)), Skin.Plain, black, black); Pane((e - H, Y(e) + 0.018f, 0), (e - H, Y(e), Z(e)), (e + H, Y(e), Z(e)), (e + H, Y(e) + 0.018f, 0), Skin.Plain, black, black);
                }
                if (!bonnet) Seam(c1 + 0.05f, L / 2 - 0.18f); if (kind == 0 && !lid) Seam(c0 - 0.04f, -L / 2 + 0.18f);
                foreach (var e in new[] { -1, 1 })
                {
                    var x = e * L / 2; float x1 = x - e * 0.42f, x2 = x - e * 0.12f, z1 = HalfAt(x1) + 0.01f, z2 = HalfAt(x2) + 0.03f;
                    if (Half(0.8)) Tube(new[] { (x1, 0.4f, -z1), (x2, 0.4f, -z2), (x + e * 0.03f, 0.4f, -0.6f), (x + e * 0.06f, 0.4f, 0f), (x + e * 0.03f, 0.4f, 0.6f), (x2, 0.4f, z2), (x1, 0.4f, z1) }, 0.068f, 6, burnt ? Skin.Rust : Skin.Steel, burnt ? paint : C(0x5c5a56));
                    foreach (var z in new[] { -1, 1 }) Box(x, 0.63f, z * 0.53f, 0.05f, e > 0 ? 0.13f : 0.15f, e > 0 ? 0.26f : 0.2f, Skin.Plain, Half(0.35) ? Shade(Dark, 0.8f) : e > 0 ? C(0x9a9c94) : C(0x7a3028), 0.9f);
                    if (e > 0) { Box(x + 0.004f, 0.63f, 0, 0.03f, 0.12f, 0.74f, Skin.Plain, black); for (var k = 0; k < 2; k++) Box(x + 0.02f, 0.605f + k * 0.05f, 0, 0.012f, 0.014f, 0.72f, Skin.Steel, Iron); }
                }
                // the bonnet up, with little under it
                if (bonnet)
                {
                    float w = CarHalf * 0.8f, xb = c1 + 0.06f, ln = L / 2 - 0.23f - c1; Box((c1 + L / 2) / 2 - 0.02f, 0.5f, 0, ln + 0.1f, 0.1f, 1.36f, Skin.Plain, Dark); foreach (var s in new[] { -1, 1 }) Lining(c1 + 0.02f, L / 2 - 0.12f, s * CarHalf * 0.84f, 0.5f, 0.88f, Skin.Plain, Shade(Dark, 1.2f));
                    if (Half(0.6)) { Box(xb + 0.48f, 0.66f, R(-0.1f, 0.1f), 0.42f, 0.26f, 0.4f, Skin.Steel, C(0x5a5048), 0.85f); Box(xb + 0.48f, 0.82f, 0, 0.34f, 0.07f, 0.16f, Skin.Rust, Own); }
                    Box(xb + 0.3f, 0.62f, 0.5f, 0.26f, 0.18f, 0.2f, Skin.Plain, C(0x35383a));
                    Push(xb - 0.03f, 0.92f, 0, Turn.Roll(57)); Sheet(2, 4, (u, v) => { var z = v * 2 - 1; return (u * ln, (1 - z * z) * 0.03f - (u > 0.99f ? 0.03f : 0), z * w * (1 - 0.06f * u)); }, ln, 2 * w, skin, (u, v) => Mix(paint, rust, burnt ? 0 : 0.35f + 0.3f * Sin(v * 8 + ph)), null, true); Pop();
                }

                // --- the wheels: a flat tyre on its rim, the bare rim, or the hub alone ---
                foreach (var w in new[] { WheelRear, WheelFront })
                    foreach (var s in new[] { -1, 1 })
                    {
                        var left = _covered ? 0f : R(0, 1); Push(w, left < 0.55f ? 0.29f : 0.27f, s * (CarHalf - 0.13f), Turn.Pitch(90 * s));   // (its outer side is up)
                        if (left < 0.55f) Tyre(0, 0, 0, Turn.None, true);
                        if (left < 0.85f) { Lathe(0, 0, 0, new[] { (0.2f, -0.07f), (0.205f, 0.07f) }, 10, Skin.Steel, C(0x7a5a48), false); Cyl(0, -0.02f, 0, 0.2f, 0.05f, 10, Skin.Steel, C(0x80604c)); Cyl(0, 0.03f, 0, 0.06f, 0.05f, 6, Skin.Steel, C(0x4a4440)); }
                        else Cyl(0, -0.04f, 0, 0.11f, 0.08f, 8, Skin.Rust, Own);
                        Pop();
                    }
                Pop();
                // what came off it, and what grew (nothing did where it is kept under a cloth)
                if (!_covered)
                {
                    Tyre(R(-1.2f, 1.2f), 0.11f, -W / 2 - 0.5f, Turn.None); if (Half(0.5)) { Push(R(-0.8f, 0.8f), 0.06f, W / 2 + 0.55f, Turn.Yaw(R(0, 360)) * Turn.Pitch(4)); Box(0, 0, 0, 0.95f, 0.05f, 0.6f, Skin.Paint, Shade(paint, 0.9f), 0.92f); Pop(); }
                    for (var k = 0; k < 9; k++) { var s = Half() ? 1 : -1; Weed(R(-L / 2 - 0.2f, L / 2 + 0.2f), s * (W / 2 + R(0.02f, 0.3f))); }
                    for (var k = 0; k < 6; k++) Chunk(R(-L / 2, L / 2), 0.02f, R(-1f, 1f) * (W / 2 + 0.4f), R(0.04f, 0.1f), 0.03f, R(0.04f, 0.1f), Skin.Plain, C(0x9ab0ac));
                }
                Blot(Mark.Drift, 0.3f, W / 2 + 0.2f, 3.2f, 1.6f, C(0xb8a07c), 0.7f); if (burnt) Blot(Mark.Soot, 0, 0, L + 0.8f, W + 1.2f, C(0x1a1614), 0.55f); Under(0, 0, L, W, 0.85f);
                Solid(0, 0.4f, 0, L, 0.78f, W, 0, true); Solid((c0 + c1 + r0 + r1) / 4, (0.76f + top - 0.04f) / 2, 0, (c1 - c0 + r1 - r0) / 2, top - 0.8f, W * (van ? 0.88f : 0.8f), 0, true);
            }
        }
    }
}
