using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SecondFace.Game.World
{
    /// <summary>
    /// The look (P4.14 step 6, the owner: push the graphics): one post-processing profile for the whole game (ACES
    /// tonemapping over an HDR frame, a little contrast and saturation, bloom on the brightest, a light vignette), as a
    /// global volume, and the camera set to render it. Built by <c>LookBuild</c> into
    /// <c>Assets/SecondFace/Settings/Look.asset</c> and carried by <see cref="WorldAssets.Look"/>; the test scenes add it
    /// the same way, so a capture shows what the phone shows.
    /// </summary>
    public static class Look
    {
        public const string VolumeName = "Look";

        /// <summary>Adds the look's global volume to the scene (once) and turns post-processing on for a camera.</summary>
        public static Volume Apply(Camera camera, VolumeProfile profile)
        {
            Volume volume = null;
            foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None))
                if (v.gameObject.name == VolumeName) { volume = v; break; }
            if (volume == null)
            {
                var go = new GameObject(VolumeName);
                volume = go.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = 0f;
            }
            if (profile != null) volume.sharedProfile = profile;
            if (camera != null)
            {
                var data = camera.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
                camera.allowHDR = true;
            }
            Glow(_glow, volume);
            return volume;
        }

        /// <summary>The volume of the player's own brightness, over every other (a memory's cold grade too).</summary>
        public const string BrightName = "Brightness";
        /// <summary>How far a step of brightness bends the middle tones (one is raised to the power 1 / (1 + this a step)): what shows at 30 of 255 comes out
        /// near 50 with one and near 70 with two, reckoned through the look's own tone curve; white stays white.</summary>
        public const float BrightStep = 0.18f;
        /// <summary>The step darker is less than half of one brighter: a whole one took a night's ground (13 of 255) down to nothing while the look's table held the light in 255 steps (2026-12-27; to be read again now that it has room for the dark, docs/qa/v1.md V134, V147).</summary>
        public const float DarkStep = 0.08f;
        private static Volume _bright;

        /// <summary>The picture darker or brighter than it was made, by so many steps (Core <c>Settings.Brightness</c>; 0: as made, and nothing is added). It is worked into the
        /// grading's own table, so it costs nothing. The words and pages lie over the picture and stay as they are.</summary>
        public static void Bright(int steps)
        {
            if (_bright == null)
            {
                if (steps == 0) return;
                var go = new GameObject(BrightName); if (Application.isPlaying) Object.DontDestroyOnLoad(go);
                _bright = go.AddComponent<Volume>(); _bright.isGlobal = true; _bright.priority = 100f;
                var profile = ScriptableObject.CreateInstance<VolumeProfile>(); profile.name = BrightName; profile.Add<LiftGammaGain>(); _bright.sharedProfile = profile;
            }
            _bright.enabled = steps != 0;
            if (_bright.sharedProfile.TryGet<LiftGammaGain>(out var tones)) tones.gamma.Override(new Vector4(1f, 1f, 1f, (steps < 0 ? DarkStep : BrightStep) * steps));
        }

        private static int _glow = 2;

        /// <summary>The brightest things glow, or do not (the grade of the look, <see cref="QualityService"/>): on the volume's own copy
        /// of the profile, never the project's. Begun at a quarter of the picture (<paramref name="part"/> 4) it takes a step less, which
        /// ends at the same size, and spreads a tenth less, which gives the same glow: 0.3 of 255 levels apart on the night pictures.</summary>
        public static void Glow(int part, Volume volume = null)
        {
            _glow = part;
            if (volume != null) { Set(volume); return; }
            foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None))
                if (v.gameObject.name == VolumeName) Set(v);

            void Set(Volume v)
            {
                if (v.sharedProfile == null || (part == 2 && !v.HasInstantiatedProfile())) return;
                if (!v.sharedProfile.TryGet<Bloom>(out var its) || !v.profile.TryGet<Bloom>(out var bloom)) return;
                bloom.active = part > 0;
                bloom.downscale.Override(part > 2 ? BloomDownscaleMode.Quarter : BloomDownscaleMode.Half);
                bloom.maxIterations.Override(its.maxIterations.value - (part > 2 ? 1 : 0));
                bloom.scatter.Override(its.scatter.value - (part > 2 ? 0.1f : 0f));
            }
        }
    }
}
