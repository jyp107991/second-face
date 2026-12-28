using System;
using System.Linq;

namespace SecondFace.Core.World
{
    public static partial class DressKit
    {
        // --- things a page names --------------------------------------------------------------------------------------------
        //
        // What the player is told of and taps, where the maps had no word for it but a signpost, a cabinet, a post or a heap
        // (docs/qa/v1.md, V176). Each stands in its file's place (PlaceKinds.ById); its front is −z.

        private sealed partial class Maker
        {
            /// <summary>A bent pipe: like <see cref="Tube"/>, its frame carried along the bends, so that it keeps its width where the run goes upright or turns back on itself.</summary>
            private void Pipe((float X, float Y, float Z)[] p, float r, int sides, Skin skin, Rgb tint)
            {
                var m = Skins[(int)skin].Metres; float run = 0, ax = 0, ay = 0, az = 0; var prev = -1;
                for (var k = 0; k < p.Length; k++)
                {
                    var a = p[Math.Max(0, k - 1)]; var b = p[Math.Min(p.Length - 1, k + 1)];
                    float dx = b.X - a.X, dy = b.Y - a.Y, dz = b.Z - a.Z, l = Math.Max(1e-6f, (float)Math.Sqrt(dx * dx + dy * dy + dz * dz)); dx /= l; dy /= l; dz /= l;
                    if (k == 0) { if (Math.Abs(dz) < 0.9f) az = 1; else ax = 1; } else { var q = p[k - 1]; run += (float)Math.Sqrt((p[k].X - q.X) * (p[k].X - q.X) + (p[k].Y - q.Y) * (p[k].Y - q.Y) + (p[k].Z - q.Z) * (p[k].Z - q.Z)); }
                    var on = ax * dx + ay * dy + az * dz; ax -= on * dx; ay -= on * dy; az -= on * dz; l = Math.Max(1e-6f, (float)Math.Sqrt(ax * ax + ay * ay + az * az)); ax /= l; ay /= l; az /= l;
                    float ux = ay * dz - az * dy, uy = az * dx - ax * dz, uz = ax * dy - ay * dx; var first = _m.V.Count;
                    for (var s = 0; s <= sides; s++)
                    {
                        var t = s * 2 * Math.PI / sides; float c = (float)Math.Cos(t), n = (float)Math.Sin(t), nx = ax * c + ux * n, ny = ay * c + uy * n, nz = az * c + uz * n;
                        V(false, p[k].X + nx * r, p[k].Y + ny * r, p[k].Z + nz * r, nx, ny, nz, dx, dy, dz, run / m, s * 0.25f, skin, tint);
                    }
                    if (prev >= 0) for (var s = 0; s < sides; s++) Quad(false, prev + s, first + s, first + s + 1, prev + s + 1);
                    prev = first;
                }
            }

            /// <summary>A hoop that faces −z.</summary>
            private void Ring(float x, float y, float z, float r, float thick, int sides, Skin skin, Rgb tint)
            {
                var m = Skins[(int)skin].Metres; var prev = -1;
                for (var k = 0; k <= sides; k++)
                {
                    var a = k * 2 * Math.PI / sides; float c = (float)Math.Cos(a), q = (float)Math.Sin(a); var first = _m.V.Count;
                    for (var s = 0; s <= 6; s++) { var t = s * Math.PI / 3; float n = (float)Math.Cos(t), o = (float)Math.Sin(t); V(false, x + c * (r + n * thick), y + q * (r + n * thick), z + o * thick, c * n, q * n, o, -q, c, 0, (float)a * r / m, s * 0.25f, skin, tint); }
                    if (prev >= 0) for (var s = 0; s < 6; s++) Quad(false, prev + s, first + s, first + s + 1, prev + s + 1);
                    prev = first;
                }
            }

            /// <summary>A disc that faces −z.</summary>
            private void Disc(float x, float y, float z, float r, float deep, int sides, Skin skin, Rgb tint)
            {
                Push(x, y, z, Turn.Pitch(-90)); Cyl(0, 0, 0, r, deep, sides, skin, tint); Pop();
            }

            /// <summary>An open book, its spine along z.</summary>
            private void OpenBook(float x, float y, float z, float w, float yaw)
            {
                Push(x, y, z, Turn.Yaw(yaw)); var page = C(0xd8cba8); Box(0, 0.012f, 0, w * 1.08f, 0.024f, w * 0.72f, Skin.Plain, Pick(C(0x5a3a2a), C(0x3f4a3a), C(0x4a3440)));
                foreach (var s in new[] { -1, 1 })
                {
                    Sheet(4, 1, (u, v) => (s * u * w * 0.5f, 0.03f + 0.028f * (float)Math.Sin(Math.Min(1, u * 1.6f) * Math.PI), (v - 0.5f) * w * 0.68f), w * 0.5f, w * 0.68f, Skin.Plain, (u, v) => Shade(page, 0.86f + 0.14f * u));
                    for (var k = 0; k < 7; k++) Box(s * w * 0.29f, 0.052f, (k - 3) * w * 0.078f, w * R(0.24f, 0.36f), 0.004f, 0.006f, Skin.Plain, C(0x4a4038));
                }
                Pop();
            }

            /// <summary>A desk with a great book open on it, a pen and a lamp.</summary>
            private void BookTable()
            {
                var wood = Wood(); const float L = 1.28f, W = 0.74f, H = 0.76f;
                for (var k = 0; k < 4; k++) Box(0, H, (k - 1.5f) * W / 4, L, 0.045f, W / 4 - 0.008f, Skin.Planks, Shade(wood, R(0.92f, 1.08f)), along: true, bottom: true);
                foreach (var x in new[] { -1, 1 }) foreach (var z in new[] { -1, 1 }) Box(x * (L / 2 - 0.06f), H / 2, z * (W / 2 - 0.06f), 0.07f, H, 0.07f, Skin.Planks, Shade(wood, 0.85f));
                foreach (var z in new[] { -1, 1 }) Box(0, H - 0.1f, z * (W / 2 - 0.05f), L - 0.14f, 0.12f, 0.025f, Skin.Planks, Shade(wood, 0.8f), along: true);
                Push(0.05f, H + 0.022f, 0, Turn.Pitch(R(-3, 0))); OpenBook(0, 0, -0.02f, 0.6f, R(-6, 6)); Pop();
                Pole(0.42f, H + 0.035f, -0.12f, 0.55f, H + 0.04f, 0.04f, 0.006f, Skin.Plain, Dark, 4);
                Lathe(-0.5f, H + 0.02f, 0.2f, new[] { (0.06f, 0f), (0.065f, 0.02f), (0.03f, 0.05f), (0.03f, 0.07f), (0.05f, 0.12f), (0.032f, 0.22f) }, 8, Skin.Steel, Shade(Iron, 1.1f)); Glow(-0.5f, H + 0.12f, 0.2f, 0.045f, Lights[0], 1.6f);
                Under(0, 0, L, W, 0.6f); Solid(0, H / 2, 0, L * 0.98f, H, W * 0.96f);
            }

            /// <summary>A square hatch in a floor, its lid shut, a ring in it.</summary>
            private void HatchShut()
            {
                var iron = Shade(Pick(C(0x6f6a62), C(0x7a6a58), C(0x5f6664)), R(0.9f, 1.05f)); const float W = 1.1f;
                foreach (var s in new[] { -1, 1 }) { Box(s * W / 2, 0.06f, 0, 0.1f, 0.12f, W + 0.1f, Skin.Steel, Shade(iron, 0.8f)); Box(0, 0.06f, s * W / 2, W - 0.1f, 0.12f, 0.1f, Skin.Steel, Shade(iron, 0.8f)); }
                Box(0, 0.1f, 0, W - 0.08f, 0.05f, W - 0.08f, Skin.Steel, iron); foreach (var x in new[] { -0.3f, 0.3f }) Box(x, 0.13f, 0, 0.07f, 0.02f, W - 0.2f, Skin.Steel, Shade(iron, 0.88f));
                foreach (var x in new[] { -0.34f, 0.34f }) Pipe(new[] { (x - 0.08f, 0.13f, 0.5f), (x + 0.08f, 0.13f, 0.5f) }, 0.035f, 6, Skin.Steel, Iron);
                for (var k = 0; k < 8; k++) { var a = k * 0.785f; Box((float)Math.Cos(a) * 0.46f, 0.13f, (float)Math.Sin(a) * 0.46f, 0.03f, 0.015f, 0.03f, Skin.Steel, Iron); }
                Push(0, 0.135f, -0.3f, Turn.Pitch(-72)); Ring(0, 0.075f, 0, 0.075f, 0.014f, 10, Skin.Steel, Shade(Iron, 1.2f)); Pop();
                Under(0, 0, W, W, 0.5f); Solid(0, 0.08f, 0, W, 0.16f, W, 0, false);
            }

            /// <summary>The same, a white hand painted on its lid.</summary>
            private void HatchHand()
            {
                HatchShut(); var white = C(0xe4ded0); const float Y = 0.146f; Flat(0, Y, 0.06f, 0.26f, 0.28f, 0, 0, Skin.Plain, white);
                for (var k = 0; k < 4; k++) Flat(-0.1f + k * 0.066f, Y, 0.31f + (k is 1 or 2 ? 0.03f : 0), 0.045f, 0.24f, (k - 1.5f) * 9, 0, Skin.Plain, white);
                Flat(0.2f, Y, 0.1f, 0.05f, 0.2f, 48, 0, Skin.Plain, white); Flat(0, Y + 0.004f, 0.05f, 0.24f, 0.022f, 18, 0, Skin.Plain, Dark);
            }

            /// <summary>A square hole in a floor with its lid thrown back and a ladder going down out of it.</summary>
            private void HatchOpen()
            {
                var iron = Shade(Pick(C(0x6f6a62), C(0x7a6a58), C(0x5f6664)), R(0.9f, 1.05f)); const float W = 1.1f; var life = _life;
                foreach (var s in new[] { -1, 1 }) { Box(s * W / 2, 0.07f, 0, 0.1f, 0.14f, W + 0.1f, Skin.Steel, Shade(iron, 0.85f)); Box(0, 0.07f, s * W / 2, W - 0.1f, 0.14f, 0.1f, Skin.Steel, Shade(iron, 0.85f)); }
                _life = 0.02f; Box(0, 0.02f, 0, W - 0.1f, 0.03f, W - 0.1f, Skin.Plain, C(0x080a0b)); _life = life;
                Push(0, 0.14f, W / 2 + 0.02f, Turn.Pitch(-14)); Box(0, 0.5f, 0, W - 0.04f, 1f, 0.05f, Skin.Steel, iron); foreach (var x in new[] { -0.3f, 0.3f }) Box(x, 0.5f, -0.035f, 0.07f, 0.9f, 0.02f, Skin.Steel, Shade(iron, 0.86f)); Pop();
                foreach (var x in new[] { -0.2f, 0.2f }) Pipe(new[] { (x, 0.03f, -0.36f), (x, 0.8f, -0.4f), (x, 0.92f, -0.47f), (x, 0.88f, -0.56f), (x, 0.13f, -0.6f) }, 0.022f, 6, Skin.Steel, Shade(Iron, 1.15f));
                foreach (var y in new[] { 0.06f, 0.34f, 0.62f }) Pole(-0.2f, y, -0.37f, 0.2f, y, -0.37f, 0.014f, Skin.Steel, Iron);
                Under(0, 0, W, W, 0.5f); Solid(0, 0.45f, 0, W, 0.9f, W);
            }

            /// <summary>A round door of grey metal in its frame: a brass plate, a second and newer one under it, a grille low down.</summary>
            private void RoundDoor()
            {
                var grey = C(0x8d9294); var brass = C(0xb8924a); const float Y = 1.32f;
                Box(-1.02f, 1.4f, 0.08f, 0.14f, 2.8f, 0.3f, Skin.Steel, Shade(grey, 0.75f)); Box(1.02f, 1.4f, 0.08f, 0.14f, 2.8f, 0.3f, Skin.Steel, Shade(grey, 0.75f)); Box(0, 2.72f, 0.08f, 2.18f, 0.16f, 0.3f, Skin.Steel, Shade(grey, 0.75f));
                Box(0, 1.35f, 0.14f, 1.92f, 2.7f, 0.12f, Skin.Steel, Shade(grey, 0.62f));
                Disc(0, Y, 0.08f, 0.98f, 0.07f, 28, Skin.Steel, Shade(grey, 0.82f)); Disc(0, Y, 0.02f, 0.86f, 0.09f, 28, Skin.Steel, grey); Ring(0, Y, -0.07f, 0.8f, 0.03f, 28, Skin.Steel, Shade(grey, 1.15f));
                for (var k = 0; k < 12; k++) { var a = (k + 0.5f) * Math.PI / 6; Disc((float)Math.Cos(a) * 0.7f, Y + (float)Math.Sin(a) * 0.7f, -0.06f, 0.035f, 0.03f, 6, Skin.Steel, Shade(grey, 0.7f)); }
                Box(0, Y + 0.42f, -0.085f, 0.72f, 0.2f, 0.02f, Skin.Steel, brass); foreach (var y in new[] { 0.45f, 0.39f }) Box(0, Y + y, -0.098f, y > 0.42f ? 0.58f : 0.36f, 0.022f, 0.004f, Skin.Plain, C(0x3a2c18));
                Box(0, Y + 0.2f, -0.085f, 0.6f, 0.15f, 0.02f, Skin.Steel, Shade(brass, 1.2f)); foreach (var y in new[] { 0.225f, 0.175f }) Box(0, Y + y, -0.098f, 0.48f, 0.014f, 0.004f, Skin.Plain, C(0x3a2c18));
                Box(0, Y - 0.22f, -0.08f, 0.44f, 0.3f, 0.02f, Skin.Steel, Shade(grey, 0.6f)); for (var k = 0; k < 6; k++) Box(0, Y - 0.33f + k * 0.045f, -0.094f, 0.38f, 0.02f, 0.01f, Skin.Plain, Dark);
                Box(0.62f, Y - 0.1f, -0.1f, 0.06f, 0.4f, 0.05f, Skin.Steel, Shade(brass, 0.8f));
                Under(0, 0.08f, 2.1f, 0.5f, 0.5f); Solid(0, 1.4f, 0.1f, 2.18f, 2.8f, 0.36f);
            }

            /// <summary>A white steel arch a person walks through, a lens at its crown.</summary>
            private void WhiteArch()
            {
                var white = C(0xe6e4dc); const float W = 1.7f, H = 2.5f;
                foreach (var s in new[] { -1, 1 }) { Box(s * W / 2, H / 2 - 0.15f, 0, 0.24f, H - 0.3f, 0.5f, Skin.Paint, white); Box(s * W / 2, 0.06f, 0, 0.34f, 0.12f, 0.6f, Skin.Steel, Shade(white, 0.7f)); Box(s * (W / 2 - 0.125f), 1.15f, 0, 0.012f, 1.7f, 0.05f, Skin.Plain, C(0x9ff0ff)); }
                var p = new (float, float, float)[9]; for (var k = 0; k < 9; k++) { var a = k * Math.PI / 8; p[k] = (-(float)Math.Cos(a) * W / 2, H - 0.32f + (float)Math.Sin(a) * 0.42f, 0); }
                foreach (var z in new[] { -0.17f, 0f, 0.17f }) Pipe(p.Select(q => (q.Item1, q.Item2, z)).ToArray(), 0.12f, 8, Skin.Paint, white);
                Disc(0, H + 0.12f, -0.2f, 0.17f, 0.12f, 14, Skin.Steel, Shade(white, 0.85f)); Disc(0, H + 0.12f, -0.3f, 0.115f, 0.04f, 14, Skin.Plain, C(0x101418)); Glow(0, H + 0.12f, -0.33f, 0.05f, C(0x7ee8ff), 1.6f);
                Box(0, H + 0.3f, -0.29f, 0.3f, 0.05f, 0.18f, Skin.Paint, Shade(white, 0.92f));
                foreach (var s in new[] { -1, 1 }) { Under(s * W / 2, 0, 0.34f, 0.6f, 0.5f); Solid(s * W / 2, H / 2, 0, 0.3f, H, 0.52f); }
            }

            /// <summary>A cabinet as long as a car where many cables come together, a console on its face.</summary>
            private void TrunkCab()
            {
                var grey = C(0x6f777a); const float L = 1.96f, H = 1.75f, D = 0.86f; Box(0, 0.06f, 0, L + 0.06f, 0.12f, D + 0.04f, Skin.Steel, Dark); Box(0, 0.12f + H / 2, 0, L, H, D, Skin.Paint, grey, 0.98f);
                for (var k = 0; k < 4; k++) { var x = (k - 1.5f) * L / 4; Box(x, 0.95f, -D / 2 - 0.005f, L / 4 - 0.025f, H - 0.2f, 0.02f, Skin.Paint, Shade(grey, R(1f, 1.12f))); if (k is 0 or 3) for (var j = 0; j < 8; j++) Box(x, 0.35f + j * 0.05f, -D / 2 - 0.018f, 0.34f, 0.018f, 0.008f, Skin.Plain, Dark); }
                Box(0, 1.2f, -D / 2 - 0.05f, 0.72f, 0.46f, 0.08f, Skin.Steel, Dark); Box(0, 1.25f, -D / 2 - 0.094f, 0.6f, 0.28f, 0.008f, Skin.Plain, C(0x0f2a30)); for (var k = 0; k < 5; k++) Glow(-0.24f + k * 0.12f, 1.05f, -D / 2 - 0.095f, 0.025f, k == 3 ? C(0xffb040) : C(0x58e0d0), 1.4f);
                // (the eye, shut)
                Pipe(new[] { (-0.14f, 1.27f, -D / 2 - 0.1f), (-0.07f, 1.23f, -D / 2 - 0.1f), (0f, 1.215f, -D / 2 - 0.1f), (0.07f, 1.23f, -D / 2 - 0.1f), (0.14f, 1.27f, -D / 2 - 0.1f) }, 0.008f, 4, Skin.Plain, C(0x9fe8e0));
                // every cable in the room, over its top and in at its ends
                for (var k = 0; k < 9; k++) { float x = (k - 4) * 0.21f, up = R(0.18f, 0.34f); Pipe(new[] { (x, H + 0.08f, -0.12f), (x + R(-0.02f, 0.02f), H + 0.12f + up, 0.02f), (x * 0.9f, H + 0.1f + up * 0.8f, 0.24f), (x * 0.85f, H - 0.2f, D / 2 + 0.05f), (x * 0.85f, 0.03f, D / 2 + 0.07f) }, R(0.022f, 0.04f), 6, Skin.Plain, Pick(Dark, C(0x3a3f46), C(0x5a4030), C(0x7a2f2a))); }
                Under(0, 0, L, D, 0.6f); Solid(0, H / 2 + 0.06f, 0, L, H + 0.12f, D);
            }

            /// <summary>A cable as thick as a waist, out of the wall behind and down into its collar.</summary>
            private void CableTrunk()
            {
                var grey = C(0x7f8488); Lathe(0, 0, -0.05f, new[] { (0.44f, 0f), (0.44f, 0.12f), (0.3f, 0.2f), (0.28f, 0.34f) }, 16, Skin.Steel, Iron, false);
                Pipe(new[] { (0f, 0.1f, -0.05f), (0f, 0.9f, -0.05f), (0f, 1.2f, 0.02f), (0f, 1.42f, 0.16f), (0f, 1.52f, 0.36f), (0f, 1.54f, 0.95f) }, 0.21f, 14, Skin.Canvas, grey);
                foreach (var y in new[] { 0.42f, 0.66f, 0.9f }) Lathe(0, y, -0.05f, new[] { (0.235f, 0f), (0.235f, 0.05f) }, 14, Skin.Steel, Shade(Iron, 1.2f)); foreach (var z in new[] { 0.45f, 0.7f }) { Push(0, 1.53f, z, Turn.Pitch(-90)); Cyl(0, 0, 0, 0.235f, 0.05f, 14, Skin.Steel, Shade(Iron, 1.2f)); Pop(); }
                foreach (var s in new[] { -1, 1 }) { Pole(s * 0.36f, 0.05f, 0.62f, s * 0.24f, 1.44f, 0.62f, 0.03f, Skin.Steel, Iron); for (var k = 0; k < 2; k++) Pipe(new[] { (s * 0.3f, 0.04f, -0.3f - k * 0.05f), (s * (0.44f + k * 0.08f), 0.03f, -0.2f), (s * (0.5f + k * 0.1f), 0.03f, 0.3f), (s * (0.46f + k * 0.12f), 0.03f, 0.85f) }, 0.024f, 5, Skin.Plain, Dark); }
                Under(0, 0.2f, 0.9f, 1.3f, 0.5f); Solid(0, 0.8f, 0, 0.62f, 1.6f, 0.62f); Solid(0, 1.5f, 0.6f, 0.44f, 0.44f, 0.8f);
            }

            /// <summary>The foot of a chute: a square shaft from above into a brass hopper on legs.</summary>
            private void Hopper()
            {
                var brass = C(0xb08a44); foreach (var x in new[] { -0.42f, 0.42f }) foreach (var z in new[] { -0.3f, 0.3f }) Box(x, 0.45f, z, 0.06f, 0.9f, 0.06f, Skin.Steel, Iron);
                foreach (var s in new[] { -1, 1 })
                {
                    Sheet(1, 1, (u, v) => (s * (0.2f + 0.3f * v), 0.55f + 0.5f * v, (u - 0.5f) * (0.4f + 0.4f * v)), 0.8f, 0.6f, Skin.Steel, (u, v) => Shade(brass, 0.8f + 0.3f * v), null, true);
                    Sheet(1, 1, (u, v) => ((u - 0.5f) * (0.4f + 0.6f * v), 0.55f + 0.5f * v, s * (0.2f + 0.2f * v)), 1f, 0.6f, Skin.Steel, (u, v) => Shade(brass, 0.75f + 0.3f * v), null, true);
                    Box(s * 0.5f, 1.07f, 0, 0.05f, 0.06f, 0.86f, Skin.Steel, Shade(brass, 1.15f)); Box(0, 1.07f, s * 0.4f, 1.05f, 0.06f, 0.05f, Skin.Steel, Shade(brass, 1.15f));
                }
                Box(0, 0.42f, 0, 0.6f, 0.05f, 0.56f, Skin.Steel, brass, bottom: true); Box(0, 0.47f, -0.27f, 0.6f, 0.07f, 0.03f, Skin.Steel, brass); for (var k = 0; k < 3; k++) Flat(R(-0.15f, 0.15f), 0.452f + k * 0.006f, R(-0.1f, 0.1f), 0.22f, 0.15f, R(0, 90), 0, Skin.Plain, C(0xd8cba8));
                Box(0, 2.2f, 0.04f, 0.58f, 1.5f, 0.52f, Skin.Steel, Shade(Iron, 1.05f), bottom: true); foreach (var y in new[] { 1.55f, 2.2f, 2.85f }) Box(0, y, 0.04f, 0.66f, 0.05f, 0.6f, Skin.Steel, Shade(Iron, 0.85f));
                Under(0, 0, 1, 0.8f, 0.5f); Solid(0, 0.75f, 0, 1.02f, 1.5f, 0.82f);
            }

            /// <summary>A machine the size of a stove that hums: a hood, a tray put out, a lamp, a screen, a slot of paper.</summary>
            private void Renderer()
            {
                var body = C(0x7a7468); Box(0, 0.04f, 0, 0.82f, 0.08f, 0.68f, Skin.Steel, Dark); Box(0, 0.52f, 0, 0.8f, 0.9f, 0.66f, Skin.Paint, body); Box(0, 1.1f, 0.08f, 0.72f, 0.3f, 0.48f, Skin.Paint, Shade(body, 0.9f), 0.86f);
                Box(0, 0.62f, -0.43f, 0.52f, 0.03f, 0.22f, Skin.Steel, Shade(Iron, 1.2f), bottom: true); foreach (var s in new[] { -1, 1 }) Box(s * 0.26f, 0.645f, -0.43f, 0.02f, 0.05f, 0.22f, Skin.Steel, Iron); Box(0, 0.71f, -0.333f, 0.5f, 0.05f, 0.012f, Skin.Plain, Dark); Flat(0.02f, 0.64f, -0.42f, 0.3f, 0.19f, 4, 0, Skin.Plain, C(0xd8cba8));
                Push(-0.12f, 1.1f, -0.17f, Turn.Pitch(-14)); Box(0, 0, 0, 0.4f, 0.24f, 0.03f, Skin.Steel, Dark); var life = _life; _life = 0.8f; Box(0, 0, -0.018f, 0.35f, 0.19f, 0.006f, Skin.Plain, C(0x3f9f86)); _life = life; Pop();
                Glow(0.24f, 1.12f, -0.18f, 0.06f, C(0xffb040), 2f); for (var k = 0; k < 6; k++) Box(0.401f, 0.3f + k * 0.07f, 0, 0.008f, 0.03f, 0.44f, Skin.Plain, Dark); Pipe(new[] { (0.3f, 0.2f, 0.33f), (0.36f, 0.05f, 0.42f), (0.1f, 0.03f, 0.48f) }, 0.025f, 6, Skin.Plain, Dark);
                Under(0, 0, 0.8f, 0.7f, 0.6f); Solid(0, 0.62f, 0, 0.8f, 1.24f, 0.68f);
            }

            /// <summary>A board of dark wood with a row of twelve brass hooks, a card under each, and nothing on any.</summary>
            private void HookBoard()
            {
                var wood = C(0x5a4030); var brass = C(0xc09a4a); const float L = 1.66f; foreach (var s in new[] { -1, 1 }) { Box(s * 0.72f, 0.9f, 0.05f, 0.07f, 1.8f, 0.07f, Skin.Planks, Shade(wood, 0.8f)); Box(s * 0.72f, 0.03f, 0, 0.1f, 0.06f, 0.4f, Skin.Planks, Shade(wood, 0.75f)); }
                Box(0, 1.42f, 0, L, 0.62f, 0.05f, Skin.Planks, wood, along: true, bottom: true); Box(0, 1.75f, -0.01f, L + 0.06f, 0.05f, 0.09f, Skin.Planks, Shade(wood, 0.8f)); Box(0, 1.1f, -0.01f, L + 0.06f, 0.04f, 0.08f, Skin.Planks, Shade(wood, 0.8f));
                for (var k = 0; k < 12; k++)
                {
                    var x = (k - 5.5f) * 0.132f; Box(x, 1.6f, -0.032f, 0.036f, 0.07f, 0.012f, Skin.Steel, brass);
                    Pipe(new[] { (x, 1.58f, -0.035f), (x, 1.55f, -0.09f), (x, 1.5f, -0.1f), (x, 1.485f, -0.07f) }, 0.008f, 5, Skin.Steel, Shade(brass, 1.15f)); Box(x, 1.3f, -0.03f, 0.09f, 0.12f, 0.006f, Skin.Plain, C(0xd8cba8)); Box(x, 1.32f, -0.035f, 0.05f, 0.012f, 0.003f, Skin.Plain, Dark);
                }
                Under(0, 0, L, 0.4f, 0.4f); Solid(0, 0.95f, 0, L, 1.8f, 0.16f);
            }

            /// <summary>Steel drawers from the floor up, three by three, each with its number and a pull.</summary>
            private void DrawerWall() => Drawers(C(0x7f878a), false);
            private void ColdDrawers() => Drawers(C(0xdfe4e4), true);
            private void Drawers(Rgb steel, bool cold)
            {
                const float L = 2.04f, H = 2.4f, D = 0.8f; Box(0, 0.05f, 0, L, 0.1f, D, Skin.Steel, Dark); Box(0, 0.1f + H / 2, 0, L, H, D, Skin.Paint, Shade(steel, 0.75f));
                for (var i = 0; i < 3; i++)
                    for (var j = 0; j < 3; j++)
                    {
                        float x = (i - 1) * 0.67f, y = 0.5f + j * 0.79f, z = -D / 2 - 0.02f; Box(x, y, z, 0.62f, 0.74f, 0.05f, Skin.Paint, Shade(steel, R(0.96f, 1.05f)));
                        Box(x, y - 0.2f, z - 0.045f, 0.28f, 0.03f, 0.03f, Skin.Steel, Shade(Iron, 1.3f)); foreach (var s in new[] { -1, 1 }) Box(x + s * 0.12f, y - 0.2f, z - 0.03f, 0.02f, 0.03f, 0.03f, Skin.Steel, Iron);
                        Box(x, y + 0.14f, z - 0.028f, 0.2f, 0.12f, 0.006f, Skin.Plain, C(0xe6dfca)); Box(x, y + 0.15f, z - 0.033f, 0.12f, 0.02f, 0.003f, Skin.Plain, Dark); if (cold) Glow(x + 0.24f, y + 0.28f, z - 0.03f, 0.022f, C(0x7ee8ff), 1.5f);
                    }
                Under(0, 0, L, D, 0.6f); Solid(0, H / 2 + 0.05f, 0, L, H + 0.1f, D);
            }

            /// <summary>A slim cabinet with a brass slot worn bright, a plate over it.</summary>
            private void BrassSlot()
            {
                var stone = C(0x8a8378); var brass = C(0xc09a4a); Box(0, 0.06f, 0, 0.5f, 0.12f, 0.5f, Skin.Concrete, Shade(stone, 0.8f)); Box(0, 0.72f, 0.02f, 0.42f, 1.24f, 0.4f, Skin.Concrete, stone); Box(0, 1.37f, 0, 0.5f, 0.07f, 0.48f, Skin.Concrete, Shade(stone, 0.9f));
                Box(0, 1.0f, -0.19f, 0.32f, 0.16f, 0.02f, Skin.Steel, brass); Box(0, 1.0f, -0.202f, 0.24f, 0.03f, 0.006f, Skin.Plain, C(0x100c08)); Box(0, 0.965f, -0.215f, 0.27f, 0.018f, 0.04f, Skin.Steel, Shade(brass, 1.3f)); Box(0, 1.19f, -0.19f, 0.3f, 0.08f, 0.012f, Skin.Steel, Shade(brass, 0.85f)); Box(0, 1.19f, -0.198f, 0.22f, 0.016f, 0.004f, Skin.Plain, Dark);
                foreach (var sx in new[] { -0.135f, 0.135f }) foreach (var sy in new[] { 0.945f, 1.055f }) Disc(sx, sy, -0.2f, 0.011f, 0.006f, 6, Skin.Steel, Shade(brass, 0.6f));
                Box(0, 0.42f, -0.186f, 0.26f, 0.34f, 0.014f, Skin.Steel, Shade(Iron, 0.9f)); Disc(0.09f, 0.43f, -0.193f, 0.02f, 0.012f, 8, Skin.Steel, brass);   // (the door behind which it falls)
                Under(0, 0, 0.5f, 0.5f, 0.5f); Solid(0, 0.7f, 0, 0.48f, 1.4f, 0.46f);
            }

            /// <summary>A lectern of pale wood, its slope to whoever stands behind it, a card on it.</summary>
            private void Lectern()
            {
                var wood = C(0xb79a72); Box(0, 0.04f, 0, 0.7f, 0.08f, 0.54f, Skin.Planks, Shade(wood, 0.75f)); Box(0, 0.56f, 0, 0.5f, 0.98f, 0.32f, Skin.Planks, wood, 1.08f); Box(0, 0.6f, -0.172f, 0.36f, 0.7f, 0.015f, Skin.Planks, Shade(wood, 1.1f));
                Pipe(new[] { (-0.11f, 0.78f, -0.185f), (-0.055f, 0.745f, -0.185f), (0f, 0.735f, -0.185f), (0.055f, 0.745f, -0.185f), (0.11f, 0.78f, -0.185f) }, 0.007f, 4, Skin.Steel, C(0xc09a4a));
                Push(0, 1.12f, 0, Turn.Pitch(16)); Box(0, 0, 0, 0.72f, 0.04f, 0.5f, Skin.Planks, Shade(wood, 0.92f), bottom: true); Box(0, 0.03f, 0.24f, 0.72f, 0.05f, 0.025f, Skin.Planks, Shade(wood, 0.8f)); Flat(0, 0.024f, 0.02f, 0.26f, 0.2f, 0, 0, Skin.Plain, C(0xece6d6)); for (var k = 0; k < 4; k++) Box(0, 0.026f, -0.04f + k * 0.035f, 0.2f, 0.003f, 0.008f, Skin.Plain, Dark); Pop();
                Under(0, 0, 0.7f, 0.54f, 0.5f); Solid(0, 0.6f, 0, 0.66f, 1.2f, 0.48f);
            }

            /// <summary>An orange tree in a big glazed pot, white gravel round it.</summary>
            private void OrangeTree()
            {
                var glaze = C(0x3f6f8a); Lathe(0, 0, 0, new[] { (0.72f, 0f), (0.72f, 0.035f), (0.68f, 0.05f) }, 14, Skin.Rubble, C(0xe6e2d8)); Lathe(0, 0.04f, 0, new[] { (0.3f, 0f), (0.42f, 0.2f), (0.46f, 0.42f), (0.43f, 0.56f), (0.49f, 0.6f), (0.49f, 0.66f) }, 14, Skin.Paint, glaze, true, 0.07f, C(0x4a3626));
                Pipe(new[] { (0f, 0.6f, 0f), (0.03f, 0.95f, 0.02f), (-0.02f, 1.25f, 0f), (0.02f, 1.5f, 0.02f) }, 0.06f, 7, Skin.Bark, C(0x6f5a44)); foreach (var (x, z) in new[] { (0.3f, 0.1f), (-0.28f, 0.16f), (0.02f, -0.3f) }) Pipe(new[] { (0f, 1.2f, 0f), (x * 0.6f, 1.42f, z * 0.6f), (x, 1.7f, z) }, 0.028f, 5, Skin.Bark, C(0x6f5a44));
                var crown = new[] { (0f, 1.86f, 0f, 0.46f), (0.32f, 1.72f, 0.08f, 0.34f), (-0.32f, 1.74f, 0.14f, 0.35f), (0.02f, 1.7f, -0.3f, 0.35f), (0f, 2.14f, 0.04f, 0.3f) };
                foreach (var (x, y, z, r) in crown) Lump(x, y, z, r * 0.9f, r * 0.74f, r * 0.9f, R(0, 90), Skin.Clipped, Shade(C(0x46702f), R(0.9f, 1.1f)), 9, 5, 0.2f);
                // (the crown is the clipped green of the hedges, its edge broken by sprigs: a sprig's own skin is cut out of its card, and laid over a lump it stood on grey, 2026-12-28)
                for (var k = 0; k < 30; k++) { double a = R(0, 6.28f), b = R(-0.55f, 1.3f); var c = (float)Math.Cos(b); var w = R(0.34f, 0.5f); Card((float)Math.Cos(a) * c * 0.52f, 1.62f + (float)Math.Sin(b) * 0.46f, (float)Math.Sin(a) * c * 0.52f, w, w * R(0.8f, 1f), R(0, 360), Skin.Leaf, Shade(C(0x5a8a3e), R(0.85f, 1.2f)), _r.Int(0, 3), R(-25, 25)); }
                for (var k = 0; k < 13; k++)
                {
                    // (each hangs on one of the crown's rounds, on the side away from the trunk)
                    var (x, y, z, r) = crown[k < 10 ? 1 + k % 3 : k == 10 ? 0 : 4]; double a = (Math.Abs(x) + Math.Abs(z) > 0.1f ? Math.Atan2(z, x) + R(-1.1f, 1.1f) : R(0, 6.28f)), b = R(-0.35f, 0.75f); var c = (float)Math.Cos(b);
                    Lathe(x + (float)Math.Cos(a) * c * r * 0.98f, y - 0.05f + (float)Math.Sin(b) * r * 0.82f, z + (float)Math.Sin(a) * c * r * 0.98f, new[] { (0.012f, 0f), (0.045f, 0.03f), (0.045f, 0.06f), (0.012f, 0.09f) }, 6, Skin.Plain, Shade(C(0xe8862a), R(0.92f, 1.08f)));
                }
                Under(0, 0, 1, 1, 0.5f); Solid(0, 0.35f, 0, 0.92f, 0.7f, 0.92f); Solid(0, 1.8f, 0, 0.9f, 0.9f, 0.9f, 0, false);
            }

            /// <summary>A lighthouse's lens on a stand, tall as a man, a gas flame in it.</summary>
            private void LensLamp()
            {
                var brass = C(0xa8843e); var glass = C(0xa9cfc4); Lathe(0, 0, 0, new[] { (0.44f, 0f), (0.44f, 0.08f), (0.16f, 0.14f), (0.13f, 0.5f), (0.4f, 0.58f), (0.42f, 0.64f) }, 14, Skin.Steel, Iron);
                for (var k = 0; k < 9; k++) { float y = 0.66f + k * 0.125f, r = 0.4f - 0.018f * Math.Abs(k - 4) * Math.Abs(k - 4) * 0.55f; Lathe(0, y, 0, new[] { (r - 0.05f, 0f), (r, 0.03f), (r, 0.075f), (r - 0.05f, 0.11f) }, 16, Skin.Plain, Shade(glass, 0.86f + 0.05f * (k % 3)), false); }
                for (var k = 0; k < 6; k++) { double a = k * Math.PI / 3; float c = (float)Math.Cos(a), s = (float)Math.Sin(a); Pipe(new[] { (c * 0.42f, 0.62f, s * 0.42f), (c * 0.43f, 1.2f, s * 0.43f), (c * 0.3f, 1.8f, s * 0.3f) }, 0.014f, 4, Skin.Steel, brass); }
                Lathe(0, 1.78f, 0, new[] { (0.32f, 0f), (0.3f, 0.05f), (0.12f, 0.17f), (0.05f, 0.26f) }, 14, Skin.Steel, brass); Glow(0, 1.22f, 0, 0.16f, Lights[0], 2.6f); Pipe(new[] { (0.1f, 0.1f, 0.2f), (0.3f, 0.04f, 0.34f), (0.42f, 0.03f, 0.1f) }, 0.018f, 5, Skin.Plain, C(0x8a3f2a));
                Lamp(0, 0, 7f, Lights[0], 1.1f, 1.3f); Under(0, 0, 0.9f, 0.9f, 0.6f); Solid(0, 1, 0, 0.84f, 2, 0.84f);
            }

            /// <summary>A station's clock on its post: a white face as wide as a cartwheel, black hands, a little window under the twelve.</summary>
            private void StationClock()
            {
                var iron = C(0x2f3a3c); Lathe(0, 0, 0, new[] { (0.24f, 0f), (0.24f, 0.1f), (0.13f, 0.2f), (0.1f, 0.6f), (0.085f, 2.35f), (0.12f, 2.42f) }, 10, Skin.Steel, iron);
                foreach (var s in new[] { -1, 1 })
                {
                    Push(0, 3f, 0, Turn.Yaw(s < 0 ? 0 : 180)); Disc(0, 0, 0.0f, 0.62f, 0.14f, 24, Skin.Steel, iron); Disc(0, 0, -0.12f, 0.56f, 0.03f, 24, Skin.Plain, C(0xeeeade)); Ring(0, 0, -0.15f, 0.59f, 0.03f, 24, Skin.Steel, iron);
                    for (var k = 0; k < 12; k++) { Push(0, 0, -0.156f, new Turn((float)Math.Cos(k * Math.PI / 6), (float)Math.Sin(k * Math.PI / 6), 0, -(float)Math.Sin(k * Math.PI / 6), (float)Math.Cos(k * Math.PI / 6), 0, 0, 0, 1)); Box(0, 0.48f, 0, k % 3 == 0 ? 0.035f : 0.018f, k % 3 == 0 ? 0.11f : 0.07f, 0.006f, Skin.Plain, Dark); Pop(); }
                    foreach (var (a, l, w) in new[] { (-0.95f, 0.3f, 0.045f), (0.35f, 0.44f, 0.028f) }) { float c = (float)Math.Cos(a), q = (float)Math.Sin(a); Push(0, 0, -0.164f, new Turn(c, q, 0, -q, c, 0, 0, 0, 1)); Box(0, l / 2 - 0.05f, 0, w, l + 0.1f, 0.008f, Skin.Plain, Dark); Pop(); }
                    Box(0, 0.24f, -0.158f, 0.17f, 0.11f, 0.008f, Skin.Plain, Dark); Box(0, 0.24f, -0.164f, 0.14f, 0.08f, 0.006f, Skin.Plain, C(0xe6dfca)); foreach (var x in new[] { -0.028f, 0.028f }) Box(x, 0.24f, -0.169f, 0.03f, 0.05f, 0.004f, Skin.Plain, Dark);
                    Pop();
                }
                Lathe(0, 3.62f, 0, new[] { (0.1f, 0f), (0.05f, 0.08f), (0.02f, 0.2f) }, 8, Skin.Steel, iron); Under(0, 0, 0.5f, 0.5f, 0.6f); Solid(0, 1.2f, 0, 0.36f, 2.4f, 0.36f);
            }

            /// <summary>A railway's water tower: a steel tank on a concrete drum, its ladder drawn up, a padlocked hatch at the foot, a train chalked round it by a child.</summary>
            private void DrumTower()
            {
                var con = C(0xa39d90); var steel = Shade(Pick(C(0x7a5644), C(0x6f6a62)), R(0.95f, 1.05f)); Lathe(0, 0, 0, new[] { (1.12f, 0f), (1.08f, 0.1f), (1.02f, 3.1f) }, 20, Skin.Concrete, con); Lathe(0, 3.1f, 0, new[] { (1.26f, 0f), (1.26f, 0.12f) }, 20, Skin.Concrete, Shade(con, 0.85f));
                Lathe(0, 3.22f, 0, new[] { (1.2f, 0f), (1.22f, 1.7f), (1.1f, 1.8f), (0.12f, 2.15f) }, 20, Skin.Steel, steel); foreach (var y in new[] { 3.6f, 4.2f, 4.75f }) Lathe(0, y, 0, new[] { (1.24f, 0f), (1.24f, 0.05f) }, 20, Skin.Steel, Shade(steel, 0.75f), false);
                Box(0.1f, 0.85f, -1.05f, 0.66f, 1.3f, 0.09f, Skin.Steel, Shade(Iron, 0.95f)); Box(0.34f, 0.85f, -1.11f, 0.09f, 0.11f, 0.04f, Skin.Steel, C(0xd0b060)); Pipe(new[] { (0.31f, 0.9f, -1.11f), (0.31f, 0.97f, -1.11f), (0.37f, 0.97f, -1.11f), (0.37f, 0.9f, -1.11f) }, 0.01f, 4, Skin.Steel, Pale);
                foreach (var x in new[] { -0.62f, -0.28f }) Pole(x, 2.35f, -1.2f, x, 4.95f, -1.27f, 0.022f, Skin.Steel, Iron); for (var k = 0; k < 8; k++) Pole(-0.62f, 2.5f + k * 0.32f, -1.21f, -0.28f, 2.5f + k * 0.32f, -1.21f, 0.014f, Skin.Steel, Iron, 4);
                Pipe(new[] { (1.18f, 3.5f, 0f), (1.24f, 3.2f, 0f), (1.24f, 1.7f, 0f) }, 0.05f, 6, Skin.Steel, Shade(Iron, 0.9f));
                for (var k = 0; k < 6; k++) { double a = -2.35f + k * 0.17f; float r = 1.085f, x = (float)Math.Cos(a) * r, z = (float)Math.Sin(a) * r; Push(x, 0.72f, z, Turn.Yaw((float)(-a * 180 / Math.PI) - 90)); Box(0, 0, 0, 0.15f, 0.012f, 0.006f, Skin.Plain, C(0xe8e6de)); Box(0, 0.1f, 0, 0.15f, 0.012f, 0.006f, Skin.Plain, C(0xe8e6de)); foreach (var s in new[] { -1, 1 }) Box(s * 0.07f, 0.05f, 0, 0.012f, 0.1f, 0.006f, Skin.Plain, C(0xe8e6de)); Ring(0, 0.055f, 0, 0.022f, 0.005f, 6, Skin.Plain, C(0xe8e6de)); Pop(); }
                Under(0, 0, 2.3f, 2.3f, 0.6f); Solid(0, 1.55f, 0, 1.95f, 3.1f, 1.95f); Solid(0, 4.2f, 0, 2.1f, 2, 2.1f);
            }

            /// <summary>An iron tower for a rope of buckets: four legs braced, a wheel at its head, the rope over it and two buckets on the way.</summary>
            private void CableTower()
            {
                var iron = Shade(Pick(C(0x7a5644), C(0x6a5e54)), R(0.9f, 1.05f)); const float B = 1.05f, T = 0.42f, H = 5.6f; float At(float y) => B + (T - B) * y / H;
                foreach (var x in new[] { -1, 1 }) foreach (var z in new[] { -1, 1 }) { Pole(x * B, 0, z * B, x * T, H, z * T, 0.05f, Skin.Steel, iron, 6); Box(x * B, 0.06f, z * B, 0.26f, 0.12f, 0.26f, Skin.Concrete, C(0xa39d90)); }
                for (var k = 0; k < 4; k++) { float y0 = k * 1.4f, y1 = y0 + 1.4f, a = At(y0), b = At(y1); foreach (var s in new[] { -1, 1 }) { Pole(-a, y0, s * a, b, y1, s * b, 0.022f, Skin.Steel, iron, 4); Pole(a, y0, s * a, -b, y1, s * b, 0.022f, Skin.Steel, iron, 4); Pole(s * a, y0, -a, s * b, y1, b, 0.022f, Skin.Steel, iron, 4); Pole(-b, y1, s * b, b, y1, s * b, 0.026f, Skin.Steel, iron, 4); Pole(s * b, y1, -b, s * b, y1, b, 0.026f, Skin.Steel, iron, 4); } }
                Box(0, H + 0.05f, 0, 1.1f, 0.1f, 1.1f, Skin.Planks, Wood(), bottom: true); Ring(0, H + 0.55f, 0, 0.44f, 0.05f, 18, Skin.Steel, Iron); for (var k = 0; k < 4; k++) { float a = k * 0.785f, c = (float)Math.Cos(a) * 0.42f, s = (float)Math.Sin(a) * 0.42f; Pole(-c, H + 0.55f - s, 0, c, H + 0.55f + s, 0, 0.02f, Skin.Steel, Iron, 4); }
                Pipe(new[] { (-1.2f, H + 0.86f, 0f), (-0.4f, H + 0.98f, 0f), (0f, H + 1f, 0f), (0.4f, H + 0.98f, 0f), (1.2f, H + 0.86f, 0f) }, 0.016f, 4, Skin.Plain, Dark);
                foreach (var x in new[] { -0.98f, 0.98f }) { Pole(x, H + 0.9f, 0, x, H + 0.32f, 0, 0.014f, Skin.Steel, Iron, 4); Lathe(x, H - 0.1f, 0, new[] { (0.13f, 0f), (0.19f, 0.36f) }, 10, Skin.Steel, Shade(iron, 1.1f), true, 0.08f, C(0x3a3632)); }
                Under(0, 0, 2.2f, 2.2f, 0.4f); foreach (var x in new[] { -1, 1 }) foreach (var z in new[] { -1, 1 }) Solid(x * 0.98f, 1.2f, z * 0.98f, 0.24f, 2.4f, 0.24f); Solid(0, 1.2f, 0, 1.8f, 2.4f, 1.8f, 0, true, true);
            }

            /// <summary>A cairn: stones laid up by hand; with a pole in it where one marks a pass.</summary>
            private void CairnPole() { Stones(0.62f, 0.95f); Pole(0.02f, 0.5f, 0, 0.1f, 2.5f, 0.03f, 0.032f, Skin.Planks, Wood(), 6); Sheet(5, 2, (u, v) => (0.1f + u * 0.5f, 2.42f - v * 0.18f - u * 0.1f, 0.03f + 0.05f * (float)Math.Sin(u * 7)), 0.5f, 0.18f, Skin.Canvas, (u, v) => C(0xa8553a), (u, v) => 0.05f * u, true); }
            private void CairnSmall() => Stones(0.5f, 0.5f);
            private void Stones(float r, float h)
            {
                var stone = C(0x9a9184); for (var k = 0; k < 26; k++) { var q = k / 26f; float y = h * q, reach = r * (1 - q * 0.86f), a = k * 2.4f, s = 0.3f - 0.14f * q; Chunk((float)Math.Cos(a) * reach * 0.62f, y + s * 0.3f, (float)Math.Sin(a) * reach * 0.62f, s * R(0.9f, 1.25f), s * R(0.55f, 0.75f), s * R(0.85f, 1.1f), Skin.Concrete, Shade(stone, R(0.82f, 1.08f))); }
                Under(0, 0, r * 2, r * 2, 0.5f); Solid(0, h * 0.45f, 0, r * 1.5f, h * 0.9f, r * 1.5f);
            }

            /// <summary>A mound of clay with a stake at its head and a stencilled board on it.</summary>
            private void Grave()
            {
                Mound(-0.06f, 0, 0.88f, 0.46f, 0.3f, Skin.Earth, C(0x96553c), 16); for (var k = 0; k < 9; k++) Chunk(R(-0.7f, 0.6f), 0.05f, R(-0.36f, 0.36f), 0.12f, 0.09f, 0.12f, Skin.Earth, Shade(C(0x8f5038), R(0.85f, 1.1f)));
                Box(0.9f, 0.52f, 0.04f, 0.07f, 1.04f, 0.05f, Skin.Planks, Wood()); Box(0.84f, 0.84f, 0, 0.56f, 0.24f, 0.025f, Skin.Planks, Shade(Wood(), 1.05f), along: true, bottom: true); foreach (var (y, w) in new[] { (0.895f, 0.42f), (0.84f, 0.26f), (0.79f, 0.44f) }) Box(0.84f, y, -0.015f, w, 0.022f, 0.004f, Skin.Plain, Dark);
                Under(0, 0, 1.8f, 0.9f, 0.4f); Solid(-0.05f, 0.13f, 0, 1.6f, 0.26f, 0.8f, 0, false); Solid(0.88f, 0.55f, 0.02f, 0.5f, 1.1f, 0.08f);
            }

            /// <summary>Graves dug and left open side by side: black water in the bottom, the spoil thrown up along each, a stake.</summary>
            private void OpenGraves()
            {
                for (var k = 0; k < 3; k++)
                {
                    var x = (k - 1) * 1.02f; var life = _life; Box(x, 0.012f, 0, 0.6f, 0.024f, 1.7f, Skin.Plain, C(0x0f1214)); foreach (var s in new[] { -1, 1 }) Box(x, 0.03f, s * 0.87f, 0.66f, 0.06f, 0.07f, Skin.Earth, C(0x5f4a38));
                    Box(x - 0.33f, 0.03f, 0, 0.07f, 0.06f, 1.75f, Skin.Earth, C(0x5f4a38)); _life = life;
                    for (var j = 0; j < 5; j++) Lump(x + 0.43f + R(-0.03f, 0.03f), 0.06f, (j - 2) * 0.36f + R(-0.05f, 0.05f), 0.15f, R(0.14f, 0.24f), 0.25f, R(0, 90), Skin.Earth, Shade(C(0x76583e), R(0.88f, 1.08f)), 8, 3, 0.18f);
                }
                Box(-1.4f, 0.5f, 0.8f, 0.05f, 1f, 0.05f, Skin.Planks, Wood()); Box(-1.4f, 0.86f, 0.77f, 0.24f, 0.16f, 0.02f, Skin.Planks, Shade(Wood(), 1.05f)); Solid(0, 0.12f, 0, 3.1f, 0.24f, 1.8f, 0, true);
            }

            /// <summary>A surveyor's stand: a brass instrument on three legs, blue stakes in a line with a string and a tag on each.</summary>
            private void Survey()
            {
                var brass = C(0xb8924a); var blue = C(0x2f62a8); for (var k = 0; k < 3; k++) { double a = k * 2.094 + 0.5; Pole(0, 1.18f, 0, (float)Math.Cos(a) * 0.42f, 0, (float)Math.Sin(a) * 0.42f, 0.022f, Skin.Planks, C(0xa88a50), 5); }
                Lathe(0, 1.16f, 0, new[] { (0.09f, 0f), (0.09f, 0.04f), (0.05f, 0.07f), (0.07f, 0.13f), (0.07f, 0.2f), (0.03f, 0.24f) }, 10, Skin.Steel, brass); Push(0, 1.46f, 0, Turn.Pitch(-90)); Lathe(0, -0.18f, 0, new[] { (0.034f, 0f), (0.034f, 0.2f), (0.05f, 0.26f), (0.05f, 0.36f) }, 10, Skin.Steel, Shade(brass, 1.1f)); Pop(); foreach (var s in new[] { -1, 1 }) Box(s * 0.075f, 1.42f, 0, 0.02f, 0.16f, 0.05f, Skin.Steel, Shade(brass, 0.85f));
                for (var k = 0; k < 4; k++) { var x = -1.35f + k * 0.9f; Box(x, 0.33f, 0.62f, 0.05f, 0.66f, 0.05f, Skin.Planks, blue, 0.95f); Box(x, 0.68f, 0.62f, 0.06f, 0.05f, 0.06f, Skin.Planks, Shade(blue, 1.4f)); Box(x, 0.47f, 0.588f, 0.07f, 0.045f, 0.008f, Skin.Steel, brass); }
                Pole(-1.35f, 0.6f, 0.62f, 1.35f, 0.6f, 0.62f, 0.004f, Skin.Plain, Pale, 3); Under(0, 0, 0.8f, 0.8f, 0.3f); Solid(0, 0.8f, 0, 0.4f, 1.6f, 0.4f);
            }

            /// <summary>A gantry of scaffold pipe over a start line: a lamp at either side, a board, a flag folded along the top.</summary>
            private void Gantry()
            {
                var pipe = C(0x8a8c88); const float W = 2.3f, H = 3.3f; foreach (var s in new[] { -1, 1 })
                {
                    foreach (var z in new[] { -0.24f, 0.24f }) Pole(s * W, 0, z, s * W, H, z, 0.035f, Skin.Steel, pipe, 7); for (var k = 0; k < 4; k++) { Pole(s * W, 0.3f + k * 0.8f, -0.24f, s * W, 0.3f + k * 0.8f, 0.24f, 0.024f, Skin.Steel, pipe); if (k < 3) Pole(s * W, 0.3f + k * 0.8f, -0.24f, s * W, 1.1f + k * 0.8f, 0.24f, 0.02f, Skin.Steel, pipe, 4); }
                    Lathe(s * W, H + 0.02f, -0.02f, new[] { (0.06f, 0f), (0.1f, 0.05f), (0.1f, 0.2f), (0.05f, 0.26f) }, 10, Skin.Steel, Iron); Glow(s * W, H + 0.13f, -0.1f, 0.1f, s < 0 ? C(0xff5030) : C(0x40ff9a), 2.2f); Box(s * W, 0.04f, 0, 0.3f, 0.08f, 0.7f, Skin.Planks, Wood()); Solid(s * W, H / 2, 0, 0.2f, H, 0.6f);
                }
                foreach (var z in new[] { -0.24f, 0.24f }) foreach (var y in new[] { H - 0.6f, H - 0.05f }) Pole(-W, y, z, W, y, z, 0.03f, Skin.Steel, pipe, 7); for (var k = 0; k < 6; k++) Pole(-W + k * W / 3, H - 0.6f, -0.24f, -W + (k + 1) * W / 3, H - 0.05f, -0.24f, 0.02f, Skin.Steel, pipe, 4);
                Box(0, H - 0.34f, -0.29f, 2.1f, 0.5f, 0.03f, Skin.Planks, C(0x3a3a3e), along: true, bottom: true); Printed(0, H - 0.34f, -0.312f, 1.9f, 0.4f, C(0xe8c050)); Pipe(new[] { (-1.7f, H + 0.02f, 0f), (-0.6f, H + 0.05f, 0.02f), (0.6f, H + 0.03f, -0.02f), (1.7f, H + 0.05f, 0f) }, 0.055f, 7, Skin.Canvas, C(0xb0402f));
            }

            /// <summary>A horn speaker on a bracketed post, its wire down to a relay box with a lamp alive in it.</summary>
            private void HornSpeaker()
            {
                var grey = C(0x7f8a86); Box(0, 0.45f, 0.06f, 0.48f, 0.9f, 0.4f, Skin.Paint, Shade(grey, 0.8f)); Box(0, 0.46f, -0.15f, 0.42f, 0.78f, 0.015f, Skin.Paint, Shade(grey, 0.92f)); for (var k = 0; k < 3; k++) Glow(-0.12f + k * 0.12f, 0.72f, -0.162f, 0.025f, k == 0 ? C(0xff5a40) : C(0x58e07a), 1.5f); for (var k = 0; k < 6; k++) Box(0, 0.2f + k * 0.05f, -0.16f, 0.3f, 0.018f, 0.006f, Skin.Plain, Dark);
                Pole(0, 0.9f, 0.1f, 0, 2.3f, 0.1f, 0.035f, Skin.Steel, Iron, 7); Pole(0, 1.7f, 0.1f, 0, 1.95f, -0.12f, 0.02f, Skin.Steel, Iron); Push(0, 2f, 0.06f, Turn.Pitch(-96)); Lathe(0, 0, 0, new[] { (0.05f, 0f), (0.055f, 0.12f), (0.08f, 0.2f), (0.15f, 0.29f), (0.25f, 0.35f) }, 16, Skin.Paint, grey, false); Lathe(0, 0.342f, 0, new[] { (0.245f, 0f), (0.13f, -0.09f), (0.06f, -0.16f) }, 16, Skin.Plain, Dark, true); Pop();
                Pipe(new[] { (0.02f, 1.95f, 0.12f), (0.08f, 1.5f, 0.16f), (0.05f, 1f, 0.18f), (0.1f, 0.88f, 0.12f) }, 0.012f, 4, Skin.Plain, Dark); Under(0, 0.05f, 0.5f, 0.45f, 0.5f); Solid(0, 0.45f, 0.06f, 0.48f, 0.9f, 0.42f); Solid(0, 1.6f, 0, 0.3f, 1.4f, 0.4f, 0, false);
            }

            /// <summary>A hand-wheel on a pipe that comes up out of the floor and goes in again, a thinner branch off it made by hand.</summary>
            private void ValveWheel()
            {
                var pipe = Shade(Pick(C(0x6f7a6a), C(0x7a6a58)), R(0.95f, 1.05f)); Pipe(new[] { (-0.62f, 0.02f, 0f), (-0.62f, 0.42f, 0f), (-0.5f, 0.56f, 0f), (0.5f, 0.56f, 0f), (0.62f, 0.42f, 0f), (0.62f, 0.02f, 0f) }, 0.13f, 12, Skin.Steel, pipe);
                foreach (var x in new[] { -0.26f, 0.26f }) { Push(x, 0.56f, 0, new Turn(0, 1, 0, -1, 0, 0, 0, 0, 1)); Cyl(0, -0.03f, 0, 0.19f, 0.06f, 12, Skin.Steel, Shade(pipe, 0.8f)); Pop(); } foreach (var x in new[] { -0.62f, 0.62f }) Lathe(x, 0, 0, new[] { (0.2f, 0f), (0.2f, 0.05f) }, 12, Skin.Steel, Shade(pipe, 0.8f));
                Lathe(0, 0.6f, 0, new[] { (0.16f, 0f), (0.13f, 0.12f), (0.05f, 0.2f), (0.03f, 0.42f) }, 10, Skin.Steel, Shade(pipe, 0.9f)); Push(0, 1.02f, 0, Turn.Pitch(-90)); Ring(0, 0, 0, 0.26f, 0.022f, 18, Skin.Paint, C(0xb0402f)); for (var k = 0; k < 3; k++) { float a = k * 1.047f, c = (float)Math.Cos(a) * 0.25f, s = (float)Math.Sin(a) * 0.25f; Pole(-c, -s, 0, c, s, 0, 0.014f, Skin.Paint, C(0xa03a2a), 4); } Pop();
                Pipe(new[] { (0.4f, 0.6f, -0.06f), (0.42f, 0.68f, -0.26f), (0.42f, 0.5f, -0.4f), (0.42f, 0.02f, -0.42f) }, 0.035f, 7, Skin.Steel, C(0xb07a4a)); Box(0.42f, 0.4f, -0.41f, 0.12f, 0.06f, 0.1f, Skin.Canvas, C(0x3a3632)); Under(0, 0, 1.5f, 0.6f, 0.5f); Solid(0, 0.4f, 0, 1.5f, 0.8f, 0.4f);
            }

            /// <summary>A bank of six levers in a concrete box, all thrown one way, each wired to its coil.</summary>
            private void LeverBank()
            {
                var con = C(0xa39d90); Box(0, 0.45f, 0.06f, 1.4f, 0.9f, 0.66f, Skin.Concrete, con); Box(0, 0.92f, 0.06f, 1.46f, 0.06f, 0.72f, Skin.Concrete, Shade(con, 0.88f)); Box(0, 0.96f, -0.02f, 1.2f, 0.03f, 0.4f, Skin.Steel, Iron); Box(0, 1.28f, 0.32f, 1.36f, 0.62f, 0.08f, Skin.Steel, Shade(Iron, 0.8f), bottom: true);
                for (var k = 0; k < 6; k++)
                {
                    var x = (k - 2.5f) * 0.2f; Box(x, 0.985f, -0.02f, 0.03f, 0.02f, 0.34f, Skin.Plain, Dark); Pole(x, 0.97f, 0.02f, x, 1.34f, -0.16f, 0.015f, Skin.Steel, Shade(Iron, 1.3f)); Lathe(x, 1.33f, -0.16f, new[] { (0.02f, 0f), (0.034f, 0.03f), (0.02f, 0.07f) }, 7, Skin.Plain, C(0xb0402f));
                    Lathe(x, 1.2f, 0.24f, new[] { (0.05f, 0f), (0.05f, 0.15f) }, 9, Skin.Plain, C(0x9a5a2a)); Pipe(new[] { (x, 1.35f, 0.24f), (x + 0.02f, 1.5f, 0.24f), (x + 0.05f, 1.55f, 0.27f) }, 0.007f, 3, Skin.Plain, Pick(C(0xb0402f), C(0x2f6a8f), Dark)); Pipe(new[] { (x, 1.2f, 0.24f), (x, 1.06f, 0.2f), (x, 1.02f, 0.04f) }, 0.007f, 3, Skin.Plain, Dark);
                }
                Under(0, 0.06f, 1.4f, 0.7f, 0.6f); Solid(0, 0.6f, 0.06f, 1.42f, 1.2f, 0.7f);
            }

            /// <summary>A row of round gauges on a steel panel, one needle alive, and a sealed box under them.</summary>
            private void GaugePanel()
            {
                var paint = C(0x5f6f68); foreach (var s in new[] { -1, 1 }) Box(s * 0.62f, 0.8f, 0.1f, 0.07f, 1.6f, 0.07f, Skin.Steel, Iron); Box(0, 1.24f, 0, 1.4f, 0.72f, 0.12f, Skin.Paint, paint, bottom: true); Box(0, 0.62f, 0.04f, 0.5f, 0.36f, 0.26f, Skin.Paint, Shade(paint, 0.8f), bottom: true);
                Box(0.12f, 0.6f, -0.1f, 0.06f, 0.07f, 0.02f, Skin.Plain, C(0x9a9a9e)); Pipe(new[] { (0.12f, 0.63f, -0.1f), (0.1f, 0.72f, -0.105f), (0.14f, 0.76f, -0.1f) }, 0.005f, 3, Skin.Steel, Pale);
                for (var k = 0; k < 5; k++)
                {
                    var x = (k - 2) * 0.26f; Disc(x, 1.34f, -0.06f, 0.115f, 0.04f, 16, Skin.Steel, C(0xa8843e)); Disc(x, 1.34f, -0.09f, 0.098f, 0.015f, 16, Skin.Plain, k == 3 ? C(0xf2ecd8) : C(0xb8b09a)); var a = k == 3 ? 0.7f : -2.1f + R(-0.1f, 0.1f); float c = (float)Math.Cos(a), s = (float)Math.Sin(a); Pole(x, 1.34f, -0.11f, x + s * 0.075f, 1.34f + c * 0.075f, -0.11f, 0.006f, Skin.Plain, k == 3 ? C(0xc03020) : Dark, 3);
                    Pipe(new[] { (x, 1.22f, 0.02f), (x, 0.92f, 0.08f), (x * 0.5f, 0.8f, 0.08f) }, 0.014f, 5, Skin.Steel, C(0xa06a3a)); Box(x, 1.06f, -0.063f, 0.13f, 0.04f, 0.006f, Skin.Plain, Pale);
                }
                Glow(0.26f, 1.52f, -0.066f, 0.03f, C(0x58e07a), 1.4f); Under(0, 0, 1.4f, 0.4f, 0.5f); Solid(0, 0.8f, 0.04f, 1.4f, 1.6f, 0.28f);
            }

            /// <summary>A generator worked by hand, bolted to the floor: a flywheel, a crank with a wooden grip, a coil in its housing.</summary>
            private void CrankGen()
            {
                Box(0, 0.05f, 0, 1.1f, 0.1f, 0.6f, Skin.Steel, Dark); foreach (var x in new[] { -0.48f, 0.48f }) foreach (var z in new[] { -0.24f, 0.24f }) Cyl(x, 0.1f, z, 0.025f, 0.03f, 6, Skin.Steel, Pale); Push(-0.42f, 0.56f, 0, new Turn(0, -1, 0, 1, 0, 0, 0, 0, 1)); Lathe(0, 0, 0, new[] { (0.24f, 0f), (0.27f, 0.05f), (0.27f, 0.42f), (0.24f, 0.47f) }, 16, Skin.Paint, C(0x4f6a5a)); Pop();
                Box(-0.18f, 0.2f, 0, 0.42f, 0.22f, 0.4f, Skin.Steel, Iron); Box(-0.18f, 0.88f, 0, 0.22f, 0.14f, 0.2f, Skin.Paint, C(0x3f5548)); Glow(-0.18f, 0.88f, -0.105f, 0.03f, C(0xffb040), 1.2f);
                Push(0.3f, 0.56f, 0, Turn.Yaw(90)); Ring(0, 0, 0, 0.36f, 0.045f, 20, Skin.Steel, Shade(Iron, 1.1f)); for (var k = 0; k < 6; k++) { float a = k * 1.047f, c = (float)Math.Cos(a), s = (float)Math.Sin(a); Pole(c * 0.03f, s * 0.03f, 0, c * 0.34f, s * 0.34f, 0, 0.022f, Skin.Steel, Iron, 4); } Pop();
                Pole(0.05f, 0.56f, 0, 0.52f, 0.56f, 0, 0.03f, Skin.Steel, Shade(Iron, 1.2f), 7); Pole(0.5f, 0.56f, 0, 0.5f, 0.86f, -0.1f, 0.022f, Skin.Steel, Iron); Pole(0.5f, 0.86f, -0.1f, 0.72f, 0.86f, -0.1f, 0.03f, Skin.Planks, C(0xa87a4a), 7); Box(0.3f, 0.12f, 0, 0.1f, 0.2f, 0.3f, Skin.Steel, Iron);
                Under(0, 0, 1.1f, 0.7f, 0.6f); Solid(0, 0.48f, 0, 1.1f, 0.96f, 0.6f);
            }

            /// <summary>A snare on a run: a peg, a bent stick and a wire loop low over the trodden grass.</summary>
            private void Snare()
            {
                Pole(-0.2f, 0, 0.02f, -0.24f, 0.34f, 0, 0.018f, Skin.Planks, Wood()); Pipe(new[] { (0.3f, 0f, 0.05f), (0.27f, 0.34f, 0.03f), (0.14f, 0.55f, 0.02f), (-0.02f, 0.52f, 0.01f) }, 0.014f, 5, Skin.Bark, C(0x7a6248));
                Pipe(new[] { (-0.02f, 0.52f, 0.01f), (-0.01f, 0.36f, 0f) }, 0.006f, 4, Skin.Steel, Pale); Ring(0, 0.22f, 0, 0.13f, 0.007f, 14, Skin.Steel, C(0xd8d4c8)); Pipe(new[] { (-0.13f, 0.22f, 0f), (-0.22f, 0.24f, 0.01f) }, 0.006f, 4, Skin.Steel, Pale);
                for (var k = 0; k < 9; k++) { var s = k % 2 == 0 ? -1 : 1; Card(s * R(0.24f, 0.42f), 0, R(-0.35f, 0.35f), 0.3f, R(0.22f, 0.4f), R(0, 180), Skin.Grass, Shade(Pick(Greens), R(0.9f, 1.1f)), k % 4, R(-0.05f, 0.05f)); }
                Blot(Mark.Drift, 0, 0, 0.7f, 1.3f, C(0x9c8160), 0.5f, 0);
            }

            /// <summary>The head of a mast: a drum of rusted steel on a tripod foot, a relay box bolted to it and its aerials.</summary>
            private void MastHead()
            {
                var rust = C(0x7a5644); for (var k = 0; k < 3; k++) { double a = k * 2.094 + 0.52; Pole(0, 0.62f, 0, (float)Math.Cos(a) * 0.55f, 0, (float)Math.Sin(a) * 0.4f, 0.03f, Skin.Steel, Iron); } Lathe(0, 0.55f, 0, new[] { (0.3f, 0f), (0.34f, 0.04f), (0.34f, 0.62f), (0.3f, 0.66f) }, 16, Skin.Steel, rust); foreach (var y in new[] { 0.7f, 1.0f }) Lathe(0, y, 0, new[] { (0.355f, 0f), (0.355f, 0.04f) }, 16, Skin.Steel, Shade(rust, 0.75f), false);
                Box(0.02f, 0.86f, -0.4f, 0.34f, 0.4f, 0.16f, Skin.Paint, C(0x8a9490), bottom: true); Glow(0.12f, 0.98f, -0.485f, 0.028f, C(0xff5a40), 1.8f); for (var k = 0; k < 4; k++) Box(-0.03f, 0.74f + k * 0.04f, -0.483f, 0.16f, 0.014f, 0.006f, Skin.Plain, Dark); foreach (var (x, h) in new[] { (-0.18f, 0.9f), (0.05f, 1.25f), (0.2f, 0.7f) }) Pole(x, 1.2f, 0.05f, x * 1.3f, 1.2f + h, 0.05f, 0.012f, Skin.Steel, Pale, 4);
                Pipe(new[] { (0.02f, 0.68f, -0.4f), (0.1f, 0.4f, -0.42f), (0.3f, 0.03f, -0.36f), (0.62f, 0.03f, -0.1f) }, 0.016f, 5, Skin.Plain, Dark); Under(0, 0, 0.9f, 0.8f, 0.5f); Solid(0, 0.7f, -0.05f, 0.72f, 1.4f, 0.8f);
            }

            /// <summary>A length of old lattice half sunk in loose stone, a crown of rods at one end.</summary>
            private void LatticeDown()
            {
                var rust = C(0x7a5644); Push(0, 0.16f, 0, new Turn(0.995f, 0.1f, 0, -0.1f, 0.995f, 0, 0, 0, 1)); const float L = 0.96f, W = 0.24f;
                foreach (var (y, z) in new[] { (-W, -W), (-W, W), (W, -W), (W, W) }) Pole(-L, y, z, L * 0.72f, y, z, 0.022f, Skin.Steel, rust, 5); for (var k = 0; k < 5; k++) { float x = -L + k * 0.34f, x1 = x + 0.34f; foreach (var s in new[] { -1, 1 }) { Pole(x, -W, s * W, x1, W, s * W, 0.014f, Skin.Steel, rust, 4); Pole(x, s * W, -W, x1, s * W, W, 0.014f, Skin.Steel, rust, 4); } }
                for (var k = 0; k < 7; k++) { double a = k * 0.9; Pole(L * 0.7f, 0, 0, L * 0.93f, (float)Math.Cos(a) * 0.36f, (float)Math.Sin(a) * 0.5f, 0.012f, Skin.Steel, Shade(rust, 1.15f), 4); } Ring(L * 0.7f, 0, 0, 0.02f, 0.05f, 6, Skin.Steel, rust); Pop();
                for (var k = 0; k < 18; k++) Chunk(R(-0.95f, 0.2f), R(0.02f, 0.1f), R(-0.7f, 0.7f), R(0.14f, 0.36f), R(0.1f, 0.24f), R(0.14f, 0.32f), Skin.Concrete, Shade(C(0x9a8c74), R(0.8f, 1.08f))); Under(0, 0, 1.9f, 1.2f, 0.4f); Solid(-0.1f, 0.2f, 0, 1.7f, 0.4f, 0.8f);
            }

            /// <summary>A stump as wide as a table: bark, rings, a crack through it.</summary>
            private void BigStump()
            {
                var bark = C(0x6f6255); Lathe(0, 0, 0, new[] { (0.6f, 0f), (0.5f, 0.12f), (0.45f, 0.4f), (0.44f, 0.56f) }, 15, Skin.Bark, bark, false); for (var k = 0; k < 5; k++) Lathe(0, 0.545f + k * 0.004f, 0, new[] { (0.44f - k * 0.085f, 0f), (0.43f - k * 0.085f, 0.008f) }, 15, Skin.Timber, Shade(C(0xa79c8a), k % 2 == 0 ? 1f : 0.84f));
                Box(0.06f, 0.572f, 0.1f, 0.012f, 0.004f, 0.62f, Skin.Plain, Dark); for (var k = 0; k < 6; k++) { double a = k * 1.05 + 0.3; float c = (float)Math.Cos(a), s = (float)Math.Sin(a); Pipe(new[] { (c * 0.42f, 0.2f, s * 0.42f), (c * 0.58f, 0.07f, s * 0.58f), (c * 0.76f, 0.01f, s * 0.76f) }, 0.07f, 6, Skin.Bark, bark); }
                for (var k = 0; k < 6; k++) Card(R(-0.6f, 0.6f), 0, 0.55f * (k % 2 == 0 ? 1 : -1), 0.3f, 0.26f, R(0, 180), Skin.Grass, Pick(Greens), k % 4); Under(0, 0, 1.3f, 1.3f, 0.5f); Solid(0, 0.28f, 0, 0.92f, 0.56f, 0.92f);
            }

            /// <summary>A bell on a post under a little roof, its wire led off; and a pole with a halyard, a black square folded at its foot.</summary>
            private void BellPost()
            {
                var wood = Wood(); Box(0, 1.35f, 0, 0.13f, 2.7f, 0.13f, Skin.Planks, wood); Box(0.2f, 2.55f, 0, 0.62f, 0.1f, 0.1f, Skin.Planks, wood, along: true, bottom: true); Pole(0.04f, 2.15f, 0, 0.32f, 2.5f, 0, 0.03f, Skin.Planks, wood); Box(0.14f, 2.76f, 0, 0.78f, 0.04f, 0.5f, Skin.Tin, C(0x8a8478), bottom: true);
                Lathe(0.36f, 2.08f, 0, new[] { (0.17f, 0f), (0.155f, 0.04f), (0.115f, 0.14f), (0.1f, 0.25f), (0.05f, 0.32f), (0.02f, 0.4f) }, 14, Skin.Steel, C(0xb08a44)); Lathe(0.36f, 2.0f, 0, new[] { (0.012f, 0f), (0.03f, 0.04f), (0.012f, 0.1f) }, 6, Skin.Steel, Iron); Pipe(new[] { (0.36f, 2.05f, 0f), (0.12f, 1.7f, -0.05f), (0.085f, 1.2f, -0.05f) }, 0.008f, 4, Skin.Steel, Pale); Box(0, 0.06f, 0, 0.36f, 0.12f, 0.36f, Skin.Concrete, C(0xa39d90));
                Under(0, 0, 0.4f, 0.4f, 0.5f); Solid(0, 1.3f, 0, 0.22f, 2.6f, 0.22f);
            }
            private void FlagPole()
            {
                Box(0, 0.08f, 0, 0.42f, 0.16f, 0.42f, Skin.Concrete, C(0xa39d90)); Lathe(0, 0.16f, 0, new[] { (0.055f, 0f), (0.03f, 5.6f) }, 8, Skin.Paint, C(0xcfc8ba)); Lathe(0, 5.76f, 0, new[] { (0.03f, 0f), (0.06f, 0.04f), (0.03f, 0.1f) }, 8, Skin.Steel, C(0xb08a44));
                Pipe(new[] { (0.05f, 5.7f, 0f), (0.09f, 3f, 0f), (0.065f, 1.15f, 0f) }, 0.006f, 3, Skin.Burlap, Pale); Pipe(new[] { (-0.04f, 5.7f, 0f), (-0.08f, 3f, 0f), (-0.06f, 1.15f, 0f) }, 0.006f, 3, Skin.Burlap, Pale); Box(0.06f, 1.12f, 0, 0.05f, 0.14f, 0.03f, Skin.Steel, Iron);
                foreach (var y in new[] { 0.19f, 0.225f, 0.26f }) Box(0.27f + R(-0.01f, 0.01f), y - 0.13f, 0.02f, 0.42f, 0.034f, 0.34f, Skin.Canvas, C(0x1c1c20), 0.97f); Under(0.1f, 0, 0.7f, 0.5f, 0.5f); Solid(0, 1.2f, 0, 0.24f, 2.4f, 0.24f);
            }

            /// <summary>A bell mouth under a wall, grated, the bars bent where somebody has been through.</summary>
            private void Drain()
            {
                var con = C(0x9a9488); const float R0 = 0.62f; foreach (var s in new[] { -1, 1 }) Box(s * 0.84f, 0.68f, 0.12f, 0.36f, 1.36f, 0.5f, Skin.Concrete, con); Box(0, 1.44f, 0.12f, 2.04f, 0.26f, 0.52f, Skin.Concrete, Shade(con, 0.92f)); Box(0, 0.67f, 0.32f, 1.32f, 1.3f, 0.06f, Skin.Plain, C(0x0b0c0d)); Ring(0, 0.68f, -0.1f, R0, 0.06f, 20, Skin.Concrete, Shade(con, 0.85f));
                for (var k = 0; k < 7; k++) { float x = (k - 3) * 0.165f, h = (float)Math.Sqrt(R0 * R0 - x * x), bend = k is 2 or 3 or 4 ? (k == 2 ? -0.13f : k == 3 ? 0.02f : 0.16f) : 0; if (k == 3) { Pipe(new[] { (x, 0.68f + h, -0.1f), (x + 0.05f, 1.02f, -0.16f), (x + 0.12f, 0.86f, -0.3f) }, 0.018f, 5, Skin.Steel, Iron); continue; } Pipe(new[] { (x, 0.68f - h, -0.1f), (x + bend, 0.68f, -0.12f - Math.Abs(bend) * 0.4f), (x, 0.68f + h, -0.1f) }, 0.018f, 5, Skin.Steel, Iron); }
                Blot(Mark.Puddle, 0, -0.34f, 1.1f, 0.7f, C(0x39403c), 0.7f, 0); Under(0, 0.1f, 2, 0.5f, 0.4f); Solid(0, 0.78f, 0.12f, 2.04f, 1.56f, 0.5f);
            }

            /// <summary>A slate in a frame on a post, the day's lines chalked on it.</summary>
            private void SlatePost()
            {
                var wood = Wood(); var chalk = C(0xd6d8d2); Box(0, 1f, 0.07f, 0.1f, 2f, 0.1f, Skin.Timber, wood, along: true); Box(0, 1.4f, 0, 0.78f, 0.96f, 0.03f, Skin.Plain, C(0x262b2f));
                foreach (var s in new[] { -1, 1 }) { Box(s * 0.41f, 1.4f, -0.01f, 0.06f, 1.08f, 0.06f, Skin.Timber, Shade(wood, 0.85f), along: true); Box(0, 1.4f + s * 0.51f, -0.01f, 0.88f, 0.06f, 0.06f, Skin.Timber, Shade(wood, 0.85f), along: true); }
                for (var row = 0; row < 6; row++) for (float x = -0.32f, end = R(0.12f, 0.32f); x < end;) { var w = R(0.05f, 0.15f); Box(x + w / 2, 1.76f - row * 0.14f, -0.018f, w, row == 0 ? 0.045f : 0.022f, 0.004f, Skin.Plain, Shade(chalk, R(0.75f, 1f))); x += w + 0.04f; }
                Pole(0.3f, 0.87f, -0.03f, 0.33f, 0.62f, -0.03f, 0.005f, Skin.Plain, Dark, 4); Box(0.33f, 0.6f, -0.03f, 0.02f, 0.07f, 0.02f, Skin.Plain, chalk); Under(0, 0.05f, 0.4f, 0.4f); Solid(0, 1f, 0.05f, 0.3f, 2f, 0.2f);
            }

            /// <summary>A counter made from a door laid on two drums: its panels, its hinges and its knob still on it, bowls and a loaf where people eat.</summary>
            private void DoorCounter()
            {
                var paint = Pick(C(0x5f7a74), C(0x7a6a4c), C(0x6d4a40)); const float H = 0.94f; Box(0, H, -0.04f, 2.02f, 0.045f, 0.78f, Skin.Planks, paint, along: true);
                foreach (var s in new[] { -1, 1 })
                {
                    Lathe(s * 0.66f, 0, -0.04f, new[] { (0.28f, 0f), (0.285f, 0.3f), (0.275f, 0.32f), (0.285f, 0.34f), (0.285f, 0.6f), (0.275f, 0.62f), (0.28f, H - 0.024f) }, 12, s < 0 ? Skin.Rust : Skin.Paint, s < 0 ? Own : Shade(Pick(Drums), 0.8f)); Under(s * 0.66f, -0.04f, 0.6f, 0.6f);
                    for (var k = 0; k < 2; k++) { Box(s * 0.48f, H + 0.024f, -0.23f + k * 0.38f, 0.8f, 0.006f, 0.26f, Skin.Planks, Shade(paint, 0.78f), along: true); Box(s * 0.48f, H + 0.028f, -0.23f + k * 0.38f, 0.7f, 0.006f, 0.17f, Skin.Planks, Shade(paint, 1.08f), along: true); }
                    Box(s * 0.7f, H, 0.355f, 0.11f, 0.05f, 0.016f, Skin.Steel, Iron);
                }
                Lathe(0.93f, H + 0.022f, -0.36f, new[] { (0.018f, 0f), (0.018f, 0.03f), (0.034f, 0.045f), (0.03f, 0.075f) }, 8, Skin.Steel, C(0x9a8248));
                for (var k = 0; k < 3; k++) Lathe(-0.72f, H + 0.03f + k * 0.035f, 0.12f, new[] { (0.045f, 0f), (0.085f, 0.055f) }, 10, Skin.Tin, C(0x9c9a92), k == 2, 0.03f, Dark);
                Lathe(0.1f, H + 0.03f, -0.22f, new[] { (0.045f, 0f), (0.09f, 0.06f) }, 10, Skin.Tin, C(0xb0aca0), true, 0.015f, C(0xa8602c)); Pole(0.14f, H + 0.07f, -0.2f, 0.27f, H + 0.13f, -0.13f, 0.006f, Skin.Steel, Iron, 4);
                Box(0.52f, H + 0.036f, 0.1f, 0.36f, 0.02f, 0.24f, Skin.Planks, Wood()); Lump(0.5f, H + 0.045f, 0.1f, 0.13f, 0.06f, 0.075f, 0, Skin.Plain, C(0x9a6a3c), 8, 3);
                Solid(0, 0.5f, -0.04f, 1.96f, 1f, 0.72f);
            }

            /// <summary>A stove made from a drum on bricks, a fire behind its door, and on it a pot the size of a child, its lid pushed back and a ladle in it; the flue goes up behind.</summary>
            private void DrumStove()
            {
                foreach (var s in new[] { -1, 1 }) Box(s * 0.17f, 0.05f, 0, 0.12f, 0.1f, 0.42f, Skin.Brick, C(0xa8705a));
                Lathe(0, 0.1f, 0, new[] { (0.28f, 0f), (0.285f, 0.24f), (0.275f, 0.26f), (0.285f, 0.28f), (0.285f, 0.5f), (0.28f, 0.66f) }, 14, Skin.Rust, Own); Cyl(0, 0.76f, 0, 0.3f, 0.02f, 14, Skin.Steel, Iron);
                Box(0, 0.32f, -0.272f, 0.27f, 0.25f, 0.04f, Skin.Steel, Iron); Box(0, 0.32f, -0.29f, 0.2f, 0.18f, 0.016f, Skin.Plain, Dark); var was = _life; _life = 1.5f; Box(0, 0.29f, -0.3f, 0.17f, 0.09f, 0.01f, Skin.Plain, C(0xff7a20)); _life = was;
                for (var k = 0; k < 3; k++) Box(-0.06f + k * 0.06f, 0.32f, -0.307f, 0.014f, 0.17f, 0.01f, Skin.Steel, Iron);
                var tin = C(0x8d8f8c); Lathe(0, 0.78f, 0, new[] { (0.3f, 0f), (0.325f, 0.05f), (0.33f, 0.6f), (0.345f, 0.62f), (0.345f, 0.645f) }, 16, Skin.Tin, tin, true, 0.05f, C(0xa8602c));
                foreach (var s in new[] { -1, 1 }) Tube(new[] { (s * 0.33f, 1.24f, -0.07f), (s * 0.4f, 1.26f, -0.06f), (s * 0.4f, 1.26f, 0.06f), (s * 0.33f, 1.24f, 0.07f) }, 0.013f, 5, Skin.Steel, Iron);
                Push(0.02f, 1.44f, 0.12f, Turn.Pitch(-9)); Lathe(0, 0, 0, new[] { (0.34f, 0f), (0.33f, 0.02f), (0.05f, 0.05f) }, 16, Skin.Tin, Shade(tin, 0.9f)); Lathe(0, 0.05f, 0, new[] { (0.02f, 0f), (0.035f, 0.03f) }, 7, Skin.Steel, Iron); Pop();
                Pole(-0.12f, 1.3f, -0.2f, -0.2f, 1.72f, -0.3f, 0.011f, Skin.Steel, C(0xb0aca0), 5);
                Cyl(0, 0.3f, 0.36f, 0.06f, 2.2f, 8, Skin.Tin, C(0x6a6a68)); Box(0, 0.5f, 0.3f, 0.11f, 0.11f, 0.14f, Skin.Tin, C(0x6a6a68)); Cyl(0, 2.48f, 0.36f, 0.095f, 0.05f, 8, Skin.Tin, C(0x6a6a68));
                Blot(Mark.Soot, 0, -0.35f, 1.4f, 1.2f, C(0x1a1614), 0.5f); Lamp(0, -0.5f, 3.4f, C(0xff9040), 0.8f, 0.9f); Under(0, 0, 0.66f, 0.66f); Solid(0, 0.75f, 0.02f, 0.62f, 1.5f, 0.62f);
            }

            /// <summary>The ladder up a crane's leg inside its cage of hoops, a chain and a padlock across its foot. (It leans as the leg does.)</summary>
            private void CageLadder()
            {
                var steel = C(0x9a8f4c); const float H = 5.3f; (float, float, float) At(float x, float y, float z) => (-0.4f - 0.48f * y / H + x, y, 0.12f + 0.48f * y / H + z);
                foreach (var s in new[] { -1, 1 }) Tube(new[] { At(s * 0.22f, 0, 0), At(s * 0.22f, H, 0) }, 0.024f, 5, Skin.Steel, steel); for (var y = 0.3f; y < H; y += 0.3f) Tube(new[] { At(-0.22f, y, 0), At(0.22f, y, 0) }, 0.014f, 4, Skin.Steel, Iron);
                for (var y = 2.3f; y < H + 0.01f; y += 0.6f) { var ring = new (float, float, float)[7]; for (var k = 0; k < 7; k++) { var a = k * Math.PI / 6; ring[k] = At(0.36f * (float)Math.Cos(a), y, -0.62f * (float)Math.Sin(a)); } Pipe(ring, 0.018f, 4, Skin.Steel, steel); }
                for (var k = 0; k < 7; k++) { var a = k * Math.PI / 6; float x = 0.36f * (float)Math.Cos(a), z = -0.62f * (float)Math.Sin(a); Tube(new[] { At(x, 2.3f, z), At(x, H, z) }, 0.013f, 4, Skin.Steel, steel); }
                for (var c = 0; c < 2; c++) for (var k = 0; k < 11; k++) { float t = k / 10f, sag = 0.12f * 4 * t * (1 - t); var (x, y, z) = At(-0.25f + 0.5f * t, 1.15f - c * 0.22f - sag, -0.045f); Box(x, y, z, k % 2 == 0 ? 0.062f : 0.036f, k % 2 == 0 ? 0.022f : 0.046f, 0.03f, Skin.Steel, Shade(Iron, 1.25f)); }
                var (lx, ly, lz) = At(0, 0.9f, -0.075f); Box(lx, ly, lz, 0.1f, 0.1f, 0.045f, Skin.Steel, C(0xb48a3c)); Pipe(new[] { (lx - 0.028f, ly + 0.04f, lz), (lx - 0.024f, ly + 0.09f, lz), (lx + 0.024f, ly + 0.09f, lz), (lx + 0.028f, ly + 0.04f, lz) }, 0.007f, 4, Skin.Steel, Iron);
                Under(-0.4f, 0, 0.6f, 0.4f, 0.4f); Solid(-0.45f, 1.1f, 0.15f, 0.55f, 2.2f, 0.2f); Solid(-0.75f, 3.8f, 0.25f, 0.6f, 3f, 0.5f);
            }

            /// <summary>Words painted on the ground, their foot to −z: capitals drawn with a wide brush, so many metres high.</summary>
            private void PaintedWords(string words, float x, float z, float high, Rgb paint)
            {
                float u = high / 4, w = high * 0.16f;
                foreach (var letter in words)
                {
                    // (each stroke from here to there on a grid two wide and four high)
                    var strokes = letter switch { 'A' => "0004 0424 2420 0222", 'E' => "0004 0424 0222 0020", 'F' => "0004 0424 0222", 'G' => "2404 0400 0020 2022 2212", 'H' => "0004 2024 0222", 'I' => "1014", 'L' => "0400 0020", 'R' => "0004 0424 2422 0222 0220", 'T' => "1014 0424", _ => "" };
                    foreach (var s in strokes.Split(' ', StringSplitOptions.RemoveEmptyEntries)) { float x0 = (s[0] - '0') * u, z0 = (s[1] - '0') * u, x1 = (s[2] - '0') * u, z1 = (s[3] - '0') * u; PaintedLine(x + x0, z + z0, x + x1, z + z1, w, paint); }
                    x += (letter == 'I' ? 2.4f : letter == ' ' ? 2f : 3f) * u;
                }
            }
            private void PaintedLine(float x0, float z0, float x1, float z1, float w, Rgb paint)
            {
                float dx = x1 - x0, dz = z1 - z0; Flat((x0 + x1) / 2, 0.02f, (z0 + z1) / 2, (float)Math.Sqrt(dx * dx + dz * dz) + w, w, (float)(Math.Atan2(-dz, dx) * 180 / Math.PI), 0, Skin.Plaster, Shade(paint, R(0.88f, 1f)));
            }

            /// <summary>A weighbridge: a steel plate let into the ground, a painted line and two words round it, a newer line that cuts its corner off,
            /// and the hut beside it with the needle on its dial.</summary>
            private void Weighbridge()
            {
                const float PX = 1.65f, PZ = 1.15f; var plate = C(0x74777a); var old = C(0xc0963a); foreach (var s in new[] { -1, 1 }) Box(s * PX / 2, 0.014f, 0, PX - 0.02f, 0.028f, PZ * 2, Skin.Steel, Shade(plate, R(0.92f, 1.05f)));
                foreach (var s in new[] { -1, 1 }) { Box(0, 0.018f, s * (PZ + 0.04f), PX * 2 + 0.16f, 0.036f, 0.08f, Skin.Steel, Iron); Box(s * (PX + 0.04f), 0.018f, 0, 0.08f, 0.036f, PZ * 2, Skin.Steel, Iron); foreach (var z in new[] { -1, 1 }) Cyl(s * (PX - 0.15f), 0.028f, z * (PZ - 0.15f), 0.05f, 0.01f, 8, Skin.Steel, Dark); }
                for (var row = 0; row < 7; row++) for (var k = 0; k < 10; k++) Flat(-1.48f + k * 0.33f, 0.031f, -0.96f + row * 0.32f, 0.12f, 0.03f, (k + row) % 2 == 0 ? 45 : -45, 0, Skin.Steel, Shade(plate, 1.25f));
                foreach (var s in new[] { -1, 1 }) { PaintedLine(-1.98f, s * 1.48f, 1.98f, s * 1.48f, 0.11f, old); PaintedLine(s * 1.98f, -1.48f, s * 1.98f, 1.48f, 0.11f, old); } PaintedWords("ALL FREIGHT", -0.75f, -2.12f, 0.42f, old); PaintedLine(-3f, 0.05f, -1f, -2.25f, 0.13f, C(0xe4e2d8));
                Push(2.75f, 0, 0.35f);
                var wood = Wood(); Box(0, 1.05f, 0, 1.1f, 2.1f, 1.2f, Skin.Planks, wood); foreach (var x in new[] { -1, 1 }) foreach (var z in new[] { -1, 1 }) Box(x * 0.55f, 1.05f, z * 0.6f, 0.08f, 2.1f, 0.08f, Skin.Timber, Shade(wood, 0.8f), along: true);
                Push(0, 2.17f, 0, Turn.Pitch(-7)); Box(0, 0, 0, 1.5f, 0.05f, 1.65f, Skin.Tin, C(0x8b8f8c), bottom: true); Pop(); Box(0, 1.35f, -0.605f, 0.72f, 0.62f, 0.02f, Skin.Plain, C(0x14181a)); Box(0, 1.02f, -0.68f, 0.86f, 0.05f, 0.18f, Skin.Timber, wood); Box(0.12f, 1.05f, -0.68f, 0.22f, 0.02f, 0.13f, Skin.Plain, C(0xd8cba8));
                Push(-0.56f, 1.42f, 0, Turn.Yaw(90)); Disc(0, 0, -0.05f, 0.34f, 0.05f, 20, Skin.Plain, C(0xe6dfca)); Ring(0, 0, -0.06f, 0.35f, 0.03f, 20, Skin.Steel, Iron);
                for (var k = 0; k < 11; k++) { var a = (-120 + k * 24) * Math.PI / 180; float sx = (float)Math.Sin(a), cy = (float)Math.Cos(a); Pole(sx * 0.26f, cy * 0.26f, -0.105f, sx * 0.31f, cy * 0.31f, -0.105f, 0.006f, Skin.Plain, Dark, 4); }
                Pole(0.04f, 0.05f, -0.11f, -0.19f, -0.17f, -0.11f, 0.009f, Skin.Plain, C(0xb03020), 4); Cyl(0, -0.03f, -0.11f, 0.03f, 0.06f, 8, Skin.Steel, Iron); Pop(); Pipe(new[] { (-0.6f, 1.05f, 0f), (-0.62f, 0.2f, 0f), (-0.8f, 0.04f, 0f) }, 0.03f, 6, Skin.Steel, Iron);
                Under(0, 0, 1.1f, 1.2f); Solid(0, 1.05f, 0, 1.1f, 2.1f, 1.2f); Pop();
            }

            /// <summary>A buggy welded up from what there was: a tube frame with a roll cage, doors off other cars, two seats, fat tyres.</summary>
            private void Buggy() => Racer(false);
            /// <summary>The long one: a nose and a tail plated grey-white, up on blocks.</summary>
            private void BuggyLong() => Racer(true);
            private void Racer(bool lone)
            {
                var pipe = lone ? C(0x5a6066) : C(0x8a8c88); var hull = C(0xc9ccc8); float up = lone ? 0.2f : 0, nose = lone ? 1.95f : 1.5f; const float W = 0.66f;
                foreach (var s in new[] { -1, 1 })
                {
                    Pipe(new[] { (-nose, 0.42f + up, s * W * 0.5f), (-0.9f, 0.4f + up, s * W), (1.1f, 0.4f + up, s * W), (1.6f, 0.52f + up, s * W * 0.7f) }, 0.035f, 6, Skin.Steel, pipe); Pipe(new[] { (-0.75f, 0.82f + up, s * W), (-0.35f, 1.42f + up, s * W * 0.82f), (0.62f, 1.45f + up, s * W * 0.82f), (1.05f, 0.85f + up, s * W) }, 0.032f, 6, Skin.Steel, pipe);
                    Pole(0.62f, 1.45f + up, s * W * 0.82f, 0.62f, 0.4f + up, s * W, 0.028f, Skin.Steel, pipe); foreach (var x in new[] { -0.72f, 0.18f }) Box(x + 0.42f, 0.66f + up, s * (W + 0.03f), 0.86f, 0.48f, 0.035f, Skin.Paint, lone ? Shade(hull, R(0.94f, 1.03f)) : Shade(Pick(Drums), R(0.9f, 1.05f)), 0.97f);
                    foreach (var x in new[] { -1.18f, 1.18f }) { Push(x, 0.4f + (lone ? 0.02f : 0), s * (W + 0.16f), Turn.Pitch(90)); Lathe(0, -0.13f, 0, new[] { (0.24f, 0f), (0.4f, 0.04f), (0.41f, 0.22f), (0.24f, 0.26f) }, 14, Skin.Plain, C(0x2a2a2c)); Cyl(0, -0.135f, 0, 0.2f, 0.275f, 10, Skin.Steel, Shade(Iron, 1.2f)); Pop(); if (lone) Box(x * 0.78f, 0.14f, s * 0.4f, 0.4f, 0.28f, 0.24f, Skin.Timber, Wood()); }
                    Box(-0.02f, 0.62f + up, s * 0.3f, 0.46f, 0.12f, 0.44f, Skin.Canvas, s < 0 ? C(0x5a4030) : C(0x4a5a4a)); Push(0.24f, 0.9f + up, s * 0.3f, new Turn(0.97f, -0.24f, 0, 0.24f, 0.97f, 0, 0, 0, 1)); Box(0, 0, 0, 0.1f, 0.56f, 0.44f, Skin.Canvas, s < 0 ? C(0x5a4030) : C(0x4a5a4a)); Pop();
                }
                foreach (var x in new[] { -0.35f, 0.62f }) Pole(x, 1.435f + up, -W * 0.82f, x, 1.435f + up, W * 0.82f, 0.03f, Skin.Steel, pipe); Box(0, 0.4f + up, 0, 2.2f, 0.05f, W * 1.9f, Skin.Steel, Iron, bottom: true);
                Push(-1.2f, 0.62f + up, 0, null); Box(-0.12f, 0, 0, nose - 0.62f, 0.32f, W * 1.42f, Skin.Paint, lone ? hull : Shade(Pick(Drums), 0.9f), lone ? 0.7f : 0.9f); Pop(); foreach (var s in new[] { -1, 1 }) Glow(-nose - 0.02f, 0.62f + up, s * 0.3f, 0.1f, C(0xffe8b0), 0.5f);
                Box(1.25f, 0.72f + up, 0, 0.66f, 0.42f, 0.7f, Skin.Steel, Shade(Iron, 0.9f)); foreach (var s in new[] { -1, 1 }) Pipe(new[] { (1.2f, 0.9f + up, s * 0.26f), (1.45f, 1.06f + up, s * 0.32f), (1.8f, 1.1f + up, s * 0.32f) }, 0.04f, 7, Skin.Steel, C(0x8a5a3e)); if (lone) Box(1.55f, 1.2f + up, 0, 0.34f, 0.04f, 1.3f, Skin.Paint, hull, bottom: true);
                Ring(-0.42f, 0.94f + up, -0.3f, 0.02f, 0.15f, 8, Skin.Plain, Dark); Under(0, 0, 3.4f, 1.6f, 0.6f); Solid(0, 0.55f + up / 2, 0, 3.4f, 1.1f + up, 1.5f);
            }

            /// <summary>The city's long lorry, its cab to +x: a canvas roof on hoops over a slatted bed with a bench down each side, and a tailboard
            /// with lines of white stencil on it.</summary>
            private void Lorry() => Carrier(false);
            /// <summary>The same with its tailboard let down on its chains.</summary>
            private void LorryDown() => Carrier(true);
            private void Carrier(bool down)
            {
                const float Tail = -4.5f, Front = 1.75f, Bed = 1.2f, Half_ = 1.2f, Eave = 2.15f, Ridge = 3.25f; const float Mid = (Tail + Front) / 2, Long = Front - Tail;
                var grey = C(0x8b9094); var low = Shade(grey, 0.72f); var canvas = C(0x7d8078); var wood = C(0x6f675a); var iron = Shade(Iron, 0.8f); var white = C(0xdadcd6); var glass = C(0x1c2226);
                // under it: the frame, three axles, a tank, the mudguards
                Box(-0.1f, 0.92f, 0, 8.4f, 0.22f, 0.9f, Skin.Steel, iron, bottom: true); Box(0.55f, 0.72f, 0.92f, 1f, 0.46f, 0.42f, Skin.Steel, Shade(iron, 1.2f)); Box(0.55f, 0.72f, -0.92f, 0.8f, 0.4f, 0.4f, Skin.Steel, iron);
                foreach (var s in new[] { -1, 1 })
                {
                    foreach (var x in new[] { 3.15f, -1.75f, -2.95f })
                    {
                        Push(x, 0.5f, s * 1.02f, Turn.Pitch(90)); Lathe(0, -0.15f, 0, new[] { (0.27f, 0.03f), (0.47f, 0f), (0.5f, 0.28f), (0.27f, 0.27f) }, 10, Skin.Plain, C(0x26272a), false); Box(0, 0, 0, 0.42f, 0.2f, 0.42f, Skin.Steel, Shade(low, 0.8f), bottom: true); Pop();
                    }
                    Box(-2.35f, 1.06f, s * 1.02f, 2.3f, 0.05f, 0.36f, Skin.Paint, low);
                    // the bed's sides: three boards with a gap between them, on posts; the bench behind them
                    foreach (var y in new[] { 1.36f, 1.62f, 1.88f }) Box(Mid, y, s * Half_, Long, 0.17f, 0.045f, Skin.Planks, Shade(wood, y < 1.5f ? 0.85f : 1f), along: true);
                    for (var k = 0; k < 4; k++) Box(Tail + 0.08f + k * (Long - 0.16f) / 3, (Bed + Eave) / 2, s * (Half_ + 0.035f), 0.07f, Eave - Bed + 0.1f, 0.05f, Skin.Steel, iron);
                    Box(Mid, 1.62f, s * 0.93f, Long - 0.3f, 0.05f, 0.4f, Skin.Planks, Shade(wood, 1.15f), along: true, bottom: true); Box(Mid, 1.42f, s * 0.8f, Long - 0.4f, 0.34f, 0.05f, Skin.Steel, iron);
                }
                Box(Mid, Bed - 0.03f, 0, Long, 0.1f, 2 * Half_, Skin.Planks, Shade(wood, 0.8f), along: true, bottom: true); Box(Front - 0.02f, 1.7f, 0, 0.06f, 0.95f, 2 * Half_, Skin.Planks, wood);
                // the canvas on its hoops: down over the eaves, slack between one hoop and the next, laced at its hems; one hoop to be seen at the tail
                (float X, float Y, float Z) Over(float u, float v)
                {
                    var a = (v - 0.5f) * 2; float side = Math.Abs(a), hang = Math.Max(0, side - 0.78f) / 0.22f, arc = Math.Min(1, side / 0.78f); var slack = 0.055f * (float)Math.Pow(Math.Sin(u * 3 * Math.PI), 2) * (0.4f + 0.6f * (1 - hang));
                    var y = Eave + 0.32f + (Ridge - Eave - 0.32f) * Root(Math.Max(0, 1 - arc * arc * 0.96f)) - slack - hang * 0.42f; var z = (hang > 0 ? Half_ + 0.03f : Half_ * (0.35f * arc + 0.65f * Sin(arc * 1.5708f))) - slack * 0.4f + 0.02f * hang * Sin(u * 31);
                    return (Tail + Long * u, y, Math.Sign(a) * z);
                }
                Sheet(12, 9, Over, Long, 4.4f, Skin.Canvas, (u, v) => Shade(canvas, (v < 0.05f || v > 0.95f || u < 0.03f || u > 0.97f ? 0.78f : 1f) * (0.94f + 0.07f * Sin(u * 9 + v * 5)) * (u > 0.55f && u < 0.68f && v > 0.6f && v < 0.8f ? 0.86f : 1f)), null, true);
                var hoop = new (float, float, float)[7]; for (var k = 0; k < 7; k++) { var p = Over(0.004f, 0.02f + 0.96f * k / 6); hoop[k] = (p.X + 0.05f, p.Y - 0.05f, p.Z * 0.97f); } Tube(hoop, 0.025f, 4, Skin.Steel, iron);
                // the tailboard: up, or down on its chains
                if (!down) { Box(Tail - 0.03f, 1.58f, 0, 0.06f, 0.8f, 2.36f, Skin.Planks, Shade(grey, 0.9f)); Lines(Tail - 0.065f, 1.8f); }
                else
                {
                    Box(Tail - 0.05f, 0.78f, 0, 0.06f, 0.8f, 2.36f, Skin.Planks, Shade(grey, 0.9f)); Lines(Tail - 0.085f, 1f);
                    foreach (var s in new[] { -1, 1 }) Pole(Tail, 1.75f, s * 1.14f, Tail - 0.09f, 0.62f, s * 1.14f, 0.012f, Skin.Steel, iron, 3);
                }
                void Lines(float x, float top)
                {
                    // (three lines of stencil, too worn to read from above)
                    foreach (var (y, from, words) in new[] { (top, -0.62f, new[] { 0.62f, 0.12f }), (top - 0.21f, -0.84f, new[] { 0.72f, 0.56f }), (top - 0.42f, -0.62f, new[] { 0.66f, 0.2f }) })
                    { var z = from; foreach (var wide in words) { Box(x, y, z + wide / 2, 0.006f, 0.1f, wide, Skin.Plain, white); z += wide + 0.14f; } }
                }
                // the cab: over its wheels, flat in front
                Box(3.12f, 1.5f, 0, 2.5f, 0.86f, 2.34f, Skin.Paint, grey, bottom: true); Box(3.02f, 2.36f, 0, 2.26f, 0.86f, 2.24f, Skin.Paint, grey, 0.9f); Box(2.98f, 2.82f, 0, 2.02f, 0.06f, 2.02f, Skin.Paint, low);
                Push(4.12f, 2.36f, 0, Turn.Roll(6)); Box(0, 0, 0, 0.05f, 0.62f, 1.86f, Skin.Plain, glass); Box(0.02f, 0, 0, 0.05f, 0.64f, 0.06f, Skin.Paint, low); Pop();
                foreach (var s in new[] { -1, 1 })
                {
                    Push(3.25f, 2.36f, s * 1.075f, Turn.Pitch(s * -3)); Box(0, 0, 0, 1.1f, 0.54f, 0.04f, Skin.Plain, glass); Pop(); Box(3.3f, 1.6f, s * 1.175f, 1.02f, 0.02f, 0.03f, Skin.Steel, iron);
                    Pole(4.2f, 2.5f, s * 1.1f, 4.3f, 2.5f, s * 1.36f, 0.015f, Skin.Steel, iron, 3); Box(4.3f, 2.36f, s * 1.38f, 0.05f, 0.36f, 0.2f, Skin.Plain, C(0x2a2e30));
                    Glow(4.39f, 1.42f, s * 0.86f, 0.17f, C(0xfff0d0), 1.2f); Box(3.9f, 0.96f, s * 1.0f, 0.5f, 0.1f, 0.3f, Skin.Steel, iron);
                }
                Box(4.38f, 1.6f, 0, 0.05f, 0.34f, 1.3f, Skin.Steel, Shade(iron, 0.7f)); Box(4.46f, 0.96f, 0, 0.16f, 0.26f, 2.4f, Skin.Steel, Shade(iron, 1.15f)); Pole(1.88f, 1f, -1.02f, 1.88f, 3.3f, -1.02f, 0.06f, Skin.Rust, C(0x6a5a50), 6);
                Under(-0.1f, 0, 8.8f, 2.3f, 0.7f); Solid(Mid, (0.5f + Ridge) / 2, 0, Long + 0.1f, Ridge - 0.5f, 2.46f); Solid(3.17f, 1.65f, 0, 2.74f, 2.3f, 2.4f);
            }

            /// <summary>A camp's own tent: the ridge tent of everywhere, in one grey.</summary>
            private void TentGrey() { _one = C(0x858a8a); Tent(); _one = null; }
            private Rgb? _one;

            /// <summary>A camp's table under a canvas fly on four poles: a lamp on it, a paper under a stone, two folding stools; by it water barrels under a tarp.</summary>
            private void CampFly()
            {
                var grey = C(0x858a8a); var iron = Shade(Iron, 0.9f); const float X = 1.3f, Z = 1.05f, H = 2.05f;
                foreach (var x in new[] { -X, X }) foreach (var z in new[] { -Z, Z }) Pole(x, 0, z, x, H - 0.05f, z, 0.022f, Skin.Steel, iron, 5);
                Sheet(8, 6, (u, v) => ((u - 0.5f) * 2 * (X + 0.12f), H + 0.12f * Sin(v * 3.1416f) - 0.07f * Sin(u * 3.1416f) * (1 - Math.Abs(v - 0.5f)), (v - 0.5f) * 2 * (Z + 0.12f)), 2.8f, 2.3f, Skin.Canvas, (u, v) => Shade(grey, u < 0.05f || u > 0.95f || v < 0.05f || v > 0.95f ? 0.8f : 1f), null, true);
                Box(0, 0.74f, 0.1f, 1.5f, 0.04f, 0.72f, Skin.Planks, C(0x7a6e5c), 1, true, true); foreach (var s in new[] { -1, 1 }) Box(s * 0.62f, 0.37f, 0.1f, 0.05f, 0.72f, 0.6f, Skin.Steel, iron);
                Box(-0.2f, 0.765f, 0.05f, 0.3f, 0.006f, 0.21f, Skin.Plain, C(0xe4e0d2)); Lump(-0.12f, 0.765f, 0.08f, 0.05f, 0.05f, 0.04f, 20, Skin.Concrete, C(0x8a8478), 6, 3);
                Cyl(0.46f, 0.76f, 0.16f, 0.07f, 0.05f, 8, Skin.Steel, iron); Glow(0.46f, 0.88f, 0.16f, 0.1f, C(0xffdca0), 2f); Cyl(0.46f, 0.95f, 0.16f, 0.06f, 0.03f, 8, Skin.Steel, iron);
                foreach (var x in new[] { -0.4f, 0.45f }) { Box(x, 0.44f, -0.62f, 0.36f, 0.04f, 0.34f, Skin.Canvas, Shade(grey, 0.8f), 1, false, true); foreach (var s in new[] { -1, 1 }) Box(x + s * 0.15f, 0.21f, -0.62f, 0.03f, 0.42f, 0.3f, Skin.Steel, iron); }
                foreach (var (x, z) in new[] { (1.95f, 0.5f), (1.95f, -0.1f), (2.5f, 0.45f), (2.5f, -0.15f) }) { Cyl(x, 0, z, 0.26f, 0.82f, 10, Skin.Paint, C(0x8b9094)); Box(x, 0.5f, z - 0.262f, 0.26f, 0.08f, 0.006f, Skin.Plain, C(0xdadcd6)); }
                Sheet(6, 5, (u, v) => { float a = (u - 0.5f) * 1.3f, b = (v - 0.5f) * 1.35f; return (2.22f + a, 0.85f - 0.55f * Math.Max(0, Math.Abs(b) - 0.55f) * (b > 0 ? 3.5f : 0.6f) + 0.012f * Sin(u * 11 + v * 7), 0.18f + b); }, 1.3f, 1.35f, Skin.Canvas, (u, v) => Shade(grey, 0.7f), null, true);
                Under(0, 0.1f, 1.6f, 0.9f, 0.5f); Under(2.22f, 0.18f, 1.2f, 1.2f, 0.6f); Solid(0, 0.4f, -0.1f, 1.6f, 0.8f, 1.5f); Solid(2.22f, 0.42f, 0.18f, 1.12f, 0.84f, 1.2f); foreach (var x in new[] { -X, X }) foreach (var z in new[] { -Z, Z }) Solid(x, 0.9f, z, 0.08f, 1.8f, 0.08f);
            }

            /// <summary>A studio's screen of finished portraits: three framed heads and shoulders on a rail between two footed posts, painted loosely, to be seen from above and not read.</summary>
            private void Portraits()
            {
                var steel = Shade(Iron, 0.8f); const float Post = 1.42f, Wide = 0.68f, Tall = 0.94f, Low = 0.98f;
                foreach (var s in new[] { -1, 1 }) { Pole(s * Post, 0.03f, 0, s * Post, 2.1f, 0, 0.022f, Skin.Steel, steel, 5); Box(s * Post, 0.02f, 0, 0.07f, 0.04f, 0.56f, Skin.Steel, steel); }
                foreach (var y in new[] { Low - 0.06f, 2.0f }) Pole(-Post, y, 0.02f, Post, y, 0.02f, 0.016f, Skin.Steel, steel, 5);
                var grounds = new[] { C(0x3a4a44), C(0x5a3a34), C(0x34465c) }; var skins = new[] { C(0xd8ab88), C(0x8a5a40), C(0xc8946c) };
                var hairs = new[] { C(0xc8c4bc), C(0x4a4644), C(0x9a948c) }; var coats = new[] { C(0x7c2f38), C(0xd8d2c2), C(0x2c2f3a) };
                for (var k = 0; k < 3; k++)
                {
                    float x = (k - 1) * 0.92f, y = Low + Tall / 2; var gilt = k == 1 ? C(0x3c3027) : C(0x9a7a44);
                    Box(x, y, 0, Wide, Tall, 0.03f, Skin.Planks, C(0x4a3e32));
                    foreach (var s in new[] { -1, 1 }) { Box(x + s * Wide / 2, y, -0.012f, 0.055f, Tall + 0.055f, 0.05f, Skin.Planks, gilt); Box(x, y + s * Tall / 2, -0.012f, Wide, 0.055f, 0.05f, Skin.Planks, gilt); }
                    var ground = grounds[k]; var skin = skins[k]; var hair = hairs[k]; var coat = coats[k]; float turn = (k - 1) * 0.03f + 0.015f, full = k == 0 ? 0.05f : 0f, high = k == 2 ? 0.02f : 0.045f;
                    Box(x, y, -0.017f, Wide - 0.05f, Tall - 0.05f, 0.012f, Skin.Plain, ground);
                    // shoulders, neck, hair and face, each a little before the last (nearer, they would cut through each other on the screen)
                    Sheet(8, 1, (u, v) => (x + (2 * u - 1) * 0.29f, Low + 0.03f + v * 0.36f * Bow(u, 0.45f), -0.034f), 0.6f, 0.4f, Skin.Plain, (u, v) => Shade(coat, 1.12f - 0.4f * u));
                    foreach (var s in new[] { -1, 1 }) { Push(x + turn / 2 + s * 0.045f, Low + 0.3f, -0.042f, Turn.Roll(s * -24)); Box(0, 0, 0, 0.03f, 0.2f, 0.008f, Skin.Plain, Shade(coat, 0.7f)); Pop(); }
                    Box(x + turn / 2, Low + 0.42f, -0.044f, 0.09f, 0.16f, 0.012f, Skin.Plain, Shade(skin, 0.74f));
                    Oval(x + turn * 0.7f, Low + 0.62f - full / 2, 0.118f + full * 0.4f, 0.13f + high + full / 2, -0.052f, 6, 5, (u, v) => Shade(hair, 0.8f + 0.35f * v - 0.2f * u));
                    Oval(x + turn, Low + 0.585f, 0.092f, 0.128f, -0.066f, 5, 8, (u, v) => Shade(skin, (1.16f - 0.4f * u) * (v > 0.5f && v < 0.7f ? 0.8f : v > 0.2f && v < 0.3f ? 0.86f : 1f)));
                }
                Under(0, 0, 2.9f, 0.4f, 0.45f); Solid(0, 1.05f, 0, 2.96f, 2.1f, 0.5f);
                float Bow(float u, float to) => (float)Math.Pow(Math.Max(0, 1 - (2 * u - 1) * (2 * u - 1)), to);
                void Oval(float cx, float cy, float rx, float ry, float z, int nu, int nv, Func<float, float, Rgb> tint)
                {
                    Sheet(nu, nv, (u, v) => (cx + (2 * u - 1) * rx * Bow(v, 0.5f), cy + (2 * v - 1) * ry, z), rx * 2, ry * 2, Skin.Plain, tint);
                }
            }

            /// <summary>A dead car, a white cloth laid square over its bonnet.</summary>
            private void CarCloth() { _covered = true; CarWreck(); _covered = false; }
            private bool _covered;
            private void BonnetCloth(Car car)
            {
                var white = C(0xe8e4da); float x0 = car.C1 + 0.05f, x1 = CarLong / 2 - 0.1f;
                Sheet(9, 10, (u, v) =>
                {
                    float x = x0 + (x1 - x0) * u, z = (v - 0.5f) * 1.9f, w = HalfAt(x) * 0.97f, over = Math.Max(0, Math.Abs(z) - w);
                    return (x, BeltAt(car, x) + 0.05f * (1 - z * z / (w * w) * 0.6f) - over * 1.5f + 0.006f * Sin(x * 13 + z * 9), Math.Sign(z) * Math.Min(Math.Abs(z), w + 0.025f));
                }, x1 - x0, 1.9f, Skin.Canvas, (u, v) => Shade(white, u is < 0.06f or > 0.94f || v is < 0.05f or > 0.95f ? 0.84f : 1f), null, true);
            }
        }
    }
}
