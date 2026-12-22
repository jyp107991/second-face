using System;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Combat;
using SecondFace.Core.Content;
using SecondFace.Core.Stats;
using UnityEngine.UIElements;

namespace SecondFace.Game.UI
{
    /// <summary>Someone whose page can be read: the player (who chooses), or somebody travelling with them (who does not).</summary>
    public sealed class CharacterPage
    {
        public string Id, Name;
        public CharacterSheet Sheet;
        /// <summary>The player's own page: points and perks are chosen here. A companion's is read.</summary>
        public bool Chooses;
    }

    /// <summary>
    /// The character's pages (P12; a section of the notebook to look at): how they are (attributes, what rests on them,
    /// wounds, implants, what is working on them), what they can do (the skills, with the points a level gave to put in) and
    /// the perks (the ones within reach first, then those had, then the rest with what each still asks for). Points and perks
    /// can be taken back until the page is closed, which keeps them (Core <see cref="SheetDraft"/>). Those who travel with
    /// the player have pages too, to be read: they grow by themselves (Core <c>Growth</c>).
    /// </summary>
    public sealed class CharacterScreen : UIScreen
    {
        public static readonly string[] Sections = { "self", "skills", "perks" };

        private readonly List<CharacterPage> _people;
        private readonly Action _kept;
        private readonly Dictionary<string, Button> _tabs = new();
        private readonly List<Button> _faces = new();
        private readonly Dictionary<int, SheetDraft> _drafts = new();
        private ScrollView _list, _detail;

        public string Section { get; private set; }
        public string Selected { get; private set; }
        public int Person { get; private set; }
        public ScrollView List => _list;
        public ScrollView Detail => _detail;
        public Button Tab(string section) => _tabs.TryGetValue(section, out var b) ? b : null;
        public SheetDraft Draft => _drafts.TryGetValue(Person, out var d) ? d : _drafts[Person] = new SheetDraft(_people[Person].Sheet);
        /// <summary>The sheet the page shows.</summary>
        private CharacterSheet S => Draft.Now;
        private bool Chooses => _people[Person].Chooses;

        /// <param name="people">The player first, then whoever travels with them.</param>
        /// <param name="person">Whose page opens.</param>
        /// <param name="kept">Told when the page closes with something chosen.</param>
        public CharacterScreen(List<CharacterPage> people, int person = 0, Action kept = null)
        {
            _people = people;
            _kept = kept;
            Person = Math.Clamp(person, 0, people.Count - 1);
            Section = people[Person].Chooses && people[Person].Sheet.PendingPerks > 0 ? "perks" : people[Person].Chooses && people[Person].Sheet.UnspentSkill > 0 ? "skills" : "self";
        }

        protected internal override VisualElement Build()
        {
            var root = new VisualElement();
            root.AddToClassList("sf-notebook");
            var safe = new VisualElement();
            safe.AddToClassList(UIService.SafeClass);
            root.Add(safe);

            var head = new VisualElement();
            head.AddToClassList("sf-notebook__head");
            foreach (var section in Sections)
            {
                var s = section;
                var tab = new Button(() => Show(s)) { name = "you-" + s };
                tab.AddToClassList("sf-notebook__tab");
                Strings.Bind(tab, "you." + s);
                head.Add(tab);
                _tabs[s] = tab;
            }
            var spacer = new VisualElement();
            spacer.AddToClassList("sf-grow");
            head.Add(spacer);
            for (var i = 0; _people.Count > 1 && i < _people.Count; i++)
            {
                var who = i;
                var b = new Button(() => Turn(who)) { name = "you-person-" + i, text = _people[i].Name };
                b.AddToClassList("sf-notebook__tab");
                b.AddToClassList("sf-you__person");
                head.Add(b);
                _faces.Add(b);
            }
            var close = new Button(Close) { name = "you-close" };
            close.AddToClassList("sf-button");
            close.AddToClassList("sf-button--quiet");
            Strings.Bind(close, "you.close");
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

        /// <summary>What was chosen is kept as the page closes, however it closes.</summary>
        protected internal override void Hidden()
        {
            var changed = false;
            foreach (var kv in _drafts)
            {
                if (!_people[kv.Key].Chooses || !kv.Value.Changed) continue;
                kv.Value.Keep();
                changed = true;
            }
            _drafts.Clear();
            if (changed) _kept?.Invoke();
        }

        /// <summary>Turns to someone's page.</summary>
        public void Turn(int person)
        {
            Person = Math.Clamp(person, 0, _people.Count - 1);
            Show(Section);
        }

        /// <summary>Opens a section, at an entry if given (else its first).</summary>
        public void Show(string section, string entry = null)
        {
            Section = Array.IndexOf(Sections, section) >= 0 ? section : Sections[0];
            foreach (var kv in _tabs) kv.Value.EnableInClassList("sf-notebook__tab--on", kv.Key == Section);
            for (var i = 0; i < _faces.Count; i++) _faces[i].EnableInClassList("sf-notebook__tab--on", i == Person);
            Selected = entry;
            Fill();
            _list.scrollOffset = UnityEngine.Vector2.zero;
            _detail.scrollOffset = UnityEngine.Vector2.zero;
        }

        /// <summary>The list as things stand (a point more, a perk chosen), where it was scrolled to.</summary>
        private void Fill()
        {
            _list.Clear();
            Standing();
            var first = Section switch { "skills" => Skills(), "perks" => PerkRows(), _ => Self() };
            Select(Selected ?? first);
        }

        /// <summary>The top of the left page: the level, how far to the next, and what there is to spend.</summary>
        private void Standing()
        {
            var box = new VisualElement();
            box.AddToClassList("sf-you__standing");
            var level = new Label(Strings.Get("you.level", S.Level));
            level.AddToClassList("sf-notebook__title");
            box.Add(level);
            var (into, of) = SheetDraft.Progress(S);
            if (Chooses)
            {
                var bar = new VisualElement { pickingMode = PickingMode.Ignore };
                bar.AddToClassList("sf-you__bar");
                var fill = new VisualElement();
                fill.AddToClassList("sf-you__fill");
                fill.style.width = Length.Percent(of > 0 ? 100f * into / of : 100f);
                bar.Add(fill);
                box.Add(bar);
                box.Add(Small(of > 0 ? Strings.Get("you.xp", into, of) : Strings.Get("you.top")));
                if (Section == "skills") box.Add(Small(S.UnspentSkill == 1 ? Strings.Get("you.point") : Strings.Get("you.points", S.UnspentSkill), S.UnspentSkill > 0));
                if (Section == "perks") box.Add(Small(S.PendingPerks == 1 ? Strings.Get("you.pick") : S.PendingPerks > 1 ? Strings.Get("you.picks", S.PendingPerks) : Strings.Get("you.no_picks", Rules.PerkEvery), S.PendingPerks > 0));
                if (Section != "self") box.Add(Small(Strings.Get("you.kept")));
            }
            else box.Add(Small(Strings.Get("you.companion", _people[Person].Name)));
            _list.Add(box);
        }

        private static Label Small(string text, bool lit = false)
        {
            var l = new Label(text);
            l.AddToClassList("sf-notebook__sub");
            l.EnableInClassList("sf-you__lit", lit);
            return l;
        }

        private void Heading(string key)
        {
            var l = new Label(Strings.Get(key).ToUpperInvariant());
            l.AddToClassList("sf-creation__heading");
            _list.Add(l);
        }

        private void Row(string id, string title, string value, string sub = null, bool dim = false)
        {
            var row = new Button(() => Select(id)) { name = "entry-" + id };
            row.AddToClassList("sf-notebook__row");
            row.EnableInClassList("sf-notebook__row--closed", dim);
            var line = new VisualElement { pickingMode = PickingMode.Ignore };
            line.AddToClassList("sf-you__line");
            var t = new Label(title) { pickingMode = PickingMode.Ignore };
            t.AddToClassList("sf-notebook__row-title");
            t.AddToClassList("sf-grow");
            line.Add(t);
            if (!string.IsNullOrEmpty(value))
            {
                var v = new Label(value) { pickingMode = PickingMode.Ignore };
                v.AddToClassList("sf-notebook__row-title");
                v.AddToClassList("sf-you__value");
                line.Add(v);
            }
            row.Add(line);
            if (!string.IsNullOrEmpty(sub))
            {
                var l = new Label(sub) { pickingMode = PickingMode.Ignore };
                l.AddToClassList("sf-notebook__row-sub");
                row.Add(l);
            }
            _list.Add(row);
        }

        // ---- the left page ------------------------------------------------------------------------------------------

        private string Self()
        {
            var d = Sheet.Derived(S);
            Row("condition", Strings.Get("you.condition"), Strings.Get("you.health", Math.Max(0, S.Hp), d.MaxHp));
            Heading("you.attributes");
            foreach (var a in Rules.Attributes) Row("attr." + a, Rules.AttributeInfos[a].Name, Sheet.Attr(S, a).ToString());
            if (S.Traits.Count > 0)
            {
                Heading("you.traits");
                foreach (var t in S.Traits) if (Registry.Traits.TryGetValue(t, out var def)) Row("trait." + t, def.Name, null);
            }
            var chrome = S.Chrome?.Values.Where(c => c != null && Chrome.Def(c.Id) != null).ToList();
            if (chrome != null && chrome.Count > 0)
            {
                Heading("you.chrome");
                var (level, risk) = DriftWords();
                Row("drift", level, Bionics.Risk(S) > 0 ? Strings.Get("bionic.risk", BionicView.Percent(Bionics.Risk(S))) : null, risk);
                foreach (var c in chrome)
                    Row("chrome." + c.Id, Chrome.Def(c.Id).Name, $"{(int)Math.Round(c.Condition * 100)}%", string.Join(" · ", BionicView.OfPiece(Chrome.Def(c.Id), Strings.Get, S).Select(a => a.Name)));
            }
            return "condition";
        }

        private string Skills()
        {
            string group = null, first = null;
            foreach (var k in Rules.Skills)
            {
                var info = Rules.SkillInfos[k];
                if (info.Group != group) { group = info.Group; Heading("you.group." + group); }
                first ??= k;
                Row(k, info.Name, Sheet.Skill(S, k) + "%", S.Tagged.Contains(k) ? Strings.Get("you.tagged") : null);
            }
            return first;
        }

        private string PerkRows()
        {
            string first = null; var part = "";
            foreach (var id in SheetDraft.Perks(S))
            {
                var at = SheetDraft.Standing(S, id); var p = Registry.Perks[id];
                var now = at == PerkStanding.Open ? "open" : at == PerkStanding.Closed ? "closed" : "had";
                if (!Chooses && now != "had") continue;   // (a companion's page says what they have)
                if (now != part) { part = now; Heading("you.perks_" + now); }
                first ??= id;
                var missing = at == PerkStanding.Closed ? string.Join(" · ", SheetDraft.Needs(S, id).Where(n => !n.Met).Select(Need)) : null;
                Row(id, p.Name, (p.Ranks ?? 1) > 1 && S.PerkRank(id) > 0 ? Strings.Get("you.rank", S.PerkRank(id), p.Ranks) : null, missing, at == PerkStanding.Closed);
            }
            if (first != null) return first;
            var none = new Label(Strings.Get("you.no_perks"));
            none.AddToClassList("sf-notebook__empty");
            _list.Add(none);
            return null;
        }

        private static string Need(PerkNeed n) => n.Kind switch
        {
            "level" => Strings.Get("you.level", n.Needs),
            "attr" => $"{Rules.AttributeInfos[n.Id].Name} {n.Needs}",
            "skill" => $"{Rules.SkillInfos[n.Id].Name} {n.Needs}%",
            _ => Strings.Get("you.without", Registry.Traits.TryGetValue(n.Id, out var t) ? t.Name : n.Id),
        };

        // ---- the right page -----------------------------------------------------------------------------------------

        /// <summary>Writes an entry out on the right page.</summary>
        public void Select(string id)
        {
            Selected = id;
            foreach (var row in _list.Query<Button>(className: "sf-notebook__row").ToList())
                row.EnableInClassList("sf-notebook__row--on", row.name == "entry-" + id);
            _detail.Clear();
            if (id == null) return;
            if (Section == "skills") Skill(id);
            else if (Section == "perks") Perk(id);
            else if (id == "condition") Condition();
            else if (id.StartsWith("attr.")) Attribute(id.Substring(5));
            else if (id.StartsWith("trait.") && Registry.Traits.TryGetValue(id.Substring(6), out var t)) { Title(t.Name); Para(t.Desc); }
            else if (id.StartsWith("chrome.")) Piece(Chrome.Def(id.Substring(7)));
            else if (id == "drift")
            {
                var (level, risk) = DriftWords();
                Title(level); Para(risk); Para(Strings.Get("drift.episode"));
            }
        }

        /// <summary>Drift in words: how much, and what it risks in the next fight and what brings it down.</summary>
        private (string Level, string Risk) DriftWords() => BionicView.Drift(S, Chrome.DriftBaseline(S, Sheet.Attr(S, "grit")), Strings.Get);

        /// <summary>An implant written out: what it is, whether it works, what it gives, what each of its abilities does and costs.</summary>
        private void Piece(ChromeDef c)
        {
            if (c == null) return;
            var works = S.Chrome.TryGetValue(c.Slot, out var p) && p != null && p.Condition >= Chrome.Working;
            Title(c.Name, Strings.Get("surgery.slot." + c.Slot) + (works ? "" : " · " + Strings.Get("surgery.not_working")));
            Para(c.Desc);
            foreach (var (what, amount) in Core.World.Surgery.Gives(c)) Item($"{what} {amount}");
            foreach (var (name, cost, does) in BionicView.OfPiece(c, Strings.Get, S)) Item((cost != null ? $"{name} ({cost})" : name) + ": " + does);
        }

        private void Title(string text, string sub = null)
        {
            var t = new Label(text);
            t.AddToClassList("sf-notebook__title");
            _detail.Add(t);
            if (!string.IsNullOrEmpty(sub)) _detail.Add(Small(sub));
        }

        private void Para(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            var p = new Label(text);
            p.AddToClassList("sf-notebook__para");
            _detail.Add(p);
        }

        private void Item(string text, bool? done = null)
        {
            var row = new VisualElement();
            row.AddToClassList("sf-notebook__item");
            if (done is { } d)
            {
                row.EnableInClassList("sf-notebook__item--done", d);
                var box = new Label(d ? "●" : "○");
                box.AddToClassList("sf-notebook__box");
                row.Add(box);
            }
            var l = new Label(text);
            l.AddToClassList("sf-notebook__item-text");
            row.Add(l);
            _detail.Add(row);
        }

        /// <summary>A number with its name, right-aligned on the page.</summary>
        private void Figure(string key, string value)
        {
            var row = new VisualElement();
            row.AddToClassList("sf-notebook__item");
            var l = new Label(Strings.Get(key));
            l.AddToClassList("sf-notebook__item-text");
            l.AddToClassList("sf-grow");
            row.Add(l);
            var v = new Label(value);
            v.AddToClassList("sf-notebook__item-text");
            v.AddToClassList("sf-you__value");
            row.Add(v);
            _detail.Add(row);
        }

        private void Condition()
        {
            var d = Sheet.Derived(S);
            Title(_people[Person].Name, Strings.Get("you.health", Math.Max(0, S.Hp), d.MaxHp));
            foreach (var part in BodyParts.All) if (S.IsCrippled(part)) Item(Strings.Get("you.crippled." + part), false);
            if (S.Rads > 0) Item(Strings.Get("you.rads", S.Rads));
            foreach (var e in S.Effects) if (!string.IsNullOrEmpty(e.Name)) Item(e.Name);
            if (S.Drift is { } drift && drift >= 1 || Bionics.Any(S))
            {
                var (level, risk) = DriftWords();
                Item(risk != null ? level + ". " + risk : level);
            }
            Figure("you.derived.ap", d.Ap.ToString());
            Figure("you.derived.initiative", d.Initiative.ToString());
            Figure("you.derived.crit", d.Crit + "%");
            Figure("you.derived.armour", Strings.Get("you.armour", d.Dt, d.Dr));
            Figure("you.derived.sight", Strings.Get("you.metres", d.SightRange));
            Figure("you.derived.carry", Strings.Get("you.kg", d.Carry));
            Figure("you.derived.rads", d.RadResist + "%");
            Figure("you.derived.poison", d.PoisonResist + "%");
            if (Chooses) Figure("you.derived.companions", d.Companions.ToString());
        }

        private void Attribute(string a)
        {
            var info = Rules.AttributeInfos[a];
            var now = Sheet.Attr(S, a); var born = S.BaseAttrs.TryGetValue(a, out var b) ? b : now;
            Title($"{info.Name} {now}", now != born ? Strings.Get("you.base", born) : null);
            Para(info.Desc);
        }

        private void Skill(string k)
        {
            var info = Rules.SkillInfos[k]; var value = Sheet.Skill(S, k);
            Title($"{info.Name} {value}%", S.Tagged.Contains(k) ? Strings.Get("you.tagged_long") : null);
            if (Chooses)
            {
                var steps = new VisualElement();
                steps.AddToClassList("sf-you__steps");
                Step(steps, "lower5", "−5", Draft.CanLower(k), () => Draft.Lower(k, 5));
                Step(steps, "lower", "−1", Draft.CanLower(k), () => Draft.Lower(k));
                Step(steps, "raise", "+1", Draft.CanRaise(k), () => Draft.Raise(k));
                Step(steps, "raise5", "+5", Draft.CanRaise(k), () => Draft.Raise(k, 5));
                _detail.Add(steps);
            }
            Para(info.Desc);
            var m = Rules.Masteries[k];
            Item(Strings.Get("you.mastery", 50, m[0].Name, m[0].Desc), value >= 50);
            Item(Strings.Get("you.mastery", 100, m[1].Name, m[1].Desc), value >= 100);
        }

        private void Step(VisualElement into, string name, string text, bool on, Action act)
        {
            var b = new Button(() => { act(); Fill(); }) { name = "you-" + name, text = text };
            b.AddToClassList("sf-button");
            b.AddToClassList("sf-you__step");
            b.SetEnabled(on);
            into.Add(b);
        }

        private void Perk(string id)
        {
            var p = Registry.Perks[id]; var rank = S.PerkRank(id); var ranks = p.Ranks ?? 1;
            Title(p.Name, ranks > 1 ? Strings.Get("you.rank", rank, ranks) : rank > 0 ? Strings.Get("you.had") : null);
            if (Chooses && Draft.CanUnpick(id)) Choice("you-leave", "you.leave", true, () => Draft.Unpick(id));
            if (Chooses && SheetDraft.Standing(S, id) == PerkStanding.Open) Choice("you-choose", rank > 0 ? "you.choose_more" : "you.choose", false, () => Draft.Pick(id));
            Para(p.Desc);
            if (rank < ranks) foreach (var n in SheetDraft.Needs(S, id)) Item(Need(n) + (n.Met || n.Kind == "trait" ? "" : " " + Strings.Get("you.has", n.Has)), n.Met);
        }

        private void Choice(string name, string key, bool quiet, Action act)
        {
            var b = new Button(() => { act(); Fill(); }) { name = name, text = Strings.Get(key) };
            b.AddToClassList("sf-button");
            if (quiet) b.AddToClassList("sf-button--quiet");
            b.AddToClassList("sf-notebook__track");
            _detail.Add(b);
        }
    }
}
