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
            return (new PlaceDress(map, plan, walk, city, country, PlaceWorks.Ruins(_layout).Any(p => _layout.Places[p].Map == id)), plan, walk);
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
                    Assert.That(m.Triangles, Is.LessThan(1500), kind);
                    Assert.That(m.V.Concat(m.CutV).All(v => !float.IsNaN(v.X + v.Y + v.Z + v.Nx + v.U + v.V) && v.Y > -0.4f && v.Y < 5f), Is.True, kind);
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
    }
}
