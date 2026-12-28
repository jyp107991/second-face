using SecondFace.Core.World;
using SecondFace.Game.Fighting;
using SecondFace.Game.People;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// Somebody seated is fitted to the seat they sit on (V199). The two captures were made on a seat of their own, and the retarget brings each
    /// skeleton to its own height: read on all 79 (docs/qa/picks/sitrec1.txt), the pelvis stood 42 to 56 cm over the floor on every seat alike, the
    /// soles up to 9 cm under it, and on a chair of 48 cm a man sat 13 cm down in the wood. Here the pelvis is put over the seat's own middle at its
    /// own height, a foot that rests is set on the floor where the capture has it, the leg solved to it, and a leg laid over the other goes with the
    /// thigh it lies on. After the seat's turn (<see cref="SeatTurn"/>), before the head, the hands and the arms' clearance; eased by the crossfade
    /// into the sit and out of it. Sitting on the ground has no seat and is left alone.
    /// </summary>
    [DefaultExecutionOrder(-29)]
    public sealed class SeatFit : MonoBehaviour
    {
        /// <summary>The pelvis bone over this body's seat (m; Core <see cref="Sitting.PelvisOf"/>).</summary>
        public float Pelvis = Sitting.Pelvis;
        /// <summary>A foot whose sole is within this of the other's lowest point rests on the floor (m); the one of a crossed leg hangs 35 cm over it.</summary>
        public const float Rests = 0.12f;

        /// <summary>The seat's height over the floor (m; 0: no seat), and where the pelvis goes along the body's own front (m, from the body's place).</summary>
        public float Top, Along;

        private Animator _a;
        private Transform _hips, _upL, _upR, _loL, _loR, _footL, _footR, _toeL, _toeR;
        private BodySkin _skin; private SoleSkin _whole;

        /// <summary>From now on this body sits on a seat of this height (0: on none, on the ground).</summary>
        public static void On(Animator a, float top, float along)
        {
            if (a == null) return;
            if (!a.TryGetComponent<SeatFit>(out var fit)) { if (top <= 0f) return; fit = a.gameObject.AddComponent<SeatFit>(); }
            fit.Top = top; fit.Along = along; fit.Bind();
        }

        /// <summary>A chair of the maps (its middle 6 cm behind the body's place, a back behind it), a stool, the ground.</summary>
        public static void OnChair(Animator a) => On(a, Sitting.ChairTop, -0.10f);
        public static void OnStool(Animator a) => On(a, Sitting.StoolTop, 0f);
        public static void OnGround(Animator a) => On(a, 0f, 0f);

        private void Awake() => Bind();

        private void Bind()
        {
            _a = GetComponent<Animator>();
            if (_a == null || !_a.isHuman) { _hips = null; return; }
            Transform B(HumanBodyBones b) => _a.GetBoneTransform(b);
            _hips = B(HumanBodyBones.Hips);
            _upL = B(HumanBodyBones.LeftUpperLeg); _loL = B(HumanBodyBones.LeftLowerLeg); _footL = B(HumanBodyBones.LeftFoot); _toeL = B(HumanBodyBones.LeftToes);
            _upR = B(HumanBodyBones.RightUpperLeg); _loR = B(HumanBodyBones.RightLowerLeg); _footR = B(HumanBodyBones.RightFoot); _toeR = B(HumanBodyBones.RightToes);
            TryGetComponent(out _skin); TryGetComponent(out _whole);
            // (the body's name is its foot data's: "<body>_soles")
            Pelvis = Sitting.PelvisOf(_whole != null && _whole.Data != null ? _whole.Data.name.Replace("_soles", "") : null);
        }

        /// <summary>The lowest point of each sole over the floor (m), as the body is posed now: of the whole shoe as it is drawn (<see cref="SoleSkin"/>). By the four
        /// marks of a flat foot, five of the 13 women read first stood up to 3.8 cm in the floor with a foot tilted onto its edge or its toes (docs/qa/picks/sitrec2.txt).</summary>
        public (float L, float R) Soles()
        {
            var floor = _a.transform.position.y;
            if (_whole != null && _whole.Ready && _whole.Lowest(out var l, out var r)) return (l - floor, r - floor);
            return (Low(_footL, _toeL, _skin != null ? _skin.SoleL : null) - floor, Low(_footR, _toeR, _skin != null ? _skin.SoleR : null) - floor);
        }

        /// <summary>(the heel, its back and the ball in the foot's own frame, the toe's tip in the toes': <see cref="BodySkin.SoleL"/>)</summary>
        private static float Low(Transform foot, Transform toe, Vector3[] sole)
        {
            if (sole is not { Length: 4 }) return foot.position.y - 0.1f;
            var low = Mathf.Min(foot.TransformPoint(sole[0]).y, foot.TransformPoint(sole[1]).y, foot.TransformPoint(sole[2]).y);
            return Mathf.Min(low, (toe != null ? toe : foot).TransformPoint(sole[3]).y);
        }

        /// <summary>How far the sit is in (0 to 1): the Animator's own crossfade.</summary>
        private float In()
        {
            var cur = _a.GetCurrentAnimatorStateInfo(0).IsTag(SeatTurn.Tag);
            if (!_a.IsInTransition(0)) return cur ? 1f : 0f;
            var next = _a.GetNextAnimatorStateInfo(0).IsTag(SeatTurn.Tag);
            if (cur && next) return 1f;
            var k = Mathf.Clamp01(_a.GetAnimatorTransitionInfo(0).normalizedTime);
            return next ? k : cur ? 1f - k : 0f;
        }

        private void LateUpdate()
        {
            // (bones the Animator did not write this frame keep the pose last drawn, fitted already: SeatTurn's rule)
            if (Top <= 0f || _a == null || !_a.enabled || _hips == null || _a.runtimeAnimatorController == null || _upL == null || _upR == null || _loL == null || _loR == null
                || _footL == null || _footR == null || !Drawn.Written(_a)) return;
            var w = In();
            if (w <= 0.001f) return;
            var root = _a.transform; var (lowL, lowR) = Soles(); var least = Mathf.Min(lowL, lowR);
            bool restL = lowL - least < Rests, restR = lowR - least < Rests;
            var from = _hips.position - root.position;
            var along = root.forward * ((Along - Vector3.Dot(from, root.forward)) * w);
            var toL = _footL.position + along + Vector3.up * (-lowL * w); var toR = _footR.position + along + Vector3.up * (-lowR * w);
            Quaternion turnL = _footL.rotation, turnR = _footR.rotation;
            _hips.position += along + Vector3.up * ((Top + Pelvis + (Top >= Sitting.ChairTop ? Sitting.OverChair : 0f) - from.y) * w);
            var overL = _loL.position - _upL.position; var overR = _loR.position - _upR.position;
            if (restL) { TwoBone.Solve(_upL, _loL, _footL, toL, 1f); _footL.rotation = turnL; }
            if (restR) { TwoBone.Solve(_upR, _loR, _footR, toR, 1f); _footR.rotation = turnR; }
            if (restL && !restR) _upR.rotation = Quaternion.FromToRotation(overL, _loL.position - _upL.position) * _upR.rotation;
            else if (restR && !restL) _upL.rotation = Quaternion.FromToRotation(overR, _loR.position - _upR.position) * _upL.rotation;
        }
    }
}
