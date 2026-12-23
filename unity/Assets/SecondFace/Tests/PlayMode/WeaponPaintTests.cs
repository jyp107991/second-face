using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Game.Fighting;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SecondFace.Tests
{
    /// <summary>The fight's weapons as they look: each laid out in both its paints under a plain sun and photographed (`weapon_paints_1`, `_2`).
    /// Every one of them was plain white from the day it was made till 2026-12-23, and no test looked.</summary>
    public class WeaponPaintTests
    {
        private readonly List<Object> _made = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _made) if (o != null) Object.Destroy(o);
            _made.Clear();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator EveryWeaponWearsItsPaint()
        {
#if UNITY_EDITOR
            var assets = AssetDatabase.LoadAssetAtPath<WorldAssets>("Assets/SecondFace/World/WorldAssets.asset");
#else
            WorldAssets assets = null;
#endif
            if (assets == null || assets.Combat == null) { Assert.Ignore("the combat set is not built"); yield break; }
            var weapons = assets.Combat.Weapons.Where(w => w != null && w.Prefab != null).ToArray();
            Assert.That(weapons.Length, Is.GreaterThanOrEqualTo(13), "the weapons staged");
            var at = new Vector3(-300f, 50f, -300f);
            foreach (var c in Camera.allCameras) c.enabled = false;
            var eye = new GameObject("paints camera") { tag = "MainCamera" }; _made.Add(eye);
            var cam = eye.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.32f, 0.31f, 0.3f);
            cam.fieldOfView = 24f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 60f;
            var lamp = new GameObject("paints sun"); _made.Add(lamp);
            var sun = lamp.AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.6f; sun.color = new Color(1f, 0.96f, 0.9f);
            lamp.transform.rotation = Quaternion.Euler(48f, 25f, 0f);
            var bare = new List<string>();
            var laid = new List<GameObject>();
            // seven rows a picture: the first paint on the left, the second on the right, each weapon seen from its side
            const float row = 0.42f, column = 1.5f;
            for (var i = 0; i < weapons.Length; i++)
                for (var paint = 1; paint <= 2; paint++)
                {
                    var w = weapons[i];
                    var go = w.Spawn($"paint_{w.Id}_{paint}"); _made.Add(go); laid.Add(go);
                    foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    {
                        var mats = r.sharedMaterials;
                        for (var k = 0; k < mats.Length; k++)
                        {
                            var n = System.Array.IndexOf(w.Paint1, mats[k]);
                            if (paint == 2 && n >= 0 && n < w.Paint2.Length && w.Paint2[n] != null) mats[k] = w.Paint2[n];
                            if (mats[k] == null || mats[k].GetTexture("_BaseMap") == null) bare.Add($"{w.Id}, paint {paint}, {r.name}: {(mats[k] == null ? "no material" : mats[k].name + " has no picture")}");
                        }
                        r.sharedMaterials = mats;
                    }
                    // (its +Z, the barrel, to the picture's right, its top up)
                    go.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                    var b = go.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((p, q) => { p.Encapsulate(q); return p; });
                    go.transform.position += at + new Vector3((paint == 1 ? -0.5f : 0.5f) * column, -(i % 7) * row, 0f) - b.center;
                    go.SetActive(false);
                }
            for (var page = 0; page * 7 < weapons.Length; page++)
            {
                for (var i = 0; i < laid.Count; i++) laid[i].SetActive(i / 14 == page);
                eye.transform.position = at + new Vector3(0f, -3f * row, -7.6f);
                eye.transform.rotation = Quaternion.identity;
                yield return ScreenshotTests.Capture($"weapon_paints_{page + 1}", 1600, 1600);
            }
            Assert.That(bare, Is.Empty, string.Join("\n", bare));
        }
    }
}
