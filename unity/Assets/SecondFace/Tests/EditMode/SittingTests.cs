using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>Whoever a place's hours have sitting has something to sit on (Core <see cref="Sitting"/>, V197): one seat to a spot, no chair twice, a stool where
    /// no chair is near, ground before it to sit down from and get up to, and the same every time. Over every map of the content.</summary>
    public class SittingTests
    {
        private static WorldLayout _layout;
        private static readonly List<(string Id, PlacePlan Plan, PlaceReach Walk, List<Sitting.Seat> Seats)> Made = new();

        [OneTimeSetUp]
        public void Load()
        {
            ContentFixture.Db(); Made.Clear();
            var world = Path.Combine(ContentFixture.ContentDir(), "..", "world");
            _layout = WorldLayout.Read(File.ReadAllText(Path.Combine(world, "places.json")), File.ReadAllText(Path.Combine(world, "roads.json")));
            foreach (var id in PlaceWorks.Ids.Select(p => _layout.Places[p].Map).Concat(PlaceCells.All.Select(c => c.Map)).Distinct().Where(m => Registry.Maps.ContainsKey(m)))
            {
                var region = _layout.Places.Values.FirstOrDefault(p => p.Map == id)?.Region ?? _layout.Places[PlaceCells.For(id).Place].Region;
                var walk = PlaceWorks.Walk(Registry.Maps[id], out var plan, out _, out _, region, _layout);
                Made.Add((id, plan, walk, Sitting.Of(plan)));
            }
        }

        private static int Room(PlacePlan plan, float x, float z) { var k = plan.TileAt(x, z); return k < 0 ? -1 : plan.RoomAt[k]; }
        private static double Far(float ax, float az, float bx, float bz) => Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));

        [Test]
        public void EverySittingSpotHasOneSeatOfItsOwn()
        {
            var wrong = new List<string>(); int chairs = 0, stools = 0;
            foreach (var (id, plan, _, seats) in Made)
            {
                var spots = plan.Markers.Where(m => m.Kind == "spot" && Sitting.Is(m.Id)).Select(m => m.Id).ToList();
                if (!seats.Select(s => s.Spot).OrderBy(s => s, StringComparer.Ordinal).SequenceEqual(spots.OrderBy(s => s, StringComparer.Ordinal))) wrong.Add($"{id}: {seats.Count} seats for {spots.Count} spots");
                foreach (var g in seats.Where(s => !s.Stool).GroupBy(s => s.Chair).Where(g => g.Count() > 1)) wrong.Add($"{id}: chair {g.Key} for {string.Join(" and ", g.Select(s => s.Spot))}");
                foreach (var s in seats)
                {
                    var m = plan.Markers.First(x => x.Kind == "spot" && x.Id == s.Spot);
                    if (s.Stool) { stools++; if (Far(m.X, m.Z, s.X, s.Z) > 0.01) wrong.Add($"{id}: {s.Spot}'s stool is not on its spot"); continue; }
                    chairs++;
                    if (Far(m.X, m.Z, s.X, s.Z) > Sitting.ChairWithin) wrong.Add($"{id}: {s.Spot}'s chair is {Far(m.X, m.Z, s.X, s.Z):0.0} m off");
                    if (Room(plan, m.X, m.Z) != Room(plan, s.X, s.Z)) wrong.Add($"{id}: {s.Spot}'s chair is in another room");
                }
            }
            TestContext.WriteLine($"{chairs} spots with a chair, {stools} with a stool");
            Assert.That(wrong, Is.Empty);
            Assert.That(chairs, Is.GreaterThan(0)); Assert.That(stools, Is.GreaterThan(0));
        }

        /// <summary>Nobody sits down through a table or into a wall: before each seat (<c>Sitters.Before</c>, 0.6 m, with the half a metre its ground is looked for in)
        /// there is ground a body can stand on, and it joins the spot's own.</summary>
        [Test]
        public void ThereIsGroundBeforeEverySeat()
        {
            var wrong = new List<string>();
            foreach (var (id, plan, walk, seats) in Made)
                foreach (var s in seats)
                {
                    var a = s.Yaw * Math.PI / 180; float x = s.X + (float)Math.Sin(a) * 0.6f, z = s.Z + (float)Math.Cos(a) * 0.6f;
                    var m = plan.Markers.First(k => k.Kind == "spot" && k.Id == s.Spot);
                    var own = new HashSet<int>(walk.At(m)); var found = false;
                    for (var dx = -2; dx <= 2 && !found; dx++) for (var dz = -2; dz <= 2 && !found; dz++)
                        if (dx * dx + dz * dz <= 4) found = own.Contains(walk.Zone(x + dx * 0.25f, z + dz * 0.25f)) && walk.Zone(x + dx * 0.25f, z + dz * 0.25f) != 0;
                    if (!found) wrong.Add($"{id}: {s.Spot} ({(s.Stool ? "stool" : s.Chair)}, faces {s.Yaw:0}°) has no ground before it at {x:0.0}, {z:0.0}");
                }
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }

        [Test]
        public void EveryStoolStandsWhereSomebodySitsOnIt()
        {
            var wrong = new List<string>();
            foreach (var (id, plan, walk, seats) in Made.Where(m => m.Seats.Any(s => s.Stool)))
            {
                var region = _layout.Places.Values.FirstOrDefault(p => p.Map == id)?.Region ?? _layout.Places[PlaceCells.For(id).Place].Region;
                PlaceWorks.Walk(Registry.Maps[id], out _, out var city, out var country, region, _layout);
                var dress = PlaceDress.Of(Registry.Maps[id], plan, walk, city, country, false);
                foreach (var s in seats.Where(s => s.Stool))
                    if (dress.Things.Count(t => t.Kind == "stool" && Far(t.X, t.Z, s.X, s.Z) < 0.01) != 1) wrong.Add($"{id}: {s.Spot} has {dress.Things.Count(t => t.Kind == "stool" && Far(t.X, t.Z, s.X, s.Z) < 0.01)} stools");
            }
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }

        [Test]
        public void TheSeatsAreTheSameEveryTime()
        {
            foreach (var (id, plan, _, seats) in Made)
                Assert.That(Sitting.Of(plan).Select(s => (s.Spot, s.Chair, s.X, s.Z, s.Yaw)), Is.EqualTo(seats.Select(s => (s.Spot, s.Chair, s.X, s.Z, s.Yaw))), id);
        }

        /// <summary>Everybody the game can seat has a depth of their own in the seat, read off them seated; but for the two men whose body's own mesh is a long coat, who sit
        /// as somebody unknown does.</summary>
        [Test]
        public void EveryBodySitsAtItsOwnDepth()
        {
            var all = Core.Npc.RbPeople.All.Select(p => p.Id).ToList(); Assert.That(all.Count, Is.GreaterThanOrEqualTo(79));
            Assert.That(all.Where(id => !Sitting.Knows(id)), Is.SubsetOf(new[] { "Medical_Male_01", "Medical_Male_03", "Female_Child_01", "Male_Child_01", "Male_Child_02" }));
            foreach (var id in all) Assert.That(Sitting.PelvisOf(id), Is.InRange(0.055f, 0.145f), id);
            Assert.That(Sitting.PelvisOf("nobody"), Is.EqualTo(Sitting.Pelvis)); Assert.That(Sitting.PelvisOf(null), Is.EqualTo(Sitting.Pelvis));
        }
    }
}
