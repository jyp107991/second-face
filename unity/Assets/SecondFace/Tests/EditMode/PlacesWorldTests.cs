using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Scene;
using SecondFace.Core.State;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>
    /// The whole story stands in the world: every map it uses is a place or lies under, over or beside one; everything a map
    /// names is built; and everything the story puts on a map (its spawns, posts, spots, things, triggers, exits) can be
    /// walked to from where the player comes in, over the same plan and by the same kits the editor builds from.
    /// </summary>
    public class PlacesWorldTests
    {
        private static WorldLayout _layout;

        [OneTimeSetUp]
        public void Load()
        {
            ContentFixture.Db();
            var w = ContentFixture.ContentDir() + "/../world/";
            _layout = WorldLayout.Read(File.ReadAllText(w + "places.json"), File.ReadAllText(w + "roads.json"));
        }

        /// <summary>Maps that are not places: the benches the developers walk, and the stretches of open road the web game fought its
        /// road encounters on (the open world's roads are the ground itself).</summary>
        private static readonly HashSet<string> Country = new() { "wild_track", "wild_rough", "ds_wade", "tm_trail", "nw_bank", "an_glass", "dev_yard", "dev_bunker", "bench_crowd" };

        /// <summary>Shut on purpose: a locked cage and the man in it. And one seat the map sets on the very tile of a crate (the
        /// map's to put right: whoever sits there stands beside it).</summary>
        private static readonly HashSet<string> Shut = new() { "overpass spot:cage", "overpass npc:npc_sh_07" };

        private static IEnumerable<MapDef> Story() => Registry.Maps.Values.Where(m => !Country.Contains(m.Id)).OrderBy(m => m.Id, StringComparer.Ordinal);
        private static MapDef Map(string id) => Registry.Maps.TryGetValue(id, out var m) ? m : null;
        private static PlaceInfo PlaceOf(string map) => _layout.Places.Values.FirstOrDefault(p => p.Map == map);
        private static IEnumerable<string> Built => PlaceWorks.Ids.Concat(PlaceWorks.Ruins(_layout));

        private static string Resolve(string map)
        {
            var p = PlaceOf(map);
            return p != null ? p.Id : _layout.Places.ContainsKey(map) ? map : null;
        }

        [Test]
        public void EveryMapTheStoryUsesIsBuilt()
        {
            var built = Built.ToHashSet();
            Assert.That(built.Where(id => !_layout.Places.TryGetValue(id, out var p) || p.Map == null || Map(p.Map) == null), Is.Empty, "a place with no map");
            var missing = new List<string>();
            foreach (var map in Story())
            {
                var cell = PlaceCells.For(map.Id);
                if (cell != null ? built.Contains(cell.Place) : PlaceOf(map.Id) is { } p && built.Contains(p.Id)) continue;
                missing.Add(map.Id);
            }
            Assert.That(missing, Is.Empty, "maps with no place");
            Assert.That(_layout.Places.Values.Where(p => p.Map != null && !built.Contains(p.Id)).Select(p => p.Id), Is.Empty, "places left as bare pads");
            // the country's maps are only ever a road encounter's
            foreach (var id in Country) Assert.That(PlaceOf(id), Is.Null, id);
        }

        [Test]
        public void EverythingAMapNamesIsKnown()
        {
            var unknown = Story().SelectMany(m => PlaceKinds.Unknown(m).Select(u => $"{m.Id}: {u}")).ToList();
            Assert.That(unknown, Is.Empty);
        }

        /// <summary>What a thing is called on a map is what is drawn there: a well is a well and not a tank, a motorbike not a cabinet.
        /// (A sign by a thing speaks for it.)</summary>
        [Test]
        public void ANamedThingIsDrawnAsWhatItIsCalled()
        {
            var called = new Dictionary<string, string>
            {
                ["windpump"] = "windpump", ["well"] = "well hand_pump", ["cage"] = "mine_cage", ["escalator"] = "escalator", ["bikes"] = "bike", ["cot"] = "cot", ["engine"] = "engine", ["tram"] = "tram",
                ["handcar"] = "handcar", ["handcars"] = "handcar", ["barge"] = "barge", ["weighbridge"] = "weighbridge", ["skiff"] = "skiff", ["launch"] = "launch", ["digger"] = "digger", ["winch"] = "winch", ["crane"] = "crane",
                ["crane-arm"] = "crane_arm", ["lift"] = "lift", ["lifts"] = "lift", ["inverter"] = "inverter", ["kite"] = "kite", ["perch"] = "perch", ["saw"] = "saw_bench", ["pumps"] = "pumps hand_pump", ["truck"] = "car_wreck", ["car"] = "cable_car railcar stock_car lift", ["hatch"] = "hatch_shut hatch_hand hatch_open", ["clock"] = "station_clock", ["lectern"] = "lectern", ["arch"] = "white_arch", ["gantry"] = "gantry", ["snare"] = "snare", ["grave"] = "grave cairn_small", ["graves"] = "open_graves",
            };
            // (a gauge in a pipe, not a well to draw from; hatches for trays and goods; the one in a wall is a door)
            var other = new HashSet<string> { "nw_dm_well", "hatch_lift", "mk_hatch", "shaft_hatch" };
            var wrong = new List<string>(); var n = 0;
            foreach (var map in Story())
                foreach (var p in map.Props ?? new())
                {
                    if (p.Id == null || p.Kind == "sign" && PlaceKinds.For(map.Id, p.Kind, p.Id) == PlaceKinds.Props["sign"] || other.Contains(p.Id) || map.Talk == null || !map.Talk.TryGetValue(p.Id, out var talk) || talk.Name == null) continue;
                    if (!called.TryGetValue(talk.Name.ToLowerInvariant().Split(' ').Last(), out var drawn)) continue;
                    n++; var model = PlaceKinds.For(map.Id, p.Kind, p.Id); var name = model?.As ?? System.IO.Path.GetFileNameWithoutExtension(model?.Path ?? "");
                    if (!drawn.Split(' ').Contains(name)) wrong.Add($"{map.Id} {p.Id}: \"{talk.Name}\" is drawn as {name}");
                }
            Assert.That(wrong, Is.Empty); Assert.That(n, Is.GreaterThan(20), "things with a name that says what they are");
        }

        [Test]
        public void EverythingOnEveryMapCanBeWalkedTo()
        {
            var off = new List<string>();
            var points = 0;
            foreach (var map in Story())
            {
                var walk = PlaceWorks.Walk(map, out var plan, PlaceOf(map.Id)?.Region, _layout);
                var home = Home(map, plan, walk);
                Assert.That(home, Is.GreaterThan(0), $"{map.Id}: nobody can come in");
                Assert.That(walk.Area(home), Is.GreaterThan(200f), $"{map.Id}: the ground walked");
                foreach (var m in plan.Markers)
                {
                    points++;
                    if (walk.At(m).Contains(home) || Shut.Contains($"{map.Id} {m.Kind}:{m.Id}")) continue;
                    var (i, j) = ((m.X + plan.Width / 2) / PlacePlan.Tile - 0.5f, (plan.Depth / 2 - m.Z) / PlacePlan.Tile - 0.5f);
                    off.Add($"{map.Id} {m.Kind}:{m.Id} at {i:0.#},{j:0.#}");
                }
            }
            TestContext.WriteLine($"{points} points on {Story().Count()} maps");
            Assert.That(off, Is.Empty);
        }

        /// <summary>Nobody in a crowd is sent to stand in a wall, in water or on a chair (V165: whoever had no walked ground under them was set on what lay
        /// above or below at every new build of it).</summary>
        [Test]
        public void APasserByIsSentWhereSomebodyCanStand()
        {
            var off = new List<string>(); var n = 0;
            foreach (var map in Story().Where(m => m.Extras is { Count: > 0 }))
            {
                var sent = SecondFace.Core.Npc.Extras.Of(map).Where(x => x.Spot == null && x.At != null).ToList(); if (sent.Count == 0) continue;
                var walk = PlaceWorks.Walk(map, out var plan, PlaceOf(map.Id)?.Region, _layout); var home = Home(map, plan, walk);
                foreach (var x in sent)
                {
                    n++; float px = (x.At.X + 0.5f) * PlacePlan.Tile - plan.Width / 2, pz = plan.Depth / 2 - (x.At.Y + 0.5f) * PlacePlan.Tile;
                    if (!SecondFace.Core.Npc.Extras.Stands(map, x.At.X, x.At.Y) || !walk.Round(px, pz, PlaceReach.StandWithin).Contains(home)) off.Add($"{map.Id} {x.Def.Id} at {x.At.X},{x.At.Y}");
                }
            }
            Assert.That(off, Is.Empty); Assert.That(n, Is.GreaterThan(60), "passers-by sent about an area");
        }

        /// <summary>The stretch of walk the player comes in on: outside a place's edge, or a cell's first spawn.</summary>
        private static int Home(MapDef map, PlacePlan plan, PlaceReach walk)
        {
            if (PlaceWorks.WalkedInto(map.Id, PlaceOf(map.Id)?.Region)) return walk.Zone(-plan.Width / 2 - 4f, -plan.Depth / 2 - 4f);
            var first = plan.Markers.First(m => m.Kind == "spawn");
            return walk.At(first).OrderByDescending(walk.Area).FirstOrDefault();
        }

        [Test]
        public void EveryMoveTheStoryMakesLandsOnGroundThatIsBuilt()
        {
            var db = ContentFixture.Db();
            var orders = Goto.InContent(new[] { "dialogues", "quests", "maps", "world_events", "npcs" }.Select(t => (t, db.Table(t))).ToArray()).Select(o => (o.Where, o.Order)).ToList();
            foreach (var map in Story())
                foreach (var a in PlaceExits.Of(map))
                    orders.Add(($"{map.Id} exit {a.Exit.Label}", new GotoOrder { Location = a.Exit.To.Location, Spawn = a.Exit.To.Spawn }));
            Assert.That(orders.Count, Is.GreaterThan(40));
            var built = Built.ToHashSet(); var bad = new List<string>();
            foreach (var (where, order) in orders)
            {
                if (order == null || Country.Contains(order.Location)) continue;
                var t = Goto.Resolve(order.Location, order.Spawn, Resolve);
                if (t == null) { bad.Add($"{where}: {order.Location} is nowhere"); continue; }
                if (!t.SpawnFound && order.Spawn != null) bad.Add($"{where}: {order.Location} has no spawn {order.Spawn}");
                if (!built.Contains(t.Place)) bad.Add($"{where}: {t.Place} is not built");
                // the place the move finds is the one that holds the map
                var cell = PlaceCells.For(t.Map.Id);
                var holder = cell != null ? cell.Place : PlaceOf(t.Map.Id)?.Id;
                if (holder != t.Place) bad.Add($"{where}: {t.Map.Id} is held by {holder}, the move goes to {t.Place}");
            }
            Assert.That(bad.Distinct(), Is.Empty);
        }

        [Test]
        public void TheGameKnowsWhichMapThePlayerIsOn()
        {
            foreach (var place in PlaceWorks.Ids.Select(id => _layout.Places[id]))
            {
                var maps = new List<(string Map, float X, float Y, float Z)> { (place.Map, 0, 0, 0) };
                foreach (var c in PlaceCells.Of(place.Id)) maps.Add((c.Map, c.X, c.Y, c.Z));
                foreach (var (id, x, y, z) in maps)
                    foreach (var m in PlaceWorks.Plan(Map(id)).Markers.Where(m => m.Kind != "exit" || m.Ref != null))
                    {
                        Assert.That(PlaceCells.MapAt(place.Id, place.Map, x + m.X, y + 0.2f, z + m.Z, Map), Is.EqualTo(id), $"{place.Id}: {m.Kind} {m.Id}");
                        // by walking in, by a move, after a load: the same words answer
                        var g = States.NewGame("shale", 1, 1);
                        Here.Enter(g, place.Id, id);
                        Assert.That(Here.Map(g), Is.EqualTo(id), $"{place.Id}: the game says {Here.Map(g)}");
                        if (m.Kind == "spawn") Assert.That(Goto.Resolve(id, m.Id, Resolve).Place, Is.EqualTo(place.Id));
                    }
            }
            // on the ground over a cell, and in the open country, it is nobody's
            Assert.That(PlaceCells.MapAt("skirts", "hs_skirts", 0, 0, 240, Map), Is.Null);
            Assert.That(PlaceCells.MapAt("skirts", "hs_skirts", 0, -24, 240, Map), Is.EqualTo("hs_six"));
        }

        /// <summary>Between two places side by side whoever stands on the one's ground is in that one, however near the line (the first of
        /// the two in the list was taken within four metres of it), and somebody just outside is in the nearest.</summary>
        [Test]
        public void WhoeverStandsByTheLineIsInThePlaceTheyStandIn()
        {
            var lines = 0;
            foreach (var a in _layout.Places.Values)
            {
                float x = a.Centre[0], z = a.Centre[1], hx = a.Size[0] / 2, hz = a.Size[1] / 2;
                Assert.That(_layout.PlaceAt(x, z)?.Id, Is.EqualTo(a.Id));
                foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    for (var along = -0.9f; along <= 0.9f; along += 0.1f)
                    {
                        (float X, float Z) At(float off) => (x + (dx != 0 ? dx * (hx + off) : along * hx), z + (dz != 0 ? dz * (hz + off) : along * hz));
                        var (ix, iz) = At(-1f); var (ox, oz) = At(1f);
                        Assert.That(_layout.PlaceAt(ix, iz, 4f)?.Id, Is.EqualTo(a.Id), "a step inside");
                        var other = _layout.Places.Values.FirstOrDefault(p => p != a && p.Contains(ox, oz));
                        if (other != null) lines++;
                        var there = _layout.PlaceAt(ox, oz, 4f);
                        if (other != null) Assert.That(there?.Id, Is.EqualTo(other.Id), "a step over the line");
                        else Assert.That(there != null && there.Contains(ox, oz, 1.01f), Is.True, "a step outside, by the nearest");
                    }
            }
            Assert.That(lines, Is.GreaterThan(20), "places side by side");
            var (ax, az) = (_layout.Places.Values.Max(p => p.Centre[0] + p.Size[0] / 2) + 5f, 0f);
            Assert.That(_layout.PlaceAt(ax, az, 4f), Is.Null, "in the open country it is nobody's");
        }

        /// <summary>The floors: every tile of a room lies on its own room's floor and on no other's (two in one plane flicker).</summary>
        [Test]
        public void EveryRoomStandsOnItsOwnFloor()
        {
            var wrong = new List<string>();
            foreach (var map in Story().Where(m => m.Layout != null))
            {
                var plan = PlaceWorks.Plan(map);
                var areas = plan.Rooms.Select(r => plan.Area(r)).ToList();
                var floors = plan.Rooms.Select(r => plan.Floored(r)).ToList();
                for (var k = 0; k < plan.RoomAt.Length; k++)
                {
                    var (x, z) = plan.Centre(k % plan.Columns, k / plan.Columns);
                    // (its four quarters: a wall's belong to the rooms either side)
                    foreach (var (dx, dz) in new[] { (-0.5f, -0.5f), (0.5f, -0.5f), (-0.5f, 0.5f), (0.5f, 0.5f) })
                    {
                        var on = Enumerable.Range(0, areas.Count).Where(r => areas[r].Any(b => x + dx > b.X0 && x + dx < b.X1 && z + dz > b.Z0 && z + dz < b.Z1)).ToList();
                        if (on.Count > 1) wrong.Add($"{map.Id} {k % plan.Columns},{k / plan.Columns}: the floors of rooms {string.Join(" and ", on)}");
                        else if (plan.RoomAt[k] >= 0 && (on.Count == 0 || on[0] != plan.RoomAt[k])) wrong.Add($"{map.Id} {k % plan.Columns},{k / plan.Columns}: room {plan.RoomAt[k]} has no floor there");
                        if (on.Count != 1) continue;
                        // of the kind the map lays there (water where it stands), and of one kind only
                        var laid = floors[on[0]].Where(b => x + dx > b.X0 && x + dx < b.X1 && z + dz > b.Z0 && z + dz < b.Z1).Select(b => b.Floor).ToList();
                        if (laid.Count != 1) wrong.Add($"{map.Id} {k % plan.Columns},{k / plan.Columns}: {laid.Count} floors in one place");
                        else if (plan.RoomAt[k] >= 0 && plan.Floors[k] != null && laid[0] != (plan.Water[k] > 0 ? "water" : plan.Floors[k])) wrong.Add($"{map.Id} {k % plan.Columns},{k / plan.Columns}: {laid[0]} where the map lays {plan.Floors[k]}");
                    }
                }
            }
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong.Take(30)));
        }

        [Test]
        public void TheCellsStandClearOfEverythingElse()
        {
            var w = ContentFixture.ContentDir() + "/../world/";
            var gen = new TerrainGen(ControlMap.Read(File.ReadAllBytes(w + "control.bin")), _layout, StyleMap.Read(File.ReadAllBytes(w + "style.bin")));
            var chunks = new Dictionary<(int, int), float[]>();
            float Ground(float x, float z)
            {
                var (cx, cz) = WorldGrid.ChunkAt(x, z);
                if (!chunks.TryGetValue((cx, cz), out var h)) chunks[(cx, cz)] = h = gen.Heights(cx, cz);
                int i = Math.Clamp((int)((x - cx * WorldGrid.Chunk) / TerrainGen.Step), 0, TerrainGen.Resolution - 1), j = Math.Clamp((int)((z - cz * WorldGrid.Chunk) / TerrainGen.Step), 0, TerrainGen.Resolution - 1);
                return h[j * TerrainGen.Resolution + i];
            }
            var boxes = new List<(PlaceCells.Cell Cell, float X0, float Z0, float X1, float Z1)>();
            foreach (var c in PlaceCells.All)
            {
                var p = _layout.Places[c.Place];
                var (W, D) = PlaceCells.Size(Map(c.Map));
                float X = p.Centre[0] + c.X, Z = p.Centre[1] + c.Z, level = gen.Pad(p).level;
                var box = (c, X - W / 2, Z - D / 2, X + W / 2, Z + D / 2);
                Assert.That(WorldGrid.InWorld(box.Item2, box.Item3) && WorldGrid.InWorld(box.Item4, box.Item5), Is.True, $"{c.Map} is off the world");
                float lo = float.MaxValue, hi = float.MinValue;
                for (var i = 0; i <= 8; i++) for (var j = 0; j <= 8; j++) { var h = Ground(box.Item2 + W * i / 8, box.Item3 + D * j / 8) - level; lo = Math.Min(lo, h); hi = Math.Max(hi, h); }
                if (c.Below) Assert.That(c.Y + 7f, Is.LessThan(lo), $"{c.Map}: its ceiling breaks the ground");
                else { Assert.That(c.Y, Is.GreaterThan(hi + 8f), $"{c.Map}: a tower's top in the hill"); Assert.That(lo, Is.GreaterThan(-PlaceCells.TowerFoot), $"{c.Map}: its foot hangs"); }
                foreach (var q in _layout.Places.Values.Where(q => q.Centre != null && q.Size != null))
                        Assert.That(Gap(box, (q.Centre[0] - q.Size[0] / 2, q.Centre[1] - q.Size[1] / 2, q.Centre[0] + q.Size[0] / 2, q.Centre[1] + q.Size[1] / 2)),
                            Is.GreaterThanOrEqualTo(c.Below ? PlaceCells.Apart : 34f), $"{c.Map} beside {q.Id}");
                foreach (var o in boxes.Where(o => o.Cell.Below == c.Below))
                    Assert.That(Gap(box, (o.X0, o.Z0, o.X1, o.Z1)), Is.GreaterThanOrEqualTo(PlaceCells.BetweenCells), $"{c.Map} beside {o.Cell.Map}");
                boxes.Add(box);
            }
        }

        private static float Gap((PlaceCells.Cell, float X0, float Z0, float X1, float Z1) a, (float X0, float Z0, float X1, float Z1) b)
        {
            float dx = Math.Max(0, Math.Max(b.X0 - a.X1, a.X0 - b.X1)), dz = Math.Max(0, Math.Max(b.Z0 - a.Z1, a.Z0 - b.Z1));
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>The Precinct and Old Market are one street; every other way between two maps is a gate, a door or a stair, shut to the
        /// ground behind it and reached.</summary>
        [Test]
        public void TheWaysBetweenMapsAreGatesOrOneStreet()
        {
            var walked = Story().SelectMany(m => PlaceExits.Of(m)).Where(a => PlaceGates.Walked(a, _layout)).Select(a => a.Key).ToList();
            Assert.That(walked, Is.EquivalentTo(new[] { "md_precinct#2", "md_market#0" }));
            foreach (var map in Story())
            {
                var plan = PlaceWorks.Plan(map);
                var gates = PlaceGates.Of(map, plan, _layout);
                foreach (var a in PlaceExits.Shown(map))
                {
                    var gate = gates.FirstOrDefault(g => g.Area.Key == a.Key);
                    if (gate == null) { Assert.That(PlaceGates.Walked(a, _layout) || plan.Items.Any(i => i.Kind == "vault_door"), Is.True, $"{a.Key}: nothing stands there"); continue; }
                    Assert.That(gate.Pieces.Count, Is.InRange(4, 60), a.Key);
                    Assert.That(gate.Opens, Is.EqualTo(PlaceGates.Walked(a, _layout)));
                }
            }
        }

        /// <summary>What the story brings to a place has a model, stands clear of the walls, the place's own things and everybody written there,
        /// and rolling stock is on a rail; a rail let into a floor has the rolling stock of its place on it (V171).</summary>
        [Test]
        public void WhatTheStoryBringsStandsClearAndOnItsRails()
        {
            var n = 0; var lines = 0; var wrong = new List<string>();
            foreach (var map in Story().Where(m => m.Stands is { Count: > 0 } || m.Rails is { Count: > 0 }))
            {
                var plan = PlaceWorks.Plan(map); var look = PlaceWorks.City(map.Id) ? null : PlaceWorks.Look(map.Id, PlaceOf(map.Id)?.Region);
                var region = look != null ? RegionKit.Build(plan, map, look, PlaceWorks.Seed(map)) : null;
                Assert.That(plan.Lines.Count, Is.EqualTo(map.Rails?.Count ?? 0), map.Id); lines += plan.Lines.Count;
                foreach (var i in plan.Items.Where(i => plan.Lines.Count > 0 && PlaceKinds.For(map.Id, i.Kind, i.Id)?.Rail == true))
                    if (!plan.Lines.Any(l => Math.Abs(l.Z - i.Z) < 0.01f && i.X > l.X0 && i.X < l.X1 + 0.1f)) wrong.Add($"{map.Id}: {i.Id} is off the rail");
                foreach (var s in PlaceStands.Of(map, plan, region))
                {
                    n++; var turned = s.Def.Rot % 2 != 0;
                    float hx = (turned ? s.Model.Z1 - s.Model.Z0 : s.Model.X1 - s.Model.X0) / 2, hz = (turned ? s.Model.X1 - s.Model.X0 : s.Model.Z1 - s.Model.Z0) / 2;
                    bool In(float x, float z, float by) => Math.Abs(x - s.X) < hx + by && Math.Abs(z - s.Z) < hz + by;
                    if (s.Model.Rail && !plan.Lines.Any(l => Math.Abs(l.Z - s.Z) < 0.01f && s.X - hx > l.X0 && s.X + hx < l.X1 + 0.5f)
                        && region?.Tracks.Any(t => t.AlongX && Math.Abs(t.Az - s.Z) < 0.01f && s.X - hx > Math.Min(t.Ax, t.Bx) && s.X + hx < Math.Max(t.Ax, t.Bx)) != true) wrong.Add($"{map.Id}: {s.Def.Id} is off the rail");
                    foreach (var i in plan.Items) if (In(i.X, i.Z, 0f)) wrong.Add($"{map.Id}: {s.Def.Id} stands on {i.Kind} {i.Id}");
                    foreach (var w in plan.Walls) if (In((w.Ax + w.Bx) / 2, (w.Az + w.Bz) / 2, 0f) || In(w.Ax, w.Az, 0f) || In(w.Bx, w.Bz, 0f)) wrong.Add($"{map.Id}: {s.Def.Id} stands in a wall");
                    foreach (var p in map.Npcs ?? new()) { var (x, z) = plan.Centre(p.X, p.Y); if (In(x, z, 0.6f)) wrong.Add($"{map.Id}: {p.Id ?? p.Def} stands in {s.Def.Id}"); }
                }
            }
            Assert.That(wrong, Is.Empty); Assert.That(n, Is.GreaterThan(1)); Assert.That(lines, Is.GreaterThan(0));
        }

        /// <summary>A door of a map's own hangs in its doorway: a leaf that fills it from its hinge, faces the way the map says, and swings to the other
        /// side; its trim is on the wall, clear of the way through (V169).</summary>
        [Test]
        public void AMapsOwnDoorFillsItsDoorway()
        {
            var n = 0;
            foreach (var map in Story().Where(m => m.Doors is { Count: > 0 }))
            {
                var plan = PlaceWorks.Plan(map); var doors = PlaceGates.Doors(map, plan);
                Assert.That(doors.Select(d => d.Def.Id), Is.EquivalentTo(map.Doors.Select(d => d.Id)), map.Id);
                foreach (var d in doors)
                {
                    n++; var (cx, cz) = plan.Centre(d.Def.X, d.Def.Y);
                    (float X, float Z) At(float along, float ahead, float turned)
                    {
                        // (Unity's turn about y: x goes to (cos, -sin), z to (sin, cos))
                        var a = (d.Yaw + turned) * Math.PI / 180; return ((float)(d.X + along * Math.Cos(a) + ahead * Math.Sin(a)), (float)(d.Z - along * Math.Sin(a) + ahead * Math.Cos(a)));
                    }
                    var mid = At(d.Width / 2, 0, 0); Assert.That(new[] { mid.X, mid.Z }, Is.EqualTo(new[] { cx, cz }).Within(0.02f), $"{map.Id} {d.Def.Id}: its middle is the doorway's");
                    var front = At(d.Width / 2, -1, 0); var way = new[] { (0, -1), (1, 0), (0, 1), (-1, 0) }[d.Def.Rot % 4];
                    Assert.That(new[] { front.X - mid.X, front.Z - mid.Z }, Is.EqualTo(new float[] { way.Item1, way.Item2 }).Within(0.01f), $"{map.Id} {d.Def.Id}: its front");
                    var open = At(d.Width, 0, PlaceGates.Swing); Assert.That((open.X - mid.X) * way.Item1 + (open.Z - mid.Z) * way.Item2, Is.LessThan(-1f), $"{map.Id} {d.Def.Id}: it opens away from its front");
                    foreach (var p in d.Pieces)
                    {
                        Assert.That(p.X - p.SX / 2, Is.GreaterThanOrEqualTo(-0.001f), $"{map.Id} {d.Def.Id}"); Assert.That(p.X + p.SX / 2, Is.LessThanOrEqualTo(d.Width + 0.001f), $"{map.Id} {d.Def.Id}");
                        Assert.That(p.Y - p.SY / 2, Is.GreaterThanOrEqualTo(-0.001f), $"{map.Id} {d.Def.Id}"); Assert.That(p.Y + p.SY / 2, Is.LessThanOrEqualTo(d.Height + 0.001f), $"{map.Id} {d.Def.Id}");
                    }
                    Assert.That(d.Pieces.Max(p => p.SX * p.SY), Is.GreaterThan(0.93f * d.Width * d.Height), $"{map.Id} {d.Def.Id}: it fills the doorway");
                    foreach (var p in d.Trim)
                        Assert.That(Math.Abs(p.X - cx) >= (p.SX + (way.Item1 != 0 ? 0.3f : d.Width)) / 2 - 0.01f || Math.Abs(p.Z - cz) >= (p.SZ + (way.Item1 != 0 ? d.Width : 0.3f)) / 2 - 0.01f || p.Y - p.SY / 2 >= d.Y + d.Height - 0.01f,
                            Is.True, $"{map.Id} {d.Def.Id}: its trim keeps clear of the way");
                    Assert.That(plan.Doorway(d.Def.X, d.Def.Y)?.Opening.Door, Is.EqualTo(d.Def.Id));
                }
            }
            Assert.That(n, Is.GreaterThan(0));
        }

        [Test]
        public void AnExitTakesTheWalkerOnceAndNeverFromWhereItSetThemDown()
        {
            // every way between two maps, there and back: the walker set down on the far side is not taken back, and steps out
            // before the next exit takes them
            var ways = 0;
            foreach (var map in Story())
                foreach (var a in PlaceExits.Of(map))
                {
                    ways++;
                    var gate = new PlaceExits();
                    var here = PlaceExits.Of(map);
                    Assert.That(gate.Step(here, x => x.Holds(a.X, a.Z), _ => true), Is.Null, $"{a.Key}: set down in it");
                    Assert.That(gate.Step(here, _ => false, _ => true), Is.Null);
                    Assert.That(gate.Step(here, x => x.Holds(a.X, a.Z), _ => false), Is.EqualTo(here.FirstOrDefault(x => x.Holds(a.X, a.Z) && x.Exit.If == null)), $"{a.Key}: shut");
                    var open = new PlaceExits(); open.Step(here, _ => false, _ => true);
                    Assert.That(open.Step(here, x => x.Holds(a.X, a.Z), _ => true), Is.Not.Null, $"{a.Key}: open");
                    Assert.That(open.Step(here, x => x.Holds(a.X, a.Z), _ => true)?.Key, Is.Not.EqualTo(a.Key), $"{a.Key}: once");
                    var there = Goto.Resolve(a.Exit.To.Location, a.Exit.To.Spawn, Resolve);
                    var (sx, sz) = PlacePlan.TileCentre(there.Map, there.Spawn.X, there.Spawn.Y);
                    open.Landed();
                    var far = PlaceExits.Of(there.Map);
                    for (var tick = 0; tick < 3; tick++) Assert.That(open.Step(far, x => x.Holds(sx, sz), _ => true), Is.Null, $"{a.Key}: taken on from where it set them down");
                }
            Assert.That(ways, Is.GreaterThan(20));
            // the shelter's great door has an exit for each state of it, on one ground
            Assert.That(PlaceExits.Shown(Map("cistern9")).Count(), Is.EqualTo(2));
        }
    }
}
