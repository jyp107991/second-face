using System.Collections;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Save;
using SecondFace.Game.UI;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SecondFace.Tests
{
    /// <summary>The one-time tips' card (big enough for a thumb, clear of the conversation's page, gone at a tap) and the credits
    /// page opened from the settings, drawn at a phone's shape (`ui_tip`, `ui_tip_talk`, `ui_credits`).</summary>
    public class TipsPlayTests : IPrebuildSetup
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

        private static IEnumerator Frames(int n) { for (var i = 0; i < n; i++) yield return null; }

        [UnityTest, Timeout(1800000)]
        public IEnumerator ATipIsReadAndPutAway()
        {
            _ui = UiTests.Offscreen(1600, 720, out _rt);
            _ui.SafeAreaOverride = new Rect(0.05f, 0.04f, 0.95f, 0.96f);
            var card = new TipCard(_ui);
            var gone = 0;
            card.Gone += () => gone++;
            foreach (var t in Core.World.Tips.All)
            {
                card.Show(t.Id, false);
                yield return Frames(2);
                Assert.That(card.Root.worldBound.height, Is.InRange(60f, 200f), $"{t.Id}: on the card, in a few lines");
            }
            UiTests.Save(_rt, "ui_tip");
            card.Show("checks", true);
            yield return Frames(2);
            Assert.That(card.Root.worldBound.xMax, Is.LessThan(_ui.Root.worldBound.width * 0.54f), "clear of the conversation's page");
            UiTests.Save(_rt, "ui_tip_talk");
            Assert.That(_ui.CoversPanel(card.Root.worldBound.center), Is.True, "a tap on it is its own");
            Assert.That(_ui.CoversPanel(new Vector2(_ui.Root.worldBound.width * 0.5f, _ui.Root.worldBound.height * 0.6f)), Is.False, "and one beside it the world's");
            card.Hide();
            Assert.That(card.Showing, Is.Null); Assert.That(gone, Is.EqualTo(1));
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator TheCreditsOpenFromTheSettings()
        {
            _ui = UiTests.Offscreen(1600, 720, out _rt);
            var s = new Settings();
            var page = _ui.Open(new SettingsScreen(() => s, edit => edit(s)));
            yield return Frames(3);
            Assert.That(page.Root.Q<Button>("settings-credits"), Is.Not.Null);
            var credits = _ui.Open(new CreditsScreen());
            yield return Frames(3);
            Assert.That(credits.Page.Query<Label>(className: "sf-credits__who").ToList().Count, Is.EqualTo(Credits.All.Sum(x => x.Lines.Count)));
            Assert.That(UiTests.Save(_rt, "ui_credits"), Is.GreaterThan(0.95f));
            Assert.That(_ui.Back(), Is.True); Assert.That(_ui.Top, Is.SameAs(page));
        }
    }
}
