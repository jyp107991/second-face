using System.Collections.Generic;
using SecondFace.Core.World;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// What people say as the player goes by (the content's <c>barks</c>, written for everybody with a name and by trade for the
    /// rest): the nearest who has not spoken for a while says the next of theirs, one voice at a time, with quiet between. Nobody
    /// speaks into a conversation, a page or a fight, nor over a place's own words. Asked to talk and with no conversation to give, a
    /// person says one at once (<see cref="Answer"/>).
    /// </summary>
    public sealed class Chatter : MonoBehaviour
    {
        /// <summary>How near the player has to come (m), the quiet between two voices and before the same one again (s).</summary>
        public const float Near = 5f, Quiet = 9f, Again = 120f;

        public Walkabout Walkabout;
        private readonly Dictionary<string, int> _next = new();
        private readonly Dictionary<string, float> _spoke = new();
        private float _from;

        private void Update()
        {
            var w = Walkabout;
            if (Time.time < _from || w == null || w.Walker == null || !w.Placed || w.Paused || w.Busy || w.People == null || Time.timeScale <= 0f) return;
            if (UI.UIService.Instance is { Top: not null }) return;
            _from = Time.time + 0.5f;
            var at = w.Walker.transform.position;
            Townsperson best = null;
            var near = Near;
            foreach (var p in w.People.StandingPeople)
            {
                if (p.Inside || p.Held || p.Def?.Barks == null || p.Def.Barks.Count == 0 || !p.gameObject.activeInHierarchy) continue;
                if (_spoke.TryGetValue(p.Id, out var last) && Time.time - last < Again) continue;
                var d = p.transform.position - at;
                if (Mathf.Abs(d.y) > 2.5f) continue;   // (another floor)
                d.y = 0f;
                if (d.magnitude >= near) continue;
                near = d.magnitude; best = p;
            }
            if (best != null) Speak(best);
        }

        /// <summary>One who was spoken to and has no conversation: something of theirs, now (false: they have nothing).</summary>
        public bool Answer(Townsperson p) => p != null && p.Def?.Barks != null && p.Def.Barks.Count > 0 && Speak(p);

        /// <summary>They said something a while ago, and are quiet until it is over.</summary>
        public bool Quieted(Townsperson p) => p != null && _spoke.TryGetValue(p.Id, out var last) && Time.time - last < Again;

        private bool Speak(Townsperson p)
        {
            var barks = p.Def.Barks;
            // (each begins at a place of their own in the list, so two of one trade do not say the same)
            if (!_next.TryGetValue(p.Id, out var i)) i = (int)(Frontier.Hash(p.Id) * barks.Count);
            var line = barks[i % barks.Count];
            _next[p.Id] = i + 1;
            _spoke[p.Id] = Time.time;
            _from = Time.time + (float)Reading.Seconds(line) + Quiet;
            var anim = p.Animator;
            var head = anim != null && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : p.transform;
            Walkabout.SpeakUp(head != null ? head : p.transform, line);
            return true;
        }
    }
}
