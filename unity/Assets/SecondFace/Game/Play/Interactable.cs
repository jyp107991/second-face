using System;
using System.Collections.Generic;
using SecondFace.Game.World;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// A person or thing the player can act on (BUILD_PLAN §6.F.2, P5.3c): a tap on it opens the radial of its
    /// <see cref="Verbs"/> instead of walking there. It is found by a ray through a trigger collider of its own
    /// (<see cref="Under"/>; a solid collider nearer the camera hides it), so it neither blocks walking nor touches
    /// physics. The content fills the verbs (P6.1: talk, look, take, use, steal, give, attack); a choice is
    /// <see cref="Chosen"/>.
    /// </summary>
    public sealed class Interactable : MonoBehaviour
    {
        public string Id;
        /// <summary>The name shown at the radial's centre.</summary>
        public string Title;
        public List<string> Verbs = new();
        /// <summary>Verbs shown but not open now (stealing in plain sight).</summary>
        public List<string> Closed = new();
        public event Action<Interactable, string> Chosen;

        public void Choose(string verb)
        {
            if (Verbs.Contains(verb) && !Closed.Contains(verb)) Chosen?.Invoke(this, verb);
        }

        /// <summary>Makes a person or thing interactable: a trigger capsule round it (radius, height, from its feet).</summary>
        public static Interactable Add(GameObject go, string id, string title, float radius, float height, params string[] verbs)
        {
            // not ??: in the editor a missing component reads as a fake null object
            var it = go.GetComponent<Interactable>();
            if (it == null) it = go.AddComponent<Interactable>();
            it.Id = id;
            it.Title = title;
            it.Verbs = new List<string>(verbs);
            var c = go.AddComponent<CapsuleCollider>();
            c.isTrigger = true;
            c.radius = radius;
            c.height = height;
            c.center = new Vector3(0, height * 0.5f, 0);
            return it;
        }

        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        /// <summary>The interactable under a screen point, if one is the first thing the ray meets (pixels, origin
        /// bottom-left); the colliders under <paramref name="ignore"/> (the player's own body) are looked past.</summary>
        public static Interactable Under(Camera cam, Vector2 screen, Transform ignore = null, float range = 300f)
        {
            if (cam == null) return null;
            var ray = cam.ScreenPointToRay(new Vector3(screen.x, screen.y, 0));
            var n = Physics.RaycastNonAlloc(ray, Hits, range, PlaceCovers.Seen, QueryTriggerInteraction.Collide);
            Array.Sort(Hits, 0, n, Nearer);
            for (var i = 0; i < n; i++)
            {
                if (Unseen(Hits[i]) || Hits[i].collider.TryGetComponent<SecondFace.Game.World.Underfoot>(out _) || (ignore != null && Hits[i].collider.transform.IsChildOf(ignore))) continue;
                var it = Of(Hits[i].collider);
                if (it != null && it.isActiveAndEnabled) return it;
                if (!Hits[i].collider.isTrigger) return null;   // something solid stands in front
            }
            return null;
        }

        /// <summary>Half a finger, in the panel's units (720 high): anything to be tapped is at least a finger wide (48 dp) however far the
        /// camera stands.</summary>
        public const float Finger = 22f;

        /// <summary>What a finger means at a screen point: what is under it (<see cref="Under"/>), else the nearest within half a finger.</summary>
        public static Interactable Near(Camera cam, Vector2 screen, Transform ignore = null, float range = 300f)
        {
            var it = Under(cam, screen, ignore, range);
            if (it != null || cam == null) return it;
            var finger = Finger * cam.pixelHeight / 720f;
            for (var ring = 1; ring <= 2; ring++)
                for (var k = 0; k < 8; k++)
                {
                    var a = k * Mathf.PI / 4f;
                    it = Under(cam, screen + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (finger * ring / 2f), ignore, range);
                    if (it != null) return it;
                }
            return null;
        }

        /// <summary>The thing this is the solid shape of (a locker's own sides stand before the mark at its foot).</summary>
        public void Stands(Transform body)
        {
            if (body == null) return;
            var b = body.GetComponent<InteractableBody>();
            if (b == null) b = body.gameObject.AddComponent<InteractableBody>();
            b.Of = this;
        }

        private static Interactable Of(Collider c)
        {
            var it = c.GetComponentInParent<Interactable>();
            if (it != null) return it;
            var body = c.GetComponentInParent<InteractableBody>();
            return body != null ? body.Of : null;
        }

        /// <summary>The ground over somebody who is under it: it is not drawn then, and a finger goes through it as the eye does.
        /// So it does through a lifted roof and through a wall dissolved before somebody (<see cref="SecondFace.Game.World.PlaceReveal.Gone"/>).</summary>
        public static bool Unseen(in RaycastHit h) => SecondFace.Game.World.WorldView.Underground && SecondFace.Game.World.RoadLaid.Open(h.collider)
            || !h.collider.isTrigger && SecondFace.Game.World.PlaceReveal.Gone(h.collider, h.point);

        /// <summary>The solid thing a finger comes to first at a point of the screen, seen things only.</summary>
        public static bool Ground(Ray ray, out RaycastHit first, float range = 2000f)
        {
            first = default;
            var n = Physics.RaycastNonAlloc(ray, Hits, range, SecondFace.Game.World.PlaceCovers.Seen, QueryTriggerInteraction.Ignore);
            var found = false;
            for (var i = 0; i < n; i++)
                if (!Unseen(Hits[i]) && (!found || Hits[i].distance < first.distance)) { first = Hits[i]; found = true; }
            return found;
        }

        private static readonly Comparison<RaycastHit> NearerComparison = (a, b) => a.distance.CompareTo(b.distance);
        private static readonly IComparer<RaycastHit> Nearer = Comparer<RaycastHit>.Create(NearerComparison);
    }
}
