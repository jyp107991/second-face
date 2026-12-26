using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using NUnit.Framework;
using SecondFace.Core;
using SecondFace.Core.Content;
using SecondFace.Core.Inventory;
using SecondFace.Core.Npc;
using SecondFace.Core.State;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>What a fight leaves behind (<see cref="Fallen"/>): who has what, that it is the same for the same game, that nobody gives
    /// twice, and that it keeps.</summary>
    public class FallenTests
    {
        private static GameState Game(uint seed = 7)
        {
            ContentFixture.Db();
            var g = States.NewGame("shale", 1, 1);
            g.RngState = seed; g.World.JobSeed = null; g.Minutes = 60 * 14;
            return g;
        }

        private static NpcDef Who(string id = "t_who", string weapon = "w_pistol9", string rounds = "a_9mm", int n = 60, int? tolls = null, string role = "raider")
        {
            var d = new NpcDef { Id = id, Name = "Somebody", Level = 3, Role = role, Tolls = tolls, Equip = new List<string> { weapon, "r_duster" } };
            if (rounds != null) d.InventoryRaw = new List<Newtonsoft.Json.Linq.JArray> { new() { rounds, n }, new() { "c_water", 1 } };
            return d;
        }

        private static string Text(Inventory inv) => $"{inv.Tolls}: " + string.Join(", ", inv.Items.Select(i => $"{i.Def} x{i.Qty} {i.Cond:0.00} [{i.Loaded} {i.LoadedAmmo}]"));
        private static Inventory At(GameState g, FallenState f) => g.Containers[f.Key];

        [Test]
        public void TheSameGameGivesTheSameThings()
        {
            var said = new HashSet<string>();
            for (uint seed = 1; seed <= 12; seed++)
            {
                var a = Game(seed); var b = Game(seed); b.Minutes += 5000; b.Pc.Inventory.Tolls = 77;   // (another day, another purse)
                var who = Who();
                var one = At(a, Fallen.Fell(a, who, NpcStats.Build(who).inv, "overpass", 0, 0, 0)); var two = At(b, Fallen.Fell(b, who, NpcStats.Build(who).inv, "overpass", 9, 0, 9));
                Assert.That(Text(one), Is.EqualTo(Text(two)));
                said.Add(Text(one));
            }
            Assert.That(said.Count, Is.GreaterThan(6), "one game's are another's");
        }

        [Test]
        public void WhatTheyHaveIsWhatTheFightLeft()
        {
            var worst = 1.0; var best = 0.0; var rounds = 0; var change = 0;
            for (uint seed = 1; seed <= 200; seed++)
            {
                var g = Game(seed); var who = Who(); var left = NpcStats.Build(who).inv;
                left.EquippedAt("primary").Loaded = 4;
                Inv.AddItem(left, Inv.MakeItem("w_frag", 3));
                var had = At(g, Fallen.Fell(g, who, left, "overpass", 0, 0, 0));
                var gun = had.Items.Single(i => i.Def == "w_pistol9");
                var (low, high) = Fallen.Worn(Fallen.Tier("overpass"));
                Assert.That(gun.Cond, Is.InRange(low - 0.005, high + 0.005)); Assert.That(gun.Loaded, Is.EqualTo(4)); Assert.That(gun.LoadedAmmo, Is.EqualTo("a_9mm"));
                worst = System.Math.Min(worst, gun.Cond.Value); best = System.Math.Max(best, gun.Cond.Value);
                Assert.That(had.Items.Where(i => i.Def == "w_frag").Sum(i => i.Qty), Is.EqualTo(1), "one of what they threw");
                Assert.That(had.Items.Any(i => Items.Def(i.Def).Armor != null), Is.False, "they keep their clothes");
                Assert.That(had.Items.Single(i => i.Def == "c_water").Qty, Is.EqualTo(1));
                var spare = had.Items.Where(i => i.Def == "a_9mm").Sum(i => i.Qty); rounds = System.Math.Max(rounds, spare); change = System.Math.Max(change, had.Tolls);
                Assert.That(spare, Is.LessThanOrEqualTo(Items.Def("w_pistol9").Weapon.Magazine.Value / 2)); Assert.That(had.Tolls, Is.InRange(0, 8));
            }
            Assert.That(best - worst, Is.GreaterThan(0.1)); Assert.That(rounds, Is.GreaterThan(3)); Assert.That(change, Is.GreaterThan(2));
            // a gun already worse than the fight would leave it is no better for it
            var h = Game(); var w = Who(); var old = NpcStats.Build(w).inv; old.EquippedAt("primary").Cond = 0.05;
            Assert.That(At(h, Fallen.Fell(h, w, old, "overpass", 0, 0, 0)).Items.Single(i => i.Def == "w_pistol9").Cond, Is.EqualTo(0.05));
        }

        [Test]
        public void NobodyGivesTwice()
        {
            var g = Game(); var who = Who(tolls: 30);
            var laid = Fallen.Yielded(g, who, NpcStats.Build(who).inv, "overpass", 1, 0, 2);
            Assert.That(laid.Laid, Is.True); Assert.That((laid.X, laid.Z), Is.EqualTo((1f, 2f)), "where they stood");
            Assert.That(At(g, laid).Items.Select(i => i.Def), Is.EqualTo(new[] { "w_pistol9" }), "the weapon and nothing else"); Assert.That(At(g, laid).Tolls, Is.Zero);
            Assert.That(Fallen.Yielded(g, who, NpcStats.Build(who).inv, "overpass", 1, 0, 2), Is.Null, "yields again");
            // turned on the player again, and killed: the rest, and no second gun
            var fell = Fallen.Fell(g, who, NpcStats.Build(who).inv, "overpass", 5, 0, 5);
            Assert.That(At(g, fell).Items.Any(i => i.Def == "w_pistol9"), Is.False); Assert.That(At(g, fell).Tolls, Is.EqualTo(30));
            Assert.That(Fallen.Left(g).Count, Is.EqualTo(2));
            Assert.That(Fallen.Fell(g, who, NpcStats.Build(who).inv, "overpass", 5, 0, 5), Is.Null, "falls again");
        }

        /// <summary>Mercy is never paid less in kit: who gives up lays down the very weapon they would have died with.</summary>
        [Test]
        public void MercyPaysTheSameWeapon()
        {
            for (uint seed = 1; seed <= 20; seed++)
            {
                var a = Game(seed); var b = Game(seed); var who = Who();
                var laid = At(a, Fallen.Yielded(a, who, NpcStats.Build(who).inv, "overpass", 0, 0, 0)).Items.Single();
                var dead = At(b, Fallen.Fell(b, who, NpcStats.Build(who).inv, "overpass", 0, 0, 0)).Items.Single(i => i.Def == laid.Def);
                Assert.That((laid.Cond, laid.Loaded, laid.LoadedAmmo), Is.EqualTo((dead.Cond, dead.Loaded, dead.LoadedAmmo)));
            }
        }

        [Test]
        public void ASaveMadeMidSearchKeepsIt()
        {
            var g = Game(); var who = Who(tolls: 12);
            var f = Fallen.Fell(g, who, NpcStats.Build(who).inv, "overpass", 3, 1, 4);
            Containers.Move(At(g, f), At(g, f).Items.FindIndex(i => i.Def == "w_pistol9"), g.Pc.Inventory);
            var before = Text(At(g, f));
            var again = JsonConvert.DeserializeObject<GameState>(JsonConvert.SerializeObject(g));
            var there = Fallen.Left(again).Single();
            Assert.That((there.Who, there.Map, there.X, there.Y, there.Z, there.Laid), Is.EqualTo(("t_who", "overpass", 3f, 1f, 4f, false)));
            Assert.That(Text(At(again, there)), Is.EqualTo(before)); Assert.That(again.Pc.Inventory.Items.Any(i => i.Def == "w_pistol9"), Is.True);
            Assert.That(Fallen.Fell(again, who, NpcStats.Build(who).inv, "overpass", 3, 1, 4), Is.Null, "a load gives nothing again");
            // a save from before this was kept has none
            Assert.That(JsonConvert.DeserializeObject<GameState>("{}").World.Fallen, Is.Empty);
        }

        [Test]
        public void ItKeepsUntilThePlaceIsRenewed()
        {
            var g = Game(); var wild = Who("t_wild"); var town = Who("t_town"); var road = Who("t_road"); var ruin = Who("t_ruin");
            Assert.That(Containers.Wild("windpumps"), Is.True); Assert.That(Containers.Wild("shale"), Is.False);
            var site = Registry.Ruins.Sites[0].Id;
            foreach (var (who, map) in new[] { (wild, "windpumps"), (town, "shale"), (road, null), (ruin, site) }) Fallen.Fell(g, who, NpcStats.Build(who).inv, map, 0, 0, 0);
            Fallen.Tidy(g); Assert.That(Fallen.Left(g).Count, Is.EqualTo(4));
            g.Minutes = Deaths.Cleared(g.Minutes) + 1;
            Fallen.Tidy(g, _ => true); Assert.That(Fallen.Left(g).Count, Is.EqualTo(4), "never from under the player's eyes");
            Fallen.Tidy(g); Assert.That(Fallen.Left(g).Select(f => f.Who), Is.EquivalentTo(new[] { "t_wild", "t_road", "t_ruin" }));
            g.Minutes += 60 * 24 * 90; Fallen.Tidy(g); Assert.That(Fallen.Left(g).Count, Is.EqualTo(3), "nothing goes by itself in the wild");
            // a paper somebody has on them outlives the refill
            At(g, Fallen.Of(g, Fallen.Key("t_ruin"))).Items.Add(Inv.MakeItem(Registry.Items.Values.First(i => i.Category is "key" or "note").Id));
            Fallen.Renewed(g, site); Assert.That(At(g, Fallen.Of(g, Fallen.Key("t_ruin"))).Items.Count, Is.EqualTo(1));
            At(g, Fallen.Of(g, Fallen.Key("t_ruin"))).Items.Clear(); Fallen.Tidy(g);
            Assert.That(g.World.Fallen.Select(f => f.Who), Is.EquivalentTo(new[] { "t_wild", "t_road" })); Assert.That(g.Containers.Keys.Count(Fallen.IsKey), Is.EqualTo(2));
        }

        /// <summary>Every weapon the content or a job's or ruin's kit puts in somebody's hands can be taken from them, or is on the list of
        /// those that cannot (<see cref="Fallen.Never"/>), with the reason.</summary>
        [Test]
        public void EveryWeaponOfAnyFighterCanBeTaken()
        {
            var g = Game(); var off = new List<string>(); var seen = new HashSet<string>();
            var kits = Registry.Npcs.Values.Where(n => n.Equip != null).Select(n => (n.Id, n.Equip.ToList(), n)).ToList();
            foreach (var arms in Registry.Jobs.Arms) foreach (var kit in arms.Kits) kits.Add(($"kit {kit[0]}", new List<string> { (string)kit[0] }, Who("t_" + (string)kit[0] + "_" + (string)kit[1], (string)kit[0], (string)kit[1], 20)));
            foreach (var (id, equip, who) in kits)
            {
                g.Npcs.Remove(who.Id);
                var weapons = equip.Where(e => Items.Def(e).Weapon != null).ToList(); if (weapons.Count == 0) continue;
                var f = Fallen.Fell(g, who, NpcStats.Build(who).inv, null, 0, 0, 0);
                foreach (var w in weapons) { seen.Add(w); if (!Fallen.Never.ContainsKey(w) && (f == null || At(g, f).Items.All(i => i.Def != w))) off.Add($"{id}: {w}"); }
            }
            Assert.That(off, Is.Empty, string.Join("; ", off)); Assert.That(seen.Count, Is.GreaterThan(15));
            foreach (var (w, why) in Fallen.Never) { Assert.That(Items.Has(w), Is.True, w); Assert.That(why, Is.Not.Empty, w); }
        }

        /// <summary>What a purse holds is one number, whether the content gives it as Tolls or among what they carry, before and after it first
        /// changes; and whoever falls has that on them.</summary>
        [Test]
        public void APurseIsOneAndTheSame()
        {
            var g = Game(); var some = 0;
            foreach (var n in Registry.Npcs.Values.Where(n => Dust.HasPurse(g, n)).ToList())
            {
                Assert.That(Dust.Purse(g, n), Is.EqualTo(NpcStats.Build(n).inv.Tolls), n.Id);
                if (n.InventoryItems.Any(i => i.id == "tolls")) some++;
                var f = Fallen.Fell(g, n, NpcStats.Build(n).inv, null, 0, 0, 0);
                Assert.That(f == null ? 0 : At(g, f).Tolls, Is.EqualTo(NpcStats.Build(n).inv.Tolls), n.Id);
            }
            Assert.That(some, Is.GreaterThan(0));
            // one who has lost theirs at the table has no more on them
            var who = Who(tolls: 50); g.Npcs[who.Id] = new NpcSave { Inventory = new Inventory { Tolls = 8 } };
            Assert.That(At(g, Fallen.Fell(g, who, NpcStats.Build(who).inv, null, 0, 0, 0)).Tolls, Is.EqualTo(8));
        }

        /// <summary>Somebody who has a gun has rounds that go in it (six had another gun's, or none, and stood in a fight with it empty).</summary>
        [Test]
        public void WhoeverHasAGunHasRoundsForIt()
        {
            ContentFixture.Db(); var off = new List<string>();
            foreach (var n in Registry.Npcs.Values)
            {
                var inv = NpcStats.Build(n).inv;
                foreach (var gun in inv.Equipped.Values.Where(i => Items.Def(i.Def).Weapon is { Ammo: not null, Magazine: not null }).Where(i => (i.Loaded ?? 0) == 0)) off.Add($"{n.Id}: {gun.Def}");
            }
            Assert.That(off, Is.Empty, string.Join("; ", off));
        }
    }
}
