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
        private void Move(Vector3 d)
        {
            if (_data == null || d == Vector3.zero) return;
            if (_instance.valid) _instance.Remove();
            _data.position += d;
            _instance = NavMesh.AddNavMeshData(_data);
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

        public bool Ready { get; private set; }
        public int Builds { get; private set; }
        public Bounds Area { get; private set; }

        private NavMeshData _data;
        private NavMeshDataInstance _instance;
        private AsyncOperation _build;
        private Bounds _pending;

        private void OnEnable()
        {
            PlaceNav.Disabled = true;
            PlaceNav.DropAll();
        }

        private void OnDisable()
        {
            PlaceNav.Disabled = false;
            if (_instance.valid) _instance.Remove();
        }

        private void Update()
        {
            if (Target == null) return;
            if (_build != null)
            {
                if (!_build.isDone) return;
                _build = null; Area = _pending; Ready = true; Builds++;
                T51Landed();   // TEMP R3
                Changed?.Invoke();
                if (_rebuildAfter && Target != null) { _rebuildAfter = false; _t51Why = "a rebase's build again"; Rebuild(Target.position); return; }   // TEMP R3 (_t51Why)
            }
            var p = Target.position;
            var inner = Size / 2 - Margin;
            if (Builds > 0 && Mathf.Abs(p.x - Area.center.x) < inner && Mathf.Abs(p.z - Area.center.z) < inner)
            {
                // (at most every two seconds: a place's pieces come in over a few frames)
                if (Streamer == null || Time.unscaledTime - _lastBuild < 2f || Seen(Area) == _seen) return;
                _t51Why = "Seen() changed";   // TEMP R3
                Rebuild(Area.center);
                return;
            }
            _t51Why = Builds > 0 ? "the target outside the inner area" : "the first build";   // TEMP R3
            Rebuild(p);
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
            T51Asked(centre);   // TEMP R3
            var settings = PlaceNav.Settings();
            settings.overrideVoxelSize = true;
            settings.voxelSize = Voxel;
            if (_data == null)
            {
                _data = new NavMeshData(settings.agentTypeID);
                _instance = NavMesh.AddNavMeshData(_data);
            }
            _pending = new Bounds(new Vector3(centre.x, centre.y, centre.z), new Vector3(Size, Height, Size));
            _seen = Seen(_pending); _lastBuild = Time.unscaledTime;
            // (the bounds in the data's own space, as NavMeshSurface gives them; the sources stay in the world's: once a rebase has moved
            // the data, world bounds built the walker's surroundings that far off, MRC §19.3)
            var local = new Bounds(_pending.center - _data.position, _pending.size);
            _build = NavMeshBuilder.UpdateNavMeshDataAsync(_data, settings, PlaceNav.Collect(_pending), local);
        }

        // ---- TEMP R3 (ruled 2026-12-03 21:05Z): why the mesh is rebuilt during fights. For each rebuild: the frame, the fight's turn, why
        // (which branch), which part of Seen() changed (the built chunks added and removed since the last build, the places live then and
        // now), the target and its offset from the inner area's centre, and the triangulation inside the fight's area (its box widened by
        // the walkable field's 3 m reach) before the build is asked and after it lands: the triangles, their area and an order-free hash of
        // their corners in world millimetres. Editor only; written to unity/test-results/nav_trace51.txt and the log (TRACE51n). Removed once
        // the cause is ruled.
        private string _t51Why = "called from outside";
        private readonly System.Collections.Generic.HashSet<(int cx, int cz)> _t51Chunks = new();
        private int _t51Live = -1;
        private string _t51Pending;
        private int _t51Frame = -1;
        private (int Cuts, int Clears) _t51CarvesAt;
        private static bool _t51Begun;

        private static void T51Write(string line)
        {
#if UNITY_EDITOR
            Debug.Log(line);
            try
            {
                var path = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "test-results", "nav_trace51.txt"));
                if (!_t51Begun) { _t51Begun = true; System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)); System.IO.File.AppendAllText(path, $"---- run {System.DateTime.UtcNow:O}\n"); }
                System.IO.File.AppendAllText(path, line + "\n");
            }
            catch (System.Exception e) { Debug.Log($"TRACE51n: the trace file not written ({e.Message})"); }
#endif
        }

        private static (int Cuts, int Clears) T51Carves()
        {
            var c = Object.FindFirstObjectByType<SecondFace.Game.Play.Combat>();
            return c == null ? (0, 0) : (c.T51Cuts, c.T51Clears);
        }

        private static (string Turn, Rect? Area) T51Fight()
        {
            var c = Object.FindFirstObjectByType<SecondFace.Game.Play.Combat>();
            return c == null || !c.Active ? ("no fight", null) : (c.T51Turn(), c.T51FightRect());
        }

        private static string T51Hash(Rect? area)
        {
            if (area == null) return "no fight area";
            var a = area.Value; const float reach = 3f;
            double x0 = WorldOrigin.WorldX(a.xMin - reach), z0 = WorldOrigin.WorldZ(a.yMin - reach), x1 = WorldOrigin.WorldX(a.xMax + reach), z1 = WorldOrigin.WorldZ(a.yMax + reach);
            var t = NavMesh.CalculateTriangulation(); var ix = t.indices; var vs = t.vertices;
            ulong sum = 0, xor = 0; var n = 0; var m2 = 0.0;
            var k = new (long X, long Y, long Z)[3];
            for (var i = 0; i + 2 < ix.Length; i += 3)
            {
                Vector3 p = vs[ix[i]], q = vs[ix[i + 1]], r = vs[ix[i + 2]];
                double mnx = WorldOrigin.WorldX(Mathf.Min(p.x, Mathf.Min(q.x, r.x))), mxx = WorldOrigin.WorldX(Mathf.Max(p.x, Mathf.Max(q.x, r.x)));
                double mnz = WorldOrigin.WorldZ(Mathf.Min(p.z, Mathf.Min(q.z, r.z))), mxz = WorldOrigin.WorldZ(Mathf.Max(p.z, Mathf.Max(q.z, r.z)));
                if (mxx < x0 || mnx > x1 || mxz < z0 || mnz > z1) continue;
                n++;
                m2 += System.Math.Abs((double)(q.x - p.x) * (r.z - p.z) - (double)(r.x - p.x) * (q.z - p.z)) / 2.0;
                (long, long, long) K(Vector3 v) => ((long)System.Math.Round(WorldOrigin.WorldX(v.x) * 1000.0), (long)System.Math.Round(v.y * 1000.0), (long)System.Math.Round(WorldOrigin.WorldZ(v.z) * 1000.0));
                k[0] = K(p); k[1] = K(q); k[2] = K(r);
                System.Array.Sort(k);
                ulong h = 14695981039346656037UL;
                foreach (var (x, y, z) in k) foreach (var w in new[] { x, y, z }) for (var b = 0; b < 8; b++) { h ^= (byte)(w >> (8 * b)); h *= 1099511628211UL; }
                sum += h; xor ^= h;
            }
            return $"{n} triangles, {m2:0.000} m2, hash {sum:x16}/{xor:x16}";
        }

        private void T51Asked(Vector3 centre)
        {
            var why = _t51Why; _t51Why = "called from outside";
            var (turn, area) = T51Fight();
            var now = new System.Collections.Generic.HashSet<(int cx, int cz)>();
            if (Streamer != null) foreach (var key in Streamer.Built) now.Add(key);
            var added = new System.Collections.Generic.List<string>(); var removed = new System.Collections.Generic.List<string>();
            foreach (var key in now) if (!_t51Chunks.Contains(key)) added.Add($"{key.cx},{key.cz}");
            foreach (var key in _t51Chunks) if (!now.Contains(key)) removed.Add($"{key.cx},{key.cz}");
            var live = Streamer != null && Streamer.PlaceSpawner != null ? Streamer.PlaceSpawner.LiveCount : -1;
            string Few(System.Collections.Generic.List<string> l) => l.Count == 0 ? "none" : string.Join(" ", l.GetRange(0, System.Math.Min(8, l.Count))) + (l.Count > 8 ? $" (+{l.Count - 8})" : "");
            var tp = Target != null ? Target.position : centre;
            var inner = Size / 2 - Margin;
            var off = Builds > 0 ? $"({tp.x - Area.center.x:0.00}, {tp.z - Area.center.z:0.00}) m from the inner area's centre ({Area.center.x:0.0}, {Area.center.z:0.0}), inner half {inner:0.0} m"
                                 : "no area built yet";
            var before = area != null ? T51Hash(area) : "no fight";
            if (_t51Pending != null) T51Write($"TRACE51n: the build asked at f{_t51Frame} asked again before it landed");
            _t51Pending = turn; _t51Frame = Time.frameCount; _t51CarvesAt = T51Carves();
            T51Write($"TRACE51n: rebuild asked f{Time.frameCount} ({Time.unscaledTime:0.00} s), builds so far {Builds}, why: {why}; the fight's turn: {turn}; "
                     + $"Seen(): chunks {_t51Chunks.Count} -> {now.Count} (added {Few(added)}; removed {Few(removed)}), places live {_t51Live} -> {live}; "
                     + $"target ({tp.x:0.00}, {tp.z:0.00}) {off}; centre asked ({centre.x:0.00}, {centre.z:0.00}); in the fight's area before: {before}");
            _t51Chunks.Clear(); foreach (var key in now) _t51Chunks.Add(key);
            _t51Live = live;
        }

        private void T51Landed()
        {
            var (turn, area) = T51Fight();
            T51Write($"TRACE51n: rebuild landed f{Time.frameCount} (asked f{_t51Frame}, +{Time.frameCount - _t51Frame}), builds {Builds}; the fight's turn: {turn}; "
                     + $"in the fight's area after: {(area != null ? T51Hash(area) : "no fight")}; "
                     + $"the fight's carves between the ask and the landing: {T51Carves().Cuts - _t51CarvesAt.Cuts} cut, {T51Carves().Clears - _t51CarvesAt.Clears} cleared");
            _t51Pending = null;
        }
    }
}
