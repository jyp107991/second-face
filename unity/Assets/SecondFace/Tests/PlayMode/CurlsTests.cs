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
    /// The library's long afro reads as hair (V209): drawn as one mass of curls the dark seams between its strips go, on dark hair and on grey, close by and from the game's
    /// height, and the face under it is drawn as before. For a reviewer's eyes each view as before and now (curls_&lt;n&gt;.jpg: before above, now below).
    /// </summary>
    public class CurlsTests
    {
        private static readonly int Curls = Shader.PropertyToID("_Curls");
        private const string Id = "Male_Adult_04";

        [UnityTearDown]
        public IEnumerator CleanUp() => BootTests.Clear();

        [UnityTest, Timeout(1200000)]
        public IEnumerator ALongAfroIsOneMassOfCurls()
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            yield return BootTests.Clear();
            var catalog = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/SecondFace/People/Locomotion.controller");
            Assert.That(catalog != null && controller != null, Is.True, "the cast's catalogue and the locomotion controller");
            // (yaw, pitch, how far, how wide: the face from in front, from the side, from behind; and from the height the game is played at)
            var views = new[] { (0f, 5f, 6f, 5f), (40f, 5f, 6f, 5f), (180f, 10f, 6f, 5f), (-25f, 48f, 6f, 5f), (-25f, 48f, 12f, 8f) };
            const int Size = 512; var square = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32); var wrong = new List<string>(); var read = 0;
            var ages = new[] { 33, 56, 67 };
            for (var n = 0; n < ages.Length; n++)
            {
                var go = Object.Instantiate(catalog.Get(Id), Vector3.zero, Quaternion.Euler(0f, 180f, 0f)); go.name = "curls_" + n;
                var anim = go.GetComponentInChildren<Animator>(); var ambient = PeopleService.Animate(anim, controller, go.name, true);
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; ambient.MinGap = ambient.MaxGap = 600f;
                var person = RbPeople.Of(Id); RbDress.Apply(go, RbPeople.DyesFor(person, go.name, null, null));
                if (ages[n] > person.Age) AgedFace.Put(go, new PlayerLook { Rb = Id }, ages[n] - person.Age);
                yield return new WaitForSeconds(0.5f);
                var skins = go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMaterials.Any(m => m != null && m.HasProperty(Curls) && m.GetFloat(Curls) > 0.5f)).ToArray();
                Assert.That(skins, Is.Not.Empty, "this head's hair is marked as curls");
                var own = skins.Select(r => r.sharedMaterials).ToArray(); var made = new List<Material>();
                var asWas = own.Select(set => set.Select(m =>
                {
                    if (m == null || !m.HasProperty(Curls) || m.GetFloat(Curls) < 0.5f) return m;
                    var c = new Material(m); c.SetFloat(Curls, 0f); made.Add(c); return c;
                }).ToArray()).ToArray();
                var middle = Portraits.BetweenTheEyes(go);
                Assert.That(middle != null, Is.True, "the body has eyes");
                var sheet = new Texture2D(Size * views.Length, Size * 2, TextureFormat.RGB24, false);
                for (var v = 0; v < views.Length; v++)
                {
                    var (yaw, pitch, far, wide) = views[v]; var px = new Color32[2][]; var chin = 0f; var eyes = 0f;
                    for (var k = 0; k < 2; k++)
                    {
                        for (var s = 0; s < skins.Length; s++) skins[s].sharedMaterials = k == 0 ? asWas[s] : own[s];
                        CastPicturesTests.Figure(go, square, yaw, pitch, far, wide, middle.Value.y - go.transform.position.y + 0.03f);
                        CastPicturesTests.Copy(square, sheet, Size * v, Size * (1 - k));
                        px[k] = sheet.GetPixels(Size * v, Size * (1 - k), Size, Size).Select(c => (Color32)c).ToArray();
                        chin = Studio.Camera.WorldToViewportPoint(middle.Value + Vector3.down * 0.04f).y * Size;
                        eyes = Studio.Camera.WorldToViewportPoint(middle.Value).x * Size;
                    }
                    // the hair is what the two draw otherwise; its seams are its near-black points, against the middle of the hair as it is now
                    var hair = Enumerable.Range(0, px[0].Length).Where(i => Apart(px[0][i], px[1][i]) > 8).ToList();
                    // (from further off and through a wider lens a head is smaller in the picture, by the square of both)
                    var near = Mathf.Pow(6f * 5f / (far * wide), 2f);
                    Assert.That(hair.Count, Is.GreaterThan(Mathf.RoundToInt(3000 * near)), $"view {v}: the hair is seen");
                    var median = hair.Select(i => Light(px[1][i])).OrderBy(x => x).ElementAt(hair.Count / 2);
                    float Dark(int k) => hair.Count(i => Light(px[k][i]) < 0.4f * median) / (float)hair.Count;
                    float was = Dark(0), now = Dark(1); read++;
                    // (the face from below the eyes, under them and not under the picture's middle: a head turned aside has its hair at the neck there; a few points may differ
                    // where a strand hangs before the ear or its shadow lies on the cheek)
                    var face = v > 1 ? 0 : hair.Count(i => i / Size < chin && Mathf.Abs(i % Size - eyes) < Size / 12f);
                    Debug.Log($"CurlsTests: {ages[n]} years, view {v}: {hair.Count} points of hair, seams {was:0.000} of them, now {now:0.000}; {face} points of the face otherwise");
                    if (now > 0.25f * was && now > 0.05f) wrong.Add($"{ages[n]} years, view {v}: the seams are {now:0.000} of the hair where they were {was:0.000}");
                    if (face > 400) wrong.Add($"{ages[n]} years, view {v}: {face} points of the face are drawn otherwise");
                }
                sheet.Apply(); File.WriteAllBytes(Path.Combine(ScreenshotTests.OutDir(), $"curls_{n}.jpg"), sheet.EncodeToJPG(94)); Object.Destroy(sheet);
                for (var s = 0; s < skins.Length; s++) skins[s].sharedMaterials = own[s];
                foreach (var m in made) Object.Destroy(m);
                Object.Destroy(go);
                yield return null;
            }
            square.Release(); Object.Destroy(square);
            Assert.That(read, Is.EqualTo(15), "every view read");
            Assert.That(wrong, Is.Empty, string.Join("; ", wrong));
#else
            yield break;
#endif
        }

        private static int Apart(Color32 a, Color32 b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);
        private static float Light(Color32 c) { var l = ((Color)c).linear; return 0.2126f * l.r + 0.7152f * l.g + 0.0722f * l.b; }
    }
}
