using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SecondFace.Game.People;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>TEMP (pick branch only): the same people's fall and get-up as today and mended, each face drawn before and after.</summary>
    public class ZFaceFallTests
    {
        [UnityTest, Timeout(1200000)]
        public IEnumerator AsTodayAndMended()
        {
            LogAssert.ignoreFailingMessages = true;
            Directory.CreateDirectory("Screenshots"); Directory.CreateDirectory("test-results");
            foreach (var other in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) { other.enabled = false; other.tag = "Untagged"; }
            var sun = new GameObject("sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.transform.rotation = Quaternion.Euler(40f, 200f, 0f);
            var cam = new GameObject("cam") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.72f, 0.76f, 0.8f); cam.fieldOfView = 14f;
            var rt = new RenderTexture(400, 400, 24, RenderTextureFormat.ARGB32); var tex = new Texture2D(400, 400, TextureFormat.RGB24, false);
            var text = new List<string>();
            foreach (var today in new[] { true, false })
            {
                Ragdoll.FaceAsToday = today; var arm = today ? "today" : "mended";
                var made = new List<GameObject>(); var off = new List<(string who, float cm, float deg, string bone)>();
                void Shot(string when, List<Animator> all)
                {
                    foreach (var a in all)
                    {
                        var head = a.GetBoneTransform(HumanBodyBones.Head); var way = Vector3.ProjectOnPlane(a.transform.forward, Vector3.up).normalized;
                        cam.transform.position = head.position + way * 1.9f + Vector3.up * 0.12f + Vector3.Cross(Vector3.up, way) * 0.5f; cam.transform.LookAt(head.position + Vector3.up * 0.07f);
                        RenderPipeline.SubmitRenderRequest(cam, new RenderPipeline.StandardRequest { destination = rt });
                        var act = RenderTexture.active; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 400, 400), 0, 0); RenderTexture.active = act; tex.Apply();
                        File.WriteAllBytes($"Screenshots/zfall_{arm}_{a.name}_{when}.png", tex.EncodeToPNG());
                    }
                }
                yield return RagdollFaceTests.Falls(made, off, Shot);
                foreach (var (who, cm, deg, bone) in off) text.Add($"{arm}\t{who}\t{cm:0.000}\t{deg:0.00}\t{bone}");
                foreach (var g in made) Object.Destroy(g);
                yield return null;
            }
            Ragdoll.FaceAsToday = false;
            File.WriteAllLines("test-results/zfall.tsv", text);
            foreach (var t in text) Debug.Log("ZFALL " + t);
        }
    }
}
