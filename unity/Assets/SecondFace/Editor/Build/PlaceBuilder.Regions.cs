using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SecondFace.Core.Scene;
using SecondFace.Core.World;
using SecondFace.Game.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace SecondFace.EditorTools
{
    /// <summary>
    /// The regions' country (docs/DESIGN_UNITY.md §3): what Core <see cref="RegionKit"/> lays round and under the frontier's
    /// buildings, drawn. Everything a region builds is on SecondFace/City, which dissolves between the camera and the player,
    /// in its climate's own materials (Assets/SecondFace/Materials/Regions/&lt;climate&gt;: the library's surfaces with the
    /// colour that settles on them, snow, salt, moss, ash, and the colour that climbs their feet). Pieces merge as the city's
    /// do; rock and the water's beds are one mesh a map; the water is one sheet, its bed under it, the terrain cut away over
    /// both. Also here: the gates at the ways between maps (Core <see cref="PlaceGates"/>).
    /// </summary>
    public static partial class PlaceBuilder
    {
        public const string RegionsDir = "Assets/SecondFace/Materials/Regions";

        /// <summary>The climate of the map being built (null: the Sallow's, on SecondFace/Weathered).</summary>
        private static RegionKit.Climate _climate;

        private static Color Colour(Rgb c) => new(c.R, c.G, c.B, 1f);

        /// <summary>A surface in the climate being built: a library surface as the frontier's buildings use it, or
        /// (<paramref name="kit"/>) a surface of the megacity kit's, whose pieces bring their own colour.</summary>
        private static Material Regional(string key, bool kit)
        {
            var climate = _climate;
            if (climate == null || key == "light") return CityMaterial(key);
            var shader = Shader.Find(CityShader);
            if (shader == null) return MaterialLibrary.Get(key);
            kit = kit && CityLib.ContainsKey(key);
            var (tex, grime, streaks, dust, metal, smooth, recolour, meanLum) = kit ? CityLib[key] : key switch
            {
                "tin" or "rust" or "scrap" or "steel_painted" => (key, 0.3f, 0.55f, 0.5f, 1f, 1f, 0f, 0.2f),
                "adobe" or "brick" or "concrete_wall" or "concrete" or "painted" => (key, 0.6f, 0.4f, 0.45f, 1f, 1f, 0f, 0.2f),
                "planks" => (key, 0.5f, 0.3f, 0.5f, 1f, 1f, 0f, 0.2f),
                "rock" => (key, 0.25f, 0.15f, 0.5f, 0f, 0.8f, 0f, 0.2f),
                _ => (key, 0.2f, 0.1f, 0.3f, 1f, 1f, 0f, 0.2f),
            };
            var lib = TextureLibrary.Load();
            if (!lib.TryGetValue(tex, out var entry)) { Debug.LogWarning($"PlaceBuilder: no library surface {tex}"); return MaterialLibrary.Get(key); }
            var dir = $"{RegionsDir}/{climate.Id}";
            Directory.CreateDirectory(dir);
            var path = $"{dir}/{(kit ? "kit_" : "")}{key}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var fresh = m == null;
            if (fresh) m = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
            else if (m.shader != shader) m.shader = shader;
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TextureLibrary.MapPath(tex, "d")));
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TextureLibrary.MapPath(tex, "n")));
            m.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TextureLibrary.MapPath(tex, "mask")));
            m.SetTextureScale("_BaseMap", Vector2.one / Mathf.Max(0.01f, entry.Metres));
            m.SetColor("_Grime", Colour(climate.Grime)); m.SetColor("_Dust", Colour(climate.Dust));
            m.SetFloat("_GrimeAmount", Mathf.Min(1f, grime * climate.GrimeBy)); m.SetFloat("_GrimeHeight", climate.GrimeHeight);
            m.SetFloat("_Streaks", Mathf.Min(1f, streaks * climate.GrimeBy)); m.SetFloat("_DustAmount", dust * climate.DustBy);
            m.SetFloat("_Metal", metal); m.SetFloat("_Smooth", smooth);
            m.SetFloat("_Recolour", recolour); m.SetFloat("_MeanLum", meanLum); m.SetFloat("_Albedo", 0.6f);
            m.SetFloat("_Light", 0f); m.SetFloat("_Emission", 4f); m.SetFloat("_EmissionDay", 0.35f);
            m.SetFloat("_GridBay", CityKit.GridBay); m.SetFloat("_GridStorey", CityKit.Storey);
            m.enableInstancing = true;
            if (fresh) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>A water's bed is drawn before the ground patches, which run down it into the shallows and write no depth: drawn after
        /// them it wiped them out, and every bank ended on a ruler's line.</summary>
        private static Material Bed(string key)
        {
            var like = Regional(key, false); var path = $"{Path.GetDirectoryName(AssetDatabase.GetAssetPath(like))?.Replace('\\', '/')}/bed_{key}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path); var fresh = m == null;
            if (fresh) m = new Material(like); else { m.shader = like.shader; m.CopyPropertiesFromMaterial(like); }
            m.name = $"bed_{key}"; m.renderQueue = Shader.Find("SecondFace/Ground").renderQueue - 3;
            if (fresh) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>What the look lays round and under a map: its merged pieces, rock, the water and its bed, what stands about.</summary>
        private static void Country(Transform parent, PlacePlan plan, RegionKit.Region region, PlaceCells.Cell cell, string meshDir, string prefix, HashSet<string> stored)
        {
            var country = Child(parent, "country");
            var cells = new SortedDictionary<int, CityGeo>();
            foreach (var p in region.Pieces)
            {
                if (!cells.TryGetValue(p.Cell, out var geo)) cells[p.Cell] = geo = new CityGeo();
                geo.Add(p);
            }
            foreach (var (k, geo) in cells)
                CityRenderers(country, $"cell_{k}", geo, $"{meshDir}/{prefix}country_{k}", stored, true, key => Regional(key, true));

            var n = 0;
            foreach (var field in region.Fields)
            {
                var name = $"{field.Key}_{n++}";
                var mesh = FieldMesh(field, field.Key == region.Look.Rock);
                if (mesh == null) continue;
                var go = Child(country, name).gameObject;
                go.AddComponent<MeshFilter>().sharedMesh = Store($"{meshDir}/{prefix}field_{name}.asset", mesh, stored);
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = field.Key == region.Look.Bed && field.Key != region.Look.Rock ? Bed(field.Key) : Regional(field.Key, false);
                mr.shadowCastingMode = field.Key == region.Look.Rock ? ShadowCastingMode.On : ShadowCastingMode.Off;
                // (the deep's bed is not walked; what is walked is stood on: the terrain is cut away over water, and in a cell there is none)
                if (!field.Walk) go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                else
                {
                    var bed = Child(country, PlaceFloors.Named + (field.Key == region.Look.Bed && field.Key != region.Look.Rock ? "water" : "rubble")).gameObject;
                    bed.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                }
            }

            if (region.Water.Count > 0)
            {
                var waterMat = AssetDatabase.LoadAssetAtPath<Material>($"{TerrainLayerLibrary.Dir}/Water.mat");
                if (waterMat == null) Debug.LogWarning("PlaceBuilder: no water material (Second Face/Build terrain layers)");
                else
                {
                    var go = Child(country, "water").gameObject;
                    go.AddComponent<MeshFilter>().sharedMesh = Store($"{meshDir}/{prefix}water.asset", Water(region), stored);
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = waterMat;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                }
            }
            for (var k = 0; k < region.Holes.Count; k++)
            {
                var h = region.Holes[k];
                Child(country, $"hole_{k}").gameObject.AddComponent<PlaceHole>().Area = new Rect(h.X0, h.Z0, h.X1 - h.X0, h.Z1 - h.Z0);
            }

            var about = Child(parent, "about");
            for (var k = 0; k < region.Extras.Count; k++)
            {
                var e = region.Extras[k];
                var path = e.Own != null ? PlaceKinds.Own[e.Own].Path : Tree(e.Library, k) ?? Baked(e.Library, k);
                var go = path != null ? Instance(path, about) : null;
                if (go == null) { Debug.LogWarning($"PlaceBuilder: {plan.Id}: no model for {e.Own ?? e.Library}"); continue; }
                go.transform.SetLocalPositionAndRotation(new Vector3(e.X, e.Y, e.Z), Quaternion.Euler(0, e.Yaw, 0));
                go.transform.localScale = Vector3.one * e.Scale;
            }
        }

        private static string Tree(string key, int pick)
        {
            const string dir = "Assets/SecondFace/Kits/Trees";
            if (!Directory.Exists(dir)) return null;
            var all = Directory.GetFiles(dir, $"{key}_*.fbx").Select(p => p.Replace('\\', '/')).OrderBy(p => p, StringComparer.Ordinal).ToList();
            return all.Count > 0 ? all[pick % all.Count] : null;
        }

        /// <summary>A field as a mesh: smooth normals over its grid. Rock's cells are faces of their own, each with its texture
        /// along its own slope; a bed shares its corners and takes it from above.</summary>
        private static Mesh FieldMesh(RegionKit.Field f, bool rock)
        {
            int cx = f.Nx - 1, cz = f.Nz - 1;
            if (!f.On.Any(o => o)) return null;
            float At(int i, int j) => f.H[Mathf.Clamp(j, 0, f.Nz - 1) * f.Nx + Mathf.Clamp(i, 0, f.Nx - 1)];
            Vector3 P(int i, int j) => new(f.X0 + i, At(i, j), f.Z0 + j);
            Vector3 N(int i, int j) => new Vector3(At(i - 1, j) - At(i + 1, j), 2f, At(i, j - 1) - At(i, j + 1)).normalized;
            var v = new List<Vector3>(); var normals = new List<Vector3>(); var uv = new List<Vector2>(); var tris = new List<int>();
            var index = new Dictionary<int, int>();
            int Shared(int i, int j)
            {
                var k = j * f.Nx + i;
                if (index.TryGetValue(k, out var at)) return at;
                at = v.Count; index[k] = at;
                var p = P(i, j); v.Add(p); normals.Add(N(i, j)); uv.Add(new Vector2(p.x, p.z));
                return at;
            }
            for (var j = 0; j < cz; j++)
                for (var i = 0; i < cx; i++)
                {
                    if (!f.On[j * cx + i]) continue;
                    if (!rock)
                    {
                        int a = Shared(i, j), b = Shared(i + 1, j), c = Shared(i, j + 1), d = Shared(i + 1, j + 1);
                        tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(b); tris.Add(c); tris.Add(d);
                        continue;
                    }
                    // the cell's own plane, and the texture laid along the axis it faces
                    var face = Vector3.Cross(P(i, j + 1) - P(i + 1, j), P(i + 1, j + 1) - P(i, j)).normalized;
                    var ax = face.y > 0.6f ? 1 : Mathf.Abs(face.x) >= Mathf.Abs(face.z) ? 0 : 2;
                    var i0 = v.Count;
                    foreach (var (di, dj) in new[] { (0, 0), (1, 0), (0, 1), (1, 1) })
                    {
                        var p = P(i + di, j + dj);
                        v.Add(p); normals.Add(N(i + di, j + dj));
                        uv.Add(ax == 1 ? new Vector2(p.x, p.z) : ax == 0 ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y));
                    }
                    tris.Add(i0); tris.Add(i0 + 2); tris.Add(i0 + 1); tris.Add(i0 + 1); tris.Add(i0 + 2); tris.Add(i0 + 3);
                }
            var mesh = new Mesh { indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(v); mesh.SetNormals(normals); mesh.SetUVs(0, uv);
            mesh.SetColors(Enumerable.Repeat(new Color(1, 1, 1, 0.5f), v.Count).ToList());
            mesh.SetUVs(1, Enumerable.Repeat(new Vector2(-1, 0), v.Count).ToList());
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>The water of a map as one sheet (SecondFace/Water: uv0.x the depth under it, uv1 the flow).</summary>
        private static Mesh Water(RegionKit.Region region)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tris = new List<int>();
            var y = region.Look.Level;
            foreach (var (a, depth) in region.Water)
            {
                var i0 = v.Count;
                v.Add(new Vector3(a.X0, y, a.Z0)); v.Add(new Vector3(a.X0, y, a.Z1)); v.Add(new Vector3(a.X1, y, a.Z1)); v.Add(new Vector3(a.X1, y, a.Z0));
                for (var k = 0; k < 4; k++) uv.Add(new Vector2(depth, 0));
                tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + 2); tris.Add(i0); tris.Add(i0 + 2); tris.Add(i0 + 3);
            }
            var mesh = new Mesh { name = "water" };
            mesh.SetVertices(v); mesh.SetUVs(0, uv);
            mesh.SetUVs(1, Enumerable.Repeat(new Vector2(0.04f, 0.01f), v.Count).ToList());
            mesh.SetNormals(Enumerable.Repeat(Vector3.up, v.Count).ToList());
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>The gates, doors and stairheads at a map's ways to other maps: one mesh, but a street's gate that the story
        /// opens, which stands by itself and goes when its way is open (<see cref="PlaceGate"/>).</summary>
        private static void Gates(Transform parent, MapDef map, PlacePlan plan, WorldLayout layout, string meshDir, string prefix, HashSet<string> stored)
        {
            var gates = PlaceGates.Of(map, plan, layout);
            if (gates.Count == 0) return;
            var under = Child(parent, "gates");
            Material M(string key) => _climate != null ? Regional(key, true) : CityMaterial(key);
            var shut = new CityGeo();
            foreach (var g in gates.Where(g => !g.Opens)) foreach (var p in g.Pieces) shut.Add(p);
            CityRenderer(under, "ways", shut, $"{meshDir}/{prefix}gates.asset", stored, true, M);
            foreach (var g in gates.Where(g => g.Opens))
            {
                var geo = new CityGeo();
                foreach (var p in g.Pieces) geo.Add(p);
                var name = g.Area.Key.Replace('#', '_');
                CityRenderer(under, name, geo, $"{meshDir}/{prefix}gate_{name}.asset", stored, true, M);
                var go = under.Find(name).gameObject;
                go.AddComponent<PlaceGate>().Way = g.Area.Key;
                // the NavMesh goes through it; while it stands, it carves its own way out of it
                go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                var block = go.AddComponent<NavMeshObstacle>();
                block.shape = NavMeshObstacleShape.Box;
                block.center = new Vector3(g.X, g.H / 2, g.Z); block.size = new Vector3(g.W + 0.6f, g.H, g.D + 0.6f);
                block.carving = true; block.carveOnlyStationary = false;
            }
        }

        /// <summary>What the story brings in and takes away (Core <see cref="PlaceStands"/>): each stands by itself, unseen until its
        /// condition holds (Game Exits), and holds the ground it is on, a shot and an eye.</summary>
        private static void Stands(Transform parent, MapDef map, PlacePlan plan, RegionKit.Region region)
        {
            var stands = PlaceStands.Of(map, plan, region);
            if (stands.Count == 0) return;
            var under = Child(parent, "stands");
            foreach (var s in stands)
            {
                // (a thing with a shape of its own is made when it comes, in the place's own materials)
                var own = s.Model.As != null && parent.TryGetComponent<PlaceDressing>(out var on) ? on : null; var go = own != null ? Child(under, s.Def.Id).gameObject : Instance(s.Model.Path, under);
                if (own != null) { go.SetActive(false); var made = go.AddComponent<PlaceMade>(); made.Kind = s.Model.As; made.Palette = own.Palette; made.Parts = own.Parts; made.Shade = own.Shade; }
                if (go == null) { Debug.LogError($"PlaceBuilder: {map.Id}: no model for {s.Def.Id}"); continue; }
                go.name = s.Def.Id;
                go.transform.SetLocalPositionAndRotation(new Vector3(s.X, s.Y, s.Z), Quaternion.Euler(0f, s.Yaw, 0f));
                go.transform.localScale = Vector3.one * s.Model.Scale;
                var gate = go.AddComponent<PlaceGate>(); gate.Map = map.Id; gate.Thing = s.Def.Id;
                go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                var middle = new Vector3((s.Model.X0 + s.Model.X1) / 2, s.Model.Height / 2, (s.Model.Z0 + s.Model.Z1) / 2);
                var size = new Vector3(s.Model.X1 - s.Model.X0, s.Model.Height, s.Model.Z1 - s.Model.Z0);
                var block = go.AddComponent<NavMeshObstacle>();
                block.shape = NavMeshObstacleShape.Box; block.center = middle; block.size = size;
                block.carving = true; block.carveOnlyStationary = false;
                var cover = Child(go.transform, "cover").gameObject; cover.layer = PlaceCovers.Layer;
                var box = cover.AddComponent<BoxCollider>(); box.center = middle; box.size = size;
                go.SetActive(false);
            }
        }

        /// <summary>The map's own doors (Core <see cref="PlaceGates.Doors"/>): each a leaf on its hinge that swings when the story opens it, and holds
        /// the way, the shots and the eyes while it is shut.</summary>
        private static void Leaves(Transform parent, MapDef map, PlacePlan plan, string meshDir, string prefix, HashSet<string> stored)
        {
            var doors = PlaceGates.Doors(map, plan);
            if (doors.Count == 0) return;
            var under = Child(parent, "doors");
            Material M(string key) => _climate != null ? Regional(key, true) : CityMaterial(key);
            var trim = new CityGeo();
            foreach (var d in doors) foreach (var p in d.Trim) trim.Add(p);
            CityRenderer(under, "trim", trim, $"{meshDir}/{prefix}doors.asset", stored, true, M);
            foreach (var d in doors)
            {
                var geo = new CityGeo();
                foreach (var p in d.Pieces) geo.Add(p);
                CityRenderer(under, d.Def.Id, geo, $"{meshDir}/{prefix}door_{d.Def.Id}.asset", stored, true, M);
                var go = under.Find(d.Def.Id).gameObject;
                go.transform.SetLocalPositionAndRotation(new Vector3(d.X, d.Y, d.Z), Quaternion.Euler(0f, d.Yaw, 0f));
                var gate = go.AddComponent<PlaceGate>(); gate.Map = map.Id; gate.Door = d.Def.Id; gate.Swing = PlaceGates.Swing; gate.Middle = new Vector3(d.Width / 2, 0f, 0f);
                go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                var block = go.AddComponent<NavMeshObstacle>();
                block.shape = NavMeshObstacleShape.Box;
                block.center = new Vector3(d.Width / 2, d.Height / 2, 0f); block.size = new Vector3(d.Width, d.Height, 0.6f);
                block.carving = true; block.carveOnlyStationary = false;
                var cover = Child(go.transform, "cover").gameObject; cover.layer = PlaceCovers.Layer;
                var box = cover.AddComponent<BoxCollider>(); box.center = new Vector3(d.Width / 2, d.Height / 2, 0f); box.size = new Vector3(d.Width, d.Height, 0.08f);
            }
        }

        /// <summary>A map's tiles as rectangles (metres), rows first.</summary>
        private static List<RegionKit.Rectangle> Rectangles(PlacePlan plan, Func<int, bool> on)
        {
            int n = plan.Columns, m = plan.Rows;
            var done = new bool[n * m]; var list = new List<RegionKit.Rectangle>();
            for (var j = 0; j < m; j++)
                for (var i = 0; i < n; i++)
                {
                    if (done[j * n + i] || !on(j * n + i)) continue;
                    var i1 = i; while (i1 + 1 < n && !done[j * n + i1 + 1] && on(j * n + i1 + 1)) i1++;
                    var j1 = j; while (j1 + 1 < m && Enumerable.Range(i, i1 - i + 1).All(x => !done[(j1 + 1) * n + x] && on((j1 + 1) * n + x))) j1++;
                    for (var y = j; y <= j1; y++) for (var x = i; x <= i1; x++) done[y * n + x] = true;
                    var (ax, az) = plan.Centre(i - 0.5, j1 + 0.5); var (bx, bz) = plan.Centre(i1 + 0.5, j - 0.5);
                    list.Add(new RegionKit.Rectangle(ax, az, bx, bz));
                }
            return list;
        }

        /// <summary>The places' materials (the frontier's weathered ones, the city's, the regions', the grounds') as entries of the
        /// library's materials group, one bundle each: every place's bundle then holds its own meshes and nothing it shares.</summary>
        private static void MaterialEntries(AddressableAssetSettings settings)
        {
            var group = Group(settings, AddressablesBuild.MaterialsGroup);
            settings.AddLabel("material", false);
            var mats = new List<(string Path, string Name)>();
            void From(string dir, string prefix, string pattern = "*.mat")
            {
                if (!Directory.Exists(dir)) return;
                foreach (var p in Directory.GetFiles(dir, pattern).Select(p => p.Replace('\\', '/')).OrderBy(p => p, StringComparer.Ordinal))
                    mats.Add((p, $"{prefix}_{Path.GetFileNameWithoutExtension(p)}"));
            }
            From(WeatheredDir, "weathered"); From(CityDir, "city"); From(TerrainLayerLibrary.Dir, "ground", "Road*.mat"); From(TerrainLayerLibrary.Dir, "ground", "Ground_*.mat"); From(DressDir, "dress"); From(TerrainLayerLibrary.Dir, "ground", "Water*.mat");
            if (Directory.Exists(RegionsDir))
                foreach (var dir in Directory.GetDirectories(RegionsDir).Select(d => d.Replace('\\', '/')).OrderBy(d => d, StringComparer.Ordinal)) From(dir, Path.GetFileName(dir));
            foreach (var (path, name) in mats)
            {
                var guid = AssetDatabase.AssetPathToGUID(path);
                if (string.IsNullOrEmpty(guid)) continue;
                var entry = settings.CreateOrMoveEntry(guid, group, false, false);
                entry.address = $"{AddressablesBuild.MaterialsGroup}/{name}";
                entry.SetLabel("material", true, true, false);
            }
            EditorUtility.SetDirty(group);
        }
    }
}
