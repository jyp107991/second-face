// TEMP (m3feet, 2026-12-22; branch wip/pick-feet3 only, never for main): the batch 3 foot pick, both trees in one launch. It writes no
// verdict. Tree a is batch 2 as it lands; tree b is a with this pick's lines on. Each line is switched here, never by a rebuild:
//  down_f   the women's way down into cover (crouch_down_f_accad, rebuilt): the clip, the facts baked from it, its applied root path
//  rise_m   the men's way up with a long gun or a club (rise_long_m_built, rebuilt): the clip and the facts baked from it
//  rise_f   the women's way up (rise_long_f_built and rise_f_built, cut from another take of the hold's own actress): the clips and their facts
//  heading  a held foot keeps its heading through a crossfade (Fighter.HeldHeading)
// A line's new clip stands at its own path; batch 2's copy of it stands in Combat/Motion/Pick3A under the same file name (its import rules
// go by the name). Pick3Setup (before play mode) configures the new clips, makes their stance blocks from the build's own playback and
// refreshes the set's facts, as a landing does; Combat/Pick3/CombatSet_A.asset is batch 2's own set.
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
using SecondFace.Game.People;
using SecondFace.Game.World;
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
        private static Pick3Tree Pick3;   // (null but while a tree of the pick runs)

        private const int Pick3Min = 330 * 60 * 1000;
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3_1() => Pick3Run(1, "a", "b");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3_2() => Pick3Run(2, "a", "b");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3_3() => Pick3Run(3, "a", "b");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3_4() => Pick3Run(4, "a", "b");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3_5() => Pick3Run(5, "a", "b");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3_6() => Pick3Run(6, "a", "b");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3_7() => Pick3Run(7, "a", "b");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3_8() => Pick3Run(8, "a", "b");
        // the control: tree a twice over the first ten (what differs between two runs of one tree in one launch)
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3_ctl() => Pick3Run(1, "a", "a2");
        // tree c, the clips without the held heading, run only if the reading asks for it (a new failing cell not told apart by a and b)
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3c_1() => Pick3Run(1, "c");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3c_2() => Pick3Run(2, "c");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3c_3() => Pick3Run(3, "c");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3c_4() => Pick3Run(4, "c");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3c_5() => Pick3Run(5, "c");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3c_6() => Pick3Run(6, "c");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3c_7() => Pick3Run(7, "c");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3c_8() => Pick3Run(8, "c");

        // tree d, everything but the women's way up: which of the women's two clips a new failing cell of the way up is
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3d_1() => Pick3Run(1, "d");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3d_2() => Pick3Run(2, "d");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3d_3() => Pick3Run(3, "d");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3d_4() => Pick3Run(4, "d");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3d_5() => Pick3Run(5, "d");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3d_6() => Pick3Run(6, "d");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3d_7() => Pick3Run(7, "d");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3d_8() => Pick3Run(8, "d");

        // tree e, the women's way up alone, beside tree a in the same launch: the 25 women of the cast, ten a launch (no man among them, whose
        // longer ways up move the frames the clipping is read on)
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3e_1() => Pick3Run(1, true, "a", "e");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3e_2() => Pick3Run(2, true, "a", "e");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(Pick3Setup))] public IEnumerator FeetPick3e_3() => Pick3Run(3, true, "a", "e");

        private static string[] LinesOf(string tree) => tree switch
        {
            "a" or "a2" => new string[0],
            "b" => Pick3Tree.Lines,
            "c" => Pick3Tree.Lines.Where(l => l != "heading").ToArray(),
            "d" => Pick3Tree.Lines.Where(l => l != "rise_f").ToArray(),
            "e" => new[] { "rise_f" },
            "t0" => new string[0], "t1" => new[] { "throw_f" }, "t2" => new[] { "throw_f", "throw_rate" },   // TEMP throw5 (m3feet 2026-12-22, branch wip/pick-throw5 only)
            _ => throw new ArgumentException(tree),
        };

        /// <summary>Ten of the cast (the whole-cast verdict's own chunk <paramref name="chunk"/>, 1 to 8) through the fight, once a tree. Each
        /// tree starts at a frame that is a multiple of 60 with the same random seed. It passes when every tree ran to its end and wrote its
        /// files, whatever the measures say.</summary>
        private IEnumerator Pick3Run(int chunk, params string[] trees) => Pick3Run(chunk, false, trees);

        private IEnumerator Pick3Run(int chunk, bool women, params string[] trees)
        {
            LogAssert.ignoreFailingMessages = true;   // (an error line is counted by the reader, never the end of the run)
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var all = cat.People.Where(e => e != null && e.Prefab != null).Select(e => e.Id).OrderBy(s => s).ToArray();   // (EveryPerson's order)
            var ids = (women ? all.Where(Female) : all).Skip((chunk - 1) * 10).Take(10).ToArray();
            var part = women ? "w" + chunk : chunk.ToString();   // (the files' names; the women's are apart from the cast's chunks)
            Pick3Tree.Out($"pick3_people_{part}.json", JsonConvert.SerializeObject(new { chunk, cast = all.Length, people = ids.Select(i => new { id = i, female = Female(i) }) }, Formatting.Indented));
            yield return Pick3Tree.MeasurePath();
            yield return Pick3Tree.MeasureThrow();   // TEMP throw5 (m3feet 2026-12-22, branch wip/pick-throw5 only)
            var done = 0;
            foreach (var t in trees)
            {
                var name = $"motion_gate_pick3_{t}_{part}";
                for (var i = 0; i < 60 && Time.frameCount % 60 != 0; i++) yield return null;
                UnityEngine.Random.InitState(20261222);
                Pick3 = new Pick3Tree(t, LinesOf(t), name);
                Debug.Log($"TEMP pick3: chunk {chunk} tree {t} lines [{string.Join(",", LinesOf(t))}] begins at frame {Time.frameCount}: {string.Join(", ", ids)}");
                var inner = Fixed(Gate(ids, name, captures: false, assert: false));
                try { while (inner.MoveNext()) yield return inner.Current; }
                finally { Pick3.End(); Pick3 = null; }
                foreach (var f in new[] { name + ".json", name + "_c1v.json", name + "_trace.csv", name + "_m_trace.csv" }) Pick3Tree.Keep(f);
                if (File.Exists(Path.Combine(Pick3Tree.Dir, name + ".json"))) done++;
                Debug.Log($"TEMP pick3: chunk {chunk} tree {t} done at frame {Time.frameCount}");
            }
            Assert.That(done, Is.EqualTo(trees.Length), "TEMP pick3: the trees done");
        }

        /// <summary>The visits the gate does not make: down into cover, held, and up again with every other weapon (the long gun's way down is
        /// the gate's own, its way up is read in place).</summary>
        private static readonly (string Item, string Arms)[] Pick3Visits = { ("w_pistol9", "pistol"), ("w_machete", "melee"), (null, "unarmed"), ("w_sledge", "club2") };

        /// <summary>The way up, read (never moved) from the frame of the order to 0.7 s after the fighter has left the rise.</summary>
        private static IEnumerator Pick3Up(List<Subject> people, List<AnimatedUnitView> views, string state)
        {
            var since = new float[people.Count];
            for (var i = 0; i < 480; i++)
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
    }

    /// <summary>One tree of the pick.</summary>
    public sealed partial class Pick3Tree
    {
        public static readonly string[] Lines = { "down_f", "rise_m", "rise_f", "heading" };
        /// <summary>The clips of each line.</summary>
        public static readonly (string Line, string Clip)[] Clips = { ("down_f", "crouch_down_f_accad"), ("rise_m", "rise_long_m_built"), ("rise_f", "rise_long_f_built"), ("rise_f", "rise_f_built") };
        public const string Motion = "Assets/SecondFace/Combat/Motion/", OldMotion = Motion + "Pick3A/";
        public const string OldSet = "Assets/SecondFace/Combat/Pick3/CombatSet_A.asset", NewSet = "Assets/SecondFace/Combat/CombatSet.asset";

        /// <summary>The runner's own artifact folder (test-results at the repository's root; the project's own test-results is not uploaded).</summary>
        public static string Dir { get { var d = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "test-results")); Directory.CreateDirectory(d); return d; } }
        public static void Out(string file, string text) => File.WriteAllText(Path.Combine(Dir, file), text);
        public static void Keep(string file)
        {
            var from = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results", file));
            if (!File.Exists(from)) return;
            if (!file.EndsWith(".csv")) { File.Copy(from, Path.Combine(Dir, file), true); return; }
            using var i = File.OpenRead(from); using var o = File.Create(Path.Combine(Dir, file + ".gz")); using var z = new GZipStream(o, CompressionMode.Compress);
            i.CopyTo(z);
        }

        public readonly string Name; public readonly HashSet<string> On;
        private readonly string _file;
        private readonly StringBuilder _trace = new();
        private RuntimeAnimatorController _loco; private CombatSet _set; private WorldAssets _assets;

        public Pick3Tree(string name, string[] on, string file) { Name = name; On = new HashSet<string>(on); _file = file; }

        /// <summary>The world's assets with this tree's controller and set in their place.</summary>
        public WorldAssets Assets(WorldAssets real)
        {
            Fighter.HeldHeading = On.Contains("heading");
            // the controller: every line's clip that is off, back to batch 2's copy (both trees run through an override controller)
            var oc = new AnimatorOverrideController(ThrowOn(real.Locomotion)) { name = "Locomotion_pick3_" + Name };
            var said = new List<string>();
            foreach (var (line, clip) in Clips)
            {
                var now = ClipAt(Motion + clip + ".fbx"); var old = ClipAt(OldMotion + clip + ".fbx");
                Assert.That(now, Is.Not.Null, clip); Assert.That(old, Is.Not.Null, clip + " (batch 2's)");
                Assert.That(real.Locomotion.animationClips.Contains(now), Is.True, $"{clip}: the controller plays it");
                if (line != "rise_f") Assert.That(old.length, Is.EqualTo(now.length).Within(1e-3f), clip + ": both of one length");   // (rise_f: another take, 1.07 s for 1.55 s)
                if (!On.Contains(line)) oc[now] = old;
                said.Add($"{clip} {(On.Contains(line) ? "new" : "old")}");
            }
            if (On.Contains("throw_f")) oc[ClipAt(Motion + ThrowOld + ".fbx")] = ClipAt(Motion + ThrowNew + ".fbx");   // TEMP throw5 (m3feet 2026-12-22, branch wip/pick-throw5 only)
            _loco = oc;
            // the facts: batch 2's own, and for a line that is on every fact its landing changes (the clip's own, and through the standing-foot
            // pools those of the clips of its capture and its actor)
            var a = AssetDatabase.LoadAssetAtPath<CombatSet>(OldSet); var b = AssetDatabase.LoadAssetAtPath<CombatSet>(NewSet);
            Assert.That(a, Is.Not.Null, OldSet); Assert.That(b, Is.Not.Null, NewSet);
            _set = Object.Instantiate(a); _set.name = "CombatSet_pick3_" + Name;
            var facts = _set.Clips.ToArray();
            Assert.That(b.Clips.Where(c => c.Name != ThrowNew).Select(c => c.Name), Is.EqualTo(facts.Select(c => c.Name)), "the two sets' clips");
            var made = b.Clips.ToDictionary(c => c.Name);
            for (var i = 0; i < facts.Length; i++)
            {
                var n = facts[i].Name; var fresh = made[n];
                if (n == ThrowOld || Same(facts[i], fresh)) continue;   // (today's throw: no state played it when the new set was baked)
                var line = n is "crouch_down_f_accad" or "crouch_hold_f_built" or "crouch_rifle_f_built" ? "down_f" : n is "rise_long_m_built" or "rise_m_built" ? "rise_m" : n is "rise_long_f_built" or "rise_f_built" or "prone_hold_f_accad" ? "rise_f" : "throw_f";
                if (On.Contains(line)) facts[i] = fresh;
                said.Add($"facts of {facts[i].Name} {(On.Contains(line) ? "new" : "old")} ({line})");
            }
            if (On.Contains("throw_f")) facts = facts.Append(made[ThrowNew]).ToArray();
            _set.Clips = facts; _set.Controller = oc;
            said.Add(ThrowSaid());   // TEMP throw5 (m3feet 2026-12-22, branch wip/pick-throw5 only)
            // the applied root path of the women's way down
            if (_oldRow == null) _oldRow = Table()[RowKey];
            Table()[RowKey] = On.Contains("down_f") ? _newRow : _oldRow;
            said.Add($"{RowKey} {(On.Contains("down_f") ? "measured" : "as compiled")}");
            _assets = Object.Instantiate(real); _assets.name = "WorldAssets_pick3_" + Name;
            _assets.Locomotion = oc; _assets.Combat = _set;
            Debug.Log($"TEMP pick3: tree {Name}: held heading {Fighter.HeldHeading}; {string.Join("; ", said)}");
            _trace.Append("person,state,f,current,t,fade,kneeL,kneeR,hips,ankLx,ankLy,ankLz,toeLx,toeLy,toeLz,ankRx,ankRy,ankRz,toeRx,toeRy,toeRz,clip_s,rate\n");
            return _assets;
        }

        public void End()
        {
            Fighter.HeldHeading = false; ThrowOff();   // TEMP throw5 (m3feet 2026-12-22, branch wip/pick-throw5 only)
            if (_oldRow != null) Table()[RowKey] = _oldRow;
            using (var o = File.Create(Path.Combine(Dir, _file + "_frames.csv.gz"))) using (var z = new GZipStream(o, CompressionMode.Compress))
            { var by = Encoding.UTF8.GetBytes(_trace.ToString()); z.Write(by, 0, by.Length); }
            if (_assets != null) Object.Destroy(_assets); if (_set != null) Object.Destroy(_set); if (_loco != null) Object.Destroy(_loco);
        }

        /// <summary>One person's frame as drawn (<see cref="Pick3Trace"/>), in the crouch and the way up only; cm, in the person's own frame.</summary>
        public void Frame(string person, string state, string current, float t, bool fade, Animator a, float clip, float rate)
        {
            var c = CultureInfo.InvariantCulture; var r = a.transform;
            Vector3 P(HumanBodyBones b) { var x = a.GetBoneTransform(b); return x != null ? r.InverseTransformPoint(x.position) * 100f : Vector3.zero; }
            string V(Vector3 v) => $"{v.x.ToString("0.00", c)},{v.y.ToString("0.00", c)},{v.z.ToString("0.00", c)}";
            var hl = P(HumanBodyBones.LeftUpperLeg); var kl = P(HumanBodyBones.LeftLowerLeg); var al = P(HumanBodyBones.LeftFoot);
            var hr = P(HumanBodyBones.RightUpperLeg); var kr = P(HumanBodyBones.RightLowerLeg); var ar = P(HumanBodyBones.RightFoot);
            _trace.Append(person).Append(',').Append(state).Append(',').Append(Time.frameCount).Append(',').Append(current).Append(',').Append(t.ToString("0.0000", c)).Append(fade ? ",1," : ",0,")
                .Append(Vector3.Angle(kl - hl, al - kl).ToString("0.00", c)).Append(',').Append(Vector3.Angle(kr - hr, ar - kr).ToString("0.00", c)).Append(',').Append(P(HumanBodyBones.Hips).y.ToString("0.00", c)).Append(',')
                .Append(V(al)).Append(',').Append(V(P(HumanBodyBones.LeftToes))).Append(',').Append(V(ar)).Append(',').Append(V(P(HumanBodyBones.RightToes))).Append(',').Append(clip.ToString("0.0000", c)).Append(',').Append(rate.ToString("0.000", c)).Append('\n');
        }

        public static AnimationClip ClipAt(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));

        /// <summary>One clip's facts, the same to within a bake on another machine (0.01 degrees, 0.1 mm, 1e-5 of the clip).</summary>
        public static bool Same(CombatSet.ClipFacts a, CombatSet.ClipFacts b)
        {
            static bool Fl(float[] x, float[] y, float tol) { if (x.Length != y.Length) return false; for (var i = 0; i < x.Length; i++) if (Mathf.Abs(x[i] - y[i]) > tol) return false; return true; }
            if (a.Name != b.Name || Mathf.Abs(a.Length - b.Length) > 1e-4f || a.Loop != b.Loop || !a.Events.SequenceEqual(b.Events) || !Fl(a.Times, b.Times, 1e-5f)) return false;
            if (!Fl(a.DownL, b.DownL, 1e-5f) || !Fl(a.DownR, b.DownR, 1e-5f) || !Fl(a.RollL, b.RollL, 1e-5f) || !Fl(a.RollR, b.RollR, 1e-5f)) return false;
            if (a.Turns.Length != b.Turns.Length) return false;
            for (var k = 0; k <= 200; k++)
            {
                var t = k / 200f;
                foreach (var left in new[] { true, false })
                {
                    if (a.Yaw(left, t, false, out var ya) != b.Yaw(left, t, false, out var yb) || Mathf.Abs(ya - yb) > 0.01f) return false;
                    for (var i = 0; i < a.Turns.Length; i++)
                    {
                        var x = a.Turns[i]; var y = b.Turns[i];
                        if (x.Skeleton != y.Skeleton) return false;
                        if (x.Foot(left, t, out var fa) != y.Foot(left, t, out var fb) || (fa - fb).magnitude > 1e-4f) return false;
                        if (x.Hip(left, t, out var ha) != y.Hip(left, t, out var hb) || (ha - hb).magnitude > 1e-4f) return false;
                        if (x.Pitch(left, t, out var pa) != y.Pitch(left, t, out var pb) || Mathf.Abs(pa - pb) > 0.01f) return false;
                    }
                }
                for (var i = 0; i < a.Turns.Length; i++)
                {
                    a.Turns[i].At(t, out var h0, out var l0, out var r0, out var s0); b.Turns[i].At(t, out var h1, out var l1, out var r1, out var s1);
                    if (Turned(h0, h1) > 0.01f || Turned(l0, l1) > 0.01f || Turned(r0, r1) > 0.01f || (s0 - s1).magnitude > 1e-4f) return false;
                }
            }
            return true;
        }
        // (the angle between two turns from their difference's vector part: Quaternion.Angle reads nothing under 0.08 degrees)
        private static float Turned(Quaternion a, Quaternion b) { var d = Quaternion.Inverse(a) * b; return 2f * Mathf.Asin(Mathf.Clamp01(new Vector3(d.x, d.y, d.z).magnitude)) * Mathf.Rad2Deg; }

        // ------------------------------------------------------------------------------ the applied root path of the women's way down

        private const string RowClip = "crouch_down_f_accad", RowState = "cover_down", RowKey = RowClip + "|" + RowState;
        private static AppliedSteps.Step _oldRow, _newRow;
        private static Dictionary<string, AppliedSteps.Step> Table() =>
            (Dictionary<string, AppliedSteps.Step>)typeof(AppliedSteps).GetField("Table", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);

        private sealed class Mover : MonoBehaviour
        {
            public Animator A; public AnimationClipPlayable Cp; public bool On; public readonly List<(float T, Vector3 Root)> Frames = new();
            private void OnAnimatorMove() { if (A == null) return; var d = A.deltaPosition; d.y = 0f; transform.position += d; }
            private void LateUpdate() { if (On) Frames.Add(((float)Cp.GetTime(), transform.position)); }
        }

        /// <summary>The row, measured as RootMotionTableTests measures it (the clip on its own actor, 1/60 s, no foot IK, its root applied; the
        /// window's frames, travel from the first; rounded as the table is). Batch 2's copy is measured too and must give the compiled row.</summary>
        public static IEnumerator MeasurePath()
        {
            if (_newRow != null) yield break;
            var keep = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 60f;
            yield return null; yield return null;
            var st = CombatMotion.State(RowState);
            AppliedSteps.TryGet(RowClip, RowState, out var compiled);
            foreach (var dir in new[] { OldMotion, Motion })
            {
                var path = dir + RowClip + ".fbx";
                var clip = ClipAt(path); var own = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().First();
                var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path), Vector3.zero, Quaternion.identity);
                var a = go.GetComponent<Animator>(); if (a == null) a = go.AddComponent<Animator>();
                a.avatar = own; a.runtimeAnimatorController = null; a.applyRootMotion = true; a.cullingMode = AnimatorCullingMode.AlwaysAnimate; a.enabled = true; a.Rebind();
                var mv = go.AddComponent<Mover>(); mv.A = a;
                var g = PlayableGraph.Create("pick3 path"); g.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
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
                var row = new AppliedSteps.Step(RowClip, RowState, Math.Round(a.humanScale, 4), Math.Round(st.From, 3), Math.Round(st.Cut, 3), Math.Round(f[0].T / clip.length, 6), Math.Round(1.0 / 60.0 / clip.length, 8), xs, zs, null);
                g.Destroy(); Object.DestroyImmediate(go);
                var worst = 0.0; for (var i = 0; i < Math.Min(row.Frames, compiled.Frames); i++) { var (x, z, _) = row.Sample(i); var (cx, cz, _) = compiled.Sample(i); worst = Math.Max(worst, Math.Max(Math.Abs(x - cx), Math.Abs(z - cz))); }
                Debug.Log(string.Format(CultureInfo.InvariantCulture, "TEMP pick3: path of {0}: {1} frames, humanScale {2}, end x {3:0.00000} z {4:0.00000}; the compiled row {5} frames, {6}, end x {7:0.00000} z {8:0.00000}; largest difference {9:0.00000} m",
                    path, row.Frames, row.HumanScale, row.X, row.Z, compiled.Frames, compiled.HumanScale, compiled.X, compiled.Z, worst));
                if (dir == Motion)
                {
                    _newRow = row;
                    Out("pick3_path.json", JsonConvert.SerializeObject(new { key = RowKey, humanScale = row.HumanScale, from = row.From, cut = row.Cut, t0 = row.T0, dt = row.Dt, n = row.Frames, x = xs, z = zs }));
                }
                else
                {
                    // (a control, kept with every chunk: the reader holds it to the same frames and 0.2 mm)
                    Out("pick3_path_control.json", JsonConvert.SerializeObject(new { frames = row.Frames, compiled = compiled.Frames, worst_m = worst }));
                }
                yield return null;
            }
            Time.captureDeltaTime = keep;
        }
    }

    /// <summary>After the probe: each person's knees, hips and feet as drawn, in the crouch and the way up.</summary>
    [DefaultExecutionOrder(10001)]
    public sealed class Pick3Trace : MonoBehaviour
    {
        public Pick3Tree Tree; public MotionProbe Probe; public Animator A; private int _layer = -2;
        private Fighter _f;
        private void LateUpdate()
        {
            if (Tree == null || Probe == null || Probe.Kind == null || Probe.State == null || !(Probe.State.StartsWith("combat:crouch:") || Probe.State.StartsWith("combat:cover_up:") || Probe.State.StartsWith("combat:throw:"))) return;
            if (_f == null) { _f = A.GetComponent<Fighter>(); if (_f == null) _f = A.GetComponentInParent<Fighter>(); }
            if (_layer == -2) _layer = A.GetLayerIndex(CombatMotion.FullLayer);
            var i = A.IsInTransition(_layer) ? A.GetNextAnimatorStateInfo(_layer) : A.GetCurrentAnimatorStateInfo(_layer);
            var ci = A.IsInTransition(_layer) ? A.GetNextAnimatorClipInfo(_layer) : A.GetCurrentAnimatorClipInfo(_layer);   // TEMP throw5 (m3feet 2026-12-22, branch wip/pick-throw5 only)
            Tree.Frame(Probe.Person, Probe.State, _f != null ? _f.Current : "", i.normalizedTime, A.IsInTransition(_layer), A, ci.Length > 0 && ci[0].clip != null ? ci[0].clip.length : 0f, i.speed * i.speedMultiplier);
        }
    }

    /// <summary>Before play mode: what a landing's editor steps make of the new clips (ConfigureAll for them, StanceWidthBuild.Capture and
    /// stance_sidecar.py, Reimport, RefreshFacts). The editor's assembly is reached by reflection (this one does not reference it).</summary>
    public sealed class Pick3Setup : IPrebuildSetup
    {
        private const string Ed = "SecondFace.EditorTools.", Asm = ", SecondFace.Editor";
        private const double Full = 35.3017906572796, Zero = 30.568655819183846;   // (stance_sidecar.py)
        private static MethodInfo M(string type, string name) => Type.GetType(Ed + type + Asm, true).GetMethod(name, BindingFlags.Public | BindingFlags.Static) ?? throw new MissingMethodException(type, name);
        private static string Sha(string p) { using var s = System.Security.Cryptography.SHA256.Create(); return BitConverter.ToString(s.ComputeHash(File.ReadAllBytes(p))).Replace("-", "").ToLowerInvariant(); }

        public void Setup()
        {
            var cfg = M("MotionImportPostprocessor", "Configure"); var log = new JObject();
            foreach (var (_, clip) in Pick3Tree.Clips)
            {
                var fbx = Pick3Tree.Motion + clip + ".fbx"; var json = Pick3Tree.Motion + clip + ".json"; var old = Pick3Tree.OldMotion + clip + ".fbx";
                // the controls first: batch 2's copy is configured already, and its own block comes out of this port of the writer
                Assert.That((bool)cfg.Invoke(null, new object[] { old }), Is.False, old + ": configured as batch 2 left it");
                var ctl = Block(old, "control"); var had = (JObject)JObject.Parse(File.ReadAllText(Pick3Tree.OldMotion + clip + ".json"))["stance_width"];
                var off = Off(ctl, had);   // (a control: the reader holds it to 1e-5)
                cfg.Invoke(null, new object[] { fbx });
                AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                var meta = Sha(fbx + ".meta");
                var blk = Block(fbx, $"own-actor playback (StanceWidthBuild.Capture, Unity {Application.unityVersion}): {fbx}, .fbx {Sha(fbx).Substring(0, 16)}, .meta {meta.Substring(0, 16)}, {{0}} keys");
                Place(json, blk);
                AssetDatabase.ImportAsset(json, ImportAssetOptions.ForceSynchronousImport);
                AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                foreach (var p in new[] { fbx, old })
                {
                    var arg = new object[] { p, null };
                    Assert.That((bool)M("StanceWidthBuild", "CurvesMatch").Invoke(null, arg), Is.True, $"{p}: {arg[1]}");
                }
                log[clip] = new JObject { ["fbx"] = Sha(fbx), ["meta"] = Sha(fbx + ".meta"), ["json"] = Sha(json), ["control_off"] = off };
                File.Copy(fbx + ".meta", Path.Combine(Pick3Tree.Dir, clip + ".fbx.meta.txt"), true); File.Copy(json, Path.Combine(Pick3Tree.Dir, clip + ".json"), true);
            }
            // TEMP throw5 (m3feet 2026-12-22, branch wip/pick-throw5 only)
            {
                var fbx = Pick3Tree.Motion + Pick3Tree.ThrowNew + ".fbx"; var json = Pick3Tree.Motion + Pick3Tree.ThrowNew + ".json"; var today = Pick3Tree.Motion + Pick3Tree.ThrowOld;
                Assert.That((bool)cfg.Invoke(null, new object[] { today + ".fbx" }), Is.False, today + ": configured as batch 2 left it");
                var off = Off(Block(today + ".fbx", "control"), (JObject)JObject.Parse(File.ReadAllText(today + ".json"))["stance_width"]);
                cfg.Invoke(null, new object[] { fbx });
                AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                Place(json, Block(fbx, $"own-actor playback (StanceWidthBuild.Capture, Unity {Application.unityVersion}): {fbx}, .fbx {Sha(fbx).Substring(0, 16)}, .meta {Sha(fbx + ".meta").Substring(0, 16)}, {{0}} keys"));
                AssetDatabase.ImportAsset(json, ImportAssetOptions.ForceSynchronousImport);
                AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                foreach (var f in new[] { fbx, today + ".fbx" }) { var arg = new object[] { f, null }; Assert.That((bool)M("StanceWidthBuild", "CurvesMatch").Invoke(null, arg), Is.True, $"{f}: {arg[1]}"); }
                log[Pick3Tree.ThrowNew] = new JObject { ["fbx"] = Sha(fbx), ["meta"] = Sha(fbx + ".meta"), ["json"] = Sha(json), ["control_off"] = off, ["length"] = Pick3Tree.ClipAt(fbx).length };
                File.Copy(fbx + ".meta", Path.Combine(Pick3Tree.Dir, Pick3Tree.ThrowNew + ".fbx.meta.txt"), true); File.Copy(json, Path.Combine(Pick3Tree.Dir, Pick3Tree.ThrowNew + ".json"), true);
            }
            var th = CombatMotion.State("throw"); Assert.That(th.ClipF, Is.EqualTo(Pick3Tree.ThrowOld)); th.ClipF = Pick3Tree.ThrowNew;   // (the turns are baked for the clips the states play)
            try { M("CombatAnimatorBuild", "RefreshFacts").Invoke(null, null); } finally { th.ClipF = Pick3Tree.ThrowOld; }
            AssetDatabase.SaveAssets();
            log["rate_states"] = Pick3Tree.MakeRate();
            var a = AssetDatabase.LoadAssetAtPath<CombatSet>(Pick3Tree.OldSet); var b = AssetDatabase.LoadAssetAtPath<CombatSet>(Pick3Tree.NewSet);
            Assert.That(a != null && b != null && a.Clips.Length + 1 == b.Clips.Length, Is.True, "both sets");
            log["facts_differ"] = new JArray(a.Clips.Where(x => !Pick3Tree.Same(x, b.Clips.Single(y => y.Name == x.Name))).Select(x => $"{x.Name} ({CombatMotion.Clip(x.Name)?.Set})"));
            log["set"] = Sha(Pick3Tree.NewSet);
            Pick3Tree.Out("pick3_setup.json", log.ToString());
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
