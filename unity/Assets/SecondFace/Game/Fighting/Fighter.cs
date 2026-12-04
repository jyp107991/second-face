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
            if (_haveAim) _aimAt += d;
            _fl.Pin += d; _fl.From += d; _fl.Was += d; _fr.Pin += d; _fr.From += d; _fr.Was += d;
        }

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
        private Transform _hips, _spine, _chest, _head, _upL, _loL, _footL, _upR, _loR, _footR;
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
        public bool Deferring => _deferred != null;
        /// <summary>(Q2) Waits until no play asked is waiting for a cut (bounded: the funnel plays it at <see cref="DeferBound"/>).</summary>
        public IEnumerator Started()
        {
            for (var w = 0f; _deferred != null && w < DeferBound + 1f; w += Time.deltaTime) yield return null;
        }
        private int _rootAsked = -1; private double _rootCut; private string _rootState; private float _rootAskedAt;
        private (string State, float? Fade, bool Restart, float? From)? _deferred; private float _deferredAt; private int _deferredFrame;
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

        private struct Foot { public bool Pinned, Stepping; public Vector3 Pin, From; public float T, W, Lift; public Vector3 Was; public bool HaveWas;
            public bool Hurry, Carry, HaveBall; public Vector3 CarryTo, BallOff; public float CarryT0, CarryT1;   // (K1)
            public float T54Speed, T54Far, T54Down; public string T54Trig;   // TEMP r54 (T52a2: Place's numbers, the last step's trigger)
            public Vector3 T55A0, T55R0, T55An0, T55Tn0, T55Pin0; public Quaternion T55Q0; public int T55F0; public bool T55Have;
            public Vector3 T56Hip0, T56Root0;
            // TEMP r58 (L2): the branch that placed the pin this frame and its moves; the clip ankle's sources this frame (S) and since the
            // pin's mark (C); the ankle, ball and heading after the solve last frame
            public string T58Br; public Vector3 T58Piv, T58Crp, T58Car, T58Want, T58AnkWas, T58BallWas; public float T58YawWas; public bool T58HaveAnk;
            public Vector3 T58R, T58A, T58T, T58L; public Quaternion T58Q; public bool T58HaveSrc;
            public Vector3 T58S0, T58S1, T58S2, T58S3, T58S4, T58C0, T58C1, T58C2, T58C3, T58C4, T58CPin; }   // TEMP r56 (H3: the hips and the clip's root at the pin's mark)   // TEMP r55 (G2: the pin's mark)
        private Foot _fl, _fr;
        private bool _turning;
        // each foot's sole in its bone's frame (the heel's and the ball's contact, from the bind with the feet flat; the body's
        // own mesh soles where BodySkin has them), and how far the hips are moved to put the soles on the ground
        private Vector3 _heelL, _ballL, _heelR, _ballR;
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
        /// finishes its arc over this share of <see cref="StepTime"/>.</summary>
        public float HurryShare = 1f / 3f;
        // (K1 a) the clip's own knees and each ankle's flat distance from the hips, read at the actor's turn's entry; the loaded foot
        private Vector2 _clipKnees = new(float.NaN, float.NaN), _clipUnder;
        private bool _loadedL;
        // (K1 b (2)) the full layer's crossfade the feet were last carried for
        private int _carriedFor;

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
            // the body's skeleton (the fight clips' turns back onto their actors are baked per skeleton) and the component that
            // turns it first in the frame
            _skel = CombatSet.SkeletonKey(_a);
            var first = GetComponent<ClipTurnFirst>();
            if (first == null) first = gameObject.AddComponent<ClipTurnFirst>();
            first.Fighter = this;
            _spine = _a.GetBoneTransform(HumanBodyBones.Spine);
            _chest = _a.GetBoneTransform(HumanBodyBones.UpperChest) ?? _a.GetBoneTransform(HumanBodyBones.Chest) ?? _spine;
            _head = _a.GetBoneTransform(HumanBodyBones.Head);
            _shoulderR = _a.GetBoneTransform(HumanBodyBones.RightShoulder);
            _upL = _a.GetBoneTransform(HumanBodyBones.LeftUpperLeg); _loL = _a.GetBoneTransform(HumanBodyBones.LeftLowerLeg); _footL = _a.GetBoneTransform(HumanBodyBones.LeftFoot);
            _upR = _a.GetBoneTransform(HumanBodyBones.RightUpperLeg); _loR = _a.GetBoneTransform(HumanBodyBones.RightLowerLeg); _footR = _a.GetBoneTransform(HumanBodyBones.RightFoot);
            // the trunk the fight's corrections turn: its bones above the legs. Biped's thighs hang from its Spine (Unity's
            // Spine bone, Bip01 Spine, not the Hips): turned after the feet were set, it swung both legs about it, the planted
            // feet 1.5-2.2 cm in a frame at every round of a long gun's aim (the correction taking a third of the recoil),
            // 88-135 cm/s (F4 in every aim, docs/COMBAT_ROOT_CAUSE.md 17)
            bool Carries(Transform b) => b != null && ((_upL != null && _upL.IsChildOf(b)) || (_upR != null && _upR.IsChildOf(b)));
            _trunk = new[] { _spine, _a.GetBoneTransform(HumanBodyBones.Chest), _a.GetBoneTransform(HumanBodyBones.UpperChest) }.Where(b => b != null && !Carries(b)).Distinct().ToArray();
            _lean = _trunk.Length > 0 ? _trunk[0] : null;
            _plant = GetComponent<FootPlant>();
            _ambient = GetComponent<Ambient>();
            _gaze = GetComponent<Gaze>();
            _clear = GetComponent<ArmClearance>();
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
                if (TryGetComponent<BodySkin>(out var skin))
                {
                    if (skin.SoleL is { Length: 4 }) { _heelL = skin.SoleL[0]; _ballL = skin.SoleL[2]; }
                    if (skin.SoleR is { Length: 4 }) { _heelR = skin.SoleR[0]; _ballR = skin.SoleR[2]; }
                }
            }
            _fl = default; _fr = default; _sink = 0f;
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
            InHand = false;
            if (!_holsters.TryGetValue(Held.Arms, out var h) || h.Bone == null) { _weapon.SetActive(false); return; }
            _weapon.SetActive(true);
            Attach(_weapon.transform, h.Bone, h.Pos, h.Rot);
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
        public bool Play(string state, float? fade = null, bool restart = false, float? from = null)
        {
            var s = CombatMotion.State(state);
            if (!Ready || s == null || _a == null || !_a.isActiveAndEnabled) return false;
            if (s.Only == "m" && Female || s.Only == "f" && !Female) return false;
            // (Q2, ruled 2026-12-03, the single funnel) a whole-body play asked over a root-applying play before its cut waits for the cut,
            // played then (Flush, in LateUpdate); a later ask meanwhile takes its place, as a later crossfade would have
            // (S1, ruled 2026-12-03 17:00Z) and while the body is bound (a root play still applying, or held for its shift); a root-applying play
            // also while a view's turn is under way (one writer at a time)
            var overTurn = s.Layer != CombatMotion.ArmsLayer && !Bound && TurnInProgress && RootRow(s, state, out _);
            if (s.Layer != CombatMotion.ArmsLayer && (Bound || overTurn))
            {
                if (_deferred == null) { _deferredAt = Time.time; _deferredFrame = Time.frameCount; }
                else DeferReplaced++;
                if (overTurn) TurnDeferrals++;
                _deferred = (state, fade, restart, from);
                return true;
            }
            return Issue(s, state, fade, restart, from, false);
        }

        /// <summary>(Q2) The play itself: its crossfade asked of the Animator (from a deferral, in LateUpdate: taken at its next update).</summary>
        private bool Issue(MotionState s, string state, float? fade, bool restart, float? from, bool late)
        {
            if (!Ready || s == null || _a == null || !_a.isActiveAndEnabled) return false;
            var layer = s.Layer == CombatMotion.ArmsLayer ? _armsLayer : _full;
            var f = Mathf.Max(0f, fade ?? s.Fade);
            _a.SetInteger(ArmsId, (int)Held.Arms);
            _a.SetBool(CrouchId, Crouched);
            if (!restart && Is(state) && s.Loop) { Bring(layer, f); return true; }
            var length = Set != null ? Set.Length(state, Female) : 1f;
            if (layer == _full && _applied != null) T41Play("Play", state, $"restart {restart} fade {f:0.000}");
            var same = layer == _full && SameState(s);
            _a.CrossFadeInFixedTime(s.AnimName(Female), f, layer, (from ?? s.From) * length);
            Bring(layer, f);
            if (layer == _full)
            {
                Current = state; _askedFull = late ? Time.frameCount + 1 : Time.frameCount; _plays++;
                // (S1, the restart fix) a play of the state the layer is in or crossfading into is a new instance: its time is read from it alone
                if (same) { _restartPlay = _plays; _restartT0 = from ?? s.From; _restartJudged = false; } else _restartPlay = -1;
                _rootAsked = RootRow(s, state, out _rootCut) ? _plays : -1; _rootState = state; _rootAskedAt = Time.time;
            }
            else { Carrying = state; _askedArms = Time.frameCount; }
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

        /// <summary>(Q2) The deferred play, played once the play it waits for is at its cut (or past the bound), in LateUpdate.</summary>
        private void Flush()
        {
            if (_deferred == null) return;
            var waited = Time.time - _deferredAt;
            var before = BeforeCut;
            // (S1) released on the acknowledged shift: not before the cut, nor while the play still applies or the body is held; a root play not
            // while a view's turn is under way
            var ds = CombatMotion.State(_deferred.Value.State);
            var waits = Bound || (TurnInProgress && RootRow(ds, _deferred.Value.State, out _));
            if (waits && !before && _applied != null && !_bodyHeld) { GapFrames++; if (_gapCounted != _deferredFrame) { _gapCounted = _deferredFrame; GapDeferrals++; } }
            if (waits && waited < DeferBound) return;
            var d = _deferred.Value; _deferred = null;
            Deferrals++; DeferMax = Mathf.Max(DeferMax, waited);
            var t = _applied != null && _appliedPlay == _rootAsked ? _appliedT : Progress(_rootState);
            if (waits) { DeferredAtBound++; Debug.LogWarning($"Fighter: {name}'s {d.State} deferred {waited:0.0} s over {_rootState}, {(before ? "not at its cut" : _bodyHeld ? "its body held for the shift" : _applied != null ? $"{_applied} still applying" : "a turn under way")} (t {t:0.000} of {_rootCut:0.000}): played at the bound (Q2, S1)"); _rootAsked = -1; }
            else Debug.Log($"Fighter: {name}'s {d.State} deferred {waited * 1000f:0} ms ({Time.frameCount - _deferredFrame} frames) over {_rootState}, played at t {t:0.000} of its cut {_rootCut:0.000} (Q2)");
            if (!Issue(CombatMotion.State(d.State), d.State, d.Fade, d.Restart, d.From, true)) Debug.LogWarning($"Fighter: {name}'s deferred {d.State} could not be played (Q2)");
        }

        /// <summary>(Q2) A deferred play dropped: a walk, a fall or a get-up came after it (as it would have taken the body from the play).</summary>
        private void DropDeferred(string by)
        {
            if (_deferred == null) return;
            DeferDropped++;
            Debug.Log($"Fighter: {name}'s deferred {_deferred.Value.State} dropped by {by}, {(Time.time - _deferredAt) * 1000f:0} ms on (Q2)");
            _deferred = null;
        }

        // TEMP u50b trace (A2, ruled 2026-12-03): every whole-body play asked while an applied play is under way, with its caller
        private void T41Play(string how, string state, string args)
        {
            var st = UnityEngine.StackTraceUtility.ExtractStackTrace().Split('\n');
            var keep = new List<string>();
            foreach (var l in st) { var t = l.Trim(); if (t.Length == 0 || t.StartsWith("UnityEngine.") || t.Contains("T41Play")) continue; keep.Add(t.Length > 110 ? t.Substring(0, 110) : t); if (keep.Count >= 9) break; }
            Debug.Log($"TRACE41p: {name} {how}({state}) {args} over applied {_applied} at t {_appliedT:0.000} f{Time.frameCount}: {string.Join(" < ", keep)}");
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
            if (_applied != null) T41Play("PlayNow", state, "");
            // (Q2) a get-up off the ragdoll plays at once: the fall has taken the body from any play; nothing deferred outlives it
            DropDeferred("PlayNow " + state);
            EndHold("a get-up");   // (S1)
            _a.Play(s.AnimName(Female), _full, s.From);
            _fullW = _fullWant = 1f; _armsW = _armsWant = 0f;
            _a.SetLayerWeight(_full, 1f); _a.SetLayerWeight(_armsLayer, 0f);
            Current = state; _plays++;
            _rootAsked = RootRow(s, state, out _rootCut) ? _plays : -1; _rootState = state; _rootAskedAt = Time.time;
            Drawn.T59Manual(_a, "Fighter.PlayNow Update(0)");   // TEMP r59 (N4 c)
            _a.Update(0f);
            _t57PlayNowF = Time.frameCount;   // TEMP r57 (K3)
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
                Moving = true;
                _fullWant = 0f; _fullRate = 1f / 0.25f;
                var carry = CombatMotion.Carry(Held.Arms);
                if (carry != null && InHand) Play(carry); else { _armsWant = 0f; Carrying = null; }
                if (_hasSneak) _a.SetBool(SneakId, crouched);
            }
            else
            {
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
            if (_a == null || !_a.isActiveAndEnabled) return false;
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
            if (_a == null || !_a.isActiveAndEnabled) return -1f;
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
            if (_deferred != null && _deferred.Value.State == state) yield return Started();
            var waited = 0f; var seen = false;
            var t46r = Restarting(state); var t46f = Time.frameCount; var t46o = t46r ? T46Old(state) : -1f; string t46e = null;   // TEMP u50b5t (Until)
            while (waited < timeout)
            {
                var p = Progress(state);
                if (p >= 0f) seen = true;
                if (p >= t || (seen && p < 0f)) { t46e = p >= t ? $"reached t {p:0.000}" : "left"; break; }
                waited += Time.deltaTime;
                yield return null;
            }
            // TEMP u50b5t (Until): a wait over a restart, its length and end, and the old outgoing read at its start
            if (t46r) { T46Waits++; T46WaitMax = Mathf.Max(T46WaitMax, Time.frameCount - t46f); if (t46e == null) T46AtBound++;
                Debug.Log($"TRACE46u: {name} {state} restart wait {Time.frameCount - t46f} frames ({waited:0.000} s) to t {t:0.000}, {t46e ?? $"AT THE BOUND {timeout:0.0} s"}; the outgoing read at its start {t46o:0.000} ({(t46o >= t ? "would have returned at once" : "would have waited")}); so far {T46Waits}, max {T46WaitMax} frames, {T46AtBound} at the bound"); }
        }
        // TEMP u50b5t (Until): restart waits counted; the pre-u50b5 read (the state's hash on the full layer, next then current)
        public static int T46Waits { get; private set; }
        public static int T46WaitMax { get; private set; }
        public static int T46AtBound { get; private set; }
        private float T46Old(string state)
        {
            var s = CombatMotion.State(state);
            if (s == null || _a == null || _full < 0) return -1f;
            var hash = Animator.StringToHash(s.AnimName(Female));
            if (_a.IsInTransition(_full)) { var n = _a.GetNextAnimatorStateInfo(_full); if (n.shortNameHash == hash) return n.normalizedTime; }
            var c = _a.GetCurrentAnimatorStateInfo(_full);
            return c.shortNameHash == hash ? c.normalizedTime : -1f;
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

        private void Update()
        {
            T57Snap(ref _t57U, ref _t57UF); if (_a != null && _a.cullingMode != AnimatorCullingMode.AlwaysAnimate) { _t57CullU = _a.cullingMode; _t57VisU = T57Vis(); } T57Hips("update");   // TEMP r57 (K3)
            if (!Ready || _a == null || !_a.enabled) return;
            if (_sheatheDue) { _sheatheDue = false; if (_fullWant < 0.5f) Sheathe(); }
            var dt = Time.deltaTime;
            if (_drawnAgain) { _fullW = _fullWant; _armsW = _armsWant; }   // (K3, L3) after a cull: the layers at their weights (no signal read at Update)
            _fullW = Mathf.MoveTowards(_fullW, _fullWant, _fullRate * dt);
            _armsW = Mathf.MoveTowards(_armsW, _armsWant, _armsRate * dt);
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
            if (!Ready || _a == null || !_a.enabled) return null;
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
                AppliedEndCause = now != null && now != was ? now : _plays != _appliedPlay ? (now == was ? "restart" : Current ?? "none") : !Ready || _a == null || !_a.enabled ? "animator"
                    : Moving ? "walk" : _fullW < 0.5f ? "layer" : Current ?? "none";
                if (AppliedEndCause == "animator") Debug.Log($"TRACE54A: {name}'s {was} ended at t {AppliedEndT:0.000} f{Time.frameCount} by the animator: Ready {Ready}, animator {(_a == null ? "null" : _a.enabled ? "on" : "OFF")}, ragdoll {(_a != null && _a.GetComponent<SecondFace.Game.People.Ragdoll>() is { } t54rg ? (t54rg.Fallen ? "fallen" : "up") : "none")}");   // TEMP r54 (T52a2 iv)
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
            if (_rootAsked >= 0 && (_applied == null || _appliedPlay != _rootAsked) && Time.time - _rootAskedAt > DeferBound)
            {
                Debug.LogWarning($"Fighter: {name}'s {_rootState} asked {Time.time - _rootAskedAt:0.0} s ago never applied its root (Q2)");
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
            _bodyHeld = true; _heldAt = Time.time; _heldFrame = Time.frameCount; _heldFor = state; Holds++;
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
        /// <summary>(S1) What binds the body now (logs).</summary>
        public string BoundWhy => BeforeCut ? $"{_rootState} before its cut" : _applied != null ? $"{_applied} applying" : _bodyHeld ? $"held for {_heldFor}'s shift"
            : _deferred != null ? $"{_deferred.Value.State} deferred" : "free";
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
            var frames = Time.frameCount - _heldFrame; var secs = Time.time - _heldAt;
            HoldHist[Mathf.Clamp(frames, 0, HoldHist.Length - 1)]++;
            HoldMaxFrames = Mathf.Max(HoldMaxFrames, frames); HoldMaxSecs = Mathf.Max(HoldMaxSecs, secs);
            HoldEnds[by] = HoldEnds.TryGetValue(by, out var n) ? n + 1 : 1;
            if (by != "shift") Debug.Log($"Fighter: {name}'s hold for {_heldFor}'s shift ended by {by} after {frames} frames ({secs * 1000f:0} ms) (S1)");
        }

        private void HoldBound()
        {
            if (!_bodyHeld || Time.time - _heldAt <= DeferBound) return;
            HoldsAtBound++;
            Debug.LogWarning($"Fighter: {name} held {Time.time - _heldAt:0.0} s for {_heldFor}'s shift and never shifted: let go at the bound (S1)");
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
            if (!Ready || _a == null || !_a.enabled || _full < 0) return was;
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
            T57Snap(ref _t57M, ref _t57MF); T57Hips("animator move");   // TEMP r57 (K3)
            _animFrame = Time.frameCount;
            if (T53FeetOn && _a != null) _t56RootSum += _a.deltaPosition;   // TEMP r56 (H3: the clip's root travel)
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

        private void LateUpdate()
        {
            _animFrame = Time.frameCount;
            T56Stride();   // TEMP r56 (H4)
            if (T53FeetOn && Body != null) T53LateY = Body.position.y;   // TEMP r53
            if (T53FeetOn) { _t55KlL = T55Knee(true); _t55KrL = T55Knee(false); }   // TEMP r55 (G2 iii)
            OffError = -1f; MainError = -1f;
            if (!Ready || _a == null || !_a.enabled) { FollowApplied(); HoldBound(); Flush(); return; }
            var dt = Time.deltaTime;
            var info = _a.IsInTransition(_full) ? _a.GetNextAnimatorStateInfo(_full) : _a.GetCurrentAnimatorStateInfo(_full);
            if (_fullWant > 0.5f && Names.TryGetValue(info.shortNameHash, out var now)) Current = now;
            FollowApplied();
            HoldBound();
            Flush();
            // (the full layer's state now and its clip's normalized time: the clip's own plant record is read there)
            _fullState = Names.TryGetValue(info.shortNameHash, out var playing) ? playing : null;
            _fullT = info.loop ? info.normalizedTime - Mathf.Floor(info.normalizedTime) : Mathf.Clamp01(info.normalizedTime);
            T54Crouch();   // TEMP r54 (T52a2 iii)
            T55Cower();   // TEMP r55 (G5)
            if (_armsWant > 0.5f)
            {
                var ai = _a.IsInTransition(_armsLayer) ? _a.GetNextAnimatorStateInfo(_armsLayer) : _a.GetCurrentAnimatorStateInfo(_armsLayer);
                if (Names.TryGetValue(ai.shortNameHash, out var carry)) Carrying = carry;
            }
            // (H5, ruled 2026-12-04) the passes below correct the pose the Animator wrote this frame; on a frame it wrote none (its body out
            // of sight, its transforms' update culled) they are skipped and the feet's pins let go, so the first frame drawn again starts
            // from the Animator's own pose
            if (!BonesWritten) T56End(false);   // TEMP r56 (H5)
            if (!BonesWritten) { CulledSkips++; _fl = default; _fr = default; _sink = 0f; _drawnAgain = true; T57Hips("end (skipped)"); Drawn.T58Skip("Fighter.Late"); return; }   // TEMP r57 (K3: T57Hips), r58 (L4: T58Skip)
            if (Drawn.Again(_a)) _drawnAgain = true;   // (L4) the first frame drawn again by the body's one signal (a frame unread counts as unseen)
            using var t58 = new Drawn.T58Scope("Fighter.Late");   // TEMP r58 (L4)
            var t56 = System.Diagnostics.Stopwatch.GetTimestamp();   // TEMP r56 (H5: the passes' cost)
            if (_pausedPlant && _fullW > 0.01f) Feet(Smooth(_fullW), dt, Pins(CombatMotion.State(Current)?.Gate));
            else { _fl = default; _fr = default; _sink = 0f; }
            Springs(dt);
            Hands(dt);
            _drawnAgain = false;   // (K3)
            _t55Ik = "";   // TEMP r55 (G2 iii)
            _t56Ticks += System.Diagnostics.Stopwatch.GetTimestamp() - t56; T56End(true);   // TEMP r56 (H5)
            T57Hips("end");   // TEMP r57 (K3)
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

        /// <summary>The turn and shift put on the hips this frame (degrees, m in the world): tests read them.</summary>
        public float TurnAngle { get; private set; }
        public Vector3 TurnShift { get; private set; }
        /// <summary>The turn put on the hips this frame, in the body's root frame (identity: none), and the larger of the two
        /// thighs' (degrees).</summary>
        public Quaternion TurnRot { get; private set; } = Quaternion.identity;
        public Quaternion TurnThighL { get; private set; } = Quaternion.identity;
        public Quaternion TurnThighR { get; private set; } = Quaternion.identity;
        public float TurnThighs { get; private set; }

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
            T55Stage(true);   // TEMP r55 (G2 iii: the animator's output)
            T56Entry();   // TEMP r56 (H5: the bones written, against the signal)
            T57Hips("actor's turn entry");   // TEMP r57 (K3)
            // (K1 a) the clip's own pose, before any pass: its knees and each ankle's distance from under the hips
            _clipKnees = new Vector2(KneeBend(true), KneeBend(false));
            if (_hips != null && _footL != null && _footR != null)
                _clipUnder = new Vector2(Flat(_footL.position - _hips.position).magnitude, Flat(_footR.position - _hips.position).magnitude);
            if (RecordAnimatorKnees) { AnimatorKnees = _clipKnees; AnimatorKneesFrame = Time.frameCount; }
            TurnAngle = 0f; TurnShift = Vector3.zero; TurnRot = TurnThighL = TurnThighR = Quaternion.identity; TurnThighs = 0f;
            if (!BonesWritten) { Drawn.T58Skip("Fighter.Turn"); return; }   // (H5: no pose written this frame to turn); TEMP r58 (L4: T58Skip)
            using var t58 = new Drawn.T58Scope("Fighter.Turn");   // TEMP r58 (L4)
            var t56 = System.Diagnostics.Stopwatch.GetTimestamp();   // TEMP r56 (H5: the passes' cost)
            if (!Ready || _a == null || !_a.enabled || _hips == null || Set == null || _skel == null || _full < 0) return;
            var w = Smooth(_fullW);
            if (w <= 0.001f) return;
            TurnOf(_a.GetCurrentAnimatorStateInfo(_full), out var hips, out var tl, out var tr, out var shift);
            if (_a.IsInTransition(_full))
            {
                TurnOf(_a.GetNextAnimatorStateInfo(_full), out var hn, out var ln, out var rn, out var sn);
                var k = Mathf.Clamp01(_a.GetAnimatorTransitionInfo(_full).normalizedTime);
                hips = Quaternion.Slerp(hips, hn, k); tl = Quaternion.Slerp(tl, ln, k); tr = Quaternion.Slerp(tr, rn, k); shift = Vector3.Lerp(shift, sn, k);
            }
            hips = Quaternion.Slerp(Quaternion.identity, hips, w); tl = Quaternion.Slerp(Quaternion.identity, tl, w); tr = Quaternion.Slerp(Quaternion.identity, tr, w); shift *= w;
            var root = _a.transform;
            var rr = root.rotation; var ir = Quaternion.Inverse(rr);
            // (the hips first, every bone under them with it; then each thigh about its own joint)
            _hips.rotation = rr * hips * ir * _hips.rotation;
            if (_upL != null) _upL.rotation = rr * tl * ir * _upL.rotation;
            if (_upR != null) _upR.rotation = rr * tr * ir * _upR.rotation;
            var move = root.TransformVector(shift);
            _hips.position += move;
            TurnAngle = Quaternion.Angle(Quaternion.identity, hips); TurnShift = move; TurnRot = hips; TurnThighL = tl; TurnThighR = tr;
            TurnThighs = Mathf.Max(Quaternion.Angle(Quaternion.identity, tl), Quaternion.Angle(Quaternion.identity, tr));
            { var t59dt = Time.deltaTime; var t59ok = _t59TurnF == Time.frameCount - 1 && t59dt > 0f;   // TEMP r59 (N2: the actor's turn's rates)
              _t59RateH = t59ok ? Quaternion.Angle(_t59H, hips) / t59dt : float.NaN; _t59RateL = t59ok ? Quaternion.Angle(_t59L, tl) / t59dt : float.NaN; _t59RateR = t59ok ? Quaternion.Angle(_t59R, tr) / t59dt : float.NaN;
              _t59H = hips; _t59L = tl; _t59R = tr; _t59TurnF = Time.frameCount; }
            _t56Ticks += System.Diagnostics.Stopwatch.GetTimestamp() - t56;   // TEMP r56 (H5)
            T55Stage(false);   // TEMP r55 (G2 iii: after the actor's turn)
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
            _a.CrossFadeInFixedTime(stance ? _stanceBase : _loco, BaseFade, 0, phase * info.length);
        }

        /// <summary>The base layer's crossfade into and out of <see cref="CombatMotion.StanceBase"/> (s): the fight's
        /// layer's own (<see cref="Locomote"/>'s 0.25 s), so Foot IK eases out as the stance comes in.</summary>
        public const float BaseFade = 0.25f;

        // ------------------------------------------------------------------------------------------- the feet

        private float GroundAt(Vector3 at, float fallback)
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
        /// left as the clip has it.</item>
        /// <item>Planted feet (in the stances that stand: <see cref="Pins"/>): the clip's own planted foot creeping or swaying is
        /// followed (held at the place it came down, a straight standing knee bent 14-22° on a centimetre of the clip's sway: K1
        /// in the aim, 2026-11-17); a foot the clip slides fast (a crossfade between two stances: F4 130-208 cm/s going into
        /// cover and hands up) stays where it stands and steps to the new place once it is <see cref="StepReach"/> away, lifted on
        /// an arc, one foot at a time; one left more than <see cref="Replant"/> off when the clip is still steps there too.</item>
        /// </list>
        /// </summary>
        private void Feet(float w, float dt, bool pin)
        {
            if (_footL == null || _footR == null || _hips == null || Body == null || dt <= 0f) return;
            var root = Body.position.y;
            var gL = GroundAt(_footL.position, root); var gR = GroundAt(_footR.position, root);
            var eL = SoleLow(_footL, _heelL, _ballL) - gL; var eR = SoleLow(_footR, _heelR, _ballR) - gR;
            var t53eL = eL; var t53eR = eR; var t53h = _hips.position.y;   // TEMP r53
            var t54in = T53FeetOn ? $"entry: {T54Legs()} hips {_hips.position:F4}" : null;   // TEMP r54
            // the hips: the lower sole onto its ground (on a slope, the higher one's less 1.5 cm, so the downhill leg reaches)
            var lo = Mathf.Min(eL, eR); var hi = Mathf.Max(eL, eR);
            // a foot the clip's own record of its actor's contacts lifts (CombatSet.ClipFacts.DownL/DownR: a step, a duck's or a
            // blow's) sets nothing: taken as the "higher sole" it brought the hips down until it nearly met the floor, the standing
            // leg was drawn up through it and folded (a duck's 112° knee to 150°: Kb in the dodge, docs/COMBAT_ROOT_CAUSE.md 18), and
            // the lifted foot was set down. (The planted feet the bodies stood 7-11 cm apart in height where the actors stand them
            // level are the retarget's, put back before this by the clip's turn onto its actor, item 19; the rule that brought the
            // hips down for each planted leg's reach, item 17, folded the planted leg instead and is gone.)
            var liftL = RecordDown(true) == false; var liftR = RecordDown(false) == false;
            if (liftL != liftR) lo = hi = liftL ? eR : eL;
            var want = -Mathf.Clamp(hi - 0.015f, lo, hi);
            want = Mathf.Clamp(want, -0.2f, 0.2f);
            // (K3) eased at 25/s from the last frame's; at its target on a foot's first frame and on the first frame drawn after a cull
            _sink = (_fl.HaveWas || _fr.HaveWas) && !_drawnAgain ? Mathf.Lerp(_sink, want, 1f - Mathf.Exp(-25f * dt)) : want;
            _t57Want = want; _t57Lo = lo; _t57Hi = hi; _t57LiftL = liftL; _t57LiftR = liftR;   // TEMP r57 (K3)
            _hips.position += Vector3.up * (_sink * w);
            eL += _sink * w; eR += _sink * w;
            var t54sk = T53FeetOn ? $"after the sink: hips {_hips.position:F4} footL {_footL.position:F4} footR {_footR.position:F4} eL {eL * 100f:0.00} eR {eR * 100f:0.00} cm" : null;   // TEMP r54
            var k = _hipHeight / 0.935f;
            // (K1 a) the loaded foot by the clip's own pose (the straighter knee; with the knees within LoadKnee, the foot nearer under the
            // hips), read again only while no foot is stepping, so it never changes mid-step
            if (!_fl.Stepping && !_fr.Stepping && !float.IsNaN(_clipKnees.x) && !float.IsNaN(_clipKnees.y))
                _loadedL = Mathf.Abs(_clipKnees.x - _clipKnees.y) >= LoadKnee ? _clipKnees.x < _clipKnees.y : _clipUnder.x <= _clipUnder.y;
            if (pin) Carries(k);   // (K1 b (2))
            // (K1 a) the unloaded foot steps first: the loaded one waits while the unloaded one is due to step
            bool Due(Foot f, Transform t) => f.Pinned && !f.Stepping && !f.Carry && Flat(t.position - f.Pin).magnitude > Replant * k;
            var waitL = _loadedL && Due(_fr, _footR); var waitR = !_loadedL && Due(_fl, _footL);
            _t55Left = true;   // TEMP r55
            var wantL = Place(ref _fl, ref _fr, _footL.position, eL, dt, pin, k, liftL, _loadedL, waitL, BallOff(_footL, _ballL));
            _t55Left = false;   // TEMP r55
            var wantR = Place(ref _fr, ref _fl, _footR.position, eR, dt, pin, k, liftR, !_loadedL, waitR, BallOff(_footR, _ballR));
            if (T53FeetOn) T56Reach(wantL, wantR, w, lo, hi, want, liftL, liftR);   // TEMP r56 (H3)
            var rotL = _footL.rotation; var rotR = _footR.rotation;
            TwoBone.Solve(_upL, _loL, _footL, wantL, w, _loL.position + Front * 0.3f);
            TwoBone.Solve(_upR, _loR, _footR, wantR, w, _loR.position + Front * 0.3f);
            _footL.rotation = rotL; _footR.rotation = rotR;
            T58Feet(ref _fl, _footL, _ballL, "L", dt, true); T58Feet(ref _fr, _footR, _ballR, "R", dt, false);   // TEMP r58 (L2)
            SoleOver = new Vector2(SoleLow(_footL, _heelL, _ballL) - gL, SoleLow(_footR, _heelR, _ballR) - gR);
            if (T53FeetOn) T53Feet = $"root {root:0.0000} hips {t53h:0.0000}->{_hips.position.y:0.0000} gL {gL:0.0000} gR {gR:0.0000} eL {t53eL * 100f:0.00} eR {t53eR * 100f:0.00} cm lo {lo * 100f:0.00} hi {hi * 100f:0.00} lift {liftL}/{liftR} want {want * 100f:0.00} sink {_sink * 100f:0.00} cm w {w:0.00} "
                + $"wantL {wantL:F4} footL {_footL.position:F4} wantR {wantR:F4} footR {_footR.position:F4} soles {SoleOver.x * 100f:0.00}/{SoleOver.y * 100f:0.00} cm pin {pin} pinned {_fl.Pinned}/{_fr.Pinned} stepping {_fl.Stepping}/{_fr.Stepping}" + T54Tail(t54in, t54sk, wantL, wantR);   // TEMP r53 + r54
            if (T53FeetOn) T55Stages = T55StagesNow();   // TEMP r55 (G2 iii)
            Planted = new Vector2(_fl.Pinned && !_fl.Stepping ? 1f : 0f, _fr.Pinned && !_fr.Stepping ? 1f : 0f);
        }

        // the full layer's state and its clip's normalized time, this frame
        private string _fullState;
        private float _fullT;

        /// <summary>Whether the clip the full layer plays has this foot down now by its own record of its actor's contacts
        /// (<see cref="CombatSet.ClipFacts.DownL"/>); null: no record (both taken as down).</summary>
        private bool? RecordDown(bool left)
        {
            if (Set == null || _fullState == null) return null;
            var s = CombatMotion.State(_fullState);
            var facts = s != null ? Set.ClipOf(s.ClipFor(Female)) : null;
            var spans = facts == null ? null : left ? facts.DownL : facts.DownR;
            if (spans == null || spans.Length < 2) return null;
            for (var i = 0; i + 1 < spans.Length; i += 2) if (_fullT >= spans[i] && _fullT <= spans[i + 1]) return true;
            return false;
        }

        /// <summary>Each foot's lowest sole point over its ground after the fight's feet (m; left, right), and whether each is
        /// planted (1) this frame: tests read them.</summary>
        public Vector2 SoleOver { get; private set; }
        // TEMP r53 (T52a feet trace): Feet's own numbers on its last frame and the body's Y at LateUpdate's entry, while on
        public static bool T53FeetOn;
        public string T53Feet { get; private set; }
        // TEMP r55 (G2 iii, G5): the legs, feet and hips at the animator's output (the actor's turn's entry, -30), after the actor's turn and at
        // the fighter's own entry (after the gaze, the hands and the arms' clearance); the IK pass's goals; the pin's drift decomposed
        public string T55Stages { get; private set; }
        private float _t55KlA, _t55KrA, _t55KlT, _t55KrT, _t55KlL, _t55KrL, _t55HipA, _t55HipT;
        private Vector3 _t55FlA, _t55FrA, _t55FlT, _t55FrT; private bool _t55Left; private string _t55Ik = "";
        private Vector3 T55Local(Vector3 p) => Body != null ? Quaternion.Inverse(Body.rotation) * (p - Body.position) : p;
        private float T55Knee(bool left)
        {
            var u = left ? _upL : _upR; var l = left ? _loL : _loR; var f = left ? _footL : _footR;
            return u == null || l == null || f == null ? float.NaN : Vector3.Angle(l.position - u.position, f.position - l.position);
        }
        private void T55Stage(bool entry)
        {
            if (_hips == null || _footL == null || _footR == null) return;
            var kl = T55Knee(true); var kr = T55Knee(false); var h = _hips.position.y; var fl = T55Local(_footL.position); var fr = T55Local(_footR.position);
            if (entry) { _t55KlA = _t55KlT = kl; _t55KrA = _t55KrT = kr; _t55HipA = _t55HipT = h; _t55FlA = _t55FlT = fl; _t55FrA = _t55FrT = fr; }
            else { _t55KlT = kl; _t55KrT = kr; _t55HipT = h; _t55FlT = fl; _t55FrT = fr; }
        }
        private void OnAnimatorIK(int layer)   // TEMP r55 (G2 iii): the IK pass's foot goals and weights, read only
        {
            if (!T53FeetOn || _a == null) return;
            if (_t55Ik.Length > 4000) _t55Ik = "";
            string Goal(AvatarIKGoal g) => $"{g} w {_a.GetIKPositionWeight(g):0.00}/{_a.GetIKRotationWeight(g):0.00} at {T55Local(_a.GetIKPosition(g)):F3}";
            _t55Ik += $"[layer {layer}: {Goal(AvatarIKGoal.LeftFoot)}; {Goal(AvatarIKGoal.RightFoot)}; knee hints w {_a.GetIKHintPositionWeight(AvatarIKHint.LeftKnee):0.00}/{_a.GetIKHintPositionWeight(AvatarIKHint.RightKnee):0.00}] ";
        }
        private string T55Base()
        {
            var i = _a.GetCurrentAnimatorStateInfo(0);
            string N(int h) => h == _stanceBase ? "fight_stand" : h == _loco ? "Locomotion" : $"#{h}";
            var s = $"{N(i.shortNameHash)} t {i.normalizedTime:0.000}";
            if (_a.IsInTransition(0)) s += $" -> {N(_a.GetNextAnimatorStateInfo(0).shortNameHash)} at {_a.GetAnimatorTransitionInfo(0).normalizedTime:0.00}";
            return s;
        }
        private string T55StagesNow() =>
            $"animator output: knee L {_t55KlA:0.0} R {_t55KrA:0.0} hips y {_t55HipA:0.0000} footL {_t55FlA:F4} footR {_t55FrA:F4} | after the actor's turn: knee L {_t55KlT:0.0} R {_t55KrT:0.0} "
            + $"hips y {_t55HipT:0.0000} footL {_t55FlT:F4} footR {_t55FrT:F4} (turn {TurnAngle:0.00} deg, thighs {TurnThighs:0.00} deg) | the fighter's entry: knee L {_t55KlL:0.0} R {_t55KrL:0.0} | "
            + $"IK pass: {(_t55Ik.Length > 0 ? _t55Ik : "none")}| animator: base {T55Base()}, stabilizeFeet {_a.stabilizeFeet} feetPivot {_a.feetPivotActive:0.00} massCenter {_a.layersAffectMassCenter} "
            + $"humanScale {_a.humanScale:0.000} rootMotion {_a.applyRootMotion} cull {_a.cullingMode} update {_a.updateMode}; the plant {(_plant != null ? (_plant.enabled ? "on" : "off") : "none")}";
        private void T55Pin(ref Foot f, Vector3 a)
        {
            if (Body == null) return;
            f.T55A0 = a; f.T55R0 = Body.position; f.T55Q0 = Body.rotation; f.T55An0 = _t55Left ? _t55FlA : _t55FrA; f.T55Tn0 = _t55Left ? _t55FlT : _t55FrT;
            f.T55Pin0 = f.Pin; f.T55F0 = Time.frameCount; f.T55Have = true;
            f.T58C0 = f.T58C1 = f.T58C2 = f.T58C3 = f.T58C4 = f.T58CPin = Vector3.zero;   // TEMP r58 (L2)
            if (_hips != null) f.T56Hip0 = _hips.position; f.T56Root0 = _t56RootSum;   // TEMP r56 (H3)
        }
        private string T55Drift(Foot f, Vector3 a)
        {
            if (!f.T55Have || Body == null) return " [T55 drift: no mark]";
            var r = Body.position; var q = Body.rotation;
            var l0 = Quaternion.Inverse(f.T55Q0) * (f.T55A0 - f.T55R0); var l = Quaternion.Inverse(q) * (a - r);
            var an = _t55Left ? _t55FlA : _t55FrA; var tn = _t55Left ? _t55FlT : _t55FrT;
            var total = Flat(a - f.T55A0); var creep = Flat(f.Pin - f.T55Pin0);
            var move = Flat(r - f.T55R0); var turn = Flat(q * l0 - f.T55Q0 * l0);
            var anim = Flat(q * (an - f.T55An0)); var actor = Flat(q * ((tn - an) - (f.T55Tn0 - f.T55An0))); var rest = Flat(q * ((l - tn) - (l0 - f.T55Tn0)));
            string V(Vector3 v) => $"{v.magnitude * 100f:0.00} cm ({v.x * 100f:0.00}, {v.z * 100f:0.00})";
            return $" [T55 {(_t55Left ? "L" : "R")} since the pin's mark f{f.T55F0} ({Time.frameCount - f.T55F0} frames): the ankle moved {V(total)} = the body's move {V(move)} + the body's turn {V(turn)} "
                + $"({Quaternion.Angle(f.T55Q0, q):0.00} deg) + the animator's foot in the body's frame {V(anim)} + the actor's turn {V(actor)} + after it (the layers, the sink) {V(rest)}; "
                + $"the pin followed {V(creep)}; the drift {V(total - creep)}]";
        }
        // TEMP r56 (H3): a planted leg whose target is past its reach: the pin against the Animator's foot, the hips' travel since the pin,
        // the clip's root travel against the body's, the sink and its limit
        private int _t56ReachN; private Vector3 _t56RootSum;
        private void T56Reach(Vector3 wantL, Vector3 wantR, float w, float lo, float hi, float sinkWant, bool liftL, bool liftR)
        {
            if (_t56ReachN >= 40 || Body == null || _hips == null) return;
            foreach (var left in new[] { true, false })
            {
                var f = left ? _fl : _fr; var u = left ? _upL : _upR; var l = left ? _loL : _loR; var ft = left ? _footL : _footR; var wnt = left ? wantL : wantR;
                if (!f.Pinned || f.Stepping || u == null || l == null || ft == null) continue;
                var len = (l.position - u.position).magnitude + (ft.position - l.position).magnitude;
                var reach = (wnt - u.position).magnitude; var shortBy = reach - len;
                if (shortBy < 0.005f) continue;
                _t56ReachN++;
                var an = Body.position + Body.rotation * (left ? _t55FlA : _t55FrA);
                string V(Vector3 v) => $"({v.x * 100f:0.00}, {v.y * 100f:0.00}, {v.z * 100f:0.00}) cm";
                Debug.Log($"TRACE56S: {name} f{Time.frameCount} {_fullState} t {_fullT:0.000} {(left ? "L" : "R")}: short {shortBy * 100f:0.00} cm (reach {reach:0.0000} of the leg {len:0.0000} m); "
                    + $"the pin {V(f.Pin)} against the Animator's foot {V(an)}: off {V(Flat(an) - Flat(f.Pin))}; since the pin (f{f.T55F0}, {Time.frameCount - f.T55F0} frames): the hips moved {V(_hips.position - f.T56Hip0)}, "
                    + $"the clip's root {V(_t56RootSum - f.T56Root0)} against the body's {V(Body.position - f.T55R0)}; the sink {_sink * 100f:0.00} cm (x w {w:0.00}) toward {sinkWant * 100f:0.00} "
                    + $"(clamped to 20 cm; lo {lo * 100f:0.00} hi {hi * 100f:0.00}; lifted L {liftL} R {liftR}); the pin's weight {f.W:0.00}; want y {wnt.y:0.0000} hips y {_hips.position.y:0.0000} body y {Body.position.y:0.0000}");
            }
        }
        // TEMP r56 (H4): a watched mover's played stride speed (the Animator's base layer's clips by their weights x each clip's speed on
        // this body x LocoRate) against the body's own speed and the lower foot's world slide, each frame of its walk's last metre and arrival
        public static readonly Dictionary<Animator, (string Id, float Left, int Frame)> T56Walkers = new();
        private Vector3 _t56Body, _t56Low; private int _t56BodyF = -1;
        private void T56Stride()
        {
            if (_a == null || Body == null || _footL == null || _footR == null || T56Walkers.Count == 0 || !T56Walkers.TryGetValue(_a, out var wk) || Time.frameCount - wk.Frame > 15) return;
            var dt = Time.deltaTime;
            var lowL = _footL.position.y <= _footR.position.y; var low = lowL ? _footL.position : _footR.position;
            var had = _t56BodyF == Time.frameCount - 1;
            var body = Flat(Body.position - _t56Body).magnitude / Mathf.Max(1e-5f, dt); var slide = Flat(low - _t56Low).magnitude / Mathf.Max(1e-5f, dt);
            _t56Body = Body.position; _t56Low = low; _t56BodyF = Time.frameCount;
            if (!had || wk.Left > 1f) return;
            var clips = SecondFace.Game.People.Pace.ClipsOf(_a); var hip = SecondFace.Game.People.Pace.Hip(_a); var fem = SecondFace.Game.People.Pace.Female(_a);
            var rate = _a.GetFloat("LocoRate"); var played = 0f; var s = "";
            void Add(AnimatorClipInfo[] infos, float k, string tag)
            {
                foreach (var ci in infos)
                {
                    if (ci.clip == null) continue;
                    var cw = ci.weight * k; var cs = float.NaN;
                    foreach (var c in clips) if (ci.clip.name == c.Name || ci.clip.name.EndsWith(c.Name)) { cs = c.Speed * Mathf.Max(0.3f, hip) / c.Hip * SecondFace.Game.People.Pace.Stride(c.Name, fem); break; }
                    if (!float.IsNaN(cs)) played += cw * cs * rate;
                    s += $" {tag}{ci.clip.name} w {cw:0.000} v {cs:0.000};";
                }
            }
            var inT = _a.IsInTransition(0); var kk = inT ? _a.GetAnimatorTransitionInfo(0).normalizedTime : 0f;
            Add(_a.GetCurrentAnimatorClipInfo(0), inT ? 1f - kk : 1f, "");
            if (inT) Add(_a.GetNextAnimatorClipInfo(0), kk, "next ");
            Debug.Log($"TRACE56V: {wk.Id} f{Time.frameCount} left {wk.Left:0.0000} dt {dt * 1000f:0.0} ms: played {played:0.0000} m/s (Speed {_a.GetFloat("Speed"):0.0000} LocoRate {rate:0.0000} hip {hip:0.000}{(inT ? $" in transition {kk:0.000}" : "")}) "
                + $"against the body's {body:0.0000} m/s; the lower foot ({(lowL ? "L" : "R")}) slides {slide:0.0000} m/s |{s}");
        }
        // TEMP r56 (H5): the bones written, read against the signal: the hips' and thighs' local pose at the actor's turn's entry against the
        // same at the end of the last frame's passes (only the Animator writes them in between); the first frame written after a culled
        // run; the passes' cost
        private Vector3 _t56HipP; private Quaternion _t56HipR, _t56ThL, _t56ThR; private int _t58Off; private int _t56EndF = -2, _t56Run, _t56Agree, _t56Disagree, _t56Unknown, _t56Skips, _t56Written;
        // TEMP r57 (K3): the bones' local pose at Fighter.Update (order 30) and at OnAnimatorMove (after the Animator's evaluation, before
        // it writes), against the last frame's end and the actor's turn's entry; a townsperson's hips jumping between checkpoints
        private (Vector3 P, Quaternion H, Quaternion L, Quaternion R) _t57U, _t57M; private int _t57UF = -1, _t57MF = -1, _t57PlayNowF = -1;
        private AnimatorCullingMode _t57CullU; private int _t57VisU; private readonly List<Renderer> _t57R = new();
        private int T57Vis() { GetComponentsInChildren(false, _t57R); var n = 0; foreach (var r in _t57R) if (r != null && r.isVisible) n++; _t57R.Clear(); return n; }
        private float _t57Want, _t57Lo, _t57Hi; private bool _t57LiftL, _t57LiftR;
        private float _t57H = float.NaN; private string _t57HAt; private int _t57HF, _t57HN;
        private void T57Snap(ref (Vector3 P, Quaternion H, Quaternion L, Quaternion R) s, ref int f)
        {
            if (_hips == null || _upL == null || _upR == null) return;
            s = (_hips.localPosition, _hips.localRotation, _upL.localRotation, _upR.localRotation); f = Time.frameCount;
        }
        private static string T57Diff((Vector3 P, Quaternion H, Quaternion L, Quaternion R) a, (Vector3 P, Quaternion H, Quaternion L, Quaternion R) b)
        {
            var s = "";
            if (!a.P.Equals(b.P)) s += $" hipsP {(b.P - a.P).magnitude * 100f:0.000} cm";
            if (!a.H.Equals(b.H)) s += $" hipsR {Quaternion.Angle(a.H, b.H):0.000} deg";
            if (!a.L.Equals(b.L)) s += $" thighL {Quaternion.Angle(a.L, b.L):0.000} deg";
            if (!a.R.Equals(b.R)) s += $" thighR {Quaternion.Angle(a.R, b.R):0.000} deg";
            return s.Length == 0 ? " none" : s;
        }
        private string T57Stages()
        {
            var f = Time.frameCount; var end = (_t56HipP, _t56HipR, _t56ThL, _t56ThR);
            var now = (_hips.localPosition, _hips.localRotation, _upL.localRotation, _upR.localRotation);
            var u = _t57UF == f ? _t57U : end; var m = _t57MF == f ? _t57M : u;
            var rd = GetComponentInParent<Ragdoll>(); var st = GetComponentInParent<SeatTurn>();
            return $" | TRACE57W stages: last end -> Update{(_t57UF == f ? "" : " (not run)")}:{T57Diff(end, u)}; Update -> animator move{(_t57MF == f ? "" : " (not run)")}:{T57Diff(u, m)}; "
                + $"animator move -> entry:{T57Diff(m, now)} | cull at Update {_t57CullU}, now {_a.cullingMode}; visible at Update {_t57VisU}, now {T56Vis()}; Animator enabled {_a.enabled}; "
                + $"last PlayNow f{_t57PlayNowF}; foot plant {(_plant != null ? _plant.enabled.ToString() : "none")}; ragdoll {(rd != null ? $"{rd.enabled} fallen {rd.Fallen}" : "none")}; seat turn {(st != null ? st.enabled.ToString() : "none")}; plays {_plays} Current {Current}";
        }
        private void T57Hips(string at)
        {
            if (_hips == null || Body == null || !name.StartsWith("townsfolk_")) return;
            var h = _hips.position.y - Body.position.y;
            if (!float.IsNaN(_t57H) && Mathf.Abs(h - _t57H) > 0.15f && _t57HN < 30)
            {
                _t57HN++;
                var rd = GetComponentInParent<Ragdoll>();
                Debug.Log($"TRACE57H: {name} f{Time.frameCount} at {at}: the hips over the body {_t57H:0.000} ({_t57HAt} f{_t57HF}) -> {h:0.000}; written {(at is "update" or "animator move" ? "(not read here)" : BonesWritten.ToString())} visible {T56Vis()} cull {(_a != null ? _a.cullingMode.ToString() : "-")} "
                    + $"enabled {(_a != null && _a.enabled)}; {_fullState} t {_fullT:0.000} plays {_plays} Current {Current} fullW {_fullW:0.00}; body y {Body.position.y:0.0000} ground {GroundAt(Body.position, float.NaN):0.0000}; "
                    + $"last PlayNow f{_t57PlayNowF}; ragdoll {(rd != null ? $"{rd.enabled} fallen {rd.Fallen}" : "none")}; skips so far {_t56Skips}" + Drawn.T59Info(_a));   // TEMP r59 (N4 c: T59Info)
            }
            _t57H = h; _t57HAt = at; _t57HF = Time.frameCount;
        }
        // TEMP r58 (L2): a planted foot over 10 cm/s (the ankle after the solve, as CombatMotionPlayTests reads it): the branch that placed its pin,
        // the pin's moves (the ball pivot, the creep, the carry), the foot's yaw rate, the ball's speed against the ankle's; and on every creep
        // frame, the sources of the pin's divergence from the clip's ankle (TRACE58F lines, TRACE58P totals every 600 frames)
        private static readonly SortedDictionary<string, (int N, int Fast)> T58Br = new();
        private static int T58FN, T58PLogged = -1, T58CreepN, T58ClampN;
        private static readonly List<float> T58Drift = new();
        private static readonly List<float>[] T58Sv = { new(), new(), new(), new(), new() };
        private static readonly int[] T58Dom = new int[5], T58CumDom = new int[6];
        private static readonly string[] T58Names = { "body move", "body turn", "animator foot", "actor's turn", "after it" };
        private void T58Src(ref Foot f, Vector3 a)
        {
            if (Body == null) return;
            var r = Body.position; var q = Body.rotation; var an = _t55Left ? _t55FlA : _t55FrA; var tn = _t55Left ? _t55FlT : _t55FrT; var l = Quaternion.Inverse(q) * (a - r);
            if (f.T58HaveSrc)
            {
                f.T58S0 = Flat(r - f.T58R); f.T58S1 = Flat(q * f.T58L - f.T58Q * f.T58L); f.T58S2 = Flat(q * (an - f.T58A));
                f.T58S3 = Flat(q * ((tn - an) - (f.T58T - f.T58A))); f.T58S4 = Flat(q * ((l - tn) - (f.T58L - f.T58T)));
            }
            else f.T58S0 = f.T58S1 = f.T58S2 = f.T58S3 = f.T58S4 = Vector3.zero;
            f.T58R = r; f.T58Q = q; f.T58A = an; f.T58T = tn; f.T58L = l; f.T58HaveSrc = true;
        }
        private static void T58Clamp(Foot f, Vector3 drift, float dt, bool clamp)
        {
            T58CreepN++;
            if (!clamp) return;
            T58ClampN++;
            if (T58Drift.Count >= 100000) return;
            T58Drift.Add(drift.magnitude);
            var s = new[] { f.T58S0, f.T58S1, f.T58S2, f.T58S3, f.T58S4 }; var best = 0;
            for (var k = 0; k < 5; k++) { T58Sv[k].Add(s[k].magnitude / dt); if (s[k].sqrMagnitude > s[best].sqrMagnitude) best = k; }
            T58Dom[best]++;
            // (since the pin's mark: which source carries the drift along its own direction; the pin's own moves the sixth)
            var dir = drift.normalized; var c = new[] { f.T58C0, f.T58C1, f.T58C2, f.T58C3, f.T58C4, -f.T58CPin }; var cb = 0;
            for (var k = 1; k < 6; k++) if (Vector3.Dot(c[k], dir) > Vector3.Dot(c[cb], dir)) cb = k;
            T58CumDom[cb]++;
        }
        private void T58Feet(ref Foot f, Transform foot, Vector3 ball, string side, float dt, bool left)
        {
            var ank = Flat(foot.position); var bw = Flat(foot.TransformPoint(ball)); var yaw = Mathf.Atan2(bw.x - ank.x, bw.z - ank.z) * Mathf.Rad2Deg;
            var planted = f.Pinned && !f.Stepping;
            if (planted && f.T58HaveAnk && dt > 0f)
            {
                var v = (ank - f.T58AnkWas).magnitude / dt;
                var key = $"{f.T58Br}{(left == _loadedL ? " [loaded]" : "")}";
                T58Br.TryGetValue(key, out var n); T58Br[key] = (n.N + 1, n.Fast + (v > 0.10f ? 1 : 0));
                T59Pick(ref f, side, left, dt, v, Mathf.DeltaAngle(f.T58YawWas, yaw) / dt);   // TEMP r59 (N2)
                if (v > 0.10f && T58FN < 600)
                {
                    T58FN++;
                    Debug.Log($"TRACE58F: {name} f{Time.frameCount} {side} {CombatMotion.State(Current)?.Gate} w {Smooth(_fullW):0.000} {key}: ankle {v * 100f:0.0} cm/s, ball {(bw - f.T58BallWas).magnitude / dt * 100f:0.0} cm/s, yaw rate {Mathf.DeltaAngle(f.T58YawWas, yaw) / dt:0.0} deg/s; "
                        + $"the pin's moves: pivot {f.T58Piv.magnitude / dt * 100f:0.0} creep {f.T58Crp.magnitude / dt * 100f:0.0} carry {f.T58Car.magnitude / dt * 100f:0.0} cm/s, W {f.W:0.00}, off its target {(ank - f.T58Want).magnitude * 100f:0.00} cm; "
                        + $"the clip ankle's sources (cm/s): body move {f.T58S0.magnitude / dt * 100f:0.0}, body turn {f.T58S1.magnitude / dt * 100f:0.0}, animator foot {f.T58S2.magnitude / dt * 100f:0.0}, actor's turn {f.T58S3.magnitude / dt * 100f:0.0}, after it {f.T58S4.magnitude / dt * 100f:0.0}");
                }
            }
            f.T58AnkWas = ank; f.T58BallWas = bw; f.T58YawWas = yaw; f.T58HaveAnk = true;
            var fr = Time.frameCount;
            if (fr - T58PLogged >= 600 && T58Br.Count > 0)
            {
                T58PLogged = fr;
                float Q(List<float> l, float p) { if (l.Count == 0) return 0f; var s = new List<float>(l); s.Sort(); return s[Mathf.Min(s.Count - 1, (int)(p * s.Count))]; }
                var sv = string.Join(", ", System.Linq.Enumerable.Range(0, 5).Select(k => $"{T58Names[k]} p50 {Q(T58Sv[k], 0.5f) * 100f:0.00} p98 {Q(T58Sv[k], 0.98f) * 100f:0.00} largest {T58Dom[k]}"));
                var cd = string.Join(", ", System.Linq.Enumerable.Range(0, 6).Select(k => $"{(k < 5 ? T58Names[k] : "the pin's own moves")} {T58CumDom[k]}"));
                Debug.Log($"TRACE58P: f{fr} planted foot-frames by branch (n/over 10 cm/s): {string.Join("; ", T58Br.Select(kv => $"{kv.Key} {kv.Value.N}/{kv.Value.Fast}"))} | creep frames {T58CreepN}, at its clamp {T58ClampN}; "
                    + $"the drift at the clamp p50 {Q(T58Drift, 0.5f) * 100f:0.00} p98 {Q(T58Drift, 0.98f) * 100f:0.00} cm; this frame's sources (cm/s): {sv} | since the mark, the largest along the drift: {cd}");
            }
        }

        // TEMP r59 (N2): each planted foot's pivot (over 5 cm/s) and creep-at-its-clamp frame: the full layer's clip and its time, its record,
        // the foot's numbers after the solve, the clip ankle's body-frame sources, the actor's turn's rates (CombatMotionPlayTests' TRACE59N
        // reads them against the source take on its own model)
        public sealed class T59Frame { public string Who, Side, Kind, State; public AnimationClip Clip; public float T, Tn, Dt, W, Pin, Ank, Yaw, AnimFoot, ActorTurn, Body, RateH, RateThigh; public bool? Down; public bool Loaded, Fade; public int F; }
        public static readonly List<T59Frame> T59N = new();
        private Quaternion _t59H = Quaternion.identity, _t59L = Quaternion.identity, _t59R = Quaternion.identity; private int _t59TurnF = -1; private float _t59RateH, _t59RateL, _t59RateR;
        private void T59Pick(ref Foot f, string side, bool left, float dt, float ank, float yawRate)
        {
            var pv = f.T58Piv.magnitude / dt; var creep = f.T58Br == "creep (at its clamp)";
            if (T59N.Count >= 20000 || _a == null || _full < 0 || (pv <= 0.05f && !creep)) return;
            AnimationClip clip = null; var cw = 0f;
            foreach (var c in _a.GetCurrentAnimatorClipInfo(_full)) if (c.weight > cw) { cw = c.weight; clip = c.clip; }
            var now = _t59TurnF == Time.frameCount;
            T59N.Add(new T59Frame { Who = name, Side = side, Kind = creep ? "creep" : "pivot", State = _fullState, Clip = clip, Tn = _fullT, T = clip != null ? _fullT * clip.length : float.NaN, Dt = dt,
                W = Smooth(_fullW), Pin = creep ? f.T58Crp.magnitude / dt : pv, Ank = ank, Yaw = yawRate, AnimFoot = f.T58S2.magnitude / dt, ActorTurn = f.T58S3.magnitude / dt,
                Body = (f.T58S0 + f.T58S1).magnitude / dt, RateH = now ? _t59RateH : float.NaN, RateThigh = now ? (left ? _t59RateL : _t59RateR) : float.NaN,
                Down = RecordDown(left), Loaded = left == _loadedL, Fade = _a.IsInTransition(_full), F = Time.frameCount });
        }

        // TEMP r57 (K1): the pinned still foot-frames, the creep (frames it moved a pin, the loaded foot's of them, its speeds), the steps by kind
        private int _t57PinnedN, _t57CreepN, _t57CreepLoaded; private readonly List<float> _t57CreepV = new();
        private readonly SortedDictionary<string, int> _t57Steps = new();
        private void T57Creep(float v, bool loaded) { if (v <= 1e-5f) return; _t57CreepN++; if (loaded) _t57CreepLoaded++; if (_t57CreepV.Count < 50000) _t57CreepV.Add(v); }
        private void T57Step(string kind) { _t57Steps.TryGetValue(kind, out var n); _t57Steps[kind] = n + 1; }
        private long _t56Ticks; private bool _t56First;
        private int T56Vis() { var n = 0; foreach (var r in GetComponentsInChildren<Renderer>()) if (r.isVisible) n++; return n; }
        private void T56Entry()
        {
            if (_a == null || _hips == null || _upL == null || _upR == null) return;
            if (!_a.isActiveAndEnabled) { _t58Off++; _t56EndF = -2; return; }   // TEMP r58 (L3): not ours (a ragdoll's bones): counted apart
            if (_a.cullingMode == AnimatorCullingMode.AlwaysAnimate) return;
            var sig = BonesWritten;
            if (_t56EndF != Time.frameCount - 1) { _t56Unknown++; _t56Run = sig ? 0 : _t56Run + 1; return; }
            var changed = !_hips.localPosition.Equals(_t56HipP) || !_hips.localRotation.Equals(_t56HipR) || !_upL.localRotation.Equals(_t56ThL) || !_upR.localRotation.Equals(_t56ThR);
            if (changed == sig) _t56Agree++;
            else { _t56Disagree++; if (_t56Disagree <= 20) Debug.Log($"TRACE56W: {name} f{Time.frameCount} DISAGREE: the signal {(sig ? "written" : "not written")}, the bones {(changed ? "changed" : "unchanged")} since the last frame's end; {_fullState} t {_fullT:0.000} cull {_a.cullingMode} visible renderers {T56Vis()}" + T57Stages()); }   // TEMP r57 (K3: T57Stages)
            _t56First = sig && _t56Run > 0;
            if (_t56First) Debug.Log($"TRACE56W: {name} f{Time.frameCount} written again after {_t56Run} culled frames: the Animator's hips over the body {_hips.position.y - (Body != null ? Body.position.y : 0f):0.0000} m ({_fullState} t {_fullT:0.000})");
            _t56Run = sig ? 0 : _t56Run + 1;
        }
        private void T56End(bool ran)
        {
            if (_a == null || _hips == null || _upL == null || _upR == null || _a.cullingMode == AnimatorCullingMode.AlwaysAnimate) return;
            _t56HipP = _hips.localPosition; _t56HipR = _hips.localRotation; _t56ThL = _upL.localRotation; _t56ThR = _upR.localRotation; _t56EndF = Time.frameCount;
            if (ran) _t56Written++; else _t56Skips++;
            if (ran && _t56First)
            {
                _t56First = false;
                Debug.Log($"TRACE56W: {name} f{Time.frameCount} the first frame written again, after the passes: hips over the body {_hips.position.y - (Body != null ? Body.position.y : 0f):0.0000} m, "
                    + $"soles over the ground L {SoleOver.x * 100f:0.00} R {SoleOver.y * 100f:0.00} cm, the sink {_sink * 100f:0.00} cm, the turn {TurnAngle:0.00} deg, pinned L {_fl.Pinned} R {_fr.Pinned}"
                    + $" | TRACE57F w {Smooth(_fullW):0.000} fullW {_fullW:0.000} want {_t57Want * 100f:0.00} lo {_t57Lo * 100f:0.00} hi {_t57Hi * 100f:0.00} cm lift {_t57LiftL}/{_t57LiftR} paused {_pausedPlant}");   // TEMP r57 (K3)
            }
        }

        // TEMP r55 (G5): a townsperson's cover_down, each frame
        private void T55Cower()
        {
            if (_fullState != "cover_down" || Body == null || _hips == null || _footL == null || _footR == null || !name.StartsWith("townsfolk_")) return;
            var ag = Body.GetComponent<NavMeshAgent>(); var tp = Body.GetComponent<SecondFace.Game.Play.Townsperson>();
            var vis = false; foreach (var r in Body.GetComponentsInChildren<SkinnedMeshRenderer>()) if (r.isVisible) { vis = true; break; }
            var g = GroundAt(Body.position, float.NaN);
            Debug.Log($"TRACE55C: {name} f{Time.frameCount} play {_plays} t {_fullT:0.000} dt {Time.deltaTime * 1000f:0.0} ms | body y {Body.position.y:0.0000} animator y {_a.transform.position.y:0.0000} ground {g:0.0000} | "
                + $"hips y: animator {_t55HipA:0.0000} after the turn {_t55HipT:0.0000} now {_hips.position.y:0.0000} (over the body {_hips.position.y - Body.position.y:0.000}) | feet y L {_footL.position.y:0.0000} R {_footR.position.y:0.0000} | "
                + $"dPos.y {_a.deltaPosition.y * 1000f:0.00} mm rootMotion {_a.applyRootMotion} cull {_a.cullingMode} update {_a.updateMode} visible {vis} full w {_fullW:0.00} | "
                + $"agent {(ag == null ? "none" : $"{(ag.enabled ? "on" : "off")} updPos {ag.updatePosition} next y {ag.nextPosition.y:0.0000} base {ag.baseOffset:0.000}")} held {(tp != null && tp.Held)}");
        }
        public float T53LateY { get; private set; }
        // TEMP r54 (T52a2 feet): the legs now, a foot's Place numbers, a step's trigger, the stages' tail of T53Feet
        private string T54Legs() => $"knee L {Vector3.Angle(_loL.position - _upL.position, _footL.position - _loL.position):0.0} R {Vector3.Angle(_loR.position - _upR.position, _footR.position - _loR.position):0.0} footL {_footL.position:F4} footR {_footR.position:F4}";
        private string T54Trig(string why, float speed, float far, float against, Vector3 drift, float e, float down) => $"f{Time.frameCount} {_fullState} t {_fullT:0.000} {why}: speed {speed:0.000} m/s, far {far * 100f:0.00} cm against {against * 100f:0.00} cm, drift {drift:F4}, e {e * 100f:0.00} cm, down {down:0.00}";
        private static string T54Foot(Foot f) => $"pinned {f.Pinned} stepping {f.Stepping} T {f.T:0.00} lift {f.Lift * 100f:0.00} cm speed {f.T54Speed:0.000} far {(f.T54Far < 0f ? "-" : (f.T54Far * 100f).ToString("0.00"))} cm down {f.T54Down:0.00}; last step [{f.T54Trig ?? "none"}]";
        private string T54Tail(string inn, string sk, Vector3 wantL, Vector3 wantR)
        {
            if (inn == null) return "";
            float Len(Transform u, Transform l, Transform f) => (l.position - u.position).magnitude + (f.position - l.position).magnitude;
            return $" | T54 {inn} | {sk} | place: L {T54Foot(_fl)}; R {T54Foot(_fr)} | after the solve: {T54Legs()} hips {_hips.position:F4}; reach L {(wantL - _upL.position).magnitude:0.0000} of {Len(_upL, _loL, _footL):0.0000} m, short {(wantL - _footL.position).magnitude * 100f:0.00} cm; "
                + $"R {(wantR - _upR.position).magnitude:0.0000} of {Len(_upR, _loR, _footR):0.0000} m, short {(wantR - _footR.position).magnitude * 100f:0.00} cm";
        }
        // TEMP r54 (T52a2 iii): cover_down's hips over the root over its clip's time (the full layer's pose at the fight's feet's entry), one line a play
        private readonly List<(float T, float H)> _t54C = new(); private int _t54CPlay = -1;
        private void T54Crouch()
        {
            var inC = _fullState == "cover_down" && _hips != null && Body != null;
            if (inC && _t54CPlay != _plays) { T54CrouchFlush(); _t54CPlay = _plays; }
            if (inC) _t54C.Add((_fullT, _hips.position.y - Body.position.y));
            else if (_t54C.Count > 0) T54CrouchFlush();
        }
        private void T54CrouchFlush()
        {
            if (_t54C.Count == 0) return;
            var min = float.MaxValue; var minT = 0f; foreach (var (t, h) in _t54C) if (h < min) { min = h; minT = t; }
            float From(float tol) { for (var i = 0; i < _t54C.Count; i++) { var ok = true; for (var j = i; j < _t54C.Count && ok; j++) ok = _t54C[j].H <= min + tol; if (ok) return _t54C[i].T; } return float.NaN; }
            var grid = "";
            for (var q = 0; q <= 20; q++) { var tq = q / 20f; var best = _t54C[0]; foreach (var x in _t54C) if (Mathf.Abs(x.T - tq) < Mathf.Abs(best.T - tq)) best = x; grid += $"{tq:0.00}:{best.H:0.000} "; }
            var s = CombatMotion.State("cover_down");
            Debug.Log($"TRACE54C: {name} cover_down ({s?.ClipFor(Female)}, {(Set != null ? Set.Length("cover_down", Female) : 0f):0.000} s) {_t54C.Count} frames, t {_t54C[0].T:0.000}->{_t54C[^1].T:0.000}: hips over the root [{grid.Trim()}]; "
                + $"lowest {min:0.000} at t {minT:0.000}; within 1 cm of it from t {From(0.01f):0.000}, 2 cm from t {From(0.02f):0.000}, 5 cm from t {From(0.05f):0.000}; the cut {(s != null ? s.Cut : 0f):0.00}; start {_t54C[0].H:0.000} end {_t54C[^1].H:0.000}");
            _t54C.Clear();
        }
        public Vector2 Planted { get; private set; }

        private static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

        /// <summary>Where a foot goes (its ankle): down on its ground where the clip has it down (<paramref name="e"/>: its lowest
        /// sole point over its ground now), held, stepped or following as <see cref="Feet"/> says.</summary>
        private Vector3 Place(ref Foot f, ref Foot o, Vector3 a, float e, float dt, bool pin, float k, bool lifted, bool loaded, bool wait, Vector3 ballOff)
        {
            // (a foot the clip's own record lifts is left as the clip has it, wherever its sole stands)
            var down = lifted ? 0f : Mathf.Clamp01((0.04f - e) / 0.02f);
            f.T54Down = down; f.T54Far = -1f;   // TEMP r54
            var want = new Vector3(a.x, a.y - e * down, a.z);
            var speed = f.HaveWas ? Flat(a - f.Was).magnitude / dt : 0f;
            f.Was = a; f.HaveWas = true;
            f.T54Speed = speed;   // TEMP r54
            var was = f.Pinned;
            T58Src(ref f, a); var t58Pin0 = f.Pin; f.T58Br = "none"; f.T58Piv = f.T58Crp = f.T58Car = Vector3.zero;   // TEMP r58 (L2)
            if (!pin || (down < 0.5f && !f.Stepping && !f.Carry)) { f.Pinned = false; f.Stepping = false; f.Carry = false; f.Hurry = false; }
            // (N1 b, ruled 2026-12-04) a pin is set where the foot is as it plants (drawn: the clip's foot, less what is left of a release's ease;
            // the clip's own on the first frame drawn after a cull) and held there at once (its weight below)
            else if (!f.Pinned) { f.Pinned = true; f.Pin = _drawnAgain ? Flat(a) : Flat(Vector3.Lerp(a, f.Pin, f.W)); T55Pin(ref f, a); f.T58Br = "new pin"; }   // TEMP r55 (the pin's mark), r58 (L2)
            // (K1 a) the loaded foot pivots on its ball: as the clip turns the foot, its ankle's pin turns about the ball, which stays
            if (was && f.Pinned && !f.Stepping && !f.Carry && loaded && f.HaveBall) { f.Pin += f.BallOff - ballOff; f.T58Piv = f.BallOff - ballOff; }   // TEMP r58 (L2: T58Piv)
            f.BallOff = ballOff; f.HaveBall = true;
            // (a body set down somewhere else, an undo or a fall's rise: its feet come down where it is now)
            if (f.Pinned && Flat(a - f.Pin).sqrMagnitude > 0.25f) { f.Pin = Flat(a); f.Stepping = false; f.Carry = false; f.Hurry = false; T55Pin(ref f, a); f.T58Br = "re-pin"; }   // TEMP r55 (the pin's mark), r58 (L2)
            if (f.Pinned && !f.Stepping && !f.Carry)
            {
                var drift = Flat(a) - f.Pin;
                var far = drift.magnitude;
                f.T54Far = far;   // TEMP r54
                _t57PinnedN++;   // TEMP r57 (K1 a)
                var reach = StepReach * k;
                // (K1 b (1)) never both feet off the ground: a foot past its reach while the other steps hurries that step down, and steps
                // once it has landed
                if (far > reach && o.Stepping) { if (!o.Hurry) T57Step("hurried"); o.Hurry = true; f.T58Br = "held (the other hurried)"; }   // TEMP r57 (K1: T57Step), r58 (L2)
                else if (speed > 0.1f)
                {
                    // the clip slides it (a crossfade between stances): it stays, and steps once the new place is far enough
                    f.T58Br = "held (the clip slides it)";   // TEMP r58 (L2)
                    if (far > reach && !wait) { Step(ref f); f.T54Trig = T54Trig("slide", speed, far, reach, drift, e, down) + T55Drift(f, a); T57Step("slide"); }   // TEMP r54, r57 (the trigger)
                }
                // (K1 a) a replant (the clip still) is the unloaded foot's; the loaded foot steps only past its reach, once the unloaded one
                // has landed (the weight goes over first); short of that it pivots on its ball and creeps
                else if (!loaded && far > Replant * k && !o.Stepping) { Step(ref f); f.T54Trig = T54Trig("replant", speed, far, Replant * k, drift, e, down) + T55Drift(f, a); T57Step("replant"); }   // TEMP r54, r57 (the trigger)
                else if (loaded && far > reach && !o.Stepping && !wait) { Step(ref f); f.T54Trig = T54Trig("loaded", speed, far, reach, drift, e, down) + T55Drift(f, a); T57Step("loaded"); }   // TEMP r54, r57 (the trigger)
                // the clip's own planted foot creeping or swaying: followed, never faster than a planted foot is allowed (F4)
                else { var c = Vector3.ClampMagnitude(drift, 0.02f * dt); f.Pin += c; T57Creep(c.magnitude / dt, loaded); f.T58Crp = c; f.T58Br = far > 0.02f * dt ? "creep (at its clamp)" : "creep"; T58Clamp(f, drift, dt, far > 0.02f * dt); }   // TEMP r57 (K1 a: T57Creep), r58 (L2)
            }
            f.Lift = 0f;
            if (f.Carry)
            {
                // (K1 b (2), N1 a) carried over the crossfade to the incoming state's own plant, lifted from the crossfade's start
                var u = Mathf.InverseLerp(f.CarryT0, f.CarryT1, Time.time); var s = u * u * (3f - 2f * u);
                f.Pin = Vector3.Lerp(f.From, f.CarryTo, s);
                f.Lift = StepLift * k * Mathf.Sin(Mathf.PI * u);
                f.T58Br = "carried, lifted"; f.T58Car = f.Pin - t58Pin0;   // TEMP r58 (L2)
                if (u >= 1f) { f.Carry = false; f.Stepping = false; f.Pin = f.CarryTo; T55Pin(ref f, a); }   // TEMP r55 (the pin's mark)
            }
            else if (f.Stepping)
            {
                // (K1 b (1)) a hurried step finishes its arc over HurryShare of the step's time
                f.T += dt * Rate / (StepTime * (f.Hurry ? HurryShare : 1f));
                var t = Mathf.Clamp01(f.T);
                // lifted first, across while up (as the standing foot plant steps: FootPlant.StepTravel), down where it goes
                var u = Mathf.Clamp01((t - 0.15f) / 0.7f); u = u * u * (3f - 2f * u);
                f.Pin = Vector3.Lerp(f.From, Flat(a), u);
                f.Lift = StepLift * k * Mathf.Sin(Mathf.PI * t);
                if (f.T >= 1f) { f.Stepping = false; f.Hurry = false; f.Pin = Flat(a); T55Pin(ref f, a); }   // TEMP r55 (the pin's mark)
            }
            // (N1 b, ruled 2026-12-04) a pinned foot's weight is whole at once: easing it in moved the foot on the ground with the clip's (13
            // planted frames over 10 cm/s in T58); a released foot (lifted, or a stance that does not pin) eases off over 0.1 s, at its target
            // on the first frame drawn after a cull (K3)
            f.W = f.Pinned ? 1f : _drawnAgain ? 0f : Mathf.MoveTowards(f.W, 0f, dt / 0.1f);
            if (f.W > 0f) { want.x = Mathf.Lerp(want.x, f.Pin.x, f.W); want.z = Mathf.Lerp(want.z, f.Pin.z, f.W); }
            want.y += f.Lift;
            if (f.T58Br == "none" && f.Pinned && !f.Stepping && f.T58Piv != Vector3.zero) f.T58Br = "pivot only";   // TEMP r58 (L2)
            if (f.Pinned && !f.Stepping && was && f.T58Br != "new pin" && f.T58Br != "re-pin") { f.T58C0 += f.T58S0; f.T58C1 += f.T58S1; f.T58C2 += f.T58S2; f.T58C3 += f.T58S3; f.T58C4 += f.T58S4; f.T58CPin += f.Pin - t58Pin0; }   // TEMP r58 (L2)
            f.T58Want = Flat(want);   // TEMP r58 (L2)
            return want;
        }

        private static void Step(ref Foot f) { f.Stepping = true; f.From = f.Pin; f.T = 0f; f.Hurry = false; }

        /// <summary>(K1 a) A foot's ball from its ankle, flat, as the clip has the foot now.</summary>
        private static Vector3 BallOff(Transform foot, Vector3 ball) => Flat(foot.TransformPoint(ball) - foot.position);

        /// <summary>(K1 b (2), ruled 2026-12-04) At the start of the full layer's crossfade into a state that pins, each pinned foot is
        /// carried over the crossfade to where the incoming clip has it when the crossfade ends (its own plant, baked beside its turn on
        /// this skeleton: <see cref="CombatSet.PlantOf"/>, at the incoming state's normalized time then). (N1 a, ruled 2026-12-04) A foot
        /// whose plant there is past the pin's hold (<see cref="Replant"/>) is lifted from the crossfade's start and set down there; within
        /// it the foot stays pinned (a carry slid on the ground was a planted foot sliding: 16% of T58's fast planted frames). One foot is
        /// lifted at a time (the farther: the other steps after it has landed, K1 b (1)). A state with no baked plant, or a foot mid-step,
        /// is left to the steps.</summary>
        private void Carries(float k)
        {
            if (_full < 0 || !_a.IsInTransition(_full)) { _carriedFor = 0; return; }
            var next = _a.GetNextAnimatorStateInfo(_full);
            if (next.fullPathHash == _carriedFor) return;
            _carriedFor = next.fullPathHash;
            if (!Names.TryGetValue(next.shortNameHash, out var name)) return;
            var s = CombatMotion.State(name);
            if (s == null || !Pins(s.Gate) || Set == null || _skel == null) return;
            var tr = _a.GetAnimatorTransitionInfo(_full);
            var left = (1f - tr.normalizedTime) * (tr.durationUnit == DurationUnit.Fixed ? tr.duration : tr.duration * _a.GetCurrentAnimatorStateInfo(_full).length);
            var tEnd = next.normalizedTime + left / Mathf.Max(1e-3f, next.length);
            tEnd = next.loop ? tEnd - Mathf.Floor(tEnd) : Mathf.Clamp01(tEnd);
            if (!Set.PlantOf(s.ClipFor(Female), _skel, tEnd, out var pl, out var pr)) { T57Step("no plant"); return; }   // TEMP r57 (K1)
            var root = _a.transform;
            var toL = Flat(root.TransformPoint(pl)); var toR = Flat(root.TransformPoint(pr));
            var dL = _fl.Pinned ? Flat(toL - _fl.Pin).magnitude : 0f; var dR = _fr.Pinned ? Flat(toR - _fr.Pin).magnitude : 0f;
            var hold = Replant * k;
            // (both feet on the ground: never both off it, K1 b (1))
            var ground = _fl.Pinned && !_fl.Stepping && _fr.Pinned && !_fr.Stepping;
            var liftL = ground && dL > hold && dL >= dR; var liftR = ground && dR > hold && !liftL;
            if (liftL) Carry(ref _fl, toL, Time.time + left);
            if (liftR) Carry(ref _fr, toR, Time.time + left);
        }

        private void Carry(ref Foot f, Vector3 to, float t1)
        {
            f.Carry = true; f.Stepping = true; f.Hurry = false; f.From = f.Pin; f.CarryTo = to; f.CarryT0 = Time.time; f.CarryT1 = t1;
            T57Step("carried, lifted");   // TEMP r57 (K1)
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
            // a long gun's recoil (author.py's model: the kick k pitches the chest back k°, the head forward 0.6 k°, the stock's
            // shoulder back 1.2 k°, settling as exp(-t / 0.1 s))
            if (_recoil > 0.01f)
            {
                var r = RightAx;
                if (_chest != null) _chest.rotation = Quaternion.AngleAxis(-_recoil, r) * _chest.rotation;
                if (_head != null) _head.rotation = Quaternion.AngleAxis(0.6f * _recoil, r) * _head.rotation;
                if (_shoulderR != null) _shoulderR.rotation = Quaternion.AngleAxis(1.2f * _recoil, Vector3.up) * _shoulderR.rotation;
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

        private void Hands(float dt)
        {
            var full = CombatMotion.State(Current);
            var carry = CombatMotion.State(Carrying);
            float Want(HandsIk mode) =>
                Mathf.Max(full != null && full.Hands == mode ? Smooth(_fullW) : 0f, carry != null && carry.Hands == mode ? Smooth(_armsW) : 0f);
            var weapon = InHand && _weapon != null && _w != null;
            var step = _drawnAgain ? 1f : dt / 0.15f;   // (K3) drawn again: each weight at its target
            // a long gun's or a two-handed club's ready hold, made for this body (CombatMotion.ReadyHold): both hands on it
            // (a state that holds is a two-handed weapon's hold: with any other weapon its hands are the clip's)
            var holds = weapon && _w.HasOff && CombatMotion.Hold(Held.Arms, false) != null;
            _holdW = Mathf.MoveTowards(_holdW, holds ? Want(HandsIk.Hold) : 0f, step);
            _offW = Mathf.MoveTowards(_offW, weapon && (_w.HasOff || Held.Arms == Arms.Pistol) ? Mathf.Max(Want(HandsIk.OffHand), holds ? Want(HandsIk.Hold) : 0f) : 0f, step);
            _pistolW = Mathf.MoveTowards(_pistolW, weapon && _haveAim ? Want(HandsIk.PistolAim) : 0f, step);
            _arcW = Mathf.MoveTowards(_arcW, weapon && Current == "melee_slash" ? Smooth(_fullW) : 0f, step);
            _fixW = Mathf.MoveTowards(_fixW, weapon && _haveAim && Held.Arms == Arms.Rifle && full != null && full.Gate == "aim" ? Smooth(_fullW) : 0f, step);
            var fists = full != null && (full.Gate == "guard" || full.Gate == "strike") && !weapon ? Smooth(_fullW) : 0f;
            _fistW = Mathf.MoveTowards(_fistW, fists, step);
            if (_holdW > 0f) ReadyHold(_holdW, full != null && full.Gate == "crouch");
            if (_pistolW > 0f) PistolAim(_pistolW);
            if (_arcW > 0f) Arc(_arcW, full);
            if (_fixW > 0f) AimFix(_fixW);
            if (_offW > 0f && _pistolW < 0.99f) OffHand(_offW * (1f - _pistolW), _holdW);
            // the fingers round what they hold
            var grip = Mathf.Max(Smooth(_fullW), Smooth(_armsW));
            if (weapon) _right.Close(CombatMotion.MainGrip(Held.Model), grip);
            else if (_thrown != null) _right.Close(CombatMotion.HammerGrip, 1f);
            if (_offW > 0f || _pistolW > 0f) _left.Close(CombatMotion.OffGrip(Held.Model), Mathf.Max(_offW, _pistolW));
            if (_fistW > 0f) { _right.Close(CombatMotion.Fist, _fistW); _left.Close(CombatMotion.Fist, _fistW); }
            // what the tests and the gate read: the main grip on the palm, the off hand on its grip
            if (weapon)
            {
                MainError = (_weapon.transform.position - _right.CentreNow).magnitude;
                if (_offW > 0.98f || _pistolW > 0.98f) OffError = (OffPoint() - _left.CentreNow).magnitude;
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

        private void OffHand(float w, float hold = 0f)
        {
            // (the weight eases out after the weapon is put away: nothing left to hold)
            if (_weapon == null || _w == null || _left == null) return;
            var t = _weapon.transform;
            var palm = Hand.PalmOn(t.rotation, CombatMotion.OffGrip(Held.Model));
            // in the ready hold the elbow bends down and out (the stopgap's own arm is straight: its bend says nothing)
            Vector3? pole = null;
            if (hold > 0.5f && _left.Ready) pole = _left.Upper.position + Vector3.down * 0.3f - RightAx * 0.12f;
            _left.Reach_(OffPoint(), palm, w, pole);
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
            var h = CombatMotion.Hold(Held.Arms, crouched || Crouched);
            if (h == null || _w == null || !_w.HasOff || !_right.Ready || !_left.Ready) return;
            var hold = h.Value;
            var sR = _right.Upper.position; var sL = _left.Upper.position;
            var across = sR - sL; across.y = 0f;
            if (across.sqrMagnitude < 1e-4f) across = RightAx;
            var fwd = Vector3.Cross(across.normalized, Vector3.up);
            var frame = Quaternion.LookRotation(fwd, Vector3.up);
            var inv = Quaternion.Inverse(frame);
            // (the off hand's wrist, where its IK chain ends, from its palm on grip_off: the palm in the off grip's frame)
            var offPalm = Quaternion.LookRotation(Hand.V(CombatMotion.OffGrip(Held.Model).Across), Hand.V(CombatMotion.OffGrip(Held.Model).Palm)) * _left.PalmFromWrist;
            var (local, line) = CombatMotion.PlaceHold(hold, T(inv * (sL - sR)), _right.Reach, _left.Arm, T(_w.GripOff), T(offPalm));
            var grip = sR + frame * Hand.V(local);
            var weapon = frame * Quaternion.Euler(0f, -(float)line.Across, 0f) * Quaternion.Euler((float)line.Pitch, 0f, 0f);
            HoldGrip = grip;
            _right.Reach_(grip, Hand.PalmOn(weapon, CombatMotion.MainGrip(Held.Model)), w, sR + Vector3.down * 0.3f + frame * Vector3.right * 0.15f - fwd * 0.1f);
        }

        /// <summary>Where the ready hold put the main grip this frame (tests read it).</summary>
        public Vector3 HoldGrip { get; private set; }

        /// <summary>The pistol's aim: both hands on the line from the eyes to the target at the arms' reach, the support hand
        /// wrapping the grip; the recoil flips the muzzle up and back.</summary>
        private void PistolAim(float w)
        {
            if (_head == null) return;
            var eye = _head.position + Vector3.up * 0.07f * (_hipHeight / 0.935f) + Front * 0.08f;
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
            _right.Reach_(grip, Hand.PalmOn(weapon, CombatMotion.MainGrip(Held.Model)), w, _right.Lower.position - up * 0.25f + right * 0.15f);
            var support = grip + weapon * Hand.V(CombatMotion.PistolSupportAt);
            _left.Reach_(support, Hand.PalmOn(weapon, CombatMotion.OffGrip(Held.Model)), w, _left.Lower.position - up * 0.25f - right * 0.15f);
        }

        /// <summary>A one-handed slash on a captured hook's body: the weapon hand drawn along an arc from high on the right,
        /// across the front at the blow's moment, down to the left; the blade leading with its edge.</summary>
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
            _right.Reach_(at, Hand.PalmOn(weapon, CombatMotion.MainGrip(Held.Model)), w * Smooth(ramp));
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
            if (_gaze != null) { _gaze.MaxNeckYaw = _gazeYaw0; _gaze.MaxRoll = _gazeRoll0; }
            // (the base layer back to its locomotion, Foot IK and all, if the fighter stops while the stance had it)
            if (_a != null && _a.isActiveAndEnabled && _stanceBase != 0 && _loco != 0)
            {
                var info = _a.GetCurrentAnimatorStateInfo(0);
                if (info.shortNameHash == _stanceBase) _a.Play(_loco, 0, info.normalizedTime - Mathf.Floor(info.normalizedTime));
            }
        }

        private void OnDestroy()
        {
            if (_t57PinnedN > 0) { var cv = _t57CreepV.OrderBy(x => x).ToList(); var p98 = cv.Count > 0 ? cv[Mathf.Min(cv.Count - 1, (int)(0.98f * cv.Count))] : 0f;   // TEMP r57 (K1)
                Debug.Log($"TRACE57K: {name} summary: pinned still foot-frames {_t57PinnedN}, the creep moved a pin on {_t57CreepN} ({_t57CreepLoaded} the loaded foot's), "
                    + $"its speed p98 {p98 * 100f:0.000} max {(cv.Count > 0 ? cv[^1] : 0f) * 100f:0.000} cm/s; steps: {string.Join(", ", _t57Steps.Select(kv => $"{kv.Key} {kv.Value}"))}"); }
            if (_t56Skips + _t56Written > 0) { var ms = _t56Ticks * 1000.0 / System.Diagnostics.Stopwatch.Frequency; var per = _t56Written > 0 ? ms / _t56Written : 0.0;   // TEMP r56 (H5)
                Debug.Log($"TRACE56W: {name} summary: {_t56Written} frames written, {_t56Skips} skipped; the signal agreed with the bones on {_t56Agree}, disagreed on {_t56Disagree}, unread {_t56Unknown}; animator off (not ours) {_t58Off}; "
                    + $"the passes {ms:0.0} ms over the written frames ({per:0.000} ms a frame): about {per * _t56Skips:0.0} ms saved over the skipped"); }   // TEMP r56 (H5)
            if (_weapon != null) Destroy(_weapon);
            if (_dropped != null) Destroy(_dropped);
            if (_thrown != null) Destroy(_thrown);
        }
    }
}
