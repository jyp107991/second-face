using System.Collections.Generic;

namespace SecondFace.Core.Combat
{
    /// <summary>
    /// The fight's colours, where a colour carries the meaning (P13, accessibility): the marks on the ground, the health bars,
    /// the numbers and the reasons. Two sets: the usual one, and one told apart by eyes that confuse red with green or blue
    /// with yellow (<see cref="Clear"/>; the settings' "Clearer fight colours"), chosen by the distance between each pair that must
    /// not be mistaken, as those eyes see it (<c>FightColoursTests</c> holds it there). The theme's <c>.sf-clear</c> rules
    /// carry the same values for the pages (the same test compares them). RGB as 0xRRGGBB.
    /// </summary>
    public sealed class FightColours
    {
        /// <summary>The ground: the area to walk and act in, its edge and path; the same for a dash; out of reach; a shot
        /// drawn and a held shot's cone; the first hazard on the way.</summary>
        public int Act, ActFill, ActPath, Dash, DashFill, DashPath, Far, Shot, Watch, WatchFill, Hazard;
        /// <summary>The bars: one's own, run low, nearly gone; the other side's, nearly gone.</summary>
        public int Own, OwnLow, OwnCritical, Foe, FoeCritical;
        /// <summary>The marks over a head: in cover, open to the flank, watched. The numbers: a hit, a critical, healed. The odds'
        /// reasons: for and against.</summary>
        public int Cover, Flank, Eye, Hit, Crit, Heal, Plus, Minus;

        public static readonly FightColours Usual = new()
        {
            Act = 0xB2E4FF, ActFill = 0x78C4FF, ActPath = 0xD6EEFF, Dash = 0xFFBA4E, DashFill = 0xFFBE56, DashPath = 0xFFC860,
            Far = 0xEC5C46, Shot = 0xF04A34, Watch = 0xEC543C, WatchFill = 0xE64634, Hazard = 0xFF8C28,
            Own = 0x7E9A6F, OwnLow = 0xD49A3A, OwnCritical = 0xC4553A, Foe = 0xB5523A, FoeCritical = 0x7A2A1C,
            Cover = 0x8EC9F0, Flank = 0xF2C14E, Eye = 0xF08A6E, Hit = 0xFFE2D0, Crit = 0xFFB13B, Heal = 0xA8E09A, Plus = 0xA8E09A, Minus = 0xF08A6E,
        };

        public static readonly FightColours Clear = new()
        {
            Act = 0x96D6FF, ActFill = 0x4FB2FF, ActPath = 0xD6EEFF, Dash = 0xFFDE46, DashFill = 0xFFDE46, DashPath = 0xFFE874,
            Far = 0xD62878, Shot = 0xD62878, Watch = 0xD62878, WatchFill = 0xD62878, Hazard = 0xD62878,
            Own = 0x6FB4E8, OwnLow = 0xF2E6A0, OwnCritical = 0xC2185B, Foe = 0xD6452A, FoeCritical = 0x6E1710,
            Cover = 0x8EC9F0, Flank = 0xFFD94A, Eye = 0xE0337F, Hit = 0xFFFFFF, Crit = 0xFFC21A, Heal = 0x58B4FF, Plus = 0x7CC4FF, Minus = 0xFF9A3D,
        };

        public static FightColours Of(bool clear) => clear ? Clear : Usual;

        /// <summary>The pairs a player must never mistake for each other: they show side by side and mean different things.</summary>
        public IEnumerable<(string What, int A, int B)> Pairs()
        {
            yield return ("walk and act / dash", Act, Dash);
            yield return ("walk and act / out of reach", Act, Far);
            yield return ("dash / out of reach", Dash, Far);
            yield return ("dash / hazard", Dash, Hazard);
            yield return ("own bar / foe's bar", Own, Foe);
            yield return ("own bar / run low", Own, OwnLow);
            yield return ("own bar / nearly gone", Own, OwnCritical);
            yield return ("run low / nearly gone", OwnLow, OwnCritical);
            yield return ("foe's bar / nearly gone", Foe, FoeCritical);
            yield return ("in cover / flanked", Cover, Flank);
            yield return ("in cover / watched", Cover, Eye);
            yield return ("flanked / watched", Flank, Eye);
            yield return ("hit / healed", Hit, Heal);
            yield return ("critical / healed", Crit, Heal);
            yield return ("hit / critical", Hit, Crit);
            yield return ("reason for / against", Plus, Minus);
        }
    }
}
