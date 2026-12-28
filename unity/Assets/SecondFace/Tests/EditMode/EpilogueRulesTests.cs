using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Dialogue;
using SecondFace.Core.Quest;
using SecondFace.Core.Save;
using SecondFace.Core.State;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>
    /// The closing pages' rules (Core <see cref="Epilogue"/>) over every page the content has: each picture's place, spot,
    /// people, light and weather are the game's own; its people find room about the spot, apart, on clear ground of the spot's
    /// own room, in a loose group and not a line; a story is told page by page from the first to the last, goes on where it
    /// was broken off and skips to its end; the save the story makes before the point of no return is kept apart and is what
    /// "Continue" goes back to once a game is over. And every event the content raises is one the game answers.
    /// </summary>
    public class EpilogueRulesTests
    {
        [SetUp] public void Load() => ContentFixture.Db();

        private static DialogueDef Tree => Registry.Dialogues[Epilogue.Tree];
        private static List<SlideOrder> All => Epilogue.Slides(Tree).ToList();
        private static string Name(SlideOrder s) => s.Slide + "/" + s.Variant;

        private static string World(string file) => Path.Combine(ContentFixture.ContentDir(), "..", "world", file);
        private static WorldLayout Layout() => WorldLayout.Read(File.ReadAllText(World("places.json")), File.ReadAllText(World("roads.json")));

        /// <summary>The world's places as the game's layout has them (what Walkabout.PlaceOf reads).</summary>
        private static Func<string, string> Places()
        {
            var layout = Layout();
            return map => layout.Places.Values.FirstOrDefault(p => p.Map == map)?.Id ?? (layout.Places.ContainsKey(map) ? map : null);
        }

        [Test]
        public void EveryPageNamesARealPlaceSpotPersonLightAndWeather()
        {
            var bad = new List<string>();
            var places = Places();
            Assert.That(All.Count, Is.EqualTo(181), "the content's pictures");
            Assert.That(All.Select(s => s.Slide).Distinct().Count(), Is.EqualTo(27), "the content's pages");
            Assert.That(All.Select(Name).Distinct().Count(), Is.EqualTo(181), "each named once");
            var roadside = new HashSet<string>(); var rooms = new HashSet<string>();
            foreach (var s in All)
            {
                if (!Registry.Maps.TryGetValue(s.Place, out var map)) { bad.Add($"{Name(s)}: no map {s.Place}"); continue; }
                if (s.Spot == null || map.Spots == null || !map.Spots.ContainsKey(s.Spot)) bad.Add($"{Name(s)}: {s.Place} has no spot {s.Spot}");
                foreach (var p in s.People) if (!Registry.Npcs.ContainsKey(p.Npc)) bad.Add($"{Name(s)}: nobody is {p.Npc}");
                if (Epilogue.Hour(s.Light) == null) bad.Add($"{Name(s)}: no light {s.Light}");
                if (Epilogue.Weather(s.Weather) == null) bad.Add($"{Name(s)}: no weather {s.Weather}");
                if (s.Years is < 0 or > 60) bad.Add($"{Name(s)}: {s.Years} years on");
                if (Epilogue.Roadside(s.Place, places)) roadside.Add(s.Place);
                else if (Goto.Resolve(s.Place, null, places) is { Via: not "map" }) rooms.Add(s.Place);
            }
            Assert.That(bad, Is.Empty, string.Join("\n", bad));
            Assert.That(roadside, Is.EquivalentTo(new[] { "wild_track", "wild_rough" }), "the stretches of country no place holds");
            TestContext.WriteLine("rooms that are no place of their own: " + string.Join(", ", rooms.OrderBy(r => r)));
        }

        [Test]
        public void TheCountrysPagesAreByARealRoadOnDryOpenGround()
        {
            var layout = Layout();
            var gen = new TerrainGen(ControlMap.Read(File.ReadAllBytes(World("control.bin"))), layout, StyleMap.Read(File.ReadAllBytes(World("style.bin"))));
            var water = new WorldWater(gen, layout);
            bool Dry(float x, float z) => gen.Natural(x, z) > water.LevelAt(x, z).level + 0.4f;
            var places = Places(); var n = 0;
            foreach (var s in All.Where(s => Epilogue.Roadside(s.Place, places)))
            {
                n++;
                var at = Epilogue.Country(layout, Registry.Maps[s.Place], s.Spot, Dry);
                Assert.That(at, Is.Not.Null, Name(s));
                var (x, z, _) = at.Value;
                foreach (var p in layout.Places.Values) Assert.That(p.Contains(x, z, 20f), Is.False, $"{Name(s)}: clear of {p.Id}");
                for (var a = 0; a < 16; a++)
                    foreach (var r in new[] { 3f, 6f, 12f })
                        Assert.That(Dry(x + (float)Math.Cos(a * Math.PI / 8) * r, z + (float)Math.Sin(a * Math.PI / 8) * r), Is.True, $"{Name(s)}: dry about it");
                // not on a slope nobody would stand about on
                var h = gen.Natural(x, z);
                for (var a = 0; a < 8; a++)
                    Assert.That(Math.Abs(gen.Natural(x + (float)Math.Cos(a * Math.PI / 4) * 4f, z + (float)Math.Sin(a * Math.PI / 4) * 4f) - h), Is.LessThan(2.4f), $"{Name(s)}: level enough");
            }
            Assert.That(n, Is.GreaterThan(0));
            TestContext.WriteLine($"{n} pages by the road");
        }

        [Test]
        public void TheLightWordsAreHoursTheSkyShowsThatWay()
        {
            float Sun(string word) => Sky.Sun(Epilogue.Hour(word).Value).elevation;
            Assert.That(Sun("day"), Is.GreaterThan(40f)); Assert.That(Sun(null), Is.EqualTo(Sun("day")));
            Assert.That(Sun("dawn"), Is.InRange(3f, 14f)); Assert.That(Sun("dusk"), Is.InRange(3f, 14f));
            Assert.That(Epilogue.Hour("dawn"), Is.LessThan(12)); Assert.That(Epilogue.Hour("dusk"), Is.GreaterThan(12));
            Assert.That(Sun("night"), Is.LessThan(-14f));
            Assert.That(Epilogue.Hour("noonish"), Is.Null); Assert.That(Epilogue.Weather("hail"), Is.Null);
            Assert.That(Epilogue.Weather(null), Is.EqualTo(WeatherKind.Clear)); Assert.That(Epilogue.Weather("snow"), Is.EqualTo(WeatherKind.Snow));
        }

        [Test]
        public void ThePlayersClothesWearByTheYears()
        {
            Assert.That(Epilogue.Worn(null), Is.EqualTo(0f)); Assert.That(Epilogue.Worn(0), Is.EqualTo(0f));
            Assert.That(Epilogue.Worn(1), Is.InRange(0.01f, 0.1f)); Assert.That(Epilogue.Worn(19), Is.EqualTo(1f)); Assert.That(Epilogue.Worn(40), Is.EqualTo(1f));
        }

        // ---- who is in them, and how they stand ------------------------------------------------------------------------------

        [Test]
        public void APictureHasThoseWhoseConditionHoldsAndWhoLive()
        {
            var s = SlideOrder.From(JObject.Parse(@"{ ""slide"": ""t"", ""variant"": ""v"", ""place"": ""shale"", ""spot"": ""bar"", ""people"": [
                { ""npc"": ""a"" }, { ""npc"": ""b"", ""if"": { ""flag"": ""b_here"" } }, { ""npc"": ""c"" }, { ""npc"": ""a"" }, { ""npc"": ""d"" } ], ""pc"": { ""years"": 4 } }"));
            var g = States.NewGame("shale", 0, 0);
            Assert.That(s.Years, Is.EqualTo(4));
            Assert.That(Epilogue.Cast(s, g), Is.EqualTo(new[] { "a", "c", "d" }), "each once, b not here");
            g.SetFlag("b_here", true);
            g.Npcs["c"] = new NpcSave { Dead = true }; g.Npcs["shale/d"] = new NpcSave { Dead = true };
            Assert.That(Epilogue.Cast(s, g), Is.EqualTo(new[] { "a", "b" }), "the dead are in no picture, however their save is keyed");
            Assert.That(SlideOrder.From(JObject.Parse("{}")), Is.Null); Assert.That(SlideOrder.From(null), Is.Null);
        }

        [Test]
        public void EveryPagesPeopleFindRoomApartOnClearGround()
        {
            var bad = new List<string>(); var furthest = 0f; var closest = float.MaxValue; var most = 0;
            foreach (var s in All)
            {
                var map = Registry.Maps[s.Place];
                var plan = PlacePlan.Build(map);
                var (cx, cz) = PlacePlan.TileCentre(map, map.Spots[s.Spot].X, map.Spots[s.Spot].Y);
                var ground = Epilogue.Ground(plan, cx, cz);
                var near = Epilogue.Near(ground);
                // everyone the page could ever show, and the player
                var n = s.People.Select(p => p.Npc).Distinct().Count() + (s.Years != null ? 1 : 0);
                most = Math.Max(most, n);
                foreach (var open in new[] { 20f, 140f, 260f })
                {
                    var set = Epilogue.Arrange(n, open, ground, Epilogue.Seed(s));
                    if (set.Count != n) { bad.Add($"{Name(s)} at {s.Place}/{s.Spot}: room for {set.Count} of {n}"); continue; }
                    var by = Epilogue.Arrange(n, open, near, Epilogue.Seed(s)).Count;
                    if (by != n) bad.Add($"{Name(s)} at {s.Place}/{s.Spot}: a short way to {by} of {n}");
                    for (var i = 0; i < n; i++)
                    {
                        if (!ground(set[i].X, set[i].Z)) bad.Add($"{Name(s)}: person {i} is not on clear ground");
                        furthest = Math.Max(furthest, (float)Math.Sqrt(set[i].X * set[i].X + set[i].Z * set[i].Z));
                        for (var j = 0; j < i; j++)
                        {
                            var d = (float)Math.Sqrt(Math.Pow(set[i].X - set[j].X, 2) + Math.Pow(set[i].Z - set[j].Z, 2));
                            closest = Math.Min(closest, d);
                            if (d < Epilogue.Apart) bad.Add($"{Name(s)}: {i} and {j} are {d:0.00} m apart");
                        }
                    }
                    if (n > 1) foreach (var p in set) if (Away(p, set) > 80f) bad.Add($"{Name(s)}: someone faces {Away(p, set):0}° from the rest");
                }
            }
            Assert.That(bad, Is.Empty, string.Join("\n", bad.Take(40)) + $"\n({bad.Count})");
            TestContext.WriteLine($"up to {most} people, {closest:0.00} m apart at the nearest, {furthest:0.0} m from the spot at the furthest");
        }

        /// <summary>How far someone's facing is from the middle of the others (degrees).</summary>
        private static float Away(SlideStand p, List<SlideStand> all)
        {
            var o = all.Where(q => q.X != p.X || q.Z != p.Z).ToList();
            var to = Math.Atan2(o.Average(q => q.X) - p.X, o.Average(q => q.Z) - p.Z) * 180 / Math.PI;
            var d = Math.Abs((p.Yaw - to) % 360); return (float)(d > 180 ? 360 - d : d);
        }

        [Test]
        public void OnOpenGroundAGroupIsALooseHorseshoeAndNeverALine()
        {
            for (var n = 1; n <= 11; n++)
                for (uint seed = 1; seed <= 20; seed++)
                {
                    var set = Epilogue.Arrange(n, 180f, null, seed);
                    Assert.That(set.Count, Is.EqualTo(n));
                    Assert.That(Epilogue.Arrange(n, 180f, null, seed).Select(p => (p.X, p.Z, p.Yaw)), Is.EqualTo(set.Select(p => (p.X, p.Z, p.Yaw))), "the same picture each time");
                    if (n == 1) { Assert.That(Turn(set[0].Yaw, 180f), Is.InRange(10f, 45f), "alone, turned a little from the looker"); continue; }
                    // nobody's back is to the looker (who stands south, at 180°)
                    if (n > 2) Assert.That(set.Count(p => Turn(p.Yaw, 180f) > 125f), Is.LessThanOrEqualTo(n / 3), $"{n} people, seed {seed}");
                    if (n < 3) continue;
                    // depth across the best line through them
                    double mx = set.Average(p => p.X), mz = set.Average(p => p.Z), xx = set.Sum(p => (p.X - mx) * (p.X - mx)), zz = set.Sum(p => (p.Z - mz) * (p.Z - mz)), xz = set.Sum(p => (p.X - mx) * (p.Z - mz));
                    var least = (xx + zz) / 2 - Math.Sqrt((xx - zz) * (xx - zz) / 4 + xz * xz);
                    Assert.That(Math.Sqrt(least / n), Is.GreaterThan(0.25), $"{n} people, seed {seed}: a line");
                }
        }

        private static float Turn(float a, float b) { var d = Math.Abs((a - b) % 360); return d > 180 ? 360 - d : d; }

        [Test]
        public void NobodyStandsWhereNoShortWayLeads()
        {
            // (a bench before three planters, as beside the steps, and a wall with its end four metres off)
            const float r = Epilogue.Body;
            bool In(float x, float z, float x0, float z0, float x1, float z1) => x > x0 - r && x < x1 + r && z > z0 - r && z < z1 + r;
            bool Free(float x, float z) => !In(x, z, -1.5f, 1f, 1.5f, 1.4f) && !In(x, z, -1.9f, 1f, -1.5f, 3f) && !In(x, z, 1.5f, 1f, 1.9f, 3f) && !In(x, z, -1.9f, 3f, 1.9f, 3.4f)
                && !In(x, z, -4f, -2f, 4f, -1.8f);
            var near = Epilogue.Near(Free);
            Assert.That(Free(0f, 2.2f), Is.True, "free by itself");
            Assert.That(near(0f, 2.2f), Is.False, "shut in behind the bench");
            Assert.That(Free(0f, -2.6f), Is.True, "free by itself");
            Assert.That(near(0f, -2.6f), Is.False, "behind the wall, nine metres round for two and a half");
            Assert.That(near(0f, 0f), Is.True, "the spot");
            Assert.That(near(2.5f, 1.2f), Is.True, "beside the bench");
            Assert.That(near(0f, 1.2f), Is.False, "in the bench");
            // on the bench itself: they stand before it, on the wide ground and not in the gap behind, though that is as near
            bool Bench(float x, float z) => Free(x, z + 1.2f);
            var before = Epilogue.Near(Bench);
            Assert.That(before(0f, 0f), Is.False);
            Assert.That(before(0f, 1f), Is.False, "the gap");
            Assert.That(before(0f, -1.2f), Is.True, "before the bench");
            var set = Epilogue.Arrange(6, 180f, before, 5);
            Assert.That(set.Count, Is.EqualTo(6));
            foreach (var p in set) Assert.That(Bench(p.X, p.Z) && before(p.X, p.Z), Is.True, $"{p.X:0.00} {p.Z:0.00}");
            Assert.That(Epilogue.Near((_, _) => false)(0f, 0f), Is.False, "no ground at all");
        }

        [Test]
        public void PeopleAlreadyThereAreStoodClearOf()
        {
            var there = new List<(float, float)> { (0f, 0f), (0.9f, 0.4f) };
            foreach (var p in Epilogue.Arrange(6, 90f, null, 7, there))
                foreach (var (x, z) in there) Assert.That(Math.Sqrt((p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z)), Is.GreaterThanOrEqualTo(Epilogue.Apart - 1e-3));
            Assert.That(Epilogue.Arrange(4, 0f, (_, _) => false, 3), Is.Empty, "no ground, nobody (never inside a wall)");
        }

        // ---- the telling ------------------------------------------------------------------------------------------------------

        private sealed class Heard : LogicHost
        {
            public readonly List<(string Name, JToken Data)> Events = new();
            public override void Event(string name, JToken data) => Events.Add((name, data));
        }

        /// <summary>Opens the pages as the game does (a new conversation each turn) and gives what the page raised.</summary>
        private static (NodeView View, SlideOrder Picture, DialogueRunner Runner, Heard Host) Open(GameState g)
        {
            var host = new Heard();
            var r = new DialogueRunner(Tree, g, new QuestEngine(Registry.Quests, g, host));
            var slide = host.Events.Where(e => e.Name == "slide").Select(e => SlideOrder.From(e.Data)).SingleOrDefault();
            return (r.View(), slide, r, host);
        }

        private static GameState Over(string how)
        {
            var g = States.NewGame("shale", 0, 0);
            g.SetFlag(Epilogue.Ended, how);
            return g;
        }

        [Test]
        public void AStoryIsToldPageByPageToTheCredits([Values("plan", "unwritten", "concern", "opensky", "amendment")] string how)
        {
            var g = Over(how);
            Assert.That(Epilogue.Interrupted(g, Tree), Is.False, "not begun");
            var seen = new List<string>();
            for (var n = 0; n < 60; n++)
            {
                var next = Epilogue.Next(Tree, g);
                var (view, picture, runner, host) = Open(g);
                Assert.That(view, Is.Not.Null);
                Assert.That(view.Text, Is.Not.Empty);
                Assert.That(Epilogue.SlideOf(Tree.Nodes[next])?.Variant, Is.EqualTo(picture?.Variant), "the page the rules foresaw");
                if (picture == null)
                {
                    Assert.That(Epilogue.Finished(g), Is.True, "the last page");
                    Assert.That(Epilogue.Interrupted(g, Tree), Is.False);
                    runner.Choose(view.Options.Single().Id);
                    Assert.That(host.Events.Select(e => e.Name), Is.EqualTo(new[] { "credits" }));
                    Assert.That(seen.Count, Is.InRange(5, 27)); Assert.That(seen.Distinct().Count(), Is.EqualTo(seen.Count), "no page twice");
                    TestContext.WriteLine($"{how}: {seen.Count} pages");
                    return;
                }
                seen.Add(picture.Slide);
                Assert.That(Epilogue.Interrupted(g, Tree), Is.True, "broken off here it would go on");
                Assert.That(Epilogue.Finished(g), Is.False);
                runner.Choose(view.Options[0].Id);
                Assert.That(host.Events.Last().Name, Is.EqualTo("dialogue"), "the page is turned by opening the conversation again");
                Assert.That((string)host.Events.Last().Data["tree"], Is.EqualTo(Epilogue.Tree));
            }
            Assert.Fail("the pages never end: " + string.Join(", ", seen));
        }

        [Test]
        public void BrokenOffItGoesOnWithTheNextPageAndSkippingGoesToTheLast()
        {
            var g = Over("plan");
            var first = Open(g); first.Runner.Choose(first.View.Options[0].Id);
            var second = Open(g);
            // the game is closed on the second page, and loaded
            var back = SaveManager.Parse(SaveManager.Serialise(new SaveFile { Version = Migrations.CurrentVersion, Meta = new SaveMeta(), State = g })).State;
            Assert.That(Epilogue.Interrupted(back, Tree), Is.True);
            var third = Open(back);
            Assert.That(new[] { first.Picture.Slide, second.Picture.Slide }, Does.Not.Contain(third.Picture.Slide));
            var skip = third.View.Options.Single(o => o.Text.Contains("Skip"));
            third.Runner.Choose(skip.Id);
            var last = Open(back);
            Assert.That(last.Picture, Is.Null, "no picture to wait for"); Assert.That(Epilogue.Finished(back), Is.True);
        }

        [Test]
        public void AGameNotOverHasNoPagesToGoOnWith()
        {
            var g = States.NewGame("shale", 0, 0);
            Assert.That(Epilogue.Interrupted(g, Tree), Is.False); Assert.That(Epilogue.Finished(g), Is.False);
            Assert.That(Open(g).Picture, Is.Null, "opened too early it says so, with no picture");
        }

        // ---- the saves --------------------------------------------------------------------------------------------------------

        [Test]
        public void TheStorysOwnSaveIsKeptApartAndIsWhatAFinishedGameGoesBackTo()
        {
            var asked = new List<JObject>();
            void Walk(JToken t)
            {
                if (t is JObject o) { if ((string)o["event"] == "save") asked.Add((JObject)o["data"]); foreach (var p in o.Properties()) Walk(p.Value); }
                else if (t is JArray a) foreach (var e in a) Walk(e);
            }
            Walk(ContentFixture.Db().Table("dialogues"));
            Assert.That(asked.Count, Is.EqualTo(3));
            foreach (var a in asked) { Assert.That((string)a["slot"], Is.EqualTo(Epilogue.StepsSlot)); Assert.That((string)a["label"], Is.Not.Empty); }
            Assert.That(SaveManager.Slots, Does.Contain(Epilogue.StepsSlot));

            SaveMeta M(string slot, long at, bool over = false) => new() { Slot = slot, Timestamp = at, Finished = over };
            Assert.That(SaveManager.Latest(new[] { M("steps", 10), M("auto", 30, true), M("slot1", 5) }).Slot, Is.EqualTo("steps"));
            Assert.That(SaveManager.Latest(new[] { M("auto", 30, true), M("slot1", 40), M("steps", 10) }).Slot, Is.EqualTo("slot1"));
            Assert.That(SaveManager.Latest(new[] { M("auto", 30, true), M("quick", 40, true) }).Slot, Is.EqualTo("quick"), "only finished ones: the newest");
            Assert.That(SaveManager.Latest(new SaveMeta[0]), Is.Null);
        }

        // ---- the content's events ----------------------------------------------------------------------------------------------

        /// <summary>A file of the game's code (found up from the working directory, as <see cref="UiStringsTests"/> does).</summary>
        private static string Source(string file)
        {
            for (var d = new DirectoryInfo(Directory.GetCurrentDirectory()); d != null; d = d.Parent)
                foreach (var up in new[] { "Assets", "unity/Assets" })
                    if (File.Exists(Path.Combine(d.FullName, up, "SecondFace", file))) return File.ReadAllText(Path.Combine(d.FullName, up, "SecondFace", file));
            throw new FileNotFoundException(file);
        }

        [Test]
        public void EveryEventTheContentRaisesIsOneTheGameAnswers()
        {
            // read from the game's own code: Walkabout.OnEvent's cases, and what Bootstrap answers of what that passes on (Asked)
            var play = Source("Game/Play/Walkabout.cs");
            var from = play.IndexOf("private void OnEvent(", StringComparison.Ordinal);
            Assert.That(from, Is.GreaterThan(0));
            var answered = new HashSet<string>(Regex.Matches(play.Substring(from, play.IndexOf("default: Asked", from, StringComparison.Ordinal) - from), @"case ""(\w+)"":").Cast<Match>().Select(m => m.Groups[1].Value));
            answered.UnionWith(Regex.Matches(Source("Game/Bootstrap.cs"), @"name == ""(\w+)""").Cast<Match>().Select(m => m.Groups[1].Value));
            Assert.That(new[] { "goto", "dialogue", "slide", "photo", "credits", "save", "map" }, Is.SubsetOf(answered));
            var bad = new List<string>();
            void Walk(JToken t, string where)
            {
                if (t is JObject o)
                {
                    // (an effect raises an event; as a condition the same word asks whether one of the world's own events has happened)
                    if (o["event"]?.Type == JTokenType.String && !answered.Contains((string)o["event"]) && !(Registry.WorldEvents.ContainsKey((string)o["event"]) && where.EndsWith(":if"))) bad.Add($"{where}: {o["event"]}");
                    foreach (var p in o.Properties()) Walk(p.Value, p.Name is "if" or "not" or "all" or "any" or "armedIf" or "preventedIf" or "done" ? Trim(where) + ":if" : p.Name is "effects" or "onEnter" ? Trim(where) : where);
                }
                else if (t is JArray a) foreach (var e in a) Walk(e, where);
            }
            static string Trim(string w) => w.EndsWith(":if") ? w.Substring(0, w.Length - 3) : w;
            foreach (var name in ContentDb.Registries)
                if (ContentFixture.Db().Table(name) is JObject top) foreach (var p in top.Properties()) Walk(p.Value, name + "." + p.Name);
            Assert.That(bad, Is.Empty, string.Join("\n", bad.Distinct().Take(30)));
        }
    }
}
