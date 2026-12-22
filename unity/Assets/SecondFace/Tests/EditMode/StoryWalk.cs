using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using SecondFace.Core;
using SecondFace.Core.Content;
using SecondFace.Core.Dialogue;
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
    /// Someone who plays the whole story through the game's own engines, with no screen: goes from place to place as the story and the
    /// roads allow, steps on what is there to be stepped on, talks to everyone and asks what has not been asked, opens what
    /// they can, fights what turns on them (and wins), spends what they learn, until the closing pages are done. Everything they
    /// decide is by chance from a seed; everything that happens is content and rules. It says where the experience comes from, how much
    /// there is to read and do, and where a story stops.
    /// </summary>
    public sealed class StoryWalk
    {
        /// <summary>The story's points, by the quests' own acts, and what has been gained by each.</summary>
        /// <summary>The level each place was first come to at.</summary>
        public readonly Dictionary<string, int> Arrived = new();

        public sealed class Tally
        {
            public Dictionary<string, double> Xp = new(); public int Words, Answers, Talks, Fights, Foes, Quests, Places, Containers, Journeys; public int Level; public double Days;
            public Tally Copy() { var t = (Tally)MemberwiseClone(); t.Xp = new Dictionary<string, double>(Xp); return t; }
        }

        public readonly GameState G; public readonly QuestEngine Q; public readonly Tally Now = new();
        /// <summary>The tally as each act ended (its last critical quest done), by the act.</summary>
        public readonly Dictionary<string, Tally> By = new();
        public bool Finished; public string Stopped; public int Steps;
        /// <summary>One who reaches for the gun every other time it can be reached for.</summary>
        public bool Violent;
        /// <summary>One no check is ever met by: the least of every attribute, no skill to speak of, and nothing made of what they learn.</summary>
        public bool Luckless;
        /// <summary>One who walks away: out by the first way out of every conversation, twice, before they will hear it.</summary>
        public bool Curt;
        /// <summary>One with nothing in their purse, ever.</summary>
        public bool Penniless;
        private readonly Dictionary<string, int> _left = new();
        public readonly List<string> Trail = new();
        /// <summary>What the last round of the places did, for finding out why a story stands still.</summary>
        public readonly List<string> LastRound = new();
        private readonly Random _r; private readonly Rng _rng; private readonly HashSet<string> _fired = new();
        private readonly Queue<(string Name, JToken Data)> _asked = new();
        private readonly HashSet<string> _refuse;
        private string _source = "talk"; private int _xpBefore;
        private readonly string[] _tags; private readonly string[] _also;

        private sealed class Outer : LogicHost
        {
            private readonly StoryWalk _w; public Outer(StoryWalk w) { _w = w; }
            public override void Event(string name, JToken data) => _w._asked.Enqueue((name, data));
        }

        public StoryWalk(int seed, JObject build)
        {
            Fixture();
            _r = new Random(seed); _rng = new Rng((uint)seed * 7919 + 3);
            G = States.NewGame("cistern9", 1, 1); G.RngState = (uint)seed * 104729 + 1;
            foreach (var a in ((JObject)build["attrs"]).Properties()) G.Pc.Sheet.BaseAttrs[a.Name] = (int)a.Value;
            G.Pc.Sheet.Tagged = build["tagged"].ToObject<List<string>>(); _tags = G.Pc.Sheet.Tagged.ToArray(); _also = build["also"].ToObject<string[]>();
            G.Pc.Sheet.Hp = Sheet.Derived(G.Pc.Sheet).MaxHp; G.Pc.Pronouns = seed % 2 == 0 ? "she" : "he";
            G.Merchants ??= new Dictionary<string, MerchantState>();
            Q = new QuestEngine(Registry.Quests, G, new Outer(this));
            Q.OnEnd = (id, how) => { if (how == "done") { Now.Quests++; } };
            foreach (var (id, k) in new[] { ("r_scrap", 1), ("w_shiv", 1), ("c_bandage", 1), ("c_jerky", 2), ("c_water", 1) }) Inv.AddItem(G.Pc.Inventory, Inv.MakeItem(id, k));
            G.Pc.Inventory.Tolls = 20; G.Minutes = 7 * 60; G.World.KnownLocations.Add("cistern9"); G.World.KnownLocations.Add("shale");
            Q.QuestStart("q_ch1_knock");
        }

        private static void Fixture() { ContentFixture.Db(); Jobs.Register(States.NewGame("shale", 1, 1)); }

        // ---- going about

        private static readonly string[] Order = { "ch1", "a1", "a2", "a3" };

        /// <summary>Plays until the closing pages end or nothing anywhere is left to do.</summary>
        public void Play(int maxSteps = 40000)
        {
            if (Luckless)
            {
                foreach (var a in G.Pc.Sheet.BaseAttrs.Keys.ToList()) G.Pc.Sheet.BaseAttrs[a] = 1;
                G.Pc.Sheet.Tagged.Clear();
            }
            Arrive("cistern9", "c9_mouth");
            _idle = 0;
            while (!Finished && Steps < maxSteps)
            {
                var before = Fingerprint(); LastRound.Clear();
                foreach (var (place, map) in Reachable(_idle > 0))
                {
                    if (Finished || Steps >= maxSteps) return;
                    if (map != Here.Map(G)) Arrive(place, map);
                    // (taken somewhere by what was said or stepped on: there first)
                    for (var hops = 0; hops < 12 && !Finished; hops++) { var at = Here.Map(G); Look(); for (var watch = 0; _idle > 0 && watch < 3 && !Finished && Here.Map(G) == at; watch++) { G.Minutes += 60 * 6; Settle(); Look(); } G.Minutes += 60 * 3; if (Here.Map(G) == at) break; }
                }
                // (a night here and there: some things are only there after dark)
                G.Minutes += 60 * (5 + _r.Next(9));
                Settle();
                if (Fingerprint() == before) { if (++_idle >= 6) { Stopped = "nothing left to do"; return; } } else _idle = 0;
            }
            if (!Finished) Stopped = "too long";
        }

        /// <summary>Rounds of everywhere in which nothing went on: from the first, one looks at every hour of the day (some of the story waits
        /// for the night), and at everything that can happen again.</summary>
        private int _idle;

        private string Fingerprint() => $"{G.Flags.Count}|{G.World.Knowledge.Count}|{G.World.Visited.Count}|{G.World.Quests.Count}|{string.Join(",", G.World.Quests.Values.Select(q => q.Stage + q.Status))}";

        /// <summary>Where one can go now, as a place and the map of it: here; the places on the map (by road); through the ways out of
        /// where one has been, as they stand open; and, with nothing better to do (<paramref name="far"/>), down a road from a
        /// place one knows to whatever is at its end.</summary>
        private List<(string Place, string Map)> Reachable(bool far)
        {
            var l = new List<(string Place, string Map)> { (G.LocationId, Here.Map(G)) };
            void Add(string place, string map) { if (map != null && Registry.Maps.ContainsKey(map) && !l.Any(x => x.Map == map)) l.Add((place, map)); }
            foreach (var m in Registry.Maps.Values)
                if (G.Flags.ContainsKey("visited_" + m.Id))
                    foreach (var e in m.Exits ?? new List<ExitDef>())
                        if (e.To?.Location is string to && Registry.Maps.ContainsKey(to) && (e.If == null || Logic.Test(e.If, G))) Add(PlaceOf(to), to);
            // (nobody goes on the road before the opening is done: Bootstrap.TravelTo)
            if (G.Flags.ContainsKey("kn_free_to_leave"))
            {
                foreach (var p in Registry.WorldMap.Locations.Values) if (Journey.Known(G, p.Id)) Add(p.Id, p.Map);
                if (far)
                {
                    var ends = Registry.WorldMap.Routes.SelectMany(r => new[] { (r.A, r.B), (r.B, r.A) }).Where(r => Journey.Known(G, r.Item1) && !Journey.Known(G, r.Item2)).Select(r => r.Item2).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();
                    if (ends.Count > 0 && Registry.WorldMap.Locations.TryGetValue(ends[_r.Next(ends.Count)], out var p)) { G.World.KnownLocations.Add(p.Id); Walked.Add(p.Id); Add(p.Id, p.Map); }
                }
            }
            return l.OrderBy(m => m == l[0] ? 0 : 1).ThenBy(_ => _r.Next()).ToList();
        }

        /// <summary>The places come to only by walking down a road to its end, told of by nobody.</summary>
        public readonly List<string> Walked = new();

        private static readonly Dictionary<string, string> Places = new();
        /// <summary>The place of the open world a map belongs to (the world's own, a city's site, or its town's).</summary>
        private static string PlaceOf(string map)
        {
            if (Places.TryGetValue(map, out var p)) return p;
            var loc = Registry.WorldMap.Locations.Values.FirstOrDefault(l => l.Map == map) ?? (map.StartsWith("md_") ? null : Registry.WorldMap.Locations.Values.FirstOrDefault(l => l.Settlement != null && l.Settlement == Registry.Maps[map].Settlement));
            return Places[map] = loc?.Id ?? (map.StartsWith("md_") ? "site_" + map : map);
        }

        private void Arrive(string place, string map)
        {
            if (G.LocationId != place) Now.Journeys++;
            Here.Enter(G, place, map); if (!G.World.KnownLocations.Contains(place)) G.World.KnownLocations.Add(place);
            if (!G.Flags.ContainsKey("visited_" + map)) { Now.Places++; Arrived[map] = G.Pc.Sheet.Level; }
            G.Flags["visited_" + map] = true; G.Flags["visited_" + place] = true;
            if (map is not ("cistern9" or "c9_mouth") && !G.Flags.ContainsKey("c9_left")) G.Flags["c9_left"] = true;
            Trail.Add(map); LastRound.Add("> " + map);
            Settle();
        }

        /// <summary>The story brought up to date, and what it asked for done.</summary>
        private void Settle()
        {
            Count("quests", () => { Q.Update(); Elapsed.Step(G, Q); Q.Update(); });
            Spend();
            Asked();
            Turned();
            Acts();
        }

        private void Acts()
        {
            Now.Level = G.Pc.Sheet.Level; Now.Days = G.Minutes / 1440.0;
            foreach (var act in Order)
                if (!By.ContainsKey(act) && Registry.Quests.Values.Where(q => q.Act == act && q.Critical == true).All(q => G.World.Quests.TryGetValue(q.Id, out var s) && s.Status != "active")) By[act] = Now.Copy();
        }

        private void Asked()
        {
            for (var n = 0; _asked.Count > 0 && n < 40 && !Finished; n++)
            {
                var (name, data) = _asked.Dequeue();
                switch (name)
                {
                    case "goto": if ((string)data?["location"] is string to && Registry.Maps.ContainsKey(to) && to != Here.Map(G)) { Arrive(PlaceOf(to), to); Look(false); } break;
                    case "dialogue": case "reverie": if ((string)data?["tree"] is string tree) Talk(tree); break;
                    case "talk": if ((string)data?["npc"] is string who && Registry.Npcs.TryGetValue(who, out var d) && d.Dialogue != null && !Dead(who)) Talk(d.Dialogue); break;
                    case "combat": Turned(); break;
                    case "dust": Dust(data); break;
                    case "fight": Fell(_last); break;
                    case "heal": Camp.HealAll(G); break;
                    case "credits": Finished = true; break;
                }
            }
            Q.Update();
        }

        /// <summary>A game of Dust, won half the time.</summary>
        private void Dust(JToken data)
        {
            var stake = (int?)data?["stake"] ?? 0; var won = _r.Next(2) == 0; var prize = data?["prize"];
            if (prize?[won ? "win" : "lose"] is JArray fx) Logic.Apply(fx, G, Q);
            else G.Pc.Inventory.Tolls = Math.Max(0, G.Pc.Inventory.Tolls + (won ? stake : -stake));
        }

        // ---- a place

        private void Look(bool deep = true)
        {
            var map = Registry.Maps[Here.Map(G)];
            foreach (var t in map.Triggers ?? new List<TriggerDef>())
            {
                if (Finished || Here.Map(G) != map.Id) return;
                var key = map.Id + "/" + t.Id;
                if (t.Once != false && _fired.Contains(key) || !Logic.Test(t.If, G)) continue;
                if (t.Once == false && _fired.Contains(key) && _idle == 0 && _r.Next(3) > 0) continue;
                _fired.Add(key); Words(t.Text);
                Count("places", () => Logic.Apply(t.Effects, G, Q)); Settle();
            }
            if (!deep) return;
            foreach (var kv in map.Containers ?? new Dictionary<string, ContainerDef>())
            {
                var key = Containers.Key(map.Id, kv.Key); if (!_fired.Add("box " + key + (G.Pc.Sheet.Level / 4))) continue;
                Count("locks", () =>
                {
                    var o = Containers.Open(G, map.Id, kv.Key, kv.Value, _rng);
                    if (!o.Open) return;
                    Now.Containers++; foreach (var i in o.Inv.Items) Inv.AddItem(G.Pc.Inventory, i); G.Pc.Inventory.Tolls += o.Inv.Tolls; o.Inv.Items.Clear(); o.Inv.Tolls = 0;
                });
            }
            // (somebody who plays buys and sells: the purse the economy simulation gives, near enough)
            G.Pc.Inventory.Tolls = Penniless ? 0 : Math.Max(G.Pc.Inventory.Tolls, 60 + 25 * G.Pc.Sheet.Level);
            Settle();
            // (papers carried are read)
            foreach (var i in G.Pc.Inventory.Items.ToList()) if (Items.Has(i.Def) && Items.Def(i.Def).Read is string page && page != "") { if (Finished || Here.Map(G) != map.Id) return; Talk(page); }
            // (what there is to talk to here, in any order; the doors that lead away after everything else)
            var tell = (map.Talk ?? new Dictionary<string, TalkDef>()).Values.Select(t => (Tree: t.Dialogue, Who: (NpcPlacement)null))
                .Concat((map.Npcs ?? new List<NpcPlacement>()).Where(p => Registry.Npcs.ContainsKey(p.Def)).Select(p => (Tree: p.Dialogue ?? Registry.Npcs[p.Def].Dialogue, Who: p)))
                .OrderBy(x => (x.Tree != null && _away.Contains(x.Tree) ? 1 : 0) + _r.NextDouble() * 0.9).ToList();
            foreach (var (tree, p) in tell)
            {
                if (Finished || Here.Map(G) != map.Id) return;
                if (p != null)
                {
                    if (Dead(p.Id ?? p.Def) || Dead(p.Def) || !Logic.Test(p.If, G) || G.World.Party.Contains(p.Def)) continue;
                    _last = p.Def;
                }
                TalkOut(tree);
                if (Here.Map(G) != map.Id && tree != null) _away.Add(tree);
            }
            foreach (var id in G.World.Party.ToList()) if (Registry.Npcs.TryGetValue(id, out var c)) { if (Finished) return; TalkOut(c.Dialogue); }
        }

        private string _last;
        /// <summary>Conversations that took one somewhere else.</summary>
        private readonly HashSet<string> _away = new();
        private bool Dead(string id) => G.Npcs.TryGetValue(id, out var s) && s.Dead == true;

        /// <summary>Talks to someone until they have nothing new to say (a few goes at most in a visit).</summary>
        private void TalkOut(string tree)
        {
            for (var n = 0; n < 4 && !Finished; n++) if (!Talk(tree)) return;
        }

        /// <summary>A conversation: what has not been asked first; whether anything new was said.</summary>
        private bool Talk(string tree)
        {
            if (tree == null || !Registry.Dialogues.TryGetValue(tree, out var def)) return false;
            DialogueRunner r = null; var fresh = 0; var here = Here.Map(G);
            Count("talk", () => r = new DialogueRunner(def, G, Q));
            if (r.Ended) return false;
            Now.Talks++; LastRound.Add(tree);
            _left.TryGetValue(tree, out var left);
            var curt = Curt && left < 2;
            if (curt) _left[tree] = left + 1;
            for (var step = 0; step < 80 && !r.Ended && !Finished; step++)
            {
                Steps++;
                NodeView v = null; Count("talk", () => v = r.View());
                if (!v.Seen || !v.Returned && v.Text.Length > 0 && !v.Seen) { Words(v.Text); foreach (var p in v.Passives) Words(p.Text); foreach (var i in v.Interjections) Words(i.Text); }
                var open = v.Options.Where(o => !o.Locked && !(o.CheckLabel != "" && !o.CheckMet && o.Seen)).ToList();
                if (open.Count == 0) open = v.Options.Where(o => !o.Locked).ToList();
                if (open.Count == 0) { Stuck ??= $"{tree}.{r.Node}"; break; }
                // (what one can do and has not done; blows only now and then; the way out last)
                // (what was beyond one before, and is not now, is new again)
                var fresher = open.Where(o => (!o.Seen || o.CheckLabel != "" && o.CheckMet && _failed.Contains(o.Id)) && (!o.Exit || Of(def, r.Node, o.Id)?.Effects != null)).ToList();
                // (and what was put off before: an answer that leads on to one never given)
                if (fresher.Count == 0) fresher = open.Where(o => !o.Exit && LeadsOn(def, r.Node, o.Id)).ToList();
                var pick = fresher.Count > 0 ? fresher : open.Where(o => o.Exit).ToList();
                if (pick.Count == 0 || fresher.Count == 0 && _r.Next(4) == 0) pick = open;
                var blows = pick.Where(o => Blows(def, r.Node, o)).ToList();
                if (blows.Count > 0 && blows.Count < pick.Count) pick = _r.Next(Violent ? 2 : 12) == 0 ? blows : pick.Except(blows).ToList();
                var met = pick.Where(o => o.CheckLabel != "" && o.CheckMet).ToList(); if (met.Count > 0 && _r.Next(3) > 0) pick = met;
                if (curt && open.Any(o => o.Exit)) pick = open.Where(o => o.Exit).ToList();
                var c = pick[_r.Next(pick.Count)];
                if (tree == Environment.GetEnvironmentVariable("PACE_TREE")) LastRound.Add($"[{r.Node}: {string.Join(" ", v.Options.Select(o => o.Id + (o.Seen ? "" : "*") + (o.Locked ? "!" : "") + (o.Exit ? "x" : "")))} => {c.Id}]");
                if (!c.Seen) Words(c.Text);
                if (fresher.Contains(c)) fresh++;
                if (c.CheckLabel != "") { if (c.CheckMet) _failed.Remove(c.Id); else _failed.Add(c.Id); }
                Now.Answers++;
                Count("talk", () => r.Choose(c.Id));
                Count("quests", () => Q.Update());
            }
            var moved = fresh > 0;
            Settle();
            return moved && Here.Map(G) == here;
        }

        private readonly HashSet<string> _failed = new();
        /// <summary>A conversation that could not be got out of (none is expected).</summary>
        public string Stuck;

        private OptionDef Of(DialogueDef def, string node, string id)
        {
            var n = def.Nodes[node];
            for (var i = 0; i < n.Options.Count; i++) if ((n.Options[i].Id ?? $"{def.Id}.{node}.{i}") == id) return n.Options[i];
            return null;
        }

        /// <summary>Beyond this answer lies one that can be given now and never was.</summary>
        private bool LeadsOn(DialogueDef def, string node, string id) => Of(def, node, id) is { } o && o.Check == null && o.Next != null && Beyond(def, o.Next, 5, new HashSet<string> { node });

        private bool Beyond(DialogueDef def, string node, int depth, HashSet<string> been)
        {
            if (depth == 0 || !been.Add(node) || !def.Nodes.TryGetValue(node, out var n)) return false;
            for (var i = 0; i < n.Options.Count; i++)
            {
                var o = n.Options[i];
                if (!Logic.Test(o.If, G)) continue;
                var id = o.Id ?? $"{def.Id}.{node}.{i}";
                if (o.Exit != true || o.Effects != null) if (!G.World.Seen.TryGetValue(id, out var said) || said == 0) return true;
                if (o.Once != true && o.Check == null && o.Next != null && Beyond(def, o.Next, depth - 1, been)) return true;
            }
            return false;
        }

        private static bool Blows(DialogueDef def, string node, OptionView o)
        {
            var n = def.Nodes[node];
            for (var i = 0; i < n.Options.Count; i++)
                if ((n.Options[i].Id ?? $"{def.Id}.{node}.{i}") == o.Id) return Turns(n.Options[i].Effects) || n.Options[i].Next is string to && def.Nodes.TryGetValue(to, out var m) && Turns(m.Effects);
            return false;
        }
        private static bool Turns(JArray fx) => fx != null && fx.OfType<JObject>().Any(e => (string)e["event"] is "combat" or "fight" || ((string)e["set"])?.EndsWith("_hostile") == true || ((string)e["set"])?.EndsWith("_fight") == true);

        /// <summary>Whoever has turned on the player here is fought, and falls.</summary>
        private void Turned()
        {
            var map = Registry.Maps[Here.Map(G)];
            var them = (map.Npcs ?? new List<NpcPlacement>()).Where(p => Registry.Npcs.TryGetValue(p.Def, out var d) && d.HostileIf != null && !Dead(p.Id ?? p.Def) && !Dead(p.Def) && !G.World.Party.Contains(p.Def) && Logic.Test(p.If, G) && Logic.Test(d.HostileIf, G)).ToList();
            if (them.Count == 0) return;
            Now.Fights++;
            foreach (var p in them) Fell(p.Def, p.Id);
            Count("quests", () => Q.Update());
            Asked();
        }

        /// <summary>Someone falls: by the name of the post they stood at, as the places keep it.</summary>
        private void Fell(string id, string post = null)
        {
            if (id == null || Dead(post ?? id)) return;
            if (!G.Npcs.TryGetValue(post ?? id, out var s)) G.Npcs[post ?? id] = s = new NpcSave();
            s.Dead = true; Now.Foes++;
            Count("fights", () => Sheet.AddXp(G.Pc.Sheet, CombatRules_KillXp(id)));
        }
        private static int CombatRules_KillXp(string id) => SecondFace.Core.Combat.CombatRules.KillXp(new SecondFace.Core.Combat.Combatant { Sheet = NpcStats.Build(Registry.Npcs[id]).sheet });

        // ---- keeping count

        private void Count(string source, Action what)
        {
            var before = G.Pc.Sheet.Xp; what(); var got = G.Pc.Sheet.Xp - before;
            if (got > 0) Now.Xp[source] = (Now.Xp.TryGetValue(source, out var w) ? w : 0) + got;
        }

        private void Words(string text) { if (!string.IsNullOrEmpty(text)) Now.Words += text.Split(new[] { ' ', '\n' }, StringSplitOptions.RemoveEmptyEntries).Length; }

        /// <summary>What a level gives, spent: the tagged skills first, then the two others the build cares about.</summary>
        private void Spend()
        {
            var s = G.Pc.Sheet;
            if (Luckless) return;
            for (var guard = 0; s.UnspentSkill > 0 && guard < 400; guard++)
            {
                var k = _tags.OrderBy(t => s.SkillBought.TryGetValue(t, out var b) ? b : 0).FirstOrDefault(t => Sheet.Skill(s, t) < 95);
                if (guard % 4 == 3 || k == null) k = _also[guard / 4 % _also.Length];
                if (!Sheet.RaiseSkill(s, k)) break;
            }
            while (s.PendingPerks > 0) { var p = Registry.Perks.Keys.Where(x => Sheet.PerkAvailable(s, x)).OrderBy(_ => _r.Next()).FirstOrDefault(); if (p == null || !Sheet.TakePerk(s, p)) break; }
        }
    }
}
