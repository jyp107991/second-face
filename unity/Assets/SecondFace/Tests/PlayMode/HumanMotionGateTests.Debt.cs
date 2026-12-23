// TEMP debt (m4after, 2026-12-23, over m3feet's harness; branch wip/pick-debt only, never for main). It writes no verdict.
// PREREG_DEBTPICK (m4after/debt/pick). The states after the women's new throw; the 25 women, the throws alone; every tree has 24, 27, 34 alone, 41, 42 and the women's new throw.
// td0 batch 3's base: baked, left at 0.97   td1 left at key 93 of 106 (3.10 s), her root applied or baked as the min-residual table reads it in Unity at that cut before any body plays   td2 + 44, every held foot keeps its heading   td3 + the women's club hold
// Debtt_1.._3  the 25 women, the four trees          Debt_look  four women, td0 and td1, pictures through the hand-over
#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core.Combat;
using SecondFace.Game.Fighting;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace SecondFace.Tests
{
    public partial class HumanMotionGateTests
    {
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(DebtSetup))] public IEnumerator Debtt_1() => Pick3Run(1, true, "td0", "td1", "td2", "td3");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(DebtSetup))] public IEnumerator Debtt_2() => Pick3Run(2, true, "td0", "td1", "td2", "td3");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(DebtSetup))] public IEnumerator Debtt_3() => Pick3Run(3, true, "td0", "td1", "td2", "td3");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(DebtSetup))] public IEnumerator Debt_look() => DebtRun("look", new[] { "Business_Female_01", "Construction_Female_01", "Female_Adult_07", "Medical_Female_03" }, "td0", "td1");

        /// <summary>The weapons a throw is played with: every one the gate's fight carries (one throw state, whatever is held).</summary>
        private static readonly (string Item, string Arms)[] DebtVisits = { ("w_carbine556", "rifle"), ("w_pistol9", "pistol"), ("w_machete", "melee"), (null, "unarmed"), ("w_sledge", "club2") };

        /// <summary>Named people through the fight, once a tree, as <see cref="Pick3Run(int, bool, string[])"/>, with pictures.</summary>
        private IEnumerator DebtRun(string part, string[] ids, params string[] trees)
        {
            LogAssert.ignoreFailingMessages = true;
            Pick3Tree.Out($"pick3_people_{part}.json", JsonConvert.SerializeObject(new { chunk = part, cast = ids.Length, people = ids.Select(i => new { id = i, female = Female(i) }) }, Formatting.Indented));
            yield return Pick3Tree.MeasureThrow();
            var done = 0;
            foreach (var t in trees)
            {
                var name = $"motion_gate_pick3_{t}_{part}";
                for (var i = 0; i < 60 && Time.frameCount % 60 != 0; i++) yield return null;
                UnityEngine.Random.InitState(20261222);
                Pick3 = new Pick3Tree(t, LinesOf(t), name) { Look = true };
                Debug.Log($"TEMP pick3: {part} tree {t} lines [{string.Join(",", LinesOf(t))}] begins at frame {Time.frameCount}: {string.Join(", ", ids)}");
                var inner = Fixed(Gate(ids, name, captures: false, assert: false)); var shots = 0;
                try { while (inner.MoveNext()) yield return inner.Current; }
                finally { shots = Pick3.Shots; Pick3.End(); Pick3 = null; }
                foreach (var f in new[] { name + ".json", name + "_c1v.json" }) Pick3Tree.Keep(f);
                if (File.Exists(Path.Combine(Pick3Tree.Dir, name + ".json")) && shots == ids.Length * (Pick3Tree.Marks.Length + 2 * Pick3Tree.After.Length)) done++;
                Debug.Log($"TEMP pick3: {part} tree {t} done at frame {Time.frameCount}; {shots} pictures");
            }
            Assert.That(done, Is.EqualTo(trees.Length), "TEMP debt: the trees done, each with its pictures");
        }
    }

    public sealed partial class Pick3Tree
    {
        public const string ThrowOld = "throw_full_f_cmu", ThrowN = "throw_full_c_f_cmu", ThrowB = "throw_full_cb_f_cmu";   // (one .fbx under two names: its root applied, and baked)
        public const string Sets = "Assets/SecondFace/Combat/Pick3", SetToday = Sets + "/CombatSet_today.asset", SetN = Sets + "/CombatSet_n.asset", SetB = Sets + "/CombatSet_b.asset", CtlCut = Sets + "/Locomotion_hercut.controller";
        /// <summary>Key 93 of the clip's 106: 3.10 s (three decimals, as the path table holds a cut). The first frame at which her hand has risen two frames running with the left foot still off the ground by the clip's record (it lands at key 94); the weapon is back in the hand since 2.52 s.</summary>
        public const float HerCut = 0.877f;
        /// <summary>The form her root is played in when she leaves at her own cut, by the min-residual table read there (null until it is read).</summary>
        public static RootXZ? HerForm;
        /// <summary>The trees that play the throws alone.</summary>
        public bool Throws => Name.StartsWith("t");
        /// <summary>The women's throw of this tree.</summary>
        public string ThrowClip => On.Contains("throw_h") ? HerForm is { } x ? x == RootXZ.Apply ? ThrowN : ThrowB : throw new InvalidOperationException("the form at her own cut was not read") : On.Contains("throw_b") ? ThrowB : ThrowOld;

        /// <summary>The table's throw state as this tree has it (its clip and that clip's applied root path), and the floor rule.</summary>
        private RuntimeAnimatorController ThrowOn(RuntimeAnimatorController real)
        {
            Fighter.FloorRule = On.Contains("floor"); Fighter.AimDown = On.Contains("aim"); Fighter.RoundOn = On.Contains("round"); Fighter.HeelOn = On.Contains("heel"); Fighter.HeadOn = On.Contains("heading");
            CombatMotion.HerGuard = On.Contains("guard"); Fighter.HoldJumps = true; Fighter.HoldRecord = true;
            var st = CombatMotion.State("throw"); st.ClipF = ThrowClip;
            Assert.That(CombatMotion.Clip(ThrowClip).XZ == RootXZ.Apply, Is.EqualTo(ThrowClip != ThrowB), ThrowClip + ": its root"); Assert.That(On.Contains("cut"), Is.EqualTo(On.Contains("throw_h")), "her cut and its form go together");
            if (!On.Contains("cut")) return real;
            if (ThrowClip == ThrowN) { Assert.That(_rows.TryGetValue(ThrowClip, out var row), Is.True, ThrowClip + ": its root path, measured to her cut"); Table()[ThrowClip + "|throw"] = row; }
            st.CutF = HerCut; var c = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CtlCut); Assert.That(c, Is.Not.Null, CtlCut);
            Assert.That(c.animationClips.Select(x => x.name).OrderBy(x => x), Is.EqualTo(real.animationClips.Select(x => x.name).OrderBy(x => x)), "the two controllers' clips");
            return c;
        }
        private static void ThrowOff()
        {
            Fighter.FloorRule = Fighter.AimDown = Fighter.RoundOn = Fighter.HeelOn = Fighter.HeadOn = CombatMotion.HerGuard = Fighter.HoldJumps = Fighter.HoldRecord = false; CombatMotion.State("throw").ClipF = ThrowOld; CombatMotion.State("throw").CutF = 0f;
            Table().Remove(ThrowN + "|throw");
        }

        /// <summary>The facts this tree's clip lands with: its own, and those of every clip its pool record changes (each named in the log).</summary>
        private CombatSet.ClipFacts[] ThrowFacts(CombatSet.ClipFacts[] facts, List<string> said)
        {
            if (ThrowClip == ThrowOld) return facts;
            var b = AssetDatabase.LoadAssetAtPath<CombatSet>(ThrowClip == ThrowB ? SetB : SetN); Assert.That(b, Is.Not.Null, ThrowClip + ": its set");
            Assert.That(b.Clips.Where(c => c.Name != ThrowN && c.Name != ThrowB).Select(c => c.Name), Is.EqualTo(facts.Select(c => c.Name)), "the two sets' clips");
            var made = b.Clips.ToDictionary(c => c.Name);
            for (var i = 0; i < facts.Length; i++)
            {
                var n = facts[i].Name;
                if (n == ThrowOld || Same(facts[i], made[n])) continue;   // (today's throw: no state played it when the new set was baked)
                facts[i] = made[n]; said.Add($"facts of {n} new (throw)");
            }
            return facts.Append(made[ThrowClip]).ToArray();
        }
        private string ThrowSaid()
        {
            var st = CombatMotion.State("throw");
            return FormattableString.Invariant($"throw: women {st.ClipFor(true)}, men {st.ClipFor(false)}, women's length {_set.Length("throw", true):0.0000} s, left at {st.CutFor(true):0.0000} (men {st.CutFor(false):0.0000}), release {_set.Beat("throw", true, "release"):0.0000}, applied path {AppliedSteps.TryGet(st.ClipFor(true), "throw", out _)}, floor rule {Fighter.FloorRule}, aim {Fighter.AimDown}, heel {Fighter.HeelOn}, held heading {Fighter.HeadOn}, her guard {CombatMotion.HerGuard}, hold jumps {Fighter.HoldJumps}");
        }

        /// <summary>The min-residual rule (docs/COMBAT.md, Root motion) read in Unity before any body plays, by RootMotionTableTests' own generator with the throw's row set for
        /// the time of the reading: first batch 3's own case (the baked name, left at 0.97), which must read as it did for the batch (18.2 cm applied, 14.9 baked); then her cut.
        /// The table's files are put back as they were. A control that misses, or no choice at her cut: no body of this launch plays.</summary>
        private static IEnumerator Residual()
        {
            var st = CombatMotion.State("throw"); var cut = st.Cut; var said = new JObject(); HerForm = null; string choice = null;
            var tools = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "tools", "unity", "motion")); var files = new[] { "root_motion_steps.json", "root_motion_paths.json" }.Select(f => Path.Combine(tools, f)).ToArray(); var was = files.Select(File.ReadAllBytes).ToArray();
            try
            {
                foreach (var (what, name, at) in new[] { ("today", ThrowB, cut), ("hers", ThrowN, HerCut) })
                {
                    st.ClipF = name; st.Cut = at;
                    var it = new RootMotionTableTests().WriteTheRootMotionStepTable();
                    while (it.MoveNext()) yield return it.Current;
                    var r = (JObject)JObject.Parse(File.ReadAllText(files[0]))["clips"][name];
                    said[what] = new JObject { ["clip"] = name, ["cut"] = Math.Round(at, 3), ["applied_cm"] = r["residualApply"], ["baked_cm"] = r["residualBake"], ["choice"] = r["choice"], ["enters"] = r["enters"], ["windows"] = r["windows"] };
                    choice = (string)r["choice"];
                }
            }
            finally { st.ClipF = ThrowOld; st.Cut = cut; for (var i = 0; i < files.Length; i++) File.WriteAllBytes(files[i], was[i]); }
            Out("debt_residual.json", said.ToString());
            string S(string k) => FormattableString.Invariant($"{(string)said[k]["clip"]} left at {(double)said[k]["cut"]:0.000}: {(double)said[k]["applied_cm"]:0.0} cm applied, {(double)said[k]["baked_cm"]:0.0} baked, choice {(string)said[k]["choice"]}");
            Debug.Log($"TEMP pick3: residual control {S("today")}; hers {S("hers")}");
            Assert.That(Math.Abs((double)said["today"]["applied_cm"] - 18.2) <= 0.15 && Math.Abs((double)said["today"]["baked_cm"] - 14.9) <= 0.15 && (string)said["today"]["choice"] == "Bake", Is.True, "the residual's control: " + S("today"));
            Assert.That(choice, Is.EqualTo("Apply").Or.EqualTo("Bake"), "her cut's form"); HerForm = choice == "Apply" ? RootXZ.Apply : RootXZ.Bake;
        }

        // ---------------------------------------------------------------------- what each frame also writes: the width the gate read, the fastest joint and the hands' heights
        public MotionProbe Now; private readonly Dictionary<string, (int F, Vector3[] At)> _joints = new(); private readonly Dictionary<string, int> _widths = new();
        public static readonly HumanBodyBones[] Joints = { HumanBodyBones.Hips, HumanBodyBones.Head, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftToes, HumanBodyBones.RightToes };
        private string Extra(string state, Animator a)
        {
            var c = CultureInfo.InvariantCulture; var key = Now.Person + state; string w = "", v = "", b = "";
            _widths.TryGetValue(key, out var n); if (Now.Samples.TryGetValue(state, out var m) && m.TryGetValue("F3w", out var l) && l.Count > n) { w = l[^1].ToString("0.000", c); _widths[key] = l.Count; }
            var at = Joints.Select(j => a.GetBoneTransform(j).position).ToArray();
            if (_joints.TryGetValue(Now.Person, out var o) && o.F == Time.frameCount - 1) { var i = Enumerable.Range(0, at.Length).OrderByDescending(j => (at[j] - o.At[j]).sqrMagnitude).First(); v = ((at[i] - o.At[i]).magnitude * 100f / Time.deltaTime).ToString("0.0", c); b = Joints[i].ToString(); }
            _joints[Now.Person] = (Time.frameCount, at);
            string H(int j) => (a.transform.InverseTransformPoint(at[j]).y * 100f).ToString("0.00", c);
            return "," + w + "," + v + "," + b + "," + H(4) + "," + H(5);
        }

        private static readonly Dictionary<string, AppliedSteps.Step> _rows = new();
        /// <summary>The new throws' root paths, measured as RootMotionTableTests measures the table's (the clip on its own actor, 1/60 s, no foot IK, its root applied; the
        /// window's frames, travel from the first; rounded as the table is); today's is measured beside them and must give its compiled row.</summary>
        public static IEnumerator MeasureThrow()
        {
            if (_rows.Count > 0) { Assert.That(HerForm, Is.Not.Null, "the form at her own cut was not read"); yield break; }
            var read = Residual(); while (read.MoveNext()) yield return read.Current;
            var keep = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 60f;
            yield return null; yield return null;
            var st = CombatMotion.State("throw"); AppliedSteps.TryGet(ThrowOld, "throw", out var compiled);
            foreach (var (name, cutF) in new[] { (ThrowOld, 0f), (ThrowN, HerCut) })
            {
                var path = Motion + name + ".fbx"; var clip = ClipAt(path); Assert.That(clip, Is.Not.Null, path);
                var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path), Vector3.zero, Quaternion.identity);
                var a = go.GetComponent<Animator>(); if (a == null) a = go.AddComponent<Animator>();
                a.avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().First(); a.runtimeAnimatorController = null; a.applyRootMotion = true; a.cullingMode = AnimatorCullingMode.AlwaysAnimate; a.enabled = true; a.Rebind();
                var mv = go.AddComponent<Mover>(); mv.A = a;
                var g = PlayableGraph.Create("debt path"); g.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
                var o = AnimationPlayableOutput.Create(g, "o", a);
                var cp = AnimationClipPlayable.Create(g, clip); cp.SetApplyFootIK(false); cp.SetSpeed(1f); cp.SetTime(0f); cp.SetDuration(clip.length);
                o.SetSourcePlayable(cp); mv.Cp = cp; g.Play();
                yield return null;
                mv.On = true;
                for (int i = 0, n = Mathf.CeilToInt(clip.length * 60f) + 1; i < n; i++) yield return null;
                mv.On = false;
                float t0 = st.From * clip.length, t1 = (cutF > 0f ? cutF : st.Cut) * clip.length;
                var f = mv.Frames.Where(x => x.T >= t0 - 1e-4f && x.T <= t1 + 1e-4f).ToList();
                var end = 1; while (end < f.Count && f[end].T > f[end - 1].T + 1e-5f) end++;
                if (end < f.Count) f.RemoveRange(end, f.Count - end);
                var xs = f.Select(x => (float)Math.Round(x.Root.x - f[0].Root.x, 5)).ToArray(); var zs = f.Select(x => (float)Math.Round(x.Root.z - f[0].Root.z, 5)).ToArray();
                var row = new AppliedSteps.Step(name, "throw", Math.Round(a.humanScale, 4), Math.Round(st.From, 3), Math.Round(cutF > 0f ? cutF : st.Cut, 3), Math.Round(f[0].T / clip.length, 6), Math.Round(1.0 / 60.0 / clip.length, 8), xs, zs, null);
                g.Destroy(); Object.DestroyImmediate(go);
                Debug.Log(FormattableString.Invariant($"TEMP pick3: path of {path}: {row.Frames} frames, humanScale {row.HumanScale}, end x {row.X:0.00000} z {row.Z:0.00000}"));
                if (name == ThrowOld)
                {
                    var worst = 0.0;
                    for (var i = 0; i < Math.Min(row.Frames, compiled.Frames); i++) { var (x, z, _) = row.Sample(i); var (cx, cz, _) = compiled.Sample(i); worst = Math.Max(worst, Math.Max(Math.Abs(x - cx), Math.Abs(z - cz))); }
                    Out("debt_path_control.json", JsonConvert.SerializeObject(new { frames = row.Frames, compiled = compiled.Frames, worst_m = worst }));
                }
                else { _rows[name] = row; Out($"debt_path_{name}.json", JsonConvert.SerializeObject(new { key = name + "|throw", humanScale = row.HumanScale, from = row.From, cut = row.Cut, t0 = row.T0, dt = row.Dt, n = row.Frames, x = xs, z = zs })); }
                yield return null;
            }
            Time.captureDeltaTime = keep;
        }

        // ---------------------------------------------------------------------- where the floor rule acts, in every state of the fight, with the rule on and off
        private sealed class Under { public int N, Seen; public float Most, Sum; public string At; }
        private readonly Dictionary<(string Person, string State, bool Measured, bool Left), Under> _under = new();
        /// <summary>One person's frame: how far under its ground each lifted foot's sole stood before the feet pass.</summary>
        public void Floor(string person, string state, bool measured, Fighter f)
        {
            if (f == null || f.FloorAt != Time.frameCount) return;
            for (var s = 0; s < 2; s++)
            {
                var by = s == 0 ? f.FloorBy.x : f.FloorBy.y; var k = (person, state, measured, s == 0);
                if (!_under.TryGetValue(k, out var u)) _under[k] = u = new Under();
                u.Seen++;
                if (by <= 0f) continue;
                u.N++; u.Sum += by; if (by > u.Most) { u.Most = by; u.At = f.Current + "@" + Time.frameCount; }
            }
        }
        // ---------------------------------------------------------------------- form B: where the weapon on its way is, in the body's own frame (cm), and how far from its sling and the palm
        public static readonly float[] GunMarks = { 0.2f, 0.45f, 0.7f, 0.95f }; public static bool HasRound(string tree) => tree is "t5" or "r5";
        private readonly StringBuilder _gun = new("person,state,f,dt,u,x,y,z,from_cm,to_cm\n");
        public void Gun(string person, string state, Fighter f, Animator a)
        {
            if (f == null || f.RoundAt != Time.frameCount) return;
            var c = CultureInfo.InvariantCulture; var p = a.transform.InverseTransformPoint(f.RoundPlace) * 100f; string N(float v) => v.ToString("0.00", c);
            _gun.Append(person).Append(',').Append(state).Append(',').Append(Time.frameCount).Append(',').Append(Time.deltaTime.ToString("0.0000", c)).Append(',').Append(f.RoundU.ToString("0.0000", c)).Append(',').Append(N(p.x)).Append(',').Append(N(p.y)).Append(',').Append(N(p.z)).Append(',').Append(N(f.RoundOff.x * 100f)).Append(',').Append(N(f.RoundOff.y * 100f)).Append('\n');
            if (Look && state is "combat:throw:rifle_2" or "combat:ready:rifle_thrown")
                for (var i = GunMarks.Length - 1; i >= 0; i--) if (f.RoundU >= GunMarks[i]) { if (Look && f.RoundU < GunMarks[i] + 0.05f) Shoot($"{person}_9_gun_{i + 1}", person + "gun" + i, f.RoundU, a); break; }
        }
        private void FloorOut()
        {
            using (var g = File.Create(Path.Combine(Dir, _file + "_gun.csv.gz"))) using (var y = new GZipStream(g, CompressionMode.Compress)) { var gb = Encoding.UTF8.GetBytes(_gun.ToString()); y.Write(gb, 0, gb.Length); }
            var c = CultureInfo.InvariantCulture; var sb = new StringBuilder("person,state,measured,foot,frames,under,most_cm,mean_cm,at\n");
            foreach (var kv in _under.OrderBy(x => x.Key.Person, StringComparer.Ordinal).ThenBy(x => x.Key.State, StringComparer.Ordinal))
                if (kv.Value.N > 0) sb.Append(kv.Key.Person).Append(',').Append(kv.Key.State).Append(kv.Key.Measured ? ",1," : ",0,").Append(kv.Key.Left ? "L," : "R,").Append(kv.Value.Seen).Append(',').Append(kv.Value.N).Append(',').Append((kv.Value.Most * 100f).ToString("0.00", c)).Append(',').Append((kv.Value.Sum / kv.Value.N * 100f).ToString("0.00", c)).Append(',').Append(kv.Value.At).Append('\n');
            using (var o = File.Create(Path.Combine(Dir, _file + "_floor.csv.gz"))) using (var z = new GZipStream(o, CompressionMode.Compress)) { var by = Encoding.UTF8.GetBytes(sb.ToString()); z.Write(by, 0, by.Length); }
            if (_cam != null) { Object.Destroy(_cam.gameObject); _rt.Release(); Object.Destroy(_rt); Object.Destroy(_tex); _cam = null; }
        }

        // ---------------------------------------------------------------------- the club's hold, every frame it is in her hands, and C1 on the frames the gate reads it
        private readonly StringBuilder _hold = new("person,state,measured,f,current,t,fade,hips,k,asked_across,reach_cm,reach_deg,lag_cm,lag_deg,x,y,z,c1\n");
        private readonly Dictionary<string, int> _c1n = new(), _clubFrames = new();
        public static readonly string[] ClubMarks = { "1_ready", "2_down_25", "3_down_50", "4_down_75", "5_held", "6_up_35", "7_up_70", "8_stood" };
        public void Hold(MotionProbe p, Fighter f, Animator a, int layer)
        {
            if (f == null || !f.InHand || f.Held.Arms != Arms.Club2 || p.State == null) return;
            var measured = p.Kind != null; string c1 = ""; var c = CultureInfo.InvariantCulture; string N(float v, string w = "0.00") => v.ToString(w, c);
            var key = p.Person + p.State; _c1n.TryGetValue(key, out var n);
            if (measured && p.Samples.TryGetValue(p.State, out var m) && m.TryGetValue("C1", out var l) && l.Count > n) { c1 = N(l[^1]); _c1n[key] = l.Count; }
            var fade = a.IsInTransition(layer); var t = (fade ? a.GetNextAnimatorStateInfo(layer) : a.GetCurrentAnimatorStateInfo(layer)).normalizedTime;
            var on = f.HoldAt == Time.frameCount; var q = f.HoldAsked; var way = CombatMotion.ClubReadyF.Grip.X - CombatMotion.ClubReady.Grip.X;
            _hold.Append(p.Person).Append(',').Append(p.State).Append(measured ? ",1," : ",0,").Append(Time.frameCount).Append(',').Append(f.Current).Append(',').Append(N(t, "0.0000")).Append(fade ? ",1," : ",0,");
            if (!on) _hold.Append(",,,,,,,,,,");
            else _hold.Append(N(f.HoldHips, "0.0000")).Append(',').Append(N((float)((q.Grip.X - CombatMotion.ClubReady.Grip.X) / way), "0.0000")).Append(',').Append(N((float)q.Across)).Append(',')
                .Append(N((f.HoldReachedAt - f.HoldAskedAt).magnitude * 100f, "0.000")).Append(',').Append(N((float)CombatMotion.HoldApart(q, f.HoldReached))).Append(',')
                .Append(N((f.HoldLaidAt - f.HoldReachedAt).magnitude * 100f, "0.000")).Append(',').Append(N((float)CombatMotion.HoldApart(f.HoldReached, f.HoldLaid))).Append(',')
                .Append(N(f.HoldLaidAt.x * 100f)).Append(',').Append(N(f.HoldLaidAt.y * 100f)).Append(',').Append(N(f.HoldLaidAt.z * 100f)).Append(',');
            _hold.Append(c1).Append('\n');
        }
        private void HoldOut() => Gz("_hold.csv.gz", _hold.ToString());
        private void ClubPicture(MotionProbe p, string current, float t, bool fade, Animator a)
        {
            var key = p.Person + p.State + current; _clubFrames.TryGetValue(key, out var n); if (!fade) _clubFrames[key] = n + 1;
            var mark = -1;
            if (p.State == "combat:ready:club2") { if (n == 30) mark = 0; }
            else if (p.State == "combat:crouch:club2") mark = current == "cover_down" ? t >= 0.75f ? 3 : t >= 0.5f ? 2 : t >= 0.25f ? 1 : -1 : -1;
            else if (p.State == "combat:cover_up:club2") mark = current == "cover_hold_long" ? n == 8 ? 4 : -1 : current == "cover_rise_long" ? t >= 0.7f ? 6 : t >= 0.35f ? 5 : -1 : current == "club2_idle" && n == 10 ? 7 : -1;
            if (mark >= 0) Shoot($"{p.Person}_{ClubMarks[mark]}", p.Person + ClubMarks[mark], t, a);
        }

        // ---------------------------------------------------------------------- the pictures (Debt_look): three side by side. Left: the game's own camera at its nearest
        // (OrbitRig.MinDistance, 50 degrees down) from the front right, 1.8 m round the person; middle: the whole body from her side, level; right: her feet from the same side,
        // level, 0.8 m across. The last two are for judging the feet, not views the game shows. Drawn after the last pass of the frame; nothing here is read by the fight.
        public bool Look; public int Shots; public static readonly (float T, string Name)[] Marks = { (0.07f, "1_stands"), (0.25f, "2_steps"), (0.46f, "3_windup"), (0.52f, "4_release"), (0.70f, "5_through"), (0.79f, "6_lowest_before"), (0.863f, "7_last_before_her_cut") };
        public static readonly int[] After = { 2, 6, 12, 18, 30, 48 }; private readonly Dictionary<string, int> _since = new(); private readonly HashSet<string> _shot = new(); private Camera _cam; private RenderTexture _rt; private Texture2D _tex;
        public void Picture(string person, string state, string current, float t, bool fade, Animator a)
        {
            string name = null;
            if (state == "combat:throw:rifle_2" && current == "throw" && !fade && t < 1f)
            {
                // (t4's clip ends at key 68 of the 106: its marks at the same keys)
                var by = 1f; var m = -1; for (var i = 0; i < Marks.Length; i++) if (t >= (i < Marks.Length - 1 ? Marks[i].T * by : Marks[i].T)) m = i;
                if (m >= 0 && t <= (m < Marks.Length - 1 ? Marks[m].T * by : Marks[m].T) + 0.03f) name = Marks[m].Name;
            }
            else if (state == "combat:ready:rifle_thrown" || state == "combat:guard:melee_thrown")
            {
                var k = person + state; _since.TryGetValue(k, out var n); _since[k] = n + 1; var i = Array.IndexOf(After, n);
                if (i >= 0) name = $"{8 + i:00}_{(state.Contains("melee") ? "blade" : "gun")}_after_{n:00}";
            }
            if (name != null) Shoot($"{person}_{name}", person + name, t, a);
        }
        private void Shoot(string file, string once, float t, Animator a)
        {
            if (!_shot.Add(once)) return;
            const int px = 512; var far = SecondFace.Game.Play.OrbitRig.MinDistance;
            if (_cam == null)
            {
                _cam = new GameObject("look camera").AddComponent<Camera>(); _cam.enabled = false; _cam.clearFlags = CameraClearFlags.SolidColor; _cam.backgroundColor = new Color(0.7f, 0.75f, 0.8f);
                _rt = new RenderTexture(px, px, 24, RenderTextureFormat.ARGB32); _tex = new Texture2D(3 * px, px, TextureFormat.RGB24, false);
                foreach (var s in a.transform.root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) s.forceMatrixRecalculationPerRender = true;
            }
            var hips = a.GetBoneTransform(HumanBodyBones.Hips).position; var y = a.transform.position.y; var yaw = a.transform.eulerAngles.y; var active = RenderTexture.active;
            foreach (var (v, pitch, turn, high, half) in new[] { (0, 50f, 210f, 0.75f, 0.9f), (1, 3f, 270f, 0.9f, 1.0f), (2, 4f, 270f, 0.2f, 0.4f) })
            {
                var rot = Quaternion.Euler(pitch, yaw + turn, 0f);
                _cam.transform.SetPositionAndRotation(new Vector3(hips.x, y + high, hips.z) - rot * Vector3.forward * far, rot);
                _cam.nearClipPlane = far - 0.95f; _cam.farClipPlane = v == 0 ? far + 3f : far + 0.95f;   // (her neighbours in the line are cut away)
                _cam.fieldOfView = 2f * Mathf.Atan(half / far) * Mathf.Rad2Deg;
                var req = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = _rt };
                if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(_cam, req)) UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(_cam, req);
                else { _cam.targetTexture = _rt; _cam.Render(); _cam.targetTexture = null; }
                RenderTexture.active = _rt; _tex.ReadPixels(new Rect(0, 0, px, px), v * px, 0);
            }
            RenderTexture.active = active; _tex.Apply();
            var dir = Path.Combine(Dir, "look"); Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, FormattableString.Invariant($"{file}_{Name}_t{t:0.000}.jpg")), _tex.EncodeToJPG(82)); Shots++;
        }
    }

    /// <summary>Before play mode: what a landing's editor steps make of the new throw (configure, stance blocks from the build's own playback, facts), baked with the branch's
    /// standing-foot pool record; main's own set is kept beside as it stood. The editor's assembly is reached by reflection (this one does not reference it).</summary>
    public sealed class DebtSetup : IPrebuildSetup
    {
        private const string Ed = "SecondFace.EditorTools.", Asm = ", SecondFace.Editor", Pool = "../tools/unity/motion/standing_pools.json";
        private const double Full = 35.3017906572796, Zero = 30.568655819183846;   // (stance_sidecar.py)
        private static MethodInfo M(string type, string name) => Type.GetType(Ed + type + Asm, true).GetMethod(name, BindingFlags.Public | BindingFlags.Static) ?? throw new MissingMethodException(type, name);
        private static string Sha(string p) { using var s = System.Security.Cryptography.SHA256.Create(); return BitConverter.ToString(s.ComputeHash(File.ReadAllBytes(p))).Replace("-", "").ToLowerInvariant(); }
        private static void Copy(string to) { AssetDatabase.DeleteAsset(to); Assert.That(AssetDatabase.CopyAsset(Pick3Tree.NewSet, to), Is.True, to); }

        public void Setup()
        {
            var cfg = M("MotionImportPostprocessor", "Configure"); var log = new JObject(); var today = Pick3Tree.Motion + Pick3Tree.ThrowOld;
            if (!AssetDatabase.IsValidFolder(Pick3Tree.Sets)) AssetDatabase.CreateFolder("Assets/SecondFace/Combat", "Pick3");
            if (AssetDatabase.LoadAssetAtPath<CombatSet>(Pick3Tree.SetToday) == null) { log["set_main"] = Sha(Pick3Tree.NewSet); Copy(Pick3Tree.SetToday); }   // (first, before anything is baked)
            Assert.That((bool)cfg.Invoke(null, new object[] { today + ".fbx" }), Is.False, today + ": configured as main has it");
            log["control_off"] = Off(Block(today + ".fbx", "control"), (JObject)JObject.Parse(File.ReadAllText(today + ".json"))["stance_width"]);
            foreach (var name in new[] { Pick3Tree.ThrowN, Pick3Tree.ThrowB })
            {
                var fbx = Pick3Tree.Motion + name + ".fbx"; var json = Pick3Tree.Motion + name + ".json";
                cfg.Invoke(null, new object[] { fbx });
                AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                Place(json, Block(fbx, $"own-actor playback (StanceWidthBuild.Capture, Unity {Application.unityVersion}): {fbx}, .fbx {Sha(fbx).Substring(0, 16)}, .meta {Sha(fbx + ".meta").Substring(0, 16)}, {{0}} keys"));
                AssetDatabase.ImportAsset(json, ImportAssetOptions.ForceSynchronousImport);
                AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                foreach (var f in new[] { fbx, today + ".fbx" }) { var arg = new object[] { f, null }; Assert.That((bool)M("StanceWidthBuild", "CurvesMatch").Invoke(null, arg), Is.True, $"{f}: {arg[1]}"); }
                log[name] = new JObject { ["fbx"] = Sha(fbx), ["meta"] = Sha(fbx + ".meta"), ["json"] = Sha(json), ["length"] = Pick3Tree.ClipAt(fbx).length };
                File.Copy(fbx + ".meta", Path.Combine(Pick3Tree.Dir, name + ".fbx.meta.txt"), true); File.Copy(json, Path.Combine(Pick3Tree.Dir, name + ".json"), true);
            }
            var th = CombatMotion.State("throw"); Assert.That(th.ClipF, Is.EqualTo(Pick3Tree.ThrowOld)); var pool = File.ReadAllBytes(Pool);
            try
            {
                foreach (var (name, set) in new[] { (Pick3Tree.ThrowB, Pick3Tree.SetB), (Pick3Tree.ThrowN, Pick3Tree.SetN) })
                {
                    File.WriteAllBytes(Pool, name == Pick3Tree.ThrowB ? File.ReadAllBytes(Pool.Replace(".json", "_b.json")) : pool);
                    th.ClipF = name;   // (the turns are baked for the clips the states play)
                    M("CombatAnimatorBuild", "RefreshFacts").Invoke(null, null); AssetDatabase.SaveAssets();
                    Copy(set);
                    var a = AssetDatabase.LoadAssetAtPath<CombatSet>(Pick3Tree.SetToday); var b = AssetDatabase.LoadAssetAtPath<CombatSet>(set);
                    Assert.That(a != null && b != null && a.Clips.Length + 2 == b.Clips.Length, Is.True, set + ": both sets");
                    log["facts_differ_" + name] = new JArray(a.Clips.Where(x => !Pick3Tree.Same(x, b.Clips.Single(y => y.Name == x.Name))).Select(x => $"{x.Name} ({CombatMotion.Clip(x.Name)?.Set})"));
                    log["pool_" + name] = Sha(Pool);
                }
            }
            finally { th.ClipF = Pick3Tree.ThrowOld; File.WriteAllBytes(Pool, pool); }
            // (as CombatAnimatorBuild.Layer makes it with MotionState.CutFor: the women's throw alone, its ways on)
            var from = (string)Type.GetType(Ed + "LocomotionBuild" + Asm, true).GetField("ControllerPath", BindingFlags.Public | BindingFlags.Static).GetRawConstantValue();
            AssetDatabase.DeleteAsset(Pick3Tree.CtlCut); Assert.That(AssetDatabase.CopyAsset(from, Pick3Tree.CtlCut), Is.True, Pick3Tree.CtlCut);
            var ctl = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(Pick3Tree.CtlCut); var anim = th.AnimName(true); Assert.That(anim, Is.Not.EqualTo(th.AnimName(false)), "the women's throw is a state of its own");
            var ways = ctl.layers.Single(l => l.name == CombatMotion.FullLayer).stateMachine.states.Single(x => x.state.name == anim).state.transitions;
            Assert.That(ways, Is.Not.Empty, anim + " goes on");
            foreach (var w in ways) { Assert.That(w.hasExitTime && Mathf.Abs(w.exitTime - 0.97f) < 1e-4f, Is.True, anim + " leaves at 0.97 as built"); w.exitTime = Pick3Tree.HerCut; EditorUtility.SetDirty(w); }
            EditorUtility.SetDirty(ctl); AssetDatabase.SaveAssets(); log["her_cut"] = new JObject { ["state"] = anim, ["ways"] = ways.Length, ["at"] = Pick3Tree.HerCut, ["controller"] = Sha(from) };
            Pick3Tree.Out("debt_setup.json", log.ToString());
            Debug.Log("TEMP pick3: setup done: " + log.ToString(Formatting.None));
        }

        /// <summary>stance_sidecar.py's block() on StanceWidthBuild.Sample's own reading of the clip.</summary>
        private static JObject Block(string path, string source)
        {
            var arg = new object[] { path, Pick3Tree.ClipAt(path), 0f, 0 };
            var s = (Vector3[,])M("StanceWidthBuild", "Sample").Invoke(null, arg);
            Assert.That(s, Is.Not.Null, path + ": played on its own actor");
            double hs = (float)arg[2]; var n = (int)arg[3];
            // (Hips, LeftUpperLeg, RightUpperLeg, LeftFoot, RightFoot)
            JArray tn = new(), wl = new(), wr = new(), w = new();
            for (var k = 0; k < n; k++)
            {
                double ex = (double)s[k, 1].x - s[k, 2].x, ez = (double)s[k, 1].z - s[k, 2].z; var l = Math.Sqrt(ex * ex + ez * ez); ex /= l; ez /= l;
                double mx = 0.5 * ((double)s[k, 1].x + s[k, 2].x), mz = 0.5 * ((double)s[k, 1].z + s[k, 2].z);
                tn.Add(Math.Round(k / (double)(n - 1), 7));
                wl.Add(Math.Round(((s[k, 3].x - mx) * ex + (s[k, 3].z - mz) * ez) / hs, 7)); wr.Add(Math.Round(((s[k, 4].x - mx) * ex + (s[k, 4].z - mz) * ez) / hs, 7));
                w.Add(Math.Round(Math.Min(1.0, Math.Max(0.0, (100.0 * s[k, 0].y / hs - Zero) / (Full - Zero))), 6));
            }
            return new JObject { ["schema"] = "b107.stance.v1", ["source"] = source.Replace("{0}", n.ToString()) + "; weight: own hipsN, B79 (1) band", ["humanScale_own"] = hs, ["tn"] = tn, ["wL"] = wl, ["wR"] = wr, ["w"] = w };
        }

        private static double Off(JObject a, JObject b)
        {
            var worst = 0.0;
            foreach (var k in new[] { "tn", "wL", "wR", "w" })
            {
                var x = (JArray)a[k]; var y = (JArray)b[k];
                if (x.Count != y.Count) return double.PositiveInfinity;
                for (var i = 0; i < x.Count; i++) worst = Math.Max(worst, Math.Abs((double)x[i] - (double)y[i]));
            }
            return worst;
        }

        /// <summary>The block as the sidecar's last key (stance_sidecar.py's place(); an old one is replaced).</summary>
        private static void Place(string json, JObject blk)
        {
            var text = File.ReadAllText(json); const string sep = ",\n \"stance_width\": ";
            var at = text.IndexOf(sep, StringComparison.Ordinal);
            var head = at >= 0 ? text.Substring(0, at) : text.TrimEnd().Substring(0, text.TrimEnd().Length - 1).TrimEnd();
            var sb = new StringBuilder(); using (var sw = new StringWriter(sb, CultureInfo.InvariantCulture)) blk.WriteTo(new JsonTextWriter(sw) { Formatting = Formatting.None });
            var made = head + sep + sb + "\n}\n";
            Assert.That(JObject.Parse(made).Properties().Last().Name, Is.EqualTo("stance_width"), json);
            File.WriteAllText(json, made, new UTF8Encoding(false));
        }
    }
}
#endif
