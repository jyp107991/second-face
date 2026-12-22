// TEMP throw5 (m3feet, 2026-12-22; branch wip/pick-throw5 only, never for main), on the foot pick's machinery. It writes no verdict.
// Throw5_1.._8   the whole cast (the verdict's own chunks of ten), throws only, with the long gun, the pistol, the machete, bare hands and the
//                two-handed club, three trees in one launch:
//   t0  batch 2 as it lands (the women's throw throw_full_f_cmu, everyone's at rate 1.0)
//   t1  the women's throw throw_full_b_f_cmu (CMU 141_11), rate 1.0: patch 20
//   t2  t1 with the throw state at rate 1.3 for both sexes: patches 20 and 21
#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core.Combat;
using SecondFace.Game.World;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace SecondFace.Tests
{
    public partial class HumanMotionGateTests
    {
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator Throw5_1() => Pick3Run(1, "t0", "t1", "t2");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator Throw5_2() => Pick3Run(2, "t0", "t1", "t2");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator Throw5_3() => Pick3Run(3, "t0", "t1", "t2");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator Throw5_4() => Pick3Run(4, "t0", "t1", "t2");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator Throw5_5() => Pick3Run(5, "t0", "t1", "t2");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator Throw5_6() => Pick3Run(6, "t0", "t1", "t2");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator Throw5_7() => Pick3Run(7, "t0", "t1", "t2");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator Throw5_8() => Pick3Run(8, "t0", "t1", "t2");

        /// <summary>The weapons a throw is played with: every one the gate's fight carries (one throw state, whatever is held).</summary>
        private static readonly (string Item, string Arms)[] Throw5Visits = { ("w_carbine556", "rifle"), ("w_pistol9", "pistol"), ("w_machete", "melee"), (null, "unarmed"), ("w_sledge", "club2") };
    }

    public sealed partial class Pick3Tree
    {
        public const string ThrowOld = "throw_full_f_cmu", ThrowNew = "throw_full_b_f_cmu", RateCtl = "Assets/SecondFace/Combat/Pick3/Locomotion_throw13.controller";
        public const float ThrowRate = 1.3f;
        /// <summary>The trees that play the throws alone.</summary>
        public bool Throws => Name.StartsWith("t");

        /// <summary>The people's controller with the throw's two states at 1.3 (a copy: patch 21 as the layers' build makes it, st.speed = the state's Speed).</summary>
        public static JObject MakeRate()
        {
            var src = AssetDatabase.GetAssetPath(AssetDatabase.LoadAssetAtPath<WorldAssets>("Assets/SecondFace/World/WorldAssets.asset").Locomotion);
            AssetDatabase.DeleteAsset(RateCtl); Assert.That(AssetDatabase.CopyAsset(src, RateCtl), Is.True, src + " copied");
            static AnimatorState[] Of(string path) => AssetDatabase.LoadAssetAtPath<AnimatorController>(path).layers.Single(l => l.name == CombatMotion.FullLayer).stateMachine.states.Select(s => s.state).Where(s => s.name is "throw" or "throw_f").OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
            var on = Of(RateCtl); Assert.That(on.Select(s => $"{s.name} {s.speed}"), Is.EqualTo(new[] { "throw 1", "throw_f 1" }), RateCtl);
            foreach (var s in on) { s.speed = ThrowRate; EditorUtility.SetDirty(s); }
            AssetDatabase.SaveAssets();
            string Say(string path) => string.Join(", ", Of(path).Select(s => FormattableString.Invariant($"{s.name} {s.motion.name} {s.speed:0.00} x {(s.speedParameterActive ? s.speedParameter : "-")}")));
            return new JObject { ["copy"] = Say(RateCtl), ["people"] = Say(src) };
        }

        /// <summary>The table's throw state as this tree has it (patch 20's clip, patch 21's speed), and the controller it plays.</summary>
        private RuntimeAnimatorController ThrowOn(RuntimeAnimatorController real)
        {
            var st = CombatMotion.State("throw");
            st.ClipF = On.Contains("throw_f") ? ThrowNew : ThrowOld; st.Speed = On.Contains("throw_rate") ? ThrowRate : 1f;
            if (On.Contains("throw_f")) { Assert.That(_throwRow, Is.Not.Null, "the new throw's root path, measured"); Table()[ThrowNew + "|throw"] = _throwRow; } else Table().Remove(ThrowNew + "|throw");
            if (!On.Contains("throw_rate")) return real;
            var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(RateCtl); Assert.That(c, Is.Not.Null, RateCtl); return c;
        }
        private string ThrowSaid()
        {
            var st = CombatMotion.State("throw");
            return FormattableString.Invariant($"throw: women {st.ClipFor(true)}, men {st.ClipFor(false)}, rate {st.Speed:0.00}, women's length {_set.Length("throw", true):0.0000} s, release {_set.Beat("throw", true, "release"):0.0000}, applied path {AppliedSteps.TryGet(st.ClipFor(true), "throw", out _)}");
        }
        private static void ThrowOff() { var st = CombatMotion.State("throw"); st.ClipF = ThrowOld; st.Speed = 1f; Table().Remove(ThrowNew + "|throw"); }

        private static AppliedSteps.Step _throwRow;
        /// <summary>The new throw's root path, measured as <see cref="MeasurePath"/> does; today's is measured beside it and must give its compiled row.</summary>
        public static IEnumerator MeasureThrow()
        {
            if (_throwRow != null) yield break;
            var keep = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 60f;
            yield return null; yield return null;
            var st = CombatMotion.State("throw"); AppliedSteps.TryGet(ThrowOld, "throw", out var compiled);
            foreach (var name in new[] { ThrowOld, ThrowNew })
            {
                var path = Motion + name + ".fbx"; var clip = ClipAt(path);
                var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path), Vector3.zero, Quaternion.identity);
                var a = go.GetComponent<Animator>(); if (a == null) a = go.AddComponent<Animator>();
                a.avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().First(); a.runtimeAnimatorController = null; a.applyRootMotion = true; a.cullingMode = AnimatorCullingMode.AlwaysAnimate; a.enabled = true; a.Rebind();
                var mv = go.AddComponent<Mover>(); mv.A = a;
                var g = PlayableGraph.Create("throw5 path"); g.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
                var o = AnimationPlayableOutput.Create(g, "o", a);
                var cp = AnimationClipPlayable.Create(g, clip); cp.SetApplyFootIK(false); cp.SetSpeed(1f); cp.SetTime(0f); cp.SetDuration(clip.length);
                o.SetSourcePlayable(cp); mv.Cp = cp; g.Play();
                yield return null;
                mv.On = true;
                for (int i = 0, n = Mathf.CeilToInt(clip.length * 60f) + 1; i < n; i++) yield return null;
                mv.On = false;
                float t0 = st.From * clip.length, t1 = st.Cut * clip.length;
                var f = mv.Frames.Where(x => x.T >= t0 - 1e-4f && x.T <= t1 + 1e-4f).ToList();
                var end = 1; while (end < f.Count && f[end].T > f[end - 1].T + 1e-5f) end++;
                if (end < f.Count) f.RemoveRange(end, f.Count - end);
                var xs = f.Select(x => (float)Math.Round(x.Root.x - f[0].Root.x, 5)).ToArray(); var zs = f.Select(x => (float)Math.Round(x.Root.z - f[0].Root.z, 5)).ToArray();
                var row = new AppliedSteps.Step(name, "throw", Math.Round(a.humanScale, 4), Math.Round(st.From, 3), Math.Round(st.Cut, 3), Math.Round(f[0].T / clip.length, 6), Math.Round(1.0 / 60.0 / clip.length, 8), xs, zs, null);
                g.Destroy(); Object.DestroyImmediate(go);
                var worst = 0.0;
                if (name == ThrowOld) for (var i = 0; i < Math.Min(row.Frames, compiled.Frames); i++) { var (x, z, _) = row.Sample(i); var (cx, cz, _) = compiled.Sample(i); worst = Math.Max(worst, Math.Max(Math.Abs(x - cx), Math.Abs(z - cz))); }
                Debug.Log(FormattableString.Invariant($"TEMP pick3: path of {path}: {row.Frames} frames, humanScale {row.HumanScale}, end x {row.X:0.00000} z {row.Z:0.00000}") + (name == ThrowOld ? FormattableString.Invariant($"; the compiled row {compiled.Frames} frames, {compiled.HumanScale}; largest difference {worst:0.00000} m") : ""));
                if (name == ThrowOld) Out("throw5_path_control.json", JsonConvert.SerializeObject(new { frames = row.Frames, compiled = compiled.Frames, worst_m = worst }));
                else { _throwRow = row; Out("throw5_path.json", JsonConvert.SerializeObject(new { key = name + "|throw", humanScale = row.HumanScale, from = row.From, cut = row.Cut, t0 = row.T0, dt = row.Dt, n = row.Frames, x = xs, z = zs })); }
                yield return null;
            }
            Time.captureDeltaTime = keep;
        }
    }
}
#endif
