using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace SecondFace.Tests
{
    /// <summary>
    /// What every captured page is held to (P13, accessibility): whatever can be tapped is big enough for a finger, and no words are
    /// cut off. The panel is 720 units high on the short side of a phone, about 411 dp: 48 units are 27 dp, over the 24 dp the web's
    /// accessibility rules (WCAG 2.2, 2.5.8) ask at the least; 80 are the 7.6 mm Android asks for the actions that matter, which the
    /// pages' own tests check. All of it goes to `test-results/pages.csv`, so that a page can be put right from its numbers.
    /// </summary>
    public static class PageChecks
    {
        public const float Finger = 48f;

        /// <summary>Every page saved goes through here (<see cref="UiTests.Save"/>).</summary>
        public static void Look(string page)
        {
            var small = new List<string>(); var rows = new List<string>();
            foreach (var doc in Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
            {
                var root = doc.rootVisualElement;
                if (root?.panel == null) continue;
                var screen = root.panel.visualTree.worldBound;
                root.Query<VisualElement>().ForEach(e =>
                {
                    if (!Shown(e) || !e.worldBound.Overlaps(screen)) return;
                    var b = e.worldBound;
                    if (e is Button && e.enabledInHierarchy && e.pickingMode == PickingMode.Position)
                    {
                        if (b.width < 80f || b.height < 80f) rows.Add(Row(page, "tap", e, b.width, b.height));
                        if (b.width < Finger - 0.5f || b.height < Finger - 0.5f) small.Add($"{Name(e)} {b.width:0}×{b.height:0}");
                    }
                    if (e is TextElement t && !string.IsNullOrWhiteSpace(t.text))
                    {
                        var c = t.contentRect;
                        var wraps = t.resolvedStyle.whiteSpace is WhiteSpace.Normal or WhiteSpace.PreWrap;
                        var need = t.MeasureTextSize(t.text, wraps ? c.width : 0f, wraps ? VisualElement.MeasureMode.Exactly : VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined);
                        if (need.x > c.width + 2f || need.y > c.height + 3f) rows.Add(Row(page, "cut", e, need.x - c.width, need.y - c.height));
                    }
                });
            }
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results"));
            Directory.CreateDirectory(dir);
            var file = Path.Combine(dir, "pages.csv");
            if (!File.Exists(file)) File.WriteAllText(file, "page,what,element,text,w,h\n");
            if (rows.Count > 0) File.AppendAllText(file, string.Join("\n", rows.Distinct()) + "\n");
            if (small.Count > 0) _small.Add($"{page}: {string.Join("; ", small.Distinct())}");
        }

        private static readonly List<string> _small = new();

        /// <summary>At a test's end: every page it captured, not only the first with something too small on it.</summary>
        public static void Hold()
        {
            var said = _small.ToArray();
            _small.Clear();
            Assert.That(said, Is.Empty, "too small for a finger:\n" + string.Join("\n", said));
        }

        private static bool Shown(VisualElement e)
        {
            for (var p = e; p != null; p = p.hierarchy.parent)
                if (p.resolvedStyle.display == DisplayStyle.None || p.resolvedStyle.visibility == Visibility.Hidden || p.resolvedStyle.opacity < 0.05f) return false;
            return true;
        }

        private static string Name(VisualElement e) => string.IsNullOrEmpty(e.name) ? "." + string.Join(".", e.GetClasses().Take(3)) : "#" + e.name;

        private static string Row(string page, string what, VisualElement e, float w, float h)
        {
            var text = e is TextElement t ? t.text ?? "" : "";
            text = (text.Length > 60 ? text.Substring(0, 60) : text).Replace("\"", "'").Replace("\n", " ");
            return string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},\"{3}\",{4:0.0},{5:0.0}", page, what, Name(e).Replace(",", " "), text, w, h);
        }
    }
}
