using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SecondFace.EditorTools
{
    /// <summary>
    /// Microsoft Rocketbox avatars (MIT, docs/PEOPLE_RESEARCH.md §7): the four under evaluation (Assets/ThirdParty/Rocketbox)
    /// and the game's people (Assets/SecondFace/People/Rocketbox, L3: each person's FBX with its head as photographed or
    /// opened, its body's clothes made neutral by the outfit bake, tools/unity/people/rb_outfit.py). Their FBX as a humanoid
    /// (3ds Max biped bones, Bip01), each vertex's height on the body written into its colour (red: 0 at the soles, 1 at
    /// the crown) for the Person shader's grime; their textures with the normal maps marked so and the dye masks linear
    /// (data, not colour). Scoped to those folders; Rocketbox's own postprocessor is project-wide and is not used.
    /// </summary>
    public sealed class RocketboxImportPostprocessor : AssetPostprocessor
    {
        public override uint GetVersion() => 7;   // 7: a collar goes with the neck (CollarWithTheNeck); 6: a body's slim is declared an input of its import even before it has one (and see BodySlim.ImportAll)

        private const string Dir = "Assets/ThirdParty/Rocketbox/";
        public const string People = "Assets/SecondFace/People/Rocketbox/";

        private bool Ours => assetPath.StartsWith(Dir) || assetPath.StartsWith(People);

        private void OnPreprocessModel()
        {
            if (!Ours) return;
            var imp = (ModelImporter)assetImporter;
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.importAnimation = false;
            imp.importBlendShapes = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            if (assetPath.StartsWith(People))
            {
                // (the FBX's own materials only name the slots: RocketboxPeopleBuild puts the people's in their place)
                imp.meshCompression = ModelImporterMeshCompression.Off;
                imp.isReadable = false;
            }
        }

        /// <summary>The game's people's clavicles hang from Bip01 Spine2, as every captured clip's do (UpperChest), not from Bip01 Neck
        /// as the 3ds Max biped has them: Unity writes the shoulders' muscles as their local turn under their transform's parent,
        /// so on the biped every captured turn of the neck turned the whole shoulder girdle with it (the melee strikes' arms 31-46
        /// deg off the capture, the rises' forearms through the torso; a 30 deg neck turn moved the hands 20-34 cm; relaunch 71's
        /// probes pr71a/pr71b, docs/MOTION_ROOT_CAUSE.md). Called before the avatar is built from the hierarchy; world transforms
        /// are kept, so the bind pose, the skin and the bone order are unchanged. The avatar's configuration (the .meta's
        /// humanDescription.skeleton) holds the clavicles' configured turn under Bip01 Spine2 to match (parentName Bip01 Spine2).</summary>
        private void OnPostprocessMeshHierarchy(GameObject root)
        {
            if (!assetPath.StartsWith(People)) return;
            var spine2 = Find(root.transform, "Bip01 Spine2");
            if (spine2 == null) return;
            foreach (var name in new[] { "Bip01 L Clavicle", "Bip01 R Clavicle" })
            {
                var c = Find(root.transform, name);
                if (c != null && c.parent != spine2) c.SetParent(spine2, true);
            }
        }

        private static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            for (var i = 0; i < t.childCount; i++) { var f = Find(t.GetChild(i), name); if (f != null) return f; }
            return null;
        }

        private void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith(People)) return;
            var meshes = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (meshes.Length == 0) return;
            // the slimmed sleeves, where a base has them (BodySlim, beside the FBX): first, so everything measured from the
            // body's mesh (its heights, the flank correctives, the skin points and the layers) is measured on them
            var slimBody = BodySlim.Body(root);
            var slim = BodySlim.PathFor(assetPath);
            // the slim is an input of the import whether it is there or not: declared only where there was one, a body imported
            // before it got its first (a Library saved from another branch) kept the shape it had without it (2026-12-27: fifteen
            // women's new boots built on their old shoes)
            context.DependsOnSourceAsset(slim);
            if (slimBody != null && System.IO.File.Exists(slim))
            {
                var (dp, dn) = BodySlim.ReadFor(assetPath, slimBody.sharedMesh.vertexCount);
                if (dp == null) Debug.LogWarning($"RocketboxImportPostprocessor: {slim} is not for {assetPath}'s body ({slimBody.sharedMesh.vertexCount} vertices)");
                else BodySlim.Apply(slimBody.sharedMesh, dp, dn);
                var off = BodySlim.Off(assetPath);
                if (off.Length > 0 && BodySlim.LeaveOut(slimBody, off) != off.Length) Debug.LogError($"RocketboxImportPostprocessor: {assetPath} has not all the parts its slim leaves out ({string.Join(", ", off)})");
            }
            CollarWithTheNeck(root);
            // each vertex's height on the body, along the mesh's tallest axis (the 3ds Max export stands the bind pose on
            // its own axes), 0 at the lowest vertex of all the person's meshes, 1 at the highest
            var lo = Vector3.positiveInfinity; var hi = Vector3.negativeInfinity;
            foreach (var r in meshes)
            {
                var b = r.sharedMesh.bounds;
                lo = Vector3.Min(lo, b.min); hi = Vector3.Max(hi, b.max);
            }
            var size = hi - lo;
            var axis = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
            foreach (var r in meshes)
            {
                var m = r.sharedMesh;
                var v = m.vertices;
                var c = new Color[v.Length];
                for (var i = 0; i < v.Length; i++)
                    c[i] = new Color(Mathf.Clamp01((v[i][axis] - lo[axis]) / Mathf.Max(size[axis], 1e-4f)), 0f, 0f, 1f);
                m.colors = c;
            }
            // the flank correctives, once measured (BodyCorrectives, beside the FBX): on the body's own mesh, the largest
            Mesh body = null;
            foreach (var r in meshes) if (r.sharedMesh != null && (body == null || r.sharedMesh.vertexCount > body.vertexCount)) body = r.sharedMesh;
            var flank = BodyCorrectives.PathFor(assetPath);
            if (body == null || !System.IO.File.Exists(flank)) return;
            context.DependsOnSourceAsset(flank);
            var (fl, fr) = BodyCorrectives.ReadFor(assetPath, body.vertexCount);
            if (fl == null) { Debug.LogWarning($"RocketboxImportPostprocessor: {flank} is not for {assetPath}'s body ({body.vertexCount} vertices)"); return; }
            if (body.GetBlendShapeIndex(BodyCorrectives.ShapeL) < 0) body.AddBlendShapeFrame(BodyCorrectives.ShapeL, 100f, fl, null, null);
            if (body.GetBlendShapeIndex(BodyCorrectives.ShapeR) < 0) body.AddBlendShapeFrame(BodyCorrectives.ShapeR, 100f, fr, null, null);
        }

        /// <summary>A collar goes with the neck. The library's collars hang on the chest and the shoulders alone (a neck's share of 0 to
        /// .3 where the skin inside them has .4 to 1), so with the head held as people hold it in the game (the neck about 20 deg back) the
        /// nape came out through every shirt's collar, and a scarf's strip stood in the gap (2026-12-31; a scarf cut as a bib had lain over it).
        /// The cloth within a centimetre of the neck's skin takes that skin's bone weights, none does beyond three; whole from the neck's
        /// axis back, nothing five centimetres ahead of it, where a collar's points lie on the chest. Never less of the neck than it had.
        /// Points of one place (a seam) are one. Tried first by tools/unity/people/clothes/collar_trial.py.</summary>
        private void CollarWithTheNeck(GameObject root)
        {
            const float near = 0.010f, far = 0.030f, ahead = 0.05f;
            SkinnedMeshRenderer smr = null;
            foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.sharedMesh != null && (smr == null || r.sharedMesh.vertexCount > smr.sharedMesh.vertexCount)) smr = r;
            var neck = Find(root.transform, "Bip01 Neck"); var head = Find(root.transform, "Bip01 Head");
            if (smr == null || neck == null || head == null) return;
            var sub = -1; string dyePath = null;
            var mats = smr.sharedMaterials;
            for (var i = 0; i < mats.Length && sub < 0; i++)
                if (mats[i] != null && mats[i].name.ToLowerInvariant().EndsWith("_body")) { sub = i; dyePath = assetPath.Substring(0, assetPath.LastIndexOf('/') + 1) + mats[i].name + "_dye.png"; }
            if (sub < 0) return;
            context.DependsOnSourceAsset(dyePath);
            if (!System.IO.File.Exists(dyePath)) return;
            var dye = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            var mesh = smr.sharedMesh; var pos = mesh.vertices; var uv = mesh.uv; var bw = mesh.boneWeights;
            if (uv.Length != pos.Length || bw.Length != pos.Length || !dye.LoadImage(System.IO.File.ReadAllBytes(dyePath))) { Object.DestroyImmediate(dye); return; }
            var isNeck = new bool[smr.bones.Length];
            for (var i = 0; i < isNeck.Length; i++) isNeck[i] = smr.bones[i] == neck || smr.bones[i] == head;
            float OfNeck(BoneWeight w) => (isNeck[w.boneIndex0] ? w.weight0 : 0f) + (isNeck[w.boneIndex1] ? w.weight1 : 0f) + (isNeck[w.boneIndex2] ? w.weight2 : 0f) + (isNeck[w.boneIndex3] ? w.weight3 : 0f);
            var n = root.transform.InverseTransformPoint(neck.position); var h = root.transform.InverseTransformPoint(head.position);
            // the places round the neck: cloth where any of a place's points is dyed, else skin (never the hair's or the lashes')
            var places = new Dictionary<(int, int, int), (Vector3 At, List<int> Points, bool Cloth)>();
            for (var m = 0; m < mesh.subMeshCount && m < mats.Length; m++)
            {
                var name = mats[m] != null ? mats[m].name.ToLowerInvariant() : "";
                if (name.Contains("opacity") || name.Contains("hair") || name.Contains("lash") || name.Contains("eye")) continue;
                foreach (var i in new HashSet<int>(mesh.GetTriangles(m)))
                {
                    var p = root.transform.InverseTransformPoint(smr.transform.TransformPoint(pos[i]));
                    if (p.y < n.y - 0.09f || p.y > h.y + 0.02f || Mathf.Abs(p.x) > 0.12f) continue;
                    var c = m == sub ? dye.GetPixelBilinear(uv[i].x, uv[i].y) : Color.clear;
                    var key = (Mathf.RoundToInt(p.x * 1e4f), Mathf.RoundToInt(p.y * 1e4f), Mathf.RoundToInt(p.z * 1e4f));
                    if (!places.TryGetValue(key, out var at)) at = (p, new List<int>(), false);
                    at.Points.Add(i); at.Cloth |= c.r + c.g + c.b >= 0.15f;
                    places[key] = at;
                }
            }
            Object.DestroyImmediate(dye);
            var skin = new List<(Vector3 At, BoneWeight W)>();
            foreach (var at in places.Values) if (!at.Cloth) skin.Add((at.At, bw[at.Points[0]]));
            var changed = 0; var cloth = 0;
            if (skin.Count > 0)
                foreach (var at in places.Values)
                {
                    if (!at.Cloth) continue;
                    cloth++;
                    var close = new List<(float D, BoneWeight W)>();
                    foreach (var s in skin) { var d = Vector3.Distance(s.At, at.At); if (d < far + 0.02f) close.Add((d, s.W)); }
                    if (close.Count == 0) continue;
                    close.Sort((a, b) => a.D.CompareTo(b.D));
                    var share = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((far - close[0].D) / (far - near))) * Mathf.Clamp01((n.z + ahead - at.At.z) / ahead);
                    if (share <= 0f) continue;
                    var sum = new Dictionary<int, float>(); var total = 0f;
                    void Add(BoneWeight w, float by)
                    {
                        void One(int b, float x) { if (x > 0f) sum[b] = (sum.TryGetValue(b, out var was) ? was : 0f) + x * by; }
                        One(w.boneIndex0, w.weight0); One(w.boneIndex1, w.weight1); One(w.boneIndex2, w.weight2); One(w.boneIndex3, w.weight3);
                    }
                    for (var k = 0; k < close.Count && k < 6; k++) total += 1f / ((close[k].D + 0.002f) * (close[k].D + 0.002f));
                    for (var k = 0; k < close.Count && k < 6; k++) Add(close[k].W, share / ((close[k].D + 0.002f) * (close[k].D + 0.002f)) / total);
                    var own = bw[at.Points[0]];
                    Add(own, 1f - share);
                    var top = new List<KeyValuePair<int, float>>(sum);
                    top.Sort((a, b) => b.Value != a.Value ? b.Value.CompareTo(a.Value) : a.Key.CompareTo(b.Key));
                    if (top.Count > 4) top.RemoveRange(4, top.Count - 4);
                    var all = 0f; foreach (var t in top) all += t.Value;
                    var to = new BoneWeight { boneIndex0 = top[0].Key, weight0 = top[0].Value / all };
                    if (top.Count > 1) { to.boneIndex1 = top[1].Key; to.weight1 = top[1].Value / all; }
                    if (top.Count > 2) { to.boneIndex2 = top[2].Key; to.weight2 = top[2].Value / all; }
                    if (top.Count > 3) { to.boneIndex3 = top[3].Key; to.weight3 = top[3].Value / all; }
                    if (OfNeck(to) <= OfNeck(own) + 0.01f) continue;
                    foreach (var i in at.Points) bw[i] = to;
                    changed++;
                }
            if (changed > 0) mesh.boneWeights = bw;
            Debug.Log($"CollarWithTheNeck: {System.IO.Path.GetFileNameWithoutExtension(assetPath)} {changed} of {cloth} places of cloth, {skin.Count} of skin");
        }

        private void OnPreprocessTexture()
        {
            if (!Ours) return;
            var imp = (TextureImporter)assetImporter;
            var low = assetPath.ToLowerInvariant();
            if (low.Contains("normal"))
            {
                imp.textureType = TextureImporterType.NormalMap;
                imp.convertToNormalmap = false;
            }
            imp.maxTextureSize = assetPath.StartsWith(People) ? 1024 : 2048;
            if (low.EndsWith("_dye.png"))
            {
                imp.sRGBTexture = false;
                imp.alphaIsTransparency = false;
                imp.alphaSource = TextureImporterAlphaSource.FromInput;
            }
            if (low.Contains("opacity") || low.EndsWith("_hair_color.png")) imp.alphaIsTransparency = true;
        }
    }
}
