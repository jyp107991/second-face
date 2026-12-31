using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Npc;
using SecondFace.Game.People;
using SecondFace.Game.Play;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SecondFace.Tests
{
    /// <summary>
    /// Whoever of the cast is written with glasses or goggles wears them (V154): made as the world makes anybody, each pair is before the eyes or over the brow,
    /// straight on the face and of the head's own size, whatever the head does; for a reviewer's eyes the page's picture, then the head from before, from the
    /// side and from the game's own height (eyewear_&lt;n&gt;.jpg).
    /// </summary>
    public class EyewearTests
    {
        [UnityTearDown]
        public IEnumerator CleanUp() => BootTests.Clear();

        private static Transform Bone(GameObject body, string name) => body.GetComponentsInChildren<Transform>(true).First(t => t.name == name);

        [UnityTest, Timeout(1800000)]
        public IEnumerator WhoeverIsWrittenWithEyewearWearsIt()
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            yield return BootTests.Clear();
            UiTests.Content();
            var catalog = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/SecondFace/People/Locomotion.controller");
            Assert.That(catalog != null && controller != null, Is.True, "the cast's catalogue and the locomotion controller");
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = new Vector3(20f, 1f, 20f);
            var made = new List<(string Kind, GameObject Go)>();
            foreach (var (id, kind) in EyewearOf.All.Select(kv => (kv.Key, kv.Value)))
            {
                var def = Registry.Npcs[id]; var rb = RbPeople.Named(def, Routine.Male(def.Look));
                var go = Object.Instantiate(catalog.Get(rb.Id), new Vector3(made.Count * 4f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f)); go.name = "eyewear_" + made.Count;
                RbDress.Apply(go, RbPeople.DyesFor(rb, id, def.Role, def.Faction));
                TheirAge.Put(go, def, rb, TheirAge.Close);
                var worn = go.GetComponent<Eyewear>();
                Assert.That(worn != null && worn.Worn != null, Is.True, $"person {made.Count} has their {kind}");
                TheirAge.Put(go, def, rb, TheirAge.Close);
                Assert.That(go.GetComponentsInChildren<Renderer>(true).Count(r => r.name.StartsWith(Eyewear.Named)), Is.EqualTo(1), "put on once");
                var anim = go.GetComponentInChildren<Animator>(); var ambient = PeopleService.Animate(anim, controller, id, rb.Male);
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; ambient.MinGap = ambient.MaxGap = 600f;
                made.Add((kind, go));
            }
            yield return new WaitForSeconds(1.5f);
            var page = RenderTexture.GetTemporary(512, 512, 0, RenderTextureFormat.ARGB32); var square = new RenderTexture(512, 512, 24, RenderTextureFormat.ARGB32);
            for (var n = 0; n < made.Count; n++)
            {
                var (kind, go) = made[n]; var worn = go.GetComponent<Eyewear>().Worn;
                Assert.That(worn.enabled && worn.sharedMaterial != null && worn.sharedMaterial.shader.isSupported, Is.True, $"person {n}: their {kind} are drawn");
                Vector3 left = Bone(go, "Bip01 LEye").position, right = Bone(go, "Bip01 REye").position, nose = Bone(go, "Bip01 MNose").position, head = Bone(go, "Bip01 Head").position;
                var mid = (left + right) / 2f; var t = worn.transform; var size = t.lossyScale;
                Debug.Log($"EyewearTests: person {n} {kind}: {Vector3.Distance(t.position, mid) * 100f:0.0} cm from between the eyes, size {size.x:0.000} {size.y:0.000} {size.z:0.000}, " +
                          $"ahead of the head {Vector3.Dot(t.forward, (nose - head).normalized):0.00}, sideways {Vector3.Dot(t.right, (right - left).normalized):0.0000}, up {t.up.y:0.00}, bounds {worn.bounds.size * 100f}");
                if (EyewearOf.AtThroat(kind))
                {
                    // (at the throat, under the chin and before the neck, the right way out; whichever way the head is turned)
                    var neck = Bone(go, "Bip01 Neck").position; var on = worn.bounds.center; var ahead = go.transform.forward;
                    Debug.Log($"EyewearTests: person {n} {kind}: {(on.y - nose.y) * 100f:0.0} cm over the nose, {(on.y - neck.y) * 100f:0.0} over the neck's bone and {Vector3.Dot(on - neck, ahead) * 100f:0.0} ahead of it, {Vector3.Dot(on - neck, go.transform.right) * 100f:0.0} beside");
                    Assert.That(on.y, Is.InRange(nose.y - 0.24f, nose.y - 0.10f), $"person {n}: under the chin");
                    Assert.That(Vector3.Dot(on - neck, ahead), Is.InRange(0.04f, 0.14f), $"person {n}: before the throat");
                    Assert.That(Mathf.Abs(Vector3.Dot(on - neck, go.transform.right)), Is.LessThan(0.04f), $"person {n}: in the middle");
                    foreach (var s in new[] { size.x, size.y, size.z }) Assert.That(s, Is.InRange(0.85f, 1.2f), $"person {n}: of its own size");
                    if (worn is SkinnedMeshRenderer hung)
                    {
                        // (what hangs down lies on the chest however the neck leans: on the neck's bone alone the goggles stood a hand before her)
                        Mesh a = new Mesh(), b = new Mesh(); hung.BakeMesh(a, true); var own = go.GetComponentInChildren<RbLayerSet>(true).Body(); own.BakeMesh(b, true);
                        var all = a.vertices.Select(p => hung.transform.TransformPoint(p)).ToList(); var glass = all.OrderByDescending(p => Vector3.Dot(p, ahead)).Take(all.Count / 4).ToList();
                        // (the backs of the cups, not their glass: the glass stands off the chest by the depth of a cup, 4.5 cm where the cups lie on her in every picture, run 52881267208)
                        var cups = all.Where(p => glass.Any(c => Vector3.ProjectOnPlane(p - c, ahead).magnitude < 0.004f)).ToList();
                        var chest = b.vertices.Select(p => own.transform.TransformPoint(p)).Where(p => Vector3.Distance(p, neck) < 0.3f).ToList();
                        var off = cups.Min(c => chest.Min(p => Vector3.Distance(c, p)));
                        Debug.Log($"EyewearTests: person {n} {kind}: {off * 100f:0.0} cm off the chest");
                        Assert.That(off, Is.LessThan(0.03f), $"person {n}: it lies on the chest");
                        Object.Destroy(a); Object.Destroy(b);
                    }
                }
                else {
                Assert.That(Vector3.Distance(t.position, mid), Is.LessThan(0.02f), $"person {n}: hung from between the eyes");
                Assert.That(Vector3.Dot(t.right, (right - left).normalized), Is.GreaterThan(0.999f), $"person {n}: straight across the face");
                Assert.That(Vector3.Dot(t.forward, (nose - head).normalized), Is.GreaterThan(0.6f), $"person {n}: facing the way they face");
                Assert.That(t.up.y, Is.GreaterThan(0.8f), $"person {n}: the right way up");
                foreach (var s in new[] { size.x, size.y, size.z }) Assert.That(s, Is.InRange(0.85f, 1.2f), $"person {n}: of the head's own size");
                }
                var sheet = new Texture2D(512 * 5, 512, TextureFormat.RGB24, false);
                var picture = Portraits.Of(go);
                for (var f = 0; f < 240 && !Portraits.Ready(picture); f++) yield return null;
                Graphics.Blit(picture, page); CastPicturesTests.Copy(page, sheet, 0, 0);
                var views = new[] { (0f, 0f), (40f, 10f), (90f, 5f), (-20f, 50f) };
                for (var v = 0; v < views.Length; v++)
                {
                    var (yaw, pitch) = views[v];
                    CastPicturesTests.Figure(go, square, yaw, pitch, 6f, 4.4f, mid.y - go.transform.position.y);
                    CastPicturesTests.Copy(square, sheet, 512 * (v + 1), 0);
                }
                sheet.Apply();
                File.WriteAllBytes(Path.Combine(ScreenshotTests.OutDir(), $"eyewear_{n}.jpg"), sheet.EncodeToJPG(92)); Object.Destroy(sheet);
            }
            RenderTexture.ReleaseTemporary(page); square.Release(); Object.Destroy(square);
            foreach (var m in made) { Portraits.Forget(m.Go); Object.Destroy(m.Go); }
            Object.Destroy(ground);
#else
            yield break;
#endif
        }
    }
}
