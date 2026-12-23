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
