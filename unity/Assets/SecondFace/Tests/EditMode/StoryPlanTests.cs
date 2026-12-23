using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Npc;
using SecondFace.Core.State;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>The story the game itself plays (PlayMode StoryPlayTests): it still goes as it was written down, by the game's own ways
    /// between the maps, and the game's rules it leans on hold.</summary>
    public class StoryPlanTests
    {
        private static string World(string file) => Path.Combine(ContentFixture.ContentDir(), "..", "world", file);
        private static WorldLayout Layout() => WorldLayout.Read(File.ReadAllText(World("places.json")), File.ReadAllText(World("roads.json")));
        private static string PlanPath(int story) => Path.Combine(ContentFixture.ContentDir(), "..", "..", "..", StoryPlan.PathOf(story));

        [TestCase(1), TestCase(2)]
        public void TheStoryStillGoesAsPlanned(int story)
        {
            ContentFixture.Db();
            var plan = StoryPlan.Read(File.ReadAllText(PlanPath(story))); var world = Layout();
            var walk = plan.Morning(world); var not = new List<string>(); var at = new Dictionary<int, GameState>();
            for (var n = 0; n < plan.Deeds.Count; n++)
            {
                if (plan.Stretches.Any(s => s.From == n)) at[n] = StoryPlan.Copy(walk.G);
                if (!walk.Make(plan.Deeds[n])) not.Add($"{n} {plan.Deeds[n]}");
            }
            var again = "made again by StoryPlanTests.Made (it is run by its name)";
            Assert.That(walk.Finished, Is.True, $"the planned story no longer comes to its end; cannot be done: {string.Join(", ", not.Take(12))}. If the content has moved on, the plan is {again}");
            Assert.That(not, Is.Empty, $"deeds of the planned story that cannot be done; the plan is {again}");
            Assert.That(walk.Broken, Is.Empty, "conversations with no way out");
            Assert.That(plan.Closes.Except(StoryPlan.Closed(walk.G)), Is.Empty, $"quests the planned story closed and closes no more; the plan is {again}");
            // each stretch, taken up from the state it begins at, comes to the same end
            Assert.That(plan.Stretches.Select(s => s.From), Is.Ordered.Ascending.And.All.LessThan(plan.Deeds.Count));
            foreach (var s in plan.Stretches.Skip(plan.Stretches.Count - 2))
            {
                var w = plan.At(world, at[s.From]);
                for (var n = s.From; n < plan.Deeds.Count; n++) w.Make(plan.Deeds[n]);
                Assert.That(w.Finished, Is.True, $"stretch {s.Name} taken up again comes to the end");
            }
        }

        /// <summary>The play tests wait for whoever is asleep and walk for hours, so the clock is never where it was when the story was written
        /// down: each stretch goes all the same, with those waits and with others put in anywhere.</summary>
        [TestCase(1), TestCase(2)]
        public void EveryStretchGoesWhateverTheHour(int story)
        {
            ContentFixture.Db();
            var plan = StoryPlan.Read(File.ReadAllText(PlanPath(story))); var world = Layout(); var not = new List<string>();
            foreach (var b in plan.Deeds) if (b.Kind != Beat.Wait && b.Minutes < 0 && StoryWalk.Hours(b).Count > 0) not.Add($"{b} hangs on the hour and says none (StoryPlan.Clocked)");
            for (var seed = 0; seed < 3; seed++)
                for (var s = 0; s < plan.Stretches.Count; s++)
                {
                    var r = new Random(seed); var w = plan.Until(plan.Stretches[s].From, world); var to = s + 1 < plan.Stretches.Count ? plan.Stretches[s + 1].From : plan.Deeds.Count;
                    void Wait(double minutes) { if (minutes is > 0 and < 1440) w.Do(new Beat { Kind = Beat.Wait, Minutes = minutes }); }
                    for (var n = plan.Stretches[s].From; n < to && !w.Finished; n++)
                    {
                        var b = plan.Deeds[n];
                        if (seed > 0 && r.Next(3) == 0) Wait(r.Next(20, 420));
                        if (b.Map != null && b.Kind is not (Beat.Party or Beat.Camp or Beat.Join or Beat.Read or Beat.Go)) w.To(b.Map);
                        Wait(w.Off(b)); Wait(w.Up(b)); Wait(w.Due(b));
                        if (!w.Finished && !w.Do(b)) not.Add($"clock {seed}, {n} {b}");
                    }
                    if (to == plan.Deeds.Count && !w.Finished) not.Add($"clock {seed}: no end");
                }
            Assert.That(not, Is.Empty);
        }

        /// <summary>Whoever a story has a word with at an hour they sleep or are away at says the same once they are up: a word that is only to be
        /// had while they sleep is a fault of the content's (the play tests report it as one).</summary>
        [TestCase(1), TestCase(2)]
        public void WhoeverSleepsSaysTheSameOnceTheyAreUp(int story)
        {
            ContentFixture.Db();
            var plan = StoryPlan.Read(File.ReadAllText(PlanPath(story))); var world = Layout(); var w = plan.Morning(world); var not = new List<string>(); var words = 0;
            for (var n = 0; n < plan.Deeds.Count && !w.Finished; n++)
            {
                var b = plan.Deeds[n];
                if (b.Kind == Beat.Talk && b.Map != null && w.To(b.Map))
                {
                    words++; if (w.Off(b) is > 0 and var off) w.Do(new Beat { Kind = Beat.Wait, Minutes = off });
                    if (w.Up(b) is > 0 and var up && (up >= 1440 || !plan.Later(world, w.G, b, up))) not.Add($"{n} {b} at {w.G.Minutes / 60 % 24:0.0}, up in {up / 60:0.0} h");
                }
                w.Make(b);
            }
            Assert.That(words, Is.GreaterThan(40)); Assert.That(not, Is.Empty);
        }

        /// <summary>The camp of enemies some of the play tests load a game among: there in one of the plans, whichever way they were made, with some
        /// of its people up at night and more by day.</summary>
        [Test]
        public void ACampOfEnemiesIsThereByNightAndByDay()
        {
            ContentFixture.Db();
            var plans = new[] { 1, 2 }.Select(s => StoryPlan.Read(File.ReadAllText(PlanPath(s)))).ToList(); var world = Layout();
            var night = StoryWalk.AmongEnemies(plans, world); var day = StoryWalk.AmongEnemies(plans, world, 12);
            Assert.That(night, Is.Not.Null, "no plan has it");
            Assert.That(night.G.Minutes % 1440, Is.EqualTo(90)); Assert.That(day.G.Minutes % 1440, Is.EqualTo(720));
            int up = night.Enemies().Count(night.Awake), about = day.Enemies().Count(day.Awake);
            Assert.That(up, Is.InRange(2, night.Enemies().Count - 1), "a watch, and the rest asleep"); Assert.That(about, Is.GreaterThan(up));
        }

        /// <summary>Somebody the day brings at an hour of the clock, once the player is in the place, is waited for.</summary>
        [Test]
        public void WhoeverTheDayBringsIsWaitedFor()
        {
            ContentFixture.Db();
            var plan = StoryPlan.Read(File.ReadAllText(PlanPath(1))); var world = Layout();
            var n = plan.Deeds.FindIndex(b => b.Kind == Beat.Talk && b.Id == "npc_ds_05"); var met = plan.Deeds.FindIndex(b => b.Kind == Beat.Talk && b.Id == "npc_ds_01");
            Assert.That(met, Is.InRange(0, n - 1));
            var w = plan.Until(met + 1, world);
            Assert.That(w.To(plan.Deeds[n].Map) && !w.Do(plan.Deeds[n]), Is.True, "not there yet");
            var due = w.Due(plan.Deeds[n]);
            Assert.That(due, Is.InRange(1, 1441));
            w.Do(new Beat { Kind = Beat.Wait, Minutes = due });
            Assert.That(w.Due(plan.Deeds[n]), Is.Zero);
            Assert.That(w.Do(plan.Deeds[n]), Is.True, "and there now");
        }

        /// <summary>Somebody who stops the player on a road is met in the story too, where the game's dice had it so, and the word with them is told as
        /// part of the way (it was counted with the deed before, and the play said of it that nothing should have opened).</summary>
        [Test]
        public void AWordOnTheRoadIsPartOfTheWay()
        {
            ContentFixture.Db();
            var plan = StoryPlan.Read(File.ReadAllText(PlanPath(1))); var world = Layout(); var from = plan.Stretches[1].From; var w = plan.Until(from, world);
            for (var n = from; n < plan.Deeds.Count; n++)
            {
                var b = plan.Deeds[n];
                for (var k = 0; k < 24 && b.Map != null && b.Kind is not (Beat.Party or Beat.Read or Beat.Go) && Here.Map(w.G) != b.Map && w.Toward(b.Map) is { } hop; k++)
                {
                    if (hop.Exit == null && Here.Map(w.G) != "cistern9")
                        for (var seed = 1u; seed < 40; seed++)
                        {
                            var g = StoryPlan.Copy(w.G); StoryWalk.Lighten(g); var probe = plan.At(world, StoryPlan.Copy(g));
                            if (Journey.Go(probe.G, Registry.WorldMap, hop.Place, probe.Road(hop), new SecondFace.Core.Rng(seed), probe.Q).Stop is not { Dialogue: { } tree } stop) continue;
                            var met = plan.At(world, g); met.Mirror = true; met.Do(new Beat { Kind = Beat.Wait, Minutes = 0 });
                            var mark = met.Mark; met.Heard = new List<Beat> { new() { Kind = Beat.Talk, Map = stop.Map, Tree = tree } };
                            met.Go(hop, seed);
                            Assert.That(met.Since(mark).Select(x => x.Tree), Has.Member(tree), $"{hop.Place}, dice {seed}: the word on the road");
                            Assert.That(Here.Map(met.G), Is.EqualTo(hop.Map), "and on, to where the way led");
                            Assert.That(met.Unheard, Is.Empty);
                            return;
                        }
                    w.Go(hop);
                }
                w.Make(b);
            }
            Assert.Fail("nobody on any road of the story");
        }

        /// <summary>What the story written down has and nobody would say at this hour either is not laid to the sleep of the one it is said to.</summary>
        [Test]
        public void SleepIsBlamedForWhatItKeepsAlone()
        {
            ContentFixture.Db();
            var plan = StoryPlan.Read(File.ReadAllText(PlanPath(1))); var world = Layout();
            var n = plan.Deeds.FindIndex(b => b.Kind == Beat.Talk && b.Id == "npc_ar_04"); var deed = plan.Deeds[n];
            var w = plan.Until(n, world); Assert.That(w.To(deed.Map), Is.True);
            w.G.Minutes = Math.Floor(w.G.Minutes / 1440 + 1) * 1440 + 300;
            var up = w.Up(deed); Assert.That(up, Is.InRange(1, 1439), "asleep at five");
            Assert.That(plan.Later(world, w.G, deed, up), Is.True);
            var more = new Beat { Kind = deed.Kind, Map = deed.Map, Id = deed.Id, Tree = deed.Tree, Minutes = deed.Minutes, Said = deed.Said.Append("an answer nobody gives").ToList() };
            Assert.That(plan.Later(world, w.G, more, up), Is.True, "with an answer that is not to be had at any hour");
        }

        /// <summary>Writes a plan again (SF_STORY_PLAN: 1, or 2, which need not close what the first does), of the run SF_STORY_RUN (1 to 16),
        /// in <see cref="StoryPlan.PathOf"/>; several minutes. Its stretches have about as many ways to go each.</summary>
        [Test, Explicit("writes the plan the play tests play")]
        public void Made()
        {
            var story = int.Parse(Environment.GetEnvironmentVariable("SF_STORY_PLAN") ?? "1");
            var run = int.Parse(Environment.GetEnvironmentVariable("SF_STORY_RUN") ?? (story == 1 ? "1" : "5"));
            var builds = ContentFixture.Db().Table("builds")["reference"].OfType<JObject>().ToList(); var world = Layout();
            var plan = StoryPlan.Make(run, builds[(run - 1) % builds.Count], world, Console.WriteLine, story == 1 ? null : StoryPlan.Read(File.ReadAllText(PlanPath(1))).Closes);
            Assert.That(plan, Is.Not.Null, "a story that comes to its end when it is cut down");
            for (var n = plan.Deeds.Count + 1; n > plan.Deeds.Count;) { n = plan.Deeds.Count; plan.Cut(world, Console.WriteLine); }   // (as far as it goes)
            plan.Divide(story == 1 ? 6 : 4, world);
            File.WriteAllText(PlanPath(story), plan.Write());
        }

        [Test]
        public void SomebodyWhoFallsIsDeadByTheirNameAndByTheirPosts()
        {
            var g = States.NewGame("shale", 0, 0);
            Deaths.Fell(g, "npc_a", "post_b");
            Assert.That(Deaths.Is(g, "npc_a") && Deaths.Is(g, "post_b"), Is.True);
            Deaths.Fell(g, "npc_c", null, "map_d");
            Assert.That(g.Npcs.Keys, Is.EquivalentTo(new[] { "npc_a", "post_b", "npc_c", "map_d/npc_c" }));
            Assert.That(Logic("post_b", g) && Logic("npc_a", g) && Logic("map_d/npc_c", g) && !Logic("npc_d", g), Is.True, "what the conditions read");
        }
        private static bool Logic(string who, GameState g) => Core.World.Logic.Test(new JObject { ["dead"] = who }, g);

        /// <summary>A death is asked for by a person's name or by the name of a post somebody stands at: anything else would never be so.</summary>
        [Test]
        public void EveryDeathTheContentAsksForIsSomebodys()
        {
            var db = ContentFixture.Db();
            var who = new HashSet<string>(Registry.Npcs.Keys);
            foreach (var m in Registry.Maps.Values) foreach (var p in m.Npcs ?? new List<Core.Scene.NpcPlacement>()) { who.Add(p.Id ?? p.Def); who.Add(m.Id + "/" + (p.Id ?? p.Def)); }
            // (a post one of three has and the other two have not: asked for by the pattern, and never so)
            var asked = new HashSet<string>(); var met = new HashSet<string> { "npc_sg_01_mast" };
            // (a job's twists are told by words that are not conditions)
            foreach (var name in ContentDb.Registries.Where(n => n != "jobs"))
                foreach (var o in JToken.Parse(File.ReadAllText(Path.Combine(ContentFixture.ContentDir(), name + ".json"))).SelectTokens("$..*").OfType<JObject>())
                {
                    foreach (var how in new[] { "dead", "out" }) if (o[how] is JValue { Type: JTokenType.String } d) asked.Add((string)d);
                    // (those met on the road stand at posts of the encounter's own)
                    if (o["def"] is JValue { Type: JTokenType.String } def && Registry.Npcs.ContainsKey((string)def) && o["id"] is JValue { Type: JTokenType.String } id) met.Add((string)id);
                }
            Assert.That(asked.Count, Is.GreaterThan(50), "deaths asked for");
            Assert.That(asked.Except(who).Except(met).OrderBy(x => x), Is.Empty, "deaths of nobody");
        }
    }
}
