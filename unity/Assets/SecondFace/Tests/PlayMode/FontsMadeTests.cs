#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace SecondFace.Tests
{
    /// <summary>TEMP, never to land: makes the typefaces' font assets on the runner and hands them back with the results.</summary>
    public sealed class FontsMadeTests
    {
        [Test, Timeout(1200000)]
        public void TheFontAssetsAreMade()
        {
            var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("SecondFace.EditorTools.UIBuild")).First(t => t != null);
            var made = type.GetMethod("Build", new[] { typeof(bool) }).Invoke(null, new object[] { false }) as SecondFace.Game.UI.UIAssets;
            UnityEditor.AssetDatabase.SaveAssets();
            var from = Path.Combine(Application.dataPath, "SecondFace", "UI");
            var to = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results", "fonts")); Directory.CreateDirectory(to);
            foreach (var f in Directory.GetFiles(Path.Combine(from, "Fonts")).Where(f => f.Contains(".asset") && !f.Contains("Barlow") && !f.Contains("Literata")))
                File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true);
            File.Copy(Path.Combine(from, "UIAssets.asset"), Path.Combine(to, "UIAssets.asset"), true);
            Assert.That(made != null && made.Complete, "every face made");
            foreach (var fa in new[] { made.Interface, made.InterfaceStrong, made.Book, made.BookItalic, made.BookHeading, made.Display })
                Debug.Log($"font: {fa.name} {fa.characterTable.Count} characters, line {fa.faceInfo.lineHeight / fa.faceInfo.pointSize:0.000}, atlas {fa.atlasWidth}x{fa.atlasHeight}");
        }
    }
}
#endif
