using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Dialogue;
using SecondFace.Core.Inventory;
using SecondFace.Core.Npc;
using SecondFace.Core.Save;
using SecondFace.Core.Stats;
using SecondFace.Core.World;
using SecondFace.Game;
using SecondFace.Game.People;
using SecondFace.Game.Play;
using SecondFace.Game.UI;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SecondFace.Tests
{
    /// <summary>
    /// The closing pages as the phone shows them (Game <see cref="ClosingPages"/>): the last picture is held and the words
    /// kept back while the next is made; its people stand on the ground, apart, in the part of the screen the page leaves
    /// free, seen from the overhead camera's own range, at the page's hour and in its weather; skipping goes to the last
    /// page at once; the credits follow and the title comes back; "Continue" then goes back to the save the story made before
    /// its point of no return, and the finished game still loads with the player where the story left them; a game closed on a
    /// page goes on with the next; the photograph is taken and laid by; an old print is read from the pack beside
    /// its picture; every face the player can choose is drawn older in its own textures. Captures: `closing_1`.. (the page and its picture, as
    /// on a 20:9 phone), `closing_place_*` (a page of each built place), `closing_photo`, `old_print` (and `old_print_picture`),
    /// `aged_*` (each head as it is, nineteen and forty-one years on).
    /// </summary>
    public class EpilogueTests : IPrebuildSetup
    {
        /// <summary>The places it goes to stand as the app has them.</summary>
        public void Setup() => new PlacesPlayTests().Setup();

        private static string SavesDir => Path.Combine(Application.temporaryCachePath, "epilogue-saves");
        private readonly List<string> _trees = new();
        private RenderTexture _rt;

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            foreach (var id in _trees) Registry.Dialogues.Remove(id);
            _trees.Clear();
            yield return BootTests.Clear();
            if (_rt != null) { _rt.Release(); Object.Destroy(_rt); _rt = null; }
        }

        private static IEnumerator Boot(System.Action<Bootstrap> done)
        {
            if (Object.FindAnyObjectByType<Bootstrap>() != null) yield return BootTests.Clear();
            if (Directory.Exists(SavesDir)) Directory.Delete(SavesDir, true);
            Bootstrap.MakeSession = () => new Session(new DirectoryBackend(SavesDir));
            Walkabout.StartAt = "shale";
            Bootstrap boot = null; yield return BootTests.Open(b => boot = b);
            yield return Until(() => boot.Title != null, 120f);
            Assert.That(boot.Title, Is.Not.Null, "the title");
            for (var i = 0; i < 2; i++) yield return null;
            BootTests.Press(boot.Title.NewButton);
            var creation = boot.UI.Top as CreationScreen;
            Assert.That(creation, Is.Not.Null, "character creation");
            for (var i = 0; i < 3; i++) yield return null;
            BootTests.Press(creation.Content.Q<Button>("origin-" + Creation.Origins()[0].Id));
            creation.Content.Q<TextField>("name").value = "Ash Corran";
            Assert.That(creation.Finish(), Is.True);
            yield return Down(boot);
            for (var i = 0; i < 3; i++) { if (Talking(boot.Walkabout)) boot.Walkabout.Conversation.Close(); yield return null; }
            done(boot);
        }

        private static IEnumerator Down(Bootstrap boot)
        {
            yield return null;
            yield return Until(() => boot.Walkabout != null && boot.Walkabout.Placed && (boot.Walkabout.Ready || boot.Walkabout.Telling), 300f);
            Assert.That(boot.Walkabout.Placed, Is.True, $"set down ({boot.Walkabout.Line()})");
        }

        private static IEnumerator Until(System.Func<bool> so, float seconds)
        {
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < seconds && !so()) yield return null;
        }

        private static bool Talking(Walkabout w) => w.Conversation is { IsOpen: true };
        private static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        /// <summary>A page of one line whose entry raises an event, put among the content for the test.</summary>
        private string Tree(string id, string evt, JToken data)
        {
            Registry.Dialogues[id] = new DialogueDef
            {
                Id = id, Start = new List<StartDef> { new() { Node = "n" } },
                Nodes = new Dictionary<string, NodeDef>
                {
                    ["n"] = new()
                    {
                        Speaker = "narrator", Text = "A line to stand beside the picture.",
                        Effects = new JArray(new JObject { ["event"] = evt, ["data"] = data }),
                        Options = new List<OptionDef> { new() { Id = id + ".go", Text = "(Next.)", Exit = true } },
                    },
                },
            };
            _trees.Add(id);
            return id;
        }

        /// <summary>The screen as a 20:9 phone has it: the camera's picture with the interface over it.</summary>
        private IEnumerator Capture(Bootstrap boot, string name)
        {
            const int width = 1600, height = 720;
            var cam = boot.Stage.Camera;
            if (_rt == null) { _rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32); _rt.Create(); }
            var panel = boot.UI.Panel;
            var (target, clear) = (panel.targetTexture, panel.clearColor);
            panel.targetTexture = _rt; panel.clearColor = false;
            for (var i = 0; i < 4; i++)
            {
                // (the interface draws over it later in the frame)
                var scene = CameraPicture.Take(cam, width, height);
                if (scene != null) { Graphics.Blit(scene, _rt); scene.Release(); Object.Destroy(scene); }
                yield return null;
            }
            UiTests.Save(_rt, name);
            panel.targetTexture = target; panel.clearColor = clear;
            yield return null;
        }

        /// <summary>The picture that is up: whoever is to be in it stands in it as people stand, where the screen shows them.</summary>
        private static void Check(Bootstrap boot, string what)
        {
            var w = boot.Walkabout; var c = w.Closing; var o = c.Order; var cam = boot.Stage.Camera;
            Assert.That(c.Still.Dark, Is.EqualTo(0f).Within(0.01f), what + ": up");
            Assert.That(c.Still.Holding, Is.False, what + ": the last picture has gone");
            Assert.That(c.Bodies.Count, Is.EqualTo(c.Wanted), what + ": everyone the page wants");
            Assert.That(w.Walker.gameObject.activeInHierarchy, Is.False, what + ": the walker is laid by");
            Assert.That(boot.Tip?.Showing, Is.Null, what + ": no tip over it");
            Assert.That(boot.Stage.Clock.Hour, Is.EqualTo(Epilogue.Hour(o.Light).Value).Within(0.05), what + ": the hour");
            Assert.That(boot.Stage.Sky.Force, Is.EqualTo(Epilogue.Weather(o.Weather)), what + ": the weather");
            Assert.That(cam.fieldOfView, Is.EqualTo(28f).Within(0.1f), what);
            var pitch = Mathf.Asin(-(c.Spot + Vector3.up - cam.transform.position).normalized.y) * Mathf.Rad2Deg;
            Assert.That(pitch, Is.InRange(35f, 62f), what + ": seen from overhead");
            for (var i = 0; i < c.Bodies.Count; i++)
            {
                var (id, body) = c.Bodies[i];
                var p = body.transform.position;
                Assert.That(NavMesh.SamplePosition(p, out var hit, 1.5f, NavMesh.AllAreas), Is.True, $"{what}: {id} is on ground people walk on");
                var plan = false;
                if (Flat(hit.position, p) >= PlaceNav.AgentRadius)
                {
                    // (what the things about them say of the place now: whether they were not there to be asked, or left too narrow a strip)
                    var about = LooseThings.About(p, 3f);
                    Debug.Log($"EpilogueTests: {what}: {id} at {p} is {Flat(hit.position, p) * 100f:0} cm off the ground walked on; {about.Count} boxes within 3 m, {(LooseThings.In(about, p) ? "in one of them" : LooseThings.In(about, p, 0.15f) ? "within 15 cm of one" : "clear of them all by 15 cm")}");
                    // (set out by the plan, there was no ground to ask, on a machine this slow: they stand clear of everything, and that is all there is to see)
                    if (c.Planned) { Assert.That(about.Count, Is.GreaterThan(0), $"{what}: what stands about {id} is known"); Assert.That(LooseThings.In(about, p, 0.1f), Is.False, $"{what}: {id} stands clear"); plan = true; }
                }
                // (the walked ground ends a person's own half-width from every wall: within it they still stand clear of the wall)
                if (!plan) Assert.That(Flat(hit.position, p), Is.LessThan(PlaceNav.AgentRadius), $"{what}: {id} is on ground people walk on");
                Assert.That(Mathf.Abs(hit.position.y - p.y), Is.LessThan(0.3f), $"{what}: {id} stands on it");
                Assert.That(PlaceDressing.Underfoot(p), Is.False, $"{what}: {id} stands in nothing low");
                var head = cam.WorldToViewportPoint(ConversationCamera.Head(body.transform)); var feet = cam.WorldToViewportPoint(p);
                Assert.That(head.z, Is.GreaterThan(0f), $"{what}: {id}");
                Assert.That(head.x, Is.InRange(0.01f, 0.56f), $"{what}: {id} is left of the page");
                Assert.That(feet.y, Is.GreaterThan(0.01f), $"{what}: {id}'s feet are in the picture"); Assert.That(head.y, Is.LessThan(0.99f), $"{what}: {id}'s head is in the picture");
                for (var j = 0; j < i; j++) Assert.That(Flat(c.Bodies[j].Body.transform.position, p), Is.GreaterThan(Epilogue.Apart - 0.05f), $"{what}: {id} and {c.Bodies[j].Id} stand off each other");
                Assert.That(body.GetComponentInChildren<Interactable>(), Is.Null, $"{what}: {id} is not to be tapped");
            }
        }

        private static IEnumerator Up(Bootstrap boot, string what)
        {
            var c = boot.Walkabout.Closing;
            yield return Until(() => !c.Making && c.Still != null && !c.Still.Holding && c.Still.Dark <= 0f, ClosingPages.Bound + 8f);
            Assert.That(c.Making, Is.False, what + ": a picture is never waited for for ever");
            Assert.That(boot.Walkabout.Conversation.Held, Is.False, what + ": its words are there to be read");
            Debug.Log($"EpilogueTests: {what} {c.Order.Slide}/{c.Order.Variant} at {c.Order.Place}/{c.Order.Spot} took {c.Took:0.0} s, {c.Bodies.Count} of {c.Wanted} people");
            // (a machine too slow for the walked ground sets its people out by the map's plan, and never moves them once they are seen: where they stand is
            // judged on the ground itself, so it is waited for here)
            var nav = boot.Walkabout.Nav; if (nav == null || nav.Settled) yield break;
            var from = Time.realtimeSinceStartup; yield return Until(() => nav.Settled, 90f);
            Debug.Log($"EpilogueTests: {what}: the walked ground was {(nav.Settled ? "whole" : "still not whole")} {Time.realtimeSinceStartup - from:0.0} s after the picture was up");
        }

        private static void Choose(Walkabout w, System.Func<OptionView, bool> which)
        {
            var panel = w.Conversation;
            panel.Finish();
            panel.Choose(panel.View.Options.First(which).Id);
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator ThePagesAreReadToTheCreditsTheTitleAndBack()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            boot.Stage.Camera.aspect = 1600f / 720f;
            var w = boot.Walkabout; var g = w.Game;
            // the save the story makes before its point of no return
            w.OpenTree(Tree("t_ep_save", "save", JObject.Parse("{\"slot\":\"steps\",\"label\":\"Before the steps\"}")), "");
            Assert.That(boot.Session.List().ContainsKey(SaveManager.Story), Is.True, "saved at once, in its own slot");
            Assert.That(boot.Session.List()[SaveManager.Story].Title, Is.EqualTo("Before the steps"));
            w.Conversation.Close();
            yield return new WaitForSecondsRealtime(0.5f);
            g.SetFlag(Epilogue.Ended, "plan");
            var stood = WorldOrigin.ToWorld(w.Walker.transform.position);
            var walker = w.Walker;
            Assert.That(w.OpenTree(Epilogue.Tree, "Afterwards"), Is.Not.Null);
            var minutes = g.Minutes; var force = boot.Stage.Sky.Force;
            Assert.That(w.Telling, Is.True); Assert.That(w.Busy, Is.True);
            var seen = new HashSet<string>();
            for (var n = 1; n <= 4; n++)
            {
                Assert.That(w.Closing.Making, Is.True, "the picture is being made");
                Assert.That(w.Conversation.Held, Is.True, "its words wait for it"); Assert.That(w.Closing.Still.Holding, Is.True, "over the last picture");
                Assert.That(seen.Add(w.Closing.Order.Slide), Is.True, "no page twice");
                yield return Up(boot, $"page {n}");
                if (w.Closing.Place == null || w.Built(w.Closing.Place.Id)) Check(boot, $"page {n}");
                yield return new WaitForSecondsRealtime(0.4f);
                w.Conversation.Finish();
                yield return Capture(boot, $"closing_{n}");
                Assert.That(g.Minutes, Is.EqualTo(minutes), "no time passes in the game");
                if (n == 4) break;
                var page = w.Conversation;
                Choose(w, o => !o.Text.Contains("Skip"));
                yield return Until(() => w.Conversation != page && Talking(w), 5f);
                Assert.That(w.Conversation, Is.Not.SameAs(page), "the next page");
            }
            // skipping: the last page at once, over the picture that is up
            var last = w.Conversation;
            Choose(w, o => o.Text.Contains("Skip"));
            var frames = 0;
            while ((w.Conversation == last || !Talking(w)) && frames < 10) { frames++; yield return null; }
            Assert.That(frames, Is.LessThan(10), "at once"); Assert.That(w.Conversation.Held, Is.False); Assert.That(w.Closing.Making, Is.False);
            Assert.That(Epilogue.Finished(g), Is.True);
            Choose(w, _ => true);
            yield return Until(() => boot.Credited is { IsOpen: true }, 10f);
            Assert.That(boot.Credited is { IsOpen: true }, Is.True, "the credits");
            Assert.That(w.Conversation.IsOpen, Is.False);
            Assert.That(boot.Session.List()[Session.Auto].Finished, Is.True, "the finished game is kept");
            boot.Credited.Close();
            yield return Until(() => boot.Title is { IsOpen: true }, 10f);
            Assert.That(boot.Title is { IsOpen: true }, Is.True, "the title");
            Assert.That(w.Telling, Is.False); Assert.That(w.Closing.Bodies, Is.Empty); Assert.That(w.Paused, Is.False); Assert.That(w.Walker, Is.Null);
            Assert.That(boot.Stage.Clock.Minutes, Is.EqualTo(minutes).Within(1.0)); Assert.That(boot.Stage.Sky.Force, Is.EqualTo(force), "the weather it had");
            // Continue: before the steps, the story not over
            Assert.That(boot.Session.Latest().Slot, Is.EqualTo(SaveManager.Story));
            Assert.That(boot.Title.ContinueButton.Query<Label>().ToList().Any(l => l.text.Contains("Before the steps")), Is.True, "Continue says where it goes back to");
            for (var i = 0; i < 2; i++) yield return null;
            BootTests.Press(boot.Title.ContinueButton);
            yield return Down(boot);
            Assert.That(w.Game.Flag(Epilogue.Ended), Is.Null); Assert.That(w.Telling, Is.False);
            Assert.That(Flat(WorldOrigin.ToWorld(w.Walker.transform.position), stood), Is.LessThan(3f), "where the save was made");
            // the finished game: the player stands where the story left them, and can walk
            Assert.That(boot.Load(Session.Auto), Is.True);
            yield return Down(boot);
            yield return new WaitForSecondsRealtime(1f);
            Assert.That(Epilogue.Finished(w.Game), Is.True); Assert.That(w.Telling, Is.False, "it is not told again");
            Assert.That(Flat(WorldOrigin.ToWorld(w.Walker.transform.position), stood), Is.LessThan(3f));
            Assert.That(w.Ready && w.Walker.gameObject.activeInHierarchy, Is.True); Assert.That(w.Walker, Is.Not.SameAs(walker));
            Assert.That(boot.Stage.Clock.Minutes, Is.EqualTo(minutes).Within(3.0), "at the hour they had");
        }

        /// <summary>A frame that stands still just as a page is turned (a phone called away, a slow load) loses none of them.</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator AHitchAsAPageIsTurnedLosesNoPage()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var w = boot.Walkabout; var g = w.Game; var pages = Registry.Dialogues[Epilogue.Tree];
            g.SetFlag(Epilogue.Ended, "plan");
            Assert.That(w.OpenTree(Epilogue.Tree, "Afterwards"), Is.Not.Null);
            for (var n = 1; n <= 3; n++)
            {
                yield return Up(boot, $"page {n}");
                var page = w.Conversation;
                Choose(w, o => !o.Text.Contains("Skip"));
                var due = Epilogue.SlideOf(pages.Nodes[Epilogue.Next(pages, g)]).Slide;
                System.Threading.Thread.Sleep(2500);
                yield return Until(() => w.Conversation != page && Talking(w), 10f);
                for (var i = 0; i < 3; i++) yield return null;
                Assert.That(w.Closing.Order.Slide, Is.EqualTo(due), $"after page {n}: the next, and none lost");
            }
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator AGameClosedOnAPageGoesOnWithTheNext()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var w = boot.Walkabout;
            w.Game.SetFlag(Epilogue.Ended, "plan");
            var stood = WorldOrigin.ToWorld(w.Walker.transform.position);
            w.OpenTree(Epilogue.Tree, "Afterwards");
            var first = w.Closing.Order.Slide;
            yield return Up(boot, "the first page");
            var kept = boot.Save(Session.Quick);
            Assert.That(kept, Is.Not.Null); Assert.That(kept.Finished, Is.False);
            Assert.That(boot.Load(Session.Quick), Is.True);
            Assert.That(w.Telling, Is.False, "the pages are put away for the load"); Assert.That(w.Closing.Bodies, Is.Empty);
            yield return Until(() => w.Telling && Talking(w), 300f);
            Assert.That(w.Telling, Is.True, "and go on by themselves");
            Assert.That(w.Closing.Order.Slide, Is.Not.EqualTo(first), "with the next");
            Assert.That(Flat(new Vector3(w.Game.Spot.X, 0f, w.Game.Spot.Z), stood), Is.LessThan(3f), "the player's own place is kept");
            yield return Up(boot, "the page gone on with");
        }

        /// <summary>One page of each place that is built, the roadside and the rooms that are no place of their own, one after another.</summary>
        [UnityTest, Timeout(3600000)]
        public IEnumerator APageOfEachPlaceStandsAsPeopleStand()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            boot.Stage.Camera.aspect = 1600f / 720f;
            var w = boot.Walkabout;
            var pages = new List<(string Name, JToken Data)>();
            var tree = Registry.Dialogues[Epilogue.Tree];
            foreach (var of in tree.Nodes.Values.SelectMany(n => n.Effects ?? new JArray()).Where(e => (string)e["event"] == "slide").Select(e => e["data"])
                         .GroupBy(d => (string)d["place"]))
            {
                var place = Goto.Resolve(of.Key, null, w.PlaceOf)?.Place;
                if (place != null && !w.Built(place)) { Debug.Log($"EpilogueTests: {of.Key} is not built yet; its pages are not looked at"); continue; }
                // (the fullest of its pages)
                pages.Add((of.Key, of.OrderByDescending(d => ((d["people"] as JArray)?.Count ?? 0) + (d["pc"] != null ? 1 : 0)).First()));
            }
            Assert.That(pages, Is.Not.Empty);
            var wrong = new List<string>();
            foreach (var (name, data) in pages)
            {
                if (Talking(w)) w.Conversation.Close();
                // (whoever the page could show, whatever this story has made of them)
                var full = (JObject)data.DeepClone();
                foreach (var p in full["people"] as JArray ?? new JArray()) (p as JObject)?.Remove("if");
                Assert.That(w.OpenTree(Tree("t_ep_" + name, "slide", full), ""), Is.Not.Null);
                yield return Up(boot, name);
                // (every place is looked at, whatever is wrong at one)
                try { Check(boot, name); } catch (AssertionException e) { wrong.Add($"{name}: {e.Message.Trim()}"); }
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture(boot, "closing_place_" + name);
            }
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator ThePhotographIsTakenAndLaidBy()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            boot.Stage.Camera.aspect = 1600f / 720f;
            var w = boot.Walkabout;
            var at = w.Walker.transform.position;
            // the town's spot nearest the player
            var spot = boot.Stage.Streamer.PlaceSpawner.Instance("shale").GetComponentsInChildren<PlaceMarker>().Where(m => m.Kind == "spot" && (string.IsNullOrEmpty(m.Map) || m.Map == "shale"))
                .OrderBy(m => Flat(m.transform.position, at)).First();
            w.OpenTree(Tree("t_ep_photo", "photo", new JObject { ["place"] = "shale", ["spot"] = spot.Id }), "");
            var page = w.Conversation;
            yield return Until(() => Photograph.Last is { IsOpen: true }, 40f);
            Assert.That(Photograph.Last is { IsOpen: true }, Is.True, "the print");
            yield return new WaitForSecondsRealtime(PrintCard.Flash + PrintCard.Fade + 0.4f);
            Assert.That(page.IsOpen, Is.True, "what is being said goes on");
            var print = Photograph.Last.Print.worldBound; var all = boot.UI.Root.worldBound;
            Assert.That(print.width, Is.GreaterThan(all.width * 0.2f)); Assert.That(print.xMax, Is.LessThan(all.width * 0.56f), "clear of the page");
            Assert.That(print.yMin, Is.GreaterThan(0f)); Assert.That(print.yMax, Is.LessThan(all.height), "whole on the screen");
            yield return Capture(boot, "closing_photo");
            var card = Photograph.Last;
            yield return Until(() => !card.IsOpen, 15f);
            Assert.That(card.IsOpen, Is.False, "laid by"); Assert.That(page.IsOpen, Is.True); Assert.That(w.Ready, Is.True);
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator AnOldPrintIsReadFromThePackBesideItsPicture()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            boot.Stage.Camera.aspect = 1600f / 720f;
            var w = boot.Walkabout;
            var paper = Items.All.Values.First(d => d.Read == OldPrint.Tree).Id;
            if (Inv.CountItem(w.Game.Pc.Inventory, paper) == 0) Inv.AddItem(w.Game.Pc.Inventory, Inv.MakeItem(paper));
            var pack = boot.OpenPack();
            yield return null; yield return null;
            Assert.That(pack.Read(w.Game.Pc.Inventory.Items.FindIndex(i => i.Def == paper)), Is.True, "read");
            var page = w.Conversation;
            Assert.That(page is { IsOpen: true }, Is.True, "its page"); Assert.That(pack.IsOpen, Is.False, "the pack is put away");
            yield return Until(() => OldPrint.Last is { IsOpen: true }, 40f);
            Assert.That(OldPrint.Last is { IsOpen: true }, Is.True, "the print");
            yield return new WaitForSecondsRealtime(PrintCard.Fade + 0.4f);
            var card = OldPrint.Last;
            var print = card.Print.worldBound; var all = boot.UI.Root.worldBound;
            Assert.That(print.width, Is.GreaterThan(all.width * 0.2f)); Assert.That(print.xMax, Is.LessThan(all.width * 0.56f), "clear of the page");
            Assert.That(print.yMin, Is.GreaterThan(0f)); Assert.That(print.yMax, Is.LessThan(all.height), "whole on the screen");
            yield return Capture(boot, "old_print");
            UiTests.Save((RenderTexture)card.Print.Q<Image>().image, "old_print_picture");
            yield return new WaitForSecondsRealtime(PrintCard.Stay + 1f);
            Assert.That(card.IsOpen, Is.True, "it lies there as long as it is read");
            page.Close();
            yield return Until(() => !card.IsOpen, 5f);
            Assert.That(card.IsOpen, Is.False, "taken away with the page");
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator EveryFaceThePlayerCanChooseIsDrawnOlderInItsOwnTextures()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var assets = boot.Stage.Assets;
            var offered = new[] { true, false }.SelectMany(m => Bodies.Clusters.SelectMany(a => PlayerPeople.Of(m, a.Item1))).Select(p => p.Id).Distinct();
            foreach (var p in offered.Select(RbPeople.Of))
            {
                var pictures = new List<Texture2D>();
                foreach (var years in new[] { 0, 19, 41 })
                {
                    var look = new PlayerLook { Rb = p.Id, Body = p.Male ? "m" : "f" };
                    var figure = Figure.Create(PlayerBody.Base(look, assets.PlayerF, assets.PlayerM, assets.Rocketbox), assets.Locomotion, 480, 480);
                    figure.Look(look);
                    var aged = AgedFace.Put(figure.Body, look, years);
                    if (years == 0) Assert.That(aged, Is.Null, p.Id);
                    else
                    {
                        Assert.That(aged, Is.Not.Null, p.Id); Assert.That(aged.Head, Is.EqualTo(p.Id));
                        Assert.That(aged.Worn.Count(), Is.GreaterThanOrEqualTo(2), p.Id + ": its colour and its normal");
                        foreach (var t in aged.Worn) Assert.That(t.IsCreated(), Is.True, p.Id);
                    }
                    figure.Body.transform.SetPositionAndRotation(Figure.Spot, Quaternion.Euler(0f, 180f, 0f));
                    for (var i = 0; i < 3; i++) yield return null;
                    var head = figure.Body.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head).position;
                    var cam = Studio.Camera;
                    cam.fieldOfView = 19f; cam.backgroundColor = Figure.Backdrop;
                    cam.transform.SetPositionAndRotation(head + new Vector3(0f, 0.06f, -1.1f), Quaternion.LookRotation(new Vector3(0f, -0.03f, 1.1f)));
                    Studio.Light(Vector3.back);
                    Studio.Render(figure.Texture);
                    pictures.Add(Read(figure.Texture));
                    figure.Dispose();
                    yield return null;
                }
                // (the face is drawn, and the years change it, a little and then more)
                var (a, b) = (Differ(pictures[0], pictures[1]), Differ(pictures[0], pictures[2]));
                Assert.That(a, Is.GreaterThan(0.002f), p.Id + ": nineteen years"); Assert.That(b, Is.GreaterThan(a * 0.9f), p.Id + ": forty-one"); Assert.That(b, Is.LessThan(0.2f), p.Id);
                UiTests.Save(Beside(pictures), "aged_" + p.Id);
                foreach (var t in pictures) Object.Destroy(t);
            }
        }

        private static Texture2D Read(RenderTexture rt)
        {
            var active = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply();
            RenderTexture.active = active;
            return t;
        }

        private static float Differ(Texture2D a, Texture2D b)
        {
            var (x, y) = (a.GetRawTextureData<byte>(), b.GetRawTextureData<byte>());
            long s = 0;
            for (var i = 0; i < x.Length; i++) s += Mathf.Abs(x[i] - y[i]);
            return s / (255f * x.Length);
        }

        private RenderTexture Beside(List<Texture2D> pictures)
        {
            var (tw, th) = (pictures[0].width, pictures[0].height);
            if (_rt != null) { _rt.Release(); Object.Destroy(_rt); }
            _rt = new RenderTexture(tw * pictures.Count, th, 0, RenderTextureFormat.ARGB32); _rt.Create();
            for (var i = 0; i < pictures.Count; i++) Graphics.CopyTexture(ToRt(pictures[i]), 0, 0, 0, 0, tw, th, _rt, 0, 0, tw * i, 0);
            foreach (var t in _side) { t.Release(); Object.Destroy(t); }
            _side.Clear();
            return _rt;
        }

        private readonly List<RenderTexture> _side = new();

        private RenderTexture ToRt(Texture2D t)
        {
            var rt = new RenderTexture(t.width, t.height, 0, RenderTextureFormat.ARGB32); rt.Create();
            Graphics.Blit(t, rt); _side.Add(rt);
            return rt;
        }
    }
}
