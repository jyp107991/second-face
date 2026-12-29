using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Dialogue;
using SecondFace.Core.Scene;
using SecondFace.Core.State;
using SecondFace.Core.World;
using SecondFace.Game;
using SecondFace.Game.Play;
using SecondFace.Game.UI;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>
    /// The first hour as a newcomer has it (docs/QA.md, pass one): a new game from the title, and then only what the screen says. They read
    /// the objective, follow the compass where it points at someone, look for a thing the objective names, and where the screen
    /// says neither they try whatever stands nearest: each of those is a "what now" of the report, with how long it lasted. All of it
    /// on foot, every page read at the pace of <see cref="Reading"/>, fights fought by the allies' own judgement at their real strength.
    /// <para><c>test-results/first_hour.csv</c>: the player's own minute (walking and reading, not the machine's), what happened, on
    /// what, and what was seen. Pictures <c>first_*</c> at a phone's shape. It fails when they are left with nothing to do.</para>
    /// </summary>
    public class FirstHourTests : IPrebuildSetup
    {
        public void Setup() => new PlacesPlayTests().Setup();

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            Application.logMessageReceived -= Logged; Time.maximumDeltaTime = 1f / 3f;
            yield return BootTests.Clear();
        }

        /// <summary>The player's own minutes played, and the machine's allowed for it.</summary>
        private const float Hour = 60f, Longest = 150f;
        private const int Pictures = 140;

        private Bootstrap _boot;
        private Walkabout Walk => _boot.Walkabout;
        private GameState G => _boot.Walkabout.Game;
        private readonly List<string> _rows = new();
        private readonly HashSet<string> _logged = new(), _tried = new(), _read = new(), _tips = new();
        private double _seconds;       // the player's
        private float _t0;
        private int _shots, _lost, _defeats, _untappable; private bool _unfought;
        private readonly List<string> _sunk = new();
        private string _aim;

        private static float Now => Time.realtimeSinceStartup;
        private static IEnumerator Wait(float seconds) { var t = Now; while (Now - t < seconds) yield return null; }
        private static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        // ---- the report

        private void Row(string what, string on, string seen = "")
        {
            string Q(string x) => "\"" + (x ?? "").Replace("\"", "'").Replace("\n", " ") + "\"";
            _rows.Add(string.Join(",", (_seconds / 60).ToString("0.0"), ((Now - _t0) / 60).ToString("0.0"), what, Q(on), Q(seen)));
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results")); Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "first_hour.csv"), "minute,machine,what,on,seen\n" + string.Join("\n", _rows) + "\n");
        }

        private void Logged(string text, string trace, LogType type)
        {
            if (type is LogType.Log or LogType.Warning || text == null) return;
            var first = text.Split('\n')[0];
            if (_logged.Add(first) && _logged.Count < 60) Row("error", first, string.Join(" < ", (trace ?? "").Split('\n').Take(3)));
        }

        /// <summary>What a finger there comes to, near to far.</summary>
        internal static string Before(Camera cam, Vector3 at, Transform me)
        {
            var hits = Physics.RaycastAll(cam.ScreenPointToRay(at), 300f, ~0, QueryTriggerInteraction.Collide).Where(h => !h.collider.transform.IsChildOf(me)).OrderBy(h => h.distance);
            return string.Join("; ", hits.Take(4).Select(h => $"{h.distance:0.0} m {h.collider.transform.parent?.name}/{h.collider.name} ({h.collider.GetType().Name}{(h.collider.isTrigger ? ", a trigger" : "")})")) + $"; the thing is {Vector3.Distance(cam.transform.position, cam.ScreenToWorldPoint(at)):0.0} m away";
        }

        private IEnumerator Shot(string what)
        {
            if (_shots >= Pictures) yield break;
            var name = $"first_{_shots++:000}_{what}";
            yield return ScreenshotTests.CaptureWithUi(name, 1600, 720);
            Row("picture", name);
        }

        // ---- what the screen puts before them

        private bool Asks => Walk.Conversation is { IsOpen: true } || Walk.Combat != null && Walk.Combat.Active || Walk.Loot is { IsOpen: true }
                             || Walk.Trade is { IsOpen: true } || Walk.Table is { IsOpen: true } || Walk.Camping is { IsOpen: true };

        /// <summary>Until nothing has happened for a moment; whatever opens is read, answered, fought or closed.</summary>
        private IEnumerator Quiet(float calm = 1.5f)
        {
            var since = Now; var t = Now;
            while (Now - since < calm && Now - t < 900f)
            {
                if (_boot.Title is { IsOpen: true }) yield break;
                if (Walk.Conversation is { IsOpen: true } panel) { yield return Talk(panel); since = Now; continue; }
                if (Walk.Combat != null && Walk.Combat.Active) { yield return Fight(); since = Now; continue; }
                if (Walk.Loot is { IsOpen: true } loot) { yield return Shot("loot"); _seconds += 6; loot.TakeAll(); yield return null; if (loot.IsOpen) loot.Close(); since = Now; continue; }
                if (Walk.Trade is { IsOpen: true } trade) { yield return Shot("trade"); _seconds += 20; trade.Close(); since = Now; continue; }
                if (Walk.Table is { IsOpen: true } table) { yield return Shot("table"); _seconds += 20; table.Close(); since = Now; continue; }
                if (Walk.Camping is { IsOpen: true } camp) { yield return Shot("camp"); _seconds += 10; camp.Close(); since = Now; continue; }
                yield return Cards();
                if (Walk.Busy || !Walk.Ready || !Walk.Placed || _boot.UI.Top != null) since = Now;   // (nor while they are being set down somewhere: the cover is still up and the place not yet seen)
                yield return null;
            }
        }

        /// <summary>The place's text, the tips: read as they come, once.</summary>
        private IEnumerator Cards()
        {
            var hud = _boot.Hud;
            if (hud?.Place is { On: true } card && _read.Add("place:" + card.Showing))
            {
                Row("place text", $"{card.Showing.Length} characters", card.Showing);
                _seconds += Reading.Seconds(card.Showing);
                yield return Shot("place");
            }
            if (_boot.Tip is { Showing: { } tip } && _tips.Add(tip)) { Row("tip", tip); _seconds += 5; yield return Shot("tip"); }
            if (hud?.NoteText is { } note && _read.Add("note:" + note)) Row("note", "", note);
            if (hud?.Bark is { Showing: { } bark } && _read.Add("bark:" + bark)) { Row("bark", "", bark); if (_read.Count(r => r.StartsWith("bark:", StringComparison.Ordinal)) < 4) yield return Shot("bark"); }
        }

        /// <summary>Whoever stands by at a talk stands on the floor, not in it: a foot that finds its ground lower than the floor it is on draws the
        /// hips down after it, 15 cm at most (everybody indoors, until 2026-12-27).</summary>
        private void Feet(string tree)
        {
            foreach (var f in UnityEngine.Object.FindObjectsByType<SecondFace.Game.People.FootPlant>(FindObjectsSortMode.None))
            {
                if (Flat(f.transform.position, Walk.Walker.transform.position) > 5f) continue;
                var foot = f.transform.position; var found = Physics.Raycast(foot + Vector3.up * 0.45f, Vector3.down, out var under, 1.125f, f.Ground, QueryTriggerInteraction.Ignore);
                Row("feet", tree, FormattableString.Invariant($"{f.Sink * 100:0.0} cm; stands {(found ? (foot.y - under.point.y) * 100 : float.NaN):0.0} cm over {(found ? under.collider.name : "nothing")}"));
                if (f.Sink < -0.1f) _sunk.Add($"{tree}: {f.Sink * 100:0} cm");
            }
        }

        /// <summary>A conversation read as a curious newcomer reads one: every page to its end, the first answer they have not given,
        /// a check only when they pass it, and the way out when there is nothing new.</summary>
        private IEnumerator Talk(DialoguePanel panel)
        {
            var tree = panel.Tree; var pages = 0; var words = 0; var said = new HashSet<string>(); var last = ""; var same = 0;
            while (panel.IsOpen && pages < 60)
            {
                var t = Now;
                while (panel.IsOpen && (panel.Held || panel.View == null) && Now - t < 40f) yield return null;
                if (!panel.IsOpen) break;
                panel.Finish();
                yield return null; yield return null;
                var v = panel.View;
                _seconds += v.Text.Length / Reading.PerSecond + v.Options.Sum(o => o.Text.Length) / Reading.PerSecond + 1.5;
                words += v.Text.Split(' ').Length; pages++;
                if (pages == 1 || panel.More) { if (pages == 1) yield return Wait(ConversationCamera.Blend + 0.2f); yield return Shot(pages == 1 ? "talk" : "talk_long"); if (pages == 1) Feet(tree); }
                if (v.Text == last) { if (++same == 3) Row("loop", tree, v.Text); } else same = 0;
                last = v.Text;
                var open = v.Options.Where(o => !o.Locked).ToList();
                if (open.Count == 0) { Row("no way on", tree, v.Text); panel.Close(); break; }
                var next = open.Find(o => !o.Exit && !o.Seen && !said.Contains(o.Id) && (o.CheckLabel == "" || o.CheckMet))
                           ?? open.Find(o => o.Exit) ?? open.Find(o => !said.Contains(o.Id)) ?? open[0];
                if (pages > 24) next = open.Find(o => o.Exit) ?? next;
                said.Add(next.Id);
                if (pages <= 3 || next.Exit) Row("says", tree, next.Text);
                panel.Choose(next.Id);
                yield return null;
            }
            if (panel.IsOpen) { Row("loop", tree, "sixty pages and no end"); panel.Close(); }
            Row("talked", tree, $"{pages} pages, {words} words");
        }

        private IEnumerator Fight()
        {
            var c = Walk.Combat; var t = Now; var turns = 0; var shot = 0;
            Row("fight", $"{c.Enemies.Count()} against them", $"hp {G.Pc.Sheet.Hp}");
            while (c.Active && Now - t < 600f)
            {
                if (c.HudUp && shot == 0 || turns == 3 && shot == 1) { shot++; yield return Shot("fight"); }
                if (_boot.Tip is { Showing: { } tip } && _tips.Add(tip)) { Row("tip", tip); yield return Shot("tip"); }
                if (c.PlayersTurn) { turns++; _seconds += 15; yield return c.PlayerTurnByAi(); }
                yield return null;
            }
            _seconds += turns * 8;
            Row("fought", c.Active ? "not over in ten minutes" : "over", $"{turns} turns, hp {G.Pc.Sheet.Hp}");
            // (on a machine that draws a frame a second ten minutes are two rounds: broken off, it began again at once, ten times over, and the hour's last
            // eight minutes were nothing else; run 52397907412)
            if (c.Active) { _unfought = true; c.Abandon(); }
            yield return Wait(3f);
        }

        // ---- where to next

        private sealed class Lead { public Interactable It; public string Why; }

        private List<Interactable> Things()
        {
            var me = Walk.Walker.transform.position;
            return UnityEngine.Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None)
                .Where(i => i.isActiveAndEnabled && i.Verbs.Any(v => Doing.Contains(v) && !i.Closed.Contains(v)) && Flat(i.transform.position, me) < 140f)
                .OrderBy(i => Flat(i.transform.position, me)).ToList();
        }
        private static readonly string[] Doing = { "talk", "look", "open", "use", "take", "sit", "sleep" };

        private static IEnumerable<string> Words(string x) => (x ?? "").ToLowerInvariant().Split(' ', ',', '.', '\'', '(', ')', '-', ':').Where(w => w.Length > 3 && !Plain.Contains(w)).Select(w => w.TrimEnd('s'));
        private static readonly HashSet<string> Plain = new() { "with", "what", "find", "from", "that", "when", "then", "them", "they", "their", "your", "back", "both", "done", "have", "something", "someone", "about", "into", "over", "help" };

        /// <summary>What the story had come to when a thing was last gone to: where the compass still points once something has changed
        /// ("go to the box", when who stood before it has gone), a player goes again.</summary>
        private readonly Dictionary<string, int> _when = new();
        private int Story() => G.Flags.Count;
        private bool Fresh(Interactable i) => !_tried.Contains(i.Id) || _when.TryGetValue(i.Id, out var then) && then != Story();

        private Lead Next(NoteItem objective)
        {
            var things = Things().Where(i => !_tried.Contains(i.Id)).ToList();
            // someone the compass points at
            if (_boot.HudState?.Bearing != null && objective?.At?.Npc is { } npc && Walk.People?.Of(npc) is { } who && who.GetComponent<Interactable>() is { } p && Fresh(p)) return new Lead { It = p, Why = "the compass" };
            if (_boot.HudState?.Bearing != null && objective?.At is { Thing: { } thing } at && Walk.Thing(at.Map, thing) is { } t && Fresh(t)) return new Lead { It = t, Why = "the compass" };
            // (several it may be: the nearest of those about, whom the needle is on)
            if (_boot.HudState?.Bearing != null && objective?.At?.Among is { Length: > 0 } some
                && some.Select(n => Walk.People?.Of(n)).Where(w => w != null).Select(w => w.GetComponent<Interactable>()).Where(i => i != null && Fresh(i))
                    .OrderBy(i => Flat(i.transform.position, Walk.Walker.transform.position)).FirstOrDefault() is { } one) return new Lead { It = one, Why = "the compass" };
            // something or someone the objective names
            var named = Words(objective?.Text).ToHashSet();
            var best = things.Select(i => (i, n: Words(i.Title).Count(named.Contains))).Where(x => x.n > 0).OrderByDescending(x => x.n).FirstOrDefault();
            if (best.i != null) return new Lead { It = best.i, Why = "its name" };
            return things.Count > 0 ? new Lead { It = things[0], Why = "nothing better to do" } : null;
        }

        /// <summary>How long the bot walks without coming nearer (the way round a building), and stands without a step, before it gives a thing up:
        /// seconds of the game.</summary>
        private const double NoNearer = 30.0, NoStep = 5.0;

        private IEnumerator Go(Interactable it, string why)
        {
            var id = it.Id; var title = it.Title; _tried.Add(id); _when[id] = Story();
            var from = Walk.Walker.transform.position; var t = Now; var walked = 0f; var last = from;
            if (!NavMesh.SamplePosition(it.transform.position, out var hit, 4f, NavMesh.AllAreas)) { Row("out of reach", title, "no ground to stand on by it"); yield break; }
            var shot = false;
            // (given up when it comes no nearer for a while, or after ten minutes. The while is the game's own, not the machine's: a runner that draws a
            // frame in a second and more had walked a few steps of the way round when ninety of its seconds were up, and three shelves and the sheriff
            // were written down as out of reach, 2026-12-26)
            var nearest = float.PositiveInfinity; var set = Now; var clock = Time.timeAsDouble; var frames = 0; var sent = 0;
            var came = clock; var went = clock;   // (when it last came nearer, and last took a step)
            while (it != null && Time.timeAsDouble - came < NoNearer && Time.timeAsDouble - went < NoStep && Now - set < 600f && Flat(Walk.Walker.transform.position, it.transform.position) > 2.4f)
            {
                var gap = Flat(Walk.Walker.transform.position, it.transform.position);
                if (gap < nearest - 1f) { nearest = gap; came = Time.timeAsDouble; }
                if (Asks) { yield return Quiet(0.5f); came = went = Time.timeAsDouble; if (_boot.Title is { IsOpen: true }) yield break; continue; }
                if (!Walk.Placed) yield break;
                if (Walk.Walker.Goal is not { } goal || Flat(goal, it.transform.position) > 2.5f) { sent++; if (!Walk.Walker.GoTo(it.transform.position)) break; }
                yield return Cards();
                var here = Walk.Walker.transform.position; var step = Flat(here, last); if (step < 5f) walked += step; if (step > 0.01f) went = Time.timeAsDouble; last = here; frames++;
                if (!shot && walked > 12f) { shot = true; yield return Shot("walk"); }
                yield return null;
            }
            _seconds += walked / (walked > Walker.JogBeyond ? Walker.JogSpeed : Walker.WalkSpeed);
            if (it == null) yield break;
            var off = Flat(Walk.Walker.transform.position, it.transform.position);
            if (off > 3.2f) { Row("out of reach", title, $"{off:0.0} m short after {walked:0} m, {frames} frames of {(Time.timeAsDouble - clock) / Mathf.Max(1, frames):0.00} s, sent {sent} times; at {WorldOrigin.ToWorld(Walk.Walker.transform.position)}, the way {Walk.Walker.Agent.pathStatus}"); yield break; }
            yield return Wait(1f);
            if (it == null || Asks) yield break;
            // can a finger find it from the game's own view?
            var cam = Camera.main; var at = cam.WorldToScreenPoint(it.transform.position + Vector3.up * 0.9f);
            var under = at.z > 0f ? Interactable.Near(cam, at, Walk.Walker.transform) : null;
            if (under != it) { _untappable++; Row("not under the finger", title, under != null ? under.Title : at.x < 0 || at.y < 0 || at.x > cam.pixelWidth || at.y > cam.pixelHeight ? "off the screen" : "before it: " + Before(cam, at, Walk.Walker.transform)); }
            var verb = Doing.First(v => it.Verbs.Contains(v) && !it.Closed.Contains(v));
            Row("goes to", title, $"{verb}; by {why}; {walked:0} m");
            _seconds += 2;
            it.Choose(verb);
            t = Now; while (Now - t < 12f && !Asks && Walk != null && !Walk.Busy) { yield return Cards(); yield return null; if (Now - t > 3f && _boot.Hud.NoteText != null) break; }
        }

        [UnityTest, Timeout(12000000)]
        public IEnumerator ANewcomerIsNeverLost()
        {
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived += Logged;
            _t0 = Now; Time.maximumDeltaTime = Bootstrap.LongestStep;   // (as the app has it)
            yield return PhoneShape.Take();
            yield return KnockTests.NewGame(b => _boot = b);
            _seconds = 120;   // (the title, and making somebody of their own)
            var most = 0f; var since = 0.0; var stuck = false;
            while (_seconds < Hour * 60 && Now - _t0 < Longest * 60f && !_unfought)
            {
                yield return Quiet();
                if (_boot.Title is { IsOpen: true })
                {
                    Row("defeated", "", "the title; on with Continue"); yield return Shot("defeat");
                    if (++_defeats > 3) break;
                    BootTests.Press(_boot.Title.ContinueButton); _seconds += 20;
                    var t = Now; yield return Wait(2f); while (Now - t < 300f && !(Walk != null && Walk.Placed && Walk.Ready)) yield return null;
                    _tried.Clear(); continue;
                }
                yield return Wait(1.2f);   // (the HUD is brought up to date once a second)
                var s = _boot.HudState; var page = Notebook.Quests(G, Registry.Quests).Find(e => e.Id == Notebook.Tracked(G, Registry.Quests));
                var objective = Notebook.Next(page); var aim = $"{G.LocationId}|{s?.Quest}|{s?.Objective}";
                if (aim != _aim)
                {
                    if (_aim != null && _lost > 0) Row("found again", s?.Objective, $"after {_lost} tries, {(_seconds - since) / 60:0.0} min");
                    _aim = aim; _tried.Clear(); _lost = 0; since = _seconds;
                    Row("objective", $"{s?.Quest}: {s?.Objective}", $"{s?.Place}{(s?.Where != null ? " > " + s.Where : "")}; bearing {(s?.Bearing is { } b ? b.ToString("0") : "none")}; {s?.Clock} day {s?.Day}");
                    if (string.IsNullOrEmpty(s?.Objective)) Row("what now", "", "the screen asks for nothing");
                    yield return Shot("objective");
                }
                // another place: by the map
                if (s?.Where != null && Wayfinder.Place(Walk, objective?.At) is { } to && _tried.Add("way:" + to))
                {
                    Row("sets out", s.Where);
                    _boot.OpenMap(); yield return Wait(1f); yield return Shot("map"); _seconds += 15;
                    if (_boot.UI.Top is MapScreen m) m.Close();
                    yield return null;
                    var before = G.LocationId; _boot.TravelTo(before, to);
                    var t = Now; yield return Wait(1f);
                    while (Now - t < 400f && !Walk.Placed) yield return null;
                    if (G.LocationId == before)
                    {
                        Row("does not set out", s.Where, _boot.Hud.NoteText);
                        // (told "not now" with somebody on their way to them, a player tries again when that is over; the test asked once, and had
                        // nothing left to do, 2026-12-27)
                        if (_tried.Add($"again {_tried.Count(x => x.StartsWith("again "))}") && _tried.Count(x => x.StartsWith("again ")) <= 3) { _tried.Remove("way:" + to); _seconds += 10; yield return Wait(8f); }
                    }
                    else { yield return Wait(2f); yield return Shot("arrives"); }
                    continue;
                }
                // who it is met with has gone to bed, and the screen says until when: a player rests till then
                if (!string.IsNullOrEmpty(s?.Waits) && Wayfinder.Waits(Walk, objective?.At) is { } rest && _tried.Add($"rest:{s.Day}"))
                {
                    var hours = Mathf.Max(1, Mathf.CeilToInt((float)((rest.Until - G.Minutes / 60.0 % 24 + 24) % 24)));
                    var camp = Walk.OpenCamp(); yield return Wait(1f);
                    if (camp is { IsOpen: true })
                    {
                        Row("rests", s.Objective, $"{s.Waits}; {hours} h from {s.Clock}");
                        camp.Rest(hours); yield return null; yield return Shot("rests"); _seconds += 15; camp.Close(); _tried.RemoveWhere(x => !x.StartsWith("rest:"));
                        continue;
                    }
                    Row("cannot rest", s.Objective, _boot.Hud.NoteText);
                }
                var next = Next(objective);
                if (next == null) { Row("stuck", s?.Objective, "everything about has been tried"); stuck = true; yield return Shot("stuck"); break; }
                if (next.Why == "nothing better to do") { _lost++; if (_lost == 1) { Row("what now", s?.Objective, "neither the compass nor a name to go by"); } }
                yield return Go(next.It, next.Why);
                most = Mathf.Max(most, (float)(_seconds - since) / 60f);
            }
            Row("the end", $"{_seconds / 60:0} of the player's minutes", $"{(Now - _t0) / 60:0} of the machine's; {_defeats} defeats; {_untappable} not under the finger;{(_unfought ? " a fight not fought to its end, and the hour ended with it;" : "")} longest on one objective {most:0.0} min; at {G.LocationId}");
            yield return Shot("end");
            Debug.Log("FirstHour: " + _rows[^2]);
            Assert.That(stuck, Is.False, "left with nothing to do (test-results/first_hour.csv)");
            Assert.That(_rows.Count(r => r.Contains(",loop,") || r.Contains(",no way on,")), Is.Zero, "conversations that go nowhere (test-results/first_hour.csv)");
            Assert.That(_sunk, Is.Empty, "people who stand in the floor");
        }
    }
}
