using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Npc;
using SecondFace.Game.People;
using SecondFace.Game.Play;
using SecondFace.Game.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>
    /// The scars and tattoos of the library's people (<see cref="FaceMarks"/>): every one the player may choose has its map at its own size;
    /// laid on a face it changes their skin where it lies and nothing anywhere else, comes off again, and is drawn once, not at every touch;
    /// and everybody written with a scar has one that can be drawn. Pictures: face_marks_&lt;person&gt; (all sixteen on the figure of creation).
    /// </summary>
    public class FaceMarksTests
    {
        private static WorldAssets Assets => AssetDatabase.LoadAssetAtPath<WorldAssets>("Assets/SecondFace/World/WorldAssets.asset");

        [Test]
        public void EveryScarAndTattooHasItsMap()
        {
            Assert.That(FaceMarks.Places.Keys, Is.EquivalentTo(Looks.Scars.Concat(Looks.Tattoos)));
            foreach (var (id, at) in FaceMarks.Places)
            {
                var map = Resources.Load<Texture2D>("Marks/" + id);
                Assert.That(map, Is.Not.Null, id);
                Assert.That((map.width, map.height), Is.EqualTo(((int)at.width, (int)at.height)), id + ": its own size");
                Assert.That(at.xMin >= 0 && at.yMin >= 0 && at.xMax <= FaceMarks.Layout && at.yMax <= FaceMarks.Layout, Is.True, id);
            }
        }

        [Test]
        public void WhoeverIsWrittenWithAScarHasOneToBeSeen()
        {
            UiTests.Content();
            var scarred = Registry.Npcs.Values.Where(n => n.Look?.Over?["scars"] is Newtonsoft.Json.Linq.JArray { Count: > 0 }).ToList();
            Assert.That(scarred.Count, Is.GreaterThan(30));
            foreach (var n in scarred) Assert.That(FaceMarks.Known(Bodies.ScarOf(n.Look.Over)), Is.True, n.Id);
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator AMarkLiesInTheSkinAndNowhereElse()
        {
            var assets = Assets;
            Assert.That(assets != null && assets.Rocketbox != null, Is.True, "the library's people");
            foreach (var id in new[] { "Female_Adult_12", "Male_Adult_12" })
            {
                var look = new PlayerLook { Rb = id, Body = RbPeople.Of(id).Male ? "m" : "f" };
                var figure = Figure.Create(assets.Rocketbox.Get(id), assets.Locomotion, 720, 800);
                Texture2D sheet = null;
                try
                {
                    figure.Close = true; figure.Look(look);
                    var own = Head(figure);
                    Assert.That(AgedFace.Put(figure.Body, look, 0), Is.Null, "no years and no marks: as photographed");
                    var before = Read(own);
                    sheet = new Texture2D(8 * 360, 2 * 400, TextureFormat.RGBA32, false);
                    var all = Looks.Scars.Concat(Looks.Tattoos).ToList();
                    for (var k = 0; k < all.Count; k++)
                    {
                        var mark = all[k];
                        var scar = System.Array.IndexOf(Looks.Scars, mark) >= 0;
                        look.Scar = scar ? mark : null; look.Tattoo = scar ? null : mark;
                        var worn = AgedFace.Put(figure.Body, look, 0);
                        Assert.That(worn, Is.Not.Null, mark);
                        Assert.That(worn.Worn.Count(), Is.EqualTo(scar ? 2 : 1), mark + ": the colour, and a scar's relief; no more is made");
                        var first = worn.Worn.First();
                        AgedFace.Put(figure.Body, look, 0);
                        Assert.That(worn.Worn.First(), Is.SameAs(first), mark + ": drawn once");
                        Assert.That(Head(figure), Is.SameAs(first), mark + ": worn by the head");
                        var after = Read(first);
                        Assert.That(after.Length, Is.EqualTo(before.Length));
                        var at = FaceMarks.Places[mark];
                        var side = first.width; var s = side / FaceMarks.Layout;
                        int inside = 0, outside = 0;
                        for (var i = 0; i < after.Length; i++)
                        {
                            var d = Mathf.Max(Mathf.Abs(after[i].r - before[i].r), Mathf.Abs(after[i].g - before[i].g), Mathf.Abs(after[i].b - before[i].b));
                            if (d <= 3) continue;
                            float x = i % side, y = side - 1 - i / side;
                            if (x >= at.xMin * s - 1 && x <= at.xMax * s + 1 && y >= at.yMin * s - 1 && y <= at.yMax * s + 1) inside++; else outside++;
                        }
                        Assert.That(outside, Is.EqualTo(0), $"{id} {mark}: the rest of the face is their own");
                        Assert.That(inside, FaceMarks.Under(mark, id) ? Is.LessThan(60) : Is.GreaterThan(60), $"{id} {mark}: it is to be seen, unless their hair lies over it");
                        figure.Yaw = FaceMarks.Turn(mark);
                        for (var i = 0; i < 2; i++) yield return null;
                        figure.Draw();
                        var tile = RenderTexture.GetTemporary(360, 400, 0, figure.Texture.graphicsFormat);
                        Graphics.Blit(figure.Texture, tile);
                        var was = RenderTexture.active; RenderTexture.active = tile;
                        sheet.ReadPixels(new Rect(0, 0, 360, 400), k % 8 * 360, (1 - k / 8) * 400);
                        RenderTexture.active = was; RenderTexture.ReleaseTemporary(tile);
                    }
                    look.Scar = look.Tattoo = null;
                    Assert.That(AgedFace.Put(figure.Body, look, 0), Is.Null);
                    Assert.That(Head(figure), Is.SameAs(own), "and off again: their own photograph");
                    sheet.Apply();
                    File.WriteAllBytes(Path.Combine(ScreenshotTests.OutDir(), "face_marks_" + id + ".png"), sheet.EncodeToPNG());
                }
                finally { figure.Dispose(); if (sheet != null) Object.Destroy(sheet); }
                yield return null;
            }
        }

        /// <summary>The colour the head is drawn with: its block's, or the material's own.</summary>
        private static Texture Head(Figure figure)
        {
            var block = new MaterialPropertyBlock();
            foreach (var r in figure.Body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                for (var i = 0; i < r.sharedMaterials.Length; i++)
                {
                    var m = r.sharedMaterials[i];
                    if (m == null || !m.name.EndsWith("_head")) continue;
                    r.GetPropertyBlock(block, i);
                    var t = block.GetTexture("_BaseMap");
                    return t != null ? t : m.GetTexture("_BaseMap");
                }
            return null;
        }

        private static Color32[] Read(Texture from)
        {
            var rt = RenderTexture.GetTemporary(from.width, from.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(from, rt);
            var was = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(from.width, from.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, from.width, from.height), 0, 0); tex.Apply();
            RenderTexture.active = was; RenderTexture.ReleaseTemporary(rt);
            var px = tex.GetPixels32(); Object.Destroy(tex);
            return px;
        }
    }
}
