using System;
using System.Linq;
using SecondFace.Core.Dialogue;
using Prose = SecondFace.Core.World.Prose;
using UnityEngine;
using UnityEngine.UIElements;

namespace SecondFace.Game.UI
{
    /// <summary>
    /// The conversation panel (P5.3d, DESIGN_UNITY §2 and §5.3, BUILD_PLAN §6.H): a page at the right of the screen, the
    /// scene still in view beside it. At its head the speaker's live portrait and name; then the conversation so far (the
    /// log, read by scrolling up), the line (written out quickly the first time, whole when heard before; a tap finishes
    /// it), what the player's skills notice (passives), and the choices: each with its check shown up front (met or not),
    /// dimmed once chosen before, locked ones shown where the content asks. A choice goes to Core
    /// <see cref="DialogueRunner"/>; each node shown raises <see cref="Presented"/> (the conversation cameras cut on it);
    /// when the panel closes, by the conversation ending or otherwise, <see cref="Ended"/> is raised. The HUD hides.
    /// </summary>
    public sealed class DialoguePanel : UIScreen
    {
        /// <summary>How fast a line is written out, characters per second.</summary>
        public float CharsPerSecond = 90f;
        /// <summary>A line heard before shows whole at once (the settings' "skip lines already heard", P5.3j).</summary>
        public static bool HeardWhole = true;

        public event Action Ended;
        public event Action<NodeView> Presented;

        private readonly DialogueRunner _runner;
        private readonly Func<string, string> _nameOf;
        private readonly Func<string, Texture> _portraitOf;
        private ScrollView _scroll;
        private VisualElement _log, _passives, _options, _head, _face;
        private Label _speaker, _line, _initial;
        private VisualElement _below;
        private string _full = "";
        private float _shown;
        private IVisualElementScheduledItem _reveal;
        private NodeView _view;

        public override bool Opaque => false;
        public override bool HidesHud => true;

        /// <param name="nameOf">A speaker id's name (the content's NPC name).</param>
        /// <param name="portraitOf">A speaker id's portrait (People.Portraits), or null.</param>
        public DialoguePanel(DialogueRunner runner, Func<string, string> nameOf = null, Func<string, Texture> portraitOf = null)
        {
            _runner = runner;
            _nameOf = nameOf ?? (id => id);
            _portraitOf = portraitOf ?? (_ => null);
        }

        /// <summary>A recorded memory (the content's <c>reverie</c>): the page goes cold with the picture.</summary>
        public bool Reverie
        {
            get => _reverie;
            set { _reverie = value; Root?.EnableInClassList("sf-dialogue--reverie", value); }
        }
        private bool _reverie;

        /// <summary>The page is kept back (a closing page while its picture is being made): it is not drawn, takes no choice and
        /// its line is not begun until it is let go.</summary>
        public bool Held
        {
            get => _held;
            set { _held = value; if (Root != null) Root.style.visibility = value ? Visibility.Hidden : Visibility.Visible; }
        }
        private bool _held;

        public NodeView View => _view;
        /// <summary>The conversation's id in the content.</summary>
        public string Tree => _runner.Def.Id;
        /// <summary>The node that is read now.</summary>
        public string Node => _runner.Node;
        /// <summary>Whether an answer on the page asks for a skill or an attribute.</summary>
        public bool Checks => _view != null && _view.Options.Exists(o => o.CheckLabel != null);
        /// <summary>The line is still being written out.</summary>
        public bool Revealing => _reveal != null && _reveal.isActive;
        public VisualElement Options => _options;
        public VisualElement Log => _log;
        public Label Line => _line;
        /// <summary>A thing speaks (a sign, a hatch): its name without a face.</summary>
        public bool Thing { get; set; }
        /// <summary>On a thing's page, whether the words it is at are somebody's who is here: their face stands beside them then.</summary>
        public Func<bool> Someone { get; set; }
        public ScrollView Scroll => _scroll;

        protected internal override VisualElement Build()
        {
            var root = new VisualElement();
            root.AddToClassList("sf-dialogue");
            root.EnableInClassList("sf-dialogue--reverie", _reverie);
            var page = new VisualElement { name = "dialogue-page" };
            page.AddToClassList("sf-dialogue__page");
            page.RegisterCallback<PointerDownEvent>(_ => { if (Revealing) Finish(); });
            root.Add(page);
            var safe = new VisualElement();
            safe.AddToClassList(UIService.SafeClass);
            safe.AddToClassList(UIService.SafeNoLeftClass);
            page.Add(safe);

            var head = _head = new VisualElement();
            head.AddToClassList("sf-dialogue__head");
            _face = new VisualElement { pickingMode = PickingMode.Ignore };
            _face.AddToClassList("sf-dialogue__face");
            _initial = new Label { pickingMode = PickingMode.Ignore };
            _initial.AddToClassList("sf-dialogue__initial");
            _face.Add(_initial);
            head.Add(_face);
            _speaker = new Label { pickingMode = PickingMode.Ignore };
            _speaker.AddToClassList("sf-dialogue__speaker");
            head.Add(_speaker);
            safe.Add(head);

            _scroll = new ScrollView(ScrollViewMode.Vertical)
            {
                verticalScrollerVisibility = ScrollerVisibility.Hidden,
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped,
            };
            _scroll.AddToClassList("sf-dialogue__scroll");
            var body = new VisualElement();
            body.AddToClassList("sf-dialogue__body");
            body.Add(_scroll);
            body.Add(_below = Below(page));
            safe.Add(body);
            _scroll.verticalScroller.valueChanged += _ => LookBelow();
            // (laid out again, the page is turned, unfolded or its words wrap anew: the line stays at its top)
            _scroll.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => { Follow(); LookBelow(); });
            _scroll.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => { Follow(); LookBelow(); });
            _scroll.RegisterCallback<PointerDownEvent>(_ => _following = false, TrickleDown.TrickleDown);
            _scroll.RegisterCallback<WheelEvent>(_ => _following = false, TrickleDown.TrickleDown);
            _log = new VisualElement { name = "dialogue-log" };
            _log.AddToClassList("sf-dialogue__log");
            _scroll.Add(_log);
            _line = new Label { name = "dialogue-line" };
            _line.AddToClassList("sf-dialogue__line");
            _scroll.Add(_line);
            _passives = new VisualElement();
            _passives.AddToClassList("sf-dialogue__passives");
            _scroll.Add(_passives);
            _options = new VisualElement { name = "dialogue-options" };
            _options.AddToClassList("sf-dialogue__options");
            _scroll.Add(_options);
            root.style.visibility = _held ? Visibility.Hidden : Visibility.Visible;
            return root;
        }

        protected internal override void Shown() => Present();

        protected internal override void Hidden()
        {
            _reveal?.Pause();
            Ended?.Invoke();
        }

        /// <summary>Back leaves the conversation only where the content offers a way out (an exit choice).</summary>
        protected internal override bool Back()
        {
            if (_held) return false;
            if (Revealing) { Finish(); return false; }
            if (_view == null) return true;
            foreach (var o in _view.Options)
                if (o.Exit && !o.Locked) { Choose(o.Id); return false; }
            return false;
        }

        /// <summary>The letter that stands for a name: its first, past an article ("A man on the road": M).</summary>
        public static string Initial(string name)
        {
            foreach (var word in (name ?? "").Split(' '))
                if (word.Length > 0 && !(word is "A" or "a" or "An" or "an" or "The" or "the") && char.IsLetterOrDigit(word[0])) return word.Substring(0, 1).ToUpperInvariant();
            return string.IsNullOrEmpty(name) ? "" : name.Substring(0, 1).ToUpperInvariant();
        }

        /// <summary>Shows a speaker's face, or their letter while there is none (false).</summary>
        private bool Faced(string speaker)
        {
            var face = _portraitOf(speaker);
            _initial.style.display = face == null ? DisplayStyle.Flex : DisplayStyle.None;
            _face.style.backgroundImage = face switch
            {
                RenderTexture rt => new StyleBackground(Background.FromRenderTexture(rt)),
                Texture2D t => new StyleBackground(t),
                _ => new StyleBackground(StyleKeyword.None),
            };
            return face != null;
        }

        /// <summary>Shows the runner's current node (or closes when the conversation has ended).</summary>
        private void Present()
        {
            _view = _runner.View();
            if (_view == null) { End(); return; }
            var speaker = _view.Speaker ?? "";
            var name = _nameOf(speaker) ?? speaker;
            _speaker.text = name;
            _initial.text = Initial(name);
            _head.style.display = !Faced(speaker) && string.IsNullOrEmpty(name) ? DisplayStyle.None : DisplayStyle.Flex;   // (nobody speaks: no empty frame over the words)
            var thing = Thing && !(Someone?.Invoke() ?? false);
            _face.style.display = thing ? DisplayStyle.None : DisplayStyle.Flex;
            _speaker.style.marginLeft = thing ? 0f : new StyleLength(StyleKeyword.Null);   // (a thing's name stands over its words, not a face's gap in)
            // (someone still being dressed as they are spoken to: their letter, then their face when it is there)
            var view = _view;
            if (!thing && _initial.text != "" && _initial.style.display == DisplayStyle.Flex)
                _face.schedule.Execute(() => { if (_view == view) Faced(speaker); }).Every(100).Until(() => _view != view || _initial.style.display == DisplayStyle.None);

            _passives.Clear();
            // what the last choice came to beyond its words (a second try, more paid, something told)
            foreach (var note in _runner.Notes) Passive(null, Note(note));
            _runner.Notes.Clear();
            if (_view.Regard is { } r)
                // (of somebody just met, words: two noughts say nothing)
                Passive(Strings.Get("dialogue.regard"), (Mathf.RoundToInt((float)r.Trust) == 0 && Mathf.RoundToInt((float)r.Affection) == 0 ? Strings.Get("dialogue.regard_none")
                        : Strings.Get("dialogue.regard_stands", Mathf.RoundToInt((float)r.Trust), Mathf.RoundToInt((float)r.Affection)))
                    + (r.Against != 0 ? " " + Strings.Get("dialogue.regard_against") : "") + (r.For != 0 ? " " + Strings.Get("dialogue.regard_for") : ""));
            foreach (var p in _view.Passives) Passive(p.Label, p.Text);
            foreach (var ij in _view.Interjections)
            {
                var row = new VisualElement();
                row.AddToClassList("sf-dialogue__passive");
                row.AddToClassList("sf-dialogue__passive--companion");
                var label = new Label((_nameOf(ij.Companion) ?? ij.Companion).ToUpperInvariant());
                label.AddToClassList("sf-dialogue__passive-label");
                var text = new Label(Prose.Rich(ij.Text));
                text.AddToClassList("sf-dialogue__passive-text");
                row.Add(label);
                row.Add(text);
                _passives.Add(row);
            }

            _options.Clear();
            var n = 0;
            foreach (var o in _view.Options)
            {
                var opt = o;
                var b = new Button(() => Choose(opt.Id)) { name = "option-" + opt.Id };
                b.AddToClassList("sf-dialogue__option");
                b.EnableInClassList("sf-dialogue__option--seen", opt.Seen);
                b.EnableInClassList("sf-dialogue__option--exit", opt.Exit);
                b.SetEnabled(!opt.Locked);
                var number = new Label($"{++n}.") { pickingMode = PickingMode.Ignore };
                number.AddToClassList("sf-dialogue__number");
                b.Add(number);
                if (!string.IsNullOrEmpty(opt.CheckLabel))
                {
                    // (one who reads machines sees how far off they are, and whether a wrong move is paid for)
                    var said = opt.CheckLabel + (opt.Short is int off and > 0 ? " · " + Strings.Get("dialogue.short", off) : "") + (opt.Costly ? " · " + Strings.Get("dialogue.costly") : "");
                    var pill = new Label(said.ToUpperInvariant()) { pickingMode = PickingMode.Ignore };
                    pill.AddToClassList("sf-dialogue__check");
                    pill.EnableInClassList("sf-dialogue__check--unmet", !opt.CheckMet);
                    b.Add(pill);
                }
                // (one who reads a room sees who here would take it well, and who badly)
                foreach (var well in new[] { true, false })
                {
                    var who = opt.Taken?.Where(t => t.By > 0 == well).Select(t => _nameOf(t.Who) ?? t.Who).ToList();
                    if (who == null || who.Count == 0) continue;
                    var pill = new Label(Strings.Get(well ? "dialogue.takes_well" : "dialogue.takes_badly", string.Join(", ", who)).ToUpperInvariant()) { pickingMode = PickingMode.Ignore };
                    pill.AddToClassList("sf-dialogue__check");
                    pill.EnableInClassList("sf-dialogue__check--unmet", !well);
                    b.Add(pill);
                }
                var text = new Label(Prose.Rich(opt.Text)) { pickingMode = PickingMode.Ignore };
                text.AddToClassList("sf-dialogue__option-text");
                b.Add(text);
                _options.Add(b);
            }

            _full = _view.Text ?? "";
            // (U7: back at a node the conversation has said, a speaker with no `again` line only waits: a beat, not the
            // speech again)
            var beat = _view.Returned && string.IsNullOrWhiteSpace(_full);
            if (beat) _full = Strings.Get("dialogue.waits", string.IsNullOrEmpty(name) ? Strings.Get("dialogue.someone") : name);
            _line.EnableInClassList("sf-dialogue__line--beat", beat);
            Presented?.Invoke(_view);
            if ((_view.Seen && HeardWhole) || CharsPerSecond <= 0f) Finish();
            else
            {
                _shown = 0f;
                _line.text = "";
                _passives.style.display = DisplayStyle.None;
                _options.style.display = DisplayStyle.None;
                _reveal ??= Root.schedule.Execute(Tick).Every(16);
                _reveal.Resume();
            }
            ScrollToLine();
        }

        /// <summary>A line under what was said: what a skill notices, under its name (none: a plain note).</summary>
        private void Passive(string label, string text)
        {
            var row = new VisualElement();
            row.AddToClassList("sf-dialogue__passive");
            if (label != null)
            {
                var l = new Label(label);
                l.AddToClassList("sf-dialogue__passive-label");
                row.Add(l);
            }
            var t = new Label(Prose.Rich(text));
            t.AddToClassList("sf-dialogue__passive-text");
            row.Add(t);
            _passives.Add(row);
        }

        private static string Note(TalkNote n) => n.Kind switch
        {
            "again" => Strings.Get("dialogue.note_again", n.Count),
            "more" => Strings.Get("dialogue.note_more", n.Count),
            _ => n.Place != null ? Strings.Get("dialogue.note_place", Play.RoadStops.PlaceName(n.Place)) : Strings.Get("dialogue.note_told", n.Count),
        };

        private void Tick(TimerState t)
        {
            if (_held) return;
            _shown += CharsPerSecond * Math.Max(t.deltaTime, 1L) / 1000f;
            if (_shown >= _full.Length) { Finish(); return; }
            _line.text = Prose.Rich(_full, (int)_shown);
        }

        /// <summary>Writes the whole line and shows the passives and choices.</summary>
        public void Finish()
        {
            _reveal?.Pause();
            _line.text = Prose.Rich(_full);
            _passives.style.display = DisplayStyle.Flex;
            _options.style.display = DisplayStyle.Flex;
            ScrollToLine();
        }

        /// <summary>Takes a choice (what its button does): the line and the choice go to the log, then the next node.</summary>
        public void Choose(string optionId)
        {
            if (_view == null || _held) return;
            var o = _view.Options.Find(x => x.Id == optionId);
            if (o == null || o.Locked) return;
            if (Revealing) Finish();
            Append($"{_speaker.text}: {_full}", "sf-dialogue__logged-line");
            Append("— " + o.Text, "sf-dialogue__logged-choice");
            _runner.Choose(optionId);
            Present();
        }

        // ---- what is still below the foot of the page --------------------------------------------------------------------------------

        /// <summary>Something on the page is below its foot (an answer the player would not know of): the arrow shows.</summary>
        public bool More => _below != null && _below.style.display == DisplayStyle.Flex;
        /// <summary>The arrow at the page's foot (a tap turns the page on by most of its height).</summary>
        public VisualElement MoreButton => _below?.Q<Button>("dialogue-more");

        /// <summary>The page's foot while it goes on below: the paper closing over the last line, and an arrow.</summary>
        private VisualElement Below(VisualElement page)
        {
            var foot = new VisualElement { name = "dialogue-below", pickingMode = PickingMode.Ignore };
            foot.AddToClassList("sf-dialogue__below");
            foot.generateVisualContent += c =>
            {
                var r = foot.contentRect;
                if (r.width <= 0 || r.height <= 0) return;
                Color paper = page.resolvedStyle.backgroundColor, clear = paper;
                clear.a = 0f;
                var m = c.Allocate(6, 12);
                var mid = r.height * 0.6f;
                m.SetAllVertices(new[]
                {
                    new Vertex { position = new Vector3(0, 0, Vertex.nearZ), tint = clear }, new Vertex { position = new Vector3(r.width, 0, Vertex.nearZ), tint = clear },
                    new Vertex { position = new Vector3(0, mid, Vertex.nearZ), tint = paper }, new Vertex { position = new Vector3(r.width, mid, Vertex.nearZ), tint = paper },
                    new Vertex { position = new Vector3(0, r.height, Vertex.nearZ), tint = paper }, new Vertex { position = new Vector3(r.width, r.height, Vertex.nearZ), tint = paper },
                });
                m.SetAllIndices(new ushort[] { 0, 1, 2, 1, 3, 2, 2, 3, 4, 3, 5, 4 });
            };
            var b = new Button(() => { _following = false; _scroll.scrollOffset += new Vector2(0, _scroll.contentViewport.layout.height * 0.7f); }) { name = "dialogue-more" };
            b.AddToClassList("sf-dialogue__more");
            b.generateVisualContent += c =>
            {
                var r = b.contentRect;
                var p = c.painter2D;
                p.strokeColor = b.resolvedStyle.color;
                p.lineWidth = 4f; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round;
                p.BeginPath();
                p.MoveTo(new Vector2(r.center.x - 13f, r.center.y - 6f)); p.LineTo(new Vector2(r.center.x, r.center.y + 7f)); p.LineTo(new Vector2(r.center.x + 13f, r.center.y - 6f));
                p.Stroke();
            };
            foot.Add(b);
            foot.style.display = DisplayStyle.None;
            return foot;
        }

        private void LookBelow()
        {
            var left = _scroll.contentContainer.layout.height - _scroll.contentViewport.layout.height - _scroll.scrollOffset.y;
            // (the page's own margin at its foot is nothing to read)
            _below.style.display = !float.IsNaN(left) && left > 30f ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void Append(string text, string cls)
        {
            var l = new Label(Prose.Rich(text));
            l.AddToClassList(cls);
            _log.Add(l);
        }

        /// <summary>Brings the current line to the top of the page (the log above it is a scroll up; the choices follow it).</summary>
        private void ScrollToLine()
        {
            _following = true;
            _scroll.schedule.Execute(Follow).ExecuteLater(30);
        }

        /// <summary>Whether the page keeps its line at the top as it is laid out (until the player turns the page themselves).</summary>
        private bool _following;

        private void Follow()
        {
            if (!_following || _line == null || float.IsNaN(_line.layout.y)) return;
            var to = new Vector2(0, Mathf.Max(0f, _line.layout.y - 8f));
            if ((_scroll.scrollOffset - to).sqrMagnitude > 0.25f) _scroll.scrollOffset = to;
        }

        /// <summary>Whether the line being said is on the page from its first word (tests read it).</summary>
        public bool LineInView => _line != null && _line.worldBound.yMin >= _scroll.contentViewport.worldBound.yMin - 1f;

        private void End() => Close();   // Hidden raises Ended
    }
}
