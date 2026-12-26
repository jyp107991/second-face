using System.Collections;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.World;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SecondFace.Tests
{
    /// <summary>
    /// The sea and the river in the streamed world (step 22): the streamer lays each chunk's water sheet with its ground;
    /// captured on the shore by the city, on the river's bank in the Wet and where it falls, and at its mouth, from the
    /// game camera and from mid range (`world_water_shore`, `world_water_river`, `world_water_falls`,
    /// `world_water_mouth`, `_mid`); the sheet is not drawn while the view is under the ground.
    /// </summary>
    public class WorldWaterPlayTests : IPrebuildSetup
    {
        public void Setup()
        {
#if UNITY_EDITOR
            EditorApplication.ExecuteMenuItem("Second Face/Build terrain layers");
            EditorApplication.ExecuteMenuItem("Second Face/Build sky assets");
            EditorApplication.ExecuteMenuItem("Second Face/Build scatter catalog");
            EditorApplication.ExecuteMenuItem("Second Face/Build detail meshes");
#endif
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            WorldView.SetUnderground(false);
            foreach (var s in Object.FindObjectsByType<WorldStreamer>(FindObjectsSortMode.None)) Object.Destroy(s.gameObject);
            foreach (var t in Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None)) Object.Destroy(t.transform.root.gameObject);
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) Object.Destroy(c.gameObject);
            foreach (var w in Object.FindObjectsByType<WorldService>(FindObjectsSortMode.None)) Object.Destroy(w.gameObject);
            foreach (var s in Object.FindObjectsByType<SkyController>(FindObjectsSortMode.None)) Object.Destroy(s.gameObject);
            var props = GameObject.Find("Props"); if (props != null) Object.Destroy(props);
            yield return null;
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator TheSeaAndTheRiverLieInTheWorld()
        {
#if UNITY_EDITOR
            var layers = AssetDatabase.LoadAssetAtPath<BiomeLayerSet>("Assets/SecondFace/Terrain/BiomeLayers.asset");
            var profile = AssetDatabase.LoadAssetAtPath<SkyProfile>("Assets/SecondFace/Sky/SkyProfile.asset");
            var catalog = AssetDatabase.LoadAssetAtPath<ScatterCatalog>("Assets/SecondFace/World/ScatterCatalog.asset");
            var details = AssetDatabase.LoadAssetAtPath<DetailSet>("Assets/SecondFace/World/DetailSet.asset");
#else
            BiomeLayerSet layers = null; SkyProfile profile = null; ScatterCatalog catalog = null; DetailSet details = null;
#endif
            Assert.That(layers.Water, Is.Not.Null, "the water material (Second Face/Build terrain layers)");
            var world = new GameObject("World").AddComponent<WorldService>();
            yield return world.Load();
            Assert.That(world.Ready, Is.True, world.Error);
            var go = new GameObject("Streamer");
            var streamer = go.AddComponent<WorldStreamer>();
            streamer.World = world; streamer.Layers = layers; streamer.Catalog = catalog; streamer.Details = details;
            yield return streamer.Prewarm();

            var skyGo = new GameObject("Sky");
            var clock = skyGo.AddComponent<TimeService>(); clock.Paused = true; clock.SetHour(10.5);
            var sky = skyGo.AddComponent<SkyController>();
            sky.Clock = clock; sky.World = world; sky.Profile = profile; sky.Force = WeatherKind.Clear;

            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera"; cam.fieldOfView = 35f; cam.nearClipPlane = 0.5f; cam.farClipPlane = 3000f;
            cam.clearFlags = CameraClearFlags.Skybox;

            // the shore west of the city: the first dry ground from the sea, a little out to sea
            var city = world.Layout.Places["meridian"];
            float sz = city.Centre[1] + 300f, sx = 0f;
            while (world.Gen.Natural(sx, sz) < 0f) sx += 4f;
            yield return Visit(world, streamer, cam, sky, "world_water_shore", new Vector3(sx - 12f, 0, sz));
            // the river: on its bank in the flat of the Wet, where it falls towards the coast, and its mouth
            var river = world.Gen.Rivers[0];
            Vector3 Bank(float s, float off)
            {
                var (x, z) = river.PointAt(s);
                var (x2, z2) = river.PointAt(s + 20f);
                var d = new Vector2(x2 - x, z2 - z).normalized;
                return new Vector3(x - d.y * off, 0, z + d.x * off);
            }
            yield return Visit(world, streamer, cam, sky, "world_water_river", Bank(3000f, river.Half - 8f));
            yield return Visit(world, streamer, cam, sky, "world_water_falls", Bank(7600f, river.Half - 8f));
            yield return Visit(world, streamer, cam, sky, "world_water_mouth", Bank(11400f, 0f));

            // under the ground the sheet is not drawn, and comes back with the surface
            var water = streamer.Built.Select(c => streamer.TerrainAt(c.cx, c.cz).transform.Find(ChunkTerrain.WaterName)).Where(t => t != null)
                .Select(t => t.GetComponent<MeshRenderer>()).Where(r => r.enabled).ToList();
            Assert.That(water, Is.Not.Empty);
            WorldView.SetUnderground(true);
            Assert.That(water.All(r => !r.enabled), Is.True, "water drawn under the ground");
            WorldView.SetUnderground(false);
            Assert.That(water.All(r => r.enabled), Is.True, "water back with the surface");
        }

        /// <summary>Nobody walks where the water is over their knees: from a shore there is no way out onto the sea's bed, and across the river
        /// one goes by the road's ford and not beside it.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator NobodyWalksUnderTheWater()
        {
#if UNITY_EDITOR
            var layers = AssetDatabase.LoadAssetAtPath<BiomeLayerSet>("Assets/SecondFace/Terrain/BiomeLayers.asset");
#else
            BiomeLayerSet layers = null;
#endif
            var world = new GameObject("World").AddComponent<WorldService>();
            yield return world.Load();
            Assert.That(world.Ready, Is.True, world.Error);
            var streamer = new GameObject("Streamer").AddComponent<WorldStreamer>();
            streamer.World = world; streamer.Layers = layers;
            var nav = new GameObject("WorldNav").AddComponent<WorldNav>();
            nav.Streamer = streamer; nav.Size = 240f;
            var walker = new GameObject("Walker").transform; walker.SetParent(nav.transform, true);
            float Under(float x, float z) => world.Water.LevelAt(x, z).level - Height(streamer, x, z);

            // the shore west of the city: dry ground, and the bed well out
            var city = world.Layout.Places["meridian"];
            float sz = city.Centre[1] + 300f, sx = 0f;
            while (world.Gen.Natural(sx, sz) < 1f) sx += 2f;
            yield return Ground(world, streamer, nav, walker, sx, sz);
            int deep = 0, dry = 0;
            for (var x = sx - 60f; x < sx + 30f; x += 3f)
                for (var z = sz - 45f; z <= sz + 45f; z += 9f)
                {
                    var under = Under(x, z); var on = NavMesh.SamplePosition(WorldOrigin.ToUnity(new Vector3(x, Height(streamer, x, z), z)), out _, 0.6f, NavMesh.AllAreas);
                    if (under > WorldWater.Wade + 0.6f) { deep++; Assert.That(on, Is.False, $"the bed {under:0.0} m under the sea is walked on at {x:0}, {z:0}"); }
                    if (under < 0f && on) dry++;
                }
            Debug.Log($"WorldWaterPlayTests: the shore at {sx:0}, {sz:0}: {deep} points of the deep, none walked on; {dry} of the land are");
            Assert.That(deep, Is.GreaterThan(20)); Assert.That(dry, Is.GreaterThan(20));

            // a road straight over the river: its two banks, and the middle of its ford
            var fords = Fords(world).Where(f => f.Way == "riverdock-meridian" && Vector2.Distance(f.Points[0], f.Points[^1]) < 200f).ToList();
            Assert.That(fords, Is.Not.Empty, "a road straight over the river");
            var (a, b) = (fords[0].Points[0], fords[0].Points[^1]); var mid = (a + b) / 2f;
            yield return Ground(world, streamer, nav, walker, mid.x, mid.y);
            Vector3 On(Vector2 p) { Assert.That(NavMesh.SamplePosition(WorldOrigin.ToUnity(new Vector3(p.x, Height(streamer, p.x, p.y), p.y)), out var hit, 4f, NavMesh.AllAreas), Is.True, $"ground at {p}"); return hit.position; }
            var path = new NavMeshPath(); NavMesh.CalculatePath(On(a), On(b), NavMesh.AllAreas, path);
            // (in one search the engine came back with part of a way here, 170 m on one mesh, while EveryFordIsWalkedFromBankToBank walks the
            // same ford in two pieces: whether the ground is cut or the search gave up is told by asking on from where it ended)
            var way = DeepWater.Way(On(a), On(b), out var stop, out var asked); var at = WorldOrigin.ToWorld(stop);
            var said = $"over the river from {a} to {b}: one search {path.status}, {path.corners.Length} corners; asked {asked} times, ended at {at.x:0.0}, {at.z:0.0}, {Vector3.Distance(stop, On(b)):0.0} m from the other bank, " +
                       $"{Under(at.x, at.z):0.00} m deep, deep water there: {DeepWater.At(stop, true)}; {NavMesh.CalculateTriangulation().indices.Length / 3} triangles of walkable mesh";
            Debug.Log("WorldWaterPlayTests: " + said);
            Assert.That(way, Is.True, said);
            var most = 0f; foreach (var c in path.corners) { var w = WorldOrigin.ToWorld(c); most = Mathf.Max(most, Under(w.x, w.z)); }
            Assert.That(most, Is.LessThan(WorldWater.Wade + 0.3f), "by the ford");
            var beside = 0;
            for (var x = mid.x - 60f; x <= mid.x + 60f; x += 6f)
                for (var z = mid.y - 60f; z <= mid.y + 60f; z += 6f)
                    if (Under(x, z) > WorldWater.Wade + 0.6f) { beside++; Assert.That(NavMesh.SamplePosition(WorldOrigin.ToUnity(new Vector3(x, Height(streamer, x, z), z)), out _, 0.6f, NavMesh.AllAreas), Is.False, $"the river's bed is walked on at {x:0}, {z:0}"); }
            Assert.That(beside, Is.GreaterThan(10));
            // what a tap answers: over the river by the ford there is a way; into the river beside it, the water is too deep
            Assert.That(DeepWater.Stops(On(a), On(b)), Is.False, "over by the ford");
            var side = new Vector2(-(b - a).y, (b - a).x).normalized; var stopped = 0;
            for (var off = 14f; off <= 40f; off += 4f)
                foreach (var p in new[] { mid + side * off, mid - side * off })
                    if (Under(p.x, p.y) > WorldWater.Wade + 0.6f) { stopped++; Assert.That(DeepWater.Stops(On(a), WorldOrigin.ToUnity(new Vector3(p.x, Height(streamer, p.x, p.y), p.y))), Is.True, $"into the river at {p}"); }
            Assert.That(stopped, Is.GreaterThan(3));
        }

        /// <summary>Every road and track that goes over the river is walked over it, from the dry ground of one bank to that of the other: on
        /// the walkable mesh, no deeper than the knees, with no detour, and a tap ahead is a way and not deep water. (The long ones, that go
        /// down the river's bed, in pieces; all are looked at before the test says no.)</summary>
        [UnityTest, Timeout(2400000)]
        public IEnumerator EveryFordIsWalkedFromBankToBank()
        {
#if UNITY_EDITOR
            var layers = AssetDatabase.LoadAssetAtPath<BiomeLayerSet>("Assets/SecondFace/Terrain/BiomeLayers.asset");
#else
            BiomeLayerSet layers = null;
#endif
            var world = new GameObject("World").AddComponent<WorldService>();
            yield return world.Load();
            Assert.That(world.Ready, Is.True, world.Error);
            var streamer = new GameObject("Streamer").AddComponent<WorldStreamer>();
            streamer.World = world; streamer.Layers = layers;
            var nav = new GameObject("WorldNav").AddComponent<WorldNav>();
            nav.Streamer = streamer; nav.Size = 240f;
            var walker = new GameObject("Walker").transform; walker.SetParent(nav.transform, true);
            var fords = Fords(world); var wrong = new System.Collections.Generic.List<string>();
            Assert.That(fords.Count, Is.GreaterThan(4), "ways over the river");
            const int Piece = 45;   // (90 m: a piece and the ground to either side of it are on one walkable mesh)
            foreach (var (way, points) in fords)
            {
                float deepest = float.MinValue, walked = 0f; var bad = wrong.Count;
                for (var k = 0; k < points.Count - 1; k += Piece)
                {
                    var end = Mathf.Min(k + Piece, points.Count - 1); var mid = points[(k + end) / 2]; var what = $"{way} at {mid.x:0}, {mid.y:0}";
                    yield return Ground(world, streamer, nav, walker, mid.x, mid.y);
                    bool On(Vector2 p, out Vector3 at)
                    {
                        var on = NavMesh.SamplePosition(WorldOrigin.ToUnity(new Vector3(p.x, Height(streamer, p.x, p.y), p.y)), out var hit, 3f, NavMesh.AllAreas); at = hit.position; return on;
                    }
                    if (!On(points[k], out var from) || !On(points[end], out var to)) { wrong.Add(what + ": the way itself is not walked on"); continue; }
                    var path = new NavMeshPath(); NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path);
                    float most = float.MinValue, length = 0f;
                    for (var i = 0; i + 1 < path.corners.Length; i++)
                    {
                        var l = Vector3.Distance(path.corners[i], path.corners[i + 1]); length += l;
                        for (var s = 0f; s <= l; s += 1f)
                        {
                            var w = WorldOrigin.ToWorld(Vector3.MoveTowards(path.corners[i], path.corners[i + 1], s));
                            most = Mathf.Max(most, world.Water.LevelAt(w.x, w.z).level - Height(streamer, w.x, w.z));
                        }
                    }
                    deepest = Mathf.Max(deepest, most); walked += length;
                    if (path.status != NavMeshPathStatus.PathComplete) wrong.Add(what + ": no way on");
                    else if (most > WorldWater.Wade + 0.1f) wrong.Add($"{what}: {most:0.00} m deep");
                    else if (length > (end - k) * 2f * 1.3f + 6f) wrong.Add($"{what}: {length:0} m round for {(end - k) * 2} m");
                    else if (DeepWater.Stops(from, to)) wrong.Add(what + ": a tap ahead is answered as too deep");
                }
                Debug.Log($"WorldWaterPlayTests: the ford of {way}, {points[0].x:0}, {points[0].y:0} to {points[^1].x:0}, {points[^1].y:0}, {(points.Count - 1) * 2} m: {walked:0} m walked, {deepest:0.00} m deep at most, {wrong.Count - bad} wrong");
            }
            Assert.That(wrong, Is.Empty, string.Join("; ", wrong));
        }

        /// <summary>Where a road or a track goes over the river: the way, and its points every 2 m from the dry ground before the river to that
        /// after it (one for ways that go over together).</summary>
        private static System.Collections.Generic.List<(string Way, System.Collections.Generic.List<Vector2> Points)> Fords(WorldService world)
        {
            var river = world.Gen.Rivers[0]; var all = new System.Collections.Generic.List<(string Way, System.Collections.Generic.List<Vector2> Points)>();
            foreach (var w in world.Layout.Roads)
            {
                var wade = new System.Collections.Generic.List<Vector2>(); var over = false; var last = new Vector2(w.Points[0][0], w.Points[0][1]);
                for (var i = 0; i + 1 < w.Points.Count; i++)
                {
                    var p = new Vector2(w.Points[i][0], w.Points[i][1]); var q = new Vector2(w.Points[i + 1][0], w.Points[i + 1][1]);
                    for (var s = 0f; s < Vector2.Distance(p, q); s += 2f)
                    {
                        var at = Vector2.MoveTowards(p, q, s); var (d, along, _, _) = river.Nearest(at.x, at.y);
                        if (d < river.HalfAt(along) + 14f) { if (wade.Count == 0) wade.Add(last); wade.Add(at); over |= d < 3f; }   // (over its middle, not along its bank)
                        else if (wade.Count > 0)
                        {
                            wade.Add(at); var mid = wade[wade.Count / 2];
                            if (over && !all.Any(f => Vector2.Distance(f.Points[f.Points.Count / 2], mid) < 30f)) all.Add((w.Id, wade));
                            wade = new System.Collections.Generic.List<Vector2>(); over = false;
                        }
                        last = at;
                    }
                }
            }
            return all;
        }

        private static float Height(WorldStreamer streamer, float x, float z)
        {
            var (cx, cz) = WorldGrid.ChunkAt(x, z); var t = streamer.TerrainAt(cx, cz); var at = WorldOrigin.ToUnity(new Vector3(x, 0f, z));
            return WorldOrigin.ToWorld(new Vector3(at.x, t.SampleHeight(at) + t.transform.position.y, at.z)).y;
        }

        /// <summary>The world's ground and the walkable mesh made round a point.</summary>
        private static IEnumerator Ground(WorldService world, WorldStreamer streamer, WorldNav nav, Transform walker, float x, float z)
        {
            world.Focus = WorldOrigin.ToUnity(new Vector3(x, 0f, z));
            var t0 = Time.realtimeSinceStartup;
            while (!WorldGrid.Around(x, z, 1).All(c => streamer.IsBuilt(c.cx, c.cz)) && Time.realtimeSinceStartup - t0 < 240f) yield return null;
            Assert.That(WorldGrid.Around(x, z, 1).All(c => streamer.IsBuilt(c.cx, c.cz)), Is.True, "the ground built");
            walker.position = WorldOrigin.ToUnity(new Vector3(x, Height(streamer, x, z), z));
            nav.Target = walker;
            yield return null; yield return null;
            while (!nav.Settled && Time.realtimeSinceStartup - t0 < 240f) yield return null;
            Assert.That(nav.Settled, Is.True, "the walkable mesh built");
        }

        private static IEnumerator Visit(WorldService world, WorldStreamer streamer, Camera cam, SkyController sky, string name, Vector3 at)
        {
            world.Focus = at;
            var (fx, fz) = WorldGrid.ChunkAt(at.x, at.z);
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 240f)
            {
                var near = WorldGrid.Around(at.x, at.z, 1).All(c => streamer.IsBuilt(c.cx, c.cz));
                if (near && streamer.Spawner != null && streamer.Spawner.Idle && WorldGrid.Around(at.x, at.z, 1).All(c => streamer.Spawner.IsShown(c.cx, c.cz))) break;
                yield return null;
            }
            Assert.That(WorldGrid.Around(at.x, at.z, 1).All(c => streamer.IsBuilt(c.cx, c.cz)), Is.True, $"{name}: ground not built after {Time.realtimeSinceStartup - t0:0} s");
            var terrain = streamer.TerrainAt(fx, fz);
            var sheet = terrain.transform.Find(ChunkTerrain.WaterName);
            Assert.That(sheet != null && sheet.GetComponent<MeshRenderer>().enabled, Is.True, $"{name}: no water on the chunk");
            var mesh = sheet.GetComponent<MeshFilter>().sharedMesh;
            var (level, byRiver, _, _) = world.Water.LevelAt(at.x, at.z);
            at.y = Mathf.Max(level, terrain.SampleHeight(at) + terrain.transform.position.y);
            world.Focus = at;
            sky.Apply();
            for (var i = 0; i < 10; i++) yield return null;
            Debug.Log($"WorldWaterPlayTests: {name}: level {level:0.00} m ({(byRiver ? "river" : "sea")}), sheet {mesh.vertexCount} vertices, {mesh.triangles.Length / 3} triangles; last write {string.Join(", ", ChunkTerrain.LastApplyMs.Select(kv => $"{kv.Key} {kv.Value:0.0}"))}");
            cam.transform.rotation = Quaternion.Euler(50f, 30f, 0f);
            cam.transform.position = at - cam.transform.rotation * Vector3.forward * 55f;
            yield return null;
            yield return ScreenshotTests.Capture(name, 1920, 1080);
            cam.transform.rotation = Quaternion.Euler(35f, 30f, 0f);
            cam.transform.position = at - cam.transform.rotation * Vector3.forward * 220f;
            yield return null;
            yield return ScreenshotTests.Capture(name + "_mid", 1920, 1080);
        }
    }
}
