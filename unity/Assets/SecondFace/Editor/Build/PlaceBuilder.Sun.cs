using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.World;
using SecondFace.Game.World;
using Unity.AI.Navigation;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace SecondFace.EditorTools
{
    /// <summary>
    /// What the sun sees of a map: everything that stands fast in it (walls, the city's and the regions' pieces, doors, shutters, fences,
    /// props) gathered into one mesh of corners for each cell of 24 m (Core <see cref="SunMesh"/>), which throws the shadow of all of
    /// it in one draw; the things themselves throw none. Drawn as they were, each threw its shadow once for each material it has, and
    /// that was half of a view's draws. A building's roof has its own, kept under the roof, and is lifted with it (Game PlaceInteriors).
    /// Left to throw their own: what has holes in it (leaves, nets: the shape is in the picture), what comes and goes or moves (a gate the
    /// story opens), and a great mesh of one material (a cliff), which was one draw already.
    /// </summary>
    public static partial class PlaceBuilder
    {
        /// <summary>A mesh of one material over so many triangles throws its own shadow; a scan is taken at its first level under so many
        /// (it is a crate or a can, some 20 texels wide in the shadows).</summary>
        private const int SunOwn = 3000, SunLevel = 120;
        /// <summary>Flat kit pieces, there by the thousand: their box is their shadow.</summary>
        private static readonly HashSet<string> Flat = new() { "plank_door", "shutter" };

        private static void Sun(Transform parent, string meshDir, string prefix, HashSet<string> stored)
        {
            var shade = (_dress ??= DressMaterials()).Shade;
            var roofs = new HashSet<Transform>(parent.GetComponentsInChildren<PlaceBuilding>(true).Select(b => b.Roof).Where(r => r != null));
            var all = new SunMesh(); var lifted = new Dictionary<Transform, SunMesh>(); var own = 0; var given = 0;
            foreach (var r in parent.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.shadowCastingMode is ShadowCastingMode.Off or ShadowCastingMode.ShadowsOnly || !r.TryGetComponent<MeshFilter>(out var f) || f.sharedMesh == null) continue;
                // (a kit's levels are other renderers beside it: the last throws the shadow of all of them)
                var group = r.GetComponentInParent<LODGroup>(true);
                if (Moves(r.transform, parent) || Holed(r) || group != null && group.GetComponentsInChildren<Renderer>(true).Any(Holed)) { own++; continue; }
                if (group != null && group.GetLODs() is { Length: > 1 } levels && !levels[^1].renderers.Contains(r)) { r.shadowCastingMode = ShadowCastingMode.Off; continue; }
                Transform roof = null; for (var t = r.transform; t != null && t != parent; t = t.parent) if (roofs.Contains(t)) { roof = t; break; }
                var to = all; if (roof != null && !lifted.TryGetValue(roof, out to)) lifted[roof] = to = new SunMesh();
                if (!Gather(to, parent, r, f.sharedMesh)) { own++; continue; }
                r.shadowCastingMode = ShadowCastingMode.Off; given++;
            }
            var at = Child(parent, "sun");
            at.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            long bytes = 0; int faces = 0, meshes = 0;
            void Cast(Transform under, string name, SunMesh.Part p)
            {
                var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt16 };
                var v = new Vector3[p.V.Length / 3]; for (var k = 0; k < v.Length; k++) v[k] = new Vector3(p.V[k * 3], p.V[k * 3 + 1], p.V[k * 3 + 2]);
                mesh.SetVertices(v); mesh.SetTriangles(p.I, 0); mesh.RecalculateBounds();
                var go = Child(under, name).gameObject;
                go.transform.SetPositionAndRotation(parent.position, parent.rotation);
                var kept = Store($"{meshDir}/{prefix}{name}.asset", mesh, stored);
                // (only the graphics card reads it)
                var its = new SerializedObject(kept); its.FindProperty("m_IsReadable").boolValue = false; its.ApplyModifiedPropertiesWithoutUndo();
                go.AddComponent<MeshFilter>().sharedMesh = kept;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = shade; mr.shadowCastingMode = ShadowCastingMode.ShadowsOnly; mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off; mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                bytes += p.V.Length * 4 + p.I.Length * 2; faces += p.I.Length / 3; meshes++;
            }
            var n = 0;
            foreach (var p in all.Cells()) Cast(at, $"sun_{p.X}_{p.Z}_{n++}", p);
            foreach (var (roof, sun) in lifted)
            {
                var under = Child(roof, "sun");
                under.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                foreach (var p in roof.GetComponentInParent<PlaceBuilding>(true) is { Underground: true } ? sun.Cells() : sun.Whole()) Cast(under, $"sun_roof_{n++}", p);
            }
            _sun.Bytes += bytes; _sun.Triangles += faces; _sun.Meshes += meshes;
            Debug.Log($"PlaceBuilder: {_name}{(prefix == "" ? "" : "/" + prefix.TrimEnd('_'))}: the sun sees {given} fixed things as {meshes} meshes, {faces} triangles, {bytes / 1024} KB; {own} throw their own shadow");
        }

        /// <summary>What the place being built has given the sun so far.</summary>
        private static (long Bytes, int Triangles, int Meshes) _sun;
        private static string _name;

        /// <summary>It may not be where it is later: the story's gates, and whatever has a body or a motion of its own.</summary>
        private static bool Moves(Transform t, Transform parent)
        {
            for (; t != null && t != parent; t = t.parent)
                if (t.TryGetComponent<PlaceGate>(out _) || t.TryGetComponent<NavMeshObstacle>(out _) || t.TryGetComponent<Rigidbody>(out _) || t.TryGetComponent<Animator>(out _) || t.TryGetComponent<Animation>(out _)) return true;
            return false;
        }

        /// <summary>Its shape is in its picture (leaves, nets), or it is seen through.</summary>
        private static bool Holed(Renderer r) => r.sharedMaterials.Any(m => m != null && (m.renderQueue >= (int)RenderQueue.AlphaTest || m.IsKeywordEnabled("_ALPHATEST_ON")));

        /// <summary>A thing's faces given to the sun's mesh, in the map's own space; false when it is to throw its own shadow.</summary>
        private static bool Gather(SunMesh sun, Transform parent, MeshRenderer r, Mesh mesh)
        {
            using var read = MeshUtility.AcquireReadOnlyMeshData(mesh); var data = read[0];
            int Count(int s, int level) => data.lodCount > 1 ? (int)data.GetLod(s, level).indexCount : data.GetSubMesh(s).indexCount;
            int Faces(int level) { var c = 0; for (var s = 0; s < data.subMeshCount; s++) if (data.GetSubMesh(s).topology == MeshTopology.Triangles) c += Count(s, level) / 3; return c; }
            var at = 0; while (at + 1 < data.lodCount && Faces(at) > SunLevel) at++;
            if (r.sharedMaterials.Length <= 1 && Faces(at) > SunOwn && !_parts.Contains(r)) return false;
            var to = parent.worldToLocalMatrix * r.transform.localToWorldMatrix;
            if (Flat.Contains(System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(mesh))))
            {
                var b = mesh.bounds; var c = new int[8];
                for (var q = 0; q < 8; q++) { var p = to.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((q & 1) * 2 - 1, (q & 2) - 1, (q >> 2) * 2 - 1))); c[q] = sun.Corner(p.x, p.y, p.z); }
                foreach (var (i, j, k, l) in new[] { (0, 2, 3, 1), (5, 7, 6, 4), (4, 6, 2, 0), (1, 3, 7, 5), (2, 6, 7, 3), (4, 0, 1, 5) }) { sun.Face(c[i], c[j], c[k]); sun.Face(c[i], c[k], c[l]); }
                return true;
            }
            using var v = new NativeArray<Vector3>(data.vertexCount, Allocator.Temp); data.GetVertices(v);
            var ids = new int[v.Length]; for (var k = 0; k < ids.Length; k++) ids[k] = -1;
            int Id(int k) { if (ids[k] < 0) { var p = to.MultiplyPoint3x4(v[k]); ids[k] = sun.Corner(p.x, p.y, p.z); } return ids[k]; }
            var mirrored = to.determinant < 0;
            for (var s = 0; s < data.subMeshCount; s++)
            {
                if (data.GetSubMesh(s).topology != MeshTopology.Triangles) continue;
                using var ix = new NativeArray<int>(Count(s, at), Allocator.Temp);
                if (data.lodCount > 1) data.GetIndices(ix, s, at); else data.GetIndices(ix, s);
                for (var k = 0; k + 2 < ix.Length; k += 3)
                    if (mirrored) sun.Face(Id(ix[k]), Id(ix[k + 2]), Id(ix[k + 1])); else sun.Face(Id(ix[k]), Id(ix[k + 1]), Id(ix[k + 2]));
            }
            return true;
        }
    }
}
