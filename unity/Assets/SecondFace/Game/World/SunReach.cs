using System.Collections.Generic;
using SecondFace.Core.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SecondFace.Game.World
{
    /// <summary>
    /// The sun's shadows reach as far as each camera's frame shows ground (Core <see cref="ShadowReach"/>), within what the grade allows
    /// (the pipeline's own shadow distance, which stands again when the camera has been drawn). Where the ground lies is
    /// felt for with a ray through the frame's middle and each of its corners, when the camera has moved.
    /// At night the camera also keeps its depth for what is drawn last: the lamps' light finds the ground by it (Shaders/DressLight.shader).
    /// </summary>
    public static class SunReach
    {
        /// <summary>The ground is looked for no further below the middle of the frame than this (m): a gorge's or a street's floor far under
        /// a tower's top would take the shadows off what is played on.</summary>
        public const float Under = 6f;

        private struct Kept { public Vector3 At; public Quaternion Turned; public float Lens, Furthest, Reach; public int Frame; }
        private static readonly Dictionary<Camera, Kept> Cameras = new();
        private static UniversalRenderPipelineAsset _held;
        private static float _distance, _border; private static bool _depth;
        private static readonly int NightId = Shader.PropertyToID("_SF_Night");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook()
        {
            RenderPipelineManager.beginCameraRendering -= Before; RenderPipelineManager.endCameraRendering -= After;
            RenderPipelineManager.beginCameraRendering += Before; RenderPipelineManager.endCameraRendering += After;
            Release(); Cameras.Clear();
        }

        private static void Before(ScriptableRenderContext context, Camera camera)
        {
            Release();   // (a camera whose drawing failed never came to its end)
            if (camera.cameraType != CameraType.Game || GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset asset) return;
            _held = asset; _distance = asset.shadowDistance; _border = asset.cascadeBorder; _depth = asset.supportsCameraDepthTexture;
            if (Shader.GetGlobalFloat(NightId) > 0.02f) asset.supportsCameraDepthTexture = true;
            var reach = Of(camera, _distance);
            asset.shadowDistance = reach; asset.cascadeBorder = reach < _distance ? ShadowReach.Beyond : ShadowReach.Seen;
        }

        private static void After(ScriptableRenderContext context, Camera camera) => Release();

        private static void Release()
        {
            if (_held != null) { _held.shadowDistance = _distance; _held.cascadeBorder = _border; _held.supportsCameraDepthTexture = _depth; }
            _held = null;
        }

        /// <summary>The reach for a camera as it stands, no further than <paramref name="limit"/>.</summary>
        public static float Of(Camera camera, float limit)
        {
            if (camera.orthographic) return limit;
            var t = camera.transform; Cameras.TryGetValue(camera, out var k);
            if (k.Frame == 0 || k.Lens != camera.fieldOfView * camera.aspect || (t.position - k.At).sqrMagnitude > 0.04f || Quaternion.Angle(t.rotation, k.Turned) > 0.5f || Time.frameCount - k.Frame > 30)
            {
                if (Cameras.Count > 16) Cameras.Clear();
                k.At = t.position; k.Turned = t.rotation; k.Lens = camera.fieldOfView * camera.aspect; k.Frame = Mathf.Max(1, Time.frameCount);
                k.Furthest = Furthest(camera, limit);
            }
            k.Reach = ShadowReach.Of(k.Furthest, limit, k.Reach);
            Cameras[camera] = k;
            return k.Reach;
        }

        private static float Furthest(Camera camera, float limit)
        {
            var t = camera.transform; float tanV = Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad / 2f), tanH = tanV * camera.aspect;
            Vector3 f = t.forward, u = t.up, r = t.right, from = t.position;
            var middle = float.NaN; var low = float.PositiveInfinity; var far = 0f;
            for (var n = 0; n < 5; n++)
            {
                var way = n == 0 ? f : f + u * (n < 3 ? tanV : -tanV) + r * (n % 2 == 0 ? tanH : -tanH);
                if (!Physics.Raycast(from, way, out var hit, limit * 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                if (n == 0) middle = hit.point.y;
                low = Mathf.Min(low, hit.point.y); if (n > 0 && hit.point.y > middle - Under) far = Mathf.Max(far, hit.distance);
            }
            if (float.IsPositiveInfinity(low)) return low;   // (nothing under it: a stage)
            if (!float.IsNaN(middle)) low = Mathf.Max(low, middle - Under);
            return Mathf.Max(far, ShadowReach.Furthest(from.y - low, f.y, u.y, r.y, tanV, tanH));
        }
    }
}
