using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Dialogue;
using SecondFace.Core.Inventory;
using SecondFace.Core.Quest;
using SecondFace.Core.Save;
using SecondFace.Core.Scene;
using SecondFace.Core.State;
using SecondFace.Core.Stats;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>
    /// The ruins by the roads (P12): every building can be walked and searched, everybody and everything met in one can be
    /// talked to its end by someone with nothing, and what is left in them is worth what the region says, less each time.
    /// </summary>
    public class RuinsTests
    {
        [SetUp] public void Load() => ContentFixture.Db();
        [TearDown] public void Clean() => Ruins.Register(States.NewGame("shale", 1, 1));   // (no test's people left in the registries)

        /// <summary>Someone with nothing: no skill worth the name, no money, empty pockets.</summary>
        private static GameState Nobody(uint seed = 7)
        {
            var g = States.NewGame("shale", 1, 1);
            g.RngState = seed; g.World.JobSeed = seed;
            foreach (var a in g.Pc.Sheet.BaseAttrs.Keys.ToList()) g.Pc.Sheet.BaseAttrs[a] = 1;
            g.Pc.Inventory.Items.Clear();
            return g;
        }

        /// <summary>Someone who can do anything and has one of everything anyone asks for.</summary>
        private static GameState Somebody(uint seed = 7)
        {
            var g = Nobody(seed);
            foreach (var a in g.Pc.Sheet.BaseAttrs.Keys.ToList()) g.Pc.Sheet.BaseAttrs[a] = 10;
            foreach (var s in Sheet.Skills(g.Pc.Sheet).Keys.ToList()) g.Pc.Sheet.SkillBought[s] = 200;
            foreach (var i in new[] { "c_bandage", "c_iodine", "c_water", "c_jerky", "j_cloth" }) Inv.AddItem(g.Pc.Inventory, Inv.MakeItem(i, 3));
            g.Pc.Inventory.Tolls = 100;
            return g;
        }

        private static GameState Copy(GameState g) => JsonConvert.DeserializeObject<GameState>(JsonConvert.SerializeObject(g, SaveManager.Json), SaveManager.Json);

        /// <summary>A ruin with this in it, wherever this game's dice put one.</summary>
        private static (GameState G, string Site) With(Func<uint, GameState> who, Func<RuinState, bool> has)
        {
            for (uint seed = 1; seed < 400; seed++)
                foreach (var s in Registry.Ruins.Sites)
                {
                    var g = who(seed);
                    Ruins.Arrive(g, s.Id);
                    if (has(g.World.Ruins[s.Id])) return (g, s.Id);
                }
            Assert.Fail("never found");
            return default;
        }

        private static IEnumerable<TestCaseData> Tenants() { ContentFixture.Db(); return Registry.Ruins.Tenants.Select(t => new TestCaseData(t.Id).SetName("Tenant_" + t.Id)); }
        private static IEnumerable<TestCaseData> Finds() { ContentFixture.Db(); return Registry.Ruins.Finds.Select(t => new TestCaseData(t.Id).SetName("Find_" + t.Id)); }

        /// <summary>Whoever is there can be settled with, every way the content knows; by someone with nothing too; and when
        /// it is settled they have a line left to say or they are gone.</summary>
        [TestCaseSource(nameof(Tenants))]
        public void EverybodyCanBeSettledWith(string tenant)
        {
            var def = Registry.Ruins.Tenants.Find(t => t.Id == tenant);
            var nodes = new HashSet<string>(); var outcomes = new HashSet<string>();
            foreach (var who in new Func<uint, GameState>[] { Nobody, Somebody })
            {
                var (g, site) = With(who, r => r.Paper?.Twist == tenant);
                var p = g.World.Ruins[site].Paper;
                var ends = new HashSet<string>();
                var peaceful = false;
                TalkThrough.Every(g, Jobs.SceneTree(p.Id), p.Id, false, (s, trail, check) =>
                {
                    var fight = s.FlagTruthy(Jobs.Flag(p.Id) + ".fight");
                    if (!fight && !s.FlagTruthy(Jobs.Flag(p.Id))) return;   // (walked away from: it is still there)
                    foreach (var won in fight ? new[] { true, false } : new[] { true })
                    {
                        var e = Copy(s);
                        if (fight) Ruins.FightOver(e, Jobs.People(p).Select(n => n.Id), won);
                        var o = (string)e.Flag(Jobs.Flag(p.Id));
                        Assert.That(def.Outcomes.Keys, Does.Contain(o), trail);
                        ends.Add(o); peaceful |= !fight;
                        Ruins.Register(e);
                        var here = Registry.Maps[site].Npcs.Count(n => Logic.Test(n.If, e));
                        Assert.That(here, Is.EqualTo(def.Outcomes[o].Gone == true ? 0 : Registry.Maps[site].Npcs.Count), $"{trail}: who is there after {o}");
                        var again = new DialogueRunner(Registry.Dialogues[Jobs.SceneTree(p.Id)], e);
                        Assert.That(again.Node, Is.EqualTo("after_" + o), trail);
                        Assert.That(again.View().Text, Is.Not.Empty.And.Not.Contains("{"), trail);
                    }
                }, Ruins.Register, null, nodes);
                Assert.That(ends, Is.Not.Empty, $"{tenant}: no end to it for {(who == Nobody ? "someone with nothing" : "someone with everything")}");
                Assert.That(peaceful, Is.True, $"{tenant}: only a fight ends it");
                outcomes.UnionWith(ends);
            }
            Assert.That(outcomes, Is.EquivalentTo(def.Outcomes.Keys), $"{tenant}: ends nobody can come to");
            Assert.That(def.Nodes.Properties().Select(n => n.Name).Except(nodes), Is.Empty, $"{tenant}: things nobody ever hears");
        }

        [TestCaseSource(nameof(Finds))]
        public void EveryPlaceSaysItsPiece(string find)
        {
            var def = Registry.Ruins.Finds.Find(t => t.Id == find);
            var nodes = new HashSet<string>(); var ends = 0;
            foreach (var who in new Func<uint, GameState>[] { Nobody, Somebody })
            {
                var (g, site) = With(who, r => r.Find.Twist == find);
                Assert.That(Registry.Maps[site].Props.Count(p => p.Id == Registry.Ruins.Maps[site].Sign), Is.EqualTo(1));
                Assert.That(Registry.Maps[site].Talk[Registry.Ruins.Maps[site].Sign].Dialogue, Is.EqualTo(Ruins.FindTree(site)));
                TalkThrough.Every(g, Ruins.FindTree(site), find, false, (s, t, c) => ends++, Ruins.Register, null, nodes);
            }
            Assert.That(ends, Is.GreaterThan(1));
            Assert.That(def.Nodes.Properties().Select(n => n.Name).Except(nodes), Is.Empty, $"{find}: things nobody ever reads");
        }

        /// <summary>From the road to every container, whatever has fallen where; under a roof; and nobody stands in a wall.</summary>
        [Test]
        public void EveryRuinCanBeWalkedAndSearched()
        {
            Assert.That(Registry.Ruins.Sites.Count, Is.EqualTo(Registry.Ruins.Maps.Count).And.GreaterThanOrEqualTo(50));
            var shapes = new HashSet<string>();
            foreach (var s in Registry.Ruins.Sites)
            {
                var map = Registry.Ruins.Maps[s.Id];
                var grid = new Grid(map);
                var start = map.Spawns.Single();
                Assert.That(grid.Passable(start.X, start.Y), Is.True, s.Id);
                foreach (var spot in map.Spots) Assert.That(grid.FindPath(start.X, start.Y, spot.Value.X, spot.Value.Y), Is.Not.Null.And.Not.Empty, $"{s.Id}: {spot.Key}");
                Assert.That(map.Holds.Count, Is.InRange(2, 7), s.Id);
                foreach (var id in map.Holds.Keys.Append(map.Sign))
                {
                    var prop = map.Props.Single(p => p.Id == id);
                    Assert.That(grid.FindPath(start.X, start.Y, (int)prop.X, (int)prop.Y, new PathOpts { AdjacentOk = true }), Is.Not.Null.And.Not.Empty, $"{s.Id}: {id}");
                }
                foreach (var h in map.Holds) Assert.That((map.Containers[h.Key].Lock ?? 0) > 0, Is.EqualTo(h.Value.Locked), $"{s.Id}: {h.Key}");
                var plan = PlacePlan.Build(map);
                Assert.That(plan.Rooms.Count, Is.GreaterThanOrEqualTo(2), $"{s.Id}: no building");
                Assert.That(plan.Walls.SelectMany(w => w.Openings).Count(o => o.Kind != PlacePlan.OpeningKind.Window), Is.GreaterThanOrEqualTo(plan.Rooms.Count), $"{s.Id}: rooms without doors");
                Assert.That(plan.Markers.Count(m => m.Kind == "container"), Is.EqualTo(map.Holds.Count), s.Id);
                shapes.Add(string.Join("\n", map.Layout));
            }
            Assert.That(shapes.Count, Is.EqualTo(Registry.Ruins.Sites.Count), "two ruins are the same building");
        }

        [Test]
        public void SalvageIsWorthWhatTheRegionSaysAndThins()
        {
            var first = new Dictionary<string, List<int>>();
            foreach (var s in Registry.Ruins.Sites)
                for (uint seed = 1; seed <= 6; seed++)
                {
                    var g = Nobody(seed);
                    var band = Registry.Ruins.Bands[s.Region];
                    Ruins.Arrive(g, s.Id);
                    var r = g.World.Ruins[s.Id];
                    Assert.That(Ruins.Worth(g, s.Id), Is.EqualTo(r.Put).Within(1), s.Id);
                    Assert.That(r.Put, Is.LessThanOrEqualTo(band.Worth[1] + 1), s.Id);
                    if (r.Paper == null) { Assert.That(r.Put, Is.GreaterThanOrEqualTo(band.Worth[0] * 0.6), $"{s.Id}: {r.Put}"); (first.TryGetValue(s.Region, out var l) ? l : first[s.Region] = new List<int>()).Add(r.Put); }
                    foreach (var h in Registry.Ruins.Maps[s.Id].Holds) foreach (var i in g.Containers[Containers.Key(s.Id, h.Key)].Items)
                    {
                        var row = Registry.Ruins.Tables[h.Value.Table].Find(t => (string)t[0] == i.Def);
                        Assert.That(row.Count < 5 || (int)row[4] <= band.Tier, Is.True, $"{s.Id}: {i.Def} is not found this near home");
                    }
                    // emptied each time, for two years
                    var total = r.Put; var last = r.Put;
                    for (var visit = 0; visit < 34; visit++)
                    {
                        foreach (var h in Registry.Ruins.Maps[s.Id].Holds.Keys) { var c = g.Containers[Containers.Key(s.Id, h)]; c.Items.Clear(); c.Tolls = 0; }
                        Ruins.Leave(g, s.Id);
                        g.Minutes += 1440 * (Registry.Ruins.RefillDays - 1);
                        Assert.That(Ruins.Arrive(g, s.Id), Is.False, "too soon");
                        g.Minutes += 1440;
                        Assert.That(Ruins.Arrive(g, s.Id), Is.True);
                        total += r.Put; last = r.Put;
                    }
                    Assert.That(last, Is.LessThanOrEqualTo(band.Worth[0] * 0.15 + 1), $"{s.Id}: still worth {last} after two years");
                    Assert.That(total, Is.LessThan(band.Worth[1] * 2 + 34 * (band.Worth[0] * 0.15 + 1)), s.Id);
                }
            TestContext.Out.WriteLine(string.Join("  ", first.Select(f => $"{f.Key} {f.Value.Average():0}")));
        }

        [Test]
        public void ARuinKeepsWhatIsThePlayersAndWhoIsNotFinishedWith()
        {
            var (g, site) = With(Nobody, r => r.Paper?.Twist == "winter");
            var r0 = g.World.Ruins[site]; var who = r0.Paper.Id;
            var key = Containers.Key(site, Registry.Ruins.Maps[site].Holds.Keys.First());
            foreach (var h in Registry.Ruins.Maps[site].Holds.Keys) { g.Containers[Containers.Key(site, h)].Items.Clear(); g.Containers[Containers.Key(site, h)].Tolls = 0; }
            Inv.AddItem(g.Containers[key], Inv.MakeItem("k_photo", 1));
            Ruins.Leave(g, site);
            g.Minutes += 1440 * 40;
            Assert.That(Ruins.Arrive(g, site), Is.True);
            Assert.That(g.Containers[key].Items.Any(i => i.Def == "k_photo"), Is.True, "what the player left is there");
            Assert.That(g.World.Ruins[site].Paper.Id, Is.EqualTo(who), "somebody not finished with waits");
            g.SetFlag(Jobs.Flag(who), "left");
            foreach (var h in Registry.Ruins.Maps[site].Holds.Keys) { g.Containers[Containers.Key(site, h)].Items.Clear(); g.Containers[Containers.Key(site, h)].Tolls = 0; }
            Ruins.Leave(g, site);
            g.Minutes += 1440 * 40;
            Ruins.Arrive(g, site);
            Assert.That(g.World.Ruins[site].Paper?.Id, Is.Not.EqualTo(who), "somebody finished with is not");
        }

        [Test]
        public void TheDeadDoNotKeepARuin()
        {
            var (g, site) = With(Nobody, r => r.Paper != null && r.Paper.People.Count > 0);
            var p = g.World.Ruins[site].Paper;
            foreach (var who in p.People.Keys) SecondFace.Core.Npc.Deaths.Fell(g, Jobs.PersonId(p, who));
            foreach (var h in Registry.Ruins.Maps[site].Holds.Keys) { g.Containers[Containers.Key(site, h)].Items.Clear(); g.Containers[Containers.Key(site, h)].Tolls = 0; }
            Ruins.Leave(g, site);
            g.Minutes += 1440 * 40;
            Assert.That(Ruins.Arrive(g, site), Is.True);
            Assert.That(g.World.Ruins[site].Paper?.Id, Is.Not.EqualTo(p.Id));
        }

        [Test]
        public void TheSameGameHasTheSameRuinsAndASaveKeepsThem()
        {
            GameState Tour(uint seed) { var g = Nobody(seed); foreach (var s in Registry.Ruins.Sites) Ruins.Arrive(g, s.Id); return g; }
            string Of(GameState g) => JsonConvert.SerializeObject(new { g.World.Ruins, g.Containers }, SaveManager.Json);
            var a = Tour(11);
            Assert.That(Of(Tour(11)), Is.EqualTo(Of(a)));
            Assert.That(Of(Tour(12)), Is.Not.EqualTo(Of(a)));
            var back = Copy(a);
            Assert.That(Of(back), Is.EqualTo(Of(a)));
            Ruins.Register(a);
            var trees = Registry.Dialogues.Keys.Count(k => k.StartsWith("d_ruin_") || k.StartsWith("d_find_"));
            Ruins.Register(back);
            Assert.That(Registry.Dialogues.Keys.Count(k => k.StartsWith("d_ruin_") || k.StartsWith("d_find_")), Is.EqualTo(trees).And.GreaterThan(60));
            // a whole game's ruins: nearly every place says something of its own, about half have somebody in them, and no
            // two of those people have the same name
            var finds = a.World.Ruins.Values.Select(r => r.Find.Twist).ToList();
            Assert.That(finds.Distinct().Count(), Is.GreaterThanOrEqualTo(26));
            var there = a.World.Ruins.Values.Where(r => r.Paper != null).ToList();
            Assert.That(there.Count, Is.InRange(18, 40));
            Assert.That(there.GroupBy(r => r.Paper.Twist).Max(x => x.Count()), Is.LessThanOrEqualTo(6));
            foreach (var n in there.SelectMany(r => Jobs.People(r.Paper))) Assert.That(Registry.OutfitRoles.Keys, Does.Contain(n.Role), n.Id);
        }

        /// <summary>Each stands by its own road, on dry ground, clear of every other place.</summary>
        [Test]
        public void EveryRuinIsInTheWorld()
        {
            var at = TestContext.CurrentContext.TestDirectory;
            var file = "unity/Assets/StreamingAssets/world/";
            while (at != null && !Directory.Exists(Path.Combine(at, file))) at = Path.GetDirectoryName(at);
            Assert.That(at, Is.Not.Null, "the world's data");
            var layout = WorldLayout.Read(File.ReadAllText(Path.Combine(at, file, "places.json")), File.ReadAllText(Path.Combine(at, file, "roads.json")));
            foreach (var s in Registry.Ruins.Sites)
            {
                Assert.That(layout.Places.TryGetValue(s.Id, out var p), Is.True, $"{s.Id}: run tools/unity/world.py");
                Assert.That(p.Map, Is.EqualTo(s.Id)); Assert.That(p.Name, Is.EqualTo(s.Name)); Assert.That(p.Region, Is.EqualTo(s.Region));
                Assert.That(p.Size[0], Is.EqualTo(PlacePlan.Tile * Registry.Maps[s.Id].Layout[0].Length), s.Id);
                Assert.That(p.Elevation, Is.GreaterThan(layout.SeaLevel), s.Id);
                foreach (var o in layout.Places.Values)
                    if (o.Id != p.Id) Assert.That(Math.Max(Math.Abs(o.Centre[0] - p.Centre[0]) - (o.Size[0] + p.Size[0]) / 2, Math.Abs(o.Centre[1] - p.Centre[1]) - (o.Size[1] + p.Size[1]) / 2), Is.GreaterThan(100), $"{s.Id} and {o.Id}");
                var road = layout.Roads.Single(r => r.Id == s.Road);
                double Near(float[] a, float[] b) { double vx = b[0] - a[0], vz = b[1] - a[1], t = Math.Max(0, Math.Min(1, ((p.Centre[0] - a[0]) * vx + (p.Centre[1] - a[1]) * vz) / (vx * vx + vz * vz))); return Math.Sqrt(Math.Pow(p.Centre[0] - a[0] - t * vx, 2) + Math.Pow(p.Centre[1] - a[1] - t * vz, 2)); }
                var d = Enumerable.Range(0, road.Points.Count - 1).Min(i => Near(road.Points[i], road.Points[i + 1]));
                Assert.That(d, Is.LessThan(90), $"{s.Id}: {d:0} m from its road");
            }
        }
    }
}
