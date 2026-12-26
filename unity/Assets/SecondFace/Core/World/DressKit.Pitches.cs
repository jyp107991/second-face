using System;

namespace SecondFace.Core.World
{
    public static partial class DressKit
    {
        /// <summary>What worked ground needs besides its tools: a roof of cloth on four poles; what stands along a quay; and what the
        /// rich quarter has in place of crates and boards.</summary>
        private sealed partial class Maker
        {
            /// <summary>Cloth on four poles over a bench, its back edge the higher: patched, sagging, held by lines to pegs.</summary>
            private void Canopy()
            {
                float w = R(2.7f, 3.3f), d = R(1.7f, 2f), y0 = R(2.35f, 2.5f), y1 = R(2.1f, 2.2f); var a = Cloth(); var b = Half(0.35) ? Cloth() : Shade(a, 0.86f); var pole = Shade(Wood(), 0.8f); const int N = 6;
                float Y(float u, float v) => y1 + (y0 - y1) * v - 0.17f * (float)(Math.Sin(u * Math.PI) * Math.Sin(v * Math.PI)) + 0.02f * (float)Math.Sin(u * 11 + v * 5);
                for (var k = 0; k < N; k++) { var u0 = k / (float)N; Sheet(1, 4, (u, v) => ((u0 + u / N - 0.5f) * w, Y(u0 + u / N, v), (v - 0.5f) * d), w / N, d, Skin.Canvas, (u, v) => Shade(k / 2 % 2 == 0 ? a : b, 0.93f + 0.07f * v), null, true); }
                // (the front hem, scalloped by the ties; a patch or two)
                Sheet(N * 2, 1, (u, v) => ((u - 0.5f) * w, Y(u, 0) - v * (0.1f + 0.08f * (float)Math.Abs(Math.Sin(u * N * Math.PI))), -d / 2 - 0.01f), w, 0.2f, Skin.Canvas, (u, v) => Shade(a, 0.84f), (u, v) => -0.03f * v, true);
                for (var k = _r.Int(1, 3); k > 0; k--) { float u = R(0.2f, 0.8f), v = R(0.25f, 0.75f); Flat((u - 0.5f) * w, Y(u, v) + 0.025f, (v - 0.5f) * d, R(0.35f, 0.6f), R(0.3f, 0.5f), R(-8, 8), -8f, Skin.Canvas, Cloth()); }
                foreach (var s in new[] { -1, 1 })
                {
                    foreach (var q in new[] { -1, 1 }) { float x = s * (w / 2 - 0.04f), z = q * (d / 2 - 0.04f), y = q > 0 ? y0 : y1; Pole(x, 0, z, x, y + 0.08f, z, 0.032f, Skin.Planks, pole); Under(x, z, 0.16f, 0.16f); Solid(x, y / 2, z, 0.1f, y, 0.1f, 0, true); }
                    Tube(new[] { (s * w / 2, y1, -d / 2), (s * (w / 2 + 0.42f), 0.02f, -d / 2 - 0.42f) }, 0.006f, 3, Skin.Burlap, Pale); Pole(s * w / 2, y1, -d / 2, s * w / 2, y0, d / 2, 0.02f, Skin.Planks, pole, 4);
                }
                if (Half(0.6)) Lantern(R(-0.5f, 0.5f), y1 - 0.42f, -d / 2 + 0.3f, false);
                Solid(0, (y0 + y1) / 2 - 0.12f, 0, w, 0.05f, d, 0, false, true); Blot(Mark.Contact, 0, 0, w * 1.1f, d * 1.2f, C(0x2a2620), 0.22f, 0);
            }

            /// <summary>What a boat is tied to, its rope in a coil, the line gone over the edge behind it (+z).</summary>
            private void Bollard()
            {
                Lathe(0, 0, 0, new[] { (0.2f, 0f), (0.15f, 0.06f), (0.13f, 0.4f), (0.21f, 0.46f), (0.21f, 0.54f), (0.12f, 0.6f) }, 10, Skin.Steel, Shade(Pick(C(0x4a4a48), C(0x7a5a48), C(0xb08a30)), R(0.85f, 1.05f)));
                var rope = Shade(C(0xb09a72), R(0.8f, 1f)); var p = new (float, float, float)[30]; for (var k = 0; k < p.Length; k++) { float a = k * 0.62f, r = 0.32f - 0.005f * k; p[k] = (0.62f + r * (float)Math.Cos(a), 0.025f + 0.0028f * k, -0.05f + r * (float)Math.Sin(a)); }
                Tube(p, 0.022f, 4, Skin.Burlap, rope); Tube(new[] { (0.32f, 0.04f, 0f), (0.16f, 0.3f, 0.02f), (0f, 0.34f, 0.16f), (-0.15f, 0.12f, 0.5f), (-0.2f, 0.03f, 0.62f) }, 0.022f, 4, Skin.Burlap, rope);
                Under(0, 0, 0.44f, 0.44f); Under(0.62f, -0.05f, 0.6f, 0.6f, 0.4f); Solid(0, 0.3f, 0, 0.36f, 0.6f, 0.36f, 0, true);
            }

            /// <summary>A clipped hedge along x: leaves on all its faces, its edges soft, no side quite straight.</summary>
            private void Hedge(float x, float y, float z, float l, float h, float w, Rgb tint)
            {
                const int Along = 12; float p1 = R(0, 6), p2 = R(0, 6);
                Sheet(8, Along, (u, v) =>
                {
                    // round it: up one side, over, down the other; the first and last step of its length close the ends
                    float e = Math.Min(1f, Math.Min(v, 1 - v) * Along), t = Math.Min(1f, Math.Max(0f, (v * Along - 1) / (Along - 2))), a = (1 - u) * (float)Math.PI, c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                    static float Square(float q) => Math.Sign(q) * (float)Math.Pow(Math.Abs(q), 0.42f);
                    var swell = 1 + 0.05f * (float)Math.Sin(t * 11 + p1 + u * 5) + 0.035f * (float)Math.Sin(t * 23 + p2 - u * 9);
                    return (x + (t - 0.5f) * l, y + h * Square(s) * swell * (0.45f + 0.55f * e), z + w / 2 * Square(c) * swell * e);
                }, h * 2 + w, l, Skin.Clipped, (u, v) => Shade(tint, 0.84f + 0.32f * (float)Math.Sin(u * Math.PI) + 0.08f * (float)Math.Sin(v * 17 + p1)), null, false);
            }

            /// <summary>A long trough of dressed stone with clipped green in it and something in flower.</summary>
            private void Trough()
            {
                const float L = 1.9f, W = 0.46f, H = 0.5f; var stone = Pick(C(0xd8d4ca), C(0x5a5e62), C(0xb8b0a2)); var green = Shade(Pick(C(0x4f7a45), C(0x5f8a4c), C(0x46704c)), R(0.9f, 1.1f));
                Box(0, 0.04f, 0, L - 0.12f, 0.08f, W - 0.12f, Skin.Plain, Dark); Box(0, 0.08f + H / 2 - 0.04f, 0, L, H - 0.08f, W, Skin.Plaster, stone); Box(0, H + 0.005f, 0, L - 0.1f, 0.01f, W - 0.1f, Skin.Earth, C(0x4a3c30));
                if (Half(0.6))
                {
                    // clipped, and grown out a little since
                    Hedge(0, H - 0.01f, 0, L - 0.14f, 0.4f, W - 0.08f, Shade(green, 0.86f));
                    for (var k = 0; k < 10; k++) Card(R(-L / 2 + 0.1f, L / 2 - 0.1f), H + R(0.02f, 0.18f), R(-W / 2 + 0.05f, W / 2 - 0.05f), R(0.22f, 0.34f), R(0.2f, 0.3f), R(0, 360), Skin.Leaf, Shade(green, R(0.85f, 1.2f)), _r.Int(0, 3), R(-40, 40));
                }
                else
                {
                    var bloom = Pick(C(0xe0567a), C(0xf0ead8), C(0xd8a030), C(0x9a6ad0));
                    for (var k = 0; k < 13; k++) { float x = -L / 2 + 0.14f + k * (L - 0.28f) / 12, h = R(0.34f, 0.6f); Card(x, H, R(-0.08f, 0.08f), h * 0.8f, h, R(0, 360), k % 3 == 0 ? Skin.Grass : Skin.Leaf, Shade(green, R(0.9f, 1.25f)), _r.Int(0, 3), R(-12, 12)); if (Half(0.7)) Lump(x + R(-0.08f, 0.08f), H + h * 0.8f, R(-0.12f, 0.12f), 0.055f, 0.04f, 0.055f, 0, Skin.Plain, bloom, 5, 2); }
                }
                _life = 1.6f; Box(0, 0.055f, -W / 2 + 0.05f, L - 0.2f, 0.025f, 0.02f, Skin.Plain, Lights[1]); _life = 0; Lamp(0, -0.4f, 1.9f, Lights[1], 0.5f, 0.3f);
                Under(0, 0, L, W, 0.6f); Solid(0, 0.45f, 0, L, 0.9f, W, 0, true);
            }

            /// <summary>Two low couches at right angles about a glass table, on a rug: cushions, a tray, somebody's coat.</summary>
            private void Lounge()
            {
                var frame = Half() ? C(0x3a3c40) : C(0xb8a184); var cloth = Pick(C(0xd8d2c4), C(0x8f9c98), C(0xc0a48a), C(0x6f7a88)); var accent = Pick(C(0xb5533c), C(0x3f7f86), C(0xd0a040), C(0x7a4a6a));
                Flat(0, 0.012f, 0, 2.9f, 2.4f, 0, 0, Skin.Canvas, Shade(accent, 0.62f)); Flat(0, 0.016f, 0, 2.6f, 2.1f, 0, 0, Skin.Canvas, Shade(cloth, 0.8f));
                void Couch(float l)
                {
                    Box(0, 0.16f, 0, l, 0.12f, 0.8f, Skin.Plain, frame); foreach (var s in new[] { -1, 1 }) Box(s * (l / 2 - 0.08f), 0.05f, 0, 0.06f, 0.1f, 0.7f, Skin.Plain, Dark);
                    var n = l > 1.7f ? 3 : 2; for (var k = 0; k < n; k++) { var x = (k - (n - 1) / 2f) * (l - 0.1f) / n; Box(x, 0.31f, -0.06f, (l - 0.1f) / n - 0.02f, 0.18f, 0.66f, Skin.Canvas, Shade(cloth, R(0.94f, 1.04f)), 0.95f); Push(x, 0.52f, 0.29f, Turn.Pitch(-10)); Box(0, 0, 0, (l - 0.1f) / n - 0.03f, 0.36f, 0.16f, Skin.Canvas, Shade(cloth, 0.95f), 0.92f); Pop(); }
                    for (var k = _r.Int(1, 2); k > 0; k--) { Push(R(-l / 3, l / 3), 0.5f, 0.12f, Turn.Yaw(R(-25, 25)) * Turn.Pitch(-24)); Box(0, 0, 0, 0.36f, 0.34f, 0.11f, Skin.Canvas, accent, 0.86f); Pop(); }
                    Under(0, 0, l, 0.85f); Solid(0, 0.35f, 0.05f, l, 0.68f, 0.78f, 0, true);
                }
                In(0.1f, 0, 0.95f, 0, () => Couch(2.1f)); In(-1.45f, 0, -0.35f, -90, () => Couch(1.5f));
                Box(0.2f, 0.32f, -0.15f, 1.0f, 0.03f, 0.6f, Skin.Plain, C(0x9ab4b4)); foreach (var x in new[] { -0.2f, 0.6f }) Box(x, 0.16f, -0.15f, 0.05f, 0.3f, 0.5f, Skin.Plain, frame); Solid(0.2f, 0.3f, -0.15f, 0.96f, 0.16f, 0.56f, 0, true); Under(0.2f, -0.15f, 1f, 0.6f, 0.35f);
                Box(0.05f, 0.345f, -0.1f, 0.34f, 0.02f, 0.24f, Skin.Plain, C(0xd8d2c4)); for (var k = 0; k < 3; k++) Cyl(-0.04f + k * 0.1f, 0.355f, -0.1f + R(-0.05f, 0.05f), 0.03f, 0.1f, 7, Skin.Plain, Pick(C(0xb87a3a), C(0xd8e4e0), C(0x8a3a3a))); Lathe(0.5f, 0.335f, -0.18f, new[] { (0.05f, 0f), (0.08f, 0.1f), (0.03f, 0.2f), (0.045f, 0.24f) }, 8, Skin.Plaster, accent); Card(0.5f, 0.55f, -0.18f, 0.3f, 0.34f, R(0, 180), Skin.Leaf, C(0x5f8a4c), 1);
            }

            /// <summary>A slim standard of dark metal with a ring of light at its head.</summary>
            private void LampFine()
            {
                const float H = 2.7f; var metal = C(0x33363a); var light = C(0xffe2b8);
                Box(0, 0.03f, 0, 0.34f, 0.06f, 0.34f, Skin.Plain, metal); Pole(0, 0.04f, 0, 0, H, 0, 0.032f, Skin.Plain, metal, 8);
                var ring = new (float, float, float)[17]; for (var k = 0; k < 17; k++) { var a = k * Math.PI / 8; ring[k] = (0.3f * (float)Math.Cos(a), H - 0.02f, 0.3f * (float)Math.Sin(a)); }
                Tube(ring, 0.035f, 5, Skin.Plain, metal); _life = 2.4f; for (var k = 0; k < 17; k++) ring[k].Item2 -= 0.035f; Tube(ring, 0.022f, 4, Skin.Plain, light); _life = 0;
                for (var k = 0; k < 2; k++) { var a = k * Math.PI / 2; Pole(-0.3f * (float)Math.Cos(a), H - 0.01f, -0.3f * (float)Math.Sin(a), 0.3f * (float)Math.Cos(a), H - 0.01f, 0.3f * (float)Math.Sin(a), 0.012f, Skin.Plain, metal, 4); }
                Lamp(0, 0, 5.2f, light, 1f, 2.2f); Under(0, 0, 0.36f, 0.36f); Solid(0, H / 2, 0, 0.16f, H, 0.16f, 0, true);
            }

            /// <summary>A light frame with climbers over it and small lamps in them; one sits under it.</summary>
            private void Pergola()
            {
                const float W = 3.2f, D = 2.2f, H = 2.5f; var frame = Half() ? C(0x3a3c40) : C(0xc8b090); var green = C(0x5f8a4c);
                foreach (var x in new[] { -1, 1 }) foreach (var z in new[] { -1, 1 }) { Box(x * W / 2, H / 2, z * D / 2, 0.09f, H, 0.09f, Skin.Plain, frame); Under(x * W / 2, z * D / 2, 0.2f, 0.2f); Solid(x * W / 2, H / 2, z * D / 2, 0.12f, H, 0.12f, 0, true); }
                foreach (var z in new[] { -1, 1 }) Box(0, H, z * D / 2, W + 0.4f, 0.1f, 0.07f, Skin.Plain, frame, 1, false, true); for (var k = 0; k < 8; k++) Box(-W / 2 + k * W / 7, H + 0.08f, 0, 0.05f, 0.08f, D + 0.5f, Skin.Plain, Shade(frame, 0.95f), 1, false, true);
                // (the climbers thick at the back, open over the seat)
                for (var k = 0; k < 34; k++) { var v = (float)Math.Pow(_r.Next(), 1.9); float x = R(-W / 2, W / 2), z = D / 2 - v * D; Card(x, H + 0.05f + R(-0.12f, 0.1f), z, R(0.35f, 0.6f), R(0.3f, 0.5f), R(0, 360), Skin.Leaf, Shade(green, R(0.8f, 1.2f)), _r.Int(0, 3), R(-70, 70)); }
                foreach (var x in new[] { -1, 1 }) { Tube(new[] { (x * (W / 2 - 0.02f), 0.05f, D / 2 + 0.05f), (x * (W / 2 - 0.1f), 1.2f, D / 2 + 0.07f), (x * (W / 2 + 0.04f), H, D / 2) }, 0.022f, 4, Skin.Bark, C(0x6a5644)); for (var k = 0; k < 6; k++) Card(x * W / 2 + R(-0.12f, 0.12f), 0.2f + k * 0.36f, D / 2 + 0.05f, 0.4f, 0.4f, R(0, 360), Skin.Leaf, Shade(green, R(0.8f, 1.15f)), _r.Int(0, 3), R(-25, 25)); }
                for (var k = 0; k < 7; k++) Glow(-W / 2 + 0.3f + k * 0.43f, H - 0.12f + 0.05f * (float)Math.Cos(k * 2.1f), -D / 2 + 0.05f + (k % 2) * 0.5f, 0.05f, Lights[1], 2.2f);
                Box(0, 0.42f, D / 2 - 0.45f, 2.3f, 0.07f, 0.5f, Skin.Timber, C(0xb89a72)); foreach (var x in new[] { -0.95f, 0.95f }) Box(x, 0.2f, D / 2 - 0.45f, 0.1f, 0.4f, 0.44f, Skin.Plaster, C(0xc8c2b4)); for (var k = 0; k < 2; k++) Box(-0.6f + k * 1.1f, 0.5f, D / 2 - 0.42f, 0.42f, 0.09f, 0.4f, Skin.Canvas, Cloth(), 0.94f);
                Under(0, D / 2 - 0.45f, 2.3f, 0.5f); Solid(0, 0.4f, D / 2 - 0.45f, 2.3f, 0.2f, 0.48f, 0, true); Solid(0, H + 0.05f, 0.1f, W, 0.1f, D, 0, false, true); Lamp(0, -0.2f, 4.4f, Lights[1], 0.9f, 2f); Blot(Mark.Contact, 0, 0.3f, W * 1.1f, D * 1.1f, C(0x24261e), 0.25f, 0);
            }
        }
    }
}
