using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using SecondFace.Core.Combat;
using SecondFace.Game;
using SecondFace.Game.Fighting;
using SecondFace.Game.People;
using SecondFace.Game.Play;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>TEMP (relaunch 20, never committed; ruled 2026-11-28 ~20:55Z): the fight's moves traced frame by frame, for FightMoveTests'
    /// 108 findings over 96 moves (u4b). FightMoveTests' own set-up (Shale's raiders from one save), fights A (re-centred) and B (not) only;
    /// every watched move from MoveBegun to 30 frames after MoveEnded (the test's own window): the body against its goal and the planned
    /// path, the agent (velocity, desired velocity, remaining distance, path state, re-paths, speed, acceleration, stopping distance,
    /// braking, nextPosition off the body), the animator (Speed, LocoRate, Pace.For's target for the agent's speed, each layer's weight and
    /// its playing clips), who drove it that frame, and avoidance (own radius, priority, type; the nearest other agent and the spacing).
    /// The test's judges, verbatim, with the frame each one fired at. Writes test-results/fight_move_trace.tsv and
    /// fight_move_trace_summary.txt.</summary>
    public class FightMoveTraceProbeTests
    {
        [UnityTearDown]
        public IEnumerator TearDown() { Combat.Recentres = true; yield return BootTests.Clear(); }

        private static IEnumerator Wait(float s) { var t = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t < s) yield return null; }

        private sealed class Move
        {
            public string Tag, Unit; public Vector3 From, Goal; public float Planned, PathLen = -1f; public float Settle = -1f; public bool Done;
            public Vector3[] Plan = new Vector3[0];
            public readonly List<Vector3> At = new(); public readonly List<float> Dt = new(); public readonly List<float> Speed = new();
            public readonly List<string> Rows = new();
            public Transform Body; public Animator Animator; public NavMeshAgent Agent; public int EndAt = -1; public float T0, EndTime = -1f; public bool Cut;
            public Transform LF, RF; public readonly List<Vector3> LFeet = new(), RFeet = new(), Root = new(); public readonly List<float> T = new();
            public int Corners = -1; public Vector3 FirstCorner; public int Repaths;
        }

        private static string V(Vector3 v) => $"{v.x:0.000},{v.z:0.000}";
        private static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

        /// <summary>Progress along a polyline and the lateral offset from it, on the ground.</summary>
        private static (float Along, float Lateral) OnPath(Vector3[] plan, Vector3 p)
        {
            if (plan.Length < 2) return (float.NaN, float.NaN);
            float best = float.MaxValue, along = 0f, run = 0f;
            for (var i = 1; i < plan.Length; i++)
            {
                Vector3 a = Flat(plan[i - 1]), b = Flat(plan[i]); var ab = b - a; var L = ab.magnitude;
                var t = L > 1e-6f ? Mathf.Clamp01(Vector3.Dot(Flat(p) - a, ab) / (L * L)) : 0f;
                var d = (Flat(p) - (a + ab * t)).magnitude;
                if (d < best) { best = d; along = run + t * L; }
                run += L;
            }
            return (along, best);
        }

        [DefaultExecutionOrder(10000)]
        private sealed class Watch : MonoBehaviour
        {
            public readonly List<Move> Moves = new(); public Move Now;
            private NavMeshAgent[] _agents = new NavMeshAgent[0]; private int _refresh;
            private void LateUpdate()
            {
                if (_refresh-- <= 0) { _agents = Object.FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None); _refresh = 30; }
                foreach (var m in Moves)
                {
                    if (m.Body == null || (m.Done && ((m.Cut && m.At.Count > m.EndAt) || Time.time - m.EndTime > 0.5f))) continue;   // (a cut move keeps its end frame)
                    m.LFeet.Add(m.LF != null ? m.LF.position : new Vector3(float.NaN, float.NaN, float.NaN)); m.RFeet.Add(m.RF != null ? m.RF.position : new Vector3(float.NaN, float.NaN, float.NaN)); m.Root.Add(m.Body.position); m.T.Add(Time.time);
                    var p = m.Body.position; m.At.Add(Flat(p)); m.Dt.Add(Time.deltaTime);
                    var a = m.Animator;
                    m.Speed.Add(a != null ? a.GetFloat("Speed") : float.NaN);
                    var ag = m.Agent;
                    var goal = Flat(m.Goal);
                    var (along, lat) = OnPath(m.Plan, p);
                    var sb = new StringBuilder();
                    sb.Append($"{m.Tag}\t{m.Unit}\t{m.Planned:0.00}\t{m.At.Count - 1}\t{Time.frameCount}\t{Time.time - m.T0:0.000}\t{Time.deltaTime * 1000f:0.0}\t{(m.Done ? "after" : (Time.time - m.T0 >= 6f ? "timeout" : "walk"))}\t");
                    sb.Append($"{(Flat(p) - goal).magnitude:0.0000}\t{along:0.000}\t{lat:0.000}\t");
                    if (ag != null)
                    {
                        var v = ag.velocity; var vf = Flat(v); var tg = goal - Flat(p);
                        var ang = vf.sqrMagnitude > 1e-8f && tg.sqrMagnitude > 1e-8f ? Vector3.Angle(vf, tg) : float.NaN;
                        var corners = ag.hasPath ? ag.path.corners : new Vector3[0];
                        // (a re-path: more corners than the frame before, or the path's end moved; passing a corner only drops one)
                        if (corners.Length > 0) { if (m.Corners >= 0 && (corners.Length > m.Corners || (Flat(corners[^1]) - Flat(m.FirstCorner)).magnitude > 0.05f)) m.Repaths++; m.Corners = corners.Length; m.FirstCorner = corners[^1]; }
                        var rem = ag.isOnNavMesh && ag.hasPath ? ag.remainingDistance : float.NaN;
                        sb.Append($"{vf.magnitude:0.0000}\t{ang:0.0}\t{Flat(ag.desiredVelocity).magnitude:0.0000}\t{rem:0.0000}\t{(ag.hasPath ? 1 : 0)}{(ag.pathPending ? 1 : 0)}{(ag.isOnNavMesh && ag.isStopped ? 1 : 0)}{(ag.enabled ? 1 : 0)}\t{corners.Length}/{m.Repaths}\t");
                        sb.Append($"{ag.speed:0.00}\t{ag.acceleration:0.0}\t{ag.stoppingDistance:0.00}\t{(ag.autoBraking ? 1 : 0)}\t{(Flat(ag.nextPosition) - Flat(p)).magnitude * 1000f:0.0}\t");
                        NavMeshAgent near = null; var nd = float.MaxValue;
                        foreach (var o in _agents) { if (o == null || o == ag || !o.enabled) continue; var d = (Flat(o.transform.position) - Flat(p)).magnitude; if (d < nd) { nd = d; near = o; } }
                        sb.Append($"{ag.radius:0.00}/{ag.avoidancePriority}/{ag.obstacleAvoidanceType}\t");
                        sb.Append(near != null ? $"{near.name}\t{nd:0.000}\t{near.radius:0.00}\t{nd - near.radius - ag.radius:0.000}\t{Flat(near.velocity).magnitude:0.00}\t" : "-\t-\t-\t-\t-\t");
                        if (a != null)
                        {
                            var tgt = Pace.For(vf.magnitude, Pace.Hip(a), Pace.ClipsOf(a), Pace.Female(a));
                            sb.Append($"{a.GetFloat("Speed"):0.000}\t{a.GetFloat("LocoRate"):0.000}\t{tgt.Speed:0.000}/{tgt.Rate:0.000}\t");
                        }
                        else sb.Append("-\t-\t-\t");
                    }
                    else sb.Append("no agent\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t");
                    var tp = m.Body.GetComponent<Townsperson>(); var wk = m.Body.GetComponent<Walker>(); var fi = m.Body.GetComponentInChildren<Fighter>();
                    sb.Append($"{(tp != null ? (tp.enabled ? "TP" : "tp") : "")}{(wk != null ? (wk.enabled ? "WK" : "wk") : "")}{(fi != null ? (fi.Moving ? "FM" : "fm") : "")}\t");
                    if (a != null)
                        for (var l = 0; l < a.layerCount; l++)
                        {
                            var w = l == 0 ? 1f : a.GetLayerWeight(l);
                            var cl = a.GetCurrentAnimatorClipInfo(l).OrderByDescending(c => c.weight).Take(2).Select(c => $"{(c.clip != null ? c.clip.name : "-")}:{c.weight:0.00}");
                            var nx = a.IsInTransition(l) ? "->" + string.Join("+", a.GetNextAnimatorClipInfo(l).OrderByDescending(c => c.weight).Take(1).Select(c => $"{(c.clip != null ? c.clip.name : "-")}:{c.weight:0.00}")) : "";
                            sb.Append($"L{l}[{w:0.00}] {string.Join(" ", cl)}{nx}; ");
                        }
                    m.Rows.Add(sb.ToString());
                }
            }
        }

        public const string Header = "tag\tunit\tplanned\ti\tframe\tt\tdt_ms\tphase\tto_goal\talong\tlateral\tv\tv_angle\tdv\tremaining\tpath/pend/stop/en\tcorners/repaths\tspeed\taccel\tstopdist\tbrake\tnext_off_mm\tr/prio/avoid\tnearest\tnear_d\tnear_r\tspacing\tnear_v\tanimSpeed\tlocoRate\tpaceTarget\tdrivers\tlayers";

        [UnityTest, Timeout(3600000)]
        public IEnumerator TheFightsMovesTraced()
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
            if (NavMesh.SamplePosition(near, out var nh, 4f, NavMesh.AllAreas) && walk.Walker.GoTo(nh.position))
            {
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 60f && walk.Walker.Goal != null) { PartyTests.Quiet(walk); yield return null; }
            }
            yield return Wait(3f);
            PartyTests.Quiet(walk);
            Assert.That(boot.Save("fight_trace"), Is.Not.Null, "saved before the fight");
            var rows = new List<string> { Header };
            var summary = new List<string>();
            var all = new List<Move>();
            foreach (var (tag, recentre) in new[] { ("A", true), ("B", false) })
            {
                Assert.That(boot.Load("fight_trace"), Is.True, "loaded");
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
                Combat.Recentres = recentre;
                var lines = 0;
                void Grab(string msg, string st, LogType lt) { if (msg.StartsWith("Combat AI:")) lines++; }
                Application.logMessageReceived += Grab;
                var watch = new GameObject("fight moves' trace").AddComponent<Watch>();
                void Begun(BattleUnit u, Transform body, Vector3 from, Vector3 goal, float planned)
                {
                    var m = new Move { Tag = tag, Unit = u.C.Id, From = from, Goal = goal, Planned = planned, Body = body, Animator = body.GetComponentInChildren<Animator>(), Agent = body.GetComponent<NavMeshAgent>(), T0 = Time.time };
                    if (m.Animator != null && m.Animator.isHuman) { m.LF = m.Animator.GetBoneTransform(HumanBodyBones.LeftFoot); m.RF = m.Animator.GetBoneTransform(HumanBodyBones.RightFoot); }
                    foreach (var o in watch.Moves) if (o.Unit == m.Unit && o.Done && !o.Cut && Time.time - o.EndTime <= 0.5f) o.Cut = true;
                    var path = new NavMeshPath();
                    if (NavMesh.CalculatePath(from, goal, NavMesh.AllAreas, path) && path.corners.Length > 1)
                    { m.Plan = path.corners; m.PathLen = 0f; for (var i = 1; i < path.corners.Length; i++) m.PathLen += (Flat(path.corners[i]) - Flat(path.corners[i - 1])).magnitude; }
                    watch.Moves.Add(m); watch.Now = m;
                }
                void Ended(BattleUnit u, Transform body, Vector3 goal)
                {
                    if (watch.Now == null) return;
                    watch.Now.Settle = PlaceholderUnitView.LastSettleAny; watch.Now.EndAt = watch.Now.At.Count; watch.Now.Done = true; watch.Now.EndTime = Time.time; watch.Now = null;
                }
                g.SetFlag("tribute_fight", true);
                walk.Settle();
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 30f && !walk.Combat.Active) { PartyTests.Quiet(walk); if (!walk.Busy) walk.Combat.Check(true); yield return Wait(0.5f); }
                Assert.That(walk.Combat.Active, Is.True, $"{tag}: the fight began");
                walk.Combat.MoveBegun += Begun; walk.Combat.MoveEnded += Ended;
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 400f && walk.Combat.Active && lines < 40)
                {
                    if (walk.Combat.PlayersTurn) yield return walk.Combat.PlayerTurnByAi();
                    yield return null;
                }
                // the last move's 30 frames after
                yield return Wait(0.7f);
                Application.logMessageReceived -= Grab;
                walk.Combat.MoveBegun -= Begun; walk.Combat.MoveEnded -= Ended;
                Object.Destroy(watch.gameObject);
                foreach (var m in watch.Moves) { rows.AddRange(m.Rows); all.Add(m); }
                if (walk.Combat.Active && walk.Combat.Battle != null) walk.Combat.Battle.Standoff();
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 120f && walk.Combat.Active) { if (walk.Combat.PlayersTurn) yield return walk.Combat.PlayerTurnByAi(); yield return null; }
            }
            Combat.Recentres = true;
            // the test's judges, verbatim, each with the frame it fired at
            var kinds = new Dictionary<string, int>();
            void Bad(Move m, string kind, string what, int at) { kinds[kind] = kinds.TryGetValue(kind, out var c) ? c + 1 : 1; summary.Add($"{m.Tag}\t{m.Unit}\t{m.Planned:0.00}\t{kind}\t@{at}\t{what}"); }
            var seen = 0;
            foreach (var m in all.Where(m => m.Done && m.At.Count >= 3))
            {
                seen++;
                var end = Mathf.Clamp(m.EndAt, 1, m.At.Count - 1);
                var stop = m.At[end]; var goal = Flat(m.Goal);
                var off = (stop - goal).magnitude;
                float walked = 0f, top = 0f;
                for (var i = 1; i <= end; i++)
                {
                    var st = (m.At[i] - m.At[i - 1]).magnitude; walked += st;
                    if ((m.At[i] - goal).magnitude >= 0.5f) top = Mathf.Max(top, st);
                }
                var tEnd = m.EndTime; var ws = new List<float>(); var hs = new List<float>();
                for (var i = 1; i < m.T.Count; i++)
                {
                    if (m.T[i] < tEnd - 0.5f) continue;
                    var dt = m.T[i] - m.T[i - 1]; if (dt <= 1e-5f) continue;
                    Vector3 l0 = m.LFeet[i - 1], l1 = m.LFeet[i], r0 = m.RFeet[i - 1], r1 = m.RFeet[i];
                    if (float.IsNaN(l1.x) || float.IsNaN(r1.x)) continue;
                    var low = l1.y <= r1.y; var a0 = low ? l0 : r0; var a1 = low ? l1 : r1;
                    var sp1 = new Vector2(a1.x - a0.x, a1.z - a0.z).magnitude / dt;
                    if (sp1 < 0.5f) { ws.Add(sp1); hs.Add(a1.y - m.Root[i].y); }
                }
                var w1 = ws.Count > 0 ? $"stop feet: {ws.Count} weight-bearing frames, slide mean {ws.Average() * 100f:0.0} cm/s, over 15 cm/s {ws.Count(x => x > 0.15f)} ({(ws.Count > 0 ? 100f * ws.Count(x => x > 0.15f) / ws.Count : 0f):0}%), ankle over the ground {hs.Min() * 100f:0.0}..{hs.Max() * 100f:0.0} cm" : "stop feet: none";
                summary.Add($"{m.Tag}\t{m.Unit}\t{m.Planned:0.00}\tFEET\t{w1}{(m.Cut ? " (window cut by the next move)" : "")}");
                summary.Add($"{m.Tag}\t{m.Unit}\t{m.Planned:0.00}\tMOVE\tframes {m.At.Count} end@{end} off {off * 1000f:0.0} mm walked {walked:0.000} planned {m.Planned:0.000} navpath {m.PathLen:0.000} repaths {m.Repaths} settle {m.Settle * 1000f:0.0} mm top step {top * 1000f:0.0} mm");
                if (off > 0.005f) Bad(m, "off goal", $"{off * 1000f:0.0} mm", end);
                if (m.Planned > 0.3f && Mathf.Abs(walked - m.Planned) > 0.05f * m.Planned + 0.03f) Bad(m, "over path", $"walked {walked:0.00} m", end);
                for (var i = 1; i <= end; i++)
                {
                    float a = (m.At[i - 1] - goal).magnitude, b = (m.At[i] - goal).magnitude;
                    if (a < 0.5f && b > a + 0.002f) { Bad(m, "past goal and back", $"{a * 1000f:0} -> {b * 1000f:0} mm", i); break; }
                }
                var last = Enumerable.Range(1, end - 1).Where(i => (m.At[i] - goal).magnitude < 0.5f).ToList();
                var gone = 0f;   // (the test's judge as ruled ~22:02Z: against the stop's own profile, Arrival)
                for (var i = 1; i <= end; i++)
                {
                    var st = (m.At[i] - m.At[i - 1]).magnitude; gone += st;
                    if ((m.At[i] - goal).magnitude >= 0.5f || i >= end) continue;
                    var prof = Mathf.Min(Mathf.Sqrt(2f * Walker.Acceleration * gone), Mathf.Sqrt(2f * Arrival.Deceleration * (m.At[i - 1] - goal).magnitude));
                    var u = Mathf.Max(Mathf.Max(Mathf.Abs(m.At[i].x), Mathf.Abs(m.At[i].z)), Mathf.Max(Mathf.Abs(m.At[i - 1].x), Mathf.Abs(m.At[i - 1].z)));
                    var allow = prof * m.Dt[i] + 2f * (u < 1e-30f ? 0f : Mathf.Pow(2f, Mathf.Floor(Mathf.Log(u, 2f)) - 23f));
                    if (st > allow) { Bad(m, "last 0.5 m step", $"{st * 1000f:0.0} mm past the profile's {allow * 1000f:0.0} ({prof:0.00} m/s)", i); break; }
                }
                var speeds = last.Select(i => (m.At[i] - m.At[i - 1]).magnitude / Mathf.Max(1e-4f, m.Dt[i])).ToList();
                for (var i = 2; i < speeds.Count; i++)
                    if (speeds[i] > speeds[i - 1] * 1.15f + 0.05f) { Bad(m, "speed rises", $"{speeds[i - 1]:0.00} -> {speeds[i]:0.00} m/s", last[i]); break; }
                var from0 = last.Count > 0 ? last[0] : end;
                var sp = m.Speed.Skip(from0).Where(x => !float.IsNaN(x)).ToList();
                if (sp.Count > 2)
                {
                    var peak = sp.Max();
                    for (var i = 1; i < sp.Count; i++) if (sp[i - 1] - sp[i] > 0.25f * Mathf.Max(0.5f, peak)) { Bad(m, "Speed drops", $"{sp[i - 1]:0.00} -> {sp[i]:0.00}", from0 + i); break; }
                    if (!m.Cut && sp[^1] > 0.15f) Bad(m, "Speed after stop", $"{sp[^1]:0.00}", m.At.Count - 1);
                }
                var frameStep = Walker.WalkSpeed / 60f;
                if (m.Settle > frameStep) Bad(m, "settle", $"{m.Settle * 1000f:0.0} mm", end);
            }
            summary.Insert(0, $"FightMoveTrace: {seen} moves judged; " + string.Join(", ", kinds.OrderByDescending(k => k.Value).Select(k => $"{k.Key} {k.Value}")));
            var dir = System.IO.Path.Combine(Application.dataPath, "..", "test-results");
            System.IO.File.WriteAllLines(System.IO.Path.Combine(dir, "fight_move_trace.tsv"), rows);
            System.IO.File.WriteAllLines(System.IO.Path.Combine(dir, "fight_move_trace_summary.txt"), summary);
            Debug.Log(summary[0]);
            Assert.That(seen, Is.GreaterThan(0), "some moves were watched");
        }
    }
}
