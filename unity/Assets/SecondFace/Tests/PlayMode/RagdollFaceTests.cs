using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Game.People;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SecondFace.Tests
{
    /// <summary>
    /// A person knocked down and up again keeps their face: the get-up's blend may correct only the bones the Animator writes. The face's
    /// bones (jaw, lips, nose, lids) are in no avatar's map, so a blend that takes them corrects its own last correction and leaves them
    /// centimetres off the head for good (found 2026-12-22 in a fight trial's pictures).
    /// </summary>
    public class RagdollFaceTests
    {
        public static readonly string[] People = { "Business_Female_03", "Female_Adult_02", "Female_Adult_11", "Sports_Male_04", "Medical_Male_01", "Business_Male_02" };
        private readonly List<GameObject> _made = new();

        [TearDown]
        public void Clear() { foreach (var g in _made) if (g != null) Object.Destroy(g); _made.Clear(); }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheFaceStaysOnItsHeadThroughAFallAndAGetUp()
        {
            var off = new List<(string who, float cm, float deg, string bone)>();
            yield return Falls(_made, off, null);
            if (off.Count == 0) { Assert.Ignore("the cast's prefabs or the locomotion controller are not built"); yield break; }
            foreach (var (who, cm, deg, bone) in off)
            {
                Assert.That(cm, Is.LessThan(0.1f), $"{who}: {bone} off its place on the body after the get-up (cm)");
                Assert.That(deg, Is.LessThan(1f), $"{who}: {bone} turned on the body after the get-up (degrees)");
            }
        }

        /// <summary>Everyone falls from a push to the chest, lies, gets up and stands; how far the bones the avatar does not map are then off
        /// their place on their parents (the worst of each person). <paramref name="shot"/>: called before the fall and after the get-up.</summary>
        public static IEnumerator Falls(List<GameObject> made, List<(string who, float cm, float deg, string bone)> off, System.Action<string, List<Animator>> shot)
        {
#if UNITY_EDITOR
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/SecondFace/People/Locomotion.controller");
#else
            RocketboxCatalog cat = null; RuntimeAnimatorController controller = null;
#endif
            if (cat == null || controller == null) yield break;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); made.Add(floor);
            floor.name = "floor"; floor.transform.localScale = new Vector3(40f, 0.2f, 12f); floor.transform.position = new Vector3(0f, -0.1f, 0f);
            var all = new List<Animator>(); var falls = new List<Ragdoll>(); var was = new List<List<(Transform t, Vector3 p, Quaternion r)>>();
            for (var i = 0; i < People.Length; i++)
            {
                var prefab = cat.Get(People[i]); if (prefab == null) continue;
                var go = Object.Instantiate(prefab, new Vector3((i - 2.5f) * 3f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f)); made.Add(go); go.name = People[i];
                var a = go.GetComponentInChildren<Animator>();
                a.runtimeAnimatorController = controller; a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                all.Add(a); falls.Add(a.gameObject.AddComponent<Ragdoll>());
            }
            for (var t = 0f; t < 0.5f; t += Time.deltaTime) yield return null;
            foreach (var a in all)
            {
                var hips = a.GetBoneTransform(HumanBodyBones.Hips); var mapped = new HashSet<Transform>();
                for (var b = HumanBodyBones.Hips; b < HumanBodyBones.LastBone; b++) if (a.GetBoneTransform(b) is { } m) mapped.Add(m);
                was.Add(hips.GetComponentsInChildren<Transform>().Where(t => !mapped.Contains(t) && t.GetComponent<Renderer>() == null).Select(t => (t, t.localPosition, t.localRotation)).ToList());
            }
            shot?.Invoke("before", all);
            for (var i = 0; i < all.Count; i++) falls[i].Fall(all[i].transform.TransformDirection(new Vector3(0f, 8f, -55f)), all[i].GetBoneTransform(HumanBodyBones.Chest).position);
            for (var t = 0f; t < 3f; t += Time.deltaTime) yield return null;
            foreach (var f in falls) f.StandUp();
            for (var t = 0f; t < 1.5f; t += Time.deltaTime) yield return null;
            Assert.That(falls.Any(f => f.Fallen || f.Blending), Is.False, "everyone up, the blend over");
            for (var i = 0; i < all.Count; i++)
            {
                float cm = 0f, deg = 0f; var bone = "";
                foreach (var (t, p, r) in was[i])
                {
                    var d = t.parent.TransformVector(t.localPosition - p).magnitude * 100f; var q = Quaternion.Angle(t.localRotation, r);
                    if (d > cm) { cm = d; bone = t.name; }
                    if (q > deg) { deg = q; if (cm <= 0f) bone = t.name; }
                }
                off.Add((all[i].name, cm, deg, bone));
                Debug.Log($"ragdoll_face: {all[i].name}: {was[i].Count} bones the avatar does not map, the worst {cm:0.00} cm off its place ({bone}), {deg:0.0} deg turned");
            }
            shot?.Invoke("after", all);
        }
    }
}
