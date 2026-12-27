using SecondFace.Game.Fighting;
using SecondFace.Game.World;
using UnityEngine;

namespace SecondFace.Game.People
{
    /// <summary>
    /// A body getting up from the ground keeps its arms and legs over it (docs/qa/picks/getup2.txt). A recording of someone getting up is made
    /// on its actor: on another body, and on the way into it from however the person fell, an elbow or a hand went through the ground, by a
    /// quarter of a metre in one fall of four. The elbow is lifted by the shoulder, the hand by bending the elbow, the fingers by the wrist;
    /// a leg the same while the lying pose goes over. What is over the ground is left as it is, so nothing jumps where it begins or ends.
    /// From <see cref="Ragdoll.StandUp"/> until the hips are up; after the arms' clearance (10), before the fighter's own place (30).
    /// TEMP get-up pick 5 (docs/qa/picks/getup5.txt), <see cref="PickFirst"/>: before the arms' clearance (<see cref="OverGroundFirst"/>, 7), which then takes the lifted arms out of the body, and
    /// after it again for what it pushed under the ground. Lifted after it alone, an arm went back into the body it had just been taken out of (18 of the 19 falls that failed for it).
    /// </summary>
    [DefaultExecutionOrder(12)]
    [RequireComponent(typeof(Animator))]
    public sealed class OverGround : MonoBehaviour, WorldOrigin.IRebase
    {
        /// <summary>How far a joint's middle stays over the ground (m): what lies round it on a body.</summary>
        public const float Elbow = 0.045f, Wrist = 0.03f, Finger = 0.012f, Knee = 0.055f, Ankle = 0.05f, Toe = 0.015f;
        /// <summary>The same for the trunk: the shoulder's joint, the neck's, the head's (the foot of the skull) and the hips' middle; each less than what the fallen body's own shape keeps it at, so nothing lifts a body that lies.</summary>
        public const float Shoulder = 0.045f, Neck = 0.065f, Skull = 0.05f, Hip = 0.08f;
        /// <summary>TEMP get-up pick 3 (docs/qa/picks/getup3.txt): the trunk is kept over the ground too.</summary>
        public static bool PickTrunk;
        /// <summary>TEMP get-up pick 5: over the ground before the arms' clearance too.</summary>
        public static bool PickFirst;
        /// <summary>TEMP get-up pick 6 (docs/qa/picks/getup6.txt): the arms' clearance is told of the ground (<see cref="ArmClearance.Ground"/>).</summary>
        public static bool PickTold;
        public Vector3 GroundAt => _at; public Vector3 GroundUp => _up;
        /// <summary>The furthest an elbow, a hand or a finger was lifted after the arms' clearance since the body began to rise (m).</summary>
        public float LiftedAfter { get; private set; }
        private bool _movedFirst;
        private Animator _a; private Ragdoll _rag; private Transform[] _arms, _legs; private Transform _hips, _lean, _neck, _skull;
        private Vector3 _at, _up = Vector3.up; private bool _moved; private float _since;

        public void OnRebase(Vector3 d) => _at += d;

        /// <summary>The ground under the body: a point of it and its way up (a steep face is taken as flat).</summary>
        public void Begin(Vector3 at, Vector3 up)
        {
            if (_a == null)
            {
                _a = GetComponent<Animator>(); _rag = GetComponent<Ragdoll>(); _hips = _a.GetBoneTransform(HumanBodyBones.Hips);
                Transform B(HumanBodyBones b) => _a.GetBoneTransform(b);
                _arms = new[] { B(HumanBodyBones.LeftUpperArm), B(HumanBodyBones.LeftLowerArm), B(HumanBodyBones.LeftHand), B(HumanBodyBones.LeftMiddleDistal), B(HumanBodyBones.RightUpperArm), B(HumanBodyBones.RightLowerArm), B(HumanBodyBones.RightHand), B(HumanBodyBones.RightMiddleDistal) };
                _legs = new[] { B(HumanBodyBones.LeftUpperLeg), B(HumanBodyBones.LeftLowerLeg), B(HumanBodyBones.LeftFoot), B(HumanBodyBones.LeftToes), B(HumanBodyBones.RightUpperLeg), B(HumanBodyBones.RightLowerLeg), B(HumanBodyBones.RightFoot), B(HumanBodyBones.RightToes) };
            }
            if (_lean == null)
            {
                // (the trunk's first bone above the legs: Biped's thighs hang from its Spine, and turning that would swing them)
                var thigh = _a.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                foreach (var b in new[] { HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest }) { var t = _a.GetBoneTransform(b); if (t != null && (thigh == null || !thigh.IsChildOf(t))) { _lean = t; break; } }
                _neck = _a.GetBoneTransform(HumanBodyBones.Neck); _skull = _a.GetBoneTransform(HumanBodyBones.Head);
            }
            _at = at; _up = up.y > 0.7f ? up.normalized : Vector3.up; _since = 0f; enabled = true; _movedFirst = false; LiftedAfter = 0f;
            if (PickTold && TryGetComponent<ArmClearance>(out var told)) told.Ground = this;
            if (PickFirst && GetComponent<OverGroundFirst>() == null) gameObject.AddComponent<OverGroundFirst>().Of = this;
        }

        private float Over(Vector3 p) => Vector3.Dot(p - _at, _up);

        /// <summary>A way of a bone of <paramref name="length"/> from <paramref name="from"/> whose end stays <paramref name="least"/> over the ground: the way itself, or lifted to it.</summary>
        public Vector3 Above(Vector3 from, Vector3 way, float length, float least)
        {
            if (length < 1e-4f) return way;
            var s = Mathf.Clamp((least - Over(from)) / length, -1f, 1f); var h = Vector3.Dot(way, _up);
            if (h >= s) return way;
            var flat = way - _up * h; if (flat.sqrMagnitude < 1e-6f) return way;
            return flat.normalized * Mathf.Sqrt(Mathf.Max(0f, 1f - s * s)) + _up * s;
        }

        private void Lift(Transform bone, Transform end, float least)
        {
            if (Over(end.position) >= least) return;
            var d = end.position - bone.position; var length = d.magnitude; if (length < 1e-4f) return;
            bone.rotation = Quaternion.FromToRotation(d, Above(bone.position, d / length, length, least)) * bone.rotation; _moved = true;
        }

        private void Limb(Transform[] l, int i, float mid, float end, float tip)
        {
            Transform a = l[i], b = l[i + 1], c = l[i + 2], t = l[i + 3]; if (a == null || b == null || c == null) return;
            Lift(a, b, mid);
            var h = Over(c.position);
            if (h < end)
            {
                var turn = c.rotation; _moved = true;
                TwoBone.Solve(a, b, c, c.position + _up * (end - h), 1f, b.position + _up * 0.1f);
                Lift(a, b, mid); Lift(b, c, end);
                c.rotation = turn;
            }
            if (t != null) Lift(c, t, tip);
        }

        /// <summary>The trunk over the ground: the hips lifted by what they lack, then the back bent up from the waist until the neck and both shoulders are clear, then the neck until the head is.
        /// The hips' turn goes over by its share a frame and carried the chest and the shoulders with it through the ground (a woman getting up from her front: neck and both upper arms gone for half a second).</summary>
        private void Trunk()
        {
            if (_hips != null) { var lack = Hip - Over(_hips.position); if (lack > 0f) { _hips.position += _up * lack; _moved = true; } }
            if (_lean == null) return;
            for (var pass = 0; pass < 2; pass++)
            {
                if (_neck != null) Lift(_lean, _neck, Neck);
                for (var i = 0; i < 8; i += 4) if (_arms[i] != null) Lift(_lean, _arms[i], Shoulder);
            }
            if (_neck != null && _skull != null) Lift(_neck, _skull, Skull);
        }

        /// <summary>The limbs over the ground, as the pose stands now.</summary>
        public void Keep()
        {
            _moved = false;
            if (PickTrunk) Trunk();
            for (var i = 0; i < 8; i += 4) Limb(_arms, i, Elbow, Wrist, Finger);
            if (_rag != null && _rag.Blending) for (var i = 0; i < 8; i += 4) Limb(_legs, i, Knee, Ankle, Toe);
        }

        /// <summary>The first pass: as the pose stands before the arms' clearance.</summary>
        internal void First() { Keep(); _movedFirst = _moved; }

        private void LateUpdate()
        {
            for (var i = 0; i < 8; i += 4)
            {
                if (_arms[i + 1] != null) LiftedAfter = Mathf.Max(LiftedAfter, Elbow - Over(_arms[i + 1].position));
                if (_arms[i + 2] != null) LiftedAfter = Mathf.Max(LiftedAfter, Wrist - Over(_arms[i + 2].position));
                if (_arms[i + 3] != null) LiftedAfter = Mathf.Max(LiftedAfter, Finger - Over(_arms[i + 3].position));
            }
            Keep(); _moved |= _movedFirst; _movedFirst = false; _since += Time.deltaTime;
            // (up: the hips at four fifths of their standing height and nothing left to lift)
            if (!_moved && (_rag == null || !_rag.Blending) && (_hips == null || Over(_hips.position) > 0.8f * _a.humanScale || _since > 14f)) enabled = false;
        }
    }
}
