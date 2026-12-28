using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core;
using SecondFace.Core.Combat;
using SecondFace.Core.Content;
using SecondFace.Core.Scene;
using SecondFace.Core.Stats;

namespace SecondFace.Tests
{
    public partial class FightsTests
    {
        /// <summary>How somebody with Overclock uses it: as the rules' own judgement has it (<see cref="Sensible"/>: for an attack the turn would
        /// not have had, weighed against the chance of an episode), at the start of every turn it can be, of every turn in which it brings no chance of
        /// an episode (<see cref="Careful"/>), or not at all.</summary>
        private enum Habit { Sensible, Careful, Always, Never }

        /// <summary>The player's body through a day: the implants in it, how they are used, and the Drift it carries from one fight to the next.</summary>
        private sealed class Body
        {
            public List<string> Chrome = new(); public Habit Habit; public double? Drift;
            /// <summary>Drift that costs nothing (to know what its price is): used and counted, never thrown for.</summary>
            public bool Free;
            public int Turns, Uses, Overclocks, Overclocked, Episodes; private bool _heart; private int _lines;

            public void Turn(Battle b, BattleUnit u)
            {
                if (Free) u.C.Sheet.Drift = 0;
                if (_heart) u.C.Used.Add(Wired.SecondHeart);
                Count(b);
                if (!u.InFight) return;
                Turns++;
                if (Habit == Habit.Never) u.C.Used.Add(Wired.ThisTurn + "overclock");
                if (Habit is Habit.Always or Habit.Careful && b.EnemiesOf(u).Any(f => !f.Surrendered) && b.PlanBionic(u, "overclock") is { Ok: true } p && (Habit == Habit.Always || p.Episode <= 0)) b.UseBionic(u, "overclock");
                if (Habit == Habit.Careful) u.C.Used.Add(Wired.ThisTurn + "overclock");
            }

            private void Count(Battle b)
            {
                if (_lines > b.Log.Count) _lines = 0;
                for (; _lines < b.Log.Count; _lines++) if (b.Log[_lines] is "You's hands begin to shake." or "You locks up." or "You's implants cut out.") Episodes++;
            }

            public void Over(BattleUnit u, Battle b)
            {
                Count(b); _lines = 0;
                Drift = u.C.Sheet.Drift; _heart |= u.C.Used.Contains(Wired.SecondHeart);
                foreach (var v in Bionics.All) { var n = Wired.TimesUsed(u.C, v); Uses += n; if (v.Id == "overclock" && n > 0) { Overclocks += n; Overclocked++; } }
            }
        }

        private sealed class DayRow { public string Name; public int Fights, Won, Third, ThirdWon; public double Cost, Rounds, Drift, Top; public int Days; public Body Sum = new(); }

        /// <summary>Days of three fights of one part of the story, Drift carried from each to the next (and nothing else: they mend between).</summary>
        private static DayRow Day(string name, string difficulty, string act, Func<Body> body, int days, List<JObject> builds, Dictionary<string, List<EconomyTests.Kit>> kits, List<Group> fights)
        {
            var row = new DayRow { Name = name }; var there = fights.Where(g => g.Act == act).ToList();
            for (var d = 0; d < days; d++)
                foreach (var b in builds)
                {
                    var one = body(); var id = (string)b["id"]; var pick = new Rng((uint)(7919 * (d + 1) + 31 * builds.IndexOf(b) + 5));
                    for (var i = 0; i < 3; i++)
                    {
                        var g = there[(int)(pick.Next() * there.Count)]; var kit = kits[id].FirstOrDefault(k => k.Map == g.Map && k.Act == g.Act) ?? kits[id].Last(k => k.Act == g.Act);
                        var r = Play(g, b, kit, d * 3 + i + 100 * builds.IndexOf(b), difficulty, one);
                        row.Fights++; if (r.Won) row.Won++; row.Cost += r.Cost; row.Rounds += r.Rounds;
                        if (i == 2) { row.Third++; if (r.Won) row.ThirdWon++; }
                    }
                    row.Days++; row.Drift += one.Drift ?? 0; row.Top = Math.Max(row.Top, one.Drift ?? 0);
                    row.Sum.Turns += one.Turns; row.Sum.Uses += one.Uses; row.Sum.Overclocks += one.Overclocks; row.Sum.Overclocked += one.Overclocked; row.Sum.Episodes += one.Episodes;
                }
            return row;
        }

        private static string Line(DayRow r) => $"  {r.Name,-34}{r.Won / (double)r.Fights,6:0%}{r.ThirdWon / (double)r.Third,8:0%}{r.Cost / r.Fights,7:0%}{r.Rounds / r.Fights,8:0.0}{r.Drift / r.Days,8:0}{r.Top,6:0}"
            + $"{r.Sum.Uses / (double)r.Days,8:0.0}{r.Sum.Overclocks / (double)Math.Max(1, r.Sum.Turns),9:0%}{r.Sum.Overclocked / (double)r.Fights,8:0%}{r.Sum.Episodes / (double)r.Days,10:0.00}";
        private static readonly string Head = $"  {"",-34}{"won",6}{"the 3rd",8}{"cost",7}{"rounds",8}{"Drift",8}{"most",6}{"uses",8}{"overcl.",9}{"in",8}{"episodes",10}   (Drift at the day's end; uses and episodes a day; overclock by turns, and the fights it is used in)";

        /// <summary>What the implants are worth over a day of three fights, and what Drift takes back (`FIGHT_DAYS` for each of the eight players): an
        /// implant helps, three do not make the late fights a walk, and to press Overclock every turn is not the best way to use it.</summary>
#if UNITY_5_3_OR_NEWER
        [Timeout(3600000)]   // (plays whole games or fights: past the editor's 180 s on a GitHub runner, 2026-12-28; no check rests on its time)
#endif
        [Test, Category("Heavy")]
        public void ADayOfThreeFightsWithImplants()
        {
            var days = int.TryParse(Environment.GetEnvironmentVariable("FIGHT_DAYS"), out var n) ? n : 1; var clock = Stopwatch.StartNew();
            ContentFixture.Db(); Arena.Kit();
            var builds = ContentFixture.Db().Table("builds")["reference"].OfType<JObject>().ToList();
            var kits = builds.ToDictionary(b => (string)b["id"], b => EconomyTests.Kits((string)b["id"], 1)); var fights = Fights();
            var only = Environment.GetEnvironmentVariable("FIGHT_BODIES")?.Split(','); var acts = Environment.GetEnvironmentVariable("FIGHT_ACTS")?.Split(',') ?? new[] { "Mid Act 2", "End Act 2", "Act 3" };
            var difficulty = (Environment.GetEnvironmentVariable("FIGHT_DIFFICULTY") ?? "normal").Split(',')[0]; var text = new StringBuilder(); var rows = new Dictionary<string, DayRow>();
            foreach (var act in acts)
            {
                text.AppendLine($"{act} ({fights.Count(g => g.Act == act)} fights, levels {fights.Where(g => g.Act == act).Min(g => g.Level)}-{fights.Where(g => g.Act == act).Max(g => g.Level)}; {days * builds.Count} days each; {difficulty})\n{Head}");
                void Try(string name, Habit habit, bool free, params string[] chrome)
                {
                    if (only != null && !only.Any(o => name.Contains(o))) return;
                    var r = Day(name, difficulty, act, () => new Body { Chrome = chrome.ToList(), Habit = habit, Free = free }, days, builds, kits, fights);
                    rows[act + "/" + name] = r; text.AppendLine(Line(r));
                }
                Try("none", Habit.Sensible, false);
                foreach (var one in new[] { "ch_eye_scope", "ch_eye_heat", "ch_neural_link", "ch_arm_breaker", "ch_legs_spring", "ch_spine_load", "ch_org_lungs", "ch_org_heart" }) Try(one, Habit.Sensible, false, one);
                foreach (var h in new[] { Habit.Never, Habit.Sensible, Habit.Careful, Habit.Always }) Try("ch_neural_reflex, " + h, h, false, "ch_neural_reflex");
                Try("ch_neural_reflex, Always, free", Habit.Always, true, "ch_neural_reflex");
                foreach (var h in new[] { Habit.Never, Habit.Sensible, Habit.Careful, Habit.Always }) Try("three (reflex, scope, legs), " + h, h, false, "ch_neural_reflex", "ch_eye_scope", "ch_legs_spring");
                Try("three (heart, arm, plate)", Habit.Sensible, false, "ch_org_heart", "ch_arm_breaker", "ch_skin_plate");
            }
            text.Append($"{clock.Elapsed.TotalSeconds:0} s");
            TestContext.Out.WriteLine(text.ToString());
            if (Environment.GetEnvironmentVariable("FIGHT_DAY_REPORT") is string to && to != "") File.WriteAllText(to, text.ToString());
            if (only != null || acts.Length < 3 || difficulty != "normal") return;
            // (all three parts of the story together: a few dozen fights say little by themselves)
            double Of(string name, Func<DayRow, double> what, Func<DayRow, double> by) => rows.Where(r => r.Key.EndsWith("/" + name)).Sum(r => what(r.Value)) / rows.Where(r => r.Key.EndsWith("/" + name)).Sum(r => by(r.Value));
            double Wins(string name) => Of(name, r => r.Won, r => r.Fights); double Cost(string name) => Of(name, r => r.Cost, r => r.Fights); double Spells(string name) => Of(name, r => r.Sum.Episodes, r => r.Days);
            const string sensible = "ch_neural_reflex, Sensible", always = "ch_neural_reflex, Always", three = "three (reflex, scope, legs), Sensible";
            Assert.That(Of(sensible, r => r.Sum.Overclocks, r => r.Sum.Turns), Is.InRange(0.05, 0.5), "Overclock is for some turns\n" + text);
            Assert.That(Of(sensible, r => r.Sum.Overclocked, r => r.Fights), Is.InRange(0.3, 0.95), "and some fights\n" + text);
            Assert.That(Spells(always), Is.GreaterThan(1.5).And.GreaterThan(Spells(sensible) + 1), "pressed every turn, it is paid for the same day\n" + text);
            Assert.That(Wins(always), Is.LessThan(Wins(sensible) + 0.08), "and wins no more by it\n" + text);
            Assert.That(Cost(three), Is.InRange(0.04, Cost("none") + 0.02), "three implants help, and the late fights still cost\n" + text);
        }
    }
}
