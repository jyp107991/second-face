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
using SecondFace.Game.Fighting;
using SecondFace.Game.People;
using SecondFace.Game.Play;
using SecondFace.Game.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>
    /// While no time passes (the pause page, camp, photo mode, a picture) people keep the pose last drawn, and go on from it after
    /// (<see cref="Standstill"/>). To 2026-12-26 their feet and hips fell back to the raw recording's.
    /// </summary>
    public class StandstillTests
    {
        private sealed class Runner : MonoBehaviour { }
        private const float Moved = 0.0005f;   // half a millimetre: the same pose

        [UnityTearDown] public IEnumerator TearDown() { Time.timeScale = 1f; Time.captureDeltaTime = 0f; yield return null; }

        private static Vector3[] Pose(Animator a) => a.GetComponentsInChildren<Transform>().Select(t => t.position).ToArray();
        private static float Most(Vector3[] a, Vector3[] b) => a.Zip(b, (x, y) => (x - y).magnitude).Max();
        private static string Which(Animator a, Vector3[] x, Vector3[] y)
        {
            var k = 0; for (var i = 1; i < x.Length; i++) if ((x[i] - y[i]).sqrMagnitude > (x[k] - y[k]).sqrMagnitude) k = i;
            return a.GetComponentsInChildren<Transform>()[k].name;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator PeopleKeepTheirPoseWhileNoTimePasses()
        {
            var assets = AssetDatabase.LoadAssetAtPath<WorldAssets>("Assets/SecondFace/World/WorldAssets.asset");
            Assert.That(assets != null && assets.Rocketbox != null && assets.Combat != null, Is.True, "the library's people and the fight's set");
            if (Registry.Items.Count == 0)
            {
                var db = new ContentDb();
                foreach (var name in ContentDb.Registries) db.Load(name, File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "content", name + ".json")));
                Registry.Load(db);
            }
            var root = new GameObject("standstill test"); var runner = root.AddComponent<Runner>();
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.transform.SetParent(root.transform);
            floor.transform.localScale = new Vector3(40f, 1f, 40f); floor.transform.position = new Vector3(0f, -0.5f, 0f); Physics.SyncTransforms();
            Time.captureDeltaTime = 1f / 60f;
            var wrong = new List<string>();
            // (two who stand about, and three in a fight's stances: crouched bare-handed, on guard with a club, down with a rifle)
            // (each twice: first with no pause at all, so that a quick move of its own is not taken for a jump out of the pause)
            var free = new Dictionary<string, float>();
            foreach (var pause in new[] { false, true })
            foreach (var (id, item, stance) in new[] { ("Female_Adult_11", null, null), ("Male_Adult_05", null, null), ("Female_Adult_11", "", "crouch"), ("Male_Adult_05", "w_pipe", "stand"), ("Female_Adult_04", "w_carbine556", "crouch") })
            {
                var prefab = assets.Rocketbox.Get(id); Assert.That(prefab, Is.Not.Null, id);
                var body = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity, root.transform); var p = RbPeople.Of(id);
                var a = body.GetComponentInChildren<Animator>();
                PeopleService.Animate(a, assets.Locomotion, id, p?.Male ?? false);
                a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                for (var i = 0; i < 60; i++) yield return null;
                AnimatedUnitView view = null;
                if (stance != null)
                {
                    var inv = Inv.Empty();
                    if (item != "") { Inv.AddItem(inv, Inv.MakeItem(item)); Inv.Equip(inv, 0); }
                    var u = new BattleUnit { C = new Combatant { Id = id, Name = id, Team = "test", Sheet = Sheet.Empty(id), Inv = inv, Ap = 8, Morale = 60 } }; u.Place(0, 0);
                    view = CombatViews.ForBody(u, body.transform, runner, new CombatFx(root.transform), assets.Combat, !(p?.Male ?? false), theirs: false);
                    view.OnStance(stance);
                    for (var i = 0; i < 90; i++) yield return null;
                }
                var who = $"{id} {(stance == null ? "at ease" : $"{stance} with {(item == "" ? "bare hands" : item)}")}";
                // (a test's step runs after the frame's Update and before its Animators: the bones are as the last frame drew them)
                yield return null;
                var before = Pose(a); var at = Enumerable.Range(0, a.layerCount).Select(l => a.GetCurrentAnimatorStateInfo(l)).ToArray();
                if (pause) Time.timeScale = 0f;
                yield return null;   // (the frame that was under way when the time stopped: time still ran in it)
                var stopped = Pose(a); at = Enumerable.Range(0, a.layerCount).Select(l => a.GetCurrentAnimatorStateInfo(l)).ToArray();
                var most = 0f;
                for (var i = 0; pause && i < 10; i++) { yield return null; most = Mathf.Max(most, Most(stopped, Pose(a))); }
                if (most > Moved) wrong.Add($"{who}: moved {most * 100f:0.00} cm while no time passed");
                var step = Most(before, stopped);
                Time.timeScale = 1f;
                if (pause) yield return null;   // (no time passed in the frame it was set in)
                for (var l = 0; l < a.layerCount; l++)
                {
                    var now = a.GetCurrentAnimatorStateInfo(l);
                    if (now.shortNameHash != at[l].shortNameHash) wrong.Add($"{who}: layer {l} in another state after");
                }
                var was = Pose(a); var jump = 0f; var where = "";
                for (var i = 0; i < 10; i++) { yield return null; var next = Pose(a); var far = Most(was, next); if (far > jump) { jump = far; where = $"{Which(a, was, next)}, frame {i + 1}"; } was = next; }
                if (!a.enabled) wrong.Add($"{who}: the Animator still off after");
                if (!pause) free[who] = jump;
                else if (jump > Mathf.Max(0.02f, 1.5f * free[who])) wrong.Add($"{who}: {where} jumped {jump * 100f:0.0} cm in one frame when time ran on ({free[who] * 100f:0.0} cm with no pause)");
                Debug.Log(System.FormattableString.Invariant($"STANDSTILL {(pause ? "paused" : "no pause")} {who}: {most * 100f:0.000} cm while no time passed; a frame before {step * 100f:0.00} cm, after {jump * 100f:0.00} cm ({where})"));
                view?.OnEnd(); Object.Destroy(body);
                yield return null;
            }
            Object.Destroy(root);
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator ABodyMadeWhileNoTimePassesIsStillPosed()
        {
            var assets = AssetDatabase.LoadAssetAtPath<WorldAssets>("Assets/SecondFace/World/WorldAssets.asset");
            Assert.That(assets != null && assets.Rocketbox != null, Is.True, "the library's people");
            Time.timeScale = 0f;
            yield return null; yield return null;
            var body = Object.Instantiate(assets.Rocketbox.Get("Male_Adult_05")); var a = body.GetComponentInChildren<Animator>();
            var bind = Pose(a);
            PeopleService.Animate(a, assets.Locomotion, "Male_Adult_05", true);
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            for (var i = 0; i < 5; i++) yield return null;
            var most = Most(bind, Pose(a)); var on = a.enabled;
            Object.Destroy(body);
            Assert.That(on, Is.True, "its Animator has written nothing yet: not to be switched off");
            Assert.That(most, Is.GreaterThan(0.1f), "it stands in its bind pose");
        }
    }
}
#endif
