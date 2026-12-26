using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Dialogue;
using SecondFace.Core.Inventory;
using SecondFace.Core.Npc;
using SecondFace.Core.Scene;
using SecondFace.Core.State;
using SecondFace.Core.Stats;

namespace SecondFace.Core.World
{
    /// <summary>A journey broken off on the road by something that wants the player there: where on which road, who is
    /// waiting, and where the player was going. Kept in the save (<see cref="WorldState.Trip"/>).</summary>
    public sealed class RoadStop
    {
        public string To, LegFrom, LegTo;
        /// <summary>Where the roads to <see cref="To"/> end (a city's district is reached by the city's own), and whether this
        /// road is the last of them.</summary>
        public string End;
        public bool Last;
        /// <summary>How far along the leg, 0 to 1 from <see cref="LegFrom"/>, and the hours of it still to walk.</summary>
        public double Along, HoursLeft;
        public string Encounter, Map, Dialogue;
        public List<EncounterNpc> Npcs = new();
        /// <summary>Whoever was waiting has had their say (it is not opened again on a load).</summary>
        public bool Met;
        /// <summary>The player has been asked whether to go on (once; after that the map offers it).</summary>
        public bool Asked;
        /// <summary>The player saw them first (<c>spot_ambush</c>, or by their tracks) and may still go round them, unseen: asked before anyone speaks.</summary>
        public bool Spotted;
    }

    /// <summary>What a journey, or the part of it just made, came to.</summary>
    public sealed class JourneyResult
    {
        /// <summary>Null when the player got there.</summary>
        public RoadStop Stop;
        public List<Discovery> Seen = new();
        /// <summary>The passing things, as they are told.</summary>
        public List<string> Passed = new();
        /// <summary>What a forager picked up on the way, by item.</summary>
        public Dictionary<string, int> Foraged = new();
    }

    /// <summary>
    /// A journey by the map (the web game's travelTo, DESIGN_UNITY §5.6): the hours pass leg by leg and the world lives
    /// them; hidden places near the way are made out; the road's trouble is rolled, and work the player took on that road
    /// is there whatever the roll. A passing thing is told and the journey goes on; one with people in it stops the
    /// journey at that point of the road, in the open world, and the player goes on from there when they like. The road
    /// asks at most once a journey: after a stop the rest of it is quiet, but for the player's own work. The rides (the
    /// Line, the barges, the caravan, the tide boat) are taken at their boards, where the content sells them.
    /// </summary>
    public static class Journey
    {
        /// <summary>The page the passing things are told on, and the question whether to go on.</summary>
        public const string Page = "d_road_page", Question = "d_road_go_on";
        /// <summary>What <see cref="Question"/>'s yes asks the game for.</summary>
        public const string GoOnEvent = "journey";

        public static RoadStop Stopped(GameState g) => g.World.Trip is JObject o && o.ContainsKey(nameof(RoadStop.LegFrom)) ? o.ToObject<RoadStop>() : null;
        public static void Keep(GameState g, RoadStop s) => g.World.Trip = s == null ? null : JObject.FromObject(s);

        /// <summary>The places on the player's map: walked to, told of (what a conversation teaches as <c>loc_&lt;id&gt;</c>), or
        /// made out from the way.</summary>
        public static bool Known(GameState g, string id) => g.World.KnownLocations.Contains(id) || g.World.Knowledge.Contains("loc_" + id);

        /// <summary>Makes a journey on foot, its hours lived. <paramref name="quiet"/>: the road's own trouble is not rolled.</summary>
        public static JourneyResult Go(GameState g, WorldMap m, string to, Trip trip, Rng rng, ILogicHost host = null, bool quiet = false)
        {
            var r = new JourneyResult();
            Keep(g, null);
            var out0 = g.Minutes;
            for (var i = 0; i < trip.Legs.Count; i++)
            {
                var leg = trip.Legs[i];
                foreach (var d in Roads.DiscoveriesOnLeg(g, m, leg, id => Known(g, id)))
                {
                    g.World.Knowledge.Add("loc_" + d.Id);
                    r.Seen.Add(d);
                    Discoveries.Found(g, host);
                }
                var e = quiet ? Quest.Jobs.On(g, leg) : Roads.Roll(g, m, leg, Registry.RoadEncounters, rng);
                // (work waits at its own point of the road: not on the part of it left out)
                double? at = e?.Along is double a ? (e.AlongFrom == leg.To ? 1 - a : a) : null;
                // (nor again at the very point the player sets off from, having walked away from it)
                if (at < leg.Enter || at > leg.Leave || leg.Enter > 0 && at - leg.Enter < 1e-6) e = null;
                if (e != null && e.Once == true) g.World.RoadSeen.Add(e.Id);
                if (e?.Map == null)
                {
                    Live(g, leg.Hours, host);
                    if (e == null) continue;
                    Logic.Apply(e.Effects, g, host);
                    if (!string.IsNullOrEmpty(e.Text)) r.Passed.Add(e.Text);
                    continue;
                }
                var share = leg.Leave - leg.Enter;
                var along = at ?? Math.Round(leg.Enter + share * rng.Range(0.35, 0.65), 3);
                var done = share > 0 ? (along - leg.Enter) / share : 1;
                Live(g, leg.Hours * done, host);
                r.Stop = new RoadStop
                {
                    To = to, End = trip.End ?? to, Last = i == trip.Legs.Count - 1,
                    LegFrom = leg.From, LegTo = leg.To, Along = along, HoursLeft = leg.Hours * (1 - done),
                    Encounter = e.Id, Map = e.Map, Dialogue = e.Dialogue, Npcs = e.Npcs ?? new List<EncounterNpc>(),
                    // (whoever waits there for work the player took is no ambush)
                    Spotted = e.Along == null && e.Npcs is { Count: > 0 } && (Sheet.HasFlag(g.Pc.Sheet, "spot_ambush") || Sheet.HasFlag(g.Pc.Sheet, "m_surv_tracker") || Ranks.Forewarned(g, m, leg.From, leg.To)),
                };
                Forage(g, r, g.Minutes - out0, rng);
                Keep(g, r.Stop);
                g.LocationId = e.Map; g.MapId = null;
                return r;
            }
            if (trip.Legs.Count == 0) Live(g, trip.Hours, host);
            Forage(g, r, g.Minutes - out0, rng);
            Arrive(g, to);
            return r;
        }

        /// <summary>Those who know the land eat and drink off it as they go (<c>forage</c>): something of each for every six hours on
        /// the road, and never more than a pack has room for.</summary>
        private static void Forage(GameState g, JourneyResult r, double minutes, Rng rng)
        {
            if (minutes <= 0 || !Sheet.HasFlag(g.Pc.Sheet, "forage")) return;
            foreach (var item in new[] { "c_water", "c_fruit" })
            {
                var n = Math.Min(6, (int)Math.Floor(minutes / 360 + rng.Next()));
                if (n < 1 || !Items.Has(item)) continue;
                Inv.AddItem(g.Pc.Inventory, Inv.MakeItem(item, n));
                r.Foraged[item] = n;
            }
        }

        /// <summary>How fast the player covers ground, against anybody.</summary>
        public static double Pace(GameState g) => Sheet.HasFlag(g.Pc.Sheet, "fast_travel") ? 1.25 : 1;

        /// <summary>From where the journey broke off, on: the rest of that road, then whatever the way is from its end.</summary>
        public static JourneyResult GoOn(GameState g, WorldMap m, Rng rng, ILogicHost host = null)
        {
            var s = Stopped(g);
            if (s == null) return null;
            Keep(g, null);
            Live(g, s.HoursLeft, host);
            if (s.Last) { Arrive(g, s.To); return new JourneyResult(); }
            var trip = Rest(g, m, s);
            if (trip == null) { Arrive(g, s.LegTo); return new JourneyResult(); }
            return Go(g, m, s.To, trip, rng, host, true);
        }

        /// <summary>The hours a broken-off journey still wants.</summary>
        public static double HoursLeft(GameState g, WorldMap m, RoadStop s) => s.HoursLeft + (s.Last ? 0 : Rest(g, m, s)?.Hours ?? 0);

        // (on foot from here: a ride is a journey of its own, and is asked for at its stop)
        private static Trip Rest(GameState g, WorldMap m, RoadStop s) => Plan(g, m, s.LegTo, s.End, Clock.HourOf(g.Minutes));

        /// <summary>The same, for every place of the open world: a city's districts are none of the world map's, and are walked
        /// to from the city's own gate (a few minutes; within the city, from one to the other).</summary>
        public static Trip Plan(GameState g, WorldMap m, WorldLayout w, string from, string to, double hour)
        {
            if (from == null || to == null || from == to) return null;
            string a = Gate(g, m, w, from), b = Gate(g, m, w, to);
            if (a == null || b == null) return null;
            if (a != b) { var way = Plan(g, m, a, b, hour); if (way != null) way.End = b; return way; }
            return w.Places.TryGetValue(from, out var p) && w.Places.TryGetValue(to, out var q)
                ? new Trip { Hours = Math.Round(Math.Sqrt(Sq(p.Centre[0] - q.Centre[0]) + Sq(p.Centre[1] - q.Centre[1])) / 3000, 2), End = b }
                : null;
        }

        private static string Gate(GameState g, WorldMap m, WorldLayout w, string id)
        {
            if (m.Locations.ContainsKey(id) || Beside(g, m, id) != null) return id;
            if (!w.Places.TryGetValue(id, out var p) || p.Centre == null) return null;
            string best = null; var near = double.MaxValue;
            foreach (var q in w.Places.Values)
            {
                if (q.Centre == null || !m.Locations.ContainsKey(q.Id)) continue;
                var d = Sq(q.Centre[0] - p.Centre[0]) + Sq(q.Centre[1] - p.Centre[1]);
                if (d < near) { near = d; best = q.Id; }
            }
            return best;
        }

        /// <summary>The quickest walk between two places the map can show: the world's own places, the ruins by its roads, and
        /// (as <paramref name="from"/>, by its map's id) the point of the road the player's journey broke off at. Null when no
        /// known way leads there.</summary>
        public static Trip Plan(GameState g, WorldMap m, string from, string to, double hour)
        {
            if (from == null || to == null || from == to) return null;
            var a = Beside(g, m, from); var b = Beside(g, m, to);
            if (a is { } p && b is { } q && ReferenceEquals(p.Road, q.Road))
                return Joined(g, new List<TripLeg> { q.Along >= p.Along ? Part(m, p.Road, true, p.Along, q.Along) : Part(m, p.Road, false, 1 - p.Along, 1 - q.Along) });
            Trip best = null;
            foreach (var (start, lead) in Ends(m, from, a, true))
                foreach (var (end, tail) in Ends(m, to, b, false))
                {
                    var legs = new List<TripLeg>();
                    if (lead != null) legs.Add(lead);
                    if (start != end)
                    {
                        var way = Travel.PlanTrip(m, start, end, new TravelOptions { Known = id => Known(g, id) || id == start || id == end, Hour = hour });
                        if (way == null) continue;
                        legs.AddRange(way.Legs);
                    }
                    if (tail != null) legs.Add(tail);
                    var trip = Joined(g, legs);
                    if (best == null || trip.Hours < best.Hours) best = trip;
                }
            return best;
        }

        private static Trip Joined(GameState g, List<TripLeg> legs)
        {
            // (less time on a road is less of its trouble too)
            var pace = Pace(g);
            foreach (var l in legs) if (!l.Ride) { l.Hours /= pace; l.Risk /= pace; }
            return new Trip { Legs = legs, Hours = Math.Round(legs.Sum(l => l.Hours), 1) };
        }

        /// <summary>The road a ruin, or a broken-off journey, is by (null for a place of the world's own).</summary>
        private static (RouteDef Road, double Along)? Beside(GameState g, WorldMap m, string id)
        {
            if (m.Locations.ContainsKey(id)) return null;
            string from, to; double along;
            if (Stopped(g) is { } s && s.Map == id) { from = s.LegFrom; to = s.LegTo; along = s.Along; }
            else if (Quest.Ruins.Site(id) is { } site) { var i = site.Road.IndexOf('-'); from = site.Road.Substring(0, i); to = site.Road.Substring(i + 1); along = site.Along; }
            else return null;
            var r = m.Routes.Find(x => (x.A == from && x.B == to) || (x.A == to && x.B == from));
            return r == null ? null : (r, r.A == from ? along : 1 - along);
        }

        /// <summary>The world-map places one sets out from, or ends at, for a place on the map, each with the part of a road
        /// between.</summary>
        private static IEnumerable<(string Id, TripLeg Leg)> Ends(WorldMap m, string id, (RouteDef Road, double Along)? by, bool leaving)
        {
            if (m.Locations.ContainsKey(id)) { yield return (id, null); yield break; }
            if (by is not { } p) yield break;
            yield return (p.Road.A, leaving ? Part(m, p.Road, false, 1 - p.Along, 1) : Part(m, p.Road, true, 0, p.Along));
            yield return (p.Road.B, leaving ? Part(m, p.Road, true, p.Along, 1) : Part(m, p.Road, false, 0, 1 - p.Along));
        }

        /// <summary>A part of a road, walked <paramref name="on"/> from its A to its B or back.</summary>
        private static TripLeg Part(WorldMap m, RouteDef r, bool on, double enter, double leave)
        {
            var hours = (Travel.OverlandHours(m, r, "foot") ?? 24) * (leave - enter);
            return new TripLeg { From = on ? r.A : r.B, To = on ? r.B : r.A, Enter = enter, Leave = leave, Mode = "foot", Hours = hours, Risk = Math.Min(0.95, r.Danger * (hours / 24)) };
        }

        private static void Live(GameState g, double hours, ILogicHost host)
        {
            // (one the waste has made mends on the road as others do lying down, and so does whoever goes with them)
            if (Sheet.HasFlag(g.Pc.Sheet, "m_surv_wasteborn")) foreach (var s in Traits.Together(g)) Camp.Heal(s, hours);
            g.Minutes += Math.Round(hours * 60);
            Elapsed.Step(g, host, road: true);
        }

        private static void Arrive(GameState g, string to)
        {
            g.World.At = to;
            g.LocationId = to; g.MapId = null;
            g.Spot = null;
            if (!g.World.KnownLocations.Contains(to)) g.World.KnownLocations.Add(to);
        }

        /// <summary>The people of a stop as its map's own (the places' people are read from the maps); of nobody's, when null.</summary>
        public static void Register(RoadStop s)
        {
            foreach (var id in Registry.RoadEncounters.Values.Select(e => e.Map).Where(x => x != null).Distinct())
                if (Registry.Maps.TryGetValue(id, out var map)) map.Npcs = new List<NpcPlacement>();
            if (s == null || !Registry.Maps.TryGetValue(s.Map, out var on)) return;
            foreach (var n in s.Npcs)
            {
                var spot = SpotOf(on, n.Spot);
                on.Npcs.Add(new NpcPlacement
                {
                    Def = n.Def, Id = n.Id, X = spot.X, Y = spot.Y, Facing = n.Facing,
                    Dialogue = n.Dialogue ?? s.Dialogue, Schedule = new List<ScheduleEntry>(),
                });
            }
        }

        private static Tile SpotOf(MapDef map, string id) => map.Spots != null && id != null && map.Spots.TryGetValue(id, out var t) ? t : Here(map);
        private static Tile Here(MapDef map) => map.Spots != null && map.Spots.TryGetValue("here", out var t) ? t : new Tile();

        /// <summary>A spot of a roadside map as metres from where the traveller stands: on along their way, and off to its right
        /// (the maps are drawn with the way running left to right).</summary>
        public static (double On, double Right) Offset(MapDef map, string spot)
        {
            var h = Here(map); var t = SpotOf(map, spot);
            return ((t.X - h.X) * PlacePlan.Tile, (t.Y - h.Y) * PlacePlan.Tile);
        }

        /// <summary>The passing things of a journey as a page to be read, one after another (null when there is nothing to
        /// tell). Its <paramref name="next"/> and <paramref name="last"/> are the words to turn it by.</summary>
        public static DialogueDef Tell(IReadOnlyList<string> lines, string next, string last)
        {
            if (lines.Count == 0) return null;
            var d = new DialogueDef { Id = Page, Owner = "narrator", Start = new List<StartDef> { new() { Node = "p0" } }, Nodes = new Dictionary<string, NodeDef>() };
            for (var i = 0; i < lines.Count; i++)
                d.Nodes["p" + i] = new NodeDef
                {
                    Speaker = "narrator", Text = lines[i],
                    Options = new List<OptionDef> { i + 1 < lines.Count ? new() { Text = next, Next = "p" + (i + 1), Repeat = true } : new() { Text = last, Exit = true, Repeat = true } },
                };
            Registry.Dialogues[Page] = d;
            return d;
        }

        /// <summary>Whether to go on, asked where the journey broke off (or anything else that is asked with a yes and a no: what a yes
        /// raises is <paramref name="then"/>).</summary>
        public static DialogueDef Ask(string question, string yes, string no, string then = GoOnEvent)
        {
            var d = new DialogueDef
            {
                Id = Question, Owner = "narrator", Start = new List<StartDef> { new() { Node = "ask" } },
                Nodes = new Dictionary<string, NodeDef>
                {
                    ["ask"] = new()
                    {
                        Speaker = "narrator", Text = question, Again = question,
                        Options = new List<OptionDef>
                        {
                            new() { Text = yes, Exit = true, Repeat = true, Effects = new JArray { new JObject { ["event"] = then } } },
                            new() { Text = no, Exit = true, Repeat = true },
                        },
                    },
                },
            };
            Registry.Dialogues[Question] = d;
            return d;
        }

        /// <summary>A point of the road between two places: where, and which way on. <paramref name="stands"/> says whether people
        /// can stand about there (dry, not in a town); the road is searched outward from <paramref name="along"/> for such a
        /// point. Two places with no road drawn between them: the straight way.</summary>
        public static (float X, float Z, float DirX, float DirZ)? Point(WorldLayout w, string from, string to, double along, Func<float, float, bool> stands)
        {
            var pts = Way(w, from, to);
            if (pts == null) return null;
            var s = new double[pts.Count];
            for (var i = 1; i < pts.Count; i++) s[i] = s[i - 1] + Math.Sqrt(Sq(pts[i][0] - pts[i - 1][0]) + Sq(pts[i][1] - pts[i - 1][1]));
            var len = s[pts.Count - 1];
            if (len < 1) return null;
            (float, float, float, float) At(double d)
            {
                var i = 1; while (i < pts.Count - 1 && s[i] < d) i++;
                double seg = Math.Max(1e-6, s[i] - s[i - 1]), t = (d - s[i - 1]) / seg;
                float ax = pts[i - 1][0], az = pts[i - 1][1], bx = pts[i][0], bz = pts[i][1];
                return ((float)(ax + (bx - ax) * t), (float)(az + (bz - az) * t), (float)((bx - ax) / seg), (float)((bz - az) / seg));
            }
            var middle = Math.Max(0, Math.Min(1, along)) * len;
            const double Pace = 12;
            for (var k = 0; k * Pace < len; k++)
                foreach (var d in k == 0 ? new[] { middle } : new[] { middle + k * Pace, middle - k * Pace })
                {
                    if (d < 0 || d > len) continue;
                    var p = At(d);
                    if (stands == null || stands(p.Item1, p.Item2)) return p;
                }
            return null;
        }

        private static double Sq(double v) => v * v;

        private static List<float[]> Way(WorldLayout w, string from, string to)
        {
            foreach (var way in w.Roads.Concat(w.Rails))
            {
                if (way.Points.Count < 2) continue;
                if (way.Id == from + "-" + to) return way.Points;
                if (way.Id == to + "-" + from) return Enumerable.Reverse(way.Points).ToList();
            }
            return w.Places.TryGetValue(from, out var a) && w.Places.TryGetValue(to, out var b) ? new List<float[]> { a.Centre, b.Centre } : null;
        }
    }
}
