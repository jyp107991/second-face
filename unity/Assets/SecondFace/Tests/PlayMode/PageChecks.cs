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
    /// pages' own tests check. Words are told from what is behind them: under 3 to 1 (WCAG 1.4.3's least, for large words) fails a page,
    /// under 4.5 to 1 is written down; words over the world or a picture, and those of a choice that is off, are not judged. All of it goes to `test-results/pages.csv`, so that a page can be put right from its numbers.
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
                        var told = t.enabledInHierarchy ? Contrast(t) : -1f;
                        if (told >= 0f && told < 4.5f) rows.Add(Row(page, "faint", e, told, b.height));
                        if (told >= 0f && told < 3f) small.Add($"{Name(e)} \"{(t.text.Length > 24 ? t.text.Substring(0, 24) : t.text)}\" {told:0.0} to 1");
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
            Assert.That(said, Is.Empty, "too small for a finger, or too faint to read:\n" + string.Join("\n", said));
        }

        private static bool Shown(VisualElement e)
        {
            for (var p = e; p != null; p = p.hierarchy.parent)
                if (p.resolvedStyle.display == DisplayStyle.None || p.resolvedStyle.visibility == Visibility.Hidden || p.resolvedStyle.opacity < 0.05f) return false;
            return true;
        }

        /// <summary>How well an element's words are told from what is behind them (WCAG's ratio, 1 to 21); -1 when what is behind them is
        /// not a plain colour (the world, a picture), or a question asked over the page covers them.</summary>
        private static float Contrast(VisualElement e)
        {
            var middle = e.worldBound.center;
            // (a line more than half under the foot or the head of what scrolls is not being read yet: it is read when it is scrolled to)
            for (var p = e.hierarchy.parent; p != null; p = p.hierarchy.parent)
                if (p is ScrollView page && page.contentViewport.Contains(e) && !page.contentViewport.worldBound.Contains(middle)) return -1f;
            var top = e.panel.Pick(middle);
            if (top != null && top != e && !top.Contains(e) && !e.Contains(top)) return -1f;
            var layers = new List<Color>();
            var opacity = 1f; var solid = false;
            for (var p = e; p != null; p = p.hierarchy.parent)
            {
                if (p is Image shown && shown != e && (shown.image != null || shown.sprite != null) && p.worldBound.Contains(middle)) return -1f;
                var image = p.resolvedStyle.backgroundImage;
                if (image.texture != null || image.sprite != null || image.renderTexture != null || image.vectorImage != null) return -1f;
                var c = p.resolvedStyle.backgroundColor;
                opacity *= p.resolvedStyle.opacity;
                if (c.a <= 0f || !p.worldBound.Contains(middle)) continue;   // (a label may hang below what holds it)
                layers.Add(c);
                if (c.a > 0.995f) { solid = true; break; }
            }
            if (!solid) return -1f;
            var behind = layers[layers.Count - 1];
            for (var i = layers.Count - 2; i >= 0; i--) behind = Color.Lerp(behind, layers[i], layers[i].a);
            var ink = e.resolvedStyle.color;
            var over = Color.Lerp(behind, ink, ink.a * opacity);
            float a = Light(over), b = Light(behind);
            return (Mathf.Max(a, b) + 0.05f) / (Mathf.Min(a, b) + 0.05f);
        }

        /// <summary>A colour's relative luminance (WCAG 2.2).</summary>
        private static float Light(Color c)
        {
            static float Lin(float v) => v <= 0.04045f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
            return 0.2126f * Lin(c.r) + 0.7152f * Lin(c.g) + 0.0722f * Lin(c.b);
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
