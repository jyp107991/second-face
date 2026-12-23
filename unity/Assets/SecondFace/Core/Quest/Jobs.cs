using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Dialogue;
using SecondFace.Core.Npc;
using SecondFace.Core.State;
using SecondFace.Core.World;

namespace SecondFace.Core.Quest
{
    /// <summary>
    /// Paid work for strangers (P12, DESIGN §2e.7): papers on a board, each a kind of work with something wrong in it that
    /// the paper does not say. A paper is rolled once from the game's own seed and kept in the save; what the game plays
    /// (the quest, the scene on the road, its people, the board itself) is built from it as ordinary definitions and put in
    /// the registries, so the notebook, the conversations, the fights and the saves know nothing special about it. Nothing
    /// here runs out: a paper stays up until the player takes it, and a job taken waits as long as it has to.
    /// </summary>
    public static class Jobs
    {
        public const string Prefix = "job_";
        private const string Fight = ".fight", Settled = ".result";

        public static string BoardTree(string settlement) => "d_jobs_" + settlement;
        public static string SceneTree(string job) => "d_" + job;
        /// <summary>The flag a job's outcome is kept in.</summary>
        public static string Flag(string job) { var i = job.IndexOf('_'); return job.Substring(0, i) + "." + job.Substring(i + 1); }

        private static JobsDef Defs => Registry.Jobs;

        // ---- rolling

        internal static uint SeedOf(params object[] parts)
        {
            uint h = 2166136261;
            foreach (var p in parts)
            {
                foreach (var c in p.ToString()) h = unchecked((h ^ c) * 16777619);
                h = unchecked((h ^ 0x1f) * 16777619);
            }
            return h;
        }

        internal static T Weighted<T>(IReadOnlyList<T> items, Func<T, double> weight, Rng rng)
        {
            var total = items.Sum(weight);
            var r = rng.Next() * total;
            foreach (var i in items) { r -= weight(i); if (r <= 0) return i; }
            return items[items.Count - 1];
        }

        /// <summary>The world-map location of a settlement.</summary>
        public static LocationDef LocationOf(string settlement) => Registry.WorldMap.Locations.Values.FirstOrDefault(l => l.Settlement == settlement);

        private static string SettlementName(string id) => Registry.Settlements.TryGetValue(id, out var s) ? s.Name : id;

        /// <summary>The places one road away from a board, with the road's terrain (hidden places are nobody's business to print).</summary>
        private static List<(LocationDef To, string Terrain)> Roads(LocationDef from)
        {
            var l = new List<(LocationDef, string)>();
            foreach (var r in Registry.WorldMap.Routes)
            {
                var other = r.A == from.Id ? r.B : r.B == from.Id ? r.A : null;
                if (other == null || !Registry.WorldMap.Locations.TryGetValue(other, out var to) || to.Hidden == true) continue;
                l.Add((to, r.Terrain));
            }
            return l;
        }

        /// <summary>The roadside map a scene plays on.</summary>
        public static string MapOf(string region, string terrain) =>
            Defs.Maps.TryGetValue($"{region}/{terrain}", out var m) ? m : Defs.Maps.TryGetValue(terrain, out m) ? m : Defs.Maps.Values.First();

        private static bool Fits(JobTwistDef t, string region, string terrain) =>
            (t.Regions == null || t.Regions.Contains(region)) && (t.Terrain == null || t.Terrain.Contains(terrain));

        /// <summary>A new paper for a board. The same game, nail and count give the same paper; what the player has already
        /// done or can see pinned up makes the same kind of trouble unlikely.</summary>
        public static JobPaper Roll(GameState g, string board, int nail, int count)
        {
            var w = g.World;
            w.JobSeed ??= SeedOf(g.RngState, g.Pc.Sheet.Name ?? "", "jobs");
            var rng = new Rng(SeedOf(w.JobSeed, board, nail, count));
            var from = LocationOf(board);
            var region = from.Region;
            var band = Defs.Bands[region];

            var known = w.Jobs.Values.Concat(w.Boards.Values.SelectMany(b => b).Where(n => n.Paper != null).Select(n => n.Paper)).ToList();
            double Stale(JobTemplateDef t, JobTwistDef x) => Math.Pow(0.2, known.Count(k => k.Template == t.Id && k.Twist == x.Id));

            var roads = Roads(from);
            var choices = new List<(JobTemplateDef T, JobTwistDef X, LocationDef To, string Terrain, double W)>();
            foreach (var t in Defs.Templates)
            {
                if (t.Regions != null && !t.Regions.Contains(region)) continue;
                // two papers of one kind side by side read as a machine's work
                var here = w.Boards.TryGetValue(board, out var nails) ? nails.Count(n => n.Paper != null && n.Paper.Template == t.Id) : 0;
                foreach (var (to, terrain) in roads)
                {
                    if (t.SettledThere == true && (to.Settlement == null || !Defs.Boards.ContainsKey(to.Settlement))) continue;
                    var fits = t.Twists.Where(x => Fits(x, region, terrain)).ToList();
                    if (fits.Count == 0) continue;
                    var sum = fits.Sum(x => x.Weight);
                    foreach (var x in fits) choices.Add((t, x, to, terrain, t.Weight * Math.Pow(0.1, here) * x.Weight / sum * Stale(t, x) / roads.Count));
                }
            }
            if (choices.Count == 0) return null;
            var c = Weighted(choices, x => x.W, rng);

            // what it pays: somewhere in the region's band, thinning towards its floor as the player works the region out
            var done = w.Jobs.Values.Count(j => j.Region == region && w.Quests.TryGetValue(j.Id, out var q) && q.Status == "done");
            var hard = 0.35 + 0.65 * rng.Next();
            int In(int[] b, double k) => (int)Math.Round(b[0] + (b[1] - b[0]) * k);
            var paper = new JobPaper
            {
                Id = $"{Prefix}{board}_{nail}_{count}",
                Template = c.T.Id, Twist = c.X.Id, Board = board, Region = region,
                Far = c.T.SettledThere == true ? c.To.Settlement : board,
                From = from.Id, To = c.To.Id, Along = Math.Round(rng.Range(0.3, 0.7), 3),
                Pay = Written(In(band.Tolls, hard * Math.Pow(Defs.Thins, done))), Xp = In(band.Xp, hard),
            };
            var names = new HashSet<string>(Extras.CastNames());
            foreach (var k in known) foreach (var p in k.People.Values) names.Add(p.Name);
            paper.People["client"] = Person(c.T.Client, band.Level, names, rng);
            foreach (var kv in c.X.People) paper.People[kv.Key] = Person(kv.Value, band.Level, names, rng);
            foreach (var kv in c.T.Words) paper.Words[kv.Key] = rng.Pick(kv.Value);
            if (c.X.Words != null) foreach (var kv in c.X.Words) paper.Words[kv.Key] = rng.Pick(kv.Value);
            paper.Words["place"] = c.To.Name;
            paper.Words["home"] = SettlementName(board);
            paper.Words["far"] = paper.Far;
            paper.Words["board"] = Defs.Boards[board].Called;
            paper.Words["pay"] = paper.Pay.ToString();
            // (a word may hold other words: the cargo's owner, the place it goes)
            foreach (var k in paper.Words.Keys.ToList()) paper.Words[k] = Fill(paper.Words[k], paper);
            // (a title may begin with one of the paper's own words: "a filter housing, from the old cold store")
            var title = Fill(rng.Pick(c.T.Titles), paper);
            paper.Title = title.Length > 0 ? char.ToUpperInvariant(title[0]) + title.Substring(1) : title;
            paper.Brief = Fill(rng.Pick(c.T.Briefs), paper);
            return paper;
        }

        internal static JobPerson Person(JobPersonDef d, int band, HashSet<string> taken, Rng rng)
        {
            var male = d.Sex == "m" || (d.Sex != "f" && rng.Chance(Extras.MaleShare(d.Role)));
            var people = Extras.NamePools.Keys.ToList();
            string name = null;
            // (a face has its people in the seed: the look is drawn for the same people as the name)
            var start = rng.Int(0, people.Count - 1);
            var pools = Extras.NamePools;
            for (var i = 0; i < people.Count && name == null; i++)
            {
                var pool = male ? pools[people[(start + i) % people.Count]].M : pools[people[(start + i) % people.Count]].F;
                var at = rng.Int(0, pool.Length - 1);
                for (var k = 0; k < pool.Length && name == null; k++) if (!taken.Contains(pool[(at + k) % pool.Length])) name = pool[(at + k) % pool.Length];
            }
            name ??= rng.Pick(male ? pools[people[start]].M : pools[people[start]].F);
            taken.Add(name);
            var level = Math.Max(1, band + d.Level);
            var p = new JobPerson
            {
                Name = name, Male = male, Role = d.Role, Level = level,
                Age = d.Ages != null ? rng.Int(d.Ages[0], d.Ages[1]) : rng.Int(20, 52),
                Seed = 90000 + rng.Int(0, 899999), Equip = d.Equip?.ToList(), Inventory = d.Inventory?.ToList(),
            };
            if (d.Fights == true && p.Equip == null)
            {
                var kits = (Defs.Arms.Find(a => level <= a.UpTo) ?? Defs.Arms[Defs.Arms.Count - 1]).Kits;
                var kit = rng.Pick(kits);
                p.Equip = new List<string> { (string)kit[0] };
                if (kit[3].Type != JTokenType.Null) p.Equip.Add((string)kit[3]);
                if (kit[1].Type != JTokenType.Null) (p.Inventory ??= new List<JArray>()).Add(new JArray { kit[1], kit[2] });
            }
            return p;
        }

        // ---- words

        private static readonly Regex Token = new(@"\{(\w+)(?:\.(\w+))?\}", RegexOptions.Compiled);

        private static string Pronoun(JobPerson p, string word)
        {
            var low = word.ToLowerInvariant();
            var s = low switch
            {
                "they" => p.Male ? "he" : "she", "them" => p.Male ? "him" : "her", "their" => p.Male ? "his" : "her",
                "theirs" => p.Male ? "his" : "hers", "themself" => p.Male ? "himself" : "herself",
                "person" => p.Male ? "man" : "woman", "child" => p.Male ? "son" : "daughter", "sibling" => p.Male ? "brother" : "sister",
                "spouse" => p.Male ? "husband" : "wife", "parent" => p.Male ? "father" : "mother", "youth" => p.Male ? "boy" : "girl",
                "age" => p.Age.ToString(), _ => null,
            };
            return s == null ? null : char.IsUpper(word[0]) ? char.ToUpperInvariant(s[0]) + s.Substring(1) : s;
        }

        /// <summary>A text with the job's people and words in it; the player's own words ({name}, {they}…) are left to the conversation.</summary>
        public static string Fill(string text, JobPaper p) => Token.Replace(text, m =>
        {
            var key = m.Groups[1].Value;
            if (m.Groups[2].Success) return p.People.TryGetValue(key, out var who) ? Pronoun(who, m.Groups[2].Value) ?? m.Value : m.Value;
            if (key == "job") return Flag(p.Id);
            if (p.People.TryGetValue(key, out var person)) return person.Name;
            return p.Words.TryGetValue(key, out var w) ? w : m.Value;
        });

        /// <summary>A copy of a piece of content for this job: words filled in, {outcome} and {fight} made into what the engine knows.</summary>
        private static JToken Bind(JToken t, JobPaper p)
        {
            switch (t)
            {
                case null: return null;
                case JArray a:
                    var l = new JArray();
                    foreach (var e in a)
                    {
                        if (e is JObject o && o.TryGetValue("outcome", out var outcome)) l.Add(new JObject { ["set"] = Flag(p.Id), ["value"] = (string)outcome });
                        else if (e is JObject f && f.ContainsKey("fight")) { l.Add(new JObject { ["set"] = Flag(p.Id) + Fight }); l.Add(new JObject { ["event"] = "combat" }); }
                        else if (e is JObject r2 && Ruins.Effects(r2, p) is JArray more) foreach (var m in more) l.Add(m);
                        else l.Add(Bind(e, p));
                    }
                    return l;
                case JObject o:
                    var r = new JObject();
                    foreach (var prop in o.Properties()) r[Fill(prop.Name, p)] = Bind(prop.Value, p);
                    return r;
                default: return t.Type == JTokenType.String ? Fill((string)t, p) : t.DeepClone();
            }
        }

        // ---- what the game plays

        public static JobTemplateDef TemplateOf(JobPaper p) => Defs.Templates.Find(t => t.Id == p.Template);
        public static JobTwistDef TwistOf(JobPaper p) => p.Template == Ruins.Kind ? Ruins.TenantOf(p) : TemplateOf(p)?.Twists.Find(t => t.Id == p.Twist);
        private static int DcOf(JobPaper p) => p.Template is Ruins.Kind or Ruins.FindKind ? Registry.Ruins.Bands[p.Region].Dc : Defs.Bands[p.Region].Dc;

        internal static JObject Is(string flag, string value) => new() { ["flag"] = flag, ["eq"] = value };

        /// <summary>A sum as somebody writes it on a board: to the nearest five, and from a hundred up to the nearest ten.</summary>
        public static int Written(int tolls) { var to = tolls < 100 ? 5 : 10; return (int)Math.Round(tolls / (double)to, MidpointRounding.AwayFromZero) * to; }

        /// <summary>What a result pays: a share of what was lodged, never outside the region's band, and what the player got them
        /// to add when they took the paper.</summary>
        public static int PayOf(JobPaper p, JobResultDef r)
        {
            if (r.Pay == null) return 0;
            var b = Defs.Bands[p.Region].Tolls;
            // (what was got by asking is on top of it: the band is what they would pay anybody)
            return (int)Math.Round(Math.Max(b[0], Math.Min(b[1], (int)Math.Round(p.Pay * r.Pay.Value))) * (p.Raise ?? 1), MidpointRounding.AwayFromZero);
        }

        private static JArray Settle(JobPaper p, JobResultDef r)
        {
            var fx = new JArray();
            var pay = PayOf(p, r);
            if (pay > 0) fx.Add(new JObject { ["give"] = "tolls", ["count"] = pay });
            var xp = (int)Math.Round(p.Xp * r.Xp);
            if (xp > 0) fx.Add(new JObject { ["xp"] = xp });
            var faction = Defs.Boards[p.Far].Faction;
            if (r.Respect != null && faction != null) fx.Add(new JObject { ["rep"] = new JObject { ["faction"] = faction, ["respect"] = r.Respect } });
            if (r.Standing != null)
                fx.Add(new JObject { ["news"] = new JObject { ["tag"] = p.Id, ["text"] = r.News == null ? null : Fill(r.News, p), ["valence"] = r.Standing, ["size"] = 2, ["at"] = p.Far } });
            if (r.Effects != null) foreach (var e in (JArray)Bind(r.Effects, p)) fx.Add(e);
            return fx;
        }

        public static QuestDef Quest(JobPaper p)
        {
            var t = TemplateOf(p); var x = TwistOf(p);
            var flag = Flag(p.Id);
            var go = new StageDef
            {
                Journal = p.Brief,
                Objectives = new List<ObjectiveDef> { new() { Id = "go", Text = Fill(t.Goal, p) } },
                Next = x.Outcomes.Keys.Select(o => new Transition { If = Is(flag, o), Stage = "o_" + o }).ToList(),
            };
            JObject Dead(string who) => new() { ["dead"] = PersonId(p, who) };
            var fighters = x.People.Where(kv => kv.Value.Fights == true).Select(kv => kv.Key).ToList();
            var others = x.People.Where(kv => kv.Value.Fights != true && kv.Value.Spot != null).Select(kv => kv.Key).ToList();
            if (others.Count > 0 && x.Dead != null) go.Next.Add(new Transition { If = new JObject { ["any"] = new JArray(others.Select(Dead)) }, Stage = "o_" + x.Dead });
            if (fighters.Count > 0) go.Next.Add(new Transition { If = new JObject { ["all"] = new JArray(fighters.Select(Dead)) }, Stage = "o_" + x.Won });
            var q = new QuestDef { Id = p.Id, Title = p.Title, Act = "job", Critical = false, Start = "go", Stages = new Dictionary<string, StageDef> { ["go"] = go } };
            foreach (var kv in x.Outcomes)
            {
                var o = kv.Value;
                var stage = new StageDef { Journal = Fill(o.Journal, p) };
                if (o.Result != null) stage.Next = new List<Transition> { new() { Stage = "r_" + o.Result } };
                else
                {
                    stage.Objectives = new List<ObjectiveDef> { new() { Id = "tell", Text = Fill($"Go to {Defs.Boards[p.Far].Called} in {SettlementName(p.Far)} and settle it.", p) } };
                    stage.Next = x.Results.Keys.Select(r => new Transition { If = Is(flag + Settled, r), Stage = "r_" + r }).ToList();
                }
                q.Stages["o_" + kv.Key] = stage;
            }
            foreach (var kv in x.Results)
                q.Stages["r_" + kv.Key] = new StageDef { Journal = Fill(kv.Value.Journal, p), OnEnter = Settle(p, kv.Value), End = kv.Value.End ?? "done" };
            return q;
        }

        /// <summary>The checks are written for the Sallow; elsewhere people and things are harder.</summary>
        private static CheckDef Harder(CheckDef c, JobPaper p)
        {
            if (c != null) c.Dc += DcOf(p);
            return c;
        }

        public static string PersonId(JobPaper p, string key) => $"{p.Id}_{key}";

        /// <summary>The people who stand in the scene.</summary>
        public static List<NpcDef> People(JobPaper p)
        {
            var x = TwistOf(p);
            var l = new List<NpcDef>();
            foreach (var kv in x.People)
            {
                var d = kv.Value;
                if (d.Spot == null || !p.People.TryGetValue(kv.Key, out var who)) continue;
                var n = Def(who, PersonId(p, kv.Key), p.Id, d.Fights == true ? new JObject { ["flag"] = Flag(p.Id) + Fight } : null);
                if (d.Courage != null) n.Courage = d.Courage.Value;
                if (d.Fights == true && x.Lost != null) n.Beaten = new JArray { new JObject { ["set"] = Flag(p.Id), ["value"] = x.Lost } };
                n.Dialogue = SceneTree(p.Id); n.Barks = d.Barks?.Select(b => Fill(b, p)).ToList();
                l.Add(n);
            }
            return l;
        }

        /// <summary>Somebody drawn for a scene as one of the game's people: armed, of a side of their own and hostile when
        /// <paramref name="fights"/> comes true (null: nobody who fights).</summary>
        internal static NpcDef Def(JobPerson who, string id, string team, JObject fights)
        {
            var skill = 20 + 5 * who.Level;
            return new NpcDef
            {
                Id = id, Name = who.Name, Role = who.Role, Level = who.Level,
                Look = new LookDef { Seed = who.Seed, Frame = who.Male ? "broad" : "narrow", Age = who.Age, Ancestry = Extras.NamePools.FirstOrDefault(n => (who.Male ? n.Value.M : n.Value.F).Contains(who.Name)).Key },
                Skills = fights != null ? new Dictionary<string, int> { ["firearms"] = skill, ["melee"] = skill } : null,
                Equip = who.Equip, InventoryRaw = who.Inventory, Tolls = fights != null ? who.Level * 2 : 0,
                Team = fights != null ? team : "neutral", Courage = fights != null ? 55 : 20, Minor = true, HostileIf = fights,
            };
        }

        public static DialogueDef Scene(JobPaper p)
        {
            var x = TwistOf(p);
            var first = x.People.FirstOrDefault(kv => kv.Value.Spot != null).Key;
            return Talk(p, SceneTree(p.Id), first == null ? "narrator" : PersonId(p, first), x.Start, x.Nodes, x.People);
        }

        /// <summary>A conversation written with a paper's words, as one of the game's own.</summary>
        internal static DialogueDef Talk(JobPaper p, string id, string owner, List<StartDef> start, JObject nodes, Dictionary<string, JobPersonDef> people)
        {
            var d = new DialogueDef { Id = id, Owner = owner, Start = start.Select(s => new StartDef { Node = s.Node, If = (JObject)Bind(s.If, p) }).ToList() };
            foreach (var n in nodes.Properties())
            {
                var node = Bind(n.Value, p).ToObject<NodeDef>();
                if (node.Speaker != null && people.ContainsKey(node.Speaker)) node.Speaker = PersonId(p, node.Speaker);
                foreach (var o in node.Options) Harder(o.Check, p);
                if (node.Passives != null) foreach (var v in node.Passives) if (v.Dc != null) v.Dc += DcOf(p);
                d.Nodes[n.Name] = node;
            }
            return d;
        }

        /// <summary>The scene as something met on the road: there for as long as the job is.</summary>
        public static RoadEncounterDef Encounter(JobPaper p)
        {
            var x = TwistOf(p);
            var road = Registry.WorldMap.Routes.Find(r => (r.A == p.From && r.B == p.To) || (r.A == p.To && r.B == p.From));
            return new RoadEncounterDef
            {
                Id = "re_" + p.Id, Regions = new List<string> { p.Region }, Weight = 0,
                If = new JObject { ["quest"] = p.Id, ["stage"] = "go" },
                AlongFrom = p.From, Along = p.Along,
                Map = MapOf(p.Region, road?.Terrain ?? "track"), Dialogue = SceneTree(p.Id),
                Npcs = x.People.Where(kv => kv.Value.Spot != null).Select(kv => new EncounterNpc { Def = PersonId(p, kv.Key), Spot = kv.Value.Spot, Dialogue = SceneTree(p.Id) }).ToList(),
            };
        }

        /// <summary>The board: its papers, and whoever is waiting by it to hear how a job went.</summary>
        public static DialogueDef Board(GameState g, string settlement)
        {
            var b = Defs.Boards[settlement];
            var d = new DialogueDef { Id = BoardTree(settlement), Owner = "narrator", Start = new List<StartDef> { new() { Node = "board" } } };
            var hub = new NodeDef { Text = b.Look, Again = "The papers lift and settle on their nails." };
            d.Nodes["board"] = hub;
            foreach (var p in g.World.Jobs.Values.Where(j => j.Far == settlement))
                foreach (var kv in TwistOf(p)?.Outcomes ?? new Dictionary<string, JobOutcomeDef>())
                {
                    if (kv.Value.Result != null) continue;
                    var at = $"ask_{p.Id}_{kv.Key}";
                    hub.Options.Add(new OptionDef
                    {
                        Id = at, Text = Fill($"({{client}} is here about \"{p.Title}\".)", p), Next = at,
                        If = new JObject { ["quest"] = p.Id, ["stage"] = "o_" + kv.Key },
                    });
                    var ask = new NodeDef { Text = Fill(kv.Value.Asked, p), Again = Fill("{client} waits.", p) };
                    for (var i = 0; i < kv.Value.Tells.Count; i++)
                    {
                        var tell = kv.Value.Tells[i];
                        ask.Options.Add(new OptionDef
                        {
                            Id = $"{at}_{i}", Text = Fill(tell.Text, p), If = (JObject)Bind(tell.If, p), Check = tell.Check == null ? null : Harder(Bind(JObject.FromObject(tell.Check, Plain), p).ToObject<CheckDef>(), p),
                            Next = $"said_{p.Id}_{tell.Result}", Fail = tell.Fail == null ? null : $"said_{p.Id}_{tell.Fail}",
                        });
                    }
                    ask.Options.Add(new OptionDef { Id = at + "_later", Text = "(Not now.)", Exit = true });
                    d.Nodes[at] = ask;
                    foreach (var r in kv.Value.Tells.SelectMany(x => new[] { x.Result, x.Fail }).Where(x => x != null).Distinct())
                    {
                        var res = TwistOf(p).Results[r];
                        var pay = PayOf(p, res);
                        d.Nodes[$"said_{p.Id}_{r}"] = new NodeDef
                        {
                            Text = Fill(res.Said, p), Effects = new JArray { new JObject { ["set"] = Flag(p.Id) + Settled, ["value"] = r } },
                            Options = new List<OptionDef> { new() { Text = pay > 0 ? $"(Take the {pay} tolls.)" : "(Leave it there.)", Exit = true } },
                        };
                    }
                }
            foreach (var nail in g.World.Boards.TryGetValue(settlement, out var nails) ? nails : new List<JobNail>())
            {
                var p = nail.Paper;
                if (p == null) continue;
                hub.Options.Add(new OptionDef { Id = "read_" + p.Id, Text = $"\"{p.Title}\"", Next = "paper_" + p.Id, Repeat = true, If = new JObject { ["quest"] = p.Id, ["status"] = "none" } });
                var where = SettlementName(p.Board) == p.Words["place"] ? p.Words["place"] : $"the road to {p.Words["place"]}";
                d.Nodes["paper_" + p.Id] = new NodeDef
                {
                    Text = $"{p.Brief} Under it, in the keeper's hand: {p.Pay} Tolls lodged. Where: {where}.",
                    Again = p.Brief,
                    Options = new List<OptionDef>
                    {
                        new() { Id = "take_" + p.Id, Text = "(Take the paper down.)", Effects = new JArray { new JObject { ["job"] = p.Id } }, Next = "board" },
                        new() { Id = "leave_" + p.Id, Text = "(Leave it on its nail.)", Next = "board", Repeat = true },
                    },
                };
            }
            hub.Options.Add(new OptionDef { Id = "away", Text = "(Walk away.)", Exit = true });
            return d;
        }

        private static readonly JsonSerializer Plain = new() { NullValueHandling = NullValueHandling.Ignore };

        // ---- playing

        /// <summary>How many papers a board has up: one more for a name that is good for its contracts, and one for somebody of rank in
        /// the faction that keeps it (<see cref="Ranks.Papers"/>).</summary>
        public static int Papers(GameState g, string board = null) =>
            Defs.Papers + (Stats.Sheet.HasFlag(g.Pc.Sheet, "m_barter_contracts") ? 1 : 0)
            + (board != null && Defs.Boards.TryGetValue(board, out var b) ? Ranks.Papers(g, b.Faction) : 0);

        /// <summary>What a job pays the one who takes it now, against what is lodged for anybody: a quarter more for asking, a quarter
        /// more for the name, a quarter more where their union sets the rate (null: what is lodged).</summary>
        private static double? RaiseFor(GameState g, string board)
        {
            var more = Ranks.Raise(g, Defs.Boards.TryGetValue(board, out var b) ? b.Settlement : null) + (Stats.Sheet.HasFlag(g.Pc.Sheet, "negotiate") ? Dialogue.Talents.More - 1 : 0) + (Stats.Sheet.HasFlag(g.Pc.Sheet, "m_barter_contracts") ? Dialogue.Talents.More - 1 : 0);
            return more > 0 ? 1 + more : null;
        }

        /// <summary>Papers for the empty nails, and every definition the game's jobs need put in the registries (and those of
        /// another game taken out). Call when a game begins or is loaded, and before a board is read.</summary>
        public static void Sync(GameState g)
        {
            var today = Clock.DayOf(g.Minutes);
            foreach (var board in Defs.Boards.Keys)
            {
                if (LocationOf(board) == null) continue;
                if (!g.World.Boards.TryGetValue(board, out var nails)) g.World.Boards[board] = nails = new List<JobNail>();
                for (var i = 0; i < Papers(g, board); i++)
                {
                    if (i >= nails.Count) nails.Add(new JobNail());
                    var n = nails[i];
                    if (n.Paper != null || (n.TakenDay is int day && today - day < Defs.RefillDays)) continue;
                    n.Paper = Roll(g, board, i, n.Count);
                    if (n.Paper != null) { n.Count++; n.TakenDay = null; }
                }
                // (a paper kept up for a rank comes down with it)
                for (var i = Papers(g, board); i < nails.Count; i++) nails[i].Paper = null;
            }
            Register(g);
        }

        // what of the registries is ours: the papers each came from, and the registry they were put in
        private static readonly Dictionary<string, JobPaper> _put = new();
        private static readonly Dictionary<string, List<JobPaper>> _boards = new();
        // (how many of a board's papers are taken: taking the first filled nail leaves the same papers in the same order)
        private static readonly Dictionary<string, int> _taken = new();
        private static object _in;

        /// <summary>The definitions of the game's jobs and boards as they stand (<see cref="Sync"/> without new papers). Only what
        /// changed since the last call is made again: a paper never changes once it is written, and a phone has a frame to keep.</summary>
        public static void Register(GameState g)
        {
            void Clear(IEnumerable<string> ids, Func<string, bool> remove, string prefix) { foreach (var k in ids.Where(k => k.StartsWith(prefix, StringComparison.Ordinal)).ToList()) remove(k); }
            if (!ReferenceEquals(_in, Registry.Quests))
            {
                Clear(Registry.Quests.Keys, Registry.Quests.Remove, Prefix);
                Clear(Registry.Npcs.Keys, Registry.Npcs.Remove, Prefix);
                Clear(Registry.Dialogues.Keys, Registry.Dialogues.Remove, "d_" + Prefix);
                Clear(Registry.RoadEncounters.Keys, Registry.RoadEncounters.Remove, "re_" + Prefix);
                _put.Clear(); _boards.Clear(); _taken.Clear(); _in = Registry.Quests;
            }
            foreach (var kv in _put.Where(kv => !g.World.Jobs.TryGetValue(kv.Key, out var now) || !ReferenceEquals(now, kv.Value)).ToList())
            {
                Registry.Quests.Remove(kv.Key);
                foreach (var who in kv.Value.People.Keys) Registry.Npcs.Remove(PersonId(kv.Value, who));
                Registry.Dialogues.Remove(SceneTree(kv.Key));
                Registry.RoadEncounters.Remove("re_" + kv.Key);
                _put.Remove(kv.Key);
            }
            foreach (var p in g.World.Jobs.Values)
            {
                if (_put.ContainsKey(p.Id) || TwistOf(p) == null) continue;
                Registry.Quests[p.Id] = Quest(p);
                foreach (var n in People(p)) Registry.Npcs[n.Id] = n;
                Registry.Dialogues[SceneTree(p.Id)] = Scene(p);
                Registry.RoadEncounters["re_" + p.Id] = Encounter(p);
                _put[p.Id] = p;
            }
            foreach (var b in Defs.Boards.Keys)
            {
                var on = g.World.Jobs.Values.Where(j => j.Far == b).ToList();
                var taken = on.Count;
                on = on.Concat((g.World.Boards.TryGetValue(b, out var nails) ? nails : new List<JobNail>()).Select(n => n.Paper).Where(p => p != null)).ToList();
                if (_boards.TryGetValue(b, out var was) && was.Count == on.Count && _taken[b] == taken && !was.Where((p, i) => !ReferenceEquals(p, on[i])).Any()) continue;
                Registry.Dialogues[BoardTree(b)] = Board(g, b);
                _boards[b] = on; _taken[b] = taken;
            }
        }

        /// <summary>Takes a paper down (the <c>job</c> effect). False when it is not on a board.</summary>
        public static bool Take(GameState g, string id)
        {
            foreach (var kv in g.World.Boards)
                foreach (var n in kv.Value)
                    if (n.Paper != null && n.Paper.Id == id)
                    {
                        n.Paper.Raise = RaiseFor(g, kv.Key);
                        g.World.Jobs[id] = n.Paper;
                        n.Paper = null;
                        n.TakenDay = Clock.DayOf(g.Minutes);
                        Register(g);
                        return true;
                    }
            return false;
        }

        /// <summary>The job waiting on this road, if the player is on one: met whatever the road's own risk.</summary>
        public static RoadEncounterDef On(GameState g, TripLeg leg)
        {
            if (leg.Ride) return null;
            foreach (var p in g.World.Jobs.Values)
                if (((p.From == leg.From && p.To == leg.To) || (p.From == leg.To && p.To == leg.From))
                    && g.World.Quests.TryGetValue(p.Id, out var q) && q.Status == "active" && q.Stage == "go"
                    && Registry.RoadEncounters.TryGetValue("re_" + p.Id, out var e)) return e;
            return null;
        }

        /// <summary>A fight is over: whoever of a job's people were in it, the job goes the way the content says (those who gave
        /// up or ran count as beaten, so no job hangs on a body that is not there).</summary>
        public static void FightOver(GameState g, IEnumerable<string> npcs, bool won)
        {
            foreach (var p in g.World.Jobs.Values)
            {
                if (!npcs.Any(n => n.StartsWith(p.Id + "_", StringComparison.Ordinal))) continue;
                if (!g.World.Quests.TryGetValue(p.Id, out var q) || q.Stage != "go") continue;
                var x = TwistOf(p);
                var o = won ? x?.Won : x?.Lost;
                if (o != null && !GameState.Truthy(g.Flag(Flag(p.Id)))) g.SetFlag(Flag(p.Id), o);
            }
        }
    }
}
