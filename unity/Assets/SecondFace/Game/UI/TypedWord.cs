namespace SecondFace.Game.UI
{
    /// <summary>What was typed on a phone's keyboard, kept when the keyboard is put away with Back. Unity looks at the keyboard ten times a
    /// second; when it finds it cancelled it puts the field's old text back and only then lets go of it. So the word is given back once the
    /// field has no keyboard any more, never while a cancelled one still hangs on it (given back then, Unity wiped it a moment later).</summary>
    public sealed class TypedWord
    {
        private string _typed;

        /// <summary>One look: whether the field has a keyboard, whether it is up, and what stands on it. Returns the word to put into the
        /// field, once, after the keyboard is gone; null otherwise.</summary>
        public string Tick(bool board, bool up, string text)
        {
            if (board) { if (up) _typed = text; return null; }
            var kept = _typed;
            _typed = null;
            return kept;
        }
    }
}
