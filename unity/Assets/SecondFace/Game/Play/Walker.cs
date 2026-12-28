using System.Collections;
using SecondFace.Core.World;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.AI;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// The one the player walks for now (step 25): a person on a NavMeshAgent (a person's radius and height), sent where
    /// the player taps; walks, or jogs to a goal more than <see cref="JogBeyond"/> m off. The locomotion controller's
    /// "Speed" follows the agent's real speed, so the captured walk and jog blend at the pace the feet move (their
    /// clips' own speeds are the blend's thresholds). Turns are the agent's, quick. The P4 player replaces it.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class Walker : MonoBehaviour, WorldOrigin.IRebase
    {
        /// <summary>The floating origin's rebase (§19.1): the walk's goal and the seat's stand point move with the world.</summary>
        public void OnRebase(Vector3 d) { if (Goal is { } g) Goal = g + d; _standAt += d; }   // (the way back onto the mesh is a difference: it stays)

        public const float WalkSpeed = 1.4f, JogSpeed = 3.2f, JogBeyond = 22f, SampleRadius = 4f;
        /// <summary>How fast the player's body gets up to pace and slows to a stop (m/s²), as the townsfolk's: at 10 it went
        /// from standing to a jog in 0.32 s, one step, and stopped as short; the clips' strides lagged the body by up to
        /// 1.2 m/s and a planted foot slid as the jog set off (W1) and floated as it stopped (W6, 2026-11-07). People take
        /// two or three steps to get up to a jog and to stop from one.</summary>
        public const float Acceleration = 6f;
        /// <summary>The controller's pickup (LocomotionBuild): played from 0.7 s in at 1.4 times, lowest at the clip's 2.3 s.</summary>
        public const float PickupFrom = 0.7f, PickupSpeed = 1.4f, PickupLowest = 2.3f;
        private static readonly int Pickup = Animator.StringToHash("pickup");
        private static readonly int Locomotion = Animator.StringToHash("Locomotion");
        private static readonly int SneakOn = Animator.StringToHash("Sneak");
        /// <summary>How long sitting down or getting up takes (the body moves and the motion blends over it).</summary>
        public const float SitTime = 0.6f;

        /// <summary>Sitting (on a chair, on the ground): the agent holds still and the body is placed by hand; any walk
        /// gets it up first.</summary>
        public bool Seated { get; private set; }
        private Vector3 _standAt, _aside;
        private Coroutine _seating;
        private SeatFit _fit;          // the chair or stool it sits on, from the first step round to it until it stands again
        private bool _rising;
        /// <summary>Getting up from a seat, or walking off its last hand's breadth back onto the mesh: a walk asked for now waits for the first.</summary>
        public bool Rising => _rising;
        /// <summary>How fast the body comes back over its agent after it stood up beside it (m/s): the feet step along.</summary>
        public const float AsidePace = 0.6f;
        /// <summary>Where it stands, or would stand up to while seated (what a save keeps).</summary>
        public Vector3 Footing => Seated || _rising ? _standAt : transform.position;

        /// <summary>In a sneak (P6.3): crouched, at the captured crouched walk's pace (<see cref="SneakSpeed"/>).</summary>
        public bool Sneaking { get; private set; }
        /// <summary>How fast it goes in a sneak, m/s (<see cref="Stealth.SneakPace"/>; the captured crouched walk's own unless told).</summary>
        public float SneakSpeed { get; private set; } = Stealth.SneakSpeed;

        public NavMeshAgent Agent { get; private set; }
        public Animator Animator { get; private set; }
        /// <summary>Where it was last sent (null when it has arrived or was never sent).</summary>
        public Vector3? Goal { get; private set; }
        /// <summary>The speed the legs are set to instead of the agent's, while something drives the body to a stop at a person's
        /// deceleration (a fight's move, <see cref="Arrival"/>); null: the agent's.</summary>
        public float? PaceSpeed { get; set; }
        /// <summary>(L1, ruled 2026-12-04) A fight's move steps the body and sets its legs in the same frame (<see cref="Townsperson.LegsByStep"/>):
        /// while it does, Update leaves the pace alone.</summary>
        public bool LegsByStep { get; set; }
        /// <summary>How long the locomotion's Speed is eased over behind the speed it is given (s: <see cref="SecondFace.Game.People.Pace.Set"/>'s own).</summary>
        public const float PaceDamp = 0.12f;

        /// <summary>Makes a walker from a person model with the locomotion controller, standing at a point.</summary>
        public static Walker Create(GameObject model, RuntimeAnimatorController locomotion, Vector3 at, float yaw, bool male)
        {
            var go = Instantiate(model, at, Quaternion.Euler(0, yaw, 0));
            go.name = "Walker";
            var agent = go.AddComponent<NavMeshAgent>();
            agent.radius = 0.3f; agent.height = 1.8f;
            agent.speed = WalkSpeed; agent.acceleration = Acceleration; agent.angularSpeed = 720f;
            agent.stoppingDistance = Stop; agent.autoBraking = true;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            var w = go.AddComponent<Walker>();
            w.Agent = agent;
            w.Animator = go.GetComponentInChildren<Animator>();
            if (w.Animator != null) Animate(w.Animator, locomotion, male);
            return w;
        }

        /// <summary>The player's body's animation as the game gives it: the locomotion controller without root motion, always
        /// animated (the player is always in view, and photo mode, portraits, the IK and a sit read the pose; culled, a body
        /// nothing has rendered yet keeps a stale pose), feet on the ground, gaze, arms clear of the body, hands at rest.
        /// The motion and posture gate (docs/PEOPLE_MOTION.md) makes the player's body with this.</summary>
        public static void Animate(Animator animator, RuntimeAnimatorController locomotion, bool male)
        {
            animator.runtimeAnimatorController = locomotion;
            // their sex's captures (the player keeps the walker's speeds whatever their sex: Pace's women's set reaches 1.4 m/s)
            SecondFace.Game.People.Pace.SetSex(animator, male);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.gameObject.AddComponent<SecondFace.Game.People.FootPlant>();
            animator.gameObject.AddComponent<SecondFace.Game.People.Gaze>();
            animator.gameObject.AddComponent<SecondFace.Game.People.ArmClearance>();
            animator.gameObject.AddComponent<SecondFace.Game.People.HandPose>();
            // (seated, the body turned back onto the sit's actor first in the frame)
            animator.gameObject.AddComponent<SecondFace.Game.People.SeatTurn>();
        }

        private void Awake()
        {
            Agent ??= GetComponent<NavMeshAgent>();
            Animator ??= GetComponentInChildren<Animator>();
        }

        /// <summary>How far short of a place a walk stops (m): the routine's (a tap's errand, a word's approach).</summary>
        public const float Stop = 0.15f;

        /// <summary>Sends it to the walkable point nearest a world point (false if there is none near).</summary>
        public bool GoTo(Vector3 point) => GoTo(point, Stop);

        /// <summary>The same, stopping <paramref name="stopping"/> short of it (a fight's move: 0, onto its spot). With <paramref name="path"/>
        /// false, readied the same way with no path (S3 (ii), ruled 2026-12-03 20:00Z: a fight's planned walk, whose plan is its only path;
        /// any path the agent had is dropped).</summary>
        public bool GoTo(Vector3 point, float stopping, bool path = true)
        {
            Agent.stoppingDistance = stopping;
            if (Seated) Stand();
            if (!Agent.isOnNavMesh && !Settle()) return false;
            if (!NavMesh.SamplePosition(point, out var hit, SampleRadius, NavMesh.AllAreas)) return false;
            Agent.speed = Sneaking ? SneakSpeed : Vector3.Distance(transform.position, hit.position) > JogBeyond ? JogSpeed : WalkSpeed;
            if (!path) Agent.ResetPath();
            else if (!Agent.SetDestination(hit.position)) return false;
            Goal = hit.position;
            return true;
        }

        /// <summary>Walks it in a direction while a stick or keys are held (<paramref name="amount"/> 0..1: a walk, a jog
        /// at full tilt), turning it that way; nothing held stops it. A tap's errand is dropped.</summary>
        public void Steer(Vector3 direction, float amount)
        {
            direction.y = 0f;
            if (amount < 0.15f || direction.sqrMagnitude < 1e-4f)
            {
                if (_steering && Agent.isOnNavMesh) { Agent.ResetPath(); Agent.velocity = Vector3.zero; }
                _steering = false;
                return;
            }
            if (Seated) Stand();
            if (_rising) return;   // (it is getting up: it walks once it stands)
            if (!Agent.isOnNavMesh && !Settle()) return;
            _steering = true;
            Goal = null;
            if (Agent.hasPath) Agent.ResetPath();
            var dir = direction.normalized;
            var top = Sneaking ? SneakSpeed : WalkSpeed;
            Agent.velocity = dir * (amount > 0.9f && !Sneaking ? JogSpeed : top * Mathf.Lerp(0.6f, 1f, Mathf.InverseLerp(0.15f, 0.9f, amount)));
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir, Vector3.up), Agent.angularSpeed * Time.deltaTime);
        }

        /// <summary>Goes into a sneak or out of it (P6.3): crouched and slow (at <paramref name="pace"/> m/s), or up and walking.</summary>
        public void Sneak(bool on, float pace = Stealth.SneakSpeed)
        {
            Sneaking = on; SneakSpeed = pace;
            if (Animator != null) Animator.SetBool(SneakOn, on);
            Agent.speed = on ? SneakSpeed : WalkSpeed;
        }

        /// <summary>Stops and stoops to pick something up (the controller's "pickup"; it straightens and goes back to
        /// standing by itself); the seconds until the hands are at the ground (0 without the motion).</summary>
        public float PickUp()
        {
            if (Agent.isOnNavMesh) { Agent.ResetPath(); Agent.velocity = Vector3.zero; }
            Goal = null;
            if (Animator == null || !Animator.HasState(0, Pickup)) return 0f;
            Animator.CrossFadeInFixedTime(Pickup, 0.2f, 0, PickupFrom);
            return (PickupLowest - PickupFrom) / PickupSpeed;
        }

        /// <summary>Sits (a state of the controller: "sit" on a chair, "sit_ground" on the ground) with the hips over
        /// <paramref name="seat"/> facing <paramref name="yaw"/>: it stops, the body moves there as the motion blends in,
        /// and it stays until <see cref="Stand"/> (a walk does it). Where it stood is where it gets up to.</summary>
        public void Sit(string state, Vector3 seat, float yaw)
        {
            if (Animator == null || !Animator.HasState(0, Animator.StringToHash(state))) return;
            if (Agent.isOnNavMesh) { Agent.ResetPath(); Agent.velocity = Vector3.zero; }
            Goal = null;
            _steering = false;
            if (!Seated && !_rising) _standAt = transform.position;
            Seated = true; _rising = false; _aside = Vector3.zero;
            // (on a chair or a stool the feet stay where they stand and the hips are let down: SeatFit has the body until it stands again)
            var fit = state == "sit_ground" ? null : SeatFit.Of(Animator);
            if (fit != null && fit.Can)
            {
                Agent.updatePosition = false; Agent.updateRotation = false;
                if (Agent.isOnNavMesh) Agent.isStopped = true;
                _fit = fit; fit.Sit(transform, state, seat, yaw);
                return;
            }
            Planting(false, state != "sit_ground");
            Agent.updatePosition = false;
            Agent.updateRotation = false;
            Animator.CrossFadeInFixedTime(state, SitTime * 0.8f, 0);
            Move(seat, Quaternion.Euler(0f, yaw, 0f));
        }

        /// <summary>Gets up where it sat down from and walks again.</summary>
        public void Stand()
        {
            if (!Seated) return;
            Seated = false;
            if (_fit != null) { _rising = true; _fit.Rise(); return; }   // (the rest once it stands: Up)
            if (_seating != null) StopCoroutine(_seating);
            _seating = null;
            if (Animator != null) Animator.CrossFadeInFixedTime(Locomotion, SitTime * 0.6f, 0);
            transform.position = _standAt;
            if (Agent.isOnNavMesh) Agent.Warp(_standAt);
            Agent.updatePosition = true;
            Agent.updateRotation = true;
            Planting(true, true);
        }

        /// <summary>It stands: the agent is put back where it came from and the body, a hand's breadth beside it, comes over it on its feet.</summary>
        private void Up()
        {
            _rising = false; _fit = null;
            var at = transform.position; var facing = transform.rotation; var goal = Goal;
            if (Agent.isOnNavMesh)
            {
                // (a warp drops the way it was given while it got up: a tap sends it on)
                if (Vector3.Distance(Agent.nextPosition, _standAt) > 0.05f) { Agent.Warp(_standAt); if (goal is { } g) Agent.SetDestination(g); }
                Agent.isStopped = false;
            }
            transform.SetPositionAndRotation(at, facing);
            _aside = at - _standAt; _aside.y = 0f;
            Agent.updateRotation = true;
            if (_aside.sqrMagnitude < 1e-4f) { _aside = Vector3.zero; Agent.updatePosition = true; }
        }

        /// <summary>Foot planting on or off: a seated body rests its feet where the capture put them (the humanoid IK is
        /// full-body: feet held to the floor in a sit pull the hips up off the seat). The arms' clearance stays on, on a chair and
        /// on a stool (V127, seat pick 4: docs/qa/picks/seat4.txt): with it off a hand or a forearm lay 1.2-3.9 cm in the body on
        /// 23 of 79 people, with it on nobody's, and no wrist goes further than 1 cm along the lap. On the ground it is off: there
        /// it cures as much, but takes wrists up to 9.5 cm away from the shins they rest on.</summary>
        private void Planting(bool on, bool arms)
        {
            var plant = Animator != null ? Animator.GetComponent<SecondFace.Game.People.FootPlant>() : null;
            if (plant != null) plant.enabled = on;
            var clear = Animator != null ? Animator.GetComponent<SecondFace.Game.People.ArmClearance>() : null;
            if (clear != null) clear.enabled = arms;
        }

        private void Move(Vector3 to, Quaternion facing)
        {
            if (_seating != null) StopCoroutine(_seating);
            _seating = StartCoroutine(Moving(to, facing));
        }

        private IEnumerator Moving(Vector3 to, Quaternion facing)
        {
            // (a sequence in flight that keeps Unity points across frames: the floating origin waits for it, §19.1)
            var hold = WorldOrigin.Hold("the walker sitting or standing", 30f);
            try { yield return MovingBody(to, facing); }
            finally { WorldOrigin.Release(hold); }
        }

        private IEnumerator MovingBody(Vector3 to, Quaternion facing)
        {
            var from = transform.position;
            var turn = transform.rotation;
            // unscaled: a camp stops time, and the walker still sits down by the fire
            for (var t = 0f; t < 1f; t += Time.unscaledDeltaTime / SitTime)
            {
                var k = Mathf.SmoothStep(0f, 1f, t);
                transform.SetPositionAndRotation(Vector3.Lerp(from, to, k), Quaternion.Slerp(turn, facing, k));
                yield return null;
            }
            transform.SetPositionAndRotation(to, facing);
            _seating = null;
        }

        /// <summary>A stick or keys are walking it.</summary>
        public bool Steering => _steering;
        private bool _steering;

        /// <summary>Puts it on the NavMesh under it once there is one (the mesh is built after it is set down).</summary>
        public bool Settle()
        {
            if (Combat.Holds(Agent)) return false;   // (a fight holds it off where it stands)
            if (Agent.isOnNavMesh) return true;
            if (!NavMesh.SamplePosition(transform.position, out var hit, SampleRadius, NavMesh.AllAreas)) return false;
            return Agent.Warp(hit.position);
        }

        private void Update()
        {
            if (Combat.Holds(Agent))
            {
                // (a fight holds its agent off: the legs ease to a stand, as on the agent's own zero speed)
                if (Animator != null && !LegsByStep) SecondFace.Game.People.Pace.Set(Animator, PaceSpeed ?? 0f, Sneaking, PaceDamp);   // (L1)
                return;
            }
            if (_rising && (_fit == null || _fit.At == SeatFit.Stage.None)) Up();
            if (_aside != Vector3.zero && !Seated)
            {
                _aside = Vector3.MoveTowards(_aside, Vector3.zero, AsidePace * Time.deltaTime);
                if (Agent.isOnNavMesh) transform.position = Agent.nextPosition + _aside;
                if (_aside == Vector3.zero) Agent.updatePosition = true;
            }
            if (!Agent.isOnNavMesh && !Seated && !_rising) Settle();
            if (Goal is { } g && Agent.isOnNavMesh && !Agent.pathPending && Agent.remainingDistance <= Agent.stoppingDistance + 0.05f) Goal = null;
            // (L1, ruled 2026-12-04) not while a fight's move steps the body: its step sets the legs in its own frame
            if (Animator != null && !LegsByStep)
            {
                SecondFace.Game.People.Pace.Set(Animator, PaceSpeed ?? Agent.velocity.magnitude, Sneaking, PaceDamp);
            }
        }
    }
}
