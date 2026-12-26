using System.Collections.Generic;
using UnityEngine;

namespace SecondFace.Game.People
{
    /// <summary>
    /// Portraits rendered in the engine (BUILD_PLAN P4 step 6): a person's head drawn into a square texture under a fixed
    /// studio light (a warm key from the front left, a cool fill, a rim from behind, a neutral ambient, no fog), whatever
    /// the hour or the weather where they stand, and kept: asked again for the same person and the same key (an outfit
    /// state, "aged" for the photograph), the texture comes back at once. The person is drawn where they are, alone (their
    /// renderers on <see cref="Layer"/> for the one render, at their nearest level of detail); the world's lights,
    /// ambient and fog are set aside for that render and put back. The UI shows the texture: no wait. Asked, the texture comes
    /// back at once on the backdrop and is drawn in the next frame's step after the passes (<see cref="AfterPasses"/>; O3, ruled
    /// 2026-12-04): the subject's Animator runs AlwaysAnimate from the asking to the draw, so on the frame drawn it writes the bones on
    /// its own pass, <see cref="Drawn"/> reads it written and every pass that corrects the pose runs; the portrait shows the final pose,
    /// and nothing writes the bones outside the Animator's own pass. Its culling mode and its renderers' layers are put back right
    /// after the draw.
    /// </summary>
    public static class Portraits
    {
        /// <summary>The layer a person is drawn on for their portrait (the <see cref="Studio"/>'s).</summary>
        public const int Layer = Studio.Layer;
        public const int Size = 256;

        private static readonly Dictionary<(int, string), RenderTexture> Cache = new();
        /// <summary>The portraits asked and not drawn yet: the person, the texture, aged, the frame asked.</summary>
        private static readonly List<(GameObject Person, RenderTexture Rt, bool Aged, int Asked)> Pending = new();
        /// <summary>Each subject's Animator held AlwaysAnimate until its draws: its own culling mode, put back after (unless another
        /// changed it in between: then that change stands).</summary>
        private static readonly Dictionary<Animator, AnimatorCullingMode> Held = new();
        private static readonly Dictionary<RenderTexture, int> Done = new();
        /// <summary>The portraits drawn with a hand before the face (someone thinking, or wiping their brow, as they were asked): drawn once
        /// more when it is down, and waited for until the time given at the most.</summary>
        private static readonly List<(GameObject Person, RenderTexture Rt, bool Aged, float Until)> Again = new();
        private const float AgainFor = 12f;
        private static bool _hooked;
        /// <summary>The portraits' backdrop (the notebook's dark paper): the texture's colour until it is drawn.</summary>
        public static readonly Color Backdrop = new(0.36f, 0.33f, 0.29f, 1f);
        /// <summary>The time the draws have taken (ms, summed; tests).</summary>
        public static double DrawMs { get; private set; }

        /// <summary>Whether a portrait has been drawn (until then the texture is its backdrop: a view may show initials).</summary>
        public static bool Ready(Texture t) => t is RenderTexture rt && Done.ContainsKey(rt);

        /// <summary>The frame a portrait was drawn in (-1: not drawn yet).</summary>
        public static int DrawnAt(Texture t) => t is RenderTexture rt && Done.TryGetValue(rt, out var f) ? f : -1;

        /// <summary>The cached portraits (tests read it).</summary>
        public static int Count => Cache.Count;

        /// <summary>The person's portrait for a key (an outfit state; "aged" draws the aged face), made once.</summary>
        public static RenderTexture Of(GameObject person, string key = "", int size = Size)
        {
            if (person == null) return null;
            var id = (person.GetInstanceID(), key ?? "");
            if (Cache.TryGetValue(id, out var rt) && rt != null && rt.IsCreated()) return rt;
            rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32) { name = $"portrait {person.name} {key}" };
            rt.Create();
            var was = RenderTexture.active; RenderTexture.active = rt; GL.Clear(true, true, Backdrop); RenderTexture.active = was;
            Cache[id] = rt;
            Ask(person, rt, key == "aged");
            return rt;
        }

        /// <summary>A portrait asked: its subject's Animator AlwaysAnimate until it is drawn, the draw in the next frame's step.</summary>
        private static void Ask(GameObject person, RenderTexture rt, bool aged)
        {
            if (!_hooked) { AfterPasses.Step += DrawDue; _hooked = true; }
            var a = person.GetComponentInChildren<Animator>();
            if (a != null && !Held.ContainsKey(a)) { Held[a] = a.cullingMode; a.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
            Pending.Add((person, rt, aged, Time.frameCount));
        }

        /// <summary>The step's draws: every portrait asked in an earlier frame, then each subject's culling mode put back.</summary>
        private static void DrawDue()
        {
            if (Pending.Count == 0 && Again.Count == 0) return;
            var f = Time.frameCount;
            var drawn = new List<Animator>();
            for (var i = 0; i < Again.Count; i++)
            {
                var p = Again[i];
                var gone = p.Person == null || p.Rt == null;
                if (!gone && HandAtTheFace(p.Person) && Time.time < p.Until) continue;
                Again.RemoveAt(i--);
                if (gone) continue;
                if (!HandAtTheFace(p.Person)) { Render(p.Person, p.Rt, p.Aged); Done[p.Rt] = f; }
                var a = p.Person.GetComponentInChildren<Animator>();
                if (a != null) drawn.Add(a);
            }
            for (var i = 0; i < Pending.Count; i++)
            {
                var p = Pending[i];
                if (p.Asked >= f) continue;
                Pending.RemoveAt(i--);
                if (p.Person == null || p.Rt == null) continue;
                var a = p.Person.GetComponentInChildren<Animator>();
                var t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                Render(p.Person, p.Rt, p.Aged);
                DrawMs += (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                Done[p.Rt] = f;
                if (HandAtTheFace(p.Person)) Again.Add((p.Person, p.Rt, p.Aged, Time.time + AgainFor));
                if (a != null) drawn.Add(a);
            }
            // (each subject's own culling mode back once none of its portraits waits)
            foreach (var a in drawn)
            {
                if (a == null || !Held.TryGetValue(a, out var mode)) continue;
                if (Pending.Exists(p => p.Person != null && p.Person.GetComponentInChildren<Animator>() == a)
                    || Again.Exists(p => p.Person != null && p.Person.GetComponentInChildren<Animator>() == a)) continue;
                if (a.cullingMode == AnimatorCullingMode.AlwaysAnimate) a.cullingMode = mode;
                Held.Remove(a);
            }
            foreach (var k in new List<Animator>(Held.Keys)) if (k == null) Held.Remove(k);
        }

        /// <summary>Drops a person's portraits (their outfit or face changed).</summary>
        public static void Forget(GameObject person)
        {
            if (person == null) return;
            var gone = new List<(int, string)>();
            foreach (var k in Cache.Keys) if (k.Item1 == person.GetInstanceID()) gone.Add(k);
            foreach (var k in gone) { Done.Remove(Cache[k]); Cache[k].Release(); Object.Destroy(Cache[k]); Cache.Remove(k); }
            // (asked and not drawn: dropped, the culling mode put back)
            Pending.RemoveAll(p => p.Person == person);
            Again.RemoveAll(p => p.Person == person);
            var a = person.GetComponentInChildren<Animator>();
            if (a != null && Held.TryGetValue(a, out var mode)) { if (a.cullingMode == AnimatorCullingMode.AlwaysAnimate) a.cullingMode = mode; Held.Remove(a); }
        }

        private static Mesh _baked;

        /// <summary>The top of the skull as the body is drawn now (its skinned mesh baked; the highest point within 25 cm of
        /// the head's line, so a raised hand or a hat's brim does not count), world height; null with no skinned body.</summary>
        private static float? TopOfHead(GameObject person, Vector3 near)
        {
            SkinnedMeshRenderer body = null;
            foreach (var r in person.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (r.sharedMesh == null || !r.enabled || r.name.IndexOf("hair", System.StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (body == null || r.sharedMesh.vertexCount > body.sharedMesh.vertexCount) body = r;
            }
            if (body == null) return null;
            _baked ??= new Mesh { name = "portrait bake" };
            body.BakeMesh(_baked, true);
            var m = Matrix4x4.TRS(body.transform.position, body.transform.rotation, Vector3.one);   // (baked with its scale, in its place and turn)
            var verts = _baked.vertices;
            float? top = null;
            var line = new Vector2(near.x, near.z);
            foreach (var v in verts)
            {
                var w = m.MultiplyPoint3x4(v);
                if ((new Vector2(w.x, w.z) - line).sqrMagnitude > 0.25f * 0.25f) continue;
                if (top == null || w.y > top.Value) top = w.y;
            }
            return top;
        }

        /// <summary>Between a person's eyes, by the rig's own eye bones (world), as the head is held now: bowed, turned or raised, and
        /// whatever a hand does over it; null on a rig without them.</summary>
        public static Vector3? BetweenTheEyes(GameObject person)
        {
            var animator = person != null ? person.GetComponentInChildren<Animator>() : null;
            if (animator == null || !animator.isHuman) return null;
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (head == null) return null;
            Transform l = animator.GetBoneTransform(HumanBodyBones.LeftEye), r = animator.GetBoneTransform(HumanBodyBones.RightEye);
            if (l == null || r == null)
                foreach (var b in head.GetComponentsInChildren<Transform>(true))
                {
                    if (l == null && b.name.EndsWith(" LEye", System.StringComparison.Ordinal)) l = b;
                    else if (r == null && b.name.EndsWith(" REye", System.StringComparison.Ordinal)) r = b;
                }
            return l != null && r != null ? (l.position + r.position) * 0.5f : null;
        }

        /// <summary>Whether a hand is at the person's face now: its knuckles (or the wrist, on a rig without them) within a hand's length and
        /// a half of the point between the eyes.</summary>
        public static bool HandAtTheFace(GameObject person)
        {
            if (BetweenTheEyes(person) is not { } eyes) return false;
            var a = person.GetComponentInChildren<Animator>();
            bool Near(HumanBodyBones knuckle, HumanBodyBones wrist)
            {
                var t = a.GetBoneTransform(knuckle); if (t == null) t = a.GetBoneTransform(wrist);
                return t != null && (t.position - eyes).sqrMagnitude < 0.24f * 0.24f;
            }
            return Near(HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftHand) || Near(HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightHand);
        }

        /// <summary>What of a person their portrait shows: all they are and wear, without the weapon in the hand or on the back (a barrel
        /// stood behind the face like a white pole).</summary>
        public static Renderer[] Shown(GameObject person)
        {
            var fighter = person.GetComponentInChildren<SecondFace.Game.Fighting.Fighter>();
            var weapon = fighter != null ? fighter.Weapon : null;
            var all = person.GetComponentsInChildren<Renderer>();
            return weapon == null ? all : System.Array.FindAll(all, r => !r.transform.IsChildOf(weapon));
        }

        /// <summary>The eyes stand this far before the middle of the head and this far over the face's middle (m).</summary>
        private const float EyesAhead = 0.08f, EyesOver = 0.015f;

        private static void Render(GameObject person, RenderTexture rt, bool aged)
        {
            var camera = Studio.Camera;
            var animator = person.GetComponentInChildren<Animator>();
            // the pose as the game shows it, final: drawn in the step after the passes, on a frame its Animator wrote on its own pass
            // (AlwaysAnimate since the asking: a townsperson's animator is culled off camera, its bones may never have run) and every
            // pass corrected (O3)
            var head = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            var root = person.transform;
            var at = head != null ? head.position + Vector3.up * 0.05f : root.position + Vector3.up * 1.6f;
            // checked against the body as drawn (play-ch1 T41: a townsperson's portrait showed her jacket): the face sits about
            // 13 cm under the top of the skull; a head bone that disagrees by more than 8 cm gives way to the drawn body
            // (only where the rig has no eyes to go by: the highest point near the head's line is a hand over the brow, or the back of a
            // bowed head, and the portrait showed the empty ground over the face: two of ten townspeople in Shale, 2026-12-22)
            var gaze = BetweenTheEyes(person);
            var top = gaze == null ? TopOfHead(person, head != null ? head.position : root.position + Vector3.up * 1.6f) : null;
            if (top != null && Mathf.Abs(at.y - (top.Value - 0.13f)) > 0.08f)
            {
                Debug.Log($"Portraits: {person.name}: the head bone at {at.y - root.position.y:0.00} m, the drawn face at {top.Value - 0.13f - root.position.y:0.00} m: framed on the drawn face");
                at.y = top.Value - 0.13f;
            }
            // which way the face looks: from the head to the eyes (a person not yet animated stands in the model's own pose,
            // which faces away from the Humanoid forward the animation turns them to)
            var forward = Vector3.ProjectOnPlane(root.forward, Vector3.up).normalized;
            Renderer eyes = null;
            foreach (var r in person.GetComponentsInChildren<Renderer>()) if (r.name.StartsWith("Eyes_")) { eyes = r; break; }
            if (eyes != null && head != null)
            {
                var look = Vector3.ProjectOnPlane(eyes.bounds.center - head.position, Vector3.up);
                if (look.magnitude > 0.02f) forward = look.normalized;
            }
            if (gaze is { } g)
            {
                var look = Vector3.ProjectOnPlane(g - head.position, Vector3.up);
                if (look.magnitude > 0.02f) forward = look.normalized;
                at = g - forward * EyesAhead - Vector3.up * EyesOver;
            }
            if (forward.sqrMagnitude < 0.5f) forward = Vector3.forward;
            var right = Vector3.Cross(Vector3.up, forward);
            // three-quarter view from the front left, a little above the eyes
            camera.transform.position = at + forward * 0.95f + right * -0.28f + Vector3.up * 0.04f;
            camera.transform.LookAt(at);
            camera.fieldOfView = 20f;
            camera.backgroundColor = Backdrop;   // the notebook's dark paper
            Studio.Light(forward);

            // the person alone, near, aged if asked
            var renderers = Shown(person);
            var layers = new int[renderers.Length];
            for (var i = 0; i < renderers.Length; i++) { layers[i] = renderers[i].gameObject.layer; renderers[i].gameObject.layer = Layer; }
            var lod = person.GetComponentInChildren<LODGroup>();
            lod?.ForceLOD(0);
            var sculpt = person.GetComponentInChildren<FaceSculpt>();
            var age = sculpt != null ? sculpt.Aged : 0f;
            if (sculpt != null && aged) { sculpt.Aged = 1f; sculpt.Apply(); }

            try { Studio.Render(rt); }
            finally
            {
                if (sculpt != null && aged) { sculpt.Aged = age; sculpt.Apply(); }
                lod?.ForceLOD(-1);
                for (var i = 0; i < renderers.Length; i++) if (renderers[i] != null) renderers[i].gameObject.layer = layers[i];
            }
        }
    }
}
