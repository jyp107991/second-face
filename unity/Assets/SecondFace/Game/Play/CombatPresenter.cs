using System.Collections;
using System.Collections.Generic;
using SecondFace.Core.Combat;
using SecondFace.Game.People;
using UnityEngine;
using UnityEngine.AI;

namespace SecondFace.Game.Play
{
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
        bool Moving { get; }
        /// <summary>The most the lead-in under way may still take (s), from its own bound; 0 when none (Arrive's patience).</summary>
        float LeadInBound { get; }
        /// <summary>Walks on to <paramref name="goal"/> along <paramref name="path"/> (its first corner the walk's present goal) after
        /// the walk under way, through that goal without braking (F3); <paramref name="atJoint"/> is called as the body turns onto
        /// it. False when no walk begun without waiting is under way (the caller walks it as a move of its own).</summary>
        bool Queue(Vector3 goal, IReadOnlyList<Vector3> path, System.Action atJoint);
        /// <summary>Turns to face a point and raises the weapon (A3, A4: aim; the placeholder only turns).</summary>
        IEnumerator OnAim(Vector3 at);
        /// <summary>One round fired at a point (A3: muzzle flash, recoil, shell, tracer); <paramref name="hit"/> whether it
        /// struck its mark; <paramref name="round"/> of <paramref name="rounds"/> (a burst's rounds come one call each).</summary>
        IEnumerator OnFire(Vector3 at, bool hit, int round, int rounds = 1);
        /// <summary>A blow struck (A4: wind-up, strike, follow-through).</summary>
        IEnumerator OnStrike(Vector3 at, bool hit);
        /// <summary>Struck (A5): from which way, where (head, torso, armL..., legL...), how hard (graze, hit, crit).</summary>
        void OnHit(Vector3 from, string zone, string kind);
        /// <summary>Missed (A5): a blow blocked or slipped (<paramref name="melee"/>), a shot flinched from.</summary>
        void OnMiss(Vector3 from, bool melee);
        /// <summary>Goes down (A8: the ragdoll), pushed away from <paramref name="from"/>.</summary>
        void OnFall(Vector3 from);
        /// <summary>Gets back up (A8).</summary>
        void OnRise();
        /// <summary>Takes a stance (A6, C2: stand, crouch, prone).</summary>
        void OnStance(string stance);
        /// <summary>Throws along an arc (A7; the arc's points from the hand to where it lands); <paramref name="item"/>: what
        /// is thrown (an item id; null: the active weapon).</summary>
        IEnumerator OnThrow(IReadOnlyList<Vector3> arc, string item = null);
        /// <summary>Reloads (A3).</summary>
        IEnumerator OnReload();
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
        }

        /// <summary>A fight's move is there when its agent is this near its spot (m).</summary>
        public const float Arrived = 0.01f;
        /// <summary>The last of a move settled onto its spot: at most this far (m), under a walking frame's step (1.4 m/s at 60 fps is
        /// 2.3 cm); a body farther off is left where it stands (the fight's move tests report it).</summary>
        public const float SettleMax = 0.02f;
        /// <summary>How far the last move of any body was settled onto its spot (m; the tests read it).</summary>
        public static float LastSettleAny { get; private set; }

        private void Settle(UnityEngine.AI.NavMeshAgent ag, Vector3 goal)
        {
            if (Body == null || ag == null) return;
            var d = goal - Body.position; d.y = 0f;
            LastSettleAny = d.magnitude;
            if (d.magnitude > 1e-5f && d.magnitude <= SettleMax && ag.isOnNavMesh) ag.Warp(new Vector3(goal.x, Body.position.y, goal.z));
        }

        /// <summary>One frame of a fight's move on its way to the spot: the agent's top speed from the stop's profile
        /// (<see cref="Arrival.Top"/>: its pace, slow enough to stop on the spot at a person's deceleration, never past it in a frame) and
        /// the legs' speed from the same profile (<see cref="Arrival.Legs"/>). The agent's own braking is off for the move (see Walk).
        /// The distance left is the flat distance along the battle's planned path (<see cref="Arrival.Left"/>, ruled 2026-11-28), not
        /// the agent's remainingDistance; with no path, the flat distance to the goal. With legs queued (F3) the path is the joined one,
        /// <paramref name="joined"/>, the body placed on it by its present leg <paramref name="leg"/> (the joined path's first part).</summary>
        private static float Profile(NavMeshAgent ag, Vector3 goal, float pace, float damp, IReadOnlyList<Vector3> leg, IReadOnlyList<Vector3> joined)
        {
            float left, corner = pace;
            if (leg != null && leg.Count >= 2)
            {
                var along = Arrival.Along(leg, ag.transform.position, out _);
                left = Mathf.Max(0f, Arrival.Length(joined) - along);
                // (and slow enough at each corner ahead on the battle's path, the joints included, to turn within its own radius, F2)
                corner = Arrival.CornersFrom(pace, joined, along, ag.acceleration, ag.radius);
            }
            else { var d = goal - ag.transform.position; d.y = 0f; left = d.magnitude; }
            var v = ag.velocity; v.y = 0f;
            var s = Mathf.Min(Arrival.Top(pace, left, Time.deltaTime), corner);
            ag.speed = s;
            Command(ag, s, v.magnitude, pace);
            return Arrival.Legs(v.magnitude, left, damp);
        }

        /// <summary>While the stop's profile binds (<paramref name="s"/> under the walk's <paramref name="pace"/>): the command on the
        /// channel the agent applies in its next step, its velocity, along its own steering (desiredVelocity: the path's corners and its
        /// avoidance), at the profile's speed or, where the body is slower, its present speed plus the agent's own acceleration over the
        /// frame, on the ground. The agent applies a speed alone two frames late and then at its acceleration, a velocity in its next
        /// step, with its path and avoidance kept (the bare-agent probe, u19, 2026-11-28: straight, a right-angle corner, past a standing
        /// agent). Commanded only when braking, a body below the profile (from a start, or slowed by avoidance) sped up on the speed's
        /// lag past the falling bound, 1.3-7.6 mm (u24); where the profile does not bind, the walk stays the agent's own.</summary>
        private static void Command(NavMeshAgent ag, float s, float now, float pace)
        {
            if (s >= pace) return;
            s = Mathf.Min(s, now + ag.acceleration * Time.deltaTime);
            var d = ag.desiredVelocity;
            var flat = new Vector2(d.x, d.z).magnitude;
            if (flat < 1e-4f) { d = ag.velocity; flat = new Vector2(d.x, d.z).magnitude; }
            if (flat < 1e-4f) return;
            ag.velocity = d * (s / flat);
        }

        /// <summary>The move's end: the agent's braking and the routine's distance back, no path left, no speed left.</summary>
        private static void Stand(NavMeshAgent ag, bool braking)
        {
            if (ag == null) return;
            ag.autoBraking = braking;
            if (ag.isOnNavMesh && ag.hasPath) ag.ResetPath();
            if (ag.isOnNavMesh) ag.velocity = Vector3.zero;
        }

        // ---- a walk's legs (F3, ruled 2026-11-28) ---------------------------------------------------------------------------
        private readonly List<(Vector3 Goal, IReadOnlyList<Vector3> Path, System.Action Joint)> _legs = new();
        private readonly List<Vector3> _joined = new();
        private IReadOnlyList<Vector3> _now;
        // (the agent as the walk found it, put back at its end; kept here and not in the routine, since a walk replaced by the next
        // is stopped with StopCoroutine, which runs no finally)
        private bool _held, _braking0; private float _speed0, _stop0;

        public bool Queue(Vector3 goal, IReadOnlyList<Vector3> path, System.Action atJoint)
        {
            if (!_walking || _walk == null || Body == null || path == null || path.Count < 2) return false;
            _legs.Add((goal, path, atJoint));
            Join();
            TraceTemp24.Queued(Unit?.C?.Id, Agent, _now, _legs.Count);   // TraceTemp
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
            _legs.Clear(); _now = null; _joined.Clear();
            var ag = Agent;
            if (!_held || ag == null) { _held = false; return; }
            _held = false;
            Stand(ag, _braking0);
            if (_walker != null) ag.stoppingDistance = Walker.Stop;
            else { ag.speed = _speed0; ag.stoppingDistance = _stop0; }
        }

        /// <summary>The next leg, before the agent reaches this one's goal (on its destination it would stop dead in one frame,
        /// MRC §19.6): when what is left of this leg is within the next frame's step.</summary>
        private bool AtJoint(NavMeshAgent ag)
        {
            if (_legs.Count == 0 || _now == null || ag.pathPending) return false;
            var v = ag.velocity; v.y = 0f;
            return Arrival.Left(_now, ag.transform.position) <= v.magnitude * Time.deltaTime + Arrived;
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
            _legs.Clear(); _now = path; Join();
            // a fight's moves are at a jog (a walk across a square under fire reads as a stroll, and drags the turn)
            // (the fight's own move goes onto its spot: at stopping distance 0, there when under Arrived; the routines' distances, a
            // townsperson's 0.4 m and the walker's 0.15, stop short of a place on purpose and once left the body 0.4-0.5 m off the
            // battle's goal, MRC §19.5; the routine's distance back after. It brakes as a person does, Arrival: the agent's own braking,
            // off for the move, stopped a jog at 9-14 m/s² within two of its radii of the spot. Queued legs are walked on through their
            // joints, F3: the profile reads the joined path, so it brakes only for the last goal and for the joints' angles)
            if (_walker != null)
            {
                _walker.GoTo(goal, 0f);
                var ag = _walker.Agent;
                var pace = Speed ?? Mathf.Max(ag.speed, Walker.JogSpeed);
                ag.speed = pace;
                _braking0 = ag.autoBraking; _held = true; ag.autoBraking = false;
                var w = _walker;
                try
                {
                    yield return null;
                    while (w != null && ag != null && ag.isOnNavMesh && (ag.pathPending || ag.remainingDistance > Arrived || _legs.Count > 0) && Time.time - t0 < LegSeconds)
                    {
                        TraceTemp24.Row(Unit?.C?.Id, ag, _now, _legs.Count);   // TraceTemp
                        if (AtJoint(ag) || (_legs.Count > 0 && !ag.pathPending && ag.remainingDistance <= Arrived))
                        {
                            TraceTemp24.Joint(Unit?.C?.Id, ag, AtJoint(ag), _now);   // TraceTemp
                            var next = _legs[0]; _legs.RemoveAt(0);
                            goal = next.Goal; _now = next.Path; Join();
                            w.GoTo(goal, 0f); t0 = Time.time;
                            next.Joint?.Invoke();
                        }
                        if (!ag.pathPending) w.PaceSpeed = Profile(ag, goal, pace, Walker.PaceDamp, _now, _joined);
                        yield return null;
                    }
                }
                finally { if (w != null) w.PaceSpeed = null; if (_held && ag != null) { Stand(ag, _braking0); _held = false; } }
                goal = Unwalked(goal);
                if (_walker != null && ag != null) { Settle(ag, goal); ag.stoppingDistance = Walker.Stop; }
                _now = null; _joined.Clear();
            }
            else if (_person != null && _person.Agent != null && _person.Agent.enabled && _person.Agent.isOnNavMesh)
            {
                var ag = _person.Agent;
                _speed0 = ag.speed; _stop0 = ag.stoppingDistance;
                var top = Speed ?? Walker.JogSpeed;
                ag.speed = top;
                ag.stoppingDistance = 0f;
                _braking0 = ag.autoBraking; _held = true; ag.autoBraking = false;
                var p = _person;
                try
                {
                    ag.SetDestination(goal);
                    yield return null;
                    while (p != null && ag != null && ag.pathPending && Time.time - t0 < 2f) yield return null;
                    while (p != null && ag != null && ag.isOnNavMesh && (ag.remainingDistance > Arrived || _legs.Count > 0) && Time.time - t0 < LegSeconds)
                    {
                        TraceTemp24.Row(Unit?.C?.Id, ag, _now, _legs.Count);   // TraceTemp
                        if (AtJoint(ag) || (_legs.Count > 0 && !ag.pathPending && ag.remainingDistance <= Arrived))
                        {
                            TraceTemp24.Joint(Unit?.C?.Id, ag, AtJoint(ag), _now);   // TraceTemp
                            var next = _legs[0]; _legs.RemoveAt(0);
                            goal = next.Goal; _now = next.Path; Join();
                            ag.SetDestination(goal); t0 = Time.time;
                            next.Joint?.Invoke();
                        }
                        if (!ag.pathPending) p.PaceSpeed = Profile(ag, goal, top, Townsperson.AgentDamp, _now, _joined);
                        yield return null;
                    }
                }
                finally { if (p != null) p.PaceSpeed = null; if (_held && ag != null) { Stand(ag, _braking0); _held = false; } }
                goal = Unwalked(goal);
                if (_person != null && ag != null) { Settle(ag, goal); ag.speed = _speed0; ag.stoppingDistance = _stop0; }
                _now = null; _joined.Clear();
            }
            else
            {
                Body.position = goal; yield return null;
                // (no agent: each queued leg is its goal at once)
                while (_legs.Count > 0) { var next = _legs[0]; _legs.RemoveAt(0); Body.position = next.Goal; next.Joint?.Invoke(); yield return null; }
                _now = null; _joined.Clear();
            }
        }

        public IEnumerator OnAim(Vector3 at)
        {
            if (Body == null) yield break;
            var to = at - Body.position; to.y = 0f;
            if (to.sqrMagnitude < 0.01f) yield break;
            var from = Body.rotation; var goal = Quaternion.LookRotation(to.normalized, Vector3.up);
            var secs = Mathf.Max(0.05f, Pace.Seconds(0.25f, Theirs));
            for (var t = 0f; t < 1f; t += Time.deltaTime / secs) { if (Body == null) yield break; Body.rotation = Quaternion.Slerp(from, goal, t); yield return null; }
            if (Body != null) Body.rotation = goal;
        }

        public IEnumerator OnFire(Vector3 at, bool hit, int round, int rounds = 1)
        {
            if (Body == null) yield break;
            yield return _fx.Tracer(Body.position + Vector3.up * 1.35f + Body.forward * 0.4f, at, Mathf.Max(0.04f, Pace.Seconds(0.07f, Theirs)), Pace.Seconds(0.12f, Theirs));
        }

        public IEnumerator OnStrike(Vector3 at, bool hit)
        {
            yield return CombatFx.Wait(Pace.Seconds(0.2f, Theirs));
        }

        public void OnHit(Vector3 from, string zone, string kind)
        {
            if (Body == null) return;
            var amb = Body.GetComponentInChildren<Ambient>();
            if (amb != null) amb.Gesture("wave");
        }

        public void OnMiss(Vector3 from, bool melee) { }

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

        public void OnStance(string stance) { }

        public IEnumerator OnThrow(IReadOnlyList<Vector3> arc, string item = null)
        {
            if (arc == null || arc.Count < 2) yield break;
            yield return OnAim(arc[arc.Count - 1]);
            yield return _fx.Arc(arc, Mathf.Max(0.1f, Pace.Seconds(0.6f, Theirs)));
        }

        public IEnumerator OnReload() { yield return CombatFx.Wait(Pace.Seconds(0.3f, Theirs)); }

        public void OnHold(string mode) { }

        public void OnYield() { }

        public void Place(Vector3 at, Quaternion facing)
        {
            if (Body == null) return;
            var agent = _walker != null ? _walker.Agent : _person != null ? _person.Agent : null;
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.ResetPath();
                agent.Warp(at);
            }
            else Body.position = at;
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

namespace SecondFace.Game.Play
{
    /// <summary>TraceTemp (relaunch 24, never committed): u30's trace.</summary>
    public static class TraceTemp24
    {
        private static System.IO.StreamWriter _w;
        private static readonly System.Collections.Generic.Dictionary<string, object> Started = new();
        private static UnityEngine.AI.NavMeshAgent[] _all = new UnityEngine.AI.NavMeshAgent[0]; private static float _allAt = -10f;
        public static bool D4;
        public static string EdgeWhy; public static UnityEngine.Vector3? EdgeHit;
        private static int _edges, _edgeDiff, _edgeLines; private static readonly System.Collections.Generic.Dictionary<string, int> Why = new();
        public static void L(string s)
        {
            try
            {
                if (_w == null)
                {
                    var dir = System.IO.Path.Combine(UnityEngine.Application.dataPath, "../test-results"); System.IO.Directory.CreateDirectory(dir);
                    _w = new System.IO.StreamWriter(System.IO.Path.Combine(dir, "f3_trace.txt"), true) { AutoFlush = true };
                }
                _w.WriteLine($"{UnityEngine.Time.frameCount} {UnityEngine.Time.time:0.000} {s}");
            }
            catch { }
        }
        public static string P(UnityEngine.Vector3 v) => $"({v.x:0.000},{v.y:0.000},{v.z:0.000})";
        private static float Flat(UnityEngine.Vector3 a, UnityEngine.Vector3 b) { a.y = 0f; b.y = 0f; return UnityEngine.Vector3.Distance(a, b); }
        public static void Row(string id, UnityEngine.AI.NavMeshAgent ag, System.Collections.Generic.IReadOnlyList<UnityEngine.Vector3> plan, int legs)
        {
            if (ag == null || !ag.isOnNavMesh) return;
            id ??= "?";
            if (!ag.pathPending && ag.hasPath && plan != null && (!Started.TryGetValue(id, out var was) || !ReferenceEquals(was, plan)))
            {
                Started[id] = plan;
                var c = ag.path.corners;
                var sb = new System.Text.StringBuilder();
                sb.Append($"START {id} agent {c.Length}:"); foreach (var x in c) sb.Append(' ').Append(P(x));
                sb.Append($" | plan {plan.Count}:"); foreach (var x in plan) sb.Append(' ').Append(P(x));
                if (c.Length > 1 && plan.Count > 1)
                {
                    var a = c[1] - c[0]; a.y = 0f; var b = plan[1] - plan[0]; b.y = 0f;
                    sb.Append($" | head {UnityEngine.Vector3.SignedAngle(b, a, UnityEngine.Vector3.up):0.00}deg startoff {new UnityEngine.Vector2(c[0].x - plan[0].x, c[0].z - plan[0].z).magnitude:0.0000} body {P(ag.transform.position)}");
                }
                L(sb.ToString());
            }
            if (UnityEngine.Time.time - _allAt > 0.5f) { _all = UnityEngine.Object.FindObjectsByType<UnityEngine.AI.NavMeshAgent>(UnityEngine.FindObjectsSortMode.None); _allAt = UnityEngine.Time.time; }
            UnityEngine.AI.NavMeshAgent near = null; var nd = float.MaxValue;
            foreach (var o in _all)
            {
                if (o == null || o == ag || !o.isActiveAndEnabled) continue;
                var d = o.transform.position - ag.transform.position; d.y = 0f;
                if (d.magnitude < nd) { nd = d.magnitude; near = o; }
            }
            L($"ROW {id} pos={P(ag.transform.position)} v={P(ag.velocity)} dv={P(ag.desiredVelocity)} steer={P(ag.steeringTarget)} next={P(ag.nextPosition)} pend={ag.pathPending} stale={ag.isPathStale} status={ag.pathStatus} corners={(ag.hasPath ? ag.path.corners.Length : 0)} near={(near != null ? near.name : "-")}@{nd:0.000} cap={ag.speed:0.000} legs={legs} dt={UnityEngine.Time.deltaTime:0.0000}");
        }
        public static void Queued(string id, UnityEngine.AI.NavMeshAgent ag, System.Collections.Generic.IReadOnlyList<UnityEngine.Vector3> now, int legs)
        {
            if (ag == null || !ag.isOnNavMesh) { L($"QUEUED {id ?? "?"} legs={legs} noagent"); return; }
            var v = ag.velocity; v.y = 0f; var sp = v.magnitude;
            var left = now != null && now.Count >= 2 ? Arrival.Left(now, ag.transform.position) : -1f;
            var stopd = sp * sp / (2f * Arrival.Deceleration);
            L($"QUEUED {id ?? "?"} legs={legs} left={left:0.000} v={sp:0.000} stopd={stopd:0.000} cap={ag.speed:0.000} pend={ag.pathPending} late={(left >= 0f && left < stopd + sp * UnityEngine.Time.deltaTime)}");
        }
        public static void Joint(string id, UnityEngine.AI.NavMeshAgent ag, bool atJoint, System.Collections.Generic.IReadOnlyList<UnityEngine.Vector3> now)
        {
            var v = ag.velocity; v.y = 0f;
            var left = now != null && now.Count >= 2 ? Arrival.Left(now, ag.transform.position) : -1f;
            L($"JOINT {id ?? "?"} trigger={(atJoint ? "atjoint" : "arrived")} left={left:0.000} v={v.magnitude:0.000} cap={ag.speed:0.000} pend={ag.pathPending} rem={(ag.pathPending ? -1f : ag.remainingDistance):0.000} pos={P(ag.transform.position)}");
        }
        public static void EdgeRow(string who, UnityEngine.Vector3 at, float hole, UnityEngine.Vector3 inside, UnityEngine.Vector3 toward, UnityEngine.Vector3? nw, UnityEngine.Vector3? old)
        {
            _edges++;
            var why = EdgeWhy ?? "?"; Why[why] = Why.TryGetValue(why, out var n) ? n + 1 : 1;
            var diff = nw.HasValue && old.HasValue ? Flat(nw.Value, old.Value) : (nw.HasValue != old.HasValue ? 99f : 0f);
            if (diff > 0.02f) _edgeDiff++;
            var hitd = EdgeHit.HasValue ? Flat(EdgeHit.Value, at) / UnityEngine.Mathf.Max(1e-4f, hole) : -1f;
            var line = $"{who} hole={hole:0.000} inside={P(inside)} toward={P(toward)} new={(nw.HasValue ? P(nw.Value) + $"@{Flat(nw.Value, at):0.000}" : "null")} old={(old.HasValue ? P(old.Value) + $"@{Flat(old.Value, at):0.000}" : "null")} why={why} hit/hole={hitd:0.000} diff={diff:0.000}";
            if (D4) L("EDGE D4 " + line);
            else if (diff > 0.02f && _edgeLines < 400) { _edgeLines++; L("EDGE " + line); }
            if (_edges % 500 == 0) L($"EDGESUM calls={_edges} differ>2cm={_edgeDiff} why={string.Join(",", System.Linq.Enumerable.Select(Why, kv => kv.Key + ":" + kv.Value))}");
        }
    }
}
