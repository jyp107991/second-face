using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace SecondFace.Tests
{
    /// <summary>
    /// The motion and posture gate's instrument (docs/PEOPLE_MOTION.md §2): on one person, after everything the game does
    /// to the pose each frame (the animation, its IK, the arm clearance and the hands, which run in LateUpdate before
    /// this), measures every frame the arms, elbows, fingers, shoulders, head and feet, and at <see cref="BakeHz"/> the
    /// skinned mesh itself (soles against the ground, hands against the thighs, a hand or forearm inside the body). The
    /// measures are filed under <see cref="State"/>; <see cref="Kind"/> says which apply (null: none, a blend between
    /// states). Calibrated before the first animation frame from the avatar's own neutral pose (all muscles zero: the
    /// head and chest facing the body's front, upright; limbs apart for telling the mesh's parts).
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public sealed class MotionProbe : MonoBehaviour
    {
        public enum K { Stand, Gesture, Turn, Walk }

        public string Person;
        /// <summary>TEMP ease record: this frame's deepest drawn contact, told in words, and where it is.</summary>
        public string DrawnWhere; public Vector3 DrawnPoint;
        public string State;
        public K? Kind;
        /// <summary>The ground the soles are measured against (rays hit only these).</summary>
        public Collider[] Ground = new Collider[0];
        public float BakeHz = 8f;

        /// <summary>state → measure → values (degrees, centimetres, cm/s, or a ratio).</summary>
        public readonly Dictionary<string, Dictionary<string, List<float>>> Samples = new();
        public string Error { get; set; }
        /// <summary>Per state, the deepest a hand or forearm went into the body, and where (for the report).</summary>
        public readonly Dictionary<string, (float, string)> WorstClip = new();
        /// <summary>Per state, the furthest a resting hand stood off the hip or thigh past A4's limit, and where (for the
        /// report: the gate's nearest hand and body vertices, and what the game's skin read then).</summary>
        public readonly Dictionary<string, (float, string)> WorstHand = new();
        private float _traceA4L = -1f, _traceA4R = -1f;   // the hands' last sampled gaps (cm), for the trace
        private float _traceOutL, _traceFwdL, _traceOutR, _traceFwdR;   // the upper arms' lean out and forward (degrees), for the trace
        private string _traceK = ",,,";   // the knees' bend and their turn in (degrees), for the trace

        private Animator _a;
        private HumanPoseHandler _hp;
        private HumanPose _pose;
        private Transform _root, _head, _chest, _hips;
        private Quaternion _faceOff = Quaternion.identity, _chestOff = Quaternion.identity, _hipsOff = Quaternion.identity;
        private int _shoulderL = -1, _shoulderR = -1;
        private SkinnedMeshRenderer _smr;
        private byte[] _seg;
        private bool[] _armLow;
        private Vector3[] _bindNormals;
        /// <summary>How well the game's skin points (BodySkin) lie on the mesh, at calibration (for the report).</summary>
        public string SkinFit, SkinWhy;
        private readonly List<(int I, int Near, float Depth)> _candidates = new();
        // the arm clearance's own view, per state (for the report: why the arms are where they are)
        public readonly Dictionary<string, (int N, int Resting, double[] Sum)> ArmDiag = new();
        /// <summary>Where each arm's nearest contact with the body is, once per resting state (arm point, body point, the
        /// body point's part, layer offset and facing, in the body's frame about the hips, cm).</summary>
        public readonly Dictionary<string, string> ArmWhere = new();
        /// <summary>Walking: each state's widest arm swing (degrees from down), and its forward/back and sideways parts.</summary>
        public readonly Dictionary<string, (float A, float Sag, float Side, string Arm)> SwingPeak = new();

        private string Where()
        {
            var skin = GetComponent<SecondFace.Game.People.BodySkin>();
            if (skin == null || !skin.Ready) return "no skin";
            var parts = new List<string>();
            string[] names = { "L push", "L hand", "R push", "R hand" };
            for (var q = 0; q < 4; q++) parts.Add(Where(q, names[q]));
            return string.Join("; ", parts);
        }

        /// <summary>One of the game's last arm-to-body points (0 left push, 1 left hand, 2 right push, 3 right hand).</summary>
        private string Where(int q, string name)
        {
            var skin = GetComponent<SecondFace.Game.People.BodySkin>();
            if (skin == null || !skin.Ready || _ac == null) return $"{name} no skin";
            var inv = Quaternion.Inverse(_root.rotation);
            string L(Vector3 w) { var v = inv * (w - _hips.position) * 100f; return $"({v.x:0},{v.y:0},{v.z:0})"; }
            string N(Vector3 n) { var v = inv * n; return $"({v.x:0.0},{v.y:0.0},{v.z:0.0})"; }
            int a = _ac.DiagAt[q * 2], b = _ac.DiagAt[q * 2 + 1];
            if (a < 0 || b < 0 || a >= skin.Count || b >= skin.Count) return $"{name} none";
            var why = name.EndsWith("push") ? $" [judged by: {skin.ExplainDepth(_ac.PushAt[q / 2], _hips.position, _root.rotation)}]" : "";
            return $"{name} {skin.PartOf(a)} {L(skin.P[a])} -> {skin.PartOf(b)} {L(skin.P[b])} off {skin.Off(b) * 100f:0.0} n {N(skin.N[b])} d {(skin.P[a] - skin.P[b]).magnitude * 100f:0.0}{why}";
        }
        private SecondFace.Game.People.ArmClearance _ac;
        private float _traceA1L, _traceA1R;   // the upper arms from down this frame, for the trace
        private int[] _bodyTris;
        private Vector3[] _cv;
        private float[] _tyLo, _tyHi;
        private float _planeMax;
        private Vector3[] _tLo, _tHi;

        /// <summary>The body's torso and thighs as they are posed now (their triangles, and each one's height range).</summary>
        private void Collide(Vector3[] v)
        {
            if (_bodyTris == null)
            {
                var all = _baked.triangles;
                var keep = new List<int>();
                bool Body(int i) { var s = (Part)_seg[i]; return s == Part.Torso || s == Part.ThighL || s == Part.ThighR; }
                for (var t = 0; t + 2 < all.Length; t += 3)
                    if (Body(all[t]) && Body(all[t + 1]) && Body(all[t + 2])) { keep.Add(all[t]); keep.Add(all[t + 1]); keep.Add(all[t + 2]); }
                _bodyTris = keep.ToArray();
                _tyLo = new float[_bodyTris.Length / 3]; _tyHi = new float[_bodyTris.Length / 3];
                _tLo = new Vector3[_bodyTris.Length / 3]; _tHi = new Vector3[_bodyTris.Length / 3];
            }
            _cv = v;
            for (int t = 0, k = 0; t < _bodyTris.Length; t += 3, k++)
            {
                Vector3 a = v[_bodyTris[t]], b = v[_bodyTris[t + 1]], c = v[_bodyTris[t + 2]];
                _tLo[k] = Vector3.Min(a, Vector3.Min(b, c)); _tHi[k] = Vector3.Max(a, Vector3.Max(b, c));
                _tyLo[k] = _tLo[k].y; _tyHi[k] = _tHi[k].y;
            }
        }

        /// <summary>C1's depth (2026-11-18): how far a point lies from the body's drawn surface, the torso's and thighs' own
        /// triangles (the nearest point on any of them; the same triangles <see cref="InBody"/> counts), in m. The three nearest
        /// vertices' planes, the gate's reading before, over-read a convex hip whose vertices stand 4-7 cm apart: a point under
        /// the chord between two vertices is behind both their planes (forearms 0.05-0.15 cm into the drawn surface read
        /// 0.53-0.71 cm, docs/MOTION_ROOT_CAUSE.md §7). <paramref name="within"/>: only triangles whose box is nearer than this.</summary>
        public static float DrawnDepth(Vector3 p, Vector3[] v, int[] tris, Vector3[] lo, Vector3[] hi, float within)
        {
            var best = within * within;
            for (int t = 0, k = 0; t + 2 < tris.Length; t += 3, k++)
            {
                if (lo != null)
                {
                    var g = BoxGap(p, p, lo[k], hi[k]);
                    if (g * g >= best) continue;
                }
                var q = ClosestOnTriangle(p, v[tris[t]], v[tris[t + 1]], v[tris[t + 2]]);
                var d = (q - p).sqrMagnitude;
                if (d < best) best = d;
            }
            return Mathf.Sqrt(best);
        }

        /// <summary>Whether a point is inside a closed mesh: level rays from it (along <paramref name="away"/> and to either side
        /// of it), each counting the surface's crossings within 0.8 m, both faces; odd is in (two rays of three). As
        /// <see cref="InBody"/>, for any mesh (the unit test's).</summary>
        public static bool Inside(Vector3 p, Vector3 away, Vector3[] v, int[] tris)
        {
            away.y = 0f; away = away.sqrMagnitude > 1e-6f ? away.normalized : Vector3.right;
            var votes = 0;
            foreach (var dir in new[] { away, Quaternion.AngleAxis(90f, Vector3.up) * away, Quaternion.AngleAxis(-90f, Vector3.up) * away })
            {
                var crossings = 0;
                for (var t = 0; t + 2 < tris.Length; t += 3)
                    if (Hit(p, dir, v[tris[t]], v[tris[t + 1]], v[tris[t + 2]], 0.8f)) crossings++;
                if ((crossings & 1) == 1) votes++;
            }
            return votes >= 2;
        }

        /// <summary>Whether a point is inside the body's torso and thighs: level rays out from it (away from the body's
        /// middle, and to either side of that), each counting the surface's crossings, both faces, within 0.8 m; odd is
        /// in (two rays of three).</summary>
        private bool InBody(Vector3 p)
        {
            var away = p - _hips.position; away.y = 0f;
            away = away.sqrMagnitude > 1e-6f ? away.normalized : _root.right;
            var votes = 0;
            foreach (var dir in new[] { away, Quaternion.AngleAxis(90f, Vector3.up) * away, Quaternion.AngleAxis(-90f, Vector3.up) * away })
            {
                var crossings = 0;
                for (int t = 0, k = 0; t < _bodyTris.Length; t += 3, k++)
                {
                    if (p.y < _tyLo[k] || p.y > _tyHi[k]) continue;   // a level ray meets only triangles spanning its height
                    if (Hit(p, dir, _cv[_bodyTris[t]], _cv[_bodyTris[t + 1]], _cv[_bodyTris[t + 2]], 0.8f)) crossings++;
                }
                if ((crossings & 1) == 1) votes++;
            }
            return votes >= 2;
        }

        /// <summary>Möller-Trumbore, both faces: does the ray from o along d meet the triangle within max?</summary>
        private static bool Hit(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c, float max)
        {
            var e1 = b - a; var e2 = c - a;
            var q = Vector3.Cross(d, e2);
            var det = Vector3.Dot(e1, q);
            if (Mathf.Abs(det) < 1e-10f) return false;
            var f = 1f / det;
            var sv = o - a;
            var u = f * Vector3.Dot(sv, q);
            if (u < 0f || u > 1f) return false;
            var r = Vector3.Cross(sv, e1);
            var w = f * Vector3.Dot(d, r);
            if (w < 0f || u + w > 1f) return false;
            var t = f * Vector3.Dot(e2, r);
            return t > 1e-5f && t < max;
        }
        private float _ankleSoleL, _ankleSoleR, _toeSoleL, _toeSoleR;
        private Vector3 _prevAnkleL, _prevAnkleR, _prevToeL, _prevToeR, _prevRoot;
        private bool _havePrev;
        private string _minState;
        // F4: this visit's feet (height over the sole, horizontal speed cm/s, side), judged each frame against the lowest
        // each foot has been in the visit so far, so that once the visit ends against its lowest in the whole visit (a
        // foot still in the air when the state began, 7 cm up and stepping, was taken for one bearing weight against the
        // lowest so far and its step counted as a slide, 2026-11-07); _f4Base: the samples of earlier visits, final
        private readonly List<Foot> _f4Now = new();
        private int _f4Base, _f4WasBase;   // (_f4WasBase: the same for F4's reading before 2026-12-26, F4.was)
        /// <summary>Where to write a per-frame trace of the feet (a CSV), for the states whose name starts with <see cref="TraceState"/>.</summary>
        public string TracePath, TraceState;
        /// <summary>The way to the fight's target (flat, world), while a fight's state is measured: the pelvis's and the chest's
        /// yaw against it are FY1 and FY2 (docs/PEOPLE_MOTION.md §2.7; null: not measured).</summary>
        public Vector3? FaceTarget;
        private float _nextBake;
        /// <summary>The probe's own time (s, from 0, the frames' own steps): differences of Time.time, a float whose size
        /// depends on how long the editor took to start, came out a few thousandths apart from run to run.</summary>
        private float _clock;
        private int _bakeCount = int.MaxValue / 2;
        private Mesh _baked;

        private enum Part : byte { None, Torso, Head, UpperArmL, UpperArmR, ForearmL, ForearmR, HandL, HandR, ThighL, ThighR, ShinL, ShinR, FootL, FootR }

        private Transform B(HumanBodyBones b) => _a.GetBoneTransform(b);

        // ---------------------------------------------------------------- the owner's four answers (2026-12-16, binding)
        // docs/PEOPLE_MOTION.md §2.1 F1 F4, §2.7; docs/qa/motion_calibration.md §7, §12. Pure, so MotionGateRuleTests holds them
        // with synthetic motion: what the owner named passes, the real faults still fail.

        /// <summary>A crouch counts only once it is held, as the calibration defines its crouch (docs/qa/motion_calibration.md §7,
        /// tools/qa/calibration/combat_states.py: "hips ≤ 0.70 h0, hips moving under 0.2 m/s, both feet down"): the hips at or below
        /// 0.70 of their standing height, their height over the ground changing under 0.2 m/s, and each foot down, the lower of its
        /// heel and ball sole points under 3 cm over the ground (on the foot's skin since 2026-12-21, Q4: <see cref="SkinLow"/>).
        /// <paramref name="standing"/> is the hips' standing height over the
        /// soles (the bind pose's: the game knows each body's own; the calibration estimates its actor's as the take's p90).</summary>
        public const float CrouchHeldShare = 0.70f, CrouchStillSpeed = 0.2f, FootDownHeight = 0.03f;
        public static bool Held(float hips, float standing, float hipsSpeed, float footL, float footR)
            => standing > 0f && hips <= CrouchHeldShare * standing && Mathf.Abs(hipsSpeed) < CrouchStillSpeed && footL < FootDownHeight && footR < FootDownHeight;
        /// <summary>A fight's crouch state (the gate's set <c>crouch</c>, the long gun's; and <c>cover</c>, every other weapon's, read since batch 3).</summary>
        public static bool Crouch(string state) => state != null && (state.StartsWith("combat:crouch:") || state.StartsWith("combat:cover:"));
        /// <summary>The crouch's limits calibrated on real crouches held (HumanMotionGateTests.CrouchLimits: §7's crouch column);
        /// only these wait for the hold. C1, F1, F4, WG1 and WG2 (the owner's rules and standing's feet) hold over the whole
        /// state, the way down included.</summary>
        public static bool HeldOnly(string measure) => measure is "K1" or "Kb" or "H1" or "H2" or "H3" or "F2" or "F3w" or "A1" or "A2";
        /// <summary>Whether a frame's sample of <paramref name="measure"/> counts in <paramref name="state"/>.</summary>
        public static bool Counts(string state, string measure, bool held) => held || !Crouch(state) || !HeldOnly(measure);
        /// <summary>The same for this person's frame now (the gate's own samples, Kb, ask it).</summary>
        public bool Counts(string state, string measure) => Counts(state, measure, _held, _arrived);
        /// <summary>A guard come back to after a throw (<c>combat:after_throw:melee|unarmed</c>), recorded from the first frame of the crossfade
        /// out of the throw. Its arms' limits (A1, A2) are the guard's, read from people holding a guard (§7: both hands up by the head and
        /// still), and the captured throw ends with both arms hanging; real people raising their arms into a guard fail them too (8 raises of
        /// 8). So the arms count from the crossfade's end on, and every other measure from the first frame (ruled 2026-12-22). No other state is
        /// read so.</summary>
        public static bool ThrownGuard(string state) => state is "combat:after_throw:melee" or "combat:after_throw:unarmed";
        /// <summary>How soon that guard must be held (GH, seconds from the state's first frame to the first with the crossfade over and the
        /// arms within the guard's caps); one that is not fails on this line. 0.80 s is the longest of the real raises found, from the last
        /// frame with both arms hanging to the calibration's first held guard: 8 raises, 2 actors, both women (CMU 144, 113). BORROWED for
        /// the men until there are men's raises: 399 takes searched, none by a man into a fighting guard.</summary>
        public const float GuardHeldWithin = 0.80f;
        /// <summary>Said in every GH row of the verdict, so that whoever reads the number reads this with it.</summary>
        public const string GuardHeldNote = "limit 0.80 s, borrowed: the longest of 8 real raises into a guard, 2 actors, both women; no captured raise into a guard by a man exists here, so the limit stays borrowed";
        /// <summary>The same with a thrown guard's arms: they count once the crossfade is over (<paramref name="arrived"/>).</summary>
        public static bool Counts(string state, string measure, bool held, bool arrived)
            => ThrownGuard(state) && (measure is "A1" or "A2") ? arrived : Counts(state, measure, held);
        private static readonly HashSet<int> Throws = new(SecondFace.Core.Combat.CombatMotion.States.Where(s => s.Gate == "throw").SelectMany(s => new[] { s.AnimName(false), s.AnimName(true) }).Select(Animator.StringToHash));
        private string _arriveIn; private bool _arrived = true, _guarded; private float _since; private int _fullLayer = -2;
        /// <summary>One frame of a guard after a throw, before its arms are sampled: whether the crossfade is over, when the guard is held
        /// (GH), and the arms from the first frame on (A1.first, A2.first: written beside, never judged).</summary>
        private void Arrive(float dt, float a1, float a2)
        {
            if (State != _arriveIn) { _arriveIn = State; _arrived = !ThrownGuard(State); _guarded = false; _since = 0f; } else _since += dt;
            if (!ThrownGuard(State)) return;
            if (_fullLayer == -2) _fullLayer = _a.GetLayerIndex(SecondFace.Core.Combat.CombatMotion.FullLayer);
            if (!_arrived) _arrived = !_a.IsInTransition(_fullLayer) && !Throws.Contains(_a.GetCurrentAnimatorStateInfo(_fullLayer).shortNameHash);
            Add("A1.first", a1); Add("A2.first", a2);
            if (_guarded || !_arrived || !HumanMotionGateTests.GuardArmsIn(a1, a2)) return;
            _guarded = true; Add("GH", _since);
        }
        private bool _held = true, _haveHipsH;
        private float _hipsStand, _prevHipsH;

        /// <summary>A fight's arms are judged by the working arm, per frame max(L, R), as §7 and §8 calibrated their A1 and A2
        /// (combat_states.per_frame); standing's stay pooled, as §3.1 calibrated them (measures.stand_measures).</summary>
        public static bool WorkingArm(string state) => state != null && state.StartsWith("combat:");
        /// <summary>One frame's A1 and A2 samples: by the working arm (max(L, R) each), or both arms pooled.</summary>
        public static void ArmSamples(bool working, float a1L, float a1R, float a2L, float a2R, System.Action<string, float> add)
        {
            if (working) { add("A1", Mathf.Max(a1L, a1R)); add("A2", Mathf.Max(a2L, a2R)); }
            else { add("A1", a1L); add("A2", a2L); add("A1", a1R); add("A2", a2R); }
        }

        /// <summary>A foot's heel and ball sole points over the ground (m) and their horizontal speeds (cm/s) in one frame.</summary>
        public readonly struct Foot
        {
            public readonly float HeelH, HeelV, BallH, BallV; public readonly int Side;
            /// <summary>Q1: the foot's lower sole point over the ground (m; on its skin, Q4) and the ankle's level place (m, world x
            /// and z), the calibration's stance reading (<see cref="Planted"/>).</summary>
            public readonly float Low, AnkleX, AnkleZ;
            /// <summary>(No skin and no ankle given: the lower of the heel and the ball, and an ankle that does not move.)</summary>
            public Foot(float heelH, float heelV, float ballH, float ballV, int side) : this(heelH, heelV, ballH, ballV, side, Mathf.Min(heelH, ballH), 0f, 0f) { }
            public Foot(float heelH, float heelV, float ballH, float ballV, int side, float low, float ankleX, float ankleZ)
            { HeelH = heelH; HeelV = heelV; BallH = ballH; BallV = ballV; Side = side; Low = low; AnkleX = ankleX; AnkleZ = ankleZ; }
        }
        /// <summary>F1: the height of the point that bears the weight, the lower of the heel and the ball (the ball under a raised
        /// heel, the heel under raised toes; a flat foot's lower end).</summary>
        public static float ContactHeight(float heel, float ball) => Mathf.Min(heel, ball);
        /// <summary>F4: the slide of the point that bears the weight: the ball while it is down (a flat foot, a raised heel, a pivot
        /// on the ball), else the heel while it is down (toes raised: heel-only contact), else none (the foot is not bearing).</summary>
        public static float? ContactSlide(bool ballDown, float ballSpeed, bool heelDown, float heelSpeed) => ballDown ? ballSpeed : heelDown ? heelSpeed : null;
        /// <summary>A visit's F4 samples (cm/s). A point is down while it is the foot's lower end (not over the other end by more
        /// than 2 cm: a raised heel leaves the ball, raised toes the heel) and within 2 cm of the lowest it has been in the visit
        /// (as the ankle was before 2026-12-16: a step lifts it off). Since 2026-12-21 (Q1) only while the foot is planted as the
        /// calibration defines a stance (<see cref="Planted"/>): a swinging foot's frames, its lift-off and landing at speed
        /// among them, are not a slide.</summary>
        /// <para><paramref name="steps"/> (2026-12-26, docs/qa/motion_calibration.md §15): in a fight a foot that has just landed from a step, or is about to
        /// lift into one, is not yet, or no longer, a standing foot: those frames are left out (<see cref="StepEdges"/>).</para>
        public static void F4Samples(IReadOnlyList<Foot> visit, List<float> into, float fps, bool steps = false)
        {
            float h0 = float.MaxValue, h1 = float.MaxValue, b0 = float.MaxValue, b1 = float.MaxValue;
            foreach (var f in visit)
                if (f.Side == 0) { h0 = Mathf.Min(h0, f.HeelH); b0 = Mathf.Min(b0, f.BallH); } else { h1 = Mathf.Min(h1, f.HeelH); b1 = Mathf.Min(b1, f.BallH); }
            var planted = new[] { PlantedOf(visit, 0, fps), PlantedOf(visit, 1, fps) };
            if (steps)
                for (var side = 0; side < 2; side++)
                {
                    var ankle = new List<Vector2>(); var low = new List<float>();
                    foreach (var f in visit) if (f.Side == side) { ankle.Add(new Vector2(f.AnkleX, f.AnkleZ)); low.Add(f.Low); }
                    var edge = StepEdges(planted[side], ankle, low, fps);
                    for (var i = 0; i < edge.Length; i++) if (edge[i]) planted[side][i] = false;
                }
            var at = new int[2];
            foreach (var f in visit)
            {
                if (!planted[f.Side][at[f.Side]++]) continue;   // Q1: the swing
                var ballDown = f.BallH <= (f.Side == 0 ? b0 : b1) + 0.02f && f.BallH <= f.HeelH + 0.02f;
                var heelDown = f.HeelH <= (f.Side == 0 ? h0 : h1) + 0.02f && f.HeelH <= f.BallH + 0.02f;
                var v = ContactSlide(ballDown, f.BallV, heelDown, f.HeelV);
                if (v.HasValue) into.Add(v.Value);
            }
        }
        /// <summary>How long a real foot still moves over F4's 10 cm/s once it is down from a step, and how long before it lifts into one: the
        /// MEDIANS of fourteen karate fighters' 123 landings (5 frames of a sixtieth; nine in ten are within 9) and 103 lifts (3; nine in ten within 7), read
        /// by this gate's own rules (tools/qa/calibration/karate.py). The medians, not the longest: half of the real steps would still
        /// have frames counted. A foot over <see cref="PlantedSpeed"/> is not planted at all, so within these frames it can slide no further than
        /// 8 cm landing and 5 lifting (theirs: 17.0 and 8.4 at the 98th percentile).</summary>
        public const float LandingTime = 5f / 60f, LiftingTime = 3f / 60f;
        /// <summary>A step: the foot leaves the floor (its lower sole point over <see cref="PlantedHeight"/>) and comes down over 8 cm from where it left,
        /// as the fighters' steps were counted. A foot that only flickers off the floor, or is dragged along it, has made none, and every
        /// frame of it counts.</summary>
        public const float StepMove = 0.08f;
        /// <summary>One foot's planted frames that belong to a step: the first <see cref="LandingTime"/> after a swing and the last
        /// <see cref="LiftingTime"/> before one, a swing being the frames between two planted runs that lie over <see cref="StepMove"/>
        /// apart, in which the foot was off the floor. The visit's own first and last frames are no step's: nothing before or after them was read.</summary>
        public static bool[] StepEdges(IReadOnlyList<bool> planted, IReadOnlyList<Vector2> ankle, IReadOnlyList<float> low, float fps)
        {
            var n = planted.Count; var edge = new bool[n];
            int land = Mathf.RoundToInt(LandingTime * fps), lift = Mathf.RoundToInt(LiftingTime * fps), end = -1;   // end: the last frame of the run before
            for (var i = 0; i < n; i++)
            {
                if (!planted[i]) continue;
                var off = false;
                if (end >= 0) for (var j = end + 1; j < i; j++) off |= low[j] >= PlantedHeight;
                if (off && (ankle[i] - ankle[end]).magnitude > StepMove)
                {
                    for (var j = i; j < n && j < i + land && planted[j]; j++) edge[j] = true;
                    for (var j = end; j >= 0 && j > end - lift && planted[j]; j--) edge[j] = true;
                }
                end = i;
            }
            return edge;
        }

        // ---------------------------------------------------------------- the frames between two moves
        /// <summary>The measures of a pose a crossfade passes through (the body's own carriage). Contact, the soles, the slide and the hands on the weapon
        /// (C1, F1, F2, F4, WG1, WG2) hold in every frame whatever is shown.</summary>
        public static bool Carriage(string measure) => measure is "K1" or "Kb" or "H1" or "H2" or "H3" or "F3w" or "A1" or "A2";
        /// <summary>Beside each carriage sample of a fight's state, the gate sets of the moves the animator showed in that frame, where one of them is
        /// not the state's own ("guard", "guard|throw"; else null): <see cref="ByWhatIsShown"/>.</summary>
        public readonly Dictionary<string, Dictionary<string, List<string>>> ShownBeside = new();
        private static Dictionary<int, string> _gateOf;
        /// <summary>The sets of the moves shown this frame: the one the fight's layer plays, and while the animator itself blends to
        /// another (Animator.IsInTransition) that one's too.</summary>
        public string Shown()
        {
            if (_fullLayer == -2) _fullLayer = _a != null ? _a.GetLayerIndex(SecondFace.Core.Combat.CombatMotion.FullLayer) : -1;
            if (_fullLayer < 0) return null;
            if (_gateOf == null)
            {
                _gateOf = new Dictionary<int, string>();
                foreach (var s in SecondFace.Core.Combat.CombatMotion.States)
                    if (!string.IsNullOrEmpty(s.Gate)) { _gateOf[Animator.StringToHash(s.AnimName(false))] = s.Gate; _gateOf[Animator.StringToHash(s.AnimName(true))] = s.Gate; }
            }
            _gateOf.TryGetValue(_a.GetCurrentAnimatorStateInfo(_fullLayer).shortNameHash, out var now);
            string next = null;
            if (_a.IsInTransition(_fullLayer)) _gateOf.TryGetValue(_a.GetNextAnimatorStateInfo(_fullLayer).shortNameHash, out next);
            return now == null ? next : next == null || next == now ? now : now + "|" + next;
        }
        /// <summary>Notes what was shown beside the sample just added to <paramref name="list"/>.</summary>
        public void NoteShown(string state, string measure, List<float> list)
        {
            if (state == null || !state.StartsWith("combat:") || !Carriage(measure)) return;
            if (!ShownBeside.TryGetValue(state, out var m)) ShownBeside[state] = m = new Dictionary<string, List<string>>();
            if (!m.TryGetValue(measure, out var l)) m[measure] = l = new List<string>();
            while (l.Count < list.Count - 1) l.Add(null);
            var s = Shown(); var own = state.Split(':')[1];
            l.Add(s == own ? null : s);
        }
        /// <summary>A state's samples as its limits judge them (2026-12-26, docs/PEOPLE_MOTION.md §4): a frame in which the animator shows another move,
        /// alone or blending with this one, is that move's as much as this one's, and is held to EITHER's limits: where it lies within the other's own
        /// p2 to p98 (<paramref name="band"/>: a set's limits of this measure, or null) it counts as a frame within this one's (read at the nearer end of
        /// <paramref name="lo"/> to <paramref name="hi"/>); where it does not, it is judged here as it stands. So a pose that neither move
        /// allows still fails, no limit is widened, and as many frames are judged as before (left out instead, the few bad ones would weigh more).</summary>
        public static List<float> ByWhatIsShown(IReadOnlyList<float> vals, IReadOnlyList<string> shown, System.Func<string, (float Lo, float Hi)?> band, float lo, float hi)
        {
            var read = new List<float>(vals.Count);
            for (var i = 0; i < vals.Count; i++)
            {
                var v = vals[i];
                if (shown != null && i < shown.Count && shown[i] != null && (v < lo || v > hi))
                    foreach (var set in shown[i].Split('|')) { var b = band(set); if (b.HasValue && vals[i] >= b.Value.Lo && vals[i] <= b.Value.Hi) v = Mathf.Clamp(vals[i], lo, hi); }
                read.Add(v);
            }
            return read;
        }

        /// <summary>A sole point rigid on its foot bone: the ankle and the foot's rotation now, the point's offset in the bind.</summary>
        public static Vector3 OnFoot(Vector3 ankle, Quaternion foot, Vector3 local) => ankle + foot * local;


        // ---------------------------------------------------------------- the owner's answers of 2026-12-21 (binding)
        // docs/PEOPLE_MOTION.md §4 (2026-12-21). Q3 "Across the hips": the stance's width across the pelvis's front as the calibration
        // reads it. Q4 "Yes, from the skin": the heel's and the ball's contact read on the foot's skin. Q1 "Yes, leave them out": a
        // swinging foot's frames leave the feet's slide (F4) and height (F1, F2), a swing being what the calibration's planted foot
        // is not. Pure where they can be, so MotionGateRuleTests holds them.

        /// <summary>Q3: the body's front as tools/qa/calibration/measures.py body_front 'stand' reads it (:53-58): the pelvis's
        /// forward each frame, level and unit; its centred moving average over <see cref="FrontWindow"/> s (moving_avg :41-50: w =
        /// int(3 s × fps) samples, from i − w/2 to i + w/2, fewer at the run's ends); that mean, level and unit.</summary>
        public const float FrontWindow = 3f;
        /// <summary>moving_avg's w at <paramref name="fps"/> frames a second.</summary>
        public static int FrontFrames(float fps) => Mathf.Max(1, Mathf.FloorToInt(FrontWindow * fps + 1e-3f));
        /// <summary>moving_avg at frame <paramref name="i"/> of a run of <paramref name="n"/> fronts, from their prefix sums
        /// (<paramref name="sx"/>[j], <paramref name="sz"/>[j]: the first j fronts' x and z summed), level and unit (zero if none).</summary>
        public static Vector3 Smoothed(IReadOnlyList<double> sx, IReadOnlyList<double> sz, int i, int n, int w)
        {
            int a = Mathf.Max(0, i - w / 2), b = Mathf.Min(n, i + w / 2 + 1);
            if (b <= a) return Vector3.zero;
            var v = new Vector3((float)((sx[b] - sx[a]) / (b - a)), 0f, (float)((sz[b] - sz[a]) / (b - a)));
            return v.sqrMagnitude > 1e-12f ? v.normalized : Vector3.zero;
        }
        /// <summary>F3w (cm): the ankles' line across a body front, as measures.legs reads it (:96-97: |d · the front's level side| × 100).</summary>
        public static float StanceWidth(Vector3 ankles, Vector3 front) => Mathf.Abs(Vector3.Dot(ankles, Vector3.Cross(Vector3.up, front))) * 100f;
        // Q3's runs (main's ruling (a), 2026-12-21): a fight's run spans its states and the frames between them, one continuous run
        // as tools/qa/calibration/combat_states.py:71 smooths a whole trial (continuous capture), and breaks only where the gate
        // places the person (FrontBreak). A standing state's visit is a run of its own, as calibrate.py smooths each still segment
        // on its own (:115-131, :165).
        private readonly List<double> _frontX = new() { 0d }, _frontZ = new() { 0d };
        private readonly List<(List<float> L, int I, int F, Vector3 D)> _f3wOpen = new();
        private string _frontState;
        /// <summary>The pelvis's forward now, level and unit: the hips' own axis that faced the body's front in the neutral pose.</summary>
        public Vector3 PelvisFront()
        {
            var f = Flat(_hips.rotation * _hipsOff * Vector3.forward);
            return f.sqrMagnitude > 1e-12f ? f.normalized : Vector3.zero;
        }
        /// <summary>Ends Q3's run (the gate places the person: a jump no real trial has). A sample whose window is not whole keeps the
        /// frames it has, as moving_avg's window shrinks at the data's end.</summary>
        public void FrontBreak()
        {
            _f3wOpen.Clear();
            _frontX.RemoveRange(1, _frontX.Count - 1); _frontZ.RemoveRange(1, _frontZ.Count - 1);
        }
        /// <summary>One frame of Q3's run: it breaks where its reading says, takes this frame's pelvis front, and rewrites each open F3w
        /// sample whose window this frame reaches (final once whole).</summary>
        private void FrontStep(K? kind, float fps)
        {
            static bool Fight(string s) => s != null && s.StartsWith("combat:");
            var inRun = kind != null || Fight(State);
            var keep = inRun && (State == _frontState || (Fight(State) && Fight(_frontState)));
            if (!keep) FrontBreak();
            _frontState = inRun ? State : null;
            if (!inRun) return;
            var pf = PelvisFront();
            _frontX.Add(_frontX[^1] + pf.x); _frontZ.Add(_frontZ[^1] + pf.z);
            int n = _frontX.Count - 1, w = FrontFrames(fps);
            for (var j = _f3wOpen.Count - 1; j >= 0; j--)
            {
                var o = _f3wOpen[j];
                o.L[o.I] = StanceWidth(o.D, Smoothed(_frontX, _frontZ, o.F, n, w));
                if (o.F + w / 2 < n) _f3wOpen.RemoveAt(j);
            }
        }

        /// <summary>Q4: each foot's skin: the vertices the foot bone or a bone beneath it moves at all (the mesh's four weights),
        /// within <see cref="SkinReach"/> of that foot's lowest along the bind's up: the game's own foot skin, read from the person's
        /// own SoleSkin data (&lt;id&gt;_soles.bytes, built from the readable mesh in the editor by Editor/Build/RocketboxSoles.cs:26-60,
        /// read at runtime by SoleSkin.cs:155-188). The body's mesh is not readable at runtime (Read/Write off on every Rocketbox
        /// body), so the probe reads none of its vertices, weights or bind poses: only its name, vertex count and blend shape count
        /// and the renderer's bones, to check the data was built for this body as SoleSkin does (SoleSkin.Identity).</summary>
        public const float SkinReach = 0.23f;
        /// <summary>Q4: the heel's and the ball's parts of a foot's skin, fixed on the foot in the bind (feet flat), as the calibration's
        /// heel and ball points are rigid on it (measures.soles :127-150), at the gate's own windows along the foot's level line from
        /// the ankle: the heel behind it by more than 1 cm, the ball from 4 cm behind the toe joint to 2 cm past it (as before).</summary>
        public const float HeelBehind = -0.01f, BallFrom = -0.04f, BallTo = 0.02f;
        private readonly int[][] _fsI = new int[2][], _fsBone = new int[2][];
        private readonly byte[][] _fsPart = new byte[2][];   // 1 heel, 2 ball, 0 neither
        private readonly Vector3[][] _fsBind = new Vector3[2][], _fsNow = new Vector3[2][];
        private readonly float[][] _fsW = new float[2][];
        private Transform[] _fsBones;
        private Matrix4x4[] _fsBindPose, _fsM;
        private int[] _fsUsed;
        /// <summary>P8b (2026-12-21): the renderer's position when the feet's skin was posed (<see cref="PoseFeet"/>), and the frame
        /// before's; and each foot's skin as last baked (<see cref="Bake"/>), as offsets from the renderer (world axes) like the posed.</summary>
        private Vector3 _fsOrg, _fsOrgWas;
        private readonly Vector3[][] _fsBaked = new Vector3[2][];
        /// <summary>Q4's check: the farthest a posed foot-skin vertex stood from the baked mesh's (m), over the bakes so far.</summary>
        public float FootSkinErr { get; private set; }

        /// <summary>Q4: the type that holds a person's soles data; found by name, so the probe compiles where the game has none (it
        /// then fails in <see cref="FootSkin"/> with the reason, never silently).</summary>
        private const string SoleSkinType = "SecondFace.Game.People.SoleSkin";

        /// <summary>Q4: SoleSkin.Identity (SoleSkin.cs:145-153) line for line: the mesh as the runtime can see it (its name, vertex count
        /// and blend shape count, none of which needs a readable mesh) and the names of the renderer's bones, FNV-1a 64 of the UTF-8.</summary>
        private static string SoleIdentity(Mesh mesh, Transform[] bones)
        {
            var sb = new StringBuilder();
            sb.Append(mesh.name).Append('|').Append(mesh.vertexCount).Append('|').Append(mesh.blendShapeCount).Append('|').Append(bones.Length);
            foreach (var b in bones) sb.Append('|').Append(b != null ? b.name : "");
            var h = 14695981039346656037UL;
            foreach (var c in Encoding.UTF8.GetBytes(sb.ToString())) { h ^= c; h *= 1099511628211UL; }
            return h.ToString("x16");
        }

        private bool FootSkin(Vector3[] bind)
        {
            var mesh = _smr.sharedMesh; _fsBones = _smr.bones;
            // the person's SoleSkin over this body renderer (RocketboxSoles.cs:97-99 sets it on the person with Body = this renderer)
            TextAsset data = null;
            foreach (var c in _smr.GetComponentsInParent<MonoBehaviour>(true))
            {
                if (c == null || c.GetType().FullName != SoleSkinType) continue;
                var t = c.GetType();
                var body = t.GetField("Body")?.GetValue(c) as SkinnedMeshRenderer;
                if (body != null && body != _smr) continue;
                data = t.GetField("Data")?.GetValue(c) as TextAsset;
                break;
            }
            if (data == null) { Error = $"foot skin: no SoleSkin foot data over the body renderer {_smr.name} (Editor/Build/RocketboxSoles.cs builds it)"; return false; }
            var ident = SoleIdentity(mesh, _fsBones);
            var used = new SortedSet<int>();
            try
            {
                using var r = new BinaryReader(new MemoryStream(data.bytes));
                if (r.ReadString() != "RSS1") { Error = $"foot skin: {data.name} is not RSS1"; return false; }
                var ver = r.ReadInt32();
                if (ver != 1) { Error = $"foot skin: {data.name} is version {ver}, not 1"; return false; }
                var mName = r.ReadString(); int nv = r.ReadInt32(), nsh = r.ReadInt32(), nb = r.ReadInt32();
                var dIdent = r.ReadString(); _ = r.ReadString(); var reach = r.ReadSingle();
                if (dIdent != ident || nv != bind.Length || nb != _fsBones.Length)
                {
                    Error = $"foot skin: {data.name} was built for mesh {mName} ({nv} vertices, {nsh} blend shapes, {nb} bones; identity {dIdent}), the body is " +
                            $"{mesh.name} ({mesh.vertexCount}, {mesh.blendShapeCount}, {_fsBones.Length}; {ident}; baked {bind.Length})";
                    return false;
                }
                if (reach != SkinReach) { Error = $"foot skin: {data.name} was built at reach {reach}, not {SkinReach}"; return false; }
                var ns = r.ReadInt32();
                if (ns <= 0 || ns > 255) { Error = $"foot skin: {data.name} has {ns} bones"; return false; }
                var slotBone = new int[ns];
                _fsBindPose = new Matrix4x4[_fsBones.Length]; _fsM = new Matrix4x4[_fsBones.Length];
                for (var i = 0; i < ns; i++)
                {
                    var bi = r.ReadInt32(); var bn = r.ReadString(); var m = new Matrix4x4();
                    for (var e = 0; e < 16; e++) m[e] = r.ReadSingle();
                    if (bi < 0 || bi >= _fsBones.Length || _fsBones[bi] == null || _fsBones[bi].name != bn)
                    { Error = $"foot skin: {data.name}'s bone {bi} is {(bi >= 0 && bi < _fsBones.Length && _fsBones[bi] != null ? _fsBones[bi].name : "missing")} where the data has {bn}"; return false; }
                    slotBone[i] = bi; _fsBindPose[bi] = m;
                }
                for (var side = 0; side < 2; side++)
                {
                    var n = r.ReadInt32();
                    if (n <= 0 || n > bind.Length) { Error = $"foot skin: {data.name} has {n} vertices on the {(side == 0 ? "left" : "right")} foot"; return false; }
                    var ankle = side == 0 ? _bindAnkleL : _bindAnkleR; var toes = side == 0 ? _bindToeL : _bindToeR;
                    var fwd = Flat(toes - ankle).normalized; var toesAlong = Vector3.Dot(toes - ankle, fwd);
                    _fsI[side] = new int[n]; _fsPart[side] = new byte[n]; _fsBind[side] = new Vector3[n]; _fsNow[side] = new Vector3[n];
                    _fsBone[side] = new int[n * 4]; _fsW[side] = new float[n * 4];
                    for (var j = 0; j < n; j++)
                    {
                        var v = r.ReadInt32();
                        var p = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        int s0 = r.ReadByte(), s1 = r.ReadByte(), s2 = r.ReadByte(), s3 = r.ReadByte();
                        float w0 = r.ReadSingle(), w1 = r.ReadSingle(), w2 = r.ReadSingle(), w3 = r.ReadSingle();
                        if (v < 0 || v >= bind.Length || s0 >= ns || s1 >= ns || s2 >= ns || s3 >= ns)
                        { Error = $"foot skin: {data.name} has vertex {v} of {bind.Length} or a bone slot of {ns} out of range"; return false; }
                        _fsI[side][j] = v; _fsBind[side][j] = p;
                        int[] bi = { slotBone[s0], slotBone[s1], slotBone[s2], slotBone[s3] }; float[] ww = { w0, w1, w2, w3 };
                        for (var q = 0; q < 4; q++) { _fsBone[side][j * 4 + q] = bi[q]; _fsW[side][j * 4 + q] = ww[q]; if (ww[q] > 0f) used.Add(bi[q]); }
                        var along = Vector3.Dot(bind[v] - ankle, fwd);
                        _fsPart[side][j] = along < HeelBehind ? (byte)1 : along > toesAlong + BallFrom && along < toesAlong + BallTo ? (byte)2 : (byte)0;
                    }
                    if (!_fsPart[side].Contains((byte)1) || !_fsPart[side].Contains((byte)2))
                    { Error = $"foot skin: the {(side == 0 ? "left" : "right")} foot's skin has no heel or no ball ({n} vertices)"; return false; }
                }
                if (r.BaseStream.Position != r.BaseStream.Length) { Error = $"foot skin: {data.name} has {r.BaseStream.Length - r.BaseStream.Position} bytes past its end"; return false; }
            }
            catch (System.Exception e) { Error = $"foot skin: {data.name} could not be read ({e.GetType().Name}: {e.Message})"; return false; }
            _fsUsed = used.ToArray();
            return true;
        }

        /// <summary>Q4: the feet's skin now, posed from the bones as the renderer poses them (linear blend skinning), as offsets from the
        /// renderer's position (world axes; a world point is <see cref="_fsOrg"/> + its offset). P8b (2026-12-21): each bone's matrix has
        /// that position taken off its translation first (two near-equal float32 numbers: exact), so no float32 step after it works at the
        /// world's size (at z = 70 m a step is 7.6 µm); the bake is read about the renderer too, in the same frame (<see cref="Bake"/>).</summary>
        private void PoseFeet()
        {
            if (_fsUsed == null) return;
            var o = _fsOrg = _smr.transform.position;
            foreach (var b in _fsUsed)
            {
                var m = _fsBones[b].localToWorldMatrix; m.m03 -= o.x; m.m13 -= o.y; m.m23 -= o.z;
                _fsM[b] = m * _fsBindPose[b];
            }
            for (var side = 0; side < 2; side++)
            {
                var src = _fsBind[side]; var dst = _fsNow[side]; var bi = _fsBone[side]; var ww = _fsW[side];
                for (var j = 0; j < src.Length; j++)
                {
                    var p = Vector3.zero;
                    for (var q = 0; q < 4; q++) { var w = ww[j * 4 + q]; if (w > 0f) p += w * _fsM[bi[j * 4 + q]].MultiplyPoint3x4(src[j]); }
                    dst[j] = p;
                }
            }
        }

        /// <summary>Q4: a foot's heel and ball: the lowest vertex of each part of its skin (<paramref name="at"/> gives the side's j-th
        /// skin vertex, world), and which.</summary>
        private (Vector3 Heel, Vector3 Ball, int HeelJ, int BallJ) PartLows(int side, System.Func<int, Vector3> at)
        {
            var part = _fsPart[side]; int hj = -1, bj = -1; float hy = float.MaxValue, by = float.MaxValue;
            for (var j = 0; j < part.Length; j++)
            {
                if (part[j] == 0) continue;
                var y = at(j).y;
                if (part[j] == 1) { if (y < hy) { hy = y; hj = j; } }
                else if (y < by) { by = y; bj = j; }
            }
            return (at(hj), at(bj), hj, bj);
        }

        /// <summary>Q4 and Q1: a foot's lower sole point now, on its posed skin, over the ground under it (m; the root's height off
        /// the probe's grounds): the calibration's "lower sole point" (measures.contacts: min(heel, ball)) and the crouch's
        /// "foot down" (combat_states.py:82: min(heel, ball) over the floor under 3 cm).</summary>
        private float SkinLow(int side, float rootY)
        {
            var (h, b, _, _) = PartLows(side, j => _fsNow[side][j]);
            h += _fsOrg; b += _fsOrg;   // (P8b: offsets from the renderer, to world for the ground)
            var gh = GroundY(h); var gb = GroundY(b);
            return Mathf.Min(h.y - (float.IsNaN(gh) ? rootY : gh), b.y - (float.IsNaN(gb) ? rootY : gb));
        }

        /// <summary>Q1: a planted foot as the calibration defines one (measures.contacts, :266-288: "the lower sole point within 2.5 cm
        /// of the floor and the foot slow (ankle under 1 m/s), held 3 frames"): frames whose lower sole point is under
        /// <see cref="PlantedHeight"/> and whose ankle moves level under <see cref="PlantedSpeed"/> (numpy.gradient: the centred
        /// difference, one-sided at the ends, measures.soles :133), runs of them joined across gaps of up to round(0.025 × fps)
        /// frames, kept when <see cref="PlantedRun"/> frames or longer. Every other frame of the foot is its swing (or a lift).</summary>
        public const float PlantedHeight = 0.025f, PlantedSpeed = 1f, PlantedGap = 0.025f;
        public const int PlantedRun = 3;
        public static bool[] Planted(IReadOnlyList<float> low, IReadOnlyList<Vector2> ankle, float fps)
        {
            var n = low.Count; var on = new bool[n]; var keep = new bool[n];
            for (var i = 0; i < n; i++)
            {
                int a = Mathf.Max(0, i - 1), b = Mathf.Min(n - 1, i + 1);
                var speed = b > a ? (ankle[b] - ankle[a]).magnitude / (b - a) * fps : 0f;
                on[i] = low[i] < PlantedHeight && speed < PlantedSpeed;
            }
            var gap = Mathf.Max(1, (int)System.Math.Round(PlantedGap * fps, System.MidpointRounding.ToEven));
            var spans = new List<(int A, int B)>();
            for (var i = 0; i < n;)
            {
                if (!on[i]) { i++; continue; }
                var j = i;
                while (j < n && on[j]) j++;
                if (spans.Count > 0 && i - spans[^1].B <= gap) spans[^1] = (spans[^1].A, j); else spans.Add((i, j));
                i = j;
            }
            foreach (var (a, b) in spans)
                if (b - a >= PlantedRun) for (var i = a; i < b; i++) keep[i] = true;
            return keep;
        }
        /// <summary>Q1 over one foot's frames in a visit (that side's <see cref="Foot"/>s, in order).</summary>
        public static bool[] PlantedOf(IReadOnlyList<Foot> visit, int side, float fps)
        {
            var low = new List<float>(); var an = new List<Vector2>();
            foreach (var f in visit) if (f.Side == side) { low.Add(f.Low); an.Add(new Vector2(f.AnkleX, f.AnkleZ)); }
            return Planted(low, an, fps);
        }
        // Q1 for F1 and F2 (read at the bakes): this visit's readings (the foot, its frame among that foot's in the visit, heel and
        // ball over the ground in cm, whether the crouch was held then), rewritten each frame as the stance labels settle (as F4's)
        private readonly List<(int Side, int At, float Hh, float Bh, bool Held)> _soleNow = new();
        private int _f1Base, _f2Base;
        private readonly int[] _f4Count = new int[2];
        private readonly bool[] _f4Added = new bool[2];
        private void SoleSamples(float fps)
        {
            Samples.TryGetValue(State, out var m);
            List<float> f1 = null, f2 = null;
            if (m != null) { m.TryGetValue("F1", out f1); m.TryGetValue("F2", out f2); }
            if (f1 != null && f1.Count > _f1Base) f1.RemoveRange(_f1Base, f1.Count - _f1Base);
            if (f2 != null && f2.Count > _f2Base) f2.RemoveRange(_f2Base, f2.Count - _f2Base);
            if (_soleNow.Count == 0) return;
            var planted = new[] { PlantedOf(_f4Now, 0, fps), PlantedOf(_f4Now, 1, fps) };
            foreach (var r in _soleNow)
            {
                if (r.At >= planted[r.Side].Length || !planted[r.Side][r.At]) continue;   // Q1: the swing
                if (Counts(State, "F1", r.Held)) Put(ref f1, "F1", ContactHeight(r.Hh, r.Bh));
                if (Counts(State, "F2", r.Held)) Put(ref f2, "F2", r.Hh - r.Bh);
            }
            void Put(ref List<float> l, string measure, float v)
            {
                if (l == null)
                {
                    if (!Samples.TryGetValue(State, out var mm)) Samples[State] = mm = new Dictionary<string, List<float>>();
                    if (!mm.TryGetValue(measure, out l)) mm[measure] = l = new List<float>();
                }
                l.Add(v);
            }
        }

        /// <summary>Call once, after the person is made and before their first animated frame.</summary>
        public bool Calibrate()
        {
            _a = GetComponent<Animator>();
            if (_a == null || !_a.isHuman || _a.avatar == null) { Error = "no humanoid animator"; return false; }
            _root = _a.transform;
            _head = B(HumanBodyBones.Head);
            _chest = B(HumanBodyBones.UpperChest) ?? B(HumanBodyBones.Chest) ?? B(HumanBodyBones.Spine);
            _hips = B(HumanBodyBones.Hips);
            _smr = GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh != null).OrderByDescending(r => r.sharedMesh.vertexCount).FirstOrDefault();
            if (_head == null || _chest == null || _hips == null || _smr == null) { Error = "missing head, chest, hips or body mesh"; return false; }
            var names = HumanTrait.MuscleName;
            for (var i = 0; i < names.Length; i++)
            {
                if (names[i] == "Left Shoulder Down-Up") _shoulderL = i;
                if (names[i] == "Right Shoulder Down-Up") _shoulderR = i;
            }
            _hp = new HumanPoseHandler(_a.avatar, _root);
            var bind = Bake(out _bindNormals);   // the bind pose: standing, feet flat on the floor
            _bindAnkleL = B(HumanBodyBones.LeftFoot).position; _bindAnkleR = B(HumanBodyBones.RightFoot).position;
            var bindHips = _hips.position;
            _bindToeL = B(HumanBodyBones.LeftToes) != null ? B(HumanBodyBones.LeftToes).position : _bindAnkleL + _root.forward * 0.12f;
            _bindToeR = B(HumanBodyBones.RightToes) != null ? B(HumanBodyBones.RightToes).position : _bindAnkleR + _root.forward * 0.12f;
            _hp.GetHumanPose(ref _pose);
            var saved = (float[])_pose.muscles.Clone();
            for (var i = 0; i < _pose.muscles.Length; i++) _pose.muscles[i] = 0f;
            _hp.SetHumanPose(ref _pose);
            // the neutral pose faces the body's front: what the head's and chest's own axes are there
            _faceOff = Quaternion.Inverse(_head.rotation) * _root.rotation;
            _chestOff = Quaternion.Inverse(_chest.rotation) * _root.rotation;
            // (Q3, 2026-12-21) and the pelvis's: its forward there is the body's front, as the captures' rest pose faces theirs
            // (measures.body_front reads the Hips segment's own forward)
            _hipsOff = Quaternion.Inverse(_hips.rotation) * _root.rotation;
            // the mesh's parts, told apart in the neutral pose (limbs away from the body), by the nearest bone
            var v = Bake(out _);
            var segs = Segments();
            _seg = new byte[v.Length];
            _armLow = new bool[v.Length];
            for (var i = 0; i < v.Length; i++)
            {
                var best = float.MaxValue; var part = Part.None; var along = 0f;
                foreach (var (a, b, p) in segs)
                {
                    var d = DistSeg(v[i], a, b);
                    if (d < best) { best = d; part = p; var ab = b - a; along = Mathf.Clamp01(Vector3.Dot(v[i] - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-8f)); }
                }
                _seg[i] = (byte)part;
                // the upper arm's third nearest the elbow (higher, it rests on the side of the chest: docs/PEOPLE_MOTION.md C1)
                _armLow[i] = (part == Part.UpperArmL || part == Part.UpperArmR) && along >= 0.65f;
            }
            // (Q7 and Q8: C1's drawn surfaces and arm points, in the same pose)
            DrawnSurfaces(v, segs);
            for (var i = 0; i < saved.Length; i++) _pose.muscles[i] = saved[i];
            _hp.SetHumanPose(ref _pose);
            // how high the ankle stands over the heel's sole and the ball over its own, in the bind pose (feet flat)
            for (var side = 0; side < 2; side++)
            {
                var part = side == 0 ? Part.FootL : Part.FootR;
                var ankle = side == 0 ? _bindAnkleL : _bindAnkleR; var toes = side == 0 ? _bindToeL : _bindToeR;
                var fwd = Flat(toes - ankle).normalized; var toesAlong = Vector3.Dot(toes - ankle, fwd);
                float bh = float.MaxValue, bb = float.MaxValue;
                for (var i = 0; i < bind.Length; i++)
                {
                    if (_seg[i] != (byte)part) continue;
                    var along = Vector3.Dot(bind[i] - ankle, fwd);
                    if (along < -0.01f && bind[i].y < bh) { bh = bind[i].y; _solePoint[side * 2] = i; }
                    else if (along > toesAlong - 0.04f && along < toesAlong + 0.02f && bind[i].y < bb) { bb = bind[i].y; _solePoint[side * 2 + 1] = i; }
                }
            }
            _ankleSoleL = SoleOffset(bind, Part.FootL, _bindAnkleL, _bindToeL, out _toeSoleL);
            _ankleSoleR = SoleOffset(bind, Part.FootR, _bindAnkleR, _bindToeR, out _toeSoleR);
            // the hips' standing height over the soles (the crouch's 0.70)
            _hipsStand = bindHips.y - MinFoot(bind);
            if (!FootSkin(bind)) return false;   // Q4: the feet's skin (the heel's and the ball's parts), or the probe does not run
            Debug.Log($"MotionProbe {Person}: ankle over the heel's sole {_ankleSoleL * 100f:0.0}/{_ankleSoleR * 100f:0.0} cm, ball {_toeSoleL * 100f:0.0}/{_toeSoleR * 100f:0.0} cm, bind sole {MinFoot(bind) - _root.position.y:0.000} m from the root");
            return true;
        }

        private Vector3 _bindAnkleL, _bindAnkleR, _bindToeL, _bindToeR;
        private Vector3 BindAnkleL => _bindAnkleL;
        private Vector3 BindAnkleR => _bindAnkleR;

        private float MinFoot(Vector3[] v)
        {
            var low = float.MaxValue;
            for (var i = 0; i < v.Length; i++) if (_seg[i] == (byte)Part.FootL || _seg[i] == (byte)Part.FootR) low = Mathf.Min(low, v[i].y);
            return low;
        }

        private float SoleOffset(Vector3[] v, Part part, Vector3 ankle, Vector3 toes, out float toe)
        {
            var fwd = Flat(toes - ankle).normalized;
            var toesAlong = Vector3.Dot(toes - ankle, fwd);
            float heel = float.MaxValue, ball = float.MaxValue;
            for (var i = 0; i < v.Length; i++)
            {
                if (_seg[i] != (byte)part) continue;
                var along = Vector3.Dot(v[i] - ankle, fwd);
                if (along < -0.01f) heel = Mathf.Min(heel, v[i].y);
                else if (along > toesAlong - 0.04f && along < toesAlong + 0.02f) ball = Mathf.Min(ball, v[i].y);
            }
            toe = ball < float.MaxValue ? toes.y - ball : 0.03f;
            return heel < float.MaxValue ? ankle.y - heel : 0.08f;
        }

        private List<(Vector3, Vector3, Part)> Segments()
        {
            var s = new List<(Vector3, Vector3, Part)>();
            void Add(HumanBodyBones a, HumanBodyBones b, Part p)
            {
                var ta = B(a); var tb = B(b);
                if (ta != null && tb != null) s.Add((ta.position, tb.position, p));
            }
            void Tip(HumanBodyBones a, HumanBodyBones from, float len, Part p)
            {
                var ta = B(a); var tf = B(from);
                if (ta != null && tf != null) s.Add((ta.position, ta.position + (ta.position - tf.position).normalized * len, p));
            }
            Add(HumanBodyBones.Hips, HumanBodyBones.Spine, Part.Torso);
            Add(HumanBodyBones.Spine, HumanBodyBones.Chest, Part.Torso);
            if (B(HumanBodyBones.UpperChest) != null) { Add(HumanBodyBones.Chest, HumanBodyBones.UpperChest, Part.Torso); Add(HumanBodyBones.UpperChest, HumanBodyBones.Neck, Part.Torso); }
            else Add(HumanBodyBones.Chest, HumanBodyBones.Neck, Part.Torso);
            Add(HumanBodyBones.LeftShoulder, HumanBodyBones.LeftUpperArm, Part.Torso);
            Add(HumanBodyBones.RightShoulder, HumanBodyBones.RightUpperArm, Part.Torso);
            Add(HumanBodyBones.Neck, HumanBodyBones.Head, Part.Head);
            if (_head != null) s.Add((_head.position, _head.position + Vector3.up * 0.18f, Part.Head));
            Add(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, Part.UpperArmL);
            Add(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, Part.UpperArmR);
            Add(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, Part.ForearmL);
            Add(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, Part.ForearmR);
            Tip(HumanBodyBones.LeftHand, HumanBodyBones.LeftLowerArm, 0.17f, Part.HandL);
            Tip(HumanBodyBones.RightHand, HumanBodyBones.RightLowerArm, 0.17f, Part.HandR);
            Add(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, Part.ThighL);
            Add(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, Part.ThighR);
            Add(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, Part.ShinL);
            Add(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, Part.ShinR);
            Add(HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes, Part.FootL);
            Add(HumanBodyBones.RightFoot, HumanBodyBones.RightToes, Part.FootR);
            Tip(HumanBodyBones.LeftToes, HumanBodyBones.LeftFoot, 0.07f, Part.FootL);
            Tip(HumanBodyBones.RightToes, HumanBodyBones.RightFoot, 0.07f, Part.FootR);
            return s;
        }

        // ======== C1 on what is drawn (the owner's Q7 and Q8, delegated 2026-12-22; main's rulings for the measure batch) ========
        // C1 reads how far a hand, a forearm or the elbow's third of an upper arm lies inside the torso or a thigh as they are drawn:
        //  - Q8: the body's torso and thighs are the drawn body the build files by dominant skin weight (RBS6, Editor/Build/
        //    RocketboxLayers.cs: a vertex is the body's when the torso or a thigh holds the most weight, ties within 1e-6 to the body;
        //    a triangle is the body's when its three corners are), read as BodySkin holds it, not the nearest bone of the neutral pose,
        //    which files the skin under and behind the armpit as arm, so that an arm sinking there read 0;
        //  - Q7: every worn layer's shell (RbLayerSet: the body's surface offset outward by the cloth's thickness, hemmed) is a surface
        //    too, its torso and thighs filed by the same rule on the shell's own skin weights, and its points over a hand, a forearm or
        //    the elbow's third of an upper arm are arm points (before, C1 saw the bare body only, under the cloth);
        //  - the arm points otherwise as before (the neutral pose's nearest bone: hands, forearms, the upper arm's third by the
        //    elbow), less every vertex of the drawn body; a point's depth is the deepest it lies under any of these surfaces it is
        //    inside, found as before: the three nearest vertices' planes find the candidates, level rays confirm, the nearest point on
        //    the surface's triangles measures.
        // C1's reading before (the body's mesh only, by the nearest bone) is kept beside it, unchanged, as "C1o"; "C1v" as before.
        private sealed class Surf
        {
            public string Name;
            public SkinnedMeshRenderer R;        // the shell's renderer (null: the body's own mesh, baked with the rest)
            public Mesh Baked;
            public int[] Tris = new int[0];      // its torso's and thighs' triangles (indices into its vertices)
            public int[] Verts = new int[0];     // the vertices those triangles use
            public int[] Arm = new int[0];       // its arm points
            public Vector3[] V, N;
            public Vector3[] Lo, Hi;
            public float[] YLo, YHi;
            public readonly Dictionary<Vector3Int, List<int>> Grid = new();
        }
        private readonly List<Surf> _surfs = new();
        private readonly List<(int Surf, int Src, int I, float Plane)> _dCand = new();
        /// <summary>Why C1 on the drawn surfaces could not be set up for this person (null: it was); the gate fails on it.</summary>
        public string DrawnError { get; private set; }
        /// <summary>The drawn surfaces as calibrated (for the report).</summary>
        public string DrawnSplit;
        /// <summary>Per state, the deepest an arm point went under a drawn surface (C1), and where (for the report).</summary>
        public readonly Dictionary<string, (float, string)> WorstDrawn = new();

        /// <summary>The build's part of a bone (RocketboxLayers.cs RBS6's PartOf, by the bone's name): 0 the torso, 1 and 2 the
        /// thighs, 3-5 the left upper arm, forearm and hand, 6-8 the right's, 9 the rest.</summary>
        public static int DrawnPartOf(string n)
        {
            n = n.Replace("Bip01 ", "");
            if (n is "Pelvis" or "Spine" or "Spine1" or "Spine2" or "L Clavicle" or "R Clavicle") return 0;
            if (n.StartsWith("L Thigh")) return 1; if (n.StartsWith("R Thigh")) return 2;
            if (n.StartsWith("L UpperArm")) return 3; if (n.StartsWith("L Forearm")) return 4; if (n.StartsWith("L Hand") || n.StartsWith("L Finger")) return 5;
            if (n.StartsWith("R UpperArm")) return 6; if (n.StartsWith("R Forearm")) return 7; if (n.StartsWith("R Hand") || n.StartsWith("R Finger")) return 8;
            return 9;
        }

        /// <summary>The build's rule (RBS6) for one vertex: its skin weights summed per part; the body's when the torso or a thigh
        /// holds the most, and ties within 1e-6 that include a body part go to the body.</summary>
        public static bool DrawnBodyVertex(int[] bone, float[] weight, int[] bpart)
        {
            var s = new float[10];
            for (var k = 0; k < bone.Length; k++) s[bone[k] >= 0 && bone[k] < bpart.Length ? bpart[bone[k]] : 9] += weight[k];
            var best = 0; for (var k = 1; k < 10; k++) if (s[k] > s[best]) best = k;
            return best <= 2 || s[best] - s[0] <= 1e-6f || s[best] - s[1] <= 1e-6f || s[best] - s[2] <= 1e-6f;
        }

        private static bool ArmPart(Part s, bool low) => s == Part.HandL || s == Part.HandR || s == Part.ForearmL || s == Part.ForearmR || low;

        /// <summary>A worn layer set's shells as built (RBL1/RBL2, RbLayerSet.Read's format): each layer's skin weights and
        /// triangles, by its id (the shells' meshes are not readable at run time).</summary>
        private static readonly Dictionary<TextAsset, Dictionary<string, (byte[] B, float[] W, int[] T)>> ShellData = new();
        private static Dictionary<string, (byte[] B, float[] W, int[] T)> ReadShells(TextAsset data)
        {
            if (data == null) return null;
            if (ShellData.TryGetValue(data, out var have)) return have;
            var o = new Dictionary<string, (byte[] B, float[] W, int[] T)>();
            using (var gz = new System.IO.Compression.GZipStream(new MemoryStream(data.bytes), System.IO.Compression.CompressionMode.Decompress))
            using (var r = new BinaryReader(gz))
            {
                var magic = new string(r.ReadChars(4));
                if (magic != "RBL1" && magic != "RBL2") return null;
                var v2 = magic == "RBL2";
                var nb = r.ReadInt32();
                for (var b = 0; b < nb * 16; b++) r.ReadSingle();
                var nl = r.ReadInt32();
                for (var l = 0; l < nl; l++)
                {
                    var id = r.ReadString(); r.ReadByte(); r.ReadByte(); r.ReadSingle(); r.ReadSingle(); r.ReadSingle();
                    var nv = r.ReadInt32();
                    var bi = new byte[nv * 4]; var bw = new float[nv * 4];
                    for (var i = 0; i < nv; i++)
                    {
                        for (var k = 0; k < 8; k++) r.ReadSingle();
                        for (var k = 0; k < 4; k++) bi[i * 4 + k] = r.ReadByte();
                        for (var k = 0; k < 4; k++) bw[i * 4 + k] = r.ReadByte() / 255f;
                    }
                    var nt = r.ReadInt32();
                    var tris = new int[nt];
                    for (var i = 0; i < nt; i++) tris[i] = r.ReadInt32();
                    if (v2 && r.ReadByte() != 0)
                        for (var i = 0; i < nv; i++) if (r.ReadByte() != 0) { r.ReadSingle(); r.ReadSingle(); r.ReadSingle(); }
                    o[id] = (bi, bw, tris);
                }
            }
            ShellData[data] = o;
            return o;
        }

        /// <summary>At calibration, in the neutral pose (<paramref name="v"/>, the body as baked; <paramref name="segs"/>, its
        /// bones): the drawn surfaces and the arm points (above). Sets <see cref="DrawnError"/> and measures nothing on a mismatch
        /// with what the build made.</summary>
        private void DrawnSurfaces(Vector3[] v, List<(Vector3, Vector3, Part)> segs)
        {
            _surfs.Clear();
            string Fail(string why) { DrawnError = "drawn C1: " + why; _surfs.Clear(); return null; }
            // the body: the build's own drawn body, as BodySkin holds it (its vertices' indices in this mesh)
            var skin = GetComponent<SecondFace.Game.People.BodySkin>();
            if (skin == null || !skin.Ready) { Fail("no BodySkin ready on the person"); return; }
            var set = typeof(SecondFace.Game.People.BodySkin).GetField("_set", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(skin);
            var dMesh = set?.GetType().GetField("DMesh")?.GetValue(set) as int[];
            var dtObj = set?.GetType().GetField("DT")?.GetValue(set);
            if (dMesh == null || !(dtObj is int dT)) { Fail("BodySkin holds no drawn body (RBS6)"); return; }
            if (dMesh.Length == 0 || dMesh.Length != skin.DrawnCount) { Fail($"the drawn body's {dMesh.Length} vertices are not BodySkin's {skin.DrawnCount}"); return; }
            var inD = new bool[v.Length];
            foreach (var i in dMesh) { if (i < 0 || i >= v.Length) { Fail($"the drawn body's vertex {i} is not in the mesh's {v.Length}"); return; } inD[i] = true; }
            var all = _baked.triangles;
            var tris = new List<int>();
            for (var t = 0; t + 2 < all.Length; t += 3)
                if (inD[all[t]] && inD[all[t + 1]] && inD[all[t + 2]]) { tris.Add(all[t]); tris.Add(all[t + 1]); tris.Add(all[t + 2]); }
            // (identity: the three-corner rule on this mesh gives the build's own triangles, so the vertices are this mesh's)
            if (tris.Count / 3 != dT) { Fail($"the three-corner rule gives {tris.Count / 3} triangles on this mesh, the build's drawn body {dT}"); return; }
            var arm = new List<int>();
            for (var i = 0; i < v.Length; i++) if (!inD[i] && ArmPart((Part)_seg[i], _armLow[i])) arm.Add(i);
            _surfs.Add(new Surf { Name = "body", Tris = tris.ToArray(), Verts = dMesh.Distinct().OrderBy(i => i).ToArray(), Arm = arm.ToArray() });
            // the worn layers' shells (active now, as the game dressed the person), each filed by the same rule on its own weights
            var layers = GetComponentInParent<SecondFace.Game.People.RbLayerSet>() ?? GetComponentInChildren<SecondFace.Game.People.RbLayerSet>(true);
            var worn = GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r != _smr && r.name.StartsWith("layer_") && r.gameObject.activeInHierarchy && r.sharedMesh != null).OrderBy(r => r.name, System.StringComparer.Ordinal).ToList();
            var data = worn.Count > 0 ? ReadShells(layers != null ? layers.Data : null) : null;
            if (worn.Count > 0 && data == null) { Fail($"{worn.Count} worn layers and no readable layer set"); return; }
            foreach (var r in worn)
            {
                var id = r.name.Substring("layer_".Length);
                if (!data.TryGetValue(id, out var d)) { Fail($"layer {id} is worn and not in the layer set"); return; }
                var s = new Surf { Name = r.name, R = r, Baked = new Mesh() };
                r.BakeMesh(s.Baked, true);
                var lv = s.Baked.vertices;
                if (lv.Length * 4 != d.B.Length || s.Baked.triangles.Length != d.T.Length) { Fail($"layer {id}: {lv.Length} vertices and {s.Baked.triangles.Length / 3} triangles baked, {d.B.Length / 4} and {d.T.Length / 3} in the layer set"); return; }
                var rl2w = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one);
                var bpart = r.bones.Select(t => t != null ? DrawnPartOf(t.name) : 9).ToArray();
                var body = new bool[lv.Length];
                var bone = new int[4]; var weight = new float[4];
                var larm = new List<int>();
                for (var i = 0; i < lv.Length; i++)
                {
                    for (var k = 0; k < 4; k++) { bone[k] = d.B[i * 4 + k]; weight[k] = d.W[i * 4 + k]; }
                    body[i] = DrawnBodyVertex(bone, weight, bpart);
                    if (body[i]) continue;
                    // its arm part as the body's arm points are filed: the neutral pose's nearest bone
                    var p = rl2w.MultiplyPoint3x4(lv[i]);
                    var best = float.MaxValue; var part = Part.None; var along = 0f;
                    foreach (var (a, b, sp) in segs)
                    {
                        var dd = DistSeg(p, a, b);
                        if (dd < best) { best = dd; part = sp; var ab = b - a; along = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-8f)); }
                    }
                    if (ArmPart(part, (part == Part.UpperArmL || part == Part.UpperArmR) && along >= 0.65f)) larm.Add(i);
                }
                var lt = new List<int>();
                for (var t = 0; t + 2 < d.T.Length; t += 3)
                    if (body[d.T[t]] && body[d.T[t + 1]] && body[d.T[t + 2]]) { lt.Add(d.T[t]); lt.Add(d.T[t + 1]); lt.Add(d.T[t + 2]); }
                s.Tris = lt.ToArray(); s.Verts = lt.Distinct().OrderBy(i => i).ToArray(); s.Arm = larm.ToArray();
                _surfs.Add(s);
            }
            DrawnSplit = string.Join("; ", _surfs.Select(s => $"{s.Name} {s.Tris.Length / 3} torso and thigh triangles, {s.Arm.Length} arm points"));
        }

        /// <summary>This frame's C1 on the drawn surfaces (m): the deepest an arm point lies under a surface it is inside.</summary>
        private float DrawnC1(Vector3[] v, Vector3[] n)
        {
            if (_surfs.Count == 0 || n == null || n.Length != v.Length) return 0f;
            for (var q = 0; q < _surfs.Count; q++)
            {
                var s = _surfs[q];
                if (s.R == null) { s.V = v; s.N = n; }
                else
                {
                    if (!s.R.gameObject.activeInHierarchy) { DrawnError ??= $"drawn C1: {s.Name} was taken off after calibration"; s.V = null; continue; }
                    s.R.BakeMesh(s.Baked, true);
                    var lv = s.Baked.vertices; var ln = s.Baked.normals;
                    var rl2w = Matrix4x4.TRS(s.R.transform.position, s.R.transform.rotation, Vector3.one);
                    for (var i = 0; i < lv.Length; i++) lv[i] = rl2w.MultiplyPoint3x4(lv[i]);
                    if (ln != null && ln.Length == lv.Length) for (var i = 0; i < ln.Length; i++) ln[i] = s.R.transform.rotation * ln[i];
                    s.V = lv; s.N = ln != null && ln.Length == lv.Length ? ln : null;
                }
                var nt = s.Tris.Length / 3;
                if (s.Lo == null || s.Lo.Length != nt) { s.Lo = new Vector3[nt]; s.Hi = new Vector3[nt]; s.YLo = new float[nt]; s.YHi = new float[nt]; }
                for (int t = 0, k = 0; t < s.Tris.Length; t += 3, k++)
                {
                    Vector3 a = s.V[s.Tris[t]], b = s.V[s.Tris[t + 1]], c = s.V[s.Tris[t + 2]];
                    s.Lo[k] = Vector3.Min(a, Vector3.Min(b, c)); s.Hi[k] = Vector3.Max(a, Vector3.Max(b, c));
                    s.YLo[k] = s.Lo[k].y; s.YHi[k] = s.Hi[k].y;
                }
                s.Grid.Clear();
                foreach (var i in s.Verts)
                {
                    var c = new Vector3Int(Mathf.FloorToInt(s.V[i].x / Cell), Mathf.FloorToInt(s.V[i].y / Cell), Mathf.FloorToInt(s.V[i].z / Cell));
                    if (!s.Grid.TryGetValue(c, out var l)) s.Grid[c] = l = new List<int>();
                    l.Add(i);
                }
            }
            // the candidates: an arm point (of the body or of a shell) behind all three nearest vertices' planes of a surface
            _dCand.Clear();
            for (var q = 0; q < _surfs.Count; q++)
            {
                var s = _surfs[q];
                if (s.V == null || s.N == null || s.Tris.Length == 0) continue;
                for (var src = 0; src < _surfs.Count; src++)
                {
                    var a = _surfs[src];
                    if (a.V == null) continue;
                    foreach (var i in a.Arm)
                    {
                        var p = a.V[i];
                        var c = new Vector3Int(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.y / Cell), Mathf.FloorToInt(p.z / Cell));
                        float b0 = float.MaxValue, b1 = float.MaxValue, b2 = float.MaxValue; int i0 = -1, i1 = -1, i2 = -1;
                        for (var dx = -1; dx <= 1; dx++)
                            for (var dy = -1; dy <= 1; dy++)
                                for (var dz = -1; dz <= 1; dz++)
                                    if (s.Grid.TryGetValue(new Vector3Int(c.x + dx, c.y + dy, c.z + dz), out var l))
                                        foreach (var j in l)
                                        {
                                            var d = (s.V[j] - p).sqrMagnitude;
                                            if (d < b0) { b2 = b1; i2 = i1; b1 = b0; i1 = i0; b0 = d; i0 = j; }
                                            else if (d < b1) { b2 = b1; i2 = i1; b1 = d; i1 = j; }
                                            else if (d < b2) { b2 = d; i2 = j; }
                                        }
                        if (i2 < 0) continue;
                        var depth = Mathf.Min(-Vector3.Dot(p - s.V[i0], s.N[i0]), Mathf.Min(-Vector3.Dot(p - s.V[i1], s.N[i1]), -Vector3.Dot(p - s.V[i2], s.N[i2])));
                        if (depth > 0f) _dCand.Add((q, src, i, depth));
                    }
                }
            }
            // the measure: the deepest confirmed candidate's depth under its surface (deepest planes first, as C1 before)
            var best = 0f; string where = null; DrawnWhere = null;   // TEMP ease record
            _dCand.Sort((x, y) => y.Plane.CompareTo(x.Plane));
            foreach (var (q, src, i, plane) in _dCand)
            {
                if (plane <= best) break;
                var s = _surfs[q]; var p = _surfs[src].V[i];
                var depth = DrawnDepth(p, s.V, s.Tris, s.Lo, s.Hi, plane + 0.05f);
                if (depth <= best || !InSurf(s, p)) continue;
                best = depth; DrawnPoint = p;   // TEMP ease record
                where = $"{_surfs[src].Name} vertex {i} {depth * 100f:0.0} cm under {s.Name} ({plane * 100f:0.0} cm behind its nearest vertices' planes) at {(p.y - _root.position.y):0.00} m";
            }
            _dCand.Clear(); if (where != null) DrawnWhere = where;   // TEMP ease record
            if (best > 0.005f && where != null && (!WorstDrawn.TryGetValue(State, out var w) || w.Item1 < best)) WorstDrawn[State] = (best, where);
            return best;
        }

        // TEMP ease record 2: one body point against one garment, whatever the reading made of it: its depth behind each of the three nearest points' planes, its distance to the drawn cloth (cm), and how often each of the three level rays crosses it
        public string Watch(string garment, int vertex, out Vector3 at)
        {
            at = default; var s = _surfs.FirstOrDefault(x => x.Name == garment); var b = _surfs.FirstOrDefault(x => x.R == null);
            if (s?.V == null || s.N == null || b?.V == null || vertex >= b.V.Length) return "-99,-99,-99,-1,-1,-1,-1,-1,-1,-1";
            var p = at = b.V[vertex]; var near = s.Verts.OrderBy(j => (s.V[j] - p).sqrMagnitude).Take(3).ToArray(); var inv = System.Globalization.CultureInfo.InvariantCulture;
            var away = p - _hips.position; away.y = 0f; away = away.sqrMagnitude > 1e-6f ? away.normalized : _root.right; var hits = new List<string>();
            foreach (var dir in new[] { away, Quaternion.AngleAxis(90f, Vector3.up) * away, Quaternion.AngleAxis(-90f, Vector3.up) * away })
            {
                var n = 0; for (var t = 0; t < s.Tris.Length; t += 3) if (Hit(p, dir, s.V[s.Tris[t]], s.V[s.Tris[t + 1]], s.V[s.Tris[t + 2]], 0.8f)) n++;
                hits.Add(n.ToString(inv));
            }
            return string.Join(",", near.Select(j => (-Vector3.Dot(p - s.V[j], s.N[j]) * 100f).ToString("0.000", inv))) + "," + (DrawnDepth(p, s.V, s.Tris, s.Lo, s.Hi, 0.08f) * 100f).ToString("0.000", inv) + "," + string.Join(",", hits) + "," + string.Join(",", near.Select(j => j.ToString(inv)));
        }

        /// <summary>Whether a point is inside a drawn surface: as <see cref="InBody"/> (level rays out from it, away from the
        /// body's middle and to either side, each counting the surface's crossings within 0.8 m, both faces; odd is in, two of three).</summary>
        private bool InSurf(Surf s, Vector3 p)
        {
            var away = p - _hips.position; away.y = 0f;
            away = away.sqrMagnitude > 1e-6f ? away.normalized : _root.right;
            var votes = 0;
            foreach (var dir in new[] { away, Quaternion.AngleAxis(90f, Vector3.up) * away, Quaternion.AngleAxis(-90f, Vector3.up) * away })
            {
                var crossings = 0;
                for (int t = 0, k = 0; t < s.Tris.Length; t += 3, k++)
                {
                    if (p.y < s.YLo[k] || p.y > s.YHi[k]) continue;
                    if (Hit(p, dir, s.V[s.Tris[t]], s.V[s.Tris[t + 1]], s.V[s.Tris[t + 2]], 0.8f)) crossings++;
                }
                if ((crossings & 1) == 1) votes++;
            }
            return votes >= 2;
        }

        private static float DistSeg(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = b - a;
            var t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-8f));
            return Vector3.Distance(p, a + ab * t);
        }

        private Vector3[] Bake(out Vector3[] normals)
        {
            _baked ??= new Mesh();
            _smr.BakeMesh(_baked, true);
            var v = _baked.vertices;
            normals = _baked.normals;
            var l2w = Matrix4x4.TRS(_smr.transform.position, _smr.transform.rotation, Vector3.one);
            // (P8b: the feet's skin as baked, as offsets from the renderer (world axes), before any step at the world's size, for Q4's
            // check against PoseFeet's offsets in this frame)
            if (_fsUsed != null)
                for (var sd = 0; sd < 2; sd++)
                {
                    var vi = _fsI[sd]; var fb = _fsBaked[sd] ??= new Vector3[vi.Length];
                    for (var j = 0; j < vi.Length; j++) fb[j] = l2w.MultiplyVector(v[vi[j]]);
                }
            for (var i = 0; i < v.Length; i++) v[i] = l2w.MultiplyPoint3x4(v[i]);
            if (normals != null && normals.Length == v.Length)
                for (var i = 0; i < normals.Length; i++) normals[i] = _smr.transform.rotation * normals[i];
            return v;
        }

        private void Add(string measure, float value) => AddAt(measure, value);
        /// <summary>Adds a sample; where it went (its list and index), or none when it does not count.</summary>
        private (List<float> L, int I) AddAt(string measure, float value)
        {
            if (string.IsNullOrEmpty(State)) return (null, -1);
            if (!Counts(State, measure)) return (null, -1);   // (a crouch's held limits: only once held; a thrown guard's arms: once the crossfade is over)
            if (!Samples.TryGetValue(State, out var m)) Samples[State] = m = new Dictionary<string, List<float>>();
            if (!m.TryGetValue(measure, out var l)) m[measure] = l = new List<float>();
            l.Add(value);
            NoteShown(State, measure, l);
            return (l, l.Count - 1);
        }

        /// <summary>The ground's height under a point (the probe's grounds only; NaN off them).</summary>
        private float GroundY(Vector3 p)
        {
            var ray = new Ray(new Vector3(p.x, p.y + 1f, p.z), Vector3.down);
            var best = float.NaN;
            foreach (var g in Ground)
                if (g != null && g.Raycast(ray, out var hit, 3f) && (float.IsNaN(best) || hit.point.y > best)) best = hit.point.y;
            return best;
        }

        /// <summary>The face's frame now: forward, up, right.</summary>
        public (Vector3 F, Vector3 U, Vector3 R) Face()
        {
            var q = _head.rotation * _faceOff;
            return (q * Vector3.forward, q * Vector3.up, q * Vector3.right);
        }

        /// <summary>The chest's forward now, level.</summary>
        /// <summary>The pelvis's and the chest's yaw from a flat direction (degrees, + clockwise from above).</summary>
        public (float Pelvis, float Chest) Facing(Vector3 target)
        {
            target.y = 0f;
            float Yaw(HumanBodyBones l, HumanBodyBones r)
            {
                var front = Vector3.Cross(Vector3.up, B(l).position - B(r).position); front.y = 0f;
                return front.sqrMagnitude > 1e-8f && target.sqrMagnitude > 1e-8f ? Vector3.SignedAngle(target, front, Vector3.up) : 0f;
            }
            return (Yaw(HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg), Yaw(HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm));
        }

        public Vector3 ChestForward()
        {
            var f = _chest.rotation * _chestOff * Vector3.forward;
            f.y = 0f;
            return f.sqrMagnitude > 1e-6f ? f.normalized : _root.forward;
        }

        public Vector3 HeadPosition => _head.position;

        private void LateUpdate()
        {
            if (_a == null || _hp == null) return;
            var dt = Time.deltaTime;
            _clock += dt;
            var kind = Kind;
            var root = _root.position;
            var fps = 1f / (Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Mathf.Max(dt, 1e-6f));
            if (dt > 0f) FrontStep(kind, fps);   // Q3
            _f4Added[0] = _f4Added[1] = false;
            var ankleL = B(HumanBodyBones.LeftFoot).position; var ankleR = B(HumanBodyBones.RightFoot).position;
            var toeLt = B(HumanBodyBones.LeftToes); var toeRt = B(HumanBodyBones.RightToes);
            var toeL = toeLt != null ? toeLt.position : ankleL; var toeR = toeRt != null ? toeRt.position : ankleR;
            if (kind == null) _haveHipsH = false;
            if (kind != null && dt > 0f)
            {
                var k = kind.Value;
                PoseFeet();   // Q4: the feet's skin, this frame (the hold, F4 and Q1's stance read it)
                // a crouch's frame counts for its held limits only once held, as calibrated (the owner, 2026-12-16): low, still
                // (the hips' height from the frame before: per frame, the calibration's gradient needs the frame after), both feet down
                var hipsG = GroundY(_hips.position);
                var hipsH = _hips.position.y - (float.IsNaN(hipsG) ? root.y : hipsG);
                var hipsV = _haveHipsH ? (hipsH - _prevHipsH) / dt : 0f;
                _prevHipsH = hipsH; _haveHipsH = true;
                // (Q4, 2026-12-21: each foot's lower sole point on its skin, not on the heel and ball points rigid on the foot bone)
                _held = Held(hipsH, _hipsStand, hipsV, SkinLow(0, root.y), SkinLow(1, root.y));
                var working = WorkingArm(State);
                float a1L = 0f, a1R = 0f, a2L = 0f, a2R = 0f;
                // the arms (both sides into one list)
                foreach (var (up, lo, hand) in new[] { (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand), (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand) })
                {
                    var u = B(up).position; var e = B(lo).position; var h = B(hand).position;
                    var a1 = Vector3.Angle(e - u, Vector3.down); var a2 = Vector3.Angle(e - u, h - e);
                    if (up == HumanBodyBones.LeftUpperArm) { _traceA1L = a1; a1L = a1; a2L = a2; } else { _traceA1R = a1; a1R = a1; a2R = a2; }
                    {
                        // (for the trace: the upper arm's lean out to the side and forward, each off the vertical, degrees)
                        var ua = Quaternion.Inverse(_root.rotation) * (e - u);
                        var outS = (up == HumanBodyBones.LeftUpperArm ? -ua.x : ua.x);
                        var leanOut = Mathf.Atan2(outS, -ua.y) * Mathf.Rad2Deg; var leanFwd = Mathf.Atan2(ua.z, -ua.y) * Mathf.Rad2Deg;
                        if (up == HumanBodyBones.LeftUpperArm) { _traceOutL = leanOut; _traceFwdL = leanFwd; } else { _traceOutR = leanOut; _traceFwdR = leanFwd; }
                    }
                    // (a fight's A1 and A2 by the working arm, after both arms: the owner, 2026-12-16)
                    if (k == K.Stand) Add("A3", Vector3.Angle(h - e, Vector3.down));
                    if (k == K.Walk)
                    {
                        Add("W3", a1);
                        // the swing's makeup at its widest in each state (forward/back, out to the side), for the report
                        var dir = (e - u).normalized; var fw = _root.forward; var rt = _root.right;
                        var sag = Mathf.Atan2(Vector3.Dot(dir, fw), Mathf.Max(1e-4f, -dir.y)) * Mathf.Rad2Deg;
                        var side = Mathf.Asin(Mathf.Clamp(Mathf.Abs(Vector3.Dot(dir, rt)), 0f, 1f)) * Mathf.Rad2Deg;
                        if (State != null && (!SwingPeak.TryGetValue(State, out var pk) || pk.A < a1))
                        {
                            // what the game's swing did on that frame: its ease and the push out of the body after it
                            if (_ac == null) _ac = GetComponent<SecondFace.Game.People.ArmClearance>();
                            var l = up == HumanBodyBones.LeftUpperArm;
                            var what = _ac != null && _ac.Diag.Length >= 20 ? $" (ease {_ac.Diag[l ? 16 : 17]:0.0}, push {_ac.Diag[l ? 18 : 19]:0.000}{(Mathf.Abs(_ac.Diag[l ? 18 : 19]) > 0.01f ? ": " + Where(l ? 0 : 2, "at") : "")})" : "";
                            SwingPeak[State] = (a1, sag, side, (l ? "L" : "R") + what);
                        }
                    }
                }
                if (k == K.Stand) { Arrive(dt, Mathf.Max(a1L, a1R), Mathf.Max(a2L, a2R)); ArmSamples(working, a1L, a1R, a2L, a2R, Add); }
                if (k == K.Stand) Fingers();
                // the shoulders, in the avatar's own muscle space (degrees above its neutral)
                _hp.GetHumanPose(ref _pose);
                if (_shoulderL >= 0 && (k == K.Stand || k == K.Gesture))
                {
                    var max = HumanTrait.GetMuscleDefaultMax(_shoulderL); var min = HumanTrait.GetMuscleDefaultMin(_shoulderL);
                    foreach (var i in new[] { _shoulderL, _shoulderR })
                    {
                        var m = _pose.muscles[i];
                        Add("S1", m >= 0 ? m * max : -m * min);
                    }
                }
                // the head
                var (f, uu, r) = Face();
                var pitch = Mathf.Asin(Mathf.Clamp(f.y, -1f, 1f)) * Mathf.Rad2Deg;
                var fl = new Vector3(f.x, 0, f.z);
                var yaw = fl.sqrMagnitude > 1e-6f ? Vector3.Angle(fl.normalized, ChestForward()) : 0f;
                var roll = Mathf.Asin(Mathf.Clamp(Vector3.Dot(r, Vector3.up), -1f, 1f)) * Mathf.Rad2Deg;
                if (k == K.Walk) { Add("W4", pitch); Add("W5", yaw); }
                else if (k != K.Turn) { Add("H1", pitch); Add("H2", yaw); Add("H3", Mathf.Abs(roll)); }
                // facing the fight's target (2026-11-18): the pelvis's front (the hip joints' line) and the chest's (the shoulder
                // joints'), flat, from the target's line, + clockwise seen from above (to the fighter's right), as
                // tools/qa/calibration/facing.py reads real fighters
                if (FaceTarget.HasValue && State != null && State.StartsWith("combat:")) { var (fy1, fy2) = Facing(FaceTarget.Value); Add("FY1", fy1); Add("FY2", fy2); }
                // the feet: a foot bears weight on whichever of its ball and heel is down, within 2 cm of the lowest that point has
                // been in this state (floating feet are caught by F1 and W6, not by missing every contact), and slides by that
                // point: the ball while it is down, else the heel (the owner, 2026-12-16: a raised heel over a planted ball and a
                // pivot on the ball are a planted foot; the ball is checked for sliding, not the ankle)
                if (_minState != State)
                {
                    _minState = State; _f4Now.Clear();
                    _f4WasBase = State != null && Samples.TryGetValue(State, out var f4Old) && f4Old.TryGetValue("F4.was", out var f4OldList) ? f4OldList.Count : 0;
                    _f4Base = State != null && Samples.TryGetValue(State, out var f4Was) && f4Was.TryGetValue("F4", out var f4WasList) ? f4WasList.Count : 0;
                    _soleNow.Clear(); _f4Count[0] = _f4Count[1] = 0;
                    _f1Base = State != null && Samples.TryGetValue(State, out var f1Was) && f1Was.TryGetValue("F1", out var f1WasList) ? f1WasList.Count : 0;
                    _f2Base = State != null && Samples.TryGetValue(State, out var f2Was) && f2Was.TryGetValue("F2", out var f2WasList) ? f2WasList.Count : 0;
                }
                if (_havePrev)
                {
                    var body = Flat(root - _prevRoot).magnitude / dt;
                    for (var side = 0; side < 2; side++)
                    {
                        // each foot's heel and ball (Q4, 2026-12-21: the lowest vertex of each part of the foot's posed skin, as F1 and F2
                        // read them), over the ground under each, and how fast each moves across it (that same vertex's level move
                        // since the frame before)
                        var sd = side;
                        var (heel, ball, hj, bj) = PartLows(sd, j => _fsNow[sd][j]);
                        var heelO = heel; var ballO = ball; heel += _fsOrg; ball += _fsOrg;   // (P8b: offsets from the renderer; world for the ground)
                        var gh = GroundY(heel); var gb = GroundY(ball);
                        if (float.IsNaN(gh) || float.IsNaN(gb) || !_fsHaveWas) continue;
                        // (P8b: each slide from the offsets and the renderer's own move, never from two world points 70 m out)
                        var moved = _fsOrg - _fsOrgWas;
                        var vh = Flat(heelO - _fsWas[sd][hj] + moved).magnitude / dt * 100f; var vb = Flat(ballO - _fsWas[sd][bj] + moved).magnitude / dt * 100f;
                        // (walking skate is measured on the soles themselves: MeshMeasures). Q1: the foot's lower sole point on its skin
                        // (Q4) and its ankle, for the calibration's stance
                        var an = side == 0 ? ankleL : ankleR;
                        if (k != K.Walk) { _f4Now.Add(new Foot(heel.y - gh, vh, ball.y - gb, vb, side, SkinLow(side, root.y), an.x, an.z)); _f4Count[side]++; _f4Added[side] = true; }
                    }
                    if (k != K.Walk && _f4Now.Count > 0 && !string.IsNullOrEmpty(State))
                    {
                        if (!Samples.TryGetValue(State, out var f4Map)) Samples[State] = f4Map = new Dictionary<string, List<float>>();
                        if (!f4Map.TryGetValue("F4", out var f4List)) f4Map["F4"] = f4List = new List<float>();
                        if (f4List.Count > _f4Base) f4List.RemoveRange(_f4Base, f4List.Count - _f4Base);
                        // (a fight's steps, read on real fighters: §15; every other state's feet as before, and the reading before beside it)
                        var fight = State.StartsWith("combat:");
                        F4Samples(_f4Now, f4List, fps, fight);
                        if (fight)
                        {
                            if (!f4Map.TryGetValue("F4.was", out var f4Was)) f4Map["F4.was"] = f4Was = new List<float>();
                            if (f4Was.Count > _f4WasBase) f4Was.RemoveRange(_f4WasBase, f4Was.Count - _f4WasBase);
                            F4Samples(_f4Now, f4Was, fps);
                        }
                    }
                    if (TracePath != null && State != null && TraceState != null && State.StartsWith(TraceState))
                        System.IO.File.AppendAllText(TracePath, $"{State},{Time.time:0.000},{root.x:0.000},{root.z:0.000},{ankleL.y - GroundY(ankleL) - _ankleSoleL:0.000},{toeL.y - GroundY(toeL) - _toeSoleL:0.000},{ankleL.z:0.000},{ankleR.y - GroundY(ankleR) - _ankleSoleR:0.000},{toeR.y - GroundY(toeR) - _toeSoleR:0.000},{ankleR.z:0.000},{_a.GetFloat("Speed"):0.000},{_hips.position.z - root.z:0.000},{FootDiag()},{_traceA1L:0.0},{_traceA1R:0.0},{ElbowTrace()},{StageTrace()},{HoldTrace()}\n");
                }
                // the stance
                if (k == K.Stand)
                {
                    var fwd = Flat(_root.forward).normalized;
                    var rt = Vector3.Cross(Vector3.up, fwd);
                    // F3w (the owner, 2026-12-21, "Across the hips"): across the pelvis's front smoothed over 3 s, as the calibration reads
                    // it (measures.body_front 'stand'), not the root's; written now and rewritten until its window is whole (FrontStep)
                    var f3w = AddAt("F3w", StanceWidth(ankleL - ankleR, Smoothed(_frontX, _frontZ, _frontX.Count - 2, _frontX.Count - 1, FrontFrames(fps))));
                    if (f3w.L != null) _f3wOpen.Add((f3w.L, f3w.I, _frontX.Count - 2, ankleL - ankleR));
                    Add("F3a", Mathf.Abs(Vector3.Dot(ankleL - ankleR, fwd)) * 100f);
                    Add("F3s", Vector3.Angle(Flat(toeL - ankleL).normalized, fwd));
                    Add("F3s", Vector3.Angle(Flat(toeR - ankleR).normalized, fwd));
                    // the legs and the pelvis (the owner, 2026-11-09: a man crouched on both knees bent and falling in "looks like he
                    // needs to urinate", another with his hip thrown out past his standing foot and the other knee turned in, and the
                    // gate passed both)
                    var hipL = B(HumanBodyBones.LeftUpperLeg).position; var hipR = B(HumanBodyBones.RightUpperLeg).position;
                    var kneeL = B(HumanBodyBones.LeftLowerLeg).position; var kneeR = B(HumanBodyBones.RightLowerLeg).position;
                    var flexL = Vector3.Angle(kneeL - hipL, ankleL - kneeL); var flexR = Vector3.Angle(kneeR - hipR, ankleR - kneeR);
                    Add("K1", Mathf.Min(flexL, flexR));   // the straighter knee: one leg at least straight
                    // a knee inside the line from its hip to its ankle, seen from the front (+ in)
                    var valL = -Vector3.SignedAngle(Vector3.ProjectOnPlane(kneeL - hipL, fwd), Vector3.ProjectOnPlane(ankleL - kneeL, fwd), fwd);
                    var valR = Vector3.SignedAngle(Vector3.ProjectOnPlane(kneeR - hipR, fwd), Vector3.ProjectOnPlane(ankleR - kneeR, fwd), fwd);
                    // (seen from the front on a straight leg; a bent leg's knee is judged by where it points: over its foot, K5)
                    if (flexL < 10f) Add("K2", valL);
                    if (flexR < 10f) Add("K2", valR);
                    float Track(Vector3 h, Vector3 kn, Vector3 an, Vector3 toe, float side)
                    {
                        var kd = Flat(kn - 0.5f * (h + an)); var fd = Flat(toe - an);
                        if (kd.sqrMagnitude < 1e-4f || fd.sqrMagnitude < 1e-6f) return 0f;
                        // + in: the knee pointing inside whichever of the body's front and its foot's line is further in, so it
                        // may point anywhere between the two (K5 ≤ F3s + 10° on a turned-out foot's line). Against the foot's own
                        // line only until 2026-11-17: a real relaxed knee points ahead while the foot turns out 10-28°, so real
                        // people read "in" by their toe-out and 8 of 13 quiet-standing captures failed it
                        // (docs/qa/motion_calibration.md §4)
                        var knee = Vector3.SignedAngle(fwd, kd, Vector3.up) * -side;
                        var foot = Vector3.SignedAngle(fwd, fd, Vector3.up) * -side;
                        return knee - Mathf.Max(0f, foot);
                    }
                    if (flexL >= 10f) Add("K5", Track(hipL, kneeL, ankleL, toeL, -1f));
                    if (flexR >= 10f) Add("K5", Track(hipR, kneeR, ankleR, toeR, 1f));
                    var across = hipR - hipL;
                    Add("K3", Mathf.Abs(Mathf.Asin(Mathf.Clamp(across.y / Mathf.Max(1e-4f, across.magnitude), -1f, 1f))) * Mathf.Rad2Deg);
                    // the pelvis's middle past the outer edge of the feet's line: over the standing foot is a weight shift, beyond it a
                    // hip thrown out (cm, + beyond)
                    var mid = 0.5f * (ankleL + ankleR); var half = 0.5f * Mathf.Abs(Vector3.Dot(ankleL - ankleR, rt));
                    Add("K4", (Mathf.Abs(Vector3.Dot(0.5f * (hipL + hipR) - mid, rt)) - half) * 100f);
                    _traceK = $"{flexL:0.0},{flexR:0.0},{valL:0.0},{valR:0.0}";
                }
                // the mesh, a few times a second
                // (by frames when the gate's frames are fixed: by Time.time the frames baked shifted from run to run with the
                // editor's start, docs/PEOPLE_MOTION.md §1.9, 2026-11-07)
                var every = Time.captureDeltaTime > 0f ? Mathf.Max(1, Mathf.RoundToInt(1f / (BakeHz * Time.captureDeltaTime))) : 0;
                if (every > 0 ? (++_bakeCount >= every || k == K.Walk) : (Time.time >= _nextBake || k == K.Walk))
                {
                    _bakeCount = 0;
                    _nextBake = Time.time + 1f / BakeHz;
                    MeshMeasures(k);
                }
                if (k != K.Walk && !string.IsNullOrEmpty(State)) SoleSamples(fps);   // Q1: F1 and F2 of the planted frames
                if (k == K.Stand || k == K.Walk) Palms(k);
                if (_ac == null) _ac = GetComponent<SecondFace.Game.People.ArmClearance>();
                if (_ac != null && State != null)
                {
                    if (!ArmDiag.TryGetValue(State, out var ad)) ad = (0, 0, new double[_ac.Diag.Length]);
                    for (var q = 0; q < _ac.Diag.Length && q < ad.Sum.Length; q++) ad.Sum[q] += _ac.Diag[q];
                    ArmDiag[State] = (ad.N + 1, ad.Resting + (_ac.DiagResting ? 1 : 0), ad.Sum);
                    if (ad.N == 90 && _ac.DiagResting && !ArmWhere.ContainsKey(State)) ArmWhere[State] = Where();
                }
            }
            _prevAnkleL = ankleL; _prevAnkleR = ankleR; _prevToeL = toeL; _prevToeR = toeR; _prevRoot = root; _havePrev = true;
            // (Q4: the posed skin kept for the next frame's slide; only frames it was posed this frame)
            if (kind != null && dt > 0f && _fsUsed != null)
            {
                for (var sd = 0; sd < 2; sd++) { _fsWas[sd] ??= new Vector3[_fsNow[sd].Length]; System.Array.Copy(_fsNow[sd], _fsWas[sd], _fsNow[sd].Length); }
                _fsHaveWas = true; _fsOrgWas = _fsOrg;
            }
            else _fsHaveWas = false;
        }
        private readonly Vector3[][] _fsWas = new Vector3[2][];
        private bool _fsHaveWas;

        private static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

        /// <summary>What the game's own skin says at a clipping vertex: its nearest arm point, how deep it reads it, and the body
        /// point it judged by (for the report: a clip the game does not see is a skin problem, one it sees is a push undone).</summary>
        private string Runtime(Vector3[] v, int at)
        {
            var skin = GetComponent<SecondFace.Game.People.BodySkin>();
            if (skin == null || !skin.Ready || at < 0) return "";
            var p = v[at];
            int best = -1; var bd = float.MaxValue;
            for (int i = skin.Begin(SecondFace.Game.People.BodySkin.Part.UpperArmL), to = skin.End(SecondFace.Game.People.BodySkin.Part.HandR); i < to; i++)
            {
                var d = (skin.P[i] - p).sqrMagnitude;
                if (d < bd) { bd = d; best = i; }
            }
            if (best < 0) return "";
            var inside = skin.Depth(skin.P[best], out var depth, out var n);
            var near = skin.Near;
            var nearDesc = near >= 0 ? $"{skin.PartOf(near)} point {near} off {skin.Off(near) * 100f:0.0} cm, {(skin.P[near] - skin.P[best]).magnitude * 100f:0.0} cm away" : "none";
            // (and the three body points it judged by, each with its verdict: a contact the game reads too shallow is told from
            // the points it read it by, 2026-11-25)
            return $"; the game's nearest arm point ({skin.PartOf(best)} {best}, {Mathf.Sqrt(bd) * 100f:0.0} cm from it) reads {(inside ? (depth * 100f).ToString("0.0") : "nothing")} cm, by {nearDesc} [judged by: {skin.ExplainDepth(skin.P[best], _hips.position, _root.rotation)}]";
        }

        /// <summary>Whether the game's skin has a body point where the mesh's body vertex is (a missing one: a clip it cannot
        /// see; a near one: a clip its depth test misjudges).</summary>
        private string RuntimeBody(Vector3[] v, int at)
        {
            var skin = GetComponent<SecondFace.Game.People.BodySkin>();
            if (skin == null || !skin.Ready || at < 0) return "";
            var p = v[at];
            int best = -1; var bd = float.MaxValue;
            for (int i = skin.Begin(SecondFace.Game.People.BodySkin.Part.Torso), to = skin.End(SecondFace.Game.People.BodySkin.Part.ThighR); i < to; i++)
            {
                var d = (skin.P[i] - p).sqrMagnitude;
                if (d < bd) { bd = d; best = i; }
            }
            if (best < 0) return "";
            var inv = Quaternion.Inverse(_root.rotation);
            var rel = inv * (p - _hips.position) * 100f;
            return $"; the body vertex at ({rel.x:0},{rel.y:0},{rel.z:0}) has the game's {skin.PartOf(best)} point {best} {Mathf.Sqrt(bd) * 100f:0.0} cm off it (normal {(inv * skin.N[best]).x:0.0},{(inv * skin.N[best]).y:0.0},{(inv * skin.N[best]).z:0.0})";
        }

        /// <summary>Where C1's worst contacts are written for a trace (env C1_DUMP=1: test-results/c1dump; null: never). A
        /// diagnostic only: what is measured never depends on it.</summary>
        public static readonly string C1Dump = System.Environment.GetEnvironmentVariable("C1_DUMP") == "1"
            ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results", "c1dump")) : null;

        /// <summary>For a trace of C1's worst contact in a state: the arm vertex, every triangle of the mesh with a corner within
        /// 8 cm of it (corners in cm in the hips' frame, their parts and normals, whether the gate's body set has it) and the
        /// inside test's three rays with each crossing (distance, the triangle's parts).</summary>
        private void DumpC1(Vector3[] v, Vector3[] n, int at, float depth)
        {
            if (at < 0) return;
            Directory.CreateDirectory(C1Dump);
            var inv = Quaternion.Inverse(_root.rotation);
            string P(Vector3 w) { var r = inv * (w - _hips.position) * 100f; return $"[{r.x:0.000},{r.y:0.000},{r.z:0.000}]"; }
            string N(Vector3 w) { var r = inv * w; return $"[{r.x:0.000},{r.y:0.000},{r.z:0.000}]"; }
            var p = v[at];
            var all = _baked.triangles;
            var inBody = new HashSet<long>();
            for (var t = 0; t + 2 < _bodyTris.Length; t += 3) inBody.Add(((long)_bodyTris[t] << 40) | ((long)_bodyTris[t + 1] << 20) | (long)_bodyTris[t + 2]);
            var sb = new StringBuilder();
            sb.Append($"{{\"person\":\"{Person}\",\"state\":\"{State}\",\"t\":{_clock:0.000},\"depth\":{depth * 100f:0.000},\"vertex\":{at},\"part\":\"{(Part)_seg[at]}\",\"p\":{P(p)},\"pn\":{N(n[at])},\"tris\":[");
            var first = true;
            for (var t = 0; t + 2 < all.Length; t += 3)
            {
                int a = all[t], b = all[t + 1], c = all[t + 2];
                if ((v[a] - p).sqrMagnitude > 0.0064f && (v[b] - p).sqrMagnitude > 0.0064f && (v[c] - p).sqrMagnitude > 0.0064f) continue;
                if (!first) sb.Append(',');
                first = false;
                var key = ((long)a << 40) | ((long)b << 20) | (long)c;
                sb.Append($"{{\"i\":[{a},{b},{c}],\"v\":[{P(v[a])},{P(v[b])},{P(v[c])}],\"n\":[{N(n[a])},{N(n[b])},{N(n[c])}],\"parts\":[\"{(Part)_seg[a]}\",\"{(Part)_seg[b]}\",\"{(Part)_seg[c]}\"],\"body\":{(inBody.Contains(key) ? "true" : "false")}}}");
            }
            sb.Append("],\"rays\":[");
            var away = p - _hips.position; away.y = 0f;
            away = away.sqrMagnitude > 1e-6f ? away.normalized : _root.right;
            var r0 = 0;
            foreach (var dir in new[] { away, Quaternion.AngleAxis(90f, Vector3.up) * away, Quaternion.AngleAxis(-90f, Vector3.up) * away })
            {
                if (r0++ > 0) sb.Append(',');
                sb.Append($"{{\"dir\":{N(dir)},\"hits\":[");
                var h = 0;
                for (int t = 0, k = 0; t < _bodyTris.Length; t += 3, k++)
                {
                    if (p.y < _tyLo[k] || p.y > _tyHi[k]) continue;
                    Vector3 a = _cv[_bodyTris[t]], b = _cv[_bodyTris[t + 1]], c = _cv[_bodyTris[t + 2]];
                    if (!Hit(p, dir, a, b, c, 0.8f)) continue;
                    var e1 = b - a; var e2 = c - a; var fn = Vector3.Cross(e1, e2).normalized;
                    var dist = Vector3.Dot(a - p, fn) / Mathf.Max(1e-6f, Mathf.Abs(Vector3.Dot(dir, fn))) * Mathf.Sign(Vector3.Dot(dir, fn));
                    if (h++ > 0) sb.Append(',');
                    sb.Append($"{{\"d\":{Mathf.Abs(dist) * 100f:0.00},\"i\":[{_bodyTris[t]},{_bodyTris[t + 1]},{_bodyTris[t + 2]}]}}");
                }
                sb.Append("]}");
            }
            sb.Append("]}");
            File.WriteAllText(Path.Combine(C1Dump, $"{Person}_{State.Replace(':', '_')}.json"), sb.ToString());
        }

        private SecondFace.Game.People.FootPlant _fp;
        /// <summary>For the trace: how far (along the ground) the gate's ball point is from the foot plant's own (m).</summary>
        private string Gap(int side, Vector3[] v)
        {
            if (_fp == null || _solePoint[side * 2 + 1] < 0) return "";
            var b = side == 0 ? _fp.BallL : _fp.BallR; var g = v[_solePoint[side * 2 + 1]];
            return new Vector2(g.x - b.x, g.z - b.z).magnitude.ToString("0.000");
        }

        /// <summary>For the trace: each elbow's lean out (x100) and its bend added at rest (degrees), left then right.</summary>
        private string ElbowTrace()
        {
            if (_ac == null) _ac = GetComponent<SecondFace.Game.People.ArmClearance>();
            if (_ac == null || _ac.Diag == null || _ac.Diag.Length < 16) return ",,,,,,,,,";
            var d = _ac.Diag;
            // and each hand's place: the learned extra offset and the skin's furthest out beside the leg (cm), the hand's gap (m)
            return $"{d[12]:0},{d[13]:0},{d[14]:0.0},{d[15]:0.0},{d[4]:0.0},{d[10]:0.0},{d[5]:0.0},{d[11]:0.0},{d[1]:0.000},{d[3]:0.000}";
        }
        private readonly float[] _footLow = new float[2];
        /// <summary>Each foot's lowest sole height's vertical speed this sample (m/s): a foot bears weight only while its sole
        /// neither rises nor falls (W6).</summary>
        private readonly float[] _footLowV = new float[2];
        /// <summary>Each hand's deepest point in the game's skin at each step of the arm clearance (cm; ArmClearance.HandDepth).</summary>
        private string HoldTrace()
        {
            var sk = GetComponent<SecondFace.Game.People.BodySkin>();
            var a4 = $",{_traceA4L:0.0},{_traceA4R:0.0},{(sk != null ? sk.FlankL : -1f):0.00},{(sk != null ? sk.FlankR : -1f):0.00},{_traceOutL:0.0},{_traceFwdL:0.0},{_traceOutR:0.0},{_traceFwdR:0.0}," + (_ac != null && _ac.StageA1 != null ? string.Join(",", _ac.StageA1.Select(x => x.ToString("0.0"))) + $",{_ac.HoldFlank[0]:0.00},{_ac.HoldFlank[1]:0.00}" : ",,,,,,,,,,,,,,,") + "," + _traceK + $",{(_fp != null ? _fp.Sink * 100f : 0f):0.0}" + (_ac != null ? $",{_ac.PushPart[0]},{_ac.PushDeg[0]:0.0},{_ac.PushPart[1]},{_ac.PushDeg[1]:0.0},{_ac.RestPart[0]},{_ac.RestDepth[0]:0.00},{_ac.RestBody[0]},{_ac.RestBodyY[0]:0.0},{_ac.RestDeg[0]:0.0},{_ac.RestPart[1]},{_ac.RestDepth[1]:0.00},{_ac.RestBody[1]},{_ac.RestBodyY[1]:0.0},{_ac.RestDeg[1]:0.0},{_ac.PushDepth[0]:0.00},{_ac.PushDepth[1]:0.00}" : ",,,,,,,,,,,,,,,,");
            if (_ac == null || _ac.Hold == null || _ac.Hold.Length < 8) return ",,,,,,," + a4;
            return string.Join(",", _ac.Hold.Select(x => x.ToString("0.00"))) + a4;
        }

        private string StageTrace()
        {
            if (_ac == null) _ac = GetComponent<SecondFace.Game.People.ArmClearance>();
            if (_ac == null || _ac.HandDepth == null || _ac.HandDepth.Length < 12) return ",,,,,,,,,,,";
            _ac.TraceStages = true;
            return string.Join(",", _ac.HandDepth.Select(x => (x * 100f).ToString("0.0")));
        }

        private string FootDiag()
        {
            if (_fp == null) _fp = GetComponent<SecondFace.Game.People.FootPlant>();
            if (_fp == null) return "";
            var d = _fp.Diag;
            var s = $"{d[0]:0.000},{d[1]:0.000},{d[2]:0.000},{d[3]:0.0},{d[4]:0.000},{d[5]:0.000},{d[6]:0.000},{d[7]:0.0}";
            s = d.Length >= 12 ? s + $",{d[8]:0.000},{d[9]:0.000},{d[10]:0.000},{d[11]:0.000}" : s + ",,,,";
            s = d.Length >= 14 ? s + $",{d[12]:0.000},{d[13]:0.000}" : s + ",,";
            s = d.Length >= 16 ? s + $",{d[14]:0.000},{d[15]:0.000}" : s + ",,";
            return d.Length >= 18 ? s + $",{d[16]:0.0},{d[17]:0.0}" : s + ",,";
        }

        private static readonly (HumanBodyBones Hand, HumanBodyBones P, HumanBodyBones M, HumanBodyBones D)[] Digits =
        {
            (HumanBodyBones.LeftHand, HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftIndexDistal),
            (HumanBodyBones.LeftHand, HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.LeftMiddleDistal),
            (HumanBodyBones.LeftHand, HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftRingIntermediate, HumanBodyBones.LeftRingDistal),
            (HumanBodyBones.LeftHand, HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftLittleIntermediate, HumanBodyBones.LeftLittleDistal),
            (HumanBodyBones.RightHand, HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightIndexDistal),
            (HumanBodyBones.RightHand, HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightMiddleDistal),
            (HumanBodyBones.RightHand, HumanBodyBones.RightRingProximal, HumanBodyBones.RightRingIntermediate, HumanBodyBones.RightRingDistal),
            (HumanBodyBones.RightHand, HumanBodyBones.RightLittleProximal, HumanBodyBones.RightLittleIntermediate, HumanBodyBones.RightLittleDistal),
        };

        private void Fingers()
        {
            foreach (var (hand, p, m, d) in Digits)
            {
                var th = B(hand); var tp = B(p); var tm = B(m); var td = B(d);
                if (th == null || tp == null || tm == null) continue;
                Add("A5", Vector3.Angle(tp.position - th.position, tm.position - tp.position));
                if (td != null) Add("A5", Vector3.Angle(tm.position - tp.position, td.position - tm.position));
            }
        }

        // the mesh: soles, hands at the thighs, nothing inside the body
        private readonly Vector3[] _sole = new Vector3[4];
        private readonly float[] _soleH = { 1f, 1f, 1f, 1f };
        private readonly Vector3[] _soleWas = new Vector3[4];
        private string _soleState;
        /// <summary>The vertices of each foot's heel and ball, chosen at rest (left heel, left ball, right heel, right ball).</summary>
        private readonly int[] _solePoint = { -1, -1, -1, -1 };
        private float _soleT;
        private Vector3 _soleRoot;

        /// <summary>Which way each palm faces against the body's front (A6, degrees: 0 facing forward, 90 facing the thigh,
        /// 180 facing back). Relaxed arms, hanging or swinging, never turn the palms forward.</summary>
        private void Palms(K k)
        {
            var fwd = Flat(_root.forward).normalized;
            foreach (var (hand, index, middle, little, thumb) in new[]
                     {
                         (HumanBodyBones.LeftHand, HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftThumbDistal),
                         (HumanBodyBones.RightHand, HumanBodyBones.RightIndexProximal, HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightLittleProximal, HumanBodyBones.RightThumbDistal),
                     })
            {
                var h = B(hand); var i = B(index); var m = B(middle); var l = B(little); var t = B(thumb);
                if (h == null || i == null || m == null || l == null) continue;
                var across = (l.position - i.position).normalized;
                var along = (m.position - h.position).normalized;
                var n = Vector3.Cross(across, along).normalized;
                // the palm's side is the side the curled fingers' tips and the thumb lie on
                var md = B(middle + 2);
                var probe = md != null ? md.position : (t != null ? t.position : m.position + n);
                if (Vector3.Dot(probe - m.position, n) < 0f) n = -n;
                Add("A6", Vector3.Angle(n, fwd));
            }
        }

        private readonly Dictionary<Vector3Int, List<int>> _grid = new();
        private const float Cell = 0.03f;

        private void MeshMeasures(K k)
        {
            var v = Bake(out var n);
            if (v.Length != _seg.Length) { Error = "the baked mesh changed its vertex count"; return; }
            var hasNormals = n != null && n.Length == v.Length;
            // walking, on the soles themselves: each foot's lowest skin over the ground and where it is; a sole within 2.5 cm
            // of the ground two samples running is down, and its sliding is the skate (W1, W2; Mir et al. 2023 measure on
            // foot vertices below H = 2.5 cm); the lower foot's sole is the stance's height (W6)
            // a new state starts the soles' history afresh (the gate sets the person back at the start of the next walk: a
            // teleport, not a step; it read as a 2-3 m/s skate, 2026-11-06)
            if (State != _soleState) { _soleT = 0f; _soleState = State; }
            if (k == K.Walk)
            {
                var lowest = float.MaxValue; var lowestSide = -1;
                var still = new[] { float.MaxValue, float.MaxValue };   // each foot's slowest sole point now (m/s)
                var body = _soleT > 0f && _clock > _soleT ? Flat(_root.position - _soleRoot).magnitude / (_clock - _soleT) : 0f;
                for (var side = 0; side < 2; side++)
                {
                    var part = side == 0 ? Part.FootL : Part.FootR;
                    var ankle = side == 0 ? B(HumanBodyBones.LeftFoot).position : B(HumanBodyBones.RightFoot).position;
                    var g = GroundY(ankle);
                    if (float.IsNaN(g)) continue;
                    var low = float.MaxValue;
                    for (var i = 0; i < v.Length; i++) if (_seg[i] == (byte)part) low = Mathf.Min(low, v[i].y);
                    if (low < float.MaxValue && low - g < lowest) { lowest = low - g; lowestSide = side; }
                    if (low < float.MaxValue)
                    {
                        _footLowV[side] = _soleT > 0f && _clock > _soleT ? (low - g - _footLow[side]) / (_clock - _soleT) : 0f;
                        _footLow[side] = low - g;
                    }
                    // the skate on fixed points of the sole (its heel and its ball: a rolling foot's lowest point moves along
                    // the foot as a real one's does, a fixed point down on the ground does not move), counted only while the
                    // foot bears weight, as W6 is (its slowest sole point under 0.5 m/s): a swing passes 1-2 cm over the floor
                    // at 3-5 m/s (Winter 1992; Moosabhoy et al. 2006), and a real walker failed W1 by that alone
                    // (docs/qa/motion_calibration.md §4, 2026-11-17)
                    if (_soleT > 0f && _clock > _soleT)
                        for (var q = 0; q < 2; q++)
                        {
                            var j = _solePoint[side * 2 + q];
                            if (j >= 0) still[side] = Mathf.Min(still[side], Flat(v[j] - _sole[side * 2 + q]).magnitude / (_clock - _soleT));
                        }
                    for (var q = 0; q < 2; q++)
                    {
                        var j = _solePoint[side * 2 + q];
                        if (j < 0) continue;
                        var h = v[j].y - g;
                        var slot = side * 2 + q;
                        if (h < 0.025f && _soleH[slot] < 0.025f && _soleT > 0f && _clock > _soleT && still[side] < 0.5f)
                        {
                            var speed = Flat(v[j] - _sole[slot]).magnitude / (_clock - _soleT);
                            Add("W1", speed * 100f);
                            if (body > 0.3f) Add("W2", speed / body);
                        }
                        _sole[slot] = v[j]; _soleH[slot] = h;
                    }
                }
                // the stance's height: the lower foot's sole, while it bears weight: nearly still (not a swing, not a jog's
                // flight, when both feet are off the ground and moving) and neither rising nor falling (not a toe-off: real
                // joggers' feet pass under 0.5 m/s across the ground as the heel and then the ball lift, and read 3.1-4.5 cm at
                // p98 under the stillness alone, on their own skeletons; 0.2-1.4 cm with the sole's vertical speed under
                // 0.2 m/s as well, and real walkers 0.7-1.3 either way: docs/PEOPLE_MOTION.md W6, 2026-11-17)
                if (lowestSide >= 0 && still[lowestSide] < 0.5f && Mathf.Abs(_footLowV[lowestSide]) < 0.2f) Add("W6", lowest * 100f);
                // the soles' trace (the gate's own heel and ball points, over the ground, and how fast each moves) beside
                // what the foot plant saw, frame by frame
                if (TracePath != null && State != null && TraceState != null && State.StartsWith(TraceState))
                {
                    var dtS = _soleT > 0f && _clock > _soleT ? _clock - _soleT : 0f;
                    string Sp(int q) => dtS > 0f && _solePoint[q] >= 0 ? (Flat(v[_solePoint[q]] - _soleWas[q]).magnitude / dtS).ToString("0.00") : "";
                    var path = TracePath.Replace(".csv", "_soles.csv");
                    if (!System.IO.File.Exists(path)) System.IO.File.WriteAllText(path, "state,t,body,hL,bL,hR,bR,vhL,vbL,vhR,vbR,dipL,clearL,liftL,lockL,dipR,clearR,liftR,lockR,sink,low,eL,eR,gL,gR,slipL,slipR,rL,rR,gapL,gapR,lowL,lowR\n");
                    System.IO.File.AppendAllText(path, $"{State},{Time.time:0.000},{body:0.00},{_soleH[0]:0.000},{_soleH[1]:0.000},{_soleH[2]:0.000},{_soleH[3]:0.000},{Sp(0)},{Sp(1)},{Sp(2)},{Sp(3)},{FootDiag()},{Gap(0, v)},{Gap(1, v)},{_footLow[0]:0.000},{_footLow[1]:0.000}\n");
                }
                for (var q = 0; q < 4; q++) if (_solePoint[q] >= 0) _soleWas[q] = v[_solePoint[q]];
                _soleT = _clock; _soleRoot = _root.position;
            }
            else _soleT = 0f;
            // soles (the owner, 2026-12-21, "Yes, from the skin"): each foot's heel and ball, the lowest vertex of each part of its skin as
            // baked now (the parts fixed on the foot in the bind: FootSkin), in place of the nearest-bone foot part's windows laid along
            // the foot's level line now, which a kneeling foot foreshortens (the line's length is the toes' level reach, short on a foot on end)
            if (k != K.Walk)
                for (var side = 0; side < 2; side++)
                {
                    var sd = side;
                    var (heel, ball, _, _) = PartLows(sd, j => v[_fsI[sd][j]]);
                    // Q4's check: the skin posed this frame (PoseFeet: Q1's stance, the hold and F4) against
                    // this bake, both as offsets from the renderer (P8b, 2026-12-21: in one frame, not as world points 70 m out)
                    var err = 0f; var bk = _fsBaked[sd]; var now = _fsNow[sd];
                    for (var j = 0; j < bk.Length; j++) err = Mathf.Max(err, (bk[j] - now[j]).magnitude);
                    if (err > FootSkinErr) { FootSkinErr = err; if (err > 1e-5f) Debug.Log($"MotionProbe {Person}: foot skin posed vs baked {err * 100f:0.0000} cm ({State}, {(sd == 0 ? "L" : "R")}), the most so far"); }
                    var gh = GroundY(heel); var gb = GroundY(ball);
                    if (float.IsNaN(gh) || float.IsNaN(gb)) continue;
                    var hh = (heel.y - gh) * 100f; var bh = (ball.y - gb) * 100f;
                    // a lifted foot (a step) is not standing on anything: only a foot with some of its sole down is held to F1;
                    // how much of the time a standing foot is in the air is F5
                    var up = Mathf.Min(hh, bh) >= 3f;
                    if (k == K.Stand) Add("F5", up ? 1f : 0f);
                    // F1 by the point that bears the weight (the owner, 2026-12-16): the ball under a raised heel, the heel under
                    // raised toes; a raised heel is F2's (standing ±2 cm, each fight state its own). Q1 (2026-12-21): only on the
                    // frames the foot is planted, so each is kept with its frame and written once the stance is known (SoleSamples)
                    if (!up && _f4Added[sd]) _soleNow.Add((sd, _f4Count[sd] - 1, hh, bh, _held));
                }
            // once, standing: the game's own skin points (BodySkin, posed from the bones as they are now) against this very
            // mesh: each should lie on one of its vertices (calibration is no moment for it: SetHumanPose there moves the
            // skeleton until the animation takes it back)
            if (SkinFit == null && k == K.Stand)
            {
                var skin = GetComponent<SecondFace.Game.People.BodySkin>();
                if (skin != null && skin.Ready)
                {
                    skin.Pose();
                    var worstFit = 0f; var sumFit = 0.0; var worstAt = -1; var normalOff = 0;
                    for (var q = 0; q < skin.Count; q++)
                    {
                        var best = float.MaxValue; var bi = -1;
                        for (var i = 0; i < v.Length; i++) { var d = (v[i] - skin.P[q]).sqrMagnitude; if (d < best) { best = d; bi = i; } }
                        var dist = Mathf.Max(0f, Mathf.Sqrt(best) - skin.Off(q));
                        sumFit += dist;
                        if (dist > worstFit) { worstFit = dist; worstAt = q; }
                        if (bi >= 0 && hasNormals && Vector3.Dot(n[bi], skin.N[q]) < 0.5f) normalOff++;
                    }
                    SkinFit = $"{State}: mean {sumFit / Mathf.Max(1, skin.Count) * 100:0.00} cm, worst {worstFit * 100:0.0} cm (point {worstAt}), normals off {normalOff} of {skin.Count}";
                    SkinWhy = skin.Explain(worstAt);
                }
            }
            // the body's surface near the hands: torso, hips and thighs, in a grid
            _grid.Clear();
            for (var i = 0; i < v.Length; i++)
            {
                var s = (Part)_seg[i];
                if (s != Part.Torso && s != Part.ThighL && s != Part.ThighR) continue;
                var c = new Vector3Int(Mathf.FloorToInt(v[i].x / Cell), Mathf.FloorToInt(v[i].y / Cell), Mathf.FloorToInt(v[i].z / Cell));
                if (!_grid.TryGetValue(c, out var l)) _grid[c] = l = new List<int>();
                l.Add(i);
            }
            var depthMax = 0f;
            string worst = null;
            var worstVertex = -1; var worstBody = -1;
            var gapL = float.MaxValue; var gapR = float.MaxValue;
            int hvL = -1, bvL = -1, hvR = -1, bvR = -1;
            _handL.Clear(); _handR.Clear();
            // the hips' and thighs' points for the hands' gap, every one (the gap may be wider than the grid's reach; every
            // third of a Rocketbox mesh's points, 4-5 cm apart, overstated the gap by several cm)
            var coarse = new List<int>();
            for (var i = 0; i < v.Length; i++)
            {
                var s = (Part)_seg[i];
                if (s == Part.ThighL || s == Part.ThighR || (s == Part.Torso && v[i].y < _hips.position.y + 0.15f)) coarse.Add(i);
            }
            if (_isCoarse == null || _isCoarse.Length != v.Length) _isCoarse = new bool[v.Length];
            System.Array.Clear(_isCoarse, 0, _isCoarse.Length);
            foreach (var j in coarse) _isCoarse[j] = true;
            for (var i = 0; i < v.Length; i++)
            {
                var s = (Part)_seg[i];
                var hand = s == Part.HandL || s == Part.HandR;
                if (!hand && s != Part.ForearmL && s != Part.ForearmR && !_armLow[i]) continue;
                var p = v[i];
                var c = new Vector3Int(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.y / Cell), Mathf.FloorToInt(p.z / Cell));
                // the three nearest points of the body's surface: inside only when all three face away from the point (a
                // single nearest point can be the inside of a hem or a layer, facing in)
                float b0 = float.MaxValue, b1 = float.MaxValue, b2 = float.MaxValue; int i0 = -1, i1 = -1, i2 = -1;
                for (var dx = -1; dx <= 1; dx++)
                    for (var dy = -1; dy <= 1; dy++)
                        for (var dz = -1; dz <= 1; dz++)
                            if (_grid.TryGetValue(new Vector3Int(c.x + dx, c.y + dy, c.z + dz), out var l))
                                foreach (var j in l)
                                {
                                    var d = (v[j] - p).sqrMagnitude;
                                    if (d < b0) { b2 = b1; i2 = i1; b1 = b0; i1 = i0; b0 = d; i0 = j; }
                                    else if (d < b1) { b2 = b1; i2 = i1; b1 = d; i1 = j; }
                                    else if (d < b2) { b2 = d; i2 = j; }
                                }
                if (i2 >= 0 && hasNormals)
                {
                    var depth = Mathf.Min(-Vector3.Dot(p - v[i0], n[i0]), Mathf.Min(-Vector3.Dot(p - v[i1], n[i1]), -Vector3.Dot(p - v[i2], n[i2])));
                    if (depth > 0f) _candidates.Add((i, i0, depth));
                }
                if (hand && k == K.Stand && (i % 2 == 0))
                {
                    var g = float.MaxValue; var gj = -1;
                    foreach (var j in coarse) { var dj = (v[j] - p).sqrMagnitude; if (dj < g) { g = dj; gj = j; } }
                    if (s == Part.HandL) { _handL.Add(i); if (g < gapL) { gapL = g; hvL = i; bvL = gj; } }
                    else { _handR.Add(i); if (g < gapR) { gapR = g; hvR = i; bvR = gj; } }
                }
            }
            // a candidate is in the body only if rays from it cross the body's surface an odd number of times (two of three
            // level rays): the three nearest points can all face away from a point beside the top of a shoulder or below
            // a hem, which is outside (2026-11-06)
            _planeMax = 0f;
            if (_candidates.Count > 0)
            {
                Collide(v);
                // the measure: the deepest confirmed candidate's depth under the drawn surface (its nearest point on the body's
                // triangles). The vertices' planes only find the candidates, deepest first; on a convex surface they are behind it,
                // so a candidate whose plane depth is under the deepest drawn depth so far cannot be deeper (where they are not, a
                // concave crease, the planes find no candidate at all, as before)
                _candidates.Sort((x, y) => y.Depth.CompareTo(x.Depth));
                foreach (var (i, i0, plane) in _candidates) if (InBody(v[i])) { _planeMax = plane; break; }
                foreach (var (i, i0, plane) in _candidates)
                {
                    if (plane <= depthMax) break;   // (sorted: no later candidate is deeper)
                    var depth = DrawnDepth(v[i], v, _bodyTris, _tLo, _tHi, plane + 0.05f);
                    if (depth <= depthMax || !InBody(v[i])) continue;
                    depthMax = depth;
                    worstVertex = i; worstBody = i0;
                    worst = $"{(Part)_seg[i]} vertex {i} {depth * 100f:0.0} cm under the drawn surface ({plane * 100f:0.0} cm behind {(Part)_seg[i0]} vertex {i0}'s plane) (at {(v[i0].y - _root.position.y):0.00} m, normal {n[i0].x:0.00},{n[i0].y:0.00},{n[i0].z:0.00} in the body's frame {Quaternion.Inverse(_root.rotation) * n[i0]})";
                }
                _candidates.Clear();
            }
            // (C1's reading before Q7 and Q8, on the body's mesh by the nearest bone: kept beside C1, unchanged, never judged; the
            // gate writes it beside C1 and holds it to what it was, so that a measure batch shows it moved nobody)
            Add("C1o", depthMax * 100f);
            // (the vertices' planes' reading, C1 before 2026-11-18: a diagnostic beside the verdict, never judged, for the record of
            // the cells the drawn surface changed)
            Add("C1v", _planeMax * 100f);
            // C1: on the drawn surfaces (Q7 and Q8, above DrawnSurfaces), when they could be set up for this person
            if (_surfs.Count > 0) Add("C1", DrawnC1(v, hasNormals ? n : null) * 100f);
            if (depthMax > 0.005f && worst != null && (!WorstClip.TryGetValue(State, out var w) || w.Item1 < depthMax))
            {
                WorstClip[State] = (depthMax, worst + Runtime(v, worstVertex) + RuntimeBody(v, worstBody));
                if (C1Dump != null) DumpC1(v, n, worstVertex, depthMax);
            }
            // the hands' gap to the hips' and thighs' surface, not to their vertices: a coarse thigh's vertices stand 6-7 cm
            // apart, so a hand resting 1.5 cm off its skin read 6 cm from the nearest vertex (A4, 2026-11-08); the nearest
            // point on their triangles (the vertex's gap is never less: the surface passes through every vertex)
            var cpL = bvL >= 0 ? v[bvL] : Vector3.zero; var cpR = bvR >= 0 ? v[bvR] : Vector3.zero;
            if (k == K.Stand)
            {
                Surface(v, _handL, ref gapL, ref hvL, ref bvL, ref cpL);
                Surface(v, _handR, ref gapR, ref hvR, ref bvR, ref cpR);
            }
            if (k == K.Stand)
            {
                if (gapL < float.MaxValue) Add("A4", Mathf.Sqrt(gapL) * 100f);
                if (gapR < float.MaxValue) Add("A4", Mathf.Sqrt(gapR) * 100f);
                _traceA4L = gapL < float.MaxValue ? Mathf.Sqrt(gapL) * 100f : -1f;
                _traceA4R = gapR < float.MaxValue ? Mathf.Sqrt(gapR) * 100f : -1f;
                // (the worst past the limit, and where: the gate's vertices and the game's own nearest hand and body points)
                var inv = Quaternion.Inverse(_root.rotation);
                string Lc(Vector3 w) { var r = inv * (w - _hips.position) * 100f; return $"({r.x:0},{r.y:0},{r.z:0})"; }
                for (var side = 0; side < 2; side++)
                {
                    var a4 = side == 0 ? _traceA4L : _traceA4R;
                    int hv = side == 0 ? hvL : hvR, bv = side == 0 ? bvL : bvR;
                    var cp = side == 0 ? cpL : cpR;
                    if (a4 <= 6f || hv < 0 || bv < 0) continue;
                    if (WorstHand.TryGetValue(State, out var wh) && wh.Item1 >= a4) continue;
                    var game = _ac != null ? Where(side == 0 ? 1 : 3, side == 0 ? "L hand" : "R hand") : "no clearance";
                    var gate = $"{(side == 0 ? "L" : "R")} {(Part)_seg[hv]} vertex {hv} {Lc(v[hv])} -> {(Part)_seg[bv]} by vertex {bv} at {Lc(cp)} {a4:0.0} cm";
                    var arm = _ac != null && _ac.Diag.Length >= 4 ? $"; the game's hand gap then {_ac.Diag[side == 0 ? 1 : 3] * 100f:0.0} cm, resting {_ac.DiagResting}" : "";
                    WorstHand[State] = (a4, $"{gate}; the game's {game}{arm}; a1 {(side == 0 ? _traceA1L : _traceA1R):0.0}");
                }
            }
        }

        private readonly List<int> _handL = new(), _handR = new();
        private bool[] _isCoarse;
        private int[] _gapTris;

        /// <summary>A hand's gap (squared, m²) brought down to the nearest point on the hips' and thighs' triangles (those
        /// whose three vertices are among the gap's points), from its gap to their vertices.</summary>
        private void Surface(Vector3[] v, List<int> hand, ref float gap2, ref int hv, ref int bv, ref Vector3 cp)
        {
            if (hand.Count == 0 || gap2 == float.MaxValue) return;
            if (_gapTris == null)
            {
                var all = _baked.triangles;
                var keep = new List<int>();
                bool Body(int i) { var s = (Part)_seg[i]; return s == Part.Torso || s == Part.ThighL || s == Part.ThighR; }
                for (var t = 0; t + 2 < all.Length; t += 3)
                    if (Body(all[t]) && Body(all[t + 1]) && Body(all[t + 2])) { keep.Add(all[t]); keep.Add(all[t + 1]); keep.Add(all[t + 2]); }
                _gapTris = keep.ToArray();
            }
            var lo = v[hand[0]]; var hi = lo;
            foreach (var i in hand) { lo = Vector3.Min(lo, v[i]); hi = Vector3.Max(hi, v[i]); }
            var best = Mathf.Sqrt(gap2);
            for (var t = 0; t + 2 < _gapTris.Length; t += 3)
            {
                int a = _gapTris[t], b = _gapTris[t + 1], c = _gapTris[t + 2];
                if (!_isCoarse[a] || !_isCoarse[b] || !_isCoarse[c]) continue;
                var tlo = Vector3.Min(v[a], Vector3.Min(v[b], v[c])); var thi = Vector3.Max(v[a], Vector3.Max(v[b], v[c]));
                if (BoxGap(lo, hi, tlo, thi) >= best) continue;
                foreach (var i in hand)
                {
                    var p = v[i];
                    if (BoxGap(p, p, tlo, thi) >= best) continue;
                    var q = ClosestOnTriangle(p, v[a], v[b], v[c]);
                    var d = (q - p).magnitude;
                    if (d < best) { best = d; hv = i; bv = a; cp = q; }
                }
            }
            gap2 = best * best;
        }

        private static float BoxGap(Vector3 alo, Vector3 ahi, Vector3 blo, Vector3 bhi)
        {
            var dx = Mathf.Max(0f, Mathf.Max(blo.x - ahi.x, alo.x - bhi.x));
            var dy = Mathf.Max(0f, Mathf.Max(blo.y - ahi.y, alo.y - bhi.y));
            var dz = Mathf.Max(0f, Mathf.Max(blo.z - ahi.z, alo.z - bhi.z));
            return Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        /// <summary>The nearest point to p on the triangle abc (Ericson, Real-Time Collision Detection, 5.1.5).</summary>
        private static Vector3 ClosestOnTriangle(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            var ab = b - a; var ac = c - a; var ap = p - a;
            var d1 = Vector3.Dot(ab, ap); var d2 = Vector3.Dot(ac, ap);
            if (d1 <= 0f && d2 <= 0f) return a;
            var bp = p - b;
            var d3 = Vector3.Dot(ab, bp); var d4 = Vector3.Dot(ac, bp);
            if (d3 >= 0f && d4 <= d3) return b;
            var vc = d1 * d4 - d3 * d2;
            if (vc <= 0f && d1 >= 0f && d3 <= 0f) return a + ab * (d1 / (d1 - d3));
            var cp = p - c;
            var d5 = Vector3.Dot(ab, cp); var d6 = Vector3.Dot(ac, cp);
            if (d6 >= 0f && d5 <= d6) return c;
            var vb = d5 * d2 - d1 * d6;
            if (vb <= 0f && d2 >= 0f && d6 <= 0f) return a + ac * (d2 / (d2 - d6));
            var va = d3 * d6 - d5 * d4;
            if (va <= 0f && (d4 - d3) >= 0f && (d5 - d6) >= 0f) return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
            var denom = 1f / (va + vb + vc);
            return a + ab * (vb * denom) + ac * (vc * denom);
        }

        private void OnDestroy()
        {
            if (_baked != null) Destroy(_baked);
            foreach (var s in _surfs) if (s.Baked != null) Destroy(s.Baked);
            _cv = null;
            _hp?.Dispose();
        }
    }
}
