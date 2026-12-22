using System;
using SecondFace.Core.World;
using UnityEngine.UIElements;

namespace SecondFace.Game.UI
{
    /// <summary>
    /// A one-time tip on the screen (P12, Core <see cref="Tips"/>): a small plate at the top, under the note line; in a conversation it
    /// moves left, off the page. It takes a tap (which puts it away) and nothing else; it goes by itself after
    /// <see cref="Tips.Stay"/> seconds.
    /// </summary>
    public sealed class TipCard
    {
        private readonly VisualElement _root;
        private readonly Label _text;
        private IVisualElementScheduledItem _off;

        /// <summary>The tip on the screen (null none).</summary>
        public string Showing { get; private set; }
        public VisualElement Root => _root;
        /// <summary>It went, by a tap or by itself.</summary>
        public event Action Gone;

        public TipCard(UIService ui)
        {
            _root = new VisualElement { name = "tip" };
            _root.AddToClassList("sf-tip");
            _root.AddToClassList("sf-plate");
            _text = new Label { pickingMode = PickingMode.Ignore };
            _text.AddToClassList("sf-tip__text");
            _root.Add(_text);
            _root.AddManipulator(new Clickable(Hide));
            _root.style.display = DisplayStyle.None;
            ui.Root.Add(_root);
        }

        /// <summary>Shows a tip: on the walk under the compass, in a conversation off its page, in a fight under the turn order.</summary>
        public void Show(string id, bool talking, bool fighting = false)
        {
            Showing = id;
            _text.text = Strings.Get("tip." + id);
            _root.EnableInClassList("sf-tip--talk", talking);
            _root.EnableInClassList("sf-tip--fight", fighting);
            _root.style.display = DisplayStyle.Flex;
            _root.BringToFront();
            _off?.Pause();
            _off = _root.schedule.Execute(Hide).StartingIn((long)(Tips.Stay * 1000));
        }

        public void Hide()
        {
            if (Showing == null) return;
            Showing = null;
            _off?.Pause();
            _root.style.display = DisplayStyle.None;
            Gone?.Invoke();
        }
    }
}
