using System;

namespace SecondFace.Core.World
{
    public static partial class DressKit
    {
        /// <summary>What one place has and no other (its landmark), and what is left of a ruin's work: the one thing in it that says
        /// what it was.</summary>
        private sealed partial class Maker
        {
            /// <summary>The trailer of a lorry on its side, half in the drift: its flank uppermost and holed, its roof torn off the ribs
            /// (−z) with the load come out, its axles and flat tyres behind (+z), one door on the ground.</summary>
            private void Trailer()
            {
                const float L = 9.2f, H = 2.36f, D = 2.5f; const int Bays = 9; var paint = Shade(Pick(C(0x3f7a8a), C(0xc0683a), C(0x5f7f56)), R(0.92f, 1.04f)); var pale = C(0xd6cdb8); var rust = C(0x8a5c44); var salt = C(0xe4dfd2);
                Push(0, 0, 0, Turn.Roll(1.2f)); var gone = _r.Int(1, 3);
                // the floor it lies on, the bed that was its floor, the far end
                Box(0, 0.05f, 0, L, 0.08f, D, Skin.Tin, Shade(paint, 0.5f)); Box(0, H / 2, D / 2 - 0.03f, L, H - 0.1f, 0.06f, Skin.Planks, C(0x6a5c4c)); Box(-L / 2 + 0.03f, H / 2, 0, 0.06f, H - 0.1f, D - 0.05f, Skin.Paint, Shade(pale, 0.9f));
                for (var k = 0; k <= Bays; k++)
                {
                    var x = -L / 2 + 0.04f + k * (L - 0.08f) / Bays;
                    Box(x, H - 0.03f, 0, 0.07f, 0.09f, D, Skin.Steel, Iron); Box(x, H / 2, -D / 2 + 0.03f, 0.07f, H, 0.07f, Skin.Steel, k % 3 == 1 ? rust : Iron);
                    if (k == Bays) break; var mid = x + (L - 0.08f) / Bays / 2; var wide = (L - 0.08f) / Bays - 0.04f; var hole = k == gone || k == gone + 4;
                    // its flank: a band of the firm's colour, a stripe, the paint gone in patches; two sheets of it are out
                    if (!hole) { Box(mid, H + 0.015f, -D * 0.2f, wide + 0.03f, 0.03f, D * 0.6f, Skin.Paint, Shade(paint, R(0.93f, 1.05f))); Box(mid, H + 0.015f, D * 0.3f, wide + 0.03f, 0.03f, D * 0.4f, Skin.Paint, Shade(pale, R(0.93f, 1.03f))); Box(mid, H + 0.022f, D * 0.085f, wide + 0.05f, 0.03f, 0.16f, Skin.Paint, C(0x9c4a30)); if (Half(0.6)) Flat(mid, H + 0.04f, R(-0.9f, 0.9f), R(0.3f, 0.8f), R(0.3f, 0.7f), R(-20, 20), 0, Skin.Rust, Own); }
                    else { Push(mid + 0.1f, H + 0.13f, 0.5f, Turn.Roll(-14)); Box(0, 0, 0, wide, 0.03f, 1.3f, Skin.Paint, Shade(paint, 0.94f), 1, false, true); Pop(); }
                    // what is left of the roof
                    if (k is 0 or 1 || k > Bays - 3) Box(mid, H * (k == 1 ? 0.72f : 0.5f), -D / 2, wide, H * (k == 1 ? 0.5f : 0.94f), 0.025f, Skin.Tin, C(0xa8a49a));
                    else if (k == 4) { Push(mid, 0.5f, -D / 2 - 0.42f, Turn.Pitch(-48)); Box(0, 0, 0, wide * 1.6f, 0.025f, 1.25f, Skin.Tin, C(0xa8a49a), 1, false, true); Pop(); }
                }
                foreach (var y in new[] { 0.06f, H - 0.06f }) Box(0, y, -D / 2 + 0.02f, L, 0.1f, 0.1f, Skin.Steel, Iron);
                // under it: two long rails, their crosspieces, the legs, the axles stood on end with their tyres
                foreach (var y in new[] { 0.75f, 1.6f }) Box(0.2f, y, D / 2 + 0.12f, L - 0.6f, 0.12f, 0.24f, Skin.Steel, C(0x4a4642));
                for (var k = 0; k < 6; k++) Box(-L / 2 + 1f + k * 1.5f, H / 2, D / 2 + 0.05f, 0.08f, H - 0.2f, 0.1f, Skin.Steel, C(0x55504a));
                foreach (var y in new[] { 0.6f, 1.75f }) { Pole(-2.7f, y, D / 2 + 0.2f, -2.5f, y, D / 2 + 1f, 0.05f, Skin.Steel, Iron, 5); Box(-2.5f, y, D / 2 + 1.02f, 0.24f, 0.24f, 0.04f, Skin.Steel, Iron); }
                foreach (var x in new[] { 2.35f, 3.5f })
                {
                    Pole(x, 0.2f, D / 2 + 0.55f, x, H - 0.05f, D / 2 + 0.55f, 0.075f, Skin.Rust, Own, 6);
                    foreach (var y in new[] { 0.02f, H - 0.5f }) { Lathe(x, y, D / 2 + 0.55f, new[] { (0.4f, 0f), (0.5f, 0.06f), (0.5f, 0.2f), (0.42f, 0.26f) }, 13, Skin.Plain, C(0x2b2927)); if (y > 1 || Half()) Lathe(x + 0.02f, y + 0.27f, D / 2 + 0.55f, new[] { (0.41f, 0f), (0.49f, 0.06f), (0.49f, 0.19f), (0.4f, 0.24f) }, 11, Skin.Plain, C(0x302e2b)); Cyl(x, y + 0.27f + (y > 1 ? 0.21f : 0), D / 2 + 0.55f, 0.24f, 0.05f, 9, Skin.Rust, Own); }
                }
                Box(2.9f, H / 2, D / 2 + 0.34f, 1.9f, H - 0.5f, 0.08f, Skin.Steel, C(0x4f4a44));
                // its doors: one still on, one down
                Box(L / 2 + 0.02f, H * 0.74f, 0.1f, 0.06f, H * 0.5f, D - 0.2f, Skin.Paint, Shade(pale, 0.95f)); foreach (var z in new[] { -0.7f, 0.8f }) Pole(L / 2 + 0.07f, H * 0.5f, z, L / 2 + 0.07f, H * 0.98f, z, 0.025f, Skin.Steel, Iron, 4);
                Pop();
                Push(L / 2 + 0.85f, 0.1f, -0.35f, Turn.Yaw(R(8, 22)) * Turn.Roll(4)); Box(0, 0, 0, 1.15f, 0.06f, 2.2f, Skin.Paint, Shade(pale, 0.9f)); foreach (var x in new[] { -0.3f, 0.3f }) Pole(x, 0.05f, -1f, x, 0.05f, 1f, 0.022f, Skin.Steel, rust, 4); Pop();
                // the load, in it and out of it
                for (var k = 0; k < 4; k++) Crate(-L / 2 + 1.9f + k * 1.3f, 0.1f, R(0.1f, 0.6f), R(0.5f, 0.75f), R(0.4f, 0.8f), R(0.5f, 0.7f), R(-20, 20));
                for (var k = 0; k < 4; k++) { float x = -1.9f + k * 1.25f + R(-0.2f, 0.2f), z = -D / 2 - R(0.35f, 0.95f); if (k % 2 == 0) { Crate(x, 0, z, R(0.5f, 0.66f), R(0.38f, 0.5f), R(0.45f, 0.55f), R(-40, 40)); Solid(x, 0.2f, z, 0.5f, 0.4f, 0.45f, 0, true); } else { Push(x, 0.29f, z, Turn.Yaw(R(-50, 50)) * Turn.Pitch(90)); Cyl(0, -0.44f, 0, 0.28f, 0.88f, 11, Skin.Paint, Shade(Pick(Drums), 0.9f)); Pop(); Solid(x, 0.28f, z, 0.55f, 0.5f, 0.6f, 0, true); } }
                for (var k = 0; k < 7; k++) { float x = R(-2.8f, 2.9f), z = -D / 2 - R(0.3f, 1.35f); Lump(x, 0.1f, z, R(0.24f, 0.34f), R(0.09f, 0.13f), R(0.17f, 0.22f), R(0, 180), Skin.Burlap, Shade(C(0xc4b08a), R(0.85f, 1.1f)), 7, 2); }
                // the drift it lies in
                Mound(-L / 2 + 0.1f, 0.4f, 1.3f, 1.7f, 0.85f, Skin.Earth, salt, 11); Mound(0.4f, D / 2 + 0.5f, 2.1f, 0.8f, 0.55f, Skin.Earth, salt, 11); Mound(L / 2 - 0.9f, D / 2 + 1.35f, 1.4f, 0.7f, 0.35f, Skin.Earth, salt, 9); Mound(3.4f, -D / 2 - 0.35f, 1.3f, 0.6f, 0.4f, Skin.Earth, salt, 9);
                Blot(Mark.Drift, -0.5f, 1.2f, L + 2.4f, 4.4f, salt, 0.85f, 0); Blot(Mark.Drift, 1.5f, -1.9f, L * 0.7f, 2.2f, salt, 0.6f, 0); Under(0, 0, L, D, 0.8f); Under(2.9f, D / 2 + 0.55f, 2.3f, 1.1f, 0.6f);
                Solid(0, H / 2, 0, L, H, D, 0, true); Solid(2.9f, H / 2, D / 2 + 0.55f, 2.2f, H, 1f, 0, true); Solid(L / 2 + 0.85f, 0.08f, -0.35f, 1.1f, 0.16f, 2.1f, 0, false); Solid(-2.5f, H / 2, D / 2 + 0.6f, 0.3f, H * 0.8f, 0.9f, 0, true);
            }

            /// <summary>A sorting drum: spoil goes up the ramp to its hopper by the barrow, turns down a long sieve on rollers, and falls out
            /// in heaps by its size, fine to coarse; the last of it is picked over on a table at its mouth.</summary>
            private void Trommel()
            {
                const float L = 4.6f, Ra = 0.72f, Y0 = 2.35f, Y1 = 1.62f; var paint = Shade(Pick(C(0xd8a030), C(0xc85a2a)), R(0.9f, 1f)); var steel = C(0x8a8a86); float Mid(float x) => Y0 + (Y1 - Y0) * (x + L / 2) / L; var tilt = (float)(Math.Atan2(Y0 - Y1, L) * 180 / Math.PI);
                // the drum: hoops, staves, the net between them
                Push(0, (Y0 + Y1) / 2, 0, Turn.Roll(-tilt)); Push(0, 0, 0, Turn.Roll(-90));
                for (var k = 0; k < 6; k++) { var y = -L / 2 + k * L / 5; Lathe(0, y - 0.06f, 0, new[] { (Ra + 0.02f, 0f), (Ra + 0.02f, 0.12f) }, 16, Skin.Paint, k is 1 or 4 ? paint : Shade(steel, 0.8f), false); }
                for (var k = 0; k < 12; k++) { var a = k * Math.PI / 6; Pole(Ra * (float)Math.Cos(a), -L / 2, Ra * (float)Math.Sin(a), Ra * (float)Math.Cos(a), L / 2, Ra * (float)Math.Sin(a), 0.026f, Skin.Rust, Own, 4); }
                Sheet(1, 16, (u, v) => { var a = v * 2 * Math.PI; return (Ra * 0.985f * (float)Math.Cos(a), (u - 0.5f) * L, Ra * 0.985f * (float)Math.Sin(a)); }, L, 4.4f, Skin.Net, (u, v) => C(0x6a625a), null, true);
                Lathe(0, -L / 2, 0, new[] { (Ra * 0.3f, 0f), (Ra * 0.62f, 0.3f), (Ra * 0.5f, L * 0.5f), (Ra * 0.34f, L) }, 9, Skin.Rubble, C(0x7a6a58)); Pop(); Pop();
                // its frame: two sills, four pairs of legs, a rail along each side, rollers under the hoops
                foreach (var s in new[] { -1, 1 })
                {
                    Pole(-L / 2 - 0.3f, 0.09f, s * 1.02f, L / 2 + 0.3f, 0.09f, s * 1.02f, 0.07f, Skin.Paint, Shade(paint, 0.85f), 4); Pole(-L / 2 - 0.1f, Mid(-L / 2) - 0.62f, s * 0.86f, L / 2 + 0.1f, Mid(L / 2) - 0.62f, s * 0.86f, 0.06f, Skin.Paint, paint, 4);
                    for (var k = 0; k < 4; k++) { var x = -L / 2 + 0.2f + k * (L - 0.4f) / 3; Pole(x, 0.05f, s * 1.02f, x, Mid(x) - 0.62f, s * 0.86f, 0.055f, Skin.Paint, paint, 4); Under(x, s * 1.02f, 0.25f, 0.25f); }
                    foreach (var x in new[] { -L * 0.3f, L * 0.3f }) { Push(x, Mid(x) - 0.5f, s * 0.6f, Turn.Roll(-90)); Cyl(0, -0.12f, 0, 0.12f, 0.24f, 9, Skin.Plain, Dark); Pop(); }
                }
                foreach (var x in new[] { -L / 2 + 0.2f, L / 2 - 0.2f }) Box(x, 0.35f, 0, 0.09f, 0.09f, 2.1f, Skin.Paint, Shade(paint, 0.85f));
                // the hopper at its head, and the ramp up to it
                Push(-L / 2 - 0.62f, Y0 + 0.52f, 0, Turn.Pitch(180)); Box(0, 0, 0, 1.25f, 0.72f, 1.5f, Skin.Paint, Shade(paint, 0.92f), 0.52f); Pop(); Box(-L / 2 - 0.62f, Y0 + 0.86f, 0, 1.12f, 0.05f, 1.36f, Skin.Rubble, C(0x8a7a66)); Mound2(-L / 2 - 0.62f, Y0 + 0.86f, 0, 0.5f, 0.6f, 0.22f, C(0x8a7a66));
                foreach (var s in new[] { -1, 1 }) foreach (var x in new[] { -L / 2 - 1.1f, -L / 2 - 0.2f }) Pole(x, 0, s * 0.7f, x, Y0 + 0.3f, s * 0.62f, 0.05f, Skin.Planks, Shade(Wood(), 0.8f), 4);
                const float Rl = 3.3f; Push(-L / 2 - 1.25f - Rl / 2 * 0.86f, (Y0 + 0.2f) / 2 + 0.1f, 0, Turn.Roll((float)(Math.Atan2(Y0 + 0.2f, Rl * 0.86f) * 180 / Math.PI))); var slope = (float)Math.Sqrt((Y0 + 0.2f) * (Y0 + 0.2f) + Rl * Rl * 0.74f);
                for (var k = 0; k < 4; k++) Box(0, 0, -0.42f + k * 0.28f, slope, 0.05f, 0.26f, Skin.Planks, Shade(Wood(), R(0.85f, 1.1f)), 1, true, true); for (var k = 0; k < 7; k++) Box(-slope / 2 + 0.35f + k * (slope - 0.6f) / 6, 0.04f, 0, 0.05f, 0.04f, 1f, Skin.Planks, Shade(Wood(), 0.7f)); Pop();
                foreach (var s in new[] { -1, 1 }) Pole(-L / 2 - 1.25f - Rl * 0.43f, 0, s * 0.45f, -L / 2 - 1.25f - Rl * 0.43f, (Y0 + 0.2f) / 2 + 0.05f, s * 0.45f, 0.045f, Skin.Planks, Shade(Wood(), 0.75f), 4);
                // what turns it: an engine on the sill, a belt up to the hoop
                Box(-0.85f, 0.4f, 1.42f, 0.8f, 0.5f, 0.5f, Skin.Paint, C(0x4f7a4a)); Box(-0.85f, 0.7f, 1.42f, 0.5f, 0.14f, 0.36f, Skin.Steel, Iron); Pole(-1.15f, 0.65f, 1.5f, -1.15f, 1.35f, 1.5f, 0.03f, Skin.Rust, Own, 5); Push(-0.85f, 0.45f, 1.12f, Turn.Pitch(90)); Cyl(0, -0.03f, 0, 0.17f, 0.07f, 10, Skin.Steel, steel); Pop();
                Tube(new[] { (-0.7f, 0.45f, 1.1f), (-0.62f, 1.3f, 0.95f), (-0.6f, 2.05f, 0.76f) }, 0.022f, 4, Skin.Plain, Dark); Tube(new[] { (-1f, 0.45f, 1.1f), (-1.06f, 1.3f, 0.95f), (-1.08f, 2.15f, 0.76f) }, 0.022f, 4, Skin.Plain, Dark);
                // the heaps: dust, gravel, then what is worth a look
                Mound(-1.45f, 0, 0.85f, 1f, 0.72f, Skin.Earth, C(0xc0ab88), 11); Mound(0.35f, 0.05f, 0.85f, 0.95f, 0.6f, Skin.Rubble, C(0x8f8880), 11); for (var k = 0; k < 7; k++) Chunk(0.35f + R(-0.8f, 0.8f), R(0.06f, 0.3f), R(-0.7f, 0.7f), R(0.1f, 0.2f), R(0.08f, 0.14f), R(0.1f, 0.2f), Skin.Concrete, C(0x9a948a));
                Mound(L / 2 + 0.65f, -0.05f, 0.95f, 1f, 0.66f, Skin.Rust, Own, 11); for (var k = 0; k < 12; k++) { float a = R(0, 6.28f), d = R(0.2f, 0.95f); Push(L / 2 + 0.65f + d * (float)Math.Cos(a), 0.6f * (1 - d * 0.85f) + 0.08f, d * (float)Math.Sin(a), Turn.Yaw(R(0, 360)) * Turn.Roll(R(-30, 30))); if (k % 3 == 0) Box(0, 0, 0, R(0.3f, 0.6f), 0.02f, R(0.25f, 0.4f), Skin.Paint, Shade(Pick(Drums), 0.95f), 1, false, true); else if (k % 3 == 1) Box(0, 0, 0, R(0.3f, 0.55f), 0.06f, 0.06f, Skin.Steel, steel); else Chunk(0, 0, 0, R(0.18f, 0.32f), R(0.12f, 0.22f), R(0.16f, 0.28f), Skin.Steel, Iron, 0.12f); Pop(); }
                // the pickers' table beside its mouth, a lamp over it
                Box(1.75f, 0.76f, -1.6f, 1.7f, 0.05f, 0.62f, Skin.Planks, Wood(), 1, true); foreach (var x in new[] { 1.0f, 2.5f }) foreach (var z in new[] { -1.83f, -1.37f }) Box(x, 0.37f, z, 0.06f, 0.74f, 0.06f, Skin.Planks, Shade(Wood(), 0.8f)); for (var k = 0; k < 8; k++) Box(R(1.05f, 2.45f), 0.8f, R(-1.8f, -1.4f), R(0.06f, 0.2f), R(0.03f, 0.08f), R(0.05f, 0.14f), Pick(Skin.Steel, Skin.Paint, Skin.Plain), Pick(Drums));
                Pole(2.75f, 0, -1.3f, 2.75f, 2.5f, -1.3f, 0.04f, Skin.Planks, Shade(Wood(), 0.8f), 5); Pole(2.75f, 2.45f, -1.3f, 2.2f, 2.45f, -1.5f, 0.02f, Skin.Steel, Iron, 4); Glow(2.2f, 2.36f, -1.5f, 0.11f, Lights[1], 2.2f); Lamp(2.0f, -1.5f, 4.6f, Lights[1], 0.95f, 2.3f);
                Blot(Mark.Drift, -1.2f, 0.2f, 4f, 3.6f, C(0xc0ab88), 0.8f); Blot(Mark.Gravel, 1.2f, 0, 3.6f, 3.2f, C(0x8f8880), 0.7f); Blot(Mark.Oil, -0.85f, 1.5f, 1.6f, 1.1f, C(0x1c1815), 0.6f); Under(0, 0, L, 2f, 0.6f);
                Solid(0, 0.24f, 0, L + 0.3f, 0.48f, 2f, 0, true); for (var k = 0; k < 5; k++) { var x = -L * 0.4f + k * L * 0.2f; Solid(x, Mid(x) + 0.03f, 0, L * 0.2f, 0.98f, 0.94f, 0, false); }
                Solid(-L / 2 - 0.65f, 1.6f, 0, 1.2f, 3.2f, 1.5f, 0, true); Solid(-L / 2 - 1.25f - Rl * 0.33f, 0.8f, 0, Rl * 0.6f, 1.6f, 1f, 0, true); Solid(L / 2 + 0.65f, 0.3f, 0, 1.4f, 0.6f, 1.4f, 0, true); Solid(-0.85f, 0.45f, 1.42f, 0.8f, 0.9f, 0.5f, 0, true); Solid(1.75f, 0.4f, -1.6f, 1.65f, 0.8f, 0.6f, 0, true); Solid(2.75f, 1.2f, -1.3f, 0.1f, 2.5f, 0.1f, 0, true);
            }

            /// <summary>A heap on something above the ground.</summary>
            private void Mound2(float x, float y, float z, float rx, float rz, float h, Rgb tint) { Push(x, y, z); Mound(0, 0, rx, rz, h, Skin.Rubble, tint, 8); Pop(); }

            /// <summary>A filling station's island: one pump on its feet with its hose out, one down across the kerb, the roof come down off
            /// one of its columns and lying aslant.</summary>
            private void Forecourt()
            {
                const float L = 4.4f; var red = Shade(Pick(C(0xb0402f), C(0x2f6a8f), C(0x4f7a4a)), R(0.9f, 1.02f)); var cream = C(0xd8cfba); var stone = C(0xb4aea2);
                Box(0, 0.08f, 0, L, 0.16f, 1.1f, Skin.Concrete, stone, 0.98f); foreach (var s in new[] { -1, 1 }) Box(0, 0.09f, s * 0.53f, L - 0.1f, 0.15f, 0.06f, Skin.Paint, C(0xc8a040));
                // the pump that stands
                void Pump(bool up)
                {
                    Box(0, 0.12f, 0, 0.62f, 0.24f, 0.42f, Skin.Steel, Iron); Box(0, 0.72f, 0, 0.58f, 0.96f, 0.38f, Skin.Paint, red); Box(0, 1.36f, 0, 0.6f, 0.34f, 0.4f, Skin.Paint, cream); Box(0, 1.37f, -0.2f, 0.42f, 0.2f, 0.02f, Skin.Plain, C(0x23282a)); Box(0, 0.8f, -0.195f, 0.36f, 0.5f, 0.015f, Skin.Paint, Shade(cream, 0.9f)); Box(0.32f, 0.95f, 0, 0.06f, 0.24f, 0.14f, Skin.Steel, Iron);
                    Tube(up ? new[] { (0.33f, 1.15f, 0f), (0.62f, 0.95f, -0.1f), (0.7f, 0.2f, -0.35f), (0.55f, 0.03f, -0.95f), (0.95f, 0.02f, -1.2f) } : new[] { (0.33f, 1.15f, 0f), (0.55f, 0.9f, 0.05f), (0.5f, 0.5f, 0.1f), (0.33f, 0.4f, 0f) }, 0.022f, 5, Skin.Plain, Dark);
                }
                Push(-1.25f, 0.16f, 0, Turn.Yaw(R(-4, 4)) * Turn.Roll(R(-3, 3))); Pump(true); Pop(); Solid(-1.25f, 0.9f, 0, 0.6f, 1.5f, 0.4f, 0, true); Under(-1.25f, 0, 0.7f, 0.5f);
                Push(0.35f, 0.36f, -0.1f, Turn.Yaw(R(16, 30)) * Turn.Pitch(-88)); Push(0, -0.75f, 0); Pump(false); Pop(); Pop(); Solid(0.35f, 0.35f, -0.1f, 0.6f, 0.6f, 1.5f, 22, true); Box(0.35f, 0.19f, 0.12f, 0.56f, 0.06f, 0.36f, Skin.Rust, Own);
                // the roof: one end still on its column, the other on the ground
                const float Wide = 3.7f, Deep = 2.5f, High = 2.2f; Pole(-0.35f, 0.1f, 0.85f, -0.35f, High, 0.85f, 0.09f, Skin.Paint, cream, 7); Under(-0.35f, 0.85f, 0.4f, 0.4f); Solid(-0.35f, 1.1f, 0.85f, 0.2f, 2.2f, 0.2f, 0, true);
                Push(1.12f, High / 2 + 0.06f, 0.95f, Turn.Roll(-(float)(Math.Asin(Math.Min(0.94, High / Wide)) * 180 / Math.PI)));
                Box(0, 0, 0, Wide, 0.16f, Deep, Skin.Paint, cream, 1, false, true); foreach (var s in new[] { -1, 1 }) Box(0, 0, s * (Deep / 2 + 0.01f), Wide + 0.02f, 0.26f, 0.03f, Skin.Paint, red); foreach (var s in new[] { -1, 1 }) Box(s * (Wide / 2 + 0.01f), 0, 0, 0.03f, 0.26f, Deep, Skin.Paint, red);
                for (var k = 0; k < 5; k++) Flat(R(-1.1f, 1.1f), 0.085f, R(-0.9f, 0.9f), R(0.3f, 0.8f), R(0.25f, 0.6f), R(-30, 30), 0, Skin.Rust, Own); Pop();
                // (in steps under the slope: what casts must not stand up through it)
                Solid(0.45f, 0.58f, 0.95f, 0.95f, 1.16f, Deep, 0, true); Solid(1.3f, 0.29f, 0.95f, 0.8f, 0.58f, Deep, 0, true); Solid(1.88f, 0.17f, 0.95f, 0.36f, 0.34f, Deep, 0, true); Solid(-0.15f, 1.72f, 0.95f, 0.45f, 0.1f, Deep, 0, false); Solid(0.45f, 1.28f, 0.95f, 0.8f, 0.1f, Deep, 0, false);
                foreach (var s in new[] { -1, 1 }) { Push(s * (L / 2 + 0.12f), 0, -0.2f, Turn.Roll(s * -R(0, 14))); Cyl(0, 0, 0, 0.06f, 0.75f, 7, Skin.Paint, C(0xc8a040)); Pop(); }
                for (var k = 0; k < 9; k++) Chunk(R(-0.2f, 2.4f), 0.05f, R(-1f, 1.9f), R(0.08f, 0.22f), R(0.06f, 0.12f), R(0.08f, 0.2f), Skin.Concrete, stone); for (var k = 0; k < 7; k++) Weed(R(-L / 2, L / 2), (Half() ? -1 : 1) * R(0.62f, 0.8f));
                Blot(Mark.Oil, -1.1f, -0.9f, 1.8f, 1.2f, C(0x1c1815), 0.6f); Under(0, 0, L, 1.1f, 0.4f); Under(1.3f, 0.95f, 2.8f, Deep, 0.6f); Solid(0, 0.08f, 0, L, 0.16f, 1.1f, 0, false);
            }

            /// <summary>A tractor sunk to its axle on one side: the big wheels behind, the bonnet off its engine, a seat on a spring, the
            /// weeds up through it.</summary>
            private void Tractor()
            {
                var paint = Shade(Pick(C(0xb0402f), C(0x4f7a4a), C(0x3f6f8a)), R(0.86f, 1f)); var rust = C(0x9a6a4c); var tyre = C(0x2d2b29); Push(0, -0.04f, 0, Turn.Roll(R(-2, 2)) * Turn.Pitch(R(3, 6)));
                // (its nose to −x) the engine, the gearbox, the bonnet over them
                Box(-0.75f, 0.72f, 0, 1.5f, 0.4f, 0.4f, Skin.Steel, C(0x5a5650)); Box(0.45f, 0.72f, 0, 1.1f, 0.46f, 0.5f, Skin.Rust, Own); Box(-0.72f, 1.06f, 0, 1.45f, 0.34f, 0.5f, Skin.Paint, paint, 0.9f); Box(-0.72f, 1.235f, 0, 1.3f, 0.02f, 0.4f, Skin.Paint, Shade(paint, 1.06f)); Box(-1.47f, 0.93f, 0, 0.06f, 0.62f, 0.5f, Skin.Steel, Iron); Box(-1.505f, 0.93f, 0, 0.02f, 0.5f, 0.38f, Skin.Plain, Dark);
                for (var k = 0; k < 4; k++) Flat(R(-1.3f, -0.1f), 1.25f, R(-0.12f, 0.12f), R(0.2f, 0.45f), R(0.12f, 0.25f), R(-20, 20), 0, Skin.Rust, Own); Pole(-0.95f, 1.2f, 0.13f, -0.95f, 1.85f, 0.13f, 0.035f, Skin.Rust, Own, 6); Pole(-0.95f, 1.85f, 0.13f, -0.86f, 1.95f, 0.13f, 0.03f, Skin.Rust, Own, 6);
                // the wheels: the great ones with their lugs, one of the small ones flat
                void Wheel(float x, float z, float r, float w, bool lugs)
                {
                    foreach (var s in new[] { -1, 1 }) { Push(x, r - 0.02f, z, Turn.Pitch(90 * s)); Lathe(0, 0, 0, new[] { (r, 0f), (r, w * 0.38f), (r * 0.9f, w / 2), (r * 0.62f, w * 0.46f) }, lugs ? 16 : 11, Skin.Plain, tyre, false); Lathe(0, 0, 0, new[] { (r * 0.64f, w * 0.2f), (r * 0.62f, w * 0.3f), (r * 0.16f, w * 0.2f) }, 10, Skin.Rust, Own); Cyl(0, w * 0.2f, 0, r * 0.15f, w * 0.3f, 7, Skin.Paint, C(0xc8a040)); Pop(); }
                    if (lugs) for (var k = 0; k < 16; k++) { var a = k * 22.5f; Push(x, r - 0.02f, z, Turn.Roll(a)); Box(0, r + 0.012f, (k % 2 == 0 ? -1 : 1) * w * 0.2f, 0.07f, 0.05f, w * 0.5f, Skin.Plain, Shade(tyre, 1.25f)); Pop(); }
                }
                foreach (var s in new[] { -1, 1 }) { Wheel(0.72f, s * 0.68f, 0.68f, 0.34f, true); Wheel(-1.2f, s * 0.58f, s < 0 ? 0.36f : 0.3f, 0.2f, false); }
                Pole(0.72f, 0.66f, -0.6f, 0.72f, 0.66f, 0.6f, 0.07f, Skin.Steel, Iron, 6); Pole(-1.2f, 0.34f, -0.55f, -1.2f, 0.34f, 0.55f, 0.05f, Skin.Steel, Iron, 6);
                foreach (var s in new[] { -1, 1 }) { Sheet(5, 1, (u, v) => { var a = (0.12f + u * 0.62f) * Math.PI; return (0.72f - 0.8f * (float)Math.Cos(a), 0.64f + 0.8f * (float)Math.Sin(a), s * (0.36f + v * 0.36f)); }, 1.5f, 0.36f, Skin.Paint, (u, v) => Shade(paint, 0.95f), null, true); }
                // where one sat
                Tube(new[] { (0.35f, 0.95f, 0f), (0.75f, 1.0f, 0f), (0.85f, 1.18f, 0f) }, 0.03f, 4, Skin.Steel, Iron); Lump(0.8f, 1.22f, 0, 0.22f, 0.06f, 0.24f, 0, Skin.Rust, Own, 9, 2); Pole(0.02f, 1.1f, 0, 0.28f, 1.42f, 0, 0.022f, Skin.Steel, Iron, 4); Push(0.29f, 1.44f, 0, Turn.Roll(-38)); Lathe(0, -0.015f, 0, new[] { (0.2f, 0f), (0.215f, 0.015f), (0.2f, 0.03f), (0.175f, 0.015f) }, 12, Skin.Plain, Dark, false); Box(0, 0, 0, 0.38f, 0.015f, 0.03f, Skin.Steel, Iron); Pop(); Pop();
                // a gang of discs behind it, still hitched
                Pole(0.95f, 0.4f, 0, 1.75f, 0.3f, 0, 0.035f, Skin.Rust, Own, 5); Push(1.9f, 0.26f, 0, Turn.Yaw(68)); Pole(-0.8f, 0, 0, 0.8f, 0, 0, 0.03f, Skin.Steel, Iron, 5); Box(0, 0.32f, 0, 1.5f, 0.06f, 0.08f, Skin.Rust, Own); for (var k = 0; k < 7; k++) { Push(-0.69f + k * 0.23f, 0, 0, Turn.Roll(-90)); Lathe(0, 0, 0, new[] { (0.27f, 0f), (0.05f, 0.05f) }, 10, Skin.Rust, Own); Pop(); Push(-0.69f + k * 0.23f, 0, 0, Turn.Roll(90)); Lathe(0, 0, 0, new[] { (0.27f, 0f), (0.05f, -0.03f) }, 10, Skin.Steel, Shade(rust, 1.1f)); Pop(); } Pop();
                for (var k = 0; k < 14; k++) Weed(R(-1.7f, 2f), (Half() ? -1 : 1) * R(0.3f, 1f)); Under(0, 0, 2.9f, 1.5f, 0.65f); Under(1.9f, 0, 0.6f, 1.5f, 0.5f); Blot(Mark.Drift, 0.4f, 0.6f, 3.6f, 1.6f, C(0xb8a07c), 0.6f); Blot(Mark.Oil, -0.6f, 0, 1.5f, 0.9f, C(0x1c1815), 0.5f);
                Solid(-0.72f, 0.62f, 0, 1.5f, 1.16f, 0.46f, 0, true); Solid(0.45f, 0.47f, 0, 1.1f, 0.94f, 0.46f, 0, true); foreach (var s in new[] { -1, 1 }) { Solid(0.72f, 0.64f, s * 0.6f, 0.96f, 1.2f, 0.3f, 0, true); Solid(-1.2f, 0.28f, s * 0.58f, 0.46f, 0.5f, 0.16f, 0, true); } Solid(1.9f, 0.3f, 0, 1.5f, 0.55f, 0.5f, 68, true);
            }

            /// <summary>What a class sat at: desks with their seats on, in rows that somebody has pushed through, and the board come off its
            /// wall and stood against one of them.</summary>
            private void SchoolDesks()
            {
                var wood = C(0xa8825a); var green = Pick(C(0x5a7a5c), C(0x8a4a3a), C(0x4a6a80)); var down = _r.Int(0, 5);
                for (var k = 0; k < 6; k++)
                {
                    float x = -1.15f + k % 3 * 1.15f + R(-0.08f, 0.08f), z = -0.55f + k / 3 * 1.3f + R(-0.1f, 0.1f);
                    Push(x, k == down ? 0.33f : 0, z, k == down ? Turn.Yaw(R(-30, 30)) * Turn.Roll(88) : Turn.Yaw(R(-14, 14))); if (k == down) Push(0, -0.35f, 0);
                    Push(0, 0.71f, -0.12f, Turn.Pitch(-7)); Box(0, 0, 0, 0.66f, 0.035f, 0.44f, Skin.Planks, Shade(wood, R(0.85f, 1.1f)), 1, false, true); Pop(); Box(0, 0.62f, -0.12f, 0.58f, 0.12f, 0.36f, Skin.Planks, Shade(wood, 0.7f));
                    Box(0, 0.42f, 0.34f, 0.6f, 0.035f, 0.26f, Skin.Planks, Shade(wood, R(0.85f, 1.05f)), 1, false, true); Push(0, 0.62f, 0.5f, Turn.Pitch(10)); Box(0, 0, 0, 0.6f, 0.16f, 0.03f, Skin.Planks, wood); Pop();
                    foreach (var s in new[] { -1, 1 }) { Box(s * 0.27f, 0.35f, -0.12f, 0.035f, 0.68f, 0.05f, Skin.Paint, green); Box(s * 0.27f, 0.03f, 0.12f, 0.035f, 0.05f, 0.75f, Skin.Paint, green); Box(s * 0.27f, 0.33f, 0.44f, 0.035f, 0.62f, 0.05f, Skin.Paint, green); }
                    if (k == down) Pop(); Pop(); Under(x, z + 0.1f, 0.7f, 0.8f, 0.5f); if (k == down) Solid(x, 0.28f, z + 0.1f, 0.5f, 0.5f, 0.6f, 0, true); else { Solid(x, 0.34f, z - 0.12f, 0.58f, 0.66f, 0.36f, 0, true); Solid(x, 0.21f, z + 0.32f, 0.56f, 0.4f, 0.24f, 0, true); }
                }
                Push(0.35f, 0.48f, 1.55f, Turn.Yaw(R(-6, 6)) * Turn.Pitch(34)); Box(0, 0, 0, 1.9f, 1.02f, 0.05f, Skin.Planks, Shade(wood, 0.8f), 1, true, true); Box(0, 0, -0.03f, 1.78f, 0.9f, 0.02f, Skin.Plain, C(0x2f4438)); for (var k = 0; k < 5; k++) Box(R(-0.5f, 0.2f), 0.3f - k * 0.14f, -0.042f, R(0.3f, 0.7f), 0.016f, 0.004f, Skin.Plain, C(0xb8bcb0)); Pop(); Solid(0.35f, 0.3f, 1.55f, 1.8f, 0.55f, 0.3f, 0, true);
                for (var k = 0; k < 9; k++) Flat(R(-1.7f, 1.7f), 0.014f + 0.001f * k, R(-1.2f, 1.2f), 0.2f, 0.28f, R(0, 360), 0, Skin.Plain, Shade(C(0xd8d0bc), R(0.8f, 1f))); Blot(Mark.Drift, 0, 0.4f, 3.6f, 2.6f, C(0xb8a07c), 0.55f);
            }

            /// <summary>The bench of a saw: its blade up through the table, a log half through it, the dust in a heap where it fell.</summary>
            private void SawBench()
            {
                var wood = Shade(Wood(), 0.85f); Box(0, 0.8f, 0, 2.6f, 0.09f, 0.95f, Skin.Planks, wood, 1, true, true); foreach (var x in new[] { -1.15f, 0, 1.15f }) { foreach (var z in new[] { -0.38f, 0.38f }) Box(x, 0.38f, z, 0.11f, 0.76f, 0.11f, Skin.Planks, Shade(wood, 0.8f)); Box(x, 0.16f, 0, 0.08f, 0.1f, 0.76f, Skin.Planks, Shade(wood, 0.8f)); }
                Push(0.1f, 0.96f, -0.05f, Turn.Pitch(90)); Lathe(0, -0.008f, 0, new[] { (0.52f, 0f), (0.52f, 0.016f) }, 20, Skin.Steel, C(0xb8aca0)); Pop(); Push(0.1f, 0.96f, -0.05f, Turn.Pitch(-90)); Lathe(0, -0.008f, 0, new[] { (0.52f, 0f), (0.52f, 0.016f) }, 20, Skin.Steel, C(0xc8bcb0)); Lathe(0, -0.02f, 0, new[] { (0.1f, 0f), (0.1f, 0.04f) }, 8, Skin.Rust, Own); Pop(); for (var k = 0; k < 14; k++) { var a = k * Math.PI / 14 + 0.1; Push(0.1f + 0.52f * (float)Math.Cos(a), 0.96f + 0.52f * (float)Math.Sin(a), -0.05f, Turn.Roll((float)(a * 180 / Math.PI) + 40)); Box(0, 0, 0, 0.07f, 0.05f, 0.014f, Skin.Steel, C(0xa89080)); Pop(); }
                Push(-0.62f, 1.0f, -0.05f, Turn.Roll(90)); Cyl(0, -0.62f, 0, 0.16f, 1.3f, 9, Skin.Bark, C(0x8a7258)); Pop(); Push(-1.26f, 1.0f, -0.05f, Turn.Roll(90)); Cyl(0, 0.63f, 0, 0.145f, 0.02f, 9, Skin.Planks, C(0xc8a878)); Pop(); Box(0.55f, 0.89f, 0.27f, 1.2f, 0.1f, 0.05f, Skin.Steel, Iron);
                Box(0.7f, 0.42f, 0.1f, 0.5f, 0.42f, 0.4f, Skin.Paint, C(0x4f6a5a)); Tube(new[] { (0.62f, 0.45f, -0.14f), (0.35f, 0.65f, -0.12f), (0.12f, 0.8f, -0.12f) }, 0.02f, 4, Skin.Plain, Dark);
                Mound(0.15f, -0.15f, 0.75f, 0.6f, 0.34f, Skin.Earth, C(0xc8a878), 10); Mound(1.35f, -0.45f, 0.5f, 0.45f, 0.2f, Skin.Earth, C(0xc0a070), 8); for (var k = 0; k < 4; k++) { Push(R(-1.4f, 1.5f), 0.05f, -0.85f - k * 0.12f, Turn.Yaw(R(-6, 6))); Box(0, 0, 0, R(0.7f, 1.3f), 0.06f, 0.16f, Skin.Bark, C(0x9a8060)); Pop(); }
                Blot(Mark.Drift, 0.2f, -0.3f, 3f, 2f, C(0xc8a878), 0.8f); Under(0, 0, 2.6f, 0.95f, 0.5f); Solid(0, 0.41f, 0, 2.6f, 0.8f, 0.92f, 0, true); Solid(-0.62f, 1f, -0.05f, 1.2f, 0.24f, 0.22f, 0, false); Solid(0.1f, 1.08f, -0.05f, 0.7f, 0.6f, 0.02f, 0, false);
            }

            /// <summary>A pump on its plinth: the motor, the snail of its casing, a flanged pipe up out of it and down into the ground, two
            /// wheels nobody has turned; one that is <paramref name="kept"/> has no weeds round it.</summary>
            private void PumpSet(bool kept = false)
            {
                var paint = Shade(Pick(C(0x3f7a8a), C(0x4f7a4a), C(0x7f8a8c)), R(0.9f, 1.05f)); var pipe = Shade(paint, 0.82f); Box(0, 0.14f, 0, 2.7f, 0.28f, 1f, Skin.Concrete, C(0xaaa498), 0.96f);
                Push(-0.62f, 0.72f, 0, Turn.Roll(-90)); Lathe(0, -0.52f, 0, new[] { (0.2f, 0f), (0.33f, 0.05f), (0.33f, 0.88f), (0.24f, 0.98f), (0.24f, 1.04f) }, 14, Skin.Paint, paint); for (var k = 0; k < 6; k++) Lathe(0, -0.42f + k * 0.13f, 0, new[] { (0.37f, 0f), (0.37f, 0.03f) }, 14, Skin.Paint, Shade(paint, 0.9f)); Pop(); foreach (var x in new[] { -0.95f, -0.35f }) Box(x, 0.38f, 0, 0.12f, 0.24f, 0.55f, Skin.Steel, Iron); Box(-0.62f, 1.1f, 0.05f, 0.3f, 0.16f, 0.24f, Skin.Steel, Iron);
                Pole(-0.1f, 0.72f, 0, 0.3f, 0.72f, 0, 0.05f, Skin.Steel, Iron, 6); Push(0.55f, 0.72f, 0, Turn.Roll(-90)); Lathe(0, -0.18f, 0, new[] { (0.3f, 0f), (0.44f, 0.08f), (0.44f, 0.28f), (0.28f, 0.36f) }, 16, Skin.Rust, Own); Pop(); Box(0.55f, 0.36f, 0, 0.3f, 0.3f, 0.4f, Skin.Steel, Iron);
                void Flange(float x, float y, float z, Turn t) { Push(x, y, z, t); Lathe(0, -0.035f, 0, new[] { (0.2f, 0f), (0.2f, 0.07f) }, 11, Skin.Rust, Own); Pop(); }
                Tube(new[] { (0.55f, 1.05f, -0.2f), (0.55f, 1.42f, -0.2f), (0.62f, 1.55f, -0.2f), (0.8f, 1.6f, -0.2f), (1.22f, 1.6f, -0.2f), (1.4f, 1.54f, -0.2f), (1.46f, 1.4f, -0.2f), (1.46f, 0.02f, -0.2f) }, 0.13f, 9, Skin.Paint, pipe); Tube(new[] { (0.7f, 0.72f, 0f), (1.05f, 0.72f, 0.12f), (1.2f, 0.6f, 0.3f), (1.22f, 0.02f, 0.34f) }, 0.12f, 9, Skin.Paint, pipe); Flange(0.55f, 1.12f, -0.2f, Turn.None); Flange(1.0f, 1.6f, -0.2f, Turn.Roll(90)); Flange(1.46f, 0.85f, -0.2f, Turn.None);
                void Wheel(float x, float y, float z, Turn t) { Push(x, y, z, t); Lathe(0, 0, 0, new[] { (0.22f, 0f), (0.25f, 0.02f), (0.22f, 0.04f), (0.19f, 0.02f) }, 12, Skin.Paint, C(0xb0402f), false); foreach (var a in new[] { 0f, 60f, 120f }) { Push(0, 0.02f, 0, Turn.Yaw(a)); Box(0, 0, 0, 0.42f, 0.02f, 0.03f, Skin.Paint, C(0x8a3426)); Pop(); } Pole(0, -0.24f, 0, 0, 0.03f, 0, 0.02f, Skin.Steel, Iron, 4); Pop(); }
                Wheel(1.0f, 1.98f, -0.2f, Turn.None); Wheel(1.46f, 1.1f, -0.56f, Turn.Pitch(-90)); if (!kept) for (var k = 0; k < 6; k++) Weed(R(-1.3f, 1.5f), (Half() ? -1 : 1) * R(0.55f, 0.7f));
                Blot(Mark.Puddle, 1.2f, -0.5f, 1.4f, 1f, C(0x4a4038), 0.5f); Blot(Mark.Oil, -0.5f, -0.6f, 1.6f, 0.9f, C(0x1c1815), 0.55f); Under(0, 0, 2.7f, 1f, 0.6f); Solid(0, 0.14f, 0, 2.7f, 0.26f, 0.96f, 0, true); Solid(-0.62f, 0.66f, 0, 1f, 0.78f, 0.46f, 0, true); Solid(0.55f, 0.62f, 0, 0.3f, 0.86f, 0.6f, 0, true); Solid(1.46f, 0.74f, -0.2f, 0.18f, 1.44f, 0.18f, 0, true); Solid(1f, 1.59f, -0.2f, 0.7f, 0.16f, 0.16f, 0, false);
            }

            /// <summary>A road sign as high as a house, down on its face-up side: two legs, a panel with its lamps out and its letters gone.</summary>
            private void SignDown()
            {
                var paint = Shade(Pick(C(0xc0683a), C(0x3f7a8a), C(0xb0402f)), R(0.9f, 1.02f)); var cream = C(0xd8cfba); Push(0, 0.16f, 0, Turn.Pitch(R(1, 3)));
                foreach (var z in new[] { -0.42f, 0.42f }) Box(-1.35f, 0, z, 2.2f, 0.15f, 0.13f, Skin.Paint, Shade(cream, 0.85f)); foreach (var x in new[] { -2f, -1.1f }) Box(x, 0, 0, 0.08f, 0.08f, 0.8f, Skin.Steel, Iron);
                Box(0.95f, 0.05f, 0, 2.6f, 0.24f, 1.75f, Skin.Paint, paint); Box(0.95f, 0.175f, 0, 2.36f, 0.02f, 1.5f, Skin.Paint, cream); Box(0.95f, 0.19f, -0.38f, 2f, 0.02f, 0.4f, Skin.Paint, Shade(paint, 0.95f)); for (var k = 0; k < 4; k++) if (k != 2) Box(0.25f + k * 0.45f, 0.2f, 0.28f, 0.28f, 0.03f, 0.42f, Skin.Paint, Shade(paint, 0.7f));
                for (var k = 0; k < 9; k++) foreach (var s in new[] { -1, 1 }) Cyl(-0.25f + k * 0.3f, 0.17f, s * 0.81f, 0.035f, 0.05f, 5, Skin.Plain, k % 3 == 1 ? Dark : C(0xc8b890)); for (var k = 0; k < 4; k++) Flat(R(0f, 1.9f), 0.215f, R(-0.6f, 0.6f), R(0.25f, 0.6f), R(0.2f, 0.45f), R(-30, 30), 0, Skin.Rust, Own); Pop();
                foreach (var z in new[] { -0.42f, 0.42f }) { Box(-2.7f, 0.1f, z, 0.45f, 0.2f, 0.4f, Skin.Concrete, C(0xb0aa9e), 0.9f); Box(-2.66f, 0.3f, z, 0.14f, 0.24f, 0.12f, Skin.Rust, Own); }
                for (var k = 0; k < 9; k++) Weed(R(-2.4f, 2.2f), (Half() ? -1 : 1) * R(0.85f, 1.02f)); for (var k = 0; k < 6; k++) Chunk(R(-0.4f, 2.4f), 0.03f, R(-1.1f, 1.1f), R(0.06f, 0.14f), 0.03f, R(0.05f, 0.12f), Skin.Plain, C(0xd0c8b4)); Under(0.95f, 0, 2.6f, 1.75f, 0.7f); Solid(0.95f, 0.18f, 0, 2.5f, 0.34f, 1.65f, 0, true); Solid(-1.6f, 0.16f, 0, 2.3f, 0.16f, 1f, 0, false);
            }

            /// <summary>A windpump that came down: its lattice along the ground, its footings torn out with it, the wheel broken off at
            /// the head and lying by it with some of its blades gone, the vane beside.</summary>
            private void WindpumpDown()
            {
                const float L = 5.4f; const int Bays = 5; var steel = Shade(C(0xa4a69f), R(0.92f, 1.04f)); var rust = C(0x94603f); var paint = Shade(Pick(C(0xb0402f), C(0x3f7a8a), C(0xc88a30)), R(0.92f, 1.04f)); var cream = C(0xdcd3bd);
                float Half(float u) => 0.78f + (0.13f - 0.78f) * u; float At(float u) => -3.1f + L * u; Rgb Of(int k) => k % 4 == 1 ? rust : steel;
                // (one face on the ground: the legs of that face at the shin, the other pair falling towards the head)
                (float, float, float) P(float u, int c) { var h = Half(u); return (At(u), c < 2 ? 0.06f : 2 * h + 0.06f, c is 0 or 3 ? -h : h); }
                void Bar(float u, int c, float v, int d, float r, Rgb tint) { var (ax, ay, az) = P(u, c); var (bx, by, bz) = P(v, d); Pole(ax, ay, az, bx, by, bz, r, Skin.Rust, tint, 4); }
                for (var c = 0; c < 4; c++) Bar(0, c, 1, c, 0.045f, c == 2 ? rust : steel);
                for (var k = 0; k <= Bays; k++) for (var c = 0; c < 4; c++) Bar(k / (float)Bays, c, k / (float)Bays, (c + 1) % 4, 0.024f, Of(k + c));
                for (var k = 0; k < Bays; k++) for (var c = 1; c < 4; c++) if ((k + c) % 5 != 3) Bar((k + (k + c) % 2) / (float)Bays, c, (k + 1 - (k + c) % 2) / (float)Bays, (c + 1) % 4, 0.018f, Of(k * 2 + c));
                foreach (var z in new[] { -0.74f, 0.74f }) { Push(-3.3f, 0.18f, z, Turn.Yaw(R(-18, 18)) * Turn.Roll(R(14, 32))); Box(0, 0, 0, 0.62f, 0.5f, 0.5f, Skin.Concrete, C(0xaca69a), 0.88f); Pop(); }
                Mound(-3.5f, 0, 0.6f, 1.2f, 0.16f, Skin.Earth, C(0x9a7a58), 9);
                // the head: its gearbox, the boom and the vane, whose paint still shows
                Box(2.52f, 0.24f, 0, 0.42f, 0.36f, 0.34f, Skin.Rust, Own); Pole(2.6f, 0.3f, 0, 2.3f, 0.12f, -1.5f, 0.035f, Skin.Rust, rust, 5); Push(2.1f, 0.12f, -1.95f, Turn.Yaw(R(-24, -6)) * Turn.Roll(R(3, 7)));
                Box(0, 0, 0, 1.5f, 0.035f, 0.86f, Skin.Paint, paint); Box(0.1f, 0.022f, 0.02f, 1.1f, 0.012f, 0.3f, Skin.Paint, cream); Flat(-0.45f, 0.03f, 0.1f, 0.5f, 0.6f, R(0, 90), 0, Skin.Rust, Own); Pop();
                // the wheel, half propped on the gearbox
                Push(3.95f, 0.42f, 0.35f, Turn.Yaw(R(-16, 16)) * Turn.Roll(13) * Turn.Pitch(-8)); var gone = _r.Int(0, 17);
                (float, float, float) O(float a, float r, float y) => (r * (float)Math.Cos(a), y, r * (float)Math.Sin(a));
                foreach (var (r, y) in new[] { (0.52f, 0f), (1.22f, 0f) }) { var ring = new (float X, float Y, float Z)[19]; for (var k = 0; k < 19; k++) ring[k] = O(k * (float)Math.PI / 9, r, y); Tube(ring, 0.022f, 4, Skin.Rust, rust); }
                for (var k = 0; k < 18; k++)
                {
                    if (k == gone || k == (gone + 1) % 18 || k == (gone + 7) % 18) continue; Push(0, 0.02f, 0, Turn.Yaw(k * 20));
                    Push(0, 0, 0.95f, Turn.Roll(24)); Box(0, 0, 0, 0.3f, 0.016f, 0.92f, Skin.Tin, k % 5 == 2 ? rust : k % 6 == 3 ? paint : Shade(steel, R(0.96f, 1.12f)), 1, false, true); Pop(); Pop();
                }
                for (var k = 0; k < 6; k++) { var a = k * (float)Math.PI / 3 + 0.17f; var (x, y, z) = O(a, 1.22f, 0); Pole(0, 0.05f, 0, x, y, z, 0.02f, Skin.Rust, steel, 4); } Cyl(0, -0.1f, 0, 0.13f, 0.24f, 9, Skin.Rust, Own); Pop();
                Push(3.3f, 0.03f, 1.75f, Turn.Yaw(R(20, 60))); Box(0, 0, 0, 0.3f, 0.016f, 0.9f, Skin.Tin, rust); Pop();
                for (var k = 0; k < 16; k++) Weed(R(-3.2f, 3.2f), R(-0.7f, 0.7f)); Blot(Mark.Drift, 0, 0.5f, 6.4f, 2.6f, C(0xbfa47c), 0.6f); Blot(Mark.Oil, 2.6f, -0.3f, 1.3f, 1f, C(0x2a2018), 0.5f);
                Under(-1.2f, 0, 3.6f, 1.5f, 0.4f); Under(3.95f, 0.35f, 2.5f, 2.5f, 0.55f);
                for (var k = 0; k < Bays; k++) { float u = (k + 0.5f) / Bays, h = Half(u); foreach (var s in new[] { -1, 1 }) { Solid(At(u), 2 * h + 0.03f, s * h, L / Bays, 0.07f, 0.08f, 0, false); Solid(At(u), 0.08f, s * h, L / Bays, 0.1f, 0.08f, 0, false); } if (k < 4) Solid(At(k / (float)Bays), 2 * Half(k / (float)Bays) + 0.02f, 0, 0.05f, 0.05f, 2 * Half(k / (float)Bays), 0, false); }
                Solid(-3.3f, 0.2f, 0, 0.5f, 0.4f, 1.9f, 0, true); Solid(2.52f, 0.2f, 0, 0.4f, 0.34f, 0.32f, 0, true); foreach (var y in new[] { 0f, 45f }) Solid(3.95f, 0.22f, 0.35f, 2.1f, 0.12f, 1.1f, y, true);
            }

            /// <summary>The great dish of a hill, off its mount and down on its rim, its bowl to whoever comes up: some of its panels
            /// gone from the ribs, some mended in another colour, one leg of its horn bent; the mount it came from behind it.</summary>
            private void BigDish()
            {
                const float Ra = 2.05f, Deep = 0.64f; const int Round = 16; var white = Shade(C(0xe2dccb), R(0.95f, 1.03f)); var mend = Pick(C(0xc0683a), C(0x4f8a94), C(0xc89a3a)); var rust = C(0x94603f); var steel = C(0x8d8f8a);
                (float, float, float) O(float a, float r, float off = 0) => (r * (float)Math.Cos(a), Deep * (r / Ra) * (r / Ra) + off, r * (float)Math.Sin(a));
                Push(0, 0.62f, -0.1f, Turn.Yaw(R(-7, 7)) * Turn.Pitch(-35)); var gone = _r.Int(0, Round - 1);
                for (var k = 0; k < Round; k++)
                    for (var j = 0; j < 3; j++)
                    {
                        if (j == 2 && (k == gone || k == (gone + 1) % Round || k == (gone + 9) % Round) || j == 1 && k == gone) continue;
                        float a0 = k * 2 * (float)Math.PI / Round + 0.012f, a1 = (k + 1) * 2 * (float)Math.PI / Round - 0.012f, r0 = j == 0 ? 0.12f : Ra * j / 3f, r1 = Ra * (j + 1) / 3f - 0.014f; var tint = (k * 7 + j * 5) % 23 == 3 ? mend : (k * 5 + j) % 17 == 2 ? rust : Shade(white, 0.93f + 0.09f * ((k * 3 + j * 2) % 5) / 4);
                        Sheet(1, 1, (u, v) => O(a0 + (a1 - a0) * u, r0 + (r1 - r0) * v), 0.7f, 0.68f, Skin.Paint, (u, v) => tint, null, true);
                    }
                for (var k = 0; k < 8; k++) { var a = k * (float)Math.PI / 4; Tube(new[] { O(a, 0.1f, -0.16f), O(a, Ra * 0.55f, -0.1f), O(a, Ra, -0.03f) }, 0.032f, 4, Skin.Rust, k % 3 == 0 ? rust : steel); }
                foreach (var r in new[] { Ra * 0.66f, Ra }) { var ring = new (float X, float Y, float Z)[Round + 1]; for (var k = 0; k <= Round; k++) ring[k] = O(k * 2 * (float)Math.PI / Round, r, r < Ra ? -0.08f : 0f); Tube(ring, r < Ra ? 0.024f : 0.04f, 4, Skin.Rust, r < Ra ? steel : rust); }
                // the horn on its legs, over the middle
                for (var k = 0; k < 3; k++) { var a = 0.6f + k * 2 * (float)Math.PI / 3; var (x, y, z) = O(a, Ra * 0.93f); if (k == 1) Tube(new[] { (x, y, z), (x * 0.72f, y + 0.2f, z * 0.62f), (x * 0.1f, 1.3f, z * 0.1f) }, 0.026f, 4, Skin.Steel, steel); else Pole(x, y, z, x * 0.07f, 1.34f, z * 0.07f, 0.026f, Skin.Steel, steel, 4); }
                Cyl(0, 1.18f, 0, 0.13f, 0.34f, 10, Skin.Paint, mend); Cyl(0, 1.1f, 0, 0.18f, 0.08f, 10, Skin.Steel, steel); Tube(new[] { (0f, 1.2f, 0.12f), (0.25f, 0.8f, 0.5f), (0.5f, 0.42f, 1.35f), (0.62f, 0.5f, 1.95f) }, 0.018f, 3, Skin.Plain, Dark); Pop();
                // the mount: a plinth, its column bent over, the yoke still on it
                Box(-0.2f, 0.2f, 2.15f, 1.7f, 0.4f, 1.5f, Skin.Concrete, C(0xb2ac9f), 0.94f); Push(-0.2f, 0.4f, 2.2f, Turn.Pitch(-14) * Turn.Roll(9)); Lathe(0, 0, 0, new[] { (0.36f, 0f), (0.36f, 0.06f), (0.2f, 0.1f), (0.2f, 0.86f) }, 11, Skin.Paint, Shade(white, 0.86f)); Box(0, 0.98f, 0, 0.66f, 0.24f, 0.42f, Skin.Rust, Own); foreach (var s in new[] { -1, 1 }) Box(s * 0.36f, 1.18f, -0.06f, 0.07f, 0.5f, 0.3f, Skin.Paint, mend); Pop();
                foreach (var x in new[] { -0.85f, 0.45f }) foreach (var z in new[] { 1.6f, 2.7f }) Cyl(x, 0.4f, z, 0.035f, 0.08f, 5, Skin.Plain, Dark);
                Tube(new[] { (0.7f, 0.05f, 2.2f), (1.5f, 0.03f, 1.8f), (2.1f, 0.03f, 0.9f), (2.0f, 0.03f, -0.4f), (2.5f, 0.03f, -1.3f) }, 0.035f, 4, Skin.Plain, Dark); Tube(new[] { (0.7f, 0.05f, 2.4f), (1.7f, 0.03f, 2.1f), (2.4f, 0.03f, 1.0f), (2.7f, 0.03f, 0.1f) }, 0.025f, 4, Skin.Plain, rust);
                for (var k = 0; k < 2; k++) { Push(R(-1.5f, 1.3f), 0.03f, -1.9f - k * 0.35f, Turn.Yaw(R(0, 180))); Box(0, 0, 0, 0.66f, 0.03f, 0.56f, Skin.Paint, k == 0 ? white : rust); Pop(); }
                for (var k = 0; k < 12; k++) Weed(R(-1.9f, 1.9f), k % 2 == 0 ? R(-1.6f, -1.2f) : R(1.2f, 2.9f)); Mound(-0.3f, -1.95f, 1.5f, 0.34f, 0.16f, Skin.Earth, C(0xa88860), 10);
                Blot(Mark.Drift, 0, -0.6f, 5f, 3.4f, C(0xbfa47c), 0.6f); Under(0, 0.2f, 3.7f, 3f, 0.6f); Under(-0.2f, 2.15f, 1.7f, 1.5f, 0.6f);
                foreach (var s in new[] { -1.6f, -0.95f, -0.3f, 0.35f, 1f, 1.62f }) { float off = Deep * (s / Ra) * (s / Ra), y = 0.62f + off * 0.819f + s * 0.574f, w = 2 * (float)Math.Sqrt(Ra * Ra - s * s); Solid(0, y - 0.34f, -0.1f - off * 0.574f + s * 0.819f, w * 0.94f, 0.36f, 0.54f, 0, y > 0.5f); }
                Solid(-0.2f, 0.2f, 2.15f, 1.6f, 0.38f, 1.4f, 0, true); Solid(-0.2f, 0.85f, 2.15f, 0.36f, 0.9f, 0.36f, 0, true);
            }
        }
    }
}
