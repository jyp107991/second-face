using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Combat;
using SecondFace.Game;
using SecondFace.Game.Play;
using UnityEngine;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>TEMP v4 (relaunch 21; after p21_vel2, the four fights, the lateral offsets; never committed): FightMoveTests' fight A (the same save, set-up and seed),
    /// every watched move traced frame by frame against the game's own profile as Profile set it (CombatPresenter.TraceTemp): for each
    /// step the judge finds past the stop's profile in the last half metre, the frames around it (the step and its dt, the dt the
    /// profile was set with, the agent's speed as set and its velocity after the frame, the game's distance left and the judge's,
    /// which term of Top binds, the corners' limit); and for each move whose legs' Speed is still up half a second after its stop,
    /// that half second (the animator's Speed, the pace given, the agent's velocity and path). Writes
    /// test-results/fight_last_metre_trace.txt.</summary>
    public class FightLastMetreProbeTests
    {
        [UnityTearDown]
        public IEnumerator TearDown() { PlaceholderUnitView.TraceTemp = null; Combat.Recentres = true; yield return BootTests.Clear(); }

        private static IEnumerator Wait(float s) { var t = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t < s) yield return null; }
        private static float FloatStep(float v) { v = Mathf.Abs(v); return v < 1e-30f ? 0f : Mathf.Pow(2f, Mathf.Floor(Mathf.Log(v, 2f)) - 23f); }

        private sealed class Fr
        {
            public int F; public float T, Dt, Vel, Anim; public Vector3 At; public float? Pace; public bool HasPath; public float Rem, Speed, Near; public string NearWho;
        }
        private sealed class Rec
        {
            public string Unit; public Transform Body; public Vector3 Goal; public readonly List<Vector3> Corners = new(); public float Planned;
            public int EndAt = -1; public float EndTime = -1f; public bool Done, Cut;
            public readonly List<Fr> Frames = new(); public readonly Dictionary<int, float[]> Prof = new();
            public readonly List<Vector3> AgentCorners = new(); public int Repaths, LastCount; public float Radius = 0.28f;
        }

        [DefaultExecutionOrder(10000)]
        private sealed class Eye : MonoBehaviour
        {
            public readonly List<Rec> Recs = new();
            private void LateUpdate()
            {
                foreach (var m in Recs)
                {
                    if (m.Body == null || (m.Done && Time.time - m.EndTime > 0.6f)) continue;
                    var ag = m.Body.GetComponent<UnityEngine.AI.NavMeshAgent>();
                    var an = m.Body.GetComponentInChildren<Animator>();
                    var tp = m.Body.GetComponent<Townsperson>();
                    var w = m.Body.GetComponent<Walker>();
                    var v = ag != null ? ag.velocity : Vector3.zero; v.y = 0f;
                    var p = m.Body.position;
                    // the agent's own path: its corners the first time it has one, and how often their count changes after
                    if (ag != null && ag.isOnNavMesh && ag.hasPath && !ag.pathPending && !m.Done)
                    {
                        var pc = ag.path.corners;
                        if (m.AgentCorners.Count == 0) { m.AgentCorners.AddRange(pc); m.Radius = ag.radius; }
                        else if (pc.Length != m.LastCount) m.Repaths++;
                        m.LastCount = pc.Length;
                    }
                    var near = float.MaxValue; string nearWho = null;
                    foreach (var o in Object.FindObjectsByType<UnityEngine.AI.NavMeshAgent>(FindObjectsSortMode.None))
                    {
                        if (o == null || o == ag || !o.enabled) continue;
                        var dd = new Vector2(o.transform.position.x - p.x, o.transform.position.z - p.z).magnitude;
                        if (dd < near) { near = dd; nearWho = o.name; }
                    }
                    m.Frames.Add(new Fr
                    {
                        F = Time.frameCount, T = Time.time, Dt = Time.deltaTime, Vel = v.magnitude, Anim = an != null ? an.GetFloat("Speed") : float.NaN,
                        At = new Vector3(p.x, 0f, p.z), Pace = tp != null ? tp.PaceSpeed : w != null ? w.PaceSpeed : null,
                        HasPath = ag != null && ag.isOnNavMesh && ag.hasPath, Rem = ag != null && ag.isOnNavMesh && ag.hasPath ? ag.remainingDistance : -1f, Speed = ag != null ? ag.speed : -1f, Near = near, NearWho = nearWho,
                    });
                }
            }
        }

        private static float Left(Rec m, Vector3 at)
        {
            static Vector3 F(Vector3 v) => new(v.x, 0f, v.z);
            var c = m.Corners;
            if (c.Count < 2) return (F(at) - F(m.Goal)).magnitude;
            float best = float.MaxValue, along = 0f, run = 0f;
            for (var i = 1; i < c.Count; i++)
            {
                var a = F(c[i - 1]); var ab = F(c[i]) - a; var len = ab.magnitude;
                var t = len > 1e-6f ? Mathf.Clamp01(Vector3.Dot(F(at) - a, ab) / (len * len)) : 0f;
                var d = (F(at) - (a + ab * t)).sqrMagnitude;
                if (d < best) { best = d; along = run + t * len; }
                run += len;
            }
            return Mathf.Max(0f, run - along);
        }

        private static string Row(float[] r) => r == null ? "-" :
            $"left {r[0] * 1e6f:0} um dt {r[1] * 1000f:0.00} |v| {r[2]:0.000000} sqrt2a(left) {r[4]:0.000000} left/dt {r[5]:0.000} corners {r[6]:0.000} speed set {r[7]:0.000000} velocity set {r[9]:0.000000} (y {r[10]:0.0000})";

        [UnityTest, Timeout(1800000)]
        public IEnumerator TheLastHalfMetreTraced()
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
            Assert.That(boot.Save("fight_moves_trace"), Is.Not.Null, "saved before the fight");
            var outl = new List<string>();
            int nProf = 0, nAfter = 0, nMoves = 0, nLat = 0;
            foreach (var (tag, recentre) in new[] { ("A", true), ("B", false), ("A'", true), ("B'", false) })
            {
            Assert.That(boot.Load("fight_moves_trace"), Is.True, "loaded");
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
            var eye = new GameObject("last metre's eye").AddComponent<Eye>();
            Rec now = null;
            void Begun(BattleUnit u, Transform body, Vector3 from, Vector3 goal, float planned, IReadOnlyList<Vector3> corners)
            {
                var m = new Rec { Unit = u.C.Id, Body = body, Goal = goal, Planned = planned };
                if (corners != null) m.Corners.AddRange(corners);
                foreach (var o in eye.Recs) if (o.Unit == m.Unit && o.Done && !o.Cut && Time.time - o.EndTime <= 0.5f) o.Cut = true;
                eye.Recs.Add(m); now = m;
            }
            void Ended(BattleUnit u, Transform body, Vector3 goal) { if (now == null) return; now.EndAt = now.Frames.Count; now.Done = true; now.EndTime = Time.time; now = null; }
            PlaceholderUnitView.TraceTemp = (ag, r) =>
            {
                foreach (var m in eye.Recs) if (!m.Done && m.Body == ag.transform) m.Prof[(int)r[8]] = r;
            };
            g.SetFlag("tribute_fight", true);
            walk.Settle();
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 30f && !walk.Combat.Active) { PartyTests.Quiet(walk); if (!walk.Busy) walk.Combat.Check(true); yield return Wait(0.5f); }
            Assert.That(walk.Combat.Active, Is.True, "the fight began");
            walk.Combat.MoveBegun += Begun; walk.Combat.MoveEnded += Ended;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 400f && walk.Combat.Active && lines < 40)
            {
                if (walk.Combat.PlayersTurn) yield return walk.Combat.PlayerTurnByAi();
                yield return null;
            }
            yield return Wait(1f);
            walk.Combat.MoveBegun -= Begun; walk.Combat.MoveEnded -= Ended;
            Application.logMessageReceived -= Grab;
            PlaceholderUnitView.TraceTemp = null;
            foreach (var m in eye.Recs.Where(m => m.Done && m.Frames.Count >= 3))
            {
                var end = Mathf.Clamp(m.EndAt, 1, m.Frames.Count - 1);
                var who = $"{tag} {m.Unit}'s move of {m.Planned:0.00} m";
                var gone = 0f;
                for (var i = 1; i <= end; i++)
                {
                    var a = m.Frames[i - 1]; var b = m.Frames[i];
                    var st = (b.At - a.At).magnitude; gone += st;
                    if (Left(m, b.At) >= 0.5f || i >= end) continue;
                    var prof = Mathf.Min(Mathf.Sqrt(2f * Walker.Acceleration * gone), Mathf.Sqrt(2f * Arrival.Deceleration * Left(m, a.At)));
                    var allow = prof * b.Dt + 0.0002f * b.Dt + 2f * FloatStep(Mathf.Max(Mathf.Max(Mathf.Abs(b.At.x), Mathf.Abs(b.At.z)), Mathf.Max(Mathf.Abs(a.At.x), Mathf.Abs(a.At.z))));
                    if (st <= allow) continue;
                    nProf++;
                    outl.Add($"PROFILE {who}: frame {b.F} step {st * 1e6f:0.0} um > allow {allow * 1e6f:0.0} um, excess {(st - allow) * 1e6f:0.00} um, 2 float steps {(allow - prof * b.Dt) * 1e6f:0.00} um (prof {prof:0.000000} m/s; from start {Mathf.Sqrt(2f * Walker.Acceleration * gone):0.000}, stop {Mathf.Sqrt(2f * Arrival.Deceleration * Left(m, a.At)):0.000}; judge d {Left(m, a.At) * 1000f:0.0} mm)");
                    for (var k = Mathf.Max(1, i - 9); k <= Mathf.Min(end, i + 1); k++)
                    {
                        var x = m.Frames[k]; var y = m.Frames[k - 1]; var s = (x.At - y.At).magnitude;
                        m.Prof.TryGetValue(x.F, out var rx); m.Prof.TryGetValue(y.F, out var ry);
                        outl.Add($"  f{x.F}{(k == i ? "*" : " ")} dt {x.Dt * 1000f:0.000} (prev {y.Dt * 1000f:0.000}) step {s * 1e6f:0.0} um step/dt {s / Mathf.Max(1e-4f, x.Dt):0.000000} vel after {x.Vel:0.000000} at ({x.At.x:0.000},{x.At.z:0.000}) agent.speed after {x.Speed:0.000} judge d(prev) {Left(m, y.At) * 1000f:0.0} | profile this frame: {Row(rx)} | the frame before: {Row(ry)}");
                    }
                    break;
                }
                // the lateral offset (judge2's bound: the agent's radius): against the battle's corners and the agent's own
                {
                    float Lat(List<Vector3> c, Vector3 at)
                    {
                        var best = float.MaxValue;
                        for (var q = 1; q < c.Count; q++)
                        {
                            var a0 = new Vector3(c[q - 1].x, 0f, c[q - 1].z); var ab = new Vector3(c[q].x, 0f, c[q].z) - a0;
                            var tt = ab.sqrMagnitude > 1e-12f ? Mathf.Clamp01(Vector3.Dot(at - a0, ab) / ab.sqrMagnitude) : 0f;
                            best = Mathf.Min(best, (at - (a0 + ab * tt)).magnitude);
                        }
                        return c.Count < 2 ? float.NaN : best;
                    }
                    var worst = 0f; var wi = 0;
                    for (var q = 0; q <= end; q++) { var l = Lat(m.Corners, m.Frames[q].At); if (l > worst) { worst = l; wi = q; } }
                    if (worst > m.Radius)
                    {
                        nLat++;
                        string Cs(List<Vector3> c) => string.Join(" ", c.Select(x => $"({x.x:0.00},{x.z:0.00})"));
                        outl.Add($"LATERAL {who}: {worst * 1000f:0} mm off the battle's path at frame {m.Frames[wi].F} (radius {m.Radius * 1000f:0}); off the agent's own {Lat(m.AgentCorners, m.Frames[wi].At) * 1000f:0} mm; repaths {m.Repaths}");
                        outl.Add($"  battle's corners {Cs(m.Corners)}");
                        outl.Add($"  agent's corners  {Cs(m.AgentCorners)}");
                        for (var q = Mathf.Max(1, wi - 10); q <= Mathf.Min(end, wi + 3); q++)
                        {
                            var x = m.Frames[q]; var sp = (x.At - m.Frames[q - 1].At).magnitude / Mathf.Max(1e-4f, x.Dt);
                            m.Prof.TryGetValue(m.Frames[q - 1].F, out var rr);
                            outl.Add($"  f{x.F}{(q == wi ? "*" : " ")} at ({x.At.x:0.000},{x.At.z:0.000}) step/dt {sp:0.000} off battle {Lat(m.Corners, x.At) * 1000f:0} mm, off agent {Lat(m.AgentCorners, x.At) * 1000f:0} mm; the command before: corners limit {(rr != null ? rr[6] : float.NaN):0.000} speed set {(rr != null ? rr[7] : float.NaN):0.000}; nearest agent {x.NearWho} {x.Near:0.00} m");
                        }
                    }
                }
                // the legs' Speed half a second after the stop (the judge's: not cut, still over 0.15)
                var after = m.Frames.Skip(end).ToList();
                if (!m.Cut && after.Count > 2 && after[^1].Anim > 0.15f)
                {
                    nAfter++;
                    outl.Add($"AFTER {who}: Speed {after[^1].Anim:0.00} at {after[^1].T - m.EndTime:0.00} s after the stop");
                    foreach (var x in after) outl.Add($"  f{x.F} t+{x.T - m.EndTime:0.000} anim {x.Anim:0.000} pace {(x.Pace.HasValue ? x.Pace.Value.ToString("0.000") : "null")} vel {x.Vel:0.000} hasPath {x.HasPath} rem {x.Rem:0.000} speed {x.Speed:0.00}");
                }
            }
            nMoves += eye.Recs.Count(m => m.Done);
            Object.Destroy(eye.gameObject);
            if (walk.Combat.Active && walk.Combat.Battle != null) walk.Combat.Battle.Standoff();
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 120f && walk.Combat.Active) { if (walk.Combat.PlayersTurn) yield return walk.Combat.PlayerTurnByAi(); yield return null; }
            }
            outl.Insert(0, $"FightLastMetre: 4 fights, {nMoves} watched moves; {nProf} past the profile (with the agent's velocity error 0.0002 m/s x dt allowed); {nAfter} with Speed up after the stop; {nLat} off the planned path past the radius");
            var dir = System.IO.Path.Combine(Application.dataPath, "..", "test-results");
            System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllLines(System.IO.Path.Combine(dir, "fight_last_metre_trace.txt"), outl);
            Debug.Log(outl[0]);
        }
    }
}
