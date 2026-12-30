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
    /// Everyone with a name, as the player meets them: their picture on a page (<see cref="Portraits"/>) and their whole figure from the lowest
    /// the game's camera comes, made as the world makes them (body, dyes, the years on their face, the idle), those of one face
    /// beside each other and the younger first. For a reviewer's eyes (docs/QA.md): cast_faces_&lt;n&gt;.jpg, forty to a sheet in eight across, and
    /// cast_figures_&lt;n&gt;.jpg, the same forty in ten across; who is where stands in test-results/cast_pictures.csv alone (it names people of the story).
    /// The test itself asks only that somebody is in every picture.
    /// </summary>
    public class CastPicturesTests
    {
        private const int Sheet = 40, Face = 256, FigureW = 160, FigureH = 320;

        [UnityTearDown]
        public IEnumerator CleanUp() => BootTests.Clear();

        [UnityTest, Timeout(10800000), Category("Heavy")]
        public IEnumerator EveryNamedPersonsFaceAndFigure()
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            yield return BootTests.Clear();
            UiTests.Content();
            var catalog = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/SecondFace/People/Locomotion.controller");
            Assert.That(catalog != null && controller != null, Is.True, "the cast's catalogue and the locomotion controller");
            var built = catalog.Ids(); var avoid = new HashSet<string>(RbPeople.Everyone.Where(q => !built.Contains(q.Id)).Select(q => q.Id));
            RbPerson BodyOf(NpcDef def)
            {
                var male = Routine.Male(def.Look); var rb = RbPeople.Named(def, male);
                if (rb == null || !built.Contains(rb.Id)) rb = RbPeople.Pick(def.Id, male, def.Look?.Age ?? 35.0, def.Role, def.Look?.Ancestry, avoid);
                return rb != null && built.Contains(rb.Id) ? rb : null;
            }
            var all = Registry.Npcs.Values.Select(d => (Def: d, Rb: BodyOf(d))).Where(x => x.Rb != null)
                .OrderBy(x => RbCastData.FaceOf(x.Rb.Id), System.StringComparer.Ordinal).ThenBy(x => x.Def.Look?.Age ?? 35.0).ThenBy(x => x.Def.Id, System.StringComparer.Ordinal).ToList();
            Assert.That(all.Count, Is.GreaterThan(400), "the content's named people");
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = new Vector3(20f, 1f, 20f);
            var results = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results")); Directory.CreateDirectory(results);
            var csv = new List<string> { "sheet,tile,id,body,face,age,years_on,role" }; var empty = new List<string>();
            for (var s = 0; s * Sheet < all.Count; s++)
            {
                var here = all.Skip(s * Sheet).Take(Sheet).ToList(); var made = new List<GameObject>();
                for (var i = 0; i < here.Count; i++)
                {
                    var (def, rb) = here[i];
                    var go = Object.Instantiate(catalog.Get(rb.Id), new Vector3(i % 8 * 3f - 10f, 0f, i / 8 * 3f), Quaternion.Euler(0f, 180f, 0f)); go.name = "cast_" + i;
                    RbDress.Apply(go, RbPeople.DyesFor(rb, def.Id, def.Role, def.Faction)); TheirAge.Put(go, def, rb, TheirAge.Close);
                    var anim = go.GetComponentInChildren<Animator>(); var ambient = PeopleService.Animate(anim, controller, def.Id, rb.Male);
                    anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; ambient.MinGap = ambient.MaxGap = 600f;
                    made.Add(go);
                    csv.Add($"{s},{i},{def.Id},{rb.Id},{RbCastData.FaceOf(rb.Id)},{(def.Look?.Age ?? -1):0},{Ageing.YearsOn(def.Look?.Age, rb)},{def.Role}");
                    if (i % 8 == 7) yield return null;
                }
                yield return new WaitForSeconds(1.5f);
                var pages = made.Select(g => Portraits.Of(g)).ToList();
                for (var f = 0; f < 120 && !pages.All(Portraits.Ready); f++) yield return null;
                var faces = new Texture2D(8 * Face, 5 * Face, TextureFormat.RGB24, false); var figures = new Texture2D(10 * FigureW, 4 * FigureH, TextureFormat.RGB24, false);
                Fill(faces); Fill(figures);
                var small = RenderTexture.GetTemporary(Face, Face, 0, RenderTextureFormat.ARGB32); var tall = new RenderTexture(FigureW, FigureH, 24, RenderTextureFormat.ARGB32);
                for (var i = 0; i < made.Count; i++)
                {
                    Graphics.Blit(pages[i], small);
                    if (Copy(small, faces, i % 8 * Face, (4 - i / 8) * Face) < 0.15f) empty.Add($"{s}/{i}: nobody on the page");
                    Figure(made[i], tall);
                    if (Copy(tall, figures, i % 10 * FigureW, (3 - i / 10) * FigureH) < 0.03f)   // (somebody in browns stands out of the backdrop by a face, two hands and little else: 7 in 100)
                        empty.Add($"{s}/{i}: nobody in the figure's picture");
                }
                RenderTexture.ReleaseTemporary(small); tall.Release(); Object.Destroy(tall);
                faces.Apply(); figures.Apply();
                File.WriteAllBytes(Path.Combine(ScreenshotTests.OutDir(), $"cast_faces_{s:00}.jpg"), faces.EncodeToJPG(90)); File.WriteAllBytes(Path.Combine(ScreenshotTests.OutDir(), $"cast_figures_{s:00}.jpg"), figures.EncodeToJPG(90));
                Object.Destroy(faces); Object.Destroy(figures);
                foreach (var g in made) { Portraits.Forget(g); Object.Destroy(g); }
                yield return null;
                File.WriteAllLines(Path.Combine(results, "cast_pictures.csv"), csv);
                Debug.Log($"CastPictures: sheet {s}, {here.Count} people");
            }
            Object.Destroy(ground);
            Assert.That(empty, Is.Empty, string.Join("; ", empty.Take(20)));
#else
            yield break;
#endif
        }

        /// <summary>The whole of them, turned a little, from 35 degrees over the level (the lowest the game's camera comes) or as asked (or their head alone: <paramref name="high"/> the
        /// height looked at, m), in the studio's light; <paramref name="fine"/>: with a portrait's smooth edges.</summary>
        internal static void Figure(GameObject person, RenderTexture to, float yaw = -25f, float pitch = 35f, float far = 6f, float wide = 19f, float high = 0.88f, bool fine = false)
        {
            var forward = person.transform.forward; var eyes = Portraits.BetweenTheEyes(person);
            if (eyes is { } e) { var look = Vector3.ProjectOnPlane(e - person.transform.position, Vector3.up); if (Vector3.Dot(look, forward) < 0f) forward = -forward; }
            var middle = person.transform.position + Vector3.up * high; var from = Quaternion.AngleAxis(yaw, Vector3.up) * forward;
            var camera = Studio.Camera; camera.transform.position = middle + (from * Mathf.Cos(pitch * Mathf.Deg2Rad) + Vector3.up * Mathf.Sin(pitch * Mathf.Deg2Rad)) * far; camera.transform.LookAt(middle);
            camera.fieldOfView = wide; camera.backgroundColor = Portraits.Backdrop; Studio.Light(forward);
            var shown = Portraits.Shown(person); var layers = shown.Select(r => r.gameObject.layer).ToArray();
            foreach (var r in shown) r.gameObject.layer = Studio.Layer;
            var lod = person.GetComponentInChildren<LODGroup>(); if (lod != null) lod.ForceLOD(0);
            try { if (fine) Studio.Fine(to); else Studio.Render(to); }
            finally { for (var i = 0; i < shown.Length; i++) shown[i].gameObject.layer = layers[i]; if (lod != null) lod.ForceLOD(-1); }
        }

        private static void Fill(Texture2D t) => t.SetPixels32(Enumerable.Repeat((Color32)Portraits.Backdrop, t.width * t.height).ToArray());

        /// <summary>Puts a picture into a sheet; what share of it is not the bare backdrop.</summary>
        internal static float Copy(RenderTexture from, Texture2D sheet, int x, int y)
        {
            var t = new Texture2D(from.width, from.height, TextureFormat.RGB24, false); var active = RenderTexture.active; RenderTexture.active = from;
            t.ReadPixels(new Rect(0, 0, from.width, from.height), 0, 0); RenderTexture.active = active;
            var px = t.GetPixels32(); var bare = px[(from.height - 1) * from.width]; sheet.SetPixels32(x, y, from.width, from.height, px); Object.Destroy(t);
            return px.Count(c => Mathf.Abs(c.r - bare.r) + Mathf.Abs(c.g - bare.g) + Mathf.Abs(c.b - bare.b) > 24) / (float)px.Length;
        }
    }
}
