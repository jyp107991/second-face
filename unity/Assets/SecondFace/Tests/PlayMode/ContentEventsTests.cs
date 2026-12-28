using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Dialogue;
using SecondFace.Core.Save;
using SecondFace.Core.State;
using SecondFace.Core.Stats;
using SecondFace.Game;
using SecondFace.Game.Play;
using SecondFace.Game.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SecondFace.Tests
{
    /// <summary>
    /// The content's events as the game answers them, at Shale as the phone plays it: each is fired by a choice in a
    /// conversation opened through the game's own dialogue path (a one-line tree whose choice carries the event, the same
    /// panel and runner the content's conversations use), and its result is asserted: a goto sets the player down at the
    /// map's spawn in the place that holds it (the minutes passed); a title card shows its text and goes; a dialogue opens
    /// the next tree once the first has closed; a reverie turns the picture cold while its memory plays and back after;
    /// combat fights whoever has turned; a fight is with the person talked to; a pit bout ends with both standing and pays
    /// by its terms; the surgeon's table opens from their word and fits a piece, the hours passed; a game of Dust is played
    /// for its stake, their throws played out on the table, and the pot paid.
    /// </summary>
    public class ContentEventsTests : IPrebuildSetup
    {
        /// <summary>The places stand as the app has them (run by itself, it played in the committed copies, however old).</summary>
        public void Setup() => new PlacesPlayTests().Setup();

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            foreach (var id in _trees) Registry.Dialogues.Remove(id);
            _trees.Clear();
            foreach (var (def, cond) in _hostileIf) def.HostileIf = cond;
            _hostileIf.Clear();
            foreach (var r in _restore) r();
            _restore.Clear();
            yield return BootTests.Clear();
        }

        private readonly List<string> _trees = new();
        private readonly List<(SecondFace.Core.Npc.NpcDef Def, JObject Cond)> _hostileIf = new();

        private static string SavesDir => Path.Combine(Application.temporaryCachePath, "content-events-saves");

        private static IEnumerator Wait(float seconds) { var t = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t < seconds) yield return null; }
        private static float Flat(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }

        /// <summary>A new game at Shale, from the title through creation, until the walker stands on the NavMesh.</summary>
        internal static IEnumerator BootAtShale(System.Action<Bootstrap> done) => Boot(done);

        private static IEnumerator Boot(System.Action<Bootstrap> done)
        {
            if (Object.FindAnyObjectByType<Bootstrap>() != null) yield return BootTests.Clear();
            if (Directory.Exists(SavesDir)) Directory.Delete(SavesDir, true);
            Bootstrap.MakeSession = () => new Session(new DirectoryBackend(SavesDir));
            Walkabout.StartAt = "shale";
            Bootstrap boot = null; yield return BootTests.Open(b => boot = b);
            Assert.That(boot, Is.Not.Null, "the Boot scene's Bootstrap");
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 120f && boot.Title == null) yield return null;
            Assert.That(boot.Title, Is.Not.Null, "the title");
            for (var i = 0; i < 2; i++) yield return null;
            BootTests.Press(boot.Title.NewButton);
            var creation = boot.UI.Top as CreationScreen;
            Assert.That(creation, Is.Not.Null, "character creation");
            for (var i = 0; i < 3; i++) yield return null;
            BootTests.Press(creation.Content.Q<Button>("origin-" + Creation.Origins()[0].Id));
            creation.Content.Q<TextField>("name").value = "Ash Corran";
            Assert.That(creation.Finish(), Is.True);
            while (Time.realtimeSinceStartup - t0 < 420f && (boot.Walkabout == null || !boot.Walkabout.Ready || !boot.Walkabout.Placed)) yield return null;
            Assert.That(boot.Walkabout.Ready, Is.True, $"set down ({boot.Walkabout.Line()})");
            done(boot);
        }

        /// <summary>Whatever conversation the moment brought (a trigger, someone come to say a word) closed first.</summary>
        private static IEnumerator Quiet(Walkabout walk)
        {
            for (var i = 0; i < 3; i++)
            {
                if (walk.Conversation != null && walk.Conversation.IsOpen) walk.Conversation.Close();
                yield return null;
            }
        }

        /// <summary>A one-line tree whose one choice carries <paramref name="effects"/> and ends the conversation, put in
        /// the content's registry for the test (taken out after).</summary>
        private string Tree(string id, string line, string effects)
        {
            Registry.Dialogues[id] = new DialogueDef
            {
                Id = id,
                Start = new List<StartDef> { new() { Node = "n" } },
                Nodes = new Dictionary<string, NodeDef>
                {
                    ["n"] = new()
                    {
                        Speaker = "narrator", Text = line,
                        Options = new List<OptionDef> { new() { Id = id + ".go", Text = "Go on.", Effects = JArray.Parse(effects), Exit = true } },
                    },
                },
            };
            _trees.Add(id);
            return id;
        }

        /// <summary>Opens a tree as the game opens a conversation with no face, and takes its one choice.</summary>
        private static DialoguePanel Say(Walkabout walk, string tree)
        {
            var panel = walk.OpenTree(tree, "Test");
            Assert.That(panel, Is.Not.Null, $"{tree} opened");
            Assert.That(panel.IsOpen, Is.True);
            panel.Finish();
            panel.Choose(tree + ".go");
            return panel;
        }

        /// <summary>The townsperson standing nearest the walker (a placed person of the content, not travelling with them).</summary>
        private static Townsperson Nearest(Walkabout walk)
        {
            var at = walk.Walker.transform.position;
            return walk.People.StandingPeople
                .Where(p => p.Def != null && !p.Inside && p.GetComponent<Interactable>() != null && !walk.Game.World.Party.Contains(p.Def.Id) && p.Agent != null && p.Agent.enabled)
                .OrderBy(p => Flat(p.transform.position, at)).FirstOrDefault();
        }

        /// <summary>People talk to somebody: in a minute of the town's life nobody talks, argues or waves with nobody by, nobody lifts an
        /// empty hand to drink, and two set down beside each other turn to each other, look at each other and talk.</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator NobodyTalksToNobody()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return Quiet(walk);
            Assert.That(walk.Together, Is.Not.Null);
            // (standing in the town, seen in full, on the ground they walk on: the ground under a town is made ready after the player is set down)
            static bool About(Townsperson p) => p.Def != null && p.Ambient != null && p.Full && !p.Inside && !p.Held && p.Agent != null && p.Agent.enabled && p.Agent.isOnNavMesh && !p.Agent.hasPath && !p.Agent.pathPending;
            var idle = new List<Townsperson>();
            for (var w0 = Time.realtimeSinceStartup; Time.realtimeSinceStartup - w0 < 300f && idle.Count < 2;)
            {
                yield return new WaitForSeconds(1f);
                idle = walk.People.StandingPeople.Where(About).ToList();
            }
            Assert.That(idle.Count, Is.GreaterThanOrEqualTo(2), "two stand in town: " + string.Join("; ", walk.People.StandingPeople.Take(12).Select(p => $"{p.Id} full {p.Full} inside {p.Inside} agent {(p.Agent == null ? "none" : p.Agent.enabled ? p.Agent.isOnNavMesh ? "on the mesh" : "off the mesh" : "off")} {p.Entry?.Activity}")));
            Townsperson one = null, two = null; Vector3 beside = default;
            foreach (var a in idle)
            {
                var b = idle.FirstOrDefault(x => x != a);
                var at = a.transform.position + a.transform.right * 1.4f;
                if (!UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 0.3f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                if (walk.People.StandingPeople.Any(p => p != a && p != b && Flat(p.transform.position, a.transform.position) < 3.5f)) continue;
                one = a; two = b; beside = hit.position; break;
            }
            Assert.That(one, Is.Not.Null, "one of them has room beside");
            // (their routine would walk the one set down home again: both stand where they are for the test)
            walk.People.enabled = false;
            foreach (var f in Object.FindObjectsByType<Townsfolk>(FindObjectsSortMode.None)) f.enabled = false;
            foreach (var p in new[] { one, two }) { p.Entry = null; p.Ambient.Pool = null; }   // (and neither has anything to do)
            // (who notices the player turns their head to the player, and he stands in their sight: nobody watches for the test)
            if (walk.Watch != null) { walk.Watch.enabled = false; walk.Watch.Calm(); }
            two.Agent.Warp(beside); two.Agent.ResetPath(); two.transform.rotation = one.transform.rotation;
            // (in the game those nobody sees are not animated: here all are, seen or not)
            foreach (var p in walk.People.StandingPeople) if (p.Ambient != null) { p.Ambient.MinGap = 2f; p.Ambient.MaxGap = 5f; if (p.Animator != null) p.Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
            var layer = one.Animator.GetLayerIndex(SecondFace.Game.People.Ambient.GestureLayer);
            var last = new Dictionary<Townsperson, int>(); var faults = new List<string>(); int talks = 0, others = 0; var rare = new Dictionary<Townsperson, int>();
            var g0 = Time.time; var t0 = Time.realtimeSinceStartup;
            while (Time.time - g0 < 60f && Time.realtimeSinceStartup - t0 < 1200f)
            {
                yield return null;
                if (Time.time - g0 < 1.5f) continue;   // (the first look round)
                foreach (var p in walk.People.StandingPeople)
                {
                    if (p.Ambient == null || !p.Ambient.enabled || p.Animator == null) continue;
                    var next = p.Animator.IsInTransition(layer) ? p.Animator.GetNextAnimatorStateInfo(layer) : p.Animator.GetCurrentAnimatorStateInfo(layer);
                    var was = last.TryGetValue(p, out var h) ? h : 0; last[p] = next.shortNameHash;
                    if (was == next.shortNameHash || next.IsName("none")) continue;
                    if (next.IsName("drink")) faults.Add($"{p.Id} drinks from an empty hand");
                    // (nobody stretches or yawns twice within a minute)
                    if (SecondFace.Game.People.Ambient.Rare.Any(s => next.IsName(s))) { rare[p] = rare.TryGetValue(p, out var r) ? r + 1 : 1; if (rare[p] > 1) faults.Add($"{p.Id} {p.Ambient.Last}s for the {rare[p]}. time"); }
                    var social = SecondFace.Game.People.Ambient.Social.Any(s => next.IsName(s));
                    if (!social) { others++; continue; }
                    var by = walk.People.StandingPeople.Where(q => q != p && !q.Inside).Select(q => Flat(q.transform.position, p.transform.position)).DefaultIfEmpty(99f).Min();
                    if (by > 3.2f) faults.Add($"{p.Id} {p.Ambient.Last}s with nobody nearer than {by:0.0} m"); else talks++;
                }
            }
            Debug.Log($"together|people={last.Count}|talks={talks}|other gestures={others}|faults={faults.Count}");
            Assert.That(faults, Is.Empty, string.Join("; ", faults.Take(10)));
            Assert.That(talks + others, Is.GreaterThan(0), "somebody moves a hand in a minute, else this test looks at nothing");
            Assert.That(walk.Together.With(one), Is.SameAs(two)); Assert.That(walk.Together.With(two), Is.SameAs(one));
            var to = two.transform.position - one.transform.position; to.y = 0f;
            Assert.That(Vector3.Angle(one.transform.forward, to), Is.LessThan(30f), "the first faces the second");
            Assert.That(Vector3.Angle(two.transform.forward, -to), Is.LessThan(30f), "and the second the first");
            var seen = one.Animator.GetComponent<SecondFace.Game.People.Gaze>().Target; var whom = seen != null ? seen.GetComponentInParent<Townsperson>() : null;
            var whose = whom != null ? whom.Id : seen != null ? seen.root.name : "nobody";
            Assert.That(seen == two.Animator.GetBoneTransform(HumanBodyBones.Head), Is.True, $"and looks at them ({one.Id} at {two.Id}: looks at {whose})");
            Assert.That(talks, Is.GreaterThan(0), "and they talk");
        }

        /// <summary>What the world says to a player who walks through it: a place's words stand under the objective until they are read,
        /// people say their piece as the player comes near and when spoken to with nothing more to give, and the compass points at the
        /// one the objective names.</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator TheTownSpeaksAndTheCompassPoints()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return Quiet(walk);
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 30f && boot.Hud == null) yield return null;
            var card = boot.Hud.Place;
            while (card.Showing != null) card.Next();   // (what was said as the walk began)
            var arrive = Registry.Maps["shale"].Triggers.First(t => !string.IsNullOrEmpty(t.Text));
            walk.Fire(new SecondFace.Core.Scene.TriggerDef { Id = "t_say", Text = arrive.Text });
            Assert.That(arrive.Text, Does.StartWith(card.Showing), "the place's words are on its card");
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 30f && !card.On) yield return null;
            Assert.That(card.On, Is.True, "and in sight");
            yield return new WaitForSecondsRealtime(3f);
            Assert.That(card.Showing, Is.Not.Null, "still there after three seconds (it was gone after 2.4)");
            while (card.Showing != null) card.Next();

            // somebody near says their piece
            Assert.That(walk.Chatter, Is.Not.Null);
            var them = walk.People.StandingPeople.Where(p => p.Def?.Barks != null && p.Def.Barks.Count > 0 && !p.Inside && !p.Held && !walk.Chatter.Quieted(p) && p.Agent != null && p.Agent.enabled)   // (whoever spoke while the town came in is quiet for two minutes)
                .OrderBy(p => Flat(p.transform.position, walk.Walker.transform.position)).FirstOrDefault();
            Assert.That(them, Is.Not.Null, "someone with something to say stands near");
            string line = null; Transform over = null;
            void Heard(Transform head, string said) { over = head; line = said; }
            walk.Spoke += Heard;
            var beside = them.transform.position + them.transform.forward * 1.5f;
            if (UnityEngine.AI.NavMesh.SamplePosition(beside, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas)) walk.Walker.Agent.Warp(hit.position);
            // (their quiet is kept in the game's own seconds, of which a slow machine makes few: 40 s of a clock on the wall were not 14 of them)
            t0 = Time.realtimeSinceStartup; var g0 = Time.time;
            while (Time.time - g0 < 40f && Time.realtimeSinceStartup - t0 < 400f && line == null) { yield return Quiet(walk); yield return null; }
            Assert.That(line, Is.Not.Null, $"a word as the player comes near ({them.Def.Id}, {Flat(them.transform.position, walk.Walker.transform.position):0.0} m off after {Time.time - g0:0} s; quiet {walk.Chatter.Quieted(them)}, held {them.Held}, busy {walk.Busy}, paused {walk.Paused}, page {boot.UI.Top?.GetType().Name ?? "none"})");
            Assert.That(over, Is.Not.Null);
            var speaker = over.GetComponentInParent<Townsperson>();
            Assert.That(speaker.Def.Barks, Does.Contain(line), "one of their own");
            yield return null; yield return null;
            Assert.That(boot.Hud.Bark.Showing, Is.EqualTo(line), "over their head");
            line = null;
            Assert.That(walk.Chatter.Answer(speaker), Is.True, "spoken to, they answer at once");
            Assert.That(line, Is.Not.Null.And.Not.Empty);
            walk.Spoke -= Heard;

            // the compass points at whoever the objective names, and at a known place from another
            var way = Wayfinder.Bearing(walk, new SecondFace.Core.Quest.ObjectivePlace { Map = "shale", Npc = them.Def.Id });
            var d = them.transform.position - walk.Walker.transform.position;
            if (d.x * d.x + d.z * d.z > 9f)
            {
                Assert.That(way, Is.Not.Null, "a bearing to them");
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(way.Value, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg)), Is.LessThan(5f));
            }
            walk.Game.World.KnownLocations.Remove("tollhouse"); walk.Game.World.Knowledge.Remove("loc_tollhouse");
            Assert.That(Wayfinder.Place(walk, new SecondFace.Core.Quest.ObjectivePlace { Map = "tollhouse" }), Is.Null, "a place not known of is not pointed at");
            walk.Game.World.KnownLocations.Add("tollhouse");
            Assert.That(Wayfinder.Place(walk, new SecondFace.Core.Quest.ObjectivePlace { Map = "tollhouse" }), Is.EqualTo("tollhouse"));
            var to = boot.Stage.World.Layout.Places["tollhouse"].Centre;
            var at = SecondFace.Game.World.WorldOrigin.ToWorld(walk.Walker.transform.position);
            way = Wayfinder.Bearing(walk, new SecondFace.Core.Quest.ObjectivePlace { Map = "tollhouse" });
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(way.Value, Mathf.Atan2(to[0] - at.x, to[1] - at.z) * Mathf.Rad2Deg)), Is.LessThan(1f), "the way to it");
        }

        /// <summary>A quest that a map's trigger or a way between maps begins is in the notebook once it has fired, and one it ends is
        /// ended (every one of the content's, each on its own).</summary>
        [Test]
        public void WhatATriggerSaysOfAQuestIsDone()
        {
            UiTests.Content();
            var go = new GameObject("the walk");
            go.SetActive(false);
            var walk = go.AddComponent<Walkabout>();
            var wrong = new List<string>(); var n = 0;
            foreach (var map in Registry.Maps.Values)
            {
                var all = (map.Triggers ?? new()).Select(t => (t.Id, t.Effects)).Concat((map.Exits ?? new()).Select((e, k) => (Id: $"exit {k}", e.Effects)));
                foreach (var (id, effects) in all)
                    foreach (var e in effects?.OfType<JObject>().Where(e => e["quest"] != null) ?? Enumerable.Empty<JObject>())
                    {
                        n++;
                        var q = (string)e["quest"]; var ends = e["done"] != null || e["fail"] != null;
                        walk.Game.World.Quests.Clear();
                        if (ends) walk.Quests.QuestStart(q);
                        walk.Fire(new SecondFace.Core.Scene.TriggerDef { Id = id, Effects = new JArray { e.DeepClone() } });
                        walk.Game.World.Quests.TryGetValue(q, out var now);
                        if (now == null || (ends && now.Status == "active")) wrong.Add($"{map.Id} {id} {q}: {now?.Status ?? "not begun"}");
                    }
            }
            Object.DestroyImmediate(go);
            Assert.That(n, Is.GreaterThan(30), "the maps' quests");
            Assert.That(wrong, Is.Empty);
        }

        /// <summary>What a quest waits for is had on a page (bought, taken, fitted): the quest moves on as the page closes, not at the next
        /// word with somebody.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator AQuestMovesOnAsThePageCloses()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return Quiet(walk);
            Registry.Quests["test_page"] = new SecondFace.Core.Quest.QuestDef
            {
                Id = "test_page", Title = "A splint", Act = "a1", Start = "seek",
                Stages = new Dictionary<string, SecondFace.Core.Quest.StageDef>
                {
                    ["seek"] = new() { Journal = "Find one.", Next = new() { new() { If = JObject.Parse("{\"item\":\"c_splint\",\"count\":9}"), Stage = "had" } } },
                    ["had"] = new() { Journal = "Found.", End = "done" },
                },
            };
            _restore.Add(() => Registry.Quests.Remove("test_page"));
            walk.Quests.QuestStart("test_page");
            var pack = boot.OpenPack();
            yield return null;
            Assert.That(pack != null && pack.IsOpen, Is.True, "the pack is open");
            SecondFace.Core.Inventory.Inv.AddItem(walk.Game.Pc.Inventory, new SecondFace.Core.Inventory.ItemInst { Def = "c_splint", Qty = 9 });
            yield return null;
            Assert.That(walk.Game.World.Quests["test_page"].Status, Is.EqualTo("active"), "with the page still open");
            pack.Close();
            yield return null;
            Assert.That(walk.Game.World.Quests["test_page"].Status, Is.EqualTo("done"), "as the page closes");
        }

        /// <summary>The place opens somebody's talk itself while the player is still on the way to them for a word (the outriders in
        /// Knock's square, 2026-12-22: their second page, "We're done talking", lay over the first): one page, and none again after it.
        /// And a page laid out again keeps the line being said in view.</summary>
        /// <summary>One errand at a time: of two people asked in turn the second is spoken to and no other page comes over theirs; and a tap on
        /// the ground calls a word off.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator TheLastErrandIsTheOneThatIsDone()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            yield return Quiet(walk);
            string TreeOf(Townsperson p) => p.Placement?.Dialogue ?? p.Def.Dialogue;
            var two = walk.People.StandingPeople
                .Where(p => p.Def != null && !p.Inside && p.GetComponent<Interactable>() != null && Registry.Dialogues.ContainsKey(TreeOf(p) ?? "") && Flat(p.transform.position, walk.Walker.transform.position) > 5f)
                .GroupBy(TreeOf).Select(g => g.OrderBy(p => Flat(p.transform.position, walk.Walker.transform.position)).First())
                .OrderBy(p => Flat(p.transform.position, walk.Walker.transform.position)).Take(2).ToList();
            Assert.That(two.Count, Is.EqualTo(2), "two people to walk up to");
            var a = two[1].GetComponent<Interactable>(); var b = two[0].GetComponent<Interactable>();
            walk.StartCoroutine(walk.Respond(a, "talk"));
            yield return new WaitForSeconds(0.6f);
            walk.StartCoroutine(walk.Respond(b, "talk"));
            var t0 = Time.time; var c0 = Time.realtimeSinceStartup;
            while (Time.time - t0 < 30f && Time.realtimeSinceStartup - c0 < 240f && (walk.Conversation == null || !walk.Conversation.IsOpen)) yield return null;
            Assert.That(walk.Conversation != null && walk.Conversation.IsOpen, Is.True, "one of them talks");
            var page = walk.Conversation;
            Assert.That(page.Tree, Is.EqualTo(TreeOf(two[0])), "the one asked last");
            t0 = Time.time;
            while (Time.time - t0 < 6f && Time.realtimeSinceStartup - c0 < 400f) { Assert.That(walk.Conversation, Is.SameAs(page), "no page over theirs"); yield return null; }
            page.Close();
            t0 = Time.time;
            while (Time.time - t0 < 10f && walk.Busy) yield return null;
            Assert.That(walk.Busy, Is.False, "nothing left in hand");
            // called off
            var off = walk.Walker.transform.position - two[1].transform.position; off.y = 0f;
            walk.StartCoroutine(walk.Respond(a, "talk"));
            yield return new WaitForSeconds(0.6f);
            walk.Walker.GoTo(walk.Walker.transform.position + off.normalized * 3f);
            t0 = Time.time;
            while (Time.time - t0 < 1.5f) yield return null;
            Assert.That(walk.Busy, Is.False, "the word is called off");
            while (Time.time - t0 < 8f) { Assert.That(walk.Conversation == null || !walk.Conversation.IsOpen, Is.True, "nobody talks"); yield return null; }
        }

        /// <summary>Whoever crosses the square goes round two people who are talking, not between them (V62).</summary>
        /// <summary>A talk a place or a quest opens is a talk between two people: whoever speaks first stops, the two turn to each other, one who is said
        /// to come up does, the player walks on no further, and after it their day goes on (V143: at a gate it went on across nine metres).</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator WhoeverAPlaceHasSpeakTurnsToThePlayer()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            yield return Quiet(walk);
            var me = walk.Walker.transform;
            foreach (var comes in new[] { false, true })
            {
                var who = Nearest(walk); Assert.That(who, Is.Not.Null, "somebody stands near");
                // the player stands five metres or so from them, in their sight, with their back to them, about to walk on
                var spot = Vector3.zero; var found = false;
                for (var k = 0; k < 24 && !found; k++)
                {
                    var at = who.transform.position + Quaternion.Euler(0f, 15f * k, 0f) * Vector3.forward * 5.5f;
                    found = UnityEngine.AI.NavMesh.SamplePosition(at, out var h, 0.6f, UnityEngine.AI.NavMesh.AllAreas) && !UnityEngine.AI.NavMesh.Raycast(who.transform.position, h.position, out _, UnityEngine.AI.NavMesh.AllAreas);
                    if (found) spot = h.position;
                }
                if (!found) Assert.Inconclusive("no open ground round them here");
                walk.Walker.Agent.Warp(spot);
                var away = spot - who.transform.position; away.y = 0f; me.rotation = Quaternion.LookRotation(away, Vector3.up);
                yield return null;
                walk.Walker.GoTo(who.transform.position + Quaternion.Euler(0f, 80f, 0f) * away);
                for (var i = 0; i < 5; i++) yield return null;
                var tree = Tree("t_ev_near_" + comes, "A word with you.", "[]");
                Registry.Dialogues[tree].Nodes["n"].Speaker = who.Def.Id; Registry.Dialogues[tree].Nodes["n"].Comes = comes;
                var from = Flat(me.position, who.transform.position); var stood = who.transform.position;
                var panel = walk.OpenTree(tree, "Test"); Assert.That(panel, Is.Not.Null, "it opens");
                Assert.That(walk.SpokenTo, Is.EqualTo(who.transform), "it is them the player speaks with");
                var set = me.position; var t0 = Time.time;
                while (Time.time - t0 < (comes ? 12f : 3f)) yield return null;
                var to = who.transform.position - me.position; to.y = 0f;
                var said = $"{who.Def.Id}, {(comes ? "coming up" : "from where they stand")}: {from:0.0} m apart as it opened, {to.magnitude:0.0} after; the player {Vector3.Angle(me.forward, to):0} degrees off them and they {Vector3.Angle(who.transform.forward, -to):0} off the player; the player went {Flat(set, me.position):0.00} m on";
                Debug.Log("[near] " + said);
                Assert.That(Vector3.Angle(who.transform.forward, -to), Is.LessThan(20f), said);
                Assert.That(Vector3.Angle(me.forward, to), Is.LessThan(20f), said);
                Assert.That(Flat(set, me.position), Is.LessThan(0.6f), said);
                if (comes) Assert.That(to.magnitude, Is.InRange(1.2f, 2.6f), said);
                else Assert.That(Flat(stood, who.transform.position), Is.LessThan(0.6f), said);
                panel.Finish(); panel.Choose(tree + ".go");
                for (var i = 0; i < 20 && who.Held; i++) yield return null;
                Assert.That(who.Held, Is.False, "their day goes on after it");
                Assert.That(walk.SpokenTo == null, Is.True);
            }
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator NobodyWalksBetweenTwoWhoTalk()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            yield return Quiet(walk);
            var me = walk.Walker.transform;
            var who = walk.People.StandingPeople
                .Where(p => p.Def != null && !p.Inside && p.GetComponent<Interactable>() != null && Registry.Dialogues.ContainsKey(p.Placement?.Dialogue ?? p.Def.Dialogue ?? "") && p.Agent != null && p.Agent.enabled)
                .OrderBy(p => Flat(p.transform.position, me.position)).First();
            walk.StartCoroutine(walk.Respond(who.GetComponent<Interactable>(), "talk"));
            var t0 = Time.time; var c0 = Time.realtimeSinceStartup;
            while (Time.time - t0 < 40f && Time.realtimeSinceStartup - c0 < 300f && (walk.Conversation == null || !walk.Conversation.IsOpen)) yield return null;
            Assert.That(walk.Conversation != null && walk.Conversation.IsOpen, Is.True, "they talk");
            Vector3 from = me.position, to = who.transform.position, mid = (from + to) * 0.5f, across = Vector3.Cross(Vector3.up, to - from).normalized;
            Vector3 On(Vector3 at) => UnityEngine.AI.NavMesh.SamplePosition(at, out var h, 0.6f, UnityEngine.AI.NavMesh.AllAreas) ? h.position : Vector3.positiveInfinity;
            var ends = (A: On(mid + across * 2.6f), B: On(mid - across * 2.6f));
            if (float.IsInfinity(ends.A.x) || float.IsInfinity(ends.B.x) || UnityEngine.AI.NavMesh.Raycast(ends.A, ends.B, out _, UnityEngine.AI.NavMesh.AllAreas)) Assert.Inconclusive("no open ground on both sides of them here");
            var go = new GameObject("a passer-by"); go.transform.position = ends.A;
            var agent = go.AddComponent<UnityEngine.AI.NavMeshAgent>();
            agent.radius = 0.28f; agent.height = 1.8f; agent.speed = 1.25f; agent.acceleration = 6f; agent.angularSpeed = 360f; agent.stoppingDistance = 0.4f; agent.avoidancePriority = 60;
            agent.obstacleAvoidanceType = UnityEngine.AI.ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            agent.SetDestination(ends.B);
            // (which side of the line between the two they are on, and where along it they cross)
            float Side(Vector3 p) => Vector3.Dot(p - mid, across);
            float Along(Vector3 p) => Vector3.Dot(p - from, (to - from).normalized) / Flat(from, to);
            var was = go.transform.position; float? crossed = null; var nearest = float.MaxValue; var brushed = float.MaxValue; t0 = Time.time;
            while (Time.time - t0 < 14f && Flat(go.transform.position, ends.B) > 0.6f)
            {
                yield return null;
                var now = go.transform.position; nearest = Mathf.Min(nearest, Flat(now, mid));
                brushed = Mathf.Min(brushed, Mathf.Min(Flat(now, me.position), Flat(now, who.transform.position)));
                if (Side(was) > 0f && Side(now) <= 0f) crossed = Along(now);
                was = now;
            }
            Debug.Log($"[between] the two {Flat(from, to):0.00} m apart; a passer-by crossed at {crossed:0.00} of the way, nearest the middle {nearest:0.00} m and one of them {brushed:0.00} m, {Flat(go.transform.position, ends.B):0.00} m short of the far side");
            Object.Destroy(go);
            Assert.That(Flat(from, me.position), Is.LessThan(0.25f), "the player is not pushed off their spot");
            Assert.That(crossed is > 0.1f and < 0.9f, Is.False, "nobody goes between them");
            Assert.That(Flat(to, who.transform.position), Is.LessThan(0.25f), "nor is the other");
            Assert.That(brushed, Is.GreaterThan(0.4f), "nor through one of them");
            walk.Conversation.Close();
            t0 = Time.time;
            while (Time.time - t0 < 10f && walk.Busy) yield return null;
            // (their talk is over two frames after its page: what it asked for would open in them)
            for (var i = 0; i < 30 && GameObject.Find("between them") != null; i++) yield return null;
            Assert.That(GameObject.Find("between them") == null, Is.True, "the ground is anyone's again");
            Assert.That(who.Agent.avoidancePriority, Is.GreaterThan(50), "and they make way as before");
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator ATalkThePlaceOpensIsNotOpenedAgainOnArriving()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return Quiet(walk);
            var who = walk.People.StandingPeople
                .Where(p => p.Def != null && !p.Inside && p.GetComponent<Interactable>() != null && Registry.Dialogues.ContainsKey(p.Placement?.Dialogue ?? p.Def.Dialogue ?? "") && p.Agent != null && p.Agent.enabled)
                .OrderBy(p => Flat(p.transform.position, walk.Walker.transform.position)).First();
            var it = who.GetComponent<Interactable>();
            var over = false;
            IEnumerator Go() { yield return walk.Respond(it, "talk"); over = true; }
            walk.StartCoroutine(Go());
            yield return null; yield return null;
            Assert.That(over, Is.False, "on the way to them");
            Assert.That(walk.OpenConversation(it), Is.True, "the place opens their talk");
            var page = walk.Conversation;
            var t0 = Time.time; var c0 = Time.realtimeSinceStartup;
            while (Time.time - t0 < 14f && Time.realtimeSinceStartup - c0 < 240f)
            {
                Assert.That(walk.Conversation, Is.SameAs(page), "no second page over the first");
                yield return null;
            }
            Assert.That(page.IsOpen, Is.True);
            // the page made narrower and lower while it is said: the line stays on it from its first word
            page.Finish();
            VisualElement sheet = page.Scroll;
            while (sheet.name != "dialogue-page") sheet = sheet.parent;
            sheet.style.width = Length.Percent(34f);
            for (var i = 0; i < 6; i++) yield return null;
            Assert.That(page.LineInView, Is.True, "the line in view, laid out again");
            page.Close();
            c0 = Time.realtimeSinceStartup;
            while (!over && Time.realtimeSinceStartup - c0 < 120f) yield return null;
            Assert.That(over, Is.True, "the word asked for is over with it");
            Assert.That(walk.Conversation == null || !walk.Conversation.IsOpen, Is.True, "nothing opened again");
        }

        /// <summary>Somebody is to come and talk while the player is in another conversation, and is not in the place yet: a place brings nobody
        /// new while one of its people is being talked to, so they stand up only as it closes, however long it was read; then they come.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator WhoeverIsToComeComesAfterALongTalkToo()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return Quiet(walk);
            var near = walk.People.StandingPeople
                .Where(p => p.Def != null && !p.Inside && p.GetComponent<Interactable>() != null && Registry.Dialogues.ContainsKey(p.Placement?.Dialogue ?? p.Def.Dialogue ?? "") && p.Agent != null && p.Agent.enabled)
                .Where(p => Registry.Maps["shale"].Npcs.Any(n => (n.Id ?? n.Def) == p.Id && n.If == null) && !walk.Game.World.Party.Contains(p.Def.Id))
                .OrderBy(p => Flat(p.transform.position, walk.Walker.transform.position)).Take(2).ToList();
            Assert.That(near.Count, Is.EqualTo(2), "two of the town's own stand near");
            var first = near[0]; var id = near[1].Id; var place = Registry.Maps["shale"].Npcs.First(n => (n.Id ?? n.Def) == id);
            // the second is made one who is not here yet
            _restore.Add(() => place.If = null);
            place.If = new JObject { ["flag"] = "test_has_come" };
            walk.People.Refresh();
            var c0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - c0 < 20f && walk.People.Of(id) != null) yield return null;
            Assert.That(walk.People.Of(id) == null, Is.True, "not in the place");
            // a talk with the first, and in the middle of it the second is to come
            walk.StartCoroutine(walk.Respond(first.GetComponent<Interactable>(), "talk"));
            c0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - c0 < 60f && (walk.Conversation == null || !walk.Conversation.IsOpen)) yield return null;
            var page = walk.Conversation;
            Assert.That(page != null && page.IsOpen, Is.True, "talking with the first");
            walk.Game.Flags["test_has_come"] = true;
            walk.Fire(new SecondFace.Core.Scene.TriggerDef { Id = "test_comes", Effects = JArray.Parse("[{\"event\":\"talk\",\"data\":{\"npc\":\"" + id + "\"}}]") });
            yield return Wait(10f);
            Assert.That(walk.Conversation, Is.SameAs(page), "nobody breaks in on it"); Assert.That(page.IsOpen, Is.True);
            Assert.That(walk.People.Of(id) == null, Is.True, "and nobody new is stood in the place meanwhile (what this test is about)");
            page.Close();
            c0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - c0 < 60f && (walk.Conversation == null || !walk.Conversation.IsOpen || walk.Conversation == page)) yield return null;
            Assert.That(walk.People.Of(id) != null, Is.True, "the second has come");
            Assert.That(walk.Conversation != null && walk.Conversation.IsOpen && walk.Conversation != page, Is.True, "and talks");
            Assert.That(walk.Conversation.Tree, Is.EqualTo(place.Dialogue ?? Registry.Npcs[place.Def].Dialogue), "their own talk");
            walk.Conversation.Close();
        }

        /// <summary>Someone standing near who keeps the table the content names (the content's own when they stand, else the
        /// nearest person lent its terms for the test, given back after).</summary>
        private IEnumerator Keeper(Walkabout walk, string id, System.Func<SecondFace.Core.Npc.NpcDef, bool> keeps, System.Action<SecondFace.Core.Npc.NpcDef> lend, System.Action<Townsperson> done)
        {
            var t0 = Time.realtimeSinceStartup;
            Townsperson who = null;
            while (Time.realtimeSinceStartup - t0 < 20f && who == null)
            {
                who = walk.People.StandingPeople.FirstOrDefault(p => p.Def != null && p.Def.Id == id && !p.Inside && p.GetComponent<Interactable>() != null);
                yield return null;
            }
            if (who == null)
            {
                who = Nearest(walk);
                Assert.That(who, Is.Not.Null, "someone stands near");
                if (!keeps(who.Def))
                {
                    var def = who.Def;
                    var surgeon = def.Surgeon;
                    _restore.Add(() => def.Surgeon = surgeon);
                    lend(def);
                }
            }
            done(who);
        }

        private readonly List<System.Action> _restore = new();

        [UnityTest, Timeout(1200000)]
        public IEnumerator TheSurgeonsTableOpensFromTheirWordAndFitsAPiece()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return Quiet(walk);
            Townsperson mender = null;
            yield return Keeper(walk, "npc_sh_08", d => d.Surgeon != null, d => d.Surgeon = Registry.Npcs["npc_sh_08"].Surgeon, p => mender = p);
            walk.Game.Pc.Inventory.Tolls = 5000;
            Tree("t_ev_surgery", "Lie down.", "[{\"event\":\"surgery\"}]");
            Assert.That(walk.OpenConversation(mender.GetComponent<Interactable>(), "t_ev_surgery"), Is.True, "talking to the mender");
            walk.Conversation.Finish();
            walk.Conversation.Choose("t_ev_surgery.go");
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 3f && !(walk.Table is SurgeryScreen)) yield return null;
            var table = walk.Table as SurgeryScreen;
            Assert.That(table, Is.Not.Null, "the surgeon's table opened");
            Assert.That(table.IsOpen, Is.True);
            Assert.That(walk.Conversation.IsOpen, Is.False, "the conversation closed for it");
            Assert.That(walk.Busy, Is.True, "the world's events wait while the table is open");
            for (var i = 0; i < 3; i++) yield return null;   // (laid out)
            var offers = table.Offers;
            Assert.That(offers, Is.Not.Empty, "the surgeon has pieces to fit");
            Assert.That(table.FitButtons.Count, Is.EqualTo(offers.Count));
            // the HUD's action buttons are 100 px in the theme; the panel scales them to the screen (99 at the test's size)
            var hudButton = UIService.Instance != null && UIService.Instance.Hud != null ? UIService.Instance.Hud.Q<Button>(className: "sf-hud__action") : null;
            var hudSize = hudButton != null && hudButton.resolvedStyle.height > 1f ? hudButton.resolvedStyle.height : 99f;
            Assert.That(table.FitButtons[0].resolvedStyle.height, Is.GreaterThanOrEqualTo(hudSize - 0.5f), "a tap target the HUD's size");
            var o = offers[0];
            var tolls = walk.Game.Pc.Inventory.Tolls;
            var minutes = boot.Stage.Clock.Minutes;
            BootTests.Press(table.FitButtons[0]);
            Assert.That(table.Last, Is.Not.Null, "the operation ran");
            Assert.That(new[] { "clean", "complication", "rejected" }, Does.Contain(table.Last.Outcome));
            Assert.That(walk.Game.Pc.Inventory.Tolls, Is.EqualTo(tolls - table.Last.Paid), "paid");
            Assert.That(boot.Stage.Clock.Minutes - minutes, Is.EqualTo(o.Hours * 60).Within(1.0), "the hours passed on the clock");
            Assert.That(table.Note, Is.Not.Empty, "what came of it is said");
            if (table.Last.Outcome != "rejected")
            {
                Assert.That(walk.Game.Pc.Sheet.Chrome[o.Def.Slot].Id, Is.EqualTo(o.Def.Id), "fitted");
                var slot = table.Root.Q<VisualElement>("slot-" + o.Def.Slot);
                Assert.That(slot.Query<Label>().ToList().Any(l => l.text == o.Def.Name), Is.True, "the body page shows it");
            }
            BootTests.Press(table.Root.Q<Button>("surgery-done"));
            yield return null;
            Assert.That(table.IsOpen, Is.False, "the table closed");
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 5f && walk.Busy) yield return null;
            Assert.That(walk.Busy, Is.False, "back to the walkabout");
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator AGameOfDustIsPlayedForTheStakeAndPaid()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return Quiet(walk);
            var them = Nearest(walk);
            Assert.That(them, Is.Not.Null, "someone stands near");
            var g = walk.Game;
            if (!g.Npcs.TryGetValue(them.Def.Id, out var save)) g.Npcs[them.Def.Id] = save = new NpcSave();
            save.Inventory = SecondFace.Core.Npc.NpcStats.Build(them.Def).inv;
            save.Inventory.Tolls = 50;
            Tree("t_ev_dust", "A game?", "[{\"event\":\"dust\",\"data\":{\"stake\":5}}]");
            // short of the stake, nobody sits down
            var said = new List<string>();
            walk.Said += said.Add;
            g.Pc.Inventory.Tolls = 3;
            Assert.That(walk.OpenConversation(them.GetComponent<Interactable>(), "t_ev_dust"), Is.True, "talking to them");
            walk.Conversation.Finish();
            walk.Conversation.Choose("t_ev_dust.go");
            for (var i = 0; i < 3; i++) yield return null;
            Assert.That(walk.Table == null || !walk.Table.IsOpen, Is.True, "no table without the stake");
            Assert.That(said, Is.Not.Empty, "it is said");
            // with it, they play
            g.Pc.Inventory.Tolls = 20;
            Assert.That(walk.OpenConversation(them.GetComponent<Interactable>(), "t_ev_dust"), Is.True);
            walk.Conversation.Finish();
            walk.Conversation.Choose("t_ev_dust.go");
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 3f && !(walk.Table is DustScreen)) yield return null;
            var table = walk.Table as DustScreen;
            Assert.That(table, Is.Not.Null, "the Dust table opened");
            Assert.That(table.IsOpen, Is.True);
            Assert.That(walk.Conversation.IsOpen, Is.False, "the conversation closed for it");
            Assert.That(g.Pc.Inventory.Tolls, Is.EqualTo(15), "the stake went in");
            Assert.That(save.Inventory.Tolls, Is.EqualTo(45), "and theirs");
            for (var i = 0; i < 3; i++) yield return null;   // (laid out)
            Assert.That(table.RollButton.resolvedStyle.height, Is.GreaterThanOrEqualTo(100f - 0.5f), "a tap target the HUD's size");
            Assert.That(table.BankButton.enabledInHierarchy, Is.False, "nothing to bank yet");
            // the player banks at 12 (or what wins it); their turns play out on the table, throw by throw
            var theirTurns = 0;
            while (Time.realtimeSinceStartup - t0 < 400f && !table.Game.Over)
            {
                if (table.TheirTurn) { theirTurns++; while (table.TheirTurn && Time.realtimeSinceStartup - t0 < 400f) yield return null; continue; }
                var s = table.Game;
                var me = s.Players[0];
                if (s.Run >= 12 || (s.Run > 0 && me.Score + s.Run >= s.Target && me.Score + s.Run > s.Players[1].Score)) BootTests.Press(table.BankButton);
                else BootTests.Press(table.RollButton);
                yield return null;
            }
            Assert.That(table.Game.Over, Is.True, "the game was decided");
            Assert.That(theirTurns, Is.GreaterThan(0), "they played their turns at the table");
            Assert.That(table.Settled, Is.True, "and it was paid");
            Assert.That(g.Pc.Inventory.Tolls, Is.EqualTo(table.Game.Winner == 0 ? 25 : 15), "the pot to the winner");
            Assert.That(save.Inventory.Tolls, Is.EqualTo(table.Game.Winner == 1 ? 55 : 45));
            Assert.That(g.Flag("dust_games"), Is.EqualTo(1.0));
            Assert.That(table.Result, Is.Not.Empty);
            Assert.That(table.LeaveButton.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex), "the table can be left");
            BootTests.Press(table.LeaveButton);
            yield return null;
            Assert.That(table.IsOpen, Is.False, "left");
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 5f && walk.Busy) yield return null;
            Assert.That(walk.Busy, Is.False, "back to the walkabout");
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator MovesTitleCardsNextConversationsAndMemories()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return Quiet(walk);

            // goto: across Shale to a named spawn, ten minutes on
            var east = boot.Stage.Marker("shale", "spawn", "east");
            Assert.That(east, Is.Not.Null, "Shale's east spawn stands");
            var before = boot.Stage.Clock.Minutes;
            var panel = Say(walk, Tree("t_ev_goto", "Off you go.", "[{\"event\":\"goto\",\"data\":{\"location\":\"shale\",\"spawn\":\"east\",\"minutes\":10}}]"));
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 5f && walk.LastMove == null) yield return null;
            Assert.That(panel.IsOpen, Is.False, "the conversation closed for the move");
            Assert.That(walk.LastMove, Is.Not.Null, "the move began");
            Assert.That(walk.LastMove.Place, Is.EqualTo("shale"));
            Assert.That(walk.LastMove.Via, Is.EqualTo("map"));
            yield return null;
            while (Time.realtimeSinceStartup - t0 < 120f && (!walk.Placed || !walk.Ready)) yield return null;
            Assert.That(walk.Placed && walk.Ready, Is.True, "set down again");
            Assert.That(Flat(walk.Walker.transform.position, east.transform.position), Is.LessThan(2.5f), "at the spawn the move named");
            Assert.That(boot.Stage.Clock.Minutes - before, Is.InRange(10.0, 40.0), "the move's minutes passed");
            Assert.That(walk.Game.LocationId, Is.EqualTo("shale"));
            yield return Quiet(walk);

            // goto: to a map that is another place's own (the overpass is the Rust Dogs' place)
            // with a talk asked for beside it, as the story asks: it opens at the far end, once the player stands there (V121)
            Tree("t_ev_there", "There.", "[]");
            var far = Say(walk, Tree("t_ev_goto2", "Further.", "[{\"event\":\"goto\",\"data\":{\"location\":\"overpass\",\"spawn\":\"from_shale\"}},{\"event\":\"dialogue\",\"data\":{\"tree\":\"t_ev_there\",\"name\":\"The far end\"}}]"));
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 5f && walk.LastMove.Map.Id != "overpass") yield return null;
            Assert.That(walk.LastMove.Place, Is.EqualTo("rustdogs"));
            yield return null;
            while (Time.realtimeSinceStartup - t0 < 300f && !walk.Placed)
            {
                Assert.That(walk.Conversation != null && walk.Conversation.IsOpen, Is.False, "nothing is told before the player is there");
                Assert.That(walk.Busy, Is.True, "nor can anything else be begun");
                yield return null;
            }
            Assert.That(walk.Placed, Is.True, "set down");
            var t1 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t1 < 10f && (walk.Conversation == null || !walk.Conversation.IsOpen)) yield return null;
            Assert.That(walk.Conversation != null && walk.Conversation.IsOpen && walk.Conversation.View.Text == "There.", Is.True, "the talk opens there");
            yield return Quiet(walk);
            while (Time.realtimeSinceStartup - t0 < 300f && (!walk.Placed || !walk.Ready)) yield return null;
            Assert.That(walk.Placed && walk.Ready, Is.True, "set down at the overpass");
            var spawn = boot.Stage.Marker("rustdogs", "spawn", "from_shale");
            Assert.That(spawn, Is.Not.Null, "the overpass's spawn stands");
            Assert.That(Flat(walk.Walker.transform.position, spawn.transform.position), Is.LessThan(2.5f));
            yield return Wait(1f);
            Assert.That(walk.Game.LocationId, Is.EqualTo("rustdogs"), "the game is where the walker stands");
            Assert.That(walk.Game.Flags.ContainsKey("visited_overpass"), Is.True, "the map is visited");
            yield return Quiet(walk);

            // title: the card shows once the conversation has closed, and goes by itself
            Say(walk, Tree("t_ev_title", "A card.", "[{\"event\":\"title\",\"data\":{\"text\":\"PART T\\nTHE TEST\"}}]"));
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 3f && walk.Title == null) yield return null;
            Assert.That(walk.Title, Is.Not.Null, "the title card is up");
            Assert.That(walk.Title.IsOpen, Is.True);
            Assert.That(walk.Title.Text, Is.EqualTo("PART T\nTHE TEST"));
            var card = walk.Title;
            while (Time.realtimeSinceStartup - t0 < Walkabout.TitleSeconds + 4f && card.IsOpen) yield return null;
            Assert.That(card.IsOpen, Is.False, "the card went by itself");

            // someone spoken to while a card stands: it goes at once, not half behind the page, and comes again after the talk
            Say(walk, Tree("t_ev_title2", "Another card.", "[{\"event\":\"title\",\"data\":{\"text\":\"PART U\\nTHE OTHER\"}}]"));
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 5f && (walk.Title == null || !walk.Title.IsOpen)) yield return null;
            Assert.That(walk.Title != null && walk.Title.IsOpen, Is.True, "the second card is up");
            card = walk.Title;
            var over = walk.OpenTree(Tree("t_ev_over", "A word, now.", "[]"), "Test");
            for (var i = 0; i < 3; i++) yield return null;
            Assert.That(card.IsOpen, Is.False, "the card gave way to the talk");
            Assert.That(over.IsOpen, Is.True, "the talk stays");
            over.Choose("t_ev_over.go");
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 5f && (walk.Title == null || walk.Title == card)) yield return null;
            Assert.That(walk.Title != null && walk.Title.IsOpen, Is.True, "the card came again after it");
            card = walk.Title;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < Walkabout.TitleSeconds + 4f && card.IsOpen) yield return null;

            // dialogue: the next tree opens once the first has closed
            Tree("t_ev_next", "The second word.", "[]");
            var first = Say(walk, Tree("t_ev_dialogue", "The first word.", "[{\"event\":\"dialogue\",\"data\":{\"tree\":\"t_ev_next\",\"name\":\"The gate\"}}]"));
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 3f && (walk.Conversation == null || walk.Conversation == first)) yield return null;
            Assert.That(first.IsOpen, Is.False, "the first conversation closed");
            Assert.That(walk.Conversation, Is.Not.SameAs(first));
            Assert.That(walk.Conversation.IsOpen, Is.True, "the next is open");
            Assert.That(walk.Conversation.View.Text, Is.EqualTo("The second word."));
            walk.Conversation.Choose("t_ev_next.go");
            yield return null;
            Assert.That(walk.Conversation.IsOpen, Is.False);

            // reverie: the picture turns cold while the memory plays, and comes back after
            Tree("t_ev_memory", "A summer, long ago.", "[]");
            Say(walk, Tree("t_ev_reverie", "Remember.", "[{\"event\":\"reverie\",\"data\":{\"tree\":\"t_ev_memory\",\"name\":\"A Summer\"}}]"));
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 3f && !walk.InReverie) yield return null;
            Assert.That(walk.InReverie, Is.True, "a memory is playing");
            var memory = walk.Conversation;
            Assert.That(memory.IsOpen && memory.Reverie, Is.True, "the memory's page is open, cold");
            Assert.That(memory.View.Text, Is.EqualTo("A summer, long ago."));
            yield return Wait(walk.Reverie.FadeSeconds + 0.5f);
            Assert.That(walk.Reverie.Weight, Is.EqualTo(1f).Within(0.01f), "the picture has gone cold");
            Assert.That(walk.Reverie.Volume.enabled, Is.True);
            memory.Choose("t_ev_memory.go");
            yield return Wait(walk.Reverie.FadeSeconds + 0.5f);
            Assert.That(walk.InReverie, Is.False);
            Assert.That(walk.Reverie.Weight, Is.EqualTo(0f).Within(0.01f), "the picture came back");
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator TheCombatEventFightsWhoeverHasTurned()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return Quiet(walk);
            var them = Nearest(walk);
            Assert.That(them, Is.Not.Null, "someone stands near");
            // they turn once a word sets a flag (the content's hostileIf), and the event takes up the fight
            _hostileIf.Add((them.Def, them.Def.HostileIf));
            them.Def.HostileIf = JObject.Parse("{\"flag\":\"t_ev_turned\"}");
            Say(walk, Tree("t_ev_combat", "That does it.", "[{\"set\":\"t_ev_turned\"},{\"event\":\"combat\"}]"));
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 10f && !walk.Combat.Active) yield return null;
            Assert.That(walk.Combat.Active, Is.True, "the fight started");
            Assert.That(walk.Combat.Enemies, Does.Contain(them.Def.Id), "with whoever turned");
            Assert.That(walk.Combat.Bout, Is.Null, "a real fight");
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator AFightIsWithThePersonTalkedTo()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return Quiet(walk);
            var them = Nearest(walk);
            Assert.That(them, Is.Not.Null, "someone stands near");
            Tree("t_ev_fight", "Step outside.", "[{\"event\":\"fight\"}]");
            Assert.That(walk.OpenConversation(them.GetComponent<Interactable>(), "t_ev_fight"), Is.True, "talking to them");
            walk.Conversation.Finish();
            walk.Conversation.Choose("t_ev_fight.go");
            Assert.That(walk.Game.Npcs.TryGetValue(them.Def.Id, out var save) && save.Hostile == true, Is.True, "they turned on the player");
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 10f && !walk.Combat.Active) yield return null;
            Assert.That(walk.Conversation.IsOpen, Is.False, "the conversation closed for it");
            Assert.That(walk.Combat.Active, Is.True, "the fight started");
            Assert.That(walk.Combat.Enemies, Does.Contain(them.Def.Id), "with them");
            Assert.That(walk.Combat.Bout, Is.Null, "a real fight");
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator APitBoutEndsWithBothStandingAndPaysByItsTerms()
        {
            Bootstrap boot = null;
            yield return Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return Quiet(walk);
            var them = Nearest(walk);
            Assert.That(them, Is.Not.Null, "someone stands near");
            var id = them.Def.Id;
            // (a short bout: they come in nearly spent)
            if (!walk.Game.Npcs.TryGetValue(id, out var save)) walk.Game.Npcs[id] = save = new NpcSave();
            save.Hp = 2;
            Tree("t_ev_pit", "Fists only.", "[{\"event\":\"fight\",\"data\":{\"pit\":{\"win\":[{\"set\":\"t_ev_pit_won\"}],\"lose\":[{\"set\":\"t_ev_pit_lost\"}]}}}]");
            Assert.That(walk.OpenConversation(them.GetComponent<Interactable>(), "t_ev_pit"), Is.True, "talking to them");
            walk.Conversation.Finish();
            walk.Conversation.Choose("t_ev_pit.go");
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 10f && !walk.Combat.Active) yield return null;
            Assert.That(walk.Combat.Active, Is.True, "the bout started");
            Assert.That(walk.Combat.Bout, Is.Not.Null, "a pit bout");
            Assert.That(walk.Combat.Enemies, Is.EqualTo(new[] { id }), "the two of them alone");
            Assert.That(walk.Combat.Allies, Is.EqualTo(new[] { "pc" }));
            Assert.That(save.Hostile, Is.Not.True, "a bout does not make an enemy");
            var defeated = false;
            walk.Defeated += () => defeated = true;
            // (their portrait was asked as the talk opened, a frame before the bout: once it is drawn they must still move out of sight)
            int frames = 0, frozen = 0;
            var watch = walk.StartCoroutine(Frozen());
            IEnumerator Frozen()
            {
                while (walk.Combat.Active)
                {
                    frames++;
                    if (them != null && them.Animator != null && them.Animator.cullingMode == AnimatorCullingMode.CullCompletely) frozen++;
                    yield return null;
                }
            }
            while (Time.realtimeSinceStartup - t0 < 600f && walk.Combat.Active)
            {
                if (walk.Combat.PlayersTurn) yield return walk.Combat.PlayerTurnByAi();
                yield return null;
            }
            Assert.That(walk.Combat.Active, Is.False, "the bout ended");
            walk.StopCoroutine(watch);
            Assert.That(frozen, Is.EqualTo(0), $"their Animator stood still out of sight in {frozen} of the bout's {frames} frames");
            while (Time.realtimeSinceStartup - t0 < 620f && walk.Combat.HudUp) yield return null;
            Assert.That(new[] { "won", "lost", "called" }, Does.Contain(walk.Combat.LastBout), "the bout came to an end of its own");
            Assert.That(defeated, Is.False, "a bout lost is not the game lost");
            Assert.That(walk.Begun && walk.Walker != null, Is.True, "the game goes on");
            Assert.That(walk.Game.Npcs[id].Dead, Is.Not.True, "nobody dies in the pit");
            Assert.That(walk.Game.Npcs[id].Hp, Is.GreaterThanOrEqualTo(1), "they are back on their feet");
            Assert.That(walk.Game.Pc.Sheet.Hp, Is.GreaterThanOrEqualTo(1), "so is the player");
            if (walk.Combat.LastBout == "won") Assert.That(walk.Game.Flags.ContainsKey("t_ev_pit_won") && !walk.Game.Flags.ContainsKey("t_ev_pit_lost"), Is.True, "a win pays the win's terms");
            if (walk.Combat.LastBout == "lost") Assert.That(walk.Game.Flags.ContainsKey("t_ev_pit_lost") && !walk.Game.Flags.ContainsKey("t_ev_pit_won"), Is.True, "a loss pays the loss's");
            Debug.Log($"ContentEventsTests: the bout ended {walk.Combat.LastBout}; them {walk.Game.Npcs[id].Hp} hp, the player {walk.Game.Pc.Sheet.Hp}");
        }
    }
}
