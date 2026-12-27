using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace SecondFace.Game.UI
{
    /// <summary>
    /// The HUD (P5.3b, DESIGN_UNITY §6: minimal): top left, where and when and the tracked quest's next objective (a tap
    /// opens it in the notebook); top right, the <see cref="Compass"/>; bottom left, the party's faces with their health;
    /// bottom right under the thumb, the notebook, the map and the pack. Plates of dark glass over the world, inside the
    /// safe area, in <see cref="UIService.Hud"/> (hidden while an opaque screen is open). <see cref="Show"/> takes the
    /// state; <see cref="Heading"/> turns the compass with the camera every frame without a relayout.
    /// </summary>
    public sealed class Hud
    {
        public VisualElement Root { get; }
        public Compass Compass { get; }
        public VisualElement Objective { get; }
        /// <summary>What a place says as the player comes into it, under the objective.</summary>
        public PlaceCard Place { get; }
        /// <summary>How far down the picture what a place says may reach (share of its height).</summary>
        public const float ReadsTo = 0.46f;
        /// <summary>What people say as the player goes by, over their heads.</summary>
        public BarkLabel Bark { get; }
        public VisualElement Party { get; }
        public Button NotebookButton { get; }
        public Button MapButton { get; }
        public Button PackButton { get; }
        public Button CampButton { get; }
        /// <summary>Into a sneak and out of it (P6.3); lit while sneaking.</summary>
        public Button SneakButton { get; }
        /// <summary>How aware the people about are of the player (P6.3): an eye at the top that opens as they notice.</summary>
        public VisualElement Eye { get; }
        /// <summary>The pause (P5.3j), top right under the compass.</summary>
        public Button MenuButton { get; }
        /// <summary>The objective was tapped (the notebook opens at the quest).</summary>
        public event Action ObjectiveTapped;

        private readonly Label _when, _quest, _line, _note;
        private readonly VisualElement _eyeFill;
        private IVisualElementScheduledItem _noteOff;
        private float _noteLeft, _noteAt;
        private readonly VisualElement _actions, _column;
        private readonly List<Member> _members = new();
        private Action _notebook, _map, _pack, _camp, _sneak, _menu;

        private sealed class Member
        {
            public VisualElement Root, Face, Fill;
            public Label Initial, Name, Mark;
        }

        public Hud(UIService ui)
        {
            Root = new VisualElement { name = "hud", pickingMode = PickingMode.Ignore };
            Root.AddToClassList("sf-hud");
            Root.AddToClassList(UIService.SafeClass);
            Root.style.position = Position.Absolute;
            Root.style.left = 0; Root.style.top = 0; Root.style.right = 0; Root.style.bottom = 0;
            // the safe padding moves only children in flow: the absolutely placed pieces sit in a filler
            var area = new VisualElement { name = "hud-area", pickingMode = PickingMode.Ignore };
            area.AddToClassList("sf-hud__area");
            Root.Add(area);

            Objective = new VisualElement { name = "hud-objective" };
            Objective.AddToClassList("sf-plate");
            Objective.AddToClassList("sf-hud__objective");
            Objective.Add(_when = Text("sf-hud__when"));
            Objective.Add(_quest = Text("sf-hud__quest"));
            Objective.Add(_line = Text("sf-hud__line"));
            Objective.RegisterCallback<ClickEvent>(_ => ObjectiveTapped?.Invoke());
            // what there is to read stands in one column: the objective, and under it what the place says
            var column = new VisualElement { name = "hud-column", pickingMode = PickingMode.Ignore };
            column.AddToClassList("sf-hud__column");
            _column = column;
            column.Add(Objective);
            Place = new PlaceCard(column, () =>
            {
                // (over the middle of the picture, where the player stands and who is spoken to beside them: a longer text comes in more pieces.
                // Half-way down it lies over who stands to the player's left, and a finger put on them turns its page)
                var all = ui.Root.worldBound; var end = all.yMin + all.height * ReadsTo;
                return Party.childCount > 0 && Party.worldBound.height > 0f ? Math.Min(Party.worldBound.yMin, end) : end;
            });
            // (while the place speaks the objective is its quest's name alone: with a company and a long objective there was room for two lines
            // of what the place says, and it came in eight pieces)
            Place.Turned += Line;
            area.Add(column);

            Compass = new Compass();
            area.Add(Compass);

            MenuButton = new Button(() => _menu?.Invoke()) { name = "hud-menu" };
            MenuButton.AddToClassList("sf-hud__menu");
            MenuButton.Add(Icons.Make("menu", 34f));
            MenuButton.style.display = DisplayStyle.None;
            area.Add(MenuButton);

            _note = Text("sf-hud__note");
            _note.name = "hud-note";
            _note.AddToClassList("sf-plate");
            _note.style.display = DisplayStyle.None;
            area.Add(_note);

            Eye = new VisualElement { name = "hud-eye", pickingMode = PickingMode.Ignore };
            Eye.AddToClassList("sf-plate");
            Eye.AddToClassList("sf-hud__eye");
            Eye.Add(Icons.Make("eye", 34f));
            var bar = new VisualElement { pickingMode = PickingMode.Ignore };
            bar.AddToClassList("sf-hud__eye-bar");
            _eyeFill = new VisualElement { name = "hud-eye-fill", pickingMode = PickingMode.Ignore };
            _eyeFill.AddToClassList("sf-hud__eye-fill");
            bar.Add(_eyeFill);
            Eye.Add(bar);
            Eye.style.display = DisplayStyle.None;
            area.Add(Eye);

            Bark = new BarkLabel(ui, area, () => new[] { Objective, Place.Root, Compass, MenuButton, _note, Eye, Party, _actions });

            Party = new VisualElement { name = "hud-party", pickingMode = PickingMode.Ignore };
            Party.AddToClassList("sf-hud__party");
            area.Add(Party);

            _actions = new VisualElement { name = "hud-actions", pickingMode = PickingMode.Ignore };
            _actions.AddToClassList("sf-hud__actions");
            area.Add(_actions);
            NotebookButton = ActionButton("notebook", "hud.notebook", () => _notebook?.Invoke());
            MapButton = ActionButton("map", "hud.map", () => _map?.Invoke());
            PackButton = ActionButton("pack", "hud.pack", () => _pack?.Invoke());
            CampButton = ActionButton("camp", "hud.camp", () => _camp?.Invoke());
            SneakButton = ActionButton("sneak", "hud.sneak", () => _sneak?.Invoke());

            ui.Hud.Add(Root);
            ui.Pad(Root);
        }

        private static Label Text(string cls)
        {
            var l = new Label { pickingMode = PickingMode.Ignore };
            l.AddToClassList(cls);
            return l;
        }

        private Button ActionButton(string icon, string key, Action clicked)
        {
            var b = new Button(clicked) { name = "hud-" + icon };
            b.AddToClassList("sf-hud__action");
            b.Add(Icons.Make(icon, 40f));
            var label = Text("sf-hud__action-label");
            Strings.Bind(label, key);
            b.Add(label);
            _actions.Add(b);
            return b;
        }

        /// <summary>A fight is on: the walkabout's buttons, the objective, what a place says and the eye give way to the fight's own
        /// (Combat's HUD: the turn order stands where the objective did, which it covered until 2026-12-22); the party stays.</summary>
        public void Fighting(bool on)
        {
            _actions.style.display = on ? DisplayStyle.None : DisplayStyle.Flex;
            _column.style.display = on ? DisplayStyle.None : DisplayStyle.Flex;
            if (on) Eye.style.display = DisplayStyle.None;
            Root.EnableInClassList("sf-hud--fight", on);
            Fight = on;
        }

        /// <summary>A fight is on (<see cref="Fighting"/>).</summary>
        public bool Fight { get; private set; }

        /// <summary>What the notebook, map, pack, camp and sneak buttons do; a null hides its button (the screen is not
        /// there yet).</summary>
        public void Actions(Action notebook, Action map, Action pack, Action camp = null, Action sneak = null)
        {
            _notebook = notebook; _map = map; _pack = pack; _camp = camp; _sneak = sneak;
            NotebookButton.style.display = notebook != null ? DisplayStyle.Flex : DisplayStyle.None;
            MapButton.style.display = map != null ? DisplayStyle.Flex : DisplayStyle.None;
            PackButton.style.display = pack != null ? DisplayStyle.Flex : DisplayStyle.None;
            CampButton.style.display = camp != null ? DisplayStyle.Flex : DisplayStyle.None;
            SneakButton.style.display = sneak != null ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>The sneak as it stands, and how aware the most aware of the people about is (0..1+): the sneak button
        /// lit while sneaking; the eye shown while sneaking or while anyone is wary, filling as they notice, and turning
        /// to the alarm colour once the player is seen.</summary>
        public void Watched(bool sneaking, double awareness)
        {
            SneakButton.EnableInClassList("sf-hud__action--on", sneaking);
            // (only while sneaking: a town sees who walks through it all day long, and an eye that burns red for that says nothing;
            // whose a thing is and who is watching stands on its page before anything is taken)
            var show = !Fight && sneaking;
            Eye.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (!show) return;
            _eyeFill.style.width = Length.Percent((float)Math.Clamp(awareness, 0, 1) * 100f);
            Eye.EnableInClassList("sf-hud__eye--wary", awareness >= SecondFace.Core.World.Stealth.Suspicious);
            Eye.EnableInClassList("sf-hud__eye--seen", awareness >= SecondFace.Core.World.Stealth.Noticed);
        }

        /// <summary>A portrait of the party strip was tapped (0 the player): their page opens.</summary>
        public event Action<int> MemberTapped;
        /// <summary>Whether a member's portrait carries the mark (something to choose; tests read it).</summary>
        public bool Marked(int member) => _members[member].Mark.style.display == DisplayStyle.Flex;

        /// <summary>A line for a moment at the top (a quicksave made, a load failed), for as long as it takes to find and read.</summary>
        public void Note(string text) => Note(text, (long)(1000 * Math.Max(2.4, SecondFace.Core.World.Reading.Found + (text?.Length ?? 0) / SecondFace.Core.World.Reading.PerSecond)));

        /// <summary>A line with more letters than this has no room between the objective and the compass (V145: a rank's news stood there in eight short
        /// lines): it takes the wide place under the compass, where the tips come, and they wait for it.</summary>
        public const int NoteLong = 60;
        /// <summary>Whether such a line is on the screen.</summary>
        public bool LongNote => NoteText != null && _note.ClassListContains("sf-hud__note--long");

        /// <summary>A line at the top for as long as it takes to read. While a page or a conversation hides the HUD its time does not run:
        /// what was said behind it is there when it closes (2026-12-23: a refusal given to the open map was over before anyone could see it).</summary>
        public void Note(string text, long ms)
        {
            _note.text = text;
            _note.EnableInClassList("sf-hud__note--long", text is { Length: > NoteLong });
            _note.style.display = DisplayStyle.Flex;
            _noteLeft = ms / 1000f; _noteAt = Time.unscaledTime;
            if (_noteOff == null) _noteOff = _note.schedule.Execute(CountNote).Every(100); else _noteOff.Resume();
        }

        private void CountNote()
        {
            var now = Time.unscaledTime; var since = Mathf.Min(now - _noteAt, 0.5f);
            _noteAt = now;
            for (var e = Root; e != null; e = e.parent) if (e.resolvedStyle.display == DisplayStyle.None) return;
            _noteLeft -= since;
            if (_noteLeft > 0f) return;
            _note.style.display = DisplayStyle.None;
            _noteOff.Pause();
        }

        /// <summary>The line shown now (null when none; tests read it).</summary>
        public string NoteText => _note.style.display == DisplayStyle.None ? null : _note.text;

        /// <summary>What the menu button does (the pause); null hides it.</summary>
        public void Menu(Action menu)
        {
            _menu = menu;
            MenuButton.style.display = menu != null ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Where the camera looks, degrees clockwise from north.</summary>
        public void Heading(float degrees) => Compass.Heading = degrees;

        private void Line() => _line.style.display = _line.text.Length > 0 && !(Place.On && _quest.text.Length > 0) ? DisplayStyle.Flex : DisplayStyle.None;

        public void Show(HudState s)
        {
            var when = Strings.Get("hud.when", s.Day, s.Clock);
            _when.text = (string.IsNullOrEmpty(s.Place) ? when : $"{s.Place} · {when}").ToUpperInvariant();
            _quest.text = string.IsNullOrEmpty(s.Where) ? s.Quest ?? "" : Strings.Get("hud.quest_where", s.Quest, s.Where);
            _quest.style.display = string.IsNullOrEmpty(s.Quest) ? DisplayStyle.None : DisplayStyle.Flex;
            // (a quest with nothing to tick off now is its title; "nothing pressing" is said only when nothing is open)
            _line.text = !string.IsNullOrEmpty(s.Objective) ? string.IsNullOrEmpty(s.Waits) ? s.Objective : Strings.Get("hud.waits", s.Objective, s.Waits) : string.IsNullOrEmpty(s.Quest) ? Strings.Get("hud.quiet") : "";
            Line();
            Compass.Pin = s.Bearing;
            Compass.Mark = s.Mark;
            while (_members.Count < s.Party.Count) _members.Add(NewMember());
            for (var i = 0; i < _members.Count; i++)
            {
                var m = _members[i];
                if (i >= s.Party.Count) { m.Root.style.display = DisplayStyle.None; continue; }
                var p = s.Party[i];
                m.Root.style.display = DisplayStyle.Flex;
                m.Name.text = CalledBy(p.Name);
                m.Root.EnableInClassList("sf-hud__member--leader", p.Leader);
                SetFace(m, p);
                m.Mark.style.display = p.Mark ? DisplayStyle.Flex : DisplayStyle.None;
                var h = p.Health;
                m.Fill.style.width = Length.Percent(h * 100f);
                m.Fill.EnableInClassList("sf-hud__fill--low", h <= 0.5f && h > 0.25f);
                m.Fill.EnableInClassList("sf-hud__fill--critical", h <= 0.25f);
            }
        }

        /// <summary>The share of a member's bar that is filled (tests read it).</summary>
        public float Filled(int member) => _members[member].Fill.resolvedStyle.width / Mathf.Max(1f, _members[member].Fill.parent.resolvedStyle.width);

        /// <summary>A member's bar's state: "", "low" or "critical".</summary>
        public string Band(int member)
        {
            var f = _members[member].Fill;
            return f.ClassListContains("sf-hud__fill--critical") ? "critical" : f.ClassListContains("sf-hud__fill--low") ? "low" : "";
        }

        private static readonly HashSet<string> Titles = new() { "Assessor", "Brother", "Sister", "Deputy", "Factor", "Corporal", "Captain", "Sergeant", "Doctor", "Doc", "Old" };

        /// <summary>What a companion is called under their portrait: their first name, or what follows a title (whole names ran into one
        /// another as soon as two people came along, seen 2026-12-23).</summary>
        public static string CalledBy(string name)
        {
            var words = CombatHud.ShortName(name).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return words.Length == 0 ? "" : words.Length > 1 && Titles.Contains(words[0]) ? words[1] : words[0];
        }

        private static void SetFace(Member m, HudMember p)
        {
            m.Initial.text = string.IsNullOrEmpty(p.Name) ? "" : p.Name.Substring(0, 1).ToUpperInvariant();
            m.Initial.style.display = p.Portrait == null ? DisplayStyle.Flex : DisplayStyle.None;
            m.Face.style.backgroundImage = p.Portrait switch
            {
                RenderTexture rt => new StyleBackground(Background.FromRenderTexture(rt)),
                Texture2D t => new StyleBackground(t),
                _ => new StyleBackground(StyleKeyword.None),
            };
        }

        private Member NewMember()
        {
            var m = new Member { Root = new VisualElement() };
            m.Root.AddToClassList("sf-hud__member");
            m.Face = new VisualElement { pickingMode = PickingMode.Ignore };
            m.Face.AddToClassList("sf-hud__face");
            m.Initial = Text("sf-hud__initial");
            m.Face.Add(m.Initial);
            m.Root.Add(m.Face);
            m.Mark = Text("sf-hud__mark");
            m.Mark.text = "+";
            m.Mark.style.display = DisplayStyle.None;
            m.Root.Add(m.Mark);
            m.Name = Text("sf-hud__name");
            m.Root.Add(m.Name);
            var bar = new VisualElement { pickingMode = PickingMode.Ignore };
            bar.AddToClassList("sf-hud__bar");
            m.Fill = new VisualElement { pickingMode = PickingMode.Ignore };
            m.Fill.AddToClassList("sf-hud__fill");
            bar.Add(m.Fill);
            m.Root.Add(bar);
            Party.Add(m.Root);
            var at = _members.Count;
            m.Root.name = "member-" + at;
            m.Root.AddManipulator(new Clickable(() => MemberTapped?.Invoke(at)));
            return m;
        }
    }
}
