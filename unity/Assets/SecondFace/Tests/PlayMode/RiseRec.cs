using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using SecondFace.Game.People;
using UnityEngine;

namespace SecondFace.Tests
{
    /// <summary>TEMP get-up record 7 (docs/qa/picks/getup7.txt; never to land): where the arms' and legs' joints are at six points of a frame while a body gets up, so that whoever moves one is named:
    /// 0 as the animator wrote them, 1 after the feet's planting, 2 after the lying pose's going over (Ragdoll), 3 after the arms' clearance, 4 after the pass over the ground, 5 as drawn.</summary>
    internal sealed class RiseRec
    {
        internal static StreamWriter Log; internal static int Rows;
        private static readonly HumanBodyBones[] Joints = { HumanBodyBones.Hips, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
            HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot };
        internal const int Stages = 6;
        /// <summary>(get-up pick 7) Only the hips and the legs, as the animator wrote them, after the first two rules and as drawn, through the whole getting up.</summary>
        internal static bool Legs;
        private static bool Kept(int stage, int joint) => !Legs || (stage is 0 or 1 or 5 && (joint == 0 || joint >= 7));
        internal static string Head => "arm,person,state,frame,t,blending,turned_l,turned_r," + string.Join(",", Enumerable.Range(0, Stages).SelectMany(k => Joints.Where((_, i) => Kept(k, i)).SelectMany(j => new[] { $"{k}_{j}_x", $"{k}_{j}_y", $"{k}_{j}_z" })));

        private Transform[] _t; private readonly int[] _mm = new int[Stages * 39]; private Ragdoll _rag; private ArmClearance _arms; private Transform _root;
        private string _who; private int _n; private Vector3 _from; private float _since; internal float Left; private readonly StringBuilder _line = new();

        internal static RiseRec Of(Animator a)
        {
            if (a.TryGetComponent<RiseStage0>(out var first)) return first.Rec;
            var r = new RiseRec { _t = Joints.Select(j => a.GetBoneTransform(j)).ToArray(), _rag = a.GetComponent<Ragdoll>(), _arms = a.GetComponent<ArmClearance>(), _root = a.transform };
            a.gameObject.AddComponent<RiseStage0>().Rec = r; a.gameObject.AddComponent<RiseStage1>().Rec = r; a.gameObject.AddComponent<RiseStage2>().Rec = r;
            a.gameObject.AddComponent<RiseStage3>().Rec = r; a.gameObject.AddComponent<RiseStage4>().Rec = r; a.gameObject.AddComponent<RiseStage5>().Rec = r;
            return r;
        }
        internal void Begin(string who) { if (_rag == null) _rag = _root.GetComponent<Ragdoll>(); _who = who; _n = 0; _since = 0f; Left = 9f; }

        internal void Take(int stage)
        {
            if (Log == null || Left <= 0f) return;
            if (_n == 0)
            {
                if (stage != 0 || _rag == null || !_rag.Blending) return;   // (from the first whole frame of the going over)
                _from = _root.position; _n = 1;
            }
            for (var i = 0; i < _t.Length; i++)
            {
                var p = _t[i] != null ? _t[i].position - _from : Vector3.zero; var at = (stage * _t.Length + i) * 3;
                _mm[at] = Mathf.RoundToInt(p.x * 1000f); _mm[at + 1] = Mathf.RoundToInt(p.y * 1000f); _mm[at + 2] = Mathf.RoundToInt(p.z * 1000f);
            }
            if (stage != Stages - 1) return;
            var c = CultureInfo.InvariantCulture; _line.Clear();
            _line.Append(_who).Append(',').Append(_n).Append(',').Append(_since.ToString("0.0000", c)).Append(',').Append(_rag != null && _rag.Blending ? 1 : 0)
                .Append(',').Append((_arms != null ? _arms.PushDeg[0] : 0f).ToString("0.0", c)).Append(',').Append((_arms != null ? _arms.PushDeg[1] : 0f).ToString("0.0", c));
            for (var i = 0; i < _mm.Length; i++) if (Kept(i / 39, i % 39 / 3)) _line.Append(',').Append(_mm[i]);
            Log.WriteLine(_line.ToString()); Rows++; _n++; _since += Time.deltaTime; Left -= Time.deltaTime;
        }
    }

    [DefaultExecutionOrder(-32)] internal sealed class RiseStage0 : MonoBehaviour { internal RiseRec Rec; private void LateUpdate() => Rec?.Take(0); }
    [DefaultExecutionOrder(-19)] internal sealed class RiseStage1 : MonoBehaviour { internal RiseRec Rec; private void LateUpdate() => Rec?.Take(1); }
    [DefaultExecutionOrder(1)] internal sealed class RiseStage2 : MonoBehaviour { internal RiseRec Rec; private void LateUpdate() => Rec?.Take(2); }
    [DefaultExecutionOrder(11)] internal sealed class RiseStage3 : MonoBehaviour { internal RiseRec Rec; private void LateUpdate() => Rec?.Take(3); }
    [DefaultExecutionOrder(13)] internal sealed class RiseStage4 : MonoBehaviour { internal RiseRec Rec; private void LateUpdate() => Rec?.Take(4); }
    [DefaultExecutionOrder(10003)] internal sealed class RiseStage5 : MonoBehaviour { internal RiseRec Rec; private void LateUpdate() => Rec?.Take(5); }
}
