using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SecondFace.Core.Scene;
using SecondFace.Core.World;
using SecondFace.Game.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SecondFace.EditorTools
{
    /// <summary>
    /// The megacity kit's builder (Meridian's districts): Core <see cref="CityKit"/> raises the district as pieces; here they
    /// are merged per merge cell (<see cref="CityKit.Cell"/> m square: one renderer a cell, one draw per material it uses)
    /// and per skyline group (the near and the far ring of each sector round the district: their own renderers, casting no
    /// shadow), drawn with SecondFace/City (one material per <see cref="CityKit.Keys"/> key in
    /// Assets/SecondFace/Materials/City: the library's maps, each piece's colour in its vertices, the light patterns in
    /// uv1). Each room keeps its PlaceBuilding (its box reaching over everything on its roof, so the cutaway opens it
    /// whole); the streets are tile-true patches on SecondFace/Road with kerbs; canals and drops cut the ground
    /// (PlaceHole) with a sheet of the world's water; the map's props are the kits' (but its street lights, lightboxes and
    /// boats, which the kit makes), the yards the frontier's scenes by the district's weights; lights and markers as the
    /// frontier's. Pure layout lives in Core; nothing here decides where anything goes.
    /// </summary>
    public static partial class PlaceBuilder
    {
        public const string CityDir = "Assets/SecondFace/Materials/City";
        public const string CityShader = "SecondFace/City";

        /// <summary>A city material's library texture (null: none), its wear (grime, streaks, dust on top), how metallic and
        /// glossy the library's mask is taken, and how far the piece's colour replaces the texture's own (Recolour, over
        /// the texture's mean linear luminance, measured on the library's maps): paint, concrete and painted steel take the
        /// district's colours, sheet, timber and tiles keep their own.</summary>
        private static readonly Dictionary<string, (string Tex, float Grime, float Streaks, float Dust, float Metal, float Smooth, float Recolour, float MeanLum)> CityLib = new()
        {
            ["concrete"] = ("concrete_wall", 0.55f, 0.4f, 0.3f, 1f, 1f, 0.85f, 0.086f),
            ["painted"] = ("painted", 0.5f, 0.35f, 0.25f, 1f, 1f, 1f, 0.130f),
            ["brick"] = ("brick", 0.55f, 0.3f, 0.25f, 1f, 1f, 0.35f, 0.310f),
            ["metal"] = ("steel_painted", 0.35f, 0.5f, 0.3f, 1f, 1f, 0.9f, 0.227f),
            ["tin"] = ("tin", 0.3f, 0.55f, 0.35f, 1f, 1f, 0f, 0.097f),
            ["rust"] = ("rust", 0.3f, 0.55f, 0.3f, 1f, 1f, 0f, 0.21f),
            ["scrap"] = ("scrap", 0.3f, 0.55f, 0.35f, 1f, 1f, 0f, 0.158f),
            ["canvas"] = ("canvas", 0.3f, 0.2f, 0.2f, 0f, 0.6f, 0.8f, 0.448f),
            ["planks"] = ("planks", 0.45f, 0.3f, 0.3f, 1f, 1f, 0f, 0.061f),
            ["grate"] = ("grate", 0.3f, 0.3f, 0.2f, 1f, 1f, 0f, 0.203f),
            ["tiles"] = ("tiles", 0.25f, 0.1f, 0.25f, 1f, 1f, 0f, 0.184f),
            ["soil"] = ("grass", 0.1f, 0f, 0f, 0f, 0.5f, 0.7f, 0.115f),
            ["light"] = (null, 0.3f, 0.2f, 0.1f, 0f, 1f, 0f, 0.2f),
        };

        /// <summary>The street's surfaces: a map floor → the library key its patch is drawn with (SecondFace/Road).</summary>
        private static readonly Dictionary<string, string> CityGroundKeys = new()
        {
            ["asphalt"] = "asphalt", ["concrete"] = "concrete", ["tile"] = "tiles", ["metal"] = "metal_plate", ["grate"] = "grate",
            ["rubble"] = "rubble", ["dirt"] = "trail", ["wood"] = "wood_floor", ["sand"] = "sand",
        };

        /// <summary>The city's own dressing → baked props (Models/Nature), a variant picked by the seed.</summary>
        private static readonly Dictionary<string, string[]> CityProps = new()
        {
            ["shrub"] = new[] { "shrub_02", "shrub_03", "wild_rooibos_bush" },
            ["bag"] = new[] { "compost_bag_02", "cardboard_box_01" },
        };

        /// <summary>The district under <paramref name="parent"/>: buildings (their cutaway boxes), the merged cells and
        /// skyline, the street, the water, props, yards, lights, markers. A district under the city (<paramref name="cell"/>) is
        /// a cavern: the surface is not drawn while the player is in it.</summary>
        private static void CityLayer(Transform parent, PlacePlan plan, CityKit.City city, PlaceDress dress, PlaceCells.Cell cell, string meshDir, string prefix, HashSet<string> stored, Dictionary<string, int> unknown)
        {
            if (cell is { Below: true })
            {
                var cavern = parent.gameObject.AddComponent<PlaceBuilding>();
                cavern.Map = plan.Id;
                cavern.Footprint = new Vector4(-plan.Width / 2 - 1f, -plan.Depth / 2 - 1f, plan.Width / 2 + 1f, plan.Depth / 2 + 1f);
                cavern.Floor = -3f;   // (its canals are waded)
                cavern.Height = PlaceCells.Headroom;
                cavern.Underground = cavern.Cavern = true;
            }
            // the buildings: a PlaceBuilding per room, its box over all its storeys and its roof's things (a roofless court,
            // the dead mall's, is the open air: no building opens round it; the see-through keeps its walls off the player)
            var buildings = Child(parent, "buildings");
            var roofs = new Dictionary<int, Transform>();
            foreach (var room in plan.Rooms)
            {
                if (city.BlockOf(room.Index)?.Roof == "open") continue;
                var b = Child(buildings, $"building_{room.Index}_{room.Wall}");
                var pb = b.gameObject.AddComponent<PlaceBuilding>();
                pb.Map = plan.Id;
                pb.Footprint = new Vector4(room.X0, room.Z0, room.X1, room.Z1);
                pb.Floor = FloorTop(room);
                pb.Height = city.OpenHeight(room.Index);
                pb.Roof = Child(b, "roof");
                pb.Fittings = Child(b, "fittings");
                roofs[room.Index] = pb.Roof;
            }

            // the pieces, merged: a cell's in the place, a skyline group's beyond it
            var cells = new Dictionary<int, CityGeo>();
            foreach (var p in city.Pieces)
            {
                if (!cells.TryGetValue(p.Cell, out var geo)) cells[p.Cell] = geo = new CityGeo();
                geo.Add(p);
            }
            var cityRoot = Child(parent, "city");
            var skyline = Child(parent, "skyline");
            foreach (var key in cells.Keys.OrderBy(k => k))
            {
                var inPlace = key >= 0;
                var name = inPlace ? $"cell_{key}" : $"skyline_{-1 - key}";
                CityRenderers(inPlace ? cityRoot : skyline, name, cells[key], $"{meshDir}/{prefix}city_{name}", stored, inPlace);
            }

            // the street: each paving a patch of whole tiles, dirt along the joints between them; earth and rubble run out over it
            var ground = Child(parent, "ground");
            var fields = Fields(plan, dress, city.Style.Damp, new Hasher(1200));
            var edge = new GroundEdge(plan, city.Wet, null, f => GroundEdge.Loose(f, false, city.Style.Lawns)) { Whole = cell != null };
            foreach (var floor in plan.Ground.Where(g => g != null && g != "water").Distinct().OrderBy(g => g, StringComparer.Ordinal))
            {
                if (!CityGroundKeys.TryGetValue(floor, out var key)) key = "concrete";
                if (floor == "dirt" && city.Style.Lawns) key = "lawn";
                var mesh = cell == null && GroundEdge.Loose(floor, false, city.Style.Lawns) ? Ground(plan, floor, edge, fields)
                    : TilePatch(plan, floor, Joined(fields, edge, floor, cell != null), k => plan.RoomAt[k] >= 0 || city.Wet[k]);
                if (mesh == null) continue;
                var mat = cell != null ? Surface(key, 0f, 0f, !cell.Below) : Surface(key, floor == "rubble" ? 0.3f : floor == "asphalt" ? 0.15f : 0f);
                if (mat == null) continue;
                var go = Child(ground, $"ground_{floor}").gameObject;
                go.AddComponent<MeshFilter>().sharedMesh = Store($"{meshDir}/{prefix}ground_{floor}.asset", mesh, stored);
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                if (cell != null && GroundEdge.Loose(floor, false, city.Style.Lawns)) Spilt(ground, plan, floor, key, edge, fields, _ => 0.04f, $"{meshDir}/{prefix}ground_{floor}_over.asset", stored);
            }

            Indoors(ground, plan, dress, city.Style.Damp * 0.5f, meshDir, prefix, stored);

            // water and drops: the ground cut away over them, a sheet of the world's water in the channel
            if (city.Pools.Count > 0)
            {
                var water = Child(parent, "water");
                var waterMat = AssetDatabase.LoadAssetAtPath<Material>($"{TerrainLayerLibrary.Dir}/Water.mat");
                for (var k = 0; k < city.Pools.Count; k++)
                {
                    var pool = city.Pools[k];
                    // (the terrain is cut on the surface alone: there is none in a cell)
                    if (cell == null) Child(water, $"hole_{k}").gameObject.AddComponent<PlaceHole>().Area = new Rect(pool.X0, pool.Z0, pool.X1 - pool.X0, pool.Z1 - pool.Z0);
                    if (waterMat == null || (city.Aloft && pool.Void)) continue;   // (off a tower's edge there is the city below)
                    var go = Child(water, $"water_{k}").gameObject;
                    go.AddComponent<MeshFilter>().sharedMesh = Store($"{meshDir}/{prefix}water_{k}.asset", Sheet(pool), stored);
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = waterMat;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;   // (a NavMesh from render meshes walks on water)
                }
                if (waterMat == null) Debug.LogWarning("PlaceBuilder: no water material (Second Face/Build terrain layers)");
            }

            // the map's props from the kits, but those the city makes (street lights, lightboxes, boats)
            var props = Child(parent, "props");
            for (var k = 0; k < plan.Items.Count; k++)
            {
                var item = plan.Items[k];
                if (CityKit.Makes(item.Kind, item.Id) || city.Afloat.Contains(k)) { if (item.Id != null) Answers(Child(props, item.Id), city, k); continue; }
                var y = city.ItemY.TryGetValue(k, out var dy) ? dy : item.Room >= 0 ? FloorTop(plan.Rooms[item.Room]) : 0f;
                var (x, z) = city.ItemAt.TryGetValue(k, out var moored) ? moored : (item.X, item.Z);
                Prop(props, plan, item, new Vector3(x, y, z), item.Yaw, unknown);
            }
            // the city's own baked dressing (roof gardens' plants go with their roof: they hide when it opens)
            var dressing = Child(parent, "dressing");
            var n = 0;
            foreach (var p in city.Props)
            {
                n++;
                if (!CityProps.TryGetValue(p.Kind, out var keys)) continue;
                var path = Baked(keys[n % keys.Length], n);
                if (path == null) continue;
                var go = Instance(path, p.Building >= 0 && roofs.TryGetValue(p.Building, out var roof) ? roof : dressing);
                if (go == null) continue;
                // (a roof's transform is the place's: every holder under the place stands at its origin)
                go.transform.SetLocalPositionAndRotation(new Vector3(p.X, p.Y, p.Z), Quaternion.Euler(0, p.Yaw, 0));
            }
            Scenes(plan, city.Yards, Child(parent, "yards"));

            Lights(parent, plan);
            Markers(parent, plan, city);
            Debug.Log($"PlaceBuilder: {plan.Id}: {cells.Count(c => c.Key >= 0)} cells, {cells.Count(c => c.Key < 0)} skyline groups, {city.Pieces.Count} pieces");
        }

        /// <summary>A thing the city makes itself (a lit sign up on its post, a street light, a boat) and the story has a mark on: its pieces
        /// are drawn with the rest of the city, so what a finger meets is a body of its own, a box for each of its greater pieces
        /// (Game Interactable.Stands finds it by the mark's name).</summary>
        private static void Answers(Transform body, CityKit.City city, int item)
        {
            foreach (var p in city.Pieces.Where(p => p.Item == item && p.Shape != CityKit.Shape.Quad).OrderByDescending(p => Mathf.Max(p.SX, p.SZ) * p.SY).Take(6))
            {
                var part = Child(body, "body"); part.SetLocalPositionAndRotation(new Vector3(p.X, p.Y, p.Z), Quaternion.Euler(p.Pitch, p.Yaw, 0));
                part.gameObject.AddComponent<BoxCollider>().size = new Vector3(Mathf.Max(p.SX, 0.2f), Mathf.Max(p.SY, 0.1f), Mathf.Max(p.Shape == CityKit.Shape.Prism ? p.SX : p.SZ, 0.2f));
            }
        }

        /// <summary>A surface's patch: its tiles (but those <paramref name="not"/> of it: in rooms, under water) at the street's
        /// level, alpha 1 (crisp edges), UVs in metres.</summary>
        private static Mesh TilePatch(PlacePlan plan, string floor, Func<float, float, Color> fields, Func<int, bool> not) =>
            Patch($"ground_{floor}", Enumerable.Range(0, plan.Rows * plan.Columns).Where(k => plan.Ground[k] == floor && !not(k)).Select(k =>
            {
                var (x, z) = plan.Centre(k % plan.Columns, k / plan.Columns); const float h = PlacePlan.Tile / 2;
                return (x - h, z - h, x + h, z + h, 0.04f);
            }), fields);

        /// <summary>Level rectangles (x0, z0, x1, z1, y) as one mesh, a vertex at least every metre (they carry the
        /// <paramref name="fields"/>), shared where they meet; null for none.</summary>
        private static Mesh Patch(string name, IEnumerable<(float X0, float Z0, float X1, float Z1, float Y)> rects, Func<float, float, Color> fields)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var col = new List<Color>(); var tris = new List<int>();
            var index = new Dictionary<(int, int, int), int>();
            int V(float x, float z, float y)
            {
                var key = (Mathf.RoundToInt(x * 100), Mathf.RoundToInt(z * 100), Mathf.RoundToInt(y * 100));
                if (index.TryGetValue(key, out var at)) return at;
                index[key] = at = v.Count;
                v.Add(new Vector3(x, y, z)); uv.Add(new Vector2(x, z)); col.Add(fields(x, z));
                return at;
            }
            foreach (var (x0, z0, x1, z1, y) in rects)
            {
                int nx = Mathf.Max(1, Mathf.CeilToInt(x1 - x0 - 0.05f)), nz = Mathf.Max(1, Mathf.CeilToInt(z1 - z0 - 0.05f));
                for (var j = 0; j < nz; j++)
                    for (var i = 0; i < nx; i++)
                    {
                        float ax = Mathf.Lerp(x0, x1, (float)i / nx), bx = Mathf.Lerp(x0, x1, (i + 1f) / nx), az = Mathf.Lerp(z0, z1, (float)j / nz), bz = Mathf.Lerp(z0, z1, (j + 1f) / nz);
                        int a = V(ax, az, y), b = V(ax, bz, y), c = V(bx, bz, y), d = V(bx, az, y);
                        // clockwise seen from above (Unity's front face)
                        tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(a); tris.Add(c); tris.Add(d);
                    }
            }
            if (tris.Count == 0) return null;
            var mesh = new Mesh { name = name, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tris, 0);
            mesh.SetColors(col);
            mesh.SetNormals(Enumerable.Repeat(Vector3.up, v.Count).ToList());
            mesh.SetTangents(Enumerable.Repeat(new Vector4(1, 0, 0, 1), v.Count).ToList());
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>The floors of the rooms as the ground outside is drawn (slabs, cracks, stains, the worn way through a door):
        /// the top of each room's slab (<see cref="PlacePlan.Sheeted"/>), one mesh a surface for all of the map.</summary>
        private static void Indoors(Transform ground, PlacePlan plan, PlaceDress dress, float damp, string meshDir, string prefix, HashSet<string> stored, RegionKit.Region region = null)
        {
            var fields = Fields(plan, dress, damp, new Hasher(1300)); var edge = GroundEdge.Indoors(plan);
            var sky = PlaceCells.For(plan.Id) is not { Below: true };   // (a room is seen with its roof off, in the light of the hour)
            // (earth and rubble inside are the country's own, as outside)
            string Key(string f) => GroundEdge.Loose(f, false) && region != null && region.Look.Ground.TryGetValue(f, out var own) && own != null ? own : CityGroundKeys[f];
            foreach (var floor in plan.Rooms.SelectMany(r => plan.Floored(r).Select(f => f.Floor)).Where(PlacePlan.Sheeted).Distinct().OrderBy(f => f, StringComparer.Ordinal))
            {
                var mesh = Patch($"inside_{floor}", plan.Rooms.SelectMany(r => plan.Floored(r).Where(f => f.Floor == floor).Select(f => (f.X0, f.Z0, f.X1, f.Z1, FloorTop(r)))), Joined(fields, edge, floor, true));
                var mat = mesh != null ? Surface(Key(floor), 0f, 0f, sky) : null;
                if (mat == null) { Debug.LogError($"PlaceBuilder: {plan.Id}: no surface for the rooms' {floor}: their floor is open"); continue; }
                var go = Child(ground, $"inside_{floor}").gameObject;
                go.AddComponent<MeshFilter>().sharedMesh = Store($"{meshDir}/{prefix}inside_{floor}.asset", mesh, stored);
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;
                if (GroundEdge.Loose(floor, false)) Spilt(ground, plan, floor, Key(floor), edge, fields, k => FloorTop(plan.Rooms[plan.RoomAt[k]]), $"{meshDir}/{prefix}inside_{floor}_over.asset", stored);
            }
        }

        /// <summary>What a loose floor that is whole on its own tiles (indoors, in a cell) runs out over the floors beside it: a metre
        /// grid over the tiles it reaches, drawn over them as the ground outdoors is over the country's.</summary>
        private static void Spilt(Transform ground, PlacePlan plan, string floor, string key, GroundEdge edge, Func<float, float, Color> fields, Func<int, float> level, string path, HashSet<string> stored)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var col = new List<Color>(); var tris = new List<int>(); var index = new Dictionary<(int, int, int), int>();
            for (var k = 0; k < plan.RoomAt.Length; k++)
            {
                if (edge.Shut(k) || edge.Floor(k) == null || edge.Floor(k) == floor) continue;
                var y = level(k); var (cx, cz) = plan.Centre(k % plan.Columns, k / plan.Columns);
                for (var q = 0; q < 4; q++)
                {
                    float x0 = cx - 1 + (q & 1), z0 = cz - 1 + (q >> 1); var a = new float[4]; var any = false;
                    for (var c = 0; c < 4; c++) any |= (a[c] = edge.LooseAt(floor, x0 + (c & 1), z0 + (c >> 1))) > 0.01f;
                    if (!any) continue;
                    int V(int c)
                    {
                        float x = x0 + (c & 1), z = z0 + (c >> 1); var at = (Mathf.RoundToInt(x * 10), Mathf.RoundToInt(z * 10), Mathf.RoundToInt(y * 100));
                        if (index.TryGetValue(at, out var n)) return n;
                        index[at] = n = v.Count; v.Add(new Vector3(x, y, z)); uv.Add(new Vector2(x, z)); var f = fields(x, z); f.a = a[c]; col.Add(f);
                        return n;
                    }
                    int i0 = V(0), i1 = V(1), i2 = V(2), i3 = V(3);
                    tris.Add(i0); tris.Add(i2); tris.Add(i1); tris.Add(i1); tris.Add(i2); tris.Add(i3);
                }
            }
            if (tris.Count == 0) return;
            var mesh = new Mesh { name = $"{floor}_over" };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetColors(col); mesh.SetTriangles(tris, 0);
            mesh.SetNormals(Enumerable.Repeat(Vector3.up, v.Count).ToList()); mesh.SetTangents(Enumerable.Repeat(new Vector4(1, 0, 0, 1), v.Count).ToList()); mesh.RecalculateBounds();
            var mat = Surface(key, 0f); if (mat == null) return;
            var go = Child(ground, $"{floor}_over").gameObject; go.AddComponent<MeshFilter>().sharedMesh = Store(path, mesh, stored);
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;
            go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        }

        /// <summary>A pool's sheet of water at its level (SecondFace/Water: uv0.x the depth under it, uv1 the flow).</summary>
        private static Mesh Sheet(CityKit.Pool pool)
        {
            var y = pool.Level;
            var v = new List<Vector3> { new(pool.X0, y, pool.Z0), new(pool.X0, y, pool.Z1), new(pool.X1, y, pool.Z1), new(pool.X1, y, pool.Z0) };
            var depth = pool.Level - pool.Floor;
            var mesh = new Mesh { name = "water" };
            mesh.SetVertices(v);
            mesh.SetUVs(0, Enumerable.Repeat(new Vector2(depth, 0), 4).ToList());
            mesh.SetUVs(1, Enumerable.Repeat(pool.Void ? new Vector2(0.15f, 0.02f) : new Vector2(0.04f, 0.01f), 4).ToList());
            mesh.SetNormals(Enumerable.Repeat(Vector3.up, 4).ToList());
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A merge cell of the city's or a region's pieces, each material a mesh of its own with its own bounds. As one mesh of 48 m a cell
        /// with a corner in the frame cost every material it had: where two districts meet, 72 draws for the 19 that stood in view.</summary>
        private static void CityRenderers(Transform parent, string name, CityGeo geo, string path, HashSet<string> stored, bool shadows, Func<string, Material> material = null)
        {
            var at = Child(parent, name);
            foreach (var key in geo.Keys)
            {
                var go = Child(at, key).gameObject;
                go.AddComponent<MeshFilter>().sharedMesh = Store($"{path}_{key}.asset", geo.ToMesh($"{name}_{key}", key), stored);
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = (material ?? CityMaterial)(key);
                mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                _parts.Add(mr);
            }
        }

        /// <summary>The meshes that are one material of a cell: the sun has their shadows in its own mesh, however many triangles they are.</summary>
        private static readonly HashSet<MeshRenderer> _parts = new();

        private static void CityRenderer(Transform parent, string name, CityGeo geo, string path, HashSet<string> stored, bool shadows, Func<string, Material> material = null)
        {
            if (geo.Empty) return;
            var mesh = geo.ToMesh(name, out var keys);
            var go = Child(parent, name).gameObject;
            go.AddComponent<MeshFilter>().sharedMesh = Store(path, mesh, stored);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = keys.Select(material ?? CityMaterial).ToArray();
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        /// <summary>A city material on SecondFace/City: the library's maps and the key's wear; the light material carries
        /// the patterns (no maps). Falls back to the frontier's weathered material when the shader is missing.</summary>
        private static Material CityMaterial(string key)
        {
            var shader = Shader.Find(CityShader);
            CityLib.TryGetValue(key, out var e);
            if (shader == null)
            {
                Debug.LogWarning($"PlaceBuilder: {CityShader} is missing; {key} falls back to the frontier's material");
                return Weathered(e.Tex ?? "painted");
            }
            Directory.CreateDirectory(CityDir);
            var path = $"{CityDir}/{key}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var fresh = m == null;
            if (fresh) m = new Material(shader) { name = key };
            else if (m.shader != shader) m.shader = shader;
            var lib = TextureLibrary.Load();
            if (e.Tex != null && lib.TryGetValue(e.Tex, out var entry))
            {
                m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TextureLibrary.MapPath(e.Tex, "d")));
                m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TextureLibrary.MapPath(e.Tex, "n")));
                m.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TextureLibrary.MapPath(e.Tex, "mask")));
                m.SetTextureScale("_BaseMap", Vector2.one / Mathf.Max(0.01f, entry.Metres));
            }
            else
            {
                m.SetTexture("_BaseMap", null); m.SetTexture("_BumpMap", null); m.SetTexture("_MaskMap", null);
                m.SetTextureScale("_BaseMap", Vector2.one);
                if (e.Tex != null) Debug.LogWarning($"PlaceBuilder: no library texture {e.Tex} for the city's {key}");
            }
            m.SetFloat("_GrimeAmount", e.Grime); m.SetFloat("_Streaks", e.Streaks); m.SetFloat("_DustAmount", e.Dust);
            m.SetFloat("_Metal", e.Metal); m.SetFloat("_Smooth", e.Smooth);
            m.SetFloat("_Recolour", e.Recolour); m.SetFloat("_MeanLum", e.MeanLum); m.SetFloat("_Albedo", 0.6f);
            m.SetFloat("_Light", key == "light" ? 1f : 0f);
            m.SetFloat("_Emission", 4f); m.SetFloat("_EmissionDay", 0.35f);
            m.SetFloat("_GridBay", CityKit.GridBay); m.SetFloat("_GridStorey", CityKit.Storey);
            m.enableInstancing = true;
            if (fresh) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>The city's pieces gathered into one mesh, a submesh per material: boxes (no underside unless asked),
        /// single faces, upright prisms with a cap; UVs in metres projected on each face's dominant axis (as the frontier's
        /// Geo: the light material's patterns and the window grid read them), the piece's colour (linear) and its grime or
        /// lit share in the vertex colour, its pattern and number in uv1.</summary>
        private sealed class CityGeo
        {
            private readonly List<Vector3> _v = new(), _n = new();
            private readonly List<Vector2> _uv = new(), _x = new();
            private readonly List<Color> _c = new();
            private readonly Dictionary<string, List<int>> _subs = new();
            public bool Empty => _v.Count == 0;
            /// <summary>The materials it has, in a fixed order.</summary>
            public IEnumerable<string> Keys => _subs.Keys.OrderBy(k => k, StringComparer.Ordinal);

            private List<int> Sub(string key) => _subs.TryGetValue(key, out var l) ? l : _subs[key] = new List<int>();

            private void Face(Vector3[] corners, Vector3 normal, string key, Color colour, Vector2 extra)
            {
                var tris = Sub(key);
                var i0 = _v.Count;
                var ax = Mathf.Abs(normal.x) >= Mathf.Abs(normal.y) && Mathf.Abs(normal.x) >= Mathf.Abs(normal.z) ? 0 : Mathf.Abs(normal.y) >= Mathf.Abs(normal.z) ? 1 : 2;
                foreach (var p in corners)
                {
                    _v.Add(p); _n.Add(normal); _c.Add(colour); _x.Add(extra);
                    _uv.Add(ax == 0 ? new Vector2(p.z * Mathf.Sign(normal.x), p.y) : ax == 1 ? new Vector2(p.x, p.z) : new Vector2(-p.x * Mathf.Sign(normal.z), p.y));
                }
                // corners go round clockwise seen from outside: Unity's front face
                for (var k = 1; k + 1 < corners.Length; k++) { tris.Add(i0); tris.Add(i0 + k); tris.Add(i0 + k + 1); }
            }

            private static Color Linear(Rgb c, float a)
            {
                var col = new Color(c.R, c.G, c.B, a);
                return QualitySettings.activeColorSpace == ColorSpace.Linear ? new Color(col.linear.r, col.linear.g, col.linear.b, a) : col;
            }

            public void Add(CityKit.Piece p)
            {
                var r = Quaternion.Euler(p.Pitch, p.Yaw, 0);
                var centre = new Vector3(p.X, p.Y, p.Z);
                var h = new Vector3(p.SX / 2, p.SY / 2, p.SZ / 2);
                var colour = Linear(p.Tint, p.A);
                var extra = new Vector2((int)p.Pattern, p.P);
                Vector3 P(float x, float y, float z) => centre + r * new Vector3(x * h.x, y * h.y, z * h.z);
                switch (p.Shape)
                {
                    case CityKit.Shape.Quad:
                        Face(new[] { P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1) }, r * Vector3.forward, p.Key, colour, extra);
                        return;
                    case CityKit.Shape.Prism:
                    {
                        var n = Mathf.Max(3, p.Sides);
                        Vector3 Ring(int k, float y) { var a = k * Mathf.PI * 2 / n; return P(Mathf.Cos(a), y, Mathf.Sin(a)); }
                        for (var k = 0; k < n; k++)
                        {
                            var mid = (k + 0.5f) * Mathf.PI * 2 / n;
                            var normal = r * new Vector3(Mathf.Cos(mid), 0, Mathf.Sin(mid));
                            Face(new[] { Ring(k, -1), Ring(k, 1), Ring(k + 1, 1), Ring(k + 1, -1) }, normal, p.Key, colour, extra);
                        }
                        var cap = new Vector3[n];
                        for (var k = 0; k < n; k++) cap[k] = Ring(n - 1 - k, 1);
                        Face(cap, r * Vector3.up, p.Key, colour, extra);
                        return;
                    }
                }
                Face(new[] { P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1) }, r * Vector3.right, p.Key, colour, extra);
                Face(new[] { P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1) }, r * Vector3.left, p.Key, colour, extra);
                if (p.Open) { }
                else if (p.TopKey != null)
                    Face(new[] { P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1) }, r * Vector3.up, p.TopKey, Linear(p.Tint * 0.85f, 0.6f), new Vector2(-1, 0));
                else Face(new[] { P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1) }, r * Vector3.up, p.Key, colour, extra);
                if (p.Bottom) Face(new[] { P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1) }, r * Vector3.down, p.Key, colour, extra);
                Face(new[] { P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1) }, r * Vector3.forward, p.Key, colour, extra);
                Face(new[] { P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1) }, r * Vector3.back, p.Key, colour, extra);
            }

            /// <summary>What it has of one material (no corner is shared between two).</summary>
            public Mesh ToMesh(string name, string key)
            {
                var part = new CityGeo(); var tris = part.Sub(key); var at = new Dictionary<int, int>();
                foreach (var i in _subs[key])
                {
                    if (!at.TryGetValue(i, out var to)) { at[i] = to = part._v.Count; part._v.Add(_v[i]); part._n.Add(_n[i]); part._uv.Add(_uv[i]); part._x.Add(_x[i]); part._c.Add(_c[i]); }
                    tris.Add(to);
                }
                return part.ToMesh(name, out _);
            }

            public Mesh ToMesh(string name, out string[] keys)
            {
                keys = _subs.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();
                var mesh = new Mesh { name = name, indexFormat = _v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(_v); mesh.SetNormals(_n); mesh.SetUVs(0, _uv); mesh.SetUVs(1, _x); mesh.SetColors(_c);
                mesh.subMeshCount = keys.Length;
                for (var s = 0; s < keys.Length; s++) mesh.SetTriangles(_subs[keys[s]], s);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
