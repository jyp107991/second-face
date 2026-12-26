using System.Text;

namespace SecondFace.Core.World
{
    /// <summary>
    /// The content's words as the page prints them. The writing marks a stressed word with an asterisk on either side (*why*);
    /// the page sets it in the other slope of its type.
    /// </summary>
    public static class Prose
    {
        /// <summary>The text for a rich-text label, its first <paramref name="upTo"/> characters (as the page writes itself out).
        /// A mark that is never closed, or stands before a space, is an asterisk like any other.</summary>
        public static string Rich(string text, int upTo = int.MaxValue)
        {
            if (text == null) return "";
            var end = text.Length < upTo ? text.Length : upTo < 0 ? 0 : upTo;
            if (text.IndexOf('*') < 0) return end == text.Length ? text : text.Substring(0, end);
            var sb = new StringBuilder(text.Length + 16);
            var open = false;
            for (var i = 0; i < end; i++)
            {
                var c = text[i];
                if (c != '*') { sb.Append(c); continue; }
                if (open) { sb.Append("</i>"); open = false; }
                else if (i + 1 < text.Length && !char.IsWhiteSpace(text[i + 1]) && text.IndexOf('*', i + 1) > 0) { sb.Append("<i>"); open = true; }
                else sb.Append(c);
            }
            if (open) sb.Append("</i>");
            return sb.ToString();
        }
    }
}
