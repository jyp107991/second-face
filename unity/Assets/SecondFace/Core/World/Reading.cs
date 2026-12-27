using System;
using System.Collections.Generic;

namespace SecondFace.Core.World
{
    /// <summary>
    /// How long a line has to stand to be read, and where a long one is cut. Subtitles for grown readers run at up to 17 characters
    /// a second; this game asks for 15, and two seconds to find the line, because the eye is on the world when it comes.
    /// </summary>
    public static class Reading
    {
        public const double PerSecond = 15, Found = 2, Least = 4;
        /// <summary>The most one card holds (six lines of the place's card at the default text size).</summary>
        public const int Card = 300;

        public static double Seconds(string text) => Math.Max(Least, Found + (text?.Length ?? 0) / PerSecond);

        /// <summary>A text in pieces of at most <paramref name="most"/> characters, cut where a sentence ends (with none that
        /// fits, where a part of one does, at its comma; else between two words). A last piece of a few words goes with the one before it.</summary>
        public static List<string> Cut(string text, int most = Card)
        {
            var list = new List<string>();
            if (string.IsNullOrWhiteSpace(text)) return list;
            foreach (var part in text.Replace("\r", "").Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries))
            {
                var rest = part.Trim();
                while (rest.Length > most + most / 6)
                {
                    var at = SentenceEnd(rest, most);
                    if (at <= most / 4) at = PartEnd(rest, most);
                    if (at <= most / 4) at = rest.LastIndexOf(' ', Math.Min(most, rest.Length - 1));
                    if (at <= 0) at = most;
                    list.Add(rest.Substring(0, at).Trim());
                    rest = rest.Substring(at).Trim();
                }
                if (rest.Length > 0) list.Add(rest);
            }
            return list;
        }

        /// <summary>Just past the last comma, semicolon or colon within <paramref name="most"/> characters (0: there is none). A sentence as long as a
        /// card was broken in the middle of a phrase: "... a control tower with" (played 2026-12-27).</summary>
        private static int PartEnd(string s, int most)
        {
            for (var i = Math.Min(most, s.Length - 1) - 1; i > 0; i--)
                if ((s[i] == ',' || s[i] == ';' || s[i] == ':') && char.IsWhiteSpace(s[i + 1])) return i + 1;
            return 0;
        }

        /// <summary>Just past the last sentence that ends within <paramref name="most"/> characters (0: none does).</summary>
        private static int SentenceEnd(string s, int most)
        {
            for (var i = Math.Min(most, s.Length - 1) - 1; i > 0; i--)
            {
                if (s[i] != '.' && s[i] != '?' && s[i] != '!' && s[i] != '…') continue;
                var end = i + 1;
                while (end < s.Length && (s[end] == '"' || s[end] == '”' || s[end] == '\'' || s[end] == ')')) end++;
                if (end < s.Length && char.IsWhiteSpace(s[end]) && end <= most) return end;
            }
            return 0;
        }
    }
}
