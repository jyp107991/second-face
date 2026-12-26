using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Inventory;
using SecondFace.Core.Save;
using SecondFace.Core.World;
using SecondFace.Game;
using SecondFace.Game.Play;
using SecondFace.Game.UI;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SecondFace.Tests
{
    /// <summary>
    /// The tester's pass over the running game (docs/QA.md §2, the edge cases no other test covers): every page at every size of the
    /// words; the phone turned round and put away with a page up; the lowest grade of the look; conversations walked away from at once;
    /// a pack too full; the edge of the world.
    /// </summary>
    public class TesterTests : IPrebuildSetup
    {
        public void Setup() => new PlacesPlayTests().Setup();

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            Time.timeScale = 1f;
            if (UIService.Instance != null) UIService.Instance.SafeAreaOverride = null;
            if (QualityService.Instance != null) Object.Destroy(QualityService.Instance.gameObject);
            yield return BootTests.Clear();
        }

        private static float Now => Time.realtimeSinceStartup;
        private static IEnumerator Frames(int n) { for (var i = 0; i < n; i++) yield return null; }

        private static IEnumerable<(string Name, System.Func<UIScreen> Open)> Pages(Bootstrap boot) => new (string, System.Func<UIScreen>)[]
        {
            ("notebook", () => boot.OpenNotebook(null)), ("character", () => boot.OpenCharacter()), ("pack", () => boot.OpenPack()), ("map", () => boot.OpenMap()),
            ("pause", () => boot.OpenPause()), ("settings", () => boot.OpenSettings()), ("saves", () => boot.OpenSaves(true)), ("load", () => boot.OpenSaves(false)),
        };

        [UnityTest, Timeout(1800000)]
        public IEnumerator EveryPageAtEverySizeOfTheWords()
        {
            using var heard = new StoryErrors();
            Bootstrap boot = null;
            yield return BootTests.Boot(b => boot = b);
            Assert.That(boot.Save("slot1"), Is.Not.Null);
            var ui = boot.UI;
            foreach (var plain in new[] { false, true })
                foreach (var size in Settings.TextScales)
                {
                    if (plain && size < 1.3f) continue;   // (the high contrast at the largest only)
                    boot.Session.Change(s => { s.TextScale = size; s.HighContrast = plain; });
                    foreach (var (name, open) in Pages(boot))
                    {
                        var page = open();
                        Assert.That(page, Is.Not.Null, $"{name} opens");
                        yield return Frames(6);
                        PageChecks.Look($"live_{name}_{size:0.00}{(plain ? "_contrast" : "")}");
                        // (turned round in the hand, the camera's hole is on the other side; put away and taken out again)
                        ui.SafeAreaOverride = new Rect(0f, 0.04f, 0.94f, 0.96f);
                        yield return Frames(3);
                        ui.SafeAreaOverride = new Rect(0.06f, 0.04f, 0.94f, 0.96f);
                        yield return Frames(3);
                        boot.SendMessage("OnApplicationPause", true);
                        boot.SendMessage("OnApplicationPause", false);
                        yield return Frames(2);
                        Assert.That(page.IsOpen, Is.True, $"{name}: still up when the phone has been turned and put away");
                        ui.CloseAll();
                        yield return Frames(2);
                        Assert.That(page.IsOpen, Is.False, name);
                        Assert.That(Time.timeScale, Is.EqualTo(1f), $"after {name} the world goes on");
                    }
                    yield return Frames(4);
                    PageChecks.Look($"live_walk_{size:0.00}{(plain ? "_contrast" : "")}");
                }
            heard.None();
            PageChecks.Hold();
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator TheGameHoldsAtTheEdges()
        {
            using var heard = new StoryErrors();
            Bootstrap boot = null;
            yield return BootTests.Boot(b => boot = b);
            var walk = boot.Walkabout; var g = walk.Game;
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");

            // the least the look can be asked for, then all it can, while it is played
            var service = QualityService.Create(null);
            foreach (var grade in new[] { Grade.Low, Grade.High, Grade.Low })
            {
                service.Apply(new Settings { Graphics = grade.ToString().ToLowerInvariant() });
                Assert.That(service.Grade, Is.EqualTo(grade), "as chosen");
                yield return Frames(30);
            }

            // everyone about, walked away from as soon as they speak
            PartyTests.Quiet(walk); yield return null;
            var held = new List<string>(); var met = 0;
            foreach (var p in walk.People.StandingPeople.Where(p => p.Def?.Dialogue != null && !p.Inside && p.GetComponent<Interactable>() != null)
                         .OrderBy(p => (p.transform.position - walk.Walker.transform.position).sqrMagnitude).Take(14).ToList())
            {
                PartyTests.Quiet(walk); yield return null;
                if (p == null || !p.gameObject.activeInHierarchy || !walk.OpenConversation(p.GetComponent<Interactable>())) continue;
                met++;
                var talk = walk.Conversation;
                var t0 = Now; var backs = 0;
                while (talk.IsOpen && Now - t0 < 20f)
                {
                    boot.UI.Back(); backs++;
                    yield return Frames(4);
                }
                if (!talk.IsOpen) continue;
                // nothing said in this one lets go at once: whatever is offered last, until it does
                held.Add(p.Def.Id);
                while (talk.IsOpen && Now - t0 < 60f)
                {
                    var o = talk.View?.Options.LastOrDefault(x => !x.Locked);
                    if (o == null) talk.Finish(); else talk.Choose(o.Id);
                    yield return Frames(4);
                }
                Assert.That(talk.IsOpen, Is.False, $"{p.Def.Id}: a conversation that cannot be left");
            }
            Debug.Log($"TesterTests: walked away from {met}; {held.Count} do not let go at the first word: {string.Join(", ", held)}");
            Assert.That(met, Is.GreaterThan(5), "people to walk away from");
            Assert.That(Time.timeScale, Is.EqualTo(1f));

            // more in the pack than can be carried: a walk, never a stop, and no journey till something is put down
            PartyTests.Quiet(walk); yield return null;
            for (var i = 0; i < 400 && !Inv.Overloaded(g.Pc.Inventory, g.Pc.Sheet); i++) Inv.AddItem(g.Pc.Inventory, Inv.MakeItem("j_scrap", 20));
            Assert.That(Inv.Overloaded(g.Pc.Inventory, g.Pc.Sheet), Is.True);
            // (the weight is felt when the time next passes, within a second or so of free walking)
            // (what the last word of a talk brought, a stall or a table, is put away too: the time waits while it is up)
            void Free() { PartyTests.Quiet(walk); if (boot.UI.Top != null) boot.UI.CloseAll(); }
            var w0 = Now; while (!walk.Laden && Now - w0 < 30f) { Free(); yield return null; }
            Assert.That(walk.Laden, Is.True, $"too much to carry (busy {walk.Busy}, placed {walk.Placed}, a fight {walk.Combat != null && walk.Combat.Active}, a talk {walk.Conversation is { IsOpen: true }}, a page {boot.UI.Top})");
            var from = walk.Walker.transform.position;
            Assert.That(walk.Walker.GoTo(from + walk.Walker.transform.forward * 6f) || walk.Walker.GoTo(from - walk.Walker.transform.forward * 6f), Is.True, "somewhere to go");
            yield return new WaitForSecondsRealtime(3f);
            Assert.That(Vector3.Distance(from, walk.Walker.transform.position), Is.GreaterThan(1f), "laden, and walking");
            g.Pc.Inventory.Items.RemoveAll(i => i.Def == "j_scrap");
            w0 = Now; while (walk.Laden && Now - w0 < 30f) { Free(); yield return null; }
            Assert.That(walk.Laden, Is.False, "put down");

            // sent where there is no world: they stay on the ground, inside it
            foreach (var far in new[] { new Vector3(-9000f, 0f, 0f), new Vector3(90000f, 0f, 90000f), new Vector3(float.MaxValue / 4f, 0f, 0f) })
            {
                walk.Walker.GoTo(walk.Walker.transform.position + far);
                yield return Frames(20);
                var at = WorldOrigin.ToWorld(walk.Walker.transform.position);
                Assert.That(float.IsNaN(at.x) || float.IsNaN(at.y) || float.IsNaN(at.z), Is.False, "somewhere");
                Assert.That(at.x, Is.InRange(0f, WorldGrid.Width)); Assert.That(at.z, Is.InRange(0f, WorldGrid.Depth));
            }
            Assert.That(boot.Save("slot2"), Is.Not.Null, "and it can be saved");
            heard.None();
        }
    }
}
