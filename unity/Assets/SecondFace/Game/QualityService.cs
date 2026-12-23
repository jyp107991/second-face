using SecondFace.Core.Save;
using SecondFace.Core.World;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SecondFace.Game
{
    /// <summary>
    /// The look the phone carries (BUILD_PLAN §6.K, P13): its grade by its graphics chip and memory (Core <see cref="Quality"/>) or as
    /// the player chose, laid on the rendering pipeline, the sun's shadows, what grows and the frames aimed at; and while it plays the
    /// world's resolution follows its pace and its heat (Core <see cref="PaceKeeper"/>). Android's own thermal status is read straight from its
    /// power service, which is what Unity's Adaptive Performance provider reads too, without the provider's settings and loaders.
    /// On a phone only: the editor, its tests and its pictures render as the project's assets say (a test may ask for it).
    /// </summary>
    public sealed class QualityService : MonoBehaviour
    {
        public static QualityService Instance { get; private set; }

        /// <summary>The phone's own grade, the one in use, and what it asks.</summary>
        public Grade Own { get; private set; }
        public Grade Grade { get; private set; }
        public QualitySteps Steps { get; private set; }
        public PaceKeeper Pace { get; private set; } = new();
        public int Frames { get; private set; }

        private UniversalRenderPipelineAsset _pipeline;
        private RenderPipelineAsset _was;
        private float _detail, _heatAt;
        private int _heat, _vsync;
        private readonly FrameTiming[] _timing = new FrameTiming[1];

        /// <summary>A machine without a graphics card draws in software, as the tests' do. Its slanted-texture filter has no bound on
        /// the texels it walks for one dot: four starts in seventy-five stood still for up to six minutes, the game waiting on one
        /// of its threads (graphics cards take sixteen samples at the most). So there it is off.</summary>
        public static void InSoftware()
        {
            if (SystemInfo.graphicsDeviceName.IndexOf("llvmpipe", System.StringComparison.OrdinalIgnoreCase) >= 0) QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
        }

        public static QualityService Create(Transform parent)
        {
            if (Instance != null) return Instance;
            var go = new GameObject("QualityService");
            go.transform.SetParent(parent, false);
            return go.AddComponent<QualityService>();
        }

        private void Awake()
        {
            Instance = this;
            Own = Quality.Pick(SystemInfo.graphicsDeviceName, SystemInfo.systemMemorySize, SystemInfo.graphicsDeviceType == GraphicsDeviceType.Vulkan);
            _detail = QualitySettings.lodBias; _vsync = QualitySettings.vSyncCount;
            _pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            // (in the editor the asset is the project's own file: a copy stands in for it)
            if (Application.isEditor && _pipeline != null) { _was = QualitySettings.renderPipeline; _pipeline = Instantiate(_pipeline); QualitySettings.renderPipeline = _pipeline; }
            Debug.Log($"QualityService: {SystemInfo.graphicsDeviceName}, {SystemInfo.systemMemorySize} MB, {SystemInfo.graphicsDeviceType}: {Own}");
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (!Application.isEditor) return;
            QualitySettings.lodBias = _detail; QualitySettings.vSyncCount = _vsync; ChunkTerrain.Grown(1f, ChunkTerrain.DetailDistance); Look.Glow(true);
            if (_was != null || QualitySettings.renderPipeline == _pipeline) QualitySettings.renderPipeline = _was;
            if (_pipeline != null) Destroy(_pipeline);
        }

        /// <summary>The settings as they are now.</summary>
        public void Apply(Settings s)
        {
            Grade = Quality.Chosen(s?.Graphics, Own); Steps = Quality.Of(Grade);
            Frames = s != null && s.Frames > 0 ? s.Frames : Steps.Frames;
            Pace = new PaceKeeper();
            QualitySettings.lodBias = Steps.Detail;
            ChunkTerrain.Grown(Steps.Growth, Steps.GrowthReach);
            Look.Glow(Steps.Glow);
            if (_pipeline != null)
            {
                _pipeline.shadowDistance = Steps.Shadows;
                _pipeline.shadowCascadeCount = Steps.Cascades;
            }
            Lay();
        }

        private void Lay()
        {
            QualitySettings.vSyncCount = 0;   // (Android paces by the frames aimed at)
            Application.targetFrameRate = Pace.Slowed ? Mathf.Min(30, Frames) : Frames;
            if (_pipeline != null) _pipeline.renderScale = Mathf.Round(Steps.Scale * Pace.Scale * 100f) / 100f;
        }

        private void Update()
        {
            if (Steps == null || Time.timeScale <= 0f) return;
            if (Time.unscaledTime >= _heatAt) { _heatAt = Time.unscaledTime + 10f; _heat = Heat(); }
            FrameTimingManager.CaptureFrameTimings();
            var graphics = FrameTimingManager.GetLatestTimings(1, _timing) > 0 ? _timing[0].gpuFrameTime : 0;
            var frame = Time.unscaledDeltaTime * 1000.0;
            if (frame > 250) return;   // (a place loading, the app coming back: no frame to judge by)
            var slowed = Pace.Slowed;
            if (Pace.Frame(Time.unscaledTimeAsDouble, graphics, frame, 1000.0 / Mathf.Max(1, Application.targetFrameRate), _heat) || Pace.Slowed != slowed)
            {
                Lay();
                Debug.Log($"QualityService: {Line()}");
            }
        }

        /// <summary>For the debug overlay and the log.</summary>
        public string Line() => $"grade {Grade}{(Grade == Own ? "" : $" (the phone's {Own})")} · scale {(_pipeline != null ? _pipeline.renderScale : 1f):0.00} · {Application.targetFrameRate} fps aimed at · heat {_heat}";

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject _power;
        private bool _asked;

        /// <summary>Android's thermal status, 0 to 6 (0 on a phone too old to tell, before Android 10).</summary>
        private int Heat()
        {
            try
            {
                if (!_asked)
                {
                    _asked = true;
                    using var version = new AndroidJavaClass("android.os.Build$VERSION");
                    if (version.GetStatic<int>("SDK_INT") < 29) return 0;
                    using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    _power = activity.Call<AndroidJavaObject>("getSystemService", "power");
                }
                return _power != null ? _power.Call<int>("getCurrentThermalStatus") : 0;
            }
            catch (AndroidJavaException e) { Debug.LogWarning("QualityService: no thermal status: " + e.Message); _power = null; return 0; }
        }
#else
        private static int Heat() => 0;
#endif
    }
}
