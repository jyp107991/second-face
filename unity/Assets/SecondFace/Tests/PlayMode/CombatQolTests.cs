using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core.Combat;
using SecondFace.Core.Content;
using SecondFace.Core.Dialogue;
using SecondFace.Core.Inventory;
using SecondFace.Core.Save;
using SecondFace.Core.Stats;
using SecondFace.Game;
using SecondFace.Game.Play;
using SecondFace.Game.UI;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SecondFace.Tests
{
    /// <summary>
    /// The fight's presentation and QoL (COMBAT.md B1–B11, A9) at Shale as the phone plays it, in a fight started the way
    /// the content starts one (a word sets a flag that turns the nearest person hostile, the content's <c>combat</c>
    /// event): on the player's turn the reachable bands are on the ground, the turn order shows the fighters, a tap on the
    /// ground previews the walk (its path, its card, the AP it spends) and shields stand where cover is; an enemy's held
    /// shot is drawn and marked, an eye marks whoever would see the previewed point, intents are worked out; a walk nobody
    /// saw is undone with the button (the body back, the AP back); a tap on the enemy opens the radial and the shot card
    /// with its reasons; a throw is aimed with its footprint and put away; an attack floats its number; end turn asks
    /// again while AP are left; with skip on, the other side's turn plays without the camera framing it.
    /// </summary>
    public class CombatQolTests
    {
        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            foreach (var id in _trees) Registry.Dialogues.Remove(id);
            _trees.Clear();
            foreach (var (def, cond) in _hostileIf) def.HostileIf = cond;
            _hostileIf.Clear();
            foreach (var (def, tree) in _dialogue) def.Dialogue = tree;
            _dialogue.Clear();
            Combat.Pace = null;
            yield return BootTests.Clear();
        }

        private readonly List<string> _trees = new();
        private readonly List<(SecondFace.Core.Npc.NpcDef Def, JObject Cond)> _hostileIf = new();
        private readonly List<(SecondFace.Core.Npc.NpcDef Def, string Tree)> _dialogue = new();

        private static string SavesDir => Path.Combine(Application.temporaryCachePath, "combat-qol-saves");

        private static IEnumerator Wait(float seconds) { var t = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t < seconds) yield return null; }
        private static float Flat(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }

        /// <summary>A new game at Shale, from the title through creation, until the walker stands on the NavMesh.</summary>
        private static IEnumerator Boot(System.Action<Bootstrap> done)
        {
            if (Directory.Exists(SavesDir)) Directory.Delete(SavesDir, true);
            Bootstrap.MakeSession = () => new Session(new DirectoryBackend(SavesDir));
            Walkabout.StartAt = "shale";
            if (Object.FindAnyObjectByType<Bootstrap>() != null) yield return BootTests.Clear();
            SceneManager.LoadScene("Boot");
            yield return null;
            var boot = Object.FindAnyObjectByType<Bootstrap>();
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

        /// <summary>For the animation package's tests (CombatMotionPlayTests): the same boot, fight and turn.</summary>
        internal static IEnumerator BootAt(System.Action<Bootstrap> done) => Boot(done);
        internal IEnumerator FightNearest(Walkabout walk, System.Action<Townsperson> done) => Fight(walk, done);
        internal static IEnumerator MyTurnOf(Walkabout walk) => MyTurn(walk);

        /// <summary>Whatever conversation the moment brought closed first.</summary>
        private static IEnumerator Quiet(Walkabout walk)
        {
            for (var i = 0; i < 3; i++)
            {
                if (walk.Conversation != null && walk.Conversation.IsOpen) walk.Conversation.Close();
                yield return null;
            }
        }

        /// <summary>The townsperson standing nearest the walker (a placed person of the content, not travelling with them).</summary>
        private static Townsperson Nearest(Walkabout walk)
        {
            var at = walk.Walker.transform.position;
            return walk.People.StandingPeople
                .Where(p => p.Def != null && !p.Inside && p.GetComponent<Interactable>() != null && !walk.Game.World.Party.Contains(p.Def.Id) && p.Agent != null && p.Agent.enabled)
                .OrderBy(p => Flat(p.transform.position, at)).FirstOrDefault();
        }

        /// <summary>The player armed for the test (a pistol loaded, rounds to spare, a frag and a patch kit in the pack).</summary>
        private static void Arm(Walkabout walk)
        {
            var inv = walk.Game.Pc.Inventory;
            Inv.AddItem(inv, Inv.MakeItem("w_pistol9"));
            Inv.Equip(inv, inv.Items.FindIndex(i => i.Def == "w_pistol9"));
            Inv.AddItem(inv, Inv.MakeItem("a_9mm", 40));
            Inv.Reload(inv);
            Inv.AddItem(inv, Inv.MakeItem("w_frag", 1));
            Inv.AddItem(inv, Inv.MakeItem("c_knitkit", 1));
            Inv.SyncGear(walk.Game.Pc.Sheet, inv);
        }

        /// <summary>A fight with the nearest person, started as the content starts one (a word, the combat event): the
        /// player's side moves first.</summary>
        private IEnumerator Fight(Walkabout walk, System.Action<Townsperson> done)
        {
            yield return Quiet(walk);
            Arm(walk);
            var them = Nearest(walk);
            Assert.That(them, Is.Not.Null, "someone stands near");
            _hostileIf.Add((them.Def, them.Def.HostileIf));
            them.Def.HostileIf = JObject.Parse("{\"flag\":\"t_qol_turned\"}");
            const string tree = "t_qol_combat";
            Registry.Dialogues[tree] = new DialogueDef
            {
                Id = tree,
                Start = new List<StartDef> { new() { Node = "n" } },
                Nodes = new Dictionary<string, NodeDef>
                {
                    ["n"] = new()
                    {
                        Speaker = "narrator", Text = "That does it.",
                        Options = new List<OptionDef> { new() { Id = tree + ".go", Text = "Go on.", Effects = JArray.Parse("[{\"set\":\"t_qol_turned\"},{\"event\":\"combat\"}]"), Exit = true } },
                    },
                },
            };
            _trees.Add(tree);
            var panel = walk.OpenTree(tree, "Test");
            Assert.That(panel, Is.Not.Null, "the word opened");
            panel.Finish();
            panel.Choose(tree + ".go");
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 10f && !walk.Combat.Active) yield return null;
            Assert.That(walk.Combat.Active, Is.True, "the fight started");
            done(them);
        }

        /// <summary>Until it is the player's own turn and nothing is playing (a companion's turn played by the AI).</summary>
        private static IEnumerator MyTurn(Walkabout walk, float limit = 300f)
        {
            var c = walk.Combat;
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < limit && c.Active)
            {
                if (c.PlayersTurn && c.Acting != null && c.Acting.C.IsPlayer) yield break;
                if (c.PlayersTurn) yield return c.PlayerTurnByAi();
                yield return null;
            }
            Assert.That(c.Active && c.PlayersTurn && c.Acting.C.IsPlayer, Is.True, "the player's turn came");
        }

        /// <summary>Until the step under way is played out (the turn waits for a choice again, or has moved on).</summary>
        private static IEnumerator Played(Combat c, BattleUnit me, float limit = 30f)
        {
            var t0 = Time.realtimeSinceStartup;
            yield return null;
            while (Time.realtimeSinceStartup - t0 < limit && c.Active && !(c.PlayersTurn && c.Acting == me) && c.Battle.Current == me) yield return null;
        }

        /// <summary>A point of the battle's (its world terms) on the ground in Unity's (since the floating origin they differ by the
        /// world's offset, MRC §19.1: taken as Unity's the point stood 15 km off in Shale, and the walk's preview found no way).</summary>
        private static Vector3 Ground(BattleUnit me, Combat c, double x, double z)
        {
            var y = c.BodyOf(me).position.y;
            var u = SecondFace.Game.World.WorldOrigin.ToUnity(x, y, z);
            return NavMesh.SamplePosition(u, out var hit, 2f, NavMesh.AllAreas) ? hit.position : u;
        }

        // ---- the fight's camera (ruled 2026-11-28): the live camera and the followed on the screen -------------------
        // (until then these tests read the director's framing and the rig's pitch only: a conversation's camera that held the
        // screen through a whole fight, the fighters off it, passed them)

        /// <summary>The live camera's name, read from the Cinemachine brain (the tests do not reference Cinemachine).</summary>
        internal static string Live(Camera cam)
        {
            var brain = cam != null ? cam.GetComponents<MonoBehaviour>().FirstOrDefault(m => m != null && m.GetType().Name == "CinemachineBrain") : null;
            var v = brain != null ? brain.GetType().GetProperty("ActiveVirtualCamera")?.GetValue(brain) : null;
            return v != null ? (string)v.GetType().GetProperty("Name")?.GetValue(v) : null;
        }

        /// <summary>The rig's own camera's name (the game's view).</summary>
        /// <summary>The brain's blend now (by reflection, as <see cref="Live"/>): whether one is under way, its target (the incoming
        /// camera: what <see cref="Live"/> reads during a blend) and its length in seconds.</summary>
        internal static (bool Blending, string To, float Duration) BlendNow(Camera cam)
        {
            var brain = cam != null ? cam.GetComponents<MonoBehaviour>().FirstOrDefault(m => m != null && m.GetType().Name == "CinemachineBrain") : null;
            if (brain == null || !(bool)(brain.GetType().GetProperty("IsBlending")?.GetValue(brain) ?? false)) return (false, null, 0f);
            var blend = brain.GetType().GetProperty("ActiveBlend")?.GetValue(brain);
            if (blend == null) return (false, null, 0f);
            var to = blend.GetType().GetField("CamB")?.GetValue(blend);
            var name = to != null ? (string)to.GetType().GetProperty("Name")?.GetValue(to) : null;
            return (true, name, (float)(blend.GetType().GetField("Duration")?.GetValue(blend) ?? 0f));
        }

        /// <summary>(H6 (b), ruled 2026-12-04) The brain each frame, read after every LateUpdate (order 32000, after the brain's own at 100)
        /// for the first 60 frames: the frame's time and unscaled time, whether it blends, the blend's time in it and its length, its two
        /// cameras, the live camera, the default blend, and the outgoing camera's place against the player's (by reflection, as
        /// <see cref="Live"/>).</summary>
        [DefaultExecutionOrder(32000)]
        private sealed class BrainFrames : MonoBehaviour
        {
            public Camera Cam; public Transform Player; public int From; public readonly List<string> Lines = new();
            private void LateUpdate() { if (Lines.Count < 60) Lines.Add(Line("", Cam, Player, From)); }
            private static object Val(object o, string n)
            {
                if (o == null) return null;
                var t = o.GetType(); var f = t.GetField(n); if (f != null) return f.GetValue(o);
                var p = t.GetProperty(n); return p != null ? p.GetValue(o) : null;
            }
            private static string N(object c) => c == null ? "none" : c is Object uo && uo == null ? "(destroyed)" : Val(c, "Name") as string ?? c.GetType().Name;
            public static string Line(string tag, Camera cam, Transform player, int from)
            {
                var s = $"{tag}f{Time.frameCount} (+{Time.frameCount - from}) dt {Time.deltaTime * 1000f:0.0} ms, unscaled {Time.unscaledDeltaTime * 1000f:0.0} ms";
                var brain = cam != null ? cam.GetComponents<MonoBehaviour>().FirstOrDefault(m => m != null && m.GetType().Name == "CinemachineBrain") : null;
                if (brain == null) return s + "; no brain";
                try
                {
                    var bl = Val(brain, "ActiveBlend"); var db = Val(brain, "DefaultBlend");
                    s += $"; blending {Val(brain, "IsBlending")}";
                    if (bl != null) s += $" {Val(bl, "TimeInBlend")}/{Val(bl, "Duration")} s, {N(Val(bl, "CamA"))} -> {N(Val(bl, "CamB"))}";
                    s += $"; live {Live(cam)}; default {Val(db, "Style")} {Val(db, "Time")} s";
                    if (bl != null && Val(bl, "CamA") is Component ca && ca != null && player != null) s += $"; CamA less the player {ca.transform.position - player.position:F2}";
                }
                catch (System.Exception ex) { s += $"; unreadable: {ex.GetType().Name}"; }
                return s;
            }
        }

        internal static string RigCamera(Walkabout walk) => (typeof(OrbitRig).GetProperty("Virtual")?.GetValue(walk.Rig) as Component)?.name;

        /// <summary>A body's chest on the screen.</summary>
        internal static bool OnScreen(Camera cam, Transform t)
        {
            var v = cam.WorldToViewportPoint(t.position + Vector3.up);
            return v.z > 0f && v.x >= 0f && v.x <= 1f && v.y >= 0f && v.y <= 1f;
        }

        /// <summary>A tree of the test's own: one line and one way out, with these effects.</summary>
        private string Tree(string id, string effects)
        {
            Registry.Dialogues[id] = new DialogueDef
            {
                Id = id,
                Start = new List<StartDef> { new() { Node = "n" } },
                Nodes = new Dictionary<string, NodeDef>
                {
                    ["n"] = new()
                    {
                        Speaker = "narrator", Text = "Well.",
                        Options = new List<OptionDef> { new() { Id = id + ".go", Text = "Go on.", Effects = JArray.Parse(effects), Exit = true } },
                    },
                },
            };
            _trees.Add(id);
            return id;
        }

        /// <summary>Every frame of a fight from its first until it is over (the player's turns played by the AI), within a limit:
        /// how many frames a conversation was open, the live camera was not the rig's, the followed was off the screen while the
        /// rig's focus was on them (within 0.5 m), and a conversation's camera stood past its blend out. A frame counts only while the
        /// fight is still on when it is sampled: the frame it ends in is not the fight's (a tree asked for mid-fight opens in it, once it
        /// is over, as ruled 2026-11-28; counted, it read as a conversation open during the fight). The followed is judged on the
        /// screen once the rig has settled on them after the director turned to them (<see cref="SettleSeconds"/>): until then the
        /// camera pans to them, as any game's does.</summary>
        /// <summary>The rig's settle on a new focus: its focus eases there by SmoothDamp over smoothTime = FocusSeconds / 2 (OrbitRig's
        /// own, at least 0.02 s), a critically damped spring (omega = 2 / smoothTime) whose residual after a step is (1 + omega t) e^(-omega t);
        /// it is within 2 % at omega t = 5.834, so 2.92 smoothTimes (0.66 s at the fight's base 0.45 s and pace 1). Ruled 2026-11-28: the
        /// frames a fighter is off the screen within it are the camera's pan to them (u11: 2 frames, 0 and 1 after a switch).</summary>
        internal static float SettleSeconds(OrbitRig rig) => 2.917f * Mathf.Max(0.02f, rig.FocusSeconds * 0.5f);

        private static IEnumerator Watched(Walkabout walk, Camera cam, int[] n, List<string> first, float limit, System.Action<int> atFrame = null)
        {
            var c = walk.Combat; var rig = RigCamera(walk);
            var running = true;
            IEnumerator Play() { while (c.Active && running) { if (c.PlayersTurn) yield return c.PlayerTurnByAi(); yield return null; } }
            var co = walk.StartCoroutine(Play());
            var t0 = Time.realtimeSinceStartup; var g0 = Time.time; var f = 0;   // (the blend runs on the game's time: a slow machine's frames pass less of it)
            Transform folWas = null; var folSince = 0f;
            try
            {
                while (c.Active && Time.realtimeSinceStartup - t0 < limit)
                {
                    yield return null;
                    if (!c.Active) break;   // (the fight ended in this frame: not one of its frames)
                    f++; n[0]++;
                    atFrame?.Invoke(f);
                    var open = walk.Conversation != null && walk.Conversation.IsOpen;
                    var live = Live(cam);
                    if (open) n[1]++;
                    if (live != rig) n[2]++;
                    var fol = c.CameraDirector != null ? c.CameraDirector.Following : null;
                    if (fol != folWas) { folWas = fol; folSince = Time.time; }
                    if (fol != null && Time.time - folSince >= SettleSeconds(walk.Rig) && walk.Rig.Focus is { } fc && new Vector2(fc.x - fol.position.x, fc.z - fol.position.z).magnitude < 0.5f && !OnScreen(cam, fol)) n[3]++;
                    // (told to go before the fight's first frame, and gone once its own blend is out: counted from when it was told, a slow machine's frames being long)
                    var shot = Object.FindAnyObjectByType<ConversationCamera>();
                    if (shot != null && (shot.EndedAt < 0f || Time.time - shot.EndedAt > ConversationCamera.Blend + 0.1f + 2f * Time.maximumDeltaTime))
                    {
                        n[4]++;
                        if (n[4] <= 2) first.Add($"f{f}: {Time.time - g0:0.00} s into the fight a conversation's camera, {(shot.EndedAt < 0f ? "never told to go" : $"told to go {Time.time - shot.EndedAt:0.00} s ago")}, a frame {Time.deltaTime:0.000} s");
                    }
                    if (first.Count < 3 && (open || live != rig)) first.Add($"f{f}: conversation {(open ? "open" : "closed")}, live {live ?? "-"}");
                }
            }
            finally { running = false; if (co != null) walk.StopCoroutine(co); }
        }

        /// <summary>The fight's camera from a fight's first turn, and a talk asked for with the fight waits for its end (ruled
        /// 2026-11-28): a word with a person comes to blows and, in the same choice, asks a bystander and the fighter to come and
        /// talk. The fight is framed by the rig's camera from its first frame, the followed on the screen, and no conversation opens
        /// while it is on, nor a tree the world asks for mid-fight (the content's dialogue event); once it is over the tree opens,
        /// then the bystander's talk (they stand, alive, not turned), and the fighter's is dropped (they turned).</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator AFightFromAWordHasTheFightsCameraAndATalkAskedForWaitsForItsEnd()
        {
            Bootstrap boot = null;
            yield return Boot(x => boot = x);
            var walk = boot.Walkabout; var cam = boot.Stage.Camera; var g = walk.Game; var c = walk.Combat;
            yield return Quiet(walk);
            Arm(walk);
            var them = Nearest(walk);
            Assert.That(them, Is.Not.Null, "someone stands near");
            var at = walk.Walker.transform.position;
            var by = walk.People.StandingPeople
                .Where(p => p != them && p.Def != null && !p.Inside && p.GetComponent<Interactable>() != null && !g.World.Party.Contains(p.Def.Id)
                            && p.Placement?.Dialogue == null && !Combat.Hostile(g, p) && Flat(p.transform.position, at) < 25f)
                .OrderBy(p => Flat(p.transform.position, at)).FirstOrDefault();
            Assert.That(by, Is.Not.Null, "a bystander stands near");
            _hostileIf.Add((them.Def, them.Def.HostileIf));
            them.Def.HostileIf = JObject.Parse("{\"flag\":\"t_qol_turned\"}");
            if (!g.Npcs.TryGetValue(them.Def.Id, out var save)) g.Npcs[them.Def.Id] = save = new SecondFace.Core.State.NpcSave();
            save.Hp = 1;   // (a short fight)
            _dialogue.Add((by.Def, by.Def.Dialogue));
            by.Def.Dialogue = Tree("t_qol_after", "[]");
            var word = Tree("t_qol_word", $"[{{\"set\":\"t_qol_turned\"}},{{\"event\":\"talk\",\"data\":{{\"npc\":\"{by.Def.Id}\"}}}},{{\"event\":\"talk\",\"data\":{{\"npc\":\"{them.Def.Id}\"}}}},{{\"event\":\"combat\"}}]");
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex(System.Text.RegularExpressions.Regex.Escape(them.Def.Id) + "'s talk dropped"));
            Assert.That(walk.OpenConversation(them.GetComponent<Interactable>(), word), Is.True, "the word opened, face to face");
            yield return null;
            Assert.That(Object.FindAnyObjectByType<ConversationCamera>(), Is.Not.Null, "with the conversation's camera");
            walk.Conversation.Finish();
            walk.Conversation.Choose(word + ".go");
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 10f && !c.Active) yield return null;
            Assert.That(c.Active, Is.True, "the fight started");
            var n = new int[5]; var first = new List<string>();
            // a tree the world asks for mid-fight (the content's dialogue event, through the walkabout's own handler)
            var later = Tree("t_qol_later", "[]");
            var onEvent = typeof(Walkabout).GetMethod("OnEvent", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.That(onEvent, Is.Not.Null, "the walkabout's event handler");
            var asked = -1;
            yield return Watched(walk, cam, n, first, 600f, f => { if (f == 30 && c.Active) { asked = f; onEvent.Invoke(walk, new object[] { "dialogue", JToken.Parse($"{{\"tree\":\"{later}\",\"name\":\"Test\"}}") }); } });
            Assert.That(asked, Is.EqualTo(30), "the tree asked for in the fight's 30th frame");
            Debug.Log($"CombatQolTests: a fight from a word: {n[0]} frames, a conversation open {n[1]}, the live camera not the rig's {n[2]}, the followed off the screen under the rig's focus {n[3]}, a conversation's camera past its blend {n[4]}; {string.Join("; ", first)}");
            Assert.That(c.Active, Is.False, "the fight ended within the limit");
            Assert.That(n[1], Is.Zero, "no conversation open during the fight");
            Assert.That(n[2], Is.Zero, $"the live camera the rig's from the fight's first frame ({string.Join("; ", first)})");
            Assert.That(n[3], Is.Zero, "the followed on the screen whenever the rig's focus is on them, once the rig has settled on them");
            Assert.That(n[4], Is.Zero, $"no conversation's camera past its blend out ({string.Join("; ", first)})");
            // after it: the tree the world asked for opens first (it waits for nobody's walk)
            var treeOpened = false;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 10f && !treeOpened)
            {
                treeOpened = walk.Conversation != null && walk.Conversation.IsOpen && walk.Conversation.View != null && walk.Conversation.View.Options.Any(o => o.Id == later + ".go");
                yield return null;
            }
            Assert.That(treeOpened, Is.True, "the tree asked for mid-fight opened after it");
            walk.Conversation.Close();
            // then the bystander's talk opens, the fighter's is dropped
            ConversationCamera shots = null;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 45f && shots == null)
            {
                if (walk.Conversation != null && walk.Conversation.IsOpen) shots = Object.FindAnyObjectByType<ConversationCamera>();
                yield return null;
            }
            Assert.That(shots, Is.Not.Null, "a conversation opened after the fight");
            Assert.That(shots.Other, Is.Not.Null);
            Assert.That(shots.Other.GetComponentInParent<Townsperson>()?.Def?.Id, Is.EqualTo(by.Def.Id), "with the bystander, who asked to talk");
            yield return Quiet(walk);
            yield return Wait(2f);
        }

        /// <summary>A fight that begins while a conversation is open closes it first and the rig's camera takes the view (ruled
        /// 2026-11-28, as a choice's AfterTalk does): from the fight's first frame the live camera is the rig's, the conversation's
        /// camera is gone once its blend is out, and the player is on the screen at their first turn.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator AFightBegunWithAConversationOpenClosesItAndTakesTheView()
        {
            Bootstrap boot = null;
            yield return Boot(x => boot = x);
            var walk = boot.Walkabout; var cam = boot.Stage.Camera; var g = walk.Game; var c = walk.Combat;
            yield return Quiet(walk);
            Arm(walk);
            var them = Nearest(walk);
            Assert.That(them, Is.Not.Null, "someone stands near");
            var talk = Tree("t_qol_open", "[]");
            Assert.That(walk.OpenConversation(them.GetComponent<Interactable>(), talk), Is.True, "a conversation open");
            yield return Wait(ConversationCamera.Blend + 0.2f);
            Assert.That(Live(cam), Is.Not.EqualTo(RigCamera(walk)), "the conversation's camera live (else this set-up proves nothing)");
            // (relaunch 52, ruled: the fight starts exactly once; the conversation closed inside its set-up re-entered the hostility
            // check and started a second fight, r52f: two rosters and two "Combat!")
            var rosters = 0; var starts = 0;
            void Count(string m, string st, LogType t)
            {
                if (m.StartsWith("Combat: ") && m.Contains("(you, hp ")) rosters++;
                if (m == "Combat log: Combat!") starts++;
            }
            Application.logMessageReceived += Count;
            // (H6 (b), ruled 2026-12-04) the brain each frame from the Begin, in every failure message below, with the state at the check
            var frames = new GameObject("brain frames").AddComponent<BrainFrames>();
            frames.Cam = cam; frames.Player = walk.Walker.transform; frames.From = Time.frameCount;
            string Rec() => "\n" + BrainFrames.Line("at the check: ", cam, walk.Walker.transform, frames.From)
                + "\nthe brain after each frame's LateUpdate from the Begin (H6 (b)):\n" + string.Join("\n", frames.Lines);
            try
            {
                var began = Time.time;   // (the frame the fight begins and the conversation's camera hands over)
                Assert.That(c.Begin(them), Is.True, "the fight begun" + Rec());
                Assert.That(walk.Conversation == null || !walk.Conversation.IsOpen, Is.True, "the conversation closed as the fight began" + Rec());
                yield return null;
                Assert.That(Live(cam), Is.EqualTo(RigCamera(walk)), "the rig's camera live from the fight's first frame" + Rec());
                // the fight's view eases in, as the overhead rule allows (ruled 2026-11-28; no cut asserted): from the next frame the brain
                // blends with the rig's camera as its target, and the blend is over by its own time and one frame
                var ease = BlendNow(cam);
                Assert.That(ease.Blending, Is.True, "the brain blending toward the fight's view from the next frame" + Rec());
                Assert.That(ease.To, Is.EqualTo(RigCamera(walk)), "the blend's target the rig's camera" + Rec());
                Assert.That(ease.Duration, Is.GreaterThan(0f), "a blend with a length" + Rec());
                while (Time.time - began < ease.Duration) yield return null;
                yield return null;
                Assert.That(BlendNow(cam).Blending, Is.False, $"the blend over by its own time ({ease.Duration:0.00} s) and one frame" + Rec());
                yield return Wait(ConversationCamera.Blend + 0.3f);
                Assert.That(Object.FindAnyObjectByType<ConversationCamera>(), Is.Null, "the conversation's camera gone once its blend is out" + Rec());
                yield return MyTurn(walk);
                Assert.That(Live(cam), Is.EqualTo(RigCamera(walk)), "the rig's camera live at the player's first turn" + Rec());
                Assert.That(OnScreen(cam, c.BodyOf(c.Acting)), Is.True, "the player on the screen at their first turn" + Rec());
                Assert.That(rosters, Is.EqualTo(1), "the fight started once: one roster" + Rec());
                Assert.That(starts, Is.EqualTo(1), "the fight started once: one \"Combat!\"" + Rec());
            }
            finally { Application.logMessageReceived -= Count; if (frames != null) Object.Destroy(frames.gameObject); }
        }

        // ---- B1, B2, B4, B5, B6, B8 ---------------------------------------------------------------------------------

        [UnityTest, Timeout(1200000)]
        public IEnumerator APlayersTurnShowsTheBandsAPreviewItsCardTheMarksAndUndoesAnUnseenWalk()
        {
            Bootstrap boot = null;
            yield return Boot(x => boot = x);
            var walk = boot.Walkabout;
            Townsperson them = null;
            yield return Fight(walk, x => them = x);
            yield return MyTurn(walk);
            var c = walk.Combat; var b = c.Battle; var me = c.Acting;
            // the live camera the rig's and the player on the screen at their first turn (ruled 2026-11-28)
            Assert.That(Live(boot.Stage.Camera), Is.EqualTo(RigCamera(walk)), "the rig's camera live at the player's first turn");
            Assert.That(OnScreen(boot.Stage.Camera, c.BodyOf(me)), Is.True, "the player on the screen at their first turn");

            // ---- B1: the bands on the ground, worked out over frames ----
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 15f && !c.ReachReady) yield return null;
            Assert.That(c.ReachReady, Is.True, "the reachable area was worked out");
            Assert.That(c.Overlay.ReachShown, Is.True, "and drawn");
            Assert.That(c.Overlay.ActLines + c.Overlay.DashLines, Is.GreaterThan(0), "with a line where a band ends");
            Assert.That(c.Overlay.ReachVertices, Is.GreaterThan(10));
            Debug.Log($"CombatQolTests: reach {c.ReachMap.Points.Count} points, act {c.ReachMap.ActMetres:0.0} m, dash {c.ReachMap.DashMetres:0.0} m, {c.Overlay.ActLines}+{c.Overlay.DashLines} lines");

            // ---- B6: the turn order, with faces as they are drawn ----
            yield return Wait(1.5f);
            Assert.That(c.Hud.OrderShown, Is.EqualTo(b.Units.Count(u => u.InFight && !u.Surrendered)), "everyone in the order");
            Assert.That(c.Hud.Portraits, Is.GreaterThanOrEqualTo(1), "faces in it");

            // ---- B2: a walk previewed: its path, its card, the AP it would spend ----
            // (a point about 3.5 m off, inside the move-and-act band)
            var p = c.ReachMap.Points.Where(x => x.Act && x.Ap >= 1).OrderBy(x => System.Math.Abs(Tactics.Dist(x.X, x.Z, me.PX, me.PZ) - 3.5)).First();
            var at = Ground(me, c, p.X, p.Z);
            Assert.That(c.PreviewWalk(at), Is.True);
            yield return null;
            Assert.That(c.PreviewCard, Is.Not.Null);
            Assert.That(c.PreviewCard.Ok, Is.True, c.PreviewCard.Why);
            Assert.That(c.Overlay.PathShown, Is.True, "the path on the ground");
            Assert.That(c.Hud.PointShown, Is.True, "the card at its end");
            Assert.That(c.Hud.PointHeadline, Does.Contain(c.PreviewCard.Ap.ToString()), "with its AP");
            Assert.That(c.Hud.PipsSpent, Is.EqualTo(System.Math.Min(c.PreviewCard.Ap, me.C.Ap)), "the AP it spends lit");

            // ---- B4: shields where cover stands at a previewed point ----
            var covered = c.ReachMap.Points.FirstOrDefault(x => b.Geometry.CoverAround(x.X, x.Z).Count > 0);
            if (covered != null)
            {
                c.PreviewWalk(Ground(me, c, covered.X, covered.Z));
                yield return null;
                Assert.That(c.Hud.ShieldsShown, Is.GreaterThan(0), "a shield where the cover is");
            }
            else Debug.LogWarning("CombatQolTests: no cover within reach here; the shields were not looked at");

            // ---- B5: an enemy's held shot drawn and marked; an eye on whoever would see the previewed point; intents ----
            var foe = b.Units.First(u => u.Hostile && u.InFight);
            foe.C.Ap = CombatRules.MaxAp(foe.C);
            Assert.That(b.Overwatch(foe), Is.True, "they hold a shot");
            c.Redraw();
            // (the foe framed by the game's own camera first, as a tap on their portrait does, and on the screen before its marks are
            // judged: u34a caught the foe standing off the screen, viewport (1.22, 1.03), with nothing to draw a mark over; ruled 2026-12-02)
            c.CameraDirector.Look(c.BodyOf(foe));
            Vector3 FoeInView() { var cam = Camera.main; var fb = c.BodyOf(foe); return cam != null && fb != null ? cam.WorldToViewportPoint(fb.position + Vector3.up) : new Vector3(-1f, -1f, -1f); }
            bool InView(Vector3 v) => v.z > 0f && v.x >= 0f && v.x <= 1f && v.y >= 0f && v.y <= 1f;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 5f && !InView(FoeInView())) yield return null;
            Assert.That(InView(FoeInView()), Is.True, $"the precondition: the foe framed on the screen (viewport {FoeInView()})");
            var seen = c.ReachMap.Points.FirstOrDefault(x => b.SeesPoint(foe, x.X, x.Z));
            Assert.That(seen, Is.Not.Null, "somewhere in reach they see");
            c.PreviewWalk(Ground(me, c, seen.X, seen.Z));
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 5f && (c.Hud.Marks().Watching == 0 || c.Hud.Marks().Eyes == 0)) yield return null;
            Assert.That(c.Overlay.WatchesShown, Is.True, "their held shot on the ground");
            Assert.That(c.Hud.Marks().Watching, Is.GreaterThanOrEqualTo(1), "and marked over them");
            Assert.That(c.Hud.Marks().Eyes, Is.GreaterThanOrEqualTo(1), "an eye: they would see the point");
            Assert.That(c.PreviewCard.SeenBy, Is.GreaterThanOrEqualTo(1));
            var seenByUs = b.EnemiesOf(foe).Any(o => b.Sees(o, foe));
            if (Intents.Shown(b.Difficulty, foe, seenByUs))
            {
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 5f && !c.IntentsShown.ContainsKey(foe)) yield return null;
                Assert.That(c.IntentsShown.ContainsKey(foe), Is.True, "their intent worked out (shown at this difficulty)");
            }
            else Debug.LogWarning($"CombatQolTests: {foe.C.Name}'s intent is not shown here ({b.Difficulty.Id}, seen {seenByUs})");

            // ---- B8: a walk nobody saw (they are blinded) goes with a second tap, and is undone ----
            foreach (var h in b.Units.Where(u => u.Hostile)) Status.Add(h.C, Status.Blinded, 3);
            var start = c.BodyOf(me).position;
            var ap = me.C.Ap;
            var go = Ground(me, c, p.X, p.Z);
            // (its own precondition, ruled 2026-12-02: blinded, no hostile sees the walk's start or its end)
            var seeing = b.Units.Where(h => h.Hostile && h.InFight && (b.SeesPoint(h, me.PX, me.PZ) || b.SeesPoint(h, p.X, p.Z))).Select(h => h.C.Id).ToList();
            Assert.That(seeing, Is.Empty, "blinded, no hostile sees the walk's start or end (the precondition)");
            c.CancelPreview();
            Assert.That(c.PreviewCard, Is.Null, "nothing previewed");
            c.TapGround(go);
            Assert.That(c.PreviewCard, Is.Not.Null, "the first tap previews");
            c.TapGround(go);
            yield return Played(c, me);
            Assert.That(Flat(c.BodyOf(me).position, go), Is.LessThan(1.2f), "walked there");
            Assert.That(me.C.Ap, Is.LessThan(ap), "the walk's AP spent");
            Assert.That(c.UndoReady, Is.True, "nobody saw it: it can be undone");
            yield return null;
            BootTests.Press(c.Hud.ActionButton("undo"));
            yield return null;
            Assert.That(Flat(c.BodyOf(me).position, start), Is.LessThan(0.6f), "back where they stood");
            Assert.That(me.C.Ap, Is.EqualTo(ap), "the AP back");
            Assert.That(c.UndoReady, Is.False, "once");
            Assert.That(c.PlayersTurn, Is.True, "still their turn");
        }

        // ---- B3, B5, B7, A9 -------------------------------------------------------------------------------------

        [UnityTest, Timeout(1200000)]
        public IEnumerator TheShotCardListsItsReasonsAThrowShowsItsFootprintAndAHitFloatsItsNumber()
        {
            Bootstrap boot = null;
            yield return Boot(x => boot = x);
            var walk = boot.Walkabout;
            Townsperson them = null;
            yield return Fight(walk, x => them = x);
            yield return MyTurn(walk);
            var c = walk.Combat; var b = c.Battle; var me = c.Acting;
            // (its own precondition, ruled 2026-12-02 after u31, whose nearest person was out of sight: the test ended inconclusive): the
            // nearest foe the player has a shot at from where they stand; else the cheapest spot on the ground the player walks to with the
            // AP left for a shot at a foe from there, walked by the player's own two taps; the shot then asserted possible from where they stand
            var foes = b.Units.Where(u => u.Hostile && u.InFight && u.Alive).OrderBy(u => Battle.Distance(me, u)).ToList();
            var foe = foes.FirstOrDefault(u => b.Preview(me, u, ShotOptions.Snap).Ok);
            if (foe == null)
            {
                Vector3 spot = default; BattleUnit at = null; var cheapest = int.MaxValue;
                for (var r = 1.5; r <= b.Reach(me) + 1e-6; r += 1.5)
                    for (var k = 0; k < 16; k++)
                    {
                        var g = Ground(me, c, me.PX + r * System.Math.Cos(k * System.Math.PI / 8.0), me.PZ + r * System.Math.Sin(k * System.Math.PI / 8.0));
                        double x = SecondFace.Game.World.WorldOrigin.WorldX(g.x), z = SecondFace.Game.World.WorldOrigin.WorldZ(g.z);
                        var cost = b.MoveCost(me, x, z);
                        if (cost >= cheapest || cost > me.C.Ap) continue;
                        var f = foes.FirstOrDefault(u => b.Preview(me, u, new ShotOptions { FromX = x, FromZ = z }) is { Ok: true } pv && cost + pv.Ap <= me.C.Ap);
                        if (f != null) { spot = g; at = f; cheapest = cost; }
                    }
                Assert.That(at, Is.Not.Null, "a spot the player walks to with the AP left for a shot at a foe from there (else this proves nothing)");
                Debug.Log($"CombatQolTests: no shot from where the player stands; walking {cheapest} AP to a spot with a shot at {at.C.Id}");
                c.TapGround(spot);
                c.TapGround(spot);
                yield return Played(c, me);
                foe = at;
            }
            var pre = b.Preview(me, foe, ShotOptions.Snap);
            Assert.That(c.PlayersTurn && c.Acting == me, Is.True, "the player's turn still (the precondition)");
            Assert.That(pre.Ok, Is.True, $"the precondition: a shot at {foe.C.Id} from where the player stands ({pre.Reason})");
            var cam = walk.Stage.Camera;

            // ---- B5: a throw aimed at their feet: its footprint, arc and card; put away again ----
            BootTests.Press(c.Hud.ActionButton("throw"));
            Assert.That(c.Throwing, Is.EqualTo("w_frag"), "aiming the frag");
            Assert.That(c.AimThrow(c.BodyOf(foe).position), Is.True);
            yield return null;
            Assert.That(c.ThrowPreview, Is.Not.Null);
            Assert.That(c.Overlay.AreaShown, Is.True, "the footprint on the ground");
            Assert.That(c.Hud.PointShown, Is.True, "the throw's card");
            BootTests.Press(c.Hud.ActionButton("throw"));
            Assert.That(c.Throwing, Is.Null, "put away");
            Assert.That(c.Overlay.AreaShown, Is.False);

            // ---- B3: the radial over them and the card with the reasons behind the odds ----
            var s = cam.WorldToScreenPoint(c.BodyOf(foe).position + Vector3.up * 1.2f);
            c.Target(foe, new Vector2(s.x, s.y));
            yield return null;
            Assert.That(c.LastRadial, Is.Not.Null);
            Assert.That(c.LastRadial.IsOpen, Is.True, "the radial over them");
            Assert.That(c.LastRadial.VerbButton("attack"), Is.Not.Null);
            Assert.That(c.LastRadial.VerbButton("aim_head"), Is.Not.Null, "called shots for a gun");
            Assert.That(c.LastRadial.VerbButton("suppress"), Is.Not.Null);
            Assert.That(c.Hud.CardShown, Is.True, "the shot card");
            Assert.That(c.Hud.CardReasons, Is.GreaterThanOrEqualTo(2), "with its reasons (the skill, their reflexes, ...)");
            Assert.That(c.Hud.CardChance, Does.Contain("%"));
            var preview = b.Preview(me, foe, ShotOptions.Snap);
            Debug.Log($"CombatQolTests: the shot {preview.Hit} ({(preview.Ok ? "ok" : preview.Reason)})");

            // ---- B7, A9: the attack floats its number (or a miss); the camera frames it and eases back ----
            var before = c.Hud.FloatsShown;
            if (preview.Ok)
            {
                c.LastRadial.Choose("attack");
                var framed = false;
                var t0 = Time.realtimeSinceStartup;
                yield return null;
                while (Time.realtimeSinceStartup - t0 < 30f && c.Active && !(c.PlayersTurn && c.Acting == me) && b.Current == me) { framed |= c.CameraDirector.Framing; yield return null; }
                Assert.That(c.Hud.FloatsShown, Is.GreaterThan(before), "a number (or a miss) floated up");
                Assert.That(c.Hud.LastFloat, Is.Not.Null.And.Not.Empty);
                Assert.That(framed, Is.True, "the camera framed the shot");
                Assert.That(c.CameraDirector.Framing, Is.False, "and eased back after");
                Assert.That(walk.Rig.Pitch, Is.InRange(OrbitRig.MinPitch - 0.5f, OrbitRig.MaxPitch + 0.5f), "overhead throughout");
            }
            else
            {
                c.LastRadial.Close();
                Assert.Fail($"no shot at {foe.C.Id} from here, after its precondition held ({preview.Reason})");
            }
            Assert.That(c.Hud.CardShown, Is.False, "the card goes with the radial");
        }

        // ---- B8, B9 ---------------------------------------------------------------------------------------------

        /// <summary>The marks lie on the ground people walk on, under a table, a chair, a shelf and a wall, on a deck; a thrown thing comes
        /// down on the table; and people and plants are drawn over the marks, which are drawn over the roads (2026-12-23: the reach climbed
        /// a table, and the feet standing in it were tinted).</summary>
        [Test]
        public void TheMarksLieOnTheGroundUnderFurnitureAndFeet()
        {
            var at = new Vector3(5000f, 300f, 5000f);
            var root = new GameObject("marks test");
            Vector3 Box(string name, float x, float bottom, Vector3 size)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                b.name = name; b.transform.SetParent(root.transform); b.transform.localScale = size;
                b.transform.position = at + new Vector3(x, bottom + size.y * 0.5f, 0f);
                return b.transform.position;
            }
            try
            {
                Box("ground", 0f, -0.2f, new Vector3(60f, 0.2f, 20f));
                var things = new[]
                {
                    (Name: "table", X: 0f, Bottom: 0f, Size: new Vector3(1.6f, 0.75f, 0.8f), Marks: 0f, Top: 0.75f),
                    (Name: "chair", X: 4f, Bottom: 0f, Size: new Vector3(0.5f, 0.9f, 0.5f), Marks: 0f, Top: 0.9f),
                    (Name: "shelf", X: 8f, Bottom: 0f, Size: new Vector3(1f, 2f, 0.4f), Marks: 0f, Top: 2f),
                    (Name: "wall", X: 14f, Bottom: 0f, Size: new Vector3(5f, 1f, 0.3f), Marks: 0f, Top: 1f),
                    (Name: "deck", X: 20f, Bottom: 0.9f, Size: new Vector3(2f, 0.1f, 2f), Marks: 1f, Top: 1f),
                };
                foreach (var t in things) Box(t.Name, t.X, t.Bottom, t.Size);
                Physics.SyncTransforms();
                var o = root.AddComponent<CombatOverlay>();
                foreach (var t in things)
                {
                    Assert.That(o.GroundY(at.x + t.X, at.z, at.y), Is.EqualTo(at.y + t.Marks + CombatOverlay.Lift).Within(0.01f), t.Name + ": the marks");
                    Assert.That(o.TopY(at.x + t.X, at.z, at.y), Is.EqualTo(at.y + t.Top + CombatOverlay.Lift).Within(0.01f), t.Name + ": a thing thrown on it");
                }
                Assert.That(o.GroundY(at.x - 10f, at.z, at.y), Is.EqualTo(at.y + CombatOverlay.Lift).Within(0.01f), "the open ground");
            }
            finally { Object.DestroyImmediate(root); }

            foreach (var name in new[] { "SecondFace/Person", "SecondFace/Skin", "SecondFace/Cloth", "SecondFace/Foliage" })
            {
                var s = Shader.Find(name);
                Assert.That(s, Is.Not.Null, name);
                Assert.That(s.renderQueue, Is.GreaterThan(CombatOverlay.Queue), name + " is drawn over the marks");
            }
            var road = Shader.Find("SecondFace/Road");
            Assert.That(road, Is.Not.Null);
            var land = Shader.Find("SecondFace/Terrain/Lit");
            Assert.That(land, Is.Not.Null);
            Assert.That(road.renderQueue, Is.LessThan(CombatOverlay.Queue).And.GreaterThan(land.renderQueue), "the marks are drawn over the road, and it over the land");
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator AFightLeftInMidWalkLeavesTheNextOnePlayable()
        {
            Bootstrap boot = null;
            yield return Boot(x => boot = x);
            var walk = boot.Walkabout;
            yield return Fight(walk, _ => { });
            yield return MyTurn(walk);
            var c = walk.Combat; var me = c.Acting;
            Assert.That(boot.Save("slot3"), Is.Not.Null, "the game before the fight");
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 15f && !c.ReachReady) yield return null;
            var p = c.ReachMap.Points.Where(x => x.Act).OrderByDescending(x => Tactics.Dist(x.X, x.Z, me.PX, me.PZ)).First();
            var at = Ground(me, c, p.X, p.Z);
            Assert.That(walk.Input.GroundTap(at), Is.True); yield return null;
            Assert.That(c.PreviewCard, Is.Not.Null, "a walk previewed");
            walk.Input.GroundTap(at);
            yield return null; yield return null;
            Assert.That(c.PlayersTurn, Is.False, "the walk under way (else this proves nothing)");
            Assert.That(boot.Load("slot3"), Is.True, "loaded in the middle of it");
            yield return null;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 300f && (!boot.Walkabout.Ready || !boot.Walkabout.Placed)) yield return null;
            walk = boot.Walkabout;
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 30f && !walk.Combat.Active) yield return null;
            if (!walk.Combat.Active) yield return Fight(walk, _ => { });
            yield return MyTurn(walk, 180f);
            Assert.That(walk.Combat.PlayersTurn, Is.True, "the next fight's turn can be played");
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator EndTurnAsksAgainAndSkipCutsTheOtherSidesShow()
        {
            Bootstrap boot = null;
            yield return Boot(x => boot = x);
            var walk = boot.Walkabout;
            Combat.Pace = () => new CombatPace(2f, true);
            Townsperson them = null;
            yield return Fight(walk, x => them = x);
            yield return MyTurn(walk);
            var c = walk.Combat; var me = c.Acting;
            Assert.That(c.CurrentPace.Skip, Is.True, "the settings' skip read");
            Assert.That(me.C.Ap, Is.GreaterThan(0));

            // ---- B8: with AP left, end turn asks again ----
            BootTests.Press(c.Hud.EndTurnButton);
            yield return null;
            Assert.That(c.EndTurnArmed, Is.True, "asked again");
            Assert.That(c.Hud.EndTurnArmed, Is.True, "the button lit");
            Assert.That(c.PlayersTurn && c.Acting == me, Is.True, "the turn goes on");
            BootTests.Press(c.Hud.EndTurnButton);
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 5f && c.PlayersTurn && c.Acting == me) yield return null;
            Assert.That(c.PlayersTurn && c.Acting == me, Is.False, "the second press ends it");

            // ---- B9: their turn plays without the camera framing it, and quickly ----
            var framed = false;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 120f && c.Active && !c.PlayersTurn) { framed |= c.CameraDirector.Framing; yield return null; }
            var took = Time.realtimeSinceStartup - t0;
            Debug.Log($"CombatQolTests: their turn with skip took {took:0.0} s");
            Assert.That(framed, Is.False, "skip: their shots are not framed");
            Assert.That(c.PlayersTurn || !c.Active, Is.True, "their turn ended");
            Assert.That(took, Is.LessThan(60f));
        }
    }
}
