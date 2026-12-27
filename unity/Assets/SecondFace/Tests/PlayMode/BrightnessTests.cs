using System.Collections;
using NUnit.Framework;
using SecondFace.Game.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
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
            cam.clearFlags = CameraClearFlags.SolidColor; cam.cullingMask = 0; cam.enabled = false;
            Look.Apply(cam, AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/SecondFace/Settings/Look.asset"));
            var read = new float[4, 2];
            try
            {
                // (read as the places' pictures are, with room below a 255th of white. A night's ground came out at 1, 2 or 3 whole 255ths of the light and at nothing between them even so: the
                // look's own table had no finer steps, 2026-12-27; docs/qa/v1.md V147)
                for (var k = 0; k < 4; k++)
                {
                    Look.Bright(SecondFace.Core.Save.Settings.Brightnesses[k]);
                    for (var c = 0; c < 2; c++)
                    {
                        // (a night's ground, a fiftieth of white; and white)
                        cam.backgroundColor = c == 0 ? new Color(0.02f, 0.02f, 0.02f).gamma : Color.white;
                        for (var i = 0; i < 3; i++) yield return null;
                        read[k, c] = PlacesPlayTests.PixelsOf(cam, 160, 90)[45 * 160 + 80].g * 255f;
                    }
                }
            }
            finally { Look.Bright(0); Object.Destroy(go); }
            var said = $"night {read[0, 0]:0.0} {read[1, 0]:0.0} {read[2, 0]:0.0} {read[3, 0]:0.0}; white {read[0, 1]:0.0} {read[1, 1]:0.0} {read[2, 1]:0.0} {read[3, 1]:0.0}"; Debug.Log("Brightness: " + said);
            Assert.That(read[1, 0], Is.GreaterThan(5f), "the picture is drawn: " + said);
            for (var k = 1; k < 4; k++) Assert.That(read[k, 0], Is.GreaterThan(read[k - 1, 0] * 1.12f), "each step lifts a night's ground: " + said);
            Assert.That(read[0, 0], Is.GreaterThan(2f), "the darkest still shows it: " + said);
            // (white came out 3 in 100 lighter with two steps, where the night's ground came out more than twice as light, 2026-12-27)
            for (var k = 0; k < 4; k++) Assert.That(read[k, 1], Is.EqualTo(read[1, 1]).Within(read[1, 1] * 0.05f), "and leaves white nearly as it is: " + said);
        }

        /// <summary>The dark has steps of its own (docs/qa/v1.md V147): a row of greys, each a quarter lighter than the one before, from three thousandths of white up, comes out as a row that rises, and a
        /// grey stays a grey. With the look's table in the low range, 255 even steps of light for all of it, it did not. What the two make of a chart of colours is written down beside each other.</summary>
        [UnityTest]
        public IEnumerator TheDarkHasStepsOfItsOwn()
        {
            var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline; var was = pipeline.colorGradingMode;
            Assert.That(was, Is.EqualTo(ColorGradingMode.HighDynamicRange), "the look's table has room for the dark");
            var go = new GameObject("chart camera"); var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.cullingMask = 0; cam.enabled = false; cam.allowHDR = true;
            Look.Apply(cam, AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/SecondFace/Settings/Look.asset"));
            var chart = new System.Collections.Generic.List<Color>(); var greys = 0;
            for (var l = 0.003f; l < 1.6f; l *= 1.25f) { chart.Add(new Color(l, l, l)); greys++; }
            foreach (var l in new[] { 0.01f, 0.05f, 0.2f, 0.7f })
                foreach (var c in new[] { new Color(1f, 0.55f, 0.4f), new Color(1f, 0.25f, 0.15f), new Color(0.35f, 0.6f, 0.25f), new Color(0.3f, 0.45f, 1f), new Color(1f, 0.8f, 0.35f) }) chart.Add(new Color(c.r * l, c.g * l, c.b * l));
            var read = new Color[2, chart.Count];
            try
            {
                for (var m = 0; m < 2; m++)
                {
                    pipeline.colorGradingMode = m == 0 ? ColorGradingMode.LowDynamicRange : ColorGradingMode.HighDynamicRange; yield return null; yield return null;
                    for (var k = 0; k < chart.Count; k++) { cam.backgroundColor = chart[k].gamma; yield return null; read[m, k] = PlacesPlayTests.PixelsOf(cam, 160, 90)[45 * 160 + 80]; }
                }
            }
            finally { pipeline.colorGradingMode = was; Object.Destroy(go); }
            string Say(Color c) => $"{c.r * 255f:0.0} {c.g * 255f:0.0} {c.b * 255f:0.0}";
            for (var k = 0; k < chart.Count; k++) Debug.Log($"Chart: light {chart[k].r:0.0000} {chart[k].g:0.0000} {chart[k].b:0.0000}: low range {Say(read[0, k])}; high range {Say(read[1, k])}");
            for (var k = 1; k < greys && read[1, k - 1].g < 0.9f; k++) Assert.That(read[1, k].g, Is.GreaterThan(read[1, k - 1].g + 0.0003f), $"a grey of {chart[k].g:0.0000} is lighter than one of {chart[k - 1].g:0.0000}");
            for (var k = 0; k < greys; k++) Assert.That(Mathf.Max(Mathf.Abs(read[1, k].r - read[1, k].g), Mathf.Abs(read[1, k].b - read[1, k].g)), Is.LessThan(0.03f), $"a grey of {chart[k].g:0.0000} stays a grey: {Say(read[1, k])}");
        }
    }
}
