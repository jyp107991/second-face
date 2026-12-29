using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Combat;
using SecondFace.Game.UI;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.AI;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// Playing the fight out (COMBAT.md A9, B7, B9): every step, the player's or the AI's, is played by the fighters' views
    /// (<see cref="IUnitView"/>), the camera following the one acting and framing each shot within the overhead pitch,
    /// numbers and words floating up from what it did (Core <see cref="Floats"/>: each round's hit as it lands, then the
    /// statuses, falls, breaking nerves and surrenders it left), at the settings' pace (Core <see cref="CombatPace"/>: the
    /// speed divides every beat; skip takes the other side's pauses and framing away; a walk of theirs nobody on the
    /// player's side sees at either end is made at once, beside the others', the body catching up out of sight).
    /// </summary>
    public sealed partial class Combat
    {
        private readonly HashSet<BattleUnit> _fallen = new();
        private readonly List<FloatEvent> _events = new();
        private bool _stepDone;

        /// <summary>The view of a fighter (made once: the animation package's, else the placeholder), at the fight's pace.</summary>
        private IUnitView ViewOf(BattleUnit u)
        {
            if (u == null) return null;
            if (!_views.TryGetValue(u, out var v))
            {
                var body = BodyOf(u);
                if (body == null) return null;
                v = MakeView != null ? MakeView(u, body, this, _fx) : null;
                v ??= new PlaceholderUnitView(u, body, this, _fx, u == _player ? Walkabout.Walker : null, _people.TryGetValue(u, out var p) ? p : null, !_controlled.Contains(u));
                _views[u] = v;
            }
            v.Pace = _pace;
            return v;
        }

        private bool Theirs(BattleUnit u) => !_controlled.Contains(u);

        /// <summary>What the fight sounds like (null: a silent game, a test).</summary>
        private static Sound.SoundService Heard => Sound.SoundService.Now;

        /// <summary>Whether anyone of the player's side (still in the fight) would see someone standing at a point.</summary>
        private bool SeenByUs(double x, double z)
        {
            foreach (var o in _battle.Units)
                if (!o.Hostile && o.InFight && _battle.SeesPoint(o, x, z)) return true;
            return false;
        }

        /// <summary>Waits for a body still walking a walk begun without waiting, then says its watched move ended. Its patience is
        /// the walk's own bound, set once as the wait begins (ruled 2026-11-29): each leg, the one under way and each queued after it,
        /// is walked within <see cref="PlaceholderUnitView.LegSeconds"/> or given up (longer while the body goes on: a leg is
        /// given up when it has come no nearer for that long), and a lead-in under way within its own bound
        /// (<see cref="IUnitView.LeadInBound"/>). Re-read each frame from the legs still queued, it shrank as the legs were reached:
        /// a chain's last leg was said ended 1.5-1.6 m short of its goal, the body still walking (the fight-move trace, u26).</summary>
        private IEnumerator Arrive(BattleUnit u)
        {
            var v = ViewOf(u);
            var until = Time.time + PlaceholderUnitView.LegSeconds * (_legsLeft.GetValueOrDefault(u) + 1) + (v?.LeadInBound ?? 0f);
            // (ruled 2026-12-03, P3: the move's end is the arrival, before its end turn; "done standing" is Stood's)
            var body = BodyOf(u); var at = body != null ? body.position : default;
            while (v != null && v.Walking && Time.time < until)
            {
                if (body != null && Flat(body.position, at) > 0.05f) { at = body.position; until = Mathf.Max(until, Time.time + PlaceholderUnitView.LegSeconds); }
                yield return null;
            }
            RaiseEnd(u);
        }

        /// <summary>The most a body's end turn may take after its arrival (s), the slowest pace's half turn and beat with room (P3's bound).</summary>
        public const float StandBound = 3f;

        /// <summary>(ruled 2026-12-03, P3) Done standing: after its arrival, the walk's end turn has run (within <see cref="StandBound"/>; a body
        /// past it is logged and left).</summary>
        private IEnumerator Stood(BattleUnit u)
        {
            var v = ViewOf(u);
            var until = Time.time + StandBound;
            while (v != null && v.Moving && Time.time < until) yield return null;
            if (v != null && v.Moving) Debug.LogWarning($"Combat: {u?.C?.Id} not done standing {StandBound:0.0} s after its arrival: the hand-over goes on");
        }

        // ---- F3: watched moves walked on while the fight goes on (ruled 2026-11-28) ---------------------------------------------
        /// <summary>A watched move walked on without waiting, by unit: its body and goal, for its MoveEnded when the body stops.</summary>
        private readonly Dictionary<BattleUnit, (Transform Body, Vector3 Goal, int Move)> _ends = new();
        /// <summary>(B2, ruled 2026-12-03 19:40Z) The id of the last leg queued onto a unit's walk, by unit (with <see cref="_queuedTo"/>).</summary>
        private readonly Dictionary<BattleUnit, int> _queuedId = new();
        /// <summary>(B2) The last move id given: every move has its own, carried by its MoveBegun and its MoveEnded.</summary>
        private int _moveIds;
        /// <summary>Legs queued and not yet reached, by unit (Arrive's patience).</summary>
        private readonly Dictionary<BattleUnit, int> _legsLeft = new();
        /// <summary>The goal of the last leg queued onto a unit's walk, by unit: the goal the next leg queued walks on from (its MoveEnded's).</summary>
        private readonly Dictionary<BattleUnit, Vector3> _queuedTo = new();

        private void RaiseEnd(BattleUnit u)
        {
            if (u == null || !_ends.TryGetValue(u, out var e)) return;
            _ends.Remove(u); _legsLeft.Remove(u); _queuedTo.Remove(u); _queuedId.Remove(u);
            MoveEnded?.Invoke(u, e.Body, e.Goal, e.Move);
        }

        /// <summary>Each frame: the watched moves walked on whose bodies have stopped, said ended.</summary>
        private void RaiseEnds()
        {
            if (_ends.Count == 0) return;
            foreach (var u in _ends.Keys.ToList()) { var v = ViewOf(u); if (v == null || !v.Walking) RaiseEnd(u); }
        }

        private IEnumerator Beat(float seconds, bool theirs) => CombatFx.Wait(_pace.Seconds(seconds, theirs));

        // ---- floats ------------------------------------------------------------------------------------------------------

        private void FloatOver(BattleUnit u, string text, string kind)
        {
            var body = BodyOf(u);
            if (_hud == null || body == null || string.IsNullOrEmpty(text)) return;
            _hud.Float(Over(body), text, kind);
        }

        private void Floats_(IEnumerable<FloatEvent> events, Dictionary<BattleUnit, int> shown)
        {
            foreach (var e in events)
            {
                FloatOver(e.Unit, e.Text, e.Kind);
                if (shown != null && (e.Kind == "hit" || e.Kind == "crit" || e.Kind == "graze")) shown[e.Unit] = (shown.TryGetValue(e.Unit, out var s) ? s : 0) + e.Amount;
            }
        }

        /// <summary>What an action did beyond its hits' own numbers (statuses, falls, a breaking nerve, a surrender), floated
        /// up; the fallen go down, the yielded throw down their weapons.</summary>
        private void ShowChanges(FightPicture before, Dictionary<BattleUnit, int> shown)
        {
            if (_battle == null || before == null) return;
            _events.Clear();
            Floats.Changes(_battle, before, _events, Strings.Get, shown);
            foreach (var e in _events)
            {
                FloatOver(e.Unit, e.Text, e.Kind);
                if (e.Kind == "yield") ViewOf(e.Unit)?.OnYield();
            }
            foreach (var u in _battle.Units)
                if (!u.Alive && !_fallen.Contains(u)) { var b = BodyOf(u); Fell(u, b != null ? b.position - b.forward : Vector3.zero); }
            MarksDirty();
        }

        private void Fell(BattleUnit u, Vector3 from)
        {
            if (!_fallen.Add(u)) return;
            Uncarved(u);   // (D6: a fallen fighter is no longer in anyone's way: its carve goes at once, the next decision waits for the clear)
            Say(Strings.Get("combat.down", u.C.Name));
            ViewOf(u)?.OnFall(from);
            if (BodyOf(u) is { } b && b != null) Heard?.Fell(u, b.position);
        }

        // ---- the others' turns (B9) ------------------------------------------------------------------------------------

        private IEnumerator AiTurn(BattleUnit u)
        {
            // (a sequence in flight that keeps Unity points across frames: the floating origin waits for it, §19.1)
            var hold = WorldOrigin.Hold("a fighter's turn", 60f);
            _holds.Add(hold);   // (released by Abandon if the fight is left mid-turn)
            try { yield return AiTurnBody(u); }
            finally { WorldOrigin.Release(hold); _holds.Remove(hold); }
        }

                private IEnumerator AiTurnBody(BattleUnit u)
        {
            var theirs = Theirs(u);
            var visible = !u.Hostile || SeenByUs(u.PX, u.PZ);
            _camera?.Follow(BodyOf(u), theirs, visible);
            _carveBound = HandOver(u, theirs, visible);
            Say(Strings.Get("combat.their_turn", u.C.Name));
            yield return Beat(OpeningBeat, theirs && visible);
            // (its carve's clear, waited for alongside the opening above: its decisions read paths from its place)
            yield return Unstood(u);
            var shut = 0;
            for (var step = 0; step < 12 && _battle.Active && u.Alive && !u.Fled && u.C.Ap > 0; step++)
            {
                var ap = u.C.Ap; var minor = u.C.MinorUsed; var stance = u.C.Stance;
                // (D6: a carve changed during the turn, a fall or a bystander held: the next decision waits for it)
                if (_pending.Count > 0) yield return CarvesSettled();
                var a = _battle.Choose(u);
                Debug.Log($"Combat AI: {u.C.Name} ({u.C.Ap} AP) {a} at {Time.realtimeSinceStartup:0.0}s ({_battle.LastDecisionMs:0.0} ms)");
                // (F3: the next decision is taken while the body may still walk its last move; anything but another move waits for it, and a
                // blow walks on into its step: AttackUnit)
                if (a.Kind is not ("move" or "attack" or "break")) yield return Arrive(u);
                switch (a.Kind)
                {
                    case "wait": step = 99; break;
                    case "attack": case "burst": yield return AttackUnit(u, a.Target, a.Aimed, a.Kind == "burst"); break;
                    case "move": yield return MoveUnit(u, WorldOrigin.ToUnity(a.X, 0f, a.Z)); break;
                    case "dash": yield return DashUnit(u, WorldOrigin.ToUnity(a.X, 0f, a.Z)); break;
                    case "overclock": case "scan": case "read": case "link": case "break": yield return BionicUnit(u, a.Kind, a.Target); break;
                    case "surrender":
                    {
                        var pic = Floats.Picture(_battle);
                        _battle.Surrender(u);
                        Say(Strings.Get("combat.surrender", u.C.Name));
                        ShowChanges(pic, null);
                        step = 99;
                        break;
                    }
                    case "flee":
                    {
                        var pic = Floats.Picture(_battle);
                        _battle.Flee(u);
                        ShowChanges(pic, null);
                        yield return MoveUnit(u, WorldOrigin.ToUnity(a.X, 0f, a.Z));
                        // (no exits known to the field: out of the fight at the move, as before)
                        if (!u.Fled && !_battle.HasExits(u)) u.Fled = true;
                        if (u.Fled) { Say(Strings.Get("combat.fled", u.C.Name)); step = 99; }
                        break;
                    }
                    default:
                        yield return PlayStep(u, a);
                        if (!_stepDone) step = 99;
                        break;
                }
                // (a place it cannot get to costs nothing, and the next decision knows it: CombatAi.Shut)
                if (u.C.Ap == ap && u.C.MinorUsed == minor && u.C.Stance == stance && (a.Kind != "move" || ++shut > 3)) break;
                Refresh();
            }
            // (the turn ends with the body on its spot: no walk outlives its turn)
            yield return Arrive(u);
        }

        /// <summary>Carries out and plays an AI step that is not a walk or an attack (Core <see cref="Battle.Execute"/>):
        /// throws along their arc, held shots, suppression's rounds, stances, reloads, items, prisoners, a shout.</summary>
        private IEnumerator PlayStep(BattleUnit u, AiStep a)
        {
            var theirs = Theirs(u);
            var v = ViewOf(u);
            yield return Arrive(u);
            var pic = Floats.Picture(_battle);
            var shown = new Dictionary<BattleUnit, int>();
            var from = v?.Body != null ? v.Body.position : Vector3.zero;
            var r = _battle.Execute(u, a, (int)Walkabout.Game.Minutes);
            _stepDone = r.Done;
            if (r.Throw != null && v?.Body != null)
            {
                var land = WorldOrigin.ToUnity(r.Throw.X, from.y, r.Throw.Z);
                if (_overlay != null) land.y = _overlay.TopY(land.x, land.z, from.y);
                PlaceholderUnitView.ArcPoints(from + Vector3.up * 1.5f, land, _arc);
                _camera?.Frame(from, land, theirs);
                v.FaceNext(r.Throw.Facing);
                Heard?.Moment("throw", from);
                yield return v.OnThrow(_arc, a.Item, r.Throw.Play);
                Heard?.Landed(a.Item, land);
                _events.Clear(); Floats.FromThrow(r.Throw, _events, Strings.Get); Floats_(_events, shown);
                _camera?.Release();
            }
            foreach (var h in r.Hits)
            {
                var d = BodyOf(h.Defender);
                if (v?.Body == null || d == null) continue;
                _camera?.Frame(v.Body.position, d.position, theirs);
                v.FaceNext(h.Facing);
                yield return v.OnAim(d.position);
                var rounds = Mathf.Max(1, h.Result?.RoundsFired ?? 1);
                for (var i = 0; i < rounds; i++) yield return v.OnFire(d.position + Vector3.up * 1.1f + Random.insideUnitSphere * (h.Kind == "suppress" ? 1.2f : 0.2f), h.Kind != "suppress", i, rounds);
                _events.Clear(); Floats.FromHit(h, _events, Strings.Get); Floats_(_events, shown);
                _camera?.Release();
            }
            if (a.Kind == "overwatch" || a.Kind == "cover" || a.Kind == "suppress") v?.OnHold(a.Kind);
            if (a.Kind == "stance") v?.OnStance(u.C.Stance, r.Play);
            if (a.Kind == "reload" && r.Done && v?.Body != null) Heard?.Reload(u, v.Body.position + Vector3.up);
            if (a.Kind == "reload" && r.Done && v != null) yield return v.OnReload(r.Play);
            ShowChanges(pic, shown);
            ShowWatches();
            yield return Beat(0.3f, theirs);
        }

        // ---- playing a step out ------------------------------------------------------------------------------------

        /// <summary>A walk: as far along the NavMesh path as the AP go (at the stance's pace); the body walks it (waited for,
        /// unless it is theirs and out of the player's sight at both ends); then the rules move the unit and fire the shots
        /// held for it, each played (a tracer, a flinch, the number); the walk of one under the player's hand may be undone if
        /// nobody saw it.</summary>
        /// <summary>Each move the player watches, as it begins (the unit, its body, the planned start and goal in Unity terms, the path's
        /// length to the goal, the planned path's corners from the start to the goal) and as its walk ends (the tests: the body walks all
        /// the way onto the battle's goal, FightMoveTests).</summary>
        /// <summary>A move begun: the unit, its body, from, goal, metres, corners and (B2) the move's id.</summary>
        public event System.Action<BattleUnit, Transform, Vector3, Vector3, float, IReadOnlyList<Vector3>, int> MoveBegun;
        /// <summary>A move ended: the unit, its body, its goal and (B2) the id its MoveBegun carried.</summary>
        public event System.Action<BattleUnit, Transform, Vector3, int> MoveEnded;
        /// <summary>True only while a queued leg's begin is raised from its joint (the walk walked on through the last leg's goal, F3): the
        /// one joint there is. A next move begun after a separate decision, even in the frame of the last one's end (the player's, whose
        /// walk is waited for), is a stop and a start (ruled 2026-12-03; the tests read it).</summary>
        public bool BeginAtJoint { get; private set; }
        /// <summary>Each move walked out of the player's sight (not waited for), as its walk begins: the unit, its body and the planned
        /// path's corners its walk reads, frame by frame, while the fight goes on (the tests: they stay the move's own, FightMoveTests).</summary>
        public event System.Action<BattleUnit, Transform, IReadOnlyList<Vector3>> WalkUnseen;

        /// <summary>A leg queued onto the walk its unit's body is still walking (F3): walked on through the last goal without braking, its
        /// MoveEnded and this leg's MoveBegun raised at the joint. False when no walk is under way to join.</summary>
        private bool WalkOn(BattleUnit u, Vector3 from, Vector3 goal, List<Vector3> corners, float metres, int move, double facing)
        {
            var v = ViewOf(u);
            if (v?.Body == null || !_ends.TryGetValue(u, out var e)) return false;
            var body = v.Body;
            // (the goal this leg walks on from: the last leg queued, else the walk's own; ruled 2026-11-29: read from the walk's
            // end alone, which only a joint moves on, every queued leg's MoveEnded named the walk's first goal, u26)
            var was = _queuedTo.TryGetValue(u, out var q) ? q : e.Goal;
            var wasId = _queuedId.TryGetValue(u, out var qi) ? qi : e.Move;   // (B2: the leg this joint ends)
            if (!v.Queue(goal, corners, () =>
                {
                    MoveEnded?.Invoke(u, body, was, wasId);
                    _ends[u] = (body, goal, move);
                    if (_legsLeft.TryGetValue(u, out var n)) _legsLeft[u] = System.Math.Max(0, n - 1);
                    BeginAtJoint = true;
                    try { MoveBegun?.Invoke(u, body, from, goal, metres, corners, move); }
                    finally { BeginAtJoint = false; }
                })) return false;
            _legsLeft[u] = _legsLeft.GetValueOrDefault(u) + 1; _queuedTo[u] = goal; _queuedId[u] = move; v.FaceWalk(facing);
            return true;
        }

        private IEnumerator MoveUnit(BattleUnit u, Vector3 to)
        {
            var v = ViewOf(u);
            if (v?.Body == null) yield break;
            var body = v.Body;
            var move = ++_moveIds;   // (B2)
            // (planned from the unit's own place, the battle's, never from where its body happened to stand: the watched move once ended
            // with the body 0.4-0.5 m short and the unit put there, so the fight's course followed the frames' real time, MRC §19.5)
            var from = new Vector3((float)WorldOrigin.UnityX(u.PX), PlaceY(u), (float)WorldOrigin.UnityZ(u.PZ));
            // (the same unit's body still walking its last move, begun without waiting: this one may walk on from it, F3)
            var chained = v.Moving;
            if (NavMesh.SamplePosition(from, out var fromHit, 1f, NavMesh.AllAreas)) from = fromHit.position;
            if (!NavMesh.SamplePosition(new Vector3(to.x, from.y, to.z), out var hit, 3f, NavMesh.AllAreas)) yield break;
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(from, hit.position, NavMesh.AllAreas, path) || path.status == NavMeshPathStatus.PathInvalid) yield break;
            // as far along the path as the AP goes (at the stance's pace: a crouch or a crawl goes less far for the AP)
            var metres = Mathf.Min(PathLength(path), (float)_battle.Reach(u));
            // (a mine of the other side's on the way: the walk goes no further than where it goes off)
            var mine = false;
            if (_battle.Mines.Count > 0)
            {
                var at = _battle.ToMine(u, path.corners.Select(c => (WorldOrigin.WorldX(c.x), WorldOrigin.WorldZ(c.z))).ToList());
                if (at < metres) { metres = (float)at; mine = true; }
            }
            var goal = PointAlong(path, metres);
            // (the way there is shut, by someone's place or a hole in the ground: no step on the spot, and nothing paid for one; V215)
            if (metres < 0.3f && Vector3.Distance(goal, new Vector3(to.x, goal.y, to.z)) > 0.75f) yield break;
            // (the move's own corners: the walk reads them every frame, an unseen one after this returns, while the player's path
            // preview and the next unit's move refill the turn's shared buffer, CombatTurn._corners)
            var corners = new List<Vector3>(path.corners.Length + 1);
            var left = metres;
            corners.Add(from);
            for (var i = 1; i < path.corners.Length && left > 0f; i++)
            {
                var seg = Vector3.Distance(path.corners[i - 1], path.corners[i]);
                corners.Add(seg <= left ? path.corners[i] : Vector3.Lerp(path.corners[i - 1], path.corners[i], left / Mathf.Max(1e-4f, seg)));
                left -= seg;
            }
            var theirs = Theirs(u);
            var record = theirs ? null : _battle.BeginMove(u);
            var startAt = body.position; var startFacing = body.rotation;
            double goalX = WorldOrigin.WorldX(goal.x), goalZ = WorldOrigin.WorldZ(goal.z);   // (the battle's own terms, kept across the walk's yields)
            var corePath = _battle.PathFor(u, goalX, goalZ);
            var seenStart = !theirs || SeenByUs(u.PX, u.PZ);
            var seenEnd = !theirs || SeenByUs(goalX, goalZ);
            var pic = Floats.Picture(_battle);
            MoveOutcome moved;
            if (_pace.WaitsForWalk(theirs, seenStart, seenEnd))
            {
                _camera?.Follow(body, theirs, seenStart || seenEnd);
                // (F3, ruled 2026-11-28: the battle takes the planned goal as the walk begins, as the unseen path does; the body walks
                // all the way onto it, CombatPresenter)
                moved = _battle.Walked(u, goalX, goalZ, Mathf.Max(0.5f, metres));
                PlaceY(u, goalX, goalZ, goal.y);
                if (record == null && moved.Reactions.Count == 0 && !mine)
                {
                    // nothing to play at its end: walked on while the next decision is taken; the same unit's next move walks on through
                    // this one's goal without braking (its MoveEnded and the next one's MoveBegun as the body turns onto it)
                    if (!chained || !WalkOn(u, from, goal, corners, metres, move, moved.Facing))
                    {
                        // (P3: a move begins once the last is done standing, its end turn run)
                        if (chained) yield return Arrive(u);   // (S4: no Stood: the move cancels the end turn)
                        MoveBegun?.Invoke(u, body, from, goal, metres, corners, move);
                        _ends[u] = (body, goal, move); _queuedTo.Remove(u); _queuedId.Remove(u);
                        v.FaceWalk(moved.Facing);
                        yield return v.OnMove(goal, corners, false);
                        if (!v.Walking) RaiseEnd(u);
                    }
                }
                else
                {
                    if (chained) yield return Arrive(u);   // (S4, ruled 2026-12-03 16:25Z: not done standing first; the move cancels its end turn and walks on)
                    MoveBegun?.Invoke(u, body, from, goal, metres, corners, move);
                    _walkingNow = u;
                    v.FaceWalk(moved.Facing);
                    try { yield return v.OnMove(goal, corners, true); }
                    finally { _walkingNow = null; }
                    MoveEnded?.Invoke(u, body, goal, move);
                }
            }
            else
            {
                // (out of the player's sight at both ends: made at once, the body catching up while the others act)
                if (chained) yield return Arrive(u);
                WalkUnseen?.Invoke(u, body, corners);
                yield return v.OnMove(goal, corners, false);
                moved = _battle.Walked(u, goalX, goalZ, Mathf.Max(0.5f, metres));
                v.FaceWalk(moved.Facing);
                PlaceY(u, goalX, goalZ, goal.y);
                if (moved.Reactions.Count > 0 || mine) yield return Arrive(u);
            }
            // the shots held for the walk (overwatch, cover fire, a suppressor): a tracer each, a flinch, the number
            var shown = new Dictionary<BattleUnit, int>();
            foreach (var r in moved.Reactions)
            {
                var wv = ViewOf(r.Attacker);
                if (wv?.Body == null) continue;
                var struck = r.Result != null && r.Result.Hits.Any(h => h.Hit);
                var blow = r.Strikes.Count > 0;   // (a guard's: struck, with its step)
                if (blow) yield return ShowBlow(r);
                else
                {
                    wv.FaceNext(r.Facing);
                    yield return wv.OnAim(body.position);
                    yield return wv.OnFire(body.position + Vector3.up * 1.1f + (struck ? Vector3.zero : Random.insideUnitSphere * 0.9f), struck, 0);
                }
                if (struck) v.OnHit(wv.Body.position, r.Result.Hits.First(h => h.Hit).Part, "hit");
                if (struck) Heard?.Struck(r.Attacker, u, body.position + Vector3.up * 1.1f, blow); else Heard?.Missed(u, body.position + Vector3.up * 1.1f, blow);
                _events.Clear(); Floats.FromHit(r, _events, Strings.Get); Floats_(_events, shown);
            }
            if (mine && u.InFight && _battle.Trip(u) is { } blast)
            {
                Heard?.Landed(blast.Item, WorldOrigin.ToUnity(blast.X, body.position.y, blast.Z));
                _events.Clear(); Floats.FromThrow(blast, _events, Strings.Get); Floats_(_events, shown);
                ShowWatches();
            }
            ShowChanges(pic, shown);
            if (!u.Alive && !_fallen.Contains(u)) Fell(u, body.position + body.forward);
            if (record != null)
            {
                _battle.EndMove(record, moved, corePath);
                _undo = record.Undoable ? new UndoState { Record = record, At = startAt, Facing = startFacing, View = v } : null;
                if (!record.Undoable && record.Blocked == "seen") Say(Strings.Get("combat.undo.seen"));
            }
        }

        /// <summary>An attack: the camera frames the two; a blow's step is walked (<see cref="Battle.StepIn"/>); the shooter aims; the rules resolve it; cover fire that answered it
        /// plays first; then each round (or the blow) with its hit reaction and number as it lands; a stray, a riposte, a
        /// follow-through; what it left (statuses, falls, a breaking nerve); the camera eases back. <paramref name="strike"/>: the blow
        /// in place of the weapon's (an implant's arm).</summary>
        private IEnumerator AttackUnit(BattleUnit att, BattleUnit def, string aimed, bool burst, System.Func<BattleHit> strike = null)
        {
            var av = ViewOf(att); var dv = ViewOf(def);
            if (av?.Body == null || dv?.Body == null) yield break;
            var theirs = Theirs(att);
            var a = av.Body; var d = dv.Body;
            var steps = strike != null ? _battle.PlanBionic(att, "break", def).Ok : CombatRules.IsMelee(CombatRules.WeaponOf(att.C).def) && _battle.Preview(att, def, aimed, burst).Ok;
            var step = steps ? _battle.StepIn(att, def) : null;
            var facing = _battle.Face(att, def.PX, def.PZ, aims: true);
            if (step != null && step.Taken)
            {
                _camera?.Frame(WorldOrigin.ToUnity(step.X, a.position.y, step.Z), d.position, theirs);
                yield return StepUp(att, step, facing);
            }
            else
            {
                yield return Arrive(att);
                _camera?.Frame(a.position, d.position, theirs);
            }
            av.FaceNext(facing);
            yield return av.OnAim(d.position);
            var pic = Floats.Picture(_battle);
            var hit = strike != null ? strike() : step != null ? _battle.Struck(step, aimed, burst) : _battle.Attack(att, def, aimed, burst);
            if (hit == null) { _camera?.Release(); yield break; }
            var shown = new Dictionary<BattleUnit, int>();
            // cover fire answered first
            foreach (var r in hit.Interrupts)
            {
                var cv = ViewOf(r.Attacker);
                if (cv?.Body == null) continue;
                var struck = r.Result != null && r.Result.Hits.Any(h => h.Hit);
                var held = r.Strikes.Count > 0;   // (a guard's blow: struck, with its step)
                if (held) yield return ShowBlow(r);
                else
                {
                    cv.FaceNext(r.Facing);
                    yield return cv.OnAim(a.position);
                    yield return cv.OnFire(a.position + Vector3.up * 1.1f + (struck ? Vector3.zero : Random.insideUnitSphere * 0.9f), struck, 0);
                }
                if (struck) av.OnHit(cv.Body.position, "torso", "hit");
                if (struck) Heard?.Struck(r.Attacker, att, a.position + Vector3.up * 1.1f, held); else Heard?.Missed(att, a.position + Vector3.up * 1.1f, held);
                _events.Clear(); Floats.FromHit(r, _events, Strings.Get); Floats_(_events, shown);
            }
            var melee = CombatRules.IsMelee(hit.Weapon);
            if (hit.Kind == "throw")
            {
                var land = WorldOrigin.ToUnity(hit.BlastX, d.position.y, hit.BlastZ);
                PlaceholderUnitView.ArcPoints(a.position + Vector3.up * 1.5f, land, _arc);
                av.FaceNext(hit.Facing);
                Heard?.Moment("throw", a.position);
                yield return av.OnThrow(_arc, null, hit.ThrowPlay);
                Heard?.Landed(hit.Weapon, land);
                _events.Clear(); Floats.FromHit(hit, _events, Strings.Get); Floats_(_events, shown);
            }
            // (A1, Q3 ruled 2026-12-03 20:45Z) the logic's guards decide: rounds whose blows the battle ordered are shown even when a riposte
            // then killed the attacker (shown, the blows were skipped while the battle had moved the bodies' places)
            else if (hit.Result != null && (att.Alive || hit.Strikes.Any(p => p != null)))
            {
                var rounds = Mathf.Max(1, hit.Result.RoundsFired);
                for (var i = 0; i < rounds; i++)
                {
                    var h = i < hit.Result.Hits.Count ? hit.Result.Hits[i] : null;
                    var struck = h != null && h.Hit;
                    var at = d.position + Vector3.up * 1.1f + (struck ? Vector3.zero : Random.insideUnitSphere * 0.9f);
                    // (a blow is not swung at a body that has yet to begin its dodge from the one before: blows come every half second, a dodge
                    // takes a whole one, and under several attackers each dodge was seen later after its own blow than the last)
                    if (melee) yield return Caught(dv);
                    if (!melee) yield return av.OnFire(at, struck, i, rounds);
                    else { Heard?.Swing(att, a.position + Vector3.up * 1.2f); yield return av.OnStrike(at, struck, i < hit.Strikes.Count ? hit.Strikes[i] : null); }
                    if (h == null) continue;
                    if (struck) Heard?.Struck(att, def, at, melee); else Heard?.Missed(def, at, melee);
                    var kind = !h.Hit ? "miss" : h.Crit ? "crit" : h.Damage <= Floats.Graze ? "graze" : "hit";
                    var answer = i < hit.Reactions.Count ? hit.Reactions[i] : null;
                    if (h.Hit) dv.OnHit(a.position, h.Part, kind, answer);
                    else dv.OnMiss(a.position, melee, answer);
                    var text = kind == "miss" ? Strings.Get("combat.float.miss") : kind == "crit" ? Strings.Get("combat.float.crit", h.Damage) : kind == "graze" ? Strings.Get("combat.float.graze", h.Damage) : Strings.Get("combat.float.damage", h.Damage);
                    FloatOver(def, text, kind);
                    if (h.Hit) shown[def] = (shown.TryGetValue(def, out var s) ? s : 0) + h.Damage;
                    if (h.Crippled != null) FloatOver(def, Strings.Get(Floats.CrippleKey(h.Crippled)), "status");
                    if (h.Jammed) FloatOver(def, Strings.Get("combat.float.jammed"), "status");
                    if (h.Saved != null) FloatOver(def, Strings.Get(Floats.SavedKey(h.Saved)), "heal");
                }
                if (aimed == CombatRules.Overcharge && hit.Result.WeaponBroke) FloatOver(att, Strings.Get("combat.float.burnt_out"), "status");
                foreach (var (u, dmg) in hit.Splash) { FloatOver(u, Strings.Get("combat.float.damage", dmg), "hit"); shown[u] = (shown.TryGetValue(u, out var s) ? s : 0) + dmg; }
            }
            if (hit.Stray != null) { _events.Clear(); Floats.FromHit(hit.Stray, _events, Strings.Get); Floats_(_events, shown); }
            foreach (var f in hit.Followups)
            {
                var fv = ViewOf(f.Attacker); var tv = ViewOf(f.Defender);
                if (fv?.Body != null && tv?.Body != null) yield return ShowBlow(f);
                if (tv?.Body != null && f.Result != null && f.Result.Hits.Any(x => x.Hit)) Heard?.Struck(f.Attacker, f.Defender, tv.Body.position + Vector3.up * 1.1f, true);
                _events.Clear(); Floats.FromHit(f, _events, Strings.Get); Floats_(_events, shown);
            }
            var any = hit.Result?.Hits.Where(h => h.Hit).ToList() ?? new List<HitResult>();
            if (any.Count == 0) Say(Strings.Get("combat.miss", att.C.Name, def.C.Name));
            else Say(Strings.Get(any.Any(h => h.Crit) ? "combat.crit" : "combat.hit", att.C.Name, def.C.Name, hit.Result.Damage));
            ShowChanges(pic, shown);
            yield return Beat(0.35f, theirs);
            _camera?.Release();
        }

        /// <summary>Until a body has begun the last of what the battle ordered of it (at most <see cref="SecondFace.Game.Fighting.Fighter.DeferBound"/>).</summary>
        private static IEnumerator Caught(IUnitView view)
        {
            if (view is SecondFace.Game.Fighting.AnimatedUnitView v)
                for (var w = 0f; v.Owes && w < SecondFace.Game.Fighting.Fighter.DeferBound; w += Time.deltaTime) yield return null;
        }

        /// <summary>A charge (Core <see cref="Battle.PlanCharge"/>): the run is a walk like any other, the shots held for it
        /// included; the blow comes at its end if there is still one to strike.</summary>
        private IEnumerator ChargeUnit(BattleUnit u, BattleUnit t)
        {
            var p = _battle.BeginCharge(u, t);
            if (p == null) yield break;
            yield return MoveUnit(u, WorldOrigin.ToUnity(p.X, 0f, p.Z));
            _undo = null;
            if (_battle.RunHome(u, t)) yield return AttackUnit(u, t, null, false);
            _battle.EndCharge(u);
        }

        /// <summary>Something done to an enemy with the hands: a shove (the blow, then their drop to the ground) or a hold (turned to
        /// them; what came of it is said over them).</summary>
        private IEnumerator HandsOn(BattleUnit u, BattleUnit t, bool shove)
        {
            var v = ViewOf(u); var d = BodyOf(t);
            if (v?.Body == null || d == null) yield break;
            if (!(shove ? _battle.CanShove(u, t) : _battle.CanGrab(u, t)).Ok) yield break;
            _camera?.Frame(v.Body.position, d.position, false);
            yield return StepUp(u, _battle.StepIn(u, t, hands: !shove), _battle.Face(u, t.PX, t.PZ));
            v.FaceNext(_battle.Face(u, t.PX, t.PZ));
            yield return v.OnAim(d.position);
            var pic = Floats.Picture(_battle);
            if (shove && _battle.Shove(u, t, out var push, out var fall))
            {
                Heard?.Swing(u, v.Body.position + Vector3.up * 1.2f);
                yield return v.OnStrike(d.position + Vector3.up * 1.1f, true, push);
                ViewOf(t)?.OnStance(Stances.Prone, fall);
            }
            else if (!shove && _battle.Grab(u, t, out var held) && !held) FloatOver(t, Strings.Get("combat.float.twists_free"), "miss");
            ShowChanges(pic, null);
            yield return Beat(0.35f, false);
            _camera?.Release();
        }

        /// <summary>A blow at what an enemy holds (Disarm): the weapon struck away, or kept hold of.</summary>
        private IEnumerator DisarmUnit(BattleUnit u, BattleUnit t)
        {
            var v = ViewOf(u); var d = BodyOf(t);
            if (v?.Body == null || d == null || !_battle.CanDisarm(u, t).Ok) yield break;
            _camera?.Frame(v.Body.position, d.position, false);
            yield return StepUp(u, _battle.StepIn(u, t), _battle.Face(u, t.PX, t.PZ));
            v.FaceNext(_battle.Face(u, t.PX, t.PZ));
            yield return v.OnAim(d.position);
            var pic = Floats.Picture(_battle);
            if (_battle.Disarm(u, t, out var loose, out var blow))
            {
                var at = d.position + Vector3.up * 1.1f;
                Heard?.Swing(u, v.Body.position + Vector3.up * 1.2f);
                yield return v.OnStrike(at, loose, blow);
                if (loose) Heard?.Struck(u, t, at, true); else Heard?.Missed(t, at, true);
                FloatOver(t, Strings.Get(loose ? "combat.float.disarmed" : "combat.float.keeps_hold"), loose ? "hit" : "miss");
            }
            ShowChanges(pic, null);
            yield return Beat(0.35f, false);
            _camera?.Release();
        }

        /// <summary>Suppression (the player's): the rounds poured at the target, the pin floated over them, the shot held.</summary>
        private IEnumerator SuppressUnit(BattleUnit att, BattleUnit def)
        {
            var av = ViewOf(att); var d = BodyOf(def);
            if (av?.Body == null || d == null) yield break;
            _camera?.Frame(av.Body.position, d.position, false);
            av.FaceNext(_battle.Face(att, def.PX, def.PZ, aims: true));
            yield return av.OnAim(d.position);
            var pic = Floats.Picture(_battle);
            var h = _battle.Suppress(att, def);
            if (h != null)
            {
                var rounds = Mathf.Max(1, h.Result?.RoundsFired ?? 3);
                for (var i = 0; i < rounds; i++) yield return av.OnFire(d.position + Vector3.up * 1.0f + Random.insideUnitSphere * 1.2f, false, i, rounds);
                av.OnHold("suppress");
            }
            ShowChanges(pic, null);
            yield return Beat(0.3f, false);
            _camera?.Release();
        }

        /// <summary>A throw (the player's): the arc, the landing (scattered by the skill), each one caught and what it left.</summary>
        private IEnumerator ThrowUnit(BattleUnit u, string item, Vector3 at)
        {
            var v = ViewOf(u);
            if (v?.Body == null) yield break;
            var from = v.Body.position;
            _camera?.Frame(from, at, false);
            var pic = Floats.Picture(_battle);
            var t = _battle.Throw(u, item, WorldOrigin.WorldX(at.x), WorldOrigin.WorldZ(at.z));
            if (t == null) { _camera?.Release(); yield break; }
            var land = WorldOrigin.ToUnity(t.X, at.y, t.Z);
            if (_overlay != null) land.y = _overlay.TopY(land.x, land.z, at.y);
            PlaceholderUnitView.ArcPoints(from + Vector3.up * 1.5f, land, _arc);
            v.FaceNext(t.Facing);
            Heard?.Moment("throw", from);
            yield return v.OnThrow(_arc, item, t.Play);
            Heard?.Landed(item, land);
            var shown = new Dictionary<BattleUnit, int>();
            _events.Clear(); Floats.FromThrow(t, _events, Strings.Get); Floats_(_events, shown);
            ShowChanges(pic, shown);
            yield return Beat(0.35f, false);
            _camera?.Release();
        }

        private IEnumerator ReloadUnit(BattleUnit u)
        {
            var v = ViewOf(u);
            if (!_battle.Reload(u, out var play)) { Say(Strings.Get("combat.why.no_ammo")); yield break; }
            if (v?.Body != null) Heard?.Reload(u, v.Body.position + Vector3.up);
            if (v != null) yield return v.OnReload(play);
        }

        private IEnumerator StanceUnit(BattleUnit u, string stance)
        {
            var pic = Floats.Picture(_battle);
            if (_battle.SetStance(u, stance, out var play)) ViewOf(u)?.OnStance(stance, play);
            ShowChanges(pic, null);
            yield return Beat(0.15f, false);
        }

        /// <summary>A held shot (the player's): overwatch all round, or cover fire over one of ours (or anyone of the side);
        /// the turn's AP go to it.</summary>
        private IEnumerator Hold(BattleUnit u, string mode, BattleUnit covered)
        {
            var ok = mode == "cover" ? _battle.CoverFire(u, covered) : _battle.Overwatch(u);
            if (ok) ViewOf(u)?.OnHold(mode);
            ShowWatches();
            yield return Beat(0.2f, false);
        }

        /// <summary>A step with no motion of its own yet (a switch, a patch, a shout, a prisoner taken): done, and what it left
        /// floated up.</summary>
        private IEnumerator Simple(BattleUnit u, System.Func<bool> act)
        {
            var pic = Floats.Picture(_battle);
            act();
            ShowChanges(pic, null);
            yield return Beat(0.2f, false);
        }

        /// <summary>Every shot held now, on the ground (B5: cones and rings; hidden ambushes left out), and what lies on the
        /// ground (fire, oil, smoke, chem, water, current).</summary>
        private void ShowWatches()
        {
            if (_overlay == null || _battle == null) return;
            ShowHeat();
            _overlay.ShowWatches(_battle.Watches(), u => BodyOf(u) is { } b && b != null ? b.position : (Vector3?)null,
                _battle.Mines.Where(m => _controlled.Contains(m.By)).Select(m => WorldOrigin.ToUnity(m.X, _acting != null ? BodyY(_acting) : 0f, m.Z)).ToList());
            if (_battle.Surfaces.Count > 0 || _overlay.SurfacesShown) _overlay.ShowSurfaces(_battle.Surfaces, Walkabout != null && Walkabout.Walker != null ? Walkabout.Walker.transform.position.y : 0f);
        }
    }
}
