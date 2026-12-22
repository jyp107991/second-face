// TEMP crouch5 (m3feet, 2026-12-22; branch wip/pick-crouch5 only, never for main), on the foot pick's machinery. It writes no verdict.
// Crouch5a_1.._8  the whole cast (the verdict's own chunks of ten) through the fight, trees a (main as it stands, 00fab88b) and g0 (a with the loaded foot
//                 first and its three mends)
// Crouch5b_1.._8  the same, trees a, g (g0 with the free arms' joints solved together in the crouch family) and k (g with the knees on the legs' own
//                 bend). Each: the gate's measures, every crossfade's choice of foot, every step, both feet off the ground, the knees, the arms
// Crouch5b_look    six women, trees a, g, k: pictures from the game's own camera beside the arms' record
// Crouch5b_dump    six women who were not in the crouch pick's dump and four men, tree g, every frame of the clearance in the crouch and the way up
#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using NUnit.Framework;
using SecondFace.Game.Fighting;
using SecondFace.Game.People;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace SecondFace.Tests
{
    public partial class HumanMotionGateTests
    {
        private static readonly string[] Crouch5Look = { "Business_Female_03", "Business_Female_04", "Female_Adult_02", "Female_Adult_05", "Female_Adult_11", "Female_Adult_15" };
        private static readonly string[] Crouch5Dump = { "Medical_Female_01", "Medical_Female_03", "Business_Female_02", "Female_Adult_12", "Female_Adult_04", "Female_Adult_07", "cap_PM02m", "Medical_Male_02", "rel_MA15s", "Construction_Male_07" };
        [UnityTest, Timeout(Pick3Min)] public IEnumerator Crouch5a_1() => Pick3Run(1, "a", "g0");
        [UnityTest, Timeout(Pick3Min)] public IEnumerator Crouch5a_2() => Pick3Run(2, "a", "g0");
        [UnityTest, Timeout(Pick3Min)] public IEnumerator Crouch5a_3() => Pick3Run(3, "a", "g0");
        [UnityTest, Timeout(Pick3Min)] public IEnumerator Crouch5a_4() => Pick3Run(4, "a", "g0");
        [UnityTest, Timeout(Pick3Min)] public IEnumerator Crouch5a_5() => Pick3Run(5, "a", "g0");
        [UnityTest, Timeout(Pick3Min)] public IEnumerator Crouch5a_6() => Pick3Run(6, "a", "g0");
        [UnityTest, Timeout(Pick3Min)] public IEnumerator Crouch5a_7() => Pick3Run(7, "a", "g0");
        [UnityTest, Timeout(Pick3Min)] public IEnumerator Crouch5a_8() => Pick3Run(8, "a", "g0");
        [UnityTest, Timeout(Pick3Min)] public IEnumerator Crouch5b_1() => Pick3Run(1, "a", "g", "k");
        [UnityTest, Timeout(Pick3Min)] public IEnumerator Crouch5b_2() => Pick3Run(2, "a", "g", "k");
        [UnityTest, Timeout(Pick3Min)] public IEnumerator Crouch5b_3() => Pick3Run(3, "a", "g", "k");
        [UnityTest, Timeout(Pick3Min)] public IEnumerator Crouch5b_4() => Pick3Run(4, "a", "g", "k");
        [UnityTest, Timeout(Pick3Min)] public IEnumerator Crouch5b_5() => Pick3Run(5, "a", "g", "k");
        [UnityTest, Timeout(Pick3Min)] public IEnumerator Crouch5b_6() => Pick3Run(6, "a", "g", "k");
        [UnityTest, Timeout(Pick3Min)] public IEnumerator Crouch5b_7() => Pick3Run(7, "a", "g", "k");
        [UnityTest, Timeout(Pick3Min)] public IEnumerator Crouch5b_8() => Pick3Run(8, "a", "g", "k");
        [UnityTest, Timeout(Pick3Min)] public IEnumerator Crouch5b_look() => Crouch5Run("look", Crouch5Look, null, true, "a", "g", "k");
        [UnityTest, Timeout(Pick3Min)] public IEnumerator Crouch5b_dump() => Crouch5Run("c10", Crouch5Dump, "crouch", false, "g");

        /// <summary>Named people through the fight, once a tree, as <see cref="Pick3Run(int, bool, string[])"/>, with the clearance recorded.</summary>
        private IEnumerator Crouch5Run(string part, string[] ids, string dump, bool look, params string[] trees)
        {
            LogAssert.ignoreFailingMessages = true;
            Pick3Tree.Out($"pick3_people_{part}.json", JsonConvert.SerializeObject(new { chunk = part, cast = ids.Length, people = ids.Select(i => new { id = i, female = Female(i) }) }, Formatting.Indented));
            var done = 0;
            foreach (var t in trees)
            {
                var name = $"motion_gate_pick3_{t}_{part}";
                for (var i = 0; i < 60 && Time.frameCount % 60 != 0; i++) yield return null;
                UnityEngine.Random.InitState(20261222);
                Pick3 = new Pick3Tree(t, LinesOf(t), name) { Dump = dump, Look = look };
                Debug.Log($"TEMP pick3: {part} tree {t} lines [{string.Join(",", LinesOf(t))}] begins at frame {Time.frameCount}: {string.Join(", ", ids)}");
                var inner = Fixed(Gate(ids, name, captures: false, assert: false));
                try { while (inner.MoveNext()) yield return inner.Current; }
                finally { Pick3.End(); Pick3 = null; }
                foreach (var f in new[] { name + ".json", name + "_c1v.json" }) Pick3Tree.Keep(f);
                var bin = Path.Combine(Pick3Tree.Dir, name + "_dump.bin.gz");
                if (File.Exists(Path.Combine(Pick3Tree.Dir, name + ".json")) && (look ? Directory.Exists(Path.Combine(Pick3Tree.Dir, "look", t)) : File.Exists(bin) && new FileInfo(bin).Length > 1000000)) done++;
                Debug.Log($"TEMP pick3: {part} tree {t} done at frame {Time.frameCount}; the record {(File.Exists(bin) ? new FileInfo(bin).Length : 0)} bytes");
            }
            Assert.That(done, Is.EqualTo(trees.Length), "TEMP crouch5: the trees done, each with its record");
        }
    }

    public sealed partial class Pick3Tree
    {
        /// <summary>What the clearance is recorded in: null nothing, "crouch" (down, held and up with the long gun, the pistol and the two-handed club).</summary>
        public string Dump;
        private bool _on;
        private readonly StringBuilder _carries = new("person,frame,next,loadedNow,loadedNext,dL,dR,reachL,reachR,hold,today,rule,on\n"), _steps = new("person,state,measured,current,frame,foot,carried,loaded\n");
        public void People(IEnumerable<GameObject> people)
        {
            if (Look) foreach (var g in people) _look.Add(g);
            if (Dump == null) return;
            RiseDump.On = true; RiseDump.Round = 0;
            RiseDump.Begin(Path.Combine(Dir, _file + "_dump.bin.gz"), people);
        }
        public void State(string state)
        {
            if (Dump == null) return;
            var arms = state.Split(':').Last();
            _on = (state.StartsWith("combat:crouch:") || state.StartsWith("combat:cover_up:")) && (arms is "rifle" or "pistol" or "club2");
            RiseDump.Open(state, _on ? int.MaxValue : -1);
        }
        public void Idle() { if (Dump != null && _on) RiseDump.Open(null, Time.frameCount + 1); }
        public void Step(string person, string state, bool measured, string current, string foot, bool carried, bool loaded) =>
            _steps.Append(person).Append(',').Append(state).Append(measured ? ",1," : ",0,").Append(current).Append(',').Append(Time.frameCount).Append(',').Append(foot).Append(carried ? ",1," : ",0,").Append(loaded ? "1\n" : "0\n");
        // each frame of the whole fight: the knees and what each foot is doing where the fight's feet ran; and every frame with both soles off the ground
        private readonly StringBuilder _legs = new("person,state,measured,current,f,kneeL,kneeR,pins\n"), _air = new("person,state,measured,current,f,soleL,soleR,pins\n");
        public void Every(string person, string state, bool measured, Fighter f, Animator a, string pins)
        {
            if (!f.FeetRan(out var sole)) return;
            var c = CultureInfo.InvariantCulture;
            float Knee(HumanBodyBones u, HumanBodyBones l, HumanBodyBones n) { var h = a.GetBoneTransform(u); var k = a.GetBoneTransform(l); var x = a.GetBoneTransform(n); return h == null || k == null || x == null ? 0f : Vector3.Angle(k.position - h.position, x.position - k.position); }
            if (measured) _legs.Append(person).Append(',').Append(state).Append(",1,").Append(f.Current).Append(',').Append(Time.frameCount).Append(',').Append(Knee(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot).ToString("0.0", c)).Append(',')
                .Append(Knee(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot).ToString("0.0", c)).Append(',').Append(pins).Append('\n');
            if (sole.x > 0.005f && sole.y > 0.005f) _air.Append(person).Append(',').Append(state).Append(measured ? ",1," : ",0,").Append(f.Current).Append(',').Append(Time.frameCount).Append(',').Append((sole.x * 100f).ToString("0.00", c)).Append(',').Append((sole.y * 100f).ToString("0.00", c)).Append(',').Append(pins).Append('\n');
            if (Look) Picture(person, state, measured, a);
        }

        /// <summary>The arms as drawn (turns in the person's own frame) and the elbows' bend, for each frame's row.</summary>
        private static string Arms(Animator a, Transform r)
        {
            var c = CultureInfo.InvariantCulture; var s = new StringBuilder(); var inv = Quaternion.Inverse(r.rotation);
            foreach (var b in new[] { HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm })
            { var t = a.GetBoneTransform(b); var q = t != null ? inv * t.rotation : Quaternion.identity; foreach (var v in new[] { q.x, q.y, q.z, q.w }) s.Append(',').Append(v.ToString("0.0000", c)); }
            float Bend(HumanBodyBones u, HumanBodyBones l, HumanBodyBones h) { var x = a.GetBoneTransform(u); var y = a.GetBoneTransform(l); var z = a.GetBoneTransform(h); return x == null || y == null || z == null ? 0f : Vector3.Angle(y.position - x.position, z.position - y.position); }
            return s.Append(',').Append(Bend(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand).ToString("0.0", c)).Append(',').Append(Bend(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand).ToString("0.0", c)).ToString();
        }

        // the pictures (Crouch5b_look): the game's own camera at its nearest (OrbitRig.MinDistance, 50 degrees down), cut to 1.8 m round the person by a
        // narrower view from the same place, from the front right and the front left side by side; drawn after the last pass of the frame, the skins'
        // matrices reckoned again for each drawing. Nothing it does is read by the fight.
        public bool Look; private readonly List<GameObject> _look = new(); private readonly Dictionary<string, int> _lookFrom = new(); private Camera _cam; private RenderTexture _rt; private Texture2D _tex;
        private void Picture(string person, string state, bool measured, Animator a)
        {
            var down = state.StartsWith("combat:crouch:");
            if (!measured || !(down || state.StartsWith("combat:cover_up:"))) return;
            var arms = state.Split(':').Last(); var one = person == "Business_Female_03"; var key = person + state;
            if (!_lookFrom.TryGetValue(key, out var from)) _lookFrom[key] = from = Time.frameCount;
            var i = Time.frameCount - from;
            var want = arms == "pistol" ? (Name != "k" || one) && i % (down ? 3 : 2) == 0 : one && (arms is "rifle" or "club2") && i % 6 == 0;
            if (!want) return;
            const int px = 480; var far = SecondFace.Game.Play.OrbitRig.MinDistance;
            if (_cam == null)
            {
                _cam = new GameObject("look camera").AddComponent<Camera>(); _cam.enabled = false; _cam.clearFlags = CameraClearFlags.SolidColor; _cam.backgroundColor = new Color(0.7f, 0.75f, 0.8f); _cam.nearClipPlane = 0.3f; _cam.farClipPlane = 60f;
                _rt = new RenderTexture(px, px, 24, RenderTextureFormat.ARGB32); _tex = new Texture2D(2 * px, px, TextureFormat.RGB24, false);
                foreach (var g in _look) foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) s.forceMatrixRecalculationPerRender = true;
            }
            var hips = a.GetBoneTransform(HumanBodyBones.Hips).position; var focus = new Vector3(hips.x, a.transform.position.y + 0.75f, hips.z);
            var active = RenderTexture.active;
            for (var v = 0; v < 2; v++)
            {
                var rot = Quaternion.Euler(50f, v == 0 ? 210f : 150f, 0f);
                _cam.transform.SetPositionAndRotation(focus - rot * Vector3.forward * far, rot);
                _cam.fieldOfView = 2f * Mathf.Atan(0.9f / far) * Mathf.Rad2Deg;
                var req = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = _rt };
                if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(_cam, req)) UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(_cam, req);
                else { _cam.targetTexture = _rt; _cam.Render(); _cam.targetTexture = null; }
                RenderTexture.active = _rt; _tex.ReadPixels(new Rect(0, 0, px, px), v * px, 0);
            }
            RenderTexture.active = active; _tex.Apply();
            var dir = Path.Combine(Dir, "look", Name); Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, $"{person}_{state.Substring(7).Replace(':', '_')}_{i:000}_f{Time.frameCount}.jpg"), _tex.EncodeToJPG(80));
        }

        private void EndDump()
        {
            if (_cam != null) { Object.Destroy(_cam.gameObject); _rt.Release(); Object.Destroy(_rt); Object.Destroy(_tex); _cam = null; }
            RiseDump.End(); RiseDump.On = false;
            foreach (var (n, t) in new[] { ("_carries", _carries), ("_steps", _steps), ("_legs", _legs), ("_air", _air) })
                using (var o = File.Create(Path.Combine(Dir, _file + n + ".csv.gz"))) using (var z = new GZipStream(o, CompressionMode.Compress)) { var by = Encoding.UTF8.GetBytes(t.ToString()); z.Write(by, 0, by.Length); }
        }
    }
}
#endif
