using System.Collections.Generic;
using System.Linq;

namespace SecondFace.Core.Npc
{
    /// <summary>
    /// The clothes somebody is written in, where the words say so (V154): a talk opens on "a sergeant in grey" and he stood there in teal. First what a group is
    /// known by, on everyone of it (the Choir's grey scarf, the red one of the guild's guards, the wardens' grey, the Concern's cleaner one), then the few of the cast
    /// whose own first lines give them a colour or a garment. Everything not written stays as it was drawn from their trade's palette (<see cref="RbPeople.DyesFor"/>).
    /// </summary>
    public static class RbWritten
    {
        /// <summary>What is said of somebody's clothes: a dye for a piece (below 0: nothing said), a layer they have on, one they have not.</summary>
        private sealed class Dress
        {
            public int Top = -1, Legs = -1, Accent = -1, Shell = -1;
            public string[] With = { }, Without = { };
        }

        private static readonly int[] ChoirGrey = { 0x7c8083, 0x6e7276, 0x8a8d90 }, GuildRed = { 0x8e2b26, 0x7d2a26, 0x9a3a2c }, GuildGreen = { 0x3f6b4a, 0x1f5b4a, 0x46604a },
            PrecinctGrey = { 0x8a8f94, 0x7d8388, 0x969ba0 }, PrecinctOver = { 0x50565d, 0x575d64, 0x454b51 }, ConcernGrey = { 0x9a9da1, 0xa6a9ad, 0x8f9297 };

        private static readonly int[] GuildCloth = { 0x6b6252, 0x5f5a48, 0x70614a }, GuildLegs = { 0x4a4238, 0x3d3a34, 0x53483a }, ConcernScarf = { 0x5c6066, 0x666a70, 0x54585e };
        private static readonly int[] TownCoat = { 0x33383f, 0x453a34, 0x3a4038, 0x4a4447 }, TownScarf = { 0x6d5a4a, 0x55606a, 0x6a4a48, 0x5d6250 }, GiltScarf = { 0xb08a3c, 0xa37c34, 0xbd9646 };
        private static readonly string[] Clerk = { "boots", "gaiter", "bomber" };
        /// <summary>A machine of the Precinct's: its plating is drawn on it (Game/Play/MachineShell.cs), and it wears no clothes over that.</summary>
        private static bool Unit(string id) => id is "npc_ar_01" or "npc_md_nine" or "npc_nw_04" or "npc_ar_voice";
        private static readonly string[] Factor = { "boots", "gaiter", "bomber", "belt" }, Greys = { "boots", "gaiter", "vest", "straps", "belt", "shins" };

        /// <summary>One of the company's guards by their number in the cast (npc_hs_g3, npc_dk_c1): their trade is the company's, as its clerks' is.</summary>
        private static bool Posted(string id)
        {
            if (id == null) return false;
            var n = id.Substring(id.LastIndexOf('_') + 1);
            return n.Length > 1 && n[0] is 'g' or 'c' && char.IsDigit(n[n.Length - 1]);
        }

        private static readonly Dictionary<string, Dress> People = new()
        {
            ["npc_w_wheel"] = new Dress { Shell = 0x6b665c, With = new[] { "bomber" }, Without = new[] { "cape" } },
            ["npc_lr_09"] = new Dress { Shell = 0x7a2f3a, With = new[] { "bomber" } },
            ["npc_bw_10"] = new Dress { Shell = 0x8d8577 },
            ["npc_dr_04"] = new Dress { Shell = 0x2b3440 },
            ["npc_st_09"] = new Dress { Shell = 0xa39a88 },
            ["npc_bw_04"] = new Dress { Accent = 0x7d8084, With = new[] { "gaiter" } },
            ["npc_cr_01"] = new Dress { Top = 0x9a9da3, Legs = 0x6e7278 },
            ["npc_cr_09"] = new Dress { Top = 0xe2dfd5, Shell = 0xcfcabd },
            ["npc_ar_04"] = new Dress { Top = 0x868b90 },
            ["npc_hs_04"] = new Dress { Legs = 0x3c3e43 },
            ["npc_hs_05"] = new Dress { Legs = 0x4c4f54, Shell = 0x5e5a52, With = new[] { "bomber" } },
            ["npc_hs_07"] = new Dress { Top = 0xe6e4dd, Shell = 0xd6d3ca },
            ["npc_hs_16"] = new Dress { With = new[] { "wraps" } },
            ["npc_sq_10"] = new Dress { Top = 0x978f84, Legs = 0x4a4640, Shell = 0x8a857c, With = new[] { "bomber" } },
            ["npc_hc_02"] = new Dress { Top = 0x85888d, Legs = 0x5b5e63 },
            ["npc_hc_10"] = new Dress { Top = 0x7a7e84, Legs = 0x2e3034 },
            ["npc_hc_11"] = new Dress { Shell = 0xefeeea },
            ["npc_hc_17"] = new Dress { Top = 0xf0f0ee, Legs = 0xdcdcda },
            ["npc_hc_18"] = new Dress { Top = 0x6a6d73, Legs = 0x2a2a30 },
            ["npc_hc_20"] = new Dress { Top = 0xe0ddd3, Without = new[] { "vest", "belt" } },
            ["npc_rc_11"] = new Dress { Top = 0xb06a3a, Shell = 0x5a5348 },
            ["npc_rc_w1"] = new Dress { Top = 0xb56e3c },
            ["npc_rc_w2"] = new Dress { Top = 0xa8663a },
            ["npc_rr_17"] = new Dress { Top = 0xa6a9ad, Shell = 0x85888d, With = new[] { "bomber", "boots" } },
            ["npc_dk_05"] = new Dress { Legs = 0x3f4247, Shell = 0xb6b8ba, With = new[] { "bomber" } },
            ["npc_an_07"] = new Dress { Shell = 0xb0b0aa, With = new[] { "bomber" } },
            ["npc_nw_03"] = new Dress { Accent = 0x4e5459, With = new[] { "boots", "gaiter" } },
            ["npc_rr_19"] = new Dress { Top = 0x28282c, Legs = 0x2f2f34, Accent = 0x1f1f23, Shell = 0x37383d },
            ["npc_tm_05"] = new Dress { Top = 0x777b80, Shell = 0xd9d6cc, With = new[] { "bomber" }, Without = new[] { "cape" } },
            ["npc_tm_w2"] = new Dress { Top = 0x7f8388, Shell = 0x66645b },
            ["npc_a3_02"] = new Dress { Shell = 0x5f7898, With = new[] { "bomber" }, Without = new[] { "vest" } },
            ["npc_a3_31"] = new Dress { Top = 0xb4afa2 },
            // (introduced in a coat, a jacket or an oilskin, and drawn in a cape or in shirtsleeves; found on the story's pictures, 2026-12-28)
            ["npc_ds_04"] = new Dress { Shell = 0x2f5a47, With = new[] { "bomber" }, Without = new[] { "cape" } },
            ["npc_hs_11"] = new Dress { Shell = 0x46604a, With = new[] { "bomber" }, Without = new[] { "cape" } },
            ["npc_of_11"] = new Dress { Shell = 0x3f6b4a, With = new[] { "bomber" }, Without = new[] { "cape" } },
            ["npc_rc_04"] = new Dress { Shell = 0x1f5b4a, With = new[] { "bomber" }, Without = new[] { "cape" } },
            ["npc_nb_03"] = new Dress { Shell = 0x5f4752, With = new[] { "bomber" }, Without = new[] { "cape" } },
            ["npc_nw_01"] = new Dress { Shell = 0x3b4740, With = new[] { "bomber" }, Without = new[] { "cape" } },
            ["npc_nw_05"] = new Dress { Shell = 0x8f7a3e, With = new[] { "bomber" }, Without = new[] { "cape" } },
            ["npc_ar_07"] = new Dress { Shell = 0x6b5648, With = new[] { "bomber" }, Without = new[] { "cape" } },
            ["npc_cr_04"] = new Dress { Shell = 0x6e3350, With = new[] { "bomber" }, Without = new[] { "cape" } },
            ["npc_cr_11"] = new Dress { Shell = 0x43464b, With = new[] { "bomber" }, Without = new[] { "cape" } },
            ["npc_kn_linnet"] = new Dress { Shell = 0x7c8085, With = new[] { "bomber" }, Without = new[] { "cape" } },
            ["npc_kn_dace"] = new Dress { Shell = 0x5f6b4a, With = new[] { "bomber" }, Without = new[] { "cape" } },
            // The story's own people who stand in bodies of their own (RbPeople.Principals): what each has on is theirs alone, and all of it is said here. (Owner, 2026-12-29: "the important
            // characters you mention must have unique faces and designs".)
            // (a hooded leather jacket and webbing, taped at the wrists)
            ["npc_rd_03"] = new Dress { Top = 0x4a3226, Legs = 0x474b40, Accent = 0x7a3a2c, With = new[] { "boots", "straps", "belt", "wraps" }, Without = new[] { "cargo", "gaiter", "bomber", "vest", "cape", "shins" } },
            // (a mustard work waistcoat over a teal shirt, tools at the belt)
            ["npc_hs_01"] = new Dress { Top = 0x3c5a60, Legs = 0x3b3f47, Accent = 0xa07a3a, With = new[] { "boots", "belt", "cargo" }, Without = new[] { "gaiter", "bomber", "vest", "straps", "cape", "wraps", "shins" } },
            // (a red coat with a sand yoke, its collar up)
            ["npc_dr_02"] = new Dress { Top = 0x6e2f28, Legs = 0x2f3034, Accent = 0xb0a07c, With = new[] { "boots", "belt" }, Without = new[] { "cargo", "gaiter", "bomber", "vest", "straps", "cape", "wraps", "shins" } },
            // (a green hide jacket, a rust scarf, for the road)
            ["npc_wh_02"] = new Dress { Top = 0x3d4a3c, Legs = 0x4a3a2c, Accent = 0xa8652e, With = new[] { "boots", "gaiter", "wraps", "cargo" }, Without = new[] { "bomber", "vest", "straps", "cape", "belt", "shins" } },
            // (a brown field coat with a blue yoke)
            ["npc_tm_02"] = new Dress { Top = 0x6e5236, Legs = 0x3a3f3a, Accent = 0x4a5a66, With = new[] { "boots", "belt" }, Without = new[] { "cargo", "gaiter", "bomber", "vest", "straps", "cape", "wraps", "shins" } },
            // (a green waistcoat over ochre sleeves, guards on the shins)
            ["npc_rc_18"] = new Dress { Top = 0x8a6a34, Legs = 0x433a32, Accent = 0x46574a, With = new[] { "boots", "belt", "shins" }, Without = new[] { "cargo", "gaiter", "bomber", "vest", "straps", "cape", "wraps" } },
            // (a dark cloth jacket and nothing over it)
            ["npc_md_01"] = new Dress { Top = 0x2c2f36, Legs = 0x26262a, Accent = 0x5a2030, With = new[] { "boots" }, Without = new[] { "cargo", "gaiter", "bomber", "vest", "straps", "cape", "belt", "wraps", "shins" } },
        };

        /// <summary>Whether somebody is written in a coat, a jacket or a smock: a colour for the outer garment of their own.</summary>
        public static bool Coated(string id) => id != null && People.TryGetValue(id, out var w) && w.Shell >= 0;

        /// <summary>Who has an entry of their own.</summary>
        public static IEnumerable<string> Named => People.Keys;

        /// <summary>Puts on somebody what is written of them; the draw from their trade's palette is already in <paramref name="d"/>.</summary>
        public static void Put(ref RbDyes d, string id, string role, string faction)
        {
            int One(int[] of, string what) => of[(int)(Bodies.Seed(what + ":" + id) % of.Length)];
            switch (faction)
            {
                case "choir": Wear(ref d, With: "gaiter"); d.Accent = One(ChoirGrey, "scarf"); break;
                case "tollmen" when role == "guard": Wear(ref d, With: "gaiter"); d.Accent = One(GuildRed, "scarf"); break;
                case "tollmen" when role == "raider": d.Shell = One(GuildGreen, "coat"); break;
                // (the guild's factors and clerks keep a post on the road: its coat and its scarf over what an office left them, never a suit and a tie)
                case "tollmen" when role is "corp" or "gilded":
                    foreach (var l in Factor) Wear(ref d, With: l);
                    if (role == "corp") d.Top = One(GuildCloth, "jacket");
                    d.Legs = One(GuildLegs, "legs"); d.Accent = One(GuildRed, "scarf"); d.Shell = One(GuildGreen, "coat"); break;
                // (the Precinct's clerks and ushers wear its grey as a coat with a scarf in it, over what an office left them; its machines wear nothing)
                case "wardens" when role is "guard" or "corp":
                    d.Top = One(PrecinctGrey, "coat"); d.Shell = One(PrecinctOver, "over");
                    if (role == "corp" && !Unit(id)) { foreach (var l in Clerk) Wear(ref d, With: l); d.Accent = One(ConcernScarf, "scarf"); }
                    break;
                // (the club's own lads: a dark coat, boots and its gold at the throat; they were in a waiter's shirt and tie)
                case "gilt" when role == "gilded": foreach (var l in Clerk) Wear(ref d, With: l); d.Accent = One(GiltScarf, "scarf"); d.Shell = One(TownCoat, "coat"); break;
                // (whoever keeps accounts or a trade in the city's streets for no house: written in a good coat, never a bare suit)
                case null or "" when role == "corp" && id.StartsWith("npc_", System.StringComparison.Ordinal) && !Unit(id): foreach (var l in Clerk) Wear(ref d, With: l); d.Accent = One(TownScarf, "scarf"); d.Shell = One(TownCoat, "coat"); break;
                case "concern" when role is "guard" or "corp":
                    d.Top = One(ConcernGrey, "coat"); d.Shell = One(PrecinctOver, "over");
                    // (the greys carry guns: a guard's kit over the grey, clean as it is; the Concern's people off the hill have boots and a scarf for the road)
                    if (role == "corp" && Posted(id)) { foreach (var l in Greys) Wear(ref d, With: l); d.Accent = One(ConcernScarf, "scarf"); }
                    else if (role == "corp" && !id.StartsWith("npc_hc_")) { Wear(ref d, With: "boots"); Wear(ref d, With: "gaiter"); d.Accent = One(ConcernScarf, "scarf"); }
                    break;
            }
            if (id == null || !People.TryGetValue(id, out var w)) return;
            foreach (var l in w.With) Wear(ref d, With: l);
            foreach (var l in w.Without) Wear(ref d, Without: l);
            if (w.Top >= 0) d.Top = w.Top;
            if (w.Legs >= 0) d.Legs = w.Legs;
            if (w.Accent >= 0) d.Accent = w.Accent;
            if (w.Shell >= 0) d.Shell = w.Shell;
        }

        /// <summary>A layer put on or taken off, the rest as they were, in the order they are worn.</summary>
        private static void Wear(ref RbDyes d, string With = null, string Without = null)
        {
            var on = d.Layers ?? new string[0];
            d.Layers = RbLayers.All.Where(l => (l == With || on.Contains(l)) && l != Without).ToArray();
        }
    }
}
