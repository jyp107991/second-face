using System;
using System.Collections.Generic;

namespace SecondFace.Core.Stats
{
    /// <summary>One bionic ability (an implant's <c>abilities</c> name it): the verb it gives, what a use costs, how far it reaches.
    /// The one table the rules, the AI, the buttons and the screens read, so that no text promises what the rules do not do.</summary>
    public sealed class Bionic
    {
        /// <summary>The ability as the catalogue names it.</summary>
        public string Ability;
        /// <summary>The verb's id (its strings are <c>bionic.&lt;id&gt;</c>, its icon the same).</summary>
        public string Id;
        /// <summary>self (used on oneself), foe (on an enemy), ground (at a place), passive (always at work), talk (an answer in a
        /// conversation).</summary>
        public string Kind;
        /// <summary>The AP a use takes and the Drift it adds (in a conversation or at a door too: the content's <c>drift</c> effect says the same).</summary>
        public int Ap, Drift;
        /// <summary>What each further use in the same fight adds to that Drift.</summary>
        public int Step;
        /// <summary>How far it reaches (m; 0 where it does not matter).</summary>
        public double Range;
        /// <summary>Once in a turn.</summary>
        public bool OnceATurn;
        /// <summary>In the organs: it goes on by itself when an episode or a link has cut the rest out.</summary>
        public bool Organ;
        public bool Active => Kind == "self" || Kind == "foe" || Kind == "ground";
    }

    /// <summary>What the implants' abilities are (DESIGN_UNITY §5.2; COMBAT.md C8): rare, strong, and paid for in Drift.</summary>
    public static class Bionics
    {
        public const string Overclock = "chrome_reflex_burst", Dash = "chrome_spring_legs", Scan = "chrome_heat_vision", Read = "chrome_weakpoint_optics",
            Link = "chrome_grid_link", Break = "chrome_breaker_arm", Bearer = "chrome_heavy_bearer", Lungs = "chrome_filter_lungs", Heart = "chrome_backup_heart",
            Faces = "chrome_face_recall", Voice = "chrome_mimic_voice";

        public static readonly IReadOnlyList<Bionic> All = new[]
        {
            new Bionic { Ability = Overclock, Id = "overclock", Kind = "self", Ap = 0, Drift = 6, OnceATurn = true },
            new Bionic { Ability = Dash, Id = "dash", Kind = "ground", Ap = 2, Drift = 4, Range = 9, OnceATurn = true },
            new Bionic { Ability = Scan, Id = "scan", Kind = "self", Ap = 2, Drift = 4, Range = 20 },
            new Bionic { Ability = Read, Id = "read", Kind = "foe", Ap = 1, Drift = 3 },
            new Bionic { Ability = Link, Id = "link", Kind = "foe", Ap = 3, Drift = 5, Range = 15 },
            new Bionic { Ability = Break, Id = "break", Kind = "foe", Ap = 4, Drift = 4 },
            new Bionic { Ability = Bearer, Id = "bearer", Kind = "passive" },
            new Bionic { Ability = Lungs, Id = "lungs", Kind = "passive", Organ = true },
            new Bionic { Ability = Heart, Id = "heart", Kind = "passive", Drift = 10, Organ = true },
            new Bionic { Ability = Faces, Id = "faces", Kind = "talk" },
            new Bionic { Ability = Voice, Id = "voice", Kind = "talk", Drift = 3 },
        };

        /// <summary>By the ability's name or the verb's id; null for neither.</summary>
        public static Bionic Of(string id)
        {
            foreach (var b in All) if (b.Ability == id || b.Id == id) return b;
            return null;
        }

        /// <summary>What a body with this Drift and its implants risks at the start of each turn of a fight (0 below 75).</summary>
        public static double Risk(CharacterSheet s) => Any(s) ? Chrome.EpisodeChance(s.Drift ?? 0) : 0;

        /// <summary>Whether there is a working piece in them at all (what an episode needs).</summary>
        public static bool Any(CharacterSheet s)
        {
            if (s?.Chrome == null || s.Chrome.Count == 0) return false;
            foreach (var c in s.Chrome.Values) if (c != null && c.Condition >= Chrome.Working) return true;
            return false;
        }

        /// <summary>A working piece that reports to its maker over the air, and can be reached the same way.</summary>
        public static bool Networked(CharacterSheet s)
        {
            if (s?.Chrome == null || s.Chrome.Count == 0) return false;
            foreach (var c in Chrome.Installed(s)) if (c.Def.Networked == true && c.Piece.Condition >= Chrome.Working) return true;
            return false;
        }

        /// <summary>Puts Drift on a body (off it, with a minus), within 0 to 100.</summary>
        public static double Strain(CharacterSheet s, double by)
        {
            s.Drift = Num.Clamp(Num.Round(((s.Drift ?? 0) + by) * 10) / 10, 0, 100);
            return s.Drift.Value;
        }
    }
}
