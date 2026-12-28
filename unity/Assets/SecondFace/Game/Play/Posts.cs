using System.Collections;
using System.Collections.Generic;
using SecondFace.Game.World;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// The people of a place stand at their post the way the place has them stand: the keeper to the counter, the guard to the road (V206; Core
    /// <see cref="Core.World.Headings"/>, written on the place's markers). To 2026-12-28 nothing read it: whoever was put down stood any way at all, and
    /// whoever came stood as they had walked. One put there (a place come near, a rest, a load) is turned at once; one who walked up, or whom
    /// a talk had turned, turns after a moment, as people turn. Whoever is with somebody (<see cref="Together"/>), sits, walks a round, is spoken
    /// to or fights is left alone.
    /// </summary>
    // (7: after the sitters' at 5, before the gestures' at 10)
    [DefaultExecutionOrder(7)]
    public sealed class Posts : MonoBehaviour
    {
        /// <summary>Seconds between two looks round; how far off their way they are let be (degrees); how long somebody stands before they turn back to it.</summary>
        public const float Tick = 0.4f, Off = 20f, Settled = 2f;

        public Walkabout Walkabout;
        private readonly Dictionary<Townsperson, Vector3> _was = new();
        private readonly Dictionary<Townsperson, float> _since = new();
        private readonly HashSet<Townsperson> _put = new(), _turning = new();
        private readonly Dictionary<GameObject, Dictionary<(string, string, string), PlaceMarker>> _markers = new();
        private readonly List<Townsperson> _gone = new();
        private readonly List<GameObject> _left = new();
        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private float _at;

        private void Update()
        {
            if (Walkabout == null || Walkabout.People == null || Time.time < _at) return;
            _at = Time.time + Tick;
            Look();
        }

        private void Look()
        {
            foreach (var p in Walkabout.People.StandingPeople)
            {
                var at = p.transform.position;
                if (!_was.TryGetValue(p, out var was) || Flat(was, at) > 2f) _put.Add(p);
                _was[p] = at;
                if (!Stands(p)) { _since.Remove(p); if (p.Inside || p.Held || Flat(at, p.Target) > Townsfolk.Arrived + 0.1f) _put.Remove(p); continue; }
                if (!_since.TryGetValue(p, out var since)) _since[p] = since = Time.time;
                if (Way(p) is not { } way) { _put.Remove(p); continue; }
                if (Mathf.Abs(Mathf.DeltaAngle(p.transform.eulerAngles.y, way)) <= Off) { _put.Remove(p); continue; }
                if (_put.Remove(p)) { p.transform.rotation = Quaternion.Euler(0f, way, 0f); continue; }
                if (Time.time - since < Settled || _turning.Contains(p) || With(p)) continue;
                StartCoroutine(Turn(p, way));
            }
            _gone.Clear();
            foreach (var p in _was.Keys) if (p == null) _gone.Add(p);
            foreach (var p in _gone) { _was.Remove(p); _since.Remove(p); _put.Remove(p); _turning.Remove(p); }
        }

        private IEnumerator Turn(Townsperson p, float way)
        {
            // (a sequence in flight that keeps Unity points across frames: the floating origin waits for it)
            var hold = WorldOrigin.Hold("a turn to a post", 30f);
            _turning.Add(p);
            try
            {
                var turn = Walkabout.FaceBody(p.transform, p.transform.position + Quaternion.Euler(0f, way, 0f) * Vector3.forward);
                while (p != null && Stands(p) && !With(p) && turn.MoveNext()) yield return null;
            }
            finally { WorldOrigin.Release(hold); _turning.Remove(p); }
        }

        private bool With(Townsperson p) => Walkabout.Together != null && Walkabout.Together.With(p) != null;

        /// <summary>At their place and on their feet, and nobody else's just now.</summary>
        private static bool Stands(Townsperson p) => !p.Inside && !p.Held && p.gameObject.activeInHierarchy && p.Animator != null && p.Entry?.Activity != "patrol"
            && !Sitters.Sits(p) && !Combat.Holds(p.Agent) && Flat(p.transform.position, p.Target) <= Townsfolk.Arrived + 0.1f && p.Animator.GetFloat(SpeedId) < 0.05f
            && (p.Agent == null || !p.Agent.enabled || !p.Agent.isOnNavMesh || !p.Agent.hasPath);

        /// <summary>The way they stand where the hour has them (degrees; null: any): their post's own where that is their post, else the spot's.</summary>
        public float? Way(Townsperson p)
        {
            if (p.Map == null) return null;
            var home = Flat(p.Target, p.Post) < 0.3f ? Marker(p, "npc", p.Id) : null;
            var m = home != null && home.Turned ? home : p.Entry?.Spot != null ? Marker(p, "spot", p.Entry.Spot) : null;
            return m != null && m.Turned ? m.transform.eulerAngles.y : (float?)null;
        }

        private PlaceMarker Marker(Townsperson p, string kind, string id)
        {
            var spawner = Walkabout.People.Spawner;
            if (spawner == null || id == null) return null;
            PlaceMarker stop = null;   // (a marker that names no map is a stop's by the road: only where no place of theirs has one)
            foreach (var (_, place) in spawner.Standing())
            {
                if (place == null) continue;
                if (!_markers.TryGetValue(place, out var of))
                {
                    of = _markers[place] = new Dictionary<(string, string, string), PlaceMarker>();
                    foreach (var m in place.GetComponentsInChildren<PlaceMarker>()) if (m.Kind is "npc" or "spot") of[(m.Map ?? "", m.Kind, m.Id)] = m;
                    _left.Clear();
                    foreach (var k in _markers.Keys) if (k == null) _left.Add(k);
                    foreach (var k in _left) _markers.Remove(k);
                }
                if (of.TryGetValue((p.Map.Id, kind, id), out var at) && at != null) return at;
                if (of.TryGetValue(("", kind, id), out at) && at != null) stop = at;
            }
            return stop;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            _was.Clear(); _since.Clear(); _put.Clear(); _turning.Clear();
        }

        private static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }
    }
}
