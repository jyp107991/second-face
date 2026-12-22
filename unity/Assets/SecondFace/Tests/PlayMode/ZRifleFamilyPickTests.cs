// TEMP pick (m2rifle, 2026-12-22; wip/pick-rifle5 only, never merged): the long gun's family turned at run time (Core LongGunStance), the ready
// hold on the clip's shoulders and the rifle's own hit with the ready's hold on its arms, against today's, all 79 people, both arms and a
// control in one launch, in the gate's own order of states. It writes measurements, no verdict; PREREG_PICK5.txt says how they are read.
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
    public class ZRifleFamilyPickTests : IPrebuildSetup
    {
        private const string Tag = "TEMP pick5: ";
        private const string Torso = "hit_front_torso_long_u_built", Head = "hit_front_head_long_u_built";
        private const float Lane = 7f, Budget = 14000f;   // real seconds
        private const int Dense = 90;                     // frames of a hit whose skin is read every frame

        private sealed class Runner : MonoBehaviour { }
        private sealed class One { public string Id; public GameObject Go; public Animator A; public MotionProbe Probe; public AnimatedUnitView View; public Vector3 Home; public string At; public float Yp, Ys; }

        [System.Serializable] private sealed class Baked { public CombatSet.ClipFacts[] Clips = new CombatSet.ClipFacts[0]; public string Error = ""; }

        private static string F(float v) => v.ToString("0.####", CultureInfo.InvariantCulture);
        private static void Say(string s) => Debug.Log(Tag + s);
        private static string BakedPath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "pick5_facts.json"));
        private static readonly string Out = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results", "riflepick6"));
        private static float HoldWeight(Fighter f) => typeof(Fighter).GetField("_holdW", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(f) is float v ? v : float.NaN;
        private static int Frames(float s) => Mathf.Max(1, Mathf.RoundToInt(s * 60f));

        /// <summary>The two hit states as arm B plays them: the rifle's own take for both sexes, the gun held through it.</summary>
        private static System.Action SwapStates()
        {
            var back = new List<System.Action>();
            foreach (var (state, clip) in new[] { ("hit_front", Torso), ("hit_head", Head) })
            {
                var s = CombatMotion.State(state); var (c, f, h) = (s.Clip, s.ClipF, s.Hands);
                back.Add(() => { s.Clip = c; s.ClipF = f; s.Hands = h; });
                s.Clip = s.ClipF = clip; s.Hands = HandsIk.Hold;
            }
            return () => { foreach (var a in back) a(); };
        }

#if UNITY_EDITOR
        private static AnimationClip ClipOf(string name) =>
            AssetDatabase.LoadAllAssetsAtPath($"{CombatMotion.Folder}/{name}.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
#endif

        /// <summary>Before play mode: the two clips' import finished (MotionImportPostprocessor.Configure, which an import only asks for
        /// later) and their facts baked by the landing's own bake (CombatAnimatorBuild.Facts, Turns: every clip, since a clip's standing
        /// foot is read among its trial's), kept in a file of the project's Temp. No asset is changed.</summary>
        public void Setup()
        {
#if UNITY_EDITOR
            var baked = new Baked();
            System.Action back = null;
            try
            {
                var ed = System.AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "SecondFace.Editor");
                var configure = ed.GetType("SecondFace.EditorTools.MotionImportPostprocessor", true).GetMethod("Configure", new[] { typeof(string) });
                foreach (var n in new[] { Torso, Head })
                {
                    var did = configure.Invoke(null, new object[] { $"{CombatMotion.Folder}/{n}.fbx" });
                    var c = ClipOf(n);
                    Say($"import {n}: configured now {did}, clip {(c == null ? "NONE" : F(c.length) + " s, humanoid " + c.humanMotion)}, stance curves {(c == null ? "" : string.Join(",", AnimationUtility.GetCurveBindings(c).Where(b => b.propertyName.StartsWith("Stance")).Select(b => b.propertyName)))}");
                }
                // (the two clips beside every landed one, as a landing would have them: put, for the bake alone, on a full-body state
                // whose own clips other full-body states play too, so that no landed clip leaves the standing-foot pools)
                var full = CombatMotion.States.Where(s => s.Layer == CombatMotion.FullLayer).ToArray();
                var host = full.First(s => new[] { s.ClipFor(false), s.ClipFor(true) }.All(c => full.Any(o => o != s && (o.ClipFor(false) == c || o.ClipFor(true) == c))));
                var (hc, hf) = (host.Clip, host.ClipF);
                back = () => { host.Clip = hc; host.ClipF = hf; };
                host.Clip = Torso; host.ClipF = Head;
                Say($"facts baked with the clips on {host.Name}'s place");
                var build = ed.GetType("SecondFace.EditorTools.CombatAnimatorBuild", true);
                var facts = (CombatSet.ClipFacts[])build.GetMethod("Facts", new System.Type[0]).Invoke(null, null);
                build.GetMethod("Turns", new[] { typeof(CombatSet.ClipFacts[]) }).Invoke(null, new object[] { facts });
                baked.Clips = facts.Where(f => f.Name is Torso or Head).ToArray();
                Say("facts " + string.Join(" | ", baked.Clips.Select(f => $"{f.Name}: {F(f.Length)} s, {f.Turns.Length} skeletons, downL {string.Join("-", f.DownL.Select(F))}, downR {string.Join("-", f.DownR.Select(F))}")));
            }
            catch (System.Exception e) { baked.Error = (e.InnerException ?? e).ToString(); Say("ERROR in the setup: " + baked.Error); }
            finally { back?.Invoke(); }
            Directory.CreateDirectory(Path.GetDirectoryName(BakedPath));
            File.WriteAllText(BakedPath, JsonUtility.ToJson(baked));
#endif
        }

        [UnityTest, Timeout(14400000)]
        public IEnumerator RifleFamilyAgainstToday()
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            var keep = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 60f;
            var t0 = Time.realtimeSinceStartup; var end = "done";
            Directory.CreateDirectory(Out);
            File.WriteAllText(Path.Combine(Out, "cells.csv"), "arm,person,state,measure,n,p2,p50,p98,min,max,mean,pass,why\n");
            File.WriteAllText(Path.Combine(Out, "frames.csv"), "arm,person,hit,frame,c1,holdW,state,where\n");
            File.WriteAllText(Path.Combine(Out, "log.txt"), "");
            var stack = new Stack<IEnumerator>(); stack.Push(Run(t0));
            while (stack.Count > 0)
            {
                object now;
                try
                {
                    var top = stack.Peek();
                    if (!top.MoveNext()) { stack.Pop(); continue; }
                    now = top.Current;
                    if (now is IEnumerator deeper) { stack.Push(deeper); continue; }
                }
                catch (System.Exception e) { end = "ERROR " + e; break; }
                yield return now;
            }
            _back?.Invoke(); _back = null; LongGunStance.Off = LongGunStance.NoStandOff = false;
            Time.captureDeltaTime = keep;
            Note($"{end}, {Time.realtimeSinceStartup - t0:0} s");
            // (what failed to run fails the test; what the people measured never does)
            Assert.That(end, Is.EqualTo("done"));
#else
            yield break;
#endif
        }

        private static System.Action _back;
        private static float _stepOff;
        private static readonly Dictionary<string, string> _cells = new(), _frames = new();
        /// <summary>How many lines of two arms' records differ (their first field, the arm's name, left out).</summary>
        private static int Unlike(string a, string b)
        {
            var x = a.Split('\n'); var y = b.Split('\n'); var n = Mathf.Abs(x.Length - y.Length);
            for (var i = 0; i < Mathf.Min(x.Length, y.Length); i++) if (x[i].Substring(x[i].IndexOf(',') + 1) != y[i].Substring(y[i].IndexOf(',') + 1)) n++;
            return n;
        }
        private static void Note(string s) { Say(s); File.AppendAllText(Path.Combine(Out, "log.txt"), s + "\n"); }

#if UNITY_EDITOR
        private static IEnumerator Run(float t0)
        {
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var assets = AssetDatabase.LoadAssetAtPath<WorldAssets>("Assets/SecondFace/World/WorldAssets.asset");
            if (cat == null || assets == null || assets.Combat == null || assets.Locomotion == null) throw new System.InvalidOperationException("no catalogue, world assets or fight's motion");
            if (Registry.Items.Count == 0)
            {
                var db = new ContentDb();
                foreach (var name in ContentDb.Registries) db.Load(name, File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "content", name + ".json")));
                Registry.Load(db);
            }
            var baked = JsonUtility.FromJson<Baked>(File.ReadAllText(BakedPath));
            if (!string.IsNullOrEmpty(baked.Error) || baked.Clips.Length != 2 || baked.Clips.Any(c => c.Turns.Length == 0)) throw new System.InvalidOperationException("the new clips' facts were not baked: " + baked.Error);
            // the rifle's facts beside the set's, in memory (asked for only by arm B's states)
            var set = assets.Combat; set.ClipOf(Torso);
            var byName = (Dictionary<string, CombatSet.ClipFacts>)typeof(CombatSet).GetField("_clips", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(set);
            foreach (var f in baked.Clips) byName[f.Name] = f;
            // the controller with the rifle's two clips in the hit states' places
            var ours = new AnimatorOverrideController(assets.Locomotion) { name = "pick5" };
            var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>(); ours.GetOverrides(pairs);
            var swap = new Dictionary<AnimationClip, AnimationClip>();
            foreach (var (state, clip) in new[] { ("hit_front", Torso), ("hit_head", Head) })
            {
                var s = CombatMotion.State(state); var to = ClipOf(clip);
                if (to == null || !to.humanMotion) throw new System.InvalidOperationException($"{clip} is not imported as a humanoid clip");
                foreach (var from in new[] { s.Clip, s.ClipF }) swap[ClipOf(from)] = to;
                Note($"clip {clip}: {F(to.length)} s, stance curves {AnimationUtility.GetCurveBindings(to).Count(b => b.propertyName.StartsWith("Stance"))}");
            }
            var put = 0;
            for (var i = 0; i < pairs.Count; i++) if (pairs[i].Key != null && swap.TryGetValue(pairs[i].Key, out var to)) { pairs[i] = new KeyValuePair<AnimationClip, AnimationClip>(pairs[i].Key, to); put++; }
            ours.ApplyOverrides(pairs);
            Note($"overrides {put} of {swap.Count}");
            if (put != swap.Count) throw new System.InvalidOperationException("a hit clip is not in the controller");
            var ids = cat.People.Where(e => e != null && e.Prefab != null).Select(e => e.Id).OrderBy(s => s).ToArray();
            Note($"{ids.Length} people");
            for (var from = 0; from < ids.Length; from += 10)
                foreach (var arm in new[] { "A", "B", "D", "A2" })
                {
                    if (Time.realtimeSinceStartup - t0 > Budget) throw new System.InvalidOperationException($"over its {Budget:0} s at person {from}, arm {arm}");
                    // (A, A2: main as it is, every change behind the one switch; B: the family, a walk's start and end spread over two steps; D: with it, the ready stood off the trunk)
                    var family = arm is "B" or "D";
                    LongGunStance.Off = !family; LongGunStance.NoStandOff = arm != "D"; LongGunStance.Ticks = LongGunStance.Calls = 0;
                    if (family) _back = SwapStates();
                    yield return Batch(arm, ids.Skip(from).Take(10).ToArray(), cat, assets, family ? ours : assets.Locomotion);
                    _back?.Invoke(); _back = null;
                    Note($"{arm} {from}-{Mathf.Min(from + 10, ids.Length) - 1} at {Time.realtimeSinceStartup - t0:0} s, step off 1/60 by at most {_stepOff:0.0e0} s, the turn {LongGunStance.Ticks * 1e6 / System.Diagnostics.Stopwatch.Frequency / System.Math.Max(1, LongGunStance.Calls):0.00} us a person a frame ({LongGunStance.Calls})");
                    if (_stepOff > 1e-4f) throw new System.InvalidOperationException("the frames are not 1/60 s: the launch runs on the machine's clock");
                    if (arm != "A2") continue;
                    // (the harness's own gate, the coordinator's ruling on pick 4: the same setting twice gives the same numbers, to the last digit, or
                    // nothing can be read; a first batch that fails it ends the launch, a later one is told and fails the reading)
                    var off = Unlike(_cells["A"], _cells["A2"]); var offF = Unlike(_frames["A"], _frames["A2"]);
                    Note($"twins {from}: {off} of {_cells["A"].Count(c => c == '\n')} cells and {offF} of {_frames["A"].Count(c => c == '\n')} frames differ between A and A2");
                    if (from == 0 && off + offF > 0) throw new System.InvalidOperationException("A and A2 differ in the first batch: the harness is not repeatable, stopped");
                }
        }

        private static IEnumerator Batch(string arm, string[] ids, RocketboxCatalog cat, WorldAssets assets, RuntimeAnimatorController controller)
        {
            yield return BootTests.Clear();
            // (every batch and arm from the same phase of the physics clock, as the gate's hand-over)
            for (var w = 0; w < 6 && !GateClock.Class0(Time.timeAsDouble - Time.fixedTimeAsDouble, 1, Time.fixedDeltaTime, Time.captureDeltaTime); w++) yield return null;
            Random.InitState(20261222); _stepOff = 0f;
            var root = new GameObject("rifle family pick");
            var runner = root.AddComponent<Runner>();
            var flat = GameObject.CreatePrimitive(PrimitiveType.Cube);
            flat.name = "flat"; flat.transform.SetParent(root.transform);
            flat.transform.localScale = new Vector3(200f, 1f, 70f); flat.transform.position = new Vector3(0f, -0.5f, 0f);
            Physics.SyncTransforms();
            var ahead = Vector3.forward * 8f;
            var people = new List<One>();
            for (var i = 0; i < ids.Length; i++)
            {
                var go = Object.Instantiate(cat.Get(ids[i]), new Vector3((i - (ids.Length - 1) * 0.5f) * Lane, 0f, 0f), Quaternion.identity, root.transform);
                go.name = "gate_" + ids[i];
                var p = RbPeople.Of(ids[i]);
                RbDress.Apply(go, RbPeople.DyesFor(p, "gate_" + ids[i], p?.Roles?.FirstOrDefault() ?? "settler", null));
                var a = go.GetComponentInChildren<Animator>();
                var amb = PeopleService.Animate(a, controller, ids[i], p?.Male ?? true);
                a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                if (amb != null) amb.MinGap = amb.MaxGap = 1e6f;
                var probe = a.gameObject.AddComponent<MotionProbe>();
                probe.Person = ids[i]; probe.Ground = new Collider[] { flat.GetComponent<Collider>() };
                if (!probe.Calibrate()) throw new System.InvalidOperationException($"{ids[i]}: {probe.Error}");
                people.Add(new One { Id = ids[i], Go = go, A = a, Probe = probe, Home = go.transform.position });
            }
            for (var n = Frames(1f); n > 0; n--) yield return null;
            var fx = new CombatFx(root.transform);
            foreach (var s in people)
            {
                var inv = Inv.Empty(); Inv.AddItem(inv, Inv.MakeItem("w_carbine556")); Inv.Equip(inv, 0);
                var u = new BattleUnit { C = new Combatant { Id = s.Id, Name = s.Id, Team = "gate", Sheet = Sheet.Empty(s.Id), Inv = inv, Ap = 8, Morale = 60 } };
                u.Place(0, 0);
                s.View = CombatViews.ForBody(u, s.Go.transform, runner, fx, assets.Combat, !(RbPeople.Of(s.Id)?.Male ?? true), theirs: false);
                if (s.View == null) throw new System.InvalidOperationException($"no view for {s.Id}");
                s.Probe.FaceTarget = ahead;
            }
            for (var n = Frames(1.2f); n > 0; n--) yield return null;
            var frames = new StringBuilder();
            IEnumerator Then(System.Action act, float t) { act(); for (var n = Frames(t); n > 0; n--) yield return null; }
            IEnumerator Shoot(AnimatedUnitView v, int rounds) { for (var i = 0; i < rounds; i++) yield return v.OnFire(v.Body.position + ahead + Vector3.up * 1.1f, true, i, rounds); }
            IEnumerator Throw(AnimatedUnitView v)
            {
                var arc = new List<Vector3>();
                PlaceholderUnitView.ArcPoints(v.Body.position + Vector3.up * 1.5f, v.Body.position + ahead, arc);
                yield return v.OnThrow(arc, "w_frag");
                for (var n = Frames(0.8f); n > 0; n--) yield return null;
            }
            void Place(Vector3 offset) { foreach (var s in people) { s.Go.transform.SetPositionAndRotation(s.Home + offset, Quaternion.identity); s.Probe.FrontBreak(); } }
            // (the gate's own order and times for the rifle, HumanMotionGateTests.Fighting; what it waits through, the raise, the lower and the
            // rise from the crouch, is recorded too, under names of the pick's own: no limit is asked of them)
            yield return Stage(people, runner, "combat:ready:rifle", 3f, null);
            foreach (var s in people) { s.View.Unit.Watch = new Watch(); s.View.OnHold(Watch.Overwatch); runner.StartCoroutine(s.View.OnAim(s.View.Body.position + ahead)); }
            yield return Stage(people, runner, "pick5:raise", 1.6f, null);
            yield return Stage(people, runner, "combat:aim:rifle", 2.5f, null);
            yield return Stage(people, runner, "combat:aim:rifle_shot", 0f, v => Shoot(v, 1));
            yield return Stage(people, runner, "combat:aim:rifle_burst", 0f, v => Shoot(v, 3));
            foreach (var s in people) s.View.Unit.Watch = null;
            yield return Stage(people, runner, "pick5:lower", 2f, null);
            yield return Stage(people, runner, "combat:reload:rifle", 0f, v => v.OnReload());
            // (carried over a walk: the way out of the turned ready)
            Place(new Vector3(0f, 0f, -30f));
            foreach (var s in people) s.View.Fighter.Locomote(true, false);
            yield return Stage(people, runner, "pick5:walk_off", 0.5f, null);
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
                }
                foreach (var s in people) { s.A.SetFloat("Speed", 0f); s.Probe.Kind = null; s.View.Fighter.Locomote(false, false); }
            }
            yield return Stage(people, runner, "pick5:walk_stop", 1.2f, null);
            Place(Vector3.zero);
            for (var n = Frames(1.2f); n > 0; n--) yield return null;
            yield return Stage(people, runner, "combat:crouch:rifle", 3.5f, v => Then(() => v.OnStance("crouch"), 0.1f));
            foreach (var s in people) s.View.OnStance("stand");
            yield return Stage(people, runner, "pick5:crouch_up", 1.2f, null, () => people.Any(s => s.View.Fighter.Current != null && s.View.Fighter.Current.StartsWith("cover_rise")));
            for (var n = Frames(0.7f); n > 0; n--) yield return null;
            yield return Stage(people, runner, "combat:throw:rifle", 0f, Throw);
            yield return Hit(people, arm, "torso", "combat:hit:rifle", ahead, frames);
            yield return Stage(people, runner, "pick5:ready_after", 2f, null);
            yield return Hit(people, arm, "head", "combat:hit:rifle_head", ahead, frames);
            // (a man slips from the one side, then from the other; a woman ducks twice)
            foreach (var x in new[] { -1f, 1f })
                yield return Stage(people, runner, "combat:dodge:rifle", 0f, v => Then(() => v.OnMiss(v.Body.position + ahead * 0.12f + Vector3.right * x * 0.3f, true), 1.8f));
            yield return Stage(people, runner, "pick5:ready_last", 1f, null);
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
            _cells[arm] = cells.ToString(); _frames[arm] = frames.ToString();
            File.AppendAllText(Path.Combine(Out, "cells.csv"), cells.ToString());
            File.AppendAllText(Path.Combine(Out, "frames.csv"), frames.ToString());
            Object.Destroy(root);
            yield return null;
        }

        private static void Put(One p, string state, string m, float v)
        {
            if (!p.Probe.Samples.TryGetValue(state, out var by)) p.Probe.Samples[state] = by = new Dictionary<string, List<float>>();
            if (!by.TryGetValue(m, out var l)) by[m] = l = new List<float>();
            l.Add(v);
        }

        /// <summary>What the probe does not measure, for the frame just drawn: the knee and the weapon's grips as the gate's own Grips reads them; the
        /// hip joints' and the shoulder joints' lines about up (yP, yS, degrees) and how fast they turn (rP, rS, degrees a second: the
        /// hand-overs); the turn the fighter laid on (sY, sH).</summary>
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
            Put(p, state, "yP", yp); Put(p, state, "yS", ys); Put(p, state, "sY", f.StandYaw); Put(p, state, "sH", f.StandHips); Put(p, state, "sL", f.StandLate); Put(p, state, "sO", f.StandOff * 100f);
            // (the first frame of a state is timed against the last frame of the one before it: Extra runs through every recorded state)
            if (p.At != null && Time.frameCount - _lastExtra <= 1) { Put(p, state, "rP", Mathf.Abs(Mathf.DeltaAngle(p.Yp, yp)) * 60f); Put(p, state, "rS", Mathf.Abs(Mathf.DeltaAngle(p.Ys, ys)) * 60f); }
            p.Yp = yp; p.Ys = ys; p.At = state;
        }
        private static int _lastExtra = -9;

        private static IEnumerator Counted(IEnumerator inner, System.Action done) { try { while (inner.MoveNext()) yield return inner.Current; } finally { done(); } }

        private static IEnumerator Stage(List<One> people, Runner runner, string state, float hold, System.Func<AnimatedUnitView, IEnumerator> act, System.Func<bool> also = null)
        {
            foreach (var p in people) { p.Probe.BakeHz = 8f; p.Probe.State = state; p.Probe.Kind = MotionProbe.K.Stand; }
            var running = 0;
            if (act != null) foreach (var p in people) { running++; runner.StartCoroutine(Counted(act(p.View), () => running--)); }
            for (int n = Frames(hold), cap = Frames(25f), i = 0; (i < n || running > 0 || (also != null && also())) && i < cap; i++)
            {
                yield return null;
                foreach (var p in people) Extra(p, state);
                _lastExtra = Time.frameCount;
            }
            foreach (var p in people) p.Probe.Kind = null;
        }

        private static IEnumerator Hit(List<One> people, string arm, string zone, string state, Vector3 ahead, StringBuilder frames)
        {
            foreach (var p in people) { p.Probe.State = state; p.Probe.Kind = MotionProbe.K.Stand; p.View.OnHit(p.View.Body.position + ahead, zone, "crit"); }
            var had = new int[people.Count];
            for (int f = 0, n = Frames(2.5f); f < n; f++)
            {
                foreach (var p in people) p.Probe.BakeHz = f < Dense ? 60f : 8f;
                yield return null;   // (the frame is posed and measured; read here before the next one is)
                foreach (var p in people) Extra(p, state);
                _lastExtra = Time.frameCount;
                for (var k = 0; k < people.Count; k++)
                {
                    var p = people[k]; var c1 = float.NaN;
                    if (p.Probe.Samples.TryGetValue(state, out var by) && by.TryGetValue("C1", out var v) && v.Count > had[k]) { had[k] = v.Count; c1 = v[^1]; }
                    if (float.IsNaN(c1) && f >= Dense) continue;
                    var where = c1 > 0.3f && p.Probe.WorstClip.TryGetValue(state, out var w) ? w.Item2.Replace(',', ' ').Replace('\n', ' ') : "";
                    frames.Append(arm).Append(',').Append(p.Id).Append(',').Append(zone).Append(',').Append(f).Append(',').Append(float.IsNaN(c1) ? "" : F(c1)).Append(',').Append(F(HoldWeight(p.View.Fighter)))
                          .Append(',').Append(p.View.Fighter.Current).Append(',').Append(where.Length > 90 ? where.Substring(0, 90) : where).Append('\n');
                }
            }
            foreach (var p in people) p.Probe.Kind = null;
        }
#endif
    }
}
