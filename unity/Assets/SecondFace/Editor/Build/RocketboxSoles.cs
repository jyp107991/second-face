using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SecondFace.Game.People;
using UnityEditor;
using UnityEngine;

namespace SecondFace.EditorTools
{
    /// <summary>
    /// (T3, ruled 2026-12-20) Each person's foot vertices for <see cref="SoleSkin"/>, built beside their layers and skin points
    /// (<see cref="RocketboxLayers"/>): from the body's mesh in the editor, where it is readable (on the phone it is not), every vertex
    /// that the foot bone or a bone beneath it moves at all, within <see cref="SoleSkin.Reach"/> of that foot's lowest such vertex
    /// along the body's bind up (the head over the feet's midpoint, from the bind poses). Written to &lt;id&gt;_soles.bytes beside the
    /// person, with the mesh's identity (<see cref="SoleSkin.Identity"/>) and its model's source hash (the model file and its .meta as
    /// they are when built: <see cref="SoleSkin.SourceHash"/>), and set on the person's <see cref="SoleSkin"/>. No import setting
    /// changes: the meshes stay not readable.
    /// </summary>
    public static class RocketboxSoles
    {
        /// <summary>Builds the person's foot data from <paramref name="go"/> (the person as built, or its prefab's contents) and sets
        /// it on their SoleSkin (added if missing). False, with the reason logged, when the person has no humanoid body to read.</summary>
        public static bool Build(GameObject go, string dir, string id)
        {
            var anim = go.GetComponentInChildren<Animator>();
            var smr = go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh != null && !r.name.StartsWith("layer_")).OrderByDescending(r => r.sharedMesh.vertexCount).FirstOrDefault();
            if (anim == null || !anim.isHuman || smr == null) { Debug.LogWarning($"RocketboxSoles: {id}: no humanoid body"); return false; }
            var mesh = smr.sharedMesh; var bones = smr.bones;
            var pos = mesh.vertices; var bw = mesh.boneWeights; var bp = mesh.bindposes;
            if (pos.Length != mesh.vertexCount || bw.Length != mesh.vertexCount || bp.Length != bones.Length)
            {
                Debug.LogWarning($"RocketboxSoles: {id}: mesh {mesh.name} read short: vertices {pos.Length} weights {bw.Length} of {mesh.vertexCount}, bind poses {bp.Length} bones {bones.Length}");
                return false;
            }
            int Ix(HumanBodyBones h) { var t = anim.GetBoneTransform(h); return t == null ? -1 : Array.IndexOf(bones, t); }
            Vector3 BindPos(int i) => bp[i].inverse.GetColumn(3);
            int hd = Ix(HumanBodyBones.Head), fl = Ix(HumanBodyBones.LeftFoot), fr = Ix(HumanBodyBones.RightFoot);
            if (hd < 0) hd = Ix(HumanBodyBones.Neck);
            if (hd < 0 || fl < 0 || fr < 0) { Debug.LogWarning($"RocketboxSoles: {id}: head or feet not among the skin's bones ({hd} {fl} {fr})"); return false; }
            var up = (BindPos(hd) - 0.5f * (BindPos(fl) + BindPos(fr))).normalized;

            // each foot's vertices: any weight on the foot bone or one beneath it, within the reach of the foot's lowest along up
            var sub = new List<int>[2];
            for (var side = 0; side < 2; side++)
            {
                var foot = anim.GetBoneTransform(side == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                var inFoot = bones.Select(t => t != null && (t == foot || t.IsChildOf(foot))).ToArray();
                var mine = new bool[pos.Length]; var sole = float.MaxValue;
                for (var v = 0; v < pos.Length; v++)
                {
                    var w = bw[v];
                    var s = (inFoot[w.boneIndex0] ? w.weight0 : 0f) + (inFoot[w.boneIndex1] ? w.weight1 : 0f) + (inFoot[w.boneIndex2] ? w.weight2 : 0f) + (inFoot[w.boneIndex3] ? w.weight3 : 0f);
                    if (s <= 0f) continue;
                    mine[v] = true; sole = Mathf.Min(sole, Vector3.Dot(pos[v], up));
                }
                sub[side] = new List<int>();
                for (var v = 0; v < pos.Length; v++) if (mine[v] && Vector3.Dot(pos[v], up) - sole <= SoleSkin.Reach) sub[side].Add(v);
                if (sub[side].Count == 0) { Debug.LogWarning($"RocketboxSoles: {id}: no vertex on the {(side == 0 ? "left" : "right")} foot"); return false; }
            }
            // the bones they use (by weight), in index order
            var used = new SortedSet<int>();
            foreach (var l in sub)
                foreach (var v in l)
                {
                    var w = bw[v];
                    if (w.weight0 > 0f) used.Add(w.boneIndex0); if (w.weight1 > 0f) used.Add(w.boneIndex1);
                    if (w.weight2 > 0f) used.Add(w.boneIndex2); if (w.weight3 > 0f) used.Add(w.boneIndex3);
                }
            var slots = used.ToList();
            if (slots.Count > 255) { Debug.LogWarning($"RocketboxSoles: {id}: {slots.Count} bones"); return false; }
            byte Slot(int bone, float weight) => weight > 0f ? (byte)slots.IndexOf(bone) : (byte)0;
            // the model the mesh is imported from, as files (SoleSkinTests recomputes the hash in play mode, where the mesh is not readable)
            var model = AssetDatabase.GetAssetPath(mesh);
            if (string.IsNullOrEmpty(model) || !File.Exists(model) || !File.Exists(model + ".meta")) { Debug.LogWarning($"RocketboxSoles: {id}: mesh {mesh.name} has no model file ({model})"); return false; }
            var source = SoleSkin.SourceHash(File.ReadAllBytes(model), File.ReadAllBytes(model + ".meta"));

            using var ms = new MemoryStream();
            using (var wr = new BinaryWriter(ms))
            {
                wr.Write("RSS1"); wr.Write(SoleSkin.Version);
                wr.Write(mesh.name); wr.Write(mesh.vertexCount); wr.Write(mesh.blendShapeCount); wr.Write(bones.Length);
                wr.Write(SoleSkin.Identity(mesh, bones)); wr.Write(source); wr.Write(SoleSkin.Reach);
                wr.Write(slots.Count);
                foreach (var b in slots) { wr.Write(b); wr.Write(bones[b].name); for (var e = 0; e < 16; e++) wr.Write(bp[b][e]); }
                foreach (var l in sub)
                {
                    wr.Write(l.Count);
                    foreach (var v in l)
                    {
                        var w = bw[v]; var p = pos[v];
                        wr.Write(v); wr.Write(p.x); wr.Write(p.y); wr.Write(p.z);
                        wr.Write(Slot(w.boneIndex0, w.weight0)); wr.Write(Slot(w.boneIndex1, w.weight1)); wr.Write(Slot(w.boneIndex2, w.weight2)); wr.Write(Slot(w.boneIndex3, w.weight3));
                        wr.Write(w.weight0); wr.Write(w.weight1); wr.Write(w.weight2); wr.Write(w.weight3);
                    }
                }
            }
            var outPath = $"{dir}/{id}_soles.bytes";
            File.WriteAllBytes(outPath, ms.ToArray());
            AssetDatabase.ImportAsset(outPath);
            var skin = go.GetComponent<SoleSkin>() ?? go.AddComponent<SoleSkin>();
            skin.Data = AssetDatabase.LoadAssetAtPath<TextAsset>(outPath);
            skin.Body = smr;
            skin.Built = SoleSkin.Version;
            Debug.Log($"RocketboxSoles: {id}: mesh {mesh.name}, feet L {sub[0].Count} R {sub[1].Count} vertices, {slots.Count} bones ({string.Join(" ", slots.Select(b => bones[b].name))}), {ms.ToArray().Length} bytes");
            return true;
        }
    }
}
