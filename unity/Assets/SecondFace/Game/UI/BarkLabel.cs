using System;
using System.Collections.Generic;
using SecondFace.Core.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace SecondFace.Game.UI
{
    /// <summary>
    /// A few words over somebody's head as the player goes by (the content's barks): one person at a time, for as long as it
    /// takes to read, over the head wherever they walk, and gone when they leave the picture. It takes no touch. Near an edge or
    /// what else is on the screen it stands beside it, and it waits unseen when that is too far from who says it.
    /// </summary>
    public sealed class BarkLabel
    {
        private readonly UIService _ui;
        private readonly VisualElement _area;
        private readonly Label _label;
        private readonly Func<IEnumerable<VisualElement>> _around;
        private Transform _head;
        private float _left;
        /// <summary>How far the words may stand from over the head that says them (panel units).</summary>
        public const float Astray = 170f, Margin = 8f;

        public VisualElement Root => _label;
        /// <summary>The words over a head now (null: nobody is speaking).</summary>
        public string Showing { get; private set; }

        /// <param name="around">What the words keep clear of.</param>
        public BarkLabel(UIService ui, VisualElement area, Func<IEnumerable<VisualElement>> around = null)
        {
            _ui = ui; _area = area; _around = around;
            _label = new Label { name = "hud-bark", pickingMode = PickingMode.Ignore };
            _label.AddToClassList("sf-hud__bark");
            _label.style.display = DisplayStyle.None;
            area.Add(_label);
        }

        public void Say(Transform head, string line)
        {
            _head = head; Showing = line; _label.text = Prose.Rich(line);
            _left = (float)Reading.Seconds(line);
        }

        /// <summary>A frame of it. <paramref name="view"/>: the walk is in view.</summary>
        public void Tick(float seconds, Camera camera, bool view)
        {
            if (Showing != null && (_head == null || (_left -= seconds) <= 0f || !view)) { Showing = null; _head = null; }
            var on = Showing != null && camera != null;
            if (on)
            {
                var at = camera.WorldToScreenPoint(_head.position + Vector3.up * 0.32f);
                on = at.z > 0f && at.x > 0f && at.x < Screen.width && at.y > 0f && at.y < Screen.height;
                if (on)
                {
                    // (the label's foot stands on the point: UI Toolkit's translate in percent is of its own size)
                    on = Clear(_area.WorldToLocal(_ui.ToPanel(at)), out var p);
                    if (on) { _label.style.left = p.x; _label.style.top = p.y; }
                }
            }
            _label.style.display = Showing != null && camera != null ? DisplayStyle.Flex : DisplayStyle.None;
            _label.style.visibility = on ? Visibility.Visible : Visibility.Hidden;   // (laid out all the while: its size is known when it shows)
        }

        /// <summary>The foot of the words nearest over <paramref name="head"/> with the whole of them inside the area and clear of what is
        /// around; false when there is none near enough.</summary>
        public bool Clear(Vector2 head, out Vector2 foot)
        {
            foot = head;
            float w = _label.layout.width, h = _label.layout.height;
            float aw = _area.layout.width, ah = _area.layout.height;
            if (float.IsNaN(w) || w <= 0f || float.IsNaN(aw) || aw <= 0f) return false;
            Rect Inside(Rect r) { r.x = Mathf.Clamp(r.x, Margin, Mathf.Max(Margin, aw - Margin - w)); r.y = Mathf.Clamp(r.y, Margin, Mathf.Max(Margin, ah - Margin - h)); return r; }
            var at = Inside(new Rect(head.x - w / 2f, head.y - h, w, h));
            for (var pass = 0; pass < 4; pass++)
            {
                var hit = false;
                foreach (var e in _around?.Invoke() ?? Array.Empty<VisualElement>())
                {
                    if (e == null || e.resolvedStyle.display == DisplayStyle.None || e.worldBound.width <= 0f) continue;
                    var b = _area.WorldToLocal(e.worldBound);
                    b.xMin -= Margin; b.xMax += Margin; b.yMin -= Margin; b.yMax += Margin;
                    if (!b.Overlaps(at)) continue;
                    hit = true;
                    // the shortest way out that stays inside
                    var best = float.MaxValue; var to = at;
                    foreach (var d in new[] { new Vector2(b.xMax - at.xMin, 0f), new Vector2(b.xMin - at.xMax, 0f), new Vector2(0f, b.yMax - at.yMin), new Vector2(0f, b.yMin - at.yMax) })
                    {
                        var r = at; r.position += d * 1.001f;
                        if (r.xMin < Margin - 1f || r.yMin < Margin - 1f || r.xMax > aw - Margin + 1f || r.yMax > ah - Margin + 1f || d.magnitude >= best) continue;
                        best = d.magnitude; to = r;
                    }
                    if (best == float.MaxValue) return false;
                    at = to;
                }
                if (!hit) break;
                if (pass == 3) return false;
            }
            foot = new Vector2(at.center.x, at.yMax);
            return (foot - head).magnitude <= Astray;
        }
    }
}
