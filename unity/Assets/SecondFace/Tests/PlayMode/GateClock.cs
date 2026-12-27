using System;
using UnityEngine;

namespace SecondFace.Tests
{
    /// <summary>
    /// The motion gate's clock and its deterministic regime (docs/PEOPLE_MOTION.md §1.9; the determinism fix, 2026-12-20). The same
    /// code must measure the same, run after run, cell for cell: a ragdoll's pose (rise:unarmed) and the first frames' foot raycasts
    /// differed between runs of the same tree because the gate began at a different point of the physics clock each time. Three
    /// parts fix it, each kept here or in <see cref="HumanMotionGateTests"/>:
    /// (a) the ground is synced into physics as soon as it is built (<c>Physics.SyncTransforms</c> in the gate's place), so no foot
    ///     raycasts a ground that physics has not seen yet;
    /// (b) the hand-over to the gate waits, a few frames at most, until the physics phase (game time less the last fixed step's time)
    ///     will be in class 0 at the gate's first measured frame (<see cref="Class0"/>), so every run measures from the same phase;
    /// (b') the game clock is fixed at <see cref="Step"/> from play mode's first frame (<see cref="OnPlayModeStart"/>), so game time is
    ///     frame / 60 and the phase at any frame is a function of the frame alone, and the hand-over is held to frame F0 (past every
    ///     load seen), so the hand-over frame and its phase are the same in every run.
    /// The clock from the first frame is global: it is set only in a gate launch (<see cref="Arms"/>: the command line runs nothing
    /// but the gate's own entries), so no other test, and no Play in the editor, ever runs on it. A gate that runs anywhere else
    /// (CI's run of every test, a run of the whole suite, the editor's test window, or not first in its launch) is outside the
    /// regime: it measures and judges exactly as ever (its result is the people's measures, never the launch's order), says so in a
    /// warning, and writes no verdict (<see cref="Deterministic"/>, <see cref="Stamp"/>). Only a run in the regime is a verdict.
    /// Pure parts are tested by GateClockTests.
    /// </summary>
    public static class GateClock
    {
        /// <summary>The gate's frame: a fixed 1/60 s of game time (a phone's frame), whatever the machine takes to draw it.</summary>
        public const float Step = 1f / 60f;

        /// <summary>The gate's entries: only a launch whose test filter names these alone runs on the gate's clock.</summary>
        public static readonly string[] Entries = { "RaiseTwo1", "RaiseTwo2", "RaiseTwo3", "RaiseTwo4", "RaiseTwoSeen", "RaiseOne1", "RaiseOne2", "RaiseOne3", "RaiseOne4", "RaiseOneSeen", "ClubStandRecord1", "ClubStandRecord2", "RifleTwentyTwo1", "RifleTwentyTwo2", "RifleTwentyTwo3", "RifleTwentyTwo4", "RifleTwentyTwoSeen", "PeopleStandAndMoveLikePeople", "PickedPeopleStandAndMove", "SwivelGate1", "SwivelGate2", "SwivelGate3", "SwivelSeen", "EveryPersonStandsAndMovesLikePeople", "LowerGate1", "LowerGate2", "LowerGate3", "LowerGate4", "LowerGate5", "LowerGate6", "LowerGate7", "LowerGate8", "LowerSeen", "WayGate1", "WayGate2", "WayGate3", "WayGate4", "WayGate5", "WayGate6", "WayGate7", "WayGate8", "WaySeen", "WayThreeWhy", "EveryPersonPart1", "EveryPersonPart2", "EveryPersonPart3", "EveryPersonPart4", "EveryPersonPart5", "EveryPersonPart6", "EveryPersonPart7", "EveryPersonPart8", "RifleTwentyOne1", "RifleTwentyOne2", "RifleTwentyOne3", "RifleTwentyOne4", "RifleTwentyOneSeen", "RifleStandRecord", "RifleLearnRecord", "ClubSeven1", "ClubSeven2", "ClubSeven3", "ClubSeven4", "ClubSevenSeen", "RifleTwenty1", "RifleTwenty2", "RifleTwenty3", "RifleTwenty4", "RifleTwentySeen", "ClubRecord2", "ClubSix1", "ClubSix2", "ClubSix3", "ClubSix4", "ClubSixSeen", "RifleNineteen1", "RifleNineteen2", "RifleNineteen3", "RifleNineteen4", "RifleNineteenSeen" };

        /// <summary>What a gate run outside the regime says (the hand-over warning; the chunks' stamp).</summary>
        public const string Outside = "outside the deterministic regime";

        /// <summary>True when this play mode was set on the gate's clock from its first frame (a gate launch).</summary>
        public static bool FromFirstFrame { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void OnPlayModeStart()
        {
            FromFirstFrame = false;
            string[] args;
            try { args = Environment.GetCommandLineArgs(); }
            catch (Exception) { return; }
            if (!Arms(args)) return;
            Time.captureDeltaTime = Step;
            FromFirstFrame = true;
            Debug.Log($"GateClock: captureDeltaTime 1/60 from play mode's first frame (a gate launch: -testFilter {Filter(args)})");
        }

        /// <summary>A gate launch: the editor runs tests from the command line (-runTests) with a test filter (-testFilter x or
        /// -testFilter=x) whose every ';'-separated name is one of the gate's <see cref="Entries"/>, as
        /// "HumanMotionGateTests.&lt;entry&gt;" or "SecondFace.Tests.HumanMotionGateTests.&lt;entry&gt;". Anything else (no filter, a
        /// category alone, the whole class, a pattern, any other test beside the gate) is not.</summary>
        public static bool Arms(string[] args)
        {
            if (args == null || Array.IndexOf(args, "-runTests") < 0) return false;
            var filter = Filter(args);
            if (string.IsNullOrEmpty(filter)) return false;
            foreach (var name in filter.Split(';'))
            {
                var ok = false;
                foreach (var e in Entries)
                    if (name == "HumanMotionGateTests." + e || name == "SecondFace.Tests.HumanMotionGateTests." + e) { ok = true; break; }
                if (!ok) return false;
            }
            return true;
        }

        /// <summary>The value of -testFilter on the command line (its last one), or null.</summary>
        public static string Filter(string[] args)
        {
            if (args == null) return null;
            string f = null;
            for (var i = 0; i < args.Length; i++)
            {
                var a = args[i];
                if (a == null) continue;
                if (a == "-testFilter" && i + 1 < args.Length) f = args[i + 1];
                else if (a.StartsWith("-testFilter=", StringComparison.Ordinal)) f = a.Substring("-testFilter=".Length);
            }
            return f;
        }

        /// <summary>(b) Whether the physics phase will be in class 0 <paramref name="frames"/> frames from now: the last fixed step
        /// within one step less one frame of that frame (phase &lt; fixedStep - frameStep), from the phase now (game time less the
        /// last fixed step's time, s). Always true when the frame step is not fixed (frameStep &lt;= 0).</summary>
        public static bool Class0(double phase, int frames, double fixedStep, double frameStep)
        {
            if (frameStep <= 0.0) return true;
            var ph = phase + frames * frameStep;
            ph -= Math.Floor(ph / fixedStep) * fixedStep;
            return ph < fixedStep - frameStep;
        }

        /// <summary>(b') Whether the hand-over waits another frame: before frame <paramref name="f0"/>, or not yet in class 0.</summary>
        public static bool Waits(int frame, int f0, bool class0) => frame < f0 || !class0;

        /// <summary>The deterministic regime: the gate's clock from play mode's first frame, the gate arrived by frame
        /// <paramref name="f0"/> (so its hand-over is the same frame every run) and handed over in class 0.</summary>
        public static bool Deterministic(bool fromFirstFrame, int arrived, int f0, bool class0) => fromFirstFrame && arrived <= f0 && class0;

        /// <summary>The whole cast's chunk stamp: the gate inputs' hash in the regime (as it always was), else that hash marked
        /// <see cref="Outside"/>, which no run in the regime can equal: a working check's chunks never make a verdict.</summary>
        public static string Stamp(string hash, bool deterministic) => deterministic ? hash : hash + "|" + Outside;
    }
}
