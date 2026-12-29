using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using SecondFace.Core.Npc;
using UnityEngine;

namespace SecondFace.Game.People
{
    /// <summary>
    /// A Rocketbox person's layers (the wardrobe rule; owner 2026-11-06: "how is this post apocalyptic/cyberpunk? they look
    /// like they are going for a stroll in california"): work trousers, boots, a gaiter, a jacket, a harness vest and its
    /// straps, a shoulder cape, a belt, arm wraps, shin guards, each cut from this person's own skin at build time (Editor
    /// RocketboxLayers: the body's surface offset outward by the cloth's thickness, hemmed, with the body's own bone weights,
    /// so it fits this body exactly and moves with it, never through it). Stored compact (<see cref="Data"/>); a layer's
    /// mesh is made the first time someone of this body wears it and shared by everyone of that body after. Worn as Core
    /// <see cref="RbLayers"/> chooses, dyed from the person's <see cref="RbDyes"/>, weathered by their grime and wear.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RbLayerSet : MonoBehaviour
    {
        public const int Version = 1;
        /// <summary>The flank correctives' shapes (Editor BodyCorrectives), on the body's mesh and the shells cut from it.</summary>
        public const string FlankL = "sf_flank_L", FlankR = "sf_flank_R";

        /// <summary>The shells (gzip): "RBL1", the bind poses, then per layer its id, fabric, dye slot, thickness, the
        /// heights it covers, and its vertices (position, normal, uv, four bone indices and weights) and triangles; after them
        /// (since 2026-12-27) "UND1" and what each layer hides (<see cref="Layer.Cover"/>, <see cref="Layer.From"/>).</summary>
        public TextAsset Data;
        /// <summary>The body's own legs are bare below the knee (shorts, a skirt): work trousers go on whatever the trade.</summary>
        public bool BareLegs;
        public bool BareArms;
        /// <summary>The cloths, by <see cref="Fabric"/> order.</summary>
        public Material[] Fabrics = new Material[0];
        public int Built = 0;

        public enum Fabric { Canvas, Twill, Knit, Leather, Webbing }
        /// <summary>Which of the person's colours a layer takes.</summary>
        public enum Dye { Top, Legs, Accent, Shell, Leather, Linen, Dark }

        public sealed class Layer
        {
            public string Id;
            public Fabric Cloth;
            public Dye Colour;
            public float Thickness, YMin, YMax;
            public Mesh Mesh;
            /// <summary>For each of the body's points how far off it the layer lies (fifths of a millimetre, 0 where it does not), and
            /// <see cref="Whole"/> where the layer has a copy of every triangle round it.</summary>
            public byte[] Cover;
            /// <summary>The body's point each of the layer's is a copy of (0xFFFF: none, a point of its cut border).</summary>
            public ushort[] From;
            /// <summary>The points of its cut border (<see cref="From"/>: none), each with the points of the layer it hangs on by a triangle.</summary>
            public Dictionary<int, int[]> Rim = new();
        }

        /// <summary>The bit of <see cref="Layer.Cover"/> that says the layer has a copy of all that is round the point.</summary>
        public const int Whole = 0x80;

        private static readonly Dictionary<TextAsset, Dictionary<string, Layer>> Cache = new();
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"), GrimeId = Shader.PropertyToID("_Grime"), WearId = Shader.PropertyToID("_Wear"),
            CoverMaskId = Shader.PropertyToID("_CoverMask"), CoverRowsId = Shader.PropertyToID("_CoverRows");

        /// <summary>What this body can wear (read once, shared).</summary>
        public IReadOnlyDictionary<string, Layer> Layers => Read(Data);

        public static Dictionary<string, Layer> Read(TextAsset data)
        {
            if (data == null) return new Dictionary<string, Layer>();
            if (Cache.TryGetValue(data, out var have)) return have;
            var layers = new Dictionary<string, Layer>();
            using (var gz = new GZipStream(new MemoryStream(data.bytes), CompressionMode.Decompress))
            using (var r = new BinaryReader(gz))
            {
                var magic = new string(r.ReadChars(4));
                if (magic != "RBL1" && magic != "RBL2") throw new InvalidDataException("not a layer set");
                var v2 = magic == "RBL2";   // the flank correctives of the skin each shell was cut from
                var nb = r.ReadInt32();
                var bind = new Matrix4x4[nb];
                for (var b = 0; b < nb; b++)
                {
                    var m = new Matrix4x4();
                    for (var k = 0; k < 16; k++) m[k] = r.ReadSingle();
                    bind[b] = m;
                }
                var nl = r.ReadInt32(); var order = new List<Layer>(); var corners = new List<int[]>();
                for (var l = 0; l < nl; l++)
                {
                    var layer = new Layer { Id = r.ReadString(), Cloth = (Fabric)r.ReadByte(), Colour = (Dye)r.ReadByte(), Thickness = r.ReadSingle(), YMin = r.ReadSingle(), YMax = r.ReadSingle() };
                    var nv = r.ReadInt32();
                    var pos = new Vector3[nv]; var nor = new Vector3[nv]; var uv = new Vector2[nv]; var bw = new BoneWeight[nv];
                    for (var i = 0; i < nv; i++)
                    {
                        pos[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        nor[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                        int b0 = r.ReadByte(), b1 = r.ReadByte(), b2 = r.ReadByte(), b3 = r.ReadByte();
                        int w0 = r.ReadByte(), w1 = r.ReadByte(), w2 = r.ReadByte(), w3 = r.ReadByte();
                        // (a share of the whole, whatever they come to: three that were rounded up came to 256 in 255, and such a point went
                        // with the scene's origin by the odd share: 7 cm off a jacket worn 17.5 m from it; 9 points in a hundred, 2026-12-26)
                        var sum = Mathf.Max(1, w0 + w1 + w2 + w3);
                        bw[i] = new BoneWeight
                        {
                            boneIndex0 = b0, boneIndex1 = b1, boneIndex2 = b2, boneIndex3 = b3,
                            weight0 = w0 / (float)sum, weight1 = w1 / (float)sum, weight2 = w2 / (float)sum, weight3 = w3 / (float)sum,
                        };
                    }
                    var nt = r.ReadInt32();
                    var tris = new int[nt];
                    for (var i = 0; i < nt; i++) tris[i] = r.ReadInt32();
                    var mesh = new Mesh { name = "layer_" + layer.Id };
                    if (nv > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    mesh.vertices = pos; mesh.normals = nor; mesh.uv = uv; mesh.boneWeights = bw; mesh.bindposes = bind;
                    mesh.triangles = tris;
                    if (v2 && r.ReadByte() != 0)
                    {
                        var dl = new Vector3[nv]; var dr = new Vector3[nv];
                        for (var i = 0; i < nv; i++)
                        {
                            var fs = r.ReadByte();
                            if (fs == 0) continue;
                            var d = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                            if (fs == 1) dl[i] = d; else dr[i] = d;
                        }
                        mesh.AddBlendShapeFrame(FlankL, 100f, dl, null, null);
                        mesh.AddBlendShapeFrame(FlankR, 100f, dr, null, null);
                    }
                    mesh.RecalculateTangents();
                    mesh.RecalculateBounds();
                    mesh.UploadMeshData(true);
                    layer.Mesh = mesh;
                    layers[layer.Id] = layer; order.Add(layer); corners.Add(tris);
                }
                var more = r.ReadBytes(4);
                if (more.Length == 4 && more[0] == 'U' && more[1] == 'N' && more[2] == 'D' && more[3] == '1')
                {
                    var n = r.ReadInt32();
                    foreach (var layer in order)
                    {
                        layer.Cover = r.ReadBytes(n); layer.From = new ushort[r.ReadInt32()];
                        for (var i = 0; i < layer.From.Length; i++) layer.From[i] = r.ReadUInt16();
                        layer.Rim = Rim(layer.From, corners[order.IndexOf(layer)]);
                    }
                }
            }
            Cache[data] = layers;
            return layers;
        }

        private static Dictionary<int, int[]> Rim(ushort[] from, int[] tris)
        {
            var on = new Dictionary<int, HashSet<int>>();
            for (var t = 0; t + 2 < tris.Length; t += 3)
                for (var a = 0; a < 3; a++)
                {
                    var k = tris[t + a]; if (from[k] != 0xFFFF) continue;
                    if (!on.TryGetValue(k, out var by)) on[k] = by = new HashSet<int>();
                    for (var b = 0; b < 3; b++) if (from[tris[t + b]] != 0xFFFF) by.Add(tris[t + b]);
                }
            return on.ToDictionary(x => x.Key, x => x.Value.ToArray());
        }

        private readonly Dictionary<string, SkinnedMeshRenderer> _worn = new();

        /// <summary>The body's own renderer (the layers share its bones).</summary>
        public SkinnedMeshRenderer Body()
        {
            SkinnedMeshRenderer best = null;
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (!r.name.StartsWith("layer_") && r.sharedMesh != null && (best == null || r.sharedMesh.vertexCount > best.sharedMesh.vertexCount)) best = r;
            return best;
        }

        /// <summary>Puts on these layers (and takes off any others), dyed and weathered for this person.</summary>
        public void Wear(IEnumerable<string> ids, RbDyes d)
        {
            var want = new HashSet<string>(ids ?? Array.Empty<string>());
            if (BareLegs && want.Count > 0) want.Add("cargo");
            var all = Layers;
            var body = Body();
            if (body == null) return;
            foreach (var (id, r) in _worn) if (r != null) r.gameObject.SetActive(want.Contains(id));
            var mpb = new MaterialPropertyBlock();
            foreach (var id in want)
            {
                if (!all.TryGetValue(id, out var layer)) continue;
                if (!_worn.TryGetValue(id, out var r) || r == null)
                {
                    var go = new GameObject("layer_" + id);
                    go.transform.SetParent(body.transform.parent, false);
                    go.transform.localPosition = body.transform.localPosition; go.transform.localRotation = body.transform.localRotation; go.transform.localScale = body.transform.localScale;
                    r = go.AddComponent<SkinnedMeshRenderer>();
                    r.sharedMesh = layer.Mesh;
                    r.bones = body.bones;
                    r.rootBone = body.rootBone;
                    r.localBounds = body.localBounds;
                    r.updateWhenOffscreen = false;
                    r.skinnedMotionVectors = false;
                    var f = (int)layer.Cloth;
                    if (f < Fabrics.Length) r.sharedMaterial = Fabrics[f];
                    _worn[id] = r;
                }
                r.gameObject.SetActive(true);
                r.GetPropertyBlock(mpb);
                mpb.SetColor(BaseColorId, RbDress.Colour(Colour(layer.Colour, d)));
                mpb.SetFloat(GrimeId, Mathf.Clamp01((float)d.Grime + 0.15f));
                mpb.SetFloat(WearId, Mathf.Clamp01((float)d.Wear * 0.7f));
                r.SetPropertyBlock(mpb);
            }
            Cover(body, want, all);
            // the arms keep clear of what is worn over the torso as of the torso itself
            var profile = GetComponentInChildren<TorsoProfile>();
            if (profile != null && profile.Bins > 0)
            {
                var gx = new float[profile.Bins];
                var hips = GetComponentInChildren<Animator>()?.GetBoneTransform(HumanBodyBones.Hips);
                var baseY = hips != null ? transform.InverseTransformPoint(hips.position).y : 1f;
                foreach (var id in want)
                {
                    if (!all.TryGetValue(id, out var layer)) continue;
                    for (var k = 0; k < profile.Bins; k++)
                    {
                        var y = baseY + profile.Bottom + k * profile.Step;
                        if (y >= layer.YMin && y <= layer.YMax) gx[k] = Mathf.Max(gx[k], layer.Thickness);
                    }
                }
                profile.Wearing(new[] { (gx, gx) });
            }
            // and of each layer where it lies over the skin
            var skin = GetComponentInChildren<BodySkin>();
            if (skin != null)
            {
                var thick = new Dictionary<string, float>();
                foreach (var id in want) if (all.TryGetValue(id, out var layer)) thick[id] = layer.Thickness;
                skin.Wear(thick);
            }
        }

        private readonly List<Texture2D> _covers = new();

        /// <summary>What is worn over what, from the body out. One order for the whole of a garment: by how far each lies off the body at
        /// the point, harness and scarf changed places at the trunk's sides, where the harness is thinned and the scarf is not, and along the
        /// line where they did both were hidden and the ground showed through (V187, 2026-12-28).</summary>
        private static readonly string[] Worn = { "wraps", "cargo", "gaiter", "bomber", "vest", "belt", "boots", "shins", "straps", "cape" };
        private static bool Over(string outer, string inner) => System.Array.IndexOf(Worn, outer) > System.Array.IndexOf(Worn, inner);

        /// <summary>What is worn hides what lies under it: a layer is a copy of the body's own triangles a centimetre further out, so where
        /// it has all of them the body's are not drawn, nor those of what is worn under it. Drawn, they came through it wherever cloth is laid double
        /// (a lapel, a pocket's flap, a collar: its edge turns the copy aside): more than 5 cm2 through the vest on 24 of the 79 bodies,
        /// through the jacket on 33, the cape on 45 (V94, 2026-12-27).</summary>
        private void Cover(SkinnedMeshRenderer body, HashSet<string> want, IReadOnlyDictionary<string, Layer> all)
        {
            Bare();
            var n = body.sharedMesh.vertexCount;
            var on = RbLayers.All.Where(want.Contains).Select(id => all.TryGetValue(id, out var l) ? l : null).Where(l => l?.Cover != null && l.Cover.Length == n).ToList();
            var hidden = new bool[n];
            foreach (var l in on) for (var i = 0; i < n; i++) if (l.Cover[i] >= Whole) hidden[i] = true;
            var (mask, rows) = Mask(hidden); var mpb = new MaterialPropertyBlock(); var mats = body.sharedMaterials;
            for (var i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null || !mats[i].HasProperty(CoverRowsId)) continue;
                body.GetPropertyBlock(mpb, i); if (mpb.isEmpty) body.GetPropertyBlock(mpb);
                mpb.SetTexture(CoverMaskId, mask);
                mpb.SetFloat(CoverRowsId, rows); body.SetPropertyBlock(mpb, i);
            }
            for (var a = 0; a < on.Count; a++)
            {
                if (!_worn.TryGetValue(on[a].Id, out var r) || r == null) continue;
                var own = new bool[on[a].From.Length];
                for (var k = 0; k < own.Length; k++)
                {
                    var i = on[a].From[k]; if (i >= n) continue;
                    for (var b = 0; b < on.Count && !own[k]; b++) { var c = on[b].Cover[i]; own[k] = b != a && c >= Whole && Over(on[b].Id, on[a].Id); }
                }
                // a garment's cut edge under another goes with the points it hangs on: left standing, a scarf's edge showed along both shoulders through the jacket (2026-12-29)
                foreach (var (k, by) in on[a].Rim) own[k] = by.Length > 0 && by.All(j => own[j]);
                (mask, rows) = Mask(own); r.GetPropertyBlock(mpb);
                mpb.SetTexture(CoverMaskId, mask);
                mpb.SetFloat(CoverRowsId, rows); r.SetPropertyBlock(mpb);
            }
        }

        /// <summary>A mesh's hidden points as a texture 128 wide, by their number (black and no rows: none is hidden; never the clothes' before, which would hide the whole person where it hid their first point).</summary>
        private (Texture2D, int) Mask(bool[] hidden)
        {
            if (!hidden.Contains(true)) return (Texture2D.blackTexture, 0);
            var rows = (hidden.Length + 127) / 128; var px = new byte[rows * 128];
            for (var i = 0; i < hidden.Length; i++) if (hidden[i]) px[i] = 255;
            var t = new Texture2D(128, rows, TextureFormat.R8, false, true) { name = "covered", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            t.SetPixelData(px, 0); t.Apply(false, true); _covers.Add(t);
            return (t, rows);
        }

        private void Bare()
        {
            foreach (var t in _covers) if (t != null) { if (Application.isPlaying) Destroy(t); else DestroyImmediate(t); }
            _covers.Clear();
        }

        private void OnDestroy() => Bare();

        private static int Colour(Dye slot, RbDyes d) => slot switch
        {
            Dye.Top => d.Top,
            Dye.Legs => d.Legs,
            Dye.Accent => d.Accent,
            Dye.Shell => d.Shell != 0 ? d.Shell : d.Accent,
            Dye.Leather => d.Leather != 0 ? d.Leather : 0x3b2a1e,
            Dye.Linen => 0xb5a98e,
            _ => 0x262321,
        };
    }
}
