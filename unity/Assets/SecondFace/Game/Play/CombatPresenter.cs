using System.Collections;
using System.Collections.Generic;
using SecondFace.Core.Combat;
using SecondFace.Game.People;
using UnityEngine;
using UnityEngine.AI;

namespace SecondFace.Game.Play
{
    // TEMP u50b6 (S3 probe, ruled 2026-12-03 after r46a): every NavMeshObstacle within 6 m of a planned walk, snapshotted at each step, and
    // the frame its carve last changed (on or off, carving, place, size; gone when destroyed), read by TRACE46c
    internal static class T46O
    {
        private sealed class S { public NavMeshObstacle O; public string Name; public bool On, Carving; public Vector3 P, Size; public float R; public int Changed, First; }
        private static readonly Dictionary<int, S> _s = new();
        private static readonly List<(int F, string Name, Vector3 P)> _gone = new();
        private static float Flat(Vector3 d) => new Vector2(d.x, d.z).magnitude;
        internal static void Scan(Vector3 at)
        {
            foreach (var o in Object.FindObjectsByType<NavMeshObstacle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var p = o.transform.position;
                if (Flat(p - at) > 6f) continue;
                var on = o.enabled && o.gameObject.activeInHierarchy; var r = o.radius * Mathf.Max(o.transform.lossyScale.x, o.transform.lossyScale.z);
                var id = o.GetInstanceID();
                if (!_s.TryGetValue(id, out var s)) { _s[id] = new S { O = o, Name = o.transform.parent != null ? $"{o.name} in {o.transform.parent.name}" : o.name, On = on, Carving = o.carving, P = p, Size = o.size, R = r, Changed = -1, First = Time.frameCount }; continue; }
                if (s.On != on || s.Carving != o.carving || (s.P - p).sqrMagnitude > 1e-8f || Mathf.Abs(s.R - r) > 1e-5f || (s.Size - o.size).sqrMagnitude > 1e-8f) s.Changed = Time.frameCount;
                s.On = on; s.Carving = o.carving; s.P = p; s.R = r; s.Size = o.size;
            }
            var dead = new List<int>();
            foreach (var kv in _s) if (kv.Value.O == null) { dead.Add(kv.Key); _gone.Add((Time.frameCount, kv.Value.Name, kv.Value.P)); }
            foreach (var k in dead) _s.Remove(k);
        }
        internal static string Near(Vector3 at, float within)
        {
            var sb = new System.Text.StringBuilder(); var n = 0;
            foreach (var s in _s.Values)
            {
                if (s.O == null || Flat(s.P - at) > within) continue;
                n++;
                var recent = s.Changed >= Time.frameCount - 1;
                sb.Append($" [{s.Name}: {(s.On ? "on" : "off")}, carving {s.Carving}, {(s.O.shape == NavMeshObstacleShape.Capsule ? $"r {s.R:0.000}" : $"box {s.Size.x:0.00}x{s.Size.z:0.00}")}, {Flat(s.P - at):0.000} m, " +
                          $"{(recent ? $"CHANGED f{s.Changed}" : s.Changed >= 0 ? $"last changed f{s.Changed}" : $"unchanged since seen f{s.First}")}]");
            }
            foreach (var g in _gone) if (g.F >= Time.frameCount - 1 && Flat(g.P - at) <= within) { n++; sb.Append($" [{g.Name}: GONE f{g.F}, {Flat(g.P - at):0.000} m]"); }
            return n == 0 ? " none" : sb.ToString();
        }
    }

    // TEMP u50b5 (S3, ruled 2026-12-03 17:45Z (c)): the last two writes of a body's position other than a planned step (every Warp and
    // direct set in Combat, the views and the townsfolk: Warp, Place, Shift), by frame, read by TRACE45c
    internal static class T46W
    {
        private static readonly Dictionary<int, (int F, string What)> _last = new(), _prev = new();
        internal static void Wrote(Component c, string what)
        {
            if (c == null) return;
            var id = c.transform.GetInstanceID();
            if (_last.TryGetValue(id, out var l)) _prev[id] = l;
            _last[id] = (Time.frameCount, what);
        }
        internal static bool Warp(NavMeshAgent ag, Vector3 at, string what) { Wrote(ag, what + " warp"); return ag.Warp(at); }
        internal static string Of(Component c)
        {
            if (c == null) return "no body";
            var id = c.transform.GetInstanceID();
            if (!_last.TryGetValue(id, out var l)) return "none recorded";
            var s = $"{l.What} f{l.F} (+{Time.frameCount - l.F})";
            return _prev.TryGetValue(id, out var p) ? $"{s}, before it {p.What} f{p.F} (+{Time.frameCount - p.F})" : s;
        }
    }

    /// <summary>
    /// How one fighter's body shows what the fight does (COMBAT.md A1–A8's hooks): the fight (<see cref="Combat"/>) asks
    /// for each beat and waits on the ones that take time; the rules have already happened (Core <see cref="Battle"/>), the
    /// view only plays them. The animation package (WP2) replaces <see cref="PlaceholderUnitView"/> through
    /// <see cref="Combat.MakeView"/> with captured motion (weapons in hands, aim, fire, recoil, hit reactions by direction
    /// and zone, cover, throws, falls and rises) and adds each state to the motion gate; until then the placeholder keeps
    /// today's behaviour (a turn to face, a tracer, a flinch, a ragdoll). Every timing is the fight's pace's
    /// (<see cref="Pace"/>), so the speed setting and skip reach the animation too.
    /// </summary>
    public interface IUnitView
    {
        BattleUnit Unit { get; }
        Transform Body { get; }
        /// <summary>The fight's pace (set by the fight before each beat).</summary>
        CombatPace Pace { get; set; }
        /// <summary>The unit is the other side's (their beats follow the skip setting).</summary>
        bool Theirs { get; }

        /// <summary>Walks the body to <paramref name="goal"/> along <paramref name="path"/> (the NavMesh corners, the body's
        /// own point first) at the fight's jog; ends when it is there (or gives up). With <paramref name="wait"/> false the
        /// walk starts and the call returns at once (a walk out of the player's sight, made beside the others').</summary>
        IEnumerator OnMove(Vector3 goal, IReadOnlyList<Vector3> path, bool wait = true);
        /// <summary>Still walking a walk begun without waiting, its lead-in included (the turn and break from cover, the rise from
        /// prone: a walk begun without waiting is under way from OnMove's start, ruled 2026-11-29).</summary>
        /// (Ruled 2026-12-03, P1: and on through the walk's end turn, from the walker's stop frame: done standing when false.)
        bool Moving { get; }
        /// <summary>(Ruled 2026-12-03, P3) The walk itself under way, its lead-in included: false from its arrival, the move's end (its
        /// MoveEnded), before any end turn.</summary>
        bool Walking { get; }
        /// <summary>The most the lead-in under way may still take (s), from its own bound; 0 when none (Arrive's patience).</summary>
        float LeadInBound { get; }
        /// <summary>Walks on to <paramref name="goal"/> along <paramref name="path"/> (its first corner the walk's present goal) after
        /// the walk under way, through that goal without braking (F3); <paramref name="atJoint"/> is called as the body turns onto
        /// it. False when no walk begun without waiting is under way (the caller walks it as a move of its own).</summary>
        bool Queue(Vector3 goal, IReadOnlyList<Vector3> path, System.Action atJoint);
        /// <summary>The logical facing of the action presented next (Core's BattleHit/ThrowResult .Facing; ruled 2026-12-03): its turn
        /// goes exactly there, never to the target's body.</summary>
        void FaceNext(double facing);
        /// <summary>The logical facing the walk under way ends on (Core's MoveOutcome.Facing), turned to as it ends.</summary>
        void FaceWalk(double facing);
        /// <summary>Turns to face a point and raises the weapon (A3, A4: aim; the placeholder only turns).</summary>
        IEnumerator OnAim(Vector3 at);
        /// <summary>One round fired at a point (A3: muzzle flash, recoil, shell, tracer); <paramref name="hit"/> whether it
        /// struck its mark; <paramref name="round"/> of <paramref name="rounds"/> (a burst's rounds come one call each).</summary>
        IEnumerator OnFire(Vector3 at, bool hit, int round, int rounds = 1);
        /// <summary>A blow struck (A4: wind-up, strike, follow-through).</summary>
        IEnumerator OnStrike(Vector3 at, bool hit, AppliedPlay play = null);
        /// <summary>Struck (A5): from which way, where (head, torso, armL..., legL...), how hard (graze, hit, crit).</summary>
        void OnHit(Vector3 from, string zone, string kind, AppliedPlay play = null);
        /// <summary>Missed (A5): a blow blocked or slipped (<paramref name="melee"/>), a shot flinched from.</summary>
        void OnMiss(Vector3 from, bool melee, AppliedPlay play = null);
        /// <summary>Goes down (A8: the ragdoll), pushed away from <paramref name="from"/>.</summary>
        void OnFall(Vector3 from);
        /// <summary>Gets back up (A8).</summary>
        void OnRise();
        /// <summary>Takes a stance (A6, C2: stand, crouch, prone).</summary>
        void OnStance(string stance, AppliedPlay play = null);
        /// <summary>Throws along an arc (A7; the arc's points from the hand to where it lands); <paramref name="item"/>: what
        /// is thrown (an item id; null: the active weapon).</summary>
        IEnumerator OnThrow(IReadOnlyList<Vector3> arc, string item = null, AppliedPlay play = null);
        /// <summary>Reloads (A3).</summary>
        IEnumerator OnReload(AppliedPlay play = null);
        /// <summary>Holds a shot (overwatch, cover fire, a suppression, a guard).</summary>
        void OnHold(string mode);
        /// <summary>Throws down the weapon (A8: hands up).</summary>
        void OnYield();
        /// <summary>Put back at once where a walk began (an undo).</summary>
        void Place(Vector3 at, Quaternion facing);
        /// <summary>The fight is over (A1: the weapon back in its holster or sling, the body back to the people's own
        /// motion; the dead stay where they fell).</summary>
        void OnEnd();
        /// <summary>On the ground or getting up from it: the body is the fall's and the get-up's, not its agent's (the fight leaves its
        /// agent to the get-up).</summary>
        bool Grounded { get; }
    }

    /// <summary>The fight's flashes and lines (a tracer, a muzzle flash, a throw's arc in the air), shared by the views:
    /// one line renderer each, one light, no allocation per shot.</summary>
    public sealed class CombatFx
    {
        private readonly Transform _parent;
        private LineRenderer _tracer, _arc;
        private Light _flash;

        public CombatFx(Transform parent) { _parent = parent; }

        private LineRenderer Line(string name, Color c, float width)
        {
            var lr = new GameObject(name).AddComponent<LineRenderer>();
            lr.transform.SetParent(_parent, false);
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.startColor = lr.endColor = c; lr.startWidth = lr.endWidth = width;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.enabled = false;
            return lr;
        }

        /// <summary>A round's tracer and muzzle flash for <paramref name="seconds"/> (the pace's), then a beat.</summary>
        public IEnumerator Tracer(Vector3 from, Vector3 to, float seconds, float after)
        {
            if (_tracer == null) _tracer = Line("tracer", new Color(1f, 0.86f, 0.6f, 1f), 0.035f);
            if (_flash == null)
            {
                _flash = new GameObject("muzzle").AddComponent<Light>();
                _flash.transform.SetParent(_parent, false);
                _flash.type = LightType.Point; _flash.range = 5f; _flash.intensity = 3f; _flash.color = new Color(1f, 0.8f, 0.5f);
            }
            _tracer.positionCount = 2;
            _tracer.SetPosition(0, from); _tracer.SetPosition(1, to);
            _tracer.enabled = true;
            _flash.transform.position = from;
            _flash.enabled = true;
            yield return Wait(seconds);
            _tracer.enabled = false;
            _flash.enabled = false;
            yield return Wait(after);
        }

        private readonly Queue<GameObject> _shells = new();
        private Material _brass;

        /// <summary>A round's muzzle flash at a muzzle (the light for a few frames: A3).</summary>
        public void Flash(Vector3 muzzle)
        {
            if (_flash == null)
            {
                _flash = new GameObject("muzzle").AddComponent<Light>();
                _flash.transform.SetParent(_parent, false);
                _flash.type = LightType.Point; _flash.range = 5f; _flash.intensity = 3f; _flash.color = new Color(1f, 0.8f, 0.5f);
                _flash.enabled = false;
            }
            _flash.transform.position = muzzle;
            _flash.enabled = true;
        }

        public void FlashOff() { if (_flash != null) _flash.enabled = false; }

        /// <summary>A spent case thrown out to the right of the breech (A3), on the ground a moment, then gone (pooled: at most
        /// a dozen at once).</summary>
        public void Shell(Vector3 at, Vector3 right)
        {
            GameObject s;
            if (_shells.Count >= 12) { s = _shells.Dequeue(); }
            else
            {
                s = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                s.name = "shell";
                s.transform.SetParent(_parent, false);
                s.transform.localScale = new Vector3(0.012f, 0.014f, 0.012f);
                if (_brass == null)
                {
                    var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    _brass = new Material(shader) { color = new Color(0.72f, 0.55f, 0.25f) };
                }
                s.GetComponent<Renderer>().sharedMaterial = _brass;
                s.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                s.AddComponent<Rigidbody>().mass = 0.01f;
            }
            _shells.Enqueue(s);
            s.SetActive(true);
            s.transform.position = at;
            var rb = s.GetComponent<Rigidbody>();
            rb.linearVelocity = right * 2.2f + Vector3.up * 1.6f + Random.insideUnitSphere * 0.3f;
            rb.angularVelocity = Random.insideUnitSphere * 20f;
        }

        /// <summary>Something thrown flying along an arc (a short bright segment travelling it).</summary>
        public IEnumerator Arc(IReadOnlyList<Vector3> arc, float seconds)
        {
            if (arc == null || arc.Count < 2) yield break;
            if (_arc == null) _arc = Line("throw", new Color(1f, 0.9f, 0.7f, 1f), 0.06f);
            _arc.positionCount = 2;
            _arc.enabled = true;
            var t0 = Time.time;
            while (Time.time - t0 < seconds)
            {
                var t = (Time.time - t0) / Mathf.Max(0.01f, seconds) * (arc.Count - 1);
                var i = Mathf.Min(arc.Count - 2, (int)t);
                var p = Vector3.Lerp(arc[i], arc[i + 1], t - i);
                var q = Vector3.Lerp(arc[Mathf.Max(0, i - 1)], arc[i], t - i);
                _arc.SetPosition(0, q); _arc.SetPosition(1, p);
                yield return null;
            }
            _arc.enabled = false;
        }

        /// <summary>Waits in game time (a fight's beats pause with the game).</summary>
        public static IEnumerator Wait(float seconds)
        {
            if (seconds <= 0f) yield break;
            var t0 = Time.time;
            while (Time.time - t0 < seconds) yield return null;
        }
    }

    /// <summary>
    /// Today's bodies in a fight, behind <see cref="IUnitView"/> until the animation package (WP2) lands: walks by the
    /// NavMesh agent at a jog (the walker's own, or a townsperson's), a turn to face for an aim, a tracer and a flash for a
    /// shot, the ambient flinch for a hit, the ragdoll for a fall and its blend back for a rise; stances, reloads and held
    /// shots have no motion yet (said in the log).
    /// </summary>
    public sealed class PlaceholderUnitView : IUnitView
    {
        private readonly MonoBehaviour _host;
        private readonly CombatFx _fx;
        private readonly Walker _walker;
        private readonly Townsperson _person;
        private Coroutine _walk;
        private bool _walking;

        public BattleUnit Unit { get; }
        public Transform Body { get; }
        public CombatPace Pace { get; set; } = CombatPace.Normal;
        public bool Theirs { get; }
        public bool Moving => _walking;
        public bool Walking => _walking;
        /// <summary>(P1) A walk begun without waiting ended (raised in the frame it ended, from its own coroutine).</summary>
        public event System.Action Stopped;
        public float LeadInBound => 0f;
        public bool Grounded
        {
            get
            {
                var anim = Body != null ? Body.GetComponentInChildren<Animator>() : null;
                var rag = anim != null ? anim.GetComponent<Ragdoll>() : null;
                return rag != null && (rag.Fallen || rag.Blending);
            }
        }
        /// <summary>The most a walk's leg takes (s): a leg not walked by then is given up (Unwalked); Arrive's patience is made of it.</summary>
        public const float LegSeconds = 6f;
        /// <summary>The pace a walk goes at (m/s; null: the fight's jog). The animation package walks a crouched fighter at
        /// the captured sneak's pace, so its feet keep to the ground.</summary>
        public float? Speed { get; set; }

        public PlaceholderUnitView(BattleUnit unit, Transform body, MonoBehaviour host, CombatFx fx, Walker walker, Townsperson person, bool theirs)
        {
            Unit = unit; Body = body; _host = host; _fx = fx; _walker = walker; _person = person; Theirs = theirs;
        }

        public IEnumerator OnMove(Vector3 goal, IReadOnlyList<Vector3> path, bool wait = true)
        {
            if (Body == null) yield break;
            // (a walk replaced by this one is stopped where it is: StopCoroutine runs no finally, so its agent is put back here)
            if (_walk != null) { _host.StopCoroutine(_walk); _walk = null; Release(); }
            _walking = false;
            var run = Walk(goal, path);
            if (!wait)
            {
                // (flagged before it starts: a walk with nothing to walk ends inside StartCoroutine itself)
                _walking = true;
                var c = _host.StartCoroutine(Background(run));
                if (_walking) _walk = c;
                yield break;
            }
            yield return run;
        }

        private IEnumerator Background(IEnumerator run)
        {
            yield return run;
            _walking = false;
            _walk = null;
            Stopped?.Invoke();
        }

        /// <summary>A fight's move is at its spot for its legs' switch at a joint when its agent is this near it (m).</summary>
        public const float Arrived = 0.01f;
        /// <summary>(D2, ruled 2026-12-03) A walk ends on its spot: it runs until the body is within this of it (m), the profile's left/dt term
        /// putting the last steps on it (<see cref="Arrival.Top"/>). Above the float steps of a place within 64 m of the origin (under 8e-6 m)
        /// and the agent's velocity error over a frame (2e-4 m/s, under 2e-5 m), below any step the plan's line commands (Command: 1e-4).
        /// The 1 cm it ended within before was warped onto the spot in one frame (the settle: 1.4-9.1 mm on top of the walk's last step,
        /// all 20 of u50d's steps past the stop's profile in the last half metre).</summary>
        public const float OnSpot = 1e-4f;
        /// <summary>(D2) Walks that ended off their spot (more than <see cref="OnSpot"/>), finished by the settle's warp as a fallback, counted
        /// and logged with their cause: 0 expected.</summary>
        public static int SettleFallbacks { get; private set; }
        /// <summary>The last of a move settled onto its spot: at most this far (m), under a walking frame's step (1.4 m/s at 60 fps is
        /// 2.3 cm); a body farther off is left where it stands (the fight's move tests report it).</summary>
        public const float SettleMax = 0.02f;
        /// <summary>How far the last move of any body was settled onto its spot (m; the tests read it).</summary>
        public static float LastSettleAny { get; private set; }

        private void Settle(UnityEngine.AI.NavMeshAgent ag, Vector3 goal, string why)
        {
            if (Body == null || ag == null) return;
            var d = goal - Body.position; d.y = 0f;
            if (_t45Others != null) Debug.Log($"TRACE45s: {Unit?.C?.Id} f{Time.frameCount} the walk's least clearance to another agent {_t45Min * 1000f:0.0} mm ({_t45MinWho}), {_t45Over} overlapping frame-pairs");   // TEMP u50b4 (S5)
            _t45Others = null; _t45Min = float.MaxValue; _t45MinWho = null; _t45Over = 0;
            if (_stepN > 0) Debug.Log($"TRACE43s: {Unit?.C?.Id} f{Time.frameCount} walked by displacement {_stepN} frames: the largest step error {_t43Err * 1000f:0.0000} mm, the largest drift between steps {_t43Drift * 1000f:0.0000} mm (the game's clamps {StepClamps}, drifts {StepDrifts})");   // TEMP u50b3 (Q1)
            LastSettleAny = d.magnitude;
            // (D2) on its spot: no warp; off it, the settle's warp as a fallback, counted and logged with its cause
            if (d.magnitude <= OnSpot) return;
            SettleFallbacks++;
            Debug.LogWarning($"Combat: a walk ended {d.magnitude * 1000f:0.00} mm off its spot ({Unit?.C?.Id}): {why}; the settle's fallback {(d.magnitude <= SettleMax ? "warped it there" : "left it where it stands (past SettleMax)")}");
            if (d.magnitude <= SettleMax && ag.isOnNavMesh) T46W.Warp(ag, new Vector3(goal.x, Body.position.y, goal.z), "settle");   // TEMP u50b5 (S3): the recorder
        }

        // (D2) the walk's end: on its spot (within OnSpot), or, within its last centimetre, no closer for two frames (the settle's fallback then)
        private float _leftWas; private int _still; private string _endWhy; private float _cmdDt;
        private void BeginEnd() { _leftWas = float.MaxValue; _still = 0; _endWhy = null; }
        private bool Walks(NavMeshAgent ag)
        {
            if ((!Planned && ag.pathPending) || _legs.Count > 0) { _leftWas = float.MaxValue; _still = 0; return true; }
            var left = LeftNow(ag);
            if (left <= OnSpot) { _endWhy = $"its path read on the spot (the last step's frame {Time.deltaTime * 1000f:0.0} ms, its command's {_cmdDt * 1000f:0.0} ms)"; return false; }
            if (left <= Arrived && left >= _leftWas - 0.1f * OnSpot) { if (++_still >= 2) { _endWhy = $"no closer for two frames at {left * 1000f:0.00} mm"; return false; } }
            else _still = 0;
            _leftWas = left;
            return true;
        }
        private string EndWhy(NavMeshAgent ag, float t0) =>
            ag == null || !ag.isOnNavMesh ? "its agent off the mesh" : Time.time - t0 >= LegSeconds ? $"gave up after {LegSeconds:0} s" : _endWhy ?? "ended";

        // TEMP r57 (J1): a planned step near a turn (from 0.5 m before its start to 1 m past its end): the plan's line segment its along
        // falls on, by the line's own flat distances (as Arrival.Plan's), and the turn
        private void T57Line(Vector3 at, float s)
        {
            var line = _plan.Line; var near = -1;
            for (var i = 0; i < _plan.Turns.Count; i++) if (_along >= _plan.Turns[i].S0 - 0.5f && _along <= _plan.Turns[i].S1 + 1f) { near = i; break; }
            if (near < 0) return;
            var sa = new float[line.Count]; for (var i = 1; i < line.Count; i++) { var d = line[i] - line[i - 1]; d.y = 0f; sa[i] = sa[i - 1] + d.magnitude; }
            var k = line.Count - 1; for (var i = 1; i < line.Count; i++) if (_along <= sa[i]) { k = i; break; }
            var tn = _plan.Turns[near];
            Debug.Log($"TRACE57J: {Unit?.C?.Id} f{Time.frameCount} at ({at.x:G9}, {at.z:G9}) along {_along:G9} on segment {k} of {line.Count - 1}: ({line[k - 1].x:G9}, {line[k - 1].z:G9}) s {sa[k - 1]:G9} -> "
                + $"({line[k].x:G9}, {line[k].z:G9}) s {sa[k]:G9}; turn {near} S0 {tn.S0:G9} S1 {tn.S1:G9} corners {tn.First}..{tn.Last} end {tn.End} R {tn.R:G9} V {tn.V:G9}; speed {s:G9} dt {Time.deltaTime:G9}");
        }

        /// <summary>One frame of a fight's move on its way to the spot: the agent's top speed from the stop's profile
        /// (<see cref="Arrival.Top"/>: its pace, slow enough to stop on the spot at a person's deceleration, never past it in a frame) and
        /// from the walk's plan (<see cref="Arrival.Plan"/>, design (i): braked for each turn ahead to its speed, model A, and at it until
        /// lined up), the legs given the body's own speed (K2, ruled 2026-12-04: no lead; Pace.Set plays it). The agent's own braking is off for the move (see
        /// Walk). The distance left is the least of the plan's line left and the flat distance along the battle's planned path
        /// (<see cref="Arrival.Left"/>, ruled 2026-11-28), never the agent's remainingDistance: with legs queued (F3), the joined path from
        /// the present leg <see cref="_now"/>; with no path, the flat distance to the goal.</summary>
        private float Profile(NavMeshAgent ag, Vector3 goal, float pace, float damp)
        {
            var at = ag.transform.position;
            float left, limit = pace;
            if (_plan != null && _plan.Line.Count >= 2)
            {
                _along = _plan.Along(at, _along);
                left = Arrival.WalkLeft(_plan, _along, ref _was, _now, _joined, at);
                limit = _plan.Limit(_along, pace, Time.deltaTime);
            }
            else { var d = goal - at; d.y = 0f; left = d.magnitude; }
            var v = ag.velocity; v.y = 0f;
            var top = Arrival.Top(pace, left, Time.deltaTime);
            var s = Mathf.Min(top, limit);
            _t55Limit = limit; _t55Top = top; _t55Pace = pace;   // TEMP r55 (G3, G4)
            if (Unit?.C?.Id == "npc_sh_16" && _plan != null && _plan.Line.Count >= 2) Debug.Log($"TRACE53J: npc_sh_16 f{Time.frameCount} along {_along} left {left:0.0000} limit {limit:0.0000} top {top:0.0000} s {s:0.0000} pace {pace:0.0000} v {v.magnitude:0.0000} | now {(_now == null ? "null" : $"{_now.Count} pts to {_now[_now.Count - 1]:F4}")} joined {_joined.Count} pts was {(_was == null ? "null" : $"{_was.Count} pts")} at {at:F4}");   // TEMP r53 (T52a)
            if (_plan != null && _plan.Line.Count >= 2) T57Line(at, s);   // TEMP r57 (J1)
            if (_t42First) { _t42First = false; Debug.Log($"TRACE42n: {Unit?.C?.Id} f{Time.frameCount} a walk's first frame: the agent's speed read {ag.speed:0.0000} (the walk's own {pace:0.0000}), isStopped {ag.isStopped}, hasPath {ag.hasPath}, pending {ag.pathPending}; commanded {s:0.0000}"); }   // TEMP u50b2 (R1)
            ag.speed = s; _cmdDt = Time.deltaTime;
            // (Q1, ruled 2026-12-03) a planned walk is driven by displacement in the frame it is commanded (Step); a walk with no plan as before
            if (_plan != null && _plan.Line.Count >= 2) return Step(ag, s, left, damp);
            Command(ag, s, v.magnitude, pace);
            T55Log(ag, s, left, Time.deltaTime, 0f, v.magnitude, v.magnitude, "commanded");   // TEMP r55 (G3, G4)
            return v.magnitude;
        }

        /// <summary>(Q1, ruled 2026-12-03) One frame of a planned walk, by displacement in the frame it is commanded: min(left, s x dt) metres
        /// along the plan's line (<see cref="Arrival.Plan.Aim"/>, as <see cref="Command"/> aims), moved at once (NavMeshAgent.Move), the last
        /// step like any other. The agent's own simulation adds nothing: it is stopped with its path kept and its velocity 0, and anything that
        /// moved the body between two steps is measured and logged (<see cref="StepDrifts"/>), as is a step the mesh clamped
        /// (<see cref="StepClamps"/>). A velocity set in a script's Update is integrated by the agent's next update (Unity's AIUpdate runs in
        /// PreUpdate, before the scripts' Update) over the next frame's time: every step of a planned walk was one frame late, the last one past
        /// or short of the spot by the two frames' difference (u50x: 66 of 66 within 0.004 mm; u50b2: 97 last half metres). The legs read the
        /// step the body took over this frame's time; the body's present speed, for the agent's acceleration, is the last step's.</summary>
        private float Step(NavMeshAgent ag, float s, float left, float damp)
        {
            var dt = Time.deltaTime;
            var at = ag.transform.position;
            if (_stepAt.HasValue)
            {
                var drift = Flat(at - _stepAt.Value);
                _t43Drift = Mathf.Max(_t43Drift, drift);   // TEMP u50b3 (Q1)
                if (drift > StepTolerance) { StepDrifts++; Debug.LogWarning($"Combat: a planned walk's body moved {drift * 1000f:0.000} mm between its steps by something other than its step ({Unit?.C?.Id}, before its step {_stepN + 1}; {StepDrifts} so far)"); }
            }
            if (!ag.isStopped) ag.isStopped = true;
            ag.velocity = Vector3.zero;
            var stride = _plan.Stride(at, ref _along, s, left, _vNow, ag.acceleration, dt);
            var took = 0f;
            if (stride.HasValue)
            {
                var m = stride.Value;
                var t46n0 = Flat(ag.nextPosition - at); var t46up = ag.updatePosition; var t46on = ag.enabled; var t46st = ag.isStopped;   // TEMP u50b5 (S3)
                T46O.Scan(at);   // TEMP u50b6 (S3 probe)
                ag.Move(m);
                var moved = ag.transform.position - at; moved.y = 0f;
                var err = Flat(moved - m);
                took = Flat(moved);
                T59Rec(s, left, dt, Flat(m), took);   // TEMP r59 (N4 a)
                _t43Err = Mathf.Max(_t43Err, err);   // TEMP u50b3 (Q1)
                if (err > StepTolerance) Debug.Log($"TRACE45c: {Unit?.C?.Id} f{Time.frameCount} step {_stepN} of its walk clamped ({(took <= StepTolerance ? "refusal" : err < 1e-3f ? "edge" : "over 1 mm")}): dt {dt * 1000f:0.0} ms, planned {Flat(m) * 1000f:0.0} mm, moved {took * 1000f:0.0} mm; isOnNavMesh {ag.isOnNavMesh}; {(_host as Combat)?.T45Clamp(Unit, at, at + m) ?? "no fight"}; at the Move updatePosition {t46up}, enabled {t46on}, isStopped {t46st}; nextPosition off the transform {t46n0 * 1000f:0.0} mm before the Move, {Flat(ag.nextPosition - ag.transform.position) * 1000f:0.0} mm after (the agent's own place moved {Flat(ag.nextPosition - at) * 1000f:0.0} mm); last other writers: {T46W.Of(ag)}");   // TEMP u50b4 (S3), u50b5 fields
                if (err > StepTolerance) T46Probe(ag, at, m);   // TEMP u50b6 (S3 probe)
                // (S3, ruled 2026-12-03 19:40Z: the clamps split) a refusal: the body not moved at all (0 mm, the step refused); a clamp: the body
                // moved, off its step at a mesh edge (an edge clamp under a millimetre: r46b's 0.022 mm at a corner)
                if (err > StepTolerance && took <= StepTolerance) { StepRefusals++; Debug.LogWarning($"Combat: a planned step of {Flat(m) * 1000f:0.000} mm was refused by the mesh, the body not moved ({Unit?.C?.Id}; {StepRefusals} refusal(s) so far)"); }
                else if (err > StepTolerance) { StepClamps++; Debug.LogWarning($"Combat: a planned step of {Flat(m) * 1000f:0.000} mm moved the body {took * 1000f:0.000} mm ({Unit?.C?.Id}): the mesh clamped it {(err < 1e-3f ? "at an edge" : "by over a millimetre")}, {err * 1000f:0.000} mm off ({StepClamps} clamp(s) so far)"); }
            }
            _stepAt = ag.transform.position;
            T45Clear(ag);   // TEMP u50b4 (S5)
            _vNow = dt > 0f ? took / dt : 0f;
            T55Log(ag, s, left, dt, took, _vNow, _vNow, "stepped");   // TEMP r55 (G3, G4)
            StepFrames++; _stepN++;
            return _vNow;
        }

        /// <summary>(Q1) The most a planned step and the body's move may differ by float alone (m): two roundings of a place within 64 m of
        /// the origin, each under 8e-6 m.</summary>
        public const float StepTolerance = 2e-5f;
        /// <summary>(Q1) Planned frames stepped by displacement since the game began; steps the mesh clamped (each logged); frames whose body
        /// moved between its steps by anything else (each logged; 0 expected: the stopped agent adds nothing).</summary>
        public static int StepFrames { get; private set; }
        public static int StepClamps { get; private set; }
        /// <summary>(S3) Planned steps the mesh refused, the body not moved at all (0 expected with no agent path, S3 (ii)).</summary>
        public static int StepRefusals { get; private set; }
        public static int StepDrifts { get; private set; }
        private Vector3? _stepAt; private float _vNow;
        /// <summary>TEMP u50b3 (Q3): the walk's state (Queue's conditions).</summary>
        public string T43State => $"walking {_walking}, its routine {(_walk != null ? "on" : "none")}, legs queued {_legs.Count}, plan {(_plan != null ? "yes" : "no")}, body {(Body != null ? "yes" : "none")}";
        private int _stepN;
        private float _t43Drift, _t43Err;   // TEMP u50b3 (Q1)
        private bool _t42First;   // TEMP u50b2 (R1)
        private static float Flat(Vector3 d) => new Vector2(d.x, d.z).magnitude;

        // TEMP u50b4 (S5, ruled 2026-12-03 16:25Z): each frame of a fight's walk, the mover's capsule against every other agent's (their radii,
        // scaled), judged absolute: overlapping is a finding (TRACE45o); each walk's least clearance (TRACE45s, at its settle)
        private List<NavMeshAgent> _t45Others; private float _t45Min = float.MaxValue; private string _t45MinWho; private int _t45Over;
        public static int T45Overlaps { get; private set; }
        // TEMP u50b6 (S3 probe, ruled 2026-12-03 after r46a): the step's straight line on the mesh, the obstacles and carve changes about it,
        // the agent's path state, and the step against the path's next corner
        private void T46Probe(NavMeshAgent ag, Vector3 at, Vector3 m)
        {
            var to = at + m;
            var blocked = NavMesh.Raycast(at, to, out var rh, NavMesh.AllAreas);
            var ray = blocked ? $"BLOCKED at {rh.distance * 1000f:0.0} mm along (hit {rh.position.x:0.0000},{rh.position.z:0.0000}, normal {rh.normal.x:0.000},{rh.normal.z:0.000}, the step at {Vector3.Angle(new Vector3(m.x, 0f, m.z), -new Vector3(rh.normal.x, 0f, rh.normal.z)):0.0} deg to the edge's inward normal)" : $"clear (reached {rh.distance * 1000f:0.0} mm)";
            string corner = "no path";
            if (ag.hasPath)
            {
                var cs = ag.path.corners; corner = $"{cs.Length} corners, none ahead";
                foreach (var cn in cs)
                {
                    var d = cn - at; d.y = 0f;
                    if (d.magnitude < 0.01f) continue;
                    corner = $"next corner {d.magnitude * 1000f:0.0} mm off, the step {Vector3.SignedAngle(d, new Vector3(m.x, 0f, m.z), Vector3.up):0.0} deg off its direction (steeringTarget {Flat(ag.steeringTarget - at) * 1000f:0.0} mm)";
                    break;
                }
            }
            Debug.Log($"TRACE46c: {Unit?.C?.Id} f{Time.frameCount} step {_stepN}: raycast body to the step's end {ray}; pathPending {ag.pathPending}, isOnOffMeshLink {ag.isOnOffMeshLink}, hasPath {ag.hasPath}, pathStatus {ag.pathStatus}; {corner}; obstacles within 3 m:{T46O.Near(at, 3f)}; the fight's carve changes:{(_host as Combat)?.T46Asked(at, 3f) ?? " no fight"}");
        }
        private static string T46N(NavMeshAgent a) => a.transform.parent != null ? $"{a.name} in {a.transform.parent.name}" : a.name;   // TEMP u50b5 (S5)
        private static float T45R(NavMeshAgent a) => a.radius * Mathf.Max(a.transform.lossyScale.x, a.transform.lossyScale.z);
        private void T45Clear(NavMeshAgent ag)
        {
            if (ag == null) return;
            _t45Others ??= new List<NavMeshAgent>(Object.FindObjectsByType<NavMeshAgent>(FindObjectsInactive.Exclude, FindObjectsSortMode.None));
            var p = ag.transform.position; var r = T45R(ag);
            foreach (var o in _t45Others)
            {
                if (o == null || o == ag || !o.gameObject.activeInHierarchy) continue;
                var q = o.transform.position; var rs = r + T45R(o);
                var clear = new Vector2(p.x - q.x, p.z - q.z).magnitude - rs;
                if (clear < _t45Min) { _t45Min = clear; _t45MinWho = T46N(o); }
                if (clear < 0f)
                {
                    _t45Over++; T45Overlaps++;
                    if (_t45Over <= 5) Debug.Log($"TRACE45o: {Unit?.C?.Id} f{Time.frameCount} step {_stepN}: its capsule overlaps {T46N(o)}'s by {-clear * 1000f:0.0} mm (radii {r:0.000} + {T45R(o):0.000} m, agent {(o.enabled ? "on" : "off")})");
                }
            }
        }

        /// <summary>The command on the channel the agent applies in its next step, its velocity (the bare-agent probe, u19, 2026-11-28: a
        /// speed alone acts two frames late and then at the agent's acceleration; a velocity in its next step): at the profile's speed
        /// <paramref name="s"/> or, where the body is slower, its present speed plus the agent's own acceleration over the frame. With a plan
        /// (design (i): the plan's heading, fed forward, ruled 2026-12-02), every frame, toward the line's point that far ahead of the body's
        /// place on it, so the frame's step is the line's chord and its heading the line's tangent at the chord's middle, the body brought
        /// back onto the line by the same step; on the ground (the mesh gives the height). With none, only while the profile binds, along
        /// the agent's own steering (desiredVelocity).</summary>
        private void Command(NavMeshAgent ag, float s, float now, float pace)
        {
            var planned = _plan != null && _plan.Line.Count >= 2;
            if (!planned && s >= pace) return;
            s = Mathf.Min(s, now + ag.acceleration * Time.deltaTime);
            // (never past the end of the first turn not yet passed in a frame, the step following the line past it, ruled 2026-12-03:
            // Arrival.Plan.Aim; a turn the step goes past is recorded passed, as at a fold the body's place cannot tell the legs apart)
            var passed = float.NaN;
            var d = planned ? _plan.Aim(ag.transform.position, _along, s * Time.deltaTime, out passed) - ag.transform.position : ag.desiredVelocity;
            d.y = planned ? 0f : d.y;
            var flat = new Vector2(d.x, d.z).magnitude;
            if (flat < 1e-4f && !planned) { d = ag.velocity; flat = new Vector2(d.x, d.z).magnitude; }
            if (!float.IsNaN(passed)) _along = Mathf.Max(_along, passed);
            if (flat < 1e-4f) { if (planned) ag.velocity = Vector3.zero; return; }
            // (a step that follows the line past a turn's end goes straight to its point, at |d| / dt, never over s)
            ag.velocity = d * ((float.IsNaN(passed) ? s : Mathf.Min(s, flat / Time.deltaTime)) / flat);
        }

        // ---- the walk's plan (design (i), ruled 2026-12-02 and 2026-12-03) -------------------------------------------------------
        // (the whole walk's path, its queued legs appended, planned as one line from the walk's start: a turn at a joint is planned with the
        // legs on both sides of it, and the body keeps to the line through the leg's switch)
        private readonly List<Vector3> _route = new();
        private Arrival.Plan _plan; private float _along, _v0, _pace, _floor;
        /// <summary>(S3 (ii), ruled 2026-12-03 20:00Z) A planned walk: its plan is its only path. Its agent is given none (Begin drops any it
        /// had; no leg assigns one), so every reader of the walk's path reads the plan (Walks, AtJoint, the legs' switch, the profile's gate,
        /// the townsperson's wait, LeftNow, Stand): in game, 10 of 10 refused steps had a kept agent path with no corners, and none
        /// occurred without one (r46b, r47d).</summary>
        private bool Planned => _plan != null && _plan.Line.Count >= 2;

        private void Begin(NavMeshAgent ag, IReadOnlyList<Vector3> path, float pace)
        {
            _route.Clear(); if (path != null) _route.AddRange(path);
            var v = ag.velocity; v.y = 0f; _v0 = v.magnitude; _pace = pace; _along = 0f; _t42First = true;   // TEMP u50b2 (R1)
            _stepAt = null; _vNow = _v0;
            _stepN = 0;
            _t43Drift = 0f; _t43Err = 0f;   // TEMP u50b3 (Q1)
            if (_t45Others != null && _t45Over > 0) Debug.Log($"TRACE45s: {Unit?.C?.Id} f{Time.frameCount} the last walk's least clearance to another agent {_t45Min * 1000f:0.0} mm ({_t45MinWho}), {_t45Over} overlapping frame-pairs");   // TEMP u50b4 (S5)
            _t45Others = null; _t45Min = float.MaxValue; _t45MinWho = null; _t45Over = 0;   // TEMP u50b4 (S5)
            // (the slowest the played gait can render, ruled 2026-12-03: a walk's, Arrival.WalkFloor; a sneak, crouched at its own pace, has none)
            var anim = Speed == null && Body != null ? Body.GetComponentInChildren<Animator>() : null;
            _floor = anim != null ? Arrival.WalkFloor(anim) : 0f;
            Replan(ag);
            // (Q1) a planned walk's agent is stopped from the walk's start: only the walk's own steps move the body (measured from here). (S3
            // (ii), ruled 2026-12-03 20:00Z) with no path: any the agent had is dropped, and none is assigned (see Planned)
            if (_plan != null && ag.isOnNavMesh) { if (Planned) ag.ResetPath(); ag.isStopped = true; ag.velocity = Vector3.zero; _stepAt = ag.transform.position; }
        }

        // (the turns kept on the mesh the agent walks, ruled 2026-12-03: a straight step that meets none of its edges; a turn slower than the
        // played gait can render turned in place)
        // TEMP r55 (G3, G4): the mover each frame for three units, and their plans
        private static readonly HashSet<string> T55Units = new() { "npc_sh_01", "npc_rd_t2", "npc_sh_11" };
        private float _t55Limit, _t55Top, _t55Pace;
        private void T55Log(NavMeshAgent ag, float s, float left, float dt, float took, float vNow, float legs, string how)
        {
            var id = Unit?.C?.Id;
            if (id == null || !T55Units.Contains(id) || ag == null) return;
            var anim = _person != null ? _person.Animator : null;
            if (anim != null) SecondFace.Game.People.Pace.T55Watch[anim] = (id, Time.time + 0.8f);
            if (anim != null) SecondFace.Game.Fighting.Fighter.T56Walkers[anim] = (id, left, Time.frameCount);   // TEMP r56 (H4)
            var p = ag.transform.position;
            var turn = "none";
            if (_plan != null) foreach (var t in _plan.Turns) if (t.S1 > _along) { turn = $"S0 {t.S0:0.0000} S1 {t.S1:0.0000} V {t.V:0.000000} approach {t.Approach:0.000000} cos {t.CosT:0.000000} R {t.R:0.000} hold {t.Hold} shrunk {t.Shrunk}"; break; }
            Debug.Log($"TRACE55M: {id} f{Time.frameCount} {how} along {_along:0.0000} left {left:0.0000} limit {_t55Limit:0.000000} top {_t55Top:0.000000} pace {_t55Pace:0.0000} s {s:G9} dt {dt:G9} "
                + $"took {took:G9} ({(dt > 0f ? took / dt : 0f):G9} m/s) vNow {vNow:0.000000} legs {legs:0.000000} at ({p.x:G9}, {p.z:G9}) agent v {ag.velocity.magnitude:0.0000} stopped {ag.isStopped}; the turn ahead: {turn}");
        }
        private void T55Plan()
        {
            var id = Unit?.C?.Id;
            if (id == null || !T55Units.Contains(id) || _plan == null) return;
            var ts = string.Join("; ", System.Linq.Enumerable.Select(_plan.Turns, t => $"S0 {t.S0:0.0000} S1 {t.S1:0.0000} V {t.V:0.000000} approach {t.Approach:0.000000} cos {t.CosT:0.000000} R {t.R:0.000} hold {t.Hold}"));
            Debug.Log($"TRACE55P: {id} f{Time.frameCount} a plan: route {_route.Count} corners, v0 {_v0:0.0000} pace {_pace:0.0000} floor {_floor:0.0000}, length {_plan.Length:0.0000}, turns [{ts}]");
        }

        // TEMP r59 (N4 a): each planned step in its last 0.6 m, by unit and frame: the game's own speed, its sources, the time and the step
        public static readonly Dictionary<(string, int), string> T59Steps = new();
        private void T59Rec(float s, float left, float dt, float planned, float took)
        {
            var id = Unit?.C?.Id;
            if (id == null || left > 0.6f || T59Steps.Count > 100000) return;
            T59Steps[(id, Time.frameCount)] = $"game: s {s:G9} m/s (top {_t55Top:G9}, plan limit {_t55Limit:G9}, pace {_t55Pace:G9}), left {left:G9} m, dt {dt:G9} s, vNow before {_vNow:G9}; "
                + $"stride {planned:G9} m = {(dt > 0f ? planned / dt : 0f):G9} m/s, took {took:G9} m; stride over s x dt by {(s * dt > 0f ? (planned / (s * dt) - 1f) * 100f : 0f):0.0000} %";
        }

        /// <summary>A test seam (L5, ruled 2026-12-04): each plan a walk is given, by its body, with the line it walks (the plan's own list,
        /// never changed after: a new plan is a new list). The fight's judge reads a step's progress along it.</summary>
        public static event System.Action<Transform, IReadOnlyList<Vector3>> PlanMade;

        private void Replan(NavMeshAgent ag)
        {
            if (ag == null || _route.Count < 2) { _plan = null; return; }
            var mask = ag.areaMask;
            _plan = Arrival.Plan.Of(_route, _v0, _pace, ag.acceleration, ag.acceleration, ag.radius, (a, b) => !NavMesh.Raycast(a, b, out _, mask), _floor);
            PlanMade?.Invoke(Body, _plan.Line);
            T55Plan();   // TEMP r55 (G3, G4)
        }

        /// <summary>What is left of the present leg (the walk's loop and its joints read the game's one definition, <see cref="Arrival.Left"/>,
        /// design (i)); with no leg, the plan's line (S3 (ii): a planned walk's agent has no path); with neither, the agent's remainingDistance.</summary>
        private float LeftNow(NavMeshAgent ag) => _now != null && _now.Count >= 2 ? Arrival.Left(_now, ag.transform.position)
            : Planned ? Arrival.Left(_plan.Line, ag.transform.position) : ag.remainingDistance;

        /// <summary>The move's end: the agent's braking and the routine's distance back, no path left (a planned walk's agent has none, S3
        /// (ii)), no speed left.</summary>
        private static void Stand(NavMeshAgent ag, bool braking, bool planned)
        {
            if (ag == null) return;
            ag.autoBraking = braking;
            if (!planned && ag.isOnNavMesh && ag.hasPath) ag.ResetPath();
            if (ag.isOnNavMesh) { ag.velocity = Vector3.zero; ag.isStopped = false; }
        }

        // ---- a walk's legs (F3, ruled 2026-11-28) ---------------------------------------------------------------------------
        private readonly List<(Vector3 Goal, IReadOnlyList<Vector3> Path, System.Action Joint)> _legs = new();
        private readonly List<Vector3> _joined = new();
        private IReadOnlyList<Vector3> _now;
        /// <summary>(S2) The leg the body was walking when the present one was begun, until it has left it (<see cref="Arrival.WalkLeft"/>).</summary>
        private IReadOnlyList<Vector3> _was;
        // (the agent as the walk found it, put back at its end; kept here and not in the routine, since a walk replaced by the next
        // is stopped with StopCoroutine, which runs no finally)
        private bool _held, _braking0; private float _speed0, _stop0;

        public bool Queue(Vector3 goal, IReadOnlyList<Vector3> path, System.Action atJoint)
        {
            if (!_walking || _walk == null || Body == null || path == null || path.Count < 2) return false;
            _legs.Add((goal, path, atJoint));
            var was = Planned;
            for (var k = 1; k < path.Count; k++) _route.Add(path[k]);
            Replan(Agent);
            // (S3 (ii)) a walk planned only now: its agent's path dropped and the agent stopped, as Begin does
            var ag = Agent;
            if (!was && Planned && ag != null && ag.isOnNavMesh) { ag.ResetPath(); ag.isStopped = true; ag.velocity = Vector3.zero; _stepAt = ag.transform.position; }
            Join();
            return true;
        }

        /// <summary>The planned path from here to the last goal queued: this leg's corners, then each queued leg's after its first
        /// (its start is the goal before it, a corner of the joined path: F2 slows for the joint's angle).</summary>
        private void Join()
        {
            _joined.Clear();
            if (_now != null) _joined.AddRange(_now);
            foreach (var l in _legs) for (var k = 1; k < l.Path.Count; k++) _joined.Add(l.Path[k]);
        }

        private NavMeshAgent Agent => _walker != null ? _walker.Agent : _person != null ? _person.Agent : null;

        /// <summary>The agent put back as the walk found it (its braking, its speed and stopping distance), its pace dropped.</summary>
        private void Release()
        {
            if (_walker != null) _walker.PaceSpeed = null;
            if (_person != null) _person.PaceSpeed = null;
            var planned = Planned;
            _legs.Clear(); _now = null; _was = null; _joined.Clear(); _route.Clear(); _plan = null;
            var ag = Agent;
            if (!_held || ag == null) { _held = false; return; }
            _held = false;
            Stand(ag, _braking0, planned);
            if (_walker != null) ag.stoppingDistance = Walker.Stop;
            else { ag.speed = _speed0; ag.stoppingDistance = _stop0; }
        }

        /// <summary>The next leg, before the agent reaches this one's goal (on its destination it would stop dead in one frame,
        /// MRC §19.6): when what is left of this leg is within the next frame's step.</summary>
        private bool AtJoint(NavMeshAgent ag)
        {
            if (_legs.Count == 0 || _now == null || (!Planned && ag.pathPending)) return false;
            var v = ag.velocity; v.y = 0f;
            var speed = _plan != null && _plan.Line.Count >= 2 ? _vNow : v.magnitude;   // (Q1) a planned walk: the body's last step
            return Arrival.AtJoint(_now, ag.transform.position, speed, Time.deltaTime);
        }

        /// <summary>Legs still queued when a walk gave up (its 6 s a leg): each said reached, so the moves' ends stay paired, the
        /// body left where it stands (the fight's move tests report it off its goal); the last goal.</summary>
        private Vector3 Unwalked(Vector3 goal)
        {
            if (_legs.Count > 0) Debug.LogWarning($"Combat: a walk gave up with {_legs.Count} leg(s) still queued ({Unit?.C?.Id})");
            while (_legs.Count > 0) { var next = _legs[0]; _legs.RemoveAt(0); goal = next.Goal; next.Joint?.Invoke(); }
            return goal;
        }

        private IEnumerator Walk(Vector3 goal, IReadOnlyList<Vector3> path)
        {
            var t0 = Time.time;
            _legs.Clear(); _now = path; _was = null; Join();
            // a fight's moves are at a jog (a walk across a square under fire reads as a stroll, and drags the turn)
            // (the fight's own move goes onto its spot: at stopping distance 0, there when under Arrived; the routines' distances, a
            // townsperson's 0.4 m and the walker's 0.15, stop short of a place on purpose and once left the body 0.4-0.5 m off the
            // battle's goal, MRC §19.5; the routine's distance back after. It brakes as a person does, Arrival: the agent's own braking,
            // off for the move, stopped a jog at 9-14 m/s² within two of its radii of the spot. Queued legs are walked on through their
            // joints, F3: the profile reads the joined path, so it brakes only for the last goal and for the joints' angles)
            if (_walker != null)
            {
                // (S3 (ii), ruled 2026-12-03 20:00Z) readied as any walk is (stood, on the mesh, its stopping distance 0) with no path: a planned
                // walk's agent is given none; a walk Begin finds with no plan steers on the agent's own path, assigned there
                var ready = _walker.GoTo(goal, 0f, false);
                var ag = _walker.Agent;
                var pace = Speed ?? Mathf.Max(ag.speed, Walker.JogSpeed);
                ag.speed = pace;
                Begin(ag, path, pace);
                if (ready && !Planned && _walker.Goal is { } wg) ag.SetDestination(wg);
                _braking0 = ag.autoBraking; _held = true; ag.autoBraking = false;
                var w = _walker;
                try
                {
                    yield return null;
                    BeginEnd();
                    // (L1, ruled 2026-12-04) from here the step sets the legs, in its own frame: the walker's Update leaves them
                    if (w != null) w.LegsByStep = true;
                    while (w != null && ag != null && ag.isOnNavMesh && Walks(ag) && Time.time - t0 < LegSeconds)
                    {
                        if (AtJoint(ag) || (_legs.Count > 0 && (Planned || !ag.pathPending) && LeftNow(ag) <= Arrived))
                        {
                            var next = _legs[0]; _legs.RemoveAt(0);
                            goal = next.Goal; _was = _now; _now = next.Path; Join();
                            w.GoTo(goal, 0f, !Planned); t0 = Time.time;   // (S3 (ii): a planned walk's next leg assigns no path)
                            next.Joint?.Invoke();
                        }
                        // (every frame while the walk has a plan, a leg's switch included, ruled 2026-12-03: on the frame a next leg is set
                        // the agent's path is pending, and uncommanded it steered itself, 1.66 mm short of the plan's step (median, 46 joints,
                        // u44); the agent's own steering never moves a body that has a plan)
                        if (Planned || !ag.pathPending) w.PaceSpeed = Profile(ag, goal, pace, Walker.PaceDamp);
                        // (L1) the legs given this frame's step in this frame (the walker's Update ran before the step, a frame behind it)
                        if (w.Animator != null) SecondFace.Game.People.Pace.Set(w.Animator, w.PaceSpeed ?? ag.velocity.magnitude, w.Sneaking, Walker.PaceDamp);
                        yield return null;
                    }
                }
                finally
                {
                    // (L1) the walk's last frame took no step: its legs at the body's speed then, 0, and the walker's Update has them again
                    if (w != null && w.LegsByStep) { w.LegsByStep = false; if (w.Animator != null) SecondFace.Game.People.Pace.Set(w.Animator, 0f, w.Sneaking, Walker.PaceDamp); }
                    if (w != null) w.PaceSpeed = null; if (_held && ag != null) { Stand(ag, _braking0, Planned); _held = false; }
                }
                var why = EndWhy(ag, t0);
                goal = Unwalked(goal);
                if (_walker != null && ag != null) { Settle(ag, goal, why); ag.stoppingDistance = Walker.Stop; }
                _now = null; _was = null; _joined.Clear(); _route.Clear(); _plan = null;
            }
            else if (_person != null && _person.Agent != null && _person.Agent.enabled && _person.Agent.isOnNavMesh)
            {
                var ag = _person.Agent;
                _speed0 = ag.speed; _stop0 = ag.stoppingDistance;
                var top = Speed ?? Walker.JogSpeed;
                ag.speed = top;
                Begin(ag, path, top);
                ag.stoppingDistance = 0f;
                _braking0 = ag.autoBraking; _held = true; ag.autoBraking = false;
                var p = _person;
                try
                {
                    if (!Planned) ag.SetDestination(goal);   // (S3 (ii): a planned walk's agent is given no path)
                    yield return null;
                    while (!Planned && p != null && ag != null && ag.pathPending && Time.time - t0 < 2f) yield return null;
                    BeginEnd();
                    // (L1, ruled 2026-12-04) from here the step sets the legs, in its own frame: the person's Update leaves them
                    if (p != null) p.LegsByStep = true;
                    while (p != null && ag != null && ag.isOnNavMesh && Walks(ag) && Time.time - t0 < LegSeconds)
                    {
                        if (AtJoint(ag) || (_legs.Count > 0 && (Planned || !ag.pathPending) && LeftNow(ag) <= Arrived))
                        {
                            var next = _legs[0]; _legs.RemoveAt(0);
                            goal = next.Goal; _was = _now; _now = next.Path; Join();
                            if (!Planned) ag.SetDestination(goal); t0 = Time.time;   // (S3 (ii): a planned walk's next leg assigns no path)
                            next.Joint?.Invoke();
                        }
                        // (every frame while the walk has a plan, a leg's switch included, as the walker's above)
                        if (Planned || !ag.pathPending) p.PaceSpeed = Profile(ag, goal, top, Townsperson.AgentDamp);
                        // (L1) the legs given this frame's step in this frame
                        if (p.Animator != null) SecondFace.Game.People.Pace.Set(p.Animator, p.PaceSpeed ?? ag.velocity.magnitude, false, Townsperson.AgentDamp);
                        yield return null;
                    }
                }
                finally
                {
                    // (L1) the walk's last frame took no step: its legs at the body's speed then, 0, and the person's Update has them again
                    if (p != null && p.LegsByStep) { p.LegsByStep = false; if (p.Animator != null) SecondFace.Game.People.Pace.Set(p.Animator, 0f, false, Townsperson.AgentDamp); }
                    if (p != null) p.PaceSpeed = null; if (_held && ag != null) { Stand(ag, _braking0, Planned); _held = false; }
                }
                var why = EndWhy(ag, t0);
                goal = Unwalked(goal);
                if (_person != null && ag != null) { Settle(ag, goal, why); ag.speed = _speed0; ag.stoppingDistance = _stop0; }
                _now = null; _was = null; _joined.Clear(); _route.Clear(); _plan = null;
            }
            else
            {
                Body.position = goal; yield return null;
                // (no agent: each queued leg is its goal at once)
                while (_legs.Count > 0) { var next = _legs[0]; _legs.RemoveAt(0); Body.position = next.Goal; next.Joint?.Invoke(); yield return null; }
                _now = null; _was = null; _joined.Clear(); _route.Clear(); _plan = null;
            }
        }

        private double _next = double.NaN;
        public void FaceNext(double facing) => _next = facing;
        public void FaceWalk(double facing) { }

        public IEnumerator OnAim(Vector3 at)
        {
            if (Body == null) yield break;
            var to = at - Body.position; to.y = 0f;
            var next = _next; _next = double.NaN;
            if (double.IsNaN(next) && to.sqrMagnitude < 0.01f) yield break;
            var from = Body.rotation; var goal = !double.IsNaN(next) ? Quaternion.Euler(0f, (float)next, 0f) : Quaternion.LookRotation(to.normalized, Vector3.up);
            var secs = Mathf.Max(0.05f, Pace.Seconds(0.25f, Theirs));
            for (var t = 0f; t < 1f; t += Time.deltaTime / secs) { if (Body == null) yield break; Body.rotation = Quaternion.Slerp(from, goal, t); yield return null; }
            if (Body != null) Body.rotation = goal;
        }

        public IEnumerator OnFire(Vector3 at, bool hit, int round, int rounds = 1)
        {
            if (Body == null) yield break;
            yield return _fx.Tracer(Body.position + Vector3.up * 1.35f + Body.forward * 0.4f, at, Mathf.Max(0.04f, Pace.Seconds(0.07f, Theirs)), Pace.Seconds(0.12f, Theirs));
        }

        public IEnumerator OnStrike(Vector3 at, bool hit, AppliedPlay play = null)
        {
            yield return CombatFx.Wait(Pace.Seconds(0.2f, Theirs));
            Ended(play);
        }

        public void OnHit(Vector3 from, string zone, string kind, AppliedPlay play = null)
        {
            Ended(play);
            if (Body == null) return;
            var amb = Body.GetComponentInChildren<Ambient>();
            if (amb != null) amb.Gesture("wave");
        }

        public void OnMiss(Vector3 from, bool melee, AppliedPlay play = null) => Ended(play);

        /// <summary>(A1) Plays the battle ordered that a placeholder put its body on the end of at once (it plays no clip).</summary>
        public static int PlaysPlaced { get; private set; }
        private void Ended(AppliedPlay p)
        {
            if (p == null || !p.Shifts || Body == null || Moving) return;
            PlaysPlaced++;
            Combat.Done(p);
            Place(SecondFace.Game.World.WorldOrigin.ToUnity(p.X, Body.position.y, p.Z), double.IsNaN(p.Facing) ? Body.rotation : Quaternion.Euler(0f, (float)p.Facing, 0f));
        }

        public void OnEnd() { }

        public void OnFall(Vector3 from)
        {
            if (Body == null) return;
            var anim = Body.GetComponentInChildren<Animator>();
            if (anim != null)
            {
                var rag = anim.GetComponent<Ragdoll>();
                if (rag == null) rag = anim.gameObject.AddComponent<Ragdoll>();
                var push = Body.position - from; push.y = 0f;
                rag.Fall(push.normalized * 120f + Vector3.up * 20f, Body.position + Vector3.up * 1.2f);
            }
            if (_person != null && _person.Agent != null) _person.Agent.enabled = false;
        }

        public void OnRise()
        {
            var anim = Body != null ? Body.GetComponentInChildren<Animator>() : null;
            var rag = anim != null ? anim.GetComponent<Ragdoll>() : null;
            if (rag != null && rag.Fallen) rag.StandUp();
        }

        public void OnStance(string stance, AppliedPlay play = null) => Ended(play);

        public IEnumerator OnThrow(IReadOnlyList<Vector3> arc, string item = null, AppliedPlay play = null)
        {
            Ended(play);
            if (arc == null || arc.Count < 2) yield break;
            yield return OnAim(arc[arc.Count - 1]);
            yield return _fx.Arc(arc, Mathf.Max(0.1f, Pace.Seconds(0.6f, Theirs)));
        }

        public IEnumerator OnReload(AppliedPlay play = null) { Ended(play); yield return CombatFx.Wait(Pace.Seconds(0.3f, Theirs)); }

        public void OnHold(string mode) { }

        public void OnYield() { }

        public void Place(Vector3 at, Quaternion facing)
        {
            if (Body == null) return;
            var agent = _walker != null ? _walker.Agent : _person != null ? _person.Agent : null;
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.ResetPath();
                T46W.Warp(agent, at, "Place");   // TEMP u50b5 (S3): the recorder
            }
            else { T46W.Wrote(Body, "Place set"); Body.position = at; }   // TEMP u50b5 (S3): the recorder
            Body.rotation = facing;
        }

        /// <summary>The arc of a throw from a hand to a point (a parabola, apex by the distance), as world points.</summary>
        public static void ArcPoints(Vector3 from, Vector3 to, List<Vector3> into, int segments = 16)
        {
            into.Clear();
            var flat = to - from; flat.y = 0f;
            var apex = Mathf.Clamp(flat.magnitude * 0.35f, 1f, 6f);
            for (var i = 0; i <= segments; i++)
            {
                var t = i / (float)segments;
                var p = Vector3.Lerp(from, to, t);
                p.y += apex * 4f * t * (1f - t);
                into.Add(p);
            }
        }
    }
}
