using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SecondFace.Game.Fighting;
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
    /// <summary>TEMP (seat pick 4, docs/qa/picks/seat4.txt; pick branch only): everybody of the cast in the two sits the game gives them (a woman the chair's, a man the stool's, Walkabout; both the ground's), with the seat's own turns (SeatTurn: the game's table, which seat picks 1 to 3 never gave them), first as the game has them (A: the
    /// arms' clearance off while seated), then with it on (NM), then on and the hands let down onto the thighs they hang over (H, SeatHands), over the same frames of the same sit. seat.csv: a line a
    /// person, sit and arm; seat_frames.csv: the wrists and elbows, every frame, of whoever steps further. The deepest and the highest hanging, pictured each way.</summary>
    public class SeatPickTests : IPrebuildSetup
    {
        public void Setup()
        {
#if UNITY_EDITOR
            EditorApplication.ExecuteMenuItem("Second Face/Build locomotion controller");
#endif
        }

        private const int Ten = 10;
        private readonly List<string> _lines = new() { "person,sit,arm,deepA,deep,whereA,where,movedL,movedR,elbowL,elbowR,fastA,fast,hangAL,hangAR,hangL,hangR,levelL,levelR" };
        private readonly List<string> _frames = new() { "person,sit,arm,frame,lwx,lwy,lwz,rwx,rwy,rwz,lex,ley,lez,rex,rey,rez" };
        private readonly Dictionary<(string, string), byte[]> _shots = new();

        [UnityTest, Timeout(14400000)]
        public IEnumerator EverybodySits()
        {
#if UNITY_EDITOR
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>("Assets/SecondFace/People/Locomotion.controller");
            var set = AssetDatabase.LoadAssetAtPath<CombatSet>("Assets/SecondFace/Combat/CombatSet.asset");
            Assert.That(cat != null && controller != null && set != null, Is.True, "the cast, the locomotion and the fight's set are built");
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
                    var group = new List<(string Id, Walker W, ArmClearance C)>(); var lay = new List<SeatHands>();
                    for (var k = at; k < Mathf.Min(ids.Count, at + Ten); k++)
                    {
                        var p = SecondFace.Core.Npc.RbPeople.Of(ids[k]);
                        var w = Walker.Create(cat.Get(ids[k]), controller, new Vector3((k - at - 4.5f) * 1.8f, 0f, 0f), 0f, p?.Male ?? ids[k].Contains("Male"));
                        w.transform.SetParent(root.transform, true);
                        w.Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                        RbDress.Apply(w.gameObject, SecondFace.Core.Npc.RbPeople.DyesFor(p, "walker_" + ids[k], p?.Roles?.FirstOrDefault() ?? "settler", null));
                        group.Add((ids[k], w, w.Animator.GetComponent<ArmClearance>())); var sh = w.Animator.gameObject.AddComponent<SeatHands>(); sh.enabled = false; lay.Add(sh);
                        var turn = w.Animator.GetComponent<SeatTurn>(); Assert.That(turn, Is.Not.Null, ids[k] + ": the walker's body turns its sits"); turn.Set = set;   // (Bootstrap gives the game's people it, CombatViews.Install)
                    }
                    // (the whole ten before the camera: the clearance reads the drawn skin of whoever is near it)
                    cam.transform.position = new Vector3(0f, 9f, 16f); cam.transform.LookAt(new Vector3(0f, 0.5f, 0f)); cam.fieldOfView = 60f;
                    yield return Frames(40);
                    foreach (var g in group) Assert.That(g.C != null && g.C.Ready, Is.True, g.Id + ": the clearance reads the body");
                    foreach (var round in new[] { "seat", "ground" })
                    {
                        // (Walkabout: a chair's sit is a woman's capture, a man takes the stool's)
                        var sit = group.Select(g => round == "ground" ? "sit_ground" : Pace.Female(g.W.Animator) ? "sit" : "sit_stool").ToArray();
                        for (var k = 0; k < group.Count; k++) group[k].W.Sit(sit[k], group[k].W.transform.position, 0f);
                        yield return Frames(75);
                        for (var k = 0; k < group.Count; k++) { var turn = group[k].W.Animator.GetComponent<SeatTurn>(); Assert.That(turn.TurnAngle > 0.001f || turn.TurnShift.magnitude > 1e-5f, Is.True, group[k].Id + " " + sit[k] + ": the seat's turn is on"); }
                        // (both arms from the sit's own beginning, frame for frame: read one after the other the clip had moved on between them, and the hands' own gestures were what the first run
                        // measured, 65 cm for everybody on the ground, 2026-12-26)
                        Again(group, sit); yield return Frames(45);
                        var a = group.Select(_ => new Reading()).ToList(); yield return Read(group, a);
                        Pictures(cam, group, sit, a, "A");
                        cam.transform.position = new Vector3(0f, 9f, 16f); cam.transform.LookAt(new Vector3(0f, 0.5f, 0f)); cam.fieldOfView = 60f;
                        foreach (var arm in new[] { "NM", "H" })
                        {
                            foreach (var g in group) { g.C.enabled = false; g.C.enabled = true; }
                            foreach (var h in lay) { h.enabled = false; if (arm == "H") { h.Bind(); h.enabled = true; } }
                            // (from the beginning once to settle the hands, then again to be read: over the same frames as A)
                            Again(group, sit); yield return Frames(90); Again(group, sit); yield return Frames(45);
                            var n = group.Select(_ => new Reading()).ToList(); yield return Read(group, n);
                            Pictures(cam, group, sit, a, arm);
                            cam.transform.position = new Vector3(0f, 9f, 16f); cam.transform.LookAt(new Vector3(0f, 0.5f, 0f)); cam.fieldOfView = 60f;
                            for (var k = 0; k < group.Count; k++)
                            {
                                _lines.Add(string.Format(CultureInfo.InvariantCulture, "{0},{1},{12},{2:0.00},{3:0.00},{4},{5},{6:0.0},{7:0.0},{8:0.0},{9:0.0},{10:0.00},{11:0.00},{13:0.0},{14:0.0},{15:0.0},{16:0.0},{17:0.0},{18:0.0}", group[k].Id, sit[k], a[k].Deep * 100f, n[k].Deep * 100f,
                                    a[k].Where.Replace(',', ';'), n[k].Where.Replace(',', ';'), Gone(a[k], n[k], 0), Gone(a[k], n[k], 1), Gone(a[k], n[k], 2), Gone(a[k], n[k], 3), a[k].Fast * 100f, n[k].Fast * 100f, arm,
                                    a[k].Hang(0), a[k].Hang(1), n[k].Hang(0), n[k].Hang(1), Level(a[k], n[k], 0), Level(a[k], n[k], 1)));
                                // (whose joints step further than today, frame by frame, both ways)
                                if (n[k].Fast > a[k].Fast + 0.01f) { Trace(group[k].Id, sit[k], "A", a[k]); Trace(group[k].Id, sit[k], arm, n[k]); }
                            }
                        }
                        foreach (var h in lay) h.enabled = false;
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
            finally { Time.captureDeltaTime = was; mesh.Remove(); Object.Destroy(root); }
            Debug.Log($"[seat] {_lines.Count - 1} lines");
            Assert.That(_lines.Count - 1, Is.EqualTo(ids.Count * 2 * 2), "a line for everybody in every sit, each way");
#else
            yield break;
#endif
        }

        private sealed class Reading { public float Deep, Fast; public string Where = ""; public readonly Vector3[] At = new Vector3[4]; public Vector3[] Last; public int N; public readonly List<Vector3[]> All = new();
            /// <summary>How far each hand hung over a thigh, reading by reading (cm); none under most of it: not counted.</summary>
            public readonly List<float>[] Hangs = { new(), new() };
            /// <summary>The middle reading; -1: the hand is over no thigh in half of them or more.</summary>
            public float Hang(int s) { var h = Hangs[s]; if (h.Count * 2 <= Readings) return -1f; h.Sort(); return Mathf.Max(0f, h[h.Count / 2]); }
            public int Readings; }

        private void Trace(string who, string sit, string arm, Reading r)
        {
            for (var f = 0; f < r.All.Count; f++) _frames.Add(who + "," + sit + "," + arm + "," + f + "," + string.Join(",", r.All[f].Select(v => string.Format(CultureInfo.InvariantCulture, "{0:0.0000},{1:0.0000},{2:0.0000}", v.x, v.y, v.z))));
        }

        /// <summary>How far a joint has gone between the two, on the average over the loop (cm; left and right wrist, left and right elbow).</summary>
        private static float Gone(Reading a, Reading b, int j) => (a.At[j] / Mathf.Max(1, a.N) - b.At[j] / Mathf.Max(1, b.N)).magnitude * 100f;

        private static float Level(Reading a, Reading b, int j) { var d = a.At[j] / Mathf.Max(1, a.N) - b.At[j] / Mathf.Max(1, b.N); d.y = 0f; return d.magnitude * 100f; }

        /// <summary>How far a hand hangs over the thigh under it, by the skin as it was drawn this frame (cm): the least height of its points over the skin's nearest point of a thigh's upper side within 3 cm of them on the level; null: under less than half of it
        /// there is a thigh. Reckoned for itself, not by the rule on trial.</summary>
        private static float? Hanging(BodySkin skin, BodySkin.Part hand)
        {
            int from = skin.Begin(BodySkin.Part.ThighL), to = skin.End(BodySkin.Part.ThighR), a = skin.Begin(hand), b = skin.End(hand), over = 0, asked = 0; var least = float.MaxValue;
            for (var i = a; i < b; i += 2)
            {
                asked++; var p = skin.P[i]; var best = 0.0009f; var at = -1;
                for (var j = from; j < to; j++) { if (skin.N[j].y < 0.3f) continue; float dx = skin.P[j].x - p.x, dz = skin.P[j].z - p.z, d = dx * dx + dz * dz; if (d < best) { best = d; at = j; } }
                if (at < 0) continue;
                over++; var n = skin.N[at]; var q = skin.P[at]; least = Mathf.Min(least, p.y - (q.y - (n.x * (p.x - q.x) + n.z * (p.z - q.z)) / n.y));
            }
            return over * 2 > asked ? least * 100f : (float?)null;
        }

        private static void Again(List<(string Id, Walker W, ArmClearance C)> group, string[] sit)
        {
            for (var k = 0; k < group.Count; k++)
            {
                var g = group[k];
                if (g.W.Animator.TryGetComponent<Ambient>(out var idle)) idle.enabled = false;   // (its gestures come by a clock of their own)
                for (var l = 1; l < g.W.Animator.layerCount; l++) if (g.W.Animator.GetLayerName(l) == Ambient.GestureLayer) g.W.Animator.SetLayerWeight(l, 0f);
                g.W.Animator.Play(sit[k], 0, 0f);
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
                    if (f % 4 == 0) { var d = c.Depth(); if (d > o.Deep) { o.Deep = d; o.Where = c.DepthWhere; }
                        if (f % 20 == 0 && c.TryGetComponent<BodySkin>(out var skin) && skin.Ready) { o.Readings++; for (var s = 0; s < 2; s++) if (Hanging(skin, s == 0 ? BodySkin.Part.HandL : BodySkin.Part.HandR) is { } h) o.Hangs[s].Add(h); } }
                    var inv = w.transform.worldToLocalMatrix; var now = bones.Select(b => inv.MultiplyPoint3x4(w.Animator.GetBoneTransform(b).position)).ToArray();
                    for (var j = 0; j < 4; j++) { o.At[j] += now[j]; if (o.Last != null) o.Fast = Mathf.Max(o.Fast, (now[j] - o.Last[j]).magnitude); }
                    o.Last = now; o.N++; o.All.Add(now);
                }
            }
        }

        /// <summary>Whoever's arm was more than 1.2 cm in, whose hand hung highest, and the seven women whose legs stood wrong without the seat's turns; from the front above and from the side.</summary>
        private static readonly string[] Seven = { "Business_Female_03", "Female_Adult_02", "Female_Adult_15", "Medical_Female_03", "Sports_Female_02", "rel_FA06k", "rel_FA10k" };
        private static void Pictures(Camera cam, List<(string Id, Walker W, ArmClearance C)> group, string[] sit, List<Reading> a, string arm)
        {
            var ground = sit[0] == "sit_ground"; float High(int k) => Mathf.Max(a[k].Hang(0), a[k].Hang(1));
            var worst = Enumerable.Range(0, group.Count).Where(k => a[k].Deep > 0.012f).OrderByDescending(k => a[k].Deep).Take(ground ? 0 : 2)
                .Concat(Enumerable.Range(0, group.Count).Where(k => !ground && High(k) > 1.5f).OrderByDescending(High).Take(3))
                .Concat(Enumerable.Range(0, group.Count).Where(k => (!ground || arm == "A") && System.Array.IndexOf(Seven, group[k].Id) >= 0)).Distinct();
            foreach (var k in worst)
            {
                var hips = group[k].W.Animator.GetBoneTransform(HumanBodyBones.Hips).position; var t = group[k].W.transform;
                cam.fieldOfView = 24f;
                foreach (var (side, view) in new[] { ("front", new Vector3(0.6f, 1.6f, 2.6f)), ("side", new Vector3(-2.6f, 1.2f, 1.2f)) })
                {
                    cam.transform.position = hips + t.rotation * view; cam.transform.LookAt(hips + Vector3.up * 0.15f);
                    PlacesPlayTests.Shot(cam, $"seat_{group[k].Id}_{sit[k]}_{side}_{arm}", 640, 640);
                }
            }
        }
    }
}
