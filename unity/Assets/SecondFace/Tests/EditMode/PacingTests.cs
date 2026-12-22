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
    /// reach the end: nobody's skills, luck or temper may leave the story with no way on.
    /// </summary>
    public class PacingTests
    {
        [TearDown] public void Clean() => Jobs.Register(States.NewGame("shale", 1, 1));

        [Test]
        public void TheStoryPlaysToItsEnd()
        {
            ContentFixture.Db();
            var builds = ContentFixture.Db().Table("builds")["reference"].OfType<JObject>().ToList();
            var n = int.TryParse(Environment.GetEnvironmentVariable("PACE_RUNS"), out var k) ? k : builds.Count * 2;
            var text = new StringBuilder(); var stopped = new List<string>(); var levels = new List<int>();
            for (var i = 0; i < n; i++)
            {
                if (Environment.GetEnvironmentVariable("PACE_ONLY") is string only && only != "" && !only.Split(',').Contains((i + 1).ToString())) continue;
                var clock = Stopwatch.StartNew();
                var w = new StoryWalk(i + 1, builds[i % builds.Count]) { Violent = Environment.GetEnvironmentVariable("PACE_VIOLENT") == "1" || i % 16 >= 8 };
                string error = null;
                try { w.Play(int.TryParse(Environment.GetEnvironmentVariable("PACE_STEPS"), out var most) ? most : 120000); } catch (Exception e) { error = e.GetType().Name + ": " + e.Message.Split('\n')[0] + " @ " + e.StackTrace?.Split('\n').FirstOrDefault(l => l.Contains("SecondFace"))?.Trim(); }
                text.AppendLine($"{builds[i % builds.Count]["id"]}/{i + 1}: {(w.Finished ? "finished" : w.Stopped ?? "stopped")} level {w.G.Pc.Sheet.Level} xp {w.G.Pc.Sheet.Xp} steps {w.Steps} {clock.Elapsed.TotalSeconds:0.0} s{(w.Stuck != null ? " STUCK " + w.Stuck : "")}{(error != null ? " ERROR " + error : "")}");
                void Row(string name, StoryWalk.Tally t) => text.AppendLine($"   {name,-5} lvl {t.Level,2} | places {t.Places,3} quests {t.Quests,3} talks {t.Talks,4} words {t.Words,7} fights {t.Fights,3} ({t.Foes}) | xp {string.Join(", ", t.Xp.Select(x => $"{x.Key} {x.Value:0}"))}");
                if (w.Finished) levels.Add(w.G.Pc.Sheet.Level); else stopped.Add($"{builds[i % builds.Count]["id"]}/{i + 1}");
                foreach (var a in w.By) Row(a.Key, a.Value);
                Row("now", w.Now);
                text.AppendLine("   walked to untold: " + string.Join(", ", w.Walked) + " | never seen: " + string.Join(", ", SecondFace.Core.Content.Registry.Maps.Keys.Where(m => !m.StartsWith("ruin_") && !w.G.Flags.ContainsKey("visited_" + m))));
                text.AppendLine("   main quests not closed: " + string.Join(", ", SecondFace.Core.Content.Registry.Quests.Values.Where(q => q.Critical == true && !(w.G.World.Quests.TryGetValue(q.Id, out var st) && st.Status != "active")).Select(q => q.Id + (w.G.World.Quests.TryGetValue(q.Id, out var st2) ? "." + st2.Stage : " (never begun)"))));
                if (!w.Finished) text.AppendLine("   open: " + string.Join(", ", w.G.World.Quests.Where(q => q.Value.Status == "active").Select(q => $"{q.Key}.{q.Value.Stage}").Take(30)));
                if (Environment.GetEnvironmentVariable("PACE_WHY") != null) text.AppendLine("   flags: " + string.Join(" ", w.G.Flags.Select(x => x.Key + (x.Value is bool ? "" : "=" + x.Value))) + "\n   has: " + string.Join(" ", w.G.Pc.Inventory.Items.Select(i => i.Def)) + "\n   fallen: " + string.Join(" ", w.G.Npcs.Where(x => x.Value.Dead == true).Select(x => x.Key)) + "\n   last: " + string.Join(" ", w.LastRound) + "\n   said: " + string.Join(" ", w.G.World.Seen.Keys));
            }
            TestContext.Out.WriteLine(text.ToString());
            if (Environment.GetEnvironmentVariable("PACE_REPORT") is string to && to != "") File.WriteAllText(to, text.ToString());
            Assert.That(stopped, Is.Empty, "stories that never reach their end\n" + text);
            levels.Sort();
            Assert.That(levels[levels.Count / 2], Is.InRange(22, 28), "the level at the end without the roads' own work (jobs, ruins): §3.6 asks 26-30 with it");
        }
    }
}
