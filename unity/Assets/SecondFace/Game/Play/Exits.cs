using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Quest;
using SecondFace.Core.Scene;
using SecondFace.Core.State;
using SecondFace.Core.World;
using SecondFace.Game.World;
using SecondFace.Game.UI;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// The ways between the maps a place holds (a stair, a cage, a lift, a loop's halt, a shelter's door), in the open world:
    /// walking into one whose condition holds applies its effects and moves the walker to the map it leads to
    /// (<see cref="Walkabout.Move"/>: the short card, the party along); where they are set down it does not take them again
    /// until they have stepped out of it (Core <see cref="PlaceExits"/>). Its name is on it as on the other things of a place:
    /// a tap walks there. A shut one says so. The gates across the streets the story opens go as they open
    /// (<see cref="PlaceGate"/>). Checked a few times a second.
    /// </summary>
    public sealed class Exits : MonoBehaviour
    {
        public Walkabout Walkabout;
        public const float Tick = 0.2f;
        /// <summary>The exit taken last (tests read it).</summary>
        public string Taken { get; private set; }

        private readonly PlaceExits _exits = new();
        private readonly Dictionary<string, List<Way>> _ways = new();
        private readonly List<Way> _near = new();
        /// <summary>The shut ways the walker was told of: once, until they step away.</summary>
        private readonly HashSet<string> _told = new();
        private readonly Dictionary<GameObject, PlaceGate[]> _gates = new();
        private readonly Dictionary<string, Interactable> _shown = new();
        private float _next;
        private Vector3 _at;

        /// <summary>An exit and where its map stands (the middle of the map's floor, in the world's own terms).</summary>
        private sealed class Way
        {
            public PlaceExits.Area Area;
            public Vector3 Origin;
            public bool Holds(Vector3 at) => Mathf.Abs(at.y - Origin.y) < 2.5f && Area.Holds(at.x - Origin.x, at.z - Origin.z);
        }

        private PlaceSpawner Spawner => Walkabout?.Stage?.Streamer != null ? Walkabout.Stage.Streamer.PlaceSpawner : null;

        private void Start() { if (Walkabout != null) Walkabout.SetDown += _exits.Landed; }
        private void OnDestroy() { if (Walkabout != null) Walkabout.SetDown -= _exits.Landed; }

        private bool Open(PlaceExits.Area a) => a.Exit.If == null || Logic.Test(a.Exit.If, Walkabout.Game);

        /// <summary>The ways of a place's maps: its own and its cells' (kept: the maps do not change as the game runs).</summary>
        private List<Way> WaysOf(string place)
        {
            if (_ways.TryGetValue(place, out var list)) return list;
            _ways[place] = list = new List<Way>();
            var layout = Walkabout.Stage.World.Layout;
            if (!layout.Places.TryGetValue(place, out var info) || info.Centre == null) return list;
            var centre = Walkabout.Stage.World.PlaceCentreWorld(place);
            void Add(string id, Vector3 at)
            {
                if (id != null && Registry.Maps.TryGetValue(id, out var map)) list.AddRange(PlaceGates.Ways(map, layout).Select(a => new Way { Area = a, Origin = centre + at }));
            }
            Add(info.Map, Vector3.zero);
            foreach (var c in PlaceCells.Of(place)) Add(c.Map, new Vector3(c.X, c.Y, c.Z));
            return list;
        }

        private void Update()
        {
            if (Walkabout == null || Walkabout.Walker == null || Spawner == null || Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + Tick;
            if (Walkabout.Stage.World == null || !Walkabout.Stage.World.Ready) return;
            _near.Clear();
            foreach (var (id, place) in Spawner.Standing())
            {
                if (place == null) continue;
                var ways = WaysOf(id);
                _near.AddRange(ways);
                Dress(place, ways);
            }
            if (Walkabout.Busy) return;   // not while a conversation, a screen, a fight or a move is under way
            _at = WorldOrigin.ToWorld(Walkabout.Walker.transform.position);
            var taken = _exits.Step(_near.Select(w => w.Area), a => Of(a).Holds(_at), c => Logic.Test(c, Walkabout.Game));
            if (taken != null) { Take(taken); return; }
            foreach (var ground in _near.GroupBy(w => w.Area.Ground))
            {
                if (!ground.First().Holds(_at)) { _told.Remove(ground.Key); continue; }
                if (!ground.Any(w => Open(w.Area)) && _told.Add(ground.Key)) Walkabout.Say(PlaceExits.ShutLine(ground.First().Area.Exit, k => Strings.Get(k)));
            }
        }

        private Way Of(PlaceExits.Area a) => _near.First(w => w.Area == a);

        /// <summary>Through an exit: its effects, then the move.</summary>
        private void Take(PlaceExits.Area a)
        {
            Taken = a.Key;
            if (a.Exit.Effects != null) Walkabout.Fire(new TriggerDef { Id = a.Key, Effects = a.Exit.Effects });
            Walkabout.Move(new GotoOrder { Location = a.Exit.To.Location, Spawn = a.Exit.To.Spawn });
        }

        // ---- what is seen of them ----------------------------------------------------------------------------------

        /// <summary>A standing place's ways with their names on them, and its gates shut or gone as the story has them.</summary>
        private void Dress(GameObject place, List<Way> ways)
        {
            if (!_gates.TryGetValue(place, out var gates))
            {
                foreach (var gone in _gates.Keys.Where(g => g == null).ToList()) _gates.Remove(gone);
                _gates[place] = gates = place.GetComponentsInChildren<PlaceGate>(true);
                foreach (var m in place.GetComponentsInChildren<PlaceMarker>())
                {
                    if (m.Kind != "exit" || string.IsNullOrEmpty(m.Ref)) continue;
                    var here = ways.FirstOrDefault(w => w.Area.Map == m.Map && Near(w, m));
                    if (here == null || (_shown.TryGetValue(here.Area.Ground, out var there) && there != null)) continue;
                    var it = Interactable.Add(m.gameObject, here.Area.Key, "", Mathf.Clamp(Mathf.Min(here.Area.W, here.Area.D) / 2, 0.6f, 1.2f), 2f, "go");
                    it.Chosen += (_, _) => StartCoroutine(Go(here));
                    _shown[here.Area.Ground] = it;
                }
            }
            foreach (var g in gates)
            {
                if (g == null) continue;
                if (!string.IsNullOrEmpty(g.Door)) { Door(g); continue; }
                if (!string.IsNullOrEmpty(g.Thing))
                {
                    var thing = Registry.Maps.TryGetValue(g.Map, out var its) ? its.Stands?.Find(s => s.Id == g.Thing) : null;
                    var there = thing != null && Logic.Test(thing.If, Walkabout.Game);
                    if (g.gameObject.activeSelf != there) g.gameObject.SetActive(there);
                    continue;
                }
                var area = Registry.Maps.TryGetValue(g.Way.Substring(0, g.Way.IndexOf('#')), out var map) ? PlaceExits.Of(map).Find(a => a.Key == g.Way) : null;
                var shut = area != null && !Open(area);
                if (g.gameObject.activeSelf != shut) g.gameObject.SetActive(shut);
            }
            foreach (var w in ways)
            {
                // (two exits on one ground, a door's two states: the one that is open is named)
                if (!_shown.TryGetValue(w.Area.Ground, out var it) || it == null || (it.Id != w.Area.Key && !Open(w.Area))) continue;
                if (it.Id != w.Area.Key && ways.Any(o => o.Area.Key == it.Id && Open(o.Area))) continue;
                it.Id = w.Area.Key;
                it.Title = !string.IsNullOrEmpty(w.Area.Exit.Label) ? w.Area.Exit.Label : Registry.Maps[w.Area.Exit.To.Location].Name;
            }
        }

        /// <summary>A map's own door shut or open as the story has it, heard as it moves.</summary>
        private void Door(PlaceGate g)
        {
            var def = Registry.Maps.TryGetValue(g.Map, out var map) ? map.Doors?.Find(d => d.Id == g.Door) : null;
            if (def == null) return;
            if (g.Stand(Logic.Test(def.Shut, Walkabout.Game))) Sound.SoundService.Now?.Moment(g.Shut ? "gate_close" : "gate_open", g.transform.TransformPoint(g.Middle));
        }

        private static bool Near(Way w, PlaceMarker m)
        {
            var at = WorldOrigin.ToWorld(m.transform.position) - w.Origin;
            return Mathf.Abs(at.x - w.Area.X) < 0.5f && Mathf.Abs(at.z - w.Area.Z) < 0.5f;
        }

        /// <summary>A way tapped: the walker goes to it, and through if it is open (stepping in takes them; one they already
        /// stand in, where they were set down, is taken at the tap).</summary>
        private IEnumerator Go(Way way)
        {
            var walker = Walkabout.Walker;
            if (walker == null || Walkabout.Busy) yield break;
            var ground = way.Area.Ground;
            PlaceExits.Area OpenOne() => _near.Where(w => w.Area.Ground == ground && Open(w.Area)).Select(w => w.Area).FirstOrDefault();
            if (way.Holds(WorldOrigin.ToWorld(walker.transform.position)))
            {
                if (OpenOne() is { } through) Take(through); else Walkabout.Say(PlaceExits.ShutLine(way.Area.Exit, k => Strings.Get(k)));
                yield break;
            }
            var goal = WorldOrigin.ToUnity(way.Origin + new Vector3(way.Area.X, 0.2f, way.Area.Z));
            if (!walker.GoTo(goal)) { Walkabout.Say(Strings.Get("loot.cannot_reach")); yield break; }
        }
    }
}
