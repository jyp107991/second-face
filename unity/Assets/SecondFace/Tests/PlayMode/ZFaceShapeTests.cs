using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SecondFace.Game.People;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>TEMP: several people drawn together with the side shapes on, the ways the game and the trials draw.</summary>
    public class ZFaceShapeTests
    {
        [UnityTest, Timeout(1200000)]
        public IEnumerator SeveralTogether()
        {
            LogAssert.ignoreFailingMessages = true;
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            foreach (var other in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) { other.enabled = false; other.tag = "Untagged"; }
            var sun = new GameObject("sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.transform.rotation = Quaternion.Euler(40f, 200f, 0f);
            var main = new GameObject("cam") { tag = "MainCamera" }.AddComponent<Camera>();
            main.clearFlags = CameraClearFlags.SolidColor; main.backgroundColor = new Color(0.72f, 0.76f, 0.8f); main.fieldOfView = 12f;
            main.transform.position = new Vector3(2f, 3.6f, -9f); main.transform.LookAt(new Vector3(2f, 1.6f, 0f));
            var own = new GameObject("own").AddComponent<Camera>(); own.enabled = false; own.CopyFrom(main); own.enabled = false;
            var ids = new[] { "Business_Female_03", "Business_Female_04", "Female_Adult_02", "Female_Adult_05", "Female_Adult_11", "Female_Adult_15" };
            var all = new List<SkinnedMeshRenderer>(); var flank = new List<(SkinnedMeshRenderer, int, int)>();
            for (var i = 0; i < ids.Length; i++)
            {
                var go = Object.Instantiate(cat.Get(ids[i]), new Vector3(i * 0.8f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
                foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    all.Add(r); var m = r.sharedMesh; if (m == null) continue;
                    int l = m.GetBlendShapeIndex("sf_flank_L"), rr = m.GetBlendShapeIndex("sf_flank_R");
                    if (l >= 0 || rr >= 0) flank.Add((r, l, rr));
                }
            }
            yield return new WaitForSeconds(0.5f);
            foreach (var a in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None)) a.speed = 0f;
            var rt = new RenderTexture(1600, 700, 24, RenderTextureFormat.ARGB32); var tex = new Texture2D(1600, 700, TextureFormat.RGB24, false);
            Directory.CreateDirectory("Screenshots");
            void Weights(float w) { foreach (var (r, l, rr) in flank) { if (l >= 0) r.SetBlendShapeWeight(l, w); if (rr >= 0) r.SetBlendShapeWeight(rr, w * 0.9f); } }
            void Shot(string name, Camera c)
            {
                var req = new RenderPipeline.StandardRequest { destination = rt };
                RenderPipeline.SubmitRenderRequest(c, req);
                var act = RenderTexture.active; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1600, 700), 0, 0); RenderTexture.active = act; tex.Apply();
                File.WriteAllBytes($"Screenshots/zface_{name}.png", tex.EncodeToPNG());
            }
            var baked = new Mesh();
            void Bake() { foreach (var r in all) if (r.sharedMesh != null) r.BakeMesh(baked, true); }
            foreach (var force in new[] { false, true })
            {
                foreach (var r in all) r.forceMatrixRecalculationPerRender = force;
                var f = force ? "b_forced" : "a_plain";
                Weights(80f); yield return null; yield return null; yield return new WaitForEndOfFrame(); Shot(f + "_still", own);
                yield return new WaitForEndOfFrame(); Bake(); Shot(f + "_baked", own);
                yield return new WaitForEndOfFrame(); Shot(f + "_after_bake", own);
                for (var k = 0; k < 12; k++) { Weights(40f + 5f * k); yield return new WaitForEndOfFrame(); Bake(); }
                Shot(f + "_baked_moving", own);
                Bake(); Shot(f + "_baked_twice", own);
            }
            // a face of their own as well as the side shapes: some of the face's own shapes on
            foreach (var r in all) { r.forceMatrixRecalculationPerRender = true; var m = r.sharedMesh; if (m == null) continue; foreach (var n in new[] { "chin-width-incr", "cheek-volume-decr", "head-fat-decr" }) { var k = m.GetBlendShapeIndex(n); if (k >= 0) r.SetBlendShapeWeight(k, 40f); } }
            yield return null; yield return new WaitForEndOfFrame(); Shot("e_own_face", own); Bake(); Shot("e_own_face_baked", own);
            Debug.Log($"ZFACE {all.Count} skins, {flank.Count} with the shapes, {SystemInfo.graphicsDeviceType} {PlayerSettings.meshDeformation}");
            File.WriteAllText("test-results/zface.txt", "done");
        }
    }
}
