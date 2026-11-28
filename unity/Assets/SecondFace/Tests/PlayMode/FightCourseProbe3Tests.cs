using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Game;
using SecondFace.Game.Play;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>TEMP (relaunch 16, never committed; ruled 2026-11-28 17:15Z, after the NavMesh fix): the same fight from the same save and
    /// seed four times, re-centred (A, A') and not (B, B'), interleaved: the controls (A/A', B/B') against the re-centring (A/B, A'/B'). Every
    /// body's world place at the fight's start and every MoveUnit's start are logged; for each pair, the first decision that differs and the
    /// first move whose start differs.</summary>
    public class FightCourseProbe3Tests
    {
        private static IEnumerator Wait(float s) { var t = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t < s) yield return null; }

        private sealed class Run { public string Tag; public bool Recentred; public List<string> Ai = new(); public List<string> Moves = new(); public Dictionary<string, Vector3> Bodies = new(); public string Start; }

        [UnityTest, Timeout(5400000)]
        public IEnumerator TheSameFightFourTimes()
        {
            LogAssert.ignoreFailingMessages = true;
            Bootstrap boot = null;
            yield return BootTests.Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            var g = walk.Game;
            foreach (var id in new[] { "npc_rd_t1", "npc_rd_t2", "npc_rd_t3", "npc_rd_t4" }) g.Npcs[id] = new SecondFace.Core.State.NpcSave { Hp = 1 };
            g.SetFlag("tribute_day", true);
            walk.Settle();
            var t0 = Time.realtimeSinceStartup;
            Townsperson raider = null;
            while (Time.realtimeSinceStartup - t0 < 60f && (raider = walk.People.StandingPeople.FirstOrDefault(p => p != null && p.Def != null && p.Def.Id == "npc_rd_t1")) == null) { PartyTests.Quiet(walk); yield return null; }
            Assert.That(raider, Is.Not.Null, "the raiders came");
            var near = raider.transform.position + (walk.Walker.transform.position - raider.transform.position).normalized * 9f;
            if (UnityEngine.AI.NavMesh.SamplePosition(near, out var nh, 4f, UnityEngine.AI.NavMesh.AllAreas) && walk.Walker.GoTo(nh.position))
            {
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 60f && walk.Walker.Goal != null) { PartyTests.Quiet(walk); yield return null; }
            }
            yield return Wait(3f);
            PartyTests.Quiet(walk);
            Assert.That(boot.Save("course3"), Is.Not.Null, "saved before the fight");
            var runs = new List<Run>();
            foreach (var (tag, recentre) in new[] { ("A", true), ("B", false), ("A'", true), ("B'", false) })
            {
                Assert.That(boot.Load("course3"), Is.True, "loaded");
                yield return null;
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 300f && (boot.Walkabout == null || !boot.Walkabout.Ready || !boot.Walkabout.Placed)) yield return null;
                walk = boot.Walkabout; g = walk.Game;
                if (boot.Stage.Clock != null) { boot.Stage.Clock.Minutes = g.Minutes; boot.Stage.Clock.Paused = true; }
                yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 60f && !walk.People.StandingPeople.Any(p => p != null && p.Def != null && p.Def.Id == "npc_rd_t1")) { PartyTests.Quiet(walk); yield return null; }
                yield return Wait(5f);
                PartyTests.Quiet(walk);
                Combat.RecentringTemp = recentre;
                typeof(Combat).GetField("_quietUntil", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(walk.Combat, -100f);
                var run = new Run { Tag = tag, Recentred = recentre };
                void Grab(string msg, string st, LogType lt) { if (msg.StartsWith("Combat AI:") || msg.StartsWith("Combat log:")) run.Ai.Add(System.Text.RegularExpressions.Regex.Replace(msg, @" at [\d.]+s \([\d.]+ ms\)", "")); }
                Application.logMessageReceived += Grab;
                Combat.MoveTraceTemp = run.Moves;
                g.SetFlag("tribute_fight", true);
                walk.Settle();
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 30f && !walk.Combat.Active) { PartyTests.Quiet(walk); if (!walk.Busy) walk.Combat.Check(true); yield return Wait(0.5f); }
                Assert.That(walk.Combat.Active, Is.True, "the fight began");
                yield return null;
                foreach (var u in walk.Combat.Battle.Units)
                {
                    var b = walk.Combat.BodyOf(u);
                    if (b != null) run.Bodies[u.C.Id] = new Vector3((float)(WorldOrigin.WorldX(b.position.x) - u.PX), b.position.y, (float)(WorldOrigin.WorldZ(b.position.z) - u.PZ));
                }
                run.Start = $"offset ({WorldOrigin.OX}, {WorldOrigin.OZ}), re-centred by {walk.Combat.LastRecentre}, seed {g.RngState}; units: " +
                            string.Join("; ", walk.Combat.Battle.Units.Select(u => $"{u.C.Id} {u.PX:R},{u.PZ:R} hp {u.C.Sheet.Hp}"));
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 400f && walk.Combat.Active && run.Ai.Count(l => l.StartsWith("Combat AI:")) < 40)
                {
                    if (walk.Combat.PlayersTurn) yield return walk.Combat.PlayerTurnByAi();
                    yield return null;
                }
                Application.logMessageReceived -= Grab;
                Combat.MoveTraceTemp = null;
                if (walk.Combat.Active && walk.Combat.Battle != null) walk.Combat.Battle.Standoff();
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 120f && walk.Combat.Active) { if (walk.Combat.PlayersTurn) yield return walk.Combat.PlayerTurnByAi(); yield return null; }
                Assert.That(walk.Combat.Active, Is.False, "the fight ended before the next load");
                runs.Add(run);
                Debug.Log($"FIGHT COURSE 3 run {tag}: {run.Ai.Count} lines, {run.Moves.Count} moves; start: {run.Start}");
            }
            Combat.RecentringTemp = true;
            var lines = new List<string>();
            foreach (var r in runs) lines.Add($"{r.Tag} ({(r.Recentred ? "re-centred" : "not")}) start: {r.Start}");
            foreach (var r in runs) lines.Add($"{r.Tag}: the bodies off their units' places at the fight's start (x, z m; y the body's height): " + string.Join("; ", r.Bodies.Select(kv => $"{kv.Key} {kv.Value.x:0.0000},{kv.Value.z:0.0000}")));
            static double Num(string s, string key) { var i = s.IndexOf(key); if (i < 0) return double.NaN; var j = s.IndexOf(';', i); var part = s.Substring(i + key.Length, (j < 0 ? s.Length : j) - i - key.Length).Trim(); return double.TryParse(part.Split(',')[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : double.NaN; }
            foreach (var (a, b, what) in new[] { (0, 2, "control, both re-centred"), (1, 3, "control, neither"), (0, 1, "re-centred against not"), (2, 3, "re-centred against not, again") })
            {
                var ra = runs[a]; var rb = runs[b];
                var k = 0; while (k < ra.Ai.Count && k < rb.Ai.Count && ra.Ai[k] == rb.Ai[k]) k++;
                lines.Add($"{ra.Tag} against {rb.Tag} ({what}): the AI and the battle's log alike for {k} lines (of {ra.Ai.Count} and {rb.Ai.Count}){(k < ra.Ai.Count && k < rb.Ai.Count ? $"; then\n    {ra.Tag}: {ra.Ai[k]}\n    {rb.Tag}: {rb.Ai[k]}" : "")}");
                var bodies = ra.Bodies.Keys.Intersect(rb.Bodies.Keys).Select(id => (id, d: (new Vector2(ra.Bodies[id].x - rb.Bodies[id].x, ra.Bodies[id].z - rb.Bodies[id].z)).magnitude)).OrderByDescending(x => x.d).ToList();
                lines.Add($"    the bodies at the fight's start apart: {string.Join("; ", bodies.Select(x => $"{x.id} {x.d * 1000:0.0} mm"))}");
                var m = 0; while (m < ra.Moves.Count && m < rb.Moves.Count && ra.Moves[m] == rb.Moves[m]) m++;
                if (m < ra.Moves.Count && m < rb.Moves.Count)
                {
                    var bx = Num(ra.Moves[m], "body ") - Num(rb.Moves[m], "body "); var gx = Num(ra.Moves[m], "goal ") - Num(rb.Moves[m], "goal ");
                    lines.Add($"    the moves alike for {m} (of {ra.Moves.Count} and {rb.Moves.Count}); the first apart:\n    {ra.Tag}: {ra.Moves[m]}\n    {rb.Tag}: {rb.Moves[m]}");
                }
                else lines.Add($"    the moves alike for {m} (of {ra.Moves.Count} and {rb.Moves.Count})");
            }
            System.IO.File.WriteAllLines(System.IO.Path.Combine(Application.dataPath, "..", "test-results", "fight_course3.txt"), lines);
            foreach (var r in runs) System.IO.File.WriteAllLines(System.IO.Path.Combine(Application.dataPath, "..", "test-results", $"fight_course3_{r.Tag.Replace("'", "2")}.txt"), new[] { r.Start }.Concat(r.Ai).Concat(new[] { "-- moves" }).Concat(r.Moves));
            Debug.Log("FIGHT COURSE 3\n" + string.Join("\n", lines));
        }
    }
}
