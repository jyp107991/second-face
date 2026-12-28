using System;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Scene;
using SecondFace.Core.State;
using SecondFace.Core.World;

namespace SecondFace.Core.Npc
{
    /// <summary>
    /// The background people of a place (P4.13 step 5; port of npc/extras.ts, the owner's note: everywhere alive with
    /// people of every function): a map says how many of what trade work, sit, lean, talk or wander where and when
    /// (<see cref="ExtrasDef"/>), and they are made from the map's seed, the same people every time. Each is a person of
    /// their own (<see cref="Bodies"/>: sex, body, face, a first name from their ancestry), dressed for their trade
    /// (the outfit rules), with a routine: at their spot through their hours (a spot's name says what is done there:
    /// <c>*_work</c>, <c>*_sit</c>, <c>*_lean</c>, <c>*_pair_a/b</c> two talking), or wandering about a tile of their
    /// area; away outside their hours. They talk the trade's small talk (<c>d_x_&lt;role&gt;</c>) and bark; they are
    /// not in the notebook.
    /// </summary>
    public static class Extras
    {
        public sealed class Extra
        {
            public NpcDef Def;
            public NpcPlacement Placement;
            public bool Male;
            public PlayerLook Look;
            /// <summary>Where they keep: a spot of the map, else a tile of its area.</summary>
            public string Spot;
            public Tile At;
        }

        public static readonly string[] DefaultRoles = { "settler", "settler", "labourer", "trader" };

        /// <summary>The share of men in a trade, out here (the rest women).</summary>
        public static double MaleShare(string role) => role switch
        {
            "raider" => 0.75, "guard" => 0.7, "labourer" => 0.65, "nomad" => 0.55, "fisher" => 0.6,
            "medic" => 0.4, "pilgrim" => 0.45, "street" => 0.5, "gilded" => 0.5, _ => 0.5,
        };

        private static readonly Dictionary<string, (string[] M, string[] F)> Names = new()
        {
            ["west_african"] = (new[] { "Kofi", "Sekou", "Abel", "Tunde", "Ezra", "Femi", "Jonah", "Obi" }, new[] { "Ama", "Nia", "Efua", "Adaeze", "Sade", "Mabel", "Tiwa", "Ruth" }),
            ["east_african"] = (new[] { "Dawit", "Tesfa", "Abram", "Yonas", "Kal", "Samuel", "Biruk", "Eli" }, new[] { "Hana", "Sena", "Marta", "Liya", "Rahel", "Tigist", "Adina", "Selam" }),
            ["north_european"] = (new[] { "Lars", "Tom", "Piet", "Arne", "Jory", "Bram", "Cal", "Wil" }, new[] { "Greta", "Ida", "Ann", "Lotte", "Maren", "Edda", "Jen", "Sig" }),
            ["mediterranean"] = (new[] { "Luca", "Dario", "Tomas", "Elio", "Nico", "Sal", "Marco", "Rafe" }, new[] { "Lena", "Rosa", "Mira", "Ines", "Carla", "Bea", "Noor", "Pia" }),
            ["south_asian"] = (new[] { "Arjun", "Ravi", "Dev", "Kiran", "Sam", "Vik", "Anil", "Raj" }, new[] { "Priya", "Asha", "Meera", "Nila", "Tara", "Riya", "Suni", "Veda" }),
            ["east_asian"] = (new[] { "Jin", "Hiro", "Wen", "Taeo", "Kenji", "Min", "Bo", "Ren" }, new[] { "Mei", "Yuki", "Hana", "Lin", "Sora", "Ji", "Aya", "Rin" }),
            ["southeast_asian"] = (new[] { "Bayu", "Arif", "Tono", "Kai", "Dion", "Nam", "Rizal", "Teo" }, new[] { "Sari", "Dewi", "Mai", "Lia", "Ana", "Nita", "Thuy", "Kim" }),
            ["indigenous_american"] = (new[] { "Tahoma", "Niko", "Ahanu", "Cal", "Mato", "Eli", "Ren", "Sol" }, new[] { "Ayla", "Nita", "Kaya", "Wren", "Tala", "Mina", "Sora", "Ona" }),
            ["latin_american"] = (new[] { "Mateo", "Luis", "Javi", "Tomas", "Rafa", "Nico", "Emilio", "Cruz" }, new[] { "Lucia", "Ana", "Sol", "Marisol", "Paz", "Ines", "Vera", "Rocio" }),
        };

        /// <summary>Given names by people, men's and women's (the crowd's, and the people of paid work).</summary>
        public static IReadOnlyDictionary<string, (string[] M, string[] F)> NamePools => Names;

        // (true wherever they are said, by a neighbour as by a stranger: what belongs to one place is in its map's own barks)
        private static readonly Dictionary<string, string[]> RoleBarks = new()
        {
            ["settler"] = new[] { "Mind yourself.", "Long day.", "Boots off if you're coming in.", "It'll hold. It held last year." },
            ["labourer"] = new[] { "Back's gone. Don't get old.", "Two more loads and I'm done.", "Mind the rope." },
            ["trader"] = new[] { "Looking or buying?", "I said the price. Don't ask twice.", "Handle it and it's yours." },
            ["drifter"] = new[] { "Don't.", "Spare a water?", "I was somewhere once." },
            ["pilgrim"] = new[] { "The sky is open.", "Bless you, friend.", "We bury under the sky." },
            ["raider"] = new[] { "What are you looking at.", "Keep walking.", "Hands where I can see them." },
            ["guard"] = new[] { "Move along.", "Nothing to see.", "Keep it civil." },
            ["nomad"] = new[] { "Horses first.", "Weather's turning.", "Trade or go." },
            ["street"] = new[] { "Got a light?", "Not here. Not tonight.", "Everyone's got a price." },
            ["medic"] = new[] { "Wash it. Then come back.", "Don't pick at it." },
        };

        private static Dictionary<string, NpcDef> _castOf;
        private static HashSet<string> _cast = new();

        /// <summary>The first names the game's named people carry (every person the content names, not the crowd), so a
        /// face in the crowd is never called by a companion's or a story person's name.</summary>
        public static HashSet<string> CastNames()
        {
            if (ReferenceEquals(_castOf, Registry.Npcs) && _cast.Count > 0) return _cast;
            var s = new HashSet<string>();
            foreach (var n in Registry.Npcs.Values)
            {
                if (n == null || n.Minor == true || string.IsNullOrEmpty(n.Name)) continue;
                var first = FirstWord(n.Name);
                if (first != null) s.Add(first);
            }
            _castOf = Registry.Npcs; _cast = s;
            return s;
        }

        /// <summary>A name of a people's for somebody of the crowd whose body turned out to be of another people than their name (the library has few of
        /// some peoples, and a place shows nobody twice): none that is <paramref name="taken"/> or a named person's while one is free; null for a people
        /// without a pool.</summary>
        public static string NameFor(string people, bool male, string id, ICollection<string> taken)
        {
            if (people == null || !Names.TryGetValue(people == "caribbean" ? "west_african" : people, out var pool)) return null;
            var names = male ? pool.M : pool.F;
            var cast = CastNames();
            var at = (int)(Bodies.Seed("name:" + id) % (uint)names.Length);
            for (var step = 0; step < names.Length; step++)
            {
                var name = names[(at + step) % names.Length];
                if (!cast.Contains(name) && (taken == null || !taken.Contains(name))) return name;
            }
            return names[at];
        }

        private static string FirstWord(string name)
        {
            foreach (var w in name.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var t = w.Trim('"', '\'', '(', ')', ',', '.');
                if (t.Length > 0 && char.IsUpper(t[0])) return t;
            }
            return null;
        }

        /// <summary>The game being played, for those who are in a place only while something holds and for its dead (<see cref="Routine.Now"/>;
        /// null: everybody the map asks for, and nobody dead).</summary>
        public static Func<GameState> Playing;

        /// <summary>Whether the <paramref name="k"/>th of a definition's people is there, as the world stands.</summary>
        public static bool There(ExtrasDef def, int k, GameState g)
        {
            var own = def.Own?.FirstOrDefault(o => o.K == k);
            return Logic.Test(own != null && (own.If != null || own.Male == null) ? own.If : def.If, g);
        }

        /// <summary>Every extra a map asks for, less those whom the world as it stands has sent away.</summary>
        public static List<Extra> Of(MapDef map)
        {
            var g = Playing?.Invoke();
            var l = new List<Extra>();
            if (map?.Extras == null) return l;
            var taken = new HashSet<string>();   // a place's names, so three women of one town are not all Lia (P4.15b)
            var faces = Cast.Faces(map);           // and its faces: none drawn from a real face its named people were (#112)
            for (var i = 0; i < map.Extras.Count; i++)
            {
                var def = map.Extras[i];
                l.AddRange(Make(map, i, def, taken, faces).Where((_, k) => g == null || There(def, k, g)));   // (all are made, so that those who stay are who they were)
            }
            return l;
        }

        /// <summary>The extras of one of a map's definitions (ids <c>x_&lt;map&gt;_&lt;index&gt;_&lt;k&gt;</c>).</summary>
        public static List<Extra> Make(MapDef map, int index, ExtrasDef def, HashSet<string> taken = null, HashSet<int> faces = null)
        {
            var mapSeed = map.Seed.HasValue ? (uint)(long)map.Seed.Value : Bodies.Seed(map.Id);
            var rng = new Rng(unchecked(mapSeed * 7919u + (uint)index * 104729u));
            var community = Bodies.Community(mapSeed);   // the place's own mix of people
            var roles = def.Roles != null && def.Roles.Count > 0 ? def.Roles : DefaultRoles.ToList();
            var spots = def.Spots ?? new List<string>();
            var out_ = new List<Extra>();
            for (var k = 0; k < def.Count; k++)
            {
                var id = $"x_{map.Id}_{index}_{k}";
                var seed = 50000 + (int)((mapSeed * 131L + index * 977L + k * 7L) % 40000);
                var role = rng.Pick(roles);
                var age = def.Ages != null && def.Ages.Count >= 2 ? Math.Round(rng.Range(def.Ages[0], def.Ages[1])) : Math.Round(17 + 50 * rng.Next() * rng.Next() + 10 * rng.Next());
                var male = rng.Chance(MaleShare(role));
                var look = Bodies.For(id, male, age, role, community: community, fit: false, avoid: faces);
                var people = Pool(look, rng);
                // (written to be a girl or a boy, where the library has no other body free: only then, and after the lot's own draws, so that
                // everybody else stays who they were)
                if (def.Own?.FirstOrDefault(o => o.K == k)?.Male is { } written && written != male)
                {
                    male = written;
                    look = Bodies.For(id, male, age, role, community: community, fit: false, avoid: faces);
                }
                if (faces != null) faces.UnionWith(Cast.FacesOf(look));
                var pool = Names[people];
                var names = male ? pool.M : pool.F;
                var name = rng.Pick(names);
                {
                    // the next of the same people's names not yet given in the place and not a named person's (no draw
                    // of its own: the rest of the place stays as it was); a repeat only once the pool is spent
                    var cast = CastNames();
                    var at0 = Array.IndexOf(names, name);
                    for (var step = 0; step < names.Length && (cast.Contains(name) || (taken != null && taken.Contains(name))); step++)
                        name = names[(at0 + step + 1) % names.Length];
                    taken?.Add(name);
                }
                // a spot each while they last, then about the area; a definition with neither keeps them at the map's middle
                string spot = null;
                Tile at = null;
                if (spots.Count > 0 && (def.Area == null || k < spots.Count)) spot = spots[k % spots.Count];
                else if (def.Area != null) at = Standing(map, def.Area, new Tile(def.Area.X + rng.Int(0, Math.Max(0, def.Area.W - 1)), def.Area.Y + rng.Int(0, Math.Max(0, def.Area.H - 1))));
                var activity = spot != null ? SpotActivity(spot) : "patrol";
                var schedule = new List<ScheduleEntry>();
                if (def.Hours != null)
                {
                    schedule.Add(new ScheduleEntry { From = def.Hours.From, To = def.Hours.To, Spot = spot, At = at, Activity = activity });
                    schedule.Add(new ScheduleEntry { From = def.Hours.To, To = def.Hours.From, Activity = "away" });
                }
                else schedule.Add(new ScheduleEntry { From = 0, To = 24, Spot = spot, At = at, Activity = activity });
                var talk = def.Talk ?? Talk(map.Id, role, taken, index * 31 + k);
                if (Registry.Dialogues.Count > 0 && !Registry.Dialogues.ContainsKey(talk)) talk = "d_x_settler";
                var npc = new NpcDef
                {
                    Id = id, Name = name, Look = new LookDef { Seed = seed, Frame = male ? "broad" : "narrow", Age = age, Ancestry = people }, Role = role, Level = 1,
                    Team = def.Team ?? "neutral", Faction = def.Faction, HostileIf = def.HostileIf, Courage = 25, Minor = true, Dialogue = talk,
                    Barks = def.Barks ?? (RoleBarks.TryGetValue(role, out var b) ? b.ToList() : RoleBarks["settler"].ToList()),
                };
                out_.Add(new Extra
                {
                    Def = npc, Male = male, Look = look, Spot = spot, At = at,
                    Placement = new NpcPlacement { Id = id, Def = id, X = at?.X ?? 0, Y = at?.Y ?? 0, Schedule = schedule },
                });
            }
            return out_;
        }

        /// <summary>An ordinary person's words: the place's own for what they do (<c>d_x_&lt;map&gt;_&lt;role&gt;_&lt;n&gt;</c>), then the place's own
        /// for anyone (<c>_any_</c>), each to one person while they last, so that no two neighbours say the same; a role's words for
        /// everywhere (<c>d_x_&lt;role&gt;</c>) where the place has none of its own.</summary>
        public static string Talk(string map, string role, HashSet<string> taken, int turn)
        {
            var all = new List<string>();
            foreach (var stem in new[] { $"d_x_{map}_{role}_", $"d_x_{map}_any_" })
                for (var n = 0; Registry.Dialogues.ContainsKey(stem + n); n++)
                {
                    if (taken != null && taken.Add(stem + n)) return stem + n;
                    all.Add(stem + n);
                }
            return all.Count > 0 ? all[turn % all.Count] : $"d_x_{role}";
        }

        /// <summary>What a spot's name says a body does there, as a routine's activity.</summary>
        public static string SpotActivity(string spot)
        {
            if (string.IsNullOrEmpty(spot)) return "idle";
            if (spot.EndsWith("_work")) return "work";
            if (spot.EndsWith("_pair_a") || spot.EndsWith("_pair_b")) return "trade";   // two talking: the talking gestures
            return "idle";   // sitting, leaning, standing
        }

        /// <summary>The tile somebody was given by lot, or the nearest of the area's where a person can stand and be walked to
        /// (never inside a locked cage, or where the area has no such tile, any one can stand on). (Some passers-by were given a wall, open
        /// water or a chair: with no walked ground under them the engine set them on what lay above or below at every new build of it, the water's
        /// bed 2.2 m under a quay and a roof 3.3 m over a room, V165.)</summary>
        private static Tile Standing(MapDef map, Area area, Tile drawn)
        {
            Tile best = null; var least = int.MaxValue; var walked = Walked(map);
            for (var y = area.Y; y < area.Y + Math.Max(1, area.H); y++)
                for (var x = area.X; x < area.X + Math.Max(1, area.W); x++)
                {
                    var far = (x - drawn.X) * (x - drawn.X) + (y - drawn.Y) * (y - drawn.Y) + (walked.Contains((x, y)) ? 0 : 1 << 20);
                    if (far < least && Stands(map, x, y)) { least = far; best = new Tile(x, y); }
                }
            return best ?? drawn;
        }

        /// <summary>The tiles of a map one can come to from where one enters it, over dry floors and through its doorways.</summary>
        private static HashSet<(int X, int Y)> Walked(MapDef map)
        {
            var on = new HashSet<(int X, int Y)>(); var next = new Queue<(int X, int Y)>();
            void Try(int x, int y) { if (Floor(map, x, y) && on.Add((x, y))) next.Enqueue((x, y)); }
            foreach (var s in map.Spawns ?? new List<SpawnDef>()) Try(s.X, s.Y);
            while (next.Count > 0) { var (x, y) = next.Dequeue(); Try(x + 1, y); Try(x - 1, y); Try(x, y + 1); Try(x, y - 1); }
            return on;
        }

        /// <summary>Whether a tile is a dry floor.</summary>
        private static bool Floor(MapDef map, int x, int y) => map.Layout != null && y >= 0 && y < map.Layout.Count && x >= 0 && x < map.Layout[y].Length
            && map.Legend != null && map.Legend.TryGetValue(map.Layout[y][x].ToString(), out var tile) && tile.Wall == null && tile.Blocks != true && tile.Floor != null && tile.Floor != "water";

        /// <summary>Whether a tile's middle is a floor, dry, and clear of the map's things.</summary>
        public static bool Stands(MapDef map, int x, int y)
        {
            if (!Floor(map, x, y)) return false;
            if (map.Props == null) return true;
            foreach (var p in map.Props)
            {
                if (p.X == x && p.Y == y) return false;
                if (PlaceKinds.For(map.Id, p.Kind, p.Id) is not { Height: > 0 } m) continue;   // (a crane's portal is walked under)
                float hx = Math.Max(Math.Abs(m.X0), Math.Abs(m.X1)), hz = Math.Max(Math.Abs(m.Z0), Math.Abs(m.Z1));
                if (p.Rad == true) hx = hz = Math.Max(hx, hz); else if (((int)(p.Rot ?? 0) & 1) == 1) (hx, hz) = (hz, hx);
                if (Math.Abs(x - p.X) * PlacePlan.Tile < hx + PlaceReach.Radius && Math.Abs(y - p.Y) * PlacePlan.Tile < hz + PlaceReach.Radius) return false;
            }
            return true;
        }

        /// <summary>A first-name pool for a body's ancestry (the mix of <see cref="Bodies"/>).</summary>
        private static string Pool(PlayerLook look, Rng rng)
        {
            double Get(string k) => look.Shape.TryGetValue(k, out var v) ? v : 0;
            double af = Get("body-african"), @as = Get("body-asian"), ca = Get("body-caucasian");
            if (af >= 0.55) return rng.Chance(0.6) ? "west_african" : "east_african";
            if (@as >= 0.55) return rng.Chance(0.5) ? "east_asian" : "southeast_asian";
            if (ca >= 0.6) return rng.Chance(0.5) ? "north_european" : "mediterranean";
            if (@as >= 0.25 && ca >= 0.35 && af < 0.25) return rng.Chance(0.5) ? "south_asian" : "indigenous_american";
            return "latin_american";
        }
    }
}
