using System;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.State;
using SecondFace.Core.Stats;

namespace SecondFace.Core.Npc
{
    /// <summary>
    /// The people who travel with the player keep pace with them (P12): whoever joined at level 2 is no use beside someone of
    /// 24, and being left behind is not a choice the player made. They come up to the player's level by themselves, each by
    /// what they are (<see cref="GrowthDef"/>, content): the same points and perks a level gives the player, put where their
    /// own hands go. Whoever is waiting somewhere catches up when they are back on the road.
    /// </summary>
    public static class Growth
    {
        /// <summary>Brings everyone travelling up to the player's level. True when anyone grew.</summary>
        public static bool KeepPace(GameState g)
        {
            var grew = false;
            foreach (var id in g.World.Party)
            {
                if (!Registry.Npcs.TryGetValue(id, out var def) || def.Grows == null) continue;
                grew |= To(Party.Save(g, id).Sheet, def, g.Pc.Sheet.Level);
            }
            return grew;
        }

        /// <summary>Brings a companion's sheet up to a level (never down), and gives them the perks their level owes them.</summary>
        public static bool To(CharacterSheet s, NpcDef def, int level)
        {
            if (s == null || def?.Grows == null) return false;
            level = Math.Min(level, Rules.LevelCap);
            var before = (s.Level, Taken(s));
            while (s.Level < level)
            {
                var hp = Sheet.Derived(s).MaxHp;
                s.Level++;
                s.Xp = Math.Max(s.Xp, Rules.XpForLevel(s.Level));
                Spend(s, def, Sheet.Derived(s).SkillPointsPerLevel);
                Choose(s, def);
                s.Hp += s.Hp > 0 ? Sheet.Derived(s).MaxHp - hp : 0;
            }
            var full = Sheet.Derived(s).MaxHp;
            Choose(s, def);
            if (s.Hp > 0) s.Hp += Math.Max(0, Sheet.Derived(s).MaxHp - full);   // (a perk owed that toughens them)
            return before != (s.Level, Taken(s));
        }

        /// <summary>A level's points, one at a time to whichever of their skills is furthest behind its share; none past what a
        /// skill can hold.</summary>
        private static void Spend(CharacterSheet s, NpcDef def, int points)
        {
            int Put(string k) => (s.SkillBought.TryGetValue(k, out var b) ? b : 0) - (def.Skills != null && def.Skills.TryGetValue(k, out var from) ? from : 0);
            for (; points > 0; points--)
            {
                string best = null; var least = double.MaxValue;
                foreach (var kv in def.Grows.Skills)
                {
                    if (kv.Value <= 0 || Sheet.Skill(s, kv.Key) >= Rules.SkillMax) continue;
                    var share = Put(kv.Key) / (double)kv.Value;
                    if (share < least) { least = share; best = kv.Key; }
                }
                if (best == null) return;
                s.SkillBought[best] = (s.SkillBought.TryGetValue(best, out var now) ? now : 0) + Sheet.RaiseCost(s, best).gain;
            }
        }

        private static int Taken(CharacterSheet s) => s.Perks.Values.Sum();

        /// <summary>The perks their level owes them, each the first in their order that is within reach.</summary>
        private static void Choose(CharacterSheet s, NpcDef def)
        {
            while (Taken(s) < s.Level / Rules.PerkEvery)
            {
                var next = def.Grows.Perks.FirstOrDefault(p => Sheet.PerkAvailable(s, p));
                if (next == null) return;
                s.Perks[next] = s.PerkRank(next) + 1;
            }
        }
    }
}
