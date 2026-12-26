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
        private readonly LinkedList<string> _waiting = new();
        private readonly Func<float> _floor;
        private float _left;

        /// <summary>The words on the card (null: none).</summary>
        public string Showing { get; private set; }
        /// <summary>It is on the screen now.</summary>
        public bool On => Showing != null && Root.style.display == DisplayStyle.Flex;
        /// <summary>It came onto the screen, or left it.</summary>
        public event Action Turned;
        private bool _was;
        /// <summary>Pieces still to come.</summary>
        public int Waiting => _waiting.Count;

        /// <param name="floor">Where the card has to end (world units; what stands under it), none: anywhere.</param>
        public PlaceCard(VisualElement area, Func<float> floor = null)
        {
            _floor = floor;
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
            Root.RegisterCallback<GeometryChangedEvent>(_ => Fit());
            area.Add(Root);
        }

        /// <summary>A piece that runs over what stands under the card (a narrower screen, larger letters) is cut again at a sentence, and
        /// what is over comes next.</summary>
        private void Fit()
        {
            if (Showing == null || _floor == null || Showing.Length < 80) return;
            var over = Root.worldBound.yMax + 8f - _floor();
            var high = _text.worldBound.height;
            if (float.IsNaN(over) || over <= 0f || high <= 0f) return;
            // (the arrow's line comes with the cut when it was not there)
            if (_more.resolvedStyle.display == DisplayStyle.None) over += 30f;
            var pieces = Reading.Cut(Showing, Math.Max(60, (int)(Showing.Length * Math.Max(0.25f, (high - over) / high) * 6f / 7f)));
            if (pieces.Count < 2) return;
            for (var i = pieces.Count - 1; i > 0; i--) _waiting.AddFirst(pieces[i]);
            Say(pieces[0]);
        }

        public void Tell(string text)
        {
            foreach (var piece in Reading.Cut(text)) _waiting.AddLast(piece);
            if (Showing == null) Next(); else Arrow();
        }

        /// <summary>The next piece, or nothing more to read.</summary>
        public void Next()
        {
            if (_waiting.Count == 0) { Showing = null; Root.style.display = DisplayStyle.None; Turn(); return; }
            var piece = _waiting.First.Value; _waiting.RemoveFirst();
            Say(piece);
        }

        private void Say(string piece)
        {
            Showing = piece;
            _text.text = Prose.Rich(piece);
            _left = (float)Reading.Seconds(piece);
            Arrow();
        }

        private void Arrow() => _more.style.display = _waiting.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;

        /// <summary>A frame of it. <paramref name="view"/>: the walk is in view and nothing else asks to be read.</summary>
        public void Tick(float seconds, bool view)
        {
            Root.style.display = Showing != null && view ? DisplayStyle.Flex : DisplayStyle.None;
            Turn();
            if (Showing == null || !view) return;
            _left -= seconds;
            if (_left <= 0f) Next();
        }

        public void Clear()
        {
            _waiting.Clear();
            Showing = null;
            Root.style.display = DisplayStyle.None;
            Turn();
        }

        private void Turn()
        {
            if (_was == On) return;
            _was = On;
            Turned?.Invoke();
        }
    }
}
