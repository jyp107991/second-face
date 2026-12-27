using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Npc;
using SecondFace.Game.People;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SecondFace.Tests
{
    /// <summary>TEMP (docs/qa/picks/hair1.txt rule 2; never to land): the five people named there in three outfits, their chests from four sides
    /// near by and their whole bodies from the game's camera.</summary>
    [Category("Heavy")]
    public class HemsSeenTests
    {
        private static readonly string[][] Fives =
        {
            new[] { "Female_Adult_02", "Female_Adult_03", "Female_Adult_08", "Female_Adult_12", "Female_Adult_14" },
            new[] { "Female_Adult_15", "Business_Female_02", "Sports_Female_02", "Male_Adult_09", "Medical_Female_02" },
            new[] { "cap_Military_Male_03n", "Construction_Male_03", "Medical_Female_03", "Medical_Male_02", "Male_Adult_10" },
        };
        private static readonly (string Name, string[] Layers)[] Worn =
        {
            ("vest", new[] { "cargo", "boots", "gaiter", "vest", "straps", "belt" }),
            ("jacket", new[] { "cargo", "boots", "gaiter", "bomber", "belt" }),
            ("gaiter", new[] { "cargo", "boots", "gaiter", "belt" }),
        };

        [UnityTest, Timeout(1800000)]
        public IEnumerator FivePeopleInThreeOutfits()
        {
#if UNITY_EDITOR
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var assets = AssetDatabase.LoadAssetAtPath<WorldAssets>("Assets/SecondFace/World/WorldAssets.asset");
            Assert.That(cat != null && assets != null && assets.Locomotion != null, Is.True, "the people and their motions are built");
            if (Object.FindAnyObjectByType<SecondFace.Game.Bootstrap>() != null) yield return BootTests.Clear();
            foreach (var other in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) { other.enabled = false; other.tag = "Untagged"; }
            foreach (var other in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) other.enabled = false;
            var root = new GameObject("hems"); var sun = new GameObject("sun").AddComponent<Light>(); sun.transform.SetParent(root.transform);
            sun.type = LightType.Directional; sun.intensity = 1.6f; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(42f, 150f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.58f);
            var cam = new GameObject("cam") { tag = "MainCamera" }.AddComponent<Camera>(); cam.transform.SetParent(root.transform);
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.72f, 0.76f, 0.8f); cam.nearClipPlane = 0.1f; cam.farClipPlane = 60f;
            for (var g = 0; g < Fives.Length; g++)
            {
            var people = Fives[g].Select(id => cat.People.FirstOrDefault(e => e != null && e.Id == id)).ToList();
            Assert.That(people.All(e => e != null && e.Prefab != null), Is.True, "the five are in the catalogue");
            foreach (var (worn, layers) in Worn)
            {
                var made = new List<GameObject>();
                for (var i = 0; i < people.Count; i++)
                {
                    var e = people[i]; var p = RbPeople.Of(e.Id); var go = Object.Instantiate(e.Prefab, root.transform); made.Add(go);
                    go.transform.SetPositionAndRotation(new Vector3((i - 2f) * 0.8f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
                    var d = RbPeople.DyesFor(p, "hems_" + e.Id, "settler", null); d.Layers = layers; RbDress.Apply(go, d);
                    var a = go.GetComponentInChildren<Animator>(); a.runtimeAnimatorController = assets.Locomotion; a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                }
                foreach (var (side, yaw) in new[] { ("front", 180f), ("slant", 225f), ("side", 270f), ("back", 0f) })
                {
                    foreach (var go in made) go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    for (var i = 0; i < 8; i++) yield return null;
                    // near by: from the belt to over the head, 640 points a metre
                    var near = Quaternion.Euler(20f, 0f, 0f); cam.fieldOfView = 6.2f; cam.transform.SetPositionAndRotation(new Vector3(0f, 1.32f, 0f) - near * Vector3.forward * 12f, near);
                    yield return ScreenshotTests.Capture($"hair{g}_{worn}_{side}_near", 2560, 832);
                    var far = Quaternion.Euler(48f, 0f, 0f); cam.fieldOfView = 9f; cam.transform.SetPositionAndRotation(new Vector3(0f, 0.95f, 0f) - far * Vector3.forward * 12f, far);
                    yield return ScreenshotTests.Capture($"hair{g}_{worn}_{side}_game", 2560, 1140);
                }
                foreach (var go in made) Object.Destroy(go);
                yield return null;
            }
            }
            Object.Destroy(root);
#else
            Assert.Ignore("editor only");
            yield break;
#endif
        }
    }
}
