using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace SecondFace.Game.Play
{
    /// <summary>What a camera sees, once, as a picture the size asked for (the caller releases and destroys it).</summary>
    public static class CameraPicture
    {
        /// <summary>Null when it could not be made (the reason in the log).</summary>
        public static RenderTexture Take(Camera camera, int width, int height)
        {
            if (camera == null) return null;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { name = "picture" };
            try
            {
                var request = new RenderPipeline.StandardRequest { destination = rt };
                if (RenderPipeline.SupportsRenderRequest(camera, request)) RenderPipeline.SubmitRenderRequest(camera, request);
                else { var was = camera.targetTexture; camera.targetTexture = rt; camera.Render(); camera.targetTexture = was; }
                return rt;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"CameraPicture: not taken ({e.Message})");
                rt.Release();
                UnityEngine.Object.Destroy(rt);
                return null;
            }
        }
    }
}
