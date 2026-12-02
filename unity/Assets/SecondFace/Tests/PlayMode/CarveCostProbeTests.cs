using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Game;
using SecondFace.Game.Play;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>TEMP (relaunch 22, the carving design's cost probe, ruled 2026-12-02; never committed): in the town's own NavMesh (Shale,
    /// booted as the game boots), what a carving NavMeshObstacle of a fighter's agent's size costs: the frames until its carve is made
    /// and cleared (SamplePosition at its centre), the frame times then against the frames around, CalculatePath's time with 0 and 8
    /// carves, and the carved hole's radius round one obstacle (the nearest mesh point from its centre, and NavMesh.Raycast inwards from
    /// 16 directions). v2 (u27 read): cleared = the mesh's nearest point within 1 m lies under the centre within 1 cm (u27 asked within 5 cm
    /// of the original height and never saw it: the height after a re-carve is logged), off by disabling, by carving off, by destroying.
    /// Writes test-results/carve_cost_probe.txt.</summary>
    public class CarveCostProbeTests
    {
        private static string Stats(List<float> xs, float scale = 1000f, string unit = "ms")
        {
            if (xs.Count == 0) return "none";
            var o = xs.OrderBy(x => x).ToList();
            return $"n {o.Count} median {o[o.Count / 2] * scale:0.00} p90 {o[(int)(o.Count * 0.9f)] * scale:0.00} max {o[^1] * scale:0.00} {unit}";
        }

        /// <summary>The capsule's radius (ruled 2026-12-02): 2 x the agent's 0.28 - the bake's 0.30, so a mover's centre comes no nearer than
        /// 0.56 m, two bodies touching.</summary>
        private const float Capsule = 2f * 0.28f - 0.30f;

        private static NavMeshObstacle Obstacle(Vector3 at, List<GameObject> made)
        {
            var go = new GameObject("carve probe"); made.Add(go); go.transform.position = at;
            var o = go.AddComponent<NavMeshObstacle>();
            o.shape = NavMeshObstacleShape.Capsule; o.radius = Capsule; o.height = 1.8f; o.center = new Vector3(0f, 0.9f, 0f);
            o.carveOnlyStationary = false; o.carving = true; o.enabled = false;
            return o;
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator WhatACarveCosts()
        {
            LogAssert.ignoreFailingMessages = true;
            Bootstrap boot = null;
            yield return BootTests.Boot(x => boot = x);
            var walk = boot.Walkabout;
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            var lines = new List<string>(); var made = new List<GameObject>();
            var st = PlaceNav.Settings();
            lines.Add($"bake settings: agent radius {st.agentRadius:0.000} m, height {st.agentHeight:0.00}, climb {st.agentClimb:0.00}, slope {st.agentSlope:0}, voxel {(st.overrideVoxelSize ? st.voxelSize.ToString("0.000") : "default")}, tile {(st.overrideTileSize ? st.tileSize.ToString() : "default")}");
            // an open spot near the walker: 2.5 m of mesh to its nearest edge, 3 m from any agent
            var w = walk.Walker.transform.position; Vector3? spot = null;
            var agents = Object.FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None).Where(a => a.isActiveAndEnabled).ToList();
            for (var r = 3f; r < 30f && spot == null; r += 1.5f)
                for (var k = 0; k < 24 && spot == null; k++)
                {
                    var p = w + new Vector3(Mathf.Cos(k * 15f * Mathf.Deg2Rad), 0f, Mathf.Sin(k * 15f * Mathf.Deg2Rad)) * r;
                    if (!NavMesh.SamplePosition(p, out var h, 1f, NavMesh.AllAreas)) continue;
                    if (!NavMesh.FindClosestEdge(h.position, out var e, NavMesh.AllAreas) || e.distance < 2.5f) continue;
                    if (agents.Any(a => (a.transform.position - h.position).magnitude < 3f)) continue;
                    spot = h.position;
                }
            Assert.That(spot, Is.Not.Null, "an open spot near the walker");
            var P = spot.Value;
            lines.Add($"spot {P} (open: 2.5 m to the nearest edge)");
            var dts = new List<float>();
            for (var i = 0; i < 40; i++) { yield return null; dts.Add(Time.unscaledDeltaTime); }
            lines.Add($"frames with nothing changed: {Stats(dts)}");
            // one obstacle on and off, ten times: frames until made / cleared, the frame times of those frames
            var one = Obstacle(P, made);
            var toMake = new List<float>(); var toClear = new List<float>(); var makeDt = new List<float>(); var clearDt = new List<float>();
            var radii = new List<float>(); var nearest = new List<float>(); var clearHow = new List<string>();
            for (var rep = 0; rep < 10; rep++)
            {
                one.enabled = true;
                var f = 0;
                while (f < 120) { yield return null; f++; makeDt.Add(Time.unscaledDeltaTime); if (!NavMesh.SamplePosition(P, out _, 0.05f, NavMesh.AllAreas)) break; }
                toMake.Add(f);
                if (rep == 0)
                {
                    if (NavMesh.SamplePosition(P, out var nh, 3f, NavMesh.AllAreas)) nearest.Add(new Vector2(nh.position.x - P.x, nh.position.z - P.z).magnitude);
                    for (var k = 0; k < 16; k++)
                    {
                        var dir = new Vector3(Mathf.Cos(k * 22.5f * Mathf.Deg2Rad), 0f, Mathf.Sin(k * 22.5f * Mathf.Deg2Rad));
                        if (!NavMesh.SamplePosition(P + dir * 2f, out var src, 0.3f, NavMesh.AllAreas)) continue;
                        if (NavMesh.Raycast(src.position, P, out var rh, NavMesh.AllAreas)) radii.Add(new Vector2(rh.position.x - P.x, rh.position.z - P.z).magnitude);
                    }
                }
                // off three ways in turn: disabled, carving off, destroyed (and made again)
                var how = rep % 3; if (how == 0) one.enabled = false; else if (how == 1) one.carving = false; else { Object.Destroy(one.gameObject); }
                f = 0; var dy = float.NaN;
                while (f < 120) { yield return null; f++; clearDt.Add(Time.unscaledDeltaTime); if (NavMesh.SamplePosition(P, out var ch, 1f, NavMesh.AllAreas) && new Vector2(ch.position.x - P.x, ch.position.z - P.z).magnitude < 0.01f) { dy = ch.position.y - P.y; break; } }
                toClear.Add(f); clearHow.Add($"{(how == 0 ? "disabled" : how == 1 ? "carving off" : "destroyed")}:{f}f dy {dy * 1000f:0.0}mm");
                if (how == 1) { one.carving = true; one.enabled = false; }
                if (how == 2) one = Obstacle(P, made);
                for (var i = 0; i < 5; i++) yield return null;
            }
            lines.Add($"one obstacle (capsule r {Capsule:0.00}, h 1.8, carve, not only when stationary): frames until made {string.Join(",", toMake)}; until cleared {string.Join(",", toClear)} ({string.Join(", ", clearHow)})");
            lines.Add($"  frame times while making: {Stats(makeDt)}; while clearing: {Stats(clearDt)}");
            lines.Add($"  the hole round it: nearest mesh point from the centre {(nearest.Count > 0 ? nearest[0].ToString("0.000") : "none")} m; NavMesh.Raycast inwards from 16 directions: {Stats(radii, 1f, "m")} (min {(radii.Count > 0 ? radii.Min() : float.NaN):0.000}; ruled: 0.56 = 2 x 0.28)");
            // eight at once, a ring of 1.5 m round the spot (eight fighters), and CalculatePath across the ring with 0 and 8 carves
            var eight = new List<NavMeshObstacle>();
            for (var k = 0; k < 8; k++)
            {
                var at = P + new Vector3(Mathf.Cos(k * 45f * Mathf.Deg2Rad), 0f, Mathf.Sin(k * 45f * Mathf.Deg2Rad)) * 1.5f;
                if (NavMesh.SamplePosition(at, out var h, 0.5f, NavMesh.AllAreas)) eight.Add(Obstacle(h.position, made));
            }
            NavMesh.SamplePosition(P + new Vector3(-6f, 0f, 0.3f), out var aH, 2f, NavMesh.AllAreas); NavMesh.SamplePosition(P + new Vector3(6f, 0f, -0.3f), out var bH, 2f, NavMesh.AllAreas);
            var path = new NavMeshPath();
            float Paths() { var sw = System.Diagnostics.Stopwatch.StartNew(); for (var i = 0; i < 200; i++) NavMesh.CalculatePath(aH.position, bH.position, NavMesh.AllAreas, path); return (float)sw.Elapsed.TotalMilliseconds * 1000f / 200f; }
            var p0 = Paths(); var c0 = path.corners.Length; var s0 = path.status;
            var m8 = new List<float>(); var c8 = new List<float>(); var fm = 0; var fc = 0;
            foreach (var o in eight) o.enabled = true;
            while (fm < 120) { yield return null; fm++; m8.Add(Time.unscaledDeltaTime); if (eight.All(o => !NavMesh.SamplePosition(o.transform.position, out _, 0.05f, NavMesh.AllAreas))) break; }
            var p8 = Paths(); var cc8 = path.corners.Length; var s8 = path.status;
            foreach (var o in eight) o.enabled = false;
            while (fc < 120) { yield return null; fc++; c8.Add(Time.unscaledDeltaTime); if (eight.All(o => NavMesh.SamplePosition(o.transform.position, out var ch, 1f, NavMesh.AllAreas) && new Vector2(ch.position.x - o.transform.position.x, ch.position.z - o.transform.position.z).magnitude < 0.01f)) break; }
            lines.Add($"eight obstacles at once (a 1.5 m ring): frames until all made {fm}, until all cleared {fc}; frame times while making {Stats(m8)}, while clearing {Stats(c8)}");
            lines.Add($"CalculatePath across the ring (12 m): {p0:0.0} us a call with no carve ({c0} corners, {s0}); {p8:0.0} us with the eight carves ({cc8} corners, {s8})");
            foreach (var g in made) if (g != null) Object.Destroy(g);
            yield return null;
            var dir2 = System.IO.Path.Combine(Application.dataPath, "..", "test-results");
            System.IO.Directory.CreateDirectory(dir2);
            System.IO.File.WriteAllLines(System.IO.Path.Combine(dir2, "carve_cost_probe.txt"), lines);
            foreach (var l in lines) Debug.Log("CarveCost: " + l);
        }
    }
}
