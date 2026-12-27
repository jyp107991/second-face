using System;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Game.World;
using Unity.AI.Navigation;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SecondFace.EditorTools
{
    /// <summary>
    /// What is walked on is solid. The NavMesh is built from what is drawn (Game PlaceNav), and a foot comes down on what is solid; the
    /// flat floors are given as boxes (<see cref="PlaceFloors"/>), and all else a person may walk over (paving laid over uneven ground, a
    /// railway's bed, a platform, a garden's rows, a table) was drawn and walked on with nothing under the foot: of 414,049 metres walked in 55 maps,
    /// 17,047 had nothing there or the earth up to 65 cm under it (V93, PlacesPlayTests.EveryFloorIsSolid, 2026-12-27). So the faces turned up of all
    /// that the NavMesh is built from, up to <see cref="UnderTop"/> over the place's ground, are gathered into one still mesh for each kind of
    /// step they give, taken as the NavMesh takes them: a model whose corners the game does not read by its box. Left out is what is solid by
    /// itself (the kits' models) and what is leaves or netting.
    /// </summary>
    public static partial class PlaceBuilder
    {
        /// <summary>How high over the place's ground the highest thing walked on is (m; the station's platform is at 1.23), and how level a face is that
        /// is walked on (the up of its normal; the NavMesh's own limit is 45 degrees).</summary>
        private const float UnderTop = 1.5f, UnderLevel = 0.7f;

        /// <summary>What a step on a surface sounds of (Core Sound's table of steps), by what its material or its model is called.</summary>
        private static readonly (string In, string Kind)[] UnderKinds =
        {
            ("plank", "wood"), ("wood", "wood"), ("pallet", "wood"), ("crate", "wood"), ("table", "wood"), ("bench", "wood"), ("tile", "tile"), ("asphalt", "asphalt"),
            ("grate", "grate"), ("metal", "metal"), ("rust", "metal"), ("steel", "metal"), ("tin", "metal"), ("scrap", "metal"), ("car", "metal"), ("sand", "sand"),
            ("rubble", "rubble"), ("gravel", "rubble"), ("ballast", "rubble"), ("rock", "rubble"), ("brick", "rubble"), ("stone", "rubble"), ("concrete", "concrete"), ("water", "water"),
        };

        private static string UnderKind(string name)
        {
            foreach (var (part, kind) in UnderKinds) if (name.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0) return kind;
            return "dirt";
        }

        private static void SolidUnderfoot(Transform parent, string meshDir, string prefix, HashSet<string> stored)
        {
            var roofs = new HashSet<Transform>(parent.GetComponentsInChildren<PlaceBuilding>(true).Select(b => b.Roof).Where(r => r != null));
            // (a shape made solid beside what is drawn: a waded bed)
            var solid = new HashSet<Mesh>(parent.GetComponentsInChildren<MeshCollider>(true).Where(c => !c.TryGetComponent<MeshRenderer>(out _)).Select(c => c.sharedMesh).Where(m => m != null));
            var sheets = parent.TryGetComponent<PlaceFloors>(out var floors) ? floors.Sheets : Array.Empty<PlaceFloors.Sheet>();
            var by = new SortedDictionary<string, (List<Vector3> V, List<int> T, Dictionary<(int, int, int), int> At)>(StringComparer.Ordinal);

            void Face(string kind, Vector3 a, Vector3 b, Vector3 c)
            {
                var n = Vector3.Cross(b - a, c - a); var size = n.magnitude;
                if (size < 1e-6f || n.y < UnderLevel * size || Mathf.Max(a.y, Mathf.Max(b.y, c.y)) > UnderTop) return;
                // (a floor that is a box already)
                var mid = (a + b + c) / 3f;
                foreach (var s in sheets)
                    if (Mathf.Abs(a.y - s.Top) < 0.012f && Mathf.Abs(b.y - s.Top) < 0.012f && Mathf.Abs(c.y - s.Top) < 0.012f && mid.x >= s.Area.x && mid.x <= s.Area.z && mid.z >= s.Area.y && mid.z <= s.Area.w) return;
                if (!by.TryGetValue(kind, out var to)) by[kind] = to = (new(), new(), new());
                int At(Vector3 p)
                {
                    var key = (Mathf.RoundToInt(p.x * 1000f), Mathf.RoundToInt(p.y * 1000f), Mathf.RoundToInt(p.z * 1000f));
                    if (!to.At.TryGetValue(key, out var k)) { to.At[key] = k = to.V.Count; to.V.Add(p); }
                    return k;
                }
                int i = At(a), j = At(b), l = At(c); if (i == j || j == l || l == i) return;
                to.T.Add(i); to.T.Add(j); to.T.Add(l);
            }

            foreach (var r in parent.GetComponentsInChildren<MeshRenderer>(false))
            {
                if (!r.enabled || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly || !r.TryGetComponent<MeshFilter>(out var f) || f.sharedMesh == null || solid.Contains(f.sharedMesh) || r.TryGetComponent<Collider>(out _) || Holed(r)) continue;
                var mesh = f.sharedMesh; var left = Moves(r.transform, parent);
                for (var t = r.transform; t != null && t != parent && !left; t = t.parent) left = roofs.Contains(t) || t.TryGetComponent<NavMeshModifier>(out var mod) && mod.ignoreFromBuild;
                if (left) continue;
                var group = r.GetComponentInParent<LODGroup>(true);
                if (group != null && group.GetLODs() is { Length: > 1 } levels && !levels[0].renderers.Contains(r) && levels.Any(l => l.renderers.Contains(r))) continue;
                var to = parent.worldToLocalMatrix * r.transform.localToWorldMatrix; var mirrored = to.determinant < 0f; var box = mesh.bounds;
                string Of(int s) { var m = s < r.sharedMaterials.Length ? r.sharedMaterials[s] : null; return UnderKind(m == null || _dress != null && m == _dress.Value.Shade ? mesh.name : m.name); }
                if (!mesh.isReadable)
                {
                    var c = new Vector3[8]; for (var q = 0; q < 8; q++) c[q] = to.MultiplyPoint3x4(box.center + Vector3.Scale(box.extents, new Vector3((q & 1) * 2 - 1, (q & 2) - 1, (q >> 2) * 2 - 1)));
                    // (each side both ways round: the way that looks up is taken)
                    foreach (var (i, j, k, l) in new[] { (0, 2, 3, 1), (5, 7, 6, 4), (4, 6, 2, 0), (1, 3, 7, 5), (2, 6, 7, 3), (4, 0, 1, 5) })
                    {
                        var kind = Of(0); var outward = Vector3.Dot(Vector3.Cross(c[j] - c[i], c[k] - c[i]), (c[i] + c[k]) / 2f - to.MultiplyPoint3x4(box.center)) >= 0f;
                        if (outward) { Face(kind, c[i], c[j], c[k]); Face(kind, c[i], c[k], c[l]); } else { Face(kind, c[i], c[k], c[j]); Face(kind, c[i], c[l], c[k]); }
                    }
                    continue;
                }
                using var read = MeshUtility.AcquireReadOnlyMeshData(mesh); var data = read[0];
                using var v = new NativeArray<Vector3>(data.vertexCount, Allocator.Temp); data.GetVertices(v);
                for (var s = 0; s < data.subMeshCount; s++)
                {
                    if (data.GetSubMesh(s).topology != MeshTopology.Triangles) continue;
                    using var ix = new NativeArray<int>(data.GetSubMesh(s).indexCount, Allocator.Temp); data.GetIndices(ix, s);
                    var kind = Of(s);
                    for (var k = 0; k + 2 < ix.Length; k += 3)
                    {
                        Vector3 a = to.MultiplyPoint3x4(v[ix[k]]), b = to.MultiplyPoint3x4(v[ix[k + 1]]), c = to.MultiplyPoint3x4(v[ix[k + 2]]);
                        if (mirrored) Face(kind, a, c, b); else Face(kind, a, b, c);
                    }
                }
            }

            if (by.Count == 0) return;
            var under = Child(parent, "underfoot"); var faces = 0;
            foreach (var (kind, to) in by)
            {
                var mesh = new Mesh { name = $"under_{kind}", indexFormat = to.V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(to.V); mesh.SetTriangles(to.T, 0); mesh.RecalculateBounds(); faces += to.T.Count / 3;
                var on = Child(under, PlaceFloors.Named + kind).gameObject; on.AddComponent<Underfoot>();
                on.AddComponent<MeshCollider>().sharedMesh = Store($"{meshDir}/{prefix}under_{kind}.asset", mesh, stored);
            }
            Debug.Log($"PlaceBuilder: {prefix}{parent.name}: {faces} faces underfoot in {by.Count} kinds");
        }
    }
}
