using System;
using System.Collections.Generic;

namespace SecondFace.Core.Npc
{
    /// <summary>
    /// A face some years on (the pictures that show the player older): how grey the hair is, how much of the years the skin
    /// has and how far the shape has gone, all from the age the person really is at the time shown: the age their own
    /// photographed face looks (<see cref="RbPerson.Age"/>) and the years since. One greying for hair, brows and beard, and
    /// never before 55. Game <c>AgedFace</c> puts it on a body; the offline renders (tools/unity/people/ageing) use the same sums.
    /// </summary>
    public static class Ageing
    {
        /// <summary>The age a character is made at, for a body whose own age is not known (Creation).</summary>
        public const int MadeAt = 24;
        /// <summary>The years after <see cref="Bodies.GreyFrom"/> in which a head of hair goes white: an eighth of it at 60, under
        /// half at 65, three quarters at 70, nearly all from 75.</summary>
        public const double GreyYears = 22;
        /// <summary>The years the shape <c>aged</c> spans (MakeHuman's young adult to its old one).</summary>
        public const double ShapeYears = 38;

        /// <summary>The share of the hair, the brows and the beard that is white at an age: 0 before 55, 1 from 77.</summary>
        public static double Grey(double age) => Bodies.GreyRamp(age, GreyYears);

        /// <summary>The share of a named person's hair that is white: by their age, and at least as much as the grey they are written with
        /// (<see cref="Bodies.GreyOf"/>), never before <see cref="Bodies.GreyFrom"/>. By age alone the "grey-braided" woman of sixty-one was
        /// red-brown, and with her most of the 70 people of 55 and over who are written grey (played 2026-12-27).</summary>
        public static double White(LookDef look)
        {
            if (look?.Age is not { } age || age < Bodies.GreyFrom) return 0;
            var grey = Grey(age);
            if (look.Over?["hair"] is Newtonsoft.Json.Linq.JObject hair && hair["color"] is { Type: Newtonsoft.Json.Linq.JTokenType.Integer } written && Bodies.IsGrey((int)written))
                grey = Math.Max(grey, Bodies.GreyOf((int)written));
            return grey;
        }

        /// <summary>The share of what is still coloured at one age that is white at a later one (a face photographed at 60 has its
        /// grey already in the photograph).</summary>
        public static double Greyed(double from, double to) => to <= from ? 0 : (Grey(to) - Grey(from)) / Math.Max(1e-3, 1 - Grey(from));

        /// <summary>The same for a share of white that is given: what is still coloured in the photograph of a face of this age that has to go white.</summary>
        public static float Whitened(double from, double white) => (float)Math.Clamp((white - Grey(from)) / Math.Max(1e-3, 1 - Grey(from)), 0, 1);

        /// <summary>The years by which a people's skin lines later than a north European's, with whom the maps were made. Women
        /// asked in four countries reported marked lines at 40-59 (white), 50-69 (Asian) and 60-79 (Black) (Alexis et al. 2019,
        /// Dermatologic Surgery); photographs graded by one observer put Japanese and American women level again on the brow and
        /// round the eyes when old (Tsukahara et al. 2004), so most and not all of that is taken.</summary>
        public static double Later(string people) => people switch
        {
            "west_african" or "caribbean" => 15, "east_asian" or "southeast_asian" or "south_asian" => 8, _ => 0,
        };

        /// <summary>The fewest years a person is drawn older by: less than this is not seen on a face.</summary>
        public const int Least = 6;

        /// <summary>The years between a person and the face that stands for them, when they are older than it (0: they are not, or
        /// hardly). The library is young, with one woman past forty and nobody past sixty, and the frontier is not.</summary>
        public static int YearsOn(double? age, RbPerson face)
        {
            if (age is not { } a || face == null) return 0;
            var y = (int)Math.Round(a) - face.Age;
            return y >= Least ? y : 0;
        }

        private const double Deepest = 1.9;

        /// <summary>How lined a people's skin is at an age, in the lines of the library's own sixty-year-old (1.25 there).</summary>
        public static double Lines(string people, double age) =>
            Math.Min(1.25 * Math.Pow(Math.Max(0, age - Later(people) - 22) / 38, 1.15), Deepest);

        /// <summary>The lines drawn on a face for the years between two ages: more of them early than the plain difference, for
        /// people who live out of doors, so that nineteen years are seen, and never past the deepest there are.</summary>
        public static double Skin(string people, double from, double to) =>
            Deepest * (1 - Math.Exp(-0.94 * Math.Max(0, Lines(people, to) - Lines(people, from))));

        /// <summary>How far the shape has gone towards the old one after these years (0..1).</summary>
        public static double Shape(double years) => Math.Clamp(years / ShapeYears, 0, 1);

        /// <summary>The share of the shape <c>aged</c> a head wears after these years.</summary>
        public static double Old(string head, double years) => Shape(years) * (head != null && AgeingData.Years.TryGetValue(head, out var y) ? y[0] : 1);

        /// <summary>A person's own face with the years' changes added (<see cref="AgeingData.Years"/>: the ears and the nose longer
        /// and its tip lower, the lips thinner, the eyes less open and the skin under them slack, the mouth's corners and the brow
        /// lower, fuller under the chin, as measured in Europeans, Koreans and Han Chinese by Baldasso et al. 2019, Lee et al. 2019
        /// and Li et al. 2013), held inside what the sculptor allows that head (<see cref="RocketboxSculpt.Clamp"/>).</summary>
        public static Dictionary<string, float> Face(string head, IReadOnlyDictionary<string, float> own, double years)
        {
            var v = new Dictionary<string, float>();
            if (own != null) foreach (var kv in own) v[kv.Key] = kv.Value;
            if (head != null && AgeingData.Years.TryGetValue(head, out var y))
                for (var i = 0; i < AgeingData.Moves.Length; i++)
                    if (y[i + 1] != 0f) v[AgeingData.Moves[i]] = (v.TryGetValue(AgeingData.Moves[i], out var x) ? x : 0f) + y[i + 1] * (float)Shape(years);
            return RocketboxSculpt.Clamp(head, v);
        }
    }
}
