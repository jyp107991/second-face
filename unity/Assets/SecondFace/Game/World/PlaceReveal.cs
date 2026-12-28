using UnityEngine;
using UnityEngine.Rendering;

namespace SecondFace.Game.World
{
    /// <summary>
    /// The see-through (docs/DESIGN_UNITY.md §2 "occlusion is solved, never fought"): while a place stands (PlaceBuilder puts
    /// this on every one) or the open world is there (<see cref="WorldStage"/>), the game camera's every frame tells SecondFace/City, /Weathered, /Dress and /Crown where the player is
    /// (the world's focus, at chest height) and where the camera is, and everything built between them, above the
    /// player's waist and within a radius of the line, dissolves (a screen-space dither, shadows kept): a five-storey
    /// front, a tower, a cliff, a warehouse never hides the player from the overhead camera. The radius follows the camera's
    /// distance (<see cref="PerMetre"/>, <see cref="MinRadius"/>–<see cref="MaxRadius"/>); a camera further than
    /// <see cref="MaxCamera"/> (a wide view, photo mode pulled back) sees the city whole. Set just before the main
    /// camera renders; other cameras (portraits, the scene view) see no hole. While two people talk it opens round both (<see cref="Two"/>); in a
    /// fight every fighter who can be seen has an opening of their own (<see cref="Fighters"/>): under a deck or behind a wall the others were names over a roof (V153).
    /// A finger goes through what is dissolved as the eye does (<see cref="Opened"/>).
    /// </summary>
    public sealed class PlaceReveal : MonoBehaviour
    {
        public const float MinRadius = 1.2f, MaxRadius = 2.6f, PerMetre = 0.09f, MaxCamera = 45f, Chest = 1.3f;

        private static readonly int At = Shader.PropertyToID("_SF_RevealAt"), From = Shader.PropertyToID("_SF_RevealFrom"),
            More = Shader.PropertyToID("_SF_RevealMore"), Count = Shader.PropertyToID("_SF_RevealCount");
        /// <summary>The most fighters beside the player it opens round (Shaders/SeeThrough.hlsl has as many).</summary>
        public const int Most = 12;
        /// <summary>How wide it opens round a fighter of one's own whose turn it is (m): the ground they may go to is seen too.</summary>
        public const float Planning = 4f;
        private static readonly (Vector3 Feet, float Wide)[] _fighters = new (Vector3, float)[Most];
        private static int _fighting, _told = -9;
        private static readonly Vector4[] _more = new Vector4[Most];
        private static Vector4 _first; private static Vector3 _eye; private static int _open;
        private static int _live;
        private static PlaceReveal _owner;
        /// <summary>The two who talk, by their feet: while set, the see-through opens round both of them, not the player alone (the
        /// conversation's camera sets it every frame and lets it go at its end).</summary>
        public static (Vector3 One, Vector3 Other)? Two;
        /// <summary>The other of the two is a thing, not a person: what stands before them must not go, or the thing itself would (V172).</summary>
        public static bool OfThing;
        /// <summary>The widest it opens for two who stand apart.</summary>
        public const float WidestTwo = 6f;
        /// <summary>Those in a fight, by their feet and how wide it opens round each at least (0: as round the player). Told every frame of the fight: a frame
        /// it is not told there is none.</summary>
        public static void Fighters(System.Collections.Generic.IReadOnlyList<(Vector3 Feet, float Wide)> all)
        {
            _fighting = Mathf.Min(all.Count, Most); _told = Time.frameCount;
            for (var i = 0; i < _fighting; i++) _fighters[i] = all[i];
        }

        /// <summary>The world whose focus is the player: the stage's own see-through is told it (under trees far from any place), a place's has
        /// its interiors'.</summary>
        public WorldService World;
        private PlaceInteriors _interiors;

        private void Awake() => _interiors = GetComponent<PlaceInteriors>();

        private void OnEnable()
        {
            if (_live++ == 0) RenderPipelineManager.beginCameraRendering += Before;
            if (_owner == null) _owner = this;
        }

        private void OnDisable()
        {
            if (_owner == this) _owner = null;
            if (--_live > 0) return;
            _live = 0;
            RenderPipelineManager.beginCameraRendering -= Before;
            Shader.SetGlobalVector(At, Vector4.zero); _first = Vector4.zero; _open = 0;
        }

        private static void Before(ScriptableRenderContext context, Camera camera)
        {
            if (_owner == null) foreach (var r in FindObjectsByType<PlaceReveal>(FindObjectsSortMode.None)) { if (r.isActiveAndEnabled) { _owner = r; break; } }
            var world = _owner == null ? null : _owner.World != null ? _owner.World : _owner._interiors != null ? _owner._interiors.World : null;
            if (world == null || camera == null || camera.cameraType != CameraType.Game || !camera.CompareTag("MainCamera"))
            {
                Shader.SetGlobalVector(At, Vector4.zero); _first = Vector4.zero; _open = 0;
                return;
            }
            if (Two is { } two) Apply(two.One, two.Other, camera.transform.position, !OfThing); else Apply(world.Focus, camera.transform.position);
        }

        /// <summary>Opens the see-through round a person standing at <paramref name="feet"/> seen from <paramref name="camera"/>
        /// (tests call it directly).</summary>
        public static void Apply(Vector3 feet, Vector3 camera) => Apply(feet, feet, camera);

        /// <summary>Opens it round two: about the middle between them, wide enough for both, and round the one (and the other, where <paramref name="both"/>)
        /// by themselves: what stands nearer to them than the middle does was left whole, and an engine they had walked round to hid the player at its own
        /// page (V172).</summary>
        public static void Apply(Vector3 one, Vector3 other, Vector3 camera, bool both = false)
        {
            var chest = (one + other) * 0.5f + Vector3.up * Chest;
            var d = Vector3.Distance(camera, chest);
            var r = d > MaxCamera ? 0f : Mathf.Clamp(d * PerMetre, MinRadius, MaxRadius);
            var half = Vector3.Distance(one, other) * 0.5f;
            if (r > 0f && half > 0.01f) r = Mathf.Max(r, Mathf.Min(half + MinRadius, WidestTwo));
            _first = new Vector4(chest.x, chest.y, chest.z, r); _eye = camera; _open = 0;
            if (r > 0f && half > 0.01f) { Own(one); if (both) Own(other); }
            if (r > 0f && Time.frameCount - _told <= 1)
                for (var i = 0; i < _fighting && _open < Most; i++)
                {
                    var at = _fighters[i].Feet + Vector3.up * Chest; var far = Vector3.Distance(camera, at);
                    if (far <= MaxCamera) _more[_open++] = new Vector4(at.x, at.y, at.z, Mathf.Max(_fighters[i].Wide, Mathf.Clamp(far * PerMetre, MinRadius, MaxRadius)));
                }
            Shader.SetGlobalVector(At, _first);
            Shader.SetGlobalVector(From, camera);
            Shader.SetGlobalVectorArray(More, _more);
            Shader.SetGlobalFloat(Count, _open);
        }

        private static void Own(Vector3 feet)
        {
            var at = feet + Vector3.up * Chest;
            _more[_open++] = new Vector4(at.x, at.y, at.z, Mathf.Clamp(Vector3.Distance(_eye, at) * PerMetre, MinRadius, MaxRadius));
        }

        /// <summary>Whether what is built at a point is dissolved now, more than half of it (as SeeThrough.hlsl reckons it for a wall).</summary>
        public static bool Opened(Vector3 p)
        {
            if (Dissolved(_first, p)) return true;
            for (var i = 0; i < _open; i++) if (Dissolved(_more[i], p)) return true;
            return false;
        }

        private static bool Dissolved(Vector4 at, Vector3 p)
        {
            if (at.w <= 0f || p.y < at.y - 0.5f) return false;
            var to = (Vector3)at - _eye; var span = to.magnitude; if (span < 0.5f) return false;
            var d = p - _eye; var along = Vector3.Dot(d, to / span);
            if (along > span - 0.6f && (p.y < at.y || (at.x - p.x) * to.x + (at.z - p.z) * to.z < 0.22f * new Vector2(to.x, to.z).magnitude)) return false;
            return along > 0f && (d - to / span * along).magnitude < at.w * Mathf.Lerp(0.45f, 1f, along / span) * 0.825f;
        }

        private static readonly System.Collections.Generic.Dictionary<Material, bool> _opens = new();
        /// <summary>Whether a solid thing met at a point is not there for the eye: its drawing is off (a roof lifted from over the player, with what stands
        /// on it), or it is dissolved there. People are never seen through.</summary>
        public static bool Gone(Collider c, Vector3 at)
        {
            var drawn = c.TryGetComponent<Renderer>(out var r);
            if (drawn && r.forceRenderingOff) return true;
            if (!Opened(at) || c.GetComponentInParent<Animator>() != null) return false;
            // (a bare box: a shape of a wall or a tower whose drawing is one with others'. The land and whatever else has a shape of its own stands as it is drawn)
            if (!drawn && (r = c.GetComponentInChildren<Renderer>()) == null) return c is BoxCollider;
            var m = r.sharedMaterial; if (m == null) return false;
            if (!_opens.TryGetValue(m, out var opens)) _opens[m] = opens = m.shader.name is "SecondFace/City" or "SecondFace/Weathered" or "SecondFace/Dress" or "SecondFace/Crown";
            return opens;
        }
    }
}
