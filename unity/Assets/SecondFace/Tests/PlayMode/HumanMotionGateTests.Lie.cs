// TEMP lie (m3feet, 2026-12-23; branch wip/pick-lie only, never for main). It writes no verdict.
// PREREG_PRONE_MOTION (prone_motion/PREREG_PRONE_MOTION.txt). Every tree is the get-up pick's u0; p0 lies down by the fade alone and holds the women down by main's clip, as today, p1 by the captured way down and the women's new hold, p2 as p1 with the ground rule for a lying body.
// Ten people and three more who are read for the rise by the front alone (the registration, amendment 7), five weapons: crouch (the control), down from it, up to it, down from standing, up to standing.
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
using SecondFace.Core.Combat;
using SecondFace.Game.Fighting;
using UnityEngine;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    public partial class HumanMotionGateTests
    {
        /// <summary>Each sex by the trunk's depth on its own skin: the least, the quarter points, the most (the registration's rule).</summary>
        private static readonly string[] LieCast = { "Female_Adult_17", "rel_FA10k", "Business_Female_01", "Medical_Female_02", "Business_Female_03", "Male_Adult_16", "rel_MA19k", "cap_Police_Male_05n", "Medical_Male_01", "cap_Fire_Male_07n", "Male_Adult_01", "Male_Adult_04", "Male_Adult_10" };
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(GetupSetup))] public IEnumerator Lie_1() => LieRun("p0", "p2");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(GetupSetup))] public IEnumerator Lie_2() => LieRun("p1");

        private IEnumerator LieRun(params string[] trees)
        {
            LogAssert.ignoreFailingMessages = true;
            Pick3Tree.Out("pick3_people_lie.json", JsonConvert.SerializeObject(new { chunk = "lie", cast = LieCast.Length, people = LieCast.Select(i => new { id = i, female = Female(i) }) }, Formatting.Indented));
            yield return Pick3Tree.MeasureThrow();
            yield return Pick3Tree.MeasureLie();
            var done = 0;
            foreach (var t in trees)
            {
                var name = $"motion_gate_pick3_{t}_lie";
                for (var i = 0; i < 60 && Time.frameCount % 60 != 0; i++) yield return null;
                UnityEngine.Random.InitState(20261222);
                Pick3 = new Pick3Tree(t, LinesOf(t), name);
                Debug.Log($"TEMP pick3: lie tree {t} lines [{string.Join(",", LinesOf(t))}] begins at frame {Time.frameCount}: {string.Join(", ", LieCast)}");
                var inner = Fixed(Gate(LieCast, name, captures: false, assert: false));
                try { while (inner.MoveNext()) yield return inner.Current; }
                finally { Pick3.End(); Pick3 = null; }
                foreach (var f in new[] { name + ".json", name + "_c1v.json" }) Pick3Tree.Keep(f);
                if (File.Exists(Path.Combine(Pick3Tree.Dir, name + ".json"))) done++;
                Debug.Log($"TEMP pick3: lie tree {t} done at frame {Time.frameCount}");
            }
            Assert.That(done, Is.EqualTo(trees.Length), "TEMP lie: the trees done");
        }

        /// <summary>One change of stance, read from the frame of the order until each fighter has been <paramref name="after"/> seconds in the state it ends in.</summary>
        private static IEnumerator LieTill(List<Subject> people, List<AnimatedUnitView> views, string state, Func<string, bool> there, float after)
        {
            var since = new float[people.Count];
            for (var i = 0; i < 1500; i++)   // (25 s: the longest way is under 12)
            {
                yield return null;
                var open = false;
                for (var k = 0; k < people.Count && k < views.Count; k++)
                {
                    if (people[k].Probe.State != state || people[k].Probe.Kind == null) continue;
                    var cur = views[k]?.Fighter?.Current;
                    if (cur == null) { people[k].Probe.Kind = null; continue; }
                    Grips(people[k], views[k], state);
                    since[k] = there(cur) ? since[k] + Time.deltaTime : 0f;
                    if (since[k] >= after) people[k].Probe.Kind = null; else open = true;
                }
                if (!open) yield break;
            }
            Debug.LogError($"TEMP lie: {state}: not there after 25 s: {string.Join(", ", people.Where(p => p.Probe.Kind != null).Select(p => p.Id))}");
        }
        private static bool Lying(string current) => current == "prone";
        private static bool Crouching(string current) => current.StartsWith("cover_hold");
        private static bool Upright(string current) => !current.StartsWith("cover_") && !current.StartsWith("rise_") && !current.StartsWith("prone");
    }

    public sealed partial class Pick3Tree
    {
        public const string DownM = "prone_down_accad", DownF = "prone_down_f_accad", HoldF = "prone_hold_f_accad", RestF = "prone_rest_f_accad";
        /// <summary>The trees that play lying down and getting up alone, and those that play one part of the fight alone.</summary>
        public bool Lies => Name.StartsWith("p");
        public bool Alone => Throws || Lies;

        // ---------------------------------------------------------------------- the applied paths of the new states
        private const string Up = "getup_to_crouch_accad", Kneel = "crouch_down_accad", KneelF = "crouch_down_f_accad";
        private static readonly Dictionary<string, AppliedSteps.Step> _lieRows = new();
        /// <summary>The rows the new states play by: the way down's measured, the other two today's own.</summary>
        private static void LieRows(bool on)
        {
            var t = Table();
            foreach (var (was, now) in new[] { (Kneel + "|cover_down", Kneel + "|prone_kneel"), (KneelF + "|cover_down", KneelF + "|prone_kneel") })
                if (on) t[now] = t[was]; else t.Remove(now);
            foreach (var n in new[] { DownM, DownF })
                if (!on) t.Remove(n + "|prone_down");
                else if (CombatMotion.Clip(n).XZ == RootXZ.Apply) { Assert.That(_lieRows.TryGetValue(n, out var row), Is.True, n + ": its root path, measured"); t[n + "|prone_down"] = row; }
        }

        /// <summary>The two ways down as RootMotionTableTests measures a path (the clip on its own actor, 1/60 s, no foot IK, its root applied, its turn where its row says so); the men's way up
        /// to a crouch, which turns, is measured beside them and must give its compiled row.</summary>
        public static IEnumerator MeasureLie()
        {
            if (_lieRows.Count > 0) yield break;
            var keep = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 60f;
            yield return null; yield return null;
            foreach (var (name, state) in new[] { (Up, "rise_crouch"), (DownM, "prone_down"), (DownF, "prone_down") })
            {
                var st = CombatMotion.State(state); var turn = CombatMotion.Clip(name).Turn;
                var path = Motion + name + ".fbx"; var clip = ClipAt(path); Assert.That(clip, Is.Not.Null, path);
                var go = (GameObject)UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path), Vector3.zero, Quaternion.identity);
                var a = go.GetComponent<Animator>(); if (a == null) a = go.AddComponent<Animator>();
                a.avatar = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().First(); a.runtimeAnimatorController = null; a.applyRootMotion = true; a.cullingMode = AnimatorCullingMode.AlwaysAnimate; a.enabled = true; a.Rebind();
                var mv = go.AddComponent<LieMover>(); mv.A = a; mv.Turn = turn;
                var g = UnityEngine.Playables.PlayableGraph.Create("lie path"); g.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.GameTime);
                var o = UnityEngine.Animations.AnimationPlayableOutput.Create(g, "o", a);
                var cp = UnityEngine.Animations.AnimationClipPlayable.Create(g, clip); cp.SetApplyFootIK(false); UnityEngine.Playables.PlayableExtensions.SetSpeed(cp, 1f); UnityEngine.Playables.PlayableExtensions.SetTime(cp, 0f); UnityEngine.Playables.PlayableExtensions.SetDuration(cp, clip.length);
                UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(o, cp); mv.Cp = cp; g.Play();
                yield return null;
                mv.On = true;
                for (int i = 0, n = Mathf.CeilToInt(clip.length * 60f) + 1; i < n; i++) yield return null;
                mv.On = false;
                float t0 = st.From * clip.length, t1 = st.Cut * clip.length;
                var f = mv.Frames.Where(x => x.T >= t0 - 1e-4f && x.T <= t1 + 1e-4f).ToList();
                var end = 1; while (end < f.Count && f[end].T > f[end - 1].T + 1e-5f) end++;
                if (end < f.Count) f.RemoveRange(end, f.Count - end);
                var inv = Quaternion.Inverse(f[0].Rot); var yaw = 0f; List<float> xs = new(), zs = new(), ys = new();
                for (var i = 0; i < f.Count; i++) { if (i > 0) yaw += f[i].Yaw; var d = inv * (f[i].Root - f[0].Root); xs.Add((float)Math.Round(d.x, 5)); zs.Add((float)Math.Round(d.z, 5)); ys.Add((float)Math.Round(yaw, 3)); }
                var row = new AppliedSteps.Step(name, state, Math.Round(a.humanScale, 4), Math.Round(st.From, 3), Math.Round(st.Cut, 3), Math.Round(f[0].T / clip.length, 6), Math.Round(1.0 / 60.0 / clip.length, 8), xs.ToArray(), zs.ToArray(), turn ? ys.ToArray() : null);
                // (the two ways the root may end, for the rule: the feet's middle and the lying line from the transform at the clip's end, applied and kept)
                Vector3 J(HumanBodyBones b) => a.GetBoneTransform(b).position; var feet = (J(HumanBodyBones.LeftFoot) + J(HumanBodyBones.RightFoot)) / 2f; var line = J(HumanBodyBones.Head) - feet;
                float[] From(Vector3 at, Quaternion rot) { var q = Quaternion.Inverse(rot) * (feet - at); var l = Quaternion.Inverse(rot) * line; return new[] { 100f * q.x, 100f * q.z, Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg }; }
                var said = new { key = name + "|" + state, humanScale = row.HumanScale, turn, from = row.From, cut = row.Cut, t0 = row.T0, dt = row.Dt, n = row.Frames, x = xs, z = zs, yaw = ys, feet_line_applied = From(go.transform.position, go.transform.rotation), feet_line_kept = From(f[0].Root, f[0].Rot) };
                g.Destroy(); UnityEngine.Object.DestroyImmediate(go);
                Debug.Log(FormattableString.Invariant($"TEMP pick3: path of {path}: {row.Frames} frames, humanScale {row.HumanScale}, end x {row.X:0.00000} z {row.Z:0.00000} yaw {row.Yaw:0.000}"));
                if (name == Up)
                {
                    AppliedSteps.TryGet(Up, "rise_crouch", out var compiled); double worst = 0.0, worstYaw = 0.0;
                    for (var i = 0; i < Math.Min(row.Frames, compiled.Frames); i++) { var (x, z, y) = row.Sample(i); var (cx, cz, cy) = compiled.Sample(i); worst = Math.Max(worst, Math.Max(Math.Abs(x - cx), Math.Abs(z - cz))); worstYaw = Math.Max(worstYaw, Math.Abs(y - cy)); }
                    Out("lie_path_control.json", JsonConvert.SerializeObject(new { frames = row.Frames, compiled = compiled.Frames, worst_m = worst, worst_yaw = worstYaw }));
                }
                else { _lieRows[name] = row; Out($"lie_path_{name}.json", JsonConvert.SerializeObject(said)); }
                yield return null;
            }
            Time.captureDeltaTime = keep;
        }
        private sealed class LieMover : MonoBehaviour
        {
            public Animator A; public bool Turn, On; public UnityEngine.Animations.AnimationClipPlayable Cp; private float _yaw;
            public readonly List<(float T, Vector3 Root, Quaternion Rot, float Yaw)> Frames = new();
            private void OnAnimatorMove()
            {
                if (A == null) return;
                var d = A.deltaPosition; d.y = 0f; var yaw = A.deltaRotation.eulerAngles.y; if (yaw > 180f) yaw -= 360f;
                transform.position += d; _yaw = yaw; if (Turn) transform.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * transform.rotation;
            }
            private void LateUpdate() { if (On) Frames.Add(((float)UnityEngine.Playables.PlayableExtensions.GetTime(Cp), transform.position, transform.rotation, _yaw)); _yaw = 0f; }
        }

        // ---------------------------------------------------------------------- the frames of lying down and getting up: where the joints are, and every sixth frame how low each part's skin and the weapon lie
        private readonly StringBuilder _lie = new("person,hs,state,f,dt,current,t,fade,yaw,rootx,rootz,hipx,hipy,hipz,headx,heady,headz,hlx,hly,hlz,hrx,hry,hrz,flx,fly,flz,frx,fry,frz,trunk,head,arm,hand,thigh,shank,foot,weapon,turnl,turnr,liftl,liftr\n");
        private static readonly string[] Parts = { "trunk", "head", "arm", "hand", "thigh", "shank", "foot" };
        private sealed class Skin { public SkinnedMeshRenderer R; public byte[] Part; public Mesh M; public readonly List<Vector3> V = new(); }
        private readonly Dictionary<string, List<Skin>> _skins = new();

        private static int PartOf(Transform b, Dictionary<Transform, int> known)
        {
            for (var t = b; t != null; t = t.parent) if (known.TryGetValue(t, out var p)) return p;
            return 0;
        }
        /// <summary>Each vertex's part, by the bone that moves it most (its first weight); the people's meshes are not readable at run time, so the editor's own snapshot is read.</summary>
        private static byte[] PartsOf(Mesh mesh, byte[] of)
        {
            using var d = UnityEditor.MeshUtility.AcquireReadOnlyMeshData(mesh); var m = d[0]; const UnityEngine.Rendering.VertexAttribute At = UnityEngine.Rendering.VertexAttribute.BlendIndices;
            Assert.That(m.HasVertexAttribute(At), Is.True, mesh.name + ": its bone indices"); var st = m.GetVertexAttributeStream(At); int off = m.GetVertexAttributeOffset(At), step = m.GetVertexBufferStride(st); var raw = m.GetVertexData<byte>(st);
            var size = m.GetVertexAttributeFormat(At) switch { UnityEngine.Rendering.VertexAttributeFormat.UInt8 or UnityEngine.Rendering.VertexAttributeFormat.SInt8 => 1, UnityEngine.Rendering.VertexAttributeFormat.UInt16 or UnityEngine.Rendering.VertexAttributeFormat.SInt16 => 2, _ => 4 };
            var o = new byte[mesh.vertexCount];
            for (var v = 0; v < o.Length; v++) { var b = 0; for (var k = size - 1; k >= 0; k--) b = b << 8 | raw[v * step + off + k]; o[v] = b < of.Length ? of[b] : (byte)0; }
            return o;
        }
        private static readonly Dictionary<Mesh, Vector3[]> _points = new();
        private static Vector3[] PointsOf(Mesh mesh)
        {
            if (_points.TryGetValue(mesh, out var p)) return p;
            using var d = UnityEditor.MeshUtility.AcquireReadOnlyMeshData(mesh); using var a = new Unity.Collections.NativeArray<Vector3>(d[0].vertexCount, Unity.Collections.Allocator.Temp); d[0].GetVertices(a);
            return _points[mesh] = a.ToArray();
        }
        private static List<Skin> SkinsOf(Animator a)
        {
            var known = new Dictionary<Transform, int>();
            foreach (HumanBodyBones h in Enum.GetValues(typeof(HumanBodyBones)))
            {
                if (h == HumanBodyBones.LastBone) continue;
                var t = a.GetBoneTransform(h); if (t == null) continue;
                var n = h.ToString();
                known[t] = n.Contains("Head") || n.Contains("Neck") || n.Contains("Eye") || n.Contains("Jaw") ? 1 : n.Contains("UpperArm") || n.Contains("LowerArm") ? 2
                    : n.Contains("Hand") || n.Contains("Thumb") || n.Contains("Index") || n.Contains("Middle") || n.Contains("Ring") || n.Contains("Little") ? 3
                    : n.Contains("UpperLeg") ? 4 : n.Contains("LowerLeg") ? 5 : n.Contains("Foot") || n.Contains("Toes") ? 6 : 0;
            }
            var o = new List<Skin>();
            foreach (var r in a.GetComponentsInChildren<SkinnedMeshRenderer>(false))
            {
                if (!r.enabled || r.sharedMesh == null) continue;
                var of = r.bones.Select(b => (byte)PartOf(b, known)).ToArray(); if (of.Length == 0) continue;
                o.Add(new Skin { R = r, Part = PartsOf(r.sharedMesh, of), M = new Mesh() });
            }
            return o;
        }

        public void LieFrame(string person, string state, Fighter f, Animator a, int layer)
        {
            if (!state.StartsWith("combat:lie_")) return;
            var c = CultureInfo.InvariantCulture; string N(float v) => v.ToString("0.00", c);
            var i = a.IsInTransition(layer) ? a.GetNextAnimatorStateInfo(layer) : a.GetCurrentAnimatorStateInfo(layer); var root = a.transform; var ground = root.position.y;
            _lie.Append(person).Append(',').Append((a.humanScale * a.transform.lossyScale.y).ToString("0.0000", c)).Append(',').Append(state).Append(',').Append(Time.frameCount).Append(',').Append(Time.deltaTime.ToString("0.0000", c)).Append(',').Append(f != null ? f.Current : "").Append(',')
                .Append(i.normalizedTime.ToString("0.0000", c)).Append(a.IsInTransition(layer) ? ",1," : ",0,").Append(N(root.eulerAngles.y)).Append(',').Append(N(100f * root.position.x)).Append(',').Append(N(100f * root.position.z));
            foreach (var b in new[] { HumanBodyBones.Hips, HumanBodyBones.Head, HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
            { var p = a.GetBoneTransform(b).position; _lie.Append(',').Append(N(100f * p.x)).Append(',').Append(N(100f * (p.y - ground))).Append(',').Append(N(100f * p.z)); }
            var set = f != null ? f.Settled : Vector4.zero; var settled = $",{N(set.x)},{N(set.y)},{N(100f * set.z)},{N(100f * set.w)}\n";
            if (Time.frameCount % 6 != 0) { _lie.Append(",,,,,,,,").Append(settled); return; }
            if (!_skins.TryGetValue(person, out var skins)) _skins[person] = skins = SkinsOf(a);
            var low = Enumerable.Repeat(float.PositiveInfinity, Parts.Length).ToArray();
            foreach (var s in skins)
            {
                if (s.R == null || !s.R.enabled || !s.R.gameObject.activeInHierarchy) continue;
                s.R.BakeMesh(s.M, true); s.M.GetVertices(s.V); var m = s.R.transform.localToWorldMatrix;
                for (var v = 0; v < s.V.Count && v < s.Part.Length; v++) { var q = s.V[v]; var y = m.m10 * q.x + m.m11 * q.y + m.m12 * q.z + m.m13; if (y < low[s.Part[v]]) low[s.Part[v]] = y; }
            }
            foreach (var y in low) _lie.Append(',').Append(float.IsInfinity(y) ? "" : N(100f * (y - ground)));
            var gun = float.PositiveInfinity;
            if (f != null && f.InHand && f.Weapon != null)
                foreach (var mf in f.Weapon.GetComponentsInChildren<MeshFilter>(false))
                {
                    if (mf.sharedMesh == null) continue;
                    var m = mf.transform.localToWorldMatrix; foreach (var q in PointsOf(mf.sharedMesh)) gun = Mathf.Min(gun, m.m10 * q.x + m.m11 * q.y + m.m12 * q.z + m.m13);
                }
            _lie.Append(',').Append(float.IsInfinity(gun) ? "" : N(100f * (gun - ground))).Append(settled);
        }
        private void LieOut()
        {
            CombatMotion.Lie = 0; CombatMotion.Ground = false;
            foreach (var s in _skins.Values.SelectMany(x => x)) UnityEngine.Object.Destroy(s.M);
            if (!Lies) return;
            using var o = File.Create(Path.Combine(Dir, _file + "_lie.csv.gz")); using var z = new GZipStream(o, CompressionMode.Compress);
            var by = Encoding.UTF8.GetBytes(_lie.ToString()); z.Write(by, 0, by.Length);
        }

        /// <summary>Pictures of the least and the deepest of each sex, with the long gun and the pistol: the game's own camera, his side, his feet (<see cref="Shoot"/>).</summary>
        public static readonly string[] LieLook = { "rifle", "pistol" };
        private static readonly Dictionary<string, float[]> LieMarks = new() { ["prone_kneel"] = new[] { 0.45f, 0.8f }, ["prone_down"] = new[] { 0.25f, 0.45f, 0.7f, 0.92f }, ["prone"] = new[] { 0.1f }, ["rise_front"] = new[] { 0.02f, 0.3f, 0.6f, 0.9f }, ["rise_crouch"] = new[] { 0.03f, 0.5f } };
        public void LiePicture(string person, string state, string current, float t, Animator a)
        {
            if (!state.StartsWith("combat:lie_") || Array.IndexOf(LieWho, person) < 0 || !LieLook.Any(w => state.EndsWith(":" + w)) || !LieMarks.TryGetValue(current, out var marks)) return;
            for (var i = marks.Length - 1; i >= 0; i--) if (t >= marks[i] && t < marks[i] + 0.06f) { var n = $"{person}_{state.Substring(7).Replace(':', '_')}_{current}_{i + 1}"; Shoot(n, n, t, a); break; }
        }
        public static readonly string[] LieWho = { "Female_Adult_17", "Business_Female_03", "Male_Adult_16", "cap_Fire_Male_07n" };
    }
}
#endif
