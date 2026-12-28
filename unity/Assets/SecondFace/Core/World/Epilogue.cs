using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Dialogue;
using SecondFace.Core.Scene;
using SecondFace.Core.State;

namespace SecondFace.Core.World
{
    /// <summary>Someone a closing page may show: who, and what must hold for them to be in it.</summary>
    public sealed class SlidePerson
    {
        public string Npc;
        public JObject If;
    }

    /// <summary>A closing page's picture as the content asks for it (the <c>slide</c> event's data): a spot of one of the
    /// game's own maps, who stands there, the player themselves some years on, the light and the weather.</summary>
    public sealed class SlideOrder
    {
        public string Slide, Variant, Place, Spot, Light, Weather;
        public readonly List<SlidePerson> People = new();
        /// <summary>The player is in the picture, this many years older (null: they are not in it).</summary>
        public int? Years;

        /// <summary>Reads the event's data (null when it names no place).</summary>
        public static SlideOrder From(JToken data)
        {
            var o = data as JObject;
            var place = (string)o?["place"];
            if (string.IsNullOrEmpty(place)) return null;
            var s = new SlideOrder
            {
                Slide = (string)o["slide"], Variant = (string)o["variant"], Place = place, Spot = (string)o["spot"],
                Light = (string)o["light"], Weather = (string)o["weather"],
            };
            if (o["pc"] is JObject pc) s.Years = (int?)pc["years"] ?? 0;
            foreach (var p in o["people"] as JArray ?? new JArray())
                if (!string.IsNullOrEmpty((string)p["npc"])) s.People.Add(new SlidePerson { Npc = (string)p["npc"], If = p["if"] as JObject });
            return s;
        }
    }

    /// <summary>Where one person of a picture stands: metres east and north of its spot, and the way they face (degrees from
    /// north towards east).</summary>
    public readonly struct SlideStand
    {
        public readonly float X, Z, Yaw;
        public SlideStand(float x, float z, float yaw) { X = x; Z = z; Yaw = yaw; }
    }

    /// <summary>
    /// The rules of the closing pages (the content's <c>slide</c>, <c>photo</c> and <c>credits</c>): each page is a node of
    /// one conversation that turns itself, its picture a still made in the world. Pure: which people are in a picture, how
    /// they stand about its spot, the hour and the weather its words mean, how far the player has aged, which page is next
    /// and where an interrupted one goes on. Game <c>Epilogue</c> builds the pictures from it.
    /// </summary>
    public static class Epilogue
    {
        /// <summary>The conversation the pages are nodes of, and the flags it keeps: the story has ended, all has been told,
        /// the reader asked for the last page.</summary>
        public const string Tree = "d_a3_epilogue", Ended = "a3_end", Told = "ep_done", Skip = "ep_skip";
        /// <summary>The slot the content saves to before the point of no return (its <c>save</c> event).</summary>
        public const string StepsSlot = Save.SaveManager.Story;
        /// <summary>The years in which the clothes a person goes on wearing are worn out.</summary>
        public const float WornYears = 19f;

        // ---- the words --------------------------------------------------------------------------------------------------

        /// <summary>The hour a light word means (the sun rises about 5:30 and sets about 18:30, <see cref="Sky"/>): dawn and
        /// dusk with the sun low and up, day before noon while shadows are long enough to model a face, night well after dark.
        /// Null for a word the pages do not use; no word is day.</summary>
        public static double? Hour(string light) => light switch
        {
            null or "" or "day" => 10.0, "dawn" => 6.2, "dusk" => 17.8, "night" => 21.5, _ => null,
        };

        /// <summary>The weather a word means (no word: clear); null for a word the pages do not use.</summary>
        public static WeatherKind? Weather(string word) => word switch
        {
            null or "" or "clear" => WeatherKind.Clear, "haze" => WeatherKind.Haze, "dust" => WeatherKind.Dust, "storm" => WeatherKind.Storm,
            "rain" => WeatherKind.Rain, "fog" => WeatherKind.Fog, "snow" => WeatherKind.Snow, _ => null,
        };

        /// <summary>How far the years have gone into the player's clothes (0 as they are, 1 worn out); their face and hair go by
        /// their age (<see cref="Npc.Ageing"/>).</summary>
        public static float Worn(int? years) => Math.Clamp((years ?? 0) / WornYears, 0f, 1f);

        // ---- the pages --------------------------------------------------------------------------------------------------

        /// <summary>The last page has been read (the story is told: such a game is finished).</summary>
        public static bool Finished(GameState g) => g != null && g.FlagTruthy(Told);

        /// <summary>The pages had begun and were broken off (the game was closed on one): they go on from the first not yet
        /// shown when the game is loaded.</summary>
        public static bool Interrupted(GameState g, DialogueDef tree)
        {
            if (g == null || tree == null || !g.FlagTruthy(Ended) || g.FlagTruthy(Told)) return false;
            return Slides(tree).Any(s => g.Flag("ep_" + s.Slide) != null);
        }

        /// <summary>The node a turn of the page opens now (the conversation's own start list; null when it has none).</summary>
        public static string Next(DialogueDef tree, GameState g) =>
            tree?.Start.FirstOrDefault(s => s.If == null || Logic.Test(s.If, g))?.Node;

        /// <summary>A node's picture (null for a page without one: the last).</summary>
        public static SlideOrder SlideOf(NodeDef node)
        {
            foreach (var e in node?.Effects ?? new JArray())
                if ((string)e["event"] == "slide") return SlideOrder.From(e["data"]);
            return null;
        }

        /// <summary>Every page's picture, in the conversation's order of nodes.</summary>
        public static IEnumerable<SlideOrder> Slides(DialogueDef tree) => tree.Nodes.Values.Select(SlideOf).Where(s => s != null);

        // ---- who is in a picture ------------------------------------------------------------------------------------------

        /// <summary>The people of a picture as this story has them: those whose condition holds, the living, each once.</summary>
        public static List<string> Cast(SlideOrder s, GameState g)
        {
            var who = new List<string>();
            foreach (var p in s.People)
                if (!who.Contains(p.Npc) && (p.If == null || Logic.Test(p.If, g)) && !Dead(g, p.Npc)) who.Add(p.Npc);
            return who;
        }

        private static bool Dead(GameState g, string id) =>
            g.Npcs.Any(kv => kv.Value.Dead == true && (kv.Key == id || kv.Key.EndsWith("/" + id, StringComparison.Ordinal)));

        // ---- how they stand -----------------------------------------------------------------------------------------------

        /// <summary>The least two people of a picture stand apart, what they are set out at, and the furthest any stands from
        /// the spot (m).</summary>
        public const float Apart = 0.8f, Room = 1.15f, Reach = 6f;

        /// <summary>
        /// Sets <paramref name="count"/> people about a spot as people stand who are together: a loose horseshoe open towards
        /// whoever looks at them (<paramref name="open"/>, degrees from north towards east), each turned to its middle but not
        /// squarely, no two at the same distance or spacing; more than seven make a second row in the gaps of the first. One
        /// alone stands on the spot, turned a little from the looker; two stand across from one another. Each is moved to the
        /// nearest clear ground where <paramref name="stands"/> says their own place is not (metres from the spot), never
        /// nearer than <see cref="Apart"/> to another or to <paramref name="others"/> already there. Fewer come back when there is no room
        /// within <see cref="Reach"/>. The first is the one nearest the looker's middle. Same seed, same picture.
        /// </summary>
        public static List<SlideStand> Arrange(int count, float open, Func<float, float, bool> stands, uint seed, IReadOnlyList<(float X, float Z)> others = null)
        {
            var rng = new Rng(seed == 0 ? 1u : seed);
            float Jitter(float by) => (float)(rng.Next() * 2 - 1) * by;
            var placed = new List<SlideStand>();
            if (count <= 0) return placed;
            bool Clear(float x, float z)
            {
                if (x * x + z * z > Reach * Reach) return false;
                foreach (var p in placed) if (Sq(p.X - x) + Sq(p.Z - z) < Apart * Apart) return false;
                foreach (var o in others ?? Array.Empty<(float X, float Z)>()) if (Sq(o.X - x) + Sq(o.Z - z) < Apart * Apart) return false;
                return stands == null || stands(x, z);
            }
            foreach (var (bearing, out_) in Places(count))
            {
                var a = (open + bearing + Jitter(count == 1 ? 0f : 5f)) * Math.PI / 180;
                var r = out_ * (1f + Jitter(0.07f));
                if (Find((float)(Math.Sin(a) * r), (float)(Math.Cos(a) * r), Clear) is not { } at) continue;
                // the middle they turn to lies a little towards the looker, so nobody has their back quite to the picture
                var o = open * Math.PI / 180;
                float mx = (float)Math.Sin(o) * (count == 1 ? 2f : 0.7f), mz = (float)Math.Cos(o) * (count == 1 ? 2f : 0.7f);
                var yaw = (float)(Math.Atan2(mx - at.X, mz - at.Z) * 180 / Math.PI) + (count == 1 ? (rng.Next() < 0.5 ? -1f : 1f) * (22f + (float)rng.Next() * 14f) : Jitter(14f));
                placed.Add(new SlideStand(at.X, at.Z, (yaw % 360f + 360f) % 360f));
            }
            return placed;
        }

        /// <summary>The places of a group: each a bearing from the side it is open to and a distance from the middle, the
        /// middle ones first.</summary>
        private static IEnumerable<(float Bearing, float Out)> Places(int count)
        {
            if (count == 1) { yield return (0f, 0f); yield break; }
            if (count == 2) { yield return (112f, 0.68f); yield return (-104f, 0.68f); yield break; }
            // the first row: up to seven on an arc of at most 230°, wide enough for them to stand apart
            var first = Math.Min(count, count > 7 ? (count + 1) / 2 + 1 : 7);
            var arc = Math.Min(230f, 75f * (first - 1));
            var step = arc / (first - 1);
            var r = Math.Max(1.05f, Room / (2f * (float)Math.Sin(step * Math.PI / 360)));
            foreach (var i in FromMiddle(first)) yield return (180f - arc / 2 + i * step, r);
            var second = count - first;
            if (second <= 0) yield break;
            // the second in the first's gaps
            foreach (var i in FromMiddle(second))
                yield return (180f - arc / 2 + (i + 0.5f + (first - 1 - second) / 2f) * step, r + Room);
        }

        private static IEnumerable<int> FromMiddle(int n) => Enumerable.Range(0, n).OrderBy(i => Math.Abs(i - (n - 1) / 2f)).ThenBy(i => i);

        /// <summary>The clear ground nearest a point: itself, then rings about it a step wider each.</summary>
        private static (float X, float Z)? Find(float x, float z, Func<float, float, bool> clear)
        {
            if (clear(x, z)) return (x, z);
            for (var r = 0.25f; r <= Reach; r += 0.25f)
            {
                var n = (int)Math.Ceiling(2 * Math.PI * r / 0.35);
                (float X, float Z)? best = null;
                var near = double.MaxValue;
                for (var i = 0; i < n; i++)
                {
                    double a = 2 * Math.PI * i / n;
                    float cx = x + (float)Math.Sin(a) * r, cz = z + (float)Math.Cos(a) * r;
                    // (of a ring's points, the one nearest the middle: a group keeps together)
                    var d = cx * cx + cz * cz;
                    if (d < near && clear(cx, cz)) { near = d; best = (cx, cz); }
                }
                if (best != null) return best;
            }
            return null;
        }

        private static float Sq(float v) => v * v;

        /// <summary>A number a picture is always set out by (FNV-1a of its name).</summary>
        public static uint Seed(SlideOrder s)
        {
            var h = 2166136261u;
            foreach (var c in s.Slide + "/" + s.Variant) h = unchecked((h ^ c) * 16777619u);
            return h == 0 ? 1u : h;
        }

        // ---- a map's ground --------------------------------------------------------------------------------------------------

        /// <summary>A person's room to stand: how far their middle keeps from a wall's face and from a thing's (m).</summary>
        public const float Body = 0.35f;

        /// <summary>Whether a person can stand at a point about a spot (metres from it) by the map's drawn plan: on the map, not
        /// in a wall, a rock, a fence or a thing, and in the same room or the same open ground as the spot, with no wall
        /// between. The spot itself always stands (its author put it there). For a place that is not built, and for tests;
        /// in a built one the ground walked on says.</summary>
        public static Func<float, float, bool> Ground(PlacePlan plan, float spotX, float spotZ)
        {
            bool In(float x, float z) => Math.Abs(x) < plan.Width / 2 - Body && Math.Abs(z) < plan.Depth / 2 - Body;
            return (dx, dz) =>
            {
                if (dx * dx + dz * dz < 0.01f) return true;
                float x = spotX + dx, z = spotZ + dz;
                if (!In(x, z)) return false;
                foreach (var w in plan.Walls)
                    if (Distance(x, z, w.Ax, w.Az, w.Bx, w.Bz) < Body + 0.25f || (w.Height >= PlacePlan.FenceHeight && Cross(spotX, spotZ, x, z, w.Ax, w.Az, w.Bx, w.Bz))) return false;
                foreach (var f in plan.Fences)
                    if (Distance(x, z, f.Ax, f.Az, f.Bx, f.Bz) < Body + 0.1f || Cross(spotX, spotZ, x, z, f.Ax, f.Az, f.Bx, f.Bz)) return false;
                foreach (var m in plan.Masses)
                    if (x > m.X0 - Body && x < m.X1 + Body && z > m.Z0 - Body && z < m.Z1 + Body) return false;
                foreach (var i in plan.Items)
                    if (Sq(i.X - x) + Sq(i.Z - z) < Sq(Body + 0.45f * Math.Max(1f, i.Scale))) return false;
                return true;
            };
        }

        /// <summary>The step of the walk about a spot (m), and how near the spot the ground it starts from may lie (a spot on a bench is no
        /// ground: they stand before it).</summary>
        private const float Pace = 0.25f, Off = 2f;

        /// <summary>Of the free ground about a spot what a person gets to from it by a short way, as the walked ground itself is asked
        /// (metres from the spot): by a rule that says only whether a point is free, one came to stand in the gap between a bench and
        /// the planters behind it and one on the far side of a table (2026-12-28). Walked in steps of a quarter of a metre from the widest
        /// free ground there is within <see cref="Off"/> of the spot; where there is none, <paramref name="free"/> alone says.</summary>
        public static Func<float, float, bool> Near(Func<float, float, bool> free)
        {
            const int h = (int)((Reach + 1f) / Pace), n = 2 * h + 1;
            var open = new bool[n * n]; var part = new int[n * n]; var sizes = new List<int> { 0 };
            float Of(int i) => (i - h) * Pace;
            for (var k = 0; k < open.Length; k++) open[k] = free(Of(k % n), Of(k / n));
            IEnumerable<(int K, float Way)> Beside(int k)
            {
                int i = k % n, j = k / n;
                for (var b = Math.Max(0, j - 1); b <= Math.Min(n - 1, j + 1); b++)
                    for (var a = Math.Max(0, i - 1); a <= Math.Min(n - 1, i + 1); a++)
                    {
                        // (across a corner only where both sides of it are free)
                        if ((a == i && b == j) || !open[b * n + a] || !open[b * n + i] || !open[j * n + a]) continue;
                        yield return (b * n + a, a != i && b != j ? Pace * 1.4142f : Pace);
                    }
            }
            var stack = new Stack<int>();
            for (var k = 0; k < open.Length; k++)
            {
                if (!open[k] || part[k] != 0) continue;
                var size = 0; part[k] = sizes.Count; stack.Push(k);
                while (stack.Count > 0) { var c = stack.Pop(); size++; foreach (var (b, _) in Beside(c)) if (part[b] == 0) { part[b] = sizes.Count; stack.Push(b); } }
                sizes.Add(size);
            }
            var first = -1;
            for (var k = 0; k < open.Length; k++)
            {
                float x = Of(k % n), z = Of(k / n);
                if (!open[k] || x * x + z * z > Off * Off) continue;
                if (first < 0 || sizes[part[k]] > sizes[part[first]] || (part[k] == part[first] && Sq(x) + Sq(z) < Sq(Of(first % n)) + Sq(Of(first / n)))) first = k;
            }
            if (first < 0) return free;
            float fx = Of(first % n), fz = Of(first / n);
            var way = new float[n * n]; for (var k = 0; k < way.Length; k++) way[k] = float.MaxValue;
            var next = new Queue<int>(); way[first] = 0f; next.Enqueue(first);
            while (next.Count > 0) { var c = next.Dequeue(); foreach (var (b, step) in Beside(c)) if (way[c] + step < way[b] - 1e-4f) { way[b] = way[c] + step; next.Enqueue(b); } }
            return (x, z) =>
            {
                int i = (int)Math.Round(x / Pace) + h, j = (int)Math.Round(z / Pace) + h;
                if (i < 0 || j < 0 || i >= n || j >= n || way[j * n + i] == float.MaxValue) return false;
                return way[j * n + i] < (float)Math.Sqrt(Sq(x - fx) + Sq(z - fz)) * 1.5f + 0.5f && free(x, z);
            };
        }

        private static float Distance(float px, float pz, float ax, float az, float bx, float bz)
        {
            float dx = bx - ax, dz = bz - az, l2 = dx * dx + dz * dz;
            var t = l2 < 1e-6f ? 0f : Math.Clamp(((px - ax) * dx + (pz - az) * dz) / l2, 0f, 1f);
            return (float)Math.Sqrt(Sq(px - ax - t * dx) + Sq(pz - az - t * dz));
        }

        /// <summary>Whether the way from p to q crosses the line from a to b.</summary>
        private static bool Cross(float px, float pz, float qx, float qz, float ax, float az, float bx, float bz)
        {
            static float Side(float ax, float az, float bx, float bz, float x, float z) => (bx - ax) * (z - az) - (bz - az) * (x - ax);
            return Side(ax, az, bx, bz, px, pz) * Side(ax, az, bx, bz, qx, qz) < 0 && Side(px, pz, qx, qz, ax, az) * Side(px, pz, qx, qz, bx, bz) < 0;
        }

        /// <summary>Whether a map is a stretch of country beside a road and no place of its own (nothing holds it: its
        /// pictures are made by a real road).</summary>
        public static bool Roadside(string map, Func<string, string> placeOf) => Registry.Maps.ContainsKey(map) && Goto.Resolve(map, null, placeOf) == null;

        /// <summary>The road the country's pictures are made by, how far clear of a place they are, how far off the road rough
        /// country is, and how far about them the ground is dry (m).</summary>
        private const string RoadFrom = "shale", RoadTo = "tollhouse";
        public const float RoadClear = 60f, Rough = 45f, DryFor = 60f;

        /// <summary>A roadside map's spot in the open country, in the world's own terms, and the way the road runs there (degrees):
        /// by a real road, clear of its towns, <paramref name="dry"/> all about; rough country lies some way off it. Null when no
        /// road is drawn.</summary>
        public static (float X, float Z, float Way)? Country(WorldLayout layout, Scene.MapDef map, string spot, Func<float, float, bool> dry)
        {
            var off = map.Id == "wild_rough" ? Rough : 0f;
            var (on, right) = Journey.Offset(map, spot);
            (float X, float Z) Of(float x, float z, float dx, float dz) =>
                (x + dx * (float)on + dz * ((float)right + off), z + dz * (float)on - dx * ((float)right + off));
            bool Stands(float x, float z)
            {
                foreach (var p in layout.Places.Values) if (p.Contains(x, z, RoadClear + off)) return false;
                if (dry == null) return true;
                for (var a = 0; a < 8; a++)
                    for (var r = 12f; r <= DryFor; r += 24f)
                        if (!dry(x + (float)Math.Cos(a * Math.PI / 4) * r, z + (float)Math.Sin(a * Math.PI / 4) * r)) return false;
                return dry(x, z);
            }
            var at = Journey.Point(layout, RoadFrom, RoadTo, off > 0f ? 0.35 : 0.6, Stands) ?? Journey.Point(layout, RoadFrom, RoadTo, 0.5, null);
            if (at is not { } q) return null;
            var s = Of(q.X, q.Z, q.DirX, q.DirZ);
            return (s.X, s.Z, (float)(Math.Atan2(q.DirX, q.DirZ) * 180 / Math.PI));
        }
    }
}
