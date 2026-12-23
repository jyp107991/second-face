using System;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Inventory;
using SecondFace.Core.Npc;
using SecondFace.Core.Quest;
using SecondFace.Core.State;

namespace SecondFace.Core.World
{
    /// <summary>What one person of a fight left behind: on them where they fell, or laid down where they gave up. What it is lies in
    /// <see cref="GameState.Containers"/> under <see cref="Key"/>.</summary>
    public sealed class FallenState
    {
        public string Who;
        /// <summary>What they are called (the unnamed of a place are in no register).</summary>
        public string Name;
        /// <summary>The map they stood on (null on the open road).</summary>
        public string Map;
        /// <summary>Where, in world metres.</summary>
        public float X, Y, Z;
        /// <summary>When, in minutes of the game.</summary>
        public double At;
        /// <summary>Laid down by somebody who gave up and lives: it is on the ground, not on them.</summary>
        public bool Laid;

        public string Key => Fallen.Key(Who, Laid);
    }

    /// <summary>
    /// Searching the fallen (ruled 2026-12-23). Whoever falls in a fight has on them the weapon they fought with, worn by it, with what
    /// they had not fired still in it; a few rounds of its kind; at most one of what they threw; their Tolls; and what else the content
    /// says they carried and they did not use. Not what they wear, and not what is built into them. Whoever gives up lays the same weapon
    /// down where they stand, so mercy is never paid less in kit than killing; whoever runs keeps theirs. What it is comes from the game's
    /// own seed and the person, never from the clock, and nobody gives anything twice. It keeps until their place is renewed: the next
    /// morning where people live, with the refill in a ruin, never in the wild.
    /// </summary>
    public static class Fallen
    {
        public const string Prefix = "fallen:", LaidPrefix = "laid:";
        /// <summary>How far from the one who searches the things of a fight are gathered into one page (metres).</summary>
        public const float Reach = 30f;

        /// <summary>How worn a weapon is that has been through a fight, by how rich its place is (a region's tier, 1 to 6): lowest and
        /// highest condition at the first, and what each tier above adds.</summary>
        public const double Low = 0.15, LowStep = 0.02, High = 0.30, HighStep = 0.03;
        private const int Tiers = 6;

        /// <summary>The most Tolls on somebody the content gives none, by what they do.</summary>
        private static readonly Dictionary<string, int> Change = new()
        {
            ["corp"] = 8, ["gilded"] = 8, ["trader"] = 8, ["tech"] = 6, ["raider"] = 5, ["guard"] = 5,
            ["labourer"] = 4, ["nomad"] = 4, ["street"] = 4, ["drifter"] = 3, ["fisher"] = 3, ["pilgrim"] = 2,
        };
        private const int ChangeElse = 3;

        /// <summary>Weapons nobody can take from who used them, each with its reason. (None today: claws, fists and what is built into a
        /// body are <see cref="NpcDef.Natural"/> and <see cref="NpcDef.Chrome"/>, never items.)</summary>
        public static readonly Dictionary<string, string> Never = new();

        public static string Key(string who, bool laid = false) => (laid ? LaidPrefix : Prefix) + who;
        public static bool IsKey(string key) => key != null && (key.StartsWith(Prefix, StringComparison.Ordinal) || key.StartsWith(LaidPrefix, StringComparison.Ordinal));

        // ---- what they have

        /// <summary>How rich a place is: its region's tier (1 to 6). <paramref name="region"/> is for where no map is (a road).</summary>
        public static int Tier(string map, string region = null)
        {
            if (map != null)
            {
                if (Registry.Ruins?.Sites?.Find(s => s.Id == map) is { } ruin) region = ruin.Region;
                else if (Registry.Maps.TryGetValue(map, out var m) && m.Settlement != null && Registry.Settlements.TryGetValue(m.Settlement, out var town)) region = town.Region;
                else if (Registry.WorldMap?.Locations?.Values.FirstOrDefault(l => l.Map == map || l.Id == map) is { } spot) region = spot.Region;
            }
            return region != null && Registry.Ruins?.Bands != null && Registry.Ruins.Bands.TryGetValue(region, out var band) ? band.Tier : 1;
        }

        /// <summary>The region the player is in: of the leg they are on when a road's people stopped them, else of the place.</summary>
        private static string Region(GameState g)
        {
            var at = Journey.Stopped(g)?.LegFrom ?? g.LocationId;
            return at != null && Registry.WorldMap?.Locations != null && Registry.WorldMap.Locations.TryGetValue(at, out var l) ? l.Region : null;
        }

        /// <summary>The condition a weapon can come out of a fight in, at a tier.</summary>
        public static (double low, double high) Worn(int tier)
        {
            var up = Math.Max(1, Math.Min(Tiers, tier)) - 1;
            return (Low + LowStep * up, High + HighStep * up);
        }

        /// <summary>What somebody has on them when they fall, out of what the fight left them (<paramref name="left"/>). The same for the
        /// same game and the same person, however often it is asked.</summary>
        public static Inventory.Inventory Has(GameState g, NpcDef who, Inventory.Inventory left, int tier)
        {
            var had = Weapons(g, who, left, tier);
            var kinds = had.Items.Select(i => Items.Def(i.Def).Weapon?.Ammo).Where(a => a != null).ToHashSet();
            foreach (var kind in kinds)
            {
                // (a few of the rounds they had left, of the kinds they had: half a magazine at most)
                var full = had.Items.Where(i => Items.Def(i.Def).Weapon?.Ammo == kind).Max(i => Items.Def(i.Def).Weapon.Magazine ?? 0);
                var n = Draw(g, who, "rounds/" + kind).Int(0, full / 2);
                foreach (var i in left.Items.Where(i => Items.Def(i.Def).Ammo?.Type == kind))
                {
                    var some = Math.Min(n, i.Qty);
                    if (some > 0) Inv.AddItem(had, Inv.MakeItem(i.Def, some));
                    n -= some;
                }
            }
            if (All(left).FirstOrDefault(i => Thrown(i) && !Never.ContainsKey(i.Def)) is { } one) Inv.AddItem(had, Inv.MakeItem(one.Def));
            foreach (var i in left.Items)
            {
                var d = Items.Def(i.Def);
                if (d.Weapon == null && (d.Ammo == null || !kinds.Contains(d.Ammo.Type))) Inv.AddItem(had, i);
            }
            had.Tolls = Purse(g, who);
            return had;
        }

        /// <summary>The weapons somebody fought with, as they come out of the fight: worn, with what they had not fired in them.</summary>
        public static Inventory.Inventory Weapons(GameState g, NpcDef who, Inventory.Inventory left, int tier)
        {
            var had = Inv.Empty();
            var (low, high) = Worn(tier);
            foreach (var i in All(left).Where(i => Items.Def(i.Def).Weapon != null && !Thrown(i) && !Never.ContainsKey(i.Def)))
            {
                var worn = i.Clone();
                worn.Qty = 1;
                worn.Cond = Math.Round(Math.Min(i.Cond ?? 1, Draw(g, who, i.Def).Range(low, high)), 2);
                Inv.AddItem(had, worn);
            }
            return had;
        }

        /// <summary>Their Tolls: what is in their purse (<see cref="Dust.Purse"/>, the only one kept) when they have one, else small change
        /// by what they do.</summary>
        private static int Purse(GameState g, NpcDef who)
        {
            if (Dust.HasPurse(g, who)) return Dust.Purse(g, who);
            return Draw(g, who, "tolls").Int(0, who.Role != null && Change.TryGetValue(who.Role, out var most) ? most : ChangeElse);
        }

        private static bool Thrown(ItemInst i) => Items.Def(i.Def).Weapon is { } w && w.Consumable == true;

        /// <summary>In hand, on the belt and in the bag, always in the same order.</summary>
        private static IEnumerable<ItemInst> All(Inventory.Inventory inv) =>
            new[] { "primary", "secondary" }.Select(inv.EquippedAt).Where(i => i != null).Concat(inv.Items);

        /// <summary>A die of its own for each thing, so that nothing somebody used changes what else they have.</summary>
        private static Rng Draw(GameState g, NpcDef who, string what)
        {
            g.World.JobSeed ??= Jobs.SeedOf(g.RngState, g.Pc.Sheet.Name ?? "", "jobs");
            var rng = new Rng(Jobs.SeedOf(g.World.JobSeed, "fallen", who.Id, what));
            rng.Next();
            return rng;
        }

        // ---- the fight is over

        /// <summary>Somebody fell in a fight: what they had lies with them. Null when they have given it already, or have nothing.</summary>
        public static FallenState Fell(GameState g, NpcDef who, Inventory.Inventory left, string map, float x, float y, float z, string region = null)
        {
            var gave = Gave(g, who);
            if (gave == null || gave.Gave == "all") return null;
            var had = Has(g, who, left, Tier(map, region ?? Region(g)));
            // (somebody who gave up once has laid their weapon down already, whatever they were given to fight with since)
            if (gave.Gave == "weapon") had.Items.RemoveAll(i => Items.Def(i.Def).Weapon != null && !Thrown(i));
            gave.Gave = "all";
            if (gave.Inventory != null) gave.Inventory.Tolls = 0;
            return Put(g, who, had, false, map, x, y, z);
        }

        /// <summary>Somebody gave up and lives: the weapon they fought with is on the ground where they stood. Null when it was before, or
        /// they had none.</summary>
        public static FallenState Yielded(GameState g, NpcDef who, Inventory.Inventory left, string map, float x, float y, float z, string region = null)
        {
            var gave = Gave(g, who);
            if (gave == null || gave.Gave != null) return null;
            gave.Gave = "weapon";
            return Put(g, who, Weapons(g, who, left, Tier(map, region ?? Region(g))), true, map, x, y, z);
        }

        private static NpcSave Gave(GameState g, NpcDef who)
        {
            if (who == null) return null;
            if (!g.Npcs.TryGetValue(who.Id, out var s)) g.Npcs[who.Id] = s = new NpcSave();
            return s;
        }

        private static FallenState Put(GameState g, NpcDef who, Inventory.Inventory had, bool laid, string map, float x, float y, float z)
        {
            if (Empty(had)) return null;
            var f = new FallenState { Who = who.Id, Name = who.Name, Map = map, X = x, Y = y, Z = z, At = g.Minutes, Laid = laid };
            g.Containers[f.Key] = had;
            g.World.Fallen.Add(f);
            return f;
        }

        // ---- what is still there

        private static bool Empty(Inventory.Inventory inv) => inv == null || inv.Items.Count == 0 && inv.Tolls <= 0;

        public static FallenState Of(GameState g, string key) => g.World.Fallen.Find(f => f.Key == key);

        /// <summary>Everybody who still has something, the first to fall first.</summary>
        public static List<FallenState> Left(GameState g) => g.World.Fallen.Where(f => g.Containers.TryGetValue(f.Key, out var inv) && !Empty(inv)).ToList();

        /// <summary>Those within reach of a point, on the same floor, the nearest first: what one page shows when a fight is over.</summary>
        public static List<FallenState> Near(GameState g, float x, float y, float z, float within = Reach) =>
            Left(g).Where(f => Math.Abs(f.Y - y) < 4f).Select(f => (f, d: (f.X - x) * (f.X - x) + (f.Z - z) * (f.Z - z)))
                .Where(t => t.d <= within * within).OrderBy(t => t.d).Select(t => t.f).ToList();

        /// <summary>Takes away what has been emptied, and what a place where people live has cleared by its next morning
        /// (<see cref="Deaths.Cleared"/>), unless it is <paramref name="seen"/>. Returns how many went.</summary>
        public static int Tidy(GameState g, Func<FallenState, bool> seen = null) =>
            Go(g, f => !g.Containers.TryGetValue(f.Key, out var inv) || Empty(inv)
                || f.Map != null && !Containers.Wild(f.Map) && g.Minutes >= Deaths.Cleared(f.At) && seen?.Invoke(f) != true);

        /// <summary>A ruin has been refilled: what lay there is gone with the rest.</summary>
        public static int Renewed(GameState g, string map) => Go(g, f => f.Map == map);

        private static int Go(GameState g, Func<FallenState, bool> goes)
        {
            return g.World.Fallen.RemoveAll(f =>
            {
                if (!goes(f)) return false;
                // (a key or a paper is never cleared away: a door or a story may be waiting for it)
                if (g.Containers.TryGetValue(f.Key, out var inv) && inv != null)
                {
                    inv.Items.RemoveAll(i => Items.Def(i.Def).Category is not ("key" or "note" or "quest"));
                    inv.Tolls = 0;
                    if (!Empty(inv)) return false;
                }
                g.Containers.Remove(f.Key);
                return true;
            });
        }
    }
}
