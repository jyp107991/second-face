using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace SecondFace.Game
{
    /// <summary>
    /// The first sight of a thing without a catch (docs/PERF.md, BUILD_PLAN §6.K): a phone's graphics driver makes each material's
    /// program and state when it is first drawn, some tens of milliseconds in the middle of play. A development build on a phone writes
    /// down every state it draws (<see cref="Folder"/>'s files are such records, one for each graphics interface and grade); a release
    /// makes them ready behind the title, a few a frame, and the driver keeps them for later starts.
    /// Without a record for the phone's interface it does nothing.
    /// </summary>
    public sealed class Warm : MonoBehaviour
    {
        /// <summary>Where the records are in the app (Resources), and how often one is written while it is made (s).</summary>
        public const string Folder = "Warm";
        public const float WriteEvery = 30f;

        /// <summary>States made ready of how many (0 of 0: no record for this phone).</summary>
        public int Ready { get; private set; }
        public int Of { get; private set; }

        private GraphicsStateCollection _record;
        private float _write;

        public static Warm Create(Transform parent)
        {
            var go = new GameObject("Warm");
            go.transform.SetParent(parent, false);
            return go.AddComponent<Warm>();
        }

        private void Start()
        {
            // (Unity records in development builds only)
            if (Debug.isDebugBuild) { _record = new GraphicsStateCollection(); if (!_record.BeginTrace()) _record = null; _write = Time.realtimeSinceStartup + WriteEvery; }
            else StartCoroutine(MakeReady());
        }

        private void Update()
        {
            if (_record != null && Time.realtimeSinceStartup >= _write) Write();
        }

        private void OnApplicationPause(bool away) { if (away && _record != null) Write(); }

        private static string Grade() => QualityService.Instance != null ? QualityService.Instance.Grade.ToString().ToLowerInvariant() : "any";

        /// <summary>The record so far, on the phone's own storage (adb pull), and on with it.</summary>
        private void Write()
        {
            _write = Time.realtimeSinceStartup + WriteEvery;
            _record.EndTrace();
            var at = Path.Combine(Application.persistentDataPath, $"warm_{SystemInfo.graphicsDeviceType}_{Grade()}.graphicsstate".ToLowerInvariant());
            Debug.Log($"Warm: {_record.variantCount} programs, {_record.totalGraphicsStateCount} states {(_record.SaveToFile(at) ? "written to" : "NOT written to")} {at}");
            _record.BeginTrace();
        }

        private IEnumerator MakeReady()
        {
            GraphicsStateCollection best = null;
            foreach (var c in Resources.LoadAll<GraphicsStateCollection>(Folder))
                if (c.graphicsDeviceType == SystemInfo.graphicsDeviceType && (best == null || c.name.EndsWith("_" + Grade(), System.StringComparison.Ordinal))) best = c;
            if (best == null) yield break;
            Of = best.totalGraphicsStateCount;
            var t0 = Time.realtimeSinceStartup;
            // (made beside the frame where the phone can; else in it, one at a time)
            var few = SystemInfo.supportsParallelPSOCreation ? 8 : 1;
            for (var stood = 0; !best.isWarmedUp && stood < 30;)
            {
                var job = best.WarmUpProgressively(few);
                yield return null;
                while (!job.IsCompleted) yield return null;
                job.Complete();
                stood = best.completedWarmupCount > Ready ? 0 : stood + 1;
                Ready = best.completedWarmupCount;
            }
            Debug.Log($"Warm: {Ready} of {Of} states of {best.name} ready in {Time.realtimeSinceStartup - t0:0.0} s");
        }

        private void OnDestroy()
        {
            if (_record != null && _record.isTracing) _record.EndTrace();
        }
    }
}
