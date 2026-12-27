using UnityEngine;
using UnityEngine.AI;

namespace SecondFace.Game.World
{
    /// <summary>
    /// The NavMesh round the one who walks (step 25): one mesh over the streamed terrain, the props and the places (the world's own
    /// static geometry alone, <see cref="PlaceNav.WorldSources"/>) within <see cref="Size"/> m of <see cref="Target"/>, built on worker threads and rebuilt round them when they come
    /// within <see cref="Margin"/> m of its edge (the old mesh serves until the new one is in). While it runs, places build
    /// none of their own (<see cref="PlaceNav.Disabled"/>), and those built before it came are dropped: two meshes over the
    /// same ground do not join (a path from one ends short at the other's edge). Voxels of
    /// <see cref="Voxel"/> m (three to a person's width: a 1.1 m door stays open) keep a phone's build short.
    /// </summary>
    public sealed class WorldNav : MonoBehaviour, WorldOrigin.IRebase, WorldOrigin.INavRebase
    {
        /// <summary>The floating origin's rebase (§19.1): the built and pending areas move with the world at once.</summary>
        public void OnRebase(Vector3 d) { Area = new Bounds(Area.center + d, Area.size); _pending.center += d; }
        /// <summary>The rebase's second frame: the data re-added at its new place at once (the agents are warped onto it next); a build
        /// in flight was asked for the old frame's area, so the area is built again once it is done.</summary>
        public void OnNavRebase(Vector3 d)
        {
            Move(d);
            if (_build != null && !_build.isDone) _rebuildAfter = true;
        }
        private bool _rebuildAfter;
        /// <summary>How far the mesh's farthest places lie from its data's own zero (m; 0: none of this kind is up): what its float grid
        /// rounds every agent's place by. The data keep the zero of the session's first build and only move with the rebases, so it grows with
        /// the way travelled from there.</summary>
        public static float Far { get; private set; }
        private float Reach() => _data == null ? 0f : Mathf.Max(Mathf.Abs(_data.position.x), Mathf.Abs(_data.position.z)) + Size;
        private void Move(Vector3 d)
        {
            if (d == Vector3.zero) return;
            if (_next != null) _next.position += d; // (a build under way lies in its data's own space: it lands where the world is by then)
            if (_data == null) return;
            if (_instance.valid) _instance.Remove();
            _data.position += d;
            _instance = NavMesh.AddNavMeshData(_data);
            Far = Reach();
            Changed?.Invoke();
        }
        /// <summary>The mesh changed under the world: a build landed, or the data moved with a rebase (a fight finds its paths afresh and
        /// reads its carves again, ruled 2026-12-02).</summary>
        public event System.Action Changed;
        public Transform Target;
        /// <summary>The streamer whose ground and places the mesh is built on: when ground comes in or a place is set down
        /// (its pad flattened into the terrain) after a build, the mesh is built again round the same middle, or the walker
        /// meets ground the mesh never saw until they near its edge (the new places' tests: a mesh built before a pad was
        /// stamped lay on the old ground, posts inside buildings cut off, 2026-11-16).</summary>
        public WorldStreamer Streamer;
        private long _seen = -1;
        private readonly System.Collections.Generic.List<long> _seenIds = new();
        /// <summary>How far past the build's box a chunk or a place is still taken as able to change it (m): a prop standing over its
        /// chunk's edge, a place's pieces past its nav box.</summary>
        public const float SeenMargin = 8f;
        private float _lastBuild;
        public float Size = 160f, Height = 120f, Margin = 40f, Voxel = 0.15f;
        /// <summary>The highest step a person takes (m; the engine's own). A lower one was tried against the walks that lay off the floor (V93, 0.40
        /// and 0.32 m, 2026-12-27): it cut the waded water off from its quays, 0.65 m down, in six maps, and left the things lower than itself. What
        /// was wrong were the things, not the step: they are walked round now (<see cref="LooseThings"/>).</summary>
        public float Climb = 0.75f;

        public bool Ready { get; private set; }
        public int Builds { get; private set; }
        public Bounds Area { get; private set; }

        // (the mesh walked on, and the one being built, which takes its place whole when it is done: V152)
        private NavMeshData _data, _next;
        private NavMeshDataInstance _instance;
        private AsyncOperation _build;
        private Bounds _pending;
        private System.Collections.Generic.List<Mesh> _cut = new(), _cutBefore = new();

        private void OnEnable()
        {
            PlaceNav.Disabled = true;
            PlaceNav.DropAll();
        }

        private void OnDisable()
        {
            PlaceNav.Disabled = false;
            Far = 0f;
            if (_instance.valid) _instance.Remove();
        }

        /// <summary>The meshes made for the last builds go with it (a build still running is called off first: it reads them).</summary>
        private void OnDestroy()
        {
            if (_next != null) { NavMeshBuilder.Cancel(_next); Destroy(_next); }
            if (_data != null) Destroy(_data);
            foreach (var m in _cut) if (m != null) Destroy(m);
            foreach (var m in _cutBefore) if (m != null) Destroy(m);
        }

        private void Update()
        {
            if (Target == null) return;
            if (_build != null)
            {
                if (!_build.isDone) return;
                _build = null; Swap(); Area = _pending; Ready = true; Builds++;
                Changed?.Invoke();
                if (_rebuildAfter && Target != null) { _rebuildAfter = false; Rebuild(Target.position); return; }
            }
            var p = Target.position;
            var inner = Size / 2 - Margin;
            if (Builds > 0 && Mathf.Abs(p.x - Area.center.x) < inner && Mathf.Abs(p.z - Area.center.z) < inner)
            {
                // (at most every two seconds: a place's pieces come in over a few frames)
                if (Streamer == null || Time.unscaledTime - _lastBuild < 2f || Seen(Area) == _seen) return;
                Rebuild(Area.center);
                return;
            }
            Rebuild(p);
        }

        /// <summary>The mesh just built takes the old one's place, within the frame. Every build has data of its own (V152): made anew in place,
        /// the engine's height mesh came out of some builds giving the ground's height for a spot on a deck above it, and everyone up there
        /// stood 44.8 m lower in the next frame. Taking the same data off and putting it back did not mend that; data made afresh did, in ten
        /// builds of ten, with everybody still on their way (<c>NavLevelsTests.TheFourWaysToMakeItAnew</c>, run 52187452506).</summary>
        private void Swap()
        {
            if (_next == null) return;
            if (_instance.valid) _instance.Remove();
            var old = _data;
            _data = _next; _next = null;
            _instance = NavMesh.AddNavMeshData(_data);
            Far = Reach();
            if (old != null) Destroy(old);
        }

        /// <summary>What can change the build round a box (R3, ruled 2026-12-03 22:5xZ): the streamer's built chunks and the live places
        /// whose boxes meet it along x and z (widened by <see cref="SeenMargin"/>), as a signature of that set, its ids in order, hashed.
        /// The build collects only the sources meeting its box (<see cref="PlaceNav.WorldSources"/>), so a chunk or a place far off changes
        /// nothing in it and no longer builds the mesh again, in a fight or out of one (chunks 1.1-1.4 km off did, r51p); and a set, not its
        /// size, sees one chunk leave as another comes (the count it replaces, Built.Count*1000 + LiveCount, did not, and the mesh stayed
        /// stale). Allocates nothing: the ids go into one list kept, sorted in place.</summary>
        private long Seen(Bounds box)
        {
            if (Streamer == null) return -1;
            _seenIds.Clear();
            float x0 = box.min.x - SeenMargin, z0 = box.min.z - SeenMargin, x1 = box.max.x + SeenMargin, z1 = box.max.z + SeenMargin;
            if (Streamer.Built is System.Collections.Generic.Dictionary<(int cx, int cz), Terrain>.KeyCollection keys) { foreach (var k in keys) Chunk(k); }
            else foreach (var k in Streamer.Built) Chunk(k);
            PlaceNav.LiveMeeting(x0, z0, x1, z1, _seenIds);
            _seenIds.Sort();
            var h = 14695981039346656037UL;
            foreach (var id in _seenIds) for (var b = 0; b < 8; b++) { h ^= (byte)(id >> (8 * b)); h *= 1099511628211UL; }
            return (long)(h >> 1);

            void Chunk((int cx, int cz) k)
            {
                const float c = SecondFace.Core.World.WorldGrid.Chunk;
                float ux = (float)WorldOrigin.UnityX(k.cx * (double)c), uz = (float)WorldOrigin.UnityZ(k.cz * (double)c);
                if (ux > x1 || ux + c < x0 || uz > z1 || uz + c < z0) return;
                _seenIds.Add(((long)k.cx << 24) | (long)k.cz);
            }
        }

        /// <summary>Nothing in flight and nothing owed (R3, ruled 2026-12-03 22:3xZ and 22:5xZ: a fight takes its ground once the world under
        /// it has settled): a build landed and none running, none owed to a rebase, the target within the inner area, and the set that can
        /// change the build as it was when the last was asked.</summary>
        public bool Settled
        {
            get
            {
                if (Target == null || Builds == 0 || _build != null || _rebuildAfter) return false;
                var p = Target.position; var inner = Size / 2 - Margin;
                if (Mathf.Abs(p.x - Area.center.x) >= inner || Mathf.Abs(p.z - Area.center.z) >= inner) return false;
                return Streamer == null || Seen(Area) == _seen;
            }
        }

        /// <summary>Builds round a point now (also when the walker is set down somewhere new).</summary>
        public void Rebuild(Vector3 centre)
        {
            var settings = PlaceNav.Settings();
            settings.overrideVoxelSize = true;
            settings.voxelSize = Voxel;
            settings.agentClimb = Climb;
            // (asked for again while one is under way: that one is called off, its data go)
            if (_next != null) { NavMeshBuilder.Cancel(_next); Destroy(_next); }
            _next = new NavMeshData(settings.agentTypeID) { position = _data != null ? _data.position : Vector3.zero };
            _pending = new Bounds(new Vector3(centre.x, centre.y, centre.z), new Vector3(Size, Height, Size));
            _seen = Seen(_pending); _lastBuild = Time.unscaledTime;
            // (the bounds in the data's own space, as NavMeshSurface gives them; the sources stay in the world's: once a rebase has moved
            // the data, world bounds built the walker's surroundings that far off, MRC §19.3)
            var local = new Bounds(_pending.center - _next.position, _pending.size);
            // (the loose things first, while each piece still says what it belongs to; then a mesh the player cannot read as its box, as PlaceNav.Collect does)
            var sources = PlaceNav.WorldSources(_pending);
            LooseThings.AddTo(sources);
            LooseThings.UnreadAsBoxes(sources);
            // (the meshes made for a build stay until two later: the engine may still be reading the last one's)
            foreach (var m in _cutBefore) if (m != null) Destroy(m);
            (_cutBefore, _cut) = (_cut, _cutBefore); _cut.Clear();
            HoledGround.AddTo(sources, _pending, _cut);
            DeepWater.AddTo(sources, _pending);
            _build = NavMeshBuilder.UpdateNavMeshDataAsync(_next, settings, sources, local);
        }
    }
}
