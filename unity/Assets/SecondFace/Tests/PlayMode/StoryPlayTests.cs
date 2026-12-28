using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Dialogue;
using SecondFace.Core.Npc;
using SecondFace.Core.Quest;
using SecondFace.Core.Save;
using SecondFace.Core.Scene;
using SecondFace.Core.State;
using SecondFace.Core.Stats;
using SecondFace.Core.World;
using SecondFace.Game;
using SecondFace.Game.Play;
using SecondFace.Game.UI;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>
    /// The whole story played in the game (docs/QA.md pass two), from its first morning to the closing pages: one story of the many
    /// (<see cref="StoryPlan"/>), kept as the deeds that make it. A <see cref="StoryWalk"/> plays it in Core up to a stretch's beginning, the
    /// state is saved as the game saves, the app loads it, and from there the game plays the stretch: the ways between the maps by
    /// their exits and by the map, everyone and everything come to on foot (set down ten metres off where they are far), every
    /// conversation through its panel, every trigger by stepping on it, the fights by the allies' own judgement.
    /// <para>The walk does the same in Core, deed by deed, with the answers the game gave. After each the two are held against each
    /// other: flags, what is known, quests, things carried, who travels along, who is dead, the map. Every difference is a line of
    /// <c>test-results/story_*.csv</c>, the game is put back where the story has it, and it goes on; at the end the test fails with
    /// the list.</para>
    /// </summary>
    public class StoryPlayTests : IPrebuildSetup
    {
        public void Setup() => new PlacesPlayTests().Setup();

        [UnitySetUp]
        public IEnumerator Clean() { yield return PhoneShape.Take(); yield return BootTests.Clear(); }

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            Application.logMessageReceived -= Logged;
            yield return BootTests.Clear();
        }

        // ---- the stretches (story_plan.json says where each begins)

        [UnityTest, Timeout(9000000)] public IEnumerator Stretch1() => Play(0);
        [UnityTest, Timeout(9000000)] public IEnumerator Stretch2() => Play(1);
        [UnityTest, Timeout(9000000)] public IEnumerator Stretch3() => Play(2);
        [UnityTest, Timeout(9000000)] public IEnumerator Stretch4() => Play(3);
        [UnityTest, Timeout(9000000)] public IEnumerator Stretch5() => Play(4);
        [UnityTest, Timeout(9000000)] public IEnumerator Stretch6() => Play(5);
        // a second story, played otherwise, for what the first leaves open
        [UnityTest, Timeout(9000000)] public IEnumerator Second1() => Play(0, 2);
        [UnityTest, Timeout(9000000)] public IEnumerator Second2() => Play(1, 2);
        [UnityTest, Timeout(9000000)] public IEnumerator Second3() => Play(2, 2);
        [UnityTest, Timeout(9000000)] public IEnumerator Second4() => Play(3, 2);

        /// <summary>The story's stay on the city's upper level, by itself (a quarter of an hour of the second stretch): on two runs the player stood on
        /// the street forty-four metres under the one they talked to there (V151).</summary>
        [UnityTest, Timeout(3600000), Category("Heavy")] public IEnumerator TheUpperCity() => Play(1, 1, "md_crown");

        /// <summary>The second route's arrival at the docks, by itself: the ground was made anew just after the player had been set down, they stood 20 cm
        /// higher at once, and one who fished at the quay's edge stood 2.2 metres under it for forty frames (run 52206779324).</summary>
        [UnityTest, Timeout(3600000), Category("Heavy")] public IEnumerator TheDocks() => Play(1, 2, "md_docks");

        /// <summary>A game loaded where the player's enemies stand about them, its fight on at once, over and over: every body has a place (in
        /// a story played so, one of them had none from the fight's first frame on, and its legs were solved for nothing in every frame after).</summary>
        [UnityTest, Timeout(3600000)]
        public IEnumerator AGameLoadedAmongEnemies()
        {
            LogAssert.ignoreFailingMessages = true;
            _rows.Clear(); _log.Clear(); _list.Clear(); _logged.Clear(); _faults = _late = _fingers = _missed = 0; _watched = null;
            _plan = StoryPlan.Read(File.ReadAllText(StoryPlan.PathOf(1))); _name = "loaded"; _at = "0 loaded among enemies"; _t0 = Time.realtimeSinceStartup;
            Application.logMessageReceived += Logged;
            yield return Boot();
            int fights = 0, night = 0;
            for (var k = 0; k < 6; k++)
            {
                var dark = k % 2 == 0; _at = $"{k} loaded among enemies {(dark ? "at night" : "at noon")}";
                _core = Camp(dark ? 1.5 : 12);
                Assert.That(_core.Enemies(), Is.Not.Empty, "enemies there");
                yield return Among();
                if (!Met) continue;
                fights++; if (dark) night++;
                yield return Wait(4f);
            }
            _log.Add($"{fights} fights in 6 loads, {night} of them at night"); Write();
            Debug.Log("StoryPlayTests: " + _log[^1]);
            Assert.That(fights, Is.GreaterThan(2), "fights on after a load"); Assert.That(night, Is.GreaterThan(0), "the night's watch falls on whoever comes in by the road");
            Assert.That(_logged.Where(LostBodies.Says), Is.Empty, string.Join("\n", _rows));
        }

        private StoryWalk Camp(double hour)
        {
            var w = StoryWalk.AmongEnemies(new[] { 1, 2 }.Select(s => StoryPlan.Read(File.ReadAllText(StoryPlan.PathOf(s)))), _layout, hour);
            Assert.That(w, Is.Not.Null, "a camp of enemies in one of the plans");
            return w;
        }

        private bool Met => Walk.Combat != null && Walk.Combat.Active;

        /// <summary>The story as it stands, its enemies about the player, saved and loaded; up to the fight that comes of it, or till none has.</summary>
        private IEnumerator Among()
        {
            _boot.Session.Write(Slot, StoryPlan.Copy(_core.G), new SaveMeta { Label = "Story", LocationId = _core.G.LocationId, LocationName = _core.G.LocationId, Minutes = _core.G.Minutes });
            Assert.That(_boot.Load(Slot), Is.True, "loaded");
            yield return Down();
            var them = _core.Enemies().Select(p => p.Id ?? p.Def).ToList();
            // (among them, if the way in is not)
            if (!Asks && Walk.People.StandingPeople.FirstOrDefault(p => them.Contains(p.Id) && !p.Inside) is { } one) yield return Reach(() => one != null ? one.transform.position : (Vector3?)null, one.Id, 8f, () => Asks);
            // (whatever opens first is answered, as a player would)
            for (var t = Now; Now - t < 15f && !Met;) if (Asks) yield return Attend(); else yield return null;
            _log.Add($"{_at}: {(Met ? "a fight with " + string.Join(", ", Walk.Combat.Enemies) : "no fight")} ({State()}; {Walk.People.StandingPeople.Count(p => them.Contains(p.Id) && !p.Inside)} of {them.Count} about)");
        }

        /// <summary>Two of the ten stretches begin with a game loaded at night at the gate of a camp of enemies: its watch falls on the
        /// player, and the stretch's own beginning is then loaded out of the fight.</summary>
        private static bool ByNight(int story, int which) => (story, which) is (1, 1) or (2, 2);

        private IEnumerator Night()
        {
            var own = _core; _core = Camp(1.5); _at = "loaded among enemies at night";
            yield return Guarded(Among(), _at, 600f);
            if (!Met) Row(true, "fight", "a camp of enemies at night", "the watch falls on the player", _failed ? "given up" : State());
            else { yield return Wait(4f); yield return Shot("by_night"); }
            _core = own; _at = "the app"; _given.Clear();
        }

        /// <summary>How long a stretch may take (minutes; SF_STORY_MINUTES; at 50 the longest were cut off after four fifths of their deeds): what is left then is said and not played. Several are played in one
        /// job, whose own limit would lose what they found: none goes on past <see cref="Whole"/> of the editor's running.</summary>
        private float Budget => Mathf.Min(float.TryParse(Environment.GetEnvironmentVariable("SF_STORY_MINUTES"), out var m) ? m : 100f, _left);
        private const float Whole = 255f;
        private float _left;
        private static float Left() => Whole - (float)(DateTime.Now - System.Diagnostics.Process.GetCurrentProcess().StartTime).TotalMinutes;
        /// <summary>The longest one part of a deed may take before it is given up (s).</summary>
        private const float Longest = 240f;
        /// <summary>From how far off everything is come to on foot (m).</summary>
        private const float OnFoot = 10f;

        private Bootstrap _boot;
        private Walkabout Walk => _boot.Walkabout;
        private GameState G => _boot.Walkabout.Game;
        private StoryPlan _plan;
        private StoryWalk _core;
        private WorldLayout _layout;
        private string _name, _at;
        private float _t0, _deedAt;
        private int _deed;
        private int _faults;
        private readonly List<string> _rows = new(), _log = new(), _list = new();
        private readonly HashSet<string> _logged = new();

        /// <summary>The time a part of the play is reckoned by (s): of a frame in which everything stood still no more than <see cref="Stood"/>.
        /// (A runner once stood four hundred seconds in one frame of a capture: the talk it was of was given up, and the capture.)</summary>
        private static float Now
        {
            get
            {
                var real = Time.realtimeSinceStartup; var frame = Time.frameCount;
                if (frame != _frame)
                {
                    if (frame == _frame + 1 && real - _frameAt > Stood) _stood += real - _frameAt - Stood;
                    _frame = frame; _frameAt = real;
                }
                return real - _stood;
            }
        }
        private const float Stood = 5f;
        private static float _stood, _frameAt;
        private static int _frame = -10;
        private static IEnumerator Wait(float seconds) { var t = Now; while (Now - t < seconds) yield return null; }
        /// <summary>Waits for it, at most so long; and where the game has to walk and turn first, at least so many frames of it too. (A runner that
        /// draws a frame in 1.2 s gave a talk up after 33 of them, 2026-12-26: it opened a little later.)</summary>
        private static IEnumerator Until(Func<bool> so, float seconds, int frames = 0) { var t = Now; var f = Time.frameCount; while ((Now - t < seconds || Time.frameCount - f < frames) && !so()) yield return null; }
        private static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        private IEnumerator Play(int which, int story = 1, string only = null)
        {
            LogAssert.ignoreFailingMessages = true;   // (what the game says goes wrong is counted, and the story goes on)
            _rows.Clear(); _log.Clear(); _list.Clear(); _logged.Clear(); _faults = _late = _fingers = _missed = _closing = 0; _watched = null;   // (one object plays them all)
            _plan = StoryPlan.Read(File.ReadAllText(StoryPlan.PathOf(story)));
            if (which >= _plan.Stretches.Count) { Assert.Ignore("the story has no such stretch"); yield break; }
            _name = (story == 1 ? "" : story + "_") + _plan.Stretches[which].Name; _t0 = Time.realtimeSinceStartup; _left = Left(); var stood = _stood;
            if (_left < 10f) { Assert.Inconclusive($"no time left in this job for stretch {_name}: to be played in another"); yield break; }
            var from = _plan.Stretches[which].From; var to = which + 1 < _plan.Stretches.Count ? _plan.Stretches[which + 1].From : _plan.Deeds.Count;
            if (only != null)
            {
                // (a part of it: the first run of deeds in one map)
                while (from < to && _plan.Deeds[from].Map != only) from++;
                var end = from; while (end < to && _plan.Deeds[end].Map == only) end++;
                Assert.That(end, Is.GreaterThan(from), $"deeds in {only}"); to = end; _name += "_" + only;
            }
            Application.logMessageReceived += Logged;
            _at = "the app";
            yield return Boot();
            _core = _plan.Until(from, _layout); _core.Mirror = true; StoryWalk.Arm(_core.G); _given.Clear(); _early.Clear(); _from = from;
            foreach (var b in _core.Broken) Row(true, "plan", b, "", "");
            if (only == null && ByNight(story, which)) yield return Night();
            yield return Resume("the stretch's beginning");
            yield return Shot("begins");
            var n = from;
            for (; n < to && !_core.Finished; n++)
            {
                _deed = n;
                if (Time.realtimeSinceStartup - _t0 > Budget * 60f) { Row(true, "time", $"deeds {n} to {to - 1}", "played", $"not come to in {Budget:0} minutes"); break; }
                _at = $"{n} {_plan.Deeds[n]}"; _deedAt = Now;
                yield return Deed(_plan.Deeds[n]);
                Write();
            }
            if (to == _plan.Deeds.Count && n >= to || _core.Finished) yield return Ended();
            _at = "the end";
            foreach (var b in _core.Broken) Row(true, "talk", b, "a way out", "none");
            if (_late > 0) Row(false, "fight", "holes in the walk", "cut and filled in time", _late + " late on this machine (StoryErrors)");
            Row(false, "finger", "in all", "", $"{_missed} of {_fingers} not on what was gone to");
            _log.Add($"{_name}: deeds {from} to {n - 1} of {_plan.Deeds.Count} in {(Time.realtimeSinceStartup - _t0) / 60:0.0} min ({(_stood - stood) / 60:0.0} of it in frames that stood still); {_faults} faults");
            Write();
            Debug.Log("StoryPlayTests: " + _log[^1]);
            Assert.That(_faults, Is.Zero, $"{_faults} differences between the story and the game (test-results/story_{_name}.csv):\n" + string.Join("\n", _list.Take(60)));
        }

        // ---- the record

        private void Row(bool fault, string what, string where, string expected, string got)
        {
            string Q(string x) => "\"" + (x ?? "").Replace("\"", "'").Replace("\n", " ") + "\"";
            _rows.Add(string.Join(",", Q(_at), fault ? "fault" : "note", Q(what), Q(where), Q(expected), Q(got)));
            if (!fault) return;
            _faults++; _list.Add($"{_at}: {what} {where}: expected {expected}, got {got}");
        }

        private void Write()
        {
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results")); Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, $"story_{_name}.csv"), "deed,class,what,where,expected,got\n" + string.Join("\n", _rows) + "\n");
            File.WriteAllText(Path.Combine(dir, $"story_{_name}.log"), string.Join("\n", _log) + "\n");
        }

        private int _late;

        /// <summary>Errors and exceptions the game logs: each kind once (a hole in the walk late on a slow machine is counted: see
        /// <see cref="StoryErrors"/>).</summary>
        private void Logged(string text, string trace, LogType type)
        {
            if (type is LogType.Log or LogType.Warning || text == null) return;
            if (StoryErrors.IsLate(text)) { _late++; return; }
            var first = text.Split('\n')[0];
            if (LostBodies.Says(text) && !_logged.Contains(first)) Row(false, "bodies", "with no place", "none", LostBodies.Said());
            if (_logged.Add(first) && _logged.Count < 200) Row(true, type == LogType.Exception ? "exception" : "error", "the log", "nothing", first + " " + string.Join(" < ", (trace ?? "").Split('\n').Take(4)));
        }

        /// <summary>Captures the view with its page (the story's own names stay out of the file's).</summary>
        private IEnumerator Shot(string what)
        {
            var failed = _failed;
            yield return Guarded(Picture(what), "a capture", 90f);
            _failed = failed;
        }

        private IEnumerator Picture(string what)
        {
            if (Walk != null && Walk.Rig != null && Walk.Walker != null && !Walk.Telling && !(Walk.Combat != null && Walk.Combat.Active)) Walk.Rig.Follow(Walk.Walker.transform);
            if (Walk != null && Walk.Walker != null && PlaceDressing.Underfoot(Walk.Walker.transform.position)) Row(false, "underfoot", Here.Map(G), "clear ground", $"standing in something low ({what})");
            yield return ScreenshotTests.CaptureWithUi($"story_{_name}_{what}", 1600, 900);
        }
        private string Number => _at.Split(' ')[0].PadLeft(3, '0');

        /// <summary>Whether those a picture is of can be seen in it: inside the part of the screen left free (<paramref name="free"/>, of its
        /// width), drawn, and with nothing solid before both their head and their chest. (Two talkers stood behind a railway car and two
        /// fighters were nowhere under their own health, and only somebody looking at the pictures saw it, 2026-12-27.)</summary>
        private void Seen(string what, float free, bool all, params Transform[] who)
        {
            var cam = Walk.Stage != null ? Walk.Stage.Camera : null;
            if (cam == null) return;
            foreach (var t in who)
            {
                if (t == null) continue;
                var skins = t.GetComponentsInChildren<SkinnedMeshRenderer>();
                if (skins.Length == 0) continue;   // (a thing, or somebody not dressed yet)
                var head = ConversationCamera.Head(t); var chest = Vector3.Lerp(t.position, head, 0.75f);
                var at = cam.WorldToViewportPoint(chest);
                string Before(Vector3 to)
                {
                    var from = cam.transform.position; string first = null; var near = float.MaxValue;
                    foreach (var h in Physics.RaycastAll(from, (to - from).normalized, Vector3.Distance(from, to) - 0.25f, PlaceCovers.Seen, QueryTriggerInteraction.Ignore))
                        if (h.distance < near && h.collider.GetComponentInParent<Animator>() == null) { near = h.distance; first = h.collider.name; }
                    return first;
                }
                string said = null;
                if (at.z <= 0f || at.x < 0f || at.x > free || at.y < 0f || at.y > 1f) said = all ? $"at {at.x:0.00}, {at.y:0.00} of the screen" : null;
                else if (!skins.Any(s => s.enabled && !s.forceRenderingOff && s.isVisible)) said = $"not drawn ({skins.Count(s => s.enabled)} of {skins.Length} on)";
                else if (Before(head) is { } a && Before(chest) is { } b) said = a == b ? $"behind {a}" : $"behind {a} and {b}";
                if (said != null) Row(false, "seen", t.name, what, said + $", the feet at {t.position.y - Walk.Stage.Ground(t.position, t.position.y):0.00} m over the land");
            }
        }

        /// <summary>Whether the two of a talk are turned to each other: the player with their back to whoever speaks is a fault (it was so on half the
        /// talks, and only somebody looking at the pictures saw it, V139); the other is only noted, for one may lie, sit or work at something.</summary>
        private void Turned()
        {
            if (Walk.Walker == null || Walk.SpokenTo == null) return;
            float Off(Transform a, Transform b) { var d = b.position - a.position; d.y = 0f; return d.sqrMagnitude > 0.04f ? Vector3.Angle(a.forward, d) : 0f; }
            var me = Walk.Walker.transform; var other = Walk.SpokenTo;
            if (Off(me, other) > 60f) Row(true, "turned", other.name, "the player looks at who speaks", $"{Off(me, other):0} degrees away from them");
            if (Off(other, me) > 60f) Row(false, "turned", other.name, "they look at the player", $"{Off(other, me):0} degrees away");
        }

        /// <summary>Runs a part of the play to its end, or until it has taken too long or thrown: false then, and the story goes on
        /// from where it should be.</summary>
        private IEnumerator Guarded(IEnumerator part, string what, float limit = Longest)
        {
            _failed = false;
            var t = Now; var fought = Fighting; var stack = new Stack<IEnumerator>(); stack.Push(part); var onward = _onward;
            while (stack.Count > 0)
            {
                // (each talk the story has next has its own time: the ending is two dozen of them, one opening the next, and the ninth was up when
                // the four minutes were, 2026-12-27; the story's list is finite, so what goes round in circles still runs out of time)
                if (_onward != onward) { onward = _onward; t = Now; fought = Fighting; }
                object next = null; Exception wrong = null; var more = false;
                try { more = stack.Peek().MoveNext(); if (more) next = stack.Peek().Current; }
                catch (Exception e) { wrong = e; }
                if (wrong != null || Now - t - (Fighting - fought) > limit)
                {
                    Row(true, wrong != null ? "exception" : "time", what, "done", wrong != null ? wrong.GetType().Name + ": " + wrong.Message + " " + string.Join(" < ", (wrong.StackTrace ?? "").Split('\n').Take(3).Select(l => l.Trim())) : $"not in {limit:0} s ({State()})");
                    while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose();
                    _failed = true;
                    yield break;
                }
                if (!more) { (stack.Pop() as IDisposable)?.Dispose(); continue; }
                if (next is IEnumerator inner && next is not CustomYieldInstruction) { stack.Push(inner); continue; }
                yield return next;
            }
        }
        private bool _failed;
        /// <summary>How many of the talks the story had next have opened; and of the closing pages (no ending has thirty).</summary>
        private int _onward, _closing;

        /// <summary>The time spent in fights so far (s; the one on now with it): they have a limit of their own.</summary>
        private float Fighting => _fights + (_fightAt is { } at ? Now - at : 0f);
        private float _fights;
        private float? _fightAt;

        private string State()
        {
            var w = Walk; if (w == null) return "no walk";
            return $"{(w.Placed ? "placed" : "being set down")}{(w.Ready ? "" : ", no ground to walk on")}{(w.Busy ? ", busy" : "")}{(w.Conversation is { IsOpen: true } c ? ", " + c.Tree + " open" : "")}{(w.Combat != null && w.Combat.Active ? ", fighting" : "")}, top {_boot.UI?.Top?.GetType().Name ?? "nothing"}, on {Here.Map(w.Game)}";
        }

        // ---- the app, and a state put into it

        private const string Slot = "slot1";
        private static string SavesDir => Path.Combine(Application.temporaryCachePath, "story-saves-test");

        private IEnumerator Boot()
        {
            if (Directory.Exists(SavesDir)) Directory.Delete(SavesDir, true);
            Bootstrap.MakeSession = () => new Session(new DirectoryBackend(SavesDir));
            Walkabout.StartAt = Walkabout.StartPlace;
            yield return BootTests.Open(b => _boot = b);
            Assert.That(_boot, Is.Not.Null, "the app");
            yield return Until(() => _boot.Title != null, 300f);
            Assert.That(_boot.Title, Is.Not.Null, "the title");
            yield return Until(() => _boot.Stage != null && _boot.Stage.Raised && _boot.Stage.World != null && _boot.Stage.World.Ready, 600f);
            Assert.That(_boot.Stage.Raised, Is.True, "the world");
            _layout = _boot.Stage.World.Layout;
            _boot.gameObject.AddComponent<Levels>().Of = this;
            // (autosaves draw a picture each: the story's own save is made whatever this says)
            _boot.Session.Change(s => { s.Difficulty = "story"; s.CombatSpeed = 2f; s.CombatSkip = true; s.Tips = false; s.Autosave = false; });
        }

        /// <summary>Watches the player's height, frame by frame: from one level to another on the spot (off a deck onto the street under it) is a
        /// fault, whatever else it goes with is said; a setting down somewhere else is only noted.</summary>
        [DefaultExecutionOrder(20000)]
        private sealed class Levels : MonoBehaviour
        {
            public StoryPlayTests Of;
            private Walker _who; private Vector3 _was; private int _rebases, _builds, _said;
            /// <summary>The last frames before a fall: when the ground was made anew or the world moved, and how high the player stood.</summary>
            private readonly Queue<string> _trail = new();
            private readonly Dictionary<Townsperson, Vector3> _them = new();
            private void LateUpdate()
            {
                // (on a journey the body left behind is not the player any more: it stands behind the closed card on ground whose tiles already hold the heights of the place ahead, V160)
                var walk = Of?.Walk; var who = walk != null && walk.Placed ? walk.Walker : null; if (who == null) { _who = null; _them.Clear(); _trail.Clear(); return; }
                var at = who.transform.position; var builds = walk.Nav != null ? walk.Nav.Builds : -1;
                _trail.Enqueue($"{Time.frameCount}: {Time.unscaledDeltaTime:0.00} s, {builds} builds{(walk.Nav != null && !walk.Nav.Settled ? " and one on" : "")}, {WorldOrigin.Rebases} moves{(WorldOrigin.Pending ? " and one on" : "")}, {at.y:0.0} m, next {(who.Agent != null && who.Agent.enabled ? who.Agent.nextPosition.y : 0f):0.0}, last {(_who != null ? _was.y : 0f):0.0}");
                while (_trail.Count > 8) _trail.Dequeue();
                // (and whoever stands about: they fell with the player, 2026-12-27)
                if (walk.People != null && _said < 40)
                {
                    foreach (var p in walk.People.StandingPeople)
                    {
                        if (p == null) continue;
                        var now = p.transform.position;
                        if (_them.TryGetValue(p, out var then) && WorldOrigin.Rebases == _rebases && Mathf.Abs(now.y - then.y) > 2f && Flat(now, then) < 1.5f && _said++ < 40)
                            Of.Row(true, "level", $"{Here.Map(walk.Game)}, {p.Id}, frame {Time.frameCount}", $"{then.y:0.0} m up", $"{now.y:0.0} m, {Flat(now, then):0.0} m off; {Underfoot(walk, now)}; {string.Join(" | ", _trail)}");
                        _them[p] = now;
                    }
                }
                if (who == _who && WorldOrigin.Rebases == _rebases && Mathf.Abs(at.y - _was.y) > 2f && _said < 40)
                {
                    _said++;
                    var fell = Flat(at, _was) < 1.5f; var ag = who.Agent; var talk = walk.Conversation is { IsOpen: true } ? "in a talk" : "no talk";
                    var mesh = NavMesh.SamplePosition(_was, out var there, 1f, NavMesh.AllAreas) ? $"{Mathf.Abs(there.position.y - _was.y):0.00} m" : "none within 1 m";
                    var stand = ag == null ? "none" : !ag.enabled ? "off" : !ag.isOnNavMesh ? "off the mesh" : ag.hasPath ? "on a way" : "standing";
                    Of.Row(fell, "level", $"{Here.Map(walk.Game)}, frame {Time.frameCount} of {Time.unscaledDeltaTime:0.00} s", $"{WorldOrigin.ToWorld(_was).y:0.0} m up",
                        $"{WorldOrigin.ToWorld(at).y:0.0} m, {Flat(at, _was):0.0} m off; the mesh built {builds} times ({builds - _builds} since the frame before), {mesh} at the old height; the agent {stand}, the walker {(who.enabled ? "on" : "off")}, {talk}; {string.Join(" | ", _trail)}");
                }
                if (builds != _builds && _said < 40) Of.Row(false, "ground", $"{Here.Map(walk.Game)}, frame {Time.frameCount}", $"build {builds}", Underfoot(walk, at));
                _who = who; _was = at; _rebases = WorldOrigin.Rebases; _builds = builds;
            }

            /// <summary>What the walked ground was made of when a build landed: the places standing, how much land, and what lies under the player.</summary>
            private static string Underfoot(Walkabout walk, Vector3 at)
            {
                var places = UnityEngine.Object.FindObjectsByType<PlaceNav>(FindObjectsSortMode.None).Select(p => p.name).OrderBy(x => x, StringComparer.Ordinal);
                var land = walk.Nav.Streamer != null ? walk.Nav.Streamer.Built.Count() : 0;
                var under = Physics.RaycastAll(at + Vector3.up * 0.6f, Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).Take(4)
                    .Select(h => $"{h.collider.name} {h.point.y - at.y:+0.00;-0.00;0.00}");
                return $"{string.Join(" ", places)}; {land} pieces of land; under the player at {WorldOrigin.ToWorld(at).y:0.00} m: {string.Join(", ", under)}";
            }
        }

        /// <summary>The story as it stands saved as the game saves, and loaded as it loads.</summary>
        private IEnumerator Resume(string what)
        {
            var g = StoryPlan.Copy(_core.G); var map = Here.Map(g);
            _heard.Clear(); _fired.Clear(); _ahead.Clear(); _acted = false;
            _boot.Session.Write(Slot, g, new SaveMeta { Label = "Story", LocationId = g.LocationId, LocationName = g.LocationId, Minutes = g.Minutes });
            if (!_boot.Load(Slot)) { Row(true, "save", what, "loaded", "not loaded"); yield break; }
            yield return Guarded(Down(), what + ": set down", 420f);
            yield return Guarded(Quiet(), what + ": quiet");
            if (Here.Map(G) != map)
            {
                // (a save keeps the spot; one made in Core has none, and is set down at the place's own spawn: what is trodden and met there is
                // no part of the story, which stands on another of the place's maps)
                foreach (var f in _fired) Row(false, "trigger", f.Map + "." + f.Id, "", "stood on at the place's own spawn, before the story's map");
                _heard.Clear(); _fired.Clear(); Align();
                Walk.Move(new GotoOrder { Location = map });
                yield return Guarded(Down(), what + ": set down on " + map, 420f);
                yield return Guarded(Quiet(), what + ": quiet");
            }
            Found();
        }

        /// <summary>What came of being set down (a trigger stood on, whoever was there) comes of it in the story too.</summary>
        private void Found()
        {
            if (_core.Finished || _heard.Count == 0 && _fired.Count == 0) return;
            var heard = _heard.ToList();
            foreach (var f in _fired.ToList()) heard = Trodden(f.Map, f.Id, heard);
            Fought(heard);
            _heard.Clear(); _fired.Clear();
            if (Walk != null && Walk.Begun) Align();
        }

        /// <summary>A fight that came of nothing the story knows of leaves the same dead.</summary>
        private void Fought(List<Beat> heard)
        {
            var fights = heard.Where(h => h.Kind == Beat.Fight && h.How == null).ToList();
            if (_core.Finished || fights.Count == 0) return;
            _core.Heard = fights; _core.Face();
        }

        private IEnumerator Down()
        {
            yield return null; Still();
            yield return Until(() => { Watch(); return Walk.Placed && (Walk.Ready || Walk.Telling); }, 400f);
            yield return Until(() => Walk.Telling || Walk.Nav != null && Walk.Nav.Settled, 60f);
            yield return Until(() => Walk.Telling || Walk.People == null || !Walk.People.Settling, 10f);
        }

        /// <summary>The day stands still but for what the story lets pass: it goes on by itself while one walks, and how long the walk takes a
        /// runner is no part of the story. (A game's beginning sets it going each time.)</summary>
        private void Still() { if (_boot.Stage != null && _boot.Stage.Clock != null) _boot.Stage.Clock.Paused = true; }

        private Triggers _watched;
        private void Watch()
        {
            if (Walk == null || Walk.Triggers == null || _watched == Walk.Triggers) return;
            _watched = Walk.Triggers;
            // (one that fires on a map the story has not come to yet comes of the deed itself)
            _watched.Fired += (map, id) => _fired.Add((map, id, _acted || _core != null && Here.Map(_core.G) != map, _heard.Count));
        }

        // ---- a deed

        private IEnumerator Deed(Beat b)
        {
            _trod.Clear();
            for (var n = 0; n < 24 && b.Map != null && b.Kind is not (Beat.Party or Beat.Camp or Beat.Join or Beat.Read or Beat.Go) && Here.Map(_core.G) != b.Map; n++)
            {
                var hop = _core.Toward(b.Map);
                if (hop == null) { Row(true, "way", $"{Here.Map(_core.G)} to {b.Map}", "one", "none"); yield break; }
                yield return Way(hop);
                if (_core.Finished) yield break;
                yield return Enemies();
            }
            // its time of day; and, for somebody the day has asleep or away then, the hour they are up, or what the day is to bring
            yield return Let(_core.Off(b), "its time of day");
            if (_core.Up(b) is > 0 and var up)
            {
                Row(up >= 1440 || !_plan.Later(_layout, _core.G, b, up), "hour", b.Id, "about at " + (_core.G.Minutes / 60 % 24).ToString("0.0"), up < 1440 ? $"asleep or away for {up / 60:0.0} h more" : "never about");
                if (up < 1440) yield return Let(up, "somebody to be up");
            }
            if (!(b.Kind == Beat.Step && Trod(b)) && _core.Due(b) is > 0 and var due) { Row(false, "hour", b.Map + " " + b.Id, "so already", $"the day brings it in {due / 60:0.0} h"); yield return Let(due, "what the day is to bring"); }
            if (StoryWalk.Lighten(_core.G)) Align();
            if (b.Kind == Beat.Step && Trod(b))
            {
                // (over the line before its time, there was less to say there: what is left is said with whoever stands there)
                var left = b.Then.Find(t => t.Tree != null && t.Said.Count > 0 && !_given.Contains(t.Tree + " " + t.Said[^1]));
                var instead = left != null ? _core.Instead(b, left) : null;
                Row(false, "trigger", b.Map + "." + b.Id, "", "walked into on the way there" + (left == null ? "" : instead == null ? "; what was to be said there was not, and nobody there has it" : "; what is left to say, with " + instead.Id));
                if (instead == null) yield break;
                b = instead;
            }
            yield return Both(b.ToString(), (w, heard) => w.Do(heard == null ? b : As(b, heard)), Act(b), b);
            yield return Enemies();
        }

        /// <summary>A trigger that fired on the way to this deed, or fires once and has (the way to a deed leads over it as often as not).</summary>
        private bool Trod(Beat b) => _trod.Contains(b.Map + "." + b.Id) || _core.G.Flags.ContainsKey("trg." + b.Map + "." + b.Id) && Registry.Maps[b.Map].Triggers?.Find(t => t.Id == b.Id)?.Once != false;

        /// <summary>The triggers trodden since the deed was set out to; the answers given in the stretch so far (their conversation, their name).</summary>
        private readonly HashSet<string> _trod = new(), _given = new();
        /// <summary>What came about in the stretch because its ground was walked on: the triggers and the conversations they brought. The story may
        /// have the same later, as a deed of its own (a place walked through at another hour than the plan's).</summary>
        private readonly HashSet<string> _early = new();
        private int _from;   // (the stretch's first deed)

        /// <summary>The story has whoever turns on the player fall at once; in the game a fight is with those who are near, and it can end
        /// with some of them away or never come to. They are gone to and fought, as a player would: whoever is about, each twice if it takes that.
        /// Those asleep in their tents or away cannot be, and are let be.</summary>
        private IEnumerator Enemies()
        {
            var gone = new Dictionary<string, int>();
            int Times(NpcPlacement p) => gone.TryGetValue(p.Id ?? p.Def, out var t) ? t : 0;
            for (var n = 0; n < 12 && !_core.Finished && !(Time.realtimeSinceStartup - _t0 > Budget * 60f); n++)
            {
                var them = _core.Enemies();
                if (them.Where(_core.Awake).OrderBy(Times).FirstOrDefault() is not { } next || Times(next) > 1) break;
                gone[next.Id ?? next.Def] = Times(next) + 1;
                yield return Both("whoever is left: " + string.Join(" ", them.Select(p => p.Id ?? p.Def)), (w, heard) => { w.Heard = heard; return w.Face(); }, Meet(next));
                if (_failed) yield break;
            }
            if (_core.Finished || _core.Enemies() is not { Count: > 0 } left) yield break;
            foreach (var up in left.GroupBy(_core.Awake))
                Row(up.Key, "fight", Here.Map(_core.G) + " " + string.Join(" ", up.Select(p => p.Id ?? p.Def)), "come to and fought", up.Key ? "still stand" : "asleep or away");
            _core.Falls(left.Select(p => p.Id ?? p.Def)); Align();   // (not to be gone to again at every step; the story is planned without them)
        }

        private IEnumerator Meet(NpcPlacement who)
        {
            var id = who.Id ?? who.Def; var map = Here.Map(_core.G);
            Townsperson Them() => Walk.People.StandingPeople.FirstOrDefault(p => p.Id == id && !p.Inside);
            if (Them() == null && Post(map, "npc", id) is { } post) { yield return Near(() => post != null ? post.transform.position : (Vector3?)null, id); yield return Until(() => Them() != null || Asks, 15f); }
            _acted = true;
            if (Asks) yield break;   // (what comes of it is attended to)
            if (Them() is { } them) yield return Reach(() => them != null ? them.transform.position : (Vector3?)null, id, 6f, () => Asks);
            yield return Until(() => Asks, 3f);
            // (a fight broken off is not taken up again by itself for a while: the story's own word for it)
            if (!Asks && !Walk.Busy && !Walk.Combat.Begin()) Row(false, "fight", map + " " + id, "begins", Them() == null ? "nobody of that name stands" : "there is none to have");
        }

        /// <summary>The deed with what was said and came of it in the game.</summary>
        private static Beat As(Beat b, List<Beat> heard)
        {
            var own = b.Tree != null ? heard.Find(h => h.Tree == b.Tree) : null;
            return new Beat { Kind = b.Kind, Place = b.Place, Map = b.Map, Id = b.Id, Tree = b.Tree, Minutes = b.Minutes, Won = b.Won, Said = own?.Said ?? new List<string>(), Then = heard.Where(h => h != own).ToList() };
        }

        private IEnumerator Let(double minutes, string why)
        {
            if (minutes <= 0) yield break;
            yield return Both($"{minutes / 60:0.0} h for {why}", (w, heard) => { w.Heard = heard; return w.Do(new Beat { Kind = Beat.Wait, Minutes = minutes }); }, Pass(minutes), waited: true);
        }

        private readonly List<Beat> _heard = new(), _ahead = new();
        /// <summary>The triggers that fired: before the deed itself was begun or after, and how much had been heard by then.</summary>
        private readonly List<(string Map, string Id, bool After, int Heard)> _fired = new();
        /// <summary>The deed itself has begun (what fired before it was walked into on the way).</summary>
        private bool _acted;

        /// <summary>One thing done in the game and in Core: the game first, with the answers the story has for whatever opens; then the story
        /// with the answers the game gave; then the two compared, and the game put where the story is.</summary>
        private IEnumerator Both(string what, Func<StoryWalk, List<Beat>, bool> core, IEnumerator engine, Beat deed = null, bool waited = false)
        {
            var t = Now;
            // (what the story says will come of it)
            var ahead = _plan.At(_layout, StoryPlan.Copy(_core.G));
            if (!core(ahead, null))
            {
                // (does the story wait for the death of somebody who gave up?)
                var up = _core.GaveUp(); var without = _plan.At(_layout, StoryPlan.Copy(_core.G));
                if (up.Count > 0) without.Falls(up);
                ahead = _plan.At(_layout, StoryPlan.Copy(without.G));
                if (deed != null && (deed.Kind == Beat.Step ? _early.Contains(deed.Map + "." + deed.Id) : deed.Tree != null && _early.Contains(deed.Tree))) { Row(false, "plan", what, "", "came about earlier, when its ground was walked on"); yield break; }
                if (up.Count == 0 || !core(ahead, null)) { Row(true, "plan", what, "can be done", "cannot, as things stand"); yield break; }
                Row(true, "fight", string.Join(" ", up), "out of the fight is enough", "the story waits for their deaths: " + what);
                _core.Falls(up); Align();
            }
            _ahead.Clear(); _ahead.AddRange(ahead.Beats.SelectMany(b => b.Then.Prepend(b)));
            _heard.Clear(); _fired.Clear(); _acted = false;
            Watch(); Still();
            yield return Guarded(engine, what);
            var failed = _failed;
            if (!failed) { yield return Guarded(Quiet(), what + ": what came of it"); failed = _failed; }

            // the same in Core, as it went
            var own = deed is { Kind: Beat.Step } ? deed : null; var before = _core.Mark;
            // (walked into on the way: before the deed was begun, or on the last steps to what it is done with, nothing having been said yet)
            var here = Here.Map(_core.G); var its = own != null ? _fired.FindIndex(f => f.Map == own.Map && f.Id == own.Id) : -1;
            // (and what fires while one waits, fires at the hour that has come: the story waits first, then treads on it)
            bool Before((string Map, string Id, bool After, int Heard) f) => !waited && (!f.After || f.Heard == 0 && f.Map == here && (own == null || _fired.IndexOf(f) < its));
            var ways = _fired.Where(f => !(own != null && f.Map == own.Map && f.Id == own.Id)).ToList(); var first = ways.Where(Before).ToList();
            // (each with what was heard till the next, and what has not come up yet)
            var heard = new List<Beat>(); var upto = 0;
            for (var n = 0; n < first.Count; n++)
            {
                var till = n + 1 < first.Count ? first[n + 1].Heard : own != null && _fired.FindIndex(f => f.Map == own.Map && f.Id == own.Id) is >= 0 and var at ? Math.Max(first[n].Heard, _fired[at].Heard) : _heard.Count;
                heard.AddRange(_heard.Skip(upto).Take(till - upto)); upto = Math.Max(upto, till);
                heard = Trodden(first[n].Map, first[n].Id, heard);
            }
            heard.AddRange(_heard.Skip(upto));
            if (own != null && !_fired.Any(f => f.Map == own.Map && f.Id == own.Id)) Row(true, "trigger", own.Map + "." + own.Id, "fires when stepped on", "did not");
            if (failed) heard.AddRange(_ahead.Where(a => a.Tree != null && !heard.Any(h => h.Tree == a.Tree)));
            foreach (var h in heard) if (h.Tree != null && h.Said.Count == 0 && _ahead.Find(a => a.Tree == h.Tree) is { } meant) h.Said = meant.Said;
            // (what a trigger on the way brought about already is not done again: whoever was to be talked to came to the player)
            var had = deed != null && deed.Tree != null && first.Count > 0 && _heard.Any(h => h.Tree == deed.Tree) && !heard.Any(h => h.Tree == deed.Tree);
            if (!_core.Finished) { if (core(_core, heard)) heard = _core.Unheard.ToList(); else Row(!had, "plan", what, "done", had ? "came about on the way there" : "cannot be done after what came on the way"); }
            foreach (var f in ways.Where(f => !Before(f))) heard = Trodden(f.Map, f.Id, heard);
            Fought(heard);
            // (conversations: those the story had and the game had not, and the other way about)
            var told = _core.Since(before).Where(b => b.Tree != null).Select(b => b.Tree).ToList();
            var opened = _heard.Where(h => h.Tree != null).Select(h => h.Tree).ToList();
            foreach (var x in told.ToList()) if (opened.Remove(x)) told.Remove(x);
            foreach (var x in told) Row(true, "talk", x, "opens", "did not open");
            foreach (var x in opened) Row(true, "talk", x, "nothing opens", "opened");
            // (where one walks one has been)
            foreach (var x in G.Flags.Keys.Where(k => k.StartsWith("visited_", StringComparison.Ordinal) && !_core.G.Flags.ContainsKey(k)).ToList())
                Discoveries.Visit(_core.G, _core.Q, x.Substring("visited_".Length));

            _log.Add($"{_at} | {what}: {Now - t:0} s; {string.Join(", ", _heard.Select(h => h.ToString() + " " + h.Said.Count))}{(_fired.Count > 0 ? "; fired " + string.Join(", ", _fired.Select(f => f.Map + "." + f.Id)) : "")}; {Time.frameCount} frames");
            if (_core.Finished) yield break;
            if (failed || Walk == null || !Walk.Begun)
            {
                if (Walk != null && Walk.Begun) Compare(what);
                yield return Resume("taken up again after " + what);
                yield break;
            }
            Compare(what);
            if (Here.Map(G) != Here.Map(_core.G))
            {
                // (a city's districts lie side by side with no door between them: a fight by the edge of one can end in the next)
                Row(!(_heard.Any(h => h.Kind == Beat.Fight) && SideBySide(Here.Map(_core.G), Here.Map(G))), "map", what, Here.Map(_core.G), Here.Map(G));
                Align();
                Walk.Move(new GotoOrder { Location = Here.Map(_core.G) });
                yield return Guarded(Down(), what + ": put on " + Here.Map(_core.G), 420f);
                _heard.Clear(); _fired.Clear();
                yield return Guarded(Quiet(), what + ": quiet");
            }
            Align();
        }

        /// <summary>The ground of the one map touches the other's (a step across is in the next; not a room's or a storey's).</summary>
        private bool SideBySide(string one, string other)
        {
            Core.World.PlaceInfo On(string map) => _layout?.Places.Values.FirstOrDefault(p => p.Map == map && p.Centre != null && p.Size != null);
            if (string.IsNullOrEmpty(one) || string.IsNullOrEmpty(other) || On(one) is not { } a || On(other) is not { } b) return false;
            return Mathf.Abs(a.Centre[0] - b.Centre[0]) <= (a.Size[0] + b.Size[0]) / 2 + 1f && Mathf.Abs(a.Centre[1] - b.Centre[1]) <= (a.Size[1] + b.Size[1]) / 2 + 1f;
        }

        /// <summary>A trigger walked into on the way is trodden in the story too; what was heard and did not come of it.</summary>
        private List<Beat> Trodden(string map, string id, List<Beat> heard)
        {
            if (_core.Finished) return heard;
            if (Here.Map(_core.G) != map || !_core.Do(new Beat { Kind = Beat.Step, Map = map, Id = id, Then = heard })) { Row(true, "trigger", map + "." + id, "not as things stand", "fired"); return heard; }
            Row(false, "trigger", map + "." + id, "", "walked into on the way");
            _trod.Add(map + "." + id); _early.Add(map + "." + id);
            foreach (var h in heard) if (h.Tree != null && !_core.Unheard.Contains(h)) _early.Add(h.Tree);
            return _core.Unheard.ToList();
        }

        // ---- the two held against each other

        private static Dictionary<string, string> Facts(GameState g)
        {
            var f = new Dictionary<string, string>();
            string Of(object v) => GameState.Normalise(v) switch { bool b => b ? "yes" : "no", double d => Math.Abs(d) > 2000 ? "a time" : d.ToString("0.##"), null => "no", var x => x.ToString() };
            foreach (var x in g.Flags) if (!x.Key.StartsWith("talk.", StringComparison.Ordinal) && GameState.Truthy(GameState.Normalise(x.Value))) f["flag " + x.Key] = Of(x.Value);
            foreach (var x in g.World.Knowledge) f["knows " + x] = "yes";
            foreach (var q in g.World.Quests) { f["quest " + q.Key] = q.Value.Stage + "." + q.Value.Status; foreach (var d in q.Value.Done) f["quest step " + q.Key + "." + d] = "yes"; }
            foreach (var p in g.World.Party) f["travels along " + p] = "yes";
            // (rounds go in fights, and the story's are as good as won)
            foreach (var i in g.Pc.Inventory.Items.Concat(g.Pc.Inventory.Equipped.Values.Where(i => i != null)).GroupBy(i => i.Def).Where(i => Core.Inventory.Items.Def(i.Key).Ammo == null)) f["carries " + i.Key] = i.Sum(x => x.Qty).ToString();
            foreach (var n in g.Npcs) if (n.Value.Dead == true) f["dead " + n.Key] = "yes";
            return f;
        }

        private void Compare(string what)
        {
            Walk.Snapshot();
            var expected = Facts(_core.G); var got = Facts(G);
            foreach (var k in expected.Keys.Union(got.Keys).OrderBy(k => k, StringComparer.Ordinal))
            {
                var e = expected.TryGetValue(k, out var x) ? x : "no"; var a = got.TryGetValue(k, out var y) ? y : "no";
                if (e != a) Row(true, k.Split(' ')[0], k, e, a);
            }
            if (Math.Abs(_core.G.Minutes - G.Minutes) > 5) Row(true, "clock", what, Clock.ClockString(_core.G.Minutes), Clock.ClockString(G.Minutes));
        }

        /// <summary>The game's state as the story has it (what the player has learnt and bought with it, and the purse, are the story's
        /// too); where they stand stays the game's.</summary>
        private void Align()
        {
            var c = StoryPlan.Copy(_core.G); var g = G;
            g.Flags = c.Flags; g.World = c.World; g.Npcs = c.Npcs; g.Containers = c.Containers; g.Merchants = c.Merchants;
            g.Pc.Sheet = c.Pc.Sheet; g.Pc.Inventory = c.Pc.Inventory; g.RngState = c.RngState; g.Minutes = c.Minutes;
            if (_boot.Stage.Clock != null && _boot.Stage.Clock.Minutes != c.Minutes) { _boot.Stage.Clock.Minutes = c.Minutes; if (_boot.Stage.Sky != null) _boot.Stage.Sky.Apply(); }
            if (Walk.Party != null) Walk.Party.Sync();
            if (Walk.People != null) Walk.People.Refresh();
        }

        // ---- what is done in the game

        private IEnumerator Pass(double minutes)
        {
            _acted = true;
            _boot.Stage.Clock.Minutes += minutes;
            if (_boot.Stage.Sky != null) _boot.Stage.Sky.Apply();
            Walk.Pass();
            yield return null;
        }

        private IEnumerator Act(Beat b)
        {
            switch (b.Kind)
            {
                case Beat.Wait: yield return Pass(b.Minutes); break;
                // (a road walked down to whatever is at its end)
                case Beat.Far: G.World.KnownLocations.Add(b.Place); break;
                case Beat.Step: yield return Step(b); break;
                case Beat.Talk: yield return Talk(b); break;
                case Beat.Party: case Beat.Camp:
                {
                    yield return Until(() => Walk.Party != null && Walk.Party.Of(b.Id) != null, 15f);
                    var one = Walk.Party != null ? Walk.Party.Of(b.Id) : null;
                    if (one == null) { Row(true, "person", b.Id, "travels along", "is not there"); yield break; }
                    yield return Speak(one, b);
                    break;
                }
                // (two or three leads picked out in the notebook and put together there)
                case Beat.Join:
                {
                    _acted = true;
                    var book = _boot.OpenNotebook(null);
                    yield return Until(() => book != null && book.IsOpen, 10f);
                    if (book == null) { Row(true, "notebook", b.Id, "opens", "does not"); yield break; }
                    book.Show("leads"); yield return null;
                    foreach (var lead in Registry.Conclusions[b.Id].From) { if (!book.Entries.Any(e => e.Id == lead)) Row(true, "notebook", lead, "is written there", "is not"); book.Pick(lead); yield return null; }
                    if (book.JoinButton == null) Row(true, "notebook", b.Id, "can be put together", "has no button for it"); else book.Join();
                    yield return null;
                    if (!G.World.Conclusions.Contains(b.Id)) Row(true, "notebook", b.Id, "is made", $"is not ({book.Answer})");
                    book.Close();
                    break;
                }
                case Beat.Read:
                    _acted = true;
                    if (Walk.OpenTree(b.Tree, "") == null) Row(true, "talk", b.Tree, "is read", "does not open");
                    break;
                case Beat.Look: case Beat.Open: yield return Use(b); break;
            }
        }

        private IEnumerator Talk(Beat b)
        {
            Townsperson Who() => Walk.People.StandingPeople.FirstOrDefault(p => p.Id == b.Id && !p.Inside) ?? Walk.People.StandingPeople.FirstOrDefault(p => p.Def != null && p.Def.Id == b.Id && !p.Inside);
            yield return Until(() => Who() != null, 3f);
            if (Who() == null && Post(b.Map, "npc", b.Id) is { } marker) { yield return Near(() => marker.transform.position, b.Id); yield return Until(() => Who() != null || Asks, 25f); if (Asks) { yield return Attend(); yield return Until(() => Who() != null, 10f); } }
            var who = Who();
            if (who == null)
            {
                var r = Walk.People.Resident(b.Id);
                Row(true, "person", $"{b.Map} {b.Id}", "stands there", r == null ? "is not among the place's people" : r.Person == null ? "never stood" : r.Person.Inside ? "is indoors" : "is not found");
                yield break;
            }
            yield return Reach(() => who != null ? who.transform.position : (Vector3?)null, b.Id, 2.5f);
            if (who == null || !who.isActiveAndEnabled) { Row(!_heard.Any(h => h.Tree == b.Tree), "person", $"{b.Map} {b.Id}", "stays", "left as they were come to"); yield break; }
            yield return Speak(who, b);
        }

        private IEnumerator Speak(Townsperson who, Beat b)
        {
            yield return Quiet(0.3f);
            _acted = true;
            // (they came to the player meanwhile, said their piece and went)
            if (who == null) { Row(!_heard.Any(h => h.Tree == b.Tree), "person", $"{b.Map} {b.Id}", "stays", "left before they were spoken to"); yield break; }
            var heard = _heard.Count;
            Finger(who.GetComponent<Interactable>(), $"{b.Map} {b.Id}");
            Walk.StartCoroutine(b.Kind == Beat.Camp ? Walk.Fireside(who.GetComponent<Interactable>()) : Walk.Respond(who.GetComponent<Interactable>(), "talk"));
            yield return Until(() => Asks, 40f, 150);
            if (!Asks) { Row(true, "talk", $"{b.Map} {b.Id} {b.Tree}", "opens", $"did not ({State()})"); yield break; }
            yield return Attend();
            if (_heard.Count > heard && _heard[heard].Tree != b.Tree) Row(false, "talk", b.Id, b.Tree, _heard[heard].Tree);
        }

        /// <summary>Whether a finger on it is on it, from where the game's camera stands at the deed; a row names what is met there first. (The
        /// verb is chosen without one, so the story goes on; the point is that of <see cref="FirstHourTests"/>, breast high over its foot.)</summary>
        private void Finger(Interactable it, string where)
        {
            var cam = Camera.main; if (it == null || cam == null || Walk == null || Walk.Walker == null) return;
            _fingers++;
            var at = cam.WorldToScreenPoint(it.transform.position + Vector3.up * 0.9f); var me = Walk.Walker.transform;
            string met;
            if (at.z <= 0f || at.x < 0f || at.y < 0f || at.x > cam.pixelWidth || at.y > cam.pixelHeight) met = $"off the screen ({at.x:0}, {at.y:0} of {cam.pixelWidth} by {cam.pixelHeight})";
            else if (UIService.Instance != null && UIService.Instance.Covers(at)) met = "the interface lies over it: " + UIService.Instance.Over(at);
            else
            {
                var found = Interactable.Near(cam, at, me);
                if (found == it) return;
                met = (found != null ? found.Id + "; " : "") + FirstHourTests.Before(cam, at, me);
            }
            _missed++;
            Row(false, "finger", where, "is on it", met);
        }
        private int _fingers, _missed;

        private IEnumerator Use(Beat b)
        {
            var kind = b.Kind == Beat.Look ? "talk" : "container";
            var marker = Post(b.Map, kind, b.Id); var it = marker != null ? marker.GetComponent<Interactable>() : null;
            if (it == null) { Row(true, "thing", $"{b.Map} {b.Id}", "is there to be used", marker == null ? "is not in the place" : "cannot be tapped"); yield break; }
            yield return Reach(() => it != null ? it.transform.position : (Vector3?)null, b.Id, 2.2f);
            yield return Quiet(0.3f);
            if (it == null) yield break;
            _acted = true;
            Finger(it, $"{b.Map} {b.Id}");
            string said = null; void Said(string line) => said = line;
            Walk.Said += Said;
            try
            {
                it.Choose(b.Kind == Beat.Look ? "look" : "open");
                yield return Until(() => Asks || said != null, 40f, 150);
            }
            finally { if (Walk != null) Walk.Said -= Said; }
            if (Asks) yield return Attend();
            else if (b.Kind == Beat.Look || said == null || said == Strings.Get("loot.cannot_reach")) Row(true, "thing", $"{b.Map} {b.Id}", b.Kind == Beat.Look ? b.Tree + " opens" : "opens", said ?? $"nothing came of it ({State()})");
        }

        private IEnumerator Step(Beat b)
        {
            var marker = Post(b.Map, "trigger", b.Id);
            if (marker == null) { Row(true, "trigger", $"{b.Map}.{b.Id}", "is in the place", "is not"); yield break; }
            bool Fired() => _fired.Any(f => f.Map == b.Map && f.Id == b.Id);
            Vector3? There() => marker != null ? marker.transform.position : (Vector3?)null;
            if (!Fired()) { yield return Near(There, b.Id, Others(marker)); yield return Afoot(There, b.Id, Mathf.Max(0.6f, Mathf.Min(marker.Size.x, marker.Size.y) * 0.4f), Fired); }
            _acted = true;
            yield return Until(() => Fired() || Asks, 6f);
        }

        /// <summary>The other triggers of a trigger's map that would go off now: one crossed before it may end what it waits for (a gate come to
        /// from within, over the ground that says one is inside), so the way to it is taken from a side none of them lies on. Not those it stands
        /// upon itself.</summary>
        private List<PlaceMarker> Others(PlaceMarker one)
        {
            var map = Here.Map(G); var all = new List<PlaceMarker>();
            if (!Registry.Maps.TryGetValue(map, out var def) || def.Triggers == null) return all;
            foreach (var t in def.Triggers)
                if (t.Id != one.Id && !(t.Once != false && G.Flags.ContainsKey($"trg.{map}.{t.Id}")) && (t.If == null || Logic.Test(t.If, G)) && Post(map, "trigger", t.Id) is { } m && !On(m, one.transform.position)) all.Add(m);
            return all;
        }

        /// <summary>Upon a trigger, as the game has it (Triggers).</summary>
        private static bool On(PlaceMarker m, Vector3 at)
        {
            var p = m.transform.InverseTransformPoint(at);
            return Mathf.Abs(p.x) <= m.Size.x * 0.5f + 0.3f && Mathf.Abs(p.z) <= m.Size.y * 0.5f + 0.3f && Mathf.Abs(p.y) < 6f;
        }

        private static bool Over(PlaceMarker m, Vector3[] way)
        {
            for (var i = 1; i < way.Length; i++)
                for (float d = 0f, l = Vector3.Distance(way[i - 1], way[i]); d <= l; d += 0.5f)
                    if (On(m, Vector3.MoveTowards(way[i - 1], way[i], d))) return true;
            return false;
        }

        /// <summary>A place's marker of a map, as the builder set it.</summary>
        private PlaceMarker Post(string map, string kind, string id)
        {
            foreach (var (at, place) in _boot.Stage.Streamer.PlaceSpawner.Standing())
                if (place != null)
                    foreach (var m in place.GetComponentsInChildren<PlaceMarker>(true))
                        if (m.Kind == kind && m.Id == id && (string.IsNullOrEmpty(m.Map) ? _layout.Places.TryGetValue(at, out var info) ? info.Map : at : m.Map) == map) return m;
            return null;
        }

        // ---- from map to map

        private IEnumerator Way(StoryWalk.Hop hop)
        {
            var from = Here.Map(_core.G); var what = $"{from} to {hop.Map}{(hop.Exit != null ? " by " + hop.Exit : " by the map")}";
            uint seed = 0;
            if (hop.Exit == null)
            {
                if (StoryWalk.Lighten(_core.G)) Align();
                // (a journey nobody breaks off: those have tests of their own)
                seed = _core.G.RngState != 0 ? _core.G.RngState : 1u;
                for (var n = 0; n < 300; n++, seed = seed * 1664525u + 1013904223u)
                {
                    var g = StoryPlan.Copy(_core.G); var w = _plan.At(_layout, g);
                    if (seed != 0 && w.Road(hop) is { } trip && Journey.Go(g, Registry.WorldMap, hop.Place, trip, new Core.Rng(seed), w.Q, g.LocationId == "cistern9") is { Stop: null }) break;
                }
                G.RngState = seed;
            }
            var seen = _core.G.Flags.ContainsKey("visited_" + hop.Map);
            yield return Both(what, (w, heard) => { w.Heard = heard; w.Go(hop, seed); return true; }, hop.Exit != null ? Through(hop, from) : Travel(hop, seed));
            if (!seen && !_core.Finished && !_failed) yield return Shot($"{Number}_place");
        }

        private IEnumerator Travel(StoryWalk.Hop hop, uint seed)
        {
            var here = Walk.Here()?.Id;
            if (here != _core.G.LocationId) Row(false, "map", "the place the map reckons from", _core.G.LocationId, here);
            yield return Until(() => !Walk.Busy && !Walk.Laden, 10f);
            _acted = true;
            // (at the minute and with the dice the journey was reckoned with: who is met on a road goes by the hour each part of it is come to, and
            // on one of days a minute more met somebody the story had not; what they were is kept in the log, should the two still differ)
            var clock = _boot.Stage.Clock; var set = $"{_at} | sets out {here} to {hop.Place} at {_core.G.Minutes:0.000}, the clock {clock.Minutes - _core.G.Minutes:0.000} on, dice {seed}{(G.RngState != seed ? $" (thrown since: {G.RngState})" : "")}";
            clock.Minutes = _core.G.Minutes; G.RngState = seed;
            var left = Here.Map(G);
            _boot.TravelTo(_core.G.LocationId, hop.Place);
            _log.Add(set + (Journey.Stopped(G) is { } met ? $": stopped by {met.Encounter} from {met.LegFrom} to {met.LegTo} at {met.Along:0.000}, {G.Minutes:0.000}" : ""));
            yield return null;
            // (stopped on the road where the world still stood loaded, they are set down within the frame: they did set out)
            if (Walk.Placed && Journey.Stopped(G) == null && Here.Map(G) == left) { Row(true, "way", $"{here} to {hop.Place} by the map", "sets out", $"did not (laden: {Walk.Laden}; {State()})"); yield break; }
            yield return Down();
            // (some roads always have somebody on them: the word with them, and on when the question comes)
            for (var n = 0; n < 6 && Journey.Stopped(G) is { } stop; n++)
            {
                Row(false, "road", stop.Map, "", "met on the way to " + hop.Place);
                var since = Now; var fought = Fighting;
                while (Journey.Stopped(G) != null && Now - since - (Fighting - fought) < 90f) { if (Asks) yield return Attend(); else yield return null; }
                if (Journey.Stopped(G) != null) { Row(true, "road", stop.Map, "goes on to " + hop.Place, $"is asked nothing ({State()})"); _boot.GoOn(); yield return null; }
                yield return Down();
            }
        }

        private IEnumerator Through(StoryWalk.Hop hop, string from)
        {
            var area = PlaceExits.Of(Registry.Maps[from]).Find(a => a.Key == hop.Exit);
            Vector3 On(string map, float x, float z) => Ground(map, x, z);
            Vector3? Gate() => On(from, area.X, area.Z);
            if (PlaceGates.Walked(area, _layout))
            {
                // two places side by side: over the line between them on foot
                yield return Reach(Gate, "the way " + hop.Exit, 3f, () => Here.Map(G) == hop.Map);
                var back = PlaceExits.Of(Registry.Maps[hop.Map]).Where(a => a.Exit.To.Location == from).OrderBy(a => Flat(On(hop.Map, a.X, a.Z), On(from, area.X, area.Z))).First();
                var into = On(hop.Map, back.X, back.Z); var line = On(from, area.X, area.Z); var on = into - line; on.y = 0f;
                if (on.sqrMagnitude < 1f) { on = On(hop.Map, 0f, 0f) - line; on.y = 0f; }
                _acted = true;
                yield return Afoot(() => On(from, area.X, area.Z) + on.normalized * 12f, "over the line at " + hop.Exit, 1.5f, () => Here.Map(G) == hop.Map);
                yield return Until(() => Here.Map(G) == hop.Map, 5f);
                if (Here.Map(G) != hop.Map) Row(true, "way", hop.Exit, "walked over to " + hop.Map, "still on " + Here.Map(G));
                yield break;
            }
            yield return Reach(Gate, "the way " + hop.Exit, 4f, () => Here.Map(G) == hop.Map || !Walk.Placed);
            // (set down in reach of it, or the last steps led into it: gone through already)
            if (Here.Map(G) == hop.Map || !Walk.Placed) { _acted = true; yield return Down(); yield break; }
            var it = UnityEngine.Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None).Where(i => i.Verbs.Contains("go")).OrderBy(i => Flat(i.transform.position, Gate().Value)).FirstOrDefault();
            _acted = true;
            if (Walk.Placed)
            {
                if (it == null || it.Id != hop.Exit) Row(true, "way", hop.Exit, "has its name on it", it == null ? "nothing to tap" : "the nearest is " + it.Id);
                string said = null; void Said(string line) => said = line;
                Walk.Said += Said;
                if (it != null && it.Id == hop.Exit) { Finger(it, $"{from} {hop.Exit}"); it.Choose("go"); } else Walk.Walker.GoTo(Gate().Value);
                yield return Until(() => !Walk.Placed || Here.Map(G) == hop.Map || said != null, 30f);
                Walk.Said -= Said;
                if (Walk.Placed && Here.Map(G) != hop.Map) { Row(true, "way", hop.Exit, "leads to " + hop.Map, said ?? $"nowhere ({State()})"); yield break; }
            }
            yield return Down();
        }

        // ---- on foot

        /// <summary>Comes to something: set down ten metres off it when it is far, and the last of the way walked.</summary>
        private IEnumerator Reach(Func<Vector3?> where, string what, float near, Func<bool> done = null)
        {
            if (done != null && done()) yield break;
            yield return Near(where, what);
            yield return Afoot(where, what, near, done);
        }

        private IEnumerator Near(Func<Vector3> where, string what) => Near(() => (Vector3?)where(), what);
        private IEnumerator Near(Func<Vector3?> where, string what, List<PlaceMarker> not = null)
        {
            if (where() is not { } far || !Walk.Placed || Walk.Walker == null) yield break;
            var from = Walk.Walker.transform.position; var map = Here.Map(G);
            if (Flat(from, far) <= OnFoot + 4f && Mathf.Abs(from.y - far.y) < 3f) yield break;
            // (the ground is only there round the walker: near it first, if it is that far; and not upon it: a way out would take them
            // through then and there, unwalked, and they were set down before it once more)
            var inner = Walk.Nav.Size / 2f - Walk.Nav.Margin; var c = Walk.Nav.Area.center;
            if (Mathf.Abs(far.x - c.x) > inner || Mathf.Abs(far.z - c.z) > inner)
            {
                var middle = Ground(map, 0f, 0f) - far; middle.y = 0f;
                yield return Put(far + Vector3.ClampMagnitude(middle, OnFoot), false);
                if (!Walk.Placed) { yield return Down(); yield break; }
                if (where() is not { } again) { yield return Put(far); yield break; }
                far = again;
            }
            if (!Footing(far, out var hit)) { if (!Walk.Walker.enabled) yield return Put(far); yield break; }   // (said by the walk there)
            // (on their own side of a line between two places)
            var held = PlaceCells.For(map) == null ? _core.Holds(map) : null;
            bool Side(Vector3 at) { var w = WorldOrigin.ToWorld(at); return held == null || _layout.PlaceAt(w.x, w.z) is not { } p || p.Id == held; }
            Vector3? best = null; var least = float.MaxValue; var path = new NavMeshPath();
            foreach (var r in new[] { OnFoot, 8f, 12f, 6f })
            {
                for (var k = 0; k < 16; k++)
                {
                    if (!NavMesh.SamplePosition(hit.position + Quaternion.Euler(0f, k * 22.5f, 0f) * Vector3.forward * r, out var q, 1.5f, NavMesh.AllAreas)) continue;
                    if (!Side(q.position) || !NavMesh.CalculatePath(q.position, hit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                    var way = 0f; for (var i = 1; i < path.corners.Length; i++) way += Vector3.Distance(path.corners[i - 1], path.corners[i]);
                    // (the side the walker comes from, by a way not much longer than it looks)
                    var cost = Mathf.Max(0f, way - r) * 4f + Flat(from, q.position) * 0.05f + (not != null ? 1000f * not.Count(m => m != null && Over(m, path.corners)) : 0f);
                    if (way >= r - 2f && cost < least) { least = cost; best = q.position; }
                }
                if (best != null && least < 1000f) break;
            }
            if (best is not { } spot) { Row(false, "reach", what, "ground to walk on ten metres off", "none with a way to it"); spot = hit.position; }
            yield return Put(spot);
        }

        /// <summary>A point of a map (its own metres) where it stands in the scene now.</summary>
        private Vector3 Ground(string map, float x, float z)
        {
            var c = PlaceCells.For(map); var at = _boot.Stage.World.PlaceCentreWorld(_core.Holds(map)) + (c != null ? new Vector3(c.X, c.Y, c.Z) : Vector3.zero);
            return WorldOrigin.ToUnity(at + new Vector3(x, 0.2f, z));
        }

        /// <summary>Sets the walker down somewhere in the place they are in; or (<paramref name="stand"/> not) only has the world and the
        /// ground made about it, for a spot near by to be found on it.</summary>
        private IEnumerator Put(Vector3 at, bool stand = true)
        {
            var agent = Walk.Walker.Agent; var world = WorldOrigin.ToWorld(at); var map = Here.Map(G);
            Walk.Walker.Steer(Vector3.zero, 0f);
            if (agent.isOnNavMesh) agent.ResetPath();
            if (stand && agent.enabled && NavMesh.SamplePosition(at, out var hit, 2f, NavMesh.AllAreas) && agent.Warp(hit.position)) { }
            else { Walk.Walker.enabled = agent.enabled = false; Walk.Walker.transform.position = at; }
            yield return _boot.Stage.WaitAround(at, null, 60f);
            // (the mesh is built round them where they are now; the world may have been drawn about them meanwhile)
            yield return Until(() => Walk.Nav.Settled, 60f);
            if (agent != null && !agent.enabled) { Walk.Walker.transform.position = WorldOrigin.ToUnity(world); if (stand) Walk.Walker.enabled = agent.enabled = true; }
            if (!stand) yield break;
            Walk.Visit();   // (where they are is reckoned twice a second: now, not as it was before)
            if (!Walk.Placed || Here.Map(G) != map) { yield return Down(); yield break; }   // (taken on by a way they were set down in)
            yield return Until(() => Walk.Ready, 15f);
            if (!Walk.Ready) Row(true, "reach", "set down within the place", "ground to walk on", "none");
            // (on the floor they were set down on, and not on another under it: somebody was once seven metres short of a word on a deck, by all
            // that could be seen of it on the sea bed below)
            var set = WorldOrigin.ToUnity(world); var stands = Walk.Walker.transform.position;
            if (Mathf.Abs(stands.y - set.y) > 2f) Row(true, "reach", "set down within the place", $"at a height of {WorldOrigin.ToWorld(set).y:0.0} m", $"at {WorldOrigin.ToWorld(stands).y:0.0} m, {Flat(stands, set):0.0} m off");
            yield return Until(() => Walk.People == null || !Walk.People.Settling, 5f);
        }

        /// <summary>Walks to it, as a tap there would have them.</summary>
        /// <summary>The ground to walk on by a thing: on its own level when there is any within two metres (the nearest point of the mesh may be the
        /// top of the wall it stands by, 2.6 m up, 2026-12-26), else the nearest.</summary>
        private static bool Footing(Vector3 at, out NavMeshHit hit)
        {
            var any = NavMesh.SamplePosition(at, out hit, 4f, NavMesh.AllAreas);
            if (any && Mathf.Abs(hit.position.y - at.y) <= 1.2f) return true;
            foreach (var r in new[] { 0.9f, 1.4f, 2f })
                for (var k = 0; k < 12; k++)
                {
                    var q = at + Quaternion.Euler(0f, k * 30f, 0f) * Vector3.forward * r;
                    if (NavMesh.SamplePosition(q, out var h, 0.8f, NavMesh.AllAreas) && Mathf.Abs(h.position.y - at.y) <= 1.2f) { hit = h; return true; }
                }
            return any;
        }

        private IEnumerator Afoot(Func<Vector3> where, string what, float near, Func<bool> done) => Afoot(() => (Vector3?)where(), what, near, done);
        private IEnumerator Afoot(Func<Vector3?> where, string what, float near, Func<bool> done = null)
        {
            if (done != null && done() || where() is not { } at) yield break;
            if (!Footing(at, out var hit)) { Row(true, "reach", $"{Here.Map(G)} {what}", "ground to walk on by it", "none within 4 m"); yield break; }
            var t = Now; var seen = Now; var sought = Now; var walked = Time.time;
            // (a minute, and half a minute of the game's own: a machine that draws a frame in 1.8 s gives the game a tenth of the minute, and the
            // walker was called stuck while still on their way, 2026-12-27. And as long as the way itself takes: ten metres off can be forty round a fence, 2026-12-28)
            var least = 30f;
            {
                var way = new NavMeshPath(); var from = Walk.Walker.transform.position;
                if (NavMesh.CalculatePath(from, hit.position, NavMesh.AllAreas, way) && way.status == NavMeshPathStatus.PathComplete)
                {
                    var long_ = 0f; for (var i = 1; i < way.corners.Length; i++) long_ += Vector3.Distance(way.corners[i - 1], way.corners[i]);
                    least = Mathf.Max(least, 5f + 1.3f * long_ / 1.4f);
                    if (long_ > 25f && long_ > 3f * Flat(from, hit.position)) Row(false, "detour", $"{Here.Map(G)} {what}", "a way about as long as it is far", $"{long_:0} m on foot for {Flat(from, hit.position):0.0} m, from {WorldOrigin.ToWorld(from).x:0.0},{WorldOrigin.ToWorld(from).z:0.0}");
                }
            }
            while (Now - t < 60f || Time.time - walked < least && Now - t < 300f)
            {
                if (done != null && done()) yield break;
                if (Asks) { var asked = Now; var then = Time.time; yield return Attend(); t += Now - asked; walked += Time.time - then; seen = Now; continue; }
                if (!Walk.Placed) yield break;   // (taken somewhere)
                if (WorldOrigin.Pending) { yield return null; continue; }   // (the world has moved under them, its mesh comes the frame after)
                if (where() is not { } now) yield break;
                // (found on another level while the ground was still being made: looked for again)
                if (Flat(now, at) > 1f || !hit.hit || Mathf.Abs(hit.position.y - now.y) > 1.2f && Now - sought > 2f)
                {
                    sought = Now;
                    // (no ground there for a moment is no reason to give up: the mesh is being made anew)
                    if (!Footing(now, out var there)) { if (Now - seen > 2f) break; yield return null; continue; }
                    at = now; hit = there; Walk.Walker.GoTo(hit.position);
                }
                seen = Now;
                if (Flat(Walk.Walker.transform.position, hit.position) <= near) yield break;
                if (Walk.Walker.Goal == null) Walk.Walker.GoTo(hit.position);
                yield return null;
            }
            if (where() is { } last && !NavMesh.SamplePosition(last, out _, 4f, NavMesh.AllAreas)) { Row(true, "reach", $"{Here.Map(G)} {what}", "ground to walk on by it", $"none within 4 m any more, after {Now - t:0} s"); yield break; }
            var path = new NavMeshPath(); NavMesh.CalculatePath(Walk.Walker.transform.position, hit.position, NavMesh.AllAreas, path);
            // (what a walk that ends short needs to be understood by: both heights, the agent's own way, who and what stands round them)
            var me = Walk.Walker.transform.position; var agent = Walk.Walker.Agent; var by = Walk.People == null ? 0 : Walk.People.StandingPeople.Count(p => !p.Inside && Vector3.Distance(p.transform.position, me) < 2f);
            var carved = UnityEngine.Object.FindObjectsByType<NavMeshObstacle>(FindObjectsSortMode.None).Count(o => o.carving && Vector3.Distance(o.transform.position, me) < 4f);
            Row(true, "reach", $"{Here.Map(G)} {what}", "come to on foot", $"{Flat(me, hit.position):0.0} m short of it after {Now - t:0} s, {Time.time - walked:0} of the game's (the way: {path.status}; from {WorldOrigin.ToWorld(me).y:0.0} m up to {WorldOrigin.ToWorld(hit.position).y:0.0}; the walker's own: {(agent.isOnNavMesh ? $"{agent.pathStatus}, {(agent.hasPath ? $"{agent.remainingDistance:0.0} m left" : "none")}, at {agent.velocity.magnitude:0.0} m/s" : "off the ground")}; {by} people within 2 m, {carved} carved within 4)");
        }

        // ---- whatever the game puts before the player

        private bool Asks
        {
            get
            {
                var w = Walk; if (w == null) return false;
                return w.Conversation is { IsOpen: true } || w.Combat != null && w.Combat.Active || w.Loot is { IsOpen: true } || w.Trade is { IsOpen: true } || w.Table is { IsOpen: true } || w.Camping is { IsOpen: true };
            }
        }

        private IEnumerator Attend()
        {
            var w = Walk;
            if (w.Combat != null && w.Combat.Active) yield return Fight();
            else if (w.Conversation is { IsOpen: true } panel) yield return Answer(panel);
            else if (w.Loot is { IsOpen: true } loot) { loot.TakeAll(); yield return null; if (loot.IsOpen) loot.Close(); }
            else if (w.Table is DustScreen { IsOpen: true } dust) yield return Dice(dust);
            else if (w.Table is { IsOpen: true } table) { Row(false, "screen", table.GetType().Name, "", "opened, and closed again"); table.Close(); }
            else if (w.Trade is { IsOpen: true } trade) { Row(false, "screen", nameof(BarterScreen), "", "opened, and closed again"); trade.Close(); }
            else if (w.Camping is { IsOpen: true } camp) { Row(false, "screen", nameof(CampScreen), "", "opened, and closed again"); camp.Close(); }
            yield return null;
        }

        /// <summary>Until nothing has happened for a moment: whatever opens meanwhile is attended to.</summary>
        private IEnumerator Quiet() => Quiet(1.6f);
        private IEnumerator Quiet(float calm)
        {
            // (so long, and so many frames: what is asked for opens a frame or two after, and where a frame takes a second that is a while)
            var since = Now; UIScreen top = null; var topAt = Now; var frames = 0;
            while (Now - since < calm || frames < 12)
            {
                if (_boot.Credited is { IsOpen: true } || _boot.Title is { IsOpen: true } && !Walk.Begun) yield break;
                if (Asks) { yield return Attend(); since = Now; frames = 0; continue; }
                frames++;
                var over = _boot.UI != null ? _boot.UI.Top : null;
                if (over != top) { top = over; topAt = Now; }
                // (an answer that asks for the map has it opened: the player's to close)
                if (over is MapScreen map) { Row(false, "screen", nameof(MapScreen), "", "opened, and closed again"); map.Close(); yield return null; continue; }
                if (over != null && Walk.Placed && Now - topAt > 20f) { Row(true, "screen", over.GetType().Name, "goes by itself", "stays up"); over.Close(); }
                if (over != null || Walk.Busy || !Walk.Placed || !Walk.Telling && !Walk.Ready || Walk.People != null && Walk.People.Settling) { since = Now; frames = 0; }
                yield return null;
            }
        }

        /// <summary>A conversation, through its panel: the answers the story gives where they are to be had, else the way out.</summary>
        private IEnumerator Answer(DialoguePanel panel)
        {
            var tree = panel.Tree; var road = tree == Journey.Page || tree == Journey.Question;
            var heard = new Beat { Kind = Beat.Talk, Map = Here.Map(G), Tree = tree };
            var lines = new List<string>();
            if (!road)
            {
                _heard.Add(heard);
                // (the ending is read to its last page: the plan skips from the second or third)
                // (each closing page has its own time too: the plan knows of three, and the eleventh of the second route's was up when the fourth's four minutes were)
                if (tree == Epilogue.Tree && ++_closing <= 30) _onward++;
                if (_ahead.Find(a => a.Tree == tree) is { } meant) { if (tree != Epilogue.Tree) lines.AddRange(meant.Said); _ahead.Remove(meant); _onward++; }
                // (it comes sooner than the story has it, met on the way: with the answers it is to be given then)
                else if (Later(tree) is { } later) lines.AddRange(later.Said);
            }
            var said = new HashSet<string>(); var shown = false; var pages = 0;
            while (panel.IsOpen && said.Count + pages < 200)
            {
                if (Walk.Telling) yield return Picture();
                yield return Until(() => !panel.IsOpen || !panel.Held && panel.View != null, 40f);
                if (!panel.IsOpen) break;
                panel.Finish();
                if (!shown || Walk.Telling && pages % 4 == 0) { shown = true; if (!road) { yield return Shot($"{Number}_{(Walk.Telling ? "page" + pages : "talk")}"); if (!Walk.Telling && panel.IsOpen) { Seen("a talk", 0.54f, true, Walk.Walker != null ? Walk.Walker.transform : null, Walk.SpokenTo); Turned(); } } if (!panel.IsOpen) break; }
                var v = panel.View;
                var open = v.Options.Where(o => !o.Locked && !(o.CheckLabel != "" && !o.CheckMet && o.Seen)).ToList();
                if (open.Count == 0) open = v.Options.Where(o => !o.Locked).ToList();
                // (on the road: round them, and on)
                var next = tree == Journey.Question ? open.FirstOrDefault()?.Id : Next(open, lines, said);
                if (next == null) { Row(true, "talk", tree, "a way on", $"none of {v.Options.Count} answers can be given"); panel.Close(); break; }
                said.Add(next); heard.Said.Add(next); _given.Add(tree + " " + next); pages++;
                panel.Choose(next);
                yield return null;
            }
            if (panel.IsOpen) { Row(true, "talk", tree, "ends", "went on past 200 answers"); panel.Close(); }
        }

        /// <summary>The next time the story has a conversation, within the deeds to come soon.</summary>
        private Beat Later(string tree) => _plan.Deeds.Skip(_deed).Take(15).SelectMany(b => b.Then.Prepend(b)).FirstOrDefault(b => b.Tree == tree);

        /// <summary>As the walk in Core chooses (StoryWalk.Next).</summary>
        private static string Next(List<OptionView> open, List<string> lines, HashSet<string> said)
        {
            var i = lines.FindIndex(l => open.Any(o => o.Id == l));
            if (i >= 0) { var line = lines[i]; lines.RemoveRange(0, i + 1); return line; }
            lines.Clear();
            return (open.Find(o => o.Exit) ?? open.Find(o => !said.Contains(o.Id)) ?? open.FirstOrDefault())?.Id;
        }

        /// <summary>A closing page's picture is waited for.</summary>
        private IEnumerator Picture()
        {
            var c = Walk.Closing; var t = Now;
            yield return Until(() => !Walk.Telling || !c.Making && c.Still != null && !c.Still.Holding && c.Still.Dark <= 0f, 60f);
            if (Now - t >= 60f) Row(true, "page", c.Order?.Slide, "its picture", $"none in a minute (making: {c.Making})");
        }

        private IEnumerator Dice(DustScreen dust)
        {
            var t = Now; var meant = _ahead.Find(a => a.Kind == Beat.Dust);
            while (dust.IsOpen && dust.Game == null && Now - t < 10f) yield return null;
            yield return Shot($"{Number}_dust");
            while (dust.IsOpen && dust.Game is { Over: false } g && Now - t < 60f)
            {
                if (dust.TheirTurn) dust.PlayTheirTurn();
                else if (g.Run >= 15) dust.Bank();
                else dust.Roll();
                yield return null;
            }
            yield return Until(() => dust.Settled, 10f);
            var won = dust.Game?.Winner == 0;
            _heard.Add(new Beat { Kind = Beat.Dust, Won = won });
            if (meant != null && meant.Won != won) Row(false, "dust", "", meant.Won ? "won" : "lost", won ? "won" : "lost");
            if (dust.IsOpen) dust.Close();
        }

        /// <summary>A fight, the player's side under its allies' own judgement; the story has it won, so its foes are weak and the
        /// player is not: they have a great deal to lose and lose none of it. (It must not be more than they have: whoever is hurt draws
        /// fire by how much of them is left, and one with a hundred times their all drew none, so nobody shot at them and the fight was
        /// called off.)</summary>
        private IEnumerator Fight()
        {
            var c = Walk.Combat; var pit = c.Bout != null; var t = Now; var forced = false; _fightAt = Now;
            var them = c.Enemies.ToList(); var shot = false; var turning = false; var turn = 0f;
            var was = G.Npcs.ToDictionary(n => n.Key, n => JsonConvert.SerializeObject(n.Value));
            _log.Add($"{_at} | a fight with {string.Join(", ", them)}");
            IEnumerator Turn() { yield return c.PlayerTurnByAi(); turning = false; }
            StoryWalk.Arm(G);
            var stout = new Modifier("derived:maxHp", 1000);
            while (c.Active && Now - t < 420f)
            {
                foreach (var u in c.Battle.Units)
                    if (!u.Hostile)
                    {
                        var s = u.C.Sheet;
                        if (u.C.IsPlayer && !(s.FactionMods ??= new List<Modifier>()).Contains(stout)) s.FactionMods.Add(stout);
                        s.Hp = Math.Max(s.Hp, Sheet.Derived(s).MaxHp);
                    }
                    else if (u.Alive) { if (Now - t > 150f) { u.C.Sheet.Hp = 0; forced = true; } else u.C.Sheet.Hp = Math.Min(u.C.Sheet.Hp, 1); }
                foreach (var id in c.Enemies) if (!them.Contains(id)) them.Add(id);
                if (!shot && c.HudUp) { shot = true; yield return Shot($"{Number}_fight"); Seen("a fight", 1f, false, c.Battle.Units.Where(u => u.InFight).Select(c.BodyOf).ToArray()); }
                if (turning && Now - turn > 60f) { turning = false; Row(false, "fight", string.Join(" ", them), "the player's turn ends", "not in a minute"); }
                if (!turning && c.PlayersTurn) { turning = true; turn = Now; Walk.StartCoroutine(Turn()); }
                yield return null;
            }
            if (forced) Row(false, "fight", string.Join(" ", them), "won", $"ended by the test after two and a half minutes ({Now - t:0} s in all)");
            if (c.Active) { Row(true, "fight", string.Join(" ", them), "ends", "did not in " + (Now - t).ToString("0") + " s"); c.Abandon(); }
            G.Pc.Sheet.FactionMods?.Remove(stout);
            if (G.Pc.Sheet.Hp > Sheet.Derived(G.Pc.Sheet).MaxHp) G.Pc.Sheet.Hp = Sheet.Derived(G.Pc.Sheet).MaxHp;
            _fights += Now - t; _fightAt = null;
            // (as the game keeps them: the dead, those who gave up, everyone's wounds)
            var left = G.Npcs.Where(n => !was.TryGetValue(n.Key, out var x) || x != JsonConvert.SerializeObject(n.Value)).ToDictionary(n => n.Key, n => JsonConvert.DeserializeObject<NpcSave>(JsonConvert.SerializeObject(n.Value)));
            var stand = them.Where(id => !left.TryGetValue(id, out var s) || s.Dead != true).Select(id => id + (left.TryGetValue(id, out var s) && s.Yielded == true ? " (out of it)" : "")).ToList();
            if (stand.Count > 0 && !pit) Row(false, "fight", string.Join(" ", stand), "fall", "live: " + (c.LastSummary?.Title ?? "no word of it"));
            _heard.Add(new Beat { Kind = Beat.Fight, Map = Here.Map(G), Said = them, How = pit ? c.LastBout ?? "called" : null, Left = left, Won = !pit || c.LastBout == "won" });
            if (pit && c.LastBout != "won") Row(true, "fight", "the bout with " + string.Join(" ", them), "won", c.LastBout ?? "nothing said");
        }

        // ---- the end

        /// <summary>The last page turned: the credits over the last picture, and then the title.</summary>
        private IEnumerator Ended()
        {
            _at = "the end";
            if (!_core.Finished) { Row(true, "end", "the story", "told to its end", "not"); yield break; }
            yield return Until(() => _boot.Credited != null, 60f);
            if (_boot.Credited == null) { Row(true, "end", "the credits", "come", $"did not ({State()})"); yield break; }
            yield return Wait(2f);
            yield return Shot("credits");
            if (_boot.Credited.IsOpen) _boot.Credited.Close();
            yield return Until(() => _boot.Title is { IsOpen: true }, 60f);
            if (_boot.Title is not { IsOpen: true }) Row(true, "end", "the title", "comes back", $"did not ({State()})");
            foreach (var q in _plan.Closes.Except(StoryPlan.Closed(_core.G))) { var by = Overtaken(q); Row(by == null, "quest", q, "closed by the end", by == null ? "not" : "not: " + by); }
        }

        /// <summary>The planned answer that would have closed a quest and could not be given any more, since a scene the story has later was walked into before it: the order is the
        /// player's own, and no difference (one letter was to go through a door's slot, and the way to somebody led over the line where the scene at that door begins; stretch 6, 2026-12-27).
        /// Null when there is none: then the quest should have closed.</summary>
        private string Overtaken(string closed)
        {
            if (!Registry.Quests.TryGetValue(closed.Substring(0, closed.LastIndexOf('.')), out var quest)) return null;
            var asks = JsonConvert.SerializeObject(quest.Stages);
            for (var i = _from; i < _plan.Deeds.Count; i++)
            {
                var over = _plan.Deeds.Skip(i + 1).FirstOrDefault(d => d.Kind == Beat.Step && _early.Contains(d.Map + "." + d.Id));
                if (over == null) return null;
                foreach (var b in _plan.Deeds[i].Then.Prepend(_plan.Deeds[i]))
                    if (b.Tree != null && Registry.Dialogues.TryGetValue(b.Tree, out var tree))
                        foreach (var id in b.Said)
                            if (!_given.Contains(b.Tree + " " + id) && Brings(tree, id).Any(k => asks.Contains("\"" + k + "\""))) return $"{b.Tree} {id} was to close it, and {over} came first";
            }
            return null;
        }

        /// <summary>What an answer makes known or sets, itself and the page it leads to.</summary>
        private static IEnumerable<string> Brings(DialogueDef tree, string id)
        {
            foreach (var (name, node) in tree.Nodes.Select(n => (n.Key, n.Value)))
                for (var i = 0; i < (node.Options?.Count ?? 0); i++)
                {
                    var o = node.Options[i];
                    if ((o.Id ?? $"{tree.Id}.{name}.{i}") != id) continue;
                    var page = o.Next != null && tree.Nodes.TryGetValue(o.Next, out var next) ? next.Effects : null;
                    foreach (var e in (o.Effects ?? new JArray()).Concat(page ?? new JArray()).OfType<JObject>())
                        foreach (var k in new[] { "learn", "set" }) if (e[k]?.Type == JTokenType.String) yield return (string)e[k];
                }
        }
    }
}
