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
    /// <summary>
    /// What is worn has the folds, seams and pockets of the clothes it was cut from (<see cref="RbLayerSet.Layer.Sewn"/>, V214). Everybody's garments
    /// are asked whether they know them; then fourteen people in two outfits that between them hold every garment, without beside with, at the
    /// game's closest (OrbitRig.MinDistance, its lens) and nearer still. To be looked at: cloth and no padded shell; no lettering, buckle or stripe
    /// of light come through from under it; the garment's edge.
    /// </summary>
    public class GarmentClothTests
    {
        private static readonly string[][] Outfits =
        {
            new[] { "cargo", "boots", "gaiter", "vest", "straps", "belt", "wraps", "shins" },
            new[] { "cargo", "boots", "bomber", "belt", "wraps", "cape" },
        };
        private static readonly string[] Shown =
        {
            "Construction_Male_05", "Female_Adult_15", "Male_Adult_07", "Construction_Male_07", "Business_Male_05", "Female_Adult_08", "cap_Fire_Male_07n",
            "cap_Police_Male_01n", "Medical_Female_02", "Sports_Female_02", "Wood_Male_01", "Male_Adult_10", "Female_Adult_01", "Business_Female_02",
        };
        private static readonly int SewOn = Shader.PropertyToID("_SewOn");

        [UnityTest, Timeout(1800000)]
        public IEnumerator GarmentsHaveTheFoldsOfWhatTheyWereCutFrom()
        {
#if UNITY_EDITOR
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var assets = AssetDatabase.LoadAssetAtPath<WorldAssets>("Assets/SecondFace/World/WorldAssets.asset");
            Assert.That(cat != null && assets != null && assets.Locomotion != null, Is.True, "the people and their motions are built");
            if (Object.FindAnyObjectByType<SecondFace.Game.Bootstrap>() != null) yield return BootTests.Clear();
            foreach (var other in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) { other.enabled = false; other.tag = "Untagged"; }
            foreach (var other in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) other.enabled = false;
            var root = new GameObject("cloth"); var sun = new GameObject("sun").AddComponent<Light>(); sun.transform.SetParent(root.transform);
            sun.type = LightType.Directional; sun.intensity = 1.6f; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(42f, 150f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.58f);
            var cam = new GameObject("cam") { tag = "MainCamera" }.AddComponent<Camera>(); cam.transform.SetParent(root.transform);
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.72f, 0.76f, 0.8f); cam.nearClipPlane = 0.1f; cam.farClipPlane = 60f;

            var people = cat.People.Where(e => e != null && e.Prefab != null && RbPeople.Of(e.Id) != null).ToList(); var bare = new List<string>(); var asked = 0;
            foreach (var e in people)
            {
                var set = e.Prefab.GetComponentInChildren<RbLayerSet>(true); if (set == null) { bare.Add(e.Id); continue; }
                foreach (var l in set.Layers.Values) { asked++; if (!l.Sewn && l.Mesh.vertexCount > 0) bare.Add($"{e.Id} {l.Id}"); }
            }
            var row = Shown.Select(id => people.FirstOrDefault(e => e.Id == id)).ToList();
            Assert.That(row, Has.None.Null, "somebody of the row is not in the catalogue");
            var mpb = new MaterialPropertyBlock(); var off = 0; var on = 0;
            for (var sheet = 0; sheet * 4 < row.Count; sheet++)
                for (var o = 0; o < Outfits.Length; o++)
                {
                    var four = row.Skip(sheet * 4).Take(4).ToList(); var made = new List<GameObject>();
                    for (var i = 0; i < four.Count * 2; i++)
                    {
                        var e = four[i / 2]; var p = RbPeople.Of(e.Id); var go = Object.Instantiate(e.Prefab, root.transform); made.Add(go);
                        go.transform.SetPositionAndRotation(new Vector3((i - 3.5f) * 0.9f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
                        var d = RbPeople.DyesFor(p, "cloth_" + e.Id, p.Roles?.FirstOrDefault() ?? "settler", null); d.Layers = Outfits[o]; RbDress.Apply(go, d);
                        foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                        {
                            if (!r.name.StartsWith("layer_")) continue;
                            r.GetPropertyBlock(mpb);
                            if (i % 2 == 0) { mpb.SetFloat(SewOn, 0f); r.SetPropertyBlock(mpb); off++; } else if (mpb.GetFloat(SewOn) > 0.5f) on++;
                        }
                        var a = go.GetComponentInChildren<Animator>(); a.runtimeAnimatorController = assets.Locomotion; a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    }
                    for (var i = 0; i < 6; i++) yield return null;
                    foreach (var (side, yaw) in new[] { ("front", 0f), ("back", 180f) })
                    {
                        cam.fieldOfView = 28f; var rot = Quaternion.Euler(38f, yaw, 0f);
                        cam.transform.SetPositionAndRotation(new Vector3(0f, 0.95f, 0f) - rot * Vector3.forward * SecondFace.Game.Play.OrbitRig.MinDistance, rot);
                        yield return ScreenshotTests.Capture($"cloth_{o}_{sheet}_{side}_game", 2560, 1080);
                        cam.fieldOfView = 13f; rot = Quaternion.Euler(20f, yaw, 0f);
                        for (var half = 0; half < 2; half++)
                        {
                            if (four.Count <= half * 2) continue;
                            cam.transform.SetPositionAndRotation(new Vector3(half * 3.6f - 1.8f, 1.0f, 0f) - rot * Vector3.forward * 8f, rot);
                            yield return ScreenshotTests.Capture($"cloth_{o}_{sheet}_{side}_near{half}", 2400, 1200);
                        }
                    }
                    foreach (var go in made) Object.Destroy(go);
                    yield return null;
                }
            Object.Destroy(root);
            Debug.Log($"GarmentCloth: {people.Count} people, {asked} garments asked, {bare.Count} know nothing; {on} worn with, {off} without");
            Assert.That(asked, Is.GreaterThan(700), "hardly anybody's garments were asked");
            Assert.That(bare, Is.Empty, "garments that do not know what they were cut from");
            Assert.That(on, Is.EqualTo(off), "garments worn that do not show it");
#else
            Assert.Ignore("editor only");
            yield break;
#endif
        }
    }
}
