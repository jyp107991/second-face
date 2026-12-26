// TEMP throw9 (branch wip/pick-throw9 only, never for main). It writes no verdict.
// ThrowTrace  twelve women through the gate's own long gun visit and a throw with the two-handed club, the skin read in EVERY frame of a throw (the gate reads
//             every seventh): unity/test-results/throw9/frames.csv, a row a frame: how deep an arm lies in the body, which, where, and what the fighter was doing
#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using SecondFace.Game.Fighting;
using UnityEngine;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    public partial class HumanMotionGateTests
    {
        internal static StreamWriter Throw9;
        private static readonly string[] Throw9People = { "Business_Female_01", "Business_Female_02", "Business_Female_03", "Construction_Female_01", "Female_Adult_01", "Female_Adult_05",
            "Female_Adult_09", "Female_Adult_12", "Female_Adult_14", "Medical_Female_01", "Medical_Female_02", "Medical_Female_03", "rel_FA06k",
            "Male_Adult_14" };   // (a man among them, as in every ten of the gate: his throw is the longer, and the state lasts till he is done, so it holds the women's way back to the rifle, 35 frames of it. Without one the first trace ended before it)

        [UnityTest, Timeout(7200000)]
        public IEnumerator ThrowTrace()
        {
            LogAssert.ignoreFailingMessages = true;
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results", "throw9")); Directory.CreateDirectory(dir);
            var rows = 0;
            using (var w = new StreamWriter(Path.Combine(dir, "frames.csv")))
            {
                w.WriteLine("arm,person,state,frame,t,current,u,next,trans,fullW,armsW,holdW,offW,inHand,depth,handLx,handLy,handLz,elbowLx,elbowLy,elbowLz,handRx,handRy,handRz,elbowRx,elbowRy,elbowRz,where");
                Throw9 = w; Throw9Trace.Began.Clear();
                MotionProbe.EveryFrameOf = "combat:throw";
                MotionProbe.Frame9 = (p, depth, where) => { if (p.State != null && p.State.StartsWith("combat:throw") && p.TryGetComponent<Throw9Trace>(out var t)) { t.Row(depth, where); rows++; } };
                try
                {
                    // A as the batch stands; C with the arm of a hold on its way pushed out of the body (ArmClearance.ClearTheWay)
                    foreach (var arm in new[] { "A", "C" })
                    {
                        for (var i = 0; i < 60 && Time.frameCount % 60 != 0; i++) yield return null;
                        UnityEngine.Random.InitState(20261226);
                        Throw9Trace.Arm = arm; Throw9Trace.Began.Clear(); SecondFace.Game.People.ArmClearance.ClearTheWay = arm == "C";
                        var inner = Fixed(Gate(Throw9People, "throw9_" + arm, captures: false, assert: false)); while (inner.MoveNext()) yield return inner.Current;
                        w.Flush();
                    }
                }
                finally { Throw9 = null; MotionProbe.EveryFrameOf = null; MotionProbe.Frame9 = null; SecondFace.Game.People.ArmClearance.ClearTheWay = false; }
            }
            Assert.That(rows, Is.GreaterThan(Throw9People.Length * 600), "TEMP throw9: the throws' frames");
        }
    }

    public sealed class Throw9Trace : MonoBehaviour
    {
        public static readonly Dictionary<(string, string), int> Began = new(); public static string Arm = "A";
        public StreamWriter Out; public MotionProbe Probe; public Animator A;
        private Fighter _f; private const BindingFlags Np = BindingFlags.Instance | BindingFlags.NonPublic;
        private static float F(Fighter f, string n) => (float)typeof(Fighter).GetField(n, Np).GetValue(f);

        public void Row(float depth, string where)
        {
            if (_f == null) _f = GetComponentInParent<Fighter>() ?? GetComponentInChildren<Fighter>();
            if (_f == null) return;
            var key = (Probe.Person, Probe.State); if (!Began.TryGetValue(key, out var at)) Began[key] = at = Time.frameCount;
            var layer = (int)typeof(Fighter).GetField("_full", Np).GetValue(_f);
            var s = layer >= 0 ? A.GetCurrentAnimatorStateInfo(layer) : default; var tr = layer >= 0 && A.IsInTransition(layer);
            var hips = A.GetBoneTransform(HumanBodyBones.Hips).position; var inv = Quaternion.Inverse(transform.rotation);
            string P(HumanBodyBones b) { var p = inv * (A.GetBoneTransform(b).position - hips) * 100f; return FormattableString.Invariant($"{p.x:0.0},{p.y:0.0},{p.z:0.0}"); }
            Out.WriteLine(FormattableString.Invariant($"{Arm},{Probe.Person},{Probe.State},{Time.frameCount},{(Time.frameCount - at) / 60f:0.000},{_f.Current},{(layer >= 0 ? s.normalizedTime : -1f):0.0000},{(tr ? A.GetNextAnimatorStateInfo(layer).normalizedTime : -1f):0.0000},{(tr ? A.GetAnimatorTransitionInfo(layer).normalizedTime : -1f):0.000},{_f.FullWeight:0.000},{_f.ArmsWeight:0.000},{F(_f, "_holdW"):0.000},{F(_f, "_offW"):0.000},{(_f.InHand ? 1 : 0)},{depth:0.00},")
                + P(HumanBodyBones.LeftHand) + "," + P(HumanBodyBones.LeftLowerArm) + "," + P(HumanBodyBones.RightHand) + "," + P(HumanBodyBones.RightLowerArm) + "," + (where == null || depth < 0.3f ? "" : where.Substring(0, Math.Min(60, where.Length)).Replace(',', ' ')));
        }
    }
}
#endif
