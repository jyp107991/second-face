using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core;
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
    /// The economy simulation (A2.4, `npm run econ`): a playthrough's money, start to finish, by the game's own prices, locks,
    /// shelves, purses, jobs, ruins and lodgings. Someone of one of the reference builds goes through every place in the story's
    /// order: picks what locks they can, sells what they do not need (a purse is finite, a glut is a glut), takes some of the
    /// work, searches some of the ruins, fights some of the people, eats, drinks, shoots, mends, and buys the next thing up
    /// when it does not empty the purse. What a player does of what they could do is <see cref="Habits"/>, the one part of this that is an
    /// assumption; everything else is content and rules. DESIGN §5.2 says what should be left at each point.
    /// </summary>
    public class EconomyTests
    {
        /// <summary>No run's jobs left in the registries for the tests of the written content.</summary>
        [TearDown] public void Clean() => Jobs.Register(States.NewGame("shale", 1, 1));

        /// <summary>What a typical player does (the only guesses here, all in one place).</summary>
        private static class Habits
        {
            /// <summary>Rewards somebody offers that are taken (small ones), and of the four-figure sums (they are prices for a conscience).</summary>
            public const double Rewards = 0.5, Bribed = 0.12;
            /// <summary>The ways through that cost money that are paid for, when they are under this share of the purse.</summary>
            public const double Pays = 0.18, PaysUpTo = 0.25;
            /// <summary>Papers taken at each board a visit; jobs that come good; ruins of a region searched; people in them fought.</summary>
            public const double Papers = 1.4, JobsDone = 0.85, Ruins = 0.4, RuinFights = 0.3;
            /// <summary>Groups that could turn on you that do: the lawless ones, and whoever a place belongs to.</summary>
            public const double Fights = 0.5, Crossed = 0.15;
            public static readonly HashSet<string> Owners = new() { "tollmen", "wardens", "concern", "tenured", "gilt", "choir", "neutral", "west_halt", "rig_crew" };
            /// <summary>Of what is not nailed down, how much is found.</summary>
            public const double Found = 0.85;
            /// <summary>Rounds, bandages and wear a fight costs, the party's together (ThousandsOfFights' medians, rounded).</summary>
            public const int Rounds = 22, Bandages = 2; public const double Wear = 0.12;
            /// <summary>Of the fallen's things, what is worth picking up (Tolls a kilogram; rounds and what is eaten or drunk always are), and how
            /// much of a magazine they had fired.</summary>
            public const double WorthIt = 6, Fired = 0.5;
            /// <summary>Nights a place takes (with the road to it).</summary>
            public const double Nights = 1.6;
            /// <summary>The next thing up is bought when it costs under this share of the purse.</summary>
            public const double Splash = 0.6;
            /// <summary>People to arm besides yourself, and the share of the purse that goes on something better for one of them.</summary>
            public const int Company = 2; public const double Treat = 0.25;
        }

        private static readonly (string Point, int Level, string[] Maps, int Low, int High)[] Route =
        {
            ("Leave Cistern", 2, new[] { "cistern9" }, 0, 20),
            ("End Chapter One", 4, new[] { "c9_mouth", "shale", "orchard", "windpumps", "saltpan", "overpass" }, 150, 400),
            ("End Act 1", 9, new[] { "drywells", "signalhill", "wheel", "tollhouse", "ninebridge", "openfield", "sump", "cistern4" }, 800, 1500),
            ("Mid Act 2", 14, new[] { "rc_fourways", "rc_halt_w", "rc_halt_e", "rc_yard", "rc_kettle", "md_ring", "md_precinct", "md_market", "md_sink", "md_stacks", "md_stacks_9", "md_stacks_roof", "md_lantern", "md_bridgeward", "md_docks" }, 2000, 4000),
            ("End Act 2", 20, new[] { "ds_stilts", "ds_rigs", "ds_rig_leg", "ds_terminal", "tm_pit", "tm_level", "hs_skirts", "hs_six", "nw_sawtown", "nw_dam", "nw_gallery", "nw_landing", "an_spindle", "an_kelso", "an_hall", "an_pemberton", "md_crown", "hc_terrace", "hc_clinic" }, 0, 0),
            ("Act 3", 24, new[] { "md_market", "md_spire", "md_spire_top", "md_vault", "hc_board", "hc_works" }, 5000, 9000),
        };

        private sealed class Run
        {
            public GameState G; public ReferenceBuild Build; public Rng Rng; public Random R;
            /// <summary>Habits of this player's own, for the lines under the table: papers taken a visit, whether a weapon is ever sold, and
            /// whether what somebody keeps is taken like the rest.</summary>
            public double Papers = Habits.Papers; public bool SellsWeapons = true, Steals = true;
            public readonly Dictionary<string, double> In = new(), Out = new();
            public readonly List<(int Purse, int Kit, Dictionary<string, double> In, Dictionary<string, double> Out)> At = new();
            public readonly HashSet<string> Chrome = new(); public readonly List<string> Bought = new();
            public readonly HashSet<string> Been = new();
            /// <summary>What is in the bags on the way into each place (<see cref="Kits"/>).</summary>
            public readonly List<Kit> Kits = new();
            /// <summary>The guns and blades in the bag that were taken from the fallen (their sales count as the fallen's).</summary>
            public readonly HashSet<ItemInst> Theirs = new();
            public double Wear; public int Day => Clock.DayOf(G.Minutes);
            public Inventory Inv => G.Pc.Inventory;
            public void Got(string why, double n) { if (n > 0) In[why] = (In.TryGetValue(why, out var w) ? w : 0) + n; }
            public bool Pay(string why, int n)
            {
                if (n <= 0) return true;
                if (Inv.Tolls < n) return false;
                Inv.Tolls -= n; Out[why] = (Out.TryGetValue(why, out var w) ? w : 0) + n; return true;
            }
        }

        // ---- who is playing

        private sealed class ReferenceBuild { public string Id; public Dictionary<string, int> Attrs; public List<string> Tagged, Also; }
        private static List<ReferenceBuild> Builds() => ContentFixture.Db().Table("builds")["reference"].ToObject<List<ReferenceBuild>>();

        private static void Grow(Run r, int level)
        {
            // (six points a level into three tagged skills and two others: what the reference builds do)
            var s = r.G.Pc.Sheet;
            foreach (var k in Sheet.Skills(s).Keys.ToList()) s.SkillBought[k] = 0;
            foreach (var k in r.Build.Tagged) s.SkillBought[k] = 15 + 3 * level;
            foreach (var k in r.Build.Also) s.SkillBought[k] = 2 * level;
        }

        /// <summary>Who is there in this part of the story (Act 3 puts its own people in places the player knew before).</summary>
        private static List<NpcPlacement> People(string map, bool last) =>
            (Registry.Maps[map].Npcs ?? new List<NpcPlacement>()).Where(p => last || !(p.Def.StartsWith("npc_a3_") || p.If != null && p.If.ToString().Contains("a3"))).ToList();

        // ---- what is found

        private static void Loot(Run r, IEnumerable<ItemInst> items, int tolls)
        {
            r.Inv.Tolls += tolls; r.Got("found", tolls);
            foreach (var i in items) Inv.AddItem(r.Inv, i);
        }

        private static readonly Dictionary<string, Dictionary<string, string>> _whose = new();
        /// <summary>The containers of a place that somebody keeps, as the game has it (taking from one is theft).</summary>
        private static Dictionary<string, string> Whose(string place) =>
            _whose.TryGetValue(place, out var o) ? o : _whose[place] = Owners.Of(Registry.Maps[place], PlacePlan.Build(Registry.Maps[place]));

        private static void Search(Run r, string place, Dictionary<string, ContainerDef> holds)
        {
            if (holds == null) return;
            foreach (var kv in holds)
            {
                if (r.R.NextDouble() > Habits.Found || !r.Steals && Whose(place).ContainsKey(kv.Key)) continue;
                Opened o = null;
                for (var tries = 0; tries < 2 && (o == null || !o.Open); tries++) o = Containers.Open(r.G, place, kv.Key, kv.Value, r.Rng);
                if (!o.Open) continue;
                var t = o.Inv.Tolls; Loot(r, o.Inv.Items.ToList(), t); o.Inv.Items.Clear(); o.Inv.Tolls = 0;
            }
        }

        /// <summary>The fight's over and the fallen are searched, by the game's own rules for what is on them (<see cref="Fallen"/>): the money, and of
        /// the things what is worth its weight, the best for its weight first, up to what the party can carry.</summary>
        private static void Take(Run r, string map, IReadOnlyList<NpcDef> them)
        {
            foreach (var n in them)
            {
                var left = NpcStats.Build(n).inv;
                foreach (var gun in left.Equipped.Values.Where(i => i.Loaded > 0)) gun.Loaded = (int)(gun.Loaded * (1 - Habits.Fired));
                Fallen.Fell(r.G, n, left, map, 0, 0, 0);
            }
            var carry = Sheet.Derived(r.G.Pc.Sheet).Carry * (1 + Habits.Company);
            double PerKilo(ItemInst i) => Worth(i) / Math.Max(0.05, Items.Def(i.Def).Weight);
            foreach (var f in Fallen.Left(r.G))
            {
                var inv = r.G.Containers[f.Key];
                r.Inv.Tolls += inv.Tolls; r.Got("the fallen", inv.Tolls); inv.Tolls = 0;
            }
            foreach (var (inv, i) in Fallen.Left(r.G).Select(f => r.G.Containers[f.Key]).SelectMany(v => v.Items.Select(i => (v, i))).OrderByDescending(x => PerKilo(x.i)).ToList())
            {
                if (Kind(i) is "weapon" or "armor" && PerKilo(i) < Habits.WorthIt || Inv.TotalWeight(r.Inv) + Items.Def(i.Def).Weight * i.Qty > carry) continue;
                inv.Items.Remove(i); Inv.AddItem(r.Inv, i);
                if (Kind(i) == "weapon" && !Items.IsStackable(Items.Def(i.Def))) r.Theirs.Add(r.Inv.Items[^1]);
            }
            Fallen.Renewed(r.G, map);   // (nobody comes back for the rest)
        }

        private static void Fight(Run r, string map, IReadOnlyList<NpcDef> them)
        {
            Take(r, map, them);
            // (each of the party shoots what they carry; whoever swings something shoots nothing)
            foreach (var gun in Kept(r).Keys.Where(i => Kind(i) == "weapon").ToList())
                if (Items.Def(gun.Def).Weapon.Ammo is string ammo) Use(r, "a_" + ammo, Habits.Rounds / (1 + Habits.Company), "ammunition");
            Use(r, "c_bandage", Habits.Bandages, "healing");
            r.Wear += Habits.Wear;
        }

        /// <summary>Uses up what is carried, and buys the rest at what a shop asks.</summary>
        private static void Use(Run r, string item, int n, string why)
        {
            n -= Inv.RemoveItem(r.Inv, item, n);
            if (n > 0) r.Pay(why, Math.Min(r.Inv.Tolls, n * Math.Max(1, Barter.BuyPrice(Math.Max(1, (int)Math.Ceiling((double)Items.Def(item).Value)), Ctx(r, null, null)))));
        }

        private static PriceContext Ctx(Run r, MerchantDef def, string settlement) =>
            Barter.Context(r.G, def ?? new MerchantDef { Markup = 1.4 }, settlement);

        // ---- what is carried and sold

        private static double Worth(ItemInst i) => Inv.ItemValue(i) / (double)Math.Max(1, i.Qty);
        private static ItemInst Best(Run r, string kind) => r.Inv.Items.Where(i => Kind(i) == kind && Wanted(r, i)).OrderByDescending(Worth).FirstOrDefault();
        private static string Kind(ItemInst i) { var d = Items.Def(i.Def); return d.Weapon != null ? "weapon" : d.Armor != null ? "armor" : d.Category; }
        private static bool Wanted(Run r, ItemInst i) { var w = Items.Def(i.Def).Weapon; return w == null || r.Build.Tagged.Contains(w.Skill) || r.Build.Tagged.Contains("melee") == (w.Skill == "melee"); }

        /// <summary>What stays in the bags: the best for each of the party, a few of what is used, nothing that is only money.</summary>
        private static Dictionary<ItemInst, int> Kept(Run r)
        {
            var keep = new Dictionary<ItemInst, int>();
            foreach (var kind in new[] { "weapon", "armor" })
                foreach (var i in r.Inv.Items.Where(i => Kind(i) == kind && (kind != "armor" || true)).OrderByDescending(i => Wanted(r, i) ? 1 : 0).ThenByDescending(Worth).Take(kind == "weapon" ? 1 + Habits.Company : 2 * (1 + Habits.Company))) keep[i] = 1;
            var ammo = keep.Keys.Select(i => Items.Def(i.Def).Weapon?.Ammo).Where(a => a != null).Select(a => "a_" + a).ToHashSet();
            foreach (var i in r.Inv.Items)
            {
                var d = Items.Def(i.Def);
                if (d.Category is "key" or "note") keep[i] = i.Qty;
                else if (d.Category == "ammo" && ammo.Contains(i.Def)) keep[i] = Math.Min(i.Qty, 120);
                else if (d.Category == "consumable") keep[i] = Math.Min(i.Qty, i.Def is "c_water" or "c_bandage" ? 8 : 3);
                else if (d.Category == "tool") keep[i] = Math.Min(i.Qty, i.Def == "t_repair" ? 2 : 1);
            }
            return keep;
        }

        private static void Sell(Run r, string map)
        {
            var m = Registry.Maps[map];
            foreach (var p in m.Npcs ?? new List<NpcPlacement>())
            {
                if (!Registry.Npcs.TryGetValue(p.Def, out var n) || n.Merchant == null) continue;
                var ms = Barter.State(r.G.Merchants, p.Def, n.Merchant, r.Day);
                var keep = Kept(r);
                var c = Barter.Context(r.G, n.Merchant, m.Settlement, ms);
                foreach (var i in r.Inv.Items.OrderByDescending(Worth).ToList())
                {
                    var spare = i.Qty - (keep.TryGetValue(i, out var k) ? k : 0);
                    if (spare <= 0 || Worth(i) <= 0 || !Barter.MerchantBuys(n.Merchant, i.Def) || !r.SellsWeapons && Kind(i) == "weapon") continue;
                    var before = r.Inv.Tolls; var at = r.Inv.Items.IndexOf(i);
                    // (as many as they can pay for; a dozen of a kind is where a person stops)
                    for (var q = Math.Min(spare, i.Def.StartsWith("a_") ? 60 : 12); q > 0; q /= 2)
                        if (Barter.Execute(r.Inv, ms, n.Merchant, new Deal { Sell = { new DealLine { Index = at, Qty = q } } }, c, r.Day).Ok) break;
                    r.Got(r.Theirs.Contains(i) ? "the fallen" : "sales", r.Inv.Tolls - before);
                }
            }
        }

        private static void Buy(Run r, string map)
        {
            var m = Registry.Maps[map];
            foreach (var p in m.Npcs ?? new List<NpcPlacement>())
            {
                if (!Registry.Npcs.TryGetValue(p.Def, out var n)) continue;
                if (n.Merchant != null)
                {
                    var ms = Barter.State(r.G.Merchants, p.Def, n.Merchant, r.Day);
                    var c = Barter.Context(r.G, n.Merchant, m.Settlement, ms);
                    foreach (var i in ms.Inv.Items.Where(i => Kind(i) is "weapon" or "armor" && Wanted(r, i)).OrderByDescending(Worth).ToList())
                    {
                        var price = Barter.BuyPrice(Inv.ItemValue(i), c);
                        // (armour is a piece a slot: a hat is no better than a coat)
                        var have = r.Inv.Items.Where(x => Kind(x) == Kind(i) && Wanted(r, x) && Items.Def(x.Def).Armor?.Slot == Items.Def(i.Def).Armor?.Slot).Select(Worth).OrderByDescending(x => x).ToList();
                        bool Better(int whose) => Worth(i) >= (whose < have.Count ? have[whose] : 0) * 1.4 + 15;
                        if (!(Better(0) && price <= r.Inv.Tolls * Habits.Splash) && !(Better(Habits.Company) && price <= r.Inv.Tolls * Habits.Treat)) continue;
                        var had = r.Inv.Tolls;
                        if (!Barter.Execute(r.Inv, ms, n.Merchant, new Deal { Buy = { new DealLine { Index = ms.Inv.Items.IndexOf(i), Qty = 1 } } }, c, r.Day).Ok) continue;
                        r.Out["gear"] = (r.Out.TryGetValue("gear", out var g) ? g : 0) + had - r.Inv.Tolls; r.Bought.Add(i.Def);
                        break;
                    }
                }
                if (n.Surgeon != null)
                    foreach (var id in n.Surgeon.Stock)
                    {
                        if (r.Chrome.Contains(id) || !Registry.Chrome.TryGetValue(id, out var ch)) continue;
                        var boxed = "ci_" + id; if (!Items.Has(boxed)) continue;
                        var price = Barter.BuyPrice((int)Items.Def(boxed).Value, Ctx(r, null, m.Settlement)) + Surgery.FitFee(n, ch);
                        if (price > r.Inv.Tolls * Habits.Splash || !r.Pay("bionics", price)) continue;
                        r.Chrome.Add(id); r.Bought.Add(id); break;
                    }
            }
        }

        // ---- what is done

        private static IEnumerable<int> Counts(JToken t, string key)
        {
            if (t is JObject o)
            {
                if ((o[key] as JValue)?.Value as string == "tolls") yield return o["count"]?.Type == JTokenType.Integer ? (int)o["count"] : 1;
                foreach (var p in o.Properties()) foreach (var n in Counts(p.Value, key)) yield return n;
            }
            else if (t is JArray a) foreach (var x in a) foreach (var n in Counts(x, key)) yield return n;
        }

        /// <summary>The effects in a conversation that hand the player something that is not money.</summary>
        private static IEnumerable<JObject> Things(JToken t)
        {
            if (t is JObject o)
            {
                if ((o["give"] as JValue)?.Value is string id && id != "tolls" && Items.Has(id) && Items.Def(id).Category is not ("key" or "note" or "quest")) yield return o;
                foreach (var p in o.Properties()) foreach (var x in Things(p.Value)) yield return x;
            }
            else if (t is JArray a) foreach (var x in a) foreach (var y in Things(x)) yield return y;
        }

        private static readonly Dictionary<string, (int[] Give, int[] Take, JObject[] Things)> Money = new();
        private static (int[] Give, int[] Take, JObject[] Things) MoneyIn(string tree)
        {
            if (Money.TryGetValue(tree, out var m)) return m;
            var t = ContentFixture.Db().Table("dialogues")[tree];
            return Money[tree] = t == null ? (new int[0], new int[0], new JObject[0]) : (Counts(t, "give").ToArray(), Counts(t, "take").ToArray(), Things(t).ToArray());
        }

        private static void Talk(Run r, string map, bool last)
        {
            var m = Registry.Maps[map];
            var trees = People(map, last).Select(p => p.Dialogue ?? (Registry.Npcs.TryGetValue(p.Def, out var n) ? n.Dialogue : null))
                .Concat((m.Talk ?? new Dictionary<string, TalkDef>()).Values.Select(t => t.Dialogue)).Where(t => t != null).Distinct();
            foreach (var tree in trees)
            {
                var (give, take, things) = MoneyIn(tree);
                if (give.Length > 0 && r.R.NextDouble() < (give.Max() >= 1000 ? Habits.Bribed : Habits.Rewards)) { var n = give[r.R.Next(give.Length)]; Logic.Apply(new JArray { new JObject { ["give"] = "tolls", ["count"] = n } }, r.G); r.Got("rewards", n); }
                // (the branches of a talk exclude each other: one thing out of all it could hand over)
                if (things.Length > 0 && r.R.NextDouble() < Habits.Rewards) Logic.Apply(new JArray { things[r.R.Next(things.Length)] }, r.G);
                foreach (var n in take) if (r.R.NextDouble() < Habits.Pays && n <= r.Inv.Tolls * Habits.PaysUpTo) r.Pay("fees and favours", n);
            }
        }

        private static void Work(Run r, string settlement)
        {
            if (settlement == null || !Registry.Jobs.Boards.ContainsKey(settlement)) return;
            Jobs.Sync(r.G);
            for (var left = r.Papers; left > 0; left--)
            {
                if (r.R.NextDouble() > left) break;
                var paper = r.G.World.Boards[settlement].Select(n => n.Paper).Where(p => p != null).OrderBy(_ => r.R.Next()).FirstOrDefault();
                if (paper == null || !Jobs.Take(r.G, paper.Id)) break;
                r.G.Minutes += 60 * 14;
                if (r.R.NextDouble() > Habits.JobsDone) continue;
                var results = Jobs.TwistOf(paper).Results.Values.Where(x => x.Pay > 0).ToList();
                if (results.Count == 0) continue;
                var pay = Jobs.PayOf(paper, results[r.R.Next(results.Count)]); r.Inv.Tolls += pay; r.Got("jobs", pay);
                var foes = Jobs.People(paper).Where(n => n.HostileIf != null).ToList();
                if (foes.Count > 0 && r.R.NextDouble() < Habits.Fights) Fight(r, null, foes);
            }
        }

        private static void Ruin(Run r, string region)
        {
            foreach (var s in Registry.Ruins.Sites.Where(s => s.Region == region && !r.G.World.Ruins.ContainsKey(s.Id)).ToList())
            {
                if (r.R.NextDouble() > Habits.Ruins / 2) continue;   // (a region is passed through about twice)
                Ruins.Arrive(r.G, s.Id);
                var there = r.G.World.Ruins[s.Id].Paper;
                if (there != null && r.R.NextDouble() < Habits.RuinFights) { var foes = Jobs.People(there).Where(n => n.HostileIf != null).ToList(); if (foes.Count > 0) Fight(r, s.Id, foes); }
                Search(r, s.Id, Registry.Maps[s.Id].Containers);
                Ruins.Leave(r.G, s.Id);
                r.G.Minutes += 60 * 5;
            }
        }

        private static void Nights(Run r, double n)
        {
            for (; n > 0; n--)
            {
                if (r.R.NextDouble() > n) break;
                r.G.Minutes += 60 * 24;
                Use(r, "c_water", 1, "food and water"); Use(r, "c_jerky", 1, "food and water");
            }
            while (r.Wear >= 0.5) { r.Wear -= 0.5; Use(r, "t_repair", 1, "repairs"); }
        }

        /// <summary>A seed of its own for each player, and for each place they come to: two playthroughs never share their luck, and
        /// something new in one town moves nothing in the next.</summary>
        private static int Seed(string of)
        {
            var h = 2166136261u;
            foreach (var c in of) h = unchecked((h ^ c) * 16777619u);
            return (int)(h & 0x7fffffff);
        }

        private static Run Play(ReferenceBuild build, int seed, Action<Run> habits = null)
        {
            var who = $"{build.Id}/{seed}";
            var g = States.NewGame("cistern9", 1, 1);
            g.RngState = (uint)Seed(who + "/world") + 1; g.World.JobSeed = (uint)Seed(who + "/jobs") + 1;
            g.Merchants ??= new Dictionary<string, MerchantState>();
            g.Pc.Inventory.Items.Clear(); g.Pc.Inventory.Tolls = 0;
            foreach (var a in build.Attrs) g.Pc.Sheet.BaseAttrs[a.Key] = a.Value;
            var r = new Run { G = g, Build = build, Rng = new Rng((uint)Seed(who) + 1), R = new Random(Seed(who)) };
            habits?.Invoke(r);
            string region = null;
            foreach (var act in Route)
            {
                Grow(r, act.Level);
                foreach (var map in act.Maps)
                {
                    var m = Registry.Maps[map];
                    r.Kits.Add(new Kit { Map = map, Act = act.Point, Items = Kept(r).Select(k => { var i = Inv.MakeItem(k.Key.Def, k.Value, k.Key.Cond); return i; }).ToList(), Chrome = r.Chrome.ToList() });
                    r.Rng = new Rng((uint)Seed($"{who}/{map}/{act.Level}") + 1); r.R = new Random(Seed($"{who}/{map}/{act.Level}"));
                    var here = m.Settlement != null && Registry.Settlements.TryGetValue(m.Settlement, out var s) ? s.Region : region;
                    var last = act.Level >= 24; var again = !r.Been.Add(map);
                    Search(r, map, m.Containers);
                    if (!again) Talk(r, map, last);
                    if (!again) foreach (var side in People(map, last).Select(p => p.Def).Distinct().Select(p => new NpcPlacement { Def = p }).Select(p => Registry.Npcs.TryGetValue(p.Def, out var n) ? n : null).Where(n => n?.HostileIf != null).GroupBy(n => n.Team))
                        if (r.R.NextDouble() < (Habits.Owners.Contains(side.Key) ? Habits.Crossed : Habits.Fights)) Fight(r, map, side.Take(5).ToList());
                    if (map != "cistern9")
                    {
                        Work(r, m.Settlement);
                        if (here != null && here != region) Ruin(r, here);
                        region = here;
                        Sell(r, map); Buy(r, map);
                        Nights(r, Habits.Nights);
                    }
                }
                if (region != null) { r.R = new Random(Seed($"{who}/{region}/{act.Level}")); Ruin(r, region); }
                var kit = (int)r.Inv.Items.Where(i => Kind(i) is "weapon" or "armor").Sum(Worth) + r.Chrome.Sum(c => (int)Items.Def("ci_" + c).Value);
                r.At.Add((r.Inv.Tolls, kit, new Dictionary<string, double>(r.In), new Dictionary<string, double>(r.Out)));
            }
            Jobs.Register(States.NewGame("shale", 1, 1)); Ruins.Register(States.NewGame("shale", 1, 1));
            return r;
        }

        /// <summary>What someone carries on the way into a place, as the simulation has it (FightsTests arms the party with it).</summary>
        internal sealed class Kit { public string Map, Act; public List<ItemInst> Items; public List<string> Chrome; }

        /// <summary>One playthrough's bags, place by place in the story's order.</summary>
        internal static List<Kit> Kits(string build, int seed) => Play(Builds().First(b => b.Id == build), seed).Kits;

        private static int Seeds => int.TryParse(Environment.GetEnvironmentVariable("ECON_SEEDS"), out var n) ? n : 48;

        /// <summary>How the medians move with one habit changed (report only: nothing is tuned to it).</summary>
        private static string With(string what, Action<Run> habits)
        {
            var runs = Builds().SelectMany(b => Enumerable.Range(1, Seeds).Select(s => Play(b, s, habits))).ToList();
            return $"{what,-44}" + string.Join("", Enumerable.Range(0, Route.Length).Select(i => $"{At(runs.Select(r => r.At[i].Purse), 0.5),8}"));
        }

        private static List<Run> _runs;
        private static List<Run> Runs()
        {
            if (_runs != null) return _runs;
            ContentFixture.Db();
            _runs = new List<Run>();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            foreach (var b in Builds()) for (var s = 1; s <= Seeds; s++) _runs.Add(Play(b, s));
            TestContext.Out.WriteLine($"{_runs.Count} playthroughs in {clock.Elapsed.TotalSeconds:0.0} s");
            return _runs;
        }

        private static int At(IEnumerable<int> v, double q) { var a = v.OrderBy(x => x).ToList(); return a[Math.Min(a.Count - 1, (int)(q * a.Count))]; }

        private static string Report(List<Run> runs)
        {
            var b = new StringBuilder();
            b.AppendLine($"{"",-17}{"target",13}{"10%",8}{"median",8}{"90%",8}{"kit",8}   in and out since the last point");
            for (var i = 0; i < Route.Length; i++)
            {
                var purse = runs.Select(r => r.At[i].Purse).ToList();
                string Flows(Func<Run, int, Dictionary<string, double>> of) => string.Join(", ", runs.SelectMany(r => of(r, i).Keys).Distinct()
                    .Select(k => (k, n: runs.Average(r => (of(r, i).TryGetValue(k, out var v) ? v : 0) - (i > 0 && of(r, i - 1).TryGetValue(k, out var w) ? w : 0)))).OrderByDescending(x => x.n).Where(x => x.n >= 1).Select(x => $"{x.k} {x.n:0}"));
                b.AppendLine($"{Route[i].Point,-17}{(Route[i].High > 0 ? Route[i].Low + "-" + Route[i].High : "(none set)"),13}{At(purse, 0.1),8}{At(purse, 0.5),8}{At(purse, 0.9),8}{At(runs.Select(r => r.At[i].Kit), 0.5),8}   + {Flows((r, k) => r.At[k].In)}");
                b.AppendLine($"{"",-65}- {Flows((r, k) => r.At[k].Out)}");
            }
            foreach (var g in runs.GroupBy(r => r.Build.Id)) b.AppendLine($"{g.Key,-16} " + string.Join(" ", Enumerable.Range(0, Route.Length).Select(i => $"{At(g.Select(r => r.At[i].Purse), 0.5),7}")) + $"   bought {g.Average(r => r.Bought.Count):0.0} things ({string.Join(", ", g.SelectMany(r => r.Bought).GroupBy(x => x).OrderByDescending(x => x.Count()).Take(6).Select(x => x.Key))})");
            return b.ToString();
        }

#if UNITY_5_3_OR_NEWER
        [Timeout(3600000)]   // (plays whole games or fights: past the editor's 180 s on a GitHub runner, 2026-12-28; no check rests on its time)
#endif
        [Test]
        public void ThePurseGrowsAsItShould()
        {
            var runs = Runs();
            var report = Report(runs);
            TestContext.Out.WriteLine(report);
            var to = Environment.GetEnvironmentVariable("ECON_REPORT");
            if (!string.IsNullOrEmpty(to))
                File.WriteAllText(to, report + "\nThe medians with one habit changed (nothing is tuned to these):\n"
                    + $"{"as above",-44}" + string.Join("", Enumerable.Range(0, Route.Length).Select(i => $"{At(runs.Select(r => r.At[i].Purse), 0.5),8}")) + "\n"
                    + With("a third fewer papers taken", r => r.Papers *= 2 / 3.0) + "\n" + With("never sells a weapon", r => r.SellsWeapons = false) + "\n"
                    + With("never takes from what somebody keeps", r => r.Steals = false) + "\n");
            var off = new List<string>();
            for (var i = 0; i < Route.Length; i++)
            {
                var purse = At(runs.Select(r => r.At[i].Purse), 0.5);
                if (Route[i].High > 0 && (purse < Route[i].Low || purse > Route[i].High)) off.Add($"{Route[i].Point}: {purse:0} (wanted {Route[i].Low} to {Route[i].High})");
            }
            Assert.That(off, Is.Empty, string.Join("; ", off));
        }
    }
}
