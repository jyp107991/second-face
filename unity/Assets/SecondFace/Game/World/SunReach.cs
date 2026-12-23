using SecondFace.Core.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SecondFace.Game.World
{
    /// <summary>
    /// The sun's shadows, as far as the game's camera sees and no farther (Core <see cref="Quality.Reach"/>). One map holds them all: spread
    /// over seventy metres a dot of it was as wide as a hand, and arms, legs and rails threw none at all (seen 2026-12-22); over what the
    /// overhead camera shows it is some two centimetres, and nearer in finer still. The grade sets how far at the most.
    /// </summary>
    public static class SunReach
    {
        /// <summary>At the most where no grade is in force (the editor, its tests and pictures), m.</summary>
        public const float Most = 60f;
        private static UniversalRenderPipelineAsset _own;
        private static float _was;

        /// <summary>The camera stands so far from what it looks at, so far tilted down (degrees), through such a lens. The reach follows
        /// in steps: a map that changed with every frame of a zoom would shimmer.</summary>
        public static void See(float distance, float pitch, float lens)
        {
            if (GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset p) return;
            var steps = QualityService.Instance != null ? QualityService.Instance.Steps : null;
            var most = steps != null ? steps.Shadows : Most;
            var need = Quality.Reach(distance, pitch, lens, most); var now = p.shadowDistance;
            if (need <= now && need > now / 1.15f) return;
            if (steps == null && _own != p) { Restore(); _own = p; _was = now; }   // (the project's own asset: as it was, afterwards)
            p.shadowDistance = Mathf.Min(most, need * 1.07f);
        }

        /// <summary>The project's own asset as it was (the camera gone).</summary>
        public static void Restore()
        {
            if (_own != null) _own.shadowDistance = _was;
            _own = null;
        }
    }
}
