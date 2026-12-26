using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using SecondFace.Core;
using SecondFace.Core.Combat;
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
    /// <para>What it did is kept as it goes (<see cref="Beats"/>), and the same can be done again from a saved state, step by step
    /// (<see cref="StoryPlan"/>): the play tests take a story up from there in the game itself and hold the two against each other.</para>
    /// </summary>
    public sealed partial class StoryWalk
    {
        /// <summary>The story's points, by the quests' own acts, and what has been gained by each.</summary>
        /// <summary>The level each place was first come to at.</summary>
        public readonly Dictionary<string, int> Arrived = new();

        public sealed class Tally
        {
            public Dictionary<string, double> Xp = new(); public int Words, Answers, Talks, Fights, Foes, Quests, Places, Containers, Journeys, Joined; public int Level; public double Days;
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
        /// <summary>One who keeps company: nobody who travels along is sent home again; when there are too many, somebody waits.</summary>
        public bool Keeps;
        /// <summary>One who thinks it over: an answer that settles a quest which can end in more than one way is put off a few times (or until
        /// there is nothing else to do anywhere), and is then chosen among all the ways that have opened by then.</summary>
        public bool Weighs;
        /// <summary>One nobody dies of who would give up: the beaten yield or get away, all but those who fight to the end.</summary>
        public bool Merciful;
        /// <summary>Answers given the first so many times they are offered, by their ids, whatever chance would have had.</summary>
        public readonly Dictionary<string, int> Insists = new();
        /// <summary>Answers never given while there is another, by their ids.</summary>
        public readonly HashSet<string> Shuns = new();
        private readonly Dictionary<string, int> _left = new();
        public readonly List<string> Trail = new();
        /// <summary>What the last round of the places did, for finding out why a story stands still.</summary>
        public readonly List<string> LastRound = new();
        private readonly int _seed; private readonly Random _r; private readonly Rng _rng; private readonly HashSet<string> _fired = new();
        private readonly Queue<(string Name, JToken Data)> _asked = new();
        private readonly HashSet<string> _refuse;
        private string _source = "talk"; private int _xpBefore;
        private readonly string[] _tags; private readonly string[] _also;

        private sealed class Outer : LogicHost
        {
            private readonly StoryWalk _w; public Outer(StoryWalk w) { _w = w; }
            public override void Event(string name, JToken data) => _w._asked.Enqueue((name, data));
        }

        /// <param name="world">The open world's places: one gets about then as in the game (<see cref="To"/>). Null: the roads and the ways out of
        /// wherever one has been, near enough for the pacing.</param>
        public StoryWalk(int seed, JObject build, WorldLayout world = null)
        {
            _world = world;
            Jobs.Register(States.NewGame("shale", 1, 1));   // (the content is loaded: the caller's part)
            _seed = seed; _r = new Random(seed); _rng = new Rng((uint)seed * 7919 + 3);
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
                    if (map != Here.Map(G)) { if (_world == null) Arrive(place, map); else if (!To(map)) continue; }
                    Camped(); Added();
                    // (taken somewhere by what was said or stepped on: there first)
                    for (var hops = 0; hops < 12 && !Finished; hops++) { var at = Here.Map(G); Look(); for (var watch = 0; _idle > 0 && watch < 3 && !Finished && Here.Map(G) == at; watch++) { Wait(60 * 6); Look(); } Lapse(60 * 3); if (Here.Map(G) == at) break; }
                }
                // (a night here and there: some things are only there after dark)
                Wait(60 * (5 + _r.Next(9)));
                // (a dozen rounds with nothing new before giving up: a door one may go through or not, in a place with several, can be missed six times running)
                if (Fingerprint() == before) { if (++_idle >= 12) { Stopped = "nothing left to do"; return; } } else _idle = 0;
            }
            if (!Finished) Stopped = "too long";
        }

        /// <summary>Once a day, wherever the day has got to, camp is made and those who travel along are talked to by the fire.</summary>
        private void Camped()
        {
            if (G.World.Party.Count == 0 || G.Minutes - _camp < 1440 || Registry.Maps[Here.Map(G)].Interior == true) return;
            _camp = G.Minutes;
            foreach (var id in G.World.Party.ToList()) if (Registry.Npcs.TryGetValue(id, out var c)) { if (Finished) return; TalkOut(c.Dialogue, id, Beat.Camp); }
        }
        private double _camp;

        /// <summary>What they have noticed, looked over in the notebook now and then (once in three places come to), and put together where it goes together.</summary>
        private void Added()
        {
            if (Luckless || _r.Next(3) > 0) return;
            foreach (var c in Frontier.Ripe(G, Registry.Conclusions).ToList()) { if (Finished) return; Joined(c); }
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
            if (_world != null && far && Down() is { } off) { G.World.KnownLocations.Add(off); Walked.Add(off); Note(new Beat { Kind = Beat.Far, Place = off }); }
            if (_world != null) return Ways().OrderBy(m => m == Here.Map(G) ? 0 : 1).ThenBy(_ => _r.Next()).Select(m => (Holds(m), m)).ToList();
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
                    if (Down() is { } end) { var p = Registry.WorldMap.Locations[end]; G.World.KnownLocations.Add(p.Id); Walked.Add(p.Id); Add(p.Id, p.Map); }
                }
            }
            return l.OrderBy(m => m == l[0] ? 0 : 1).ThenBy(_ => _r.Next()).ToList();
        }

        /// <summary>What is at the end of a road from a place one knows, and is not known itself (null: nothing is, or nobody goes on the road yet).</summary>
        private string Down()
        {
            if (!G.Flags.ContainsKey("kn_free_to_leave")) return null;
            var ends = Registry.WorldMap.Routes.SelectMany(r => new[] { (r.A, r.B), (r.B, r.A) }).Where(r => Journey.Known(G, r.Item1) && !Journey.Known(G, r.Item2)).Select(r => r.Item2).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();
            return ends.Count > 0 && Registry.WorldMap.Locations.TryGetValue(ends[_r.Next(ends.Count)], out var p) ? p.Id : null;
        }

        /// <summary>The places come to only by walking down a road to its end, told of by nobody.</summary>
        public readonly List<string> Walked = new();

        private static readonly Dictionary<string, string> Places = new();
        /// <summary>The place of the open world a map belongs to (the world's own, a city's site, or its town's).</summary>
        private string PlaceOf(string map)
        {
            if (_world != null) return Holds(map);
            if (Places.TryGetValue(map, out var p)) return p;
            var loc = Registry.WorldMap.Locations.Values.FirstOrDefault(l => l.Map == map) ?? (map.StartsWith("md_") ? null : Registry.WorldMap.Locations.Values.FirstOrDefault(l => l.Settlement != null && l.Settlement == Registry.Maps[map].Settlement));
            return Places[map] = loc?.Id ?? (map.StartsWith("md_") ? "site_" + map : map);
        }

        private void Arrive(string place, string map)
        {
            if (G.LocationId != place) Now.Journeys++;
            Here.Enter(G, place, map); if (!G.World.KnownLocations.Contains(place)) G.World.KnownLocations.Add(place);
            if (!G.Flags.ContainsKey("visited_" + map)) { Now.Places++; Arrived[map] = G.Pc.Sheet.Level; }
            if (_world == null) { G.Flags["visited_" + map] = true; G.Flags["visited_" + place] = true; }
            else if (PlaceCells.For(map) != null) Discoveries.Visit(G, Q, map); else Discoveries.Visit(G, Q, map, place);
            if (map is not ("cistern9" or "c9_mouth") && !G.Flags.ContainsKey("c9_left")) G.Flags["c9_left"] = true;
            Trail.Add(map); LastRound.Add("> " + map); Note(new Beat { Kind = Beat.Go, Place = place, Map = map });
            Settle();
        }

        /// <summary>The story brought up to date, and what it asked for done.</summary>
        private void Settle()
        {
            // (first where a word takes one, then the time that has passed: the game looks at the time once nothing is under way)
            Count("quests", () => Q.Update());
            Asked();
            Count("quests", () => { Elapsed.Step(G, Q); Q.Update(); });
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
                    case "goto":
                        var order = _world != null ? GotoOrder.From(data) : null;
                        if (order != null) G.Minutes += order.Minutes;
                        if ((string)data?["location"] is string to && Registry.Maps.ContainsKey(to) && to != Here.Map(G)) { After(() => Arrive(PlaceOf(to), to)); if (!Following) Look(false); }
                        break;
                    case "dialogue": case "reverie": if ((string)data?["tree"] is string tree) After(() => Talk(tree)); break;
                    case "talk": if ((string)data?["npc"] is string who && Comes(who) is { } word) After(() => Talk(word, who)); break;
                    case "combat": Turned(); break;
                    case "dust": Dust(data); break;
                    case "fight": Fought(PitTerms.From(data)); break;
                    case "heal": Camp.HealAll(G); break;
                    // (more travel with the player than they can keep together: who waits is asked until there are no more than there should be)
                    case Company.Full: for (var k = 0; k < 8 && Company.Owed(G); k++) { Company.Ask(G, "?", who => who); After(() => Talk(Company.Question)); } break;
                    case "credits": Finished = true; break;
                }
            }
            Q.Update();
        }

        /// <summary>What somebody who comes to talk has to say (null: nobody comes): a person, or whoever has the post of that name here, as the
        /// game looks for them (Walkabout.Comes).</summary>
        private string Comes(string who)
        {
            if (Registry.Npcs.TryGetValue(who, out var d)) return Dead(who) ? null : d.Dialogue;
            var post = Registry.Maps[Here.Map(G)].Npcs?.Find(p => p.Id == who);
            return post != null && Registry.Npcs.TryGetValue(post.Def, out d) && Stands(post) ? post.Dialogue ?? d.Dialogue : null;
        }

        /// <summary>A game of Dust, won half the time.</summary>
        private void Dust(JToken data)
        {
            if (Mirror && !_then.Any(b => b.Kind == Beat.Dust)) return;   // (one of them could not put up the stake)
            var stake = (int?)data?["stake"] ?? 0; var won = Won(() => _r.Next(2) == 0); var prize = data?["prize"];
            if (prize?[won ? "win" : "lose"] is JArray fx) Logic.Apply(fx, G, Q);
            else G.Pc.Inventory.Tolls = Math.Max(0, G.Pc.Inventory.Tolls + (won ? stake : -stake));
            if (_world == null) return;
            // (counted, as the game counts them: Core Dust.Settle)
            foreach (var f in won ? new[] { "dust_games", "dust_wins" } : new[] { "dust_games" }) G.SetFlag(f, (G.Flag(f) is double n ? n : 0) + 1);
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
                Step(map, t);
            }
            if (!deep) return;
            foreach (var kv in map.Containers ?? new Dictionary<string, ContainerDef>())
            {
                var key = Containers.Key(map.Id, kv.Key); if (!_fired.Add("box " + key + (G.Pc.Sheet.Level / 4))) continue;
                Open(map, kv.Key, kv.Value);
            }
            // (somebody who plays buys and sells: the purse the economy simulation gives, near enough)
            if (Penniless) G.Pc.Inventory.Tolls = 0; else Purse(G);
            Settle();
            // (papers carried are read)
            foreach (var i in G.Pc.Inventory.Items.ToList()) if (Items.Has(i.Def) && Items.Def(i.Def).Read is string page && page != "") { if (Finished || Here.Map(G) != map.Id) return; Talk(page, i.Def, Beat.Read); }
            // (what there is to talk to here, in any order; the doors that lead away after everything else)
            var tell = (map.Talk ?? new Dictionary<string, TalkDef>()).Select(t => (Tree: t.Value.Dialogue, Thing: t.Key, Who: (NpcPlacement)null))
                .Concat((map.Npcs ?? new List<NpcPlacement>()).Where(p => Registry.Npcs.ContainsKey(p.Def)).Select(p => (Tree: p.Dialogue ?? Registry.Npcs[p.Def].Dialogue, Thing: (string)null, Who: p)))
                .OrderBy(x => (x.Tree != null && _away.Contains(x.Tree) ? 1 : 0) + _r.NextDouble() * 0.9).ToList();
            foreach (var (tree, thing, p) in tell)
            {
                if (Finished || Here.Map(G) != map.Id) return;
                if (p != null)
                {
                    if (!Stands(p) || !Awake(p)) continue;
                    _last = p.Def; _post = p.Id;
                }
                TalkOut(tree, p != null ? p.Id ?? p.Def : thing, p != null ? Beat.Talk : Beat.Look);
                if (Here.Map(G) != map.Id && tree != null) _away.Add(tree);
            }
            foreach (var id in G.World.Party.ToList()) if (Registry.Npcs.TryGetValue(id, out var c)) { if (Finished) return; TalkOut(c.Dialogue, id, Beat.Party); }
        }

        /// <summary>Whoever was talked to last, and the post they stand at when it has a name of its own.</summary>
        private string _last, _post;
        /// <summary>Conversations that took one somewhere else.</summary>
        private readonly HashSet<string> _away = new();
        public bool Stands(NpcPlacement p) => !(Dead(p.Id ?? p.Def) || Dead(p.Def) || !Logic.Test(p.If, G) || G.World.Party.Contains(p.Def));
        /// <summary>Up and about at this hour: whoever is asleep or away is out of sight, and is not there to be talked to.</summary>
        /// <summary>Up and about at this hour: neither asleep nor away.</summary>
        public bool Awake(NpcPlacement p) => !Routine.Hidden(Routine.Now(p, Registry.Npcs[p.Def], G.Minutes / 60.0));
        private bool Dead(string id) => G.Npcs.TryGetValue(id, out var s) && s.Dead == true;

        /// <summary>Talks to someone until they have nothing new to say (a few goes at most in a visit).</summary>
        private void TalkOut(string tree, string who, string kind)
        {
            for (var n = 0; n < 4 && !Finished; n++) if (n > 0 && _world != null && !There(kind, who) || !Talk(tree, who, kind)) return;
        }

        /// <summary>A conversation: what has not been asked first; whether anything new was said.</summary>
        private bool Talk(string tree, string who = null, string kind = Beat.Talk)
        {
            if (tree == null || !Registry.Dialogues.TryGetValue(tree, out var def)) return false;
            if (kind != Beat.Camp || G.FlagTruthy(Camp.Flag)) return Say(def, tree, who, kind);
            Camp.Fireside(G, true);
            try { return Say(def, tree, who, kind); } finally { Camp.Fireside(G, false); }
        }

        private bool Say(DialogueDef def, string tree, string who, string kind)
        {
            DialogueRunner r = null; var fresh = 0; var here = Here.Map(G);
            Count("talk", () => r = new DialogueRunner(def, G, Q));
            if (r.Ended) return false;
            Now.Talks++; LastRound.Add(tree); var beat = Note(new Beat { Kind = kind, Map = here, Tree = tree, Id = who });
            var held = Weighs ? new HashSet<string>() : null;
            var said = new HashSet<string>(); if (Following && _unasked > 0) _lines = Took(b => b.Tree == tree)?.Said.ToList() ?? new List<string>();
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
                foreach (var o in v.Options) if (!o.Locked) Offered[o.Id] = Offered.TryGetValue(o.Id, out var could) && could || o.CheckLabel == "" || o.CheckMet;
                if (open.Count == 0) { Stuck ??= $"{tree}.{r.Node}"; break; }
                if (Shuns.Count > 0 && open.Any(o => !Shuns.Contains(o.Id))) open = open.Where(o => !Shuns.Contains(o.Id)).ToList();
                if (Following)
                {
                    var next = Next(open, said); said.Add(next);
                    if (next == null) { Broken.Add($"{tree}.{r.Node}: no way out"); break; }
                    beat.Said.Add(next); Now.Answers++;
                    Count("talk", () => r.Choose(next));
                    Count("quests", () => Q.Update());
                    continue;
                }
                // (what one can do and has not done; blows only now and then; the way out last)
                // (what was beyond one before, and is not now, is new again)
                var fresher = open.Where(o => (!o.Seen || o.CheckLabel != "" && o.CheckMet && _failed.Contains(o.Id)) && (!o.Exit || Of(def, r.Node, o.Id)?.Effects != null)).ToList();
                // (and what was put off before: an answer that leads on to one never given)
                if (fresher.Count == 0) fresher = open.Where(o => !o.Exit && LeadsOn(def, r.Node, o.Id)).ToList();
                var pick = fresher.Count > 0 ? fresher : open.Where(o => o.Exit).ToList();
                if (pick.Count == 0 || fresher.Count == 0 && _r.Next(4) == 0) pick = open;
                var blows = pick.Where(o => Blows(def, r.Node, o)).ToList();
                if (blows.Count > 0 && blows.Count < pick.Count) pick = _r.Next(Violent ? 2 : 12) == 0 ? blows : pick.Except(blows).ToList();
                // (nobody draws on people for want of anything else to say, while there is a way out and something else to do)
                else if (_idle == 0 && blows.Count > 0 && _r.Next(Violent ? 2 : 12) > 0 && open.Any(o => o.Exit && !blows.Contains(o))) pick = open.Where(o => o.Exit && !blows.Contains(o)).ToList();
                if (Weighs && _idle == 0 && pick.Any(o => PutOff(def, r.Node, o, held))) pick = pick.Where(o => !PutOff(def, r.Node, o, held)).ToList() is { Count: > 0 } other ? other : open.Where(o => o.Exit && !PutOff(def, r.Node, o, held)).ToList() is { Count: > 0 } off ? off : pick;
                if (Keeps && pick.Any(o => Leads(def, r.Node, o, Parts))) pick = pick.Where(o => !Leads(def, r.Node, o, Parts)).ToList() is { Count: > 0 } stay ? stay : open.Where(o => o.Exit && !Leads(def, r.Node, o, Parts)).ToList() is { Count: > 0 } bye ? bye : pick;
                var met = pick.Where(o => o.CheckLabel != "" && o.CheckMet).ToList(); if (met.Count > 0 && _r.Next(3) > 0) pick = met;
                if (curt && open.Any(o => o.Exit)) pick = open.Where(o => o.Exit).ToList();
                if (Insists.Count > 0 && open.FirstOrDefault(o => Insists.TryGetValue(o.Id, out var n) && n > 0) is { } wished) { Insists[wished.Id]--; pick = open.Where(o => o.Id == wished.Id).ToList(); }
                var c = pick[_r.Next(pick.Count)];
                if (tree == Environment.GetEnvironmentVariable("PACE_TREE")) LastRound.Add($"[{r.Node}: {string.Join(" ", v.Options.Select(o => o.Id + (o.Seen ? "" : "*") + (o.Locked ? "!" : "") + (o.Exit ? "x" : "")))} => {c.Id}]");
                if (!c.Seen) Words(c.Text);
                if (fresher.Contains(c)) fresh++;
                if (c.CheckLabel != "") { if (c.CheckMet) _failed.Remove(c.Id); else _failed.Add(c.Id); }
                Now.Answers++; beat.Said.Add(c.Id);
                Count("talk", () => r.Choose(c.Id));
                Count("quests", () => Q.Update());
            }
            var moved = fresh > 0;
            Settle();
            return moved && Here.Map(G) == here;
        }

        /// <summary>Every answer that stood open to be given, and whether it could ever have gone through (a check met, or none asked).</summary>
        public readonly Dictionary<string, bool> Offered = new();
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

        /// <summary>Whether an answer settles a quest that can end otherwise too, and it is not yet time (once a conversation is one offer).</summary>
        private bool PutOff(DialogueDef def, string node, OptionView o, HashSet<string> held)
        {
            var quest = SettledBy(def, node, o); if (quest == null) return false;
            if (held.Add(quest)) _offers[quest] = (_offers.TryGetValue(quest, out var n) ? n : 0) + 1;
            return _offers[quest] <= new Random(_seed * 31 + quest.Sum(ch => ch * 7)).Next(0, 8);
        }

        private readonly Dictionary<string, int> _offers = new();
        private string SettledBy(DialogueDef def, string node, OptionView o)
        {
            string found = null;
            Leads(def, node, o, fx =>
            {
                foreach (var e in fx?.OfType<JObject>() ?? Enumerable.Empty<JObject>())
                    if ((string)e["set"] is { } flag && Ends.TryGetValue(flag, out var by))
                        foreach (var (eq, quest) in by) if (eq == null || eq == (e["value"]?.ToString() ?? "True")) found ??= quest;
                return found != null;
            });
            return found;
        }

        private static Dictionary<string, List<(string Eq, string Quest)>> _ends;
        /// <summary>The flags (and their values) by which a quest with more than one ending comes to one of them.</summary>
        private static Dictionary<string, List<(string Eq, string Quest)>> Ends
        {
            get
            {
                if (_ends != null) return _ends;
                var ends = new Dictionary<string, List<(string, string)>>();
                foreach (var q in Registry.Quests.Values.Where(q => q.Stages.Values.Count(s => s.End != null) > 1))
                    foreach (var n in q.Stages.Values.Where(s => s.Next != null).SelectMany(s => s.Next).Where(n => q.Stages[n.Stage].End != null && n.If != null))
                        foreach (var c in JObject.FromObject(n).DescendantsAndSelf().OfType<JObject>().Where(c => c["flag"] != null && !c.Ancestors().OfType<JProperty>().Any(p => p.Name == "not")))
                            (ends.TryGetValue((string)c["flag"], out var l) ? l : ends[(string)c["flag"]] = new List<(string, string)>()).Add((c["eq"]?.ToString(), q.Id));
                return _ends = ends;
            }
        }

        private static bool Blows(DialogueDef def, string node, OptionView o) => Leads(def, node, o, Turns);
        private static bool Parts(JArray fx) => fx != null && fx.OfType<JObject>().Any(e => e["leave"] != null);

        /// <summary>Whether an answer does something at once, or as what is said next begins.</summary>
        private static bool Leads(DialogueDef def, string node, OptionView o, Func<JArray, bool> does)
        {
            var n = def.Nodes[node];
            for (var i = 0; i < n.Options.Count; i++)
                if ((n.Options[i].Id ?? $"{def.Id}.{node}.{i}") == o.Id) return does(n.Options[i].Effects) || n.Options[i].Next is string to && def.Nodes.TryGetValue(to, out var m) && does(m.Effects);
            return false;
        }
        private static bool Turns(JArray fx) => fx != null && fx.OfType<JObject>().Any(e => (string)e["event"] is "combat" or "fight" || ((string)e["set"])?.EndsWith("_hostile") == true || ((string)e["set"])?.EndsWith("_fight") == true);

        /// <summary>Whoever has turned on the player here is fought, and falls.</summary>
        private void Turned()
        {
            if (Mirror) { Fights(); return; }
            var map = Registry.Maps[Here.Map(G)];
            var them = (map.Npcs ?? new List<NpcPlacement>()).Where(p => Registry.Npcs.TryGetValue(p.Def, out var d) && d.HostileIf != null && !Dead(p.Id ?? p.Def) && !Dead(p.Def) && !Deaths.HasYielded(G, p.Def, p.Id, map.Id) && !G.World.Party.Contains(p.Def) && Logic.Test(p.If, G) && Logic.Test(d.HostileIf, G)).ToList();
            if (them.Count == 0) return;
            Now.Fights++; Note(new Beat { Kind = Beat.Fight, Map = map.Id, Said = them.Select(p => p.Id ?? p.Def).ToList() }, true);
            foreach (var p in them) Fell(p.Def, p.Id);
            Count("quests", () => Q.Update());
            Asked();
        }

        /// <summary>A word that came to blows: whoever it was said to falls; a bout in the pit is won, and nobody dies of it.</summary>
        private void Fought(PitTerms pit)
        {
            if (Mirror && pit == null) { Fights(); return; }
            if (_world == null || pit == null) { Fell(_last, _world == null ? null : _post); return; }
            var bout = Following ? Took(b => b.Kind == Beat.Fight) : null;
            if (Mirror && bout == null) return;
            var how = bout == null ? "won" : bout.How ?? (bout.Won ? "won" : "lost");
            Note(new Beat { Kind = Beat.Fight, Map = Here.Map(G), Id = _post ?? _last, Won = how == "won", How = how == "called" ? how : null }, true);
            Count("fights", () => Pit.Settle(G, NpcStats.Build(Registry.Npcs[_last]).sheet, _last, how == "won" ? "victory" : how == "lost" ? "defeat" : "truce", pit, Q));
        }

        /// <summary>Someone falls: by the name of the post they stood at, as the places keep it.</summary>
        private void Fell(string id, string post = null)
        {
            if (id == null || Dead(post ?? id)) return;
            if (Merciful && Registry.Npcs[id].NoQuarter != true) Deaths.Yielded(G, id, post, Here.Map(G));
            else Deaths.Fell(G, id, post, Here.Map(G));
            Now.Foes++;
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
            while (s.PendingPerks > 0) { var p = Registry.Perks.Keys.Where(x => Sheet.PerkAvailable(s, x)).OrderBy(x => _world != null ? 0 : _r.Next()).ThenBy(x => x, StringComparer.Ordinal).FirstOrDefault(); if (p == null || !Sheet.TakePerk(s, p)) break; }
        }
    }
}
