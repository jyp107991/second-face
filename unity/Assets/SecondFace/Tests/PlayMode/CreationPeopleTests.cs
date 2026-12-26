using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Npc;
using SecondFace.Core.State;
using SecondFace.Core.Stats;
using SecondFace.Game.UI;
using SecondFace.Game.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SecondFace.Tests
{
    /// <summary>
    /// Character creation as the game has it, with the library's people (UiTests' pictures it on the retired bodies). For either sex and every
    /// people there is someone to be, the one shown is one of those offered, and stepping on comes round to the first; each is pictured once by
    /// the face (create_face_&lt;person&gt;; where a people has fewer than three, their other faces beside, _2 and _3), and every page once (create_page_&lt;page&gt;), a scar, a tattoo and dyed clothes on the figure.
    /// </summary>
    public class CreationPeopleTests
    {
        private UIService _ui;
        private RenderTexture _rt;

        [UnitySetUp]
        public IEnumerator Alone() => BootTests.Nothing();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_ui != null) Object.Destroy(_ui.gameObject);
            if (_rt != null) { _rt.Release(); Object.Destroy(_rt); }
            yield return null;
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator EveryPeopleHasSomeoneToBe()
        {
            UiTests.Content();
            var world = AssetDatabase.LoadAssetAtPath<WorldAssets>("Assets/SecondFace/World/WorldAssets.asset");
            Assert.That(world != null && world.Rocketbox != null, Is.True, "the library's people");
            PlayerCharacter made = null;
            _ui = UiTests.Offscreen(1600, 720, out _rt);
            _ui.SafeAreaOverride = new Rect(0.05f, 0.04f, 0.95f, 0.96f);
            var screen = _ui.Open(new CreationScreen(new CreationModel
            {
                BodyF = world.PlayerF, BodyM = world.PlayerM, Idle = world.Locomotion, Rocketbox = world.Rocketbox,
                Rng = new SecondFace.Core.Rng(3), Done = (pc, o) => made = pc,
            }));
            IEnumerator Frames(int n) { for (var i = 0; i < n; i++) yield return null; screen.DrawFigure(); yield return null; }
            yield return Frames(6);
            Assert.That(screen.Creation.Look.Rb, Is.Not.Null, "someone of the library's stands there");
            BootTests.Press(screen.Content.Q<Button>("origin-" + Creation.Origins()[0].Id));
            screen.Content.Q<TextField>("name").value = "Ash Corran";
            yield return Frames(3);
            UiTests.Save(_rt, "create_page_who");

            var seen = new HashSet<string>();
            var few = new List<string>();
            foreach (var body in new[] { "f", "m" })
            {
                screen.Show("body");
                if (screen.Creation.Look.Body != body) BootTests.Press(screen.Content.Q<Button>("body-" + body));
                foreach (var (people, _) in Bodies.Clusters)
                {
                    screen.Show("face");
                    BootTests.Press(screen.Content.Q<Button>("heritage-" + people));
                    var offered = PlayerPeople.Of(body == "m", people).Select(p => p.Id).Where(id => world.Rocketbox.Get(id) != null).ToList();
                    if (offered.Count < PlayerPeople.Enough) few.Add($"{body} {people}: {offered.Count}");
                    var first = screen.Creation.Look.Rb;
                    Assert.That(offered, Does.Contain(first), $"{body} {people}: one of those offered");
                    for (var n = 0; n < offered.Count; n++)
                    {
                        var who = screen.Creation.Look.Rb;
                        Assert.That(who, Is.EqualTo(offered[(offered.IndexOf(first) + n) % offered.Count]), $"{body} {people}: the next in turn");
                        Assert.That(screen.Figure, Is.Not.Null, who);
                        if (seen.Add(who))
                        {
                            yield return Frames(2);
                            Assert.That(UiTests.Save(screen.Figure.Texture, "create_face_" + who), Is.GreaterThan(0.15f), who + ": somebody is drawn");
                            // (the library holds one or two women of some peoples: another face is to be had of each, V79)
                            var last = screen.Creation.Look.Face;
                            for (var other = 2; other <= 3 && offered.Count < PlayerPeople.Enough; other++)
                            {
                                BootTests.Press(screen.Content.Q<Button>("another-face"));
                                Assert.That(screen.Creation.Look.Rb, Is.EqualTo(who), "the same person's");
                                Assert.That(RocketboxSculpt.Apart(who, screen.Creation.Look.Face, last), Is.GreaterThan(0.35), who + ": another face");
                                last = screen.Creation.Look.Face;
                                yield return Frames(2);
                                UiTests.Save(screen.Figure.Texture, $"create_face_{who}_{other}");
                            }
                        }
                        BootTests.Press(screen.Content.Q<Button>("person-next"));
                    }
                    Assert.That(screen.Creation.Look.Rb, Is.EqualTo(first), $"{body} {people}: round to the first");
                }
            }
            Debug.Log($"CreationPeopleTests: {seen.Count} people to choose from; with other faces of their own for want of {PlayerPeople.Enough}: {(few.Count == 0 ? "nowhere" : string.Join(", ", few))}");

            screen.Show("face");
            yield return Frames(2);
            UiTests.Save(_rt, "create_page_face");
            screen.Show("look");
            BootTests.Press(screen.Content.Query<Button>().ToList().First(b => b.name.StartsWith("scar-") && b.name != "scar-none"));
            BootTests.Press(screen.Content.Query<Button>().ToList().First(b => b.name.StartsWith("tattoo-") && b.name != "tattoo-none"));
            yield return Frames(2);
            UiTests.Save(_rt, "create_page_look");
            UiTests.Save(screen.Figure.Texture, "create_look_marked");
            screen.Show("body");
            foreach (var part in new[] { "top", "legs" })
                BootTests.Press(screen.Content.Query<Button>().ToList().Last(b => b.name.StartsWith($"dye-{part}-") && !b.ClassListContains("sf-creation__swatch--on")));
            yield return Frames(2);
            UiTests.Save(_rt, "create_page_body");
            foreach (var page in new[] { "attributes", "skills", "begin" })
            {
                screen.Show(page);
                yield return Frames(2);
                UiTests.Save(_rt, "create_page_" + page);
            }
            BootTests.Press(screen.Content.Q<Button>("begin"));
            yield return null;
            Assert.That(made, Is.Not.Null, "the player begins");
            Assert.That((string)made.Appearance["rb"], Is.EqualTo(screen.Creation.Look.Rb), "as who was chosen");
        }
    }
}
