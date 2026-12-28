using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Npc;
using SecondFace.Core.Scene;
using SecondFace.Core.World;
using SecondFace.Game.People;
using SecondFace.Game.UI;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.AI;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// The closing pages in the world (the content's <c>slide</c>; Core <see cref="Epilogue"/> has the rules). Each page's
    /// picture is made where it happens: the last picture is held over the world (<see cref="StillScreen"/>) while the place
    /// streams in behind it, its hour and weather are set, the people of the page and the player, some years on, stand about
    /// the spot, and the camera looks down on them from the overhead game camera's own range (<see cref="Pitch"/>), framed in
    /// the part of the screen the page leaves free; then the picture goes down into the dark, the next comes up, and the words
    /// with it. After <see cref="Bound"/> seconds it comes up with what is there.
    /// <para>From the first picture to the last the walk is laid by: the walker, the party and the clock are kept as they were
    /// (<see cref="Walkabout.Snapshot"/> of that moment is what a save holds), and nothing of the world's own happens. The
    /// pages end one way, the credits and the title (<see cref="Bootstrap"/>); a load or a quit on any page puts the world back
    /// first (<see cref="Stop"/>), and a game saved between two pages goes on with the next.</para>
    /// </summary>
    // (after Cinemachine's brain, 100, which is off meanwhile: the pages move the camera themselves)
    [DefaultExecutionOrder(110)]
    public sealed class ClosingPages : MonoBehaviour
    {
        /// <summary>The picture goes down into the dark and the next comes up (s).</summary>
        public const float Down = 0.4f, Up = 0.6f;
        /// <summary>The longest a picture is waited for (s); after this and a little more it comes up whatever has happened.</summary>
        public const float Bound = 12f;
        /// <summary>The view: the closer end of the game rig's pitch, its lens, and how near and far it stands (m).</summary>
        public const float Pitch = 40f, Nearest = 7.5f, Furthest = 16f;
        /// <summary>The slow drift round the people, to either side (degrees), and how long it takes (s).</summary>
        public const float Drift = 5f, DriftSeconds = 40f;
        /// <summary>The share of the screen left of the page, and where the people stand on its height.</summary>
        public const float Frame = 0.54f, Line = 0.46f;

        public Walkabout Walkabout;

        /// <summary>The pages have begun and the walk is laid by.</summary>
        public bool On { get; private set; }
        /// <summary>A picture is being made (the page is held back until it is up).</summary>
        public bool Making { get; private set; }
        /// <summary>The picture asked for last.</summary>
        public SlideOrder Order { get; private set; }
        /// <summary>Its place in the world (null in open country).</summary>
        public PlaceInfo Place { get; private set; }
        /// <summary>The people standing in it, by id (the player's is "pc"), and who was to be in it.</summary>
        public IReadOnlyList<(string Id, GameObject Body)> Bodies => _bodies;
        public int Wanted { get; private set; }
        /// <summary>Where it is set (its spot, on the ground).</summary>
        public Vector3 Spot => _anchor != null ? _anchor.position : Vector3.zero;
        /// <summary>How long the last picture took from being asked for to coming up (s).</summary>
        public float Took { get; private set; }
        public StillScreen Still { get; private set; }

        private readonly List<(string Id, GameObject Body)> _bodies = new();
        private Transform _root, _anchor;
        private DialoguePanel _page;
        private Coroutine _making;
        private System.Func<string, bool> _elsewhere;
        private double _minutes;
        private WeatherKind? _force;
        private bool _over, _framed;
        private float _asked, _quiet, _since, _yaw, _pitch, _distance, _lift;
        private int _again;
        private NavMeshPath _path;

        private Transform Root
        {
            get
            {
                if (_root != null) return _root;
                _root = WorldOrigin.Contain(new GameObject("closing pages")).transform;
                _root.SetParent(transform, false);
                _anchor = new GameObject("spot").transform;
                _anchor.SetParent(_root, false);
                return _root;
            }
        }

        // ---- the pages' turning ------------------------------------------------------------------------------------------

        /// <summary>A page asks for its picture (raised as the page is entered, before it is on the screen).</summary>
        public void Show(SlideOrder order)
        {
            var w = Walkabout;
            if (order == null || UIService.Instance == null || w == null || w.Stage == null || !w.Stage.Raised || w.Walker == null) return;
            if (!On) Begin();
            Still.Hold(w.Stage.Camera);
            Still.Dark = 0f;
            Order = order;
            _asked = Time.realtimeSinceStartup;
            Making = true;
            if (_making != null) StopCoroutine(_making);
            _making = StartCoroutine(Make(order));
        }

        /// <summary>The page is on the screen: it is kept back while its picture is made (one with no picture of its own, the
        /// last, opens at once over the last picture).</summary>
        public void Page(DialoguePanel page)
        {
            if (!On) return;
            _page = page;
            _again = 0;
            if (Making && page != null) page.Held = true;
        }

        /// <summary>The last page has been turned: the picture stays behind the credits.</summary>
        public void Over() => _over = true;

        /// <summary>The walk laid by.</summary>
        private void Begin()
        {
            var w = Walkabout;
            w.Snapshot();   // (where the walker is and when: what the saves made between the pages hold)
            Still = UIService.Instance.Open(new StillScreen());
            Still.Hold(w.Stage.Camera);
            On = true;
            _over = false;
            _framed = false;
            _minutes = w.Game.Minutes;
            _force = w.Stage.Sky != null ? w.Stage.Sky.Force : null;
            w.Pause(true);
            if (w.Pad != null) w.Pad.enabled = false;
            w.Walker.gameObject.SetActive(false);
            if (w.Party != null) { w.Party.Clear(); w.Party.enabled = false; }
            _elsewhere = Townsfolk.Elsewhere;
            Townsfolk.Elsewhere = id => InPicture(id) || (_elsewhere != null && _elsewhere(id));
            WorldOrigin.Keeper.Leader = null;   // (the world is brought about each picture instead)
            _ = Root;
        }

        private bool InPicture(string id) => _bodies.Any(b => b.Id == id);

        /// <summary>The world back as the walk left it: its hour, its weather, and round where the walker stands. The walker
        /// themselves stay laid by: whoever stops the pages is about to set them down anew (a load) or take them away (the
        /// title).</summary>
        public void Stop()
        {
            if (!On) return;
            On = false;
            Making = false;
            var w = Walkabout;
            if (_making != null) StopCoroutine(_making);
            _making = null;
            Strike();
            Townsfolk.Elsewhere = _elsewhere;
            _elsewhere = null;
            if (_page != null) _page.Held = false;
            _page = null;
            if (Still != null && Still.IsOpen) Still.UI.Dismiss(Still);
            Still = null;
            Place = null;
            if (w.Stage.Clock != null) w.Stage.Clock.Minutes = _minutes;
            if (w.Stage.Sky != null) { w.Stage.Sky.Force = _force; w.Stage.Sky.Apply(); }
            if (w.Party != null) w.Party.enabled = true;
            if (w.Pad != null) w.Pad.enabled = true;
            if (w.Walker != null)
            {
                WorldOrigin.Rebase(WorldOrigin.ShiftFor(w.Walker.transform.position));
                w.Stage.World.Focus = w.Walker.transform.position;
                if (w.Nav != null) w.Nav.Target = w.Walker.transform;
                if (w.People != null) w.People.Focus = w.Walker.transform;
            }
            w.Pause(false);
        }

        private void OnDestroy()
        {
            if (On) Townsfolk.Elsewhere = _elsewhere;
        }

        // ---- a picture ------------------------------------------------------------------------------------------------------

        private float Left => Bound - (Time.realtimeSinceStartup - _asked);

        private IEnumerator Make(SlideOrder o)
        {
            var w = Walkabout;
            var stage = w.Stage;
            yield return null;   // (the choice that turned the page runs to its end)
            Strike();
            _framed = false;
            // the world about the picture's spot, at its hour and in its weather
            var world = Where(o, out var place, out var along);
            Place = place != null && stage.World.Layout.Places.TryGetValue(place, out var info) ? info : null;
            WorldOrigin.Rebase(WorldOrigin.ShiftFor(WorldOrigin.ToUnity(world)));
            _anchor.position = WorldOrigin.ToUnity(world);
            if (w.People != null) w.People.Focus = _anchor;
            // (the walked ground is made once its place stands: begun at once it was made two or three times over while the place was still coming in, each a
            // whole one since V152, and on the runner all eleven pages of an ending came up unfinished, V167)
            if (w.Nav != null) w.Nav.Target = null;
            if (stage.Clock != null) stage.Clock.SetHour(Epilogue.Hour(o.Light) ?? Epilogue.Hour(null).Value);
            if (stage.Sky != null) { stage.Sky.Force = Epilogue.Weather(o.Weather) ?? WeatherKind.Clear; stage.Sky.Apply(); }
            var built = place != null && w.Built(place);
            yield return stage.WaitAround(_anchor.position, built ? place : null, Mathf.Max(1f, Left - 4f));
            // the spot itself, now that the place stands
            var marker = Marker(o, place);
            var at = marker != null ? marker.transform.position : _anchor.position;
            if (marker == null)
            {
                // (a room nobody can stand in yet is looked for in the place it belongs to, where its life is)
                if (built && !Own(o, place) && (stage.Heart(place) ?? stage.Marker(place, "spawn")?.transform.position) is { } heart) at = heart;
                at.y = stage.Ground(at, at.y);
            }
            _anchor.position = at;
            stage.World.Focus = at;
            if (w.Nav != null) w.Nav.Target = _anchor;
            while (w.Nav != null && !w.Nav.Settled && Left > 3f) yield return null;
            while (w.People != null && w.People.Settling && Left > 3f) yield return null;
            var walkable = w.Nav != null && w.Nav.Ready && NavMesh.SamplePosition(at, out var hit, 2f, NavMesh.AllAreas) ? hit.position : (Vector3?)null;
            if (walkable is { } on) { at = on; _anchor.position = at; stage.World.Focus = at; }
            for (var i = 0; i < 2 && Left > 0f; i++) yield return new WaitForSecondsRealtime(0.1f);   // (the building about it opens)
            // who is in it, where the camera stands, and how they stand to it
            var who = Epilogue.Cast(o, w.Game);
            if (o.Years != null) who.Insert(0, "pc");
            Wanted = who.Count; Planned = false;
            var folk = w.People != null ? w.People.StandingPeople.Where(p => p != null && p.gameObject.activeInHierarchy).ToList() : new List<Townsperson>();
            foreach (var p in folk.Where(p => p.Def != null && who.Contains(p.Def.Id)).ToList()) { Townsfolk.PutAway(p); folk.Remove(p); }
            View(o, place, who.Count, along);
            List<(float X, float Z)> About() => folk.Where(p => p != null).Select(p => p.transform.position - at).Where(d => d.x * d.x + d.z * d.z < 64f && Mathf.Abs(d.y) < 2f).Select(d => (d.x, d.z)).ToList();
            var others = About();
            var stands = walkable != null ? (System.Func<float, float, bool>)((x, z) => Walks(at, x, z)) : Epilogue.Near(Free(Drawn(o, place, marker), (x, z) => On(at + new Vector3(x, 0f, z)), LooseThings.About(at, Epilogue.Reach + 1f)));
            var whole = w.Nav == null || (walkable != null && w.Nav.Settled);
            var set = Epilogue.Arrange(who.Count, _yaw + 180f, stands, Epilogue.Seed(o), others);
            // (off the walked ground by less than their own half-width they stand on its edge, else on the floor where they are)
            Vector3 On(Vector3 p)
            {
                if (walkable == null) { p.y = marker != null ? at.y : stage.Ground(p, at.y); return p; }
                return !NavMesh.SamplePosition(p, out var h, 1.5f, NavMesh.AllAreas) ? p : Flat(h.position, p) < PlaceNav.AgentRadius ? h.position : new Vector3(p.x, h.position.y, p.z);
            }
            if (set.Count < who.Count) Debug.LogWarning($"ClosingPages: {o.Slide}/{o.Variant} at {o.Place}/{o.Spot} has room for {set.Count} of {who.Count}");
            for (var i = 0; i < set.Count; i++)
            {
                var p = On(at + new Vector3(set[i].X, 0f, set[i].Z));
                var body = who[i] == "pc" ? Player(o.Years ?? 0, p, set[i].Yaw) : Person(who[i], p, set[i].Yaw, who.Count > 1);
                if (body == null) { Debug.LogWarning($"ClosingPages: no body for {who[i]}"); continue; }
                _bodies.Add((who[i], body));
                if (Left > 1.5f) yield return null;   // (a body a frame: the held picture goes on drifting)
            }
            // (a machine too slow for the walked ground to be whole when they were set out, or to be there at all: its furniture was not cut out of it
            // yet, or they were set out by the map's plan, which knows none, and one of eight stood in it, 2026-12-27. Once it is whole they are
            // set out again by the same rule, before anyone sees them)
            if (!whole && who.Count > 0)
            {
                var planned = walkable == null; Planned = planned;
                while (!w.Nav.Settled && Left > 0.5f) yield return null;
                var moved = 0; var again = 0;
                if (w.Nav.Settled && NavMesh.SamplePosition(at, out var under, 2f, NavMesh.AllAreas))
                {
                    if (planned) { at = under.position; walkable = at; _anchor.position = at; stage.World.Focus = at; others = About(); }
                    var anew = Epilogue.Arrange(who.Count, _yaw + 180f, (x, z) => Walks(at, x, z), Epilogue.Seed(o), others);
                    again = anew.Count;
                    if (anew.Count >= set.Count && _bodies.Count == set.Count) Planned = false;
                    if (anew.Count >= set.Count && _bodies.Count == set.Count)
                        for (var i = 0; i < set.Count; i++)
                        {
                            var p = On(at + new Vector3(anew[i].X, 0f, anew[i].Z));
                            if (Flat(p, _bodies[i].Body.transform.position) > 0.01f) moved++;
                            _bodies[i].Body.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, anew[i].Yaw, 0f));
                        }
                }
                Debug.Log($"ClosingPages: {o.Slide}/{o.Variant} at {o.Place}/{o.Spot} was set out {(planned ? "by the plan, with no walked ground" : "before its ground was whole")}; {(w.Nav.Settled ? $"room for {again} of {who.Count} on it, {moved} of {set.Count} set down elsewhere" : "it is not yet")}");
            }
            Gazes();
            Fit();
            _since = 0f;
            _framed = true;
            // they breathe a moment and the light settles before anyone sees them
            var t = Time.realtimeSinceStartup;
            for (var i = 0; i < 6 || (Time.realtimeSinceStartup - t < 0.5f && Left > 0f); i++) yield return null;
            // down into the dark, and up with the new picture and its words
            for (var s = 0f; s < Down; s += Time.unscaledDeltaTime) { Still.Dark = s / Down; yield return null; }
            Still.Dark = 1f;
            yield return null;
            Still.Let();
            _since = 0f;
            for (var s = 0f; s < Up; s += Time.unscaledDeltaTime)
            {
                Still.Dark = 1f - s / Up;
                if (s > Up * 0.4f) Uphold();
                yield return null;
            }
            _making = null;
            Reveal();
        }

        /// <summary>The people of the page stand by the map's plan: the machine was too slow for the ground about them to be there in the page's time.</summary>
        public bool Planned { get; private set; }

        private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        /// <summary>The words may be read.</summary>
        private void Uphold()
        {
            if (Making) { Making = false; Took = Time.realtimeSinceStartup - _asked; }
            if (_page != null && _page.Held) _page.Held = false;
        }

        /// <summary>The picture as it is now, and its words.</summary>
        private void Reveal()
        {
            Still.Dark = 0f;
            Still.Let();
            Uphold();
        }

        /// <summary>The people of the last picture go.</summary>
        private void Strike()
        {
            foreach (var (_, b) in _bodies) if (b != null) { b.SetActive(false); Destroy(b); }
            _bodies.Clear();
            Wanted = 0;
        }

        private void Update()
        {
            if (!On || Walkabout == null || Walkabout.Stage == null) return;
            if (Still != null) Still.Drift(Time.unscaledDeltaTime);
            // never a page kept back for ever, whatever became of its picture
            if (Making && Time.realtimeSinceStartup - _asked > Bound + 4f)
            {
                Debug.LogWarning($"ClosingPages: {Order?.Slide}/{Order?.Variant} came up unfinished after {Bound + 4f:0} s");
                if (_making != null) StopCoroutine(_making);
                _making = null;
                if (!_framed) { Fit(); _since = 0f; _framed = true; }
                Reveal();
            }
            // nor the pages left lying open at none (a page closed without being turned): the next, or after a few tries the end
            var open = Walkabout.Conversation != null && Walkabout.Conversation.IsOpen;
            // (not while the next is on its way, nor by the length of one frame that stood still: opened here as well, the turn itself
            // then closed it for the one after, and a page was lost unseen; the story's second route, 8 pages of 15, 2026-12-27)
            _quiet = open || _over || Making || Walkabout.Coming ? 0f : _quiet + Mathf.Min(Time.unscaledDeltaTime, 0.25f);
            if (_quiet < 2f) return;
            _quiet = 0f;
            if (_again++ < 3) Walkabout.OpenTree(Epilogue.Tree, "");
            else Walkabout.EndPages();
        }

        // ---- where ------------------------------------------------------------------------------------------------------------

        /// <summary>Where a page's spot is in the world's own terms before its place stands: from the map's plan about the place's
        /// middle; by a road of the open country for a map no place holds.</summary>
        private Vector3 Where(SlideOrder o, out string place, out float? along)
        {
            along = null;
            var world = Walkabout.Stage.World;
            Registry.Maps.TryGetValue(o.Place, out var map);
            place = Goto.Resolve(o.Place, null, Walkabout.PlaceOf)?.Place;
            if (place == null)
            {
                along = 0f;
                return map != null && Country(world, map, o.Spot, out var way) is { } c ? Out(c, way, out along) : world.PlaceCentreWorld("shale");
            }
            var at = world.PlaceCentreWorld(place);
            if (!Own(o, place) || map == null || !SpotOf(map, o.Spot, out var x, out var z)) return at;
            return at + new Vector3(x, 0f, z);
        }

        private static Vector3 Out(Vector3 at, float way, out float? along) { along = way; return at; }

        /// <summary>The page's map is drawn on that place's own ground (or under it): not a room it only leads to.</summary>
        private bool Own(SlideOrder o, string place) => Walkabout.PlaceOf(o.Place) == place;

        private static bool SpotOf(MapDef map, string spot, out float x, out float z)
        {
            x = z = 0f;
            if (spot == null || map.Spots == null || !map.Spots.TryGetValue(spot, out var t)) return false;
            (x, z) = PlacePlan.TileCentre(map, t.X, t.Y);
            return true;
        }

        /// <summary>A roadside map's spot in the open country (Core <see cref="Epilogue.Country"/>), on its ground.</summary>
        private static Vector3? Country(WorldService world, MapDef map, string spot, out float way)
        {
            way = 0f;
            if (Epilogue.Country(world.Layout, map, spot, (x, z) => world.Gen.Natural(x, z) > world.Water.LevelAt(x, z).level + 0.4f) is not { } at) return null;
            way = at.Way;
            return new Vector3(at.X, world.Gen.Natural(at.X, at.Z), at.Z);
        }

        /// <summary>The spot's marker in the place shown (null when the map is not stamped into it).</summary>
        private PlaceMarker Marker(SlideOrder o, string place)
        {
            var go = place != null ? Walkabout.Stage.Streamer?.PlaceSpawner?.Instance(place) : null;
            if (go == null) return null;
            foreach (var m in go.GetComponentsInChildren<PlaceMarker>())
                if (m.Kind == "spot" && m.Id == o.Spot && (m.Map == o.Place || (string.IsNullOrEmpty(m.Map) && Own(o, place)))) return m;
            return null;
        }

        /// <summary>Whether someone can stand at a point about the spot: on the ground people walk on, at its height, with a short
        /// way to it (the same room, the same side of the wall).</summary>
        private bool Walks(Vector3 at, float x, float z)
        {
            var p = at + new Vector3(x, 0f, z);
            if (!NavMesh.SamplePosition(p, out var h, 1f, NavMesh.AllAreas)) return false;
            var off = h.position - p;
            if (off.x * off.x + off.z * off.z > 0.1f * 0.1f || Mathf.Abs(off.y) > 1f) return false;
            if (PlaceDressing.Underfoot(h.position)) return false;   // (a stool is walked past, and nobody stands in it)
            if (!NavMesh.Raycast(at, h.position, out _, NavMesh.AllAreas)) return true;
            _path ??= new NavMeshPath();
            if (!NavMesh.CalculatePath(at, h.position, NavMesh.AllAreas, _path) || _path.status != NavMeshPathStatus.PathComplete) return false;
            var way = 0f;
            var c = _path.corners;
            for (var i = 1; i < c.Length; i++) way += Vector3.Distance(c[i - 1], c[i]);
            return way < Vector3.Distance(at, h.position) * 1.5f + 0.5f;
        }

        /// <summary>The same by the map's drawing, where nothing says what is walked on (null, anywhere, in open country).</summary>
        private System.Func<float, float, bool> Drawn(SlideOrder o, string place, PlaceMarker marker)
        {
            if (place == null || (marker == null && !Own(o, place)) || !Registry.Maps.TryGetValue(o.Place, out var map) || !SpotOf(map, o.Spot, out var x, out var z)) return null;
            return Epilogue.Ground(PlacePlan.Build(map), x, z);
        }

        /// <summary>The drawing's rule, and nothing solid where a body would stand: the drawing knows the walls and nothing of what the
        /// place is furnished with, which stands there long before the ground about it is walked (somebody came up 76 cm off it, 2026-12-27).
        /// A body's whole width counts from its shins up, as the walked ground is cut: asked with a capsule, round at the knee, a bench's seat was
        /// let within 25 cm of the middle of a body, and the gap behind it was ground to stand on (2026-12-28). Furniture that is drawn only the physics
        /// does not know at all: it is kept off by the same boxes the walked ground will be cut by (<see cref="LooseThings.About"/>).</summary>
        private static System.Func<float, float, bool> Free(System.Func<float, float, bool> drawn, System.Func<float, float, Vector3> on, List<(Matrix4x4 Into, Vector3 Half)> things) => (x, z) =>
        {
            if (drawn != null && !drawn(x, z)) return false;
            // (from the shins, a kerb or a step is stood on, to the head: eight-sided, what both the square and the square turned halfway meet)
            var p = on(x, z); const float r = Epilogue.Body;
            if (PlaceDressing.Underfoot(p) || LooseThings.In(things, p, Slit)) return false;
            var middle = p + Vector3.up; var half = new Vector3(r, 0.7f, r);
            var n = Physics.OverlapBoxNonAlloc(middle, half, _met, Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (n == 0) return true;
            var m = Physics.OverlapBoxNonAlloc(middle, half, _too, Quaternion.Euler(0f, 45f, 0f), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < n; i++)
                if (System.Array.IndexOf(_too, _met[i], 0, m) >= 0 && !RoadLaid.Open(_met[i]) && _met[i].GetComponentInParent<Animator>() == null) return false;
            return true;
        };
        private static readonly Collider[] _met = new Collider[64], _too = new Collider[64];
        /// <summary>How much wider than its box a thing is kept off where the walked ground is not there to ask (m): a strip between two things narrower than twice
        /// this is no ground once it is cut. It keeps whoever stands by the plan clear of the things about them; it does not make
        /// sure of ground there (run 52343232779: clear by 15 cm of all, between a bench and a planter, and still 76 cm from any).</summary>
        private const float Slit = 0.15f;

        // ---- the bodies -------------------------------------------------------------------------------------------------------

        /// <summary>Someone of the world standing in the picture: their own body as the world makes it (<see cref="PeopleService"/>,
        /// <see cref="PartyFollowers"/>), in the game's animation, with nothing to tap and no name.</summary>
        private GameObject Person(string id, Vector3 at, float yaw, bool company)
        {
            var people = Walkabout.People;
            if (people == null || !Registry.Npcs.TryGetValue(id, out var def)) return null;
            var male = Routine.Male(def.Look);
            GameObject model = null;
            RbDyes? dyes = null;
            PlayerLook look = null;
            RbPerson rb = null;
            var catalog = people.Rocketbox;
            if (catalog != null)
            {
                var built = catalog.Ids();
                rb = RbPeople.Named(def, male);
                if (rb == null || !built.Contains(rb.Id))
                {
                    var avoid = new HashSet<string>(RbPeople.Everyone.Where(q => !built.Contains(q.Id)).Select(q => q.Id));
                    rb = RbPeople.Pick(id, male, def.Look?.Age ?? 35.0, def.Role, def.Look?.Ancestry, avoid);
                    if (rb != null && avoid.Contains(rb.Id)) rb = null;
                }
                if (rb != null) { model = catalog.Get(rb.Id); dyes = RbPeople.DyesFor(rb, id, def.Role, def.Faction); }
            }
            if (model == null && people.FromBases) { look = PeopleService.LookOf(def, male); model = male ? people.BaseM : people.BaseF; }
            if (model == null) return null;
            var go = Instantiate(model, at, Quaternion.Euler(0f, yaw, 0f), Root);
            go.name = "picture_" + id;
            if (dyes != null) { RbDress.Apply(go, dyes.Value); TheirAge.Put(go, def, rb, TheirAge.Close); }
            else
            {
                go.transform.localScale = Vector3.one * LookView.Scale(look);
                var wardrobe = go.GetComponent<Wardrobe>();
                if (wardrobe != null) Dresser.Dress(wardrobe, PeopleService.OutfitOf(def, male));
                LookView.Apply(go, look);
            }
            var anim = go.GetComponentInChildren<Animator>();
            if (anim != null && people.Locomotion != null)
            {
                var ambient = PeopleService.Animate(anim, people.Locomotion, id, male);
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                // those together talk now and then; one alone only stands (no yawn, no wave at nobody, in a picture)
                if (company) ambient.Pool = Ambient.Talk.Take(2).ToArray();
                else ambient.MinGap = ambient.MaxGap = 600f;
            }
            Solid(go);
            return go;
        }

        /// <summary>The player's own body as they are at the end, some years on: their own face and hair as old as they are by then
        /// (<see cref="AgedFace"/>), their clothes worn by the years.</summary>
        private GameObject Player(int years, Vector3 at, float yaw)
        {
            var assets = Walkabout.Stage.Assets;
            var pc = Walkabout.Game.Pc;
            var look = PlayerBody.Look(pc);
            var body = PlayerBody.Base(look, assets.PlayerF, assets.PlayerM, assets.Rocketbox);
            var male = body == null || (look?.Rb != null ? RbPeople.Of(look.Rb)?.Male ?? look.Body == "m" : look?.Body == "m");
            var model = body != null ? body : assets.Walker;
            if (model == null) return null;
            var go = Instantiate(model, at, Quaternion.Euler(0f, yaw, 0f), Root);
            go.name = "picture_pc";
            var anim = go.GetComponentInChildren<Animator>();
            if (anim != null) Walker.Animate(anim, assets.Locomotion, male);
            if (body != null) { PlayerBody.Apply(go, pc); AgedFace.Put(go, look, years); }
            if (body != null && years > 0)
            {
                if (look?.Rb != null)
                {
                    var worn = Epilogue.Worn(years);
                    var d = PlayerBody.Dyes(look);
                    d.Wear = Mathf.Lerp((float)d.Wear, 0.85f, worn); d.Grime = Mathf.Lerp((float)d.Grime, 0.4f, worn);
                    RbDress.Apply(go, d);
                }
            }
            Solid(go);
            return go;
        }

        /// <summary>The place's own people walk round them.</summary>
        private static void Solid(GameObject go)
        {
            var o = go.AddComponent<NavMeshObstacle>();
            o.shape = NavMeshObstacleShape.Capsule; o.radius = 0.35f; o.height = 1.8f; o.center = new Vector3(0f, 0.9f, 0f);
            o.carving = false;
        }

        /// <summary>Each looks at whoever of the others is most nearly before them (one alone looks ahead).</summary>
        private void Gazes()
        {
            foreach (var (_, body) in _bodies)
            {
                var gaze = body.GetComponentInChildren<Gaze>();
                if (gaze == null) continue;
                Transform best = null;
                var least = 60f;
                foreach (var (_, other) in _bodies)
                {
                    if (other == body) continue;
                    var to = other.transform.position - body.transform.position; to.y = 0f;
                    var a = Vector3.Angle(body.transform.forward, to);
                    if (a >= least) continue;
                    least = a;
                    var anim = other.GetComponentInChildren<Animator>();
                    best = anim != null && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
                }
                gaze.Target = best;
            }
        }

        // ---- the view ------------------------------------------------------------------------------------------------------------

        /// <summary>Chooses where the camera stands about the spot: the side with nothing between it and the people, the light on
        /// their faces, and the place's life (or the road) behind them; as low as it can, higher where it must.</summary>
        private void View(SlideOrder o, string place, int count, float? along)
        {
            Physics.SyncTransforms();
            var stage = Walkabout.Stage;
            var room = Open(place);
            var half = count <= 1 ? 0.4f : count <= 3 ? 1f : count <= 7 ? 1.7f : 2.6f;
            _lift = 1f;
            _distance = Stand(half);
            var hour = stage.Clock != null ? stage.Clock.Hour : 10.0;
            var (elevation, azimuth) = Sky.Sun(hour);
            if (elevation < -4f) azimuth = Sky.MoonAzimuth;
            float? towards = along;
            if (place != null && stage.Heart(place, o.Place) is { } heart)
            {
                var to = heart - _anchor.position; to.y = 0f;
                if (to.magnitude > 5f) towards = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            }
            var best = float.MaxValue;
            foreach (var pitch in new[] { Pitch, 48f, 57f })
                for (var i = 0; i < 16; i++)
                {
                    var yaw = i * 22.5f;
                    var cost = (pitch - Pitch) / 17f * 0.8f + Hidden(yaw, pitch, half, room) * 2f;
                    if (room == null) cost += Mathf.Abs(Mathf.Abs(Mathf.DeltaAngle(yaw + 180f, azimuth)) - 55f) / 125f * 0.6f;
                    if (towards is { } t) cost += Mathf.Abs(Mathf.DeltaAngle(yaw, t)) / 180f * 0.5f;
                    if (cost >= best) continue;
                    best = cost; _yaw = yaw; _pitch = pitch;
                }
        }

        /// <summary>The building about the spot, its roof off and its walls cut down (null out of doors).</summary>
        private PlaceBuilding Open(string place)
        {
            var go = place != null ? Walkabout.Stage.Streamer?.PlaceSpawner?.Instance(place) : null;
            if (go == null || !go.TryGetComponent<PlaceInteriors>(out var i)) return null;
            i.Refresh();
            return i.Inside;
        }

        /// <summary>How much of the people a view would not see (0 none hidden; the points of a group's width, and the ends of the
        /// drift).</summary>
        private float Hidden(float yaw, float pitch, float half, PlaceBuilding room)
        {
            var right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            var n = 0f;
            var cam = Eye(yaw, pitch);
            if (cam.y < Walkabout.Stage.Ground(cam, cam.y - 2f) + 0.8f && (room == null || !room.Underground)) return 6f;   // (in the hill)
            foreach (var p in new[] { Vector3.up * 1.3f, Vector3.up * 0.4f, Vector3.up * 1.3f + right * half, Vector3.up * 1.3f - right * half })
                if (Blocked(cam, _anchor.position + p, room)) n += 1f;
            if (Blocked(Eye(yaw - Drift, pitch), _anchor.position + Vector3.up * 1.3f, room)) n += 0.5f;
            if (Blocked(Eye(yaw + Drift, pitch), _anchor.position + Vector3.up * 1.3f, room)) n += 0.5f;
            return n;
        }

        private static bool Blocked(Vector3 from, Vector3 to, PlaceBuilding room)
        {
            foreach (var h in Physics.RaycastAll(from, (to - from).normalized, Vector3.Distance(from, to) - 0.3f, PlaceCovers.Seen, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.GetComponentInParent<Animator>() != null) continue;   // (people move)
                if (room != null)
                {
                    // what is not drawn hides nothing: the open building's roof and the walls over the cut, the surface over a cellar
                    var of = h.collider.GetComponentInParent<PlaceBuilding>();
                    if (of == room && h.point.y > room.WorldBounds.min.y + 1.7f) continue;
                    if (of != room && room.Underground) continue;
                }
                return true;
            }
            return false;
        }

        /// <summary>How far off the camera stands to have so wide a group, with room about it, in its part of the screen.</summary>
        private float Stand(float half)
        {
            var cam = Walkabout.Stage.Camera;
            var aspect = cam != null && cam.aspect > 0f ? cam.aspect : 16f / 9f;
            return Mathf.Clamp((half + 0.9f) / (Mathf.Tan(ConversationCamera.FieldOfView * 0.5f * Mathf.Deg2Rad) * aspect * Frame), Nearest, Furthest);
        }

        /// <summary>The view fitted to where the people stand (a place with nobody is seen from further off).</summary>
        private void Fit()
        {
            if (_bodies.Count == 0) { _distance = Furthest * 0.8f; return; }
            var middle = Vector3.zero;
            foreach (var (_, b) in _bodies) middle += b.transform.position;
            middle /= _bodies.Count;
            var right = Quaternion.Euler(0f, _yaw, 0f) * Vector3.right;
            var half = _bodies.Max(b => Mathf.Abs(Vector3.Dot(b.Body.transform.position - middle, right)));
            // (one alone stands in more of their place than a crowd does)
            _distance = Mathf.Max(Stand(half), _bodies.Count == 1 ? Nearest + 1f : Nearest);
            _anchor.position = middle;
            // nor is anybody cut by the picture's edge, whichever way the group is deep, from one end of the drift to the other
            while (_distance < Furthest + 6f && !(Whole(_yaw - Drift) && Whole(_yaw) && Whole(_yaw + Drift))) _distance += 0.25f;
        }

        /// <summary>Everyone from their soles to over their heads, and an arm's breadth to each side, inside the part of the screen left
        /// free, seen from there.</summary>
        private bool Whole(float yaw)
        {
            const float edge = 0.035f;
            var cam = Walkabout.Stage.Camera;
            var eye = Eye(yaw, _pitch);
            var back = Quaternion.Inverse(ConversationCamera.Aim(cam, eye, _anchor.position + Vector3.up * _lift, Frame, Line));
            var tall = Mathf.Tan(ConversationCamera.FieldOfView * 0.5f * Mathf.Deg2Rad);
            var wide = tall * (cam != null && cam.aspect > 0f ? cam.aspect : 16f / 9f);
            var side = Quaternion.Euler(0f, yaw, 0f) * Vector3.right * 0.35f;
            var near = Quaternion.Euler(0f, yaw, 0f) * Vector3.back * 0.25f;
            foreach (var (_, b) in _bodies)
                foreach (var p in new[] { near, Vector3.up * 1.95f, Vector3.up * 1.4f + side, Vector3.up * 1.4f - side })
                {
                    var q = back * (b.transform.position + p - eye);
                    if (q.z <= 0.1f) return false;
                    float x = 0.5f + 0.5f * q.x / (q.z * wide), y = 0.5f + 0.5f * q.y / (q.z * tall);
                    if (x < edge * 0.5f || x > Frame - edge * 0.25f || y < edge || y > 1f - edge) return false;
                }
            return true;
        }

        private Vector3 Eye(float yaw, float pitch) => _anchor.position + Vector3.up * _lift - Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward * _distance;

        private void LateUpdate()
        {
            if (!On || !_framed || Walkabout == null || Walkabout.Stage == null || Walkabout.Stage.Camera == null) return;
            var cam = Walkabout.Stage.Camera;
            Walkabout.Stage.World.Focus = _anchor.position;
            _since += Time.unscaledDeltaTime;
            var k = Mathf.SmoothStep(-1f, 1f, 0.5f + 0.5f * Mathf.Clamp01(_since / DriftSeconds)) * Drift;   // (from the middle of the way, out to its end)
            var eye = Eye(_yaw + k, _pitch);
            cam.fieldOfView = ConversationCamera.FieldOfView;
            cam.transform.SetPositionAndRotation(eye, ConversationCamera.Aim(cam, eye, _anchor.position + Vector3.up * _lift, Frame, Line));
        }
    }
}
