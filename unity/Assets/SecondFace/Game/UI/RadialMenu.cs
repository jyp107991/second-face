using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace SecondFace.Game.UI
{
    /// <summary>One verb on the radial: its id (content's verb), whether it can be done now.</summary>
    public readonly struct RadialVerb
    {
        public readonly string Id;
        public readonly bool Open;
        /// <summary>A short line under the verb's name (a fight's odds and cost: "62% · 4 AP"); null for none.</summary>
        public readonly string Note;
        /// <summary>The verb's name in place of <c>verb.&lt;id&gt;</c>'s (a throwable's own name), and its icon in place of the
        /// id's; null for the usual.</summary>
        public readonly string Label, Icon;
        public RadialVerb(string id, bool open = true, string note = null, string label = null, string icon = null) { Id = id; Open = open; Note = note; Label = label; Icon = icon; }
    }

    /// <summary>
    /// The radial action menu (P5.3c, BUILD_PLAN §6.F.2, DESIGN_UNITY §5.1): opened where a person or thing was tapped,
    /// its verbs on a ring round the point (the first at the top, clockwise; two sit left and right), its name at the
    /// hub. The ring is moved, never cut, to stay inside the safe area. A verb's tap chooses it and closes the ring; a
    /// tap anywhere else, or back, closes it. A verb that cannot be done now shows dimmed. Labels and icons by verb id
    /// (<c>verb.&lt;id&gt;</c> in the UI table, <see cref="Icons"/>).
    /// </summary>
    public sealed class RadialMenu : UIScreen
    {
        /// <summary>The ring's radius, a verb button's diameter and the room kept to the safe area's edge, panel units.</summary>
        public const float Radius = 160f, Button = 116f, Margin = 12f;
        public const float Extent = Radius + Button * 0.5f;
        /// <summary>The ring's radius for so many verbs: grown past nine so that no button stands on another.</summary>
        public static float RadiusFor(int verbs) => verbs < 3 ? Radius : Mathf.Clamp((Button + 6f) * 0.5f / Mathf.Sin(Mathf.PI / verbs), Radius, 270f);
        private float R => RadiusFor(_verbs.Count);
        private float Out => R + Button * 0.5f;

        private readonly Vector2 _at;
        private readonly string _title;
        private readonly IReadOnlyList<RadialVerb> _verbs;
        private readonly Action<string> _chosen;
        private readonly Dictionary<string, Button> _buttons = new();
        private VisualElement _ring;

        public override UILayer Layer => UILayer.Modal;
        public override bool Opaque => false;

        /// <summary>A ring at a panel point (<see cref="UIService.ToPanel"/>), titled, with its verbs; chosen gets the verb.</summary>
        public RadialMenu(Vector2 panelPoint, string title, IReadOnlyList<RadialVerb> verbs, Action<string> chosen)
        {
            _at = panelPoint;
            _title = title;
            _verbs = verbs;
            _chosen = chosen;
        }

        /// <summary>Where the ring's centre ended up (moved inside the safe area), panel units.</summary>
        public Vector2 Centre { get; private set; }
        public VisualElement Ring => _ring;
        public Button VerbButton(string id) => _buttons.TryGetValue(id, out var b) ? b : null;
        /// <summary>A verb is pointed at or focused by the pad (the fight's card follows it).</summary>
        public event Action<string> Focused;
        /// <summary>The ring is closed (by a choice, a tap elsewhere or back).</summary>
        public event Action Gone;

        protected internal override VisualElement Build()
        {
            var root = new VisualElement();
            root.AddToClassList("sf-radial");
            root.RegisterCallback<PointerDownEvent>(e => { if (e.target == root) Close(); });
            _ring = new VisualElement { pickingMode = PickingMode.Ignore };
            _ring.AddToClassList("sf-radial__ring");
            _ring.style.width = Out * 2f;
            _ring.style.height = Out * 2f;
            _ring.generateVisualContent += DrawRing;
            root.Add(_ring);

            var n = Mathf.Max(1, _verbs.Count);
            var start = n == 2 ? 180f : -90f;
            for (var i = 0; i < _verbs.Count; i++)
            {
                var v = _verbs[i];
                var a = (start + 360f * i / n) * Mathf.Deg2Rad;
                var b = new Button(() => Choose(v.Id)) { name = "verb-" + v.Id };
                b.AddToClassList("sf-radial__verb");
                b.style.left = Out + Mathf.Cos(a) * R - Button * 0.5f;
                b.style.top = Out + Mathf.Sin(a) * R - Button * 0.5f;
                b.SetEnabled(v.Open);
                // (a note of two lines, a price in AP and one in Drift, has a smaller icon over it)
                var icon = Icons.Make(v.Icon ?? v.Id, v.Note != null && v.Note.IndexOf('\n') >= 0 ? 26f : 40f);
                b.Add(icon);
                var label = new Label { pickingMode = PickingMode.Ignore };
                label.AddToClassList("sf-radial__verb-label");
                if (v.Label != null) label.text = v.Label;
                else Strings.Bind(label, "verb." + v.Id);
                b.Add(label);
                var id = v.Id; Label price = null; var sized = false;
                b.RegisterCallback<FocusInEvent>(_ => Focused?.Invoke(id));
                b.RegisterCallback<PointerEnterEvent>(_ => Focused?.Invoke(id));
                if (!string.IsNullOrEmpty(v.Note))
                {
                    var note = new Label(v.Note) { name = "note-" + v.Id, pickingMode = PickingMode.Ignore };
                    note.AddToClassList("sf-radial__verb-note");
                    b.Add(note); price = note;
                }
                // (what the words leave of the button is the icon's: a name of two lines or the larger text takes from it, and one with
                // no room for a mark to be read goes without)
                label.RegisterCallback<GeometryChangedEvent>(_ =>
                {
                    if (!sized) { var to = SizeFor(label, price); if (to > 0f) { sized = true; if (to < label.resolvedStyle.fontSize) label.style.fontSize = to; } }
                    Fit(b, icon, label);
                });
                _ring.Add(b);
                _buttons[v.Id] = b;
            }

            var hub = new VisualElement { pickingMode = PickingMode.Ignore };
            hub.AddToClassList("sf-radial__hub");
            var title = new Label(_title ?? "") { pickingMode = PickingMode.Ignore };
            title.AddToClassList("sf-radial__title");
            hub.Add(title);
            _ring.Add(hub);
            hub.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                hub.style.left = Out - hub.resolvedStyle.width * 0.5f;
                hub.style.top = Out - hub.resolvedStyle.height * 0.5f;
            });
            return root;
        }

        /// <summary>The smallest a name is written, and the room a line of it has across the button.</summary>
        public const float LeastText = 16f, Across = 112f;

        /// <summary>
        /// The size a verb's name is written in: its own, or the largest below it at which no word is broken and every line stands
        /// inside the round button with the price under it (at the largest text a word was cut in two and another stood out of its button).
        /// Zero while the text cannot be measured yet.
        /// </summary>
        private static float SizeFor(Label label, Label price)
        {
            var own = label.resolvedStyle.fontSize;
            if (!(own > 0f) || string.IsNullOrEmpty(label.text)) return 0f;
            Vector2 Of(Label l, string text) => l.MeasureTextSize(text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined);
            var words = label.text.Split(' ').Select(w => Of(label, w).x / own).ToArray();
            var one = Of(label, "x"); var pair = Of(label, "x x").x; var space = (pair - 2f * one.x) / own; var line = one.y / own;
            if (!(line > 0f) || !(words.Max() > 0f)) return 0f;
            var under = price == null ? 0f : Of(price, price.text).y;
            for (var size = own; size > LeastText; size -= 1f) if (Stands(words, space, line, size, under)) return size;
            return Mathf.Min(own, LeastText);
        }

        /// <summary>Do these words (their widths, the space's and the line's height for a text of size one) stand in the round button at a size, over a price so high?</summary>
        public static bool Stands(IReadOnlyList<float> words, float space, float line, float size, float under)
        {
            var lines = new List<float>();
            foreach (var w in words)
            {
                if (w * size > Across) return false;
                if (lines.Count > 0 && (lines[^1] + space + w) * size <= Across) lines[^1] += space + w; else lines.Add(w);
            }
            var high = lines.Count * line * size + under; const float r = Button * 0.5f;
            if (high > Button - 4f) return false;
            var y = -high * 0.5f;
            foreach (var w in lines)
            {
                // (from the capitals' top to the foot of the letters)
                var far = Mathf.Max(Mathf.Abs(y + 0.3f * size), Mathf.Abs(y + 1.02f * size));
                if (far >= r || w * size * 0.5f > Mathf.Sqrt(r * r - far * far) + 2f) return false;
                y += line * size;
            }
            return true;
        }

        private static void Fit(VisualElement button, VisualElement icon, VisualElement label)
        {
            var words = 0f;
            foreach (var e in button.Children()) if (e != icon) words += float.IsNaN(e.layout.height) ? 0f : e.layout.height;
            var size = Mathf.Min(40f, Button - 14f - words);
            if (size < 20f) size = 0f;
            icon.style.height = size; icon.style.width = size;
        }

        protected internal override void Shown()
        {
            Place();
            UI.InsetsChanged += OnInsets;
            // the ring grows open (a USS transition on the class)
            Root.schedule.Execute(() => Root.AddToClassList("sf-radial--open"));
        }

        protected internal override void Hidden()
        {
            UI.InsetsChanged -= OnInsets;
            Gone?.Invoke();
        }

        private void OnInsets(Vector4 _) => Place();

        /// <summary>Centres the ring on the point, moved as little as needed to keep it inside the safe area.</summary>
        private void Place()
        {
            var size = new Vector2(UI.Root.layout.width, UI.Root.layout.height);
            if (float.IsNaN(size.x) || size.x <= 0)
            {
                Root.schedule.Execute(Place);   // not laid out yet
                return;
            }
            var i = UI.Insets;
            var e = Out + Margin;
            var x = Mathf.Clamp(_at.x, i.x + e, Mathf.Max(i.x + e, size.x - i.z - e));
            var y = Mathf.Clamp(_at.y, i.y + e, Mathf.Max(i.y + e, size.y - i.w - e));
            Centre = new Vector2(x, y);
            _ring.style.left = x - Out;
            _ring.style.top = y - Out;
        }

        /// <summary>Chooses a verb (what its button does): closes the ring, then reports it. A closed verb does nothing.</summary>
        public void Choose(string id)
        {
            if (!_buttons.TryGetValue(id, out var b) || !b.enabledSelf) return;
            Close();
            _chosen?.Invoke(id);
        }

        private void DrawRing(MeshGenerationContext mgc)
        {
            var p = mgc.painter2D;
            p.strokeColor = new Color(0.08f, 0.07f, 0.06f, 0.45f);
            p.lineWidth = 8f;
            p.BeginPath();
            p.Arc(new Vector2(Out, Out), R, 0f, 360f);
            p.Stroke();
        }
    }
}
