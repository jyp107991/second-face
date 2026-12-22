using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using SecondFace.Core.Content;
using SecondFace.Core.Scene;
using SecondFace.Core.World;
using SecondFace.Game.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;
using UnityEngine.Rendering;

namespace SecondFace.EditorTools
{
    /// <summary>
    /// Places as prefabs (BUILD_PLAN §6.A.5, step 20): each built place's map read by Core <see cref="PlacePlan"/> and made
    /// into Assets/SecondFace/Prefabs/places/&lt;id&gt;.prefab, Addressable at places/&lt;id&gt; in places-&lt;region&gt;, listed
    /// in World/PlaceSet.asset. Buildings are made in code from the plan, merged per building into a shell (walls,
    /// floor) and a roof (a child of its own, so an interior can open by hiding it): walls with their doorways and
    /// windows cut, trims by material (adobe parapets, lintels and vigas; brick and concrete copings and sills; timber
    /// corner posts and frames; scrap walls of mismatched sheets), flat roofs inside the parapet, patchwork tin gables
    /// and lean-tos with overhangs. Fences come from the frontier kit, low walls and a cell's bars are made; doors, shutters
    /// and every prop are kit prefabs (nested); the ground's streets and rubble are road-shader patches with ragged edges,
    /// its paving whole tiles; lights and markers come from the map. Meshes are stored together in
    /// Prefabs/places/&lt;id&gt;/meshes.asset (<see cref="PlaceMeshes"/>; rebuilt in place: the same map gives the same meshes).
    ///
    /// Which places, from which maps, by which kit is Core <see cref="PlaceWorks"/>: the megacity's districts are the city
    /// kit's (PlaceBuilder.City.cs, Core <see cref="CityKit"/>), a region's country is laid round and under the frontier's
    /// buildings (PlaceBuilder.Regions.cs, Core <see cref="RegionKit"/>), and the maps under, over or beside a place
    /// (Core <see cref="PlaceCells"/>) are children of its prefab at their offsets, so an interior opens at once.
    ///
    /// Only what changed is built: a place's maps, its place in the world and this code are hashed, the hash kept beside the
    /// prefabs (<see cref="ManifestPath"/>, with what the place measured).
    /// </summary>
    public static partial class PlaceBuilder
    {
        public const string Dir = "Assets/SecondFace/Prefabs/places";
        public const string SetPath = "Assets/SecondFace/World/PlaceSet.asset";
        public const string ManifestPath = Dir + "/built.json";

        private const string Frontier = PlaceKinds.Frontier, Furnish = PlaceKinds.Furnish;

        /// <summary>What a place was built from, and what it came to.</summary>
        public sealed class Made
        {
            public string Hash;
            /// <summary>A place of the story, or a ruin beside the roads.</summary>
            public string Set;
            public double Seconds;
            /// <summary>The prefab and its own meshes on disk.</summary>
            public long Bytes;
            /// <summary>Its own meshes and the props' (their nearest level); renderers; a submesh of each renderer is a draw at most.</summary>
            public int Triangles, OwnTriangles, Renderers, Submeshes, Lights, Cells;
        }

        /// <summary>The places built last time (id → what it was built from).</summary>
        public static SortedDictionary<string, Made> Manifest()
        {
            var made = File.Exists(ManifestPath) ? JsonConvert.DeserializeObject<SortedDictionary<string, Made>>(File.ReadAllText(ManifestPath)) : null;
            return new SortedDictionary<string, Made>(made ?? new SortedDictionary<string, Made>(), StringComparer.Ordinal);
        }

        /// <summary>Wall thickness by material, metres.</summary>
        private static float Thickness(string kind) => kind switch
        {
            "adobe" => 0.45f, "brick" => 0.3f, "concrete" => 0.3f, "wood" => 0.18f, "rock" => 0.8f, _ => 0.1f,
        };

        /// <summary>A wall's library material.</summary>
        private static string WallMaterial(string kind) => kind switch
        {
            "adobe" => "adobe", "brick" => "brick", "concrete" => "concrete_wall", "wood" => "planks", "rock" => "rock", "metal" => "steel_painted", _ => "scrap",
        };

        private static string FloorMaterial(string floor) => floor switch
        {
            "wood" => "wood_floor", "concrete" => "concrete", "metal" => "metal_plate", "tile" => "tiles", "grate" => "grate", _ => "scrub_soil",
        };

        // --- what is built ---------------------------------------------------------------------------------------------

        /// <summary>Builds the places that changed: the story's and the ruins.</summary>
        [MenuItem("Second Face/Build places")]
        public static PlaceSet Build()
        {
            // (batch mode has no arguments of its own to a method: SF_PLACES=all, or place ids and the words story, ruins)
            var asked = (Environment.GetEnvironmentVariable("SF_PLACES") ?? "").Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return Build(asked, out _);
        }

        [MenuItem("Second Face/Build places (all again)")]
        public static PlaceSet BuildAll() => Build(new[] { "all" }, out _);

        /// <summary>The batch entry (tools/unity/editor.sh run SecondFace.EditorTools.PlaceBuilder.BuildBatch): as
        /// <see cref="Build()"/>, failing the run when a place could not be made.</summary>
        public static void BuildBatch()
        {
            var asked = (Environment.GetEnvironmentVariable("SF_PLACES") ?? "").Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var set = Build(asked, out var failed);
            if (set == null) throw new InvalidOperationException("PlaceBuilder: nothing to build from");
            if (failed.Count > 0) throw new InvalidOperationException($"PlaceBuilder: not built: {string.Join(", ", failed)}");
        }

        /// <summary>Builds what changed, and what is <paramref name="asked"/> for whether it changed or not.</summary>
        private static PlaceSet Build(IReadOnlyCollection<string> asked, out List<string> failed)
        {
            failed = new List<string>();
            const string content = "Assets/StreamingAssets/content", world = "Assets/StreamingAssets/world";
            if (!File.Exists($"{content}/maps.json")) { Debug.LogWarning("PlaceBuilder: no content export (npm run export)"); return null; }
            var db = new ContentDb();
            foreach (var name in ContentDb.Registries)
                if (File.Exists($"{content}/{name}.json")) db.Load(name, File.ReadAllText($"{content}/{name}.json"));
            Registry.Load(db);
            var layout = WorldLayout.Read(File.ReadAllText($"{world}/places.json"), File.ReadAllText($"{world}/roads.json"));
            var settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
            Directory.CreateDirectory(Dir);
            var ruins = new HashSet<string>(PlaceWorks.Ruins(layout));
            var ids = PlaceWorks.Ids.Concat(ruins.OrderBy(r => r, StringComparer.Ordinal)).ToList();
            var made = Manifest();
            foreach (var gone in made.Keys.Where(k => !ids.Contains(k)).ToList()) made.Remove(gone);
            var rules = Rules();
            var worldHash = Hash(File.ReadAllText($"{world}/places.json"), File.ReadAllText($"{world}/roads.json"));
            var entries = new List<PlaceSet.Entry>();
            var built = 0; var total = System.Diagnostics.Stopwatch.StartNew();
            foreach (var id in ids)
            {
                if (!layout.Places.TryGetValue(id, out var info) || info.Map == null || !Registry.Maps.TryGetValue(info.Map, out var map)) { Debug.LogWarning($"PlaceBuilder: {id} has no map"); continue; }
                var set0 = ruins.Contains(id) ? "ruins" : "story";
                var path = $"{Dir}/{id}.prefab";
                var maps = new[] { map }.Concat(PlaceCells.Of(id).Select(c => Registry.Maps.TryGetValue(c.Map, out var m) ? m : null)).Where(m => m != null).ToList();
                // (a district's skyline and a way's other end stand on the world round it)
                var wide = PlaceWorks.City(info.Map) || maps.Any(m => PlaceExits.Of(m).Count > 0);
                var hash = Hash(maps.Select(m => JsonConvert.SerializeObject(m)).Append(rules).Append(JsonConvert.SerializeObject(info)).Append(wide ? worldHash : "").ToArray());
                var force = asked.Contains("all") || asked.Contains(set0) || asked.Contains(id);
                if (force || !File.Exists(path) || !made.TryGetValue(id, out var was) || was.Hash != hash)
                {
                    var clock = System.Diagnostics.Stopwatch.StartNew();
                    try
                    {
                        var stats = Make(id, info, map, layout, set0 == "ruins");
                        stats.Hash = hash; stats.Set = set0; stats.Seconds = Math.Round(clock.Elapsed.TotalSeconds, 2);
                        made[id] = stats;
                        built++;
                        Debug.Log($"PlaceBuilder: {id}: built in {stats.Seconds:0.00} s, {stats.Triangles} triangles, {stats.Renderers} renderers, {stats.Submeshes} submeshes");
                    }
                    catch (Exception e) { Debug.LogError($"PlaceBuilder: {id} failed: {e}"); failed.Add(id); made.Remove(id); }
                    _climate = null;
                    if (built % 8 == 7) EditorUtility.UnloadUnusedAssetsImmediate();
                }
                var guid = AssetDatabase.AssetPathToGUID(path);
                if (string.IsNullOrEmpty(guid) || !File.Exists(path)) continue;
                var group = Group(settings, set0 == "ruins" ? "places-ruins" : $"places-{info.Region}");
                var entry = settings.CreateOrMoveEntry(guid, group, false, false);
                entry.address = $"places/{id}";
                EditorUtility.SetDirty(group);
                entries.Add(new PlaceSet.Entry { Id = id, Address = entry.address });
            }
            MaterialEntries(settings);
            var set = AssetDatabase.LoadAssetAtPath<PlaceSet>(SetPath);
            var fresh = set == null;
            if (fresh) set = ScriptableObject.CreateInstance<PlaceSet>();
            set.Entries = entries.ToArray();
            Directory.CreateDirectory(Path.GetDirectoryName(SetPath));
            if (fresh) AssetDatabase.CreateAsset(set, SetPath); else EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            SharedContent.Build(settings);
            foreach (var (id, m) in made) m.Bytes = Bytes(id);
            if (built > 0 || !File.Exists(ManifestPath))
            {
                File.WriteAllText(ManifestPath, JsonConvert.SerializeObject(made, Formatting.Indented) + "\n");
                AssetDatabase.ImportAsset(ManifestPath);
            }
            string Sum(string set1) { var l = made.Values.Where(m => m.Set == set1).ToList(); return $"{l.Count} places, {l.Sum(m => m.Bytes) / 1048576.0:0.0} MB, {l.Sum(m => m.Seconds):0} s"; }
            Debug.Log($"PlaceBuilder: {built} built of {entries.Count} in {total.Elapsed.TotalSeconds:0} s ({failed.Count} failed); the story's: {Sum("story")}; the ruins: {Sum("ruins")}");
            return set;
        }

        /// <summary>A place's prefab and its own meshes on disk, bytes.</summary>
        private static long Bytes(string id)
        {
            long n = File.Exists($"{Dir}/{id}.prefab") ? new FileInfo($"{Dir}/{id}.prefab").Length : 0;
            if (Directory.Exists($"{Dir}/{id}")) n += Directory.GetFiles($"{Dir}/{id}", "*.asset").Sum(f => new FileInfo(f).Length);
            return n;
        }

        /// <summary>The code a place is built by, hashed: a change to a rule builds every place again.</summary>
        private static string Rules()
        {
            var core = new[] { "PlacePlan", "PlaceKinds", "PlaceCells", "PlaceExits", "PlaceGates", "PlaceWorks", "PlaceYards", "CityKit", "RegionKit" };
            var files = Directory.GetFiles("Assets/SecondFace/Editor/Build", "PlaceBuilder*.cs").Concat(core.Select(c => $"Assets/SecondFace/Core/World/{c}.cs"));
            return Hash(files.Select(f => f.Replace('\\', '/')).OrderBy(f => f, StringComparer.Ordinal).Select(f => File.Exists(f) ? File.ReadAllText(f).Replace("\r", "") : f).ToArray());
        }

        private static string Hash(params string[] texts)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            var bytes = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(string.Join("\u0001", texts)));
            return BitConverter.ToString(bytes, 0, 8).Replace("-", "").ToLowerInvariant();
        }

        private static AddressableAssetGroup Group(AddressableAssetSettings settings, string name, BundledAssetGroupSchema.BundlePackingMode mode = BundledAssetGroupSchema.BundlePackingMode.PackSeparately)
        {
            var group = settings.FindGroup(name) ?? settings.CreateGroup(name, false, false, false, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
            var bundled = group.GetSchema<BundledAssetGroupSchema>();
            bundled.BundleMode = mode;
            bundled.Compression = BundledAssetGroupSchema.BundleCompressionMode.LZ4;
            bundled.BuildPath.SetVariableByName(settings, AddressableAssetSettings.kLocalBuildPath);
            bundled.LoadPath.SetVariableByName(settings, AddressableAssetSettings.kLocalLoadPath);
            return group;
        }

        // --- the prefab ------------------------------------------------------------------------------------------------

        /// <summary>A place: its surface map at its middle, and each map it holds (<see cref="PlaceCells"/>) as a child at its
        /// offset, named by the map.</summary>
        private static Made Make(string id, PlaceInfo info, MapDef surface, WorldLayout layout, bool ruin)
        {
            var meshDir = $"{Dir}/{id}";
            Directory.CreateDirectory(meshDir);
            Open(meshDir);
            var stored = new HashSet<string>();
            var unknown = new Dictionary<string, int>();
            var root = new GameObject(id);
            var summary = new List<string>();
            var cells = 0;
            var reveal = Raise(root.transform, surface, null, id, info, layout, ruin, meshDir, stored, unknown, summary);
            foreach (var cell in PlaceCells.Of(id))
            {
                if (!Registry.Maps.TryGetValue(cell.Map, out var map)) { Debug.LogWarning($"PlaceBuilder: {id}: no map {cell.Map}"); continue; }
                var holder = Child(root.transform, cell.Map);
                var offset = new Vector3(cell.X, cell.Y, cell.Z);
                holder.localPosition = offset;
                reveal |= Raise(holder, map, cell, id, info, layout, false, meshDir, stored, unknown, summary);
                var (w, d) = PlaceCells.Size(map);
                if (!cell.Below)
                {
                    // a storey or a district standing clear over the place is drawn while the player is in it
                    var apart = holder.gameObject.AddComponent<PlaceBuilding>();
                    apart.Map = cell.Map;
                    apart.Footprint = new Vector4(-w / 2 - 1f, -d / 2 - 1f, w / 2 + 1f, d / 2 + 1f);
                    apart.Floor = -PlaceCells.Under; apart.Height = PlaceCells.Headroom;
                    apart.Cavern = true;
                }
                // (a NavMesh of its own: they stand far apart)
                var own = holder.gameObject.AddComponent<PlaceNav>();
                own.Centre = new Vector3(0, 3f, 0); own.Size = new Vector3(w + 8f, 14f, d + 8f);
                cells++;
            }
            // the place opens the building the player walks into; its NavMesh is built where it is put
            root.AddComponent<PlaceInteriors>();
            // what is drawn by the city's shader dissolves round the player where it stands between them and the camera
            if (reveal) root.AddComponent<PlaceReveal>();
            var nav = root.AddComponent<PlaceNav>();
            var (sw, sd) = PlaceCells.Size(surface);
            nav.Centre = new Vector3(0, 14f, 0); nav.Size = new Vector3(sw + 24f, 40f, sd + 24f);

            // meshes of an earlier build that this one no longer makes (and the files they had one by one)
            foreach (var m in _kept.Where(k => !stored.Contains(k.Key)).Select(k => k.Value).Where(m => m != null)) UnityEngine.Object.DestroyImmediate(m, true);
            foreach (var old in Directory.GetFiles(meshDir, "*.asset").Select(p => p.Replace('\\', '/')).Where(p => !p.EndsWith("/" + MeshFile, StringComparison.Ordinal)))
                AssetDatabase.DeleteAsset(old);
            EditorUtility.SetDirty(_file);
            AssetDatabase.SaveAssets();   // (before the prefab, which refers to them)
            var stats = Measure(root);
            stats.Cells = cells;
            PrefabUtility.SaveAsPrefabAsset(root, $"{Dir}/{id}.prefab", out var saved);
            UnityEngine.Object.DestroyImmediate(root);
            if (!saved) throw new IOException($"{id}.prefab was not saved");
            Debug.Log($"PlaceBuilder: {id}: {string.Join("; ", summary)}" + (unknown.Count > 0 ? $"; no model for {string.Join(", ", unknown.Select(kv => $"{kv.Key} ×{kv.Value}"))}" : ""));
            return stats;
        }

        private static Made Measure(GameObject root)
        {
            var m = new Made { Lights = root.GetComponentsInChildren<Light>(true).Length };
            // (a kit's lower levels of detail are never drawn with its first)
            var lower = new HashSet<Renderer>(root.GetComponentsInChildren<LODGroup>(true).SelectMany(g => g.GetLODs().Skip(1)).SelectMany(l => l.renderers).Where(r => r != null));
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (lower.Contains(r) || !r.TryGetComponent<MeshFilter>(out var f) || f.sharedMesh == null) continue;
                m.Renderers++;
                m.Submeshes += f.sharedMesh.subMeshCount;
                var t = 0;
                for (var s = 0; s < f.sharedMesh.subMeshCount; s++) t += (int)(f.sharedMesh.GetIndexCount(s) / 3);
                m.Triangles += t;
                if (AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(Dir)) m.OwnTriangles += t;
            }
            return m;
        }

        /// <summary>One map of a place under <paramref name="parent"/>, by the kit it is built with. True when it is drawn by the
        /// city's shader.</summary>
        private static bool Raise(Transform parent, MapDef map, PlaceCells.Cell cell, string id, PlaceInfo info, WorldLayout layout, bool ruin, string meshDir, HashSet<string> stored, Dictionary<string, int> unknown, List<string> summary)
        {
            var plan = PlaceWorks.Plan(map);
            var prefix = cell != null ? cell.Map + "_" : "";
            var what = $"{(cell != null ? cell.Map + ": " : "")}{plan.Rooms.Count} buildings, {plan.Walls.Count} walls ({plan.Walls.Sum(w => w.Openings.Count)} openings), {plan.Fences.Count} fences, {plan.Items.Count} props, {plan.Lamps.Count} lights";
            if (PlaceWorks.City(map.Id))
            {
                _climate = null;
                var city = PlaceWorks.District(map, plan, id, layout);
                CityLayer(parent, plan, city, cell, meshDir, prefix, stored, unknown);
                Gates(parent, map, plan, layout, meshDir, prefix, stored);
                summary.Add($"{what}, the {city.Style.Id} kit: {city.Pieces.Count} pieces, {city.Towers.Count} towers, {city.Pools.Count} pools, a view about {CityKit.EstimateDraws(city)} draws");
                return true;
            }
            var look = PlaceWorks.Look(map.Id, info.Region);
            _climate = look != null ? RegionKit.ClimateOf(look.Climate) : null;
            var region = look != null ? RegionKit.Build(plan, map, look, PlaceWorks.Seed(map), cell) : null;
            Layer(parent, plan, region, cell, ruin, meshDir, prefix, stored, unknown, new Hasher(Stable(prefix + id)));
            Gates(parent, map, plan, layout, meshDir, prefix, stored);
            summary.Add(region == null ? what : $"{what}, {look.Id}: {region.Pieces.Count} pieces, {region.Extras.Count} things about, {region.Tracks.Count} tracks, {region.Holes.Count} holes");
            _climate = null;
            return region != null;
        }

        /// <summary>One map's layer of a place under <paramref name="parent"/> (positions local to it): buildings (shell and
        /// roof per room), fittings, fences, ground, props, dressing, lights, markers, and the country of its
        /// <paramref name="region"/> round and under them. A <paramref name="cell"/> under the ground opens as one building
        /// (the shelter is seen whole), its border walls have no windows, and nothing is dressed. A <paramref name="ruin"/>'s
        /// walls stand broken and its roofs have fallen in.</summary>
        private static void Layer(Transform parent, PlacePlan plan, RegionKit.Region region, PlaceCells.Cell cell, bool ruin, string meshDir, string prefix, HashSet<string> stored, Dictionary<string, int> unknown, Hasher rng)
        {
            var below = cell is { Below: true };
            var buildings = Child(parent, "buildings");
            // one shell and one roof per room; walls that close no room in "walls"
            var shells = plan.Rooms.Select(_ => new Geo()).ToArray();
            var roofs = plan.Rooms.Select(_ => new Geo()).ToArray();
            var loose = new Geo();
            var fittings = new List<(string Model, Vector3 At, Quaternion Rot, int Room, float Open)>();
            var roofThings = new List<(string Model, Vector3 At, Quaternion Rot, int Room, float Open)>();
            for (var w = 0; w < plan.Walls.Count; w++)
            {
                var wall = plan.Walls[w];
                if (below) wall.Openings.RemoveAll(o => o.Kind == PlacePlan.OpeningKind.Window);
                var geo = wall.Room >= 0 ? shells[wall.Room] : loose;
                var room = wall.Room >= 0 ? plan.Rooms[wall.Room] : null;
                Wall(geo, wall, room, rng.For(w), fittings, ruin);
            }
            foreach (var room in plan.Rooms)
            {
                Floor(shells[room.Index], plan, room, region);
                // (a room inside a roofed one has that one's roof over it)
                if (plan.Rooms.Any(o => o != room && o.Roof != "none" && o.Height >= room.Height - 0.05f && o.Width * o.Depth > room.Width * room.Depth
                    && o.X0 <= room.X0 + 0.1f && o.Z0 <= room.Z0 + 0.1f && o.X1 >= room.X1 - 0.1f && o.Z1 >= room.Z1 - 0.1f)) continue;
                Roof(roofs[room.Index], room, plan, rng.For(1000 + room.Index), below || ruin ? null : roofThings, ruin);
            }
            // solid masses: rock as a heap of boulders, a thick wall as one block with a coping (a region makes its own)
            var rocks = new List<PlacePlan.Mass>();
            for (var k = 0; k < plan.Masses.Count; k++)
            {
                if (region != null && region.Masses.Contains(k)) continue;
                var mass = plan.Masses[k];
                if (mass.Kind == "rock" && !below) { rocks.Add(mass); continue; }
                var size = new Vector3(mass.X1 - mass.X0, mass.Height, mass.Z1 - mass.Z0);
                var centre = new Vector3((mass.X0 + mass.X1) / 2, mass.Height / 2, (mass.Z0 + mass.Z1) / 2);
                loose.Box(centre, size, WallMaterial(mass.Kind));
                loose.Box(centre + Vector3.up * (mass.Height / 2 + 0.04f), size + new Vector3(0.06f, -mass.Height + 0.08f, 0.06f), "concrete");
            }
            // under the ground every tile stands on something: a slab under all of the map but its water (rooms' floors lie on it)
            if (below)
                foreach (var r in Rectangles(plan, k => !plan.Void[k] && (region == null || !(region.Wet[k] || region.Deck[k]))))
                    loose.Box(new Vector3((r.X0 + r.X1) / 2, -0.05f, (r.Z0 + r.Z1) / 2), new Vector3(r.X1 - r.X0, 0.1f, r.Z1 - r.Z0), "concrete");
            var built = new PlaceBuilding[plan.Rooms.Count];
            PlaceBuilding whole = null;
            if (below)
            {
                // the shelter opens whole: one building over all its rooms, its ceilings and fittings gathered
                whole = parent.gameObject.AddComponent<PlaceBuilding>();
                whole.Map = plan.Id;
                whole.Footprint = new Vector4(-plan.Width / 2, -plan.Depth / 2, plan.Width / 2, plan.Depth / 2);
                whole.Floor = 0.15f;
                whole.Height = plan.Rooms.Count > 0 ? plan.Rooms.Max(r => r.Height) + 0.5f : PlacePlan.Storey;
                whole.Roof = Child(parent, "ceilings");
                whole.Fittings = Child(parent, "fittings_inside");
                whole.Underground = true;
                whole.Lit = _climate?.Id switch { "clean" => 1f, "city" => 0.5f, _ => 0f };
            }
            for (var r = 0; r < plan.Rooms.Count; r++)
            {
                var room = plan.Rooms[r];
                var b = Child(buildings, $"building_{r}_{room.Wall}");
                Renderer(b, "shell", shells[r], $"{meshDir}/{prefix}building_{r}_shell.asset", stored, true);
                Renderer(whole != null ? whole.Roof : b, whole != null ? $"ceiling_{r}" : "roof", roofs[r], $"{meshDir}/{prefix}building_{r}_roof.asset", stored, true);
                if (whole != null) { built[r] = whole; continue; }
                var pb = b.gameObject.AddComponent<PlaceBuilding>();
                pb.Map = plan.Id;
                pb.Footprint = new Vector4(room.X0, room.Z0, room.X1, room.Z1);
                pb.Floor = FloorTop(room);
                pb.Height = room.Height + (room.Roof is "tin" or "pitched" ? RoofRise + 0.4f : 0.5f);
                pb.Roof = b.Find("roof") ?? Child(b, "roof");
                pb.Fittings = Child(b, "fittings");
                built[r] = pb;
            }

            // doors and shutters with their building, roof clutter on its roof (they hide when it opens), the rest loose
            var fitted = Child(parent, "fittings");
            foreach (var f in fittings.Select(x => (x, false)).Concat(roofThings.Select(x => (x, true))))
            {
                var (fit, onRoof) = f;
                var into = fit.Room < 0 ? fitted : onRoof ? built[fit.Room].Roof : built[fit.Room].Fittings;
                ApplyFitting(fit, into);
            }

            // fences: the frontier kit's wire fence every 2 m, posts at gates; low walls; inside a room, a cell's bars
            var fences = Child(parent, "fences");
            var bars = new Geo();
            for (var k = 0; k < plan.Fences.Count; k++)
            {
                if (region != null && region.Fences.Contains(k)) continue;
                var fence = plan.Fences[k];
                if (fence.Room >= 0) Bars(bars, fence, plan.Rooms[fence.Room]);
                else if (fence.Kind is "concrete" or "brick" or "metal") Parapet(loose, fence);
                else Fence(fence, fences);
            }
            if (!bars.Empty) Renderer(fences, "bars", bars, $"{meshDir}/{prefix}bars.asset", stored, true);
            if (!loose.Empty) Renderer(Child(parent, "walls"), "walls", loose, $"{meshDir}/{prefix}walls.asset", stored, true);

            // the ground outside: streets of beaten earth and rubble, blurred into the country round them; paving in whole tiles
            var ground = Child(parent, "ground");
            foreach (var floor in plan.Ground.Where(g => g != null && g != "water").Distinct().OrderBy(g => g, StringComparer.Ordinal))
                GroundPatch(ground, plan, region, cell != null, floor, $"{meshDir}/{prefix}ground_{floor}.asset", stored, rng);

            // props
            var props = Child(parent, "props");
            for (var k = 0; k < plan.Items.Count; k++)
            {
                var item = plan.Items[k];
                var y = item.Room >= 0 ? FloorTop(plan.Rooms[item.Room]) : 0f;
                if (item.Room >= 0 && region != null && plan.TileAt(item.X, item.Z) is var tile && tile >= 0 && plan.Water[tile] > 0) y = region.Look.Level - region.Look.Wade;
                var (at, yaw) = region != null && region.Items.TryGetValue(k, out var moved) ? (new Vector3(moved.X, moved.Y, moved.Z), moved.Yaw) : (new Vector3(item.X, y, item.Z), item.Yaw);
                Prop(props, plan, item, at, yaw, unknown);
            }

            if (region != null) Country(parent, plan, region, cell, meshDir, prefix, stored);
            // what people leave against their walls, awnings over street doors, the saloon's porch
            if (cell == null && !ruin) Dress(plan, Child(parent, "dressing"), rng.For(5000), region);
            // and the yards between, off the ways people walk: the small scenes a lived-in place is made of (play-ch1 T43)
            if (!ruin && (cell == null || cell.Kind == PlaceCells.Kind.Roof)) Yards(plan, Child(parent, "yards"), Stable(prefix + plan.Id), region?.Look.Yards);
            if (rocks.Count > 0) Rocks(rocks, Child(parent, "rock"), rng.For(6000));

            Lights(parent, plan);
            Markers(parent, plan);
        }

        /// <summary>A map's prop as its kit's model (Core <see cref="PlaceKinds"/>).</summary>
        private static void Prop(Transform props, PlacePlan plan, PlacePlan.Item item, Vector3 at, float yaw, Dictionary<string, int> unknown)
        {
            var model = PlaceKinds.For(plan.Id, item.Kind, item.Id);
            var go = model != null ? Instance(model.Path, props) : null;
            if (go == null) { unknown[item.Kind] = unknown.TryGetValue(item.Kind, out var c) ? c + 1 : 1; return; }
            go.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            go.transform.localScale = Vector3.one * model.Scale * item.Scale;
            if (item.Id != null) go.name = item.Id;
        }

        /// <summary>The map's lights: realtime points, no shadows (BUILD_PLAN §6.A.6: ≤ 4 visible, the rest emissive).</summary>
        private static void Lights(Transform parent, PlacePlan plan)
        {
            var lights = Child(parent, "lights");
            foreach (var l in plan.Lamps)
            {
                var go = Child(lights, "light").gameObject;
                go.transform.localPosition = new Vector3(l.X, l.Height + (l.Room >= 0 ? FloorTop(plan.Rooms[l.Room]) : 0f), l.Z);
                var light = go.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(((l.Color >> 16) & 255) / 255f, ((l.Color >> 8) & 255) / 255f, (l.Color & 255) / 255f);
                light.intensity = l.Intensity;
                light.range = l.Range;
                light.shadows = LightShadows.None;
                light.lightmapBakeType = LightmapBakeType.Realtime;
            }
        }

        private static void Markers(Transform parent, PlacePlan plan)
        {
            var markers = Child(parent, "markers");
            foreach (var m in plan.Markers)
            {
                var go = Child(markers, $"{m.Kind}_{m.Id}").gameObject;
                go.transform.SetLocalPositionAndRotation(new Vector3(m.X, 0, m.Z), Quaternion.Euler(0, m.Yaw, 0));
                var pm = go.AddComponent<PlaceMarker>();
                pm.Kind = m.Kind; pm.Id = m.Id; pm.Ref = m.Ref; pm.Size = new Vector2(m.W, m.D); pm.Map = plan.Id;
            }
        }

        /// <summary>A kit fitting under its parent: a door ajar turns about its hinge (its left edge); doors stay out of
        /// the NavMesh (the doorway is walkable).</summary>
        private static void ApplyFitting((string Model, Vector3 At, Quaternion Rot, int Room, float Open) f, Transform parent)
        {
            var go = Instance(f.Model, parent);
            if (go == null) return;
            // a door leaf is stretched to the doorway (the kit's is made for 1.1 m)
            var door = f.Model.EndsWith("plank_door.fbx");
            var wide = door ? PlacePlan.DoorWidth / PlacePlan.KitDoorWidth : 1f;
            if (door) go.transform.localScale = new Vector3(wide, 1f, 1f);
            if (f.Open != 0)
            {
                var hinge = new GameObject("door").transform;
                hinge.SetParent(parent, false);
                hinge.SetLocalPositionAndRotation(f.At + f.Rot * new Vector3(-0.475f * wide, 0, 0), f.Rot * Quaternion.Euler(0, -f.Open, 0));   // swung in
                go.transform.SetParent(hinge, false);
                go.transform.localPosition = new Vector3(0.475f * wide, 0, 0);
                go.transform.localRotation = Quaternion.identity;
            }
            else go.transform.SetLocalPositionAndRotation(f.At, f.Rot);
            if (door) go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        }

        /// <summary>The top of a room's floor, metres: a slab a step up from the street, boards on joists higher (level
        /// with a porch). Props inside stand on it; doors and windows are cut from it.</summary>
        private static float FloorTop(PlacePlan.Room room) => room == null ? 0f : room.Floor == "wood" ? 0.3f : 0.15f;

        // --- walls -----------------------------------------------------------------------------------------------------

        private static void Wall(Geo geo, PlacePlan.Wall w, PlacePlan.Room room, Hasher rng, List<(string, Vector3, Quaternion, int, float)> fittings, bool ruin = false)
        {
            var a = new Vector3(w.Ax, 0, w.Az);
            var dir = new Vector3(w.Bx - w.Ax, 0, w.Bz - w.Az);
            var len = dir.magnitude;
            dir = len > 1e-4f ? dir / len : Vector3.right;
            var outN = w.Exterior ? new Vector3(w.OutX, 0, w.OutZ) : Vector3.Cross(Vector3.up, dir);
            var t = Thickness(w.Kind);
            var h = w.Height;
            var mat = WallMaterial(w.Kind);
            // a piece of the wall from s0 to s1 along it, y0 to y1 up, its thickness centred on the line (offset out by off)
            void Solid(float s0, float s1, float y0, float y1, string m, float thick, float off = 0)
            {
                if (s1 - s0 < 0.01f || y1 - y0 < 0.01f) return;
                var c = a + dir * ((s0 + s1) / 2) + Vector3.up * ((y0 + y1) / 2) + outN * off;
                geo.Box(c, Size(dir, s1 - s0, y1 - y0, thick), m);
            }
            var scrap = w.Kind == "scrap" || w.Kind == "metal";
            var rock = w.Kind == "rock";
            void Body(float s0, float s1, float y0, float y1)
            {
                if (ruin && !rock)
                {
                    // a ruin's wall: broken down in steps, high at some of its corners, nothing over most of its openings
                    var step = w.Kind is "scrap" or "metal" or "wood" ? 1f : 0.7f;
                    for (var s = s0; s < s1 - 0.01f; s += step)
                    {
                        var e = Mathf.Min(s1, s + step);
                        var m = (s + e) / 2;
                        var corner = Mathf.Clamp01(1f - Mathf.Min(m, len - m) / 2.2f) * 0.35f;
                        var stands = Mathf.Clamp(0.3f + rng.Noise(m / 2.6f + 9.1f, 3.7f) * 0.75f + corner + rng.Range((int)(m * 10) + 71, -0.08f, 0.08f), 0.34f, 1f);
                        var top = Mathf.Min(y1, h * stands);
                        if (top > y0 + 0.05f) Solid(s, e, y0, top, scrap ? rng.Range((int)(m * 10) + 73, 0f, 1f) < 0.5f ? "rust" : "scrap" : mat, scrap ? 0.06f : t);
                    }
                    return;
                }
                if (rock)
                {
                    // rock is a mass, not a wall: a tile thick, ragged on top and in plan, open to the sky over a gap
                    if (y0 > 0.01f) return;
                    for (var s = s0; s < s1 - 0.01f; s += 1f)
                    {
                        var e = Mathf.Min(s1, s + 1f);
                        var top = y1 + rng.Range((int)(s * 10) + 61, -0.9f, 1.1f);
                        Solid(s, e, 0, top, "rock", PlacePlan.Tile + rng.Range((int)(s * 10) + 63, -0.3f, 0.5f), rng.Range((int)(s * 10) + 65, -0.25f, 0.25f));
                    }
                    return;
                }
                if (!scrap) { Solid(s0, s1, y0, y1, mat, t); return; }
                // mismatched sheets a metre wide: scrap, tin and rust, standing a little in and out, ragged on top
                var sheets = new[] { "scrap", "tin", "rust", w.Kind == "metal" ? "steel_painted" : "scrap" };
                for (var s = s0; s < s1 - 0.01f; s += 1f)
                {
                    var e = Mathf.Min(s1, s + 1f);
                    var k = rng.Int((int)(s * 10) + 7, sheets.Length);
                    var top = y1 >= h - 0.01f ? y1 + rng.Range((int)(s * 10) + 3, -0.18f, 0.08f) : y1;
                    Solid(s, e, y0, top, sheets[k], 0.05f, rng.Range((int)(s * 10) + 5, -0.03f, 0.03f));
                }
            }
            // openings are cut from the room's floor, not the street: a door is 2.1 m clear above the boards it opens onto
            var lift = FloorTop(room);
            var openings = w.Openings.OrderBy(o => o.At).Select(o => new PlacePlan.Opening
            {
                Kind = o.Kind, At = o.At, Width = o.Width,
                Sill = o.Sill + lift, Top = o.Kind == PlacePlan.OpeningKind.Gate ? o.Top : o.Top + lift,
            }).ToList();
            var cur = -t / 2;
            foreach (var o in openings)
            {
                float l = o.At - o.Width / 2, r = o.At + o.Width / 2;
                Body(cur, l, 0, h);
                Body(l, r, o.Top, h);
                if (o.Kind == PlacePlan.OpeningKind.Window) Body(l, r, 0, o.Sill);
                cur = r;
            }
            Body(cur, len + t / 2, 0, h);
            if (ruin) return;
            if (scrap)
            {
                // the timber frame behind the sheets: a post every two metres, never in a doorway (a post stood in the middle of
                // the scrap and metal rooms' doors and cut them off, the people inside out of reach, 2026-11-16), and one each
                // side of a door or gate as its frame
                bool InDoor(float at) => openings.Any(o => o.Kind != PlacePlan.OpeningKind.Window && Mathf.Abs(o.At - at) < o.Width / 2 + 0.12f);
                for (var s = 0f; s <= len + 0.01f; s += 2f) if (!InDoor(s)) Solid(s - 0.05f, s + 0.05f, 0, h, "planks", 0.1f, -0.08f);
                foreach (var o in openings.Where(o => o.Kind != PlacePlan.OpeningKind.Window))
                    foreach (var side in new[] { -1f, 1f })
                    {
                        var at = o.At + side * (o.Width / 2 + 0.06f);
                        if (at > 0.05f && at < len - 0.05f) Solid(at - 0.05f, at + 0.05f, 0, h, "planks", 0.1f, -0.08f);
                    }
                Solid(-t / 2, len + t / 2, h - 0.12f, h - 0.02f, "planks", 0.1f, -0.08f);
            }

            // trims, outside only
            var exterior = w.Exterior;
            switch (w.Kind)
            {
                case "adobe":
                    Solid(-t / 2 - 0.03f, len + t / 2 + 0.03f, h, h + 0.1f, "adobe", t + 0.06f);
                    Solid(-t / 2 - 0.04f, len + t / 2 + 0.04f, 0, 0.35f, "adobe", t + 0.08f);   // the base, thickened
                    foreach (var o in openings)
                    {
                        Solid(o.At - o.Width / 2 - 0.25f, o.At + o.Width / 2 + 0.25f, o.Top, o.Top + 0.16f, "planks", t + 0.1f);
                        if (o.Kind == PlacePlan.OpeningKind.Window) Solid(o.At - o.Width / 2 - 0.1f, o.At + o.Width / 2 + 0.1f, o.Sill - 0.06f, o.Sill, "planks", t + 0.12f);
                    }
                    // canales: timber spouts through the parapet that drain the flat roof
                    if (exterior && room != null && !LongWall(w, room) && len > 4f)
                        foreach (var s in new[] { len * 0.3f, len * 0.7f })
                            if (rng.Range((int)(s * 10) + 41, 0f, 1f) < 0.7f) Solid(s - 0.1f, s + 0.1f, h - 0.4f, h - 0.26f, "planks", 0.7f, t / 2 + 0.3f);
                    // vigas through the long walls, under the roof
                    if (exterior && room != null && LongWall(w, room))
                        for (var s = 0.6f; s < len - 0.4f; s += 0.9f)
                            if (!openings.Any(o => Mathf.Abs(o.At - s) < o.Width / 2 + 0.1f && o.Top > h - 0.8f))
                                Solid(s - 0.08f, s + 0.08f, h - 0.62f, h - 0.46f, "planks", 0.5f, t / 2 + 0.2f);
                    break;
                case "brick":
                case "concrete":
                    Solid(-t / 2 - 0.03f, len + t / 2 + 0.03f, h, h + 0.08f, "concrete", t + 0.06f);
                    foreach (var o in openings)
                    {
                        Solid(o.At - o.Width / 2 - 0.15f, o.At + o.Width / 2 + 0.15f, o.Top, o.Top + 0.12f, "concrete", t + 0.04f);
                        if (o.Kind == PlacePlan.OpeningKind.Window) Solid(o.At - o.Width / 2 - 0.08f, o.At + o.Width / 2 + 0.08f, o.Sill - 0.05f, o.Sill, "concrete", t + 0.1f);
                    }
                    break;
                case "wood":
                    foreach (var s in new[] { 0f, len }) Solid(s - 0.12f, s + 0.12f, 0, h + 0.08f, "planks", t + 0.08f);
                    Solid(-t / 2, len + t / 2, 0, 0.22f, "planks", t + 0.06f);
                    foreach (var o in openings.Where(o => o.Kind != PlacePlan.OpeningKind.Gate))
                    {
                        Solid(o.At - o.Width / 2 - 0.08f, o.At - o.Width / 2, o.Kind == PlacePlan.OpeningKind.Window ? o.Sill : 0, o.Top, "wood_floor", t + 0.06f);
                        Solid(o.At + o.Width / 2, o.At + o.Width / 2 + 0.08f, o.Kind == PlacePlan.OpeningKind.Window ? o.Sill : 0, o.Top, "wood_floor", t + 0.06f);
                        Solid(o.At - o.Width / 2 - 0.08f, o.At + o.Width / 2 + 0.08f, o.Top, o.Top + 0.1f, "wood_floor", t + 0.06f);
                    }
                    break;
            }

            // doors (kit planks, some ajar) and shutters beside windows
            foreach (var o in openings)
            {
                var at = a + dir * o.At;
                var face = Quaternion.LookRotation(-outN, Vector3.up);   // the kit's front (−z) to the outside
                if (o.Kind == PlacePlan.OpeningKind.Door && !scrap)
                {
                    var open = rng.Range((int)(o.At * 10) + 11, 0f, 1f) < 0.45f ? rng.Range((int)(o.At * 10) + 13, 35f, 75f) : 0f;
                    fittings.Add((Frontier + "plank_door.fbx", at + outN * (t / 2 - 0.06f) + Vector3.up * lift, face, w.Room, open));
                }
                if (o.Kind == PlacePlan.OpeningKind.Window && exterior && (w.Kind == "adobe" || w.Kind == "wood") && rng.Range((int)(o.At * 10) + 17, 0f, 1f) < 0.6f)
                    foreach (var side in new[] { -1f, 1f })
                        fittings.Add((Frontier + "shutter.fbx", at + dir * side * (o.Width / 2 + 0.32f) + outN * (t / 2 + 0.03f) + Vector3.up * o.Sill, face, w.Room, 0f));
            }
        }

        /// <summary>Boulder scans for rock: rock on a map is a cliff or an outcrop, not a wall; each mass is filled with
        /// boulders 2.4 m apart (jittered), turned and tilted at random, scaled to fill their cell and reach the mass's
        /// height, sunk a little into the ground.</summary>
        private static readonly string[] Boulders = { "boulder_01", "rock_09", "coast_land_rocks_02", "namaqualand_boulder_03", "boulder_01" };

        private static void Rocks(List<PlacePlan.Mass> masses, Transform parent, Hasher rng)
        {
            var sizes = new Dictionary<string, Vector3>();
            Vector3 SizeOf(string stem)
            {
                if (sizes.TryGetValue(stem, out var v)) return v;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ContentPrefabs.PathFor($"{ModelLibrary.Dir}/{stem}.fbx")) ?? ContentPrefabs.Bound($"{ModelLibrary.Dir}/{stem}.fbx");
                var mf = prefab != null ? prefab.GetComponentInChildren<MeshFilter>() : null;
                v = mf != null && mf.sharedMesh != null ? Vector3.Scale(mf.sharedMesh.bounds.size, mf.transform.lossyScale) : Vector3.one;
                return sizes[stem] = v;
            }
            var n = 0;
            foreach (var m in masses)
                for (var x = m.X0 + 1.2f; x < m.X1; x += 2.4f)
                    for (var z = m.Z0 + 1.2f; z < m.Z1; z += 2.4f)
                    {
                        n++;
                        var stem = Boulders[rng.Int(n * 7 + 1, Boulders.Length)];
                        var size = SizeOf(stem);
                        var foot = Mathf.Max(0.3f, Mathf.Max(size.x, size.z));
                        var scale = rng.Range(n * 7 + 2, 2.6f, 3.6f) / foot;
                        // tall enough to make the mass's height, never a pillar
                        scale = Mathf.Max(scale, Mathf.Min(m.Height * rng.Range(n * 7 + 3, 0.8f, 1.2f) / Mathf.Max(0.3f, size.y), scale * 1.8f));
                        var go = Instance($"{ModelLibrary.Dir}/{stem}.fbx", parent);
                        if (go == null) continue;
                        var at = new Vector3(x + rng.Range(n * 7 + 4, -0.6f, 0.6f), -0.3f, z + rng.Range(n * 7 + 5, -0.6f, 0.6f));
                        go.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(rng.Range(n * 7 + 6, -8f, 8f), rng.Range(n * 7 + 7, 0f, 360f), rng.Range(n * 7 + 8, -8f, 8f)));
                        go.transform.localScale = Vector3.one * scale;
                    }
        }

        /// <summary>
        /// Dressing (what the map does not place but a lived-in town has): along each building's outer walls, every 1.6 m
        /// or so a chance of a barrel, crates, a planter, scrap or tyres against the wall, a chair by a door; an awning over
        /// a door that opens onto a street; the timber hall's street front a porch. Kept clear of doorways, of the map's
        /// own props and of its markers (where people stand and walk).
        /// </summary>
        private static void Dress(PlacePlan plan, Transform parent, Hasher rng, RegionKit.Region region)
        {
            var taken = plan.Items.Select(i => new Vector2(i.X, i.Z)).Concat(plan.Markers.Where(m => m.W == 0).Select(m => new Vector2(m.X, m.Z))).ToList();
            bool Clear(Vector2 p, float r) => taken.All(q => (q - p).sqrMagnitude > r * r);
            string GroundAt(float x, float z)
            {
                int i = Mathf.FloorToInt((x + plan.Width / 2) / PlacePlan.Tile), j = Mathf.FloorToInt((plan.Depth / 2 - z) / PlacePlan.Tile);
                if (i < 0 || j < 0 || i >= plan.Columns || j >= plan.Rows) return null;
                var k = j * plan.Columns + i;
                return plan.Ground[k] == "water" || plan.Water[k] > 0 || plan.Void[k] ? null : plan.Ground[k];
            }
            // on the narrow walks of a place on piles, and by its track, nothing is left lying; nor in what already stands there
            if (region != null)
            {
                foreach (var e in region.Extras) taken.Add(new Vector2(e.X, e.Z));
                foreach (var kv in region.Items) taken.Add(new Vector2(kv.Value.X, kv.Value.Z));
            }
            bool Room(Vector3 at, Vector3 outN)
            {
                if (region == null) return true;
                if (region.Tracks.Any(t => t.AlongX ? Mathf.Abs(at.z - t.Az) < 2.2f && at.x > Mathf.Min(t.Ax, t.Bx) && at.x < Mathf.Max(t.Ax, t.Bx) : Mathf.Abs(at.x - t.Ax) < 2.2f && at.z > Mathf.Min(t.Az, t.Bz) && at.z < Mathf.Max(t.Az, t.Bz))) return false;
                return GroundAt(at.x + outN.x * 2f, at.z + outN.z * 2f) != null;
            }
            void Put(string model, Vector3 at, float yaw)
            {
                var go = Instance(model, parent);
                if (go == null) return;
                go.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
                taken.Add(new Vector2(at.x, at.z));
            }
            for (var wi = 0; wi < plan.Walls.Count; wi++)
            {
                var w = plan.Walls[wi];
                if (!w.Exterior || w.Room < 0) continue;
                var a = new Vector3(w.Ax, 0, w.Az);
                var dir = new Vector3(w.Bx - w.Ax, 0, w.Bz - w.Az);
                var len = dir.magnitude;
                if (len < 1f) continue;
                dir /= len;
                var outN = new Vector3(w.OutX, 0, w.OutZ);
                var t = Thickness(w.Kind);
                var steep = plan.Rooms[w.Room].Roof == "pitched";
                var face = Quaternion.LookRotation(-outN, Vector3.up).eulerAngles.y;
                var r = rng.For(wi);
                // awnings and porches over doors that open onto a street
                var porched = false;
                foreach (var o in w.Openings.Where(o => o.Kind == PlacePlan.OpeningKind.Door))
                {
                    var door = a + dir * o.At;
                    var street = GroundAt(door.x + outN.x * 3f, door.z + outN.z * 3f);
                    if (street != "dirt" || !Room(door + outN * 1.5f, outN)) continue;
                    if (w.Kind == "wood" && steep && region != null) continue;   // (a cabin's eaves are its porch)
                    if (w.Kind == "wood")
                    {
                        // the hall's front: a boardwalk porch along the whole wall
                        for (var s = 2f; s <= len - 2f + 0.01f; s += 4f) Put(Frontier + "porch.fbx", a + dir * s + outN * (t / 2), face);
                        porched = true;
                        break;
                    }
                    if (r.Range((int)(o.At * 10) + 1, 0f, 1f) < 0.6f && (w.Kind == "adobe" || w.Kind == "brick" || w.Kind == "scrap"))
                        Put(Frontier + "awning.fbx", door + outN * (t / 2), face);
                }
                if (porched) continue;
                // clutter against the wall
                var models = w.Kind == "scrap" || w.Kind == "metal"
                    ? new[] { "barrel_rust", "crate_stack", "tire_pile", "debris", "barrel_rust" }
                    : new[] { "barrel_rust", "crate_stack", "planter", "barrel_rust", "debris", "crate_stack" };
                for (var s = 0.9f; s <= len - 0.9f; s += 1.6f)
                {
                    if (w.Openings.Any(o => o.Kind != PlacePlan.OpeningKind.Window && Mathf.Abs(o.At - s) < o.Width / 2 + 1.0f)) continue;
                    if (r.Range((int)(s * 10) + 21, 0f, 1f) > 0.28f) continue;
                    var m = models[r.Int((int)(s * 10) + 23, models.Length)];
                    var path = m == "tire_pile" || m == "debris" || m == "planter" ? Furnish + m + ".fbx" : Frontier + m + ".fbx";
                    var off = t / 2 + (m == "crate_stack" ? 0.55f : m == "debris" ? 0.9f : 0.42f) + r.Range((int)(s * 10) + 25, 0f, 0.15f);
                    var at = a + dir * (s + r.Range((int)(s * 10) + 27, -0.3f, 0.3f)) + outN * off;
                    if (!Clear(new Vector2(at.x, at.z), 1.1f)) continue;
                    var ground = GroundAt(at.x, at.z);
                    if (ground == null || !Room(at, outN)) continue;
                    Put(path, at, face + r.Range((int)(s * 10) + 29, -40f, 40f));
                }
                // a chair by a door
                foreach (var o in w.Openings.Where(o => o.Kind == PlacePlan.OpeningKind.Door))
                {
                    if (r.Range((int)(o.At * 10) + 31, 0f, 1f) > 0.35f) continue;
                    var side = r.Range((int)(o.At * 10) + 33, 0f, 1f) < 0.5f ? -1f : 1f;
                    var at = a + dir * (o.At + side * 1.2f) + outN * (t / 2 + 0.45f);
                    if (o.At + side * 1.2f < 0.6f || o.At + side * 1.2f > len - 0.6f || !Clear(new Vector2(at.x, at.z), 0.9f) || GroundAt(at.x, at.z) == null || !Room(at, outN)) continue;
                    Put(Furnish + "chair.fbx", at, face + r.Range((int)(o.At * 10) + 35, -25f, 25f));
                }
            }
        }

        /// <summary>The baked props (Models/Nature, tools/unity/models_bake.py), by key: their variants' paths.</summary>
        private static Dictionary<string, List<string>> _baked;

        private static string Baked(string key, int pick)
        {
            _baked ??= ModelLibrary.Load().ToDictionary(kv => kv.Key, kv => ModelLibrary.VariantPaths(kv.Value));
            return _baked.TryGetValue(key, out var v) && v.Count > 0 ? v[((pick % v.Count) + v.Count) % v.Count] : null;
        }

        /// <summary>The yards' scenes (Core <see cref="PlaceYards"/>), each made of baked props round its anchor, turned to face
        /// the nearest way; a prop that is not baked is left out.</summary>
        private static void Yards(PlacePlan plan, Transform parent, int seed, Dictionary<string, double> weights = null) =>
            Scenes(plan, PlaceYards.For(plan, seed, weights == null || weights.Count == 0 ? null : k => weights.TryGetValue(k, out var w) ? w : 0), parent);

        /// <summary>The yards' scenes as built (the frontier's from <see cref="PlaceYards.For"/>, the city's from its kit).</summary>
        private static void Scenes(PlacePlan plan, List<PlaceYards.Vignette> scenes, Transform parent)
        {
            var made = 0;
            foreach (var v in scenes)
            {
                var r = new Hasher(v.Seed);
                var root = Child(parent, v.Kind).transform;
                root.SetLocalPositionAndRotation(new Vector3(v.X, 0f, v.Z), Quaternion.Euler(0f, v.Yaw + r.Range(1, -25f, 25f), 0f));
                var n = 0;
                void P(string key, float x, float z, float yaw, float y = 0f)
                {
                    var path = Baked(key, r.Int(100 + n, 8));
                    n++;
                    if (path == null) return;
                    var go = Instance(path, root);
                    if (go == null) return;
                    go.transform.SetLocalPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0f, yaw + r.Range(200 + n, -12f, 12f), 0f));
                    made++;
                }
                string Pick(params string[] keys) => keys[r.Int(300 + n, keys.Length)];
                switch (v.Kind)
                {
                    case "cookfire":
                        P("stone_fire_pit", 0f, 0f, 0f);
                        for (var k = 0; k < 3; k++)
                        {
                            var a = (k * 120f + r.Range(10 + k, -25f, 25f)) * Mathf.Deg2Rad;
                            P(Pick("wooden_stool_01", "folding_wooden_stool", "wooden_crate_01", "plastic_crate_01"), Mathf.Sin(a) * 1.3f, Mathf.Cos(a) * 1.3f, a * Mathf.Rad2Deg + 180f);
                        }
                        P(Pick("wooden_bucket_01", "metal_jerrycan", "plastic_jerrycan"), 1.6f, -0.9f, 30f);
                        break;
                    case "workbench":
                        P("tool_cart", 0f, 0f, 0f);
                        P("metal_tool_chest", 1.2f, 0.3f, -15f);
                        P(Pick("steel_frame_shelves_01", "wooden_ladder"), 0.2f, 0.9f, 180f);
                        P(Pick("wooden_crate_01", "wooden_crate_02", "old_military_crate"), -1.2f, 0.3f, 20f);
                        P(Pick("metal_jerrycan", "propane_tank", "wooden_ladder"), -0.6f, -1.1f, 75f);
                        break;
                    case "garden":
                        for (var k = 0; k < 3; k++) P(Pick("planter_box_01", "planter_box_02"), (k - 1) * 1.1f, 0f, 90f);
                        P("watering_can_metal_01", 1.7f, -0.6f, 40f);
                        P(Pick("nettle_plant", "weed_plant_02"), -1.8f, 0.5f, 0f);
                        P(Pick("shrub_02", "shrub_03", "wild_rooibos_bush"), 1.4f, 1.1f, 0f);
                        break;
                    case "water":
                        P(Pick("barrel_01", "barrel_02", "barrel_03"), 0f, 0f, 0f);
                        P(Pick("barrel_01", "barrel_02", "barrel_03"), 0.75f, 0.2f, 60f);
                        P("plastic_jerrycan", -0.7f, 0.4f, 20f);
                        P("wooden_bucket_01", 0.2f, -0.8f, 0f);
                        break;
                    case "junk":
                        P("old_tyre", 0f, 0f, 0f);
                        P("old_tyre", 0.75f, 0.45f, 40f);
                        P("rusted_wheel_rim_01", -0.8f, 0.6f, 15f);
                        P("concrete_road_barrier", 0.2f, 1.25f, 0f);
                        P(Pick("barrel_02", "barrel_03", "metal_trash_can"), -0.5f, -0.9f, 0f);
                        P(Pick("compost_bag_02", "cardboard_box_01", "wooden_crate_02"), 1.1f, -0.8f, 25f);
                        break;
                    case "generator":
                        P("portable_generator", 0f, 0f, 0f);
                        P(Pick("propane_tank", "small_lpg_tank"), 0.9f, 0.3f, 0f);
                        P(Pick("metal_jerrycan", "metal_jerrycan_green"), -0.8f, 0.2f, 15f);
                        break;
                    case "stores":
                        P(Pick("wooden_military_crate", "old_military_crate"), 0f, 0f, 0f);
                        P("steel_frame_shelves_01", 0f, 1.1f, 180f);
                        P(Pick("wooden_crate_01", "wooden_crate_02"), 0.9f, 0.1f, 10f);
                        P(Pick("wicker_basket_01", "wicker_basket_02"), -0.8f, 0.4f, 0f);
                        P(Pick("cardboard_box_01", "plastic_crate_01", "plastic_crate_03"), 0.3f, -0.9f, -20f);
                        P(Pick("compost_bag_02", "ammo_box"), -0.7f, -0.7f, 40f);
                        break;
                    case "rest":
                        P(Pick("painted_wooden_bench", "wooden_picnic_table"), 0f, 0f, 0f);
                        P(Pick("plastic_monobloc_chair_01", "wooden_stool_01"), 1.3f, 0.6f, -30f);
                        P("wooden_table_02", -1.0f, 0.5f, 0f);
                        P(Pick("lantern_01", "wooden_lantern_01"), -1.0f, 0.5f, 0f, 0.42f);   // (on the side table)
                        break;
                    case "stove":
                        P("barrel_stove", 0f, 0f, 0f);
                        P(Pick("plastic_monobloc_chair_01", "folding_wooden_stool"), 1.1f, 0.4f, -110f);
                        P(Pick("wooden_crate_01", "wooden_stool_01"), -1.0f, 0.5f, 110f);
                        break;
                }
                if (root.childCount == 0) UnityEngine.Object.DestroyImmediate(root.gameObject);
            }
            Debug.Log($"PlaceBuilder: {plan.Id}: {scenes.Count} yard scenes, {made} props");
        }

        /// <summary>A wall along the room's longer side (vigas poke out of these).</summary>
        private static bool LongWall(PlacePlan.Wall w, PlacePlan.Room room)
        {
            var alongX = Mathf.Abs(w.Bx - w.Ax) > Mathf.Abs(w.Bz - w.Az);
            return alongX == room.Width >= room.Depth;
        }

        /// <summary>A box's size in world axes for a piece lying along <paramref name="dir"/> (x or z).</summary>
        private static Vector3 Size(Vector3 dir, float along, float up, float across) =>
            Mathf.Abs(dir.x) > 0.5f ? new Vector3(along, up, across) : new Vector3(across, up, along);

        private static void Floor(Geo geo, PlacePlan plan, PlacePlan.Room room, RegionKit.Region region)
        {
            // (earth and rubble inside are the country's own, as outside)
            string Key(string floor) => floor is "dirt" or "rubble" or "sand" && region != null && region.Look.Ground.TryGetValue(floor, out var earth) && earth != null ? earth : FloorMaterial(floor);
            var top = FloorTop(room);
            var floors = plan.Floored(room);
            // (water in a room lies on the country's bed, lower: the floor stops at it, its edge down to the bed)
            var foot = region != null && floors.Any(f => f.Floor == "water") ? region.Look.Level - region.Look.Wade - 0.15f : -0.1f;
            geo.Wear = room.Roof == "none" ? 0.5f : 0.12f;   // (no snow or ash lies on a floor under a roof)
            foreach (var (floor, x0, z0, x1, z1) in floors)
                if (floor != "water" || region == null) geo.Box(new Vector3((x0 + x1) / 2, (top + foot) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, top - foot, z1 - z0), Key(floor));
            geo.Wear = 0.5f;
        }

        // --- roofs -----------------------------------------------------------------------------------------------------

        /// <summary>The most a roof rises over its walls (a hall forty metres across would else have a hill on it).</summary>
        private const float RoofRise = 3.2f;

        private static void Roof(Geo geo, PlacePlan.Room room, PlacePlan plan, Hasher rng, List<(string, Vector3, Quaternion, int, float)> fittings, bool ruin = false)
        {
            var t = Thickness(room.Wall);
            float x0 = room.X0, x1 = room.X1, z0 = room.Z0, z1 = room.Z1, h = room.Height;
            var cx = (x0 + x1) / 2; var cz = (z0 + z1) / 2;
            if (room.Roof == "none") return;
            if (room.Roof == "flat")
            {
                // inside the parapet: a slab, its top 0.35 m under the wall's, laid as patched panels (mud and repairs on
                // adobe; concrete, painted slabs and tin patches elsewhere) so a roof does not read as one flat sheet
                var top = h - (room.Rectangular ? 0.35f : 0.39f);   // (a hall's under those of the rooms cut out of it)
                float ix0 = x0 + t * 0.45f, ix1 = x1 - t * 0.45f, iz0 = z0 + t * 0.45f, iz1 = z1 - t * 0.45f;
                var patches = room.Wall == "adobe" ? new[] { "adobe", "adobe", "adobe", "scrub_soil", "adobe", "tin" } : new[] { "concrete", "concrete", "painted", "concrete", "tin", "concrete_wall" };
                int nx = Mathf.Max(1, Mathf.RoundToInt((ix1 - ix0) / 3.2f)), nz = Mathf.Max(1, Mathf.RoundToInt((iz1 - iz0) / 3.2f));
                for (var a = 0; a < nx; a++)
                    for (var b = 0; b < nz; b++)
                    {
                        float px0 = Mathf.Lerp(ix0, ix1, (float)a / nx), px1 = Mathf.Lerp(ix0, ix1, (float)(a + 1) / nx);
                        float pz0 = Mathf.Lerp(iz0, iz1, (float)b / nz), pz1 = Mathf.Lerp(iz0, iz1, (float)(b + 1) / nz);
                        // a ruin's roof has come down but for a corner or two
                        if (ruin && rng.Noise(a * 0.45f + 5f, b * 0.45f) < 0.62f) continue;
                        var k = rng.Int(100 + a * 17 + b, patches.Length);
                        var lift = rng.Range(200 + a * 17 + b, 0f, 0.025f);
                        geo.Box(new Vector3((px0 + px1) / 2, top - 0.08f + lift, (pz0 + pz1) / 2), new Vector3(px1 - px0, 0.16f, pz1 - pz0), patches[k]);
                    }
                // what is kept on a flat roof: barrels, crates, a tank on a big roof, a generator, scrap
                var area = room.Width * room.Depth;
                var things = Mathf.Clamp(Mathf.RoundToInt(area / 35f), 1, 6);
                var kinds = new[] { "barrel_rust.fbx", "crate_stack.fbx", "barrel_rust.fbx" };
                for (var n = 0; n < things; n++)
                {
                    if (rng.Range(300 + n, 0f, 1f) < 0.25f) continue;
                    var model = Frontier + kinds[rng.Int(310 + n, kinds.Length)];
                    if (n == 0 && area > 150f) model = Frontier + "water_tank.fbx";
                    else if (n == 1 && area > 150f) model = Furnish + "machine.fbx";
                    else if (n == 2 && room.Wall != "adobe") model = Furnish + "debris.fbx";
                    var px = Mathf.Lerp(ix0 + 1.2f, ix1 - 1.2f, rng.Range(320 + n, 0f, 1f));
                    var pz = Mathf.Lerp(iz0 + 1.2f, iz1 - 1.2f, rng.Range(330 + n, 0f, 1f));
                    fittings?.Add((model, new Vector3(px, top, pz), Quaternion.Euler(0, Mathf.Round(rng.Range(340 + n, 0f, 4f)) * 90f + rng.Range(350 + n, -12f, 12f), 0), room.Index, 0f));
                }
                return;
            }
            // tin: a gable over timber, a lean-to over scrap; patchwork sheets with an overhang
            const float over = 0.45f;
            var alongX = room.Width >= room.Depth;
            var span = alongX ? room.Depth : room.Width;          // across the ridge
            var length = (alongX ? room.Width : room.Depth) + 2 * over;
            // sheets; shakes on the steep roofs of the timber country and the shore
            var shakes = room.Roof == "pitched" && _climate?.Id is "wet" or "shore" or "teeth";
            var sheets = shakes ? new[] { "planks", "planks", "tin", "planks", "rust", "planks" } : new[] { "tin", "tin", "tin", "rust", "scrap", "tin" };
            Vector3 Along(float s) => alongX ? new Vector3(cx + s, 0, cz) : new Vector3(cx, 0, cz + s);
            Vector3 Across(float s) => alongX ? new Vector3(0, 0, s) : new Vector3(s, 0, 0);
            var axis = alongX ? Vector3.right : Vector3.forward;
            if (room.Wall == "wood" || room.Roof == "pitched")
            {
                var pitch = Mathf.Min(room.Roof == "pitched" ? 26f : 18f, Mathf.Atan(RoofRise / (span / 2)) * Mathf.Rad2Deg);
                var rise = (span / 2) * Mathf.Tan(pitch * Mathf.Deg2Rad);
                var slope = (span / 2 + over) / Mathf.Cos(pitch * Mathf.Deg2Rad);
                foreach (var side in new[] { -1f, 1f })
                {
                    // each slope from the ridge down past the wall: its middle half-way, tilted by the pitch
                    var mid = Across(side * (span / 2 + over) / 2) + Vector3.up * (h + rise - (span / 2 + over) / 2 * Mathf.Tan(pitch * Mathf.Deg2Rad));
                    var tilt = Quaternion.AngleAxis(side * pitch * (alongX ? 1 : -1), axis);
                    for (var s = -length / 2; s < length / 2 - 0.01f;)
                    {
                        var w = Mathf.Min(rng.Range((int)((s + 50) * 13) + (side > 0 ? 5 : 0), 0.7f, 1.3f), length / 2 - s);
                        if (ruin && rng.Noise((s + 50) / 2.4f, side * 7f + 11f) < 0.55f) { s += w; continue; }
                        var k = rng.Int((int)((s + 50) * 10) + (side > 0 ? 1 : 0), sheets.Length);
                        var sag = rng.Range((int)((s + 50) * 11) + (side > 0 ? 3 : 0), -0.15f, 0.05f);   // a sheet slipped down the slope
                        var slip = Across(side * sag) + Vector3.up * (-sag * Mathf.Tan(pitch * Mathf.Deg2Rad) + rng.Range((int)(s * 7) + 9, 0f, 0.02f));
                        geo.Box(Along(s + w / 2) + mid + slip, alongX ? new Vector3(w, 0.03f, slope) : new Vector3(slope, 0.03f, w), sheets[k], tilt);
                        s += w;
                    }
                }
                if (ruin) return;
                // the ridge cap and the gable ends (boards, or the wall's own carried up)
                geo.Box(Along(0) + Vector3.up * (h + rise + 0.02f), alongX ? new Vector3(length, 0.06f, 0.3f) : new Vector3(0.3f, 0.06f, length), "rust");
                foreach (var end in new[] { -1f, 1f })
                {
                    var e = Along(end * ((alongX ? room.Width : room.Depth) / 2));
                    geo.Gable(e, Across(span / 2), h, rise, room.Wall is "brick" or "concrete" or "adobe" ? WallMaterial(room.Wall) : "planks");
                }
                return;
            }
            {
                // lean-to: high over one long wall, falling to the other
                var pitch = Mathf.Min(9f, Mathf.Atan(RoofRise * 0.75f / span) * Mathf.Rad2Deg);
                var rise = span * Mathf.Tan(pitch * Mathf.Deg2Rad);
                var slope = (span + 2 * over) / Mathf.Cos(pitch * Mathf.Deg2Rad);
                var tilt = Quaternion.AngleAxis(pitch * (alongX ? 1 : -1), axis);
                var mid = Vector3.up * (h + rise / 2 + 0.05f);
                for (var s = -length / 2; s < length / 2 - 0.01f;)
                {
                    var w = Mathf.Min(rng.Range((int)((s + 50) * 13) + 7, 0.7f, 1.3f), length / 2 - s);
                    var k = rng.Int((int)((s + 50) * 10) + 3, sheets.Length);
                    if (ruin && rng.Noise((s + 50) / 2.4f, 17f) < 0.55f) { s += w; continue; }
                    geo.Box(Along(s + w / 2) + mid + Vector3.up * rng.Range((int)(s * 7) + 9, 0f, 0.02f), alongX ? new Vector3(w, 0.03f, slope) : new Vector3(slope, 0.03f, w), sheets[k], tilt);
                    s += w;
                }
                if (ruin) return;
                // the gaps under the high side, closed with sheet
                foreach (var end in new[] { -1f, 1f })
                {
                    var e = Along(end * ((alongX ? room.Width : room.Depth) / 2));
                    geo.Wedge(e, Across(span / 2), h, rise, "scrap");
                }
            }
        }

        // --- fences ----------------------------------------------------------------------------------------------------

        private static void Fence(PlacePlan.Fence f, Transform parent)
        {
            var a = new Vector3(f.Ax, 0, f.Az);
            var dir = new Vector3(f.Bx - f.Ax, 0, f.Bz - f.Az);
            var len = dir.magnitude;
            if (len < 0.01f) { var post = Instance(Frontier + "fence_post.fbx", parent); if (post != null) post.transform.localPosition = a; return; }
            dir /= len;
            var rot = Quaternion.LookRotation(Vector3.Cross(dir, Vector3.up), Vector3.up);
            // (the kit's panel is 2 m; a gate of one tile falls on two of them, so each is cut to what the gate leaves)
            foreach (var (at, wide) in f.Panels())
            {
                var go = Instance(Frontier + "fence_wire.fbx", parent);
                if (go == null) continue;
                go.transform.SetLocalPositionAndRotation(a + dir * at, rot);
                if (Mathf.Abs(wide - 2f) > 0.01f) go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3(wide / 2f, 1f, 1f));
            }
            foreach (var g in f.Gates)
                foreach (var side in new[] { -1f, 1f })
                {
                    var go = Instance(Frontier + "fence_post.fbx", parent);
                    if (go != null) go.transform.SetLocalPositionAndRotation(a + dir * (g.At + side * g.Width / 2), rot);
                }
        }

        /// <summary>A low wall of concrete, brick or plate with its coping, open at its gates.</summary>
        private static void Parapet(Geo geo, PlacePlan.Fence f)
        {
            var a = new Vector3(f.Ax, 0, f.Az);
            var dir = new Vector3(f.Bx - f.Ax, 0, f.Bz - f.Az);
            var len = dir.magnitude;
            dir = len > 1e-4f ? dir / len : Vector3.right;
            var steel = f.Kind == "metal";
            var from = -0.15f;
            foreach (var g in f.Gates.OrderBy(g => g.At).Append(new PlacePlan.Opening { At = len + 0.65f, Width = 1f }))
            {
                var to = Mathf.Min(len + 0.15f, g.At - g.Width / 2);
                if (to - from > 0.05f)
                {
                    var mid = a + dir * ((from + to) / 2);
                    geo.Box(mid + Vector3.up * f.Height / 2, Size(dir, to - from, f.Height, steel ? 0.12f : 0.3f), steel ? "rust" : WallMaterial(f.Kind));
                    geo.Box(mid + Vector3.up * (f.Height + 0.04f), Size(dir, to - from, 0.08f, steel ? 0.24f : 0.38f), steel ? "steel_painted" : "concrete");
                }
                from = g.At + g.Width / 2;
            }
        }

        /// <summary>A cell's bars: rust rods 12 cm apart from the floor to under the roof, three rails; open at its gate
        /// (the fence's ends run into the walls they meet: PlacePlan).</summary>
        private static void Bars(Geo geo, PlacePlan.Fence f, PlacePlan.Room room)
        {
            var a = new Vector3(f.Ax, 0, f.Az);
            var dir = new Vector3(f.Bx - f.Ax, 0, f.Bz - f.Az);
            var len = dir.magnitude;
            dir = len > 1e-4f ? dir / len : Vector3.right;
            var top = room.Height - 0.4f;
            var floor = FloorTop(room);
            for (var s = 0.06f; s <= len - 0.06f + 0.001f; s += 0.12f)
            {
                if (f.Gates.Any(g => Mathf.Abs(g.At - s) < 0.5f)) continue;
                geo.Box(a + dir * s + Vector3.up * (floor + top) / 2, new Vector3(0.025f, top - floor, 0.025f), "rust");
            }
            // (the rail at hand height stops at the gate; one along the floor there is stepped over)
            foreach (var y in new[] { floor + 0.1f, top - 0.05f, 1.2f })
            {
                var from = 0f;
                foreach (var g in (y > 1f && y < 2f ? f.Gates.OrderBy(g => g.At) : Enumerable.Empty<PlacePlan.Opening>()).Append(new PlacePlan.Opening { At = len + 0.5f, Width = 1f }))
                {
                    var to = Mathf.Min(len, g.At - 0.5f);
                    if (to - from > 0.05f) geo.Box(a + dir * ((from + to) / 2) + Vector3.up * y, Size(dir, to - from, 0.05f, 0.04f), "rust");
                    from = g.At + 0.5f;
                }
            }
        }

        // --- ground ----------------------------------------------------------------------------------------------------

        /// <summary>A surface's patch over the place: a 1 m grid whose vertex alpha is the share of the surface's tiles
        /// round the vertex, broken by noise (ragged edges); only the cells it reaches. Null when the map has none.</summary>
        private static Mesh Ground(PlacePlan plan, string surface, Hasher rng, Func<int, bool> not = null, float share = 1f)
        {
            int cols = plan.Columns, rows = plan.Rows;
            bool On(int k) => plan.Ground[k] == surface && (not == null || !not(k));
            if (!Enumerable.Range(0, cols * rows).Any(On)) return null;
            float W = plan.Width, D = plan.Depth;
            int nx = Mathf.RoundToInt(W) + 1, nz = Mathf.RoundToInt(D) + 1;
            float Mask(float x, float z)
            {
                // tiles round (x, z), weighted by distance (a 3 m blur)
                float sum = 0, wsum = 0;
                for (var dz = -2; dz <= 2; dz++)
                    for (var dx = -2; dx <= 2; dx++)
                    {
                        float px = x + dx * 0.75f, pz = z + dz * 0.75f;
                        int i = Mathf.FloorToInt((px + W / 2) / PlacePlan.Tile), j = Mathf.FloorToInt((D / 2 - pz) / PlacePlan.Tile);
                        var w = 1f / (1 + dx * dx + dz * dz);
                        wsum += w;
                        if (i >= 0 && j >= 0 && i < cols && j < rows && On(j * cols + i)) sum += w;
                    }
                if (share >= 1f) return sum / wsum;
                // the country's own ground, showing through but where it is trodden
                return sum / wsum * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.85f - share * 0.7f, 1.15f - share * 0.7f, rng.Noise(x / 7.5f + 31f, z / 7.5f)));
            }
            var alpha = new float[nx * nz];
            for (var j = 0; j < nz; j++)
                for (var i = 0; i < nx; i++)
                {
                    float x = i - W / 2, z = j - D / 2;
                    var n = rng.Noise(x / 3.5f, z / 3.5f) * 0.35f + rng.Noise(x / 1.1f, z / 1.1f) * 0.15f - 0.25f;
                    alpha[j * nx + i] = Mathf.SmoothStep(0, 1, Mathf.Clamp01((Mask(x, z) + n - 0.25f) / 0.45f));
                }
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var col = new List<Color>(); var tris = new List<int>();
            var index = new Dictionary<int, int>();
            int V(int i, int j)
            {
                var k = j * nx + i;
                if (index.TryGetValue(k, out var at)) return at;
                at = v.Count; index[k] = at;
                float x = i - W / 2, z = j - D / 2;
                v.Add(new Vector3(x, 0.04f, z)); uv.Add(new Vector2(x, z)); col.Add(new Color(1, 1, 1, alpha[k]));
                return at;
            }
            for (var j = 0; j + 1 < nz; j++)
                for (var i = 0; i + 1 < nx; i++)
                {
                    if (alpha[j * nx + i] + alpha[j * nx + i + 1] + alpha[(j + 1) * nx + i] + alpha[(j + 1) * nx + i + 1] < 0.01f) continue;
                    // (never over water or a drop: what is cut there would show the patch hanging)
                    if (not != null) { int ti = Mathf.Min(cols - 1, i / 2), tj = Mathf.Max(0, rows - 1 - j / 2); if (not(tj * cols + ti)) continue; }
                    int a = V(i, j), b = V(i + 1, j), c = V(i, j + 1), d = V(i + 1, j + 1);
                    // clockwise seen from above (Unity's front face)
                    tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(b); tris.Add(c); tris.Add(d);
                }
            if (tris.Count == 0) return null;
            var mesh = new Mesh { name = $"ground_{surface}", indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetColors(col); mesh.SetTriangles(tris, 0);
            mesh.SetNormals(Enumerable.Repeat(Vector3.up, v.Count).ToList());
            mesh.SetTangents(Enumerable.Repeat(new Vector4(1, 0, 0, 1), v.Count).ToList());
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>One floor of the open ground: a region's in its look's surface, the Sallow's as it was drawn. Natural ground
        /// is blurred into the country round it (in a cell there is none: whole tiles), paving is whole tiles.</summary>
        private static void GroundPatch(Transform ground, PlacePlan plan, RegionKit.Region region, bool cell, string floor, string path, HashSet<string> stored, Hasher rng)
        {
            var natural = floor is "dirt" or "rubble" or "sand" || (region == null && floor == "concrete");
            string key;
            if (region != null) { if (!region.Look.Ground.TryGetValue(floor, out key) || key == null) return; }
            else if (floor == "sand" && !cell) return;   // (the desert's own)
            else if (!CityGroundKeys.TryGetValue(floor, out key)) return;
            bool Not(int k) => plan.RoomAt[k] >= 0 || plan.Void[k] || (region != null && (region.Wet[k] || region.Deck[k]));
            Mesh mesh;
            if (cell || !natural) mesh = TilePatch(plan, floor, Not);
            else if (region == null) mesh = Ground(plan, floor, rng);
            else mesh = Ground(plan, floor, rng, k => plan.Void[k] || region.Wet[k] || region.Deck[k], floor == region.Base ? region.Look.Worn : 1f);
            if (mesh == null) return;
            var mat = Surface(key, floor switch { "concrete" => region == null ? 0.5f : 0.3f, "rubble" when region != null => 0.2f, "asphalt" => 0.25f, _ => 0f });
            if (mat == null) return;
            var go = Child(ground, $"ground_{floor}").gameObject;
            go.AddComponent<MeshFilter>().sharedMesh = Store(path, mesh, stored);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>A ground surface's material on SecondFace/Road (the road strips' shader: ragged by the texture's
        /// height at the vertex alpha's edge), from the library key; the trail's is the roads'.</summary>
        private static Material Surface(string key, float decay)
        {
            var road = Shader.Find(TerrainLayerLibrary.RoadShaderName);
            var lib = TextureLibrary.Load();
            if (road == null || !lib.TryGetValue(key, out var e)) { Debug.LogWarning($"PlaceBuilder: no ground surface {key}"); return null; }
            var path = $"{TerrainLayerLibrary.Dir}/Road_{key}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(road) { name = $"Road_{key}" }; AssetDatabase.CreateAsset(m, path); }
            if (m.shader != road) m.shader = road;
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TextureLibrary.MapPath(key, "d")));
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TextureLibrary.MapPath(key, "n")));
            m.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TextureLibrary.MapPath(key, "mask")));
            m.SetFloat("_Tile", e.Metres);
            m.SetFloat("_Decay", decay);
            EditorUtility.SetDirty(m);
            return m;
        }

        // --- helpers ---------------------------------------------------------------------------------------------------

        private static Transform Child(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        private static GameObject Instance(string model, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ContentPrefabs.PathFor(model)) ?? ContentPrefabs.Bound(model);
            if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            return go;
        }

        private static void Renderer(Transform parent, string name, Geo geo, string path, HashSet<string> stored, bool shadows)
        {
            if (geo.Empty) return;
            var mesh = geo.ToMesh(name, out var keys);
            var go = Child(parent, name).gameObject;
            go.AddComponent<MeshFilter>().sharedMesh = Store(path, mesh, stored);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = keys.Select(Weathered).ToArray();
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        public const string WeatheredDir = "Assets/SecondFace/Materials/Weathered";

        /// <summary>A library surface on SecondFace/Weathered (grime from the ground, streaks, patches, sand on top faces),
        /// for the buildings PlaceBuilder makes; the library's own URP Lit material when the shader or the key is missing.</summary>
        private static Material Weathered(string key)
        {
            if (_climate != null) return Regional(key, false);
            var lib = TextureLibrary.Load();
            var shader = Shader.Find("SecondFace/Weathered");
            if (shader == null || !lib.TryGetValue(key, out var e)) return MaterialLibrary.Get(key);
            Directory.CreateDirectory(WeatheredDir);
            var path = $"{WeatheredDir}/{key}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var fresh = m == null;
            if (fresh) m = new Material(shader) { name = key };
            else if (m.shader != shader) m.shader = shader;
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TextureLibrary.MapPath(key, "d")));
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TextureLibrary.MapPath(key, "n")));
            m.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TextureLibrary.MapPath(key, "mask")));
            m.SetTextureScale("_BaseMap", Vector2.one / Mathf.Max(0.01f, e.Metres));
            // sheet metal streaks and gathers sand; earth and brick take the damp; floors only the dust
            var (grime, streaks, dust) = key switch
            {
                "tin" or "rust" or "scrap" or "steel_painted" => (0.3f, 0.55f, 0.5f),
                "adobe" or "brick" or "concrete_wall" or "concrete" or "painted" => (0.6f, 0.4f, 0.45f),
                "planks" => (0.5f, 0.3f, 0.4f),
                _ => (0.2f, 0.1f, 0.3f),
            };
            m.SetFloat("_GrimeAmount", grime); m.SetFloat("_Streaks", streaks); m.SetFloat("_DustAmount", dust);
            m.enableInstancing = true;
            if (fresh) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>The file of the meshes of the place being built, and what is in it by name.</summary>
        private static PlaceMeshes _file;
        private static Dictionary<string, Mesh> _kept;

        private static void Open(string meshDir)
        {
            var path = $"{meshDir}/{MeshFile}";
            _file = AssetDatabase.LoadAssetAtPath<PlaceMeshes>(path);
            if (_file == null)
            {
                _file = ScriptableObject.CreateInstance<PlaceMeshes>();
                AssetDatabase.CreateAsset(_file, path);
            }
            _kept = new Dictionary<string, Mesh>();
            foreach (var m in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>()) _kept[m.name] = m;
        }

        public const string MeshFile = "meshes.asset";

        /// <summary>A mesh kept in the place's file under its path's name; the one there before is filled anew (what refers to it
        /// keeps its reference).</summary>
        private static Mesh Store(string path, Mesh mesh, HashSet<string> stored)
        {
            var name = Path.GetFileNameWithoutExtension(path);
            if (!stored.Add(name)) throw new InvalidOperationException($"two meshes are named {name}");
            Pack(mesh);
            mesh.name = name;
            if (_kept.TryGetValue(name, out var existing) && existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.AddObjectToAsset(mesh, _file);
            return _kept[name] = mesh;
        }

        /// <summary>A mesh's vertices in as little as they need: normals, tangents and colours in a byte a part, the second UVs
        /// in halves (positions and UVs in metres keep their floats): 36 bytes a vertex of the city's instead of 72.</summary>
        private static void Pack(Mesh mesh)
        {
            var n = mesh.vertexCount;
            if (n == 0) return;
            var v = mesh.vertices; var normals = mesh.normals; var tangents = mesh.tangents; var colours = mesh.colors;
            var uv = new List<Vector2>(); mesh.GetUVs(0, uv);
            var uv1 = new List<Vector2>(); mesh.GetUVs(1, uv1);
            bool hasN = normals.Length == n, hasT = tangents.Length == n, hasC = colours.Length == n, hasUv = uv.Count == n, hasUv1 = uv1.Count == n;
            var layout = new List<VertexAttributeDescriptor> { new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3) };
            if (hasN) layout.Add(new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4));
            if (hasT) layout.Add(new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4));
            if (hasC) layout.Add(new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4));
            if (hasUv) layout.Add(new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2));
            if (hasUv1) layout.Add(new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float16, 2));
            using var data = new MemoryStream(n * 36);
            using var to = new BinaryWriter(data);
            static sbyte S(float x) => (sbyte)Mathf.RoundToInt(Mathf.Clamp(x, -1f, 1f) * 127f);
            static byte U(float x) => (byte)Mathf.RoundToInt(Mathf.Clamp01(x) * 255f);
            for (var k = 0; k < n; k++)
            {
                to.Write(v[k].x); to.Write(v[k].y); to.Write(v[k].z);
                if (hasN) { to.Write(S(normals[k].x)); to.Write(S(normals[k].y)); to.Write(S(normals[k].z)); to.Write((sbyte)0); }
                if (hasT) { to.Write(S(tangents[k].x)); to.Write(S(tangents[k].y)); to.Write(S(tangents[k].z)); to.Write(S(tangents[k].w)); }
                if (hasC) { to.Write(U(colours[k].r)); to.Write(U(colours[k].g)); to.Write(U(colours[k].b)); to.Write(U(colours[k].a)); }
                if (hasUv) { to.Write(uv[k].x); to.Write(uv[k].y); }
                if (hasUv1) { to.Write(Mathf.FloatToHalf(uv1[k].x)); to.Write(Mathf.FloatToHalf(uv1[k].y)); }
            }
            var subs = Enumerable.Range(0, mesh.subMeshCount).Select(s => mesh.GetIndices(s)).ToArray();
            var bytes = data.ToArray();
            mesh.Clear(false);
            mesh.indexFormat = n > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertexBufferParams(n, layout.ToArray());
            mesh.SetVertexBufferData(bytes, 0, 0, bytes.Length);
            mesh.subMeshCount = subs.Length;
            for (var s = 0; s < subs.Length; s++) mesh.SetIndices(subs[s], MeshTopology.Triangles, s, true);
            mesh.RecalculateBounds();
        }

        /// <summary>FNV-1a of a string (string.GetHashCode may differ between runs).</summary>
        private static int Stable(string s)
        {
            unchecked
            {
                var h = 2166136261u;
                foreach (var ch in s) { h ^= ch; h *= 16777619u; }
                return (int)(h & 0x7fffffff);
            }
        }

        /// <summary>A deterministic hash of the place's seed and a salt (the same map builds the same place).</summary>
        private readonly struct Hasher
        {
            private readonly int _seed;
            public Hasher(int seed) { _seed = seed; }
            public Hasher For(int salt) => new(_seed * 31 + salt * 7919);
            public float Range(int salt, float lo, float hi) => lo + (hi - lo) * Unit(salt);
            public int Int(int salt, int n) => Mathf.Min(n - 1, (int)(Unit(salt) * n));
            private float Unit(int salt)
            {
                unchecked
                {
                    var h = (uint)_seed * 374761393u + (uint)salt * 668265263u;
                    h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
                    return (h & 0xffffff) / 16777216f;
                }
            }
            /// <summary>Value noise, 0..1.</summary>
            public float Noise(float x, float z)
            {
                int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z);
                float fx = x - ix, fz = z - iz;
                fx = fx * fx * (3 - 2 * fx); fz = fz * fz * (3 - 2 * fz);
                var self = this;
                float H(int a, int b) => self.Unit(a * 73856093 ^ b * 19349663);
                return Mathf.Lerp(Mathf.Lerp(H(ix, iz), H(ix + 1, iz), fx), Mathf.Lerp(H(ix, iz + 1), H(ix + 1, iz + 1), fx), fz);
            }
        }

        /// <summary>Geometry gathered per library material: boxes, gables and wedges with UVs in metres projected on the
        /// face's dominant axis (the library tiles textures per metre), into one mesh with a submesh per material.</summary>
        private sealed class Geo
        {
            private readonly List<Vector3> _v = new(), _n = new();
            private readonly List<Vector2> _uv = new();
            private readonly Dictionary<string, List<int>> _subs = new();
            /// <summary>In a region's climate its surfaces are on the city's shader, which takes a wear per vertex.</summary>
            private readonly bool _worn = _climate != null;
            private readonly List<Color> _c = new();
            public float Wear = 0.5f;
            public bool Empty => _v.Count == 0;

            private List<int> Sub(string key) => _subs.TryGetValue(key, out var l) ? l : _subs[key] = new List<int>();

            private void Face(Vector3[] corners, Vector3 normal, string key)
            {
                var tris = Sub(key);
                var i0 = _v.Count;
                var ax = Mathf.Abs(normal.x) >= Mathf.Abs(normal.y) && Mathf.Abs(normal.x) >= Mathf.Abs(normal.z) ? 0 : Mathf.Abs(normal.y) >= Mathf.Abs(normal.z) ? 1 : 2;
                foreach (var p in corners)
                {
                    _v.Add(p); _n.Add(normal); if (_worn) _c.Add(new Color(1, 1, 1, Wear));
                    _uv.Add(ax == 0 ? new Vector2(p.z * Mathf.Sign(normal.x), p.y) : ax == 1 ? new Vector2(p.x, p.z) : new Vector2(-p.x * Mathf.Sign(normal.z), p.y));
                }
                // corners go round clockwise seen from outside: Unity's front face
                for (var k = 1; k + 1 < corners.Length; k++) { tris.Add(i0); tris.Add(i0 + k); tris.Add(i0 + k + 1); }
            }

            public void Box(Vector3 centre, Vector3 size, string key, Quaternion? rotation = null)
            {
                var r = rotation ?? Quaternion.identity;
                var h = size / 2;
                Vector3 P(float x, float y, float z) => centre + r * new Vector3(x * h.x, y * h.y, z * h.z);
                Face(new[] { P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1) }, r * Vector3.right, key);
                Face(new[] { P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1) }, r * Vector3.left, key);
                Face(new[] { P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1) }, r * Vector3.up, key);
                Face(new[] { P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1) }, r * Vector3.down, key);
                Face(new[] { P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1) }, r * Vector3.forward, key);
                Face(new[] { P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1) }, r * Vector3.back, key);
            }

            /// <summary>A gable end: a triangle of boards from the wall top (at <paramref name="at"/> ± <paramref name="half"/>)
            /// up to the ridge (one face: SecondFace/Weathered draws both).</summary>
            public void Gable(Vector3 at, Vector3 half, float wallTop, float rise, string key)
            {
                var a = at - half + Vector3.up * wallTop; var b = at + half + Vector3.up * wallTop; var c = at + Vector3.up * (wallTop + rise);
                Triangle(a, b, c, key);
            }

            /// <summary>A lean-to's side: the wedge between the wall top and the sloping roof (high on the −<paramref name="half"/>
            /// side; one face: SecondFace/Weathered draws both).</summary>
            public void Wedge(Vector3 at, Vector3 half, float wallTop, float rise, string key)
            {
                var a = at - half + Vector3.up * wallTop; var b = at + half + Vector3.up * wallTop; var c = at - half + Vector3.up * (wallTop + rise);
                Triangle(a, b, c, key);
            }

            /// <summary>(The city's shader draws a face from its front only: there, both sides.)</summary>
            private void Triangle(Vector3 a, Vector3 b, Vector3 c, string key)
            {
                Face(new[] { a, b, c }, Vector3.Cross(b - a, c - a).normalized, key);
                if (_worn) Face(new[] { a, c, b }, Vector3.Cross(c - a, b - a).normalized, key);
            }

            public Mesh ToMesh(string name, out string[] keys)
            {
                keys = _subs.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();
                var mesh = new Mesh { name = name, indexFormat = _v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(_v); mesh.SetNormals(_n); mesh.SetUVs(0, _uv);
                if (_worn) { mesh.SetColors(_c); mesh.SetUVs(1, Enumerable.Repeat(new Vector2(-1, 0), _v.Count).ToList()); }
                mesh.subMeshCount = keys.Length;
                for (var s = 0; s < keys.Length; s++) mesh.SetTriangles(_subs[keys[s]], s);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
