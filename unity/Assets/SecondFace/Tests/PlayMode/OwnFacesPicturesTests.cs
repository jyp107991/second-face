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
    }
}
