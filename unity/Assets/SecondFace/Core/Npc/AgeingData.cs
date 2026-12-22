using System.Collections.Generic;

namespace SecondFace.Core.Npc
{
    /// <summary>What <see cref="Ageing"/>'s maps need beside them, made with them by tools/unity/people/ageing: where the
    /// lines lie in the heads' shared layout, the colour they take, and each head's own hair's middle luminance (linear), on the head's
    /// texture and on its cut-out cards, which the greying keeps the strands' light and dark about.</summary>
    public static class AgeingData
    {
        /// <summary>The lines' corner and size in the layout (v upwards).</summary>
        public static readonly (float X, float Y, float W, float H) Frame = (288f / 1024f, 444f / 1024f, 448f / 1024f, 400f / 1024f);

        public static (float R, float G, float B) Tint(bool male) => male ? (0.93f, 1.01f, 1.06f) : (0.88f, 1.02f, 1.1f);

        public static (float Head, float Cards) HairOf(string head) => head != null && Hair.TryGetValue(head, out var h) ? h : (0.02f, 0.02f);

        /// <summary>The heads that have a map of their hair: every one the player can choose.</summary>
        public static readonly IReadOnlyDictionary<string, (float Head, float Cards)> Hair = new Dictionary<string, (float, float)>
        {
            ["Business_Female_01"] = (0.0067f, 0.0070f),
            ["Business_Male_06"] = (0.0090f, 0.0090f),
            ["Business_Male_07"] = (0.0200f, 0.0200f),
            ["Construction_Male_03"] = (0.0038f, 0.0038f),
            ["Construction_Male_05"] = (0.0205f, 0.0205f),
            ["Construction_Male_06"] = (0.0081f, 0.0081f),
            ["Construction_Male_08"] = (0.0426f, 0.0426f),
            ["Female_Adult_01"] = (0.1801f, 0.1958f),
            ["Female_Adult_02"] = (0.0105f, 0.0114f),
            ["Female_Adult_03"] = (0.0060f, 0.0057f),
            ["Female_Adult_04"] = (0.3262f, 0.3617f),
            ["Female_Adult_07"] = (0.0160f, 0.0107f),
            ["Female_Adult_08"] = (0.0158f, 0.0164f),
            ["Female_Adult_09"] = (0.0258f, 0.0374f),
            ["Female_Adult_11"] = (0.0069f, 0.0065f),
            ["Female_Adult_12"] = (0.0119f, 0.0155f),
            ["Female_Adult_14"] = (0.0241f, 0.0400f),
            ["Female_Adult_15"] = (0.0509f, 0.0497f),
            ["Gardener_Male_01"] = (0.0209f, 0.0144f),
            ["Male_Adult_02"] = (0.0099f, 0.0094f),
            ["Male_Adult_04"] = (0.0109f, 0.0104f),
            ["Male_Adult_05"] = (0.0210f, 0.0144f),
            ["Male_Adult_06"] = (0.0246f, 0.0217f),
            ["Male_Adult_07"] = (0.0115f, 0.0020f),
            ["Male_Adult_08"] = (0.0342f, 0.0114f),
            ["Male_Adult_09"] = (0.0144f, 0.0075f),
            ["Male_Adult_10"] = (0.0043f, 0.0021f),
            ["Male_Adult_11"] = (0.0566f, 0.0566f),
            ["Male_Adult_12"] = (0.0056f, 0.0056f),
            ["Male_Adult_13"] = (0.0265f, 0.0265f),
            ["Male_Adult_14"] = (0.0286f, 0.0286f),
            ["Male_Adult_20"] = (0.0172f, 0.0172f),
            ["Medical_Female_03"] = (0.0295f, 0.0374f),
            ["Police_Male_06"] = (0.0165f, 0.0165f),
            ["Police_Male_07"] = (0.0109f, 0.0109f),
            ["Sports_Female_02"] = (0.0064f, 0.0016f),
            ["Sports_Male_04"] = (0.0228f, 0.0228f),
            ["cap_DM01s"] = (0.0135f, 0.0135f),
            ["cap_Fire_Male_07n"] = (0.0143f, 0.0143f),
            ["cap_Military_Male_02n"] = (0.0466f, 0.0466f),
            ["cap_Military_Male_03n"] = (0.0380f, 0.0380f),
            ["cap_Military_Male_05n"] = (0.0213f, 0.0213f),
            ["cap_PM02m"] = (0.0209f, 0.0209f),
            ["cap_Pilot_Male_03n"] = (0.0132f, 0.0132f),
            ["cap_Police_Male_01n"] = (0.0033f, 0.0033f),
            ["cap_Police_Male_03n"] = (0.0075f, 0.0075f),
            ["cap_Police_Male_04n"] = (0.0184f, 0.0184f),
            ["cap_Police_Male_05n"] = (0.0052f, 0.0052f),
            ["cap_Security_Male_01n"] = (0.1387f, 0.1387f),
            ["rel_FA06k"] = (0.0130f, 0.0119f),
            ["rel_FA10k"] = (0.0132f, 0.0144f),
            ["rel_MA15s"] = (0.0421f, 0.0421f),
            ["rel_MA19k"] = (0.0108f, 0.0108f),
        };

        /// <summary>The sliders the years move, in the order of <see cref="Years"/> after its first.</summary>
        public static readonly string[] Moves = { "chin-bones", "chin-height", "chin-width", "ear-scale", "eye-bag", "eye-height2", "eyebrows-trans", "mouth-angles", "mouth-laugh-lines", "mouth-lowerlip-volume", "mouth-upperlip-volume", "neck-double", "nose-point", "nose-scale-depth", "nose-scale-vert" };

        /// <summary>By head, what the whole of the years does to its shape: the share of the shape <c>aged</c>, then each slider of
        /// <see cref="Moves"/> (signed). Solved on the head's own mesh so that no measured feature of the old face lies more than a
        /// millimetre outside the library's own spread for the sex (the ends the sculptor's sliders stop at).</summary>
        public static readonly IReadOnlyDictionary<string, float[]> Years = new Dictionary<string, float[]>
        {
            ["Business_Female_01"] = new[] { 1f, 0f, 0f, 0f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.4f, -0.2f, -0.15f, 0f },
            ["Business_Male_06"] = new[] { 1f, 0f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.3f, -0.2f, -0.3f, 0.25f },
            ["Business_Male_07"] = new[] { 1f, -0.7f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0f, -0.2f, -0.3f, 0.25f },
            ["Construction_Male_03"] = new[] { 1f, -0.1f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0f, -0.2f, -0.3f, 0.25f },
            ["Construction_Male_05"] = new[] { 1f, 0f, 0.13f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, 0f, 0.3f, -0.2f, -0.3f, 0.25f },
            ["Construction_Male_06"] = new[] { 1f, 0f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.3f, -0.2f, -0.3f, 0.25f },
            ["Construction_Male_08"] = new[] { 1f, 0f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.3f, -0.2f, -0.3f, 0.25f },
            ["Female_Adult_01"] = new[] { 1f, 0f, 0f, 0f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.4f, -0.2f, -0.15f, 0.25f },
            ["Female_Adult_02"] = new[] { 1f, 0f, 0f, 0f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.4f, -0.05f, -0.15f, 0.25f },
            ["Female_Adult_03"] = new[] { 1f, 0f, 0f, 0f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.4f, -0.2f, -0.15f, 0.1f },
            ["Female_Adult_04"] = new[] { 1f, 0f, 0f, 0f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.4f, -0.2f, -0.15f, 0.25f },
            ["Female_Adult_07"] = new[] { 1f, 0f, 0f, 0f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.4f, -0.2f, -0.15f, 0.1f },
            ["Female_Adult_08"] = new[] { 1f, -0.29f, 0f, 0f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0f, -0.2f, -0.15f, 0.25f },
            ["Female_Adult_09"] = new[] { 1f, 0f, 0f, 0f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.4f, -0.2f, -0.15f, 0.25f },
            ["Female_Adult_11"] = new[] { 1f, 0f, 0f, 0f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.4f, -0.2f, -0.15f, 0.25f },
            ["Female_Adult_12"] = new[] { 1f, 0f, 0f, 0f, 0.35f, 0.3f, -0.3f, 0f, -0.25f, 0.25f, -0.15f, -0.15f, 0.4f, -0.2f, -0.15f, 0.25f },
            ["Female_Adult_14"] = new[] { 1f, 0f, 0f, 0f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.4f, -0.2f, -0.15f, 0.25f },
            ["Female_Adult_15"] = new[] { 1f, 0f, 0f, 0f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.4f, -0.2f, -0.15f, 0.25f },
            ["Gardener_Male_01"] = new[] { 1f, 0f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.3f, -0.2f, -0.3f, 0.25f },
            ["Male_Adult_02"] = new[] { 1f, 0f, 0.12f, 0.31f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.3f, -0.2f, -0.3f, 0.1f },
            ["Male_Adult_04"] = new[] { 1f, 0f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.3f, -0.2f, -0.3f, 0.25f },
            ["Male_Adult_05"] = new[] { 1f, 0f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.3f, -0.2f, -0.3f, 0.25f },
            ["Male_Adult_06"] = new[] { 1f, 0f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.3f, -0.2f, -0.3f, 0.25f },
            ["Male_Adult_07"] = new[] { 1f, 0f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.3f, -0.2f, -0.3f, 0.25f },
            ["Male_Adult_08"] = new[] { 1f, 0f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.3f, -0.2f, -0.3f, 0.25f },
            ["Male_Adult_09"] = new[] { 1f, 0f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.3f, -0.2f, -0.3f, 0f },
            ["Male_Adult_10"] = new[] { 1f, 0f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.3f, -0.2f, -0.3f, 0.25f },
            ["Male_Adult_11"] = new[] { 1f, 0f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.3f, -0.2f, -0.3f, 0.25f },
            ["Male_Adult_12"] = new[] { 1f, 0f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0f, -0.2f, -0.3f, 0.25f },
            ["Male_Adult_13"] = new[] { 1f, 0f, 0.13f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, 0f, 0.3f, -0.2f, -0.3f, 0.25f },
            ["Male_Adult_14"] = new[] { 0.9f, 0f, 0.16f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, 0f, 0.3f, -0.2f, -0.3f, 0f },
            ["Male_Adult_20"] = new[] { 1f, -0.7f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, 0f, 0f, -0.2f, -0.56f, 0f },
            ["Medical_Female_03"] = new[] { 1f, 0f, 0f, 0f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.4f, -0.2f, -0.15f, 0.25f },
            ["Police_Male_06"] = new[] { 1f, 0f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, 0f, 0.3f, -0.2f, -0.6f, 0.25f },
            ["Police_Male_07"] = new[] { 1f, 0f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.3f, -0.2f, -0.3f, 0.25f },
            ["Sports_Female_02"] = new[] { 1f, 0f, 0f, 0f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.4f, -0.2f, -0.15f, 0.25f },
            ["Sports_Male_04"] = new[] { 1f, 0f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.3f, -0.2f, -0.3f, 0.25f },
            ["cap_DM01s"] = new[] { 1f, -0.44f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0f, -0.2f, -0.3f, 0.25f },
            ["cap_Fire_Male_07n"] = new[] { 1f, 0f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.3f, -0.2f, -0.3f, 0.25f },
            ["cap_Military_Male_02n"] = new[] { 1f, 0f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.15f, -0.2f, -0.3f, 0.25f },
            ["cap_Military_Male_03n"] = new[] { 1f, -0.11f, 0.15f, 0.21f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, 0f, 0f, 0f, -0.2f, -0.39f, 0f },
            ["cap_Military_Male_05n"] = new[] { 1f, -0.5f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0f, -0.2f, -0.3f, 0.25f },
            ["cap_PM02m"] = new[] { 1f, 0f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.3f, -0.2f, -0.3f, 0.1f },
            ["cap_Pilot_Male_03n"] = new[] { 1f, -0.24f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0f, -0.2f, -0.3f, 0.25f },
            ["cap_Police_Male_01n"] = new[] { 0.9f, 0f, 0.17f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.3f, -0.2f, -0.3f, 0f },
            ["cap_Police_Male_03n"] = new[] { 0.7f, 0f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.3f, -0.2f, -0.3f, 0.25f },
            ["cap_Police_Male_04n"] = new[] { 1f, 0f, 0.14f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, 0f, 0.3f, -0.2f, -0.3f, 0f },
            ["cap_Police_Male_05n"] = new[] { 1f, 0f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.3f, -0.2f, -0.3f, 0.25f },
            ["cap_Security_Male_01n"] = new[] { 0.8f, 0f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.3f, -0.2f, -0.3f, 0.25f },
            ["rel_FA06k"] = new[] { 1f, 0f, 0f, 0f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.4f, -0.2f, -0.15f, 0.1f },
            ["rel_FA10k"] = new[] { 1f, 0f, 0f, 0f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.4f, -0.2f, -0.15f, 0.25f },
            ["rel_MA15s"] = new[] { 1f, 0f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.15f, -0.2f, -0.3f, 0.25f },
            ["rel_MA19k"] = new[] { 1f, 0f, 0.12f, 0.2f, 0.35f, 0.3f, -0.3f, -0.15f, -0.25f, 0.25f, -0.15f, -0.15f, 0.3f, -0.2f, -0.3f, 0f },
        };
    }
}
