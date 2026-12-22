using System;
using System.Collections.Generic;
using SecondFace.Core.World;
using SecondFace.Game.World;
using UnityEditor;
using UnityEngine;

namespace SecondFace.EditorTools
{
    public static partial class PlaceBuilder
    {
        /// <summary>How a library surface lies as a floor (Shaders/Ground.shader): its slabs, how far its own pattern shows,
        /// what ninety years did to it. The brightness brings the darkest scans (concrete reflects 9 % in the library, sheet
        /// steel 3 %) to what the thing reflects outdoors.</summary>
        private readonly struct Use
        {
            public readonly float Slab, Joint, Lift, Calm, Turn, Cracks, Stains, Patches, Weeds, Path, Dust, Grey, Hollow;
            public Use(float slab, float joint, float lift, float calm, float turn, float cracks, float stains, float patches, float weeds, float path, float dust, float grey = 0f, float hollow = 0.35f)
            {
                Slab = slab; Joint = joint; Lift = lift; Calm = calm; Turn = turn; Cracks = cracks; Stains = stains; Patches = patches; Weeds = weeds; Path = path; Dust = dust; Grey = grey; Hollow = hollow;
            }
        }

        private static readonly Dictionary<string, Use> Uses = new()
        {
            //                       slab  joint  lift  calm  turn  cracks stains patches weeds  path  dust  grey
            ["concrete"] = new(3.2f, 0.05f, 2.6f, 0.0f, 1.0f, 0.85f, 0.3f, 0.34f, 0.7f, 0.35f, 0.8f),
            ["concrete_wall"] = new(3.2f, 0.05f, 1.6f, 0.0f, 1.0f, 0.85f, 0.3f, 0.34f, 0.7f, 0.35f, 0.8f),
            ["tiles"] = new(0f, 0f, 1.6f, 0f, 0f, 0.55f, 0.3f, 0.32f, 0.3f, 0.2f, 0.7f),
            ["asphalt"] = new(0f, 0f, 1.35f, 0.25f, 1.0f, 0.8f, 0.3f, 0.4f, 0.6f, 0.35f, 0.65f),
            ["metal_plate"] = new(2.4f, 0.03f, 3.2f, 0.15f, 0f, 0f, 0.35f, 0.3f, 0f, 0.2f, 0.55f, 0.7f),
            ["grate"] = new(0f, 0f, 0.85f, 0.35f, 0f, 0f, 0.5f, 0.3f, 0f, 0f, 0.3f, 0.35f),
            ["planks"] = new(0f, 0f, 2.6f, 0f, 0f, 0f, 0.45f, 0.35f, 0.2f, 0.3f, 0.4f, 0.2f),
            ["wood_floor"] = new(0f, 0f, 0.95f, 0.1f, 0f, 0f, 0.45f, 0.35f, 0f, 0.4f, 0.5f, 0.62f),
            ["gravel"] = new(0f, 0f, 2.3f, 0f, 1.0f, 0f, 0.3f, 0.4f, 0.4f, 0.9f, 0f, hollow: 0.8f),
            ["mud"] = new(0f, 0f, 1.7f, 0f, 1.0f, 0f, 0.3f, 0.4f, 0.4f, 0.9f, 0f, hollow: 0.6f),
            // (a watered lawn, of the wild grass's scan)
            ["lawn"] = new(0f, 0f, 1.7f, 0f, 1.0f, 0f, 0.1f, 0.3f, 0f, 0.5f, 0f, hollow: 0.35f),
        };
        private static readonly Use Natural = new(0f, 0f, 1f, 0f, 1f, 0.12f, 0.25f, 0.35f, 0.5f, 0.85f, 0f, hollow: 0.85f);

        /// <summary>A ground surface's material on SecondFace/Ground from the library key and how much of it is gone;
        /// <paramref name="raise"/> 0 for a floor laid in its place, indoors and in a cell: it writes its depth (the sky is drawn
        /// wherever none is, and was, over every open floor of a district in a cell); outside it is lifted over the terrain.
        /// <paramref name="sky"/>: seen in the light of the hour (a tower's top, a roof, a room with its roof off), not in a shelter's or a mine's.</summary>
        private static Material Surface(string key, float decay, float raise = 1f, bool sky = false)
        {
            var shader = Shader.Find("SecondFace/Ground");
            var lib = TextureLibrary.Load();
            var scan = key == "lawn" ? "grass" : key;
            if (shader == null || !lib.TryGetValue(scan, out var e)) { Debug.LogWarning($"PlaceBuilder: no ground surface {key}"); return null; }
            // (its own by what is gone: one material for all was as the last place built left it)
            var pale = (raise > 0f || sky) && key is "concrete" or "concrete_wall" or "tiles";
            var path = $"{TerrainLayerLibrary.Dir}/Ground_{key}_{Mathf.RoundToInt(decay * 100)}{(raise > 0f ? "" : pale ? "_up" : "_in")}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            if (m.shader != shader) m.shader = shader;
            var u = Uses.TryGetValue(key, out var use) ? use : Natural;
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TextureLibrary.MapPath(scan, "d")));
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TextureLibrary.MapPath(scan, "n")));
            m.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TextureLibrary.MapPath(scan, "mask")));
            m.SetTexture("_NoiseMap", DressTextures.Own("ground"));
            m.SetFloat("_Tile", e.Metres);
            m.SetFloat("_Decay", decay); m.SetFloat("_Raise", raise);
            m.SetFloat("_Laid", raise > 0f ? 0f : 1f);
            foreach (var pass in new[] { "DepthOnly", "DepthNormals" }) m.SetShaderPassEnabled(pass, raise <= 0f);
            m.SetColor("_Mean", DressTextures.Mean(scan));
            // (under the sun and a phone's contrast the pale laid floors went to a bluish white, like snow, with everything on them lost in it: out
            // there they are a quarter darker and a little warm; under a roof they need all they give back)
            // (the scan of grass is more mustard than green)
            m.SetColor("_Tint", pale ? new Color(1.04f, 1f, 0.92f) : key == "lawn" ? new Color(0.62f, 0.87f, 1f) : key == "grass" ? new Color(0.87f, 1f, 1.1f) : Color.white);
            m.SetFloat("_Lift", u.Lift * (pale ? 0.74f : 1f)); m.SetFloat("_Calm", u.Calm); m.SetFloat("_Turn", u.Turn);
            m.SetFloat("_Slab", u.Slab); m.SetFloat("_Joint", u.Joint); m.SetFloat("_Cracks", u.Cracks);
            m.SetFloat("_Stains", u.Stains); m.SetFloat("_Patches", u.Patches); m.SetFloat("_Weeds", raise > 0f ? u.Weeds : 0f);
            // (no wind lays dust indoors as it does in a street)
            m.SetFloat("_Path", u.Path); m.SetFloat("_Dust", raise > 0f ? u.Dust : u.Dust * 0.4f); m.SetFloat("_Grey", u.Grey); m.SetFloat("_Hollow", u.Hollow);
            // (what runs out over other ground is drawn after it: paving, then earth, then stones, then what grows or drifts)
            m.renderQueue = raise > 0f ? shader.renderQueue + (Uses.TryGetValue(key, out _) && key is not ("gravel" or "mud" or "lawn") ? 0 : key is "gravel" or "rubble" or "coast" ? 2 : key is "sand" or "snow" or "forest" or "cracked" or "grass" or "lawn" ? 3 : 1) : -1;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>The fields of a paving: the same, broken along loose ground, with dirt along its joints (<see cref="GroundEdge"/>).</summary>
        private static Func<float, float, Color> Joined(Func<float, float, Color> fields, GroundEdge edge, string floor, bool cell) => (x, z) =>
        {
            var c = fields(x, z); c.g = Mathf.Min(c.g, 1f - edge.SeamAt(floor, x, z)); if (!cell) c.a = edge.PavedAt(floor, x, z);
            return c;
        };

        /// <summary>What the ground's vertices say (Shaders/Ground.shader: white says nothing): the foot of every wall and rock
        /// is grimy for two metres, the ways are worn (<see cref="PlaceDress.Worn"/>), and a damp place has its wet.</summary>
        private static Func<float, float, Color> Fields(PlacePlan plan, PlaceDress dress, float damp, Hasher rng)
        {
            return (x, z) =>
            {
                var near = 4f;
                foreach (var w in plan.Walls) near = Mathf.Min(near, Away(w, x, z));
                foreach (var m in plan.Masses)
                {
                    float ox = Mathf.Max(0f, Mathf.Max(m.X0 - x, x - m.X1)), oz = Mathf.Max(0f, Mathf.Max(m.Z0 - z, z - m.Z1));
                    near = Mathf.Min(near, ox * ox + oz * oz);
                }
                var grime = 1f - Mathf.Clamp01((Mathf.Sqrt(near) - 0.2f) / 1.8f);
                var wet = damp <= 0f ? 0f : Mathf.Clamp01(damp * (0.35f + 1.3f * rng.Noise(x / 9f + 17f, z / 9f - 5f)));
                return new Color(1f - dress.Worn(x, z), 1f - grime, 1f - wet, 1f);
            };
        }
    }

    /// <summary>The dressing's own textures (Textures/Dress, made by tools/unity/dress_textures.py): the ground's noise and the
    /// marks tile or clamp as they are used; ASTC on the phone.</summary>
    public sealed class DressTextures : AssetPostprocessor
    {
        public const string Dir = "Assets/SecondFace/Textures/Dress";

        /// <summary>Bump when the rules below change: Unity reimports affected assets only on a new version.</summary>
        public override uint GetVersion() => 2;

        /// <summary>One of them for a material. A material takes a texture that is not there without a word and draws the shader's
        /// stand-in: every ground was flat grey and every mark invisible in Unity's pictures until it was noticed (only the pictures whose
        /// metas were two lines long were lost, so they say all their import now). Never silent again: PlacesPlayTests looks too.</summary>
        public static Texture2D Own(string name)
        {
            var path = $"{Dir}/{name}.png"; var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (t != null) return t;
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            Debug.LogError($"PlaceBuilder: {path} did not load as a texture (it is {AssetDatabase.GetMainAssetTypeAtPath(path)?.Name ?? "nothing"}; the file {(System.IO.File.Exists(path) ? "is there" : "is missing")}); brought in again: {(t != null ? "it does now" : "still not")}");
            return t;
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Dir + "/")) return;
            var imp = (TextureImporter)assetImporter;
            var name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            imp.textureType = TextureImporterType.Default;
            imp.textureShape = TextureImporterShape.Texture2D;
            imp.sRGBTexture = name != "ground";
            imp.alphaIsTransparency = false;
            imp.wrapMode = name == "marks" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            imp.mipmapEnabled = true;
            imp.anisoLevel = 4;
            imp.maxTextureSize = 1024;
            var android = imp.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 1024;
            android.format = TextureImporterFormat.ASTC_6x6;
            imp.SetPlatformTextureSettings(android);
        }

        private static readonly Dictionary<string, Color> Means = new();

        /// <summary>A library surface's mean colour (sRGB), read from the file: the imported texture is not readable.</summary>
        public static Color Mean(string key)
        {
            if (Means.TryGetValue(key, out var c)) return c;
            var tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
            try
            {
                var path = TextureLibrary.MapPath(key, "d");
                if (!System.IO.File.Exists(path) || !tex.LoadImage(System.IO.File.ReadAllBytes(path))) return Means[key] = Color.grey;
                var px = tex.GetPixels32(); double r = 0, g = 0, b = 0; var n = 0;
                for (var k = 0; k < px.Length; k += 97) { var l = ((Color)px[k]).linear; r += l.r; g += l.g; b += l.b; n++; }
                return Means[key] = new Color((float)(r / n), (float)(g / n), (float)(b / n)).gamma;
            }
            finally { UnityEngine.Object.DestroyImmediate(tex); }
        }
    }
}
