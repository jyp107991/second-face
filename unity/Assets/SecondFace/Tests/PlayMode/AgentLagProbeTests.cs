using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>TEMP (relaunch 21, ruled 2026-11-28 ~23:00Z; never committed): how late a bare NavMeshAgent applies a command, set where the
    /// fight's Profile sets it (a coroutine after the frame's step), at 30-70 ms frames and 3.2 m/s, as a fight's move drives it (stopping
    /// distance 0, its own braking off): (S) ag.speed alone; (V) ag.speed and ag.velocity = the agent's desired direction (its steering and
    /// avoidance included) times the command. Each on a straight walk, round a right-angle corner, and past a standing agent (avoidance).
    /// The command holds 3.2 m/s, then ramps down 0.12 m/s a frame to 0.8 (as a stop's profile does), then a single step 2.4 -> 1.2.
    /// Read: per frame, the step's speed (step / dt) against the commands of this frame and the four before (the lag that fits best and
    /// its residual); the walk's lateral offset from its planned path; the closest it came to the standing agent; whether it arrived.
    /// Writes test-results/agent_lag_probe.txt.</summary>
    public class AgentLagProbeTests
    {
        private readonly List<GameObject> _made = new();
        [UnityTearDown] public IEnumerator CleanUp() { foreach (var g in _made) if (g != null) Object.Destroy(g); _made.Clear(); NavMesh.RemoveAllNavMeshData(); Time.captureDeltaTime = 0f; yield return null; }

        [DefaultExecutionOrder(10000)]
        private sealed class Eye : MonoBehaviour
        {
            public NavMeshAgent A; public NavMeshAgent B;
            public readonly List<(int F, float Dt, Vector3 At, float Vel, float Near)> Rows = new();
            private void LateUpdate()
            {
                if (A == null) return;
                var v = A.velocity; v.y = 0f; var p = A.transform.position;
                var near = B != null ? new Vector2(B.transform.position.x - p.x, B.transform.position.z - p.z).magnitude : float.NaN;
                Rows.Add((Time.frameCount, Time.deltaTime, new Vector3(p.x, 0f, p.z), v.magnitude, near));
            }
        }

        private static float Lateral(IReadOnlyList<Vector3> path, Vector3 at)
        {
            var best = float.MaxValue;
            for (var i = 1; i < path.Count; i++)
            {
                var a = new Vector3(path[i - 1].x, 0f, path[i - 1].z); var ab = new Vector3(path[i].x, 0f, path[i].z) - a;
                var t = ab.sqrMagnitude > 1e-9f ? Mathf.Clamp01(Vector3.Dot(at - a, ab) / ab.sqrMagnitude) : 0f;
                best = Mathf.Min(best, (at - (a + ab * t)).magnitude);
            }
            return best;
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator HowLateTheAgentTakesACommand()
        {
            var lines = new List<string>();
            var far = new Vector3(130f, 0f, -130f);
            var root = new GameObject("lag ground"); _made.Add(root); PlaceNav.WorldGeometry(root.transform);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube); _made.Add(ground); ground.transform.SetParent(root.transform, false);
            ground.transform.localScale = new Vector3(90f, 1f, 90f); ground.transform.position = far + new Vector3(0f, -0.5f, 0f);
            // a wall the corner walk goes round: from (-30, 0) to (10, -12) the path turns at the wall's end
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); _made.Add(wall); wall.transform.SetParent(root.transform, false);
            wall.transform.localScale = new Vector3(2f, 2f, 30f); wall.transform.position = far + new Vector3(0f, 1f, 3f);
            Physics.SyncTransforms();
            yield return null;
            var bounds = new Bounds(far, new Vector3(100f, 20f, 100f));
            var data = NavMeshBuilder.BuildNavMeshData(PlaceNav.Settings(), PlaceNav.Collect(bounds), bounds, Vector3.zero, Quaternion.identity);
            NavMesh.AddNavMeshData(data);
            yield return null;
            var walks = new (string Name, Vector3 From, Vector3 To, bool Other)[]
            {
                ("straight", far + new Vector3(-35f, 0f, -25f), far + new Vector3(35f, 0f, -25f), false),
                ("corner", far + new Vector3(-12f, 0f, 14f), far + new Vector3(12f, 0f, 14f), false),
                ("avoid", far + new Vector3(-35f, 0f, -35f), far + new Vector3(35f, 0f, -35f), true),
            };
            foreach (var (name, from, to, other) in walks)
                foreach (var channel in new[] { "S", "V" })
                {
                    var go = new GameObject("lag agent"); _made.Add(go); go.transform.position = from;
                    var a = go.AddComponent<NavMeshAgent>();
                    a.radius = 0.28f; a.height = 1.8f; a.speed = 3.2f; a.acceleration = 6f; a.angularSpeed = 360f; a.stoppingDistance = 0f; a.autoBraking = false;
                    a.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance; a.avoidancePriority = 50;
                    NavMeshAgent b = null;
                    if (other)
                    {
                        var gb = new GameObject("standing agent"); _made.Add(gb); gb.transform.position = Vector3.Lerp(from, to, 0.62f) + new Vector3(0f, 0f, 0.3f);
                        b = gb.AddComponent<NavMeshAgent>(); b.radius = 0.28f; b.height = 1.8f; b.speed = 0f; b.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance; b.avoidancePriority = 50;
                    }
                    yield return null;
                    Assert.That(a.isOnNavMesh, Is.True, name + ": on the NavMesh");
                    var planned = new NavMeshPath(); NavMesh.CalculatePath(a.transform.position, to, NavMesh.AllAreas, planned);
                    a.SetDestination(to);
                    var eye = go.AddComponent<Eye>(); eye.A = a; eye.B = b;
                    var cmd = new Dictionary<int, float>();
                    var len = 0f; for (var i = 1; i < planned.corners.Length; i++) len += Vector3.Distance(planned.corners[i - 1], planned.corners[i]);
                    // hold 3.2 until 55 % of the way (the corner and the standing agent come in the ramp's frames or just before)
                    float s = 3.2f; var phase = 0; var k = 0; var hold = 0;
                    while (k < 1200)
                    {
                        var f = k * 0.6180340f; f -= Mathf.Floor(f);
                        Time.captureDeltaTime = 0.03f + 0.04f * f;
                        yield return null;
                        k++;
                        var p = a.transform.position; var left = Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(to.x, 0f, to.z));
                        if (phase == 0 && left < len * 0.45f) phase = 1;
                        if (phase == 1) { s = Mathf.Max(0.8f, s - 0.12f); if (s <= 0.8f && ++hold > 15) { phase = 2; s = 2.4f; hold = 0; } }
                        else if (phase == 2 && ++hold > 15) { phase = 3; s = 1.2f; hold = 0; }
                        else if (phase == 3 && ++hold > 15) break;
                        a.speed = s;
                        if (channel == "V")
                        {
                            var d = a.desiredVelocity; d.y = 0f;
                            if (d.sqrMagnitude < 1e-6f) { d = a.velocity; d.y = 0f; }
                            if (d.sqrMagnitude > 1e-6f) a.velocity = d.normalized * s;
                        }
                        cmd[Time.frameCount] = s;
                        if (left < 0.05f) break;
                    }
                    Time.captureDeltaTime = 0f;
                    yield return null;
                    // the lag: per frame of the ramp and the step, the commanded frame the step's speed fits best
                    var hist = new Dictionary<int, int>(); var resid = new List<float>(); var worst = new List<string>();
                    var rows = eye.Rows;
                    for (var i = 1; i < rows.Count; i++)
                    {
                        var r = rows[i]; var sp = (r.At - rows[i - 1].At).magnitude / Mathf.Max(1e-4f, r.Dt);
                        if (!cmd.ContainsKey(r.F - 1) || !cmd.ContainsKey(r.F - 4)) continue;
                        if (Mathf.Abs(cmd[r.F - 1] - cmd[r.F - 4]) < 1e-4f) continue;   // (only where the command changes)
                        var bestJ = 0; var bestE = float.MaxValue;
                        for (var j = 0; j <= 4; j++) if (cmd.TryGetValue(r.F - j, out var c) && Mathf.Abs(sp - c) < bestE) { bestE = Mathf.Abs(sp - c); bestJ = j; }
                        hist[bestJ] = hist.TryGetValue(bestJ, out var n) ? n + 1 : 1; resid.Add(bestE);
                        if (bestE > 0.02f && worst.Count < 6) worst.Add($"f{r.F} step/dt {sp:0.000} vel {r.Vel:0.000} cmd j0..4 {string.Join("/", Enumerable.Range(0, 5).Select(j => cmd.TryGetValue(r.F - j, out var c) ? c.ToString("0.00") : "-"))} near {r.Near:0.00} lateral {Lateral(planned.corners, r.At):0.000}");
                    }
                    var lat = rows.Count > 0 ? rows.Max(r => Lateral(planned.corners, r.At)) : float.NaN;
                    var nearest = other && rows.Count > 0 ? rows.Min(r => r.Near) : float.NaN;
                    var end = rows.Count > 0 ? (rows[^1].At - new Vector3(to.x, 0f, to.z)).magnitude : float.NaN;
                    resid.Sort();
                    lines.Add($"{name} {channel}: frames {rows.Count}; lag fits {string.Join(", ", hist.OrderBy(h => h.Key).Select(h => $"{h.Key} frames x{h.Value}"))}; residual median {(resid.Count > 0 ? resid[resid.Count / 2] : float.NaN):0.0000} max {(resid.Count > 0 ? resid[^1] : float.NaN):0.0000} m/s; lateral off the planned path max {lat:0.000} m; nearest the standing agent {nearest:0.000} m; {end:0.000} m from the goal at the end; corners {planned.corners.Length}");
                    lines.AddRange(worst.Select(w => "    " + w));
                    Object.Destroy(go); if (b != null) Object.Destroy(b.gameObject);
                    yield return null;
                }
            var dir = System.IO.Path.Combine(Application.dataPath, "..", "test-results");
            System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllLines(System.IO.Path.Combine(dir, "agent_lag_probe.txt"), lines);
            foreach (var l in lines) Debug.Log("AgentLag: " + l);
        }
    }
}
