using SecondFace.Core.World;
using SecondFace.Game.Fighting;
using SecondFace.Game.People;
using SecondFace.Game.World;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// How somebody sits down on a chair or a stool, sits there and gets up (V199, V208). The two captures were made on seats of their own and are
    /// short loops with a leg's movement in them; the body was carried to its seat in 0.6 s with the feet sliding under it, and seated the men drew
    /// both feet back and out again every six seconds. Real people turn their back to the seat, leave their feet where they stand, lean forward and
    /// let the hips down, and come up the same way (1.6 s at a preferred speed, the trunk some 38 degrees forward: van Lummel et al. 2018). So here:
    /// the body steps round to its place in front of the seat (<see cref="FootPlant"/> steps the feet), then the hips go down onto the seat's own
    /// height for this body with the feet on the very places they stood on, and stay there until it gets up. The captures give the trunk and the
    /// arms alone, from their still stretch; the hands come to lie on this body's own thighs (the captures' lay far out to the sides, most
    /// likely on a chair's arms, and on knees set wide: here on nothing). Sitting on the ground has no seat and is left to the walker as it was.
    /// </summary>
    // (-21: after the seat's turn (-31) and the stance's width (-25), before the foot plant (-20), the head, the hands and the arms' clearance)
    [DefaultExecutionOrder(-21)]
    public sealed class SeatFit : MonoBehaviour, WorldOrigin.IRebase
    {
        public enum Stage { None, Round, Wait, Down, Seated, Up }

        /// <summary>How long letting oneself down and getting up take (s).</summary>
        public const float DownTime = 1.6f, UpTime = 1.6f;
        /// <summary>The trunk's lean at its furthest, the capture's own with it (the men's sit bent forward by some 25 degrees), how much of what is
        /// added the pelvis takes (the chest the rest), what the neck and the arms give back.</summary>
        public const float Lean = 38f, LeanAt = 0.55f, OfPelvis = 0.6f, NeckBack = 0.6f, ArmsBack = 0.85f;
        /// <summary>The trunk of whoever sits (degrees forward of upright, the line from the hips to the neck): on a stool, and in a gesture on either seat; on a
        /// chair against its back; and how far each person sits to either side of that. The captures sat on seats of their own: the men bent 20 degrees forward over
        /// their knees, the women fell back by 20 onto a back that is not there ("they look unnatural sitting leaning forward with arms held out", the owner,
        /// 2026-12-29). Healthy adults sit on a stool with 93 degrees (men) and 102 (women) between the trunk and the thigh, SD 9.6 (Chen and Zhang, Appl.
        /// Sci. 2025, 15, 7239): upright. The spine takes this share of the turn, the chest the rest, and the neck gives it back: the head stays level.</summary>
        public const float Upright = 3f, AtBack = -3f, OwnLean = 2f, OfSpine = 0.7f;
        /// <summary>How far back of upright a seated pelvis is tilted (degrees). The women's capture has it some 30 forward with the chest 35 back: the
        /// small of the back bent the wrong way by more than 50 degrees and pushed the belly out, and every seated woman looked with child (sit pick 4).
        /// From standing to sitting real people's turns back by 16.4 (SD 8.8, 143 healthy adults, Sun et al., Global Spine J 2022); the men's
        /// capture has it some 21 back and stays as it is.</summary>
        public const float PelvisBack = 16f;
        /// <summary>How far over its place on the thigh a gesture has to lift a wrist before that hand leaves it, and where it comes back (m).</summary>
        public const float Lifts = 0.04f, Lowers = -0.02f;
        /// <summary>How far in front of the seated hips the feet stand (m), and how fast somebody shuffles back to there (m/s).</summary>
        public const float Feet = 0.32f, Shuffle = 0.35f;
        /// <summary>A resting arm: the upper arm hangs from the shoulder, this far ahead of the vertical (each arm of each person its own way, more or less) and this
        /// far out from the side (degrees), and the forearm lies down onto the thigh from there; so the wrist comes to lie where this body's own arm brings it, and
        /// never past <see cref="Far"/>. Placed by a share of the thigh, the hands pulled the arms after them.</summary>
        public const float HangAhead = 8f, HangOwn = 7f, HangAside = 7f, Far = 0.65f;
        /// <summary>How far a seated man's and a seated woman's thighs are turned out from the feet's own line, and each leg's own way more or less (degrees). With
        /// both thighs straight ahead and the shoulders wider than the hips, everybody's hands met in the lap (sit pick 7).</summary>
        public const float ThighsMen = 11f, ThighsWomen = 3f, ThighOwn = 5f;
        /// <summary>How far out of the thigh's middle line a wrist lies (m).</summary>
        public const float WristOut = 0.025f;
        /// <summary>The height of the wrist's joint over the cloth (m); from where on the way down the hands go there; how much of a hanging hand's curl the
        /// fingers keep.</summary>
        public const float WristOver = 0.03f, HandsFrom = 0.18f, LapCurl = 0.45f;

        /// <summary>The pelvis bone over this body's seat (m; Core <see cref="Sitting.PelvisOf"/>).</summary>
        public float Pelvis = Sitting.Pelvis;
        /// <summary>The seat's height over the floor (m; 0: no seat), and where the pelvis goes along the body's own front (m, from the body's place).</summary>
        public float Top, Along;
        public Stage At { get; private set; }
        /// <summary>Between standing (0) and seated (1).</summary>
        public float In { get; private set; }

        public Vector3 SeenL, SeenR, OutL, OutR; public float SeenW, SeenFree;   // TEMP sit pick 6's record
        private Animator _a;
        private Transform _hips, _spine, _chest, _neck, _armL, _armR, _footL, _footR, _toeL, _toeR, _mover;
        private BodySkin _skin; private SoleSkin _whole; private FootPlant _plant;
        private Vector3 _seat, _stand, _from, _pinL, _pinR; private Quaternion _turn, _facing;
        private float _yawL, _yawR, _t, _roundTime, _theta; private string _state; private bool _upAfter;
        private Transform _thighL, _thighR, _kneeL, _kneeR; private Hand _handL, _handR; private HandPose _fingers; private int _gestures = -1;
        /// <summary>Where a hand was laid this frame, in its thigh's own frame, and how much of it lies there (0: it is free).</summary>
        private struct Laid { public Vector3 At; public Quaternion Turned; public float W; }
        private ArmClearance _clear; private int _own;
        /// <summary>Each person's own way, the same every time (0 to 1; another <paramref name="k"/>, another habit).</summary>
        private float Own(int k) => (_own / k % 100) / 99f;
        /// <summary>How far forward this person's trunk is as they sit here (degrees).</summary>
        private float Sits => (Top >= Sitting.ChairTop ? AtBack : Upright) + OwnLean * (2f * Own(3) - 1f);
        // (the cloth's height over each thigh's bone, near the hip and near the knee: as it lies now, and as it was last felt)
        private Vector2 _overL, _overR, _feltL, _feltR; private Laid _laidL, _laidR; private int _felt; private float _free, _freeL, _freeR, _pitch; private bool _busy;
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
        public static void OnChair(Animator a) => On(a, Sitting.ChairTop, -0.08f);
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
            if (_a == null || !_a.isHuman) { _hips = null; return; }
            Transform B(HumanBodyBones b) => _a.GetBoneTransform(b);
            _hips = B(HumanBodyBones.Hips); _spine = B(HumanBodyBones.Spine); _chest = B(HumanBodyBones.Chest); _neck = B(HumanBodyBones.Neck);
            _armL = B(HumanBodyBones.LeftUpperArm); _armR = B(HumanBodyBones.RightUpperArm);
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
        public bool Can => Top > 0f && _hips != null && _plant != null && _a.runtimeAnimatorController != null;

        /// <summary>Sits down: <paramref name="mover"/> (the body's own place) ends at <paramref name="seat"/> facing <paramref name="yaw"/>;
        /// <paramref name="atOnce"/>: found seated (a place peopled out of sight).</summary>
        public void Sit(Transform mover, string state, Vector3 seat, float yaw, bool atOnce = false)
        {
            _mover = mover; _state = state; _seat = seat; _facing = Quaternion.Euler(0f, yaw, 0f); _turn = mover.rotation; _from = mover.position; _upAfter = false; _felt = 0; _free = _freeL = _freeR = 0f;
            _own = 7; foreach (var c in mover.name) _own = (_own * 31 + c) % 100003;
            _pitch = Sits;
            _stand = seat + _facing * Vector3.forward * (Along + Feet); _stand.y = _from.y; _t = 0f; _theta = 0f; In = 0f;
            var way = _stand - _from; way.y = 0f;
            _roundTime = Mathf.Max(Mathf.Lerp(0.5f, 1.05f, Quaternion.Angle(_turn, _facing) / 180f), way.magnitude / Shuffle);
            At = Stage.Round;
            if (!atOnce) return;
            // (the feet a little apart and turned out, one a little ahead: each person's own way, the same every time)
            var n = 7; foreach (var c in mover.name) n = (n * 31 + c) % 1000;
            var h = n / 1000f; var size = Mathf.Max(0.5f, _a.transform.lossyScale.y);
            var right = _facing * Vector3.right * (0.10f * size); var ahead = _facing * Vector3.forward * ((h - 0.5f) * 0.08f);
            _pinL = _stand - right + ahead; _pinR = _stand + right - ahead; _yawL = yaw - 8f; _yawR = yaw + 8f;
            _plant.enabled = false; mover.SetPositionAndRotation(_seat, _facing);
            _a.Play(state, 0, Mid / Length(state)); In = 1f; At = Stage.Seated;
        }

        /// <summary>Gets up again onto the feet as they stand; on the way down, back from there.</summary>
        public void Rise()
        {
            if (At is Stage.Round or Stage.Wait) { At = Stage.None; return; }
            if (At == Stage.Down) { _t = (1f - In) * UpTime; Cross(Locomotion, UpTime - _t, 0f); At = Stage.Up; return; }
            if (At != Stage.Seated) return;
            _t = 0f; Cross(Locomotion, UpTime, 0f); At = Stage.Up;
        }

        /// <summary>Off the seat at once, wherever it is (a fight, a scene cut).</summary>
        public void Leave()
        {
            if (At == Stage.None) return;
            var stood = At is Stage.Round or Stage.Wait; At = Stage.None; In = 0f;
            if (_fingers != null) _fingers.Curl = 1f;
            if (stood) return;
            _a.Play(Locomotion, 0); if (_mover != null) _mover.position = _stand;
            _plant.enabled = true; _plant.Stand(_pinL, _yawL, _pinR, _yawR);
        }

        private void Cross(int state, float time, float at) => _a.CrossFadeInFixedTime(state, Mathf.Max(0.05f, time), 0, at);

        /// <summary>The captures' still stretch: its middle and half its length (clip seconds; the men's 1.5 to 4.0, the women's 7.4 to 1.0 over the
        /// loop's end, both feet down).</summary>
        private float Mid => _state == "sit" ? 8.6f : 2.75f;
        private float Half => _state == "sit" ? 1.2f : 1.25f;
        private static float Length(string state) => state == "sit" ? 8.8f : 5.0f;

        private void Update()
        {
            if (At == Stage.None || _mover == null || _a == null) return;
            var dt = Time.deltaTime; if (dt <= 0f) return;
            switch (At)
            {
                case Stage.Round:
                {
                    _t += dt / _roundTime; var k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_t));
                    _mover.SetPositionAndRotation(Vector3.Lerp(_from, _stand, k), Quaternion.Slerp(_turn, _facing, k));
                    if (_t >= 1f) { _t = 0f; At = Stage.Wait; }
                    break;
                }
                case Stage.Wait:
                    // (until both feet stand; one that never does is taken where it is)
                    _t += dt;
                    if (!_plant.Stood(out _pinL, out _yawL, out _pinR, out _yawR))
                    {
                        if (_t < 0.8f) break;
                        _pinL = _footL.position; _pinR = _footR.position; _yawL = Yaw(_footL, _toeL); _yawR = Yaw(_footR, _toeR);
                    }
                    _plant.enabled = false; _t = 0f; In = 0f; At = Stage.Down;
                    _a.CrossFadeInFixedTime(_state, DownTime, 0, Mathf.Repeat(Mid - DownTime, Length(_state)));
                    break;
                case Stage.Down:
                    _t += dt; In = Mathf.Clamp01(_t / DownTime); Place();
                    if (In >= 1f) { _theta = 0f; At = Stage.Seated; }
                    break;
                case Stage.Seated:
                    // (to and fro over the still stretch, at the capture's own pace in its middle)
                    _theta += dt / Half;
                    if (!_a.IsInTransition(0)) _a.Play(_state, 0, Mathf.Repeat(Mid + Half * Mathf.Sin(_theta), Length(_state)) / Length(_state));
                    break;
                case Stage.Up:
                    _t += dt; In = 1f - Mathf.Clamp01(_t / UpTime); Place();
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
            var p = In; var back = Ease(p / 0.5f); var down = Ease((p - 0.04f) / 0.54f);
            var fwd = _facing * Vector3.forward; var right = _facing * Vector3.right;
            _plant.Level(1f - back);
            Settle(p, fwd, right);
            // over the feet as it stood, over the seat's middle once seated
            var own = _hips.position + (_stand - _mover.position); var over = _seat + fwd * Along;
            _hips.position = new Vector3(Mathf.Lerp(own.x, over.x, back), own.y, Mathf.Lerp(own.z, over.z, back));
            var q = p < LeanAt ? 0.5f * p / LeanAt : 0.5f + 0.5f * (p - LeanAt) / (1f - LeanAt);
            var s = Mathf.Sin(q * Mathf.PI); var lean = s * s * (Lean - Pitch(fwd));
            if (Mathf.Abs(lean) > 0.01f)
            {
                Turn(_hips, lean * OfPelvis, right); Turn(_chest, lean * (1f - OfPelvis), right);
                Turn(_neck, -lean * NeckBack, right); Turn(_armL, -lean * ArmsBack, right); Turn(_armR, -lean * ArmsBack, right);
            }
            // (the trunk before the legs: on these skeletons the thighs hang from the spine; turned after them it took them along, feet off the floor)
            _busy = _gestures >= 0 && (_a.IsInTransition(_gestures) || !_a.GetCurrentAnimatorStateInfo(_gestures).IsName("none"));
            Trunk(p, fwd, right);
            // as high as both legs stand straight, and from there down to the seat
            var need = _plant.Over(_pinL, _pinR); var high = float.IsInfinity(need) ? _hips.position.y : _hips.position.y - need;
            var low = _seat.y + Top + Pelvis + (Top >= Sitting.ChairTop ? Sitting.OverChair : 0f);
            var at = _hips.position; at.y = Mathf.Lerp(high, low, down); _hips.position = at;
            // (the knees go out as the hips come down)
            var apart = _state == "sit" ? ThighsWomen : ThighsMen; var open = Ease(p);
            _plant.Legs(_pinL, _yawL, _pinR, _yawR, open * (apart + ThighOwn * (2f * Own(5) - 1f)), open * (apart + ThighOwn * (2f * Own(17) - 1f)));
            Hands(p);
            if (_clear != null || TryGetComponent(out _clear)) _clear.Lap(_laidL.W, _laidR.W);
            SeenL = _handL.Bone.position; SeenR = _handR.Bone.position; SeenFree = _free; SeenW = Ease((p - HandsFrom) / (1f - HandsFrom));   // TEMP sit pick 6's record
        }

        /// <summary>How far forward the trunk leans (degrees from upright, the line from the hips to the neck).</summary>
        private float Pitch(Vector3 fwd)
        {
            if (_neck == null) return 0f;
            var d = _neck.position - _hips.position; return Mathf.Atan2(Vector3.Dot(d, fwd), d.y) * Mathf.Rad2Deg;
        }

        /// <summary>The capture's own pose set right before anything is added to it: the pelvis no further forward than a seated one is, the trunk over it upright
        /// (<see cref="Sits"/>), the head as level as the capture has it (in a gesture as the gesture has it on its trunk).</summary>
        private void Settle(float p, Vector3 fwd, Vector3 right)
        {
            var share = Ease(p); if (share <= 0f || _spine == null) return;
            var up = _hips.rotation * _plant.HipsUp; var tip = share * Mathf.Min(0f, -PelvisBack - Mathf.Atan2(Vector3.Dot(up, fwd), up.y) * Mathf.Rad2Deg);
            if (_state == "sit" && tip < 0f) { Turn(_hips, tip, right); Turn(_spine, -tip, right); }
            for (var k = 0; k < 2; k++)
            {
                var by = share * (Sits - Pitch(fwd));
                Turn(_spine, OfSpine * by, right); Turn(_chest, (1f - OfSpine) * by, right); Turn(_neck, -by * (1f - Ease(_free)), right); if (share < 0.999f) break;
            }
        }

        /// <summary>In a gesture the trunk goes from how it sat to upright, and back after it.</summary>
        private void Trunk(float p, Vector3 fwd, Vector3 right)
        {
            _free = Mathf.MoveTowards(_free, _busy ? 1f : 0f, Time.deltaTime * 2.5f);
            if (_free <= 0f) { if (At == Stage.Seated) _pitch = Pitch(fwd); return; }
            // (as a gesture fades out its trunk gives way to the sit's own, so the last of this has nothing left to do)
            var to = Mathf.Lerp(_pitch, Upright, Ease(_free)); var share = Mathf.Clamp01(_free * 4f) * Ease(p);
            for (var k = 0; k < 2; k++) { var by = share * (to - Pitch(fwd)); Turn(_spine, OfSpine * by, right); Turn(_chest, (1f - OfSpine) * by, right); if (share < 0.999f) break; }
        }

        /// <summary>The hands on the thighs, but for one a gesture lifts: they come there as the body reaches the seat and leave as it rises.</summary>
        private void Hands(float p)
        {
            if (!_handL.Ready || !_handR.Ready || _thighL == null || _kneeL == null || _thighR == null || _kneeR == null) return;
            var w = Ease((p - HandsFrom) / (1f - HandsFrom));
            if (_fingers != null) _fingers.Curl = Mathf.Lerp(1f, LapCurl, w * (1f - Ease(Mathf.Max(_freeL, _freeR))));
            if (p <= HandsFrom) return;
            // (felt twice: as the hands set off, and seated)
            var want = At == Stage.Seated ? 2 : 1;
            if (_felt < want)
            {
                var first = _felt == 0; _felt = want;
                var ready = _skin != null && _skin.Ready; if (ready) _skin.Pose();
                _feltL = ready ? Cloth(BodySkin.Part.ThighL, _thighL.position, _kneeL.position) : new Vector2(0.085f, 0.07f);
                _feltR = ready ? Cloth(BodySkin.Part.ThighR, _thighR.position, _kneeR.position) : new Vector2(0.085f, 0.07f);
                if (first) { _overL = _feltL; _overR = _feltR; }
            }
            _overL = Vector2.MoveTowards(_overL, _feltL, 0.1f * Time.deltaTime); _overR = Vector2.MoveTowards(_overR, _feltR, 0.1f * Time.deltaTime);
            // (no two hands lie alike)
            Lay(_handL, _thighL.position, _kneeL.position, _overL, HangAhead + HangOwn * (2f * Own(1) - 1f), Mathf.Lerp(16f, 38f, Own(7)), w, ref _freeL);
            _laidL = Kept(_handL, _thighL, w * (1f - Ease(_freeL)));
            Lay(_handR, _thighR.position, _kneeR.position, _overR, HangAhead + HangOwn * (2f * Own(13) - 1f), Mathf.Lerp(16f, 38f, Own(29)), w, ref _freeR);
            _laidR = Kept(_handR, _thighR, w * (1f - Ease(_freeR)));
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

        /// <summary>One hand on its thigh, palm down, the fingers <paramref name="turn"/> degrees inward of the thigh's line, at the end of an arm that hangs from its
        /// shoulder <paramref name="ahead"/> degrees ahead of the vertical, bent at the elbow.</summary>
        private void Lay(Hand hand, Vector3 hip, Vector3 knee, Vector2 cloth, float ahead, float turn, float w, ref float free)
        {
            if (w <= 1e-3f) return;
            var u = knee - hip; var len = u.magnitude; if (len < 0.1f) return;
            u /= len; var top = Upward(u); var slope = (cloth.y - cloth.x) / ((NearKnee - NearHip) * len);
            var inward = Vector3.ProjectOnPlane(Vector3.ProjectOnPlane(_facing * Vector3.right * (hand.Left ? 1f : -1f), top), u).normalized;
            Vector3 Wrist(float s) => hip + u * (s * len) + top * (cloth.x + slope * (s - NearHip) * len + WristOver) - inward * WristOut;
            var from = hand.Upper.position; var upper = (hand.Lower.position - from).magnitude; var fore = (hand.Bone.position - hand.Lower.position).magnitude;
            float f = ahead * Mathf.Deg2Rad, o = HangAside * Mathf.Deg2Rad;
            var elbow = from + upper * (Mathf.Cos(o) * (Vector3.down * Mathf.Cos(f) + _facing * Vector3.forward * Mathf.Sin(f)) + Mathf.Sin(o) * (_facing * (hand.Left ? Vector3.left : Vector3.right)));
            // (from beside the elbow down the thigh to where the forearm just reaches its top)
            float share = Mathf.Clamp(Vector3.Dot(elbow - hip, u) / len, 0.1f, Far), far = Far;
            for (var k = 0; k < 14; k++) { var mid = 0.5f * (share + far); if ((Wrist(mid) - elbow).magnitude > fore) far = mid; else share = mid; }
            // (a gesture's hand that hangs would hang beside the seat: it stays where it lay, and only one that is lifted goes)
            var lifted = _busy && hand.Bone.position.y - Wrist(share).y > (free > 0f ? Lowers : Lifts);
            free = Mathf.MoveTowards(free, lifted ? 1f : 0f, Time.deltaTime * 2.5f); w *= 1f - Ease(free); if (w <= 1e-3f) return;
            var a = turn * Mathf.Deg2Rad; var fingers = (u * Mathf.Cos(a) + inward * Mathf.Sin(a) + top * (slope * Mathf.Cos(a))).normalized;
            var across = Vector3.ProjectOnPlane(inward * Mathf.Cos(a) - u * Mathf.Sin(a), fingers).normalized;
            var palm = Vector3.Cross(fingers, across); if (Vector3.Dot(palm, top) > 0f) palm = -palm;
            var rot = Quaternion.LookRotation(across, palm) * Quaternion.Inverse(hand.Frame);
            TwoBone.Solve(hand.Upper, hand.Lower, hand.Bone, Wrist(share), w, elbow);
            Palm(hand, rot, w);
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

        private static void Turn(Transform bone, float by, Vector3 about) { if (bone != null) bone.rotation = Quaternion.AngleAxis(by, about) * bone.rotation; }
    }
}
