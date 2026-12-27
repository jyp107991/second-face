using System;
using System.Collections.Generic;

namespace SecondFace.Core.World
{
    public static partial class DressKit
    {
        // --- the story's own things ----------------------------------------------------------------------------------------
        //
        // A map's props, fences and porches are the kits' models. Drawn as they come each is two to four draws, and as many
        // again in every cascade of the shadow. Here they are painted from the place's own cloths and paints and put into the
        // cells with everything else that lies about; their objects stay for the walk, the shots and the taps.

        /// <summary>A kit's model: its corners (the slice of each is which of <see cref="Slots"/> it is of) and triangles.</summary>
        public sealed class Model { public string Name; public string[] Slots; public Vert[] V; public int[] I; }

        /// <summary>The kits' surfaces (the library's keys) as skins here.</summary>
        private static readonly Dictionary<string, Skin> Slots = new()
        {
            ["planks"] = Skin.Planks, ["wood_floor"] = Skin.Timber, ["bark_brown"] = Skin.Bark, ["bark_pine"] = Skin.Bark, ["rust"] = Skin.Steel, ["tin"] = Skin.Tin, ["scrap"] = Skin.Scrap,
            ["steel"] = Skin.Steel, ["metal_plate"] = Skin.Steel, ["steel_painted"] = Skin.Paint, ["painted"] = Skin.Paint, ["concrete"] = Skin.Concrete, ["concrete_wall"] = Skin.Concrete, ["rock"] = Skin.Concrete,
            ["brick"] = Skin.Brick, ["canvas"] = Skin.Canvas, ["burlap"] = Skin.Burlap, ["tiles"] = Skin.Tile, ["scrub_soil"] = Skin.Earth, ["grass_dry"] = Skin.Earth, ["moss"] = Skin.Earth, ["rubble"] = Skin.Rubble,
            ["adobe"] = Skin.Plaster, ["burned"] = Skin.Plain,
        };

        /// <summary>Whether a kit's model can be put in with the rest: all its surfaces are known, and it is no landmark (one that is
        /// seen from further off than the cells are kept stays as it is).</summary>
        public static bool Takes(IEnumerable<string> slots, float width, float height)
        {
            foreach (var s in slots) if (!Slots.ContainsKey(s)) return false;
            return width <= 5f && height <= 3.4f;
        }

        /// <summary>Those made here instead of from the kit's model, in its place and its size.</summary>
        private static readonly HashSet<string> Remade = new() { "tent", "cot", "blanket", "porch_door", "porch_bench", "porch_store", "door_awning", "car_wreck", "recliner" };
        /// <summary>Those a place has all of one paint.</summary>
        private static readonly HashSet<string> Alike = new() { "lamp_post", "fence_post", "fence_wire", "locker", "pipe_straight", "railing" };

        /// <summary>Puts a kit's model into a cell: where it stands, its turn, its size along its own axes, and whose colours are here.</summary>
        public static void Stand(Model m, float x, float y, float z, float yaw, float sx, float sy, float sz, int colours, Made into)
        {
            var seed = Alike.Contains(m.Name) ? m.Name.Length * 31 + colours : (int)Math.Round(x * 7f) * 73 + (int)Math.Round(z * 7f) * 179 + m.Name.Length;
            var t = new Thing { Kind = m.Name, X = x, Y = y, Z = z, Yaw = yaw, Scale = sx, Colours = colours, Seed = seed & 0x7fff };
            if (Remade.Contains(m.Name)) Make(t, into); else new Maker(into, t).Stand(m, sx, sy, sz);
        }

        private sealed partial class Maker
        {
            /// <summary>The paint of a kit's surface: one roll for each of a thing's surfaces.</summary>
            private Rgb Of(string slot, string name) => slot switch
            {
                "planks" or "wood_floor" => Wood(),
                "canvas" => Shade(Cloth(), 0.9f),
                "tin" => Shade(Pick(Pale, C(0xb0aca0), C(0xa89c88)), R(0.8f, 1f)),
                // (the rust sheet is an old white paint half gone: loud on a small thing)
                "rust" => name.StartsWith("barrel") && Half(0.55) ? Shade(Pick(Drums), R(0.75f, 0.95f)) : Shade(Pick(C(0x8a5a3e), C(0x7a5644), C(0x96684a), C(0x6e5a4e)), R(0.85f, 1.1f)),
                "steel" or "metal_plate" => Shade(Iron, R(0.85f, 1.25f)),
                "steel_painted" or "painted" => name is "lamp_post" or "railing" ? Pick(C(0x4a5a50), C(0x5a5852), C(0x3f5260)) : Shade(Pick(Drums), R(0.8f, 1f)),
                "concrete" or "concrete_wall" => Shade(C(0xaaa598), R(0.88f, 1.05f)), "rock" => C(0x8a7f70),
                "adobe" => C(0xb89a72), "scrub_soil" => C(0x6a5238), "grass_dry" => C(0x8a8a4a), "moss" => C(0x5f7a3a),
                "burned" => C(0x34302c),
                _ => Own,
            };

            public void Stand(Model m, float sx, float sy, float sz)
            {
                var paint = new Rgb[m.Slots.Length]; for (var k = 0; k < paint.Length; k++) paint[k] = Of(m.Slots[k], m.Name);
                var skin = new Skin[m.Slots.Length]; for (var k = 0; k < skin.Length; k++) skin[k] = Slots[m.Slots[k]];
                var kx = sx / _scale; var ky = sy / _scale; var kz = sz / _scale; var first = _m.V.Count;
                float x0 = 9, z0 = 9, x1 = -9, z1 = -9, u = R(0, 1), v = R(0, 1);
                foreach (var c in m.V)
                {
                    var s = (int)c.Slice; var metres = Skins[(int)skin[s]].Metres;
                    float nx = c.Nx / kx, ny = c.Ny / ky, nz = c.Nz / kz, l = Math.Max(1e-6f, (float)Math.Sqrt(nx * nx + ny * ny + nz * nz));
                    // (dust on what is flat to the sky, and nothing quite one tone from end to end)
                    var tone = 0.97f + 0.05f * (float)Math.Sin(c.X * 3.1f + c.Z * 2.3f + u * 6f);
                    V(false, c.X * kx, c.Y * ky, c.Z * kz, nx / l, ny / l, nz / l, 1, 0, 0, u + c.U / metres, v + c.V / metres, skin[s], Shade(paint[s], tone));
                    if (c.Y < 0.3f) { x0 = Math.Min(x0, c.X * kx); x1 = Math.Max(x1, c.X * kx); z0 = Math.Min(z0, c.Z * kz); z1 = Math.Max(z1, c.Z * kz); }
                }
                foreach (var i in m.I) _m.I.Add(first + i);
                if (x1 > x0 && z1 > z0 && x1 - x0 < 4f) Under((x0 + x1) / 2, (z0 + z1) / 2, x1 - x0, z1 - z0, 0.5f);
            }

            /// <summary>A ridge tent along x, open to −x: canvas that sags between its poles, a patch or two in other cloth, the seams
            /// and the hem darker, one flap tied back, a bed in it.</summary>
            private void Tent()
            {
                const float L = 2.4f, W = 1.9f, H = 1.35f; var a = Shade(Cloth(), 0.92f); var b = Shade(Cloth(), 0.85f); var hem = Shade(a, 0.7f); float p = R(0, 9);
                int pu = _r.Int(1, 6), pv = _r.Int(2, 4), side = Half() ? -1 : 1;
                foreach (var s in new[] { -1, 1 })
                {
                    (float, float, float) At(float u, float v)
                    {
                        float sag = (float)(Math.Sin(u * Math.PI) * Math.Sin(Math.Min(1, v * 1.05f) * Math.PI)) * 0.1f, wave = 0.018f * (float)Math.Sin(u * 17 + p + v * 3) * v;
                        return ((u - 0.5f) * L * (1 + 0.05f * v), H * (1 - v) + 0.03f - sag * 0.7f - 0.05f * (float)Math.Sin(u * Math.PI) * (1 - v), s * (v * W / 2 * (1 + 0.04f * (float)Math.Sin(u * 5 + p)) - sag * 0.4f + wave));
                    }
                    Rgb Tint(float u, float v)
                    {
                        int i = (int)(u * 7.99f), j = (int)(v * 6.99f);
                        if (s == side && (i == pu || i == pu + 1) && j == pv) return b;
                        return v > 0.97f || v < 0.03f ? hem : Shade(a, (i % 4 == 3 ? 0.86f : 1f) * (0.9f + 0.14f * v) * (0.97f + 0.06f * (float)Math.Sin(u * 9 + v * 6 + p)));
                    }
                    // (its two sides both: one is seen into from the front)
                    if (s > 0) Sheet(8, 7, At, L, 1.65f, Skin.Canvas, Tint, (u, v) => v > 0.8f ? -0.008f : 0, true);
                    else Sheet(8, 7, (u, v) => At(1 - u, v), L, 1.65f, Skin.Canvas, (u, v) => Tint(1 - u, v), (u, v) => v > 0.8f ? -0.008f : 0, true);
                    // the flap: one tied back in a roll, the other hanging half to
                    if (s == side) Tube(new[] { (-L / 2 - 0.02f, H - 0.12f, s * 0.08f), (-L / 2 - 0.05f, H * 0.5f, s * W * 0.27f), (-L / 2 - 0.03f, 0.1f, s * W * 0.46f) }, 0.05f, 6, Skin.Canvas, Shade(a, 0.8f));
                    else Sheet(2, 4, (u, v) => (-L / 2 - 0.03f - 0.06f * u * v, H * (1 - v) + 0.03f, s * (v * W / 2 * (1 - 0.6f * u))), 0.5f, 1.4f, Skin.Canvas, (u, v) => Shade(a, 0.86f), (u, v) => -0.02f * v * u);
                }
                Sheet(4, 4, (u, v) => (L / 2 + 0.02f, H * (1 - v) * 0.98f + 0.02f, (u - 0.5f) * W * v), W, H, Skin.Canvas, (u, v) => Shade(a, 0.8f));
                foreach (var x in new[] { -L / 2 - 0.05f, L / 2 + 0.05f })
                {
                    Pole(x, 0, 0, x, H + 0.14f, 0, 0.024f, Skin.Planks, Wood());
                    var o = x < 0 ? -1 : 1;
                    Tube(new[] { (x, H + 0.05f, 0f), (x + o * 0.75f, 0.02f, R(-0.2f, 0.2f)) }, 0.008f, 3, Skin.Burlap, Pale);
                    Box(x + o * 0.75f, 0.05f, 0, 0.035f, 0.14f, 0.035f, Skin.Planks, Wood());
                }
                Push(-0.1f, 0.01f, 0); Bedroll(); Pop();
                Under(0, 0, L, W, 0.6f); Solid(0, H * 0.4f, 0, L * 0.98f, H * 0.8f, W * 0.62f);
            }

            /// <summary>A camp cot along x: a tube frame on crossed legs, its canvas sagging, a blanket thrown back, a roll for the head.</summary>
            private void Cot()
            {
                const float L = 1.9f, W = 0.68f, H = 0.4f; var a = Pick(C(0x6f6a4c), C(0x7a705a), C(0x59604a), C(0x8a7a5c)); var b = Cloth(); var c = Shade(Cloth(), 0.9f); var p = R(0, 6);
                foreach (var z in new[] { -W / 2, W / 2 }) Pole(-L / 2, H, z, L / 2, H, z, 0.018f, Skin.Steel, Iron, 6);
                foreach (var x in new[] { -0.72f, 0f, 0.72f }) foreach (var s in new[] { -1, 1 }) Pole(x, 0, s * W * 0.44f, x + 0.02f * s, H, -s * W * 0.48f, 0.013f, Skin.Steel, Shade(Iron, 0.9f), 4);
                Sheet(8, 4, (u, v) => ((u - 0.5f) * L * 0.97f, H + 0.012f - 0.05f * (float)(Math.Sin(u * Math.PI) * Math.Sin(v * Math.PI)), (v - 0.5f) * W), L, W, Skin.Canvas, (u, v) => Shade(a, u < 0.05f || u > 0.95f ? 0.75f : 0.95f + 0.08f * (float)Math.Sin(u * 8 + v * 5 + p)));
                foreach (var s in new[] { -1, 1 }) Sheet(4, 1, (u, v) => ((u - 0.5f) * L * 0.95f, H + 0.01f - 0.07f * v, s * (W / 2 + 0.02f)), L, 0.07f, Skin.Canvas, (u, v) => Shade(a, 0.75f));
                Sheet(7, 6, (u, v) =>
                {
                    float x = -L / 2 + 0.06f + u * 1.05f + 0.1f * (float)Math.Sin(v * 4 + p) * u, z = (v - 0.45f) * W * 1.35f, over = Math.Max(0, Math.Abs(z) - W / 2);
                    return (x, H + 0.045f + 0.018f * (float)Math.Sin(u * 9 + v * 7 + p) + (u > 0.85f ? 0.035f : 0) - 0.05f * (float)Math.Sin((x / L + 0.5f) * Math.PI) - over * 1.6f, Math.Sign(z) * Math.Min(Math.Abs(z), W / 2 + 0.03f));
                }, 1.05f, W * 1.35f, Skin.Burlap, (u, v) => (int)(u * 6.99f) is 1 or 5 ? c : b);
                Lump(L / 2 - 0.24f, H + 0.05f, R(-0.04f, 0.04f), 0.14f, 0.07f, 0.24f, R(-8, 8), Skin.Canvas, C(0xc4b89c), 8, 3);
                Under(0, 0, L, W, 0.6f); Solid(0, H * 0.55f, 0, L * 0.96f, H * 1.05f, W * 0.94f);
            }

            /// <summary>A reclining chair of a clinic along x, the head at +x: a steel foot and column, a padded seat, back and leg rest
            /// in old vinyl, taped where it split, a head rest, arms, its cables off to one side.</summary>
            private void Recliner()
            {
                var vinyl = Pick(C(0x6f8a80), C(0x8a9a90), C(0x7f7464)); var pad = Shade(vinyl, 0.84f); var frame = Shade(Iron, R(1f, 1.2f)); var tape = Shade(Pale, 0.85f);
                Box(0.02f, 0.03f, 0, 1f, 0.06f, 0.56f, Skin.Steel, frame); Cyl(0.02f, 0.05f, 0, 0.13f, 0.32f, 10, Skin.Steel, Shade(Iron, 0.85f)); Box(0.04f, 0.385f, 0, 0.72f, 0.05f, 0.4f, Skin.Steel, frame);
                Box(0.03f, 0.47f, 0, 0.6f, 0.13f, 0.56f, Skin.Canvas, vinyl, 0.95f, bottom: true); Box(-0.08f, 0.537f, 0.02f, 0.05f, 0.008f, 0.5f, Skin.Plain, tape);
                Push(-0.6f, 0.37f, 0, Turn.Roll(17)); Box(0, 0, 0, 0.68f, 0.1f, 0.48f, Skin.Canvas, Shade(vinyl, 0.95f), 0.95f, bottom: true); Box(-0.36f, 0.05f, 0, 0.05f, 0.16f, 0.46f, Skin.Steel, frame); Pop();
                Push(0.59f, 0.76f, 0, Turn.Roll(46));
                Box(0, 0, 0, 0.78f, 0.11f, 0.54f, Skin.Canvas, vinyl, 0.95f); Box(-0.02f, -0.07f, 0, 0.7f, 0.03f, 0.42f, Skin.Steel, frame, 1, false, true); Box(0.14f, 0.057f, -0.06f, 0.05f, 0.008f, 0.4f, Skin.Plain, tape);
                Box(0.45f, 0.04f, 0, 0.2f, 0.12f, 0.28f, Skin.Canvas, pad, 0.9f, bottom: true); Pop();
                foreach (var s in new[] { -1, 1 }) { Box(0.14f, 0.52f, s * 0.32f, 0.05f, 0.26f, 0.035f, Skin.Steel, frame); Box(0.06f, 0.665f, s * 0.33f, 0.52f, 0.05f, 0.09f, Skin.Canvas, pad, 0.9f, bottom: true); }
                Tube(new[] { (0.3f, 0.34f, 0.18f), (0.36f, 0.12f, 0.34f), (0.42f, 0.02f, 0.46f), (0.56f, 0.02f, 0.49f) }, 0.014f, 5, Skin.Plain, Dark);
                Under(0, 0, 1.7f, 0.66f, 0.6f); Solid(0, 0.36f, 0, 1.86f, 0.7f, 0.76f); Solid(0.68f, 0.82f, 0, 0.68f, 0.7f, 0.6f);
            }

            /// <summary>Somebody's bed on the ground, or a pitch to sit at, along x: a woven mat, a blanket on it in its bands, one corner thrown
            /// back over itself, a roll for the head and what is kept beside it. (Low: it is ground to walk on.)</summary>
            private void Blanket()
            {
                var mat = Pick(C(0xb09a6c), C(0xa08858), C(0x9a8a6a), C(0x8a7450)); var a = Cloth(); var b = Cloth(); var c = Shade(Cloth(), 0.85f); var p = R(0, 6); var back = Half() ? 1 : -1; var set = _r.Int(0, 3);
                Push(0.03f, 0, 0, Turn.Yaw(R(-5, 5)));
                Sheet(9, 3, (u, v) => ((u - 0.5f) * 1.86f, 0.016f + 0.005f * (float)Math.Sin(u * 13 + p), (v - 0.5f) * 0.98f), 1.86f, 0.98f, Skin.Burlap, (u, v) => Shade(mat, (int)(u * 8.99f) % 2 == 0 ? 1f : 0.86f));
                // (bands as wide as the weave has corners: a border at each end and two bands, or a broad middle, or of one colour)
                Rgb Band(float u) { var k = (int)(u * 12.01f); return k is 0 or 12 ? c : set == 0 ? k is 2 or 3 or 9 or 10 ? b : a : set == 1 ? k is 5 or 6 or 7 ? b : a : a; }
                Sheet(12, 8, (u, v) =>
                {
                    float x = -0.86f + u * 1.42f + 0.05f * (float)Math.Sin(v * 5 + p), z = (v - 0.5f) * (1.02f + 0.05f * (float)Math.Sin(u * 7 + p));
                    // the corner thrown back
                    var over = Math.Max(0f, u - 0.62f + (back > 0 ? v : 1 - v) * 0.5f - 0.34f); var lift = 0f;
                    if (over > 0) { x -= over * 2f * 1.0f; z -= back * over * 0.9f; lift = 0.035f + 0.03f * (float)Math.Sin(Math.Min(1f, over * 4f) * Math.PI); }
                    return (x, 0.052f + 0.014f * (float)Math.Sin(u * 11 + v * 6 + p) + 0.012f * (float)Math.Sin(v * 9 - u * 4) + lift, z);
                }, 1.42f, 1.02f, Skin.Canvas, (u, v) => Shade(Band(u), 0.94f + 0.08f * (float)Math.Sin(u * 11 + v * 6 + p)), null, true);
                Lump(0.74f, 0.08f, R(-0.08f, 0.08f), 0.13f, 0.075f, 0.27f, R(-12, 12), Skin.Canvas, Shade(Cloth(), 1.05f), 8, 3);
                Pop();
                Under(0, 0, 1.9f, 1.05f, 0.45f);
            }

            /// <summary>Four metres of a hall's porch, its wall behind it (+z) and the street before (−z): a deck of boards level with the
            /// floor inside, on blocks; a post at each end under a beam; a roof of odd tin sheets. Before a door a step up to it and a
            /// lamp; along the rest a bench somebody sits on, or what is kept dry there.</summary>
            private void Porch(int what)
            {
                const float D = 1.7f, T = 0.3f, High = 2.42f; var wood = Shade(Wood(), 0.92f); var frame = Shade(Wood(), 0.78f);
                for (var k = 0; k < 8; k++)
                {
                    // (a board and what is left of the next, a joint somewhere on it)
                    float z = -(k + 0.5f) * D / 8, cut = R(-1.2f, 1.2f), y = T - 0.02f + R(-0.004f, 0.004f);
                    Box((cut - 2f) / 2, y, z, cut + 2f - 0.012f, 0.04f, D / 8 - 0.014f, Skin.Timber, Shade(wood, R(0.82f, 1.1f)), 1, false);
                    Box((cut + 2f) / 2, y, z, 2f - cut - 0.012f, 0.04f, D / 8 - 0.014f, Skin.Timber, Shade(wood, R(0.82f, 1.1f)), 1, false);
                }
                Box(0, T - 0.12f, -D + 0.04f, 4f, 0.15f, 0.05f, Skin.Planks, frame, 1, true);
                foreach (var x in new[] { -1.9f, 0f, 1.9f }) Box(x, (T - 0.19f) / 2, -D + 0.16f, 0.2f, T - 0.19f, 0.2f, Skin.Concrete, C(0x8f8a7e));
                foreach (var s in new[] { -1, 1 })
                {
                    Box(s * 1.93f, T + (High - T) / 2, -D + 0.14f, 0.12f, High - T, 0.12f, Skin.Planks, Shade(frame, R(0.92f, 1.08f)));
                    Pole(s * 1.9f, High - 0.45f, -D + 0.14f, s * 1.45f, High + 0.02f, -D + 0.14f, 0.032f, Skin.Planks, frame, 4);
                    Solid(s * 1.93f, High / 2, -D + 0.14f, 0.14f, High, 0.14f, 0, true);
                }
                Box(0, High + 0.06f, -D + 0.14f, 4.1f, 0.13f, 0.1f, Skin.Planks, frame, 1, true);
                for (var k = 0; k < 5; k++)
                {
                    float x = (k - 2) * 0.82f, off = R(-0.05f, 0.05f), up = 0.012f * (k % 2), tilt = R(-0.03f, 0.03f); var old = Half(0.4); var rusty = Pick(C(0x9a6a48), C(0x8a5c44), C(0xa87850));
                    Sheet(1, 2, (u, v) => (x + (u - 0.5f) * 0.88f + tilt * v, High + 0.14f + up + 0.36f * v + 0.015f * (float)Math.Sin(v * 3 + k), -D - 0.16f + off + (D + 0.18f - off) * v), 0.88f, 1.9f, Skin.Tin,
                        (u, v) => old ? Shade(rusty, 0.9f + 0.2f * (float)Math.Sin(v * 5 + k * 2)) : Shade(Pale, 0.7f + 0.06f * (k * 3 % 4)), null, true);
                }
                if (Half(0.25)) Flat(R(-1.2f, 1.2f), High + 0.4f, -D * 0.5f, 0.7f, 0.8f, R(-12, 12), -11f, Skin.Canvas, Shade(Cloth(), 0.7f));
                Solid(0, T / 2, -D / 2, 4f, T, D, 0, false); Solid(0, High + 0.32f, -D / 2 - 0.08f, 4.1f, 0.05f, D + 0.1f, 0, false);
                Under(0, -D / 2, 4f, D, 0.45f);
                if (what == 0)
                {
                    Box(0, 0.13f, -D - 0.16f, 1.5f, 0.04f, 0.3f, Skin.Timber, Shade(wood, 0.95f), 1, false, true);
                    foreach (var x in new[] { -0.6f, 0.6f }) Box(x, 0.055f, -D - 0.16f, 0.07f, 0.11f, 0.26f, Skin.Planks, frame);
                    Solid(0, 0.075f, -D - 0.16f, 1.5f, 0.15f, 0.3f, 0, false);
                    Lantern(1.2f, High - 0.36f, -D + 0.14f, false);
                    Flat(0.1f, T + 0.012f, -0.42f, 0.95f, 0.6f, R(-5, 5), 0, Skin.Burlap, Shade(Cloth(), 0.8f));
                    return;
                }
                Push(0, T, 0);
                if (what == 1)
                {
                    In(-0.3f, 0, -0.34f, 0, () => Bench(1.5f)); Jar(-1.45f, -0.35f, 0.9f); Bucket(1.05f, -0.4f);
                    Flat(-0.6f, 0.47f, -0.36f, 0.6f, 0.36f, R(-8, 8), 0, Skin.Canvas, Cloth());
                }
                else
                {
                    In(-0.9f, 0, -0.42f, R(-8, 8), () => Sacks(4)); Crate(0.45f, 0, -0.4f, 0.62f, 0.42f, 0.5f, 6); Crate(0.5f, 0.42f, -0.42f, 0.5f, 0.32f, 0.42f, -9); Drum(1.3f, -0.42f, false);
                }
                Pop();
                // (what is on it: one box a body goes round, deep enough for all of it)
                Solid(0, T + 0.45f, -0.4f, 3.2f, 0.9f, 0.76f, 0, true);
            }

            /// <summary>An awning over a street door: striped cloth from the wall out to two poles set in the ground, sagging between.</summary>
            private void DoorAwning()
            {
                const float W = 3f, D = 2f, Y0 = 2.72f, Y1 = 2.34f; const int N = 8; var a = Cloth(); var b = Half(0.65) ? C(0xe0d4b8) : Shade(a, 0.8f); var pole = Shade(Wood(), 0.85f);
                for (var k = 0; k < N; k++)
                {
                    float u0 = k / (float)N, u1 = (k + 1f) / N; var c = k % 2 == 0 ? a : b;
                    Sheet(1, 4, (u, v) => { var x = u0 + (u1 - u0) * u; return ((x - 0.5f) * W, Y1 + (Y0 - Y1) * v - 0.12f * (float)(Math.Sin(x * Math.PI) * Math.Sin(v * Math.PI)), -(1 - v) * D); }, W / N, D, Skin.Canvas, (u, v) => Shade(c, 0.94f + 0.06f * v), null, true);
                    Sheet(1, 1, (u, v) => ((u0 + (u1 - u0) * u - 0.5f) * W, Y1 - v * 0.17f, -D - 0.01f), W / N, 0.17f, Skin.Canvas, (u, v) => Shade(c, 0.92f), (u, v) => -0.03f * v);
                }
                foreach (var s in new[] { -1, 1 })
                {
                    Pole(s * (W / 2 - 0.06f), 0, -D + 0.03f, s * (W / 2 - 0.05f), Y1 + 0.03f, -D, 0.035f, Skin.Planks, pole);
                    Tube(new[] { (s * (W / 2 - 0.05f), Y1, -D), (s * (W / 2 + 0.25f), 0.02f, -D - 0.45f) }, 0.007f, 3, Skin.Burlap, Pale);
                    Solid(s * (W / 2 - 0.06f), Y1 / 2, -D + 0.02f, 0.1f, Y1, 0.1f, 0, true);
                }
                Pole(-W / 2, Y1 + 0.01f, -D, W / 2, Y1 + 0.01f, -D, 0.028f, Skin.Planks, pole);
                Solid(0, (Y0 + Y1) / 2 - 0.04f, -D / 2, W, 0.04f, D, 0, false);
            }
        }
    }
}
