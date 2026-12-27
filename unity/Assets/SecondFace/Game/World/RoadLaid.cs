using System.Collections.Generic;
using UnityEngine;

namespace SecondFace.Game.World
{
    /// <summary>A road's strip as it was laid on its stretch of land, kept with it: a place's water takes pieces out of what is drawn and walked
    /// while the place stands (<see cref="ChunkTerrain.SetHoles"/>), and they come back when it goes. It is solid where it is drawn:
    /// people walk on it, and with nothing solid there their feet looked for the land under it and drew the whole body down (V115).</summary>
    public sealed class RoadLaid : MonoBehaviour
    {
        public List<int> Triangles;
        private MeshCollider _solid;

        /// <summary>Open ground: the land, or a road laid on it.</summary>
        public static bool Open(Collider c) => c.TryGetComponent<Terrain>(out _) || c.TryGetComponent<RoadLaid>(out _);

        /// <summary>Made solid as the mesh is now (again after every change to it: a collider keeps the shape it was given). Each time by a
        /// collider of its own: the land's pieces are used again for other land, and a road laid on one that had carried a road before was not
        /// solid at all when its old collider was handed the new mesh (half of the 42 stretches walked, 2026-12-27).</summary>
        public void Solid(Mesh mesh)
        {
            if (_solid != null || TryGetComponent(out _solid)) DestroyImmediate(_solid);
            _solid = null;
            if (mesh.GetIndexCount(0) == 0) return;
            _solid = gameObject.AddComponent<MeshCollider>();
            if (_solid.sharedMesh != mesh) _solid.sharedMesh = mesh;
        }

        /// <summary>Drawn and solid, or neither.</summary>
        public static void Show(Transform road, bool on)
        {
            road.GetComponent<MeshRenderer>().enabled = on;
            if (road.TryGetComponent<MeshCollider>(out var solid)) solid.enabled = on;
        }
    }
}
