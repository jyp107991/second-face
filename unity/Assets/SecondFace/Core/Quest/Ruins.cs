using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Dialogue;
using SecondFace.Core.Inventory;
using SecondFace.Core.Scene;
using SecondFace.Core.State;
using SecondFace.Core.World;

namespace SecondFace.Core.Quest
{
    /// <summary>
    /// The empty places by the roads (P12, DESIGN §5.2). A ruin's building is the content's; who has got there first, what
    /// is left in its containers and the one thing it has to say are rolled the first time the player comes to it, from
    /// the game's own seed, and kept. Salvage is worth what the region's band says and never more. A ruin the player has
    /// been through is worth another look some weeks later, for about half as much each time: enough to live on, never a
    /// trade. What the player leaves in one is never touched, and somebody they have not finished with waits.
    /// </summary>
    public static class Ruins
    {
        /// <summary>The <see cref="JobPaper.Template"/> of whoever is in a ruin, and of what the place has to say.</summary>
        public const string Kind = "ruin", FindKind = "find";
        public const string Prefix = "ruin_";

        private static RuinsDef Defs => Registry.Ruins;
        public static RuinSiteDef Site(string id) => Defs.Sites.Find(s => s.Id == id);
        public static RuinTenantDef TenantOf(JobPaper p) => Defs.Tenants.Find(t => t.Id == p.Twist);
        public static string FindTree(string site) => "d_find_" + site;

        /// <summary>The player has come to a ruin: whatever is not there yet is rolled, and its people and talk are put in the
        /// registries. Call before the place's people and containers are set up. True when anything in it changed.</summary>
        public static bool Arrive(GameState g, string site)
        {
            var def = Site(site);
            if (def == null) return false;
            if (!g.World.Ruins.TryGetValue(site, out var r)) g.World.Ruins[site] = r = new RuinState();
            var today = Clock.DayOf(g.Minutes);
            var due = r.Count == 0 || (r.Left is int left && today - left >= Defs.RefillDays && Worth(g, site) * 2 <= r.Put);
            if (due) Fill(g, def, r);
            Register(g);
            return due;
        }

        /// <summary>The player has gone from it.</summary>
        public static void Leave(GameState g, string site)
        {
            if (g.World.Ruins.TryGetValue(site, out var r)) r.Left = Clock.DayOf(g.Minutes);
        }

        /// <summary>What is in a ruin's containers now, tolls' worth.</summary>
        public static int Worth(GameState g, string site)
        {
            var sum = 0.0;
            foreach (var h in Defs.Maps[site].Holds.Keys)
                if (g.Containers.TryGetValue(Containers.Key(site, h), out var inv)) sum += inv.Tolls + inv.Items.Sum(i => Items.Def(i.Def).Value * i.Qty);
            return (int)Math.Round(sum);
        }

        private static void Fill(GameState g, RuinSiteDef def, RuinState r)
        {
            World.Fallen.Renewed(g, def.Id);
            g.World.JobSeed ??= Jobs.SeedOf(g.RngState, g.Pc.Sheet.Name ?? "", "jobs");
            var rng = new Rng(Jobs.SeedOf(g.World.JobSeed, def.Id, r.Count));
            var band = Defs.Bands[def.Region];
            var map = Defs.Maps[def.Id];
            var ends = def.Road.Split('-');
            var names = new HashSet<string>(Npc.Extras.CastNames());
            var papers = g.World.Jobs.Values.Concat(g.World.Boards.Values.SelectMany(b => b).Where(n => n.Paper != null).Select(n => n.Paper))
                .Concat(g.World.Ruins.Values.SelectMany(s => new[] { s.Paper, s.Find }).Where(p => p != null)).ToList();
            foreach (var p in papers) foreach (var who in p.People.Values) names.Add(who.Name);

            JobPaper Paper(string id, string kind, string twist, Dictionary<string, JobPersonDef> people, Dictionary<string, List<string>> words)
            {
                var p = new JobPaper { Id = id, Template = kind, Twist = twist, From = def.Id, Region = def.Region, Pay = Math.Max(2, (int)Math.Round(0.35 * rng.Range(band.Worth[0], band.Worth[1]))), Xp = band.Xp };
                foreach (var kv in people) p.People[kv.Key] = Jobs.Person(kv.Value, band.Level, names, rng);
                if (words != null) foreach (var kv in words) p.Words[kv.Key] = rng.Pick(kv.Value);
                // (the nearer end of its road, and the other)
                var near = def.Along < 0.5 ? 0 : 1;
                p.Words["ruin"] = def.Name;
                p.Words["place"] = Place(ends[near], ends[1 - near]);
                p.Words["far"] = Place(ends[1 - near], ends[near]);
                foreach (var k in p.Words.Keys.ToList()) p.Words[k] = Jobs.Fill(p.Words[k], p);
                return p;
            }

            // whoever is there: the same people if the player never finished with them
            // (or killed them all where no scene of theirs says what follows)
            if (r.Paper == null || GameState.Truthy(g.Flag(Jobs.Flag(r.Paper.Id))) || r.Paper.People.Count > 0 && r.Paper.People.Keys.All(who => Npc.Deaths.Is(g, Jobs.PersonId(r.Paper, who))))
            {
                r.Paper = null;
                var fits = Defs.Tenants.Where(t => (t.Regions == null || t.Regions.Contains(def.Region)) && (t.Plans == null || t.Plans.Contains(map.Plan))).ToList();
                if (!rng.Chance(Defs.Empty) && fits.Count > 0)
                {
                    var t = Jobs.Weighted(fits, x => x.Weight * Math.Pow(0.15, papers.Count(p => p.Template == Kind && p.Twist == x.Id)), rng);
                    r.Paper = Paper($"{def.Id}_{r.Count}", Kind, t.Id, t.People, t.Words);
                }
            }
            if (r.Find == null)
            {
                var fits = Defs.Finds.Where(f => f.Plans.Contains(map.Plan)).ToList();
                var f = Jobs.Weighted(fits, x => Math.Pow(0.02, papers.Count(p => p.Template == FindKind && p.Twist == x.Id)), rng);
                r.Find = Paper(def.Id + "_find", FindKind, f.Id, f.People, f.Words);
            }

            // what is left: a budget, shared out among the containers, the locked ones with twice as much
            var worth = rng.Range(band.Worth[0], band.Worth[1]) * Math.Pow(Defs.Thins, r.Count) * (1 - (r.Paper == null ? 0 : TenantOf(r.Paper).Had));
            worth = Math.Max(worth, band.Worth[0] * 0.15);
            var share = map.Holds.Values.Sum(h => h.Locked ? 2.0 : 1.0);
            var put = 0.0;
            var over = 0.0;   // (what would not fit in one goes to the next)
            foreach (var kv in map.Holds.OrderBy(_ => rng.Next()).ToList())
            {
                var key = Containers.Key(def.Id, kv.Key);
                var budget = over + worth * (kv.Value.Locked ? 2 : 1) / share;
                if (!g.Containers.TryGetValue(key, out var inv)) g.Containers[key] = inv = new Inventory.Inventory();
                var got = Salvage(inv, Defs.Tables[kv.Value.Table], budget, band.Tier, rng);
                over = budget - got;
                put += got;
            }
            r.Put = (int)Math.Round(put);
            // (on top of the region's worth, for a scavenger: a little in each, and one odd thing the first time)
            foreach (var h in map.Holds.Keys) Containers.Scavenge(g, g.Containers[Containers.Key(def.Id, h)], rng);
            Containers.Lucky(g, def.Id, g.Containers[Containers.Key(def.Id, map.Holds.Keys.First())], rng);
            r.Count++;
            r.Left = null;
        }

        /// <summary>Puts salvage of about a worth (never more) into a container; what it came to.</summary>
        public static double Salvage(Inventory.Inventory inv, List<JArray> table, double worth, int tier, Rng rng)
        {
            var left = worth;
            var had = new HashSet<string>();
            for (var tries = 0; tries < 4; tries++)
            {
                var rows = table.Where(t => !had.Contains((string)t[0]) && (t.Count < 5 || (int)t[4] <= tier) && Math.Max(0.1, Items.Def((string)t[0]).Value) * (int)t[2] <= left).ToList();
                if (rows.Count == 0) break;
                var row = Jobs.Weighted(rows, t => (double)t[1], rng);
                var item = (string)row[0];
                had.Add(item);
                var each = Math.Max(0.1, Items.Def(item).Value);
                // (richer regions leave more of a thing, not only better things)
                var n = Math.Min(rng.Int((int)row[2], (int)row[3] + (tier - 1) * (int)row[3] / 3), (int)Math.Floor(left / each));
                if (item == "tolls") inv.Tolls += n; else Inv.AddItem(inv, Inv.MakeItem(item, n));
                left -= n * each;
            }
            return worth - left;
        }

        private static string Place(string location, string other)
        {
            var l = Registry.WorldMap.Locations[location];
            // (a hidden place is nobody's to talk about: they came from the other end)
            return l.Hidden == true ? Registry.WorldMap.Locations[other].Name : l.Name;
        }

        /// <summary>The effects only a ruin's talk has, as the engine's own; null for any other.</summary>
        internal static JArray Effects(JObject e, JobPaper p)
        {
            if (e.TryGetValue("earn", out var earn)) return new JArray { new JObject { ["xp"] = Math.Max(1, (int)Math.Round(p.Xp * (double)earn)) } };
            if (e.TryGetValue("share", out var share)) return new JArray { new JObject { ["give"] = "tolls", ["count"] = Math.Max(1, (int)Math.Round(p.Pay * (double)share)) } };
            if (!e.ContainsKey("unlock")) return null;
            return new JArray(Defs.Maps[p.From].Holds.Where(h => h.Value.Locked).Select(h => new JObject { ["set"] = Containers.UnlockedFlag(Containers.Key(p.From, h.Key)) }));
        }

        /// <summary>The definitions of the ruins the player has come to, as they stand (and those of another game taken out).</summary>
        public static void Register(GameState g)
        {
            foreach (var k in Registry.Npcs.Keys.Where(k => k.StartsWith(Prefix, StringComparison.Ordinal)).ToList()) Registry.Npcs.Remove(k);
            foreach (var k in Registry.Dialogues.Keys.Where(k => k.StartsWith("d_" + Prefix, StringComparison.Ordinal) || k.StartsWith(FindTree(Prefix), StringComparison.Ordinal)).ToList()) Registry.Dialogues.Remove(k);
            foreach (var map in Defs.Maps.Values) { map.Npcs = null; map.Talk = null; }
            foreach (var kv in g.World.Ruins)
            {
                if (!Defs.Maps.TryGetValue(kv.Key, out var map)) continue;
                if (kv.Value.Find != null && Defs.Finds.Find(f => f.Id == kv.Value.Find.Twist) is RuinFindDef find)
                {
                    var id = FindTree(kv.Key);
                    Registry.Dialogues[id] = Jobs.Talk(kv.Value.Find, id, "narrator", find.Start, find.Nodes, find.People);
                    map.Talk = new Dictionary<string, TalkDef> { [map.Sign] = new() { Dialogue = id, Name = find.Name } };
                }
                var p = kv.Value.Paper;
                if (p == null || TenantOf(p) is not RuinTenantDef t) continue;
                foreach (var n in Jobs.People(p)) Registry.Npcs[n.Id] = n;
                Registry.Dialogues[Jobs.SceneTree(p.Id)] = Scene(p, t);
                var flag = Jobs.Flag(p.Id);
                // (gone, once it has been left that way; and never the keepers of a room: what is in a ruin is anybody's)
                var gone = new JArray(t.Outcomes.Where(o => o.Value.Gone == true).Select(o => Jobs.Is(flag, o.Key)));
                map.Npcs = t.People.Where(x => x.Value.Spot != null).Select(x => new NpcPlacement
                {
                    Def = Jobs.PersonId(p, x.Key), X = map.Spots[x.Value.Spot].X, Y = map.Spots[x.Value.Spot].Y,
                    If = new JObject { ["not"] = new JObject { ["any"] = gone.DeepClone() } }, Dialogue = Jobs.SceneTree(p.Id),
                }).ToList();
            }
        }

        private static DialogueDef Scene(JobPaper p, RuinTenantDef t)
        {
            var d = Jobs.Scene(p);
            var first = t.People.First(x => x.Value.Spot != null).Key;
            var ends = new List<StartDef>();
            foreach (var o in t.Outcomes)
            {
                var id = "after_" + o.Key;
                ends.Add(new StartDef { Node = id, If = Jobs.Is(Jobs.Flag(p.Id), o.Key) });
                var text = Jobs.Fill(o.Value.After ?? $"{{{first}}} is getting {{{first}.their}} things together, and does not look round.", p);
                d.Nodes[id] = new NodeDef { Speaker = Jobs.PersonId(p, first), Text = text, Again = text, Options = new List<OptionDef> { new() { Text = "(Leave it there.)", Exit = true, Repeat = true } } };
            }
            d.Start.InsertRange(0, ends);
            return d;
        }

        /// <summary>A fight is over: whoever of a ruin's people were in it, it is settled.</summary>
        public static void FightOver(GameState g, IEnumerable<string> npcs, bool won)
        {
            foreach (var p in g.World.Ruins.Values.Select(r => r.Paper).Where(p => p != null))
            {
                if (!npcs.Any(n => n.StartsWith(p.Id + "_", StringComparison.Ordinal)) || GameState.Truthy(g.Flag(Jobs.Flag(p.Id)))) continue;
                var o = won ? TenantOf(p)?.Won : TenantOf(p)?.Lost;
                if (o != null) g.SetFlag(Jobs.Flag(p.Id), o);
            }
        }
    }
}
