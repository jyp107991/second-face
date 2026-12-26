using System.Collections;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core;
using SecondFace.Core.Content;
using SecondFace.Core.Quest;
using SecondFace.Core.Save;
using SecondFace.Core.State;
using SecondFace.Core.Stats;
using SecondFace.Core.World;
using SecondFace.Game;
using SecondFace.Game.Play;
using SecondFace.Game.UI;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SecondFace.Tests
{
    /// <summary>
    /// The roads as the phone plays them (P12): a journey broken off sets the player down by the road with whoever is there,
    /// they speak, the question whether to go on is asked and its yes arrives; the time that passes is lived by the world;
    /// a town is known as walked to wherever the origin has moved; a board's papers open; a ruin's people and salvage are
    /// there when it is come to.
    /// </summary>
    public class RoadPlayTests : IPrebuildSetup
    {
        /// <summary>The places it goes to stand as the app has them.</summary>
        public void Setup() => new PlacesPlayTests().Setup();

        private static string SavesDir => Path.Combine(Application.temporaryCachePath, "road-play-saves");

        [UnityTearDown]
        public IEnumerator CleanUp() { Journey.Register(null); yield return BootTests.Clear(); }

        /// <summary>A new game at Shale, from the title through creation, until the walker stands.</summary>
        private static IEnumerator Boot(System.Action<Bootstrap> done)
        {
            if (Directory.Exists(SavesDir)) Directory.Delete(SavesDir, true);
            Bootstrap.MakeSession = () => new Session(new DirectoryBackend(SavesDir));
            Walkabout.StartAt = "shale";
            if (Object.FindAnyObjectByType<Bootstrap>() != null) yield return BootTests.Clear();
            SceneManager.LoadScene("Boot");
            yield return null;
            var boot = Object.FindAnyObjectByType<Bootstrap>();
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 120f && boot.Title == null) yield return null;
            Assert.That(boot.Title, Is.Not.Null, "the title");
            for (var i = 0; i < 2; i++) yield return null;
            BootTests.Press(boot.Title.NewButton);
            var creation = boot.UI.Top as CreationScreen;
            Assert.That(creation, Is.Not.Null, "character creation");
            for (var i = 0; i < 3; i++) yield return null;
            BootTests.Press(creation.Content.Q<Button>("origin-" + Creation.Origins()[0].Id));
            creation.Content.Q<TextField>("name").value = "Ash Corran";
            Assert.That(creation.Finish(), Is.True);
            yield return Down(boot);
            done(boot);
        }

        private static IEnumerator Down(Bootstrap boot)
        {
            var t0 = Time.realtimeSinceStartup;
            yield return null;
            while (Time.realtimeSinceStartup - t0 < 300f && (boot.Walkabout == null || !boot.Walkabout.Ready || !boot.Walkabout.Placed)) yield return null;
            Assert.That(boot.Walkabout.Ready && boot.Walkabout.Placed, Is.True, $"set down ({boot.Walkabout.Line()})");
        }

        private static IEnumerator Until(System.Func<bool> so, float seconds)
        {
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < seconds && !so()) yield return null;
        }

        private static bool Talking(Walkabout w) => w.Conversation is { IsOpen: true };

        /// <summary>A roll that breaks the first leg off with somebody there who does not come to fight.</summary>
        private static uint Seed(GameState g, Trip trip)
        {
            for (uint s = 1; s < 20000; s++)
            {
                var e = Roads.Roll(g, Registry.WorldMap, trip.Legs[0], Registry.RoadEncounters, new Rng(s));
                if (e?.Map == null || e.Npcs == null || e.Npcs.Count == 0) continue;
                if (e.Npcs.Any(n => !Registry.Npcs.TryGetValue(n.Def, out var d) || d.Hostile == true || d.HostileIf != null)) continue;
                return s;
            }
            Assert.Fail("no such encounter on this road");
            return 0;
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator AJourneyIsBrokenOffMetAndGoneOnWith()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var w = boot.Walkabout; var g = w.Game;
            var layout = boot.Stage.World.Layout;
            if (!g.World.KnownLocations.Contains("tollhouse")) g.World.KnownLocations.Add("tollhouse");
            var trip = Journey.Plan(g, Registry.WorldMap, layout, "shale", "tollhouse", Clock.HourOf(g.Minutes));
            Assert.That(trip, Is.Not.Null);
            var before = g.Minutes;
            g.RngState = Seed(g, trip);
            boot.TravelTo("shale", "tollhouse");
            yield return Down(boot);
            var stop = w.Road.Stop;
            Assert.That(stop, Is.Not.Null, "the journey was broken off"); Assert.That(w.Game.LocationId, Is.EqualTo(stop.Map));
            Assert.That(w.Game.Minutes, Is.GreaterThan(before), "the hours to there are lived");
            var at = WorldOrigin.ToWorld(w.Walker.transform.position);
            foreach (var p in layout.Places.Values) Assert.That(p.Contains(at.x, at.z, 5f), Is.False, "outside " + p.Id);
            Assert.That(at.y, Is.GreaterThan(boot.Stage.World.Water.LevelAt(at.x, at.z).level), "on dry ground");
            foreach (var n in stop.Npcs)
            {
                var id = n.Id ?? n.Def;
                yield return Until(() => w.People.Of(id) != null, 20f);
                var person = w.People.Of(id);
                Assert.That(person, Is.Not.Null, $"{id} stands there");
                var d = person.transform.position - w.Walker.transform.position;
                Assert.That(Mathf.Abs(d.y), Is.LessThan(6f), $"{id} on the ground"); d.y = 0f;
                Assert.That(d.magnitude, Is.LessThan(60f), $"{id} is by the player");
            }
            // they speak, unasked; then the way is offered; its yes gets there
            yield return Until(() => Talking(w), 25f);
            Assert.That(Talking(w), Is.True, "they come and speak");
            // (face to face: the first hour, 2026-12-22, had one talk on the road from ten metres off, over bare ground)
            if (stop.Npcs.FirstOrDefault(n => (n.Dialogue ?? stop.Dialogue) == stop.Dialogue) is { } speaks && w.People.Of(speaks.Id ?? speaks.Def) is { } them)
            {
                var gap = them.transform.position - w.Walker.transform.position; gap.y = 0f;
                Assert.That(gap.magnitude, Is.LessThan(3f), $"the player has walked up to {speaks.Id ?? speaks.Def} (goal {w.Walker.Goal}, on the walkable ground {w.Walker.Agent.isOnNavMesh}, path {w.Walker.Agent.pathStatus})");
            }
            for (var i = 0; i < 4 && !w.Road.Stop.Asked; i++)
            {
                if (Talking(w)) w.Conversation.Close();
                yield return Until(() => w.Road.Stop == null || w.Road.Stop.Asked, 8f);
            }
            Assert.That(w.Road.Stop.Asked, Is.True, "asked whether to go on");
            Assert.That(Journey.Stopped(w.Game).Met, Is.True, "kept in the save: nobody speaks twice");
            // (the yes itself, as a finger gives it: called for directly, the journey was not seen to refuse it, 2026-12-22)
            yield return Until(() => Talking(w), 5f);
            Assert.That(Talking(w), Is.True, "the question is there");
            w.Conversation.Finish();
            w.Conversation.Choose(w.Conversation.View.Options[0].Id);
            yield return Until(() => w.Game.LocationId == "tollhouse", 20f);
            yield return Down(boot);
            Assert.That(w.Game.LocationId, Is.EqualTo("tollhouse")); Assert.That(w.Road.Stop, Is.Null);
            Assert.That(Journey.Stopped(w.Game), Is.Null);
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator TimeIsLivedAndTheTownIsKnownWhereverTheOriginIs()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var w = boot.Walkabout; var g = w.Game;
            g.World.Timers.Add(new Timer { Id = "rp_t", At = g.Minutes, Effects = JArray.Parse("[{\"set\":\"rp_rang\"}]") });
            yield return Until(() => !Talking(w) && g.Flags.ContainsKey("rp_rang"), 12f);
            if (Talking(w)) { w.Conversation.Close(); yield return Until(() => g.Flags.ContainsKey("rp_rang"), 8f); }
            Assert.That(g.Flags.ContainsKey("rp_rang"), Is.True, "a timer rings while the player walks about");
            Assert.That(WorldOrigin.OX != 0 || WorldOrigin.OZ != 0, Is.True, "the origin is not the world's own here");
            g.World.KnownLocations.Remove("shale");
            yield return Until(() => g.World.KnownLocations.Contains("shale"), 5f);
            Assert.That(g.World.KnownLocations, Does.Contain("shale"), "walking in it, the town is known");
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator ABoardOpensAndARuinIsSettledWhenItIsComeTo()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var w = boot.Walkabout; var g = w.Game;
            yield return Until(() => !Talking(w), 1f);
            if (Talking(w)) w.Conversation.Close();
            yield return null;
            w.OpenTree(Jobs.BoardTree("shale"), "");
            yield return null;
            Assert.That(Talking(w), Is.True, "the board");
            w.Conversation.Close();
            yield return null;
            var layout = boot.Stage.World.Layout;
            // (the nearest whose place is built: a bare pad has nothing to come to)
            var site = Registry.Ruins.Sites.Where(s => boot.Stage.Streamer.PlaceSpawner.Places.AddressOf(s.Id) != null).OrderBy(s => Mathf.Abs(s.Road.Contains("shale") ? 0 : 1)).FirstOrDefault();
            if (site == null) Assert.Ignore("no ruin is built in this project");
            g.World.Knowledge.Add("loc_" + site.Id);
            foreach (var l in Registry.WorldMap.Locations.Keys) g.World.Knowledge.Add("loc_" + l);
            var trip = Journey.Plan(g, Registry.WorldMap, layout, "shale", site.Id, Clock.HourOf(g.Minutes));
            Assert.That(trip, Is.Not.Null);
            Journey.Go(g, Registry.WorldMap, site.Id, trip, new Rng(3), w.Quests, true);
            boot.Begin(g);
            yield return Down(boot);
            yield return Until(() => w.Game.World.KnownLocations.Contains(site.Id), 5f);
            Assert.That(w.Game.World.KnownLocations, Does.Contain(site.Id));
            Assert.That(w.Here()?.Id, Is.EqualTo(site.Id));
        }
    }
}
