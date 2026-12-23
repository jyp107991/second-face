using SecondFace.Core.Content;
using SecondFace.Core.State;
using SecondFace.Core.World;
using SecondFace.Game.UI;
using SecondFace.Game.World;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// A journey broken off on the road (Core <see cref="Journey"/>, P12), in the open world: there is no roadside map to
    /// load. The stop is a place of its own put down at that point of the real road, turned the way the player was going,
    /// with nothing in it but the people who are there; they stand, talk and fight as a town's people do
    /// (<see cref="PeopleService"/> reads them from the stop's markers). Whoever wants the player speaks to them once they
    /// are set down; when that is over the player is asked, once, whether to go on, and the map offers it after that.
    /// Walking off into the country leaves the journey behind.
    /// </summary>
    public sealed class RoadStops : MonoBehaviour
    {
        /// <summary>How far clear of a town a stop is, and how far the player goes from one before the journey is given up (m).</summary>
        public const float Clear = 60f, Forget = 220f;
        /// <summary>After the player is set down, before anyone speaks; and after all is quiet, before the question (s).</summary>
        public const float Breath = 0.8f, Quiet = 1.5f;

        public Walkabout Walkabout;
        /// <summary>The stop standing now (null when none).</summary>
        public RoadStop Stop { get; private set; }
        /// <summary>Its place in the world (null when none).</summary>
        public GameObject Place { get; private set; }

        private float _calm;

        /// <summary>Where the player stands at a stop, in the world's own terms, facing the way they were going (null when the road
        /// has no dry ground for one: the journey goes on).</summary>
        public static WorldSpot Spot(WorldService world, RoadStop stop)
        {
            if (Pose(world, stop) is not { } p) return null;
            return new WorldSpot
            {
                X = p.At.x, Y = p.At.y, Z = p.At.z, Yaw = p.Yaw, CamYaw = p.Yaw + 20f, CamPitch = 50f, CamDistance = 20f,
            };
        }

        private static (Vector3 At, float Yaw)? Pose(WorldService world, RoadStop stop)
        {
            if (world == null || !world.Ready) return null;
            var map = Registry.Maps.TryGetValue(stop.Map, out var m) ? m : null;
            var ahead = map != null ? (float)Journey.Offset(map, "far").On : 20f;
            bool Dry(float x, float z) => world.Gen.Natural(x, z) > world.Water.LevelAt(x, z).level + 0.4f;
            bool Stands(float margin, float x, float z)
            {
                foreach (var p in world.Layout.Places.Values) if (p.Contains(x, z, margin)) return false;
                // (dry where the player stands and all about, as far as the furthest of them)
                for (var a = 0; a < 8; a++)
                    if (!Dry(x + Mathf.Cos(a * Mathf.PI / 4) * ahead, z + Mathf.Sin(a * Mathf.PI / 4) * ahead)) return false;
                return Dry(x, z);
            }
            var at = Journey.Point(world.Layout, stop.LegFrom, stop.LegTo, stop.Along, (x, z) => Stands(Clear, x, z))
                     ?? Journey.Point(world.Layout, stop.LegFrom, stop.LegTo, stop.Along, (x, z) => Stands(ahead, x, z));
            if (at is not { } q) return null;
            return (new Vector3(q.X, world.Gen.Natural(q.X, q.Z), q.Z), Mathf.Atan2(q.DirX, q.DirZ) * Mathf.Rad2Deg);
        }

        /// <summary>Puts the game's stop in the world, or takes the last one away: called as the walker is set down, before
        /// the places' people are brought.</summary>
        public void Raise(GameState g)
        {
            var spawner = Walkabout.Stage != null && Walkabout.Stage.Streamer != null ? Walkabout.Stage.Streamer.PlaceSpawner : null;
            if (Stop != null && spawner != null) spawner.Take(Stop.Map);
            Stop = null; Place = null; _calm = 0f;
            var stop = Journey.Stopped(g);
            Journey.Register(stop);
            if (stop == null || spawner == null || !Registry.Maps.TryGetValue(stop.Map, out var map)) return;
            if (Pose(Walkabout.Stage.World, stop) is not { } pose) { Journey.Keep(g, null); Journey.Register(null); return; }
            Place = new GameObject("road_" + stop.Encounter);
            Place.transform.SetPositionAndRotation(WorldOrigin.ToUnity(pose.At), Quaternion.Euler(0f, pose.Yaw, 0f));
            foreach (var spot in map.Spots) Mark(map, "spot", spot.Key, spot.Key);
            foreach (var n in stop.Npcs) Mark(map, "npc", n.Id ?? n.Def, n.Spot);
            Stop = stop;
            spawner.Put(stop.Map, Place);
        }

        private void Mark(SecondFace.Core.Scene.MapDef map, string kind, string id, string spot)
        {
            var (on, right) = Journey.Offset(map, spot);
            var m = new GameObject(kind + "_" + id).AddComponent<PlaceMarker>();
            m.Kind = kind; m.Id = id;
            m.transform.SetParent(Place.transform, false);
            m.transform.localPosition = new Vector3((float)right, 0f, (float)on);
            // (towards the traveller)
            var to = -m.transform.localPosition; to.y = 0f;
            if (to.sqrMagnitude > 0.01f) m.transform.localRotation = Quaternion.LookRotation(to);
        }

        /// <summary>The ground is in: everyone's post set on it.</summary>
        public void Ground()
        {
            if (Place == null) return;
            foreach (var m in Place.GetComponentsInChildren<PlaceMarker>())
            {
                var p = m.transform.position;
                p.y = Walkabout.Stage.Ground(p, p.y);
                m.transform.position = p;
            }
        }

        /// <summary>The meeting under way (its stop, and when it is given up), until it is one.</summary>
        private (RoadStop Stop, float Until)? _meeting;
        private const float MeetWithin = 45f;

        private void Update()
        {
            var w = Walkabout;
            if (Stop == null || w == null || w.Walker == null || w.Game == null || !w.Begun) return;
            // (met once their word is open, Opened, or the fight is on, or when nobody could come: put away on the way to it, the game had them met)
            if (_meeting is { } by && by.Stop == Stop && (w.Combat != null && w.Combat.Active || Time.time > by.Until)) Met();
            if (!w.Placed || w.Paused || w.Busy || w.Conversation is { IsOpen: true } || UIService.Instance is { Top: not null }) { _calm = 0f; return; }
            if (Place == null || w.Game.World.Trip == null) { Raise(w.Game); return; }
            var off = w.Walker.transform.position - Place.transform.position; off.y = 0f;
            if (off.magnitude > Forget)
            {
                // the country is open: the player has gone their own way
                Journey.Keep(w.Game, null);
                w.Game.LocationId = w.Here()?.Id ?? Stop.LegFrom;
                Raise(w.Game);
                return;
            }
            _calm += Time.deltaTime;
            if (Stop.Spotted)
            {
                // the player saw them first (Core RoadStop.Spotted): they may still go round, and nobody the wiser
                if (_calm < Breath) return;
                Stop.Spotted = false;
                Journey.Keep(w.Game, Stop);
                _calm = 0f;
                Journey.Ask(Strings.Get("road.spotted"), Strings.Get("road.round"), Strings.Get("road.meet"));
                w.OpenTree(Journey.Question, "");
            }
            else if (!Stop.Met)
            {
                if (_calm < Breath || _meeting?.Stop == Stop) return;
                _meeting = (Stop, Time.time + MeetWithin);
                w.Meet(Stop);
            }
            else if (!Stop.Asked && _calm > Quiet)
            {
                Stop.Asked = true;
                Journey.Keep(w.Game, Stop);
                Journey.Ask(Strings.Get("road.go_on", PlaceName(Stop.To), Hours(Journey.HoursLeft(w.Game, Registry.WorldMap, Stop))), Strings.Get("road.yes"), Strings.Get("road.no"));
                w.OpenTree(Journey.Question, "");
            }
        }

        /// <summary>A talk has opened: when it is the stop's own, the meeting is had (told as it opens, not looked for: one shut again at once
        /// was not seen, and the way on was offered 45 s later; anybody else's talk near a stop counted as the meeting).</summary>
        public void Opened(string tree)
        {
            if (Stop != null && !Stop.Met && !Stop.Spotted && tree == Stop.Dialogue) Met();
        }

        private void Met()
        {
            Stop.Met = true;
            if (Journey.Stopped(Walkabout.Game) != null) Journey.Keep(Walkabout.Game, Stop);
            _meeting = null; _calm = 0f;
        }

        /// <summary>A place's name as the player knows it.</summary>
        public static string PlaceName(string id) =>
            id == null ? "" : Registry.WorldMap.Locations.TryGetValue(id, out var l) && !string.IsNullOrEmpty(l.Name) ? l.Name
                : Registry.Maps.TryGetValue(id, out var m) && !string.IsNullOrEmpty(m.Name) ? m.Name : id;

        private static string Hours(double h) => h < 1 ? Strings.Get("map.under_hour") : Strings.Get("map.hours", Mathf.RoundToInt((float)h));
    }
}
