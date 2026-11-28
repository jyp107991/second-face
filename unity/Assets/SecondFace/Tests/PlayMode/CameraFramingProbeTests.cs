using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Game;
using SecondFace.Game.Play;
using UnityEngine;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>TEMP (relaunch 17, never committed; ruled 2026-11-28 ~18:50Z): v3 of relaunch 16's framing probe, like for like: a fixed
    /// hour, the conversation's partner chosen by id (the first by ordinal of those standing with a conversation) and both warped to fixed
    /// places and facings (the partner held), the fight from the walker's same fixed place; per followed fighter its own framing (runs
    /// compared by fighter). With the trace of ConversationCamera's lives (TEMP in ConversationCamera.cs: every Begin, End and OnDestroy with
    /// its stack) and, round the fight's start, each frame's conversation state, top screen, fight state and live camera.</summary>
    public class CameraFramingProbeTests
    {
        private static IEnumerator Wait(float s) { var t = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t < s) yield return null; }
        private static float Q(List<float> v, float q) { if (v.Count == 0) return float.NaN; var s = v.OrderBy(x => x).ToList(); return s[Mathf.Clamp(Mathf.CeilToInt(q * s.Count) - 1, 0, s.Count - 1)]; }
        private static string D(string what, List<float> v, string unit = "") => $"{what} p50 {Q(v, 0.5f):0.0000}{unit} p98 {Q(v, 0.98f):0.0000}{unit} max {(v.Count > 0 ? v.Max() : float.NaN):0.0000}{unit} (n {v.Count})";

        [UnityTearDown]
        public IEnumerator TearDown() { ConversationCamera.TraceTemp = null; yield return BootTests.Clear(); }

        [UnityTest, Timeout(1800000)]
        public IEnumerator TheCameraFramesAConversationAndAFight()
        {
            LogAssert.ignoreFailingMessages = true;
            Bootstrap boot = null;
            yield return BootTests.Boot(b => boot = b);
            var walk = boot.Walkabout;
            ConversationCamera.TraceTemp = new List<string>();
            // a fixed hour (the town's people where their routine has them then), before the town is looked at
            if (walk.Stage != null && walk.Stage.Clock != null) walk.Stage.Clock.Minutes = SecondFace.Core.State.Clock.StartMinutes + 60;
            walk.Settle();
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            // the walker at a fixed place: where the boot set them down, facing +x
            var home = walk.Walker.transform.position;
            void Put(Transform t, UnityEngine.AI.NavMeshAgent ag, Vector3 at, Vector3 facing)
            {
                if (UnityEngine.AI.NavMesh.SamplePosition(at, out var hh, 2f, UnityEngine.AI.NavMesh.AllAreas)) at = hh.position;
                if (ag != null && ag.enabled && ag.isOnNavMesh) { ag.ResetPath(); ag.Warp(at); } else t.position = at;
                t.rotation = Quaternion.LookRotation(facing, Vector3.up);
            }
            Put(walk.Walker.transform, walk.Walker.Agent, home, Vector3.right);
            var cam = boot.Stage.Camera;
            var lines = new List<string>();
            // the conversation: the nearest of the townsfolk with one in the content
            walk.Rig.Recentre(); walk.Rig.Snap();
            var speaker = Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None)
                .Where(i => Registry.Npcs.TryGetValue(i.Id, out var n) && !string.IsNullOrEmpty(n.Dialogue))
                .OrderBy(i => i.Id, System.StringComparer.Ordinal).FirstOrDefault();
            Assert.That(speaker, Is.Not.Null, "one with a conversation");
            // (both at fixed places: the partner 1.6 m in front of the walker, facing them, held there)
            var tp = speaker.GetComponent<Townsperson>();
            if (tp != null) tp.Held = true;
            Put(speaker.transform, tp != null ? tp.Agent : null, walk.Walker.transform.position + Vector3.right * 1.6f, Vector3.left);
            Put(walk.Walker.transform, walk.Walker.Agent, home, Vector3.right);
            lines.Add($"the partner: {speaker.Id} (by ordinal id); the walker at {home.x:0.00}, {home.z:0.00} (Unity)");
            yield return Wait(1f);
            lines.Add($"the conversation's pair {Vector3.Distance(walk.Walker.transform.position, speaker.transform.position):0.00} m apart");
            Assert.That(walk.OpenConversation(speaker), Is.True, "it opens");
            yield return null;
            var shots = Object.FindAnyObjectByType<ConversationCamera>();
            Assert.That(shots, Is.Not.Null, "the conversation's camera");
            var px = new List<float>(); var ox = new List<float>(); var py = new List<float>(); var oy = new List<float>(); var mid = new List<float>(); var stepC = new List<float>();
            var lastPos = cam.transform.position;
            string settled = "";
            for (var f = 0; f < 240; f++)
            {
                yield return null;
                if (shots == null) break;
                var vp = cam.WorldToViewportPoint(ConversationCamera.Head(walk.Walker.transform));
                var vo = cam.WorldToViewportPoint(ConversationCamera.Head(speaker.transform));
                var vm = cam.WorldToViewportPoint(shots.Subject);
                if (f >= 120) { px.Add(vp.x); py.Add(vp.y); ox.Add(vo.x); oy.Add(vo.y); mid.Add(Mathf.Abs(vm.x - shots.Frame * 0.5f)); }
                stepC.Add((cam.transform.position - lastPos).magnitude); lastPos = cam.transform.position;
                var pitch = Vector3.Angle(Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up), cam.transform.forward);
                if (f == 239) settled = $"settled: the player's head ({vp.x:0.0000}, {vp.y:0.0000}), {speaker.Title}'s ({vo.x:0.0000}, {vo.y:0.0000}), the middle {vm.x:0.0000} (the free part's middle {shots.Frame * 0.5f:0.000}), pitch {pitch:0.00}°, {Vector3.Distance(cam.transform.position, shots.Subject):0.000} m off the pair";
            }
            lines.Add($"conversation with {speaker.Title}: {settled}");
            lines.Add("  frames 120-239: " + D("the player's head x", px) + "; " + D("y", py));
            lines.Add("  frames 120-239: " + D($"{speaker.Title}'s head x", ox) + "; " + D("y", oy));
            lines.Add("  " + D("the middle off the free part's middle", mid) + "; " + D("the camera's step a frame", stepC, " m"));
            boot.UI.CloseAll();
            yield return Wait(ConversationCamera.Blend + 0.6f);
            // (the tests do not reference Cinemachine: its brain and cameras read by reflection)
            var brain = cam.GetComponents<MonoBehaviour>().FirstOrDefault(m => m != null && m.GetType().Name == "CinemachineBrain");
            string Live() { var v = brain != null ? brain.GetType().GetProperty("ActiveVirtualCamera")?.GetValue(brain) : null; return v != null ? (string)v.GetType().GetProperty("Name")?.GetValue(v) : "-"; }
            var rigCam = typeof(OrbitRig).GetProperty("Virtual")?.GetValue(walk.Rig) as Component;
            lines.Add($"after the conversation: its camera {(Object.FindAnyObjectByType<ConversationCamera>() != null ? "STILL THERE" : "gone")}; the brain on {brain != null && brain.enabled}, live {Live()}, the rig's {(rigCam != null ? rigCam.name : "-")}");
            // the fight: the tribute raiders, the player's turn played by the AI
            var g = walk.Game;
            foreach (var id in new[] { "npc_rd_t1", "npc_rd_t2", "npc_rd_t3", "npc_rd_t4" }) g.Npcs[id] = new SecondFace.Core.State.NpcSave { Hp = 1 };
            Put(walk.Walker.transform, walk.Walker.Agent, home, Vector3.right);
            if (tp != null) tp.Held = false;
            g.SetFlag("tribute_day", true);
            walk.Settle();
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 60f && !walk.People.StandingPeople.Any(p => p != null && p.Def != null && p.Def.Id == "npc_rd_t1")) { PartyTests.Quiet(walk); yield return null; }
            yield return Wait(3f);
            PartyTests.Quiet(walk);
            g.SetFlag("tribute_fight", true);
            walk.Settle();
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 30f && !walk.Combat.Active) { PartyTests.Quiet(walk); if (!walk.Busy) walk.Combat.Check(true); yield return Wait(0.5f); }
            Assert.That(walk.Combat.Active, Is.True, "the fight began");
            var off = new List<float>(); var stepV = new List<float>(); var framedOut = 0; var framedFrames = 0; var pitches = new List<float>();
            var notRig = 0; var focusOff = new List<float>(); var camToFol = new List<float>(); var firstFrames = new List<string>();
            Vector3? lastVp = null; Transform lastF = null;
            var firstLog = new List<string>(); var byFol = new Dictionary<string, (List<float> Off, int[] N)>();
            var running = true;
            IEnumerator Play() { while (walk.Combat.Active && running) { if (walk.Combat.PlayersTurn) yield return walk.Combat.PlayerTurnByAi(); yield return null; } }
            var co = walk.StartCoroutine(Play());
            for (var f = 0; f < 1500 && walk.Combat.Active; f++)
            {
                yield return null;
                var dir = walk.Combat.CameraDirector;
                if (dir == null) continue;
                pitches.Add(Vector3.Angle(Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up), cam.transform.forward));
                var fol = dir.Following;
                if (dir.Framing) framedFrames++;
                var live = Live();
                if (rigCam == null || live != rigCam.name) notRig++;
                if (fol != null && walk.Rig.Focus is { } fc) focusOff.Add(new Vector2(fc.x - fol.position.x, fc.z - fol.position.z).magnitude);
                if (fol != null) camToFol.Add(Vector3.Distance(cam.transform.position, fol.position));
                if (firstFrames.Count < 6 && fol != null) { var v0 = cam.WorldToViewportPoint(fol.position + Vector3.up); firstFrames.Add($"f{f}: live {live}, rig target {(walk.Rig.Target != null ? walk.Rig.Target.position.ToString("F2") : "-")}, focus {walk.Rig.Focus?.ToString("F2")}, followed {fol.name} at {fol.position.ToString("F2")}, the camera at {cam.transform.position.ToString("F2")}, the followed on the screen {v0.ToString("F3")}"); }
                if (f < 30) firstLog.Add($"f{f}: conversation {(walk.Conversation != null && walk.Conversation.IsOpen ? "OPEN" : "closed")}, top {(SecondFace.Game.UI.UIService.Instance?.Top != null ? SecondFace.Game.UI.UIService.Instance.Top.GetType().Name : "-")}, fight {walk.Combat.Active}, players' turn {walk.Combat.PlayersTurn}, live {live}, conversation cameras {Object.FindObjectsByType<ConversationCamera>(FindObjectsSortMode.None).Length}");
                if (fol == null) { lastVp = null; continue; }
                var vp = cam.WorldToViewportPoint(fol.position + Vector3.up * 1.0f);
                if (vp.z <= 0f || vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f) framedOut++;
                off.Add(new Vector2(vp.x - 0.5f, vp.y - 0.5f).magnitude);
                if (!byFol.TryGetValue(fol.name, out var bf)) byFol[fol.name] = bf = (new List<float>(), new int[2]);
                bf.Off.Add(new Vector2(vp.x - 0.5f, vp.y - 0.5f).magnitude); bf.N[0]++; if (vp.z <= 0f || vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f) bf.N[1]++;
                if (lastVp.HasValue && lastF == fol) stepV.Add(new Vector2(vp.x - lastVp.Value.x, vp.y - lastVp.Value.y).magnitude);
                lastVp = vp; lastF = fol;
            }
            running = false;
            lines.Add($"the fight: {off.Count} frames following someone, {framedFrames} framing a shot, {framedOut} with the followed off the screen");
            lines.Add("  " + D("the followed's chest off the screen's middle", off) + "; " + D("its step on the screen a frame", stepV));
            lines.Add("  " + D("the camera's pitch", pitches, "°"));
            lines.Add($"  frames the live camera was not the rig's {notRig}; " + D("the rig's focus off the followed", focusOff, " m") + "; " + D("the camera off the followed", camToFol, " m"));
            foreach (var l in firstFrames) lines.Add("  " + l);
            foreach (var kv in byFol.OrderBy(k => k.Key, System.StringComparer.Ordinal)) lines.Add($"  followed {kv.Key}: {kv.Value.N[0]} frames, {kv.Value.N[1]} off the screen; " + D("off the middle", kv.Value.Off));
            lines.Add("the fight's first 30 frames:"); foreach (var l in firstLog) lines.Add("  " + l);
            if (walk.Combat.Active && walk.Combat.Battle != null) walk.Combat.Battle.Standoff();
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 120f && walk.Combat.Active) { if (walk.Combat.PlayersTurn) yield return walk.Combat.PlayerTurnByAi(); yield return null; }
            lines.Add("ConversationCamera's lives (TEMP trace):"); foreach (var l in ConversationCamera.TraceTemp) lines.Add("  " + l.Replace("\n", "\n    "));
            ConversationCamera.TraceTemp = null;
            Debug.Log("CAMERA FRAMING\n" + string.Join("\n", lines));
            System.IO.File.WriteAllLines(System.IO.Path.Combine(Application.dataPath, "..", "test-results", "camera_framing.txt"), lines);
        }
    }
}
