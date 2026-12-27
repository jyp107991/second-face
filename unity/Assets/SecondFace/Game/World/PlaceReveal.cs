using UnityEngine;
using UnityEngine.Rendering;

namespace SecondFace.Game.World
{
    /// <summary>
    /// The see-through (docs/DESIGN_UNITY.md §2 "occlusion is solved, never fought"): while a place stands (PlaceBuilder puts
    /// this on every one) or the open world is there (<see cref="WorldStage"/>), the game camera's every frame tells SecondFace/City, /Weathered, /Dress and /Crown where the player is
    /// (the world's focus, at chest height) and where the camera is, and everything built between them, above the
    /// player's waist and within a radius of the line, dissolves (a screen-space dither, shadows kept): a five-storey
    /// front, a tower, a cliff, a warehouse never hides the player from the overhead camera. The radius follows the camera's
    /// distance (<see cref="PerMetre"/>, <see cref="MinRadius"/>–<see cref="MaxRadius"/>); a camera further than
    /// <see cref="MaxCamera"/> (a wide view, photo mode pulled back) sees the city whole. Set just before the main
    /// camera renders; other cameras (portraits, the scene view) see no hole. While two people talk it opens round both (<see cref="Two"/>).
    /// </summary>
    public sealed class PlaceReveal : MonoBehaviour
    {
        public const float MinRadius = 1.2f, MaxRadius = 2.6f, PerMetre = 0.09f, MaxCamera = 45f, Chest = 1.3f;

        private static readonly int At = Shader.PropertyToID("_SF_RevealAt"), From = Shader.PropertyToID("_SF_RevealFrom");
        private static int _live;
        private static PlaceReveal _owner;
        /// <summary>The two who talk, by their feet: while set, the see-through opens round both of them, not the player alone (the
        /// conversation's camera sets it every frame and lets it go at its end).</summary>
        public static (Vector3 One, Vector3 Other)? Two;
        /// <summary>The widest it opens for two who stand apart.</summary>
        public const float WidestTwo = 6f;
        /// <summary>The world whose focus is the player: the stage's own see-through is told it (under trees far from any place), a place's has
        /// its interiors'.</summary>
        public WorldService World;
        private PlaceInteriors _interiors;

        private void Awake() => _interiors = GetComponent<PlaceInteriors>();

        private void OnEnable()
        {
            if (_live++ == 0) RenderPipelineManager.beginCameraRendering += Before;
            if (_owner == null) _owner = this;
        }

        private void OnDisable()
        {
            if (_owner == this) _owner = null;
            if (--_live > 0) return;
            _live = 0;
            RenderPipelineManager.beginCameraRendering -= Before;
            Shader.SetGlobalVector(At, Vector4.zero);
        }

        private static void Before(ScriptableRenderContext context, Camera camera)
        {
            if (_owner == null) foreach (var r in FindObjectsByType<PlaceReveal>(FindObjectsSortMode.None)) { if (r.isActiveAndEnabled) { _owner = r; break; } }
            var world = _owner == null ? null : _owner.World != null ? _owner.World : _owner._interiors != null ? _owner._interiors.World : null;
            if (world == null || camera == null || camera.cameraType != CameraType.Game || !camera.CompareTag("MainCamera"))
            {
                Shader.SetGlobalVector(At, Vector4.zero);
                return;
            }
            if (Two is { } two) Apply(two.One, two.Other, camera.transform.position); else Apply(world.Focus, camera.transform.position);
        }

        /// <summary>Opens the see-through round a person standing at <paramref name="feet"/> seen from <paramref name="camera"/>
        /// (tests call it directly).</summary>
        public static void Apply(Vector3 feet, Vector3 camera) => Apply(feet, feet, camera);

        /// <summary>Opens it round two people: about the middle between them, wide enough for both.</summary>
        public static void Apply(Vector3 one, Vector3 other, Vector3 camera)
        {
            var chest = (one + other) * 0.5f + Vector3.up * Chest;
            var d = Vector3.Distance(camera, chest);
            var r = d > MaxCamera ? 0f : Mathf.Clamp(d * PerMetre, MinRadius, MaxRadius);
            var half = Vector3.Distance(one, other) * 0.5f;
            if (r > 0f && half > 0.01f) r = Mathf.Max(r, Mathf.Min(half + MinRadius, WidestTwo));
            Shader.SetGlobalVector(At, new Vector4(chest.x, chest.y, chest.z, r));
            Shader.SetGlobalVector(From, camera);
        }
    }
}
