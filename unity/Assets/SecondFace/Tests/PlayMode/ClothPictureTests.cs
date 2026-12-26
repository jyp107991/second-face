using System.Collections;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Npc;
using SecondFace.Game.People;
using SecondFace.Game.Play;
using SecondFace.Game.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>
    /// TEMP cloth pick (wip/pick-cloth, never to land): everybody of the library standing at ease, from the game's camera at its closest (a talk's), with what cloth gives between an arm
    /// and the body as it was and at most 2 mm: cloth_&lt;arm&gt;_&lt;person&gt;. Rule 4 of docs/qa/picks/cloth1.txt is read on three of the most changed.
    /// </summary>
    public class ClothPictureTests
    {
        [UnityTest, Timeout(3600000)]
        public IEnumerator EverybodyAtEaseBeforeAndAfter()
        {
            var assets = AssetDatabase.LoadAssetAtPath<WorldAssets>("Assets/SecondFace/World/WorldAssets.asset");
            Assert.That(assets != null && assets.Rocketbox != null && assets.Locomotion != null, Is.True, "the library's people");
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube); ground.transform.localScale = new Vector3(20f, 1f, 20f); ground.transform.position = new Vector3(0f, -0.5f, 0f);
            Physics.SyncTransforms();
            var sun = new GameObject("sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.6f; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(45f, 150f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.55f, 0.56f, 0.6f);
            var eye = new GameObject("eye") { tag = "MainCamera" }.AddComponent<Camera>();
            eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = new Color(0.7f, 0.75f, 0.8f); eye.fieldOfView = 24f;
            var way = Quaternion.Euler(35f, 180f + 25f, 0f);
            eye.transform.position = new Vector3(0f, 0.95f, 0f) - way * Vector3.forward * 5.5f; eye.transform.rotation = way;
            var keep = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 60f; var read = 0;
            try
            {
                foreach (var (arm, most) in new[] { ("C0", 0f) })   // (A and C2 are taken: run 51935418465)
                {
                    ArmClearance.PickGiveMost = most;
                    foreach (var p in RbPeople.All)
                    {
                        var prefab = assets.Rocketbox.Get(p.Id);
                        if (prefab == null) continue;
                        var body = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity); body.name = "gate_" + p.Id;
                        RbDress.Apply(body, RbPeople.DyesFor(p, "gate_" + p.Id, p.Roles?.FirstOrDefault() ?? "settler", null));
                        var a = body.GetComponentInChildren<Animator>();
                        var amb = PeopleService.Animate(a, assets.Locomotion, p.Id, p.Male);
                        a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                        if (amb != null) amb.MinGap = amb.MaxGap = 1e6f;
                        for (var i = 0; i < 150; i++) yield return null;
                        yield return ScreenshotTests.Capture($"cloth_{arm}_{p.Id}", 480, 800);
                        read++;
                        Object.Destroy(body);
                        yield return null;
                    }
                }
            }
            finally { ArmClearance.PickGiveMost = float.NaN; Time.captureDeltaTime = keep; }
            Object.Destroy(ground); Object.Destroy(sun.gameObject); Object.Destroy(eye.gameObject);
            Assert.That(read, Is.GreaterThan(70));
        }
    }
}
