using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Npc;
using SecondFace.Core.World;
using SecondFace.Game.Fighting;
using SecondFace.Game.People;
using UnityEngine;
using UnityEngine.AI;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// Those who fell in a fight lie where they fell, the named and the unnamed (ruled 2026-12-22; when they go: Core <see cref="Deaths"/>).
    /// The fight's end gives a body here (<see cref="Lay"/>) and it is nobody's any more: not one of the place's people (they would take it
    /// away, or have it keep its hours), nobody to talk to, in nobody's way. Its fall comes to rest, then it is still: no physics, no
    /// colliders, no motion. A load or a journey finds them gone (<see cref="Clear"/>): what the game keeps is that they are dead.
    /// </summary>
    public sealed class LyingDead : MonoBehaviour
    {
        /// <summary>How often who goes is looked at; a body lies still once its fall has been at rest so long, and at the latest after
        /// <see cref="Bound"/> (s).</summary>
        public const float Tick = 0.5f, Rest = 0.5f, Bound = 8f;
        /// <summary>What lies by a body (its weapon) is in sight with it (m).</summary>
        private const float About = 1.5f;

        public Walkabout Walkabout;

        private sealed class One
        {
            public string Id, Map;
            public GameObject Body;
            public Animator Animator;
            public Renderer[] Renderers;
            public double Died;
            public float For, Quiet;
            public bool Still, Rested, Kept;
        }

        private readonly List<One> _lying = new();   // (the oldest first)
        private readonly List<bool> _seen = new();
        private readonly Plane[] _planes = new Plane[6];
        private float _next;
        private double _minutes = double.NaN;

        /// <summary>How many lie in the world now.</summary>
        public int Count => _lying.Count;
        /// <summary>Somebody's body (null when it is not lying here), and whether its fall is over.</summary>
        public GameObject Of(string id) => _lying.Find(o => o.Id == id)?.Body;
        public bool Still(string id) => _lying.Find(o => o.Id == id) is { Still: true };
        /// <summary>Whether they came to rest themselves (else they were held still where <see cref="Bound"/> found them), and how long it
        /// took (s).</summary>
        public bool Rested(string id, out float after) { var o = _lying.Find(x => x.Id == id); after = o?.For ?? 0f; return o is { Still: true, Rested: true }; }

        private double Minutes => Walkabout == null ? 0.0 : Walkabout.Stage != null && Walkabout.Stage.Clock != null ? Walkabout.Stage.Clock.Minutes : Walkabout.Game.Minutes;

        /// <summary>Somebody who fell in the fight that has just ended.</summary>
        public void Lay(Townsperson p)
        {
            if (p == null || p.Inside || !p.gameObject.activeInHierarchy) return;
            var go = p.gameObject;
            var folk = p.GetComponentInParent<Townsfolk>();
            if (folk != null) folk.People.Remove(p);
            var map = Here.Map(Walkabout.Game);
            Lay(p.Id, go, p.Animator, map, map != null && Registry.Maps.ContainsKey(map) && !Containers.Wild(map));
            // (at once: the place's people are looked over in this same frame, and whoever of them has gone is taken out of the world)
            if (p.Agent != null) DestroyImmediate(p.Agent);
            if (go.TryGetComponent<Interactable>(out var it)) DestroyImmediate(it);
            foreach (var c in go.GetComponents<CapsuleCollider>()) if (c.isTrigger) DestroyImmediate(c);
            DestroyImmediate(p);
        }

        /// <summary>A body that falls or has fallen, on <paramref name="map"/>, which people live in and clear or not
        /// (<paramref name="kept"/>, <see cref="Deaths.Goes"/>).</summary>
        public void Lay(string id, GameObject body, Animator animator, string map, bool kept)
        {
            _lying.Add(new One { Id = id, Map = map, Body = body, Animator = animator, Renderers = body.GetComponentsInChildren<Renderer>(), Died = Minutes, Kept = kept });
            body.name = "fallen_" + id;
            body.transform.SetParent(transform, true);
        }

        /// <summary>Takes every body away (a game left, another loaded, a journey).</summary>
        public void Clear()
        {
            foreach (var o in _lying) if (o.Body != null) Destroy(o.Body);
            _lying.Clear();
            _minutes = double.NaN;
        }

        private void Update()
        {
            if (_lying.Count == 0) { _minutes = double.NaN; return; }
            foreach (var o in _lying) if (!o.Still) Settle(o);
            if (Time.unscaledTime < _next || Walkabout == null || Walkabout.Game == null || Walkabout.Walker == null) return;
            _next = Time.unscaledTime + Tick;
            var now = Minutes;
            var jumped = !double.IsNaN(_minutes) && now - _minutes > Townsfolk.Jump;
            _minutes = now;
            _lying.RemoveAll(o => o.Body == null);
            var cam = Walkabout.Stage != null ? Walkabout.Stage.Camera : null;
            if (cam != null) GeometryUtility.CalculateFrustumPlanes(cam, _planes);
            var map = Here.Map(Walkabout.Game); var me = Walkabout.Walker.transform.position;
            for (var i = _lying.Count - 1; i >= 0; i--)
            {
                var o = _lying[i]; var at = Bounds(o);
                var off = at.center - me; off.y = 0f;
                if (Deaths.Goes(off.magnitude, o.Map != map, cam != null && GeometryUtility.TestPlanesAABB(_planes, at), o.Kept, o.Died, now, jumped)) Go(i);
            }
            if (_lying.Count <= Deaths.Most) return;
            _seen.Clear();
            foreach (var o in _lying) _seen.Add(cam != null && GeometryUtility.TestPlanesAABB(_planes, Bounds(o)));
            var many = Deaths.TooMany(_seen);
            for (var k = many.Count - 1; k >= 0; k--) Go(many[k]);
        }

        private void Go(int i)
        {
            Destroy(_lying[i].Body);
            _lying.RemoveAt(i);
        }

        private static Bounds Bounds(One o)
        {
            var b = new Bounds(o.Body.transform.position, Vector3.one);
            foreach (var r in o.Renderers) if (r != null && r.enabled) b.Encapsulate(r.bounds);
            b.Expand(About * 2f);
            return b;
        }

        /// <summary>The fall, until it is at rest. (Somebody whose death was never shown falls now: nobody dead is left standing.)</summary>
        private static void Settle(One o)
        {
            if (o.Body == null || o.Animator == null) { o.Still = true; return; }
            var rag = o.Animator.GetComponent<Ragdoll>();
            o.For += Time.deltaTime;
            if (rag == null || !rag.Fallen)
            {
                if (o.For < Bound) return;
                if (rag == null) rag = o.Animator.gameObject.AddComponent<Ragdoll>();
                rag.Fall(-o.Body.transform.forward * 40f, o.Body.transform.position + Vector3.up * 1.2f);
                o.For = 0f;
                return;
            }
            var quiet = rag.Bodies.All(b => b.IsSleeping() || b.linearVelocity.sqrMagnitude < 0.0025f && b.angularVelocity.sqrMagnitude < 0.04f);
            o.Quiet = quiet ? o.Quiet + Time.deltaTime : 0f;
            if (o.Quiet < Rest && o.For < Bound) return;
            foreach (var b in rag.Bodies)
            {
                b.isKinematic = true; b.interpolation = RigidbodyInterpolation.None;
                foreach (var c in b.GetComponents<Collider>()) c.enabled = false;
            }
            // (the fighter first: letting go, it gives back what it had stopped)
            if (o.Animator.TryGetComponent<Fighter>(out var f)) f.enabled = false;
            foreach (var m in o.Body.GetComponentsInChildren<MonoBehaviour>(true)) if (m != null) m.enabled = false;
            o.Animator.enabled = false;
            foreach (var r in o.Renderers) if (r is SkinnedMeshRenderer s) Keep(s);
            o.Still = true; o.Rested = o.Quiet >= Rest;
        }

        /// <summary>The bounds of the pose it lies in, kept: worked out from the bones every frame while it fell.</summary>
        private static void Keep(SkinnedMeshRenderer r)
        {
            var t = r.rootBone != null ? r.rootBone : r.transform;
            var b = r.bounds; var l = new Bounds(t.InverseTransformPoint(b.center), Vector3.zero);
            for (var i = 0; i < 8; i++)
                l.Encapsulate(t.InverseTransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))));
            r.updateWhenOffscreen = false;
            r.localBounds = l;
        }
    }
}
