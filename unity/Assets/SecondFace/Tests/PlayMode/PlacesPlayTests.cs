using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Inventory;
using SecondFace.Core.Scene;
using SecondFace.Core.World;
using SecondFace.Game;
using SecondFace.Game.Play;
using SecondFace.Game.UI;
using SecondFace.Game.World;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
#if UNITY_EDITOR
using UnityEditor;
#endif
using Object = UnityEngine.Object;

namespace SecondFace.Tests
{
    /// <summary>
    /// Every place of the story and every map it holds (Core <see cref="PlaceWorks.Ids"/>, <see cref="PlaceCells"/>), and the
    /// ruins, as they were built (Second Face/Build places) and stand in the streamed world: each map's spawns are on the game's
    /// NavMesh and everything the story puts on it is walked to, what the map says it is (<see cref="PlaceCells.MapAt"/>), and
    /// what lies under the ground takes the surface away. Each is captured by the game's own camera (28°, over the arrival and
    /// over the middle of its life as far back as the rig goes) at noon and at night (`place_&lt;map&gt;_&lt;view&gt;_&lt;hour&gt;.jpg`),
    /// and measured into `places.csv` beside the captures: draws, batches and triangles of the view, the walkable area, the
    /// prefab's size and the seconds it took to build (built.json). SF_PLACES_SHOTS narrows it to the places it names.
    ///
    /// And the ways between a place's maps, in the game itself: walking into one goes to the map it leads to, once.
    /// </summary>
    public class PlacesPlayTests : IPrebuildSetup
    {
        /// <summary>What the tour stands on, in one launch: the ground, the sky, what grows, the places that changed,
        /// what the game reads of the world and its words.</summary>
        public void Setup()
        {
#if UNITY_EDITOR
            EditorApplication.ExecuteMenuItem("Second Face/Build terrain layers");
            EditorApplication.ExecuteMenuItem("Second Face/Build sky assets");
            EditorApplication.ExecuteMenuItem("Second Face/Build scatter catalog");
            EditorApplication.ExecuteMenuItem("Second Face/Build detail meshes");
            EditorApplication.ExecuteMenuItem("Second Face/Build places");
            EditorApplication.ExecuteMenuItem("Second Face/Build world assets");
            EditorApplication.ExecuteMenuItem("Second Face/Build localization");
#endif
        }

        /// <summary>What cannot be reached on purpose (a cage; as Core's own walk has it).</summary>
        private static readonly HashSet<string> Shut = new() { "overpass spot cage", "overpass npc npc_sh_07" };

        [UnitySetUp]
        public IEnumerator Clean() => BootTests.Clear();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (var w in Object.FindObjectsByType<WorldNav>(FindObjectsSortMode.None)) Object.Destroy(w.gameObject);
            yield return BootTests.Clear();
        }

        [UnityTest, Timeout(14400000)]
        public IEnumerator EveryPlaceOfTheStoryStandsAndIsCaptured() => Tour(false);

        [UnityTest, Timeout(7200000)]
        public IEnumerator EveryRuinStandsAndIsCaptured() => Tour(true);

        private static IEnumerator Tour(bool ruins)
        {
#if UNITY_EDITOR
            var layers = AssetDatabase.LoadAssetAtPath<BiomeLayerSet>("Assets/SecondFace/Terrain/BiomeLayers.asset");
            var profile = AssetDatabase.LoadAssetAtPath<SkyProfile>("Assets/SecondFace/Sky/SkyProfile.asset");
            var catalog = AssetDatabase.LoadAssetAtPath<ScatterCatalog>("Assets/SecondFace/World/ScatterCatalog.asset");
            var details = AssetDatabase.LoadAssetAtPath<DetailSet>("Assets/SecondFace/World/DetailSet.asset");
            var places = AssetDatabase.LoadAssetAtPath<PlaceSet>("Assets/SecondFace/World/PlaceSet.asset");
            var look = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/SecondFace/Settings/Look.asset");
            const string manifest = "Assets/SecondFace/Prefabs/places/built.json";
            var built = File.Exists(manifest) ? Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(manifest)) : new Newtonsoft.Json.Linq.JObject();
#else
            BiomeLayerSet layers = null; SkyProfile profile = null; ScatterCatalog catalog = null; DetailSet details = null; PlaceSet places = null; VolumeProfile look = null;
            var built = new Newtonsoft.Json.Linq.JObject();
#endif
            Assert.That(places, Is.Not.Null, "the place set (Second Face/Build places)");
            var world = new GameObject("World").AddComponent<WorldService>();
            yield return world.Load();
            Assert.That(world.Ready, Is.True, world.Error);
            yield return ContentLoaded();
            var streamer = new GameObject("Streamer").AddComponent<WorldStreamer>();
            streamer.World = world; streamer.Layers = layers; streamer.Catalog = catalog; streamer.Details = details; streamer.Places = places;
            yield return streamer.Prewarm();
            var skyGo = new GameObject("Sky");
            var clock = skyGo.AddComponent<TimeService>(); clock.Paused = true; clock.SetHour(13);
            var sky = skyGo.AddComponent<SkyController>();
            sky.Clock = clock; sky.World = world; sky.Profile = profile; sky.Force = WeatherKind.Clear;
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera"; cam.fieldOfView = 28f; cam.nearClipPlane = 0.3f; cam.farClipPlane = 3000f;
            cam.clearFlags = CameraClearFlags.Skybox;
            Look.Apply(cam, look);   // (as the player sees it)
            var nav = new GameObject("WorldNav").AddComponent<WorldNav>();
            var middle = new GameObject("NavCentre").transform;

            var only = (Environment.GetEnvironmentVariable("SF_PLACES_SHOTS") ?? "").Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var ids = (ruins ? PlaceWorks.Ruins(world.Layout) : PlaceWorks.Ids).Where(id => only.Length == 0 || only.Contains(id)).ToList();
            if (ids.Count == 0) { Assert.Ignore("none of the places asked for is in this set"); yield break; }
            var wrong = new List<string>();
#if UNITY_EDITOR
            // the terrain, the roads, a place's ground, the marks on it, then all that stands there (from 2000 on)
            // (read as they load and judged once every place is drawn: on 2026-12-27 the terrain's said 2000 as it loaded, its file says 1900, and the pictures of the run had the ground in its order)
            string Order(out bool sound)
            {
                var order = new[] { "SecondFace/Terrain/Lit", "SecondFace/Road", "SecondFace/Ground", "SecondFace/Dress Marks" }.Select(n => Shader.Find(n)).ToArray();
                sound = order.All(q => q != null) && order.Zip(order.Skip(1), (a, b) => a.renderQueue < b.renderQueue).All(q => q) && order[^1].renderQueue < 2000;
                return string.Join(", ", order.Select(q => q == null ? "missing" : $"{q.name} {q.renderQueue} (supported {q.isSupported}, {q.passCount} passes)"));
            }
            Debug.Log($"PlacesPlayTests: the ground's order as it loads: {Order(out _)}");
            // a texture that did not load is silent: the shader draws its grey stand-in (the noise of every ground, the sheet of every mark)
            foreach (var (path, slots) in Directory.GetFiles("Assets/SecondFace/Terrain", "Ground_*.mat").Select(f => (f, new[] { "_BaseMap", "_BumpMap", "_MaskMap", "_NoiseMap" }))
                         .Concat(Directory.Exists("Assets/SecondFace/Materials/Dress") ? Directory.GetFiles("Assets/SecondFace/Materials/Dress", "DressMarks*.mat").Select(f => (f, new[] { "_Sheet" })) : Enumerable.Empty<(string, string[])>()))
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path.Replace('\\', '/')); if (mat == null) { wrong.Add($"{path} is no material"); continue; }
                foreach (var slot in slots) { var tex = mat.GetTexture(slot); if (tex == null) wrong.Add($"{mat.name} has no {slot}"); else if (slot is "_NoiseMap" or "_Sheet") Debug.Log($"PlacesPlayTests: {mat.name} {slot}: {tex.name}, {tex.GetType().Name} {tex.width} x {tex.height}, {tex.mipmapCount} mips, {tex.graphicsFormat}"); }
            }
            foreach (var name in new[] { "SecondFace/Terrain/Lit", "SecondFace/Ground", "SecondFace/Road", "SecondFace/Weathered", "SecondFace/City", "SecondFace/Dress", "SecondFace/Dress Marks", "SecondFace/Dress Light", "SecondFace/Shade", "SecondFace/Crown" })
            {
                var shader = Shader.Find(name);
                if (shader == null) { wrong.Add($"{name} is missing"); continue; }
                foreach (var e in ShaderUtil.GetShaderMessages(shader).Where(e => e.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error)) wrong.Add($"{name}: {e.message} (line {e.line})");
            }
#endif
            using var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            using var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            using var passes = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            using var tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            // A view's own cost: drawn again until three frames running cost the same. A stretch of land coming in and the
            // sky's light being remade add full-screen passes (two triangles each, up to 83 of them seen) for some frames.
            (long Draws, long Batches, long Passes, long Tris) cost = default; long first = 0; var over = new List<string>();
            IEnumerator Steady()
            {
                var same = 0; cost = (long.MaxValue, 0, 0, 0); first = draws.LastValue;
                // (the least of ten frames at least: the sky's own cube is made again whenever the hour jumps, some ninety little draws a frame for a few
                // frames, SkyController, and three frames of those agree as well)
                for (var n = 0; n < 32 && (same < 3 || n < 10); n++)
                {
                    if (n > 0) { Shot(cam, null); yield return null; }
                    var now = (draws.LastValue, batches.LastValue, passes.LastValue, tris.LastValue);
                    if (now.Item1 == cost.Draws) same++;
                    else if (now.Item1 > 0 && now.Item1 < cost.Draws) { cost = now; same = 1; }
                }
            }
            var csv = Path.Combine(ScreenshotTests.OutDir(), ruins ? "places_ruins.csv" : "places.csv");
            var counted = false; var parts = Path.Combine(ScreenshotTests.OutDir(), ruins ? "places_ruins_parts.csv" : "places_parts.csv");
            File.WriteAllText(parts, "map,view,without,draws,setpass,triangles\n");
            File.WriteAllText(csv, "place,map,kind,view,hour,draws,batches,setpass,triangles,seen_renderers,seen_submeshes,seen_triangles,seen_lights,nav_m2,nav_s,markers,unreached,prefab_mb,prefab_triangles,prefab_renderers,build_s,draws_at_first\n");

            // what the sun's meshes add to the app and take in memory, of all the places built
            var cast = built.Properties().Select(b => (Id: b.Name, Bytes: (long?)b.Value["SunBytes"] ?? 0)).ToList(); var heaviest = cast.OrderByDescending(c => c.Bytes).FirstOrDefault();
            Debug.Log($"PlacesPlayTests: the sun's meshes: {cast.Sum(c => c.Bytes) / 1048576.0:0.0} MB in {cast.Count} places, the most in one {heaviest.Bytes / 1024} KB ({heaviest.Id})");
            if (cast.Sum(c => c.Bytes) > 20L << 20) wrong.Add("the sun's meshes are over 20 MB");

            foreach (var id in ids)
            {
                if (places.AddressOf(id) == null) { wrong.Add($"{id}: not in the place set"); continue; }
                var info = world.Layout.Places[id];
                var centre = world.PlaceCentre(id);
                world.Focus = centre;
                var t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 240f && !(Ground(streamer, centre, info.Size) && streamer.PlaceSpawner != null && streamer.PlaceSpawner.IsShown(id) && streamer.Spawner != null && streamer.Spawner.Idle)) yield return null;
                var place = streamer.PlaceSpawner?.Instance(id);
                if (place == null) { wrong.Add($"{id}: did not come in"); continue; }
                var interiors = place.GetComponent<PlaceInteriors>();
                var dressings = place.GetComponentsInChildren<PlaceDressing>(true);
                var made = built[id];
                var maps = new List<(string Map, string Kind, Vector3 At, bool Below)> { (info.Map, "surface", Vector3.zero, false) };
                maps.AddRange(PlaceCells.Of(id).Select(c => (c.Map, c.Kind.ToString().ToLowerInvariant(), new Vector3(c.X, c.Y, c.Z), c.Below)));
                foreach (var (mapId, kind, at, below) in maps)
                {
                    var map = Registry.Maps[mapId];
                    var origin = place.transform.position + at;
                    var markers = place.GetComponentsInChildren<PlaceMarker>().Where(m => m.Map == mapId).ToList();
                    var spawns = markers.Where(m => m.Kind == "spawn").ToList();
                    if (markers.Count == 0) { wrong.Add($"{mapId}: nothing of it stands in {id}"); continue; }
                    var door = spawns.FirstOrDefault(m => m.Id == "start") ?? spawns.FirstOrDefault() ?? markers[0]; var arrive = door.transform.position;
                    // the NavMesh as the game builds it, over the map
                    world.Focus = arrive;
                    for (var i = 0; i < 3; i++) yield return null;
                    var (w, d) = PlaceCells.Size(map);
                    nav.Size = Mathf.Max(w, d) + 24f; nav.Margin = 0f;
                    middle.position = origin;
                    var n0 = Time.realtimeSinceStartup;
                    var before = nav.Builds;
                    if (nav.Target == null) nav.Target = middle; else nav.Rebuild(origin);
                    while (nav.Builds == before && Time.realtimeSinceStartup - n0 < 180f) yield return null;
                    var navS = Time.realtimeSinceStartup - n0;
                    var area = Area(origin, w, d);
                    if (WorldView.Underground != below) wrong.Add($"{mapId}: the surface is {(WorldView.Underground ? "gone" : "drawn")}");
                    foreach (var m in spawns)
                    {
                        var p = m.transform.position - place.transform.position;
                        var said = PlaceCells.MapAt(id, info.Map, p.x, p.y + 0.2f, p.z, k => Registry.Maps.TryGetValue(k, out var x) ? x : null);
                        if (said != mapId) wrong.Add($"{mapId}: at its spawn {m.Id} the game would say {said ?? "nowhere"}");
                    }
                    var unreached = Unreached(markers, spawns, mapId);
                    foreach (var u in unreached) wrong.Add($"{mapId}: {u}");
                    foreach (var u in Unanswered(markers, mapId)) wrong.Add($"{mapId}: {u}");
                    foreach (var u in Unshaded(markers[0].transform.parent.parent)) wrong.Add($"{mapId}: {u}");
                    foreach (var u in Closed(markers[0].transform.parent.parent, mapId)) wrong.Add($"{mapId}: {u}");
                    // nobody is set down, stands or leaves inside what stops a shot (Core PlaceCover, as it stands here)
                    Physics.SyncTransforms();
                    foreach (var m in markers.Where(m => m.Kind is "npc" or "spot" or "spawn" or "exit"))
                    {
                        var foot = NavMesh.SamplePosition(m.transform.position + Vector3.up * 0.2f, out var on, 0.8f, NavMesh.AllAreas) ? on.position.y : m.transform.position.y;
                        var p = new Vector3(m.transform.position.x, foot, m.transform.position.z);
                        if (Physics.CheckCapsule(p + Vector3.up * 0.35f, p + Vector3.up * 1.5f, 0.05f, 1 << PlaceCovers.Layer, QueryTriggerInteraction.Ignore)) wrong.Add($"{mapId}: {m.Kind} {m.Id} stands in a box that stops shots");
                    }

                    // over the arrival as the game shows it, and over the middle of the map's life from as far as the rig goes
                    var life = markers.Where(m => m.Kind is "npc" or "talk" or "container").Select(m => m.transform.position).ToList();
                    var heart = life.Count > 0 ? life.Aggregate(Vector3.zero, (a, b) => a + b) / life.Count : origin;
                    heart.y = arrive.y;
                    // (the middle of them can lie in a rock, where no player looks from: then over the one of them nearest to it)
                    if (life.Count > 0 && !NavMesh.SamplePosition(heart, out _, 2f, NavMesh.AllAreas)) { heart = life.OrderBy(q => new Vector2(q.x - heart.x, q.z - heart.z).sqrMagnitude).First(); heart.y = arrive.y; }
                    var to = heart - arrive; to.y = 0f;
                    var yaw = to.sqrMagnitude > 16f ? Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg : 30f;
                    var views = new List<(string Name, Vector3 At, float Pitch, float Yaw, float Distance)> { ("arrival", arrive, 50f, door.Open(yaw + 20f), 20f) };
                    if (!ruins) views.Add(("heart", heart, 55f, 30f, OrbitRig.MaxDistance));
                    // (the farthest and steepest the player can look: no terrain through the place's ground)
                    if (mapId is "shale" or "rc_fourways" or "orchard" or "nw_sawtown") views.Add(("far", heart, 62f, 30f, OrbitRig.MaxDistance));
                    foreach (var (hour, name) in ruins && !id.EndsWith("_04") ? new[] { (12.0, "noon") } : new[] { (12.0, "noon"), (22.5, "night") })
                    {
                        clock.SetHour(hour); sky.Apply();
                        foreach (var v in views)
                        {
                            world.Focus = v.At;   // (in a room, its building stands open)
                            cam.transform.rotation = Quaternion.Euler(v.Pitch, v.Yaw, 0f);
                            cam.transform.position = v.At + Vector3.up * 1.2f - cam.transform.rotation * Vector3.forward * v.Distance;
                            for (var i = 0; i < 4; i++) yield return null;
                            interiors.Refresh(); sky.Apply();
                            foreach (var u in Lifted(interiors)) wrong.Add($"{mapId} {v.Name}: {u}");
                            // (what lies about is made where the player is: until it stands)
                            var d0 = Time.realtimeSinceStartup; yield return new WaitForSecondsRealtime(0.4f);
                            while (Time.realtimeSinceStartup - d0 < 60f && dressings.Any(q => !q.Settled)) yield return null;
                            if (dressings.Any(q => !q.Settled)) wrong.Add($"{mapId}: its dressing did not come to stand");
                            Shot(cam, $"place_{mapId}_{v.Name}_{name}");
                            yield return null;   // (the counters are the last frame's: the one with the shot in it)
                            yield return Steady();
                            var whole = cost; var atFirst = first;
                            if (whole.Draws > 150 || whole.Tris > 400000) over.Add($"{mapId} {v.Name} {name} {whole.Draws} draws, {whole.Tris / 1000} k triangles");
                            var (renderers, submeshes, triangles, lights) = Seen(cam, place);
                            string N(double x) => x.ToString("0.##", CultureInfo.InvariantCulture);
                            File.AppendAllText(csv, string.Join(",", id, mapId, kind, v.Name, name, whole.Draws, whole.Batches, whole.Passes, whole.Tris, renderers, submeshes, triangles, lights,
                                N(area), N(navS), markers.Count, unreached.Count, N((double?)made?["Bytes"] / 1048576.0 ?? 0), (int?)made?["Triangles"] ?? 0, (int?)made?["Renderers"] ?? 0, N((double?)made?["Seconds"] ?? 0), atFirst) + "\n");
                            if (counted && whole.Draws <= (name == "noon" ? 130 : 150) && whole.Tris <= (name == "noon" ? 350000 : 400000)) continue;
                            counted = true;   // (a run's first view always: what the glow and the grade cost every one of them)
                            // what a dear view's calls are made of: the same frame without each part of it in turn
                            var sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.type == LightType.Directional).ToList();
                            var terrains = Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None);
                            var its = place.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !r.forceRenderingOff).ToList();
                            var shadows = sun.Select(l => l.shadows).ToList();
                            foreach (var (part, off, on) in new (string, Action, Action)[]
                            {
                                ("shadows", () => sun.ForEach(l => l.shadows = LightShadows.None), () => { for (var i = 0; i < sun.Count; i++) sun[i].shadows = shadows[i]; }),
                                ("place", () => its.ForEach(r => r.forceRenderingOff = true), () => its.ForEach(r => r.forceRenderingOff = false)),
                                ("dressing", () => Array.ForEach(dressings, q => q.Holder.localScale = Vector3.zero), () => Array.ForEach(dressings, q => q.Holder.localScale = Vector3.one)),
                                ("scatter", () => streamer.Spawner.SetVisible(false), () => streamer.Spawner.SetVisible(!below)),
                                ("details", () => { foreach (var t in terrains) t.drawTreesAndFoliage = false; }, () => { foreach (var t in terrains) t.drawTreesAndFoliage = true; }),
                                ("glow", () => Look.Glow(0), () => Look.Glow(2)),
                                ("glow at a quarter", () => Look.Glow(4), () => Look.Glow(2)),   // (what is left is what Mid pays)
                                ("glow and grade", () => cam.GetUniversalAdditionalCameraData().renderPostProcessing = false, () => cam.GetUniversalAdditionalCameraData().renderPostProcessing = true),
                                ("ground", () => { foreach (var t in terrains) t.drawHeightmap = false; }, () => { foreach (var t in terrains) t.drawHeightmap = true; }),
                            })
                            {
                                off();
                                yield return null;
                                Shot(cam, part == "glow at a quarter" ? $"glow_{mapId}_{v.Name}_{name}" : null);
                                yield return null;
                                yield return Steady();
                                File.AppendAllText(parts, string.Join(",", mapId, name == "noon" ? v.Name : $"{v.Name} {name}", part, cost.Draws, cost.Passes, cost.Tris) + "\n");
                                on();
                            }
                            File.AppendAllText(parts, string.Join(",", mapId, name == "noon" ? v.Name : $"{v.Name} {name}", "nothing", whole.Draws, whole.Passes, whole.Tris) + "\n");
                        }
                    }
                    Debug.Log($"PlacesPlayTests: {mapId} ({id}, {kind}): {markers.Count} markers, {unreached.Count} not reached, {area:0} m² walkable, NavMesh in {navS:0.0} s");
                }
                world.Focus = centre;
                for (var i = 0; i < 3; i++) yield return null;
                world.Focus = centre + Vector3.up * 60f; interiors.Refresh();
                foreach (var u in Lifted(interiors)) wrong.Add($"{id}, left again: {u}");
            }
            Debug.Log($"PlacesPlayTests: over the budget of a view: {(over.Count == 0 ? "none" : string.Join("; ", over))}");
            Debug.Log($"PlacesPlayTests: {ids.Count} places measured into {csv}; wrong: {(wrong.Count == 0 ? "nothing" : string.Join("; ", wrong))}");
#if UNITY_EDITOR
            var drawn = Order(out var inOrder); Debug.Log($"PlacesPlayTests: the ground's order once every place is drawn: {drawn}");
            if (!inOrder) wrong.Add("the ground is not drawn between the terrain and what stands on it: " + drawn);
#endif
            Assert.That(wrong, Is.Empty);
        }

        /// <summary>The content's registries, as the game loads them.</summary>
        private static IEnumerator ContentLoaded()
        {
            var db = new ContentDb();
            foreach (var name in ContentDb.Registries)
            {
                var path = Path.Combine(Application.streamingAssetsPath, "content", name + ".json");
                if (File.Exists(path)) db.Load(name, File.ReadAllText(path));
            }
            Registry.Load(db);
            yield return null;
        }

        /// <summary>All the ground under a place's footprint is in.</summary>
        private static bool Ground(WorldStreamer streamer, Vector3 centre, float[] size)
        {
            var at = WorldOrigin.ToWorld(centre);
            float hx = Mathf.Max(64f, (size?[0] ?? 0) / 2 + 12f), hz = Mathf.Max(64f, (size?[1] ?? 0) / 2 + 12f);
            for (var x = -hx; x <= hx + 1f; x += 32f)
                for (var z = -hz; z <= hz + 1f; z += 32f)
                {
                    var (cx, cz) = WorldGrid.ChunkAt(at.x + Mathf.Min(x, hx), at.z + Mathf.Min(z, hz));
                    if (!streamer.IsBuilt(cx, cz)) return false;
                }
            return true;
        }

        /// <summary>What of a map no spawn of it leads to on foot: a person's post and a spot are stood on, a thing is reached
        /// from beside it, an area is stepped into.</summary>
        private static List<string> Unreached(List<PlaceMarker> markers, List<PlaceMarker> spawns, string map)
        {
            var from = new List<Vector3>(); var list = new List<string>();
            foreach (var s in spawns)
                if (NavMesh.SamplePosition(s.transform.position, out var a, 1.5f, NavMesh.AllAreas) && Mathf.Abs(a.position.y - s.transform.position.y) < 0.8f)
                {
                    // (every arrival joins the first: what lies about an arrival that is cut off is reached from it, and two maps' lay cut off unseen so, 2026-12-27)
                    if (from.Count > 0 && !Shut.Contains($"{map} spawn {s.Id}") && !DeepWater.Way(from[0], a.position, out _, out _)) list.Add($"spawn {s.Id} does not join {spawns[0].Id}");
                    from.Add(a.position);
                }
                else list.Add($"spawn {s.Id} is off the NavMesh");
            var path = new NavMeshPath();
            foreach (var m in markers.Where(m => m.Kind != "spawn" && !Shut.Contains($"{map} {m.Kind} {m.Id}")))
            {
                var rings = m.Kind is "npc" or "spot" ? new[] { 0f, 0.8f, 1.4f } : m.Kind is "exit" or "trigger" ? new[] { 0f, 0.8f, 1.4f, Mathf.Max(m.Size.x, m.Size.y) / 2 } : new[] { 0.9f, 1.4f, 2f };
                var reached = false;
                foreach (var r in rings)
                    for (var k = 0; k < (r == 0f ? 1 : 12) && !reached; k++)
                    {
                        var q = m.transform.position + Quaternion.Euler(0f, k * 30f, 0f) * Vector3.forward * r;
                        if (!NavMesh.SamplePosition(q, out var h, 0.8f, NavMesh.AllAreas) || Mathf.Abs(h.position.y - q.y) > 0.8f) continue;
                        reached = from.Any(a => NavMesh.CalculatePath(a, h.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete);
                    }
                if (!reached) list.Add($"{m.Kind} {m.Id} is not reached");
            }
            return list;
        }

        /// <summary>The walkable ground of a map, m² (the NavMesh within its edges and a storey of its floor).</summary>
        private static float Area(Vector3 origin, float w, float d)
        {
            var t = NavMesh.CalculateTriangulation();
            var sum = 0f;
            for (var k = 0; k + 2 < t.indices.Length; k += 3)
            {
                Vector3 a = t.vertices[t.indices[k]], b = t.vertices[t.indices[k + 1]], c = t.vertices[t.indices[k + 2]];
                var m = (a + b + c) / 3f - origin;
                if (Mathf.Abs(m.x) > w / 2 || Mathf.Abs(m.z) > d / 2 || Mathf.Abs(m.y) > 2.5f) continue;
                sum += Vector3.Cross(b - a, c - a).magnitude / 2f;
            }
            return sum;
        }

        /// <summary>What stands fast in a map throws its shadow through the map's own meshes for the sun (PlaceBuilder.Sun): they are there, over
        /// all the buildings, and what comes and goes (a gate the story opens) is not of them and throws its own.</summary>
        private static List<string> Unshaded(Transform map)
        {
            var not = new List<string>(); var sun = map.Find("sun"); var its = sun != null ? sun.GetComponentsInChildren<MeshRenderer>(true) : Array.Empty<MeshRenderer>();
            if (its.Any(r => r.shadowCastingMode != ShadowCastingMode.ShadowsOnly || !r.GetComponent<MeshFilter>().sharedMesh)) not.Add("a mesh of the sun's is drawn, or empty");
            foreach (var g in map.GetComponentsInChildren<PlaceGate>(true)) foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true)) if (r.shadowCastingMode != ShadowCastingMode.On && r.GetComponentInParent<PlaceMade>(true) == null) not.Add($"the gate {g.Way} opens, and its shadow would stay");
            var all = new Bounds(); for (var k = 0; k < its.Length; k++) if (k == 0) all = its[k].bounds; else all.Encapsulate(its[k].bounds);
            all.Expand(0.6f);
            // (a cell stands under its place's surface map and has a sun of its own: its rooms are asked about with it)
            bool Its(Transform t) { for (t = t.parent; t != null && t != map; t = t.parent) if (t.Find("sun") != null) return false; return true; }
            foreach (var r in map.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "shell" && r.shadowCastingMode == ShadowCastingMode.Off && Its(r.transform)))
                if (its.Length == 0 || !all.Contains(r.bounds.min + Vector3.up) || !all.Contains(r.bounds.max)) not.Add($"{r.transform.parent.name}'s walls throw no shadow");
            foreach (var b in map.GetComponentsInChildren<PlaceBuilding>(true).Where(b => b.Roof != null))
            {
                var fast = b.Roof.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "roof" || r.name.StartsWith("ceiling_")).ToList(); var own = b.Roof.Find("sun");
                if (fast.Any(r => r.shadowCastingMode == ShadowCastingMode.Off) && (own == null || own.GetComponentsInChildren<MeshRenderer>(true).Length == 0)) not.Add($"{b.name}'s roof throws no shadow");
            }
            return not;
        }

        /// <summary>Rock stands higher than a person, and so does an engine, a tram, a vault's door: it is on a surface that opens round who walks
        /// behind it (PlaceReveal), or they are lost from sight there (V106, V136). What else stands that high and that wide on another surface is said in the log.</summary>
        private static List<string> Closed(Transform map, string mapId)
        {
            var not = new List<string>(); var others = new Dictionary<string, int>();
            foreach (var r in map.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.shadowCastingMode == ShadowCastingMode.ShadowsOnly || r.sharedMaterial == null || r.bounds.size.y < 2.5f || Mathf.Max(r.bounds.size.x, r.bounds.size.z) < 2.5f) continue;
                var shader = r.sharedMaterial.shader.name;
                if (shader is "SecondFace/Weathered" or "SecondFace/City" or "SecondFace/Dress" or "SecondFace/Crown") continue;
                // (a tree's trunk is a hand's breadth or two; what is drawn by the dressing leaves a renderer that draws nothing)
                if (r.name == "rock" || r.name.StartsWith("rock_") || (shader == "Universal Render Pipeline/Lit" && !r.sharedMaterial.name.StartsWith("bark"))) not.Add($"{r.name} ({r.bounds.size.y:0.0} m high) is on {shader}, which never opens round the player");
                else { var key = $"{r.sharedMaterial.name} on {shader}"; others[key] = others.TryGetValue(key, out var n) ? n + 1 : 1; }
            }
            if (others.Count > 0) Debug.Log($"PlacesPlayTests: {mapId}: high and wide, and never opens: " + string.Join(", ", others.OrderByDescending(o => o.Value).Select(o => $"{o.Key} x{o.Value}")));
            return not;
        }

        /// <summary>A building the player is in: nothing of its roof is drawn or throws a shadow (over the ground; the hatched shade does in its
        /// place), nor are its doors and shutters drawn; of the others every roof is there and throws its shadow.</summary>
        private static List<string> Lifted(PlaceInteriors interiors)
        {
            var not = new List<string>();
            foreach (var b in interiors.GetComponentsInChildren<PlaceBuilding>(true))
            {
                if (b.Underground || b.Cavern || b.Roof == null || b.GetComponentsInParent<PlaceBuilding>(true).Length > 1) continue;
                var shade = b.transform.Find("roof_shade"); var hatched = shade != null && !shade.GetComponent<MeshRenderer>().forceRenderingOff; var its = b.Roof.GetComponentsInChildren<Renderer>(true);
                if (its.Length == 0) continue;
                if (hatched ? its.Any(r => !r.forceRenderingOff) : its.Any(r => r.forceRenderingOff)) not.Add($"{b.name}'s roof is {(hatched ? "lifted, and something of it is still drawn or throws its shadow" : "down, and something of it is missing")}");
                if (b == interiors.Inside != hatched && !(hatched && interiors.Inside != null)) not.Add($"{b.name} is {(hatched ? "open with nobody in it" : "entered, and shut")}");
                if (b.Fittings != null && b.Fittings.GetComponentsInChildren<Renderer>(true).Any(r => (r.forceRenderingOff || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) != hatched)) not.Add($"{b.name}'s doors and shutters are {(hatched ? "drawn" : "not drawn")}");
            }
            return not;
        }

        /// <summary>What of the place itself the camera has in its frame (its own count: no batching, no terrain, no people).</summary>
        private static (int Renderers, int Submeshes, long Triangles, int Lights) Seen(Camera cam, GameObject place)
        {
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            int n = 0, subs = 0; long tris = 0;
            var lower = new HashSet<Renderer>(place.GetComponentsInChildren<LODGroup>().SelectMany(g => g.GetLODs().Skip(1)).SelectMany(l => l.renderers).Where(r => r != null));
            foreach (var r in place.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled || r.forceRenderingOff || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly || lower.Contains(r) || !GeometryUtility.TestPlanesAABB(planes, r.bounds)) continue;
                var mesh = r.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null;
                if (mesh == null) continue;
                n++; subs += mesh.subMeshCount;
                for (var s = 0; s < mesh.subMeshCount; s++) tris += mesh.GetIndexCount(s) / 3;
            }
            var lights = place.GetComponentsInChildren<Light>().Count(l => l.enabled && GeometryUtility.TestPlanesAABB(planes, new Bounds(l.transform.position, Vector3.one * l.range * 2f)));
            return (n, subs, tris, lights);
        }

        /// <summary>The camera's frame as a picture (jpg: there are hundreds).</summary>
        internal static void Shot(Camera cam, string name, int width = 1280, int height = 720)
        {
            var px = PixelsOf(cam, width, height); if (name == null) return;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.SetPixels(px); tex.Apply();
            File.WriteAllBytes(Path.Combine(ScreenshotTests.OutDir(), name + ".jpg"), tex.EncodeToJPG(88));
            Object.Destroy(tex);
        }

        /// <summary>The camera's frame as the screen shows it. Drawn into a target with room above white, as the game's own frame has: into one of
        /// 8 bits, where nothing is graded after, every light laid over the ground stopped at its double, channel by channel, and a warm lamp was a
        /// grey disc in a yellow ring in a red one (the night pictures to 2026-12-22).</summary>
        internal static Color[] PixelsOf(Camera cam, int across, int high)
        {
            cam.transform.rotation = cam.transform.rotation.normalized;
            var rt = RenderTexture.GetTemporary(across, high, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            var request = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
            else { var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = prev; }
            var tex = new Texture2D(across, high, TextureFormat.RGBAHalf, false, true);
            var active = RenderTexture.active; RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, across, high), 0, 0); tex.Apply();
            RenderTexture.active = active; RenderTexture.ReleaseTemporary(rt);
            var px = tex.GetPixels(); Object.Destroy(tex);
            for (var i = 0; i < px.Length; i++) { var c = px[i]; px[i] = new Color(Shown(c.r), Shown(c.g), Shown(c.b), 1f); }
            return px;
        }

        private static float Shown(float linear) => linear >= 1f ? 1f : linear > 0f ? Mathf.LinearToGammaSpace(linear) : 0f;

        // ---- the ways, in the game -------------------------------------------------------------------------------

        private static IEnumerator Until(Func<bool> done, float seconds) { var t = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t < seconds && !done()) yield return null; }

        /// <summary>A new game at Shale, from the title through creation, until the walker stands on the NavMesh.</summary>
        private static IEnumerator Boot(Action<Bootstrap> done)
        {
            var saves = Path.Combine(Application.temporaryCachePath, "places-saves");
            if (Directory.Exists(saves)) Directory.Delete(saves, true);
            Bootstrap.MakeSession = () => new Session(new Core.Save.DirectoryBackend(saves));
            var start = Walkabout.StartAt;
            Walkabout.StartAt = "shale";
            Bootstrap boot = null; yield return BootTests.Open(b => boot = b);
            Assert.That(boot, Is.Not.Null, "the Boot scene's Bootstrap");
            yield return Until(() => boot.Title != null, 120f);
            Assert.That(boot.Title, Is.Not.Null, "the title");
            for (var i = 0; i < 2; i++) yield return null;
            BootTests.Press(boot.Title.NewButton);
            var creation = boot.UI.Top as CreationScreen;
            Assert.That(creation, Is.Not.Null, "character creation");
            for (var i = 0; i < 3; i++) yield return null;
            BootTests.Press(creation.Content.Q<Button>("origin-" + Core.Stats.Creation.Origins()[0].Id));
            creation.Content.Q<TextField>("name").value = "Ash Corran";
            Assert.That(creation.Finish(), Is.True);
            yield return Until(() => boot.Walkabout != null && boot.Walkabout.Ready && boot.Walkabout.Placed, 420f);
            Walkabout.StartAt = start;
            Assert.That(boot.Walkabout.Ready, Is.True, $"set down ({boot.Walkabout.Line()})");
            done(boot);
        }

        /// <summary>The things the story opens or looks at whose own model does not answer a finger: however much is drawn in one mesh, a
        /// prop with a mark of its own keeps its object under "props", by its name, and a solid collider a finger's ray meets
        /// (<see cref="Interactable.Stands"/>, which finds it by that name).</summary>
        private static List<string> Unanswered(IEnumerable<PlaceMarker> markers, string mapId)
        {
            var not = new List<string>(); var items = PlaceWorks.Plan(Registry.Maps[mapId]).Items.Where(i => i.Id != null && PlaceKinds.For(mapId, i.Kind, i.Id) != null).ToLookup(i => i.Id);
            foreach (var m in markers.Where(m => m.Kind is "container" or "talk" && items[m.Id].Any()))
            {
                var props = m.transform.parent.parent.Find("props"); var its = props != null ? props.Find(m.Id) : null;
                if (its == null) { not.Add($"{m.Kind} {m.Id}: no object of its own under props"); continue; }
                var solid = its.GetComponentsInChildren<Collider>().Where(c => c.enabled && !c.isTrigger && (PlaceCovers.Seen & (1 << c.gameObject.layer)) != 0).ToList();
                // (straight down on it, in nine places: a bench is mostly gaps)
                bool Met(Collider c) { var b = c.bounds; for (var k = 0; k < 9; k++) if (c.Raycast(new Ray(new Vector3(b.center.x + (k % 3 - 1) * 0.3f * b.size.x, b.max.y + 1f, b.center.z + (k / 3 - 1) * 0.3f * b.size.z), Vector3.down), out _, b.size.y + 2f)) return true; return false; }
                if (!solid.Any(Met)) not.Add($"{m.Kind} {m.Id}: its model has no collider a finger meets ({solid.Count} solid)");
            }
            return not;
        }

        /// <summary>What is walked on is solid: in every map of the story, wherever a person can walk, a foot that looks for its ground (as
        /// <see cref="FootPlant"/> does) finds it where the walk has it. Every metre goes into `floors.csv` by map and floor. Indoors the
        /// solid floor is the drawn one to a centimetre; nowhere is there nothing underfoot, or something over 12 cm off (the walk's own
        /// heights lie some centimetres over a slope). Until 2026-12-27 no room's floor was solid, and everybody indoors stood in it.</summary>
        [UnityTest, Timeout(14400000)]
        public IEnumerator EveryFloorIsSolid() => Floors(0f, "floors");

        /// <summary>The same walk with a step a person takes in their stride (0.4 m): what it leaves to walk over and what it cuts off, for the height
        /// <see cref="WorldNav.Climb"/> is set by. A record only.</summary>
        [UnityTest, Timeout(14400000), Category("Heavy")]
        public IEnumerator FloorsByALowStep() => Floors(0.4f, "floors_step40");

        private IEnumerator Floors(float climb, string file)
        {
#if UNITY_EDITOR
            var layers = AssetDatabase.LoadAssetAtPath<BiomeLayerSet>("Assets/SecondFace/Terrain/BiomeLayers.asset"); var places = AssetDatabase.LoadAssetAtPath<PlaceSet>("Assets/SecondFace/World/PlaceSet.asset");
            var catalog = AssetDatabase.LoadAssetAtPath<ScatterCatalog>("Assets/SecondFace/World/ScatterCatalog.asset"); var details = AssetDatabase.LoadAssetAtPath<DetailSet>("Assets/SecondFace/World/DetailSet.asset");
#else
            BiomeLayerSet layers = null; PlaceSet places = null; ScatterCatalog catalog = null; DetailSet details = null;
#endif
            Assert.That(places, Is.Not.Null, "the place set (Second Face/Build places)");
            var world = new GameObject("World").AddComponent<WorldService>();
            yield return world.Load();
            Assert.That(world.Ready, Is.True, world.Error);
            yield return ContentLoaded();
            var streamer = new GameObject("Streamer").AddComponent<WorldStreamer>();
            streamer.World = world; streamer.Layers = layers; streamer.Catalog = catalog; streamer.Details = details; streamer.Places = places;
            yield return streamer.Prewarm();
            var nav = new GameObject("WorldNav").AddComponent<WorldNav>(); if (climb > 0f) nav.Climb = climb; var middle = new GameObject("NavCentre").transform;
            var wrong = new List<string>(); var csv = Path.Combine(ScreenshotTests.OutDir(), file + ".csv"); File.WriteAllText(csv, "place,map,floor,points,nothing,off,worst_cm,at_x,at_z,middle_cm,out_of_reach\n");
            var each = Path.Combine(ScreenshotTests.OutDir(), file + "_points.csv"); File.WriteAllText(each, "map,floor,x,z,walked_cm,off_cm,hit,reached,drawn\n");
            var cut = Path.Combine(ScreenshotTests.OutDir(), file + "_ways.csv"); File.WriteAllText(cut, "map,spots,together,alone,by_a_path\n");
            foreach (var id in PlaceWorks.Ids)
            {
                // (the world centred on the place, as it is on whoever walks there)
                WorldOrigin.Rebase(WorldOrigin.ShiftFor(world.PlaceCentre(id))); yield return null;
                var info = world.Layout.Places[id]; var centre = world.PlaceCentre(id); world.Focus = centre; var t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 240f && !(Ground(streamer, centre, info.Size) && streamer.PlaceSpawner != null && streamer.PlaceSpawner.IsShown(id) && streamer.Spawner != null && streamer.Spawner.Idle)) yield return null;
                var place = streamer.PlaceSpawner?.Instance(id); if (place == null) { wrong.Add($"{id}: did not come in"); continue; }
                Physics.SyncTransforms(); var shut = 0; Vector3 one = default;
                foreach (var h in place.GetComponentsInChildren<PlaceHole>())
                {
                    if (h.Area.width < 4f || h.Area.height < 4f) continue;
                    var over = place.transform.position + new Vector3(h.Area.center.x, 0f, h.Area.center.y);
                    if (Physics.RaycastAll(over + Vector3.up * 3f, Vector3.down, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Any(q => q.collider.TryGetComponent<Terrain>(out _))) { shut++; one = h.Area.center; }
                }
                if (shut > 0) wrong.Add($"{id}: the ground lies whole over {shut} of its waters and ways down, one at {one.x:0}, {one.y:0}");
                var maps = new List<(string Map, Vector3 At)> { (info.Map, Vector3.zero) }; maps.AddRange(PlaceCells.Of(id).Select(c => (c.Map, new Vector3(c.X, c.Y, c.Z))));
                foreach (var (mapId, at) in maps)
                {
                    var origin = place.transform.position + at; world.Focus = origin; for (var i = 0; i < 3; i++) yield return null;
                    var map = Registry.Maps[mapId]; var (w, d) = PlaceCells.Size(map); nav.Size = Mathf.Max(w, d) + 24f; nav.Margin = 0f; middle.position = origin;
                    var n0 = Time.realtimeSinceStartup; var before = nav.Builds;
                    if (nav.Target == null) nav.Target = middle; else nav.Rebuild(origin);
                    while (nav.Builds == before && Time.realtimeSinceStartup - n0 < 180f) yield return null;
                    Physics.SyncTransforms();
                    var plan = PlaceWorks.Plan(map); var by = new Dictionary<string, List<(float Off, float X, float Z)>>();
                    var grid = new Dictionary<(int, int), (string Floor, float Off, float X, float Z, Vector3 Walk, string Hit)>();
                    for (var x = -w / 2 + 0.5f; x < w / 2; x += 1f)
                        for (var z = -d / 2 + 0.5f; z < d / 2; z += 1f)
                        {
                            var k = plan.TileAt(x, z); if (k < 0) continue;
                            if (!NavMesh.SamplePosition(origin + new Vector3(x, 0.3f, z), out var walk, 1.5f, NavMesh.AllAreas) || new Vector2(walk.position.x - origin.x - x, walk.position.z - origin.z - z).sqrMagnitude > 0.0025f) continue;
                            var room = plan.RoomAt[k] >= 0 ? plan.Rooms[plan.RoomAt[k]] : null; var floor = room != null ? "in " + (plan.Water[k] > 0 ? "water" : plan.Floors[k] ?? room.Floor) : "out " + (plan.Ground[k] ?? "none");
                            // (indoors the floor's own height where the walk is on it; a rug or a step on it is the walk's)
                            var y = walk.position.y; if (room != null && plan.Water[k] == 0 && Mathf.Abs(y - origin.y - CityKit.FloorTop(room)) < 0.09f) y = origin.y + CityKit.FloorTop(room);
                            var off = Physics.Raycast(new Vector3(walk.position.x, y + 0.45f, walk.position.z), Vector3.down, out var hit, 1.125f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? y - hit.point.y : float.NaN;
                            // (a rug or a cloth on the floor is what is walked on there, not the boards under it)
                            if (Mathf.Abs(walk.position.y - hit.point.y) < Mathf.Abs(off)) off = walk.position.y - hit.point.y;
                            grid[(Mathf.RoundToInt(x - 0.5f), Mathf.RoundToInt(z - 0.5f))] = (floor, off, x, z, walk.position, float.IsNaN(off) ? "" : hit.collider.name);
                        }
                    // what can be walked to, from where the game sets people down: its ways in and out and where its people stand (the
                    // walkable mesh lies on the tops of walls and on the rock round a cellar too, where nobody comes)
                    var reached = new HashSet<(int, int)>(); var next = new Queue<(int, int)>();
                    foreach (var (tx, ty) in (map.Spawns ?? new()).Select(s => (s.X, s.Y)).Concat((map.Exits ?? new()).Select(e => (e.X, e.Y))).Concat((map.Npcs ?? new()).Select(n => (n.X, n.Y))))
                    {
                        var (cx, cz) = plan.Centre(tx, ty);
                        // (as the game does it: at the mesh's nearest point; what can be walked to from there, and not the top of a chest beside it)
                        var tile = plan.TileAt(cx, cz); var inside = tile >= 0 && plan.RoomAt[tile] >= 0 ? plan.Rooms[plan.RoomAt[tile]] : null;
                        if (!NavMesh.SamplePosition(origin + new Vector3(cx, inside != null ? CityKit.FloorTop(inside) : 0f, cz), out var set, 4f, NavMesh.AllAreas)) continue;
                        foreach (var (at2, g) in grid) if (Mathf.Abs(g.X - cx) < 1.6f && Mathf.Abs(g.Z - cz) < 1.6f && !NavMesh.Raycast(set.position, g.Walk, out _, NavMesh.AllAreas) && reached.Add(at2)) next.Enqueue(at2);
                    }
                    while (next.Count > 0)
                    {
                        var here = next.Dequeue();
                        for (var dx = -1; dx <= 1; dx++)
                            for (var dz = -1; dz <= 1; dz++)
                            {
                                var there = (here.Item1 + dx, here.Item2 + dz); if (reached.Contains(there) || !grid.TryGetValue(there, out var g)) continue;
                                if (!NavMesh.Raycast(grid[here].Walk, g.Walk, out _, NavMesh.AllAreas)) { reached.Add(there); next.Enqueue(there); }
                            }
                    }
                    if (reached.Count == 0) wrong.Add($"{mapId}: nothing can be walked to from its ways in");
                    File.AppendAllText(cut, Together(mapId, plan, map, grid.ToDictionary(g => g.Key, g => (g.Value.X, g.Value.Z, g.Value.Walk))));
                    var away = new Dictionary<string, int>(); var lines = new System.Text.StringBuilder(); var told = new Dictionary<string, int>(); var drawn = new DrawnAt(place.transform);
                    foreach (var (at2, g) in grid.OrderBy(q => q.Key))
                    {
                        var can = reached.Contains(at2);
                        if (can) { if (!by.TryGetValue(g.Floor, out var l)) by[g.Floor] = l = new List<(float, float, float)>(); l.Add((Mathf.Abs(g.Off) <= Most(g.Floor, g.Hit) ? 0f : g.Off, g.X, g.Z)); }
                        else away[g.Floor] = away.TryGetValue(g.Floor, out var a0) ? a0 + 1 : 1;
                        if (Mathf.Abs(g.Off) <= Most(g.Floor, g.Hit)) continue;
                        var many = told.TryGetValue(g.Floor, out var m0) ? m0 : 0; if (can) told[g.Floor] = many + 1;
                        lines.Append(FormattableString.Invariant($"{mapId},{g.Floor},{g.X:0.0},{g.Z:0.0},{(g.Walk.y - origin.y) * 100:0.0},{g.Off * 100:0.0},{g.Hit},{(can ? 1 : 0)},{(can && many < 25 ? drawn.Under(g.Walk) : "")}\n"));
                    }
                    File.AppendAllText(each, lines.ToString());
                    foreach (var (floor, l) in by.OrderBy(b => b.Key, StringComparer.Ordinal))
                    {
                        var most = Most(floor); var none = l.Count(p => float.IsNaN(p.Off)); var found = l.Where(p => !float.IsNaN(p.Off)).OrderByDescending(p => Mathf.Abs(p.Off)).ToList();
                        var off = found.Count(p => p.Off != 0f); var worst = found.Count > 0 ? found[0] : (float.NaN, l[0].X, l[0].Z); var mid = found.Count > 0 ? found.Select(p => p.Off).OrderBy(v => v).ElementAt(found.Count / 2) : float.NaN;
                        File.AppendAllText(csv, FormattableString.Invariant($"{id},{mapId},{floor},{l.Count},{none},{off},{worst.Item1 * 100:0.0},{worst.Item2:0.0},{worst.Item3:0.0},{mid * 100:0.0},{(away.TryGetValue(floor, out var a1) ? a1 : 0)}\n"));
                        if (none + off > l.Count / 100) wrong.Add($"{mapId}, {floor}: of {l.Count} metres walked {none} have nothing underfoot and {off} lie off by more than {most * 100:0} cm (the worst {worst.Item1 * 100:0} cm)");
                    }
                }
            }
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }

        /// <summary>Of the spots the story uses in a map (its ways in and out, where its people stand) how many the walk joins to one another, and
        /// which stand alone: a step too low for a floor cuts a house off, and it shows here.</summary>
        private static string Together(string mapId, PlacePlan plan, MapDef map, Dictionary<(int, int), (float X, float Z, Vector3 Walk)> grid)
        {
            var part = new Dictionary<(int, int), int>(); var parts = 0;
            foreach (var first in grid.Keys.OrderBy(k => k))
            {
                if (part.ContainsKey(first)) continue;
                var next = new Queue<(int, int)>(); next.Enqueue(first); part[first] = ++parts;
                while (next.Count > 0)
                {
                    var here = next.Dequeue();
                    for (var dx = -1; dx <= 1; dx++)
                        for (var dz = -1; dz <= 1; dz++)
                        {
                            var there = (here.Item1 + dx, here.Item2 + dz); if (part.ContainsKey(there) || !grid.TryGetValue(there, out var g)) continue;
                            if (!NavMesh.Raycast(grid[here].Walk, g.Walk, out _, NavMesh.AllAreas)) { part[there] = parts; next.Enqueue(there); }
                        }
                }
            }
            var spots = new List<(string Name, HashSet<int> In)>();
            foreach (var (name, tx, ty) in (map.Spawns ?? new()).Select(s => ("spawn", s.X, s.Y)).Concat((map.Exits ?? new()).Select(e => ("exit", e.X, e.Y))).Concat((map.Npcs ?? new()).Select(n => ("person", n.X, n.Y))))
            {
                var (cx, cz) = plan.Centre(tx, ty);
                spots.Add(($"{name} {tx} {ty}", new HashSet<int>(grid.Where(g => Mathf.Abs(g.Value.X - cx) < 1.6f && Mathf.Abs(g.Value.Z - cz) < 1.6f).Select(g => part[g.Key]))));
            }
            if (spots.Count == 0 || parts == 0) return "";
            var most = Enumerable.Range(1, Mathf.Max(1, parts)).OrderByDescending(p => spots.Count(s => s.In.Contains(p))).First();
            // (the metre's grid misses a way round a sign in an alley two metres wide: what it leaves alone is asked of the mesh itself, a whole way from the others, as the
            // game asks for one: the engine's own search gives up part of the way over a long broken stretch)
            var begin = grid.First(g => part[g.Key] == most).Value.Walk; var ways = 0; var alone = new List<string>();
            foreach (var lone in spots.Where(s => !s.In.Contains(most)))
            {
                var at = lone.Name.Split(' '); var (cx, cz) = plan.Centre(int.Parse(at[1]), int.Parse(at[2]));
                var near = grid.Values.Where(g => Mathf.Abs(g.X - cx) < 1.6f && Mathf.Abs(g.Z - cz) < 1.6f).ToList();
                if (near.Any(g => DeepWater.Way(begin, g.Walk, out _, out _))) ways++; else alone.Add(lone.Name);
            }
            return FormattableString.Invariant($"{mapId},{spots.Count},{spots.Count - alone.Count},{string.Join("; ", alone)},{ways}\n");
        }

        /// <summary>The country between the places, which <see cref="EveryFloorIsSolid"/> never walked (V115): on stretches of every kind of way and the land beside them, how far what a person
        /// walks on (the NavMesh) lies from what a foot finds under it and from the road as it is drawn. The first hour's people at a talk by the road had their hips drawn down by the whole
        /// 15 cm a foot may ask for: a road was walked on where it is drawn and solid only where the land lies, 5 to 18 cm under it (2026-12-27). So what is solid must be what is drawn, to a
        /// centimetre: the road, or the land where a bump of it stands out of the road's edge. The walk's own unevenness is no more than the places' open ground is allowed
        /// (<see cref="Most"/>), and on ground steeper than one in four no more than the hips take up (15 cm: a mountain's track climbs one in three, V132).</summary>
        [UnityTest, Timeout(7200000), Category("Heavy")]
        public IEnumerator TheOpenCountryIsSolid()
        {
#if UNITY_EDITOR
            var layers = AssetDatabase.LoadAssetAtPath<BiomeLayerSet>("Assets/SecondFace/Terrain/BiomeLayers.asset"); var places = AssetDatabase.LoadAssetAtPath<PlaceSet>("Assets/SecondFace/World/PlaceSet.asset");
            var catalog = AssetDatabase.LoadAssetAtPath<ScatterCatalog>("Assets/SecondFace/World/ScatterCatalog.asset"); var details = AssetDatabase.LoadAssetAtPath<DetailSet>("Assets/SecondFace/World/DetailSet.asset");
#else
            BiomeLayerSet layers = null; PlaceSet places = null; ScatterCatalog catalog = null; DetailSet details = null;
#endif
            var world = new GameObject("World").AddComponent<WorldService>();
            yield return world.Load();
            Assert.That(world.Ready, Is.True, world.Error);
            yield return ContentLoaded();
            var streamer = new GameObject("Streamer").AddComponent<WorldStreamer>();
            streamer.World = world; streamer.Layers = layers; streamer.Catalog = catalog; streamer.Details = details; streamer.Places = places;
            yield return streamer.Prewarm();
            var nav = new GameObject("WorldNav").AddComponent<WorldNav>(); var middle = new GameObject("NavCentre").transform;
            // spots: six to a kind of way, evenly along all of that kind laid end to end, well outside every place
            var spots = new List<(string Kind, float X, float Z, SecondFace.Core.World.WayInfo Way)>();
            foreach (var kind in world.Layout.Roads.Concat(world.Layout.Rails).Where(w => w.Points.Count > 1).GroupBy(w => w.Kind).OrderBy(g => g.Key, StringComparer.Ordinal))
            {
                var on = new List<(float X, float Z, SecondFace.Core.World.WayInfo W)>();
                foreach (var w in kind)
                    for (var i = 0; i + 1 < w.Points.Count; i++)
                    {
                        float ax = w.Points[i][0], az = w.Points[i][1], bx = w.Points[i + 1][0], bz = w.Points[i + 1][1]; var n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az)) / 20f));
                        for (var k = 0; k < n; k++)
                        {
                            float x = ax + (bx - ax) * k / n, z = az + (bz - az) * k / n;
                            if (world.Layout.Places.Values.All(q => Mathf.Max(Mathf.Abs(x - q.Centre[0]) - q.Size[0] / 2, Mathf.Abs(z - q.Centre[1]) - q.Size[1] / 2) > 60f)) on.Add((x, z, w));
                        }
                    }
                for (var k = 0; k < 6 && on.Count > 0; k++) { var o = on[(int)((k + 0.5f) / 6f * on.Count)]; spots.Add((kind.Key, o.X, o.Z, o.W)); }
            }
            Assert.That(spots.Count, Is.GreaterThan(5), "ways to walk");
            const int Lent = 31;   // (a layer nothing of the game's is on: the roads as drawn, made solid for the measuring alone)
            var rows = new List<string> { "spot,kind,floor,points,nothing,off,median_cm,worst_cm,drawn_median_cm,drawn_worst_cm,not_as_drawn" }; var each = new List<string> { "spot,kind,floor,x,z,walked,solid_cm,hit,land_cm,drawn_cm" }; var wrong = new List<string>();
            for (var s = 0; s < spots.Count; s++)
            {
                var (kind, wx, wz, way) = spots[s];
                WorldOrigin.Rebase(WorldOrigin.ShiftFor(WorldOrigin.ToUnity(wx, 0, wz))); yield return null;
                var centre = WorldOrigin.ToUnity(wx, 0, wz); world.Focus = centre; var t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 240f && !(Ground(streamer, centre, null) && streamer.Spawner != null && streamer.Spawner.Idle)) yield return null;
                for (var i = 0; i < 3; i++) yield return null;
                Physics.SyncTransforms();
                if (!Physics.Raycast(new Vector3(centre.x, 3000f, centre.z), Vector3.down, out var land, 6000f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) { wrong.Add($"spot {s} ({kind}): no ground"); continue; }
                centre.y = land.point.y; middle.position = centre;
                var before = nav.Builds; t0 = Time.realtimeSinceStartup;
                if (nav.Target == null) nav.Target = middle; else nav.Rebuild(centre);
                while (nav.Builds == before && Time.realtimeSinceStartup - t0 < 180f) yield return null;
                var lent = new List<GameObject>();
                foreach (var laid in UnityEngine.Object.FindObjectsByType<RoadLaid>(FindObjectsSortMode.None))
                {
                    if (!laid.TryGetComponent<MeshRenderer>(out var r) || !r.enabled || !r.bounds.Intersects(new Bounds(centre, Vector3.one * 60f))) continue;
                    var go = new GameObject("lent") { layer = Lent }; go.transform.SetPositionAndRotation(laid.transform.position, laid.transform.rotation); go.AddComponent<MeshCollider>().sharedMesh = laid.GetComponent<MeshFilter>().sharedMesh; lent.Add(go);
                }
                Physics.SyncTransforms();
                var by = new Dictionary<string, List<(float Off, float Drawn, bool Steep)>>();
                for (var x = -20f; x <= 20f; x += 1f)
                    for (var z = -20f; z <= 20f; z += 1f)
                    {
                        if (!Physics.Raycast(new Vector3(centre.x + x, centre.y + 60f, centre.z + z), Vector3.down, out var top, 120f, Physics.DefaultRaycastLayers & ~(1 << Lent), QueryTriggerInteraction.Ignore)) continue;
                        if (!NavMesh.SamplePosition(top.point, out var walk, 1.5f, NavMesh.AllAreas) || new Vector2(walk.position.x - top.point.x, walk.position.z - top.point.z).sqrMagnitude > 0.0025f) continue;
                        var from = walk.position + Vector3.up * 0.45f; var at = WorldOrigin.ToWorld(walk.position);
                        var solid = Physics.Raycast(from, Vector3.down, out var hit, 1.125f, Physics.DefaultRaycastLayers & ~(1 << Lent), QueryTriggerInteraction.Ignore) ? walk.position.y - hit.point.y : float.NaN;
                        var ground = Physics.RaycastAll(from, Vector3.down, 3f, Physics.DefaultRaycastLayers & ~(1 << Lent), QueryTriggerInteraction.Ignore).Where(q => q.collider.TryGetComponent<Terrain>(out _)).Select(q => walk.position.y - q.point.y).DefaultIfEmpty(float.NaN).First();
                        var drawn = Physics.Raycast(from, Vector3.down, out var road, 1.125f, 1 << Lent, QueryTriggerInteraction.Ignore) ? walk.position.y - road.point.y : float.NaN;
                        var floor = float.IsNaN(drawn) ? "land" : Off(way, at.x, at.z) <= way.Width / 2 ? "way" : "edge";
                        if (!by.TryGetValue(floor, out var l)) by[floor] = l = new List<(float Off, float Drawn, bool Steep)>();
                        l.Add((solid, float.IsNaN(drawn) || float.IsNaN(ground) ? drawn : Mathf.Min(drawn, ground), top.normal.y < 0.97f));   // (what is seen: the higher of the two)
                        each.Add(FormattableString.Invariant($"{s},{kind},{floor},{at.x:0.0},{at.z:0.0},{walk.position.y:0.000},{solid * 100:0.0},{(float.IsNaN(solid) ? "" : hit.collider.name)},{ground * 100:0.0},{drawn * 100:0.0}"));
                    }
                foreach (var go in lent) UnityEngine.Object.Destroy(go);
                foreach (var (floor, l) in by.OrderBy(q => q.Key, StringComparer.Ordinal))
                {
                    var off = l.Where(q => !float.IsNaN(q.Off)).Select(q => q.Off).OrderBy(q => q).ToList(); var dr = l.Where(q => !float.IsNaN(q.Drawn)).Select(q => q.Drawn).OrderBy(q => q).ToList();
                    float Mid(List<float> v) => v.Count > 0 ? v[v.Count / 2] * 100f : float.NaN; float Worst(List<float> v) => v.Count > 0 ? (Mathf.Abs(v[0]) > Mathf.Abs(v[^1]) ? v[0] : v[^1]) * 100f : float.NaN;
                    var most = Most("out none"); var apart = l.Count(q => !float.IsNaN(q.Off) && !float.IsNaN(q.Drawn) && Mathf.Abs(q.Off - q.Drawn) > 0.01f); int none = l.Count - off.Count, bad = l.Count(q => !float.IsNaN(q.Off) && Mathf.Abs(q.Off) > (q.Steep ? Mathf.Max(most, 0.15f) : most));
                    rows.Add(FormattableString.Invariant($"{s},{kind},{floor},{l.Count},{none},{bad},{Mid(off):0.0},{Worst(off):0.0},{Mid(dr):0.0},{Worst(dr):0.0},{apart}"));
                    if (none + bad > l.Count / 50) wrong.Add($"spot {s} ({kind}), {floor}: of {l.Count} metres walked {none} have nothing underfoot and {bad} lie off by more than {most * 100:0} cm (the middle {Mid(off):0.0}, the worst {Worst(off):0.0} cm)");
                    if (apart > l.Count / 50) wrong.Add($"spot {s} ({kind}), {floor}: of {l.Count} metres walked {apart} are solid more than 1 cm from where the road is drawn");
                }
                File.WriteAllLines(Path.Combine(ScreenshotTests.OutDir(), "country.csv"), rows); File.WriteAllLines(Path.Combine(ScreenshotTests.OutDir(), "country_points.csv"), each);
            }
            Assert.That(each.Count, Is.GreaterThan(2000), "metres walked");
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));

            static float Off(SecondFace.Core.World.WayInfo w, float x, float z)
            {
                var best = float.MaxValue;
                for (var i = 0; i + 1 < w.Points.Count; i++)
                {
                    float ax = w.Points[i][0], az = w.Points[i][1], dx = w.Points[i + 1][0] - ax, dz = w.Points[i + 1][1] - az; var l = dx * dx + dz * dz; var u = l > 0f ? Mathf.Clamp01(((x - ax) * dx + (z - az) * dz) / l) : 0f;
                    best = Mathf.Min(best, Mathf.Sqrt((ax + dx * u - x) * (ax + dx * u - x) + (az + dz * u - z) * (az + dz * u - z)));
                }
                return best;
            }
        }

        /// <summary>How far a floor may lie from where it is walked (m): a room's not at all, the open ground's and a pool's as far as its unevenness, and
        /// so what lies uneven on a room's floor (a heap of rubble, logs: solid just as they are drawn, the walk's own heights some centimetres off).</summary>
        private static float Most(string floor, string hit = "floor") => floor.StartsWith("in ", StringComparison.Ordinal) && floor != "in water" && (hit.Length == 0 || hit.StartsWith("floor", StringComparison.Ordinal) || hit.StartsWith("chunk", StringComparison.Ordinal)) ? 0.01f : 0.12f;

        /// <summary>What is drawn under a point of a place: the highest triangle from 15 cm over it to 70 cm under it, by its object's name.</summary>
        private sealed class DrawnAt
        {
            private readonly List<(MeshFilter F, Bounds B)> _all; private readonly Dictionary<MeshFilter, (Vector3[] V, int[] T)> _read = new();
            public DrawnAt(Transform of) => _all = of.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled).Select(r => (r.GetComponent<MeshFilter>(), r.bounds)).Where(p => p.Item1 != null && p.Item1.sharedMesh != null).ToList();
            public string Under(Vector3 p)
            {
                var best = float.NegativeInfinity; var name = "";
                foreach (var (f, b) in _all)
                {
                    if (p.x < b.min.x || p.x > b.max.x || p.z < b.min.z || p.z > b.max.z || b.min.y > p.y + 0.15f || b.max.y < p.y - 0.7f) continue;
                    if (!f.sharedMesh.isReadable) { if (name.Length == 0) name = "?" + f.name; continue; }
                    if (!_read.TryGetValue(f, out var m)) _read[f] = m = (f.sharedMesh.vertices.Select(f.transform.TransformPoint).ToArray(), f.sharedMesh.triangles);
                    for (var i = 0; i < m.T.Length; i += 3)
                    {
                        Vector3 a = m.V[m.T[i]], c = m.V[m.T[i + 1]], d = m.V[m.T[i + 2]];
                        var w = (c.x - a.x) * (d.z - a.z) - (d.x - a.x) * (c.z - a.z); if (Mathf.Abs(w) < 1e-7f) continue;
                        var s = ((p.x - a.x) * (d.z - a.z) - (d.x - a.x) * (p.z - a.z)) / w; var t = ((c.x - a.x) * (p.z - a.z) - (p.x - a.x) * (c.z - a.z)) / w;
                        if (s < 0f || t < 0f || s + t > 1f) continue;
                        var y = a.y + s * (c.y - a.y) + t * (d.y - a.y); if (y > p.y + 0.15f || y < p.y - 0.7f || y <= best) continue;
                        best = y; name = f.name;
                    }
                }
                return float.IsNegativeInfinity(best) ? name : FormattableString.Invariant($"{name} {(best - p.y) * 100:0.0}");
            }
        }

        /// <summary>The Stacks: down their stair to the ninth floor, up to the roof, and out again. Each way takes the walker
        /// once, the game says which map they are on, the surface goes and comes back with it, and a save made on a floor
        /// begins there; a street the story keeps shut is shut by a gate, and open without it.</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator TheWaysBetweenMapsTakeTheWalker()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var walk = boot.Walkabout;
            bool Down() => walk.Placed && walk.Ready;
            IEnumerator Quiet() { for (var i = 0; i < 5; i++) { if (walk.Conversation != null && walk.Conversation.IsOpen) walk.Conversation.Close(); yield return null; } }
            Assert.That(walk.Move(new GotoOrder { Location = "md_stacks" }), Is.True);
            yield return null;
            yield return Until(Down, 300f);
            yield return Quiet();
            Assert.That(Down(), Is.True, "set down in the Stacks");
            Assert.That(Here.Map(walk.Game), Is.EqualTo("md_stacks"));

            IEnumerator Through(string from, string to)
            {
                var exits = PlaceExits.Of(Registry.Maps[from]).Where(a => a.Exit.To.Location == to).ToList();
                Assert.That(exits, Is.Not.Empty, $"{from} has a way to {to}");
                var marker = boot.Stage.Streamer.PlaceSpawner.Instance(walk.Game.LocationId).GetComponentsInChildren<PlaceMarker>().First(m => m.Kind == "exit" && m.Map == from && m.Ref == to);
                var thing = marker.GetComponent<Interactable>();
                Assert.That(thing != null && !string.IsNullOrEmpty(thing.Title), Is.True, $"{exits[0].Key} has its name on it");
                yield return Until(() => walk.Nav.Settled, 120f);
                var moved = false; void Moving(string _) => moved = true;
                walk.Moving += Moving;
                thing.Choose("go");
                yield return Until(() => moved, 90f);
                walk.Moving -= Moving;
                Assert.That(moved, Is.True, $"walking to {exits[0].Key} goes through it (at {walk.Walker.transform.position}, it at {marker.transform.position})");
                yield return null;
                yield return Until(Down, 300f);
                yield return Quiet();
                Assert.That(Here.Map(walk.Game), Is.EqualTo(to), "the game says the map walked on");
                Assert.That(walk.Game.Flags.ContainsKey("visited_" + to), Is.True, "and that it is visited");
                Assert.That(WorldView.Underground, Is.EqualTo(PlaceCells.For(to) is { Below: true }), "what is under the ground takes the surface away, and nothing else does");
                // set down in the mouth of the way back, they are not taken back
                var spot = walk.Walker.transform.position; moved = false; walk.Moving += Moving;
                yield return Until(() => moved, 3f);
                walk.Moving -= Moving;
                Assert.That(moved, Is.False, $"taken on again from {spot} without a step");
                Assert.That(walk.Walker.Agent.isOnNavMesh, Is.True, $"on the floor of {to}");
            }
            yield return Through("md_stacks", "md_stacks_9");
            yield return Through("md_stacks_9", "md_stacks_roof");
            // a game saved on the roof begins on the roof
            var state = walk.Snapshot();
            Assert.That(state.MapId, Is.EqualTo("md_stacks_roof"));
            walk.Begin(state);
            yield return null;
            yield return Until(Down, 300f);
            yield return Until(() => false, 1f);
            Assert.That(Here.Map(walk.Game), Is.EqualTo("md_stacks_roof"), "after a load");
            yield return Through("md_stacks_roof", "md_stacks_9");
            yield return Through("md_stacks_9", "md_stacks");

            // the street between two districts: a gate while the story keeps it shut
            Assert.That(walk.Move(new GotoOrder { Location = "md_precinct" }), Is.True);
            yield return null;
            yield return Until(Down, 300f);
            yield return Quiet();
            var gates = boot.Stage.Streamer.PlaceSpawner.Instance(walk.Game.LocationId).GetComponentsInChildren<PlaceGate>(true);
            Assert.That(gates, Is.Not.Empty, "the street to the Market has a gate");
            foreach (var g in gates)
            {
                var exit = PlaceExits.Of(Registry.Maps[g.Way.Substring(0, g.Way.IndexOf('#'))]).First(a => a.Key == g.Way).Exit;
                yield return Until(() => false, 0.5f);
                Assert.That(g.gameObject.activeSelf, Is.EqualTo(!Logic.Test(exit.If, walk.Game)), $"{g.Way}'s gate");
                var flag = (string)exit.If?["flag"];
                if (flag == null) continue;
                walk.Game.Flags[flag] = true;
                yield return Until(() => !g.gameObject.activeSelf, 2f);
                Assert.That(g.gameObject.activeSelf, Is.False, $"{g.Way}'s gate is gone when {flag} holds");
            }
        }

        /// <summary>A door the story keeps shut (V169): it stands in its doorway and nobody walks through, a tap on it begins its talk; when its
        /// flag is set it swings open on its hinge and the way is free. Pictures of both.</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator ADoorIsShutUntilTheStoryOpensIt()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var walk = boot.Walkabout;
            IEnumerator Quiet() { for (var i = 0; i < 5; i++) { if (walk.Conversation != null && walk.Conversation.IsOpen) walk.Conversation.Close(); yield return null; } }
            foreach (var map in Registry.Maps.Values.Where(m => m.Doors is { Count: > 0 }).OrderBy(m => m.Id, StringComparer.Ordinal).ToList())
                foreach (var def in map.Doors)
                {
                    var flag = (string)def.Shut["not"]?["flag"]; Assert.That(flag, Is.Not.Null, $"{map.Id} {def.Id}: shut until a flag is set");
                    walk.Game.Flags.Remove(flag);
                    // (by the way in nearest the door: the ground is walked 80 m round the player, and the first way in lay 82 m off, 2026-12-28)
                    var way = map.Spawns.OrderBy(s => (s.X - def.X) * (s.X - def.X) + (s.Y - def.Y) * (s.Y - def.Y)).First();
                    if (Here.Map(walk.Game) != map.Id) { Assert.That(walk.Move(new GotoOrder { Location = map.Id, Spawn = way.Id }), Is.True, map.Id); yield return null; }
                    yield return Until(() => walk.Placed && walk.Ready && walk.Nav.Settled, 420f);
                    yield return Quiet();
                    var gate = boot.Stage.Streamer.PlaceSpawner.Instance(walk.Game.LocationId).GetComponentsInChildren<PlaceGate>(true).First(g => g.Map == map.Id && g.Door == def.Id);
                    yield return Until(() => gate.Shut && walk.Thing(map.Id, def.Id) != null, 5f);
                    Assert.That(gate.Shut, Is.True, "shut"); Assert.That(Mathf.Abs(gate.Turned), Is.LessThan(0.1f), "in its doorway");
                    // (from a metre and a half before it to as far behind it, on the ground walked)
                    Vector3 Side(float ahead) => gate.transform.parent.TransformPoint(gate.transform.localPosition + Quaternion.Euler(0f, gate.transform.localEulerAngles.y - gate.Turned, 0f) * (gate.Middle + new Vector3(0f, 0f, ahead)));
                    float Way()
                    {
                        if (!NavMesh.SamplePosition(Side(-1.5f), out var a, 0.8f, NavMesh.AllAreas) || !NavMesh.SamplePosition(Side(1.5f), out var b, 0.8f, NavMesh.AllAreas)) return -1f;
                        var path = new NavMeshPath(); if (!NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return float.PositiveInfinity;
                        var sum = 0f; for (var k = 1; k < path.corners.Length; k++) sum += Vector3.Distance(path.corners[k - 1], path.corners[k]); return sum;
                    }
                    yield return Until(() => float.IsPositiveInfinity(Way()), 5f);
                    Assert.That(float.IsPositiveInfinity(Way()), Is.True, $"no way through it: {Way():0.0} m");
                    Assert.That(PlaceCovers.Open(Side(-1.5f) + Vector3.up * 1.4f, Side(1.5f) + Vector3.up * 1.4f), Is.False, "nor a shot");
                    // tapped: the walker comes to it and it says its piece
                    Assert.That(walk.Walker.Agent.Warp(NavMesh.SamplePosition(Side(-4f), out var stand, 2f, NavMesh.AllAreas) ? stand.position : Side(-1.5f)), Is.True, "set down before it");
                    yield return Until(() => false, 0.5f); yield return Quiet();
                    walk.Thing(map.Id, def.Id).Choose("look");
                    yield return Until(() => walk.Conversation != null && walk.Conversation.IsOpen, 30f);
                    Assert.That(walk.Conversation != null && walk.Conversation.IsOpen, Is.True, "its talk begins");
                    yield return Until(() => false, 1.5f); Shot(Camera.main, $"door_{def.Id}_shut", 1600, 900);
                    yield return Quiet();
                    yield return Until(() => false, 1.5f); Shot(Camera.main, $"door_{def.Id}_shut_walk", 1600, 900);
                    walk.Game.Flags[flag] = true;
                    yield return Until(() => !gate.Shut, 2f); Assert.That(gate.Shut, Is.False, "the story opens it");
                    yield return Until(() => Mathf.Abs(gate.Turned - gate.Swing) < 0.1f, 5f); Assert.That(gate.Turned, Is.EqualTo(gate.Swing).Within(0.1f), "swung open");
                    yield return Until(() => Way() is > 0f and < 4f, 5f); Assert.That(Way(), Is.InRange(2f, 4f), "the way through");
                    Assert.That(walk.Thing(map.Id, def.Id), Is.Null, "nothing left to tap there");
                    Shot(Camera.main, $"door_{def.Id}_open", 1600, 900);
                    yield return Quiet(); walk.Walker.GoTo(Side(1.5f)); yield return Until(() => walk.Walker.Goal == null, 15f); yield return Until(() => false, 1f); yield return Quiet();
                    var off = walk.Walker.transform.position - Side(1.5f); off.y = 0f; Assert.That(off.magnitude, Is.LessThan(0.8f), "walked through");
                    Shot(Camera.main, $"door_{def.Id}_through", 1600, 900);
                }
        }

        /// <summary>What the story brings to a place (V171) is not there before its condition holds; then it stands, seen, on the ground it holds,
        /// with nobody inside it, and is gone when the condition is. A picture of each.</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator WhatTheStoryBringsStandsWhileItIsThere()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var walk = boot.Walkabout;
            IEnumerator Quiet() { for (var i = 0; i < 5; i++) { if (walk.Conversation != null && walk.Conversation.IsOpen) walk.Conversation.Close(); yield return null; } }
            // (a condition made to hold: every part of an "all", the first of an "any", no flag of a "not")
            void Hold(Newtonsoft.Json.Linq.JToken c)
            {
                if (c["all"] is Newtonsoft.Json.Linq.JArray all) foreach (var a in all) Hold(a);
                else if (c["any"] is Newtonsoft.Json.Linq.JArray any) Hold(any.First());
                else if (c["not"] is { } not) { if (Logic.Test(not, walk.Game)) walk.Game.Flags.Remove((string)not["flag"]); }   // (one that is something else already stays that)
                else if (c["eq"] != null) walk.Game.Flags[(string)c["flag"]] = (string)c["eq"];
                else walk.Game.Flags[(string)c["flag"]] = true;
            }
            var n = 0;
            foreach (var map in Registry.Maps.Values.Where(m => m.Stands is { Count: > 0 }).OrderBy(m => m.Id, StringComparer.Ordinal).ToList())
            {
                Assert.That(walk.Move(new GotoOrder { Location = map.Id }), Is.True, map.Id); yield return null;
                yield return Until(() => walk.Placed && walk.Ready && walk.Nav.Settled, 420f);
                yield return Quiet();
                foreach (var def in map.Stands)
                {
                    n++; var gate = boot.Stage.Streamer.PlaceSpawner.Instance(walk.Game.LocationId).GetComponentsInChildren<PlaceGate>(true).First(g => g.Map == map.Id && g.Thing == def.Id);
                    yield return Until(() => false, 0.5f);
                    Assert.That(gate.gameObject.activeSelf, Is.EqualTo(Logic.Test(def.If, walk.Game)), $"{def.Id} before the story has it there");
                    Assert.That(gate.gameObject.activeSelf, Is.False, $"{def.Id}: a new game has none");
                    // (the walked ground is made round the player alone, 80 m each way: to a thing further off the player goes first, or there is no ground to ask about)
                    var its = gate.GetComponent<NavMeshObstacle>(); var there = gate.transform.position;
                    if (Vector3.Distance(walk.Walker.transform.position, there) > 50f)
                    {
                        var made = walk.Nav.Builds; walk.Nav.Rebuild(there); yield return Until(() => walk.Nav.Builds > made, 60f);
                        Assert.That(NavMesh.SamplePosition(there + gate.transform.rotation * new Vector3(0f, 0f, -its.size.z / 2 - 5f), out var near, 4f, NavMesh.AllAreas), Is.True, $"{def.Id}: ground on the way to it");
                        walk.Walker.Agent.Warp(near.position); yield return Until(() => false, 0.3f); yield return Until(() => walk.Nav.Settled, 60f); yield return Quiet();
                        Assert.That(Vector3.Distance(walk.Walker.transform.position, there), Is.LessThan(15f), $"{def.Id}: the player is there");
                    }
                    Hold(def.If); Assert.That(Logic.Test(def.If, walk.Game), Is.True, $"{def.Id}: its condition can hold");
                    yield return Until(() => gate.gameObject.activeSelf, 2f); Assert.That(gate.gameObject.activeSelf, Is.True, $"{def.Id} stands");
                    var box = gate.GetComponent<NavMeshObstacle>(); var middle = gate.transform.TransformPoint(box.center); var ground = new Vector3(middle.x, gate.transform.position.y, middle.z);
                    yield return Until(() => !NavMesh.SamplePosition(ground, out _, 1f, NavMesh.AllAreas), 5f);
                    Assert.That(NavMesh.SamplePosition(ground, out _, 1f, NavMesh.AllAreas), Is.False, $"{def.Id}: nobody walks through it");
                    Assert.That(gate.GetComponentsInChildren<MeshRenderer>().Any(r => r.enabled && r.sharedMaterials.All(m => m != null)), Is.True, $"{def.Id} is drawn");
                    // the player a few steps off: before its front, or where that is taken behind it or at an end (a wagon's front may face what it is drawn up to)
                    var stand = default(NavMeshHit); var found = false;
                    foreach (var off in new[] { new Vector3(-2.5f, 0f, -box.size.z / 2 - 3f), new Vector3(2.5f, 0f, box.size.z / 2 + 3f), new Vector3(-box.size.x / 2 - 3f, 0f, 0f), new Vector3(box.size.x / 2 + 3f, 0f, 0f) })
                        if (NavMesh.SamplePosition(ground + gate.transform.rotation * off, out stand, 2.5f, NavMesh.AllAreas)) { found = true; break; }
                    Assert.That(found, Is.True, $"{def.Id}: ground about it"); walk.Walker.Agent.Warp(stand.position);
                    yield return Until(() => false, 1f); yield return Quiet(); yield return Until(() => false, 2.5f);
                    Shot(Camera.main, $"stand_{def.Id}", 1600, 900);
                    bool In(Vector3 at) { var l = gate.transform.InverseTransformPoint(at) - box.center; return Mathf.Abs(l.x) < box.size.x / 2 && Mathf.Abs(l.z) < box.size.z / 2; }
                    var inside = walk.People.StandingPeople.Where(p => In(p.transform.position)).Select(p => p.Id).ToList();
                    Assert.That(inside, Is.Empty, $"{def.Id}: nobody inside it");
                    foreach (var f in Flags(def.If)) walk.Game.Flags.Remove(f);
                    yield return Until(() => !gate.gameObject.activeSelf, 2f); Assert.That(gate.gameObject.activeSelf, Is.False, $"{def.Id} is gone with its condition");
                }
            }
            Assert.That(n, Is.GreaterThan(1));
            static IEnumerable<string> Flags(Newtonsoft.Json.Linq.JToken c) => ((Newtonsoft.Json.Linq.JContainer)c).DescendantsAndSelf().OfType<Newtonsoft.Json.Linq.JProperty>().Where(p => p.Name == "flag").Select(p => (string)p.Value).Distinct();
        }

        /// <summary>What a page describes stands where it is told (V176): every named thing with a shape of its own, on every map, is there and is
        /// not the kit's object; whoever goes to it finds ground within two steps; an arch and a gantry are walked under. A picture of each,
        /// from the game's camera, before its front.</summary>
        [UnityTest, Timeout(9000000), Category("Heavy")]
        public IEnumerator WhatAPageDescribesStandsThere()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var walk = boot.Walkabout; var wrong = new List<string>(); var n = 0;
            IEnumerator Quiet() { for (var i = 0; i < 5; i++) { if (walk.Conversation != null && walk.Conversation.IsOpen) walk.Conversation.Close(); yield return null; } }
            foreach (var map in Registry.Maps.Values.OrderBy(m => m.Id, StringComparer.Ordinal).ToList())
            {
                var its = (map.Props ?? new List<SecondFace.Core.Scene.PropPlacement>()).Where(p => p.Id != null && (p.Id.EndsWith("_tram", StringComparison.Ordinal) || PlaceKinds.For(map.Id, p.Kind, p.Id) is { As: not null } m && DressKit.Named.Contains(m.As))).ToList();   // (and the Loop's trams, which are a model of their own)
                if (its.Count == 0) continue;
                Assert.That(walk.Move(new GotoOrder { Location = map.Id }), Is.True, map.Id); yield return null;
                yield return Until(() => walk.Placed && walk.Ready && walk.Nav.Settled, 420f);
                boot.Stage.Clock.SetHour(12); boot.Stage.Sky.Force = WeatherKind.Clear; yield return Quiet();
                // (asked anew for each: the place's own parts come and go while the walk stands there)
                Transform Named(string id) => boot.Stage.Streamer.PlaceSpawner.Instance(walk.Game.LocationId).GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == id);
                // (no ground in its thick walls and its rock, V183)
                foreach (var floors in boot.Stage.Streamer.PlaceSpawner.Instance(walk.Game.LocationId).GetComponentsInChildren<PlaceFloors>(true))
                {
                    int inside = 0, spots = 0;
                    foreach (var b in floors.Blocks)
                        for (var x = 0.6f - b.Size.x / 2f; x <= b.Size.x / 2f - 0.6f; x += 1f)
                            for (var z = 0.6f - b.Size.z / 2f; z <= b.Size.z / 2f - 0.6f; z += 1f)
                            {
                                var spot = floors.transform.TransformPoint(new Vector3(b.At.x + x, 0.1f, b.At.z + z)); if (Vector3.Distance(spot, walk.Walker.transform.position) > 60f) continue;
                                spots++; if (NavMesh.SamplePosition(spot, out _, 0.25f, NavMesh.AllAreas)) inside++;
                            }
                    if (inside > 0) wrong.Add($"{map.Id}: ground at {inside} of {spots} spots in thick walls");
                }
                var given = new HashSet<Renderer>(boot.Stage.Streamer.PlaceSpawner.Instance(walk.Game.LocationId).GetComponentsInChildren<PlaceDressing>(true).Where(d => d.Given != null).SelectMany(d => d.Given));
                foreach (var p in its)
                {
                    var made = PlaceKinds.For(map.Id, p.Kind, p.Id); var thing = Named(p.Id);
                    if (thing == null) { wrong.Add($"{map.Id} {p.Id}: nothing of that name"); continue; }
                    n++; var at = thing.position; var under = made.Height == 0f;
                    // the player two steps before its front, or wherever about it there is ground
                    var stand = new NavMeshHit(); var found = false;
                    for (var go = 0; go < 2 && !found; go++)
                    {
                        // (the walked ground is made round the player alone, 80 m each way: for a thing further off it is made round the thing first, as for whoever is set down somewhere new)
                        if (go == 1) { var made0 = walk.Nav.Builds; walk.Nav.Rebuild(at); yield return Until(() => walk.Nav.Builds > made0, 60f); }
                        for (var k = 0; k < 12 && !found; k++)
                        {
                            var a = (k + 1) / 2 * (k % 2 == 0 ? 30f : -30f); var off = Quaternion.Euler(0f, thing.eulerAngles.y + a, 0f) * Vector3.back * (Mathf.Max(-made.Z0, made.X1) + 1f);
                            found = NavMesh.SamplePosition(at + off, out stand, 0.8f, NavMesh.AllAreas) && Mathf.Abs(stand.position.y - at.y) < 1.2f;
                        }
                    }
                    if (!found) wrong.Add($"{map.Id} {p.Id}: no ground about it"); else walk.Walker.Agent.Warp(stand.position);
                    // (after a jump the ground is made once more round the player, and the things near them with it: the picture waits for both, and they stand where they were sent)
                    yield return Until(() => false, 0.3f); yield return Until(() => walk.Nav.Settled, 60f);
                    if (found && Vector3.Distance(walk.Walker.transform.position, stand.position) > 0.5f) walk.Walker.Agent.Warp(stand.position);
                    yield return Until(() => boot.Stage.Streamer.PlaceSpawner.Instance(walk.Game.LocationId).GetComponentsInChildren<PlaceDressing>().All(d => d.Settled), 60f);
                    if (under && !(NavMesh.SamplePosition(at, out var mid, 0.6f, NavMesh.AllAreas) && Mathf.Abs(mid.position.x - at.x) < 0.25f && Mathf.Abs(mid.position.z - at.z) < 0.25f)) wrong.Add($"{map.Id} {p.Id}: nobody walks under it");
                    if (made.As != null && thing.GetComponentsInChildren<MeshRenderer>().Any(r => r.enabled && r.gameObject.activeInHierarchy && !given.Contains(r))) wrong.Add($"{map.Id} {p.Id}: the kit's object is drawn, not the shape");
                    if (made.As == null && made.Path != PlaceKinds.Own["tram"].Path) wrong.Add($"{map.Id} {p.Id}: another model stands for it");
                    walk.Rig.TurnTo(thing.eulerAngles.y + 25f, true); walk.Rig.FocusOn(at + Vector3.up * Mathf.Min(1.2f, made.Height / 2f), Mathf.Clamp(6f + made.Height * 1.6f, OrbitRig.MinDistance, OrbitRig.MaxDistance));
                    yield return Until(() => false, 1f); yield return Quiet(); yield return Until(() => false, 1.5f); walk.Rig.Snap(); yield return null;
                    Shot(Camera.main, $"named_{made.As}_{p.Id}", 1280, 720);
                    // (and that the picture shows it: the thing and whoever went to it stand where they were, are drawn, and are in the frame)
                    var now = Named(p.Id); var me = walk.Walker.transform.position; var seen = Camera.main.WorldToViewportPoint((now != null ? now.position : at) + Vector3.up * Mathf.Min(1.2f, made.Height / 2f)); var mine = Camera.main.WorldToViewportPoint(me + Vector3.up);
                    var drawn = walk.Walker.GetComponentsInChildren<Renderer>().Any(r => r.enabled && !r.forceRenderingOff && r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly);
                    TestContext.WriteLine($"{map.Id} {p.Id} {made.As}: at {at}, now {(now != null ? now.position.ToString() : "gone")}, in the frame at {seen}; the player at {me} (sent to {stand.position}), {mine}, drawn {drawn}; map {Here.Map(walk.Game)}");
                    if (Here.Map(walk.Game) != map.Id) { wrong.Add($"{map.Id} {p.Id}: whoever goes to it is in {Here.Map(walk.Game)}"); break; }
                    if (now == null || Vector3.Distance(now.position, at) > 0.3f) wrong.Add($"{map.Id} {p.Id}: not where it was");
                    if (seen.z <= 0f || seen.x < 0.1f || seen.x > 0.9f || seen.y < 0.1f || seen.y > 0.9f) wrong.Add($"{map.Id} {p.Id}: not in the frame");
                    if (found && (!drawn || Vector3.Distance(me, stand.position) > 2f)) wrong.Add($"{map.Id} {p.Id}: the player is not before it (drawn {drawn}, {Vector3.Distance(me, stand.position):0.0} m off)");
                    walk.Rig.ClearFocus();
                }
            }
            TestContext.WriteLine($"{n} things"); Assert.That(n, Is.GreaterThan(50)); Assert.That(wrong.Take(20), Is.Empty);
        }

        // ---- what stops a shot, in a fight -------------------------------------------------------------------------

        /// <summary>In three built places (a frontier town, a timber town, a district of the city), a fight's own answers at a
        /// wall: a shot across it is refused, with its reason in the game's words; whoever stands against it has full cover from
        /// the other side and none from their own; and with the wall not between them the shot is allowed its line.</summary>
        [UnityTest, Timeout(3600000)]
        public IEnumerator AWallStopsAShotAndCoversWhoStandsByIt()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var walk = boot.Walkabout; var wrong = new List<string>();
            IEnumerator Quiet() { for (var i = 0; i < 5; i++) { if (walk.Conversation != null && walk.Conversation.IsOpen) walk.Conversation.Close(); yield return null; } }
            var inv = walk.Game.Pc.Inventory;
            Inv.AddItem(inv, Inv.MakeItem("w_pistol9"));
            Inv.Equip(inv, inv.Items.FindIndex(i => i.Def == "w_pistol9"));
            Inv.AddItem(inv, Inv.MakeItem("a_9mm", 40));
            Inv.Reload(inv);
            Inv.SyncGear(walk.Game.Pc.Sheet, inv);
            foreach (var id in new[] { "shale", "nw_sawtown", "md_bridgeward" })
            {
                if (Here.Map(walk.Game) != id) { Assert.That(walk.Move(new GotoOrder { Location = id }), Is.True, id); yield return null; }
                yield return Until(() => walk.Placed && walk.Ready && walk.Nav.Settled, 420f);
                yield return Quiet();
                Assert.That(Here.Map(walk.Game), Is.EqualTo(id), "set down there");
                Physics.SyncTransforms();
                // the nearest upright, thin box with floor on both sides of its middle, and more on one
                var here = walk.Walker.transform.position; var mask = NavMesh.AllAreas;
                bool Floor(Vector3 p, out Vector3 on) { on = p; if (!NavMesh.SamplePosition(p, out var hit, 0.6f, mask) || new Vector2(hit.position.x - p.x, hit.position.z - p.z).magnitude > 0.12f) return false; on = hit.position; return true; }
                (Vector3 By, Vector3 Across, Vector3 Same)? found = null;
                var boxes = Object.FindObjectsByType<PlaceCovers>(FindObjectsSortMode.None).SelectMany(q => q.GetComponentsInChildren<BoxCollider>()).ToList();
                foreach (var box in boxes.OrderBy(b => (b.bounds.center - here).sqrMagnitude))
                {
                    var t = box.transform; var size = box.size; var wide = size.x >= size.z; float along = wide ? size.x : size.z, thin = wide ? size.z : size.x;
                    if (along < 3f || thin > 1.5f || size.y < 1.9f || Mathf.Abs(box.bounds.center.y - here.y) > 6f || (box.bounds.center - here).magnitude > 70f) continue;
                    var n = t.TransformDirection(wide ? Vector3.forward : Vector3.right); var mid = t.TransformPoint(box.center); mid.y = here.y;
                    foreach (var side in new[] { 1f, -1f })
                        if (Floor(mid + n * side * (thin / 2 + 0.6f), out var by) && Floor(mid - n * side * (thin / 2 + 3f), out var across) && Floor(mid + n * side * (thin / 2 + 4.6f), out var same)
                            && Mathf.Abs(by.y - across.y) < 0.5f && Mathf.Abs(by.y - same.y) < 0.5f && PlaceCovers.Open(same + Vector3.up * 1.5f, by + Vector3.up * 1.1f)) { found = (by, across, same); break; }
                    if (found != null) break;
                }
                Assert.That(found, Is.Not.Null, $"{id}: a wall to try among {boxes.Count} boxes");
                // (the fight's beginning sets the world's origin anew under the walker: the three places are kept as the world's)
                var kept = WorldOrigin.Stamp;
                // (by day, when people are out; they are made one by one as the place comes to stand, and set on its ground when that is walkable)
                walk.Stage.Clock.SetHour(11);
                Townsperson them = null;
                Townsperson Near() => walk.People.StandingPeople.Where(p => p.Def != null && !p.Inside && p.GetComponent<Interactable>() != null && p.Agent != null && p.Agent.enabled && p.Agent.isOnNavMesh && !walk.Game.World.Party.Contains(p.Def.Id))
                    .OrderBy(p => (p.transform.position - here).sqrMagnitude).FirstOrDefault();
                yield return Until(() => (them = Near()) != null, 120f);
                Assert.That(them, Is.Not.Null, $"{id}: somebody stands near at {walk.Stage.Clock.Hour:0.0} h; made: " + string.Join(", ", walk.People.StandingPeople.Take(12).Select(p =>
                    $"{(p.Def != null ? p.Def.Id : p.name)}{(p.Inside ? " inside" : "")}{(p.Agent == null ? " no agent" : !p.Agent.enabled ? " agent off" : p.Agent.isOnNavMesh ? "" : " off the mesh")}")));
                Assert.That(walk.Combat.Begin(them), Is.True, $"{id}: a fight begun");
                yield return CombatQolTests.MyTurnOf(walk);
                var battle = walk.Combat.Battle; var me = walk.Combat.Acting; var foe = battle.Units.First(u => u.Hostile && u.InFight);
                var was = (me.PX, me.PZ, foe.PX, foe.PZ);
                static void Put(Core.Combat.BattleUnit u, Vector3 p) => u.Place(WorldOrigin.WorldX(p.x), WorldOrigin.WorldZ(p.z));
                var moved = WorldOrigin.Since(kept); var (stand, beyond, open) = (found.Value.By + moved, found.Value.Across + moved, found.Value.Same + moved);
                Put(foe, stand); Put(me, beyond);
                var shot = battle.Preview(me, foe, Core.Combat.ShotOptions.Snap); var cover = battle.Field.Cover(me, foe);
                Put(me, open);
                var clear = battle.Preview(me, foe, Core.Combat.ShotOptions.Snap); var none = battle.Field.Cover(me, foe);
                me.Place(was.Item1, was.Item2); foe.Place(was.Item3, was.Item4);
                Debug.Log($"PlacesPlayTests: {id}: a wall at {stand}: across it ok {shot.Ok} ({shot.Reason}), cover {cover}; from their own side ok {clear.Ok} ({clear.Reason}), cover {none}");
                if (shot.Ok || shot.Reason != "No line of sight") wrong.Add($"{id}: a shot through a wall: ok {shot.Ok}, {shot.Reason}");
                var card = Core.Combat.ShotCard.From(shot, Strings.Get); var said = Strings.Get("combat.why.no_sight");
                if (said == "combat.why.no_sight" || card.Why != said) wrong.Add($"{id}: the card gives the reason as \"{card.Why}\"");
                if (cover != "full") wrong.Add($"{id}: {cover} cover behind a wall");
                if (clear.Reason == "No line of sight") wrong.Add($"{id}: no line with nothing between");
                if (none != "none") wrong.Add($"{id}: {none} cover from the side they stand on");
                battle.Truce();
                yield return Until(() => !walk.Combat.Active, 60f);
                Assert.That(walk.Combat.Active, Is.False, $"{id}: the fight over");
                yield return Quiet();
            }
            Assert.That(wrong, Is.Empty);
        }

        // ---- shadows at the feet --------------------------------------------------------------------------------------

        /// <summary>People and things stand on their shadows: from the nearest and the furthest the player can look, at noon, by a low sun
        /// and by the moon. A picture of each; and beside the player, on open ground, the shadow of a rod as thick as an ankle (10 cm)
        /// is looked for along the ground from its foot: it begins at the foot.</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator ShadowsBeginAtTheFeet()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var walk = boot.Walkabout; var stage = boot.Stage; var wrong = new List<string>();
            yield return Until(() => walk.Placed && walk.Ready && walk.Nav.Settled, 300f);
            for (var i = 0; i < 5; i++) { if (walk.Conversation != null && walk.Conversation.IsOpen) walk.Conversation.Close(); yield return null; }
            var dressings = Object.FindObjectsByType<PlaceDressing>(FindObjectsSortMode.None);
            yield return Until(() => dressings.All(d => d.Settled), 60f);
            stage.Clock.Paused = true; stage.Sky.Force = WeatherKind.Clear;
            var cam = new GameObject("Shadow camera").AddComponent<Camera>(); cam.CopyFrom(stage.Camera); cam.enabled = false;
#if UNITY_EDITOR
            Look.Apply(cam, AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/SecondFace/Settings/Look.asset"));
#endif
            var rod = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.Destroy(rod.GetComponent<Collider>());
            rod.transform.localScale = new Vector3(0.1f, 0.85f, 0.1f); var body = rod.GetComponent<MeshRenderer>();
            // (its shadow alone, of the material the places' own shadows are thrown with: it stands in front of nothing)
            var shade = dressings.First(d => d.Shade != null); body.sharedMaterial = shade.Shade; body.shadowCastingMode = ShadowCastingMode.ShadowsOnly; rod.layer = shade.gameObject.layer;
            var feet = walk.Walker.transform.position; const int across = 1600, high = 900; var gains = dressings.ToDictionary(d => d, d => d.Light != null ? d.Light.GetFloat("_Gain") : 0f);
            Color[] Pixels() => PixelsOf(cam, across, high);
            foreach (var time in new[] { "noon", "low", "moon" })
            {
                stage.Clock.SetHour(time == "moon" ? 23.5 : 12.0); stage.Sky.Apply();
                // (the hour its sun stands some ten degrees over the ground)
                if (time == "low") for (var h = 15.0; h < 21.0; h += 0.05) { stage.Clock.SetHour(h); stage.Sky.Apply(); if (stage.Sky.Look.LightY < Mathf.Sin(11f * Mathf.Deg2Rad)) break; }
                var light = new Vector3(stage.Sky.Look.LightX, stage.Sky.Look.LightY, stage.Sky.Look.LightZ); var away = new Vector3(-light.x, 0f, -light.z).normalized;
                foreach (var d in dressings) if (d.Light != null) d.Light.SetFloat("_Gain", time == "moon" ? 0f : gains[d]);   // (by the moon alone)
                // open ground between the player and the camera (nobody stands before it) with nothing between it and the light
                var ahead = Quaternion.Euler(0f, 90f, 0f) * away;
                Vector3? found = null; var tried = 0;
                for (var k = 0; k < 160 && found == null; k++)
                {
                    var r = 1.2f + k / 16 * 0.7f; var a = k * 2.399f; var p = feet + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r); if (Vector3.Dot(p - feet, ahead) > -0.8f) continue;
                    bool Down(Vector3 q, out Vector3 on) { on = q; if (!Physics.Raycast(q + Vector3.up * 1.5f, Vector3.down, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore)) return false; on = hit.point; return true; }
                    if (!Down(p, out var foot) || !Down(p + away * 0.3f, out var next) || !Down(p + away * 0.6f, out var last) || Mathf.Abs(next.y - foot.y) > 0.02f || Mathf.Abs(last.y - foot.y) > 0.03f) continue;
                    if (Physics.Raycast(foot + Vector3.up * 0.1f, light, 60f, ~0, QueryTriggerInteraction.Ignore) || Physics.Raycast(next + Vector3.up * 0.1f, light, 60f, ~0, QueryTriggerInteraction.Ignore) || Physics.CheckSphere(foot + Vector3.up * 0.9f, 0.4f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    // (the dressing has no colliders and a low sun throws a pole's shadow thirty metres: the picture says whether the light falls here, the
                    // same with the sun's shadows as without them)
                    cam.transform.rotation = Quaternion.Euler(50f, Mathf.Atan2(away.x, away.z) * Mathf.Rad2Deg + 90f, 0f); cam.transform.position = foot + Vector3.up * 0.4f - cam.transform.rotation * Vector3.forward * OrbitRig.MinDistance; cam.aspect = (float)across / high;
                    var sun = stage.Sky.Sun; var kind = sun.shadows; body.enabled = false; sun.shadows = LightShadows.None; yield return null; yield return null; var open = Pixels();
                    sun.shadows = kind; yield return null; yield return null; var cast = Pixels(); bool lies = true; tried++;
                    for (var d = 0.05f; lies && d < 0.65f; d += 0.1f) for (var o = -0.12f; lies && o <= 0.121f; o += 0.06f)
                    {
                        var at = cam.WorldToViewportPoint(foot + away * d + ahead * o); int x = Mathf.RoundToInt(at.x * across), y = Mathf.RoundToInt(at.y * high); if (x < 2 || y < 0 || x >= across - 2 || y >= high) { lies = false; break; }
                        float a0 = 0f, a1 = 0f; for (var i = -2; i <= 2; i++) { a0 += open[y * across + x + i].grayscale; a1 += cast[y * across + x + i].grayscale; }
                        lies = a1 > a0 * 0.94f;
                    }
                    if (!lies) continue;
                    found = foot;
                }
                if (found == null) { wrong.Add($"{time}: no open ground in the light near the player ({tried} spots looked at)"); continue; }
                rod.transform.position = found.Value + Vector3.up * 0.85f;
                foreach (var (name, distance, pitch, most) in new[] { ("near", OrbitRig.MinDistance, 50f, 0.05f), ("far", OrbitRig.MaxDistance, 62f, 0.08f) })
                {
                    // (the light from the side: the shadow lies across the frame, behind nothing)
                    cam.transform.rotation = Quaternion.Euler(pitch, Mathf.Atan2(away.x, away.z) * Mathf.Rad2Deg + 90f, 0f);
                    cam.transform.position = feet + Vector3.up * 1.2f - cam.transform.rotation * Vector3.forward * distance;
                    body.enabled = false; for (var i = 0; i < 3; i++) yield return null;
                    Shot(cam, $"shadow_{name}_{time}", across, high);
                    // (the rod in the middle of the frame, and a frame gone by between each two pictures: what is switched is drawn a frame later)
                    cam.transform.position = found.Value + Vector3.up * 0.4f - cam.transform.rotation * Vector3.forward * distance; cam.aspect = (float)across / high;
                    yield return null; var without = Pixels(); body.enabled = true; yield return null; yield return null; var with = Pixels(); Shot(cam, $"rod_{name}_{time}", across, high);
                    // (its line is looked for a hand to either side and is where it is darkest: the ground's shadows once lay 8 cm beside what threw
                    // them, looked up where the ground is pulled to and not where it lies, and a rod's shadow is only 10 cm wide)
                    float Left(float d, float off)
                    {
                        var p = found.Value + away * (0.05f + d); if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var on, 1f, ~0, QueryTriggerInteraction.Ignore)) p = on.point;
                        var at = cam.WorldToViewportPoint(p + ahead * off); int x = Mathf.RoundToInt(at.x * across), y = Mathf.RoundToInt(at.y * high);
                        if (x < 1 || y < 0 || x >= across - 1 || y >= high) return 1f;
                        float lit = 0f, dark = 0f; for (var i = -1; i <= 1; i++) { lit += without[y * across + x + i].grayscale; dark += with[y * across + x + i].grayscale; }
                        return lit < 0.012f ? 1f : dark / lit;
                    }
                    var line = 0f; var least = 9f;
                    for (var o = -0.2f; o <= 0.2f; o += 0.01f) { var sum = 0f; for (var d = 0.1f; d < 0.55f; d += 0.05f) sum += Left(d, o); if (sum < least) { least = sum; line = o; } }
                    var begins = -1f; var share = 1f;
                    for (var d = 0f; d < 0.6f; d += 0.01f) { var left = Left(d, line); share = Mathf.Min(share, left); if (begins < 0f && left < 0.88f) begins = d; }
                    var reach = SunReach.Of(cam, 70f); var tan = Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2f);
                    Debug.Log($"PlacesPlayTests: shadows, {name}, {time} (the light {Mathf.Asin(light.y) * Mathf.Rad2Deg:0}° over the ground): reach {reach:0.0} m, a texel {ShadowReach.Texel(reach, tan, tan * cam.aspect) * 100:0.0} cm; the rod's begins {begins * 100:0} cm from its foot (at its darkest {share:0.00} of the light; its line {line * 100:0} cm to the side)");
                    if (begins < 0f) wrong.Add($"{name}, {time}: the rod throws no shadow"); else if (begins > most) wrong.Add($"{name}, {time}: the shadow begins {begins * 100:0} cm from the foot");
                    if (begins >= 0f && Mathf.Abs(line) > 0.06f) wrong.Add($"{name}, {time}: the shadow lies {line * 100:0} cm beside what throws it");
                }
            }
            foreach (var d in dressings) if (d.Light != null) d.Light.SetFloat("_Gain", gains[d]);
            Object.Destroy(rod); Object.Destroy(cam.gameObject);
            Assert.That(wrong, Is.Empty);
        }

        /// <summary>Something of a place's dressing (a cloth, a table, a stove: none of them has a collider) stands between a spot on the ground and
        /// the camera.</summary>
        private static bool Covered(PlaceDressing place, Vector3 spot, Vector3 way)
        {
            var o = place.transform.InverseTransformPoint(spot) + Vector3.up * 0.15f; var w = place.transform.InverseTransformDirection(way);
            for (var k = 0; k < place.Things.Length / PlaceDress.ThingBytes; k++)
            {
                var t = PlaceDress.Unpack(place.Things, k); if ((t.X - o.x) * (t.X - o.x) + (t.Z - o.z) * (t.Z - o.z) > 64f || t.Kind.StartsWith("m_")) continue;
                var m = new DressKit.Made(); DressKit.Make(t, m);
                foreach (var (v, i) in new[] { (m.V, m.I), (m.CutV, m.CutI) })
                    for (var n = 0; n < i.Count; n += 3)
                    {
                        Vector3 At(int q) => new(v[i[q]].X, v[i[q]].Y, v[i[q]].Z);
                        Vector3 a = At(n), e = At(n + 1) - a, f = At(n + 2) - a, h = Vector3.Cross(w, f); var det = Vector3.Dot(e, h); if (Mathf.Abs(det) < 1e-9f) continue;
                        var s = o - a; var u = Vector3.Dot(s, h) / det; if (u < 0f || u > 1f) continue;
                        var q2 = Vector3.Cross(s, e); var r = Vector3.Dot(w, q2) / det; if (r >= 0f && u + r <= 1f && Vector3.Dot(f, q2) / det > 0f) return true;
                    }
            }
            return false;
        }

        /// <summary>What a lamp, a fire or a sign shines on is lit by it at night: the ground a step from each is brighter with the lamps' light
        /// drawn than without. (It was drawn before the picture's depth was there to be read, and lit nothing, for weeks.)</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator ALampLightsTheGroundRoundItAtNight()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var walk = boot.Walkabout; var stage = boot.Stage;
            yield return Until(() => walk.Placed && walk.Ready && walk.Nav.Settled, 300f);
            for (var i = 0; i < 5; i++) { if (walk.Conversation != null && walk.Conversation.IsOpen) walk.Conversation.Close(); yield return null; }
            var dressings = Object.FindObjectsByType<PlaceDressing>(FindObjectsSortMode.None).Where(d => d.Light != null).ToList();
            yield return Until(() => dressings.All(d => d.Settled), 60f);
            stage.Clock.Paused = true; stage.Sky.Force = WeatherKind.Clear; stage.Clock.SetHour(23.5); stage.Sky.Apply();
            for (var i = 0; i < 5; i++) yield return null;
            var feet = walk.Walker.transform.position; var pools = new List<(PlaceDressing In, Vector3 At, float Reach)>();
            foreach (var d in dressings)
                for (var k = 0; k < d.Things.Length / PlaceDress.ThingBytes; k++)
                {
                    var t = PlaceDress.Unpack(d.Things, k); if ((d.transform.TransformPoint(t.X, t.Y, t.Z) - feet).sqrMagnitude > 900f) continue;
                    var made = new DressKit.Made(); DressKit.Make(t, made); foreach (var p in made.Pools) pools.Add((d, d.transform.TransformPoint(p.X, p.Y, p.Z), p.R));
                }
            var cam = new GameObject("Lamp camera").AddComponent<Camera>(); cam.CopyFrom(stage.Camera); cam.enabled = false; const int across = 960, high = 540; cam.aspect = (float)across / high;
            var says = new List<string>(); int lit = 0, tried = 0;
            foreach (var (d, at, reach) in pools.OrderBy(p => (p.At - feet).sqrMagnitude))
            {
                if (tried >= 6) break;
                // (a step from it on open ground, with nothing between that and the camera)
                Vector3? on = null; cam.transform.rotation = Quaternion.Euler(62f, 30f, 0f);
                for (var k = 0; k < 16 && on == null; k++)
                {
                    var a = k * 0.785f; var r = k < 8 ? 0.7f : 1.2f; if (!Physics.Raycast(new Vector3(at.x + Mathf.Cos(a) * r, at.y + 1f, at.z + Mathf.Sin(a) * r), Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.95f || at.y - hit.point.y is > 4f or < 0.15f) continue;   // (the ground under it, not the awning or the table it hangs over)
                    if (!Physics.Raycast(hit.point - cam.transform.forward * 0.05f, -cam.transform.forward, 14f, ~0, QueryTriggerInteraction.Ignore) && !Covered(d, hit.point, -cam.transform.forward)) on = hit.point;
                }
                if (on == null) continue;
                tried++; cam.transform.position = on.Value - cam.transform.forward * 14f; yield return null;
                float Bright(Color[] px) { var sum = 0f; for (var j = -3; j <= 3; j++) for (var i = -3; i <= 3; i++) sum += px[(high / 2 + j) * across + across / 2 + i].grayscale; return sum / 49f; }
                var gain = d.Light.GetFloat("_Gain"); float with, without;
                try { with = Bright(PixelsOf(cam, across, high)); d.Light.SetFloat("_Gain", 0f); without = Bright(PixelsOf(cam, across, high)); } finally { d.Light.SetFloat("_Gain", gain); }
                if (tried == 1) Shot(cam, "lamp_ground_night", across, high);
                if (with > without * 1.4f && with > 0.12f) lit++; says.Add($"{at}: {without:0.00} without, {with:0.00} with");
            }
            Object.Destroy(cam.gameObject);
            Debug.Log($"PlacesPlayTests: lamps by night, {pools.Count} near: " + string.Join("; ", says));
            Assert.That(tried, Is.GreaterThan(1), $"lamps near the arrival: {pools.Count}");
            Assert.That(lit, Is.GreaterThanOrEqualTo(Mathf.CeilToInt(tried * 0.6f)), "the ground by the lamps: " + string.Join("; ", says));
        }

        /// <summary>Somebody behind a wall, a cliff or a stall is seen through it: what stands between them and the camera dissolves
        /// round them, on every shader the places are built with, and what stands beside the line does not.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator WhatStandsBeforeThePlayerDissolves()
        {
            var made = new List<Object>();
            GameObject Block(string name, Shader shader, Vector3 at, Vector3 size, Color? colour)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name; g.transform.position = at; g.transform.localScale = size;
                var m = new Material(shader); if (colour is { } c) m.SetColor("_BaseColor", c);
                g.GetComponent<Renderer>().sharedMaterial = m; made.Add(g); made.Add(m); return g;
            }
            var far = new Vector3(4000f, 500f, 4000f);   // (away from whatever else stands)
            var person = Block("person", Shader.Find("Universal Render Pipeline/Unlit"), far + Vector3.up * 1.4f, new Vector3(0.5f, 0.8f, 0.3f), Color.red);
            var cam = new GameObject("See-through camera").AddComponent<Camera>(); made.Add(cam.gameObject);
            cam.enabled = false; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.fieldOfView = 30f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 100f;
            cam.transform.rotation = Quaternion.Euler(50f, 0f, 0f); cam.transform.position = far + Vector3.up * PlaceReveal.Chest - cam.transform.forward * 20f; cam.aspect = 1f;
            int Red() => PixelsOf(cam, 256, 256).Count(p => p.r > 0.5f && p.g < 0.25f && p.b < 0.25f);
            var says = new List<string>(); var bad = new List<string>();
            try
            {
                Shader.SetGlobalVector("_SF_RevealAt", Vector4.zero); yield return null;
                var open = Red(); Assert.That(open, Is.GreaterThan(40), "the person seen with nothing before them");
                foreach (var name in new[] { "SecondFace/Weathered", "SecondFace/City", "SecondFace/Crown" })
                {
                    // a wall five metres high, a step before them: over them from where the camera stands
                    var wall = Block(name, Shader.Find(name), far + new Vector3(0f, 2.5f, -1.4f), new Vector3(12f, 5f, 1f), null);
                    Shader.SetGlobalVector("_SF_RevealAt", Vector4.zero); yield return null;
                    var hidden = Red();
                    PlaceReveal.Apply(far, cam.transform.position); yield return null;
                    var seen = Red();
                    // (and the wall itself stands: past the hole it is as it was)
                    says.Add($"{name}: {open} open, {hidden} behind it, {seen} dissolved");
                    if (hidden > open / 10) bad.Add($"{name}: the wall does not hide them: the test is no test");
                    if (seen < open * 0.8f) bad.Add($"{name}: {seen} of {open} seen through it");
                    Object.Destroy(wall); yield return null;
                }
                // a thin side a hand before them (a cable car's, 2026-12-28) is no less a wall; a counter as near, up to their belt, stays whole
                int Drawn() => PixelsOf(cam, 256, 256).Count(p => p.r + p.g + p.b > 0.06f);
                foreach (var name in new[] { "SecondFace/Weathered", "SecondFace/City" })
                {
                    var side = Block(name, Shader.Find(name), far + new Vector3(0f, 2.5f, -0.33f), new Vector3(12f, 5f, 0.06f), null);
                    Shader.SetGlobalVector("_SF_RevealAt", Vector4.zero); yield return null;
                    var hidden = Red();
                    PlaceReveal.Apply(far, cam.transform.position); yield return null;
                    var seen = Red(); var through = PlaceReveal.Opened(far + new Vector3(0f, 1.8f, -0.36f)); var low = PlaceReveal.Opened(far + new Vector3(0f, 1.1f, -0.36f));
                    says.Add($"{name}, a hand before them: {hidden} behind it, {seen} dissolved, the finger {(through ? "through" : "stopped")}, at the belt {(low ? "through" : "stopped")}");
                    if (hidden > open / 10) bad.Add($"{name}: the side does not hide them: the test is no test");
                    if (seen < open * 0.6f || !through || low) bad.Add($"{name}: {seen} of {open} seen through a side a hand before them");
                    Object.Destroy(side); yield return null;
                    var counter = Block(name, Shader.Find(name), far + new Vector3(0f, 0.5f, -0.6f), new Vector3(3f, 1f, 0.5f), null);
                    Shader.SetGlobalVector("_SF_RevealAt", Vector4.zero); yield return null;
                    var whole = Drawn();
                    PlaceReveal.Apply(far, cam.transform.position); yield return null;
                    var left = Drawn();
                    says.Add($"{name}, a counter: {whole} drawn, {left} with the opening");
                    if (whole < 200 || left < whole) bad.Add($"{name}: a counter before them dissolves");
                    Object.Destroy(counter); yield return null;
                }
                // at a page about something big the player has walked round to, its near side, which stands on the middle between the two, goes too; a talk between two
                // sees through what stands close before either (V172)
                foreach (var name in new[] { "SecondFace/Weathered", "SecondFace/City" })
                {
                    var side = Block(name, Shader.Find(name), far + new Vector3(0f, 2.2f, -0.8f), new Vector3(12f, 1.7f, 0.06f), null); var thing = far + new Vector3(0f, 0f, -1.6f);
                    Shader.SetGlobalVector("_SF_RevealAt", Vector4.zero); yield return null;
                    var hidden = Red();
                    PlaceReveal.Apply(far, thing, cam.transform.position); yield return null;
                    var one = Red();
                    PlaceReveal.Apply(thing, far, cam.transform.position); yield return null;
                    var other = Red();
                    PlaceReveal.Apply(thing, far, cam.transform.position, true); yield return null;
                    var both = Red();
                    says.Add($"{name}, on the middle between two: {hidden} behind it, {one} at the player's page, {other} with the other a thing, {both} with the other a person");
                    if (hidden > open / 5) bad.Add($"{name}: the thing's side does not hide them: the test is no test");
                    if (one < open * 0.7f || both < open * 0.7f) bad.Add($"{name}: {one} and {both} of {open} seen through what stands on the middle between two");
                    Object.Destroy(side); yield return null;
                }
                // in a fight everybody in it is seen, not the player alone, and a finger goes where the eye does: one who stands four metres aside, the player's place empty (V153)
                foreach (var name in new[] { "SecondFace/Weathered", "SecondFace/City" })
                {
                    var wall = Block(name, Shader.Find(name), far + new Vector3(0f, 2.5f, -1.4f), new Vector3(20f, 5f, 1f), null);
                    var aside = far + Vector3.right * 4f; person.transform.position = aside + Vector3.up * 1.4f;
                    var it = person.TryGetComponent<Interactable>(out var had) ? had : person.AddComponent<Interactable>();
                    Shader.SetGlobalVector("_SF_RevealAt", Vector4.zero); yield return null; Physics.SyncTransforms();
                    var bare = 0; wall.GetComponent<Renderer>().forceRenderingOff = true; bare = Red(); wall.GetComponent<Renderer>().forceRenderingOff = false;
                    var finger = (Vector2)cam.WorldToScreenPoint(person.transform.position);
                    PlaceReveal.Apply(far, cam.transform.position); yield return null;
                    var alone = Red(); var none = Interactable.Under(cam, finger);
                    PlaceReveal.Fighters(new[] { (far, 0f), (aside, 0f) }); PlaceReveal.Apply(far, cam.transform.position);
                    var seen = Red(); var got = Interactable.Under(cam, finger);
                    yield return null; yield return null; PlaceReveal.Apply(far, cam.transform.position); var after = Red();
                    says.Add($"{name}, a fighter aside: {bare} with no wall, {alone} by the player's opening, {seen} by their own, {after} once the fight is over; the finger {(none == null ? "stopped" : "through")}, then {(got == it ? "on them" : "stopped")}");
                    if (bare < 40) bad.Add($"{name}: the one aside is out of the picture: the test is no test");
                    if (alone > bare / 10 || after > bare / 10 || none != null) bad.Add($"{name}: seen or tapped without an opening of their own");
                    if (seen < bare * 0.8f || got != it) bad.Add($"{name}: a fighter behind it is not seen or not tapped");
                    Object.Destroy(wall); yield return null;
                }
            }
            finally { Shader.SetGlobalVector("_SF_RevealAt", Vector4.zero); Shader.SetGlobalFloat("_SF_RevealCount", 0f); foreach (var o in made) if (o != null) Object.Destroy(o); }
            Debug.Log("PlacesPlayTests: the see-through: " + string.Join("; ", says));
            Assert.That(bad, Is.Empty, string.Join("; ", says));
        }
    }
}
