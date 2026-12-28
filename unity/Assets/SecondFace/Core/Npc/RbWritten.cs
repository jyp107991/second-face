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

        private static readonly Dictionary<string, Dress> People = new()
        {
            ["npc_w_wheel"] = new Dress { Shell = 0x6b665c, With = new[] { "bomber" }, Without = new[] { "cape" } },
            ["npc_bw_04"] = new Dress { Accent = 0x7d8084, With = new[] { "gaiter" } },
            ["npc_cr_01"] = new Dress { Top = 0x9a9da3, Legs = 0x6e7278 },
            ["npc_cr_09"] = new Dress { Top = 0xe2dfd5, Shell = 0xcfcabd },
            ["npc_ar_04"] = new Dress { Top = 0x868b90 },
            ["npc_hs_04"] = new Dress { Legs = 0x3c3e43 },
            ["npc_hs_07"] = new Dress { Top = 0xe6e4dd, Shell = 0xd6d3ca },
            ["npc_hs_16"] = new Dress { With = new[] { "wraps" } },
            ["npc_sq_10"] = new Dress { Top = 0x978f84, Legs = 0x4a4640 },
            ["npc_hc_02"] = new Dress { Top = 0x85888d, Legs = 0x5b5e63 },
            ["npc_hc_10"] = new Dress { Top = 0x7a7e84, Legs = 0x2e3034 },
            ["npc_hc_11"] = new Dress { Shell = 0xefeeea },
            ["npc_hc_17"] = new Dress { Top = 0xf0f0ee, Legs = 0xdcdcda },
            ["npc_hc_18"] = new Dress { Top = 0x6a6d73, Legs = 0x2a2a30 },
            ["npc_hc_20"] = new Dress { Top = 0xe0ddd3, Without = new[] { "vest", "belt" } },
            ["npc_rc_11"] = new Dress { Top = 0xb06a3a, Shell = 0x5a5348 },
            ["npc_rc_w1"] = new Dress { Top = 0xb56e3c },
            ["npc_rc_w2"] = new Dress { Top = 0xa8663a },
            ["npc_rr_17"] = new Dress { Top = 0x8f9297 },
            ["npc_rr_19"] = new Dress { Top = 0x28282c, Legs = 0x2f2f34, Accent = 0x1f1f23, Shell = 0x37383d },
            ["npc_tm_05"] = new Dress { Top = 0x777b80, Shell = 0xd9d6cc, With = new[] { "bomber" }, Without = new[] { "cape" } },
            ["npc_tm_w2"] = new Dress { Top = 0x7f8388, Shell = 0x66645b },
            ["npc_a3_02"] = new Dress { Shell = 0x5f7898, With = new[] { "bomber" }, Without = new[] { "vest" } },
            ["npc_a3_31"] = new Dress { Top = 0xb4afa2 },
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
                case "wardens" when role is "guard" or "corp": d.Top = One(PrecinctGrey, "coat"); d.Shell = One(PrecinctOver, "over"); break;
                case "concern" when role is "guard" or "corp": d.Top = One(ConcernGrey, "coat"); d.Shell = One(PrecinctOver, "over"); break;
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
