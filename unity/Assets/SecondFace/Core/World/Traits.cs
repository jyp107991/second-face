using System;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.State;
using SecondFace.Core.Stats;

namespace SecondFace.Core.World
{
    /// <summary>What is true of some people only at some hours or in some places: a night owl's day and night, a cistern-pale's
    /// lamps and open sky. Kept on the sheet as an effect of the trait's own name, so that everything a sheet is asked for (a check,
    /// a shot, the character page) has it, and changed as the hour or the roof does (<see cref="Elapsed.Step"/>).</summary>
    public static class Traits
    {
        /// <summary>From half past eight in the evening to half past five in the morning, when it is dark out (as in a fight).</summary>
        public static bool Night(double minutes) { var h = Clock.HourOf(minutes); return h < 5.5 || h >= 20.5; }

        /// <summary>The player and those who travel with them.</summary>
        public static IEnumerable<CharacterSheet> Together(GameState g)
        {
            yield return g.Pc.Sheet;
            foreach (var id in g.World.Party)
                if (g.Companions != null && g.Companions.TryGetValue(id, out var c) && c?.Sheet != null) yield return c.Sheet;
        }

        /// <summary>Whether it makes any difference to anybody here to be under a roof.</summary>
        public static bool MindRoofs(GameState g) => Together(g).Any(s => Sheet.HasFlag(s, "cistern_pale"));

        /// <summary>Puts a sheet's effects of the hour and the roof to what they are now.</summary>
        public static void Keep(CharacterSheet s, bool night, bool indoors)
        {
            Now(s, "night_owl", ("attr:senses", night ? 1 : -1), ("attr:wits", night ? 1 : -1));
            // (their better aim under a roof is the fight's: CombatRules.Breakdown)
            Now(s, "cistern_pale", ("attr:senses", indoors ? 1 : night ? 0 : -1), ("attr:reflex", indoors || night ? 0 : -1));
        }

        private static void Now(CharacterSheet s, string trait, params (string Target, int Add)[] what)
        {
            var id = "trait:" + trait;
            var on = s.Effects.Find(e => e.Id == id);
            var mods = Sheet.HasFlag(s, trait) ? what.Where(w => w.Add != 0).ToList() : new List<(string Target, int Add)>();
            if (on == null ? mods.Count == 0 : on.Mods.Count == mods.Count && on.Mods.Zip(mods, (a, b) => a.Target == b.Target && a.Add == b.Add).All(x => x)) return;
            if (on != null) s.Effects.Remove(on);
            if (mods.Count > 0) s.Effects.Add(new ActiveEffect { Id = id, Name = Registry.Traits.TryGetValue(trait, out var t) ? t.Name : trait, Mods = mods.Select(m => new Modifier(m.Target, m.Add)).ToList() });
        }

        // ---- how quickly they are liked

        /// <summary>What the coldness that keeps companions at a distance leaves of a gain, and what an open face adds to one.</summary>
        public const double Cold = 0.6, Open = 1.25;

        /// <summary>A gain in trust, affection or approval as the player's nature has it: companions warm more slowly to a cold heart,
        /// everybody more quickly to a soft touch, and to a charmer (their trust and affection). What is lost is lost as anybody's.</summary>
        public static double Warmth(GameState g, string npc, double by, bool approval = false)
        {
            if (by <= 0) return by;
            var s = g.Pc.Sheet;
            if (!approval && Sheet.HasFlag(s, "charm")) by *= 1.5;
            if (Sheet.HasFlag(s, "fast_affection")) by *= Open;
            if ((approval || (npc != null && g.Companions != null && g.Companions.ContainsKey(npc))) && Sheet.HasFlag(s, "slow_affection")) by *= Cold;
            return by;
        }

        // ---- what they eat

        /// <summary>The meals a rest wants: one from six hours; for one who needs twice as much, one from three and two from six.</summary>
        public static int Meals(CharacterSheet s, int hours) => Sheet.HasFlag(s, "hungry") ? Math.Min(2, hours / 3) : hours >= 6 ? 1 : 0;
    }
}
