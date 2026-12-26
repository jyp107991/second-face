using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using SecondFace.Game.Fighting;
using SecondFace.Game.People;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SecondFace.Tests
{
    /// <summary>TEMP (2026-12-26, branch wip/pick-nan; never to land): which stage of the frame first puts a number that is none into a body, and what the
    /// fighter's and the arms' own state was then and the frame before (run 51896290858, story2a: a job of the arms' clearance was handed a pose of NaN in a fight). Every person, every frame, after each stage; test-results/nanwatch.txt.</summary>
    public static class NanWatch
    {
        private static readonly Dictionary<Animator, Transform[]> Bodies = new();
        private static readonly HashSet<Animator> Caught = new();
        private static readonly Dictionary<Animator, string> Before = new(), Last = new();
        private static int _asked = -999, _seen; private static string _stage = "-";
        private static string File0 => Path.Combine(Application.dataPath, "../test-results/nanwatch.txt");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin() { SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded; Ensure(); }
        private static void Loaded(Scene s, LoadSceneMode m) => Ensure();
        private static void Ensure()
        {
            if (Object.FindAnyObjectByType<NanA>() != null) return;
            var go = new GameObject("TEMP nan watch"); Object.DontDestroyOnLoad(go);
            go.AddComponent<NanA>(); go.AddComponent<NanB>(); go.AddComponent<NanC>(); go.AddComponent<NanD>(); go.AddComponent<NanE>(); go.AddComponent<NanF>();
        }

        private static bool Bad(float f) => float.IsNaN(f) || float.IsInfinity(f);
        private static bool Bad(Vector3 v) => Bad(v.x) || Bad(v.y) || Bad(v.z) || v.sqrMagnitude > 1e14f;
        private static bool Bad(Quaternion q) => Bad(q.x) || Bad(q.y) || Bad(q.z) || Bad(q.w);

        public static void Look(string stage)
        {
            var before = _stage; _stage = stage;
            if (_seen >= 4) return;
            if (Time.frameCount - _asked >= 20)
            {
                _asked = Time.frameCount;
                foreach (var a in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None))
                {
                    if (a == null || !a.isHuman || Bodies.ContainsKey(a)) continue;
                    var all = new List<Transform>();
                    for (var b = 0; b < (int)HumanBodyBones.LastBone; b++) { var t = a.GetBoneTransform((HumanBodyBones)b); if (t != null) all.Add(t); }
                    Bodies[a] = all.ToArray();
                }
            }
            foreach (var kv in Bodies)
            {
                var a = kv.Key; if (a == null || !a.gameObject.activeInHierarchy || Caught.Contains(a)) continue;
                List<string> bad = null;
                for (var t = a.transform; t != null; t = t.parent) if (Bad(t.localPosition) || Bad(t.localRotation)) (bad ??= new()).Add($"^{t.name} {t.localPosition} {t.localRotation}");
                foreach (var t in kv.Value) if (t != null && (Bad(t.localPosition) || Bad(t.localRotation))) { (bad ??= new()).Add(t.name); if (bad.Count > 14) break; }
                if (bad != null) { Caught.Add(a); _seen++; Tell(a, stage, before, bad); if (_seen >= 4) return; continue; }
                if (stage is "hands (7)" or "fighter (31)")
                {
                    var f = a.GetComponentInParent<Fighter>(); if (f == null) f = a.GetComponentInChildren<Fighter>();
                    if (f == null || !f.enabled) continue;
                    if (Last.TryGetValue(a, out var l)) Before[a] = l;
                    Last[a] = $"[f{Time.frameCount} {stage} t {Time.time:0.000} dt {Time.deltaTime:0.0000}] " + Dump(f, false);
                }
            }
        }

        private static void Tell(Animator a, string stage, string before, List<string> bad)
        {
            var s = new StringBuilder();
            s.Append($"== NAN f{Time.frameCount} t {Time.time:0.000} dt {Time.deltaTime:0.0000} scale {Time.timeScale}: first seen after {stage} (fine after {before}); ");
            var path = a.name; for (var t = a.transform.parent; t != null; t = t.parent) path = t.name + "/" + path;
            s.Append(path).Append('\n').Append("bad: ").Append(string.Join("; ", bad)).Append('\n');
            for (var l = 0; l < a.layerCount; l++)
            {
                var i = a.GetCurrentAnimatorStateInfo(l); s.Append(string.Format(CultureInfo.InvariantCulture, "layer {0} {1} w {2:0.000} t {3:0.000} len {4:0.000} trans {5}\n", l, a.GetLayerName(l), a.GetLayerWeight(l), i.normalizedTime, i.length, a.IsInTransition(l)));
            }
            foreach (var p in a.parameters) if (p.type == AnimatorControllerParameterType.Float) s.Append(p.name).Append('=').Append(a.GetFloat(p.name).ToString("R", CultureInfo.InvariantCulture)).Append(' ');
            s.Append('\n');
            foreach (var m in a.transform.root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (m == null || m.GetType().Namespace == null || !m.GetType().Namespace.StartsWith("SecondFace.Game")) continue;
                if (m.GetComponentInParent<Animator>() != a && m.GetComponentInChildren<Animator>() != a) continue;
                var d = Dump(m, true); if (d.Length > 0) s.Append("NONE IN ").Append(m.GetType().Name).Append(": ").Append(d).Append('\n');
                if (m is Fighter or ArmClearance) s.Append("ALL OF ").Append(m.GetType().Name).Append(": ").Append(Dump(m, false)).Append('\n');
            }
            if (Last.TryGetValue(a, out var last)) s.Append("LAST ").Append(last).Append('\n');
            if (Before.TryGetValue(a, out var b4)) s.Append("BEFORE THAT ").Append(b4).Append('\n');
            File.AppendAllText(File0, s.ToString()); Debug.Log("TEMP nan watch: a body of none after " + stage + ", see nanwatch.txt");
        }

        // every number of an object's own fields (its structs' and small arrays' too); with none only those that are no number
        private static readonly Dictionary<System.Type, FieldInfo[]> Fields = new();
        private static string Dump(object o, bool none) { var s = new StringBuilder(); Put(s, o, "", none, 0); return s.ToString(); }
        private static void Put(StringBuilder s, object o, string at, bool none, int deep)
        {
            var type = o.GetType();
            if (!Fields.TryGetValue(type, out var fs)) Fields[type] = fs = type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            foreach (var f in fs)
            {
                object v; try { v = f.GetValue(o); } catch { continue; }
                One(s, v, at + f.Name.Replace("k__BackingField", ""), none, deep);
            }
        }
        private static void One(StringBuilder s, object v, string name, bool none, int deep)
        {
            switch (v)
            {
                case null: return;
                case float x: if (!none || Bad(x)) s.Append(name).Append('=').Append(x.ToString("0.#####", CultureInfo.InvariantCulture)).Append(' '); return;
                case double y: if (!none || double.IsNaN(y) || double.IsInfinity(y)) s.Append(name).Append('=').Append(y.ToString("0.#####", CultureInfo.InvariantCulture)).Append(' '); return;
                case Vector2 w: if (!none || Bad(w.x) || Bad(w.y)) s.Append(name).Append('=').Append(w.ToString("0.####", CultureInfo.InvariantCulture)).Append(' '); return;
                case Vector3 p: if (!none || Bad(p)) s.Append(name).Append('=').Append(p.ToString("0.####", CultureInfo.InvariantCulture)).Append(' '); return;
                case Quaternion q: if (!none || Bad(q)) s.Append(name).Append('=').Append(q.ToString("0.####", CultureInfo.InvariantCulture)).Append(' '); return;
                case bool or int or string: if (!none) s.Append(name).Append('=').Append(v is string t && t.Length > 40 ? t.Substring(0, 40) : v).Append(' '); return;
            }
            var type = v.GetType();
            if (type.IsArray && v is IList list && list.Count <= 8 && deep < 2) { for (var i = 0; i < list.Count; i++) One(s, list[i], $"{name}[{i}]", none, deep + 1); return; }
            if (type.IsValueType && !type.IsEnum && !type.IsPrimitive && deep < 2 && (type.Namespace ?? "").StartsWith("SecondFace")) Put(s, v, name + ".", none, deep + 1);
        }
    }

    [DefaultExecutionOrder(-31000)] public sealed class NanA : MonoBehaviour { private void Update() => NanWatch.Look("the last frame's end"); private void LateUpdate() => NanWatch.Look("the animator"); }
    [DefaultExecutionOrder(-26)] public sealed class NanB : MonoBehaviour { private void LateUpdate() => NanWatch.Look("the clip's turn (-26)"); }
    [DefaultExecutionOrder(-10)] public sealed class NanC : MonoBehaviour { private void LateUpdate() => NanWatch.Look("the stance and the plant (-10)"); }
    [DefaultExecutionOrder(7)] public sealed class NanD : MonoBehaviour { private void Update() => NanWatch.Look("the updates (7)"); private void LateUpdate() => NanWatch.Look("hands (7)"); }
    [DefaultExecutionOrder(11)] public sealed class NanE : MonoBehaviour { private void LateUpdate() => NanWatch.Look("legs and arms (11)"); }
    [DefaultExecutionOrder(31)] public sealed class NanF : MonoBehaviour { private void Update() => NanWatch.Look("the later updates (31)"); private void LateUpdate() => NanWatch.Look("fighter (31)"); }
}
