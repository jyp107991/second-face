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
            foreach (var p in new[] { vulkan, gles }) Assert.That(((UniversalRendererData)p.rendererDataList[0]).copyDepthMode, Is.EqualTo(CopyDepthMode.AfterOpaques), "the lamps' light reads the depth among what is see-through");
            // (both grade the picture: without the package's data a renderer draws no tone mapping and no grade, silently, and every
            // picture the tests took showed nights a phone draws nearly black as grey, to 2026-12-22)
            foreach (var p in new[] { vulkan, gles }) Assert.That(((UniversalRendererData)p.rendererDataList[0]).postProcessData, Is.Not.Null, p.name + ": the look's passes");
        }

        /// <summary>An arm throws a shadow. A thing's shadow is drawn in from its skin on every side by the normal bias times the soft edge
        /// times a texel: at a bias of one that was 7 cm near by and 23 beyond twenty metres, and arms, legs and rails threw none (seen
        /// 2026-12-22). At the game's own view an arm of ten centimetres keeps five of them.</summary>
        [Test]
        public void AnArmThrowsAShadow()
        {
            const float v = 0.2493f, h = v * 20f / 9f, soft = 2.5f;   // (the game's lens on a 20:9 screen; URP's medium soft shadow, ShadowUtils)
            for (var i = 0; i < 2; i++)
            {
                var a = (UniversalRenderPipelineAsset)QualitySettings.GetRenderPipelineAssetAt(i);
                Assert.That(a.shadowCascadeCount, Is.EqualTo(1), a.name);
                var reach = ShadowReach.Of(ShadowReach.Furthest(1.3f + 20f * 0.766f, -0.766f, 0.643f, 0f, v, h), a.shadowDistance, 0f);
                Assert.That(reach, Is.LessThan(45f), "the game's own view");
                Assert.That(ShadowReach.Texel(reach, v, h, a.mainLightShadowmapResolution) * soft * a.shadowNormalBias, Is.LessThan(0.025f), a.name);
            }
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
                    Assert.That(p.shadowDistance, Is.EqualTo(want.Shadows)); Assert.That(p.shadowCascadeCount, Is.EqualTo(want.Cascades));
                    Assert.That(terrain.detailObjectDensity, Is.EqualTo(want.Growth).Within(0.01f)); Assert.That(terrain.detailObjectDistance, Is.EqualTo(want.GrowthReach));
                    Assert.That(Application.targetFrameRate, Is.EqualTo(want.Frames));
                    Assert.That(look.profile.TryGet<Bloom>(out var glow) && glow.active, Is.EqualTo(want.Glow > 0), choice + ": the glow");
                    if (want.Glow > 0) Assert.That(glow.downscale.value, Is.EqualTo(want.Glow > 2 ? BloomDownscaleMode.Quarter : BloomDownscaleMode.Half), choice + ": where the glow begins");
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
