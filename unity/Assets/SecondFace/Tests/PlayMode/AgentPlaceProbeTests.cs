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
    /// <summary>TEMP (relaunch 20 q8b, never committed; PROPOSED 2026-11-28 ~21:12Z): q8 with every frame whose step passes |v| x dt by more
    /// than 2 float steps written out (u8: 6 of 12 runs, up to 4,238 steps). Was relaunch 19's q8 (ruled ~20:20Z): the distribution of a bare NavMeshAgent's own overshoot of
    /// its speed, for PartyTests' "no speed past the top" check: the follower's settings (radius 0.28, speed 3.2, acceleration 6.0, angular
    /// 360, stopping 0.3, low-quality avoidance, priority 70), none of our code on it, on a flat NavMesh with walls for corners; sent again
    /// every 6 frames with the slot's wobble as PartyFollowers.Send does; frame times 0.03-0.07 s (Time.captureDeltaTime); jog only and
    /// walk/jog switched; at 130 m and 700 m from the origin; three repeats each. Per frame: |v| / 3.2 (the test's top: the agent's speed or
    /// the jog, whichever is more), the step against |v| x dt in float steps (the placement check's basis), nextPosition off the body.</summary>
    public class AgentPlaceProbeTests
    {
        private readonly List<GameObject> _made = new();
        [UnityTearDown] public IEnumerator CleanUp() { foreach (var g in _made) if (g != null) Object.Destroy(g); _made.Clear(); NavMesh.RemoveAllNavMeshData(); Time.captureDeltaTime = 0f; yield return null; }

        private sealed class Watch : MonoBehaviour
        {
            public NavMeshAgent A;
            public readonly List<(float Over, float Dt, float Corner)> Fast = new();   // (|v|/3.2 - 1, dt, the corner's distance) where |v| > 3.1
            public float MaxPlace = float.NegativeInfinity, MaxNext;
            public int Frames;
            public readonly List<string> Odd = new(); public bool SentNow, SpeedNow; public Vector3 Dest; private Vector3 _lastV; private float _lastDv;
            private Vector3 _last; private bool _have;
            private static float Spacing(float v) => v < 1e-30f ? 0f : Mathf.Pow(2f, Mathf.Floor(Mathf.Log(v, 2f)) - 23f);
            private void LateUpdate()
            {
                var p = transform.position;
                if (_have && A != null && A.enabled)
                {
                    var d = p - _last; d.y = 0f;
                    var v = A.velocity; v.y = 0f;
                    var u = Spacing(Mathf.Max(Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)), Mathf.Max(Mathf.Abs(_last.x), Mathf.Abs(_last.z))));
                    Frames++;
                    if (v.magnitude > 3.1f) { var c = A.steeringTarget - p; c.y = 0f; Fast.Add((v.magnitude / 3.2f - 1f, Time.deltaTime, c.magnitude)); }
                    MaxPlace = Mathf.Max(MaxPlace, (d.magnitude - v.magnitude * Time.deltaTime) / u);
                    var ex = (d.magnitude - v.magnitude * Time.deltaTime) / u;
                    if (ex > 2f && Odd.Count < 40)
                    {
                        var dv = A.desiredVelocity; dv.y = 0f; var to = Dest - p; to.y = 0f;
                        Odd.Add($"frame {Time.frameCount} dt {Time.deltaTime * 1000f:0.0} ms: step {d.magnitude * 1000f:0.000} mm, |v| {v.magnitude:0.0000} (last {_lastV.magnitude:0.0000}), |dv| {dv.magnitude:0.0000} (last {_lastDv:0.0000}), |v| x dt {v.magnitude * Time.deltaTime * 1000f:0.000} mm, last |v| x dt {_lastV.magnitude * Time.deltaTime * 1000f:0.000} mm, over {ex:0.0} steps; "
                                + $"remaining {(A.hasPath ? A.remainingDistance : float.NaN):0.000}, hasPath {A.hasPath}, pending {A.pathPending}, sent {SentNow}, speed set {SpeedNow} ({A.speed:0.0}), to the destination {to.magnitude:0.000} m, step vs v {(v.sqrMagnitude > 1e-8f && d.sqrMagnitude > 1e-12f ? Vector3.Angle(d, v) : float.NaN):0.0} deg, step vs last v {(_lastV.sqrMagnitude > 1e-8f && d.sqrMagnitude > 1e-12f ? Vector3.Angle(d, _lastV) : float.NaN):0.0} deg");
                    }
                    var n = A.nextPosition - p; n.y = 0f; MaxNext = Mathf.Max(MaxNext, n.magnitude);
                }
                _last = p; _have = true;
                if (A != null) { _lastV = A.velocity; _lastV.y = 0f; var dd = A.desiredVelocity; dd.y = 0f; _lastDv = dd.magnitude; }
                SentNow = false; SpeedNow = false;
            }
        }

        private static float Q(List<float> s, float q) => s.Count == 0 ? float.NaN : s[Mathf.Clamp(Mathf.RoundToInt(q * (s.Count - 1)), 0, s.Count - 1)];

        [UnityTest, Timeout(1800000)]
        public IEnumerator TheAgentsOwnOvershoot()
        {
            var lines = new List<string>();
            var all = new List<float>();
            var maxima = new List<float>();
            foreach (var far in new[] { new Vector3(130f, 0f, -130f), new Vector3(700f, 0f, 700f) })
            {
                NavMesh.RemoveAllNavMeshData();
                // (relaunch 20: the floor and walls under a root registered as the world's own geometry, since the NavMesh is built from that
                // alone (NavSources (a)); loose primitives gave an empty mesh in u6: "Failed to create agent ... not close enough to the NavMesh")
                var root = new GameObject("q8 ground"); _made.Add(root); PlaceNav.WorldGeometry(root.transform);
                var ground = GameObject.CreatePrimitive(PrimitiveType.Cube); _made.Add(ground); ground.transform.SetParent(root.transform, false);
                ground.transform.localScale = new Vector3(90f, 1f, 90f); ground.transform.position = far + new Vector3(0f, -0.5f, 0f);
                foreach (var (at, size) in new[] { (new Vector3(5f, 1f, 0f), new Vector3(2f, 2f, 10f)), (new Vector3(-12f, 1f, 14f), new Vector3(12f, 2f, 2f)),
                                                   (new Vector3(16f, 1f, -14f), new Vector3(2f, 2f, 14f)), (new Vector3(-16f, 1f, -10f), new Vector3(8f, 2f, 2f)) })
                {
                    var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); _made.Add(wall); wall.transform.SetParent(root.transform, false);
                    wall.transform.localScale = size; wall.transform.position = far + at;
                }
                Physics.SyncTransforms();
                yield return null;
                var bounds = new Bounds(far, new Vector3(100f, 20f, 100f));
                var data = NavMeshBuilder.BuildNavMeshData(PlaceNav.Settings(), PlaceNav.Collect(bounds), bounds, Vector3.zero, Quaternion.identity);
                var inst = NavMesh.AddNavMeshData(data);
                yield return null;
                foreach (var switched in new[] { false, true })
                    for (var rep = 0; rep < 3; rep++)
                    {
                        var go = new GameObject("bare agent"); _made.Add(go);
                        go.transform.position = far + new Vector3(-30f, 0f, 0.5f + rep);
                        var a = go.AddComponent<NavMeshAgent>();
                        a.radius = 0.28f; a.height = 1.8f; a.speed = 3.2f; a.acceleration = 6f; a.angularSpeed = 360f; a.stoppingDistance = 0.3f; a.autoBraking = true;
                        a.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance; a.avoidancePriority = 70;
                        yield return null;
                        Assert.That(a.isOnNavMesh, Is.True, far + ": on the NavMesh");
                        var w = go.AddComponent<Watch>(); w.A = a;
                        var ends = new[] { far + new Vector3(30f, 0f, 0.5f), far + new Vector3(-30f, 0f, -20f), far + new Vector3(25f, 0f, 30f), far + new Vector3(-28f, 0f, 25f), far + new Vector3(28f, 0f, -28f) };
                        for (var k = 0; k < 3000; k++)
                        {
                            var f = (k + 1000 * rep) * 0.6180340f; f -= Mathf.Floor(f);
                            Time.captureDeltaTime = 0.03f + 0.04f * f;
                            if (k % 6 == 0)
                            {
                                if (switched) { var sp = (k / 120) % 2 == 0 ? 3.2f : 1.4f; if (sp != a.speed) w.SpeedNow = true; a.speed = sp; }
                                var to = ends[(k / 350 + rep) % ends.Length] + new Vector3(Mathf.Sin(k * 0.05f) * 0.6f, 0f, Mathf.Cos(k * 0.07f) * 0.6f);
                                a.SetDestination(to); w.SentNow = true; w.Dest = to;
                            }
                            yield return null;
                        }
                        Time.captureDeltaTime = 0f;
                        var over = w.Fast.Select(x => x.Over).OrderBy(x => x).ToList();
                        var mx = over.Count > 0 ? over[over.Count - 1] : float.NaN;
                        maxima.Add(mx); all.AddRange(over);
                        var bins = new List<string>();
                        for (var b = 0; b < 4; b++)
                        {
                            float lo = 0.03f + 0.01f * b, hi = lo + 0.01f;
                            var inBin = w.Fast.Where(x => x.Dt >= lo && x.Dt < hi).Select(x => x.Over).ToList();
                            bins.Add($"dt {lo:0.00}-{hi:0.00}: n {inBin.Count} max {(inBin.Count > 0 ? inBin.Max() : float.NaN):0.000000}");
                        }
                        var nearCorner = w.Fast.Where(x => x.Corner < 2f).Select(x => x.Over).ToList();
                        lines.Add($"at {far} {(switched ? "walk/jog switched" : "jog only")} rep {rep}: {w.Frames} frames, {over.Count} at |v| > 3.1; |v|/3.2 - 1: p50 {Q(over, 0.5f):0.000000} p99 {Q(over, 0.99f):0.000000} p99.9 {Q(over, 0.999f):0.000000} max {mx:0.000000}; within 2 m of a corner n {nearCorner.Count} max {(nearCorner.Count > 0 ? nearCorner.Max() : float.NaN):0.000000}; " +
                                  $"over 3.2: {over.Count(x => x > 0f)} frames; step - |v| x dt max {w.MaxPlace:0.00} float steps; nextPosition off the body max {w.MaxNext:0.0000000} m; " + string.Join("; ", bins));
                        foreach (var o in w.Odd) lines.Add("    ODD " + o);
                        Object.Destroy(go);
                        yield return null;
                    }
                inst.Remove();
                yield return null;
            }
            all.Sort();
            lines.Add($"ALL: {all.Count} frames at |v| > 3.1; |v|/3.2 - 1 p50 {Q(all, 0.5f):0.000000} p99 {Q(all, 0.99f):0.000000} p99.9 {Q(all, 0.999f):0.000000} max {(all.Count > 0 ? all[all.Count - 1] : float.NaN):0.000000}; " +
                      $"the repeats' maxima: {string.Join(", ", maxima.Select(m => m.ToString("0.000000")))} (spread {(maxima.Count > 0 ? maxima.Max() - maxima.Min() : float.NaN):0.000000})");
            Debug.Log("AGENT PLACE PROBE\n" + string.Join("\n", lines));
            System.IO.File.WriteAllLines(System.IO.Path.Combine(Application.dataPath, "..", "test-results", "agent_place_probe.txt"), lines);
        }
    }
}
