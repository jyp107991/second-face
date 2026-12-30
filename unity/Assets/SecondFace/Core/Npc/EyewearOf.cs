using System.Collections.Generic;

namespace SecondFace.Core.Npc
{
    /// <summary>
    /// Who of the cast wears glasses or goggles, as they are written (V154): two women's wire glasses, and two women's goggles, one's pushed up on the brow and the
    /// other's pulled down to her throat (a face is never hidden; with both on the brow they were taken for twins). Each pair is made for the head of the body that stands for them (<see cref="RbCastData"/>; tools/unity/people/eyewear.py), and Game <c>Eyewear</c>
    /// hangs it there. A third woman's glasses are part of her body as it comes.
    /// And one man's dust mask of leather and tin, pulled down at his throat.
    /// </summary>
    public static class EyewearOf
    {
        public const string Glasses = "glasses", Goggles = "goggles", Mask = "mask", Hung = "goggles_hung";

        /// <summary>Whether it is worn at the throat and not on the head.</summary>
        public static bool AtThroat(string kind) => kind == Mask || kind == Hung;

        public static readonly IReadOnlyDictionary<string, string> All = new Dictionary<string, string>
        {
            ["npc_nb_03"] = Glasses,
            ["npc_kn_factor"] = Glasses,
            ["npc_rd_03"] = Hung,
            ["npc_hs_01"] = Goggles,
            ["npc_kn_stranger"] = Mask,
        };

        /// <summary>What was theirs until the player was given it, by the flag that says so.</summary>
        private static readonly IReadOnlyDictionary<string, string> Until = new Dictionary<string, string> { ["npc_kn_stranger"] = "c9_pack_given" };

        /// <summary>Whether they still have it.</summary>
        public static bool Has(string npc, State.GameState g) => npc != null && All.ContainsKey(npc) && !(g != null && Until.TryGetValue(npc, out var flag) && g.Flags.ContainsKey(flag));
    }
}
