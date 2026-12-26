using System;

namespace SecondFace.Core.World
{
    public static partial class DressKit
    {
        /// <summary>What hangs across a street or a hall, from wall to wall: how long it is goes with its colours.</summary>
        public static bool Spans(string kind) => kind.StartsWith("span_", StringComparison.Ordinal);

        /// <summary>Its colours and its length (m, in halves, 4 to 15) in one number, and back.</summary>
        public static int Long(int colours, float metres) => colours % Cloths.Length + Math.Clamp((int)Math.Round(metres * 2), 8, 31) * Cloths.Length;
        public static float LengthOf(int colours) => Math.Max(8, colours / Cloths.Length) / 2f;

        /// <summary>What makes a scene of loose things, a room of an empty floor and a street of a gap between houses: the edges of
        /// paving, a cook's fire, a bench to mend at, bunks, partitions and shelving, and what is strung overhead.</summary>
        private sealed partial class Maker
        {
            // --- the edges of paving -------------------------------------------------------------------------------------------

            /// <summary>Two metres of kerb along x, low enough to be stepped over: some of it sunk, some gone.</summary>
            private void Kerb(bool worn)
            {
                var tint = Shade(C(0xa39d90), R(0.86f, 1.06f)); var x = -1f;
                while (x < 0.98f)
                {
                    var l = Math.Min(R(0.42f, 0.7f), 1f - x);
                    if (l > 0.14f && Half(worn ? 0.35 : 0.84))
                    {
                        var top = worn ? R(0.005f, 0.03f) : Half(0.2) ? R(0.02f, 0.05f) : R(0.065f, 0.085f);
                        Push(x + l / 2, top - 0.06f, R(-0.025f, 0.025f), Turn.Yaw(R(-2.5f, 2.5f)) * Turn.Pitch(R(-3, 3)) * Turn.Roll(R(-1.5f, 1.5f)));
                        Box(0, 0, 0, l - 0.025f, 0.12f, 0.17f, Skin.Concrete, Shade(tint, R(0.88f, 1.08f)), 0.95f); Pop();
                    }
                    else if (Half(0.6)) for (var k = _r.Int(1, 3); k > 0; k--) Chunk(x + R(0, l), 0.025f, R(-0.25f, 0.3f), R(0.07f, 0.18f), R(0.05f, 0.09f), R(0.07f, 0.15f), Skin.Concrete, Shade(tint, R(0.75f, 1f)));
                    x += l;
                }
            }

            /// <summary>Where paving has given way: slabs of it lying askew over the joint, crumbs before them.</summary>
            private void BrokenEdge()
            {
                var tint = Shade(C(0x9d978b), R(0.85f, 1.08f));
                for (var k = _r.Int(4, 7); k > 0; k--)
                {
                    float w = R(0.3f, 0.75f), d = R(0.25f, 0.6f);
                    Push(R(-0.95f, 0.95f), 0.018f, R(-0.35f, 0.3f), Turn.Yaw(R(0, 360)) * Turn.Pitch(R(-4, 4)) * Turn.Roll(R(-4, 4)));
                    Box(0, 0, 0, w, 0.06f, d, Skin.Concrete, Shade(tint, R(0.82f, 1.08f)), R(0.8f, 0.98f)); Pop();
                }
                for (var k = _r.Int(4, 8); k > 0; k--) Chunk(R(-1.1f, 1.1f), 0.02f, R(-0.7f, 0.5f), R(0.05f, 0.14f), R(0.04f, 0.08f), R(0.05f, 0.12f), Skin.Concrete, Shade(tint, R(0.7f, 1f)));
            }

            // --- heroes ------------------------------------------------------------------------------------------------------

            /// <summary>A cook's place: a cut-down drum with a fire in it, its flue, a grid with pots.</summary>
            private void Cook()
            {
                var skin = Half(0.6) ? Skin.Rust : Skin.Paint; var tint = skin == Skin.Rust ? Own : Shade(Pick(Drums), 0.85f);
                Lathe(0, 0, 0, new[] { (0.3f, 0f), (0.31f, 0.3f), (0.3f, 0.62f) }, 10, skin, tint, true, 0.03f, Dark);
                Box(0, 0.24f, -0.295f, 0.24f, 0.2f, 0.04f, Skin.Plain, Dark); _life = 1.5f; Box(0, 0.2f, -0.31f, 0.18f, 0.1f, 0.03f, Skin.Plain, C(0xff7a20)); _life = 0;
                Box(0.62f, 0.34f, 0.02f, 0.62f, 0.66f, 0.5f, Skin.Brick, Shade(C(0xa8705a), R(0.85f, 1.05f))); Box(0.62f, 0.69f, 0.02f, 0.68f, 0.05f, 0.56f, Skin.Steel, Iron);
                Lathe(0.02f, 0.63f, -0.02f, new[] { (0.2f, 0f), (0.21f, 0.18f), (0.2f, 0.2f) }, 10, Skin.Tin, C(0x8f9090), true, 0.04f, Shade(Pick(Goods), 0.7f));
                Lathe(0.5f, 0.72f, -0.05f, new[] { (0.12f, 0f), (0.13f, 0.14f) }, 8, Skin.Tin, C(0x4a4a48), true, 0.02f, Shade(Pick(Goods), 0.8f)); Box(0.8f, 0.735f, 0.06f, 0.26f, 0.02f, 0.2f, Skin.Planks, Wood());
                for (var k = 0; k < 3; k++) Lump(0.74f + k * 0.06f, 0.745f, R(0, 0.12f), 0.035f, 0.03f, 0.035f, 0, Skin.Plain, Pick(Goods), 5, 2);
                Cyl(0, 0.62f, 0.2f, 0.055f, 1.3f, 7, Skin.Tin, C(0x6a6a68)); Cyl(0, 1.92f, 0.2f, 0.09f, 0.05f, 7, Skin.Tin, C(0x6a6a68));
                Blot(Mark.Soot, 0, -0.3f, 1.8f, 1.6f, C(0x1a1614), 0.6f); Lamp(0, -0.5f, 3.6f, C(0xff9040), 0.8f, 0.9f);
                Under(0, 0, 0.66f, 0.66f); Under(0.62f, 0, 0.62f, 0.5f); Solid(0, 0.32f, 0, 0.5f, 0.62f, 0.5f, 0, true); Solid(0.62f, 0.35f, 0.02f, 0.6f, 0.66f, 0.46f, 0, true);
            }

            /// <summary>A bench things are mended at: a vice, a job half done, tools on the board behind it, stock under it.</summary>
            private void Workbench()
            {
                float w = R(1.6f, 2f), d = 0.65f; var wood = Wood(); var steel = Half(0.35);
                Box(0, 0.83f, 0, w, 0.07f, d, steel ? Skin.Steel : Skin.Planks, steel ? Iron : wood, 1, true);
                foreach (var sx in new[] { -1, 1 }) foreach (var sz in new[] { -1, 1 }) Box(sx * (w / 2 - 0.07f), 0.4f, sz * (d / 2 - 0.07f), 0.08f, 0.8f, 0.08f, Skin.Planks, Shade(wood, 0.75f));
                Box(0, 0.2f, 0.02f, w - 0.2f, 0.03f, d - 0.15f, Skin.Planks, Shade(wood, 0.8f));
                Box(0, 1.22f, d / 2 - 0.03f, w, 0.72f, 0.03f, Skin.Planks, Shade(wood, 0.9f));
                for (var x = -w / 2 + 0.14f; x < w / 2 - 0.08f; x += R(0.13f, 0.24f)) { var l = R(0.16f, 0.36f); Box(x, 1.45f - l / 2, d / 2 - 0.06f, 0.035f, l, 0.02f, Half() ? Skin.Steel : Skin.Paint, Half() ? Pale : Cloth()); }
                Box(-w / 2 + 0.2f, 0.93f, -d / 2 + 0.1f, 0.12f, 0.14f, 0.2f, Skin.Paint, C(0x3f5f7a)); Pole(-w / 2 + 0.1f, 0.92f, -d / 2 - 0.05f, -w / 2 + 0.3f, 0.92f, -d / 2 - 0.05f, 0.012f, Skin.Steel, Pale, 4);
                Push(0.15f, 0.87f, -0.02f, Turn.Yaw(R(-40, 40)));
                if (Half()) { Box(0, 0.1f, 0, 0.42f, 0.2f, 0.26f, Skin.Rust, Own); Cyl(-0.08f, 0.2f, 0, 0.07f, 0.1f, 7, Skin.Steel, Pale); Cyl(0.1f, 0.2f, 0.02f, 0.05f, 0.14f, 6, Skin.Tin, Pale); }
                else { Box(0, 0.05f, 0, 0.46f, 0.1f, 0.3f, Skin.Paint, Cloth()); for (var k = 0; k < 4; k++) Box(R(-0.18f, 0.18f), 0.13f, R(-0.1f, 0.1f), 0.06f, 0.06f, 0.05f, Skin.Plain, Pick(Drums)); }
                Pop();
                Open(-w * 0.22f, 0.215f, 0.02f, 0.5f, 0.24f, 0.36f); Box(w * 0.24f, 0.33f, 0.02f, 0.4f, 0.24f, 0.3f, Skin.Paint, Shade(Cloth(), 0.9f)); Lathe(w / 2 - 0.2f, 0.87f, 0.12f, new[] { (0.05f, 0f), (0.05f, 0.12f) }, 6, Skin.Tin, Pick(Goods));
                Blot(Mark.Oil, R(-0.5f, 0.5f), -0.6f, R(1f, 1.6f), R(0.8f, 1.2f), C(0x1e1812), 0.6f);
                Under(0, 0, w, d); Solid(0, 0.45f, 0, w * 0.96f, 0.86f, d * 0.9f, 0, true); Solid(0, 1.2f, d / 2 - 0.03f, w * 0.96f, 0.66f, 0.05f, 0, false);
            }

            /// <summary>Two beds over each other, slept in.</summary>
            private void Bunk()
            {
                const float L = 1.95f, W = 0.86f; var steel = Half(); var tint = steel ? Shade(Pick(Drums), 0.85f) : Wood(); var skin = steel ? Skin.Paint : Skin.Planks;
                foreach (var sx in new[] { -1, 1 }) foreach (var sz in new[] { -1, 1 }) Box(sx * (L / 2 - 0.03f), 0.82f, sz * (W / 2 - 0.03f), 0.06f, 1.64f, 0.06f, skin, tint);
                foreach (var y in new[] { 0.36f, 1.24f })
                {
                    foreach (var sz in new[] { -1, 1 }) Box(0, y - 0.05f, sz * (W / 2 - 0.03f), L, 0.1f, 0.05f, skin, tint);
                    Box(0, y + 0.04f, 0, L - 0.1f, 0.14f, W - 0.1f, Skin.Canvas, C(0xb8ae98), 0.97f);
                    var bed = Cloth(); float from = R(-0.5f, -0.1f), ph = R(0, 6);
                    Sheet(6, 4, (u, v) => (from + u * (L / 2 - 0.03f - from), y + 0.125f + 0.03f * (float)(Math.Sin(u * 9 + ph) * Math.Sin(v * 7 + ph)) - (v < 0.01f ? 0.24f : 0), (v - 0.5f) * (W + 0.02f)), 1.3f, W, Skin.Canvas, (u, v) => Shade(bed, u < 0.12f ? 1.12f : 1));
                    Lump(-L / 2 + 0.24f, y + 0.1f, 0, 0.16f, 0.06f, 0.26f, R(-12, 12), Skin.Canvas, Half() ? C(0xd8d0bc) : Cloth(), 7, 2);
                }
                foreach (var h in new[] { 0.6f, 0.9f, 1.2f }) Pole(L / 2 + 0.02f, h, -0.2f, L / 2 + 0.02f, h, 0.2f, 0.015f, Skin.Steel, Iron, 3);
                Under(0, 0, L, W, 0.7f); Solid(0, 0.8f, 0, L, 1.1f, W * 0.94f, 0, true);
            }

            // --- what makes rooms of a hall ------------------------------------------------------------------------------------

            /// <summary>Two metres of partition: posts, and on them what there was (tin, boards, a door, wire), things hung on it.</summary>
            private void Partition()
            {
                const float L = 2f; var h = R(1.75f, 2f); var post = Wood(); var kind = _r.Int(0, 3);
                for (var k = 0; k < 3; k++) Box(-L / 2 + 0.03f + k * (L / 2 - 0.03f), h / 2, 0.03f, 0.06f, h + R(-0.05f, 0.08f), 0.06f, Skin.Planks, Shade(post, 0.85f));
                foreach (var y in new[] { 0.35f, h - 0.25f }) Box(0, y, 0.035f, L, 0.07f, 0.035f, Skin.Planks, Shade(post, 0.9f));
                foreach (var s in new[] { -1, 1 }) Box(s * (L / 2 - 0.03f), 0.03f, 0.03f, 0.08f, 0.05f, 0.24f, Skin.Planks, post);
                if (kind == 0)
                    for (var x = -L / 2; x < L / 2 - 0.02f;) { var w = Math.Min(R(0.14f, 0.24f), L / 2 - x); var t = h - 0.1f + R(-0.12f, 0.06f); if (!Half(0.06)) Box(x + w / 2, 0.06f + t / 2, -0.015f, w - 0.012f, t, 0.025f, Skin.Planks, Half(0.2) ? Cloth() : Wood(), 1, true); x += w; }
                else
                    for (var k = 0; k < 2; k++)
                    {
                        var skin = kind == 1 ? Pick(Skin.Tin, Skin.Rust, Skin.Tin) : kind == 2 ? Skin.Paint : Pick(Skin.Scrap, Skin.Planks); var t = h - R(0.05f, 0.25f);
                        Box(-L / 4 + k * L / 2, 0.05f + t / 2, -0.015f, L / 2 - 0.01f, t, 0.02f, skin, skin is Skin.Rust or Skin.Scrap ? Own : skin == Skin.Tin ? Shade(Pale, R(0.8f, 1)) : Shade(Cloth(), 0.95f), 1, true);
                    }
                if (Half(0.45)) { var c = Cloth(); float x0 = R(-0.8f, 0.2f), w = R(0.5f, 0.75f), l = R(0.6f, 1.1f); Sheet(4, 4, (u, v) => (x0 + u * w, h - 0.06f - v * l, -0.05f - 0.025f * (float)Math.Sin(u * 9 + 1) * v), w, l, Skin.Canvas, (u, v) => c); }
                if (Half(0.4)) Printed(R(-0.6f, 0.6f), R(1.2f, 1.4f), -0.04f, R(0.3f, 0.5f), R(0.35f, 0.6f), Half() ? Pale : Cloth());
                Under(0, 0, L, 0.3f); Solid(0, h / 2, 0, L, h - 0.05f, 0.08f, 0, true);
            }

            /// <summary>A curtain on a line between two posts, half drawn: somebody's corner of a hall.</summary>
            private void Curtain()
            {
                const float L = 2.1f; var h = R(1.85f, 2.05f); var c = Cloth(); var other = Half(0.4) ? Cloth() : c; var steel = Half();
                foreach (var s in new[] { -1, 1 }) { Pole(s * L / 2, 0, 0, s * L / 2, h + 0.06f, 0, 0.022f, steel ? Skin.Steel : Skin.Planks, steel ? Iron : Wood(), 5); Box(s * L / 2, 0.025f, 0, 0.1f, 0.05f, 0.24f, Skin.Planks, Wood()); }
                Pole(-L / 2, h, 0, L / 2, h, 0, 0.01f, Skin.Steel, Pale, 3);
                float from = -L / 2 + 0.04f, to = L / 2 - (Half(0.5) ? 0.04f : R(0.3f, 0.7f)); var folds = R(9, 13); var foot = R(0.1f, 0.3f);
                Sheet(14, 3, (u, v) => (from + u * (to - from), h - 0.02f - v * (h - foot), (0.05f + 0.03f * v) * (float)Math.Sin(u * folds * 2.2f)), (to - from) * 1.3f, h - foot, Skin.Canvas, (u, v) => Shade(u < 0.5f ? c : other, (float)Math.Cos(u * folds * 2.2f) * 0.1f + (v > 0.95f ? 0.85f : 0.97f)), (u, v) => -0.02f * v);
                Under(0, 0, L, 0.35f, 0.4f); Solid(0, h / 2, 0, L, h - 0.1f, 0.1f, 0, true, true);
            }

            /// <summary>Two and a half metres of shelving, head high, loaded from both sides.</summary>
            private void RackRow()
            {
                const float L = 2.4f, D = 0.56f; var h = R(1.8f, 2.05f); var steel = Half(0.65); var skin = steel ? Skin.Paint : Skin.Planks; var tint = steel ? Shade(Pick(C(0x4f6f8a), C(0xb0602f), C(0x7f8a8c)), 0.95f) : Wood();
                for (var k = 0; k < 3; k++) foreach (var s in new[] { -1, 1 }) Box(-L / 2 + 0.03f + k * (L / 2 - 0.03f), h / 2, s * (D / 2 - 0.03f), 0.055f, h, 0.05f, skin, tint);
                for (var k = 0; k < 4; k++)
                {
                    var y = 0.12f + k * (h - 0.2f) / 3f; Box(0, y, 0, L, 0.04f, D, Skin.Planks, k % 2 == 0 ? Shade(tint, 0.9f) : Wood());
                    var room = k == 3 ? 0.34f : (h - 0.2f) / 3f - 0.1f;
                    for (var x = -L / 2 + 0.06f; x < L / 2 - 0.2f;)
                    {
                        var w = R(0.24f, 0.55f); if (x + w > L / 2 - 0.05f) break;
                        if (Half(k == 3 ? 0.6 : 0.84))
                        {
                            var g = Math.Min(room, R(0.16f, 0.42f)); float mx = x + w / 2, my = y + 0.02f;
                            switch (_r.Int(0, 5))
                            {
                                case 0: Lathe(mx, my, R(-0.08f, 0.08f), new[] { (w * 0.36f, 0f), (w * 0.36f, g) }, 8, Half() ? Skin.Tin : Skin.Plain, Half() ? Pale : Pick(Goods)); break;
                                case 1: Lump(mx, my, 0, w * 0.46f, g * 0.36f, 0.2f, R(-10, 10), Skin.Burlap, C(0xb09a72), 6, 2); break;
                                case 2: for (var q = 0; q < 3; q++) Box(mx, my + 0.05f + q * 0.09f, 0, w * 0.86f, 0.08f, 0.36f, Skin.Canvas, Cloth()); break;
                                default: Box(mx, my + g / 2, R(-0.04f, 0.04f), w * 0.9f, g, R(0.32f, 0.46f), Pick(Skin.Carton, Skin.Carton, Skin.Planks, Skin.Paint), Half(0.6) ? C(0xb08a5c) : Cloth()); break;
                            }
                        }
                        x += w + R(0.01f, 0.06f);
                    }
                }
                Under(0, 0, L, D, 0.65f); Solid(0, h / 2, 0, L * 0.98f, h, D * 0.8f, 0, true);
            }

            // --- overhead ------------------------------------------------------------------------------------------------------

            /// <summary>A line from wall to wall and how low it hangs along itself (−1 to 1).</summary>
            private (float X, float Y, float Z)[] Line(float half, float y, float z, float sag, float r, Rgb tint, int n = 9, Skin skin = Skin.Plain)
            {
                var p = new (float X, float Y, float Z)[n];
                for (var k = 0; k < n; k++) { var u = k / (float)(n - 1) * 2 - 1; p[k] = (u * half, y - sag * (1 - u * u), z); }
                Tube(p, r, 3, skin, tint);
                return p;
            }

            private void Span(string kind, float length)
            {
                float half = length / 2, y = 2.88f + _look % 5 * 0.04f, sag = 0.1f + length * 0.02f;
                float At(float x) => y - sag * (1 - x * x / (half * half));
                switch (kind)
                {
                    case "span_cable":
                        for (var k = _r.Int(2, 4); k > 0; k--) Line(half, y + R(-0.15f, 0.2f), R(-0.35f, 0.35f), sag * R(0.6f, 1.5f), R(0.011f, 0.02f), Half(0.75) ? Dark : Shade(Cloth(), 0.8f));
                        if (Half(0.5)) Box(R(-half * 0.5f, half * 0.5f), y - sag * 0.8f, 0, 0.26f, 0.18f, 0.12f, Skin.Paint, Shade(Cloth(), 0.85f), 1, false, true);
                        break;
                    case "span_cloth":
                    {
                        Line(half, y, 0, sag, 0.009f, Pale, 9, Skin.Burlap);
                        for (var x = -half + R(0.3f, 0.9f); x < half - 0.5f;)
                        {
                            float w = R(0.4f, 0.9f), l = R(0.45f, 0.95f); if (x + w > half - 0.2f) break;
                            l = Math.Min(l, At(x + w / 2) - 1.95f);   // (over every head)
                            var tint = Half(0.25) ? C(0xe0dccf) : Cloth(); float x0 = x, ph = R(0, 6);
                            Sheet(3, 3, (u, v) => (x0 + u * w, At(x0 + u * w) - v * l, 0.05f * (float)Math.Sin(u * 6 + ph) * v), w, l, Skin.Canvas, (u, v) => Shade(tint, v > 0.9f ? 0.9f : 1), (u, v) => -0.07f * v);
                            Solid(x0 + w / 2, At(x0 + w / 2) - l / 2, 0, w * 0.92f, l * 0.9f, 0.04f, 0, false, true);
                            x += w + (Half(0.25) ? R(0.6f, 1.4f) : R(0.05f, 0.25f));
                        }
                        break;
                    }
                    case "span_flags":
                    {
                        Line(half, y, 0, sag, 0.008f, Pale, 9, Skin.Burlap); var a = Cloth(); var b = Cloth(); var n = 0;
                        for (var x = -half + 0.25f; x < half - 0.3f; x += R(0.3f, 0.42f))
                        {
                            float x0 = x, l = R(0.2f, 0.34f); var tint = Half(0.16) ? Cloth() : n++ % 2 == 0 ? a : b; if (Half(0.1)) continue;
                            Sheet(1, 2, (u, v) => (x0 + (u - 0.5f) * 0.24f * (1 - 0.7f * v), At(x0) - v * l, 0.03f * v), 0.24f, l, Skin.Canvas, (u, v) => tint, (u, v) => -0.05f * v);
                        }
                        break;
                    }
                    case "span_lamps":
                    {
                        var p = Line(half, y, 0, sag, 0.011f, Dark, 11); var many = _n == 5 && Half(0.6);
                        for (var k = 1; k < p.Length - 1; k++) { Box(p[k].X, p[k].Y - 0.04f, 0, 0.05f, 0.07f, 0.05f, Skin.Plain, Dark); Glow(p[k].X, p[k].Y - 0.11f, 0, 0.085f, many ? Pick(Neons) : Pick(Lights), 2f); }
                        var warm = many ? Pick(Neons) : Lights[0]; for (var x = -half + 1.8f; x < half - 1f; x += 3.4f) Lamp(x, 0, 3.6f, warm, 0.75f, 2.2f);
                        break;
                    }
                    case "span_pipe":
                    {
                        var skin = Pick(Skin.Rust, Skin.Paint, Skin.Steel); var tint = skin == Skin.Rust ? Own : skin == Skin.Paint ? Shade(Cloth(), 0.85f) : Pale;
                        foreach (var (z, r) in new[] { (0f, 0.09f), (0.24f, 0.05f) })
                        {
                            Push(0, y, z, Turn.Roll(-90)); Cyl(0, -half, 0, r, length, 7, skin, tint, false); for (var x = -half + 0.7f; x < half; x += 1.9f) Cyl(0, x, 0, r * 1.4f, 0.09f, 7, skin, Shade(tint, 0.85f)); Pop();
                        }
                        Solid(0, y, 0.08f, length, 0.14f, 0.28f, 0, false);
                        if (Half(0.6)) { var c = Cloth(); float x0 = R(-half * 0.5f, half * 0.3f), w = R(0.5f, 0.8f); Sheet(3, 3, (u, v) => (x0 + u * w, y - 0.08f - v * 0.7f, 0.04f * (float)Math.Sin(u * 7) * v - 0.1f), w, 0.7f, Skin.Canvas, (u, v) => c, (u, v) => -0.04f * v); }
                        break;
                    }
                }
            }

            /// <summary>A sheet of cloth or tin on struts out from a wall, over a door, a counter or whoever sits there (no posts).</summary>
            private void Awning()
            {
                float w = R(2f, 2.8f), d = R(1f, 1.35f), y0 = R(2.78f, 2.95f), y1 = y0 - R(0.35f, 0.5f), z0 = 0.02f; var tin = Half(0.25); var a = Cloth(); var b = Half(0.6) ? C(0xe6dcc4) : a; const int N = 7;
                if (tin) Sheet(1, 1, (u, v) => ((u - 0.5f) * w, y1 + (y0 - y1) * v, z0 - (1 - v) * d), w, d, Skin.Tin, (u, v) => Shade(Pale, 0.9f));
                else
                    for (var k = 0; k < N; k++)
                    {
                        float u0 = k / (float)N, u1 = (k + 1f) / N; var c = k % 2 == 0 ? a : b;
                        Sheet(1, 3, (u, v) => { var x = u0 + (u1 - u0) * u; return ((x - 0.5f) * w, y1 + (y0 - y1) * v - 0.09f * (float)(Math.Sin(x * Math.PI) * Math.Sin(v * Math.PI)), z0 - (1 - v) * d); }, w / N, d, Skin.Canvas, (u, v) => c);
                        Sheet(1, 1, (u, v) => ((u0 + (u1 - u0) * u - 0.5f) * w, y1 - v * 0.2f, z0 - d - 0.01f), w / N, 0.2f, Skin.Canvas, (u, v) => Shade(c, 0.95f), (u, v) => -0.04f * v);
                    }
                foreach (var s in new[] { -1, 1 }) Pole(s * (w / 2 - 0.05f), y1 - 0.4f, z0, s * (w / 2 - 0.05f), y1 + 0.01f, z0 - d + 0.03f, 0.016f, Skin.Steel, Iron, 4);
                Pole(-w / 2, y1, z0 - d + 0.02f, w / 2, y1, z0 - d + 0.02f, 0.016f, Skin.Steel, Iron, 4);
                Solid(0, (y0 + y1) / 2 - 0.04f, z0 - d / 2, w * 0.96f, 0.05f, d * 0.94f, 0, false);
            }
        }
    }
}
