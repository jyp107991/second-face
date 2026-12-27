using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SecondFace.Game.People;
using SecondFace.Game.Play;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SecondFace.Tests
{
    /// <summary>TEMP (seat pick 2, docs/qa/picks/seat2.txt; pick branch only): everybody of the cast in the three sits, first as the game has them (A: the
    /// arms' clearance off while seated), then with it on (N), then on and calmed (NM, way pick 7's), over the same frames of the same sit. seat.csv: a line a person and sit;
    /// seat_frames.csv: the wrists and elbows, every frame. The deepest, pictured each way.</summary>
    public class SeatPickTests : IPrebuildSetup
    {
        public void Setup()
        {
#if UNITY_EDITOR
            EditorApplication.ExecuteMenuItem("Second Face/Build locomotion controller");
#endif
        }

        private const int Ten = 10;
        private readonly List<string> _lines = new() { "person,sit,arm,deepA,deep,whereA,where,movedL,movedR,elbowL,elbowR,fastA,fast" };
        private readonly List<string> _frames = new() { "person,sit,arm,frame,lwx,lwy,lwz,rwx,rwy,rwz,lex,ley,lez,rex,rey,rez" };
        private readonly Dictionary<(string, string), byte[]> _shots = new();

        [UnityTest, Timeout(14400000)]
        public IEnumerator EverybodySits()
        {
#if UNITY_EDITOR
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>("Assets/SecondFace/People/Locomotion.controller");
            Assert.That(cat != null && controller != null, Is.True, "the cast and the locomotion are built");
            yield return BootTests.Clear();
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;
            var root = new GameObject("seat pick");
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube); ground.transform.SetParent(root.transform);
            ground.transform.localScale = new Vector3(40f, 1f, 20f); ground.transform.position = new Vector3(0f, -0.5f, 0f);
            var source = new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, size = new Vector3(40f, 1f, 20f), transform = Matrix4x4.TRS(new Vector3(0f, -0.5f, 0f), Quaternion.identity, Vector3.one), area = 0 };
            var data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0), new List<NavMeshBuildSource> { source }, new Bounds(Vector3.zero, new Vector3(44f, 6f, 24f)), Vector3.zero, Quaternion.identity);
            var mesh = NavMesh.AddNavMeshData(data);
            var sun = new GameObject("sun").AddComponent<Light>(); sun.transform.SetParent(root.transform); sun.type = LightType.Directional; sun.intensity = 1.6f; sun.transform.rotation = Quaternion.Euler(45f, 150f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.55f, 0.56f, 0.6f);
            var cam = new GameObject("camera").AddComponent<Camera>(); cam.transform.SetParent(root.transform); cam.fieldOfView = 24f; cam.enabled = true; cam.tag = "MainCamera";
            var sits = controller.layers[0].stateMachine.states.Where(s => s.state.tag == "sit").Select(s => s.state.name).OrderBy(n => n, System.StringComparer.Ordinal).ToList();
            var was = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 60f;
            var ids = SecondFace.Core.Npc.RbPeople.All.Select(p => p.Id).Where(id => cat.Get(id) != null).OrderBy(n => n, System.StringComparer.Ordinal).ToList();
            Debug.Log($"[seat] {ids.Count} people, sits {string.Join(" ", sits)}");
            try
            {
                for (var at = 0; at < ids.Count; at += Ten)
                {
                    var group = new List<(string Id, Walker W, ArmClearance C)>();
                    for (var k = at; k < Mathf.Min(ids.Count, at + Ten); k++)
                    {
                        var p = SecondFace.Core.Npc.RbPeople.Of(ids[k]);
                        var w = Walker.Create(cat.Get(ids[k]), controller, new Vector3((k - at - 4.5f) * 1.8f, 0f, 0f), 0f, p?.Male ?? ids[k].Contains("Male"));
                        w.transform.SetParent(root.transform, true);
                        w.Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                        RbDress.Apply(w.gameObject, SecondFace.Core.Npc.RbPeople.DyesFor(p, "walker_" + ids[k], p?.Roles?.FirstOrDefault() ?? "settler", null));
                        group.Add((ids[k], w, w.Animator.GetComponent<ArmClearance>()));
                    }
                    // (the whole ten before the camera: the clearance reads the drawn skin of whoever is near it)
                    cam.transform.position = new Vector3(0f, 9f, 16f); cam.transform.LookAt(new Vector3(0f, 0.5f, 0f)); cam.fieldOfView = 60f;
                    yield return Frames(40);
                    foreach (var g in group) Assert.That(g.C != null && g.C.Ready, Is.True, g.Id + ": the clearance reads the body");
                    foreach (var sit in sits)
                    {
                        foreach (var g in group) g.W.Sit(sit, g.W.transform.position, 0f);
                        yield return Frames(75);
                        // (both arms from the sit's own beginning, frame for frame: read one after the other the clip had moved on between them, and the hands' own gestures were what the first run
                        // measured, 65 cm for everybody on the ground, 2026-12-26)
                        Again(group, sit); yield return Frames(45);
                        var a = group.Select(_ => new Reading()).ToList(); yield return Read(group, a);
                        Pictures(cam, group, sit, a, "A");
                        cam.transform.position = new Vector3(0f, 9f, 16f); cam.transform.LookAt(new Vector3(0f, 0.5f, 0f)); cam.fieldOfView = 60f;
                        foreach (var arm in new[] { "N", "NM" })
                        {
                            ArmClearance.PickWay = arm == "NM" ? 3 : 0;
                            foreach (var g in group) { g.C.enabled = false; g.C.enabled = true; }
                            Again(group, sit); yield return Frames(45);
                            var n = group.Select(_ => new Reading()).ToList(); yield return Read(group, n);
                            Pictures(cam, group, sit, a, arm);
                            cam.transform.position = new Vector3(0f, 9f, 16f); cam.transform.LookAt(new Vector3(0f, 0.5f, 0f)); cam.fieldOfView = 60f;
                            for (var k = 0; k < group.Count; k++)
                            {
                                _lines.Add(string.Format(CultureInfo.InvariantCulture, "{0},{1},{12},{2:0.00},{3:0.00},{4},{5},{6:0.0},{7:0.0},{8:0.0},{9:0.0},{10:0.00},{11:0.00}", group[k].Id, sit, a[k].Deep * 100f, n[k].Deep * 100f,
                                    a[k].Where.Replace(',', ';'), n[k].Where.Replace(',', ';'), Gone(a[k], n[k], 0), Gone(a[k], n[k], 1), Gone(a[k], n[k], 2), Gone(a[k], n[k], 3), a[k].Fast * 100f, n[k].Fast * 100f, arm));
                                // (whose joints step further than today, frame by frame, both ways)
                                if (n[k].Fast > a[k].Fast + 0.01f) { Trace(group[k].Id, sit, "A", a[k]); Trace(group[k].Id, sit, arm, n[k]); }
                            }
                        }
                        ArmClearance.PickWay = 0;
                        foreach (var g in group) g.C.enabled = false;
                        foreach (var g in group) g.W.Stand();
                        yield return Frames(50);
                    }
                    foreach (var g in group) Object.Destroy(g.W.gameObject);
                    yield return Frames(3);
                    var dir = Path.Combine("test-results", "seatpick"); Directory.CreateDirectory(dir);
                    File.WriteAllLines(Path.Combine(dir, "seat.csv"), _lines); File.WriteAllLines(Path.Combine(dir, "seat_frames.csv"), _frames);
                }
            }
            finally { ArmClearance.PickWay = 0; Time.captureDeltaTime = was; mesh.Remove(); Object.Destroy(root); }
            Debug.Log($"[seat] {_lines.Count - 1} lines");
            Assert.That(_lines.Count - 1, Is.EqualTo(ids.Count * sits.Count * 2), "a line for everybody in every sit, each way");
#else
            yield break;
#endif
        }

        private sealed class Reading { public float Deep, Fast; public string Where = ""; public readonly Vector3[] At = new Vector3[4]; public Vector3[] Last; public int N; public readonly List<Vector3[]> All = new(); }

        private void Trace(string who, string sit, string arm, Reading r)
        {
            for (var f = 0; f < r.All.Count; f++) _frames.Add(who + "," + sit + "," + arm + "," + f + "," + string.Join(",", r.All[f].Select(v => string.Format(CultureInfo.InvariantCulture, "{0:0.0000},{1:0.0000},{2:0.0000}", v.x, v.y, v.z))));
        }

        /// <summary>How far a joint has gone between the two, on the average over the loop (cm; left and right wrist, left and right elbow).</summary>
        private static float Gone(Reading a, Reading b, int j) => (a.At[j] / Mathf.Max(1, a.N) - b.At[j] / Mathf.Max(1, b.N)).magnitude * 100f;

        private static void Again(List<(string Id, Walker W, ArmClearance C)> group, string sit)
        {
            foreach (var g in group)
            {
                if (g.W.Animator.TryGetComponent<Ambient>(out var idle)) idle.enabled = false;   // (its gestures come by a clock of their own)
                for (var l = 1; l < g.W.Animator.layerCount; l++) if (g.W.Animator.GetLayerName(l) == Ambient.GestureLayer) g.W.Animator.SetLayerWeight(l, 0f);
                g.W.Animator.Play(sit, 0, 0f);
            }
        }

        private static IEnumerator Frames(int n) { for (var i = 0; i < n; i++) yield return null; }

        /// <summary>Two seconds of the sit: the deepest any arm is in its body, where the joints are and their fastest step in a frame.</summary>
        private static IEnumerator Read(List<(string Id, Walker W, ArmClearance C)> group, List<Reading> r)
        {
            var bones = new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm };
            for (var f = 0; f < 120; f++)
            {
                yield return null;
                for (var k = 0; k < group.Count; k++)
                {
                    var (_, w, c) = group[k]; var o = r[k];
                    if (f % 4 == 0) { var d = c.Depth(); if (d > o.Deep) { o.Deep = d; o.Where = c.DepthWhere; } }
                    var inv = w.transform.worldToLocalMatrix; var now = bones.Select(b => inv.MultiplyPoint3x4(w.Animator.GetBoneTransform(b).position)).ToArray();
                    for (var j = 0; j < 4; j++) { o.At[j] += now[j]; if (o.Last != null) o.Fast = Mathf.Max(o.Fast, (now[j] - o.Last[j]).magnitude); }
                    o.Last = now; o.N++; o.All.Add(now);
                }
            }
        }

        /// <summary>Whoever's arm was more than 2 cm in, from the front above and from the side, at both arms.</summary>
        private static void Pictures(Camera cam, List<(string Id, Walker W, ArmClearance C)> group, string sit, List<Reading> a, string arm)
        {
            var worst = Enumerable.Range(0, group.Count).Where(k => a[k].Deep > 0.012f).OrderByDescending(k => a[k].Deep).Take(sit == "sit_ground" ? 1 : 3);
            foreach (var k in worst)
            {
                var hips = group[k].W.Animator.GetBoneTransform(HumanBodyBones.Hips).position; var t = group[k].W.transform;
                cam.fieldOfView = 24f;
                foreach (var (side, view) in new[] { ("front", new Vector3(0.6f, 1.6f, 2.6f)), ("side", new Vector3(-2.6f, 1.2f, 1.2f)) })
                {
                    cam.transform.position = hips + t.rotation * view; cam.transform.LookAt(hips + Vector3.up * 0.15f);
                    PlacesPlayTests.Shot(cam, $"seat_{group[k].Id}_{sit}_{side}_{arm}", 640, 640);
                }
            }
        }
    }
}
