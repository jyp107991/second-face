// TEMP pick 9 (m2rifle, 2026-12-22; wip/pick-rifle9 only, never merged): the long gun's aim cut to the hold without its actor's jolt (rifle_aim_cmu, 1.03 s), landed
// on main as a landing would (RifleAimPickBuild, then the blades measured here), against today's, all 79 people, with a control (A2), in the gate's own order, times and
// batches; and a film of the hold. It writes measurements and pictures, no verdict; PREREG_PICK9.txt says how they are read.
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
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
    public class ZRifleAimPickTests : IPrebuildSetup
    {
        private const string Tag = "TEMP pick9: ", New = "rifle_aim_cmu", Today = "rifle_aim_today";
        private const float Lane = 7f, Budget = 13000f;   // real seconds
        private static readonly string Out = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results", "riflepick9"));
        private sealed class Runner : MonoBehaviour { }
        private sealed class One { public string Id; public GameObject Go; public Animator A; public MotionProbe Probe; public AnimatedUnitView View; public Vector3 Home; public string At; public float Yp, Ys; public int Had; }
        private static string F(float v) => v.ToString("0.####", CultureInfo.InvariantCulture);
        private static int Frames(float s) => Mathf.Max(1, Mathf.RoundToInt(s * 60f));
        private static void Note(string s) { Debug.Log(Tag + s); File.AppendAllText(Path.Combine(Out, "log.txt"), s + "\n"); }

        public void Setup()
        {
#if UNITY_EDITOR
            if (!EditorApplication.ExecuteMenuItem("Second Face/TEMP rifle aim pick")) Debug.LogError(Tag + "the editor's part did not run");
#endif
        }

#if UNITY_EDITOR
        /// <summary>What an arm plays: the people's controller, the fight's set, the aim's blades (women, men) and the clip its aim must be.</summary>
        private sealed class Arm { public string Name; public RuntimeAnimatorController Controller; public CombatSet Set; public double F, M; public AnimationClip Aim; }
        private static RocketboxCatalog _cat; private static WorldAssets _assets; private static Arm _today, _new;
        private static AnimationClip ClipOf(string name) => AssetDatabase.LoadAllAssetsAtPath($"{CombatMotion.Folder}/{name}.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
        /// <summary>The logic's blades for an arm (Core's table, in memory).</summary>
        private static void Blades(double f, double m) { var t = (IDictionary<string, double>)AimBlades.All; t["rifle_aim/f"] = f; t["rifle_aim/m"] = m; }

        /// <summary>The two arms, once a launch (<see cref="TheBladesAsTheirTableMeasuresThem"/>): the editor's part went through; today's clip in the aim's place for A.</summary>
        private static void MakeArms()
        {
            var build = Path.Combine(Out, "build.txt");
            if (!File.Exists(build) || !File.ReadAllText(build).StartsWith("OK")) throw new System.InvalidOperationException("the editor's part did not go through: see build.txt");
            _cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            _assets = AssetDatabase.LoadAssetAtPath<WorldAssets>("Assets/SecondFace/World/WorldAssets.asset");
            var setToday = AssetDatabase.LoadAssetAtPath<CombatSet>("Assets/SecondFace/Combat/Pick9/CombatSet_today.asset");
            if (_cat == null || _assets == null || _assets.Combat == null || _assets.Locomotion == null || setToday == null) throw new System.InvalidOperationException("no catalogue, world assets or fight's motion");
            if (Registry.Items.Count == 0)
            {
                var db = new ContentDb();
                foreach (var name in ContentDb.Registries) db.Load(name, File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "content", name + ".json")));
                Registry.Load(db);
            }
            AnimationClip was = ClipOf(Today), now = ClipOf(New);
            var ours = new AnimatorOverrideController(_assets.Locomotion) { name = "pick9 today" };
            var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>(); ours.GetOverrides(pairs); var put = 0;
            for (var i = 0; i < pairs.Count; i++) if (pairs[i].Key == now) { pairs[i] = new KeyValuePair<AnimationClip, AnimationClip>(now, was); put++; }
            ours.ApplyOverrides(pairs);
            if (put != 1 || was == null) throw new System.InvalidOperationException($"the aim's clip stands {put} times in the controller");
            _today = new Arm { Name = "A", Controller = ours, Set = setToday, F = AimBlades.Of("rifle_aim", true), M = AimBlades.Of("rifle_aim", false), Aim = was };
            _new = new Arm { Name = "N", Controller = _assets.Locomotion, Set = _assets.Combat, Aim = now, F = double.NaN, M = double.NaN };
        }
        /// <summary>Nested steps resumed within the frame, as this pick's own driver does (<see cref="Played"/>); Unity's coroutines, and the test framework on them, need not.</summary>
        private static IEnumerator Flat(IEnumerator part)
        {
            var stack = new Stack<IEnumerator>(); stack.Push(part);
            while (stack.Count > 0)
            {
                if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
                if (stack.Peek().Current is IEnumerator deeper) { stack.Push(deeper); continue; }
                yield return stack.Peek().Current;
            }
        }
        private static bool _given;   // today's blades came back (V5)
        private static IEnumerator Arms()
        {
            if (_new == null || double.IsNaN(_new.F)) throw new System.InvalidOperationException("the blades were not measured: see the first test");
            if (!_given) throw new System.InvalidOperationException("today's blades are not given back: see log.txt");
            Time.captureDeltaTime = 1f / 60f;
            yield break;
        }

        private static readonly Dictionary<string, string> _cells = new(), _frames = new();
        /// <summary>How many lines of two arms' records differ (their first field, the arm's name, left out).</summary>
        private static int Unlike(string a, string b)
        {
            var x = a.Split('\n'); var y = b.Split('\n'); var n = Mathf.Abs(x.Length - y.Length);
            for (var i = 0; i < Mathf.Min(x.Length, y.Length); i++) if (x[i].Substring(x[i].IndexOf(',') + 1) != y[i].Substring(y[i].IndexOf(',') + 1)) n++;
            return n;
        }

        private static IEnumerator Run(float t0)
        {
            yield return Arms();
            var ids = _cat.People.Where(e => e != null && e.Prefab != null).Select(e => e.Id).OrderBy(s => s).ToArray();   // (the gate's own order)
            Note($"{ids.Length} people");
            for (var from = 0; from < ids.Length; from += 10)
                foreach (var name in new[] { "A", "N", "A2" })
                {
                    if (Time.realtimeSinceStartup - t0 > Budget) throw new System.InvalidOperationException($"over its {Budget:0} s at person {from}, arm {name}");
                    var arm = name == "N" ? _new : _today;
                    Blades(arm.F, arm.M);
                    yield return Batch(name, arm, ids.Skip(from).Take(10).ToArray());
                    Note($"{name} {from}-{Mathf.Min(from + 10, ids.Length) - 1} at {Time.realtimeSinceStartup - t0:0} s, step off 1/60 by at most {_stepOff:0.0e0} s, the aim's frames on another clip {_wrong}, turns by the blade {AnimatedUnitView.LooseTurns}");
                    if (_stepOff > 1e-4f) throw new System.InvalidOperationException("the frames are not 1/60 s: the launch runs on the machine's clock");
                    if (_wrong > 0) throw new System.InvalidOperationException("the aim holds a clip that is not the arm's");
                    if (name != "A2") continue;
                    // (the same setting twice gives the same numbers, to the last digit, or nothing can be read: a first batch that fails it ends the launch)
                    var off = Unlike(_cells["A"], _cells["A2"]); var offF = Unlike(_frames["A"], _frames["A2"]);
                    Note($"twins {from}: {off} of {_cells["A"].Count(c => c == '\n')} cells and {offF} of {_frames["A"].Count(c => c == '\n')} frames differ between A and A2");
                    if (from == 0 && off + offF > 0) throw new System.InvalidOperationException("A and A2 differ in the first batch: the harness is not repeatable, stopped");
                }
        }

        private static StringBuilder _fr; private static string _arm; private static AnimationClip _aim; private static float _stepOff; private static int _wrong, _lastExtra = -9;
        private static readonly List<AnimatorClipInfo> _info = new();
        private static readonly Dictionary<string, float> _touch = new(); private static readonly StringBuilder _touches = new();

        private static GameObject Ground(Transform root, bool lit)
        {
            var flat = GameObject.CreatePrimitive(PrimitiveType.Cube);
            flat.name = "flat"; flat.transform.SetParent(root);
            flat.transform.localScale = new Vector3(200f, 1f, 70f); flat.transform.position = new Vector3(0f, -0.5f, 0f);
            Physics.SyncTransforms();
            if (!lit) return flat;
            flat.GetComponent<Renderer>().material.color = new Color(0.58f, 0.55f, 0.5f);
            var sun = new GameObject("sun").AddComponent<Light>();
            sun.transform.SetParent(root); sun.type = LightType.Directional; sun.intensity = 1.6f; sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(45f, 150f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.55f, 0.56f, 0.6f);
            return flat;
        }

        private static One Person(string id, Vector3 at, Arm arm, Transform root, Collider ground)
        {
            var go = Object.Instantiate(_cat.Get(id), at, Quaternion.identity, root);
            go.name = "gate_" + id;
            var p = RbPeople.Of(id);
            RbDress.Apply(go, RbPeople.DyesFor(p, "gate_" + id, p?.Roles?.FirstOrDefault() ?? "settler", null));
            var a = go.GetComponentInChildren<Animator>();
            var amb = PeopleService.Animate(a, arm.Controller, id, p?.Male ?? true);
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (amb != null) amb.MinGap = amb.MaxGap = 1e6f;
            var s = new One { Id = id, Go = go, A = a, Home = go.transform.position };
            if (ground == null) return s;
            s.Probe = a.gameObject.AddComponent<MotionProbe>();
            s.Probe.Person = id; s.Probe.Ground = new[] { ground };
            if (!s.Probe.Calibrate()) throw new System.InvalidOperationException($"{id}: {s.Probe.Error}");
            return s;
        }

        private static void Armed(One s, Arm arm, MonoBehaviour runner, CombatFx fx)
        {
            var inv = Inv.Empty(); Inv.AddItem(inv, Inv.MakeItem("w_carbine556")); Inv.Equip(inv, 0);
            var u = new BattleUnit { C = new Combatant { Id = s.Id, Name = s.Id, Team = "gate", Sheet = Sheet.Empty(s.Id), Inv = inv, Ap = 8, Morale = 60 } };
            u.Place(0, 0);
            s.View = CombatViews.ForBody(u, s.Go.transform, runner, fx, arm.Set, !(RbPeople.Of(s.Id)?.Male ?? true), theirs: false);
            if (s.View == null) throw new System.InvalidOperationException($"no view for {s.Id}");
        }

        /// <summary>Every batch and arm from the same phase of the physics clock, as the gate's hand-over, and the same seed.</summary>
        private static IEnumerator Fresh()
        {
            yield return BootTests.Clear();
            for (var w = 0; w < 6 && !GateClock.Class0(Time.timeAsDouble - Time.fixedTimeAsDouble, 1, Time.fixedDeltaTime, Time.captureDeltaTime); w++) yield return null;
            Random.InitState(20261222);
        }

        private static IEnumerator Batch(string name, Arm arm, string[] ids)
        {
            yield return Fresh();
            _stepOff = 0f; _wrong = 0; _arm = name; _aim = arm.Aim; _fr = new StringBuilder(); _touch.Clear(); _touches.Clear();
            var root = new GameObject("rifle aim pick");
            var runner = root.AddComponent<Runner>();
            var flat = Ground(root.transform, false).GetComponent<Collider>();
            var ahead = Vector3.forward * 8f;
            var people = ids.Select((id, i) => Person(id, new Vector3((i - (ids.Length - 1) * 0.5f) * Lane, 0f, 0f), arm, root.transform, flat)).ToList();
            for (var n = Frames(1f); n > 0; n--) yield return null;
            var fx = new CombatFx(root.transform);
            foreach (var s in people) { Armed(s, arm, runner, fx); s.Probe.FaceTarget = ahead; }
            for (var n = Frames(1.2f); n > 0; n--) yield return null;
            IEnumerator Shoot(AnimatedUnitView v, int rounds) { for (var i = 0; i < rounds; i++) yield return v.OnFire(v.Body.position + ahead + Vector3.up * 1.1f, true, i, rounds); }
            // (the gate's own order and times for the rifle, HumanMotionGateTests.Fighting; the raise and the lower are waited through: only this pick's own columns are written)
            yield return Stage(people, runner, "combat:ready:rifle", 3f, null);
            foreach (var s in people) { s.View.Unit.Watch = new Watch(); s.View.OnHold(Watch.Overwatch); runner.StartCoroutine(s.View.OnAim(s.View.Body.position + ahead)); }
            yield return Stage(people, runner, "pick9:raise", 1.6f, null);
            yield return Stage(people, runner, "combat:aim:rifle", 2.5f, null);
            yield return Stage(people, runner, "combat:aim:rifle_shot", 0f, v => Shoot(v, 1));
            yield return Stage(people, runner, "combat:aim:rifle_burst", 0f, v => Shoot(v, 3));
            foreach (var s in people) s.View.Unit.Watch = null;
            yield return Stage(people, runner, "pick9:lower", 2f, null);
            yield return Stage(people, runner, "combat:reload:rifle", 0f, v => v.OnReload());
            foreach (var s in people) { s.Go.transform.SetPositionAndRotation(s.Home + new Vector3(0f, 0f, -30f), Quaternion.identity); s.Probe.FrontBreak(); s.View.Fighter.Locomote(true, false); }
            for (var n = Frames(0.5f); n > 0; n--) yield return null;
            {
                foreach (var s in people) { s.Probe.BakeHz = 8f; s.Probe.State = "combat:carry:rifle"; s.Probe.Kind = MotionProbe.K.Walk; }
                float speed = 0f, travelled = 0f; const float length = 9f;
                while (travelled < length)
                {
                    var dt = Time.deltaTime; var left = length - travelled;
                    speed = left <= speed * speed / (2f * Walker.Acceleration) ? Mathf.Max(0.05f, speed - Walker.Acceleration * dt) : Mathf.Min(Walker.WalkSpeed, speed + Walker.Acceleration * dt);
                    var step = Mathf.Min(left, speed * dt); travelled += step;
                    foreach (var s in people) { s.Go.transform.position += Vector3.forward * step; Pace.Set(s.A, speed, false, 0.12f, dt); }
                    yield return null;
                    foreach (var s in people) Extra(s, "combat:carry:rifle");
                    _lastExtra = Time.frameCount;
                    Touches(people, "combat:carry:rifle", -1);
                }
                foreach (var s in people) { s.A.SetFloat("Speed", 0f); s.Probe.Kind = null; s.View.Fighter.Locomote(false, false); }
            }
            var cells = new StringBuilder();
            foreach (var s in people)
                foreach (var (state, measures) in s.Probe.Samples)
                    foreach (var (m, vals) in measures)
                    {
                        if (vals.Count == 0) continue;
                        // (every measure recorded; judged where the gate has a limit for it in this state, else its pass is left empty)
                        var asked = state.StartsWith("combat:") ? HumanMotionGateTests.LimitsFor(state).Where(l => l.M == m).ToArray() : System.Array.Empty<HumanMotionGateTests.Lim>();
                        var lim = asked.Length > 0 ? asked[0] : new HumanMotionGateTests.Lim { M = m, Lo = float.NegativeInfinity, Hi = float.PositiveInfinity, CapLo = float.NegativeInfinity, CapHi = float.PositiveInfinity, MeanMax = float.PositiveInfinity, Over = float.PositiveInfinity };
                        var why = HumanMotionGateTests.Judge(lim, vals, out var p2, out var p50, out var p98, out var min, out var max, out var mean, out _);
                        cells.Append(name).Append(',').Append(s.Id).Append(',').Append(state).Append(',').Append(m).Append(',').Append(vals.Count);
                        foreach (var v in new[] { p2, p50, p98, min, max, mean }) cells.Append(',').Append(v.ToString("R", CultureInfo.InvariantCulture));
                        cells.Append(',').Append(asked.Length == 0 ? "" : why.Count == 0 ? "1" : "0").Append(',').Append(string.Join("; ", why).Replace(',', ' ')).Append('\n');
                    }
            _cells[name] = cells.ToString(); _frames[name] = _fr.ToString();
            File.AppendAllText(Path.Combine(Out, "cells.csv"), cells.ToString());
            if (name != "A2") { File.AppendAllText(Path.Combine(Out, "frames.csv"), _fr.ToString()); File.AppendAllText(Path.Combine(Out, "touch.csv"), _touches.ToString()); }   // (A2's are compared in memory)
            Object.Destroy(root);
            yield return null;
        }

        private static void Put(One p, string state, string m, float v)
        {
            if (!p.Probe.Samples.TryGetValue(state, out var by)) p.Probe.Samples[state] = by = new Dictionary<string, List<float>>();
            if (!by.TryGetValue(m, out var l)) by[m] = l = new List<float>();
            l.Add(v);
        }

        /// <summary>What the probe does not measure, for the frame just drawn: the knee and the weapon's grips as the gate's own Grips reads them; how fast the hip joints' and
        /// the shoulder joints' lines turn about up (rP, rS, degrees a second: the hand-overs; no limit is asked of them).</summary>
        private static void Extra(One p, string state)
        {
            _stepOff = Mathf.Max(_stepOff, Mathf.Abs(Time.deltaTime - 1f / 60f));
            Vector3 P(HumanBodyBones b) => p.A.GetBoneTransform(b).position;
            var hL = P(HumanBodyBones.LeftUpperLeg); var hR = P(HumanBodyBones.RightUpperLeg); var kL = P(HumanBodyBones.LeftLowerLeg); var kR = P(HumanBodyBones.RightLowerLeg);
            if (p.Probe.Counts(state, "Kb")) Put(p, state, "Kb", Mathf.Max(Vector3.Angle(kL - hL, P(HumanBodyBones.LeftFoot) - kL), Vector3.Angle(kR - hR, P(HumanBodyBones.RightFoot) - kR)));
            var f = p.View.Fighter;
            if (f.InHand && f.MainError >= 0f) Put(p, state, "WG1", f.MainError * 100f);
            if (f.OffError >= 0f) Put(p, state, "WG2", f.OffError * 100f);
            float Yaw(Vector3 l, Vector3 r) => Vector3.SignedAngle(Vector3.right, Vector3.ProjectOnPlane(r - l, Vector3.up), Vector3.up);
            float yp = Yaw(hL, hR), ys = Yaw(P(HumanBodyBones.LeftUpperArm), P(HumanBodyBones.RightUpperArm));
            if (p.At != null && Time.frameCount - _lastExtra <= 1) { Put(p, state, "rP", Mathf.Abs(Mathf.DeltaAngle(p.Yp, yp)) * 60f); Put(p, state, "rS", Mathf.Abs(Mathf.DeltaAngle(p.Ys, ys)) * 60f); }
            p.Yp = yp; p.Ys = ys; p.At = state;
        }

        private static IEnumerator Counted(IEnumerator inner, System.Action done) { try { while (inner.MoveNext()) yield return inner.Current; } finally { done(); } }

        private static IEnumerator Stage(List<One> people, Runner runner, string state, float hold, System.Func<AnimatedUnitView, IEnumerator> act)
        {
            // (a "pick9:" stage is one the gate waits through, HumanMotionGateTests.Fighting: the probe records nothing in it and keeps the last fight state's name, so that F3w's
            // 3 s front and the skin's 8 Hz count run on as they do there; this pick's own columns are still written)
            var waits = state.StartsWith("pick9:");
            foreach (var p in people) { p.Probe.BakeHz = 8f; p.Had = 0; if (waits) p.Probe.Kind = null; else { p.Probe.State = state; p.Probe.Kind = MotionProbe.K.Stand; } }
            var running = 0;
            if (act != null) foreach (var p in people) { running++; runner.StartCoroutine(Counted(act(p.View), () => running--)); }
            for (int n = Frames(hold), cap = Frames(25f), i = 0; (i < n || running > 0) && i < cap; i++)
            {
                yield return null;
                foreach (var p in people) Extra(p, state);
                _lastExtra = Time.frameCount;
                Touches(people, state, i);
                if (state.Contains("aim") || state.StartsWith("pick9:")) foreach (var p in people) Frame(p, state, i);
            }
            foreach (var p in people) p.Probe.Kind = null;
        }

        /// <summary>The aim, frame by frame (frames.csv): what plays and where in its loop, the upper arm's angle as the probe has just read it (A1), the elbow's way out by the
        /// clearance (each arm: its plane in degrees off the natural one, whether it cleared, its worst excess in cm; empty where it solved none) and the kick.</summary>
        private static void Frame(One p, string state, int i)
        {
            var f = p.View.Fighter; var a = f.Animator; var layer = a.GetLayerIndex(CombatMotion.FullLayer); var fading = a.IsInTransition(layer); var st = a.GetCurrentAnimatorStateInfo(layer);
            a.GetCurrentAnimatorClipInfo(layer, _info); var clip = _info.Count > 0 ? _info[0].clip : null;
            var aims = f.Current == "rifle_aim" && !fading; if (aims && state.StartsWith("combat:aim") && clip != _aim) _wrong++;
            var a1 = ""; if (p.Probe.Samples.TryGetValue(state, out var by) && by.TryGetValue("A1", out var v) && v.Count > p.Had) { p.Had = v.Count; a1 = F(v[^1]); }
            _fr.Append(_arm).Append(',').Append(p.Id).Append(',').Append(state.Substring(state.IndexOf(':') + 1)).Append(',').Append(i).Append(',').Append(f.Current).Append(',').Append(fading ? "1" : "0").Append(',').Append(F(st.normalizedTime)).Append(',')
               .Append(clip == null ? "" : F(clip.length)).Append(',').Append(a1).Append(Ways(p)).Append(',').Append(F(f.RecoilNow)).Append('\n');
        }

        private static string Ways(One p)
        {
            var c = p.View.Fighter.GetComponent<ArmClearance>(); if (c == null) return ",,,,,,";
            var on = Time.frameCount - c.HeldSolvedFrame <= 1; var o = c.HeldOut;
            string Side(bool solved, int i) => on && solved ? $",{F(o[i + 1])},{F(o[i + 2])},{F(o[i + 3])}" : ",,,";
            return Side(c.HeldSolvedR, 0) + Side(c.HeldSolvedL, 4);
        }

        /// <summary>Every person's deepest contact so far in a state, as it deepens (the probe keeps those over 0.5 cm): when, in what play, what touches what (touch.csv, the
        /// last line of a person and state the worst), so that a C1 cell that opens has its frame and its parts.</summary>
        private static void Touches(List<One> people, string state, int i)
        {
            foreach (var p in people)
            {
                if (!p.Probe.WorstClip.TryGetValue(state, out var w)) continue;
                var key = p.Id + state;
                if (_touch.TryGetValue(key, out var was) && was >= w.Item1) continue;
                _touch[key] = w.Item1;
                var f = p.View.Fighter; var layer = f.Animator.GetLayerIndex(CombatMotion.FullLayer);
                _touches.Append(_arm).Append(',').Append(p.Id).Append(',').Append(state).Append(',').Append(i).Append(',').Append(f.Current).Append(',').Append(f.Animator.IsInTransition(layer) ? "1" : "0").Append(',')
                    .Append(F(f.Animator.GetCurrentAnimatorStateInfo(layer).normalizedTime)).Append(',').Append(F(w.Item1 * 100f)).Append(',').Append(w.Item2.Replace(',', ' ').Replace('\n', ' ')).Append('\n');
            }
        }

        // ------------------------------------------------------------------------------------------- the film

        private const int Near = 640, Far = 320, Lines = 900;   // (pixels: cut from the gate's own fight capture, 900 lines high with the game's 28 degree lens, at 8 m and at 20 m)
        private static Camera _cam; private static RenderTexture _rtN, _rtF; private static Texture2D _txN, _txF; private static System.Action _draw;
        private static void Step() => _draw?.Invoke();

        private static void Picture(Vector3 focus, float dist, int px, RenderTexture rt, Texture2D tx, string file)
        {
            var rot = Quaternion.Euler(50f, 210f, 0f);
            _cam.transform.SetPositionAndRotation(focus - rot * Vector3.forward * dist, rot);
            _cam.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(14f * Mathf.Deg2Rad) * px / Lines) * Mathf.Rad2Deg; _cam.aspect = 1f;
            if (file == null) return;
            var req = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt };
            if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(_cam, req)) UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(_cam, req);
            else { _cam.targetTexture = rt; _cam.Render(); _cam.targetTexture = null; }
            var active = RenderTexture.active; RenderTexture.active = rt; tx.ReadPixels(new Rect(0, 0, px, px), 0, 0); RenderTexture.active = active;
            File.WriteAllBytes(file, tx.EncodeToJPG(88));
        }

        private static IEnumerator Film()
        {
            yield return Arms();
            var dir = Path.Combine(Out, "film"); Directory.CreateDirectory(dir);
            var csv = new StringBuilder("arm,person,frame,t,current,loop,recoil,muzzle_x,muzzle_y,left_x,left_y,right_x,right_y,head_x,head_y,shoulders_x,shoulders_y\n");
            AfterPasses.Step += Step;
            try
            {
                foreach (var id in new[] { "Male_Adult_08", "Female_Adult_01" })
                    foreach (var arm in new[] { _today, _new })
                    {
                        Blades(arm.F, arm.M);
                        yield return Fresh();
                        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) { c.enabled = false; c.tag = "Untagged"; }
                        var root = new GameObject("rifle aim film"); var runner = root.AddComponent<Runner>(); Ground(root.transform, true);
                        _cam = new GameObject("film camera").AddComponent<Camera>(); _cam.transform.SetParent(root.transform); _cam.enabled = false;
                        _cam.clearFlags = CameraClearFlags.SolidColor; _cam.backgroundColor = new Color(0.7f, 0.75f, 0.8f);
                        _rtN = new RenderTexture(Near, Near, 24, RenderTextureFormat.ARGB32); _rtF = new RenderTexture(Far, Far, 24, RenderTextureFormat.ARGB32);
                        _txN = new Texture2D(Near, Near, TextureFormat.RGB24, false); _txF = new Texture2D(Far, Far, TextureFormat.RGB24, false);
                        var s = Person(id, Vector3.zero, arm, root.transform, null);
                        for (var n = Frames(1f); n > 0; n--) yield return null;
                        Armed(s, arm, runner, new CombatFx(root.transform));
                        for (var n = Frames(1.2f); n > 0; n--) yield return null;
                        // (drawn in the frame's step after every pass has corrected the pose: AfterPasses; each picture from this frame's bones)
                        foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.forceMatrixRecalculationPerRender = true;
                        s.View.Unit.Watch = new Watch(); s.View.OnHold(Watch.Overwatch); runner.StartCoroutine(s.View.OnAim(s.View.Body.position + Vector3.forward * 8f));
                        for (var n = Frames(1.6f); n > 0; n--) yield return null;
                        int i = 0, shots = 0, off = 0; var f = s.View.Fighter; var layer = f.Animator.GetLayerIndex(CombatMotion.FullLayer);
                        _draw = () =>
                        {
                            if (i >= 360) return;
                            var take = i % 2 == 0; var focus = s.Go.transform.position + Vector3.up * 1.2f; string Name(string v) => take ? Path.Combine(dir, $"{id}_{(arm == _new ? "new" : "today")}_{v}_{i / 2:000}.jpg") : null;
                            if (take) Picture(focus, 20f, Far, _rtF, _txF, Name("20m"));
                            Picture(focus, OrbitRig.MinDistance, Near, _rtN, _txN, Name("8m")); if (take) shots++;
                            f.Animator.GetCurrentAnimatorClipInfo(layer, _info); if (f.Current != "rifle_aim" || _info.Count == 0 || _info[0].clip != arm.Aim) off++;
                            Vector3 B(HumanBodyBones b) => f.Animator.GetBoneTransform(b).position;
                            csv.Append(arm == _new ? "new," : "today,").Append(id).Append(',').Append(i).Append(',').Append(F(i / 60f)).Append(',').Append(f.Current).Append(',').Append(F(f.Animator.GetCurrentAnimatorStateInfo(layer).normalizedTime)).Append(',').Append(F(f.RecoilNow));
                            foreach (var at in new[] { f.Weapon.position + f.Weapon.forward * 0.55f, B(HumanBodyBones.LeftHand), B(HumanBodyBones.RightHand), B(HumanBodyBones.Head), (B(HumanBodyBones.LeftUpperArm) + B(HumanBodyBones.RightUpperArm)) * 0.5f })
                            { var q = _cam.WorldToViewportPoint(at); csv.Append(',').Append((q.x * Near).ToString("0.000", CultureInfo.InvariantCulture)).Append(',').Append(((1f - q.y) * Near).ToString("0.000", CultureInfo.InvariantCulture)); }
                            csv.Append('\n'); i++;
                        };
                        for (var n = 0; n < 720 && i < 360; n++) yield return null;
                        _draw = null;
                        Note($"film {id} {arm.Name}: {shots} pictures at each distance, {off} frames not on the arm's aim, step {F(Time.deltaTime * 60f)} of 1/60 s");
                        _rtN.Release(); _rtF.Release(); Object.Destroy(_rtN); Object.Destroy(_rtF); Object.Destroy(_txN); Object.Destroy(_txF);
                        Object.Destroy(root); yield return null;
                        if (shots != 180 || off > 0) throw new System.InvalidOperationException("the film is not of the arm's aim, or not whole");
                    }
            }
            finally { AfterPasses.Step -= Step; _draw = null; File.WriteAllText(Path.Combine(dir, "film.csv"), csv.ToString()); File.WriteAllText(Path.Combine(dir, "GATE_RED.txt"), "The people's gate is RED (main 00fab88b, 720 failing). Progress pictures for the coordinator, not a pass.\n"); }
        }

        /// <summary>A part run to its end or its first error, on the gate's step; Core's blades and the clock put back; what failed to run fails the test, what the people measured never does.</summary>
        private static IEnumerator Played(string what, System.Func<float, IEnumerator> part)
        {
            LogAssert.ignoreFailingMessages = true;
            var keep = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 60f; double f0 = AimBlades.Of("rifle_aim", true), m0 = AimBlades.Of("rifle_aim", false);
            var t0 = Time.realtimeSinceStartup; var end = "done"; Directory.CreateDirectory(Out);
            var stack = new Stack<IEnumerator>(); stack.Push(part(t0));
            while (stack.Count > 0)
            {
                object now;
                try
                {
                    if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
                    now = stack.Peek().Current;
                    if (now is IEnumerator deeper) { stack.Push(deeper); continue; }
                }
                catch (System.Exception e) { end = "ERROR " + e; break; }
                yield return now;
            }
            while (stack.Count > 0) (stack.Pop() as System.IDisposable)?.Dispose();
            Blades(f0, m0); Time.captureDeltaTime = keep;
            Note($"{what}: {end}, {Time.realtimeSinceStartup - t0:0} s");
            Assert.That(end, Is.EqualTo("done"));
        }
#endif

        /// <summary>The blades, each arm's, measured by the table's own test (AimBladeTableTests.WriteTheAimBladeTable) handed to the test framework as when it is run by name: today's first, as
        /// the check (V5), then the new clip's, which arm N plays with. The first launch drove it on this pick's own stack and got 2.082 and 1.681 for the table's 2.115 and 1.702 (the
        /// same least, most and count of frames): that way is measured once more beside it, today's clip, to show whether the driver is the cause. A miss (V5, 0.01) stops the cast and the film, once all three are written.</summary>
        [UnityTest, Order(0), Timeout(900000)]
        public IEnumerator TheBladesAsTheirTableMeasuresThem()
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            Directory.CreateDirectory(Path.Combine(Out, "land"));
            File.WriteAllText(Path.Combine(Out, "log.txt"), "");   // (the runner may play the launch again: each afresh)
            _given = false; _today = _new = null; MakeArms();
            var table = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "tools", "unity", "motion", "aim_blades.json"));
            double f0 = _today.F, m0 = _today.M; var ctl = _assets.Locomotion; var set = _assets.Combat;
            foreach (var (arm, flat) in new[] { (_today, false), (_new, false), (_today, true) })
            {
                // (the table's test takes the world's controller and set: given this arm's, in memory, while it runs)
                _assets.Locomotion = arm.Controller; _assets.Combat = arm.Set;
                var t = new AimBladeTableTests();
                File.Delete(table);
                try { yield return flat ? Flat(t.WriteTheAimBladeTable()) : t.WriteTheAimBladeTable(); }
                finally { _assets.Locomotion = ctl; _assets.Combat = set; }
                yield return t.CleanUp();
                var b = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(table))["blades"];
                double f = (double)b["f"]["deg"], m = (double)b["m"]["deg"];
                Note(string.Format(CultureInfo.InvariantCulture, "{0} {1}: women {2:0.000} ({3} frames), men {4:0.000} ({5} frames); compiled {6:0.000}, {7:0.000}", flat ? "on the pick's own stack, the blades" : "blades", arm.Name, f, (int)b["f"]["frames"], m, (int)b["m"]["frames"], f0, m0));
                File.Copy(table, Path.Combine(Out, "land", flat ? "aim_blades_today_own_stack.json" : arm == _new ? "aim_blades.json" : "aim_blades_today_again.json"), true);
                if (arm == _new) { arm.F = f; arm.M = m; } else if (!flat) _given = System.Math.Abs(f - f0) <= 0.01 && System.Math.Abs(m - m0) <= 0.01;
            }
#else
            yield break;
#endif
        }

        [UnityTest, Order(1), Timeout(14400000)]
        public IEnumerator TheAimLoopAgainstToday()
        {
#if UNITY_EDITOR
            Directory.CreateDirectory(Out);
            File.WriteAllText(Path.Combine(Out, "cells.csv"), "arm,person,state,measure,n,p2,p50,p98,min,max,mean,pass,why\n");
            File.WriteAllText(Path.Combine(Out, "frames.csv"), "arm,person,state,frame,current,fading,t,length,a1,planeR,clearR,overR,planeL,clearL,overL,recoil\n");
            File.WriteAllText(Path.Combine(Out, "touch.csv"), "arm,person,state,frame,current,fading,t,c1,what\n");
            yield return Played("the cast", Run);
#else
            yield break;
#endif
        }

        [UnityTest, Order(2), Timeout(3600000)]
        public IEnumerator TheHoldFilmedTodayBesideNew()
        {
#if UNITY_EDITOR
            yield return Played("the film", _ => Film());
#else
            yield break;
#endif
        }
    }
}
