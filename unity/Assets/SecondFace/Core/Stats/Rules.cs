using System;
using System.Collections.Generic;

namespace SecondFace.Core.Stats
{
    /// <summary>The rules' constants and tables (port of stats/rules.ts). Attributes and skills are string ids.</summary>
    public static class Rules
    {
        public static readonly string[] Attributes = { "brawn", "senses", "grit", "presence", "wits", "reflex", "fortune" };

        public sealed class AttributeInfo { public string Name; public string Short; public string Desc; }
        public static readonly Dictionary<string, AttributeInfo> AttributeInfos = new()
        {
            ["brawn"] = new AttributeInfo { Name = "Strength", Short = "STR", Desc = "Physical power. Affects carry weight, melee damage, heavy weapons and HP." },
            ["senses"] = new AttributeInfo { Name = "Perception", Short = "PER", Desc = "Awareness. Affects weapon range and spotting traps, hidden objects and details." },
            ["grit"] = new AttributeInfo { Name = "Constitution", Short = "CON", Desc = "Toughness. Affects HP, healing, and radiation and poison resistance." },
            ["presence"] = new AttributeInfo { Name = "Charisma", Short = "CHA", Desc = "Force of personality. Affects reactions, prices and companions." },
            ["wits"] = new AttributeInfo { Name = "Intelligence", Short = "INT", Desc = "Reasoning and memory. Affects skill points, Science and Medicine." },
            ["reflex"] = new AttributeInfo { Name = "Dexterity", Short = "DEX", Desc = "Speed and coordination. Affects AP, initiative, Firearms and Stealth." },
            ["fortune"] = new AttributeInfo { Name = "Luck", Short = "LCK", Desc = "Affects critical hits, random encounters, loot and gambling." },
        };

        public const int AttrMin = 1;
        public const int AttrMax = 10;
        /// <summary>Highest an attribute can be bought to at creation.</summary>
        public const int AttrCreationMax = 8;
        public const int AttrBase = 3;
        public const int AttrCreationPoints = 12;

        public static readonly string[] Skills =
        {
            "firearms", "arc", "melee", "explosives",
            "medicine", "mechanics", "science", "security", "stealth",
            "speech", "barter", "survival",
        };

        public sealed class SkillInfo { public string Name; public string Group; public string Desc; }
        public static readonly Dictionary<string, SkillInfo> SkillInfos = new()
        {
            ["firearms"] = new SkillInfo { Name = "Firearms", Group = "combat", Desc = "Pistols, rifles, shotguns and machine guns. Heavy guns also require Strength." },
            ["arc"] = new SkillInfo { Name = "Energy Weapons", Group = "combat", Desc = "Pre-Burn energy weapons." },
            ["melee"] = new SkillInfo { Name = "Melee", Group = "combat", Desc = "Blades, clubs, spears, fists and grapples." },
            ["explosives"] = new SkillInfo { Name = "Explosives", Group = "combat", Desc = "Grenades, thrown weapons, mines, launchers; disarming bombs." },
            ["medicine"] = new SkillInfo { Name = "Medicine", Group = "active", Desc = "Healing, surgery, chems, diagnosing the sick." },
            ["mechanics"] = new SkillInfo { Name = "Mechanics", Group = "active", Desc = "Repair, crafting, ammunition, machines and vehicles." },
            ["science"] = new SkillInfo { Name = "Science", Group = "active", Desc = "Terminals, electronics, chemistry, old-world records." },
            ["security"] = new SkillInfo { Name = "Security", Group = "active", Desc = "Locks, safes, alarms and traps." },
            ["stealth"] = new SkillInfo { Name = "Stealth", Group = "active", Desc = "Sneaking, picking pockets, planting items." },
            ["speech"] = new SkillInfo { Name = "Speech", Group = "social", Desc = "Persuade, deceive, intimidate, calm." },
            ["barter"] = new SkillInfo { Name = "Barter", Group = "social", Desc = "Prices, appraisal, deals and contracts." },
            ["survival"] = new SkillInfo { Name = "Survival", Group = "social", Desc = "Travel, tracking, food, camps, animals, reading the land." },
        };

        /// <summary>A skill's base from the attributes (the formulas of SKILL_INFO[k].base).</summary>
        public static int SkillBase(string skill, IReadOnlyDictionary<string, int> a)
        {
            switch (skill)
            {
                case "firearms": return 2 + 3 * a["reflex"] + a["senses"];
                case "arc": return 2 * a["reflex"] + 2 * a["wits"];
                case "melee": return 10 + 2 * a["brawn"] + 2 * a["reflex"];
                case "explosives": return 2 * a["reflex"] + a["wits"] + a["senses"];
                case "medicine": return 2 * (a["wits"] + a["senses"]);
                case "mechanics": return 3 * a["wits"] + a["reflex"];
                case "science": return 4 * a["wits"];
                case "security": return 2 * (a["reflex"] + a["senses"]);
                case "stealth": return 5 + 3 * a["reflex"];
                case "speech": return 4 * a["presence"] + a["wits"];
                case "barter": return 3 * a["presence"] + a["wits"];
                case "survival": return 2 * (a["grit"] + a["senses"]);
                default: throw new ArgumentException($"Unknown skill {skill}");
            }
        }

        public const int SkillMax = 100;
        public const int TagCount = 3;
        public const int TagBonus = 15;

        public static readonly Dictionary<string, int> CheckTiers = new() { ["novice"] = 25, ["adept"] = 50, ["expert"] = 75, ["master"] = 100 };

        public sealed class Mastery { public string Name; public string Desc; public string Flag; }
        /// <summary>Per skill: the verbs unlocked at 50 and at 100.</summary>
        public static readonly Dictionary<string, Mastery[]> Masteries = new()
        {
            ["firearms"] = new[] { new Mastery { Name = "Steady Hands", Desc = "Aimed shots cost no extra AP with pistols and rifles.", Flag = "m_firearms_aim" }, new Mastery { Name = "Deadeye", Desc = "Once per combat, take a shot that cannot miss.", Flag = "m_firearms_deadeye" } },
            ["arc"] = new[] { new Mastery { Name = "Overcharge", Desc = "Overcharge a cell for double damage. May break the weapon.", Flag = "m_arc_overcharge" }, new Mastery { Name = "Arc Chain", Desc = "Energy weapon hits chain to a second target in range.", Flag = "m_arc_chain" } },
            ["melee"] = new[] { new Mastery { Name = "Disarm", Desc = "Knock an enemy's weapon out of their hands.", Flag = "m_melee_disarm" }, new Mastery { Name = "Riposte", Desc = "When a melee attack misses you, make a free counterattack.", Flag = "m_melee_riposte" } },
            ["explosives"] = new[] { new Mastery { Name = "Sapper", Desc = "Craft charges and Firebottles at camp. Your explosives deal half damage to you and your companions.", Flag = "m_expl_sapper" }, new Mastery { Name = "Shaped Charge", Desc = "Your charges ignore cover and half of the target's armour. One charge opens any lock.", Flag = "m_expl_breach" } },
            ["medicine"] = new[] { new Mastery { Name = "Triage", Desc = "Stabilise downed allies and treat crippled limbs outside of camp.", Flag = "m_med_triage" }, new Mastery { Name = "Surgeon", Desc = "Install, repair and remove your own implants at camp, free of charge.", Flag = "m_med_surgeon" } },
            ["mechanics"] = new[] { new Mastery { Name = "Jury-Rig", Desc = "Repair gear with parts from unrelated items.", Flag = "m_mech_jury" }, new Mastery { Name = "Machinist", Desc = "Repair kits restore full condition, your gear degrades half as fast, and each weapon can be modified once at camp for +15% damage.", Flag = "m_mech_machinist" } },
            ["science"] = new[] { new Mastery { Name = "Backchannel", Desc = "Reveals hidden terminal entries. Pick locks with Science if it is higher than your Security.", Flag = "m_sci_backchannel" }, new Mastery { Name = "Override", Desc = "Use Science in place of Mechanics and Security checks. Your implants need no maintenance and add half as much Drift.", Flag = "m_sci_override" } },
            ["security"] = new[] { new Mastery { Name = "Salvager", Desc = "Picking a lock yields scrap and wire. Difficult locks also yield electronics.", Flag = "m_sec_salvage" }, new Mastery { Name = "Trapsmith", Desc = "When enemies start combat, two traps are already placed on the approaches to you.", Flag = "m_sec_rearm" } },
            ["stealth"] = new[] { new Mastery { Name = "Plant", Desc = "Plant a charge on an enemy who has not detected you. It explodes at the start of their turn.", Flag = "m_stealth_plant" }, new Mastery { Name = "Vanish", Desc = "Re-enter stealth when out of enemy sight. Once per combat, works even in plain sight.", Flag = "m_stealth_vanish" } },
            ["speech"] = new[] { new Mastery { Name = "Read the Room", Desc = "See how each person present will react before you speak.", Flag = "m_speech_read" }, new Mastery { Name = "Last Word", Desc = "Talk most enemies down before combat begins.", Flag = "m_speech_lastword" } },
            ["barter"] = new[] { new Mastery { Name = "Appraiser", Desc = "Shows the true value of items. Any trader will buy any item.", Flag = "m_barter_appraise" }, new Mastery { Name = "Contracts", Desc = "Jobs pay 25% more, and every job board has one extra job.", Flag = "m_barter_contracts" } },
            ["survival"] = new[] { new Mastery { Name = "Tracker", Desc = "Reveals hidden locations within a day's walk of a road. You always detect ambushes first.", Flag = "m_surv_tracker" }, new Mastery { Name = "Wasteborn", Desc = "Camps use no food or water, and your party heals while travelling as if resting.", Flag = "m_surv_wasteborn" } },
        };

        /// <summary>
        /// What the climb costs (§3.6): each level asks this much more than the last. Set from what the content pays,
        /// measured by playing the whole story (`npm run pacing`), so that people reach the levels the acts are made for.
        /// </summary>
        public const int XpStep = 130;

        /// <summary>Total XP needed to be level n.</summary>
        public static int XpForLevel(int n) => XpStep * n * (n - 1) / 2;

        /// <summary>What passing a check teaches, once per check: more for a harder one (a skill's difficulty, 0-100).</summary>
        public static int CheckXp(int difficulty) => 5 + Math.Max(0, difficulty) / 5;

        public const int LevelCap = 30;
        public const int PerkEvery = 2;
    }

    /// <summary>Derived statistics of a character (port of Derived).</summary>
    public sealed class Derived
    {
        public static readonly string[] Keys = { "maxHp", "ap", "carry", "initiative", "crit", "healRate", "dt", "dr", "radResist", "poisonResist", "sightRange", "companions", "skillPointsPerLevel" };

        public int MaxHp, Ap, Carry, Initiative, Crit, HealRate, Dt, Dr, RadResist, PoisonResist, SightRange, Companions, SkillPointsPerLevel;

        public int Get(string key)
        {
            switch (key)
            {
                case "maxHp": return MaxHp; case "ap": return Ap; case "carry": return Carry; case "initiative": return Initiative; case "crit": return Crit;
                case "healRate": return HealRate; case "dt": return Dt; case "dr": return Dr; case "radResist": return RadResist; case "poisonResist": return PoisonResist;
                case "sightRange": return SightRange; case "companions": return Companions; case "skillPointsPerLevel": return SkillPointsPerLevel;
                default: throw new ArgumentException(key);
            }
        }

        public void Set(string key, int v)
        {
            switch (key)
            {
                case "maxHp": MaxHp = v; break; case "ap": Ap = v; break; case "carry": Carry = v; break; case "initiative": Initiative = v; break; case "crit": Crit = v; break;
                case "healRate": HealRate = v; break; case "dt": Dt = v; break; case "dr": Dr = v; break; case "radResist": RadResist = v; break; case "poisonResist": PoisonResist = v; break;
                case "sightRange": SightRange = v; break; case "companions": Companions = v; break; case "skillPointsPerLevel": SkillPointsPerLevel = v; break;
                default: throw new ArgumentException(key);
            }
        }
    }
}
