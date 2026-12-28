using System.Collections.Generic;
using SecondFace.Core.Npc;
using SecondFace.Core.World;
using SecondFace.Game.People;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.AI;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// The people of a place sit where their routine has them sit (V197): at a spot named so (Core <see cref="Sitting"/>) each has a seat, a chair
    /// near it or a stool on it (the place's "sit" markers). They walk to its front as the routine walks them, turn and sit as the player does
    /// (<see cref="Walker.Sit"/>); put there by the clock (a rest, a load, a place come near) they sit at once. They stay down while they are spoken
    /// to, and look at whoever speaks; they get up when their routine sends them on, when a word has them come over, and before a fight. The routine
    /// itself (<see cref="Townsfolk"/>) knows only that they stand near enough to where it wants them.
    /// </summary>
    // (5: after the routine's and the bodies' Update at 0, before the gestures' at 10)
    [DefaultExecutionOrder(5)]
    public sealed class Sitters : MonoBehaviour
    {
        /// <summary>Seconds between two looks round; how near its seat one is let go of the routine for the last steps (m; the routine stops them at
        /// <see cref="Townsfolk.Arrived"/>); how far before the seat's middle they stand to sit down and are up again.</summary>
        public const float Tick = 0.25f, Last = 2.4f, Before = 0.6f;
        /// <summary>How far a fight's beginning gets people up (m).</summary>
        public const float Roused = 40f;
        /// <summary>What somebody who sits does with their hands: of the standing person's gestures those that kept every arm off the body on all 79 when
        /// played over the seat (docs/qa/picks/sitrec1.txt: a wave touched on 24 of them, the other talk on 15).</summary>
        public static readonly string[] Hands = { "talk", "drink" };

        public Walkabout Walkabout;

        private enum Is { Coming, Nearing, Settling, Down, Rising }
        private sealed class One
        {
            public Townsperson Who;
            public PlaceMarker Seat;
            public ScheduleEntry Entry;
            public Is Now;
            /// <summary>Where they stand before the seat, in the seat's own frame (the world may be moved under them).</summary>
            public Vector3 Stand;
            public Vector3 From; public Quaternion Turn;
            public float T, Since;
            public bool Mine;   // (their hold is this one's, not a talk's)
            /// <summary>Not tried again before; got up by a word, whatever their routine has.</summary>
            public float Wait; public bool Leave;
            /// <summary>The sit they were put into, and where in it.</summary>
            public int State; public float Phase;
        }

        private readonly Dictionary<Townsperson, One> _all = new();
        /// <summary>Where each of them was at the last look: one put somewhere else since (by the clock, or into the world) is not made to walk.</summary>
        private readonly Dictionary<Townsperson, Vector3> _was = new();
        private readonly HashSet<Townsperson> _put = new();
        private double _minutes = -1; private float _jumped = -9f;
        private readonly Dictionary<GameObject, Dictionary<(string, string), PlaceMarker>> _seats = new();
        private readonly List<Townsperson> _gone = new();
        private float _at;
        private static readonly HashSet<Townsperson> Seated = new();
        private static readonly int Locomotion = Animator.StringToHash("Locomotion");

        /// <summary>Whether this person, or whoever this belongs to, sits just now (or is about to be down, or up).</summary>
        public static bool Sits(Component c) => c != null && Seated.Count > 0 && c.GetComponentInParent<Townsperson>() is { } p && Seated.Contains(p);

        /// <summary>Whether somebody sits on the seat at a point, or is on their way to it by its last steps.</summary>
        public bool Taken(Vector3 at)
        {
            foreach (var o in _all.Values) if (o.Now != Is.Coming && o.Seat != null && Flat(o.Seat.transform.position, at) < 0.3f) return true;
            return false;
        }

        private void Update()
        {
            if (Walkabout == null || Walkabout.People == null) return;
            // (the hours passed at once: the routine puts everybody where the new hour has them, within its own tick)
            if (Walkabout.People.Clock != null)
            {
                var now = Walkabout.People.Clock.Minutes;
                if (_minutes >= 0 && System.Math.Abs(now - _minutes) > Townsfolk.Jump) _jumped = Time.unscaledTime;
                _minutes = now;
            }
            if (Time.time >= _at) { _at = Time.time + Tick; Look(); }
            _gone.Clear();
            foreach (var o in _all.Values) if (!Go(o)) _gone.Add(o.Who);
            foreach (var p in _gone) { _all.Remove(p); Seated.Remove(p); }
        }

        /// <summary>Whom the hour has sitting, and where.</summary>
        private void Look()
        {
            var fight = Walkabout.Combat != null && Walkabout.Combat.Active;
            foreach (var p in Walkabout.People.StandingPeople)
            {
                var at = p.transform.position;
                if (!_was.TryGetValue(p, out var was) || Flat(was, at) > 2f) _put.Add(p);
                else if (!Wants(p)) _put.Remove(p);
                _was[p] = at;
                if (_all.ContainsKey(p) || !Wants(p) || fight && Near(p, Roused)) continue;
                var seat = SeatOf(p); if (seat == null) continue;
                // (a seat of the player's own is left to them)
                if (Walkabout.Walker != null && Walkabout.Walker.Seated && Flat(Walkabout.Walker.transform.position, seat.transform.position) < 0.5f) continue;
                var there = seat.transform.position + seat.transform.forward * Before;
                if (!NavMesh.SamplePosition(there, out var hit, 0.5f, NavMesh.AllAreas) || p.Agent == null || !p.Agent.enabled || !p.Agent.isOnNavMesh) continue;
                var far = Flat(p.transform.position, seat.transform.position);
                // (put here, or not looked at before: they were not seen to walk, and are not made to)
                var put = _put.Remove(p);
                var o = _all[p] = new One { Who = p, Seat = seat, Entry = p.Entry, Now = Is.Coming, Stand = seat.transform.InverseTransformPoint(hit.position), Since = Time.time };
                p.Target = hit.position;
                if (put && far < Sitting.ChairWithin + Townsfolk.Arrived && !p.Held) AtOnce(o);
            }
            _gone.Clear();
            foreach (var p in _was.Keys) if (p == null) _gone.Add(p);
            foreach (var p in _gone) { _was.Remove(p); _put.Remove(p); }
        }

        private static bool Wants(Townsperson p) => p != null && !p.Inside && p.gameObject.activeInHierarchy && p.Animator != null && p.Entry != null
            && Sitting.Is(p.Entry.Spot) && !Routine.Hidden(p.Entry) && p.Entry.Activity != "patrol" && !Combat.Holds(p.Agent);

        /// <summary>One of them, this frame; false once they are the routine's alone again.</summary>
        private bool Go(One o)
        {
            var p = o.Who;
            if (p == null) return false;
            if (o.Seat == null || p.Inside || !p.gameObject.activeInHierarchy) { Free(o); return false; }   // (gone in, or their place taken away)
            var stand = o.Seat.transform.TransformPoint(o.Stand);
            var kept = Wants(p) && p.Entry == o.Entry;
            switch (o.Now)
            {
                case Is.Coming:
                    if (!kept) return false;
                    if (Flat(p.Target, stand) > 0.3f)
                    {
                        // (the routine put them back at the spot itself: a rest or a load. They sit at once)
                        p.Target = stand;
                        if (!p.Held && Flat(p.transform.position, o.Seat.transform.position) < Sitting.ChairWithin + Townsfolk.Arrived) { AtOnce(o); return true; }
                    }
                    if (p.Held || Time.time < o.Wait || Fight() || Flat(p.transform.position, stand) > Last || !p.Agent.enabled || !p.Agent.isOnNavMesh) return true;
                    // the last steps are walked to the seat itself: the routine would stop them a metre off
                    var v = p.Agent.velocity;
                    p.Held = true; o.Mine = true;
                    p.Agent.stoppingDistance = 0.05f; p.Agent.SetDestination(stand); p.Agent.velocity = v;
                    o.Now = Is.Nearing; o.Since = Time.time;
                    return true;
                case Is.Nearing:
                    if (!kept || Fight() || Dealt(p)) { Let(o); if (!kept) return false; o.Now = Is.Coming; return true; }
                    if (Flat(p.transform.position, stand) > 0.15f && Time.time - o.Since < 5f) return true;
                    if (Flat(p.transform.position, stand) > 0.5f) { Let(o); o.Now = Is.Coming; o.Wait = Time.time + 10f; return true; }   // (the way there is shut just now)
                    Let(o); Down(o, false);
                    return true;
                case Is.Settling:
                    o.T += Time.deltaTime / Walker.SitTime;
                    Put(o, Mathf.SmoothStep(0f, 1f, o.T));
                    if (o.T >= 1f) o.Now = Is.Down;
                    return true;
                case Is.Down:
                    Still(o);
                    if (Combat.Holds(p.Agent)) { Free(o); return false; }
                    if (kept && Flat(p.Target, stand) > 0.3f) { p.Target = stand; AtOnce(o); return true; }
                    // (sent on while the hours passed at once: they are where the routine has put them, and were not seen to get up)
                    if (!kept && !p.Held && Time.unscaledTime - _jumped < 1.5f) { Free(o, p.Target); return false; }
                    if (o.Leave || !kept && !p.Held) { Up(o); return true; }
                    Keep(o); Put(o, 1f);
                    return true;
                default:
                    Still(o);
                    o.T += Time.deltaTime / (Walker.SitTime * 0.8f);
                    var k = Mathf.SmoothStep(0f, 1f, o.T);
                    p.transform.position = Vector3.Lerp(SeatAt(o), Floor(stand, p), k);
                    if (o.T < 1f) return true;
                    Free(o);
                    return false;
            }
            bool Fight() => Walkabout.Combat != null && Walkabout.Combat.Active && Near(p, Roused);
        }

        /// <summary>Whether the player has to do with them (their hold is that talk's, and ends with it).</summary>
        private bool Dealt(Townsperson p) => Walkabout.DealsWith(p);

        /// <summary>Lets go of them for the last steps' sake, unless a talk has taken hold of them meanwhile.</summary>
        private void Let(One o)
        {
            o.Who.Agent.stoppingDistance = 0.4f;
            if (o.Mine && !Dealt(o.Who)) o.Who.Held = false;
            o.Mine = false;
        }

        private void AtOnce(One o)
        {
            var p = o.Who; var stand = o.Seat.transform.TransformPoint(o.Stand);
            p.Agent.updatePosition = true;
            if (p.Agent.enabled && p.Agent.isOnNavMesh) p.Agent.Warp(stand);
            Down(o, true);
        }

        /// <summary>Sits them down: the body goes to the seat as the motion blends in, as the player's does.</summary>
        private void Down(One o, bool atOnce)
        {
            var p = o.Who; var a = p.Animator;
            // (a chair's sit is a woman's capture, CMU 114: a man takes the stool's, CMU 13, until a man's is captured)
            var state = Animator.StringToHash(Pace.Female(a) ? "sit" : "sit_stool");
            if (!a.HasState(0, state)) { o.Now = Is.Coming; return; }
            if (!a.TryGetComponent<SeatTurn>(out _)) a.gameObject.AddComponent<SeatTurn>();
            if (o.Seat.Ref == "stool") SeatFit.OnStool(a); else SeatFit.OnChair(a);
            if (p.Agent.enabled && p.Agent.isOnNavMesh) { p.Agent.ResetPath(); p.Agent.velocity = Vector3.zero; }
            p.Agent.updatePosition = false; p.Agent.updateRotation = false;
            p.PaceSpeed = 0f;
            Seated.Add(p);
            if (p.Ambient != null) p.Ambient.Only = Hands;
            o.From = o.Seat.transform.InverseTransformPoint(p.transform.position); o.Turn = p.transform.rotation;
            o.State = state; o.Phase = Mathf.Repeat(Mathf.Abs(p.Id?.GetHashCode() ?? 0) * 0.001f, 1f);
            if (atOnce) { a.Play(state, 0, o.Phase); o.Now = Is.Down; o.T = 1f; Put(o, 1f); }
            else { a.CrossFadeInFixedTime(state, Walker.SitTime * 0.8f, 0); o.Now = Is.Settling; o.T = 0f; }
            Still(o);
        }

        /// <summary>Seated, their feet rest where the capture put them (<see cref="Walker"/>: feet held to the floor in a sit pull the hips off the seat).</summary>
        private static void Still(One o)
        {
            if (o.Who.Animator != null && o.Who.Animator.TryGetComponent<FootPlant>(out var plant) && plant.enabled) plant.enabled = false;
        }

        /// <summary>Whoever is down is in the sit. Somebody sat down out of sight was not: an Animator nobody sees plays nothing until it is seen, and by then
        /// their gestures had begun (<see cref="Ambient"/> begins as the player comes near, and starts the state they are in afresh): they stood in the chair.</summary>
        private static void Keep(One o)
        {
            var a = o.Who.Animator;
            if (a != null && a.isActiveAndEnabled && !a.IsInTransition(0) && !a.GetCurrentAnimatorStateInfo(0).IsTag(SeatTurn.Tag)) a.Play(o.State, 0, o.Phase);
        }

        private void Up(One o)
        {
            o.Who.Animator.CrossFadeInFixedTime(Locomotion, Walker.SitTime * 0.6f, 0);
            o.Now = Is.Rising; o.T = 0f;
        }

        /// <summary>On their feet before the seat and their routine's again.</summary>
        private void Free(One o, Vector3? at = null)
        {
            var p = o.Who;
            if (o.Now is Is.Coming) return;
            if (o.Now == Is.Nearing) { Let(o); return; }
            if (p.Ambient != null) p.Ambient.Only = null;
            p.PaceSpeed = null;
            if (p.Animator != null && p.Animator.TryGetComponent<FootPlant>(out var plant)) plant.enabled = p.Full;
            if (at is { } there && NavMesh.SamplePosition(there, out var hit, 4f, NavMesh.AllAreas)) p.transform.position = Floor(hit.position, p);
            else if (o.Seat != null) p.transform.position = Floor(o.Seat.transform.TransformPoint(o.Stand), p);
            if (at != null && p.Animator != null && p.gameObject.activeInHierarchy) p.Animator.Play(Locomotion, 0);
            if (p.Agent == null) return;
            if (p.Agent.enabled && p.Agent.isOnNavMesh) p.Agent.Warp(p.transform.position);
            p.Agent.updatePosition = true; p.Agent.updateRotation = true;
        }

        /// <summary>Somebody who sits gets up as people do, before a word has them walk over; done at once with one who does not.</summary>
        public System.Collections.IEnumerator Rise(Townsperson p)
        {
            if (p == null || !_all.TryGetValue(p, out var o) || o.Now is Is.Coming) yield break;
            if (o.Now == Is.Nearing) { o.Now = Is.Coming; Let(o); yield break; }
            o.Leave = true;
            while (this != null && isActiveAndEnabled && p != null && _all.TryGetValue(p, out var now) && now == o) yield return null;
        }

        /// <summary>The gestures somebody may begin just now, of those a talk or their company leaves them: seated, only what the hands do in a lap.</summary>
        public static string[] Of(Component who, string[] only) => !Sits(who) ? only : only == null ? Hands : System.Array.FindAll(only, g => System.Array.IndexOf(Hands, g) >= 0);

        /// <summary>Everybody who sits near is on their feet at once: a fight begins.</summary>
        public void AllUp()
        {
            foreach (var o in new List<One>(_all.Values)) if (o.Who != null && Near(o.Who, Roused)) UpNow(o.Who);
        }

        /// <summary>Gets somebody up who sits: before they are sent somewhere by something else than their routine.</summary>
        public void UpNow(Townsperson p)
        {
            if (p == null || !_all.TryGetValue(p, out var o)) return;
            if (o.Now is Is.Settling or Is.Down or Is.Rising && p.Animator != null && p.gameObject.activeInHierarchy) p.Animator.CrossFadeInFixedTime(Locomotion, 0.25f, 0);
            Free(o);
            _all.Remove(p); Seated.Remove(p);
        }

        private void Put(One o, float k)
        {
            var p = o.Who; var s = o.Seat.transform;
            var from = s.TransformPoint(o.From);
            p.transform.SetPositionAndRotation(k >= 1f ? SeatAt(o) : Vector3.Lerp(from, SeatAt(o), k), k >= 1f ? s.rotation : Quaternion.Slerp(o.Turn, s.rotation, k));
        }

        /// <summary>The hips over the seat, on a chair a hand's breadth forward of its middle, at the height of the floor they stand on before it.</summary>
        private static Vector3 SeatAt(One o)
        {
            var s = o.Seat.transform; var at = s.position + s.forward * (o.Seat.Ref == "stool" ? 0f : 0.06f);
            at.y = Floor(s.TransformPoint(o.Stand), o.Who).y;
            return at;
        }

        private static Vector3 Floor(Vector3 at, Townsperson p) { at.y += p.Agent != null ? p.Agent.baseOffset : 0f; return at; }

        private bool Near(Townsperson p, float within) => Walkabout.Walker != null && Flat(Walkabout.Walker.transform.position, p.transform.position) <= within;

        private PlaceMarker SeatOf(Townsperson p)
        {
            var spawner = Walkabout.People.Spawner;
            if (spawner == null || p.Map == null) return null;
            foreach (var (_, place) in spawner.Standing())
            {
                if (place == null) continue;
                if (!_seats.TryGetValue(place, out var of))
                {
                    of = _seats[place] = new Dictionary<(string, string), PlaceMarker>();
                    foreach (var m in place.GetComponentsInChildren<PlaceMarker>()) if (m.Kind == "sit") of[(m.Map, m.Id)] = m;
                    foreach (var k in new List<GameObject>(_seats.Keys)) if (k == null) _seats.Remove(k);
                }
                if (of.TryGetValue((p.Map.Id, p.Entry.Spot), out var s) && s != null) return s;
            }
            return null;
        }

        private void OnDisable()
        {
            foreach (var o in new List<One>(_all.Values)) if (o.Who != null) UpNow(o.Who);
            _all.Clear(); _was.Clear(); _put.Clear(); Seated.Clear();
        }

        private static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }
    }
}
