using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core;
using SecondFace.Core.Content;
using SecondFace.Core.Dialogue;
using SecondFace.Core.Quest;
using SecondFace.Core.State;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>Journeys by the map, and what the passing of time does (P12): the hours are lived, the road asks once, a stop is
    /// kept and gone on from, and the point of the road it is met at is dry land outside any town.</summary>
    public class JourneyTests
    {
        private static WorldMap Map => Registry.WorldMap;

        /// <summary>No test's jobs or ruins' people left in the registries for the tests of the written content.</summary>
        [TearDown] public void Clean() { var g = States.NewGame("shale", 1, 1); Jobs.Register(g); Ruins.Register(g); }

        private static GameState New(string at = "shale") { ContentFixture.Db(); var g = States.NewGame(at, 0, 0); g.World.KnownLocations.Add(at); return g; }
        private static Trip Plan(GameState g, string from, string to) => Travel.PlanTrip(Map, from, to, new TravelOptions { Known = id => Journey.Known(g, id) || id == from || id == to });

        /// <summary>A seed whose first roll is trouble on this road, and one whose first roll is none.</summary>
        private static Rng Seed(Func<double, bool> first)
        {
            for (uint s = 1; s < 100000; s++) if (first(new Rng(s).Next())) return new Rng(s);
            throw new InvalidOperationException();
        }

        [Test]
        public void AQuietJourneyArrivesWithItsHoursLived()
        {
            var g = New();
            var trip = Plan(g, "shale", "drywells");
            var before = g.Minutes;
            g.World.Timers.Add(new Timer { Id = "t", At = before + 30, Effects = JArray.Parse("[{\"set\":\"jt_rang\"}]") });
            var r = Journey.Go(g, Map, "drywells", trip, Seed(v => v > 0.96));
            Assert.That(r.Stop, Is.Null); Assert.That(r.Passed, Is.Empty);
            Assert.That(g.LocationId, Is.EqualTo("drywells")); Assert.That(g.World.At, Is.EqualTo("drywells"));
            Assert.That(g.World.KnownLocations, Does.Contain("drywells"));
            Assert.That(g.Minutes - before, Is.EqualTo(trip.Legs.Sum(l => l.Hours) * 60).Within(1.0 * trip.Legs.Count));
            Assert.That(g.Flag("jt_rang"), Is.EqualTo(true), "a timer that came due on the way");
        }

        [Test]
        public void WhatIsMetOnTheRoadIsToldOrStopsTheJourney()
        {
            var stops = 0; var told = 0;
            for (uint s = 1; s <= 400; s++)
            {
                var g = New();
                var trip = Plan(g, "shale", "tollhouse");
                var r = Journey.Go(g, Map, "tollhouse", trip, new Rng(s * 7919));
                told += r.Passed.Count;
                if (r.Stop == null) { Assert.That(g.LocationId, Is.EqualTo("tollhouse")); Assert.That(Journey.Stopped(g), Is.Null); continue; }
                stops++;
                Assert.That(g.LocationId, Is.EqualTo(r.Stop.Map)); Assert.That(r.Stop.Along, Is.InRange(0.35, 0.65));
                Assert.That(Registry.Dialogues.ContainsKey(r.Stop.Dialogue), r.Stop.Dialogue);
                Assert.That(r.Stop.HoursLeft, Is.GreaterThan(0));
            }
            Assert.That(stops, Is.GreaterThan(10)); Assert.That(told, Is.GreaterThan(10));
        }

        [Test]
        public void AStopIsKeptInTheSaveAndGoneOnFrom()
        {
            var g = New();
            JourneyResult r = null;
            for (uint s = 1; r?.Stop == null; s++)
            {
                g = New();
                r = Journey.Go(g, Map, "ninebridge", Plan(g, "shale", "ninebridge"), new Rng(s * 104729));
            }
            g.LocationId = r.Stop.Map;
            var back = JObject.FromObject(Journey.Stopped(g)).ToObject<RoadStop>();
            Assert.That(back.LegTo, Is.EqualTo(r.Stop.LegTo)); Assert.That(back.Npcs.Count, Is.EqualTo(r.Stop.Npcs.Count));
            var left = Journey.HoursLeft(g, Map, back);
            Assert.That(left, Is.GreaterThanOrEqualTo(back.HoursLeft));
            var at = g.Minutes;
            var on = Journey.GoOn(g, Map, new Rng(5));
            Assert.That(on.Stop, Is.Null, "the road asks once a journey");
            Assert.That(g.LocationId, Is.EqualTo("ninebridge")); Assert.That(g.World.Trip, Is.Null);
            Assert.That((g.Minutes - at) / 60, Is.EqualTo(left).Within(0.2));
            Assert.That(Journey.GoOn(g, Map, new Rng(5)), Is.Null, "nothing to go on from");
        }

        [Test]
        public void WorkTakenOnARoadIsThereWhateverTheRoll()
        {
            var g = New();
            Jobs.Sync(g);
            var paper = g.World.Boards.Values.SelectMany(b => b).Select(n => n.Paper).First(p => p != null);
            Assert.That(Jobs.Take(g, paper.Id));
            new QuestEngine(Registry.Quests, g).QuestStart(paper.Id);
            Assert.That(g.World.Quests[paper.Id].Stage, Is.EqualTo("go"));
            g.World.KnownLocations.Add(paper.From); g.World.KnownLocations.Add(paper.To);
            var road = Map.Routes.Find(x => (x.A == paper.From && x.B == paper.To) || (x.A == paper.To && x.B == paper.From));
            var trip = new Trip { Legs = { new TripLeg { From = paper.To, To = paper.From, Mode = "foot", Hours = 10, Risk = 0 } }, Hours = 10 };
            Assert.That(road, Is.Not.Null);
            var r = Journey.Go(g, Map, paper.From, trip, Seed(v => v > 0.99), null, true);
            Assert.That(r.Stop?.Encounter, Is.EqualTo("re_" + paper.Id));
            Assert.That(r.Stop.Along, Is.EqualTo(1 - paper.Along).Within(1e-9), "at the job's own point of the road, from the other end");
            Journey.Register(r.Stop);
            Assert.That(Registry.Maps[r.Stop.Map].Npcs.Count, Is.EqualTo(r.Stop.Npcs.Count));
            Assert.That(Registry.Maps[r.Stop.Map].Npcs.All(n => Registry.Npcs.ContainsKey(n.Def) && n.Dialogue == Jobs.SceneTree(paper.Id)));
            Journey.Register(null);
            Assert.That(Registry.Maps[r.Stop.Map].Npcs, Is.Empty);
        }

        /// <summary>Work walked away from is not met again a step on, and is there for whoever comes by its road anew.</summary>
        [Test]
        public void WorkWalkedAwayFromIsNotMetAgainAtTheSameSpot()
        {
            var g = New();
            Jobs.Sync(g);
            var paper = g.World.Boards.Values.SelectMany(b => b).Select(n => n.Paper).First(p => p != null);
            Assert.That(Jobs.Take(g, paper.Id));
            new QuestEngine(Registry.Quests, g).QuestStart(paper.Id);
            Trip Way(double enter) => new() { Legs = { new TripLeg { From = paper.From, To = paper.To, Mode = "foot", Hours = 10, Risk = 0, Enter = enter } }, Hours = 10 };
            var r = Journey.Go(g, Map, paper.To, Way(0), Seed(v => v > 0.99), null, true);
            Assert.That(r.Stop?.Encounter, Is.EqualTo("re_" + paper.Id));
            Assert.That(Journey.Go(g, Map, paper.To, Way(r.Stop.Along), Seed(v => v > 0.99), null, true).Stop, Is.Null, "set off again from the scene");
            Assert.That(Journey.Go(g, Map, paper.To, Way(0), Seed(v => v > 0.99), null, true).Stop?.Encounter, Is.EqualTo("re_" + paper.Id), "by the road anew");
        }

        [Test]
        public void EveryRoadHasDryGroundForAStopAndTheWayOnIsRight()
        {
            ContentFixture.Db();
            var dir = TestContext.CurrentContext.TestDirectory;
            const string World = "unity/Assets/StreamingAssets/world";
            while (dir != null && !Directory.Exists(Path.Combine(dir, World))) dir = Path.GetDirectoryName(dir);
            dir = Path.Combine(dir, World);
            var layout = WorldLayout.Read(File.ReadAllText(Path.Combine(dir, "places.json")), File.ReadAllText(Path.Combine(dir, "roads.json")));
            bool Clear(float x, float z) => !layout.Places.Values.Any(p => p.Contains(x, z, 60f));
            var none = new List<string>();
            foreach (var route in Map.Routes)
            {
                if (!layout.Places.ContainsKey(route.A) || !layout.Places.ContainsKey(route.B)) continue;
                var p = Journey.Point(layout, route.A, route.B, 0.5, Clear);
                if (p == null) { none.Add(route.A + "-" + route.B); continue; }
                Assert.That(Math.Sqrt(p.Value.DirX * p.Value.DirX + p.Value.DirZ * p.Value.DirZ), Is.EqualTo(1).Within(1e-3));
                var q = Journey.Point(layout, route.B, route.A, 0.5, Clear).Value;
                Assert.That(q.DirX * p.Value.DirX + q.DirZ * p.Value.DirZ, Is.LessThan(0.2f), $"{route.A}-{route.B}: the way back runs the other way");
            }
            Assert.That(none, Is.Empty);
        }

        [Test]
        public void TheRuinsAreWalkedToAndFromByTheirRoads()
        {
            var g = New();
            foreach (var l in Map.Locations.Keys) g.World.Knowledge.Add("loc_" + l);
            foreach (var site in Registry.Ruins.Sites)
            {
                var i = site.Road.IndexOf('-');
                string a = site.Road.Substring(0, i), b = site.Road.Substring(i + 1);
                double whole = Journey.Plan(g, Map, a, b, 8).Hours, one = Journey.Plan(g, Map, a, site.Id, 8).Hours, two = Journey.Plan(g, Map, site.Id, b, 8).Hours;
                Assert.That(one, Is.GreaterThan(0), site.Id);
                Assert.That(one + two, Is.GreaterThanOrEqualTo(whole - 0.2), $"{site.Id}: no shorter through it");
                Assert.That(Journey.Plan(g, Map, site.Id, a, 8).Hours, Is.EqualTo(one).Within(0.11), $"{site.Id}: there and back");
                var j = Journey.Go(g, Map, site.Id, Journey.Plan(g, Map, a, site.Id, 8), new Rng(3), null, true);
                Assert.That(j.Stop, Is.Null); Assert.That(g.LocationId, Is.EqualTo(site.Id));
            }
            Assert.That(Journey.Plan(g, Map, "shale", "nowhere", 8), Is.Null);
        }

        /// <summary>The world's own places and roads, as the game reads them.</summary>
        private static WorldLayout Layout()
        {
            var at = TestContext.CurrentContext.TestDirectory;
            const string file = "unity/Assets/StreamingAssets/world/";
            while (at != null && !Directory.Exists(Path.Combine(at, file))) at = Path.GetDirectoryName(at);
            if (at == null) at = Directory.GetCurrentDirectory();
            while (at != null && !Directory.Exists(Path.Combine(at, file))) at = Path.GetDirectoryName(at);
            Assert.That(at, Is.Not.Null, "the world's data");
            return WorldLayout.Read(File.ReadAllText(Path.Combine(at, file, "places.json")), File.ReadAllText(Path.Combine(at, file, "roads.json")));
        }

        [Test]
        public void EveryPlaceOfTheWorldCanBeSetOutFromAndGoneTo()
        {
            var g = New(); var w = Layout();
            foreach (var p in w.Places.Values)
            {
                if (p.Id == "shale") continue;
                foreach (var l in Map.Locations.Keys) g.World.Knowledge.Add("loc_" + l);
                Trip there = Journey.Plan(g, Map, w, "shale", p.Id, 8), back = Journey.Plan(g, Map, w, p.Id, "shale", 8);
                Assert.That(there, Is.Not.Null, "to " + p.Id); Assert.That(back, Is.Not.Null, "from " + p.Id);
                Journey.Go(g, Map, p.Id, there, new Rng(5), null, true);
                Assert.That(g.LocationId, Is.EqualTo(p.Id));
            }
            var within = Journey.Plan(g, Map, w, "site_md_market", "site_md_lantern", 8);
            Assert.That(within.Legs, Is.Empty); Assert.That(within.Hours, Is.InRange(0.01, 0.5), "across the city");
        }

        [Test]
        public void AStopOnTheWayToARuinOrADistrictEndsThere()
        {
            var w = Layout(); int stops = 0, whole = 0;
            var ruin = Registry.Ruins.Sites.First(x => x.Road.StartsWith("shale-") || x.Road.EndsWith("-shale"));
            foreach (var to in new[] { ruin.Id, "site_md_market" })
                for (uint s = 1; s <= 250; s++)
                {
                    var g = New();
                    foreach (var l in Map.Locations.Keys) g.World.Knowledge.Add("loc_" + l);
                    var trip = Journey.Plan(g, Map, w, "shale", to, 8);
                    var before = g.Minutes;
                    var r = Journey.Go(g, Map, to, trip, new Rng(s * 7919));
                    if (r.Stop == null) { Assert.That(g.LocationId, Is.EqualTo(to)); continue; }
                    stops++;
                    var leg = trip.Legs.First(l => l.From == r.Stop.LegFrom && l.To == r.Stop.LegTo);
                    Assert.That(r.Stop.Along, Is.InRange(leg.Enter, leg.Leave), "on the part of the road that is walked");
                    Assert.That(Journey.Plan(g, Map, w, r.Stop.Map, to, 8), Is.Not.Null, "the map can plan on from the stop");
                    var left = Journey.HoursLeft(g, Map, r.Stop);
                    // (a passing thing can cost hours of its own: only the journeys without one add up to the way)
                    if (r.Passed.Count == 0) { whole++; Assert.That((g.Minutes - before) / 60 + left, Is.EqualTo(trip.Legs.Sum(l => l.Hours)).Within(0.3), "no hours lost or added"); }
                    Journey.GoOn(g, Map, new Rng(1));
                    Assert.That(g.LocationId, Is.EqualTo(to));
                }
            Assert.That(stops, Is.GreaterThan(20)); Assert.That(whole, Is.GreaterThan(20));
        }

        [Test]
        public void FromAStopTheWayBackIsAsLongAsTheWayWalked()
        {
            var g = New();
            var trip = Plan(g, "shale", "tollhouse");
            Journey.Keep(g, new RoadStop { To = "tollhouse", LegFrom = trip.Legs[0].From, LegTo = trip.Legs[0].To, Along = 0.4, HoursLeft = trip.Legs[0].Hours * 0.6, Map = "wild_track" });
            Assert.That(Journey.Plan(g, Map, "wild_track", "shale", 8).Hours, Is.EqualTo(trip.Legs[0].Hours * 0.4).Within(0.1));
            Assert.That(Journey.Plan(g, Map, "wild_track", trip.Legs[0].To, 8).Hours, Is.EqualTo(trip.Legs[0].Hours * 0.6).Within(0.1));
        }

        [Test]
        public void ThePassingThingsReadAsAPageThatEnds()
        {
            var g = New();
            var d = Journey.Tell(new[] { "One.", "Two.", "Three." }, "Go on.", "Arrive.");
            var run = new DialogueRunner(d, g, new QuestEngine(Registry.Quests, g));
            var turns = 0;
            while (!run.Ended && turns < 9) { Assert.That(run.Choose(run.View().Options[0].Id)); turns++; }
            Assert.That(turns, Is.EqualTo(3));
            Assert.That(Journey.Tell(new string[0], "a", "b"), Is.Null);
        }

        [Test]
        public void AToldOfPlaceIsOnTheMap()
        {
            var g = New();
            Assert.That(Journey.Known(g, "ninebridge"), Is.False);
            Logic.Apply(JArray.Parse("[{\"learn\":\"loc_ninebridge\"}]"), g);
            Assert.That(Journey.Known(g, "ninebridge"));
        }

        [Test]
        public void ADayPassesOnceForTheBodyAndTheNews()
        {
            var g = New();
            Elapsed.Step(g);
            Assert.That(g.World.BodyDay, Is.EqualTo(Clock.DayOf(g.Minutes)));
            Assert.That(g.Flag("wheel_near"), Is.Not.Null, "people know where the camp is");
            g.Pc.Sheet.Drift = 60;
            g.Minutes += 1440 * 2;
            Elapsed.Step(g);
            var after = g.Pc.Sheet.Drift;
            Elapsed.Step(g);
            Assert.That(g.Pc.Sheet.Drift, Is.EqualTo(after), "the same day again changes nothing");
        }
    }
}
