using System.Collections.Generic;
using System.IO;
using System.Linq;
using SecondFace.Core.Scene;
using SecondFace.Core.World;
using SecondFace.Game.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

namespace SecondFace.EditorTools
{
    /// <summary>
    /// What lies about in a place, put into its prefab: the plan of it is Core's (<see cref="PlaceDress"/>), kept as bytes on a
    /// <see cref="PlaceDressing"/> that makes it into meshes where the player is. Here are the materials it is drawn with and the
    /// one sheet all its surfaces are on: the library's own (<see cref="DressKit.Skins"/>), brought to a middle grey where a
    /// thing's paint is to colour them, and the dressing's (Textures/Dress), 512² each in a 2D array.
    /// </summary>
    public static partial class PlaceBuilder
    {
        public const string DressDir = "Assets/SecondFace/Materials/Dress";
        public const string SlicesPath = DressDir + "/" + DressSlices.Name;
        private static (Material Solid, Material Cut, Material Marks, Material MarksOn, Material Light, Material Shade)? _dress;

        /// <summary>A map's dressing under its layer of the place, and how worn its ground is; null when nothing is planned.</summary>
        private static PlaceDress Dressing(Transform parent, MapDef map, PlacePlan plan, string region, bool ruin, WorldLayout layout, PlaceCells.Cell cell)
        {
            var walk = PlaceWorks.Walk(map, out var p, out var city, out var country, region, layout);
            var dress = PlaceDress.Of(map, p, walk, city, country, ruin);
            var m = _dress ??= DressMaterials();
            var on = parent.gameObject.AddComponent<PlaceDressing>();
            var things = dress.Things.OrderBy(t => PlaceDress.CellOf(t.X, t.Z)).ToList(); on.Things = PlaceDress.Pack(things);
            on.Lamps = PlaceDress.Pack(PlaceDress.Lamps(p, things));
            var boxes = dress.Boxes(); on.Boxes = PlaceDress.Pack(boxes);
            on.Round = PlaceRound.Pack(PlaceRound.Of(boxes));
            // what of it and of the place itself stops a shot (the kits' own models have their colliders)
            var cover = PlaceCover.Of(p, walk, city, country, PlaceGates.Of(map, p, layout).Where(g => !g.Opens).SelectMany(g => g.Pieces), boxes);
            parent.gameObject.AddComponent<PlaceCovers>().Boxes = PlaceCover.Pack(cover);
            var floors = parent.gameObject.AddComponent<PlaceFloors>(); floors.Sheets = PlaceFloors.Kept(PlaceFloor.Of(p, city, country, cell)); floors.Spread = PlaceFloors.Kept(city); floors.Blocks = PlaceFloors.Kept(p.Masses);
            on.Solid = m.Solid; on.CutOut = m.Cut; on.Marks = m.Marks; on.MarksOn = m.MarksOn; on.Light = m.Light; on.Shade = m.Shade;
            on.Holder = Child(parent, "dressing_cells");
            on.Holder.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            on.Palette = dress.Palette;
            return dress;
        }

        /// <summary>The boxes of one of the dressing's things as a mesh, four corners a face.</summary>
        private static Mesh Boxes(string kind)
        {
            var made = new DressKit.Made(); DressKit.Make(new DressKit.Thing { Kind = kind, Scale = 1 }, made);
            var v = new List<Vector3>(); var n = new List<Vector3>(); var ix = new List<int>();
            foreach (var b in made.Solids)
            {
                var turn = Quaternion.Euler(0f, b.Yaw, 0f); var c = new Vector3(b.X, b.Y, b.Z); var h = new Vector3(b.Sx, b.Sy, b.Sz) / 2f;
                foreach (var (a, u) in new[] { (Vector3.up, Vector3.forward), (Vector3.down, Vector3.right), (Vector3.left, Vector3.up), (Vector3.right, Vector3.forward), (Vector3.forward, Vector3.right), (Vector3.back, Vector3.up) })
                {
                    var w = Vector3.Cross(a, u); var first = v.Count;   // (clockwise seen from outside)
                    foreach (var (p, q) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }) { v.Add(c + turn * Vector3.Scale(a + u * p + w * q, h)); n.Add(turn * a); }
                    ix.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
                }
            }
            var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTriangles(ix, 0); mesh.RecalculateBounds();
            return mesh;
        }

        private const string KitDir = "Assets/SecondFace/Kits/";

        /// <summary>The story's own small things (the kits' models: props, fences, porches) given to the dressing, which draws them with
        /// its cells: their renderers draw nothing from here on, and stay for the NavMesh. Not those that go with a building's roof
        /// or its fittings, nor a gate, which comes and goes, nor one that does not stand upright.</summary>
        private static void Give(Transform parent)
        {
            if (!parent.TryGetComponent<PlaceDressing>(out var on)) return;
            var kits = new List<PlaceDressing.Kit>(); var given = new List<MeshRenderer>(); var of = new List<byte>(); var known = new Dictionary<(Mesh, string), int>();
            var apart = new HashSet<Transform>(parent.GetComponentsInChildren<PlaceBuilding>(true).SelectMany(b => new[] { b.Roof, b.Fittings }).Where(t => t != null));
            foreach (var r in parent.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.TryGetComponent<MeshFilter>(out var f) || f.sharedMesh == null || r.GetComponentInParent<PlaceGate>(true) != null || r.GetComponentInParent<LODGroup>(true) != null) continue;
                var path = AssetDatabase.GetAssetPath(f.sharedMesh); var front = r.transform.parent != null && r.transform.parent.name == "fronts";
                if (!front && (!path.StartsWith(KitDir) || path.StartsWith(KitDir + "Trees/"))) continue;
                var loose = true; for (var t = r.transform; t != null && t != parent; t = t.parent) loose &= !apart.Contains(t);
                var turn = Quaternion.Inverse(parent.rotation) * r.transform.rotation; var scale = r.transform.lossyScale;
                if (!loose || Vector3.Angle(turn * Vector3.up, Vector3.up) > 0.5f || scale.x <= 0 || scale.y <= 0 || scale.z <= 0) continue;
                var slots = front ? new[] { "planks" } : r.sharedMaterials.Select(m => m == null ? "" : m.name.StartsWith("mat_") ? m.name.Substring(4) : m.name).ToArray(); var b = f.sharedMesh.bounds;
                if (slots.Length < f.sharedMesh.subMeshCount || !DressKit.Takes(slots, Mathf.Max(b.size.x * scale.x, b.size.z * scale.z), b.max.y * scale.y)) continue;
                // (a named prop may be another thing than its file shows: made by that name in its place)
                var name = front ? r.name : Named(r.transform, parent) ?? Path.GetFileNameWithoutExtension(path);
                if (!known.TryGetValue((f.sharedMesh, name), out var k))
                {
                    if (kits.Count == 255) continue;
                    known[(f.sharedMesh, name)] = k = kits.Count;
                    kits.Add(new PlaceDressing.Kit { Name = name, Slots = string.Join(" ", slots), Mesh = f.sharedMesh });
                }
                given.Add(r); of.Add((byte)k);
                r.sharedMaterials = new[] { on.Shade }; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            on.Kits = kits.ToArray(); on.Given = given.ToArray(); on.GivenKits = of.ToArray();
        }

        /// <summary>Higher than this a thing hides whoever stands behind it from the overhead camera.</summary>
        private const float Hides = 2f;

        /// <summary>What is too big for the dressing to draw (an engine, a tram, a boat, a vault's door, a crane) kept the plain library's surface,
        /// which never opens: whoever stood behind one was lost from sight. It wears the buildings' weathered one, which dissolves round
        /// the player, and stays whole where the building it stands in is cut open.</summary>
        private static void Opens(Transform parent)
        {
            foreach (var r in parent.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.TryGetComponent<MeshFilter>(out var f) || f.sharedMesh == null || f.sharedMesh.bounds.size.y * Mathf.Abs(r.transform.lossyScale.y) < Hides) continue;
                var path = AssetDatabase.GetAssetPath(f.sharedMesh); if (!path.StartsWith(KitDir) || path.StartsWith(KitDir + "Trees/")) continue;
                var mats = r.sharedMaterials; var changed = false;
                for (var k = 0; k < mats.Length; k++)
                {
                    if (mats[k] == null || mats[k].shader.name != "Universal Render Pipeline/Lit") continue;
                    mats[k] = Weathered(mats[k].name.StartsWith("mat_") ? mats[k].name.Substring(4) : mats[k].name, true); changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        /// <summary>What is made in the place of the named prop a renderer belongs to (Core <see cref="PlaceKinds.MadeOf"/>), if anything is.</summary>
        private static string Named(Transform t, Transform parent)
        {
            for (; t != null && t != parent; t = t.parent) if (PlaceKinds.MadeOf(t.name) is { } made) return made;
            return null;
        }

        private static (Material, Material, Material, Material, Material, Material) DressMaterials()
        {
            Directory.CreateDirectory(DressDir);
            DressSlices.Build(SlicesPath);
            var slices = AssetDatabase.LoadAssetAtPath<Texture2DArray>(SlicesPath);
            if (slices == null) Debug.LogError($"PlaceBuilder: {SlicesPath} is no texture array");
            Material Mat(string name, string shader)
            {
                var path = $"{DressDir}/{name}.mat"; var s = Shader.Find(shader);
                if (s == null) Debug.LogError($"PlaceBuilder: no shader {shader}");
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, path); }
                if (m.shader != s) m.shader = s;
                EditorUtility.SetDirty(m);
                return m;
            }
            var solid = Mat("Dress", "SecondFace/Dress"); solid.SetTexture("_Slices", slices); solid.SetFloat("_Cull", 2); solid.DisableKeyword("_CUT"); solid.SetFloat("_Cut", 0);
            var cut = Mat("DressCut", "SecondFace/Dress"); cut.SetTexture("_Slices", slices); cut.SetFloat("_Cull", 0); cut.EnableKeyword("_CUT"); cut.SetFloat("_Cut", 1);
            cut.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            var marks = Mat("DressMarks", "SecondFace/Dress Marks"); marks.SetTexture("_Sheet", DressTextures.Own("marks"));
            var on = Mat("DressMarksOn", "SecondFace/Dress Marks"); on.SetTexture("_Sheet", marks.GetTexture("_Sheet")); on.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest + 10;
            return (solid, cut, marks, on, Mat("DressLight", "SecondFace/Dress Light"), Mat("DressShade", "SecondFace/Shade"));
        }
    }

    /// <summary>The dressing's surfaces as one sheet of 4 by 6, imported as a texture array.</summary>
    public sealed class DressSlices : AssetPostprocessor
    {
        public const string Name = "slices.png";
        private const int Side = 512, Across = 4, Down = 6;

        public override uint GetVersion() => 2;

        private void OnPreprocessTexture()
        {
            if (assetPath != PlaceBuilder.SlicesPath) return;
            var imp = (TextureImporter)assetImporter;
            var s = new TextureImporterSettings(); imp.ReadTextureSettings(s);
            s.textureShape = TextureImporterShape.Texture2DArray; s.flipbookColumns = Across; s.flipbookRows = Down;
            s.sRGBTexture = true; s.alphaIsTransparency = false; s.mipmapEnabled = true; s.wrapMode = TextureWrapMode.Repeat; s.aniso = 4; s.npotScale = TextureImporterNPOTScale.None; s.mipMapsPreserveCoverage = false;   // (Dress.shader keeps what is thin)
            imp.SetTextureSettings(s);
            imp.maxTextureSize = 4096;
            var android = imp.GetPlatformTextureSettings("Android");
            android.overridden = true; android.maxTextureSize = 4096; android.format = TextureImporterFormat.ASTC_6x6;
            imp.SetPlatformTextureSettings(android);
        }

        /// <summary>Writes the sheet when what it is made of has changed (the hash is kept beside it).</summary>
        public static void Build(string path)
        {
            var own = new Queue<string>(new[] { "paint", "plain", "print", "carton", "net", "grass", "leaf", "clipped" });
            var from = DressKit.Skins.Select(k => k.Library != null ? TextureLibrary.MapPath(k.Library, "d") : $"{DressTextures.Dir}/{own.Dequeue()}.png").ToArray();
            using var sha = System.Security.Cryptography.SHA256.Create();
            var mark = "1 " + string.Join(" ", from.Select((f, k) => $"{f}:{(File.Exists(f) ? System.BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(f)), 0, 6) : "none")}:{DressKit.Skins[k].Recolour}"));
            var kept = path + ".from.txt";
            if (File.Exists(path) && File.Exists(kept) && File.ReadAllText(kept) == mark) return;
            var sheet = new Color32[Side * Across * Side * Down];
            for (var k = 0; k < sheet.Length; k++) sheet[k] = new Color32(188, 188, 188, 255);
            for (var k = 0; k < from.Length; k++)
            {
                if (!File.Exists(from[k])) { Debug.LogError($"PlaceBuilder: the dressing's surface {from[k]} is missing"); continue; }
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                t.LoadImage(File.ReadAllBytes(from[k]));
                var px = Fit(t.GetPixels32(), t.width, t.height); Object.DestroyImmediate(t);
                if (DressKit.Skins[k].Library != null && DressKit.Skins[k].Recolour > 0) Grey(px, DressKit.Skins[k].Recolour);
                // (a flipbook's first cell is at the top left; a picture's first row at the bottom)
                int cx = k % Across, cy = Down - 1 - k / Across;
                for (var y = 0; y < Side; y++) System.Array.Copy(px, y * Side, sheet, (cy * Side + y) * Side * Across + cx * Side, Side);
            }
            var all = new Texture2D(Side * Across, Side * Down, TextureFormat.RGBA32, false);
            all.SetPixels32(sheet); all.Apply();
            File.WriteAllBytes(path, all.EncodeToPNG()); Object.DestroyImmediate(all);
            File.WriteAllText(kept, mark);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }

        /// <summary>A picture at the sheet's size, averaged (in the light's own scale) or stretched.</summary>
        private static Color32[] Fit(Color32[] px, int w, int h)
        {
            if (w == Side && h == Side) return px;
            var to = new Color32[Side * Side];
            var lin = new float[256]; for (var k = 0; k < 256; k++) lin[k] = Mathf.GammaToLinearSpace(k / 255f);
            for (var y = 0; y < Side; y++)
                for (var x = 0; x < Side; x++)
                {
                    int x0 = x * w / Side, x1 = Mathf.Max(x0 + 1, (x + 1) * w / Side), y0 = y * h / Side, y1 = Mathf.Max(y0 + 1, (y + 1) * h / Side);
                    float r = 0, g = 0, b = 0, a = 0, n = 0;
                    for (var j = y0; j < y1; j++) for (var i = x0; i < x1; i++) { var c = px[j * w + i]; r += lin[c.r]; g += lin[c.g]; b += lin[c.b]; a += c.a; n++; }
                    to[y * Side + x] = new Color32(Byte(r / n), Byte(g / n), Byte(b / n), (byte)(a / n));
                }
            return to;
        }

        private static byte Byte(float linear) => (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.LinearToGammaSpace(Mathf.Clamp01(linear)) * 255f), 0, 255);

        /// <summary>Its light and dark kept, its colour taken out by so much, its mean brought to a middle grey (0.5 of the light):
        /// what is painted on it is then the colour seen.</summary>
        private static void Grey(Color32[] px, float share)
        {
            var lin = new float[256]; for (var k = 0; k < 256; k++) lin[k] = Mathf.GammaToLinearSpace(k / 255f);
            static float L(float r, float g, float b) => r * 0.2126f + g * 0.7152f + b * 0.0722f;
            double sum = 0; foreach (var c in px) sum += L(lin[c.r], lin[c.g], lin[c.b]);
            var up = 0.5f / Mathf.Max(0.01f, (float)(sum / px.Length));
            for (var k = 0; k < px.Length; k++)
            {
                float r = lin[px[k].r], g = lin[px[k].g], b = lin[px[k].b], l = L(r, g, b);
                // (a bright sheet's lights are kept from burning out)
                float One(float v) { var o = Mathf.Lerp(v, l, share) * up; return o > 0.7f ? 0.7f + (o - 0.7f) / (1f + (o - 0.7f) * 2.4f) : o; }
                px[k] = new Color32(Byte(One(r)), Byte(One(g)), Byte(One(b)), 255);
            }
        }
    }
}
