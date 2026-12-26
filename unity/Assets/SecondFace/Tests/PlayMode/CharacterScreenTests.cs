using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Npc;
using SecondFace.Core.State;
using SecondFace.Core.Stats;
using SecondFace.Game.UI;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SecondFace.Tests
{
    /// <summary>
    /// The character's pages (P12), drawn into a texture at a phone's shape: they open where there is something to choose; a
    /// point goes into a skill and comes back; a perk is taken, put back and kept on closing; one out of reach says what it
    /// asks for; a companion's page is read, not chosen on (`ui_you_perks`, `ui_you_skills`, `ui_you_self`). The portrait in
    /// the party strip carries the mark while there is something to choose, and a tap on it is told.
    /// </summary>
    public class CharacterScreenTests : IPrebuildSetup
    {
        public void Setup() => new UiTests().Setup();

        private UIService _ui;
        private RenderTexture _rt;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_ui != null) Object.Destroy(_ui.gameObject);
            if (_rt != null) { _rt.Release(); Object.Destroy(_rt); }
            yield return null;
        }

        private static void Tap(VisualElement e)
        {
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = e;
            e.SendEvent(submit);
        }

        private static IEnumerator Frames(int n) { for (var i = 0; i < n; i++) yield return null; }

        [UnityTest, Timeout(1800000)]
        public IEnumerator PointsAndPerksAreChosenAndKeptOnClosing()
        {
            UiTests.Content();
            var g = States.NewGame("shale", 0, 0);
            var s = g.Pc.Sheet;
            Sheet.AddXp(s, Rules.XpForLevel(4));
            var friend = Registry.Npcs.Values.Where(n => n.Grows != null).OrderBy(n => n.Id).First();
            Party.Joined(g, friend.Id);
            _ui = UiTests.Offscreen(1600, 720, out _rt);
            _ui.SafeAreaOverride = new Rect(0.05f, 0.04f, 0.95f, 0.96f);
            var kept = 0;
            var people = new List<CharacterPage>
            {
                new() { Id = "you", Name = "You", Sheet = s, Chooses = true },
                new() { Id = friend.Id, Name = friend.Name, Sheet = Party.Save(g, friend.Id).Sheet },
            };
            var page = _ui.Open(new CharacterScreen(people, 0, () => kept++));
            yield return Frames(4);
            Assert.That(page.Section, Is.EqualTo("perks"), "it opens where there is something to choose");
            Assert.That(page.List.worldBound.xMin, Is.GreaterThanOrEqualTo(_ui.Insets.x), "the page clears the cutout");
            page.Select("toughness");
            yield return Frames(2);
            Assert.That(UiTests.Save(_rt, "ui_you_perks"), Is.GreaterThan(0.95f));
            var take = page.Detail.Q<Button>("you-choose");
            Assert.That(take, Is.Not.Null, "a perk within reach can be taken");
            Assert.That(take.worldBound.height, Is.GreaterThanOrEqualTo(60f), "and the button is big enough for a thumb");
            Tap(take);
            yield return Frames(2);
            Assert.That(page.Draft.Now.PerkRank("toughness"), Is.EqualTo(1)); Assert.That(s.PerkRank("toughness"), Is.EqualTo(0));
            Tap(page.Detail.Q<Button>("you-leave"));
            yield return Frames(2);
            Assert.That(page.Draft.Now.PerkRank("toughness"), Is.EqualTo(0), "and put back");
            page.Select("gunslinger");
            yield return Frames(2);
            Assert.That(page.Detail.Q<Button>("you-choose"), Is.Null, "one out of reach cannot be taken");
            Assert.That(page.Detail.Query(className: "sf-notebook__item").ToList().Count, Is.EqualTo(2), "and says what it asks for");
            page.Select("toughness");
            yield return Frames(2);
            Tap(page.Detail.Q<Button>("you-choose"));

            page.Show("skills", "firearms");
            yield return Frames(3);
            var points = page.Draft.Now.UnspentSkill;
            var was = Sheet.Skill(s, "firearms");
            Assert.That(page.Detail.Q<Button>("you-lower").enabledSelf, Is.False, "nothing to take back yet");
            Tap(page.Detail.Q<Button>("you-raise5"));
            yield return Frames(2);
            Tap(page.Detail.Q<Button>("you-raise"));
            yield return Frames(2);
            Tap(page.Detail.Q<Button>("you-lower"));
            yield return Frames(2);
            Assert.That(page.Draft.Now.UnspentSkill, Is.EqualTo(points - 5)); Assert.That(page.Selected, Is.EqualTo("firearms"), "the same skill stays open");
            Assert.That(UiTests.Save(_rt, "ui_you_skills"), Is.GreaterThan(0.95f));

            page.Turn(1);
            page.Show("self");
            yield return Frames(3);
            UiTests.Save(_rt, "ui_you_self");
            page.Show("skills", "melee");
            yield return Frames(2);
            Assert.That(page.Detail.Q<Button>("you-raise"), Is.Null, "a companion chooses for themselves");

            Assert.That(kept, Is.EqualTo(0));
            page.Close();
            yield return Frames(2);
            Assert.That(kept, Is.EqualTo(1));
            Assert.That(s.PerkRank("toughness"), Is.EqualTo(1)); Assert.That(Sheet.Skill(s, "firearms"), Is.EqualTo(was + 5)); Assert.That(s.UnspentSkill, Is.EqualTo(points - 5));
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator ThePortraitCarriesTheMarkAndItsTapIsTold()
        {
            _ui = UiTests.Offscreen(1600, 720, out _rt);
            var hud = new Hud(_ui);
            hud.Show(new HudState { Place = "Shale", Party = { new HudMember { Name = "You", Hp = 5, MaxHp = 10, Leader = true, Mark = true }, new HudMember { Name = "A", Hp = 5, MaxHp = 10 } } });
            yield return Frames(3);
            Assert.That(hud.Marked(0), Is.True); Assert.That(hud.Marked(1), Is.False);
            var told = -1;
            hud.MemberTapped += who => told = who;
            var plate = _ui.Hud.Q("member-1");
            Assert.That(plate, Is.Not.Null); Assert.That(plate.worldBound.width, Is.GreaterThanOrEqualTo(60f));
            var at = plate.worldBound.center;
            using (var down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = at, button = 0 })) { down.target = plate; plate.SendEvent(down); }
            using (var up = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = at, button = 0 })) { up.target = plate; plate.SendEvent(up); }
            yield return Frames(2);
            Assert.That(told, Is.EqualTo(1));
        }
    }
}
