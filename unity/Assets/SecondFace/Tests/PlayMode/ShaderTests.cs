#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace SecondFace.Tests
{
    /// <summary>
    /// Our shaders compile (BUILD_PLAN §8: a local named `texture`, a GLSL built-in, broke the skin shader on the GL
    /// targets the editor and CI render with, and every person in the gate rendered without it). Untagged, so CI runs it.
    /// </summary>
    public sealed class ShaderTests
    {
        [Test]
        public void OurShadersCompile()
        {
            var errors = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:Shader", new[] { "Assets/SecondFace" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
                if (shader == null || !ShaderUtil.ShaderHasError(shader)) continue;
                foreach (var m in ShaderUtil.GetShaderMessages(shader))
                    if (m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error)
                        errors.Add($"{path}({m.line}): {m.message} ({m.platform})");
                if (errors.Count == 0) errors.Add($"{path}: has an error");
            }
            Assert.That(errors, Is.Empty, string.Join("\n", errors));
        }

        /// <summary>None of our shaders borrows a pass from the render pipeline's own: with the pass comes the whole shader and what that one
        /// depends on, into the app and into memory (54 MB of the pipeline's ground, never drawn, 2026-12-23).</summary>
        [Test]
        public void NoPassIsBorrowedFromThePackage()
        {
            var borrowed = new System.Text.RegularExpressions.Regex("^\\s*UsePass\\s+\"([^\"]+)\"", System.Text.RegularExpressions.RegexOptions.Multiline);
            var amiss = new List<string>(); var seen = 0;
            foreach (var file in System.IO.Directory.GetFiles("Assets/SecondFace", "*.shader", System.IO.SearchOption.AllDirectories))
                foreach (System.Text.RegularExpressions.Match m in borrowed.Matches(System.IO.File.ReadAllText(file)))
                {
                    seen++;
                    if (m.Groups[1].Value.Contains("Universal Render Pipeline/")) amiss.Add($"{file}: {m.Groups[1].Value}");
                }
            Assert.That(seen, Is.GreaterThan(1)); Assert.That(amiss, Is.Empty, string.Join("\n", amiss));
        }

        /// <summary>A shader the game asks for by its name is one a build carries: ours from a Resources folder, or one of those always
        /// included. Any other is there in the editor and gone, or pink, on a phone (the spent cases, 2026-12-23).</summary>
        [Test]
        public void AShaderAskedForByNameShips()
        {
            var asked = new System.Text.RegularExpressions.Regex("Shader\\.Find\\(\"([^\"]+)\"\\)");
            var amiss = new List<string>(); var seen = 0;
            foreach (var file in System.IO.Directory.GetFiles("Assets/SecondFace/Game", "*.cs", System.IO.SearchOption.AllDirectories))
                foreach (System.Text.RegularExpressions.Match m in asked.Matches(System.IO.File.ReadAllText(file)))
                {
                    seen++;
                    var name = m.Groups[1].Value;
                    if (name == "Sprites/Default") continue;   // (always included: ProjectSettings/GraphicsSettings.asset)
                    var path = AssetDatabase.GetAssetPath(Shader.Find(name));
                    if (!path.Contains("/Resources/")) amiss.Add($"{file}: {name} ({path})");
                }
            Assert.That(seen, Is.GreaterThan(3)); Assert.That(amiss, Is.Empty, string.Join("\n", amiss));
        }

        /// <summary>What the engine itself draws our ground with ships too. It takes these three by name while the game runs (how the ground
        /// slopes, where two pieces of it meet, and the copy of its heights), and a build carries them only when a scene holds ground: ours
        /// is made while playing. Without them the sun lit no ground at all, on every phone (2026-12-23): black but for the sky's blue.</summary>
        [Test]
        public void WhatTheEngineDrawsTheGroundWithShips()
        {
            var list = new SerializedObject(UnityEngine.Rendering.GraphicsSettings.GetGraphicsSettings()).FindProperty("m_AlwaysIncludedShaders");
            var names = new List<string>();
            for (var i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue is Shader s) names.Add(s.name);
            foreach (var name in new[] { "Hidden/TerrainEngine/GenerateNormalmap", "Hidden/TerrainEngine/CrossBlendNeighbors", "Hidden/TerrainEngine/HeightBlitCopy" })
                Assert.That(names, Does.Contain(name));
        }
    }
}
#endif
