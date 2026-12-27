using UnityEngine;

namespace SecondFace.Game.People
{
    /// <summary>
    /// The stance's width as the clip's own actor stood it (rule RF: B78; rulings B79 (1)-(4), coord l.2350 (f): at runtime, every
    /// clip and body; B107). Unity's humanoid retarget keeps each leg segment's direction but not where the feet land: on these bodies
    /// the legs' proportions differ from the capture actors' (the women's shin x1.107 and thigh x0.966 of ACCAD Female1's; the men's
    /// hip joints 17.67 cm apart against 20.89), and the women's crouch stood 14.3 cm across the hips where their actor stood 21.9.
    /// Each frame, after the Animator, the sit's turn (-31) and the fight's turn onto its actor (-30), and before the foot plant
    /// (-20), the gaze, the hands and the fighter's legs (8), each leg is turned rigidly about its hip's fore-aft axis until its ankle
    /// stands as far across the level hip line, from the hips' middle, as the clip's actor's did, scaled to this body: the leg's
    /// length, its fore-aft reach, its flexion and the foot's world rotation are kept. The later passes plant and solve the leg so
    /// turned, as they did the clip's.
    /// <para>The goal is the clip's own data, never a limit: its actor's ankle across its own hip line over its own humanScale at
    /// each key (B79's curves "StanceL"/"StanceR", from Unity's own-actor playback, written into the clip's sidecar and added to
    /// the clip by <c>CombatImportPostprocessor</c> as Animator curves), times this body's humanScale. The Animator blends them across
    /// layers and crossfades; "StanceOn" (1 on every clip that carries the curves) renormalises them, so a clip without them (the
    /// everyday clips today, B79 scope) leaves the legs as they are. "StanceW" is the rule's weight at the key, from the actor's own
    /// hips height over its humanScale (B79 ruling (1)): 1 at 35.3 cm and above (the lowest upright key, crouch_down_f_accad k105),
    /// 0 at 30.6 and below (getup_f_cmu k82), linear between; so a body lying, kneeling or sitting on the ground keeps its clip's
    /// legs (W81's rise_back, 2026-12-20, read that height on the game's body instead: a crouch faded and a get-up did not).</para>
    /// <para>The fight's feet plan with the clip's ankles baked in the editor (CombatSet.ClipTurn.FootL/FootR: where a carry or a
    /// crossfade's step sets a foot down); those are baked with this rule applied after the turn onto the actor, as here (TurnBake 10,
    /// B107 q107b). Baked without it, every carry and crossfade step went to the clip's foot as it stood before the rule, 2.7-6.3 cm
    /// inside where the rule had the foot (the women's pistol, hands-up and crouch), and the foot then stepped back out past the pin's
    /// hold: two lifts where there had been none (q107b: reload:pistol F4, the women; the crouch's held width cut by 3.2-3.7 cm).</para>
    /// </summary>
    [DefaultExecutionOrder(-25)]
    public sealed class StanceWidth : MonoBehaviour
    {
        public const string OnParam = "StanceOn", LeftParam = "StanceL", RightParam = "StanceR", WeightParam = "StanceW";
        public static readonly int OnId = Animator.StringToHash(OnParam), LeftId = Animator.StringToHash(LeftParam),
            RightId = Animator.StringToHash(RightParam), WeightId = Animator.StringToHash(WeightParam);

        /// <summary>The share of the leg's reach about the fore-aft axis the across goal may take (B78: past it the leg would have
        /// to lie flat along the hip line).</summary>
        public const float Reach = 0.999f;

        /// <summary>For the gate's trace: each leg's turn this frame (degrees, signed: + up from the hip line), left, right.</summary>
        public Vector2 Turned { get; private set; }

        private Animator _a;
        private Transform _upL, _upR, _footL, _footR;
        private bool _ready, _has;

        private void Awake()
        {
            _a = GetComponent<Animator>();
            if (_a == null || !_a.isHuman) return;
            _upL = _a.GetBoneTransform(HumanBodyBones.LeftUpperLeg); _upR = _a.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            _footL = _a.GetBoneTransform(HumanBodyBones.LeftFoot); _footR = _a.GetBoneTransform(HumanBodyBones.RightFoot);
            _ready = _upL != null && _upR != null && _footL != null && _footR != null;
            _has = Has(_a);
        }

        /// <summary>Whether this Animator's controller carries the rule's parameters (the curves drive only parameters it has).</summary>
        public static bool Has(Animator a)
        {
            if (a == null || a.runtimeAnimatorController == null) return false;
            int found = 0;
            foreach (var p in a.parameters)
                if (p.type == AnimatorControllerParameterType.Float && (p.nameHash == OnId || p.nameHash == LeftId || p.nameHash == RightId || p.nameHash == WeightId)) found++;
            return found == 4;
        }

        private int _ran = -1;
        private void LateUpdate() => Run();

        /// <summary>The rule on this frame's pose, once a frame: here at its own order, or before the turn behind a long gun, which is laid on the
        /// finished stance (Fighter.TurnOntoTheActor).</summary>
        public void Run()
        {
            if (_ran == Time.frameCount) return;
            _ran = Time.frameCount;
            Turned = Vector2.zero;
            if (!_ready || !_a.isActiveAndEnabled) return;
            if (!_has) { _has = Has(_a); if (!_has) return; }   // (a controller set after Awake)
            if (!Drawn.Written(_a)) return;   // (L4, as FootPlant: bones the Animator did not write this frame are not turned again)
            var on = _a.GetFloat(OnId);
            if (on < 0.01f) return;
            Turned = Apply(_upL, _upR, _footL, _footR, _a.humanScale, on, _a.GetFloat(LeftId), _a.GetFloat(RightId), _a.GetFloat(WeightId), PickStands);
        }
        /// <summary>TEMP get-up pick 7's switch (docs/qa/picks/getup7form.txt).</summary>
        public static bool PickStands;

        /// <summary>
        /// (get-up pick 7) How far a leg stands under its hip: nothing while it lies within 15 degrees of level, whole from 25. The width is a standing person's: a leg lying along the body has its foot nearly
        /// on the axis it would be turned about, the two turns that reach the width are then as near as each other (61 and 80 degrees), and the rule took the one in a frame and the other in the next: the knee went at
        /// 10 m/s as a person got up from their front (record 7: 19 falls of 160, all at the same moment). No recording but the six that get up has a leg flatter than 25 degrees where the rule has weight.
        /// </summary>
        public static float Stands(Vector3 hip, Vector3 foot)
        {
            var v = hip - foot;
            return Mathf.Clamp01((v.y / Mathf.Max(1e-4f, v.magnitude) - LiesAt) / (StandsAt - LiesAt));
        }
        private const float LiesAt = 0.2588f, StandsAt = 0.4226f;   // (the sines of 15 and 25 degrees)

        /// <summary>The rule on one body's legs as the Animator's stance values have it (<paramref name="on"/>, <paramref name="left"/>,
        /// <paramref name="right"/>, <paramref name="weight"/>: "StanceOn", "StanceL", "StanceR", "StanceW" as blended), for a body of
        /// <paramref name="humanScale"/>; returns each leg's turn (degrees, left, right). The one place the rule is computed: each frame here,
        /// and in the editor where the fight's plans are baked from the clip (CombatAnimatorBuild.BakeTurnAt: the ankles the fight's feet
        /// carry and step a foot to are where this puts the clip's feet, B107 q107b).</summary>
        public static Vector2 Apply(Transform upL, Transform upR, Transform footL, Transform footR, float humanScale, float on, float left, float right, float weight, bool stands = false)
        {
            if (on < 0.01f) return Vector2.zero;
            var w = Mathf.Clamp01(weight / on);
            if (w <= 0.001f) return Vector2.zero;
            var hL = upL.position; var hR = upR.position;
            var e = hL - hR; e.y = 0f;
            var m = e.magnitude;
            if (m < 1e-4f) return Vector2.zero;
            e /= m;
            var mid = 0.5f * (hL + hR);
            var wl = stands ? w * Stands(hL, footL.position) : w; var wr = stands ? w * Stands(hR, footR.position) : w;
            return new Vector2(Turn(upL, footL, hL, mid, e, humanScale * left / on, wl), Turn(upR, footR, hR, mid, e, humanScale * right / on, wr));
        }

        /// <summary>One leg: the hip-ankle vector turned about the hip's fore-aft axis (in the plane of the level hip line and up)
        /// until its across part is <paramref name="goal"/> (metres from the hips' middle along <paramref name="e"/>), the nearer of
        /// the two turns that reach it, by <paramref name="w"/>; the thigh turned so, the knee and ankle with it, the foot kept as it
        /// stood in the world. Returns the turn, degrees.</summary>
        public static float Turn(Transform up, Transform foot, Vector3 h, Vector3 mid, Vector3 e, float goal, float w)
        {
            var v = foot.position - h;
            var x0 = Vector3.Dot(v, e); var y0 = v.y;
            var r = Mathf.Sqrt(x0 * x0 + y0 * y0);
            if (r < 1e-4f) return 0f;
            var xt = Mathf.Clamp(goal - Vector3.Dot(h - mid, e), -Reach * r, Reach * r);
            var ph0 = Mathf.Atan2(y0, x0);
            var a = Mathf.Acos(xt / r);
            var d1 = Mathf.DeltaAngle(ph0 * Mathf.Rad2Deg, a * Mathf.Rad2Deg);
            var d2 = Mathf.DeltaAngle(ph0 * Mathf.Rad2Deg, -a * Mathf.Rad2Deg);
            var d = (Mathf.Abs(d1) <= Mathf.Abs(d2) ? d1 : d2) * w;
            if (Mathf.Abs(d) < 1e-4f) return 0f;
            // about f = up x e (forward), by -d: e turns towards up by d (Rodrigues: e -> e cos d + up sin d)
            var f = Vector3.Cross(Vector3.up, e);
            var keep = foot.rotation;
            up.rotation = Quaternion.AngleAxis(-d, f) * up.rotation;
            foot.rotation = keep;
            return d;
        }
    }
}
