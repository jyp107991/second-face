using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace SecondFace.Game.World
{
    /// <summary>
    /// The ground as it is where a place cuts it away (<see cref="PlaceHole"/>: a pool, a channel, a tunnel's mouth). The engine's NavMesh takes a
    /// terrain whole, its holes too, while what is solid has them: people walked at the bank's height over open water, 45 cm above what is
    /// drawn and 64 above the bed under it (V93, PlacesPlayTests.EveryFloorIsSolid, 2026-12-27: 3,803 of 4,174 metres of open water in nine maps). So
    /// a terrain with holes in the mesh's box goes in as a mesh of its own cells without them, and the floor of a pool that is waded, which
    /// the water hides and nobody drew, as the box it is stood on.
    /// </summary>
    public static class HoledGround
    {
        /// <summary>Puts it into a build's sources. The meshes made are the caller's to destroy once the build has landed.</summary>
        public static void AddTo(List<NavMeshBuildSource> sources, Bounds box, List<Mesh> made)
        {
            for (var k = sources.Count - 1; k >= 0; k--)
            {
                var s = sources[k];
                if (s.shape != NavMeshBuildSourceShape.Terrain || s.sourceObject is not TerrainData data || !Cut(data, s.transform.GetPosition(), box, out var mesh)) continue;
                if (mesh == null) { sources.RemoveAt(k); continue; }
                made.Add(mesh);
                sources[k] = new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Mesh, sourceObject = mesh, transform = s.transform, area = s.area };
            }
            foreach (var f in PlaceFloors.Live)
            {
                if (f == null || !f.isActiveAndEnabled) continue;
                foreach (var s in f.Sheets)
                {
                    if (s.Floor != "water") continue;
                    var at = f.transform.localToWorldMatrix * Matrix4x4.Translate(PlaceFloors.Middle(s));
                    if (box.Intersects(new Bounds(at.GetPosition(), PlaceFloors.Size(s)))) sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, transform = at, size = PlaceFloors.Size(s), area = 0 });
                }
            }
        }

        /// <summary>A terrain's cells that meet the box, as a mesh in the terrain's own space without those cut away; false when none of them is.</summary>
        private static bool Cut(TerrainData data, Vector3 at, Bounds box, out Mesh mesh)
        {
            mesh = null;
            int cells = data.holesResolution; var size = data.size; float dx = size.x / cells, dz = size.z / cells;
            int x0 = Mathf.Clamp(Mathf.FloorToInt((box.min.x - at.x) / dx) - 1, 0, cells), x1 = Mathf.Clamp(Mathf.CeilToInt((box.max.x - at.x) / dx) + 1, 0, cells);
            int z0 = Mathf.Clamp(Mathf.FloorToInt((box.min.z - at.z) / dz) - 1, 0, cells), z1 = Mathf.Clamp(Mathf.CeilToInt((box.max.z - at.z) / dz) + 1, 0, cells);
            int nx = x1 - x0, nz = z1 - z0; if (nx <= 0 || nz <= 0) return false;
            var solid = data.GetHoles(x0, z0, nx, nz); var gone = 0;
            foreach (var on in solid) if (!on) gone++;
            if (gone == 0) return false;
            if (gone == nx * nz) return true;
            var h = data.GetHeights(x0, z0, nx + 1, nz + 1);
            var v = new Vector3[(nx + 1) * (nz + 1)]; var t = new int[(nx * nz - gone) * 6]; var n = 0;
            for (var j = 0; j <= nz; j++) for (var i = 0; i <= nx; i++) v[j * (nx + 1) + i] = new Vector3((x0 + i) * dx, h[j, i] * size.y, (z0 + j) * dz);
            for (var j = 0; j < nz; j++)
                for (var i = 0; i < nx; i++)
                {
                    if (!solid[j, i]) continue;
                    int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
                    t[n++] = a; t[n++] = c; t[n++] = d; t[n++] = a; t[n++] = d; t[n++] = b;
                }
            mesh = new Mesh { name = "ground without its holes", indexFormat = v.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(v); mesh.SetTriangles(t, 0);
            return true;
        }
    }
}
