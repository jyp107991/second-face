using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core.Quest;
using SecondFace.Core.State;

namespace SecondFace.Tests
{
    /// <summary>
    /// The pacing table (P13, `npm run pacing`): whole stories played by <see cref="StoryWalk"/>, and what each act holds. Two
    /// stories of each reference build, one of them by somebody who goes for a weapon every other time it is offered, must all
    /// reach the end: nobody's skills, luck or temper may leave the story with no way on. They keep the company a player can keep
    /// (one to three, by their presence), camp with it once a day, and so come to the companions' own stories too.
    /// </summary>
    public class PacingTests
    {
        [TearDown] public void Clean() => Jobs.Register(States.NewGame("shale", 1, 1));

        // how long things take somebody playing on a phone; estimates until the owner's own play replaces them (docs/BUILD_PLAN_V1.md §2)
        // (the walker's own steps are no guide: it goes back and forth and asks everybody everything until something moves)
        private const double WordsAMinute = 200, WordsAnAnswer = 45, SecondsAnAnswer = 5, MinutesAFight = 10, MinutesAPlace = 12, JourneysAQuest = 2.5, MinutesAJourney = 2.5, Upkeep = 1.12;
        /// <summary>What a player who takes a reasonable share of the roads' own work adds: half the ruins, thirty jobs, half the meetings.</summary>
        private const double Ruins = 26, MinutesARuin = 14, JobsDone = 30, MinutesAJob = 14, Meetings = 39, MinutesAMeeting = 4;

        /// <summary>Hours of a story: read, answered, fought, looked round and walked, with an eighth on top for packs, trade and the character page.</summary>
        private static (double Story, double All) Hours(StoryWalk.Tally t)
        {
            var story = (t.Words / WordsAMinute + t.Words / WordsAnAnswer * SecondsAnAnswer / 60 + t.Fights * MinutesAFight + t.Places * MinutesAPlace + t.Quests * JourneysAQuest * MinutesAJourney) * Upkeep / 60;
            return (story, story + (Ruins * MinutesARuin + JobsDone * MinutesAJob + Meetings * MinutesAMeeting) * Upkeep / 60);
        }

        private static int Middle(List<int> v) => v.OrderBy(x => x).ElementAt(v.Count / 2);

        /// <summary>The people a tester plays (docs/QA.md, pass two), each to the story's end: one no check is ever met by, one who walks
        /// away from everybody twice before listening, one who never has a coin, one who goes for a weapon, and all of it in one.</summary>
#if UNITY_5_3_OR_NEWER
        [Timeout(3600000)]   // (plays whole games or fights: past the editor's 180 s on a GitHub runner, 2026-12-28; no check rests on its time)
#endif
        [Test]
        public void NobodysTemperOrPurseLeavesTheStoryWithNoWayOn([Values("luckless", "curt", "penniless", "violent", "merciful", "worst")] string who, [Values(1, 2, 3)] int seed)
        {
            ContentFixture.Db();
            var builds = ContentFixture.Db().Table("builds")["reference"].OfType<JObject>().ToList();
            var all = who == "worst";
            var w = new StoryWalk(900 + seed * 7, builds[seed % builds.Count]) { Luckless = all || who == "luckless", Curt = all || who == "curt", Penniless = all || who == "penniless", Violent = who is "violent" or "merciful" or "worst", Merciful = who == "merciful" };
            w.Play(120000);
            string Open() => string.Join(", ", w.G.World.Quests.Where(q => q.Value.Status == "active").Select(q => $"{q.Key}.{q.Value.Stage}").Take(30));
            TestContext.Out.WriteLine($"{who}/{seed}: {(w.Finished ? "finished" : w.Stopped)} level {w.G.Pc.Sheet.Level} steps {w.Steps} stuck {w.Stuck}");
            Assert.That(w.Stuck, Is.Null, "a conversation with no way out");
            Assert.That(w.Finished, Is.True, $"{who}: {w.Stopped}; open: {Open()}");
        }

        /// <summary>A story once stood still on its last page: put off by the player, with no way back to it. The same story by the same
        /// player, gone on with first by each of the three ways there are. (With those three answers' effects taken out of the content all
        /// three cases stand still.)</summary>
        [Test]
        public void TheLastPagePutOffIsGoneOnWith([Values("plinth.register", "three.register", "vault.after.amend")] string way)
        {
            ContentFixture.Db();
            var builds = ContentFixture.Db().Table("builds")["reference"].OfType<JObject>().ToList();
            // (whether a walk comes to that page at all hangs on a hundred answers before it: the first of these players who does)
            StoryWalk w = null; var left = "";
            foreach (var seed in new[] { 904, 908, 910, 917, 918, 922 })
            {
                w = new StoryWalk(seed, builds[1 % builds.Count]) { Curt = true };
                foreach (var o in new[] { "st.wear", "v.amend", "v.do.amend", "e.up", "e.wait", way }) w.Insists[o] = 1;
                foreach (var o in new[] { "plinth.register", "three.register", "vault.after.amend" }) if (o != way) w.Shuns.Add(o);
                if (way == "vault.after.amend") w.Insists["vault.door.down"] = 1000;   // (down the stair whenever the door stands open: the way there)
                w.Play(120000);
                left = string.Join(", ", w.Insists.Where(o => o.Value > 0 && o.Key != "vault.door.down").Select(o => o.Key));
                TestContext.Out.WriteLine($"{way}/{seed}: {(w.Finished ? "finished" : w.Stopped)} steps {w.Steps} not come to: {left}");
                if (left == "" || !w.Finished) break;
            }
            Assert.That(left, Is.Empty, "the walk never came to the page, or never left it open, or never went on with it");
            Assert.That(w.Stuck, Is.Null, "a conversation with no way out");
            Assert.That(w.Finished, Is.True, $"{way}: {w.Stopped}");
            Assert.That(w.G.Flags.ContainsKey("a3_climax_done"), Is.True);
        }

#if UNITY_5_3_OR_NEWER
        [Timeout(3600000)]   // (plays whole games or fights: past the editor's 180 s on a GitHub runner, 2026-12-28; no check rests on its time)
#endif
        [Test]
        public void TheStoryPlaysToItsEnd()
        {
            ContentFixture.Db();
            var builds = ContentFixture.Db().Table("builds")["reference"].OfType<JObject>().ToList();
            var n = int.TryParse(Environment.GetEnvironmentVariable("PACE_RUNS"), out var k) ? k : builds.Count * 2;
            var text = new StringBuilder(); var stopped = new List<string>(); var levels = new List<int>(); var hours = new List<(double Story, double All)>(); var arrived = new Dictionary<string, List<int>>(); var company = SecondFace.Core.Content.Registry.Quests.Keys.Where(q => q.StartsWith("q_comp_")).ToDictionary(q => q, q => new List<string>());
            for (var i = 0; i < n; i++)
            {
                if (Environment.GetEnvironmentVariable("PACE_ONLY") is string only && only != "" && !only.Split(',').Contains((i + 1).ToString())) continue;
                var clock = Stopwatch.StartNew();
                var w = new StoryWalk(i + 1, builds[i % builds.Count]) { Violent = Environment.GetEnvironmentVariable("PACE_VIOLENT") == "1" || i % 16 >= 8, Keeps = Environment.GetEnvironmentVariable("PACE_ALONE") != "1" };
                string error = null;
                try { w.Play(int.TryParse(Environment.GetEnvironmentVariable("PACE_STEPS"), out var most) ? most : 120000); } catch (Exception e) { error = e.GetType().Name + ": " + e.Message.Split('\n')[0] + " @ " + e.StackTrace?.Split('\n').FirstOrDefault(l => l.Contains("SecondFace"))?.Trim(); }
                text.AppendLine($"{builds[i % builds.Count]["id"]}/{i + 1}: {(w.Finished ? "finished" : w.Stopped ?? "stopped")} level {w.G.Pc.Sheet.Level} xp {w.G.Pc.Sheet.Xp} steps {w.Steps} {clock.Elapsed.TotalSeconds:0.0} s{(w.Stuck != null ? " STUCK " + w.Stuck : "")}{(error != null ? " ERROR " + error : "")}");
                void Row(string name, StoryWalk.Tally t) => text.AppendLine($"   {name,-5} lvl {t.Level,2} | places {t.Places,3} quests {t.Quests,3} talks {t.Talks,4} words {t.Words,7} fights {t.Fights,3} ({t.Foes}) | xp {string.Join(", ", t.Xp.Select(x => $"{x.Key} {x.Value:0}"))}");
                if (w.Finished) { levels.Add(w.G.Pc.Sheet.Level); hours.Add(Hours(w.Now)); } else stopped.Add($"{builds[i % builds.Count]["id"]}/{i + 1}");
                foreach (var a in w.Arrived) (arrived.TryGetValue(a.Key, out var at) ? at : arrived[a.Key] = new List<int>()).Add(a.Value);
                foreach (var c in company) c.Value.Add(w.G.World.Quests.TryGetValue(c.Key, out var own) ? own.Status == "active" ? "open" : own.Stage : "-");
                foreach (var a in w.By) Row(a.Key, a.Value);
                Row("now", w.Now);
                text.AppendLine("   walked to untold: " + string.Join(", ", w.Walked) + " | never seen: " + string.Join(", ", SecondFace.Core.Content.Registry.Maps.Keys.Where(m => !m.StartsWith("ruin_") && !w.G.Flags.ContainsKey("visited_" + m))));
                text.AppendLine("   main quests not closed: " + string.Join(", ", SecondFace.Core.Content.Registry.Quests.Values.Where(q => q.Critical == true && !(w.G.World.Quests.TryGetValue(q.Id, out var st) && st.Status != "active")).Select(q => q.Id + (w.G.World.Quests.TryGetValue(q.Id, out var st2) ? "." + st2.Stage : " (never begun)"))));
                if (!w.Finished) text.AppendLine("   open: " + string.Join(", ", w.G.World.Quests.Where(q => q.Value.Status == "active").Select(q => $"{q.Key}.{q.Value.Stage}").Take(30)));
                if (Environment.GetEnvironmentVariable("PACE_WHY") != null) text.AppendLine("   flags: " + string.Join(" ", w.G.Flags.Select(x => x.Key + (x.Value is bool ? "" : "=" + x.Value))) + "\n   has: " + string.Join(" ", w.G.Pc.Inventory.Items.Select(i => i.Def)) + "\n   fallen: " + string.Join(" ", w.G.Npcs.Where(x => x.Value.Dead == true).Select(x => x.Key)) + "\n   last: " + string.Join(" ", w.LastRound) + "\n   said: " + string.Join(" ", w.G.World.Seen.Keys));
            }
            // (a companion's own story asks for company chosen, kept and gone somewhere with: sixteen stories left to chance began one of them twice and ended it in none, 2026-12-28.
            // That it can be come to the end of is what is asked: as many stories again are played, one at a time, while there is one nobody has ended)
            bool Unended(List<string> own) => own.All(x => x is "-" or "open");
            var alone = Environment.GetEnvironmentVariable("PACE_ALONE") == "1" || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("PACE_ONLY"));
            for (var i = n; i < n * 2 && n >= builds.Count * 2 && !alone && company.Values.Any(Unended); i++)
            {
                var w = new StoryWalk(i + 1, builds[i % builds.Count]) { Violent = i % 16 >= 8, Keeps = true };
                w.Play(120000);
                if (!w.Finished) stopped.Add($"{builds[i % builds.Count]["id"]}/{i + 1}");
                foreach (var c in company) c.Value.Add(w.G.World.Quests.TryGetValue(c.Key, out var own) ? own.Status == "active" ? "open" : own.Stage : "-");
            }
            text.AppendLine("\nlevel at which each place is first come to (least, middle, most):");
            foreach (var a in arrived.OrderBy(a => Middle(a.Value)).ThenBy(a => a.Key)) text.AppendLine($"  {a.Key,-22} {a.Value.Min(),3} {Middle(a.Value),3} {a.Value.Max(),3}   ({a.Value.Count})");
            text.AppendLine("\nthe companions' own stories, story by story (-: never begun):");
            foreach (var c in company) text.AppendLine($"  {c.Key,-16} {string.Join(" ", c.Value)}");
            if (hours.Count > 0)
            {
                hours.Sort(); var h = hours[hours.Count / 2];
                text.AppendLine($"\nhours (estimated): the story and what it leads to {hours[0].Story:0}-{hours[^1].Story:0}, middle {h.Story:0}; with half the ruins, thirty jobs and half the meetings {hours[0].All:0}-{hours[^1].All:0}, middle {h.All:0}");
                text.AppendLine($"   reckoned at {WordsAMinute} words a minute, {SecondsAnAnswer} s an answer (one to {WordsAnAnswer} words), {MinutesAFight} min a fight, {MinutesAPlace} min to look round a place, {JourneysAQuest} journeys a quest of {MinutesAJourney} min, {MinutesARuin} min a ruin, {MinutesAJob} min a job, {MinutesAMeeting} min a meeting, {Upkeep - 1:0%} for packs, trade and the character page");
            }
            TestContext.Out.WriteLine(text.ToString());
            if (Environment.GetEnvironmentVariable("PACE_REPORT") is string to && to != "") File.WriteAllText(to, text.ToString());
            Assert.That(stopped, Is.Empty, "stories that never reach their end\n" + text);
            if (n >= builds.Count * 2 && Environment.GetEnvironmentVariable("PACE_ALONE") != "1" && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("PACE_ONLY")))
                Assert.That(company.Where(c => Unended(c.Value)).Select(c => c.Key), Is.Empty, "a companion's own story that no story here came to the end of\n" + text);
            levels.Sort();
            Assert.That(levels[levels.Count / 2], Is.InRange(22, 28), "the level at the end without the roads' own work (jobs, ruins): §3.6 asks 26-30 with it");
        }
    }
}
