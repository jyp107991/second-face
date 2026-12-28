using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Scene;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>What lies about in the places (Core <see cref="PlaceDress"/>): thick, the same every time, off the ways people
    /// walk, and within what a phone draws. Over every map of the world, its cells and its ruins.</summary>
    public class PlaceDressTests
    {
        private static WorldLayout _layout;
        private static readonly Dictionary<string, (PlaceDress Dress, PlacePlan Plan, PlaceReach Bare)> Made = new();

        [OneTimeSetUp]
        public void Load()
        {
            ContentFixture.Db();
            var world = Path.Combine(ContentFixture.ContentDir(), "..", "world");
            _layout = WorldLayout.Read(File.ReadAllText(Path.Combine(world, "places.json")), File.ReadAllText(Path.Combine(world, "roads.json")));
            foreach (var id in Ids()) Made[id] = Dress(id);
        }

        private static IEnumerable<string> Ids() =>
            PlaceWorks.Ids.Select(p => _layout.Places[p].Map).Concat(PlaceCells.All.Select(c => c.Map)).Concat(PlaceWorks.Ruins(_layout).Select(p => _layout.Places[p].Map)).Distinct().Where(m => Registry.Maps.ContainsKey(m));

        private static string Region(string map) => _layout.Places.Values.FirstOrDefault(p => p.Map == map)?.Region ?? _layout.Places[PlaceCells.For(map).Place].Region;

        private static (PlaceDress, PlacePlan, PlaceReach) Dress(string id)
        {
            var map = Registry.Maps[id];
            var walk = PlaceWorks.Walk(map, out var plan, out var city, out var country, Region(id), _layout);
            return (PlaceDress.Of(map, plan, walk, city, country, PlaceWorks.Ruins(_layout).Any(p => _layout.Places[p].Map == id)), plan, walk);
        }

        [Test]
        public void AMapIsDressedTheSameWayEveryTime()
        {
            foreach (var id in new[] { "shale", "md_market", "cistern9", "an_spindle" })
                Assert.That(PlaceDress.Pack(Dress(id).Item1.Things), Is.EqualTo(PlaceDress.Pack(Made[id].Dress.Things)), id);
        }

        [Test]
        public void NoPostOrThingIsCutOffAndNoFloorIsClosed()
        {
            var wrong = new List<string>();
            foreach (var (id, (dress, plan, bare)) in Made)
            {
                var after = PlaceWorks.Walk(Registry.Maps[id], out _, Region(id), _layout, dress.Solids);
                var spawns = plan.Markers.Where(m => m.Kind == "spawn").ToList();
                var from = new HashSet<int>(spawns.SelectMany(m => bare.At(m))); var to = new HashSet<int>(spawns.SelectMany(m => after.At(m)));
                wrong.AddRange(plan.Markers.Where(m => m.Kind != "spawn" && bare.At(m).Overlaps(from) && !after.At(m).Overlaps(to)).Select(m => $"{id}: {m.Kind} {m.Id} is cut off"));
                float a = from.Where(z => z > 0).Sum(z => bare.Area(z)), b = to.Where(z => z > 0).Sum(z => after.Area(z));
                if (b < a * 0.86f) wrong.Add($"{id}: {a:0} m² could be walked, {b:0} still can");
            }
            Assert.That(wrong, Is.Empty);
        }

        /// <summary>From every arrival all that it reached on the bare ground is still reached, the other arrivals with it, with everything standing there that the
        /// builder puts about: the dressing and the yards' scenes together (2026-12-27: a bench with its table shut a sea wall behind whoever came in, and
        /// nothing saw it: a post was asked for from any arrival, and one lay beyond the bench).</summary>
        [Test]
        public void EveryArrivalReachesAllItReachedWithEverythingStandingThere()
        {
            var wrong = new List<string>(); int scenes = 0, asked = 0;
            foreach (var (id, (dress, plan, bare)) in Made)
            {
                var map = Registry.Maps[id]; PlaceWorks.Walk(map, out _, out var city, out var country, Region(id), _layout);
                var yards = PlaceWorks.Yards(map, plan, city, country, PlaceWorks.Ruins(_layout).Any(p => _layout.Places[p].Map == id)); scenes += yards.Count;
                var points = plan.Markers.Select(m => (m.X, m.Z)).ToList(); var by = new bool[bare.Columns * bare.Rows];
                foreach (var y in yards)
                {
                    if (PlaceYards.Parts(bare, by, y.X, y.Z, y.Radius, points)) wrong.Add($"{id}: a {y.Kind} at {y.X:0.0}, {y.Z:0.0} parts the ground it stands on");
                    foreach (var k in PlaceYards.Under(bare, y.X, y.Z, y.Radius)) by[k] = true;
                }
                var walk = PlaceWorks.Walk(map, out _, Region(id), _layout, dress.Solids); int n = walk.Columns, all = n * walk.Rows;
                var none = new bool[all]; var taken = new bool[all]; foreach (var y in yards) foreach (var k in PlaceYards.Under(walk, y.X, y.Z, y.Radius)) taken[k] = true;
                foreach (var s in plan.Markers.Where(m => m.Kind == "spawn"))
                {
                    var before = From(bare, none, s); var now = From(walk, taken, s); var dressed = From(walk, none, s);
                    foreach (var m in plan.Markers.Where(m => m != s && Cells(bare, m).Any(k => before[k])))
                    {
                        asked++; if (!Cells(walk, m).Any(k => now[k])) wrong.Add($"{id}: {m.Kind} {m.Id} is not reached from {s.Id}{(Cells(walk, m).Any(k => dressed[k]) ? " for the yards' scenes" : "")}");
                    }
                }
            }
            Console.WriteLine($"{Made.Count} maps, {scenes} scenes in their yards, {asked} ways from an arrival");
            Assert.That(scenes, Is.GreaterThan(100)); Assert.That(wrong, Is.Empty);

            List<int> Cells(PlaceReach w, PlacePlan.Marker m)
            {
                var (r, hx, hz) = m.Kind switch { "exit" => (0.6f, m.W / 2, m.D / 2), "trigger" => (0.3f, m.W / 2, m.D / 2), "talk" or "container" or "fire" or "seat" => (PlaceReach.UseWithin, 0f, 0f), _ => (PlaceReach.StandWithin, 0f, 0f) };
                var list = new List<int>();
                for (var z = m.Z - hz - r; z <= m.Z + hz + r; z += PlaceReach.Cell)
                    for (var x = m.X - hx - r; x <= m.X + hx + r; x += PlaceReach.Cell)
                    {
                        float dx = Math.Max(0, Math.Abs(x - m.X) - hx), dz = Math.Max(0, Math.Abs(z - m.Z) - hz); if (dx * dx + dz * dz > r * r) continue;
                        var k = w.At(x, z); if (k >= 0 && w.ZoneAt(k) != 0) list.Add(k);
                    }
                return list;
            }
            bool[] From(PlaceReach w, bool[] shut, PlacePlan.Marker s)
            {
                int n = w.Columns, m = w.Rows; var seen = new bool[n * m]; var stack = new Stack<int>(); foreach (var k in Cells(w, s)) Go(k);
                while (stack.Count > 0) { var k = stack.Pop(); if (k % n > 0) Go(k - 1); if (k % n < n - 1) Go(k + 1); if (k >= n) Go(k - n); if (k < n * (m - 1)) Go(k + n); }
                return seen;
                void Go(int k) { if (!seen[k] && !shut[k] && w.ZoneAt(k) != 0) { seen[k] = true; stack.Push(k); } }
            }
        }

        /// <summary>From wherever a person of the story stands, by day or night, to the nearest door, and between those a fight of the
        /// story has in it, nothing put down makes the way longer by more than a fifth (ruled 2026-12-22; <see cref="PlaceErrands"/>): asked
        /// of the walk as it is built again round everything, with the outlines the NavMesh is given.</summary>
        [Test]
        public void NothingPutDownMakesAWayLongerByAFifth()
        {
            var wrong = new List<string>(); int ways = 0, fights = 0, again = 0;
            foreach (var (id, (dress, plan, bare)) in Made)
            {
                var errands = new PlaceErrands(Registry.Maps[id], plan, bare); ways += errands.All.Count; if (errands.Fighters.Count > 0) fights++; if (dress.LaidOutAgain > 0) again++;
                if (errands.All.Count == 0) continue;
                var after = PlaceWorks.Walk(Registry.Maps[id], out _, Region(id), _layout, dress.Solids);
                foreach (var (way, now) in errands.Broken(k => after.ZoneAt(k) == 0)) wrong.Add($"{id}: {way.From} to {way.To}: {way.Bare:0.0} m, {now:0.0} m with things about");
            }
            TestContext.WriteLine($"PlaceDressTests: {ways} ways, {fights} maps with a fight, {again} maps laid out again for them");
            Assert.That(ways, Is.GreaterThan(1000)); Assert.That(fights, Is.GreaterThan(20)); Assert.That(wrong, Is.Empty, string.Join("; ", wrong.Take(20)));
        }

        /// <summary>Whoever the content stages stays where it puts them at every hour, and the rest come to their posts: the floor they
        /// stand on is their own (a body's width of it), as it was before anything was set out.</summary>
        [Test]
        public void NobodysPostIsStoodOn()
        {
            var wrong = new List<string>(); int posts = 0, staged = 0;
            foreach (var (id, (dress, plan, bare)) in Made)
            {
                var after = PlaceWorks.Walk(Registry.Maps[id], out _, Region(id), _layout, dress.Solids);
                var stays = new HashSet<string>((Registry.Maps[id].Npcs ?? new List<NpcPlacement>()).Where(n => n.Schedule is { Count: 0 }).Select(n => n.Id ?? n.Def));
                foreach (var m in plan.Markers.Where(m => m.Kind == "npc" && bare.Zone(m.X, m.Z) != 0))
                {
                    posts++; if (stays.Contains(m.Id)) staged++;
                    if (after.Zone(m.X, m.Z) == 0) wrong.Add($"{id}: {m.Id}{(stays.Contains(m.Id) ? " (staged)" : "")} at {m.X:0.0}, {m.Z:0.0}, among {string.Join(", ", dress.Things.Where(t => !t.Kind.StartsWith("m_") && Math.Abs(t.X - m.X) < 2f && Math.Abs(t.Z - m.Z) < 2f).Select(t => t.Kind))}");
                }
            }
            TestContext.WriteLine($"{posts} posts, {staged} of them of staged people");
            Assert.That(wrong, Is.Empty);
        }

        /// <summary>What the NavMesh is given of the things walked round (<see cref="PlaceRound"/>): every box is in an outline, and wherever a
        /// body stood clear of the boxes by its own half width and <see cref="PlaceRound.Give"/> it still does; there are fewer of them by a quarter at least.</summary>
        [Test]
        public void WhatIsWalkedRoundIsOutlinedAndTakesNoStandingRoom()
        {
            var wrong = new List<string>(); int boxes = 0, outlines = 0, corners = 0, bytes = 0;
            foreach (var (id, (dress, plan, walk)) in Made)
            {
                var all = dress.Boxes().Where(b => b.Walk).ToList(); var packed = PlaceRound.Pack(PlaceRound.Of(all)); var round = PlaceRound.Unpack(packed).ToList();
                boxes += all.Count; outlines += round.Count; corners += round.Sum(r => r.P.Length / 2); bytes += packed.Length;
                foreach (var b in all) if (!round.Any(r => r.Off(b.X, b.Z) < 0.02f && r.Foot < b.Y - b.Sy / 2 + 0.02f)) wrong.Add($"{id}: a box at {b.X:0.0}, {b.Z:0.0} is in no outline");
                // where a body stands between the boxes, come to on foot from where people are; how far each spot is from a box, and from an outline
                int n = walk.Columns, m = walk.Rows; var box = new float[n * m]; var line = new float[n * m]; Array.Fill(box, 9f); Array.Fill(line, 9f); var (ox, oz) = walk.Middle(0);
                void Near(float[] to, float x0, float z0, float x1, float z1, Func<float, float, float> off)
                {
                    for (var b = Math.Max(0, (int)((z0 - 0.7f - oz) / PlaceReach.Cell)); b <= Math.Min(m - 1, (int)((z1 + 0.7f - oz) / PlaceReach.Cell) + 1); b++)
                        for (var a = Math.Max(0, (int)((x0 - 0.7f - ox) / PlaceReach.Cell)); a <= Math.Min(n - 1, (int)((x1 + 0.7f - ox) / PlaceReach.Cell) + 1); a++) { var (x, z) = walk.Middle(b * n + a); to[b * n + a] = Math.Min(to[b * n + a], off(x, z)); }
                }
                foreach (var b in all) { var r = Math.Max(b.Sx, b.Sz) * 0.71f; Near(box, b.X - r, b.Z - r, b.X + r, b.Z + r, (x, z) => DressKit.Off(b, x, z)); }
                foreach (var r in round) { var xs = r.P.Where((_, q) => q % 2 == 0).ToList(); var zs = r.P.Where((_, q) => q % 2 == 1).ToList(); Near(line, xs.Min(), zs.Min(), xs.Max(), zs.Max(), r.Off); }
                bool Stood(int k) => walk.ZoneAt(k) != 0 && box[k] > PlaceRound.Radius;
                var been = new bool[n * m]; var way = new Stack<int>();
                foreach (var mark in plan.Markers) { int a = (int)Math.Round((mark.X - ox) / PlaceReach.Cell), b = (int)Math.Round((mark.Z - oz) / PlaceReach.Cell); var k = b * n + a; if (a >= 0 && b >= 0 && a < n && b < m && Stood(k) && !been[k]) { been[k] = true; way.Push(k); } }
                while (way.Count > 0) { var k = way.Pop(); foreach (var (a, b) in new[] { (k % n - 1, k / n), (k % n + 1, k / n), (k % n, k / n - 1), (k % n, k / n + 1) }) { var q = b * n + a; if (a >= 0 && b >= 0 && a < n && b < m && Stood(q) && !been[q]) { been[q] = true; way.Push(q); } } }
                for (var k = 0; k < n * m; k++)
                    if (been[k] && line[k] < PlaceRound.Radius && box[k] > PlaceRound.Radius + PlaceRound.Give + 0.03f) { var (x, z) = walk.Middle(k); wrong.Add($"{id}: a body stood at {x:0.0}, {z:0.0}, {box[k]:0.00} m clear of every box, {line[k]:0.00} from an outline"); }
            }
            TestContext.WriteLine($"{boxes} boxes walked round in {outlines} outlines, {corners} corners (of {boxes * 4}), {bytes / 1024} KB");
            Assert.That(wrong.Take(20), Is.Empty, $"{wrong.Count}");
            Assert.That(outlines, Is.LessThan(boxes * 3 / 4));
        }

        [Test]
        public void TheWaysAndTheDoorsAreBare()
        {
            var wrong = new List<string>();
            foreach (var (id, (dress, plan, bare)) in Made)
            {
                foreach (var s in dress.Solids)
                {
                    // the middle of a way, half a person's width either side
                    float c = (float)Math.Cos(s.Yaw * Math.PI / 180), n = (float)Math.Sin(s.Yaw * Math.PI / 180);
                    for (var x = -s.Sx / 2; x <= s.Sx / 2 + 0.01f; x += Math.Max(0.05f, s.Sx / 6))
                        for (var z = -s.Sz / 2; z <= s.Sz / 2 + 0.01f; z += Math.Max(0.05f, s.Sz / 6))
                        {
                            var k = bare.At(s.X + x * c + z * n, s.Z - x * n + z * c);
                            if (k >= 0 && dress.Ways[k]) { wrong.Add($"{id}: something is stood on a way at {s.X:0.0}, {s.Z:0.0}"); goto next; }
                        }
                    foreach (var w in plan.Walls)
                        foreach (var o in w.Openings.Where(o => o.Kind != PlacePlan.OpeningKind.Window))
                        {
                            float x = w.Ax + (w.Bx - w.Ax) * o.At / w.Length, z = w.Az + (w.Bz - w.Az) * o.At / w.Length;
                            if ((x - s.X) * (x - s.X) + (z - s.Z) * (z - s.Z) < 0.8f * 0.8f) { wrong.Add($"{id}: something stands in the door at {x:0.0}, {z:0.0}"); goto next; }
                        }
                    next:;
                }
            }
            Assert.That(wrong, Is.Empty);
        }

        [Test]
        public void PlacesAreThickWithThingsAndWithinTheBudget()
        {
            var wrong = new List<string>(); var says = new List<string>();
            foreach (var (id, (dress, plan, bare)) in Made)
            {
                var arrive = plan.Markers.FirstOrDefault(m => m.Kind == "spawn" && m.Id == "start") ?? plan.Markers.FirstOrDefault(m => m.Kind == "spawn") ?? plan.Markers[0];
                var near = dress.Things.Count(t => !t.Kind.StartsWith("m_") && Math.Abs(t.X - arrive.X) < 11f && Math.Abs(t.Z - arrive.Z) < 11f);
                var walked = bare.At(arrive).Where(z => z > 0).Sum(z => bare.Area(z));
                var cells = dress.Things.GroupBy(t => PlaceDress.CellOf(t.X, t.Z)).Select(g => g.Sum(t => PlaceDress.FitOf(t.Kind, t.Seed).Triangles)).DefaultIfEmpty(0).Max();
                says.Add($"{id}: {dress.Things.Count} things ({near} about the arrival), {dress.Triangles / 1000} k triangles, {cells / 1000} k the thickest cell");
                if (dress.Things.Count < plan.Width * plan.Depth / 40f) wrong.Add($"{id}: {dress.Things.Count} things on {plan.Width * plan.Depth:0} m²");
                if (cells > PlaceDress.CellTriangles) wrong.Add($"{id}: {cells} triangles in a cell");
            }
            TestContext.WriteLine(string.Join("\n", says));
            Assert.That(wrong, Is.Empty);
        }

        [Test]
        public void WhatIsKeptWithAPlaceComesBackAsItWas()
        {
            var dress = Made["shale"].Dress; var bytes = PlaceDress.Pack(dress.Things);
            for (var k = 0; k < dress.Things.Count; k++)
            {
                var a = dress.Things[k]; var b = PlaceDress.Unpack(bytes, k);
                Assert.That((b.Kind, b.Seed, b.Colours), Is.EqualTo((a.Kind, a.Seed, a.Colours)));
                Assert.That(Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y) + Math.Abs(a.Z - b.Z), Is.LessThan(0.02f));
                Assert.That(Math.Abs(((a.Yaw - b.Yaw) % 360 + 540) % 360 - 180), Is.LessThan(1f), a.Kind);
            }
            var solids = dress.Boxes(); var packed = PlaceDress.Pack(solids);
            for (var k = 0; k < solids.Count; k++) Assert.That(Math.Abs(PlaceDress.UnpackSolid(packed, k).X - solids[k].X) + Math.Abs(PlaceDress.UnpackSolid(packed, k).Z - solids[k].Z), Is.LessThan(0.02f));
        }

        [Test]
        public void EveryTileOfFloorOnAMapIsLaidByItsPlace()
        {
            var wrong = new List<string>();
            foreach (var id in Made.Keys)
            {
                var map = Registry.Maps[id];
                PlaceWorks.Walk(map, out var plan, out var city, out var country, Region(id), _layout);
                var indoors = plan.Rooms.SelectMany(r => plan.Floored(r)).Where(f => f.Floor != "water").ToList();
                for (var k = 0; k < plan.Columns * plan.Rows; k++)
                {
                    int i = k % plan.Columns, j = k / plan.Columns;
                    if (map.Layout[j].Length <= i || !map.Legend.TryGetValue(map.Layout[j][i].ToString(), out var tile) || tile.Wall != null || tile.Floor == null || tile.Floor == "water" || plan.Void[k]) continue;
                    var (x, z) = plan.Centre(i, j);
                    var laid = plan.RoomAt[k] < 0 && plan.Ground[k] != null && plan.Ground[k] != "water" && !(city != null && city.Wet[k])
                        || indoors.Any(f => x > f.X0 - 0.01f && x < f.X1 + 0.01f && z > f.Z0 - 0.01f && z < f.Z1 + 0.01f)
                        || (country != null && country.Deck[k]) || (city != null && city.Bridge[k]);
                    if (!laid) wrong.Add($"{id}: no floor at {i},{j} ({tile.Floor})");
                }
            }
            Assert.That(wrong, Is.Empty);
        }

        [Test]
        public void NoPorchHasItsPostsBeforeADoor()
        {
            var porches = 0;
            foreach (var id in Made.Keys)
            {
                PlaceWorks.Walk(Registry.Maps[id], out var plan, out _, out var country, Region(id), _layout);
                foreach (var f in PlaceWorks.Fronts(Registry.Maps[id], plan, country, false).Where(f => f.Porch))
                {
                    porches++;
                    foreach (var w in plan.Walls.Where(w => w.Exterior && w.OutX == f.OutX && w.OutZ == f.OutZ && Math.Abs((f.X - w.Ax) * w.OutX + (f.Z - w.Az) * w.OutZ) < 0.1f))
                        foreach (var o in w.Openings.Where(o => o.Kind == PlacePlan.OpeningKind.Door))
                        {
                            float x = w.Ax + (w.Bx - w.Ax) / w.Length * o.At, z = w.Az + (w.Bz - w.Az) / w.Length * o.At, off = Math.Abs(x - f.X) + Math.Abs(z - f.Z);
                            Assert.That(Math.Abs(off - 1.9f), Is.GreaterThan(o.Width / 2 + 0.3f), $"{id}: a post of the porch at {f.X}, {f.Z} stands before the door at {x}, {z}");
                        }
                }
            }
            Assert.That(porches, Is.GreaterThan(0));
        }

        [Test]
        public void EveryKindOfThingCanBeMade()
        {
            Assert.That(DressKit.Kinds.Length, Is.LessThan(256), "a kind is kept in a byte");
            Assert.That(DressKit.Kinds.Distinct().Count(), Is.EqualTo(DressKit.Kinds.Length));
            foreach (var kind in DressKit.Kinds)
                for (var look = 0; look < PlaceDress.Looks; look += 7)
                {
                    var m = new DressKit.Made(); DressKit.Make(new DressKit.Thing { Kind = kind, Scale = 1, Seed = look }, m);
                    Assert.That(m.Triangles + m.Blots.Count + m.Pools.Count, Is.GreaterThan(0), kind);
                    // (what a place gathers round comes at most six times in a map, far apart)
                    // (a landmark is the one large thing of its view and stands once in a place, so it may cost more than what is
                    // strewn by the hundred; the tractor is one of them: a farm's, one in a ruin, wheels and all)
                    Assert.That(m.Triangles, Is.LessThan(DressKit.Hearts.Contains(kind) || kind == "car_cloth" ? 2600 : 1500), kind);
                    Assert.That(m.V.Concat(m.CutV).All(v => !float.IsNaN(v.X + v.Y + v.Z + v.Nx + v.U + v.V) && v.Y > -0.4f && v.Y < (kind is "drum_tower" or "cable_tower" or "flag_pole" or "cage_ladder" ? 7f : 5f)), Is.True, kind);
                }
        }

        [Test]
        public void WhatIsStrungOverheadHangsOverEveryHeadAndAKerbIsSteppedOver()
        {
            var wrong = new List<string>();
            foreach (var kind in DressKit.Kinds)
                for (var look = 0; look < PlaceDress.Looks; look++)
                {
                    var over = DressKit.Spans(kind) || kind == "awning"; var low = kind.StartsWith("kerb"); if (!over && !low) continue;
                    foreach (var metres in over && kind != "awning" ? new[] { 4f, 9f, 15f } : new[] { 4f })
                    {
                        var made = new DressKit.Made(); DressKit.Make(new DressKit.Thing { Kind = kind, Seed = look, Scale = 1, Colours = DressKit.Long(3, metres) }, made);
                        if (made.V.Count > 0 && over && made.V.Min(v => v.Y) < 1.8f) wrong.Add($"{kind} {look} of {metres} m hangs at {made.V.Min(v => v.Y):0.00} m");
                        if (made.V.Count > 0 && low && made.V.Max(v => v.Y) > 0.12f) wrong.Add($"{kind} {look} is {made.V.Max(v => v.Y):0.00} m high");
                        if (over && made.Solids.Any(b => b.Walk)) wrong.Add($"{kind} {look} is walked round");
                        if (over && kind != "awning" && Math.Abs(made.V.Max(v => v.X) - made.V.Min(v => v.X) - metres) > 0.1f) wrong.Add($"{kind} {look} of {metres} m is {made.V.Max(v => v.X) - made.V.Min(v => v.X):0.0} m long");
                    }
                }
            Assert.That(wrong.Take(12), Is.Empty);
        }

        [Test]
        public void NobodyWalksThroughWhatIsKneeHigh()
        {
            var wrong = new List<string>();
            foreach (var kind in DressKit.Kinds.Where(k => !k.StartsWith("m_") && !k.StartsWith("window") && !DressKit.Spans(k)))
                for (var look = 0; look < PlaceDress.Looks; look++)
                {
                    var made = new DressKit.Made(); DressKit.Make(new DressKit.Thing { Kind = kind, Seed = look, Scale = 1 }, made); var round = PlaceDress.FitOf(kind, look).Walked;
                    foreach (var v in made.V.Where(v => v.Y >= DressKit.Knee && v.Y <= DressKit.Chest))
                        if (!round.Any(b => DressKit.Off(b, v.X, v.Z) <= DressKit.Spare + 0.01f)) { wrong.Add($"{kind} {look} is walked through at {v.Y:0.00} m"); break; }
                }
            Assert.That(wrong.Take(12), Is.Empty);
        }

        /// <summary>Whoever is indoors, on a deck, or in a map of its own stands on a floor that is there: the topmost sheet under every
        /// such tile lies at the height the floor is drawn, and none where there is water.</summary>
        [Test]
        public void EveryFloorPeopleStandOnIsSolid()
        {
            var wrong = new List<string>(); var says = new List<string>();
            foreach (var id in Made.Keys)
            {
                PlaceWorks.Walk(Registry.Maps[id], out var plan, out var city, out var country, Region(id), _layout); var cell = PlaceCells.For(id);
                var sheets = PlaceFloor.Of(plan, city, country, cell); var tiles = 0;
                // (a doorway's tile is no room's, and the floors of the rooms it joins run half way into it, over a deck or the ground)
                var rooms = plan.Rooms.SelectMany(r => plan.Floored(r).Where(f => f.Floor != "water").Select(f => (F: f, Top: CityKit.FloorTop(r)))).ToList();
                for (var k = 0; k < plan.RoomAt.Length; k++)
                {
                    // (off the middle, where a tile's quarters meet)
                    var (x, z) = plan.Centre(k % plan.Columns, k / plan.Columns); x += 0.13f; z += 0.17f; var under = sheets.Where(s => x > s.X0 && x < s.X1 && z > s.Z0 && z < s.Z1).ToList();
                    var room = plan.RoomAt[k] >= 0 ? plan.Rooms[plan.RoomAt[k]] : null; var bridge = room == null && city?.Bridge != null && city.Bridge[k];
                    var deck = country?.Deck != null && country.Deck[k]; var wet = !bridge && (plan.Water[k] > 0 || country?.Wet != null && country.Wet[k] || room == null && city?.Wet != null && city.Wet[k]);
                    var over = rooms.Where(r => x > r.F.X0 && x < r.F.X1 && z > r.F.Z0 && z < r.F.Z1).Select(r => r.Top).DefaultIfEmpty(float.NaN).Max();
                    if (wet) { if (room == null && float.IsNaN(over) && under.Any(s => s.Floor != "water")) wrong.Add($"{id}: a floor over the water at {x:0}, {z:0}"); continue; }
                    if (plan.Void[k] || room == null && !deck && !bridge && float.IsNaN(over) && (cell == null || plan.Ground[k] is null or "water")) continue;
                    tiles++; var top = room != null ? CityKit.FloorTop(room) : !float.IsNaN(over) ? over : deck ? PlaceFloor.Deck : bridge ? PlaceFloor.Bridge : 0f;
                    var got = under.Select(s => s.Top).DefaultIfEmpty(float.NaN).Max();
                    if (!(Math.Abs(got - top) <= 0.001f)) wrong.Add($"{id}: at {x:0}, {z:0} the floor is {got:0.00} m up, not {top:0.00} ({(room != null ? "a room" : deck ? "a deck" : bridge ? "a bridge" : cell == null ? "a doorway" : "the ground of a map of its own")})");
                }
                says.Add($"{id}: {sheets.Count} sheets, {tiles} tiles");
                if (sheets.Count > 400) wrong.Add($"{id}: {sheets.Count} sheets");
            }
            TestContext.WriteLine(string.Join("\n", says));
            Assert.That(wrong.Take(12), Is.Empty, $"{wrong.Count} in all");
        }

        [Test]
        public void WhatStopsAShotIsWhatIsWalkedRoundAndHighAndWide()
        {
            var wrong = new List<string>(); var says = new List<string>();
            foreach (var (id, (dress, _, _)) in Made)
            {
                var walk = PlaceWorks.Walk(Registry.Maps[id], out var plan, out var city, out var country, Region(id), _layout);
                var boxes = dress.Boxes(); var cover = PlaceCover.Of(plan, walk, city, country, null, boxes); var packed = PlaceCover.Pack(cover);
                bool At(float x, float z, float y) => cover.Any(c => Math.Abs(y - c.Y) <= c.Sy / 2 + 0.1f && DressKit.Off(c, x, z) < 0.12f);
                foreach (var c in cover)
                    if (c.Y + c.Sy / 2 < PlaceCover.High - 0.01f || Math.Max(c.Sx, c.Sz) < PlaceCover.Wide - 0.01f) wrong.Add($"{id}: {c.Sx:0.0} × {c.Sz:0.0} m, {c.Y + c.Sy / 2:0.0} m high, stops a shot at {c.X:0.0}, {c.Z:0.0}");
                foreach (var b in boxes)
                {
                    var stops = b.Walk && !b.Soft && b.Y + b.Sy / 2 >= PlaceCover.High && b.Y - b.Sy / 2 < 1.4f && Math.Max(b.Sx, b.Sz) >= PlaceCover.Wide;
                    if (stops && !At(b.X, b.Z, Math.Min(b.Y, 1.4f))) wrong.Add($"{id}: a shot goes through a box {b.Sx:0.0} × {b.Sz:0.0} × {b.Sy:0.0} m at {b.X:0.0}, {b.Z:0.0}");
                }
                // (a wall between two of its openings stops one too, and a door in it does not)
                if (city == null)
                    foreach (var w in plan.Walls.Where(w => w.Length > 3f && w.Height >= 2f))
                        foreach (var o in w.Openings.Where(o => o.Kind != PlacePlan.OpeningKind.Window))
                        {
                            float x = w.Ax + (w.Bx - w.Ax) * o.At / w.Length, z = w.Az + (w.Bz - w.Az) * o.At / w.Length;
                            if (cover.Any(c => c.Y - c.Sy / 2 < 1.4f && DressKit.Off(c, x, z) < 0.05f)) wrong.Add($"{id}: the door at {x:0.0}, {z:0.0} stops a shot");
                        }
                for (var k = 0; k < cover.Count; k++)
                {
                    var b = PlaceCover.Unpack(packed, k); var a = cover[k];
                    if (Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y) + Math.Abs(a.Z - b.Z) + Math.Abs(a.Sx - b.Sx) + Math.Abs(a.Sz - b.Sz) > 0.05f) wrong.Add($"{id}: box {k} does not come back as it was");
                }
                var most = cover.GroupBy(c => PlaceDress.CellOf(c.X, c.Z)).Select(g => g.Count()).DefaultIfEmpty(0).Max();
                says.Add($"{id}: {cover.Count} boxes, {most} in the fullest cell");
                if (cover.Count > 1000 || most > 80) wrong.Add($"{id}: {cover.Count} boxes, {most} in a cell");
            }
            TestContext.WriteLine(string.Join("\n", says));
            Assert.That(wrong.Take(20), Is.Empty);
        }

        /// <summary>At night a place where people live is lit by what they live by: three lamps, fires or signs at least in each view of it, each
        /// with its light on what is about it; and under the ground, where nothing else is seen by, everywhere.</summary>
        [Test]
        public void EveryNightViewOfALivedInPlaceHasItsLights()
        {
            var wrong = new List<string>(); var says = new List<string>();
            foreach (var (id, (dress, plan, _)) in Made)
            {
                if (!dress.Lit) continue;
                var made = new DressKit.Made(); foreach (var t in dress.Things) if (PlaceDress.FitOf(t.Kind, t.Seed).Lamps > 0) DressKit.Make(t, made);
                foreach (var arrival in new[] { true, false })
                {
                    var frame = dress.Frame(arrival); var seen = made.Pools.Where(p => frame(p.X, p.Y, p.Z)).ToList();
                    // (two lamps of one string or stall are one light)
                    var lights = new List<DressKit.Pool>(); foreach (var p in seen) if (!lights.Any(o => (o.X - p.X) * (o.X - p.X) + (o.Z - p.Z) * (o.Z - p.Z) < 6f)) lights.Add(p);
                    says.Add($"{id} {(arrival ? "arrival" : "heart")}: {lights.Count}"); if (lights.Count < 3) wrong.Add($"{id}, {(arrival ? "arrival" : "heart")}: {lights.Count} lights in view");
                }
            }
            TestContext.WriteLine(string.Join("\n", says)); Assert.That(wrong, Is.Empty);
        }

        /// <summary>A prize fight is fought under its lamps, from the ring's middle to where the two of them come in: it was fought in the dark under four lamps that ended
        /// nine metres short of the ring (V203; a map's tile is two metres, a lamp's reach is told in metres). (Elsewhere the night stays a night: what is about the player
        /// is seen by Game NearLight, and the ways have their lamps.)</summary>
        [Test]
        public void ThePrizeRingIsFoughtUnderItsLamps()
        {
            const string id = "md_lantern"; Assert.That(Made.ContainsKey(id), Is.True); var (dress, plan, _) = Made[id]; var lamps = PlaceDress.Lamps(plan, dress.Things); var read = 0;
            foreach (var spot in new[] { "ring", "ring_a", "ring_b" })
            {
                var m = plan.Markers.FirstOrDefault(k => k.Id == spot); Assert.That(m, Is.Not.Null, spot); read++; var light = 0f;
                foreach (var l in lamps) { var t = PlaceDress.Linear(l.P.Tint); light += Math.Max(t.R, Math.Max(t.G, t.B)) * PlaceDress.LitBy(l.P.R, l.P.A, l.P.X - m.X, l.P.Y, l.P.Z - m.Z); }
                TestContext.WriteLine($"{spot}: {light:0.0} times the moon"); Assert.That(light, Is.GreaterThan(4f), $"{spot}: times the moon, from {lamps.Count} lamps");
            }
            Assert.That(read, Is.EqualTo(3));
        }

        /// <summary>Every tram of the Loop stands on rails, whole (V192: the docks' one stood across a floor with none).</summary>
        [Test]
        public void ATramStandsOnItsRails()
        {
            var read = 0; var wrong = new List<string>();
            foreach (var (id, (_, plan, _)) in Made)
                foreach (var t in plan.Items.Where(i => i.Id != null && i.Id.EndsWith("_tram", StringComparison.Ordinal)))
                {
                    read++; var line = plan.Line(t.X, t.Z);
                    if (line == null || Math.Abs(line.Z - t.Z) > 0.01f || t.X - 4.6f < line.X0 || t.X + 4.6f > line.X1) wrong.Add($"{id}: {t.Id}");
                }
            Assert.That(read, Is.EqualTo(7)); Assert.That(wrong, Is.Empty);
        }

        /// <summary>Nothing is put on a floor the map wants bare: a cook stall and two tables stood in the prize ring (V203). (What hangs over it or lies flat on it may.)</summary>
        [Test]
        public void ABareFloorStaysBare()
        {
            var read = 0; var wrong = new List<string>();
            foreach (var (id, (dress, plan, _)) in Made)
                foreach (var a in Registry.Maps[id].Bare ?? new List<Area>())
                {
                    read++; var (x, z) = plan.Centre(a.X + (a.W - 1) / 2.0, a.Y + (a.H - 1) / 2.0); float w = a.W * PlacePlan.Tile / 2, h = a.H * PlacePlan.Tile / 2;
                    wrong.AddRange(dress.Things.Where(t => PlaceDress.FitOf(t.Kind, t.Seed).Walked.Any() && Math.Abs(t.X - x) < w - 0.2f && Math.Abs(t.Z - z) < h - 0.2f).Select(t => $"{id}: {t.Kind} at {t.X - x:0.0}, {t.Z - z:0.0} of the middle"));
                }
            Assert.That(read, Is.GreaterThan(0)); Assert.That(wrong, Is.Empty);
        }

        /// <summary>No lamp's light is one colour alone: under a green sign a face, its clothes and the ground were one green (V192). Bulbs and fires keep their warm light.</summary>
        [Test]
        public void NoLampLightsAFaceInOneColourAlone()
        {
            var wrong = new List<string>(); int read = 0, signs = 0;
            foreach (var (id, (dress, plan, _)) in Made)
                foreach (var l in PlaceDress.Lamps(plan, dress.Things))
                {
                    read++; var t = l.P.Tint; if (t.R >= t.G && t.G >= t.B && t.G > t.R * 0.42f) continue;   // (warm)
                    var c = PlaceDress.Linear(t); signs++; var least = Math.Min(c.R, Math.Min(c.G, c.B)) / Math.Max(c.R, Math.Max(c.G, c.B));
                    if (least < PlaceDress.White * 0.95f) wrong.Add($"{id} at {l.P.X:0}, {l.P.Z:0}: {t}, the weakest colour {least:0.00} of the strongest");
                }
            TestContext.WriteLine($"{read} lamps, {signs} of a sign's colours"); Assert.That(signs, Is.GreaterThan(30)); Assert.That(wrong, Is.Empty);
            var bulb = new Rgb(1f, 0.69f, 0.38f); Assert.That(PlaceDress.Thrown(bulb).MaxDiff(bulb), Is.EqualTo(0f));
            var green = PlaceDress.Thrown(new Rgb(0.25f, 1f, 0.6f)); Assert.That(green.G, Is.EqualTo(1f).Within(0.002f)); Assert.That(green.R, Is.LessThan(green.B)); Assert.That(green.B, Is.LessThan(green.G));
        }

        /// <summary>The lamps' light is laid over the picture lamp by lamp, each brightening what the last left (Shaders/DressLight). With what each knows of
        /// those before it that comes to their sum and no more: no ground burns out white where lamps stand together (it did, over a thousand times
        /// the moon's light at a market's kitchen), and what was lit stays lit.</summary>
        [Test]
        public void LampsThatMeetAddUpAndBurnNothingOut()
        {
            var wrong = new List<string>(); var says = new List<string>(); var others = new int[PlaceDress.Others];
            foreach (var (id, (dress, plan, walk)) in Made)
            {
                var lamps = PlaceDress.Lamps(plan, dress.Things); var all = PlaceDress.UnpackLamps(PlaceDress.Pack(lamps)); Assert.That(all.Length, Is.EqualTo(lamps.Count));
                Assert.That(PlaceDress.Pack(PlaceDress.Lamps(plan, dress.Things)), Is.EqualTo(PlaceDress.Pack(lamps)), id);
                var known = new int[all.Length][]; for (var k = 0; k < all.Length; k++) { PlaceDress.Known(all, k, others); known[k] = (int[])others.Clone(); }
                var reach = new Dictionary<(int, int), List<int>>();
                for (var k = 0; k < all.Length; k++) { var p = all[k].P; for (var i = (int)Math.Floor((p.X - p.R) / 4); i <= (int)Math.Floor((p.X + p.R) / 4); i++) for (var j = (int)Math.Floor((p.Z - p.R) / 4); j <= (int)Math.Floor((p.Z + p.R) / 4); j++) { if (!reach.TryGetValue((i, j), out var l)) reach[(i, j)] = l = new List<int>(); l.Add(k); } }
                int lit = 0, sum = 0; var most = 0f; (float X, float Z) at = default;
                for (var k = 0; k < walk.Columns * walk.Rows; k += 3)
                {
                    if (walk.What(k) >= PlaceReach.Wall) continue; var (x, z) = walk.Middle(k); if (!reach.TryGetValue(((int)Math.Floor(x / 4), (int)Math.Floor(z / 4)), out var near)) continue;
                    // (by its strongest colour, which is what levels off)
                    {
                        Rgb By(int i) { var p = all[i].P; return PlaceDress.Linear(p.Tint) * PlaceDress.LitBy(p.R, p.A, p.X - x, p.Y, p.Z - z); }
                        float Most(Rgb l) => Math.Max(l.R, Math.Max(l.G, l.B));
                        var one = new Rgb(1, 1, 1); Rgb laid = one, added = one;
                        foreach (var i in near)
                        {
                            var s = By(i); added += s; if (all[i].Given) { laid += s; continue; }   // (the engine's own: they add, and come first)
                            var were = one; foreach (var o in known[i]) if (o >= 0) were += By(o); laid = PlaceDress.Laid(laid, were, were + s);
                        }
                        if (Most(laid) > 2) lit++; if (Most(added) > 2) sum++; if (Most(laid) > most) { most = Most(laid); at = (x, z); }
                    }
                }
                says.Add($"{id}: {all.Length} lamps, the brightest {most:0.0} times the moon");
                if (most > PlaceDress.MostLight * 1.5f) wrong.Add($"{id}: {most:0.0} times the moon's light at {at.X:0.0}, {at.Z:0.0}");
                if (Math.Abs(lit - sum) > 20 + sum * 0.05) wrong.Add($"{id}: {lit} spots lit, {sum} by the sum of the lamps");
            }
            TestContext.WriteLine(string.Join("\n", says)); Assert.That(wrong, Is.Empty);
        }

        /// <summary>In rooms under the ground nobody of the story stands in the dark: a lamp, a fire or a screen is within six metres of every post
        /// and of where one comes in; and what hangs from a ceiling hangs over every head and is not walked round.</summary>
        [Test]
        public void UnderTheGroundALampHangsWherePeopleAre()
        {
            var wrong = new List<string>(); int posts = 0, hung = 0;
            foreach (var cell in PlaceCells.All.Where(c => c.Below && c.Kind == PlaceCells.Kind.Rooms))
            {
                var (dress, plan, _) = Made[cell.Map]; var made = new DressKit.Made(); foreach (var t in dress.Things) if (PlaceDress.FitOf(t.Kind, t.Seed).Lamps > 0) DressKit.Make(t, made);
                hung += dress.Things.Count(t => t.Kind.StartsWith("hung_"));
                foreach (var t in dress.Things.Where(t => t.Kind is "weeds" or "weeds_line" or "shrub" or "vines")) wrong.Add($"{cell.Map}: {t.Kind} grows under the ground at {t.X:0.0}, {t.Z:0.0}");
                foreach (var m in plan.Markers.Where(m => m.Kind is "npc" or "talk" or "spawn"))
                {
                    posts++; var near = made.Pools.Select(p => (float)Math.Sqrt((p.X - m.X) * (p.X - m.X) + (p.Z - m.Z) * (p.Z - m.Z))).DefaultIfEmpty(99f).Min();
                    if (near > 6f) wrong.Add($"{cell.Map} {m.Kind} {m.Id}: the nearest light is {near:0.0} m off");
                }
            }
            foreach (var kind in new[] { "hung_lamp", "hung_light" })
                for (var look = 0; look < PlaceDress.Looks; look++)
                    foreach (var colours in new[] { 0, 4, 6 })
                    {
                        var made = new DressKit.Made(); DressKit.Make(new DressKit.Thing { Kind = kind, Seed = look, Scale = 1, Colours = colours }, made);
                        if (made.V.Min(v => v.Y) < 1.95f || made.Solids.Count > 0 || made.Pools.Count != 1) wrong.Add($"{kind} {look}: lowest {made.V.Min(v => v.Y):0.00} m, {made.Solids.Count} solids, {made.Pools.Count} lights");
                    }
            TestContext.WriteLine($"{posts} posts and arrivals, {hung} lamps hung"); Assert.That(hung, Is.GreaterThan(40)); Assert.That(wrong, Is.Empty, string.Join("; ", wrong.Take(20)));
        }

        /// <summary>Two floors a hair apart cut through each other on the screen in great angular patches (the first rooms of the game, a market's
        /// paving): over any half a square metre there is one of them, or the upper is 3 cm over the lower at least.</summary>
        [Test]
        public void NoFloorLiesInAnother()
        {
            const float Step = 0.25f, Apart = 0.03f; var wrong = new List<string>(); var pairs = 0L;
            foreach (var (id, (_, plan, _)) in Made)
            {
                PlaceWorks.Walk(Registry.Maps[id], out _, out var city, out var country, Region(id), _layout);
                // every level top a foot could come to: the rooms' floors, laid ground, the tops of what the kits build
                var tops = new List<(string Name, float X0, float Z0, float X1, float Z1, float Y, float Foot, float Cx, float Cz, float Hx, float Hz, float Yaw)>();
                void Flat(string name, float x0, float z0, float x1, float z1, float y) => tops.Add((name, x0, z0, x1, z1, y, y - 0.02f, (x0 + x1) / 2, (z0 + z1) / 2, (x1 - x0) / 2, (z1 - z0) / 2, 0));
                foreach (var r in plan.Rooms) foreach (var (floor, x0, z0, x1, z1) in plan.Floored(r)) if (floor != "water") Flat("the floor of " + floor, x0, z0, x1, z1, CityKit.FloorTop(r));
                for (var k = 0; k < plan.Ground.Length; k++)
                {
                    if (plan.Ground[k] == null || plan.Ground[k] == "water" || plan.RoomAt[k] >= 0 || plan.Void[k] || plan.Water[k] > 0 || (country != null && (country.Wet[k] || country.Deck[k])) || (city != null && city.Wet[k])) continue;
                    var (x, z) = plan.Centre(k % plan.Columns, k / plan.Columns); Flat("the ground", x - 1, z - 1, x + 1, z + 1, 0.04f);
                }
                foreach (var p in (city?.Pieces ?? new List<CityKit.Piece>()).Concat(country?.Pieces ?? new List<CityKit.Piece>()))
                {
                    if (p.Shape != CityKit.Shape.Box || p.Open || Math.Abs(p.Pitch) > 0.1f || p.Y1 > 3f || p.SX * p.SZ < 0.4f || p.Cell < 0) continue;
                    var b = p.Bounds(); tops.Add(($"{p.TopKey ?? p.Key} {p.Tint.R:0.00} {p.Tint.G:0.00} {p.Tint.B:0.00} of the kit", b.X0, b.Z0, b.X1, b.Z1, p.Y1, p.Y0, p.X, p.Z, p.SX / 2, p.SZ / 2, p.Yaw));
                }
                var at = new Dictionary<(int, int), List<int>>();
                for (var t = 0; t < tops.Count; t++)
                {
                    var o = tops[t]; var c = Math.Cos(o.Yaw * Math.PI / 180); var n = Math.Sin(o.Yaw * Math.PI / 180);
                    for (var i = (int)Math.Ceiling(o.X0 / Step - 0.5f); (i + 0.5f) * Step < o.X1; i++) for (var j = (int)Math.Ceiling(o.Z0 / Step - 0.5f); (j + 0.5f) * Step < o.Z1; j++)
                    {
                        double x = (i + 0.5f) * Step - o.Cx, z = (j + 0.5f) * Step - o.Cz; if (Math.Abs(x * c - z * n) > o.Hx || Math.Abs(x * n + z * c) > o.Hz) continue;
                        if (!at.TryGetValue((i, j), out var l)) at[(i, j)] = l = new List<int>(); l.Add(t);
                    }
                }
                var met = new Dictionary<(string, string), (int N, float X, float Z, float Ya, float Yb)>();
                foreach (var (q, l) in at)
                    for (var a = 0; a < l.Count; a++) for (var b = a + 1; b < l.Count; b++)
                    {
                        pairs++; var (u, v) = (tops[l[a]], tops[l[b]]); if (Math.Abs(u.Y - v.Y) >= Apart - 1e-4f || u.Name == v.Name && u.Y == v.Y) continue;   // (the same stuff at the same height is one floor)
                        // (one inside a third, or under its foot, is not seen)
                        var y = Math.Max(u.Y, v.Y); if (l.Any(k => tops[k].Y > y + Apart && tops[k].Foot <= y + 0.05f)) continue;
                        var key = (string.CompareOrdinal(u.Name, v.Name) <= 0 ? u.Name : v.Name, string.CompareOrdinal(u.Name, v.Name) <= 0 ? v.Name : u.Name);
                        met.TryGetValue(key, out var was); met[key] = (was.N + 1, (q.Item1 + 0.5f) * Step, (q.Item2 + 0.5f) * Step, u.Y, v.Y);
                    }
                foreach (var (key, m) in met) if (m.N * Step * Step > 0.5f) wrong.Add($"{id}: {key.Item1} and {key.Item2}, {m.N * Step * Step:0.0} m² at {m.Ya:0.000} and {m.Yb:0.000} m, as at {m.X:0.0}, {m.Z:0.0}");
            }
            TestContext.WriteLine($"{pairs} pairs looked at\n" + string.Join("\n", wrong));
            Assert.That(wrong, Is.Empty);
        }

        /// <summary>A fight plans its walks on the ground people walk: nothing with a body to it (what stops a shot is a collider) may stand where that
        /// ground says somebody could be.</summary>
        [Test]
        public void NothingWithABodyStandsWhereTheWalkSaysSomebodyCould()
        {
            var wrong = new List<string>(); var boxes = 0;
            foreach (var (id, (dress, plan, bare)) in Made)
            {
                PlaceWorks.Walk(Registry.Maps[id], out _, out var city, out var country, Region(id), _layout);
                var after = PlaceWorks.Walk(Registry.Maps[id], out _, Region(id), _layout, dress.Solids);
                foreach (var b in PlaceCover.Of(plan, bare, city, country, null, dress.Boxes()))
                {
                    boxes++; var worst = 0; var deep = 0f; (float X, float Z) at = default; var c = (float)Math.Cos(b.Yaw * Math.PI / 180); var n = (float)Math.Sin(b.Yaw * Math.PI / 180);
                    for (var u = -b.Sx / 2; u <= b.Sx / 2; u += 0.1f) for (var v = -b.Sz / 2; v <= b.Sz / 2; v += 0.1f)
                    {
                        float x = b.X + u * c + v * n, z = b.Z - u * n + v * c; if (after.Zone(x, z) == 0) continue;
                        var d = Math.Min(b.Sx / 2 - Math.Abs(u), b.Sz / 2 - Math.Abs(v)); worst++; if (worst == 1 || d > deep) { deep = d; at = (x, z); }
                    }
                    // (the walk is kept in quarter metres: a corner may reach into a square whose middle is clear. Boxes of three sizes (6.4 by 2.24, 2 by 1, 0.4 by 0.4 m) laid
                    // down in 20,000 ways each leave at most nine points so at their four corners, and none deeper in than a tenth of a metre)
                    if (worst > 9 || deep > 0.125f) wrong.Add($"{id}: a box {b.Sx:0.00} by {b.Sz:0.00}, {b.Y - b.Sy / 2:0.0}-{b.Y + b.Sy / 2:0.0} m, at {b.X:0.0}, {b.Z:0.0}: {worst} points of it are walked, {deep:0.00} m in, as {at.X:0.0}, {at.Z:0.0}");
                }
            }
            TestContext.WriteLine($"{boxes} boxes that stop a shot, {wrong.Count} in the walk\n" + string.Join("\n", wrong.Take(60)));
            Assert.That(wrong.Take(20), Is.Empty);
        }

        [Test]
        public void EverybodyWhoMayFightKeepsTheirFootingAndRoomToMove()
        {
            var wrong = new List<string>(); var fights = 0;
            foreach (var (id, (dress, plan, bare)) in Made)
            {
                var people = Registry.Maps[id].Npcs; if (people == null) continue;
                if (people.Any(p => Registry.Npcs.TryGetValue(p.Def, out var d) && (d.HostileIf != null || d.Hostile == true))) fights++;
                // (anybody may turn, wherever the story has them stand: every one of them, on every map)
                var after = PlaceWorks.Walk(Registry.Maps[id], out _, Region(id), _layout, dress.Solids);
                foreach (var m in plan.Markers.Where(m => m.Kind is "npc" or "spot" or "spawn"))
                {
                    if (bare.Zone(m.X, m.Z) == 0) continue;
                    if (after.Zone(m.X, m.Z) == 0) { wrong.Add($"{id}: {m.Kind} {m.Id} has lost the ground they stand on"); continue; }
                    int had = 0, has = 0; var from = bare.Zone(m.X, m.Z); var to = after.Zone(m.X, m.Z);
                    for (var z = -6f; z <= 6f; z += 0.5f) for (var x = -6f; x <= 6f; x += 0.5f) if (x * x + z * z <= 36f && bare.Zone(m.X + x, m.Z + z) == from) { had++; if (after.Zone(m.X + x, m.Z + z) == to) has++; }
                    if (has < had * 0.62f) wrong.Add($"{id}: {m.Kind} {m.Id} has {has / 4f:0} m² of {had / 4f:0} about them");
                }
            }
            TestContext.WriteLine($"{fights} maps with people who turn");
            Assert.That(wrong, Is.Empty);
        }

        [Test]
        public void WhatIsKnownAgainStandsOnceInAViewAndADarkMarkHasItsReason()
        {
            var wrong = new List<string>(); var marks = 0;
            foreach (var (id, (dress, _, _)) in Made)
            {
                // (the rule is against the same unmistakable shape met again as one looks round a place; a group is one sight, laid out by
                // hand, and what it is about may well be a pair: two wheelsets on one bench of rail, the panels of one array. Held to the
                // rule its own things forbid each other, and rc_fourways' old rail yards were counted as faults)
                bool Near((string Name, float X, float Z, float Yaw) g, DressKit.Thing t) => (g.X - t.X) * (g.X - t.X) + (g.Z - t.Z) * (g.Z - t.Z) < 3.6f * 3.6f;
                float Off(DressKit.Thing a, DressKit.Thing b) => (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));
                foreach (var g in dress.Things.Where(t => PlaceDress.Once.ContainsKey(t.Kind)).GroupBy(t => t.Kind))
                {
                    var l = g.ToList();
                    for (var a = 0; a < l.Count; a++) for (var b = a + 1; b < l.Count; b++) if (Off(l[a], l[b]) < PlaceDress.Once[g.Key] - 0.05f && !dress.Groups.Any(q => Near(q, l[a]) && Near(q, l[b]))) wrong.Add($"{id}: two {g.Key} {Off(l[a], l[b]):0} m apart at {l[a].X:0}, {l[a].Z:0}");
                }
                foreach (var m in dress.Things.Where(t => PlaceDress.Dark(t.Kind)))
                {
                    marks++;
                    if (!dress.Things.Any(t => !t.Kind.StartsWith("m_") && Off(t, m) < 3.5f)) wrong.Add($"{id}: {m.Kind} of nothing at {m.X:0.0}, {m.Z:0.0}");
                }
            }
            TestContext.WriteLine($"{marks} dark marks on {Made.Count} maps");
            Assert.That(wrong.Take(20), Is.Empty);
        }

        /// <summary>A bay's number, an arrow and a hatched edge are painted for carts and cars: on a ward's floor and an office's they stood too (the second
        /// route's third stretch, 2026-12-28).</summary>
        [Test]
        public void NoRoadSignIsPaintedOnASweptFloor()
        {
            var fine = Made.Where(m => m.Value.Dress.Fine).ToList();
            Assert.That(fine.Count, Is.GreaterThan(3), "swept places");
            Assert.That(Made.Values.Any(m => !m.Dress.Fine && m.Dress.Things.Any(t => t.Kind == "m_arrow")), "arrows elsewhere");
            Assert.That(fine.SelectMany(m => m.Value.Dress.Things.Where(t => t.Kind is "m_arrow" or "m_number" or "m_stripes").Select(t => $"{m.Key}: {t.Kind} at {t.X:0}, {t.Z:0}")), Is.Empty);
        }

        [Test]
        public void NoMarkerStandsInWhatStopsAShot()
        {
            var wrong = new List<string>();
            foreach (var (id, (dress, _, bare)) in Made)
            {
                PlaceWorks.Walk(Registry.Maps[id], out var plan, out var city, out var country, Region(id), _layout);
                var cover = PlaceCover.Of(plan, bare, city, country, null, dress.Boxes());
                // (a spot the generator put on a wall's tile counts too: the walk has no zone there, and asking for one let two of them by)
                foreach (var m in plan.Markers.Where(m => m.Kind is "npc" or "spot" or "spawn" || m.Kind == "exit" && bare.Zone(m.X, m.Z) != 0))
                    // (a stool of one's own is sat on: Sitting, no higher than a seat)
                    foreach (var c in cover.Where(c => c.Y - c.Sy / 2 < 1.55f && c.Y + c.Sy / 2 > 0.3f && DressKit.Off(c, m.X, m.Z) < 0.06f && !(m.Kind == "spot" && Sitting.Is(m.Id) && c.Y + c.Sy / 2 < 0.5f)))
                    { wrong.Add($"{id}: {m.Kind} {m.Id} at {m.X:0.0}, {m.Z:0.0} stands in a box {c.Sx:0.0} × {c.Sz:0.0} × {c.Sy:0.0} m"); break; }
            }
            Assert.That(wrong, Is.Empty);
        }

        /// <summary>Things lie where a job is done: in groups, set down whole, their backs to something or round what the place gathers
        /// round, with bare ground between; few stand out in the open by themselves.</summary>
        [Test]
        public void ThingsStandWhereAJobIsDone()
        {
            var wrong = new List<string>(); var says = new List<string>(); int lone = 0, all = 0;
            foreach (var (id, (dress, _, _)) in Made)
            {
                var l = dress.Lone(); lone += l.Count; all += dress.Things.Count;
                says.Add($"{id}: {dress.Groups.Count} groups ({string.Join(", ", dress.Groups.GroupBy(g => g.Name).Select(g => $"{g.Count()} {g.Key}"))}), {l.Count} by themselves");
                if (l.Count > Math.Max(14, dress.Things.Count * 0.02f)) wrong.Add($"{id}: {l.Count} of {dress.Things.Count} by themselves: {string.Join(", ", l.GroupBy(t => t.Kind).OrderByDescending(g => g.Count()).Take(6).Select(g => $"{g.Count()} {g.Key}"))}");
                for (var a = 0; a < dress.Groups.Count; a++) for (var b = a + 1; b < dress.Groups.Count; b++)
                {
                    var (g, h) = (dress.Groups[a], dress.Groups[b]); var d = Math.Sqrt((g.X - h.X) * (g.X - h.X) + (g.Z - h.Z) * (g.Z - h.Z));
                    if (d < 5) wrong.Add($"{id}: {g.Name} and {h.Name} {d:0.0} m apart at {g.X:0}, {g.Z:0}");
                    if (d < 19.9 && g.Name == h.Name) wrong.Add($"{id}: two {g.Name} {d:0.0} m apart at {g.X:0}, {g.Z:0}");
                }
            }
            if (lone > all * 0.01f) wrong.Add($"{lone} of {all} by themselves in all"); TestContext.WriteLine($"{lone} of {all} by themselves"); TestContext.WriteLine(string.Join("\n", says));
            Assert.That(wrong.Take(20), Is.Empty);
        }

        /// <summary>Boards thrown across one another read as an X from above, and an X means something is barred: only what is braced
        /// has any (a water tower, a hoist), and no view has two.</summary>
        [Test]
        public void NoViewHasTwoThingsWithCrossedBeams()
        {
            var wrong = new List<string>(); var by = new Dictionary<(string, int), int>(); int most = 0, all = 0;
            int Crosses(DressKit.Thing t) { if (!by.TryGetValue((t.Kind, t.Seed), out var n)) by[(t.Kind, t.Seed)] = n = DressKit.Crosses(new DressKit.Thing { Kind = t.Kind, Seed = t.Seed, Scale = 1, Colours = t.Colours }).Count; return n; }
            foreach (var kind in DressKit.Kinds.Where(k => !k.StartsWith("m_") && !k.StartsWith("span_") && !DressKit.Braced.Contains(k)))
                for (var look = 0; look < PlaceDress.Looks; look++) if (Crosses(new DressKit.Thing { Kind = kind, Seed = look }) > 0) wrong.Add($"{kind}, look {look}: boards lie across one another");
            foreach (var (id, (dress, _, _)) in Made)
            {
                var crossed = dress.Things.Where(t => !t.Kind.StartsWith("m_") && !t.Kind.StartsWith("span_") && Crosses(t) > 0).ToList(); all += crossed.Count;
                foreach (var t in crossed) { var n = crossed.Count(o => (o.X - t.X) * (o.X - t.X) + (o.Z - t.Z) * (o.Z - t.Z) < 13f * 13f); most = Math.Max(most, n); if (n > 1) wrong.Add($"{id}: {n} things with crossed beams in the view of {t.X:0}, {t.Z:0}"); }
            }
            TestContext.WriteLine($"{all} things with crossed beams on {Made.Count} maps, at most {most} in a view");
            Assert.That(wrong.Take(20), Is.Empty);
        }

        /// <summary>Where people live there is a group at work by the road's end and by the heart of the place; where nobody does, what is
        /// left of its work says what it was; and a landmark is one place's alone.</summary>
        [Test]
        public void EveryPlaceSaysWhatItIsWhereItIsSeenFirst()
        {
            var wrong = new List<string>(); var says = new List<string>();
            foreach (var (id, (dress, _, _)) in Made)
            {
                PlaceWorks.Walk(Registry.Maps[id], out var plan, Region(id), _layout);
                var spawn = plan.Markers.FirstOrDefault(m => m.Kind == "spawn" && m.Id == "start") ?? plan.Markers.First(m => m.Kind == "spawn"); var life = plan.Markers.Where(m => m.Kind is "npc" or "talk" or "container").ToList();
                double Nearest(float x, float z) => dress.Groups.Select(g => Math.Sqrt((g.X - x) * (g.X - x) + (g.Z - z) * (g.Z - z))).Concat(dress.Things.Where(t => DressKit.Hearts.Contains(t.Kind)).Select(t => Math.Sqrt((t.X - x) * (t.X - x) + (t.Z - z) * (t.Z - z)))).DefaultIfEmpty(99).Min();
                double first = Nearest(spawn.X, spawn.Z), heart = life.Count == 0 ? 0 : Nearest(life.Average(m => m.X), life.Average(m => m.Z)); says.Add($"{id}: {first:0.0} m from the arrival, {heart:0.0} m from the heart");
                if (dress.Trades.Count > 0)
                {
                    foreach (var name in dress.Trades) if (dress.Groups.Count(g => g.Name == name) != 1) wrong.Add($"{id}: {dress.Groups.Count(g => g.Name == name)} of {name}");
                    if (id.StartsWith("ruin_") && first > 9) wrong.Add($"{id}: nothing of what it was within {first:0.0} m of the arrival");
                }
                else if (id.StartsWith("ruin_")) wrong.Add($"{id}: nothing says what it was");
                else if (first > 10 || heart > 11) wrong.Add($"{id}: nobody at work within {first:0.0} m of the arrival, {heart:0.0} m of the heart");
            }
            foreach (var (map, kind) in PlaceDress.Landmarks) foreach (var (id, (dress, _, _)) in Made) { var n = dress.Things.Count(t => t.Kind == kind); if (n != (id == map ? 1 : 0)) wrong.Add($"{id}: {n} of {kind}"); }
            TestContext.WriteLine(string.Join("\n", says));
            Assert.That(wrong.Take(20), Is.Empty);
        }

        /// <summary>A way out (a stair, a lift, a door to another map) takes the player and a party of three together, whatever has been put
        /// about it: they come to it side by side (1.5 m clear, or as wide as the way to it is without the dressing) and all four
        /// stand in it; and nobody's post, bed or thing is in it, or the way takes the player when they go up to them.</summary>
        [Test]
        public void AWayOutTakesAPartyTogetherAndNobodyStandsInIt()
        {
            var wrong = new List<string>(); var said = new List<string>(); var ways = 0;
            foreach (var (id, (dress, plan, bare)) in Made)
            {
                var map = Registry.Maps[id]; var ends = PlaceExits.Shown(map).ToList(); if (ends.Count == 0) continue;
                var walk = PlaceWorks.Walk(map, out _, Region(id), _layout, dress.Solids);
                // the widest way there is from where one is set down to a way out: metres clear between what stands on both sides
                float Width(PlaceReach r, PlaceExits.Area a)
                {
                    int n = r.Columns, m = r.Rows; var off = new float[n * m]; const float G = PlaceReach.Cell;
                    for (var k = 0; k < off.Length; k++) off[k] = r.What(k) >= PlaceReach.Thing ? 0 : 9;
                    for (var pass = 0; pass < 2; pass++) for (var q = 0; q < off.Length; q++) { var k = pass == 0 ? q : off.Length - 1 - q; int i = k % n, j = k / n; foreach (var (dx, dz) in new[] { (-1, 0), (0, -1), (-1, -1), (1, -1) }) { int x = pass == 0 ? i + dx : i - dx, z = pass == 0 ? j + dz : j - dz; if (x >= 0 && z >= 0 && x < n && z < m) off[k] = Math.Min(off[k], off[z * n + x] + (dx != 0 && dz != 0 ? G * 1.4142f : G)); } }
                    var from = Enumerable.Range(0, n * m).Where(k => { var (x, z) = r.Middle(k); return plan.Markers.Any(p => p.Kind == "spawn" && (p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z) < 1.6f * 1.6f); }).ToList();
                    for (var c = 1.5f; c >= 0.25f; c -= 0.125f)
                    {
                        var seen = new HashSet<int>(from.Where(k => off[k] >= c)); var next = new Queue<int>(seen);
                        while (next.Count > 0) { var k = next.Dequeue(); var (x, z) = r.Middle(k); if (a.Holds(x, z)) return 2 * c; int i = k % n, j = k / n; foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { int p = i + dx, q = j + dz; if (p < 0 || q < 0 || p >= n || q >= m) continue; var o = q * n + p; if (off[o] >= c && seen.Add(o)) next.Enqueue(o); } }
                    }
                    return 0;
                }
                foreach (var a in ends)
                {
                    ways++; float with = Width(walk, a), without = Width(bare, a); var stand = new List<(float X, float Z)>();
                    for (var k = 0; k < walk.Columns * walk.Rows; k++) { var (x, z) = walk.Middle(k); if (Math.Abs(x - a.X) < a.W / 2 && Math.Abs(z - a.Z) < a.D / 2 && walk.ZoneAt(k) != 0 && stand.All(s => (s.X - x) * (s.X - x) + (s.Z - z) * (s.Z - z) >= 0.65f * 0.65f)) stand.Add((x, z)); }
                    said.Add($"{a.Key}: {a.W:0} by {a.D:0} m, {with:0.0} m wide to it ({without:0.0} without the dressing), room for {stand.Count}");
                    if (with < Math.Min(1.5f, without) - 0.01f) wrong.Add($"{a.Key}: {with:0.0} m wide to it, {without:0.0} without the dressing");
                    if (stand.Count < 4) wrong.Add($"{a.Key}: room for {stand.Count}");
                    foreach (var m in plan.Markers.Where(m => m.Kind is "npc" or "spot" or "talk" or "container" or "seat" or "bed" && a.Holds(m.X, m.Z)))
                        // (the way's own sign or lift panel: it is read from before the way)
                        if (m.Kind != "talk" || !Enumerable.Range(0, walk.Columns * walk.Rows).Any(k => { var (x, z) = walk.Middle(k); return walk.ZoneAt(k) != 0 && !a.Holds(x, z) && (x - m.X) * (x - m.X) + (z - m.Z) * (z - m.Z) < PlaceReach.UseWithin * PlaceReach.UseWithin; })) wrong.Add($"{a.Key}: {m.Kind} {m.Id} stands in it");
                }
            }
            TestContext.WriteLine($"{ways} ways out\n" + string.Join("\n", said));
            Assert.That(wrong.Take(30), Is.Empty);
        }

        /// <summary>Every group is worked at by somebody: its parts are kinds there are, they keep clear of each other, and it is
        /// made of four things or more.</summary>
        [Test]
        public void EveryGroupIsLaidOutToBeWorkedAt()
        {
            var wrong = new List<string>();
            foreach (var name in PlaceDress.LayoutNames)
            {
                var parts = PlaceDress.PartsOf(name).ToList();
                foreach (var kind in parts.SelectMany(p => p.Kind.Split('|'))) if (!DressKit.Kinds.Contains(kind)) wrong.Add($"{name}: no {kind}");
                if (parts.Count(p => !p.Kind.StartsWith("m_")) < 4) wrong.Add($"{name}: too few things");
            }
            Assert.That(wrong, Is.Empty);
        }

        /// <summary>A named prop that is made here in place of its file's model is one the kit makes, and no larger than what is walked round.</summary>
        [Test]
        public void WhatIsMadeInANamedPropsPlaceFitsIt()
        {
            var wrong = new List<string>(); var n = 0;
            foreach (var map in Registry.Maps.Values)
                foreach (var p in map.Props ?? new())
                {
                    if (PlaceKinds.MadeOf(p.Id) is not { } made) continue;
                    n++; var model = PlaceKinds.For(map.Id, p.Kind, p.Id);
                    if (!DressKit.Kinds.Contains(made)) { wrong.Add($"{p.Id}: the kit makes no {made}"); continue; }
                    for (var look = 0; look < PlaceDress.Looks; look++)
                    {
                        var m = new DressKit.Made(); DressKit.Make(new DressKit.Thing { Kind = made, Seed = look, Scale = 1 }, m);
                        // (what is over a head may lean and reach out: the ladder's cage)
                        bool Out(DressKit.Vert v, float by) => v.X < model.X0 - by || v.X > model.X1 + by || v.Z < model.Z0 - by || v.Z > model.Z1 + by;
                        if (m.V.Any(v => Out(v, v.Y < 2.2f ? 0.05f : 0.6f))) { wrong.Add($"{made}, look {look}, reaches out of its place"); break; }
                    }
                }
            Assert.That(wrong, Is.Empty); Assert.That(n, Is.GreaterThan(0), "props made here by their name");
        }

        [Test]
        public void AKitsModelIsPutInAsItStands()
        {
            // a post 1 m high and 0.2 m across, of wood under a tin cap, turned a quarter and half as high again
            var v = new List<DressKit.Vert>(); var ix = new List<int>();
            void Face(int slot, float y, float s) { var o = v.Count; foreach (var (x, z) in new[] { (-s, -s), (-s, s), (s, s), (s, -s) }) v.Add(new DressKit.Vert { X = x + 1f, Y = y, Z = z, Ny = 1, Slice = slot }); ix.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 }); }
            Face(0, 0f, 0.1f); Face(1, 1f, 0.1f);
            var m = new DressKit.Model { Name = "post", Slots = new[] { "planks", "tin" }, V = v.ToArray(), I = ix.ToArray() };
            Assert.That(DressKit.Takes(m.Slots, 1.1f, 1f), Is.True);
            Assert.That(DressKit.Takes(new[] { "planks", "neon" }, 1f, 1f), Is.False, "of a surface there is no skin for");
            Assert.That(DressKit.Takes(m.Slots, 1f, 8f), Is.False, "a landmark stays its own");
            var made = new DressKit.Made(); DressKit.Stand(m, 10, 0.3f, 20, 90, 1, 1.5f, 1, 0, made);
            Assert.That((made.V.Count, made.I.Count), Is.EqualTo((8, 12)));
            Assert.That(made.V.Average(q => q.X), Is.EqualTo(10f).Within(0.01f)); Assert.That(made.V.Average(q => q.Z), Is.EqualTo(19f).Within(0.01f), "+x turns to −z");
            Assert.That(made.V.Max(q => q.Y), Is.EqualTo(1.8f).Within(0.01f)); Assert.That(made.V.All(q => q.Ny > 0.99f), Is.True);
            Assert.That(made.V.Select(q => (int)q.Slice).Distinct(), Is.EquivalentTo(new[] { (int)DressKit.Skin.Planks, (int)DressKit.Skin.Tin }));
            foreach (var remade in new[] { "tent", "cot", "blanket", "car_wreck", "recliner", "bike", "crane_arm", "pumps", "inverter",
                "book_table", "hatch_shut", "hatch_hand", "hatch_open", "round_door", "white_arch", "gantry", "trunk_cab", "cable_trunk", "hopper", "renderer", "hook_board",
                "drawer_wall", "cold_drawers", "brass_slot", "lectern", "orange_tree", "lens_lamp", "station_clock", "drum_tower", "cable_tower", "cairn_pole", "cairn_small",
                "grave", "open_graves", "survey", "horn_speaker", "valve_wheel", "lever_bank", "gauge_panel", "crank_gen", "snare", "mast_head", "lattice_down", "big_stump",
                "bell_post", "flag_pole", "drain", "slate_post", "cage_ladder", "weighbridge", "door_counter", "drum_stove", "buggy", "buggy_long", "car_cloth", "lorry", "lorry_down", "tent_grey", "camp_fly", "portraits" })
            {
                var one = new DressKit.Made(); DressKit.Stand(new DressKit.Model { Name = remade, Slots = m.Slots, V = m.V, I = m.I }, 0, 0, 0, 0, 1, 1, 1, 0, one);
                Assert.That(one.Triangles, Is.InRange(100, remade is "car_wreck" or "car_cloth" ? 2600 : 1500), remade);
            }
        }

        /// <summary>A thing made in its file's place throws its own shadow, not the file's: a planter's square lay round a heap of stones, a rolled blanket's beside a snare (V193).</summary>
        [Test]
        public void WhatIsMadeInAFilesPlaceThrowsItsOwnShadow()
        {
            // (a file four metres wide, a metre high)
            var v = new List<DressKit.Vert>(); for (var q = 0; q < 8; q++) v.Add(new DressKit.Vert { X = (q & 1) == 0 ? -2 : 2, Y = (q & 2) == 0 ? 0 : 1, Z = (q & 4) == 0 ? -2 : 2 });
            float Reach(string name)
            {
                var sun = new SunMesh(0.12f); DressKit.Cast(new DressKit.Model { Name = name, Slots = new[] { "planks" }, V = v.ToArray(), I = DressKit.BoxFaces }, sun);
                return sun.Whole().SelectMany(p => p.V.Where((_, k) => k % 3 != 1)).Select(Math.Abs).DefaultIfEmpty(0).Max();
            }
            Assert.That(Reach("crate"), Is.EqualTo(2f).Within(0.1f), "a thing drawn as its file is throws its file's");
            foreach (var (name, most) in new[] { ("cairn_small", 0.8f), ("snare", 0.6f), ("lens_lamp", 0.7f), ("slate_post", 0.6f) }) Assert.That(Reach(name), Is.LessThan(most), name);
            Assert.That(Reach("cairn_small"), Is.GreaterThan(0.3f), "the stones throw one");
        }
    }
}
