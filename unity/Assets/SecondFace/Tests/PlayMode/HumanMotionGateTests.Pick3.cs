// TEMP (m3feet, 2026-12-22; pick branches only, never for main): trees of the fight played one after another in one launch, over main's own
// controller, clips and set (00fab88b). It writes no verdict. What a tree switches is set in its own file.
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
        private static readonly string[] GetupBase = { "throw_n", "floor" };   // TEMP getup (m3feet 2026-12-22, branch wip/pick-getup only): batch 3's feet (36 is out)
        private static string[] LinesOf(string tree) => tree switch
        {
            "p0" => GetupBase, "p1" => GetupBase.Append("lie1").ToArray(), "p2" => GetupBase.Append("lie1").Append("ground").ToArray(), // TEMP lie (m3feet 2026-12-23, branch wip/pick-lie only)
            "u0" or "tu0" => GetupBase, "u1" or "tu1" or "n1" or "m1" or "tn1" or "tm1" => GetupBase.Append("rises").ToArray(), "u2" or "tu2" => GetupBase.Append("rises").Append("heel").ToArray(), "u3" or "tu3" => GetupBase.Append("sole").ToArray(),   // TEMP getup (m3feet 2026-12-22, branch wip/pick-getup only)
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
            if (trees.Any(x => LinesOf(x).Any(l => l.StartsWith("throw_")))) yield return Pick3Tree.MeasureThrow();   // TEMP getup (m3feet 2026-12-22, branch wip/pick-getup only)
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
                foreach (var f in new[] { name + ".json", name + "_c1v.json", name + "_trace.csv", name + "_m_trace.csv", name + "_thrown_first.json" }) Pick3Tree.Keep(f);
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
        public const string Motion = "Assets/SecondFace/Combat/Motion/", NewSet = "Assets/SecondFace/Combat/CombatSet.asset";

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
            // (every tree runs through an override controller)
            var oc = new AnimatorOverrideController(ThrowOn(real.Locomotion)) { name = "Locomotion_pick3_" + Name };
            var said = new List<string>();
            if (ThrowClip != ThrowOld) oc[ClipAt(Motion + ThrowOld + ".fbx")] = ClipAt(Motion + ThrowClip + ".fbx");   // TEMP getup (m3feet 2026-12-22, branch wip/pick-getup only)
            if (On.Contains("lie1")) oc[ClipAt(Motion + HoldF + ".fbx")] = ClipAt(Motion + RestF + ".fbx"); // TEMP lie (m3feet 2026-12-23, branch wip/pick-lie only)
            if (On.Contains("rises")) foreach (var (was, now) in RiseClips) oc[ClipAt(Motion + was + ".fbx")] = ClipAt(Motion + now + ".fbx");   // TEMP getup (m3feet 2026-12-22, branch wip/pick-getup only)
            _loco = oc;
            var b = AssetDatabase.LoadAssetAtPath<CombatSet>(SetToday); if (b == null) b = AssetDatabase.LoadAssetAtPath<CombatSet>(NewSet); Assert.That(b, Is.Not.Null, NewSet);   // TEMP getup (m3feet 2026-12-22, branch wip/pick-getup only): main's set as it was before the setup's bakes
            _set = Object.Instantiate(b); _set.name = "CombatSet_pick3_" + Name;
            var facts = ThrowFacts(_set.Clips.ToArray(), said);
            _set.Clips = facts; _set.Controller = oc;
            said.Add(ThrowSaid());   // TEMP getup (m3feet 2026-12-22, branch wip/pick-getup only)
            _assets = Object.Instantiate(real); _assets.name = "WorldAssets_pick3_" + Name;
            _assets.Locomotion = oc; _assets.Combat = _set;
            Debug.Log($"TEMP pick3: tree {Name}: {string.Join("; ", said)}");
            _trace.Append("person,state,f,current,t,fade,kneeL,kneeR,hips,ankLx,ankLy,ankLz,toeLx,toeLy,toeLz,ankRx,ankRy,ankRz,toeRx,toeRy,toeRz,clip_s,rate\n");
            return _assets;
        }

        public void End()
        {
            ThrowOff(); HeelOut(); FloorOut(); LieOut();   // TEMP getup (m3feet 2026-12-22, branch wip/pick-getup only)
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

        // ------------------------------------------------------------------------------ the applied root paths

        private static Dictionary<string, AppliedSteps.Step> Table() =>
            (Dictionary<string, AppliedSteps.Step>)typeof(AppliedSteps).GetField("Table", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);

        private sealed class Mover : MonoBehaviour
        {
            public Animator A; public AnimationClipPlayable Cp; public bool On; public readonly List<(float T, Vector3 Root)> Frames = new();
            private void OnAnimatorMove() { if (A == null) return; var d = A.deltaPosition; d.y = 0f; transform.position += d; }
            private void LateUpdate() { if (On) Frames.Add(((float)Cp.GetTime(), transform.position)); }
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
            if (Tree == null || Probe == null || Probe.State == null) return;
            if (_f == null) { _f = A.GetComponent<Fighter>(); if (_f == null) _f = A.GetComponentInParent<Fighter>(); }
            Tree.Heel(Probe.Person, Probe.State, Probe.Kind != null, _f);   // TEMP heel (m4after 2026-12-22, the pick only)
            if (Probe.Kind != null && Tree.Lies) { if (_layer == -2) _layer = A.GetLayerIndex(CombatMotion.FullLayer); var li = A.IsInTransition(_layer) ? A.GetNextAnimatorStateInfo(_layer) : A.GetCurrentAnimatorStateInfo(_layer); Tree.LieFrame(Probe.Person, Probe.State, _f, A, _layer); Tree.LiePicture(Probe.Person, Probe.State, _f != null ? _f.Current : "", li.normalizedTime, A); } // TEMP lie (m3feet 2026-12-23, branch wip/pick-lie only)
            Tree.Floor(Probe.Person, Probe.State, Probe.Kind != null, _f);   // TEMP getup (m3feet 2026-12-22, branch wip/pick-getup only): every frame of the fight
            if (Probe.Kind == null || !(Probe.State.StartsWith("combat:crouch:") || Probe.State.StartsWith("combat:cover_up:") || Probe.State.StartsWith("combat:throw:") || Probe.State.EndsWith("_thrown"))) return;
            if (_f == null) { _f = A.GetComponent<Fighter>(); if (_f == null) _f = A.GetComponentInParent<Fighter>(); }
            if (_layer == -2) _layer = A.GetLayerIndex(CombatMotion.FullLayer);
            var i = A.IsInTransition(_layer) ? A.GetNextAnimatorStateInfo(_layer) : A.GetCurrentAnimatorStateInfo(_layer);
            var ci = A.IsInTransition(_layer) ? A.GetNextAnimatorClipInfo(_layer) : A.GetCurrentAnimatorClipInfo(_layer);   // TEMP getup (m3feet 2026-12-22, branch wip/pick-getup only)
            Tree.Frame(Probe.Person, Probe.State, _f != null ? _f.Current : "", i.normalizedTime, A.IsInTransition(_layer), A, ci.Length > 0 && ci[0].clip != null ? ci[0].clip.length : 0f, i.speed * i.speedMultiplier);
            Tree.Gun(Probe.Person, Probe.State, _f, A);   // TEMP getup (m3feet 2026-12-22, branch wip/pick-getup only)
            if (Tree.Look) Tree.Picture(Probe.Person, Probe.State, _f != null ? _f.Current : "", i.normalizedTime, A.IsInTransition(_layer), A);
        }
    }

}
#endif
