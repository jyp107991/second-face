using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Combat;
using SecondFace.Core.Content;
using SecondFace.Core.State;
using SecondFace.Core.Stats;
using SecondFace.Game;
using SecondFace.Game.Play;
using SecondFace.Game.UI;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SecondFace.Tests
{
    /// <summary>
    /// The implants under the player's hand, and what is out of view (COMBAT.md C8, B12). Drawn into a texture at a phone's two shapes, with
    /// the words at their usual size and at the largest: the Bionics button and its panel, each row with its cost, its Drift and the chance
    /// of an episode, big enough for a finger, inside the cutouts, clear of the actions, no words cut (`ui_combat_bionics_*`); the character
    /// page's Drift and what a piece does (`ui_you_chrome_*`); the surgeon's table saying the same (`ui_surgery_bionics_*`). In a fight at
    /// Shale: no button for a body with nothing in it; an overclock at one press; a bolt shown on the ground, then run; a foe who holds a
    /// shot out of the view marked at the edge, and a tap on the mark looking there.
    /// </summary>
    public class BionicsPlayTests : IPrebuildSetup
    {
        public void Setup() => new UiTests().Setup();

        private readonly CombatQolTests _qol = new();
        private UIService _ui;
        private RenderTexture _rt;
        private GameObject _away;

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            if (_away != null) Object.Destroy(_away);
            Down();
            yield return _qol.CleanUp();
        }

        private void Down()
        {
            if (_ui != null) Object.Destroy(_ui.gameObject);
            if (_rt != null) { _rt.Release(); Object.Destroy(_rt); }
            _ui = null; _rt = null;
        }

        private static IEnumerator Frames(int n) { for (var i = 0; i < n; i++) yield return null; }

        /// <summary>A phone's two shapes, the words as they come and at their largest (Core Settings.TextScales).</summary>
        private static readonly (int Width, int Text)[] Shapes = { (1600, 1), (1280, 1), (1280, 3) };

        private void Up(int width, int text)
        {
            Down();
            _ui = UiTests.Offscreen(width, 720, out _rt);
            _ui.SafeAreaOverride = new Rect(0.05f, 0.04f, 0.95f, 0.96f);
            _ui.Present(text, false);
        }

        private static string Said(VisualElement e) => string.Join("\n", e.Query<Label>().ToList().Select(l => l.text));

        /// <summary>The words in here that do not fit where they stand.</summary>
        private static List<string> Cut(VisualElement e) => e.Query<Label>().ToList().Where(l =>
        {
            if (string.IsNullOrWhiteSpace(l.text) || l.contentRect.width < 1f) return false;
            var wraps = l.resolvedStyle.whiteSpace == WhiteSpace.Normal;
            var need = l.MeasureTextSize(l.text, wraps ? l.contentRect.width : 0f, wraps ? VisualElement.MeasureMode.Exactly : VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined);
            return need.x > l.contentRect.width + 2f || need.y > l.contentRect.height + 3f;
        }).Select(l => l.text).ToList();

        private static BionicCard Row(string id, double episode, string reason = null)
        {
            var v = Bionics.Of(id);
            return BionicView.Card(new BionicPlan { Def = v, Ok = reason == null, Reason = reason, Ap = v.Ap, Drift = v.Drift, Episode = episode }, Strings.Get);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator ThePanelSaysWhatEachCostsAndRisksAndFitsAPhone()
        {
            UiTests.Content();
            foreach (var (width, text) in Shapes)
            {
                var shape = $"{width}_{text}";
                Up(width, text);
                var hud = new CombatHud(_ui);
                _ui.Hud.Add(hud.Root);
                yield return Frames(3);
                hud.Status("AP 8/10", "Ash Corran's turn");
                hud.Pips(8, 10, 0);
                hud.Mine(true);

                // nothing in them: no button
                hud.Bionics(new List<BionicCard>(), true);
                Assert.That(hud.BionicsShown, Is.False);
                Assert.That(hud.DriftLine, Is.Null);

                // every verb there is, one risky, one that cannot be used now
                var cards = Bionics.All.Where(v => v.Active).Select(v => Row(v.Id, v.Id == "overclock" ? 0.12 : 0, v.Id == "link" ? "Nothing to link" : null)).ToList();
                hud.Bionics(cards, true);
                hud.Drift(Strings.Get("combat.drift.risk", 78, 10), 78);
                hud.OpenBionics(true);
                yield return Frames(4);
                UiTests.Save(_rt, "ui_combat_bionics_" + shape);
                Assert.That(hud.BionicsShown && hud.BionicsOpen, Is.True);
                Assert.That(hud.DriftLine, Does.Contain("78").And.Contain("10%"));
                var button = hud.ActionButton("bionics");
                Assert.That(button.worldBound.width, Is.GreaterThanOrEqualTo(79f), shape); Assert.That(button.worldBound.height, Is.GreaterThanOrEqualTo(79f), shape + ": a main target");
                var box = hud.Root.Q<VisualElement>("combat-bionics-panel");
                var panel = box.worldBound; var all = hud.Root.worldBound;
                Assert.That(panel.xMin, Is.GreaterThanOrEqualTo(all.xMin + _ui.Insets.x - 0.5f), shape + ": inside the cutout");
                Assert.That(panel.yMin, Is.GreaterThanOrEqualTo(all.yMin + _ui.Insets.y + 200f - 0.5f), shape + ": under the turn order");
                foreach (var other in new[] { "end_turn", "throw", "overwatch", "bionics" }) Assert.That(panel.Overlaps(hud.ActionButton(other).worldBound), Is.False, $"{shape}: clear of {other}");
                Assert.That(button.worldBound.Overlaps(hud.ActionButton("stance").worldBound), Is.False, shape);
                Assert.That(Cut(box), Is.Empty, shape + ": every word in its row");
                foreach (var c in cards)
                {
                    var row = hud.BionicButton(c.Id);
                    Assert.That(row, Is.Not.Null, c.Id);
                    Assert.That(row.worldBound.height, Is.GreaterThanOrEqualTo(79f), $"{shape} {c.Id}: a finger's height");
                    Assert.That(row.enabledSelf, Is.EqualTo(c.Ok), c.Id);
                    var says = hud.BionicText(c.Id);
                    Assert.That(says, Does.Contain($"{c.Plan.Ap} AP").And.Contain($"Drift +{c.Plan.Drift}"), c.Id + ": its price");
                    Assert.That(says, Does.Contain(c.Does), c.Id + ": what it does");
                }
                Assert.That(hud.BionicText("overclock"), Does.Contain("12%"), "the chance before it is pressed");
                Assert.That(hud.BionicText("dash"), Does.Contain(Strings.Get("bionic.risk.none")), "said when there is none, too");
                Assert.That(hud.BionicText("link"), Does.Contain(Strings.Get("combat.why.nothing_to_link")), "why not");

                string pressed = null;
                hud.BionicPressed += id => pressed = id;
                BootTests.Press(hud.BionicButton("dash"));
                Assert.That(pressed, Is.EqualTo("dash"));
                // the other side's turn closes it
                hud.Bionics(new List<BionicCard>(), false);
                Assert.That(hud.BionicsOpen, Is.False);
            }
            PageChecks.Hold();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheCharacterPageSaysWhatIsInThemAndWhatTheirDriftRisks()
        {
            UiTests.Content();
            foreach (var (width, text) in Shapes)
            {
                var shape = $"{width}_{text}";
                var s = Sheet.Empty("You");
                Chrome.Install(s, "ch_neural_reflex", 1, 100, 5, 0.99);
                s.Drift = 80;
                Up(width, text);
                var page = _ui.Open(new CharacterScreen(new List<CharacterPage> { new() { Id = "you", Name = "You", Sheet = s, Chooses = true } }));
                yield return Frames(3);
                page.Show("self");
                yield return Frames(2);
                var percent = BionicView.Percent(Bionics.Risk(s)) + "%";
                Assert.That(Said(page.List), Does.Contain("Drift 80").And.Contain(percent), "on the page's list");
                Assert.That(Said(page.Detail), Does.Contain("Drift 80").And.Contain(percent), "and in their condition");
                Assert.That(Cut(page.List), Is.Empty, shape);
                page.Select("chrome.ch_neural_reflex");
                yield return Frames(2);
                UiTests.Save(_rt, "ui_you_chrome_" + shape);
                Assert.That(Said(page.Detail), Does.Contain(BionicView.Does(Bionics.Of("overclock"), Strings.Get)).And.Contain("Drift +6"));
                Assert.That(Cut(page.Detail), Is.Empty, shape);
                page.Select("drift");
                yield return Frames(2);
                UiTests.Save(_rt, "ui_you_drift_" + shape);
                Assert.That(Said(page.Detail), Does.Contain(Strings.Get("drift.episode")));
                Assert.That(Cut(page.Detail), Is.Empty, shape);
            }
            PageChecks.Hold();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheSurgeonsTableSaysWhatEachPieceDoesAndWhereDriftWouldSettle()
        {
            UiTests.Content();
            var def = Registry.Npcs.Values.Where(n => n.Surgeon?.Stock != null && n.Surgeon.Stock.Any(i => Registry.Chrome[i].Abilities?.Count > 0)).OrderBy(n => n.Id).First();
            foreach (var (width, text) in Shapes)
            {
                var shape = $"{width}_{text}";
                var g = States.NewGame("shale", 0, 0);
                g.Pc.Inventory.Tolls = 9000;
                Up(width, text);
                var page = _ui.Open(new SurgeryScreen(new SurgeryModel { Game = g, SurgeonId = def.Id, Def = def, Name = def.Name, Rng = new Core.Rng(1), Now = () => g.Minutes }));
                yield return Frames(4);
                UiTests.Save(_rt, "ui_surgery_bionics_" + shape);
                var offers = page.Offers;
                Assert.That(offers, Is.Not.Empty, "(the precondition)");
                for (var i = 0; i < offers.Count; i++)
                {
                    var card = page.Root.Q<VisualElement>("offer-" + i);
                    foreach (var (name, _, does) in BionicView.OfPiece(offers[i].Def, Strings.Get, g.Pc.Sheet)) Assert.That(Said(card), Does.Contain(name).And.Contain(does), offers[i].Def.Id);
                    Assert.That(Said(card), Does.Contain(Strings.Get("surgery.drift_settles", Chrome.DriftBaselineWith(g.Pc.Sheet, offers[i].Def, Grit(g)), 0)), offers[i].Def.Id);
                    Assert.That(Cut(card), Is.Empty, $"{shape} {offers[i].Def.Id}");
                }
                foreach (var b in page.FitButtons) Assert.That(b.worldBound.height, Is.GreaterThanOrEqualTo(79f), shape + ": a main action");
            }
            PageChecks.Hold();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator ARingOfManyVerbsHasNoButtonOnAnother()
        {
            UiTests.Content();
            var ids = new[] { "attack", "aim_head", "aim_legs", "aim_body", "burst", "suppress", "read", "link", "break", "charge", "shove", "grab", "parley", "demand" };
            foreach (var (width, text) in Shapes)
            {
                Up(width, text);
                var verbs = ids.Select(i => Bionics.Of(i) != null ? new RadialVerb(i, true, "62% · 3 AP\nDrift +5") : new RadialVerb(i, true, "4 AP")).ToList();
                var radial = _ui.Open(new RadialMenu(new Vector2(width / 2f, 300f), "Rust Dog", verbs, _ => { }));
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Frames(3);
                UiTests.Save(_rt, $"ui_radial_many_{width}_{text}");
                var all = _ui.Root.worldBound; var ins = _ui.Insets;
                for (var i = 0; i < ids.Length; i++)
                {
                    var b = radial.VerbButton(ids[i]).worldBound;
                    Assert.That(b.height, Is.GreaterThanOrEqualTo(79f), ids[i]);
                    Assert.That(b.xMin >= all.xMin + ins.x - 0.5f && b.xMax <= all.xMax - ins.z + 0.5f && b.yMin >= all.yMin + ins.y - 0.5f && b.yMax <= all.yMax - ins.w + 0.5f, Is.True, $"{ids[i]} inside the safe area ({b})");
                    for (var j = 0; j < i; j++) Assert.That(Vector2.Distance(b.center, radial.VerbButton(ids[j]).worldBound.center), Is.GreaterThanOrEqualTo(RadialMenu.Button), $"{ids[i]} on {ids[j]}");
                }
                radial.Close();
                yield return Frames(2);
            }
            PageChecks.Hold();
        }

        private static int Grit(GameState g) => Sheet.Attr(g.Pc.Sheet, "grit");

        [UnityTest, Timeout(1200000)]
        public IEnumerator AnOverclockAndABoltAreUsedAndPaidFor()
        {
            Bootstrap boot = null;
            yield return CombatQolTests.BootAt(x => boot = x);
            var walk = boot.Walkabout;
            Townsperson them = null;
            yield return _qol.FightNearest(walk, x => them = x);
            yield return CombatQolTests.MyTurnOf(walk);
            var c = walk.Combat; var b = c.Battle; var me = c.Acting; var s = me.C.Sheet;
            Assert.That(c.Hud.BionicsShown, Is.False, "nothing in them, no button");

            Chrome.Install(s, "ch_neural_reflex", 1, 100, 5, 0.99);
            Chrome.Install(s, "ch_legs_spring", 1, 100, 5, 0.99);
            s.Drift = 20;
            me.C.Ap = CombatRules.MaxAp(me.C);
            c.CancelPreview();
            c.OnAction("bionics");   // (the first press has the HUD take the new pieces in; the button is there from then)
            yield return Frames(2);
            if (!c.Hud.BionicsOpen) { BootTests.Press(c.Hud.ActionButton("bionics")); yield return Frames(2); }
            Assert.That(c.Hud.BionicsShown && c.Hud.BionicsOpen, Is.True, "the panel opens");
            Assert.That(c.Hud.DriftLine, Does.Contain("20"));

            // ---- one press: more AP now, the Drift taken ----
            var ap = me.C.Ap;
            BootTests.Press(c.Hud.BionicButton("overclock"));
            yield return Settled(c, me);
            Assert.That(c.LastBionic?.Done, Is.True, "used");
            Assert.That(me.C.Ap, Is.EqualTo(ap + Wired.OverclockAp));
            Assert.That(s.Drift, Is.EqualTo(26).Within(0.01));
            Assert.That(b.PlanBionic(me, "overclock").Ok, Is.False, "once a turn");
            Assert.That(BionicFx.Shown, Is.GreaterThan(0), "and it is seen");

            // ---- a bolt: shown on the ground, then run ----
            c.OnBionic("dash");
            Assert.That(c.BionicArmed, Is.EqualTo("dash"));
            var to = Somewhere(b, me, c);
            c.TapGround(to);
            yield return Frames(2);
            Assert.That(c.DashPreview?.Ok, Is.True, c.DashPreview?.Reason);
            Assert.That(c.Overlay.PathShown, Is.True, "its way on the ground");
            Assert.That(c.Hud.PointShown, Is.True, "its card");
            Assert.That(c.Hud.PointHeadline, Does.Contain(Strings.Get("bionic.dash")));
            ap = me.C.Ap;
            c.TapGround(to);
            yield return Settled(c, me);
            Assert.That(c.LastBionic.Plan.Def.Id, Is.EqualTo("dash"));
            var at = c.BodyOf(me).position; at.y = to.y;
            Assert.That(Vector3.Distance(at, to), Is.LessThan(1.2f), "run there");
            Assert.That(ap - me.C.Ap, Is.EqualTo(2), "for its AP alone");
            Assert.That(s.Drift, Is.EqualTo(30).Within(0.01));
            Assert.That(c.UndoReady, Is.False, "not taken back");
            Assert.That(c.BionicArmed, Is.Null);
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator AHeldShotOutOfViewIsMarkedAtTheEdgeAndATapLooksThere()
        {
            Bootstrap boot = null;
            yield return CombatQolTests.BootAt(x => boot = x);
            var walk = boot.Walkabout;
            Townsperson them = null;
            yield return _qol.FightNearest(walk, x => them = x);
            yield return CombatQolTests.MyTurnOf(walk);
            var c = walk.Combat; var b = c.Battle;
            var foe = b.Units.First(u => u.Hostile && u.InFight);
            foe.C.Ap = CombatRules.MaxAp(foe.C);
            Assert.That(b.Overwatch(foe), Is.True, "they hold a shot");
            c.Redraw();
            var body = c.BodyOf(foe);
            var cam = walk.Stage.Camera;
            bool InView() { var v = cam.WorldToViewportPoint(body.position + Vector3.up * 1.9f); return v.z > 0f && v.x >= 0f && v.x <= 1f && v.y >= 0f && v.y <= 1f; }

            // the camera taken well away from them
            _away = new GameObject("away");
            _away.transform.position = body.position + new Vector3(60f, 0f, 0f);
            c.CameraDirector.Look(_away.transform);
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 8f && InView()) yield return null;
            Assert.That(InView(), Is.False, "the precondition: the foe is out of the view");
            yield return Frames(3);
            var id = c.EdgeMarksShown.Select(m => m.Id).ToList();
            Assert.That(id, Is.Not.Empty, "marked at the edge");
            var mark = id.Select(i => c.Hud.EdgeOf(i)).First(m => m != null && m.ClassListContains("sf-combat__edge--watching"));
            yield return Frames(2);
            var r = mark.worldBound; var all = c.Hud.Root.worldBound; var ins = boot.UI.Insets;
            Assert.That(r.width, Is.GreaterThanOrEqualTo(48f), "a finger's");
            Assert.That(r.xMin >= all.xMin + ins.x - 0.5f && r.xMax <= all.xMax - ins.z + 0.5f && r.yMin >= all.yMin + ins.y - 0.5f && r.yMax <= all.yMax - ins.w + 0.5f, Is.True, $"in the safe area ({r} of {all})");
            foreach (var a in new[] { "end_turn", "throw", "stance", "overwatch" }) Assert.That(r.Overlaps(c.Hud.ActionButton(a).worldBound), Is.False, "not over " + a);

            BootTests.Press(mark);
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 8f && !InView()) yield return null;
            Assert.That(InView(), Is.True, "the camera looks there");
            yield return Frames(3);
            Assert.That(c.EdgeMarksShown.Any(m => c.Hud.EdgeOf(m.Id) is { } e && e.ClassListContains("sf-combat__edge--watching")), Is.False, "and the mark goes");
        }

        /// <summary>Until what was asked for is played out and the turn waits for a choice again.</summary>
        private static IEnumerator Settled(Combat c, BattleUnit me, float limit = 30f)
        {
            var t0 = Time.realtimeSinceStartup;
            yield return null;
            while (Time.realtimeSinceStartup - t0 < limit && c.Active && !(c.PlayersTurn && c.Acting == me) && c.Battle.Current == me) yield return null;
        }

        /// <summary>A place 5 m or so off that a bolt can reach, on the ground.</summary>
        private static Vector3 Somewhere(Battle b, BattleUnit me, Combat c)
        {
            var y = c.BodyOf(me).position.y;
            for (var r = 5.0; r >= 2.0; r -= 1.0)
                for (var k = 0; k < 16; k++)
                {
                    var u = WorldOrigin.ToUnity(me.PX + r * System.Math.Cos(k * System.Math.PI / 8), y, me.PZ + r * System.Math.Sin(k * System.Math.PI / 8));
                    if (NavMesh.SamplePosition(u, out var hit, 1.5f, NavMesh.AllAreas) && b.PlanDash(me, WorldOrigin.WorldX(hit.position.x), WorldOrigin.WorldZ(hit.position.z)).Ok) return hit.position;
                }
            Assert.Fail("somewhere to bolt to (the precondition)");
            return default;
        }
    }
}
