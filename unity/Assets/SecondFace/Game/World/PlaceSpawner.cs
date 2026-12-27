using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace SecondFace.Game.World
{
    /// <summary>
    /// Puts the built places in the world round the focus (BUILD_PLAN §6.A.4–A.5): a place whose footprint comes within
    /// <see cref="ShowWithin"/> m of the focus is instantiated by address at its centre on its pad's level, and released
    /// beyond <see cref="DropBeyond"/> (the band between stops flicker at the edge). One instantiation in flight at a time.
    /// </summary>
    public sealed class PlaceSpawner : MonoBehaviour
    {
        public WorldService World;
        public PlaceSet Places;
        /// <summary>Cuts the terrain over a place's tunnel mouths (<see cref="PlaceHole"/>) while it stands.</summary>
        public WorldStreamer Streamer;
        public float ShowWithin = 600f, DropBeyond = 800f;

        private readonly Dictionary<string, AsyncOperationHandle<GameObject>> _live = new();
        private AsyncOperationHandle<GameObject>? _pending;
        private string _pendingId;
        private Transform _root;

        /// <summary>A place has been put in the world (its id, its instance): its people and things can be brought.</summary>
        public event System.Action<string, GameObject> Shown;
        /// <summary>A place is about to be taken away (its id, its instance, still there).</summary>
        public event System.Action<string, GameObject> Dropping;

        /// <summary>A place is about to be said to have come (its id): what is in it can still be settled before anyone looks
        /// (a ruin's people and salvage, Core Ruins).</summary>
        public System.Action<string> Coming;

        // places made while playing (a stop on a road: RoadStops): no prefab, no footprint of the world's
        private readonly Dictionary<string, GameObject> _made = new();

        /// <summary>Puts a place made at run time among the standing ones (it moves with the world, as they do).</summary>
        public void Put(string id, GameObject place)
        {
            Take(id);
            if (_root == null) _root = WorldOrigin.Contain(new GameObject("Places")).transform;
            place.transform.SetParent(_root, true);
            _made[id] = place;
        }

        /// <summary>Takes a place put in by <see cref="Put"/> away.</summary>
        public void Take(string id)
        {
            if (!_made.TryGetValue(id, out var place)) return;
            if (place != null) { Dropping?.Invoke(id, place); Destroy(place); }
            _made.Remove(id);
        }

        /// <summary>The places standing in the world now.</summary>
        public IEnumerable<(string Id, GameObject Place)> Standing()
        {
            foreach (var kv in new List<KeyValuePair<string, GameObject>>(_made))
                if (kv.Value != null) yield return (kv.Key, kv.Value);
            foreach (var id in new List<string>(_live.Keys))
                if (Instance(id) is { } go) yield return (id, go);
        }

        /// <summary>No instantiation in flight.</summary>
        public bool Idle => _pending == null;
        public bool IsShown(string id) => _made.ContainsKey(id) || _live.TryGetValue(id, out var h) && h.IsDone && h.Status == AsyncOperationStatus.Succeeded;
        public GameObject Instance(string id) => _made.TryGetValue(id, out var made) ? made : IsShown(id) ? _live[id].Result : null;
        public int LiveCount => _live.Count;
        private (double X, double Z) _pendingStamp;

        private void Update()
        {
            if (World == null || !World.Ready || Places == null) return;
            if (_pending is { } p)
            {
                if (!p.IsDone) return;
                _pending = null;
                if (p.Status != AsyncOperationStatus.Succeeded) Debug.LogWarning($"PlaceSpawner: {p.OperationException?.Message}");
                else
                {
                    // (a rebase while it loaded: placed where the world now is)
                    p.Result.transform.position += WorldOrigin.Since(_pendingStamp);
                    Ready(p.Result);
                    Coming?.Invoke(_pendingId);
                    Shown?.Invoke(_pendingId, p.Result);
                }
            }
            var focus = World.FocusWorld;
            foreach (var e in Places.Entries)
            {
                if (!World.Layout.Places.TryGetValue(e.Id, out var info)) continue;
                var d = Distance(info, focus);
                if (d <= ShowWithin && !_live.ContainsKey(e.Id))
                {
                    var at = WorldOrigin.ToUnity(info.Centre[0], World.Gen.Pad(info).level, info.Centre[1]);
                    if (_root == null) _root = WorldOrigin.Contain(new GameObject("Places")).transform;
                    _pendingStamp = WorldOrigin.Stamp;
                    var h = Addressables.InstantiateAsync(e.Address, at, Quaternion.identity, _root);
                    _live[e.Id] = h;
                    _pending = h;
                    _pendingId = e.Id;
                    return;
                }
                if (d > DropBeyond && _live.TryGetValue(e.Id, out var live))
                {
                    if (Instance(e.Id) is { } gone) Dropping?.Invoke(e.Id, gone);
                    if (live.IsValid()) Addressables.ReleaseInstance(live);
                    _live.Remove(e.Id);
                    if (Streamer != null) Streamer.SetHoles(e.Id, null);
                }
            }
        }

        /// <summary>A place just put in: it learns the world's focus (to open its buildings) and cuts its holes.</summary>
        private void Ready(GameObject place)
        {
            if (place.TryGetComponent<PlaceInteriors>(out var interiors)) interiors.World = World;
            if (Streamer == null) return;
            var holes = new List<Rect>();
            // (the world's own metres, as the ground is cut in: in the engine's, once the world was re-centred on the player no place's water or
            // way down was cut at all, 2026-12-27)
            var o = WorldOrigin.ToWorld(place.transform.position);
            foreach (var h in place.GetComponentsInChildren<PlaceHole>(true))
                holes.Add(new Rect(h.Area.x + o.x, h.Area.y + o.z, h.Area.width, h.Area.height));
            if (holes.Count > 0) Streamer.SetHoles(place.name.Replace("(Clone)", ""), holes);
        }

        /// <summary>From the focus to the nearest point of the place's footprint, metres (0 inside).</summary>
        private static float Distance(SecondFace.Core.World.PlaceInfo p, Vector3 focus)
        {
            float dx = Mathf.Max(0, Mathf.Abs(focus.x - p.Centre[0]) - p.Size[0] / 2), dz = Mathf.Max(0, Mathf.Abs(focus.z - p.Centre[1]) - p.Size[1] / 2);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private void OnDestroy()
        {
            foreach (var h in _live.Values) if (h.IsValid()) Addressables.ReleaseInstance(h);
            _live.Clear();
        }
    }
}
