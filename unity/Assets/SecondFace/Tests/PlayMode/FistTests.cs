using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Combat;
using SecondFace.Core.Npc;
using SecondFace.Game.Fighting;
using SecondFace.Game.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>
    /// A closed fist has its thumb over the first two fingers, on everybody of the library (<see cref="Hand"/>, <see cref="CombatMotion.Fist"/>).
    /// To 2026-12-26 it stood out beside them. Pictures: fist_&lt;person&gt;_&lt;view&gt;.
    /// </summary>
    public class FistTests
    {
        private static readonly string[] Shown = { "Business_Male_01", "Male_Adult_05", "Female_Adult_12", "Business_Female_01" };

        [UnityTest, Timeout(900000)]
        public IEnumerator TheThumbLiesOverTheFingers()
        {
            var assets = AssetDatabase.LoadAssetAtPath<WorldAssets>("Assets/SecondFace/World/WorldAssets.asset");
            Assert.That(assets != null && assets.Rocketbox != null, Is.True, "the library's people");
            var wrong = new List<string>(); var read = 0; float near = float.MaxValue, far = 0f;
            var sun = new GameObject("sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 2f; sun.transform.rotation = Quaternion.Euler(50f, 160f, 0f);
            var eye = new GameObject("eye") { tag = "MainCamera" }.AddComponent<Camera>();
            eye.orthographic = true; eye.orthographicSize = 0.11f; eye.nearClipPlane = 0.01f; eye.farClipPlane = 3f; eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = new Color(0.62f, 0.6f, 0.56f);
            foreach (var p in RbPeople.All)
            {
                var prefab = assets.Rocketbox.Get(p.Id);
                if (prefab == null) continue;
                var body = Object.Instantiate(prefab);
                var a = body.GetComponentInChildren<Animator>();
                a.enabled = false;
                foreach (var left in new[] { false, true })
                {
                    var side = left ? "Left" : "Right";
                    Transform B(string n) => a.GetBoneTransform((HumanBodyBones)System.Enum.Parse(typeof(HumanBodyBones), side + n));
                    var hand = new Hand(a, left);
                    // (the thumb's end, on its last bone, taken while the thumb is straight: as Hand has it. Taken after the fold, on along the bone
                    // before, it left the last joint's bend out, and 50 good hands of 158 were called wrong, 2026-12-26)
                    Transform tip0 = B("ThumbDistal"), mid0 = B("ThumbIntermediate");
                    var held = tip0 == null || mid0 == null ? Vector3.zero : tip0.childCount > 0 ? tip0.GetChild(0).localPosition : tip0.InverseTransformPoint(tip0.position + (tip0.position - mid0.position) * 0.75f);
                    hand.Close(CombatMotion.Fist, 1f);
                    Transform tip = B("ThumbDistal"), mid = B("ThumbIntermediate"), from = B("MiddleIntermediate"), to = B("MiddleDistal"), knuckle = B("IndexProximal");
                    if (tip == null || mid == null || from == null || to == null || knuckle == null) { wrong.Add($"{p.Id} {side}: a bone is missing"); continue; }
                    var end = tip.TransformPoint(held);
                    var way = to.position - from.position;
                    var off = Vector3.Distance(end, from.position + way * Mathf.Clamp01(Vector3.Dot(end - from.position, way) / way.sqrMagnitude));
                    var outside = Vector3.Dot(end - knuckle.position, hand.FrameNow * Vector3.forward);
                    read++; near = Mathf.Min(near, off); far = Mathf.Max(far, off);
                    if (off < 0.006f || off > 0.03f || outside > 0f)
                        wrong.Add(System.FormattableString.Invariant($"{p.Id} {side}: its end {off * 100f:0.0} cm from the middle finger, {outside * 100f:0.0} cm beyond the index's knuckle"));
                    if (left || !Shown.Contains(p.Id)) continue;
                    foreach (var (view, dir) in new[] { ("palm", new Vector3(0f, 1f, 0.35f)), ("thumb", new Vector3(0.3f, 0.5f, 1f)) })
                    {
                        // (right, up out of the palm, forward to the index)
                        var at = hand.CentreNow; var d = (hand.FrameNow * dir).normalized;
                        eye.transform.position = at + d * 1.2f;
                        eye.transform.rotation = Quaternion.LookRotation(-d, hand.Bone.position - hand.Lower.position);
                        yield return ScreenshotTests.Capture($"fist_{p.Id}_{view}", 600, 600);
                    }
                }
                Object.Destroy(body);
                yield return null;
            }
            Object.Destroy(sun.gameObject); Object.Destroy(eye.gameObject);
            Debug.Log(System.FormattableString.Invariant($"FistTests: {read} hands, the thumb's end {near * 100f:0.0} to {far * 100f:0.0} cm from the middle finger; {wrong.Count} wrong"));
            Assert.That(read, Is.GreaterThan(100));
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong.Take(20)));
        }
    }
}
