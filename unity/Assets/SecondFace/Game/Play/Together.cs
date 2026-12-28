using System.Collections.Generic;
using SecondFace.Core.World;
using SecondFace.Game.People;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// Who is with whom among the people standing about. Two who stand near each other with nothing in their hands to do turn to
    /// each other, look at each other and talk, now one and now the other; one who stands alone does not talk, argue or wave at
    /// nobody (to 2026-12-22 one in three did, whoever was there: the first hour's pictures show them). Those at their work, their
    /// counter or their round keep the way they face: with someone in front of them they may talk, else not.
    /// </summary>
    public sealed class Together : MonoBehaviour
    {
        /// <summary>How near two stand who talk (m), and how near they stay it (they part a little and are together still); how far
        /// off their front the other may be for one who does not turn (degrees), and from where one who does turns.</summary>
        public const float Near = 2.4f, Still = 2.9f, Front = 60f, Turns = 20f;
        /// <summary>Seconds between two looks round.</summary>
        public const float Tick = 1f;

        public Walkabout Walkabout;
        private readonly Dictionary<Townsperson, Townsperson> _with = new();
        private readonly Dictionary<Townsperson, Transform> _looks = new();
        private readonly List<Townsperson> _about = new();
        private readonly List<(float D, int A, int B)> _near = new();
        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private readonly List<Ambient> _told = new();
        private Transform _other;
        private float _at;

        /// <summary>Whom they stand with (null: alone).</summary>
        public Townsperson With(Townsperson p) => p != null && _with.TryGetValue(p, out var q) ? q : null;

        private void Update()
        {
            if (Walkabout == null || Walkabout.People == null) return;
            var other = Walkabout.SpokenTo;
            if (Time.time < _at && other == _other) return;   // (a talk with the player begun or ended: at once)
            _at = Time.time + Tick; _other = other;
            Look();
        }

        /// <summary>Looks round once.</summary>
        public void Look()
        {
            _about.Clear();
            foreach (var p in Walkabout.People.StandingPeople) Take(p);
            if (Walkabout.Party != null) foreach (var p in Walkabout.Party.Following) if (p != null && !_about.Contains(p)) Take(p);
            // (the pairs there are stay, while they stand; then the nearest two, and so on)
            _near.Clear();
            for (var a = 0; a < _about.Count; a++)
                for (var b = a + 1; b < _about.Count; b++)
                {
                    var together = With(_about[a]) == _about[b];
                    var d = _about[b].transform.position - _about[a].transform.position;
                    if (Mathf.Abs(d.y) > 0.6f) continue;   // (another step or floor)
                    d.y = 0f;
                    var far = d.magnitude;
                    if (far > (together ? Still : Near) || far < 0.3f || !Fits(_about[a], d) || !Fits(_about[b], -d)) continue;
                    _near.Add((together ? far - 10f : far, a, b));
                }
            _near.Sort((x, y) => x.D != y.D ? x.D.CompareTo(y.D) : x.A != y.A ? x.A.CompareTo(y.A) : x.B.CompareTo(y.B));
            var was = new Dictionary<Townsperson, Townsperson>(_with);
            _with.Clear();
            foreach (var (_, a, b) in _near)
            {
                Townsperson p = _about[a], q = _about[b];
                if (_with.ContainsKey(p) || _with.ContainsKey(q)) continue;
                _with[p] = q; _with[q] = p;
            }
            foreach (var p in _about)
            {
                var q = With(p);
                if (p.Ambient != null) p.Ambient.Company = q != null;
                Eyes(p, q);
                if (q == null || (was.TryGetValue(p, out var before) && before == q) || !Free(p)) continue;
                var to = q.transform.position - p.transform.position; to.y = 0f;
                if (Vector3.Angle(p.transform.forward, to) > Turns) StartCoroutine(Walkabout.Face(p.transform, q.transform.position));
            }
            foreach (var p in was.Keys) if (p != null && !_about.Contains(p)) { if (p.Ambient != null) p.Ambient.Company = false; Eyes(p, null); }
            Attend(Walkabout.SpokenTo);
        }

        private static readonly string[] Nothing = { };
        /// <summary>What somebody who speaks with the player does with their hands: the two captured conversations. The third of a talker's gestures is a
        /// quarrel (CMU 18_10: both arms flung wide for a quarter of it), and an auctioneer read out a lot with his arms straight out to both sides
        /// (the story's pictures, 2026-12-28).</summary>
        public static readonly string[] Speaking = { "talk", "talk_b" };

        /// <summary>At a talk with the player: whoever speaks makes a talker's gestures and no others, and the player's company keeps still (to 2026-12-27
        /// a companion stretched with both arms up over the two of them, and whoever spoke yawned between two sentences).</summary>
        private void Attend(Transform other)
        {
            foreach (var a in _told) if (a != null) a.Only = Sitters.Of(a, null);
            _told.Clear();
            if (other == null) return;
            if (other.TryGetComponent<Townsperson>(out var who) && who.Ambient != null) { who.Ambient.Company = true; Tell(who.Ambient, Speaking); }
            if (Walkabout.Party != null) foreach (var p in Walkabout.Party.Following) if (p != null && p != who && p.Ambient != null) Tell(p.Ambient, Nothing);
        }

        private void Tell(Ambient a, string[] only) { a.Only = Sitters.Of(a, only); _told.Add(a); }

        /// <summary>One who may stand with another now: here, near enough to be seen in full, standing, and nobody's (a talk with the
        /// player, a fight). The rest are alone.</summary>
        private void Take(Townsperson p)
        {
            if (p == null || p.Ambient == null) return;
            var stands = !p.Inside && !p.Held && p.Full && p.gameObject.activeInHierarchy && p.Animator != null && p.Animator.GetFloat(SpeedId) < 0.05f
                && (p.Agent == null || !p.Agent.enabled || !p.Agent.isOnNavMesh || !p.Agent.hasPath) && !Combat.Holds(p.Agent);
            if (stands) _about.Add(p);
            else p.Ambient.Company = false;
        }

        /// <summary>Nothing in their hands to do: they turn to who is with them.</summary>
        private static bool Free(Townsperson p) => p.Entry?.Activity is null or "idle" or "drink" && !Sitters.Sits(p);   // (one who sits keeps the way the seat faces)

        private static bool Fits(Townsperson p, Vector3 to) => Free(p) || Vector3.Angle(p.transform.forward, to) <= Front;

        /// <summary>They look at who is with them; a look someone else gave them is left alone.</summary>
        private void Eyes(Townsperson p, Townsperson q)
        {
            if (p.Animator == null || !p.Animator.TryGetComponent<Gaze>(out var gaze)) return;
            _looks.TryGetValue(p, out var mine);
            if (gaze.Target != null && gaze.Target != mine) { _looks.Remove(p); return; }
            if (p.Awareness >= Stealth.Suspicious) q = null;   // (something they heard: their head is the watch's)
            var head = q != null && q.Animator != null && q.Animator.isHuman ? q.Animator.GetBoneTransform(HumanBodyBones.Head) : null;
            gaze.Target = head;
            if (head != null) _looks[p] = head; else _looks.Remove(p);
        }

        private void OnDisable()
        {
            foreach (var p in new List<Townsperson>(_with.Keys)) if (p != null) { if (p.Ambient != null) p.Ambient.Company = null; Eyes(p, null); }
            _with.Clear(); _looks.Clear(); Attend(null);
        }
    }
}
