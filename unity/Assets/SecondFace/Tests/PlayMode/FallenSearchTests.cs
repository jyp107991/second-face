using System.Collections;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Inventory;
using SecondFace.Core.World;
using SecondFace.Game;
using SecondFace.Game.Fighting;
using SecondFace.Game.Play;
using SecondFace.Game.UI;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SecondFace.Tests
{
    /// <summary>The fallen searched, in the game (what they have: EditMode FallenTests). A fight in Shale with several of its people: one
    /// falls, the rest give up. One button by the result opens one page with everything; a tap on the body opens what is on it, a bundle lies
    /// where a weapon was laid down, and a game saved in the middle of it finds the rest as it was left.</summary>
    public class FallenSearchTests : IPrebuildSetup
    {
        /// <summary>The places stand as the app has them (run by itself, it played in the committed copies, however old).</summary>
        public void Setup() => new PlacesPlayTests().Setup();

        [UnityTearDown]
        public IEnumerator TearDown() { yield return BootTests.Clear(); }

        private static IEnumerator Until(System.Func<bool> so, float seconds)
        {
            var t = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t < seconds && !so()) yield return null;
        }

        private static Inventory Has(Core.State.GameState g, FallenState f) => g.Containers.TryGetValue(f.Key, out var i) ? i : Inv.Empty();
        private static bool Armed(Inventory i) => i.Items.Any(x => Items.Def(x.Def).Weapon is { Consumable: not true });
        /// <summary>Somebody whose content gives them a weapon to hold.</summary>
        private static bool Fights(Core.Npc.NpcDef d) => d?.Equip != null && d.Equip.Any(i => Items.Has(i) && Items.Def(i).Weapon is { Consumable: not true });

        [UnityTest, Timeout(1200000)]
        public IEnumerator WhatTheFallenHadIsThereToBeTaken()
        {
            Bootstrap boot = null;
            yield return BootTests.Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            var g = walk.Game; var c = walk.Combat; var me = walk.Walker.transform.position;
            var arms = walk.People.StandingPeople.Where(p => p.Def != null && !p.Inside && p.Agent != null && p.Agent.enabled && p.Agent.isOnNavMesh
                && Fights(p.Def))
                .OrderBy(p => (p.transform.position - me).sqrMagnitude).ToList();
            Assert.That(arms, Is.Not.Empty, "somebody armed about");
            PartyTests.Quiet(walk);
            Assert.That(c.Begin(arms[0]), Is.True, "a fight with them");
            yield return Until(() => c.Active && c.PlayersTurn, 300f);
            Assert.That(c.PlayersTurn, Is.True, "the player's turn");
            var them = c.Battle.Units.Where(u => u.Hostile).ToList();
            var falls = them.First(u => u.C.Id == arms[0].Def.Id); var gaveUp = them.Where(u => u != falls).ToList();
            foreach (var u in gaveUp) { c.Battle.Surrender(u); c.ViewFor(u).OnYield(); }
            falls.C.Sheet.Hp = 0; c.ViewFor(falls).OnFall(walk.Walker.transform.position);
            c.Battle.CheckEnd();
            // the button stands by the result
            yield return Until(() => c.LastSummary != null, 60f);
            Assert.That(c.LastSummary, Is.Not.Null, "the fight's result");
            Assert.That(walk.Search.Button, Is.Not.Null, "and by it, what the fallen had"); Assert.That(c.Hud.SummaryShown, Is.True);
            yield return null; yield return null;
            var b = walk.Search.Button.worldBound;
            Assert.That(b.height, Is.GreaterThanOrEqualTo(Interactable.Finger * 2f), "a finger wide");
            var stood = WorldOrigin.ToWorld(walk.Walker.transform.position);   // (what is within reach of here is on the page)
            Assert.That(b.width, Is.GreaterThan(b.height)); Assert.That(walk.Search.Button.Q<Label>().text, Is.EqualTo(Strings.Get("fallen.search")));
            yield return ScreenshotTests.Capture("fallen_button", 1600, 720);
            yield return Until(() => !c.Active, 60f);
            Assert.That(c.Active, Is.False, "the fight ended");
            c.Truce(1e6, 0);
            // on who fell, and on the ground where each of the others stood
            var fell = Fallen.Of(g, Fallen.Key(falls.C.Id));
            Assert.That(fell, Is.Not.Null, "what they had"); Assert.That(Armed(Has(g, fell)), Is.True, "the weapon they fought with among it");
            var laid = g.World.Fallen.Where(f => f.Laid).ToList();
            foreach (var u in gaveUp.Where(u => Fights(walk.People.StandingPeople.FirstOrDefault(p => p.Def?.Id == u.C.Id)?.Def)))
                Assert.That(laid.Any(f => f.Who == u.C.Id), Is.True, $"{u.C.Id} laid theirs down");
            foreach (var f in laid) { Assert.That(walk.Piles.Of(f.Key), Is.Not.Null, $"{f.Key}: a bundle where it lies"); Assert.That(Armed(Has(g, f)), Is.True, f.Key); }
            // whoever gave theirs up goes on without it
            yield return new WaitForSeconds(1.5f);
            foreach (var f in laid)
                if (walk.People.StandingPeople.FirstOrDefault(p => p.Def?.Id == f.Who) is { } p && p.GetComponentInChildren<Fighter>() is { } left)
                    Assert.That(left.Held.Shown, Is.False, $"{f.Who} has it still");
            yield return Until(() => walk.Dead.MarkOf(falls.C.Id) != null, 40f);
            var mark = walk.Dead.MarkOf(falls.C.Id);
            Assert.That(mark, Is.Not.Null, "the body can be searched"); Assert.That(walk.Piles.Of(fell.Key), Is.Null, "no bundle while the body lies there");
            Assert.That(mark.GetComponent<Interactable>().Verbs, Is.EqualTo(new[] { "search" }));

            // one page with all of it, and nothing lost by leaving it
            var all = Fallen.Near(g, stood.x, stood.y, stood.z); var many = all.Sum(f => Has(g, f).Items.Count);
            Assert.That(all, Does.Contain(fell)); Debug.Log($"FallenSearchTests: {them.Count} against the player, {laid.Count} laid theirs down, {all.Count} within reach, {many} things");
            BootTests.Press(walk.Search.Button);
            yield return Until(() => walk.Loot is { IsOpen: true }, 10f);
            Assert.That(walk.Loot is { IsOpen: true }, Is.True, "the page"); Assert.That(walk.Search.Button, Is.Null, "the button has done its work");
            Assert.That(walk.Loot.Theirs.Count, Is.EqualTo(many), "everything from everybody");
            yield return null; yield return null;
            yield return ScreenshotTests.Capture("fallen_page", 1600, 720);
            var carried = g.Pc.Inventory.Items.Sum(i => i.Qty);
            walk.Loot.Take(many - 1);   // (the last on the page: the farthest one's)
            Assert.That(g.Pc.Inventory.Items.Sum(i => i.Qty), Is.GreaterThan(carried)); Assert.That(all.Sum(f => Has(g, f).Items.Count), Is.EqualTo(many - 1), "one taken, the rest left");
            walk.Loot.Close();
            yield return Until(() => boot.UI.Top == null, 5f);
            foreach (var f in Fallen.Left(g).Where(f => f.Laid)) Assert.That(walk.Piles.Of(f.Key), Is.Not.Null, "what was left lies there still");

            // saved in the middle of it: the body is gone, and what was on it lies where it lay
            Assert.That(boot.Save("slot1"), Is.Not.Null); var keys = Fallen.Left(g).Select(f => f.Key).ToList(); var left0 = Has(g, fell).Items.Count;
            Assert.That(keys, Does.Contain(fell.Key));
            Assert.That(boot.Load("slot1"), Is.True);
            yield return Until(() => walk.Game != g && walk.Placed && walk.Ready && walk.Nav.Settled && boot.UI.Top == null, 300f);
            Assert.That(walk.Game != g && walk.Placed && walk.Ready, Is.True, "the game loaded");
            g = walk.Game;
            Assert.That(Fallen.Left(g).Select(f => f.Key), Is.EqualTo(keys));
            Assert.That(Has(g, Fallen.Of(g, fell.Key)).Items.Count, Is.EqualTo(left0));
            yield return Until(() => walk.Piles.Of(fell.Key) != null, 10f);
            var bundle = walk.Piles.Of(fell.Key);
            Assert.That(bundle, Is.Not.Null, "a bundle where the body was");
            // walked to, stooped to, opened, all taken in one
            PartyTests.Quiet(walk);
            // (their back to it: they come round as they would to a person, never in one frame, V138)
            var body = walk.Walker; var back = body.transform.position - bundle.transform.position; back.y = 0f;
            if (back.sqrMagnitude > 0.01f) body.transform.rotation = Quaternion.LookRotation(back, Vector3.up);
            var way = body.transform.forward; var fastest = 0f; var limit = Mathf.Max(300f, body.Agent.angularSpeed) * 1.25f;
            bundle.GetComponent<Interactable>().Choose("take");
            yield return Until(() =>
            {
                if (Time.deltaTime > 0f) fastest = Mathf.Max(fastest, Vector3.Angle(way, body.transform.forward) / Time.deltaTime);
                way = body.transform.forward;
                return walk.Loot is { IsOpen: true };
            }, 60f);
            Debug.Log($"FallenSearchTests: the fastest turn {fastest:0} degrees a second of {limit:0}");
            Assert.That(fastest, Is.LessThan(limit), "the body turned faster than feet can follow");
            Assert.That(walk.Loot is { IsOpen: true }, Is.True, "the bundle opens");
            Assert.That(walk.Loot.Theirs.Count, Is.EqualTo(left0));
            walk.Loot.TakeAll(); walk.Loot.Close();
            yield return Until(() => boot.UI.Top == null && walk.Piles.Of(fell.Key) == null, 5f);
            Assert.That(walk.Piles.Of(fell.Key) == null, Is.True, "nothing is left of it"); Assert.That(Fallen.Of(g, fell.Key), Is.Null);
        }
    }
}
