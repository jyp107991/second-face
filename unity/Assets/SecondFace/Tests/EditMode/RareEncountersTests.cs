using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Inventory;
using SecondFace.Core.State;
using SecondFace.Core.Stats;

namespace SecondFace.Tests
{
    /// <summary>The rare encounters (B7): each a whole small story that anybody can finish, with nothing in it unheard.</summary>
    public class RareEncountersTests
    {
        private static GameState Who(bool able)
        {
            var g = States.NewGame("shale", 1, 1);
            foreach (var a in g.Pc.Sheet.BaseAttrs.Keys.ToList()) g.Pc.Sheet.BaseAttrs[a] = able ? 10 : 1;
            g.Pc.Inventory.Items.Clear();
            if (!able) return g;
            foreach (var s in Sheet.Skills(g.Pc.Sheet).Keys.ToList()) g.Pc.Sheet.SkillBought[s] = 200;
            Inv.AddItem(g.Pc.Inventory, Inv.MakeItem("c_water", 2));
            g.Pc.Inventory.Tolls = 100;
            return g;
        }

        private static IEnumerable<TestCaseData> Rare()
        {
            ContentFixture.Db();
            return Registry.RoadEncounters.Values.Where(e => e.Id.StartsWith("re_rare_") && e.Dialogue != null).Select(e => new TestCaseData(e.Id).SetName(e.Id));
        }

        [TestCaseSource(nameof(Rare))]
        public void EveryWayThroughItEnds(string id)
        {
            ContentFixture.Db();
            var e = Registry.RoadEncounters[id];
            Assert.That(e.Once, Is.True); Assert.That(e.Regions, Is.Not.Empty);
            var map = Registry.Maps[e.Map];
            foreach (var n in e.Npcs) { Assert.That(map.Spots.Keys, Does.Contain(n.Spot), $"{id}: {n.Def}"); Assert.That(Registry.OutfitRoles.Keys, Does.Contain(Registry.Npcs[n.Def].Role), n.Def); }
            Assert.That(e.Npcs.Select(n => n.Spot).Distinct().Count(), Is.EqualTo(e.Npcs.Count));
            var heard = new HashSet<string>();
            foreach (var able in new[] { false, true })
            {
                var ends = new HashSet<string>();
                TalkThrough.Every(Who(able), e.Dialogue, id, false, (g, trail, _) =>
                {
                    ends.Add(string.Join(",", g.Flags.Where(f => f.Key.StartsWith("rr_")).Select(f => f.Key + "=" + f.Value)));
                }, _ => { }, null, heard);
                Assert.That(ends.Count(x => x != ""), Is.GreaterThanOrEqualTo(1), $"{id}: nothing comes of it for {(able ? "someone able" : "someone with nothing")}");
                TestContext.Out.WriteLine($"{(able ? "able   " : "nothing")} {ends.Count} ends: {string.Join(" | ", ends)}");
            }
            Assert.That(Registry.Dialogues[e.Dialogue].Nodes.Keys.Except(heard), Is.Empty, $"{id}: nobody ever hears");
        }

        /// <summary>What is left on the road afterwards is only there for whoever left it, and every region has two of its own.</summary>
        [Test]
        public void EveryRegionHasSomeAndWhatFollowsWaitsForWhatWasDone()
        {
            ContentFixture.Db();
            var rare = Registry.RoadEncounters.Values.Where(e => e.Id.StartsWith("re_rare_")).ToList();
            foreach (var region in Registry.Regions.Keys.Where(r => r != "burned_coast"))
                Assert.That(rare.Count(e => e.Dialogue != null && e.Regions.Contains(region)), Is.GreaterThanOrEqualTo(2), region);
            var g = Who(true);
            foreach (var e in rare.Where(e => e.Dialogue == null)) Assert.That(SecondFace.Core.World.Logic.Test(e.If, g), Is.False, e.Id);
        }
    }
}
