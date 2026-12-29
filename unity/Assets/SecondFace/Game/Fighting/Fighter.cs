using System.Collections;
using System.Linq;
using System.Collections.Generic;
using SecondFace.Core.Combat;
using SecondFace.Game.People;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.AI;

namespace SecondFace.Game.Fighting
{
    /// <summary>
    /// One person's body in a fight (COMBAT.md A1–A8): the weapon in the hand or on the body, the fight's Animator layers
    /// ("Combat", the whole body; "CombatArms", the weapon carried over the walk: both added to the people's own controller
    /// by Editor/Build/CombatAnimatorBuild.cs from Core <see cref="CombatMotion"/>), played by name, and what the clips cannot
    /// do themselves, each frame after them:
    /// <list type="bullet">
    /// <item>the hands on the weapon: the off hand on its <c>grip_off</c> by IK (the captured long-gun and club takes' mimed
    /// hands drift 5-27 cm apart); a pistol's aim by both hands on the line from the eyes to the target, on a captured
    /// stance; a one-handed slash along an arc on a captured hook's body; a long gun's wrist turned (at most 12°) so its
    /// muzzle points at the target; the fingers closed round each grip, fists in the guard;</item>
    /// <item>a procedural hit on every hit (a spring-damped turn of the spine, chest and head away from it, by where it
    /// struck and how hard), and a pistol's recoil;</item>
    /// <item>the feet on the ground while the fight's own stances play (the standing foot plant keeps quiet standing's
    /// stance, which a guard or a crouch is not: it gives way while the whole body is the fight's, as it does to a fall,
    /// and these feet keep the clip's stance on the ground under each foot, a planted foot held where it was put down);</item>
    /// <item>root motion where a clip's travel is applied (a get-up, a stumble, a step into a blow), through the body's
    /// agent so it keeps to the NavMesh.</item>
    /// </list>
    /// The other runtime systems stay on: the arms are still kept out of the body (<see cref="ArmClearance"/>, told the
    /// arms are holding something so it neither rests nor swings them), the hands' relaxed curl where no grip closes them,
    /// the gaze with each combat stance's own head limits (docs/PEOPLE_MOTION.md §2.7) while the fight's stance plays.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    [DefaultExecutionOrder(30)]   // after the foot plant (-20), the gaze (0), the hands (5) and the arms' clearance (10)
    public sealed class Fighter : MonoBehaviour, WorldOrigin.IRebase
    {
        /// <summary>The floating origin's rebase (§19.1): the aim's target and the feet's pins move with the world (the feet's: missed by
        /// stage 1's scan, which read no struct's members, MRC §19.3).</summary>
        public void OnRebase(Vector3 d)
        {
            _aimAt += d;   // (cleared or not: a gun on its way down still comes from where it aimed)
            Moved(ref _fl, d); Moved(ref _fr, d);
            _drawnAnkL += d; _drawnAnkR += d; _drawnBallL += Flat(d); _drawnBallR += Flat(d);
        }

        // (every place of a foot in the world: where it steps to and where its ball and its sole stood were missed until 2026-12-28)
        private static void Moved(ref Foot f, Vector3 d) { f.Pin += d; f.From += d; f.Was += d; f.To += d; f.CarryTo += d; f.BallAt += d; f.SoleAnk += d; }

        public CombatSet Set;
        public bool Female;
        /// <summary>The body that moves (the agent's transform; the animator may sit under it).</summary>
        public Transform Body;
        public string Who;

        private static readonly int ArmsId = Animator.StringToHash(CombatMotion.ArmsParam), CrouchId = Animator.StringToHash(CombatMotion.CrouchParam),
            RateId = Animator.StringToHash(CombatMotion.RateParam), SneakId = Animator.StringToHash("Sneak"), SneakRateId = Animator.StringToHash("SneakRate");
        private static readonly Dictionary<int, string> Names = new();

        private Animator _a;
        private int _full = -1, _armsLayer = -1;
        // the trunk's bones from the hips up (the spine, the chest, the upper chest: those the body has), for AimFix
        private Transform[] _trunk = new Transform[0];
        // the base layer's locomotion and its state without Foot IK for the fight's stance (CombatMotion.StanceBase)
        private int _loco, _stanceBase;
        private static readonly int StanceBaseId = Animator.StringToHash(CombatMotion.StanceBase), LocomotionId = Animator.StringToHash("Locomotion");
        private Hand _right, _left;
        private Transform _hips, _spine, _chest, _head, _upL, _loL, _footL, _upR, _loR, _footR, _toeL, _toeR;
        // the lowest bone of the trunk above the legs (the hit's lean starts there)
        private Transform _lean;
        private FootPlant _plant;
        private Gaze _gaze;
        private ArmClearance _clear;
        private NavMeshAgent _agent;
        private bool _plantWasOn = true, _pausedPlant;
        private Ambient _ambient;
        private bool _ambientWasOn = true, _pausedAmbient;
        private float _gazeYaw0 = 26f, _gazeRoll0 = 6f;
        private bool _hasSneak, _hasSneakRate;
        private Vector3 _chestFront;   // the chest's front in its own space (standing, at bind)
        private float _hipHeight = 0.935f;

        public bool Ready { get; private set; }
        public Animator Animator => _a;
        public Hand Right => _right;
        public Hand Left => _left;

        // ------------------------------------------------------------------------------------------- what is held

        public CombatMotion.Held Held { get; private set; }
        public Arms Arms => Held.Arms;
        private CombatSet.Weapon _w;
        private GameObject _weapon, _dropped, _thrown;
        private CombatMotion.Held _thrownHeld;
        /// <summary>The weapon now (null: fists, or dropped).</summary>
        public Transform Weapon => _weapon != null ? _weapon.transform : null;
        public CombatSet.Weapon WeaponData => _w;
        public bool InHand { get; private set; }
        private readonly Dictionary<Arms, (Transform Bone, Vector3 Pos, Quaternion Rot)> _holsters = new();

        // ------------------------------------------------------------------------------------------- the layers

        private float _fullW, _fullWant, _fullRate = 4f, _armsW, _armsWant, _armsRate = 4f;
        // a long gun held (LongGunStance): 1, eased over a ready's crossfade when the weapon is changed in the stance
        private float _gunW;
        // (walking off and stopping: the share of the stance the hips and the trunk stand in, two steps in coming; the layer's own at any other time)
        private float _standW;
        private bool _standSlow;
        private bool _thighsOnSpine;
        private StanceWidth _width;
        /// <summary>The whole-body state playing (or being crossfaded into) on the fight's layer.</summary>
        public string Current { get; private set; }

        /// <summary>The step mechanism's clip end (ruled 2026-12-02): a clip whose root the transform took (<see cref="Applying"/>) stopped
        /// applying it this frame. Gives the fighter, the state, and whether the walk took the body from it (a move's lead-in, which is not
        /// synced: the move's walk ends on the battle's goal). Raised once per play (a restart counts), in the fighter's LateUpdate.</summary>
        public static event System.Action<Fighter, string, bool> AppliedRootEnded;
        /// <summary>The step mechanism's clip start (ruled 2026-12-03): a play whose root the transform takes began (the fighter, the state,
        /// its clip), in the fighter's LateUpdate; the battle records the unit's logical place and facing then.</summary>
        public static event System.Action<Fighter, string, string> AppliedRootStarted;
        /// <summary>How the last applied play ended (read with <see cref="AppliedRootEnded"/>): the state's normalized time at its last
        /// applied frame, and what ended it (the state that took over, "restart", "walk", "layer", "animator").</summary>
        public float AppliedEndT { get; private set; }
        public string AppliedEndCause { get; private set; }
        private float _appliedT;
        /// <summary>(ruled 2026-12-03, P4) The applied play under way follows the clip's own data, never the animator's deltas: the body is
        /// put each frame at its anchor plus its window's path at the state's own normalized time (Core's <see cref="AppliedSteps"/>), turned by
        /// the anchor's facing and scaled from the clip's actor to this body (<see cref="AnchorScale"/>); a clip that turns turns the body by
        /// the path's turn. The anchor is the body's own place and yaw as the play begins, unless the battle gives its logical start then
        /// (<see cref="Anchor"/>, from <see cref="AppliedRootStarted"/>).</summary>
        public AppliedSteps.Step AnchorRow { get; private set; }
        /// <summary>The play's anchor (Unity's frame), its facing (degrees, Unity's Euler y) and the scale from the row's actor to this body:
        /// humanScale x the animator's lossy scale over the row's humanScale (P7).</summary>
        public Vector3 AnchorAt { get; private set; }
        public double AnchorFacing { get; private set; } = double.NaN;
        public float AnchorScale { get; private set; } = 1f;
        /// <summary>Who gave the anchor: "logic" (the battle), "body" (the body's own as the play began).</summary>
        public string AnchorBy { get; private set; }
        /// <summary>Applied plays whose clip has no path row (their root then taken from the animator's deltas, as before; counted, 0 expected).</summary>
        public static int AppliedNoRow { get; private set; }
        private bool _anchored;
        /// <summary>The agent turned off for an applied play (the body follows the clip; "the agent stays off for the play"), and whether the
        /// battle keeps it off past the play's end (its shift hands it back, <see cref="HandBackAgent"/>).</summary>
        public bool HoldsAgent => _agentHeld;
        private bool _agentHeld, _agentKept;
        /// <summary>The state whose clip's root the transform takes now (null: none; the standing judge skips such a body).</summary>
        public string Applying => _applied;
        /// <summary>(Q2, ruled 2026-12-03, the single funnel) A play whose root the transform takes (its clip applies its root and has a
        /// path row) has been asked and has not reached its row's cut (<see cref="AppliedSteps.Step.Cut"/>): true from the moment it is
        /// asked, applying or not yet, until its cut. A whole-body play asked meanwhile waits for the cut (<see cref="Play"/>). Played over
        /// before its cut, the body was left off the play's logical end (u50b: a next attack's aim cut a cover_down at t 0.011; u50b2: 3 cut
        /// short, one of them asked and not yet applying). Its time, not yet applying, is <see cref="Progress"/>'s: for a restart, the one
        /// new-instance read (<see cref="InstanceTime"/>, ruled 2026-12-03 17:45Z), never the outgoing instance.</summary>
        public bool BeforeCut => _rootAsked >= 0 && (_applied != null && _appliedPlay == _rootAsked ? _appliedT < _rootCut
            : _plays == _rootAsked && Progress(_rootState) < _rootCut);
        /// <summary>(Q2) A whole-body play waits for the root-applying play before it to reach its cut (s): past this it is played anyway,
        /// logged and counted (<see cref="DeferredAtBound"/>; a failure, the judge's).</summary>
        public const float DeferBound = 4f;
        /// <summary>(Q2) Whole-body plays deferred to a cut since the game began, the longest deferral (s), those played at the bound (0
        /// expected), those replaced by a later ask before their start, and those dropped (a walk, a fall or a get-up came first).</summary>
        public static int Deferrals { get; private set; }
        public static float DeferMax { get; private set; }
        public static int DeferredAtBound { get; private set; }
        public static int DeferReplaced { get; private set; }
        public static int DeferDropped { get; private set; }
        /// <summary>(Q2) A whole-body play asked is waiting for a cut: it has not started. A caller that times anything off a play it asked
        /// times it from the play's real start (<see cref="Started"/>; <see cref="Until"/> does).</summary>
        public bool Deferring => _queue.Any;
        /// <summary>(Q2) A play the battle ordered is waiting for its turn: the body has not shown yet what already happened to it.</summary>
        public bool OwesOrdered => _queue.HasOrdered;
        /// <summary>How many whole-body plays it has begun: who waits for a row of them sees by it that the row gets on.</summary>
        public int Begun => _plays;
        /// <summary>The battle's play the whole-body play now asked (or under way) is, null for one of the view's own.</summary>
        public AppliedPlay Ordered { get; private set; }
        /// <summary>Told each of the battle's plays that will not be played after all (a walk, a release or a get-up came first), and by what:
        /// whoever waits for it stops waiting. One listener, the fight's view of this body.</summary>
        public System.Action<AppliedPlay, string> Dropped;
        /// <summary>(Q2) Waits until no play asked is waiting for a cut (bounded: the funnel plays it at <see cref="DeferBound"/>).</summary>
        public IEnumerator Started()
        {
            for (var w = 0f; _queue.Any && w < DeferBound + 1f; w += Time.deltaTime) yield return null;
        }
        private int _rootAsked = -1; private double _rootCut; private string _rootState; private float _rootAskedAt;
        private readonly PlayQueue _queue = new();
        private string _applied;
        private int _appliedPlay, _plays;
        /// <summary>The weapon carried over the walk (the arms layer's state), null: none.</summary>
        public string Carrying { get; private set; }
        public float FullWeight => _fullW;
        public float ArmsWeight => _armsW;
        public bool Crouched { get; set; }
        /// <summary>Walking (the locomotion's legs; the weapon carried on the arms layer).</summary>
        public bool Moving { get; private set; }
        public float Rate { get; private set; } = 1f;

        // ------------------------------------------------------------------------------------------- the hands

        private float _offW, _pistolW, _arcW, _fixW, _fistW, _holdW;
        // the trunk's share of the aim's correction (AimFix): the held aim's alone, eased in with that state's own fade
        private float _trunkW;
        private Vector3 _aimAt;
        private bool _haveAim;
        /// <summary>The off hand's palm from its grip_off this frame (m; -1: not held), and the weapon's main grip from the
        /// palm (m), after everything (tests and the gate read them).</summary>
        public float OffError { get; private set; } = -1f;
        public float MainError { get; private set; } = -1f;

        // ------------------------------------------------------------------------------------------- facing

        /// <summary>A long gun's line against the body's front while a state holds it (degrees about up, + to the right):
        /// the captured stance blades the chest away from where the gun points, so a turn to face points the weapon, not the
        /// chest, at the target. Measured once on the game's own people (Core's <see cref="AimBlades"/>, ruled 2026-12-03: it was learnt the
        /// first time a body held the state, on whichever frame that was).</summary>
        public float Facing(string state) => (float)AimBlades.Of(state, Female);
        public bool KnowsFacing(string state) => AimBlades.Has(state, Female);

        // ------------------------------------------------------------------------------------------- springs

        private Vector3 _hitA, _hitV;   // degrees about the body's right (back +), up (twist), forward (roll)
        private float _hitHead = 0.2f, _hitChest = 0.6f, _hitSpine = 0.4f;
        private float _kick, _kickV;
        private float _recoil;
        private Transform _shoulderR;

        // ------------------------------------------------------------------------------------------- the feet

        private struct Foot { public bool Pinned, Stepping; public Vector3 Pin, From; public float T, TU, W, LiftH, LiftB, Lay, Pitch; public Vector3 Was; public bool HaveWas;
            public bool Hurry, Carry, HaveBall, HeelFirst, Leave, HaveTo; public Vector3 CarryTo, BallOff, To; public float CarryT0, CarryT1;
            public Vector3 BallAt, Loose; public bool HaveAt, Locked, Down, Freed; public float DownFrom, FreedFor, Clear;
            public Vector3 SoleAnk; public Quaternion SoleRot, SoleToe; public bool HaveSole;   // (feet pick 28: how it stood the frame before, Hold)
            public float Head, Head0, HeadClip, HeadDrawn, HeadRoot; public bool HaveHead, HeadPinned, HeadStepped, Keep; public float Stood; }   // (K1; R3; P1b': Leave, this frame's prediction, for traces; item 4: To)
        private Foot _fl, _fr;
        /// <summary>(W, 2026-12-26) The full layer is on its way back to a stance the body will not come to: a play has been let go this frame that the Animator takes
        /// at its next update (<see cref="Flush"/> comes before the feet), or one still waits for the play this is the way back from. A man who slips a blow and
        /// gives up: his hands-up stands where the slip left his feet, but the slip's own way back to the guard begins (0.97 of the clip) in the very frame the
        /// play is let go; the crossfade's carry set his right foot off for the guard, 17 cm back, and it then stepped 15 cm forward again.</summary>
        private bool Passing
        {
            get
            {
                if (_full < 0 || _a == null || !_a.IsInTransition(_full)) return false;
                if (_askedFull > Time.frameCount) return true;
                return _queue.Any && CombatMotion.State(_rootState) is { } root && _a.GetNextAnimatorStateInfo(_full).shortNameHash != Animator.StringToHash(root.AnimName(Female));
            }
        }
        private bool _turning;
        // each foot's sole in its bone's frame (the heel's and the ball's contact, from the bind with the feet flat; the body's
        // own mesh soles where BodySkin has them), and how far the hips are moved to put the soles on the ground
        private Vector3 _heelL, _ballL, _heelR, _ballR;
        // (b') each foot's toe tip in its toes' frame (BodySkin.SoleL[3]), where the skin has it
        private Vector3 _tipL, _tipR; private bool _haveTipL, _haveTipR;
        // (T3, ruled 2026-12-20) each foot's lowest point of its own skin (SoleSkin), which the feet ground by where the body has it
        private SoleSkin _soles;
        private float _sink;
        /// <summary>(K3, ruled 2026-12-04) Set on a frame the Animator wrote no bones (<see cref="BonesWritten"/>), cleared after the next
        /// frame's passes: on the first frame drawn again every eased state of the fighter's passes starts at its target, never easing from
        /// a value held through the cull (nothing was seen in between): the layers' weights (in Update, before the Animator writes), the
        /// sink and each pin's weight (Feet), the springs at rest (Springs), the hands' weights (Hands).</summary>
        private bool _drawnAgain;
        /// <summary>A planted foot the clip has moved this far from where it stands (a crossfade between two stances) steps there
        /// (m at a 0.935 m hip height); one the clip has moved more than <see cref="Replant"/> and then held still re-plants with a
        /// short step.</summary>
        public float StepReach = 0.07f, Replant = 0.025f, StepTime = 0.3f, StepLift = 0.05f;
        /// <summary>(K1 a, ruled 2026-12-04) The clip's own knees further apart than this (degrees) name the straighter one's foot the
        /// loaded one; nearer, the foot nearer under the hips is.</summary>
        public float LoadKnee = 6f;
        /// <summary>(K1 b (1), ruled 2026-12-04) A step hurried down (a foot past its reach waits on it: never both feet off the ground)
        /// takes no less than this share of <see cref="StepTime"/> (0.1 s). (H2 (a), ruled 2026-12-19) It keeps one clock for its arc and
        /// its travel and lands its whole travel, at the pace whose peak is <see cref="VSwing"/>, never slower than an unhurried step.</summary>
        public float HurryShare = 1f / 3f;
        /// <summary>(H2 (a), ruled 2026-12-19) The fastest a hurried step's foot travels (m/s, at its peak): the p99 peak horizontal ankle
        /// speed of the set's own reactive capture, the 13 swings of stagger_back_accad, stagger_cmu, stagger_fwd_cmu and
        /// stagger_spin_f_cmu (hit_* has none of 3 cm or more; p50 3.71, max 5.73 m/s): r75/reactive_swings.txt. A quick reactive step
        /// lands whole (Maki et al. 1999, IEEE Trans Rehabil Eng 7(1): compensatory swings of 85-165 ms with full foot placement).</summary>
        public float VSwing = 5.71f;
        /// <summary>(H2 (a)) The step's travel curve's peak slope (<see cref="Travel"/>: the least-jerk curve, whose peak is 1.875 x its mean, over
        /// the step's clock from PeelShare to 1 - PeelShare, 0.7 of it): the foot's peak speed is this x its travel / the step's time.</summary>
        private float TravelPeak => 1.875f / (1f - 2f * PeelShare);
        /// <summary>(H2 (b), ruled 2026-12-19) How far a held foot's heel rises onto its ball to reach its place (m), at the capture's
        /// heel-to-ball length <see cref="HeelBall"/> (the median of 454 flat feet) and so the same pitch for every foot (9.7 deg): the
        /// p99 heel height over its floor with the ball down (under 0.5 cm) and the ankle in its lowest half, over the 242 standing fight
        /// clips of the set's capture (10,315 frames), from the heel-raise survey (r75/py/heelcap.py). The owner allows the ball of the foot.</summary>
        public float HeelRaise = 0.0279f, HeelBall = 0.166f;
        /// <summary>(R3, ruled 2026-12-19) The share of a step's (or a carry's) time the heel peels before the ball leaves, and the first
        /// point down lands before the other: the foot travels only while both are off the floor (<see cref="Arcs"/>).</summary>
        public float PeelShare = 0.15f;
        // (K1 a) the clip's own knees and each ankle's flat distance from the hips, read at the actor's turn's entry; the loaded foot
        private Vector2 _clipKnees = new(float.NaN, float.NaN), _clipUnder;
        private bool _loadedL;
        // (P1b) when a foot was first predicted to leave its reach (Now; -1: none) and whether its step has been taken since
        private float _leaveSince = -1f; private bool _leaveDone;
        // (K1 b (2)) the full layer's crossfade the feet were last carried for
        private int _carriedFor;
        // (E, feet pick 18) the crossfade out of a crouch a woman's feet were last held for
        private int _upFor;
        private Vector3 _drawnAnkL, _drawnAnkR, _drawnBallL, _drawnBallR;   // (the ball: Hold)
        private int _drawnAt = -1;

        // ------------------------------------------------------------------------------------------- making one

        /// <summary>The fighter on a body's animator (made once; null: no humanoid, no combat layers, no set).</summary>
        public static Fighter Ensure(Animator a, CombatSet set, bool female, Transform body, string who)
        {
            if (a == null || !a.isHuman || set == null || !HasLayers(a)) return null;
            var f = a.GetComponent<Fighter>();
            if (f == null) f = a.gameObject.AddComponent<Fighter>();
            // (a new fight's view takes the body: the last fight's hand-back, still waiting on a get-up or a relax, stops here,
            // or it would let go of the new fight's stance when it finished)
            f.StopHandBack();
            f.Set = set; f.Female = female; f.Body = body != null ? body : a.transform; f.Who = who;
            f.Bind();
            return f;
        }

        /// <summary>The body's controller carries the fight's layers.</summary>
        public static bool HasLayers(Animator a) =>
            a != null && a.runtimeAnimatorController != null && a.GetLayerIndex(CombatMotion.FullLayer) >= 0 && a.GetLayerIndex(CombatMotion.ArmsLayer) >= 0;

        /// <summary>Reads the body as it stands now (the fight begins from the people's own idle: feet flat on the ground,
        /// arms down): the hands' palms, the ankles' height over their soles, the chest's front, where each holster sits.</summary>
        public void Bind()
        {
            _a = GetComponent<Animator>();
            if (_a == null || !_a.isHuman) { Ready = false; return; }
            if (Names.Count == 0) foreach (var s in CombatMotion.States) { Names[Animator.StringToHash(s.AnimName(false))] = s.Name; Names[Animator.StringToHash(s.AnimName(true))] = s.Name; }
            _full = _a.GetLayerIndex(CombatMotion.FullLayer);
            _armsLayer = _a.GetLayerIndex(CombatMotion.ArmsLayer);
            _stanceBase = _a.HasState(0, StanceBaseId) ? StanceBaseId : 0;
            _loco = _a.HasState(0, LocomotionId) ? LocomotionId : 0;
            _right = new Hand(_a, false); _left = new Hand(_a, true);
            _hips = _a.GetBoneTransform(HumanBodyBones.Hips);
            PoseBones();   // (PoseLost: before the first frame's own)
            // the body's skeleton (the fight clips' turns back onto their actors are baked per skeleton) and the component that
            // turns it first in the frame
            _skel = CombatSet.SkeletonKey(_a);
            var first = GetComponent<ClipTurnFirst>();
            if (first == null) first = gameObject.AddComponent<ClipTurnFirst>();
            first.Fighter = this;
            // RF after the turn onto the actor (-30), before every pass that plants or solves the legs (B107; a fighter made
            // without the people's foot plant gets it here)
            _width = GetComponent<StanceWidth>();
            if (_width == null) _width = gameObject.AddComponent<StanceWidth>();
            _spine = _a.GetBoneTransform(HumanBodyBones.Spine);
            _chest = _a.GetBoneTransform(HumanBodyBones.UpperChest) ?? _a.GetBoneTransform(HumanBodyBones.Chest) ?? _spine;
            _head = _a.GetBoneTransform(HumanBodyBones.Head);
            _shoulderR = _a.GetBoneTransform(HumanBodyBones.RightShoulder);
            _upL = _a.GetBoneTransform(HumanBodyBones.LeftUpperLeg); _loL = _a.GetBoneTransform(HumanBodyBones.LeftLowerLeg); _footL = _a.GetBoneTransform(HumanBodyBones.LeftFoot);
            _upR = _a.GetBoneTransform(HumanBodyBones.RightUpperLeg); _loR = _a.GetBoneTransform(HumanBodyBones.RightLowerLeg); _footR = _a.GetBoneTransform(HumanBodyBones.RightFoot);
            _toeL = _a.GetBoneTransform(HumanBodyBones.LeftToes); _toeR = _a.GetBoneTransform(HumanBodyBones.RightToes);   // (R3)
            // the trunk the fight's corrections turn: its bones above the legs. Biped's thighs hang from its Spine (Unity's
            // Spine bone, Bip01 Spine, not the Hips): turned after the feet were set, it swung both legs about it, the planted
            // feet 1.5-2.2 cm in a frame at every round of a long gun's aim (the correction taking a third of the recoil),
            // 88-135 cm/s (F4 in every aim, docs/COMBAT_ROOT_CAUSE.md 17)
            bool Carries(Transform b) => b != null && ((_upL != null && _upL.IsChildOf(b)) || (_upR != null && _upR.IsChildOf(b)));
            _trunk = new[] { _spine, _a.GetBoneTransform(HumanBodyBones.Chest), _a.GetBoneTransform(HumanBodyBones.UpperChest) }.Where(b => b != null && !Carries(b)).Distinct().ToArray();
            _lean = _trunk.Length > 0 ? _trunk[0] : null;
            _thighsOnSpine = Carries(_spine);
            _plant = GetComponent<FootPlant>();
            _ambient = GetComponent<Ambient>();
            _gaze = GetComponent<Gaze>();
            _clear = GetComponent<ArmClearance>();
            // (item 3b) the legs' half of the late pass, before the arms' clearance
            if (GetComponent<FighterLegs>() == null) gameObject.AddComponent<FighterLegs>();
            _agent = Body != null ? Body.GetComponent<NavMeshAgent>() : null;
            if (_gaze != null) { _gazeYaw0 = _gaze.MaxNeckYaw; _gazeRoll0 = _gaze.MaxRoll; }
            _hasSneak = _hasSneakRate = false;
            foreach (var p in _a.parameters) { if (p.nameHash == SneakId) _hasSneak = true; if (p.nameHash == SneakRateId) _hasSneakRate = true; }
            var ground = Body != null ? Body.position.y : transform.position.y;
            if (_hips != null) _hipHeight = Mathf.Max(0.5f, _hips.position.y - ground);
            if (_chest != null) _chestFront = Quaternion.Inverse(_chest.rotation) * Front;
            if (_footL != null && _footR != null)
            {
                SolePoints(_footL, _a.GetBoneTransform(HumanBodyBones.LeftToes), ground, out _heelL, out _ballL);
                SolePoints(_footR, _a.GetBoneTransform(HumanBodyBones.RightToes), ground, out _heelR, out _ballR);
                _haveTipL = _haveTipR = false;
                if (TryGetComponent<BodySkin>(out var skin))
                {
                    if (skin.SoleL is { Length: 4 }) { _heelL = skin.SoleL[0]; _ballL = skin.SoleL[2]; _tipL = skin.SoleL[3]; _haveTipL = true; }
                    if (skin.SoleR is { Length: 4 }) { _heelR = skin.SoleR[0]; _ballR = skin.SoleR[2]; _tipR = skin.SoleR[3]; _haveTipR = true; }
                }
                // (T3) the body's foot vertices; a body without them (or whose data does not match it: SoleSkin tells why) grounds by the
                // rigid points above. A Rocketbox person (built with their skin points) should have them: said as an error in the editor
                // and development builds (a test run with the fall-back fails), a warning in a release build; other rigs never carry them
                _soles = TryGetComponent<SoleSkin>(out var soles) ? soles : null;
                if (_soles == null && skin != null)
                {
                    var say = $"Fighter {name}: a Rocketbox person without SoleSkin; its feet ground by their rigid sole points";
                    if (Debug.isDebugBuild) Debug.LogError(say); else Debug.LogWarning(say);
                }
            }
            _fl = default; _fr = default; _sink = _fold = 0f; _leaveSince = -1f; _leaveDone = false;
            _holsters.Clear();
            foreach (var arms in new[] { Arms.Pistol, Arms.Rifle, Arms.Melee, Arms.Club2 })
                HolsterPlace(arms);
            Ready = _full >= 0 && _armsLayer >= 0 && _right.Ready && _left.Ready;
        }

        private Vector3 Front { get { var f = Body != null ? Body.forward : transform.forward; f.y = 0f; return f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward; } }
        private Vector3 RightAx => Vector3.Cross(Vector3.up, Front);

        /// <summary>Where a weapon held as <paramref name="arms"/> rides on this body (Core <see cref="CombatMotion.HolsterFor"/>,
        /// in the body's frame, scaled by its hips' height), as a place on its bone.</summary>
        private void HolsterPlace(Arms arms)
        {
            var h = CombatMotion.HolsterFor(new CombatMotion.Held("x", 1, arms));
            if (h.Hidden) return;
            var bone = _a.GetBoneTransform((HumanBodyBones)System.Enum.Parse(typeof(HumanBodyBones), h.Bone)) ?? _hips;
            if (bone == null) return;
            var k = _hipHeight / 0.935f;
            var frame = Quaternion.LookRotation(Front, Vector3.up);
            var at = bone.position + frame * Hand.V(h.At) * k;
            var rot = Quaternion.LookRotation(frame * Hand.V(h.Forward), frame * Hand.V(h.Up));
            _holsters[arms] = (bone, bone.InverseTransformPoint(at), Quaternion.Inverse(bone.rotation) * rot);
        }

        // ------------------------------------------------------------------------------------------- the weapon

        /// <summary>Takes up what <paramref name="held"/> says: the model in the hand (<paramref name="inHand"/>) or on the body.</summary>
        public void Equip(CombatMotion.Held held, bool inHand)
        {
            KeepOnBack(false);
            if (_weapon != null) Destroy(_weapon);
            _weapon = null; _w = null; InHand = false;
            Held = held;
            if (_a != null && _a.runtimeAnimatorController != null) _a.SetInteger(ArmsId, (int)held.Arms);
            if (!held.Shown || Set == null) return;
            _w = Set.WeaponOf(held.Model);
            if (_w?.Prefab == null) return;
            _weapon = Make(_w, held.Variant);
            if (inHand) Draw(); else Sheathe();
        }

        private GameObject Make(CombatSet.Weapon w, int variant)
        {
            // (the model laid in the weapon's own frame, the frame the grips, holsters and points are in: placed by its root
            // alone it lay a quarter turn off, CombatSet.Weapon.ModelRot)
            var go = w.Spawn("held_" + w.Id);
            foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
            if (variant == 2 && w.Paint1 != null && w.Paint2 != null && w.Paint2.Length > 0)
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                {
                    var mats = r.sharedMaterials;
                    for (var i = 0; i < mats.Length; i++)
                    {
                        var k = System.Array.IndexOf(w.Paint1, mats[i]);
                        if (k >= 0 && k < w.Paint2.Length && w.Paint2[k] != null) mats[i] = w.Paint2[k];
                    }
                    r.sharedMaterials = mats;
                }
            var layer = Body != null ? Body.gameObject.layer : gameObject.layer;
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            return go;
        }

        /// <summary>The weapon to the main hand (its grip on the palm, Core <see cref="CombatMotion.MainGrip"/>).</summary>
        public void Draw()
        {
            if (_weapon == null || _right == null || !_right.Ready) return;
            _weapon.SetActive(true);
            var g = CombatMotion.MainGrip(Held.Model);
            Attach(_weapon.transform, _right.Bone, _right.Centre, _right.Frame * Quaternion.Inverse(Quaternion.LookRotation(Hand.V(g.Across), Hand.V(g.Palm))));
            InHand = true;
        }

        /// <summary>The weapon to its holster or sling (A1: out of a fight); a thrown weapon goes in the pack (hidden).</summary>
        public void Sheathe()
        {
            if (_weapon == null) return;
            KeepOnBack(false);
            InHand = false;
            if (!_holsters.TryGetValue(Held.Arms, out var h) || h.Bone == null) { _weapon.SetActive(false); return; }
            _weapon.SetActive(true);
            Attach(_weapon.transform, h.Bone, h.Pos, h.Rot);
        }

        private const float OnBackFor = 0.5f;   // s, from the draw
        private Transform _backAt; private bool _onBack;
        /// <summary>Whether what is held is taken up into the ready after a throw: a long gun by both hands (docs/qa/picks/takeup4.txt), a two-handed club by the main hand, to which the off hand comes
        /// as the ready comes in (docs/qa/picks/takeup8.txt).</summary>
        private bool TakenUp => Held.Arms == Arms.Rifle || Held.Arms == Arms.Club2;
        /// <summary>
        /// (V114, take-up pick 4: docs/qa/picks/takeup4.txt) A long gun taken up after a throw belongs to the hand from the draw and is drawn on the back until the hand is up: the throwing hand is still down by the
        /// thigh then, and the gun hung from it through the hip.
        /// </summary>
        private void KeepOnBack(bool on)
        {
            if (on == _onBack || _weapon == null) return;
            if (on)
            {
                if (!_holsters.TryGetValue(Held.Arms, out var h) || h.Bone == null) return;
                if (_backAt == null) _backAt = new GameObject("on the back").transform;
                Attach(_backAt, h.Bone, h.Pos, h.Rot);
            }
            Transform from = on ? _weapon.transform : _backAt, to = on ? _backAt : _weapon.transform;
            while (from.childCount > 0) from.GetChild(0).SetParent(to, false);
            _onBack = on;
        }

        private static void Attach(Transform t, Transform bone, Vector3 localPos, Quaternion localRot)
        {
            t.SetParent(bone, false);
            t.localPosition = localPos;
            t.localRotation = localRot;
            var s = bone.lossyScale;
            t.localScale = new Vector3(1f / Mathf.Max(1e-4f, s.x), 1f / Mathf.Max(1e-4f, s.y), 1f / Mathf.Max(1e-4f, s.z));
        }

        /// <summary>The weapon dropped (a fall, hands up): it leaves the hand and falls where it is.</summary>
        public void Drop()
        {
            if (_weapon == null) return;
            KeepOnBack(false);
            var go = _weapon;
            _weapon = null; InHand = false;
            go.transform.SetParent(null, true);
            go.transform.localScale = Vector3.one;
            var box = go.AddComponent<BoxCollider>();
            var len = _w != null && _w.Length > 0.05f ? _w.Length : 0.4f;
            box.size = new Vector3(0.05f, 0.08f, len); box.center = new Vector3(0f, 0f, len * 0.4f);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 2.5f;
            rb.AddForce((Front * 0.6f + Vector3.up * 0.4f), ForceMode.VelocityChange);
            if (_dropped != null) Destroy(_dropped);
            _dropped = go;
        }

        /// <summary>Back in hand after a fall (the dropped one gone), or to the holster.</summary>
        public void PickUp(bool inHand)
        {
            if (_dropped != null) { Destroy(_dropped); _dropped = null; }
            if (_weapon == null) Equip(Held, inHand);
            else if (inHand) Draw(); else Sheathe();
        }

        /// <summary>A throw begins: the weapon to its sling, the thrown thing in the throwing hand.</summary>
        public void BeginThrow(CombatMotion.Held thrown)
        {
            if (InHand) Sheathe();
            if (_thrown != null) Destroy(_thrown);
            _thrownHeld = thrown;
            var w = Set != null ? Set.WeaponOf(thrown.Model) : null;
            if (w?.Prefab == null || _right == null || !_right.Ready) return;
            _thrown = Make(w, thrown.Variant);
            var g = CombatMotion.MainGrip(thrown.Model);
            Attach(_thrown.transform, _right.Bone, _right.Centre, _right.Frame * Quaternion.Inverse(Quaternion.LookRotation(Hand.V(g.Across), Hand.V(g.Palm))));
        }

        /// <summary>The thrown thing leaves the hand (the view flies it along its arc and does away with it).</summary>
        public Transform Release()
        {
            if (_thrown == null) return null;
            var t = _thrown.transform;
            t.SetParent(null, true);
            t.localScale = Vector3.one;
            _thrown = null;
            return t;
        }

        /// <summary>A throw over: the weapon back in hand.</summary>
        public void EndThrow(bool inHand)
        {
            if (_thrown != null) { Destroy(_thrown); _thrown = null; }
            if (inHand) Draw();
        }

        // ------------------------------------------------------------------------------------------- playing states

        /// <summary>Plays a state on its layer by name (Core <see cref="CombatMotion.States"/>), crossfading
        /// (<paramref name="fade"/> s; the state's own when null) and bringing its layer in: a whole-body state takes the body
        /// from the locomotion, a carry plays over the walk's legs.</summary>
        public bool Play(string state, float? fade = null, bool restart = false, float? from = null, AppliedPlay ordered = null)
        {
            var s = CombatMotion.State(state);
            if (!Ready || s == null || !Standstill.On(_a)) return false;
            if (s.Only == "m" && Female || s.Only == "f" && !Female) return false;
            // (Q2, ruled 2026-12-03, the single funnel) a whole-body play asked over a root-applying play before its cut waits for the cut,
            // played then (Flush, in LateUpdate); the battle's own plays each in their turn, one of the view's own only until the next ask
            // (PlayQueue)
            // (S1, ruled 2026-12-03 17:00Z) and while the body is bound (a root play still applying, or held for its shift); a root-applying play
            // also while a view's turn is under way (one writer at a time)
            var overTurn = s.Layer != CombatMotion.ArmsLayer && !Bound && TurnInProgress && RootRow(s, state, out _);
            // (nor past one that waits: the body comes free some frames' time before the flush, and an ask just then went first)
            if (s.Layer != CombatMotion.ArmsLayer && (Bound || overTurn || _queue.Any))
            {
                if (overTurn) TurnDeferrals++;
                if (_queue.Add(new PlayQueue.Ask(state, fade, restart, from, ordered, Now, Time.frameCount))) DeferReplaced++;
                return true;
            }
            return Issue(s, state, fade, restart, from, false, ordered);
        }

        /// <summary>(Q2) The play itself: its crossfade asked of the Animator (from a deferral, in LateUpdate: taken at its next update).</summary>
        private bool Issue(MotionState s, string state, float? fade, bool restart, float? from, bool late, AppliedPlay ordered)
        {
            if (!Ready || s == null || !Standstill.On(_a)) return false;
            var layer = s.Layer == CombatMotion.ArmsLayer ? _armsLayer : _full;
            var f = Mathf.Max(0f, fade ?? HitFade(s, from ?? s.From));
            _a.SetInteger(ArmsId, (int)Held.Arms);
            _a.SetBool(CrouchId, Crouched);
            if (!restart && Is(state) && s.Loop) { Bring(layer, f); return true; }
            var length = Set != null ? Set.Length(state, Female) : 1f;
            var same = layer == _full && SameState(s);
            // (the engine counts the offset in the state's own played time, which its speed and the fight's pace shorten: handed the take's seconds, the raise, played at 1.5, began at 0.63 of its
            // take and not at 0.42, a third of its way gone in one frame; docs/qa/picks/raise2.txt)
            var pace = Mathf.Max(0.01f, s.Speed * (Rate > 0.01f ? Rate : 1f));
            _a.CrossFadeInFixedTime(s.AnimName(Female), f, layer, (from ?? s.From) * length / pace);
            Bring(layer, f);
            if (layer == _full)
            {
                Current = state; _askedFull = late ? Time.frameCount + 1 : Time.frameCount; _plays++;
                // (S1, the restart fix) a play of the state the layer is in or crossfading into is a new instance: its time is read from it alone
                if (same) { _restartPlay = _plays; _restartT0 = from ?? s.From; _restartJudged = false; } else _restartPlay = -1;
                _rootAsked = RootRow(s, state, out _rootCut) ? _plays : -1; _rootState = state; _rootAskedAt = Now;
                Ordered = ordered;
            }
            else { Carrying = state; _askedArms = Time.frameCount; }
            return true;
        }

        /// <summary>A hit's fade behind a long gun, by how far the hips stand from its start now (<see cref="LongGunStance.HitFade"/>); any other
        /// play's: its own.</summary>
        private float HitFade(MotionState s, float at)
        {
            if (_gunW <= 0f || _fullW < 0.5f || LongGunStance.HitRise(s) <= 0.0 || Set == null || !HipLine(s, at, out var to)) return s.Fade;
            var info = _a.GetCurrentAnimatorStateInfo(_full);
            if (!HipLine(info, out var now)) return s.Fade;
            if (_a.IsInTransition(_full) && HipLine(_a.GetNextAnimatorStateInfo(_full), out var next))
                now += Mathf.DeltaAngle(now, next) * Mathf.Clamp01(_a.GetAnimatorTransitionInfo(_full).normalizedTime);
            return (float)LongGunStance.HitFade(s, Mathf.DeltaAngle(now, to));
        }

        private bool HipLine(AnimatorStateInfo info, out float deg)
        {
            deg = 0f;
            return Names.TryGetValue(info.shortNameHash, out var n) && HipLine(CombatMotion.State(n), info.loop ? info.normalizedTime - Mathf.Floor(info.normalizedTime) : Mathf.Clamp01(info.normalizedTime), out deg);
        }

        /// <summary>The way a state stands the hip joints' line at its normalized time (degrees about up in the root's frame, + clockwise from
        /// above), the turn behind a long gun on it; false: no hip joints baked.</summary>
        private bool HipLine(MotionState s, float t, out float deg)
        {
            deg = 0f;
            if (s == null || !Set.HipsOf(s.ClipFor(Female), _skel, t, out var l, out var r)) return false;
            LongGunStance.Of(s, Female, _thighsOnSpine, AimHips(), t, out var yaw, out var line, _turnIn);
            deg = Mathf.Atan2(-(r.z - l.z), r.x - l.x) * Mathf.Rad2Deg + (float)(yaw + line) * Smooth(_gunW);
            return true;
        }

        private int _restartPlay = -1; private float _restartT0; private bool _restartJudged;

        /// <summary>(S1) Whether the full layer is in this state, or crossfading into it, now.</summary>
        private bool SameState(MotionState s)
        {
            var h = Animator.StringToHash(s.AnimName(Female));
            if (_a.GetCurrentAnimatorStateInfo(_full).shortNameHash == h) return true;
            return _a.IsInTransition(_full) && _a.GetNextAnimatorStateInfo(_full).shortNameHash == h;
        }

        /// <summary>(Q2) Whether a whole-body state's clip applies its root and has a path row, and the row's cut.</summary>
        private bool RootRow(MotionState s, string state, out double cut)
        {
            cut = 0;
            var name = s?.ClipFor(Female);
            var clip = name != null ? CombatMotion.Clip(name) : null;
            if (s == null || s.InPlace) return false;   // (A2: played in place)
            if (clip == null || clip.XZ != RootXZ.Apply || !AppliedSteps.TryGet(name, state, out var row) || row == null) return false;
            cut = row.Cut; return true;
        }

        /// <summary>(Q2) The first of the plays that wait, played once the play before it is at its cut (or past the bound), in LateUpdate.</summary>
        private void Flush()
        {
            if (!_queue.Any) return;
            var first = _queue.First; var waited = _queue.Waited(Now);
            var before = BeforeCut;
            // (S1) released on the acknowledged shift: not before the cut, nor while the play still applies or the body is held; a root play not
            // while a view's turn is under way
            var ds = CombatMotion.State(first.State);
            var waits = Bound || (TurnInProgress && RootRow(ds, first.State, out _));
            if (waits && !before && _applied != null && !_bodyHeld) { GapFrames++; if (_gapCounted != first.Frame) { _gapCounted = first.Frame; GapDeferrals++; } }
            if (waits && waited < DeferBound) return;
            var d = _queue.Take(Now);
            Deferrals++; DeferMax = Mathf.Max(DeferMax, waited);
            var t = _applied != null && _appliedPlay == _rootAsked ? _appliedT : Progress(_rootState);
            if (waits) { DeferredAtBound++; Debug.LogWarning($"Fighter: {name}'s {d.State} deferred {waited:0.0} s over {_rootState}, {(before ? "not at its cut" : _bodyHeld ? "its body held for the shift" : _applied != null ? $"{_applied} still applying" : "a turn under way")} (t {t:0.000} of {_rootCut:0.000}): played at the bound (Q2, S1)"); _rootAsked = -1; }
            else Debug.Log($"Fighter: {name}'s {d.State} deferred {waited * 1000f:0} ms ({Time.frameCount - d.Frame} frames) over {_rootState}, played at t {t:0.000} of its cut {_rootCut:0.000} (Q2)");
            if (Issue(CombatMotion.State(d.State), d.State, d.Fade, d.Restart, d.From, true, d.Ordered)) return;
            Debug.LogWarning($"Fighter: {name}'s deferred {d.State} could not be played (Q2)");
            if (d.Ordered != null) Dropped?.Invoke(d.Ordered, "the fighter, which could not play it");
        }

        /// <summary>(Q2) The plays that wait dropped: a walk, a fall or a get-up came after them (as it would have taken the body from the play).
        /// Whoever ordered one is told.</summary>
        private void DropDeferred(string by)
        {
            if (!_queue.Any) return;
            foreach (var d in _queue.Clear())
            {
                DeferDropped++;
                Debug.Log($"Fighter: {name}'s deferred {d.State} dropped by {by}, {(Now - d.At) * 1000f:0} ms on (Q2)");
                if (d.Ordered != null) Dropped?.Invoke(d.Ordered, by);
            }
        }

        // the frame a crossfade was last asked on each layer (the Animator takes it at its next update)
        private int _askedFull = -1, _askedArms = -1;

        /// <summary>Plays a state at once, its first frame written now (after a fall: the get-up from where the body lies).</summary>
        public void PlayNow(string state)
        {
            var s = CombatMotion.State(state);
            if (!Ready || s == null) return;
            _a.SetInteger(ArmsId, (int)Held.Arms);
            _a.SetBool(CrouchId, Crouched);
            // (Q2) a get-up off the ragdoll plays at once: the fall has taken the body from any play; nothing deferred outlives it
            DropDeferred("PlayNow " + state);
            EndHold("a get-up");   // (S1)
            _a.Play(s.AnimName(Female), _full, s.From);
            _fullW = _fullWant = _standW = 1f; _standSlow = false; _armsW = _armsWant = 0f;
            _a.SetLayerWeight(_full, 1f); _a.SetLayerWeight(_armsLayer, 0f);
            Current = state; _plays++;
            _rootAsked = RootRow(s, state, out _rootCut) ? _plays : -1; _rootState = state; _rootAskedAt = Now;
            Ordered = null;
            _a.Update(0f);
        }

        /// <summary>A captured way down to the ground: it takes the body from any play, crossfaded, and nothing deferred outlives it.</summary>
        public bool GoDown(string state)
        {
            var s = CombatMotion.State(state);
            if (!Ready || s == null || !_a.HasState(_full, Animator.StringToHash(s.AnimName(Female)))) return false;
            DropDeferred("GoDown " + state); EndHold("a fall");
            return Issue(s, state, null, true, null, false, null);
        }

        private void Bring(int layer, float fade)
        {
            var rate = 1f / Mathf.Max(0.05f, fade);
            if (layer == _full) { _fullWant = 1f; _fullRate = rate; Moving = false; }
            else { _armsWant = 1f; _armsRate = rate; }
        }

        /// <summary>The fight's motion leaves the body to the locomotion (over <paramref name="fade"/> s).</summary>
        public void Release(float fade)
        {
            _fullWant = 0f; _armsWant = 0f;
            _fullRate = _armsRate = 1f / Mathf.Max(0.05f, fade);
            Moving = false;
            Current = null; Carrying = null;
            DropDeferred("the release"); _rootAsked = -1;   // (Q2)
            EndHold("a release (a fall or the fight's end)");   // (S1)
        }

        /// <summary>Setting off (the locomotion's legs, the weapon carried over them; crouched: the captured sneak) or
        /// stopping (the stance's state back on the whole body).</summary>
        public void Locomote(bool moving, bool crouched)
        {
            Crouched = crouched;
            if (moving)
            {
                if (Bound) { LetGo("walk"); EndHold("a walk"); }
                // (the walk needs its agent: one held off for an applied play comes back now, where the body is)
                if (_agentHeld) ReleaseAgent();
                DropDeferred("the walk"); _rootAsked = -1;   // (Q2) the walk takes the body from the play
                if (!Moving) _standSlow = true;
                Moving = true;
                _fullWant = 0f; _fullRate = 1f / 0.25f;
                var carry = CombatMotion.Carry(Held.Arms);
                if (carry != null && InHand) Play(carry); else { _armsWant = 0f; Carrying = null; }
                if (_hasSneak) _a.SetBool(SneakId, crouched);
            }
            else
            {
                if (Moving) _standSlow = true;
                Moving = false;
                if (_hasSneak) _a.SetBool(SneakId, false);
                _armsWant = 0f; _armsRate = 1f / 0.25f;
                Play(crouched ? CombatMotion.Cover(Held.Arms) : CombatMotion.Idle(Held.Arms), 0.25f);
            }
        }

        /// <summary>A turn in place: the stance gives the feet to the standing foot plant (which steps a body round) and takes
        /// them back after.</summary>
        public void Turning(bool on)
        {
            _turning = on;
            if (on && Bound) LetGo("turn");
            if (on) { _fullWant = 0f; _fullRate = 1f / 0.15f; }
            else if (!Moving && Current != null) { _fullWant = 1f; _fullRate = 1f / 0.2f; }
        }

        public void SetRate(float rate) { Rate = rate; if (_a != null && _a.runtimeAnimatorController != null) _a.SetFloat(RateId, rate); }

        /// <summary>Whether the whole-body (or carry) layer is in this state or crossfading into it: where the layer is going,
        /// never a state it is crossfading out of (that one is being left: a gun being lowered is not aimed, and a loop being
        /// left is crossfaded back into by <see cref="Play"/>, not kept). A crossfade asked this frame counts at once (the
        /// Animator takes it at its next update; until then its current state is the one being left).
        /// (Counting the state being left, a shot asked while the gun was being lowered found it "aimed", raised nothing and
        /// fired on the lowering gun, and asking for the hold again was ignored: CombatMotionPlayTests, 2026-11-17.)</summary>
        public bool Is(string state)
        {
            if (!Standstill.On(_a)) return false;
            var s = CombatMotion.State(state);
            if (s == null) return false;
            var arms = s.Layer == CombatMotion.ArmsLayer;
            var layer = arms ? _armsLayer : _full;
            if (layer < 0) return false;
            if ((arms ? _askedArms : _askedFull) >= Time.frameCount) return (arms ? Carrying : Current) == state;
            var info = _a.IsInTransition(layer) ? _a.GetNextAnimatorStateInfo(layer) : _a.GetCurrentAnimatorStateInfo(layer);
            return info.shortNameHash == Animator.StringToHash(s.AnimName(Female));
        }

        /// <summary>A state's normalized time now (its own layer's current state, or the one being crossfaded into); -1: not playing.</summary>
        public float Progress(string state)
        {
            if (!Standstill.On(_a)) return -1f;
            var s = CombatMotion.State(state);
            if (s == null) return -1f;
            var layer = s.Layer == CombatMotion.ArmsLayer ? _armsLayer : _full;
            if (layer < 0) return -1f;
            // (S1, ruled 2026-12-03 17:45Z) a restart of the whole-body state: its own instance only, its start until the Animator takes it
            if (layer == _full && Restarting(state)) return InstanceTime(state, _restartT0, -1f);
            var hash = Animator.StringToHash(s.AnimName(Female));
            if (_a.IsInTransition(layer))
            {
                var next = _a.GetNextAnimatorStateInfo(layer);
                if (next.shortNameHash == hash) return next.normalizedTime;
            }
            var cur = _a.GetCurrentAnimatorStateInfo(layer);
            return cur.shortNameHash == hash ? cur.normalizedTime : -1f;
        }

        /// <summary>Waits until a state reaches <paramref name="t"/> (normalized), or has been left, or
        /// <paramref name="timeout"/> s pass.</summary>
        public IEnumerator Until(string state, float t, float timeout)
        {
            // (Q2) from the play's real start: a play deferred to a cut has not begun
            if (_queue.Has(state)) yield return Started();
            var waited = 0f; var seen = false;
            while (waited < timeout)
            {
                var p = Progress(state);
                if (p >= 0f) seen = true;
                if (p >= t || (seen && p < 0f)) yield break;
                waited += Time.deltaTime;
                yield return null;
            }
        }
        /// <summary>The whole-body state's next (where the fight leaves it, Core <see cref="CombatMotion.Next"/>).</summary>
        public string After(string state) => CombatMotion.Next(CombatMotion.State(state), Held.Arms, Crouched);

        /// <summary>Where the weapon's aim and the head's look go (a point on the target's chest).</summary>
        public void AimAt(Vector3 at) { _aimAt = at; _haveAim = true; }
        public void ClearAim() => _haveAim = false;

        /// <summary>A shot's kick (a pistol's muzzle flips up and back, then settles; a long gun's chest jolt).</summary>
        public void Kick(float strength = 1f)
        {
            _kickV += KickImpulse * strength;
            // (the chest rocked back: 0.9° a pistol's shot, 1.8° a long gun's at their peaks, as the game has shown them; HitLook)
            _hitV += new Vector3(60f, 0f, 0f) * (strength * (Held.Arms == Arms.Rifle ? 1.4f : 0.7f) * HitLook);
        }

        /// <summary>A long gun's round (A3): the chest kicked back <paramref name="degrees"/> in the frame it fires and settling
        /// over about 0.25 s, the head counter-turned to keep the eye on the sights, the stock's shoulder pushed back (the
        /// recoil authored for combat v3's shots, played on the hold itself: the shots were the other actor's takes, CMU 79 on
        /// 80's hold, and every shot crossfaded the feet between two stances 9 cm apart).</summary>
        public void Recoil(float degrees) => _recoil += Mathf.Max(0f, degrees);
        /// <summary>The chest's kick now (degrees; tests read it).</summary>
        public float RecoilNow => _recoil;

        /// <summary>Struck (A5): the spine, chest and head turned away from where it came from, by where it struck and how
        /// hard (a graze, a hit, a crit; a miss flinches), springing back (A5's procedural directional hit, README v3 §2).</summary>
        public void Hit(Vector3 from, string zone, string kind)
        {
            var size = kind == "crit" ? 16f : kind == "graze" ? 5f : kind == "miss" ? 3f : 10f;
            var away = (Body != null ? Body.position : transform.position) - from; away.y = 0f;
            if (away.sqrMagnitude < 1e-6f) away = -Front;
            away.Normalize();
            var local = Quaternion.Inverse(Quaternion.LookRotation(Front, Vector3.up)) * away;
            var legs = zone != null && zone.StartsWith("leg");
            var head = zone == "head" || zone == "eyes";
            _hitHead = head ? 1.0f : 0.2f; _hitChest = head ? 0.25f : 0.6f; _hitSpine = legs ? 0.6f : 0.4f;
            // pushed back (-z) leans back, pushed sideways rolls and twists away; a leg buckles forward
            var push = new Vector3(-local.z * (legs ? -0.7f : 1f), -local.x * 0.6f, -local.x * 0.5f) * size;
            // (an impulse of ω0 · size / 0.6, its first swing peaking at 0.74 of the size, as the game has shown it: HitLook)
            _hitV += push * (HitOmega / 0.6f * HitLook);
        }

        public const float HitOmega = 2f * Mathf.PI * 3.2f, HitDamp = 0.45f, KickOmega = 28f, KickDamp = 0.6f;

        // The two springs were stepped explicitly (v += a dt, then x += v dt), which over-damped them at 60 fps and grew without
        // bound on frames over 40 ms (the kick) or 64 ms (the hit); they are stepped exactly now (Spring), and their impulses are
        // scaled so that the exact motion peaks where the explicit step at 60 fps did: the look the game has shown and been
        // reviewed in is kept, the fix is for stability, not a change of motion (2026-11-28; KnockTests on 71ce5403, a pistol's
        // kick at NaN on 85 ms frames; CombatMotionPlayTests.TheRecoilAndHitSpringsHoldAtAnyFrameTime). A hit reaction's size
        // set from a real source would be a decision of its own.

        /// <summary>A shot's kick (deg/s into the kick spring): 520 under the explicit step at 60 fps peaked at 4.66°, and the
        /// spring's exact motion from 520 peaks at 9.26° (41 ms after the shot), so 520 × 4.66 / 9.26 = 261.6 peaks at 4.66° at
        /// every frame rate.</summary>
        public const float KickImpulse = 261.6f;

        /// <summary>The share of the hit spring's impulses that keeps their peaks where the explicit step at 60 fps put them:
        /// from rest, an impulse of ω0 · size / 0.6 peaked at 7.089° there for a size of 10, and the spring's exact motion from it
        /// peaks at 9.555° (62 ms after the blow), so 7.089 / 9.555 = 0.7419 (a hit's and a shot's chest rock alike).</summary>
        public const float HitLook = 0.7419f;

        /// <summary>A damped spring, x'' = -w² x - 2 z w x' with z under 1, stepped exactly over <paramref name="dt"/> (its closed
        /// form from the state now): the same motion at any frame rate, and stable at any step.</summary>
        public static void Spring(ref float x, ref float v, float w, float z, float dt)
        {
            if (dt <= 0f) return;
            var wd = w * Mathf.Sqrt(1f - z * z);
            var e = Mathf.Exp(-z * w * dt); var c = Mathf.Cos(wd * dt); var s = Mathf.Sin(wd * dt);
            var x1 = e * (x * c + (v + z * w * x) / wd * s);
            var v1 = e * (v * c - (z * w * v + w * w * x) / wd * s);
            x = x1; v = v1;
        }

        /// <summary>The chest's front against up (1 lying face up, -1 face down): which get-up a fallen body needs.</summary>
        public float FrontUp() => _chest != null && _chestFront.sqrMagnitude > 0.5f ? Vector3.Dot((_chest.rotation * _chestFront).normalized, Vector3.up) : 0f;

        // ------------------------------------------------------------------------------------------- the frame

        /// <summary>(item 6, ruled 2026-12-19) The fighter's own time (s, from 0, by the frames' steps; as ArmClearance's), which every time
        /// it keeps is read on (a carry's start and end, the deferred play, the root ask, the body's hold). On Time.time, a float whose size
        /// depends on how long the editor took to start, the same tree's carries ended a hair apart from run to run (1.5e-5 s at 235 s), and
        /// a threshold met within that hair fell a frame apart: a step's hurry in hit:rifle, all nine women, two picks of one tree (p72d5,
        /// p72d5r). Each frame's step is added once, by whichever reads it first in the frame, so a play asked before this Update reads
        /// the same time as one asked after it.</summary>
        private float Now { get { Tick(); return (float)_clock; } }
        private double _clock;
        private int _clockFrame = -1;
        private void Tick() { if (_clockFrame == Time.frameCount) return; _clockFrame = Time.frameCount; _clock += Time.deltaTime; }

        /// <summary>(club picks 13 and 16, docs/qa/picks/club13.txt, club16.txt) What a two-handed blow lands on stops it, and the body behind it: from the first frame of its way back
        /// to a stance the take plays on at the state's share of its speed (<see cref="MotionState.Stops"/>). Set anew every frame, for an order sets the rate; a way on
        /// to anything but a stance goes at its own pace.</summary>
        private void StopsAsItLands()
        {
            var share = 1f;
            if (_full >= 0)
            {
                var c = _a.GetCurrentAnimatorStateInfo(_full);
                if (Names.TryGetValue(c.shortNameHash, out var n) && CombatMotion.State(n) is { } s && s.Stops < 1f)
                {
                    var back = _a.IsInTransition(_full)
                        ? Names.TryGetValue(_a.GetNextAnimatorStateInfo(_full).shortNameHash, out var next) && CombatMotion.State(next) is { Loop: true }
                        : c.normalizedTime + Time.deltaTime * s.Speed * Rate / Mathf.Max(0.01f, Set != null ? Set.Length(n, Female) : 1f) >= s.Cut;   // (it begins within this frame)
                    if (back) share = s.Stops;
                }
            }
            if (share < 1f || _stopped) _a.SetFloat(RateId, Rate * share);
            _stopped = share < 1f;
        }
        private bool _stopped;

        private void Update()
        {
            Tick();
            if (!Ready || !Standstill.On(_a)) return;
            StopsAsItLands();
            if (_sheatheDue) { _sheatheDue = false; if (_fullWant < 0.5f) Sheathe(); }
            var dt = Time.deltaTime;
            if (_drawnAgain) { _fullW = _fullWant; _armsW = _armsWant; }   // (K3, L3) after a cull: the layers at their weights (no signal read at Update)
            _fullW = Mathf.MoveTowards(_fullW, _fullWant, _fullRate * dt);
            _armsW = Mathf.MoveTowards(_armsW, _armsWant, _armsRate * dt);
            var gun = LongGunStance.Holds(Held.Arms) ? 1f : 0f;
            _gunW = _drawnAgain || (_fullW <= 0.02f && _standW <= 0.02f) ? gun : Mathf.MoveTowards(_gunW, gun, dt / 0.35f);
            // (LongGunStance.TwoSteps: from a walk's start or end until the trunk has come round; a cull puts it there at once)
            if (_drawnAgain || _gunW <= 0f || Mathf.Approximately(_standW, _fullWant)) _standSlow = false;
            _standW = _standSlow ? Mathf.MoveTowards(_standW, _fullWant, dt * Rate / (float)LongGunStance.TwoSteps) : _fullW;
            _a.SetLayerWeight(_full, Smooth(_fullW));
            _a.SetLayerWeight(_armsLayer, Smooth(_armsW));
            _a.SetInteger(ArmsId, (int)Held.Arms);
            _a.SetBool(CrouchId, Crouched);
            // the standing foot plant keeps quiet standing's stance: it gives way while the fight's stance has the body
            var fightStance = !_turning && (_fullWant > 0.5f || _fullW > 0.5f);
            if (_plant != null)
            {
                // (held off every frame: a ragdoll's rise turns it back on when its blend ends)
                if (fightStance) { if (!_pausedPlant) { _plantWasOn = _plant.enabled; _pausedPlant = true; } if (_plant.enabled) _plant.enabled = false; }
                else if (_pausedPlant) { _plant.enabled = _plantWasOn; _pausedPlant = false; }
            }
            Base(fightStance);
            // a person in a fight makes no idle gestures (the ambient's waves and stretches wait until it is over)
            var fighting = _fullWant > 0.5f || _armsWant > 0.5f || Moving || _fullW > 0.02f || _armsW > 0.02f;
            if (_ambient != null)
            {
                if (fighting)
                {
                    if (!_pausedAmbient)
                    {
                        _ambientWasOn = _ambient.enabled; _pausedAmbient = true;
                        // (a gesture under way is ended as the ambient would end it: its layer back to none, weighing nothing)
                        var g = _a.GetLayerIndex(Ambient.GestureLayer);
                        if (g >= 0) { _a.CrossFadeInFixedTime(CombatMotion.None, 0.2f, g); _a.SetLayerWeight(g, 0f); }
                    }
                    if (_ambient.enabled) _ambient.enabled = false;
                }
                else if (_pausedAmbient) { _ambient.enabled = _ambientWasOn; _pausedAmbient = false; }
            }
            if (_clear != null) _clear.Holding = _fullW > 0.02f || _armsW > 0.02f;
            // the gaze holds the head within the stance's own limits (docs/PEOPLE_MOTION.md §2.7) while the stance plays
            if (_gaze != null)
            {
                var (yaw, roll) = _fullW > 0.5f ? HeadLimits(CombatMotion.State(Current)?.Gate) : (_gazeYaw0, _gazeRoll0);
                _gaze.MaxNeckYaw = yaw; _gaze.MaxRoll = roll;
                // (H1 aim_pistol, 2026-12-19) while the pistol's aim has the hands, the head looks along the sights the hands build
                // the gun on (PistolAim: the eyes to the target), at the aim's own weight: the sight point as seen from the head's
                // joint, so the face's line runs with the sights' (TC 3-22.9 para 6-21; the gaze holds it within its own limits)
                _gaze.Sight = _aimAt - EyeOffset; _gaze.SightWeight = _pistolW;
            }
            if (Moving && _hasSneakRate && Crouched && _agent != null)
                _a.SetFloat(SneakRateId, Mathf.Clamp(_agent.velocity.magnitude * Pace.SneakHip / (Mathf.Max(0.3f, _hipHeight) * Pace.SneakSpeed), 0f, 1.6f));
        }

        private static float Smooth(float w) => w * w * (3f - 2f * w);

        /// <summary>The gaze's limits on the head in each combat stance: real fighters' p98 (docs/qa/motion_calibration.md §7;
        /// the gate holds the same, HumanMotionGateTests), less a little: on the chest (yaw), to one side (roll).</summary>
        private (float Yaw, float Roll) HeadLimits(string gate) => gate switch
        {
            "guard" or "ready" => (53f, 18f),
            "strike" or "strike2" or "hit" or "throw" => (54f, 20f),
            "dodge" => (52f, 17f),
            "aim" => (31f, 16f),
            "crouch" or "rise" => (88f, 34f),
            _ => (_gazeYaw0, _gazeRoll0),
        };

        /// <summary>The state whose clip's root the transform takes now: the same test as <see cref="OnAnimatorMove"/>'s (the state's clip
        /// applied, the whole-body layer in, not walking), with the Animator running; null when none.</summary>
        private string AppliesRoot()
        {
            if (!Ready || !Standstill.On(_a)) return null;
            var s = CombatMotion.State(Current);
            if (s == null || s.InPlace || _fullW < 0.5f || Moving) return null;   // (A2: a play in place applies nothing)
            var clip = CombatMotion.Clip(s.ClipFor(Female));
            return clip != null && clip.XZ == RootXZ.Apply ? Current : null;
        }

        /// <summary>Raises <see cref="AppliedRootEnded"/> when the root stopped being applied for the play under way (another state, a
        /// restart, the layer let go, the walk, the Animator stopped), and starts following a new play.</summary>
        private void FollowApplied()
        {
            var now = AppliesRoot();
            if (_applied != null && (now != _applied || _plays != _appliedPlay))
            {
                var was = _applied; _applied = null; _anchored = false;
                AppliedEndT = _appliedT;
                // (A1, ruled 2026-12-03) the state that took over, named; "restart" only for the same state played again (another state's play
                // that applies no root was called a restart, u50d)
                AppliedEndCause = now != null && now != was ? now : _plays != _appliedPlay ? (now == was ? "restart" : Current ?? "none") : !Ready || !Standstill.On(_a) ? "animator"
                    : Moving ? "walk" : _fullW < 0.5f ? "layer" : Current ?? "none";
                if (AppliedEndCause == "layer") { LayerEnds++; Debug.LogWarning($"Fighter: {name}'s {was} cut by the layer letting go at t {AppliedEndT:0.000} (S1, 0 expected)"); }
                _agentKept = false;
                if (_appliedPlay == _rootAsked) _rootAsked = -1;   // (Q2)
                AppliedRootEnded?.Invoke(this, was, Moving);
                // (the agent held for the play comes back here unless the battle keeps it for its shift, or a play follows at once)
                if (_agentHeld && !_agentKept && now == null) ReleaseAgent();
            }
            if (now != null && _applied == null)
            {
                _applied = now; _appliedPlay = _plays; _appliedT = AppliedTime(now, 0f);
                if (_appliedPlay == _restartPlay) RestartsFollowed++;
                var clip = CombatMotion.State(now)?.ClipFor(Female);
                // (P4) anchored on the body as the play begins; the battle gives its logical start in the event below
                AnchorRow = AppliedSteps.TryGet(clip, now, out var row) ? row : null;
                if (AnchorRow == null) { AppliedNoRow++; Debug.LogWarning($"Fighter: {name} {now} ({clip}) applies its root with no path row: its root from the animator's deltas"); }
                AnchorScale = AnchorRow != null ? (float)(_a.humanScale * _a.transform.lossyScale.y / AnchorRow.HumanScale) : 1f;
                AnchorAt = Body != null ? Body.position : transform.position;
                AnchorFacing = Body != null ? Body.eulerAngles.y : transform.eulerAngles.y;
                AnchorBy = "body";
                _anchored = AnchorRow != null;
                // (the agent stays off for the play: the body follows the clip, never the agent)
                if (_anchored && _agent != null && _agent.enabled) { _agent.enabled = false; _agentHeld = true; }
                AppliedRootStarted?.Invoke(this, now, clip);
            }
            else if (_applied != null) _appliedT = AppliedTime(_applied, _appliedT);
            // (Q2) a root-applying play asked and never applied within the bound frees the funnel (logged)
            if (_rootAsked >= 0 && (_applied == null || _appliedPlay != _rootAsked) && Now - _rootAskedAt > DeferBound)
            {
                Debug.LogWarning($"Fighter: {name}'s {_rootState} asked {Now - _rootAskedAt:0.0} s ago never applied its root (Q2)");
                _rootAsked = -1;
            }
        }

        /// <summary>The battle's logical start for the play just begun (from <see cref="AppliedRootStarted"/>): its place (Unity's frame; the
        /// body's height is kept) and facing (degrees, Unity's Euler y).</summary>
        public void Anchor(Vector3 at, double facing)
        {
            if (!_anchored) return;
            AnchorAt = at; AnchorFacing = facing; AnchorBy = "logic";
        }

        /// <summary>(A1, Q1 ruled 2026-12-03 20:45Z) The play under way keeps the body where it stands: a root-applying play the battle did not
        /// order changes no logic, so it plays with its root held (as a play in place); from the battle's <see cref="AppliedRootStarted"/>.</summary>
        public void HoldRoot() { _heldRootPlay = _appliedPlay; }
        private int _heldRootPlay = -1;

        /// <summary>The battle keeps the agent off past the play's end (from <see cref="AppliedRootEnded"/>): its shift puts the body on its
        /// place first and hands the agent back (<see cref="HandBackAgent"/>).</summary>
        public void KeepBody(string state)
        {
            if (_agentHeld) _agentKept = true;
            // (S1, ruled 2026-12-03 17:00Z) the body held for the shift too: from here to HandBackBody nothing moves or turns it
            if (_bodyHeld) return;
            _bodyHeld = true; _heldAt = Now; _heldFrame = Time.frameCount; _heldFor = state; Holds++;
        }

        /// <summary>The battle's shift took the agent back (it is on, or the unit's carve holds it off): the fighter no longer holds it.</summary>
        public void HandBackAgent() { _agentHeld = false; _agentKept = false; }

        // ------------------------------------------------------------------------------------------- (S1) the body's hold
        /// <summary>(S1, ruled 2026-12-03 17:00Z) The battle keeps the body for its shift: from an applied play's end it keeps
        /// (<see cref="KeepBody"/>, from AppliedRootEnded) until its shift has put the body on its place (<see cref="HandBackBody"/>). While held
        /// nothing moves or turns the body: no whole-body play starts (the funnel defers it), OnAnimatorMove writes nothing, and the view's turn
        /// and walk wait. Ended by the shift, the fight's end, a fall or get-up, or at <see cref="DeferBound"/> (a failure, logged and counted).</summary>
        public bool BodyHeld => _bodyHeld;
        private bool _bodyHeld; private float _heldAt; private int _heldFrame; private string _heldFor;
        /// <summary>(S1) The body belongs to an applied play or to its shift: a root-applying play asked and not at its cut, a play still applying
        /// its root, or the hold. The one predicate every writer of the body but the battle's own waits on.</summary>
        public bool Bound => BeforeCut || _applied != null || _bodyHeld;
        /// <summary>On a slow way back (<see cref="MotionState.BackFor"/> over the usual <see cref="CombatMotion.Back"/>): the one-shot itself or its
        /// crossfade into the stance. A walk or a turn takes the whole layer away in 0.25 or 0.15 s, so begun now it would lift the body as
        /// fast as the short way back did; <see cref="AnimatedUnitView"/> starts them once she is up.</summary>
        public bool ComingBack
        {
            get
            {
                if (!Ready || _a == null || _full < 0) return false;
                var c = _a.GetCurrentAnimatorStateInfo(_full);
                if (!Names.TryGetValue(c.shortNameHash, out var n)) return false;
                var s = CombatMotion.State(n);
                return s != null && !s.Loop && s.BackFor(Female) > CombatMotion.Back;
            }
        }
        /// <summary>(S1) What binds the body now (logs).</summary>
        public string BoundWhy => BeforeCut ? $"{_rootState} before its cut" : _applied != null ? $"{_applied} applying" : _bodyHeld ? $"held for {_heldFor}'s shift"
            : _queue.Any ? $"{_queue.First.State} deferred{(_queue.Count > 1 ? $" and {_queue.Count - 1} behind it" : "")}" : "free";
        /// <summary>(S1) A view's turn under way (AnimatedUnitView.Turn, for its whole length): a root-applying play asked meanwhile waits for it
        /// (one writer of the body at a time).</summary>
        public bool TurnInProgress { get; set; }
        /// <summary>(S1) Holds since the game began, those let go at the bound (0 expected), the longest (frames, s), the lengths in frames (0..6,
        /// 7 and more), how each ended, and shifts that found a play applying on a held body (logged).</summary>
        public static int Holds { get; private set; }
        public static int HoldsAtBound { get; private set; }
        public static int HoldMaxFrames { get; private set; }
        public static float HoldMaxSecs { get; private set; }
        public static readonly int[] HoldHist = new int[8];
        public static readonly Dictionary<string, int> HoldEnds = new Dictionary<string, int>();
        public static int HeldApplyingAtShift { get; private set; }
        /// <summary>(S1, guard 3) The full layer let go (a turn's or a walk's) while the body was bound: logged as an error (0 expected).</summary>
        public static int LetGoBound { get; private set; }
        /// <summary>(S1) Root-applying plays asked while a view's turn was under way, deferred to its end.</summary>
        public static int TurnDeferrals { get; private set; }
        /// <summary>(S1, guard 2) Frames OnAnimatorMove wrote nothing on a held body whose state applies its root.</summary>
        public static int HeldMoveBlocked { get; private set; }
        /// <summary>(S1) Frames a deferred play waited past its play's cut for the play's end (the cut-to-end gap), and the deferrals that did.</summary>
        public static int GapFrames { get; private set; }
        public static int GapDeferrals { get; private set; }
        private int _gapCounted = -1;
        /// <summary>(S1, the restart fix) Plays of the state the layer was in, followed; and those whose first write jumped further than the clip's
        /// own path over the instance's frames plus one (a pop: 0 expected), the worst excess (mm).</summary>
        public static int RestartsFollowed { get; private set; }
        public static int RestartPops { get; private set; }
        public static float RestartWorstMm { get; private set; }
        /// <summary>(S1) Applied plays ended by the full layer letting go ("layer", 0 expected).</summary>
        public static int LayerEnds { get; private set; }

        /// <summary>(S1) The battle's shift has put the body on its place: the hold ends.</summary>
        public void HandBackBody()
        {
            if (_bodyHeld && _applied != null) { HeldApplyingAtShift++; Debug.LogWarning($"Fighter: {name} held for {_heldFor}'s shift has {_applied} applying at the shift (S1)"); }
            EndHold("shift");
        }

        private void EndHold(string by)
        {
            if (!_bodyHeld) return;
            _bodyHeld = false;
            var frames = Time.frameCount - _heldFrame; var secs = Now - _heldAt;
            HoldHist[Mathf.Clamp(frames, 0, HoldHist.Length - 1)]++;
            HoldMaxFrames = Mathf.Max(HoldMaxFrames, frames); HoldMaxSecs = Mathf.Max(HoldMaxSecs, secs);
            HoldEnds[by] = HoldEnds.TryGetValue(by, out var n) ? n + 1 : 1;
            if (by != "shift") Debug.Log($"Fighter: {name}'s hold for {_heldFor}'s shift ended by {by} after {frames} frames ({secs * 1000f:0} ms) (S1)");
        }

        private void HoldBound()
        {
            if (!_bodyHeld || Now - _heldAt <= DeferBound) return;
            HoldsAtBound++;
            Debug.LogWarning($"Fighter: {name} held {Now - _heldAt:0.0} s for {_heldFor}'s shift and never shifted: let go at the bound (S1)");
            EndHold("the bound");
        }

        /// <summary>(S1, guard 3) The full layer let go while the body is bound: never refused (ruled 17:1xZ), logged as an error and counted.</summary>
        private void LetGo(string by)
        {
            LetGoBound++;
            Debug.LogError($"Fighter: {name}'s full layer let go by the {by} while its body is bound ({(BeforeCut ? $"{_rootState} before its cut" : _applied != null ? $"{_applied} applying at t {_appliedT:0.000}" : $"held for {_heldFor}'s shift")}) (S1, guard 3)");
        }

        private void ReleaseAgent()
        {
            _agentHeld = false; _agentKept = false;
            if (_agent != null && !_agent.enabled && !SecondFace.Game.Play.Combat.Holds(_agent)) _agent.enabled = true;
        }

        /// <summary>Where the play's path puts the body at the state's normalized time <paramref name="t"/> (Unity's frame, the anchor's
        /// height) and its yaw (NaN: a clip that does not turn).</summary>
        public Vector3 PathAt(double t, out double yaw)
        {
            yaw = double.NaN;
            if (AnchorRow == null) return AnchorAt;
            AnchorRow.At(t, out var px, out var pz, out var py);
            double k = AnchorScale, a = AnchorFacing * (System.Math.PI / 180.0), c = System.Math.Cos(a), sn = System.Math.Sin(a), dx = px * k, dz = pz * k;
            if (AnchorRow.Turns) yaw = AnchorFacing + py;
            return new Vector3((float)(AnchorAt.x + dx * c + dz * sn), AnchorAt.y, (float)(AnchorAt.z - dx * sn + dz * c));
        }

        /// <summary>The applied state's normalized time now (its own, current or next in a crossfade; else as it last was).</summary>
        private float AppliedTime(string state, float was)
        {
            if (!Ready || !Standstill.On(_a) || _full < 0) return was;
            // (S1, ruled 2026-12-03 17:00Z, the restart fix) a new play of the same state: its own instance only, never the outgoing one (read
            // first, the outgoing instance gave the restart's first frame its t ~0.84, a 23.4 mm pop, r44b): as it starts until the Animator takes
            // it, then the state crossfaded into, then the current state once it is in
            if (_restartPlay >= 0 && _appliedPlay == _restartPlay && _applied == state) return InstanceTime(state, was, was);
            var cur = _a.GetCurrentAnimatorStateInfo(_full);
            if (Names.TryGetValue(cur.shortNameHash, out var c) && c == state) return cur.normalizedTime;
            if (_a.IsInTransition(_full))
            {
                var nx = _a.GetNextAnimatorStateInfo(_full);
                if (Names.TryGetValue(nx.shortNameHash, out var n) && n == state) return nx.normalizedTime;
            }
            return was;
        }

        /// <summary>(S1, ruled 2026-12-03 17:45Z (a)) The one new-instance read, shared by <see cref="AppliedTime"/> and <see cref="Progress"/>
        /// (so <see cref="BeforeCut"/>, the funnel's log, <see cref="Until"/> and the slash's arc): a new play of the state the full layer is in
        /// (a restart) is read from its own instance only, never the outgoing one. Not taken until the Animator has run in the frame it was
        /// asked for (<see cref="_animFrame"/>): a read in that frame before the Animator ran still saw the outgoing instance (r45a: rd_t3's
        /// rifle_lower asked late at f2600 and read at f2601 before the Animator, t 0.97 past its cut, so Bound read false and the aim's turn
        /// let the layer go): <paramref name="pending"/> until then; then the state crossfaded into, then the current state once it is in;
        /// <paramref name="none"/> if it is neither.</summary>
        private float InstanceTime(string state, float pending, float none)
        {
            if (Time.frameCount < _askedFull || (Time.frameCount == _askedFull && _animFrame != Time.frameCount)) return pending;
            if (_a.IsInTransition(_full))
            {
                var rn = _a.GetNextAnimatorStateInfo(_full);
                if (Names.TryGetValue(rn.shortNameHash, out var rs) && rs == state) return rn.normalizedTime;
            }
            var rc = _a.GetCurrentAnimatorStateInfo(_full);
            return Names.TryGetValue(rc.shortNameHash, out var rcs) && rcs == state ? rc.normalizedTime : none;
        }
        /// <summary>(S1) Whether the latest whole-body play is a restart of this state (its time from <see cref="InstanceTime"/> alone).</summary>
        private bool Restarting(string state) => _restartPlay >= 0 && _restartPlay == _plays && Current == state;
        /// <summary>(S1) The last frame the Animator ran for this body (set first in OnAnimatorMove and LateUpdate, both after its update).</summary>
        private int _animFrame = -1;

        private void OnAnimatorMove()
        {
            _animFrame = Time.frameCount;
            if (!Ready || _a == null) return;
            // (S1, guard 2) a body held for its shift: nothing written
            if (_bodyHeld)
            {
                var hs = CombatMotion.State(Current); var hc = hs != null ? CombatMotion.Clip(hs.ClipFor(Female)) : null;
                if (hc != null && hc.XZ == RootXZ.Apply && _fullW >= 0.5f && !Moving) HeldMoveBlocked++;
                return;
            }
            var s = CombatMotion.State(Current);
            if (s == null || s.InPlace || _fullW < 0.5f || Moving) return;   // (A2: a play in place: the body held on its place)
            if (_applied != null && _appliedPlay == _heldRootPlay) return;   // (A1, Q1: a root play the battle did not order: held)
            var clip = CombatMotion.Clip(s.ClipFor(Female));
            if (clip == null || clip.XZ != RootXZ.Apply) return;
            // (ruled 2026-12-03, P4) the body follows the clip's data: the play's anchor plus its path at the state's own time; the animator's
            // deltas are never taken (they carried the outgoing state's root through a crossfade and the agent clamped them at an edge)
            if (_applied != null)
            {
                if (_anchored && _applied == Current && _plays == _appliedPlay && Body != null)
                {
                    if (_agent != null && _agent.enabled) { _agent.enabled = false; _agentHeld = true; }
                    var tNow = AppliedTime(_applied, _appliedT);
                    var at = PathAt(tNow, out var yaw);
                    if (_appliedPlay == _restartPlay && !_restartJudged) JudgeRestart(tNow, at);
                    Body.position = new Vector3(at.x, Body.position.y, at.z);
                    if (!double.IsNaN(yaw)) Body.rotation = Quaternion.Euler(0f, (float)yaw, 0f);
                    return;
                }
                if (_anchored) return;
            }
            else if (AppliedSteps.TryGet(clip.Name, Current, out _)) return;   // (the play's first frame: it is anchored in this frame's LateUpdate; the path starts at 0)
            var d = _a.deltaPosition; d.y = 0f;
            if (d.sqrMagnitude > 0f)
            {
                if (_agent != null && _agent.enabled && _agent.isOnNavMesh) _agent.Move(d);
                else if (Body != null) Body.position += d;
            }
            if (clip.Turn && Body != null)
            {
                var yaw = _a.deltaRotation.eulerAngles.y;
                if (yaw > 180f) yaw -= 360f;
                Body.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * Body.rotation;
            }
        }

        /// <summary>(S1) A restart's first write: the body's jump against the clip's own path over the frames the new instance has run plus one
        /// (its speed and length from the Animator), logged; over it (0.5 mm) a pop.</summary>
        private void JudgeRestart(float tNow, Vector3 at)
        {
            _restartJudged = true;
            var jump = new Vector2(at.x - Body.position.x, at.z - Body.position.z).magnitude;
            var inT = _a.IsInTransition(_full);
            var info = inT ? _a.GetNextAnimatorStateInfo(_full) : _a.GetCurrentAnimatorStateInfo(_full);
            var k = Time.frameCount - _askedFull + 1;
            var dtN = info.length > 1e-4f ? Time.deltaTime * Mathf.Abs(info.speed * info.speedMultiplier) / info.length : 0f;
            var p0 = PathAt(_restartT0, out _); var p1 = PathAt(_restartT0 + (k + 1) * dtN, out _);
            var allowed = new Vector2(p1.x - p0.x, p1.z - p0.z).magnitude;
            var excess = (jump - allowed) * 1000f;
            if (excess > 0.5f) { RestartPops++; RestartWorstMm = Mathf.Max(RestartWorstMm, excess); }
            Debug.Log($"Fighter: {name}'s {_applied} restarted: first write f{Time.frameCount} at t {tNow:0.000} (from {_restartT0:0.000}, {k} frame(s) in, {dtN:0.0000}/frame), jumped {jump * 1000f:0.0} mm against the clip's {allowed * 1000f:0.0} mm{(excess > 0.5f ? " POP" : "")} (S1)");
        }

        /// <summary>
        /// The late pass's first half (item 3b, 2026-12-19), run by <see cref="FighterLegs"/> at order 8, before the arms' clearance
        /// batch (ClearanceSystem, 9): the play's bookkeeping and the legs (<see cref="Feet"/>: the hips' sink onto the ground and the
        /// legs' IK). The clearance reads the hips and thighs where this frame draws them; run at 30, after it, Feet moved them once
        /// the arms had been held off the clip's thighs (a crouch's arms pushed against thighs that were then lowered and turned,
        /// docs/MOTION_ROOT_CAUSE.md). The hit reactions, the hands and the ankles' record stay at 30 (<see cref="LateUpdate"/>).
        /// Once a frame; without a FighterLegs, LateUpdate runs it.
        /// </summary>
        internal void LegsPass()
        {
            if (_legsFrame == Time.frameCount) return;
            _legsFrame = Time.frameCount; _handsDue = false;
            if (Standstill.Holds(_a)) return;   // (no time passes: the pose last drawn stands, and what plays plays on after)
            _animFrame = Time.frameCount;
            OffError = -1f; MainError = -1f; ButtError = -1f; _aimHoldW = 0f;
            if (!Ready || !Standstill.On(_a)) { FollowApplied(); HoldBound(); Flush(); return; }
            var dt = Time.deltaTime;
            var info = _a.IsInTransition(_full) ? _a.GetNextAnimatorStateInfo(_full) : _a.GetCurrentAnimatorStateInfo(_full);
            if (_fullWant > 0.5f && Names.TryGetValue(info.shortNameHash, out var now)) Current = now;
            FollowApplied();
            HoldBound();
            Flush();
            if (_armsWant > 0.5f)
            {
                var ai = _a.IsInTransition(_armsLayer) ? _a.GetNextAnimatorStateInfo(_armsLayer) : _a.GetCurrentAnimatorStateInfo(_armsLayer);
                if (Names.TryGetValue(ai.shortNameHash, out var carry)) Carrying = carry;
            }
            // (H5, ruled 2026-12-04) the passes below correct the pose the Animator wrote this frame; on a frame it wrote none (its body out
            // of sight, its transforms' update culled) they are skipped and the feet's pins let go, so the first frame drawn again starts
            // from the Animator's own pose
            if (!BonesWritten) { CulledSkips++; _fl = default; _fr = default; _sink = _fold = 0f; _drawnAgain = true; return; }
            if (Drawn.Again(_a)) _drawnAgain = true;   // (L4) the first frame drawn again by the body's one signal (a frame unread counts as unseen)
            if (_pausedPlant && _fullW > 0.01f) Feet(Smooth(_fullW), dt, Pins(CombatMotion.State(Current)?.Gate));
            else { _fl = default; _fr = default; _sink = _fold = 0f; }
            _handsDue = true;
            // (item 3a, ruled 2026-12-19) the trunk's hit and recoil turns, then the holds' targets, before the clearance's batch (9):
            // it clears the clip's arms and solves the held ones against the trunk and legs this frame draws
            // (the shoulders as the clip has them, before a blow's spring turns the trunk: what the long gun's ready hold is built on)
            if (_right != null && _right.Ready) _clipShR = _right.Upper.position;
            if (_left != null && _left.Ready) _clipShL = _left.Upper.position;
            Springs(dt);
            HeldTargets(dt);
        }

        private int _legsFrame = -1;
        private bool _handsDue;
        private Vector3 _clipShR, _clipShL;

        /// <summary>The late pass's second half, at 30: the hit reactions, the hands, the ankles' record (the first half: <see cref="LegsPass"/>).</summary>
        private void LateUpdate()
        {
            LegsPass();
            if (!_handsDue) return;
            _handsDue = false;
            var dt = Time.deltaTime;
            Hands(dt);
            // (item 1) each ankle where this frame draws it (the last of the people's passes): a pin set next frame starts there
            if (_footL != null && _footR != null) { _drawnAnkL = _footL.position; _drawnAnkR = _footR.position; _drawnBallL = Flat(_footL.TransformPoint(_ballL)); _drawnBallR = Flat(_footR.TransformPoint(_ballR)); _drawnAt = Time.frameCount; }
            _drawnAgain = false;   // (K3)
            KeepPose();
        }

        // ------------------------------------------------------------------------------------------- the clip's actor

        private string _skel;

        /// <summary>A test seam (H2, ruled 2026-12-04): while a test switches it on, each fighter records the bend of its knees (degrees,
        /// left and right) in the pose the Animator itself output this frame, read at <see cref="TurnOntoTheActor"/>'s entry before any of
        /// the fighter's passes (the actor's turn, the feet, the springs, the hands). Off, nothing is read.</summary>
        public static bool RecordAnimatorKnees;
        /// <summary>The knees of the Animator's own pose (<see cref="RecordAnimatorKnees"/>; NaN until read) and the frame they were read in.</summary>
        public Vector2 AnimatorKnees { get; private set; } = new(float.NaN, float.NaN);
        public int AnimatorKneesFrame { get; private set; } = -1;
        private float KneeBend(bool left)
        {
            var u = left ? _upL : _upR; var l = left ? _loL : _loR; var f = left ? _footL : _footR;
            return u == null || l == null || f == null ? float.NaN : Vector3.Angle(l.position - u.position, f.position - l.position);
        }

        /// <summary>Whether the Animator wrote this body's bones this frame (H5, ruled 2026-12-04): not when it culls its transforms' update
        /// (any culling mode but AlwaysAnimate) and none of its renderers is visible. Then the bones keep the pose last drawn (Ragdoll's
        /// note), and a pass that corrects the pose corrects its own last correction again: the townsfolk's cower piled up (their hips
        /// -0.78..+1.30 m over their root, the body itself still, over 1260 culled frames; r55 G5). The body's one signal (<see cref="Drawn"/>,
        /// L3, ruled 2026-12-04), read only after the Animator's pass: at the actor's turn's entry and after (never at Update).</summary>
        public bool BonesWritten => Drawn.Written(_a);
        /// <summary>Frames on which the fighter's passes were skipped because the Animator wrote no bones (H5).</summary>
        public static int CulledSkips;

        /// <summary>Frames on which the Animator wrote a pose that is none (<see cref="PoseLost"/>): 0 expected.</summary>
        public static int LostPoses { get; private set; }

        /// <summary>The Animator's pose is at no number: seen twice, each time as a fight took a body, and traced the second time to the base's
        /// crossfade (<see cref="Base"/>), where it is mended; this is for a cause not yet met. What followed was: the hips' moves refused, the
        /// legs solved from nothing, and the arms' clearance reading its tables at the index such a number casts to (caught by the editor's
        /// bounds, which a phone's build has not). The hips are not lost alone: the Animator solves the whole body from them, and with only the
        /// hips put back other bones stood at no number to the end of the frame. So every bone it writes is put back as last drawn
        /// (<see cref="KeepPose"/>), the frame counts as one with no pose written (<see cref="Drawn.Lost"/>), and the state the Animator was in
        /// is said, with the bones, for whoever looks for the cause.</summary>
        private bool PoseLost()
        {
            if (_hips == null || _a == null || _poseOf == null || !BonesWritten) return false;
            var at = _hips.localPosition; var turn = _hips.localRotation;
            // (a number only when each of them is: the hips, and the end of each limb in the world, which every bone on the way to it moves)
            var sum = Sum(at, turn);
            foreach (var t in _ends) sum += Sum(t.position, Quaternion.identity);
            if (!float.IsNaN(sum) && !float.IsInfinity(sum)) return false;
            LostPoses++;
            var none = _poseOf.Concat(_restOf).Where(t => !Sound(t)).Select(t => t.name).ToList();
            string Layer(int l)
            {
                if (l < 0 || l >= _a.layerCount) return "none";
                var s = _a.GetCurrentAnimatorStateInfo(l); var n = _a.GetNextAnimatorStateInfo(l);
                return $"{s.shortNameHash} at {s.normalizedTime:0.000} of {s.length:0.000} s x{s.speed * s.speedMultiplier:0.00}, weight {_a.GetLayerWeight(l):0.000}"
                       + (_a.IsInTransition(l) ? $", to {n.shortNameHash} at {n.normalizedTime:0.000} of {n.length:0.000} s, {_a.GetAnimatorTransitionInfo(l).normalizedTime:0.000} through" : "");
            }
            Debug.LogWarning($"Fighter: {name}'s Animator wrote no pose ({none.Count} of {_poseOf.Length + _restOf.Length} bones at no number{(none.Count > 0 ? ": " + string.Join(", ", none.Take(3)) : "")}; hips {at}, turned {turn}; the body at {(Body != null ? Body.position : _a.transform.position)}): {(_kept ? "kept as last drawn" : "put as the avatar stands")}, the frame's passes left out; "
                + $"playing {Current ?? "nothing"}, frame {Time.frameCount}; base {Layer(0)}; whole body {Layer(_full)}; arms {Layer(_armsLayer)}");
            var stands = _kept ? null : _a.avatar.humanDescription.skeleton;
            for (var i = 0; i < _poseOf.Length; i++)
            {
                if (_kept) { _poseOf[i].SetLocalPositionAndRotation(_poseAt[i], _poseTurn[i]); continue; }
                var b = System.Array.FindIndex(stands, x => x.name == _poseOf[i].name);
                if (b >= 0) _poseOf[i].SetLocalPositionAndRotation(stands[b].position, stands[b].rotation);
            }
            for (var i = 0; i < _restOf.Length; i++) if (!Sound(_restOf[i])) _restOf[i].SetLocalPositionAndRotation(_restAt[i], _restTurn[i]);
            Drawn.Lost(_a);
            return true;
        }

        // the body as last drawn: each human bone and what stands between it and the body, with what the frame before is read into; the skin's
        // other bones (the face's, the twists') as the body was bound; and the ends of the limbs
        private Transform[] _poseOf, _restOf = System.Array.Empty<Transform>(), _ends;
        private Vector3[] _poseAt, _nextAt, _restAt; private Quaternion[] _poseTurn, _nextTurn, _restTurn; private bool _kept;

        private static float Sum(Vector3 p, Quaternion r) => p.x + p.y + p.z + r.x + r.y + r.z + r.w;
        private static bool Sound(Transform t)
        {
            t.GetLocalPositionAndRotation(out var p, out var r);
            var s = Sum(p, r);
            return !float.IsNaN(s) && !float.IsInfinity(s);
        }

        private void PoseBones()
        {
            Transform Of(HumanBodyBones b) => _a.GetBoneTransform(b);
            var human = new List<Transform>();
            for (var b = (HumanBodyBones)0; b < HumanBodyBones.LastBone; b++)
                for (var t = Of(b); t != null && t != _a.transform && !human.Contains(t); t = t.parent) human.Add(t);
            _poseOf = human.ToArray();
            _poseAt = new Vector3[_poseOf.Length]; _nextAt = new Vector3[_poseOf.Length];
            _poseTurn = new Quaternion[_poseOf.Length]; _nextTurn = new Quaternion[_poseOf.Length];
            _restOf = GetComponentsInChildren<SkinnedMeshRenderer>(true).SelectMany(r => r.bones).Where(t => t != null && t.IsChildOf(_a.transform) && t != _a.transform).Distinct().Except(human).Where(Sound).ToArray();
            _restAt = _restOf.Select(t => t.localPosition).ToArray(); _restTurn = _restOf.Select(t => t.localRotation).ToArray();
            _ends = new[]
            {
                Of(HumanBodyBones.Head),
                Of(HumanBodyBones.LeftMiddleDistal) ?? Of(HumanBodyBones.LeftHand), Of(HumanBodyBones.RightMiddleDistal) ?? Of(HumanBodyBones.RightHand),
                Of(HumanBodyBones.LeftToes) ?? Of(HumanBodyBones.LeftFoot), Of(HumanBodyBones.RightToes) ?? Of(HumanBodyBones.RightFoot),
            }.Where(t => t != null).ToArray();
            _kept = false;
            KeepPose();
        }

        /// <summary>The bones as this frame draws them, for <see cref="PoseLost"/> (some fifty turns and places read, once a frame).</summary>
        private void KeepPose()
        {
            if (_poseOf == null || _hips == null) return;
            var sum = 0f;
            for (var i = 0; i < _poseOf.Length; i++) { _poseOf[i].GetLocalPositionAndRotation(out var p, out var r); _nextAt[i] = p; _nextTurn[i] = r; sum += Sum(p, r); }
            if (float.IsNaN(sum) || float.IsInfinity(sum)) return;
            (_poseAt, _nextAt) = (_nextAt, _poseAt); (_poseTurn, _nextTurn) = (_nextTurn, _poseTurn); _kept = true;
        }

        /// <summary>The turn and shift put on the hips this frame (degrees, m in the world): tests read them.</summary>
        public float TurnAngle { get; private set; }
        public Vector3 TurnShift { get; private set; }
        /// <summary>The turn put on the hips this frame, in the body's root frame (identity: none), and the larger of the two
        /// thighs' (degrees).</summary>
        public Quaternion TurnRot { get; private set; } = Quaternion.identity;
        public Quaternion TurnThighL { get; private set; } = Quaternion.identity;
        public Quaternion TurnThighR { get; private set; } = Quaternion.identity;
        public float TurnThighs { get; private set; }
        /// <summary>The turn of the whole pose behind a long gun this frame (<see cref="LongGunStance"/>; degrees about up, + clockwise from
        /// above), and of the hip joints' line under the held chest.</summary>
        public float StandYaw { get; private set; }
        private float _standTurn = float.NaN;   // (last frame's, before the layer's weight; none: the stance was not there)
        public float StandHips { get; private set; }
        /// <summary>How far the hips came down for the legs' reach (m).</summary>
        public float StandDrop { get; private set; }
        /// <summary>By how much the hips' and the trunk's share of the stance is ahead of (+) or behind (-) the layer's: a walk's start and end.</summary>
        public float StandLate { get; private set; }

        /// <summary>
        /// The fight's whole-body clip on this body's skeleton, turned back onto its actor's pose (<see cref="CombatSet.ClipTurn"/>:
        /// on these Biped bodies the same human pose stands the whole skeleton turned 2-19° from the actor's, the planted feet 7-11
        /// cm apart in height where the actor's are level, docs/COMBAT_ROOT_CAUSE.md 19). The hips are turned and shifted by the
        /// clip's baked turn at its time, by the next state's across a crossfade (as the transition weighs them) and by the
        /// layer's weight, so it comes in and goes out with the clip. Run by <see cref="ClipTurnFirst"/> before every other
        /// system that reads the pose; nothing while the layer weighs nothing (the everyday states are left as they are).
        /// </summary>
        public void TurnOntoTheActor()
        {
            if (Standstill.Holds(_a)) return;   // (no time passes: as it was drawn)
            if (PoseLost()) return;
            // (K1 a) the clip's own pose, before any pass: its knees and each ankle's distance from under the hips
            _clipKnees = new Vector2(KneeBend(true), KneeBend(false));
            if (_hips != null && _footL != null && _footR != null)
                _clipUnder = new Vector2(Flat(_footL.position - _hips.position).magnitude, Flat(_footR.position - _hips.position).magnitude);
            if (RecordAnimatorKnees) { AnimatorKnees = _clipKnees; AnimatorKneesFrame = Time.frameCount; }
            TurnAngle = 0f; TurnShift = Vector3.zero; TurnRot = TurnThighL = TurnThighR = Quaternion.identity; TurnThighs = 0f; StandYaw = StandHips = StandLate = StandDrop = 0f;
            var turned = _standTurn; _standTurn = float.NaN;
            if (!BonesWritten) return;   // (H5: no pose written this frame to turn)
            if (!Ready || !Standstill.On(_a) || _hips == null || Set == null || _skel == null || _full < 0) return;
            var w = Smooth(_fullW);
            var late = Smooth(_standW) - w;   // (the hips and the trunk behind, or ahead of, the layer: a walk's start and end)
            if (w <= 0.001f && late <= 0.001f) return;
            TurnAfterTheFeet(Time.deltaTime);
            TurnOf(_a.GetCurrentAnimatorStateInfo(_full), out var hips, out var tl, out var tr, out var shift);
            StanceOf(_a.GetCurrentAnimatorStateInfo(_full), out var yaw, out var line);
            var own = Mathf.Abs(late) > 0.001f ? OwnHips(_a.GetCurrentAnimatorStateInfo(_full)) : 0f;
            if (_a.IsInTransition(_full))
            {
                TurnOf(_a.GetNextAnimatorStateInfo(_full), out var hn, out var ln, out var rn, out var sn);
                StanceOf(_a.GetNextAnimatorStateInfo(_full), out var yn, out var jn);
                var k = Mathf.Clamp01(_a.GetAnimatorTransitionInfo(_full).normalizedTime);
                yaw = Mathf.Lerp(yaw, yn, k); line = Mathf.Lerp(line, jn, k);
                if (Mathf.Abs(late) > 0.001f) own = Mathf.Lerp(own, OwnHips(_a.GetNextAnimatorStateInfo(_full)), k);
                hips = Quaternion.Slerp(hips, hn, k); tl = Quaternion.Slerp(tl, ln, k); tr = Quaternion.Slerp(tr, rn, k); shift = Vector3.Lerp(shift, sn, k);
            }
            // (at the rate its actor brings his hips back to the ready: a state that does not stand on the ready's feet is entered in 0.06-0.25 s)
            if (!float.IsNaN(turned)) yaw = Mathf.MoveTowards(turned, yaw, (float)LongGunStance.BackToReady * Time.deltaTime * Rate);
            _standTurn = yaw;
            hips = Quaternion.Slerp(Quaternion.identity, hips, w); tl = Quaternion.Slerp(Quaternion.identity, tl, w); tr = Quaternion.Slerp(Quaternion.identity, tr, w); shift *= w;
            var root = _a.transform;
            var rr = root.rotation; var ir = Quaternion.Inverse(rr);
            // (the hips first, every bone under them with it; then each thigh about its own joint)
            _hips.rotation = rr * hips * ir * _hips.rotation;
            float trunk = yaw * late, pelvis = (yaw + line + own) * late;
            yaw *= w; line *= w;
            if (_upL != null) _upL.rotation = rr * tl * ir * _upL.rotation;
            if (_upR != null) _upR.rotation = rr * tr * ir * _upR.rotation;
            var move = root.TransformVector(shift);
            _hips.position += move;
            // (behind a long gun, on the finished stance, its width first: the turn, and the hip joints' line put back on the actor's, over the
            // standing feet)
            if ((Mathf.Abs(yaw) > 0.001f || Mathf.Abs(line) > 0.001f) && _width != null && _width.isActiveAndEnabled) _width.Run();
            OverTheFeet(yaw + line, yaw, root.up);
            // (a walk's start and end: the hips and the trunk stand where two steps have brought them, the legs where the layer has: turned with
            // the whole pose, a walking foot would travel 11 degrees off the way the body goes and slide)
            if (Mathf.Abs(pelvis) > 0.001f && _chest != null && _upL != null && _upR != null)
            {
                var chest = _chest.rotation; var thL = _upL.rotation; var thR = _upR.rotation;
                _hips.rotation = Quaternion.AngleAxis(pelvis, root.up) * _hips.rotation;
                _chest.rotation = Quaternion.AngleAxis(trunk, root.up) * chest; _upL.rotation = thL; _upR.rotation = thR;
            }
            StandYaw = yaw; StandHips = line; StandLate = late;
            TurnAngle = Quaternion.Angle(Quaternion.identity, hips); TurnShift = move; TurnRot = hips; TurnThighL = tl; TurnThighR = tr;
            TurnThighs = Mathf.Max(Quaternion.Angle(Quaternion.identity, tl), Quaternion.Angle(Quaternion.identity, tr));
        }


        /// <summary>The hips turned <paramref name="pelvis"/> and the chest <paramref name="trunk"/> degrees about up over the feet where they
        /// stand: about the middle of the hip joints, each leg then solved onto its own ankle in its own bend, the feet's turn kept; the hips
        /// come down where a leg would else be drawn past the straightest it was (0.1 cm at most on the ready's stance).</summary>
        private void OverTheFeet(float pelvis, float trunk, Vector3 up)
        {
            if ((Mathf.Abs(pelvis) <= 0.001f && Mathf.Abs(trunk) <= 0.001f) || _chest == null || _upL == null || _upR == null || _loL == null || _loR == null || _footL == null || _footR == null) return;
            Vector3 aL = _footL.position, aR = _footR.position, mid = (_upL.position + _upR.position) * 0.5f;
            Quaternion fL = _footL.rotation, fR = _footR.rotation, tL = _upL.rotation, tR = _upR.rotation, chest = _chest.rotation;
            float sL = Vector3.Distance(_upL.position, aL), sR = Vector3.Distance(_upR.position, aR);
            _hips.rotation = Quaternion.AngleAxis(pelvis, up) * _hips.rotation;
            _hips.position += mid - (_upL.position + _upR.position) * 0.5f;
            _chest.rotation = Quaternion.AngleAxis(trunk, up) * chest;
            _upL.rotation = tL; _upR.rotation = tR;
            StandDrop = Mathf.Max(Down(_upL, _loL, _footL, aL, sL, up), Down(_upR, _loR, _footR, aR, sR, up));
            _hips.position -= up * StandDrop;
            TwoBone.Solve(_upL, _loL, _footL, aL, 1f, TwoBone.OwnBend(_upL, _loL, _footL, aL));
            TwoBone.Solve(_upR, _loR, _footR, aR, 1f, TwoBone.OwnBend(_upR, _loR, _footR, aR));
            _footL.rotation = fL; _footR.rotation = fR;
        }

        /// <summary>How far down a hip joint has to come for its leg, no longer than it <paramref name="was"/> (or all but straight), to reach its ankle (m).</summary>
        private static float Down(Transform hip, Transform knee, Transform foot, Vector3 ankle, float was, Vector3 up)
        {
            var most = Mathf.Max(was, 0.9995f * (Vector3.Distance(hip.position, knee.position) + Vector3.Distance(knee.position, foot.position)));
            var to = hip.position - ankle; var h = Vector3.Dot(to, up); var flat = (to - up * h).sqrMagnitude;
            return to.magnitude <= most ? 0f : Mathf.Max(0f, h - Mathf.Sqrt(Mathf.Max(0f, most * most - flat)));
        }

        /// <summary>The whole body pushed back <paramref name="by"/> (m) over its feet, which stand: each leg solved onto its own ankle in its own bend, the feet's
        /// turn kept, as in <see cref="OverTheFeet"/>.</summary>
        private void RockBack(float by)
        {
            if (by <= 1e-5f || _hips == null || _upL == null || _upR == null || _loL == null || _loR == null || _footL == null || _footR == null) return;
            Vector3 aL = _footL.position, aR = _footR.position; Quaternion fL = _footL.rotation, fR = _footR.rotation;
            float sL = Vector3.Distance(_upL.position, aL), sR = Vector3.Distance(_upR.position, aR);
            _hips.position -= Front * by;
            _hips.position -= Vector3.up * Mathf.Max(Down(_upL, _loL, _footL, aL, sL, Vector3.up), Down(_upR, _loR, _footR, aR, sR, Vector3.up));
            TwoBone.Solve(_upL, _loL, _footL, aL, 1f, TwoBone.OwnBend(_upL, _loL, _footL, aL));
            TwoBone.Solve(_upR, _loR, _footR, aR, 1f, TwoBone.OwnBend(_upR, _loR, _footR, aR));
            _footL.rotation = fL; _footR.rotation = fR;
        }

        // A long gun's kick, for each degree of it (author.py's model gave its size, 0.36 cm of the gun straight back; who takes it is from real shooters, docs/qa/picks/kick2.txt:
        // of a standing shooter's rifle going 10.0 cm back the body's own middle goes 7.6, and the line of the shoulders turns 5.2 degrees; nine shooters, ninety shots, J. R. Smith,
        // University of Cape Town, 1991)
        private const float KickBack = 0.0027f;       // m the whole body goes back over its feet
        private const float KickTurn = 0.185f;        // degrees the trunk turns about the vertical, the gun's side back
        private const float KickShoulder = 0.195f;    // degrees the gun's shoulder goes back on the chest: what is left

        /// <summary>This body's turn of the hips in the long gun's aim (<see cref="LongGunStance.HipsInTheAim"/>): from its own hip joints in the aim's
        /// clip, the median over the loop, once a set; none where the clip has none baked for this skeleton.</summary>
        private double AimHips()
        {
            if (Set == null) return 0.0;
            if (_aimHipsOf == Set) return _aimHips;
            _aimHipsOf = Set; _aimHips = 0.0;
            var clip = CombatMotion.State("rifle_aim").ClipFor(Female); var own = new List<float>();
            for (var i = 0; i < 101; i++) if (Set.HipsOf(clip, _skel, i / 101f, out var l, out var r)) own.Add(Mathf.Atan2(-(r.z - l.z), r.x - l.x) * Mathf.Rad2Deg);
            if (own.Count < 101) { Debug.LogWarning($"Fighter: {name}: no hip joints baked in {clip} for its skeleton: the aim's hips stay the clip's"); return 0.0; }
            own.Sort();
            return _aimHips = LongGunStance.HipsInTheAim(own[50], Female);
        }
        private CombatSet _aimHipsOf; private double _aimHips;

        /// <summary>The share of the ready's own turn that has come. Out of a state that stands on other feet (a throw, a kneel, a slip) the body
        /// comes round when both feet have been set down in the ready's places, not over a foot still to be moved: turned at once, it
        /// changed which foot stepped first out of a throw and stood 16 of the 25 women 1-2 cm too narrow between the two steps (docs/qa/picks/rifle17.txt).
        /// At the actor's own rate then (<see cref="LongGunStance.BackToReady"/>); at the latest <see cref="FeetLate"/> after the state it left.</summary>
        private void TurnAfterTheFeet(float dt)
        {
            if (_gunW <= 0f || _drawnAgain || _fullW <= 0.02f) { _turnIn = 1f; _turnWait = -1f; return; }
            if (Names.TryGetValue(_a.GetCurrentAnimatorStateInfo(_full).shortNameHash, out var name) && CombatMotion.State(name) is MotionState s && !LongGunStance.OnTheReadysFeet(s)) { _turnIn = 0f; _turnWait = Now; return; }
            if (_turnWait >= 0f)
            {
                if (_feetCame < Time.frameCount - 1 && Now - _turnWait < FeetLate) return;
                _turnWait = -1f;
            }
            _turnIn = Mathf.MoveTowards(_turnIn, 1f, (float)(LongGunStance.BackToReady / LongGunStance.Ready) * dt * Rate);
        }
        private const float FeetLate = 1.5f;   // s
        private float _turnIn = 1f, _turnWait = -1f; private int _feetCame = -9;

        /// <summary>The turn behind a long gun in a state now (<see cref="LongGunStance.Of"/>), by the share of the gun in hand.</summary>
        private void StanceOf(AnimatorStateInfo info, out float yaw, out float line)
        {
            yaw = line = 0f;
            if (_gunW <= 0f || !Names.TryGetValue(info.shortNameHash, out var name)) return;
            LongGunStance.Of(CombatMotion.State(name), Female, _thighsOnSpine, AimHips(), info.loop ? info.normalizedTime - Mathf.Floor(info.normalizedTime) : Mathf.Clamp01(info.normalizedTime), out var y, out var h, _turnIn);
            var g = Smooth(_gunW); yaw = (float)y * g; line = (float)h * g;
        }

        /// <summary>How far the ready's own clip stands its hip joints' line round (degrees about up, + clockwise from above; the trunk stands
        /// square in it); none for any other state, whose trunk goes with its hips and the layer.</summary>
        private float OwnHips(AnimatorStateInfo info)
        {
            if (_gunW <= 0f || !Names.TryGetValue(info.shortNameHash, out var name)) return 0f;
            var s = CombatMotion.State(name);
            if (s == null || s.Gate != "ready" || !Set.HipsOf(s.ClipFor(Female), _skel, info.normalizedTime - Mathf.Floor(info.normalizedTime), out var l, out var r)) return 0f;
            return Mathf.Atan2(-(r.z - l.z), r.x - l.x) * Mathf.Rad2Deg * Smooth(_gunW);
        }

        /// <summary>A clip's baked hip joints (<see cref="CombatSet.HipsOf"/>; the root's frame) where the turn behind a long gun puts them: about the
        /// middle of the two. (Its ankles stay where the clip has them.)</summary>
        private void Stood(MotionState s, float t, ref Vector3 left, ref Vector3 right)
        {
            if (_gunW <= 0f || s == null) return;
            LongGunStance.Of(s, Female, _thighsOnSpine, AimHips(), t, out var yaw, out var line, _turnIn);
            var mid = (left + right) * 0.5f; var h = Quaternion.AngleAxis((float)(yaw + line) * Smooth(_gunW), Vector3.up);
            left = mid + h * (left - mid); right = mid + h * (right - mid);
        }

        private void TurnOf(AnimatorStateInfo info, out Quaternion hips, out Quaternion thighL, out Quaternion thighR, out Vector3 shift)
        {
            hips = thighL = thighR = Quaternion.identity; shift = Vector3.zero;
            if (!Names.TryGetValue(info.shortNameHash, out var name)) return;
            var s = CombatMotion.State(name);
            if (s == null) return;
            var t = info.loop ? info.normalizedTime - Mathf.Floor(info.normalizedTime) : Mathf.Clamp01(info.normalizedTime);
            Set.TurnOf(s.ClipFor(Female), _skel, t, out hips, out thighL, out thighR, out shift);
        }

        /// <summary>
        /// Unity's Foot IK goes by the base layer's state, under every layer over it: the people's locomotion has it on, so
        /// the fight's clips, built without it, were played with it (the long gun aim's straight leg bent from the take's
        /// 7.2° to 17-21° on the bodies; on the base's "sit", which has none, 7.2°, 2026-11-18). While the fight's stance has
        /// the body the base plays its locomotion in <see cref="CombatMotion.StanceBase"/> (the same motion without Foot IK,
        /// at the same phase), and goes back as the stance gives the body up; a base in any other state (a sneak, a sit) is
        /// left as it is.
        /// </summary>
        private void Base(bool stance)
        {
            if (_stanceBase == 0 || _loco == 0 || _a.IsInTransition(0)) return;
            var info = _a.GetCurrentAnimatorStateInfo(0);
            var from = stance ? _loco : _stanceBase;
            if (info.shortNameHash != from) return;
            var phase = info.loop ? info.normalizedTime - Mathf.Floor(info.normalizedTime) : Mathf.Clamp01(info.normalizedTime);
            // (a body stopped dead from a walk stands with its cadence at 0 until its gait has eased out (Pace.Set), and a state whose speed is 0
            // is without end: its length infinite, the phase of it no time at all, and the state entered there at no number for as long as it
            // played, the whole body with it. A fight that took somebody in those frames lost them from the picture until it was over. The legs
            // stand still then: the state begins at its start, under the crossfade)
            var into = phase * info.length;
            _a.CrossFadeInFixedTime(stance ? _stanceBase : _loco, BaseFade, 0, into >= 0f && into < 1e4f ? into : 0f);
        }

        /// <summary>The base layer's crossfade into and out of <see cref="CombatMotion.StanceBase"/> (s): the fight's
        /// layer's own (<see cref="Locomote"/>'s 0.25 s), so Foot IK eases out as the stance comes in.</summary>
        public const float BaseFade = 0.25f;

        // ------------------------------------------------------------------------------------------- the feet

        internal float GroundAt(Vector3 at, float fallback)
        {
            if (Physics.Raycast(at + Vector3.up * 0.6f, Vector3.down, out var hit, 1.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && (Body == null || !hit.transform.IsChildOf(Body)))
                return hit.point.y;
            return fallback;
        }

        /// <summary>A foot's sole at rest, flat on the floor at <paramref name="floor"/> (as FootPlant reads it): the heel's
        /// contact a fifth of the foot's length behind the ankle, the ball's under the toe joint, in the foot bone's frame.</summary>
        private void SolePoints(Transform foot, Transform toe, float floor, out Vector3 heel, out Vector3 ball)
        {
            var ahead = toe != null ? toe.position - foot.position : Front * 0.14f; ahead.y = 0f;
            var len = Mathf.Max(0.08f, ahead.magnitude);
            var dir = ahead.sqrMagnitude > 1e-6f ? ahead.normalized : Front;
            var at = foot.position; at.y = floor;
            heel = foot.InverseTransformPoint(at - dir * (0.2f * len));
            ball = foot.InverseTransformPoint(at + dir * len);
        }

        /// <summary>The lower of a foot's heel and ball, in the world, now.</summary>
        private static float SoleLow(Transform foot, Vector3 heel, Vector3 ball) => Mathf.Min(foot.TransformPoint(heel).y, foot.TransformPoint(ball).y);

        /// <summary>Whether the fight's stance holds its planted feet against a slide (the gate's F4 sets: a stance stands still;
        /// a blow pivots and steps on its own feet, a hit or a throw is thrown about, a get-up draws its heels).</summary>
        private static bool Pins(string gate) => gate is "guard" or "ready" or "aim" or "aim_pistol" or "crouch" or "reload" or "yield";

        /// <summary>
        /// The fight's stance on the ground (docs/PEOPLE_MOTION.md F1, F4; the foot plant gives way to it):
        /// <list type="bullet">
        /// <item>Soles on the ground: the clips as retargeted leave both soles 2.5-4 cm over the floor on these bodies (F1 in
        /// every fight stance, 2026-11-17: the standing foot plant puts them down, and it is paused here), so the hips come down
        /// until the lower foot's lowest sole point meets its ground (or the higher one's, less 1.5 cm, on a slope), and a foot
        /// the clip has down (its sole within 3 cm of the other's) is set on its own ground by the leg; a foot the clip lifts is
        /// left as the clip has it. A foot the clip lifts, or the fight's feet carry or step, has no say in the hips (R1); with both
        /// feet so out (no foot on the ground), the hips hold where they are (R6).</item>
        /// <item>Planted feet (in the stances that stand: <see cref="Pins"/>): the clip's own planted foot creeping or swaying is
        /// followed (held at the place it came down, a straight standing knee bent 14-22° on a centimetre of the clip's sway: K1
        /// in the aim, 2026-11-17); a foot the clip slides fast (a crossfade between two stances: F4 130-208 cm/s going into
        /// cover and hands up) stays where it stands and steps to the new place once it is <see cref="StepReach"/> away, lifted on
        /// an arc, one foot at a time; one left more than <see cref="Replant"/> off when the clip is still steps there too. A foot the
        /// take's own record lifts within a step's time is not stepped: the take moves it (R4). One foot at a time counts the take's own
        /// lift: no step begins while the other foot is up, carried, stepped or lifted by its record (R6).</item>
        /// <item>The sole (R3): a held foot's sole lies flat on its ground, except where the take's own record rolls it off its stance
        /// or as far as its leg needs to reach (<see cref="Level"/>); a step or a carry peels the heel first, leaves the ball already
        /// travelling and lands heel first going forward, ball first otherwise (<see cref="Arcs"/>).</item>
        /// </list>
        /// </summary>
        private void Feet(float w, float dt, bool pin)
        {
            if (_footL == null || _footR == null || _hips == null || Body == null || dt <= 0f) return;
            // (stale pin, ruled 2026-12-20) a body set down somewhere else (a fast travel, a scripted placement, an undo, the gate's
            // driver) is seen here, once, before anything this frame reads a pin or a last place, by Place's own jump rule (Jumped): both
            // held feet are set down where they are, nothing steps or is carried, the last places are forgotten (no speed across the jump)
            // and the leave clock starts again, as on a first frame. Seen only in Place, after the frame's leave judgment had read the old
            // pins 29 m away, the reload's body set down for the carry's walk began a zero-length step (all 15, frame 12876, p72d6y1)
            if (Jumped(_fl, _footL.position) || Jumped(_fr, _footR.position))
            {
                if (_fl.Pinned) _fl.Pin = Flat(_footL.position);
                if (_fr.Pinned) _fr.Pin = Flat(_footR.position);
                _fl.Stepping = _fl.Carry = _fl.Hurry = false; _fr.Stepping = _fr.Carry = _fr.Hurry = false;
                _fl.HaveWas = _fr.HaveWas = false; _fl.HaveAt = _fr.HaveAt = false; _fl.Down = _fr.Down = false; _fl.HaveHead = _fr.HaveHead = false;
                _leaveSince = -1f; _leaveDone = false;
            }
            var root = Body.position.y;
            var gL = GroundAt(_footL.position, root); var gR = GroundAt(_footR.position, root);
            // (b', ruled 2026-12-19) the lowest of the heel, the ball and the toe tip turned with the toes (FootPlant.SoleOver's points): by the
            // heel and the ball alone, a foot the take pitches heel up (the guard's rear foot, guard_f_cmu's heel 1.3-1.8 cm over its ball)
            // was set with its ball point on the floor and the toes ahead of it below it (F1 p2 -0.42 BF02, -0.35 CF01, guard:melee, p72d6p)
            // (T3, ruled 2026-12-20) by each foot's own skin where the body has it (SoleSkin: the lowest of the foot's vertices, posed as the
            // renderer poses them): the rigid points stood over the real sole where a foot is turned, and put it under the floor (to -3.6 cm
            // in the dodge, a kneel's toe through it). For grounding only: the feet's step, roll and reach judgments keep the rigid points
            float eL, eR;
            if (_soles != null && _soles.Lowest(out var skinL, out var skinR)) { eL = skinL - gL; eR = skinR - gR; }
            else
            {
                eL = (_haveTipL && _toeL != null ? Mathf.Min(SoleLow(_footL, _heelL, _ballL), _toeL.TransformPoint(_tipL).y) : SoleLow(_footL, _heelL, _ballL)) - gL;
                eR = (_haveTipR && _toeR != null ? Mathf.Min(SoleLow(_footR, _heelR, _ballR), _toeR.TransformPoint(_tipR).y) : SoleLow(_footR, _heelR, _ballR)) - gR;
            }
            // the hips: the lower sole onto its ground (on a slope, the higher one's less 1.5 cm, so the downhill leg reaches)
            var lo = Mathf.Min(eL, eR); var hi = Mathf.Max(eL, eR);
            // a foot the clip's own record of its actor's contacts lifts (CombatSet.ClipFacts.DownL/DownR: a step, a duck's or a
            // blow's) sets nothing: taken as the "higher sole" it brought the hips down until it nearly met the floor, the standing
            // leg was drawn up through it and folded (a duck's 112° knee to 150°: Kb in the dodge, docs/COMBAT_ROOT_CAUSE.md 18), and
            // the lifted foot was set down. (The planted feet the bodies stood 7-11 cm apart in height where the actors stand them
            // level are the retarget's, put back before this by the clip's turn onto its actor, item 19; the rule that brought the
            // hips down for each planted leg's reach, item 17, folded the planted leg instead and is gone.)
            var liftL = RecordDown(true) == false; var liftR = RecordDown(false) == false;
            // (R1, ruled 2026-12-19) nor does a foot the fight's feet carry or step (a carry is a step): its clip sole is where the take
            // has that foot, not where the foot is, which is on its arc. Taken as a sole, a carried foot's raised the hips up to 3 cm
            // through a crossfade into cover: the planted leg was drawn straight (1.8 deg, the two-bone solve's reach) and its foot left
            // the floor while the other was in the air (TheFightsFeet)
            var outL = liftL || _fl.Stepping; var outR = liftR || _fr.Stepping;
            if (outL != outR) lo = hi = outL ? eR : eL;
            // (R6, ruled 2026-12-19) both feet out (the take lifts both, or one is lifted while the other is carried or stepped): no foot
            // is on the ground, so nothing sets the hips' height and the sink holds its last value (no contact, no correction). Taken
            // from the two soles then (the slope rule below, R1's fall-through), it set the hips by two soles that bore no weight: into
            // the yield from a duck (the take's foot in the air, the other on a step's arc) it put the hips 2.1-3.2 cm lower than the
            // stepped foot's sole had before R1, and the take's lifted foot came down to 0.1-0.9 cm while it still moved 141-200 cm/s
            // (yield:unarmed F4, the women)
            var want = outL && outR ? _sink : Mathf.Clamp(-Mathf.Clamp(hi - 0.015f, lo, hi), -0.2f, 0.2f);
            // (K3) eased at 25/s from the last frame's; at its target on a foot's first frame and on the first frame drawn after a cull
            _sink = (_fl.HaveWas || _fr.HaveWas) && !_drawnAgain ? Mathf.Lerp(_sink, want, 1f - Mathf.Exp(-25f * dt)) : want;
            _hips.position += Vector3.up * (_sink * w);
            eL += _sink * w; eR += _sink * w;
            var k = _hipHeight / 0.935f;
            // (K1 a) the loaded foot by the clip's own pose (the straighter knee; with the knees within LoadKnee, the foot nearer under the
            // hips), read again only while no foot is stepping, so it never changes mid-step
            if (!_fl.Stepping && !_fr.Stepping && !float.IsNaN(_clipKnees.x) && !float.IsNaN(_clipKnees.y))
                _loadedL = Mathf.Abs(_clipKnees.x - _clipKnees.y) >= LoadKnee ? _clipKnees.x < _clipKnees.y : _clipUnder.x <= _clipUnder.y;
            // (P1, ruled 2026-12-19) R2's rule on steps: the foot whose pin the take's own hips will carry beyond its raised reach (Over: its
            // heel up on its ball as far as Roll allows) within a step's time (StepTime at this Rate) steps first, the other bearing the
            // weight (the hips leaving a foot are the weight leaving it); with both so carried, the one carried further out; with neither,
            // the unloaded foot by the clip's knees as above. Decided as that is, only while no foot is stepping. By the knees alone, the
            // foot the take had just set down into the yield bore the weight while the other stepped, and the hips went on past its leg
            // (1.008-1.018 of it, FA01): it hung 0.5-3 cm off the floor on its ball (38 of the women's 89 F2 samples at 2 cm or more) with
            // the other in the air (both feet off the ground 71 frames, the women, p72d5n)
            // (P1b', ruled 2026-12-19 on p72d6u) step order is planning, judged at the take's own pitch of each foot (OverAt: laid as Level
            // lays it, not raised further onto its ball: a person plans a step before rising onto the ball; Roll's raise stays H2's
            // emergency reach, Past), with the hips the crossfade itself carries there a step's time ahead (HipsAhead). (P1b) (a) a foot the
            // take sets down this frame counts at the place it plants (Place pins it below, after this: unseen, the foot set down into the
            // yield was never judged, and the other's step began in that same frame, p72d6p); (b) the foot so carried (leaveL, leaveR) is
            // due and steps first (by drift alone, just set down, it was not, and the loaded foot past its StepReach stepped first all the
            // same); (c) the other waits only until that step lands, and at most a step's time from the first such prediction
            // (_leaveSince); after that the loaded foot is the knees' again (K1 a)
            var pitchL = TakePitch(true); var pitchR = TakePitch(false);
            var leaveL = false; var leaveR = false;
            if (!_fl.Stepping && !_fr.Stepping && HipsAhead(StepTime / Mathf.Max(1e-3f, Rate), out var hipsL, out var hipsR))
            {
                Foot Seen(Foot f, bool lifted, float e, Transform t) { if (!f.Pinned && pin && !lifted && e <= 0.03f) { f.Pinned = true; f.Pin = Flat(t.position); } return f; }
                // (item 3 C, ruled 2026-12-20 on p72d6w1's replay; over P1b' on how the foot is judged) at the take's own ankle (the clip's at
                // the pin, its height and pitch as the clip has them) against the leg with the heel raised onto its ball as far as Roll allows
                // (Over): one threshold with H2's hurry (Past), the leave predictive (a step ahead), the hurry reactive; short of it the held foot
                // rolls onto its ball (H2 (b)), as real support feet rise onto the ball while the other foot swings in reactive steps. At the feet
                // pass's laid ankle (the sole set down on its ground from up to the sink's 1.5 cm, laid at the take's full pitch) a held straight
                // leg, as straight as the take's, read past its reach at rest: 570 leave onsets replayed, 85 so judged, none in a held stance
                var outByL = Over(Seen(_fl, liftL, eL, _footL), _upL, _loL, _footL, _heelL, _ballL, _footL.position.y, hipsL);
                var outByR = Over(Seen(_fr, liftR, eR, _footR), _upR, _loR, _footR, _heelR, _ballR, _footR.position.y, hipsR);
                if (outByL > 0f || outByR > 0f) { leaveR = outByR > outByL; leaveL = !leaveR; }
            }
            if (leaveL || leaveR)
            {
                if (_leaveSince < 0f) { _leaveSince = Now; _leaveDone = false; }
                if (_leaveDone || Now - _leaveSince > StepTime / Mathf.Max(1e-3f, Rate)) leaveL = leaveR = false;
                else _loadedL = leaveR;
            }
            else if (!_fl.Stepping && !_fr.Stepping) _leaveSince = -1f;
            if (_leaveSince >= 0f && (_fl.Stepping || _fr.Stepping)) _leaveDone = true;
            _fl.Leave = leaveL; _fr.Leave = leaveR;
            // (K1 a) the unloaded foot steps first: the loaded one waits while the unloaded one is due to step (P1b: or leaves)
            bool Due(Foot f, Transform t) => f.Pinned && !f.Stepping && !f.Carry && Flat(t.position - f.Pin).magnitude > Replant * k;
            // (both feet stand where the state has them, none with a step still to make: TurnAfterTheFeet)
            bool Came(Foot f, Transform t) => f.Pinned && !f.Stepping && !f.Carry && Flat(t.position - f.Pin).magnitude <= StepReach * k;
            if (!_a.IsInTransition(_full) && Came(_fl, _footL) && Came(_fr, _footR)) _feetCame = Time.frameCount;
            var waitL = _loadedL && (Due(_fr, _footR) || leaveR); var waitR = !_loadedL && (Due(_fl, _footL) || leaveL);
            // (R4, ruled 2026-12-19) a foot the take's own record lifts within a step's time (StepTime at this Rate): never stepped by Place
            var ahead = StepTime / Mathf.Max(1e-3f, Rate);
            var soonL = !liftL && RecordDown(true, ahead) == false; var soonR = !liftR && RecordDown(false, ahead) == false;
            if (Passing) soonL = soonR = true;   // (W)
            var drawn = _drawnAt == Time.frameCount - 1 && !_drawnAgain;
            // (H2 (b), ruled 2026-12-19) each held foot's place at the height Place sets it (its sole on its ground where the clip has it down)
            var pastL = Past(_fl, _upL, _loL, _footL, _heelL, _ballL, _footL.position.y - eL * (liftL ? 0f : Mathf.Clamp01((0.04f - eL) / 0.02f)));
            var pastR = Past(_fr, _upR, _loR, _footR, _heelR, _ballR, _footR.position.y - eR * (liftR ? 0f : Mathf.Clamp01((0.04f - eR) / 0.02f)));
            // (item 4, ruled 2026-12-19 on p72d6w) a step begun in the full layer's crossfade into a state that pins goes to that state's plant at
            // the crossfade's end (FadePlants), as a carry does
            var fadeTo = FadePlants(out var fadeToL, out var fadeToR, out var fadeLeft);
            var settles = Settles(out var downL, out var downR); if (settles) { fadeToL = downL; fadeToR = downR; }   // (Z)
            var wantL = Place(ref _fl, ref _fr, _footL.position, eL, dt, pin, k, liftL, liftR, _loadedL, waitL, soonL, BallOff(_footL, _ballL), drawn, _drawnAnkL, pastL, leaveL, fadeTo, fadeToL, fadeLeft, liftL ? UntilDown(true) : 0f, settles);
            var wantR = Place(ref _fr, ref _fl, _footR.position, eR, dt, pin, k, liftR, liftL, !_loadedL, waitR, soonR, BallOff(_footR, _ballR), drawn, _drawnAnkR, pastR, leaveR, fadeTo, fadeToR, fadeLeft, liftR ? UntilDown(false) : 0f, settles);
            // (K1 b (2); item 1, 2026-12-04) the crossfade's carry is decided once both feet are held, after this frame's pins are set: decided
            // before them, a crossfade from a state that does not pin (a blow into its idle) found no pin, carried nothing and never looked again
            if (pin) Carries(k);
            var rotL = _footL.rotation; var rotR = _footR.rotation;
            var toeL = _toeL != null ? _toeL.rotation : Quaternion.identity; var toeR = _toeR != null ? _toeR.rotation : Quaternion.identity;
            // (mend 1b, crouch5) the two feet of a carry whose order the loaded foot's rule changed: each at the heading it stands at, before its pitch,
            // its ball's hold and a step's shape
            var share = _fullWant > 0.5f ? 1f : w; var fading = _full >= 0 && _a.IsInTransition(_full);
            KeepsHeading(ref _fl); KeepsHeading(ref _fr);   // (J)
            if (Kept(ref _fl, _footL, _heelL, _ballL, fading)) { var h = Heading(ref _fl, _footL, _heelL, _ballL, fading, share, dt, TurnAhead(_fl, true)); rotL = h * rotL; toeL = h * toeL; }
            if (Kept(ref _fr, _footR, _heelR, _ballR, fading)) { var h = Heading(ref _fr, _footR, _heelR, _ballR, fading, share, dt, TurnAhead(_fr, false)); rotR = h * rotR; toeR = h * toeR; }
            // (the take-pitch rule, ruled 2026-12-19) each pinned foot at the take's own pitch of it, then a stepped or carried foot's shape
            Level(ref _fl, pitchL, _footL, _toeL, _tipL, _haveTipL, _upL, _loL, _heelL, _ballL, gL, dt, ref wantL, ref rotL, ref toeL, _soles?.FootL, _soles?.ToesL);
            Level(ref _fr, pitchR, _footR, _toeR, _tipR, _haveTipR, _upR, _loR, _heelR, _ballR, gR, dt, ref wantR, ref rotR, ref toeR, _soles?.FootR, _soles?.ToesR);
            Hold(ref _fl, _footL, _ballL, drawn, _drawnBallL, ref wantL, rotL, _toeL, toeL, _soles?.ToesL); Hold(ref _fr, _footR, _ballR, drawn, _drawnBallR, ref wantR, rotR, _toeR, toeR, _soles?.ToesR);
            Shape(_fl, _footL, _heelL, _ballL, ref wantL, ref rotL); Shape(_fr, _footR, _heelR, _ballR, ref wantR, ref rotR);
            // (D) the hips give where a leg on its foot's place would fold deeper than the take folds it
            var fold = Female && Crouching
                ? Mathf.Max(Fold(_fl, _clipKnees.x, _upL, _loL, _footL, wantL), Fold(_fr, _clipKnees.y, _upR, _loR, _footR, wantR)) : 0f;
            _fold = (_fl.HaveWas || _fr.HaveWas) && !_drawnAgain ? Mathf.Lerp(_fold, fold, 1f - Mathf.Exp(-25f * dt)) : fold;   // (eased as the sink)
            if (_fold > 1e-5f) _hips.position += Vector3.up * (_fold * w);
            // (item 1) a held foot is solved whole while the stance comes in or holds, whatever the layer's fade (the standing foot plant let it
            // go on the stance's first frame: at the layer's weight it followed the base layer's feet, 8-16 cm in one frame going into a pistol's
            // stance); going out, the layer's weight (the standing plant takes the feet back at half)
            var wl = _fullWant > 0.5f ? Mathf.Max(w, _fl.W) : w; var wr = _fullWant > 0.5f ? Mathf.Max(w, _fr.W) : w;
            // (H2 (b), ruled 2026-12-19) a held foot whose place is beyond its leg's reach rolls onto its ball (Roll), as far as the reach
            // needs, up to HeelRaise; past that (the other's step hurried) it stays on its ball. Short of that, the solve's clamp left the
            // ankle short along the hip's line and its own rotation put back: the whole foot hung short of its pin, its sole lifted
            // (R3b on H2) the toes keep their turn (laid flat by Level) and stay on the floor, as through a peel (below)
            var rollL = false; var rollR = false;
            if (_fl.Pinned && !_fl.Stepping) { var r = rotL; Roll(_upL, _loL, _footL, _heelL, _ballL, ref wantL, ref r); rollL = Quaternion.Angle(r, rotL) > 1e-3f; rotL = Quaternion.Slerp(rotL, r, wl); }
            if (_fr.Pinned && !_fr.Stepping) { var r = rotR; Roll(_upR, _loR, _footR, _heelR, _ballR, ref wantR, ref r); rollR = Quaternion.Angle(r, rotR) > 1e-3f; rotR = Quaternion.Slerp(rotR, r, wr); }
            TwoBone.Solve(_upL, _loL, _footL, wantL, wl, _loL.position + Front * 0.3f);
            TwoBone.Solve(_upR, _loR, _footR, wantR, wr, _loR.position + Front * 0.3f);
            _footL.rotation = rotL; _footR.rotation = rotR;
            // (R3) the heel rising before the ball, the foot rolls over its toe joint: the toes keep their turn (the clip's, laid flat with
            // the sole) and stay on the floor (turned down with the foot about the ball, their tips went into it)
            if (_toeL != null && (_fl.LiftH > _fl.LiftB || rollL)) _toeL.rotation = toeL;
            if (_toeR != null && (_fr.LiftH > _fr.LiftB || rollR)) _toeR.rotation = toeR;
            SoleOver = new Vector2(SoleLow(_footL, _heelL, _ballL) - gL, SoleLow(_footR, _heelR, _ballR) - gR);
            Planted = new Vector2(_fl.Pinned && !_fl.Stepping ? 1f : 0f, _fr.Pinned && !_fr.Stepping ? 1f : 0f);
        }

        /// <summary>(P1, ruled 2026-12-19; P1b', on p72d6u) How far the take's own hip joints move from now over <paramref name="ahead"/>
        /// seconds (world, each side's), from the full layer's states' clips by their baked hips (<see cref="CombatSet.HipsOf"/>, R2's) at
        /// their own normalized times now and then (by their lengths, as <see cref="RecordDown"/> reads them). Through a crossfade: the
        /// hips as the crossfade itself will blend them then (the next state's weight carried on by the window over the transition's
        /// duration, at most 1) less as it blends them now. Each state's own travel alone missed the crossfade's: duck_f_built into
        /// surrender_enter_f moves the hips' midpoint 11.2 cm within the window while the yield's own take moves them 0.8 cm, and the foot
        /// just set down was left 8.7 cm past its leg (FA01, p72d6u). A crossfade with a state that has no baked hips: each state's own
        /// travel by the Animator's weights (one with none counts as still). False: no state with baked hips.</summary>
        private bool HipsAhead(float ahead, out Vector3 left, out Vector3 right)
        {
            left = right = Vector3.zero;
            if (Set == null || _a == null || _full < 0 || _skel == null) return false;
            var cur = _a.GetCurrentAnimatorStateInfo(_full);
            var fading = _a.IsInTransition(_full);
            var wc = Weight(false); var hc = Hips(cur, out var c0L, out var c0R, out var c1L, out var c1R);
            if (!fading)
            {
                if (!hc || wc <= 0f) return false;
                left = _a.transform.TransformVector(c1L - c0L); right = _a.transform.TransformVector(c1R - c0R);
                return true;
            }
            var nxt = _a.GetNextAnimatorStateInfo(_full);
            var wn = Weight(true); var hn = Hips(nxt, out var n0L, out var n0R, out var n1L, out var n1R);
            if (wc + wn <= 0f || (!hc && !hn)) return false;
            Vector3 dl, dr;
            if (hc && hn)
            {
                var tr = _a.GetAnimatorTransitionInfo(_full);
                var secs = tr.durationUnit == DurationUnit.Fixed ? tr.duration : tr.duration * cur.length;
                var now = wn / (wc + wn); var then = secs > 1e-4f ? Mathf.Min(1f, now + ahead / secs) : 1f;
                dl = Vector3.Lerp(c1L, n1L, then) - Vector3.Lerp(c0L, n0L, now); dr = Vector3.Lerp(c1R, n1R, then) - Vector3.Lerp(c0R, n0R, now);
            }
            else
            {
                dl = ((hc ? wc * (c1L - c0L) : Vector3.zero) + (hn ? wn * (n1L - n0L) : Vector3.zero)) / (wc + wn);
                dr = ((hc ? wc * (c1R - c0R) : Vector3.zero) + (hn ? wn * (n1R - n0R) : Vector3.zero)) / (wc + wn);
            }
            left = _a.transform.TransformVector(dl); right = _a.transform.TransformVector(dr);
            return true;
            float Weight(bool next)
            {
                if (next) _a.GetNextAnimatorClipInfo(_full, _plantClips); else _a.GetCurrentAnimatorClipInfo(_full, _plantClips);
                var w = 0f;
                foreach (var ci in _plantClips) w += ci.weight;
                return w;
            }
            bool Hips(AnimatorStateInfo info, out Vector3 l0, out Vector3 r0, out Vector3 l1, out Vector3 r1)
            {
                l0 = r0 = l1 = r1 = Vector3.zero;
                if (!Names.TryGetValue(info.shortNameHash, out var nm)) return false;
                var st = CombatMotion.State(nm);
                var t0 = info.loop ? info.normalizedTime - Mathf.Floor(info.normalizedTime) : Mathf.Clamp01(info.normalizedTime);
                var t1 = t0 + ahead / Mathf.Max(1e-3f, info.length);
                t1 = info.loop ? t1 - Mathf.Floor(t1) : Mathf.Clamp01(t1);
                if (st == null || !Set.HipsOf(st.ClipFor(Female), _skel, t0, out l0, out r0) || !Set.HipsOf(st.ClipFor(Female), _skel, t1, out l1, out r1)) return false;
                Stood(st, t0, ref l0, ref r0); Stood(st, t1, ref l1, ref r1);
                return true;
            }
        }

        /// <summary>Whether the take has this foot down now: the full layer's clips by their own records of their actors' contacts
        /// (<see cref="CombatSet.ClipFacts.DownL"/>), weighted through a crossfade as the Animator weighs them; null: no record (both taken
        /// as down). With <paramref name="ahead"/> (seconds), down only if down all the way from now to then (R4: each state's window in
        /// its own normalized time, by its length as <see cref="Carries"/> reads it; at this frame's crossfade weights).</summary>
        private bool? RecordDown(bool left, float ahead = 0f)
        {
            // (item 1, 2026-12-04) the take's plant through a crossfade: each of the full layer's states (the current and, in a crossfade,
            // the next) by the Animator's own weight for its clip (AnimatorClipInfo.weight), down where its record has the foot down (a clip
            // with no record counts as down); down when that share is at least half; null: no state with a record
            if (Set == null || _a == null || _full < 0) return null;
            float share = 0f, weight = 0f; var any = false;
            Add(_a.GetCurrentAnimatorStateInfo(_full), false);
            if (_a.IsInTransition(_full)) Add(_a.GetNextAnimatorStateInfo(_full), true);
            if (!any || weight <= 0f) return null;
            return share >= 0.5f * weight;
            void Add(AnimatorStateInfo info, bool next)
            {
                if (!Names.TryGetValue(info.shortNameHash, out var nm)) return;
                var st = CombatMotion.State(nm);
                var facts = st != null ? Set.ClipOf(st.ClipFor(Female)) : null;
                var spans = facts == null ? null : left ? facts.DownL : facts.DownR;
                if (next) _a.GetNextAnimatorClipInfo(_full, _plantClips); else _a.GetCurrentAnimatorClipInfo(_full, _plantClips);
                var w = 0f;
                foreach (var ci in _plantClips) w += ci.weight;
                weight += w;
                if (spans == null || spans.Length < 2) { share += w; return; }
                any = true;
                var t = info.loop ? info.normalizedTime - Mathf.Floor(info.normalizedTime) : Mathf.Clamp01(info.normalizedTime);
                var span = ahead > 0f ? ahead / Mathf.Max(1e-3f, info.length) : 0f;
                if (DownOver(spans, t, info.loop ? Mathf.Min(span, 1f) : Mathf.Min(span, 1f - t))) share += w;
            }
        }

        /// <summary>Whether a record's down spans (normalized time, in pairs) hold the whole window from <paramref name="t"/> over
        /// <paramref name="span"/> (a loop's window past its end goes on from its start; with no span, the instant t).</summary>
        // (crash fix, ruled 2026-12-20) split once, never recursively: the first part's call, DownOver(spans, t, 1f - t), recursed for
        // ever where t + (1f - t) came out over 1 (its span rounded to a float, the sum taken wider: 17% of t in the editor's Mono), a
        // stack overflow in NoStateIsLeftHanging (cm76b). Replayed offline over every down and roll table of the set and 2M t: equal to
        // the old wherever the old ended (r77/dnov)
        private static bool DownOver(float[] spans, float t, float span)
        {
            if (t + span > 1f) return SpanHolds(spans, t, 1f - t, true) && SpanHolds(spans, 0f, t + span - 1f, false);
            return SpanHolds(spans, t, span, false);
        }

        /// <summary>Whether one of the down spans holds the window from <paramref name="t"/> over <paramref name="span"/> (as the old
        /// loop read it), or, <paramref name="toEnd"/>, from t to the clip's end (a span ending at 1).</summary>
        private static bool SpanHolds(float[] spans, float t, float span, bool toEnd)
        {
            for (var i = 0; i + 1 < spans.Length; i += 2) if (t >= spans[i] && (toEnd ? spans[i + 1] >= 1f : t + span <= spans[i + 1])) return true;
            return false;
        }

        private readonly List<AnimatorClipInfo> _plantClips = new();

        /// <summary>(the take-pitch rule, ruled 2026-12-19) The take's own pitch of this foot now (degrees, heel up positive): each of the full
        /// layer's states' clips by its baked sole pitch (<see cref="CombatSet.PitchOf"/>: the clip on its own actor) at its normalized time,
        /// weighted through a crossfade by the Animator's own weights for its clips as <see cref="RecordDown"/> weighs them (the outgoing
        /// take's as a crossfade starts, the incoming take's as it ends; a clip with no pitch baked is left out); null: none baked.</summary>
        private float? TakePitch(bool left)
        {
            if (Set == null || _a == null || _full < 0 || _skel == null) return null;
            float sum = 0f, weight = 0f;
            Add(_a.GetCurrentAnimatorStateInfo(_full), false);
            if (_a.IsInTransition(_full)) Add(_a.GetNextAnimatorStateInfo(_full), true);
            return weight > 0f ? (float?)(sum / weight) : null;
            void Add(AnimatorStateInfo info, bool next)
            {
                if (!Names.TryGetValue(info.shortNameHash, out var nm)) return;
                var st = CombatMotion.State(nm);
                if (st == null) return;
                if (next) _a.GetNextAnimatorClipInfo(_full, _plantClips); else _a.GetCurrentAnimatorClipInfo(_full, _plantClips);
                var w = 0f;
                foreach (var ci in _plantClips) w += ci.weight;
                var t = info.loop ? info.normalizedTime - Mathf.Floor(info.normalizedTime) : Mathf.Clamp01(info.normalizedTime);
                if (w <= 0f || !Set.PitchOf(st.ClipFor(Female), _skel, t, out var pl, out var pr)) return;
                sum += w * (left ? pl : pr); weight += w;
            }
        }

        /// <summary>(R3, ruled 2026-12-19) Whether the take's own record rolls this foot off its stance now (<see cref="CombatSet.ClipFacts.RollL"/>:
        /// from the stance's roll-off key to its end, the heel rising off the ball or the toes off the heel), weighted through a crossfade
        /// as <see cref="RecordDown"/> weighs it (a clip with no record counts as not rolling it); null: no state with a record.</summary>
        private bool? RecordRoll(bool left)
        {
            if (Set == null || _a == null || _full < 0) return null;
            float share = 0f, weight = 0f; var any = false;
            Add(_a.GetCurrentAnimatorStateInfo(_full), false);
            if (_a.IsInTransition(_full)) Add(_a.GetNextAnimatorStateInfo(_full), true);
            if (!any || weight <= 0f) return null;
            return share >= 0.5f * weight;
            void Add(AnimatorStateInfo info, bool next)
            {
                if (!Names.TryGetValue(info.shortNameHash, out var nm)) return;
                var st = CombatMotion.State(nm);
                var facts = st != null ? Set.ClipOf(st.ClipFor(Female)) : null;
                var down = facts == null ? null : left ? facts.DownL : facts.DownR;
                if (next) _a.GetNextAnimatorClipInfo(_full, _plantClips); else _a.GetCurrentAnimatorClipInfo(_full, _plantClips);
                var w = 0f;
                foreach (var ci in _plantClips) w += ci.weight;
                weight += w;
                if (down == null || down.Length < 2) return;
                any = true;
                var roll = left ? facts.RollL : facts.RollR;
                var t = info.loop ? info.normalizedTime - Mathf.Floor(info.normalizedTime) : Mathf.Clamp01(info.normalizedTime);
                if (roll != null && roll.Length >= 2 && DownOver(roll, t, 0f)) share += w;
            }
        }

        /// <summary>Each foot's lowest sole point over its ground after the fight's feet (m; left, right), and whether each is
        /// planted (1) this frame: tests read them.</summary>
        public Vector2 SoleOver { get; private set; }
        public Vector2 Planted { get; private set; }

        private static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

        /// <summary>(a body set down somewhere else) A held foot whose ankle <paramref name="a"/> is more than 0.5 m from its pin: the one
        /// test for it, at the top of <see cref="Feet"/> and in <see cref="Place"/>.</summary>
        private static bool Jumped(in Foot f, Vector3 a) => f.Pinned && Flat(a - f.Pin).sqrMagnitude > 0.25f;

        /// <summary>Where a foot goes (its ankle): down on its ground where the clip has it down (<paramref name="e"/>: its lowest
        /// sole point over its ground now), held, stepped or following as <see cref="Feet"/> says.</summary>
        private Vector3 Place(ref Foot f, ref Foot o, Vector3 a, float e, float dt, bool pin, float k, bool lifted, bool otherLifted, bool loaded, bool wait, bool soon, Vector3 ballOff, bool haveDrawn, Vector3 drawn, bool past, bool leave, bool haveTo, Vector3 to, float left, float untilDown, bool settles)
        {
            // (a foot the clip's own record lifts is left as the clip has it, wherever its sole stands over the ground)
            var down = lifted ? 0f : Mathf.Clamp01((0.04f - e) / 0.02f);
            // (the floor rule, ruled 2026-12-22) but never under it: a foot is never below its own ground. The hips stand on the foot that is down, and
            // where an actor's two feet stand at different heights (CMU 141: her right ankle 0.3-6.3 cm over her left) the lifted one was left up to
            // 5 cm in the floor (the women's throw, F1 on 25 of 25). Continuous where the sole meets the floor; it changes nothing above it
            var want = new Vector3(a.x, a.y - (lifted ? Mathf.Min(e, 0f) : e * down), a.z);
            var speed = f.HaveWas ? Flat(a - f.Was).magnitude / dt : 0f;
            f.Was = a; f.HaveWas = true;
            var was = f.Pinned;
            // (set-down) a foot in the air as a crossfade into a state that pins begins (the outgoing take's record lifts it, or its sole is
            // over 3 cm up) is set down once, at that state's plant, in one descent from where it is drawn. Left to the crossfade it was
            // drawn down through the floor (a duck's rear foot to -2.9 cm in 4 frames), pinned mid-blend with its heel 5.6 cm over its ball
            // and stepped again in the same frame: yield:unarmed F2 (4.12 cm, Business_Female_03) and the women's fast right-foot frames
            if (pin && haveTo && haveDrawn && !f.Pinned && !f.Carry && (lifted || e > 0.03f) && !otherLifted && o.Pinned && !o.Down)
            {
                f.Pinned = f.Stepping = f.Carry = f.Down = true; f.Hurry = f.HeelFirst = f.Locked = f.HaveAt = false;
                f.From = f.Pin = Flat(drawn); f.CarryTo = to; f.CarryT0 = Now - dt; f.CarryT1 = Now + Mathf.Max(left, StepTime / Mathf.Max(1e-3f, Rate) - dt);
                f.DownFrom = Mathf.Max(0f, e + drawn.y - a.y);
                was = false;
            }
            if (!pin || (down < 0.5f && !f.Stepping && !f.Carry)) { f.Pinned = false; f.Stepping = false; f.Carry = false; f.Hurry = false; f.Down = false; }
            // (N1 b, ruled 2026-12-04) a pin is set where the foot is as it plants (drawn: the clip's foot, less what is left of a release's ease;
            // the clip's own on the first frame drawn after a cull) and held there at once (its weight below)
            // (item 1) where it was drawn the frame before when known (the standing plant's place as the stance takes the feet over, or what is
            // left of a release's ease): a placement off the stance's own is taken by a step (below), never by a jump
            else if (!f.Pinned) { f.Pinned = true; f.Pin = _drawnAgain ? Flat(a) : haveDrawn ? Flat(drawn) : Flat(Vector3.Lerp(a, f.Pin, f.W)); }
            // (K1 a's pivot by the take's yaw, the loaded foot's only, is now Hold's: every held foot's ball stays where it stands)
            f.BallOff = ballOff; f.HaveBall = true;
            // (a body set down somewhere else, an undo or a fall's rise: its feet come down where it is now)
            if (Jumped(f, a)) { f.Pin = Flat(a); f.Stepping = false; f.Carry = false; f.Hurry = false; f.Down = false; f.HaveAt = false; }
            if (f.Pinned && !f.Stepping && !f.Carry)
            {
                // (Z) (within the crossfade it is measured against the take's ankle, as everybody's: against the place it goes to, the foot was past a step's reach on the first frame and stepped before Carries had chosen
                // which foot goes first and told the other to stay as it stands)
                var stand = settles && !haveTo ? to : Flat(a);
                var drift = stand - f.Pin;
                var far = drift.magnitude;
                var reach = StepReach * k;
                // (J) a foot that has just come down bears the weight before it goes up again
                var fresh = f.Stood < StandLeast && !leave && !past;
                // (K1 b (1)) never both feet off the ground: a foot past its reach while the other steps hurries that step down, and steps
                // once it has landed
                // (R6, ruled 2026-12-19) nor while the take's own record lifts the other (otherLifted): no step begins then; the foot holds
                // and steps once the other has landed. Stepped then, into the yield from a duck, the standing foot went up on a step's arc
                // while the take had the other in the air: both feet off the ground for three frames (FeetTrace74, the gate's order)
                // (hurry, ruled 2026-12-19) and only when the waiting foot is beyond its own leg's reach (past): short of that it waits
                // for the other's whole step. Hurried whenever it had drifted past a step's trigger (StepReach), each foot hurried the
                // other in turn and, a hurried step landing short ((h)), both shuffled about ten steps into the yield (p72d5, FA01)
                // (H2 (b), ruled 2026-12-19) its reach with its heel raised onto its ball (Past: Roll at its full raise); between its leg's
                // length and that it stands on its ball and waits (the trigger at the leg's length decided at a hair: a held straight leg
                // stands there by construction, 4,680 of 33,324 held frames within 0.2% of it in p72d5h). A carry is never hurried (it is
                // timed by the crossfade, CarryT0/CarryT1)
                if (far > reach && o.Stepping) { if (past && !o.Carry) o.Hurry = true; }
                else if (speed > 0.1f)
                {
                    // the clip slides it (a crossfade between stances): it stays, and steps once the new place is far enough
                    if ((far > reach || leave) && !fresh && !wait && !soon && !otherLifted) Step(ref f, haveTo ? to : stand, ballOff, haveTo || settles);   // (P1b (b): or it leaves; item 4)
                }
                // (K1 a) a replant (the clip still) is the unloaded foot's; the loaded foot steps only past its reach, once the unloaded one
                // has landed (the weight goes over first); short of that it pivots on its ball and creeps
                // (R4, ruled 2026-12-19) no step for a foot the take lifts within a step's time (soon): the take moves it, and the hold lets
                // it go when its record lifts it. A step begun then was in flight when the record lifted the foot (a stepping foot is not let
                // go), held it through the take's own move and let it go at the step's end, 7-10 cm behind the take's foot: a crouch's kneel
                // drew the foot back at 125-194 cm/s on the release's ease (crouch:rifle F4, the men)
                else if (!loaded && (far > Replant * k || leave) && !fresh && !o.Stepping && !otherLifted && !soon) Step(ref f, haveTo ? to : stand, ballOff, haveTo || settles);   // (P1b (b); item 4)
                else if (loaded && far > reach && !fresh && !o.Stepping && !otherLifted && !wait && !soon) Step(ref f, haveTo ? to : stand, ballOff, haveTo || settles);   // (item 4)
                // the clip's own planted foot creeping or swaying: followed, never faster than a planted foot is allowed (F4)
                else { var c = Vector3.ClampMagnitude(drift, 0.02f * dt); f.Pin += c; f.BallAt += c; f.SoleAnk += c; }
            }
            f.LiftH = f.LiftB = 0f; var air = -1f;
            if (f.Carry)
            {
                // (K1 b (2), N1 a) carried over the crossfade to the incoming state's own plant, lifted from the crossfade's start
                // (R3) shaped as a step (Arcs): across from the ball's leaving to the first point's landing
                var u = Mathf.InverseLerp(f.CarryT0, f.CarryT1, Now);
                if (f.Down)
                {
                    // (set-down) across first, no lower than DownClear, then straight down (level by then: Level lays it at the take's pitch)
                    f.Pin = Vector3.Lerp(f.From, f.CarryTo, Mathf.SmoothStep(0f, 1f, u / DownTravel));
                    air = Mathf.Lerp(f.DownFrom, Mathf.Max(f.DownFrom, DownClear * k), Mathf.SmoothStep(0f, 1f, u / 0.2f)) * (1f - Mathf.SmoothStep(0f, 1f, (u - DownHold) / (1f - DownHold)));
                }
                else
                {
                    f.Pin = Vector3.Lerp(f.From, f.CarryTo, Travel(u));
                    Arcs(ref f, u, k);
                }
                if (u >= 1f) { air = -1f; f.Down = false; f.Carry = false; f.Stepping = false; f.Hurry = false; f.Pin = f.CarryTo; f.LiftH = f.LiftB = 0f; }
            }
            else if (f.Stepping)
            {
                // (K1 b (1)) a hurried step finishes sooner. (H2 (a), ruled 2026-12-19) It keeps one clock for its arc and its travel (TU is
                // T) and lands its whole travel, its clock from the hurry on at the rate at which the travel's peak moves at VSwing: the
                // remaining time (1 - T) x clamp(TravelPeak x travel / VSwing, HurryShare x StepTime, StepTime); only the rate changes, so
                // the foot's place goes on from where it is. Its whole travel at HurryShare drove the foot 36 cm in four frames, 540-755
                // cm/s, into the yield (FeetTrace74); landed short at the unhurried pace ((h)) it left the take's foot 0.5-0.7 of the
                // travel away, and the next step finished the move (the shuffle into the yield, p72d5h)
                var before = f.T;
                if (!f.HaveTo && !f.Locked) f.To = Flat(a);   // (landing, it stays where it comes down: Hold)
                f.T += dt * Rate / (f.Hurry ? Mathf.Clamp(TravelPeak * (f.To - f.From).magnitude / VSwing, HurryShare * StepTime, StepTime) : StepTime);
                f.TU = f.T;
                var t = Mathf.Clamp01(f.T);
                // (R3, ruled 2026-12-19) across from the ball's leaving to the first point's landing (Arcs): it no longer rises before it
                // travels (the first 15% of the step lifted the whole sole straight up, 0.4-2.9 cm, before it moved: F1 in the yield, the
                // women); hurried too, on its one clock (H2 (a)), it lands its whole travel
                // (item 4, ruled 2026-12-19 on p72d6w) a step begun in a crossfade into a state that pins travels to that state's plant at the
                // crossfade's end (To, read once as it began, as a carry's CarryTo): toward the clip's foot still sliding there, it landed at the
                // slide's speed, 23 cm/s into reload:rifle (the R step begun in aim:rifle_burst's crossfade, 8 of 15 people, p72d6w1; replayed on
                // its dump: 0.4 cm/s, landing 0.1 cm off the clip's foot at the crossfade's end against 0.4 cm); any other step as before
                if (before < 1f - PeelShare) f.Pin = Vector3.Lerp(f.From, f.To, Travel(Mathf.Min(f.TU, 1f - PeelShare)));
                Arcs(ref f, t, k);
                if (f.T >= 1f) { f.Stepping = false; f.Hurry = false; f.LiftH = f.LiftB = 0f; }
            }
            // (N1 b, ruled 2026-12-04) a pinned foot's weight is whole at once: easing it in moved the foot on the ground with the clip's (13
            // planted frames over 10 cm/s in T58); a released foot (lifted, or a stance that does not pin) eases off over 0.1 s, at its target
            // on the first frame drawn after a cull (K3)
            // (release) a held foot its take's record lifts keeps the offset it was held at until it is clear of the ground (or past 1 m/s: no
            // longer a planted foot), and clears it as a step does: eased off at once, on the ground, the offset (5 cm, the men's kneel) was
            // drawn out at 57-83 cm/s, and the take's own foot leaves 0.7-0.9 cm up for five more frames (crouch:rifle F4, the men)
            if (was && !f.Pinned && lifted) { f.Freed = true; f.Loose = f.Pin - Flat(a); f.FreedFor = 0f; f.W = 1f; }
            if (f.Pinned || !lifted) f.Freed = false;
            var loose = f.Freed && f.W > 0f;
            if (loose) f.Pin = Flat(a) + f.Loose;
            if (!loose || Mathf.Max(e, f.Clear) >= 0.025f || speed >= 1f) f.W = f.Pinned ? 1f : _drawnAgain ? 0f : Mathf.MoveTowards(f.W, 0f, dt / 0.1f);
            f.Clear = 0f;
            if (f.Freed)
            {
                f.FreedFor += dt;
                f.Clear = Mathf.Min(FreeClear * k, f.FreedFor * FreeRise) * Mathf.Clamp01(untilDown / 0.1f);   // back down over the 0.1 s before the record sets it down
                // (over its ground now: the floor rule above has already brought a foot under it up to it, so its depth is not added again)
                want.y += Mathf.Max(0f, f.Clear - Mathf.Max(e, 0f));
            }
            f.Stood = f.Stepping || f.Carry ? 0f : f.Pinned ? f.Stood + dt : StandLeast;   // (J)
            if (f.W > 0f) { want.x = Mathf.Lerp(want.x, f.Pin.x, f.W); want.z = Mathf.Lerp(want.z, f.Pin.z, f.W); }
            if (air >= 0f) want.y = a.y - e + air;
            return want;
        }

        /// <summary>(set-down) The share of the descent the foot goes across in, the share it stays up for, and its least height meanwhile (m at
        /// a 0.935 m hip height); (release) how far a foot its record lifts clears the ground (m) and how fast it gets there (m/s); (landing)
        /// the share of a step's travel after which it comes down on the spot it is over.</summary>
        private const float DownTravel = 0.45f, DownHold = 0.4f, DownClear = 0.035f, FreeClear = 0.03f, FreeRise = 0.6f, LandAt = 0.97f;

        /// <summary>(mend 1b) How fast a kept foot's heading eases to the clip's (degrees/s).</summary>
        private const float HeadCreep = 10f;

        /// <summary>(mend 1b) A foot's heading as the clip has it now: the flat line from its heel to its ball (degrees), and how flat it
        /// stands: 1 within 30 degrees of flat, 0 beyond 45 (a kneeling foot on its toes, whose heading is the clip's).</summary>
        private static float ClipHeading(Transform foot, Vector3 heel, Vector3 ball, out float flat)
        {
            var v = foot.TransformPoint(ball) - foot.TransformPoint(heel);
            flat = Mathf.Clamp01((Flat(v).magnitude / Mathf.Max(1e-5f, v.magnitude) - 0.7071f) / 0.1589f);
            return Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
        }

        /// <summary>(mend 1b) A planted foot (<see cref="Kept"/>) keeps its heading through a crossfade as <see cref="Hold"/> keeps its ball: the turn about up
        /// from the clip's heading to it. Out of a crossfade it follows the take's own turn of the foot frame by frame; a crossfade's blend of
        /// two stances is no turn of the foot, and swept the far side of the ball it stands on at 32-35 cm/s (the men's left foot, 39 degrees
        /// into the ready while the right stepped: the way up out of cover, F4). It eases to the clip's at <see cref="HeadCreep"/>; a step or a
        /// carry turns it in the air, by its own travel.</summary>
        private Quaternion Heading(ref Foot f, Transform foot, Vector3 heel, Vector3 ball, bool fading, float share, float dt, float ahead)
        {
            var clip = ClipHeading(foot, heel, ball, out var flat);
            if (!f.HaveHead || f.Stepping || f.Carry) f.HeadRoot = transform.eulerAngles.y;   // (L: how the body stood as the foot came down)
            if (!f.HaveHead || _drawnAgain) { f.Head = f.HeadClip = f.HeadDrawn = clip; f.HeadPinned = f.Pinned; f.HeadStepped = false; f.HaveHead = true; }
            var moving = f.Stepping || f.Carry;
            if (moving)
            {
                if (!f.HeadStepped) f.Head0 = f.Head;
                var u = f.Carry ? Mathf.InverseLerp(f.CarryT0, f.CarryT1, Now) : Mathf.Clamp01(f.T);
                f.Head = f.Head0 + Mathf.DeltaAngle(f.Head0, clip + ahead) * Travel(u);
            }
            else if (f.Pinned)
            {
                if (!f.HeadPinned) f.Head = f.HeadDrawn;   // (as drawn the frame before, as its pin)
                else if (!Lies(f) && !f.HeadStepped && !fading && f.Stood >= StandLeast) f.Head += Mathf.DeltaAngle(f.HeadClip, clip);
                if (!Lies(f)) f.Head += Mathf.Clamp(Mathf.DeltaAngle(f.Head, clip), -HeadCreep * dt, HeadCreep * dt);
            }
            f.HeadPinned = f.Pinned; f.HeadStepped = moving; f.HeadClip = clip;
            if (flat <= 0f) f.Head = clip;
            var off = Mathf.DeltaAngle(clip, f.Head) * f.W * flat * share;
            f.HeadDrawn = clip + off;
            return Quaternion.AngleAxis(off, Vector3.up);
        }

        /// <summary>
        /// (J, 2026-12-26) How long a foot that has landed bears the weight before it steps again or turns with the take (s). Nobody's foot goes up again as it
        /// comes down: even at a run it stands for some quarter of a second.
        /// </summary>
        private const float StandLeast = 0.25f;

        /// <summary>(T, docs/qa/picks/feet26.txt) How far the take still turns a foot between now and the moment it lands (<see cref="FootSwivels"/>: a woman's way down into a crouch alone): a foot in the air turns
        /// straight to the heading it lands with. Turned after the take's own foot from frame to frame it went 19 degrees out and back in the air and was still turning at 170 degrees a second as its ball met the
        /// floor. Where it lands, and how it lies there, is as before.</summary>
        private float TurnAhead(in Foot f, bool left)
        {
            if (_full < 0 || !(f.Carry || f.Stepping)) return 0f;
            var at = _a.IsInTransition(_full) ? _a.GetNextAnimatorStateInfo(_full) : _a.GetCurrentAnimatorStateInfo(_full);
            if (at.loop || !Names.TryGetValue(at.shortNameHash, out var name) || CombatMotion.State(name) is not { } s) return 0f;
            var down = f.Carry ? Mathf.Max(0f, f.CarryT1 - Now) : (1f - Mathf.Clamp01(f.T)) * StepTime / Mathf.Max(1e-3f, Rate);
            return (float)FootSwivels.Ahead(s.ClipFor(Female), left, at.normalizedTime, at.normalizedTime + down / Mathf.Max(1e-3f, at.length));
        }

        /// <summary>
        /// (L, 2026-12-27: docs/qa/picks/feet19.txt, feet24.txt) On her way down into a crouch and in it a woman's landed foot lies as it landed. Her take turns both feet
        /// some 22 degrees on the heel just after the game has set them down; the game holds a foot by its ball, turned it there on the floor, and the heels came in by
        /// 2 to 4 cm (F3w in cover). A body that has turned on the spot since takes its feet along as before.
        /// </summary>
        private bool Lies(in Foot f) => Female && Crouching && Mathf.Abs(Mathf.DeltaAngle(f.HeadRoot, transform.eulerAngles.y)) < 1f;

        /// <summary>(J) Every step and carry turns its foot in the air, by its travel, from the heading it stood at (<see cref="Heading"/>), and lands it there.</summary>
        private static void KeepsHeading(ref Foot f)
        {
            if (f.Keep || !(f.Stepping || f.Carry)) return;
            f.Keep = true; f.HaveHead = false;
        }

        /// <summary>(mend 1b; J) Whether a foot still keeps its own heading: from its step or carry (<see cref="KeepsHeading"/>), or from a carry whose order the
        /// loaded foot's rule changed, until it has stood its time and crept onto the clip's once the crossfade is over, or is let go and eased.</summary>
        private bool Kept(ref Foot f, Transform foot, Vector3 heel, Vector3 ball, bool fading)
        {
            if (!f.Keep) return false;
            if (foot == null || (!f.Pinned && f.W <= 0f)) f.Keep = false;
            else if (!Lies(f) && f.Pinned && f.HaveHead && !fading && !f.Stepping && !f.Carry && f.Stood >= StandLeast
                && Mathf.Abs(Mathf.DeltaAngle(f.Head, ClipHeading(foot, heel, ball, out _))) < 0.05f) f.Keep = false;
            return f.Keep;
        }

        /// <summary>The ball a foot stands on stays where it is (F4 reads the ball: the owner's ruling, 2026-12-16; a foot turns about its
        /// ball). After <see cref="Level"/>, so with the foot turned as it is drawn: a held foot's ankle moves by what its ball moved (the
        /// foot's own yaw and pitch, in a crossfade or in the take), and its pin with it; a pin set this frame starts from the ball as drawn
        /// the frame before. A step or carry takes the ball off that place, its ankle's path easing onto the step's own by its travel, and,
        /// landing on its ball, comes down on the spot the ball is over once <see cref="LandAt"/> of the travel is done. The pin was the
        /// ankle's (K1 a turned the loaded foot only, by the take's baked yaw only, while F4 read the ankle): the drawn foot's yaw of 0.5-2
        /// degrees a frame about a still ankle swept the ball at 10-27 cm/s (29.5 held frames of the women's crouch, 10.9 of the men's).</summary>
        /// <remarks>(S, docs/qa/picks/feet28.txt) In the crouch a foot that stands does not turn about the ball as it is marked on a flat foot but about the point of its toes' own skin that is on the ground: on
        /// a foot tilted onto an edge that is another point up to some centimetres off, and the take's turning of the foot, 7 to 40 degrees a second in a man's crouch, swept it at 1.4 to 6.2 cm/s
        /// while the marked ball stood still. Whatever point is lowest now stays where it was the frame before. (Upright they crept more about the toes than about the ball: feet27.txt.)</remarks>
        private void Hold(ref Foot f, Transform foot, Vector3 ball, bool haveDrawn, Vector3 drawnBall, ref Vector3 want, Quaternion rot, Transform toes, Quaternion toe, Vector3[] onToes)
        {
            if (foot == null || !f.Pinned || f.W < 1f) { f.HaveAt = false; f.Locked = false; f.HaveSole = false; return; }
            var b = Flat(want + Off(foot, ball, rot));
            var have = f.HaveAt || haveDrawn; var at = f.HaveAt ? f.BallAt : drawnBall;
            if (!f.Stepping && !f.Carry)
            {
                f.Locked = false;
                var sole = Crouching && toes != null && onToes != null && onToes.Length > 0;
                if (sole && f.HaveSole)
                {
                    var on = Lowest(want, rot, toe, foot, toes, onToes);
                    var s = Flat(ToeAt(f.SoleAnk, f.SoleRot, f.SoleToe, foot, toes, on) - ToeAt(want, rot, toe, foot, toes, on));
                    if (s.sqrMagnitude < 0.0025f) { want += s; f.Pin += s; b += s; }
                }
                else if (have && (at - b).sqrMagnitude < 0.0025f) { want += at - b; f.Pin += at - b; b = at; }
                f.BallAt = b; f.HaveAt = true;
                f.SoleAnk = want; f.SoleRot = rot; f.SoleToe = toe; f.HaveSole = sole;
                return;
            }
            f.HaveSole = false;
            var u = f.Carry ? Mathf.InverseLerp(f.CarryT0, f.CarryT1, Now) : Mathf.Clamp01(f.T);
            if (f.Down)
            {
                if (u > DownTravel && f.Locked) { var s = f.BallAt - b; want += s; f.Pin += s; f.CarryTo += s; b = f.BallAt; }
                f.Locked = u > DownTravel; f.BallAt = b; f.HaveAt = true;
                return;
            }
            var done = Travel(u);
            if (done < LandAt)
            {
                f.Locked = false;
                if (!have) return;
                var s = at - (b - (f.Pin - f.From));
                // (mend 1a) held at 5 cm, not dropped whole once it passes them: a foot the crossfade turns in the air passed them a third of the
                // way across and jumped 2.0-4.4 cm in one frame (the way down into cover, women: the rifle's, 7 today; the pistol's and the club's, 25 each once the loaded foot goes first)
                s = Vector3.ClampMagnitude(s, 0.05f);
                want += s * (1f - done); f.Pin += s * (1f - done);
                f.BallAt = at; f.HaveAt = true;   // (the ball's place as the step began)
                return;
            }
            if (f.HeelFirst) { f.BallAt = b; f.HaveAt = true; return; }
            if (f.Locked) { var s = f.BallAt - b; want += s; f.Pin += s; f.To += s; f.CarryTo += s; }
            else { f.BallAt = b; f.HaveAt = true; f.Locked = true; }
        }

        /// <summary>On the way down into the crouch, or in it.</summary>
        private bool Crouching => Current is "cover_down" or "cover_hold" or "cover_hold_long";

        /// <summary>(S) A point of the toes' own skin (in their bone's frame) with the ankle at a place, the foot and the toes turned so.</summary>
        private static Vector3 ToeAt(Vector3 ankle, Quaternion rot, Quaternion toe, Transform foot, Transform toes, Vector3 point)
            => ankle + Off(foot, foot.InverseTransformPoint(toes.position), rot) + toe * Vector3.Scale(point, toes.lossyScale);

        /// <summary>(S) The point of the toes' own skin (<see cref="SoleSkin.ToesL"/>) that is lowest so.</summary>
        private static Vector3 Lowest(Vector3 ankle, Quaternion rot, Quaternion toe, Transform foot, Transform toes, Vector3[] points)
        {
            var best = points[0]; var low = float.MaxValue; var scale = toes.lossyScale;
            foreach (var p in points) { var y = (toe * Vector3.Scale(p, scale)).y; if (y < low) { low = y; best = p; } }
            return best;
        }

        /// <summary>(release) How long until the full layer's take sets a foot its record lifts down again (s; far off if it does not).</summary>
        private float UntilDown(bool left)
        {
            if (Set == null || _a == null || _full < 0) return 0f;
            var info = _a.IsInTransition(_full) && _a.GetAnimatorTransitionInfo(_full).normalizedTime >= 0.5f ? _a.GetNextAnimatorStateInfo(_full) : _a.GetCurrentAnimatorStateInfo(_full);
            if (!Names.TryGetValue(info.shortNameHash, out var nm)) return 0f;
            var st = CombatMotion.State(nm);
            var facts = st != null ? Set.ClipOf(st.ClipFor(Female)) : null;
            var spans = facts == null ? null : left ? facts.DownL : facts.DownR;
            if (spans == null || spans.Length < 2) return 0f;
            var t = info.loop ? info.normalizedTime - Mathf.Floor(info.normalizedTime) : Mathf.Clamp01(info.normalizedTime);
            var best = 99f;
            for (var i = 0; i + 1 < spans.Length; i += 2)
            {
                if (t >= spans[i] && t <= spans[i + 1]) return 0f;
                if (spans[i] > t) best = Mathf.Min(best, spans[i] - t);
                else if (info.loop) best = Mathf.Min(best, spans[i] + 1f - t);
            }
            return best * Mathf.Max(1e-3f, info.length);
        }

        /// <summary>Whether a held foot's pin lies beyond its leg's reach: the hip joint to the ankle's place (the pin, at height
        /// <paramref name="y"/>) longer than the thigh and the shin, (H2 (b), ruled 2026-12-19) with the foot rolled onto its ball by
        /// as much as <see cref="Roll"/> allows.</summary>
        private bool Past(Foot f, Transform up, Transform lo, Transform foot, Vector3 heel, Vector3 ball, float y) => Over(f, up, lo, foot, heel, ball, y, Vector3.zero) > 0f;

        /// <summary>How far beyond its leg's reach with its heel raised (<see cref="Roll"/>) a held foot's pin lies (m; 0: in reach), at
        /// height <paramref name="y"/>, with the hip joint moved by <paramref name="hip"/> (world; moving the hip is moving the ankle's place
        /// the other way): (P1, ruled 2026-12-19) the take's own hips a step's time ahead (<see cref="HipsAhead"/>).</summary>
        private float Over(Foot f, Transform up, Transform lo, Transform foot, Vector3 heel, Vector3 ball, float y, Vector3 hip)
        {
            if (!f.Pinned || up == null || lo == null || foot == null) return 0f;
            var want = new Vector3(f.Pin.x, y, f.Pin.z) - hip; var rot = foot.rotation;
            return Roll(up, lo, foot, heel, ball, ref want, ref rot);
        }

        /// <summary>(P1b', ruled 2026-12-19 on p72d6u) How far beyond its leg's reach a held foot's pin lies (m; 0: in reach) with the foot
        /// at the take's own pitch of it, <paramref name="pitch"/> (laid as <see cref="Level"/> lays it: turned about the lower of its heel
        /// and ball, each over its ground; as the clip has it with no pitch), at height <paramref name="y"/>, with the hip joint moved by
        /// <paramref name="hip"/> (world). Step order is planning: judged before the foot rises onto its ball (<see cref="Roll"/>'s raise
        /// is H2's emergency reach, <see cref="Past"/>). (item 3 C, ruled 2026-12-20) No longer P1's judge (<see cref="Over"/> is).</summary>
        private float OverAt(Foot f, Transform up, Transform lo, Transform foot, Vector3 heel, Vector3 ball, float y, float ground, float? pitch, Vector3 hip)
        {
            if (!f.Pinned || up == null || lo == null || foot == null) return 0f;
            var want = new Vector3(f.Pin.x, y, f.Pin.z) - hip; var rot = foot.rotation;
            var h0 = want + Off(foot, heel, rot); var b0 = want + Off(foot, ball, rot);
            var v = b0 - h0; var len = v.magnitude; var fwd = Flat(v);
            if (pitch.HasValue && len >= 0.02f && fwd.sqrMagnitude >= 1e-6f)
            {
                var gh = GroundAt(h0, ground); var gb = GroundAt(b0, ground);
                var dy = gb - gh - len * Mathf.Sin(pitch.Value * Mathf.Deg2Rad);
                var to = fwd.normalized * Mathf.Sqrt(Mathf.Max(0f, len * len - dy * dy)) + Vector3.up * dy;
                var q = Quaternion.FromToRotation(v, to);
                var pv = b0.y - gb < h0.y - gh ? b0 : h0;
                want = pv + q * (want - pv);
            }
            var leg = Vector3.Distance(up.position, lo.position) + Vector3.Distance(lo.position, foot.position);
            return Mathf.Max(0f, Vector3.Distance(up.position, want) - leg);
        }

        /// <summary>(H2 (b), ruled 2026-12-19) A held foot whose ankle's place (<paramref name="want"/>, with the foot turned to
        /// <paramref name="rot"/>) is beyond its leg's reach is rolled onto its ball: turned heel up about its ball's point by the least that brings the
        /// ankle into reach, up to the heel <see cref="HeelRaise"/> over the ball (scaled by its heel-to-ball over <see cref="HeelBall"/>),
        /// its lowest sole point kept at its height. Sets the rolled place and rotation (<paramref name="rot"/> turned by the roll);
        /// returns how far beyond the leg's reach the ankle still is (m; 0: in reach).</summary>
        private float Roll(Transform up, Transform lo, Transform foot, Vector3 heel, Vector3 ball, ref Vector3 want, ref Quaternion rot)
        {
            if (up == null || lo == null || foot == null) return 0f;
            var hip = up.position; var leg = Vector3.Distance(hip, lo.position) + Vector3.Distance(lo.position, foot.position);
            var over = Vector3.Distance(hip, want) - leg;
            if (over <= 0f) return 0f;
            var h = want + Off(foot, heel, rot); var b = want + Off(foot, ball, rot);
            var v = h - b; var len = v.magnitude; var along = Flat(v);
            if (len < 1e-3f || along.sqrMagnitude < 1e-8f || HeelBall <= 0f) return over;
            var p0 = Mathf.Asin(Mathf.Clamp(v.y / len, -1f, 1f)); var pMax = Mathf.Asin(Mathf.Clamp01(HeelRaise / HeelBall));
            if (p0 >= pMax) return over;
            var low = Mathf.Min(h.y, b.y); var w0 = want; along.Normalize();
            Vector3 At(float pitch, out Quaternion q)
            {
                q = Quaternion.FromToRotation(v, along * (len * Mathf.Cos(pitch)) + Vector3.up * (len * Mathf.Sin(pitch)));
                return b + q * (w0 - b) + Vector3.down * Mathf.Max(0f, Mathf.Min(b.y + (q * v).y, b.y) - low);
            }
            // the solve's own straight leg (TwoBone.Solve's clamp, Limbs.cs:21): 2e-4 short of the leg bent each rolled knee 0.74 deg more
            // than that (K1 1.78 -> 2.52 deg in the women's guard, p72d5m)
            var top = At(pMax, out var qTop); var reach = leg - 1e-4f;
            if (Vector3.Distance(hip, top) > reach) { want = top; rot = qTop * rot; return Mathf.Max(0f, Vector3.Distance(hip, top) - leg); }
            float near = p0, far = pMax;
            for (var i = 0; i < 16; i++) { var m = 0.5f * (near + far); if (Vector3.Distance(hip, At(m, out _)) > reach) near = m; else far = m; }
            want = At(far, out var qr); rot = qr * rot;
            return 0f;
        }

        private static void Step(ref Foot f, Vector3 to, Vector3 ballOff, bool fixedTo = false) { f.Stepping = true; f.From = f.Pin; f.T = 0f; f.TU = 0f; f.Hurry = false; f.HeelFirst = HeelFirst(f.Pin, to, ballOff); f.HaveTo = fixedTo; f.To = to; }

        /// <summary>
        /// (R3, ruled 2026-12-19) A step's (or a carry's) shape: the heel and the ball of the sole each on its own arc (<see cref="StepLift"/>
        /// high, easing off the floor and onto it), the foot turned about the lower of the two by their difference (<see cref="Shape"/>),
        /// and its travel (<see cref="Travel"/>) from the ball's leaving to the first point's landing. Lifted flat, the whole sole left the
        /// floor at once and straight up and met it at once: the first and last frames of each carry held both soles 1.7-2.4 cm over the
        /// floor (F1 in hit, crouch and yield; TheFightsFeet), and a step rose 0.4-2.9 cm before it moved (F1, the yield's women).
        /// <list type="bullet">
        /// <item>Lift-off: the heel first and the ball last, the foot rolling about the ball (Mesquita et al. 2023, Eur J Appl Physiol:
        /// "Humans are amongst few animals that step first on the heel, and then roll on the ball of the foot and toes"; De Cock et al.
        /// 2004, Gait &amp; Posture: "After heel off, the forefoot started to push off"). The ball holds through the peel and leaves
        /// already travelling: over 56 lift-offs in the set's own captured steps (step_*, sidestep_*; the swings are the capture's) the
        /// ball moved 0.0 cm (median) while the heel peeled, then left at 56 cm/s across and 29 cm/s up (median; across the faster in
        /// 79%), and the ankle had gone 9.2 cm (median) by the time the lower sole point was 3 cm up.</item>
        /// <item>Landing, by the step's direction against the foot's own: heel first stepping forward (the same; De Cock: roll-over "started
        /// with heel contact"); ball first stepping back: backward gait is forward gait reversed in time (Grasso et al. 1998, J Neurophysiol:
        /// "the waveforms of all elevation angles in BW gait were essentially time reversed relative to the corresponding waveforms in FW
        /// gait"; Thorstensson 1986, Exp Brain Res); ball first stepping across or in place, the fighting stance's own (forefoot loading in
        /// lateral shuffles, Huang et al. 2011, Scand J Med Sci Sports, and in boxers' punches, Sha et al. 2026, Sensors; court-sport floor
        /// landings turn about a forefoot fulcrum in 69%, Bagehorn et al. 2024, Am J Sports Med). Forward: within 45 deg of the foot's own
        /// forward.</item>
        /// </list>
        /// </summary>
        private void Arcs(ref Foot f, float t, float k)
        {
            // (F4, F2) the last point off the floor and the first one down leave and meet it sharply (a sine), so the ball is clear, or still,
            // while the foot travels (eased, it was within 2.5 cm of the floor at 11-69 cm/s on the first and last travelling frames); the
            // other point eases (the sine squared), so the heel stands no higher over the ball than it did
            float Arc(float t0, float t1, bool offSharp, bool onSharp)
            {
                if (t <= t0 || t >= t1) return 0f;
                var u = (t - t0) / (t1 - t0); var x = Mathf.Sin(Mathf.PI * u);
                return StepLift * k * ((u < 0.5f ? offSharp : onSharp) ? x : x * x);
            }
            f.LiftH = Arc(0f, f.HeelFirst ? 1f - PeelShare : 1f, false, f.HeelFirst);
            f.LiftB = Arc(PeelShare, f.HeelFirst ? 1f : 1f - PeelShare, true, !f.HeelFirst);
        }

        /// <summary>(R3) The share of a step's travel done at its time <paramref name="t"/>: none while the heel peels, all once the first
        /// point lands, eased in and out between (with the arcs easing off the floor, the ball leaves along a slant, not straight up).</summary>
        private float Travel(float t) { var u = Mathf.Clamp01((t - PeelShare) / (1f - 2f * PeelShare)); return u * u * u * (10f - 15f * u + 6f * u * u); }

        /// <summary>(R3) A step lands heel first when it goes forward: within 45 deg of the foot's own forward (its ball from its ankle).</summary>
        private static bool HeelFirst(Vector3 from, Vector3 to, Vector3 ballOff)
        {
            var d = Flat(to - from);
            return d.sqrMagnitude > 1e-6f && ballOff.sqrMagnitude > 1e-6f && Vector3.Dot(d.normalized, ballOff.normalized) >= 0.7071f;
        }

        /// <summary>(R3) A sole point's offset from the ankle with the foot turned to <paramref name="rot"/> (the point in the foot
        /// bone's frame, <paramref name="local"/>).</summary>
        private static Vector3 Off(Transform foot, Vector3 local, Quaternion rot) => rot * (Quaternion.Inverse(foot.rotation) * (foot.TransformPoint(local) - foot.position));

        /// <summary>
        /// (the take-pitch rule, ruled 2026-12-19 after p72d6t; it replaces R3's sole laid flat) A pinned foot at the take's own pitch of it
        /// (<see cref="TakePitch"/>): turned about its lowest sole point (the heel, the ball or the toe tip, each over the ground under it),
        /// which stays, until the heel stands over the ball, each over its own ground, by the take's rise (the heel-to-ball length by the
        /// pitch's sine); eased in over 0.1 s as a pin takes the foot and out as it lets it go; turned only as far as the leg still reaches
        /// the ankle (as the build's plant pass turns a foot), and left as the clip has it where it is out of reach as the clip has it too or
        /// no take has its pitch baked. (V2, ruled 2026-12-22) The lowest sole point is that of the whole sole (<see cref="SoleSkin.FootL"/>), and
        /// turned the foot stands as high over its ground as before: about the lowest of the three marks, up to 4 cm over the skin of a foot
        /// that is tilted, the turn put it into the floor (99 of 100 held feet that sank did so here). The ankle is what the leg gives. Only what the crossfade adds is taken out: a foot is laid flat only
        /// where the take has it flat (held as the crossfade drew it, a foot waiting while the other was in the air stood on its ball with
        /// its heel 1.1-1.5 cm up, the yield's women, where the take has it flat), and a toe-stand the take holds keeps its pitch (laid flat,
        /// the kneeling foot's bent toes went into the floor and the toe tip, (b'), lifted the whole foot 4.8 cm: crouch:rifle men, p72d6t).
        /// </summary>
        private void Level(ref Foot f, float? pitch, Transform foot, Transform toes, Vector3 tip, bool haveTip, Transform up, Transform lo, Vector3 heel, Vector3 ball, float ground, float dt, ref Vector3 want, ref Quaternion rot, ref Quaternion toe, Vector3[] onFoot, Vector3[] onToes)
        {
            var target = f.Pinned && f.W >= 1f && pitch.HasValue ? 1f : 0f;
            if (pitch.HasValue) f.Pitch = pitch.Value;
            f.Lay = _drawnAgain ? target : Mathf.MoveTowards(f.Lay, target, dt / 0.1f);
            if (f.Lay <= 0f || foot == null) return;
            var h0 = want + Off(foot, heel, rot); var b0 = want + Off(foot, ball, rot);
            var v = b0 - h0; var len = v.magnitude; var fwd = Flat(v);
            if (len < 0.02f || fwd.sqrMagnitude < 1e-6f) return;
            var gh = GroundAt(h0, ground); var gb = GroundAt(b0, ground);
            var rise = len * Mathf.Sin(f.Pitch * Mathf.Deg2Rad);   // the take's heel over its ball
            var d = (h0.y - gh) - (b0.y - gb) - rise;   // what the crossfade adds
            if (Mathf.Abs(d) < 1e-4f) return;
            var dy = gb - gh - rise;   // the ball over the heel, turned
            var to = fwd.normalized * Mathf.Sqrt(Mathf.Max(0f, len * len - dy * dy)) + Vector3.up * dy;
            var q = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(v, to), f.Lay);
            // the lowest sole point stays: the heel, the ball or the toe tip turned with the toes, each over its own ground
            var p = h0; var low = h0.y - gh;
            if (b0.y - gb < low) { p = b0; low = b0.y - gb; }
            if (haveTip && toes != null)
            {
                var t0 = want + Off(foot, foot.InverseTransformPoint(toes.position), rot) + toe * (Quaternion.Inverse(toes.rotation) * (toes.TransformPoint(tip) - toes.position));
                if (t0.y - GroundAt(t0, ground) < low) p = t0;
            }
            Vector3 a0 = want; Quaternion r0 = rot, k0 = toe; var whole = onFoot != null && onToes != null && toes != null;
            if (whole) low = SoleLowest(a0, r0, k0, foot, toes, onFoot, onToes, h0, b0, gh, gb, out p);
            Vector3 Laid(Quaternion by)
            {
                var to_ = p + by * (a0 - p);
                if (whole) to_.y += low - SoleLowest(to_, by * r0, by * k0, foot, toes, onFoot, onToes, h0, b0, gh, gb, out _);
                return to_;
            }
            var w = Laid(q);
            if (up != null && lo != null)
            {
                var leg = (Vector3.Distance(up.position, lo.position) + Vector3.Distance(lo.position, foot.position)) * 0.998f;
                if (Vector3.Distance(up.position, w) > leg)
                {
                    if (Vector3.Distance(up.position, want) > leg) return;   // out of reach as the clip has it too: left so
                    float a = 0f, b = 1f;
                    for (var i = 0; i < 12; i++) { var m = 0.5f * (a + b); if (Vector3.Distance(up.position, Laid(Quaternion.Slerp(Quaternion.identity, q, m))) <= leg) a = m; else b = m; }
                    q = Quaternion.Slerp(Quaternion.identity, q, a); w = Laid(q);
                }
            }
            want = w; rot = q * rot; toe = q * toe;
        }

        /// <summary>(V2) A foot's lowest point over its ground (m) and where it is, of its whole sole (<see cref="SoleSkin.FootL"/>,
        /// <see cref="SoleSkin.ToesL"/>), with the ankle at <paramref name="ankle"/> and the foot and toes turned to <paramref name="rot"/> and
        /// <paramref name="toe"/>. The ground under a point: the heel's (<paramref name="gh"/>) to the ball's (<paramref name="gb"/>) by how far along it lies.</summary>
        private static float SoleLowest(Vector3 ankle, Quaternion rot, Quaternion toe, Transform foot, Transform toes, Vector3[] onFoot, Vector3[] onToes, Vector3 heel, Vector3 ball, float gh, float gb, out Vector3 at)
        {
            var low = float.MaxValue; var best = ankle; var along = Flat(ball - heel); var l2 = Mathf.Max(1e-6f, along.sqrMagnitude); var level = Mathf.Abs(gb - gh) < 1e-5f;
            void Over(Vector3 from, Quaternion by, Vector3 scale, Vector3[] points)
            {
                foreach (var p in points)
                {
                    var x = from + by * Vector3.Scale(p, scale); var h = x.y - (level ? gh : Mathf.Lerp(gh, gb, Vector3.Dot(Flat(x - heel), along) / l2));
                    if (h < low) { low = h; best = x; }
                }
            }
            Over(ankle, rot, foot.lossyScale, onFoot);
            Over(ankle + Off(foot, foot.InverseTransformPoint(toes.position), rot), toe, toes.lossyScale, onToes);
            at = best; return low;
        }

        /// <summary>(R3) A stepping foot's ankle target and turn from its heel's and ball's arcs (<see cref="Arcs"/>), from its sole as
        /// <see cref="Level"/> laid it: turned about the lower of the two (the one on or nearer the floor stays where it is), about the
        /// foot's own across axis, by the angle whose sine is their difference over the heel-to-ball length, and lifted by the lower
        /// one's arc.</summary>
        private static void Shape(in Foot f, Transform foot, Vector3 heel, Vector3 ball, ref Vector3 want, ref Quaternion rot)
        {
            if (foot == null || (f.LiftH <= 0f && f.LiftB <= 0f)) return;
            var h0 = want + Off(foot, heel, rot); var b0 = want + Off(foot, ball, rot);
            var fwd = Flat(b0 - h0); var len = (b0 - h0).magnitude;
            var low = Mathf.Min(f.LiftH, f.LiftB);
            if (len < 0.02f || fwd.sqrMagnitude < 1e-6f) { want.y += Mathf.Max(f.LiftH, f.LiftB); return; }
            var q = Quaternion.AngleAxis(Mathf.Asin(Mathf.Clamp((f.LiftH - f.LiftB) / len, -1f, 1f)) * Mathf.Rad2Deg, Vector3.Cross(Vector3.up, fwd.normalized));
            var p = f.LiftH <= f.LiftB ? h0 : b0;
            want = p + Vector3.up * low + q * (want - p);
            rot = q * rot;
        }

        /// <summary>(item 4, ruled 2026-12-19 on p72d6w) Where the full layer's crossfade into a state that pins has each foot when it ends: that
        /// state's plant on this skeleton (<see cref="CombatSet.PlantOf"/>) at its normalized time then, flat, read as <see cref="Carries"/> reads a
        /// carry's CarryTo. False out of a crossfade, into a state that does not pin, or with no plant baked.</summary>
        private bool FadePlants(out Vector3 toL, out Vector3 toR, out float left)
        {
            toL = toR = Vector3.zero; left = 0f;
            if (_full < 0 || _a == null || Set == null || _skel == null || !_a.IsInTransition(_full)) return false;
            var next = _a.GetNextAnimatorStateInfo(_full);
            if (!Names.TryGetValue(next.shortNameHash, out var name)) return false;
            var s = CombatMotion.State(name);
            if (s == null || !Pins(s.Gate)) return false;
            var tr = _a.GetAnimatorTransitionInfo(_full);
            left = (1f - tr.normalizedTime) * (tr.durationUnit == DurationUnit.Fixed ? tr.duration : tr.duration * _a.GetCurrentAnimatorStateInfo(_full).length);
            var tEnd = next.normalizedTime + left / Mathf.Max(1e-3f, next.length);
            tEnd = next.loop ? tEnd - Mathf.Floor(tEnd) : Mathf.Clamp01(tEnd);
            if (!Set.PlantOf(s.ClipFor(Female), _skel, tEnd, out var pl, out var pr)) return false;
            toL = Flat(_a.transform.TransformPoint(pl)); toR = Flat(_a.transform.TransformPoint(pr));
            return true;
        }

        private float _fold;
        /// <summary>(D, docs/qa/picks/feet26.txt) How far the hips must come up for a leg on its foot's place to fold no deeper than the woman recorded did (m; 0 for a foot in the air, a leg the take does not fold
        /// deep, or one that is not past it). The game lays a foot flat on its ground, its ankle a little higher than the take's, and left the hips where the take has them: the knee folded up to 2 degrees past
        /// the recorded one, over what a real knee does on six of the 25 women. The hips give instead.</summary>
        private static float Fold(in Foot f, float bend, Transform up, Transform lo, Transform foot, Vector3 want)
        {
            if (!f.Pinned || f.Stepping || f.Carry || float.IsNaN(bend) || bend <= FoldFrom) return 0f;
            float a = Vector3.Distance(up.position, lo.position), b = Vector3.Distance(lo.position, foot.position), v = up.position.y - want.y;
            var own = a * a + b * b + 2f * a * b * Mathf.Cos(bend * Mathf.Deg2Rad);   // (the take's hip from its ankle, squared)
            var rise = Mathf.Sqrt(Mathf.Max(0f, own - Flat(up.position - want).sqrMagnitude)) - v;
            return Mathf.Clamp(rise, 0f, FoldMost) * Mathf.InverseLerp(FoldFrom, FoldFrom + 20f, bend);
        }
        private const float FoldFrom = 120f, FoldMost = 0.03f;

        /// <summary>
        /// (Z, 2026-12-27: docs/qa/picks/feet24.txt) Where each of a woman's ankles stands once she is down in a crouch: her take's ankles at the end of its play
        /// (<see cref="CombatSet.PlantOf"/> at the row's cut) under the body where its own path leaves it (<see cref="AppliedSteps"/>). Her feet are set down there, and one has
        /// fallen behind only when it is off that place: her take brings the whole body 3 cm back after its feet are down, and read as the crossfade ended, the feet landed 3 to
        /// 5 cm ahead of where she then stood and had to be moved once more. False but on her way down.
        /// </summary>
        private bool Settles(out Vector3 toL, out Vector3 toR)
        {
            toL = toR = Vector3.zero;
            if (!Female || Current != "cover_down" || Set == null || _skel == null || _a == null || Body == null) return false;
            var s = CombatMotion.State(Current); var clip = s?.ClipFor(true);
            if (clip == null || !AppliedSteps.TryGet(clip, Current, out var row) || row == null || row.Turns || !Set.PlantOf(clip, _skel, (float)row.Cut, out var pl, out var pr)) return false;
            var still = Vector3.zero;   // (what is left of the body's way: none for a play in place or held)
            if (_applied == Current && _anchored && _appliedPlay == _plays) { if (_appliedPlay != _heldRootPlay) still = Flat(PathAt(row.Cut, out _) - Body.position); }
            else if (!s.InPlace) still = Quaternion.Euler(0f, Body.eulerAngles.y, 0f) * new Vector3((float)row.X, 0f, (float)row.Z) * (float)(_a.humanScale * _a.transform.lossyScale.y / row.HumanScale);
            toL = Flat(_a.transform.TransformPoint(pl)) + still; toR = Flat(_a.transform.TransformPoint(pr)) + still;
            return true;
        }

        /// <summary>(K1 a) A foot's ball from its ankle, flat, as the clip has the foot now.</summary>
        private static Vector3 BallOff(Transform foot, Vector3 ball) => Flat(foot.TransformPoint(ball) - foot.position);

        /// <summary>(K1 b (2), ruled 2026-12-04) Once both feet are held in the full layer's crossfade into a state that pins, each pinned foot is
        /// carried over the crossfade to where the incoming clip has it when the crossfade ends (its own plant, baked beside its turn on
        /// this skeleton: <see cref="CombatSet.PlantOf"/>, at the incoming state's normalized time then). (N1 a, ruled 2026-12-04) A foot
        /// whose plant there is past the pin's hold (<see cref="Replant"/>) is lifted from the crossfade's start and set down there; within
        /// it the foot stays pinned (a carry slid on the ground was a planted foot sliding: 16% of T58's fast planted frames). One foot is
        /// lifted at a time (the farther: the other steps after it has landed, K1 b (1)). A state with no baked plant, or a foot mid-step,
        /// is left to the steps. (Item 5, ruled 2026-12-19) A carry decided late, once the other foot has landed from the crossfade before,
        /// still takes at least a step's time (<see cref="StepTime"/>) and may outlast the crossfade: what was left of it (two frames)
        /// lifted a foot 5 cm and set it 3 cm away at once. (R2, ruled 2026-12-19) The foot carried first is the one whose leg the
        /// incoming pose leaves out of reach (its hip joint where the incoming clip has it, <see cref="CombatSet.HipsOf"/>, further from
        /// the foot where it stands than the leg is long), so the foot that bears the weight meanwhile is one the incoming pose can
        /// reach (with both so left, the one left further out of it); with neither, the farther as before.</summary>
        private void Carries(float k)
        {
            if (_full < 0 || !_a.IsInTransition(_full)) { _carriedFor = 0; _upFor = 0; return; }
            if (Passing) return;   // (W) (asked again next frame, of the state the play goes to)
            var next = _a.GetNextAnimatorStateInfo(_full);
            if (next.fullPathHash == _carriedFor) return;
            if (!Names.TryGetValue(next.shortNameHash, out var name)) { _carriedFor = next.fullPathHash; return; }
            var s = CombatMotion.State(name);
            if (s == null || !Pins(s.Gate) || Set == null || _skel == null) { _carriedFor = next.fullPathHash; return; }
            // (E, feet pick 18, 2026-12-27: docs/qa/picks/feet18.txt) a woman coming up out of a crouch: the foot she stands on keeps its heading from the crossfade's first frame, whatever the other does
            // then, and turns in the air with its next step. The crossfade turned it 28 degrees on the floor in a quarter of a second, over the edge of its ball (cover-up record 1)
            if (Female && _upFor != next.fullPathHash)
            {
                _upFor = next.fullPathHash;
                if (s.Gate != "crouch" && Names.TryGetValue(_a.GetCurrentAnimatorStateInfo(_full).shortNameHash, out var came) && CombatMotion.State(came)?.Gate == "crouch")
                {
                    if (_fl.Pinned && !_fl.Keep) { _fl.Keep = true; _fl.HaveHead = false; }
                    if (_fr.Pinned && !_fr.Keep) { _fr.Keep = true; _fr.HaveHead = false; }
                }
            }
            // (item 1) decided on the first frame both feet are down and held (never both off the ground, K1 b (1)); until then asked again
            var ground = _fl.Pinned && !_fl.Stepping && _fr.Pinned && !_fr.Stepping;
            if (!ground) return;
            _carriedFor = next.fullPathHash;
            var tr = _a.GetAnimatorTransitionInfo(_full);
            var left = (1f - tr.normalizedTime) * (tr.durationUnit == DurationUnit.Fixed ? tr.duration : tr.duration * _a.GetCurrentAnimatorStateInfo(_full).length);
            var tEnd = next.normalizedTime + left / Mathf.Max(1e-3f, next.length);
            tEnd = next.loop ? tEnd - Mathf.Floor(tEnd) : Mathf.Clamp01(tEnd);
            if (!Set.PlantOf(s.ClipFor(Female), _skel, tEnd, out var pl, out var pr)) return;
            var root = _a.transform;
            var toL = Flat(root.TransformPoint(pl)); var toR = Flat(root.TransformPoint(pr));
            var dL = _fl.Pinned ? Flat(toL - _fl.Pin).magnitude : 0f; var dR = _fr.Pinned ? Flat(toR - _fr.Pin).magnitude : 0f;
            var hold = Replant * k;
            // (R2, ruled 2026-12-19) a foot held where it stands while the hips go to the incoming pose: its hip joint there against its
            // ankle on its pin (at the incoming ankle's height) and the leg's length (thigh and shin). Carried by distance alone, the farther
            // foot went first and the other bore the weight out of its leg's reach: the two-bone solve drew it straight (knee 1.8 deg) and
            // its foot left the floor, 0.7-6.0 cm, while the carried one was in the air (7 of the 12 support feet that lifted in
            // FeetTrace74, the hip 1-8% past the leg)
            float Reach(Foot f, Vector3 hip, Vector3 ankle, Transform up, Transform lo, Transform foot) => !f.Pinned || up == null || lo == null || foot == null ? 0f
                : Vector3.Distance(root.TransformPoint(hip), new Vector3(f.Pin.x, root.TransformPoint(ankle).y, f.Pin.z))
                  / Mathf.Max(1e-3f, Vector3.Distance(up.position, lo.position) + Vector3.Distance(lo.position, foot.position));
            var rL = 0f; var rR = 0f;
            if (Set.HipsOf(s.ClipFor(Female), _skel, tEnd, out var hl, out var hr)) { Stood(s, tEnd, ref hl, ref hr); rL = Reach(_fl, hl, pl, _upL, _loL, _footL); rR = Reach(_fr, hr, pr, _upR, _loR, _footR); }
            var leftFirst = rL > 1f || rR > 1f ? rL >= rR : dL >= dR;
            // (the loaded foot first) both feet due, and neither leg out of its reach (or both, by as much as each other to within
            // Replant): the foot the incoming pose loads as the carried foot lands goes first. The other, unloaded then, can still step
            // after it; a loaded foot left for later may step only past StepReach, and stood up to 4.8 cm off its place until the next
            // crossfade lifted it at full crouch (l7c, crouch:rifle, frames 197-214: Kb 150.1-150.9, C1 2.9 cm)
            // (mend 3) only where the incoming take's own record keeps the other foot down until the carry lands: else the take itself lifts the
            // foot left to stand while this one is in the air (the men's fists' relax, fist_relax_accad, whose right foot is off the ground for its
            // first 0.53 s: both feet off it, 54 of 54 men, the crouch pick's tree f)
            var takes = leftFirst;
            if (dL > hold && dR > hold)
            {
                float Leg(Transform up, Transform lo, Transform foot) => up == null || lo == null || foot == null ? 0f : Vector3.Distance(up.position, lo.position) + Vector3.Distance(lo.position, foot.position);
                var even = rL > 1f || rR > 1f ? rL > 1f && rR > 1f && Mathf.Abs(rL * Leg(_upL, _loL, _footL) - rR * Leg(_upR, _loR, _footR)) < hold : true;
                if (LoadsLeft(s.ClipFor(Female), next, Mathf.Max(left, StepTime), out var loadL) && even && StaysDown(s.ClipFor(Female), next, !loadL, Mathf.Max(left, StepTime))) takes = loadL;
            }
            // (mend 1b) the two feet of a carry whose order the rule changed keep their headings through it (Heading): the standing foot turned with
            // the crossfade's blend of two stances and slid its ball (F4: Medical_Female_01's left foot, 42 cm/s), which no foot on the ground does. Only
            // these two, not every held foot of the fight: that costs a new failing F4 in the yield, which this rule does not
            // touch (combat:yield:unarmed, Male_Adult_20, cap_Military_Male_02n and _03n, cap_Police_Male_01n: worst 52.6 cm/s to 88-93, the foot pick)
            if (leftFirst != takes) { leftFirst = takes; _fl.Keep = _fr.Keep = true; _fl.HaveHead = _fr.HaveHead = false; }
            // the state the crossfade leaves
            var leaves = Names.TryGetValue(_a.GetCurrentAnimatorStateInfo(_full).shortNameHash, out var gone) ? CombatMotion.State(gone)?.Gate : null;
            // (P, feet pick 17, 2026-12-27: docs/qa/picks/feet17.txt) out of a throw the first step widens the stance: nobody steps back from one with the feet side by side
            if (leaves == "throw" && dL > hold && dR > hold && WidensFirst(!leftFirst, toL, toR, hold)
                && Out(leftFirst, root.TransformPoint(leftFirst ? pl : pr).y, root.TransformPoint(leftFirst ? hl : hr)) <= 0f && StaysDown(s.ClipFor(Female), next, leftFirst, Mathf.Max(left, StepTime))) leftFirst = !leftFirst;
            // (N, feet pick 9, 2026-12-26: docs/qa/picks/feet9.txt) nor does the foot a throw leaves someone standing on: its heading is 45 degrees and more from the guard's, and the crossfade back
            // turned it there on the floor in a quarter of a second, its heel sweeping at 50-60 cm/s, before it stepped. It stays as it stands, and turns in the air with its step
            if (leaves == "throw") { _fl.Keep = _fr.Keep = true; _fl.HaveHead = _fr.HaveHead = false; }
            // (D, feet pick 11, 2026-12-26: docs/qa/picks/feet11.txt; held on all 54 men, out on the women) nor a man's standing foot as he goes down into a crouch or comes up out of one: the crossfade turned it
            // on the floor, some 20 degrees going down and 30-40 coming up, and it stepped straight after
            if (!Female && (s.Gate == "crouch") != (leaves == "crouch")) { _fl.Keep = _fr.Keep = true; _fl.HaveHead = _fr.HaveHead = false; }
            // (Z) which foot goes first is settled by where the crossfade leaves them, as for everybody: only where they land is hers
            if (Settles(out var downL, out var downR)) { toL = downL; toR = downR; dL = _fl.Pinned ? Flat(toL - _fl.Pin).magnitude : 0f; dR = _fr.Pinned ? Flat(toR - _fr.Pin).magnitude : 0f; }
            var liftL = dL > hold && leftFirst; var liftR = dR > hold && !liftL;
            if (liftL) Carry(ref _fl, toL, Now + Mathf.Max(left, StepTime), BallOff(_footL, _ballL));
            if (liftR) Carry(ref _fr, toR, Now + Mathf.Max(left, StepTime), BallOff(_footR, _ballR));
        }

        /// <summary>
        /// (P, feet pick 17) Whether going first with the other foot than the one chosen (<paramref name="left"/>: with the left) widens a stance the chosen one leaves as narrow as it is: each foot's place across the body, the
        /// one still standing on its pin, the other where it lands. By the farther foot first, a woman's left came back beside her right after a throw with a pistol or a two-handed club, 16 cm from it, and stood there a
        /// quarter of a second before the right went out to its place (record 1: 25 of 25 women; with the other three weapons the right goes first and she stands 32 cm wide after the first step).
        /// </summary>
        private bool WidensFirst(bool left, Vector3 toL, Vector3 toR, float hold)
        {
            var side = Flat(_a.transform.right).normalized; float Across(Vector3 l, Vector3 r) => Mathf.Abs(Vector3.Dot(l - r, side));
            var now = Across(_fl.Pin, _fr.Pin); var withLeft = Across(toL, _fr.Pin); var withRight = Across(_fl.Pin, toR);
            float chosen = left ? withRight : withLeft, other = left ? withLeft : withRight;
            return chosen <= now + hold && other > chosen + hold;
        }

        /// <summary>(P) How far beyond its leg's reach, its heel raised as far as <see cref="Roll"/> allows, the foot left standing would be with its hip joint where the incoming pose has it (m; 0: in reach).</summary>
        private float Out(bool left, float ankle, Vector3 hip) => left
            ? Over(_fl, _upL, _loL, _footL, _heelL, _ballL, ankle, hip - _upL.position) : Over(_fr, _upR, _loR, _footR, _heelR, _ballR, ankle, hip - _upR.position);

        /// <summary>Whether a clip's own record keeps a foot down from now for <paramref name="secs"/> seconds (<see cref="DownOver"/>; a clip with
        /// no record counts as down).</summary>
        private bool StaysDown(string clip, AnimatorStateInfo at, bool left, float secs)
        {
            var facts = Set.ClipOf(clip); var spans = facts == null ? null : left ? facts.DownL : facts.DownR;
            if (spans == null || spans.Length < 2) return true;
            var t = at.loop ? at.normalizedTime - Mathf.Floor(at.normalizedTime) : Mathf.Clamp01(at.normalizedTime); var span = secs / Mathf.Max(1e-3f, at.length);
            return DownOver(spans, t, at.loop ? Mathf.Min(span, 1f) : Mathf.Min(span, 1f - t));
        }

        /// <summary>Whether the left foot is the one a clip loads <paramref name="after"/> seconds on (K1 a's reading, on the clip's own baked hip
        /// joints and ankles on this skeleton: the straighter knee; within <see cref="LoadKnee"/>, the foot nearer under the hips).</summary>
        private bool LoadsLeft(string clip, AnimatorStateInfo at, float after, out bool left)
        {
            left = false;
            var t = at.normalizedTime + after / Mathf.Max(1e-3f, at.length);
            t = at.loop ? t - Mathf.Floor(t) : Mathf.Clamp01(t);
            if (_upL == null || _loL == null || _footL == null || _upR == null || _loR == null || _footR == null) return false;
            if (!Set.PlantOf(clip, _skel, t, out var fl, out var fr) || !Set.HipsOf(clip, _skel, t, out var hl, out var hr)) return false;
            var root = _a.transform;
            float Bend(Vector3 hip, Vector3 foot, Transform up, Transform lo, Transform an)
            {
                float a = Vector3.Distance(up.position, lo.position), b = Vector3.Distance(lo.position, an.position), d = Vector3.Distance(root.TransformPoint(hip), root.TransformPoint(foot));
                return 180f - Mathf.Acos(Mathf.Clamp((a * a + b * b - d * d) / Mathf.Max(1e-6f, 2f * a * b), -1f, 1f)) * Mathf.Rad2Deg;
            }
            float kl = Bend(hl, fl, _upL, _loL, _footL), kr = Bend(hr, fr, _upR, _loR, _footR); var mid = (hl + hr) * 0.5f;
            left = Mathf.Abs(kl - kr) >= LoadKnee ? kl < kr : Flat(fl - mid).magnitude <= Flat(fr - mid).magnitude;
            return true;
        }

        private void Carry(ref Foot f, Vector3 to, float t1, Vector3 ballOff)
        {
            f.Carry = true; f.Stepping = true; f.Hurry = false; f.From = f.Pin; f.CarryTo = to; f.CarryT0 = Now; f.CarryT1 = t1;
            f.HeelFirst = HeelFirst(f.Pin, to, ballOff);   // (R3)
        }

        // ------------------------------------------------------------------------------------------- springs

        private void Springs(float dt)
        {
            if (dt <= 0f) return;
            if (_drawnAgain) { _hitA = _hitV = Vector3.zero; _kick = _kickV = 0f; _recoil = 0f; }   // (K3) drawn again: at rest
            // the hit: a damped spring back to the pose
            // (each stepped exactly, Spring: the explicit step it replaces, v += a dt then x += v dt, grew without bound on any
            // frame over 40 ms (the kick) or 64 ms (the hit), to infinity and then NaN: on 85 ms frames a pistol's kick went to NaN
            // and stayed there, and its next aim put the grip at NaN, KnockTests on 71ce5403, 2026-11-28)
            Spring(ref _hitA.x, ref _hitV.x, HitOmega, HitDamp, dt);
            Spring(ref _hitA.y, ref _hitV.y, HitOmega, HitDamp, dt);
            Spring(ref _hitA.z, ref _hitV.z, HitOmega, HitDamp, dt);
            Spring(ref _kick, ref _kickV, KickOmega, KickDamp, dt);
            // a long gun's recoil (a kick k settling as exp(-t / 0.1 s)): the body goes back with the gun as one, the trunk turns with it and the shoulder gives a little. (As author.py had it, the chest
            // pitched back k° and the shoulder 1.2 k° over a trunk that stood still: the gun sank 0.3 cm a degree and the hand went 0.36 back and 0.2 across into the vest's front, C1,
            // up to 1.6 cm in a burst; docs/qa/picks/kickrec1.txt)
            // (H3 aim:rifle_burst, 2026-12-22) the head nods back 0.4 k° about the face's own right. About the body's, 0.17-0.19 k° of it was a lean to one side (the face stands
            // 25-28° off it in a long gun's aim), put on after the gaze (order 0) had held the lean to the stance's limit (K11: 16.00° at the gaze, 16.53° after this, nine women).
            if (_recoil > 0.01f)
            {
                var r = RightAx;
                var head = _head != null ? _head.rotation : Quaternion.identity;
                RockBack(KickBack * _recoil);
                // (from the lowest trunk bone above the legs, as a hit's turn below)
                var trunk = _lean != null ? _lean : _chest;
                if (trunk != null) trunk.rotation = Quaternion.AngleAxis(KickTurn * _recoil, Vector3.up) * trunk.rotation;
                if (_head != null) _head.rotation = Quaternion.AngleAxis(-0.4f * _recoil, _gaze != null ? head * _gaze.FaceReference * Vector3.right : r) * head;
                if (_shoulderR != null) _shoulderR.rotation = Quaternion.AngleAxis(KickShoulder * _recoil, Vector3.up) * _shoulderR.rotation;
                _recoil *= Mathf.Exp(-dt * Rate / 0.1f);
            }
            else _recoil = 0f;
            if (_hitA.sqrMagnitude < 1e-4f && _hitV.sqrMagnitude < 1e-3f) { _hitA = _hitV = Vector3.zero; return; }
            var fwd = Front; var right = RightAx;
            Quaternion Turn(float k) =>
                // (+x leans back: a positive turn about the right axis tips the top forward in Unity's frame)
                Quaternion.AngleAxis(-_hitA.x * k, right) * Quaternion.AngleAxis(_hitA.y * k, Vector3.up) * Quaternion.AngleAxis(_hitA.z * k, fwd);
            // (from the lowest trunk bone above the legs: the Spine on these rigs carries the legs, and turned it swung the feet)
            if (_lean != null && _lean != _chest) _lean.rotation = Turn(_hitSpine * 0.5f) * _lean.rotation;
            if (_chest != null) _chest.rotation = Turn((_hitChest + (_lean == _chest ? _hitSpine : 0f)) * 0.5f) * _chest.rotation;
            if (_head != null) _head.rotation = Turn(_hitHead * 0.6f) * _head.rotation;
        }

        // ------------------------------------------------------------------------------------------- the hands

        // ------------------------------------------------------------------------------------------- the held arms (item 3a)

        /// <summary>One Reach_ the fight asks of an arm this frame (Limbs.cs Hand.Reach_'s inputs).</summary>
        private struct HeldArm { public bool On; public float W; public Vector3 Centre; public Quaternion Palm; public Vector3? Pole; }
        /// <summary>This frame's requests in the order Hands applied them: the main hand's ready hold (0), the pistol's grip (1), the
        /// rifle's aim (2); the off hand's pistol support (3); the off hand on grip_off (4: <see cref="_offReqW"/>, read from the
        /// main hand as it ends up).</summary>
        private readonly HeldArm[] _req = new HeldArm[4];
        private float _offReqW; private Vector3? _offReqPole;

        // (V114: a long gun taken up after a throw. The weapon is back in the hand while the thrower still comes back onto their feet; both hands go to the ready's hold from there on.)
        private const float TakeUpAfter = 0.1f, OffHandAfter = 0.1f, TakeUpTime = 0.6f;   // s: from the draw to the main hand's setting off, from that to the off hand's, and what either takes
        private const float TakeUpOut = 0.05f;    // m: how far out in front of the body the hands' way goes, half-way up
        private const float TakeUpStay = 0.03f, StayLets = 0.25f;   // m the gun stands ahead of the ready's own place until the ready comes in, and s for it to come back
        private const float JoinTime = 0.6f, JoinOut = 0.05f;   // s the off hand takes to a two-handed club that the main hand has taken up; m its way goes out round the body
        private float _joins = -1f;            // s since the ready came in with the off hand not on the club yet; below 0: it is, or is not to be
        private float _taking, _takeStay; private bool _takes;   // (s since the draw, in a throw)
        // (docs/qa/picks/takeup8.txt) where the off hand was at the throw's last frame, its elbow (from the shoulder) and its palm, in the fighter's own frame: it is led to its grip from there, round the body
        private Vector3 _joinSpot, _joinElbow; private Quaternion _joinPalm;
        private float JoinShare => _joins >= 0f ? Smooth(Mathf.Clamp01(_joins / JoinTime)) : 1f;
        private float Taken(float after) => Smooth(Mathf.Clamp01((_taking - after) / TakeUpTime));
        // (how far a gun on its way down has come from the aim's hold to the ready's, or on its way up has still to go; 1 in every other state. The aim's hold at the last frame's end; the lowering going on, the raising)
        private float _fall = 1f, _aimHeld; private bool _lowering, _raising;
        // (which way the line of the shoulders points, degrees about up: as the lowering began, last frame, and how far it has turned since)
        private float _rideFrom, _lastShoulders, _ride;
        private Vector3 _elbowHeld;   // (where the gun arm's elbow stood off its shoulder as the lowering began, before the shoulders' own turn since)
        private readonly System.Diagnostics.Stopwatch _packWatch = new();

        private void Req(int slot, float w, Vector3 centre, Quaternion palm, Vector3? pole)
        {
            if (w > 1e-4f) _req[slot] = new HeldArm { On = true, W = w, Centre = centre, Palm = palm, Pole = pole };
        }

        private void Apply(Hand hand, int slot)
        {
            var r = _req[slot];
            if (r.On) hand.Reach_(r.Centre, r.Palm, r.W, r.Pole);
        }

        /// <summary>(item 3a, ruled 2026-12-19) The holds' weights and today's targets (the ready hold, the pistol's, the rifle's aim, the
        /// off hand's), made at order 8 after the legs and the trunk's springs and handed to the clearance's batch (9), which solves
        /// the held arms against the body this frame draws (ArmClearance.HeldReq); Hands (30) reaches any it did not solve.</summary>
        private void HeldTargets(float dt)
        {
            _packWatch.Restart();
            var full = CombatMotion.State(Current);
            var carry = CombatMotion.State(Carrying);
            float Want(HandsIk mode) =>
                Mathf.Max(full != null && full.Hands == mode ? Smooth(_fullW) : 0f, carry != null && carry.Hands == mode ? Smooth(_armsW) : 0f);
            var weapon = InHand && _weapon != null && _w != null;
            var step = _drawnAgain ? 1f : dt / 0.15f;   // (K3) drawn again: each weight at its target
            // a long gun's or a two-handed club's ready hold, made for this body (CombatMotion.ReadyHold): both hands on it
            // (a state that holds is a two-handed weapon's hold: with any other weapon its hands are the clip's)
            var holds = weapon && _w.HasOff && CombatMotion.Hold(Held.Arms, false) != null;
            // (a long gun on its way down: both hands stay on it. With the aim gone the arms were the clip's from the first frame, whose hands mimed a gun: the off
            // arm was drawn out straight and fell 4-11 cm short of its grip, and the gun arm, free, was pushed out of the chest by 15 degrees in one frame and by 5
            // in the next, the gun and the other hand after it; V97)
            var lowers = holds && Held.Arms == Arms.Rifle && _w.HasButt && Current == "rifle_lower";
            var raises = holds && _haveAim && Held.Arms == Arms.Rifle && _w.HasButt && Current == "rifle_raise"; var goesUp = raises;
            if (lowers)
            {
                if (!_lowering) { _fall = 1f - _aimHeld; _holdW = Mathf.Max(_holdW, _aimHeld); }
                _fall = Mathf.Max(_fall, (float)LongGunStance.Fall(Progress("rifle_lower")));
            }
            // (a long gun on its way up: both hands stay on it. With the ready gone the arms were the clip's within 0.15 s, whose hands mime a gun held level across the body: the gun sprang up by
            // 35 degrees, and the off elbow went a quarter of the way round its arm in single frames of up to 36. On the target the hold lets go of a gun that lies where the aim holds it; docs/qa/picks/raise2.txt)
            else if (raises) _fall = Mathf.Min(_fall, 1f - (float)LongGunStance.Rise(Progress("rifle_raise")));
            else if (_raising && full != null && full.Gate == "aim" && _holdW > 0f) { raises = true; _fall = 0f; }
            else _fall = Mathf.MoveTowards(_fall, 1f, step);
            // (the gun goes round with the shoulders as it comes down: the recorded man turns 7 degrees with it by 0.4 s and 42 by 0.7. Held on the target meanwhile it drew
            // away from the off hand, which stood up to 18 cm off its grip at 0.7 s and was caught up with in two frames; docs/qa/picks/lower3.txt)
            if (_left != null && _left.Ready && _right != null && _right.Ready)
            {
                var line = _right.Upper.position - _left.Upper.position; var now = Mathf.Atan2(line.x, line.z) * Mathf.Rad2Deg;
                if (lowers && !_lowering) _rideFrom = _lastShoulders;
                _ride = _fall < 1f ? Mathf.DeltaAngle(_rideFrom, now) : 0f; _lastShoulders = now;
                if (lowers && !_lowering) _elbowHeld = Quaternion.AngleAxis(-_ride, Vector3.up) * (_right.Lower.position - _right.Upper.position);
                if (raises) { _rideFrom = now; _ride = 0f; _elbowHeld = _right.Lower.position - _right.Upper.position; }   // (up: the gun goes to its line on the target from the shoulder as it turns, the elbow to where the aim's take has it)
            }
            _lowering = lowers; _raising = raises;
            _holdW = Mathf.MoveTowards(_holdW, lowers || goesUp ? 1f : holds ? Want(HandsIk.Hold) : 0f, step);
            _offW = Mathf.MoveTowards(_offW, weapon && (_w.HasOff || Held.Arms == Arms.Pistol) ? Mathf.Max(Want(HandsIk.OffHand), holds ? Want(HandsIk.Hold) : 0f) : 0f, step);
            // (a long gun back in the hand after a throw is taken up into the ready while the thrower comes back onto their feet. The recording's hands know nothing of it and hang on for its last second;
            // the hold began when it was over and brought both hands half a metre in 0.15 s, at 6 metres a second)
            _takes = holds && TakenUp && full != null && full.Gate == "throw";
            _takeStay = _takes ? TakeUpStay : Mathf.MoveTowards(_takeStay, 0f, TakeUpStay / StayLets * dt * Rate);
            _taking = _takes ? _taking + dt * Rate : 0f;
            KeepOnBack(_takes && _taking < OnBackFor);
            if (_takes) { _holdW = Taken(TakeUpAfter); _offW = Taken(TakeUpAfter + OffHandAfter); }
            // (docs/qa/picks/takeup6.txt) A two-handed club is taken up by the main hand alone, and the off hand comes to it as the body stands up into the ready. The thrower is still bent over then: across that trunk
            // the off arm had no room, it was pushed 5 to 6 cm out of it on the way up, let go of within a tenth of a second and lay 2 to 3 cm in the clothes until the ready came (takeup5.txt)
            if (_takes && Held.Arms == Arms.Club2)
            {
                _offW = 0f; _joins = 0f;   // (the arm is the clip's until then: it goes with the trunk, which comes up beside it)
            }
            else if (_joins >= 0f)
            {
                // on its way, whatever is ordered now: held in the ready from its first frame on, in another state as far as that one holds the club
                _joins = weapon && Held.Arms == Arms.Club2 ? _joins + dt * Rate : -1f;
                if (_joins >= 0f && holds && full != null && full.Gate == "ready") _offW = 1f;
                if (_joins >= JoinTime) _joins = -1f;
            }
            _pistolW = Mathf.MoveTowards(_pistolW, weapon && _haveAim ? Want(HandsIk.PistolAim) : 0f, step);
            _arcW = Mathf.MoveTowards(_arcW, weapon && Current == "melee_slash" ? Smooth(_fullW) : 0f, step);
            _fixW = Mathf.MoveTowards(_fixW, weapon && (_haveAim || Current == "rifle_aim") && Held.Arms == Arms.Rifle && full != null && full.Gate == "aim" ? Smooth(_fullW) : 0f, step);
            var fists = full != null && (full.Gate == "guard" || full.Gate == "strike") && !weapon ? Smooth(_fullW) : 0f;
            _fistW = Mathf.MoveTowards(_fistW, fists, step);
            for (var i = 0; i < _req.Length; i++) _req[i] = default;
            _offReqW = 0f; _offReqPole = null;
            if (_holdW > 0f) ReadyHold(_holdW, full != null && full.Gate == "crouch");
            // (taken up in front of the body and not along it: straight from the thigh to the chest the stock went through a jacket's front. Laid on by the hold's weight w, the hand stands 4w(1 - w)
            // of it out: nothing as it sets off, all of it half-way, nothing in the ready)
            if (_takes && _req[0].On) _req[0].Centre += Front * (4f * TakeUpOut * (1f - _holdW));
            if (_pistolW > 0f) PistolAim(_pistolW);
            // (a slash's hand goes along its arc with the clearance knowing it: laid on after it, as it was until 2026-12-28, the arm went 0.5 to 3.4 cm into the body where the arc passes it, docs/qa/picks/blade2.txt)
            if (_arcW > 0f) Arc(_arcW, full);
            if (_fixW > 0f && !lowers && !goesUp) AimHold(_fixW);
            _aimHeld = _req[2].On ? _aimHoldW : 0f;
            if (_offW > 0f && _pistolW < 0.99f && _weapon != null && _w != null && _left != null)
            {
                _offReqW = _offW * (1f - _pistolW);
                _offReqPole = OffBend();
            }
            if (_clear != null)
            {
                _clear.HoldClear(weapon && Held.Arms == Arms.Rifle, weapon && Held.Arms == Arms.Club2);
                var crouch = (full != null && full.Gate == "crouch") || Crouched;
                for (var i = 0; i < _req.Length; i++)
                {
                    if (!_req[i].On) continue;
                    var hand = i < 3 ? _right : _left;
                    if (!hand.Ready) continue;
                    var (pos, rot) = hand.BoneFor(_req[i].Centre, _req[i].Palm);
                    _clear.HoldArm(i, _req[i].W, pos, rot, _req[i].Pole, crouch, i == 0 ? 1f - _fall : 0f);
                }
                if (_offReqW > 1e-4f && _right.Ready && _left.Ready)
                {
                    var (at, turn) = InMain(); var g = CombatMotion.OffGrip(Held.Model);
                    var grip = _w.HasOff ? _w.GripOff : Hand.V(CombatMotion.PistolSupportAt); var palm = Quaternion.LookRotation(Hand.V(g.Across), Hand.V(g.Palm));
                    if (_joins >= 0f) (grip, palm) = OnItsWay(at, turn, grip, palm);
                    _clear.HoldOffOnMain(4, _offReqW, at, turn, grip, palm,
                        Quaternion.Inverse(_left.Frame), Vector3.Scale(_left.Centre, _left.Bone.lossyScale), _offReqPole, crouch);
                }
            }
            _packWatch.Stop();
            if (_holdW > 0f || _pistolW > 0f || _arcW > 0f || _fixW > 0f || _offReqW > 0f) ClearanceSystem.PackMs.Add((float)_packWatch.Elapsed.TotalMilliseconds);
        }

        private void Hands(float dt)
        {
            var full = CombatMotion.State(Current);
            var weapon = InHand && _weapon != null && _w != null;
            // (item 3a, ruled 2026-12-19) the held arms were solved in the clearance's batch (order 9) when it took this body this
            // frame (HeldTargets, at 8); any it did not solve are reached here as before, in the same order
            var solved = _clear != null && _clear.HeldSolvedFrame == Time.frameCount;
            var doneR = solved && _clear.HeldSolvedR; var doneL = solved && _clear.HeldSolvedL;
            if (doneR || doneL) ClearanceSystem.NoteHeld(Current, _clear.HeldOut, doneR, doneL);
            if (!doneR) { Apply(_right, 0); Apply(_right, 1); }
            if (!doneL) Apply(_left, 3);
            if (!doneR) Apply(_right, 2);
            // (one corrector for one error: while the gun comes up and goes down the hold brings it onto its line by the arms, from 24 to
            // 12 degrees off; the trunk, turned by what the hold had not taken yet, swung out by up to 12 degrees and back within a few
            // frames: 309 of the 375 deg/s of the shoulders in the raise, 265 of 337 in the lower, for an error of 0.4 at the raise's end)
            _trunkW = Current != "rifle_aim" ? 0f : Mathf.MoveTowards(_trunkW, 1f, Time.deltaTime * Rate / Mathf.Max(1e-3f, (float)CombatMotion.State("rifle_aim").Fade));
            var trunk = _fixW * Smooth(_trunkW);
            if (trunk > 0f) AimFix(trunk);
            if (!doneL && _offReqW > 0f) OffHand(_offReqW);
            // the fingers round what they hold
            var grip = Mathf.Max(Smooth(_fullW), Smooth(_armsW));
            if (weapon) _right.Close(CombatMotion.MainGrip(Held.Model), grip);
            else if (_thrown != null) _right.Close(CombatMotion.HammerGrip, 1f);
            if (_offW > 0f || _pistolW > 0f) _left.Close(CombatMotion.OffGrip(Held.Model), Mathf.Max(_offW * JoinShare, _pistolW));
            if (_fistW > 0f) { _right.Close(CombatMotion.Fist, _fistW); _left.Close(CombatMotion.Fist, _fistW); }
            // what the tests and the gate read: the main grip on the palm, the off hand on its grip
            if (weapon)
            {
                MainError = (_weapon.transform.position - _right.CentreNow).magnitude;
                if ((_offW > 0.98f && _joins < 0f) || _pistolW > 0.98f) OffError = (OffPoint() - _left.CentreNow).magnitude;
                if (_aimHoldW > 0.98f && _w.HasButt) { var t = _weapon.transform; ButtError = (t.position + t.rotation * _w.Butt - Pocket()).magnitude; }
            }
            // (as this frame is drawn: the off hand sets off from it in the next, if the throw is over then)
            if (_takes && Held.Arms == Arms.Club2 && _left != null && _left.Ready)
            {
                var of = Body != null ? Body : transform; _joinSpot = of.InverseTransformPoint(_left.CentreNow); _joinPalm = Quaternion.Inverse(of.rotation) * _left.FrameNow;
                _joinElbow = Quaternion.Inverse(of.rotation) * (_left.Lower.position - _left.Upper.position);
            }
        }

        /// <summary>Where the off hand's palm goes on the weapon now (its grip_off; a pistol's support beside the grip).</summary>
        public Vector3 OffPoint()
        {
            if (_weapon == null || _w == null) return Vector3.zero;
            var t = _weapon.transform;
            var local = _w.HasOff ? _w.GripOff : Hand.V(CombatMotion.PistolSupportAt);
            return t.position + t.rotation * local;
        }

        /// <summary>The weapon's place in the main hand bone's space: as it is while in hand; once it is put away, as the hand held it
        /// (<see cref="Draw"/>). The off hand's hold eases out over 0.15 s after the weapon has gone to its sling: read from the
        /// weapon itself, its grip was then behind the back, and the hand was drawn to it through the trunk (C1 throw:rifle, 77 of
        /// 79 people, up to 7 cm, 2026-12-22). It lets go from where it held.</summary>
        private (Vector3 At, Quaternion Turn) InMain()
        {
            if (InHand) { var t = _weapon.transform; return (_right.Bone.InverseTransformPoint(t.position), Quaternion.Inverse(_right.Bone.rotation) * t.rotation); }
            var g = CombatMotion.MainGrip(Held.Model);
            return (_right.Centre, _right.Frame * Quaternion.Inverse(Quaternion.LookRotation(Hand.V(g.Across), Hand.V(g.Palm))));
        }

        private void OffHand(float w)
        {
            if (_weapon == null || _w == null || _left == null || !_right.Ready) return;
            var (at, turn) = InMain();
            var held = _right.Bone.rotation * turn;
            var grip = _w.HasOff ? _w.GripOff : Hand.V(CombatMotion.PistolSupportAt); var g = CombatMotion.OffGrip(Held.Model); var on = Quaternion.LookRotation(Hand.V(g.Across), Hand.V(g.Palm));
            if (_joins >= 0f) (grip, on) = OnItsWay(at, turn, grip, on);
            var centre = _right.Bone.TransformPoint(at) + held * grip;
            var palm = held * on;
            // in the ready hold the elbow bends down and out (the stopgap's own arm is straight: its bend says nothing), and glides there and back as the hold comes in and goes
            _left.Reach_(centre, palm, w, _offReqPole);
        }

        /// <summary>Where the main hand will have the weapon this frame, by its own hold and the share of it (the weapon's place in that hand: <see cref="InMain"/>).</summary>
        private (Vector3 At, Quaternion Turn) WeaponToBe(Vector3 at, Quaternion turn)
        {
            Vector3 pos = _right.Bone.position; var rot = _right.Bone.rotation;
            if (_req[0].On) { var (p, r) = _right.BoneFor(_req[0].Centre, _req[0].Palm); pos = Vector3.Lerp(pos, p, _req[0].W); rot = Quaternion.Slerp(rot, r, _req[0].W); }
            return (pos + rot * Vector3.Scale(at, _right.Bone.lossyScale), rot * turn);
        }

        /// <summary>The off hand's place and palm on its way to the club, as the solver takes them (the weapon's own space): from where the throw left it (<see cref="_joinSpot"/>) round the body to
        /// its grip, by the angle about the fighter's middle and the distance from it, <see cref="JoinOut"/> further out on the way. The straight way leads through the trunk of somebody who is still bent
        /// over: the arm was pushed out of it, 6 cm in two frames, and hurried round to make up for it at 3 to 5 m/s (docs/qa/picks/takeup7.txt).</summary>
        private (Vector3 Grip, Quaternion Palm) OnItsWay(Vector3 at, Quaternion turn, Vector3 grip, Quaternion palm)
        {
            var of = Body != null ? Body : transform; var (pos, rot) = WeaponToBe(at, turn); var s = JoinShare;
            var to = of.InverseTransformPoint(pos + rot * grip); var from = _joinSpot;
            float a0 = Mathf.Atan2(from.x, from.z) * Mathf.Rad2Deg, a = (a0 + Mathf.DeltaAngle(a0, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg) * s) * Mathf.Deg2Rad;
            var r = Mathf.Lerp(new Vector2(from.x, from.z).magnitude, new Vector2(to.x, to.z).magnitude, s) + JoinOut * Smooth(Mathf.Clamp01(s / 0.2f)) * Smooth(Mathf.Clamp01((1f - s) / 0.5f));
            var p = new Vector3(r * Mathf.Sin(a), Mathf.Lerp(from.y, to.y, s), r * Mathf.Cos(a));
            var q = Quaternion.Slerp(_joinPalm, Quaternion.Inverse(of.rotation) * (rot * palm), s); var back = Quaternion.Inverse(rot);
            return (back * (of.TransformPoint(p) - pos), back * (of.rotation * q));
        }

        private float _bendTurn; private int _bendFrame = -9;
        /// <summary>The share of the hold in which the hand itself is on its way to or from the weapon's place, the elbow's bend still the move's own; over the rest of it the bend goes round.</summary>
        private const float BendFrom = 1f / 3f;

        /// <summary>Where the off elbow points while the ready hold comes in or goes (null: as the move bends it): round the line from its shoulder to the grip, from the move's own bend to the
        /// hold's (<see cref="OffPole"/>), by the hold's share. It was the one below half of the hold and the other above it, and the elbow snapped from one to the other in a
        /// single frame, at both ends of every blow (docs/qa/picks/club7.txt, raise2.txt).</summary>
        private Vector3? OffBend()
        {
            if (!_left.Ready || (_holdW <= BendFrom && _joins < 0f)) return null;
            var want = OffPole();
            if (_holdW >= 1f && _joins < 0f) return want;
            // (the line: to where the grip will be, by the main hand's own target and share of the way there; the weapon is in the hand as the clip has it)
            var a = _left.Upper.position; var grip = OffPoint();
            if (_req[0].On && _right.Ready)
            {
                var (at, turn) = InMain(); var (pos, rot) = _right.BoneFor(_req[0].Centre, _req[0].Palm);
                grip = Vector3.Lerp(grip, pos + rot * Vector3.Scale(at, _right.Bone.lossyScale) + rot * turn * (_w.HasOff ? _w.GripOff : Hand.V(CombatMotion.PistolSupportAt)), _req[0].W);
            }
            // (on its way to the club after a throw: from the elbow the throw left, over the hand's own share)
            if (_joins >= 0f && _right.Ready) { var (at, turn) = InMain(); var g = CombatMotion.OffGrip(Held.Model); var (pos, rot) = WeaponToBe(at, turn); grip = pos + rot * OnItsWay(at, turn, _w.HasOff ? _w.GripOff : Vector3.zero, Quaternion.LookRotation(Hand.V(g.Across), Hand.V(g.Palm))).Grip; }
            var line = grip - a; var own = _joins >= 0f ? (Body != null ? Body : transform).rotation * _joinElbow : _left.Lower.position - a; var ready = want - a;
            var now = Vector3.SignedAngle(Vector3.ProjectOnPlane(own, line), Vector3.ProjectOnPlane(ready, line), line);
            // (once on its way it goes on the way it began, though the other way round should become the shorter)
            _bendTurn = _bendFrame == Time.frameCount - 1 ? _bendTurn + Mathf.DeltaAngle(_bendTurn, now) : now; _bendFrame = Time.frameCount;
            var share = _joins >= 0f ? JoinShare : (_holdW - BendFrom) / (1f - BendFrom);
            return a + Vector3.Lerp(Quaternion.AngleAxis(_bendTurn * share, line) * own, Quaternion.AngleAxis(-_bendTurn * (1f - share), line) * ready, share);
        }

        /// <summary>Where the off elbow points in the ready hold: down and out; while the gun comes down, on its way there from where the aim had it.</summary>
        private Vector3 OffPole()
        {
            var ready = _left.Upper.position + Vector3.down * 0.3f - RightAx * 0.12f;
            return _fall < 1f ? Vector3.Lerp(_left.Lower.position, ready, _fall) : ready;
        }

        private static (double X, double Y, double Z) T(Vector3 v) => (v.x, v.y, v.z);

        /// <summary>A long gun's or a two-handed club's ready hold made for this body (Core <see cref="CombatMotion.ReadyHold"/>,
        /// <see cref="HandsIk.Hold"/>), in the frame of its own shoulders as the clip has them now (the line from the off
        /// shoulder's joint to the main one, level; up the world's): the main grip at the hold's share of this arm's reach
        /// (Core <see cref="CombatMotion.PlaceHold"/>, which keeps the off hand's wrist, its palm on grip_off, within 0.95 of
        /// the off arm's chain to the wrist, the chain this IK solves), the weapon's line
        /// tipped and turned by the hold, the main hand put on its grip with the elbow bent down and out; the off hand goes to
        /// grip_off after (<see cref="OffHand"/>).</summary>
        private void ReadyHold(float w, bool crouched)
        {
            // (the hips' height over the avatar's own scale, which no pose changes: _hipHeight is taken in the pose the fight finds the body in)
            var hips = _hips != null ? (_hips.position.y - (Body != null ? Body.position.y : transform.position.y)) / Mathf.Max(0.5f, _a.humanScale * _a.transform.lossyScale.y) : 1f;
            _neckBone ??= _a.GetBoneTransform(HumanBodyBones.Neck);
            var lean = _hips != null && _neckBone != null ? Vector3.Angle(_neckBone.position - _hips.position, Vector3.up) : (float)CombatMotion.ClubLeanReadyM;
            var h = CombatMotion.Hold(Held.Arms, crouched || Crouched, Female, hips, lean);
            if (h == null || _w == null || !_w.HasOff || !_right.Ready || !_left.Ready) return;
            var hold = h.Value;
            // (the trunk and what it wears in the hold's way: the clearance tried every elbow plane last frame and none stood clear, so the gun
            // goes out ahead of the shoulders until one does. The hold knew the arm's length and not the body it stands before: the gun arm's
            // forearm lay 0.5-3.1 cm in the front of the clothes of 13 of the 79 in every ready. Kept: a body is no thinner the next time)
            var low = crouched || Crouched ? 1 : 0;
            if (Held.Arms == Arms.Rifle && low == 0) KeepTheWayDown();
            if (Held.Arms == Arms.Rifle && low == 0 && w > 0.99f && _fall >= 1f && !_takes && _wayOut <= 0f) LearnTheReady();
            if (low == 0 && _standOff[low] + _wayOut > 0f && Held.Arms == Arms.Rifle) hold = new CombatMotion.ReadyHold(hold.Pitch, hold.Across, (hold.Grip.X, hold.Grip.Y, hold.Grip.Z + (_standOff[low] + _wayOut) / _right.Reach));
            // (taken up after a throw the gun comes to a place a little ahead of this one: the thrower's shoulders are still turned, and the ready's own place lay in the vest there. The off arm's reach is
            // seen to below)
            if (low == 0 && _takeStay > 0f && TakenUp) hold = new CombatMotion.ReadyHold(hold.Pitch, hold.Across, (hold.Grip.X, hold.Grip.Y, hold.Grip.Z + _takeStay / _right.Reach));
            // (docs/qa/picks/club10.txt, club11.txt) The club a few centimetres higher in all its holds, standing and crouched alike: the way that frees arms and binds none (79 people read). For whom that is
            // not enough, to the off side too, for each body its own: ahead there is no room, the arms are nearly out. That belongs to the standing hold and comes and goes with it, by how high the hips are
            if (Held.Arms == Arms.Club2)
            {
                if (w > 0.99f && !_takes && _joins < 0f) LearnTheClub();
                var up = Mathf.Clamp01((float)((hips - CombatMotion.ClubHipsCrouchF) / (CombatMotion.ClubHipsReadyF - CombatMotion.ClubHipsCrouchF)));
                hold = new CombatMotion.ReadyHold(hold.Pitch, hold.Across, (hold.Grip.X - _clubOut * up / _right.Reach, hold.Grip.Y + (ClubHigher + (Female ? ClubLowHigherF * (1f - up) : 0f)) / _right.Reach, hold.Grip.Z));
            }
            // (a long gun on the shoulders the CLIP has: a blow's spring rocks them back over a belly that stays where it is, and a hold that
            // rode them drew the gun arm's forearm 1.6 cm into it for the first frames of every hit; 13-29 of 79 people)
            var lags = Held.Arms == Arms.Rifle;
            var sR = lags ? _clipShR : _right.Upper.position; var sL = lags ? _clipShL : _left.Upper.position;
            // (a man's club hangs from the higher shoulder. The hold's height is under the main one, and a body that turns as it rises has the off one up to 13 cm over it: the
            // club drew the off hand down along the trunk, and the upper arm went into it whatever the elbow's plane)
            if (Held.Arms == Arms.Club2 && !Female) hold = new CombatMotion.ReadyHold(hold.Pitch, hold.Across, (hold.Grip.X, hold.Grip.Y + Mathf.Max(0f, sL.y - sR.y) / _right.Reach, hold.Grip.Z));
            var across = sR - sL; across.y = 0f;
            if (across.sqrMagnitude < 1e-4f) across = RightAx;
            var fwd = Vector3.Cross(across.normalized, Vector3.up);
            var frame = Quaternion.LookRotation(fwd, Vector3.up);
            var inv = Quaternion.Inverse(frame);
            // (the off hand's wrist, where its IK chain ends, from its palm on grip_off: the palm in the off grip's frame)
            var offPalm = Quaternion.LookRotation(Hand.V(CombatMotion.OffGrip(Held.Model).Across), Hand.V(CombatMotion.OffGrip(Held.Model).Palm)) * _left.PalmFromWrist;
            var goesOn = _laid != null && _laidFrame == Time.frameCount - 1 && _laidOf == Held.Model;
            var (local, line) = CombatMotion.PlaceHold(hold, T(inv * (sL - sR)), _right.Reach, _left.Arm, T(_w.GripOff), T(offPalm), goesOn ? _laid : null, Time.deltaTime);
            _laid = line; _laidFrame = Time.frameCount; _laidOf = Held.Model;
            var grip = sR + frame * Hand.V(local);
            var weapon = frame * Quaternion.Euler(0f, -(float)line.Across, 0f) * Quaternion.Euler((float)line.Pitch, 0f, 0f);
            if (lags)
            {
                // (the off hand still within PlaceHold's own share of its arm, from the shoulder as drawn)
                var (wrist, _) = _left.BoneFor(grip + weapon * _w.GripOff, Hand.PalmOn(weapon, CombatMotion.OffGrip(Held.Model)));
                var gap = _left.Upper.position - wrist; var over = gap.magnitude - 0.95f * _left.Arm;
                if (over > 0f) grip += gap.normalized * over;
            }
            var pole = sR + Vector3.down * 0.3f + frame * Vector3.right * 0.15f - fwd * 0.1f;
            if (_fall < 1f)
            {
                // (on its way down: from the aim's hold, the butt in the shoulder and the muzzle on the target and round with the shoulders, to this one, by as much as the actor has let it
                // fall; never further from the off shoulder than the ready keeps it, the more so the nearer it is)
                var line0 = Quaternion.AngleAxis(_ride, Vector3.up) * OnTheTarget().Turn; var aimed = Pocket() - line0 * _w.Butt + fwd * _wayOut;
                grip = Vector3.Lerp(aimed, grip, _fall); weapon = Quaternion.Slerp(line0, weapon, _fall);
                // (the elbow goes with the gun: held where the aim had it, round with the shoulders, until the gun comes down. The recording's drops from the first tenths of a second on;
                // our gun stays in the shoulder until 0.7 s, and the elbow gone before it folded the arm into the chest of 47 of the 79: docs/qa/picks/lowrec1.txt)
                pole = Vector3.Lerp(_right.Upper.position + Quaternion.AngleAxis(_ride, Vector3.up) * _elbowHeld, pole, _fall);
                var (wrist, _) = _left.BoneFor(grip + weapon * _w.GripOff, Hand.PalmOn(weapon, CombatMotion.OffGrip(Held.Model)));
                var gap = _left.Upper.position - wrist; var over = gap.magnitude - Mathf.Lerp(1f, 0.95f, _fall) * _left.Arm;
                if (over > 0f) grip += gap.normalized * (over * Mathf.Clamp01(_fall * 10f));
            }
            HoldGrip = grip;
            Req(0, w, grip, Hand.PalmOn(weapon, CombatMotion.MainGrip(Held.Model)), pole);
        }

        /// <summary>The aim's own hold (<see cref="AimHold"/>): the main grip and the gun's turn with the butt in the shoulder's pocket and the muzzle on the target.</summary>
        private (Vector3 Grip, Quaternion Turn) OnTheTarget()
        {
            var pocket = Pocket(); var want = _aimAt - pocket; var dir = want.sqrMagnitude < 0.25f ? Front : want.normalized;
            var turn = Quaternion.LookRotation(dir, Vector3.ProjectOnPlane(Vector3.up, dir).normalized);
            return (pocket - turn * _w.Butt, turn);
        }

        /// <summary>How much further ahead of the shoulders the long gun's ready stands for this body's trunk and clothes (m; standing, crouched). The most any of the 79 needs is
        /// 9.7 cm (docs/qa/picks/rifle22.txt).</summary>
        private readonly float[] _standOff = new float[2];
        private Transform _neckBone;   // (ReadyHold: the trunk's lean)
        /// <summary>How much higher than its table's hold the two-handed club is held (m).</summary>
        private const float ClubHigher = 0.06f;
        /// <summary>And how much higher still a woman holds it in the crouch, clear of her thighs (m; docs/qa/picks/club16.txt).</summary>
        private const float ClubLowHigherF = 0.06f;
        /// <summary>How far to the off side the two-handed club's ready stands, for this body's trunk and clothes (m; docs/qa/picks/club10.txt, club11.txt). Learned while the ready
        /// stands whole, as fast as the long gun's; what clears by it stays. At the most 6 cm: further out the other arm begins to touch.</summary>
        private float _clubOut, _clubFor; private int _clubFrame = -9;
        private const float ClubOutMost = 0.06f;
        private void LearnTheClub()
        {
            if (CombatMotion.State(Current)?.Gate != "ready" || _clear == null || !_clear.HeldSolvedR || !_clear.HeldSolvedL || Time.frameCount - _clear.HeldSolvedFrame > 1) return;
            var whole = _fullW > 0.99f && !_a.IsInTransition(_full);
            _clubFor = whole ? (_clubFrame >= Time.frameCount - 1 ? _clubFor : 0f) + Time.deltaTime : 0f; _clubFrame = Time.frameCount;
            var o = _clear.HeldOut; var past = Mathf.Max(o[2] < 0.5f ? o[3] : 0f, o[6] < 0.5f ? o[7] : 0f);   // (cm, the main arm's or the off arm's)
            if (past > 0f && _clubFor >= StandSettles) _clubOut = Mathf.MoveTowards(_clubOut, ClubOutMost, Mathf.Clamp(past * 0.3f, 0.01f, 0.1f) * Time.deltaTime);
        }
        private const float StandOffMost = 0.1f, StandSettles = 0.25f;   // m; s the ready has stood whole, nothing of another state left in it
        private bool _standKnown; private float _readyFor; private int _readyFrame = -9;
        /// <summary>The distance is the ready's own: learned the first time the body comes into it, and after that only while it stands whole in it. The gun slows as the arm comes
        /// clear, and so stops where it is.</summary>
        private void LearnTheReady()
        {
            if (CombatMotion.State(Current)?.Gate != "ready" || _clear == null || !_clear.HeldSolvedR || Time.frameCount - _clear.HeldSolvedFrame > 1) return;
            // (a state fading into the ready has its arms on the gun before its trunk is the ready's: what the arm needs there is not what it needs in the ready. One woman's gun
            // went on from 4.6 cm to the stop so, and most women's a centimetre or two past their need)
            var whole = _fullW > 0.99f && !_a.IsInTransition(_full) && _turnIn >= 1f;
            _readyFor = whole ? (_readyFrame >= Time.frameCount - 1 ? _readyFor : 0f) + Time.deltaTime : 0f; _readyFrame = Time.frameCount;
            var past = _clear.HeldOut[2] < 0.5f ? _clear.HeldOut[3] : 0f;   // (cm)
            if (past > 0f) { if (!_standKnown || _readyFor >= StandSettles) _standOff[0] = Mathf.MoveTowards(_standOff[0], StandOffMost, Mathf.Clamp(past * 0.3f, 0.01f, StandOffMost) * Time.deltaTime); }
            else if (_readyFor >= StandSettles) _standKnown = true;
        }
        public float StandOff => _standOff[Crouched ? 1 : 0];

        /// <summary>How much further ahead the long gun goes on its way down from the aim, for the moment (m; docs/qa/picks/lower8.txt): the ready's own distance says nothing of the way
        /// there, which passes nearer a thick vest or a cape than its end does, and nearest while the gun still lies at the shoulder and the body has begun to turn. While the clearance finds no
        /// plane that stands clear for the elbow the gun goes out, as fast as the arm is deep; once down it comes back.</summary>
        private float _wayOut;
        private void KeepTheWayDown()
        {
            var known = _clear != null && _clear.HeldSolvedR && Time.frameCount - _clear.HeldSolvedFrame <= 1;
            var past = known && _lowering && _fall < 1f && _clear.HeldOut[2] < 0.5f ? _clear.HeldOut[3] : 0f;   // (cm)
            if (past > 0f) _wayOut = Mathf.MoveTowards(_wayOut, StandOffMost, Mathf.Clamp(past * 0.3f, 0.05f, 0.3f) * Time.deltaTime);
            else if (!_lowering || _fall >= 1f) _wayOut = Mathf.MoveTowards(_wayOut, 0f, 0.1f * Time.deltaTime);
        }

        // (the hold laid last frame, whose weapon it was: CombatMotion.HoldTowards goes on from it)
        private CombatMotion.ReadyHold? _laid; private int _laidFrame = -9; private string _laidOf;

        /// <summary>Where the ready hold put the main grip this frame (tests read it).</summary>
        public Vector3 HoldGrip { get; private set; }

        /// <summary>The eyes from the head's joint (the pistol's sights are built on the eyes' line: PistolAim; the gaze looks along it).</summary>
        private Vector3 EyeOffset => Vector3.up * 0.07f * (_hipHeight / 0.935f) + Front * 0.08f;

        /// <summary>The pistol's aim: both hands on the line from the eyes to the target at the arms' reach, the support hand
        /// wrapping the grip; the recoil flips the muzzle up and back.</summary>
        private void PistolAim(float w)
        {
            if (_head == null) return;
            var eye = _head.position + EyeOffset;
            var dir = (_aimAt - eye); if (dir.sqrMagnitude < 1e-4f) dir = Front; dir.Normalize();
            var up = Vector3.ProjectOnPlane(Vector3.up, dir).normalized;
            var shoulders = (_right.Upper.position + _left.Upper.position) * 0.5f;
            var reach = 0.9f * Mathf.Min(_right.Reach, _left.Reach);
            var d = 0.45f;
            for (var i = 0; i < 4; i++)
            {
                var g0 = eye + dir * d - up * 0.075f;
                d = Mathf.Clamp(d + (reach - (g0 - shoulders).magnitude), 0.2f, 0.9f);
            }
            var weapon = Quaternion.LookRotation(dir, up);
            weapon = Quaternion.AngleAxis(-_kick, weapon * Vector3.right) * weapon;
            var grip = eye + dir * (d - _kick * 0.004f) - up * 0.075f;
            var right = RightAx;
            Req(1, w, grip, Hand.PalmOn(weapon, CombatMotion.MainGrip(Held.Model)), _right.Lower.position - up * 0.25f + right * 0.15f);
            var support = grip + weapon * Hand.V(CombatMotion.PistolSupportAt);
            Req(3, w, support, Hand.PalmOn(weapon, CombatMotion.OffGrip(Held.Model)), _left.Lower.position - up * 0.25f - right * 0.15f);
        }

        /// <summary>A one-handed slash on a captured hook's body: the weapon hand drawn along an arc from high on the right,
        /// across the front at the blow's moment, down to the left; the blade leading with its edge. Asked for with the other holds: the elbow is looked for
        /// where the arm is clear of the body.</summary>
        private void Arc(float w, MotionState s)
        {
            if (s == null || Set == null) return;
            var u = Progress(s.Name);
            if (u < 0f) return;
            var impact = Set.Beat(s.Name, Female, "impact");
            if (impact < 0f) impact = 0.4f;
            const float span = 0.22f, front = 100f / 175f;
            var p = (u - (impact - front * span)) / span;
            var ramp = p < 0f ? Mathf.Clamp01(1f + p / 0.6f) : p > 1f ? Mathf.Clamp01(1f - (p - 1f) / 0.6f) : 1f;
            if (ramp <= 0f) return;
            var theta = Mathf.Lerp(100f, -75f, Mathf.Clamp01(p)) * Mathf.Deg2Rad;
            var fwd = Front; var right = RightAx;
            var dir = fwd * Mathf.Cos(theta) + right * Mathf.Sin(theta);
            var reach = 0.85f * _right.Reach;
            var at = _right.Upper.position + dir * reach + Vector3.up * ((0.12f - 0.32f * Mathf.Clamp01(p)) * reach);
            var blade = (dir + Vector3.up * 0.35f).normalized;
            var tangent = fwd * Mathf.Sin(theta) - right * Mathf.Cos(theta);
            var spine = Vector3.ProjectOnPlane(-tangent, blade);
            if (spine.sqrMagnitude < 1e-4f) spine = Vector3.up;
            var weapon = Quaternion.LookRotation(blade, spine.normalized);
            Req(1, w * Smooth(ramp), at, Hand.PalmOn(weapon, CombatMotion.MainGrip(Held.Model)), null);
        }

        /// <summary>Where a long gun's butt sits in the aim (m at a 0.935 m hip height, scaled to the body): its shoulder's
        /// pocket, ahead of the main shoulder's joint by the middle of the 6-10 cm a stock resting there lies ahead of it
        /// (CombatMotionTests' ready holds), level with the joint and not moved across it (no measure of the pocket's place
        /// across the shoulder was found: docs/qa/motion_calibration.md §13).</summary>
        public const float PocketAhead = 0.08f;

        /// <summary>The butt's distance from its shoulder pocket this frame, the aim's hold full on (m; -1: not held). Tests read it.</summary>
        public float ButtError { get; private set; } = -1f;
        private float _aimHoldW;

        /// <summary>The main shoulder's pocket now: ahead of its joint along the shoulders' own front (the line from the off
        /// shoulder's joint to the main one, level), <see cref="PocketAhead"/> scaled to the body.</summary>
        private Vector3 Pocket()
        {
            var sR = _right.Upper.position; var across = sR - _left.Upper.position; across.y = 0f;
            if (across.sqrMagnitude < 1e-4f) across = RightAx;
            return sR + Vector3.Cross(across.normalized, Vector3.up) * (PocketAhead * _hipHeight / 0.935f);
        }

        /// <summary>
        /// A long gun's aim held for this body (the owner's answer, ruled 2026-12-18): the butt in this body's own shoulder
        /// pocket (<see cref="Pocket"/>), the gun on the line from there to the target, its main grip where the gun puts it and
        /// the main hand's palm on it by IK, the elbow kept in the take's own plane; the off hand goes to grip_off after
        /// (<see cref="OffHand"/>). So each body's elbows bend by its own arms on a rigid gun, as real shooters' do. Held in the
        /// aim (rifle_aim) it is in full, so the hold no longer depends on how well an actor mimed the gun (a take whose mimed
        /// gun ran 8-17° off the line faded it to a third, and the trunk's turn tipped the body back, ruled 2026-12-19); in the
        /// raise and the lower it takes over only near the aim: fully within <see cref="AimFixMax"/> of the target, fading out
        /// to none at twice that, so they stay the take's.
        /// </summary>
        private void AimHold(float w)
        {
            if (_w == null || !_w.HasButt || _weapon == null || !_right.Ready || !_left.Ready) return;
            var t = _weapon.transform;
            var pocket = Pocket();
            var want = _aimAt - pocket;
            if (want.sqrMagnitude < 0.25f) return;
            if (Current != "rifle_aim") w *= Mathf.Clamp01((2f * AimFixMax - Vector3.Angle(t.forward, want)) / AimFixMax);
            if (w <= 1e-3f) return;
            var dir = want.normalized;
            var rot = Quaternion.LookRotation(dir, Vector3.ProjectOnPlane(Vector3.up, dir).normalized);
            // (the weapon's origin is its main grip: with the butt in the pocket the grip is the pocket less the butt)
            var centre = pocket - rot * _w.Butt; var palm = Hand.PalmOn(rot, CombatMotion.MainGrip(Held.Model));
            if (Current != "rifle_aim") w = Mounted(w, centre, palm);
            Req(2, w, centre, palm, null);
            _aimHoldW = w;
        }

        /// <summary>
        /// The mount waits until both arms can hold it (ruled 2026-12-19): a person cannot hold a gun beyond their reach, so in the
        /// raise and the lower the aim's hold (<see cref="AimHold"/>) puts the gun on its line only as far as the off hand can stay on
        /// its grip. Taking over by the gun's angle alone, it put the gun on the line from the shoulder's pocket while the take's trunk
        /// was still turning into the aim: grip_off 57-60 cm from a woman's off shoulder for 0.1-0.2 s against her 55 cm arm, the off
        /// hand 6-8 cm off its grip, the elbow straight (Female_Adult_01, carbine and bolt rifle; the man's overshoot the same, 7.5 cm,
        /// inside his reach; at the aim both in reach). Returns the largest weight up to <paramref name="w"/> at which the off wrist's
        /// target on the gun lies within the off arm's two bones (<see cref="Hand.Arm"/>, the length TwoBone.Solve reaches): the main
        /// arm at each weight as TwoBone.Solve and <see cref="Hand.Reach_"/> pose it (the upper and lower bones slerped from the
        /// take's by the weight, the hand's turn after), read without writing, in a 12-step bisection. Where the take's own gun is
        /// already beyond that reach, the hold makes it no worse. The aim itself (rifle_aim) holds in full, as ruled.
        /// </summary>
        private float Mounted(float w, Vector3 centre, Quaternion palm)
        {
            if (!_w.HasOff || _right.Lower == null || _left.Upper == null || w <= 1e-3f) return w;
            var a = _right.Upper.position; var b = _right.Lower.position; var c = _right.Bone.position;
            var lab = (b - a).magnitude; var lbc = (c - b).magnitude;
            if (lab < 1e-5f || lbc < 1e-5f) return w;
            var (pos, hand) = _right.BoneFor(centre, palm);
            // (TwoBone.Solve's full pose, its own steps: the upper bone onto the elbow, then the lower onto the target)
            var to = pos - a;
            var dist = Mathf.Clamp(to.magnitude, Mathf.Abs(lab - lbc) + 1e-4f, lab + lbc - 1e-4f);
            var dir = to.sqrMagnitude > 1e-10f ? to.normalized : (c - a).normalized;
            var cosA = Mathf.Clamp((lab * lab + dist * dist - lbc * lbc) / (2f * lab * dist), -1f, 1f);
            var bend = Vector3.ProjectOnPlane(b - a, dir);
            if (bend.sqrMagnitude < 1e-8f) bend = Vector3.ProjectOnPlane(Vector3.down, dir);
            var elbow = a + dir * (lab * cosA) + bend.normalized * (lab * Mathf.Sqrt(Mathf.Max(0f, 1f - cosA * cosA)));
            var turnU = Quaternion.FromToRotation(b - a, elbow - a);
            var turnL = Quaternion.FromToRotation(a + turnU * (c - a) - elbow, a + dir * dist - elbow) * turnU;
            var u0 = _right.Upper.rotation; var l0 = _right.Lower.rotation; var h0 = _right.Bone.rotation;
            var u1 = turnU * u0; var l1 = turnL * l0;
            // (the gun is a child of the hand bone, Attach: its place and turn in the hand's frame)
            var t = _weapon.transform; var toH = Quaternion.Inverse(h0);
            var gunAt = toH * (t.position - c); var gunRot = toH * t.rotation;
            var g = CombatMotion.OffGrip(Held.Model);
            var offPalm = Quaternion.LookRotation(Hand.V(g.Across), Hand.V(g.Palm));
            var shoulder = _left.Upper.position; var arm = _left.Arm;
            float Over(float k)
            {
                var lk = Quaternion.Slerp(l0, l1, k);
                var e = a + Quaternion.Slerp(u0, u1, k) * Quaternion.Inverse(u0) * (b - a);
                var hk = Quaternion.Slerp(lk * Quaternion.Inverse(l0) * h0, hand, k);
                var gr = hk * gunRot;
                var grip = e + lk * Quaternion.Inverse(l0) * (c - b) + hk * gunAt + gr * _w.GripOff;
                var (offWrist, _) = _left.BoneFor(grip, gr * offPalm);
                return (offWrist - shoulder).magnitude - arm;
            }
            var allow = Mathf.Max(0f, Over(0f));
            if (Over(w) <= allow) return w;
            float lo = 0f, hi = w;
            for (var i = 0; i < 12; i++) { var mid = 0.5f * (lo + hi); if (Over(mid) <= allow) lo = mid; else hi = mid; }
            return lo;
        }

        /// <summary>The most <see cref="AimFix"/> turns a long gun onto its target (°): the captured hands mimed a gun, and the
        /// held aim's line misses by up to 7.8° (the target's height and the take's own line; 4.4° median, mostly in pitch).</summary>
        public const float AimFixMax = 12f;

        /// <summary>
        /// A long gun's muzzle onto the target, by the upper body: the gun held in both hands, its stock in the shoulder and the
        /// cheek on it, turns with the trunk as one piece, each of its bones above the legs a share (the chest and the upper
        /// chest: Biped's thighs hang from its Spine, whose turn swung the planted feet at every round; the arms, the head and
        /// the gun go with them, so the off hand keeps the reach the take gives it). It corrects an aim, never a gun
        /// still coming up: fully within <see cref="AimFixMax"/> of the target, fading out to none at twice that.
        /// (Turned at the main wrist alone, up to 12° over the whole raise into the aim, where the take's gun is still 18-83°
        /// off the target, it swung the fore-end 40-55 cm ahead of that hand by 8-11 cm: a woman's off hand 2.6-5.3 cm off its
        /// grip, out of her reach, 2026-11-18; docs/COMBAT_ROOT_CAUSE.md.)
        /// </summary>
        private void AimFix(float w)
        {
            if (_w == null || !_w.HasMuzzle) return;
            var t = _weapon.transform;
            var muzzle = t.position + t.rotation * _w.Muzzle;
            var want = _aimAt - muzzle;
            if (want.sqrMagnitude < 0.25f) return;
            var turn = Quaternion.FromToRotation(t.forward, want.normalized);
            turn.ToAngleAxis(out var angle, out var axis);
            if (angle > 180f) angle -= 360f;
            var near = Mathf.Clamp01((2f * AimFixMax - Mathf.Abs(angle)) / AimFixMax);
            angle = Mathf.Clamp(angle, -AimFixMax, AimFixMax) * w * near;
            if (Mathf.Abs(angle) < 1e-3f) return;
            var chain = 0;
            foreach (var b in _trunk) if (b != null) chain++;
            if (chain == 0) { _right.Bone.rotation = Quaternion.AngleAxis(angle, axis) * _right.Bone.rotation; return; }
            // (each bone about the same world axis: they add up along the chain to the whole turn at the shoulders)
            var share = Quaternion.AngleAxis(angle / chain, axis);
            foreach (var b in _trunk) if (b != null) b.rotation = share * b.rotation;
        }

        // ------------------------------------------------------------------------------------------- the end

        /// <summary>Out of the fight: the layers fade, the weapon goes to its holster halfway, the people's own systems as
        /// they were.</summary>
        public void End(float fade = 0.5f)
        {
            Release(fade);
            ClearAim();
            if (_hasSneak && _a != null) _a.SetBool(SneakId, false);
            if (isActiveAndEnabled) _sheathing = StartCoroutine(SheatheLater(fade * 0.5f));
            else Sheathe();
        }

        private Coroutine _handBack, _sheathing;
        private bool _handingBack, _sheatheDue;

        /// <summary>A fight's hand-back of this body (its view's end: the get-up waited for, the guard relaxed, the weapon put
        /// away, the layers let go), run on the body itself: a body destroyed while it runs takes it with it, a later fight's
        /// view taking the body stops it (<see cref="Ensure"/>), and a body put away (inactive) is let go at once
        /// (<see cref="OnDisable"/>), so the fight's layers are never left on a body that leaves the fight.</summary>
        public void HandBack(IEnumerator steps)
        {
            StopHandBack();
            EndHold("the fight's end");   // (S1)
            TurnInProgress = false;
            if (!isActiveAndEnabled) { End(0f); return; }
            _handingBack = true;
            _handBack = StartCoroutine(HandingBack(steps));
        }

        private IEnumerator HandingBack(IEnumerator steps)
        {
            yield return steps;
            _handingBack = false;
            HandedBack();
        }

        private void StopHandBack()
        {
            _handingBack = false; _sheatheDue = false;
            if (_handBack != null) { StopCoroutine(_handBack); _handBack = null; }
            if (_sheathing != null) { StopCoroutine(_sheathing); _sheathing = null; }
            HandedBack();
        }

        private System.Action _afterHandBack;

        /// <summary>Runs <paramref name="then"/> once this body's hand-back has ended: at once when none runs; also when it is stopped (a later
        /// fight's view takes the body, <see cref="Ensure"/>) or the body is put away (<see cref="OnDisable"/>). The fight puts the body's
        /// Animator culling back here (ruled 2026-12-02: the hand-back reads the Animator's state, which a completely culled Animator
        /// off-screen never moves on).</summary>
        public void AfterHandBack(System.Action then)
        {
            if (then == null) return;
            if (!_handingBack) { then(); return; }
            _afterHandBack += then;
        }

        private void HandedBack() { var t = _afterHandBack; _afterHandBack = null; t?.Invoke(); }

        private IEnumerator SheatheLater(float after)
        {
            var t = 0f;
            while (t < after) { t += Time.deltaTime; yield return null; }
            if (_fullWant < 0.5f) Sheathe();
        }

        private void OnDisable()
        {
            // (put away during its hand-back, which stops with it: the layers let go at once, the weapon put away in the first
            // frame it is back; the hierarchy cannot be changed while it is being deactivated)
            if (_handingBack) { StopHandBack(); Release(0.05f); ClearAim(); _sheatheDue = true; }
            EndHold("disabled");   // (S1)
            TurnInProgress = false;
            if (_pausedPlant && _plant != null) { _plant.enabled = _plantWasOn; _pausedPlant = false; }
            if (_pausedAmbient && _ambient != null) { _ambient.enabled = _ambientWasOn; _pausedAmbient = false; }
            if (_clear != null) _clear.Holding = false;
            if (_gaze != null) { _gaze.MaxNeckYaw = _gazeYaw0; _gaze.MaxRoll = _gazeRoll0; _gaze.SightWeight = 0f; }
            // (the base layer back to its locomotion, Foot IK and all, if the fighter stops while the stance had it)
            if (Standstill.On(_a) && _stanceBase != 0 && _loco != 0)
            {
                var info = _a.GetCurrentAnimatorStateInfo(0);
                if (info.shortNameHash == _stanceBase) _a.Play(_loco, 0, info.normalizedTime - Mathf.Floor(info.normalizedTime));
            }
        }

        private void OnDestroy()
        {
            if (_weapon != null) Destroy(_weapon);
            if (_dropped != null) Destroy(_dropped);
            if (_thrown != null) Destroy(_thrown);
        }
    }
}
