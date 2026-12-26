using System;
using System.Collections.Generic;

namespace SecondFace.Core.World
{
    /// <summary>
    /// Lamps that light the same ground. Their light is laid over the picture one lamp after the other, each on what the last left
    /// (Shaders/DressLight: that is what lets it cost no light of the engine's and bring out the ground's own colours), and so two of ten
    /// times the moon made a hundred of it, and the four over a market's kitchen, with the map's own light among them, over a thousand: a
    /// white hole in the night, 190 m² of them in one market. So each lamp knows up to <see cref="Others"/> of those before it that reach
    /// where it does, and gives what is missing between what they make together and what they make with it: laid on in any order that is
    /// their sum, and past what one good lamp gives the sum levels off (<see cref="Together"/>). To weaken the lamps by hand instead cost
    /// a third of the lit ground. The shader reckons with the same numbers.
    /// </summary>
    public sealed partial class PlaceDress
    {
        /// <summary>The shader's own strength (Shaders/DressLight, _Gain); up to where lamps simply add up, in times the moonlit ground, and
        /// what no number of them goes over.</summary>
        public const float LampGain = 14f, Adds = 7f, MostLight = 12f;
        /// <summary>How many of the lamps before it one knows; how many a cell's lights can name.</summary>
        public const int Others = 4, Named = 128;
        public const int LampBytes = 12;
        private const float Step = 1.8f;

        /// <summary>A lamp as the light of a place has it: one of the dressing's, or one of the map's own lights, which the engine gives
        /// already (it is not laid over the picture, but what is laid there counts with it).</summary>
        public struct LampLight { public DressKit.Pool P; public bool Given; }

        private static float Linear(float c) => c <= 0.04045f ? c / 12.92f : (float)Math.Pow((c + 0.055f) / 1.055f, 2.4f);
        public static Rgb Linear(Rgb c) => new(Linear(c.R), Linear(c.G), Linear(c.B));

        /// <summary>What so many times the moonlit ground come to, laid together.</summary>
        public static float Together(float times) => times <= Adds ? times : Adds + (MostLight - Adds) * (1 - (float)Math.Exp(-(times - Adds) / (MostLight - Adds)));

        /// <summary>How many times the moon a lamp adds on what lies flat, so far from its middle to a side and so far under it, before its colour.</summary>
        public static float LitBy(float r, float a, float dx, float dy, float dz)
        {
            var d2 = dx * dx + dy * dy + dz * dz; if (d2 >= r * r || d2 < 1e-4f) return 0f;
            var q = 1 - d2 / (r * r); return q * q * LampGain * a * Math.Clamp(dy / (float)Math.Sqrt(d2) * 0.75f + 0.25f, 0f, 1f);
        }

        /// <summary>The lamps of a map in the order in which they know of each other: the map's own lights, then the things' as they lie.</summary>
        public static List<LampLight> Lamps(PlacePlan plan, IReadOnlyList<DressKit.Thing> things)
        {
            var all = new List<LampLight>();
            foreach (var l in plan.Lamps)
            {
                // (a point light of the engine: by the square of the distance, to nothing at its reach; here as strong as it is at its foot)
                float h = Math.Max(0.5f, l.Height), r = Math.Min(25f, l.Range), end = 1 - h * h * h * h / (l.Range * l.Range * l.Range * l.Range); if (h >= r || end <= 0) continue;
                var foot = end * end / (h * h) * l.Intensity / Sky.MoonLit; var one = LitBy(r, 1f, 0, h, 0); if (one <= 0) continue;
                all.Add(new LampLight { Given = true, P = new DressKit.Pool { X = l.X, Y = h, Z = l.Z, R = r, Tint = new Rgb((l.Color >> 16 & 255) / 255f, (l.Color >> 8 & 255) / 255f, (l.Color & 255) / 255f), A = foot / one } });
            }
            foreach (var t in things)
            {
                if (t.Kind.StartsWith("m_", StringComparison.Ordinal)) continue;   // (marks)
                var m = new DressKit.Made(); DressKit.Make(t, m);
                foreach (var p in m.Pools)
                {
                    // (two within a step and of one colour, a stall's bulb and its pot, the troughs along a rich man's walk, are one light)
                    var one = -1;
                    for (var k = 0; k < all.Count && one < 0; k++)
                    {
                        var q = all[k].P; if (all[k].Given || (q.X - p.X) * (q.X - p.X) + (q.Z - p.Z) * (q.Z - p.Z) > Step * Step || Math.Abs(q.Y - p.Y) > 1.5f) continue;
                        if (Math.Abs(q.Tint.R - p.Tint.R) + Math.Abs(q.Tint.G - p.Tint.G) + Math.Abs(q.Tint.B - p.Tint.B) < 0.45f) one = k;
                    }
                    if (one < 0)
                    {
                        // (where more of them shine already than one can know of, it would add to the brightest spot of the place alone: it burns, and lights nothing)
                        var about = 0; foreach (var o in all) { float dx = o.P.X - p.X, dz = o.P.Z - p.Z, r = (o.P.R + p.R) * 0.55f; if (!o.Given && dx * dx + dz * dz < r * r) about++; }
                        if (about <= Others) all.Add(new LampLight { P = p });
                        continue;
                    }
                    var w = all[one].P; var a = w.A / (w.A + p.A);
                    all[one] = new LampLight { P = new DressKit.Pool { X = p.X + (w.X - p.X) * a, Y = p.Y + (w.Y - p.Y) * a, Z = p.Z + (w.Z - p.Z) * a, R = Math.Max(w.R, p.R), Tint = p.Tint * (1 - a) + w.Tint * a, A = Math.Min(1.4f, w.A + p.A) } };
                }
            }
            return all;
        }

        /// <summary>The lamps before one that count most where it shines (−1: none).</summary>
        public static void Known(IReadOnlyList<LampLight> all, int k, int[] others)
        {
            Span<float> best = stackalloc float[Others]; for (var n = 0; n < Others; n++) { others[n] = -1; best[n] = 0f; }
            var p = all[k].P;
            for (var i = 0; i < k; i++)
            {
                var q = all[i].P; float dx = q.X - p.X, dz = q.Z - p.Z, both = p.R + q.R, d2 = dx * dx + dz * dz; if (d2 >= both * both) continue;
                var near = 1 - (float)Math.Sqrt(d2) / both; var w = q.A * near * near; if (w <= best[Others - 1]) continue;
                var n = Others - 1; while (n > 0 && best[n - 1] < w) { best[n] = best[n - 1]; others[n] = others[n - 1]; n--; }
                best[n] = w; others[n] = i;
            }
        }

        /// <summary>A lamp in 12 bytes: its place in centimetres, its reach in decimetres, its colour, its strength to 4, whether it is the map's own.</summary>
        public static byte[] Pack(IReadOnlyList<LampLight> lamps)
        {
            var b = new byte[lamps.Count * LampBytes];
            for (var k = 0; k < lamps.Count; k++)
            {
                var p = lamps[k].P; var o = k * LampBytes;
                void S(int i, float v) { var n = (short)Math.Clamp((int)Math.Round(v * 100), short.MinValue, short.MaxValue); b[o + i] = (byte)n; b[o + i + 1] = (byte)(n >> 8); }
                static byte U(float v) => (byte)Math.Clamp((int)Math.Round(v * 255), 0, 255);
                S(0, p.X); S(2, p.Y); S(4, p.Z); b[o + 6] = (byte)Math.Clamp((int)Math.Round(p.R * 10), 1, 255); b[o + 7] = U(p.Tint.R); b[o + 8] = U(p.Tint.G); b[o + 9] = U(p.Tint.B); b[o + 10] = U(p.A / 4f); b[o + 11] = (byte)(lamps[k].Given ? 1 : 0);
            }
            return b;
        }

        public static LampLight[] UnpackLamps(byte[] b)
        {
            var all = new LampLight[b.Length / LampBytes];
            for (var k = 0; k < all.Length; k++)
            {
                var o = k * LampBytes; float S(int i) => (short)(b[o + i] | b[o + i + 1] << 8) / 100f;
                all[k] = new LampLight { Given = b[o + 11] != 0, P = new DressKit.Pool { X = S(0), Y = S(2), Z = S(4), R = b[o + 6] / 10f, Tint = new Rgb(b[o + 7] / 255f, b[o + 8] / 255f, b[o + 9] / 255f), A = b[o + 10] / 255f * 4f } };
            }
            return all;
        }
    }
}
