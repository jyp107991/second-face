using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Npc;
using SecondFace.Game;
using SecondFace.Game.Play;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>
    /// People look as old as they are (<see cref="TheirAge"/>): whoever of Knock is years older than the face that stands for them wears
    /// the years on it once the player is about, in small textures, in finer ones for their picture on a page; and has their own
    /// photograph again when the player has gone. Pictures: their_age_&lt;id&gt; (as the library has them, as the game shows them),
    /// their_age_square, their_age_talk.
    /// </summary>
    public class TheirAgeTests
    {
        private const string Place = "cistern9";

        [UnityTearDown]
        public IEnumerator CleanUp() => BootTests.Clear();

        private static IEnumerator Until(System.Func<bool> done, float seconds) { var t = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t < seconds && !done()) yield return null; }

        /// <summary>Somebody with a name is the same person wherever they stand (V122): in every built place whose rooms hold two of the cast with one
        /// body, each of its named has the body the cast's table gives them. (Every place is built first: with the few that lie ready it had nobody to
        /// look at, and was left out for a pass, 2026-12-27.)</summary>
        [UnityTest, Timeout(3600000), PrebuildSetup(typeof(PlacesPlayTests))]
        public IEnumerator SomebodyWithANameIsTheSamePersonEverywhere()
        {
            Bootstrap boot = null;
            yield return KnockTests.NewGame(b => boot = b);
            var walk = boot.Walkabout;
            string Body(string id) => Registry.Npcs.TryGetValue(id, out var d) && RbCastData.Face.TryGetValue(id, out var f) ? f : null;
            var places = Registry.Maps.Values.Where(m => m.Npcs != null && walk.PlaceOf(m.Id) is { } p && walk.Built(p)).GroupBy(m => walk.PlaceOf(m.Id))
                .Select(g => (Place: g.Key, Map: g.First().Id, Doubles: g.SelectMany(m => m.Npcs).Select(n => n.Def).Where(n => n != null && Body(n) != null).Distinct().GroupBy(n => Body(n)).Sum(b => b.Count() - 1)))
                .Where(x => x.Doubles > 0).OrderByDescending(x => x.Doubles).ToList();
            // (the thirteen places built first have none; four of those built on the game's branch have eighteen)
            if (places.Count == 0) Assert.Ignore("no place built here has two of the named with one body in its rooms");
            // (the game's own first setting down ended: a move asked before it was lost under it)
            bool Down() => walk.Placed && walk.Ready;
            yield return Until(() => Down() && walk.Walker != null && walk.People != null, 300f);
            Assert.That(Down() && walk.Walker != null, Is.True, "the game begun");
            IEnumerator Quiet() { for (var i = 0; i < 5; i++) { if (walk.Conversation != null && walk.Conversation.IsOpen) walk.Conversation.Close(); yield return null; } }
            yield return Quiet();
            var pairs = 0; var others = new List<string>();
            foreach (var (place, map, _) in places)
            {
                Assert.That(walk.Move(new Core.World.GotoOrder { Location = map }), Is.True, map);
                yield return null;
                yield return Until(() => Down() && walk.People.ResidentsOf(place).Any(r => r.Rb != null), 300f);
                yield return Quiet();
                var named = walk.People.ResidentsOf(place).Where(r => r.Rb != null && Body(r.Def.Id) != null).ToList();
                Assert.That(named, Is.Not.Empty, $"{place}: on {Core.World.Here.Map(walk.Game)}, set down {walk.Placed}, ready {walk.Ready}, {walk.People.ResidentsOf(place).Count} of its people, standing: {string.Join(" ", boot.Stage.Streamer.PlaceSpawner.Standing().Select(t => t.Id))}");
                foreach (var r in named) if (r.Rb.Id != Body(r.Def.Id)) others.Add($"{r.Def.Id} of {place} is {r.Rb.Id}, not {Body(r.Def.Id)}");
                pairs += named.GroupBy(r => r.Def.Id).Select(g => g.First()).GroupBy(r => r.Rb.Id).Sum(b => b.Count() - 1);
            }
            Assert.That(others, Is.Empty);
            Assert.That(pairs, Is.GreaterThan(0), "two of one body were about, each with their own");
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator WhoeverIsOlderThanTheirFaceWearsTheYears()
        {
            Bootstrap boot = null;
            yield return KnockTests.NewGame(b => boot = b);
            var walk = boot.Walkabout;
            var square = boot.Stage.Marker(Place, "spot", "maud_square").transform.position;
            yield return Until(() => NavMesh.SamplePosition(square, out _, 4f, NavMesh.AllAreas), 60f);
            NavMesh.SamplePosition(square, out var at, 4f, NavMesh.AllAreas);
            walk.Walker.Agent.Warp(at.position);
            walk.Rig.Follow(walk.Walker.transform); walk.Rig.View(200f, 48f, 12f);
            boot.Stage.Clock.SetHour(9);
            List<Resident> Older() => walk.People.ResidentsOf(Place).Where(r => r.Rb != null && r.Person != null && r.Person.gameObject.activeInHierarchy
                && Ageing.YearsOn(r.Def.Look?.Age, r.Rb) > 0 && Vector3.Distance(r.Person.transform.position, walk.Walker.transform.position) < TheirAge.Near - 5f).ToList();
            yield return Until(() => Older().Count >= 3, 60f);
            yield return Until(() => Older().All(r => r.Person.GetComponent<AgedFace>() != null), 60f);
            var older = Older();
            Assert.That(older.Count, Is.GreaterThanOrEqualTo(3), "people older than their face about the square");
            long bytes = 0;
            foreach (var r in older)
            {
                var aged = r.Person.GetComponent<AgedFace>();
                Assert.That(aged, Is.Not.Null, r.Id); Assert.That(aged.Head, Is.EqualTo(r.Rb.Id), r.Id);
                Assert.That(aged.Years, Is.EqualTo(Mathf.RoundToInt((float)r.Def.Look.Age.Value) - r.Rb.Age), r.Id);
                var worn = aged.Worn.ToList();
                Assert.That(worn.Count, Is.GreaterThanOrEqualTo(2), r.Id + ": the colour and the relief of the face");
                foreach (var t in worn) { Assert.That(t.IsCreated(), Is.True, r.Id); Assert.That(t.width, Is.LessThanOrEqualTo(aged.Smaller == TheirAge.Close ? 512 : 256), r.Id); bytes += t.width * (long)t.height * 16 / 3; }
            }
            Debug.Log($"TheirAgeTests: {older.Count} people, {bytes / 1048576.0:0.0} MB of textures: " + string.Join(", ", older.Select(r => $"{r.Id} {r.Def.Look.Age}={r.Rb.Id} {r.Rb.Age}")));
            // nobody else is touched
            foreach (var r in walk.People.ResidentsOf(Place).Where(r => r.Person != null && Ageing.YearsOn(r.Def.Look?.Age, r.Rb) == 0 && Bodies.ScarOf(r.Def.Look?.Over) == null && Ageing.White(r.Def.Look) <= 0)) Assert.That(r.Person.GetComponent<AgedFace>(), Is.Null, r.Id);
            yield return ScreenshotTests.CaptureWithUi("their_age_square", 1920, 1080);

            // each face as the library has it, as the world shows it, and as a page's picture has it
            var eye = new GameObject("eye").AddComponent<Camera>();
            eye.CopyFrom(boot.Stage.Camera); eye.enabled = false; eye.fieldOfView = 16f; eye.nearClipPlane = 0.05f;
            Debug.Log($"WhyBand: reflections {RenderSettings.defaultReflectionMode}, strength {RenderSettings.reflectionIntensity}, custom {(RenderSettings.customReflectionTexture != null ? RenderSettings.customReflectionTexture.name : "none")}, default texture {(ReflectionProbe.defaultTexture != null ? ReflectionProbe.defaultTexture.name + " " + ReflectionProbe.defaultTexture.width : "none")}, probes {Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None).Length}, ambient {RenderSettings.ambientMode} {RenderSettings.ambientSkyColor} {RenderSettings.ambientEquatorColor} {RenderSettings.ambientGroundColor}, sky {RenderSettings.skybox.GetColor("_Zenith")} {RenderSettings.skybox.GetColor("_Horizon")} {RenderSettings.skybox.GetColor("_Ground")}, sun {RenderSettings.sun?.transform.forward} {RenderSettings.sun?.color} {RenderSettings.sun?.intensity}");
            var step = 0;
            foreach (var r in older.Take(8))
            {
                var body = r.Person.gameObject;
                var anim = r.Person.Animator; var was = anim.cullingMode; anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                r.Person.Held = true;
                for (var i = 0; i < 5; i++) yield return null;
                var pictures = new List<Texture2D>();
                {   // TEMP (never to land): the close-up part by part
                    var hd = anim.GetBoneTransform(HumanBodyBones.Head); var to0 = hd.position + Vector3.up * 0.07f; eye.transform.position = to0 + r.Person.transform.forward * 1.5f + Vector3.up * 0.12f; eye.transform.LookAt(to0);
                    for (var w = 0; w < 10; w++) { Shader.SetGlobalFloat("_WhyBand", w); var rw = CameraPicture.Take(eye, 512, 512); var pic = Read(rw); UiTests.Save(pic, $"why_{step + 1}_{w}"); Object.Destroy(pic); rw.Release(); Object.Destroy(rw); }
                    Shader.SetGlobalFloat("_WhyBand", 0f);
                }
                foreach (var how in new[] { -1, TheirAge.Far, TheirAge.Close })
                {
                    var aged = body.GetComponent<AgedFace>();
                    if (how < 0) { if (aged != null) Object.DestroyImmediate(aged); }
                    else if (aged == null) TheirAge.Put(body, r.Def, r.Rb, how);
                    else aged.Redraw(how);
                    var head = anim.GetBoneTransform(HumanBodyBones.Head);
                    var to = head.position + Vector3.up * 0.07f;
                    eye.transform.position = to + r.Person.transform.forward * 1.5f + Vector3.up * 0.12f;
                    eye.transform.LookAt(to);
                    var rt = CameraPicture.Take(eye, 512, 512);
                    Assert.That(rt, Is.Not.Null);
                    pictures.Add(Read(rt)); rt.Release(); Object.Destroy(rt);
                }
                UiTests.Save(Beside(pictures), $"their_age_{++step}_{r.Rb.Id}_{r.Def.Look.Age:0}");
                foreach (var t in pictures) Object.Destroy(t);
                r.Person.Held = false; anim.cullingMode = was;
            }
            Object.Destroy(eye.gameObject);

            // a page's picture of one of them: the finer textures while it is drawn, the small ones again after it
            var one = older[0];
            var talker = one.Person.GetComponent<Interactable>();
            walk.Walker.Agent.Warp(NavMesh.SamplePosition(one.Person.transform.position + one.Person.transform.forward * 1.6f, out var by, 3f, NavMesh.AllAreas) ? by.position : at.position);
            yield return null;
            walk.StartCoroutine(walk.Respond(talker, "talk"));
            yield return Until(() => walk.Conversation != null && walk.Conversation.IsOpen, 30f);
            Assert.That(walk.Conversation != null && walk.Conversation.IsOpen, Is.True, one.Id + " talks");
            yield return new WaitForSecondsRealtime(2.5f);
            yield return ScreenshotTests.CaptureWithUi("their_age_talk", 1920, 1080);
            Assert.That(one.Person.GetComponent<AgedFace>(), Is.Not.Null, "still their age in the talk");
            walk.Conversation.Close();
            yield return new WaitForSecondsRealtime(1.5f);

            // out of sight, their own photograph again
            var left = older.Where(r => r.Person != null).Select(r => r.Person).ToList();
            var textures = left.SelectMany(p => p.GetComponent<AgedFace>()?.Worn ?? Enumerable.Empty<RenderTexture>()).ToList();
            Assert.That(textures.Count, Is.GreaterThan(0));
            walk.Walker.Agent.enabled = false;
            walk.Walker.transform.position += new Vector3(TheirAge.Away + 20f, 0f, 0f);
            yield return Until(() => left.All(p => p == null || Vector3.Distance(p.transform.position, walk.Walker.transform.position) < TheirAge.Away + 2f || p.GetComponent<AgedFace>() == null), 10f);
            foreach (var p in left.Where(p => p != null && Vector3.Distance(p.transform.position, walk.Walker.transform.position) > TheirAge.Away + 2f)) Assert.That(p.GetComponent<AgedFace>(), Is.Null, p.Id);
        }

        private static Texture2D Read(RenderTexture rt)
        {
            var active = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply();
            RenderTexture.active = active;
            return t;
        }

        private static RenderTexture Beside(List<Texture2D> pictures)
        {
            var w = pictures[0].width;
            var rt = new RenderTexture(w * pictures.Count, pictures[0].height, 0);
            var all = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            for (var i = 0; i < pictures.Count; i++) all.SetPixels(i * w, 0, w, rt.height, pictures[i].GetPixels());
            all.Apply(); Graphics.Blit(all, rt); Object.Destroy(all);
            return rt;
        }
    }
}
