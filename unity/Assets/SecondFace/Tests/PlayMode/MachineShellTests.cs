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
    /// The machines of the cast are drawn as machines (V125: they were men in office clothes): made as the world makes anybody, the plating lies on the
    /// body that moves for them and nothing of the man is drawn; their picture on a page and their figure standing and walking, for a reviewer's eyes
    /// (machine_&lt;n&gt;.jpg: the page's picture, then the figure from the game's own height, from before, from the side and from behind).
    /// </summary>
    public class MachineShellTests
    {
        [UnityTearDown]
        public IEnumerator CleanUp() => BootTests.Clear();

        [UnityTest, Timeout(1800000)]
        public IEnumerator TheMachinesAreDrawnAsMachines()
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            yield return BootTests.Clear();
            UiTests.Content();
            var catalog = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/SecondFace/People/Locomotion.controller");
            Assert.That(catalog != null && controller != null, Is.True, "the cast's catalogue and the locomotion controller");
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = new Vector3(20f, 1f, 20f);
            var made = new List<(string Id, GameObject Go, MachineShell Shell)>();
            foreach (var id in Machines.All.Keys)
            {
                var def = Registry.Npcs[id]; var rb = RbPeople.Named(def, Routine.Male(def.Look));
                var go = Object.Instantiate(catalog.Get(rb.Id), new Vector3(made.Count * 4f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f)); go.name = "machine_" + made.Count;
                RbDress.Apply(go, RbPeople.DyesFor(rb, id, def.Role, def.Faction));
                Assert.That(TheirAge.Put(go, def, rb, TheirAge.Close), Is.Null, "a machine has no years");
                var shell = go.GetComponent<MachineShell>();
                Assert.That(shell != null, Is.True, $"machine {made.Count} has its plating");
                var anim = go.GetComponentInChildren<Animator>(); var ambient = PeopleService.Animate(anim, controller, id, rb.Male);
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; ambient.MinGap = ambient.MaxGap = 600f;
                made.Add((id, go, shell));
            }
            yield return new WaitForSeconds(1.5f);
            foreach (var (id, go, shell) in made)
            {
                var n = made.FindIndex(m => m.Id == id);
                Assert.That(shell.Worn.Count, Is.EqualTo(1 + Machines.All[id].Pieces.Length), $"machine {n}: every piece it is written with");
                Assert.That(shell.Worn.All(r => r.enabled && !r.forceRenderingOff && r.sharedMaterial != null && r.sharedMaterial.shader.isSupported), Is.True, $"machine {n}: its plating is drawn");
                // dressed again, as whoever joins the company is: the man's clothes stay out of sight at the next look
                RbDress.Apply(go, RbPeople.DyesFor(RbPeople.Of(Machines.Body), id, "scavenger", null)); MachineShell.Put(go, id);
                var man = go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => !r.name.StartsWith(MachineShell.Named)).ToList();
                Assert.That(man.Count, Is.GreaterThan(0)); Assert.That(man.Where(r => !r.forceRenderingOff).Select(r => r.name), Is.Empty, $"machine {n}: nothing of the man");
                Assert.That(go.GetComponents<MachineShell>().Length, Is.EqualTo(1)); Assert.That(shell.Worn.Count, Is.EqualTo(1 + Machines.All[id].Pieces.Length), "put on once");
            }
            var page = RenderTexture.GetTemporary(512, 512, 0, RenderTextureFormat.ARGB32); var tall = new RenderTexture(400, 800, 24, RenderTextureFormat.ARGB32);
            for (var pass = 0; pass < 3; pass++)
            {
                if (pass > 0)
                {
                    foreach (var m in made) { var a = m.Go.GetComponentInChildren<Animator>(); a.SetFloat("Speed", 1.4f); }
                    yield return new WaitForSeconds(pass == 1 ? 1.2f : 0.35f);
                }
                foreach (var (id, go, shell) in made)
                {
                    var n = made.FindIndex(m => m.Id == id);
                    // the plating is where the body is: both read as drawn, in the same place and of a size
                    var own = go.GetComponentInChildren<RbLayerSet>().Body(); Mesh a = new Mesh(), b = new Mesh();
                    own.BakeMesh(a, true); shell.Worn[0].BakeMesh(b, true); a.RecalculateBounds(); b.RecalculateBounds();
                    var off = Mathf.Max((a.bounds.min - b.bounds.min).magnitude, (a.bounds.max - b.bounds.max).magnitude);
                    Debug.Log($"MachineShellTests: machine {n} pass {pass}: the plating's bounds {off * 100f:0.0} cm off the body's");
                    Assert.That(off, Is.LessThan(0.1f), $"machine {n}: the plating stands where the body does");
                    Object.Destroy(a); Object.Destroy(b);
                    var sheet = new Texture2D(512 + 4 * 400, 800, TextureFormat.RGB24, false);
                    sheet.SetPixels32(Enumerable.Repeat((Color32)Portraits.Backdrop, sheet.width * sheet.height).ToArray());
                    if (pass == 0)
                    {
                        var picture = Portraits.Of(go);
                        for (var f = 0; f < 240 && !Portraits.Ready(picture); f++) yield return null;
                        Graphics.Blit(picture, page); CastPicturesTests.Copy(page, sheet, 0, 0);
                    }
                    var views = new[] { (-25f, 35f, 6f, 19f), (0f, 5f, 6f, 19f), (-90f, 5f, 6f, 19f), (160f, 15f, 6f, 19f) };
                    for (var v = 0; v < views.Length; v++)
                    {
                        var (yaw, pitch, far, wide) = views[v];
                        CastPicturesTests.Figure(go, tall, yaw, pitch, far, wide);
                        Assert.That(CastPicturesTests.Copy(tall, sheet, 512 + v * 400, 0), Is.GreaterThan(0.03f), $"machine {n}: somebody in the picture");
                    }
                    sheet.Apply();
                    File.WriteAllBytes(Path.Combine(ScreenshotTests.OutDir(), $"machine_{n}_{pass}.jpg"), sheet.EncodeToJPG(92)); Object.Destroy(sheet);
                }
            }
            RenderTexture.ReleaseTemporary(page); tall.Release(); Object.Destroy(tall);
            foreach (var m in made) { Portraits.Forget(m.Go); Object.Destroy(m.Go); }
            Object.Destroy(ground);
#else
            yield break;
#endif
        }
    }
}
