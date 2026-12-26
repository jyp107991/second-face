using System;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Inventory;
using SecondFace.Core.Stats;

namespace SecondFace.Core.Combat
{
    /// <summary>Anything that fights. Player, companions and NPCs all share the character sheet model.</summary>
    public sealed class Combatant
    {
        public string Id;
        public string Name;
        public string Team;
        public CharacterSheet Sheet;
        public Inventory.Inventory Inv;
        public int X;
        public int Y;
        public int Ap;
        /// <summary>0..100. Breaks below ~20 (flee), surrenders below ~10 if able.</summary>
        public double Morale;
        /// <summary>Evasion bonus from AP left unspent last turn.</summary>
        public double Evasion;
        /// <summary>Loses the next turn (groin/head criticals).</summary>
        public bool Stunned;
        /// <summary>Natural attack when unarmed (creatures).</summary>
        public WeaponDef Natural;
        public bool IsPlayer;
        /// <summary>Personality courage 0..100 (NPCs).</summary>
        public double? Courage;
        /// <summary>Fights to the end: never gives up, never runs, hears no parley.</summary>
        public bool NoQuarter;
        /// <summary>stand, crouch or prone (<see cref="Stances"/>).</summary>
        public string Stance = Stances.Stand;
        /// <summary>Statuses with their turns left (<see cref="Status"/>).</summary>
        public List<StatusEffect> Statuses = new();
        /// <summary>The turn's free minor action (a stance change, a shout) is spent.</summary>
        public bool MinorUsed;
        /// <summary>Once-a-fight perks already used (not_today, cripple_shrug).</summary>
        public HashSet<string> Used = new();
        /// <summary>Their word is the law here: they may call for a parley without having learnt how (<see cref="World.Ranks.Word"/>).</summary>
        public bool Lawful;
        /// <summary>It is this fighter's turn (a status put on now is not counted down at its end).</summary>
        public bool InTurn;
        /// <summary>Not seen where they are: an attack from hiding is what Shadow Strike asks for. Their next attack ends it.</summary>
        public bool Unseen;
        /// <summary>The metres run into the blow of a charge (0 otherwise): a point of damage for each AP's walking.</summary>
        public double Run;
        /// <summary>Who they have hold of, and who has hold of them (Grappler; the status is <see cref="Status.Grabbed"/>).</summary>
        public Combatant Holds, HeldBy;
    }

    public sealed class CombatContext
    {
        public bool Indoor;
        public bool Night;
        /// <summary>0 (lit) .. 1 (pitch dark) at the target's tile.</summary>
        public double Darkness;
    }

    public sealed class AttackOpts
    {
        /// <summary>A body part (torso, head, eyes, armL, armR, legL, legR, groin) or "weapon"; null for a snap shot;
        /// <see cref="CombatRules.Fan"/> for a revolver emptied from the hip, <see cref="CombatRules.DeadEye"/> for the one shot that
        /// cannot miss, <see cref="CombatRules.Overcharge"/> for a cell burnt in one.</summary>
        public string Aimed;
        /// <summary>Flat hit-chance change (difficulty).</summary>
        public double HitMod;
        /// <summary>Damage multiplier (difficulty).</summary>
        public double DmgMul = 1;
        public bool Burst;
        /// <summary>none, half or full: the cover the defender has against this attacker (after flanking; stances and
        /// height are applied by the rules).</summary>
        public string Cover = "none";
        public CombatContext Ctx;
        /// <summary>Metres between the two (null: the tiles between their X/Y, as the web game counted).</summary>
        public double? Distance;
        /// <summary>The defender has cover by them but none facing this attacker.</summary>
        public bool Flanked;
        /// <summary>The attacker's ground above the defender's (metres; negative below).</summary>
        public double Height;
        /// <summary>A reaction shot (overwatch, cover fire, a suppression's answer): <see cref="Tactics.ReactionPenalty"/>
        /// unless <see cref="Steady"/>.</summary>
        public bool Reaction;
        /// <summary>A reaction without the penalty (the overwatch perk, an ambush's held shot).</summary>
        public bool Steady;
        /// <summary>The line passes through smoke or the defender stands in it.</summary>
        public bool Smoke;
        /// <summary>Someone stands in the line of fire.</summary>
        public bool Obstructed;
        /// <summary>The attacker fights beside an inspiring leader.</summary>
        public bool Inspired;
        /// <summary>Every hit is a critical (an attack from hiding with Shadow Strike).</summary>
        public bool SureCrit;
    }

    public sealed class HitResult
    {
        public bool Hit;
        public bool Crit;
        public int Damage;
        public string Part;
        public string Crippled;
        public bool Killed;
        public bool Stunned;
        public bool BypassedArmour;
        /// <summary>The wound bleeds (a blade's crit or deep cut).</summary>
        public bool Bleeding;
        /// <summary>What kept them up (not_today, second_heart) or shrugged a cripple off (cripple_shrug).</summary>
        public string Saved;
        /// <summary>The weapon it was aimed at has jammed: its rounds are out of it, and it has to be loaded again.</summary>
        public bool Jammed;
    }

    public sealed class AttackResult
    {
        public List<HitResult> Hits = new();
        public int Damage;
        public bool Killed;
        public bool Jammed;
        /// <summary>Critical failure for the attacker: drop, hurt_self or jam.</summary>
        public string Fumble;
        public bool WeaponBroke;
        public int RoundsFired;
        public List<string> Messages = new();
    }

    public struct Permission { public bool Ok; public string Reason; }

    /// <summary>Combat rules (port of combat/rules.ts): AP, hit chance, resolution, turn order, morale.</summary>
    public static class CombatRules
    {
        public static readonly WeaponDef Fist = new() { Skill = "melee", Kind = "unarmed", Hands = 1, Dmg = new[] { 1, 4 }, DmgType = "blunt", Ap = 3, Range = 1, Durability = 0 };

        public static readonly Dictionary<string, int> AimPenalty = new() { ["torso"] = 0, ["head"] = 40, ["eyes"] = 60, ["armL"] = 30, ["armR"] = 30, ["legL"] = 20, ["legR"] = 20, ["groin"] = 30 };
        public static readonly Dictionary<string, int> AimCrit = new() { ["torso"] = 0, ["head"] = 15, ["eyes"] = 30, ["armL"] = 5, ["armR"] = 5, ["legL"] = 5, ["legR"] = 5, ["groin"] = 15 };
        public const int AimWeaponPenalty = 50;
        /// <summary>A revolver's whole cylinder at one target (Fan the Hammer): every chamber at this much off the aim, for two AP over a
        /// shot's.</summary>
        public const string Fan = "fan";
        public const int FanPenalty = 30, FanAp = 2;
        /// <summary>One shot that cannot miss, once a fight (Dead Eye), and an arc weapon's cell spent at once (Overcharge): twice the
        /// harm, and one time in five the weapon is burnt out by it (it can be mended).</summary>
        public const string DeadEye = "deadeye", Overcharge = "overcharge";
        public const double OverMul = 2, BurnOut = 0.2;
        /// <summary>Whether a shot is aimed at a part of the body (not at the weapon, and not one of the ways of shooting that go by the
        /// same name).</summary>
        public static bool AtPart(string aimed) => aimed != null && AimPenalty.ContainsKey(aimed);
        /// <summary>A weapon in worse shape than this can be jammed by a shot at it (Mechanic's Eye).</summary>
        public const double Worn = 0.5;
        /// <summary>An arc weapon in tuned hands (Arc Tuner): armour ignored, crit added.</summary>
        public const int ArcDt = 5, ArcCrit = 10;

        /// <summary>A six-gun: a pistol of six chambers with no burst.</summary>
        public static bool Revolver(WeaponDef w) => w.Kind == "pistol" && w.Burst == null && w.Magazine == 6;

        /// <summary>The distance (m) from which a weapon loses aim by its range: Marksman puts it four tiles out a rank, as it does the eye.</summary>
        public static double FarRange(CharacterSheet s, WeaponDef w) => w.Range + 4 * s.PerkRank("marksman");

        private static double DtIgnored(CharacterSheet s, WeaponDef w, AmmoDef ammo) => (ammo?.DtPen ?? 0) + (w.Skill == "arc" && Sheet.HasFlag(s, "arc_tuned") ? ArcDt : 0);

        /// <summary>What keeps them up at a killing blow, whatever dealt it, each once a day (<see cref="OnceADay"/> carries it from
        /// fight to fight): Not Today, at 1 health; a second heart, at <see cref="Wired.HeartHp"/> and its Drift. Null for neither.</summary>
        public static string SavedBy(Combatant c)
        {
            if (c.Sheet.Hp > 0) return null;
            if (Sheet.HasFlag(c.Sheet, "not_today") && c.Used.Add("not_today")) { c.Sheet.Hp = 1; return "not_today"; }
            if (Wired.Has(c, Bionics.Heart) && c.Used.Add(Wired.SecondHeart))
            {
                c.Sheet.Hp = Wired.HeartHp(c.Sheet);
                Bionics.Strain(c.Sheet, Wired.DriftOf(c, Bionics.Of(Bionics.Heart)));
                return Wired.SecondHeart;
            }
            return null;
        }

        public static bool Spared(Combatant c) => SavedBy(c) != null;

        public static (WeaponDef def, ItemInst item) WeaponOf(Combatant c)
        {
            var it = Inv.ActiveWeapon(c.Inv);
            if (it != null)
            {
                var w = Items.Def(it.Def).Weapon;
                if (w != null) return (w, it);
            }
            return (c.Natural ?? Fist, null);
        }

        public static bool IsMelee(WeaponDef w) => w.Kind == "melee" || w.Kind == "unarmed";

        public static int Chebyshev(int ax, int ay, int bx, int by) => Math.Max(Math.Abs(ax - bx), Math.Abs(ay - by));

        public static int MaxAp(Combatant c)
        {
            var d = Sheet.Derived(c.Sheet);
            int ap = d.Ap;
            if (Sheet.HasFlag(c.Sheet, "last_stand") && c.Sheet.Hp < d.MaxHp * 0.25) ap += 2;
            return Math.Max(1, ap);
        }

        public static int AttackAp(Combatant c, bool aimed = false, bool burst = false)
        {
            var w = WeaponOf(c).def;
            int ap = burst && w.Burst != null ? w.Burst.Ap : w.Ap;
            if (aimed) ap += 1;
            if (w.Kind == "pistol" && Sheet.HasFlag(c.Sheet, "pistol_ap")) ap -= 1;
            return Math.Max(1, ap);
        }

        public static int ReloadAp(Combatant c) => Sheet.HasFlag(c.Sheet, "quick_draw") ? 1 : 2;
        public static int SwapAp(Combatant c) => Sheet.HasFlag(c.Sheet, "quick_draw") ? 0 : 1;
        public static int ItemAp(ItemInst it) => Items.Def(it.Def).Consumable?.Ap ?? 2;

        /// <summary>Whether the weapon can fire now (ammo loaded, not broken).</summary>
        public static Permission CanAttack(Combatant c, bool burst = false)
        {
            var (def, item) = WeaponOf(c);
            if (item != null && item.Cond != null && item.Cond <= 0) return new Permission { Ok = false, Reason = "Weapon is broken" };
            if (def.Magazine != null && (item?.Loaded ?? 0) < 1) return new Permission { Ok = false, Reason = burst ? "Out of ammo" : "Out of ammo — reload" };
            if (def.MinBrawn != null && Sheet.Attr(c.Sheet, "brawn") < def.MinBrawn - 2 && !Wired.Has(c, Bionics.Bearer)) return new Permission { Ok = false, Reason = "Too heavy to use" };
            return new Permission { Ok = true };
        }

        public static int HitChance(Combatant att, Combatant def, AttackOpts opts = null) => Breakdown(att, def, opts).Chance;

        /// <summary>Melee reach in metres (a weapon's tiles at an arm's length and a step, 1.6 m a tile).</summary>
        public static double MeleeReach(WeaponDef w) => w.Range * 1.6 + 0.2;

        /// <summary>
        /// The hit chance with every term itemised (COMBAT.md B3, C1, C2, C6): the skill and its modifiers, range, cover
        /// (half −20, full −40; a ricochet makes full −25), flanking (cover ignored, +15 crit), height (+10 and no low
        /// cover), the target's reflex and banked evasion, heavy weapons, the aimed part, a burst, darkness, traits,
        /// stances (a crouch or prone behind low cover makes it full; in the open a crouch is −10 and prone −20 beyond a
        /// few metres; prone is +20 to be hit in melee; shooting prone is braced +10, crouched +5), statuses (blinded,
        /// suppressed, choking), a reaction shot (−15), smoke (−20), someone in the way (−15), an inspiring leader (+10),
        /// the difficulty. Without <see cref="AttackOpts.Distance"/> the distance is the tiles between X/Y as before.
        /// </summary>
        public static HitBreakdown Breakdown(Combatant att, Combatant def, AttackOpts opts = null)
        {
            opts ??= new AttackOpts();
            var b = new HitBreakdown();
            var w = WeaponOf(att).def;
            var s = att.Sheet;
            var mods = Sheet.AllMods(s);
            bool melee = IsMelee(w);
            b.Melee = melee;
            double dist = opts.Distance ?? Chebyshev(att.X, att.Y, def.X, def.Y);
            if (melee && (opts.Distance != null ? dist > MeleeReach(w) : dist > w.Range)) { b.OutOfReach = true; b.Chance = 0; return b; }
            void Add(string key, double v, string note = null) { if (Math.Abs(v) < 1e-9) return; b.Raw += v; b.Reasons.Add(new HitReason { Key = key, Value = Num.RoundInt(v), Note = note }); }
            Add("skill", Sheet.Skill(s, w.Skill, mods), w.Skill);
            var armCrip = s.IsCrippled("armL") || s.IsCrippled("armR");
            if (melee)
            {
                var m = Sheet.ModValue(mods, "hit_melee", 0);
                if (armCrip) { Add("crippled_arm", -10); m += 10; }
                Add("aim_mods", m);
            }
            else
            {
                var m = Sheet.ModValue(mods, "hit_ranged", 0);
                if (armCrip) { Add("crippled_arm", -15); m += 15; }
                Add("aim_mods", m);
                int sight = Sheet.Derived(s).SightRange;
                var over = Math.Max(0, dist - sight) * 4 + Math.Max(0, dist - FarRange(s, w)) * 8;
                Add("range", -over, $"{dist:0.#} m");
                if (w.Kind == "shotgun" && dist <= 3) Add("close", 10);
                var cover = opts.Cover ?? "none";
                b.HighGround = opts.Height >= Tactics.HighGround;
                b.Flanked = opts.Flanked;
                if (b.HighGround) Add("height", Tactics.HighGroundAim, $"{opts.Height:0.#} m");
                if (cover == "half" && b.HighGround) { cover = "none"; b.Reasons.Add(new HitReason { Key = "height_denies", Value = 0, Note = "half" }); }
                var low = def.Stance == Stances.Crouch || def.Stance == Stances.Prone;
                if (cover == "half" && low) cover = "full";
                b.Cover = cover;
                if (cover == "full") Add("cover", Sheet.HasFlag(s, "ricochet") ? -25 : -40, low && opts.Cover == "half" ? "half, " + def.Stance : "full");
                else if (cover == "half") Add("cover", -20, "half");
                else if (opts.Flanked) b.Reasons.Add(new HitReason { Key = "flanked", Value = 0, Note = $"+{Tactics.FlankCrit} crit" });
                // (someone held in front of them takes the place of cover)
                if (def.Holds != null && def.Holds.Sheet.Hp > 0) Add("shielded", cover == "full" ? 0 : cover == "half" ? -20 : -40);
                if (cover == "none")
                {
                    if (def.Stance == Stances.Prone && dist > 4) Add("target_stance", -20, "prone");
                    else if (def.Stance == Stances.Crouch && dist > 3) Add("target_stance", -10, "crouch");
                }
                if (att.Stance == Stances.Prone) Add("stance", 10, "prone");
                else if (att.Stance == Stances.Crouch) Add("stance", 5, "crouch");
                // (the heat of a body goes through smoke, and through the dark below)
                if (opts.Smoke && !Wired.Has(att, Bionics.Scan)) Add("smoke", -Tactics.SmokePenalty);
                if (opts.Obstructed) Add("obstructed", -Tactics.ObstructedPenalty);
            }
            if (melee)
            {
                if (def.Stance == Stances.Prone) Add("target_stance", 20, "prone");
                if (att.Stance == Stances.Prone) Add("stance", -20, "prone");
            }
            Add("reflex", -Sheet.Attr(def.Sheet, "reflex"));
            Add("evasion", -def.Evasion);
            if (w.MinBrawn != null && !Wired.Has(att, Bionics.Bearer)) Add("heavy", -Math.Max(0, w.MinBrawn.Value - Sheet.Attr(s, "brawn", mods)) * 15);
            if (opts.Aimed == "weapon") Add("aimed", -AimWeaponPenalty, "weapon");
            else if (opts.Aimed == Fan) Add("fan", -FanPenalty);
            else if (AtPart(opts.Aimed)) Add("aimed", -AimPenalty[opts.Aimed], opts.Aimed);
            if (Wired.Reads(att, def, opts.Aimed)) b.Reasons.Add(new HitReason { Key = "read", Value = 0 });
            if (opts.Burst) Add("burst", -10);
            var ctx = opts.Ctx;
            if (ctx != null && ctx.Darkness > 0 && !Wired.Has(att, Bionics.Scan))
            {
                double pen = 25 * ctx.Darkness - Sheet.Attr(s, "senses", mods);
                if (Inv.CountItem(att.Inv, "t_lamp") > 0) pen *= 0.5;
                if (Sheet.HasFlag(s, "night_walker")) pen *= 0.5;
                Add("dark", -Math.Max(0, pen));
            }
            double traits = 0;
            if (Sheet.HasFlag(s, "one_hand")) traits += w.Hands == 1 ? 15 : -40;
            // (people only: nobody is sorry for a dog that runs)
            if (Sheet.HasFlag(s, "hesitant") && def.Natural == null && def.Morale < 20) traits -= 10;
            // (what the open sky costs them is their Senses and Reflex: World.Traits)
            if (ctx != null && ctx.Indoor && Sheet.HasFlag(s, "cistern_pale")) traits += 10;
            if (Sheet.HasFlag(s, "last_stand") && s.Hp < Sheet.Derived(s).MaxHp * 0.25) traits += 10;
            Add("traits", traits);
            if (s.IsCrippled("eyes")) Add("eyes", -15);
            Add("status", -Status.AimPenalty(att, melee));
            if (opts.Reaction && !opts.Steady) Add("reaction", -Tactics.ReactionPenalty);
            if (opts.Inspired) Add("inspired", 10);
            Add("difficulty", opts.HitMod);
            b.Chance = Num.RoundInt(Math.Max(5, Math.Min(95, b.Raw)));
            if (opts.Aimed == DeadEye) { b.Reasons.Add(new HitReason { Key = "deadeye", Value = Num.RoundInt(100 - b.Raw) }); b.Chance = 100; }
            b.Crit = CritChance(att, opts) + (opts.Flanked && !melee ? Tactics.FlankCrit : 0);
            b.Crit = Math.Max(0, Math.Min(90, b.Crit));
            if (FromHiding(att)) b.Crit = 100;
            return b;
        }

        /// <summary>An attack by someone nobody has seen, who knows how to use it (Shadow Strike).</summary>
        private static bool FromHiding(Combatant c) => c.Unseen && Sheet.HasFlag(c.Sheet, "sneak_crit");

        /// <summary>
        /// What practice adds to a hit (DESIGN §3.6): past 30 each point of the weapon's skill is worth one per cent more damage, up to
        /// seven tenths more at 100. Skill goes on paying once the hit chance is near its top, and since health grows with
        /// the level, a fight between seasoned people takes about as many rounds as one between beginners.
        /// </summary>
        public static double Practised(CharacterSheet s, WeaponDef w, List<Modifier> mods = null) => 1 + Math.Max(0, Math.Min(100, Sheet.Skill(s, w.Skill, mods)) - 30) / 100.0;

        /// <summary>What a strong arm adds to a blow: two for every point of Brawn over 5.</summary>
        public static int Strength(CharacterSheet s, List<Modifier> mods = null) => 2 * Math.Max(0, Sheet.Attr(s, "brawn", mods) - 5);

        /// <summary>The damage one hit would do to this defender after their armour (min, max, a critical's max), as the
        /// UI shows it (COMBAT.md B3).</summary>
        public static (int Min, int Max, int CritMax) DamageRange(Combatant att, Combatant def, AttackOpts opts = null)
        {
            opts ??= new AttackOpts();
            var (w, item) = WeaponOf(att);
            var mods = Sheet.AllMods(att.Sheet);
            var ammo = item?.LoadedAmmo != null && Items.Has(item.LoadedAmmo) ? Items.Def(item.LoadedAmmo).Ammo : null;
            double Raw(double d)
            {
                if (IsMelee(w)) d = Sheet.ModValue(mods, "dmg_melee", d + Strength(att.Sheet, mods) + Math.Floor(att.Run / Battle.MetresPerAp));
                else { d = Sheet.ModValue(mods, "dmg_ranged", d); if (ammo != null) d *= ammo.DmgMult; }
                return d * opts.DmgMul * Practised(att.Sheet, w, mods) * MadeOf(item, opts.Aimed);
            }
            var dd = Sheet.Derived(def.Sheet);
            // (read, they are hit where there is least of it)
            var plate = Wired.Reads(att, def, opts.Aimed) ? Wired.ReadShare : 1;
            double dt = Math.Max(0, dd.Dt - DtIgnored(att.Sheet, w, ammo)) * plate + (Sheet.HasFlag(def.Sheet, "cover_dt") && (opts.Cover ?? "none") != "none" ? 3 : 0);
            double dr = Math.Max(0, Math.Min(90, dd.Dr + (ammo?.DrMod ?? 0))) * plate;
            int After(double d, double t) => Math.Max(0, Num.RoundInt((d - t) * (1 - dr / 100)));
            var k = opts.Aimed == "weapon" ? 0.3 : 1;
            var lo = After(Raw(w.Dmg[0]), dt); var hi = After(Raw(w.Dmg[1]), dt);
            var crit = Math.Max(1, After(Raw(w.Dmg[1]) * (w.CritMult ?? 1.5) * Sheet.ModValue(mods, "crit_dmg", 1), 0));
            return (Num.RoundInt(lo * k), Num.RoundInt(hi * k), Num.RoundInt(crit * k));
        }

        /// <summary>What a weapon's damage is multiplied by for what has been done to it (a machinist's reworking) or with it (a cell
        /// overcharged).</summary>
        private static double MadeOf(ItemInst item, string aimed) => (item?.Worked ?? 1) * (aimed == Overcharge ? OverMul : 1);

        public static int CritChance(Combatant att, AttackOpts opts = null)
        {
            opts ??= new AttackOpts();
            int c = Sheet.Derived(att.Sheet).Crit;
            if (Sheet.HasFlag(att.Sheet, "arc_tuned") && WeaponOf(att).def.Skill == "arc") c += ArcCrit;
            if (AtPart(opts.Aimed))
            {
                c += AimCrit[opts.Aimed];
                if (Wired.Has(att, Bionics.Read)) c += Wired.OpticsCrit;
                if (Sheet.HasFlag(att.Sheet, "aimed_crit")) c += 5 * Math.Max(1, att.Sheet.PerkRank("sniper_eye"));
            }
            return Math.Max(0, Math.Min(90, c));
        }

        private static readonly string[] RandomParts = { "torso", "torso", "torso", "torso", "armL", "armR", "legL", "legR", "head" };

        /// <summary>Resolve an attack and apply damage/effects to the defender's sheet. Mutates both combatants.</summary>
        public static AttackResult ResolveAttack(Rng rng, Combatant att, Combatant def, AttackOpts opts = null)
        {
            opts ??= new AttackOpts();
            var (w, item) = WeaponOf(att);
            var res = new AttackResult();
            bool burst = opts.Burst && w.Burst != null;
            var sure = opts.SureCrit || FromHiding(att);
            att.Unseen = false;
            int rounds = burst ? w.Burst.Rounds : opts.Aimed == Fan ? w.Magazine ?? 1 : 1;
            if (w.Magazine != null && item != null) rounds = Math.Min(rounds, item.Loaded ?? 0);
            if (rounds <= 0) { res.Messages.Add("Click. Empty."); return res; }

            if (item != null && item.Cond != null && item.Cond < 0.3 && rng.Chance((0.3 - item.Cond.Value) * 0.5))
            {
                res.Jammed = true;
                res.Messages.Add($"{att.Name}'s weapon jams.");
                return res;
            }

            var bd = Breakdown(att, def, opts);
            int chance = bd.Chance;
            int crit = bd.Crit;
            if (opts.Aimed == DeadEye) att.Used.Add(DeadEye);
            var plate = Wired.Reads(att, def, opts.Aimed) ? Wired.ReadShare : 1;
            for (int r = 0; r < rounds && def.Sheet.Hp > 0; r++)
            {
                double roll = rng.Next() * 100;
                if (roll >= chance)
                {
                    res.Hits.Add(new HitResult { Hit = false, Part = "torso" });
                    if (r == 0 && !burst && roll >= 100 - Math.Max(1, 6 - Sheet.Attr(att.Sheet, "fortune") / 2.0))
                        res.Fumble = IsMelee(w) ? (rng.Chance(0.5) ? "drop" : "hurt_self") : rng.Chance(0.6) ? "jam" : "drop";
                    continue;
                }
                bool isCrit = sure || roll < chance * (crit / 100.0);
                string part = AtPart(opts.Aimed) ? opts.Aimed : rng.Pick(RandomParts);
                var h = ApplyHit(rng, att, def, w, item, part, isCrit, opts.Aimed == "weapon", opts.DmgMul * MadeOf(item, opts.Aimed), (opts.Cover ?? "none") != "none", plate);
                res.Hits.Add(h);
                res.Damage += h.Damage;
                if (h.Killed) res.Killed = true;
            }
            if (plate < 1) Status.Remove(def, Status.Read);
            res.RoundsFired = rounds;
            if (w.Magazine != null && item != null) item.Loaded = Math.Max(0, (item.Loaded ?? 0) - rounds);
            if (w.Consumable == true && item != null)
            {
                item.Qty -= 1;
                if (item.Qty <= 0) att.Inv.Equipped.Remove(att.Inv.Active);
            }
            if (item != null && w.Durability > 1 && Inv.Wear(att.Sheet, item, rounds))
            {
                res.WeaponBroke = true;
                res.Messages.Add($"{att.Name}'s {Items.Def(item.Def).Name} breaks.");
            }
            if (opts.Aimed == Overcharge && item?.Cond > 0 && rng.Chance(BurnOut))
            {
                item.Cond = 0;
                res.WeaponBroke = true;
                res.Messages.Add($"{att.Name}'s {Items.Def(item.Def).Name} burns out.");
            }
            if (res.Fumble == "hurt_self")
            {
                int d = rng.Int(1, 4);
                att.Sheet.Hp = Math.Max(1, att.Sheet.Hp - d);
                res.Messages.Add($"{att.Name} fumbles and is hurt ({d}).");
            }
            else if (res.Fumble == "drop") res.Messages.Add($"{att.Name} fumbles the weapon.");
            else if (res.Fumble == "jam") { res.Jammed = true; res.Messages.Add($"{att.Name}'s weapon jams."); }

            int hitsN = res.Hits.Count(x => x.Hit);
            if (hitsN == 0) res.Messages.Add($"{att.Name} misses {def.Name}.");
            else res.Messages.Add($"{att.Name} hits {def.Name}{(hitsN > 1 ? $" {hitsN} times" : "")} for {res.Damage}{(res.Hits.Any(x => x.Crit) ? " (critical!)" : "")}.");
            if (res.Killed) res.Messages.Add($"{def.Name} is killed.");
            return res;
        }

        private static HitResult ApplyHit(Rng rng, Combatant att, Combatant def, WeaponDef w, ItemInst item, string part, bool isCrit, bool atWeapon, double dmgMul, bool inCover, double plate)
        {
            var aSheet = att.Sheet; var ds = def.Sheet;
            var mods = Sheet.AllMods(aSheet);
            double dmg = rng.Int(w.Dmg[0], w.Dmg[1]);
            var ammo = item?.LoadedAmmo != null ? Items.Def(item.LoadedAmmo).Ammo : null;
            if (IsMelee(w))
            {
                dmg += Strength(aSheet, mods) + Math.Floor(att.Run / Battle.MetresPerAp);
                dmg = Sheet.ModValue(mods, "dmg_melee", dmg);
            }
            else
            {
                dmg = Sheet.ModValue(mods, "dmg_ranged", dmg);
                if (ammo != null) dmg *= ammo.DmgMult;
            }
            dmg *= dmgMul * Practised(aSheet, w, mods);
            var dd = Sheet.Derived(ds);
            double dt = Math.Max(0, dd.Dt - DtIgnored(aSheet, w, ammo)) * plate;
            double dr = Math.Max(0, Math.Min(90, dd.Dr + (ammo?.DrMod ?? 0))) * plate;
            // (Hold the Line: in cover only, as the perk says; it counted everywhere before 2026-11-17)
            if (inCover && Sheet.HasFlag(ds, "cover_dt")) dt += 3;
            bool bypassed = false, stunned = false, jammed = false;
            string crippled = null;
            if (isCrit)
            {
                dmg *= (w.CritMult ?? 1.5) * Sheet.ModValue(mods, "crit_dmg", 1);
                switch (part)
                {
                    case "torso": if (rng.Chance(0.5)) { dt = 0; dr = Math.Floor(dr / 2); bypassed = true; } break;
                    case "head": if (rng.Chance(0.5)) stunned = true; break;
                    case "groin": stunned = true; break;
                    case "eyes": crippled = "eyes"; break;
                    default: crippled = part; break;
                }
            }
            int final = Math.Max(0, Num.RoundInt((dmg - dt) * (1 - dr / 100)));
            if (isCrit) final = Math.Max(1, final);
            if (crippled == null && part != "torso" && part != "head" && part != "groin")
            {
                double thresh = dd.MaxHp * (IsMelee(w) && Sheet.HasFlag(aSheet, "easy_cripple_melee") ? 0.12 : 0.25);
                if (final >= thresh) crippled = part;
            }
            if (atWeapon)
            {
                var target = Inv.ActiveWeapon(def.Inv);
                if (target != null && Sheet.HasFlag(aSheet, "jam_shot"))
                {
                    Inv.Wear(target, final * 4);
                    if ((target.Cond ?? 1) < Worn && (target.Loaded ?? 0) > 0)
                    {
                        jammed = true;
                        if (target.LoadedAmmo != null) Inv.AddItem(def.Inv, Inv.MakeItem(target.LoadedAmmo, target.Loaded.Value));
                        target.Loaded = 0;
                    }
                }
                final = Num.RoundInt(final * 0.3);
            }
            string saved = null;
            if (crippled != null && !ds.IsCrippled(crippled) && Sheet.HasFlag(ds, "cripple_shrug") && def.Used.Add("cripple_shrug")) { saved = "cripple_shrug"; crippled = null; }
            ds.Hp -= final;
            if (crippled != null) ds.Crippled[crippled] = true;
            if (stunned) def.Stunned = true;
            // a blade's crit, or a cut deep enough, bleeds until bound
            var bleeding = w.DmgType == "blade" && final > 0 && (isCrit || final >= dd.MaxHp * 0.2);
            if (bleeding) Status.Add(def, Status.Bleeding, 3, isCrit ? 3 : 2, att.Id);
            if (final > 0 && Sheet.HasFlag(ds, "adrenaline")) { var a = Status.Add(def, Status.Adrenaline, 1); a.Power = Math.Min(2, a.Power + 1); }
            saved = SavedBy(def) ?? saved;
            bool killed = ds.Hp <= 0;
            if (killed) ds.Hp = 0;
            return new HitResult { Hit = true, Crit = isCrit, Damage = final, Part = part, Crippled = crippled, Killed = killed, Stunned = stunned, BypassedArmour = bypassed, Bleeding = bleeding, Saved = saved, Jammed = jammed };
        }

        public static List<Combatant> TurnOrder(Rng rng, IEnumerable<Combatant> cs)
        {
            return cs.Select(c => (c, k: Sheet.Derived(c.Sheet).Initiative + rng.Next() * 3 + (c.IsPlayer ? 0.5 : 0)))
                .OrderByDescending(x => x.k).Select(x => x.c).ToList();
        }

        /// <summary>ally_down, leader_down, hurt, badly_hurt, scored_kill, enemy_fled, outnumbered, suppressed, demand.</summary>
        public static void MoraleEvent(Combatant c, string e, bool attackerTerrifying = false)
        {
            double brave = (c.Courage ?? 50) / 100;
            double d = e switch { "ally_down" => -20, "leader_down" => -35, "hurt" => -8, "badly_hurt" => -20, "scored_kill" => 10, "enemy_fled" => 8, "outnumbered" => -10, "suppressed" => -8, "demand" => -8, _ => 0 };
            if (d < 0) d *= 1.4 - brave * 0.8;
            if (d < 0 && attackerTerrifying) d *= 1.5;
            c.Morale = Math.Max(0, Math.Min(100, c.Morale + d));
        }

        public static int InitialMorale(double courage = 50) => Num.RoundInt(40 + courage * 0.5);

        public const int XpPerKillBase = 3;
        /// <summary>Kill XP is deliberately small: scaled by victim level.</summary>
        public static int KillXp(Combatant victim) => XpPerKillBase * Math.Max(1, victim.Sheet.Level);
    }
}
