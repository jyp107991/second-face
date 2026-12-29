using System;
using System.Collections.Generic;
using SecondFace.Core.Combat;
using UnityEngine;
using UnityEngine.UIElements;

namespace SecondFace.Game.UI
{
    /// <summary>
    /// The fight's implants and what lies outside the view, on the HUD (COMBAT.md C8, B12). The Bionics button stands beside the turn's
    /// actions only while the one acting has an implant to use; it opens a panel with a button for each: its name, what it does in a
    /// line, its AP and Drift, the chance of an episode once it is used, and why not when it cannot be. The plate has a line for the
    /// Drift of anyone with a working piece in them. The marks at the edge: a foe out of view who holds a shot or acts next, pointing to
    /// them; a tap looks there.
    /// </summary>
    public sealed partial class CombatHud
    {
        private sealed class BionicRow { public Button Root; public VisualElement Icon; public Label Name, Does, Cost, Risk; public string Id; }
        private sealed class EdgeMark { public Button Root; public VisualElement Arrow, Icon; public Label Name; public int Id; }

        private Button _bionics;
        private VisualElement _bionicsPanel;
        private ScrollView _bionicsList;
        private Label _bionicsNote, _drift;
        private readonly List<BionicRow> _bionicRows = new();
        private readonly List<EdgeMark> _edges = new();
        private UIService _ui;

        /// <summary>An implant's button in the panel pressed (the verb's id).</summary>
        public event Action<string> BionicPressed;
        /// <summary>A mark at the screen's edge tapped (its fighter's place in the order).</summary>
        public event Action<int> EdgeTapped;

        private void BuildBionics(UIService ui, VisualElement area, VisualElement row)
        {
            _ui = ui;
            _bionics = new Button(() => Pressed?.Invoke("bionics")) { name = "combat-bionics" };
            _bionics.AddToClassList("sf-hud__action");
            _bionics.AddToClassList("sf-combat__action");
            _bionics.AddToClassList("sf-combat__bionics");
            _bionics.Add(Icons.Make("bionics", 38f));
            var label = new Label { pickingMode = PickingMode.Ignore };
            label.AddToClassList("sf-hud__action-label");
            Strings.Bind(label, "combat.bionics");
            _bionics.Add(label);
            _bionicsNote = new Label { name = "note-bionics", pickingMode = PickingMode.Ignore };
            _bionicsNote.AddToClassList("sf-combat__action-note");
            _bionics.Add(_bionicsNote);
            _bionics.style.display = DisplayStyle.None;
            row.Insert(0, _bionics);   // (first in the row, so that it moves over as the words beside it grow: at a place of its own it lay over Undo)
            _actions["bionics"] = _bionics;
            _notes["bionics"] = _bionicsNote;

            _bionicsPanel = Plate("combat-bionics-panel", "sf-combat__bionics-panel", area);
            _bionicsPanel.pickingMode = PickingMode.Position;   // (a tap beside a button in it is not a tap on the ground under it)
            _bionicsList = new ScrollView(ScrollViewMode.Vertical) { name = "combat-bionics-list", horizontalScrollerVisibility = ScrollerVisibility.Hidden, verticalScrollerVisibility = ScrollerVisibility.Hidden };
            _bionicsPanel.Add(_bionicsList);
            _bionicsPanel.style.display = DisplayStyle.None;

            _drift = Text(_plate, "sf-combat__drift");
            _drift.name = "combat-drift";
            _drift.PlaceInFront(_ap);
            _drift.style.display = DisplayStyle.None;
        }

        /// <summary>The Bionics button is there (the one acting has an implant to use); its panel is open.</summary>
        public bool BionicsShown => _bionics.style.display == DisplayStyle.Flex;
        public bool BionicsOpen => _bionicsPanel.style.display == DisplayStyle.Flex;
        /// <summary>The button of one implant in the panel (null: none such now).</summary>
        public Button BionicButton(string id) { foreach (var r in _bionicRows) if (r.Id == id && r.Root.style.display == DisplayStyle.Flex) return r.Root; return null; }
        /// <summary>What a row says, all of it (tests read it).</summary>
        public string BionicText(string id) { foreach (var r in _bionicRows) if (r.Id == id) return $"{r.Name.text}|{r.Cost.text}|{r.Risk.text}|{r.Does.text}"; return null; }
        public string DriftLine => _drift.style.display == DisplayStyle.Flex ? _drift.text : null;

        /// <summary>The implants of the one acting (none: no button), and whether they answer now.</summary>
        public void Bionics(IReadOnlyList<BionicCard> cards, bool mine)
        {
            var n = cards?.Count ?? 0;
            _bionics.style.display = n > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _bionics.SetEnabled(mine);
            if (n == 0 || !mine) OpenBionics(false);
            while (_bionicRows.Count < n) _bionicRows.Add(NewRow());
            for (var i = 0; i < _bionicRows.Count; i++)
            {
                var r = _bionicRows[i];
                if (i >= n) { r.Root.style.display = DisplayStyle.None; r.Id = null; continue; }
                var c = cards[i];
                r.Root.style.display = DisplayStyle.Flex;
                r.Id = c.Id;
                r.Root.name = "combat-bionic-" + c.Id;
                Icons.Set(r.Icon, c.Id);
                r.Name.text = c.Name; r.Cost.text = c.Cost; r.Does.text = c.Does;
                r.Risk.text = c.Why ?? c.Risk;
                r.Risk.EnableInClassList("sf-combat__bionic-risk--why", c.Why != null);
                r.Risk.EnableInClassList("sf-combat__bionic-risk--on", c.Why == null && c.Plan.Episode > 0);
                r.Root.SetEnabled(c.Ok);
            }
        }

        public void OpenBionics(bool open) => _bionicsPanel.style.display = open && BionicsShown ? DisplayStyle.Flex : DisplayStyle.None;

        /// <summary>The Drift of the one acting on the plate (null: nothing in them), warmer from 60 and red where each turn risks an
        /// episode.</summary>
        public void Drift(string text, double drift)
        {
            _drift.text = text ?? "";
            _drift.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
            _drift.EnableInClassList("sf-combat__drift--near", drift >= 60 && drift < 75);
            _drift.EnableInClassList("sf-combat__drift--on", drift >= 75);
        }

        private BionicRow NewRow()
        {
            var r = new BionicRow();
            r.Root = new Button(() => { if (r.Id != null) BionicPressed?.Invoke(r.Id); });
            r.Root.AddToClassList("sf-combat__bionic");
            r.Icon = Icons.Make("bionics", 40f);
            r.Root.Add(r.Icon);
            var text = new VisualElement { pickingMode = PickingMode.Ignore };
            text.AddToClassList("sf-combat__bionic-text");
            r.Root.Add(text);
            var head = Row(text, "sf-combat__bionic-head");
            r.Name = Text(head, "sf-combat__bionic-name");
            r.Cost = Text(head, "sf-combat__bionic-cost");
            r.Risk = Text(head, "sf-combat__bionic-risk");
            r.Does = Text(text, "sf-combat__bionic-does");
            _bionicsList.Add(r.Root);
            return r;
        }

        // ---- the edge (B12) ----------------------------------------------------------------------------------------------

        /// <summary>The marks at the edge shown now: whose, why ("watching", "next"), and their buttons (tests read them).</summary>
        public int EdgesShown { get { var n = 0; foreach (var e in _edges) if (e.Root.style.display == DisplayStyle.Flex) n++; return n; } }
        public Button EdgeOf(int fighter) { foreach (var e in _edges) if (e.Root.style.display == DisplayStyle.Flex && e.Id == fighter) return e.Root; return null; }

        /// <summary>The marks where Core placed them (<see cref="EdgeMarks"/>), each with its fighter's reason and initials.</summary>
        public void Edges(IReadOnlyList<EdgeMarks.Placed> marks, IReadOnlyList<Fighter> fighters)
        {
            while (_edges.Count < marks.Count) _edges.Add(NewEdge());
            for (var i = 0; i < _edges.Count; i++)
            {
                var e = _edges[i];
                if (i >= marks.Count) { e.Root.style.display = DisplayStyle.None; continue; }
                var m = marks[i]; var f = fighters[m.Id];
                e.Id = m.Id;
                e.Root.style.display = DisplayStyle.Flex;
                e.Root.style.left = (float)(m.X - EdgeMarks.Size / 2); e.Root.style.top = (float)(m.Y - EdgeMarks.Size / 2);
                e.Arrow.style.rotate = new Rotate(new Angle((float)m.Angle, AngleUnit.Degree));
                Icons.Set(e.Icon, f.Edge);
                e.Root.EnableInClassList("sf-combat__edge--watching", f.Edge == "watching");
                e.Name.text = f.Initials ?? "";
            }
        }

        private EdgeMark NewEdge()
        {
            var e = new EdgeMark();
            e.Root = new Button(() => EdgeTapped?.Invoke(e.Id)) { name = "combat-edge-" + _edges.Count, focusable = false };
            e.Root.AddToClassList("sf-combat__edge");
            e.Arrow = Icons.Make("edge", (float)EdgeMarks.Size + 16f);
            e.Arrow.AddToClassList("sf-combat__edge-arrow");
            e.Root.Add(e.Arrow);
            e.Icon = Icons.Make("next", 26f);
            e.Icon.AddToClassList("sf-combat__edge-icon");
            e.Root.Add(e.Icon);
            e.Name = Text(e.Root, "sf-combat__edge-name");
            _bars.Add(e.Root);
            return e;
        }

        /// <summary>What a mark at the edge must stay clear of, in the panel's units: the turn order's portraits, the plate, the actions, the
        /// implants, a card, and what the walkabout's HUD keeps up in a fight (the objective, the party, the compass, the menu).</summary>
        public void Blocked(List<(double X, double Y, double W, double H)> into)
        {
            into.Clear();
            var o = Root.worldBound.position;
            void Add(VisualElement e)
            {
                if (e == null || e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.visibility == Visibility.Hidden) return;
                var b = e.worldBound;
                if (b.width > 1f && b.height > 1f) into.Add((b.x - o.x, b.y - o.y, b.width, b.height));
            }
            foreach (var c in _chips) Add(c.Root);
            Add(_plate); Add(_buttons); Add(_card); Add(_banner);
            Add(_bionics); Add(_bionicsPanel);
            var hud = _ui?.Hud;
            if (hud == null) return;
            if (_piecesOf != hud) { _piecesOf = hud; for (var i = 0; i < HudPieces.Length; i++) _pieces[i] = hud.Q(HudPieces[i]); }
            foreach (var e in _pieces) Add(e);
        }

        private VisualElement _piecesOf;
        private readonly VisualElement[] _pieces = new VisualElement[HudPieces.Length];
        private static readonly string[] HudPieces = { "hud-objective", "hud-place", "hud-party", "compass", "hud-menu", "hud-note" };
    }
}
