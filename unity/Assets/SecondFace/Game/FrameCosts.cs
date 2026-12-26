using System.Collections;
using System.Collections.Generic;
using System.Text;
using SecondFace.Game.People;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;

namespace SecondFace.Game
{
    /// <summary>
    /// Where a frame's time goes, read by the app itself (the engine's own markers) and written to its log: a phone on a server has no profiler
    /// beside it. In a development build on a phone, once a minute, <see cref="Frames"/> frames are read: every timing marker the engine offers,
    /// on the main thread, then the dearest by their mean a frame. The times hold what is called inside them (PlayerLoop holds all), and reading
    /// so many markers costs something itself: the frame's own time is told for the frames before, unread, and for those read.
    /// </summary>
    public sealed class FrameCosts : MonoBehaviour
    {
        /// <summary>Frames read at a time, and how many of the dearest markers are told.</summary>
        public const int Frames = 40, Told = 45;
        private const float Every = 60f;

        /// <summary>The last reading, as it was logged.</summary>
        public static string Last { get; private set; }

        private float _at = 45f;
        private bool _reading;

        public static void Ensure()
        {
            if (Application.isEditor || !Debug.isDebugBuild || FindAnyObjectByType<FrameCosts>() != null) return;
            DontDestroyOnLoad(new GameObject("frame costs").AddComponent<FrameCosts>().gameObject);
        }

        private void Update()
        {
            if (Application.isEditor || _reading || Time.realtimeSinceStartup < _at) return;
            _at = Time.realtimeSinceStartup + Every;
            StartCoroutine(Read());
        }

        public IEnumerator Read()
        {
            _reading = true;
            // the frames as they are, nothing read
            double before = 0;
            for (var i = 0; i < Frames; i++) { yield return null; before += Time.unscaledDeltaTime * 1000.0; }
            var handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            var on = new List<(string name, ProfilerRecorder rec)>();
            var seen = new HashSet<string>();
            foreach (var h in handles)
            {
                var d = ProfilerRecorderHandle.GetDescription(h);
                if (d.UnitType != ProfilerMarkerDataUnit.TimeNanoseconds || !seen.Add(d.Name)) continue;
                on.Add((d.Name, ProfilerRecorder.StartNew(d.Category, d.Name, Frames, ProfilerRecorderOptions.Default | ProfilerRecorderOptions.CollectOnlyOnCurrentThread)));
            }
            double main = ClearanceSystem.MainMs, jobs = ClearanceSystem.JobsMs; var people = ClearanceSystem.PersonFrames;
            double during = 0;
            for (var i = 0; i < Frames; i++) { yield return null; during += Time.unscaledDeltaTime * 1000.0; }
            var costs = new List<(string name, double ms)>();
            foreach (var (name, rec) in on)
            {
                double sum = 0;
                if (rec.Valid) for (var i = 0; i < rec.Count; i++) sum += rec.GetSample(i).Value;
                rec.Dispose();
                if (sum > 0) costs.Add((name, sum / 1e6 / Frames));
            }
            costs.Sort((a, b) => b.ms.CompareTo(a.ms));
            var sb = new StringBuilder();
            sb.Append(System.FormattableString.Invariant($"Frame costs (ms a frame, main thread, {Frames} frames): the frame {before / Frames:0.0} unread, {during / Frames:0.0} read; {on.Count} markers, {costs.Count} ran"));
            var pf = ClearanceSystem.PersonFrames - people;
            if (pf > 0)
                sb.Append(System.FormattableString.Invariant($"; the arms' clearance {(ClearanceSystem.MainMs - main) / Frames:0.00} on the main thread, {(ClearanceSystem.JobsMs - jobs) / Frames:0.00} on the workers, {(double)pf / Frames:0.0} people"));
            for (var i = 0; i < costs.Count && i < Told; i++) sb.Append(System.FormattableString.Invariant($"\n  {costs[i].ms:0.000} {costs[i].name}"));
            Last = sb.ToString();
            Debug.Log(Last);
            _reading = false;
        }
    }
}
