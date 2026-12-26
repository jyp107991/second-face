using System.Collections.Generic;
using SecondFace.Core.Npc;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// The scars and tattoos of the library's people (Core <see cref="Looks.Scars"/>, <see cref="Looks.Tattoos"/>): small maps in the texture
    /// layout every Rocketbox head shares, drawn by rule (tools/unity/people/face_marks.py), laid once into the person's own photographed
    /// skin with their years (<see cref="AgedFace"/>). The player chooses theirs in creation; a named person's scar is as they are written.
    /// </summary>
    public static class FaceMarks
    {
        /// <summary>The layout's side (texels), and each map's place in it (x, y from the top, width, height): the maps' own sizes.</summary>
        public const float Layout = 1024f;
        public static readonly IReadOnlyDictionary<string, Rect> Places = new Dictionary<string, Rect>
        {
            ["brow_cut"] = new Rect(556, 226, 56, 72),
            ["cheek_slash"] = new Rect(548, 316, 128, 108),
            ["lip_split"] = new Rect(508, 372, 36, 84),
            ["eye_line"] = new Rect(416, 214, 56, 170),
            ["burn_jaw"] = new Rect(300, 380, 150, 150),
            ["burn_cheek"] = new Rect(574, 296, 152, 164),
            ["chin_nick"] = new Rect(478, 456, 52, 32),
            ["nose_break"] = new Rect(486, 306, 56, 44),
            ["nine_neck"] = new Rect(648, 540, 60, 92),
            ["tally_cheek"] = new Rect(590, 352, 82, 66),
            ["tear"] = new Rect(562, 318, 32, 40),
            ["chin_lines"] = new Rect(478, 446, 68, 62),
            ["brow_dots"] = new Rect(548, 212, 74, 40),
            ["temple_spiral"] = new Rect(640, 220, 76, 76),
            ["jaw_stripes"] = new Rect(316, 414, 392, 92),
            ["eye_band"] = new Rect(296, 250, 432, 90),
        };

        /// <summary>The faces whose own hair lies over a mark (over 85 % of its ink by the hair's masks, Resources/Ageing): nothing of it is seen,
        /// and creation does not offer it with them. (<c>FaceMarksTests</c> looks at one of them.)</summary>
        private static readonly Dictionary<string, HashSet<string>> Covered = new()
        {
            ["brow_dots"] = new() { "Business_Female_03", "Female_Adult_12" },
            ["temple_spiral"] = new() { "Business_Female_02", "Business_Female_03", "Female_Adult_03", "Female_Adult_05", "Female_Adult_12" },
        };

        /// <summary>Whether a mark lies wholly under the hair of a face of the library.</summary>
        public static bool Under(string mark, string rb) => mark != null && rb != null && Covered.TryGetValue(mark, out var who) && who.Contains(rb);

        /// <summary>Where a mark's skin is taken from for the hair it cuts (a brow has none in its scar): texels up the face, 0 for the rest.</summary>
        private static float Bare(string mark) => mark is "brow_cut" or "eye_line" ? 30f : 0f;

        public static bool Any(PlayerLook look) => look != null && (Known(look.Scar) || Known(look.Tattoo));
        public static bool Known(string mark) => mark != null && Places.ContainsKey(mark);

        /// <summary>How far a figure that faces the eye turns (degrees about its height) to show a mark: their left is the layout's larger x.</summary>
        public static float Turn(string mark) => Known(mark) ? Mathf.Clamp((Places[mark].center.x - Layout / 2f) * 0.3f, -50f, 50f) : 0f;

        /// <summary>A mark's map and its place in texture coordinates (v up), and in <paramref name="bare"/> how far up the bare skin is.</summary>
        internal static Texture2D Map(string mark, out Vector4 at, out float bare)
        {
            at = Vector4.zero; bare = 0f;
            if (!Known(mark)) return null;
            var r = Places[mark];
            at = new Vector4(r.x / Layout, 1f - (r.y + r.height) / Layout, r.width / Layout, r.height / Layout);
            bare = Bare(mark) / Layout;
            return Resources.Load<Texture2D>("Marks/" + mark);
        }
    }
}
