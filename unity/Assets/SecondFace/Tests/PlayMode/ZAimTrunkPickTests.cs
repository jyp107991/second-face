// TEMP pick 11 (m2rifle, 2026-12-22; wip/pick-rifle11 only, never to land). Each part by itself and all together, against the tree as it stands with
// what pick 10 lands (A) and a control (A2), all 79 people in the gate's batches, order and times. One test a job, so that each can be its own launch:
//   EveryArm_1 .. _8: the gate's whole fight on ten people, every arm in the one launch, so that all of a person's arms are read against one another
//   TheFightsFeetWithEveryArm: the fight's feet test itself
//   HipsApart_1 .. _8, TheFightsFeetHipsApart: the same with the aim's hips only in their own arm; TheRestHipsApart: people 1 to 10's parts after the arms, which their first launch lost
// It writes measurements, no verdict; PREREG_PICK11.txt says how they are read.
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
    public class ZAimTrunkPickTests : IPrebuildSetup
    {
        private const string Tag = "TEMP pick11: ";
        private const float Lane = 7f, Budget = 15000f;   // real seconds
        private const int Whole = 9999, Blow = 150;       // frames whose skin is read every frame: a state's all; a hit's 2.5 s
        private static readonly string Root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results", "riflepick11"));
        private static string _job = "trunk"; private static string Out => Path.Combine(Root, _job);
        private sealed class Runner : MonoBehaviour { }
        private sealed class One { public string Id; public bool Female; public GameObject Go; public Animator A; public MotionProbe Probe, Fine; public AnimatedUnitView View; public ArmClearance Arms; public Vector3 Home; public string At, Was, Seen; public float Yp, Ys; public int Had; public readonly Dictionary<string, Sum> Sums = new(); public readonly float[] Plane = { float.NaN, float.NaN }; public int HeldAt = -9; public CombatMotion.ReadyHold? LaidWas; public Vector3 OffWas, MainWas; }
        private static string F(float v) => v.ToString("0.####", CultureInfo.InvariantCulture);
        private static int Frames(float s) => Mathf.Max(1, Mathf.RoundToInt(s * 60f));
        private static void Note(string s) { Debug.Log(Tag + s); File.AppendAllText(Path.Combine(Out, "log.txt"), s + "\n"); }
        private static float HoldWeight(Fighter f) => typeof(Fighter).GetField("_holdW", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(f) is float v ? v : float.NaN;

        public void Setup()
        {
#if UNITY_EDITOR
            if (!EditorApplication.ExecuteMenuItem("Second Face/TEMP aim trunk pick")) Debug.LogError(Tag + "the editor's part did not run");
#endif
        }

        /// <summary>What pick 10 lands is in every arm (Landed; false: it stays out, and every arm is main's). An arm is its parts: m the trunk corrects the held aim
        /// alone; t the ready's turn; g the held aim's search asks for the body model's own error of air and no more; e every change of a hold by one law; p the aim's hips at the men's middle; n the new aim clip.</summary>
        private const bool Landed = true;
        private static string Parts(string arm) => arm switch { "A" or "A2" => "", "M" => "m", "T" => "mt", "E" => "e", "P" => "p", "N" => "n", "G" => "g", "U" => "mepg", "UT" => "mepgt", "UN" => "mepgn", "UTN" => "mepgtn", "V" => "mpg", "VT" => "mpgt", "VN" => "mpgn", "VTN" => "mpgtn", "X" => "meg", "XT" => "megt", "XN" => "megn", "XTN" => "megtn", "Y" => "mg", "YT" => "mgt", "YN" => "mgn", "YTN" => "mgtn", "L" => "l", "S" => "s", "UNL" => "mepgnl", "UTNS" => "mepgtns", "UTNSL" => "mepgtnsl", "PS" => "mepgns", "PST" => "mepgnsth", "PSTR" => "mepgnsthr", "PSW" => "mepgnsw", "PSV" => "mepgnswd", "PSTW" => "mepgnsthw", _ => throw new System.ArgumentException(arm) };
        private static bool Has(string arm, char part) => Parts(arm).IndexOf(part) >= 0;
        private static void Switch(string arm)
        {
            CombatMotion.ThrowAsToday = CombatMotion.HitsAsToday = !Landed;
            LongGunStance.Off = !Landed && !Has(arm, 't') && !Has(arm, 'p'); LongGunStance.AimAsClip = true; LongGunStance.NoStandOff = !Has(arm, 's'); Fighter.StandsAsDrawn = Has(arm, 'l'); LongGunStance.NoTurn = !Has(arm, 't'); LongGunStance.ActorsUnwinding = false;
            LongGunStance.HipsOfTheMen = Has(arm, 'p'); LongGunStance.TurnsEveryState = !Has(arm, 'h'); Fighter.LetsGoAsToday = !Has(arm, 'r'); ArmClearance.ClearTheWay = Has(arm, 'w'); ArmClearance.WayByDepth = Has(arm, 'd');
            Fighter.TrunkAsToday = !Has(arm, 'm'); Fighter.HoldJumps = !Has(arm, 'e'); ArmClearance.AirAsToday = !Has(arm, 'g');
            Clip(Has(arm, 'n'));
        }

        // (every "Animator.GotoState: State could not be found" the engine logs while a part runs, by arm)
        private static readonly Dictionary<string, int> _lost = new(); private static string _arm = "-";
        private static void Heard(string text, string trace, LogType type) { if (text != null && text.Contains("State could not be found")) _lost[_arm] = _lost.TryGetValue(_arm, out var n) ? n + 1 : 1; }

#if UNITY_EDITOR
        private static RocketboxCatalog _cat; private static WorldAssets _assets;
        // (the new aim clip, pick 9's: the people's controller and the fight's facts with it in the aim's place, and its own blades as pick 9 measured them)
        private const string Aim = "rifle_aim_cmu", NewAim = "rifle_aim_new"; private const double NewF = 1.870, NewM = 1.156;
        private static RuntimeAnimatorController _ctl, _ctlNew; private static CombatSet _set, _setNew; private static double _f, _m;
        private static AnimationClip ClipOf(string name) => AssetDatabase.LoadAllAssetsAtPath($"{CombatMotion.Folder}/{name}.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
        private static void Clip(bool fresh)
        {
            if (_ctlNew == null) return;   // (nothing loaded yet: as compiled)
            var blades = (IDictionary<string, double>)AimBlades.All; blades["rifle_aim/f"] = fresh ? NewF : _f; blades["rifle_aim/m"] = fresh ? NewM : _m;
            _ctl = fresh ? _ctlNew : _assets.Locomotion; _set = fresh ? _setNew : _assets.Combat;
        }
        private static Dictionary<string, CombatSet.ClipFacts> Facts(CombatSet set) { set.ClipOf(Aim); return (Dictionary<string, CombatSet.ClipFacts>)typeof(CombatSet).GetField("_clips", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(set); }
        private static void NewClip()
        {
            AnimationClip was = ClipOf(Aim), now = ClipOf(NewAim); var ours = new AnimatorOverrideController(_assets.Locomotion) { name = "pick11 new aim" };
            var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>(); ours.GetOverrides(pairs); var put = 0;
            for (var i = 0; i < pairs.Count; i++) if (pairs[i].Key == was) { pairs[i] = new KeyValuePair<AnimationClip, AnimationClip>(was, now); put++; }
            ours.ApplyOverrides(pairs);
            var facts = AssetDatabase.LoadAssetAtPath<CombatSet>("Assets/SecondFace/Combat/Pick11/CombatSet_newaim.asset"); var fresh = facts != null ? facts.ClipOf(Aim) : null;
            if (put != 1 || was == null || now == null || fresh == null || Mathf.Abs(fresh.Length - now.length) > 1e-3f || Mathf.Abs(now.length - 31f / 30f) > 1e-3f) throw new System.InvalidOperationException($"the new aim clip is not in: {put} places, facts {fresh?.Length}, clip {(now != null ? now.length : -1f)} s");
            _ctlNew = ours; _setNew = Object.Instantiate(_assets.Combat); _setNew.name = "pick11 new aim"; var by = Facts(_setNew); foreach (var c in Facts(_assets.Combat)) by[c.Key] = c.Value; by[Aim] = fresh;
            Note($"the new aim clip: {now.length:0.####} s for {was.length:0.####}, {fresh.Turns.Length} skeletons, blades {NewF}, {NewM} for {_f}, {_m}");
        }

        private static void Load()
        {
            var build = Path.Combine(Root, "build.txt");
            if (!File.Exists(build) || !File.ReadAllText(build).StartsWith("OK")) throw new System.InvalidOperationException("the editor's part did not go through: see build.txt");
            _cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            _assets = AssetDatabase.LoadAssetAtPath<WorldAssets>("Assets/SecondFace/World/WorldAssets.asset");
            var today = AssetDatabase.LoadAssetAtPath<CombatSet>("Assets/SecondFace/Combat/Pick11/CombatSet_today.asset");
            if (_cat == null || _assets == null || _assets.Combat == null || _assets.Locomotion == null || today == null) throw new System.InvalidOperationException("no catalogue, world assets or fight's motion");
            if (Registry.Items.Count == 0)
            {
                var db = new ContentDb();
                foreach (var name in ContentDb.Registries) db.Load(name, File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "content", name + ".json")));
                Registry.Load(db);
            }
            // (main's own facts for main's clips, in memory, whatever machine built the set: only the three new clips' are this run's)
            var by = Facts(_assets.Combat);
            foreach (var c in today.Clips) by[c.Name] = c;
            Note($"facts: {today.Clips.Length} clips as main has them, {by.Count - today.Clips.Length} new; states' clips without facts: {string.Join(", ", CombatMotion.States.SelectMany(s => new[] { s.ClipFor(false), s.ClipFor(true) }).Distinct().Where(c => !by.ContainsKey(c)))}");
            _f = AimBlades.Of("rifle_aim", true); _m = AimBlades.Of("rifle_aim", false); NewClip(); Switch("A");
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
            Switch("A"); Time.captureDeltaTime = keep;
            Note($"{what}: states not found by the engine: {(_lost.Count == 0 ? "0" : string.Join(", ", _lost.Select(p => p.Key + " " + p.Value)))}");
            Note($"{what}: {end}, {Time.realtimeSinceStartup - t0:0} s");
            Assert.That(end, Is.EqualTo("done"));
        }

        /// <summary>The two states a trace of the physics fall is still in (its way down is not the same twice, and 1.7 s later the body is not back to the last digit): played as they are, written
        /// to a folder of their own, and in no comparison (amendment 5). The club's ready is read by ClubReady, on bodies that have never fallen.</summary>
        private static readonly HashSet<string> AfterAFall = new() { "combat:rise:unarmed", "combat:ready:club2", "combat:strike2:club2" };
        private const string Fallen = "after_a_fall_not_repeatable";
        /// <summary>A record's lines, those of the two states apart from the rest (the state is a line's third field, the plays' fourth).</summary>
        private static (string Kept, string Fell) Apart(string file, string text)
        {
            var kept = new StringBuilder(text.Length); var fell = new StringBuilder(); var at = file == "plays" ? 3 : 2;
            foreach (var line in text.Split('\n')) { if (line.Length == 0) continue; var f = line.Split(','); (f.Length > at && AfterAFall.Contains(f[at]) ? fell : kept).Append(line).Append('\n'); }
            return (kept.ToString(), fell.ToString());
        }
        /// <summary>The states two arms' cells differ in, and how many rows of each.</summary>
        private static string Which(string a, string b)
        {
            static Dictionary<string, string> By(string s) => s.Split('\n').Where(l => l.Length > 0).Select(l => l.Split(new[] { ',' }, 5)).ToDictionary(f => f[1] + "," + f[2] + "," + f[3], f => f[4]);
            var x = By(a); var y = By(b);
            return string.Join(", ", x.Keys.Union(y.Keys).Where(k => !x.TryGetValue(k, out var v) || !y.TryGetValue(k, out var w) || v != w).GroupBy(k => k.Split(',')[1]).Select(g => g.Key + " " + g.Count()));
        }

        private static readonly Dictionary<string, string> _cells = new(), _frames = new(), _fell = new();
        /// <summary>How many lines of two arms' records differ (their first field, the arm's name, left out).</summary>
        private static int Unlike(string a, string b)
        {
            var x = a.Split('\n'); var y = b.Split('\n'); var n = Mathf.Abs(x.Length - y.Length);
            for (var i = 0; i < Mathf.Min(x.Length, y.Length); i++) if (x[i].Substring(x[i].IndexOf(',') + 1) != y[i].Substring(y[i].IndexOf(',') + 1)) n++;
            return n;
        }

        private sealed class Job { public string Name; public int From, To = 999; public string[] Arms; public bool Whole; public (string What, string[] Arms, System.Func<List<One>, Runner, CombatFx, IEnumerator> Plays)[] More = System.Array.Empty<(string, string[], System.Func<List<One>, Runner, CombatFx, IEnumerator>)>(); }

        private static IEnumerator Run(Job job, float t0)
        {
            Load();
            var ids = _cat.People.Where(e => e != null && e.Prefab != null).Select(e => e.Id).OrderBy(s => s).ToArray();   // (the gate's own order)
            Note($"{ids.Length} people, this job's {ids.Skip(job.From).Take(job.To - job.From).Count()}, arms {string.Join(" ", job.Arms.Select(a => a + "=" + (Parts(a) == "" ? "today" : Parts(a))))}");
            var broke = new List<string>();
            for (var from = job.From; from < Mathf.Min(ids.Length, job.To); from += 10)
            {
                var ten = ids.Skip(from).Take(10).ToArray();
                foreach (var arm in job.Arms)
                {
                    if (Time.realtimeSinceStartup - t0 > Budget) throw new System.InvalidOperationException($"over its {Budget:0} s at person {from}, arm {arm}");
                    Switch(arm); _arm = arm;
                    yield return Batch(arm, ten, job.Whole ? WholeFight : Rifle);
                    Note($"{arm} {from}-{from + ten.Length - 1} at {Time.realtimeSinceStartup - t0:0} s, step off 1/60 by at most {_stepOff:0.0e0} s");
                    if (_stepOff > 1e-4f) throw new System.InvalidOperationException("the frames are not 1/60 s: the launch runs on the machine's clock");
                    if (arm != "A2") continue;
                    // (the same setting twice gives the same numbers, to the last digit, or nothing can be read: it fails the job, at its end, when every part is written)
                    var off = Unlike(_cells["A"], _cells["A2"]); var offF = Unlike(_frames["A"], _frames["A2"]);
                    Note($"twins {from}: {off} of {_cells["A"].Count(c => c == '\n')} cells and {offF} of {_frames["A"].Count(c => c == '\n')} frames differ between A and A2; apart from them, after a fall: {Unlike(_fell["A"], _fell["A2"])} of {_fell["A"].Count(c => c == '\n')} cells");
                    if (off + offF > 0) broke.Add($"A and A2 differ at person {from} ({off} cells: {Which(_cells["A"], _cells["A2"])}; {offF} frames)");
                }
                // (on bodies of their own, in this order: the fight's feet test's own count; struck and dodging straight from the aim; the club's ready; and, the first ten alone, every other
                // weapon's throw, of which nothing may change. What the clock leaves no room for is named, and fails the job at its end)
                foreach (var (what, arms, plays) in job.More)
                    foreach (var arm in arms)
                    {
                        if (what == "others" && from > 0) continue;
                        if (Time.realtimeSinceStartup - t0 > Budget) { Note($"NOT PLAYED, over {Budget:0} s: {what} {from} {arm}"); broke.Add($"no time for {what}, arm {arm}, at person {from}"); continue; }
                        Switch(arm); _arm = arm;
                        yield return Batch(arm, ten, plays);
                        if (what == "others" && arm == "T") Note($"others {from}: {Unlike(_kept, _cells["T"])} of {_kept.Count(c => c == '\n')} cells differ between A and T");
                        if (what == "the club" && arm == "A2")
                        {
                            var off = Unlike(_cells["A"], _cells["A2"]); Note($"club twins {from}: {off} of {_cells["A"].Count(c => c == '\n')} cells differ between A and A2");
                            if (off > 0 || _cells["A"].Length == 0) broke.Add($"the club's ready, A and A2 differ at person {from} ({off} cells: {Which(_cells["A"], _cells["A2"])})");
                        }
                        _kept = _cells[arm];
                        Note($"{what} {from} {arm} at {Time.realtimeSinceStartup - t0:0} s");
                    }
            }
            if (broke.Count > 0) throw new System.InvalidOperationException("every part is written, and the job fails: " + string.Join("; ", broke));
        }
        private static string _kept = "";

        private static float _stepOff; private static int _lastExtra = -9; private static StringBuilder _fr, _plays, _soles, _gun, _feet, _share;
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
            var amb = PeopleService.Animate(a, _ctl, id, p?.Male ?? true);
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
            s.View = CombatViews.ForBody(u, s.Go.transform, runner, fx, _set, s.Female, theirs: false);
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
            var root = new GameObject("aim trunk pick"); var runner = root.AddComponent<Runner>();
            var ground = Ground(root.transform, false).GetComponent<Collider>();
            var people = new List<One>();
            for (var i = 0; i < ids.Length; i++) people.Add(Person(ids[i], new Vector3((i - (ids.Length - 1) * 0.5f) * Lane, 0f, 0f), root.transform, ground));
            for (var n = Frames(1f); n > 0; n--) yield return null;
            _touch.Clear(); _touches.Clear(); _fr = new StringBuilder(); _plays = new StringBuilder(); _soles = new StringBuilder(); _gun = new StringBuilder(); _feet = new StringBuilder(); _share = new StringBuilder(); _who = arm;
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
            foreach (var (file, text) in new[] { ("cells", cells), ("held", HeldRows(people)), ("frames", _fr), ("touch", _touches), ("plays", _plays), ("soles", _soles), ("gun", _gun), ("feet", _feet), ("share", _share) })
            {
                var (kept, fell) = Apart(file, text.ToString());
                if (file == "cells") { _cells[arm] = kept; _fell[arm] = fell; } else if (file == "frames") _frames[arm] = kept;
                if (arm == "A2" && file != "cells") continue;   // (the twin's are compared in memory)
                File.AppendAllText(Path.Combine(Out, file + ".csv"), kept);
                if (fell.Length > 0) File.AppendAllText(Path.Combine(Out, Fallen, file + ".csv"), fell);
            }
            Object.Destroy(root);
            yield return null;
        }

        /// <summary>The gate's own order and times for the rifle (HumanMotionGateTests.Fighting), to its hit inside the throw; what it waits through is recorded too, under names of the
        /// pick's own (no limit is asked of them). Then the ready after the hit, a hit to the head, and a second throw played out to the ready.</summary>
        private static IEnumerator Rifle(List<One> people, Runner runner, CombatFx fx) => LongGun(people, runner, fx, true);

        /// <summary>The gate's whole fight in its order (HumanMotionGateTests.Fighting), every weapon on the same bodies; then what the pick adds to the long gun's (Rifle: the ready after a throw's hit,
        /// a hit to the head, a second throw played out).</summary>
        private static IEnumerator WholeFight(List<One> people, Runner runner, CombatFx fx)
        {
            yield return LongGun(people, runner, fx, false);
            IEnumerator Then(System.Action act, float t) { act(); for (var n = Frames(t); n > 0; n--) yield return null; }
            IEnumerator For(float s) { for (var n = Frames(s); n > 0; n--) yield return null; }
            IEnumerator Shoot(AnimatedUnitView v, int rounds) { for (var i = 0; i < rounds; i++) yield return v.OnFire(v.Body.position + Ahead + Vector3.up * 1.1f, true, i, rounds); }
            IEnumerator Blows(AnimatedUnitView v, int n) { for (var i = 0; i < n; i++) { yield return v.OnStrike(v.Body.position + Ahead * 0.12f, true); yield return For(0.9f); } }
            IEnumerator Rise(AnimatedUnitView v) { v.OnRise(); yield return null; for (var t = 0f; t < 20f && v.Rising; t += Time.deltaTime) yield return null; }
            IEnumerator End()
            {
                foreach (var s in people) s.View.OnEnd();
                yield return For(1.5f);
                foreach (var s in people) { s.Go.transform.SetPositionAndRotation(s.Home, Quaternion.identity); s.Probe.FrontBreak(); s.Fine.FrontBreak(); }
                yield return For(0.5f);
            }
            string SetOf(string state, string otherwise) => CombatMotion.State(state)?.Gate ?? otherwise;
            yield return End();
            foreach (var (item, arms) in new[] { ("w_pistol9", "pistol"), ("w_machete", "melee"), ((string)null, "unarmed"), ("w_sledge", "club2") })
            {
                foreach (var s in people) Armed(s, runner, fx, item);
                yield return For(1.2f);
                yield return Stage(people, runner, $"combat:{(arms is "unarmed" or "melee" ? "guard" : "ready")}:{arms}", 3f, null);
                if (arms == "unarmed") yield return Stage(people, runner, "pick11:gap", 1f / 60f, null);   // (the gate's capture call: one frame, unmeasured)
                if (arms == "pistol")
                {
                    foreach (var s in people) { s.View.Unit.Watch = new Watch(); s.View.OnHold(Watch.Overwatch); runner.StartCoroutine(s.View.OnAim(s.View.Body.position + Ahead)); }
                    yield return For(1.6f);
                    yield return Stage(people, runner, "combat:aim_pistol:pistol", 2.5f, null);
                    yield return Stage(people, runner, "pick11:gap", 1f / 60f, null);
                    yield return Stage(people, runner, "combat:aim_pistol:pistol_shot", 0f, v => Shoot(v, 1));
                    yield return Stage(people, runner, "combat:aim_pistol:pistol_burst", 0f, v => Shoot(v, 3));
                    foreach (var s in people) s.View.Unit.Watch = null;
                    yield return For(2f);
                    yield return Stage(people, runner, "combat:reload:pistol", 0f, v => v.OnReload());
                }
                else
                {
                    var held = arms == "melee" ? Arms.Melee : arms == "club2" ? Arms.Club2 : Arms.Unarmed;
                    yield return Stage(people, runner, $"combat:strike:{arms}", 0f, v => Blows(v, 3), per: p => $"combat:{SetOf(CombatMotion.Strike(held, p.Female, 0), "strike")}:{arms}");
                    yield return Stage(people, runner, $"combat:strike:{arms}_block", 0f, v => Then(() => v.OnMiss(v.Body.position + Ahead * 0.12f, true), 1.8f), per: p => $"combat:{SetOf(CombatMotion.Miss(held, p.Female, true, 0), "strike")}:{arms}_block");
                }
                if (arms == "unarmed")
                {
                    yield return Stage(people, runner, "combat:yield:unarmed", 2.5f, v => Then(v.OnYield, 0.1f));
                    foreach (var s in people) s.View.OnEnd();
                    yield return For(1f);
                    foreach (var s in people) Armed(s, runner, fx, null);
                    yield return For(1f);
                    foreach (var s in people) s.View.OnFall(s.View.Body.position + Ahead);
                    yield return For(2.5f);
                    yield return Stage(people, runner, "combat:rise:unarmed", 0f, Rise);
                }
                yield return End();
            }
            foreach (var s in people) Armed(s, runner, fx, "w_carbine556");
            yield return For(1.2f);
            yield return Stage(people, runner, "pick11:throw_again", 0f, Throwing);
            yield return Stage(people, runner, "pick11:hit_again", 2.5f, v => Then(() => v.OnHit(v.Body.position + Ahead, "torso", "crit"), 0.1f));
            yield return AfterTheHit(people, runner);
        }

        private static IEnumerator LongGun(List<One> people, Runner runner, CombatFx fx, bool on)
        {
            foreach (var s in people) Armed(s, runner, fx, "w_carbine556");
            for (var n = Frames(1.2f); n > 0; n--) yield return null;
            IEnumerator Then(System.Action act, float t) { act(); for (var n = Frames(t); n > 0; n--) yield return null; }
            IEnumerator Shoot(AnimatedUnitView v, int rounds) { for (var i = 0; i < rounds; i++) yield return v.OnFire(v.Body.position + Ahead + Vector3.up * 1.1f, true, i, rounds); }
            void Place(Vector3 offset) { foreach (var s in people) { s.Go.transform.SetPositionAndRotation(s.Home + offset, Quaternion.identity); s.Probe.FrontBreak(); s.Fine.FrontBreak(); } }
            yield return Stage(people, runner, "combat:ready:rifle", 3f, null);
            yield return Stage(people, runner, "pick11:gap", 1f / 60f, null);   // (the gate's capture call: one frame, unmeasured)
            foreach (var s in people) { s.View.Unit.Watch = new Watch(); s.View.OnHold(Watch.Overwatch); runner.StartCoroutine(s.View.OnAim(s.View.Body.position + Ahead)); }
            yield return Stage(people, runner, "pick5:raise", 1.6f, null);
            yield return Stage(people, runner, "combat:aim:rifle", 2.5f, null);
            yield return Stage(people, runner, "pick11:gap", 1f / 60f, null);   // (the gate's capture call: one frame, unmeasured)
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
            if (on) yield return AfterTheHit(people, runner);
        }

        private static IEnumerator AfterTheHit(List<One> people, Runner runner)
        {
            IEnumerator Then(System.Action act, float t) { act(); for (var n = Frames(t); n > 0; n--) yield return null; }
            yield return Stage(people, runner, "pick5:ready_after", 2f, null);
            yield return Stage(people, runner, "combat:hit:rifle_head", 2.5f, v => Then(() => v.OnHit(v.Body.position + Ahead, "head", "crit"), 0.1f), 90);
            yield return Stage(people, runner, "combat:throw:rifle_out", 0f, Throwing);
            yield return Stage(people, runner, "pick11:throw_end:rifle", 0.8f, null, Whole);
            yield return Stage(people, runner, "combat:ready:rifle_thrown", 2.5f, null);
        }

        /// <summary>Struck, and dodging, straight from the aim (no lower between): the two ways out of the held aim the game has and the gate does not play. By the gate's limits for a hit and a dodge.</summary>
        private static IEnumerator FromAim(List<One> people, Runner runner, CombatFx fx)
        {
            foreach (var s in people) Armed(s, runner, fx, "w_carbine556");
            for (var n = Frames(1.2f); n > 0; n--) yield return null;
            IEnumerator Then(System.Action act, float t) { act(); for (var n = Frames(t); n > 0; n--) yield return null; }
            foreach (var hit in new[] { true, false })
            {
                if (!hit && !_slipToo && _who != "A" && !Has(_who, 't')) yield break;   // (the dodge: today against the turn; pick 14's rule 2: every arm)
                foreach (var s in people) { s.View.Unit.Watch = new Watch(); s.View.OnHold(Watch.Overwatch); runner.StartCoroutine(s.View.OnAim(s.View.Body.position + Ahead)); }
                for (var n = Frames(2.4f); n > 0; n--) yield return null;
                yield return Stage(people, runner, "pick11:held", 0.1f, null);
                if (hit) yield return Stage(people, runner, "combat:hit:rifle_from_aim", 2.5f, v => Then(() => v.OnHit(v.Body.position + Ahead, "torso", "crit"), 0.1f));
                else yield return Stage(people, runner, "combat:dodge:rifle_from_aim", 2f, v => Then(() => v.OnMiss(v.Body.position + Vector3.forward * 1.2f, true), 0.1f));
                foreach (var s in people) s.View.Unit.Watch = null;
                for (var n = Frames(1.5f); n > 0; n--) yield return null;
            }
        }

        /// <summary>The fight's feet test's own play and count (CombatMotionPlayTests.TheFightsFeet, which judges two people), on everybody with the long gun: frames a foot is planted, and those its ankle goes over 10 cm/s.</summary>
        private static IEnumerator Feet(List<One> people, Runner runner, CombatFx fx)
        {
            foreach (var s in people) Armed(s, runner, fx, "w_carbine556");
            static IEnumerator Wait(float s) { for (var t = 0f; t < s; t += Time.deltaTime) yield return null; }
            var left = people.Count;
            IEnumerator Act(AnimatedUnitView v)
            {
                yield return Wait(1.5f);
                v.Unit.Watch = new Watch(); v.OnHold(Watch.Overwatch); yield return v.OnAim(v.Body.position + Ahead); yield return Wait(2f); v.Unit.Watch = null;
                v.OnStance("crouch"); yield return Wait(3f);
                v.OnStance("stand"); yield return Wait(2f);
                v.OnYield(); yield return Wait(2f);
                left--;
            }
            var n = people.ToDictionary(p => p, _ => (Planted: 0, Fast: 0, Have: false, L: Vector3.zero, R: Vector3.zero));
            foreach (var p in people) runner.StartCoroutine(Act(p.View));
            for (var i = 0; left > 0 && i < Frames(40f); i++)
            {
                yield return null;
                foreach (var p in people)
                {
                    var c = n[p]; var f = p.View.Fighter; var s = CombatMotion.State(f.Current);
                    if (s == null || f.FullWeight < 0.99f || !(s.Gate is "guard" or "ready" or "aim" or "aim_pistol" or "crouch" or "yield")) { c.Have = false; n[p] = c; continue; }
                    var l = p.A.GetBoneTransform(HumanBodyBones.LeftFoot).position; var r = p.A.GetBoneTransform(HumanBodyBones.RightFoot).position;
                    if (c.Have)
                        foreach (var (now, was, on) in new[] { (l, c.L, f.Planted.x > 0.5f), (r, c.R, f.Planted.y > 0.5f) })
                            if (on) { c.Planted++; if (new Vector2(now.x - was.x, now.z - was.z).magnitude / Time.deltaTime > 0.10f) c.Fast++; }
                    c.L = l; c.R = r; c.Have = true; n[p] = c;
                }
            }
            if (left > 0) throw new System.InvalidOperationException($"the feet's play did not end for {left} people");
            foreach (var p in people) _share.Append(_who).Append(',').Append(p.Id).Append(',').Append(n[p].Planted).Append(',').Append(n[p].Fast).Append('\n');
        }

        /// <summary>The club's ready on bodies that have never fallen (amendment 5): its length, its time since the club was taken up and its frames of the skin as in the arms, by the gate's limits.
        /// There 2,753 frames are counted from the walk to it, two since the last reading; a new probe reads its first counted frame, so three put it at the same place. F3w reads the hips across
        /// 1.5 s to either side of a frame: the wait before it is in the same run, and the club's first blow follows, uncounted, as it does there.</summary>
        private static IEnumerator ClubReady(List<One> people, Runner runner, CombatFx fx)
        {
            IEnumerator For(float s) { for (var n = Frames(s); n > 0; n--) yield return null; }
            const string name = "combat:ready:club2_fresh";
            foreach (var s in people) { s.Probe.State = "pick11:count"; s.Probe.Kind = MotionProbe.K.Stand; }
            for (var n = CountedBefore; n > 0; n--) yield return null;
            foreach (var s in people) { s.Probe.Kind = null; s.Probe.Samples.Remove("pick11:count"); s.Probe.State = name; s.Probe.FrontBreak(); s.Fine.FrontBreak(); }
            yield return For(0.5f);
            foreach (var s in people) Armed(s, runner, fx, "w_sledge");
            yield return For(1.2f);
            yield return Stage(people, runner, name, 3f, null);
            foreach (var s in people) runner.StartCoroutine(s.View.OnStrike(s.View.Body.position + Ahead * 0.12f, true));
            yield return For(1.6f);
        }
        private const int CountedBefore = 3;

        private static IEnumerator Others(List<One> people, Runner runner, CombatFx fx)
        {
            foreach (var (item, arms) in new[] { ("w_pistol9", "pistol"), ("w_machete", "melee"), ((string)null, "unarmed"), ("w_sledge", "club2") })
            {
                foreach (var s in people) Armed(s, runner, fx, item);
                for (var n = Frames(1.2f); n > 0; n--) yield return null;
                yield return Stage(people, runner, $"combat:throw:{arms}", 0f, Throwing);
                yield return Stage(people, runner, $"pick11:throw_end:{arms}", 0.8f, null);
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
            foreach (var (n, foot, toes) in new[] { ("tL", HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes), ("tR", HumanBodyBones.RightFoot, HumanBodyBones.RightToes) })
                if (p.A.GetBoneTransform(toes) != null) Put(p, state, n, Vector3.SignedAngle(Vector3.forward, Vector3.ProjectOnPlane(P(toes) - P(foot), Vector3.up), Vector3.up));
            // (the first frame of a state is timed against the last frame of the one before it: Extra runs through every recorded state)
            if (p.At != null && Time.frameCount - _lastExtra <= 1) { Put(p, state, "rP", Mathf.Abs(Mathf.DeltaAngle(p.Yp, yp)) * 60f); Put(p, state, "rS", Mathf.Abs(Mathf.DeltaAngle(p.Ys, ys)) * 60f); }
            p.Yp = yp; p.Ys = ys; p.At = state;
            HeldNow(p, state);
            if (f.Current != p.Was) { p.Seen += (p.Seen.Length > 0 ? ">" : "") + f.Current; p.Was = f.Current; }
        }

        /// <summary>A held state's count for one person: the frames each arm is held and those no plane clears in; the elbow plane's jumps (degrees in one frame); the frames the laid hold changes in, and
        /// the off hand's and the gun hand's way in one frame (cm, less the hips' own) in those and in the others.</summary>
        private sealed class Sum { public int N, Ten, Twenty; public readonly int[] Held = new int[2], Shut = new int[2]; public readonly float[] Turn = new float[2], Deep = new float[2]; public readonly List<float>[] Way = { new(), new(), new(), new() }; }
        private static readonly FieldInfo Laid = typeof(Fighter).GetField("_laid", BindingFlags.Instance | BindingFlags.NonPublic), LaidFrame = typeof(Fighter).GetField("_laidFrame", BindingFlags.Instance | BindingFlags.NonPublic);
        private static void HeldNow(One p, string state)
        {
            p.Arms ??= p.Go.GetComponentInChildren<ArmClearance>(); if (p.Arms == null) return;
            var c = p.Arms; var fresh = Time.frameCount - c.HeldSolvedFrame <= 1; if (!p.Sums.TryGetValue(state, out var s)) p.Sums[state] = s = new Sum();
            var next = Time.frameCount - p.HeldAt == 1; s.N++;
            for (var k = 0; k < 2; k++)   // (0 the right, the gun hand's; 1 the left)
            {
                if (!(fresh && (k == 0 ? c.HeldSolvedR : c.HeldSolvedL))) { p.Plane[k] = float.NaN; continue; }
                var deg = c.HeldOut[k * 4 + 1]; s.Held[k]++; if (c.HeldOut[k * 4 + 2] < 0.5f) s.Shut[k]++; s.Turn[k] = Mathf.Max(s.Turn[k], Mathf.Abs(deg)); s.Deep[k] = Mathf.Max(s.Deep[k], c.HeldOut[k * 4 + 3]);
                if (next && !float.IsNaN(p.Plane[k])) { var j = Mathf.Abs(deg - p.Plane[k]); if (j >= 9.999f) s.Ten++; if (j >= 19.999f) s.Twenty++; }
                p.Plane[k] = deg;
            }
            var laid = (int)LaidFrame.GetValue(p.View.Fighter) >= Time.frameCount - 1 && Laid.GetValue(p.View.Fighter) is CombatMotion.ReadyHold h ? h : (CombatMotion.ReadyHold?)null;
            Vector3 hips = p.A.GetBoneTransform(HumanBodyBones.Hips).position, off = p.A.GetBoneTransform(HumanBodyBones.LeftHand).position - hips, main = p.A.GetBoneTransform(HumanBodyBones.RightHand).position - hips;
            if (next && laid is { } now && p.LaidWas is { } was) { var k = CombatMotion.HoldApart(was, now) > 1e-6 ? 0 : 2; s.Way[k].Add((off - p.OffWas).magnitude * 100f); s.Way[k + 1].Add((main - p.MainWas).magnitude * 100f); }
            p.LaidWas = laid; p.OffWas = off; p.MainWas = main; p.HeldAt = Time.frameCount;
        }
        private static StringBuilder HeldRows(List<One> people)
        {
            var b = new StringBuilder(); static string Q(List<float> v, float q) { if (v.Count == 0) return ""; var o = v.OrderBy(x => x).ToList(); return F(o[Mathf.RoundToInt(q * (o.Count - 1))]); }
            foreach (var p in people) foreach (var (state, s) in p.Sums)
            {
                if (s.Held[0] + s.Held[1] == 0) continue;
                b.Append(_who).Append(',').Append(p.Id).Append(',').Append(state).Append(',').Append(s.N); for (var k = 0; k < 2; k++) b.Append(',').Append(s.Held[k]).Append(',').Append(s.Shut[k]).Append(',').Append(F(s.Turn[k])).Append(',').Append(F(s.Deep[k]));
                b.Append(',').Append(s.Ten).Append(',').Append(s.Twenty); for (var k = 0; k < 4; k++) b.Append(',').Append(s.Way[k].Count).Append(',').Append(Q(s.Way[k], 0.5f)).Append(',').Append(Q(s.Way[k], 0.98f)).Append(',').Append(Q(s.Way[k], 1f));
                b.Append('\n');
            }
            return b;
        }

        private static readonly HashSet<string> GunIn = new() { "pick5:raise", "pick5:lower", "combat:aim:rifle_shot", "combat:aim:rifle_burst", "combat:hit:rifle_from_aim", "combat:dodge:rifle_from_aim" };
        private static readonly HashSet<string> FeetIn = new() { "combat:ready:rifle", "combat:throw:rifle_out", "pick11:throw_end:rifle", "combat:ready:rifle_thrown" };
        private static readonly Dictionary<string, FieldInfo> _own = new();
        private static T Own<T>(object of, string name)
        {
            var key = of.GetType().Name + "." + name;
            if (!_own.TryGetValue(key, out var fi)) _own[key] = fi = of.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            return fi != null && fi.GetValue(of) is T v ? v : throw new System.InvalidOperationException("no field " + key);
        }

        /// <summary>One frame of a state read frame by frame, for one person (gun.csv, feet.csv).</summary>
        private static void Frame(One p, string state, int i)
        {
            if (_who == "A2") return;
            var f = p.View.Fighter; Vector3 P(HumanBodyBones b) => p.A.GetBoneTransform(b).position;
            StringBuilder Head(StringBuilder b) { var layer = f.Animator.GetLayerIndex(CombatMotion.FullLayer); return b.Append(_who).Append(',').Append(p.Id).Append(',').Append(state).Append(',').Append(i).Append(',').Append(f.Current).Append(',').Append(f.Animator.IsInTransition(layer) ? '1' : '0'); }
            if (GunIn.Contains(state))
            {
                p.Arms ??= p.Go.GetComponentInChildren<ArmClearance>(); if (p.Arms == null) throw new System.InvalidOperationException(p.Id + ": no arm clearance");
                Head(_gun).Append(',').Append(F(f.GunOff)).Append(',').Append(F(p.Yp)).Append(',').Append(F(p.Ys));
                foreach (var (u, l, k) in new[] { (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, 0), (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, 1) })
                    _gun.Append(',').Append(F(Vector3.Angle(P(l) - P(u), Vector3.down))).Append(',').Append(F(p.Arms.Turned[k])).Append(',').Append(p.Arms.PushPart[k]).Append(',').Append(F(p.Arms.PushDeg[k])).Append(',').Append(F(p.Arms.PushDepth[k]));
                _gun.Append('\n');
            }
            if (!FeetIn.Contains(state)) return;
            Head(_feet).Append(',').Append(F(f.StandYaw));
            foreach (var (u, l, a, own, sole) in new[] { (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, "_fl", f.SoleOver.x), (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, "_fr", f.SoleOver.y) })
            {
                var foot = Own<object>(f, own); var at = P(a) - p.Go.transform.position;
                _feet.Append(',').Append(Own<bool>(foot, "Stepping") ? '1' : '0').Append(',').Append(Own<bool>(foot, "Pinned") ? '1' : '0').Append(',').Append(F(sole * 100f)).Append(',').Append(F(Vector3.Angle(P(l) - P(u), P(a) - P(l)))).Append(',').Append(F(at.x * 100f)).Append(',').Append(F(at.z * 100f));
            }
            _feet.Append('\n');
        }

        private static IEnumerator Counted(IEnumerator inner, System.Action done) { try { while (inner.MoveNext()) yield return inner.Current; } finally { done(); } }

        /// <summary>A state recorded as the gate records it (its names, its 8 readings of the skin a second); for its first <paramref name="dense"/> frames the second probe reads the skin
        /// every frame into a list of its own (frames.csv).</summary>
        private static IEnumerator Stage(List<One> people, Runner runner, string name, float hold, System.Func<AnimatedUnitView, IEnumerator> act, int dense = 0, System.Func<One, string> per = null)
        {
            foreach (var p in people)
            {
                var state = per != null ? per(p) : name;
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
                    var state = per != null ? per(p) : name;
                    Extra(p, state); Frame(p, state, i);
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
            if (dense > 0) foreach (var p in people) Soles(p, name);
            foreach (var p in people) { var state = per != null ? per(p) : name; p.Probe.Kind = p.Fine.Kind = null; _plays.Append(_who).Append(',').Append(p.Id).Append(',').Append(p.Female ? "f" : "m").Append(',').Append(state).Append(',').Append(p.Seen).Append('\n'); }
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
#endif

        private static IEnumerator Cast(System.Func<object> of)
        {
#if UNITY_EDITOR
            var job = (Job)of(); _job = job.Name; Directory.CreateDirectory(Path.Combine(Out, Fallen));
            foreach (var (file, head) in new[] { ("log.txt", ""),   // (the runner may play the launch again: each afresh)
                ("cells.csv", "arm,person,state,measure,n,p2,p50,p98,min,max,mean,pass,why\n"), ("frames.csv", "arm,person,state,frame,current,fading,t,c1,holdW,yP,yS\n"),
                ("touch.csv", "arm,person,state,hz,frame,current,fading,t,c1,holdW,what\n"), ("plays.csv", "arm,person,sex,state,plays\n"), ("soles.csv", "arm,person,state,side,frame,f1,f2\n"),
                ("gun.csv", "arm,person,state,frame,current,fading,gunoff,yP,yS,aL,turnedL,partL,pushL,depthL,aR,turnedR,partR,pushR,depthR\n"),
                ("feet.csv", "arm,person,state,frame,current,fading,turn,stepL,pinL,soleL,kneeL,xL,zL,stepR,pinR,soleR,kneeR,xR,zR\n"), ("share.csv", "arm,person,planted,fast\n"),
                ("held.csv", "arm,person,state,n,heldR,shutR,turnR,deepR,heldL,shutL,turnL,deepL,ten,twenty,nOffC,offC50,offC98,offCmax,nMainC,mainC50,mainC98,mainCmax,nOff,off50,off98,offmax,nMain,main50,main98,mainmax\n") })
            {
                File.WriteAllText(Path.Combine(Out, file), head);
                if (head.Length > 0) File.WriteAllText(Path.Combine(Out, Fallen, file), head);
            }
            yield return Played(job.Name, t0 => Run(job, t0));
#else
            yield break;
#endif
        }

        private static readonly string[] Every = { "A", "M", "T", "E", "P", "N", "G", "U", "UT", "UN", "UTN", "V", "VT", "VN", "VTN", "A2" };
        // (the same with the aim's hips only in their own arm: the other set of the same jobs, for the coordinator's ruling on them)
        private static readonly string[] NoHips = { "A", "M", "T", "E", "P", "N", "G", "X", "XT", "XN", "XTN", "Y", "YT", "YN", "YTN", "A2" };
        private static string[] But(string[] arms, params string[] not) => arms.Where(a => !not.Contains(a)).ToArray();
        private static IEnumerator EveryArm(int ten) => Tens("ten_", ten, Every);
        private static IEnumerator Tens(string name, int ten, string[] arms) => Cast(() =>
#if UNITY_EDITOR
            new Job { Name = name + ten, Whole = true, From = (ten - 1) * 10, To = ten * 10, Arms = arms, More = After(arms) });
#else
            null);
#endif
#if UNITY_EDITOR
        /// <summary>The parts after the arms, in the order they are wanted: the feet decide the aim's hips; the others last, the first to go if the clock runs short.</summary>
        private static (string, string[], System.Func<List<One>, Runner, CombatFx, IEnumerator>)[] After(string[] arms) => new (string, string[], System.Func<List<One>, Runner, CombatFx, IEnumerator>)[] {
            ("the feet", But(arms, "M", "E", "N", "G", "A2"), Feet), ("from the aim", But(arms, "E", "A2"), FromAim), ("the club", arms.Where(a => a is "A" or "A2" || Has(a, 'e')).ToArray(), ClubReady), ("others", arms.Contains("PSV") ? new[] { "PS", "PSW", "PSV" } : arms.Contains("PSTR") ? new[] { "A", "PS", "PSTR" } : arms.Contains("UTNSL") ? new[] { "A", "UN", "UTNSL" } : new[] { "A", "T" }, Others) };
#endif
        /// <summary>People 1 to 10's parts after the arms, alone: their sixteen arms are HipsApart_1's of ea37eb7e, which stopped before these (amendment 5).</summary>
        [UnityTest, Order(20), Timeout(16200000)] public IEnumerator TheRestHipsApart() => Cast(() =>
#if UNITY_EDITOR
            new Job { Name = "apart_1_rest", From = 0, To = 10, Arms = System.Array.Empty<string>(), More = After(NoHips) });
#else
            null);
#endif
        // (pick 12, 2026-12-26: the aim's hips with the rest; the ready's turn with the standing stand-off, s, and the held foot on its ground, l, the cures of what the turn opened)
        private static readonly string[] Next = { "A", "L", "S", "UN", "UNL", "UTN", "UTNS", "UTNSL", "A2" };
        [UnityTest, Order(21), Timeout(16200000)] public IEnumerator Twelve_1() => Tens("twelve_", 1, Next);
        [UnityTest, Order(22), Timeout(16200000)] public IEnumerator Twelve_2() => Tens("twelve_", 2, Next);
        [UnityTest, Order(23), Timeout(16200000)] public IEnumerator Twelve_3() => Tens("twelve_", 3, Next);
        [UnityTest, Order(24), Timeout(16200000)] public IEnumerator Twelve_4() => Tens("twelve_", 4, Next);
        [UnityTest, Order(25), Timeout(16200000)] public IEnumerator Twelve_5() => Tens("twelve_", 5, Next);
        [UnityTest, Order(26), Timeout(16200000)] public IEnumerator Twelve_6() => Tens("twelve_", 6, Next);
        [UnityTest, Order(27), Timeout(16200000)] public IEnumerator Twelve_7() => Tens("twelve_", 7, Next);
        [UnityTest, Order(28), Timeout(16200000)] public IEnumerator Twelve_8() => Tens("twelve_", 8, Next);
        [UnityTest, Order(29), Timeout(5400000)] public IEnumerator TheFightsFeetTwelve() => TheFeet("feet_twelve", "A", "L", "UN", "UNL", "UTN", "UTNSL", "A2");
        // (pick 13, 2026-12-26: what pick 12 passed together, p and s; the ready's turn with the causes of what it opened there mended: h only the states on the ready's own feet turn, at the actor's rate; r a slip's
        // off hand lets go of the gun where it held it)
        private static readonly string[] Mended = { "A", "PS", "PSW", "PST", "PSTR", "PSTW", "A2" };
        [UnityTest, Order(31), Timeout(16200000)] public IEnumerator Thirteen_1() => Tens("thirteen_", 1, Mended);
        [UnityTest, Order(32), Timeout(16200000)] public IEnumerator Thirteen_2() => Tens("thirteen_", 2, Mended);
        [UnityTest, Order(33), Timeout(16200000)] public IEnumerator Thirteen_3() => Tens("thirteen_", 3, Mended);
        [UnityTest, Order(34), Timeout(16200000)] public IEnumerator Thirteen_4() => Tens("thirteen_", 4, Mended);
        [UnityTest, Order(35), Timeout(16200000)] public IEnumerator Thirteen_5() => Tens("thirteen_", 5, Mended);
        [UnityTest, Order(36), Timeout(16200000)] public IEnumerator Thirteen_6() => Tens("thirteen_", 6, Mended);
        [UnityTest, Order(37), Timeout(16200000)] public IEnumerator Thirteen_7() => Tens("thirteen_", 7, Mended);
        [UnityTest, Order(38), Timeout(16200000)] public IEnumerator Thirteen_8() => Tens("thirteen_", 8, Mended);
        // (pick 14, 2026-12-26: the arm of a hold on its way gives way to the body itself, by its depth, not to the air round it)
        private static readonly string[] ByDepth = { "PS", "PSW", "PSV" };
        [UnityTest, Order(41), Timeout(16200000)] public IEnumerator Fourteen_1() => Tens("fourteen_", 1, ByDepth);
        [UnityTest, Order(42), Timeout(16200000)] public IEnumerator Fourteen_2() => Tens("fourteen_", 2, ByDepth);
        [UnityTest, Order(43), Timeout(16200000)] public IEnumerator Fourteen_3() => Tens("fourteen_", 3, ByDepth);
        [UnityTest, Order(44), Timeout(16200000)] public IEnumerator Fourteen_4() => Tens("fourteen_", 4, ByDepth);
        [UnityTest, Order(45), Timeout(16200000)] public IEnumerator Fourteen_5() => Tens("fourteen_", 5, ByDepth);
        [UnityTest, Order(46), Timeout(16200000)] public IEnumerator Fourteen_6() => Tens("fourteen_", 6, ByDepth);
        [UnityTest, Order(47), Timeout(16200000)] public IEnumerator Fourteen_7() => Tens("fourteen_", 7, ByDepth);
        [UnityTest, Order(48), Timeout(16200000)] public IEnumerator Fourteen_8() => Tens("fourteen_", 8, ByDepth);
        // (pick 14's rule 2: the slip out of the aim, which the ten parts above leave out for every arm without the turn; the two ways out of the aim alone, everybody, in two halves)
        private static bool _slipToo;
        private static IEnumerator Slips(int from, int to)
        {
#if UNITY_EDITOR
            _slipToo = true;
            for (var t = from; t <= to; t++)
            {
                var ten = t;
                yield return Cast(() => new Job { Name = "slip14_" + ten, Whole = true, From = (ten - 1) * 10, To = ten * 10, Arms = System.Array.Empty<string>(),
                    More = new (string, string[], System.Func<List<One>, Runner, CombatFx, IEnumerator>)[] { ("from the aim", ByDepth, FromAim) } });
            }
            _slipToo = false;
#else
            yield break;
#endif
        }
        [UnityTest, Order(49), Timeout(16200000)] public IEnumerator FourteenSlip_1() => Slips(1, 4);
        [UnityTest, Order(50), Timeout(16200000)] public IEnumerator FourteenSlip_2() => Slips(5, 8);
        [UnityTest, Order(39), Timeout(5400000)] public IEnumerator TheFightsFeetThirteen() => TheFeet("feet_thirteen", "A", "PS", "PSTR", "A2");
        [UnityTest, Order(1), Timeout(16200000)] public IEnumerator EveryArm_1() => EveryArm(1);
        [UnityTest, Order(2), Timeout(16200000)] public IEnumerator EveryArm_2() => EveryArm(2);
        [UnityTest, Order(3), Timeout(16200000)] public IEnumerator EveryArm_3() => EveryArm(3);
        [UnityTest, Order(4), Timeout(16200000)] public IEnumerator EveryArm_4() => EveryArm(4);
        [UnityTest, Order(5), Timeout(16200000)] public IEnumerator EveryArm_5() => EveryArm(5);
        [UnityTest, Order(6), Timeout(16200000)] public IEnumerator EveryArm_6() => EveryArm(6);
        [UnityTest, Order(7), Timeout(16200000)] public IEnumerator EveryArm_7() => EveryArm(7);
        [UnityTest, Order(8), Timeout(16200000)] public IEnumerator EveryArm_8() => EveryArm(8);
        [UnityTest, Order(11), Timeout(16200000)] public IEnumerator HipsApart_1() => Tens("apart_", 1, NoHips);
        [UnityTest, Order(12), Timeout(16200000)] public IEnumerator HipsApart_2() => Tens("apart_", 2, NoHips);
        [UnityTest, Order(13), Timeout(16200000)] public IEnumerator HipsApart_3() => Tens("apart_", 3, NoHips);
        [UnityTest, Order(14), Timeout(16200000)] public IEnumerator HipsApart_4() => Tens("apart_", 4, NoHips);
        [UnityTest, Order(15), Timeout(16200000)] public IEnumerator HipsApart_5() => Tens("apart_", 5, NoHips);
        [UnityTest, Order(16), Timeout(16200000)] public IEnumerator HipsApart_6() => Tens("apart_", 6, NoHips);
        [UnityTest, Order(17), Timeout(16200000)] public IEnumerator HipsApart_7() => Tens("apart_", 7, NoHips);
        [UnityTest, Order(18), Timeout(16200000)] public IEnumerator HipsApart_8() => Tens("apart_", 8, NoHips);

        /// <summary>The fight's feet test itself (CombatMotionPlayTests), once an arm in this launch: what it says, and its two people's planted frames and those over 10 cm/s (fightsfeet.txt). It fails only if it cannot run.</summary>
        [UnityTest, Order(9), Timeout(5400000)] public IEnumerator TheFightsFeetWithEveryArm() => TheFeet("feet", "A", "M", "T", "E", "P", "G", "U", "UT", "UN", "UTN", "A2");
        [UnityTest, Order(19), Timeout(5400000)] public IEnumerator TheFightsFeetHipsApart() => TheFeet("feet_apart", "A", "M", "T", "E", "P", "G", "X", "XT", "XN", "XTN", "A2");
        /// <summary>TEMP (2026-12-26): which part takes a woman's off hand off the long gun's grip, and when (batch 3: 2.1 and 2.7 cm, 2 allowed). Every frame of the test's own aim and fire.</summary>
        private static bool Grips;
        [UnityTest, Order(40), Timeout(5400000)] public IEnumerator TheGripThirteen()
        {
            var rows = new StringBuilder("arm,who,weapon,frame,state,next,t,off_cm,hold,offw,fix,standoff_cm,stretch,elbow\n"); var n = 0;
            float F(Fighter f, string name) => typeof(Fighter).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(f) is float v ? v : float.NaN;
            CombatMotionPlayTests.TheGrip = (who, f) =>
            {
                var a = f.Animator; if (a == null || !who.Contains("556") && !who.Contains("308")) return;
                Transform u = a.GetBoneTransform(HumanBodyBones.LeftUpperArm), l = a.GetBoneTransform(HumanBodyBones.LeftLowerArm), h = a.GetBoneTransform(HumanBodyBones.LeftHand);
                float ul = (l.position - u.position).magnitude, lh = (h.position - l.position).magnitude, uh = (h.position - u.position).magnitude;
                rows.Append(System.FormattableString.Invariant($"{_arm0},{who},{n++},{f.Current},{f.FullWeight:0.000},{Time.time:0.000},{f.OffError * 100f:0.00},{F(f, "_holdW"):0.000},{F(f, "_offW"):0.000},{F(f, "_fixW"):0.000},{f.StandOff * 100f:0.00},{uh / (ul + lh):0.0000},{Vector3.Angle(u.position - l.position, h.position - l.position):0.0}\n"));
            };
            Grips = true;
            try { var run = TheFeet("grip_thirteen", "PS", "PSW", "PSV"); while (run.MoveNext()) yield return run.Current; }
            finally { Grips = false; CombatMotionPlayTests.TheGrip = null; File.WriteAllText(Path.Combine(Out, "grip.csv"), rows.ToString()); }
        }
        private static string _arm0 = "-";
        private static IEnumerator TheFeet(string name, params string[] arms)
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true; _job = name; Directory.CreateDirectory(Out); File.WriteAllText(Path.Combine(Out, "log.txt"), "");
            var said = new StringBuilder(); string broke = null;
            foreach (var arm in arms)
            {
                _arm0 = arm; Switch(arm); said.Append("== ").Append(arm).Append('\n'); CombatMotionPlayTests.TheShare = (who, fast, planted) => said.Append($"share: {who}: {fast} of {planted}\n");
                var of = new CombatMotionPlayTests(); var stack = new Stack<IEnumerator>(); stack.Push((Grips ? of.WeaponsStayInHandAndTheOffHandOnItsGrip() : of.TheFightsFeetStandOnTheGroundAndStepBetweenStances()));
                var end = "passes";
                while (stack.Count > 0)
                {
                    object now;
                    try
                    {
                        if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
                        now = stack.Peek().Current;
                        if (now is IEnumerator deeper) { stack.Push(deeper); continue; }
                    }
                    catch (AssertionException e) { end = e.Message; break; }
                    catch (System.Exception e) { end = broke = "ERROR " + e; break; }
                    yield return now;
                }
                while (stack.Count > 0) (stack.Pop() as System.IDisposable)?.Dispose();
                said.Append(end.Trim()).Append('\n'); Note($"the fight's feet, {arm}: {end}");
                yield return of.CleanUp();
                yield return BootTests.Clear();
            }
            CombatMotionPlayTests.TheShare = null; Switch("A"); Fighter.RecordAnimatorKnees = false; Time.captureDeltaTime = 0f;
            File.WriteAllText(Path.Combine(Out, "fightsfeet.txt"), said.ToString());
            Assert.That(broke, Is.Null);
#else
            yield break;
#endif
        }
    }
}
