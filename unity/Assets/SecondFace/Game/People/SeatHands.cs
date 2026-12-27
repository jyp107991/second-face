using System.Collections.Generic;
using SecondFace.Game.Fighting;
using UnityEngine;

namespace SecondFace.Game.People
{
    /// <summary>
    /// The hands of somebody who sits on a chair or a stool lie on their own thighs (docs/qa/picks/seat3.txt). The sit's recording laid its actor's
    /// hands on its actor's thighs; on another body the thigh lies higher (the hand is in it: the arms' clearance lifts it out) or lower (the hand
    /// hangs over it: nothing brought it down). Here a hand that the recording holds over a thigh, no more than <see cref="Most"/> above it, is let down
    /// until it touches, its palm turned to the thigh's slope, the elbow in its own plane. How far is the least it hung over the last seconds, so
    /// that a hand the recording lifts still lifts. After the hands' pose (5), before the arms' clearance (9, 10), which keeps it out of the thigh.
    /// </summary>
    [DefaultExecutionOrder(6)]
    public sealed class SeatHands : MonoBehaviour
    {
        /// <summary>The most a hand is let down (m); its speed (m/s); how far off the thigh it is let down to (m: the clearance's own margin); the palm's largest turn (degrees).</summary>
        public const float Most = 0.12f, Speed = 0.12f, Air = 0.003f, Tilt = 30f;
        /// <summary>The seconds looked back over for the least it hung, in <see cref="Slots"/> parts.</summary>
        public const float Window = 4f; private const int Slots = 16;
        private const float Near = 0.025f, CellSize = 0.025f;

        private sealed class Side
        {
            public Transform Upper, Lower, Hand, Index, Little; public BodySkin.Part Part;
            public float Down; public Vector3 Slope; public readonly float[] Least = new float[Slots];
        }

        private Animator _a; private BodySkin _skin; private readonly Side[] _sides = { new(), new() };
        private float _slotTime; private int _slot; private bool _was;
        private readonly Dictionary<Vector2Int, int> _head = new(); private int[] _next = new int[0];

        /// <summary>How far each hand is let down this frame (m; tests read it).</summary>
        public Vector2 Down => new(_sides[0].Down, _sides[1].Down);

        private void Awake() => Bind();

        /// <summary>Finds the bones and the skin again (after a body is dressed or rebuilt).</summary>
        public void Bind()
        {
            _a = GetComponent<Animator>(); _skin = GetComponent<BodySkin>(); _was = false;
            if (_a == null || !_a.isHuman) return;
            for (var s = 0; s < 2; s++)
            {
                var o = _sides[s]; var l = s == 0;
                o.Upper = _a.GetBoneTransform(l ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm); o.Lower = _a.GetBoneTransform(l ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                o.Hand = _a.GetBoneTransform(l ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                o.Index = _a.GetBoneTransform(l ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal); o.Little = _a.GetBoneTransform(l ? HumanBodyBones.LeftLittleProximal : HumanBodyBones.RightLittleProximal);
                if (o.Little == null) o.Little = _a.GetBoneTransform(l ? HumanBodyBones.LeftRingProximal : HumanBodyBones.RightRingProximal);
                o.Part = l ? BodySkin.Part.HandL : BodySkin.Part.HandR;
            }
        }

        /// <summary>On a chair or a stool, or on the way onto one (the ground's sit rests a hand on a raised knee: not this rule's).</summary>
        private static bool OnSeat(AnimatorStateInfo s) => s.IsTag(SeatTurn.Tag) && !s.IsName("sit_ground");

        private void LateUpdate()
        {
            if (_a == null || !_a.isActiveAndEnabled || _skin == null || !_skin.Ready || _sides[0].Hand == null || _sides[1].Hand == null) return;
            var seated = _a.IsInTransition(0) ? OnSeat(_a.GetNextAnimatorStateInfo(0)) : OnSeat(_a.GetCurrentAnimatorStateInfo(0));
            if (!seated && _sides[0].Down <= 0f && _sides[1].Down <= 0f) { _was = false; return; }
            if (!Drawn.Written(_a)) return;   // (as every pass that corrects the pose: bones not written this frame keep the last one's, corrected already)
            var dt = Time.deltaTime > 0f ? Time.deltaTime : Time.unscaledDeltaTime;
            if (!_was) { _was = true; _slot = 0; _slotTime = 0f; foreach (var o in _sides) { o.Down = 0f; o.Slope = Vector3.up; for (var i = 0; i < Slots; i++) o.Least[i] = float.MaxValue; } }
            _slotTime += dt;
            if (_slotTime >= Window / Slots) { _slotTime = 0f; _slot = (_slot + 1) % Slots; foreach (var o in _sides) o.Least[_slot] = float.MaxValue; }
            _skin.Pose(); File();
            foreach (var o in _sides) Lay(o, seated, dt);
        }

        private static Vector2Int CellOf(Vector3 p) => new(Mathf.FloorToInt(p.x / CellSize), Mathf.FloorToInt(p.z / CellSize));

        /// <summary>The thighs' upper sides, by cell of the ground plane.</summary>
        private void File()
        {
            _head.Clear(); int from = _skin.Begin(BodySkin.Part.ThighL), to = _skin.End(BodySkin.Part.ThighR);
            if (_next.Length < to) _next = new int[to];
            for (var i = from; i < to; i++)
            {
                if (_skin.N[i].y < 0.3f) continue;
                var c = CellOf(_skin.P[i]); _next[i] = _head.TryGetValue(c, out var h) ? h : -1; _head[c] = i;
            }
        }

        /// <summary>The thigh under a point: how high its upper side is there, and which way it faces; none within <see cref="Near"/>: false.</summary>
        private bool Under(Vector3 p, out float height, out Vector3 normal)
        {
            var c = CellOf(p); var best = Near * Near; var at = -1; height = 0f; normal = Vector3.up;
            for (var x = -1; x <= 1; x++)
                for (var z = -1; z <= 1; z++)
                    if (_head.TryGetValue(new Vector2Int(c.x + x, c.y + z), out var i))
                        for (; i >= 0; i = _next[i])
                        {
                            var q = _skin.P[i]; float dx = q.x - p.x, dz = q.z - p.z, d = dx * dx + dz * dz;
                            if (d < best) { best = d; at = i; }
                        }
            if (at < 0) return false;
            var n = _skin.N[at]; var b = _skin.P[at];
            height = b.y - (n.x * (p.x - b.x) + n.z * (p.z - b.z)) / n.y; normal = n;
            return true;
        }

        private void Lay(Side o, bool seated, float dt)
        {
            var wrist = o.Hand.position;
            // the palm turned to the slope it is let down onto, by as much as it is let down
            var turn = Quaternion.identity; var share = Mathf.Clamp01(o.Down / 0.03f);
            if (share > 0f && o.Index != null && o.Little != null)
            {
                var out_ = Vector3.Cross(o.Index.position - wrist, o.Little.position - wrist); if (out_.y < 0f) out_ = -out_;   // (the hand's back)
                turn = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(out_, o.Slope), Tilt * share);
            }
            // how far it hangs over the thigh, so turned
            int from = _skin.Begin(o.Part), to = _skin.End(o.Part), over = 0; var gap = float.MaxValue; var slope = Vector3.zero;
            for (var i = from; i < to; i++)
            {
                var p = wrist + turn * (_skin.P[i] - wrist);
                if (!Under(p, out var y, out var n)) continue;
                over++; slope += n; gap = Mathf.Min(gap, p.y - y);
            }
            var laid = seated && over * 2 > to - from && gap <= Most;   // (most of the hand is over a thigh, and near it)
            var most = 0f;
            if (laid)
            {
                o.Slope = Vector3.Slerp(o.Slope, slope.normalized, 1f - Mathf.Exp(-dt / 0.25f)).normalized;
                o.Least[_slot] = Mathf.Min(o.Least[_slot], gap - Air);
                most = float.MaxValue; foreach (var l in o.Least) most = Mathf.Min(most, l);
                most = Mathf.Clamp(most, 0f, Most);
            }
            o.Down = Mathf.MoveTowards(o.Down, most, Speed * dt);
            if (laid) o.Down = Mathf.Min(o.Down, Mathf.Max(0f, gap - Air));
            if (o.Down <= 0f) return;
            var hold = turn * o.Hand.rotation; var target = wrist + Vector3.down * o.Down;
            TwoBone.Solve(o.Upper, o.Lower, o.Hand, target, 1f, TwoBone.OwnBend(o.Upper, o.Lower, o.Hand, target));
            o.Hand.rotation = hold;
        }
    }
}
