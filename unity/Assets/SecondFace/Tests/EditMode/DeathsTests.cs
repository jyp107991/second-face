using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core.Combat;
using SecondFace.Core.Npc;
using SecondFace.Core.State;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>Who is out of the story's way after a fight: the dead, and the beaten who live (2026-12-22: fights in the main story waited
    /// for deaths, and one who gave up or got away left it standing still).</summary>
    public class DeathsTests
    {
        private static bool Test(GameState g, string what, string who) => Logic.Test(new JObject { [what] = who }, g);

        [Test]
        public void SomebodyWhoGivesUpIsOutOfItAndNotDead()
        {
            var g = new GameState();
            Assert.That(Test(g, "out", "npc_test_lead"), Is.False, "before the fight");
            Deaths.Yielded(g, "npc_test_lead", "npc_test_lead_later", "yard");
            foreach (var id in new[] { "npc_test_lead", "npc_test_lead_later", "yard/npc_test_lead_later" }) Assert.That(Test(g, "out", id), Is.True, id);
            Assert.That(Test(g, "dead", "npc_test_lead"), Is.False, "alive");
            Deaths.Fell(g, "npc_test_other", "npc_test_post", "yard");
            Assert.That(Test(g, "out", "npc_test_post") && Test(g, "dead", "npc_test_post"), Is.True, "the dead are out of it too");
            Deaths.Yielded(g, "npc_test_other", "npc_test_post", "yard");
            Assert.That(g.Npcs["npc_test_other"].Yielded, Is.Null, "the dead do not give up");
        }

        [Test]
        public void AYieldHoldsAtItsPostUntilTheStoryTurnsThem()
        {
            var g = new GameState();
            Deaths.Yielded(g, "npc_test_lead", "npc_test_lead", "yard");
            Assert.That(Deaths.HasYielded(g, "npc_test_lead", "npc_test_lead", "yard"), Is.True);
            Assert.That(Deaths.HasYielded(g, "npc_test_lead", "npc_test_lead_later", "yard"), Is.False, "somewhere else later on, an enemy again");
            Deaths.TurnedAgain(g, "npc_test_lead", "npc_test_lead", "yard");
            Assert.That(Deaths.HasYielded(g, "npc_test_lead", "npc_test_lead", "yard"), Is.False, "turned by the story");
        }
    }
}
