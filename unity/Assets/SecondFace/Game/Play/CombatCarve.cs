using System.Collections;
using System.Collections.Generic;
using SecondFace.Core.Combat;
using SecondFace.Game.People;
using SecondFace.Game.World;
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
            Changed(c, false);
        }

        private void Changed(Carve c, bool made)
        {
            _pending.RemoveAll(p => p.Who == c.Who && (p.At - c.At).sqrMagnitude < 1e-6f);
            _pending.Add(new Change { At = c.At, Hole = c.Hole, Made = made, Frame = Time.frameCount, Time = Time.time, Who = c.Who });
            TraceTemp24.L($"CARVE {(made ? "made" : "cleared")} {c.Who}");   // TraceTemp
            // (the battle's paths were found round the carves as they stood: on every change they are found afresh)
            _battle?.ClearPaths();
        }

        /// <summary>The changes not yet verified, each checked: a hole made when the mesh's nearest point to its place is the hole's own
        /// radius off, less a centimetre; cleared when it is within a centimetre of it.</summary>
        private void VerifyCarves()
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
        }

        /// <summary>Waits frame by frame until every carve change is verified, each within <see cref="_carveBound"/> of its making (the turn's
        /// opening presentation); one that is not is logged as an error and given up (never a hang).</summary>
        private IEnumerator CarvesSettled()
        {
            while (true)
            {
                VerifyCarves();
                if (_pending.Count == 0) yield break;
                var late = false;
                foreach (var p in _pending) if (Time.time - p.Time >= _carveBound) late = true;
                if (late)
                {
                    foreach (var p in _pending)
                    {
                        if (Time.time - p.Time < _carveBound) continue;
                        CarveErrors++;
                        Debug.LogError($"Combat: a carve not {(p.Made ? "made" : "cleared")} within the hand-over's {_carveBound:0.00} s ({p.Who}, {Time.frameCount - p.Frame} frames): the fight goes on");
                    }
                    _pending.RemoveAll(p => Time.time - p.Time >= _carveBound);
                    if (_pending.Count == 0) yield break;
                }
                yield return null;
            }
        }

        // ---- the fighters -----------------------------------------------------------------------------------------------

        /// <summary>A living fighter standing: its agent stopped, put on its logical place and turned off, and its carve cut there.</summary>
        private void Stand(BattleUnit u)
        {
            if (u == null || !u.Alive || _carves.ContainsKey(u)) return;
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
                        ag.Warp(at);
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
            if (!ag.Warp(PlaceOf(u))) Debug.LogError($"Combat: {u.C.Id}'s agent not put back on the mesh at its place");
        }

        /// <summary>The hand-over (D1, D2): every body still walking a walk begun without waiting stands first (its own bound), then every
        /// living fighter not yet carved is carved at its place.</summary>
        private IEnumerator StandAll()
        {
            if (_battle == null) yield break;
            foreach (var u in _battle.Units)
                if (_views.TryGetValue(u, out var v) && v != null && v.Moving) yield return Arrive(u);
            foreach (var u in _battle.Units) if (u.Alive) Stand(u);
        }

        /// <summary>A fighter fallen (dead or down: Core no longer blocks it) loses its carve at once (D6: the next decision waits for the clear).</summary>
        private void Uncarved(BattleUnit u) { if (u != null && !u.Alive) Uncarve(u); }

        // ---- the fight's area and its bystanders --------------------------------------------------------------------------

        /// <summary>The fight's area, re-taken at each turn's start (ruled 2026-12-02): the box round the fighters still in it, widened by the
        /// farthest any of them can walk in a turn (Core <see cref="Battle.FarthestReach"/>, at the cheapest pace per metre) and the largest
        /// mover's radius (each bystander adds its own); everyone else standing in it is held and carved, and a bystander who walks into it
        /// later is held as it does (<see cref="Townsperson.FightArea"/>).</summary>
        private void TakeArea()
        {
            if (_battle == null) return;
            float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
            var reach = 0.0;
            foreach (var u in _battle.Units)
            {
                if (!u.InFight) continue;
                var p = WorldOrigin.ToUnity(u.PX, 0f, u.PZ);
                x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z);
                reach = System.Math.Max(reach, _battle.FarthestReach(u));
            }
            if (x0 > x1) { Townsperson.FightArea = null; return; }
            var w = (float)reach + _moverR;
            Townsperson.FightArea = Rect.MinMaxRect(x0 - w, z0 - w, x1 + w, z1 + w);
            Townsperson.FightEnter = Bystander;
            if (People == null) return;
            foreach (var p in People.StandingPeople) if (p != null && Townsperson.InFightArea(p)) Bystander(p);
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
            ag.Warp(at);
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
            TraceTemp24.L($"NAVCHANGED n={NavChanges} carves={_allCarves.Count}");   // TraceTemp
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
        /// another obstacle's face, beyond which a straight leg would pass through it. Else the point at the radius and a centimetre, sampled
        /// within 5 cm (<see cref="EdgeSampled"/>); null when neither (the caller samples as before).</summary>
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
            TraceTemp24.EdgeWhy = "?"; TraceTemp24.EdgeHit = null;   // TraceTemp
            var newTemp = EdgeOnMesh(c, inside, d, o, b, flatTo.magnitude); var oldTemp = EdgeSampled(c, inside + d * t);   // TraceTemp
            TraceTemp24.EdgeRow(c.Who, c.At, c.Hole, inside, toward, newTemp, oldTemp);   // TraceTemp
            return newTemp ?? oldTemp;   // TraceTemp
        }

        /// <summary>The carve's polygon round its hole: the octagon whose apothem is the hole (u29's probe), its circumradius over the hole.</summary>
        private static readonly float OctagonOut = 1f / Mathf.Cos(22.5f * Mathf.Deg2Rad);

        /// <summary>D4's edge by a ray on the mesh (see <see cref="Edge"/>): from the line's point at twice the hole's radius from the centre
        /// (no farther than the point it goes to), on the mesh there within 5 cm, back to the centre; its first boundary hit, within the
        /// carve's polygon; null when the start is off the mesh, nothing is hit or the hit is not the hole's.</summary>
        private Vector3? EdgeOnMesh(Carve c, Vector3 inside, Vector3 d, Vector3 o, float b, float far)
        {
            var big = 2f * c.Hole;
            var disc = b * b - (o.sqrMagnitude - big * big);
            if (disc < 0f) { TraceTemp24.EdgeWhy = "no start"; return null; }   // TraceTemp
            var sp = inside + d * Mathf.Min(-b + Mathf.Sqrt(disc), far);
            var y = MeshY(WorldOrigin.WorldX(sp.x), WorldOrigin.WorldZ(sp.z), c.At.y);
            if (!NavMesh.SamplePosition(new Vector3(sp.x, y, sp.z), out var from, 0.05f, NavMesh.AllAreas)) { TraceTemp24.EdgeWhy = "start off the mesh"; EdgeDiagTemp25(c, inside, d, sp, y, far); return null; }   // TraceTemp TraceTemp25
            if (!NavMesh.Raycast(from.position, new Vector3(c.At.x, from.position.y, c.At.z), out var hit, NavMesh.AllAreas)) { TraceTemp24.EdgeWhy = "no hit"; return null; }   // TraceTemp
            TraceTemp24.EdgeHit = hit.position;   // TraceTemp
            if (Flat(hit.position, c.At) > c.Hole * OctagonOut + CarveSlack) { TraceTemp24.EdgeWhy = "hit beyond the octagon"; return null; }   // TraceTemp
            TraceTemp24.EdgeWhy = "ray";   // TraceTemp
            return hit.position;
        }

        // TraceTemp25 (relaunch 25, u31): D4's start off the mesh, a sample of the calls
        private static int _edgeDiagN25;
        private void EdgeDiagTemp25(Carve c, Vector3 inside, Vector3 d, Vector3 sp, float y, float far)
        {
            _edgeDiagN25++;
            if (!TraceTemp24.D4 && _edgeDiagN25 > 300 && _edgeDiagN25 % 20 != 0) return;
            string P(Vector3 v) => TraceTemp24.P(v);
            var sb = new System.Text.StringBuilder();
            sb.Append($"EDGEDIAG TraceTemp25 n={_edgeDiagN25} d4={TraceTemp24.D4} who={c.Who} hole={c.Hole:0.000} at={P(c.At)} battle=({c.X:0.000},{c.Z:0.000}) at->battle=({WorldOrigin.WorldX(c.At.x) - c.X:0.0000},{WorldOrigin.WorldZ(c.At.z) - c.Z:0.0000}) origin=({WorldOrigin.WorldX(0.0):0.000},{WorldOrigin.WorldZ(0.0):0.000})");
            sb.Append($" inside={P(inside)} sp={P(sp)} sp@centre={Flat(sp, c.At):0.000} far={far:0.000} y={y:0.0000} atY={c.At.y:0.0000}");
            if (NavMesh.SamplePosition(new Vector3(sp.x, y, sp.z), out var n3, 3f, NavMesh.AllAreas))
                sb.Append($" near={P(n3.position)} flat={Flat(n3.position, sp):0.0000} up={n3.position.y - y:0.0000} area={n3.mask}");
            else sb.Append(" near=none(3m)");
            sb.Append($" atYon={NavMesh.SamplePosition(new Vector3(sp.x, c.At.y, sp.z), out var nA, 0.05f, NavMesh.AllAreas)}");
            Carve inHole = null; var inD = 0f; Carve nearC = null; var nearD = float.MaxValue;
            foreach (var o in _allCarves)
            {
                if (o == c) continue;
                var od = Flat(o.At, sp);
                if (od < o.Hole && (inHole == null || od < inD)) { inHole = o; inD = od; }
                var oc = Flat(o.At, c.At);
                if (oc < nearD) { nearD = oc; nearC = o; }
            }
            sb.Append($" inHoleOf={(inHole != null ? $"{inHole.Who}@{inD:0.000}/{inHole.Hole:0.000}" : "-")} nearCarve={(nearC != null ? $"{nearC.Who}@{nearD:0.000}" : "-")} carves={_allCarves.Count}");
            string nb = "-"; var nbd = float.MaxValue;
            foreach (var (u, k) in _carves)
            {
                if (k == c) continue;
                var tb = BodyOf(u);
                if (tb == null) continue;
                var bd = Flat(tb.position, c.At);
                if (bd < nbd) { nbd = bd; nb = u.C.Id; }
            }
            sb.Append($" nearFighter={nb}@{(nbd < float.MaxValue ? nbd : -1f):0.000}");
            var oldE = EdgeSampled(c, c.At + d * (c.Hole + CarveSlack));
            if (oldE is { } oe)
            {
                var end = new Vector3(sp.x, oe.y, sp.z);
                if (NavMesh.Raycast(oe, end, out var rh, NavMesh.AllAreas)) sb.Append($" walkableTo={Flat(rh.position, c.At):0.000}m(hit, area {rh.mask})");
                else sb.Append($" walkableTo=beyond sp (no hit; raycast end {P(rh.position)})");
            }
            else sb.Append(" oldEdge=none");
            TraceTemp24.L(sb.ToString());
        }

        /// <summary>D4's edge as first built: the line's point at the hole's radius and a centimetre (<paramref name="e"/>), on the mesh there,
        /// sampled within 5 cm; null when there is none.</summary>
        private Vector3? EdgeSampled(Carve c, Vector3 e)
        {
            var y = MeshY(WorldOrigin.WorldX(e.x), WorldOrigin.WorldZ(e.z), c.At.y);
            if (!NavMesh.SamplePosition(new Vector3(e.x, y, e.z), out var hit, 0.05f, NavMesh.AllAreas)) return null;
            return hit.position;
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
        /// getting up are not standing (the tests read it every frame: a standing body pushed or moved off its place).</summary>
        public (float Off, string Who) StandingOff()
        {
            var worst = 0f; string who = null;
            foreach (var (u, c) in _carves)
            {
                var b = BodyOf(u);
                if (b == null || !u.Alive || ViewOf(u) is { Grounded: true }) continue;
                var d = Flat(b.position, c.At);
                if (d > worst) { worst = d; who = u.C.Id; }
            }
            return (worst, who);
        }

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
