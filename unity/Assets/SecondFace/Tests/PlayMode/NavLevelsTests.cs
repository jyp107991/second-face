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

        /// <summary>The engine by itself: a mesh of these sources updated in place, as <see cref="WorldNav"/> did it until V152. A record only.</summary>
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

        /// <summary>How the ground is made anew: in place (as <see cref="WorldNav"/> did until V152); in place and its instance taken off and put
        /// back in the same frame; into data of its own that then takes the old one's place; in place without the engine's height mesh.</summary>
        private enum Anew { InPlace, PutBack, Afresh, NoHeights }

        /// <summary>What goes wrong and what does not (V152; a record): the first run (52184691696) found the engine's own answer wrong, not the
        /// people: asked for the mesh within 1 m of a spot on the deck it gave the ground 44.8 m under it, one frame after some rebuilds and until
        /// the next. Here ten rebuilds in each of the four ways: how many people stand under the deck, how many of forty-nine spots on the deck and
        /// on the ground are answered with another level, who is still on the mesh and on their way, and how long a build takes.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator TheFourWaysToMakeItAnew()
        {
            foreach (var way in new[] { Anew.InPlace, Anew.PutBack, Anew.Afresh, Anew.NoHeights })
            {
                var (root, crate) = Town();
                PlaceNav.WorldGeometry(root);
                var settings = PlaceNav.Settings(); settings.overrideVoxelSize = true; settings.voxelSize = 0.15f; settings.agentClimb = 0.75f;
                if (way == Anew.NoHeights) settings.buildHeightMesh = false;
                var data = new NavMeshData(settings.agentTypeID); _own = NavMesh.AddNavMeshData(data);
                var box = new Bounds(new Vector3(0f, Deck, 0f), new Vector3(160f, 120f, 160f));
                yield return NavMeshBuilder.UpdateNavMeshDataAsync(data, settings, PlaceNav.WorldSources(box), box);
                var people = People(); yield return null; yield return null;
                var rows = new List<string>(); int fallen = 0, wrong = 0, bad = 0;
                for (var round = 0; round < 10; round++)
                {
                    foreach (var a in people) if (a.transform.position.y < Deck - 2f || !a.isOnNavMesh) a.Warp(new Vector3(a.transform.position.x, Deck, a.transform.position.z));
                    Send(people, round); yield return null; yield return null;
                    // what changed: nothing; the crate on the ground; the crate high beside the deck; the crate on the deck; the middle of the box
                    var kind = round % 5; var what = new[] { "nothing", "a crate on the ground", "a crate beside the deck", "a crate on the deck", "the box's middle" }[kind];
                    if (kind == 1) crate.localPosition = new Vector3(-60f + round * 3f, 0.5f, -50f);
                    if (kind == 2) crate.localPosition = new Vector3(-51f, Deck + 0.5f, -20f + round);
                    if (kind == 3) crate.localPosition = new Vector3(-20f + round, Deck + 0.5f, -20f);
                    if (kind == 4) box.center += new Vector3(12f, 0f, 0f);
                    var t = Time.realtimeSinceStartup;
                    var into = way == Anew.Afresh ? new NavMeshData(settings.agentTypeID) : data;
                    yield return NavMeshBuilder.UpdateNavMeshDataAsync(into, settings, PlaceNav.WorldSources(box), box);
                    var took = Time.realtimeSinceStartup - t; var going = people.Count(a => a.isOnNavMesh && a.hasPath);
                    if (way == Anew.PutBack) { _own.Remove(); _own = NavMesh.AddNavMeshData(data); }
                    if (way == Anew.Afresh) { _own.Remove(); _own = NavMesh.AddNavMeshData(into); data = into; }
                    var low = new int[4]; var off = new int[4]; var amiss = new int[4]; var on = new int[4];
                    for (var f = 0; f < 4; f++)
                    {
                        foreach (var a in people)
                        {
                            if (a.transform.position.y < Deck - 2f) low[f]++;
                            if (!a.isOnNavMesh) off[f]++;
                            if (a.isOnNavMesh && a.hasPath) on[f]++;
                        }
                        for (var x = -3; x <= 3; x++)
                            for (var z = -3; z <= 3; z++)
                                foreach (var y in new[] { Deck, 0f })
                                {
                                    var at = new Vector3(x * 9f + 1.1f, y, z * 9f - 1.7f);
                                    if (NavMesh.SamplePosition(at, out var hit, 1f, NavMesh.AllAreas) && Mathf.Abs(hit.position.y - y) > 1.5f) amiss[f]++;
                                }
                        yield return null;
                    }
                    fallen += low.Max(); wrong += amiss.Max(); if (amiss.Max() > 0) bad++;
                    rows.Add($"  {round} {what}: under the deck {string.Join("/", low)}; spots amiss {string.Join("/", amiss)}; off the mesh {string.Join("/", off)}; on their way {going} then {string.Join("/", on)}; {took:0.00} s");
                }
                Debug.Log($"NavLevels: {way}: {fallen} under the deck, {wrong} spots amiss, {bad} of 10 rebuilds\n" + string.Join("\n", rows));
                foreach (var a in people) Object.Destroy(a.gameObject);
                _own.Remove(); Object.Destroy(root.gameObject);
                yield return null; yield return null;
            }
        }

        /// <summary>Why the body left behind on a journey sank (V160; a record): the engine keeps no heights of its own for a terrain, it reads them from the terrain's data as they are now. A tile of
        /// the ground filled anew for another place changes the height of a mesh that was built on it before, with no build in between.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator ATilesNewHeightsAreTheOldMeshsHeights()
        {
            const int n = 33; float[,] Level(float share) { var h = new float[n, n]; for (var x = 0; x < n; x++) for (var z = 0; z < n; z++) h[x, z] = share; return h; }
            var data = new TerrainData { heightmapResolution = n, size = new Vector3(64f, 100f, 64f) }; data.SetHeights(0, 0, Level(0.36f));
            var ground = Terrain.CreateTerrainGameObject(data); _made.Add(ground);
            var settings = PlaceNav.Settings(); settings.overrideVoxelSize = true; settings.voxelSize = 0.15f;
            var sources = new List<NavMeshBuildSource> { new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Terrain, sourceObject = data, transform = Matrix4x4.identity, area = 0 } };
            var mesh = new NavMeshData(settings.agentTypeID); _own = NavMesh.AddNavMeshData(mesh);
            yield return NavMeshBuilder.UpdateNavMeshDataAsync(mesh, settings, sources, new Bounds(new Vector3(32f, 36f, 32f), new Vector3(64f, 120f, 64f)));
            yield return null;
            var at = new Vector3(30f, 36f, 30f);
            Assert.That(NavMesh.SamplePosition(at, out var before, 1f, NavMesh.AllAreas) && Mathf.Abs(before.position.y - 36f) < 0.3f, Is.True, $"the mesh lies on the tile as it was built: {before.position.y:0.0} m");
            data.SetHeights(0, 0, Level(0.24f)); yield return null; yield return null;
            var found = NavMesh.SamplePosition(at, out var after, 1f, NavMesh.AllAreas);
            Debug.Log($"NavLevels: a tile at 36 m filled anew at 24 m: the mesh built before gives {(found ? $"{after.position.y:0.0} m" : "nothing")} within 1 m of 36 m");
            Assert.That(found && Mathf.Abs(after.position.y - 24f) < 0.3f, Is.True, $"the height is the tile's as it is now: {(found ? $"{after.position.y:0.0} m" : "no mesh")}");
        }

        /// <summary>A wall four metres thick, drawn as a closed box: the engine makes ground between its faces, with a way along it, unless the place says that it is solid (V183).</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator NoGroundLiesInAThickWall()
        {
            var root = new GameObject("place").transform; _made.Add(root.gameObject);
            Box(root, "ground", new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 60f)); Box(root, "wall", new Vector3(0f, 1.8f, 0f), new Vector3(40f, 3.6f, 4f));
            PlaceNav.WorldGeometry(root);
            var floors = root.gameObject.AddComponent<PlaceFloors>();
            var middle = new GameObject("middle").transform; _made.Add(middle.gameObject); middle.position = new Vector3(0f, 0f, 8f);
            var nav = new GameObject("WorldNav").AddComponent<WorldNav>(); _made.Add(nav.gameObject); nav.Target = middle;
            int Inside() { var n = 0; for (var x = -19f; x <= 19f; x += 1f) for (var z = -1.5f; z <= 1.5f; z += 0.5f) if (NavMesh.SamplePosition(new Vector3(x, 0.1f, z), out _, 0.2f, NavMesh.AllAreas)) n++; return n; }
            var t = Time.realtimeSinceStartup; while (nav.Builds == 0 && Time.realtimeSinceStartup - t < 120f) yield return null;
            yield return null; yield return null;
            var hollow = Inside();
            floors.Blocks = PlaceFloors.Kept(new[] { new SecondFace.Core.World.PlacePlan.Mass { Kind = "concrete", Height = 3.6f, X0 = -20f, X1 = 20f, Z0 = -2f, Z1 = 2f } });
            var was = nav.Builds; nav.Rebuild(middle.position); t = Time.realtimeSinceStartup; while (nav.Builds == was && Time.realtimeSinceStartup - t < 120f) yield return null;
            yield return null; yield return null;
            Debug.Log($"NavLevels: spots with ground in the wall: {hollow} as it was, {Inside()} with the place's word for it");
            Assert.That(hollow, Is.GreaterThan(100), "the engine takes a closed box for hollow (if it no longer does, the blocks are not needed)");
            Assert.That(Inside(), Is.EqualTo(0), "solid all through");
            // (and the ground beside it goes up to a person's own half width off it, as before)
            Assert.That(NavMesh.SamplePosition(new Vector3(3f, 0.1f, 2.45f), out var by, 0.2f, NavMesh.AllAreas) && by.position.z < 2.6f, Is.True, "ground beside the wall");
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
