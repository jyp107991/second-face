using System.Collections;
using System.Collections.Generic;
using SecondFace.Core.Combat;
using SecondFace.Game.People;
using SecondFace.Game.World;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AI;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// The fight's standing bodies carved into the NavMesh (the carving build, ruled 2026-12-02). Every living fighter who is not acting
    /// stands with its agent off and a carving obstacle at its logical place, so the one who acts walks paths that go round them (never
    /// through them, as the agents' avoidance once pushed a standing body off its place and bent the mover off its planned path). The
    /// obstacle is a body of its own at the place, never on the body (root motion must not move it): a capsule of the body's own agent
    /// radius plus the largest mover's, less the bake's (<see cref="PlaceNav.AgentRadius"/>: the bake already keeps every agent's centre
    /// that far from an edge), so a mover's centre stays their two radii from the standing body's and nothing overlaps. The one acting has
    /// its carve cleared and its agent back at its turn's start, waited for frame by frame within the turn's own opening presentation; the
    /// hand-over to the next waits for every body still walking to stand, and carves it. Bystanders inside the fight's area are held and
    /// carved the same way, and let go last. A carve made or cleared is verified each frame (the mesh's nearest point to its place) and its
    /// frames are kept (the tests read them); a change not verified within the presentation is logged as an error and the turn goes on.
    /// </summary>
    public sealed partial class Combat
    {
        /// <summary>A carve's height (m): the body's, as the agents'.</summary>
        public const float CarveHeight = 1.8f;
        /// <summary>A carve cleared: the mesh's nearest point to its place within this of it, flat (m; a standing body within it is on its place).</summary>
        public const float CarveSlack = 0.01f;

        /// <summary>The agents the fight holds off (standing fighters and held bystanders): nothing else turns them back on while it does
        /// (the routines, the walker's settling, a ragdoll's end, a get-up's end).</summary>
        public static readonly HashSet<NavMeshAgent> HeldAgents = new();
        /// <summary>Whether the fight holds this agent off.</summary>
        public static bool Holds(NavMeshAgent a) => a != null && HeldAgents.Contains(a);

        private sealed class Carve
        {
            public GameObject Go;
            /// <summary>The place, in Unity's terms (moved with a rebase) and in the battle's (the unit's logical place when carved).</summary>
            public Vector3 At; public double X, Z;
            /// <summary>The obstacle's radius and the hole it cuts in the mesh (the obstacle's plus the bake's), m.</summary>
            public float Radius, Hole;
            public string Who;
        }

        // TEMP u50b4 (S3, ruled 2026-12-03 16:25Z): a planned step the mesh clamped: the mover's own carve, its change asked and whether it is
        // on the mesh yet, the mesh's distance from the body and the step's end, and any carve either lies in
        internal string T45Clamp(BattleUnit u, Vector3 at, Vector3 to)
        {
            var sb = new System.Text.StringBuilder(); var id = u?.C?.Id;
            if (u != null && _carves.TryGetValue(u, out var own))
            {
                var ob = own.Go != null ? own.Go.GetComponent<NavMeshObstacle>() : null;
                sb.Append($"own carve {Flat(own.At, at):0.000} m from the body (go {(own.Go != null && own.Go.activeInHierarchy)}, obstacle {(ob != null ? $"enabled {ob.enabled}, carving {ob.carving}" : "none")})");
            }
            else sb.Append("no own carve");
            Change last = null; foreach (var p in _pending) if (p.Who == id) last = p;
            sb.Append(last != null ? $"; its {(last.Made ? "carve" : "clear")} asked f{last.Frame} (+{Time.frameCount - last.Frame}) not yet on the mesh" : "; nothing of its own pending");
            for (var i = _t42h.Count - 1; i >= 0; i--) if (_t42h[i].Who == id) { sb.Append($"; its last change asked f{_t42h[i].F} ({(_t42h[i].Made ? "carve" : "clear")})"); break; }
            sb.Append(NavMesh.SamplePosition(at, out var h0, 2f, NavMesh.AllAreas) ? $"; the mesh {Flat(h0.position, at) * 1000f:0.0} mm from the body" : "; no mesh within 2 m of the body");
            sb.Append(NavMesh.SamplePosition(to, out var h1, 2f, NavMesh.AllAreas) ? $", {Flat(h1.position, to) * 1000f:0.0} mm from the step's end" : ", none within 2 m of the step's end");
            foreach (var c in _allCarves) if (c != null && Flat(c.At, at) < c.Hole) sb.Append($"; the body inside {c.Who}'s carve ({Flat(c.At, at):0.000} of {c.Hole:0.000} m)");
            foreach (var c in _allCarves) if (c != null && Flat(c.At, to) < c.Hole) sb.Append($"; the step's end inside {c.Who}'s carve ({Flat(c.At, to):0.000} of {c.Hole:0.000} m)");
            return sb.ToString();
        }

        // TEMP u50b6 (S3 probe): the fight's carve changes asked this frame or the last within r of a place, and those still pending there
        internal string T46Asked(Vector3 at, float r)
        {
            var sb = new System.Text.StringBuilder(); var n = 0;
            for (var i = _t42h.Count - 1; i >= 0; i--)
            {
                var h = _t42h[i]; if (h.F < Time.frameCount - 1) break;
                if (Flat(h.At, at) <= r) { n++; sb.Append($" [asked {h.Who} {(h.Made ? "make" : "clear")} f{h.F}, {Flat(h.At, at):0.000} m, hole {h.Hole:0.000}]"); }
            }
            foreach (var p in _pending) if (Flat(p.At, at) <= r) { n++; sb.Append($" [pending {p.Who} {(p.Made ? "make" : "clear")} f{p.Frame}, {Flat(p.At, at):0.000} m]"); }
            return n == 0 ? " none asked this frame or the last, none pending" : sb.ToString();
        }

        private sealed class Change { public Vector3 At; public float Hole; public bool Made; public int Frame; public float Time; public string Who; }

        private readonly Dictionary<BattleUnit, Carve> _carves = new();
        private readonly Dictionary<Townsperson, (Carve Carve, bool WasHeld)> _bystanders = new();
        private readonly List<Carve> _allCarves = new();
        private readonly List<Change> _pending = new();
        /// <summary>The fighters' own townspeople (never bystanders).</summary>
        private readonly HashSet<Townsperson> _fighting = new();
        private Transform _carveRoot;
        /// <summary>The largest radius of the fight's movers' agents (m): every carve is cut for it.</summary>
        private float _moverR = 0.3f;
        /// <summary>The turn's opening presentation (s), the bound on a carve's change (<see cref="HandOver"/>).</summary>
        private float _carveBound = 0.45f;

        /// <summary>Carve changes verified since the game began, the most frames one took, every change's frames, and the changes not verified
        /// within the turn's presentation (each logged as an error; the tests read these).</summary>
        public int CarveChanges { get; private set; }
        public int CarveFramesMax { get; private set; }
        public readonly List<int> CarveFrames = new();
        public int CarveErrors { get; private set; }
        /// <summary>The NavMesh changed under the fight (a build landed, a rebase moved it), since the game began.</summary>
        public int NavChanges { get; private set; }
        /// <summary>Heights asked at a trial's places and not kept (<see cref="PlaceY(BattleUnit)"/>; tests: a trial was made, so the cache's
        /// staying as it was proves something).</summary>
        public int TrialHeights { get; private set; }

        /// <summary>The obstacle's radius for a body of agent radius <paramref name="own"/>: its own plus the largest mover's less the bake's.</summary>
        private float CarveR(float own) => Mathf.Max(0.01f, own + _moverR - PlaceNav.AgentRadius);

        private NavMeshAgent AgentOf(BattleUnit u)
        {
            if (u == null) return null;
            if (u == _player) return Walkabout != null && Walkabout.Walker != null ? Walkabout.Walker.Agent : null;
            return _people.TryGetValue(u, out var p) && p != null ? p.Agent : null;
        }

        /// <summary>The unit's logical place on the ground (its height kept from before its carve).</summary>
        private Vector3 PlaceOf(BattleUnit u) => WorldOrigin.ToUnity(u.PX, PlaceY(u), u.PZ);

        /// <summary>The turn's opening presentation, as the hand-over plays it (ruled 2026-12-02): the camera's ease to the one acting where it
        /// moves (<see cref="CombatCamera.BaseFocusSeconds"/> at the pace's speed), else the turn's opening beat.</summary>
        private float HandOver(BattleUnit u, bool theirs, bool visible)
        {
            var moves = _camera != null && BodyOf(u) != null && _pace.Frames(theirs) && visible;
            return moves ? CombatCamera.BaseFocusSeconds / Mathf.Max(0.1f, _pace.Speed) : _pace.Seconds(OpeningBeat, theirs && visible);
        }
        /// <summary>The other side's turn's opening beat (s, at the pace).</summary>
        private const float OpeningBeat = 0.35f;

        // ---- making and clearing ----------------------------------------------------------------------------------------

        private Carve Cut(Vector3 at, double x, double z, float own, string who)
        {
            if (_carveRoot == null) { _carveRoot = new GameObject("fight carves").transform; _carveRoot.SetParent(transform, false); }
            var go = new GameObject($"carve {who}");
            T51Cuts++;   // TEMP R3
            go.transform.SetParent(_carveRoot, true);
            go.transform.position = at;
            var r = CarveR(own);
            var o = go.AddComponent<NavMeshObstacle>();
            o.shape = NavMeshObstacleShape.Capsule; o.radius = r; o.height = CarveHeight; o.center = new Vector3(0f, CarveHeight * 0.5f, 0f);
            o.carveOnlyStationary = false; o.carving = true;
            var c = new Carve { Go = go, At = at, X = x, Z = z, Radius = r, Hole = r + PlaceNav.AgentRadius, Who = who };
            _allCarves.Add(c);
            Changed(c, true);
            return c;
        }

        private void Uncut(Carve c)
        {
            if (c == null) return;
            _allCarves.Remove(c);
            if (c.Go != null) Destroy(c.Go);
            T51Clears++;   // TEMP R3
            Changed(c, false);
        }

        private void Changed(Carve c, bool made)
        {
            _pending.RemoveAll(p => p.Who == c.Who && (p.At - c.At).sqrMagnitude < 1e-6f);
            _pending.Add(new Change { At = c.At, Hole = c.Hole, Made = made, Frame = Time.frameCount, Time = Time.time, Who = c.Who });
            if (_t42h.Count < 20000) _t42h.Add((Time.frameCount, Time.time, c.Who, made, c.At, c.Hole));   // TEMP u50x (type 3)
            // (the battle's paths were found round the carves as they stood: on every change they are found afresh)
            _battle?.ClearPaths();
        }

        /// <summary>The changes not yet verified, each checked: a hole made when the mesh's nearest point to its place is the hole's own
        /// radius off, less a centimetre; cleared when it is within a centimetre of it.</summary>
        private void VerifyCarves(bool settle = true)
        {
            for (var i = _pending.Count - 1; i >= 0; i--)
            {
                var p = _pending[i];
                bool ok;
                if (p.Made) ok = !NavMesh.SamplePosition(p.At, out var hit, p.Hole + 0.5f, NavMesh.AllAreas) || Flat(hit.position, p.At) >= p.Hole - CarveSlack;
                else ok = NavMesh.SamplePosition(p.At, out var hit, 1f, NavMesh.AllAreas) && Flat(hit.position, p.At) <= CarveSlack;
                if (!ok) continue;
                var frames = Time.frameCount - p.Frame;
                CarveChanges++; CarveFramesMax = Mathf.Max(CarveFramesMax, frames);
                if (CarveFrames.Count < 100000) CarveFrames.Add(frames);
                _pending.RemoveAt(i);
            }
            if (settle && _shifts.Count > 0) SettleShifts();
            for (var i = _t42late.Count - 1; i >= 0; i--)   // TEMP u50x (type 3): a late change watched until it verifies (or 3 s)
            {
                var p = _t42late[i]; bool ok; Vector3 hp = Vector3.zero; var got = false;
                if (p.Made) { got = NavMesh.SamplePosition(p.At, out var hit, p.Hole + 0.5f, NavMesh.AllAreas); hp = hit.position; ok = !got || Flat(hit.position, p.At) >= p.Hole - CarveSlack; }
                else { got = NavMesh.SamplePosition(p.At, out var hit, 1f, NavMesh.AllAreas); hp = hit.position; ok = got && Flat(hit.position, p.At) <= CarveSlack; }
                if (ok || Time.time - p.Time > 3f) { Debug.Log($"TRACE42c: {p.Who} late {(p.Made ? "make" : "clear")} {(ok ? "VERIFIED" : "STILL NOT")} at f+{Time.frameCount - p.Frame} t+{Time.time - p.Time:0.000} s (nearest {(got ? Flat(hp, p.At) * 1000f : -1f):0.0} mm)"); _t42late.RemoveAt(i); }
            }
        }

        // TEMP u50x (diagnostic run, ruled 2026-12-03): type 3, a carve change not verified within the hand-over: its state and history
        private readonly List<(int F, float T, string Who, bool Made, Vector3 At, float Hole)> _t42h = new();
        private readonly List<Change> _t42late = new();
        private void T42Late(Change p)
        {
            _t42late.Add(p);
            var sb = new System.Text.StringBuilder();
            var got = NavMesh.SamplePosition(p.At, out var hit, 1f, NavMesh.AllAreas);
            sb.Append($"TRACE42c: {p.Who} {(p.Made ? "make" : "clear")} at ({p.At.x:0.0000},{p.At.y:0.0000},{p.At.z:0.0000}) hole {p.Hole:0.000} f{p.Frame} t{p.Time:0.000} now f{Time.frameCount} t{Time.time:0.000} bound {_carveBound:0.000}; nearest mesh {(got ? $"({hit.position.x:0.0000},{hit.position.y:0.0000},{hit.position.z:0.0000}) flat {Flat(hit.position, p.At) * 1000f:0.0} mm dy {(hit.position.y - p.At.y) * 1000f:0.0} mm" : "none within 1 m")}; NavChanges {NavChanges}");
            sb.Append(" || pending:"); foreach (var q in _pending) sb.Append($" [{q.Who} {(q.Made ? "make" : "clear")} f{q.Frame} d {Flat(q.At, p.At):0.000}]");
            sb.Append(" || carves within 2 m:"); foreach (var c in _allCarves) if (Flat(c.At, p.At) < 2f) sb.Append($" [{c.Who} d {Flat(c.At, p.At):0.000} hole {c.Hole:0.000} go {(c.Go != null ? 1 : 0)}]");
            sb.Append(" || units' carves:"); foreach (var kv in _carves) if (Flat(kv.Value.At, p.At) < 2f) sb.Append($" [{kv.Key.C?.Id} alive {(kv.Key.Alive ? 1 : 0)} d {Flat(kv.Value.At, p.At):0.000}]");
            sb.Append(" || obstacles within 2 m:");
            foreach (var o in Object.FindObjectsByType<NavMeshObstacle>(FindObjectsSortMode.None))
                if (o != null && Flat(o.transform.position, p.At) < 2f) sb.Append($" [{o.name} carving {(o.carving ? 1 : 0)} en {(o.enabled && o.gameObject.activeInHierarchy ? 1 : 0)} d {Flat(o.transform.position, p.At):0.000} r {o.radius:0.000} shape {o.shape}]");
            sb.Append(" || agents within 1.5 m:");
            foreach (var a in Object.FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None))
                if (a != null && Flat(a.transform.position, p.At) < 1.5f) sb.Append($" [{a.name} en {(a.enabled ? 1 : 0)} held {(Holds(a) ? 1 : 0)} d {Flat(a.transform.position, p.At):0.000}]");
            sb.Append($" || history of {p.Who}:"); var n = 0;
            for (var i = _t42h.Count - 1; i >= 0 && n < 10; i--) { var h = _t42h[i]; if (h.Who != p.Who) continue; n++; sb.Append($" [f{h.F} t{h.T:0.000} {(h.Made ? "make" : "clear")} ({h.At.x:0.000},{h.At.z:0.000}) d {Flat(h.At, p.At):0.000}]"); }
            sb.Append(" || changes within 2 m in the last 3 s:");
            for (var i = _t42h.Count - 1; i >= 0; i--) { var h = _t42h[i]; if (Time.time - h.T > 3f) break; if (Flat(h.At, p.At) < 2f) sb.Append($" [{h.Who} f{h.F} {(h.Made ? "make" : "clear")} d {Flat(h.At, p.At):0.000}]"); }
            Debug.Log(sb.ToString());
        }

        /// <summary>The frames a carve's change takes to reach the mesh: Unity applies an obstacle's carve in the NavMesh update after the
        /// frame it changed, and the query sees it the frame after (ruled 2026-12-02 after u32: a bound of time alone, 0.05 s for a skipped
        /// beat, is shorter than an editor's frame, and a phone's hitch would do the same).</summary>
        private const int CarveLatencyFrames = 2;

        /// <summary>A change given up on: both its beat's time (<see cref="_carveBound"/>) and the carve's own latency in frames
        /// (<see cref="CarveLatencyFrames"/>) have passed since it was made.</summary>
        private bool Late(Change p) => Time.time - p.Time >= _carveBound && Time.frameCount - p.Frame >= CarveLatencyFrames;

        /// <summary>Waits frame by frame until every carve change is verified, each within <see cref="_carveBound"/> of its making (the turn's
        /// opening presentation); one that is not is logged as an error and given up (never a hang).</summary>
        private IEnumerator CarvesSettled()
        {
            while (true)
            {
                VerifyCarves();
                if (_pending.Count == 0) yield break;
                var late = false;
                foreach (var p in _pending) if (Late(p)) late = true;
                if (late)
                {
                    foreach (var p in _pending)
                    {
                        if (!Late(p)) continue;
                        CarveErrors++;
                        T42Late(p);   // TEMP u50x (type 3)
                        Debug.LogError($"Combat: a carve not {(p.Made ? "made" : "cleared")} within the hand-over's {_carveBound:0.00} s ({p.Who}, {Time.frameCount - p.Frame} frames): the fight goes on");
                    }
                    _pending.RemoveAll(Late);
                    if (_pending.Count == 0) yield break;
                }
                yield return null;
            }
        }

        // ---- the fighters -----------------------------------------------------------------------------------------------

        /// <summary>A living fighter standing: its agent stopped, put on its logical place and turned off, and its carve cut there.</summary>
        private void Stand(BattleUnit u)
        {
            if (u == null || !u.Alive || _carves.ContainsKey(u) || Shifting(u)) return;
            // (ruled 2026-12-03: not while a clip's root is applying; its end's shift stands it, on its new place)
            if (ViewOf(u) is SecondFace.Game.Fighting.AnimatedUnitView { LeadingIn: false } av && av.Fighter != null && av.Fighter.Applying != null) return;
            var body = BodyOf(u);
            if (body == null) return;
            var at = PlaceOf(u);   // (its height first, from the uncarved mesh: inside its own hole the mesh's nearest point is the hole's edge)
            var ag = AgentOf(u);
            if (ag != null)
            {
                HeldAgents.Add(ag);
                if (ag.enabled)
                {
                    if (ag.isOnNavMesh)
                    {
                        ag.ResetPath(); ag.velocity = Vector3.zero;
                        var off = Flat(body.position, at);
                        if (off > PlaceholderUnitView.SettleMax) Debug.LogWarning($"Combat: {u.C.Id} put onto its place from {off:0.000} m as it stands");
                        T46W.Warp(ag, at, "Stand");   // TEMP u50b5 (S3): the recorder
                    }
                    ag.enabled = false;
                }
            }
            _carves[u] = Cut(at, u.PX, u.PZ, ag != null ? ag.radius : PlaceNav.AgentRadius, u.C.Id);
        }

        /// <summary>The acting unit's carve cleared (its agent comes back once the clear is verified: <see cref="Unstood"/>).</summary>
        private void Uncarve(BattleUnit u)
        {
            if (u == null || !_carves.TryGetValue(u, out var c)) return;
            _carves.Remove(u);
            Uncut(c);
        }

        /// <summary>The turn's start for the one acting: its carve's clear (and any other change under way) waited for, then its agent on
        /// and put on its logical place. A body on the ground or getting up keeps its agent off (the get-up gives it back).</summary>
        private IEnumerator Unstood(BattleUnit u)
        {
            if (_pending.Count > 0) yield return CarvesSettled();
            var ag = AgentOf(u);
            if (ag == null || !HeldAgents.Contains(ag) || _carves.ContainsKey(u)) yield break;
            if (ViewOf(u) is { Grounded: true }) yield break;
            HeldAgents.Remove(ag);
            ag.enabled = true;
            if (!T46W.Warp(ag, PlaceOf(u), "Unstood")) Debug.LogError($"Combat: {u.C.Id}'s agent not put back on the mesh at its place");
        }

        /// <summary>The hand-over (D1, D2): every body still walking a walk begun without waiting stands first (its own bound), then every
        /// living fighter not yet carved is carved at its place.</summary>
        private IEnumerator StandAll()
        {
            if (_battle == null) yield break;
            _turnUnit = null;
            foreach (var u in _battle.Units)
                if (_views.TryGetValue(u, out var v) && v != null && v.Moving) { yield return Arrive(u); yield return Stood(u); }
            foreach (var u in _battle.Units) if (u.Alive) Stand(u);
        }

        /// <summary>A fighter fallen (dead or down: Core no longer blocks it) loses its carve at once (D6: the next decision waits for the clear).</summary>
        private void Uncarved(BattleUnit u) { if (u != null && !u.Alive) Uncarve(u); }

        // ---- the step mechanism (ruled 2026-12-02) ------------------------------------------------------------------------

        /// <summary>A shift as taken (tests): the unit, its body, the clip's state, the metres its place moved, the snap onto the mesh (m;
        /// 0: none), the body's height off the mesh at its new place before it was set (m), and whether the body was on the ground (its
        /// height left to the ragdoll or the get-up).</summary>
        public sealed class ShiftRecord
        {
            public BattleUnit Unit; public Transform Body; public string Why;
            public double Metres; public float Snap, Dy; public bool Grounded; public int Frame;
            /// <summary>Taken from the clip's data (else from the body: a get-up off the ragdoll, a body on the ground, no row, no start);
            /// the body's distance from the logical place before it was put there (m; -1: from the body); the body's yaw off the facing
            /// then (degrees); the play cut short before its window's cut, and by what.</summary>
            public bool Logical; public float Gap = -1f, YawGap; public bool CutShort; public string Source, CutBy;
            /// <summary>(A1) The battle's play whose end this is (its number; 0: a shift taken from the body or the old way).</summary>
            public int Play;
        }

        /// <summary>Each shift as taken (tests).</summary>
        public event System.Action<ShiftRecord> ShiftTaken;
        /// <summary>Shifts taken since the game began; the snaps among them; the shifts of a body on the ground; the largest height a standing
        /// body stood off the mesh at its new place before it was set (m).</summary>
        public int ShiftsTaken { get; private set; }
        public int ShiftSnaps { get; private set; }
        public int ShiftsGrounded { get; private set; }
        public float ShiftDyMax { get; private set; }
        /// <summary>(ruled 2026-12-03) Shifts taken from the clip's data; from the body (a get-up off the ragdoll, a body on the ground, a clip
        /// with no row, a start not seen); plays cut short before their window's cut; starts whose body was off its facing (> 0.01 deg).</summary>
        public int StepsLogical { get; private set; }
        public int StepsFromBody { get; private set; }
        public int StepsCutShort { get; private set; }
        public int StepStartsOffFacing { get; private set; }
        /// <summary>(P5's evidence, ruled 2026-12-03; no fix yet) applied plays whose logical end was off the mesh (the body snapped onto it at
        /// the shift: the largest snap, m) and plays whose capsule met another collider at any frame (the agent's radius; a 0.2 m torso).</summary>
        public int StepsOffMesh { get; private set; }
        public float StepSnapMax { get; private set; }
        public int StepsOverlapping { get; private set; }
        public int StepsTorsoOverlapping { get; private set; }
        /// <summary>(A1, ruled 2026-12-03 19:40Z, Q1-Q3 20:45Z) Ordered plays' ends the body was put on; carves moved at a play's resolution;
        /// ends the battle took inside the unit's own hole (the mesh hidden there: unverified, counted); root-applying plays the battle did not
        /// order, held (an error: 0 expected).</summary>
        public int OrderedEnds { get; private set; }
        public int CarvesMoved { get; private set; }
        public int OwnHoleEnds { get; private set; }
        public int UnorderedRootPlays { get; private set; }
        /// <summary>(A1, ruling 3 of 2026-12-03) Applied ends off the walkable ground as baked (<see cref="WalkGround"/>), snapped there and listed
        /// (C4 items), those inside the unit's own hole apart; ends the field could not judge (no field, outside it, or no ground within its
        /// reach: judged on the carved mesh as before), and ends judged after the mesh was rebuilt in the fight (on the field taken before it);
        /// plays that do not start on the end of the unit's play pending before them (ruling 1a: an error, 0 expected); the most plays a unit
        /// had pending at once in the fight.</summary>
        public int EndsOffWalkable { get; private set; }
        public int OwnHoleOffWalkable { get; private set; }
        public int EndsUnverified { get; private set; }
        public int EndsOnStaleField { get; private set; }
        /// <summary>(R3, ruled 2026-12-03 22:3xZ and 22:5xZ) The fight's start, from its trigger to its field taken: ms and frames, and of it the
        /// wait for the world under it to settle (<see cref="GroundSettled"/>); fights whose field was taken with the world still unsettled,
        /// the wait's bound reached (expected 0).</summary>
        public double GroundWaitMs { get; private set; }
        public int GroundWaitFrames { get; private set; }
        public double GroundSettleMs { get; private set; }
        public int GroundSettleFrames { get; private set; }
        public int GroundUnsettled { get; private set; }
        /// <summary>How long a fight's start waits at most for the world under it to settle (s).</summary>
        public const float GroundWaitBound = 20f;
        public int MisChained { get; private set; }
        public int MostPending { get; private set; }
        /// <summary>(A1, ruling 3) The fight's field: its triangles, the time to take and index it (ms), its managed memory estimated from its
        /// structure (R2, ruled 2026-12-03 21:05Z: the corners, triangles and buckets it keeps, the triangulation's arrays and the corner map
        /// its build leaves as garbage), the GC allocation of the frame it was taken in (Unity's 'GC Allocated In Frame', the whole frame's,
        /// read when that frame is done; -1 until then or with no counter), and the wait for carve changes still pending at the fight's start
        /// (ms); the mesh's rebuilds during fights.</summary>
        public int WalkTriangles { get; private set; }
        public double WalkMs { get; private set; }
        public long WalkBytes { get; private set; }
        public long WalkGcFrameBytes { get; private set; } = -1;
        public double SettleWaitMs { get; private set; }
        public int NavRebuildsInFight { get; private set; }
        private const double ChainTolerance = 1e-9;
        /// <summary>(A1) Each unit's ordered plays that move it, resolved and not yet finished by its body (oldest first), and the plays the
        /// bodies have finished (played to their end, or put on it unplayed: the views add those). The battle's place leads the body by the
        /// unfinished ones.</summary>
        private readonly Dictionary<BattleUnit, List<AppliedPlay>> _toPlay = new();
        public static readonly HashSet<AppliedPlay> PlaysDone = new();
        /// <summary>(A1) When each pending play was resolved (Time.time), and the longest a play has waited in the fight from its resolution to
        /// its end on the body (played to it, or put on it unplayed), in seconds (ruling 1).</summary>
        private static readonly Dictionary<AppliedPlay, float> ResolvedAt = new();
        public static float LongestLead { get; private set; }
        /// <summary>(A1) A play finished by its body (played to its end, or put on it unplayed): its lead behind the battle measured.</summary>
        public static void Done(AppliedPlay p)
        {
            if (p == null || !PlaysDone.Add(p)) return;
            if (ResolvedAt.Remove(p, out var t)) LongestLead = Mathf.Max(LongestLead, Time.time - t);
        }
        /// <summary>(A1) The longest lead so far, counting the plays still pending (their wait up to now).</summary>
        public static float LeadNow() { var m = LongestLead; foreach (var t in ResolvedAt.Values) m = Mathf.Max(m, Time.time - t); return m; }
        /// <summary>(A1) Whether the body has ordered plays still to show, and where it stands as the fight has shown it: the first one's start.</summary>
        public bool Leads(BattleUnit u, out double x, out double z)
        {
            x = u?.PX ?? 0; z = u?.PZ ?? 0;
            if (u == null || !_toPlay.TryGetValue(u, out var l)) return false;
            l.RemoveAll(p => PlaysDone.Contains(p));
            if (l.Count == 0) return false;
            x = l[0].FromX; z = l[0].FromZ;
            return true;
        }
        /// <summary>(A1) The place the body stands on as the fight has shown it (<see cref="Leads"/>), else the battle's.</summary>
        public (double X, double Z) ShownPlace(BattleUnit u) { Leads(u, out var x, out var z); return (x, z); }
        private static readonly Collider[] ProbeHits = new Collider[16];

        /// <summary>Each frame (Combat's LateUpdate, after the bodies moved): every applied play under way from a logical start, the body's
        /// capsule probed against every collider but its own (P5's evidence: the direct no-clip measure).</summary>
        internal void ProbeSteps()
        {
            if (_stepStarts.Count == 0) return;
            foreach (var (u, st) in _stepStarts)
            {
                if (st.FromBody || !st.HasRow) continue;
                var body = BodyOf(u);
                if (body == null) continue;
                var ag = AgentOf(u);
                var r = ag != null ? ag.radius : PlaceNav.AgentRadius;
                st.Frames++;
                var met = Probe(body, r, out var names); var torso = Probe(body, 0.2f, out _);
                if (met) { st.OverlapFrames++; foreach (var n in names) if (!st.Overlaps.Contains(n)) st.Overlaps += (st.Overlaps.Length > 0 ? "," : "") + n; }
                if (torso) st.TorsoFrames++;
                if (met && st.OverlapFrames == 1) StepsOverlapping++;
                if (torso && st.TorsoFrames == 1) StepsTorsoOverlapping++;
            }
        }

        private static bool Probe(Transform body, float r, out List<string> names)
        {
            names = null;
            var p = body.position;
            var n = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * (r + 0.05f), p + Vector3.up * Mathf.Max(r + 0.06f, 1.65f - r), r, ProbeHits, ~0, QueryTriggerInteraction.Ignore);
            var any = false;
            for (var i = 0; i < n; i++)
            {
                var c = ProbeHits[i];
                if (c == null || c.transform.IsChildOf(body)) continue;
                any = true;
                (names ??= new List<string>()).Add(c.name);
            }
            return any;
        }

        /// <summary>An applied play's logical end off the mesh (P5's evidence): what the edge is there, a carve (whose), an obstacle (the
        /// colliders within the agent's radius of the end) or a drop (the ground under the end against the start's height).</summary>
        private void OffMesh(BattleUnit u, string why, StepStart st, Vector3 end, Vector3 near, float snap, Transform body)
        {
            var hole = InHole(end, out _);
            string whose = null;
            if (hole) foreach (var kv in _carves) if (kv.Key != u && Flat(kv.Value.At, end) < 1.2f) { whose = kv.Key.C?.Id; break; }
            var ag = AgentOf(u);
            var r = ag != null ? ag.radius : PlaceNav.AgentRadius;
            var n = Physics.OverlapSphereNonAlloc(end + Vector3.up * 0.6f, r, ProbeHits, ~0, QueryTriggerInteraction.Ignore);
            var obstacles = new List<string>();
            for (var i = 0; i < n; i++) if (ProbeHits[i] != null && (body == null || !ProbeHits[i].transform.IsChildOf(body))) obstacles.Add(ProbeHits[i].name);
            var ground = Physics.Raycast(end + Vector3.up * 1.5f, Vector3.down, out var gh, 6f, ~0, QueryTriggerInteraction.Ignore);
            var dy = ground ? gh.point.y - st.Body.y : float.NaN;
            var kind = hole ? "carve" : obstacles.Count > 0 ? "obstacle" : !ground || Mathf.Abs(dy) > 0.25f ? "drop" : "edge (none found)";
            var dir = near - end; dir.y = 0f;
            Debug.Log($"Combat STEP OFF-MESH: {u.C.Id} {why} ({st.Clip}) {(st.Player ? "player" : "AI")}: {kind}; carve {(hole ? whose ?? "(own or unnamed)" : "no")}, "
                      + $"colliders within {r:0.00} m [{string.Join(",", obstacles)}], ground dy {(ground ? $"{dy * 1000f:0.0} mm ({gh.collider.name})" : "none")}; "
                      + $"snap {snap * 1000f:0.0} mm toward ({dir.x:0.000}, {dir.z:0.000}); capsule met {st.OverlapFrames}/{st.Frames} frames (torso {st.TorsoFrames})"
                      + $"{(st.Overlaps.Length > 0 ? " [" + st.Overlaps + "]" : "")}");
        }

        /// <summary>An applied play's start as the battle takes it: the unit's logical place, the facing the body was last turned to (the
        /// view's; else the battle's), the clip's row, the scale from its actor to this body (humanScale x lossyScale over the row's), and
        /// whether its place and yaw are the body's (a get-up off the ragdoll, a body on the ground); then its end (time, cause).</summary>
        private sealed class StepStart
        {
            public string State, Clip, CutBy; public double X, Z, Facing; public bool HasRow, FromBody; public AppliedSteps.Step Row;
            public float ScaleA, ScaleB, EndT = -1f; public Vector3 Body;
            /// <summary>The play's capsule probe (P5's evidence, ruled 2026-12-03): frames probed, frames the body's capsule (the agent's
            /// radius) met another collider, frames a 0.2 m torso met one, and the colliders met; the player's unit or the AI's.</summary>
            public int Frames, OverlapFrames, TorsoFrames; public string Overlaps = ""; public bool Player;
            public bool Computed; public double EndX, EndZ, EndFacing = double.NaN;
            /// <summary>(A1) The battle's play (its start and end taken at resolution); a root play held (Q1).</summary>
            public AppliedPlay Ordered; public bool Held;
            /// <summary>The end: start + R(facing) x the row's travel x scale; the facing turned by the row's turn (NaN: unchanged).</summary>
            public void End()
            {
                if (!HasRow || FromBody) return;
                double k = ScaleB, a = Facing * (System.Math.PI / 180.0), c = System.Math.Cos(a), sn = System.Math.Sin(a), dx = Row.X * k, dz = Row.Z * k;
                EndX = X + dx * c + dz * sn; EndZ = Z - dx * sn + dz * c;
                EndFacing = Row.Yaw != 0.0 ? Battle.Wrap(Facing + Row.Yaw) : double.NaN;
                Computed = true;
            }
        }
        private readonly Dictionary<BattleUnit, StepStart> _stepStarts = new(), _stepEnds = new();

        private SecondFace.Game.Fighting.AnimatedUnitView AnimatedOf(SecondFace.Game.Fighting.Fighter f, out BattleUnit u)
        {
            u = null;
            foreach (var kv in _views) if (kv.Value is SecondFace.Game.Fighting.AnimatedUnitView av && av.Fighter == f) { u = kv.Key; return av; }
            return null;
        }

        private void AppliedStarted(SecondFace.Game.Fighting.Fighter f, string state, string clip)
        {
            if (f == null || _battle == null || !_battle.Active) return;
            var view = AnimatedOf(f, out var u);
            if (u == null) return;
            var body = BodyOf(u);
            // (A1, ruled 2026-12-03 19:40Z) a play the battle ordered: from its start as the battle took it, to its end (taken then, before the
            // snap: the body follows the clip's data there; the snap puts it on the battle's place at the end)
            var ordered = view.TakeOrdered(state);
            if (ordered != null)
            {
                var ohas = AppliedSteps.TryGet(clip, state, out var orow);
                var ost = new StepStart
                {
                    State = state, Clip = clip, X = ordered.FromX, Z = ordered.FromZ, Facing = ordered.FromFacing, HasRow = ohas, Row = orow,
                    ScaleA = ohas ? (float)(u.BodyScale / orow.HumanScale) : 1f, ScaleB = ohas ? f.AnchorScale : 1f, Body = body != null ? body.position : Vector3.zero,
                    Player = _controlled.Contains(u), Ordered = ordered, Computed = true, EndX = ordered.RawX, EndZ = ordered.RawZ, EndFacing = ordered.Facing,
                };
                _stepStarts[u] = ost; _stepEnds.Remove(u);
                if (ordered.Clip != clip || !ohas || Mathf.Abs(ost.ScaleA - ost.ScaleB) > 1e-5f)
                    Debug.LogWarning($"Combat PLAY: {u.C.Id} #{ordered.Index} {state}: the battle's clip {ordered.Clip} / row {ohas}, the body's {clip}; scale {ost.ScaleA:0.00000} (battle) vs {ost.ScaleB:0.00000} (body)");
                if (body == null || !ohas) return;
                f.Anchor(WorldOrigin.ToUnity(ordered.FromX, body.position.y, ordered.FromZ), ordered.FromFacing);
                var ooff = Mathf.Abs(Mathf.DeltaAngle(body.eulerAngles.y, (float)ordered.FromFacing));
                var oat = Flat(body.position, WorldOrigin.ToUnity(ordered.FromX, body.position.y, ordered.FromZ));
                if (ooff > 0.01f) StepStartsOffFacing++;
                if (ooff > 0.01f || oat > 0.01f)
                    Debug.Log($"Combat STEP start: {u.C.Id} {state} ({clip}) #{ordered.Index} body {oat * 1000f:0.0} mm off the play's start, yaw {ooff:0.000} deg off its facing {ordered.FromFacing:0.000}");
                return;
            }
            // (A1, Q1 ruled 2026-12-03 20:45Z) a root-applying play the battle did not order changes no logic: played with its root held, an
            // error (a game path that does it fails the tests); the lead-ins (the walk's: the battle took the goal) and the get-ups after a
            // fall (the one body-to-logic write until the deterministic fall) go on as before
            if (!view.LeadingIn && !view.Grounded && u.Alive)
            {
                f.HoldRoot();
                UnorderedRootPlays++;
                _stepStarts[u] = new StepStart { State = state, Clip = clip, Held = true, X = u.PX, Z = u.PZ, Facing = u.Facing, Body = body != null ? body.position : Vector3.zero };
                Debug.LogError($"Combat: {u.C.Id}'s {state} ({clip}) applies its root unordered by the battle: played with its root held (A1, Q1)");
                return;
            }
            var lf = view.LogicalFacing;
            var facing = !double.IsNaN(lf) ? lf : u.Facing;
            double sx = u.PX, sz = u.PZ;
            if (_stepEnds.TryGetValue(u, out var prev))
            {
                if (prev.Computed) { sx = prev.EndX; sz = prev.EndZ; if (!double.IsNaN(prev.EndFacing)) facing = prev.EndFacing; }
                else Debug.Log($"Combat STEP start: {u.C.Id} {state} chained on {prev.State}'s end, taken from the body: its place as the battle holds it");
            }
            var has = AppliedSteps.TryGet(clip, state, out var row);
            var hs = f.Animator != null ? f.Animator.humanScale : 1f;
            var st = new StepStart
            {
                State = state, Clip = clip, X = sx, Z = sz, Facing = facing, HasRow = has, Row = row, FromBody = view.Grounded || !u.Alive || double.IsNaN(facing) || view.LeadingIn,
                ScaleA = has ? (float)(hs / row.HumanScale) : 1f, ScaleB = has ? f.AnchorScale : 1f, Body = body != null ? body.position : Vector3.zero,
                Player = _controlled.Contains(u),
            };
            _stepStarts[u] = st;
            // (ruled 2026-12-03, the lead-in anchor fix) a move's lead-in (the turn to face its path, the break from cover, the rise from
            // prone) is the walk's: the battle took the move's goal as its walk began (F3), before the lead-in played, so the logical place is
            // not the lead-in's start (anchored there, the body jumped to the goal, u50). No logical anchor: the body anchors on itself.
            if (st.FromBody || body == null) return;
            // (ruled 2026-12-03, P4) the body follows the clip's data from the battle's logical start: one definition for the body and the place
            if (has) f.Anchor(WorldOrigin.ToUnity(sx, body.position.y, sz), facing);
            var off = Mathf.Abs(Mathf.DeltaAngle(body.eulerAngles.y, (float)facing));
            var at = Flat(body.position, WorldOrigin.ToUnity(sx, body.position.y, sz));
            if (off > 0.01f) StepStartsOffFacing++;
            if (off > 0.01f || at > 0.01f)
                Debug.Log($"Combat STEP start: {u.C.Id} {state} ({clip}) body {at * 1000f:0.0} mm off its place, yaw {off:0.000} deg off its facing {facing:0.000}{(double.IsNaN(lf) ? " (the battle's: no turn since its walk)" : "")}");
        }

        /// <summary>The shifts waiting for their unit's own carve to clear: its hole covers every step a clip takes, so the mesh under the
        /// body is read once the clear is on it. The body's place is read then (it stands still after the clip).</summary>
        private readonly List<(BattleUnit U, string Why)> _shifts = new();
        /// <summary>The ends raised in the Fighters' LateUpdate, taken in Combat's next Update (<see cref="TakeShifts"/>).</summary>
        private readonly List<(BattleUnit U, string Why)> _appliedEnds = new();
        /// <summary>The unit uncarved for its turn (from its turn's start to the hand-over): a shift never carves it.</summary>
        private BattleUnit _turnUnit;

        private bool Shifting(BattleUnit u) { foreach (var x in _shifts) if (x.U == u) return true; return false; }

        private void OnEnable()
        {
            SecondFace.Game.Fighting.Fighter.AppliedRootEnded -= AppliedEnded; SecondFace.Game.Fighting.Fighter.AppliedRootEnded += AppliedEnded;
            SecondFace.Game.Fighting.Fighter.AppliedRootStarted -= AppliedStarted; SecondFace.Game.Fighting.Fighter.AppliedRootStarted += AppliedStarted;
        }
        private void OnDisable() { SecondFace.Game.Fighting.Fighter.AppliedRootEnded -= AppliedEnded; SecondFace.Game.Fighting.Fighter.AppliedRootStarted -= AppliedStarted; }

        /// <summary>A clip that applied its root ended (<see cref="SecondFace.Game.Fighting.Fighter.AppliedRootEnded"/>): the battle takes the
        /// body's place as the unit's, always (Core <see cref="Battle.Shifted"/>: no AP, no reactions). The one exception is a move's lead-in
        /// (<see cref="SecondFace.Game.Fighting.AnimatedUnitView.LeadingIn"/>: from OnMove's start until the walk takes the body: the turn to
        /// face its path, the break from cover, the rise from prone), and a clip whose root stops because the walk takes it: the battle took
        /// the move's goal as its walk began (F3), before the lead-in played, and the walk ends on it; synced at the lead-in, the goal would
        /// be pulled back to the start. (The walk's taking the body alone was not enough: a lead-in's own transition ends its root a frame
        /// before the walk starts, u34a.) The end is taken in Combat's next Update (<see cref="TakeShifts"/>).</summary>
        private void AppliedEnded(SecondFace.Game.Fighting.Fighter f, string state, bool intoWalk)
        {
            if (f == null || _battle == null || !_battle.Active) return;
            var view = AnimatedOf(f, out var u);
            if (u == null) return;
            _stepStarts.Remove(u, out var st);
            if (st != null && st.Held && st.State == state) return;   // (A1, Q1) held: nothing taken
            if (intoWalk || view.LeadingIn) return;
            f.KeepBody(state);   // (S1, ruled 2026-12-03 17:00Z: the body held for its shift, the agent kept off as before)
            if (Shifting(u)) return;
            if (st != null && st.State == state) { st.EndT = f.AppliedEndT; st.CutBy = f.AppliedEndCause; st.End(); _stepEnds[u] = st; }
            foreach (var x in _appliedEnds) if (x.U == u) return;
            _appliedEnds.Add((u, state));
        }

        /// <summary>The ends taken, from Combat's Update: every carve change of the fight's is made before the frame's NavMesh update
        /// (Update and the coroutines), never in LateUpdate, which runs after it, so each reaches the mesh within a frame (made in
        /// LateUpdate, the step's changes took two, u34a; ruled 2026-12-02). The one acting (its agent on, kept on the mesh) shifts at once;
        /// a standing unit's carve is cleared first and its shift waits for the clear (settled here or in the turn's wait for the carves).</summary>
        private void TakeShifts()
        {
            if (_battle == null || !_battle.Active) { _appliedEnds.Clear(); return; }
            foreach (var (u, why) in _appliedEnds)
            {
                if (Shifting(u)) continue;
                // (A1) an ordered play's end: the body on the battle's place (its carve moved at resolution: no clear to wait for)
                if (_stepEnds.TryGetValue(u, out var oe) && oe.Ordered != null && oe.State == why) { PutOnEnd(u, why); continue; }
                if (_carves.ContainsKey(u)) { Uncarve(u); _shifts.Add((u, why)); }
                else Shift(u, why);
            }
            _appliedEnds.Clear();
            if (_shifts.Count > 0) SettleShifts();
        }

        /// <summary>The shifts whose unit's clear is on the mesh, taken (from <see cref="VerifyCarves"/>: the next decision and the hand-over
        /// wait for them as for any carve's change, D6).</summary>
        private void SettleShifts()
        {
            for (var i = 0; i < _shifts.Count; i++)
            {
                var (u, why) = _shifts[i];
                var id = u?.C?.Id; var waits = false;
                foreach (var p in _pending) if (p.Who == id) { waits = true; break; }
                if (waits) continue;
                _shifts.RemoveAt(i--);
                if (u != null && _battle != null) Shift(u, why);
            }
        }

        /// <summary>The unit's place taken from its body: the mesh under the body by <see cref="MeshY"/>'s own samples; off the mesh or inside
        /// another's hole, the mesh's nearest point, the body put there (a snap, counted). The body's height is set to the mesh's at the new
        /// place, the same height the rules read (<see cref="PlaceY(BattleUnit)"/>), unless it lies on the ground (the ragdoll or the get-up
        /// owns it then). A standing unit is carved again at its new place.</summary>
        private void Shift(BattleUnit u, string why)
        {
            var body = BodyOf(u);
            if (body == null || _battle == null) return;
            var grounded = !u.Alive || ViewOf(u) is { Grounded: true };
            var p = body.position;
            double x = WorldOrigin.WorldX(p.x), z = WorldOrigin.WorldZ(p.z);
            // (ruled 2026-12-03, the determinism fix) the place from the clip's own data: the logical place at its start plus its window's
            // travel, turned by the facing it started on and scaled to this body; its facing turned by the clip's own turn. The body is put
            // there. From the body only for a get-up off the ragdoll or a body on the ground (physics), a clip with no row, a start not seen.
            _stepEnds.Remove(u, out var st);
            var logical = st != null && st.State == why && st.HasRow && !st.FromBody && !grounded;
            if (logical && !st.Computed) st.End();
            var at0 = logical ? WorldOrigin.ToUnity(st.EndX, p.y, st.EndZ) : p;
            double facing = double.NaN; var gap = -1f; var yawGap = 0f; var cutShort = false;
            if (logical)
            {
                if (!st.Computed) st.End();
                x = st.EndX; z = st.EndZ; facing = st.EndFacing;
                gap = Flat(p, WorldOrigin.ToUnity(x, p.y, z));
                yawGap = Mathf.Abs(Mathf.DeltaAngle(body.eulerAngles.y, (float)(double.IsNaN(facing) ? st.Facing : facing)));
                var len = ViewOf(u) is SecondFace.Game.Fighting.AnimatedUnitView lv && lv.Fighter?.Set != null ? lv.Fighter.Set.Length(why, lv.Fighter.Female) : 1f;
                var frame = 3f * Time.deltaTime * (CombatMotion.State(why)?.Speed ?? 1f) / Mathf.Max(0.1f, len);
                cutShort = st.EndT >= 0f && st.EndT < (float)st.Row.Cut - frame;
                StepsLogical++;
                if (cutShort) StepsCutShort++;
                var rowLen = (float)System.Math.Sqrt(st.Row.X * st.Row.X + st.Row.Z * st.Row.Z);
                Debug.Log($"Combat STEP data: {u.C.Id} {why} ({st.Clip}) {(st.Player ? "player" : "AI")} row {rowLen * 1000f:0.0} mm x scale {st.ScaleA:0.0000}/{st.ScaleB:0.0000} (lossy), body travelled {Flat(p, st.Body) * 1000f:0.0} mm, "
                          + $"capsule met {st.OverlapFrames}/{st.Frames} frames (torso {st.TorsoFrames}){(st.Overlaps.Length > 0 ? " [" + st.Overlaps + "]" : "")}, "
                          + $"body {gap * 1000f:0.0} mm and {yawGap:0.000} deg off the place and facing; end t {st.EndT:0.000} of cut {st.Row.Cut:0.000} ({st.CutBy}){(cutShort ? " CUT SHORT" : "")}");
            }
            else
            {
                StepsFromBody++;
                Debug.Log($"Combat STEP from the body: {u.C.Id} {why}: {(st == null ? "no start seen" : st.State != why ? $"started {st.State}" : !st.HasRow ? $"no row for {st.Clip}" : "a body on the ground (physics)")}");
            }
            var snap = 0f;
            var under = MeshUnder(x, z, p.y, out var near);
            if (!under && near.HasValue)
            {
                snap = Flat(near.Value, at0);
                if (logical) { StepsOffMesh++; StepSnapMax = Mathf.Max(StepSnapMax, snap); OffMesh(u, why, st, at0, near.Value, snap, body); }
                x = WorldOrigin.WorldX(near.Value.x); z = WorldOrigin.WorldZ(near.Value.z);
                ShiftSnaps++;
            }
            else if (!under) Debug.LogError($"Combat: {u.C.Id}'s step ended with no mesh within reach: its place taken from the body as it stands");
            var d = _battle.Shifted(u, x, z, why, facing);
            PlaceY(u, x, z, near?.y ?? p.y);
            var y = PlaceY(u);
            var dy = p.y - y;
            ShiftsTaken++;
            if (grounded) ShiftsGrounded++;
            else
            {
                ShiftDyMax = Mathf.Max(ShiftDyMax, Mathf.Abs(dy));
                var to = snap > 0f || logical ? WorldOrigin.ToUnity(x, y, z) : new Vector3(p.x, y, p.z);
                var ag = AgentOf(u);
                if (ag != null && ag.enabled && ag.isOnNavMesh) { if (snap > 0f || logical || Mathf.Abs(dy) > MeshYTolerance) T46W.Warp(ag, to, $"Shift {why}"); }   // TEMP u50b5 (S3): the recorder
                else { T46W.Wrote(body, $"Shift {why} set"); body.position = to; }   // TEMP u50b5 (S3): the recorder
                // (P4: the agent held off for the play comes back once the body is on its place: on for the one acting, else its carve holds it)
                if (ViewOf(u) is SecondFace.Game.Fighting.AnimatedUnitView hv && hv.Fighter != null && hv.Fighter.HoldsAgent && hv.Fighter.Applying == null)
                {
                    hv.Fighter.HandBackAgent();
                    if (ag != null && !ag.enabled && u == _turnUnit && !HeldAgents.Contains(ag)) { ag.enabled = true; T46W.Warp(ag, to, $"Shift {why} hand-back"); }   // TEMP u50b5 (S3): the recorder
                }
                if (logical && !double.IsNaN(facing))
                {
                    body.rotation = Quaternion.Euler(0f, (float)facing, 0f);
                    if (ViewOf(u) is SecondFace.Game.Fighting.AnimatedUnitView fv) fv.Faced(facing);
                }
            }
            // (S1) the shift done: the body's hold ends here, every shift (a held body with a play applying at its shift is logged by the fighter)
            if (ViewOf(u) is SecondFace.Game.Fighting.AnimatedUnitView sv && sv.Fighter != null) sv.Fighter.HandBackBody();
            if (d >= Battle.ShiftLogMin || snap > 0f)
                Debug.Log($"Combat STEP: {u.C.Id} {why} {d * 1000:0.0} mm, body dy {dy * 1000f:0.0} mm{(snap > 0f ? $", snapped {snap * 1000f:0.0} mm onto the mesh" : "")}{(grounded ? ", on the ground (height left to the body)" : "")}");
            MarksDirty();
            ShiftTaken?.Invoke(new ShiftRecord { Unit = u, Body = body, Why = why, Metres = d, Snap = snap, Dy = dy, Grounded = grounded, Frame = Time.frameCount,
                Logical = logical, Gap = gap, YawGap = yawGap, CutShort = cutShort, CutBy = st?.CutBy, Source = logical ? "data" : grounded ? "physics" : "body" });
            if (u.Alive && u != _turnUnit) Stand(u);
        }

        /// <summary>(A1, ruled 2026-12-03 19:40Z) An ordered play ended: the body put on the end the battle took at resolution (its place and
        /// facing; the battle's snap included), without <see cref="Battle.Shifted"/> (the place was taken then). The body's distance from the
        /// end before the snap and its yaw off the facing are logged and recorded as a shift's (the same STEP measure); the agent and the body
        /// handed back as after a shift.</summary>
        private void PutOnEnd(BattleUnit u, string why)
        {
            _stepEnds.Remove(u, out var st);
            var p = st?.Ordered;
            var body = BodyOf(u);
            if (p == null || body == null) { if (body != null && ViewOf(u) is SecondFace.Game.Fighting.AnimatedUnitView nv && nv.Fighter != null) nv.Fighter.HandBackBody(); return; }
            var at = body.position;
            // (the plays before it in the unit's list were skipped: their ends are this one's start)
            if (_toPlay.TryGetValue(u, out var tl)) { var k = tl.IndexOf(p); for (var i = 0; i <= k; i++) Done(tl[i]); }
            Done(p);
            var gap = Flat(at, WorldOrigin.ToUnity(p.RawX, at.y, p.RawZ));
            var facing = double.IsNaN(p.Facing) ? p.FromFacing : p.Facing;
            var yawGap = double.IsNaN(facing) ? 0f : Mathf.Abs(Mathf.DeltaAngle(body.eulerAngles.y, (float)facing));
            var cutShort = false;
            if (st.HasRow)
            {
                var len = ViewOf(u) is SecondFace.Game.Fighting.AnimatedUnitView lv && lv.Fighter?.Set != null ? lv.Fighter.Set.Length(why, lv.Fighter.Female) : 1f;
                var frame = 3f * Time.deltaTime * (CombatMotion.State(why)?.Speed ?? 1f) / Mathf.Max(0.1f, len);
                cutShort = st.EndT >= 0f && st.EndT < (float)st.Row.Cut - frame;
            }
            StepsLogical++; OrderedEnds++;
            if (cutShort) StepsCutShort++;
            if (p.Snap > 0) { StepsOffMesh++; StepSnapMax = Mathf.Max(StepSnapMax, (float)p.Snap); ShiftSnaps++; }
            var d = Tactics.Dist(p.FromX, p.FromZ, p.X, p.Z);
            Debug.Log($"Combat STEP data: {u.C.Id} {why} ({st.Clip}) #{p.Index} {(st.Player ? "player" : "AI")} ordered, scale {st.ScaleA:0.0000}/{st.ScaleB:0.0000} (lossy), body travelled {Flat(at, st.Body) * 1000f:0.0} mm, "
                      + $"capsule met {st.OverlapFrames}/{st.Frames} frames (torso {st.TorsoFrames}){(st.Overlaps.Length > 0 ? " [" + st.Overlaps + "]" : "")}, "
                      + $"body {gap * 1000f:0.0} mm and {yawGap:0.000} deg off the end and facing; end t {st.EndT:0.000} of cut {(st.HasRow ? st.Row.Cut : 0):0.000} ({st.CutBy}){(cutShort ? " CUT SHORT" : "")}"
                      + $"{(p.Snap > 0 ? $", snapped {p.Snap * 1000:0.0} mm by the battle" : "")}");
            if (p.X == u.PX && p.Z == u.PZ) PlaceY(u, p.X, p.Z, at.y);
            var y = p.X == u.PX && p.Z == u.PZ ? PlaceY(u) : at.y;
            var dy = at.y - y;
            ShiftsTaken++;
            ShiftDyMax = Mathf.Max(ShiftDyMax, Mathf.Abs(dy));
            var to = WorldOrigin.ToUnity(p.X, y, p.Z);
            var ag = AgentOf(u);
            if (ag != null && ag.enabled && ag.isOnNavMesh) T46W.Warp(ag, to, $"PutOnEnd {why}");   // TEMP u50b5 (S3): the recorder
            else { T46W.Wrote(body, $"PutOnEnd {why} set"); body.position = to; }   // TEMP u50b5 (S3): the recorder
            if (ViewOf(u) is SecondFace.Game.Fighting.AnimatedUnitView hv && hv.Fighter != null && hv.Fighter.HoldsAgent && hv.Fighter.Applying == null)
            {
                hv.Fighter.HandBackAgent();
                if (ag != null && !ag.enabled && u == _turnUnit && !HeldAgents.Contains(ag)) { ag.enabled = true; T46W.Warp(ag, to, $"PutOnEnd {why} hand-back"); }   // TEMP u50b5 (S3): the recorder
            }
            if (!double.IsNaN(p.Facing))
            {
                body.rotation = Quaternion.Euler(0f, (float)p.Facing, 0f);
                if (ViewOf(u) is SecondFace.Game.Fighting.AnimatedUnitView fv) fv.Faced(p.Facing);
            }
            if (ViewOf(u) is SecondFace.Game.Fighting.AnimatedUnitView sv && sv.Fighter != null) sv.Fighter.HandBackBody();
            if (d >= Battle.ShiftLogMin || p.Snap > 0)
                Debug.Log($"Combat STEP: {u.C.Id} {why} {d * 1000:0.0} mm, body dy {dy * 1000f:0.0} mm{(p.Snap > 0 ? $", snapped {p.Snap * 1000:0.0} mm by the battle" : "")} (ordered #{p.Index})");
            MarksDirty();
            ShiftTaken?.Invoke(new ShiftRecord { Unit = u, Body = body, Why = why, Metres = d, Snap = (float)p.Snap, Dy = dy, Grounded = false, Frame = Time.frameCount,
                Logical = true, Gap = gap, YawGap = yawGap, CutShort = cutShort, CutBy = st.CutBy, Source = "data", Play = p.Index });
            if (u.Alive && u != _turnUnit) Stand(u);
        }

        /// <summary>(A1, ruled 2026-12-03 19:40Z) A play the battle ordered moved the unit's place at its resolution: a standing unit's carve
        /// moves there then, through the pending changes (D6: the next decision and the hand-over wait for it). A move within the hole's own
        /// reach is one change, the new hole's making (the old one's clear would read the new hole's edge and never verify).</summary>
        private void Resolved(AppliedPlay p)
        {
            if (p == null || !p.Shifts || p.Unit == null) return;
            if (!_toPlay.TryGetValue(p.Unit, out var tl)) _toPlay[p.Unit] = tl = new List<AppliedPlay>();
            tl.RemoveAll(q => PlaysDone.Contains(q));
            // (ruling 1a, the chain: a play starts on the end of the unit's play pending before it; with none pending, on the battle's place
            // before it, which Core takes as its start)
            if (tl.Count > 0)
            {
                var last = tl[tl.Count - 1];
                if (System.Math.Abs(p.FromX - last.X) > ChainTolerance || System.Math.Abs(p.FromZ - last.Z) > ChainTolerance)
                {
                    MisChained++;
                    Debug.LogError($"Combat PLAY mis-chained: {p.Unit.C.Id} {p} starts at ({p.FromX:0.000000}, {p.FromZ:0.000000}), not on the end of its pending play {last} ({last.X:0.000000}, {last.Z:0.000000}) (A1, ruling 1a)");
                }
            }
            tl.Add(p);
            ResolvedAt[p] = Time.time;
            MostPending = System.Math.Max(MostPending, tl.Count);
            if (!_carves.TryGetValue(p.Unit, out var c)) return;
            var u = p.Unit;
            var ag = AgentOf(u);
            var to = PlaceOf(u);
            _carves.Remove(u);
            _allCarves.Remove(c);
            if (c.Go != null) Destroy(c.Go);
            T51Clears++;   // TEMP R3
            if (Flat(c.At, to) >= c.Hole + c.Hole) Changed(c, false);
            else _pending.RemoveAll(x => x.Who == c.Who && (x.At - c.At).sqrMagnitude < 1e-6f);
            _carves[u] = Cut(to, u.PX, u.PZ, ag != null ? ag.radius : PlaceNav.AgentRadius, u.C.Id);
            CarvesMoved++;
        }

        /// <summary>The mesh's point under a place by <see cref="MeshY"/>'s samples (true), else the nearest point they end on (false: the
        /// place is off the mesh or inside a hole; <paramref name="at"/> null when no mesh lies within their reach).</summary>
        internal static bool MeshUnder(double x, double z, float y, out Vector3? at)
        {
            at = null;
            for (var k = 0; k < MeshYSamples; k++)
            {
                var p = WorldOrigin.ToUnity(x, y, z);
                if (!NavMesh.SamplePosition(p, out var hit, 3f, NavMesh.AllAreas)) return false;
                at = hit.position; y = hit.position.y;
                float dx = hit.position.x - p.x, dz = hit.position.z - p.z;
                if (dx * dx + dz * dz < MeshYTolerance * MeshYTolerance) return true;
            }
            return false;
        }

        // ---- the fight's area and its bystanders --------------------------------------------------------------------------

        /// <summary>The fight's area, re-taken at each turn's start (ruled 2026-12-02): the box round the fighters still in it, widened by the
        /// farthest any of them can walk in a turn (Core <see cref="Battle.FarthestReach"/>, at the cheapest pace per metre) and the largest
        /// mover's radius (each bystander adds its own); everyone else standing in it is held and carved, and a bystander who walks into it
        /// later is held as it does (<see cref="Townsperson.FightArea"/>).</summary>
        private void TakeArea()
        {
            if (_battle == null) return;
            var area = FightRect();
            if (area == null) { Townsperson.FightArea = null; return; }
            Townsperson.FightArea = area;
            Townsperson.FightEnter = Bystander;
            if (People == null) return;
            foreach (var p in People.StandingPeople) if (p != null && Townsperson.InFightArea(p)) Bystander(p);
        }

        // TEMP R3 (ruled 2026-12-03 21:05Z): the fight's turn and area for WorldNav's rebuild trace (TRACE51n)
        internal string T51Turn() => _turnUnit?.C?.Id ?? "none";
        internal Rect? T51FightRect() => _battle != null ? FightRect() : null;
        internal int T51Cuts, T51Clears;   // TEMP R3 (ruled 22:5xZ, item 4): the fight's carves cut and cleared, for the trace

        /// <summary>The fight's area in Unity's frame (<see cref="TakeArea"/>): the box round the fighters still in it, widened by the farthest any
        /// of them can walk in a turn and the largest mover's radius; null when no one is in it.</summary>
        private Rect? FightRect()
        {
            float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
            var reach = 0.0;
            foreach (var u in _battle.Units)
            {
                if (!u.InFight) continue;
                var p = WorldOrigin.ToUnity(u.PX, 0f, u.PZ);
                x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z);
                reach = System.Math.Max(reach, _battle.FarthestReach(u));
            }
            if (x0 > x1) return null;
            var w = (float)reach + _moverR;
            return Rect.MinMaxRect(x0 - w, z0 - w, x1 + w, z1 + w);
        }

        // ---- (A1, ruling 3 of 2026-12-03) the walkable ground as baked -----------------------------------------------------------------

        private WalkGround _walkField;
        private int _walkBuilds = -1;
        /// <summary>Whether the mesh was rebuilt since the field was taken (a streamed place's pieces coming in during the fight).</summary>
        private bool WalkStale => _walkBuilds >= 0 && Walkabout != null && Walkabout.Nav != null && Walkabout.Nav.Builds != _walkBuilds;

        /// <summary>(R3, ruled 2026-12-03 22:3xZ and 22:5xZ: a fight takes its ground once the world under it has settled) Whether the mesh's
        /// builder has nothing in flight and nothing owed (<see cref="WorldNav.Settled"/>: a build owed to the re-centring's rebase included)
        /// and every chunk meeting the fight's area and the field's reach stands (<paramref name="need"/> such chunks, <paramref name="have"/>
        /// standing). True with no world mesh (a place's own).</summary>
        private bool GroundSettled(out int need, out int have, out bool navIdle)
        {
            need = 0; have = 0; navIdle = true;
            var nav = Walkabout != null ? Walkabout.Nav : null;
            if (nav == null || !nav.isActiveAndEnabled || nav.Target == null) return true;
            navIdle = nav.Settled;
            var area = _battle != null ? FightRect() : null;
            if (area != null && nav.Streamer != null)
            {
                var a = area.Value; var m = WalkGround.Reach;
                var (cx0, cz0) = SecondFace.Core.World.WorldGrid.ChunkAt((float)WorldOrigin.WorldX(a.xMin - m), (float)WorldOrigin.WorldZ(a.yMin - m));
                var (cx1, cz1) = SecondFace.Core.World.WorldGrid.ChunkAt((float)WorldOrigin.WorldX(a.xMax + m), (float)WorldOrigin.WorldZ(a.yMax + m));
                for (var cx = cx0; cx <= cx1; cx++)
                    for (var cz = cz0; cz <= cz1; cz++) { need++; if (nav.Streamer.IsBuilt(cx, cz)) have++; }
            }
            return navIdle && have == need;
        }

        /// <summary>Whether the ground under the fight has settled already (<see cref="GroundSettled"/>), said as a wait of none: the fight's
        /// start then takes its field in this frame without yielding to <see cref="GroundSettles"/> (H6 (a), ruled 2026-12-04).</summary>
        private bool GroundSettledNow()
        {
            var t0 = Time.realtimeSinceStartupAsDouble;
            if (!GroundSettled(out var need, out var have, out var idle)) return false;
            GroundSettleMs = (Time.realtimeSinceStartupAsDouble - t0) * 1000.0; GroundSettleFrames = 0;
            _groundNote = $"the mesh's builder {(idle ? "idle" : "NOT idle")}, chunks meeting the area {have} of {need} standing";
            return true;
        }

        /// <summary>The wait for <see cref="GroundSettled"/> at a fight's start, bounded by <see cref="GroundWaitBound"/>, said with the whole
        /// start's wait from the fight's trigger once the field is taken (<see cref="GroundTaken"/>).</summary>
        private IEnumerator GroundSettles()
        {
            var t0 = Time.realtimeSinceStartupAsDouble; var f0 = Time.frameCount;
            int need, have; bool idle;
            while (!GroundSettled(out need, out have, out idle) && Time.realtimeSinceStartupAsDouble - t0 < GroundWaitBound) yield return null;
            GroundSettleMs = (Time.realtimeSinceStartupAsDouble - t0) * 1000.0; GroundSettleFrames = Time.frameCount - f0;
            _groundNote = $"the mesh's builder {(idle ? "idle" : "NOT idle")}, chunks meeting the area {have} of {need} standing";
            if (!idle || have < need)
            {
                GroundUnsettled++;
                Debug.LogError($"Combat GROUND: the world under the fight not settled after {GroundWaitBound:0} s ({_groundNote}): the field is taken on it all the same (R3)");
            }
        }
        private string _groundNote = "";

        /// <summary>Says the fight's start, from its trigger to its field taken (R3).</summary>
        private void GroundTaken(double trigger, int triggerFrame)
        {
            GroundWaitMs = (Time.realtimeSinceStartupAsDouble - trigger) * 1000.0; GroundWaitFrames = Time.frameCount - triggerFrame;
            Debug.Log($"Combat GROUND: the field taken {GroundWaitMs:0} ms and {GroundWaitFrames} frames after the fight's trigger; of it, the world's "
                      + $"settling {GroundSettleMs:0} ms and {GroundSettleFrames} frames ({_groundNote}); rebases in fights so far {WorldOrigin.InFightRebases} (R3)");
        }

        /// <summary>The walkable ground as baked, taken at the fight's start before any carve (a carve hides the ground it stands on, and an
        /// applied play mostly ends inside its own unit's hole): the mesh's triangles over the fight's area and the snap's reach, timed, with
        /// the managed memory that allocated.</summary>
        private void TakeWalkField()
        {
            _walkField = null; _walkBuilds = -1;
            WalkTriangles = 0; WalkMs = 0; WalkBytes = 0; WalkGcFrameBytes = -1;
            if (_allCarves.Count > 0 || _pending.Count > 0)
                Debug.LogError($"Combat WALK field taken with {_allCarves.Count} carve(s) standing and {_pending.Count} change(s) pending: the ground under them is missing from it (A1, ruling 3)");
            var area = FightRect();
            if (area == null) { Debug.Log("Combat WALK field: no one in the fight's area, none taken (A1, ruling 3)"); return; }
            var a = area.Value;
            // (R2: the frame's GC allocation, read when the frame is done; the thread's allocated-bytes read it replaces is unsupported on
            // Unity's Mono and read 0, r50p)
            var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 2);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var t = NavMesh.CalculateTriangulation();
            var tri = sw.Elapsed.TotalMilliseconds;
            // (Core's field, ruled 2026-12-03 22:0xZ: each corner in world x and z with the mesh's y, through one closure)
            var vs = t.vertices;
            _walkField = new WalkGround(t.indices, vs.Length, i => (WorldOrigin.WorldX(vs[i].x), vs[i].y, WorldOrigin.WorldZ(vs[i].z)),
                                        WorldOrigin.WorldX(a.xMin - WalkGround.Reach), WorldOrigin.WorldZ(a.yMin - WalkGround.Reach),
                                        WorldOrigin.WorldX(a.xMax + WalkGround.Reach), WorldOrigin.WorldZ(a.yMax + WalkGround.Reach));
            sw.Stop();
            WalkMs = sw.Elapsed.TotalMilliseconds;
            // (R2: the estimate, from the structure; the triangulation's arrays as Unity hands them over, 12 B a vertex and 4 B an index and
            // an area, each array with its header)
            long taken = WalkGround.ArrayBytes(t.vertices.Length, 12) + WalkGround.ArrayBytes(t.indices.Length, 4) + WalkGround.ArrayBytes(t.areas.Length, 4);
            WalkBytes = _walkField.KeptBytes + _walkField.MapBytes + taken;
            WalkTriangles = _walkField.Triangles;
            StartCoroutine(WalkGcRead(gc, Time.frameCount));
            _walkBuilds = Walkabout != null && Walkabout.Nav != null ? Walkabout.Nav.Builds : -1;
            Debug.Log($"Combat WALK field: {WalkTriangles} of {t.indices.Length / 3} triangles, in the fight's area {a.width:0.0} x {a.height:0.0} m and {WalkGround.Reach:0.0} m round it; "
                      + $"triangulation {tri:0.00} ms + index {WalkMs - tri:0.00} ms; managed memory by its structure {WalkBytes / 1024.0:0.0} KB: kept {_walkField.KeptBytes / 1024.0:0.0} KB "
                      + $"({_walkField.Corners} corners {_walkField.CornerBytes / 1024.0:0.0} KB, {WalkTriangles} triangles {_walkField.TriangleBytes / 1024.0:0.0} KB, {_walkField.Cells} buckets of "
                      + $"{_walkField.CellEntries} entries {_walkField.CellBytes / 1024.0:0.0} KB, stamps {_walkField.StampBytes / 1024.0:0.0} KB), garbage of its build {(_walkField.MapBytes + taken) / 1024.0:0.0} KB (the triangulation's "
                      + $"{t.vertices.Length} vertices and {t.indices.Length} indices {taken / 1024.0:0.0} KB, the corner map {_walkField.MapBytes / 1024.0:0.0} KB); "
                      + $"carve changes waited {SettleWaitMs:0.0} ms (A1, ruling 3, R2)");
        }

        /// <summary>(R2, ruled 2026-12-03 21:05Z) The GC allocation of the frame the field was taken in (the whole frame's: the fight's start with
        /// it), read once that frame is done, then the recorder let go.</summary>
        private IEnumerator WalkGcRead(ProfilerRecorder gc, int frame)
        {
            try
            {
                while (Time.frameCount <= frame) yield return null;
                var ok = gc.Valid && gc.Count > 0;
                WalkGcFrameBytes = ok ? gc.LastValue : -1;
                Debug.Log($"Combat WALK field: GC allocated in the frame it was taken (f{frame}): {(ok ? $"{WalkGcFrameBytes / 1024.0:0.0} KB" : $"not read (valid {gc.Valid}, samples {gc.Count})")} "
                          + "(ProfilerRecorder 'GC Allocated In Frame', the whole frame's; A1, ruling 3, R2)");
            }
            finally { gc.Dispose(); }
        }

        /// <summary>A bystander in the fight's area held still where they stand, and carved there.</summary>
        private void Bystander(Townsperson p)
        {
            if (p == null || _battle == null || _fighting.Contains(p) || _bystanders.ContainsKey(p) || p.Inside || !p.gameObject.activeInHierarchy) return;
            // (the dead and the fallen are no one's way: Core blocks no one but the living, and the mesh keeps to it)
            if (Walkabout != null && Walkabout.Game != null && Dead(Walkabout.Game, p)) return;
            if (p.Animator != null && p.Animator.GetComponent<Ragdoll>() is { } rag && (rag.Fallen || rag.Blending)) return;
            var was = p.Held;
            p.Held = true;
            var ag = p.Agent;
            var at = p.transform.position;
            if (ag != null)
            {
                HeldAgents.Add(ag);
                if (ag.enabled)
                {
                    if (ag.isOnNavMesh) { ag.ResetPath(); ag.velocity = Vector3.zero; at = ag.nextPosition; }
                    ag.enabled = false;
                }
            }
            if (NavMesh.SamplePosition(at, out var hit, 1f, NavMesh.AllAreas) && Flat(hit.position, at) <= CarveSlack) at = hit.position;
            _bystanders[p] = (Cut(at, WorldOrigin.WorldX(at.x), WorldOrigin.WorldZ(at.z), ag != null ? ag.radius : PlaceNav.AgentRadius, p.Def?.Id ?? p.name), was);
            Debug.Log($"Combat: {p.Def?.Id ?? p.name} held, standing inside the fight's area");
        }

        // ---- the fight's end ---------------------------------------------------------------------------------------------

        /// <summary>Every carve cleared (the fighters' and the bystanders'); the clears are verified by <see cref="AgentsBack"/>.</summary>
        private void ClearCarves()
        {
            foreach (var c in _carves.Values) Uncut(c);
            _carves.Clear();
            _shifts.Clear(); _appliedEnds.Clear(); _turnUnit = null;
            foreach (var (c, _) in _bystanders.Values) Uncut(c);
            Townsperson.FightArea = null; Townsperson.FightEnter = null;
        }

        /// <summary>The fight's end: once the clears are verified, the agents of the living back on and on the mesh where their bodies stand
        /// (a body on the ground or getting up is left to its get-up, which gives its agent back), then the bystanders let go.</summary>
        private IEnumerator AgentsBack()
        {
            if (_pending.Count > 0) yield return CarvesSettled();
            foreach (var u in _battle != null ? _battle.Units : new List<BattleUnit>())
            {
                var ag = AgentOf(u);
                if (ag == null || !HeldAgents.Remove(ag)) continue;
                if (!u.Alive || (ViewOf(u) is { Grounded: true })) continue;
                On(ag);
            }
            foreach (var (p, h) in _bystanders)
            {
                if (p == null) continue;
                if (p.Agent != null && HeldAgents.Remove(p.Agent)) On(p.Agent);
            }
        }

        /// <summary>The bystanders' routines back (after the fighters', last of all).</summary>
        private void LetBystandersGo()
        {
            foreach (var (p, h) in _bystanders) if (p != null) p.Held = h.WasHeld;
            _bystanders.Clear();
            _fighting.Clear();
        }

        private static void On(NavMeshAgent ag)
        {
            if (ag == null) return;
            ag.enabled = true;
            var at = ag.transform.position;
            if (NavMesh.SamplePosition(at, out var hit, 1f, NavMesh.AllAreas)) at = hit.position;
            T46W.Warp(ag, at, "On");   // TEMP u50b5 (S3): the recorder
        }

        /// <summary>A fight left by a load: its carves go now; the agents come back once the clears are verified (this component outlives the
        /// load; a body gone with it is skipped), and then, last, every hold the fight set is released (ruled 2026-12-02: left held, the town's
        /// residents stood still after the load and PeopleService.Refresh skipped their town): the fighters', and the bystanders' back to
        /// what they were.</summary>
        private void AbandonCarves()
        {
            var back = new List<(NavMeshAgent Agent, Townsperson Bystander, bool WasHeld)>();
            foreach (var p in _people.Values) if (p != null) back.Add((null, p, false));
            foreach (var u in _battle != null ? _battle.Units : new List<BattleUnit>())
            {
                var ag = AgentOf(u);
                if (ag != null && HeldAgents.Contains(ag) && u.Alive && !(ViewOf(u) is { Grounded: true })) back.Add((ag, null, false));
            }
            foreach (var (p, h) in _bystanders) if (p != null) back.Add((p.Agent, p, h.WasHeld));
            ClearCarves();
            _bystanders.Clear(); _fighting.Clear();
            // (the fight no longer holds anyone it does not give back below: the fallen are left to their get-ups)
            var keep = new HashSet<NavMeshAgent>();
            foreach (var b in back) if (b.Agent != null) keep.Add(b.Agent);
            HeldAgents.RemoveWhere(a => a == null || !keep.Contains(a));
            if (Walkabout != null && Walkabout.Nav != null) Walkabout.Nav.Changed -= NavChanged;
            StartCoroutine(AgentsBackAfterLeaving(back));
        }

        private IEnumerator AgentsBackAfterLeaving(List<(NavMeshAgent Agent, Townsperson Bystander, bool WasHeld)> back)
        {
            _carveBound = CombatCamera.BaseFocusSeconds;
            if (_pending.Count > 0) yield return CarvesSettled();
            foreach (var (ag, _, _) in back) if (ag != null && HeldAgents.Remove(ag)) On(ag);
            foreach (var (_, p, was) in back) if (p != null) p.Held = was;   // (the holds last, once every agent is back)
            HeldAgents.RemoveWhere(a => a == null);   // (bodies gone with the load)
        }

        // ---- the mesh under the fight ------------------------------------------------------------------------------------

        /// <summary>The NavMesh changed (a build landed, a rebase moved it): the battle's paths are found afresh, and every carve is verified
        /// again (the hole read at each place: a carve that did not survive the change is an error at the next decision).</summary>
        private void NavChanged()
        {
            if (_battle == null) return;
            NavChanges++;
            NavRebuildsInFight++;
            Debug.Log($"Combat NAV rebuilt during the fight at frame {Time.frameCount}, turn of {_turnUnit?.C?.Id ?? "none"}: the walkable field taken at its start is stale from here; ends after it are judged on it and counted (A1, ruling 3)");
            _battle.ClearPaths();
            foreach (var c in _allCarves)
            {
                _pending.RemoveAll(p => p.Who == c.Who);
                _pending.Add(new Change { At = c.At, Hole = c.Hole, Made = true, Frame = Time.frameCount, Time = Time.time, Who = c.Who });
            }
        }

        /// <summary>The carves and their pending checks moved with a rebase.</summary>
        private void ShiftCarves(Vector3 d)
        {
            foreach (var c in _allCarves) c.At += d;
            foreach (var p in _pending) p.At += d;
            if (Townsperson.FightArea is { } a) Townsperson.FightArea = new Rect(a.x + d.x, a.y + d.z, a.width, a.height);
        }

        /// <summary>The carve whose hole holds a point (flat), else null.</summary>
        private Carve HoleAt(Vector3 p)
        {
            foreach (var c in _allCarves)
            {
                float dx = p.x - c.At.x, dz = p.z - c.At.z;
                if (dx * dx + dz * dz < c.Hole * c.Hole) return c;
            }
            return null;
        }

        /// <summary>The ground under a point inside a hole, from the carve's own height (kept from before it: the mesh's nearest point there
        /// is the hole's edge); false outside every hole.</summary>
        internal bool InHole(Vector3 p, out float y)
        {
            var c = HoleAt(p);
            y = c != null ? c.At.y : 0f;
            return c != null;
        }

        /// <summary>D4 (ruled 2026-12-02): the point where a straight line from <paramref name="inside"/> (in the hole of
        /// <paramref name="c"/>) towards <paramref name="toward"/> leaves the hole, as the mesh has it (ruled 2026-12-02 after u29): a ray on
        /// the mesh from about twice the hole's radius out on that line back to the centre, its first boundary hit. The carve's boundary is a
        /// polygon round the hole's circle, up to 5 cm past its radius (u29's probe: 0.56-0.61 m for a 0.56 m hole), so a point sampled at the
        /// radius and a centimetre could miss it, and the walk then began at the far side's edge, about 0.9 m round. A hit counts only within
        /// that polygon, an octagon whose apothem is the hole (its circumradius, hole / cos 22.5°, and a centimetre): a hit farther off is
        /// another obstacle's face, beyond which a straight leg would pass through it. Else the point at the radius and a centimetre, the
        /// mesh's nearest within 5 cm (<see cref="EdgeSampled"/>); null when neither (the caller samples as before).</summary>
        private Vector3? Edge(Carve c, Vector3 inside, Vector3 toward)
        {
            var d = toward - inside; d.y = 0f;
            if (d.sqrMagnitude < 1e-8f) return null;
            d.Normalize();
            var o = inside - c.At; o.y = 0f;
            var r = c.Hole + CarveSlack;
            var b = Vector3.Dot(o, d);
            var disc = b * b - (o.sqrMagnitude - r * r);
            if (disc < 0f) return null;
            var t = -b + Mathf.Sqrt(disc);
            var flatTo = toward - inside; flatTo.y = 0f;
            if (flatTo.magnitude <= t) return null;   // (the other point is inside the hole too)
            return EdgeOnMesh(c, inside, d, o, b, flatTo.magnitude) ?? EdgeSampled(c, inside + d * t);
        }

        /// <summary>The carve's polygon round its hole: the octagon whose apothem is the hole (u29's probe), its circumradius over the hole.</summary>
        private static readonly float OctagonOut = 1f / Mathf.Cos(22.5f * Mathf.Deg2Rad);

        /// <summary>D4's edge by a ray on the mesh (see <see cref="Edge"/>): from the line's point at twice the hole's radius from the centre
        /// (no farther than the point it goes to), when it is on the mesh (<see cref="OnMesh"/>: the ray starts from the mesh's nearest
        /// point to it), back to the centre; its first boundary hit, within the carve's polygon; null when the start is off the mesh,
        /// nothing is hit or the hit is not the hole's.</summary>
        private Vector3? EdgeOnMesh(Carve c, Vector3 inside, Vector3 d, Vector3 o, float b, float far)
        {
            var big = 2f * c.Hole;
            var disc = b * b - (o.sqrMagnitude - big * big);
            if (disc < 0f) return null;
            var sp = inside + d * Mathf.Min(-b + Mathf.Sqrt(disc), far);
            if (!OnMesh(sp, c.At.y, CarveSlack, out var from)) return null;
            if (!NavMesh.Raycast(from, new Vector3(c.At.x, from.y, c.At.z), out var hit, NavMesh.AllAreas)) return null;
            if (Flat(hit.position, c.At) > c.Hole * OctagonOut + CarveSlack) return null;
            return hit.position;
        }

        /// <summary>D4's edge as first built: the line's point at the hole's radius and a centimetre (<paramref name="e"/>), the mesh's
        /// nearest point to it by the same search as <see cref="OnMesh"/>, when within the carve's polygon's overshoot of it, flat (ruled
        /// 2026-12-02: the octagon's reach past the hole's circle, hole × (1/cos 22.5° − 1), and a centimetre: the geometry of D4's own
        /// guard, 5.8 cm for a 0.58 m hole); null when there is none.</summary>
        private Vector3? EdgeSampled(Carve c, Vector3 e) => OnMesh(e, c.At.y, c.Hole * (OctagonOut - 1f) + CarveSlack, out var at) ? at : null;

        /// <summary>The search of the on-mesh judge (m): <see cref="MeshY"/>'s. A query of 5 cm missed points on the mesh (u31: 84 % of D4's
        /// starts), its box as small up and down as across while the mesh's height there can be off the point's by more.</summary>
        private const float OnMeshSearch = 3f;

        /// <summary>Whether a point is on the mesh (ruled 2026-12-02, after u31): the mesh's nearest point within the 3 m search, sought
        /// from the point at the mesh's height there (<see cref="MeshY"/>, from <paramref name="hintY"/>), lies within
        /// <paramref name="flat"/> of it, flat (<see cref="CarveSlack"/>, a centimetre, for D4's ray); that point in
        /// <paramref name="at"/>.</summary>
        private static bool OnMesh(Vector3 p, float hintY, float flat, out Vector3 at)
        {
            at = p;
            var y = MeshY(WorldOrigin.WorldX(p.x), WorldOrigin.WorldZ(p.z), hintY);
            if (!NavMesh.SamplePosition(new Vector3(p.x, y, p.z), out var hit, OnMeshSearch, NavMesh.AllAreas) || Flat(hit.position, p) > flat) return false;
            at = hit.position;
            return true;
        }

        /// <summary>A walk on the mesh between a unit's place and a point, D4 included: from inside a standing unit's own hole it starts at the
        /// hole's edge along the straight line to the point, the first leg straight from the place; into a hole it ends at the hole's edge
        /// along the straight line from the place, the last leg straight to the point. The corners (the first is where the walk is asked
        /// from) and the length along them; false when there is no whole path.</summary>
        internal bool WalkOf(Vector3 place, Vector3 to, Vector3 fromSampled, Vector3 toSampled, List<Vector3> corners, out float length)
        {
            corners.Clear(); length = 0f;
            Vector3 from = fromSampled, end = toSampled;
            Vector3? head = null, tail = null;
            var own = HoleAt(place);
            var dest = HoleAt(to);
            if (own != null && own == dest) { corners.Add(place); corners.Add(new Vector3(to.x, own.At.y, to.z)); length = Vector3.Distance(corners[0], corners[1]); return true; }
            if (own != null && Edge(own, place, to) is { } fe) { head = new Vector3(place.x, own.At.y, place.z); from = fe; }
            if (dest != null && Edge(dest, to, place) is { } te) { tail = new Vector3(to.x, dest.At.y, to.z); end = te; }
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(from, end, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return false;
            if (head is { } h) corners.Add(h);
            corners.AddRange(path.corners);
            if (tail is { } tl) corners.Add(tl);
            for (var i = 1; i < corners.Count; i++) length += Vector3.Distance(corners[i - 1], corners[i]);
            return true;
        }

        /// <summary>The farthest any standing fighter's body is from its carve's place now (m, flat), and who; bodies on the ground and
        /// getting up are not standing, nor a body in a clip that applies its root or whose applied clip's end waits to be taken (raised in
        /// the Fighters' LateUpdate, taken in Combat's next Update: the body stands where the clip left it, its carve at the old place, until
        /// its shift; ruled 2026-12-03 after u35, where every standing frame off by more than 1 cm was such a frame; FightMoveTests bounds
        /// that wait at the design latency, 2 frames). The tests read it every frame: a standing body pushed or moved off its place.</summary>
        public (float Off, string Who) StandingOff()
        {
            var worst = 0f; string who = null;
            foreach (var (u, c) in _carves)
            {
                var b = BodyOf(u);
                if (b == null || !u.Alive || ViewOf(u) is { Grounded: true } || Applying(u) || EndPending(u)) continue;
                // (A1) a body with ordered plays still to show stands on the first one's start (its carve moved at resolution)
                var d = Leads(u, out var sx, out var sz) ? Flat(b.position, WorldOrigin.ToUnity(sx, b.position.y, sz)) : Flat(b.position, c.At);
                if (d > worst) { worst = d; who = u.C.Id; }
            }
            return (worst, who);
        }

        /// <summary>Whether the unit's applied clip has ended and the end waits in <see cref="_appliedEnds"/> to be taken.</summary>
        private bool EndPending(BattleUnit u) { foreach (var x in _appliedEnds) if (x.U == u) return true; return false; }

        /// <summary>Whether the unit's body is in a clip whose root the transform takes (the step mechanism: judged at the clip's end).</summary>
        private bool Applying(BattleUnit u) => ViewOf(u) is SecondFace.Game.Fighting.AnimatedUnitView av && av.Fighter != null && av.Fighter.Applying != null;

        /// <summary>Whether the unit stands carved now (tests).</summary>
        public bool Carved(BattleUnit u) => u != null && _carves.ContainsKey(u);
        /// <summary>The hole a unit's carve cuts (m; 0 when none: tests).</summary>
        public float HoleOf(BattleUnit u) => u != null && _carves.TryGetValue(u, out var c) ? c.Hole : 0f;
        /// <summary>The carves standing now, fighters' and bystanders' (tests).</summary>
        public int CarveCount => _allCarves.Count;
        /// <summary>The bystanders held now (tests).</summary>
        public int BystandersHeld => _bystanders.Count;
    }
}
