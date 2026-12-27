using System.Text;

namespace SecondFace.Core.World
{
    /// <summary>
    /// The content's words as the page prints them. The writing marks a stressed word with an asterisk on either side (*why*);
    /// the page sets it in the other slope of its type. A new paragraph is marked with a slash between two sentences ("…goes home. / In the
    /// morning…"): the page breaks the line there (the slash stood in the text itself, V119).
    /// </summary>
    public static class Prose
    {
        /// <summary>The text for a rich-text label, its first <paramref name="upTo"/> characters (as the page writes itself out).
        /// A mark that is never closed, or stands before a space, is an asterisk like any other.</summary>
        public static string Rich(string text, int upTo = int.MaxValue)
        {
            if (text == null) return "";
            var end = text.Length < upTo ? text.Length : upTo < 0 ? 0 : upTo;
            if (text.IndexOf('*') < 0 && text.IndexOf(" / ", System.StringComparison.Ordinal) < 0) return end == text.Length ? text : text.Substring(0, end);
            var sb = new StringBuilder(text.Length + 16);
            var open = false;
            for (var i = 0; i < end; i++)
            {
                var c = text[i];
                if (c == ' ' && Breaks(text, i)) { sb.Append("\n\n"); i += 2; continue; }
                if (c != '*') { sb.Append(c); continue; }
                if (open) { sb.Append("</i>"); open = false; }
                else if (i + 1 < text.Length && !char.IsWhiteSpace(text[i + 1]) && text.IndexOf('*', i + 1) > 0) { sb.Append("<i>"); open = true; }
                else sb.Append(c);
            }
            if (open) sb.Append("</i>");
            return sb.ToString();
        }

        /// <summary>A paragraph's mark begins here (at the space before its slash): after the end of a sentence or a colon, a quote or a
        /// stress closed after it, and before a capital, a quote or a stress. A slash between two names, two numbers or two verses is itself.</summary>
        private static bool Breaks(string t, int i)
        {
            if (i < 1 || i + 3 >= t.Length || t[i + 1] != '/' || t[i + 2] != ' ') return false;
            var next = t[i + 3];
            return ".!?:…\"'”’*)".IndexOf(t[i - 1]) >= 0 && (char.IsUpper(next) || "\"'“‘*({".IndexOf(next) >= 0);
        }
    }
}
