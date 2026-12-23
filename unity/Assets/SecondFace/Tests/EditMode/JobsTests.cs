using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Dialogue;
using SecondFace.Core.Inventory;
using SecondFace.Core.Quest;
using SecondFace.Core.Save;
using SecondFace.Core.State;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>
    /// Paid work (P12): every kind of work with everything that can be wrong with it is rolled at the boards and played to
    /// its end down every road the content allows, through the game's own dialogue and quest engines.
    /// </summary>
    public class JobsTests
    {
        [SetUp] public void Load() => ContentFixture.Db();
        [TearDown] public void Clean() => Jobs.Register(States.NewGame("shale", 1, 1));   // (no test's jobs left in the registries)

        /// <summary>Someone with nothing: no skill worth the name, no money, empty pockets.</summary>
        private static GameState Nobody(uint seed = 7)
        {
            var g = States.NewGame("shale", 1, 1);
            g.RngState = seed;
            foreach (var a in g.Pc.Sheet.BaseAttrs.Keys.ToList()) g.Pc.Sheet.BaseAttrs[a] = 1;
            g.Pc.Inventory.Items.Clear();
            return g;
        }

        private static GameState Copy(GameState g) => JsonConvert.DeserializeObject<GameState>(JsonConvert.SerializeObject(g, SaveManager.Json), SaveManager.Json);

        /// <summary>A paper of a given kind and twist, taken from whichever board can print it.</summary>
        private static (GameState g, JobPaper p) Taken(string template, string twist, uint seed = 7)
        {
            for (var k = 0; k < 400; k++)
                foreach (var board in Registry.Jobs.Boards.Keys)
                {
                    var g = Nobody(seed);
                    g.World.JobSeed = seed;
                    var p = Jobs.Roll(g, board, 0, k);
                    if (p == null || p.Template != template || p.Twist != twist) continue;
                    g.World.Boards[board] = new List<JobNail> { new() { Paper = p, Count = k + 1 } };
                    Assert.That(Jobs.Take(g, p.Id), Is.True);
                    var q = new QuestEngine(Registry.Quests, g);
                    q.QuestStart(p.Id);
                    q.Update();
                    return (g, p);
                }
            Assert.Fail($"{template}/{twist} is never printed");
            return default;
        }

        private sealed class End { public string Trail; public bool Check; public bool Fought; public GameState G; public string Status; }

        private static void Talk(GameState g, string tree, string trail, bool check, Action<GameState, string, bool> ended, Func<string, bool> skip = null) =>
            TalkThrough.Every(g, tree, trail, check, ended, Jobs.Register, skip);

        private static void Update(GameState g) => new QuestEngine(Registry.Quests, g).Update();

        /// <summary>Every way a taken job can go, to its end.</summary>
        private static List<End> Play(GameState g, JobPaper p)
        {
            var ends = new List<End>();
            void Settle(GameState s, string trail, bool check, bool fought)
            {
                Update(s);
                var q = s.World.Quests[p.Id];
                if (q.Status != "active") { ends.Add(new End { Trail = trail, Check = check, Fought = fought, G = s, Status = q.Status }); return; }
                if (q.Stage == "go")
                {
                    if (!s.FlagTruthy(Jobs.Flag(p.Id) + ".fight")) return;   // (walked away from: it is still there)
                    foreach (var won in new[] { true, false })
                    {
                        var f = Copy(s);
                        Jobs.FightOver(f, Jobs.People(p).Select(n => n.Id), won);
                        Assert.That(f.FlagTruthy(Jobs.Flag(p.Id)), Is.True, $"{p.Template}/{p.Twist}: a fight {(won ? "won" : "lost")} comes to nothing");
                        Settle(f, trail + (won ? " > won" : " > lost"), check, true);
                    }
                    return;
                }
                Assert.That(q.Stage, Does.StartWith("o_"));
                var before = ends.Count;
                Talk(s, Jobs.BoardTree(p.Far), trail, check, (e, t, c) =>
                {
                    Update(e);
                    if (e.World.Quests[p.Id].Status != "active") ends.Add(new End { Trail = t, Check = c, Fought = fought, G = e, Status = e.World.Quests[p.Id].Status });
                }, id => id.StartsWith("read_"));
                Assert.That(ends.Count, Is.GreaterThan(before), $"{p.Template}/{p.Twist}: nobody at the board to settle it with after {trail}");
            }
            Talk(g, Jobs.SceneTree(p.Id), p.Id, false, (s, t, c) => Settle(s, t, c, false));
            return ends;
        }

        private static IEnumerable<TestCaseData> Twists()
        {
            ContentFixture.Db();
            foreach (var t in Registry.Jobs.Templates) foreach (var x in t.Twists) yield return new TestCaseData(t.Id, x.Id).SetName($"Job_{t.Id}_{x.Id}");
        }

        /// <summary>However it is played it ends; someone with no skill, no money and no wish to fight can finish it and be
        /// paid; there is more than one honest end to it; and whatever is paid lies in the region's band.</summary>
        [TestCaseSource(nameof(Twists))]
        public void EveryRoadLeadsSomewhere(string template, string twist)
        {
            var (g, p) = Taken(template, twist);
            var x = Jobs.TwistOf(p);
            var ends = Play(g, p);
            var band = Registry.Jobs.Bands[p.Region];
            Assert.That(ends, Is.Not.Empty);
            foreach (var e in ends)
            {
                Assert.That(e.Status, Is.EqualTo("done").Or.EqualTo("failed"), e.Trail);
                var result = e.G.World.Quests[p.Id].Stage.Substring(2);
                var pay = Jobs.PayOf(p, x.Results[result]);
                if (x.Results[result].Pay != null) Assert.That(pay, Is.InRange(band.Tolls[0], band.Tolls[1]), e.Trail);
                else Assert.That(pay, Is.Zero, e.Trail);
            }
            var plain = ends.Where(e => !e.Check && !e.Fought && e.Status == "done").ToList();
            Assert.That(plain.Any(e => Inv.CountItem(e.G.Pc.Inventory, "tolls") >= band.Tolls[0]), Is.True, "nobody without a skill, a coin or a weapon can finish this and be paid");
            var how = ends.Where(e => e.Status == "done").Select(e => e.G.World.Quests[p.Id].Stage).Distinct().Count();
            Assert.That(how, Is.GreaterThanOrEqualTo(2), "only one way to finish it");
        }

        /// <summary>Everyone who stands in a scene can die there, and the job still ends.</summary>
        [TestCaseSource(nameof(Twists))]
        public void NobodyIsNeededAlive(string template, string twist)
        {
            var (g, p) = Taken(template, twist);
            foreach (var n in Jobs.People(p))
            {
                Assert.That(Registry.Npcs.ContainsKey(n.Id), Is.True);
                Assert.That(Registry.Dialogues.ContainsKey(n.Dialogue), Is.True);
                foreach (var i in (n.Equip ?? new List<string>()).Concat(n.InventoryItems.Select(e => e.id))) Assert.That(Registry.Items.ContainsKey(i), Is.True, i);
            }
            if (Jobs.People(p).Count == 0) return;
            var s = Copy(g);
            foreach (var n in Jobs.People(p)) s.Npcs[$"road/{n.Id}"] = new NpcSave { Dead = true };
            Update(s);
            Assert.That(s.World.Quests[p.Id].Stage, Is.Not.EqualTo("go"), "everyone is dead and the job still waits for them");
        }

        [Test]
        public void TheSameGameHasTheSamePapers()
        {
            string All(uint seed)
            {
                var g = Nobody(seed); Jobs.Sync(g);
                return string.Join("|", g.World.Boards.OrderBy(b => b.Key).SelectMany(b => b.Value).Select(n => n.Paper.Template + n.Paper.Twist + n.Paper.Title + n.Paper.Pay + n.Paper.People["client"].Name));
            }
            Assert.That(All(11), Is.EqualTo(All(11)));
            Assert.That(All(11), Is.Not.EqualTo(All(12)));
        }

        [Test]
        public void EveryBoardHasPapersAndPaysWhatItsRegionPays()
        {
            var g = Nobody(); Jobs.Sync(g);
            foreach (var b in Registry.Jobs.Boards.Keys)
            {
                var nails = g.World.Boards[b];
                Assert.That(nails.Count(n => n.Paper != null), Is.EqualTo(Registry.Jobs.Papers), b);
                foreach (var n in nails)
                {
                    var band = Registry.Jobs.Bands[n.Paper.Region];
                    Assert.That(n.Paper.Pay, Is.InRange(band.Tolls[0], band.Tolls[1]), b);
                    Assert.That(n.Paper.Xp, Is.InRange(band.Xp[0], band.Xp[1]), b);
                    Assert.That(n.Paper.Title + n.Paper.Brief, Does.Not.Contain("{"), b);
                    Assert.That(Registry.WorldMap.Routes.Any(r => (r.A == n.Paper.From && r.B == n.Paper.To) || (r.B == n.Paper.From && r.A == n.Paper.To)), Is.True, b);
                }
            }
        }

        /// <summary>No clock runs out: a paper nobody takes is there a year later, and so is a job nobody has done.</summary>
        [Test]
        public void NothingRunsOut()
        {
            var g = Nobody(); Jobs.Sync(g);
            var before = g.World.Boards["shale"].Select(n => n.Paper.Id).ToList();
            var q = new QuestEngine(Registry.Quests, g);
            Logic.Apply(Logic.Fx($"[{{\"job\":\"{before[0]}\"}}]"), g, q);
            Assert.That(g.World.Quests[before[0]].Status, Is.EqualTo("active"));
            g.Minutes += 365 * 1440;
            Jobs.Sync(g); q.Update();
            Assert.That(g.World.Quests[before[0]].Stage, Is.EqualTo("go"));
            var after = g.World.Boards["shale"].Select(n => n.Paper.Id).ToList();
            Assert.That(after[1], Is.EqualTo(before[1]));
            Assert.That(after[2], Is.EqualTo(before[2]));
            Assert.That(after[0], Is.Not.EqualTo(before[0]), "the nail the player emptied has a new paper");
        }

        /// <summary>A taken paper's nail stays bare for a few days, then holds another.</summary>
        [Test]
        public void ATakenPaperIsReplacedInTime()
        {
            var g = Nobody(); Jobs.Sync(g);
            Assert.That(Jobs.Take(g, g.World.Boards["shale"][0].Paper.Id), Is.True);
            Jobs.Sync(g);
            Assert.That(g.World.Boards["shale"][0].Paper, Is.Null);
            g.Minutes += Registry.Jobs.RefillDays * 1440;
            Jobs.Sync(g);
            Assert.That(g.World.Boards["shale"][0].Paper, Is.Not.Null);
        }

        /// <summary>The board is read like any conversation: a paper opens, is taken down, and is a quest in the notebook.</summary>
        [Test]
        public void APaperIsTakenFromTheBoard()
        {
            var g = Nobody(); Jobs.Sync(g);
            var p = g.World.Boards["shale"][1].Paper;
            var q = new QuestEngine(Registry.Quests, g);
            var r = new DialogueRunner(Registry.Dialogues[Jobs.BoardTree("shale")], g, new TalkThrough.Host(q));
            r.Choose("read_" + p.Id);
            Assert.That(r.View().Text, Does.Contain($"{p.Pay} Tolls"));
            r.Choose("take_" + p.Id);
            Assert.That(r.View().Options.Any(o => o.Id == "read_" + p.Id), Is.False, "the paper is in the player's hand");
            var j = q.Journal().Single();
            Assert.That(j.Title, Is.EqualTo(p.Title));
            Assert.That(j.Objectives.Single().Done, Is.False);
        }

        /// <summary>However the papers were taken down, whoever hears how a job went waits at its board: the first filled nail's
        /// job could not be told of until the board next changed (2026-12-23).</summary>
        [Test]
        public void ADoneJobIsToldAtItsBoardWhicheverNailItHungOn()
        {
            for (var nail = 0; nail < 3; nail++)
            {
                var g = Nobody(); Jobs.Sync(g);
                var board = g.World.Boards.First(b => b.Value.Count > nail && b.Value.All(n => n.Paper != null)
                    && Jobs.TwistOf(b.Value[nail].Paper).Outcomes.Any(o => o.Value.Result == null) && b.Value[nail].Paper.Far == b.Key).Key;
                var p = g.World.Boards[board][nail].Paper;
                var q = new QuestEngine(Registry.Quests, g);
                Logic.Apply(Logic.Fx($"[{{\"job\":\"{p.Id}\"}}]"), g, q);
                var o = Jobs.TwistOf(p).Outcomes.First(x => x.Value.Result == null).Key;
                g.SetFlag(Jobs.Flag(p.Id), o);
                q.Update();
                Jobs.Sync(g);
                var r = new DialogueRunner(Registry.Dialogues[Jobs.BoardTree(board)], g, new TalkThrough.Host(q));
                Assert.That(r.View().Options.Any(x => x.Id == $"ask_{p.Id}_{o}"), Is.True, $"nail {nail} of {board}: {p.Template}/{p.Twist}");
            }
        }

        /// <summary>The scene waits on its road, both ways along it, whatever the road's risk, and on no other; once it is played it is gone.</summary>
        [Test]
        public void TheWorkIsWhereThePaperSaid()
        {
            var g = Nobody(); Jobs.Sync(g);
            var p = g.World.Boards["shale"][0].Paper;
            var q = new QuestEngine(Registry.Quests, g);
            Logic.Apply(Logic.Fx($"[{{\"job\":\"{p.Id}\"}}]"), g, q);
            RoadEncounterDef Met(string a, string b) => Roads.Roll(g, Registry.WorldMap, new TripLeg { From = a, To = b, Risk = 0 }, Registry.RoadEncounters, new Core.Rng(1));
            Assert.That(Met(p.From, p.To)?.Dialogue, Is.EqualTo(Jobs.SceneTree(p.Id)));
            Assert.That(Met(p.To, p.From)?.Dialogue, Is.EqualTo(Jobs.SceneTree(p.Id)));
            Assert.That(Met("junction", "depot"), Is.Null);
            g.SetFlag(Jobs.Flag(p.Id), Jobs.TwistOf(p).Outcomes.Keys.First());
            q.Update();
            Assert.That(Met(p.From, p.To), Is.Null);
        }

        /// <summary>A save holds the jobs as they were rolled: the same people, the same words, the same road, in another session.</summary>
        [Test]
        public void ASaveKeepsTheJob()
        {
            var g = Nobody(); Jobs.Sync(g);
            var p = g.World.Boards["shale"][0].Paper;
            Logic.Apply(Logic.Fx($"[{{\"job\":\"{p.Id}\"}}]"), g, new QuestEngine(Registry.Quests, g));
            var scene = JsonConvert.SerializeObject(Registry.Dialogues[Jobs.SceneTree(p.Id)]);
            var s = Copy(g);
            Jobs.Sync(States.NewGame("shale", 1, 1));   // another game was begun meanwhile
            Assert.That(Registry.Quests.ContainsKey(p.Id), Is.False, "another game's jobs are not this one's");
            Jobs.Sync(s);
            Assert.That(JsonConvert.SerializeObject(Registry.Dialogues[Jobs.SceneTree(p.Id)]), Is.EqualTo(scene));
            Assert.That(new QuestEngine(Registry.Quests, s).Journal().Single().Title, Is.EqualTo(p.Title));
        }
    }
}
