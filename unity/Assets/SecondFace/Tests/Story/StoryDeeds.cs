using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Dialogue;
using SecondFace.Core.Inventory;
using SecondFace.Core.Npc;
using SecondFace.Core.Quest;
using SecondFace.Core.Scene;
using SecondFace.Core.State;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>One thing done in a story, and what came of it unasked.</summary>
    public sealed class Beat
    {
        /// <summary>To a map; onto a trigger; into a container; a paper read; a word with somebody, with a thing of the map, with one of
        /// the party, or with one of them by the camp's fire; leads put together in the notebook (the conclusion they make); time let pass; a fight;
        /// a game of Dust; down a road to whatever is at its end.</summary>
        public const string Go = "go", Step = "step", Open = "open", Read = "read", Talk = "talk", Look = "look", Party = "party", Camp = "camp", Join = "join", Wait = "wait", Fight = "fight", Dust = "dust", Far = "far";
        public string Kind, Place, Map, Id, Tree;
        /// <summary>The time let pass; of anything else, the time of day it was done at (below nought: any will do).</summary>
        public double Minutes;
        public bool Won;
        /// <summary>How a bout in the pit went (won, lost, called; null: a fight with no such terms, or won or lost as <see cref="Won"/> has it).</summary>
        public string How;
        /// <summary>What a fight in the game left of whoever was in it, by their names there.</summary>
        public Dictionary<string, NpcSave> Left;
        /// <summary>The answers given, by their ids (of a fight: who was fought, by their posts).</summary>
        public List<string> Said = new();
        /// <summary>What the story made of it by itself: the talks it opened, the moves, the fights.</summary>
        public List<Beat> Then = new();

        public override string ToString() => Kind + " " + string.Join(" ", new[] { Map, Id, Tree }.Where(x => x != null)) + (Kind == Wait ? $"{Minutes / 60:0} h" : "");
    }

    /// <summary>The walk's record, and the same done again from it.</summary>
    public sealed partial class StoryWalk
    {
        public readonly List<Beat> Beats = new();
        /// <summary>Doing what a record says (<see cref="Do"/>), not what chance says.</summary>
        public bool Following { get; private set; }
        /// <summary>What a record asked for that could not be done as it was then.</summary>
        public readonly List<string> Broken = new();
        /// <summary>What will come of the next way gone or the next wait, unasked (null: nothing is said of it): a story played in the game
        /// says here what was heard there.</summary>
        public List<Beat> Heard;
        /// <summary>Held up to a story played in the game: who fell, how a bout or a game of Dust went and whether there was one at all are as
        /// it was there (<see cref="Heard"/>, a deed's <see cref="Beat.Then"/>), not as this walk would have it.</summary>
        public bool Mirror;
        /// <summary>What was heard in the game and has not come up here yet.</summary>
        public List<Beat> Unheard => _then;
        private int _unasked;
        private List<Beat> _then = new();
        private List<string> _lines = new();

        /// <summary>The open world's places, once a story is taken up again: which place holds a map, what a visit marks and how one
        /// gets from map to map are then as the game has them.</summary>
        private readonly WorldLayout _world;

        /// <summary>Taken up from a saved game: its steps are done with <see cref="Do"/>.</summary>
        public StoryWalk(GameState from, WorldLayout world, string[] tags, string[] also)
        {
            Following = true; _world = world;
            G = from; _tags = tags; _also = also; _r = new Random(1); _rng = new SecondFace.Core.Rng(G.RngState != 0 ? G.RngState : 1u);
            Q = new QuestEngine(Registry.Quests, G, new Outer(this)) { OnEnd = (id, how) => { if (how == "done") Now.Quests++; } };
            G.Merchants ??= new Dictionary<string, MerchantState>();
            foreach (var f in G.Flags.Keys) if (f.StartsWith(Trodden, StringComparison.Ordinal)) _fired.Add(Slashed(f.Substring(Trodden.Length)));
        }

        /// <summary>How far the story is told: for <see cref="Since"/>.</summary>
        public (int Beats, int Then) Mark => (Beats.Count, Beats.Count > 0 ? Beats[Beats.Count - 1].Then.Count : 0);
        /// <summary>What has been told since: each thing done with what came of it, and what came by itself before the next was (a word on the road
        /// comes before the way is at its end, so it stands with the deed the way was gone after).</summary>
        public IEnumerable<Beat> Since((int Beats, int Then) mark) =>
            (mark.Beats > 0 ? Beats[mark.Beats - 1].Then.Skip(mark.Then) : Enumerable.Empty<Beat>()).Concat(Beats.Skip(mark.Beats).SelectMany(b => b.Then.Prepend(b)));

        /// <summary>What the game marks a trigger as trodden with.</summary>
        private const string Trodden = "trg.";
        private static string Slashed(string key) { var i = key.IndexOf('.'); return key.Substring(0, i) + "/" + key.Substring(i + 1); }

        private Beat Note(Beat b, bool unasked = false)
        {
            if (b.Kind != Beat.Wait) b.Minutes = G.Minutes % 1440;
            if ((unasked || _unasked > 0) && Beats.Count > 0) Beats[Beats.Count - 1].Then.Add(b); else Beats.Add(b);
            return b;
        }

        /// <summary>Something the story does by itself after what was done last.</summary>
        private void After(Action what)
        {
            _unasked++;
            try { what(); } finally { _unasked--; }
        }

        /// <summary>Somebody who plays buys and sells: the purse the economy simulation gives, near enough.</summary>
        public static void Purse(GameState g) => g.Pc.Inventory.Tolls = Math.Max(g.Pc.Inventory.Tolls, 60 + 25 * g.Pc.Sheet.Level);

        /// <summary>Nobody sets out with more than they can carry: the heaviest of what is only worth its price is sold or left, until it can
        /// be. True when anything was.</summary>
        public static bool Lighten(GameState g)
        {
            var inv = g.Pc.Inventory; var left = false;
            while (Inv.Overloaded(inv, g.Pc.Sheet))
            {
                var i = Enumerable.Range(0, inv.Items.Count).Where(k => Items.Has(inv.Items[k].Def) && Items.Def(inv.Items[k].Def) is { Weight: > 0 } d && d.Category is not ("key" or "note"))
                    .OrderByDescending(k => Inv.ItemWeight(inv.Items[k])).ThenBy(k => inv.Items[k].Def, StringComparer.Ordinal).Select(k => (int?)k).FirstOrDefault();
                if (i == null) break;
                inv.Items.RemoveAt(i.Value); left = true;
            }
            return left;
        }

        /// <summary>Somebody who fights has something to fight with: the walk buys nothing, and a story's fights went to bare hands that no
        /// armour let through. A gun in the hand if there is nothing, and rounds for it.</summary>
        public static void Arm(GameState g)
        {
            var inv = g.Pc.Inventory;
            if (Inv.ActiveWeapon(inv) == null) inv.Equipped[inv.Active] = Inv.MakeItem("w_revolver38");
            var rounds = Inv.CountItem(inv, "a_38");
            if (rounds < 60) Inv.AddItem(inv, Inv.MakeItem("a_38", 60 - rounds));
        }

        private void Wait(double minutes) { Expect(); Lapse(minutes); Settle(); }
        private void Expect() { if (Following) _then = Heard?.ToList() ?? new List<Beat>(); }
        private void Lapse(double minutes) { Note(new Beat { Kind = Beat.Wait, Map = _world == null ? null : Here.Map(G), Minutes = minutes }); G.Minutes += minutes; }

        /// <summary>Onto a trigger.</summary>
        private void Step(MapDef map, TriggerDef t)
        {
            _fired.Add(map.Id + "/" + t.Id); Words(t.Text);
            if (_world != null && t.Once != false) G.Flags[Trodden + map.Id + "." + t.Id] = true;
            var deep = _unasked; _unasked = 0;
            Note(new Beat { Kind = Beat.Step, Map = map.Id, Id = t.Id });
            _unasked = deep;
            Count("places", () => Logic.Apply(t.Effects, G, Q)); Settle();
        }

        /// <summary>The leads that make a conclusion, picked out in the notebook and put together.</summary>
        private bool Joined(ConclusionDef c)
        {
            Note(new Beat { Kind = Beat.Join, Id = c.Id });
            var made = Frontier.PutTogether(G, c.From, Registry.Conclusions, out _, Q) == Frontier.Fit.Whole;
            if (made) { Now.Joined++; Words(c.Text); Settle(); }
            return made;
        }

        /// <summary>Into a container, and all of it taken.</summary>
        private void Open(MapDef map, string id, ContainerDef def)
        {
            Note(new Beat { Kind = Beat.Open, Map = map.Id, Id = id });
            Count("locks", () =>
            {
                var rng = _world == null ? _rng : new SecondFace.Core.Rng(G.RngState != 0 ? G.RngState : 1u);   // (the game's own way)
                var o = Containers.Open(G, map.Id, id, def, rng);
                if (_world != null) G.RngState = rng.State;
                if (!o.Open) return;
                Now.Containers++; foreach (var i in o.Inv.Items) Inv.AddItem(G.Pc.Inventory, i); G.Pc.Inventory.Tolls += o.Inv.Tolls; o.Inv.Items.Clear(); o.Inv.Tolls = 0;
            });
        }

        private bool Won(Func<bool> chance)
        {
            var won = Following ? Took(b => b.Kind == Beat.Dust)?.Won ?? false : chance();
            Note(new Beat { Kind = Beat.Dust, Won = won }, true);
            return won;
        }

        /// <summary>The next of the record's unasked things that is so (null: it has none).</summary>
        private Beat Took(Func<Beat, bool> which)
        {
            var i = _then.FindIndex(b => which(b));
            if (i < 0) return null;
            var b = _then[i]; _then.RemoveAt(i);
            return b;
        }

        // ---- from map to map as the game goes

        /// <summary>The place of the open world that holds a map (Game Walkabout.PlaceOf).</summary>
        public string Holds(string map) => PlaceCells.For(map)?.Place ?? _world.Places.Values.FirstOrDefault(p => p.Map == map)?.Id ?? (_world.Places.ContainsKey(map) ? map : null);

        /// <summary>One way on from where the player is: through an exit (its key), or by the map to a place they know (null).</summary>
        public sealed class Hop { public string Exit, Place, Map; }

        /// <summary>The first of the ways that lead to a map (null: none does as things stand): the fewest exits, and by the map when that is
        /// shorter.</summary>
        public Hop Toward(string to)
        {
            while (true)
            {
                var hop = Found(to).TryGetValue(to, out var way) ? way.First : null;
                if (hop == null || hop.Exit != null || Road(hop) != null) return hop;
                _roadless.Add(G.LocationId + ">" + hop.Place);
            }
        }

        /// <summary>The journey to a place on the map, as the map screen reckons it (null: no road leads there from here).</summary>
        public Trip Road(Hop hop) => Journey.Plan(G, Registry.WorldMap, _world, G.LocationId, hop.Place, Clock.HourOf(G.Minutes));
        private readonly HashSet<string> _roadless = new();

        /// <summary>Every map one can get to as things stand.</summary>
        private IEnumerable<string> Ways() => Found(null).Keys.OrderBy(m => m, StringComparer.Ordinal).ToList();

        private Dictionary<string, (int Cost, Hop First)> Found(string to)
        {
            var from = Here.Map(G);
            var best = new Dictionary<string, (int Cost, Hop First)> { [from] = (0, null) }; var done = new HashSet<string>();
            while (true)
            {
                var at = best.Where(b => !done.Contains(b.Key)).OrderBy(b => b.Value.Cost).ThenBy(b => b.Key, StringComparer.Ordinal).Select(b => b.Key).FirstOrDefault();
                if (at == null || at == to) return best;
                done.Add(at);
                void Way(string map, string place, string exit, int cost)
                {
                    if (map == null || place == null || !Registry.Maps.ContainsKey(map)) return;
                    var c = best[at].Cost + cost;
                    if (!best.TryGetValue(map, out var was) || c < was.Cost) best[map] = (c, best[at].First ?? new Hop { Exit = exit, Place = place, Map = map });
                }
                foreach (var a in PlaceExits.Of(Registry.Maps[at])) if (a.Exit.To.Location != at && (a.Exit.If == null || Logic.Test(a.Exit.If, G))) Way(a.Exit.To.Location, Holds(a.Exit.To.Location), a.Key, 2);
                // (nobody goes on the road before the opening is done: Bootstrap.TravelTo)
                if (at == from && G.Flags.ContainsKey("kn_free_to_leave"))
                    foreach (var p in _world.Places.Values) if (p.Map != null && p.Id != G.LocationId && Journey.Known(G, p.Id) && !_roadless.Contains(G.LocationId + ">" + p.Id)) Way(p.Map, p.Id, null, 3);
            }
        }

        /// <summary>One way on: through the exit, or by road with its hours (and nobody met on it; <paramref name="seed"/>: the roll of a
        /// journey the game has made, of which the same comes).</summary>
        public void Go(Hop hop, uint seed = 0)
        {
            Expect();
            if (hop.Exit != null)
            {
                var a = PlaceExits.Of(Registry.Maps[Here.Map(G)]).Find(x => x.Key == hop.Exit);
                if (a.Exit.Effects != null) Logic.Apply(a.Exit.Effects, G, Q);
            }
            else
            {
                Lighten(G);
                var quiet = seed == 0 || G.LocationId == "cistern9" || Journey.Stopped(G) != null;
                if (G.LocationId == "cistern9") G.Flags["c9_left"] = true;
                var rng = new SecondFace.Core.Rng(seed != 0 ? seed : G.RngState != 0 ? G.RngState : 1u);
                Journey.Go(G, Registry.WorldMap, hop.Place, Road(hop), rng, Q, quiet);
                G.RngState = rng.State;
                for (var n = 0; n < 6 && Journey.Stopped(G) is { } stop; n++) Met(stop);
            }
            Arrive(hop.Place, hop.Map);
            Beats[Beats.Count - 1].Id = hop.Exit;
        }

        /// <summary>A journey stopped by somebody on the road: the word with them and what comes of it, and on.</summary>
        private void Met(RoadStop stop)
        {
            if (!Mirror) { if (stop.Dialogue != null) After(() => Talk(stop.Dialogue)); }
            else
                while (_then.Count > 0 && _then[0].Map == stop.Map)
                {
                    var n = _then.Count; var b = _then[0];
                    if (b.Kind == Beat.Fight) Fights(); else if (b.Tree != null) After(() => Talk(b.Tree));
                    if (_then.Count == n) _then.RemoveAt(0);
                }
            var rng = new SecondFace.Core.Rng(G.RngState != 0 ? G.RngState : 1u);
            Journey.GoOn(G, Registry.WorldMap, rng, Q);
            G.RngState = rng.State;
        }

        // ---- fights as the game had them

        /// <summary>The fights the game had next, each leaving whoever was in it as it left them there.</summary>
        private void Fights()
        {
            while (_then.Count > 0 && _then[0] is { Kind: Beat.Fight, How: null } f) { _then.RemoveAt(0); Fought(f); }
        }

        private void Fought(Beat f)
        {
            Now.Fights++; Note(new Beat { Kind = Beat.Fight, Map = f.Map, Said = f.Said, Won = f.Won }, true);
            foreach (var n in f.Left ?? new Dictionary<string, NpcSave>())
            {
                if (n.Value.Dead == true && !Dead(n.Key) && Registry.Npcs.ContainsKey(n.Key)) { Now.Foes++; Count("fights", () => SecondFace.Core.Stats.Sheet.AddXp(G.Pc.Sheet, CombatRules_KillXp(n.Key))); }
                G.Npcs[n.Key] = n.Value;
            }
            Count("quests", () => Q.Update());
            Asked();
        }

        /// <summary>Whoever here has turned on the player and is still to be fought.</summary>
        public List<NpcPlacement> Enemies() =>
            (Registry.Maps[Here.Map(G)].Npcs ?? new List<NpcPlacement>()).Where(p => Stands(p) && Registry.Npcs.TryGetValue(p.Def, out var d)
                && (d.HostileIf != null && Logic.Test(d.HostileIf, G) || G.Npcs.TryGetValue(p.Def, out var s) && s.Hostile == true)
                && !Deaths.HasYielded(G, p.Def, p.Id, Here.Map(G))).ToList();

        /// <summary>Those who gave up a fight, or got away from it, and live.</summary>
        public List<string> GaveUp() => G.Npcs.Where(n => n.Value.Yielded == true && n.Value.Dead != true && Registry.Npcs.ContainsKey(n.Key)).Select(n => n.Key).ToList();

        /// <summary>They fall, whether the game saw it or not: the story goes on as it was planned.</summary>
        public void Falls(IEnumerable<string> who)
        {
            var map = Here.Map(G);
            foreach (var id in who)
            {
                var posts = (Registry.Maps[map].Npcs ?? new List<NpcPlacement>()).Where(p => p.Def == id || p.Id == id).ToList();
                if (posts.Count == 0) Deaths.Fell(G, id); else foreach (var p in posts) Deaths.Fell(G, p.Def, p.Id, map);
            }
            Expect(); Settle();
        }

        /// <summary>The player has gone to them: the fight there, and what comes of it.</summary>
        public bool Face() { Expect(); Turned(); Settle(); return true; }

        /// <summary>To a map, by whatever ways lead there: false when none does.</summary>
        public bool To(string map)
        {
            for (var n = 0; n < 24; n++)
            {
                if (Here.Map(G) == map) return true;
                var hop = Toward(map);
                if (hop == null) return false;
                Go(hop);
            }
            return false;
        }

        /// <summary>Goes to where a deed was done, waits for its time of day and for whoever is asleep if need be (<paramref name="hour"/>), as the
        /// game does, and does it.</summary>
        public bool Make(Beat b, bool hour = true)
        {
            if (Finished) return false;
            if (b.Map != null && b.Kind is not (Beat.Party or Beat.Camp or Beat.Join or Beat.Read or Beat.Go) && !To(b.Map)) return false;
            if (hour) { Hour(b); if (Up(b) is > 0 and < 1440 and var up) Wait(up); if (Due(b) is > 0 and var due) Wait(due); }
            return Do(b);
        }

        /// <summary>A story where a whole camp has just turned on the player and nobody has fallen, at an hour of the night (past midnight two are
        /// on watch by the ways in, the yard's own about, the rest in their tents) or at another: of the first of <paramref name="plans"/> that has
        /// such a deed. (It was looked for in one plan, whose next making went another way.)</summary>
        public static StoryWalk AmongEnemies(IEnumerable<StoryPlan> plans, WorldLayout world, double hour = 1.5)
        {
            foreach (var plan in plans)
            {
                var n = plan.Deeds.FindIndex(d => d.Kind == Beat.Step && d.Map == "overpass" && d.Id == "gate" && d.Then.Any(t => t.Kind == Beat.Fight));
                if (n < 0) continue;
                var w = plan.Until(n, world); w.Mirror = true;
                if (!w.To("overpass") || !w.Do(plan.Deeds[n])) continue;
                w.G.Minutes = Math.Floor(w.G.Minutes / 1440) * 1440 + 1440 + hour * 60; Arm(w.G);
                return w;
            }
            return null;
        }

        /// <summary>How long it is till somebody the day has asleep or away is up (minutes; a whole day and more: never).</summary>
        public double Up(Beat b)
        {
            if (b.Kind != Beat.Talk || b.Map == null || Post(b) is not { } post || !Registry.Npcs.TryGetValue(post.Def, out var def)) return 0;
            var hour = G.Minutes / 60 % 24; var up = 0d;
            while (up < 24 && Routine.Hidden(Routine.Now(post, def, hour + up))) up += 0.5;
            return up * 60;
        }
        private static NpcPlacement Post(Beat b) => Registry.Maps[b.Map].Npcs?.Find(p => (p.Id ?? p.Def) == b.Id);

        /// <summary>How long it is till the day brings what a deed waits for: somebody who comes, a word that is sent, at an hour of the
        /// clock with the player in the place (minutes; nought: it is so already, or nothing of the kind is on its way). When that is
        /// hangs on what the player did all day, so a story written down does not say it.</summary>
        public double Due(Beat b)
        {
            if (b.Map == null || b.Map != Here.Map(G)) return 0;
            var waits = b.Kind == Beat.Talk ? Post(b)?.If : b.Kind == Beat.Step ? Registry.Maps[b.Map].Triggers?.Find(t => t.Id == b.Id)?.If : null;
            if (waits == null || Logic.Test(waits, G)) return 0;
            var least = 0d;
            foreach (var e in Registry.WorldEvents.Values)
            {
                if (e.At?.Hour is not { } hour || e.At.Day != null || G.World.Events.ContainsKey(e.Id) || e.At.Where != null && !Here.Is(G, e.At.Where) || e.ArmedIf != null && !Logic.Test(e.ArmedIf, G)) continue;
                var g = StoryPlan.Copy(G); Logic.Apply(e.Effects, g);
                if (!Logic.Test(waits, g)) continue;
                var till = (hour * 60 - G.Minutes % 1440 + 1440) % 1440 + 1;
                if (least == 0 || till < least) least = till;
            }
            return least;
        }

        /// <summary>What a deed upon a trigger that has fired before its time comes to: the words that were to be said there, with somebody who
        /// stands there and has the same conversation (null: nobody does).</summary>
        public Beat Instead(Beat b, Beat talk)
        {
            var p = Registry.Maps[b.Map].Npcs?.Find(p => Stands(p) && (p.Dialogue ?? (Registry.Npcs.TryGetValue(p.Def, out var d) ? d.Dialogue : null)) == talk.Tree);
            return p == null ? null : new Beat { Kind = Beat.Talk, Map = b.Map, Id = p.Id ?? p.Def, Tree = talk.Tree, Minutes = -1, Said = talk.Said, Then = b.Then.Where(t => t != talk).ToList() };
        }

        /// <summary>Does one thing of a record again: false when it cannot be done as things stand.</summary>
        public bool Do(Beat b)
        {
            if (Finished) return false;
            Following = true; _then = b.Then.ToList(); _lines = b.Said.ToList();
            var here = Here.Map(G);
            if (b.Kind == Beat.Go) return b.Map != here && To(b.Map);
            if (b.Kind == Beat.Far) { if (Journey.Known(G, b.Place)) return false; G.World.KnownLocations.Add(b.Place); Note(new Beat { Kind = Beat.Far, Place = b.Place }); return true; }
            if (b.Kind == Beat.Wait) { Wait(b.Minutes); return true; }
            if (b.Kind == Beat.Join) return Registry.Conclusions.TryGetValue(b.Id, out var c) && Frontier.Ripe(G, Registry.Conclusions).Contains(c) && Joined(c);
            if (b.Kind is Beat.Party or Beat.Camp or Beat.Read) return There(b.Kind, b.Id) && Spoken(b);
            if (b.Map != here) return false;
            var map = Registry.Maps[here];
            if (b.Kind == Beat.Step)
            {
                var t = map.Triggers?.Find(x => x.Id == b.Id);
                if (t == null || t.Once != false && _fired.Contains(map.Id + "/" + t.Id) || !Logic.Test(t.If, G)) return false;
                Step(map, t);
                return true;
            }
            if (b.Kind == Beat.Open)
            {
                if (map.Containers == null || !map.Containers.TryGetValue(b.Id, out var def)) return false;
                Open(map, b.Id, def); Settle();
                return true;
            }
            return There(b.Kind, b.Id) && Spoken(b);
        }

        /// <summary>Waits for the time of day a thing was done at, if it is another now (a night's work is a night's).</summary>
        public void Hour(Beat b) { if (Off(b) > 0) Wait(Off(b)); }

        /// <summary>How long it is till then (minutes; nought when it is near enough that time now, or any time will do). Where the hour is
        /// asked for by what is done there, near enough is as long as it answers the same.</summary>
        public double Off(Beat b)
        {
            if (b.Minutes < 0 || b.Kind is Beat.Wait or Beat.Go or Beat.Far or Beat.Join) return 0;
            var off = (b.Minutes - G.Minutes % 1440 + 1440) % 1440; var hours = Hours(b);
            if (hours.Count == 0) return off > 180 && off < 1260 ? off : 0;
            return hours.Any(h => Within(h, b.Minutes) != Within(h, G.Minutes % 1440)) ? off : 0;
        }
        private static bool Within((double From, double To) h, double minutes)
        {
            var at = minutes / 60;
            return h.From <= h.To ? at >= h.From && at < h.To : at >= h.From || at < h.To;
        }

        /// <summary>The hours of the clock that decide what comes of a deed: those its trigger or its person waits for, those its
        /// conversations begin otherwise at, and those of the answers it gives.</summary>
        public static List<(double From, double To)> Hours(Beat b)
        {
            var hours = new List<(double, double)>();
            void Of(JToken t)
            {
                if (t is not JObject o) return;
                foreach (var h in o.DescendantsAndSelf().OfType<JObject>().Select(x => x["hour"]).OfType<JObject>()) hours.Add(((double)h["from"], (double)h["to"]));
            }
            if (b.Map != null && b.Kind == Beat.Talk) Of(Post(b)?.If);
            if (b.Map != null && b.Kind == Beat.Step) Of(Registry.Maps[b.Map].Triggers?.Find(t => t.Id == b.Id)?.If);
            foreach (var t in b.Then.Prepend(b))
            {
                if (t.Tree == null || !Registry.Dialogues.TryGetValue(t.Tree, out var tree)) continue;
                foreach (var s in tree.Start) Of(s.If);
                foreach (var n in tree.Nodes)
                    for (var i = 0; i < n.Value.Options.Count; i++)
                        if (t.Said.Contains(n.Value.Options[i].Id ?? $"{t.Tree}.{n.Key}.{i}")) Of(n.Value.Options[i].If);
            }
            return hours;
        }

        /// <summary>Whether somebody, or a thing, is here to be talked to.</summary>
        private bool There(string kind, string id)
        {
            if (kind is Beat.Party or Beat.Camp) return G.World.Party.Contains(id);
            if (kind == Beat.Read) return G.Pc.Inventory.Items.Any(i => i.Def == id);
            var map = Registry.Maps[Here.Map(G)];
            if (kind == Beat.Look) return map.Talk != null && map.Talk.ContainsKey(id);
            var p = map.Npcs?.Find(x => (x.Id ?? x.Def) == id);
            if (p == null || !Stands(p)) return false;
            _last = p.Def; _post = p.Id;
            return true;
        }

        private bool Spoken(Beat b) { var n = Now.Talks; Purse(G); Talk(b.Tree, b.Id, b.Kind); return Now.Talks > n; }

        /// <summary>The record's next answer that can be given; when it has none left, the way out, else what was not said yet.</summary>
        private string Next(List<OptionView> open, HashSet<string> said)
        {
            var i = _lines.FindIndex(l => open.Any(o => o.Id == l));
            if (i >= 0) { var line = _lines[i]; _lines.RemoveRange(0, i + 1); return line; }
            _lines.Clear();
            return (open.Find(o => o.Exit) ?? open.Find(o => !said.Contains(o.Id)) ?? open.FirstOrDefault())?.Id;
        }
    }
}
