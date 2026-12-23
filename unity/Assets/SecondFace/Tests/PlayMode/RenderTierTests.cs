using System.Collections;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Save;
using SecondFace.Core.World;
using SecondFace.Game;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>The two rendering tiers (BUILD_PLAN §6.Q): Vulkan gets Forward+ and the GPU Resident Drawer, GLES3 plain
    /// Forward; the boot picks by graphics API.</summary>
    public class RenderTierTests
    {
        [Test]
        public void EachGraphicsApiGetsItsTier()
        {
            Assert.That(RenderTier.For(GraphicsDeviceType.Vulkan), Is.EqualTo(RenderTier.Vulkan));
            Assert.That(RenderTier.For(GraphicsDeviceType.OpenGLES3), Is.EqualTo(RenderTier.Gles));
            Assert.That(RenderTier.For(GraphicsDeviceType.OpenGLCore), Is.EqualTo(RenderTier.Gles), "anything else falls back to the safe tier");
        }

#if UNITY_EDITOR
        /// <summary>What a phone's build carries: both tiers (the fallback was left out of Android's to 2026-12-22, and a phone without
        /// Vulkan drew no world), and the haze as the sky draws it (its kind is set as the game runs, so no scene in the build says it).</summary>
        [Test]
        public void ThePhonesBuildCarriesBothTiersAndTheHaze()
        {
            foreach (var platform in new[] { "Android", "iPhone" })
                Assert.That(QualitySettings.GetActiveQualityLevelsForPlatform(platform), Is.EquivalentTo(new[] { 0, 1 }), platform);
            var g = new UnityEditor.SerializedObject(GraphicsSettings.GetGraphicsSettings());
            Assert.That(g.FindProperty("m_FogStripping").intValue, Is.EqualTo(1), "the kinds of haze are chosen, not guessed from the scenes");
            Assert.That(g.FindProperty("m_FogKeepExp2").boolValue, Is.True, "the sky's own kind");
        }
#endif

        [Test]
        public void TheQualityLevelsCarryTheirTiersPipelines()
        {
            var names = QualitySettings.names;
            Assert.That(names, Is.EqualTo(new[] { RenderTier.Vulkan, RenderTier.Gles }));
            var vulkan = QualitySettings.GetRenderPipelineAssetAt(0) as UniversalRenderPipelineAsset;
            var gles = QualitySettings.GetRenderPipelineAssetAt(1) as UniversalRenderPipelineAsset;
            Assert.That(vulkan, Is.Not.Null); Assert.That(gles, Is.Not.Null); Assert.That(vulkan, Is.Not.SameAs(gles));
            Assert.That(vulkan.gpuResidentDrawerMode, Is.EqualTo(GPUResidentDrawerMode.InstancedDrawing));
            Assert.That(gles.gpuResidentDrawerMode, Is.EqualTo(GPUResidentDrawerMode.Disabled));
            Assert.That(((UniversalRendererData)vulkan.rendererDataList[0]).renderingMode, Is.EqualTo(RenderingMode.ForwardPlus));
            Assert.That(((UniversalRendererData)gles.rendererDataList[0]).renderingMode, Is.EqualTo(RenderingMode.Forward));
            Assert.That(vulkan.useSRPBatcher && gles.useSRPBatcher, Is.True);
            // (both grade the picture: without the package's data a renderer draws no tone mapping and no grade, silently, and every
            // picture the tests took showed nights a phone draws nearly black as grey, to 2026-12-22)
            foreach (var p in new[] { vulkan, gles }) Assert.That(((UniversalRendererData)p.rendererDataList[0]).postProcessData, Is.Not.Null, p.name + ": the look's passes");
        }

        /// <summary>The sun's shadows: one map drawn over what the camera sees, a dot of it fine enough for an arm, the grade's reach at the
        /// most; and the project's own asset is as it was once the camera has gone.</summary>
        [Test]
        public void TheSunsShadowsAreDrawnOverWhatTheCameraSees()
        {
            for (var i = 0; i < 2; i++)
            {
                var a = (UniversalRenderPipelineAsset)QualitySettings.GetRenderPipelineAssetAt(i);
                Assert.That(a.shadowCascadeCount, Is.EqualTo(1), a.name + ": two maps halve each one's dots, and the first is spent on the air under the camera");
                Assert.That(a.cascadeBorder, Is.EqualTo((float)Quality.Fade).Within(1e-4f), a.name);
                Assert.That(a.shadowNormalBias, Is.LessThanOrEqualTo(0.35f), a.name + ": how far in a limb's shadow is drawn from its skin");
                Assert.That(a.mainLightShadowmapResolution, Is.GreaterThanOrEqualTo(2048), a.name);
            }
            var p = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline; var was = p.shadowDistance;
            try
            {
                SunReach.See(20f, 50f, 28f); var near = p.shadowDistance;
                Assert.That(near, Is.InRange(33f, 40f), "the game's own view");
                // (the map lies round a ball about what is seen, 1.37 times as wide as the reach; a limb's shadow is drawn in by the bias times the soft edge)
                Assert.That(near * 1.37f / p.mainLightShadowmapResolution * 2.5f * p.shadowNormalBias, Is.LessThan(0.025f), "an arm of ten centimetres keeps a shadow of five");
                SunReach.See(20.3f, 49.8f, 28f); Assert.That(p.shadowDistance, Is.EqualTo(near), "and holds while the camera eases");
                SunReach.See(8f, 50f, 28f); Assert.That(p.shadowDistance, Is.LessThan(17f), "finer from near by");
                SunReach.See(26f, 35f, 28f); Assert.That(p.shadowDistance, Is.EqualTo(SunReach.Most).Within(3f), "as far as it goes from the farthest");
                SunReach.See(20f, 15f, 28f); Assert.That(p.shadowDistance, Is.EqualTo(SunReach.Most), "out over the land");
            }
            finally { SunReach.Restore(); }
            Assert.That(p.shadowDistance, Is.EqualTo(was));
        }

        /// <summary>What the player chose reaches the renderer, and nothing of it stays behind on the project's own assets (on a phone the
        /// service is made at the start; here only by a test).</summary>
        [UnityTest]
        public IEnumerator TheLooksGradeReachesTheRenderer()
        {
            var was = (GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset, QualitySettings.lodBias, Application.targetFrameRate, QualitySettings.vSyncCount);
            Assert.That(was.Item1, Is.Not.Null);
            var its = (was.Item1.renderScale, was.Item1.shadowDistance, was.Item1.shadowCascadeCount);
            var terrain = Terrain.CreateTerrainGameObject(new TerrainData()).GetComponent<Terrain>();
            var service = QualityService.Create(null);
            var look = new GameObject(Look.VolumeName).AddComponent<Volume>(); look.isGlobal = true;
            look.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>(); look.sharedProfile.Add<Bloom>();
            try
            {
                foreach (var choice in new[] { "low", "mid", "high" })
                {
                    service.Apply(new Settings { Graphics = choice });
                    yield return null;
                    var p = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline; var want = Quality.Of(Quality.Chosen(choice, Grade.Mid));
                    Assert.That(p, Is.Not.SameAs(was.Item1), "the project's own asset is left alone");
                    Assert.That(p.renderScale, Is.EqualTo(want.Scale).Within(0.011f), choice);
                    Assert.That(p.shadowDistance, Is.EqualTo(want.Shadows)); Assert.That(p.shadowCascadeCount, Is.EqualTo(1));
                    Assert.That(terrain.detailObjectDensity, Is.EqualTo(want.Growth).Within(0.01f)); Assert.That(terrain.detailObjectDistance, Is.EqualTo(want.GrowthReach));
                    Assert.That(Application.targetFrameRate, Is.EqualTo(want.Frames));
                    Assert.That(look.profile.TryGet<Bloom>(out var glow) && glow.active, Is.EqualTo(want.Glow), choice + ": the glow");
                    Assert.That(look.sharedProfile.TryGet<Bloom>(out var its0) && its0.active, Is.True, "the project's own look is left alone");
                }
                service.Apply(new Settings { Graphics = "low", Frames = 60 });
                Assert.That(Application.targetFrameRate, Is.EqualTo(60), "the frames are the player's to choose");
            }
            finally { Object.DestroyImmediate(service.gameObject); Object.DestroyImmediate(look.gameObject); Object.DestroyImmediate(terrain.gameObject); Application.targetFrameRate = was.Item3; }
            yield return null;
            Assert.That(GraphicsSettings.currentRenderPipeline, Is.SameAs(was.Item1));
            Assert.That((was.Item1.renderScale, was.Item1.shadowDistance, was.Item1.shadowCascadeCount), Is.EqualTo(its));
            Assert.That((QualitySettings.lodBias, QualitySettings.vSyncCount), Is.EqualTo((was.Item2, was.Item4)));
        }
    }
}
