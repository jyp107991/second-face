using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace SecondFace.Tests
{
    /// <summary>
    /// The motion gate's clock and deterministic regime (<see cref="GateClock"/>; docs/PEOPLE_MOTION.md §1.9): which launches run on
    /// the gate's clock, the physics phase's class at the gate's first measured frame, the hand-over frame, the regime, and the
    /// stamp that keeps a run outside the regime from ever making a verdict. Pure: no person is made, no clock is changed.
    /// </summary>
    public class GateClockTests
    {
        private static string[] Launch(params string[] tail) =>
            new[] { "/opt/unity/Editor/Unity", "-batchmode", "-projectPath", "/p/unity", "-runTests", "-testPlatform", "playmode" }.Concat(tail).ToArray();

        [Test]
        public void OnlyALaunchOfTheGatesOwnEntriesRunsOnTheGatesClock()
        {
            // the gate's entries, alone or together, in either form of the name and of the flag
            Assert.That(GateClock.Arms(Launch("-testFilter", "SecondFace.Tests.HumanMotionGateTests.PickedPeopleStandAndMove")), Is.True);
            Assert.That(GateClock.Arms(Launch("-testFilter", "SecondFace.Tests.HumanMotionGateTests.EveryPersonStandsAndMovesLikePeople")), Is.True);
            Assert.That(GateClock.Arms(Launch("-testFilter", "HumanMotionGateTests.PeopleStandAndMoveLikePeople")), Is.True);
            Assert.That(GateClock.Arms(Launch("-testFilter=SecondFace.Tests.HumanMotionGateTests.PeopleStandAndMoveLikePeople")), Is.True);
            Assert.That(GateClock.Arms(Launch("-testFilter", "SecondFace.Tests.HumanMotionGateTests.PeopleStandAndMoveLikePeople;SecondFace.Tests.HumanMotionGateTests.EveryPersonStandsAndMovesLikePeople")), Is.True);
            Assert.That(GateClock.Arms(Launch("-testFilter", "SecondFace.Tests.HumanMotionGateTests.EveryPersonPart8")), Is.True);
            Assert.That(GateClock.Arms(Launch("-testFilter", "SecondFace.Tests.HumanMotionGateTests.EveryPersonPart9")), Is.True);
            // CI's run (every test but the heavy ones) and a run of everything: no filter
            Assert.That(GateClock.Arms(Launch("-testCategory", "!Heavy")), Is.False);
            Assert.That(GateClock.Arms(Launch()), Is.False);
            // not a command-line test run (Play in the editor, the editor's test window)
            Assert.That(GateClock.Arms(new[] { "/opt/unity/Editor/Unity", "-projectPath", "/p/unity", "-testFilter", "SecondFace.Tests.HumanMotionGateTests.PickedPeopleStandAndMove" }), Is.False);
            // the gate's whole class (its other tests beside the gate), another test beside the gate, a pattern, another test
            Assert.That(GateClock.Arms(Launch("-testFilter", "SecondFace.Tests.HumanMotionGateTests")), Is.False);
            Assert.That(GateClock.Arms(Launch("-testFilter", "SecondFace.Tests.HumanMotionGateTests.PickedPeopleStandAndMove;SecondFace.Tests.PeopleMotionTests")), Is.False);
            Assert.That(GateClock.Arms(Launch("-testFilter", "SecondFace.Tests.GateClockTests;SecondFace.Tests.HumanMotionGateTests.PeopleStandAndMoveLikePeople")), Is.False);
            Assert.That(GateClock.Arms(Launch("-testFilter", "HumanMotionGateTests.*")), Is.False);
            Assert.That(GateClock.Arms(Launch("-testFilter", "SecondFace.Tests.HumanMotionGateTests.FeetCloseUp")), Is.False);
            Assert.That(GateClock.Arms(Launch("-testFilter", "")), Is.False);
            Assert.That(GateClock.Arms(Launch("-testFilter")), Is.False);
            Assert.That(GateClock.Arms(null), Is.False);
            Assert.That(GateClock.Filter(Launch("-testFilter", "a;b", "-testResults", "r.xml")), Is.EqualTo("a;b"));
            Assert.That(GateClock.Filter(Launch("-testCategory", "!Heavy")), Is.Null);
        }

        [Test]
        public void ThisLaunchIsNotOnTheGatesClock()
        {
            // a launch that runs this test names more than the gate's entries: the clock was not set from its first frame
            Assert.That(GateClock.Arms(Environment.GetCommandLineArgs()), Is.False);
            Assert.That(GateClock.FromFirstFrame, Is.False);
        }

        // the phase at frame m on the gate's clock (game time m/60 s, the fixed step 1/50 s: six frames are five fixed steps), with the
        // small drift of float time the runs showed (3.3337 ms for 3.3333)
        private static double PhaseAt(int m) => (5 * m % 6) / 300.0 + 1e-7;

        [Test]
        public void ThePhaseIsInClassZeroEverySixthFrame()
        {
            for (var m = 0; m < 600; m++)
                Assert.That(GateClock.Class0(PhaseAt(m), 133, 0.02, 1.0 / 60.0), Is.EqualTo((m + 133) % 6 == 0), $"frame {m}");
            // the runs' own float steps (fixedDeltaTime 0.02f, captureDeltaTime 1f/60f) give the same classes
            for (var m = 0; m < 600; m++)
                Assert.That(GateClock.Class0(PhaseAt(m), 133, (double)0.02f, (double)(1f / 60f)), Is.EqualTo((m + 133) % 6 == 0), $"frame {m} (float steps)");
            // a frame step that is not fixed: no class to wait for
            Assert.That(GateClock.Class0(0.013, 133, 0.02, 0.0), Is.True);
        }

        // the hand-over as HumanMotionGateTests.Fixed() makes it: from the frame the gate arrived at, one frame a time while it waits
        private static int HandOver(int arrived, int f0 = 60, int first = 133)
        {
            var frame = arrived;
            for (var w = 0; w < f0 + 6 && GateClock.Waits(frame, f0, GateClock.Class0(PhaseAt(frame), first, 0.02, 1.0 / 60.0)); w++) frame++;
            return frame;
        }

        [Test]
        public void EveryArrivalByF0HandsOverAtTheSameFrame()
        {
            // the runs: arrived at frame 14, hand-over at frame 65, phase 3.33 ms, class 0 at +133
            Assert.That(HandOver(14), Is.EqualTo(65));
            Assert.That(PhaseAt(65) * 1000.0, Is.EqualTo(10.0 / 3.0).Within(1e-3));
            for (var a = 0; a <= 60; a++)
            {
                var h = HandOver(a);
                Assert.That(h, Is.EqualTo(65), $"arrived at {a}");
                Assert.That(GateClock.Deterministic(true, a, 60, GateClock.Class0(PhaseAt(h), 133, 0.02, 1.0 / 60.0)), Is.True, $"arrived at {a}");
            }
            // later than F0 (a slow load, or the gate not first in its launch): the hand-over depends on the arrival, outside the regime
            Assert.That(HandOver(61), Is.EqualTo(65));
            Assert.That(HandOver(66), Is.EqualTo(71));
            Assert.That(HandOver(200), Is.EqualTo(203));
            foreach (var a in new[] { 61, 66, 200 })
                Assert.That(GateClock.Deterministic(true, a, 60, true), Is.False, $"arrived at {a}");
        }

        [Test]
        public void TheRegimeNeedsTheClockTheFrameAndTheClass()
        {
            Assert.That(GateClock.Deterministic(true, 14, 60, true), Is.True);
            Assert.That(GateClock.Deterministic(true, 60, 60, true), Is.True);
            Assert.That(GateClock.Deterministic(false, 14, 60, true), Is.False);   // not a gate launch: no clock from the first frame
            Assert.That(GateClock.Deterministic(true, 61, 60, true), Is.False);    // arrived after F0
            Assert.That(GateClock.Deterministic(true, 14, 60, false), Is.False);   // the wait ran out before class 0
            Assert.That(GateClock.Waits(59, 60, true), Is.True);
            Assert.That(GateClock.Waits(60, 60, false), Is.True);
            Assert.That(GateClock.Waits(60, 60, true), Is.False);
        }

        [Test]
        public void AWorkingChecksChunksNeverMakeAVerdict()
        {
            Assert.That(GateClock.Stamp("p|m", true), Is.EqualTo("p|m"));   // in the regime: the stamp it always was
            var outside = GateClock.Stamp("p|m", false);
            Assert.That(outside, Is.Not.EqualTo("p|m"));
            Assert.That(outside, Does.Contain(GateClock.Outside));
            var batches = new[] { new[] { "a", "b" }, new[] { "c" } };
            HumanMotionGateTests.Chunks.Result R(string hash, string[] ids) => new() { Hash = hash, Ids = ids, Measured = 10 * ids.Length, Failures = new List<string>() };
            // a verdict run never takes a working check's chunks, whole or in part
            Assert.That(HumanMotionGateTests.Chunks.Assemble(batches, new[] { R(outside, batches[0]), R(outside, batches[1]) }, "p|m").ToRun, Is.EqualTo(new[] { 0, 1 }));
            Assert.That(HumanMotionGateTests.Chunks.Assemble(batches, new[] { R("p|m", batches[0]), R(outside, batches[1]) }, "p|m").Complete, Is.False);
            // a working check assembles its own chunks under its own stamp, as a verdict run does under the hash
            Assert.That(HumanMotionGateTests.Chunks.Assemble(batches, new[] { R(outside, batches[0]), R(outside, batches[1]) }, outside).Complete, Is.True);
        }
    }
}
