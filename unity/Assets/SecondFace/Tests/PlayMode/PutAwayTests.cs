using System.Collections;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.World;
using SecondFace.Game;
using SecondFace.Game.Play;
using SecondFace.Game.UI;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SecondFace.Tests
{
    /// <summary>
    /// The phone puts the game away in the middle of things (docs/QA.md, pass two): in a fight, in a conversation; and a save whose spot
    /// is no longer ground. What is taken up again is a game that goes on.
    /// </summary>
    public class PutAwayTests : IPrebuildSetup
    {
        public void Setup() => new PlacesPlayTests().Setup();

        [UnityTearDown]
        public IEnumerator CleanUp() { Time.timeScale = 1f; Combat.Pace = null; yield return BootTests.Clear(); }

        private static float Now => Time.realtimeSinceStartup;

        private static IEnumerator Loaded(Bootstrap boot, string slot)
        {
            Assert.That(boot.Load(slot), Is.True, slot + " loaded");
            yield return null;
            var t0 = Now;
            while (Now - t0 < 300f && (boot.Walkabout == null || !boot.Walkabout.Ready || !boot.Walkabout.Placed)) yield return null;
            Assert.That(boot.Walkabout.Ready, Is.True, $"set down ({boot.Walkabout.Line()})");
        }

        /// <summary>In a fight every save, the one the phone's putting the game away makes too, holds the game as it stood when the fight was
        /// about to start: nobody hurt, nobody dead, the fight still to come.</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator AGamePutAwayInAFightIsTakenUpBeforeIt()
        {
            using var heard = new StoryErrors();
            Walkabout walk = null;
            yield return FightMoveTests.TributeFight(w => walk = w, weak: true, seed: 7);
            var boot = Object.FindObjectsByType<Bootstrap>(FindObjectsSortMode.None).Single(b => b.Walkabout == walk);
            var g = walk.Game;
            var hp = g.Pc.Sheet.Hp;
            var downs = 0;
            void Count(string msg, string st, LogType lt) { if (msg.StartsWith("Combat log:") && msg.Contains(" is down")) downs++; }
            Application.logMessageReceived += Count;
            var t0 = Now;
            while (Now - t0 < 240f && walk.Combat.Active && downs == 0) { if (walk.Combat.PlayersTurn) yield return walk.Combat.PlayerTurnByAi(); yield return null; }
            Application.logMessageReceived -= Count;
            Assert.That(downs, Is.GreaterThan(0), "someone fell before the game was put away (else this proves nothing)");
            Assert.That(walk.Combat.Active, Is.True, "the fight still on");
            boot.SendMessage("OnApplicationPause", true);
            boot.SendMessage("OnApplicationPause", false);
            Assert.That(boot.Save("slot1"), Is.Not.Null, "and saved by hand");
            foreach (var slot in new[] { "auto", "slot1" })
            {
                var f = boot.Session.Read(slot);
                Assert.That(f, Is.Not.Null, slot);
                Assert.That(f.Meta.Title, Is.EqualTo(Strings.Get("saves.before_fight")), $"{slot} says what it is");
                Assert.That(f.State.Npcs.Where(n => n.Value.Dead == true).Select(n => n.Key), Is.Empty, $"{slot}: nobody dead yet");
                Assert.That(f.State.Pc.Sheet.Hp, Is.GreaterThanOrEqualTo(hp), $"{slot}: the player not hurt yet");
                Assert.That(f.State.Flag("tribute_fight"), Is.Not.Null, $"{slot}: the fight is still to come");
            }
            yield return Loaded(boot, "auto");
            walk = boot.Walkabout;
            t0 = Now;
            while (Now - t0 < 60f && !walk.Combat.Active) { PartyTests.Quiet(walk); yield return null; }
            Assert.That(walk.Combat.Active, Is.True, "the fight comes again: a load is no way out of it");
            heard.None();
        }

        /// <summary>A fight lost: the player chooses what to go on from; the game that is over is not saved over the one before it, and the
        /// moment before the fight is there to be taken up.</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator AFightLostIsTakenUpBeforeIt()
        {
            using var heard = new StoryErrors();
            Walkabout walk = null;
            yield return FightMoveTests.TributeFight(w => walk = w, weak: false, seed: 11);
            var boot = Object.FindObjectsByType<Bootstrap>(FindObjectsSortMode.None).Single(b => b.Walkabout == walk);
            var hp = walk.Game.Pc.Sheet.Hp;
            Combat.Pace = () => new SecondFace.Core.Combat.CombatPace(2f, true);
            var t0 = Now;
            while (Now - t0 < 900f && walk.Combat.Active)
            {
                walk.Game.Pc.Sheet.Hp = Mathf.Min(1, walk.Game.Pc.Sheet.Hp);   // (one more blow is the last)
                // (nor can the town win it for them: on some dice its people had the raiders giving up before anyone struck the player; on others one volley felled a raider from their full
                // health and the rest lost heart and ran, so they stand more than a volley and keep their heart)
                foreach (var u in walk.Combat.Battle.Units)
                {
                    if (u.C.Sheet == walk.Game.Pc.Sheet || !u.Alive) continue;
                    if (u.Hostile) { u.C.Sheet.Hp = 10 * SecondFace.Core.Stats.Sheet.Derived(u.C.Sheet).MaxHp; u.C.Morale = 100; }
                    else u.C.Sheet.Hp = Mathf.Min(1, u.C.Sheet.Hp);
                }
                if (walk.Combat.PlayersTurn) { var end = boot.UI.Root.Q<Button>("combat-end_turn"); if (end != null && end.enabledInHierarchy) BootTests.Press(end); }
                yield return null;
            }
            Assert.That(walk.Combat.Active, Is.False, "the fight came to its end in time");
            Assert.That(walk.Game.Pc.Sheet.Hp, Is.LessThanOrEqualTo(0), "and the player lost it");
            t0 = Now;
            while (Now - t0 < 30f && !(boot.UI.Top is FellScreen)) yield return null;
            Assert.That(boot.UI.Top, Is.TypeOf<FellScreen>(), "what a lost fight leaves to choose");
            Assert.That(boot.Save("slot2"), Is.Null, "a game that is over is not saved");
            boot.SendMessage("OnApplicationPause", true);
            boot.SendMessage("OnApplicationPause", false);
            Assert.That(boot.Session.Read("auto").State.Pc.Sheet.Hp, Is.GreaterThan(1), "nor over the one before it");
            for (var i = 0; i < 3; i++) yield return null;
            yield return ScreenshotTests.CaptureWithUi("fell", 1920, 1080);
            boot.UI.Root.Query<Button>().ForEach(b => { if (b.name.StartsWith("fell-")) Assert.That(b.worldBound.height, Is.GreaterThanOrEqualTo(48f), b.name + " is a finger's target"); });
            BootTests.Press(boot.UI.Root.Q<Button>("fell-again"));
            yield return null;
            t0 = Now;
            while (Now - t0 < 300f && (!boot.Walkabout.Ready || !boot.Walkabout.Placed)) yield return null;
            Assert.That(boot.Walkabout.Ready, Is.True, $"set down ({boot.Walkabout.Line()})");
            Assert.That(boot.Walkabout.Game.Pc.Sheet.Hp, Is.EqualTo(hp), "as they were before the fight");
            Assert.That(Time.timeScale, Is.EqualTo(1f), "the world goes on");
            t0 = Now;
            while (Now - t0 < 60f && !walk.Combat.Active) { PartyTests.Quiet(walk); yield return null; }
            Assert.That(walk.Combat.Active, Is.True, "and the fight comes again");
            heard.None();
        }

        /// <summary>Put away in the middle of a conversation, the game taken up has no page open, and the same person can be spoken to.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator AGamePutAwayInAConversationGoesOn()
        {
            Bootstrap boot = null;
            yield return BootTests.Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            PartyTests.Quiet(walk); yield return null;
            Townsperson Near() => walk.People.StandingPeople.Where(p => p.Def?.Dialogue != null && !p.Inside && p.GetComponent<Interactable>() != null)
                .OrderBy(p => (p.transform.position - walk.Walker.transform.position).sqrMagnitude).FirstOrDefault();
            var who = Near();
            Assert.That(who, Is.Not.Null, "someone to talk to");
            Assert.That(walk.OpenConversation(who.GetComponent<Interactable>()), Is.True, "a conversation");
            for (var i = 0; i < 30; i++) yield return null;
            Assert.That(walk.Conversation.IsOpen, Is.True);
            boot.SendMessage("OnApplicationPause", true);
            boot.SendMessage("OnApplicationPause", false);
            Assert.That(walk.Conversation.IsOpen, Is.True, "still talking when it is taken out of the pocket");
            Assert.That(boot.Session.Read("auto"), Is.Not.Null, "and saved");
            yield return Loaded(boot, "auto");
            Assert.That(walk.Conversation == null || !walk.Conversation.IsOpen, Is.True, "no page left from before");
            Assert.That(Time.timeScale, Is.EqualTo(1f), "the world goes on");
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            PartyTests.Quiet(walk); yield return null;
            who = Near();
            Assert.That(who, Is.Not.Null, "someone to talk to");
            Assert.That(walk.OpenConversation(who.GetComponent<Interactable>()), Is.True, "spoken to again");
        }

        /// <summary>Put away on the way to another map, the game taken up stands on that map, not where the player left from with the way's
        /// hours spent.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator AGamePutAwayOnAMoveGoesOnWhereItWasGoing()
        {
            Bootstrap boot = null;
            yield return ContentEventsTests.BootAtShale(b => boot = b);
            var walk = boot.Walkabout;
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            PartyTests.Quiet(walk); yield return null;
            Assert.That(walk.Move(new GotoOrder { Location = "overpass", Minutes = 30 }), Is.True, "a move");
            Assert.That(walk.Placed, Is.False, "under way");
            boot.SendMessage("OnApplicationPause", true);
            boot.SendMessage("OnApplicationPause", false);
            var kept = boot.Session.Read("auto");
            Assert.That(kept, Is.Not.Null, "saved");
            Assert.That(kept.State.Spot, Is.Null, "not at the spot left behind");
            // (a place's own map is said by the place alone: MapId is for its other rooms and storeys)
            Assert.That(kept.State.LocationId, Is.EqualTo("rustdogs"), "the place it was on its way to");
            Assert.That(SecondFace.Core.World.Here.Map(kept.State), Is.EqualTo("overpass"), "and its map");
            yield return Loaded(boot, "auto");
            walk = boot.Walkabout;
            Assert.That(walk.Game.LocationId, Is.EqualTo("rustdogs"));
            var near = boot.Stage.Streamer.PlaceSpawner.Instance("rustdogs").GetComponentsInChildren<SecondFace.Game.World.PlaceMarker>()
                .Where(m => m.Kind == "spawn" && m.Map == "overpass").Min(m => Vector3.Distance(m.transform.position, walk.Walker.transform.position));
            Assert.That(near, Is.LessThan(4f), "at one of the map's own spawns");
        }

        /// <summary>Put away with a page open in the middle of something: the save has a theft reckoned and the stakes of a game not decided
        /// given back, and the game in hand goes on as it was.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator AGamePutAwayOverAnOpenPageKeepsNothingHalfDone()
        {
            Bootstrap boot = null;
            yield return BootTests.Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            PartyTests.Quiet(walk); yield return null;
            var g = walk.Game;
            bool Robbed(SecondFace.Core.State.GameState of) => of.World.Memories.Values.Any(l => l.Any(m => m.Tag == "robbed" || m.Tag == "saw_theft"));
            var map = SecondFace.Core.Content.Registry.Maps["shale"];
            g.SetFlag(SecondFace.Core.World.Containers.UnlockedFlag(SecondFace.Core.World.Containers.Key("shale", "bar_shelf")), true);
            var shelf = Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None).First(i => i.Id == "bar_shelf");
            var screen = walk.OpenContainer(shelf, "shale", map);
            Assert.That(screen, Is.Not.Null, "the shelf opens");
            yield return null;
            Assert.That(walk.HalfDone, Is.False, "nothing taken yet");
            screen.Take(0);
            Assert.That(walk.HalfDone, Is.True);
            boot.SendMessage("OnApplicationPause", true);
            boot.SendMessage("OnApplicationPause", false);
            Assert.That(Robbed(boot.Session.Read("auto").State), Is.True, "saved with the theft reckoned");
            Assert.That(Robbed(g), Is.False, "in hand the page is still open");
            Assert.That(screen.IsOpen, Is.True);
            screen.Close();
            yield return null;
            Assert.That(Robbed(g), Is.True, "reckoned as it closes");
            Assert.That(walk.HalfDone, Is.False);

            var who = walk.People.StandingPeople.First(p => p.Def != null && !p.Inside && p.GetComponent<Interactable>() != null && SecondFace.Core.World.Dust.Purse(g, p.Def) >= 5);
            g.Pc.Inventory.Tolls = 40;
            var theirs = SecondFace.Core.World.Dust.Purse(g, who.Def);
            var table = walk.OpenDust(who.GetComponent<Interactable>(), new SecondFace.Core.World.DustTerms { Stake = 5 });
            Assert.That(table, Is.Not.Null, "a game of Dust");
            yield return null;
            Assert.That(g.Pc.Inventory.Tolls, Is.EqualTo(35), "the stake is in the pot");
            boot.SendMessage("OnApplicationPause", true);
            boot.SendMessage("OnApplicationPause", false);
            var kept = boot.Session.Read("auto").State;
            Assert.That(kept.Pc.Inventory.Tolls, Is.EqualTo(40), "saved with the stake given back");
            Assert.That(SecondFace.Core.World.Dust.Purse(kept, who.Def), Is.EqualTo(theirs), "theirs too");
            Assert.That(g.Pc.Inventory.Tolls, Is.EqualTo(35), "in hand the game goes on");
            yield return Loaded(boot, "auto");
            Assert.That(boot.Walkabout.Game.Pc.Inventory.Tolls, Is.EqualTo(40));
            Assert.That(boot.Walkabout.Busy, Is.False, "no table left open");
        }

        /// <summary>A new game does not write over the last one's only save.</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator ANewGameKeepsTheLastOne()
        {
            Bootstrap boot = null;
            yield return BootTests.Boot(b => boot = b);
            var name = boot.Walkabout.Game.Pc.Sheet.Name;
            foreach (var slot in Session.Manual) boot.Session.Remove(slot);
            boot.Walkabout.Game.SetFlag("test_last_game", true);
            boot.QuitToTitle();
            yield return null;
            Assert.That(boot.Session.OnlyInAuto(), Is.Not.Null, "the last game is in the auto slot alone");
            BootTests.Press(boot.Title.NewButton);
            var creation = boot.UI.Top as CreationScreen;
            Assert.That(creation, Is.Not.Null, "character creation, a slot being free");
            for (var i = 0; i < 3; i++) yield return null;
            creation.Show("face");
            Assert.That(boot.UI.Back(), Is.True);
            Assert.That(creation.IsOpen && creation.Page == "who", Is.True, "back is a page back");
            BootTests.Press(creation.Content.Q<Button>("origin-" + SecondFace.Core.Stats.Creation.Origins()[1].Id));
            creation.Content.Q<TextField>("name").value = "Another One";
            Assert.That(boot.UI.Back(), Is.True);
            Assert.That(boot.UI.Top, Is.InstanceOf<ConfirmScreen>(), "and from the first page a question");
            boot.UI.Top.Close();
            Assert.That(creation.Finish(), Is.True);
            var t0 = Now;
            while (Now - t0 < 420f && (!boot.Walkabout.Ready || !boot.Walkabout.Placed)) yield return null;
            Assert.That(boot.Walkabout.Ready, Is.True, "the new game set down");
            t0 = Now;
            while (Now - t0 < 60f && boot.Session.Read("auto")?.Meta.Label != "Another One") yield return null;
            Assert.That(boot.Session.Read("auto").Meta.Label, Is.EqualTo("Another One"), "the new game saves itself");
            var last = boot.Session.Read("slot1");
            Assert.That(last, Is.Not.Null, "the last game kept in a free slot");
            Assert.That(last.State.Pc.Sheet.Name, Is.EqualTo(name));
            Assert.That(last.State.Flag("test_last_game"), Is.Not.Null);
            // with every slot full it is asked first
            for (var i = 1; i < 3; i++) Assert.That(boot.Save(Session.Manual[i]), Is.Not.Null);
            boot.QuitToTitle();
            yield return null;
            Assert.That(boot.Session.OnlyInAuto(), Is.Not.Null);
            BootTests.Press(boot.Title.NewButton);
            Assert.That(boot.UI.Top, Is.InstanceOf<ConfirmScreen>(), "asked before the only save goes");
        }

        /// <summary>A game saved where nobody can stand any more is not a game lost.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator ASpotThatIsNoLongerGroundIsLeft()
        {
            Bootstrap boot = null;
            yield return BootTests.Boot(b => boot = b);
            var walk = boot.Walkabout;
            Assert.That(boot.Save("slot1"), Is.Not.Null);
            var f = boot.Session.Read("slot1");
            f.State.Spot.Y += 60f;   // (in the air over the town: no ground within reach, as inside a wall)
            boot.Session.Write("slot1", f.State, f.Meta);
            yield return Loaded(boot, "slot1");
            var at = walk.Walker.transform.position;
            Assert.That(Mathf.Abs(at.y - boot.Stage.Ground(at, at.y)), Is.LessThan(1.5f), "on the ground");
            for (var i = 0; i < 5; i++) yield return null;
            Assert.That(walk.Walker.GoTo(at + walk.Walker.transform.forward * 3f) || walk.Walker.GoTo(at - walk.Walker.transform.forward * 3f), Is.True, "and walks");
        }
    }
}
