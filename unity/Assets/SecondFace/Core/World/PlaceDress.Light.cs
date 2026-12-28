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

        /// <summary>The white in a coloured sign's light, as a share of its strongest colour.</summary>
        public const float White = 0.16f;

        /// <summary>The light a lamp of a colour throws (both as a screen has them). A sign's tube is one colour, and its light was that colour alone: under a green or a red one a face, its clothes and
        /// the ground had one colour with nothing left to tell them apart by (V192). A sign's light has a sixth of white in it; the tube itself stays as it is. A bulb's and a fire's warm light, red before
        /// green before blue, is left alone.</summary>
        public static Rgb Thrown(Rgb tint)
        {
            if (tint.R >= tint.G && tint.G >= tint.B && tint.G > tint.R * 0.42f) return tint;
            var l = Linear(tint); var most = Math.Max(l.R, Math.Max(l.G, l.B)); if (most <= 0f) return tint;
            float On(float c) { c = c * (1 - White) + most * White; return c <= 0.0031308f ? c * 12.92f : 1.055f * (float)Math.Pow(c, 1 / 2.4) - 0.055f; }
            return new Rgb(On(l.R), On(l.G), On(l.B));
        }

        /// <summary>What so many times the moonlit ground come to, laid together.</summary>
        public static float Together(float times) => times <= Adds ? times : Adds + (MostLight - Adds) * (1 - (float)Math.Exp(-(times - Adds) / (MostLight - Adds)));

        /// <summary>The same of a light with a colour: it levels off by its strongest and keeps its colour. (Each colour by itself, a warm lamp's red
        /// levelled off first and its green went on: orange at the edge, yellow further in, nearly white in the middle, a rainbow round every lamp
        /// that stood by another.)</summary>
        public static Rgb Together(Rgb times) { var most = Math.Max(times.R, Math.Max(times.G, times.B)); return times * (Together(most) / most); }

        /// <summary>What a spot comes to, so many times the moon each colour, when a lamp is laid over it that makes <paramref name="with"/> of what would be
        /// <paramref name="were"/> without it: it takes nothing away.</summary>
        public static Rgb Laid(Rgb was, Rgb were, Rgb with)
        {
            Rgb a = Together(were), b = Together(with); return new Rgb(was.R * Math.Max(1f, b.R / a.R), was.G * Math.Max(1f, b.G / a.G), was.B * Math.Max(1f, b.B / a.B));
        }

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
                all.Add(new LampLight { Given = true, P = new DressKit.Pool { X = l.X, Y = h, Z = l.Z, R = r, Tint = Thrown(new Rgb((l.Color >> 16 & 255) / 255f, (l.Color >> 8 & 255) / 255f, (l.Color & 255) / 255f)), A = foot / one } });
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
            return Kept(all);
        }

        private const float Bears = MostLight * 1.25f, Every = 0.5f;

        /// <summary>The same lamps, each no brighter than the ground under it bears: one knows of four before it, and where a dozen shine over one another (a
        /// rich man's terrace) those it does not know of were laid on top, to 19 times the moon. In their order each is dimmed until no spot in its reach
        /// comes over <see cref="Bears"/>, and one that would even at a fifth of itself burns and lights nothing.</summary>
        private static List<LampLight> Kept(List<LampLight> all)
        {
            var kept = new List<LampLight>(all.Count); var laid = new Dictionary<(int, int), Rgb>(); var others = new int[Others]; var spots = new List<((int, int) At, Rgb Now)>();
            foreach (var lamp in all)
            {
                var p = lamp.P; var tint = Linear(p.Tint); kept.Add(lamp); Known(kept, kept.Count - 1, others);
                for (var full = p.A; ; p.A *= 0.75f)
                {
                    if (p.A < full * 0.2f) { kept.RemoveAt(kept.Count - 1); spots.Clear(); break; }
                    spots.Clear(); var most = 0f;
                    for (var i = (int)Math.Ceiling((p.X - p.R) / Every); i * Every <= p.X + p.R; i++)
                    for (var j = (int)Math.Ceiling((p.Z - p.R) / Every); j * Every <= p.Z + p.R; j++)
                    {
                        float x = i * Every, z = j * Every, s = LitBy(p.R, p.A, p.X - x, p.Y, p.Z - z); if (s <= 0) continue;
                        if (!laid.TryGetValue((i, j), out var was)) was = new Rgb(1, 1, 1);
                        Rgb now;
                        if (lamp.Given) now = was + tint * s;   // (the engine's own lights add up, and come first: multiplied, a ring's four corners came to 20 times the moon in its middle, where they make 5)
                        else
                        {
                            float r = 1, g = 1, b = 1;
                            foreach (var o in others) if (o >= 0) { var q = kept[o].P; var by = LitBy(q.R, q.A, q.X - x, q.Y, q.Z - z); if (by <= 0) continue; var t = Linear(q.Tint); r += by * t.R; g += by * t.G; b += by * t.B; }
                            var were = new Rgb(r, g, b); now = Laid(was, were, were + tint * s);
                        }
                        spots.Add(((i, j), now)); float whole = Math.Max(now.R, Math.Max(now.G, now.B)), before = Math.Max(was.R, Math.Max(was.G, was.B));
                        if (whole > before * 1.02f) most = Math.Max(most, whole);   // (a spot that is as bright without it is not its doing)
                    }
                    // (the map's own lights are the engine's: they stay as they are, and what comes after them makes room)
                    if (lamp.Given || most <= Bears) { kept[kept.Count - 1] = new LampLight { Given = lamp.Given, P = p }; break; }
                }
                foreach (var (at, now) in spots) laid[at] = now;
            }
            return kept;
        }

        /// <summary>How far a lamp so far off lights the ground about a spot, 0 to 1: the near light gives way to it (the lamps are laid over the
        /// picture and would brighten it with everything else: <see cref="LampGain"/>).</summary>
        public static float Lamplit(float r, float a, float dx, float dz) =>
            Math.Clamp(1.5f * a * (1f - (float)Math.Sqrt(dx * dx + dz * dz) / (r + 8f)), 0f, 1f);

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
