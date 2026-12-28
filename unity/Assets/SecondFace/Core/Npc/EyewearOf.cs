using System.Collections.Generic;

namespace SecondFace.Core.Npc
{
    /// <summary>
    /// Who of the cast wears glasses or goggles, as they are written (V154): two women's wire glasses, and two women's goggles pushed up on the brow (a face is never
    /// hidden). Each pair is made for the head of the body that stands for them (<see cref="RbCastData"/>; tools/unity/people/eyewear.py), and Game <c>Eyewear</c>
    /// hangs it there. A third woman's glasses are part of her body as it comes.
    /// And one man's dust mask of leather and tin, pulled down at his throat.
    /// </summary>
    public static class EyewearOf
    {
        public const string Glasses = "glasses", Goggles = "goggles", Mask = "mask";

        public static readonly IReadOnlyDictionary<string, string> All = new Dictionary<string, string>
        {
            ["npc_nb_03"] = Glasses,
            ["npc_kn_factor"] = Glasses,
            ["npc_rd_03"] = Goggles,
            ["npc_hs_01"] = Goggles,
            ["npc_kn_stranger"] = Mask,
        };
    }
}
