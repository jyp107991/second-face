using System.Collections.Generic;
using System.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Npc;
using SecondFace.Core.World;
using SecondFace.Game.Fighting;
using SecondFace.Game.People;
using SecondFace.Game.World;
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
        /// <summary>A body was tapped and a verb chosen (search).</summary>
        public event System.Action<Interactable, string> Chosen;
        /// <summary>A body is gone, or has come to rest: what lies about is to be shown anew.</summary>
        public event System.Action Changed;

        private sealed class One
        {
            public string Id, Map, Who;
            public GameObject Body, Mark, Weapon;
            public Animator Animator;
            public Renderer[] Renderers;
            public Transform[] Joints;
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
            Lay(p.Id, go, p.Animator, map, map != null && Registry.Maps.ContainsKey(map) && !Containers.Wild(map), p.Def?.Id);
            // (at once: the place's people are looked over in this same frame, and whoever of them has gone is taken out of the world)
            if (p.Agent != null) DestroyImmediate(p.Agent);
            if (go.TryGetComponent<Interactable>(out var it)) DestroyImmediate(it);
            foreach (var c in go.GetComponents<CapsuleCollider>()) if (c.isTrigger) DestroyImmediate(c);
            DestroyImmediate(p);
        }

        /// <summary>A body that falls or has fallen, on <paramref name="map"/>, which people live in and clear or not
        /// (<paramref name="kept"/>, <see cref="Deaths.Goes"/>).</summary>
        public void Lay(string id, GameObject body, Animator animator, string map, bool kept, string who = null)
        {
            _lying.Add(new One { Id = id, Map = map, Who = who, Body = body, Animator = animator, Renderers = body.GetComponentsInChildren<Renderer>(), Died = Minutes, Kept = kept,
                Joints = animator != null && animator.isHuman ? Along.Select(animator.GetBoneTransform).Where(b => b != null).ToArray() : new Transform[0] });
            body.name = "fallen_" + id;
            body.transform.SetParent(transform, true);
        }

        /// <summary>Takes every body away (a game left, another loaded, a journey).</summary>
        public void Clear()
        {
            foreach (var o in _lying) { if (o.Body != null) Destroy(o.Body); if (o.Mark != null) Destroy(o.Mark); }
            _lying.Clear();
            _minutes = double.NaN;
        }

        /// <summary>What of a body is looked at when somebody would stand there.</summary>
        private static readonly HumanBodyBones[] Along =
        {
            HumanBodyBones.Head, HumanBodyBones.Chest, HumanBodyBones.Hips, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot,
            HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.RightHand,
        };

        /// <summary>Whether somebody standing at <paramref name="spot"/> would stand in a body: a joint of it within <paramref name="within"/> m on the level (V173).</summary>
        public bool At(Vector3 spot, float within = 0.4f)
        {
            foreach (var o in _lying)
                foreach (var b in o.Joints)
                {
                    if (b == null) continue;
                    var d = b.position - spot;
                    if (Mathf.Abs(d.y) < 1.2f && d.x * d.x + d.z * d.z < within * within) return true;
                }
            return false;
        }

        /// <summary>Whether somebody's body lies here (by the person, not their post).</summary>
        public bool Lies(string who) => _lying.Exists(o => o.Who == who && o.Body != null);

        /// <summary>The mark a finger finds on somebody's body (null when they have nothing, or have not come to rest).</summary>
        public GameObject MarkOf(string who) => _lying.Find(o => o.Who == who)?.Mark;

        /// <summary>A body at rest that still has something can be searched: its mark, over where it lies. The weapon that lies by it goes when
        /// it has been taken.</summary>
        public void Marks()
        {
            var g = Walkabout != null ? Walkabout.Game : null;
            if (g == null) return;
            foreach (var o in _lying)
            {
                if (!o.Still || o.Who == null || o.Body == null) continue;
                var f = Fallen.Of(g, Fallen.Key(o.Who));
                var inv = f != null && g.Containers.TryGetValue(f.Key, out var had) ? had : null;
                var left = inv != null && (inv.Items.Count > 0 || inv.Tolls > 0);
                if (left && o.Mark == null) o.Mark = Mark(o, f);
                else if (!left && o.Mark != null) { Destroy(o.Mark); o.Mark = null; }
                if (o.Weapon != null && (inv == null || inv.Items.TrueForAll(i => Core.Inventory.Items.Def(i.Def).Weapon == null))) { Destroy(o.Weapon); o.Weapon = null; }
            }
        }

        private GameObject Mark(One o, FallenState f)
        {
            // (at the middle of the body as it lies, on the ground: a fall can carry it two metres off the spot. Not on the body, whose
            // components are all off)
            var b = new Bounds(o.Body.transform.position, Vector3.zero); var first = true;
            foreach (var r in o.Renderers) if (r is SkinnedMeshRenderer && r.enabled) { if (first) b = r.bounds; else b.Encapsulate(r.bounds); first = false; }
            var at = new Vector3(b.center.x, b.min.y, b.center.z);
            if (NavMesh.SamplePosition(b.center, out var hit, 2f, NavMesh.AllAreas)) at.y = hit.position.y;
            var mark = new GameObject("search_" + o.Who);
            mark.transform.SetParent(transform, true);
            mark.transform.position = at;
            var it = Interactable.Add(mark, f.Key, FallenSearch.Title(f), Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.z), 0.5f, 0.95f), Mathf.Clamp(b.size.y, 0.45f, 0.8f), "search");
            it.Chosen += (thing, verb) => Chosen?.Invoke(thing, verb);
            var w = WorldOrigin.ToWorld(at);
            f.X = w.x; f.Y = w.y; f.Z = w.z;   // (where their things are to be found once the body is gone)
            // (the weapon that left their hand as they fell lies by them, nobody's child)
            var near = About * About * 4f;
            foreach (var rb in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
            {
                if (rb.transform.parent != null || !rb.name.StartsWith("held_", System.StringComparison.Ordinal) || _lying.Exists(x => x.Weapon == rb.gameObject)) continue;
                var d = (rb.position - b.center).sqrMagnitude;
                if (d < near) { near = d; o.Weapon = rb.gameObject; }
            }
            return mark;
        }

        private void Update()
        {
            if (_lying.Count == 0) { _minutes = double.NaN; return; }
            var rested = false;
            foreach (var o in _lying) if (!o.Still) { Settle(o); rested |= o.Still; }
            if (rested) { Marks(); Changed?.Invoke(); }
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
            if (_lying[i].Mark != null) Destroy(_lying[i].Mark);
            _lying.RemoveAt(i);
            Changed?.Invoke();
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
            Standstill.Forget(o.Animator);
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
