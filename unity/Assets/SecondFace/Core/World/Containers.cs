using System;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Combat;
using SecondFace.Core.Content;
using SecondFace.Core.Inventory;
using SecondFace.Core.Scene;
using SecondFace.Core.State;
using SecondFace.Core.Stats;

namespace SecondFace.Core.World
{
    /// <summary>What happened when a container was tried.</summary>
    public sealed class Opened
    {
        /// <summary>It opened (and <see cref="Inv"/> is what is in it).</summary>
        public bool Open;
        public string Name;
        public Inventory.Inventory Inv;
        /// <summary>The check, when it was locked, and the skill that made it (Locks; Science too, for one whom machines let in).</summary>
        public CheckResult? Check;
        public string Skill;
        /// <summary>What the lock itself gave, taken apart by one who does that.</summary>
        public List<(string Item, int Count)> Parts = new();
        /// <summary>The lock was picked now (and <see cref="Xp"/> earned).</summary>
        public bool Picked;
        public int Xp;
    }

    /// <summary>
    /// The containers of a place (P6.1; port of game.ts interactableAt): a locked one takes a Locks check (two minutes
    /// each try; picked once, it stays open and the pick is worth 10 + half the lock in XP), and the first time one is
    /// opened it is filled from the map's definition; after that its contents live in <see cref="GameState.Containers"/>
    /// by <c>place/id</c>, taken from and put into like any inventory.
    /// </summary>
    public static class Containers
    {
        public static string Key(string place, string id) => $"{place}/{id}";
        public static string UnlockedFlag(string key) => "unlocked:" + key;

        /// <summary>Whether it is locked to this player now: not what they have opened before, and not what is theirs to open (a rented
        /// room's, or a store their rank has the key to).</summary>
        public static bool Locked(GameState g, string place, string id, ContainerDef def) =>
            def?.Lock is double l && l > 0 && !g.FlagTruthy(UnlockedFlag(Key(place, id))) && !(def.YoursIf != null && Logic.Test(def.YoursIf, g));

        /// <summary>Tries it: picks the lock if there is one, fills it on its first opening.</summary>
        public static Opened Open(GameState g, string place, string id, ContainerDef def, Rng rng)
        {
            var key = Key(place, id);
            var o = new Opened { Name = def?.Name ?? id };
            if (Locked(g, place, id, def))
            {
                var l = def.Lock.Value;
                o.Skill = SkillFor(g);
                var r = Checks.SkillCheck(g.Pc.Sheet, g.Pc.Inventory, o.Skill, (int)l, rng);
                g.Minutes += 2;
                o.Check = r;
                if (!r.Success) return o;
                Unlocked(g, key, l, o);
                if (Sheet.HasFlag(g.Pc.Sheet, "m_sec_salvage"))
                {
                    o.Parts.AddRange(PartsOf(l));
                    foreach (var (item, n) in o.Parts) Inv.AddItem(g.Pc.Inventory, Inv.MakeItem(item, n));
                }
            }
            return Fill(g, place, key, def, rng, o);
        }

        /// <summary>The skill a lock is tried with: Locks, or Science where it is the better, of one who has a way into any old
        /// machine (Backchannel).</summary>
        public static string SkillFor(GameState g) =>
            Sheet.HasFlag(g.Pc.Sheet, "m_sci_backchannel") && Checks.EffectiveSkill(g.Pc.Sheet, g.Pc.Inventory, "science") > Checks.EffectiveSkill(g.Pc.Sheet, g.Pc.Inventory, "security")
                ? "science" : "security";

        /// <summary>What is in a lock (Salvager): scrap and wire, and in a good one the boards.</summary>
        public static List<(string Item, int Count)> PartsOf(double @lock)
        {
            var l = new List<(string, int)> { ("j_scrap", 1), ("j_wiring", 1) };
            if (@lock >= 50) l.Add(("j_electronics", 1));
            return l;
        }

        private static void Unlocked(GameState g, string key, double @lock, Opened o)
        {
            g.SetFlag(UnlockedFlag(key), true);
            o.Xp = 10 + (int)Math.Floor(@lock / 2 + 0.5);   // JavaScript's Math.round
            Sheet.AddXp(g.Pc.Sheet, o.Xp);
            o.Picked = true;
        }

        /// <summary>The charge a lock could be blown with (Shaped Charge): the cheapest carried, null for none or for one who does not
        /// know how.</summary>
        public static string ChargeFor(GameState g) =>
            !Sheet.HasFlag(g.Pc.Sheet, "m_expl_breach") ? null
                : Battle.Charges(new Combatant { Sheet = g.Pc.Sheet, Inv = g.Pc.Inventory }).OrderBy(i => Items.Def(i).Value).FirstOrDefault();

        /// <summary>What the player's yes to it raises (Game asks when a lock has held: <see cref="Journey.Ask"/>).</summary>
        public const string BlowEvent = "blow_lock";

        /// <summary>Blows a lock with a charge: it opens, whatever it was, and what is behind it is whole. Null when it cannot be done.</summary>
        public static Opened Blow(GameState g, string place, string id, ContainerDef def, Rng rng)
        {
            var charge = ChargeFor(g);
            if (charge == null || !Locked(g, place, id, def)) return null;
            Inv.RemoveItem(g.Pc.Inventory, charge, 1);
            var key = Key(place, id);
            var o = new Opened { Name = def.Name ?? id };
            Unlocked(g, key, def.Lock.Value, o);
            g.Minutes += 2;
            return Fill(g, place, key, def, rng, o);
        }

        /// <summary>The best lock a breaker arm tears off its hinges: the few above it are vaults.</summary>
        public const double TearLimit = 60;

        /// <summary>Whether the player's own arm could have this lock off (Breaker arm, working).</summary>
        public static bool CanTear(GameState g, ContainerDef def) => def?.Lock is double l && l <= TearLimit && Chrome.Abilities(g.Pc.Sheet).Contains(Bionics.Break);

        /// <summary>Tears it off: open for good, whatever the skill; what the arm does is paid in Drift, as in a fight. Null when it cannot be done.</summary>
        public static Opened Tear(GameState g, string place, string id, ContainerDef def, Rng rng)
        {
            if (!Locked(g, place, id, def) || !CanTear(g, def)) return null;
            Bionics.Strain(g.Pc.Sheet, Bionics.Of(Bionics.Break).Drift);
            var key = Key(place, id);
            var o = new Opened { Name = def.Name ?? id };
            Unlocked(g, key, def.Lock.Value, o);
            g.Minutes += 1;
            return Fill(g, place, key, def, rng, o);
        }

        /// <summary>What is in it, put there the first time it is opened.</summary>
        private static Opened Fill(GameState g, string place, string key, ContainerDef def, Rng rng, Opened o)
        {
            if (!g.Containers.TryGetValue(key, out var inv))
            {
                inv = new Inventory.Inventory();
                if (def != null)
                {
                    foreach (var (item, n) in def.Entries()) if (Items.Has(item)) Inv.AddItem(inv, Inv.MakeItem(item, n));
                    inv.Tolls = (int)(def.Tolls ?? 0);
                }
                if (Wild(place)) Scavenge(g, inv, rng);
                Lucky(g, place, inv, rng);
                g.Containers[key] = inv;
            }
            o.Inv = inv;
            o.Open = true;
            return o;
        }

        /// <summary>A place nobody keeps: no town's, or a town's that nobody lives in.</summary>
        private static bool Wild(string place) => Registry.Maps.TryGetValue(place, out var m) && (m.Settlement == null || m.Npcs == null || m.Npcs.Count == 0);

        /// <summary>What others leave in a ruin, for one who knows where to look (<c>more_loot</c>): some scrap, and most times a few
        /// rounds of the common kinds or the powder to load them with.</summary>
        public static void Scavenge(GameState g, Inventory.Inventory inv, Rng rng)
        {
            // (one who was born to it and has learnt it too finds twice as much)
            for (var i = Sources(g.Pc.Sheet, "more_loot"); i > 0; i--) Leavings(inv, rng);
        }

        private static int Sources(CharacterSheet s, string flag) =>
            s.Traits.Count(t => Registry.Traits.TryGetValue(t, out var d) && d.Flags?.Contains(flag) == true) + s.Perks.Keys.Count(p => Registry.Perks.TryGetValue(p, out var d) && d.Flags?.Contains(flag) == true);

        private static void Leavings(Inventory.Inventory inv, Rng rng)
        {
            Inv.AddItem(inv, Inv.MakeItem("j_scrap", rng.Int(1, 2)));
            var r = rng.Next();
            if (r < 0.25) Inv.AddItem(inv, Inv.MakeItem("a_38", rng.Int(3, 6)));
            else if (r < 0.45) Inv.AddItem(inv, Inv.MakeItem("a_9mm", rng.Int(2, 4)));
            else if (r < 0.6) Inv.AddItem(inv, Inv.MakeItem("a_12ga", rng.Int(1, 3)));
            else if (r < 0.75) Inv.AddItem(inv, Inv.MakeItem("j_powder", 1));
        }

        /// <summary>The things found where they have no business being.</summary>
        public static readonly (string Item, int Count)[] Oddities =
        {
            ("c_knitkit", 1), ("c_splint", 1), ("c_kick", 1), ("c_stillwater", 1), ("c_radflush", 1), ("a_cell", 3), ("a_44", 6), ("a_556_ap", 4), ("a_308", 5), ("w_frag", 1), ("j_electronics", 3),
        };

        /// <summary>Once in each place, the first thing a lucky one opens holds something it should not.</summary>
        public static bool Lucky(GameState g, string place, Inventory.Inventory inv, Rng rng)
        {
            var flag = "lucky:" + place;
            if (g.FlagTruthy(flag) || !Sheet.HasFlag(g.Pc.Sheet, "lucky_find")) return false;
            var (item, n) = rng.Pick(Oddities);
            Inv.AddItem(inv, Inv.MakeItem(item, n));
            g.SetFlag(flag, true);
            return true;
        }

        /// <summary>Moves a stack (or some of it) from one inventory to another; false when there is nothing there.</summary>
        public static bool Move(Inventory.Inventory from, int index, Inventory.Inventory to, int? qty = null)
        {
            var it = Inv.TakeAt(from, index, qty);
            if (it == null) return false;
            Inv.AddItem(to, it);
            return true;
        }

        /// <summary>Takes everything (and the Tolls); returns how many stacks moved.</summary>
        public static int MoveAll(Inventory.Inventory from, Inventory.Inventory to)
        {
            var n = 0;
            while (from.Items.Count > 0 && Move(from, 0, to)) n++;
            to.Tolls += from.Tolls;
            from.Tolls = 0;
            return n;
        }
    }
}
