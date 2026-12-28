using UnityEngine;
using UnityEngine.Rendering;

namespace SecondFace.Game.World
{
    /// <summary>A thing the dressing makes that stands by itself and not in a cell of its place's: what the story brings in and takes away (<see cref="PlaceGate"/>, Core
    /// PlaceStands) when it has a shape of its own (Core DressKit.Named) and no file. Made when it first stands there, in its place's materials; its boxes throw its shadow.</summary>
    public sealed class PlaceMade : MonoBehaviour
    {
        public string Kind;
        /// <summary>Whose cloths and paints it has (<see cref="PlaceDressing.Palette"/>), and what it is drawn with (<see cref="PlaceDressing.Parts"/>).</summary>
        public int Palette;
        public Material[] Parts;
        public Material Shade;

        private Mesh _mesh, _shade;

        private void Awake()
        {
            _mesh = PlaceDressing.Alone(Kind, Palette, out var parts, out _shade);
            var its = new Material[parts.Length]; for (var k = 0; k < its.Length; k++) its[k] = Parts[parts[k]];
            Drawn("drawn", _mesh, its, ShadowCastingMode.Off); Drawn("shade", _shade, new[] { Shade }, ShadowCastingMode.ShadowsOnly);
        }

        private void Drawn(string name, Mesh mesh, Material[] with, ShadowCastingMode cast)
        {
            var go = new GameObject(name) { layer = gameObject.layer }; go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = with; r.shadowCastingMode = cast;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes; r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        private void OnDestroy() { if (_mesh != null) Destroy(_mesh); if (_shade != null) Destroy(_shade); }
    }
}
