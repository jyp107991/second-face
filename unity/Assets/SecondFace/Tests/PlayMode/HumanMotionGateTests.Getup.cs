// TEMP getup (m3feet, 2026-12-22; branch wip/pick-getup only, never for main). It writes no verdict.
// PREREG_GETPICK (getup/PREREG_GETPICK.txt). Every tree is batch 3's Fighter (24, 27, 34 alone), the women's throw as it lands and the face's repair (42).
// u0  today's rises          u1  u0 and the men's rises, one a stance (38b, 43), and the repaired long rise (31, 32)
// u2  u1 and patch 40 (the heel; m4after's)          u3  u0 and patch 45 (the whole sole)
// Getup_1.._8   the whole cast through the whole fight, the four trees          Getupt_1.._8  the same four through the throws and the stance after each
// Heeln_1, _2 and Getupn_1, _2  twenty people through u1 twice (n1, m1; tn1, tm1): the launch's own noise          Getup_look  four men, u0 and u1: the way up, drawn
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
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(GetupSetup))] public IEnumerator Getup_1() => Pick3Run(1, "u0", "u1", "u2", "u3");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(GetupSetup))] public IEnumerator Getup_2() => Pick3Run(2, "u0", "u1", "u2", "u3");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(GetupSetup))] public IEnumerator Getup_3() => Pick3Run(3, "u0", "u1", "u2", "u3");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(GetupSetup))] public IEnumerator Getup_4() => Pick3Run(4, "u0", "u1", "u2", "u3");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(GetupSetup))] public IEnumerator Getup_5() => Pick3Run(5, "u0", "u1", "u2", "u3");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(GetupSetup))] public IEnumerator Getup_6() => Pick3Run(6, "u0", "u1", "u2", "u3");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(GetupSetup))] public IEnumerator Getup_7() => Pick3Run(7, "u0", "u1", "u2", "u3");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(GetupSetup))] public IEnumerator Getup_8() => Pick3Run(8, "u0", "u1", "u2", "u3");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(GetupSetup))] public IEnumerator Getupt_1() => Pick3Run(1, "tu0", "tu1", "tu2", "tu3");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(GetupSetup))] public IEnumerator Getupt_2() => Pick3Run(2, "tu0", "tu1", "tu2", "tu3");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(GetupSetup))] public IEnumerator Getupt_3() => Pick3Run(3, "tu0", "tu1", "tu2", "tu3");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(GetupSetup))] public IEnumerator Getupt_4() => Pick3Run(4, "tu0", "tu1", "tu2", "tu3");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(GetupSetup))] public IEnumerator Getupt_5() => Pick3Run(5, "tu0", "tu1", "tu2", "tu3");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(GetupSetup))] public IEnumerator Getupt_6() => Pick3Run(6, "tu0", "tu1", "tu2", "tu3");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(GetupSetup))] public IEnumerator Getupt_7() => Pick3Run(7, "tu0", "tu1", "tu2", "tu3");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(GetupSetup))] public IEnumerator Getupt_8() => Pick3Run(8, "tu0", "tu1", "tu2", "tu3");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(GetupSetup))] public IEnumerator Getupn_1() => Pick3Run(1, "tn1", "tm1");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(GetupSetup))] public IEnumerator Getupn_2() => Pick3Run(5, "tn1", "tm1");

        private static readonly string[] GetupLook = { "Sports_Male_04", "Business_Male_03", "Police_Male_06", "Male_Adult_07" };
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(GetupSetup))] public IEnumerator Getup_look() => GetupRun("look", GetupLook, "u0", "u1");

        /// <summary>The weapons a throw is played with: every one the gate's fight carries (one throw state, whatever is held).</summary>
        private static readonly (string Item, string Arms)[] GetupVisits = { ("w_carbine556", "rifle"), ("w_pistol9", "pistol"), ("w_machete", "melee"), (null, "unarmed"), ("w_sledge", "club2") };

        /// <summary>Named people through the fight, once a tree, as <see cref="Pick3Run(int, bool, string[])"/>, with pictures.</summary>
        private IEnumerator GetupRun(string part, string[] ids, params string[] trees)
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
                if (File.Exists(Path.Combine(Pick3Tree.Dir, name + ".json")) && shots == ids.Length * Pick3Tree.UpArms.Length * (Pick3Tree.UpMarks.Length + Pick3Tree.UpAfter.Length)) done++;
                Debug.Log($"TEMP pick3: {part} tree {t} done at frame {Time.frameCount}; {shots} pictures");
            }
            Assert.That(done, Is.EqualTo(trees.Length), "TEMP getup: the trees done, each with its pictures");
        }
    }

    public sealed partial class Pick3Tree
    {
        public const string ThrowOld = "throw_full_f_cmu", ThrowN = "throw_full_c_f_cmu", RiseP = "rise_pistol_m_built", RiseB = "rise_blade_m_built";
        /// <summary>The clips the rises' line plays in today's two's place (the pistol's and the blade's have states of their own).</summary>
        public static readonly (string Was, string Now)[] RiseClips = { ("rise_m_built", "rise_u_m_built"), ("rise_long_m_built", "rise_long_u_m_built") };
        public static readonly string[] NewClips = { ThrowN, RiseP, RiseB, "rise_u_m_built", "rise_long_u_m_built", DownM, DownF, RestF }; // TEMP lie (m3feet 2026-12-23, branch wip/pick-lie only)
        public const string Sets = "Assets/SecondFace/Combat/Pick3", SetToday = Sets + "/CombatSet_today.asset", SetN = Sets + "/CombatSet_n.asset", SetU = Sets + "/CombatSet_u.asset";
        /// <summary>The trees that play the throws alone.</summary>
        public bool Throws => Name.StartsWith("t");
        /// <summary>The women's throw of this tree.</summary>
        public string ThrowClip => On.Contains("throw_n") ? ThrowN : ThrowOld;

        /// <summary>The table's throw state as this tree has it (its clip and that clip's applied root path), and the floor rule.</summary>
        private RuntimeAnimatorController ThrowOn(RuntimeAnimatorController real)
        {
            Fighter.FloorRule = On.Contains("floor"); Fighter.AimDown = On.Contains("aim"); Fighter.RoundOn = On.Contains("round"); Fighter.HeelOn = On.Contains("heel"); Fighter.SoleOn = On.Contains("sole"); Rises(On.Contains("rises"));
            CombatMotion.Lie = On.Contains("lie1") ? 1 : 0; CombatMotion.Ground = On.Contains("ground"); LieRows(Lies); CombatMotion.State("prone").ClipF = On.Contains("lie1") ? RestF : HoldF; // TEMP lie (m3feet 2026-12-23, branch wip/pick-lie only)
            var st = CombatMotion.State("throw"); st.ClipF = ThrowClip;
            if (ThrowClip != ThrowOld && CombatMotion.Clip(ThrowClip).XZ == RootXZ.Apply) { Assert.That(_rows.TryGetValue(ThrowClip, out var row), Is.True, ThrowClip + ": its root path, measured"); Table()[ThrowClip + "|throw"] = row; }
            return real;
        }
        private static void ThrowOff()
        {
            Fighter.FloorRule = Fighter.AimDown = Fighter.RoundOn = Fighter.HeelOn = Fighter.SoleOn = false; CombatMotion.State("throw").ClipF = ThrowOld; Rises(false);
            Table().Remove(ThrowN + "|throw"); LieRows(false); CombatMotion.State("prone").ClipF = HoldF; // TEMP lie (m3feet 2026-12-23, branch wip/pick-lie only)
        }
        /// <summary>The men's clips of the two rises, and patch 43's choice of a rise by the weapon.</summary>
        public static void Rises(bool on)
        {
            CombatMotion.RiseA = on; string C((string Was, string Now) x) => on ? x.Now : x.Was;
            CombatMotion.State("cover_rise").Clip = C(RiseClips[0]); CombatMotion.State("cover_rise_long").Clip = C(RiseClips[1]);
        }

        /// <summary>The facts this tree's clip lands with: its own, and those of every clip its pool record changes (each named in the log).</summary>
        private CombatSet.ClipFacts[] ThrowFacts(CombatSet.ClipFacts[] facts, List<string> said)
        {
            if (ThrowClip == ThrowOld) return facts;
            var rises = On.Contains("rises"); var b = AssetDatabase.LoadAssetAtPath<CombatSet>(rises ? SetU : SetN); Assert.That(b, Is.Not.Null, Name + ": its set");
            Assert.That(b.Clips.Where(c => !NewClips.Contains(c.Name)).Select(c => c.Name), Is.EqualTo(facts.Select(c => c.Name)), "the two sets' clips");
            var made = b.Clips.ToDictionary(c => c.Name); if (On.Contains("lie1")) made[RestF] = AssetDatabase.LoadAssetAtPath<CombatSet>(SetU).Clips.Single(c => c.Name == RestF); // TEMP lie (m3feet 2026-12-23, branch wip/pick-lie only)
            for (var i = 0; i < facts.Length; i++)
            {
                var n = facts[i].Name;
                if (n == ThrowOld || rises && RiseClips.Any(x => x.Was == n) || Same(facts[i], made[n])) continue;   // (today's clips that no state played when the new set was baked)
                facts[i] = made[n]; said.Add($"facts of {n} new");
            }
            foreach (var n in NewClips) if (CombatMotion.States.Any(s => s.ClipFor(false) == n || s.ClipFor(true) == n)) Assert.That(made[n].Turns.Length, Is.GreaterThan(0), Name + ": the turns of " + n);
            return facts.Concat(NewClips.Select(n => made[n])).ToArray();
        }
        private string ThrowSaid()
        {
            var st = CombatMotion.State("throw");
            return FormattableString.Invariant($"throw: women {st.ClipFor(true)}, men {st.ClipFor(false)}, women's length {_set.Length("throw", true):0.0000} s, release {_set.Beat("throw", true, "release"):0.0000}, applied path {AppliedSteps.TryGet(st.ClipFor(true), "throw", out _)}, floor rule {Fighter.FloorRule}, aim {Fighter.AimDown}, heel {Fighter.HeelOn}, whole sole {Fighter.SoleOn}; men up: ") + string.Join(", ", new[] { Arms.Rifle, Arms.Pistol, Arms.Melee, Arms.Unarmed, Arms.Club2 }.Select(a => $"{a} {CombatMotion.StandUp(a)} {CombatMotion.State(CombatMotion.StandUp(a)).ClipFor(false)}"));
        }

        private static readonly Dictionary<string, AppliedSteps.Step> _rows = new();
        /// <summary>The new throws' root paths, measured as RootMotionTableTests measures the table's (the clip on its own actor, 1/60 s, no foot IK, its root applied; the
        /// window's frames, travel from the first; rounded as the table is); today's is measured beside them and must give its compiled row.</summary>
        public static IEnumerator MeasureThrow()
        {
            if (_rows.Count > 0) yield break;
            var keep = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 60f;
            yield return null; yield return null;
            var st = CombatMotion.State("throw"); AppliedSteps.TryGet(ThrowOld, "throw", out var compiled);
            foreach (var name in new[] { ThrowOld, ThrowN })
            {
                var path = Motion + name + ".fbx"; var clip = ClipAt(path); Assert.That(clip, Is.Not.Null, path);
                var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path), Vector3.zero, Quaternion.identity);
                var a = go.GetComponent<Animator>(); if (a == null) a = go.AddComponent<Animator>();
                a.avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().First(); a.runtimeAnimatorController = null; a.applyRootMotion = true; a.cullingMode = AnimatorCullingMode.AlwaysAnimate; a.enabled = true; a.Rebind();
                var mv = go.AddComponent<Mover>(); mv.A = a;
                var g = PlayableGraph.Create("getup path"); g.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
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
                Debug.Log(FormattableString.Invariant($"TEMP pick3: path of {path}: {row.Frames} frames, humanScale {row.HumanScale}, end x {row.X:0.00000} z {row.Z:0.00000}"));
                if (name == ThrowOld)
                {
                    var worst = 0.0;
                    for (var i = 0; i < Math.Min(row.Frames, compiled.Frames); i++) { var (x, z, _) = row.Sample(i); var (cx, cz, _) = compiled.Sample(i); worst = Math.Max(worst, Math.Max(Math.Abs(x - cx), Math.Abs(z - cz))); }
                    Out("getup_path_control.json", JsonConvert.SerializeObject(new { frames = row.Frames, compiled = compiled.Frames, worst_m = worst }));
                }
                else { _rows[name] = row; Out($"getup_path_{name}.json", JsonConvert.SerializeObject(new { key = name + "|throw", humanScale = row.HumanScale, from = row.From, cut = row.Cut, t0 = row.T0, dt = row.Dt, n = row.Frames, x = xs, z = zs })); }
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
        public static readonly float[] GunMarks = { 0.2f, 0.45f, 0.7f, 0.95f }; 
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

        // ---------------------------------------------------------------------- the pictures (Getup_look): three side by side. Left: the game's own camera at its nearest
        // (OrbitRig.MinDistance, 50 degrees down) from the front right, 1.8 m round the person; middle: the whole body from his side, level; right: his feet from the same
        // side, level, 0.8 m across. The last two are for judging the feet, not views the game shows. Drawn after the last pass of the frame; nothing here is read by the fight.
        public bool Look; public int Shots; public static readonly string[] UpArms = { "pistol", "melee", "unarmed", "club2" }; public static readonly (float T, string Name)[] UpMarks = { (0.35f, "1_left_lifts"), (0.62f, "2_right_steps"), (0.80f, "3_left_steps"), (0.93f, "4_end") };
        public static readonly int[] UpAfter = { 6, 24 }; private readonly Dictionary<string, int> _since = new(); private readonly HashSet<string> _shot = new(); private Camera _cam; private RenderTexture _rt; private Texture2D _tex;
        public void Picture(string person, string state, string current, float t, bool fade, Animator a)
        {
            string name = null; var k = person + state; if (!state.StartsWith("combat:cover_up:") || Array.IndexOf(UpArms, state.Substring(16)) < 0) return;
            if (current.StartsWith("cover_rise"))
            {
                var m = -1; for (var i = 0; i < UpMarks.Length; i++) if (t >= UpMarks[i].T) m = i;
                if (!fade && m >= 0 && t <= UpMarks[m].T + 0.03f) name = state.Substring(16) + "_" + UpMarks[m].Name;
            }
            else if (!current.StartsWith("cover_"))
            {
                _since.TryGetValue(k, out var n); _since[k] = n + 1; var i = Array.IndexOf(UpAfter, n);
                if (i >= 0) name = $"{state.Substring(16)}_{UpMarks.Length + 1 + i}_after_{n:00}";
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

    /// <summary>Before play mode: what a landing's editor steps make of the new throw and the four rises (configure, stance blocks from the build's own playback, the fight's layers with patch 43's two
    /// states, facts), once with today's rises and once with the new ones, each with its standing-foot pool record; main's own set is kept beside as it stood. The editor's assembly is reached by reflection (this one does not reference it).</summary>
    public sealed class GetupSetup : IPrebuildSetup
    {
        private const string Ed = "SecondFace.EditorTools.", Asm = ", SecondFace.Editor", Pool = "../tools/unity/motion/standing_pools.json", PoolU = "../tools/unity/motion/standing_pools_getup.json";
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
            foreach (var (was, _) in Pick3Tree.RiseClips) log["control_off_" + was] = Off(Block(Pick3Tree.Motion + was + ".fbx", "control"), (JObject)JObject.Parse(File.ReadAllText(Pick3Tree.Motion + was + ".json"))["stance_width"]);
            log["control_off"] = Off(Block(today + ".fbx", "control"), (JObject)JObject.Parse(File.ReadAllText(today + ".json"))["stance_width"]);
            foreach (var name in Pick3Tree.NewClips)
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
            // the fight's layers made again, as a landing's rebuild makes them: today's states as they were, and the two new ones
            var ctl = AssetDatabase.LoadAssetAtPath<AnimatorController>((string)Type.GetType(Ed + "LocomotionBuild" + Asm, true).GetField("ControllerPath", BindingFlags.Public | BindingFlags.Static).GetRawConstantValue()); Assert.That(ctl, Is.Not.Null, "the people's controller");
            var before = States(ctl); M("CombatAnimatorBuild", "AddLayers").Invoke(null, new object[] { ctl, true }); AssetDatabase.SaveAssets(); var after = States(ctl);
            log["layers"] = new JObject { ["before"] = before.Count, ["after"] = after.Count, ["gone"] = new JArray(before.Except(after)), ["new"] = new JArray(after.Except(before)) };
            // (what is gone or new is the reader's to judge: every tree plays these layers alike)
            foreach (var n in new[] { "cover_rise_pistol", "cover_rise_blade", "prone_kneel", "prone_down" }) Assert.That(after.Any(l => l.Split('|')[1] == n), Is.True, n);
            var th = CombatMotion.State("throw"); Assert.That(th.ClipF, Is.EqualTo(Pick3Tree.ThrowOld)); var pool = File.ReadAllBytes(Pool);
            try
            {
                foreach (var (rises, set) in new[] { (false, Pick3Tree.SetN), (true, Pick3Tree.SetU) })
                {
                    // (the turns are baked for the clips the states play; with the new rises the trial's standing foot is read from them, as at a landing)
                    th.ClipF = Pick3Tree.ThrowN; CombatMotion.State("prone").ClipF = rises ? Pick3Tree.RestF : Pick3Tree.HoldF; Pick3Tree.Rises(rises); File.WriteAllBytes(Pool, rises ? File.ReadAllBytes(PoolU) : pool);
                    M("CombatAnimatorBuild", "RefreshFacts").Invoke(null, null); AssetDatabase.SaveAssets();
                    Copy(set);
                    var a = AssetDatabase.LoadAssetAtPath<CombatSet>(Pick3Tree.SetToday); var b = AssetDatabase.LoadAssetAtPath<CombatSet>(set);
                    Assert.That(a != null && b != null && a.Clips.Length + Pick3Tree.NewClips.Length == b.Clips.Length, Is.True, set + ": both sets");
                    log["facts_differ_" + (rises ? "u" : "n")] = new JArray(a.Clips.Where(x => !Pick3Tree.Same(x, b.Clips.Single(y => y.Name == x.Name))).Select(x => $"{x.Name} ({CombatMotion.Clip(x.Name)?.Set})"));
                    log["pool_" + (rises ? "u" : "n")] = Sha(Pool);
                }
            }
            finally { th.ClipF = Pick3Tree.ThrowOld; CombatMotion.State("prone").ClipF = Pick3Tree.HoldF; Pick3Tree.Rises(false); File.WriteAllBytes(Pool, pool); }
            Pick3Tree.Out("getup_setup.json", log.ToString());
            Debug.Log("TEMP pick3: setup done: " + log.ToString(Formatting.None));
        }

        /// <summary>Every state of the fight's layers, one line each: its clip, speed, tag, and where it goes on (each with its time, length and conditions).</summary>
        private static List<string> States(AnimatorController ctl)
        {
            string F(float x) => x.ToString("0.#####", CultureInfo.InvariantCulture); var o = new List<string>();
            foreach (var l in ctl.layers.Where(x => x.name == CombatMotion.FullLayer || x.name == CombatMotion.ArmsLayer))
                foreach (var s in l.stateMachine.states.Select(x => x.state))
                    o.Add($"{l.name}|{s.name}|{(s.motion != null ? AssetDatabase.GetAssetPath(s.motion) : "-")}|{F(s.speed)}|{s.speedParameterActive} {s.speedParameter}|{s.tag}|{s.writeDefaultValues} {s.iKOnFeet}|" +
                        string.Join(";", s.transitions.Select(t => $"{(t.destinationState != null ? t.destinationState.name : "exit")} {t.hasExitTime} {F(t.exitTime)} {F(t.duration)} {t.hasFixedDuration} {t.interruptionSource} [{string.Join(",", t.conditions.Select(c => $"{c.parameter} {c.mode} {F(c.threshold)}"))}]")));
            var b = ctl.layers[0].stateMachine; foreach (var s in b.states.Select(x => x.state)) o.Add($"base|{s.name}|{(s.motion != null ? s.motion.name : "-")}|{F(s.speed)}|{s.speedParameterActive} {s.speedParameter}|{s.tag}|{s.writeDefaultValues} {s.iKOnFeet}|{s.transitions.Length}");
            return o;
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
