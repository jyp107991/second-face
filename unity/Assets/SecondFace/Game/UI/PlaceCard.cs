using System;
using System.Collections.Generic;
using SecondFace.Core.World;
using UnityEngine.UIElements;

namespace SecondFace.Game.UI
{
    /// <summary>
    /// What a place says when the player comes into it (a map's trigger): a card under the objective that stands for as long as
    /// it takes to read (Core <see cref="Reading"/>), a long text cut at a sentence into several, one after another. A tap turns to
    /// the next or puts it away. Its time runs only while the walk is in view: a conversation, a page, a fight or a tip put
    /// it by, and it comes back after them.
    /// </summary>
    public sealed class PlaceCard
    {
        public VisualElement Root { get; }
        private readonly Label _text, _more;
        private readonly Queue<string> _waiting = new();
        private float _left;

        /// <summary>The words on the card (null: none).</summary>
        public string Showing { get; private set; }
        /// <summary>It is on the screen now.</summary>
        public bool On => Showing != null && Root.style.display == DisplayStyle.Flex;
        /// <summary>Pieces still to come.</summary>
        public int Waiting => _waiting.Count;

        public PlaceCard(VisualElement area)
        {
            Root = new VisualElement { name = "hud-place" };
            Root.AddToClassList("sf-plate");
            Root.AddToClassList("sf-hud__place");
            _text = new Label { pickingMode = PickingMode.Ignore };
            _text.AddToClassList("sf-hud__place-text");
            Root.Add(_text);
            _more = new Label { pickingMode = PickingMode.Ignore };
            _more.AddToClassList("sf-hud__place-more");
            Strings.Bind(_more, "hud.place_more");
            Root.Add(_more);
            Root.AddManipulator(new Clickable(Next));
            Root.style.display = DisplayStyle.None;
            area.Add(Root);
        }

        public void Tell(string text)
        {
            foreach (var piece in Reading.Cut(text)) _waiting.Enqueue(piece);
            if (Showing == null) Next(); else Arrow();
        }

        /// <summary>The next piece, or nothing more to read.</summary>
        public void Next()
        {
            Showing = _waiting.Count > 0 ? _waiting.Dequeue() : null;
            if (Showing == null) { Root.style.display = DisplayStyle.None; return; }
            _text.text = Showing;
            _left = (float)Reading.Seconds(Showing);
            Arrow();
        }

        private void Arrow() => _more.style.display = _waiting.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;

        /// <summary>A frame of it. <paramref name="view"/>: the walk is in view and nothing else asks to be read.</summary>
        public void Tick(float seconds, bool view)
        {
            Root.style.display = Showing != null && view ? DisplayStyle.Flex : DisplayStyle.None;
            if (Showing == null || !view) return;
            _left -= seconds;
            if (_left <= 0f) Next();
        }

        public void Clear()
        {
            _waiting.Clear();
            Showing = null;
            Root.style.display = DisplayStyle.None;
        }
    }
}
