using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Dialogue;
using SecondFace.Core.Inventory;
using SecondFace.Core.Npc;
using SecondFace.Core.Quest;
using SecondFace.Core.State;
using SecondFace.Core.Stats;

namespace SecondFace.Core.World
{
    /// <summary>What an old debt gives and asks (<c>old_debts</c>): more to set out with than anybody else has, and, once the player
    /// is somebody (from <see cref="From"/>), two people on a road who want it back. They are met, not awaited: nothing runs out,
    /// and whoever goes round them meets them another time. Paid, talked down or refused, it is settled for good. They and their
    /// conversation are built as a job's are (<see cref="Jobs"/>), so the road, the fight and the saves know nothing special of them.</summary>
    public static class Debts
    {
        public const int From = 5, Owed = 150, TalkDc = 45;
        /// <summary>How often they are on a road the player takes, until they have been met.</summary>
        public const double Chance = 0.35;
        public const string Encounter = "re_debt", Tree = "d_debt";
        private const string Met = "debt.met", Fight = "debt.fight", Level = "debt.level";
        private static readonly string[] Who = { "npc_debt_1", "npc_debt_2" };

        /// <summary>What was lent.</summary>
        public static readonly (string Item, int Count)[] Lent = { ("tolls", 40), ("c_knitkit", 1), ("c_water", 2), ("c_jerky", 2) };

        /// <summary>At the start of a game, on top of what everybody starts with.</summary>
        public static void Start(GameState g)
        {
            if (!Sheet.HasFlag(g.Pc.Sheet, "old_debts")) return;
            foreach (var (item, n) in Lent) if (item == "tolls") g.Pc.Inventory.Tolls += n; else if (Items.Has(item)) Inv.AddItem(g.Pc.Inventory, Inv.MakeItem(item, n));
        }

        /// <summary>Puts them among the game's people, or takes another game's out. Call when a game begins or is loaded, with the
        /// interface's words (<c>debt.*</c>).</summary>
        public static void Register(GameState g, Func<string, object[], string> words)
        {
            foreach (var id in Who) Registry.Npcs.Remove(id);
            Registry.Dialogues.Remove(Tree); Registry.RoadEncounters.Remove(Encounter);
            if (!Sheet.HasFlag(g.Pc.Sheet, "old_debts") || Registry.Jobs == null) return;
            var they = People(g);
            string W(string key, params object[] a) => words("debt." + key, a);
            var name = they[0].Name;
            JObject Has(int n) => new() { ["item"] = "tolls", ["count"] = n };
            JArray Pays(int n) => new() { new JObject { ["take"] = "tolls", ["count"] = n } };
            var pay = new OptionDef { Id = "debt_pay", Text = W("pay", Owed), If = Has(Owed), Effects = Pays(Owed), Next = "paid" };
            var refuse = new OptionDef { Id = "debt_refuse", Text = W("refuse"), Exit = true, Effects = new JArray { new JObject { ["set"] = Fight }, new JObject { ["event"] = "combat" } } };
            NodeDef Page(string text, params OptionDef[] o) => new() { Text = text, Again = text, Options = o.ToList() };
            Registry.Dialogues[Tree] = new DialogueDef
            {
                Id = Tree, Owner = Who[0], Start = new List<StartDef> { new() { Node = "met", If = new JObject { ["not"] = new JObject { ["flag"] = Met } } }, new() { Node = "over" } },
                Nodes = new Dictionary<string, NodeDef>
                {
                    ["met"] = new()
                    {
                        Text = W("met", name, Owed), Again = W("firm", name), Effects = new JArray { new JObject { ["set"] = Met } },
                        Options = new List<OptionDef>
                        {
                            pay,
                            new() { Id = "debt_half", Text = W("half"), If = Has(Owed / 2), Check = new CheckDef { Skill = "speech", Dc = TalkDc }, Effects = Pays(Owed / 2), Next = "halved", Fail = "firm" },
                            refuse,
                        },
                    },
                    ["firm"] = Page(W("firm", name), pay, refuse),
                    ["paid"] = Page(W("paid", name), new OptionDef { Text = W("leave"), Exit = true }),
                    ["halved"] = Page(W("halved", name), new OptionDef { Text = W("leave"), Exit = true }),
                    ["over"] = Page(W("over", name), new OptionDef { Text = W("leave"), Exit = true }),
                },
            };
            Registry.RoadEncounters[Encounter] = new RoadEncounterDef
            {
                // (never by the road's own dice: On puts them there)
                Id = Encounter, Weight = 0, If = new JObject { ["not"] = new JObject { ["flag"] = Met } }, Map = Jobs.MapOf(null, "track"), Dialogue = Tree,
                Npcs = Who.Select((id, i) => new EncounterNpc { Def = id, Spot = i == 0 ? "ahead" : "ahead2", Dialogue = Tree }).ToList(),
            };
        }

        /// <summary>Whether they are on this road (null: not), at the player's own level the first time they are.</summary>
        public static RoadEncounterDef On(GameState g, WorldMap m, TripLeg leg, Rng rng)
        {
            if (leg.Ride || g.Pc.Sheet.Level < From || g.FlagTruthy(Met) || !Sheet.HasFlag(g.Pc.Sheet, "old_debts")) return null;
            if (!Registry.RoadEncounters.TryGetValue(Encounter, out var e) || !rng.Chance(Chance)) return null;
            if (g.Flag(Level) is not double) { g.SetFlag(Level, (double)g.Pc.Sheet.Level); People(g); }
            var road = m.Routes.Find(r => (r.A == leg.From && r.B == leg.To) || (r.A == leg.To && r.B == leg.From));
            e.Map = Jobs.MapOf(m.Locations.TryGetValue(leg.From, out var from) ? from.Region : null, road?.Terrain ?? "track");
            return e;
        }

        /// <summary>The two of them, the same two in the same game whenever it is asked.</summary>
        private static List<NpcDef> People(GameState g)
        {
            g.World.JobSeed ??= Jobs.SeedOf(g.RngState, g.Pc.Sheet.Name ?? "", "jobs");
            var rng = new Rng(Jobs.SeedOf(g.World.JobSeed, "debt"));
            var level = g.Flag(Level) is double l ? (int)l : Math.Max(From, g.Pc.Sheet.Level);
            var names = new HashSet<string>(Extras.CastNames());
            var made = new List<NpcDef>();
            foreach (var id in Who)
            {
                var p = Jobs.Person(new JobPersonDef { Role = "raider", Ages = new[] { 26, 46 }, Fights = true }, level, names, new Rng(Jobs.SeedOf(rng.Int(0, 1 << 20), id)));
                var n = Jobs.Def(p, id, "debt", new JObject { ["flag"] = Fight });
                n.Dialogue = Tree;
                Registry.Npcs[id] = n;
                made.Add(n);
            }
            return made;
        }
    }
}
