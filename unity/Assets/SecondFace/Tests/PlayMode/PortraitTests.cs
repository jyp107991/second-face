using System.Collections;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Combat;
using SecondFace.Core.Content;
using SecondFace.Game;
using SecondFace.Game.People;
using SecondFace.Game.Play;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SecondFace.Tests
{
    /// <summary>
    /// Every speaker's portrait shows their face (play-ch1 T41: a townsperson's showed her jacket). For each person standing
    /// in Knock, the portrait is made as a conversation makes it, and the face (13 cm under the top of the skull as the body is
    /// drawn, found from the baked skinned mesh, independent of the head bone the portrait aims by) must fall in the middle
    /// of the studio camera's view. Logs both heights for every person; captures portraits_knock.png.
    /// </summary>
    public class PortraitTests
    {
        private static IEnumerator Wait(float seconds) { var t = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t < seconds) yield return null; }

        [UnityTest, Timeout(600000)]
        public IEnumerator EverySpeakersPortraitShowsTheirFace()
        {
            Bootstrap boot = null;
            yield return KnockTests.NewGame(b => boot = b);
            yield return Wait(2f);
            var walk = boot.Walkabout;
            var people = walk.People.StandingPeople.Where(p => p.GetComponentInChildren<Animator>() != null).Take(10).ToList();
            Assert.That(people.Count, Is.GreaterThanOrEqualTo(3), "people stand in Knock");
            var bad = new System.Collections.Generic.List<string>();
            var shots = new System.Collections.Generic.List<Texture2D>();
            foreach (var p in people)
            {
                Portraits.Forget(p.gameObject);
                var rt = Portraits.Of(p.gameObject);
                Assert.That(rt, Is.Not.Null, p.name);
                // (drawn in the next frame's step after the passes, O3)
                var asked = Time.frameCount;
                while (!Portraits.Ready(rt) && Time.frameCount - asked < 5) yield return null;
                Assert.That(Portraits.Ready(rt), Is.True, $"{p.name}: drawn the frame after it was asked");
                Assert.That(Portraits.DrawnAt(rt), Is.EqualTo(asked + 1), $"{p.name}: drawn the frame after it was asked");
                var cam = Studio.Camera;
                var top = Top(p.gameObject);
                var anim = p.GetComponentInChildren<Animator>();
                var head = anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
                var root = p.transform.position.y;
                Debug.Log($"PortraitTests: {p.Def?.Id ?? p.name}: head bone {(head != null ? head.position.y - root : -1):0.00} m, skull top {(top ?? root) - root:0.00} m, camera at {cam.transform.position.y - root:0.00} m, culling {anim.cullingMode}, visible {p.GetComponentsInChildren<Renderer>().Any(r => r.isVisible)}");
                // (the eyes in the picture's middle, however the head is held; the skull's top too where the head is up and no hand is over it)
                var eyes = Portraits.BetweenTheEyes(p.gameObject);
                if (eyes is { } e)
                {
                    var v = cam.WorldToViewportPoint(e);
                    if (v.z <= 0 || v.x < 0.3f || v.x > 0.7f || v.y < 0.4f || v.y > 0.7f) bad.Add($"{p.Def?.Id ?? p.name}: the eyes at ({v.x:0.00}, {v.y:0.00}) of the portrait");
                }
                var plain = eyes is not { } y || top != null && Mathf.Abs(top.Value - 0.12f - y.y) < 0.03f;
                if (top != null && plain)
                {
                    var face = new Vector3(head != null ? head.position.x : p.transform.position.x, top.Value - 0.13f, head != null ? head.position.z : p.transform.position.z);
                    var v = cam.WorldToViewportPoint(face);
                    if (v.z <= 0 || v.x < 0.3f || v.x > 0.7f || v.y < 0.3f || v.y > 0.75f) bad.Add($"{p.Def?.Id ?? p.name}: the face at ({v.x:0.00}, {v.y:0.00}) of the portrait");
                }
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
                RenderTexture.active = prev;
                shots.Add(tex);
                yield return null;
            }
            // a sheet of them, for the review
            var size = shots[0].width;
            var sheet = new Texture2D(size * shots.Count, size, TextureFormat.RGB24, false);
            for (var i = 0; i < shots.Count; i++) sheet.SetPixels(i * size, 0, size, size, shots[i].GetPixels());
            sheet.Apply();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(ScreenshotTests.OutDir(), "portraits_knock.png"), sheet.EncodeToPNG());
            Assert.That(bad, Is.Empty, "portraits that miss the face:\n" + string.Join("\n", bad));
        }

        /// <summary>A named person put away and brought again is spoken to before they are dressed: their page shows them as last seen, not the letter
        /// of their name (two talks of the first hour, 2026-12-26).</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator APersonBroughtAgainIsShownAsLastSeen()
        {
            Bootstrap boot = null;
            yield return KnockTests.NewGame(b => boot = b);
            yield return Wait(2f);
            var walk = boot.Walkabout;
            var who = walk.People.StandingPeople.First(p => p.Def != null && Registry.Npcs.ContainsKey(p.Def.Id) && p.GetComponentInChildren<Animator>() != null);
            var id = who.Id;
            var rt = FacePictures.Of(who.gameObject);
            for (var from = Time.frameCount; !Portraits.Ready(rt) && Time.frameCount - from < 5;) yield return null;
            Assert.That(Portraits.Ready(rt), Is.True, "their picture is drawn");
            walk.People.Begin(walk.Game);
            yield return null;
            Townsperson again = null;
            for (var t = Time.realtimeSinceStartup; again == null && Time.realtimeSinceStartup - t < 30f; again = walk.People.Of(id)) yield return null;
            Assert.That(again, Is.Not.Null.And.Not.SameAs(who), "brought again");
            var last = FacePictures.Last(again.gameObject);
            Assert.That(last, Is.Not.Null, "as they were last seen");
            Assert.That(last.width, Is.EqualTo(Portraits.Size));
        }

        /// <summary>Somebody whose body is not there yet has no picture drawn of them, and has one once it is (a fighter's card stayed blank for
        /// the whole fight, 2026-12-27).</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator NobodyIsDrawnBeforeTheyAreDressed()
        {
            Bootstrap boot = null;
            yield return KnockTests.NewGame(b => boot = b);
            yield return Wait(2f);
            var who = boot.Walkabout.People.StandingPeople.First(p => p.Def != null && p.GetComponentInChildren<Animator>() != null);
            var stand = new GameObject("not dressed yet");
            try
            {
                Assert.That(FacePictures.Of(stand), Is.Null, "nothing to draw yet");
                Assert.That(stand.TryGetComponent<FacePictures>(out _), Is.False, "and nothing kept of it");
                var body = Object.Instantiate(who.GetComponentInChildren<Animator>().gameObject, stand.transform);
                body.transform.localPosition = Vector3.zero;
                var rt = FacePictures.Of(stand);
                Assert.That(rt, Is.Not.Null, "dressed: a picture");
                for (var from = Time.frameCount; !Portraits.Ready(rt) && Time.frameCount - from < 5;) yield return null;
                Assert.That(Portraits.Ready(rt), Is.True, "and drawn");
            }
            finally { Object.Destroy(stand); }
        }

        /// <summary>A hand held over the brow, or a head bowed, does not lead the portrait off the face (the first hour's townspeople,
        /// 2026-12-22: the ground over their heads).</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator AHandOverTheBrowOrABowedHeadKeepsTheFace()
        {
            Bootstrap boot = null;
            yield return KnockTests.NewGame(b => boot = b);
            yield return Wait(2f);
            var p = boot.Walkabout.People.StandingPeople.First(x => x.GetComponentInChildren<Animator>() is { isHuman: true });
            var a = p.GetComponentInChildren<Animator>();
            var bones = BonesHeld.On(a);
            foreach (var pose in new[] { "hand", "bowed" })
            {
                try
                {
                    // (asked first: from then on the Animator writes the bones every frame, so the pose is laid on a fresh one, never on itself)
                    var rt = Portraits.Of(p.gameObject, "test " + pose);
                    bones.Pose = pose;
                    for (var i = 0; i < 5 && !Portraits.Ready(rt); i++) yield return null;
                    Assert.That(Portraits.Ready(rt), Is.True);
                    var v = Studio.Camera.WorldToViewportPoint(bones.Eyes);
                    Debug.Log($"PortraitTests: {pose}: the eyes at ({v.x:0.00}, {v.y:0.00})");
                    Assert.That(v.x, Is.InRange(0.3f, 0.7f), pose);
                    Assert.That(v.y, Is.InRange(0.4f, 0.7f), pose);
                }
                finally { bones.Pose = null; Portraits.Forget(p.gameObject); }
            }
        }

        /// <summary>A portrait asked while its person holds a hand to the chin comes at once, and once more when the hand is down; and what
        /// they carry to fight with is not in it (2026-12-23: a raider thinking, with a white pole behind her).</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator AHandAtTheChinIsWaitedOutAndTheWeaponIsLeftOut()
        {
            Bootstrap boot = null;
            yield return KnockTests.NewGame(b => boot = b);
            yield return Wait(2f);
            var p = boot.Walkabout.People.StandingPeople.First(x => x.GetComponentInChildren<Animator>() is { isHuman: true });
            var a = p.GetComponentInChildren<Animator>();
            var bones = BonesHeld.On(a);
            try
            {
                var rt = Portraits.Of(p.gameObject, "test chin");
                bones.Pose = "chin";
                for (var i = 0; i < 5 && !Portraits.Ready(rt); i++) yield return null;
                Assert.That(Portraits.Ready(rt), Is.True, "at once, hand or no hand");
                Assert.That(bones.Hand, Is.True, "the set-up: a hand at the face");
                var first = Portraits.DrawnAt(rt);
                for (var i = 0; i < 10; i++) yield return null;
                Assert.That(Portraits.DrawnAt(rt), Is.EqualTo(first), "not again while the hand is there");
                Assert.That(a.cullingMode, Is.EqualTo(AnimatorCullingMode.AlwaysAnimate), "their hand is watched, seen or not");
                bones.Pose = null;
                for (var i = 0; i < 30 && Portraits.DrawnAt(rt) == first; i++) yield return null;
                Assert.That(Portraits.DrawnAt(rt), Is.GreaterThan(first), "again with the hand down");
            }
            finally { bones.Pose = null; Portraits.Forget(p.gameObject); }

            var f = SecondFace.Game.Fighting.Fighter.Ensure(a, boot.World.Combat, !SecondFace.Core.Npc.Routine.Male(p.Def.Look), p.transform, "test");
            Assert.That(f, Is.Not.Null, "the set-up: someone who can fight");
            f.Equip(new CombatMotion.Held("rifle_auto", 1, Arms.Rifle), true);
            Assert.That(f.Weapon, Is.Not.Null, "the set-up: a weapon in hand");
            Assert.That(p.GetComponentsInChildren<Renderer>().Any(r => r.transform.IsChildOf(f.Weapon)), Is.True, "the set-up: it is one of the body's own renderers");
            var shown = Portraits.Shown(p.gameObject);
            Assert.That(shown.Any(r => r.transform.IsChildOf(f.Weapon)), Is.False, "the weapon");
            Assert.That(shown.Any(r => r is SkinnedMeshRenderer), Is.True, "and the person");
        }

        /// <summary>Holds a pose on the bones after every pass that corrects them and before the step the portraits are drawn in (held in
        /// that same step it came after the draw whenever the game itself had asked for a portrait first, 2026-12-23).</summary>
        [DefaultExecutionOrder(32000)]
        private sealed class BonesHeld : MonoBehaviour
        {
            public Animator A; public string Pose; public Vector3 Eyes; public bool Hand;
            public static BonesHeld On(Animator a) { var b = a.gameObject.AddComponent<BonesHeld>(); b.A = a; return b; }
            private void LateUpdate()
            {
                var head = A.GetBoneTransform(HumanBodyBones.Head);
                if (Pose == null) return;
                if (Pose == "chin")
                {
                    // the hand under the mouth
                    var h = A.GetBoneTransform(HumanBodyBones.RightHand);
                    var at = (Portraits.BetweenTheEyes(A.gameObject) ?? head.position) + A.transform.forward * 0.05f - Vector3.up * 0.12f;
                    h.position = at;   // (the wrist itself put there: what is tested is the hand's place, not the arm)
                    Hand = Portraits.HandAtTheFace(A.gameObject);
                }
                else if (Pose == "bowed") head.rotation = Quaternion.AngleAxis(45f, A.transform.right) * head.rotation;
                else
                {
                    // the hand straight over the head: the upper arm and the forearm up
                    Transform u = A.GetBoneTransform(HumanBodyBones.RightUpperArm), l = A.GetBoneTransform(HumanBodyBones.RightLowerArm), h = A.GetBoneTransform(HumanBodyBones.RightHand);
                    u.rotation = Quaternion.FromToRotation(l.position - u.position, (Vector3.up * 2f + head.position - u.position).normalized) * u.rotation;
                    l.rotation = Quaternion.FromToRotation(h.position - l.position, (head.position + Vector3.up * 0.4f - l.position).normalized) * l.rotation;
                }
                Eyes = Portraits.BetweenTheEyes(A.gameObject) ?? Eyes;
            }
        }

        /// <summary>Somebody the map places under an id of their own (a second post, a later hour) is spoken to with their face beside the words, not
        /// the letter of their name: 158 of the 640 places people have are such.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator SomebodyPlacedUnderAnotherIdHasTheirFace()
        {
            Bootstrap boot = null;
            yield return KnockTests.NewGame(b => boot = b);
            yield return Wait(2f);
            var walk = boot.Walkabout;
            Townsperson who = null;
            foreach (var p in walk.People.StandingPeople)
                if (p.Def?.Dialogue != null && p.Id == p.Def.Id && Registry.Dialogues.ContainsKey(p.Def.Dialogue) && walk.OpenConversation(p.GetComponent<Interactable>())) { who = p; break; }
            Assert.That(who, Is.Not.Null, "somebody has something to say");
            walk.Conversation.Close();
            yield return null; yield return null;
            var it = who.GetComponent<Interactable>();
            var was = who.Id;
            who.Id = it.Id = was + "_post";   // (as the map would have placed them)
            Assert.That(walk.OpenConversation(it), Is.True, "they speak under it too");
            yield return Wait(0.6f);
            var page = walk.Conversation.Root.Q(null, "sf-dialogue__face");
            Assert.That(page, Is.Not.Null);
            Assert.That(page.resolvedStyle.backgroundImage.renderTexture, Is.Not.Null, "their face is beside what they say");
            walk.Conversation.Close();
            who.Id = it.Id = was;
        }

        /// <summary>The top of the skull as drawn (the largest skinned mesh baked, within 25 cm of the head's line).</summary>
        private static float? Top(GameObject person)
        {
            var body = person.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.sharedMesh != null && r.enabled && r.name.IndexOf("hair", System.StringComparison.OrdinalIgnoreCase) < 0)
                .OrderByDescending(r => r.sharedMesh.vertexCount).FirstOrDefault();
            if (body == null) return null;
            var anim = person.GetComponentInChildren<Animator>();
            var head = anim != null && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
            var near = head != null ? head.position : person.transform.position;
            var mesh = new Mesh();
            body.BakeMesh(mesh, true);
            var m = Matrix4x4.TRS(body.transform.position, body.transform.rotation, Vector3.one);
            float? top = null;
            foreach (var v in mesh.vertices)
            {
                var w = m.MultiplyPoint3x4(v);
                if ((new Vector2(w.x - near.x, w.z - near.z)).sqrMagnitude > 0.0625f) continue;
                if (top == null || w.y > top.Value) top = w.y;
            }
            Object.Destroy(mesh);
            return top;
        }
    }
}
