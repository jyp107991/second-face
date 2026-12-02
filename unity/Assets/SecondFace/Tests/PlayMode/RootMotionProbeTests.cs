#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SecondFace.Core.Combat;
using SecondFace.Game;
using SecondFace.Game.Play;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    // TEMP probe v2b (relaunch 26, u33a: + start offset in the transform's frame and |end - start|, + the mean offset (idles), + candidate
    // and idle clips probed whatever their XZ, + the cover check per candidate by the transform's and the feet's move). v2 (u32: + step events by the gate's foot contact, + the transform's end offset from the feet's midpoint, + the
    // cover check of cover_down's step; never committed; not gate-hashed). v1 (relaunch 25, u31 ruling 1): every RootXZ.Apply clip (CombatMotion Clips and Spare) on its
    // own actor (the clip file's own model and avatar), played twice side by side at the fixed 1/60 s step, the whole clip at speed 1, no foot
    // IK: APPLIED (the Animator's deltaPosition moves the body, XZ only, and its yaw where the clip turns, as Fighter.OnAnimatorMove does) and
    // IN PLACE (the body kept where it stands). Each frame after the animation: both feet (ankles) in the world. Per clip and mode: the stance
    // foot's (the lower one's) flat world speed (p50/p90/mean, cm/s), the slower foot's mean, each foot's net travel and the feet's midpoint's
    // net travel along the root's (cm), the root's net displacement and path (cm, the sum of the deltas), the yaw (deg). Also over each state's
    // own window (From..Cut). Output: test-results/root_motion_probe.{txt,json}.
    public class RootMotionProbeTests
    {
        private static readonly CultureInfo Iv = CultureInfo.InvariantCulture;

        private sealed class Fr { public float T; public Vector3 L, R, Root, D; public float Yaw; public Quaternion Rot; }

        private sealed class Mover : MonoBehaviour
        {
            public Animator A; public bool Apply, Turn; public AnimationClipPlayable Cp; public bool On;
            public Transform FL, FR;
            public int Calls; private Vector3 _d; private float _yaw;
            public readonly List<Fr> Frames = new();
            private void OnAnimatorMove()
            {
                if (A == null) return;
                Calls++;
                var d = A.deltaPosition; d.y = 0f;
                var yaw = A.deltaRotation.eulerAngles.y; if (yaw > 180f) yaw -= 360f;
                _d = d; _yaw = yaw;
                if (!Apply) return;
                transform.position += d;
                if (Turn) transform.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * transform.rotation;
            }
            private void LateUpdate()
            {
                if (!On) return;
                Frames.Add(new Fr { T = (float)Cp.GetTime(), L = FL.position, R = FR.position, Root = transform.position, D = _d, Yaw = _yaw, Rot = transform.rotation });
                _d = Vector3.zero; _yaw = 0f;
            }
        }

        private static float Flat(Vector3 a) => new Vector2(a.x, a.z).magnitude;

        private static Dictionary<string, object> Measure(List<Fr> all, float t0, float t1, float dt)
        {
            var f = all.Where(x => x.T >= t0 - 1e-4f && x.T <= t1 + 1e-4f).ToList();
            var m = new Dictionary<string, object> { ["frames"] = f.Count };
            if (f.Count < 3) return m;
            var stance = new List<float>(); var slower = new List<float>();
            for (var i = 1; i < f.Count; i++)
            {
                var vl = Flat(f[i].L - f[i - 1].L) / dt * 100f; var vr = Flat(f[i].R - f[i - 1].R) / dt * 100f;
                stance.Add(f[i].L.y <= f[i].R.y ? vl : vr); slower.Add(Mathf.Min(vl, vr));
            }
            var s = stance.OrderBy(x => x).ToList();
            float P(double q) => s[Mathf.Clamp((int)System.Math.Round(q * (s.Count - 1)), 0, s.Count - 1)];
            var root = Vector3.zero; var path = 0f; var yaw = 0f;
            for (var i = 1; i < f.Count; i++) { root += f[i].D; path += Flat(f[i].D); yaw += f[i].Yaw; }
            var mid0 = (f[0].L + f[0].R) * 0.5f; var mid1 = (f[^1].L + f[^1].R) * 0.5f; var midD = mid1 - mid0; midD.y = 0f;
            var rd = root; rd.y = 0f;
            m["stanceP50"] = P(0.5); m["stanceP90"] = P(0.9); m["stanceMean"] = stance.Average(); m["slowerMean"] = slower.Average();
            m["footL"] = Flat(f[^1].L - f[0].L) * 100f; m["footR"] = Flat(f[^1].R - f[0].R) * 100f;
            m["mid"] = Flat(midD) * 100f; m["midAlongRoot"] = rd.sqrMagnitude > 1e-8f ? Vector3.Dot(midD, rd.normalized) * 100f : 0f;
            m["rootNet"] = Flat(rd) * 100f; m["rootPath"] = path * 100f; m["rootX"] = rd.x * 100f; m["rootZ"] = rd.z * 100f; m["yaw"] = yaw;
            m["bodyMoved"] = Flat(f[^1].Root - f[0].Root) * 100f;
            var (st, smax, open, slist) = Steps(f);
            m["steps"] = st; m["stepMax"] = smax; m["open"] = open; m["stepList"] = slist;
            var o0 = mid0 - f[0].Root; o0.y = 0f; var oE = mid1 - f[^1].Root; oE.y = 0f;
            var oEl = Quaternion.Inverse(f[^1].Rot) * oE;
            var rl = Quaternion.Inverse(f[0].Rot) * (f[^1].Root - f[0].Root);
            m["startOff"] = Flat(o0) * 100f; m["endOff"] = Flat(oE) * 100f; m["endOffX"] = oEl.x * 100f; m["endOffZ"] = oEl.z * 100f;
            var o0l = Quaternion.Inverse(f[0].Rot) * o0;
            m["startOffX"] = o0l.x * 100f; m["startOffZ"] = o0l.z * 100f; m["offDelta"] = Flat(oEl - o0l) * 100f;
            var om = Vector3.zero; foreach (var x in f) { var ox = (x.L + x.R) * 0.5f - x.Root; ox.y = 0f; om += Quaternion.Inverse(x.Rot) * ox; }
            om /= f.Count; m["offMeanX"] = om.x * 100f; m["offMeanZ"] = om.z * 100f;
            m["bodyX"] = rl.x * 100f; m["bodyZ"] = rl.z * 100f;
            return m;
        }

        // the gate's foot contact (MotionProbe: a foot is down while its ankle is within 2 cm of the lowest it has been in this state; the
        // ground here is flat at 0, so the ankle-over-sole constant drops out); a step event: a foot lifts (down to up) and lands (up to
        // down) 1 cm or more, flat, from where it lifted (ruled 2026-12-02). Open: lifted and not landed by the window's end.
        private static (int Steps, float Max, int Open, string List) Steps(List<Fr> f)
        {
            int steps = 0, open = 0; var max = 0f; var list = new List<string>();
            for (var side = 0; side < 2; side++)
            {
                var min = float.MaxValue; var wasDown = true; var lifted = false; var lift = Vector3.zero; var first = true;
                foreach (var x in f)
                {
                    var a = side == 0 ? x.L : x.R;
                    min = Mathf.Min(min, a.y);
                    var down = a.y <= min + 0.02f;
                    if (!first && wasDown && !down) lifted = true;
                    if (!first && down && !wasDown && lifted)
                    {
                        var d = Flat(a - lift);
                        if (d >= 0.01f) { steps++; max = Mathf.Max(max, d); if (list.Count < 8) list.Add(string.Format(Iv, "{0}{1:0.00}s:{2:0.0}", side == 0 ? "L" : "R", x.T, d * 100f)); }
                        lifted = false;
                    }
                    if (down) lift = a;
                    wasDown = down; first = false;
                }
                if (lifted) open++;
            }
            return (steps, max * 100f, open, string.Join(" ", list));
        }

        private static string Row(Dictionary<string, object> m)
        {
            if (!m.ContainsKey("stanceP50")) return $"(frames {m["frames"]})";
            float G(string k) => System.Convert.ToSingle(m[k]);
            return string.Format(Iv, "stance {0,5:0.0}/{1,5:0.0}/{2,5:0.0} slower {3,5:0.0} | feet L {4,5:0.0} R {5,5:0.0} mid {6,5:0.0} along {7,6:0.0} | root net {8,5:0.0} path {9,5:0.0} yaw {10,6:0.0} body {11,5:0.0}",
                G("stanceP50"), G("stanceP90"), G("stanceMean"), G("slowerMean"), G("footL"), G("footR"), G("mid"), G("midAlongRoot"), G("rootNet"), G("rootPath"), G("yaw"), G("bodyMoved"))
                + string.Format(Iv, " | STEPS {0} max {1:0.0} open {2} [{3}] | off start {4:0.0} (x {10:0.0} z {11:0.0}) end {5:0.0} (x {6:0.0} z {7:0.0}) |d| {12:0.0} mean (x {13:0.0} z {14:0.0}) body (x {8:0.0} z {9:0.0})",
                    m["steps"], G("stepMax"), m["open"], m["stepList"], G("startOff"), G("endOff"), G("endOffX"), G("endOffZ"), G("bodyX"), G("bodyZ"), G("startOffX"), G("startOffZ"), G("offDelta"), G("offMeanX"), G("offMeanZ"));
        }

        /// <summary>v2b: the men's in-place crouch-down candidates (E2) and the standing idles (E1's reference), probed whatever their XZ.</summary>
        private static readonly string[] Candidates = { "crouch_down_accad", "crouch_down_f_accad", "guard_to_crouch_accad", "crouch_down_b_accad", "duck_cmu" };
        private static readonly string[] Idles = { "fist_guard_accad", "guard_m_built", "guard_f2_built", "pistol_ready_built", "pistol_ready_f_built", "rifle_ready_u_built", "club_ready_u_built", "club_ready_f_built" };
        private static readonly HashSet<string> Extra = new(Candidates.Concat(Idles));

        [UnityTest, Timeout(3600000)]
        public IEnumerator EachAppliedClipOnItsOwnActorAppliedAndInPlace()
        {
            var keep = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            const float dt = 1f / 60f;
            yield return BootTests.Clear();
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) { cam.enabled = false; cam.tag = "Untagged"; }
            var root = new GameObject("root motion probe");
            var clips = CombatMotion.Clips.Concat(CombatMotion.Spare).Where(c => c.XZ == RootXZ.Apply || Extra.Contains(c.Name)).GroupBy(c => c.Name).Select(g => g.First()).ToList();
            var sb = new StringBuilder();
            var json = new List<Dictionary<string, object>>();
            sb.AppendLine($"root motion probe {System.DateTime.UtcNow:u}: {clips.Count} RootXZ.Apply clips, own actor, dt {dt:0.0000}, whole clip at speed 1; A = applied (XZ + yaw where Turn), C = in place");
            sb.AppendLine("columns: stance foot flat speed p50/p90/mean cm/s; slower foot mean cm/s; each foot's net travel, the feet's midpoint's net travel and its part along the root's (cm); root net / path (cm, sum of deltas); yaw (deg, sum); body moved (cm)");
            sb.AppendLine("v2: STEPS = step events (the gate's contact: ankle within 2 cm of its running lowest; lands >= 1 cm flat from its lift), max (cm), open (lifted, not landed); off = feet midpoint minus the transform, flat (cm), at the window's start and end, the end's in the transform's frame (x right, z forward); body = the transform's move in its first frame");
            foreach (var mc in clips)
            {
                var path = $"{CombatMotion.Folder}/{mc.Name}.fbx";
                var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
                var own = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                JObject side = null;
                var sidePath = $"{CombatMotion.Folder}/{mc.Name}.json";
                if (File.Exists(sidePath)) { try { side = JObject.Parse(File.ReadAllText(sidePath)); } catch { } }
                var travel = side?["travel_m"] is JArray ta && ta.Count >= 2 ? $"({ta[0].Value<double>():0.000},{ta[1].Value<double>():0.000}) m" : "-";
                var states = CombatMotion.States.Where(s => s.Clip == mc.Name || s.ClipF == mc.Name).ToList();
                sb.AppendLine($"== {mc.Name} set {mc.Set} turn {mc.Turn} dropTurn {mc.DropTurn} y {mc.Y}; sidecar root {side?["root"]} travel {travel}; states [{string.Join(", ", states.Select(s => $"{s.Name} {s.From:0.00}-{s.Cut:0.00} x{s.Speed:0.00}{(s.Loop ? " loop" : "")}"))}]");
                if (clip == null || own == null || !own.isHuman || model == null) { sb.AppendLine("   (no clip or no humanoid avatar)"); continue; }
                sb.AppendLine($"   length {clip.length:0.000} s, hasRootCurves {clip.hasRootCurves}, hasMotionCurves {clip.hasMotionCurves}, avg speed {clip.averageSpeed}");
                var runs = new List<(string Mode, Mover M, PlayableGraph G, GameObject Go)>();
                foreach (var (mode, apply, x) in new[] { ("A", true, -2f), ("C", false, 2f) })
                {
                    var go = (GameObject)Object.Instantiate(model, new Vector3(x, 0f, 0f), Quaternion.identity, root.transform);
                    var a = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
                    a.avatar = own; a.runtimeAnimatorController = null; a.applyRootMotion = true; a.cullingMode = AnimatorCullingMode.AlwaysAnimate; a.enabled = true; a.Rebind();
                    var mv = go.AddComponent<Mover>();
                    mv.A = a; mv.Apply = apply; mv.Turn = mc.Turn;
                    mv.FL = a.GetBoneTransform(HumanBodyBones.LeftFoot); mv.FR = a.GetBoneTransform(HumanBodyBones.RightFoot);
                    var g = PlayableGraph.Create("rm_" + mode); g.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
                    var o = AnimationPlayableOutput.Create(g, "o", a);
                    var cp = AnimationClipPlayable.Create(g, clip); cp.SetApplyFootIK(false); cp.SetSpeed(1f); cp.SetTime(0f); cp.SetDuration(clip.length);
                    o.SetSourcePlayable(cp);
                    mv.Cp = cp;
                    g.Play();
                    runs.Add((mode, mv, g, go));
                }
                sb.AppendLine(string.Format(Iv, "   humanScale {0:0.000}", runs[0].M.A.humanScale));
                yield return null;
                foreach (var r in runs) r.M.On = true;
                var n = Mathf.CeilToInt(clip.length / dt) + 1;
                for (var i = 0; i < n; i++) yield return null;
                foreach (var r in runs) r.M.On = false;
                var entry = new Dictionary<string, object> { ["clip"] = mc.Name, ["turn"] = mc.Turn, ["set"] = mc.Set, ["length"] = clip.length, ["sidecarRoot"] = side?["root"]?.ToString(), ["travel"] = travel };
                foreach (var r in runs)
                {
                    var whole = Measure(r.M.Frames, 0f, clip.length, dt);
                    sb.AppendLine($"   {r.Mode} whole  {Row(whole)}  (OnAnimatorMove calls {r.M.Calls})");
                    entry[r.Mode] = whole; entry[r.Mode + "calls"] = r.M.Calls;
                    foreach (var s in states.Where(s => !s.Loop && (s.From > 0.001f || s.Cut < 0.999f)))
                    {
                        var w = Measure(r.M.Frames, s.From * clip.length, s.Cut * clip.length, dt);
                        sb.AppendLine($"   {r.Mode} {s.Name} {s.From:0.00}-{s.Cut:0.00}  {Row(w)}");
                        entry[r.Mode + ":" + s.Name] = w;
                    }
                }
                json.Add(entry);
                foreach (var r in runs) { r.G.Destroy(); Object.DestroyImmediate(r.Go); }
                var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results"));
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "root_motion_probe.txt"), sb.ToString());
                File.WriteAllText(Path.Combine(dir, "root_motion_probe.json"), JsonConvert.SerializeObject(json, Formatting.Indented));
                yield return null;
            }
            Object.Destroy(root);
            Time.captureDeltaTime = keep;
            Debug.Log("RootMotionProbe done: " + clips.Count + " clips");
        }
        private static int Rank(string level) => level == "full" ? 2 : level == "half" ? 1 : 0;

        /// <summary>v2: does cover_down's step change the unit's cover verdict? Each of its clips (crouch_down_accad, the women's
        /// crouch_down_f_accad) played applied on its own actor over the state's window: the transform's move in the actor's frame (the
        /// battle's place at the clip's end, as the step class keeps it). Then Shale's raiders' fight (FightMoveTests.TributeFight): for every
        /// fighter and every enemy of theirs, at the fighter's own place and at each point on the mesh within 2.5 m of it (0.5 m grid, clear of
        /// everyone by 0.6 m) with cover against that enemy, facing the enemy: the battle's cover verdict (CoverAt) there and at the place moved
        /// by the step. Output: test-results/cover_step_probe.txt.</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator CoverDownsStepAgainstTheCoverVerdict()
        {
            const float dt = 1f / 60f;
            var keep = Time.captureDeltaTime;
            Time.captureDeltaTime = dt;
            yield return BootTests.Clear();
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) { cam.enabled = false; cam.tag = "Untagged"; }
            var st = CombatMotion.States.First(x => x.Name == "cover_down");
            var sb = new StringBuilder();
            sb.AppendLine($"cover step probe {System.DateTime.UtcNow:u}: cover_down {st.From:0.00}-{st.Cut:0.00}, clips {st.Clip} / {st.ClipF}");
            var offs = new List<(string Clip, Vector3 Off, Vector3 Mid, float Scale)>();
            var holder = new GameObject("cover step probe");
            foreach (var name in Candidates)
            {
                var path = $"{CombatMotion.Folder}/{name}.fbx";
                var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(x => !x.name.StartsWith("__preview__"));
                var own = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (clip == null || own == null || model == null) { sb.AppendLine($"  {name}: no clip/avatar/model"); continue; }
                var go = (GameObject)Object.Instantiate(model, Vector3.zero, Quaternion.identity, holder.transform);
                var a = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
                a.avatar = own; a.runtimeAnimatorController = null; a.applyRootMotion = true; a.cullingMode = AnimatorCullingMode.AlwaysAnimate; a.enabled = true; a.Rebind();
                var mv = go.AddComponent<Mover>();
                mv.A = a; mv.Apply = true; mv.Turn = false;
                mv.FL = a.GetBoneTransform(HumanBodyBones.LeftFoot); mv.FR = a.GetBoneTransform(HumanBodyBones.RightFoot);
                var g = PlayableGraph.Create("cs_" + name); g.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
                var o = AnimationPlayableOutput.Create(g, "o", a);
                var cp = AnimationClipPlayable.Create(g, clip); cp.SetApplyFootIK(false); cp.SetSpeed(1f); cp.SetTime(0f); cp.SetDuration(clip.length);
                o.SetSourcePlayable(cp); mv.Cp = cp; g.Play();
                yield return null;
                mv.On = true;
                var n = Mathf.CeilToInt(clip.length / dt) + 1;
                for (var i = 0; i < n; i++) yield return null;
                mv.On = false;
                var inCover = name == st.Clip || name == st.ClipF;
                float w0 = inCover ? st.From : 0f, w1 = inCover ? st.Cut : 1f;
                var w = mv.Frames.Where(x => x.T >= w0 * clip.length - 1e-4f && x.T <= w1 * clip.length + 1e-4f).ToList();
                if (w.Count >= 2)
                {
                    var off = w[^1].Root - w[0].Root; off.y = 0f;
                    var mid = (w[^1].L + w[^1].R) * 0.5f - (w[0].L + w[0].R) * 0.5f; mid.y = 0f;
                    offs.Add((name, off, mid, a.humanScale));
                    sb.AppendLine(string.Format(Iv, "  {0} ({6:0.00}-{7:0.00}, XZ {8}): the transform moves x {1:0.0} z {2:0.0} cm (the feet's midpoint x {3:0.0} z {4:0.0}) over the window; humanScale {5:0.000}", name, off.x * 100f, off.z * 100f, mid.x * 100f, mid.z * 100f, a.humanScale, w0, w1, CombatMotion.Clip(name)?.XZ));
                }
                g.Destroy(); Object.DestroyImmediate(go);
            }
            Object.Destroy(holder);
            Time.captureDeltaTime = keep;
            Walkabout walk = null;
            var tf = typeof(FightMoveTests).GetMethod("TributeFight", BindingFlags.NonPublic | BindingFlags.Static);
            yield return (IEnumerator)tf.Invoke(null, new object[] { (System.Action<Walkabout>)(x => walk = x) });
            var c = walk.Combat; var b = c.Battle;
            var t0 = Time.realtimeSinceStartup;
            while (c.Active && !c.PlayersTurn && Time.realtimeSinceStartup - t0 < 300f) yield return null;
            var fighters = b.Units.Where(u => u.Alive && u.InFight).ToList();
            sb.AppendLine($"fight: {fighters.Count} fighters ({string.Join(", ", fighters.Select(u => u.C.Id + (u.Hostile ? "(h)" : "")))})");
            foreach (var (name0, off0, mid0, _) in offs)
            foreach (var (name, off) in new[] { (name0 + " by the transform", off0), (name0 + " by the feet", mid0) })
            {
                int tested = 0, own = 0, changed = 0, lost = 0, gained = 0; var lines = new List<string>();
                foreach (var u in fighters)
                {
                    var body = c.BodyOf(u);
                    var y = body != null ? body.position.y : 0f;
                    foreach (var e in b.EnemiesOf(u).Where(x2 => x2.InFight).ToList())
                        for (var gx = -5; gx <= 5; gx++)
                            for (var gz = -5; gz <= 5; gz++)
                            {
                                double px = u.PX + gx * 0.5, pz = u.PZ + gz * 0.5;
                                var isOwn = gx == 0 && gz == 0;
                                if (!isOwn)
                                {
                                    if (gx * gx + gz * gz > 25) continue;
                                    if (b.Units.Any(o2 => o2.Alive && Tactics.Dist(o2.PX, o2.PZ, px, pz) < 0.6)) continue;
                                    var pu = SecondFace.Game.World.WorldOrigin.ToUnity(px, y, pz);
                                    if (!UnityEngine.AI.NavMesh.SamplePosition(pu, out var ph, 3f, UnityEngine.AI.NavMesh.AllAreas) || new Vector2(ph.position.x - pu.x, ph.position.z - pu.z).magnitude > 0.01f) continue;
                                }
                                var before = b.CoverAt(e, e.PX, e.PZ, u, px, pz);
                                if (!isOwn && Rank(before.Level) == 0) continue;
                                double fx = e.PX - px, fz = e.PZ - pz; var fl = System.Math.Sqrt(fx * fx + fz * fz);
                                if (fl < 1e-6) continue;
                                fx /= fl; fz /= fl;
                                double qx = px + off.x * fz + off.z * fx, qz = pz - off.x * fx + off.z * fz;
                                var after = b.CoverAt(e, e.PX, e.PZ, u, qx, qz);
                                tested++; if (isOwn) own++;
                                if (after.Level != before.Level || after.Flanked != before.Flanked)
                                {
                                    changed++;
                                    if (Rank(after.Level) < Rank(before.Level)) lost++; else if (Rank(after.Level) > Rank(before.Level)) gained++;
                                    if (lines.Count < 25) lines.Add(string.Format(Iv, "    {0} vs {1} at ({2:0.00},{3:0.00}){4}: {5}{6} -> {7}{8}", u.C.Id, e.C.Id, px, pz, isOwn ? " (its place)" : "", before.Level, before.Flanked ? " flanked" : "", after.Level, after.Flanked ? " flanked" : ""));
                                }
                            }
                }
                sb.AppendLine($"  {name}: {tested} verdicts tested ({own} at the fighters' own places, the rest at spots with cover), {changed} changed by the step ({lost} lost a level, {gained} gained one)");
                foreach (var l in lines) sb.AppendLine(l);
            }
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results"));
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "cover_step_probe.txt"), sb.ToString());
            if (c.Active && c.Battle != null) c.Battle.Standoff();
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 60f && c.Active) yield return null;
            Debug.Log("RootMotionProbe cover check done");
        }
    }
}
#endif
