using System.Collections.Generic;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.AI;

namespace SecondFace.Game.People
{
    /// <summary>
    /// A person's ragdoll (BUILD_PLAN P4 step 5): built on the first fall from the Humanoid avatar's bones (sixteen
    /// bodies: hips, spine, chest, head, upper and lower arms and legs, hands and feet; ~70 kg shared like a body's; character joints
    /// with the ranges a body has, <see cref="Join"/>), so the many who never fall carry no physics. <see cref="Fall"/> hands the body to physics
    /// with a push (death, a heavy hit, a blast); <see cref="StandUp"/> puts the person back under their hips, facing
    /// where the hips face, and blends from the lying pose to the animation. No get-up clip yet (none captured): the blend
    /// is the bridge.
    /// </summary>
    // (-1: before the gaze, at 0. The two never act on a body at once (a fallen body has no gaze); the order is set so that it is not
    // left to chance, 2026-11-28)
    [DefaultExecutionOrder(-1)]
    [RequireComponent(typeof(Animator))]
    public sealed class Ragdoll : MonoBehaviour, WorldOrigin.IRebase
    {
        /// <summary>The floating origin's rebase (§19.1): the lying pose the get-up blends from moves with the world (the bodies
        /// themselves moved with their root and were synced).</summary>
        public void OnRebase(Vector3 d) { for (var i = 0; i < _snapshot.Count; i++) { var (t, p, r) = _snapshot[i]; _snapshot[i] = (t, p + d, r); } _hipsNow += d; }

        public float Mass = 70f;
        public float BlendSeconds = 0.7f;

        private sealed class Part
        {
            public HumanBodyBones Bone;
            public Transform T;
            public Rigidbody Body, Up;
            public Collider Collider;
            public CharacterJoint Joint;
        }

        private Animator _animator;
        private readonly List<Part> _parts = new();
        private bool _built;
        private readonly List<(Transform t, Vector3 p, Quaternion r)> _snapshot = new();
        private static readonly HashSet<Transform> _mapped = new();   // (StandUp)
        private float _blendT = -1f;
        private static readonly RaycastHit[] StandHits = new RaycastHit[32];   // (StandUp)

        public bool Fallen { get; private set; }
        public bool Blending => _blendT >= 0f;
        /// <summary>The ragdoll's hips (null until it is built).</summary>
        public Rigidbody Hips => _parts.Count > 0 ? _parts[0].Body : null;
        public IReadOnlyList<Rigidbody> Bodies { get { var l = new List<Rigidbody>(); foreach (var p in _parts) l.Add(p.Body); return l; } }

        private void Awake() => _animator = GetComponent<Animator>();

        /// <summary>Gives the body to physics, pushed by <paramref name="impulse"/> (N·s) at a point (the nearest part takes it).</summary>
        public void Fall(Vector3 impulse, Vector3 at)
        {
            PoseNow();
            Build();
            if (_parts.Count == 0) return;
            _blendT = -1f; Gathering = false; Slack();
            if (_over != null) _over.enabled = false;
            var fell = Fallen;
            Fallen = true;
            Others(false);
            Standstill.Forget(_animator);
            _animator.enabled = false;
            if (!fell) Join();
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>()) r.updateWhenOffscreen = true;   // bounds follow the body
            Part nearest = null; var best = float.MaxValue;
            foreach (var p in _parts)
            {
                p.Body.interpolation = RigidbodyInterpolation.Interpolate;   // (Build) smooth between the fixed steps while it simulates
                p.Body.isKinematic = false;
                p.Body.linearVelocity = Vector3.zero; p.Body.angularVelocity = Vector3.zero;
                p.Collider.enabled = true;
                var d = (p.T.position - at).sqrMagnitude;
                if (d < best) { best = d; nearest = p; }
            }
            nearest?.Body.AddForceAtPosition(impulse, at, ForceMode.Impulse);
        }

        /// <summary>The pose the person is in now, on the bones, before a fall (ruled 2026-12-02): an unseen fighter's bones are culled
        /// (<see cref="AnimatorCullingMode.CullUpdateTransforms"/>: its states run on, its bones keep the pose last drawn), so a fall that
        /// starts off-screen would start from that pose; one evaluation at no time step, always animated, writes the pose now, and the
        /// culling is put back.</summary>
        private void PoseNow()
        {
            if (_animator == null || !_animator.isActiveAndEnabled || _animator.cullingMode == AnimatorCullingMode.AlwaysAnimate) return;
            foreach (var r in GetComponentsInChildren<Renderer>()) if (r.isVisible) return;
            var keep = _animator.cullingMode;
            _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _animator.Update(0f);
            _animator.cullingMode = keep;
        }

        // ---- the body gathers itself (docs/qa/picks/getup10.txt)
        /// <summary>TEMP get-up pick 10.</summary>
        public static bool PickGather;
        /// <summary>How long a lying body takes to come into the pose its getting up begins in (s), and how long the rest of the way then has.</summary>
        public const float GatherSeconds = 1f, GatheredBlend = 0.35f;
        /// <summary>The share of the way left that a joint wants to go in a second, and the fastest a limb and the trunk turn at it (rad/s): someone gathering an arm in, or rolling onto their back.</summary>
        private const float GatherMove = 0.8f;   // (the way itself; what is left of the second they settle)
        public bool Gathering { get; private set; }
        private bool _gathered; private Vector3 _way;
        private readonly List<(Part P, bool World, Quaternion To)> _gather = new();
        private float Over => PickGather && _gathered ? GatheredBlend : BlendSeconds;
        /// <summary>The body lies on its right side rather than on its left (the captured getting up from the side is from the right).</summary>
        public bool OnRight => Bone(HumanBodyBones.RightUpperArm).position.y < Bone(HumanBodyBones.LeftUpperArm).position.y;
        private Vector3 Way() { var w = (Bone(HumanBodyBones.Head).position - _parts[0].T.position); w.y = 0f; return w; }

        /// <summary>
        /// The lying body comes, still the physics', into the pose its getting up begins in (<paramref name="pose"/> writes that pose on the bones): every joint is turned towards it and the trunk rolled
        /// over to it, whichever way the body points, and the ground and the body's own parts stay in the way of its limbs. Taken over by the animation from however it had fallen, an arm had to go through
        /// the trunk, or the ground, or in one frame from one side of them to the other (V85).
        /// </summary>
        public void Gather(System.Action pose)
        {
            if (!Fallen || _parts.Count == 0) return;
            var all = GetComponentsInChildren<Transform>(true); var at = new Vector3[all.Length]; var turn = new Quaternion[all.Length];
            for (var i = 0; i < all.Length; i++) { at[i] = all[i].localPosition; turn[i] = all[i].localRotation; }
            var keep = _animator.cullingMode; _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Standstill.Forget(_animator);
            _animator.enabled = true;
            pose();
            _animator.enabled = false;
            _animator.cullingMode = keep;
            _way = Way(); _gather.Clear();
            foreach (var p in _parts)
            {
                var trunk = p.Up == null;
                _gather.Add((p, trunk, trunk ? p.T.rotation : Quaternion.Inverse(p.Up.transform.rotation) * p.T.rotation));
            }
            for (var i = 0; i < all.Length; i++) { all[i].localPosition = at[i]; all[i].localRotation = turn[i]; }
            Physics.SyncTransforms();
            Gathering = true; _short0 = Short;
            if (RecFree) foreach (var p in _parts) if (p.Joint != null)
            {
                p.Joint.lowTwistLimit = new SoftJointLimit { limit = -177f }; p.Joint.highTwistLimit = new SoftJointLimit { limit = 177f };
                p.Joint.swing1Limit = new SoftJointLimit { limit = 177f }; p.Joint.swing2Limit = new SoftJointLimit { limit = 177f };
            }
            if (RecLight) foreach (var p in _parts) if (p.Up != null && p.Bone is not (HumanBodyBones.Spine or HumanBodyBones.Chest)) p.Body.useGravity = false;
            Pull();
        }
        private float _short0;
        // ---- TEMP record 11 (docs/qa/picks/getup11_record.txt; never to land): what holds the gathering joints back
        /// <summary>The joints' ranges opened, the limbs without weight, how many times as strong, and over how long (0: as pick 10) while the body gathers itself.</summary>
        public static bool RecFree, RecLight; public static float RecStrong = 1f, RecOver;
        private readonly Dictionary<HumanBodyBones, Quaternion> _mid = new();
        private static float About(Quaternion d, Vector3 axis) { if (d.w < 0f) d = new Quaternion(-d.x, -d.y, -d.z, -d.w); return 2f * Mathf.Atan2(Vector3.Dot(new Vector3(d.x, d.y, d.z), axis.normalized), d.w) * Mathf.Rad2Deg; }
        /// <summary>Every part: how far it still is from its pose, its height, and where that pose lies in its joint's range (turn, bend, side; and the range itself).</summary>
        public void Tell(System.Action<string> row)
        {
            var round = Round();
            foreach (var g in _gather)
            {
                var (t, b, s) = Range(g.P.Bone); float tw = 0f, bn = 0f, sd = 0f, now = 0f;
                if (g.P.Joint is { } j && _mid.TryGetValue(g.P.Bone, out var mid))
                {
                    var d = Quaternion.Inverse(mid) * g.To; var third = Vector3.Cross(j.axis, j.swingAxis);
                    tw = About(d, j.axis); var left = d * Quaternion.Inverse(Quaternion.AngleAxis(tw, j.axis.normalized)); bn = About(left, j.swingAxis); sd = About(left, third);
                    now = Quaternion.Angle(mid, Quaternion.Inverse(g.P.Up.rotation) * g.P.Body.rotation);
                }
                row(System.FormattableString.Invariant($"{g.P.Bone},{Left(g, round).magnitude * Mathf.Rad2Deg:0.0},{g.P.T.position.y * 100f:0.0},{g.P.Body.angularVelocity.magnitude:0.00},{tw:0},{bn:0},{sd:0},{t:0},{b:0},{s:0},{now:0}"));
            }
        }

        /// <summary>The way from a part's turn to where it is to come (the axis times the angle, radians).</summary>
        private Vector3 Left((Part P, bool World, Quaternion To) g, Quaternion round)
        {
            var d = (g.World ? round : g.P.Up.rotation) * g.To * Quaternion.Inverse(g.P.Body.rotation);
            if (d.w < 0f) d = new Quaternion(-d.x, -d.y, -d.z, -d.w);
            var v = new Vector3(d.x, d.y, d.z); var s = v.magnitude;
            return s < 1e-5f ? Vector3.zero : v * (2f * Mathf.Atan2(s, d.w) / s);
        }
        private Quaternion Round() { var w = Way(); return w.sqrMagnitude > 1e-4f && _way.sqrMagnitude > 1e-4f ? Quaternion.AngleAxis(Vector3.SignedAngle(_way, w, Vector3.up), Vector3.up) : Quaternion.identity; }
        /// <summary>The furthest any part still is from its pose (degrees).</summary>
        public float Short { get { var most = 0f; var round = Round(); if (Gathering) foreach (var g in _gather) most = Mathf.Max(most, Left(g, round).magnitude * Mathf.Rad2Deg); return most; } }

        // (each joint a spring of about a person's strength: N m a radian, and the most it pulls, N m; the pelvis against the ground)
        private static (float Spring, float Most) Strength(HumanBodyBones b) => b switch
        {
            HumanBodyBones.Hips => (600f, 120f),
            HumanBodyBones.Spine or HumanBodyBones.Chest => (400f, 150f),
            HumanBodyBones.LeftUpperArm or HumanBodyBones.RightUpperArm => (120f, 60f),
            HumanBodyBones.LeftLowerArm or HumanBodyBones.RightLowerArm => (80f, 40f),
            HumanBodyBones.LeftHand or HumanBodyBones.RightHand => (10f, 8f),
            HumanBodyBones.LeftUpperLeg or HumanBodyBones.RightUpperLeg => (300f, 150f),
            HumanBodyBones.LeftLowerLeg or HumanBodyBones.RightLowerLeg => (200f, 120f),
            _ => (60f, 40f),
        };
        private readonly List<(ConfigurableJoint J, Quaternion From)> _muscles = new(); private float _gatherT;

        /// <summary>The joints begin to pull, at rest in the lying pose: one spring to each part, beside the joint that keeps it within its range.</summary>
        private void Pull()
        {
            Slack(); _gatherT = 0f;
            foreach (var g in _gather)
            {
                var j = g.P.T.gameObject.AddComponent<ConfigurableJoint>();
                j.connectedBody = g.P.Up; j.enablePreprocessing = false;
                j.axis = Vector3.right; j.secondaryAxis = Vector3.up;
                j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Free;
                j.angularXMotion = j.angularYMotion = j.angularZMotion = ConfigurableJointMotion.Free;
                j.rotationDriveMode = RotationDriveMode.Slerp;
                var (spring, most) = Strength(g.P.Bone);
                spring *= RecStrong; most *= RecStrong;
                j.slerpDrive = new JointDrive { positionSpring = spring, positionDamper = spring * 0.12f, maximumForce = most };
                _muscles.Add((j, g.World ? g.P.Body.rotation : Quaternion.Inverse(g.P.Up.rotation) * g.P.Body.rotation));
            }
        }
        private void Slack() { foreach (var (j, _) in _muscles) if (j != null) Destroy(j); _muscles.Clear(); }

        private void FixedUpdate()
        {
            if (!Gathering) return;
            _gatherT += Time.fixedDeltaTime; var x = Mathf.Clamp01(_gatherT / (RecOver > 0f ? RecOver : GatherMove)); var e = x * x * x * (10f + x * (6f * x - 15f));
            var round = Round();
            for (var i = 0; i < _gather.Count && i < _muscles.Count; i++)
            {
                var (g, m) = (_gather[i], _muscles[i]); if (m.J == null) continue;
                // (a joint's target is told the other way about: from the wanted turn back to the one it was made in)
                m.J.targetRotation = Quaternion.Inverse(Quaternion.Slerp(m.From, g.World ? round * g.To : g.To, e)) * m.From;
                g.P.Body.WakeUp();
            }
        }

        /// <summary>Back on their feet: under the hips, facing their way, the lying pose blended into the animation.</summary>
        public void StandUp()
        {
            if (!Fallen) return;
            if (PickGather) { _gathered = Gathering; if (Gathering) Debug.Log($"TEMP get-up pick 10 gathered: {transform.root.name}/{name} {_short0:0} {Short:0} degrees"); }
            Gathering = false; Slack();
            var hips = _parts[0].T;
            // where to stand: the ground under the hips; which way: the hips' forward flattened (face up or down)
            var at = hips.position;
            // (every hit, the nearest that is not this body's own: its colliders are still on here, and the first hit was the pelvis's top, so
            // everyone rose from 24.6 cm over the ground and sank back through the blend, 2026-12-20)
            var hits = Physics.RaycastNonAlloc(at + Vector3.up, Vector3.down, StandHits, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var ground = float.MaxValue; var normal = Vector3.up;
            for (var i = 0; i < hits; i++)
            {
                var h = StandHits[i];
                if (h.collider == null || h.collider.transform.IsChildOf(transform) || h.distance >= ground) continue;
                ground = h.distance; at = h.point; normal = h.normal;
            }
            if (ground == float.MaxValue) at.y = transform.position.y;
            var forward = Vector3.ProjectOnPlane(hips.forward, Vector3.up);
            if (forward.sqrMagnitude < 1e-4f) forward = Vector3.ProjectOnPlane(-hips.up, Vector3.up);
            _snapshot.Clear();
            // (only the bones the avatar maps: the Animator writes those every frame. A bone it does not write, the face's, kept last frame's
            // correction and was corrected again, and stayed centimetres off its head for good, 2026-12-22. Physics never moved it against its
            // parent, so there is nothing to blend)
            _mapped.Clear();
            for (var b = HumanBodyBones.Hips; b < HumanBodyBones.LastBone; b++) if (_animator.GetBoneTransform(b) is { } m) _mapped.Add(m);
            foreach (var t in hips.GetComponentsInChildren<Transform>()) if (_mapped.Contains(t)) _snapshot.Add((t, t.position, t.rotation));
            foreach (var p in _parts)
            {
                p.Body.isKinematic = true; p.Body.interpolation = RigidbodyInterpolation.None; p.Collider.enabled = false;   // (Build) at rest it writes nothing
                if (p.Joint != null) { Destroy(p.Joint); p.Joint = null; }   // (made anew at the next fall)
            }
            transform.SetPositionAndRotation(at, Quaternion.LookRotation(forward.normalized, Vector3.up));
            Standstill.Forget(_animator);
            _animator.enabled = true;
            _animator.Rebind();
            _animator.Update(0f);
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>()) r.updateWhenOffscreen = false;
            Fallen = false;
            _blendT = 0f;
            if (PickBlend != 0) { if (_over == null && !TryGetComponent(out _over)) _over = gameObject.AddComponent<OverGround>(); _over.Begin(at, normal); Lying(); }
            // (get-up pick 4) the arms' clearance starts anew: what it had turned them by before the fall is no answer for a body on the ground
            if (PickBlend == 2 && TryGetComponent<ArmClearance>(out var arms)) arms.Forget();
        }

        /// <summary>TEMP get-up pick 2 (docs/qa/picks/getup2.txt): 0 as it is, every bone's place and turn by itself; 1 <see cref="Stepped"/> over the ground (<see cref="OverGround"/>); 2 (get-up pick 4, docs/qa/picks/getup4.txt) the same, and the arms go with the trunk: an upper arm's way is taken against the
        /// bone it hangs from. Held in the world while the trunk turned over under it, it went through the chest, 5-14 cm deep, and the clearance threw it out on one side and then on the other.</summary>
        public static int PickBlend;
        private readonly List<int> _before = new(); private readonly List<Quaternion> _to = new(), _now = new(); private float _wWas; private Vector3 _hipsNow; private OverGround _over;
        private struct Shoulder { public int I; public Transform Lower; public float Side; public Quaternion To; public Vector3 Dir, Want; public Transform Up; public Quaternion Held, ToUp; }
        private readonly Shoulder[] _shoulders = new Shoulder[2];

        /// <summary>The way back begins at the lying pose: every bone's turn against the bone before it, the upper arms' in the world.</summary>
        private void Lying()
        {
            _before.Clear(); _now.Clear(); _wWas = 0f; _hipsNow = _snapshot.Count > 0 ? _snapshot[0].p : Vector3.zero;
            for (var i = 0; i < _snapshot.Count; i++)
            {
                var at = -1;
                for (var u = _snapshot[i].t.parent; u != null && at < 0; u = u.parent) at = _snapshot.FindIndex(x => x.t == u);
                _before.Add(at); _now.Add(at < 0 ? _snapshot[i].r : Quaternion.Inverse(_snapshot[at].r) * _snapshot[i].r);
            }
            for (var k = 0; k < 2; k++)
            {
                var upper = _animator.GetBoneTransform(k == 0 ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm); var lower = _animator.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                var i = _snapshot.FindIndex(x => x.t == upper); var j = _snapshot.FindIndex(x => x.t == lower);
                _shoulders[k] = new Shoulder { I = i >= 0 && j >= 0 ? i : -1, Lower = lower, Side = k == 0 ? -1f : 1f };
                if (_shoulders[k].I < 0) continue;
                _shoulders[k].Dir = (_snapshot[j].p - _snapshot[i].p).normalized; _now[i] = _snapshot[i].r;
                if (_before[i] >= 0) { _shoulders[k].Up = _snapshot[_before[i]].t; _shoulders[k].Held = _snapshot[_before[i]].r; }
            }
        }

        /// <summary>From the lying pose to what the animator just wrote: each frame every bone goes on from where it was last frame, by the share of the way left that this frame
        /// has, so no bone ever goes from one place to another between two frames (the shortest turn between two poses, taken anew each frame, went from one side to the other when they
        /// lay half a turn apart). An upper arm goes round by the body's outside and its front, never below what the ground lets its elbow reach.</summary>
        private void Stepped(float w)
        {
            var k = _wWas >= 1f ? 1f : Mathf.Clamp01((w - _wWas) / (1f - _wWas)); _wWas = w;
            _to.Clear(); foreach (var (t, _, _) in _snapshot) _to.Add(t != null ? t.rotation : Quaternion.identity);
            for (var n = 0; n < 2; n++) if (_shoulders[n].I >= 0) { _shoulders[n].To = _to[_shoulders[n].I]; _shoulders[n].Want = (_shoulders[n].Lower.position - _snapshot[_shoulders[n].I].t.position).normalized; if (_shoulders[n].Up != null) _shoulders[n].ToUp = _shoulders[n].Up.rotation; }
            for (var i = 0; i < _snapshot.Count; i++)
            {
                var t = _snapshot[i].t; var b = _before[i]; if (t == null) continue;
                if (b < 0) { _hipsNow = Vector3.Lerp(_hipsNow, t.position, k); t.position = _hipsNow; t.rotation = _now[i] = Quaternion.Slerp(_now[i], _to[i], k); continue; }
                if (i == _shoulders[0].I) { Shouldered(ref _shoulders[0], t, k); continue; }
                if (i == _shoulders[1].I) { Shouldered(ref _shoulders[1], t, k); continue; }
                _now[i] = Quaternion.Slerp(_now[i], Quaternion.Inverse(_to[b]) * _to[i], k);
                t.rotation = _snapshot[b].t.rotation * _now[i];
            }
        }

        private void Shouldered(ref Shoulder s, Transform t, float k)
        {
            if (PickBlend == 2 && s.Up != null)
            {
                // (with the trunk: where it was last frame goes along with the bone it hangs from, and where it is to go is where the take has it against that bone)
                var hung = s.Up.rotation; var along = hung * Quaternion.Inverse(s.Held); s.Dir = along * s.Dir; _now[s.I] = along * _now[s.I]; s.Held = hung;
                var over = hung * Quaternion.Inverse(s.ToUp); s.Want = over * s.Want; s.To = over * s.To;
            }
            var want = s.Want; var far = Vector3.Angle(s.Dir, want);
            if (far > 90f && k < 1f)
            {
                // (over a quarter turn: round by the outside and the front of the body as it lies now)
                var chest = _animator.GetBoneTransform(HumanBodyBones.UpperChest) ?? _animator.GetBoneTransform(HumanBodyBones.Chest); var l = _animator.GetBoneTransform(HumanBodyBones.LeftUpperArm); var r = _animator.GetBoneTransform(HumanBodyBones.RightUpperArm); var hips = _snapshot[0].t;
                var right = (r.position - l.position).normalized; var up = (chest != null ? chest.position : (l.position + r.position) * 0.5f) - hips.position; var front = Vector3.Cross(right, up).normalized;
                want = (want + (right * s.Side + front * 0.6f).normalized * ((far - 90f) / 90f)).normalized;
            }
            var way = Vector3.Slerp(s.Dir, want, k).normalized;
            if (_over != null) way = _over.Above(t.position, way, Vector3.Distance(t.position, s.Lower.position), OverGround.Elbow);
            var now = Quaternion.FromToRotation(s.Dir, way) * _now[s.I];
            // the arm's turn about its own length, by the same share (not while it points nearly the other way: there is no telling it)
            var left = Vector3.Angle(s.Want, way);
            if (left < 150f)
            {
                var to = Quaternion.FromToRotation(s.Want, way) * s.To; var d = to * Quaternion.Inverse(now); if (d.w < 0f) d = new Quaternion(-d.x, -d.y, -d.z, -d.w);
                var about = 2f * Mathf.Atan2(Vector3.Dot(new Vector3(d.x, d.y, d.z), way), d.w) * Mathf.Rad2Deg; if (about > 180f) about -= 360f; else if (about < -180f) about += 360f;
                now = Quaternion.AngleAxis(about * k, way) * now;
            }
            s.Dir = way; _now[s.I] = now; t.rotation = now;
        }

        private bool _blendSkipped;   // (L4) the blend skipped frames the Animator did not write
        private void LateUpdate()
        {
            if (_blendT < 0f || Standstill.Holds(_animator)) return;   // (no time passes: the blend waits, the pose it drew stands)
            _blendT += Time.deltaTime;
            // (L4, ruled 2026-12-04) the bones the Animator did not write this frame (its body out of sight, its transforms' update culled) keep
            // the pose last drawn: corrected again, the correction piled up (Drawn): the blend's time runs on unwritten; the first frame drawn again is at its target (the Animator's pose)
            if (_animator != null && !Drawn.Written(_animator)) { _blendSkipped = true; if (_blendT >= Over) { _blendT = -1f; _blendSkipped = false; Others(true); } return; }
            if (_blendSkipped) { _blendSkipped = false; _blendT = Mathf.Max(_blendT, Over); }   // (L4) drawn again within the blend: at its target
            var w = Mathf.Clamp01(_blendT / Mathf.Max(0.01f, Over));
            w = w * w * (3f - 2f * w);
            // from the lying pose (world) to what the animator just wrote
            if (PickBlend == 0)
            foreach (var (t, p, r) in _snapshot)
            {
                if (t == null) continue;
                t.SetPositionAndRotation(Vector3.Lerp(p, t.position, w), Quaternion.Slerp(r, t.rotation, w));
            }
            else { Stepped(w); _over.Keep(); }
            if (w >= 1f) { _blendT = -1f; Others(true); }
        }

        /// <summary>The navigation agent, the walker, the foot planting, the gaze and the gestures stop while the body falls.</summary>
        private void Others(bool on)
        {
            foreach (var b in GetComponentsInParent<MonoBehaviour>())
                if (b != this && (b is FootPlant || b is Ambient || b is Gaze || b.GetType().Name == "Walker")) b.enabled = on;
            var agent = GetComponentInParent<NavMeshAgent>();
            if (agent != null)
            {
                if (!on && agent.enabled && agent.isOnNavMesh) agent.ResetPath();
                // (an agent a fight holds off stays off: the fight gives it back at the turn or the end)
                if (!on || !SecondFace.Game.Play.Combat.Holds(agent)) agent.enabled = on;
            }
        }

        // ------------------------------------------------------------------------------------------------------------
        // the build: bodies, colliders and joints on the Humanoid bones
        // ------------------------------------------------------------------------------------------------------------
        /// <summary>The parts: bone, the bone its collider reaches to, its share of the mass, its radius (m).</summary>
        private static readonly (HumanBodyBones bone, HumanBodyBones child, float share, float radius)[] Layout =
        {
            (HumanBodyBones.Hips, HumanBodyBones.Spine, 0.16f, 0.13f),
            (HumanBodyBones.Spine, HumanBodyBones.Chest, 0.12f, 0.12f),
            (HumanBodyBones.Chest, HumanBodyBones.Neck, 0.14f, 0.14f),
            (HumanBodyBones.Head, HumanBodyBones.LastBone, 0.08f, 0.1f),
            (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, 0.03f, 0.05f),
            (HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, 0.025f, 0.045f),
            (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, 0.03f, 0.05f),
            (HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, 0.025f, 0.045f),
            (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, 0.1f, 0.075f),
            (HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, 0.07f, 0.055f),
            (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, 0.1f, 0.075f),
            (HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, 0.07f, 0.055f),
            // (a hand and a foot of their own: a wrist cocked as its owner fell stayed cocked in the air, a foot's toes went through the ground)
            (HumanBodyBones.LeftHand, HumanBodyBones.LeftMiddleProximal, 0.006f, 0.022f),
            (HumanBodyBones.RightHand, HumanBodyBones.RightMiddleProximal, 0.006f, 0.022f),
            (HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes, 0.014f, 0.035f),
            (HumanBodyBones.RightFoot, HumanBodyBones.RightToes, 0.014f, 0.035f),
        };

        /// <summary>How far each joint goes either way from the middle of its range (<see cref="Middle"/>), degrees: about the part's own length
        /// (an elbow or a knee: about its hinge), about the axis across the body it bends on, and sideways.</summary>
        private static (float turn, float bend, float side) Range(HumanBodyBones b) => b switch
        {
            HumanBodyBones.Spine or HumanBodyBones.Chest => (20f, 25f, 20f),
            HumanBodyBones.Head => (60f, 40f, 35f),
            HumanBodyBones.LeftUpperArm or HumanBodyBones.RightUpperArm => (80f, 100f, 100f),
            HumanBodyBones.LeftLowerArm or HumanBodyBones.RightLowerArm or HumanBodyBones.LeftLowerLeg or HumanBodyBones.RightLowerLeg => (HingeMiddle - Straight, 5f, 5f),
            HumanBodyBones.LeftUpperLeg or HumanBodyBones.RightUpperLeg => (35f, 70f, 40f),
            HumanBodyBones.LeftHand or HumanBodyBones.RightHand => (70f, 60f, 20f),
            HumanBodyBones.LeftFoot or HumanBodyBones.RightFoot => (15f, 40f, 15f),
            _ => (20f, 20f, 20f),
        };

        /// <summary>An elbow and a knee bend one way only, from (nearly) straight; the middle of their range; a thigh's, forward of the trunk's
        /// line (degrees).</summary>
        private const float Straight = 3f, HingeMiddle = 77f, ThighMiddle = 45f;

        private void Build()
        {
            if (_built) return;
            _built = true;
            if (_animator == null || !_animator.isHuman) return;
            var shares = 0f;
            foreach (var l in Layout) shares += l.share;
            foreach (var (bone, child, share, radius) in Layout)
            {
                var t = _animator.GetBoneTransform(bone);
                if (t == null) continue;
                var body = t.gameObject.AddComponent<Rigidbody>();
                body.mass = Mass * share / shares;
                body.isKinematic = true;
                // at rest a body writes nothing to its bone: a kinematic body with interpolation on writes its physics pose into the
                // bone every frame before Update (stale by a step, by the frame's phase against the fixed step), so everything that
                // reads the bones before the Animator would read that pose, and it costs every frame; only a fall interpolates (Fall)
                body.interpolation = RigidbodyInterpolation.None;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                body.solverIterations = 12;   // (a chain of sixteen: a hand hangs from the chest by three joints)
                body.angularDamping = 1f;     // (no joint of a body swings on by itself: limp, it is at rest in some three seconds)
                var c = Collider(t, bone, child, radius);
                c.enabled = false;
                _parts.Add(new Part { Bone = bone, T = t, Body = body, Collider = c });
            }
            // each part hangs from the nearest part above it in the skeleton (an avatar without a chest bone joins the
            // arms and head to the spine)
            foreach (var part in _parts)
                for (var a = part.T.parent; a != null && part.Up == null; a = a.parent)
                    foreach (var q in _parts) if (q.T == a) { part.Up = q.Body; break; }
        }

        /// <summary>
        /// The joints, made at each fall with the body in the middle of every joint's range (<see cref="Middle"/>) and the pose it falls in put
        /// back: a joint's range counts from the pose it is made in, so made in the pose of the fall it held the limbs to that pose (an elbow
        /// and a knee within 5°, their ranges given to turning about their own length: a man shot with his rifle up lay with his forearms in
        /// the air, 2026-12-22). From the middle every range is the same both ways, and is the body's own whatever pose it falls in.
        /// </summary>
        private void Join()
        {
            var all = GetComponentsInChildren<Transform>(true);
            var at = new Vector3[all.Length]; var turn = new Quaternion[all.Length];
            for (var i = 0; i < all.Length; i++) { at[i] = all[i].localPosition; turn[i] = all[i].localRotation; }
            Middle();
            Physics.SyncTransforms();
            var across = Across;
            foreach (var p in _parts)
            {
                if (p.Up == null) continue;
                _mid[p.Bone] = Quaternion.Inverse(p.Up.transform.rotation) * p.T.rotation;   // TEMP record 11
                var hinge = p.Bone is HumanBodyBones.LeftLowerArm or HumanBodyBones.RightLowerArm or HumanBodyBones.LeftLowerLeg or HumanBodyBones.RightLowerLeg;
                var along = Along(p.Bone, p.T);
                // (what it bends on: an elbow or a knee its hinge, a hand the line across the palm, all else the line across the body)
                var bend = hinge ? Hinge(p) : p.Bone is HumanBodyBones.LeftHand ? Palm(HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftLittleProximal, across)
                    : p.Bone is HumanBodyBones.RightHand ? Palm(HumanBodyBones.RightIndexProximal, HumanBodyBones.RightLittleProximal, across) : across;
                bend = Vector3.ProjectOnPlane(bend, along);
                if (bend.sqrMagnitude < 1e-4f) bend = Vector3.Cross(along, Mathf.Abs(along.y) < 0.9f ? Vector3.up : Vector3.forward);
                var (t, b, s) = Range(p.Bone);
                var j = p.Joint = p.T.gameObject.AddComponent<CharacterJoint>();
                j.connectedBody = p.Up;
                j.enablePreprocessing = false;
                j.axis = p.T.InverseTransformDirection(hinge ? bend.normalized : along);
                j.swingAxis = p.T.InverseTransformDirection(hinge ? along : bend.normalized);
                j.lowTwistLimit = new SoftJointLimit { limit = -t };
                j.highTwistLimit = new SoftJointLimit { limit = t };
                j.swing1Limit = new SoftJointLimit { limit = b };
                j.swing2Limit = new SoftJointLimit { limit = s };
            }
            for (var i = 0; i < all.Length; i++) if (all[i] != transform) { all[i].localPosition = at[i]; all[i].localRotation = turn[i]; }
            Physics.SyncTransforms();   // (the push meets the body where it is)
        }

        /// <summary>The body in the middle of its joints' ranges: the Humanoid's neutral pose (every muscle at nought: upright, the arms half
        /// down and half forward, the elbows and knees bent), the elbows and knees at the middle of theirs, the thighs forward.</summary>
        private void Middle()
        {
            using (var hp = new HumanPoseHandler(_animator.avatar, transform))
            {
                var pose = new HumanPose();
                hp.GetHumanPose(ref pose);
                for (var i = 0; i < pose.muscles.Length; i++) pose.muscles[i] = 0f;
                hp.SetHumanPose(ref pose);
            }
            var across = Across; var hips = Bone(HumanBodyBones.Hips); var top = Bone(HumanBodyBones.Neck) ?? Bone(HumanBodyBones.Head);
            var up = Vector3.ProjectOnPlane(top.position - hips.position, across).normalized;
            var thigh = Quaternion.AngleAxis(-ThighMiddle, across) * -up;   // (about the line to the right: forward and up is against its turn)
            foreach (var p in _parts)
            {
                if (p.Bone is HumanBodyBones.LeftUpperLeg or HumanBodyBones.RightUpperLeg) p.T.rotation = Quaternion.FromToRotation(Along(p.Bone, p.T), thigh) * p.T.rotation;
                else if (p.Bone is HumanBodyBones.LeftLowerArm or HumanBodyBones.RightLowerArm or HumanBodyBones.LeftLowerLeg or HumanBodyBones.RightLowerLeg)
                    p.T.rotation = Quaternion.AngleAxis(HingeMiddle - Vector3.Angle(p.T.position - p.Up.transform.position, Along(p.Bone, p.T)), Hinge(p)) * p.T.rotation;
            }
        }

        private Transform Bone(HumanBodyBones b) => _animator.GetBoneTransform(b);

        /// <summary>The line across the body, to its right (the thighs' joints).</summary>
        private Vector3 Across => (Bone(HumanBodyBones.RightUpperLeg).position - Bone(HumanBodyBones.LeftUpperLeg).position).normalized;

        /// <summary>The line across the palm.</summary>
        private Vector3 Palm(HumanBodyBones index, HumanBodyBones little, Vector3 none) => Bone(index) is var i && Bone(little) is var l && i != null && l != null ? l.position - i.position : none;

        /// <summary>What an elbow or a knee turns about as it bends (bent as in the neutral pose): a turn about it bends it further.</summary>
        private Vector3 Hinge(Part p) => Vector3.Cross(p.T.position - p.Up.transform.position, Along(p.Bone, p.T)).normalized;

        /// <summary>The way a part goes from its joint, in the world: to its child, or the trunk's line for the head.</summary>
        private Vector3 Along(HumanBodyBones bone, Transform t)
        {
            foreach (var l in Layout)
                if (l.bone == bone && l.child != HumanBodyBones.LastBone && Bone(l.child) is var c && c != null) return (c.position - t.position).normalized;
            return (t.position - Bone(HumanBodyBones.Hips).position).normalized;
        }

        private Collider Collider(Transform t, HumanBodyBones bone, HumanBodyBones child, float radius)
        {
            var scale = Mathf.Max(1e-4f, t.lossyScale.x);
            if (bone == HumanBodyBones.Head)
            {
                var s = t.gameObject.AddComponent<SphereCollider>();
                s.radius = radius / scale;
                s.center = t.InverseTransformDirection(Vector3.up) * (0.08f / scale);
                return s;
            }
            var c = child != HumanBodyBones.LastBone ? _animator.GetBoneTransform(child) : null;
            var local = c != null ? t.InverseTransformPoint(c.position) : Vector3.up * (0.2f / scale);
            if (bone is HumanBodyBones.LeftHand or HumanBodyBones.RightHand) local *= 1.7f;   // (the knuckles', on to the half curled fingers')
            var cap = t.gameObject.AddComponent<CapsuleCollider>();
            var axis = Mathf.Abs(local.x) > Mathf.Abs(local.y) ? (Mathf.Abs(local.x) > Mathf.Abs(local.z) ? 0 : 2) : (Mathf.Abs(local.y) > Mathf.Abs(local.z) ? 1 : 2);
            cap.direction = axis;
            cap.radius = radius / scale;
            cap.height = Mathf.Max(local.magnitude, cap.radius * 2f);
            cap.center = local * 0.5f;
            return cap;
        }
    }
}
