using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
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
    /// An eye keeps the colour it is painted in (V157): the iris lies on the eyeballs where the head's material says, a brown one drawn close reads browner than it did under the
    /// skin's broad reflection, and nothing but the iris is drawn otherwise. For a reviewer's eyes the page's picture and the eyes close, as before and now (eyes_&lt;n&gt;.jpg).
    /// </summary>
    public class EyesTests
    {
        private static readonly int IrisAt = Shader.PropertyToID("_IrisAt");

        /// <summary>Bodies of every colour of eye the library has, and the one whose picture is laid out otherwise.</summary>
        private static readonly (string Id, bool Brown)[] Seen =
        {
            ("Female_Adult_11", true), ("Business_Female_01", true), ("Male_Adult_04", true), ("rel_MA15s", true), ("Wood_Male_01", true),
            ("Female_Adult_12", false), ("Female_Adult_04", false), ("Business_Male_03", false),
        };

        [UnityTearDown]
        public IEnumerator CleanUp() => BootTests.Clear();

        [UnityTest, Timeout(1200000)]
        public IEnumerator AnEyeKeepsTheColourItIsPaintedIn()
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            yield return BootTests.Clear();
            var catalog = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/SecondFace/People/Locomotion.controller");
            Assert.That(catalog != null && controller != null, Is.True, "the cast's catalogue and the locomotion controller");
            var square = new RenderTexture(512, 512, 24, RenderTextureFormat.ARGB32); var page = RenderTexture.GetTemporary(512, 512, 0, RenderTextureFormat.ARGB32);
            var wrong = new List<string>();
            for (var n = 0; n < Seen.Length; n++)
            {
                var (id, brown) = Seen[n];
                var go = Object.Instantiate(catalog.Get(id), Vector3.zero, Quaternion.Euler(0f, 180f, 0f)); go.name = "eyes_" + n;
                var anim = go.GetComponentInChildren<Animator>(); var ambient = PeopleService.Animate(anim, controller, go.name, !id.Contains("Female"));
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; ambient.MinGap = ambient.MaxGap = 600f;
                yield return new WaitForSeconds(0.5f);
                var (skin, slot) = Head(go);
                Assert.That(skin != null, Is.True, $"body {n} has a head");
                var own = skin.sharedMaterials; var place = own[slot].GetVector(IrisAt);
                var at = Points(skin, slot, new Vector2(place.x, place.y));
                Assert.That(at.Count, Is.GreaterThanOrEqualTo(2), $"body {n}: the iris lies on both eyeballs where its material says");
                var middle = Portraits.BetweenTheEyes(go);
                Assert.That(middle != null, Is.True, $"body {n} has eyes");
                foreach (var a in at) Assert.That(Vector3.Distance(a, middle.Value), Is.LessThan(0.05f), $"body {n}: an iris is on an eye");
                var asWas = own.Select(m => m).ToArray(); asWas[slot] = new Material(own[slot]);
                asWas[slot].SetVector(IrisAt, new Vector4(place.x, place.y, 1e-6f, 0f));
                var sheet = new Texture2D(512 * 4, 512, TextureFormat.RGB24, false); var close = new Color32[2][]; Vector2[] irises = null; var across = 0f;
                // (both close pictures within one frame: the same pose, so that nothing but the light on the iris can differ)
                for (var k = 0; k < 2; k++)
                {
                    skin.sharedMaterials = k == 0 ? asWas : own;
                    CastPicturesTests.Figure(go, square, 0f, 0f, 6f, 1.2f, middle.Value.y - go.transform.position.y);
                    CastPicturesTests.Copy(square, sheet, 512 * (2 + k), 0);
                    close[k] = sheet.GetPixels(512 * (2 + k), 0, 512, 512).Select(c => (Color32)c).ToArray();
                    var eye = Studio.Camera.transform; var half = Mathf.Tan(0.6f * Mathf.Deg2Rad);
                    irises = at.Select(a => eye.InverseTransformPoint(a)).Select(q => new Vector2(0.5f + q.x / (2f * q.z * half), 0.5f + q.y / (2f * q.z * half)) * 512f).ToArray();
                    across = 512f / (2f * eye.InverseTransformPoint(middle.Value).z * half);   // pixels to a metre at the eyes
                }
                for (var k = 0; k < 2; k++)
                {
                    skin.sharedMaterials = k == 0 ? asWas : own;
                    Portraits.Forget(go); var picture = Portraits.Of(go);
                    for (var f = 0; f < 240 && !Portraits.Ready(picture); f++) yield return null;
                    Graphics.Blit(picture, page); CastPicturesTests.Copy(page, sheet, 512 * k, 0);
                }
                sheet.Apply(); File.WriteAllBytes(Path.Combine(ScreenshotTests.OutDir(), $"eyes_{n}.jpg"), sheet.EncodeToJPG(94)); Object.Destroy(sheet);
                skin.sharedMaterials = own; Object.Destroy(asWas[slot]);
                // the ring of the iris outside the pupil, its lower half (the lid and the painted light lie over the upper); and all that is not an eye
                var read = new[] { new List<Vector3>(), new List<Vector3>() }; var far = 0;
                for (var i = 0; i < close[0].Length; i++)
                {
                    var p = new Vector2(i % 512 + 0.5f, i / 512 + 0.5f); var d = irises.Min(q => Vector2.Distance(p, q)) / across; var below = irises.Any(q => Vector2.Distance(p, q) / across < 0.006f && p.y < q.y);
                    if (d > 0.0025f && d < 0.0045f && below) { read[0].Add(Linear(close[0][i])); read[1].Add(Linear(close[1][i])); }
                    if (d > 0.009f && Mathf.Abs(close[0][i].r - close[1][i].r) + Mathf.Abs(close[0][i].g - close[1][i].g) + Mathf.Abs(close[0][i].b - close[1][i].b) > 12) far++;
                }
                var count = read[0].Count;
                Assert.That(count, Is.GreaterThan(60), $"body {n}: enough of the iris is seen to be read");
                // the middle pixel and not the mean: a light's own small reflection in the eye is white, and a few pixels of it outweigh the whole iris (on 52196366340 the mean said a brown
                // eye was hardly browner, 2.53 to 2.18, where the middle pixel says 2.8 to 4.8 and the picture shows it)
                Vector3 was = Middle(read[0]), now = Middle(read[1]);
                Debug.Log($"EyesTests: body {n} brown {brown}: the iris in linear light {was.x:0.000} {was.y:0.000} {was.z:0.000}, now {now.x:0.000} {now.y:0.000} {now.z:0.000}; red over blue {was.x / was.z:0.00}, now {now.x / now.z:0.00}; {count} pixels; elsewhere {far} differ");
                if (brown && !(now.x / now.z > was.x / was.z * 1.3f)) wrong.Add($"body {n}: a brown iris reads no browner ({was.x / was.z:0.00}, now {now.x / now.z:0.00})");
                // (single pixels on the hard edges of the lashes may fall one way or the other: six on one body of eight)
                if (far > 20) wrong.Add($"body {n}: {far} pixels away from the eyes are drawn otherwise");
                Portraits.Forget(go); Object.Destroy(go);
                yield return null;
            }
            RenderTexture.ReleaseTemporary(page); square.Release(); Object.Destroy(square);
            Assert.That(wrong, Is.Empty, string.Join("; ", wrong));
#else
            yield break;
#endif
        }

        private static Vector3 Middle(List<Vector3> of)
        {
            float At(System.Func<Vector3, float> part) => of.Select(part).OrderBy(x => x).ElementAt(of.Count / 2);
            return new Vector3(At(v => v.x), At(v => v.y), At(v => v.z));
        }

        private static Vector3 Linear(Color32 c) { var l = ((Color)c).linear; return new Vector3(l.r, l.g, l.b); }

        /// <summary>The finest of a body's skins that wears a head's material, and in which slot.</summary>
        private static (SkinnedMeshRenderer Skin, int Slot) Head(GameObject go)
        {
            SkinnedMeshRenderer best = null; var slot = -1;
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var i = System.Array.FindIndex(r.sharedMaterials, m => m != null && m.name.EndsWith("_head"));
                if (i >= 0 && r.sharedMesh != null && (best == null || r.sharedMesh.vertexCount > best.sharedMesh.vertexCount)) { best = r; slot = i; }
            }
            return (best, slot);
        }

        /// <summary>Where on the body, as it is posed, a point of the head's picture lies (world).</summary>
        private static List<Vector3> Points(SkinnedMeshRenderer skin, int slot, Vector2 uv)
        {
            var mesh = new Mesh(); skin.BakeMesh(mesh, true); var v = mesh.vertices; var t = mesh.uv; var tri = mesh.GetTriangles(slot); var found = new List<Vector3>();
            for (var i = 0; i < tri.Length; i += 3)
            {
                Vector2 a = t[tri[i]], b = t[tri[i + 1]] - a, c = t[tri[i + 2]] - a, p = uv - a; var area = b.x * c.y - b.y * c.x;
                if (Mathf.Abs(area) < 1e-10f) continue;
                float x = (p.x * c.y - p.y * c.x) / area, y = (b.x * p.y - b.y * p.x) / area;
                if (x < 0f || y < 0f || x + y > 1f) continue;
                var at = skin.transform.TransformPoint(v[tri[i]] + (v[tri[i + 1]] - v[tri[i]]) * x + (v[tri[i + 2]] - v[tri[i]]) * y);
                if (found.All(f => Vector3.Distance(f, at) > 0.01f)) found.Add(at);
            }
            Object.Destroy(mesh);
            return found;
        }
    }
}
