using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Game;
using SecondFace.Game.Play;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>The people of a place stand at their posts the way the place has them stand (<see cref="Posts"/>, V206), in the town of the first act as it is played:
    /// put there by the clock at once; turned round, they turn back after a moment, as people turn; one who is spoken to is left alone. Pictures at the game's own camera.</summary>
    public class PostsTests : IPrebuildSetup
    {
        /// <summary>The town stands as the app has it, with its markers.</summary>
        public void Setup() => new PlacesPlayTests().Setup();

        [UnityTearDown]
        public IEnumerator CleanUp() { yield return BootTests.Clear(); }

        private static float Flat(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }
        private static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            var t = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t < seconds && !done())
            {
                if (Camera.main != null) { var rt = CameraPicture.Take(Camera.main, 160, 90); if (rt != null) { rt.Release(); Object.Destroy(rt); } }
                yield return null;
            }
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator ThePeopleOfAPlaceStandAsItHasThem()
        {
            Bootstrap boot = null;
            yield return ContentEventsTests.BootAtShale(b => boot = b);
            var walk = boot.Walkabout;
            for (var i = 0; i < 3; i++) { if (walk.Conversation != null && walk.Conversation.IsOpen) walk.Conversation.Close(); yield return null; }
            Assert.That(walk.Posts, Is.Not.Null);
            boot.Stage.Clock.SetHour(10.2);
            yield return Until(() => false, 8f);
            float Off(Townsperson p) => Mathf.Abs(Mathf.DeltaAngle(p.transform.eulerAngles.y, walk.Posts.Way(p).Value));
            bool At(Townsperson p) => p != null && !p.Inside && !p.Held && p.gameObject.activeInHierarchy && p.Entry?.Activity != "patrol" && !Sitters.Sits(p) && walk.Posts.Way(p) != null
                && Flat(p.transform.position, p.Target) <= Townsfolk.Arrived && (p.Agent == null || !p.Agent.enabled || p.Agent.velocity.magnitude < 0.05f);
            var all = walk.People.StandingPeople.Where(At).ToList();
            foreach (var p in all) Debug.Log($"posts|{p.Id}|{(walk.Together.With(p) != null ? "with " + walk.Together.With(p).Id : "alone")}|{Off(p):0} deg off|{Flat(p.transform.position, walk.Walker.transform.position):0} m from the player");
            var alone = all.Where(p => walk.Together.With(p) == null).ToList();
            Assert.That(alone.Count, Is.GreaterThanOrEqualTo(5), "people who stand at a post by themselves");
            Assert.That(alone.Where(p => Off(p) > Posts.Off + 1f).Select(p => $"{p.Id} {Off(p):0}"), Is.Empty, "each stands as the place has them");

            // the three nearest, at the game's camera
            var here = walk.Walker.transform.position; var n = 0;
            foreach (var p in alone.OrderBy(p => Flat(p.transform.position, here)).Take(3).ToList())
            {
                if (p == null || !NavMesh.SamplePosition(p.transform.position + p.transform.right * 3f, out var by, 3f, NavMesh.AllAreas)) continue;
                walk.Walker.Agent.Warp(by.position); walk.Rig.Follow(walk.Walker.transform);
                walk.Rig.View(p.transform.eulerAngles.y + 125f, 48f, 9f);
                yield return Until(() => false, 2f);
                PlacesPlayTests.Shot(Camera.main, "post_" + ++n, 1600, 900);
            }

            // turned round (as a talk leaves them), they turn back by themselves
            var one = walk.People.StandingPeople.Where(p => At(p) && p.Full && walk.Together.With(p) == null).OrderBy(p => Flat(p.transform.position, walk.Walker.transform.position)).FirstOrDefault();
            Assert.That(one, Is.Not.Null, "somebody near who stands at a post");
            one.Held = true; one.transform.rotation = Quaternion.Euler(0f, walk.Posts.Way(one).Value + 150f, 0f);
            yield return Until(() => false, Posts.Settled + 2f);
            Assert.That(Off(one), Is.GreaterThan(140f), "one who is held is left as they stand");
            one.Held = false;
            float most = 0f, t0 = Time.realtimeSinceStartup, last = one.transform.eulerAngles.y;
            while (Time.realtimeSinceStartup - t0 < 60f && (Off(one) > 1f))
            {
                yield return null;
                var yaw = one.transform.eulerAngles.y; most = Mathf.Max(most, Mathf.Abs(Mathf.DeltaAngle(last, yaw)) / Mathf.Max(Time.deltaTime, 1e-3f)); last = yaw;
            }
            Debug.Log($"posts|{one.Id} turned back, {Off(one):0.0} deg off, at most {most:0} deg/s, after {Time.realtimeSinceStartup - t0:0.0} s");
            Assert.That(Off(one), Is.LessThan(1.5f), "back at their post's way"); Assert.That(most, Is.LessThan(420f), "as people turn, not at once");
        }
    }
}
