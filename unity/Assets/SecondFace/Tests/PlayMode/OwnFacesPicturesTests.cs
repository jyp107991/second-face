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
    /// The people with a face made for them, as the game makes them: each one's page, their head from the front, the side and behind, and their
    /// whole figure from the lowest the game's camera comes. One picture each (own_&lt;body&gt;.jpg), for a reviewer's eyes; who wears which stands
    /// in test-results/own_faces.csv alone. The test itself asks only that somebody is in every picture.
    /// </summary>
    public class OwnFacesPicturesTests
    {
        [UnityTearDown]
        public IEnumerator CleanUp() => BootTests.Clear();

        [UnityTest, Timeout(3600000), Category("Heavy")]
        public IEnumerator EveryFaceMadeForSomebody()
        {
#if UNITY_EDITOR
            const int Side = 480, Wide = 300, Tall = 600;
            LogAssert.ignoreFailingMessages = true;
            yield return BootTests.Clear();
            UiTests.Content();
            var catalog = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/SecondFace/People/Locomotion.controller");
            Assert.That(catalog != null && controller != null, Is.True, "the cast's catalogue and the locomotion controller");
            var built = catalog.Ids();
            var named = Registry.Npcs.Values.Select(d => (Def: d, Rb: RbPeople.Named(d, Routine.Male(d.Look)))).Where(x => x.Rb != null).ToList();
            var results = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results")); Directory.CreateDirectory(results);
            var csv = new List<string> { "body,built,first,others" }; var empty = new List<string>();
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = new Vector3(20f, 1f, 20f);
            var page = RenderTexture.GetTemporary(Side, Side, 0, RenderTextureFormat.ARGB32); var head = new RenderTexture(Side, Side, 24, RenderTextureFormat.ARGB32); var tall = new RenderTexture(Wide, Tall, 24, RenderTextureFormat.ARGB32);
            foreach (var body in RbPeople.Principals)
            {
                var who = named.Where(x => x.Rb.Id == body.Id).Select(x => x.Def).OrderBy(d => d.Id, System.StringComparer.Ordinal).ToList();
                csv.Add($"{body.Id},{built.Contains(body.Id)},{who.FirstOrDefault()?.Id},{who.Count}");
                if (who.Count == 0 || !built.Contains(body.Id)) { empty.Add($"{body.Id}: {(who.Count == 0 ? "nobody wears it" : "not built")}"); continue; }
                var def = who[0];
                var go = Object.Instantiate(catalog.Get(body.Id), Vector3.zero, Quaternion.Euler(0f, 180f, 0f)); go.name = "own_" + body.Id;
                RbDress.Apply(go, RbPeople.DyesFor(body, def.Id, def.Role, def.Faction)); TheirAge.Put(go, def, body, TheirAge.Close);
                var anim = go.GetComponentInChildren<Animator>(); var ambient = PeopleService.Animate(anim, controller, def.Id, body.Male);
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; ambient.MinGap = ambient.MaxGap = 600f;
                yield return new WaitForSeconds(1.2f);
                var portrait = Portraits.Of(go, "", Side);   // (at the sheet's own size: the page's 256 drawn up to it showed steps the game does not)
                for (var f = 0; f < 120 && !Portraits.Ready(portrait); f++) yield return null;
                var sheet = new Texture2D(Side * 2 + Wide, Side * 2, TextureFormat.RGB24, false);
                sheet.SetPixels32(Enumerable.Repeat((Color32)Portraits.Backdrop, sheet.width * sheet.height).ToArray());
                Graphics.Blit(portrait, page);
                if (CastPicturesTests.Copy(page, sheet, 0, Side) < 0.15f) empty.Add($"{body.Id}: nobody on the page");
                var high = Portraits.BetweenTheEyes(go) is { } e ? e.y - go.transform.position.y : 1.6f;
                CastPicturesTests.Figure(go, head, -20f, 6f, 2f, 13f, high, true); CastPicturesTests.Copy(head, sheet, Side, Side);
                CastPicturesTests.Figure(go, head, -85f, 6f, 2f, 13f, high, true); CastPicturesTests.Copy(head, sheet, 0, 0);
                CastPicturesTests.Figure(go, head, 160f, 20f, 2f, 13f, high, true); CastPicturesTests.Copy(head, sheet, Side, 0);
                CastPicturesTests.Figure(go, tall, fine: true);
                if (CastPicturesTests.Copy(tall, sheet, Side * 2, Side - Tall / 2) < 0.03f) empty.Add($"{body.Id}: nobody in the figure's picture");
                sheet.Apply(); File.WriteAllBytes(Path.Combine(ScreenshotTests.OutDir(), $"own_{body.Id}.jpg"), sheet.EncodeToJPG(92));
                Object.Destroy(sheet); Portraits.Forget(go); Object.Destroy(go);
                File.WriteAllLines(Path.Combine(results, "own_faces.csv"), csv);
                yield return null;
            }
            RenderTexture.ReleaseTemporary(page); head.Release(); tall.Release(); Object.Destroy(head); Object.Destroy(tall); Object.Destroy(ground);
            Assert.That(empty, Is.Empty, string.Join("; ", empty.Take(20)));
#else
            yield break;
#endif
        }

        /// <summary>Hair as play shows it (tools/unity/people/hair/README.md, the five tests of a haircut): the head turned as far as <see cref="Gaze"/> turns it, to one side and
        /// down and to the other and up, from the front, the side and behind; from above at the conversation's own pitch, near; and at a phone's own size (1,080 lines, no smoothing)
        /// from the conversation's distance and from the nearest the game's camera comes. One picture each (hair_&lt;body&gt;.jpg), for a reviewer's eyes: the people whose hair is made
        /// by our tools, and four of the library's best beside them.</summary>
        [UnityTest, Timeout(3600000), Category("Heavy")]
        public IEnumerator HairFromAboveAndTurned()
        {
#if UNITY_EDITOR
            const int Side = 360; const float Lines = 1080f;
            string[] whose = { "own_F1", "own_F8", "own_N11", "own_N12", "own_W5", "own_W6", "own_W7", "own_F2", "own_F7", "own_F9", "own_N1", "own_N2", "own_N5", "own_N6", "own_N9", "own_N14", "own_P1", "own_F3", "own_F4", "own_F5", "own_F6", "own_N3", "own_N4", "own_N7", "own_N13", "own_N15",
                "own_P2", "own_P3", "own_P4", "own_P5", "own_P6", "own_P7", "own_P23", "own_P24", "own_P25", "own_P32", "own_P49", "own_P50", "own_P51", "own_P69", "own_P70",
                "own_P26", "own_P47", "own_P48", "own_P52", "own_P54", "own_P80", "own_P81",
                "own_P9", "own_P14", "own_P21", "own_P33", "own_P68", "own_P71", "own_P72", "own_P73",
                "own_P8", "own_P10", "own_P12", "own_P16", "own_P18", "own_P62", "own_P64",
                "own_P13", "own_P17", "own_P60",
                "own_P11", "own_P31", "own_P74", "own_P15", "own_P58" };
            LogAssert.ignoreFailingMessages = true;
            yield return BootTests.Clear();
            UiTests.Content();
            var catalog = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/SecondFace/People/Locomotion.controller");
            Assert.That(catalog != null && controller != null, Is.True, "the cast's catalogue and the locomotion controller");
            var built = catalog.Ids(); var named = Registry.Npcs.Values.Select(d => (Def: d, Rb: RbPeople.Named(d, Routine.Male(d.Look)))).Where(x => x.Rb != null).ToList();
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = new Vector3(20f, 1f, 20f);
            var to = new RenderTexture(Side, Side, 24, RenderTextureFormat.ARGB32); var seen = new GameObject("looked at"); var empty = new List<string>();
            foreach (var body in RbPeople.Principals.Where(b => whose.Contains(b.Id)))
            {
                var def = named.Where(x => x.Rb.Id == body.Id).Select(x => x.Def).OrderBy(d => d.Id, System.StringComparer.Ordinal).FirstOrDefault();
                if (def == null || !built.Contains(body.Id)) { empty.Add($"{body.Id}: {(def == null ? "nobody wears it" : "not built")}"); continue; }
                var go = Object.Instantiate(catalog.Get(body.Id), Vector3.zero, Quaternion.Euler(0f, 180f, 0f)); go.name = "hair_" + body.Id;
                RbDress.Apply(go, RbPeople.DyesFor(body, def.Id, def.Role, def.Faction)); TheirAge.Put(go, def, body, TheirAge.Close);
                var anim = go.GetComponentInChildren<Animator>(); var ambient = PeopleService.Animate(anim, controller, def.Id, body.Male);
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; ambient.MinGap = ambient.MaxGap = 600f;
                yield return new WaitForSeconds(1f);
                var gaze = anim.GetComponent<Gaze>(); var eyes = Portraits.BetweenTheEyes(go) ?? go.transform.position + Vector3.up * 1.6f; var high = eyes.y - go.transform.position.y;
                var front = Vector3.ProjectOnPlane(eyes - go.transform.position, Vector3.up); front = Vector3.Dot(front, go.transform.forward) < 0f ? -go.transform.forward : go.transform.forward;
                var sheet = new Texture2D(Side * 5, Side * 2, TextureFormat.RGB24, false);
                void Take(int column, int row, float yaw, float pitch, float far, float wide, bool fine)
                { CastPicturesTests.Figure(go, to, yaw, pitch, far, wide, high, fine); if (CastPicturesTests.Copy(to, sheet, column * Side, (1 - row) * Side) < 0.01f) empty.Add($"{body.Id}: nobody at {column}, {row}"); }
                var phone = 2f * Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(ConversationCamera.FieldOfView * 0.5f * Mathf.Deg2Rad) * Side / Lines);
                for (var turn = 0; turn < 2; turn++)
                {
                    var round = turn == 0 ? 60f : -60f;   // (past what the head turns: Gaze holds it at its own limit)
                    seen.transform.position = eyes + Quaternion.AngleAxis(round, Vector3.up) * front * 2f + Vector3.up * (turn == 0 ? -1.2f : 0.8f);
                    if (gaze != null) gaze.Target = seen.transform;
                    yield return new WaitForSeconds(1.2f);
                    Take(0, turn, -round * 0.4f, 6f, 2f, 13f, true); Take(1, turn, -round * 1.6f, 6f, 2f, 13f, true); Take(2, turn, 180f - round * 0.5f, 14f, 2f, 13f, true);
                    Take(3, turn, turn == 0 ? 25f : 200f, ConversationCamera.Pitch, 2f, 13f, true);
                    var off = turn == 0 ? ConversationCamera.Distance : OrbitRig.MinDistance; Take(4, turn, 25f, ConversationCamera.Pitch, off, phone, false);
                }
                sheet.Apply(); File.WriteAllBytes(Path.Combine(ScreenshotTests.OutDir(), $"hair_{body.Id}.jpg"), sheet.EncodeToJPG(92));
                Object.Destroy(sheet); Portraits.Forget(go); Object.Destroy(go);
                yield return null;
            }
            to.Release(); Object.Destroy(to); Object.Destroy(seen); Object.Destroy(ground);
            Assert.That(empty, Is.Empty, string.Join("; ", empty.Take(20)));
#else
            yield break;
#endif
        }
    }
}
