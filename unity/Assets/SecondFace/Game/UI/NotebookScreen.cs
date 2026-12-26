using System;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Quest;
using SecondFace.Core.State;
using SecondFace.Core.World;
using UnityEngine.UIElements;

namespace SecondFace.Game.UI
{
    /// <summary>
    /// The field notebook (P5.3f, DESIGN_UNITY §6: a field notebook, not a wrist computer): a book open on its two
    /// pages, the sections as tabs along the top (quests, leads, people, letters, decisions), the entries listed on the
    /// left page (open ones first, finished ones dimmed after; the tracked quest marked) and the chosen one written out on
    /// the right: its objectives ticked or open, its journal newest first. A quest can be tracked from here (the HUD shows
    /// its next objective). Leads are picked out on their pages and put together there: those that belong together make a
    /// conclusion, which opens answers and ways on elsewhere (Core <see cref="Frontier.PutTogether"/>). The pages come from Core <see cref="Notebook"/>; the words from the UI table.
    /// </summary>
    public sealed class NotebookScreen : UIScreen
    {
        private readonly GameState _g;
        private readonly IReadOnlyDictionary<string, QuestDef> _quests;
        private readonly IReadOnlyDictionary<string, LeadDef> _leads;
        private readonly IReadOnlyDictionary<string, ConclusionDef> _conclusions;
        private readonly IReadOnlyDictionary<string, LetterDef> _letters;
        private readonly Dictionary<string, Button> _tabs = new();
        private ScrollView _list, _detail;
        private List<NoteEntry> _entries = new();

        public string Section { get; private set; } = "quests";
        public string Selected { get; private set; }
        public IReadOnlyList<NoteEntry> Entries => _entries;
        public ScrollView List => _list;
        public ScrollView Detail => _detail;
        public Button Tab(string section) => _tabs.TryGetValue(section, out var b) ? b : null;
        /// <summary>What a conclusion's effects are told to, and what follows on one having been made (the walkabout's quests brought up to date).</summary>
        public ILogicHost Host;
        public System.Action Settled;
        /// <summary>Leads were laid side by side, whatever came of it: it took its time (the game's minutes have it).</summary>
        public System.Action Tried;
        /// <summary>The leads picked out to be put together.</summary>
        public readonly List<string> Picked = new();
        /// <summary>The buttons of a lead's page: picks it out (or puts it back), and puts together what is picked out (null: fewer than two).</summary>
        public Button PickButton { get; private set; }
        public Button JoinButton { get; private set; }
        /// <summary>What came of the last putting together, by its key (null: nothing tried, or it held).</summary>
        public string Answer { get; private set; }
        /// <summary>The quest the HUD follows: the one the player pinned, else the one the game picked (null on the other tabs).</summary>
        public string Followed { get; private set; }
        /// <summary>The track button on a quest's page (null elsewhere).</summary>
        public Button TrackButton { get; private set; }

        public NotebookScreen(GameState g, IReadOnlyDictionary<string, QuestDef> quests, IReadOnlyDictionary<string, LeadDef> leads = null,
            IReadOnlyDictionary<string, ConclusionDef> conclusions = null, IReadOnlyDictionary<string, LetterDef> letters = null)
        {
            _g = g;
            _quests = quests;
            _leads = leads;
            _conclusions = conclusions;
            _letters = letters;
        }

        /// <summary>Opens at a section and an entry (call before opening).</summary>
        public NotebookScreen At(string section, string entry = null)
        {
            Section = section;
            Selected = entry;
            return this;
        }

        /// <summary>The notebook over a game state with the content's definitions.</summary>
        public static NotebookScreen FromContent(GameState g, ILogicHost host = null, System.Action settled = null) =>
            new(g, Registry.Quests, Registry.Leads, Registry.Conclusions, Registry.Letters) { Host = host, Settled = settled };

        protected internal override VisualElement Build()
        {
            var root = new VisualElement();
            root.AddToClassList("sf-notebook");
            var safe = new VisualElement();
            safe.AddToClassList(UIService.SafeClass);
            root.Add(safe);

            var head = new VisualElement();
            head.AddToClassList("sf-notebook__head");
            foreach (var section in Notebook.Sections)
            {
                var s = section;
                var tab = new Button(() => Show(s)) { name = "tab-" + s };
                tab.AddToClassList("sf-notebook__tab");
                Strings.Bind(tab, "notebook." + s);
                head.Add(tab);
                _tabs[s] = tab;
            }
            var spacer = new VisualElement();
            spacer.AddToClassList("sf-grow");
            head.Add(spacer);
            var close = new Button(Close) { name = "notebook-close" };
            close.AddToClassList("sf-button");
            close.AddToClassList("sf-button--quiet");
            Strings.Bind(close, "notebook.close");
            head.Add(close);
            safe.Add(head);

            var pages = new VisualElement();
            pages.AddToClassList("sf-notebook__pages");
            _list = Scroll("sf-notebook__list");
            _detail = Scroll("sf-notebook__detail");
            pages.Add(_list);
            var gutter = new VisualElement { pickingMode = PickingMode.Ignore };
            gutter.AddToClassList("sf-notebook__gutter");
            pages.Add(gutter);
            pages.Add(_detail);
            safe.Add(pages);
            return root;
        }

        private static ScrollView Scroll(string cls)
        {
            var s = new ScrollView(ScrollViewMode.Vertical)
            {
                verticalScrollerVisibility = ScrollerVisibility.Hidden,
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped,
            };
            s.AddToClassList(cls);
            return s;
        }

        protected internal override void Shown() => Show(Section, Selected);

        /// <summary>Opens a section, at an entry if given (else its first).</summary>
        public void Show(string section, string entry = null)
        {
            Section = section;
            Answer = null;
            foreach (var kv in _tabs) kv.Value.EnableInClassList("sf-notebook__tab--on", kv.Key == section);
            _entries = section switch
            {
                "quests" => Notebook.Quests(_g, _quests),
                "leads" => Notebook.Leads(_g, _leads, _conclusions),
                "people" => Ranks.Entries(_g, Strings.Get).Concat(Notebook.People(_g)).ToList(),   // (who the player is one of, then who they have met)
                "letters" => Notebook.Letters(_g, _letters),
                "decisions" => Notebook.Decisions(_g),
                _ => new List<NoteEntry>(),
            };
            Followed = section == "quests" ? Notebook.Tracked(_g, _quests) : null;
            _list.Clear();
            if (_entries.Count == 0)
            {
                var none = new Label();
                none.AddToClassList("sf-notebook__empty");
                Strings.Bind(none, "notebook.empty");
                _list.Add(none);
            }
            foreach (var e in _entries)
            {
                var entryId = e.Id;
                var row = new Button(() => Select(entryId)) { name = "entry-" + e.Id };
                row.AddToClassList("sf-notebook__row");
                row.EnableInClassList("sf-notebook__row--closed", e.Closed);
                var title = new Label(e.Title) { pickingMode = PickingMode.Ignore };
                title.AddToClassList("sf-notebook__row-title");
                row.Add(title);
                var sub = new Label { name = "sub", pickingMode = PickingMode.Ignore };
                sub.AddToClassList("sf-notebook__row-sub");
                row.Add(sub);
                Under(sub, e);
                _list.Add(row);
            }
            Select(entry != null && _entries.Exists(x => x.Id == entry) ? entry : _entries.Count > 0 ? _entries[0].Id : null);
        }

        private void Under(Label l, NoteEntry e)
        {
            l.text = Sub(e);
            l.style.display = string.IsNullOrEmpty(l.text) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// <summary>The line under an entry's title: tracked, picked out, its status, where and when.</summary>
        private string Sub(NoteEntry e)
        {
            var parts = new List<string>();
            if (Section == "leads" && Picked.Contains(e.Id)) parts.Add(Strings.Get("notebook.picked"));
            if (e.Pinned || (Section == "quests" && e.Id == Followed)) parts.Add(Strings.Get("notebook.tracked"));
            if (!string.IsNullOrEmpty(e.Status)) parts.Add(Strings.Get("notebook." + e.Status));
            if (!string.IsNullOrEmpty(e.Where)) parts.Add(e.Where);
            if (e.Day > 0) parts.Add(Strings.Get("notebook.day", e.Day));
            return string.Join(" · ", parts);
        }

        /// <summary>Tracks a quest (the HUD shows its next objective), or stops tracking with null; what the track button does.</summary>
        public void Track(string questId)
        {
            Notebook.Pin(_g, questId);
            Show("quests", questId ?? Selected);
        }

        /// <summary>Picks a lead out to be put together with others, or puts it back; what the pick button does.</summary>
        public void Pick(string lead)
        {
            Answer = null;
            if (!Picked.Remove(lead)) Picked.Add(lead);
            Select(lead);
        }

        /// <summary>Puts together the leads picked out: a conclusion opens at its page; what does not hold says so, and stays picked out.</summary>
        public void Join()
        {
            var fit = Frontier.PutTogether(_g, Picked, _conclusions, out var made, Host);
            Tried?.Invoke();
            if (made != null)
            {
                Picked.Clear();
                Settled?.Invoke();
                Show("leads", made.Id);
                return;
            }
            Answer = fit == Frontier.Fit.Part ? "notebook.part" : "notebook.nofit";
            Select(Selected);
        }

        /// <summary>Writes an entry out on the right page.</summary>
        public void Select(string id)
        {
            if (id != Selected) Answer = null;
            Selected = id;
            foreach (var row in _list.Query<Button>(className: "sf-notebook__row").ToList())
            {
                row.EnableInClassList("sf-notebook__row--on", row.name == "entry-" + id);
                var of = _entries.Find(x => "entry-" + x.Id == row.name);
                if (Section == "leads" && of != null) Under(row.Q<Label>("sub"), of);
            }
            _detail.Clear();
            TrackButton = null;
            PickButton = null;
            JoinButton = null;
            var e = _entries.Find(x => x.Id == id);
            if (e == null) return;
            var title = new Label(e.Title);
            title.AddToClassList("sf-notebook__title");
            _detail.Add(title);
            var sub = Sub(e);
            if (!string.IsNullOrEmpty(sub))
            {
                var l = new Label(sub);
                l.AddToClassList("sf-notebook__sub");
                _detail.Add(l);
            }
            if (Section == "quests" && !e.Closed)
            {
                TrackButton = new Button(() => Track(e.Pinned ? null : e.Id)) { name = "track" };
                TrackButton.AddToClassList("sf-button");
                if (e.Pinned || e.Id == Followed) TrackButton.AddToClassList("sf-button--quiet");
                // (followed because the game picked it: the button keeps it there when others begin)
                Strings.Bind(TrackButton, e.Pinned ? "notebook.untrack" : e.Id == Followed ? "notebook.keep" : "notebook.track");
                TrackButton.AddToClassList("sf-notebook__track");
                _detail.Add(TrackButton);
            }
            foreach (var item in e.Items)
            {
                var row = new VisualElement();
                row.AddToClassList("sf-notebook__item");
                row.EnableInClassList("sf-notebook__item--done", item.Done);
                var box = new Label(item.Done ? "●" : "○");
                box.AddToClassList("sf-notebook__box");
                row.Add(box);
                var text = new Label(Prose.Rich(item.Optional ? $"{item.Text} ({Strings.Get("notebook.optional")})" : item.Text));
                text.AddToClassList("sf-notebook__item-text");
                row.Add(text);
                _detail.Add(row);
            }
            foreach (var p in e.Body)
            {
                var para = new Label(Prose.Rich(p));
                para.AddToClassList("sf-notebook__para");
                _detail.Add(para);
            }
            if (Section == "leads" && _conclusions != null && e.Status != "conclusion") Together(e);
            _detail.scrollOffset = UnityEngine.Vector2.zero;
        }

        /// <summary>The foot of a lead's page: pick it out or put it back; what is picked out so far; and, from two on, put them together.</summary>
        private void Together(NoteEntry e)
        {
            Button Foot(string name, string key, System.Action does, bool quiet)
            {
                var b = new Button(does) { name = name };
                b.AddToClassList("sf-button");
                if (quiet) b.AddToClassList("sf-button--quiet");
                b.AddToClassList("sf-notebook__track");
                Strings.Bind(b, key);
                _detail.Add(b);
                return b;
            }
            var on = Picked.Contains(e.Id);
            PickButton = Foot("pick", on ? "notebook.unpick" : "notebook.pick", () => Pick(e.Id), on || Picked.Count > 1);
            foreach (var id in Picked)
            {
                var row = new VisualElement();
                row.AddToClassList("sf-notebook__item");
                var box = new Label("●");
                box.AddToClassList("sf-notebook__box");
                row.Add(box);
                var text = new Label(_entries.Find(x => x.Id == id)?.Title ?? id);
                text.AddToClassList("sf-notebook__item-text");
                row.Add(text);
                _detail.Add(row);
            }
            if (Picked.Count > 1) JoinButton = Foot("join", "notebook.join", Join, false);
            if (Answer == null) return;
            var said = new Label { name = "answer" };
            said.AddToClassList("sf-notebook__para");
            Strings.Bind(said, Answer);
            _detail.Add(said);
        }
    }
}
