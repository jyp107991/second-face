// TEMP pick 10 (m2rifle, 2026-12-22; wip/pick-rifle10 only, never to land): the men's throw behind a long gun that comes back to the long gun's ready
// (throw_long, landed as a landing would: LongThrowPickBuild), alone (L) and with the long gun's own hits and hold (LH), against today's (A) with a
// control (A2): all 79 people in the gate's batches, order and times for the rifle; and every other weapon's throw. It writes measurements, no
// verdict; PREREG_PICK10.txt says how they are read.
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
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
    public class ZLongThrowPickTests : IPrebuildSetup
    {
        private const string Tag = "TEMP pick10: ";
        private const float Lane = 7f, Budget = 15000f;   // real seconds
        private const int Whole = 9999, Blow = 150;       // frames whose skin is read every frame: a state's all; a hit's 2.5 s
        private static readonly string Out = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results", "riflepick10"));
        private sealed class Runner : MonoBehaviour { }
        private sealed class One { public string Id; public bool Female; public GameObject Go; public Animator A; public MotionProbe Probe, Fine; public AnimatedUnitView View; public Vector3 Home; public string At, Was, Seen; public float Yp, Ys; public int Had; }
        private static string F(float v) => v.ToString("0.####", CultureInfo.InvariantCulture);
        private static int Frames(float s) => Mathf.Max(1, Mathf.RoundToInt(s * 60f));
        private static void Note(string s) { Debug.Log(Tag + s); File.AppendAllText(Path.Combine(Out, "log.txt"), s + "\n"); }
        private static float HoldWeight(Fighter f) => typeof(Fighter).GetField("_holdW", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(f) is float v ? v : float.NaN;

        public void Setup()
        {
#if UNITY_EDITOR
            if (!EditorApplication.ExecuteMenuItem("Second Face/TEMP long throw pick")) Debug.LogError(Tag + "the editor's part did not run");
#endif
        }

        /// <summary>An arm's switches. A, A2: today's throw, hits and hold; L: the long gun's throw alone; LH: with the long gun's hits, their entry and the hold on the clip's shoulders (pick 8's H). No turn and no stand-off in any.</summary>
        private static void Switch(string arm)
        {
            CombatMotion.ThrowAsToday = !(arm is "L" or "LH"); CombatMotion.HitsAsToday = arm != "LH";
            LongGunStance.Off = arm != "LH"; LongGunStance.AimAsClip = LongGunStance.NoStandOff = LongGunStance.NoTurn = true; LongGunStance.ActorsUnwinding = false;
        }

        // (every "Animator.GotoState: State could not be found" the engine logs while a part runs, by arm)
        private static readonly Dictionary<string, int> _lost = new(); private static string _arm = "-";
        private static void Heard(string text, string trace, LogType type) { if (text != null && text.Contains("State could not be found")) _lost[_arm] = _lost.TryGetValue(_arm, out var n) ? n + 1 : 1; }

#if UNITY_EDITOR
        private static RocketboxCatalog _cat; private static WorldAssets _assets;

        private static void Load()
        {
            var build = Path.Combine(Out, "build.txt");
            if (!File.Exists(build) || !File.ReadAllText(build).StartsWith("OK")) throw new System.InvalidOperationException("the editor's part did not go through: see build.txt");
            _cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            _assets = AssetDatabase.LoadAssetAtPath<WorldAssets>("Assets/SecondFace/World/WorldAssets.asset");
            var today = AssetDatabase.LoadAssetAtPath<CombatSet>("Assets/SecondFace/Combat/Pick10/CombatSet_today.asset");
            if (_cat == null || _assets == null || _assets.Combat == null || _assets.Locomotion == null || today == null) throw new System.InvalidOperationException("no catalogue, world assets or fight's motion");
            if (Registry.Items.Count == 0)
            {
                var db = new ContentDb();
                foreach (var name in ContentDb.Registries) db.Load(name, File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "content", name + ".json")));
                Registry.Load(db);
            }
            // (main's own facts for main's clips, in memory, whatever machine built the set: only the three new clips' are this run's)
            var set = _assets.Combat; set.ClipOf("throw_long_m_cmu");
            var by = (Dictionary<string, CombatSet.ClipFacts>)typeof(CombatSet).GetField("_clips", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(set);
            foreach (var c in today.Clips) by[c.Name] = c;
            Note($"facts: {today.Clips.Length} clips as main has them, {by.Count - today.Clips.Length} new; states' clips without facts: {string.Join(", ", CombatMotion.States.SelectMany(s => new[] { s.ClipFor(false), s.ClipFor(true) }).Distinct().Where(c => !by.ContainsKey(c)))}");
        }

        /// <summary>A part run to its end or its first error, on the gate's step; the switches and the clock put back; what failed to run fails the test, what the people measured never does.</summary>
        private static IEnumerator Played(string what, System.Func<float, IEnumerator> part)
        {
            LogAssert.ignoreFailingMessages = true;
            var keep = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 60f;
            var t0 = Time.realtimeSinceStartup; var end = "done"; Directory.CreateDirectory(Out);
            _lost.Clear(); _arm = "-"; Application.logMessageReceived += Heard;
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
            Application.logMessageReceived -= Heard;
            CombatMotion.ThrowAsToday = CombatMotion.HitsAsToday = LongGunStance.Off = false; Time.captureDeltaTime = keep;
            Note($"{what}: states not found by the engine: {(_lost.Count == 0 ? "0" : string.Join(", ", _lost.Select(p => p.Key + " " + p.Value)))}");
            Note($"{what}: {end}, {Time.realtimeSinceStartup - t0:0} s");
            Assert.That(end, Is.EqualTo("done"));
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
            Load();
            var ids = _cat.People.Where(e => e != null && e.Prefab != null).Select(e => e.Id).OrderBy(s => s).ToArray();   // (the gate's own order)
            Note($"{ids.Length} people");
            for (var from = 0; from < ids.Length; from += 10)
            {
                var ten = ids.Skip(from).Take(10).ToArray();
                foreach (var arm in new[] { "A", "L", "LH", "A2" })
                {
                    if (Time.realtimeSinceStartup - t0 > Budget) throw new System.InvalidOperationException($"over its {Budget:0} s at person {from}, arm {arm}");
                    Switch(arm); _arm = arm;
                    yield return Batch(arm, ten, Rifle);
                    Note($"{arm} {from}-{from + ten.Length - 1} at {Time.realtimeSinceStartup - t0:0} s, step off 1/60 by at most {_stepOff:0.0e0} s");
                    if (_stepOff > 1e-4f) throw new System.InvalidOperationException("the frames are not 1/60 s: the launch runs on the machine's clock");
                    if (arm != "A2") continue;
                    // (the same setting twice gives the same numbers, to the last digit, or nothing can be read: a first batch that fails it ends the launch)
                    var off = Unlike(_cells["A"], _cells["A2"]); var offF = Unlike(_frames["A"], _frames["A2"]);
                    Note($"twins {from}: {off} of {_cells["A"].Count(c => c == '\n')} cells and {offF} of {_frames["A"].Count(c => c == '\n')} frames differ between A and A2");
                    if (from == 0 && off + offF > 0) throw new System.InvalidOperationException("A and A2 differ in the first batch: the harness is not repeatable, stopped");
                }
                // (every other weapon's throw, on bodies of their own: nothing of it may change)
                foreach (var arm in new[] { "A", "L", "LH" })
                {
                    if (Time.realtimeSinceStartup - t0 > Budget) throw new System.InvalidOperationException($"over its {Budget:0} s at person {from}, the other weapons, arm {arm}");
                    Switch(arm); _arm = arm;
                    yield return Batch(arm, ten, Others);
                    if (arm == "A") { _cells["others"] = _cells["A"]; _frames["others"] = _frames["A"]; continue; }
                    Note($"others {from} {arm} at {Time.realtimeSinceStartup - t0:0} s: {Unlike(_cells["others"], _cells[arm])} of {_cells["others"].Count(c => c == '\n')} cells and {Unlike(_frames["others"], _frames[arm])} of {_frames["others"].Count(c => c == '\n')} frames differ from A");
                }
            }
        }

        private static float _stepOff; private static int _lastExtra = -9; private static StringBuilder _fr, _plays, _soles;
        private static readonly Vector3 Ahead = Vector3.forward * 8f;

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

        private static IEnumerator Fresh()
        {
            yield return BootTests.Clear();
            // (from the same phase of the physics clock every time, as the gate's hand-over)
            for (var w = 0; w < 6 && !GateClock.Class0(Time.timeAsDouble - Time.fixedTimeAsDouble, 1, Time.fixedDeltaTime, Time.captureDeltaTime); w++) yield return null;
            Random.InitState(20261222); _stepOff = 0f; _lastExtra = -9;
        }

        private static One Person(string id, Vector3 at, Transform root, Collider ground)
        {
            var go = Object.Instantiate(_cat.Get(id), at, Quaternion.identity, root);
            go.name = "gate_" + id;
            var p = RbPeople.Of(id);
            RbDress.Apply(go, RbPeople.DyesFor(p, "gate_" + id, p?.Roles?.FirstOrDefault() ?? "settler", null));
            var a = go.GetComponentInChildren<Animator>();
            var amb = PeopleService.Animate(a, _assets.Locomotion, id, p?.Male ?? true);
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (amb != null) amb.MinGap = amb.MaxGap = 1e6f;
            var s = new One { Id = id, Female = !(p?.Male ?? true), Go = go, A = a, Home = go.transform.position };
            if (ground == null) return s;
            MotionProbe Probe()
            {
                var m = a.gameObject.AddComponent<MotionProbe>(); m.Person = id; m.Ground = new[] { ground };
                if (!m.Calibrate()) throw new System.InvalidOperationException($"{id}: {m.Error}");
                return m;
            }
            // (two: the gate's own, at its own names and its own count of frames, never touched; and one that reads the skin every frame of the throw and the hits)
            s.Probe = Probe(); s.Fine = Probe(); s.Fine.BakeHz = 60f; s.Fine.Kind = null; s.Probe.FaceTarget = s.Fine.FaceTarget = Ahead;
            return s;
        }

        private static void Armed(One s, MonoBehaviour runner, CombatFx fx, string item)
        {
            var inv = Inv.Empty();
            if (item != null) { Inv.AddItem(inv, Inv.MakeItem(item)); Inv.Equip(inv, 0); }
            var u = new BattleUnit { C = new Combatant { Id = s.Id, Name = s.Id, Team = "gate", Sheet = Sheet.Empty(s.Id), Inv = inv, Ap = 8, Morale = 60 } };
            u.Place(0, 0);
            s.View = CombatViews.ForBody(u, s.Go.transform, runner, fx, _assets.Combat, s.Female, theirs: false);
            if (s.View == null) throw new System.InvalidOperationException($"no view for {s.Id}");
        }

        private static IEnumerator Throwing(AnimatedUnitView v)
        {
            var arc = new List<Vector3>();
            PlaceholderUnitView.ArcPoints(v.Body.position + Vector3.up * 1.5f, v.Body.position + Ahead, arc);
            yield return v.OnThrow(arc, "w_frag");
            for (var n = Frames(0.8f); n > 0; n--) yield return null;
        }

        private static IEnumerator Batch(string arm, string[] ids, System.Func<List<One>, Runner, CombatFx, IEnumerator> plays)
        {
            yield return Fresh();
            var root = new GameObject("long throw pick"); var runner = root.AddComponent<Runner>();
            var ground = Ground(root.transform, false).GetComponent<Collider>();
            var people = new List<One>();
            for (var i = 0; i < ids.Length; i++) people.Add(Person(ids[i], new Vector3((i - (ids.Length - 1) * 0.5f) * Lane, 0f, 0f), root.transform, ground));
            for (var n = Frames(1f); n > 0; n--) yield return null;
            _touch.Clear(); _touches.Clear(); _fr = new StringBuilder(); _plays = new StringBuilder(); _soles = new StringBuilder(); _who = arm;
            yield return plays(people, runner, new CombatFx(root.transform));
            var cells = new StringBuilder();
            foreach (var s in people)
                foreach (var (state, measures) in s.Probe.Samples)
                    foreach (var (m, vals) in measures)
                    {
                        if (vals.Count == 0) continue;
                        // (every measure recorded; judged where the gate has a limit for it in this state, else its pass is left empty)
                        var asked = state.StartsWith("combat:") ? HumanMotionGateTests.LimitsFor(state).Where(l => l.M == m).ToArray() : System.Array.Empty<HumanMotionGateTests.Lim>();
                        var lim = asked.Length > 0 ? asked[0] : new HumanMotionGateTests.Lim { M = m, Lo = float.NegativeInfinity, Hi = float.PositiveInfinity, CapLo = float.NegativeInfinity, CapHi = float.PositiveInfinity, MeanMax = float.PositiveInfinity, Over = float.PositiveInfinity, OverFrac = float.PositiveInfinity };
                        var why = HumanMotionGateTests.Judge(lim, vals, out var p2, out var p50, out var p98, out var min, out var max, out var mean, out _);
                        cells.Append(arm).Append(',').Append(s.Id).Append(',').Append(state).Append(',').Append(m).Append(',').Append(vals.Count).Append(',').Append(F(p2)).Append(',').Append(F(p50)).Append(',').Append(F(p98))
                             .Append(',').Append(F(min)).Append(',').Append(F(max)).Append(',').Append(F(mean)).Append(',').Append(asked.Length == 0 ? "" : why.Count == 0 ? "1" : "0").Append(',').Append(string.Join("; ", why).Replace(',', ' ')).Append('\n');
                    }
            _cells[arm] = cells.ToString(); _frames[arm] = _fr.ToString();
            File.AppendAllText(Path.Combine(Out, "cells.csv"), cells.ToString());
            File.AppendAllText(Path.Combine(Out, "frames.csv"), _fr.ToString());
            File.AppendAllText(Path.Combine(Out, "touch.csv"), _touches.ToString());
            File.AppendAllText(Path.Combine(Out, "plays.csv"), _plays.ToString());
            File.AppendAllText(Path.Combine(Out, "soles.csv"), _soles.ToString());
            Object.Destroy(root);
            yield return null;
        }

        /// <summary>The gate's own order and times for the rifle (HumanMotionGateTests.Fighting), to its hit inside the throw; what it waits through is recorded too, under names of the
        /// pick's own (no limit is asked of them). Then the ready after the hit, a hit to the head, and a second throw played out to the ready.</summary>
        private static IEnumerator Rifle(List<One> people, Runner runner, CombatFx fx)
        {
            foreach (var s in people) Armed(s, runner, fx, "w_carbine556");
            for (var n = Frames(1.2f); n > 0; n--) yield return null;
            IEnumerator Then(System.Action act, float t) { act(); for (var n = Frames(t); n > 0; n--) yield return null; }
            IEnumerator Shoot(AnimatedUnitView v, int rounds) { for (var i = 0; i < rounds; i++) yield return v.OnFire(v.Body.position + Ahead + Vector3.up * 1.1f, true, i, rounds); }
            void Place(Vector3 offset) { foreach (var s in people) { s.Go.transform.SetPositionAndRotation(s.Home + offset, Quaternion.identity); s.Probe.FrontBreak(); s.Fine.FrontBreak(); } }
            yield return Stage(people, runner, "combat:ready:rifle", 3f, null);
            foreach (var s in people) { s.View.Unit.Watch = new Watch(); s.View.OnHold(Watch.Overwatch); runner.StartCoroutine(s.View.OnAim(s.View.Body.position + Ahead)); }
            yield return Stage(people, runner, "pick5:raise", 1.6f, null);
            yield return Stage(people, runner, "combat:aim:rifle", 2.5f, null);
            yield return Stage(people, runner, "combat:aim:rifle_shot", 0f, v => Shoot(v, 1));
            yield return Stage(people, runner, "combat:aim:rifle_burst", 0f, v => Shoot(v, 3));
            foreach (var s in people) s.View.Unit.Watch = null;
            yield return Stage(people, runner, "pick5:lower", 2f, null);
            yield return Stage(people, runner, "combat:reload:rifle", 0f, v => v.OnReload());
            Place(new Vector3(0f, 0f, -30f));
            foreach (var s in people) s.View.Fighter.Locomote(true, false);
            yield return Stage(people, runner, "pick5:walk_off", 0.5f, null);
            {
                foreach (var s in people) { s.Probe.State = "combat:carry:rifle"; s.Probe.Kind = MotionProbe.K.Walk; }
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
                }
                foreach (var s in people) { s.A.SetFloat("Speed", 0f); s.Probe.Kind = null; s.View.Fighter.Locomote(false, false); }
            }
            Place(Vector3.zero);
            for (var n = Frames(1.2f); n > 0; n--) yield return null;
            yield return Stage(people, runner, "combat:crouch:rifle", 3.5f, v => Then(() => v.OnStance("crouch"), 0.1f));
            foreach (var s in people) s.View.OnStance("stand");
            yield return Stage(people, runner, "pick5:crouch_up", 0.5f, null);
            for (var i = 0; i < Frames(5f) && people.Any(s => s.View.Fighter.Current != null && s.View.Fighter.Current.StartsWith("cover_rise")); i++) yield return null;
            for (var n = Frames(0.7f); n > 0; n--) yield return null;
            yield return Stage(people, runner, "combat:throw:rifle", 0f, Throwing, Whole);
            yield return Stage(people, runner, "combat:hit:rifle", 2.5f, v => Then(() => v.OnHit(v.Body.position + Ahead, "torso", "crit"), 0.1f), Blow);
            yield return Stage(people, runner, "pick5:ready_after", 2f, null);
            yield return Stage(people, runner, "combat:hit:rifle_head", 2.5f, v => Then(() => v.OnHit(v.Body.position + Ahead, "head", "crit"), 0.1f), 90);
            yield return Stage(people, runner, "combat:throw:rifle_out", 0f, Throwing);
            yield return Stage(people, runner, "pick10:throw_end:rifle", 0.8f, null, Whole);
            yield return Stage(people, runner, "combat:ready:rifle_thrown", 2.5f, null);
        }

        private static IEnumerator Others(List<One> people, Runner runner, CombatFx fx)
        {
            foreach (var (item, arms) in new[] { ("w_pistol9", "pistol"), ("w_machete", "melee"), ((string)null, "unarmed"), ("w_sledge", "club2") })
            {
                foreach (var s in people) Armed(s, runner, fx, item);
                for (var n = Frames(1.2f); n > 0; n--) yield return null;
                yield return Stage(people, runner, $"combat:throw:{arms}", 0f, Throwing);
                yield return Stage(people, runner, $"pick10:throw_end:{arms}", 0.8f, null);
                yield return Stage(people, runner, $"combat:{(arms is "unarmed" or "melee" ? "guard" : "ready")}:{arms}_thrown", 2f, null);
            }
        }

        private static void Put(One p, string state, string m, float v)
        {
            if (!p.Probe.Samples.TryGetValue(state, out var by)) p.Probe.Samples[state] = by = new Dictionary<string, List<float>>();
            if (!by.TryGetValue(m, out var l)) by[m] = l = new List<float>();
            l.Add(v);
        }

        /// <summary>What the probe does not measure, for the frame just drawn: the knee and the weapon's grips as the gate's own Grips reads them; the hip joints' and the shoulder
        /// joints' lines about up (yP, yS, degrees) and how fast they turn (rP, rS, degrees a second: the hand-overs).</summary>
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
            Put(p, state, "yP", yp); Put(p, state, "yS", ys); Put(p, state, "sY", f.StandYaw); Put(p, state, "sO", f.StandOff * 100f);
            // (the first frame of a state is timed against the last frame of the one before it: Extra runs through every recorded state)
            if (p.At != null && Time.frameCount - _lastExtra <= 1) { Put(p, state, "rP", Mathf.Abs(Mathf.DeltaAngle(p.Yp, yp)) * 60f); Put(p, state, "rS", Mathf.Abs(Mathf.DeltaAngle(p.Ys, ys)) * 60f); }
            p.Yp = yp; p.Ys = ys; p.At = state;
            if (f.Current != p.Was) { p.Seen += (p.Seen.Length > 0 ? ">" : "") + f.Current; p.Was = f.Current; }
        }

        private static IEnumerator Counted(IEnumerator inner, System.Action done) { try { while (inner.MoveNext()) yield return inner.Current; } finally { done(); } }

        /// <summary>A state recorded as the gate records it (its names, its 8 readings of the skin a second); for its first <paramref name="dense"/> frames the second probe reads the skin
        /// every frame into a list of its own (frames.csv).</summary>
        private static IEnumerator Stage(List<One> people, Runner runner, string state, float hold, System.Func<AnimatedUnitView, IEnumerator> act, int dense = 0)
        {
            foreach (var p in people)
            {
                // (what the gate only waits through stays unmeasured: its count of frames stands still there, so that from the walk on it falls on the gate's own frames)
                p.Probe.State = state; p.Probe.Kind = state.StartsWith("combat:") ? MotionProbe.K.Stand : null; p.Seen = ""; p.Was = null;
                p.Fine.State = state; p.Fine.Kind = dense > 0 ? MotionProbe.K.Stand : null; p.Had = p.Fine.Samples.TryGetValue(state, out var b0) && b0.TryGetValue("C1", out var v0) ? v0.Count : 0;
            }
            var running = 0;
            if (act != null) foreach (var p in people) { running++; runner.StartCoroutine(Counted(act(p.View), () => running--)); }
            for (int n = Frames(hold), cap = Frames(25f), i = 0; (i < n || running > 0) && i < cap; i++)
            {
                yield return null;
                foreach (var p in people)
                {
                    Extra(p, state);
                    Touch(p, p.Probe, state, i, "8");
                    if (i >= dense) continue;
                    Touch(p, p.Fine, state, i, "60");
                    var c1 = float.NaN;
                    if (p.Fine.Samples.TryGetValue(state, out var by) && by.TryGetValue("C1", out var v) && v.Count > p.Had) { p.Had = v.Count; c1 = v[^1]; }
                    var a = p.View.Fighter.Animator; var layer = a.GetLayerIndex(CombatMotion.FullLayer);
                    _fr.Append(_who).Append(',').Append(p.Id).Append(',').Append(state).Append(',').Append(i).Append(',').Append(p.View.Fighter.Current).Append(',').Append(a.IsInTransition(layer) ? "1" : "0").Append(',').Append(F(a.GetCurrentAnimatorStateInfo(layer).normalizedTime)).Append(',')
                       .Append(float.IsNaN(c1) ? "" : F(c1)).Append(',').Append(F(HoldWeight(p.View.Fighter))).Append(',').Append(F(p.Yp)).Append(',').Append(F(p.Ys)).Append('\n');
                    if (i == dense - 1) p.Fine.Kind = null;
                }
                _lastExtra = Time.frameCount;
            }
            if (dense > 0) foreach (var p in people) Soles(p, state);
            foreach (var p in people) { p.Probe.Kind = p.Fine.Kind = null; _plays.Append(_who).Append(',').Append(p.Id).Append(',').Append(p.Female ? "f" : "m").Append(',').Append(state).Append(',').Append(p.Seen).Append('\n'); }
        }

        /// <summary>The soles as the gate reads them (F1 the lower of heel and ball, F2 the heel over the ball, of a planted foot), for every frame the second probe read: the gate's 8 readings a
        /// second fall on one frame in seven, and its F1 in the throw stands within 0.01-0.4 cm of the line on the frames it happens to read (soles.csv).</summary>
        private static void Soles(One p, string state)
        {
            const BindingFlags own = BindingFlags.Instance | BindingFlags.NonPublic;
            var now = (List<(int Side, int At, float Hh, float Bh, bool Held)>)typeof(MotionProbe).GetField("_soleNow", own).GetValue(p.Fine);
            var visit = (List<MotionProbe.Foot>)typeof(MotionProbe).GetField("_f4Now", own).GetValue(p.Fine);
            var planted = new[] { MotionProbe.PlantedOf(visit, 0, 60f), MotionProbe.PlantedOf(visit, 1, 60f) };
            foreach (var r in now)
                if (r.At < planted[r.Side].Length && planted[r.Side][r.At])
                    _soles.Append(_who).Append(',').Append(p.Id).Append(',').Append(state).Append(',').Append(r.Side == 0 ? 'L' : 'R').Append(',').Append(r.At).Append(',').Append(F(MotionProbe.ContactHeight(r.Hh, r.Bh))).Append(',').Append(F(r.Hh - r.Bh)).Append('\n');
        }

        /// <summary>Every person's deepest contact so far in a state, as it deepens (each probe keeps those over 0.5 cm; metres): when, in what play, what touches what, so that a cell that
        /// opens has its frame and its parts (touch.csv, the last line of a person, state and probe the worst).</summary>
        private static void Touch(One p, MotionProbe probe, string state, int i, string hz)
        {
            if (!probe.WorstClip.TryGetValue(state, out var w)) return;
            var key = p.Id + state + hz; if (_touch.TryGetValue(key, out var was) && was >= w.Item1) return;
            _touch[key] = w.Item1;
            var f = p.View.Fighter; var a = f.Animator; var layer = a.GetLayerIndex(CombatMotion.FullLayer);
            _touches.Append(_who).Append(',').Append(p.Id).Append(',').Append(state).Append(',').Append(hz).Append(',').Append(i).Append(',').Append(f.Current).Append(',').Append(a.IsInTransition(layer) ? "1" : "0").Append(',').Append(F(a.GetCurrentAnimatorStateInfo(layer).normalizedTime)).Append(',')
                .Append(F(w.Item1 * 100f)).Append(',').Append(F(HoldWeight(f))).Append(',').Append(w.Item2.Replace(',', ' ').Replace('\n', ' ')).Append('\n');
        }
        private static string _who;
        private static readonly Dictionary<string, float> _touch = new(); private static readonly StringBuilder _touches = new();

        // ------------------------------------------------------------------------------------------- the film

        private const int Near = 640, Lines = 900;   // (pixels: cut from the gate's own fight capture, 900 lines high with the game's 28 degree lens, at 8 m)
        private static Camera _cam; private static RenderTexture _rt; private static Texture2D _tx; private static System.Action _draw;
        private static void Step() => _draw?.Invoke();

        private static void Picture(Vector3 focus, string file)
        {
            var rot = Quaternion.Euler(50f, 210f, 0f);
            _cam.transform.SetPositionAndRotation(focus - rot * Vector3.forward * OrbitRig.MinDistance, rot);
            _cam.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(14f * Mathf.Deg2Rad) * Near / Lines) * Mathf.Rad2Deg; _cam.aspect = 1f;
            var req = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = _rt };
            if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(_cam, req)) UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(_cam, req);
            else { _cam.targetTexture = _rt; _cam.Render(); _cam.targetTexture = null; }
            var active = RenderTexture.active; RenderTexture.active = _rt; _tx.ReadPixels(new Rect(0, 0, Near, Near), 0, 0); RenderTexture.active = active;
            File.WriteAllBytes(file, _tx.EncodeToJPG(88));
        }

        /// <summary>A man of each skeleton's kind, from the ready through the throw: hit where the gate hits him, and left to come back to the ready; today's, and with both; 30 pictures a second.</summary>
        private static IEnumerator Film()
        {
            Load();
            var dir = Path.Combine(Out, "film"); Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "GATE_RED.txt"), "The people's gate is RED (main 00fab88b, 720 failing). Progress pictures for the work in hand, never presented as passing.\n");
            AfterPasses.Step += Step;
            try
            {
                foreach (var id in new[] { "Male_Adult_08", "Male_Adult_01" })
                    foreach (var hit in new[] { true, false })
                        foreach (var arm in new[] { "A", "LH" })
                        {
                            Switch(arm); _arm = arm;
                            yield return Fresh();
                            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) { c.enabled = false; c.tag = "Untagged"; }
                            var root = new GameObject("long throw film"); var runner = root.AddComponent<Runner>(); Ground(root.transform, true);
                            _cam = new GameObject("film camera").AddComponent<Camera>(); _cam.transform.SetParent(root.transform); _cam.enabled = false;
                            _cam.clearFlags = CameraClearFlags.SolidColor; _cam.backgroundColor = new Color(0.7f, 0.75f, 0.8f);
                            _rt = new RenderTexture(Near, Near, 24, RenderTextureFormat.ARGB32); _tx = new Texture2D(Near, Near, TextureFormat.RGB24, false);
                            var s = Person(id, Vector3.zero, root.transform, null);
                            for (var n = Frames(1f); n > 0; n--) yield return null;
                            Armed(s, runner, new CombatFx(root.transform), "w_carbine556");
                            for (var n = Frames(1.7f); n > 0; n--) yield return null;
                            foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.forceMatrixRecalculationPerRender = true;
                            int i = 0, shots = 0; var on = true; var seen = ""; string was = null;
                            // (drawn in the frame's step after every pass has corrected the pose: AfterPasses; each picture from this frame's bones)
                            _draw = () =>
                            {
                                if (s.View.Fighter.Current != was) { was = s.View.Fighter.Current; seen += (seen.Length > 0 ? ">" : "") + was + "@" + i; }
                                if (i % 2 == 0) { Picture(s.Go.transform.position + Vector3.up * 1.2f, Path.Combine(dir, $"{id}_{(hit ? "hit" : "out")}_{(arm == "A" ? "today" : "new")}_{i / 2:000}.jpg")); shots++; }
                                i++;
                            };
                            runner.StartCoroutine(Counted(Throwing(s.View), () => on = false));
                            while (on && i < 900) yield return null;
                            if (hit) s.View.OnHit(s.View.Body.position + Ahead, "torso", "crit");
                            for (var n = Frames(hit ? 1.8f : 1.4f); n > 0; n--) yield return null;
                            _draw = null;
                            Note($"film {id} {(hit ? "hit" : "out")} {arm}: {shots} pictures, {seen}");
                            _rt.Release(); Object.Destroy(_rt); Object.Destroy(_tx); Object.Destroy(root); yield return null;
                        }
            }
            finally { AfterPasses.Step -= Step; _draw = null; }
        }
#endif

        [UnityTest, Order(1), Timeout(16200000)]
        public IEnumerator TheLongGunsThrowAgainstToday()
        {
#if UNITY_EDITOR
            Directory.CreateDirectory(Out);
            File.WriteAllText(Path.Combine(Out, "log.txt"), "");   // (the runner may play the launch again: each afresh)
            File.WriteAllText(Path.Combine(Out, "cells.csv"), "arm,person,state,measure,n,p2,p50,p98,min,max,mean,pass,why\n");
            File.WriteAllText(Path.Combine(Out, "frames.csv"), "arm,person,state,frame,current,fading,t,c1,holdW,yP,yS\n");
            File.WriteAllText(Path.Combine(Out, "touch.csv"), "arm,person,state,hz,frame,current,fading,t,c1,holdW,what\n");
            File.WriteAllText(Path.Combine(Out, "plays.csv"), "arm,person,sex,state,plays\n");
            File.WriteAllText(Path.Combine(Out, "soles.csv"), "arm,person,state,side,frame,f1,f2\n");
            yield return Played("the cast", Run);
#else
            yield break;
#endif
        }

        [UnityTest, Order(2), Timeout(1800000)]
        public IEnumerator TheThrowFilmedTodayBesideNew()
        {
#if UNITY_EDITOR
            yield return Played("the film", _ => Film());
#else
            yield break;
#endif
        }
    }
}
