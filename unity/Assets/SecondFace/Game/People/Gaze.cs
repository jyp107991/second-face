using UnityEngine;

namespace SecondFace.Game.People
{
    /// <summary>
    /// Where a person looks (BUILD_PLAN P4.8; docs/PEOPLE_MOTION.md H1-H3). The captured idles carry their subjects' own
    /// gaze (the common idle holds the face 16° up, at the capture studio's ceiling), so the head is drawn level ahead, or
    /// towards <see cref="Target"/> (a conversation partner, the player) when one is given. The look is held within what a
    /// real head does on a still body: at most <see cref="MaxYaw"/> round from the body's front and <see cref="MaxUp"/> /
    /// <see cref="MaxDown"/> up and down (the eyes take a gaze shift up to about 30° before the head joins; further round, a
    /// person turns the body, which the game does for a conversation). The head turns at its own joint after the animation
    /// (<see cref="Look"/>), the neck and the shoulders as the clip has them; Unity's look-at in the base layer's IK pass
    /// turns only the eyes, and the trunk not at all (<see cref="BodyWeight"/>).
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class Gaze : MonoBehaviour
    {
        public Transform Target;
        public float HeadWeight = 0.9f;
        /// <summary>How much of a look the trunk takes (Unity's look-at body weight): none. A standing person's torso takes no
        /// part in a gaze shift under 45° (Sidenmark &amp; Gellersen 2019, 7,600 gaze shifts of 20 people, ACM TOCHI 27(1):4; eyes
        /// and head do it, Cinelli, Patla &amp; Stuart 2007), and every look here is held within <see cref="MaxYaw"/>. At 0.25 the
        /// look-at turned the upper chest 7.4-7.6° on the pelvis for a 20° look (and 5° for one straight ahead, drawing the
        /// idle's raised face level), carrying a broad man's hanging arm across his belly (A1 21.7, 2026-11-18).</summary>
        public float BodyWeight = 0f;
        public float MaxYaw = 20f, MaxUp = 10f, MaxDown = 14f;
        /// <summary>The most the head is let lean to one side (a clip's tilt beyond it is taken out), degrees.</summary>
        public float MaxRoll = 6f;
        /// <summary>The most the head is let turn on the chest (docs/PEOPLE_MOTION.md H2: the eyes take a look up to about
        /// 30° and the head joins beyond 25°; further round, the body turns). A clip's own turn beyond it (an idle that looks
        /// over its shoulder) is taken back to it, degrees.</summary>
        public float MaxNeckYaw = 26f;
        /// <summary>A sighting line the head looks along while a weapon is aimed: a point on it as seen from the head's joint, and
        /// how much of the look it takes (0-1). While a pistol is aimed the fighter gives the line its hands build the sights on
        /// (Fighter's PistolAim, from the eyes to the target) at the aim's own weight: the face looks the way the sights do, with
        /// the head upright (TC 3-22.9 para 6-21: the shooter's observation held to the sector, the head upright), the whole way
        /// at full weight (not <see cref="HeadWeight"/> of it), and held within <see cref="MaxYaw"/>, <see cref="MaxUp"/> and
        /// <see cref="MaxDown"/> like any other look. Before it, the head was drawn level at 0.9 of the way and 10% of the
        /// captured aim's own raised head was left on a face that did not look where the gun did (H1 aim_pistol, 2026-12-19).</summary>
        public Vector3 Sight;
        public float SightWeight;

        private Animator _animator;

        private Transform _head, _chest;
        private Quaternion _faceOff = Quaternion.identity, _chestOff = Quaternion.identity;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            // at rest the face and the chest look along the body's front: the bones' own axes against it
            _head = _animator != null && _animator.isHuman ? _animator.GetBoneTransform(HumanBodyBones.Head) : null;
            _chest = _animator != null && _animator.isHuman
                ? _animator.GetBoneTransform(HumanBodyBones.UpperChest) ?? _animator.GetBoneTransform(HumanBodyBones.Chest) ?? _animator.GetBoneTransform(HumanBodyBones.Spine)
                : null;
            if (_head == null) return;
            // (in the avatar's neutral pose, every muscle at nought: Unity's human reference, by which the gate measures the
            // face (MotionProbe), not the pose the model was saved in: levelled by the saved head's axes, Female_Adult_01's
            // face stood 15.3-16.1° under the horizon in every idle, H1, 2026-11-26)
            if (_animator.avatar == null || !_animator.avatar.isHuman)
            {
                _faceOff = Quaternion.Inverse(_head.rotation) * transform.rotation;
                if (_chest != null) _chestOff = Quaternion.Inverse(_chest.rotation) * transform.rotation;
                return;
            }
            // (where the person stands and how the model was bound left out: Neutral)
            Neutral(_animator, _head, _chest, out _faceOff, out _chestOff);
            if (Bound(_animator, _head, out var level)) _faceOff = level;
        }

        /// <summary>
        /// The face's front as the cast's own bodies were bound: with the face level. By the neutral pose of Unity's reference (<see cref="Neutral"/>) every
        /// head was held some 12 degrees back of that, standing and seated, and the gate, reading by the same zero, called it level (2026-12-29, 12 people,
        /// each head's outline laid on its picture). The line from the ear's tragus to the outer corner of the eye lies 15 degrees over the horizontal in the
        /// bodies' own files (the middle of 78; 10 to 28); in standing people studies' means are 4 to 18 (Singla and Veqar, J Chiropr Med 2017, 16(2):131, table 1);
        /// in the game it stood at some 27. Read off the mesh's bind pose, so it is the same however the body stands when this wakes. The players' old
        /// MakeHuman models, bound otherwise, keep the neutral pose, which agrees with their eyes (PeopleMotionTests).
        /// </summary>
        public static bool Bound(Animator animator, Transform head, out Quaternion faceOff)
        {
            faceOff = Quaternion.identity;
            if (head == null || !head.name.StartsWith("Bip01")) return false;
            SkinnedMeshRenderer body = null; var bone = -1;
            foreach (var r in animator.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (r.sharedMesh == null || (body != null && r.sharedMesh.vertexCount <= body.sharedMesh.vertexCount)) continue;
                var at = System.Array.IndexOf(r.bones, head); if (at < 0) continue;
                body = r; bone = at;
            }
            if (body == null) return false;
            var binds = body.sharedMesh.bindposes; if (bone >= binds.Length) return false;
            // (the head as it was bound, in the person's own frame)
            var bound = Quaternion.Inverse(animator.transform.rotation) * body.transform.rotation * binds[bone].inverse.rotation;
            faceOff = Quaternion.Inverse(bound);
            return true;
        }

        /// <summary>
        /// The face's and the chest's front in their bones' own frames (<paramref name="head"/>'s rotation times
        /// <paramref name="faceOff"/> looks along the body's front): read in the avatar's neutral pose, every muscle at nought,
        /// the body as the model was bound but turned about the vertical to face the person's own front. Read with the person
        /// stood at the world's origin, square to its axes, and every bone put back as it was after: Unity's GetHumanPose gives
        /// the body in the world and SetHumanPose places it from the person's own root, so the round trip on someone standing
        /// away from the origin put their hips that far off again (a townsperson in Shale, 16 km from the origin, had their
        /// pelvis 16 km away and 40 m up; the body's mesh hangs from the pelvis, so it was never in view and, culled, never
        /// animated: ArmsStayOutOfTheBody read their arms "moving" past the skin's range), and on someone turned from the
        /// world's axes it read the face's front off by that turn (137° and 180° read 110° and 154° off). The bound body's own
        /// turn about the vertical is taken out: the player's MakeHuman models are bound facing away from their root (the body
        /// 180° round), so the face's front was the back of the head, read with its pitch the wrong way round and its yaw half a
        /// turn off, and the walking player's head was held twisted 20-33° to alternate sides; the cast's bodies are bound
        /// square in yaw (their bound pitch, 5.4° on the men and 7.6° on the women, is kept: the gate measures the face by it,
        /// MotionProbe). 2026-11-27, docs/MOTION_ROOT_CAUSE.md §17.
        /// </summary>
        public static void Neutral(Animator animator, Transform head, Transform chest, out Quaternion faceOff, out Quaternion chestOff)
        {
            var root = animator.transform;
            var bones = root.GetComponentsInChildren<Transform>(true);
            var at = new Vector3[bones.Length]; var turn = new Quaternion[bones.Length];
            for (var i = 0; i < bones.Length; i++) { at[i] = bones[i].localPosition; turn[i] = bones[i].localRotation; }
            // (a navigation agent on the person is told nothing of it: its own place is kept, and the body put back on it)
            var agent = root.GetComponent<UnityEngine.AI.NavMeshAgent>();
            var syncAt = agent != null && agent.enabled && agent.updatePosition; var syncTurn = agent != null && agent.enabled && agent.updateRotation;
            if (syncAt) agent.updatePosition = false;
            if (syncTurn) agent.updateRotation = false;
            root.GetPositionAndRotation(out var where, out var facing);
            root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var hp = new HumanPoseHandler(animator.avatar, root);
            var pose = new HumanPose();
            hp.GetHumanPose(ref pose);
            for (var i = 0; i < pose.muscles.Length; i++) pose.muscles[i] = 0f;
            var front = pose.bodyRotation * Vector3.forward;
            if (new Vector2(front.x, front.z).sqrMagnitude > 1e-8f)
                pose.bodyRotation = Quaternion.AngleAxis(-Mathf.Atan2(front.x, front.z) * Mathf.Rad2Deg, Vector3.up) * pose.bodyRotation;
            hp.SetHumanPose(ref pose);
            faceOff = Quaternion.Inverse(head.rotation);
            chestOff = chest != null ? Quaternion.Inverse(chest.rotation) : Quaternion.identity;
            hp.Dispose();
            root.SetPositionAndRotation(where, facing);
            for (var i = 0; i < bones.Length; i++) if (bones[i] != root) { bones[i].localPosition = at[i]; bones[i].localRotation = turn[i]; }
            if (syncAt) agent.updatePosition = true;
            if (syncTurn) agent.updateRotation = true;
        }

        /// <summary>The face's front in the head bone's own frame (the head's rotation times this is the face looking along
        /// the body's front in the avatar's neutral pose): read once in Awake (tests compare it).</summary>
        public Quaternion FaceReference => _faceOff;

        /// <summary>After the animation: a head turned on the chest beyond <see cref="MaxNeckYaw"/> is brought back to it
        /// (H2), and one leaning to one side beyond <see cref="MaxRoll"/> is brought upright to it (H3; look-at turns and
        /// nods the head, it does not level it).</summary>
        private void LateUpdate()
        {
            if (_head == null || !enabled) return;
            // (L4, ruled 2026-12-04) the bones the Animator did not write this frame (its body out of sight, its transforms' update culled) keep
            // the pose last drawn: corrected again, the correction piled up (Drawn)
            if (_animator != null && !Drawn.Written(_animator)) return;
            Look();
            if (_chest != null)
            {
                var chest = _chest.rotation * _chestOff;
                var face = Quaternion.Inverse(chest) * (_head.rotation * _faceOff * Vector3.forward);
                var yaw = Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg;
                if (Mathf.Abs(yaw) > MaxNeckYaw)
                    _head.rotation = Quaternion.AngleAxis(-(yaw - Mathf.Sign(yaw) * MaxNeckYaw), chest * Vector3.up) * _head.rotation;
            }
            var q = _head.rotation * _faceOff;
            var right = q * Vector3.right;
            var roll = Mathf.Asin(Mathf.Clamp(Vector3.Dot(right, Vector3.up), -1f, 1f)) * Mathf.Rad2Deg;
            if (Mathf.Abs(roll) <= MaxRoll) return;
            var fix = roll - Mathf.Sign(roll) * MaxRoll;
            // (a turn about the face's forward by +a lifts its right side: lower it by the excess)
            _head.rotation = Quaternion.AngleAxis(-fix, q * Vector3.forward) * _head.rotation;
        }

        /// <summary>Where the face is to look from <paramref name="from"/>: towards <see cref="Target"/>, or level ahead, held
        /// within <see cref="MaxYaw"/> of the body's front and <see cref="MaxUp"/> / <see cref="MaxDown"/>.</summary>
        private Vector3 Aim(Vector3 from, out float reach)
        {
            var front = transform.forward; front.y = 0f;
            front = front.sqrMagnitude > 1e-6f ? front.normalized : Vector3.forward;
            var to = Target != null ? Target.position - from : front;
            reach = Target != null ? Mathf.Max(1.5f, to.magnitude) : 4f;
            // (an aimed weapon's sighting line, by its weight: Sight)
            var s = Mathf.Clamp01(SightWeight); var sight = Sight - from;
            if (s > 0f && sight.sqrMagnitude > 1e-4f)
            {
                to = Vector3.Slerp(to.normalized, sight.normalized, s);
                reach = Mathf.Lerp(reach, Mathf.Max(1.5f, sight.magnitude), s);
            }
            var flat = new Vector3(to.x, 0f, to.z);
            var yaw = flat.sqrMagnitude > 1e-6f ? Vector3.SignedAngle(front, flat, Vector3.up) : 0f;
            var pitch = Mathf.Atan2(to.y, Mathf.Max(flat.magnitude, 1e-4f)) * Mathf.Rad2Deg;
            yaw = Mathf.Clamp(yaw, -MaxYaw, MaxYaw);
            pitch = Mathf.Clamp(pitch, -MaxDown, MaxUp);
            var dir = Quaternion.AngleAxis(yaw, Vector3.up) * front;
            return dir * Mathf.Cos(pitch * Mathf.Deg2Rad) + Vector3.up * Mathf.Sin(pitch * Mathf.Deg2Rad);
        }

        /// <summary>
        /// The head turned towards <see cref="Aim"/> at its own joint, by <see cref="HeadWeight"/> of the way (the whole way along an
        /// aimed weapon's sighting line, by its weight: <see cref="Sight"/>): round the
        /// vertical, then up or down about the face's level right. The neck is left as the clip has it: on the Rocketbox
        /// (3ds Max Biped) skeleton both clavicles hang from the neck, so Unity's look-at, which gives the neck a share of the
        /// head's turn, carried both shoulders round on a still chest (the line between the shoulders 7.1° -> 16.4° for a look
        /// held at 20°, the chest unmoved; the right arm swung back behind the flank and was turned out 5°: A1 18.2 -> 22.8 on
        /// cap_Police_Male_01n and cap_Security_Male_01n, 2026-11-26). A real head's axial turn is made mostly at C1-C2, and
        /// the shoulders ride on the thorax, not on the cervical spine.
        /// </summary>
        private void Look()
        {
            var dir = Aim(_head.position, out _);
            var w = Mathf.Lerp(HeadWeight, 1f, Mathf.Clamp01(SightWeight));
            var face = _head.rotation * _faceOff * Vector3.forward;
            var fFlat = new Vector3(face.x, 0f, face.z); var dFlat = new Vector3(dir.x, 0f, dir.z);
            if (fFlat.sqrMagnitude > 1e-6f && dFlat.sqrMagnitude > 1e-6f)
                _head.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(fFlat, dFlat, Vector3.up) * w, Vector3.up) * _head.rotation;
            face = _head.rotation * _faceOff * Vector3.forward;
            var right = Vector3.Cross(Vector3.up, face);
            if (right.sqrMagnitude < 1e-6f) return;
            var up = Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) - Mathf.Asin(Mathf.Clamp(face.y, -1f, 1f));
            // (a turn about the face's right by +a tips it down: up by -a)
            _head.rotation = Quaternion.AngleAxis(-up * Mathf.Rad2Deg * w, right.normalized) * _head.rotation;
        }

        private void OnAnimatorIK(int layer)
        {
            if (layer != 0 || _animator == null) return;
            var head = _animator.GetBoneTransform(HumanBodyBones.Head);
            if (head == null) return;
            var dir = Aim(head.position, out var reach);
            // (the eyes only, and the trunk by BodyWeight: the head is turned in LateUpdate, Look)
            _animator.SetLookAtWeight(1f, BodyWeight, 0f, 1f, 0f);
            _animator.SetLookAtPosition(head.position + dir * reach);
        }
    }
}
