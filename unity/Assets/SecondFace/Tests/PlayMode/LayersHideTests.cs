using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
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
    /// What is worn hides what lies under it (<see cref="RbLayerSet"/>, V94): everybody of the cast in two outfits that between them hold every
    /// layer, their own clothes and skin red, the layers green, the ground they stand before blue, from four sides, drawn as before the mend
    /// and with it. Counted (test-results/layers_hide.csv): red specks with cloth all round them, and blue where the body used to be, with
    /// cloth all round it (a hole the mend would make). A second pass takes pictures in people's own colours, before beside after.
    /// </summary>
    public class LayersHideTests
    {
        private static readonly string[][] Outfits =
        {
            new[] { "cargo", "boots", "gaiter", "vest", "straps", "belt", "wraps", "shins" },
            new[] { "cargo", "boots", "gaiter", "bomber", "cape", "belt", "wraps", "shins" },
        };
        private static readonly int Rows = Shader.PropertyToID("_CoverRows"), Mask = Shader.PropertyToID("_CoverMask");

        /// <summary>As people were drawn before: nothing hides anything (the mask taken off too: with it left on, every point read its first,
        /// and whoever has that one hidden was not drawn at all, run 52036672953).</summary>
        private static void AsBefore(GameObject go)
        {
            var mpb = new MaterialPropertyBlock();
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (r.name.StartsWith("layer_")) { r.GetPropertyBlock(mpb); mpb.SetFloat(Rows, 0f); mpb.SetTexture(Mask, Texture2D.blackTexture); r.SetPropertyBlock(mpb); continue; }
                for (var i = 0; i < r.sharedMaterials.Length; i++) { r.GetPropertyBlock(mpb, i); if (mpb.isEmpty) continue; mpb.SetFloat(Rows, 0f); mpb.SetTexture(Mask, Texture2D.blackTexture); r.SetPropertyBlock(mpb, i); }
            }
        }

        private static Color32[] Shoot(Camera cam, int w, int h)
        {
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32); var request = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
            else { cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false); var active = RenderTexture.active; RenderTexture.active = rt;
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0); RenderTexture.active = active; RenderTexture.ReleaseTemporary(rt);
            var px = t.GetPixels32(); Object.DestroyImmediate(t); return px;
        }

        private static bool Red(Color32 c) => c.r > 40 && c.r > 2 * c.g && c.r > 2 * c.b;
        private static bool Blue(Color32 c) => c.b > 100 && c.b > 2 * c.r && c.b > 2 * c.g;

        /// <summary>How many points of a kind have the person, not the ground, round them: going out from each to eight sides, the first
        /// point that is not of the kind comes within 14 points and is not ground, on at least seven sides.</summary>
        private static int Inside(int w, int h, System.Func<int, bool> kind, System.Func<int, bool> ground)
        {
            const int Reach = 14; var n = 0;
            for (var y = Reach; y < h - Reach; y++)
                for (var x = Reach; x < w - Reach; x++)
                {
                    if (!kind(y * w + x)) continue;
                    var sides = 0;
                    for (var dy = -1; dy <= 1; dy++)
                        for (var dx = -1; dx <= 1; dx++)
                        {
                            if (dx == 0 && dy == 0) continue;
                            for (var k = 1; k <= Reach; k++)
                            {
                                var i = (y + dy * k) * w + x + dx * k; if (kind(i)) continue;
                                if (!ground(i)) sides++;
                                break;
                            }
                        }
                    if (sides >= 7) n++;
                }
            return n;
        }

        [UnityTest, Timeout(5400000)]
        public IEnumerator WhatIsWornHidesWhatIsUnderIt()
        {
#if UNITY_EDITOR
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var assets = AssetDatabase.LoadAssetAtPath<WorldAssets>("Assets/SecondFace/World/WorldAssets.asset");
            Assert.That(cat != null && assets != null && assets.Locomotion != null, Is.True, "the people and their motions are built");
            if (Object.FindAnyObjectByType<SecondFace.Game.Bootstrap>() != null) yield return BootTests.Clear();
            foreach (var other in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) { other.enabled = false; other.tag = "Untagged"; }
            foreach (var other in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) other.enabled = false;
            var root = new GameObject("layers"); var sun = new GameObject("sun").AddComponent<Light>(); sun.transform.SetParent(root.transform);
            sun.type = LightType.Directional; sun.intensity = 0.6f; sun.shadows = LightShadows.None; sun.transform.rotation = Quaternion.Euler(42f, 150f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.9f, 0.9f, 0.9f);
            var cam = new GameObject("cam") { tag = "MainCamera" }.AddComponent<Camera>(); cam.transform.SetParent(root.transform);
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.blue; cam.fieldOfView = 18f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 60f;
            var people = cat.People.Where(e => e != null && e.Prefab != null && RbPeople.Of(e.Id) != null).OrderBy(e => e.Id, System.StringComparer.Ordinal).ToList();
            var csv = Path.Combine(ScreenshotTests.OutDir(), "layers_hide.csv"); File.WriteAllText(csv, "person,outfit,side,specks_before,specks,cured,opened,holes\n");
            const int W = 360, H = 720; long before = 0, after = 0, cured = 0, opened = 0, holes = 0; var worst = new List<(int N, string Of)>(); var bare = new List<string>();
            foreach (var e in people)
            {
                var go = Object.Instantiate(e.Prefab, root.transform); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));
                RbDress.Apply(go, new RbDyes { Top = 0xff0000, Legs = 0xff0000, Accent = 0xff0000 });
                var a = go.GetComponentInChildren<Animator>(); a.runtimeAnimatorController = assets.Locomotion; a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var set = go.GetComponentInChildren<RbLayerSet>(); if (set == null) { bare.Add(e.Id); Object.Destroy(go); continue; }
                if (set.Layers.Values.Any(l => l.Cover == null)) bare.Add(e.Id);
                for (var i = 0; i < 6; i++) yield return null;
                a.speed = 0f;
                for (var o = 0; o < Outfits.Length; o++)
                {
                    var was = new List<Color32[]>();
                    for (var arm = 0; arm < 2; arm++)
                    {
                        set.Wear(Outfits[o], new RbDyes { Top = 0x00ff00, Legs = 0x00ff00, Accent = 0x00ff00, Shell = 0x00ff00, Leather = 0x00ff00 });
                        if (arm == 0) AsBefore(go);
                        yield return null;
                        for (var side = 0; side < 4; side++)
                        {
                            var rot = Quaternion.Euler(25f, side * 90f, 0f); cam.transform.SetPositionAndRotation(new Vector3(0f, 0.95f, 0f) - rot * Vector3.forward * 6.6f, rot);
                            var px = Shoot(cam, W, H);
                            if (arm == 0) { was.Add(px); continue; }
                            var old = was[side]; var s0 = Inside(W, H, i => Red(old[i]), i => Blue(old[i])); var s1 = Inside(W, H, i => Red(px[i]), i => Blue(px[i]));
                            var gone = Inside(W, H, i => Blue(px[i]) && !Blue(old[i]), i => Blue(old[i]));
                            // body cloth that no longer shows, and body cloth that shows where a garment did
                            int s2 = 0, s3 = 0; for (var i = 0; i < px.Length; i++) { if (Red(old[i]) && !Red(px[i])) s2++; else if (!Red(old[i]) && Red(px[i])) s3++; }
                            before += s0; after += s1; cured += s2; opened += s3; holes += gone; if (s3 + gone > 0) worst.Add((s3 + gone, $"{e.Id} {o} {side}"));
                            File.AppendAllText(csv, Line(e.Id, o, side, s0, s1, s2, s3, gone));
                        }
                    }
                }
                Object.Destroy(go); yield return null;
            }
            File.AppendAllText(csv, Line("all", -1, -1, before, after, cured, opened, holes));
            // people's own colours, before beside after, four to a sheet, from the front and the back
            sun.intensity = 1.6f; sun.shadows = LightShadows.Soft; RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.58f); cam.backgroundColor = new Color(0.72f, 0.76f, 0.8f); cam.fieldOfView = 22f;
            for (var sheet = 0; sheet * 4 < people.Count; sheet++)
                for (var o = 0; o < Outfits.Length; o++)
                {
                    var made = new List<GameObject>(); var row = people.Skip(sheet * 4).Take(4).ToList();
                    for (var i = 0; i < row.Count * 2; i++)
                    {
                        var e = row[i / 2]; var p = RbPeople.Of(e.Id); var go = Object.Instantiate(e.Prefab, root.transform); made.Add(go);
                        go.transform.SetPositionAndRotation(new Vector3((i - 3.5f) * 0.85f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
                        var d = RbPeople.DyesFor(p, "hide_" + e.Id, p.Roles?.FirstOrDefault() ?? "settler", null); d.Layers = Outfits[o]; RbDress.Apply(go, d); if (i % 2 == 0) AsBefore(go);
                        var a = go.GetComponentInChildren<Animator>(); a.runtimeAnimatorController = assets.Locomotion; a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    }
                    for (var i = 0; i < 6; i++) yield return null;
                    foreach (var (name, yaw) in new[] { ("front", 0f), ("back", 180f) })
                    {
                        var rot = Quaternion.Euler(20f, yaw, 0f); cam.transform.SetPositionAndRotation(new Vector3(0f, 1.0f, 0f) - rot * Vector3.forward * 8.2f, rot);
                        yield return ScreenshotTests.Capture($"hide_{o}_{name}_{sheet:00}", 2560, 900);
                    }
                    foreach (var go in made) Object.Destroy(go);
                    yield return null;
                }
            Object.Destroy(root);
            Assert.That(bare, Is.Empty, "people whose layers do not say what they hide");
            Assert.That(before, Is.GreaterThan(0), "nothing showed before: the count sees nothing");
            // (what is left shows between two garments, where nothing covers it: a gap, which the garments' own edges close and no mask can)
            var said = $"body cloth in cloth {before} points before, {after} after; {cured} cured, {opened} opened, {holes} holes; the worst {string.Join("; ", worst.OrderByDescending(x => x.N).Take(8))}";
            Debug.Log("LayersHide: " + said);
            Assert.That(cured, Is.GreaterThan(0), "nothing is hidden: " + said);
            Assert.That(opened + holes, Is.LessThanOrEqualTo(cured / 50), said);
#else
            Assert.Ignore("editor only");
            yield break;
#endif
        }

        private static string Line(string id, int o, int side, long a, long b, long c, long d, long h) => string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4},{5},{6},{7}\n", id, o, side, a, b, c, d, h);
    }
}
