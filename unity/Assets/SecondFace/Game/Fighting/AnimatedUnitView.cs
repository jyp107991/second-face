using System.Collections;
using System.Collections.Generic;
using SecondFace.Core.Combat;
using SecondFace.Core.Inventory;
using SecondFace.Game.People;
using SecondFace.Game.Play;
using UnityEngine;
using UnityEngine.AI;

namespace SecondFace.Game.Fighting
{
    /// <summary>
    /// A fighter's body in the fight with captured motion and weapons in hands (COMBAT.md A1–A8), behind
    /// <see cref="IUnitView"/> (the fight asks for each beat; the rules have already happened): the weapon drawn as the fight
    /// begins and back in its holster or sling as it ends; walks on the people's own locomotion with the weapon carried
    /// over it (crouched: the captured sneak); a turn to face by stepping; the long gun raised to the shoulder, fired single
    /// or in bursts at its clip's own fire frames (muzzle flash, recoil, a spent case, the tracer from the muzzle), lowered;
    /// the pistol aimed by IK on a captured stance, its recoil a spring; blows by weapon and sex, the target struck at the
    /// clip's impact frame; a hit on every hit by direction and zone (crits staggering), a blow blocked or slipped; down
    /// into cover and out of it; the throw released at the clip's own frame and flown along its arc; the reload; a held shot
    /// held at the aim; hands up; the ragdoll's fall and the captured get-up for the side the body lies on. Every beat runs
    /// at the fight's pace (the speed setting, skip), and every state goes back to the weapon's ready stance by itself.
    /// The body's walking is <see cref="PlaceholderUnitView"/>'s (the agent's path, the walker's own when it is the player).
    /// </summary>
    public sealed class AnimatedUnitView : IUnitView
    {
        private readonly MonoBehaviour _host;
        private readonly CombatFx _fx;
        private readonly PlaceholderUnitView _walk;
        public Fighter Fighter { get; }
        public BattleUnit Unit { get; }
        public Transform Body { get; }
        public CombatPace Pace { get; set; } = CombatPace.Normal;
        public bool Theirs { get; }
        /// <summary>Walking a walk begun without waiting, from OnMove's start: its lead-in (the turn and the break from cover, the rise
        /// from prone) comes before the body's walk, and read as standing then, the move just begun was said ended (ruled 2026-11-29).</summary>
        /// (ruled 2026-12-03, P1) and from the walker's stop frame on through the walk's end turn, with no gap: done standing when false.
        public bool Moving => _leadIn || _walk.Moving || _walking || _endTurn || _bodyWait;
        /// <summary>(ruled 2026-12-03, P3) The walk itself under way, its lead-in included: false from its arrival (the move's end), before
        /// its end turn.</summary>
        /// (B1, ruled 2026-12-03 19:40Z) and from OnMove's call: its wait for the body to be unbound (guard 5) is the move's own state, so
        /// a move walked on is never said ended before its walk has begun (r47d: 226/226 ends raised in their begin's frame).
        public bool Walking => _bodyWait || _leadIn || _walk.Moving;
        /// <summary>(P1) The walk's end turn pending (the walker stopped, its end not yet taken) or under way.</summary>
        private bool EndTurnPending => _endTurn || (_walking && !_walk.Moving);
        /// <summary>The most the lead-in under way may still take (s): its turn's and its clip's own bounds; 0 when none.</summary>
        public float LeadInBound => _leadIn ? Mathf.Max(0f, _leadInEnd - Time.time) : 0f;
        private bool _leadIn; private float _leadInEnd;
        /// <summary>In a move's lead-in, from OnMove's start until the walk takes the body (the turn to face its path, the break from
        /// cover, the rise from prone): the battle has its goal (or takes it as the walk begins), so a clip ending here is not synced to
        /// the body's place (the step mechanism's one exception, ruled 2026-12-02).</summary>
        public bool LeadingIn => _leadingIn;
        /// <summary>The last logical facing the body was turned to (ruled 2026-12-03: the clip that starts next starts from it; NaN: none
        /// since its walk began, its fall or the fight's start).</summary>
        public double LogicalFacing { get; private set; } = double.NaN;
        /// <summary>Each turn onto a logical facing, as it ends (tests: the view, the facing, the body's yaw after it).</summary>
        public static event System.Action<AnimatedUnitView, double, float> Turned;
        /// <summary>Turns made with no logical facing to go to (from the body's place: a walk's lead-in, a body that has none yet).</summary>
        public static int LooseTurns;
        private double _next = double.NaN, _walkFacing = double.NaN;
        private bool _endTurn;
        // (S1) a move waiting at its start for its body (guard 5); (S4) end turns cancelled by a chained move, by count (a turn under way
        // compares the count it began with), and whether the last turn was cut so
        private bool _bodyWait, _turnCut; private int _turnCancels;
        /// <summary>(S1, guards 4 and 5) Turns and walks that waited for their body at their start, the frames they waited, the longest, those
        /// that went on at the bound (a failure, 0 expected); (S4) end turns cancelled by a chained move.</summary>
        public static int TurnWaits, TurnWaitFrames, WalkWaits, WalkWaitFrames, WaitMaxFrames, UnboundAtBound, EndTurnsCancelled;
        /// <summary>The longest a walk or a turn waits for her to be up again after a blow (s). At the fight's normal pace the wait is 0.36 s at
        /// most; at twice the pace, or with the other side's turns skipped, the order comes sooner and the bound is met with up to a quarter of the
        /// way back still to go.</summary>
        public const float BackWait = 0.4f;
        /// <summary>The logical facing of the action the stage presents next (Core's BattleHit/ThrowResult .Facing): its turn goes there.</summary>
        public void FaceNext(double facing) => _next = facing;
        /// <summary>The logical facing the walk under way ends on (Core's MoveOutcome.Facing): turned to as it ends.</summary>
        public void FaceWalk(double facing) => _walkFacing = facing;
        /// <summary>The body put on a facing by the battle (a turning clip's end, its shift): kept as the body's.</summary>
        internal void Faced(double facing) => LogicalFacing = facing;
        private bool _leadingIn;
        /// <summary>The break from cover's clip, waited for at most this long (s).</summary>
        public const float CoverLeaveBound = 1.5f;
        /// <summary>The rise from prone before a crouched walk, waited for at most this long (s).</summary>
        public const float ProneRiseBound = 4f;
        /// <summary>The most a turn to face takes (s): its longest, a half turn, and the beat after a big one (<see cref="Face"/>).</summary>
        private float FaceBound => Mathf.Max(0.12f, Secs(0.5f)) + Secs(0.12f);
        /// <summary>Getting up off the ground (the get-up playing).</summary>
        public bool Rising => _rising;
        /// <summary>On the ground (fallen, not yet up): the body's real fall (F1: a fall asked waits for the body's own ordered plays, while
        /// the view already takes no new ask).</summary>
        public bool Down => _fell;
        /// <summary>On the ground or getting up (the get-up gives the agent back at its end).</summary>
        public bool Grounded => _fell || _rising;
        /// <summary>This one is on their feet again when the fight is over (a companion, whoever boxes in a ring, a player whom the story picks up): they go down, lie
        /// and get up by captured motion, one actor's of each sex, each part joined to the next. Everybody else falls limp and stays down.</summary>
        public bool GetsUp { get; set; }

        private bool _down, _yielded, _holding, _aiming, _rising, _ended, _walking;
        /// <summary>(F1, ruled relaunch 54) The body has fallen (dropped, released, on its ragdoll); a fall asked (<c>_down</c>: no new ask taken)
        /// is pending (<c>_falling</c>) while it waits for the body's own ordered plays to end.</summary>
        private bool _fell, _falling;
        /// <summary>(F1) Ordered plays waiting on the walk's end turn (<see cref="AfterTurn"/>): part of the body's chain a fall waits for.</summary>
        private int _afterTurnOrdered;
        /// <summary>(F1, ruled relaunch 54) Falls that waited for the body's own ordered plays, the frames waited, the longest (frames), and those
        /// that fell at the bound or could not wait (a failure, 0 expected: logged as an error).</summary>
        public static int FallWaits, FallWaitFrames, FallWaitMax, FallsAtBound;
        private float _quietFor;   // the aim held with nothing done (s): since it was reached or the last round; lowers the weapon
        private int _blows, _misses, _moves;
        /// <summary>(A1, ruled 2026-12-03 19:40Z) The fight's own view (<see cref="CombatViews.Make"/>): its blows and answers are the battle's
        /// (Core <see cref="Battle.OrderPlay"/>), and without one it plays none of its own choosing. A view made apart from a fight (the gate's,
        /// the tests') chooses as before when it is given none.</summary>
        public bool Ordered { get; set; }
        /// <summary>(A1) The ordered plays that move the body, asked of the fighter and not yet begun (the carve takes each as it begins).</summary>
        private readonly List<AppliedPlay> _asked = new();
        /// <summary>(A1, Q3) Ordered plays the view could not play: the body put on the play's end at once (counted, logged).</summary>
        public static int Unplayed { get; private set; }
        private const float BeginBound = 8f;
        private string _stance = "stand";
        private string _heldItem;
        private Coroutine _tick;

        public AnimatedUnitView(BattleUnit unit, Transform body, MonoBehaviour host, CombatFx fx, Fighter fighter, Walker walker, Townsperson person, bool theirs)
        {
            Unit = unit; Body = body; _host = host; _fx = fx; Fighter = fighter; Theirs = theirs;
            _walk = new PlaceholderUnitView(unit, body, host, fx, walker, person, theirs);
            _walk.Stopped += WalkEnded;
            fighter.Dropped = NotPlayed;
            _stance = unit?.C?.Stance ?? "stand";
            var item = ItemOf(unit);
            _heldItem = item?.Id;
            fighter.Equip(CombatMotion.For(item, unit?.C?.Id), inHand: false);
            fighter.Crouched = _stance == "crouch";
            if (host != null && host.isActiveAndEnabled) { host.StartCoroutine(Begin()); _tick = host.StartCoroutine(Tick()); }
        }

        private static ItemDef ItemOf(BattleUnit u)
        {
            if (u?.C == null) return null;
            var (_, inst) = CombatRules.WeaponOf(u.C);
            return inst != null && Items.Has(inst.Def) ? Items.Def(inst.Def) : null;
        }

        private float Secs(float s) => Pace.Seconds(s, Theirs);
        private void Rate() => Fighter.SetRate(CombatMotion.Rate(Pace, Theirs));

        private static IEnumerator Wait(float seconds)
        {
            for (var t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }

        /// <summary>The fight begins: the stance's ready state, the weapon drawn halfway through it.</summary>
        private IEnumerator Begin()
        {
            Rate();
            Fighter.Play(_stance == "crouch" ? CombatMotion.Cover(Fighter.Arms) : _stance == "prone" ? "prone" : CombatMotion.Idle(Fighter.Arms));
            yield return Wait(0.2f);
            if (!_down && !_yielded) Fighter.Draw();
        }

        /// <summary>Each frame while the fight lasts: a weapon swapped is taken up; a walk made unwaited ends in the stance; a
        /// held shot that has lapsed and a weapon left raised after a shot come down.</summary>
        private IEnumerator Tick()
        {
            while (!_ended)
            {
                if (Body == null) yield break;
                if (!_down && !_yielded && Unit?.C != null)
                {
                    var item = ItemOf(Unit);
                    if (item?.Id != _heldItem)
                    {
                        _heldItem = item?.Id;
                        Fighter.Equip(CombatMotion.For(item, Unit.C.Id), inHand: true);
                        if (!Fighter.Moving) Fighter.Play(Stanced());
                    }
                    if (_walking && !_walk.Moving) WalkEnded();
                    if (_holding && Unit.Watch == null) { _holding = false; _quietFor = 99f; }
                    // the quiet that lowers a raised weapon counts only while the aim is held: from the moment it is reached
                    // (and from each round), never through the raise, the turn and the facing learnt before it. Counted from
                    // the aim's start, a first long-gun aim (the raise 0.94 s, the crossfade, the facing 0.2 s) was past the
                    // delay as it was reached and came down at once; the shot that followed fired on the lowering gun
                    // (CombatMotionPlayTests: "a shot played rifle_lower", 2026-11-17)
                    _quietFor = _aiming ? _quietFor + Time.deltaTime : 0f;
                    if (_aiming && !_holding && _quietFor > Mathf.Max(0.6f, Secs(1.1f))) Lower();
                }
                yield return null;
            }
        }

        private string Stanced() => _stance == "crouch" ? CombatMotion.Cover(Fighter.Arms) : _stance == "prone" ? "prone" : CombatMotion.Idle(Fighter.Arms);

        private void Lower()
        {
            _aiming = false;
            Fighter.ClearAim();
            if (_down || _yielded) return;
            if (Fighter.Arms == Arms.Rifle && _stance != "crouch" && _stance != "prone") Fighter.Play("rifle_lower");
            else Fighter.Play(Stanced(), 0.3f);
        }

        /// <summary>Turns to face a point (with <paramref name="state"/>, so that state's weapon points at it: Fighter.Facing),
        /// by stepping for a wide turn (the stance gives the feet to the foot plant), within the stance for a small one (its
        /// planted feet held).</summary>
        private IEnumerator Face(Vector3 at, string state = null)
        {
            if (Body == null) yield break;
            // (ruled 2026-12-03: the logic's facing for the action, exactly; with none given, the last one kept; only a body that has
            // none yet turns from its own place, counted)
            var logical = !double.IsNaN(_next) ? _next : LogicalFacing;
            _next = double.NaN;
            if (!double.IsNaN(logical)) { yield return TurnTo(logical); yield break; }
            var to = at - Body.position; to.y = 0f;
            if (to.sqrMagnitude < 0.01f) yield break;
            LooseTurns++;
            to = Quaternion.AngleAxis(-Fighter.Facing(state), Vector3.up) * to.normalized;
            yield return Turn(Quaternion.LookRotation(to, Vector3.up));
        }

        /// <summary>The body turned onto a logical facing (degrees, Unity's Euler y), ending exactly on it (no turn is too small: ruled
        /// 2026-12-03), and that facing kept as the body's.</summary>
        private IEnumerator TurnTo(double facing, bool own = false)
        {
            yield return Turn(Quaternion.Euler(0f, (float)facing, 0f), own);
            if (Body == null) yield break;
            if (_turnCut) yield break;   // (S4) cancelled by a chained move: the facing not reached, its turn not judged
            LogicalFacing = facing;
            Turned?.Invoke(this, facing, Body.eulerAngles.y);
        }

        /// <summary>A turn: stepping for a wide one (the stance gives the feet to the foot plant), within the stance for a small one (its
        /// planted feet held); ends exactly on the goal. <paramref name="own"/>: a turn for its own sake, not a blow's, a shot's or a
        /// throw's onto its target: only such a one waits for a slow way back (the next blow cuts in at once).</summary>
        private IEnumerator Turn(Quaternion goal, bool own = false)
        {
            var token = _turnCancels; _turnCut = false;
            // (S1, guard 4, ruled 2026-12-03 17:00Z and after) the view's one body-turn primitive waits, before it starts, while the body is bound
            // (an applied play, its end's shift) or a play waits in the funnel; never once under way (no deadlock). Under way the fighter knows
            // (TurnInProgress): a root-applying play asked meanwhile waits for its end (one writer of the body at a time)
            yield return Unbound("turn", () => _turnCancels != token, own);
            if (Body == null) yield break;
            if (_turnCancels != token) { _turnCut = true; yield break; }
            var angle = Quaternion.Angle(Body.rotation, goal);
            if (angle < 0.01f) { Body.rotation = goal; yield break; }
            var big = angle > 40f && _stance == "stand";
            Fighter.TurnInProgress = true;
            try
            {
                if (big) Fighter.Turning(true);
                var from = Body.rotation;
                var secs = Mathf.Max(0.12f, Secs(Mathf.Lerp(0.2f, 0.5f, angle / 180f)));
                for (var t = 0f; t < 1f; t += Time.deltaTime / secs)
                {
                    if (Body == null) yield break;
                    // (S4) a chained move cancelled this end turn: it stops where it is (the facing is the chain's last move's)
                    if (_turnCancels != token) { _turnCut = true; if (big) Fighter.Turning(false); yield break; }
                    var e = t * t * (3f - 2f * t);
                    Body.rotation = Quaternion.Slerp(from, goal, e);
                    yield return null;
                }
                if (Body != null) Body.rotation = goal;
                if (big) { Fighter.Turning(false); yield return Wait(Secs(0.12f)); }
            }
            finally { if (Fighter != null) Fighter.TurnInProgress = false; }
        }

        /// <summary>(relaunch 53, item 5, ruled (b)) A lead-in's own play hands the body to the walk as every other play does: from its clip's own
        /// cut the walk waits, as every other walk, until nothing binds the body (the applied root ended and handed over), then takes the full
        /// layer. Locomoting over the lead-in's own clip while it still applied let the layer go while bound (r52f: the prone rise at a hand-set
        /// 0.8 below its cut 0.95; the female cover_leave has the same shape).</summary>
        private IEnumerator LeadInHandOver(string state)
        {
            yield return Unbound("lead-in");
        }

        /// <summary>(S1, guards 4 and 5) Waits while the body is bound (Fighter.Bound: a root play before its cut or still applying, or held for its
        /// end's shift) or a play waits in the funnel, before a turn or a walk takes the body; at most the funnel's bound for each play there (a
        /// failure: logged, counted; one bound for them all cut a row of dodges in its second, as <see cref="FallAfterChain"/>'s did). Counted
        /// with the frames waited. With <paramref name="back"/> (a walk, a turn for its own sake) also while she is on a slow way back from her
        /// blow (Fighter.ComingBack), at most <see cref="BackWait"/>.</summary>
        private IEnumerator Unbound(string what, System.Func<bool> cancelled = null, bool back = false)
        {
            if (Fighter == null) yield break;
            var f0 = Time.frameCount; var t0 = Time.time; var why = back && Fighter.ComingBack ? "on her way back" : Fighter.BoundWhy;
            var since = t0; var begun = Fighter.Begun;
            while (Fighter.Bound || Fighter.Deferring || (back && Fighter.ComingBack && Time.time - t0 < BackWait))
            {
                if (Body == null || (cancelled != null && cancelled())) break;
                if (Fighter.Begun != begun) { begun = Fighter.Begun; since = Time.time; }
                if (Time.time - since > Fighter.DeferBound)
                {
                    UnboundAtBound++;
                    Debug.LogWarning($"Combat view: {Unit?.C?.Id}'s {what} waited {Time.time - t0:0.0} s for its body ({Fighter.BoundWhy}; at its start {why}) and goes on at the bound (S1)");
                    break;
                }
                yield return null;
            }
            var n = Time.frameCount - f0;
            if (what == "turn") { TurnWaits += n > 0 ? 1 : 0; TurnWaitFrames += n; } else { WalkWaits += n > 0 ? 1 : 0; WalkWaitFrames += n; }
            WaitMaxFrames = Mathf.Max(WaitMaxFrames, n);
            if (n > 0) Debug.Log($"Combat view: {Unit?.C?.Id}'s {what} waited {n} frame(s) ({(Time.time - t0) * 1000f:0} ms) for its body: {why} (S1)");
        }

        // ------------------------------------------------------------------------------------------- IUnitView

        /// <summary>A leg queued on the walk under way (F3): the body is already walking, so nothing starts again (no locomotion
        /// start, no break from cover); the stance is the walk's own (a change of stance is an action of its own, after it).</summary>
        public bool Queue(Vector3 goal, IReadOnlyList<Vector3> path, System.Action atJoint)
        {
            if (Body == null || !_walking) return false;
            if (!_walk.Queue(goal, path, atJoint)) return false;
            _moves++;
            return true;
        }

        public IEnumerator OnMove(Vector3 goal, IReadOnlyList<Vector3> path, bool wait = true)
        {
            if (Body == null) yield break;
            _moves++;
            Rate();
            _aiming = false; Fighter.ClearAim();
            _next = double.NaN; LogicalFacing = double.NaN;
            // (S4, ruled 2026-12-03 16:25Z) a move asked while the last walk's end turn is pending or under way cancels it and walks on (the
            // facing is the chain's last move's; waited for, chained moves paused 2-6 frames, u50b3): the turn stops at its next frame, unwritten
            if (EndTurnPending)
            {
                _turnCancels++; EndTurnsCancelled++;
                Debug.Log($"Combat view: {Unit?.C?.Id}'s end turn {(_endTurn ? "under way" : "pending")} cancelled by a chained move at f{Time.frameCount}, the body at {(Body != null ? Body.eulerAngles.y : float.NaN):0.000} deg (S4)");
                if (!_endTurn) { _walking = false; _walkFacing = double.NaN; }   // (pending: its end turn never starts)
            }
            // (S1, guard 5, ruled 2026-12-03 17:1xZ) the walk takes the body only once nothing binds it (an applied play ended and its end shifted,
            // no play deferred): here, before the lead-in and the locomotion take the full layer
            _bodyWait = true;
            try { yield return Unbound("walk", back: true); }
            finally { _bodyWait = false; }
            if (_down || _yielded) { _leadingIn = false; yield return _walk.OnMove(goal, path, wait); yield break; }
            _leadingIn = true;
            // (a walk begun without waiting is under way from here: its lead-in included, until its walk has started)
            _leadIn = !wait; _leadInEnd = Time.time;
            _stance = Unit?.C?.Stance ?? _stance;
            var crouched = _stance == "crouch" || _stance == "prone";
            // out of cover at a run: the captured break from the crouch, cut at its first stride (crossfading into the walk)
            if (!crouched && Fighter.Current != null && Fighter.Current.StartsWith("cover_hold") && path != null && path.Count > 1)
            {
                _leadInEnd = Time.time + FaceBound + CoverLeaveBound + Fighter.DeferBound;
                yield return Face(path[1]);
                Fighter.Crouched = false;
                Fighter.Play("cover_leave");
                yield return Fighter.Until("cover_leave", CombatMotion.State("cover_leave").Cut, CoverLeaveBound);
                yield return LeadInHandOver("cover_leave");
            }
            else if (_stance == "prone")
            {
                // (no crawl is captured: up to a crouch, a crouched walk, down again at the end)
                _leadInEnd = Time.time + ProneRiseBound + Fighter.DeferBound;
                Fighter.Play("rise_crouch");
                yield return Fighter.Until("rise_crouch", CombatMotion.State("rise_crouch").Cut, ProneRiseBound);
                yield return LeadInHandOver("rise_crouch");
            }
            Fighter.Locomote(true, crouched);
            _leadingIn = false;
            // (crouched: at the captured sneak's own pace for this body, so its feet keep to the ground)
            _walk.Speed = crouched ? (float)SecondFace.Core.World.Stealth.SneakSpeed : (float?)null;
            _walking = !wait;
            yield return _walk.OnMove(goal, path, wait);
            _leadIn = false;
            if (wait)
            {
                _walking = false;
                Fighter.Locomote(false, _stance == "crouch");
                if (_stance == "prone") Fighter.Play("prone");
                _endTurn = !double.IsNaN(_walkFacing);
                yield return EndTurn();
            }
        }

        public IEnumerator OnAim(Vector3 at)
        {
            if (Body == null || _down) yield break;
            Rate();
            if (_yielded) yield break;
            yield return Stood();
            var target = at + Vector3.up * 1.15f;
            var aimState = CombatMotion.Aim(Fighter.Arms);
            var learnt = Fighter.KnowsFacing(aimState);
            yield return Face(at, aimState);
            Fighter.AimAt(target);
            _quietFor = 0f;
            var aim = CombatMotion.Aim(Fighter.Arms);
            if (aim == null) { if (!Fighter.Is(Stanced())) Fighter.Play(Stanced()); yield break; }
            if (!Fighter.InHand) Fighter.Draw();
            if (Fighter.Is("rifle_aim") || Fighter.Is("rifle_fire") || Fighter.Is("rifle_burst") || Fighter.Is("pistol_aim")) { _aiming = true; yield break; }
            if (Fighter.Arms == Arms.Rifle && _stance == "stand")
            {
                // to the shoulder: the captured raise's second half, quicker, into the hold
                // (the knee, ruled 2026-12-03 19:40Z: a raise already under way, the hold's, is waited on, never played again: replayed, its
                // pivot ran twice on feet already part-pivoted and bent the aim's straighter knee 14-21°, r47d)
                if (!Fighter.Is("rifle_raise")) Fighter.Play("rifle_raise");
                yield return Fighter.Until("rifle_raise", CombatMotion.State("rifle_raise").Cut, 1.6f);
                if (!Fighter.Is("rifle_aim")) Fighter.Play("rifle_aim", 0.12f);
                yield return Fighter.Started();   // (Q2) timed from the play's real start
                // (the first time this stance is held, the gun's line against the chest is learnt: turned onto the target by it)
                if (!learnt)
                {
                    var w = 0f;
                    while (!Fighter.KnowsFacing("rifle_aim") && w < 0.6f) { w += Time.deltaTime; yield return null; }
                    if (Mathf.Abs(Fighter.Facing("rifle_aim")) > 5f) yield return Face(at, "rifle_aim");
                }
            }
            else
            {
                // (from a crouch the aim rises out of it as a crossfade: stepping out of cover to fire)
                Fighter.Play(aim, _stance == "crouch" ? 0.35f : null);
                yield return Fighter.Started();   // (Q2) timed from the play's real start
                yield return Wait(Mathf.Max(0.12f, Secs(_stance == "crouch" ? 0.35f : 0.25f)));
            }
            _aiming = true;
        }

        public IEnumerator OnFire(Vector3 at, bool hit, int round, int rounds = 1)
        {
            if (Body == null || _down || _yielded) yield break;
            Rate();
            if (!_aiming) yield return OnAim(at - Vector3.up * 1.1f);
            Fighter.AimAt(at);
            _quietFor = 0f;
            if (Fighter.Arms == Arms.Rifle && Fighter.InHand)
            {
                // every round on the hold itself (rifle_aim: CMU 80_03), its recoil at run time (Fighter.Recoil): the authored
                // shot takes (rifle_fire/burst_cmu) are CMU 79's, a stance 9 cm wider, and every shot crossfaded the feet
                // between the two actors' stances and back (F4 in the shots, 2026-11-17)
                if (!Fighter.Is("rifle_aim")) { Fighter.Play("rifle_aim", 0.12f); yield return Fighter.Started(); yield return Wait(Mathf.Max(0.1f, Secs(0.2f))); }
                // (a burst's rounds 0.1 s apart, as the authored burst's frames 7, 10 and 13 at 30 fps; the kick climbs a
                // little a round)
                if (round > 0) yield return Wait(Mathf.Max(0.05f, Secs(0.1f)));
                Fighter.Recoil(2.6f + 0.6f * Mathf.Min(round, 4));
                Shot(at, 1f);
                yield return Wait(Mathf.Max(0.03f, Secs(0.05f)));
                _fx.FlashOff();
            }
            else if (Fighter.Arms == Arms.Pistol && Fighter.InHand)
            {
                if (!Fighter.Is("pistol_aim")) { Fighter.Play("pistol_aim"); yield return Fighter.Started(); yield return Wait(Secs(0.25f)); }
                if (round > 0) yield return Wait(Mathf.Max(0.08f, Secs(0.18f)));
                Fighter.Kick(1f);
                Shot(at, 0.6f);
                yield return Wait(Mathf.Max(0.03f, Secs(0.05f)));
                _fx.FlashOff();
            }
            else
            {
                // (no gun in hand: the placeholder's tracer from the chest)
                yield return _walk.OnFire(at, hit, round, rounds);
                yield break;
            }
            yield return Wait(Secs(round + 1 < rounds ? 0.02f : 0.18f));
            // (the quiet before the weapon comes down counts from the round, not from the start of its beat)
            _quietFor = 0f;
        }

        /// <summary>A round leaves the muzzle: its flash, a spent case, the kick, the tracer to where it went.</summary>
        private void Shot(Vector3 at, float kick)
        {
            var w = Fighter.Weapon; var d = Fighter.WeaponData;
            Vector3 muzzle;
            if (w != null && d != null && d.HasMuzzle) muzzle = w.position + w.rotation * d.Muzzle;
            else muzzle = Body.position + Vector3.up * 1.35f + Body.forward * 0.4f;
            _fx.Flash(muzzle);
            if (w != null) _fx.Shell(w.position + w.up * 0.06f, w.right);
            // (a long gun's kick is its recoil, given with the round: Fighter.Recoil)
            _host.StartCoroutine(_fx.Tracer(muzzle, at, Mathf.Max(0.04f, Secs(0.07f)), 0f));
        }

        public IEnumerator OnStrike(Vector3 at, bool hit, AppliedPlay play = null)
        {
            if (Body == null || _down || _yielded) { Unplay(play, "down or yielded"); yield break; }
            Rate();
            yield return Stood();
            yield return Face(at);
            Fighter.AimAt(at + Vector3.up * 1.2f);
            if (!Fighter.InHand && Fighter.Held.Shown) Fighter.Draw();
            // (A1) the battle's blow; a view apart from a fight chooses its own
            var state = play != null ? play.State : Ordered ? null : CombatMotion.Strike(Fighter.Arms, Fighter.Female, _blows++);
            if (state == null || !Fighter.Play(state, null, restart: true, ordered: play)) { Unplay(play, "the fighter could not play it"); yield return Wait(Secs(0.2f)); yield break; }
            Asked(play);
            var impact = Fighter.Set != null ? Fighter.Set.Beat(state, Fighter.Female, "impact") : -1f;
            if (impact < 0f) impact = 0.45f;
            yield return Fighter.Until(state, impact, 2.5f);
            // (the blow lands here: the fight plays the hit on its target; the strike follows through and goes back to the
            // guard by itself)
        }

        public void OnHit(Vector3 from, string zone, string kind, AppliedPlay play = null)
        {
            if (Body == null || _down) { Unplay(play, "down"); return; }
            Fighter.Hit(from, zone, kind);
            // (A1, Q3) an answer the battle ordered plays whatever the view's own state (the logic's guards decided); without one a fight's
            // view plays none, and a view apart from a fight chooses as before
            if (play == null && (Ordered || kind != "crit" || _yielded || _stance != "stand")) return;
            AfterTurn(() =>
            {
                if (Body == null || (play != null ? _fell : _down)) { Unplay(play, "down"); return; }   // (F1) ordered before the fall: it plays
                if (play == null && (_yielded || _stance != "stand")) return;
                var state = play != null ? play.State : CombatMotion.Heavy(Fighter.Held.Arms, Vector3.Dot(Body.forward, from - Body.position) < -0.3f, zone);
                Rate();
                if (!Fighter.Play(state, null, restart: true, ordered: play)) { Unplay(play, "the fighter could not play it"); return; }
                Asked(play);
                _aiming = false;
            }, play);
        }

        public void OnMiss(Vector3 from, bool melee, AppliedPlay play = null)
        {
            if (Body == null || _down || _yielded) { Unplay(play, "down or yielded"); return; }
            if (!melee) { Fighter.Hit(from, "torso", "miss"); Unplay(play, "not a blow"); return; }
            if (play == null && (Ordered || _stance != "stand")) return;
            AfterTurn(() =>
            {
                if (Body == null || (play != null ? _fell : _down) || _yielded) { Unplay(play, "down or yielded"); return; }   // (F1) ordered before the fall: it plays
                if (play == null && _stance != "stand") return;
                var state = play != null ? play.State : CombatMotion.Miss(Fighter.Arms, Fighter.Female, Vector3.Dot(Body.right, from - Body.position) < 0f, _misses++);
                Rate();
                if (!Fighter.Play(state, null, restart: true, ordered: play)) { Unplay(play, "the fighter could not play it"); return; }
                Asked(play);
            }, play);
        }

        /// <summary>(A1) An ordered play asked of the fighter: one that moves the body waits for the carve to take it as it begins
        /// (<see cref="TakeOrdered"/>); one that never begins within <see cref="BeginBound"/> is put on its end (Q3).</summary>
        private void Asked(AppliedPlay p)
        {
            if (p == null || !p.Shifts) return;
            _asked.Add(p);
            if (_host != null && _host.isActiveAndEnabled) _host.StartCoroutine(Begins(p));
        }

        private IEnumerator Begins(AppliedPlay p)
        {
            for (var w = 0f; _asked.Contains(p) && w < BeginBound; w += Time.deltaTime)
            {
                // (no fight to take it, a view apart from one: begun is enough, the body anchored on itself)
                if (Fighter != null && Fighter.Applying == p.State && !Ordered) { _asked.Remove(p); yield break; }
                yield return null;
            }
            if (_asked.Remove(p)) Unplay(p, $"never began within {BeginBound:0} s (playing {Fighter?.Current})");
        }

        /// <summary>The fighter will not play it after all (<see cref="Fighter.Dropped"/>): nobody waits for it any more. A release puts the body
        /// on the play's end; a walk is the body's way to a newer place, and a get-up sets it where it lies.</summary>
        private void NotPlayed(AppliedPlay p, string by)
        {
            if (_asked.Remove(p)) Unplay(p, $"dropped by {by}", put: by == "the release");
        }

        /// <summary>(A1) The ordered play that has just begun on the fighter (from the carve's AppliedStarted): the very one the fighter was given
        /// (two dodges to one side are the same state; by the state alone the older of them was taken for the newer); any asked before it that
        /// never began are counted unplayed (their end is this one's start, where it anchors). Null: unordered.</summary>
        internal AppliedPlay TakeOrdered(string state)
        {
            var given = Fighter?.Ordered;
            for (var i = 0; i < _asked.Count; i++)
            {
                if (given != null ? _asked[i] != given : _asked[i].State != state) continue;
                var p = _asked[i];
                for (var j = 0; j < i; j++) Unplay(_asked[j], $"never began (followed by {state} #{p.Index})", put: false);
                _asked.RemoveRange(0, i + 1);
                return p;
            }
            return null;
        }

        /// <summary>(A1, Q3 ruled 2026-12-03 20:45Z) An ordered play the view cannot play (or that never began): the body put on its end at
        /// once, counted and logged; not while the body walks (a move asked since is the body's way to the battle's newer place).</summary>
        private void Unplay(AppliedPlay p, string why, bool put = true)
        {
            if (p == null || !p.Shifts) return;
            Unplayed++;
            SecondFace.Game.Play.Combat.Done(p);
            var at = put && Body != null && !Moving;
            Debug.Log($"Combat PLAY unplayed: {Unit?.C?.Id} {p}: {why}{(at ? ": the body put on its end" : put ? ": the body walks on (not put)" : "")}");
            if (!at) return;
            _walk.Place(SecondFace.Game.World.WorldOrigin.ToUnity(p.X, Body.position.y, p.Z), double.IsNaN(p.Facing) ? Body.rotation : Quaternion.Euler(0f, (float)p.Facing, 0f));
            if (!double.IsNaN(p.Facing)) LogicalFacing = p.Facing;
        }

        public void OnFall(Vector3 from)
        {
            if (Body == null || _down) return;
            _down = true; _aiming = false; _holding = false;
            _next = _walkFacing = double.NaN; LogicalFacing = double.NaN;
            // (F1, ruled relaunch 54) a fall (a death or a knockdown) never cuts the body's own ordered plays: it waits for them to end, as a
            // walk waits Unbound, on the body (the fight's host may stop first), bounded at the funnel's bound (a failure: an error, counted)
            if (!Chained) { Fall(from); return; }
            if (!Fighter.isActiveAndEnabled)
            {
                FallsAtBound++;
                Debug.LogError($"Combat view: {Unit?.C?.Id}'s fall cannot wait for its own ordered plays (its fighter is off): falls now over {ChainWhy} (F1)");
                Fall(from); return;
            }
            _falling = true;
            Fighter.StartCoroutine(FallAfterChain(from));
        }

        /// <summary>The body still has one of the battle's plays before it, not begun: what befell it last has not been seen.</summary>
        public bool Owes => Fighter != null && Body != null && !_fell && (Fighter.OwesOrdered || _afterTurnOrdered > 0);

        /// <summary>(F1) The body's own ordered plays still to end: a root play before its cut, applying or held for its shift (Fighter.Bound),
        /// one waiting in the funnel, one asked and not yet begun, one waiting on the walk's end turn.</summary>
        private bool Chained => Fighter != null && (Fighter.Bound || Fighter.Deferring || _asked.Count > 0 || _afterTurnOrdered > 0);
        private string ChainWhy
        {
            get
            {
                if (Fighter == null) return "no fighter";
                var asked = "";
                foreach (var p in _asked) asked += (asked.Length > 0 ? ", " : "") + $"{p.State} #{p.Index}";
                return $"{Fighter.BoundWhy}{(Fighter.Deferring && !Fighter.Bound ? "" : Fighter.Deferring ? ", a play deferred" : "")}; asked {_asked.Count}{(asked.Length > 0 ? $" ({asked})" : "")}; after the end turn {_afterTurnOrdered}";
            }
        }

        /// <summary>(F1) The fall, once the body's own ordered plays have ended (at most <see cref="Fighter.DeferBound"/> for each of them, as the
        /// funnel gives them: past it the body falls anyway, logged as an error and counted; one bound for them all cut a row of three dodges,
        /// 2.3 s each, in its second). Each wait counted and logged with what held it.</summary>
        private IEnumerator FallAfterChain(Vector3 from)
        {
            var f0 = Time.frameCount; var t0 = Time.time; var why = ChainWhy; var atBound = false;
            var since = t0; var begun = Fighter.Begun;
            while (Body != null && Chained)
            {
                if (Fighter.Begun != begun) { begun = Fighter.Begun; since = Time.time; }
                if (Time.time - since > Fighter.DeferBound) { atBound = true; break; }
                yield return null;
            }
            var n = Time.frameCount - f0;
            FallWaits++; FallWaitFrames += n; FallWaitMax = Mathf.Max(FallWaitMax, n);
            if (atBound)
            {
                FallsAtBound++;
                Debug.LogError($"Combat view: {Unit?.C?.Id}'s fall waited {Time.time - t0:0.0} s for its own ordered plays ({ChainWhy}; at its start {why}) and falls at the bound (F1)");
            }
            else Debug.Log($"Combat view: {Unit?.C?.Id}'s fall waited {n} frame(s) ({(Time.time - t0) * 1000f:0} ms) for its own ordered plays: {why} (F1)");
            _falling = false;
            if (Body != null) Fall(from);
        }

        /// <summary>The body goes down: the weapon dropped, the fight's motion let go, the ragdoll; or, whoever gets up again, onto their hands and flat.</summary>
        private void Fall(Vector3 from)
        {
            _fell = true;
            Fighter.Drop();
            if (GetsUp && Fighter.isActiveAndEnabled && Fighter.Animator is { } anim && Fighter.GoDown("go_down"))
            {
                _lying = anim.GetComponent<Ragdoll>(); if (_lying == null) _lying = anim.gameObject.AddComponent<Ragdoll>();
                _lying.Lie();
                Fighter.StartCoroutine(LieDown());
                return;
            }
            Fighter.Release(0.05f);
            _walk.OnFall(from);
        }

        // ---- down and up again by captured motion (V85, V212; docs/qa/picks/getup11.txt)

        /// <summary>The ragdoll that holds this body's place on the ground without having it (null: it did not go down so).</summary>
        private Ragdoll _lying;
        private Quaternion _level = Quaternion.identity, _slope = Quaternion.identity;
        /// <summary>From where they stood, a lying body reaches this far ahead and behind (m), less what the walkable ground keeps from every wall.</summary>
        private const float LieAhead = 0.8f, LieBehind = 0.4f;
        /// <summary>The turn to where there is room (s), and one take's lying pose into the next one's (s).</summary>
        private const float LieTurn = 0.4f, LieEase = 0.5f;
        private const float MostSlope = 25f;
        private static readonly float[] LieWays = { 0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f };

        private IEnumerator LieDown()
        {
            var model = Fighter.transform; _level = model != Body ? model.localRotation : Quaternion.identity; _slope = Quaternion.identity;
            var was = Body.eulerAngles.y;
            // (their own place in the walkable ground is given back in the frames after a fall)
            var on = default(NavMeshHit); var mesh = false;
            for (var t = 0f; t < 0.2f && !mesh; t += Time.deltaTime)
            {
                yield return null; if (Body == null) yield break;
                mesh = NavMesh.SamplePosition(Body.position, out on, 0.5f, NavMesh.AllAreas) && new Vector2(on.position.x - Body.position.x, on.position.z - Body.position.z).magnitude < 0.05f;
            }
            var to = mesh ? Roomiest(on.position, was) : was;
            for (var t = 0f; t < 1f; )
            {
                t = Mathf.Min(1f, t + Time.deltaTime / LieTurn);
                TurnDown(Mathf.LerpAngle(was, to, t * t * (3f - 2f * t)));
                yield return null; if (Body == null || !_down) yield break;
            }
            // (as steep as the ground they lie on)
            _slope = SlopeUnder();
            var at = Body.position;
            for (var t = 0f; t < 6f && Body != null && Fighter.Current == "go_down"; t += Time.deltaTime)
            {
                Tilt(Mathf.InverseLerp(0.3f, 0.75f, Fighter.Progress("go_down")));
                // (the way their take carries them goes along the ground)
                Body.position += Vector3.up * Along(Body.position - at); at = Body.position;
                yield return null;
            }
            if (Body != null && _down && !_rising) Tilt(1f);
        }

        /// <summary>The body turned as it goes down, and the way its take carries it with it.</summary>
        private void TurnDown(float yaw)
        {
            Body.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (Fighter.Applying == "go_down") Fighter.Anchor(Fighter.AnchorAt, yaw);
        }

        /// <summary>The way a body lies with room for its head and its legs: its own, or turned as little as gives it that; where there is none, the one with the most.</summary>
        private static float Roomiest(Vector3 at, float yaw)
        {
            var best = yaw; var most = -1f;
            foreach (var turn in LieWays)
            {
                var way = Quaternion.Euler(0f, yaw + turn, 0f) * Vector3.forward;
                var room = Room(at, way, LieAhead) + Room(at, -way, LieBehind);
                if (room > most + 0.05f) { most = room; best = yaw + turn; }
                if (most > LieAhead + LieBehind - 0.01f) break;
            }
            return best;
        }
        private static float Room(Vector3 at, Vector3 way, float far) => NavMesh.Raycast(at, at + way * far, out var hit, NavMesh.AllAreas) ? Mathf.Min(hit.distance, far) : far;

        /// <summary>From level to the ground's slope under a body that lies here (the ground at its head and its feet, and either side of it).</summary>
        private Quaternion SlopeUnder()
        {
            var at = Body.position; var ahead = Body.forward; var right = Body.right;
            float H(Vector3 d) => Fighter.GroundAt(at + d, at.y);
            var up = Vector3.up - ahead * ((H(ahead * 0.95f) - H(-ahead * 0.6f)) / 1.55f) - right * ((H(right * 0.25f) - H(-right * 0.25f)) / 0.5f);
            var all = Quaternion.FromToRotation(Vector3.up, up.normalized); var steep = Quaternion.Angle(Quaternion.identity, all);
            return steep > MostSlope ? Quaternion.Slerp(Quaternion.identity, all, MostSlope / steep) : all;
        }

        /// <summary>How much higher the slope they lie on is, that way on.</summary>
        private float Along(Vector3 way) { var up = _slope * Vector3.up; return -(up.x * way.x + up.z * way.z) / Mathf.Max(0.5f, up.y); }

        private void Tilt(float share)
        {
            var model = Fighter.transform; if (model == Body) return;
            model.rotation = Quaternion.Slerp(Quaternion.identity, _slope, share) * Body.rotation * _level;
        }

        /// <summary>Up from the captured lying: the same people's way up from it set on the lying body (turned and moved so that hips and head are where they lie, the one pose
        /// eased into the other), then out of the crouch it ends in and onto their feet. What was dropped is taken up from there.</summary>
        private IEnumerator GetUp()
        {
            // (one who went down with the fight's last blow lies before they rise)
            if (Fighter.Current == "go_down") yield return Fighter.Until("go_down", CombatMotion.State("go_down").Cut, 6f);
            var anim = Fighter.Animator;
            var hips = anim != null ? anim.GetBoneTransform(HumanBodyBones.Hips) : null; var head = anim != null ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
            if (Body != null && hips != null && head != null)
            {
                var stood = Body.position; var lyingHips = hips.position; var lyingDir = head.position - hips.position; lyingDir.y = 0f;
                _lying.Ease(LieEase);
                Rate();
                Fighter.Crouched = true;
                Fighter.PlayNow("rise_crouch");
                var nowDir = head.position - hips.position; nowDir.y = 0f;
                if (lyingDir.sqrMagnitude > 1e-4f && nowDir.sqrMagnitude > 1e-4f) Body.RotateAround(hips.position, Vector3.up, Vector3.SignedAngle(nowDir, lyingDir, Vector3.up));
                Tilt(1f);
                var shift = lyingHips - hips.position; shift.y = 0f;
                shift.y = Along(Body.position + shift - stood);
                Body.position += shift;
                anim.Update(0f);
                var cut = CombatMotion.State("rise_crouch").Cut;
                for (var t = 0f; t < 8f && Body != null; t += Time.deltaTime)
                {
                    var p = Fighter.Progress("rise_crouch");
                    if (p >= cut || t > 0.5f && p < 0f) break;
                    Tilt(1f - Mathf.InverseLerp(0.3f, 0.6f, p));
                    yield return null;
                }
                if (Body == null) yield break;
                Tilt(0f);
                Fighter.PickUp(inHand: !_ended);
                yield return Wait(Secs(0.35f));   // (into the crouch's own hold: the feet step into it)
                if (Body == null) yield break;
                var up = _ended || !Fighter.InHand ? "cover_rise" : CombatMotion.StandUp(Fighter.Arms);
                Fighter.Crouched = false;
                Fighter.Play(up);
                yield return Fighter.Until(up, CombatMotion.State(up).Cut, 4f);
                if (Body == null) yield break;
            }
            _lying.Up(); _lying = null;
        }

        public void OnRise()
        {
            if (Body == null || !_down || _rising || Fighter == null || !Fighter.isActiveAndEnabled) return;
            // (on the body, as the hand-back: a get-up waits up to 14 s and then takes the weapon up; on the fight's host it
            // would do so on a body destroyed meanwhile)
            Fighter.StartCoroutine(Rise());
        }

        /// <summary>Back up from the ground: the ragdoll hands the body back, the captured get-up for the side it lies on is
        /// set on the lying pose (turned and moved so its lying body is where the ragdoll's is), and played.</summary>
        private IEnumerator Rise()
        {
            _rising = true;
            // (F1, ruled relaunch 54) a fall still waiting for the body's own ordered plays goes first: the rise waits for it, within the fall's
            // own bound (and a frame's margin past it, so a fall at its bound still comes first)
            for (var w = 0f; _falling && w < Fighter.DeferBound + 0.5f; w += Time.deltaTime) yield return null;
            if (_lying != null)
            {
                yield return GetUp();
                _down = false; _fell = false;
                if (!_ended) Fighter.Play(Stanced());
                var own = Body != null ? Body.GetComponent<NavMeshAgent>() : null;
                if (own != null && !SecondFace.Game.Play.Combat.Holds(own)) { own.enabled = true; if (NavMesh.SamplePosition(Body.position, out var here, 1f, NavMesh.AllAreas)) own.Warp(here.position); }
                _rising = false;
                yield break;
            }
            var anim = Fighter.Animator;
            var rag = anim != null ? anim.GetComponent<Ragdoll>() : null;
            var hips = anim != null ? anim.GetBoneTransform(HumanBodyBones.Hips) : null;
            var head = anim != null ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
            if (rag == null || !rag.Fallen || hips == null || head == null)
            {
                _down = false; _fell = false; _rising = false;
                Fighter.PickUp(inHand: !_ended);
                yield break;
            }
            var state = CombatMotion.Rise(Fighter.FrontUp(), (Unit?.C?.Stance ?? "stand") == "crouch" && !_ended);
            var lyingHips = hips.position;
            var lyingDir = head.position - hips.position; lyingDir.y = 0f;
            rag.StandUp();
            Rate();
            Fighter.PlayNow(state);
            // the get-up's own lying body over the ragdoll's: turned about the up axis, then moved
            var nowDir = head.position - hips.position; nowDir.y = 0f;
            if (lyingDir.sqrMagnitude > 1e-4f && nowDir.sqrMagnitude > 1e-4f)
            {
                var turn = Vector3.SignedAngle(nowDir, lyingDir, Vector3.up);
                Body.RotateAround(hips.position, Vector3.up, turn);
            }
            var shift = lyingHips - hips.position; shift.y = 0f;
            Body.position += shift;
            anim.Update(0f);
            yield return Fighter.Until(state, CombatMotion.State(state).Cut, 14f);
            _down = false; _fell = false;
            Fighter.PickUp(inHand: !_ended);
            if (!_ended) Fighter.Play(Stanced());
            var agent = Body != null ? Body.GetComponent<NavMeshAgent>() : null;
            // (not while a fight holds it off where it stands: the fight gives it back at the turn or the end)
            if (agent != null && !agent.enabled && !SecondFace.Game.Play.Combat.Holds(agent)) { agent.enabled = true; if (agent.isOnNavMesh) agent.Warp(Body.position); }
            _rising = false;
        }

        public void OnStance(string stance, AppliedPlay play = null)
        {
            if (Body == null || _down || _yielded || stance == null) { Unplay(play, "down or yielded"); return; }
            AfterTurn(() => Stance(stance, play), play);
        }

        private void Stance(string stance, AppliedPlay play = null)
        {
            if (Body == null || _down || _yielded) { Unplay(play, "down or yielded"); return; }
            Rate();
            var was = _stance;
            _stance = stance;
            Fighter.Crouched = stance == "crouch";
            _aiming = false;
            // (A1) the battle's clip for the change (Core Battle.StanceClip); none: the view's own (up from a crouch, no root)
            if (play != null)
            {
                if (!Fighter.Play(play.State, ordered: play)) Unplay(play, "the fighter could not play it");
                else Asked(play);
                return;
            }
            if (stance == "crouch")
            {
                if (was == "prone") Fighter.Play("rise_crouch");
                else Fighter.Play("cover_down");
            }
            else if (stance == "prone") Fighter.Play("prone");
            else
            {
                if (was == "prone") Fighter.Play("rise_front");
                else if (was == "crouch" && _host != null && _host.isActiveAndEnabled) _host.StartCoroutine(RiseUnlessMoving(_moves));
                else Fighter.Play(CombatMotion.Idle(Fighter.Arms), 0.45f);
            }
        }

        /// <summary>Up out of a crouch: a moment's wait, so a walk that follows at once breaks from the crouch at a run (the
        /// captured break, OnMove); otherwise up into the stance.</summary>
        private IEnumerator RiseUnlessMoving(int moves)
        {
            yield return Wait(Mathf.Max(0.15f, Secs(0.3f)));
            if (_moves != moves || _down || _yielded || _stance != "stand") yield break;
            // (combat set v4.4: up from the crouched hold through the hold's own actor's rise on the hold's feet, then the
            // standing state; from anywhere else, as before)
            var from = Fighter.Current;
            if (from != null && from.StartsWith("cover_hold")) Fighter.Play(CombatMotion.StandUp(Fighter.Arms), 0.2f);
            else Fighter.Play(CombatMotion.Idle(Fighter.Arms), 0.45f);
        }

        public IEnumerator OnThrow(IReadOnlyList<Vector3> arc, string item = null, AppliedPlay play = null)
        {
            if (arc == null || arc.Count < 2 || Body == null || _down || _yielded) { Unplay(play, "no arc, down or yielded"); yield break; }
            yield return Stood();
            Rate();
            yield return Face(arc[arc.Count - 1]);
            var def = item != null && Items.Has(item) ? Items.Def(item) : ItemOf(Unit);
            var thrown = CombatMotion.Thrown(def);
            var inHand = Fighter.InHand;
            var state = play?.State ?? CombatMotion.Throw(Fighter.Held.Arms, Fighter.Female);   // (before the hand is given the thing thrown)
            Fighter.BeginThrow(thrown);
            if (!Fighter.Play(state, null, restart: true, ordered: play)) Unplay(play, "the fighter could not play it");
            else Asked(play);
            var release = Fighter.Set != null ? Fighter.Set.Beat(state, Fighter.Female, "release") : -1f;
            if (release < 0f) release = 0.35f;
            // (combat set v4.5: a throw from a still stance resolves at its release, CombatMotion.ResolveAt: 2.4 s into the
            // men's, 1.9 s into the women's; the wait reaches it at any pace, and the recovery plays on after)
            var st = CombatMotion.State(state);
            var toRelease = Fighter.Set != null && st != null ? Mathf.Max(0f, release - st.From) * Fighter.Set.Length(state, Fighter.Female) / Mathf.Max(0.1f, st.Speed) : 1f;
            yield return Fighter.Until(state, release, Mathf.Max(2.5f, Secs(toRelease) + 1f));
            var t = Fighter.Release();
            var flight = Mathf.Max(0.15f, Secs(0.65f));
            if (t != null) yield return Fly(t, arc, flight);
            else yield return _fx.Arc(arc, flight);
            Fighter.EndThrow(inHand && Fighter.Held.Arms != Arms.Thrown);
        }

        /// <summary>The thrown thing along its arc from the hand, tumbling, gone where it lands.</summary>
        private static IEnumerator Fly(Transform t, IReadOnlyList<Vector3> arc, float seconds)
        {
            var start = t.position;
            var spin = Random.onUnitSphere;
            for (var e = 0f; e < seconds && t != null; e += Time.deltaTime)
            {
                var u = e / seconds * (arc.Count - 1);
                var i = Mathf.Min(arc.Count - 2, (int)u);
                var p = Vector3.Lerp(arc[i], arc[i + 1], u - i);
                // (from the hand itself, blending onto the arc in its first tenth)
                t.position = Vector3.Lerp(start + (p - arc[0]), p, Mathf.Clamp01(e / (seconds * 0.1f)));
                t.Rotate(spin, 720f * Time.deltaTime, Space.World);
                yield return null;
            }
            if (t != null) Object.Destroy(t.gameObject);
        }

        public IEnumerator OnReload(AppliedPlay play = null)
        {
            if (Body == null || _down || _yielded) { Unplay(play, "down or yielded"); yield break; }
            yield return Stood();
            Rate();
            _aiming = false; Fighter.ClearAim();
            var state = play?.State ?? CombatMotion.Reload(Fighter.Arms);
            if (state == null || !Fighter.InHand) { Unplay(play, "no weapon in hand"); yield return Wait(Secs(0.3f)); yield break; }
            // (a raised long gun comes down through its lower first: v4.1's routing)
            if (Raised()) { Fighter.Play("rifle_lower", null, restart: true); yield return Fighter.Until("rifle_lower", CombatMotion.State("rifle_lower").Cut, 3f); }
            if (!Fighter.Play(state, null, restart: true, ordered: play)) Unplay(play, "the fighter could not play it");
            else Asked(play);
            yield return Fighter.Until(state, CombatMotion.State(state).Cut, 4f);
        }

        public void OnHold(string mode)
        {
            if (Body == null || _down || _yielded) return;
            AfterTurn(() => Hold(mode));
        }

        private void Hold(string mode)
        {
            if (Body == null || _down || _yielded) return;
            _holding = mode != null && mode != "guard";
            if (!_holding) { Fighter.Play(Stanced()); return; }
            var aim = CombatMotion.Aim(Fighter.Arms);
            if (aim == null) return;
            if (!Fighter.InHand) Fighter.Draw();
            Fighter.AimAt(Body.position + Body.forward * 8f + Vector3.up * 1.2f);
            // (a standing long gun reaches its aim only through the raise: the take's actor pivots his feet into it, v4.1)
            if (Fighter.Arms == Arms.Rifle && _stance == "stand" && !Fighter.Is("rifle_aim") && !Fighter.Is("rifle_raise")) Fighter.Play("rifle_raise");
            else if (!Fighter.Is(aim)) Fighter.Play(aim, 0.3f);
            _aiming = true; _quietFor = 0f;
        }

        /// <summary>A long gun up at the shoulder (or on its way up), standing: it leaves the aim only through the lower.</summary>
        private bool Raised() => Fighter.Arms == Arms.Rifle && _stance == "stand" && (Fighter.Is("rifle_aim") || Fighter.Is("rifle_raise"));

        public void OnYield()
        {
            if (Body == null || _down || _yielded) return;
            _yielded = true; _aiming = false; _holding = false;
            Fighter.ClearAim();
            Rate();
            // (hands up on the class's own stance, the class held as they go up; a raised long gun through its lower first)
            // (asked over a slip, the play waits for the slip's cut (Q2): the state it is asked in is the one it leaves)
            var enter = CombatMotion.Yield(Fighter.Arms, Fighter.Female, Fighter.Current);
            if (Raised()) { Fighter.StartCoroutine(YieldThroughLower(enter)); return; }
            Fighter.Drop();
            Fighter.Play(enter, null, restart: true);
        }

        private IEnumerator YieldThroughLower(string enter)
        {
            Fighter.Play("rifle_lower", null, restart: true);
            yield return Fighter.Until("rifle_lower", CombatMotion.State("rifle_lower").Cut, 3f);
            if (Body == null || _down) yield break;
            Fighter.Drop();
            Fighter.Play(enter, null, restart: true);
        }

        /// <summary>(ruled 2026-12-03, P1) A walk begun without waiting ends in the walker's stop frame (its Stopped; else the tick's next
        /// look): the legs stop and the end turn is pending from there (<see cref="Moving"/> covers it).</summary>
        private void WalkEnded()
        {
            if (!_walking) return;
            _walking = false;
            if (!double.IsNaN(_walkFacing) && _host != null && _host.isActiveAndEnabled && !_down && !_yielded) _endTurn = true;
            Fighter.Locomote(false, _stance == "crouch");
            if (_endTurn) _host.StartCoroutine(EndTurn());
        }

        /// <summary>(P1) Waits while the walk or its end turn is under way (an action's clip starts once the body is on its facing).</summary>
        private IEnumerator Stood()
        {
            for (var w = 0f; (_walk.Moving || EndTurnPending) && w < 4f; w += Time.deltaTime) yield return null;
        }

        /// <summary>(P1) A clip asked while the walk's end turn is pending or under way starts once it has run (within the turn's bound;
        /// dropped if a new move or a fall came first): the body is on its facing as the clip starts, which its path is turned by.</summary>
        private void AfterTurn(System.Action play, AppliedPlay ordered = null)
        {
            if (!EndTurnPending || _host == null || !_host.isActiveAndEnabled) { play(); return; }
            if (ordered != null) _afterTurnOrdered++;   // (F1) part of the body's chain: a fall waits for it
            _host.StartCoroutine(PlayAfterTurn(play, _moves, ordered));
        }

        private IEnumerator PlayAfterTurn(System.Action play, int moves, AppliedPlay ordered)
        {
            var bound = FaceBound + 0.2f;
            for (var w = 0f; EndTurnPending && w < bound; w += Time.deltaTime) yield return null;
            if (ordered != null) _afterTurnOrdered = Mathf.Max(0, _afterTurnOrdered - 1);
            // (A1, Q3) an ordered play is never dropped: one a new move or the body's fall came before is put on its end; (F1) one asked
            // before a fall still pending plays (the fall waits for it), an unordered one does not
            if (_moves != moves || (ordered != null ? _fell : _down) || Body == null) { Unplay(ordered, _moves != moves ? "a move came first" : "down"); yield break; }
            play();
        }

        /// <summary>The walk's end: the body turned onto the move's facing (its last leg, the logic's), within the stance.</summary>
        private IEnumerator EndTurn()
        {
            var f = _walkFacing; _walkFacing = double.NaN;
            try { if (!double.IsNaN(f) && Body != null && !_down && !_yielded) yield return TurnTo(f, own: true); }
            finally { _endTurn = false; }
        }

        public void Place(Vector3 at, Quaternion facing)
        {
            _walk.Place(at, facing);
            _walking = false;
            // (an undone move: the battle's own facing restored with its place; the body set to it)
            _next = _walkFacing = double.NaN;
            LogicalFacing = Unit != null && !double.IsNaN(Unit.Facing) && Mathf.Abs(Mathf.DeltaAngle(facing.eulerAngles.y, (float)Unit.Facing)) < 0.01f ? Unit.Facing : double.NaN;
            if (!_down && !_yielded) { Fighter.Locomote(false, _stance == "crouch"); Fighter.Play(Stanced(), 0.05f); }
        }

        public void OnEnd()
        {
            if (_ended) return;
            _ended = true; _leadIn = false;
            if (_tick != null && _host != null) _host.StopCoroutine(_tick);
            // (the hand-back runs on the body itself (Fighter.HandBack), not on the fight's host: it ends with the body, and a
            // later fight's view on the same body stops it. Run by the host it outlived the body: a yielded fighter's end
            // picked its weapon up on a Fighter destroyed meanwhile, MissingReferenceException at Fighter.Make, 2026-11-17)
            if (Fighter != null) Fighter.HandBack(End());
        }

        /// <summary>Out of the fight: once up off the ground, the guard relaxed (a man's captured relax), the weapon back in
        /// its holster or sling, the body to the people's own motion, at once (hands held up come down as the fight's layer
        /// lets go: a hold of yield_hold for 1.5 s after the end kept the layer at full weight past the end and let the
        /// body go only then, 2026-11-17). The dead stay where they fell.</summary>
        private IEnumerator End()
        {
            var w = 0f;
            while (_rising && w < 15f) { w += Time.deltaTime; yield return null; }
            if (Unit != null && !Unit.Alive) yield break;
            if (_down) yield break;
            if (!Fighter.Female && Fighter.Arms == Arms.Unarmed && _stance == "stand" && !_yielded)
            {
                Fighter.Play("unarmed_relax");
                yield return Fighter.Until("unarmed_relax", CombatMotion.State("unarmed_relax").Cut, 3f);
            }
            // (a weapon thrown down when hands went up is taken up again as the fight ends)
            if (_yielded) Fighter.PickUp(inHand: false);
            Fighter.End(0.5f);
        }
    }
}
