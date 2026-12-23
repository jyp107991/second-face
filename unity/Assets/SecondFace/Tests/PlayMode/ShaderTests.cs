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
    }
}
#endif
