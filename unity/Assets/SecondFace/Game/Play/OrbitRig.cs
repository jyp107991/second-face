using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using SecondFace.Game.World;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// The game camera (BUILD_PLAN §6.F.1, step 25): a Cinemachine 3 camera orbiting a look target that follows the
    /// leader (chest height, led by their velocity × <see cref="Lead"/> s) plus a pan of up to <see cref="PanLimit"/> m;
    /// yaw all round, pitch <see cref="MinPitch"/>–<see cref="MaxPitch"/>°, distance <see cref="MinDistance"/>–
    /// <see cref="MaxDistance"/> m, a 28° lens (orthographic feel, perspective for fog and scatter). Input moves goals;
    /// the camera eases to them over <see cref="Smoothing"/> s and a released orbit flings on, slowing over
    /// <see cref="FlingSeconds"/> s. Yaw is in the world's frame, not the leader's: turning to walk does not swing the view.
    /// </summary>
    // (the cameras last, after every people system and in a set order: the fight's camera tick at 40 (CombatCameraTick) sets the rig's
    // focus, the rig at 41 eases to it, the conversation's camera at 42; Cinemachine's brain moves the camera at 100. A correction,
    // 2026-11-28: all three ran at 0, in no set order with each other and with the people's own LateUpdates at 0)
    [DefaultExecutionOrder(41)]
    public sealed class OrbitRig : MonoBehaviour, WorldOrigin.IRebase
    {
        /// <summary>The floating origin's rebase (§19.1): the camera's caches move with the world, and the virtual camera is told its
        /// target jumped (no damping across the shift).</summary>
        public void OnRebase(Vector3 d)
        {
            _lastLeader += d;
            if (_focus is { } f) _focus = f + d;
            _focusAt += d;
            if (Virtual != null && Target != null) Virtual.OnTargetObjectWarped(Target, d);
        }

        public const float MinPitch = 35f, MaxPitch = 62f, MinDistance = 8f, MaxDistance = 26f, PanLimit = 30f;
        public const float YawPerPixel = 0.22f, PitchPerPixel = 0.12f, Smoothing = 0.08f, FlingSeconds = 0.5f, Lead = 0.4f;

        public Transform Leader;
        public float Yaw = 30f, Pitch = 50f, Distance = 20f;
        /// <summary>How far a drag turns the camera (the settings' turn speed) and whether it turns the other way.</summary>
        public float TurnSpeed = 1f;
        public bool InvertTurn;
        /// <summary>The limits in force (the constants' by default; the photo mode loosens them: <see cref="Limit"/>).</summary>
        public float PitchMin { get; private set; } = MinPitch;
        public float PitchMax { get; private set; } = MaxPitch;
        public float DistanceMin { get; private set; } = MinDistance;
        public float DistanceMax { get; private set; } = MaxDistance;
        public float PanMax { get; private set; } = PanLimit;
        /// <summary>How high over the leader's feet the camera looks (the chest; the head for a portrait).</summary>
        public float TargetHeight = 1.3f;

        public CinemachineCamera Virtual { get; private set; }
        public Transform Target { get; private set; }
        public Vector3 Pan { get; private set; }

        private CinemachineOrbitalFollow _orbit;
        private float _yawGoal, _pitchGoal, _distanceGoal;
        // the fight's framing (COMBAT.md A9): a point looked at in the leader's place, eased to and from, never cut to
        private Vector3? _focus;
        private Vector3 _focusAt, _focusVel;
        private float _focusWeight, _focusWeightVel, _focusGoal, _distanceEase = Smoothing;
        private float _yawFling, _pitchFling;   // degrees a second, from the last drag
        private bool _held;
        private Vector3 _lastLeader;

        /// <summary>Makes the rig on a camera (a brain on it, a virtual camera and a target beside).</summary>
        public static OrbitRig Create(Camera camera, Transform leader)
        {
            var go = new GameObject("Orbit rig");
            var rig = go.AddComponent<OrbitRig>();
            rig.Leader = leader;
            if (!camera.TryGetComponent<CinemachineBrain>(out var brain)) brain = camera.gameObject.AddComponent<CinemachineBrain>();
            brain.enabled = true;
            rig.Build();
            return rig;
        }

        private void Build()
        {
            Target = new GameObject("Look target").transform;
            Target.SetParent(transform, false);
            var vgo = new GameObject("Game camera");
            vgo.transform.SetParent(transform, false);
            Virtual = vgo.AddComponent<CinemachineCamera>();
            var lens = LensSettings.Default;
            lens.FieldOfView = 28f; lens.NearClipPlane = 0.3f; lens.FarClipPlane = 3000f;
            Virtual.Lens = lens;
            Virtual.Follow = Target;
            Virtual.LookAt = Target;
            _orbit = vgo.AddComponent<CinemachineOrbitalFollow>();
            _orbit.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
            var tracker = _orbit.TrackerSettings;
            tracker.BindingMode = BindingMode.WorldSpace;
            tracker.PositionDamping = Vector3.zero;
            _orbit.TrackerSettings = tracker;
            _orbit.HorizontalAxis.Range = new Vector2(-180f, 180f);
            _orbit.HorizontalAxis.Wrap = true;
            _orbit.VerticalAxis.Range = new Vector2(PitchMin, PitchMax);
            _orbit.RadialAxis.Range = new Vector2(1f, 1f);
            _orbit.RadialAxis.Value = 1f;
            var composer = vgo.AddComponent<CinemachineRotationComposer>();
            composer.Damping = Vector2.zero;
            _yawGoal = Yaw; _pitchGoal = Pitch; _distanceGoal = Distance;
            if (Leader != null) { _lastLeader = Leader.position; Snap(); }
        }

        /// <summary>One finger dragged this many pixels this frame (held: no fling until released).</summary>
        public void Orbit(float dx, float dy, float dt)
        {
            _held = true;
            dx *= TurnSpeed * (InvertTurn ? -1f : 1f);
            dy *= TurnSpeed;
            _yawGoal += dx * YawPerPixel;
            _pitchGoal = Mathf.Clamp(_pitchGoal - dy * PitchPerPixel, PitchMin, PitchMax);
            if (dt > 0) { _yawFling = dx * YawPerPixel / dt; _pitchFling = -dy * PitchPerPixel / dt; }
        }

        /// <summary>The drag ended: the orbit flings on from its last speed.</summary>
        public void Release() => _held = false;

        /// <summary>Two fingers spread by this ratio: closer by it (log scale, as the fingers feel it).</summary>
        public void Zoom(float ratio)
        {
            if (ratio <= 0) return;
            _distanceEase = Smoothing;
            _distanceGoal = Mathf.Clamp(_distanceGoal / ratio, DistanceMin, DistanceMax);
        }

        /// <summary>How long the camera takes to ease to a new focus (the fight's; divided by the combat speed).</summary>
        public float FocusSeconds = 0.45f;
        /// <summary>The point the camera looks at in the leader's place (null: the leader), and how far it has eased there.</summary>
        public Vector3? Focus => _focus;
        public float FocusWeight => _focusWeight;
        /// <summary>The distance the camera is easing to.</summary>
        public float DistanceGoal => _distanceGoal;

        /// <summary>Looks at a point instead of the leader (the one acting in a fight, the middle of a shot), eased there
        /// over <see cref="FocusSeconds"/> from wherever the view is now: never a cut. With a distance the camera eases out
        /// or in to it as slowly (within its limits; the pitch is the player's).</summary>
        public void FocusOn(Vector3 point, float? distance = null)
        {
            if (_focus == null && _focusWeight < 1e-3f) { _focusAt = point; _focusVel = Vector3.zero; }
            _focus = point;
            _focusGoal = 1f;
            if (distance is { } d) { _distanceEase = FocusSeconds; _distanceGoal = Mathf.Clamp(d, DistanceMin, DistanceMax); }
        }

        /// <summary>Eases a distance in as slowly as a focus (the fight puts the player's own back after framing a shot).</summary>
        public void EaseDistance(float distance)
        {
            _distanceEase = FocusSeconds;
            _distanceGoal = Mathf.Clamp(distance, DistanceMin, DistanceMax);
        }

        /// <summary>Back to the leader, eased.</summary>
        public void ClearFocus() => _focusGoal = 0f;

        /// <summary>The look target moved over the ground by this much (kept within <see cref="PanLimit"/> m).</summary>
        public void PanBy(Vector3 world)
        {
            world.y = 0;
            Pan = Vector3.ClampMagnitude(Pan + world, PanMax);
        }

        /// <summary>Turns the view to a heading (degrees clockwise from north), eased or at once.</summary>
        public void TurnTo(float yaw, bool now = false)
        {
            _yawGoal = yaw;
            _yawFling = 0;
            if (now) Snap();
        }

        /// <summary>Puts the camera at a view at once (a game's start, a loaded save's view).</summary>
        public void View(float yaw, float pitch, float distance)
        {
            _yawGoal = yaw;
            _pitchGoal = Mathf.Clamp(pitch, PitchMin, PitchMax);
            _distanceGoal = Mathf.Clamp(distance, DistanceMin, DistanceMax);
            Pan = Vector3.zero;
            Snap();
        }

        /// <summary>Follows someone else (a walker set down again) without the jump read as their speed.</summary>
        public void Follow(Transform leader)
        {
            Leader = leader;
            if (leader != null) _lastLeader = leader.position;
        }

        /// <summary>Turns the camera by degrees (a stick or keys held: no fling), as the settings' speed and direction say.</summary>
        public void Turn(float yaw, float pitch)
        {
            var k = TurnSpeed * (InvertTurn ? -1f : 1f);
            _yawGoal += yaw * k;
            _pitchGoal = Mathf.Clamp(_pitchGoal + pitch * TurnSpeed, PitchMin, PitchMax);
            _yawFling = _pitchFling = 0f;
        }

        /// <summary>The camera's limits: pitch, distance and how far the view may pan from the leader.</summary>
        public void Limit(float pitchMin, float pitchMax, float distanceMin, float distanceMax, float panMax)
        {
            PitchMin = pitchMin; PitchMax = pitchMax; DistanceMin = distanceMin; DistanceMax = distanceMax; PanMax = panMax;
            if (_orbit != null) _orbit.VerticalAxis.Range = new Vector2(PitchMin, PitchMax);
            _pitchGoal = Mathf.Clamp(_pitchGoal, PitchMin, PitchMax);
            _distanceGoal = Mathf.Clamp(_distanceGoal, DistanceMin, DistanceMax);
            Pan = Vector3.ClampMagnitude(Pan, PanMax);
        }

        /// <summary>The game's limits again.</summary>
        public void Unlimit() => Limit(MinPitch, MaxPitch, MinDistance, MaxDistance, PanLimit);

        /// <summary>The lens's vertical field of view (28° in play).</summary>
        public float FieldOfView
        {
            get => Virtual != null ? Virtual.Lens.FieldOfView : 28f;
            set
            {
                if (Virtual == null) return;
                var lens = Virtual.Lens;
                lens.FieldOfView = value;
                Virtual.Lens = lens;
            }
        }

        /// <summary>Back to the leader (a double tap on them).</summary>
        public void Recentre() => Pan = Vector3.zero;

        /// <summary>Puts the camera where its goals are at once (after a jump).</summary>
        public void Snap()
        {
            Yaw = _yawGoal; Pitch = _pitchGoal; Distance = _distanceGoal;
            _yawFling = _pitchFling = 0;
            Apply(Vector3.zero);
        }

        private void LateUpdate()
        {
            var dt = Time.unscaledDeltaTime;
            if (!_held)
            {
                var decay = Mathf.Exp(-dt * 4f / FlingSeconds);
                _yawGoal += _yawFling * dt; _pitchGoal = Mathf.Clamp(_pitchGoal + _pitchFling * dt, PitchMin, PitchMax);
                _yawFling *= decay; _pitchFling *= decay;
            }
            var k = 1f - Mathf.Exp(-dt / Smoothing);
            Yaw = Mathf.LerpAngle(Yaw, _yawGoal, k);
            Pitch = Mathf.Lerp(Pitch, _pitchGoal, k);
            Distance = Mathf.Lerp(Distance, _distanceGoal, 1f - Mathf.Exp(-dt / Mathf.Max(0.01f, _distanceEase)));
            // the focus: critically damped to its point and its weight (no jump, no overshoot)
            if (_focus is { } f) _focusAt = Vector3.SmoothDamp(_focusAt, f, ref _focusVel, Mathf.Max(0.02f, FocusSeconds * 0.5f), Mathf.Infinity, dt);
            _focusWeight = Mathf.Clamp01(Mathf.SmoothDamp(_focusWeight, _focusGoal, ref _focusWeightVel, Mathf.Max(0.02f, FocusSeconds * 0.5f), Mathf.Infinity, dt));
            if (_focusGoal <= 0f && _focusWeight < 1e-3f) { _focusWeight = 0f; _focus = null; }
            var velocity = Leader != null && dt > 0 ? (Leader.position - _lastLeader) / dt : Vector3.zero;
            if (Leader != null) _lastLeader = Leader.position;
            velocity.y = 0;
            Apply(Vector3.ClampMagnitude(velocity, 6f) * Lead);
        }

        private void Apply(Vector3 lead)
        {
            if (Leader != null)
            {
                var look = Leader.position + Vector3.up * TargetHeight + lead + Pan;
                if (_focusWeight > 0f) look = Vector3.Lerp(look, _focusAt + Vector3.up * TargetHeight + Pan, _focusWeight);
                Target.position = look;
            }
            if (_orbit == null) return;
            _orbit.Radius = Distance;
            _orbit.HorizontalAxis.Value = Mathf.DeltaAngle(0f, Yaw);
            _orbit.VerticalAxis.Value = Pitch;
            SecondFace.Game.World.SunReach.See(Distance, Pitch, FieldOfView);
        }

        private void OnDestroy() => SecondFace.Game.World.SunReach.Restore();
    }
}
