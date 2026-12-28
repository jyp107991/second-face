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
    /// arms alone, from their still stretch. Sitting on the ground has no seat and is left to the walker as it was.
    /// </summary>
    // (-21: after the seat's turn (-31) and the stance's width (-25), before the foot plant (-20), the head, the hands and the arms' clearance)
    [DefaultExecutionOrder(-21)]
    public sealed class SeatFit : MonoBehaviour, WorldOrigin.IRebase
    {
        public enum Stage { None, Round, Wait, Down, Seated, Up }

        /// <summary>How long letting oneself down and getting up take (s).</summary>
        public const float DownTime = 1.6f, UpTime = 1.6f;
        /// <summary>The trunk's lean at its furthest, how much of it the pelvis takes (the chest the rest), what the neck and the arms give back.</summary>
        public const float Lean = 38f, LeanAt = 0.55f, OfPelvis = 0.6f, NeckBack = 0.6f, ArmsBack = 0.85f;
        /// <summary>How far in front of the seated hips the feet stand (m), and how fast somebody shuffles back to there (m/s).</summary>
        public const float Feet = 0.32f, Shuffle = 0.35f;

        /// <summary>The pelvis bone over this body's seat (m; Core <see cref="Sitting.PelvisOf"/>).</summary>
        public float Pelvis = Sitting.Pelvis;
        /// <summary>The seat's height over the floor (m; 0: no seat), and where the pelvis goes along the body's own front (m, from the body's place).</summary>
        public float Top, Along;
        public Stage At { get; private set; }
        /// <summary>Between standing (0) and seated (1).</summary>
        public float In { get; private set; }

        private Animator _a;
        private Transform _hips, _chest, _neck, _armL, _armR, _footL, _footR, _toeL, _toeR, _mover;
        private BodySkin _skin; private SoleSkin _whole; private FootPlant _plant;
        private Vector3 _seat, _stand, _from, _pinL, _pinR; private Quaternion _turn, _facing;
        private float _yawL, _yawR, _t, _roundTime, _theta; private string _state; private bool _upAfter;
        private static readonly int Locomotion = Animator.StringToHash("Locomotion");

        public static SeatFit Of(Animator a) => a != null && a.TryGetComponent<SeatFit>(out var fit) ? fit : null;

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
            _hips = B(HumanBodyBones.Hips); _chest = B(HumanBodyBones.Chest); _neck = B(HumanBodyBones.Neck);
            _armL = B(HumanBodyBones.LeftUpperArm); _armR = B(HumanBodyBones.RightUpperArm);
            _footL = B(HumanBodyBones.LeftFoot); _toeL = B(HumanBodyBones.LeftToes); _footR = B(HumanBodyBones.RightFoot); _toeR = B(HumanBodyBones.RightToes);
            TryGetComponent(out _skin); TryGetComponent(out _whole); TryGetComponent(out _plant);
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
            _mover = mover; _state = state; _seat = seat; _facing = Quaternion.Euler(0f, yaw, 0f); _turn = mover.rotation; _from = mover.position; _upAfter = false;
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
            // (bones the Animator did not write this frame keep the pose last drawn, fitted already: SeatTurn's rule)
            if (At is not (Stage.Down or Stage.Seated or Stage.Up) || _hips == null || !_a.enabled || !Drawn.Written(_a)) return;
            var p = In; var back = Ease(p / 0.5f); var down = Ease((p - 0.04f) / 0.54f);
            var fwd = _facing * Vector3.forward; var right = _facing * Vector3.right;
            _plant.Level(1f - back);
            // over the feet as it stood, over the seat's middle once seated
            var own = _hips.position + (_stand - _mover.position); var over = _seat + fwd * Along;
            _hips.position = new Vector3(Mathf.Lerp(own.x, over.x, back), own.y, Mathf.Lerp(own.z, over.z, back));
            var q = p < LeanAt ? 0.5f * p / LeanAt : 0.5f + 0.5f * (p - LeanAt) / (1f - LeanAt);
            var s = Mathf.Sin(q * Mathf.PI); var lean = Lean * s * s;
            if (lean > 0.01f)
            {
                Turn(_hips, lean * OfPelvis, right); Turn(_chest, lean * (1f - OfPelvis), right);
                Turn(_neck, -lean * NeckBack, right); Turn(_armL, -lean * ArmsBack, right); Turn(_armR, -lean * ArmsBack, right);
            }
            // as high as both legs stand straight, and from there down to the seat
            var need = _plant.Over(_pinL, _pinR); var high = float.IsInfinity(need) ? _hips.position.y : _hips.position.y - need;
            var low = _seat.y + Top + Pelvis + (Top >= Sitting.ChairTop ? Sitting.OverChair : 0f);
            var at = _hips.position; at.y = Mathf.Lerp(high, low, down); _hips.position = at;
            _plant.Legs(_pinL, _yawL, _pinR, _yawR);
        }

        private static void Turn(Transform bone, float by, Vector3 about) { if (bone != null) bone.rotation = Quaternion.AngleAxis(by, about) * bone.rotation; }
    }
}
