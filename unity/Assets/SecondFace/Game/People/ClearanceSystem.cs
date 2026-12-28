using System.Collections.Generic;
using Unity.Collections;
using Unity.Jobs;
using Unity.Profiling;
using UnityEngine;

namespace SecondFace.Game.People
{
    /// <summary>
    /// Every person's arm clearance in one go (ArmClearance.Job.cs): after the animation, the foot plant, the gaze and the hands
    /// (order 9: before ArmClearance's own slot, 10, and the fight's hands, 30), each person the job can take is gathered on the
    /// main thread, all their jobs are scheduled together across the worker threads and completed, and their bones and reports
    /// set: the skin's step (ArmClearance.StepJob) for the near with a body skin, the torso sections' step (SectionsJob) for the
    /// rest, as ArmClearance.Step forks; anyone the job does not take (ArmClearance.JobWhyNot, counted by reason in
    /// ArmClearance.Fallbacks) runs the managed step in ArmClearance's own LateUpdate, as before.
    /// </summary>
    /// <summary>The job's profiler marker, on its own (a static Burst reads must not share a type with managed statics).</summary>
    internal static class ClearanceMarker
    {
        internal static readonly ProfilerMarker Step = new("ArmClearance.Step (job)");
        internal static readonly ProfilerMarker Held = new("ArmClearance.HeldSolve");   // (3a)
    }

    [DefaultExecutionOrder(9)]
    public sealed class ClearanceSystem : MonoBehaviour
    {
        private static ClearanceSystem _me;
        private static readonly List<ArmClearance> All = new();
        private readonly List<ArmClearance> _taken = new();

        /// <summary>For the reports and the cost test: the main thread's time for the job's people (ms, summed over frames), the
        /// worker threads' time in the step itself (ms, summed), and the person-frames they covered.</summary>
        public static double MainMs, JobsMs;
        /// <summary>TEMP turn pick 3's cost (docs/qa/picks/turn3.txt; never to land): each person's work done by itself, one after another, and timed by a clock of its own (ms, people).</summary>
        public static bool OneByOne; public static double OneMs; public static long OneN;
        public static long PersonFrames;

        internal static ProfilerMarker StepMarker => ClearanceMarker.Step;
        private ProfilerRecorder _jobs;

        internal static void Join(ArmClearance a)
        {
            if (!All.Contains(a)) All.Add(a);
            if (_me != null || !Application.isPlaying) return;
            var go = new GameObject("arm clearance (jobs)");
            DontDestroyOnLoad(go);
            _me = go.AddComponent<ClearanceSystem>();
        }
        internal static void Leave(ArmClearance a) => All.Remove(a);

        // (3a) the held arms' solve: its cost per held fighter (the job's marker summed over a frame, over the fighters it held that
        // frame; ms), the targets' packing on the main thread (ms a call), and what the planes did by state (side-frames held, turned
        // off the natural plane, left unclear, planes tried). Logged when the system goes and every 3000 frames.
        internal static int HeldNow;
        public static readonly List<float> HeldMsPerFighter = new(), PackMs = new();
        public static readonly Dictionary<string, int[]> HeldStats = new();
        private ProfilerRecorder _heldRec;
        private int _heldLogAt;
        public static void NoteHeld(string state, float[] o, bool right, bool left)
        {
            if (!HeldStats.TryGetValue(state ?? "-", out var c)) HeldStats[state ?? "-"] = c = new int[4];
            for (var s = 0; s < 2; s++)
            {
                if (!(s == 0 ? right : left)) continue;
                c[0]++; if (o[s * 4 + 1] != 0f) c[1]++; if (o[s * 4 + 2] == 0f) c[2]++; c[3] += (int)o[s * 4];
            }
        }
        private static float P99(List<float> v) { if (v.Count == 0) return 0f; var a = v.ToArray(); System.Array.Sort(a); return a[Mathf.Min(a.Length - 1, (int)(0.99 * a.Length))]; }
        private static float Mean(List<float> v) { var s = 0.0; foreach (var x in v) s += x; return v.Count > 0 ? (float)(s / v.Count) : 0f; }
        public static string HeldSummary()
        {
            var sb = new System.Text.StringBuilder();
            sb.Append($"ArmClearance.HeldSolve: {HeldMsPerFighter.Count} frames held, per held fighter mean {Mean(HeldMsPerFighter):0.0000} ms, p99 {P99(HeldMsPerFighter):0.0000} ms, max {(HeldMsPerFighter.Count > 0 ? Mathf.Max(HeldMsPerFighter.ToArray()) : 0f):0.0000} ms; ");
            sb.Append($"packing {PackMs.Count} calls mean {Mean(PackMs):0.0000} ms, p99 {P99(PackMs):0.0000} ms; JobSkinSteps {ArmClearance.JobSkinSteps}, JobSectionSteps {ArmClearance.JobSectionSteps}, fallbacks ");
            foreach (var kv in ArmClearance.Fallbacks) sb.Append($"[{kv.Key}: {kv.Value}]");
            sb.Append("; by state (side-frames held, turned, unclear, planes tried):");
            foreach (var kv in HeldStats) sb.Append($" {kv.Key} {kv.Value[0]}/{kv.Value[1]}/{kv.Value[2]}/{kv.Value[3]};");
            return sb.ToString();
        }

        private void OnEnable()
        {
            _jobs = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "ArmClearance.Step (job)", 1, ProfilerRecorderOptions.SumAllSamplesInFrame);
            _heldRec = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "ArmClearance.HeldSolve", 1, ProfilerRecorderOptions.SumAllSamplesInFrame);
        }
        private void OnDisable()
        {
            if (_jobs.Valid) _jobs.Dispose();
            if (_heldRec.Valid) _heldRec.Dispose();
            if (HeldMsPerFighter.Count > 0 || PackMs.Count > 0) Debug.Log(HeldSummary());
        }
        private void OnDestroy() { if (_me == this) _me = null; }

        private void LateUpdate()
        {
            var t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            if (_jobs.Valid && _jobs.LastValue > 0) JobsMs += _jobs.LastValue / 1e6;
            // (3a) last frame's held solves over the fighters held then
            if (HeldNow > 0 && _heldRec.Valid) HeldMsPerFighter.Add((float)(_heldRec.LastValue / 1e6 / HeldNow));
            HeldNow = 0;
            if (Time.frameCount >= _heldLogAt) { _heldLogAt = Time.frameCount + 3000; if (HeldMsPerFighter.Count > 0) Debug.Log(HeldSummary()); }
            _taken.Clear();
            var handles = new NativeArray<JobHandle>(All.Count, Allocator.Temp);
            var n = 0;
            for (var i = All.Count - 1; i >= 0; i--) if (All[i] == null) All.RemoveAt(i);
            foreach (var a in All)
            {
                if (!a.isActiveAndEnabled) continue;
                // (L4, ruled 2026-12-04) a body the Animator did not write this frame is not corrected again (its own LateUpdate skips it too)
                if (!a.DrawnNow()) continue;
                var why = a.JobWhyNot();
                if (why != null) { a.NoteFallback(why); continue; }
                if (!a.Prepare(out var job)) { a.NoteFallback("the job's arrays not made (no skin's or no profile's)"); continue; }
                if (OneByOne) { var t1 = System.Diagnostics.Stopwatch.GetTimestamp(); job.Complete(); OneMs += (System.Diagnostics.Stopwatch.GetTimestamp() - t1) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; OneN++; }   // TEMP turn pick 3's cost
                handles[n++] = job;
                _taken.Add(a);
            }
            if (n > 0)
            {
                JobHandle.ScheduleBatchedJobs();
                JobHandle.CompleteAll(handles.GetSubArray(0, n));
                foreach (var a in _taken) a.Finish();
            }
            handles.Dispose();
            if (_taken.Count == 0) return;
            var ms = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            MainMs += ms; PersonFrames += _taken.Count;
            var share = ms / _taken.Count;
            foreach (var a in _taken) { a.CostMs += share; a.CostFrames++; }
        }
    }
}
