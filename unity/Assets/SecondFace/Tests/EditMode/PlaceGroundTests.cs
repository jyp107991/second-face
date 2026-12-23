using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>Where one ground of a place ends and another begins (Core <see cref="GroundEdge"/>), what the first look into a place meets
    /// (Core <see cref="PlaceSight"/>), and that the pictures the ground is drawn with are said to be pictures.</summary>
    public class PlaceGroundTests
    {
        private static WorldLayout _layout;

        [OneTimeSetUp]
        public void Load()
        {
            ContentFixture.Db();
            var world = Path.Combine(ContentFixture.ContentDir(), "..", "world");
            _layout = WorldLayout.Read(File.ReadAllText(Path.Combine(world, "places.json")), File.ReadAllText(Path.Combine(world, "roads.json")));
        }

        private static IEnumerable<(string Id, PlacePlan Plan, CityKit.City City, RegionKit.Region Country)> Story()
        {
            foreach (var p in PlaceWorks.Ids)
            {
                var info = _layout.Places[p]; if (info.Map == null || !Registry.Maps.TryGetValue(info.Map, out var map)) continue;
                PlaceWorks.Walk(map, out var plan, out var city, out var country, info.Region, _layout); yield return (info.Map, plan, city, country);
            }
        }

        private static (GroundEdge Edge, List<string> Loose) Edge(PlacePlan plan, CityKit.City city, RegionKit.Region country)
        {
            bool Loose(string f) => city != null ? GroundEdge.Loose(f, false, city.Style.Lawns) : GroundEdge.Loose(f, country == null);
            var edge = new GroundEdge(plan, city != null ? city.Wet : country?.Wet, country?.Deck, Loose) { Frayed = city == null };
            return (edge, Enumerable.Range(0, plan.Ground.Length).Where(k => !edge.Shut(k)).Select(edge.Floor).Distinct().Where(Loose).ToList());
        }

        /// <summary>A map's own earth never ends on the map's line: by there nothing of it is left, and the country's ground goes on.</summary>
        [Test]
        public void LooseGroundIsGoneBeforeTheMapEnds()
        {
            var wrong = new List<string>();
            foreach (var (id, plan, city, country) in Story())
            {
                var (edge, loose) = Edge(plan, city, country); float w = plan.Width / 2, d = plan.Depth / 2; var most = 0f;
                foreach (var f in loose)
                {
                    for (var x = -w; x <= w; x += 1f) most = Math.Max(most, Math.Max(edge.LooseAt(f, x, -d), edge.LooseAt(f, x, d)));
                    for (var z = -d; z <= d; z += 1f) most = Math.Max(most, Math.Max(edge.LooseAt(f, -w, z), edge.LooseAt(f, w, z)));
                }
                // (nor a yard poured in open country, on a ruler's line)
                if (city == null) foreach (var f in plan.Ground.Where(f => f is "concrete" or "tiles").Distinct())
                {
                    for (var x = -w; x <= w; x += 1f) most = Math.Max(most, Math.Max(edge.PavedAt(f, x, -d), edge.PavedAt(f, x, d)));
                    for (var z = -d; z <= d; z += 1f) most = Math.Max(most, Math.Max(edge.PavedAt(f, -w, z), edge.PavedAt(f, w, z)));
                }
                if (most > 0.02f) wrong.Add($"{id}: {most:0.00}");
            }
            Assert.That(wrong, Is.Empty);
        }

        /// <summary>Along a straight line of tiles where loose ground meets another, its edge wanders by a hand's breadth at least and never the same way twice.</summary>
        [Test]
        public void WhereTwoGroundsMeetTheEdgeWanders()
        {
            var straight = new List<string>(); var says = new List<string>();
            foreach (var (id, plan, city, country) in Story())
            {
                var (edge, loose) = Edge(plan, city, country); var (again, _) = Edge(plan, city, country); var spreads = new List<double>();
                for (var j = 1; j + 1 < plan.Rows; j++)
                    for (var i = 1; i + 6 < plan.Columns; i += 5)
                    {
                        // five tiles in a row that differ from those above them
                        int k = j * plan.Columns + i, up = k - plan.Columns; var f = edge.Floor(k); var g = edge.Floor(up);
                        if (f == g || !loose.Contains(f) || Enumerable.Range(0, 5).Any(n => edge.Shut(k + n) || edge.Shut(up + n) || edge.Floor(k + n) != f || edge.Floor(up + n) != g)) continue;
                        float x0 = -plan.Width / 2 + i * PlacePlan.Tile, z0 = plan.Depth / 2 - j * PlacePlan.Tile; var at = new List<double>();
                        for (var x = x0; x < x0 + 5 * PlacePlan.Tile; x += 0.5f)
                        {
                            var ends = -2f; for (var o = -2f; o <= 2.5f; o += 0.125f) if (edge.LooseAt(f, x, z0 + o) >= 0.5f) ends = o;
                            at.Add(ends);
                            Assert.That(again.LooseAt(f, x, z0), Is.EqualTo(edge.LooseAt(f, x, z0)), id);
                        }
                        if (at.Count(o => o <= -1.9f || o >= 2.4f) > at.Count / 4) continue;   // (it goes on beyond there, or is gone before the map's end)
                        var mean = at.Average(); spreads.Add(Math.Sqrt(at.Average(o => (o - mean) * (o - mean))));
                    }
                if (spreads.Count == 0) continue;
                says.Add($"{id}: {spreads.Count} stretches, the edge off by {spreads.Average():0.00} m (the straightest {spreads.Min():0.00})");
                if (spreads.Average() < 0.15) straight.Add(says[^1]);
            }
            TestContext.WriteLine(string.Join("\n", says)); Assert.That(says.Count, Is.GreaterThan(5)); Assert.That(straight, Is.Empty);
        }

        /// <summary>The camera's first look into a place shows the place: no front stands before a third of it, and it is not turned about for nothing.</summary>
        [Test]
        public void TheFirstLookIsNotAtAWall()
        {
            var wrong = new List<string>(); var says = new List<string>(); var turned = 0;
            foreach (var (id, plan, city, _) in Story())
            {
                var spawn = plan.Markers.FirstOrDefault(m => m.Kind == "spawn" && m.Id == "start") ?? plan.Markers.FirstOrDefault(m => m.Kind == "spawn"); if (spawn == null) continue;
                var life = plan.Markers.Where(m => m.Kind is "npc" or "talk" or "container").ToList(); if (life.Count == 0) continue;
                double meant = Math.Atan2(life.Average(m => m.X) - spawn.X, life.Average(m => m.Z) - spawn.Z) * 180 / Math.PI + 20;
                var shut = PlaceSight.Shut(plan, city, spawn.X, spawn.Z); var open = PlaceSight.Open(shut, meant); float before = PlaceSight.At(shut, meant), after = PlaceSight.At(shut, open);
                if (Math.Abs(open - meant) > 1) { turned++; says.Add($"{id}: {before:0.00} of the view shut, turned by {open - meant:0} to {after:0.00}"); }
                if (after > 0.33f || after > before + 1e-3f) wrong.Add($"{id}: {after:0.00} of the first look is wall ({before:0.00} where it was meant)");
                if (before < 0.12f && Math.Abs(open - meant) > 1) wrong.Add($"{id}: turned away from an open view");
            }
            TestContext.WriteLine(string.Join("\n", says)); Assert.That(turned, Is.LessThan(15)); Assert.That(wrong, Is.Empty);
        }

        /// <summary>A picture whose meta does not say how it is brought in was not there for the materials: every ground was drawn with the
        /// shader's grey stand-in and every stain, track and crack was invisible, without a word in any log.</summary>
        [Test]
        public void TheGroundsPicturesSayHowTheyAreBroughtIn()
        {
            var dir = Path.Combine(ContentFixture.ContentDir(), "..", "..", "SecondFace", "Textures", "Dress"); var all = Directory.GetFiles(dir, "*.png"); Assert.That(all, Is.Not.Empty);
            var wrong = all.Where(f => !File.Exists(f + ".meta") || !File.ReadAllText(f + ".meta").Contains("TextureImporter:") || !File.ReadAllText(f + ".meta").Contains("textureShape: 1")).Select(Path.GetFileName);
            Assert.That(wrong, Is.Empty);
        }
    }
}
