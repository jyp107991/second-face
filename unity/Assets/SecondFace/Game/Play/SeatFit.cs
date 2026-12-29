using SecondFace.Core.World;
using SecondFace.Game.Fighting;
using SecondFace.Game.People;
using SecondFace.Game.World;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// How somebody sits down on a chair or a stool, sits there and gets up (V199, V208). The trunk, the head and the arms are the seated clips' that the Rocketbox
    /// library ships for these very skeletons (<see cref="SeatTracks"/>), each person at a place of their own in them, every second one mirrored. To 2026-12-29
    /// they came from two captures made on seats of another shape, set upright, turned and laid by rules of ours, eight times over: "they look unnatural sitting
    /// leaning forward with arms held out" (the owner). What the clips cannot know is this body's and this seat's: the feet stay on the very places they stood
    /// on (<see cref="FootPlant"/> has stepped them there), the hips come down to the seat's own height for this body, the knees bend between the two, and a
    /// hand that lies on a thigh in the clip lies on this body's own cloth. Sitting on the ground has no seat and is left to the walker as it was.
    /// </summary>
    // (-21: after the seat's turn (-31) and the stance's width (-25), before the foot plant (-20), the head, the hands and the arms' clearance)
    [DefaultExecutionOrder(-21)]
    public sealed class SeatFit : MonoBehaviour, WorldOrigin.IRebase
    {
        public enum Stage { None, Round, Wait, Down, Seated, Up }

        /// <summary>How much quicker than the clips people let themselves down and get up (men, women: the women's clip shifts about on the seat for a second and
        /// a half before it leans back).</summary>
        public const float DownMen = 1.1f, DownWomen = 1.1f, UpMen = 1.1f, UpWomen = 1.1f;
        /// <summary>How far the upper body is tipped forward from the clip's own (degrees): the clips lean back against a chair, the women by 8 and the men by 3, and a
        /// stool has no back; and each person's own way more or less.</summary>
        public const float ChairMen = 2f, ChairWomen = 1f, StoolMen = 4f, StoolWomen = 8f, OwnTip = 2f;
        /// <summary>How far over its place on the thigh a gesture has to lift a wrist before that hand leaves it, and where it comes back (m).</summary>
        public const float Lifts = 0.04f, Lowers = -0.02f;
        /// <summary>How far in front of the seated hips the feet stand (m; the clips' hips go 40 to 46 cm back from over the feet), and how fast somebody shuffles back to
        /// there (m/s).</summary>
        public const float Feet = 0.40f, Shuffle = 0.35f;
        /// <summary>How far out of the middle each foot stands before a seat (men, women; each person's own way more or less; m), how far it is turned out (degrees) and
        /// one of them ahead of the other (m).</summary>
        public const float WideMen = 0.10f, WideWomen = 0.078f, WideOwn = 0.018f, OutMen = 9f, OutWomen = 6f, OutOwn = 4f, AheadOwn = 0.05f;
        /// <summary>How much of a slant of both knees to one side is kept (men, women: the clips' women hold both knees over to one side), and each person's knees apart, more or less (degrees).</summary>
        public const float SlantMen = 0.7f, SlantWomen = 0.4f, KneesOwn = 3f;
        /// <summary>The wrist's joint over the cloth (m), how far the clips' wrists are from the thigh's line as they lie there (men, women; m), and how much of a hanging
        /// hand's curl the fingers keep.</summary>
        public const float WristOver = 0.03f, LiesMen = 0.112f, LiesWomen = 0.097f, LapCurl = 0.45f;
        /// <summary>From one thing somebody does on their seat to the next, from there to getting up, from standing into the clip and out of it (s).</summary>
        public const float Between = 0.8f, ToRise = 0.35f, FromStand = 0.35f, ToStand = 0.4f;
        /// <summary>How fast a hand is given to a gesture and taken back to the lap, of the whole a second (0.6 s; at 0.4 s it went 9 cm in a frame).</summary>
        public const float ToGesture = 1.67f;

        /// <summary>The pelvis bone over this body's seat (m; Core <see cref="Sitting.PelvisOf"/>).</summary>
        public float Pelvis = Sitting.Pelvis;
        /// <summary>The seat's height over the floor (m; 0: no seat), and where the pelvis goes along the body's own front (m, from the body's place).</summary>
        public float Top, Along;
        public Stage At { get; private set; }
        /// <summary>Between standing (0) and seated (1).</summary>
        public float In { get; private set; }

        public Vector3 SeenL, SeenR, OutL, OutR; public float SeenW, SeenFree;   // TEMP sit pick 10's record
        private Animator _a;
        private Transform _hips, _footL, _footR, _toeL, _toeR, _mover;
        private SeatTracks _tracks; private bool _woman, _mirrored; private int _piece; private float _in, _fade, _fadeTime;
        private readonly SeatPose _now = new(), _was = new(); private readonly Transform[] _bones = new Transform[SeatTracks.Bones]; private readonly Quaternion[] _stood = new Quaternion[SeatTracks.Bones];
        private Vector3 _chestStood, _wristL, _wristR;
        private BodySkin _skin; private SoleSkin _whole; private FootPlant _plant;
        private Vector3 _seat, _stand, _from, _pinL, _pinR; private Quaternion _turn, _facing;
        private float _yawL, _yawR, _t, _roundTime; private string _state; private bool _asked;
        private Transform _thighL, _thighR, _kneeL, _kneeR; private Hand _handL, _handR; private HandPose _fingers; private int _gestures = -1;
        /// <summary>Where a hand was laid this frame, in its thigh's own frame, and how much of it lies there (0: it is free).</summary>
        private struct Laid { public Vector3 At; public Quaternion Turned; public float W; }
        private ArmClearance _clear; private int _own;
        /// <summary>Each person's own way, the same every time (0 to 1; another <paramref name="k"/>, another habit).</summary>
        private float Own(int k) => (_own / k % 100) / 99f;
        /// <summary>...and to either side of nothing (-1 to 1).</summary>
        private float Either(int k) => 2f * Own(k) - 1f;
        /// <summary>How far this person's upper body is tipped forward of the clip's as they sit here (degrees).</summary>
        private float Tip => (Top >= Sitting.ChairTop ? (_woman ? ChairWomen : ChairMen) : _woman ? StoolWomen : StoolMen) + OwnTip * Either(3);
        private float DownTime => _tracks.Length(SeatTracks.Down) / (_woman ? DownWomen : DownMen);
        private float UpTime => _tracks.Length(SeatTracks.Up) / (_woman ? UpWomen : UpMen);
        // (the cloth's height over each thigh's bone, near the hip and near the knee: as it lies now, and as it was last felt)
        private Vector2 _overL, _overR, _feltL, _feltR; private Laid _laidL, _laidR; private int _felt; private float _freeL, _freeR; private bool _busy;
        private static readonly int Locomotion = Animator.StringToHash("Locomotion");

        public static SeatFit Of(Animator a) => a != null && a.TryGetComponent<SeatFit>(out var fit) ? fit : null;

        /// <summary>From now on this body sits on a seat of this height (0: on none, on the ground).</summary>
        public static void On(Animator a, float top, float along)
        {
            if (a == null) return;
            if (!a.TryGetComponent<SeatFit>(out var fit)) { if (top <= 0f) return; fit = a.gameObject.AddComponent<SeatFit>(); a.gameObject.AddComponent<SeatHands>().Fit = fit; }
            fit.Top = top; fit.Along = along; fit.Bind();
        }

        /// <summary>A chair of the maps (its middle 6 cm behind the body's place, a back behind it), a stool, the ground.</summary>
        public static void OnChair(Animator a) => On(a, Sitting.ChairTop, -0.05f);
        public static void OnStool(Animator a) => On(a, Sitting.StoolTop, 0f);
        public static void OnGround(Animator a) => On(a, 0f, 0f);

        /// <summary>The seat, the pins and the way there move with the world.</summary>
        public void OnRebase(Vector3 d) { _seat += d; _stand += d; _from += d; _pinL += d; _pinR += d; }

        private void Awake() => Bind();
        private void OnEnable() => WorldOrigin.Hold(this);
        private void OnDisable() => WorldOrigin.Release(this);

        private void Bind()
        {
            _a = GetComponent<Animator>();
            if (_a == null || !_a.isHuman) { _hips = null; _tracks = null; return; }
            Transform B(HumanBodyBones b) => _a.GetBoneTransform(b);
            _hips = B(HumanBodyBones.Hips);
            for (var i = 0; i < _bones.Length; i++) _bones[i] = B(SeatTracks.Of16[i]);
            // (the clips are these skeletons' own: the older players' bodies have other bones and sit as they did)
            _woman = Pace.Female(_a); _tracks = _hips != null && _hips.name.StartsWith("Bip01", System.StringComparison.Ordinal) && System.Array.TrueForAll(_bones, x => x != null) ? SeatTracks.Of(_woman) : null;
            _footL = B(HumanBodyBones.LeftFoot); _toeL = B(HumanBodyBones.LeftToes); _footR = B(HumanBodyBones.RightFoot); _toeR = B(HumanBodyBones.RightToes);
            TryGetComponent(out _skin); TryGetComponent(out _whole); TryGetComponent(out _plant); TryGetComponent(out _fingers);
            _thighL = B(HumanBodyBones.LeftUpperLeg); _kneeL = B(HumanBodyBones.LeftLowerLeg); _thighR = B(HumanBodyBones.RightUpperLeg); _kneeR = B(HumanBodyBones.RightLowerLeg);
            _handL ??= new Hand(_a, true); _handR ??= new Hand(_a, false);
            _gestures = _a.runtimeAnimatorController != null ? _a.GetLayerIndex(Ambient.GestureLayer) : -1;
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

        /// <summary>Whether this body can be let down here: it has a seat, bones and feet of its own.</summary>
        public bool Can => Top > 0f && _hips != null && _tracks != null && _plant != null && _a.runtimeAnimatorController != null;

        /// <summary>Sits down: <paramref name="mover"/> (the body's own place) ends at <paramref name="seat"/> facing <paramref name="yaw"/>;
        /// <paramref name="atOnce"/>: found seated (a place peopled out of sight).</summary>
        public void Sit(Transform mover, string state, Vector3 seat, float yaw, bool atOnce = false)
        {
            _mover = mover; _state = state; _seat = seat; _facing = Quaternion.Euler(0f, yaw, 0f); _turn = mover.rotation; _from = mover.position; _asked = false; _felt = 0; _freeL = _freeR = 0f;
            _woman = Pace.Female(_a); _tracks = SeatTracks.Of(_woman);   // (its sex may be told after its seat)
            _own = 7; foreach (var c in mover.name) _own = (_own * 31 + c) % 100003;
            _mirrored = Own(23) > 0.5f; _fade = 0f;
            _stand = seat + _facing * Vector3.forward * (Along + Feet); _stand.y = _from.y; _t = 0f; In = 0f;
            Stance();
            var way = _stand - _from; way.y = 0f;
            _roundTime = Mathf.Max(Mathf.Lerp(0.5f, 1.05f, Quaternion.Angle(_turn, _facing) / 180f), way.magnitude / Shuffle);
            At = Stage.Round;
            if (!atOnce) return;
            _plant.enabled = false; mover.SetPositionAndRotation(_seat, _facing);
            _a.Play(state, 0, Mid / Length(state)); In = 1f; At = Stage.Seated;
            _piece = SeatTracks.First + Mathf.Min(_tracks.Pieces - SeatTracks.First - 1, (int)(Own(11) * (_tracks.Pieces - SeatTracks.First))); _in = 0.9f * Own(19) * _tracks.Length(_piece);
        }

        /// <summary>Where the feet go before this seat: a little apart and turned out, one a little ahead, each person's own way, the same every time.</summary>
        private void Stance()
        {
            var size = Mathf.Max(0.5f, _a.transform.lossyScale.y); var right = _facing * Vector3.right * (((_woman ? WideWomen : WideMen) + WideOwn * Either(5)) * size);
            var ahead = _facing * Vector3.forward * (0.5f * AheadOwn * Either(17)); var yaw = _facing.eulerAngles.y;
            _pinL = _stand - right + ahead; _pinR = _stand + right - ahead;
            _yawL = yaw - (_woman ? OutWomen : OutMen) - OutOwn * Either(7); _yawR = yaw + (_woman ? OutWomen : OutMen) + OutOwn * Either(13);
        }

        /// <summary>On to another piece of the clips, eased over from the pose of now.</summary>
        private void To(int piece, float at, float over) { _was.Copy(_now); _fade = 1f; _fadeTime = over; _piece = piece; _in = at; }

        /// <summary>Gets up again onto the feet as they stand; on the way down, back from there.</summary>
        public void Rise()
        {
            if (At is Stage.Round or Stage.Wait) { At = Stage.None; _plant.Unask(); return; }
            if (At is not (Stage.Down or Stage.Seated)) return;
            var from = 0f; var step = 1f / 15f; var end = _tracks.Length(SeatTracks.Up);
            // (on the way down: from as high up in the getting up)
            if (At == Stage.Down) for (_tracks.At(SeatTracks.Up, 0f, _mirrored, _then); from < end && _then.Up < _now.Up; _tracks.At(SeatTracks.Up, from, _mirrored, _then)) from += step;
            To(SeatTracks.Up, from, ToRise); _t = from / end * UpTime; In = 1f - _t / UpTime; Cross(Locomotion, 0.5f, 0f); At = Stage.Up;
        }
        private readonly SeatPose _then = new();

        /// <summary>Off the seat at once, wherever it is (a fight, a scene cut).</summary>
        public void Leave()
        {
            if (At == Stage.None) return;
            var stood = At is Stage.Round or Stage.Wait; At = Stage.None; In = 0f; _plant.Unask();
            if (_fingers != null) _fingers.Curl = 1f;
            if (stood) return;
            _a.Play(Locomotion, 0); if (_mover != null) _mover.position = _stand;
            _plant.enabled = true; _plant.Stand(_pinL, _yawL, _pinR, _yawR);
        }

        private void Cross(int state, float time, float at) => _a.CrossFadeInFixedTime(state, Mathf.Max(0.05f, time), 0, at);

        /// <summary>The Animator's own seated clip stands still under all this (its state tells others that somebody sits, and gestures lie over it): where in it (clip s).</summary>
        private float Mid => _state == "sit" ? 8.6f : 2.75f;
        private static float Length(string state) => state == "sit" ? 8.8f : 5.0f;

        private void Update()
        {
            if (At == Stage.None || _mover == null || _a == null) return;
            var dt = Time.deltaTime; if (dt <= 0f) return;
            if (_fade > 0f) _fade = Mathf.Max(0f, _fade - dt / _fadeTime);
            switch (At)
            {
                case Stage.Round:
                {
                    _t += dt / _roundTime; var k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_t));
                    _mover.SetPositionAndRotation(Vector3.Lerp(_from, _stand, k), Quaternion.Slerp(_turn, _facing, k));
                    // (nearly round: the feet go where they are to stand)
                    if (!_asked && _t >= 0.75f) { _asked = true; _plant.Ask(_pinL, _yawL, _pinR, _yawR); }
                    if (_t >= 1f) { _t = 0f; At = Stage.Wait; }
                    break;
                }
                case Stage.Wait:
                    // (until both feet stand; one that never does is taken where it is)
                    _t += dt;
                    if (!_plant.Stood(out _pinL, out _yawL, out _pinR, out _yawR))
                    {
                        if (_t < 1.2f) break;
                        _plant.Unask();
                        if (!_plant.Stood(out _pinL, out _yawL, out _pinR, out _yawR)) { _pinL = _footL.position; _pinR = _footR.position; _yawL = Yaw(_footL, _toeL); _yawR = Yaw(_footR, _toeR); }
                    }
                    _plant.enabled = false; _t = 0f; In = 0f; At = Stage.Down; _piece = SeatTracks.Down; _in = 0f; _fade = 0f;
                    _a.CrossFadeInFixedTime(_state, DownTime, 0, Mathf.Repeat(Mid - DownTime, Length(_state)));
                    break;
                case Stage.Down:
                    _t += dt; In = Mathf.Clamp01(_t / DownTime); Place();
                    _in = In * _tracks.Length(SeatTracks.Down);
                    if (In >= 1f) { At = Stage.Seated; To(SeatTracks.First + Mathf.Min(_tracks.Pieces - SeatTracks.First - 1, (int)(Own(11) * (_tracks.Pieces - SeatTracks.First))), 0f, Between); }
                    break;
                case Stage.Seated:
                    // (one thing after the other, round and round)
                    _in += dt; if (_in >= _tracks.Length(_piece)) To(_piece + 1 < _tracks.Pieces ? _piece + 1 : SeatTracks.First, 0f, Between);
                    if (!_a.IsInTransition(0)) _a.Play(_state, 0, Mid / Length(_state));
                    break;
                case Stage.Up:
                    _t += dt; In = 1f - Mathf.Clamp01(_t / UpTime); Place();
                    _in = (1f - In) * _tracks.Length(SeatTracks.Up);
                    if (In <= 0f) { At = Stage.None; _plant.enabled = true; _plant.Stand(_pinL, _yawL, _pinR, _yawR); }
                    break;
            }
        }

        private void Place() => _mover.SetPositionAndRotation(Vector3.Lerp(_stand, _seat, Ease(In)), _facing);
        private static float Yaw(Transform foot, Transform toe) { var d = (toe != null ? toe.position : foot.position + foot.forward) - foot.position; return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
        /// <summary>A reach's own speed over its way: from rest to rest with the least jerk.</summary>
        private static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * x * (10f + x * (6f * x - 15f)); }

        private void LateUpdate()
        {
            _laidL.W = _laidR.W = 0f; if (_clear != null) _clear.Lap(0f, 0f);
            // (bones the Animator did not write this frame keep the pose last drawn, fitted already: SeatTurn's rule)
            if (At is not (Stage.Down or Stage.Seated or Stage.Up) || _hips == null || !_a.enabled || !Drawn.Written(_a)) return;
            var fwd = _facing * Vector3.forward; var right = _facing * Vector3.right;
            _tracks.At(_piece, _in, _mirrored, _now); if (_fade > 0f) _now.Back(_was, Ease(_fade));
            // (how much of the body is the clip's: all of it but for the first and the last moments on the feet)
            var on = At == Stage.Down ? Ease(_t / FromStand) : At == Stage.Up ? Ease((UpTime - _t) / ToStand) : 1f;
            _plant.Level(1f - on);
            _busy = _gestures >= 0 && (_a.IsInTransition(_gestures) || !_a.GetCurrentAnimatorStateInfo(_gestures).IsName("none"));
            _chestStood = _bones[SeatTracks.Chest].position; _wristL = _bones[SeatTracks.ArmL + 3].position; _wristR = _bones[SeatTracks.ArmR + 3].position;
            for (var i = 0; i < _bones.Length; i++) _stood[i] = _bones[i].rotation;
            var own = _hips.position + (_stand - _mover.position); var over = _seat + fwd * Along;
            float up = Mathf.Lerp(1f, _now.Up, on), ahead = Mathf.Lerp(1f, _now.Ahead, on), sat = Ease(1f - up);
            // the trunk, the head and the arms (parents first; the legs after them: on these skeletons the thighs hang from the spine)
            var tip = Quaternion.AngleAxis(sat * Tip, right);
            for (var i = 0; i < _bones.Length; i++)
            {
                var want = _facing * _now.Q[i]; if (i != SeatTracks.Head && i < SeatTracks.ThighL) want = tip * want;
                _bones[i].rotation = on >= 1f ? want : Quaternion.Slerp(_stood[i], want, on);
            }
            // from over the feet as it stood to over the seat; from as high as both legs stand straight down to the seat
            _hips.position = new Vector3(Mathf.LerpUnclamped(over.x, own.x, ahead), own.y, Mathf.LerpUnclamped(over.z, own.z, ahead));
            var need = _plant.Over(_pinL, _pinR); var high = float.IsInfinity(need) ? _hips.position.y : _hips.position.y - need;
            var low = _seat.y + Top + Pelvis + (Top >= Sitting.ChairTop ? Sitting.OverChair : 0f);
            var at = _hips.position; at.y = Mathf.Lerp(low, high, up); _hips.position = at;
            Knees(sat);
            Hands(on);
            if (_clear != null || TryGetComponent(out _clear)) _clear.Lap(_laidL.W, _laidR.W);
            SeenL = _handL.Bone.position; SeenR = _handR.Bone.position; SeenFree = Mathf.Max(_freeL, _freeR); SeenW = Mathf.Min(_now.L.W, _now.R.W);   // TEMP sit pick 10's record
        }

        /// <summary>Both legs between the hips and the feet where they stand, the knees over to where the clip has them.</summary>
        private void Knees(float sat)
        {
            // (outward of straight ahead, degrees)
            float l = Mathf.Atan2(-_now.KneeL.x, _now.KneeL.z) * Mathf.Rad2Deg, r = Mathf.Atan2(_now.KneeR.x, _now.KneeR.z) * Mathf.Rad2Deg;
            var slant = 0.5f * (r - l) * (1f - (_woman ? SlantWomen : SlantMen)); l += slant + KneesOwn * Either(29); r += -slant + KneesOwn * Either(29);
            // (from over the feet to there as the hips come down)
            var yaw = _facing.eulerAngles.y; var toL = _yawL + sat * Mathf.DeltaAngle(_yawL, yaw - l); var toR = _yawR + sat * Mathf.DeltaAngle(_yawR, yaw + r);
            float wayL = toL, wayR = toR; var bent = Mathf.Clamp01((sat - 0.3f) / 0.4f);
            for (var k = 0; k < 3; k++)
            {
                _plant.Legs(_pinL, _yawL, _pinR, _yawR, _yawL - wayL, wayR - _yawR);
                if (bent <= 0f) return;
                // (a knee's way is given to the solve about the line from the hip to the ankle: what is left of it is put right)
                wayL += bent * Mathf.DeltaAngle(Heading(_thighL, _kneeL), toL); wayR += bent * Mathf.DeltaAngle(Heading(_thighR, _kneeR), toR);
            }
        }
        private static float Heading(Transform hip, Transform knee) { var d = knee.position - hip.position; return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }

        /// <summary>The hands on this body's own thighs as far as the clip has them there, but for one a gesture lifts.</summary>
        private void Hands(float on)
        {
            if (!_handL.Ready || !_handR.Ready) return;
            float l = _now.L.W * on, r = _now.R.W * on;
            // (felt twice: as a hand sets off for its thigh, and seated)
            var want = At == Stage.Seated ? 2 : Mathf.Max(l, r) > 0f ? 1 : 0;
            if (_felt < want)
            {
                var first = _felt == 0; _felt = want;
                var ready = _skin != null && _skin.Ready; if (ready) _skin.Pose();
                _feltL = ready ? Cloth(BodySkin.Part.ThighL, _thighL.position, _kneeL.position) : new Vector2(0.085f, 0.07f);
                _feltR = ready ? Cloth(BodySkin.Part.ThighR, _thighR.position, _kneeR.position) : new Vector2(0.085f, 0.07f);
                if (first) { _overL = _feltL; _overR = _feltR; }
            }
            _overL = Vector2.MoveTowards(_overL, _feltL, 0.1f * Time.deltaTime); _overR = Vector2.MoveTowards(_overR, _feltR, 0.1f * Time.deltaTime);
            Lay(_handL, SeatTracks.ArmL, _now.L, _now.KneeL, _thighL.position, _kneeL.position, _overL, l, _wristL, ref _freeL);
            _laidL = Kept(_handL, _thighL, l * (1f - Ease(_freeL)));
            Lay(_handR, SeatTracks.ArmR, _now.R, _now.KneeR, _thighR.position, _kneeR.position, _overR, r, _wristR, ref _freeR);
            _laidR = Kept(_handR, _thighR, r * (1f - Ease(_freeR)));
            if (_fingers != null) _fingers.Curl = Mathf.Lerp(1f, LapCurl, Mathf.Max(_laidL.W, _laidR.W));
        }

        private static Laid Kept(Hand hand, Transform thigh, float w) =>
            new() { At = thigh.InverseTransformPoint(hand.Bone.position), Turned = Quaternion.Inverse(thigh.rotation) * hand.Bone.rotation, W = w };

        /// <summary>The hands back on the very places they were laid on, after all that moves an arm in between (<see cref="SeatHands"/>): the arms' clearance turns
        /// an arm that touches the trunk out at the shoulder, and the hand at its end goes with it; the look turns the chest and both arms with it. The elbow
        /// stays where the clearance put it.</summary>
        internal void LayAgain()
        {
            if (_handL is { Ready: true } && _handR is { Ready: true }) { OutL = _handL.Bone.position; OutR = _handR.Bone.position; }   // TEMP sit pick 6's record
            Again(_handL, _thighL, _laidL); Again(_handR, _thighR, _laidR);
        }

        private static void Again(Hand hand, Transform thigh, Laid laid)
        {
            if (laid.W <= 1e-3f || hand == null || !hand.Ready || thigh == null) return;
            TwoBone.Solve(hand.Upper, hand.Lower, hand.Bone, thigh.TransformPoint(laid.At), laid.W);
            Palm(hand, thigh.rotation * laid.Turned, laid.W);
        }

        /// <summary>Which way is over a thigh: up when it lies, forward when it stands.</summary>
        private Vector3 Upward(Vector3 along) => Vector3.ProjectOnPlane(Vector3.up + _facing * Vector3.forward, along).normalized;
        private const float NearHip = 0.45f, NearKnee = 0.85f;

        /// <summary>The cloth's height over the thigh's bone on top of it, near the hip and near the knee (m), from the body's own points as they are now.</summary>
        private Vector2 Cloth(BodySkin.Part part, Vector3 hip, Vector3 knee)
        {
            var along = knee - hip; var len = along.magnitude; if (len < 0.1f) return new Vector2(0.085f, 0.07f);
            along /= len; var top = Upward(along); var r = Vector2.zero;
            for (var i = _skin.Begin(part); i < _skin.End(part); i++)
            {
                var d = _skin.P[i] - hip; var s = Vector3.Dot(d, along) / len; d -= along * (s * len);
                var h = Vector3.Dot(d, top); if (h < 0.85f * d.magnitude) continue;
                if (Mathf.Abs(s - NearHip) < 0.15f) r.x = Mathf.Max(r.x, h);
                if (Mathf.Abs(s - NearKnee) < 0.15f) r.y = Mathf.Max(r.y, h);
            }
            if (r.x < 0.03f) r.x = 0.085f;
            if (r.y < 0.03f) r.y = 0.8f * r.x;
            return r;
        }

        /// <summary>One hand as the clip has it on its thigh (<paramref name="at"/>, beside a thigh that goes <paramref name="way"/>), on this body's: as far along and as far
        /// round, on its own cloth, the palm on it as there; or in a gesture, the arm as the gesture has it on its chest.</summary>
        private void Lay(Hand hand, int arm, SeatPose.Lying at, Vector3 way, Vector3 hip, Vector3 knee, Vector2 cloth, float w, Vector3 wrist, ref float free)
        {
            var u = knee - hip; var len = u.magnitude; if (len < 0.1f) return;
            u /= len; var top = Upward(u); var outward = Vector3.Cross(top, u) * (Vector3.Dot(Vector3.Cross(top, u), _facing * Vector3.right) > 0f == hand.Left ? -1f : 1f);
            var over = Mathf.Clamp(cloth.x + (cloth.y - cloth.x) * (Mathf.Max(at.Along, 0.1f) - NearHip) / (NearKnee - NearHip), 0.05f, 0.14f) + WristOver;
            over += Mathf.Clamp(at.Off - (_woman ? LiesWomen : LiesMen), -0.008f, 0.04f);
            var place = hip + u * (at.Along * len) + (top * Mathf.Cos(at.Round) + outward * Mathf.Sin(at.Round)) * over;
            var turned = Quaternion.FromToRotation(_facing * way, u) * (_facing * _now.Q[arm + 3]);
            // (a gesture's hand that hangs would hang beside the seat: it stays where it lay, and only one that is lifted goes)
            var chest = _bones[SeatTracks.Chest]; var onto = chest.rotation * Quaternion.Inverse(_stood[SeatTracks.Chest]);
            var lifted = _busy && w > 0f && (chest.position + onto * (wrist - _chestStood)).y - place.y > (free > 0f ? Lowers : Lifts);
            free = Mathf.MoveTowards(free, lifted ? 1f : 0f, Time.deltaTime * ToGesture); var share = Ease(free);
            if (share > 0f) for (var i = arm; i < arm + 4; i++) _bones[i].rotation = Quaternion.Slerp(_bones[i].rotation, onto * _stood[i], share);
            w *= 1f - share; if (w <= 1e-3f) return;
            TwoBone.Solve(hand.Upper, hand.Lower, hand.Bone, place, w, hand.Lower.position);
            Palm(hand, turned, w);
        }

        /// <summary>Turns a hand to where it is to lie.</summary>
        private static void Palm(Hand hand, Quaternion rot, float w)
        {
            // (the palm is turned down by the forearm as in life, not by the wrist alone)
            var line = (hand.Bone.position - hand.Lower.position).normalized; var q = rot * Quaternion.Inverse(hand.Bone.rotation);
            var roll = 2f * Mathf.Atan2(Vector3.Dot(new Vector3(q.x, q.y, q.z), line), q.w) * Mathf.Rad2Deg; roll = Mathf.DeltaAngle(0f, roll);
            var was = hand.Bone.rotation; hand.Lower.rotation = Quaternion.AngleAxis(0.6f * w * Mathf.Clamp(roll, -100f, 100f), line) * hand.Lower.rotation;
            hand.Bone.rotation = Quaternion.Slerp(was, rot, w);
        }

    }
}
