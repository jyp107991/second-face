using System.Collections.Generic;
using SecondFace.Core.Combat;

namespace SecondFace.Game.Fighting
{
    /// <summary>
    /// (Q2) The whole-body plays asked of a fighter while its body is bound, each played when its turn comes. A play the battle ordered
    /// (<see cref="AppliedPlay"/>) has moved the unit's place already, so none of them is ever lost: they wait in the order they were asked,
    /// and each has the whole bound from its own turn on. A play the view chose for itself (an aim, a stance) is worth its last word only:
    /// the next one asked takes its place, as a later crossfade would have.
    /// (One slot held them all. Blows come every half second and a dodge takes a whole one, so three blows that missed one body put the
    /// third's dodge in the second's place; the view was never told, a fall waited 4 s for a play that was in no queue, and the next play
    /// started away from the end of the lost one: 17 dodges never seen in one run of the story, 2026-12-22.)
    /// Free of Unity: <c>PlayQueueTests</c> plays it.
    /// </summary>
    public sealed class PlayQueue
    {
        public readonly struct Ask
        {
            public readonly string State; public readonly float? Fade; public readonly bool Restart; public readonly float? From;
            /// <summary>The battle's play, or null for one the view chose.</summary>
            public readonly AppliedPlay Ordered;
            /// <summary>When it was asked (s) and in which frame.</summary>
            public readonly float At; public readonly int Frame;
            public Ask(string state, float? fade, bool restart, float? from, AppliedPlay ordered, float at, int frame)
            { State = state; Fade = fade; Restart = restart; From = from; Ordered = ordered; At = at; Frame = frame; }
        }

        private readonly List<Ask> _asks = new();
        private float _turn = float.NegativeInfinity;

        public int Count => _asks.Count;
        public bool Any => _asks.Count > 0;
        /// <summary>The next to be played (there is one: <see cref="Any"/>).</summary>
        public Ask First => _asks[0];
        /// <summary>A play the battle ordered is waiting.</summary>
        public bool HasOrdered { get { foreach (var a in _asks) if (a.Ordered != null) return true; return false; } }
        public bool Has(string state) { foreach (var a in _asks) if (a.State == state) return true; return false; }

        /// <summary>One more waits, behind the rest. True: it took the place of one the view had chosen (its wait counts on from that one's).</summary>
        public bool Add(Ask a)
        {
            var last = _asks.Count - 1;
            if (last < 0 || _asks[last].Ordered != null) { _asks.Add(a); return false; }
            var was = _asks[last];
            _asks[last] = new Ask(a.State, a.Fade, a.Restart, a.From, a.Ordered, was.At, was.Frame);
            return true;
        }

        /// <summary>How long the first has waited (s): from its asking, or from when the one before it was played.</summary>
        public float Waited(float now) => _asks.Count == 0 ? 0f : now - (_asks[0].At > _turn ? _asks[0].At : _turn);

        /// <summary>The first leaves the queue to be played now: the next one's turn begins.</summary>
        public Ask Take(float now)
        {
            var a = _asks[0];
            _asks.RemoveAt(0);
            _turn = now;
            return a;
        }

        /// <summary>None waits any more; what waited, in order (the caller tells whoever ordered them).</summary>
        public List<Ask> Clear()
        {
            var all = new List<Ask>(_asks);
            _asks.Clear();
            return all;
        }
    }
}
