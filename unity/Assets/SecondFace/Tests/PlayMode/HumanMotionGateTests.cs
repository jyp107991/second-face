using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using NUnit.Framework;
using SecondFace.Core.Combat;
using SecondFace.Core.Content;
using SecondFace.Core.Inventory;
using SecondFace.Core.Npc;
using SecondFace.Core.Stats;
using SecondFace.Game.Fighting;
using SecondFace.Game.People;
using SecondFace.Game.Play;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SecondFace.Tests
{
    /// <summary>
    /// The motion and posture gate (docs/PEOPLE_MOTION.md, binding: "humans that look and move like humans"). People made
    /// by the game's own code (<see cref="PeopleService.Animate"/> for residents, <see cref="Walker.Animate"/> for the
    /// player's body) with every runtime system on, played through every state the game shows them in (the four idles on
    /// flat and sloped ground, looking at someone round them, each gesture and its end, the conversation turn, walking,
    /// jogging, sneaking, straight and round a bend, two people talking, and fighting: each weapon's ready stance, aim and
    /// shots, blows, a block, a crit's stagger, cover, a throw, a reload, the weapon carried over a walk, hands up, a fall
    /// and the get-up, through the game's own fight view), measured every frame by <see cref="MotionProbe"/> and held to
    /// the limits taken from real people (§2 there; the fight's from real fighters, §2.7). Writes test-results/motion_gate.json and .md; captures
    /// from the game camera (default and closest zoom), the conversation view and human height. Any measure past its
    /// limit fails the gate (S2).
    /// </summary>
    public class HumanMotionGateTests
    {
        /// <summary>The quick set (every CI run): women and men, slim, broad and heavy, young and old, several peoples and
        /// trades' clothes; the last is made as the player's body.</summary>
        public static readonly string[] Quick =
        {
            "Female_Adult_01", "Female_Adult_09", "Business_Female_02", "Construction_Female_01", "Male_Adult_08", "Male_Adult_03",
            "Construction_Male_03", "Male_Adult_12", "Police_Male_07", "Female_Adult_04",
        };

        private const float Lane = 7f;
        private static readonly string[] Gestures = { "talk", "talk_b", "argue", "drink", "wave", "stretch", "yawn", "yawn_b" };

        // ---------------------------------------------------------------- limits (docs/PEOPLE_MOTION.md §2)

        public sealed class Lim
        {
            public string M;
            public float Lo = float.NegativeInfinity, Hi = float.PositiveInfinity, CapLo = float.NegativeInfinity, CapHi = float.PositiveInfinity;
            public float MeanMax = float.PositiveInfinity, Over = float.PositiveInfinity, OverFrac = 1f;
        }

        private const float Inf = float.PositiveInfinity;

        // ---------------------------------------------------------------- the arm's hang by build (docs/qa/motion_calibration.md §9)
        /// <summary>A man's upper arm hangs further out the broader his trunk where the elbow hangs (docs/qa/arm_build_evidence.md:
        /// Cau et al., Shewhorak's walkers, the clearance geometry on ANSUR II; the coordinator's decision, 2026-11-18): standing,
        /// A1 ≤ 20 + <see cref="A1PerCm"/>·e, where e is his BODY's breadth at the hanging elbow past ANSUR II men's median at
        /// his stature (<see cref="AnsurWaistShare"/> of it: the median of waist breadth over stature, 4,082 men, nude), held
        /// to <see cref="BuildMaxCm"/>, the edge of the data. The body's breadth: his TorsoProfile as built (the game's own
        /// garment layers left out) less twice his base's baked top (docs/qa/gates/motion_build_tops.json: a shirt 0.3 cm a
        /// side, a knit 0.6, a jacket or coat 1.3; a top that cannot be classified a jacket's, the stricter limit). The base
        /// limit of 20 already holds real people's ordinary clothes, so clothes counted into e would count twice. The
        /// conservative end of the evidence (k 0.43 of its 0.43-1.29° per cm). Women keep 20 until a woman's reference
        /// exists; the cap stays 28.</summary>
        public const float A1PerCm = 0.37f, AnsurWaistShare = 0.18588f, BuildMaxCm = 9f;
        private static readonly Dictionary<string, float> BuildCm = new();
        private static readonly Dictionary<string, string> BuildTop = new();
        private static Newtonsoft.Json.Linq.JObject _tops;
        private static (string Class, float Cm) Top(string id)
        {
            if (_tops == null)
            {
                var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "qa", "gates", "motion_build_tops.json"));
                _tops = File.Exists(path) ? Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(path)) : new Newtonsoft.Json.Linq.JObject();
            }
            var cls = (string)_tops["bases"]?[id] ?? "jacket";
            var cm = (float?)_tops["allowance_cm"]?[cls] ?? 1.3f;
            return (cls, cm);
        }

        /// <summary>A man's e (cm; 0 for a woman, or where his trunk is no broader than the median).</summary>
        private static float Build(GameObject go, Animator a, bool male, string id)
        {
            if (!male || a == null) return 0f;
            var tp = go.GetComponentInChildren<TorsoProfile>();
            var hips = a.GetBoneTransform(HumanBodyBones.Hips); var up = a.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            var lo = a.GetBoneTransform(HumanBodyBones.LeftLowerArm); var upR = a.GetBoneTransform(HumanBodyBones.RightUpperArm);
            if (tp == null || hips == null || up == null || lo == null || upR == null) return 0f;
            // the stature: the body's own mesh at its bind, as the audit measures it (a renderer's bounds are padded: 7-9 cm over)
            var top = float.MinValue; var baked = new Mesh();
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (r.sharedMesh == null) continue;
                r.BakeMesh(baked, false);
                var m = r.transform.localToWorldMatrix;
                foreach (var v in baked.vertices) top = Mathf.Max(top, m.MultiplyPoint3x4(v).y);
            }
            Object.Destroy(baked);
            if (top == float.MinValue) return 0f;
            var stature = (top - go.transform.position.y) * 100f;
            // the hanging elbow's height in the profile's frame (the hips' at rest): the shoulder joints less the upper arm
            var elbowY = 0.5f * (up.position.y + upR.position.y) - (lo.position - up.position).magnitude - hips.position.y;
            // the profile as built (its Rx: Sample adds the game's garment layers worn over it)
            if (tp.Rx == null || tp.Rx.Length < 2) return 0f;
            var f = (elbowY / Mathf.Max(0.01f, go.transform.lossyScale.y) - tp.Bottom) / tp.Step;
            if (f < 0f || f > tp.Rx.Length - 1) return 0f;
            var i0 = Mathf.Min((int)f, tp.Rx.Length - 2);
            var rx = Mathf.Lerp(tp.Rx[i0], tp.Rx[i0 + 1], f - i0);
            var built = 2f * rx * go.transform.lossyScale.x * 100f;
            var (cls, side) = Top(id);
            var breadth = built - 2f * side;
            var e = Mathf.Clamp(breadth - AnsurWaistShare * stature, 0f, BuildMaxCm);
            BuildTop[id] = $"{cls} {side:0.0}";
            Debug.Log($"HumanMotionGate build: {id} trunk at the hanging elbow {built:0.0} cm as built, its top a {cls} ({side:0.0} cm a side), the body {breadth:0.0}, stature {stature:0.0} cm, the median {AnsurWaistShare * stature:0.0}, e {e:0.0}");
            return e;
        }
        // ---------------------------------------------------------------- the aim's elbow moved to each body (calibration §13)
        /// <summary>Wan Din &amp; Rambely 2012's shooters: the trigger elbow's mean flexion at the shot (°) and their mean stature (cm).</summary>
        public const float AimPaperFlex = 118f, AimPaperStatureCm = 166.3f;
        /// <summary>Drillis &amp; Contini 1966's segments as shares of stature (the upper arm, shoulder joint to elbow; the forearm,
        /// elbow to wrist; the hand, wrist to fingertip) and the grip's place in the hand from ANSUR 1988's men (Gordon et al. 1989:
        /// wrist to the centre of grip 6.97 cm over hand length 19.38 cm).</summary>
        public const float DcUpperArm = 0.186f, DcForearm = 0.146f, DcHand = 0.108f, AnsurGripShare = 6.97f / 19.38f;

        /// <summary>The paper's actor's shoulder joint to grip (cm): his upper arm and his elbow to grip at 118° of flexion. A rigid
        /// rifle fixes it, so each body's flexion is the one that puts its own grip there (never the game rifle's own distance:
        /// with it the check would be the IK's own).</summary>
        public static float AimPaperD
        {
            get
            {
                float a = DcUpperArm * AimPaperStatureCm, b = (DcForearm + AnsurGripShare * DcHand) * AimPaperStatureCm;
                return Mathf.Sqrt(a * a + b * b - 2f * a * b * Mathf.Cos((180f - AimPaperFlex) * Mathf.Deg2Rad));
            }
        }

        /// <summary>The elbow's flexion (°, 0 straight) that puts a grip <paramref name="d"/> from the shoulder joint on an upper arm
        /// <paramref name="upper"/> and an elbow to grip <paramref name="elbowToGrip"/> (one unit throughout), by the law of cosines;
        /// NaN where no flexion can (beyond the arm's full extension, or nearer than its segments fold).</summary>
        public static float AimFlexAt(float upper, float elbowToGrip, float d)
        {
            if (upper <= 0f || elbowToGrip <= 0f || d > upper + elbowToGrip || d < Mathf.Abs(upper - elbowToGrip)) return float.NaN;
            var c = (upper * upper + elbowToGrip * elbowToGrip - d * d) / (2f * upper * elbowToGrip);
            return 180f - Mathf.Acos(Mathf.Clamp(c, -1f, 1f)) * Mathf.Rad2Deg;
        }

        /// <summary>A body's shift of the aim's A2 band (°): its flexion at the paper's d less the paper's 118 (NaN: out of its reach).</summary>
        public static float AimDelta(float upperCm, float elbowToGripCm) => AimFlexAt(upperCm, elbowToGripCm, AimPaperD) - AimPaperFlex;

        /// <summary>A body's own segments (cm, as built): the main (right) arm's upper arm, shoulder joint to elbow, and its elbow
        /// to its own grip point (<see cref="Hand.Centre"/>, the handle's axis in a closed hand) on a straight wrist, as the
        /// paper's actor's are taken. Joint to joint, so the pose it stands in does not change them.</summary>
        internal static (float Upper, float ElbowToGrip) AimSegments(Animator a)
        {
            var h = new Hand(a, false);
            if (!h.Ready) return (0f, 0f);
            var wrist = h.Bone.position;
            return ((h.Lower.position - h.Upper.position).magnitude * 100f, ((wrist - h.Lower.position).magnitude + (h.CentreNow - wrist).magnitude) * 100f);
        }
        private static readonly Dictionary<string, float> AimDeltaDeg = new();
        /// <summary>The butt's distance from its shoulder pocket in the long gun's aim (cm, per person and state): a check
        /// logged with the gate's diagnostics, not a measure.</summary>
        private static readonly Dictionary<(string, string), List<float>> StockDiag = new();

        private static Lim L(string m, float lo, float hi, float capLo, float capHi) => new() { M = m, Lo = lo, Hi = hi, CapLo = capLo, CapHi = capHi };

        private static readonly Lim F4 = new() { M = "F4", MeanMax = 3f, Over = 10f, OverFrac = 0.02f };
        private static readonly Lim C1 = L("C1", -Inf, 0.5f, -Inf, 1.5f);
        private static readonly Lim A6 = L("A6", 50f, Inf, 35f, Inf);
        private static readonly Lim F1 = L("F1", -1.5f, 2.5f, -3f, 4f);
        private static readonly Lim F2 = L("F2", -2f, 2f, -4f, 4f);

        /// <summary>Standing, the upper arm's hang: 20 (28) for everyone, raised for a broad man by his build (Build).</summary>
        private static readonly Lim StandA1 = L("A1", -Inf, 20f, -Inf, 28f);

        private static readonly Lim[] StandLimits =
        {
            StandA1, L("A2", 5f, 35f, 0f, 50f), L("A3", -Inf, 30f, -Inf, 40f), L("A4", -Inf, 6f, -Inf, 10f),
            L("A5", 8f, 55f, 3f, 75f), L("S1", -Inf, 6f, -Inf, 10f), L("H1", -15f, 8f, -25f, 12f), L("H2", -Inf, 30f, -Inf, 45f),
            L("H3", -Inf, 10f, -Inf, 15f), F1, F2, L("F3w", 8f, 32f, 5f, 40f), L("F3a", -Inf, 12f, -Inf, 20f), L("F3s", -Inf, 25f, -Inf, 35f), F4, C1,
            new() { M = "F5", MeanMax = 0.12f }, A6,
            L("K1", -Inf, 8f, -Inf, 12f), L("K2", -Inf, 6f, -Inf, 10f), L("K3", -Inf, 5f, -Inf, 8f), L("K4", -Inf, 2f, -Inf, 4f), L("K5", -Inf, 10f, -Inf, 20f),
        };

        private static Lim[] GestureLimits(string g) => new[]
        {
            C1, F1, F2, F4, L("H1", -25f, 15f, -30f, 20f), L("H2", -Inf, 30f, -Inf, 45f),
            g is "stretch" or "stretch_m" or "yawn" or "yawn_b" ? L("S1", -Inf, 20f, -Inf, 20f) : L("S1", -Inf, 10f, -Inf, 10f),
        };

        private static readonly Lim[] TurnLimits = { F4, F1, F2, C1, L("T1", -Inf, 20f, -Inf, 20f) };

        private static readonly Lim[] WalkLimits =
        {
            new() { M = "W1", MeanMax = 8f, Over = 15f, OverFrac = 0.05f }, new() { M = "W2", MeanMax = 0.10f }, L("W6", -1.5f, 2.5f, -3f, 4f),
            L("W3", -Inf, 35f, -Inf, 45f), L("W4", -25f, 8f, -32f, 12f), L("W5", -Inf, 25f, -Inf, 35f), C1, A6,
        };

        /// <summary>Jogging swings the arms further than walking: real joggers at the game's jog pace (CMU 35, 16; 2.7-3.4 m/s)
        /// swing the upper arm 39-52° at p98 (docs/qa/motion_calibration.md §3.2, 2026-11-17).</summary>
        private static readonly Lim[] JogLimits = WalkLimits.Select(l => l.M == "W3" ? L("W3", -Inf, 55f, -Inf, 65f) : l).ToArray();

        /// <summary>The pace each gait is played at for this body at the game's speeds (P1: the playback rate, the clip's own
        /// cadence times it; Pace keeps it within its RateMin-RateMax) and the cadence that gives (P2, steps a minute: walking
        /// 80-135, Hollman et al. 2011, Frimenko et al. 2015; jogging and running 145-200, Cavanagh &amp; Kram 1989, Heiderscheit et
        /// al. 2011; the clip QA's norms, tools/unity/motion/clip_qa.py). A clip played past its natural cadence (a misread frame
        /// rate, a woman's slow walk hurried to the player's pace) reads here (T6, docs/MOTION_ROOT_CAUSE.md §7).</summary>
        private static readonly Lim[] PaceWalkLimits = { L("P1", 0.8f, 1.25f, 0.8f, 1.25f), L("P2", 80f, 135f, 80f, 135f) };
        private static readonly Lim[] PaceJogLimits = { L("P1", 0.8f, 1.25f, 0.8f, 1.25f), L("P2", 145f, 200f, 145f, 200f) };

        private static readonly Lim[] TalkLimits = StandLimits.Concat(new[] { L("T2", -Inf, 20f, -Inf, 20f), L("T3", 0.9f, 1.6f, 0.9f, 1.6f) }).ToArray();

        // ---------------------------------------------------------------- the fight's states (docs/PEOPLE_MOTION.md §2.7)
        // Real fighters' p2…p98 as the limit, their min…max as the cap, each state's trials pooled (docs/qa/motion_calibration.md
        // §7, accepted for WP2 2026-11-17; the long-gun aim provisional: two actors, a mimed gun). They apply only while the
        // game shows the fight's own stance: quiet standing's and walking's limits above are not loosened by them. Kb is the
        // more bent knee; WG1 the weapon's main grip from the palm's centre and WG2 the off hand's palm from its grip (cm,
        // COMBAT.md A1).

        private static readonly Lim[] GuardLegsHead =
        {
            L("K1", -Inf, 67f, -Inf, 81f), L("Kb", -Inf, 75.5f, -Inf, 94.5f), L("H1", -26.9f, 10.3f, -33.0f, 14.0f), L("H2", -Inf, 55.9f, -Inf, 59.5f),
            L("H3", -Inf, 19.5f, -Inf, 21.5f), L("F2", -Inf, 9.8f, -Inf, 14.4f), L("F3w", 21.2f, 70.4f, 3.9f, 79.2f),
        };
        private static readonly Lim[] GuardArms = { L("A1", -Inf, 103f, -Inf, 119f), L("A2", 112.8f, 146.9f, 109.3f, 149.9f) };
        /// <summary>The arms within the guard's caps in one frame (a guard after a throw is held from the first such frame: MotionProbe GH).</summary>
        internal static bool GuardArmsIn(float a1, float a2) => a1 <= GuardArms[0].CapHi && a2 >= GuardArms[1].CapLo && a2 <= GuardArms[1].CapHi;
        /// <summary>A guard after a throw is held in time (seconds; <see cref="MotionProbe.GuardHeldWithin"/>, borrowed from women's raises).</summary>
        private static readonly Lim[] GuardHeld = { L("GH", -Inf, MotionProbe.GuardHeldWithin, -Inf, MotionProbe.GuardHeldWithin) };
        private static readonly Lim[] StrikeLegsHead =
        {
            L("K1", -Inf, 82f, -Inf, 89f), L("Kb", -Inf, 90.5f, -Inf, 97.1f), L("H1", -41.9f, 16.8f, -53.3f, 22.9f), L("H2", -Inf, 56.8f, -Inf, 65.9f),
            L("H3", -Inf, 22.1f, -Inf, 25.7f), L("F2", -Inf, 13.2f, -Inf, 14.7f), L("F3w", 16.4f, 83.2f, 1.3f, 90.5f),
        };
        private static readonly Lim[] StrikeArms = { L("A1", -Inf, 88.5f, -Inf, 112f), L("A2", 100.4f, 149.3f, 41.1f, 161.3f) };
        /// <summary>The working elbow in a blow as it was until 2026-12-26 (five actors; docs/qa/motion_calibration.md §15 has the fourteen karate fighters
        /// that moved it, 12 of them past its 140.5): never judged, its failing cells written beside the verdict (oldReadings).</summary>
        private static readonly Lim StrikeElbowWas = L("A2", 83.9f, 140.5f, 41.1f, 145.7f);
        /// <summary>A set's limits of a measure as another state's crossfade may borrow them (<see cref="MotionProbe.ByWhatIsShown"/>): the p2 and p98 alone, only of
        /// the sets measured on fighters; the long gun's aim elbow moves with each body, so none is lent.</summary>
        internal static (float Lo, float Hi)? BandOf(string set, string measure)
        {
            if (!(set is "guard" or "ready" or "strike" or "strike2" or "dodge" or "aim" or "aim_pistol" or "crouch" or "throw" or "hit")) return null;
            if (measure == "A2" && set is "aim") return null;
            var lim = CombatLimits(set).FirstOrDefault(l => l.M == measure);
            return lim == null ? ((float, float)?)null : (lim.Lo, lim.Hi);
        }

        /// <summary>The long-gun aim from three actors (docs/qa/motion_calibration.md §8, combat set v4, 2026-11-17: CMU 79_96, 80_03
        /// and 100STYLE's Swat_ID, the third bending both knees as real shooters do; the head from 79_96 and 100STYLE). It
        /// replaced §7's provisional two-actor column (K1 ≤ 2.2, both actors standing straight) on 2026-11-18.</summary>
        private static readonly Lim[] AimLegs = { L("K1", -Inf, 33.5f, -Inf, 34.9f), L("Kb", -Inf, 37.2f, -Inf, 38.0f), L("F2", -Inf, 1.8f, -Inf, 1.9f), L("F3w", 23.4f, 44.7f, 23.3f, 44.7f) };
        private static readonly Lim[] AimHead = { L("H1", -7.1f, 0.6f, -7.1f, 1.6f), L("H2", 15.7f, 33.3f, 15.1f, 33.7f), L("H3", 7.9f, 16.3f, 7.8f, 16.7f) };
        /// <summary>The long gun's aim arms: A1 as §8's three actors; A2 from real shooters (the owner's answer, ruled 2026-12-18,
        /// docs/qa/motion_calibration.md §13): Wan Din &amp; Rambely 2012's trigger elbow at the shot (ten military trainers with an
        /// M16, 118 ± 8.63°), its normal p2/p98 for limits and caps alike (the paper's Figure 2 is the whole aiming phase, clipped
        /// at its top: no extremes at the shot), for the paper's actor; each body's band moved by its own arm (<see cref="AimDelta"/>).</summary>
        private static readonly Lim[] AimArms = { L("A1", 54.8f, 86.2f, 50.2f, 90.5f), L("A2", 100.3f, 135.7f, 100.3f, 135.7f) };
        /// <summary>A two-handed weapon's blows from three actors (§8: CMU 79, 80, 124): the arms rise far higher than a punch's and
        /// the elbows open, the stance wider; the head as the unarmed strike's until a two-handed actor's head can be read.</summary>
        private static readonly Lim[] Strike2Legs = { L("K1", -Inf, 36.1f, -Inf, 39.3f), L("Kb", -Inf, 54.9f, -Inf, 57.6f), L("F2", -Inf, 15.1f, -Inf, 15.3f), L("F3w", 23.1f, 66.0f, 22.1f, 66.4f) };
        private static readonly Lim[] Strike2Arms = { L("A1", -Inf, 122.5f, -Inf, 129.4f), L("A2", 13.8f, 128.6f, 11.6f, 135.2f) };
        /// <summary>A slip or duck from a blow, from four actors (§8: ACCAD Male2, Male1, Female1, CMU 77).</summary>
        private static readonly Lim[] DodgeLegsHead =
        {
            L("K1", -Inf, 122.6f, -Inf, 124f), L("Kb", -Inf, 127.9f, -Inf, 129.2f), L("H1", -47.5f, 3.9f, -54f, 7.9f), L("H2", -Inf, 54.4f, -Inf, 55.4f),
            L("H3", -Inf, 18.2f, -Inf, 21f), L("F2", -Inf, 6.6f, -Inf, 10.5f), L("F3w", 13.2f, 110.8f, 7.1f, 139.8f),
        };
        private static readonly Lim[] CrouchLimits =
        {
            L("K1", 16.7f, 147f, 16.1f, 148f), L("Kb", -Inf, 148f, -Inf, 148f), L("H1", -44.7f, 33.8f, -53.3f, 35.4f), L("H2", -Inf, 92.1f, -Inf, 93.2f),
            L("H3", -Inf, 36.7f, -Inf, 45.6f), L("F2", -Inf, 17.1f, -Inf, 17.2f), L("F3w", 18.9f, 50.6f, 16.0f, 51.0f), L("A1", -Inf, 134f, -Inf, 135f),
            L("A2", -Inf, 140.7f, -Inf, 141.5f),
        };
        /// <summary>The way up out of cover, PROVISIONAL: from twelve people rising from a crouch (ruled 2026-12-23): the crouch's upper ends, no lower one
        /// for the straighter knee (it ends straight), and the feet as close and as wide as theirs came.</summary>
        private static readonly Lim[] CoverUpLimits =
        {
            L("K1", -Inf, 147f, -Inf, 148f), L("Kb", -Inf, 148f, -Inf, 148f), L("F3w", 2.1f, 64.7f, 2.1f, 64.7f), L("A2", -Inf, 140.7f, -Inf, 141.5f),
        };
        /// <summary>A throw's own limits (the owner, 2026-12-16: "throws get their own limits, measured from real throwing
        /// captures"), PROVISIONAL: docs/qa/motion_calibration.md §12, from the real throws that are the game's action, an overhand
        /// throw with a step, judged on each take's motion (CMU 124_01, 143_22, 113_24: three takes, three actors, one woman;
        /// the game's own throws, CMU 143_20 and 111_33, left out); the strike's measures, each limit the throwers' p2/p98, each cap
        /// their min/max. To be widened when more stepping throws turn up.</summary>
        private static readonly Lim[] ThrowLegsHead =
        {
            L("K1", -Inf, 60.4f, -Inf, 63.3f), L("Kb", -Inf, 105.1f, -Inf, 113.1f), L("H1", -10.5f, 9.1f, -13.0f, 9.5f), L("H2", -Inf, 111.9f, -Inf, 115.8f),
            L("H3", -Inf, 8.7f, -Inf, 9.2f), L("F2", -Inf, 7.1f, -Inf, 11.3f), L("F3w", 4.8f, 88.7f, 0.2f, 90.4f),
        };
        private static readonly Lim WG1 = L("WG1", -Inf, 1f, -Inf, 2f), WG2 = L("WG2", -Inf, 2f, -Inf, 3f);

        /// <summary>The limits for a fight's state set (the gate's state "combat:&lt;set&gt;:&lt;what&gt;"; Core's table names
        /// each state's set: <see cref="CombatMotion"/>). Where real fighters were measured (guard, strike, aim, crouch) their
        /// limits; where they were not, the nearest measured state's for the legs, head and feet, the arms by their hold on the
        /// weapon (WG1, WG2), and the owner's rule that nothing clips (C1) always.</summary>
        private static Lim[] CombatLimits(string set) => set switch
        {
            // the unarmed and one-handed guard (fists up: the guard's arms)
            "guard" => GuardLegsHead.Concat(GuardArms).Concat(new[] { F1, F4, C1, WG1 }).ToArray(),
            // a weapon's ready stance (low ready: the guard's legs and head, the arms on the weapon)
            "ready" => GuardLegsHead.Concat(new[] { F1, F4, C1, WG1, WG2 }).ToArray(),
            // blows (feet pivot and step: no F4, which real fighters were not measured on)
            "strike" => StrikeLegsHead.Concat(StrikeArms).Concat(new[] { F1, C1, WG1, WG2 }).ToArray(),
            // a two-handed weapon's blows (§8): their own legs and arms, the unarmed strike's head
            "strike2" => Strike2Legs.Concat(StrikeLegsHead.Where(l => l.M is "H1" or "H2" or "H3")).Concat(Strike2Arms).Concat(new[] { F1, C1, WG1, WG2 }).ToArray(),
            // a slip or a duck (§8): the dodgers' legs, head and feet (the arms are thrown about)
            "dodge" => DodgeLegsHead.Concat(new[] { F1, C1 }).ToArray(),
            // the long gun's aim and its shots (provisional)
            "aim" => AimLegs.Concat(AimHead).Concat(AimArms).Concat(new[] { F1, F4, C1, WG1, WG2 }).ToArray(),
            // the pistol's aim on the long gun's captured stance: its legs; no stock at the cheek, so the head as standing (§2.1)
            "aim_pistol" => AimLegs.Concat(new[] { AimHead[0], L("H2", -Inf, 30f, -Inf, 45f), L("H3", -Inf, 10f, -Inf, 15f), F1, F4, C1, WG1, WG2 }).ToArray(),
            "crouch" => CrouchLimits.Concat(new[] { F1, F4, C1, WG1, WG2 }).ToArray(),
            // (batch 3, 2026-12-26: the states the gate had never read, each in a set of its own: their cells are counted from there on and
            // never lie in an older set's number) down into cover and the crouch held with every weapon but the long gun ("crouch" is its)
            "cover" => CrouchLimits.Concat(new[] { F1, F4, C1, WG1, WG2 }).ToArray(),
            // the way up out of cover, every weapon
            "cover_up" => CoverUpLimits.Concat(new[] { F1, F4, C1, WG1, WG2 }).ToArray(),
            // the throw with every weapon in hand before it (the long gun's own first throw is "throw")
            "throw_more" => ThrowLegsHead.Concat(new[] { F1, C1 }).ToArray(),
            // the stance after a throw: the weapon's own (LimitsFor: a guard's arms once the crossfade is over)
            "after_throw" => GuardLegsHead.Concat(new[] { F1, F4, C1, WG1, WG2 }).ToArray(),
            // the aim let down: nothing clips, nothing sinks (no real people's limits for it yet)
            "lower" => new[] { F1, C1 },
            // a reload is a gesture with a weapon (§2.2)
            "reload" => new[] { C1, F1, F2, F4, L("H1", -25f, 15f, -30f, 20f), L("H2", -Inf, 30f, -Inf, 45f), L("S1", -Inf, 10f, -Inf, 10f), WG1 },
            // hands up raises the shoulders as a stretch does (§2.2's stretch)
            "yield" => new[] { C1, F1, F2, F4, L("H1", -25f, 15f, -30f, 20f), L("H2", -Inf, 30f, -Inf, 45f), L("S1", -Inf, 20f, -Inf, 20f) },
            // struck: the strike's legs, head and feet (violent motion; the arms are thrown about)
            "hit" => StrikeLegsHead.Concat(new[] { F1, C1 }).ToArray(),
            // a throw: its own legs, head and feet from real stepping throws (the owner, 2026-12-16; provisional; the arms are thrown about)
            "throw" => ThrowLegsHead.Concat(new[] { F1, C1 }).ToArray(),
            // up from the ground: nothing clips (no real people's limits for rising measured yet: reviewed by eye)
            "rise" => new[] { C1 },
            // the weapon carried over a walk: walking's own limits but the arms' swing (the arms hold the weapon)
            "carry" => WalkLimits.Where(l => l.M != "W3" && l.M != "A6").Concat(new[] { WG1, WG2 }).ToArray(),
            _ => StandLimits,
        };

        /// <summary>Facing the fight's target (FY1 the pelvis, FY2 the chest, degrees, + clockwise from above; 2026-11-18, a new
        /// measure): the §8 actors' own (docs/qa/motion_calibration.md §11, tools/qa/calibration/facing.py), the long gun's aim from
        /// three, its ready from two (no pistol's or club's ready facing is captured), the blows from ten takes. The long gun's aim and
        /// ready re-derived 2026-12-21 (the owner, Q6: "Re-derive the limit"; main's ruling (h): the ready follows) along the line the
        /// game aims along, from the main shoulder's pocket (Fighter.Pocket) to the supporting hand, from the same captures by the
        /// same method (§11); until then along the hands' line (aim FY1 45.3 … 60.4 (44.9 … 68.7), FY2 56.3 … 76.5 (56.1 … 84.6);
        /// ready FY1 22.3 … 42.4 (22.3 … 42.5), FY2 15.4 … 44.3 (14.9 … 44.3)). The line's far end put where the game's gun line ends,
        /// on the supporting PALM (Hand.Centre), not the wrist joint (2026-12-22, §11, tools/qa/calibration/long_gun_facing.py; on the wrist: aim FY1
        /// 38.3 … 57.4 (38.1 … 57.6), FY2 53.4 … 66.0 (53.4 … 69.3); ready FY1 14.7 … 39.2 (14.7 … 39.3), FY2 7.8 … 41.1 (7.3 … 41.1)).</summary>
        private static readonly Lim[] AimFacing = { L("FY1", 35.9f, 52.2f, 35.7f, 52.4f), L("FY2", 48.3f, 63.7f, 48.1f, 66.7f) };
        private static readonly Lim[] ReadyLongFacing = { L("FY1", 12.4f, 34.0f, 12.4f, 34.1f), L("FY2", 5.5f, 35.9f, 5.0f, 35.9f) };
        private static readonly Lim[] StrikeFacing = { L("FY1", -69.5f, 47.6f, -87.2f, 109.5f), L("FY2", -64.4f, 50.4f, -80.3f, 99.0f) };

        internal static Lim[] LimitsFor(string state)
        {
            if (state.StartsWith("combat:"))
            {
                var set = state.Split(':')[1];
                var lims = CombatLimits(set);
                if (set == "aim") return lims.Concat(AimFacing).ToArray();
                if (set == "strike") return lims.Concat(StrikeFacing).ToArray();
                if (state == "combat:ready:rifle") return lims.Concat(ReadyLongFacing).ToArray();
                if (MotionProbe.ThrownGuard(state)) return CombatLimits("guard").Concat(GuardHeld).ToArray();
                return lims;
            }
            if (state.StartsWith("gesture:")) return GestureLimits(state.Substring(8));
            if (state == "pace:walk") return PaceWalkLimits;
            if (state == "pace:jog") return PaceJogLimits;
            if (state == "turn") return TurnLimits;
            if (state.EndsWith(":jog")) return JogLimits;
            if (state.StartsWith("walk:") || state.StartsWith("bend:")) return WalkLimits;
            if (state == "talk") return TalkLimits;
            return StandLimits;
        }

        // ---------------------------------------------------------------- the gate

        /// <summary>The feet, close (a review tool, run by name): four people as the game makes them, standing, then two talking
        /// as the game sets them, each pair of feet from four sides at shin height and from the game camera's pitch, 1200 px;
        /// and the lowest skin of each foot against the ground, logged.</summary>
        [UnityTest, Timeout(900000), Category("Heavy")]
        public IEnumerator FeetCloseUp()
        {
#if UNITY_EDITOR
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var assets = AssetDatabase.LoadAssetAtPath<WorldAssets>("Assets/SecondFace/World/WorldAssets.asset");
            if (cat == null || assets == null) { Assert.Ignore("not built"); yield break; }
            yield return BootTests.Clear();
            var root = new GameObject("feet");
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.SetParent(root.transform); ground.transform.localScale = new Vector3(40f, 1f, 40f); ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.GetComponent<Renderer>().sharedMaterial.color = new Color(0.62f, 0.6f, 0.56f);
            var sun = new GameObject("sun").AddComponent<Light>(); sun.transform.SetParent(root.transform);
            sun.type = LightType.Directional; sun.intensity = 1.5f; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(50f, 150f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.6f, 0.6f, 0.62f);
            var ids = new[] { "Female_Adult_01", "Male_Adult_01", "Business_Female_02", "Construction_Male_03" };
            var made = new List<(string Id, GameObject Go)>();
            for (var i = 0; i < ids.Length; i++)
            {
                var go = Object.Instantiate(cat.Get(ids[i]), new Vector3(i * 3f, 0f, 0f), Quaternion.identity, root.transform);
                var p = RbPeople.Of(ids[i]);
                RbDress.Apply(go, RbPeople.DyesFor(p, "feet_" + ids[i], p?.Roles?.FirstOrDefault() ?? "settler", null));
                var a = go.GetComponentInChildren<Animator>();
                var amb = PeopleService.Animate(a, assets.Locomotion, ids[i], p?.Male ?? true); amb.MinGap = amb.MaxGap = 1e6f;
                a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                made.Add((ids[i], go));
            }
            yield return Wait(3f);
            var cam = new GameObject("cam") { tag = "MainCamera" }.AddComponent<Camera>(); cam.transform.SetParent(root.transform);
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.7f, 0.75f, 0.8f); cam.nearClipPlane = 0.05f;
            IEnumerator Shots(string tag)
            {
                foreach (var (id, go) in made)
                {
                    var a = go.GetComponentInChildren<Animator>();
                    var lf = a.GetBoneTransform(HumanBodyBones.LeftFoot).position; var rf = a.GetBoneTransform(HumanBodyBones.RightFoot).position;
                    var mid = (lf + rf) * 0.5f; mid.y = 0.08f;
                    // the lowest skin under each foot, against the ground (y 0)
                    var smr = go.GetComponentsInChildren<SkinnedMeshRenderer>().OrderByDescending(r => r.sharedMesh.vertexCount).First();
                    var mesh = new Mesh(); smr.BakeMesh(mesh, true);
                    var l2w = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                    float lowL = 9f, lowR = 9f;
                    foreach (var v0 in mesh.vertices)
                    {
                        var v = l2w.MultiplyPoint3x4(v0);
                        if ((v - lf).sqrMagnitude < 0.2f * 0.2f) lowL = Mathf.Min(lowL, v.y);
                        if ((v - rf).sqrMagnitude < 0.2f * 0.2f) lowR = Mathf.Min(lowR, v.y);
                    }
                    Object.Destroy(mesh);
                    Debug.Log($"FeetCloseUp {tag} {id}: lowest skin by the left foot {lowL * 100f:0.0} cm, right {lowR * 100f:0.0} cm; ankles {lf.y * 100f:0.0} / {rf.y * 100f:0.0} cm up");
                    cam.fieldOfView = 35f;
                    for (var k = 0; k < 4; k++)
                    {
                        var dir = Quaternion.Euler(0f, 90f * k + go.transform.eulerAngles.y, 0f) * Vector3.forward;
                        cam.transform.SetPositionAndRotation(mid + dir * 1.3f + Vector3.up * 0.15f, Quaternion.LookRotation(-dir + Vector3.down * 0.1f, Vector3.up));
                        yield return ScreenshotTests.Capture($"feet_{tag}_{id}_{k}", 900, 600);
                    }
                    // as the game camera sees them (pitch 48°, closest zoom), the whole person
                    cam.fieldOfView = 28f;
                    var rot = Quaternion.Euler(48f, go.transform.eulerAngles.y + 180f, 0f);
                    cam.transform.SetPositionAndRotation(go.transform.position + Vector3.up * 1.0f - rot * Vector3.forward * 4.5f, rot);
                    yield return ScreenshotTests.Capture($"feet_{tag}_{id}_game", 900, 900);
                }
            }
            yield return Shots("stand");
            // two talking, as the game sets them: the first two face each other at 1.3 m and turn as the game turns them
            made[1].Go.transform.SetPositionAndRotation(made[0].Go.transform.position + Vector3.forward * 1.3f, Quaternion.Euler(0f, 180f, 0f));
            yield return Wait(0.5f);
            var runner = root.AddComponent<Runner>();
            runner.StartCoroutine(Walkabout.Face(made[0].Go.transform, made[1].Go.transform.position));
            yield return Wait(3f);
            yield return Shots("talk");
            Object.Destroy(root);
#else
            Assert.Ignore("editor only");
            yield break;
#endif
        }

        /// <summary>G1 and G2 (docs/PEOPLE_MOTION.md §2.6): every Rocketbox person's layers stand off the body as real clothes do
        /// (radial ease from apparel norms: a jacket ~1-1.6 cm), and each layer worn over another stands further out than it.</summary>
        [Test]
        public void LayersStandOffAsClothDoes()
        {
#if UNITY_EDITOR
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            if (cat == null || cat.People.Length == 0) { Assert.Ignore("no Rocketbox catalogue built"); return; }
            var limit = new Dictionary<string, float>
            {
                ["cargo"] = 0.7f, ["boots"] = 1.3f, ["gaiter"] = 0.9f, ["bomber"] = 1.0f, ["vest"] = 1.4f, ["straps"] = 1.8f,
                ["cape"] = 2.0f, ["belt"] = 1.8f, ["wraps"] = 0.4f, ["shins"] = 1.6f,
            };
            var over = new[] { ("straps", "vest"), ("vest", "bomber"), ("cape", "bomber"), ("belt", "cargo"), ("belt", "vest"), ("shins", "cargo"), ("shins", "boots"), ("boots", "cargo") };
            var wrong = new List<string>();
            var n = 0;
            foreach (var e in cat.People)
            {
                var set = e?.Prefab != null ? e.Prefab.GetComponentInChildren<RbLayerSet>(true) : null;
                if (set == null || set.Data == null) { wrong.Add($"{e?.Id}: no layers built"); continue; }
                var layers = set.Layers;
                n++;
                foreach (var (id, layer) in layers)
                    if (limit.TryGetValue(id, out var cm) && layer.Thickness * 100f > cm + 1e-3f) wrong.Add($"{e.Id} {id}: {layer.Thickness * 100f:0.0} cm off the body (G1 ≤ {cm})");
                foreach (var (outer, inner) in over)
                    if (layers.TryGetValue(outer, out var o) && layers.TryGetValue(inner, out var i) && o.Thickness <= i.Thickness && !(outer == "boots" && inner == "cargo"))
                        wrong.Add($"{e.Id}: {outer} ({o.Thickness * 100f:0.0} cm) not over {inner} ({i.Thickness * 100f:0.0} cm) (G2)");
            }
            Assert.That(n, Is.GreaterThan(0), "no layer sets");
            Assert.That(wrong, Is.Empty, string.Join("; ", wrong.Take(40)));
#else
            Assert.Ignore("editor only");
#endif
        }

        /// <summary>Every captured clip imported as its sidecar says (docs/PEOPLE_MOTION.md W1): a walk, an idle or a jog that
        /// does not loop plays one cycle and then holds its last frame, and the body is dragged along on it.</summary>
        [Test]
        public void TheCapturedClipsLoopAsTheirSidecarsSay()
        {
#if UNITY_EDITOR
            var wrong = new List<string>();
            var n = 0;
            foreach (var json in Directory.GetFiles(Path.Combine(Application.dataPath, "SecondFace", "Motion"), "*.json"))
            {
                var side = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(json));
                var loop = side.Value<bool?>("loop") ?? false;
                var path = "Assets/SecondFace/Motion/" + Path.GetFileNameWithoutExtension(json) + ".fbx";
                foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")))
                {
                    n++;
                    if (clip.isLooping != loop) wrong.Add($"{Path.GetFileName(path)}: loops {clip.isLooping}, its sidecar says {loop}");
                    // and is the whole take its sidecar describes (not a stale cut of an older export)
                    var frames = side.Value<int?>("frames"); var fps = side.Value<float?>("fps") ?? 30f;
                    if (frames is { } f && f > 1 && Mathf.Abs(clip.length - (f - 1) / fps) > 1.5f / fps && Mathf.Abs(clip.length - f / fps) > 1.5f / fps)
                        wrong.Add($"{Path.GetFileName(path)}: {clip.length:0.00} s long, its sidecar says {f} frames ({f / fps:0.00} s)");
                    // and plays in its capture's own time: sampled at the sidecar's rate, from a source whose frame rate is
                    // recorded (a source read at twice its rate played `idle` and `stretch` at double speed, T6, 2026-11-17)
                    if (Mathf.Abs(clip.frameRate - fps) > 0.5f) wrong.Add($"{Path.GetFileName(path)}: sampled at {clip.frameRate} fps, its sidecar says {fps}");
                    if ((side.Value<float?>("src_fps") ?? 0f) <= 0f) wrong.Add($"{Path.GetFileName(path)}: its source's frame rate is not recorded (src_fps)");
                }
                // the pace's table of the moving clips (Pace.Clips) as the sidecars have them
                var name = Path.GetFileNameWithoutExtension(json);
                foreach (var c in Pace.Clips.Where(c => c.Name == name))
                    if (Mathf.Abs(c.Speed - (side.Value<float?>("speed") ?? 0f)) > 0.002f || Mathf.Abs(c.Hip - (side.Value<float?>("hip") ?? 0f)) > 0.002f)
                        wrong.Add($"Pace.Clips {name}: {c.Speed} m/s, hip {c.Hip} m; its sidecar says {side.Value<float?>("speed")} m/s, hip {side.Value<float?>("hip")} m");
            }
            Assert.That(n, Is.GreaterThan(0), "no captured clips found");
            Assert.That(wrong, Is.Empty, string.Join("; ", wrong));
#else
            Assert.Ignore("editor only");
#endif
        }

        /// <summary>The aim's A2 band moved to each body of the whole cast (calibration §13), from its bones alone (no motion, no
        /// cell): every arm reaches the paper's grip; the shifts by sex written to test-results/aim_shift.json.</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator TheAimBandMovesWithEachBody()
        {
#if UNITY_EDITOR
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            if (cat == null || cat.People.Length == 0) { Assert.Ignore("no Rocketbox catalogue"); yield break; }
            yield return BootTests.Clear();
            var rows = new List<Dictionary<string, object>>();
            var unreached = new List<string>();
            foreach (var id in cat.People.Where(e => e != null && e.Prefab != null).Select(e => e.Id).OrderBy(x => x, System.StringComparer.Ordinal))
            {
                var go = Object.Instantiate(cat.Get(id), new Vector3(0f, 0f, 0f), Quaternion.identity);
                yield return null;
                var a = go.GetComponentInChildren<Animator>();
                var (up, eg) = a != null ? AimSegments(a) : (0f, 0f);
                var d = AimDelta(up, eg);
                var male = RbPeople.Of(id)?.Male ?? id.Contains("Male");
                if (float.IsNaN(d)) unreached.Add($"{id} (upper arm {up:0.0} cm, elbow to grip {eg:0.0})");
                rows.Add(new Dictionary<string, object> { ["id"] = id, ["male"] = male, ["upper_cm"] = up, ["elbow_grip_cm"] = eg, ["flex"] = AimFlexAt(up, eg, AimPaperD), ["shift"] = d });
                Object.Destroy(go);
            }
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results", "aim_shift.json"));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonConvert.SerializeObject(new Dictionary<string, object> { ["paper_d_cm"] = AimPaperD, ["people"] = rows }, Formatting.Indented));
            foreach (var male in new[] { true, false })
            {
                var s = rows.Where(r => (bool)r["male"] == male).Select(r => (float)r["shift"]).Where(x => !float.IsNaN(x)).OrderBy(x => x).ToList();
                if (s.Count > 0) Debug.Log($"HumanMotionGate aim shift: {(male ? "men" : "women")} n {s.Count} median {s[s.Count / 2]:+0.0;-0.0} range {s[0]:+0.0;-0.0} … {s[^1]:+0.0;-0.0}");
            }
            Assert.That(rows.Count, Is.GreaterThan(0), "no people");
            Assert.That(unreached, Is.Empty, "arms that cannot reach the paper's grip: " + string.Join("; ", unreached));
#else
            Assert.Ignore("editor only");
            yield break;
#endif
        }

        [UnityTest, Timeout(3600000)]
        public IEnumerator PeopleStandAndMoveLikePeople() => Fixed(Gate(Quick, "motion_gate", captures: true));

        /// <summary>The gate over the people named in GATE_PEOPLE (a comma list), for a look at a few of the whole cast's
        /// failures without its 35 minutes: written as test-results/motion_gate_pick.*, never a verdict (only the quick set's
        /// and the whole cast's are, docs/PEOPLE_MOTION.md §1.9).</summary>
        [UnityTest, Timeout(3600000)]
        public IEnumerator PickedPeopleStandAndMove()
        {
            var ids = (System.Environment.GetEnvironmentVariable("GATE_PEOPLE") ?? "").Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToArray();
            if (ids.Length == 0) { Assert.Ignore("no GATE_PEOPLE"); yield break; }
            // (GATE_SHOTS=1: with the captures, every one picked, for a look at them as the gate measured them)
            yield return Fixed(Gate(ids, "motion_gate_pick", captures: System.Environment.GetEnvironmentVariable("GATE_SHOTS") == "1"));
        }

        /// <summary>The gate's frames each a fixed 1/60 s of game time (a phone's frame), whatever the machine running it
        /// takes to draw them: the same code measures the same, run after run (the test machine's frames ran 4-131 ms and
        /// the same code's verdicts differed by 3-6 failures a measure, so "no measure worse" compared noise,
        /// docs/PEOPLE_MOTION.md §1.9, 2026-11-06).</summary>
        // The hand-over (GateClock; docs/PEOPLE_MOTION.md §1.9, 2026-12-20): the frames from Fixed()'s hand-over to Gate()'s first
        // measured frame (BootTests.Clear 1, Wait(1 s) 60, Wait(1.2 s) 72).
        private const int GateFirstMeasured = 133;
        // With the gate's clock (GateClock: captureDeltaTime 1/60 from play mode's first frame, set in a gate launch only) the physics
        // phase is a function of the frame; the hand-over waits to frame F0 (1 s of captured time, past every load seen, with margin
        // for slower machines) and then to phase class 0, so the hand-over frame and its phase are the same in every run. A hand-over
        // later than F0, or without the gate's clock, is outside the deterministic regime (GateClock.Deterministic): the gate measures
        // and judges as ever, so its result is the people's measures and never the launch's order, but it writes no verdict.
        private const int F0 = 60;
        private static bool PhaseClass0At(int frames) => GateClock.Class0(Time.timeAsDouble - Time.fixedTimeAsDouble, frames, Time.fixedDeltaTime, Time.captureDeltaTime);
        // (set by Fixed() at the hand-over and cleared after the gate: true only in the deterministic regime, the only runs whose
        // results stand as a verdict)
        private static bool _deterministic;

        private static IEnumerator Fixed(IEnumerator inner)
        {
            var keep = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            // (two fixed frames before anything is made: the step takes effect from the next frame, and people made in the
            // frame still timed by the editor's clock started from another pose, the first 18 s of two runs of the same code
            // apart, 2026-11-07)
            yield return null; yield return null;
            // the hand-over (GateClock): to frame F0, then at most 6 frames more, until the physics phase is in class 0 at the gate's
            // first measured frame (its last fixed step within one step less one frame of it: phase < fixedDeltaTime - captureDeltaTime)
            var arrived = Time.frameCount;
            for (var w = 0; w < F0 + 6 && GateClock.Waits(Time.frameCount, F0, PhaseClass0At(GateFirstMeasured)); w++) yield return null;
            var class0 = PhaseClass0At(GateFirstMeasured);
            _deterministic = GateClock.Deterministic(GateClock.FromFirstFrame, arrived, F0, class0);
            var at = $"arrived at frame {arrived}, hand-over at frame {Time.frameCount}, phase {(Time.timeAsDouble - Time.fixedTimeAsDouble) * 1000.0:R} ms, class 0 at +{GateFirstMeasured}: {class0}";
            if (_deterministic) Debug.Log($"HumanMotionGate hand-over: {at}; the deterministic regime");
            // (not first in a gate launch, as in CI's run or a run of the whole suite: a warning, never an error, so the run fails
            // only on the people's measures; its numbers are a working check and no verdict is written from it)
            else Debug.LogWarning($"HumanMotionGate hand-over: {at}; F0 {F0}; the gate's clock {(GateClock.FromFirstFrame ? "set" : "not set")} from play mode's first frame: {GateClock.Outside} (not first in a gate launch): measured and judged as ever, no verdict written");
            try { while (inner.MoveNext()) yield return inner.Current; }
            finally { Time.captureDeltaTime = keep; _deterministic = false; }
        }

        // (4 h: with the skin's points filled in, the whole cast ran past 2 h and the test was stopped in its last batch,
        // 2026-11-08; 4 h 50 min: with the fight's new states a slow machine was stopped at 4 h with nine people to go, 2026-12-26)
        [UnityTest, Timeout(17400000), Category("Heavy")]
        public IEnumerator EveryPersonStandsAndMovesLikePeople() => Fixed(EveryPerson());

        // The same cast a part at a time, each on a machine of its own (docs/PEOPLE_MOTION.md §1.9): a part measures its ten people as
        // the whole run does and leaves their result under the tree's hash; the whole run, given every part's, writes the one verdict
        [UnityTest, Timeout(7200000), Category("Heavy")] public IEnumerator EveryPersonPart1() => Fixed(EveryPerson(0));
        [UnityTest, Timeout(7200000), Category("Heavy")] public IEnumerator EveryPersonPart2() => Fixed(EveryPerson(1));
        [UnityTest, Timeout(7200000), Category("Heavy")] public IEnumerator EveryPersonPart3() => Fixed(EveryPerson(2));
        [UnityTest, Timeout(7200000), Category("Heavy")] public IEnumerator EveryPersonPart4() => Fixed(EveryPerson(3));
        [UnityTest, Timeout(7200000), Category("Heavy")] public IEnumerator EveryPersonPart5() => Fixed(EveryPerson(4));
        [UnityTest, Timeout(7200000), Category("Heavy")] public IEnumerator EveryPersonPart6() => Fixed(EveryPerson(5));
        [UnityTest, Timeout(7200000), Category("Heavy")] public IEnumerator EveryPersonPart7() => Fixed(EveryPerson(6));
        [UnityTest, Timeout(7200000), Category("Heavy")] public IEnumerator EveryPersonPart8() => Fixed(EveryPerson(7));

        /// <summary>The whole cast in chunks of ten; or one of them alone (<paramref name="only"/>), which leaves its result and no verdict.</summary>
        private IEnumerator EveryPerson(int only = -1)
        {
#if UNITY_EDITOR
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var ids = cat != null ? cat.People.Where(e => e != null && e.Prefab != null).Select(e => e.Id).OrderBy(s => s).ToArray() : new string[0];
#else
            var ids = new string[0];
#endif
            // resumable by chunk (the container restarts every 2-3 hours, and a 90-minute run had to finish in one go,
            // 2026-11-18): each chunk of ten writes its result stamped with the gate inputs' hash of the tree it measured; a
            // run skips every chunk already measured under the tree's hash and measures the rest; the verdict is written only
            // when every chunk is there under that one hash (Chunks.Assemble)
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results"));
            Directory.CreateDirectory(dir);
            var batches = Enumerable.Range(0, (ids.Length + 9) / 10).Select(k => ids.Skip(k * 10).Take(10).ToArray()).ToArray();
            // (a run outside the deterministic regime is a working check: its chunks carry a stamp no verdict run's can equal
            // (GateClock.Stamp), so Chunks.Assemble never takes them into a verdict, and they live in files of their own, so they never
            // overwrite a verdict run's chunks; the stamp and the files of a run in the regime are as they always were)
            var deterministic = _deterministic;
            string Hash() => GateClock.Stamp(InputsHash("people") + "|" + InputsHash("measures"), deterministic);
            string ChunkPath(int k) => Path.Combine(dir, deterministic ? $"motion_gate_full_{k}.chunk.json" : $"motion_gate_full_{k}.outside.chunk.json");
            var hash = Hash();
            var plan = Chunks.Assemble(batches, Enumerable.Range(0, batches.Length).Select(k => Chunks.Load(ChunkPath(k))).ToArray(), hash);
            Debug.Log($"HumanMotionGate whole cast: {batches.Length} chunks, {batches.Length - plan.ToRun.Count} already measured under this tree's hash, {plan.ToRun.Count} to run");
            foreach (var k in plan.ToRun)
            {
                if (only >= 0 && k != only) continue;
                var failed = new List<string>();
                var measured = new int[1];
                BuildCm.Clear(); BuildTop.Clear();
                yield return Gate(batches[k], deterministic ? $"motion_gate_full_{k}" : $"motion_gate_full_{k}_outside", captures: false, failures: failed, assert: false, measured: measured);
                // (stamped with the hash at its end: a tree changed under a chunk is not this chunk's tree)
                var after = Hash();
                Chunks.Save(ChunkPath(k), new Chunks.Result
                {
                    Hash = after == hash ? hash : after, Ids = batches[k], Measured = measured[0], Failures = failed, OldFailures = OldC1Fails.ToList(),
                    Build = BuildCm.Where(kv => kv.Value > 0f).ToDictionary(kv => kv.Key, kv => kv.Value),
                    Top = BuildTop.ToDictionary(kv => kv.Key, kv => kv.Value),
                });
            }
            if (only >= 0)
            {
                var part = Chunks.Load(ChunkPath(only));
                Assert.That(part != null && part.Hash == hash && part.Measured > 0, Is.True, $"part {only + 1} of the whole cast was not measured to its end under the tree's hash");
                Debug.Log($"HumanMotionGate whole cast: part {only + 1}: {part.Ids.Length} people, {part.Measured} measures, {part.Failures.Count} past their limits; no verdict (the whole run writes it)");
                yield break;
            }
            // one verdict for the whole cast, only when every chunk is there under the tree's hash (the lock counts the gate
            // green only on it: docs/PEOPLE_MOTION.md §1.9; a run stopped in its last batch once wrote 70 of 79 as the cast's)
            hash = Hash();
            var whole = Chunks.Assemble(batches, Enumerable.Range(0, batches.Length).Select(k => Chunks.Load(ChunkPath(k))).ToArray(), hash);
            Assert.That(whole.Complete, Is.True, $"the whole cast is not complete under one hash: chunks {string.Join(", ", whole.ToRun)} to run again");
            BuildCm.Clear(); BuildTop.Clear();
            foreach (var r in whole.Results) { foreach (var kv in r.Build) BuildCm[kv.Key] = kv.Value; foreach (var kv in r.Top) BuildTop[kv.Key] = kv.Value; }
            if (deterministic) Verdict("motion_gate_full", whole.Measured, whole.Failures, whole.People, ids.Length, whole.OldFailures);
            else Debug.LogWarning("HumanMotionGate whole cast: no verdict written (a working check: see its hand-over line)");
            Assert.That(whole.Failures, Is.Empty, $"{whole.Failures.Count} measures past their limits:\n" + string.Join("\n", whole.Failures.Take(80)));
        }

        /// <summary>The whole cast's chunks: each chunk's result with the gate inputs' hash it was measured under, and the
        /// assembly of a verdict from them (pure: <see cref="ChunksAssembleOnlyUnderOneHash"/>).</summary>
        public static class Chunks
        {
            public sealed class Result
            {
                public string Hash;
                public string[] Ids = new string[0];
                public int Measured;
                public List<string> Failures = new();
                /// <summary>C1's reading before Q7 and Q8: the cells it fails (never judged; the verdict's oldReadings).</summary>
                public List<string> OldFailures = new();
                public Dictionary<string, float> Build = new();
                public Dictionary<string, string> Top = new();
            }

            public sealed class Plan
            {
                public bool Complete;
                public List<int> ToRun = new();
                public List<Result> Results = new();
                public List<string> Failures = new();
                public List<string> OldFailures = new();
                public int Measured, People;
            }

            public static Result Load(string path)
            {
                try { return File.Exists(path) ? JsonConvert.DeserializeObject<Result>(File.ReadAllText(path)) : null; }
                catch (System.Exception) { return null; }
            }

            public static void Save(string path, Result r) => File.WriteAllText(path, JsonConvert.SerializeObject(r, Formatting.Indented));

            /// <summary>Which chunks stand (measured under <paramref name="hash"/>, of the same people) and which are to run
            /// (missing, of another tree, of other people, or with nothing measured: a chunk cut off by the test's time limit leaves
            /// such a one, and it was once counted as nine people without a fault, 2026-12-26); complete only when none is to run.</summary>
            public static Plan Assemble(string[][] batches, Result[] found, string hash)
            {
                var plan = new Plan();
                for (var k = 0; k < batches.Length; k++)
                {
                    var r = k < found.Length ? found[k] : null;
                    if (r == null || r.Hash != hash || r.Measured <= 0 || r.Ids == null || !r.Ids.SequenceEqual(batches[k])) { plan.ToRun.Add(k); continue; }
                    plan.Results.Add(r);
                    plan.Failures.AddRange(r.Failures ?? new List<string>());
                    plan.OldFailures.AddRange(r.OldFailures ?? new List<string>());
                    plan.Measured += r.Measured;
                    plan.People += r.Ids.Length;
                }
                plan.Complete = plan.ToRun.Count == 0;
                return plan;
            }
        }

        [Test]
        public void ChunksAssembleOnlyUnderOneHash()
        {
            var batches = new[] { new[] { "a", "b" }, new[] { "c" } };
            Chunks.Result R(string hash, string[] ids, params string[] fails) => new() { Hash = hash, Ids = ids, Measured = 10 * ids.Length, Failures = fails.ToList() };
            // every chunk under the tree's hash: the verdict, every chunk's failures
            var all = Chunks.Assemble(batches, new[] { R("h", batches[0], "a x A1: p98"), R("h", batches[1], "c y W3: p98") }, "h");
            Assert.That(all.Complete, Is.True);
            Assert.That(all.Failures, Is.EqualTo(new[] { "a x A1: p98", "c y W3: p98" }));
            Assert.That(all.Measured, Is.EqualTo(30)); Assert.That(all.People, Is.EqualTo(3));
            // a chunk missing: no verdict, that chunk to run
            var missing = Chunks.Assemble(batches, new[] { R("h", batches[0]), null }, "h");
            Assert.That(missing.Complete, Is.False); Assert.That(missing.ToRun, Is.EqualTo(new[] { 1 }));
            // a chunk of another tree: run again (mixed hashes never make a verdict)
            var mixed = Chunks.Assemble(batches, new[] { R("old", batches[0]), R("h", batches[1]) }, "h");
            Assert.That(mixed.Complete, Is.False); Assert.That(mixed.ToRun, Is.EqualTo(new[] { 0 }));
            // a chunk of other people (the catalogue changed): run again
            var other = Chunks.Assemble(batches, new[] { R("h", new[] { "a", "z" }), R("h", batches[1]) }, "h");
            Assert.That(other.ToRun, Is.EqualTo(new[] { 0 }));
            // a chunk cut off before it measured anything: run again, never a verdict
            var cut = Chunks.Assemble(batches, new[] { R("h", batches[0]), new Chunks.Result { Hash = "h", Ids = batches[1] } }, "h");
            Assert.That(cut.Complete, Is.False); Assert.That(cut.ToRun, Is.EqualTo(new[] { 1 }));
            // fewer files than chunks
            Assert.That(Chunks.Assemble(batches, new[] { R("h", batches[0]) }, "h").ToRun, Is.EqualTo(new[] { 1 }));
        }

        private sealed class Subject
        {
            public string Id;
            public GameObject Go;
            public Animator A;
            public Ambient Ambient;
            public Gaze Gaze;
            public MotionProbe Probe;
            public Transform Mark;      // a partner's head where the looking states put it
            public GameObject Partner;  // the one they talk with
            public Vector3 Home;
        }

        private sealed class Runner : MonoBehaviour { }

        /// <summary>Waits this long, in frames when the gate's frames are fixed (docs/PEOPLE_MOTION.md §1.9): a wait by
        /// Time.time compared floats whose size depends on how long the editor took to start, so the same wait ended a frame
        /// sooner or later from run to run, every state after it began on another frame and the same code's verdicts differed
        /// (1073 and 1085, 174 lines, 2026-11-07).</summary>
        private static IEnumerator Wait(float seconds)
        {
            if (Time.captureDeltaTime > 0f) { for (int n = Frames(seconds), i = 0; i < n; i++) yield return null; yield break; }
            var t = Time.time; while (Time.time - t < seconds) yield return null;
        }

        private static int Frames(float seconds) => Time.captureDeltaTime > 0f ? Mathf.Max(1, Mathf.RoundToInt(seconds / Time.captureDeltaTime)) : int.MaxValue;

        // ---------------------------------------------------------------- TEMP lower pick 5 and way pick 7 (docs/qa/picks/lower5.txt, way7.txt; never to land)
        // (lower pick 4's trial with E where K stood: K and a held arm's elbow going on from the plane it had, ArmClearance.PickHeld; EM where KM stood)
        // a ten a part, in the verdict's own tens and order. Ar and Er: the long gun's part of the fight alone, as it is and lowered in both hands, its elbow with it, every frame of the raise, the aim and the
        // lowering written down; E and EM: the whole gate with the gun lowered so, without and with the arm's way taken from where the arm was
        private static bool RifleAlone; private static List<AnimatedUnitView> _rifleViews;
        [DefaultExecutionOrder(10002)] private sealed class EveryFrame : MonoBehaviour { public System.Action Do; private void LateUpdate() => Do?.Invoke(); }
        private static void LowerArm(string arm) { Fighter.PickLower = Fighter.PickElbow = arm[0] is 'K' or 'E'; ArmClearance.PickHeld = arm[0] == 'E'; ArmClearance.PickWay = arm is "KM" or "EM" ? 3 : 0; }
        private sealed class ArmsNow { public Transform[] L, R; public Vector3 WasL, WasR; public int Frame = -9; public float Lowered = -9f; }
        private static IEnumerator LowerGate(HumanMotionGateTests on, int part)
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var ids = cat.People.Where(e => e != null && e.Prefab != null).Select(e => e.Id).OrderBy(s => s).Skip((part - 1) * 10).Take(10).ToArray();
            var inv = System.Globalization.CultureInfo.InvariantCulture; string F(float x) => x.ToString("0.000", inv);
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results")); Directory.CreateDirectory(dir);
            var all = 0; var lines = new List<string> { "arm,person,t,state,at,step_l,step_r,elbow_l,elbow_r,off_cm,gun_pitch,standoff_cm" };
            foreach (var arm in new[] { "Er", "EM" })   // (lower pick 6: E with the memory on the long gun alone)
            {
                var measured = new int[1]; var failed = new List<string>(); LowerArm(arm); RifleAlone = arm.EndsWith("r");
                var every = new GameObject("TEMP every frame").AddComponent<EveryFrame>(); Object.DontDestroyOnLoad(every.gameObject);
                var bones = new Dictionary<AnimatedUnitView, ArmsNow>();
                every.Do = () =>
                {
                    if (_rifleViews == null) return;
                    foreach (var v in _rifleViews)
                    {
                        if (v == null || v.Body == null || v.Fighter == null || v.Fighter.Weapon == null) continue;
                        var f = v.Fighter; var now = f.Current;
                        if (!bones.TryGetValue(v, out var b))
                        {
                            var a = v.Body.GetComponentInChildren<Animator>();
                            bones[v] = b = new ArmsNow { L = new[] { HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand }.Select(a.GetBoneTransform).ToArray(),
                                R = new[] { HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand }.Select(a.GetBoneTransform).ToArray() };
                        }
                        Vector3 l = (b.L[1].position - b.L[0].position).normalized, r = (b.R[1].position - b.R[0].position).normalized;
                        var on1 = b.Frame == Time.frameCount - 1; var stepL = on1 ? Vector3.Angle(b.WasL, l) : 0f; var stepR = on1 ? Vector3.Angle(b.WasR, r) : 0f;
                        b.WasL = l; b.WasR = r; b.Frame = Time.frameCount; if (now == "rifle_lower") b.Lowered = Time.time;
                        if (!(now is "rifle_raise" or "rifle_aim" or "rifle_lower" || now == "rifle_idle" && Time.time - b.Lowered < 1f)) continue;
                        lines.Add(string.Join(",", arm, v.Body.name, F(Time.time), now, F(f.Progress(now)), F(stepL), F(stepR), F(Vector3.Angle(b.L[0].position - b.L[1].position, b.L[2].position - b.L[1].position)),
                            F(Vector3.Angle(b.R[0].position - b.R[1].position, b.R[2].position - b.R[1].position)), F(f.OffError * 100f), F(Mathf.Asin(Mathf.Clamp(f.Weapon.forward.y, -1f, 1f)) * Mathf.Rad2Deg), F(f.StandOff * 100f)));
                    }
                };
                var inner = Fixed(on.Gate(ids, $"motion_gate_lower6_{part}_{arm}", captures: false, failures: failed, assert: false, measured: measured));
                try { while (inner.MoveNext()) yield return inner.Current; }
                finally { LowerArm("A"); RifleAlone = false; _rifleViews = null; if (every != null) Object.Destroy(every.gameObject); }
                all += measured[0]; File.WriteAllLines(Path.Combine(dir, $"lower6_{part}_frames.csv"), lines);
                Debug.Log($"TEMP lower pick 5: part {part}, arm {arm}: {ids.Length} people, {measured[0]} measures, {failed.Count} past their limits, {lines.Count} lines");
            }
            Assert.That(all, Is.GreaterThan(0), "TEMP lower pick 5: nothing was measured"); Assert.That(lines.Count, Is.GreaterThan(2000));
#else
            yield break;
#endif
        }
        [UnityTest, Timeout(18000000)] public IEnumerator LowerGate1() => LowerGate(this, 1);
        [UnityTest, Timeout(18000000)] public IEnumerator LowerGate2() => LowerGate(this, 2);
        [UnityTest, Timeout(18000000)] public IEnumerator LowerGate3() => LowerGate(this, 3);
        [UnityTest, Timeout(18000000)] public IEnumerator LowerGate4() => LowerGate(this, 4);
        [UnityTest, Timeout(18000000)] public IEnumerator LowerGate5() => LowerGate(this, 5);
        [UnityTest, Timeout(18000000)] public IEnumerator LowerGate6() => LowerGate(this, 6);
        [UnityTest, Timeout(18000000)] public IEnumerator LowerGate7() => LowerGate(this, 7);
        [UnityTest, Timeout(18000000)] public IEnumerator LowerGate8() => LowerGate(this, 8);
        [UnityTest, Timeout(3600000)]
        public IEnumerator LowerSeen() => Fixed(Seen("lower5", new[] { "A", "E" }.Select(m => (m, (System.Action)(() => LowerArm(m)))).ToArray(),
            new[] { "Female_Adult_01", "Female_Adult_12", "Construction_Male_03", "cap_Military_Male_03n", "Business_Male_01", "Male_Adult_07" }.Select(who =>
                ("lower", who, "w_carbine556", 5f, (System.Func<AnimatedUnitView, Runner, IEnumerator>)((v, r) => AimAndLower(v, r)))).ToArray()));
        /// <summary>The long gun held on its target, then let down into the ready, as the gate plays it.</summary>
        private static IEnumerator AimAndLower(AnimatedUnitView v, Runner r)
        {
            v.Unit.Watch = new Watch(); v.OnHold(Watch.Overwatch); r.StartCoroutine(v.OnAim(v.Body.position + v.Body.forward * 9f)); yield return Wait(2f);
            v.Unit.Watch = null; yield return Wait(3f);
        }

        // ---------------------------------------------------------------- TEMP swivel pick 3 (docs/qa/picks/swivel3.txt; never to land)
        // the whole fight, the women, over lower pick 4 and the hands' calming: KM without and KMS with a foot set down as the take's swivel leaves it; every frame of the ways into and out of cover written down
        private static bool FightAlone; private static List<AnimatedUnitView> _throwViews;
        private static void SwivelArm(string arm) { LowerArm(arm.StartsWith("KM") ? "KM" : "A"); Fighter.PickSwivel = arm == "KMS"; }
        private static IEnumerator SwivelGate(HumanMotionGateTests on, int part)
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var ids = cat.People.Where(e => e != null && e.Prefab != null).Select(e => e.Id).Where(Female).OrderBy(s => s).Skip((part - 1) * 9).Take(9).ToArray();
            var inv = System.Globalization.CultureInfo.InvariantCulture; string F(float x) => x.ToString("0.0000", inv); float Yaw(Transform t, Transform f) { if (t == null) return 0f; var d = t.position - f.position; return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
            const string pick = "swivel3"; var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results")); Directory.CreateDirectory(dir);
            var all = 0; var lines = new List<string> { "arm,person,frame,t,state,now,lx,lz,rx,rz,root_yaw,pelvis_yaw,hip_x,hip_z,how_l,stood_l,to_lx,to_lz,how_r,stood_r,to_rx,to_rz,head_l,head_r" };
            foreach (var arm in new[] { "KM", "KMS" })
            {
                var measured = new int[1]; var failed = new List<string>(); SwivelArm(arm); FightAlone = true;
                var every = new GameObject("TEMP every frame").AddComponent<EveryFrame>(); Object.DontDestroyOnLoad(every.gameObject);
                var bones = new Dictionary<AnimatedUnitView, (Transform L, Transform R, Transform Hips, MotionProbe Probe, Transform Tl, Transform Tr)>();
                every.Do = () =>
                {
                    if (_throwViews == null) return;
                    foreach (var v in _throwViews)
                    {
                        if (v == null || v.Body == null || v.Fighter == null) continue;
                        if (!bones.TryGetValue(v, out var b))
                        {
                            var a = v.Body.GetComponentInChildren<Animator>();
                            bones[v] = b = (a.GetBoneTransform(HumanBodyBones.LeftFoot), a.GetBoneTransform(HumanBodyBones.RightFoot), a.GetBoneTransform(HumanBodyBones.Hips), v.Body.GetComponentInChildren<MotionProbe>(), a.GetBoneTransform(HumanBodyBones.LeftToes), a.GetBoneTransform(HumanBodyBones.RightToes));
                        }
                        if (b.Probe == null || !(b.Probe.State ?? "").StartsWith("combat:cover")) continue;
                        Vector3 l = b.L.position, r = b.R.position, h = b.Hips.position, root = v.Body.forward, p = b.Probe.PelvisFront(); var fl = v.Fighter.FootNow(true); var fr = v.Fighter.FootNow(false);
                        lines.Add(string.Join(",", arm, v.Body.name, Time.frameCount.ToString(inv), F(Time.time), b.Probe.State ?? "-", v.Fighter.Current, F(l.x), F(l.z), F(r.x), F(r.z), F(Mathf.Atan2(root.x, root.z) * Mathf.Rad2Deg), F(Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg),
                            F(h.x), F(h.z), fl.How.ToString(inv), F(fl.Stood), F(fl.To.x), F(fl.To.z), fr.How.ToString(inv), F(fr.Stood), F(fr.To.x), F(fr.To.z), F(Yaw(b.Tl, b.L)), F(Yaw(b.Tr, b.R))));
                    }
                };
                var inner = Fixed(on.Gate(ids, $"motion_gate_{pick}_{part}_{arm}", captures: false, failures: failed, assert: false, measured: measured));
                try { while (inner.MoveNext()) yield return inner.Current; }
                finally { SwivelArm("A"); FightAlone = false; _throwViews = null; if (every != null) Object.Destroy(every.gameObject); }
                all += measured[0]; File.WriteAllLines(Path.Combine(dir, $"{pick}_{part}_frames.csv"), lines);
                Debug.Log($"TEMP swivel pick 3: part {part}, arm {arm}: {ids.Length} people, {measured[0]} measures, {failed.Count} past their limits, {lines.Count} lines");
            }
            Assert.That(all, Is.GreaterThan(0), "TEMP swivel pick 3: nothing was measured"); Assert.That(lines.Count, Is.GreaterThan(2000));
#else
            yield break;
#endif
        }
        [UnityTest, Timeout(18000000)] public IEnumerator SwivelGate1() => SwivelGate(this, 1);
        [UnityTest, Timeout(18000000)] public IEnumerator SwivelGate2() => SwivelGate(this, 2);
        [UnityTest, Timeout(18000000)] public IEnumerator SwivelGate3() => SwivelGate(this, 3);
        [UnityTest, Timeout(3600000)]
        public IEnumerator SwivelSeen() => Fixed(Seen("swivel3", new[] { "KM", "KMS" }.Select(m => (m, (System.Action)(() => SwivelArm(m)))).ToArray(),
            new[] { "Female_Adult_12", "Business_Female_03", "Medical_Female_01" }.SelectMany(who => new[] { ((string)null, "unarmed"), ("w_pistol9", "pistol") }.Select(w =>
                ("cover_" + w.Item2, who, w.Item1, 3f, (System.Func<AnimatedUnitView, Runner, IEnumerator>)((v, r) => IntoCover(v, r))))).ToArray()));
        private static IEnumerator IntoCover(AnimatedUnitView v, Runner r) { yield return Wait(0.2f); v.OnStance("crouch"); yield return Wait(3f); }

        // ---------------------------------------------------------------- TEMP club pick 6 (docs/qa/picks/club6.txt; never to land)
        // the two-handed club's states alone, everybody, over lower pick 5 and the hands' calming: EM as it is; H the off shoulder goes with its arm while both hands hold the club
        private static void ClubArm(string arm) { LowerArm(arm == "A" ? "A" : "EM"); CombatMotion.PickWomanCrouch = false; Fighter.PickCollar = arm == "H"; }
        private static IEnumerator ClubSix(HumanMotionGateTests on, int part)
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var ids = cat.People.Where(e => e != null && e.Prefab != null).Select(e => e.Id).OrderBy(s => s).Skip((part - 1) * 20).Take(20).ToArray();
            var inv = System.Globalization.CultureInfo.InvariantCulture; string F(float x) => x.ToString("0.0000", inv);
            const string pick = "club6"; var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results")); Directory.CreateDirectory(dir);
            var all = 0; var lines = new List<string> { "arm,person,frame,t,state,now,collar,off_error,sh_x,sh_y,sh_z,el_x,el_y,el_z" };
            for (var ten = 0; ten < ids.Length; ten += 10) foreach (var arm in new[] { "EM", "H" })
            {
                var some = ids.Skip(ten).Take(10).ToArray();
                var measured = new int[1]; var failed = new List<string>(); ClubArm(arm); FightAlone = ClubAlone = true;
                var every = new GameObject("TEMP every frame").AddComponent<EveryFrame>(); Object.DontDestroyOnLoad(every.gameObject);
                var bones = new Dictionary<AnimatedUnitView, (Transform Up, Transform Low, Transform Chest, MotionProbe Probe)>();
                every.Do = () =>
                {
                    if (_throwViews == null) return;
                    foreach (var v in _throwViews)
                    {
                        if (v == null || v.Body == null || v.Fighter == null || v.Fighter.Weapon == null) continue;
                        if (!bones.TryGetValue(v, out var b))
                        {
                            var a = v.Body.GetComponentInChildren<Animator>();
                            bones[v] = b = (a.GetBoneTransform(HumanBodyBones.LeftUpperArm), a.GetBoneTransform(HumanBodyBones.LeftLowerArm), a.GetBoneTransform(HumanBodyBones.UpperChest) ?? a.GetBoneTransform(HumanBodyBones.Chest), v.Body.GetComponentInChildren<MotionProbe>());
                        }
                        var state = b.Probe != null ? b.Probe.State : null; if (string.IsNullOrEmpty(state) || !state.Contains(":club2")) continue;
                        // (the off shoulder and elbow in the upper chest's own frame: what a jerk of the shoulder would show in)
                        var turn = Quaternion.Inverse(b.Chest.rotation); var s = turn * (b.Up.position - b.Chest.position); var e = turn * (b.Low.position - b.Chest.position);
                        lines.Add(string.Join(",", arm, v.Body.name, Time.frameCount.ToString(inv), F(Time.time), state, v.Fighter.Current ?? "", F(v.Fighter.Collar), F(v.Fighter.OffError), F(s.x), F(s.y), F(s.z), F(e.x), F(e.y), F(e.z)));
                    }
                };
                var inner = Fixed(on.Gate(some, $"motion_gate_{pick}_{part}{(ten == 0 ? "a" : "b")}_{arm}", captures: false, failures: failed, assert: false, measured: measured));
                try { while (inner.MoveNext()) yield return inner.Current; }
                finally { ClubArm("A"); FightAlone = ClubAlone = false; _throwViews = null; if (every != null) Object.Destroy(every.gameObject); }
                all += measured[0]; File.WriteAllLines(Path.Combine(dir, $"{pick}_{part}_frames.csv"), lines);
                Debug.Log($"TEMP club pick 6: part {part}, arm {arm}: {some.Length} people, {measured[0]} measures, {failed.Count} past their limits, {lines.Count} lines");
            }
            Assert.That(all, Is.GreaterThan(0), "TEMP club pick 6: nothing was measured"); Assert.That(lines.Count, Is.GreaterThan(2000));
#else
            yield break;
#endif
        }
        [UnityTest, Timeout(18000000)] public IEnumerator ClubSix1() => ClubSix(this, 1);
        [UnityTest, Timeout(18000000)] public IEnumerator ClubSix2() => ClubSix(this, 2);
        [UnityTest, Timeout(18000000)] public IEnumerator ClubSix3() => ClubSix(this, 3);
        [UnityTest, Timeout(18000000)] public IEnumerator ClubSix4() => ClubSix(this, 4);
        [UnityTest, Timeout(3600000)]
        public IEnumerator ClubSixSeen() => Fixed(Seen("club6", new[] { "EM", "H" }.Select(m => (m, (System.Action)(() => ClubArm(m)))).ToArray(),
            new[] { "Medical_Female_03", "Female_Adult_12", "Male_Adult_05", "Business_Male_07" }.SelectMany(who => new[] {
                ("down", who, "w_sledge", 7f, (System.Func<AnimatedUnitView, Runner, IEnumerator>)((v, r) => DownAndUp(v, 3f))),
                ("blow", who, "w_sledge", 6f, (System.Func<AnimatedUnitView, Runner, IEnumerator>)((v, r) => ABlow(v))) }).ToArray()));
        private static IEnumerator ABlow(AnimatedUnitView v) { yield return Wait(1f); yield return v.OnStrike(v.Body.position + v.Body.forward * 0.96f, true); yield return Wait(2f); }

        // ---------------------------------------------------------------- TEMP club pick 7 (docs/qa/picks/club7.txt; never to land)
        // the states of the two weapons held in both hands, everybody: EM as batch 6 has it; B the off elbow glides into the ready hold and out of it; BH that and club pick 6's shoulder
        private static void BendArm(string arm) { LowerArm(arm == "A" ? "A" : "EM"); CombatMotion.PickWomanCrouch = false; Fighter.PickCollar = arm == "BH"; Fighter.PickBend = arm[0] == 'B' || arm == "ERB"; Fighter.PickRaise = arm is "ER" or "ERB"; }
        private static IEnumerator ClubSeven(HumanMotionGateTests on, int part, string pick = "club7", params string[] arms)
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var ids = cat.People.Where(e => e != null && e.Prefab != null).Select(e => e.Id).OrderBy(s => s).Skip((part - 1) * 20).Take(20).ToArray();
            var inv = System.Globalization.CultureInfo.InvariantCulture; string F(float x) => x.ToString("0.0000", inv);
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results")); Directory.CreateDirectory(dir);
            var all = 0; var lines = new List<string> { "arm,person,frame,t,state,now,hold,collar,off_error,sh_x,sh_y,sh_z,el_x,el_y,el_z,gun_x,gun_y,gun_z,grip_x,grip_y,grip_z,aim_off" };
            for (var ten = 0; ten < ids.Length; ten += 10) foreach (var arm in arms.Length > 0 ? arms : new[] { "EM", "B", "BH" })
            {
                var some = ids.Skip(ten).Take(10).ToArray();
                var measured = new int[1]; var failed = new List<string>(); BendArm(arm); FightAlone = BothHands = true;
                var every = new GameObject("TEMP every frame").AddComponent<EveryFrame>(); Object.DontDestroyOnLoad(every.gameObject);
                var bones = new Dictionary<AnimatedUnitView, (Transform Up, Transform Low, Transform Chest, MotionProbe Probe)>();
                every.Do = () =>
                {
                    if (_throwViews == null) return;
                    foreach (var v in _throwViews)
                    {
                        if (v == null || v.Body == null || v.Fighter == null || v.Fighter.Weapon == null) continue;
                        if (!bones.TryGetValue(v, out var b))
                        {
                            var a = v.Body.GetComponentInChildren<Animator>();
                            bones[v] = b = (a.GetBoneTransform(HumanBodyBones.LeftUpperArm), a.GetBoneTransform(HumanBodyBones.LeftLowerArm), a.GetBoneTransform(HumanBodyBones.UpperChest) ?? a.GetBoneTransform(HumanBodyBones.Chest), v.Body.GetComponentInChildren<MotionProbe>());
                        }
                        var state = b.Probe != null ? b.Probe.State : null; if (string.IsNullOrEmpty(state) || !(state.Contains(":club2") || state.Contains(":rifle"))) continue;
                        var gun = v.Fighter.Weapon.forward; var grip = v.Fighter.Weapon.position - v.Body.position;   // (the weapon's line and its main grip, in the world and off the body's place)
                        // (the off shoulder and elbow in the upper chest's own frame: what a jerk of the shoulder would show in)
                        var turn = Quaternion.Inverse(b.Chest.rotation); var s = turn * (b.Up.position - b.Chest.position); var e = turn * (b.Low.position - b.Chest.position);
                        lines.Add(string.Join(",", arm, v.Body.name, Time.frameCount.ToString(inv), F(Time.time), state, v.Fighter.Current ?? "", F(v.Fighter.HoldNow), F(v.Fighter.Collar), F(v.Fighter.OffError), F(s.x), F(s.y), F(s.z), F(e.x), F(e.y), F(e.z), F(gun.x), F(gun.y), F(gun.z), F(grip.x), F(grip.y), F(grip.z), F(v.Fighter.AimOffNow)));
                    }
                };
                var inner = Fixed(on.Gate(some, $"motion_gate_{pick}_{part}{(ten == 0 ? "a" : "b")}_{arm}", captures: false, failures: failed, assert: false, measured: measured));
                try { while (inner.MoveNext()) yield return inner.Current; }
                finally { BendArm("A"); FightAlone = BothHands = false; _throwViews = null; if (every != null) Object.Destroy(every.gameObject); }
                all += measured[0]; File.WriteAllLines(Path.Combine(dir, $"{pick}_{part}_frames.csv"), lines);
                Debug.Log($"TEMP {pick}: part {part}, arm {arm}: {some.Length} people, {measured[0]} measures, {failed.Count} past their limits, {lines.Count} lines");
            }
            Assert.That(all, Is.GreaterThan(0), "TEMP club pick 7: nothing was measured"); Assert.That(lines.Count, Is.GreaterThan(2000));
#else
            yield break;
#endif
        }
        [UnityTest, Timeout(18000000)] public IEnumerator ClubSeven1() => ClubSeven(this, 1);
        [UnityTest, Timeout(18000000)] public IEnumerator ClubSeven2() => ClubSeven(this, 2);
        [UnityTest, Timeout(18000000)] public IEnumerator ClubSeven3() => ClubSeven(this, 3);
        [UnityTest, Timeout(18000000)] public IEnumerator ClubSeven4() => ClubSeven(this, 4);
        [UnityTest, Timeout(3600000)]
        public IEnumerator ClubSevenSeen() => Fixed(Seen("club7", new[] { "EM", "B", "BH" }.Select(m => (m, (System.Action)(() => BendArm(m)))).ToArray(),
            new[] { "Medical_Female_03", "Female_Adult_12", "Male_Adult_05", "Business_Male_07" }.SelectMany(who => new[] {
                ("down", who, who.Contains("Adult") ? "w_carbine556" : "w_sledge", 7f, (System.Func<AnimatedUnitView, Runner, IEnumerator>)((v, r) => DownAndUp(v, 3f))),
                ("blow", who, "w_sledge", 3.5f, (System.Func<AnimatedUnitView, Runner, IEnumerator>)((v, r) => ABlow(v))) }).ToArray()));
        private static bool BothHands;
        // ---- TEMP raise pick 1 (docs/qa/picks/raise1.txt; never to land): EM as batch 6 has it; ER a long gun is brought up in both hands; ERB that and the off elbow's glide into every hold and out of it (club pick 7's B)
        [UnityTest, Timeout(18000000)] public IEnumerator RaiseOne1() => ClubSeven(this, 1, "raise1", "EM", "ER", "ERB");
        [UnityTest, Timeout(18000000)] public IEnumerator RaiseOne2() => ClubSeven(this, 2, "raise1", "EM", "ER", "ERB");
        [UnityTest, Timeout(18000000)] public IEnumerator RaiseOne3() => ClubSeven(this, 3, "raise1", "EM", "ER", "ERB");
        [UnityTest, Timeout(18000000)] public IEnumerator RaiseOne4() => ClubSeven(this, 4, "raise1", "EM", "ER", "ERB");
        [UnityTest, Timeout(3600000)]
        public IEnumerator RaiseOneSeen() => Fixed(Seen("raise1", new[] { "EM", "ER", "ERB" }.Select(m => (m, (System.Action)(() => BendArm(m)))).ToArray(),
            new[] { "Male_Adult_11", "Female_Adult_08", "Medical_Male_02" }.Select(who => ("lower", who, "w_carbine556", 6f, (System.Func<AnimatedUnitView, Runner, IEnumerator>)((v, r) => AimAndLower(v, r))))
                .Concat(new[] { "Female_Adult_12", "Male_Adult_05" }.Select(who => ("blow", who, "w_sledge", 3.5f, (System.Func<AnimatedUnitView, Runner, IEnumerator>)((v, r) => ABlow(v))))).ToArray()));

        // ---------------------------------------------------------------- TEMP club pick 9 (docs/qa/picks/club9.txt; never to land)
        // the club's states, everybody: K the batch it would join (ClubBase); S the standing hold a little to the off side for whom it touches; SG that and the arm's mend (deep pick 1)
        private static void AsideArm(string arm) { BendArm(arm == "A" ? "A" : ClubBase); Fighter.PickAside = arm[0] == 'S'; BodySkin.PickOpen = arm == "SG"; }
        private const string ClubBase = "ERB";
        private static IEnumerator ClubNine(HumanMotionGateTests on, int part)
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var ids = cat.People.Where(e => e != null && e.Prefab != null).Select(e => e.Id).OrderBy(s => s).Skip((part - 1) * 20).Take(20).ToArray();
            var inv = System.Globalization.CultureInfo.InvariantCulture; string F(float x) => x.ToString("0.0000", inv);
            const string pick = "club9"; var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results")); Directory.CreateDirectory(dir);
            var all = 0; var lines = new List<string> { "arm,person,frame,t,state,now,hold,off_error,sh_x,sh_y,sh_z,el_x,el_y,el_z,msh_x,msh_y,msh_z,mel_x,mel_y,mel_z,plane,clear,excess_cm,mplane,mclear,mexcess_cm,out_cm" };
            for (var ten = 0; ten < ids.Length; ten += 10) foreach (var arm in new[] { "K", "S", "SG" })
            {
                var some = ids.Skip(ten).Take(10).ToArray();
                var measured = new int[1]; var failed = new List<string>(); AsideArm(arm); FightAlone = ClubAlone = true;
                var every = new GameObject("TEMP every frame").AddComponent<EveryFrame>(); Object.DontDestroyOnLoad(every.gameObject);
                var bones = new Dictionary<AnimatedUnitView, (Transform Up, Transform Low, Transform Chest, MotionProbe Probe, Transform MUp, Transform MLow, ArmClearance Clear)>();
                every.Do = () =>
                {
                    if (_throwViews == null) return;
                    foreach (var v in _throwViews)
                    {
                        if (v == null || v.Body == null || v.Fighter == null || v.Fighter.Weapon == null) continue;
                        if (!bones.TryGetValue(v, out var b))
                        {
                            var a = v.Body.GetComponentInChildren<Animator>();
                            bones[v] = b = (a.GetBoneTransform(HumanBodyBones.LeftUpperArm), a.GetBoneTransform(HumanBodyBones.LeftLowerArm), a.GetBoneTransform(HumanBodyBones.UpperChest) ?? a.GetBoneTransform(HumanBodyBones.Chest), v.Body.GetComponentInChildren<MotionProbe>(), a.GetBoneTransform(HumanBodyBones.RightUpperArm), a.GetBoneTransform(HumanBodyBones.RightLowerArm), v.Body.GetComponentInChildren<ArmClearance>());
                        }
                        var state = b.Probe != null ? b.Probe.State : null; if (string.IsNullOrEmpty(state) || !state.Contains(":club2")) continue;
                        // (the off shoulder and elbow in the upper chest's own frame: what a jerk of the shoulder would show in)
                        var turn = Quaternion.Inverse(b.Chest.rotation); var s = turn * (b.Up.position - b.Chest.position); var e = turn * (b.Low.position - b.Chest.position); var ms = turn * (b.MUp.position - b.Chest.position); var me = turn * (b.MLow.position - b.Chest.position); var h = b.Clear != null ? b.Clear.HeldOut : null;
                        lines.Add(string.Join(",", arm, v.Body.name, Time.frameCount.ToString(inv), F(Time.time), state, v.Fighter.Current ?? "", F(v.Fighter.HoldNow), F(v.Fighter.OffError), F(s.x), F(s.y), F(s.z), F(e.x), F(e.y), F(e.z), F(ms.x), F(ms.y), F(ms.z), F(me.x), F(me.y), F(me.z),
                            h == null ? ",,,,," : string.Join(",", F(h[5]), F(h[6]), F(h[7]), F(h[1]), F(h[2]), F(h[3])), F(v.Fighter.ClubOut * 100f)));
                    }
                };
                var inner = Fixed(on.Gate(some, $"motion_gate_{pick}_{part}{(ten == 0 ? "a" : "b")}_{arm}", captures: false, failures: failed, assert: false, measured: measured));
                try { while (inner.MoveNext()) yield return inner.Current; }
                finally { AsideArm("A"); FightAlone = ClubAlone = false; _throwViews = null; if (every != null) Object.Destroy(every.gameObject); }
                all += measured[0]; File.WriteAllLines(Path.Combine(dir, $"{pick}_{part}_frames.csv"), lines);
                Debug.Log($"TEMP club pick 9: part {part}, arm {arm}: {some.Length} people, {measured[0]} measures, {failed.Count} past their limits, {lines.Count} lines");
            }
            Assert.That(all, Is.GreaterThan(0), "TEMP club pick 9: nothing was measured"); Assert.That(lines.Count, Is.GreaterThan(2000));
#else
            yield break;
#endif
        }
        [UnityTest, Timeout(18000000)] public IEnumerator ClubNine1() => ClubNine(this, 1);
        [UnityTest, Timeout(18000000)] public IEnumerator ClubNine2() => ClubNine(this, 2);
        [UnityTest, Timeout(18000000)] public IEnumerator ClubNine3() => ClubNine(this, 3);
        [UnityTest, Timeout(18000000)] public IEnumerator ClubNine4() => ClubNine(this, 4);
        [UnityTest, Timeout(3600000)]
        public IEnumerator ClubNineSeen() => Fixed(Seen("club9", new[] { "K", "S", "SG" }.Select(m => (m, (System.Action)(() => AsideArm(m)))).ToArray(),
            new[] { "Female_Adult_04", "Female_Adult_12", "Medical_Female_03", "Female_Adult_11" }.SelectMany(who => new[] {
                ("down", who, "w_sledge", 9f, (System.Func<AnimatedUnitView, Runner, IEnumerator>)((v, r) => ReadyDownAndUp(v))),
                ("blow", who, "w_sledge", 4.5f, (System.Func<AnimatedUnitView, Runner, IEnumerator>)((v, r) => ABlow(v))) }).ToArray()));
        private static IEnumerator ReadyDownAndUp(AnimatedUnitView v) { yield return Wait(1.5f); v.OnStance("crouch"); yield return Wait(5f); v.OnStance("stand"); }

        // ---------------------------------------------------------------- TEMP club record 2 (docs/qa/picks/clubrec2.txt; never to land)
        // the two-handed club in everybody's hands, on lower pick 4's tree with its K and WM: every state the gate plays with it, as drawn: the trunk, both arms, both legs, the club, how the clearance left either arm. Nothing is judged by it.
        private static bool ClubAlone;
        private static readonly HumanBodyBones[] ClubBones = { HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck, HumanBodyBones.LeftShoulder, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm,
            HumanBodyBones.LeftHand, HumanBodyBones.RightShoulder, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftLowerLeg,
            HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot };
        [UnityTest, Timeout(18000000)]
        public IEnumerator ClubRecord2()
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var everybody = cat.People.Where(e => e != null && e.Prefab != null).Select(e => e.Id).OrderBy(s => s).ToArray(); var inv = System.Globalization.CultureInfo.InvariantCulture;
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results")); Directory.CreateDirectory(dir); var rows = 0; var all = 0;
            using var log = new StreamWriter(Path.Combine(dir, "clubrec2_frames.csv"));
            log.WriteLine("person,state,now,frame,t,at,crouched,planesR,planeR,clearR,excessR_cm,planesL,planeL,clearL,excessL_cm," + string.Join(",", ClubBones.Select(b => b.ToString()).Append("Club").SelectMany(b => new[] { $"{b}_x", $"{b}_y", $"{b}_z", $"{b}_qx", $"{b}_qy", $"{b}_qz", $"{b}_qw" })));
            for (var at = 0; at < everybody.Length; at += 10)
            {
                var ids = everybody.Skip(at).Take(10).ToArray(); var measured = new int[1]; var failed = new List<string>(); LowerArm("KM"); FightAlone = ClubAlone = true;
                var every = new GameObject("TEMP every frame").AddComponent<EveryFrame>(); Object.DontDestroyOnLoad(every.gameObject);
                var bones = new Dictionary<AnimatedUnitView, (Transform[] B, MotionProbe Probe, ArmClearance Arms, Transform Root)>(); var line = new System.Text.StringBuilder();
                every.Do = () =>
                {
                    if (_throwViews == null) return;
                    foreach (var v in _throwViews)
                    {
                        if (v == null || v.Body == null || v.Fighter == null || v.Fighter.Weapon == null) continue;
                        if (!bones.TryGetValue(v, out var b))
                        {
                            var a = v.Body.GetComponentInChildren<Animator>();
                            bones[v] = b = (ClubBones.Select(x => a.GetBoneTransform(x)).ToArray(), v.Body.GetComponentInChildren<MotionProbe>(), a.GetComponent<ArmClearance>(), a.transform);
                        }
                        var state = b.Probe != null ? b.Probe.State : null; if (string.IsNullOrEmpty(state) || !state.Contains(":club2")) continue;
                        // (what is held still is written ten times a second, what moves in every second frame of sixty)
                        if (Time.frameCount % (state.StartsWith("combat:ready") ? 6 : 2) != 0) continue;
                        var now = v.Fighter.Current ?? ""; var h = b.Arms != null ? b.Arms.HeldOut : null; var toRoot = Quaternion.Inverse(b.Root.rotation); line.Clear();
                        line.Append(v.Body.name).Append(',').Append(state).Append(',').Append(now).Append(',').Append(Time.frameCount).Append(',').Append(Time.time.ToString("0.0000", inv))
                            .Append(',').Append(now.Length > 0 ? v.Fighter.Progress(now).ToString("0.0000", inv) : "").Append(',').Append(v.Fighter.Crouched ? 1 : 0);
                        for (var i = 0; i < 8; i++) line.Append(',').Append(h != null ? h[i].ToString("0.00", inv) : "");
                        foreach (var x in b.B.Append(v.Fighter.Weapon))
                        {
                            if (x == null) { line.Append(",,,,,,,"); continue; }
                            var p = toRoot * (x.position - b.Root.position); var q = toRoot * x.rotation;
                            line.Append(',').Append(p.x.ToString("0.0000", inv)).Append(',').Append(p.y.ToString("0.0000", inv)).Append(',').Append(p.z.ToString("0.0000", inv))
                                .Append(',').Append(q.x.ToString("0.0000", inv)).Append(',').Append(q.y.ToString("0.0000", inv)).Append(',').Append(q.z.ToString("0.0000", inv)).Append(',').Append(q.w.ToString("0.0000", inv));
                        }
                        log.WriteLine(line.ToString()); rows++;
                    }
                };
                var inner = Fixed(Gate(ids, $"motion_gate_clubrec2_{at / 10}", captures: false, failures: failed, assert: false, measured: measured));
                try { while (inner.MoveNext()) yield return inner.Current; }
                finally { LowerArm("A"); FightAlone = ClubAlone = false; _throwViews = null; if (every != null) Object.Destroy(every.gameObject); log.Flush(); }
                all += measured[0]; Debug.Log($"TEMP club record 2: {ids.Length} people from {at}, {measured[0]} measures, {failed.Count} past their limits, {rows} rows");
            }
            Assert.That(all, Is.GreaterThan(0), "TEMP club record 2: nothing was measured"); Assert.That(rows, Is.GreaterThan(3000));
#else
            yield break;
#endif
        }

        // ---------------------------------------------------------------- TEMP way pick 3 (docs/qa/picks/way3.txt; never to land)
        // the whole gate, every state, in the verdict's own tens and order, a ten a part: A as the arms' rule is, WM with last frame's turn worth as much less as the arm has moved since
        private static void WayArm(string arm) => ArmClearance.PickWay = arm == "WM" ? 3 : arm == "W" ? 2 : 0;
        private static IEnumerator WayGate(HumanMotionGateTests on, int part)
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var ids = cat.People.Where(e => e != null && e.Prefab != null).Select(e => e.Id).OrderBy(s => s).Skip((part - 1) * 10).Take(10).ToArray();
            var all = 0; Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results")));
            foreach (var arm in new[] { "A", "WM" })
            {
                var measured = new int[1]; var failed = new List<string>();
                WayArm(arm);
                var inner = Fixed(on.Gate(ids, $"motion_gate_way3_{part}_{arm}", captures: false, failures: failed, assert: false, measured: measured));
                try { while (inner.MoveNext()) yield return inner.Current; }
                finally { WayArm("A"); }
                all += measured[0];
                Debug.Log($"TEMP way pick 3: part {part}, arm {arm}: {ids.Length} people, {measured[0]} measures, {failed.Count} past their limits");
            }
            Assert.That(all, Is.GreaterThan(0), "TEMP way pick 3: nothing was measured");
#else
            yield break;
#endif
        }
        // way pick 3's record (docs/qa/picks/way3.txt): the ten people on whom W opened something, every state, A, W and WM. Nothing is judged by it
        [UnityTest, Timeout(18000000)] public IEnumerator WayThreeWhy() => WayThree(this);
        private static IEnumerator WayThree(HumanMotionGateTests on)
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            var ids = new[] { "cap_Fire_Male_07n", "cap_Police_Male_03n", "cap_Police_Male_05n", "Female_Adult_07", "Female_Adult_11", "Female_Adult_13", "Female_Adult_15", "Male_Adult_04", "Male_Adult_05", "Medical_Female_01" }.OrderBy(s => s).ToArray();
            var all = 0; Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results")));
            foreach (var arm in new[] { "A", "W", "WM" })
            {
                var measured = new int[1]; var failed = new List<string>();
                WayArm(arm);
                var inner = Fixed(on.Gate(ids, $"motion_gate_way3why_{arm}", captures: false, failures: failed, assert: false, measured: measured));
                try { while (inner.MoveNext()) yield return inner.Current; }
                finally { WayArm("A"); }
                all += measured[0];
                Debug.Log($"TEMP way pick 3, the record: arm {arm}: {ids.Length} people, {measured[0]} measures, {failed.Count} past their limits");
            }
            Assert.That(all, Is.GreaterThan(0), "TEMP way pick 3: nothing was measured");
#else
            yield break;
#endif
        }
        [UnityTest, Timeout(18000000)] public IEnumerator WayGate1() => WayGate(this, 1);
        [UnityTest, Timeout(18000000)] public IEnumerator WayGate2() => WayGate(this, 2);
        [UnityTest, Timeout(18000000)] public IEnumerator WayGate3() => WayGate(this, 3);
        [UnityTest, Timeout(18000000)] public IEnumerator WayGate4() => WayGate(this, 4);
        [UnityTest, Timeout(18000000)] public IEnumerator WayGate5() => WayGate(this, 5);
        [UnityTest, Timeout(18000000)] public IEnumerator WayGate6() => WayGate(this, 6);
        [UnityTest, Timeout(18000000)] public IEnumerator WayGate7() => WayGate(this, 7);
        [UnityTest, Timeout(18000000)] public IEnumerator WayGate8() => WayGate(this, 8);

        // ---------------------------------------------------------------- TEMP the picks' pictures (never to land)
        /// <summary>What a pick does to the eye: each scene once an arm, a picture every tenth of a second from the game's camera at its closest (its middle, enlarged): unity/Screenshots/
        /// seen_&lt;pick&gt;_&lt;scene&gt;_&lt;person&gt;_&lt;arm&gt;_&lt;frame&gt;. Nothing is judged by it. THE GATE IS RED: no picture of it is a pass.</summary>
        private static IEnumerator Seen(string pick, (string Name, System.Action Set)[] arms, (string Name, string Who, string Item, float Seconds, System.Func<AnimatedUnitView, Runner, IEnumerator> Plays)[] scenes)
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var assets = AssetDatabase.LoadAssetAtPath<WorldAssets>("Assets/SecondFace/World/WorldAssets.asset");
            Assert.That(cat != null && assets != null && assets.Combat != null, Is.True, "TEMP pictures: the catalogue and the set");
            yield return BootTests.Clear();
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) { c.enabled = false; c.tag = "Untagged"; }
            var root = new GameObject("seen");
            var runner = root.AddComponent<Runner>();
            var flat = GameObject.CreatePrimitive(PrimitiveType.Cube);
            flat.transform.SetParent(root.transform); flat.transform.localScale = new Vector3(60f, 1f, 60f); flat.transform.position = new Vector3(0f, -0.5f, 0f);
            flat.GetComponent<Renderer>().sharedMaterial.color = new Color(0.58f, 0.55f, 0.5f);
            Physics.SyncTransforms();
            var sun = new GameObject("sun").AddComponent<Light>();
            sun.transform.SetParent(root.transform); sun.type = LightType.Directional; sun.intensity = 1.6f; sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(45f, 150f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.55f, 0.56f, 0.6f);
            if (Registry.Items.Count == 0)
            {
                var db = new ContentDb();
                foreach (var name in ContentDb.Registries) db.Load(name, File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "content", name + ".json")));
                Registry.Load(db);
            }
            var fx = new CombatFx(root.transform);
            var cam = new GameObject("seen camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.transform.SetParent(root.transform);
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.7f, 0.75f, 0.8f); cam.fieldOfView = 15f; cam.enabled = false;
            var rot = Quaternion.Euler(45f, 215f, 0f); var taken = 0;
            try
            {
                foreach (var scene in scenes)
                foreach (var arm in arms)
                {
                    arm.Set();
                    var p = RbPeople.Of(scene.Who);
                    var go = Object.Instantiate(cat.Get(scene.Who), Vector3.zero, Quaternion.identity, root.transform); go.name = "gate_" + scene.Who;
                    RbDress.Apply(go, RbPeople.DyesFor(p, "gate_" + scene.Who, p?.Roles?.FirstOrDefault() ?? "settler", null));
                    var a = go.GetComponentInChildren<Animator>();
                    var amb = PeopleService.Animate(a, assets.Locomotion, scene.Who, p?.Male ?? false);
                    if (amb != null) amb.MinGap = amb.MaxGap = 1e6f;
                    a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    yield return Wait(1f);
                    var view = CombatViews.ForBody(GateUnit(scene.Who, scene.Item), go.transform, runner, fx, assets.Combat, Female(scene.Who), theirs: false);
                    yield return Wait(1.5f);
                    runner.StartCoroutine(scene.Plays(view, runner));
                    for (var frame = 0; frame <= Frames(scene.Seconds); frame++)
                    {
                        if (frame % (pick == "club7" && scene.Name == "blow" ? 3 : 6) == 0)
                        {
                            // (drawn at once, before the animator's next pass: the bones as the last frame left them. In a frame with the time stopped the feet's rules do not run, and what
                            // was pictured until 2026-12-26 had the recording's own feet, and the hips over them)
                            cam.transform.SetPositionAndRotation(Vector3.up * 0.75f - rot * Vector3.forward * OrbitRig.MinDistance, rot);
                            PlacesPlayTests.Shot(cam, $"seen_{pick}_{scene.Name}_{scene.Who}_{arm.Name}_{frame:000}", 480, 600);
                            taken++;
                        }
                        yield return null;
                    }
                    view.OnEnd(); Object.Destroy(go);
                    yield return Wait(0.5f);
                }
            }
            finally { Time.timeScale = 1f; arms[0].Set(); }
            Object.Destroy(root);
            Assert.That(taken, Is.GreaterThan(20));
#else
            yield break;
#endif
        }
        private static IEnumerator Held(AnimatedUnitView v, string stance) { v.OnStance(stance); yield return Wait(4f); }
        [UnityTest, Timeout(3600000)]
        public IEnumerator WaySeen() => Fixed(Seen("way3", new[] { "A", "WM" }.Select(m => (m, (System.Action)(() => WayArm(m)))).ToArray(),
            new (string, string, string, float, System.Func<AnimatedUnitView, Runner, IEnumerator>)[] {
                ("crouch", "Business_Female_02", null, 4f, (v, r) => Held(v, "crouch")),
                ("guard", "Business_Female_02", "w_pistol9", 4f, (v, r) => Held(v, "stand")),
                ("crouch", "Female_Adult_02", null, 4f, (v, r) => Held(v, "crouch")),
                ("guard", "Female_Adult_02", "w_pistol9", 4f, (v, r) => Held(v, "stand")),
                ("crouch", "cap_Military_Male_03n", null, 4f, (v, r) => Held(v, "crouch")),
                ("guard", "cap_Military_Male_03n", null, 4f, (v, r) => Held(v, "stand")),
                ("blows", "Female_Adult_15", "w_sledge", 6f, (v, r) => TwoBlows(v))  }));
        /// <summary>Two blows one after the other, as the gate strikes them (Blows): the second is the one way pick 3's rule 5 asks to see.</summary>
        private static IEnumerator TwoBlows(AnimatedUnitView v)
        {
            v.OnStance("stand"); yield return Wait(1f);
            for (var i = 0; i < 2; i++) { yield return v.OnStrike(v.Body.position + v.Body.forward * 0.96f, true); yield return Wait(0.9f); }
        }

        /// <summary>The cells C1's reading before Q7 and Q8 ("C1o", MotionProbe) fails, by the same limit, in the gate's run now
        /// ("&lt;person&gt; &lt;state&gt; C1: ..."): never judged, written beside the verdict (oldReadings) so that a measure batch shows it moved
        /// nobody, and its open waivers are held to the reading they were made on (tools/qa/gate_ratchet.mjs).</summary>
        // (since 2026-12-26 every other measure's failing cells by the reading before that day too, told apart by their measure)
        private static readonly List<string> OldC1Fails = new();

        // ---------------------------------------------------------------- TEMP rifle pick 21 (docs/qa/picks/rifle21.txt; never to land)
        // the long gun's states over lower pick 6 and the hands' calming. R so alone; M the gun let go as far out ahead of a body in its way as the body needs (Fighter.PickStandOff); MT the same with the ready turned onto its actor (LongGunStance.ReadyTurned)
        private const string RifleBase = "EM";
        private static void RifleArm(string arm) { LowerArm(RifleBase); Fighter.PickStandOff = arm[0] is 'M' or 'N'; Fighter.PickLearn = arm[0] == 'N'; LongGunStance.ReadyTurned = arm is "MT" or "NT"; }
        private static IEnumerator RifleTwentyOne(HumanMotionGateTests on, int part, string pick = "rifle21", params string[] arms)
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var ids = cat.People.Where(e => e != null && e.Prefab != null).Select(e => e.Id).OrderBy(s => s).ToArray();
            var inv = System.Globalization.CultureInfo.InvariantCulture; string F(float x) => x.ToString("0.000", inv);
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results")); Directory.CreateDirectory(dir);
            var all = 0; var lines = new List<string> { "arm,person,standoff_cm,seconds_growing,off_cm_ready" };
            for (var k = (part - 1) * 2; k < part * 2; k++)   // (the verdict's tens)
            foreach (var arm in arms.Length > 0 ? arms : new[] { "R", "M", "MT" })
            {
                var these = ids.Skip(k * 10).Take(10).ToArray(); if (these.Length == 0) continue;
                var measured = new int[1]; var failed = new List<string>(); var most = new Dictionary<string, float[]>();
                RifleArm(arm); FightAlone = RifleAlone = true;
                var every = new GameObject("TEMP every frame").AddComponent<EveryFrame>(); Object.DontDestroyOnLoad(every.gameObject);
                every.Do = () =>
                {
                    if (_rifleViews == null) return;
                    foreach (var v in _rifleViews)
                    {
                        if (v == null || v.Body == null || v.Fighter == null || v.Fighter.Weapon == null) continue;
                        if (!most.TryGetValue(v.Body.name, out var m)) most[v.Body.name] = m = new float[3];
                        var out1 = v.Fighter.StandOff * 100f; if (v.Fighter.Current == "rifle_idle") { if (out1 > m[0]) m[1] += Time.deltaTime; m[2] = Mathf.Max(m[2], v.Fighter.OffError * 100f); }
                        m[0] = Mathf.Max(m[0], out1);
                    }
                };
                var inner = Fixed(on.Gate(these, $"motion_gate_{pick}_{k}_{arm}", captures: false, failures: failed, assert: false, measured: measured));
                try { while (inner.MoveNext()) yield return inner.Current; }
                finally { FightAlone = RifleAlone = false; RifleArm("R"); LowerArm("A"); _rifleViews = null; if (every != null) Object.Destroy(every.gameObject); }
                foreach (var (p, m) in most) lines.Add(string.Join(",", arm, p, F(m[0]), F(m[1]), F(m[2])));
                all += measured[0]; File.WriteAllLines(Path.Combine(dir, $"{pick}_{part}_out.csv"), lines);
                Debug.Log($"TEMP {pick}: ten {k}, arm {arm}: {these.Length} people, {measured[0]} measures, {failed.Count} past their limits");
            }
            Assert.That(all, Is.GreaterThan(0), "TEMP rifle pick 21: nothing was measured"); Assert.That(lines.Count, Is.GreaterThan(3 * 9));
#else
            yield break;
#endif
        }
        // ---------------------------------------------------------------- TEMP rifle pick 22's second record: when the distance is learned (never to land)
        // ten people over every state the gate plays with the long gun, M as pick 21 had it and N, NT as pick 22 has them: every frame the distance changes, and one in thirty
        private static readonly string[] Learners = { "Business_Female_01", "Construction_Male_03", "Female_Adult_05", "Female_Adult_07", "Female_Adult_15", "Medical_Female_03", "Medical_Male_02", "cap_DM01s", "cap_PM02m", "rel_MA15s" };
        [UnityTest, Timeout(18000000)]
        public IEnumerator RifleLearnRecord()
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            var inv = System.Globalization.CultureInfo.InvariantCulture; string F(float x) => x.ToString("0.000", inv);
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results")); Directory.CreateDirectory(dir);
            var lines = new List<string> { "arm,person,frame,t,now,fading,full,known,standoff_cm,clear,excess_cm,off_cm" }; var seen = new HashSet<string>();
            foreach (var arm in new[] { "M", "N", "NT" })
            {
                var began = -1f; var failed = new List<string>(); var last = new Dictionary<string, float>();
                RifleArm(arm); FightAlone = RifleAlone = true;
                var every = new GameObject("TEMP every frame").AddComponent<EveryFrame>(); Object.DontDestroyOnLoad(every.gameObject);
                every.Do = () =>
                {
                    if (_rifleViews == null) return;
                    if (began < 0f) began = Time.time;
                    foreach (var v in _rifleViews)
                    {
                        if (v == null || v.Body == null || v.Fighter == null || v.Fighter.Weapon == null) continue;
                        var c = v.Body.GetComponentInChildren<ArmClearance>(); if (c == null) continue;
                        var at = v.Fighter.StandOff * 100f; var was = last.TryGetValue(v.Body.name, out var l) ? l : -1f; last[v.Body.name] = at;
                        if (Mathf.Approximately(at, was) && Time.frameCount % 30 != 0) continue;
                        var s = v.Fighter.StandNow; var o = c.HeldOut; seen.Add(arm + v.Body.name);
                        lines.Add(string.Join(",", arm, v.Body.name, Time.frameCount, F(Time.time - began), v.Fighter.Current, s.Fading ? 1 : 0, F(s.Full), s.Known ? 1 : 0, F(at), F(o[2]), F(o[3]), F(v.Fighter.OffError * 100f)));
                    }
                };
                var inner = Fixed(Gate(Learners, $"motion_gate_rifle22l_0_{arm}", captures: false, failures: failed, assert: false));
                try { while (inner.MoveNext()) yield return inner.Current; }
                finally { FightAlone = RifleAlone = false; RifleArm("R"); LowerArm("A"); _rifleViews = null; if (every != null) Object.Destroy(every.gameObject); }
                File.WriteAllLines(Path.Combine(dir, "rifle22_learn.csv"), lines);
                Debug.Log($"TEMP rifle pick 22's second record: arm {arm}: {lines.Count - 1} lines so far");
            }
            Assert.That(seen.Count, Is.EqualTo(3 * Learners.Length), "everybody read in the three arms");
#else
            yield break;
#endif
        }
        // ---------------------------------------------------------------- TEMP club pick 9's record (docs/qa/picks/club9.txt; never to land)
        // the two-handed club held still, the hold slid 10 cm one way in five seconds on all 79, and what the arms' clearance says of both arms on every frame: standing, and crouched in cover
        private static bool ClubStands, ClubLow;
        [UnityTest, Timeout(18000000)] public IEnumerator ClubStandRecord1() => ClubStand(false, ("O", new Vector3(-1f, 0f, 0f)), ("U", Vector3.up), ("D", Vector3.down));
        [UnityTest, Timeout(18000000)] public IEnumerator ClubStandRecord2() => ClubStand(true, ("O", new Vector3(-1f, 0f, 0f)), ("U", Vector3.up), ("F", Vector3.forward));
        private IEnumerator ClubStand(bool low, params (string Name, Vector3 Way)[] ways)
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var ids = cat.People.Where(e => e != null && e.Prefab != null).Select(e => e.Id).OrderBy(s => s).ToArray();
            var inv = System.Globalization.CultureInfo.InvariantCulture; string F(float x) => x.ToString("0.000", inv);
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results")); Directory.CreateDirectory(dir);
            var lines = new List<string> { "way,person,t,now,moved_cm,planesR,planeR,clearR,excessR,planesL,planeL,clearL,excessL,off_cm" }; var seen = new HashSet<string>();
            foreach (var (name, way) in ways)
                for (var k = 0; k * 10 < ids.Length; k++)
                {
                    var these = ids.Skip(k * 10).Take(10).ToArray(); var began = -1f; var failed = new List<string>(); var at = 0f;
                    LowerArm(RifleBase); FightAlone = ReadyAlone = ClubStands = true; ClubLow = low; Fighter.SweepClub = Vector3.zero;
                    var every = new GameObject("TEMP every frame").AddComponent<EveryFrame>(); Object.DontDestroyOnLoad(every.gameObject);
                    every.Do = () =>
                    {
                        if (_rifleViews == null || _rifleViews.Count < these.Length) return;
                        if (began < 0f) began = Time.time;
                        var t = Time.time - began; var was = at; at = Mathf.Clamp01((t - (low ? 3.5f : 1.5f)) / 5f) * 0.1f; Fighter.SweepClub = way * at;   // (what is written below is of the frame before this setting)
                        foreach (var v in _rifleViews)
                        {
                            if (v == null || v.Body == null || v.Fighter == null || v.Fighter.Weapon == null) continue;
                            var c = v.Body.GetComponentInChildren<ArmClearance>(); if (c == null || Time.frameCount - c.HeldSolvedFrame > 1) continue;
                            var o = c.HeldOut; seen.Add(name + v.Body.name);
                            lines.Add(string.Join(",", name, v.Body.name, F(t), v.Fighter.Current, F(was * 100f), F(o[0]), F(o[1]), F(o[2]), F(o[3]), F(o[4]), F(o[5]), F(o[6]), F(o[7]), F(v.Fighter.OffError * 100f)));
                        }
                    };
                    var inner = Fixed(Gate(these, $"motion_gate_club9r_{k}_{name}", captures: false, failures: failed, assert: false));
                    try { while (inner.MoveNext()) yield return inner.Current; }
                    finally { FightAlone = ReadyAlone = ClubStands = ClubLow = false; Fighter.SweepClub = Vector3.zero; LowerArm("A"); _rifleViews = null; if (every != null) Object.Destroy(every.gameObject); }
                    File.WriteAllLines(Path.Combine(dir, $"club9_record_{(low ? "low" : "up")}.csv"), lines);
                    Debug.Log($"TEMP club pick 9's record: way {name}, ten {k}: {lines.Count - 1} lines so far");
                }
            Assert.That(seen.Count, Is.EqualTo(ways.Length * ids.Length), "everybody read every way");
#else
            yield break;
#endif
        }

        // ---------------------------------------------------------------- TEMP rifle pick 22's record (docs/qa/picks/rifle22.txt; never to land)
        // the long gun's ready alone, the gun slid from where the hold has it to 10 cm out ahead in five seconds on all 79, and what the arms' clearance says on every frame: S as the ready is, ST turned onto its actor
        private static bool ReadyAlone;
        [UnityTest, Timeout(18000000)]
        public IEnumerator RifleStandRecord()
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var ids = cat.People.Where(e => e != null && e.Prefab != null).Select(e => e.Id).OrderBy(s => s).ToArray();
            var inv = System.Globalization.CultureInfo.InvariantCulture; string F(float x) => x.ToString("0.000", inv);
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results")); Directory.CreateDirectory(dir);
            var lines = new List<string> { "arm,person,t,now,standoff_cm,planes,plane,cleared,excess_cm,off_cm" }; var seen = new HashSet<string>();
            foreach (var arm in new[] { "S", "ST" })
                for (var k = 0; k * 10 < ids.Length; k++)
                {
                    var these = ids.Skip(k * 10).Take(10).ToArray(); var began = -1f; var failed = new List<string>();
                    LowerArm(RifleBase); LongGunStance.ReadyTurned = arm == "ST"; FightAlone = RifleAlone = ReadyAlone = true; Fighter.SweepStandOff = 0f;
                    var every = new GameObject("TEMP every frame").AddComponent<EveryFrame>(); Object.DontDestroyOnLoad(every.gameObject);
                    every.Do = () =>
                    {
                        if (_rifleViews == null || _rifleViews.Count < these.Length) return;
                        if (began < 0f) began = Time.time;
                        var t = Time.time - began; Fighter.SweepStandOff = Mathf.Clamp01((t - 1.5f) / 5f) * 0.1f;   // (what is written below is of the frame before this setting, as is the gun's own StandOff)
                        foreach (var v in _rifleViews)
                        {
                            if (v == null || v.Body == null || v.Fighter == null || v.Fighter.Weapon == null) continue;
                            var c = v.Body.GetComponentInChildren<ArmClearance>(); if (c == null || !c.HeldSolvedR || Time.frameCount - c.HeldSolvedFrame > 1) continue;
                            var o = c.HeldOut; seen.Add(arm + v.Body.name);
                            lines.Add(string.Join(",", arm, v.Body.name, F(t), v.Fighter.Current, F(v.Fighter.StandOff * 100f), F(o[0]), F(o[1]), F(o[2]), F(o[3]), F(v.Fighter.OffError * 100f)));
                        }
                    };
                    var inner = Fixed(Gate(these, $"motion_gate_rifle22r_{k}_{arm}", captures: false, failures: failed, assert: false));
                    try { while (inner.MoveNext()) yield return inner.Current; }
                    finally { FightAlone = RifleAlone = ReadyAlone = false; Fighter.SweepStandOff = -1f; RifleArm("R"); LowerArm("A"); _rifleViews = null; if (every != null) Object.Destroy(every.gameObject); }
                    File.WriteAllLines(Path.Combine(dir, "rifle22_record.csv"), lines);
                    Debug.Log($"TEMP rifle pick 22's record: arm {arm}, ten {k}: {lines.Count - 1} lines so far");
                }
            Assert.That(seen.Count, Is.EqualTo(2 * ids.Length), "everybody read in both arms");
#else
            yield break;
#endif
        }
        [UnityTest, Timeout(18000000)] public IEnumerator RifleTwentyOne1() => RifleTwentyOne(this, 1);
        [UnityTest, Timeout(18000000)] public IEnumerator RifleTwentyOne2() => RifleTwentyOne(this, 2);
        [UnityTest, Timeout(18000000)] public IEnumerator RifleTwentyOne3() => RifleTwentyOne(this, 3);
        [UnityTest, Timeout(18000000)] public IEnumerator RifleTwentyOne4() => RifleTwentyOne(this, 4);
        [UnityTest, Timeout(18000000)] public IEnumerator RifleTwentyTwo1() => RifleTwentyOne(this, 1, "rifle22", "R", "N", "NT");
        [UnityTest, Timeout(18000000)] public IEnumerator RifleTwentyTwo2() => RifleTwentyOne(this, 2, "rifle22", "R", "N", "NT");
        [UnityTest, Timeout(18000000)] public IEnumerator RifleTwentyTwo3() => RifleTwentyOne(this, 3, "rifle22", "R", "N", "NT");
        [UnityTest, Timeout(18000000)] public IEnumerator RifleTwentyTwo4() => RifleTwentyOne(this, 4, "rifle22", "R", "N", "NT");
        private static IEnumerator RaiseAndLower(AnimatedUnitView v, Runner r, float held)
        {
            v.Unit.Watch = new Watch(); v.OnHold(Watch.Overwatch); r.StartCoroutine(v.OnAim(v.Body.position + new Vector3(0f, 0f, 8f)));
            yield return Wait(held); v.Unit.Watch = null;
        }
        [UnityTest, Timeout(3600000)]
        public IEnumerator RifleTwentyOneSeen() => Fixed(Seen("rifle21", new[] { "R", "M", "MT" }.Select(m => (m, (System.Action)(() => RifleArm(m)))).ToArray(),
            new (string, string, string, float, System.Func<AnimatedUnitView, Runner, IEnumerator>)[] {
                ("lower", "cap_PM02m", "w_carbine556", 6f, (v, r) => AimAndLower(v, r)), ("lower", "Medical_Male_02", "w_carbine556", 6f, (v, r) => AimAndLower(v, r)),
                ("lower", "rel_MA15s", "w_carbine556", 6f, (v, r) => AimAndLower(v, r)), ("throw", "Medical_Male_02", "w_carbine556", 6f, (v, r) => Thrown(v)) }));
        [UnityTest, Timeout(3600000)]
        public IEnumerator RifleTwentyTwoSeen() => Fixed(Seen("rifle22", new[] { "R", "N", "NT" }.Select(m => (m, (System.Action)(() => RifleArm(m)))).ToArray(),
            new (string, string, string, float, System.Func<AnimatedUnitView, Runner, IEnumerator>)[] {
                ("lower", "cap_PM02m", "w_carbine556", 6f, (v, r) => AimAndLower(v, r)), ("lower", "Medical_Male_02", "w_carbine556", 6f, (v, r) => AimAndLower(v, r)),
                ("lower", "rel_MA15s", "w_carbine556", 6f, (v, r) => AimAndLower(v, r)), ("throw", "Medical_Male_02", "w_carbine556", 6f, (v, r) => Thrown(v)), ("throw", "Medical_Female_03", "w_carbine556", 6f, (v, r) => Thrown(v)) }));

        private static IEnumerator DownAndUp(AnimatedUnitView v, float held) { v.OnStance("crouch"); yield return Wait(held); v.OnStance("stand"); }



        private static IEnumerator Thrown(AnimatedUnitView v)
        {
            var arc = new List<Vector3>(); PlaceholderUnitView.ArcPoints(Vector3.up * 1.5f, Vector3.forward * 8f, arc);
            yield return v.OnThrow(arc, "w_frag");
        }

        private IEnumerator Gate(string[] ids, string report, bool captures, List<string> failures = null, bool assert = true, int[] measured = null)
        {
            OldC1Fails.Clear();
#if UNITY_EDITOR
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var assets = AssetDatabase.LoadAssetAtPath<WorldAssets>("Assets/SecondFace/World/WorldAssets.asset");
            if (cat == null || cat.People.Length == 0 || assets == null || assets.Locomotion == null) { Assert.Ignore("no Rocketbox catalogue or locomotion built"); yield break; }
            yield return BootTests.Clear();
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) { c.enabled = false; c.tag = "Untagged"; }
            var root = new GameObject("motion gate");
            var runner = root.AddComponent<Runner>();
            // the ground: flat, and a 10° slope beyond it
            var flat = GameObject.CreatePrimitive(PrimitiveType.Cube);
            flat.name = "flat"; flat.transform.SetParent(root.transform);
            flat.transform.localScale = new Vector3(200f, 1f, 70f); flat.transform.position = new Vector3(0f, -0.5f, 0f);
            var slope = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slope.name = "slope"; slope.transform.SetParent(root.transform);
            slope.transform.localScale = new Vector3(200f, 1f, 30f);
            slope.transform.rotation = Quaternion.Euler(-10f, 0f, 0f);
            slope.transform.position = new Vector3(0f, 0f, 70f) - slope.transform.rotation * new Vector3(0f, 0.5f, 0f);
            var groundMat = flat.GetComponent<Renderer>().sharedMaterial;
            if (groundMat != null) groundMat.color = new Color(0.58f, 0.55f, 0.5f);
            var grounds = new Collider[] { flat.GetComponent<Collider>(), slope.GetComponent<Collider>() };
            // the ground as built, before anyone raycasts it (transforms are not synced on their own: without this, the first frames'
            // foot raycasts hit nothing or a cube still at the origin, and the feet held what they found, GateClock (a), 2026-12-20)
            Physics.SyncTransforms();
            var sun = new GameObject("sun").AddComponent<Light>();
            sun.transform.SetParent(root.transform);
            sun.type = LightType.Directional; sun.intensity = 1.6f; sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(45f, 150f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.56f, 0.6f);

            // the people, as the game makes them
            var people = new List<Subject>();
            for (var i = 0; i < ids.Length; i++)
            {
                var prefab = cat.Get(ids[i]);
                if (prefab == null) continue;
                var home = new Vector3((i - (ids.Length - 1) * 0.5f) * Lane, 0f, 0f);
                var go = Object.Instantiate(prefab, home, Quaternion.identity, root.transform);
                go.name = "gate_" + ids[i];
                var p = RbPeople.Of(ids[i]);
                RbDress.Apply(go, RbPeople.DyesFor(p, "gate_" + ids[i], p?.Roles?.FirstOrDefault() ?? "settler", null));
                var a = go.GetComponentInChildren<Animator>();
                Assert.That(a, Is.Not.Null, ids[i] + "'s animator");
                var asPlayer = ids.Length > 1 && i == ids.Length - 1 && report == "motion_gate";
                Ambient amb = null;
                if (asPlayer) Walker.Animate(a, assets.Locomotion, p?.Male ?? true);
                else amb = PeopleService.Animate(a, assets.Locomotion, ids[i], p?.Male ?? true);
                a.cullingMode = AnimatorCullingMode.AlwaysAnimate;   // measured every frame, seen or not
                if (amb != null) { amb.MinGap = amb.MaxGap = 1e6f; }   // the gestures are played by the gate, each in turn
                var probe = a.gameObject.AddComponent<MotionProbe>();
                probe.Person = ids[i] + (asPlayer ? " (player)" : "");
                probe.Ground = grounds;
                // the first person, and the first man (their strides differ: one woman's trace hid the men's skate), traced
                var traced = i == 0 || (ids[i].Contains("Male") && !ids.Take(i).Any(x => x.Contains("Male")));
                // (and anyone named in GATE_TRACE, for a look at their frames: "_" and their name in the trace's file name)
                var also = System.Environment.GetEnvironmentVariable("GATE_TRACE");
                var named = !traced && !string.IsNullOrEmpty(also) && also.Split(',').Contains(ids[i]);
                if (traced || named)
                {
                    probe.TracePath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results", report + (named ? "_" + ids[i] : i == 0 ? "" : "_m") + "_trace.csv"));
                    Directory.CreateDirectory(Path.GetDirectoryName(probe.TracePath));   // (CI has no test-results folder yet: DirectoryNotFound, 2026-11-16)
                    File.Delete(probe.TracePath.Replace(".csv", "_soles.csv"));   // (it is appended to: each run afresh)
                    probe.TraceState = "";   // every state (the feet, frame by frame)
                    File.WriteAllText(probe.TracePath, "state,t,rootx,rootz,heelL,ballL,ankleLz,heelR,ballR,ankleRz,speed,hipsz,dipL,clearL,liftL,lockL,dipR,clearR,liftR,lockR,sink,low,eL,eR,gL,gR,slipL,slipR,rL,rR,a1L,a1R,poleL,poleR,flexL,flexR,adaptL,adaptR,surfL,surfR,hgapL,hgapR,dL0,dL1,dL2,dL3,dL4,dL5,dR0,dR1,dR2,dR3,dR4,dR5,holdtL,holdbL,holdyL,holdgL,holdtR,holdbR,holdyR,holdgR,a4L,a4R,flankL,flankR,outL,fwdL,outR,fwdR,saLclip,saL0,saL1,saL2,saL3,saL4,saL5,saRclip,saR0,saR1,saR2,saR3,saR4,saR5,flankHoldL,flankHoldR,kneeL,kneeR,valgusL,valgusR,sink,pushPartL,pushDegL,pushPartR,pushDegR,restPartL,restDepL,restBodyL,restYL,restDegL,restPartR,restDepR,restBodyR,restYR,restDegR,pushDepL,pushDepR\n");
                }
                Assert.That(probe.Calibrate(), Is.True, $"{ids[i]}: {probe.Error}");
                BuildCm[ids[i]] = Build(go, a, p?.Male ?? ids[i].Contains("Male"), ids[i]);
                var (aimUp, aimGrip) = AimSegments(a);
                AimDeltaDeg[ids[i]] = AimDelta(aimUp, aimGrip);
                Debug.Log($"HumanMotionGate aim body: {ids[i]} upper arm {aimUp:0.0} cm, elbow to grip {aimGrip:0.0} cm, flexion at the paper's d ({AimPaperD:0.00} cm) {AimFlexAt(aimUp, aimGrip, AimPaperD):0.0}, shift {AimDeltaDeg[ids[i]]:+0.0;-0.0}");
                var mark = new GameObject("mark_" + ids[i]).transform;
                mark.SetParent(root.transform);
                // (the player's body has no Ambient in the game: it neither idles by a hash nor gestures)
                people.Add(new Subject { Id = ids[i], Go = go, A = a, Ambient = amb, Gaze = a.GetComponent<Gaze>(), Probe = probe, Mark = mark, Home = home });
            }
            Assert.That(people.Count, Is.GreaterThan(0), "no people made");
            yield return Wait(1f);

            void Record(string state, MotionProbe.K? kind) { foreach (var s in people) { s.Probe.State = state; s.Probe.Kind = kind; } }
            void Stop() { foreach (var s in people) s.Probe.Kind = null; }
            void Place(Vector3 offset, float yaw)
            {
                foreach (var s in people)
                {
                    var at = s.Home + offset;
                    var ray = new Ray(at + Vector3.up * 5f, Vector3.down);
                    var y = 0f;
                    foreach (var g in grounds) if (g.Raycast(ray, out var hit, 20f)) y = Mathf.Max(y, hit.point.y);
                    s.Go.transform.SetPositionAndRotation(new Vector3(at.x, y, at.z), Quaternion.Euler(0f, yaw, 0f));
                    s.Probe.FrontBreak();   // (Q3: a placing is a jump no real trial has; the pelvis's 3 s front starts afresh)
                }
            }

            if (RifleAlone || FightAlone) { yield return Fighting(people, root, runner, assets.Combat, false, (st, k) => Record(st, k), Stop, Place); goto fought; }   // TEMP lower pick 2
            // 0. the pace each gait plays at for this body at the game's speeds, and the cadence it gives (P1, P2)
            foreach (var s in people)
            {
                var hip = Pace.Hip(s.A); var set = Pace.ClipsOf(s.A);
                foreach (var (state, v) in new[] { ("pace:walk", Townsfolk.WalkSpeed), ("pace:walk", Walker.WalkSpeed), ("pace:jog", Walker.JogSpeed) })
                {
                    var (speed, rate) = Pace.For(v, hip, set, Pace.Female(s.A));
                    var gait = set.FirstOrDefault(c => Mathf.Abs(c.Speed - speed) < 1e-4f).Name;
                    var clip = gait == null ? null : s.A.runtimeAnimatorController.animationClips.FirstOrDefault(c => c.name == gait);
                    Add(s.Probe, state, "P1", rate);
                    // (each gait clip is one stride, two steps: the converters cut one)
                    if (clip != null && clip.length > 0f) Add(s.Probe, state, "P2", 2f * 60f * rate / clip.length);
                }
            }

            // 1. standing: each of their sex's idles on the flat (Ambient.IdlesOf)
            for (var idle = 0; idle < Ambient.IdleCount; idle++)
            {
                foreach (var s in people) s.A.SetFloat("Idle", Mathf.Min(idle, Ambient.IdlesOf(s.A) - 1));
                yield return Wait(1.2f);
                Record("idle" + idle, MotionProbe.K.Stand);
                foreach (var s in people) if (idle >= Ambient.IdlesOf(s.A)) s.Probe.Kind = null;
                yield return Wait(6f);
                Stop();
            }
            // (what the foot plant and the arm clearance did, for the report: a goal the foot did not reach, a body without
            // its torso measured)
            foreach (var s in people)
            {
                var fp = s.A.GetComponent<FootPlant>(); var ac = s.A.GetComponent<ArmClearance>();
                Debug.Log($"HumanMotionGate systems: {s.Probe.Person}: foot goals missed by {(fp != null ? fp.GoalError * 100f : Vector2.zero)} cm, sink {(fp != null ? fp.Sink * 100f : 0f):0.0} cm; arm clearance {(ac != null && ac.Ready ? (ac.SkinReady ? "ready on the skin" : "ready on the SECTIONS (no BodySkin)") : "NOT READY")}, depth {(ac != null ? ac.Depth() * 100f : 0f):0.0} cm, turned {(ac != null ? ac.Turned : Vector2.zero)}; cost {(ac != null && ac.CostFrames > 0 ? ac.CostMs / ac.CostFrames : 0):0.000} ms a frame, skin posed {(ac != null && ac.CostFrames > 0 && ac.Skin != null ? (float)ac.Skin.Poses / ac.CostFrames : 0):0.0}x a frame at {(ac != null && ac.Skin is { Poses: > 0 } sk2 ? sk2.PoseMs / sk2.Poses : 0):0.000} ms, {(ac != null && ac.Skin != null ? ac.Skin.Count : 0)} points, {(ac != null && ac.Skin != null && ac.CostFrames > 0 ? ac.Skin.DepthCalls / ac.CostFrames : 0)} depth asks a frame; stages {(ac != null && ac.CostFrames > 0 ? string.Join("/", ac.StageMs.Select(x => (x / ac.CostFrames).ToString("0.00"))) : "")} ms");
            }
            // 2. on the slope (facing up it), then back
            Place(new Vector3(0f, 0f, 70f), 0f);
            foreach (var s in people) s.A.SetFloat("Idle", 0f);
            yield return Wait(1.5f);
            Record("slope", MotionProbe.K.Stand);
            yield return Wait(5f);
            Stop();
            Place(Vector3.zero, 0f);
            yield return Wait(1.5f);
            // 3. looking at someone round them (the gaze alone)
            foreach (var angle in new[] { 0, 45, 90, 135 })
            {
                foreach (var s in people)
                {
                    s.Mark.position = s.Go.transform.position + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * 1.3f + Vector3.up * 1.6f;
                    if (s.Gaze != null) s.Gaze.Target = s.Mark;
                }
                yield return Wait(1.2f);
                Record("look" + angle, MotionProbe.K.Stand);
                yield return Wait(3f);
                Stop();
            }
            foreach (var s in people) if (s.Gaze != null) s.Gaze.Target = null;
            yield return Wait(1f);
            // 4. each gesture, then the moments after it
            foreach (var g in Gestures)
            {
                foreach (var s in people) if (s.Ambient != null) s.Ambient.Gesture(g);
                Record("gesture:" + g, MotionProbe.K.Gesture);
                // (only those whose sex's captures hold it: a woman's stretch and yawns are not played by men)
                foreach (var s in people) if (!Ambient.Can(s.A, g)) s.Probe.Kind = null;
                yield return Wait(0.5f);
                for (int n = Frames(15f), f0 = 0; f0 < n && people.Any(s => Playing(s.A)); f0++) yield return null;
                Stop();
                yield return Wait(0.6f);
                Record("after:" + g, MotionProbe.K.Stand);
                foreach (var s in people) if (!Ambient.Can(s.A, g)) s.Probe.Kind = null;
                yield return Wait(2f);
                Stop();
            }
            // 5. the conversation turn: someone behind them speaks; they turn as the game turns them
            foreach (var s in people)
            {
                s.Mark.position = s.Go.transform.position - s.Go.transform.forward * 1.3f + Vector3.up * 1.6f;
                if (s.Gaze != null) s.Gaze.Target = s.Mark;
            }
            yield return Wait(0.5f);
            Record("turn", MotionProbe.K.Turn);
            foreach (var s in people) runner.StartCoroutine(Walkabout.Face(s.Go.transform, s.Mark.position));
            yield return Wait(1.1f);
            foreach (var s in people)
            {
                var to = s.Mark.position - s.Probe.HeadPosition; to.y = 0f;
                Add(s.Probe, "turn", "T1", Vector3.Angle(s.Probe.ChestForward(), to.normalized));
            }
            Stop();
            foreach (var s in people) if (s.Gaze != null) s.Gaze.Target = null;
            // 6. walking, jogging, sneaking: straight from a standstill to a stop, and round a 3 m bend
            Camera walkCam = null;
            foreach (var (name, v, sneak, accel) in new[] { ("sneak", 0.85f, true, 6f), ("walk", Townsfolk.WalkSpeed, false, 6f), ("walk_player", Walker.WalkSpeed, false, Walker.Acceleration), ("jog", Walker.JogSpeed, false, Walker.Acceleration) })
            {
                Place(new Vector3(0f, 0f, -30f), 0f);
                foreach (var s in people) { s.A.SetBool("Sneak", sneak); s.A.SetFloat("Speed", 0f); }
                yield return Wait(1.2f);
                Record("walk:" + name, MotionProbe.K.Walk);
                // each at the game's pace for the state, whoever walks it (the same for both sexes)
                var vOf = people.Select(s => v).ToArray();
                var speedOf = new float[people.Count]; var travelledOf = new float[people.Count];
                var lengthOf = vOf.Select(x => Mathf.Min(45f, x * 7f)).ToArray();
                var frames = 0; var nextFrame = 0f;
                while (Enumerable.Range(0, people.Count).Any(i => travelledOf[i] < lengthOf[i]))
                {
                    var dt = Time.deltaTime;
                    for (var i = 0; i < people.Count; i++)
                    {
                        var s = people[i];
                        if (travelledOf[i] >= lengthOf[i]) continue;
                        var left = lengthOf[i] - travelledOf[i];
                        var stopping = speedOf[i] * speedOf[i] / (2f * accel);
                        speedOf[i] = left <= stopping ? Mathf.Max(0.05f, speedOf[i] - accel * dt) : Mathf.Min(vOf[i], speedOf[i] + accel * dt);
                        var step = Mathf.Min(left, speedOf[i] * dt);
                        travelledOf[i] += step;
                        s.Go.transform.position += Vector3.forward * step;
                        Pace.Set(s.A, speedOf[i], sneak, 0.12f, dt);   // as the game's walker sets it
                        if (travelledOf[i] >= lengthOf[i]) { s.A.SetFloat("Speed", 0f); s.Probe.Kind = null; }   // (each stops as the walk's end does)
                    }
                    var travelled = travelledOf[0]; var length = lengthOf[0];
                    if (captures && (name is "walk" or "jog") && travelled > length * 0.45f && travelled < length && frames < 10 && Time.time >= nextFrame)
                    {
                        nextFrame = Time.time + (name == "jog" ? 0.06f : 0.1f);
                        var s0 = people[0].Go.transform;
                        walkCam ??= new GameObject("walk camera") { tag = "MainCamera" }.AddComponent<Camera>();
                        walkCam.fieldOfView = 30f; walkCam.clearFlags = CameraClearFlags.SolidColor; walkCam.backgroundColor = new Color(0.7f, 0.75f, 0.8f);
                        walkCam.transform.SetPositionAndRotation(s0.position + Vector3.up * 0.95f - Vector3.right * 4.2f + Vector3.forward * 0.2f, Quaternion.LookRotation(Vector3.right, Vector3.up));
                        var keep = Time.timeScale; Time.timeScale = 0f;   // the frame held while it is captured
                        yield return ScreenshotTests.Capture($"motion_{name}_{frames}", 700, 700);
                        Time.timeScale = keep;
                        frames++;
                        continue;
                    }
                    yield return null;
                }
                foreach (var s in people) s.A.SetFloat("Speed", 0f);
                Stop();
                if (walkCam != null) { Object.Destroy(walkCam.gameObject); walkCam = null; }
                yield return Wait(1f);
                if (name is "walk" or "jog")
                {
                    // round a bend of 3 m radius, at speed (each at their own, as on the straight)
                    Place(new Vector3(0f, 0f, -10f), -90f);
                    var centres = people.Select(s => s.Go.transform.position + Vector3.forward * 3f).ToList();
                    var thetaOf = new float[people.Count];
                    for (var i = 0; i < people.Count; i++) Pace.Set(people[i].A, vOf[i], false, 0f);
                    yield return Wait(0.8f);
                    Record("bend:" + name, MotionProbe.K.Walk);
                    for (int n1 = Frames(6f), f1 = 0; f1 < n1; f1++)
                    {
                        var dt = Time.deltaTime;
                        for (var i = 0; i < people.Count; i++)
                        {
                            var s = people[i];
                            thetaOf[i] += vOf[i] / 3f * dt;
                            var theta = thetaOf[i];
                            var pos = centres[i] + new Vector3(-Mathf.Sin(theta), 0f, -Mathf.Cos(theta)) * 3f;
                            var tangent = new Vector3(-Mathf.Cos(theta), 0f, Mathf.Sin(theta));
                            s.Go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(tangent, Vector3.up));
                            Pace.Set(s.A, vOf[i], false, 0.12f, dt);
                        }
                        yield return null;
                    }
                    Stop();
                    foreach (var s in people) s.A.SetFloat("Speed", 0f);
                    yield return Wait(1f);
                }
                foreach (var s in people) s.A.SetBool("Sneak", false);
            }
            // 7. two people talking, as the game sets them: the other turned to face, both looking at each other's head, the
            // opening gesture, then the talk
            Place(Vector3.zero, 0f);
            yield return Wait(1f);
            var partnerId = cat.Get("Male_Adult_01") != null ? "Male_Adult_01" : people[0].Id;
            foreach (var s in people)
            {
                var pp = Object.Instantiate(cat.Get(partnerId), s.Go.transform.position + Vector3.forward * 1.3f + Vector3.right * 0.25f, Quaternion.Euler(0f, 180f, 0f), root.transform);
                var pa = pp.GetComponentInChildren<Animator>();
                var pam = PeopleService.Animate(pa, assets.Locomotion, "partner_" + s.Id, RbPeople.Of(partnerId)?.Male ?? true);
                pam.MinGap = pam.MaxGap = 1e6f;
                pa.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                s.Partner = pp;
            }
            yield return Wait(0.3f);
            foreach (var s in people) runner.StartCoroutine(Walkabout.Face(s.Go.transform, s.Partner.transform.position));
            yield return Wait(0.8f);
            foreach (var s in people)
            {
                var ph = s.Partner.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head);
                if (s.Gaze != null) s.Gaze.Target = ph;
                var pg = s.Partner.GetComponentInChildren<Gaze>();
                if (pg != null) pg.Target = s.A.GetBoneTransform(HumanBodyBones.Head);
                if (s.Ambient != null) s.Ambient.Gesture("talk");
            }
            Record("gesture:talk (conversation)", MotionProbe.K.Gesture);
            yield return Wait(0.5f);
            for (int n2 = Frames(15f), f2 = 0; f2 < n2 && people.Any(s => Playing(s.A)); f2++) yield return null;
            Stop();
            yield return Wait(0.6f);
            Record("talk", MotionProbe.K.Stand);
            yield return Wait(4f);
            foreach (var s in people)
            {
                var to = s.Partner.transform.position - s.Go.transform.position; to.y = 0f;
                Add(s.Probe, "talk", "T2", Vector3.Angle(s.Probe.ChestForward(), to.normalized));
                Add(s.Probe, "talk", "T3", to.magnitude);
            }
            Stop();

            // 8. fighting (§2.7)
            if (assets.Combat != null && people.Count > 0 && Fighter.HasLayers(people[0].A))
                yield return Fighting(people, root, runner, assets.Combat, captures, (st, k) => Record(st, k), Stop, Place);
            else Debug.LogWarning("HumanMotionGate: the fight's motion is not built: its states are not measured (Second Face/Build the fight's motion and weapons)");

            // the captures: the game camera (default and closest zoom), the conversation view, human height
            if (captures)
            {
                var cam = new GameObject("gate camera") { tag = "MainCamera" }.AddComponent<Camera>();
                cam.transform.SetParent(root.transform);
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.7f, 0.75f, 0.8f);
                cam.nearClipPlane = 0.2f; cam.farClipPlane = 500f;
                // the conversation view, as the game frames it
                {
                    var a0 = people[0];
                    foreach (var s in people) if (s.Partner != null) s.Partner.SetActive(true);
                    var shots = ConversationCamera.Begin(cam, a0.Go.transform, a0.Partner.transform, 0f);
                    yield return Wait(0.3f);
                    yield return ScreenshotTests.Capture("motion_conversation", 1600, 720);
                    shots.End();
                    yield return Wait(0.3f);
                    foreach (var b in cam.GetComponents<Behaviour>()) if (b.GetType().Name == "CinemachineBrain") Object.Destroy(b);
                    yield return null;
                }
                foreach (var s in people) { Object.Destroy(s.Partner); if (s.Gaze != null) s.Gaze.Target = null; }
                yield return Wait(1f);
                foreach (var k in report == "motion_gate_pick" ? Enumerable.Range(0, people.Count).ToArray() : new[] { 0, people.Count / 2, people.Count - 1 })
                {
                    var s = people[k];
                    var focus = s.Go.transform.position + Vector3.up * 1.3f;
                    foreach (var (dist, label) in new[] { (OrbitRig.MinDistance, "8m"), (20f, "20m") })
                    {
                        cam.fieldOfView = 28f;
                        var rot = Quaternion.Euler(50f, 210f, 0f);
                        cam.transform.SetPositionAndRotation(focus - rot * Vector3.forward * dist, rot);
                        yield return ScreenshotTests.Capture($"motion_game_{label}_{s.Id}", 1600, 900);
                    }
                    cam.fieldOfView = 30f;
                    var side = Quaternion.LookRotation(-s.Go.transform.right, Vector3.up);
                    cam.transform.SetPositionAndRotation(s.Go.transform.position + Vector3.up * 0.95f + s.Go.transform.right * 4.2f, side);
                    yield return ScreenshotTests.Capture($"motion_side_{s.Id}", 1000, 1000);
                    var front = Quaternion.LookRotation(-s.Go.transform.forward, Vector3.up);
                    cam.transform.SetPositionAndRotation(s.Go.transform.position + Vector3.up * 0.95f + s.Go.transform.forward * 4.2f, front);
                    yield return ScreenshotTests.Capture($"motion_front_{s.Id}", 1000, 1000);
                }
                Object.Destroy(cam.gameObject);
            }

            fought: ;   // TEMP lower pick 2
            // the verdict
            var fails = failures ?? new List<string>();
            var table = new List<Dictionary<string, object>>();
            // (C1 by the vertices' planes, its reading before 2026-11-18, judged by the same limit beside the verdict: the record of
            // the cells the drawn surface changed, docs/PEOPLE_MOTION.md §2.6 C1)
            var c1v = new List<Dictionary<string, object>>();
            var thrownFirst = new List<Dictionary<string, object>>(); int thrownNow = 0, thrownWas = 0;   // (a thrown guard's arms, both ways)
            foreach (var s in people)
            {
                if (s.Probe.Error != null) fails.Add($"{s.Probe.Person}: {s.Probe.Error}");
                if (s.Probe.DrawnError != null) fails.Add($"{s.Probe.Person}: {s.Probe.DrawnError}");
                if (s.Probe.DrawnSplit != null) Debug.Log($"HumanMotionGate drawn split: {s.Probe.Person}: {s.Probe.DrawnSplit}");
                foreach (var (st, (d, where)) in s.Probe.WorstDrawn) Debug.Log($"HumanMotionGate clip (drawn): {s.Probe.Person} {st}: {where}");
                foreach (var (st, (d, where)) in s.Probe.WorstClip) Debug.Log($"HumanMotionGate clip: {s.Probe.Person} {st}: {where}");
                foreach (var (st, (d, where)) in s.Probe.WorstHand) Debug.Log($"HumanMotionGate hand off: {s.Probe.Person} {st}: {where}");
                if (s.Probe.SkinFit != null) Debug.Log($"HumanMotionGate skin fit: {s.Probe.Person}: {s.Probe.SkinFit}; {s.Probe.SkinWhy}");
                foreach (var kv in StockDiag.Where(kv => kv.Key.Item1 == s.Probe.Person))
                {
                    var sv = kv.Value.OrderBy(x => x).ToList();
                    Debug.Log($"HumanMotionGate stock: {kv.Key.Item1} {kv.Key.Item2}: the butt from its shoulder pocket p50 {sv[sv.Count / 2]:0.0} p98 {sv[Mathf.Clamp((int)System.Math.Round(0.98 * (sv.Count - 1)), 0, sv.Count - 1)]:0.0} max {sv[^1]:0.0} cm (n {sv.Count})");
                }
                foreach (var (st, where) in s.Probe.ArmWhere) Debug.Log($"HumanMotionGate arm contact: {s.Probe.Person} {st}: {where}");
                foreach (var (st, pk) in s.Probe.SwingPeak) Debug.Log($"HumanMotionGate swing peak: {s.Probe.Person} {st}: {pk.Arm} {pk.A:0.0}° (forward {pk.Sag:0.0}, out {pk.Side:0.0})");
                foreach (var (st, (nn, rest, sum)) in s.Probe.ArmDiag)
                {
                    if (nn == 0) continue;
                    string M(int q, float scale = 1f) => (sum[q] / nn * scale).ToString("0.0");
                    Debug.Log($"HumanMotionGate arms: {s.Probe.Person} {st}: resting {rest * 100 / nn}%, L gapE {M(0, 100)} gapH {M(1, 100)} cm in {M(4)} fwd {M(5)} carry {M(6)} out {M(7)} roll {M(12)} back {M(14)}; R gapE {M(2, 100)} gapH {M(3, 100)} cm in {M(10)} fwd {M(11)} carry {M(8)} out {M(9)} roll {M(13)} back {M(15)}");
                }
                BuildCm.TryGetValue(s.Id, out var buildE);
                foreach (var (state, measures) in s.Probe.Samples)
                    foreach (var lim0 in LimitsFor(state))
                    {
                        // (standing, a man's A1 by his build: A1PerCm)
                        var lim = lim0;
                        if (lim0.M == "A1" && buildE > 0f && LimitsFor(state).Contains(StandA1))
                            lim = new Lim { M = lim0.M, Lo = lim0.Lo, Hi = lim0.Hi + A1PerCm * buildE, CapLo = lim0.CapLo, CapHi = lim0.CapHi, MeanMax = lim0.MeanMax, Over = lim0.Over, OverFrac = lim0.OverFrac };
                        // (the long gun's aim, A2: the paper's band moved by this body's own arm, calibration §13; an arm that cannot
                        // reach the paper's grip fails, never clamped)
                        var aimOut = false;
                        if (lim0.M == "A2" && AimArms.Contains(lim0))
                        {
                            if (AimDeltaDeg.TryGetValue(s.Id, out var dA) && !float.IsNaN(dA))
                                lim = new Lim { M = lim0.M, Lo = lim0.Lo + dA, Hi = lim0.Hi + dA, CapLo = lim0.CapLo + dA, CapHi = lim0.CapHi + dA, MeanMax = lim0.MeanMax, Over = lim0.Over, OverFrac = lim0.OverFrac };
                            else aimOut = true;
                        }
                        // (a foot in a fight that never stands: no frame is left once its steps' are out, so it is judged on all of them)
                        if (measures.TryGetValue(lim.M, out var vals) && vals.Count == 0 && lim.M == "F4" && measures.TryGetValue("F4.was", out var allSlid)) vals = allSlid;
                        if (vals == null || vals.Count == 0)
                        {
                            // a crouch never held (low, still, both feet down) is not a crouch: its held limits fail, never pass for
                            // want of samples (the owner's window, 2026-12-16, as calibrated)
                            if (MotionProbe.Crouch(state) && MotionProbe.HeldOnly(lim.M) && measures.Count > 0)
                            {
                                table.Add(new Dictionary<string, object> { ["person"] = s.Probe.Person, ["state"] = state, ["measure"] = lim.M, ["n"] = 0, ["p2"] = 0f, ["p50"] = 0f, ["p98"] = 0f, ["min"] = 0f, ["max"] = 0f, ["mean"] = 0f, ["over"] = 0f, ["pass"] = false, ["why"] = "never held: never low (hips at or below 0.70 of standing), still (under 0.2 m/s) and on both feet at once" });
                                fails.Add($"{s.Probe.Person} {state} {lim.M}: never held (never low, still and on both feet at once)");
                            }
                            // a guard never held after a throw fails on its own line, and so do the arms never read
                            else if (MotionProbe.ThrownGuard(state) && (lim.M is "GH" or "A1" or "A2") && measures.Count > 0)
                            {
                                table.Add(new Dictionary<string, object> { ["person"] = s.Probe.Person, ["state"] = state, ["measure"] = lim.M, ["n"] = 0, ["p2"] = 0f, ["p50"] = 0f, ["p98"] = 0f, ["min"] = 0f, ["max"] = 0f, ["mean"] = 0f, ["over"] = 0f, ["pass"] = false, ["why"] = "the guard never held after the throw" });
                                if (lim.M == "GH") table[^1]["note"] = MotionProbe.GuardHeldNote;
                                fails.Add($"{s.Probe.Person} {state} {lim.M}: the guard never held after the throw");
                            }
                            continue;
                        }
                        // (the reading before 2026-12-26: a step's own frames in F4, every frame by the state's name alone, the blow's elbow to its old limit)
                        var was0 = vals; var limWas = lim0.M == "A2" && StrikeArms.Contains(lim0) ? StrikeElbowWas : lim;
                        if (lim.M == "F4" && measures.TryGetValue("F4.was", out var slid) && slid.Count > 0) was0 = slid;
                        if (s.Probe.ShownBeside.TryGetValue(state, out var beside) && beside.TryGetValue(lim.M, out var sets))
                            vals = MotionProbe.ByWhatIsShown(vals, sets, set => BandOf(set, lim0.M), lim.Lo, lim.Hi);
                        var whyWas = Judge(limWas, was0, out _, out _, out _, out _, out _, out _, out _);
                        if (lim.M != "C1" && whyWas.Count > 0) OldC1Fails.Add($"{s.Probe.Person} {state} {lim.M}: {string.Join("; ", whyWas)}");
                        var why = Judge(lim, vals, out var p2, out var p50, out var p98, out var min, out var max, out var mean, out var over);
                        if (aimOut) why.Add($"the arm cannot hold a grip {AimPaperD:0.0} cm from its shoulder (the paper's): its band not moved");
                        table.Add(new Dictionary<string, object>
                        {
                            ["person"] = s.Probe.Person, ["state"] = state, ["measure"] = lim.M, ["n"] = vals.Count, ["p2"] = p2, ["p50"] = p50,
                            ["p98"] = p98, ["min"] = min, ["max"] = max, ["mean"] = mean, ["over"] = over, ["pass"] = why.Count == 0, ["why"] = string.Join("; ", why),
                        });
                        if (vals.Count != was0.Count || string.Join("; ", whyWas) != string.Join("; ", why)) { table[^1]["was_n"] = was0.Count; table[^1]["was_why"] = string.Join("; ", whyWas); }
                        if (lim.M == "GH") table[^1]["note"] = MotionProbe.GuardHeldNote;
                        if (why.Count > 0) fails.Add($"{s.Probe.Person} {state} {lim.M}: {string.Join("; ", why)}");
                        if (MotionProbe.ThrownGuard(state) && measures.TryGetValue(lim.M + ".first", out var firsts))
                        {
                            // both ways, side by side: as judged (from the crossfade's end), and from the state's first frame
                            var was = Judge(lim, firsts, out var q2, out var q50, out var q98, out var qMin, out var qMax, out _, out _);
                            if (why.Count > 0) thrownNow++;
                            if (was.Count > 0) thrownWas++;
                            thrownFirst.Add(new Dictionary<string, object> { ["person"] = s.Probe.Person, ["state"] = state, ["measure"] = lim.M, ["n"] = firsts.Count, ["p2"] = q2, ["p50"] = q50, ["p98"] = q98, ["min"] = qMin, ["max"] = qMax, ["pass"] = was.Count == 0, ["pass_judged"] = why.Count == 0 });
                        }
                        if (lim.M == "C1" && measures.TryGetValue("C1v", out var cv) && cv.Count > 0)
                        {
                            var sv = cv.OrderBy(x => x).ToList();
                            var v98 = sv[Mathf.Clamp((int)System.Math.Round(0.98 * (sv.Count - 1)), 0, sv.Count - 1)];
                            var row = new Dictionary<string, object>
                            {
                                ["person"] = s.Probe.Person, ["state"] = state, ["n"] = sv.Count, ["p98"] = v98, ["max"] = sv[^1],
                                ["pass"] = v98 <= lim.Hi && sv[^1] <= lim.CapHi, ["drawn_p98"] = p98, ["drawn_max"] = max, ["drawn_pass"] = why.Count == 0,
                            };
                            // C1's reading before Q7 and Q8 (on the body's mesh by the nearest bone), judged by the same limit, every field
                            // as a table row has it: the measure batch holds it to the verdict before, cell by cell
                            if (measures.TryGetValue("C1o", out var co) && co.Count > 0)
                            {
                                var owhy = Judge(lim, co, out var o2, out var o50, out var o98, out var omin, out var omax, out var omean, out var oover);
                                row["old_n"] = co.Count; row["old_p2"] = o2; row["old_p50"] = o50; row["old_p98"] = o98; row["old_min"] = omin; row["old_max"] = omax;
                                row["old_mean"] = omean; row["old_over"] = oover; row["old_pass"] = owhy.Count == 0; row["old_why"] = string.Join("; ", owhy);
                                if (owhy.Count > 0) OldC1Fails.Add($"{s.Probe.Person} {state} C1: {string.Join("; ", owhy)}");
                            }
                            c1v.Add(row);
                        }
                    }
            }
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results"));
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, report + ".json"), JsonConvert.SerializeObject(table, Formatting.Indented));
            File.WriteAllText(Path.Combine(dir, report + "_c1v.json"), JsonConvert.SerializeObject(c1v, Formatting.Indented));
            if (thrownFirst.Count > 0)
            {
                File.WriteAllText(Path.Combine(dir, report + "_thrown_first.json"), JsonConvert.SerializeObject(thrownFirst, Formatting.Indented));
                Debug.Log($"HumanMotionGate {report}: the arms in the guard after a throw, {thrownFirst.Count} cells: {thrownNow} fail as judged (from the crossfade's end), {thrownWas} from its first frame");
            }
            File.WriteAllText(Path.Combine(dir, report + ".md"), Markdown(table));
            Debug.Log($"HumanMotionGate {report}: {table.Count} measures, {table.Count(r => !(bool)r["pass"])} past their limits\n" + string.Join("\n", fails.Take(200)));
            if (measured != null) measured[0] += table.Count;
            if (report == "motion_gate")
            {
                if (_deterministic) Verdict(report, table.Count, fails, ids.Length, ids.Length, OldC1Fails);
                else Debug.LogWarning("HumanMotionGate motion_gate: no verdict written (a working check: see its hand-over line)");
            }
            Object.Destroy(root);
            yield return null;
            if (assert) Assert.That(fails, Is.Empty, $"{fails.Count} measures past their limits (docs/PEOPLE_MOTION.md):\n" + string.Join("\n", fails.Take(80)));
#else
            Assert.Ignore("editor only");
            yield break;
#endif
        }

        /// <summary>
        /// 8. Fighting (docs/PEOPLE_MOTION.md §2.7): each person in a fight's view as the game makes one
        /// (<see cref="CombatViews.ForBody"/>: the fighter on their animator, the weapon from their pack, every runtime system
        /// on), through every state the fight shows, each weapon in turn: its ready stance; a long gun's and a pistol's aim, a
        /// shot and a burst, the reload; blows by weapon and sex and a block; down into cover and the crouch held; a throw; a
        /// crit's stagger; the long gun carried over a walk; hands up; a fall and the captured get-up. The probe measures every
        /// frame as it does the walks; the more bent knee (Kb) and the weapon's grips (WG1, WG2) are measured here.
        /// </summary>
        private static IEnumerator Fighting(List<Subject> people, GameObject root, Runner runner, CombatSet set, bool captures,
            System.Action<string, MotionProbe.K?> record, System.Action stop, System.Action<Vector3, float> place)
        {
            if (Registry.Items.Count == 0)
            {
                var db = new ContentDb();
                foreach (var name in ContentDb.Registries) db.Load(name, File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "content", name + ".json")));
                Registry.Load(db);
            }
            // (the partners out of the fight's way, kept for the conversation capture after it: destroyed here, the capture
            // framed a destroyed partner and the quick gate threw before its verdict, CI 2026-11-27)
            foreach (var s in people) { if (s.Partner != null) s.Partner.SetActive(false); if (s.Gaze != null) s.Gaze.Target = null; }
            place(Vector3.zero, 0f);
            yield return Wait(1f);
            var fx = new CombatFx(root.transform);
            var ahead = Vector3.forward * 8f;
            // every fight here is at the body's front: what each fighter faces is measured against it (FY1, FY2)
            foreach (var s in people) s.Probe.FaceTarget = ahead;
            var views = new List<AnimatedUnitView>();
            Camera cam = null;
            if (captures)
            {
                cam = new GameObject("fight camera") { tag = "MainCamera" }.AddComponent<Camera>();
                cam.transform.SetParent(root.transform);
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.7f, 0.75f, 0.8f); cam.fieldOfView = 28f;
                cam.enabled = false;
            }

            // (each person's records under the set of the state they play, so its limits are that state's: combat set v4's
            // two-handed blows are `strike2`, its slips and ducks `dodge`, a woman's miss a duck where a man's may be a block;
            // `per` names a person's state, else everyone's is `state`)
            IEnumerator Measure(string state, float hold, System.Func<AnimatedUnitView, IEnumerator> act, MotionProbe.K kind = MotionProbe.K.Stand, System.Func<int, string> per = null)
            {
                record(state, kind);
                if (per != null) for (var k = 0; k < people.Count; k++) people[k].Probe.State = per(k);
                var running = 0;
                if (act != null)
                    foreach (var v in views)
                    {
                        if (v == null) continue;
                        running++;
                        runner.StartCoroutine(Counted(act(v), () => running--));
                    }
                for (int n = Frames(hold), cap = Frames(25f), i = 0; (i < n || running > 0) && i < cap; i++)
                {
                    yield return null;
                    for (var k = 0; k < people.Count && k < views.Count; k++) Grips(people[k], views[k], per != null ? per(k) : state);
                }
                stop();
            }
            // the set a person's state is measured under: the gate of the state the table plays for them
            string SetOf(int k, string state, string otherwise) => CombatMotion.State(state)?.Gate ?? otherwise;

            IEnumerator Shoot(AnimatedUnitView v, int rounds) { for (var i = 0; i < rounds; i++) yield return v.OnFire(v.Body.position + ahead + Vector3.up * 1.1f, true, i, rounds); }
            IEnumerator Blows(AnimatedUnitView v, int n) { for (var i = 0; i < n; i++) { yield return v.OnStrike(v.Body.position + ahead * 0.12f, true); yield return Wait(0.9f); } }
            IEnumerator Then(System.Action a, float s) { a(); yield return Wait(s); }
            IEnumerator Throw(AnimatedUnitView v)
            {
                var arc = new List<Vector3>();
                PlaceholderUnitView.ArcPoints(v.Body.position + Vector3.up * 1.5f, v.Body.position + ahead, arc);
                yield return v.OnThrow(arc, "w_frag");
                yield return Wait(0.8f);
            }
            // each person's way up out of cover, to 0.7 s after they left it (eight seconds at the most)
            IEnumerator UpFromCover(string state)
            {
                var since = new float[people.Count];
                for (var i = 0; i < Frames(8f); i++)
                {
                    yield return null;
                    var open = false;
                    for (var k = 0; k < people.Count && k < views.Count; k++)
                    {
                        if (people[k].Probe.State != state || people[k].Probe.Kind == null) continue;
                        var cur = views[k]?.Fighter?.Current;
                        if (cur == null) { people[k].Probe.Kind = null; continue; }
                        Grips(people[k], views[k], state);
                        since[k] = cur.StartsWith("cover_") ? 0f : since[k] + Time.deltaTime;
                        if (since[k] >= 0.7f) people[k].Probe.Kind = null; else open = true;
                    }
                    if (!open) yield break;
                }
            }
            // a throw to its end, then 2.5 s of the stance it comes back to, under that stance's own limits
            IEnumerator ThrowOut(AnimatedUnitView v, string after)
            {
                var probe = people[views.IndexOf(v)].Probe;
                var arc = new List<Vector3>();
                PlaceholderUnitView.ArcPoints(v.Body.position + Vector3.up * 1.5f, v.Body.position + ahead, arc);
                bool over = false, seen = false; var left = -1f;
                IEnumerator Whole() { yield return v.OnThrow(arc, "w_frag"); over = true; }
                runner.StartCoroutine(Whole());
                for (var t = 0f; t < 16f && (left < 0f || !over || Time.time < left + 2.5f - 1e-4f); t += Time.deltaTime)
                {
                    var on = v.Fighter.Current != null && v.Fighter.Current.StartsWith("throw"); seen |= on;
                    if (seen && !on && left < 0f) { left = Time.time; probe.State = after; }
                    yield return null;
                }
                if (left < 0f) probe.Error ??= $"{after}: the throw never ended";
                probe.Kind = null;
            }
            IEnumerator Rise(AnimatedUnitView v)
            {
                v.OnRise();
                yield return null;
                for (var t = 0f; t < 20f && v.Rising; t += Time.deltaTime) yield return null;
            }
            IEnumerator Shot(string name, int k)
            {
                if (cam == null) yield break;
                var s = people[k];
                var focus = s.Go.transform.position + Vector3.up * 1.2f;
                cam.enabled = true;
                foreach (var (dist, label) in new[] { (OrbitRig.MinDistance, "8m"), (20f, "20m") })
                {
                    var rot = Quaternion.Euler(50f, 210f, 0f);
                    cam.transform.SetPositionAndRotation(focus - rot * Vector3.forward * dist, rot);
                    yield return ScreenshotTests.Capture($"motion_fight_{name}_{label}_{s.Id}", 1600, 900);
                }
                cam.enabled = false;
            }

            foreach (var (item, arms) in new[] { ("w_carbine556", "rifle"), ("w_pistol9", "pistol"), ("w_machete", "melee"), ((string)null, "unarmed"), ("w_sledge", "club2") }.Where(w => (!RifleAlone || w.Item2 == "rifle") && (!ClubAlone || w.Item2 == "club2") && (!BothHands || w.Item2 is "rifle" or "club2") && (!ClubStands || w.Item2 == "club2")))
            {
                views.Clear();
                foreach (var s in people) views.Add(CombatViews.ForBody(GateUnit(s.Id, item), s.Go.transform, runner, fx, set, Female(s.Id), theirs: false));
                if (FightAlone) _throwViews = views; if (RifleAlone || ClubStands) _rifleViews = views;   // TEMP lower pick 2
                yield return Wait(1.2f);
                if (ClubStands && ClubLow) { foreach (var v in views) v?.OnStance("crouch"); yield return Wait(2f); }   // TEMP club pick 9's record
                yield return Measure($"combat:{(arms is "unarmed" or "melee" ? "guard" : "ready")}:{arms}", ReadyAlone ? 7f : 3f, null);
                if (ReadyAlone) { foreach (var v in views) v?.OnEnd(); yield return Wait(0.5f); yield break; }   // TEMP rifle pick 22's record
                if (arms is "unarmed" or "rifle") yield return Shot("ready_" + arms, 0);
                if (arms is "rifle" or "pistol")
                {
                    var aim = arms == "rifle" ? "aim" : "aim_pistol";
                    // the aim held as the game holds it (a held shot: overwatch), then turned onto a target and fired
                    foreach (var v in views) if (v != null) { v.Unit.Watch = new Watch(); v.OnHold(Watch.Overwatch); runner.StartCoroutine(v.OnAim(v.Body.position + ahead)); }
                    yield return Wait(1.6f);
                    yield return Measure($"combat:{aim}:{arms}", 2.5f, null);
                    yield return Shot("aim_" + arms, 0);
                    yield return Measure($"combat:{aim}:{arms}_shot", 0f, v => Shoot(v, 1));
                    yield return Measure($"combat:{aim}:{arms}_burst", 0f, v => Shoot(v, 3));
                    foreach (var v in views) if (v != null) v.Unit.Watch = null;
                    record($"combat:lower:{arms}", MotionProbe.K.Stand);   // (read in place: the aim lets itself down in this wait)
                    yield return Wait(2f);
                    stop();
                    yield return Measure($"combat:reload:{arms}", 0f, v => v.OnReload());
                    if (arms == "rifle")
                    {
                        // carried over a walk (the gate drives the body as the game's walker does; the fighter carries)
                        place(new Vector3(0f, 0f, -30f), 0f);
                        foreach (var v in views) v?.Fighter.Locomote(true, false);
                        yield return Wait(0.5f);
                        record("combat:carry:rifle", MotionProbe.K.Walk);
                        float speed = 0f, travelled = 0f; const float length = 9f;
                        while (travelled < length)
                        {
                            var dt = Time.deltaTime;
                            var left = length - travelled;
                            speed = left <= speed * speed / (2f * Walker.Acceleration) ? Mathf.Max(0.05f, speed - Walker.Acceleration * dt) : Mathf.Min(Walker.WalkSpeed, speed + Walker.Acceleration * dt);
                            var step = Mathf.Min(left, speed * dt);
                            travelled += step;
                            foreach (var s in people) { s.Go.transform.position += Vector3.forward * step; Pace.Set(s.A, speed, false, 0.12f, dt); }
                            yield return null;
                            for (var k = 0; k < people.Count; k++) Grips(people[k], views[k], "combat:carry:rifle");
                        }
                        foreach (var s in people) s.A.SetFloat("Speed", 0f);
                        stop();
                        foreach (var v in views) v?.Fighter.Locomote(false, false);
                        place(Vector3.zero, 0f);
                        yield return Wait(1.2f);
                        // down into cover, the crouch held, and up
                        yield return Measure("combat:crouch:rifle", 3.5f, v => Then(() => v.OnStance("crouch"), 0.1f));
                        yield return Shot("crouch_rifle", 0);
                        record("combat:cover_up:rifle", MotionProbe.K.Stand); runner.StartCoroutine(UpFromCover("combat:cover_up:rifle"));   // (read in place)
                        foreach (var v in views) v?.OnStance("stand");
                        // (up through the rise, combat set v4.4, before the next order: as the game's next turn)
                        yield return Wait(0.5f);
                        for (var rise = 0f; rise < 5f && views.Any(v => v != null && v.Fighter.Current != null && v.Fighter.Current.StartsWith("cover_rise")); rise += Time.deltaTime) yield return null;
                        yield return Wait(0.7f);
                        stop();
                        yield return Measure("combat:throw:rifle", 0f, Throw);
                        yield return Measure("combat:hit:rifle", 2.5f, v => Then(() => v.OnHit(v.Body.position + ahead, "torso", "crit"), 0.1f));
                    }
                }
                else
                {
                    var held = arms == "melee" ? Arms.Melee : arms == "club2" ? Arms.Club2 : Arms.Unarmed;
                    yield return Measure($"combat:strike:{arms}", 0f, v => Blows(v, 3),
                        per: k => $"combat:{SetOf(k, CombatMotion.Strike(held, Female(people[k].Id), 0), "strike")}:{arms}");
                    yield return Measure($"combat:strike:{arms}_block", 0f, v => Then(() => v.OnMiss(v.Body.position + ahead * 0.12f, true), 1.8f),
                        per: k => $"combat:{SetOf(k, CombatMotion.Miss(held, Female(people[k].Id), true, 0), "strike")}:{arms}_block");
                }
                if (arms == "unarmed")
                {
                    yield return Measure("combat:yield:unarmed", 2.5f, v => Then(v.OnYield, 0.1f));
                    foreach (var v in views) v?.OnEnd();
                    yield return Wait(1f);
                    views.Clear();
                    foreach (var s in people) views.Add(CombatViews.ForBody(GateUnit(s.Id, null), s.Go.transform, runner, fx, set, Female(s.Id), theirs: false));
                    yield return Wait(1f);
                    foreach (var v in views) v?.OnFall(v.Body.position + ahead);
                    yield return Wait(2.5f);
                    yield return Measure("combat:rise:unarmed", 0f, Rise);
                }
                foreach (var v in views) v?.OnEnd();
                yield return Wait(1.5f);
                place(Vector3.zero, 0f);
                yield return Wait(0.5f);
            }
            // (batch 3) after everything the gate played before, so that nothing it judged is moved: cover and the throw with every other weapon
            foreach (var (item, arms) in new[] { ("w_carbine556", "rifle"), ("w_pistol9", "pistol"), ("w_machete", "melee"), ((string)null, "unarmed"), ("w_sledge", "club2") }.Where(w => (!RifleAlone || w.Item2 == "rifle") && (!ClubAlone || w.Item2 == "club2") && (!BothHands || w.Item2 is "rifle" or "club2")))
            {
                views.Clear();
                foreach (var s in people) views.Add(CombatViews.ForBody(GateUnit(s.Id, item), s.Go.transform, runner, fx, set, Female(s.Id), theirs: false));
                yield return Wait(1.2f);
                if (arms != "rifle")
                {
                    yield return Measure($"combat:cover:{arms}", 3.5f, v => Then(() => v.OnStance("crouch"), 0.1f));
                    record($"combat:cover_up:{arms}", MotionProbe.K.Stand);
                    foreach (var v in views) v?.OnStance("stand");
                    yield return UpFromCover($"combat:cover_up:{arms}");
                    stop();
                }
                yield return Measure($"combat:throw_more:{arms}", 0f, v => ThrowOut(v, $"combat:after_throw:{arms}"), per: k => people[k].Probe.State);
                foreach (var v in views) v?.OnEnd();
                yield return Wait(1.5f);
                place(Vector3.zero, 0f);
                yield return Wait(0.5f);
            }
            if (cam != null) Object.Destroy(cam.gameObject);
            foreach (var s in people) s.Probe.FaceTarget = null;
        }

        /// <summary>One cell's judgement: a state's samples of one measure against its limit (p98 and p2 against the limit, max
        /// and min against the cap, the mean, the share over a threshold); the reasons it fails, none when it passes.</summary>
        internal static List<string> Judge(Lim lim, List<float> vals, out float p2, out float p50, out float p98, out float min, out float max, out float mean, out float over)
        {
            var sorted = vals.OrderBy(x => x).ToList();
            float P(double q) => sorted[Mathf.Clamp((int)System.Math.Round(q * (sorted.Count - 1)), 0, sorted.Count - 1)];
            p2 = P(0.02); p50 = P(0.5); p98 = P(0.98); min = sorted[0]; max = sorted[^1];
            mean = vals.Average();
            var o = float.IsInfinity(lim.Over) ? 0f : vals.Count(x => x > lim.Over) / (float)vals.Count;
            over = o;
            var why = new List<string>();
            if (p98 > lim.Hi) why.Add($"p98 {p98:0.0} > {lim.Hi:0.0}");
            if (p2 < lim.Lo) why.Add($"p2 {p2:0.0} < {lim.Lo:0.0}");
            if (max > lim.CapHi) why.Add($"max {max:0.0} > cap {lim.CapHi:0.0}");
            if (min < lim.CapLo) why.Add($"min {min:0.0} < cap {lim.CapLo:0.0}");
            if (mean > lim.MeanMax) why.Add($"mean {mean:0.00} > {lim.MeanMax:0.00}");
            if (o > lim.OverFrac) why.Add($"{o:P0} of frames over {lim.Over:0}");
            return why;
        }

        private static IEnumerator Counted(IEnumerator inner, System.Action done)
        {
            try { while (inner.MoveNext()) yield return inner.Current; }
            finally { done(); }
        }

        /// <summary>The more bent knee (Kb), and the weapon's hold (WG1: its main grip from the palm; WG2: the off hand from its
        /// grip, cm) for one person this frame.</summary>
        private static void Grips(Subject s, AnimatedUnitView v, string state)
        {
            var a = s.A;
            var hipL = a.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position; var hipR = a.GetBoneTransform(HumanBodyBones.RightUpperLeg).position;
            var kneeL = a.GetBoneTransform(HumanBodyBones.LeftLowerLeg).position; var kneeR = a.GetBoneTransform(HumanBodyBones.RightLowerLeg).position;
            var ankleL = a.GetBoneTransform(HumanBodyBones.LeftFoot).position; var ankleR = a.GetBoneTransform(HumanBodyBones.RightFoot).position;
            if (s.Probe.Counts(state, "Kb")) Add(s.Probe, state, "Kb", Mathf.Max(Vector3.Angle(kneeL - hipL, ankleL - kneeL), Vector3.Angle(kneeR - hipR, ankleR - kneeR)));
            if (v?.Fighter == null) return;
            if (v.Fighter.InHand && v.Fighter.MainError >= 0f) Add(s.Probe, state, "WG1", v.Fighter.MainError * 100f);
            if (v.Fighter.OffError >= 0f) Add(s.Probe, state, "WG2", v.Fighter.OffError * 100f);
            if (v.Fighter.ButtError >= 0f)
            {
                if (!StockDiag.TryGetValue((s.Probe.Person, state), out var sd)) StockDiag[(s.Probe.Person, state)] = sd = new List<float>();
                sd.Add(v.Fighter.ButtError * 100f);
            }
        }

        /// <summary>A gate person as a fight's unit, holding <paramref name="item"/> (null: fists).</summary>
        private static BattleUnit GateUnit(string id, string item)
        {
            var inv = Inv.Empty();
            if (item != null) { Inv.AddItem(inv, Inv.MakeItem(item)); Inv.Equip(inv, 0); }
            var u = new BattleUnit { C = new Combatant { Id = id, Name = id, Team = "gate", Sheet = Sheet.Empty(id), Inv = inv, Ap = 8, Morale = 60 } };
            u.Place(0, 0);
            return u;
        }

        private static bool Female(string id) { var p = RbPeople.Of(id); return p != null ? !p.Male : id.Contains("Female"); }

        /// <summary>The gate's verdict where the lock reads it (docs/qa/gates/motion_gate.json; tools/qa/people_gate.mjs, run by
        /// npm run check and CI): while it is red nothing with a person in it goes to the owner (docs/PEOPLE_MOTION.md §1.8).</summary>
        private static void Verdict(string report, int measures, List<string> fails, int people, int cast, List<string> oldC1 = null)
        {
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "qa", "gates", "motion_gate.json"));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string lastGreen = null;
            try { if (File.Exists(path)) lastGreen = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(path)).Value<string>("lastGreen"); } catch (System.Exception) { }
            var now = System.DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
            var green = fails.Count == 0;
            static Dictionary<string, int> Keys(IEnumerable<string> of) => of.Select(MeasureKey).GroupBy(m => m).OrderBy(g => g.Key, System.StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count());
            var verdict = new Dictionary<string, object>
            {
                ["date"] = now, ["set"] = report, ["people"] = InputsHash("people"), ["measures"] = InputsHash("measures"),
                ["bodies"] = people, ["cast"] = cast, ["green"] = green, ["cells"] = measures, ["failures"] = fails.Count,
                // each measure's failures (the lock holds every later verdict to no more of any); the fight's states
                // (docs/PEOPLE_MOTION.md §2.7) count as measures of their own, "<measure> combat:<set>", so a fight's
                // limits and the standing and walking states' are each held to themselves
                ["byMeasure"] = fails.Select(MeasureKey).GroupBy(m => m).OrderBy(g => g.Key, System.StringComparer.Ordinal)
                    .ToDictionary(g => g.Key, g => g.Count()),
                ["lastGreen"] = green ? now : lastGreen, ["failing"] = fails.OrderBy(f => f.Contains(" combat:") ? 1 : 0).Take(80).ToList(),
                // each man's build past the median (cm; docs/qa/motion_calibration.md §9): his A1 limit standing is 20 + 0.37·e
                ["buildCm"] = BuildCm.Where(kv => kv.Value > 0f).OrderBy(kv => kv.Key, System.StringComparer.Ordinal).ToDictionary(kv => kv.Key, kv => (float)System.Math.Round(kv.Value, 2)),
                // each man's base's baked top and its allowance a side (cm; docs/qa/gates/motion_build_tops.json)
                ["buildTop"] = BuildTop.OrderBy(kv => kv.Key, System.StringComparer.Ordinal).ToDictionary(kv => kv.Key, kv => kv.Value),
                // a remeasured measure's reading before (motion_gate_inputs.json remeasured: C1, Q7 and Q8), its failing cells keyed as
                // byMeasure: never judged as a cell; the ratchet holds the open waivers on its keys to it (tools/qa/gate_ratchet.mjs)
                ["oldReadings"] = new Dictionary<string, object>
                {
                    ["C1"] = Keys((oldC1 ?? new List<string>()).Where(f => MeasureKey(f).Split(' ')[0] == "C1")),
                    // (2026-12-26: a step's frames in a fight, the frames between two moves and the blow's elbow read as they were until then:
                    // every failing key but C1's, which this did not touch)
                    ["2026-12-26"] = Keys((oldC1 ?? new List<string>()).Where(f => MeasureKey(f).Split(' ')[0] != "C1")),
                },
            };
            File.WriteAllText(path, JsonConvert.SerializeObject(verdict, Formatting.Indented));
        }

        /// <summary>A failure's key in the verdict's byMeasure: its measure, and for a fight's state its set
        /// ("C1 combat:guard"); a failure reads "&lt;person&gt; &lt;state&gt; &lt;measure&gt;: ...".</summary>
        public static string MeasureKey(string fail)
        {
            var head = fail.Substring(0, Mathf.Max(0, fail.IndexOf(": "))).Split(' ');
            var fight = head.FirstOrDefault(t => t.StartsWith("combat:"));
            return fight == null ? head.Last() : $"{head.Last()} {string.Join(":", fight.Split(':').Take(2))}";
        }

        /// <summary>What the verdict was measured on (docs/qa/gates/motion_gate_inputs.json, as tools/qa/people_gate.mjs
        /// hashes it): SHA-256 over each file's path and the SHA-256 of its bytes, in path order. A verdict whose hashes are
        /// not the tree's is stale and counts as red.</summary>
        public static string InputsHash(string key)
        {
            var root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            var spec = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Path.Combine(root, "docs", "qa", "gates", "motion_gate_inputs.json")));
            var files = new SortedSet<string>(System.StringComparer.Ordinal);
            foreach (var pattern in spec[key].Select(t => (string)t))
            {
                var paths = new List<string> { root };
                var segs = pattern.Split('/');
                for (var i = 0; i < segs.Length; i++)
                {
                    var last = i == segs.Length - 1;
                    var re = new System.Text.RegularExpressions.Regex("^" + System.Text.RegularExpressions.Regex.Escape(segs[i]).Replace("\\*", "[^/]*") + "$");
                    var next = new List<string>();
                    foreach (var p in paths)
                    {
                        if (!Directory.Exists(p)) continue;
                        var names = (last ? Directory.GetFiles(p) : Directory.GetDirectories(p)).Select(Path.GetFileName).OrderBy(n => n, System.StringComparer.Ordinal);
                        foreach (var n in names) if (re.IsMatch(n)) next.Add(Path.Combine(p, n));
                    }
                    paths = next;
                }
                foreach (var f in paths) files.Add(Path.GetRelativePath(root, f).Replace('\\', '/'));
            }
            using var sha = System.Security.Cryptography.SHA256.Create();
            var sb = new StringBuilder();
            foreach (var rel in files)
            {
                var h = sha.ComputeHash(File.ReadAllBytes(Path.Combine(root, rel)));
                sb.Append(rel).Append('\n').Append(System.BitConverter.ToString(h).Replace("-", "").ToLowerInvariant()).Append('\n');
            }
            return System.BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()))).Replace("-", "").ToLowerInvariant();
        }

        /// <summary>A gesture is still playing on the gesture layer.</summary>
        private static bool Playing(Animator a)
        {
            var layer = a.GetLayerIndex(Ambient.GestureLayer);
            if (layer < 0) return false;
            return a.IsInTransition(layer) || !a.GetCurrentAnimatorStateInfo(layer).IsName("none") || a.GetLayerWeight(layer) > 0.05f;
        }

        private static void Add(MotionProbe probe, string state, string measure, float value)
        {
            if (!probe.Samples.TryGetValue(state, out var m)) probe.Samples[state] = m = new Dictionary<string, List<float>>();
            if (!m.TryGetValue(measure, out var l)) m[measure] = l = new List<float>();
            l.Add(value);
            probe.NoteShown(state, measure, l);
        }

        /// <summary>Each measure's worst person and state, and every failure.</summary>
        private static string Markdown(List<Dictionary<string, object>> table)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Motion and posture gate (docs/PEOPLE_MOTION.md)");
            sb.AppendLine();
            sb.AppendLine($"{table.Count} measures; {table.Count(r => !(bool)r["pass"])} past their limits.");
            sb.AppendLine();
            sb.AppendLine("| Measure | Worst person | State | p2 | p50 | p98 | min | max | mean | Pass |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|");
            foreach (var g in table.GroupBy(r => (string)r["measure"]).OrderBy(g => g.Key))
            {
                var worst = g.OrderBy(r => (bool)r["pass"]).ThenByDescending(r => System.Convert.ToSingle(r["p98"])).First();
                sb.AppendLine($"| {g.Key} | {worst["person"]} | {worst["state"]} | {worst["p2"]:0.0} | {worst["p50"]:0.0} | {worst["p98"]:0.0} | {worst["min"]:0.0} | {worst["max"]:0.0} | {worst["mean"]:0.00} | {(g.All(r => (bool)r["pass"]) ? "yes" : $"**no** ({g.Count(r => !(bool)r["pass"])})")} |");
            }
            sb.AppendLine();
            sb.AppendLine("## Failures");
            foreach (var r in table.Where(r => !(bool)r["pass"]))
                sb.AppendLine($"- {r["person"]} · {r["state"]} · {r["measure"]}: {r["why"]}");
            return sb.ToString();
        }
    }
}
