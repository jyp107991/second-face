using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>
    /// Nobody falls through a deck when the ground to walk on is made anew under them, or the world moves about them (V152, 2026-12-27: at a talk
    /// in the upper city the player and who they talked with stood on the street 44.8 m under it from one frame to the next, though the deck's
    /// own mesh was there). A town's ground and a deck over it, and forty-nine people on the deck, half of them walking.
    /// </summary>
    public class NavLevelsTests
    {
        private const float Deck = 44.8f;
        private readonly List<Object> _made = new();
        private NavMeshDataInstance _own;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_own.valid) _own.Remove();
            foreach (var o in _made) if (o != null) Object.Destroy(o);
            _made.Clear();
            WorldOrigin.Reset();
            yield return null;
        }

        private Transform Box(Transform under, string name, Vector3 at, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.SetParent(under, false); go.transform.localPosition = at; go.transform.localScale = size;
            return go.transform;
        }

        /// <summary>The ground, the deck on its legs, houses on both, and a crate on the ground that stands somewhere else at every build.</summary>
        private (Transform Root, Transform Crate) Town()
        {
            var root = new GameObject("town").transform; _made.Add(root.gameObject);
            Box(root, "ground", new Vector3(0f, -0.5f, 0f), new Vector3(200f, 1f, 200f));
            Box(root, "deck", new Vector3(0f, Deck - 0.3f, 0f), new Vector3(70f, 0.6f, 70f));
            for (var i = 0; i < 4; i++) Box(root, "leg", new Vector3(i % 2 == 0 ? -30f : 30f, Deck / 2f - 0.3f, i < 2 ? -30f : 30f), new Vector3(3f, Deck - 0.6f, 3f));
            for (var i = 0; i < 6; i++)
            {
                Box(root, "house", new Vector3(-28f + i * 11f, Deck + 1.5f, 4f), new Vector3(3f, 3f, 3f));
                Box(root, "house below", new Vector3(-30f + i * 12f, 2f, -3f), new Vector3(5f, 4f, 5f));
            }
            return (root, Box(root, "crate", new Vector3(-60f, 0.5f, -60f), Vector3.one));
        }

        private List<NavMeshAgent> People()
        {
            var all = new List<NavMeshAgent>();
            for (var x = -3; x <= 3; x++)
                for (var z = -3; z <= 3; z++)
                {
                    var go = new GameObject($"person {x} {z}"); _made.Add(go);
                    go.transform.position = new Vector3(x * 9f + 1.1f, Deck, z * 9f - 1.7f);
                    var a = go.AddComponent<NavMeshAgent>();
                    a.radius = 0.3f; a.height = 1.8f; a.speed = 1.6f; a.acceleration = 8f; a.angularSpeed = 720f; a.stoppingDistance = 0.15f;
                    all.Add(a);
                }
            return all;
        }

        /// <summary>Watches them for some frames: who left the deck, and how many frames after the change.</summary>
        private static IEnumerator Watch(List<NavMeshAgent> people, int frames, string what, List<string> fell)
        {
            for (var f = 0; f < frames; f++)
            {
                foreach (var a in people)
                {
                    var y = a.transform.position.y;
                    if (y > Deck - 2f) continue;
                    var at = a.transform.position; at.y = Deck;
                    var mesh = NavMesh.SamplePosition(at, out var hit, 1f, NavMesh.AllAreas) ? $"{Mathf.Abs(hit.position.y - Deck):0.00} m" : "none";
                    fell.Add($"{what}: {a.name} at {y:0.0} m, {f} frames on; the deck's mesh {mesh} from where they stood; {(a.isOnNavMesh ? "on" : "off")} the mesh");
                    a.Warp(at);
                }
                yield return null;
            }
        }

        private static void Send(List<NavMeshAgent> people, int round)
        {
            for (var i = 0; i < people.Count; i += 2)
                if (people[i].isOnNavMesh) people[i].SetDestination(new Vector3(people[i].transform.position.x + (round % 2 == 0 ? 7f : -7f), Deck, people[i].transform.position.z));
        }

        private static int Standing(List<NavMeshAgent> people) => people.Count(a => a.isOnNavMesh && Mathf.Abs(a.transform.position.y - Deck) < 0.5f);

        /// <summary>The engine by itself: a mesh of these sources updated in place, as <see cref="WorldNav"/> does it. A record only.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator TheEngineItselfWhenItsMeshIsMadeAnew()
        {
            var (root, crate) = Town();
            PlaceNav.WorldGeometry(root);
            var settings = PlaceNav.Settings(); settings.overrideVoxelSize = true; settings.voxelSize = 0.15f; settings.agentClimb = 0.75f;
            var data = new NavMeshData(settings.agentTypeID); _own = NavMesh.AddNavMeshData(data);
            var box = new Bounds(new Vector3(0f, Deck, 0f), new Vector3(160f, 120f, 160f));
            yield return NavMeshBuilder.UpdateNavMeshDataAsync(data, settings, PlaceNav.WorldSources(box), box);
            var people = People(); yield return null; yield return null;
            Assert.That(Standing(people), Is.EqualTo(people.Count), "all on the deck before anything is made anew");
            var fell = new List<string>();
            for (var round = 0; round < 8; round++)
            {
                Send(people, round);
                crate.localPosition = new Vector3(-60f + round * 9f, round % 2 == 0 ? 0.5f : Deck + 0.5f, round % 2 == 0 ? -60f : -20f);
                yield return NavMeshBuilder.UpdateNavMeshDataAsync(data, settings, PlaceNav.WorldSources(box), box);
                yield return Watch(people, 12, $"made anew {round}", fell);
            }
            Debug.Log($"NavLevels: the engine by itself, made anew 8 times: {fell.Count} fell\n" + string.Join("\n", fell.Take(12)));
            fell.Clear();
            for (var round = 0; round < 4; round++)
            {
                Send(people, round);
                _own.Remove(); yield return null;
                _own = NavMesh.AddNavMeshData(data);
                yield return Watch(people, 12, $"taken away and put back {round}", fell);
            }
            Debug.Log($"NavLevels: the engine by itself, taken away and put back 4 times: {fell.Count} fell\n" + string.Join("\n", fell.Take(12)));
        }

        /// <summary>The game's own mesh round the player, made anew eight times and moved with the world four times: nobody leaves the deck.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator NobodyFallsThroughADeck()
        {
            var (root, crate) = Town();
            PlaceNav.WorldGeometry(root);
            var middle = new GameObject("middle").transform; _made.Add(middle.gameObject); middle.position = new Vector3(0f, Deck, 0f);
            var nav = new GameObject("WorldNav").AddComponent<WorldNav>(); _made.Add(nav.gameObject); nav.Target = middle;
            var t = Time.realtimeSinceStartup;
            while (nav.Builds == 0 && Time.realtimeSinceStartup - t < 120f) yield return null;
            Assert.That(nav.Builds, Is.GreaterThan(0), "a mesh");
            var people = People(); yield return null; yield return null;
            Assert.That(Standing(people), Is.EqualTo(people.Count), "all on the deck before anything is made anew");
            var fell = new List<string>();
            for (var round = 0; round < 8; round++)
            {
                Send(people, round);
                crate.localPosition = new Vector3(-60f + round * 9f, round % 2 == 0 ? 0.5f : Deck + 0.5f, round % 2 == 0 ? -60f : -20f);
                var was = nav.Builds; nav.Rebuild(middle.position); t = Time.realtimeSinceStartup;
                while (nav.Builds == was && Time.realtimeSinceStartup - t < 120f) yield return Watch(people, 1, $"while it is made {round}", fell);
                Assert.That(nav.Builds, Is.GreaterThan(was), "made anew");
                yield return Watch(people, 12, $"made anew {round}", fell);
            }
            for (var round = 0; round < 4; round++)
            {
                Send(people, round);
                WorldOrigin.Rebase(new Vector3(round % 2 == 0 ? -WorldOrigin.Step : WorldOrigin.Step, 0f, 0f));
                yield return Watch(people, 12, $"moved with the world {round}", fell);
            }
            Debug.Log($"NavLevels: the game's mesh: {fell.Count} fell\n" + string.Join("\n", fell.Take(12)));
            Assert.That(fell, Is.Empty, "nobody leaves the deck when the ground is made anew under them");
            Assert.That(Standing(people), Is.EqualTo(people.Count), "all on the deck at the end");
        }
    }
}
