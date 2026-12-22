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
            ["planks"] = Skin.Planks, ["wood_floor"] = Skin.Timber, ["bark_brown"] = Skin.Bark, ["bark_pine"] = Skin.Bark, ["rust"] = Skin.Rust, ["tin"] = Skin.Tin, ["scrap"] = Skin.Scrap,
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
        private static readonly HashSet<string> Remade = new() { "tent", "cot" };
        /// <summary>Those a place has all of one paint.</summary>
        private static readonly HashSet<string> Alike = new() { "lamp_post", "fence_post", "fence_wire", "porch", "locker", "pipe_straight", "railing" };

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
        }
    }
}
