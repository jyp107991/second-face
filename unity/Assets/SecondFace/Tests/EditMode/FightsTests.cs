using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core;
using SecondFace.Core.Combat;
using SecondFace.Core.Content;
using SecondFace.Core.Inventory;
using SecondFace.Core.Npc;
using SecondFace.Core.Quest;
using SecondFace.Core.Scene;
using SecondFace.Core.State;
using SecondFace.Core.Stats;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>
    /// Every fight the story can come to, played at the level the player comes to it (`npm run fights`): the people the content
    /// turns hostile, with their own sheets and gear, against a party with what the economy simulation has in its bags on the way
    /// into the place (<see cref="EconomyTests.Kits"/>), companions at the player's pace. The AI plays both sides, so a win rate here is
    /// that of a player who fights sensibly and does not reload; what fights should come to is asserted at the end (DESIGN §3.6).
    /// </summary>
    public partial class FightsTests
    {
        [TearDown] public void Clean() { Jobs.Register(States.NewGame("shale", 1, 1)); Arena.Forget("w_smoke_t", "w_flash_t"); }

        /// <summary>The metres round the player in which whoever has turned joins (Combat.Reach), and the cell size of a map's plan.</summary>
        private const double Reach = 30, Cell = 2;

        /// <summary>The story's points, by which the economy simulation counts what a player has.</summary>
        private static readonly string[] Acts = { "Leave Cistern", "End Chapter One", "End Act 1", "Mid Act 2", "End Act 2", "Act 3" };

        /// <summary>The level the player comes to a fight at: the place's (content's `place_levels`, measured by `npm run pacing`),
        /// or the story's where the story brings the fight there later.</summary>
        private static int LevelAt(string map, string flag)
        {
            var t = ContentFixture.Db().Table("place_levels"); var level = (int?)t["places"][map] ?? 1;
            foreach (var p in ((JObject)t["story"]).Properties()) if (flag.StartsWith(p.Name)) level = Math.Max(level, (int)p.Value);
            return level;
        }

        /// <summary>Who travels with a player who takes people on, by the story's points (as many as their Presence allows).</summary>
        private static readonly Dictionary<string, string[]> Company = new()
        {
            ["Leave Cistern"] = new string[0], ["End Chapter One"] = new[] { "npc_sh_17" }, ["End Act 1"] = new[] { "npc_sh_17", "npc_nb_03" },
            ["Mid Act 2"] = new[] { "npc_sh_17", "npc_md_nine" }, ["End Act 2"] = new[] { "npc_sh_17", "npc_md_nine" }, ["Act 3"] = new[] { "npc_sh_17", "npc_md_nine" },
        };

        private sealed class Group
        {
            public string Map, Flag, Act; public int Level; public List<(NpcDef Def, double X, double Z)> Them = new(), With = new();
            public string Key => $"{Map}/{Flag}";
        }

        // ---- the fights the content has

        private static IEnumerable<string> FlagsIn(JToken t)
        {
            if (t is JObject o)
            {
                if ((o["flag"] as JValue)?.Value is string f && o.Parent?.Parent?.Path.Contains("not") != true) yield return o["eq"] != null ? f + "=" + o["eq"] : f;
                foreach (var p in o.Properties().Where(p => p.Name != "not")) foreach (var x in FlagsIn(p.Value)) yield return x;
            }
            else if (t is JArray a) foreach (var x in a) foreach (var y in FlagsIn(x)) yield return y;
        }

        private static List<Group> Fights()
        {
            var kits = EconomyTests.Kits("gunslinger", 1);
            var l = new List<Group>();
            foreach (var m in Registry.Maps.Values.Where(m => m.Npcs != null))
            {
                var people = m.Npcs.Where(p => Registry.Npcs.ContainsKey(p.Def)).Select(p => (p, def: Registry.Npcs[p.Def])).ToList();
                foreach (var flag in people.Where(x => x.def.HostileIf != null).SelectMany(x => FlagsIn(x.def.HostileIf)).Distinct().ToList())
                {
                    var g = States.NewGame(m.Id, 1, 1);
                    var eq = flag.IndexOf('='); if (eq > 0) g.SetFlag(flag.Substring(0, eq), flag.Substring(eq + 1)); else g.SetFlag(flag, true);
                    // (who is there on the day: those the story has put there for this, whatever else they wait for)
                    var turned = people.Where(x => x.def.HostileIf != null && Logic.Test(x.def.HostileIf, g)).ToList();
                    if (turned.Count == 0) continue;
                    // the most who can stand within the fight's reach of one of them
                    double D((NpcPlacement p, NpcDef def) a, (NpcPlacement p, NpcDef def) b) => Math.Sqrt(Math.Pow(a.p.X - b.p.X, 2) + Math.Pow(a.p.Y - b.p.Y, 2)) * Cell;
                    var at = turned.OrderByDescending(c => turned.Count(o => D(c, o) < Reach)).ThenByDescending(c => c.def.Level).First();
                    // (one person has several places in a map, one for each time of the story they stand elsewhere: they fight once)
                    var them = turned.Where(o => D(at, o) < Reach).OrderBy(o => D(at, o)).GroupBy(o => o.def.Id + (o.p.If == null ? o.p.Id : "")).Select(o => o.First()).ToList();
                    var kit = flag.StartsWith("a3_") ? "Act 3" : kits.FirstOrDefault(k => k.Map == m.Id)?.Act;
                    if (kit == null) continue;
                    l.Add(new Group
                    {
                        Map = m.Id, Flag = flag, Act = kit, Level = LevelAt(m.Id, flag),
                        Them = them.Select(o => (o.def, (o.p.X - at.p.X) * Cell, (o.p.Y - at.p.Y) * Cell)).ToList(),
                        With = people.Where(x => x.def.Ally != null && x.def.HostileIf == null && Logic.Test(x.def.Ally, g) && D(at, x) < 80).OrderBy(x => D(at, x)).GroupBy(x => x.def.Id).Select(x => x.First()).Select(o => (o.def, (o.p.X - at.p.X) * Cell, (o.p.Y - at.p.Y) * Cell)).ToList(),
                    });
                }
            }
            return l.OrderBy(g => Array.IndexOf(Acts, g.Act)).ThenBy(g => g.Level).ThenBy(g => g.Key, StringComparer.Ordinal).ToList();
        }

        // ---- the player's side

        private static double Worth(string id) => (double)Items.Def(id).Value;

        /// <summary>What a weapon does for someone in a turn, near enough to choose between two.</summary>
        private static double Use(CharacterSheet s, ItemInst i)
        {
            var w = Items.Def(i.Def).Weapon;
            if (w == null || w.Skill == "explosives" || w.Consumable == true) return 0;
            return (w.Dmg[0] + w.Dmg[1]) / 2.0 * (10.0 / Math.Max(1, w.Ap)) * Math.Min(0.95, (Sheet.Skill(s, w.Skill) + 25) / 100.0) * (i.Cond ?? 1);
        }

        /// <summary>Arms someone from the bags (their best weapon, a piece for each slot, rounds for a fight, a share of the aid) and takes
        /// what they take out of them.</summary>
        private static void Arm(CharacterSheet s, Inventory inv, List<ItemInst> bags, bool aid)
        {
            var best = bags.Where(i => Items.Def(i.Def).Weapon != null).OrderByDescending(i => Use(s, i)).FirstOrDefault();
            var had = inv.EquippedAt("primary") is ItemInst h ? Use(s, h) : 0;
            if (best != null && Use(s, best) > had * 1.1)
            {
                Take(bags, best, 1); Inv.AddItem(inv, Inv.MakeItem(best.Def, 1, best.Cond));
                Inv.Equip(inv, inv.Items.FindIndex(i => i.Def == best.Def), "primary");
            }
            foreach (var slot in bags.Where(i => Items.Def(i.Def).Armor != null).GroupBy(i => Items.Def(i.Def).Armor.Slot).ToList())
            {
                var piece = slot.OrderByDescending(i => Worth(i.Def)).First();
                if (inv.EquippedAt(slot.Key) is ItemInst on && Worth(on.Def) >= Worth(piece.Def)) continue;
                Take(bags, piece, 1); Inv.AddItem(inv, Inv.MakeItem(piece.Def, 1, piece.Cond));
                Inv.Equip(inv, inv.Items.FindIndex(i => i.Def == piece.Def));
            }
            foreach (var slot in new[] { "primary", "secondary" })
                if (inv.EquippedAt(slot) is ItemInst w && Items.Def(w.Def).Weapon?.Ammo is string ammo) { Inv.AddItem(inv, Inv.MakeItem("a_" + ammo, 40)); Inv.Reload(inv, slot); }
            foreach (var i in bags.Where(i => Items.Def(i.Def).Category == "consumable" || Items.Def(i.Def).Weapon?.Skill == "explosives").ToList())
            {
                var n = aid ? (i.Qty + 1) / 2 : i.Qty / 2; if (n <= 0) continue;
                Take(bags, i, n); Inv.AddItem(inv, Inv.MakeItem(i.Def, n));
            }
            Inv.SyncGear(s, inv);
            s.Hp = Sheet.Derived(s).MaxHp;
        }

        private static void Take(List<ItemInst> bags, ItemInst i, int n) { i.Qty -= n; if (i.Qty <= 0) bags.Remove(i); }

        /// <summary>What somebody who fights hand to hand learns first (none of it asks for a skill, so the rule below would miss it).</summary>
        private static readonly string[] CloseFighter = { "charge", "toughness", "brute", "cleave", "lifegiver", "last_stand" };

        private static List<BattleUnit> Party(Group g, JObject build, EconomyTests.Kit kit, Body body = null)
        {
            var s = Sheet.Empty("You");
            foreach (var a in ((JObject)build["attrs"]).Properties()) s.BaseAttrs[a.Name] = (int)a.Value;
            s.Tagged = build["tagged"].ToObject<List<string>>();
            foreach (var k in s.Tagged) s.SkillBought[k] = 15 + 3 * g.Level;
            foreach (var k in build["also"].ToObject<List<string>>()) s.SkillBought[k] = 2 * g.Level;
            s.Level = g.Level; s.Xp = Rules.XpForLevel(g.Level); s.PendingPerks = g.Level / Rules.PerkEvery;
            // (what a fighter of their kind picks: what their own skills ask for, then what keeps anyone alive)
            while (s.PendingPerks > 0)
            {
                var can = Registry.Perks.Values.Where(p => Sheet.PerkAvailable(s, p.Id)).ToList(); if (can.Count == 0) break;
                var first = s.Tagged.Contains("melee") ? CloseFighter : Array.Empty<string>();
                int Rank(string id) => Array.IndexOf(first, id) is var at and >= 0 && s.PerkRank(id) == 0 ? 100 - at : 0;
                var pick = can.OrderByDescending(p => Rank(p.Id)).ThenByDescending(p => p.Req?.Skills?.Keys.Any(k => s.Tagged.Contains(k) && k is "firearms" or "melee" or "arc" or "explosives") == true ? 2 : p.Id is "toughness" or "lifegiver" or "last_stand" or "quick_draw" ? 1 : 0).ThenBy(p => p.Id, StringComparer.Ordinal).First();
                if (!Sheet.TakePerk(s, pick.Id)) break;
            }
            foreach (var c in body?.Chrome ?? kit.Chrome) Chrome.Install(s, c, 1, 90, 8, 0.99);
            s.Drift = body?.Drift ?? Chrome.DriftBaseline(s, Sheet.Attr(s, "grit"));
            var bags = kit.Items.Select(i => Inv.MakeItem(i.Def, i.Qty, i.Cond)).ToList();
            var inv = Inv.Empty(); Arm(s, inv, bags, true);
            var l = new List<BattleUnit> { new() { C = new Combatant { Id = "pc", Name = "You", Team = "player", Sheet = s, Inv = inv, Morale = 70, IsPlayer = true } } };
            foreach (var id in Company[g.Act].Take(Math.Min(3, Sheet.Attr(s, "presence") / 4 + 1)))
            {
                var d = Registry.Npcs[id]; var (cs, ci) = NpcStats.Build(d);
                Growth.To(cs, d, g.Level); Arm(cs, ci, bags, false);
                l.Add(new BattleUnit { C = new Combatant { Id = id, Name = id, Team = "player", Sheet = cs, Inv = ci, Morale = CombatRules.InitialMorale(d.Courage ?? 60), Courage = d.Courage, Natural = d.Natural } });
            }
            return l;
        }

        private static BattleUnit Them(NpcDef d, string id, bool hostile)
        {
            var (s, inv) = NpcStats.Build(d);
            return new BattleUnit { C = new Combatant { Id = id, Name = id, Team = d.Team, Sheet = s, Inv = inv, Morale = CombatRules.InitialMorale(d.Courage ?? 50), Courage = d.Courage, Natural = d.Natural }, Hostile = hostile, Leader = d.Leader == true };
        }

        // ---- a fight

        internal sealed class Result { public bool Won; public int Rounds; public double Hp, Cost; public int Down; }

        private static Result Play(Group g, JObject build, EconomyTests.Kit kit, int n, string difficulty, Body body = null)
        {
            var field = Arena.Field(Arena.Fields[n % Arena.Fields.Length]);
            var ours = Party(g, build, kit, body);
            // the player a few paces from whoever it began with, their people behind; the others where they stand, as far as the field goes
            for (var i = 0; i < ours.Count; i++) Stand(field, ours, ours[i], 9 - 2 * i, 14.5 + (i == 0 ? 0 : i % 2 == 0 ? 3 : -3));
            var all = new List<BattleUnit>(ours);
            var k = 0;
            foreach (var (d, x, z) in g.Them) { var u = Them(d, d.Id + "#" + k++, true); Stand(field, all, u, 21 + x * 0.5, 14.5 + z * 0.5); all.Add(u); }
            foreach (var (d, x, z) in g.With) { var u = Them(d, d.Id + "#" + k++, false); Stand(field, all, u, 7 + Math.Abs(x) * 0.1, 14.5 + z * 0.4); all.Add(u); }
            var b = Arena.New(field, (uint)(977 * (n + 1) + 13), difficulty);
            if (Environment.GetEnvironmentVariable("FIGHT_WHO") is string who && who == (string)build["id"])
                foreach (var u in all) TestContext.Out.WriteLine($"WHO {g.Key} {(u.Hostile ? "foe" : "own")} {u.C.Id} lvl {u.C.Sheet.Level} hp {Sheet.Derived(u.C.Sheet).MaxHp} dt {Sheet.Derived(u.C.Sheet).Dt} dr {Sheet.Derived(u.C.Sheet).Dr} ap {Sheet.Derived(u.C.Sheet).Ap} | {string.Join(" ", new[] { "primary", "secondary" }.Select(x => u.C.Inv.EquippedAt(x)?.Def))} | melee {Sheet.Skill(u.C.Sheet, "melee")} guns {Sheet.Skill(u.C.Sheet, "firearms")} | {string.Join(" ", u.C.Sheet.Perks.Select(p => p.Key + p.Value))}");
            b.Start(all, false, true);
            var st = Arena.Play(b, 40, body == null ? null : (_, u) => { if (u == ours[0]) body.Turn(b, u); }, false);
            var pc = ours[0].C.Sheet;
            body?.Over(ours[0], b);
            return new Result { Won = b.Outcome is "victory" or "fled", Rounds = st.Rounds, Hp = Math.Max(0, pc.Hp) / (double)Sheet.Derived(pc).MaxHp, Down = ours.Count(u => u.C.Sheet.Hp <= 0),
                Cost = 1 - ours.Sum(u => Math.Max(0.0, u.C.Sheet.Hp)) / ours.Sum(u => (double)Sheet.Derived(u.C.Sheet).MaxHp) };
        }

        private static void Stand(GridField f, List<BattleUnit> all, BattleUnit u, double x, double z)
        {
            x = Math.Floor(Math.Max(1, Math.Min(38, x))) + 0.5; z = Math.Floor(Math.Max(1, Math.Min(28, z))) + 0.5;
            for (var r = 0; r < 12; r++)
                for (var a = 0; a < (r == 0 ? 1 : 8 * r); a++)
                {
                    var t = 2 * Math.PI * a / Math.Max(1, 8 * r); var px = Math.Floor(x + r * Math.Cos(t)) + 0.5; var pz = Math.Floor(z + r * Math.Sin(t)) + 0.5;
                    if (px < 1 || pz < 1 || px > 39 || pz > 29 || f.CellAt(GridField.C(px), GridField.C(pz)) != GridField.Open || all.Any(o => o != u && Math.Abs(o.PX - px) < 0.9 && Math.Abs(o.PZ - pz) < 0.9)) continue;
                    u.Place(px, pz); return;
                }
            u.Place(x, z);
        }

        // ---- the report

        private static string Report(int seeds, string difficulty, string only, out List<(Group G, double Win, double Rounds, double Hp, double Down, double Cost)> rows)
        {
            ContentFixture.Db(); Arena.Kit();
            var builds = ContentFixture.Db().Table("builds")["reference"].OfType<JObject>().ToList();
            var kits = builds.ToDictionary(b => (string)b["id"], b => EconomyTests.Kits((string)b["id"], 1));
            var text = new StringBuilder(); rows = new();
            text.AppendLine($"{difficulty}: {"",-30}{"lvl",4}{"them",6}{"(levels)",9}{"won",6}{"rounds",8}{"hp left",9}{"down",6}{"cost",6}  by build");
            foreach (var g in Fights().Where(g => only == null || g.Key.Contains(only)))
            {
                var by = new Dictionary<string, List<Result>>(); var n = 0;
                foreach (var b in builds)
                {
                    var id = (string)b["id"]; var kit = kits[id].FirstOrDefault(k => k.Map == g.Map && k.Act == g.Act) ?? kits[id].Last(k => k.Act == g.Act);
                    by[id] = new List<Result>();
                    for (var s = 0; s < seeds; s++) by[id].Add(Play(g, b, kit, n++, difficulty));
                }
                var all = by.Values.SelectMany(x => x).ToList();
                var row = (g, all.Average(r => r.Won ? 1.0 : 0), all.Average(r => r.Rounds), all.Where(r => r.Won).Select(r => r.Hp).DefaultIfEmpty(0).Average(), all.Average(r => r.Down), all.Average(r => r.Cost));
                rows.Add(row);
                text.AppendLine($"{g.Key,-38}{g.Level,4}{g.Them.Count + (g.With.Count > 0 ? "-" + g.With.Count : ""),6}{g.Them.Min(t => t.Def.Level) + "-" + g.Them.Max(t => t.Def.Level),9}{row.Item2,6:0%}{row.Item3,8:0.0}{row.Item4,9:0%}{row.Item5,6:0.0}{row.Item6,6:0%}  "
                    + string.Join(" ", by.Select(kv => $"{kv.Key.Substring(0, 3)} {kv.Value.Average(r => r.Won ? 100 : 0):0}")));
            }
            return text.ToString();
        }

#if UNITY_5_3_OR_NEWER
        [Timeout(3600000)]   // (plays whole games or fights: past the editor's 180 s on a GitHub runner, 2026-12-28; no check rests on its time)
#endif
        [Test, Category("Heavy")]
        public void EveryStoryFightAtTheLevelItIsMet()
        {
            var seeds = int.TryParse(Environment.GetEnvironmentVariable("FIGHT_SEEDS"), out var n) ? n : 2;
            var clock = Stopwatch.StartNew(); var text = ""; List<(Group G, double Win, double Rounds, double Hp, double Down, double Cost)> rows = null;
            foreach (var d in (Environment.GetEnvironmentVariable("FIGHT_DIFFICULTY") ?? "normal").Split(',')) text += Report(seeds, d, Environment.GetEnvironmentVariable("FIGHT_ONLY"), out rows) + "\n";
            text += $"{clock.Elapsed.TotalSeconds:0} s";
            TestContext.Out.WriteLine(text);
            if (Environment.GetEnvironmentVariable("FIGHT_REPORT") is string to && to != "") File.WriteAllText(to, text);
            if (Environment.GetEnvironmentVariable("FIGHT_ONLY") != null || (Environment.GetEnvironmentVariable("FIGHT_DIFFICULTY") ?? "normal") != "normal") return;
            // nobody plays it for them, so the odds of a player who thinks and carries more are better than these
            var wrong = rows.Where(x => x.Win < (x.G.Them.Count >= 4 ? 0.25 : 0.5) - (x.G.Level <= 3 ? 0.25 : 0)).Select(x => $"{x.G.Key} is won {x.Win:0%}").Concat(rows.Where(x => x.Rounds > 30).Select(x => $"{x.G.Key} takes {x.Rounds:0} rounds")).ToList();
            Assert.That(wrong, Is.Empty, text);
            // the late world is as dangerous as the first valley: its larger fights cost a party a good part of its health
            var late = rows.Where(x => x.G.Level >= 12 && x.G.Them.Count >= 3).ToList();
            Assert.That(late.Average(x => x.Cost), Is.InRange(0.12, 0.45), text); Assert.That(rows.Average(x => x.Rounds), Is.InRange(5, 12), text);
        }
    }
}
