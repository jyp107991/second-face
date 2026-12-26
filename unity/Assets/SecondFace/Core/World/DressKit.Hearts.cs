using System;

namespace SecondFace.Core.World
{
    public static partial class DressKit
    {
        /// <summary>What a place gathers round.</summary>
        public static readonly System.Collections.Generic.HashSet<string> Hearts = new() { "bus", "water_tower", "long_table", "hoist", "basin", "car_wreck", "trailer", "trommel", "tractor", "windpump_down", "big_dish", "mast", "fountain" };

        /// <summary>The one large thing a place gathers round (<see cref="PlaceDress"/> puts it down before anything else, near where
        /// the story's people are, and the ways go round it): a dead bus somebody sells from, a water tower with its tap, a long
        /// table all eat at, a hoist with an engine under it, a tree in a planted basin; where nobody lives, a car left to rust.</summary>
        private sealed partial class Maker
        {
            /// <summary>The lamp in the middle of a deck or a crossing: a mast in a drum of concrete with a bench round it, four arms with cloth between
            /// them and a lamp at each end.</summary>
            private void Mast()
            {
                const float Arm = 1.75f, H = 3.05f; var a = Cloth(); var b = Cloth(); var bark = Skin.Steel; var paint = Shade(Pick(Drums), 0.9f); var wood = Wood();
                Lathe(0, 0, 0, new[] { (0.46f, 0f), (0.46f, 0.5f), (0.42f, 0.54f) }, 12, Skin.Concrete, C(0xa39d90)); foreach (var y in new[] { 0.16f, 0.4f }) Lathe(0, y, 0, new[] { (0.472f, 0f), (0.472f, 0.05f) }, 12, Skin.Paint, paint, false);
                for (var k = 0; k < 6; k++) In((float)Math.Sin(k * Math.PI / 3) * 0.72f, 0, (float)Math.Cos(k * Math.PI / 3) * 0.72f, k * 60, () => { Box(0, 0.43f, 0, 0.8f, 0.05f, 0.34f, Skin.Timber, Shade(wood, R(0.85f, 1.1f))); foreach (var s in new[] { -0.3f, 0.3f }) Box(s, 0.2f, 0.02f, 0.05f, 0.4f, 0.24f, Skin.Steel, Iron); });
                Pole(0, 0.5f, 0, 0, 4.7f, 0, 0.055f, bark, Pale, 7);
                for (var k = 0; k < 4; k++)
                {
                    float t = (float)(k * Math.PI / 2 + Math.PI / 4), c = (float)Math.Cos(t), s = (float)Math.Sin(t), t1 = t + (float)Math.PI / 2, c1 = (float)Math.Cos(t1), s1 = (float)Math.Sin(t1);
                    Pole(0, H + 0.5f, 0, c * Arm, H, s * Arm, 0.028f, bark, Pale); Pole(0, H - 0.35f, 0, c * Arm * 0.55f, H + 0.2f, s * Arm * 0.55f, 0.02f, bark, Pale, 4); Pole(0, 4.6f, 0, c * Arm, H + 0.03f, s * Arm, 0.007f, Skin.Plain, Dark, 3);
                    var tint = k % 2 == 0 ? a : b; if (k != _look % 4 || Half(0.4)) Sheet(4, 3, (u, v) => { float q = 0.12f + v * 0.84f, x = (c + (c1 - c) * u) * Arm * q, z = (s + (s1 - s) * u) * Arm * q; return (x, H + 0.5f - 0.5f * q - 0.16f * (float)Math.Sin(u * Math.PI) * q, z); }, 2f, 1.7f, Skin.Canvas, (u, v) => Shade(tint, 1 - 0.12f * v), null, true);
                    Pole(c * Arm, H, s * Arm, c * Arm, H - 0.2f, s * Arm, 0.008f, Skin.Plain, Dark, 3); Lathe(c * Arm, H - 0.32f, s * Arm, new[] { (0.15f, 0f), (0.05f, 0.13f) }, 8, Skin.Paint, paint); Glow(c * Arm, H - 0.35f, s * Arm, 0.11f, Lights[k % Lights.Length], 2.4f);
                }
                Glow(0, 4.74f, 0, 0.1f, C(0xff5a40), 2f); Box(0.12f, 4.2f, 0, 0.2f, 0.16f, 0.14f, Skin.Paint, Pale);
                Lamp(0, 0, 6f, Lights[0], 1.05f, 2.7f); Under(0, 0, 1.9f, 1.9f, 0.6f); Solid(0, 0.27f, 0, 1.05f, 0.54f, 1.05f, 0, true); Solid(0, 0.24f, 0, 1.3f, 0.48f, 1.3f, 45, true); Solid(0, 2.4f, 0, 0.14f, 3.9f, 0.14f, 0, false); Solid(0, H + 0.2f, 0, 2.2f, 0.1f, 2.2f, 45, false, true);
            }

            /// <summary>Water kept running for its own sake: a round pool with a lit rim, three leaves of stone it falls from, white seats round it and
            /// green cut to shape between them.</summary>
            private void Fountain()
            {
                const float B = 1.5f; var stone = Shade(Pick(C(0xc4beb2), C(0xb4b2ac), C(0xbca894)), R(0.92f, 1f)); var glow = Pick(C(0x9fe8ff), C(0xc8f0ff), C(0xffe2b8)); var green = Shade(Pick(C(0x4f7a3c), C(0x5f8a46), C(0x567c4a)), R(0.9f, 1.08f));
                Lathe(0, 0, 0, new[] { (B, 0f), (B, 0.06f) }, 20, Skin.Concrete, Shade(stone, 0.7f), false); _life = 1.5f; Lathe(0, 0.06f, 0, new[] { (B - 0.03f, 0f), (B - 0.03f, 0.05f) }, 20, Skin.Plain, glow, false); _life = 0;
                Lathe(0, 0.11f, 0, new[] { (B, 0f), (B, 0.3f), (B - 0.03f, 0.33f), (B - 0.28f, 0.33f), (B - 0.28f, 0.2f) }, 20, Skin.Concrete, stone, false); _life = 0.05f; Cyl(0, 0.24f, 0, B - 0.27f, 0.02f, 20, Skin.Plain, C(0x2c5450)); _life = 0;
                for (var k = 0; k < 3; k++) { float a = k * 2.094f + 0.4f, h = 0.55f + k * 0.34f, r = 0.62f - k * 0.1f; Push((float)Math.Cos(a) * 0.36f, h, (float)Math.Sin(a) * 0.36f, Turn.Yaw(-a * 57.3f) * Turn.Roll(-7)); Lathe(0, -0.05f, 0, new[] { (r * 0.7f, 0f), (r, 0.07f), (r, 0.1f) }, 14, Skin.Concrete, Shade(stone, 1.03f)); _life = 0.06f; Cyl(0, 0.055f, 0, r - 0.06f, 0.012f, 14, Skin.Plain, C(0x4c7c78)); _life = 0; Pop(); Pole((float)Math.Cos(a) * 0.3f, 0.2f, (float)Math.Sin(a) * 0.3f, (float)Math.Cos(a) * 0.36f, h, (float)Math.Sin(a) * 0.36f, 0.07f, Skin.Concrete, stone, 6); }
                for (var k = 0; k < 6; k++) In((float)Math.Sin(k * Math.PI / 3) * 2.2f, 0, (float)Math.Cos(k * Math.PI / 3) * 2.2f, k * 60, () =>
                {
                    if (k % 2 == 0) { Box(0, 0.24f, 0, 1.5f, 0.1f, 0.46f, Skin.Plaster, C(0xbcb6aa)); Box(0, 0.1f, 0, 1.2f, 0.2f, 0.3f, Skin.Concrete, Shade(stone, 0.75f)); _life = 1.2f; Box(0, 0.17f, 0, 1.3f, 0.02f, 0.36f, Skin.Plain, glow); _life = 0; Solid(0, 0.23f, 0, 1.45f, 0.46f, 0.44f, 0, true); Under(0, 0, 1.5f, 0.46f); }
                    else { Box(0, 0.14f, 0, 1.55f, 0.28f, 0.56f, Skin.Concrete, stone); Box(0, 0.48f, 0, 1.45f, 0.44f, 0.46f, Skin.Earth, green, 0.94f); for (var q = 0; q < 9; q++) Card(R(-0.66f, 0.66f), 0.36f, R(-0.2f, 0.2f), 0.5f, 0.42f, R(-25, 25) + (q % 2) * 90, Skin.Leaf, Shade(green, R(0.9f, 1.3f)), _r.Int(0, 3), R(-10, 10)); Solid(0, 0.36f, 0, 1.55f, 0.72f, 0.54f, 0, true); Under(0, 0, 1.55f, 0.56f); }
                });
                Lamp(0, 0, 6.6f, glow, 1f, 1.7f); Blot(Mark.Splash, 0, 0, 4.6f, 4.6f, C(0x3a4a50), 0.35f); Under(0, 0, B * 2, B * 2, 0.6f); Solid(0, 0.23f, 0, B * 1.8f, 0.46f, B * 1.8f, 0, true); Solid(0, 0.23f, 0, B * 1.8f, 0.46f, B * 1.8f, 45, true); Solid(0, 0.9f, 0, 0.9f, 0.9f, 0.9f, 0, true);
            }

            /// <summary>A bus that will not run again, let down on its hubs and blocks: a hatch cut in its side with a counter and an
            /// awning before it (−z), a sign up on the roof edge, and all they own lashed on the roof.</summary>
            private void Bus()
            {
                const float L = 6.4f, W = 2.24f, F = 0.3f, Sill = 1.32f, Head = 2.12f, Top = 2.46f, Z = W / 2; const int Bays = 6;
                var paint = Shade(Pick(Drums), R(0.85f, 1.05f)); var pale = Shade(Pick(C(0xd8cdb4), C(0xc9c2b2), C(0xbfb59c)), R(0.92f, 1.04f)); var rust = C(0x8a5c44); var trim = Shade(paint, 0.7f);
                // the body: two paints and a line between them, patched where it rusted through
                Box(0, F + 0.42f, 0, L, 0.84f, W, Skin.Paint, paint); Box(0, Sill - 0.09f, 0, L + 0.02f, 0.2f, W + 0.02f, Skin.Paint, pale); Box(0, F + 0.05f, 0, L + 0.06f, 0.12f, W + 0.06f, Skin.Steel, Iron);
                for (var k = 0; k < 5; k++) { var s = Half() ? 1 : -1; Box(R(-L / 2 + 0.5f, L / 2 - 0.5f), F + R(0.25f, 0.6f), s * (Z + 0.005f), R(0.35f, 0.8f), R(0.25f, 0.5f), 0.02f, Skin.Paint, Shade(rust, R(0.8f, 1.2f))); }
                // the windows: dark glass, some lit from inside, some boarded or hung with cloth
                Box(0, (Sill + Head) / 2, 0, L - 0.08f, Head - Sill, W - 0.08f, Skin.Plain, C(0x1c2226));
                for (var side = -1; side <= 1; side += 2)
                    for (var k = 0; k <= Bays; k++)
                    {
                        var x = -L / 2 + 0.05f + k * (L - 0.1f) / Bays; Box(x, (Sill + Head) / 2, side * (Z - 0.03f), 0.11f, Head - Sill, 0.07f, Skin.Paint, pale);
                        if (k == Bays || side < 0 && k is 2 or 3) continue;
                        var mid = x + (L - 0.1f) / Bays / 2; var wide = (L - 0.1f) / Bays - 0.13f;
                        switch (_r.Int(0, 4))
                        {
                            case 0: Box(mid, (Sill + Head) / 2 + R(-0.05f, 0.05f), side * (Z - 0.005f), wide + 0.12f, 0.5f, 0.03f, Skin.Planks, Shade(Wood(), 0.9f), 1, true); break;
                            case 1: Box(mid, (Sill + Head) / 2 + 0.05f, side * (Z - 0.035f), wide, 0.62f, 0.02f, Skin.Canvas, Cloth()); break;
                            case 2: _life = 0.7f; Box(mid, (Sill + Head) / 2, side * (Z - 0.036f), wide, 0.68f, 0.01f, Skin.Plain, Shade(Lights[1], 0.8f)); _life = 0; break;
                        }
                    }
                // the ends: windscreen, lamps, bumper
                foreach (var s in new[] { -1, 1 })
                {
                    Box(s * (L / 2 - 0.03f), (Sill + Head) / 2, 0, 0.05f, Head - Sill - 0.06f, W - 0.24f, Skin.Plain, C(0x2a343a)); Box(s * (L / 2 - 0.02f), (Sill + Head) / 2, 0, 0.07f, Head - Sill, 0.08f, Skin.Paint, pale);
                    Box(s * (L / 2 + 0.06f), F + 0.16f, 0, 0.14f, 0.2f, W - 0.1f, Skin.Steel, Iron); foreach (var q in new[] { -1, 1 }) Box(s * (L / 2 + 0.01f), F + 0.52f, q * (Z - 0.28f), 0.03f, 0.17f, 0.24f, Skin.Plain, s > 0 ? C(0xd8d4c0) : C(0x9a2a20));
                }
                // no wheels but two: arches, hubs, blocks
                foreach (var x in new[] { -L / 2 + 1.25f, L / 2 - 1.45f })
                    foreach (var s in new[] { -1, 1 })
                    {
                        Box(x, F + 0.16f, s * (Z + 0.004f), 0.98f, 0.62f, 0.02f, Skin.Plain, Dark, 0.72f);
                        if (Half()) Tyre(x, 0.33f, s * (Z - 0.05f), Turn.Pitch(90)); else { Box(x - 0.1f, 0.12f, s * (Z - 0.24f), 0.42f, 0.24f, 0.4f, Skin.Concrete, C(0x9a958a)); Push(x, 0.38f, s * (Z - 0.02f), Turn.Pitch(90)); Cyl(0, -0.03f, 0, 0.17f, 0.06f, 9, Skin.Steel, Iron); Pop(); }
                    }
                // the roof, rounded over, its paint gone in patches
                Sheet(2, 6, (u, v) => { var a = (v - 0.5f) * 2; return ((u - 0.5f) * L, Top - (Top - Head) * a * a * a * a - 0.02f * (float)Math.Sin(u * 9), a * (Z - 0.005f)); }, L, W * 1.15f, Skin.Paint, (u, v) => Shade(pale, 0.88f));
                foreach (var s in new[] { -1, 1 }) Box(s * (L / 2 - 0.02f), (Head + Top) / 2 - 0.05f, 0, 0.05f, Top - Head - 0.06f, W - 0.5f, Skin.Paint, pale);
                for (var k = 0; k < 4; k++) Flat(R(-L / 2 + 0.6f, L / 2 - 0.6f), Top + 0.005f, R(-0.35f, 0.35f), R(0.5f, 1.1f), R(0.4f, 0.7f), R(-6, 6), 0, Skin.Tin, Shade(Half() ? rust : pale, R(0.8f, 1.15f)));
                // what is kept up there: a rack, bundles under cloth, a panel, a tank, boxes, an aerial
                foreach (var z in new[] { -0.62f, 0.62f }) Pole(-L / 2 + 0.35f, Top + 0.05f, z, L / 2 - 0.35f, Top + 0.05f, z, 0.022f, Skin.Steel, Iron, 4);
                for (var k = 0; k < 6; k++) { var x = -L / 2 + 0.6f + k * 1.05f; Pole(x, Top + 0.05f, -0.62f, x, Top + 0.05f, 0.62f, 0.018f, Skin.Steel, Iron, 4); }
                var at = -L / 2 + 0.85f; var order = _r.Int(0, 3);
                for (var k = 0; k < 4; k++, at += 1.45f)
                {
                    var x = at + R(-0.1f, 0.1f);
                    switch ((k + order) % 4)
                    {
                        case 0: Lump(x, Top + 0.06f, R(-0.1f, 0.1f), 0.66f, 0.2f, 0.5f, R(-12, 12), Skin.Canvas, Cloth(), 9, 3); Tube(new[] { (x, Top + 0.05f, -0.62f), (x, Top + 0.5f, 0f), (x, Top + 0.05f, 0.62f) }, 0.012f, 3, Skin.Burlap, Pale); break;
                        case 1: Push(x, Top + 0.2f, 0.05f, Turn.Pitch(12)); Box(0, 0, 0, 1.15f, 0.05f, 0.95f, Skin.Steel, Iron); Box(0, 0.03f, 0, 1.08f, 0.02f, 0.88f, Skin.Plain, C(0x20304e)); foreach (var q in new[] { -0.27f, 0f, 0.27f }) Box(q, 0.042f, 0, 0.018f, 0.005f, 0.88f, Skin.Plain, C(0x9aa4b0)); Pop(); break;
                        case 2: Crate(x - 0.2f, Top + 0.07f, -0.1f, 0.62f, 0.36f, 0.5f, R(-10, 10)); Crate(x + 0.42f, Top + 0.07f, 0.12f, 0.46f, 0.3f, 0.42f, R(-14, 14)); Tyre(x - 0.05f, Top + 0.17f, 0.4f, Turn.None); break;
                        default: Push(x, Top + 0.36f, 0, Turn.Yaw(90) * Turn.Pitch(90)); Cyl(0, -0.55f, 0, 0.27f, 1.1f, 9, Skin.Paint, Shade(Pick(Drums), 0.95f)); Pop(); break;
                    }
                }
                Pole(L / 2 - 0.4f, Top, 0.7f, L / 2 - 0.55f, Top + 1.7f, 0.75f, 0.014f, Skin.Steel, Iron, 3); Flat(L / 2 - 0.75f, Top + 1.45f, 0.75f, 0.4f, 0.26f, 0, 78, Skin.Canvas, Cloth());
                // the hatch: a lit inside, the counter, what is for sale, the awning
                const float X0 = -1.1f, Wide = 2.2f; var a1 = Cloth(); var a2 = Half(0.6) ? C(0xe6dcc4) : Shade(a1, 0.75f); const int N = 7;
                Box(X0 + Wide / 2, 1.6f, -Z + 0.02f, Wide, 1.02f, 0.05f, Skin.Plain, C(0x3a2c20)); _life = 1.1f; Box(X0 + Wide / 2, 2.04f, -Z - 0.01f, Wide - 0.2f, 0.05f, 0.04f, Skin.Plain, Lights[0]); _life = 0;
                Box(X0 + Wide / 2, 1.38f, -Z - 0.01f, Wide - 0.15f, 0.03f, 0.05f, Skin.Planks, Wood()); for (var k = 0; k < 7; k++) Lathe(X0 + 0.25f + k * 0.29f, 1.4f, -Z - 0.03f, new[] { (0.05f, 0f), (0.055f, R(0.14f, 0.26f)) }, 5, Skin.Plain, Pick(Goods));
                Box(X0 + Wide / 2, 1.02f, -Z - 0.22f, Wide + 0.1f, 0.05f, 0.5f, Skin.Planks, Wood(), 1, true); foreach (var x in new[] { X0 + 0.1f, X0 + Wide - 0.1f }) Pole(x, 0.55f, -Z, x, 1f, -Z - 0.38f, 0.022f, Skin.Steel, Iron, 4);
                Open(X0 + 0.32f, 1.045f, -Z - 0.24f, 0.44f, 0.13f, 0.36f); Open(X0 + 0.85f, 1.045f, -Z - 0.24f, 0.44f, 0.13f, 0.36f); Bottles(X0 + 1.4f, 1.045f, -Z - 0.24f, 0.16f, 4);
                Lathe(X0 + 1.9f, 1.045f, -Z - 0.22f, new[] { (0.13f, 0f), (0.14f, 0.2f) }, 8, Skin.Tin, C(0x8f9090), true, 0.04f, Shade(Pick(Goods), 0.7f));
                for (var k = 0; k < N; k++) { var u0 = k / (float)N; var c = k % 2 == 0 ? a1 : a2; Sheet(1, 3, (u, v) => (X0 - 0.25f + (u0 + u / N) * (Wide + 0.5f), Head + 0.24f - 0.42f * v - 0.06f * (float)Math.Sin(v * Math.PI) - (v > 0.99f ? 0.14f : 0), -Z + 0.02f - Math.Min(v * 1.4f, 1.36f)), (Wide + 0.5f) / N, 1.5f, Skin.Canvas, (u, v) => c, (u, v) => -0.02f * v, true); }
                foreach (var x in new[] { X0 - 0.2f, X0 + Wide + 0.2f }) Pole(x, 1.35f, -Z, x, Head - 0.2f, -Z - 1.34f, 0.018f, Skin.Steel, Iron, 4);
                for (var k = 0; k < 3; k++) Stool(X0 + 0.35f + k * 0.75f, -Z - 0.86f + R(-0.06f, 0.06f));
                // the sign on the roof's edge
                var neon = Pick(Neons); var other = Pick(Neons); const float Sx = 1.9f, Sw = 1.7f, Sh = 0.6f, Sy = Top + 0.42f;
                foreach (var x in new[] { Sx - 0.6f, Sx + 0.6f }) Pole(x, Top - 0.1f, -Z + 0.35f, x, Sy + 0.2f, -Z + 0.2f, 0.02f, Skin.Steel, Iron, 4);
                Box(Sx, Sy, -Z + 0.16f, Sw, Sh, 0.1f, Skin.Paint, C(0x26262c)); Printed(Sx, Sy, -Z + 0.1f, Sw * 0.9f, Sh * 0.8f, neon, 1.7f);
                _life = 2.4f; foreach (var s in new[] { -1, 1 }) { Box(Sx, Sy + s * Sh / 2, -Z + 0.11f, Sw, 0.035f, 0.035f, Skin.Plain, other); Box(Sx + s * Sw / 2, Sy, -Z + 0.11f, 0.035f, Sh, 0.035f, Skin.Plain, other); } _life = 0;
                Lamp(Sx, -Z - 0.9f, 4.4f, neon, 0.8f, 2.6f); Lamp(X0 + Wide / 2, -Z - 0.8f, 4f, Lights[0], 1f, 1.9f);
                Under(0, 0, L, W, 0.8f); Under(X0 + Wide / 2, -Z - 0.6f, Wide, 1f, 0.35f);
                Solid(0, Top / 2, 0, L, Top, W, 0, true); Solid(X0 + Wide / 2, 0.55f, -Z - 0.2f, Wide, 1f, 0.46f, 0, true); Solid(X0 + Wide / 2, Head, -Z - 0.68f, Wide + 0.4f, 0.05f, 1.3f, 0, false); Solid(Sx, Sy, -Z + 0.16f, Sw, Sh, 0.1f, 0, false);
            }

            /// <summary>A tank up on legs over a boarded stand, a pipe down to a tap with a trough, whoever waits for water having left
            /// their vessels in a row.</summary>
            private void WaterTower()
            {
                var timber = Half(0.6); var leg = timber ? Shade(Wood(), 0.85f) : Iron; var skin = timber ? Skin.Planks : Skin.Steel; const float S = 0.98f, Deck = 1.95f, R0 = 1.02f, H = 1.35f;
                var paint = Half(0.7) ? Shade(Pick(Drums), R(0.85f, 1.05f)) : C(0xa8a69c); var tin = Half(0.5);
                foreach (var x in new[] { -1, 1 }) foreach (var z in new[] { -1, 1 }) { Pole(x * (S + 0.12f), 0, z * (S + 0.12f), x * (S - 0.1f), Deck, z * (S - 0.1f), 0.075f, skin, leg, 6); Box(x * (S + 0.12f), 0.05f, z * (S + 0.12f), 0.34f, 0.12f, 0.34f, Skin.Concrete, C(0x9a958a)); }
                foreach (var s in new[] { -1, 1 })
                {
                    Pole(-S, 0.35f, s * (S + 0.05f), S, 1.65f, s * S, 0.035f, skin, Shade(leg, 0.9f), 4); Pole(S, 0.35f, s * (S + 0.05f), -S, 1.65f, s * S, 0.035f, skin, Shade(leg, 0.9f), 4);
                    Pole(s * (S + 0.05f), 0.35f, -S, s * S, 1.65f, S, 0.035f, skin, Shade(leg, 0.9f), 4);
                    Box(s * (S - 0.1f), Deck - 0.08f, 0, 0.12f, 0.16f, 2.2f, Skin.Planks, Shade(leg, 0.85f));
                }
                for (var k = 0; k < 9; k++) Box(-1.12f + k * 0.28f, Deck + 0.02f, R(-0.04f, 0.04f), 0.26f, 0.045f, R(2.2f, 2.36f), Skin.Timber, Shade(Wood(), R(0.75f, 1f)));
                // the tank: hoops, a lid of lapped sheet, a painted gauge down its side
                Lathe(0, Deck + 0.05f, 0, new[] { (R0, 0f), (R0, 0.38f), (R0 + 0.03f, 0.4f), (R0, 0.42f), (R0, 0.92f), (R0 + 0.03f, 0.94f), (R0, 0.96f), (R0, H) }, 18, tin ? Skin.Tin : Skin.Paint, paint, false);
                Lathe(0, Deck + 0.05f + H, 0, new[] { (R0 + 0.12f, -0.05f), (0.32f, 0.36f), (0.3f, 0.42f) }, 12, Skin.Tin, Shade(Half() ? C(0x9a6a48) : Pale, 0.88f)); Box(R0 * 0.55f, Deck + H + 0.24f, 0, 0.5f, 0.05f, 0.45f, Skin.Tin, Iron);
                Box(0, Deck + 0.72f, -R0 - 0.005f, 0.14f, 1.1f, 0.03f, Skin.Plain, C(0xe0d8c4)); Box(0, Deck + 0.5f, -R0 - 0.02f, 0.1f, R(0.4f, 0.8f), 0.02f, Skin.Plain, C(0x3a6a8a));
                // a ladder up its side, the pipe down
                foreach (var z in new[] { -0.2f, 0.2f }) Pole(S + 0.5f, 0, z, S + 0.14f, Deck + 1.1f, z, 0.025f, Skin.Planks, leg, 4); for (var k = 0; k < 9; k++) { var t = (k + 0.7f) / 9.6f; Pole(S + 0.5f - 0.36f * t, t * (Deck + 1.1f), -0.2f, S + 0.5f - 0.36f * t, t * (Deck + 1.1f), 0.2f, 0.018f, Skin.Planks, leg, 4); }
                Tube(new[] { (-0.35f, Deck, -0.6f), (-0.35f, 1.0f, -0.62f), (-0.35f, 0.9f, -0.9f), (-0.35f, 0.88f, -1.42f), (-0.35f, 0.74f, -1.46f) }, 0.04f, 6, Skin.Steel, C(0x7a5a48)); Pole(-0.47f, 0.94f, -1.3f, -0.23f, 0.94f, -1.3f, 0.015f, Skin.Steel, C(0xa03028), 4);
                Box(-0.35f, 0.17f, -1.5f, 1.1f, 0.34f, 0.46f, Skin.Tin, C(0x9a9c9a)); Box(-0.35f, 0.335f, -1.5f, 1.0f, 0.012f, 0.36f, Skin.Plain, C(0x4a6a6a)); Solid(-0.35f, 0.17f, -1.5f, 1.1f, 0.34f, 0.46f, 0, true);
                Bucket(0.5f, -1.5f); Jar(0.88f, -1.42f, 1.1f); Jar(1.22f, -1.52f, 0.9f); Jerry(-1.2f, -1.45f); Bucket(-1.5f, -1.5f);
                Blot(Mark.Puddle, -0.3f, -1.7f, 2.2f, 1.6f, C(0x3a4038), 0.7f); Blot(Mark.Moss, 0, 0, 3f, 3f, C(0x6f7a40), 0.5f); Weed(-0.9f, 0.3f); Weed(0.6f, 0.7f); Weed(0.2f, -0.5f);
                Under(0, 0, 2.2f, 2.2f, 0.7f); foreach (var x in new[] { -1, 1 }) foreach (var z in new[] { -1, 1 }) Under(x * S, z * S, 0.3f, 0.3f);
                Solid(0, Deck / 2, 0, 2.2f, Deck, 2.2f, 0, true, true); Solid(0, Deck + 0.75f, 0, 1.9f, 1.4f, 1.9f, 0, false); Solid(S + 0.3f, 1f, 0, 0.3f, 2f, 0.44f, 0, true);
            }

            /// <summary>The table everybody eats at: two boards on trestles end to end, benches along it, a cloth down the middle, a pot
            /// and bowls, lamps over it from a beam between two posts.</summary>
            private void LongTable()
            {
                const float L = 4.2f, W = 0.86f, High = 2.5f; var wood = Wood(); var cloth = Cloth(); var post = Shade(Wood(), 0.75f);
                Flat(0, 0.012f, 0, L + 1f, 2.5f, R(-2, 2), 0, Skin.Canvas, Shade(Cloth(), 0.62f)); Flat(0, 0.016f, 0, L + 0.5f, 2.05f, R(-1, 1), 0, Skin.Canvas, Shade(cloth, 0.72f));
                foreach (var s in new[] { -1, 1 })
                {
                    var tint = s < 0 ? wood : Shade(Wood(), 0.95f); var x = s * L / 4;
                    for (var k = 0; k < 4; k++) Box(x, 0.76f + R(-0.004f, 0.004f), (k - 1.5f) * W / 4, L / 2 - 0.02f, 0.045f, W / 4 - 0.012f, Skin.Timber, Shade(tint, R(0.86f, 1.08f)), 1, false);
                    foreach (var q in new[] { -0.7f, 0.7f }) foreach (var z in new[] { -1, 1 }) Pole(x + q, 0, z * 0.36f, x + q, 0.74f, z * 0.12f, 0.035f, Skin.Planks, Shade(tint, 0.7f), 4);
                    In(x, 0, -0.86f + R(-0.05f, 0.05f), R(-3, 3), () => Bench(L / 2 - 0.16f)); In(x, 0, 0.86f + R(-0.05f, 0.05f), 180 + R(-3, 3), () => Bench(L / 2 - 0.16f));
                }
                Box(R(-0.2f, 0.2f), 0.788f, 0, L * 0.86f, 0.012f, 0.36f, Skin.Canvas, cloth); foreach (var s in new[] { -1, 1 }) Box(s * L * 0.41f, 0.795f, 0, 0.12f, 0.012f, 0.36f, Skin.Canvas, Shade(cloth, 0.7f));
                Lathe(R(-0.5f, 0.5f), 0.8f, 0, new[] { (0.17f, 0f), (0.19f, 0.2f), (0.18f, 0.22f) }, 10, Skin.Tin, C(0x6f7070), true, 0.05f, Shade(Pick(Goods), 0.7f)); Open(1.15f, 0.8f, 0, 0.4f, 0.1f, 0.28f); Bottles(-1.2f, 0.8f, 0, 0.18f, 5);
                for (var k = 0; k < 9; k++) { var x = -L / 2 + 0.3f + k * 0.45f; if (Half(0.25)) continue; var z = (k % 2 * 2 - 1) * 0.28f; Lathe(x, 0.785f, z, new[] { (0.05f, 0f), (0.095f, 0.05f) }, 7, Skin.Plaster, Shade(Pick(C(0xd8d0bc), C(0x8a5a40), C(0x6f7f7a)), R(0.9f, 1.05f)), true, 0.025f, Shade(Pick(Goods), 0.75f)); if (Half()) Cyl(x + 0.15f, 0.785f, z, 0.035f, 0.09f, 6, Skin.Tin, C(0x9a9c9a)); }
                foreach (var s in new[] { -1, 1 }) { Pole(s * (L / 2 + 0.32f), 0, 0, s * (L / 2 + 0.32f), High, 0, 0.055f, Skin.Planks, post, 6); Box(s * (L / 2 + 0.32f), 0.09f, 0, 0.36f, 0.18f, 0.36f, Skin.Concrete, C(0x9a958a)); Under(s * (L / 2 + 0.32f), 0, 0.4f, 0.4f); Solid(s * (L / 2 + 0.32f), High / 2, 0, 0.14f, High, 0.14f, 0, true); Pole(s * (L / 2 + 0.32f), High - 0.4f, 0, s * (L / 2 - 0.1f), High, 0, 0.03f, Skin.Planks, post, 4); }
                Pole(-L / 2 - 0.45f, High, 0, L / 2 + 0.45f, High, 0, 0.05f, Skin.Planks, post, 6);
                for (var k = 0; k < 3; k++)
                {
                    var x = (k - 1) * 1.4f; var y = High - R(0.5f, 0.62f); Pole(x, High, 0, x, y, 0, 0.008f, Skin.Plain, Dark, 3);
                    Lathe(x, y - 0.16f, 0, new[] { (0.2f, 0f), (0.05f, 0.16f) }, 9, Skin.Tin, Shade(Pick(Drums), 0.95f)); Glow(x, y - 0.17f, 0, 0.07f, Lights[1], 2.2f);
                }
                Tube(new[] { (-L / 2 - 0.32f, 2.3f, 0f), (-L / 2 - 0.45f, 1.2f, 0.12f), (-L / 2 - 0.35f, 0.05f, 0.3f) }, 0.01f, 3, Skin.Plain, Dark);
                Lamp(-1.2f, 0, 4.2f, Lights[1], 0.9f, 1.8f); Lamp(1.2f, 0, 4.2f, Lights[1], 0.9f, 1.8f);
                Under(0, 0, L, 1f, 0.6f); Solid(0, 0.6f, 0, L, 0.4f, W, 0, true); Blot(Mark.Stain, R(-1, 1), R(-0.9f, 0.9f), 1.2f, 1f, C(0x5a4a3a), 0.3f);
            }

            /// <summary>A hoist: two legs and a beam of painted steel, a chain block on it, and an engine down on trestles below with
            /// half of it out on the floor.</summary>
            private void Hoist()
            {
                const float L = 3f, High = 3f; var paint = Shade(Pick(C(0xd8a030), C(0xc85a2a), C(0x3f7a8a)), R(0.88f, 1.02f)); var metal = C(0x7a7c7c);
                foreach (var s in new[] { -1, 1 })
                {
                    foreach (var z in new[] { -1, 1 }) { Pole(s * L / 2, 0.1f, z * 0.85f, s * L / 2, High, z * 0.06f, 0.06f, Skin.Paint, paint, 6); Push(s * L / 2, 0.08f, z * 0.85f, Turn.Pitch(90)); Cyl(0, -0.04f, 0, 0.08f, 0.08f, 8, Skin.Plain, Dark); Pop(); Under(s * L / 2, z * 0.85f, 0.35f, 0.35f); }
                    Pole(s * L / 2, 0.7f, -0.68f, s * L / 2, 0.7f, 0.68f, 0.04f, Skin.Paint, paint, 4); Pole(s * L / 2, 0.14f, -0.85f, s * L / 2, 0.14f, 0.85f, 0.04f, Skin.Paint, paint, 4); Pole(s * L / 2, High - 0.55f, 0, s * (L / 2 - 0.5f), High, 0, 0.035f, Skin.Paint, paint, 4);
                    Solid(s * L / 2, 0.6f, 0, 0.12f, 1.2f, 1.6f, 0, true); Solid(s * L / 2, 2f, 0, 0.12f, 1.7f, 0.5f, 0, false);
                }
                Box(0, High + 0.03f, 0, L + 0.5f, 0.05f, 0.18f, Skin.Paint, paint); Box(0, High - 0.06f, 0, L + 0.5f, 0.14f, 0.05f, Skin.Paint, Shade(paint, 0.9f)); Box(0, High - 0.14f, 0, L + 0.5f, 0.04f, 0.18f, Skin.Paint, paint, 1, false, true);
                var hx = R(-0.35f, 0.35f); Box(hx, High - 0.3f, 0, 0.28f, 0.3f, 0.24f, Skin.Paint, C(0xa03028)); Pole(hx, High - 0.45f, 0, hx, 1.5f, 0, 0.016f, Skin.Steel, metal, 4); Tube(new[] { (hx + 0.13f, High - 0.4f, 0f), (hx + 0.2f, 1.3f, -0.05f), (hx + 0.27f, 1.22f, -0.05f), (hx + 0.26f, High - 0.4f, 0f) }, 0.01f, 3, Skin.Steel, metal);
                foreach (var q in new[] { -0.42f, 0.42f }) Pole(hx, 1.5f, 0, hx + q, 1.16f, 0, 0.012f, Skin.Steel, metal, 3);
                // the engine: a block, a head with its pots, a flywheel, pipes
                foreach (var q in new[] { -0.45f, 0.45f }) { Box(hx + q, 0.24f, 0, 0.12f, 0.48f, 0.8f, Skin.Planks, Shade(Wood(), 0.7f), 0.9f); }
                Box(hx, 0.7f, 0, 1.2f, 0.46f, 0.52f, Skin.Steel, C(0x5f6468)); Box(hx, 0.99f, 0, 1.1f, 0.14f, 0.36f, Skin.Paint, Shade(Pick(Drums), 0.85f)); for (var k = 0; k < 4; k++) Cyl(hx - 0.4f + k * 0.27f, 1.05f, 0, 0.07f, 0.12f, 7, Skin.Steel, metal);
                Push(hx + 0.62f, 0.68f, 0, Turn.Roll(-90)); Cyl(0, 0, 0, 0.27f, 0.07f, 12, Skin.Steel, C(0x8a8a86)); Pop(); Tube(new[] { (hx - 0.5f, 0.85f, -0.27f), (hx, 0.8f, -0.4f), (hx + 0.45f, 0.62f, -0.36f) }, 0.035f, 5, Skin.Steel, C(0x8a5a40)); Tube(new[] { (hx - 0.6f, 0.75f, 0.1f), (hx - 0.85f, 0.4f, 0.1f), (hx - 0.9f, 0.03f, -0.2f) }, 0.02f, 4, Skin.Plain, Dark);
                Solid(hx, 0.55f, 0, 1.3f, 1.05f, 0.7f, 0, true);
                // its parts on a cloth, a tray under it, tools
                Flat(-0.4f, 0.012f, -1.05f, 1.5f, 0.75f, R(-8, 8), 0, Skin.Canvas, Shade(Cloth(), 0.7f)); for (var k = 0; k < 7; k++) { var x = -1f + k * 0.2f; if (Half()) Cyl(x, 0.015f, -1.05f + R(-0.2f, 0.2f), R(0.04f, 0.08f), R(0.05f, 0.12f), 7, Skin.Steel, metal); else Box(x, 0.03f, -1.05f + R(-0.2f, 0.2f), R(0.06f, 0.2f), 0.03f, 0.05f, Skin.Steel, Iron); }
                Box(hx, 0.05f, 0, 0.8f, 0.08f, 0.5f, Skin.Tin, C(0x6a6a68)); Box(hx, 0.095f, 0, 0.72f, 0.01f, 0.42f, Skin.Plain, C(0x16130f)); Box(0.95f, 0.14f, -1.05f, 0.5f, 0.24f, 0.26f, Skin.Paint, C(0xa03028)); Box(0.95f, 0.28f, -1.05f, 0.5f, 0.04f, 0.26f, Skin.Paint, C(0x7a2420)); Solid(0.95f, 0.14f, -1.05f, 0.5f, 0.26f, 0.26f, 0, false);
                Glow(-L / 2 + 0.3f, High - 0.2f, 0, 0.09f, Lights[1], 2f); Lamp(0, -0.2f, 4.4f, Lights[1], 0.85f, 2.4f);
                Under(hx, 0, 1.3f, 0.8f, 0.7f); Blot(Mark.Oil, hx, -0.3f, 2.2f, 1.9f, C(0x1c1815), 0.6f); Solid(0, High, 0, L + 0.4f, 0.2f, 0.2f, 0, false);
            }

            /// <summary>A tree in a round basin of broken paving, seats built against it: the shade of the place.</summary>
            private void Basin()
            {
                const float B = 1.2f; var wall = Shade(Pick(C(0xa39d90), C(0xa8705a), C(0xb09a80)), R(0.9f, 1.05f)); var brick = Half(0.5); var bark = Shade(C(0x7a6350), R(0.85f, 1.1f)); var leaf = Shade(Pick(C(0x6f8a42), C(0x7f8a4c), C(0x5f7f42)), R(0.9f, 1.1f));
                Lathe(0, 0, 0, new[] { (B, 0f), (B, 0.42f), (B + 0.04f, 0.44f), (B + 0.04f, 0.5f) }, 14, brick ? Skin.Brick : Skin.Concrete, wall, true, 0.09f, C(0x6a5440)); Cyl(0, 0.36f, 0, B - 0.07f, 0.06f, 14, Skin.Earth, C(0x6a5440));
                for (var k = 0; k < 3; k++) { var a = k * 120 + R(-10, 10); In((float)Math.Sin(a * Math.PI / 180) * 1.42f, 0, (float)Math.Cos(a * Math.PI / 180) * 1.42f, a, () => { Box(0, 0.43f, 0, 1.15f, 0.05f, 0.36f, Skin.Timber, Wood()); foreach (var s in new[] { -0.42f, 0.42f }) Box(s, 0.2f, 0, 0.09f, 0.4f, 0.28f, Skin.Planks, Shade(Wood(), 0.7f)); Solid(0, 0.35f, 0, 1.1f, 0.14f, 0.34f, 0, true); }); }
                // the trunk forks low; the crown is thin enough to see the ground through
                float tx = R(-0.18f, 0.18f), tz = R(-0.18f, 0.18f); Tube(new[] { (0f, 0.36f, 0f), (tx * 0.4f, 0.95f, tz * 0.4f), (tx, 1.5f, tz) }, 0.085f, 7, Skin.Bark, bark);
                for (var k = 0; k < 5; k++)
                {
                    var a = k * 1.257f + R(-0.25f, 0.25f); float r = R(0.55f, 0.85f), y = R(2f, 2.5f), x = tx + r * (float)Math.Cos(a), z = tz + r * (float)Math.Sin(a);
                    Tube(new[] { (tx, 1.42f, tz), (tx + (x - tx) * 0.5f, 1.4f + (y - 1.4f) * 0.62f, tz + (z - tz) * 0.5f), (x, y, z) }, 0.035f, 4, Skin.Bark, bark);
                    for (var q = 0; q < 7; q++) { var s = R(0.5f, 0.78f); Card(x + R(-0.42f, 0.42f), y - 0.45f + R(-0.15f, 0.3f), z + R(-0.42f, 0.42f), s, s * R(0.8f, 1f), R(0, 360), Skin.Leaf, Shade(leaf, R(0.78f, 1.15f)), _r.Int(0, 3), R(-55, 55)); }
                }
                for (var q = 0; q < 6; q++) { var s = R(0.5f, 0.75f); Card(tx + R(-0.4f, 0.4f), 2.15f + R(0, 0.35f), tz + R(-0.4f, 0.4f), s, s * 0.9f, R(0, 360), Skin.Leaf, Shade(leaf, R(0.95f, 1.2f)), _r.Int(0, 3), R(-50, 50)); }
                for (var k = 0; k < 9; k++) { var a = k * 0.7f; float x = 0.82f * (float)Math.Cos(a), z = 0.82f * (float)Math.Sin(a), h = R(0.22f, 0.42f); Card(x, 0.4f, z, h * 1.3f, h, R(0, 360), Half(0.6) ? Skin.Leaf : Skin.Grass, Shade(Pick(Greens), R(0.9f, 1.15f)), _r.Int(0, 3), R(-14, 14)); if (Half(0.5)) Lump(x + R(-0.1f, 0.1f), 0.4f + h * 0.7f, z + R(-0.1f, 0.1f), 0.045f, 0.03f, 0.045f, 0, Skin.Plain, Pick(C(0xd8503a), C(0xe0b040), C(0xd87aa0), C(0xe8e0d0)), 5, 2); }
                Blot(Mark.Leaves, 0.6f, -0.5f, 3.4f, 3f, C(0x8a7a44), 0.55f); Under(0, 0, B * 2, B * 2, 0.7f); Blot(Mark.Contact, 0, 0, 4.2f, 4.2f, C(0x2a2a1c), 0.28f);
                Solid(0, 0.25f, 0, B * 1.75f, 0.5f, B * 1.75f, 0, true); Solid(0, 0.25f, 0, B * 1.75f, 0.5f, B * 1.75f, 45, true); Solid(tx * 0.5f, 1f, tz * 0.5f, 0.18f, 1.2f, 0.18f, 0, true); Solid(tx, 2.25f, tz, 1.5f, 0.5f, 1.5f, 0, false, true);
            }

            /// <summary>A car where it stopped: stripped, sunk on its rims, weeds up through it.</summary>
            private void CarWreck()
            {
                const float L = 4.1f, W = 1.62f; var burnt = Half(0.35); var paint = burnt ? C(0x7a5444) : Shade(Pick(Drums), R(0.6f, 0.85f)); var rust = Shade(C(0x86583f), R(0.85f, 1.15f)); var van = Half(0.25); var glass = C(0x20282a);
                Push(0, R(-0.03f, 0.02f), 0, Turn.Roll(R(-2.5f, 2.5f)) * Turn.Pitch(R(-1.5f, 1.5f)));
                // sills, wings and doors in one, then bonnet and boot, then the cabin with its posts
                Box(0, 0.42f, 0, L, 0.4f, W, Skin.Paint, paint); Box(0, 0.7f, 0, L - 0.08f, 0.18f, W, Skin.Paint, Shade(paint, 0.96f), 0.95f); Box(0, 0.25f, 0, L - 0.3f, 0.12f, W - 0.2f, Skin.Steel, Dark);
                float c0 = van ? -L / 2 + 0.1f : -L / 2 + 0.75f, c1 = L / 2 - (van ? 1.05f : 1.3f), high = van ? 0.98f : 0.6f, cm = (c0 + c1) / 2, cl = c1 - c0;
                Box(cm, 0.78f + high / 2, 0, cl - 0.12f, high - 0.06f, W - 0.16f, Skin.Plain, glass, 0.85f); Box(cm, 0.78f + high, 0, cl * 0.86f, 0.06f, (W - 0.1f) * 0.87f, Skin.Paint, burnt ? rust : Shade(paint, 1.05f));
                foreach (var s in new[] { -1, 1 }) foreach (var e in new[] { -1f, 0f, 1f }) Pole(cm + e * (cl / 2 - 0.05f), 0.76f, s * (W / 2 - 0.06f), cm + e * (cl / 2 - 0.05f) * 0.86f, 0.78f + high, s * (W / 2 - 0.06f) * 0.86f, 0.035f, Skin.Paint, paint, 4);
                for (var k = 0; k < 5; k++) { var s = Half() ? 1 : -1; Box(R(-L / 2 + 0.4f, L / 2 - 0.4f), R(0.35f, 0.6f), s * (W / 2 + 0.003f), R(0.3f, 0.7f), R(0.14f, 0.3f), 0.015f, Skin.Paint, Shade(rust, R(0.85f, 1.15f))); }
                // the bonnet: shut and rusted, or up with nothing under it
                if (Half(0.45)) { Box((c1 + L / 2) / 2, 0.76f, 0, L / 2 - c1 - 0.16f, 0.05f, W - 0.3f, Skin.Plain, Dark); Push(c1 + 0.06f, 0.82f, 0, Turn.Roll(58)); Box((L / 2 - c1) / 2, 0, 0, L / 2 - c1 - 0.05f, 0.03f, W - 0.2f, Skin.Paint, rust, 1, false, true); Pop(); }
                else Flat((c1 + L / 2) / 2, 0.797f, 0, L / 2 - c1 - 0.2f, W - 0.35f, 0, 0, Skin.Paint, Shade(rust, 1.05f));
                foreach (var s in new[] { -1, 1 }) { Box(s * (L / 2 + 0.03f), 0.42f, 0, 0.08f, 0.13f, W - 0.06f, Skin.Steel, Iron); foreach (var z in new[] { -1, 1 }) Box(s * (L / 2 + 0.005f), 0.62f, z * (W / 2 - 0.22f), 0.02f, 0.13f, 0.22f, Skin.Plain, s > 0 ? C(0x5a5a52) : C(0x6a2a20)); }
                foreach (var x in new[] { -L / 2 + 0.78f, L / 2 - 0.8f }) foreach (var s in new[] { -1, 1 })
                { Box(x, 0.36f, s * (W / 2 + 0.004f), 0.74f, 0.4f, 0.015f, Skin.Plain, Dark, 0.7f); if (Half(0.4)) Tyre(x, 0.27f, s * (W / 2 - 0.09f), Turn.Pitch(90)); else { Push(x, 0.22f, s * (W / 2 - 0.06f), Turn.Pitch(90)); Cyl(0, -0.05f, 0, 0.19f, 0.1f, 9, Skin.Steel, C(0x7a5a48)); Pop(); } }
                Pop();
                // what came off it, and what grew
                Tyre(R(-1.2f, 1.2f), 0.11f, -W / 2 - 0.5f, Turn.None); if (Half(0.6)) { Push(R(-0.8f, 0.8f), 0.06f, W / 2 + 0.55f, Turn.Yaw(R(0, 360)) * Turn.Pitch(4)); Box(0, 0, 0, 0.95f, 0.05f, 0.6f, Skin.Paint, Shade(paint, 0.9f), 0.92f); Pop(); }
                for (var k = 0; k < 9; k++) { var s = Half() ? 1 : -1; Weed(R(-L / 2 - 0.2f, L / 2 + 0.2f), s * (W / 2 + R(0.02f, 0.3f))); }
                for (var k = 0; k < 6; k++) Chunk(R(-L / 2, L / 2), 0.02f, R(-1f, 1f) * (W / 2 + 0.4f), R(0.04f, 0.1f), 0.03f, R(0.04f, 0.1f), Skin.Plain, C(0x9ab0ac));
                Blot(Mark.Drift, 0.3f, W / 2 + 0.2f, 3.2f, 1.6f, C(0xb8a07c), 0.7f); if (burnt) Blot(Mark.Soot, 0, 0, L + 0.8f, W + 1.2f, C(0x1a1614), 0.55f); Under(0, 0, L, W, 0.85f);
                Solid(0, 0.42f, 0, L, 0.78f, W, 0, true); Solid(cm, 0.8f + high / 2, 0, cl * 0.92f, high, W * 0.88f, 0, true);
            }
        }
    }
}
