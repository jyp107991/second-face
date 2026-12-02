#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SecondFace.Core.Combat;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    // TEMP probe (relaunch 25, u31 ruling 1; never committed; not gate-hashed): every RootXZ.Apply clip (CombatMotion Clips and Spare) on its
    // own actor (the clip file's own model and avatar), played twice side by side at the fixed 1/60 s step, the whole clip at speed 1, no foot
    // IK: APPLIED (the Animator's deltaPosition moves the body, XZ only, and its yaw where the clip turns, as Fighter.OnAnimatorMove does) and
    // IN PLACE (the body kept where it stands). Each frame after the animation: both feet (ankles) in the world. Per clip and mode: the stance
    // foot's (the lower one's) flat world speed (p50/p90/mean, cm/s), the slower foot's mean, each foot's net travel and the feet's midpoint's
    // net travel along the root's (cm), the root's net displacement and path (cm, the sum of the deltas), the yaw (deg). Also over each state's
    // own window (From..Cut). Output: test-results/root_motion_probe.{txt,json}.
    public class RootMotionProbeTests
    {
        private static readonly CultureInfo Iv = CultureInfo.InvariantCulture;

        private sealed class Fr { public float T; public Vector3 L, R, Root, D; public float Yaw; }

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
                Frames.Add(new Fr { T = (float)Cp.GetTime(), L = FL.position, R = FR.position, Root = transform.position, D = _d, Yaw = _yaw });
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
            return m;
        }

        private static string Row(Dictionary<string, object> m)
        {
            if (!m.ContainsKey("stanceP50")) return $"(frames {m["frames"]})";
            float G(string k) => System.Convert.ToSingle(m[k]);
            return string.Format(Iv, "stance {0,5:0.0}/{1,5:0.0}/{2,5:0.0} slower {3,5:0.0} | feet L {4,5:0.0} R {5,5:0.0} mid {6,5:0.0} along {7,6:0.0} | root net {8,5:0.0} path {9,5:0.0} yaw {10,6:0.0} body {11,5:0.0}",
                G("stanceP50"), G("stanceP90"), G("stanceMean"), G("slowerMean"), G("footL"), G("footR"), G("mid"), G("midAlongRoot"), G("rootNet"), G("rootPath"), G("yaw"), G("bodyMoved"));
        }

        [UnityTest, Timeout(3600000)]
        public IEnumerator EachAppliedClipOnItsOwnActorAppliedAndInPlace()
        {
            var keep = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            const float dt = 1f / 60f;
            yield return BootTests.Clear();
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) { cam.enabled = false; cam.tag = "Untagged"; }
            var root = new GameObject("root motion probe");
            var clips = CombatMotion.Clips.Concat(CombatMotion.Spare).Where(c => c.XZ == RootXZ.Apply).GroupBy(c => c.Name).Select(g => g.First()).ToList();
            var sb = new StringBuilder();
            var json = new List<Dictionary<string, object>>();
            sb.AppendLine($"root motion probe {System.DateTime.UtcNow:u}: {clips.Count} RootXZ.Apply clips, own actor, dt {dt:0.0000}, whole clip at speed 1; A = applied (XZ + yaw where Turn), C = in place");
            sb.AppendLine("columns: stance foot flat speed p50/p90/mean cm/s; slower foot mean cm/s; each foot's net travel, the feet's midpoint's net travel and its part along the root's (cm); root net / path (cm, sum of deltas); yaw (deg, sum); body moved (cm)");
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
    }
}
#endif
