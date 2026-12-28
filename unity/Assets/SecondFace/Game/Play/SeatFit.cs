using System.Linq;
using SecondFace.Game.Fighting;
using SecondFace.Game.People;
using UnityEngine;

namespace SecondFace.Game.Play
{
    // TEMP copy of wip/next4's (sit record 2; never to land from here)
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
        /// <summary>The pelvis bone over this body's seat (m).</summary>
        public float Pelvis = SeatDepth.Pelvis;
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
        public static void OnChair(Animator a) => On(a, 0.48f, -0.10f);
        public static void OnStool(Animator a) => On(a, 0.44f, 0f);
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
            Pelvis = SeatDepth.PelvisOf(_whole != null && _whole.Data != null ? _whole.Data.name.Replace("_soles", "") : null);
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
            _hips.position += along + Vector3.up * ((Top + Pelvis - from.y) * w);
            var overL = _loL.position - _upL.position; var overR = _loR.position - _upR.position;
            if (restL) { TwoBone.Solve(_upL, _loL, _footL, toL, 1f); _footL.rotation = turnL; }
            if (restR) { TwoBone.Solve(_upR, _loR, _footR, toR, 1f); _footR.rotation = turnR; }
            if (restL && !restR) _upR.rotation = Quaternion.FromToRotation(overL, _loL.position - _upL.position) * _upR.rotation;
            else if (restR && !restL) _upL.rotation = Quaternion.FromToRotation(overR, _loR.position - _upR.position) * _upL.rotation;
        }
    }

    /// <summary>TEMP copy of what Core's Sitting holds on wip/next4 (sit record 2).</summary>
    public static class SeatDepth
    {
        /// <summary>The pelvis bone over the seat (m) for a body whose own depth is not known: of most it stands some 11 cm over the underside of the thighs, and flesh
        /// gives a little.</summary>
        public const float Pelvis = 0.10f;
        /// <summary>How far into the seat's top the underside comes (m): flesh and cloth give.</summary>
        public const float Gives = 0.015f;

        /// <summary>The pelvis over the seat for one body (m): as far as its own underside hangs under the bone, less what gives. By one height for everybody a woman
        /// of slight build sat 3 cm over her stool and a heavy man 5 cm down in his chair (docs/qa/picks/sitrec2.txt).</summary>
        public static float PelvisOf(string body) => body != null && Depths.TryGetValue(body, out var d) ? System.Math.Min(0.145f, System.Math.Max(0.055f, d - Gives)) : Pelvis;

        // How far the underside of each body hangs under its pelvis bone as it sits (cm): read on all 79 seated, the mean of a chair and a stool (sit record 2,
        // runs 52332202770, 52333147219, 52333458196 and 52333772461, 2026-12-28; two men are left out whose body's own mesh is a long coat).
        private static readonly System.Collections.Generic.Dictionary<string, float> Depths = Read(
            "Business_Female_01:10.8 Business_Female_02:9.8 Business_Female_03:11.6 Business_Female_04:7.9 Business_Male_01:13.2 Business_Male_02:14.1 " +
            "Business_Male_03:15.2 Business_Male_04:13.9 Business_Male_05:15.0 Business_Male_06:13.5 Business_Male_07:13.8 Construction_Female_01:9.3 " +
            "Construction_Male_02:14.0 Construction_Male_03:12.7 Construction_Male_05:13.0 Construction_Male_06:13.1 Construction_Male_07:12.5 " +
            "Construction_Male_08:12.6 Female_Adult_01:8.4 Female_Adult_02:9.4 Female_Adult_03:8.8 Female_Adult_04:11.1 Female_Adult_05:8.8 Female_Adult_07:8.8 " +
            "Female_Adult_08:7.5 Female_Adult_09:12.8 Female_Adult_11:10.0 Female_Adult_12:9.3 Female_Adult_13:7.1 Female_Adult_14:10.4 Female_Adult_15:12.1 " +
            "Female_Adult_17:11.1 Gardener_Male_01:13.6 Male_Adult_01:13.6 Male_Adult_02:13.1 Male_Adult_03:13.2 Male_Adult_04:13.9 Male_Adult_05:14.7 " +
            "Male_Adult_06:13.2 Male_Adult_07:12.7 Male_Adult_08:12.6 Male_Adult_09:13.6 Male_Adult_10:12.4 Male_Adult_11:12.1 Male_Adult_12:13.0 Male_Adult_13:12.8 " +
            "Male_Adult_14:11.8 Male_Adult_16:12.6 Male_Adult_20:11.8 Medical_Female_01:10.8 Medical_Female_02:13.8 Medical_Female_03:13.2 Medical_Male_02:14.6 " +
            "Police_Male_06:12.7 Police_Male_07:12.6 Sports_Female_02:9.7 Sports_Male_04:12.5 Wood_Male_01:11.9 cap_DM01s:14.0 cap_Fire_Male_07n:14.0 cap_MA17k:15.0 " +
            "cap_Military_Male_02n:14.2 cap_Military_Male_03n:13.9 cap_Military_Male_05n:14.0 cap_PM01i:15.2 cap_PM02m:14.7 cap_Pilot_Male_03n:13.1 " +
            "cap_Police_Male_01n:11.8 cap_Police_Male_03n:13.0 cap_Police_Male_04n:15.2 cap_Police_Male_05n:12.7 cap_Security_Male_01n:11.9 rel_FA06k:13.8 " +
            "rel_FA10k:7.9 rel_MA15s:14.2 rel_MA19k:12.5 rel_MA21pk:15.0");
        private static System.Collections.Generic.Dictionary<string, float> Read(string rows) => rows.Split(' ').Select(r => r.Split(':'))
            .ToDictionary(r => r[0], r => float.Parse(r[1], System.Globalization.CultureInfo.InvariantCulture) / 100f);
    }
}
