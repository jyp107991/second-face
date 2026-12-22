using System;
using SecondFace.Core.Save;
using SecondFace.Core.State;
using UnityEngine.UIElements;

namespace SecondFace.Game.UI
{
    /// <summary>What the title offers (P5.3j): the last save to continue (none: no continue), and what each choice does.</summary>
    public sealed class TitleModel
    {
        public SaveMeta Latest;
        /// <summary>Whether there is any save to load.</summary>
        public bool AnySave;
        /// <summary>What the world is doing while it comes in (null once it is in).</summary>
        public Func<string> Status;
        /// <summary>Whether what is behind the title can be seen (null: always); until it can, a dark cover hides it.</summary>
        public Func<bool> View;
        public Action Continue, NewGame, Load, Settings;
        /// <summary>The game stopped by itself last time: the title says so and offers its report.</summary>
        public bool Stopped;
        public Action Share;
    }

    /// <summary>
    /// The title (P5.3j, DESIGN_UNITY §6 "menus and settings are plain"): the name in the book face on a dark band down
    /// the left, a place of the world behind it once it is in (dark until then), and four choices under the thumb: continue (the last save, its person,
    /// place and day), a new game (character creation), load, settings. While the world is still coming in, a line under
    /// them says so; a game chosen meanwhile begins when it is in.
    /// </summary>
    public sealed class TitleScreen : UIScreen
    {
        private readonly TitleModel _m;
        private Label _status;
        private VisualElement _cover;
        private IVisualElementScheduledItem _tick;

        public TitleScreen(TitleModel model) { _m = model; }

        public override bool Opaque => false;
        public override bool HidesHud => true;

        public Button ContinueButton { get; private set; }
        public Button NewButton { get; private set; }
        public Button LoadButton { get; private set; }
        public Button SettingsButton { get; private set; }
        /// <summary>Hands over the report of a run that stopped by itself (null when none did).</summary>
        public Button ShareButton { get; private set; }

        protected internal override VisualElement Build()
        {
            var root = new VisualElement();
            root.AddToClassList("sf-start");
            if (_m.View != null && !_m.View())
            {
                _cover = new VisualElement { name = "title-cover", pickingMode = PickingMode.Ignore };
                _cover.AddToClassList("sf-start__cover");
                root.Add(_cover);
            }
            var band = new VisualElement();
            band.AddToClassList("sf-start__band");
            band.AddToClassList(UIService.SafeClass);
            band.AddToClassList(UIService.SafeNoRightClass);
            root.Add(band);
            var name = new Label();
            Strings.Bind(name, "title.name");
            name.AddToClassList("sf-start__name");
            band.Add(name);
            var rule = new VisualElement();
            rule.AddToClassList("sf-start__rule");
            band.Add(rule);
            var choices = new VisualElement();
            choices.AddToClassList("sf-start__choices");
            band.Add(choices);
            if (_m.Latest != null)
            {
                ContinueButton = Choice(choices, "title-continue", "title.continue", () => _m.Continue?.Invoke());
                var sub = new Label(Describe(_m.Latest)) { pickingMode = PickingMode.Ignore };
                sub.AddToClassList("sf-start__choice-sub");
                ContinueButton.Add(sub);
            }
            NewButton = Choice(choices, "title-new", "title.new", () => _m.NewGame?.Invoke());
            LoadButton = Choice(choices, "title-load", "title.load", () => _m.Load?.Invoke());
            LoadButton.SetEnabled(_m.AnySave);
            SettingsButton = Choice(choices, "title-settings", "title.settings", () => _m.Settings?.Invoke());
            if (_m.Stopped)
            {
                var row = new VisualElement { name = "title-stopped" };
                row.AddToClassList("sf-start__stopped");
                var say = new Label(Strings.Get("title.stopped")) { pickingMode = PickingMode.Ignore };
                say.AddToClassList("sf-start__stopped-text");
                row.Add(say);
                ShareButton = new Button(() => _m.Share?.Invoke()) { name = "title-share", text = Strings.Get("title.share") };
                ShareButton.AddToClassList("sf-button");
                ShareButton.AddToClassList("sf-button--quiet");
                row.Add(ShareButton);
                band.Add(row);
            }
            _status = new Label { name = "title-status", pickingMode = PickingMode.Ignore };
            _status.AddToClassList("sf-start__status");
            band.Add(_status);
            return root;
        }

        private static Button Choice(VisualElement into, string name, string key, Action act)
        {
            var b = new Button(act) { name = name };
            b.AddToClassList("sf-start__choice");
            var t = new Label(Strings.Get(key)) { pickingMode = PickingMode.Ignore };
            t.AddToClassList("sf-start__choice-text");
            b.Add(t);
            into.Add(b);
            return b;
        }

        /// <summary>A save in a line: what the story calls it (or that it is over), who, where, which day and hour.</summary>
        public static string Describe(SaveMeta m)
        {
            if (m == null) return "";
            var when = Strings.Get("hud.when", Clock.DayOf(m.Minutes), $"{(int)Clock.HourOf(m.Minutes):00}:{(int)(m.Minutes % 60):00}");
            var who = string.IsNullOrEmpty(m.Label) ? "" : m.Label + " · ";
            var where = string.IsNullOrEmpty(m.LocationName) ? "" : m.LocationName + " · ";
            var what = m.Finished ? Strings.Get("saves.finished") + " · " : string.IsNullOrEmpty(m.Title) ? "" : m.Title + " · ";
            return what + who + where + when;
        }

        protected internal override void Shown()
        {
            Tick();
            _tick = Root.schedule.Execute(Tick).Every(400);
        }

        protected internal override void Hidden()
        {
            _tick?.Pause();
            _tick = null;
        }

        private void Tick()
        {
            var s = _m.Status?.Invoke();
            // (the world comes in behind the cover, which clears once and then goes)
            if (_cover != null && _m.View())
            {
                var cover = _cover; _cover = null;
                cover.AddToClassList("sf-start__cover--clear");
                cover.schedule.Execute(() => cover.RemoveFromHierarchy()).ExecuteLater(1600);
            }
            _status.text = s ?? "";
            _status.style.display = string.IsNullOrEmpty(s) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// <summary>The title is where the back gesture ends: it stays.</summary>
        protected internal override bool Back() => false;
    }
}
