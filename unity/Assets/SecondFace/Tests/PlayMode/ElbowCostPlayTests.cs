#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Combat;
using SecondFace.Core.Content;
using SecondFace.Core.Inventory;
using SecondFace.Core.Npc;
using SecondFace.Core.Stats;
using SecondFace.Game;
using SecondFace.Game.Fighting;
using SecondFace.Game.People;
using SecondFace.Game.Play;
using SecondFace.Game.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>TEMP elbow pick 1 (docs/qa/picks/elbow1.txt, rule 5; never to land): what the arms' rule costs in a fight with the held elbow as in batch 3 (T) and with it looking to 75 degrees and keeping its plane (K).
    /// Read as way pick 2's: 240 turns of 20 frames in one fight, T K K T, the first 4 of each left out and a person's first 60 in the rule; two launches, one beginning with each arm.</summary>
    public class ElbowCostPlayTests
    {
        [UnityTearDown] public IEnumerator TearDown() { ArmClearance.PickKeep = false; ArmClearance.PickThigh = 0f; yield return null; }
        [UnityTest, Timeout(7200000)] public IEnumerator ElbowCostFightT() => CostFight(new[] { 0, 1, 1, 0 }, 240, 60);
        [UnityTest, Timeout(7200000)] public IEnumerator ElbowCostFightK() => CostFight(new[] { 1, 0, 0, 1 }, 240, 60);
        private static IEnumerator CostFight(int[] turns, int most, int settled)
        {
            LogAssert.ignoreFailingMessages = true;
            Bootstrap boot = null;
            yield return PartyTests.Boot(b => boot = b);
            var walk = boot.Walkabout; var g = walk.Game; var town = walk.People.Town("shale");
            var plaza = boot.Stage.Marker("shale", "spot", "plaza").transform.position;
            UnityEngine.AI.NavMesh.SamplePosition(plaza, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas);
            walk.Walker.Agent.Warp(hit.position); boot.Stage.Clock.SetHour(12);
            yield return BootTests.TownSettled(() => town.People.Count, "Shale at noon");
            g.SetFlag("tribute_day", true); walk.Settle();
            Townsperson raider = null; var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 60f && (raider = walk.People.StandingPeople.FirstOrDefault(p => p != null && p.Def != null && p.Def.Id == "npc_rd_t1")) == null) { PartyTests.Quiet(walk); yield return null; }
            Assert.That(raider, Is.Not.Null, "the raiders came to the town");
            var near = raider.transform.position + (walk.Walker.transform.position - raider.transform.position).normalized * 9f;
            if (UnityEngine.AI.NavMesh.SamplePosition(near, out var nh, 4f, UnityEngine.AI.NavMesh.AllAreas)) walk.Walker.Agent.Warp(nh.position);
            g.SetFlag("tribute_fight", true); walk.Settle(); t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 60f && !walk.Combat.Active) { PartyTests.Quiet(walk); if (!walk.Busy) walk.Combat.Check(true); yield return null; }
            Assert.That(walk.Combat.Active, Is.True, "the fight began");
            var driving = false; IEnumerator Drive() { driving = true; yield return walk.Combat.PlayerTurnByAi(); driving = false; }
            ArmClearance.PickThigh = 0.009f; var held = new long[2]; var ms = new double[2]; var n = new long[2]; var blocks = new int[2]; var frames = 0;
            for (var b = 0; b < most && walk.Combat.Active; b++)
            {
                var arm = turns[b % 4]; ArmClearance.PickKeep = arm == 1;
                Dictionary<ArmClearance, (double Ms, int Frames)> was = null;
                for (var f = 0; f < 20 && walk.Combat.Active; f++)
                {
                    if (f == 4) { was = new(); foreach (var a in UnityEngine.Object.FindObjectsByType<ArmClearance>(FindObjectsSortMode.None)) if (a.CostFrames >= settled) was[a] = (a.CostMs, a.CostFrames); }
                    if (walk.Combat.PlayersTurn && !driving) boot.StartCoroutine(Drive());
                    yield return null; frames++;
                    if (was != null) foreach (var a in was.Keys) if (a != null && a.HeldSolvedFrame >= Time.frameCount - 1) held[arm] += (a.HeldSolvedL ? 1 : 0) + (a.HeldSolvedR ? 1 : 0);
                }
                if (was == null) break;
                double m = 0; long c = 0; foreach (var (a, w) in was) if (a != null) { m += a.CostMs - w.Ms; c += a.CostFrames - w.Frames; }
                ms[arm] += m; n[arm] += c; blocks[arm]++;
                Debug.Log($"TEMP elbow pick 1: the fight, block {b}, arm {(arm == 1 ? "K" : "T")}: {(c > 0 ? m / c : 0):0.0000} ms a person a frame over {c} person-frames");
            }
            ArmClearance.PickKeep = false; ArmClearance.PickThigh = 0f;
            Debug.Log($"TEMP elbow pick 1: the fight in all: T {ms[0] / System.Math.Max(1, n[0]):0.0000} ms ({blocks[0]} blocks, {n[0]} person-frames, {held[0]} held arms), K {ms[1] / System.Math.Max(1, n[1]):0.0000} ms ({blocks[1]} blocks, {n[1]} person-frames, {held[1]} held arms), {frames} frames");
            Assert.That(System.Math.Min(blocks[0], blocks[1]), Is.GreaterThanOrEqualTo(6), "both were read often enough");
        }
    }
}
#endif
