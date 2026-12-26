using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Npc;
using SecondFace.Core.Scene;

namespace SecondFace.Core.World
{
    /// <summary>
    /// The ways a place's people and its fights need: from every place a person of the story stands at, by day or night, to the
    /// nearest door; and between the places a fight's people stand at, where the story has a fight. How long each is with nothing
    /// lying about, and with something: what is put down may make none of them longer by more than a fifth
    /// (<see cref="PlaceDress"/> keeps to it; no engine).
    /// </summary>
    public sealed class PlaceErrands
    {
        /// <summary>What a way may be with things about, against what it is without.</summary>
        public const float Longer = 1.2f;
        /// <summary>The people about a fight: how near whoever turns they stand (m).</summary>
        public const float Company = 15f;

        public sealed class Errand
        {
            public string From, To;
            /// <summary>To a door; otherwise between two who fight.</summary>
            public bool Door;
            public int A, B;
            /// <summary>Its length with nothing about (m), and the line it takes.</summary>
            public float Bare;
            public List<(float X, float Z)> Line;
        }

        public readonly List<Errand> All = new();
        /// <summary>Where whoever is in a fight of this place stands (empty: the story has none here).</summary>
        public readonly List<(string Id, float X, float Z)> Fighters = new();

        private readonly PlaceReach _walk;
        private readonly int _n, _m;

        /// <summary>Over the bare walk of a map (<see cref="PlaceWorks.Walk"/> without dressing).</summary>
        public PlaceErrands(MapDef map, PlacePlan plan, PlaceReach bare)
        {
            _walk = bare; _n = bare.Columns; _m = bare.Rows;
            var free = Free(null); var spots = map.Spots ?? new Dictionary<string, Tile>();
            var doors = new List<int>();
            foreach (var w in plan.Walls)
            {
                float dx = w.Bx - w.Ax, dz = w.Bz - w.Az, l = Math.Max(1e-4f, (float)Math.Sqrt(dx * dx + dz * dz));
                foreach (var o in w.Openings) { if (o.Kind == PlacePlan.OpeningKind.Window) continue; var k = Near(free, w.Ax + dx / l * o.At, w.Az + dz / l * o.At, 0.6f); if (k >= 0) doors.Add(k); }
            }
            // who stands where
            var posts = new List<(string Id, int K, bool Turns)>();
            foreach (var p in map.Npcs ?? new List<NpcPlacement>())
            {
                if (!Registry.Npcs.TryGetValue(p.Def ?? "", out var def)) def = null;
                var turns = def != null && (def.Hostile == true || def.HostileIf != null || Provokes(p.Dialogue ?? def.Dialogue));
                var at = new List<(double X, double Y)> { (p.X, p.Y) };
                foreach (var e in p.Schedule ?? def?.Schedule ?? new List<ScheduleEntry>()) if (Schedule.TileOf(e, spots) is { } t) at.Add((t.X, t.Y));
                foreach (var (x, y) in at.Distinct()) Post(p.Id ?? p.Def, x, y, turns);
            }
            foreach (var e in map.Extras ?? new List<ExtrasDef>())
                if (e.HostileIf != null) foreach (var s in e.Spots ?? new List<string>()) if (spots.TryGetValue(s, out var t)) Post(s, t.X, t.Y, true);
            void Post(string id, double x, double y, bool turns)
            {
                var (cx, cz) = plan.Centre(x, y); var k = Near(free, cx, cz, 1.5f);
                if (k >= 0 && !posts.Any(q => q.K == k && q.Id == id)) posts.Add((id, k, turns));
            }
            foreach (var (id, k, _) in posts.GroupBy(p => p.K).Select(g => g.First()))
            {
                var way = new Way(this, free, k, doors, 1); var best = way.First;
                if (best >= 0 && way.Cost(best) >= 1f) Add(way, id, k, "door", best, true);
            }
            // (a fight has whoever turns, whoever stands near them, and the player, who comes in by the arrivals)
            var starts = plan.Markers.Where(m => m.Kind == "spawn").Select(m => (Id: m.Id, K: Near(free, m.X, m.Z, 1.5f))).Where(s => s.K >= 0).ToList();
            foreach (var (id, k, turns) in posts.Where(p => p.Turns).GroupBy(p => p.K).Select(g => g.First()))
            {
                var (x, z) = bare.Middle(k);
                var near = posts.Select(p => (p.Id, p.K)).Concat(starts).GroupBy(p => p.Item2).Select(g => g.First()).Where(p => { var (a, b) = bare.Middle(p.Item2); return p.Item2 != k && (a - x) * (a - x) + (b - z) * (b - z) <= Company * Company; }).ToList();
                var way = new Way(this, free, k, near.Select(p => p.Item2), int.MaxValue);
                if (!Fighters.Any(f => f.X == x && f.Z == z)) Fighters.Add((id, x, z));
                foreach (var (to, b) in near)
                {
                    var (bx, bz) = bare.Middle(b);
                    if (!Fighters.Any(f => f.X == bx && f.Z == bz)) Fighters.Add((to, bx, bz));
                    if (way.Cost(b) is < 1f or float.MaxValue || All.Any(e => !e.Door && e.A == b && e.B == k)) continue;
                    Add(way, id, k, to, b, false);
                }
            }
            void Add(Way way, string from, int a, string to, int b, bool door)
            {
                var line = way.Line(b);
                All.Add(new Errand { From = from, To = to, Door = door, A = a, B = b, Bare = Long(line), Line = line });
            }
        }

        /// <summary>A conversation in which somebody can be brought to blows.</summary>
        private static bool Provokes(string tree)
        {
            if (tree == null || !Registry.Dialogues.TryGetValue(tree, out var d) || d?.Nodes == null) return false;
            static bool Blows(JArray effects) => effects != null && effects.Any(e => e is JObject o && (string)o["event"] is "fight" or "combat");
            return d.Nodes.Values.Any(n => Blows(n.Effects) || n.Options != null && n.Options.Any(o => Blows(o.Effects) || Blows(o.FailEffects)));
        }

        /// <summary>Those that are longer than they may be once what is walked round is there (each quarter metre a person's middle
        /// cannot be in for it), and how long they are; one that is shut altogether has no length.</summary>
        public List<(Errand Way, float Now)> Broken(Func<int, bool> shut)
        {
            var free = Free(shut); var found = new List<(Errand, float)>();
            foreach (var from in All.GroupBy(e => e.A))
            {
                var a = free[from.Key] ? from.Key : -1; if (a < 0) { var (x, z) = _walk.Middle(from.Key); a = Near(free, x, z, 0.8f); }
                int There(int k) { if (free[k]) return k; var (x, z) = _walk.Middle(k); return Near(free, x, z, 0.8f); }
                var way = a < 0 ? null : new Way(this, free, a, from.Select(e => There(e.B)).Where(k => k >= 0), int.MaxValue);
                foreach (var e in from)
                {
                    var b = There(e.B);
                    if (way == null || b < 0 || way.Cost(b) == float.MaxValue) { found.Add((e, float.PositiveInfinity)); continue; }
                    // (by the grid's own steps no way is less than it is, nor more than a twelfth longer)
                    if (way.Cost(b) <= e.Bare * Longer) continue;
                    var now = Long(way.Line(b)); if (now > e.Bare * Longer + PlaceReach.Cell / 2) found.Add((e, now));
                }
            }
            return found;
        }

        private bool[] Free(Func<int, bool> shut)
        {
            var free = new bool[_n * _m];
            for (var k = 0; k < free.Length; k++) free[k] = _walk.ZoneAt(k) != 0 && (shut == null || !shut(k));
            return free;
        }

        private int Near(bool[] free, float x, float z, float within)
        {
            int best = -1, r = (int)Math.Ceiling(within / PlaceReach.Cell), c = _walk.At(x, z); var d = within * within; if (c < 0) return -1;
            for (var j = Math.Max(0, c / _n - r); j <= Math.Min(_m - 1, c / _n + r); j++)
                for (var i = Math.Max(0, c % _n - r); i <= Math.Min(_n - 1, c % _n + r); i++)
                {
                    var k = j * _n + i; if (!free[k]) continue;
                    var (a, b) = _walk.Middle(k); var q = (a - x) * (a - x) + (b - z) * (b - z);
                    if (q < d) { d = q; best = k; }
                }
            return best;
        }

        public static float Long(List<(float X, float Z)> line)
        {
            var s = 0f; for (var k = 1; k < line.Count; k++) s += (float)Math.Sqrt((line[k].X - line[k - 1].X) * (line[k].X - line[k - 1].X) + (line[k].Z - line[k - 1].Z) * (line[k].Z - line[k - 1].Z));
            return s;
        }

        /// <summary>The shortest ways from one quarter metre to so many of the others, the nearest first, over what is free.</summary>
        private sealed class Way
        {
            private readonly PlaceErrands _of; private readonly bool[] _free; private readonly float[] _cost; private readonly int[] _from;

            /// <summary>The nearest of them (−1: none can be come to).</summary>
            public readonly int First = -1;

            public Way(PlaceErrands of, bool[] free, int start, IEnumerable<int> to, int many)
            {
                var left = new HashSet<int>(to); many = Math.Min(many, left.Count);
                _of = of; _free = free; int n = of._n, m = of._m; _cost = new float[n * m]; _from = new int[n * m]; Array.Fill(_cost, float.MaxValue);
                var heap = new PlaceDress.Heap(); _cost[start] = 0; _from[start] = -1; heap.Add(0, start);
                while (heap.Count > 0 && many > 0)
                {
                    var (c, k) = heap.Take(); if (c > _cost[k]) continue;
                    if (left.Remove(k)) { if (First < 0) First = k; if (--many == 0) break; }
                    int i = k % n, j = k / n;
                    for (var dj = -1; dj <= 1; dj++)
                        for (var di = -1; di <= 1; di++)
                        {
                            if (di == 0 && dj == 0) continue;
                            int a = i + di, b = j + dj; if (a < 0 || b < 0 || a >= n || b >= m) continue;
                            var q = b * n + a; if (!free[q] || di != 0 && dj != 0 && !free[j * n + a] && !free[b * n + i]) continue;
                            var step = c + (di != 0 && dj != 0 ? 1.41421356f : 1f) * PlaceReach.Cell;
                            if (step >= _cost[q] - 1e-4f) continue;
                            _cost[q] = step; _from[q] = k; heap.Add(step, q);
                        }
                }
            }

            public float Cost(int k) => _cost[k];

            /// <summary>The way to there drawn tight: from corner to corner, as a person walks it.</summary>
            public List<(float X, float Z)> Line(int to)
            {
                var steps = new List<int>(); for (var k = to; k >= 0; k = _from[k]) steps.Add(k);
                var line = new List<(float X, float Z)> { _of._walk.Middle(steps[0]) }; var at = 0;
                while (at < steps.Count - 1)
                {
                    int far = at + 1, blind = 0;
                    for (var k = at + 2; k < steps.Count && blind < 24; k++) if (Sees(steps[at], steps[k])) { far = k; blind = 0; } else blind++;
                    at = far; line.Add(_of._walk.Middle(steps[at]));
                }
                return line;
            }

            private bool Sees(int a, int b)
            {
                int n = _of._n; float ai = a % n, aj = a / n, di = b % n - ai, dj = b / n - aj; var steps = (int)Math.Ceiling(Math.Max(Math.Abs(di), Math.Abs(dj)) * 3);
                for (var s = 1; s < steps; s++) { int i = (int)Math.Round(ai + di * s / steps), j = (int)Math.Round(aj + dj * s / steps); if (!_free[j * n + i]) return false; }
                return true;
            }
        }
    }
}
