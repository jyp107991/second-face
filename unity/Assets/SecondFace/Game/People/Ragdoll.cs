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
        public void OnRebase(Vector3 d) { for (var i = 0; i < _snapshot.Count; i++) { var (t, p, r) = _snapshot[i]; _snapshot[i] = (t, p + d, r); } }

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

        /// <summary>TEMP lying pick 1 (2026-12-26): the person's own shape, part by part, in each bone's own space (their dressed skin's
        /// outermost points), in place of capsules of one thickness for everybody.</summary>
        public static System.Func<Animator, IReadOnlyDictionary<HumanBodyBones, Vector3[]>> PickShapes;
        private IReadOnlyDictionary<HumanBodyBones, Vector3[]> _own;
        private readonly List<Mesh> _hulls = new();

        private void Awake() => _animator = GetComponent<Animator>();
        private void OnDestroy() { foreach (var m in _hulls) if (m != null) Destroy(m); }

        /// <summary>Gives the body to physics, pushed by <paramref name="impulse"/> (N·s) at a point (the nearest part takes it).</summary>
        public void Fall(Vector3 impulse, Vector3 at)
        {
            PoseNow();
            Build();
            if (_parts.Count == 0) return;
            _blendT = -1f;
            var fell = Fallen;
            Fallen = true;
            Others(false);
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

        /// <summary>Back on their feet: under the hips, facing their way, the lying pose blended into the animation.</summary>
        public void StandUp()
        {
            if (!Fallen) return;
            var hips = _parts[0].T;
            // where to stand: the ground under the hips; which way: the hips' forward flattened (face up or down)
            var at = hips.position;
            // (every hit, the nearest that is not this body's own: its colliders are still on here, and the first hit was the pelvis's top, so
            // everyone rose from 24.6 cm over the ground and sank back through the blend, 2026-12-20)
            var hits = Physics.RaycastNonAlloc(at + Vector3.up, Vector3.down, StandHits, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var ground = float.MaxValue;
            for (var i = 0; i < hits; i++)
            {
                var h = StandHits[i];
                if (h.collider == null || h.collider.transform.IsChildOf(transform) || h.distance >= ground) continue;
                ground = h.distance; at = h.point;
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
            _animator.enabled = true;
            _animator.Rebind();
            _animator.Update(0f);
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>()) r.updateWhenOffscreen = false;
            Fallen = false;
            _blendT = 0f;
        }

        private bool _blendSkipped;   // (L4) the blend skipped frames the Animator did not write
        private void LateUpdate()
        {
            if (_blendT < 0f) return;
            _blendT += Time.deltaTime;
            // (L4, ruled 2026-12-04) the bones the Animator did not write this frame (its body out of sight, its transforms' update culled) keep
            // the pose last drawn: corrected again, the correction piled up (Drawn): the blend's time runs on unwritten; the first frame drawn again is at its target (the Animator's pose)
            if (_animator != null && !Drawn.Written(_animator)) { _blendSkipped = true; if (_blendT >= BlendSeconds) { _blendT = -1f; _blendSkipped = false; Others(true); } return; }
            if (_blendSkipped) { _blendSkipped = false; _blendT = Mathf.Max(_blendT, BlendSeconds); }   // (L4) drawn again within the blend: at its target
            var w = Mathf.Clamp01(_blendT / Mathf.Max(0.01f, BlendSeconds));
            w = w * w * (3f - 2f * w);
            // from the lying pose (world) to what the animator just wrote
            foreach (var (t, p, r) in _snapshot)
            {
                if (t == null) continue;
                t.SetPositionAndRotation(Vector3.Lerp(p, t.position, w), Quaternion.Slerp(r, t.rotation, w));
            }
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
            _own = PickShapes?.Invoke(_animator);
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
                if (_own != null) body.maxDepenetrationVelocity = 1f;   // (an arm at one's side touches it: moved off, never thrown off)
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
            // (two parts that are not each other's neighbours and stand in each other as the body is made, thigh and thigh, belly and thigh, never
            // push each other off; off with the colliders, so said again at each fall)
            if (_own != null)
            {
                foreach (var p in _parts) p.Collider.enabled = true;
                Physics.SyncTransforms();
                for (var i = 0; i < _parts.Count; i++)
                    for (var k = i + 1; k < _parts.Count; k++)
                    {
                        Part p = _parts[i], q = _parts[k]; if (p.Up == q.Body || q.Up == p.Body) continue;
                        if (Physics.ComputePenetration(p.Collider, p.T.position, p.T.rotation, q.Collider, q.T.position, q.T.rotation, out _, out _)) Physics.IgnoreCollision(p.Collider, q.Collider, true);
                    }
            }
            foreach (var p in _parts)
            {
                if (p.Up == null) continue;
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

        /// <summary>TEMP lying pick 2: a hand's shape with its fingers as they are when the body falls (closed on what it held, open, half shut): each
        /// finger bone's own points where that bone is now. Made of the open hand alone, the closed fingers stood 2 to 3 cm out of it into the ground.</summary>
        private Vector3[] WithFingers(Transform hand, HumanBodyBones bone, Vector3[] palm)
        {
            var all = new List<Vector3>(palm); var first = bone == HumanBodyBones.LeftHand ? HumanBodyBones.LeftThumbProximal : HumanBodyBones.RightThumbProximal;
            for (var k = 0; k < 15; k++)
                if (_animator.GetBoneTransform(first + k) is { } f && f != null && _own.TryGetValue(first + k, out var own))
                    foreach (var p in own) all.Add(hand.InverseTransformPoint(f.TransformPoint(p)));
            return all.ToArray();
        }

        private Collider Hull(Transform t, Vector3[] skin)
        {
            var m = new Mesh { name = "fall shape", vertices = skin }; var tris = new int[(skin.Length - 2) * 3];   // (any that use every point: only the hull counts)
            for (var i = 0; i + 2 < skin.Length; i++) { tris[i * 3] = i; tris[i * 3 + 1] = i + 1; tris[i * 3 + 2] = i + 2; }
            m.triangles = tris; _hulls.Add(m);
            var c = t.gameObject.AddComponent<MeshCollider>(); c.convex = true; c.sharedMesh = m;
            return c;
        }

        private Collider Collider(Transform t, HumanBodyBones bone, HumanBodyBones child, float radius)
        {
            if (_own != null && _own.TryGetValue(bone, out var skin) && skin.Length >= 8) return Hull(t, bone == HumanBodyBones.LeftHand || bone == HumanBodyBones.RightHand ? WithFingers(t, bone, skin) : skin);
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
