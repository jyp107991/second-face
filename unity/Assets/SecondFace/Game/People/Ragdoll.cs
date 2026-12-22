using System.Collections.Generic;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.AI;

namespace SecondFace.Game.People
{
    /// <summary>
    /// A person's ragdoll (BUILD_PLAN P4 step 5): built on the first fall from the Humanoid avatar's bones (eleven
    /// bodies: hips, spine, chest, head, upper and lower arms and legs; ~70 kg shared like a body's; character joints with
    /// limits a body allows), so the many who never fall carry no physics. <see cref="Fall"/> hands the body to physics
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
            public Rigidbody Body;
            public Collider Collider;
        }

        private Animator _animator;
        private readonly List<Part> _parts = new();
        private bool _built;
        private readonly List<(Transform t, Vector3 p, Quaternion r)> _snapshot = new();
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
            _blendT = -1f;
            Fallen = true;
            Others(false);
            _animator.enabled = false;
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
            if (RiseDump.On) RiseDump.Fell(this);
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
            var riseRoot0 = transform.position; var riseRot0 = transform.rotation;   // TEMP rise3
            var forward = Vector3.ProjectOnPlane(hips.forward, Vector3.up);
            if (forward.sqrMagnitude < 1e-4f) forward = Vector3.ProjectOnPlane(-hips.up, Vector3.up);
            _snapshot.Clear();
            foreach (var t in hips.GetComponentsInChildren<Transform>()) _snapshot.Add((t, t.position, t.rotation));
            if (RiseDump.On) RiseDump.Stand(this, _snapshot, hips.position, at, riseRoot0, riseRot0);
            foreach (var p in _parts) { p.Body.isKinematic = true; p.Body.interpolation = RigidbodyInterpolation.None; p.Collider.enabled = false; }   // (Build) at rest it writes nothing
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
            if (RiseDump.On) RiseDump.Blend(this, _snapshot, _blendT, w, false);
            foreach (var (t, p, r) in _snapshot)
            {
                if (t == null) continue;
                t.SetPositionAndRotation(Vector3.Lerp(p, t.position, w), Quaternion.Slerp(r, t.rotation, w));
            }
            if (RiseDump.On) RiseDump.Blend(this, _snapshot, _blendT, w, true);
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
        };

        /// <summary>Twist (low, high) and swing (1, 2) limits by bone, degrees.</summary>
        private static (float lo, float hi, float s1, float s2) Limits(HumanBodyBones b) => b switch
        {
            HumanBodyBones.Spine or HumanBodyBones.Chest => (-20f, 20f, 20f, 10f),
            HumanBodyBones.Head => (-40f, 25f, 30f, 20f),
            HumanBodyBones.LeftUpperArm or HumanBodyBones.RightUpperArm => (-70f, 10f, 60f, 30f),
            HumanBodyBones.LeftLowerArm or HumanBodyBones.RightLowerArm => (-90f, 0f, 5f, 5f),
            HumanBodyBones.LeftUpperLeg or HumanBodyBones.RightUpperLeg => (-20f, 70f, 30f, 20f),
            HumanBodyBones.LeftLowerLeg or HumanBodyBones.RightLowerLeg => (-80f, 0f, 5f, 5f),
            _ => (-20f, 20f, 20f, 20f),
        };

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
                var c = Collider(t, bone, child, radius);
                c.enabled = false;
                _parts.Add(new Part { Bone = bone, T = t, Body = body, Collider = c });
            }
            // each part hangs from the nearest part above it in the skeleton (an avatar without a chest bone joins the
            // arms and head to the spine)
            foreach (var part in _parts)
            {
                if (part.Bone == HumanBodyBones.Hips) continue;
                Rigidbody up = null;
                for (var a = part.T.parent; a != null && up == null; a = a.parent)
                    foreach (var q in _parts) if (q.T == a) { up = q.Body; break; }
                if (up == null) continue;
                var child = HumanBodyBones.LastBone;
                foreach (var l in Layout) if (l.bone == part.Bone) child = l.child;
                var j = part.T.gameObject.AddComponent<CharacterJoint>();
                j.connectedBody = up;
                j.enablePreprocessing = false;
                var along = Along(part.T, child);
                j.axis = along;
                var swing = Vector3.Cross(along, part.T.InverseTransformDirection(transform.right));
                if (swing.sqrMagnitude < 1e-3f) swing = Vector3.Cross(along, part.T.InverseTransformDirection(transform.forward));
                j.swingAxis = swing.normalized;
                var (lo, hi, s1, s2) = Limits(part.Bone);
                j.lowTwistLimit = new SoftJointLimit { limit = lo };
                j.highTwistLimit = new SoftJointLimit { limit = hi };
                j.swing1Limit = new SoftJointLimit { limit = s1 };
                j.swing2Limit = new SoftJointLimit { limit = s2 };
            }
        }

        /// <summary>The bone's direction to its child in its own space (down the limb), or its local up for the ends.</summary>
        private Vector3 Along(Transform t, HumanBodyBones child)
        {
            var c = child != HumanBodyBones.LastBone ? _animator.GetBoneTransform(child) : null;
            if (c == null) return t.InverseTransformDirection(Vector3.up).normalized;
            return t.InverseTransformPoint(c.position).normalized;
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
            var cap = t.gameObject.AddComponent<CapsuleCollider>();
            var axis = Mathf.Abs(local.x) > Mathf.Abs(local.y) ? (Mathf.Abs(local.x) > Mathf.Abs(local.z) ? 0 : 2) : (Mathf.Abs(local.y) > Mathf.Abs(local.z) ? 1 : 2);
            cap.direction = axis;
            cap.radius = radius / scale;
            cap.height = Mathf.Max(local.magnitude, cap.radius * 2f);
            cap.center = local * 0.5f;
            return cap;
        }
    }

    /// <summary>TEMP rise (m3feet 2026-12-22; never committed, put back by the chain): the get-up's dump. RiseDump.On only. Records, each: tag (4 ASCII
    /// bytes), frame (int), round (int), person (string), length (int), payload; gzip. FELL, LIES (the drawn bones, every 6th frame of the
    /// lying pose), STND (StandUp), BLN0/BLN1 (the clip's pose the blend reads / the pose it leaves), CLIN/CLOT (ArmClearance's inputs as the
    /// job gets them / what it leaves, with its stages), SKIP (a frame the clearance did not take, and why), TAIL (the bones as drawn).
    /// Reads transforms and the clearance's arrays; writes nothing the game reads.</summary>
    public static class RiseDump
    {
        public static bool On;         // (set by the TEMP tests alone, while they run)
        public static readonly bool StandFix = true;   // (batch 2's own rule; the dump's STND record says so)
        public const int Window = 54;   // (frames from StandUp: 0.9 s, past the blend's 0.7 s)
        public static int Round;
        private static System.IO.Stream _file;
        private static System.IO.BinaryWriter _w;
        private static readonly System.IO.MemoryStream Buf = new();
        private static readonly System.IO.BinaryWriter B = new(Buf);
        private static readonly Dictionary<string, int> Until = new();
        private static readonly List<(string Who, Ragdoll Rag, SkinnedMeshRenderer Body, ArmClearance Clear)> People = new();
        private struct Tail_ { }

        public static string Who(Transform t)
        {
            for (; t != null; t = t.parent) if (t.name.StartsWith("gate_")) return t.name.Substring(5);
            return "?";
        }
        public static bool In(string who) => On && _w != null && Until.TryGetValue(who, out var f) && Time.frameCount <= f;

        public static void Begin(string path)
        {
            if (!On || _w != null) return;
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            _file = new System.IO.Compression.GZipStream(System.IO.File.Create(path), System.IO.Compression.CompressionLevel.Fastest);
            _w = new System.IO.BinaryWriter(_file);
            _w.Write(new[] { (byte)'R', (byte)'I', (byte)'S', (byte)'1' });
            Until.Clear(); People.Clear();
            Hook(true);
        }
        public static void End()
        {
            if (_w == null) return;
            Hook(false);
            _w.Flush(); _file.Dispose(); _w = null; _file = null;
        }
        public static System.IO.BinaryWriter Rec() { Buf.SetLength(0); return B; }
        public static void Put(string tag, string who)
        {
            B.Flush();
            for (var i = 0; i < 4; i++) _w.Write((byte)tag[i]);
            _w.Write(Time.frameCount); _w.Write(Round); _w.Write(who); _w.Write((int)Buf.Length);
            _w.Write(Buf.GetBuffer(), 0, (int)Buf.Length);
        }
        public static void V(System.IO.BinaryWriter b, Vector3 v) { b.Write(v.x); b.Write(v.y); b.Write(v.z); }
        public static void Q(System.IO.BinaryWriter b, Quaternion q) { b.Write(q.x); b.Write(q.y); b.Write(q.z); b.Write(q.w); }
        // (the bones the blend's record names: the body's own, no fingers, no face, no ends)
        private static bool Named(Transform t) => t != null && t.name.StartsWith("Bip01") && !t.name.Contains("Finger") && !t.name.Contains("Nub")
            && !t.name.Contains("Jaw") && !t.name.Contains("Eye") && !t.name.Contains("Lip") && !t.name.Contains("Brow") && !t.name.Contains("Cheek")
            && !t.name.Contains("Mouth") && !t.name.Contains("Tongue") && !t.name.Contains("Nose") && !t.name.Contains("Masseter") && !t.name.Contains("Caninus");

        public static void Fell(Ragdoll r)
        {
            if (_w == null) return;
            var who = Who(r.transform);
            if (!People.Exists(p => p.Rag == r))
            {
                SkinnedMeshRenderer body = null;
                foreach (var s in r.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if (!s.name.StartsWith("layer_") && s.sharedMesh != null && (body == null || s.sharedMesh.vertexCount > body.sharedMesh.vertexCount)) body = s;
                var skin = r.GetComponent<BodySkin>();
                if (skin != null && skin.Body != null) body = skin.Body;
                People.Add((who, r, body, r.GetComponent<ArmClearance>()));
                var b0 = Rec();
                var bones = body != null ? body.bones : new Transform[0];
                b0.Write(bones.Length);
                foreach (var t in bones) b0.Write(t != null ? t.name : "");
                Put("BONE", who);
            }
            var b = Rec();
            V(b, r.transform.position); Q(b, r.transform.rotation);
            Put("FELL", who);
        }

        public static void Stand(Ragdoll r, List<(Transform t, Vector3 p, Quaternion r)> snap, Vector3 hips, Vector3 at, Vector3 root0, Quaternion rot0)
        {
            if (_w == null) return;
            var who = Who(r.transform);
            Until[who] = Time.frameCount + Window;
            var b = Rec();
            V(b, hips); V(b, at); V(b, root0); Q(b, rot0); b.Write(StandFix);
            var hits = Physics.RaycastAll(hips + Vector3.up, Vector3.down, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
            b.Write(hits.Length);
            foreach (var h in hits) { b.Write(h.collider.name); b.Write(h.collider.transform.IsChildOf(r.transform)); b.Write(h.point.y); }
            b.Write(snap.Count);
            foreach (var (t, p, q) in snap) { b.Write(t != null ? t.name : ""); b.Write(Named(t)); V(b, p); Q(b, q); }
            Put("STND", who);
        }

        public static void Blend(Ragdoll r, List<(Transform t, Vector3 p, Quaternion r)> snap, float blendT, float w, bool after)
        {
            var who = Who(r.transform);
            if (!In(who)) return;
            var b = Rec();
            b.Write(blendT); b.Write(w); V(b, r.transform.position); Q(b, r.transform.rotation);
            var n = 0; foreach (var (t, _, _) in snap) if (Named(t)) n++;
            b.Write(n);
            foreach (var (t, _, _) in snap) if (Named(t)) { V(b, t.position); Q(b, t.rotation); }   // (in STND's order of the named)
            Put(after ? "BLN1" : "BLN0", who);
        }

        private static void Tails()
        {
            if (_w == null) return;
            foreach (var (who, rag, body, clear) in People)
            {
                if (rag == null || body == null) continue;
                var lies = rag.Fallen;
                if (lies ? Time.frameCount % 6 != 0 : !In(who)) continue;
                var b = Rec();
                V(b, rag.transform.position); Q(b, rag.transform.rotation);
                b.Write(clear != null && clear.isActiveAndEnabled); b.Write(clear != null && clear.Holding);
                var ground = Physics.Raycast(rag.transform.position + Vector3.up * 3f, Vector3.down, out var h, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && !h.collider.transform.IsChildOf(rag.transform) ? h.point.y : float.NaN;
                b.Write(ground);
                var bones = body.bones;
                b.Write(bones.Length);
                foreach (var t in bones)
                {
                    var m = t != null ? t.localToWorldMatrix : Matrix4x4.identity;
                    for (var c = 0; c < 4; c++) for (var k = 0; k < 3; k++) b.Write(m[k, c]);
                }
                Put(lies ? "LIES" : "TAIL", who);
            }
        }

        private static void Hook(bool on)
        {
            var loop = UnityEngine.LowLevel.PlayerLoop.GetCurrentPlayerLoop();
            for (var i = 0; i < loop.subSystemList.Length; i++)
            {
                if (loop.subSystemList[i].type != typeof(UnityEngine.PlayerLoop.PostLateUpdate)) continue;
                var l = new List<UnityEngine.LowLevel.PlayerLoopSystem>(loop.subSystemList[i].subSystemList ?? new UnityEngine.LowLevel.PlayerLoopSystem[0]);
                l.RemoveAll(s => s.type == typeof(Tail_));
                if (on) l.Insert(0, new UnityEngine.LowLevel.PlayerLoopSystem { type = typeof(Tail_), updateDelegate = Tails });
                loop.subSystemList[i].subSystemList = l.ToArray();
            }
            UnityEngine.LowLevel.PlayerLoop.SetPlayerLoop(loop);
        }
    }
}
