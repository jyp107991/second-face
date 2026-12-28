using System.Collections;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.World;
using SecondFace.Game;
using SecondFace.Game.Play;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>The prize ring of the city's market street on a fight night (V203, V207): its crowd stands all round the fence and looks in, and it is lit.
    /// Pictures at the game's own camera, from the street's side, from the ring's middle and low over the crowd.</summary>
    public class PitTests : IPrebuildSetup
    {
        /// <summary>The place stands as the app has it.</summary>
        public void Setup() => new PlacesPlayTests().Setup();

        [UnityTearDown]
        public IEnumerator CleanUp() { yield return BootTests.Clear(); }

        private static float Flat(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }
        private static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            var t = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t < seconds && !done())
            {
                // (nobody counts as seen in the runner unless a camera draws)
                if (Camera.main != null) { var rt = CameraPicture.Take(Camera.main, 160, 90); if (rt != null) { rt.Release(); Object.Destroy(rt); } }
                yield return null;
            }
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator TheRingHasItsCrowdAndItsLightOfAnEvening()
        {
            Bootstrap boot = null;
            yield return ContentEventsTests.BootAtShale(b => boot = b);
            var walk = boot.Walkabout;
            IEnumerator Quiet() { for (var i = 0; i < 5; i++) { if (walk.Conversation != null && walk.Conversation.IsOpen) walk.Conversation.Close(); yield return null; } }
            yield return Quiet();
            boot.Stage.Clock.SetHour(20.5);
            Assert.That(walk.Move(new GotoOrder { Location = "md_lantern", Spawn = "pit" }), Is.True); yield return null;
            yield return Until(() => walk.Placed && walk.Ready && walk.Nav.Settled, 420f);
            boot.Stage.Clock.SetHour(21); boot.Stage.Sky.Force = WeatherKind.Clear; yield return Quiet();
            yield return Until(() => false, 12f); yield return Quiet();

            var crowd = walk.People.StandingPeople.Where(p => p != null && p.gameObject.activeInHierarchy && p.Entry?.Spot != null && p.Entry.Spot.StartsWith("pit_crowd", System.StringComparison.Ordinal)).ToList();
            foreach (var p in crowd) Debug.Log($"pit|{p.Id}|{p.Entry.Spot}|{Flat(p.transform.position, p.Target):0.0} m from their place|inside {p.Inside}");
            Assert.That(crowd.Count, Is.GreaterThanOrEqualTo(9), "people of the crowd");
            var there = crowd.Where(p => Flat(p.transform.position, p.Target) < 1.5f).ToList();
            Assert.That(there.Count, Is.GreaterThanOrEqualTo(8), "at the fence");
            // the ring's middle: halfway between the crowd's furthest places
            float x0 = there.Min(p => p.transform.position.x), x1 = there.Max(p => p.transform.position.x), z0 = there.Min(p => p.transform.position.z), z1 = there.Max(p => p.transform.position.z);
            var middle = new Vector3((x0 + x1) / 2, there[0].transform.position.y, (z0 + z1) / 2);
            float In(Townsperson p) { var to = middle - p.transform.position; to.y = 0; var f = p.transform.forward; f.y = 0; return Vector3.Angle(f, to); }
            foreach (var p in there) Debug.Log($"pit|{p.Id}|{In(p):0} deg off the ring's middle|with {walk.Together.With(p)?.Id ?? "nobody"}");
            // (who talks with a neighbour looks at them)
            var alone = there.Where(p => walk.Together.With(p) == null).ToList();
            Assert.That(alone.Where(p => In(p) > 60f).Select(p => $"{p.Entry.Spot} {In(p):0}"), Is.Empty, "the crowd looks in");
            var sides = there.Select(p => { var d = p.transform.position - middle; return Mathf.Abs(d.x) > Mathf.Abs(d.z) ? d.x > 0 ? "east" : "west" : d.z > 0 ? "north" : "south"; }).Distinct().Count();
            Assert.That(sides, Is.GreaterThanOrEqualTo(3), "on every side of it");

            var n = 0;
            foreach (var (yaw, pitch, far, at) in new[] { (0f, 50f, 22f, middle), (90f, 48f, 13f, middle), (200f, 42f, 11f, new Vector3(middle.x, middle.y, z0)) })
            {
                if (NavMesh.SamplePosition(at, out var on, 6f, NavMesh.AllAreas)) walk.Walker.Agent.Warp(on.position);
                walk.Rig.Follow(walk.Walker.transform); walk.Rig.View(yaw, pitch, far);
                yield return Until(() => false, 2.5f); yield return Quiet();
                PlacesPlayTests.Shot(Camera.main, "pit_" + ++n, 1600, 900);
            }
        }
    }
}
