using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Npc;
using SecondFace.Game.People;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SecondFace.Tests
{
    /// <summary>TEMP lying pick 2 (docs/qa/picks/lying2.txt), never to land: everybody falls three ways with the ragdoll's capsules of one thickness (A) and
    /// with the shapes of their own dressed skin (H); how deep each then lies in the ground. test-results/lying2.csv, Screenshots/lying2_*.</summary>
    public class LyingPickTests
    {
        private const float Rest = 0.5f, Bound = 8f;   // (LyingDead's)
        private static readonly string[] Seen = { "Male_Adult_04", "Female_Adult_01", "Business_Female_03", "Construction_Male_03" };
        private static readonly (string Name, Vector3 From)[] Ways = { ("front", Vector3.forward), ("back", Vector3.back), ("side", Vector3.right) };

        private sealed class Body
        {
            public string Id; public GameObject Go; public Animator A; public Ragdoll Rag; public SkinnedMeshRenderer[] Skins; public float Up, Quiet, At = -1f, Start; public double Ms;
        }

        private static readonly Dictionary<string, Dictionary<HumanBodyBones, Vector3[]>> Shapes = new();
        private static readonly Dictionary<string, Dictionary<string, HumanBodyBones[]>> Parts = new();

        [UnityTest, Timeout(14400000)]
        public IEnumerator LyingTwo()
        {
#if UNITY_EDITOR
            LogAssert.ignoreFailingMessages = true;
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/SecondFace/People/Locomotion.controller");
            if (cat == null || controller == null) { Assert.Ignore("the cast's prefabs or the locomotion controller are not built"); yield break; }
            yield return BootTests.Clear();
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) { c.enabled = false; c.tag = "Untagged"; }
            var root = new GameObject("lying");
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.transform.SetParent(root.transform);
            floor.transform.localScale = new Vector3(80f, 1f, 30f); floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.GetComponent<Renderer>().sharedMaterial.color = new Color(0.58f, 0.55f, 0.5f);
            var sun = new GameObject("sun").AddComponent<Light>(); sun.transform.SetParent(root.transform); sun.type = LightType.Directional; sun.intensity = 1.6f; sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(45f, 150f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.55f, 0.56f, 0.6f);
            var cam = new GameObject("lying camera") { tag = "MainCamera" }.AddComponent<Camera>(); cam.transform.SetParent(root.transform);
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.7f, 0.75f, 0.8f); cam.fieldOfView = 15f; cam.enabled = false;
            var rot = Quaternion.Euler(45f, 215f, 0f);
            var rows = new List<string> { "id,way,arm,fall_ms,rest_s,quiet,deepest_cm,deepest_part,p2_cm,under_half_cm_share,over_ground_cm,hips_up_cm,worst_by_part" };
            var ids = cat.People.Where(e => e?.Prefab != null).Select(e => e.Id).OrderBy(i => i, System.StringComparer.Ordinal).ToArray();
            var step = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 60f;
            try
            {
                foreach (var id in ids) { Measure(cat, id, root.transform); if (Shapes.Count % 8 == 0) yield return null; }
                var baked = new Mesh();
                for (var g = 0; g < ids.Length; g += 10)
                foreach (var (way, from) in Ways)
                foreach (var arm in new[] { "A", "H" })
                {
                    if (arm == "H") Ragdoll.PickShapes = Own; else Ragdoll.PickShapes = null;
                    var all = new List<Body>(); var n = Mathf.Min(10, ids.Length - g);
                    for (var i = 0; i < n; i++)
                    {
                        var id = ids[g + i]; var go = Object.Instantiate(cat.Get(id), new Vector3((i - 4.5f) * 5f, 0f, 0f), Quaternion.identity, root.transform); go.name = "lying_" + id;
                        Dress(go, id);
                        var a = go.GetComponentInChildren<Animator>(); a.runtimeAnimatorController = controller; a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                        all.Add(new Body { Id = id, Go = go, A = a, Rag = a.gameObject.AddComponent<Ragdoll>(), Skins = Skins(go) });
                    }
                    for (var t = 0f; t < 0.5f; t += Time.deltaTime) yield return null;
                    foreach (var b in all)
                    {
                        b.Start = b.A.GetBoneTransform(HumanBodyBones.Hips).position.y;
                        var clock = System.Diagnostics.Stopwatch.StartNew();
                        b.Rag.Fall(-from * 120f + Vector3.up * 20f, b.Go.transform.position + Vector3.up * 1.2f);
                        b.Ms = clock.Elapsed.TotalMilliseconds;
                    }
                    for (var t = 0f; t < Bound && all.Any(b => b.At < 0f); t += Time.deltaTime)
                    {
                        foreach (var b in all)
                        {
                            b.Up = Mathf.Max(b.Up, b.A.GetBoneTransform(HumanBodyBones.Hips).position.y - b.Start); if (b.At >= 0f) continue;
                            var quiet = b.Rag.Bodies.All(r => r.IsSleeping() || r.linearVelocity.sqrMagnitude < 0.0025f && r.angularVelocity.sqrMagnitude < 0.04f);
                            b.Quiet = quiet ? b.Quiet + Time.deltaTime : 0f; if (b.Quiet >= Rest) b.At = t;
                        }
                        yield return null;
                    }
                    foreach (var b in all)
                    {
                        var ys = new List<(float Y, HumanBodyBones Part)>();
                        foreach (var r in b.Skins)
                        {
                            r.BakeMesh(baked, true); var v = baked.vertices; var part = Parts[b.Id][r.name]; var use = Solid(r, baked);
                            Assert.That(part.Length, Is.EqualTo(v.Length), b.Id + " " + r.name);
                            var m = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one);
                            for (var i = 0; i < v.Length; i++) if (use[i]) ys.Add((m.MultiplyPoint3x4(v[i]).y * 100f, part[i]));
                        }
                        ys.Sort((x, y) => x.Y.CompareTo(y.Y)); var low = ys[0];
                        var by = string.Join(" ", ys.GroupBy(y => y.Part).Select(k => (k.Key, Y: k.Min(z => z.Y))).Where(k => k.Y < -0.5f).OrderBy(k => k.Y).Select(k => System.FormattableString.Invariant($"{k.Key}:{-k.Y:0.0}")));
                        rows.Add(System.FormattableString.Invariant($"{b.Id},{way},{arm},{b.Ms:0.00},{(b.At < 0f ? Bound : b.At):0.00},{(b.At < 0f ? 0 : 1)},{Mathf.Max(0f, -low.Y):0.00},{low.Part},{Mathf.Max(0f, -ys[ys.Count / 50].Y):0.00},{ys.Count(y => y.Y < -0.5f) / (float)ys.Count:0.0000},{Mathf.Max(0f, low.Y):0.00},{b.Up * 100f:0.0},{by}"));
                        if (!Seen.Contains(b.Id)) continue;
                        var mid = b.A.GetBoneTransform(HumanBodyBones.Hips).position; mid.y = 0.2f;
                        cam.enabled = true; cam.transform.SetPositionAndRotation(mid - rot * Vector3.forward * 9f, rot);
                        yield return ScreenshotTests.Capture($"lying2_{b.Id}_{way}_{arm}", 640, 480); cam.enabled = false;
                    }
                    foreach (var b in all) Object.Destroy(b.Go);
                    Write(rows); yield return null; yield return null;
                }
                Object.Destroy(baked);
            }
            finally { Ragdoll.PickShapes = null; Time.captureDeltaTime = step; }
            Object.Destroy(root);
            Assert.That(rows.Count - 1, Is.EqualTo(ids.Length * Ways.Length * 2));
#else
            yield break;
#endif
        }

        private static IReadOnlyDictionary<HumanBodyBones, Vector3[]> Own(Animator a) => Shapes.TryGetValue(Id(a), out var s) ? s : null;
        private static string Id(Animator a) { for (var t = a.transform; t != null; t = t.parent) if (t.name.StartsWith("lying_")) return t.name.Substring(6); return a.name; }

        private static void Write(List<string> rows)
        {
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results")); Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "lying2.csv"), string.Join("\n", rows) + "\n");
        }

        private static void Dress(GameObject go, string id) { var p = RbPeople.Of(id); RbDress.Apply(go, RbPeople.DyesFor(p, "gate_" + id, p?.Roles?.FirstOrDefault() ?? "settler", null)); }

        private static SkinnedMeshRenderer[] Skins(GameObject go) => go.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.enabled && r.sharedMesh != null).ToArray();

        /// <summary>The points of a skin that are not hair: a bun gives, a skull does not.</summary>
        private static bool[] Solid(SkinnedMeshRenderer r, Mesh baked)
        {
            var use = new bool[baked.vertexCount]; var mats = r.sharedMaterials;
            for (var s = 0; s < baked.subMeshCount; s++)
            {
                var name = s < mats.Length && mats[s] != null ? mats[s].name.ToLowerInvariant() : ""; if (name.Contains("opacity") || name.Contains("hair")) continue;
                foreach (var i in baked.GetIndices(s)) use[i] = true;
            }
            return use;
        }

        /// <summary>A person's parts as their body is made, its limbs apart: every point of the dressed skin goes with the nearest bone, less how thick the
        /// limb is about it; and of each part's points the outermost in 128 directions (a hand's 64, and each finger bone's 12 apart), in the bone's own space.</summary>
        private static void Measure(RocketboxCatalog cat, string id, Transform root)
        {
            var go = Object.Instantiate(cat.Get(id), new Vector3(0f, 0f, 12f), Quaternion.identity, root); var fingers = new List<(HumanBodyBones Hand, HumanBodyBones Bone, Vector3 A, Vector3 B)>();
            Dress(go, id);   // (what they wear is laid on here: bare, a pouch or a coat was missing from the shape and from the parts, the first run)
            var a = go.GetComponentInChildren<Animator>(); var bones = Bones(a); var by = new Dictionary<HumanBodyBones, List<Vector3>>(); var parts = Parts[id] = new Dictionary<string, HumanBodyBones[]>();
            var baked = new Mesh();
            foreach (var (hand, first) in new[] { (HumanBodyBones.LeftHand, HumanBodyBones.LeftThumbProximal), (HumanBodyBones.RightHand, HumanBodyBones.RightThumbProximal) })
                for (var k = 0; k < 15; k += 3)   // (five fingers of three bones; the last bone's end as far on as three quarters of the one before it; the palm to each root)
                {
                    if (a.GetBoneTransform(hand) is not { } h || a.GetBoneTransform(first + k) is not { } x || a.GetBoneTransform(first + k + 1) is not { } y || a.GetBoneTransform(first + k + 2) is not { } z) continue;
                    fingers.Add((hand, hand, h.position, x.position)); fingers.Add((hand, first + k, x.position, y.position)); fingers.Add((hand, first + k + 1, y.position, z.position));
                    fingers.Add((hand, first + k + 2, z.position, z.position + (z.position - y.position) * 0.75f));
                }
            foreach (var r in Skins(go))
            {
                r.BakeMesh(baked, true); var v = baked.vertices; var use = Solid(r, baked); var m = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one); var of = parts[r.name] = new HumanBodyBones[v.Length];
                for (var i = 0; i < v.Length; i++)
                {
                    var p = m.MultiplyPoint3x4(v[i]); var best = float.MaxValue;
                    foreach (var (bone, x, y, thick) in bones) { var d = FromLine(p, x, y) - thick; if (d < best) { best = d; of[i] = bone; } }
                    if (!use[i]) continue;
                    var to = of[i]; var near = float.MaxValue;   // (a hand's points by the finger bone nearest to them)
                    if (to == HumanBodyBones.LeftHand || to == HumanBodyBones.RightHand)
                        foreach (var (hand, bone, x, y) in fingers) if (hand == of[i]) { var d = FromLine(p, x, y); if (d < near) { near = d; to = bone; } }
                    if (!by.TryGetValue(to, out var l)) by[to] = l = new List<Vector3>(); l.Add(p);
                }
            }
            var shape = Shapes[id] = new Dictionary<HumanBodyBones, Vector3[]>();
            foreach (var (bone, l) in by)
            {
                var t = a.GetBoneTransform(bone); var ways = bone >= HumanBodyBones.LeftThumbProximal && bone <= HumanBodyBones.RightLittleDistal ? 12 : bone is HumanBodyBones.LeftHand or HumanBodyBones.RightHand ? 64 : 128; var on = new HashSet<int>(); var dots = new float[l.Count]; var order = new int[l.Count];
                for (var k = 0; k < ways; k++)
                {
                    float y = 1f - (k + 0.5f) / (ways * 0.5f), s = Mathf.Sqrt(1f - y * y), f = k * 2.39996323f; var dir = new Vector3(Mathf.Cos(f) * s, y, Mathf.Sin(f) * s);
                    for (var i = 0; i < l.Count; i++) { dots[i] = -Vector3.Dot(l[i], dir); order[i] = i; }
                    System.Array.Sort(dots, order); on.Add(order[0]);
                }
                shape[bone] = on.Select(i => t.InverseTransformPoint(l[i])).ToArray();
            }
            Assert.That(shape.Keys.Count(b => b >= HumanBodyBones.LeftThumbProximal && b <= HumanBodyBones.RightLittleDistal), Is.GreaterThan(15), id + ": the fingers' own points");
            Debug.Log($"lying2: {id}: " + string.Join(", ", shape.Select(s => $"{s.Key} {s.Value.Length}")));
            Object.Destroy(baked); Object.Destroy(go);
        }

        private static float FromLine(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = b - a; var k = ab.sqrMagnitude < 1e-8f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude); return (p - a - ab * k).magnitude;
        }

        /// <summary>The lines of the ragdoll's sixteen parts and how thick the body is about them.</summary>
        private static List<(HumanBodyBones Part, Vector3 A, Vector3 B, float Thick)> Bones(Animator a)
        {
            var l = new List<(HumanBodyBones, Vector3, Vector3, float)>();
            Vector3? P(HumanBodyBones b) { var t = a.GetBoneTransform(b); return t != null ? t.position : null; }
            void Add(HumanBodyBones part, HumanBodyBones from, HumanBodyBones to, float thick) { if (P(part) != null && P(from) is { } x && P(to) is { } y) l.Add((part, x, y, thick)); }
            var chest = P(HumanBodyBones.Chest) != null ? HumanBodyBones.Chest : HumanBodyBones.Spine;
            Add(HumanBodyBones.Hips, HumanBodyBones.Hips, HumanBodyBones.Spine, 0.14f); Add(HumanBodyBones.Hips, HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, 0.11f);
            Add(HumanBodyBones.Spine, HumanBodyBones.Spine, HumanBodyBones.Chest, 0.13f); Add(chest, chest, HumanBodyBones.Neck, 0.13f); Add(chest, HumanBodyBones.Neck, HumanBodyBones.Head, 0.06f);
            Add(chest, HumanBodyBones.LeftShoulder, HumanBodyBones.LeftUpperArm, 0.05f); Add(chest, HumanBodyBones.RightShoulder, HumanBodyBones.RightUpperArm, 0.05f);
            if (P(HumanBodyBones.Head) is { } head) l.Add((HumanBodyBones.Head, head, head + Vector3.up * 0.15f, 0.09f));
            void Limb(HumanBodyBones ua, HumanBodyBones la, HumanBodyBones h, HumanBodyBones finger, HumanBodyBones ul, HumanBodyBones ll, HumanBodyBones f, HumanBodyBones toes)
            {
                Add(ua, ua, la, 0.05f); Add(la, la, h, 0.04f);
                for (var k = 0; k < 5; k++) { Add(h, h, finger + 3 * k, 0.025f); Add(h, finger + 3 * k, finger + 3 * k + 2, 0.02f); }
                Add(ul, ul, ll, 0.075f); Add(ll, ll, f, 0.05f); Add(f, f, toes, 0.05f);
                if (P(toes) is { } t && P(f) is { } an) { var on = t - an; on.y = 0f; l.Add((f, t, t + on.normalized * 0.05f, 0.04f)); l.Add((f, an, an + Vector3.down * 0.05f, 0.04f)); }
            }
            Limb(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.LeftThumbProximal, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes);
            Limb(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, HumanBodyBones.RightThumbProximal, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes);
            return l;
        }
    }
}
