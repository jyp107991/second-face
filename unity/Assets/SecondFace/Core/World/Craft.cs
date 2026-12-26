using System;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Inventory;
using SecondFace.Core.State;
using SecondFace.Core.Stats;

namespace SecondFace.Core.World
{
    /// <summary>Something made at a camp by those who know how: what it takes, what it gives, how long it wants.</summary>
    public sealed class Recipe
    {
        public string Item;
        public int Count = 1;
        public (string Item, int Count)[] Needs;
        public int Minutes;
        /// <summary>The perk's or the mastery's flag that knows it.</summary>
        public string Knows;
    }

    /// <summary>
    /// What is made and unmade by a camp's fire: ammunition loaded by hand (<c>handload</c>), chems brewed (<c>brew</c>), charges and
    /// firebottles (<c>m_expl_sapper</c>), spare arms and armour stripped (<c>robot_salvage</c>). What goes in costs, at its cheapest, no less than what comes out
    /// fetches at its dearest: the craft arms and treats the player, it never pays for itself.
    /// </summary>
    public static class Craft
    {
        /// <summary>So many spent casings stand in for one piece of scrap.</summary>
        public const int Brass = 10;

        public static readonly Recipe[] Recipes =
        {
            new() { Item = "a_38", Count = 10, Needs = new[] { ("j_powder", 1), ("j_scrap", 2) }, Minutes = 30, Knows = "handload" },
            new() { Item = "a_9mm", Count = 8, Needs = new[] { ("j_powder", 1), ("j_scrap", 2) }, Minutes = 30, Knows = "handload" },
            new() { Item = "a_12ga", Count = 4, Needs = new[] { ("j_powder", 1), ("j_scrap", 2) }, Minutes = 30, Knows = "handload" },
            new() { Item = "a_44", Count = 3, Needs = new[] { ("j_powder", 1), ("j_scrap", 2) }, Minutes = 30, Knows = "handload" },
            new() { Item = "a_556", Count = 5, Needs = new[] { ("j_powder", 2), ("j_scrap", 3) }, Minutes = 30, Knows = "handload" },
            new() { Item = "a_308", Count = 4, Needs = new[] { ("j_powder", 2), ("j_scrap", 3) }, Minutes = 30, Knows = "handload" },
            new() { Item = "w_frag", Needs = new[] { ("j_powder", 3), ("j_scrap", 4), ("j_wiring", 2) }, Minutes = 30, Knows = "m_expl_sapper" },
            new() { Item = "w_molotov", Needs = new[] { ("j_fuel", 1), ("j_glass", 1), ("j_cloth", 4) }, Minutes = 15, Knows = "m_expl_sapper" },
            new() { Item = "c_bitters", Needs = new[] { ("c_fruit", 2), ("j_glass", 1) }, Minutes = 60, Knows = "brew" },
            new() { Item = "c_iodine", Needs = new[] { ("c_algae", 3), ("c_water", 1) }, Minutes = 60, Knows = "brew" },
            new() { Item = "c_stillwater", Needs = new[] { ("c_bitters", 1), ("c_water", 1), ("j_glass", 1) }, Minutes = 60, Knows = "brew" },
            new() { Item = "c_kick", Needs = new[] { ("j_fuel", 1), ("c_bitters", 1) }, Minutes = 60, Knows = "brew" },
            new() { Item = "c_radflush", Needs = new[] { ("c_iodine", 1), ("c_water", 1), ("j_glass", 1) }, Minutes = 60, Knows = "brew" },
        };

        /// <summary>What the player knows how to make, of one kind (a perk's flag).</summary>
        public static List<Recipe> Known(GameState g, string flag) =>
            Sheet.HasFlag(g.Pc.Sheet, flag) ? Recipes.Where(r => r.Knows == flag && Items.Has(r.Item)).ToList() : new List<Recipe>();

        /// <summary>What it takes of the pack as it is: casings stand in for a piece of scrap when there are enough of them.</summary>
        public static List<(string Item, int Count)> Takes(GameState g, Recipe r)
        {
            var l = r.Needs.ToList();
            var at = l.FindIndex(n => n.Item == "j_scrap");
            if (at >= 0 && Inv.CountItem(g.Pc.Inventory, "j_casings") >= Brass) { l[at] = ("j_scrap", l[at].Count - 1); l.Add(("j_casings", Brass)); }
            return l;
        }

        public static bool Can(GameState g, Recipe r) => Sheet.HasFlag(g.Pc.Sheet, r.Knows) && Takes(g, r).All(n => Inv.CountItem(g.Pc.Inventory, n.Item) >= n.Count);

        /// <summary>Makes it (the time passes); false when it is not known or something is missing.</summary>
        public static bool Make(GameState g, Recipe r)
        {
            if (!Can(g, r)) return false;
            foreach (var (item, n) in Takes(g, r)) if (n > 0) Inv.RemoveItem(g.Pc.Inventory, item, n);
            Inv.AddItem(g.Pc.Inventory, Inv.MakeItem(r.Item, r.Count));
            g.Minutes += r.Minutes;
            return true;
        }

        // ---- stripping

        /// <summary>From this worth, as it stands, a stripped piece has enough good parts in it for a repair kit.</summary>
        public const int Kit = 100;

        /// <summary>The spare arms and armour that can be stripped: what is carried and not worn, and wears out at all.</summary>
        public static List<int> Spare(GameState g)
        {
            var l = new List<int>();
            if (!Sheet.HasFlag(g.Pc.Sheet, "robot_salvage")) return l;
            var inv = g.Pc.Inventory;
            for (var i = 0; i < inv.Items.Count; i++)
            {
                var it = inv.Items[i];
                if (it.Cond == null || !Items.Has(it.Def)) continue;
                var d = Items.Def(it.Def);
                if (d.Weapon != null || d.Armor != null) l.Add(i);
            }
            return l;
        }

        /// <summary>What there is in a piece: scrap by its weight, a repair kit's worth of parts in a good one, the cells and
        /// boards out of an arc weapon.</summary>
        public static List<(string Item, int Count)> PartsOf(ItemInst it)
        {
            var d = Items.Def(it.Def);
            var l = new List<(string, int)> { ("j_scrap", Num.Clamp(Num.RoundInt(d.Weight), 1, 6)) };
            if (d.Value * (it.Cond ?? 1) >= Kit) l.Add(("t_repair", 1));
            if (d.Weapon?.Skill == "arc") { l.Add(("a_cell", 3)); l.Add(("j_electronics", 2)); }
            return l;
        }

        /// <summary>Takes a spare piece apart (half an hour); what it gave, null when it cannot be done. What was loaded in it
        /// goes back in the pack.</summary>
        public static List<(string Item, int Count)> Strip(GameState g, int index)
        {
            if (!Spare(g).Contains(index)) return null;
            var it = Inv.TakeAt(g.Pc.Inventory, index, 1);
            var parts = PartsOf(it);
            if (it.Loaded > 0 && it.LoadedAmmo != null) Inv.AddItem(g.Pc.Inventory, Inv.MakeItem(it.LoadedAmmo, it.Loaded.Value));
            foreach (var (item, n) in parts) Inv.AddItem(g.Pc.Inventory, Inv.MakeItem(item, n));
            g.Minutes += 30;
            return parts;
        }
    }
}
