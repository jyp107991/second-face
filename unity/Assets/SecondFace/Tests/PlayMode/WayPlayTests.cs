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
    /// <summary>TEMP way pick 1 (docs/qa/picks/way1.txt; never to land): how often a hand jumps from one frame to the next in a stance that is only held, on everybody, as the arms' rule is (A) and with it going on from
    /// the way it took (M, W). Nothing is judged here: unity/test-results/way1_&lt;part&gt;.csv (a line a person, stance and arm) and way1_&lt;part&gt;_hops.csv (a line a jump).</summary>
    public class WayPlayTests
    {
        private sealed class Runner : MonoBehaviour { }
        private const float Jump = 0.03f;   // a hand that goes further than this in a sixtieth of a second, over the root, in a held stance (1.8 m/s)

        [UnityTearDown] public IEnumerator TearDown() { Time.captureDeltaTime = 0f; ArmClearance.PickWay = 0; Fighter.PickLower = false; yield return null; }

        [UnityTest, Timeout(18000000)] public IEnumerator WayWatch1() => Watch(1);
        [UnityTest, Timeout(18000000)] public IEnumerator WayWatch2() => Watch(2);

        /// <summary>Rule 6: what the arms cost a person a frame, before and after, on one machine: the cost test itself, A W W A (its own readings are in the log; its own bar is not judged here).</summary>
        [UnityTest, Timeout(7200000)]
        public IEnumerator WayCost()
        {
            LogAssert.ignoreFailingMessages = true; var read = 0;
            foreach (var arm in new[] { "A", "W", "W", "A" })
            {
                ArmClearance.PickWay = arm == "W" ? 2 : 0;
                Debug.Log($"TEMP way pick 1: the cost, arm {arm}, begins");
                var inner = new PeopleCostTests().TheArmsClearanceFitsItsShareOfTheFrame();
                while (true)
                {
                    object step;
                    try { if (!inner.MoveNext()) break; step = inner.Current; }
                    catch (AssertionException e) { Debug.Log($"TEMP way pick 1: the cost, arm {arm}: {e.Message.Trim().Replace('\n', ' ')}"); break; }
                    yield return step;
                }
                Debug.Log($"TEMP way pick 1: the cost, arm {arm}, ends"); read++;
                yield return BootTests.Clear();
            }
            ArmClearance.PickWay = 0;
            Assert.That(read, Is.EqualTo(4));
        }

        /// <summary>Rule 6, the fight: in WayCost the raiders came for its first reading alone (a fight torn down with its test still held the next one's bystanders; the game itself abandons it properly).
        /// So the fight is begun once and read in turns of 20 frames, A W W A and again, in the same fight with the same people; the first 4 frames after each change are left out.</summary>
        [UnityTest, Timeout(7200000)] public IEnumerator WayCostFight() => CostFight(new[] { 0, 1, 1, 0 }, 60, 0);
        /// <summary>Way pick 2 (docs/qa/picks/way2.txt): the same reading, four times as long, in two launches, one beginning with each arm, and a person's first 60 frames of the rule (its set-up) left out in both.</summary>
        [UnityTest, Timeout(7200000)] public IEnumerator WayCostFightA() => CostFight(new[] { 0, 1, 1, 0 }, 240, 60);
        [UnityTest, Timeout(7200000)] public IEnumerator WayCostFightW() => CostFight(new[] { 1, 0, 0, 1 }, 240, 60);
        private static IEnumerator CostFight(int[] turns, int most, int settled)
        {
            LogAssert.ignoreFailingMessages = true; Fighter.PickLower = true;   // (way pick 4: both arms on lower pick 2's R)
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
            var ms = new double[2]; var n = new long[2]; var blocks = new int[2]; var frames = 0;
            for (var b = 0; b < most && walk.Combat.Active; b++)
            {
                var arm = turns[b % 4]; ArmClearance.PickWay = arm == 1 ? 3 : 0;
                Dictionary<ArmClearance, (double Ms, int Frames)> was = null;
                for (var f = 0; f < 20 && walk.Combat.Active; f++)
                {
                    if (f == 4) { was = new(); foreach (var a in UnityEngine.Object.FindObjectsByType<ArmClearance>(FindObjectsSortMode.None)) if (a.CostFrames >= settled) was[a] = (a.CostMs, a.CostFrames); }
                    if (walk.Combat.PlayersTurn && !driving) boot.StartCoroutine(Drive());
                    yield return null; frames++;
                }
                if (was == null) break;
                double m = 0; long c = 0; foreach (var (a, w) in was) if (a != null) { m += a.CostMs - w.Ms; c += a.CostFrames - w.Frames; }
                ms[arm] += m; n[arm] += c; blocks[arm]++;
                Debug.Log($"TEMP way pick 1: the fight, block {b}, arm {(arm == 1 ? "WM" : "A")}: {(c > 0 ? m / c : 0):0.0000} ms a person a frame over {c} person-frames");
            }
            ArmClearance.PickWay = 0;
            Debug.Log($"TEMP way pick 1: the fight in all: A {ms[0] / System.Math.Max(1, n[0]):0.0000} ms ({blocks[0]} blocks, {n[0]} person-frames), W {ms[1] / System.Math.Max(1, n[1]):0.0000} ms ({blocks[1]} blocks, {n[1]} person-frames), {frames} frames");
            Assert.That(System.Math.Min(blocks[0], blocks[1]), Is.GreaterThanOrEqualTo(6), "both were read often enough");
        }

        private static IEnumerator Watch(int part)
        {
            LogAssert.ignoreFailingMessages = true; Fighter.PickLower = true;   // (way pick 4)
            var assets = AssetDatabase.LoadAssetAtPath<WorldAssets>("Assets/SecondFace/World/WorldAssets.asset");
            Assert.That(assets != null && assets.Rocketbox != null && assets.Combat != null, Is.True, "the library's people and the fight's set");
            if (Registry.Items.Count == 0)
            {
                var db = new ContentDb();
                foreach (var name in ContentDb.Registries) db.Load(name, File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "content", name + ".json")));
                Registry.Load(db);
            }
            var inv = System.Globalization.CultureInfo.InvariantCulture; string F(float x) => x.ToString("0.000", inv);
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results")); Directory.CreateDirectory(dir);
            var root = new GameObject("way pick"); var runner = root.AddComponent<Runner>();
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.transform.SetParent(root.transform);
            floor.transform.localScale = new Vector3(90f, 1f, 40f); floor.transform.position = new Vector3(0f, -0.5f, 0f); Physics.SyncTransforms();
            Time.captureDeltaTime = 1f / 60f;
            var ids = assets.Rocketbox.People.Where(e => e != null && e.Prefab != null).Select(e => e.Id).OrderBy(s => s).Where((_, i) => i % 2 == part - 1).ToArray();
            var lines = new List<string> { "arm,person,item,stance,frames,jumps_r,jumps_l,most_cm,most_side,path_r_cm,path_l_cm,spread_r_cm,spread_l_cm,need_frames" };
            var hops = new List<string> { "arm,person,item,stance,frame,side,hand_cm,elbow_cm,x0,y0,z0,x1,y1,z1,push_deg0,push_deg1,push_part0,push_part1,push_depth0,push_depth1,out_retry0,out_retry1,push_at0,push_at1,held,rest" };
            var seen = 0;
            for (var at = 0; at < ids.Length; at += 10)
            foreach (var (item, stance) in new[] { ("", "crouch"), ("w_machete", "crouch"), ("w_pistol9", "crouch"), ("w_pipe", "crouch"), ("", "stand"), ("w_machete", "stand"), ("w_pistol9", "stand") })
            foreach (var arm in new[] { "A", "WM" })
            {
                ArmClearance.PickWay = arm == "A" ? 0 : arm == "M" ? 1 : arm == "WM" ? 3 : 2;
                var row = new List<(string Id, GameObject Body, Animator A, ArmClearance C, AnimatedUnitView V)>();
                foreach (var (id, k) in ids.Skip(at).Take(10).Select((x, k) => (x, k)))
                {
                    var body = Object.Instantiate(assets.Rocketbox.Get(id), new Vector3(-31.5f + 7f * k, 0f, 0f), Quaternion.identity, root.transform); var p = RbPeople.Of(id);
                    var a = body.GetComponentInChildren<Animator>();
                    PeopleService.Animate(a, assets.Locomotion, id, p?.Male ?? false);
                    a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    row.Add((id, body, a, null, null));
                }
                for (var i = 0; i < 20; i++) yield return null;
                for (var k = 0; k < row.Count; k++)
                {
                    var (id, body, a, _, _) = row[k]; var bag = Inv.Empty(); var p = RbPeople.Of(id);
                    if (item != "") { Inv.AddItem(bag, Inv.MakeItem(item)); Inv.Equip(bag, 0); }
                    var u = new BattleUnit { C = new Combatant { Id = id, Name = id, Team = "test", Sheet = Sheet.Empty(id), Inv = bag, Ap = 8, Morale = 60 } }; u.Place(0, 0);
                    var v = CombatViews.ForBody(u, body.transform, runner, new CombatFx(root.transform), assets.Combat, !(p?.Male ?? false), theirs: false);
                    v.OnStance(stance);
                    var c = body.GetComponentInChildren<ArmClearance>(true); if (c != null) c.TraceStages = true;
                    row[k] = (id, body, a, c, v);
                }
                for (var i = 0; i < 120; i++) yield return null;
                // (this step runs after the frame's Update and before its Animators and LateUpdate: the bones are as the last frame drew them, and so are the rule's own readings)
                var was = new Vector3[row.Count, 2]; var el = new Vector3[row.Count, 2]; var lo = new Vector3[row.Count, 2]; var hi = new Vector3[row.Count, 2];
                var n = new int[row.Count, 2]; var path = new float[row.Count, 2]; var most = new float[row.Count]; var side = new string[row.Count]; var need = new int[row.Count];
                var before = new string[row.Count];
                string Now(ArmClearance c) => c == null ? ",,,,,,,,," : string.Join(",", F(c.PushDeg[0]), F(c.PushDeg[1]), c.PushPart[0], c.PushPart[1], F(c.PushDepth[0]), F(c.PushDepth[1]), F(c.OutRetryCm[0]), F(c.OutRetryCm[1]), c.DiagAt[1], c.DiagAt[5]);
                for (var f = 0; f <= 150; f++)
                {
                    for (var k = 0; k < row.Count; k++)
                    {
                        var (id, body, a, c, _) = row[k];
                        if (c != null && (c.PushDeg[0] > 0.01f || c.PushDeg[1] > 0.01f)) need[k]++;
                        for (var s = 0; s < 2; s++)
                        {
                            var h = body.transform.InverseTransformPoint(a.GetBoneTransform(s == 0 ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand).position);
                            var e = body.transform.InverseTransformPoint(a.GetBoneTransform(s == 0 ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm).position);
                            if (f == 0) { lo[k, s] = hi[k, s] = h; }
                            else
                            {
                                var d = (h - was[k, s]).magnitude; path[k, s] += d; lo[k, s] = Vector3.Min(lo[k, s], h); hi[k, s] = Vector3.Max(hi[k, s], h);
                                if (d > most[k]) { most[k] = d; side[k] = s == 0 ? "R" : "L"; }
                                if (d > Jump)
                                {
                                    n[k, s]++;
                                    if (n[k, s] <= 6) hops.Add(string.Join(",", arm, id, item == "" ? "bare" : item, stance, f, s == 0 ? "R" : "L", F(d * 100f), F((e - el[k, s]).magnitude * 100f), F(was[k, s].x), F(was[k, s].y), F(was[k, s].z), F(h.x), F(h.y), F(h.z),
                                        Now(c), c != null && c.HeldSolvedFrame >= Time.frameCount - 1 ? (c.HeldSolvedR ? "R" : "") + (c.HeldSolvedL ? "L" : "") : "-", before[k]?.Replace(',', ';')));
                                }
                            }
                            was[k, s] = h; el[k, s] = e;
                        }
                        before[k] = Now(c);
                    }
                    yield return null;
                }
                for (var k = 0; k < row.Count; k++)
                {
                    seen++;
                    lines.Add(string.Join(",", arm, row[k].Id, item == "" ? "bare" : item, stance, 150, n[k, 0], n[k, 1], F(most[k] * 100f), side[k] ?? "-", F(path[k, 0] * 100f), F(path[k, 1] * 100f),
                        F((hi[k, 0] - lo[k, 0]).magnitude * 100f), F((hi[k, 1] - lo[k, 1]).magnitude * 100f), need[k]));
                    row[k].V?.OnEnd(); Object.Destroy(row[k].Body);
                }
                File.WriteAllLines(Path.Combine(dir, $"way1_{part}.csv"), lines); File.WriteAllLines(Path.Combine(dir, $"way1_{part}_hops.csv"), hops);
                yield return null;
            }
            Object.Destroy(root); ArmClearance.PickWay = 0;
            Assert.That(seen, Is.GreaterThan(0), "nobody was watched");
            Debug.Log($"TEMP way pick 1: part {part}, {seen} stances watched, {hops.Count - 1} jumps written");
        }
    }
}
#endif
