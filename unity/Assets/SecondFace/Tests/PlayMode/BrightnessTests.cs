using System.Collections;
using NUnit.Framework;
using SecondFace.Game.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>The player's own brightness (Core <c>Settings.Brightness</c>, Game <see cref="Look.Bright"/>) on the picture as the game grades it.</summary>
    public sealed class BrightnessTests
    {
        [UnityTest]
        public IEnumerator AStepBrighterLiftsTheDarkAndLeavesTheLight()
        {
            var go = new GameObject("brightness camera"); var cam = go.AddComponent<Camera>();
            var rt = new RenderTexture(160, 90, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            cam.clearFlags = CameraClearFlags.SolidColor; cam.cullingMask = 0; cam.targetTexture = rt;
            Look.Apply(cam, AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/SecondFace/Settings/Look.asset"));
            var read = new float[4, 2];
            try
            {
                // (a camera's first frames come before its grading is up: the darkest step, read first, twice came out as the picture as made, the second time after 40 frames,
                // which pass in no time with nothing to draw, 2026-12-27: so it waits by the clock and reads the darkest last)
                Look.Bright(SecondFace.Core.Save.Settings.Brightnesses[0]); cam.backgroundColor = Color.gray;
                for (var until = Time.realtimeSinceStartup + 4f; Time.realtimeSinceStartup < until;) yield return null;
                foreach (var k in new[] { 1, 2, 3, 0 })
                {
                    Look.Bright(SecondFace.Core.Save.Settings.Brightnesses[k]);
                    for (var c = 0; c < 2; c++)
                    {
                        // (a night's ground, a fiftieth of white; and white)
                        cam.backgroundColor = c == 0 ? new Color(0.02f, 0.02f, 0.02f).gamma : Color.white;
                        for (var i = 0; i < 3; i++) yield return null;
                        var was = RenderTexture.active; RenderTexture.active = rt; tex.ReadPixels(new Rect(80, 45, 1, 1), 0, 0); tex.Apply(); RenderTexture.active = was;
                        read[k, c] = tex.GetPixel(0, 0).g * 255f;
                    }
                }
            }
            finally { Look.Bright(0); cam.targetTexture = null; Object.Destroy(go); Object.Destroy(rt); Object.Destroy(tex); }
            var said = $"night {read[0, 0]:0} {read[1, 0]:0} {read[2, 0]:0} {read[3, 0]:0}; white {read[0, 1]:0} {read[1, 1]:0} {read[2, 1]:0} {read[3, 1]:0}"; Debug.Log("Brightness: " + said);
            Assert.That(read[1, 0], Is.GreaterThan(5f), "the picture is drawn: " + said);
            for (var k = 1; k < 4; k++) Assert.That(read[k, 0], Is.GreaterThan(read[k - 1, 0] * 1.12f), "each step lifts a night's ground: " + said);
            Assert.That(read[0, 0], Is.GreaterThan(2f), "the darkest still shows it: " + said);
            // (white came out 3 in 100 lighter with two steps, where the night's ground came out more than twice as light, 2026-12-27)
            for (var k = 0; k < 4; k++) Assert.That(read[k, 1], Is.EqualTo(read[1, 1]).Within(read[1, 1] * 0.05f), "and leaves white nearly as it is: " + said);
        }
    }
}
