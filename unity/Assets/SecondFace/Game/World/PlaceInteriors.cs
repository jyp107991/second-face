using UnityEngine;
using UnityEngine.Rendering;

namespace SecondFace.Game.World
{
    /// <summary>
    /// Interiors open instantly (BUILD_PLAN §6.A.5, step 21): when the focus (the player) is inside one of the place's
    /// buildings, its roof and what is kept on it, its doors and shutters stop drawing (they still cast their shadow, so
    /// the room keeps its shade), and its walls are cut away above <see cref="CutHeight"/> over the floor by SecondFace/Weathered (globals
    /// _SF_CutMin, _SF_CutMax, _SF_CutHeight: one box at a time, round the building the player is in), so the camera sees the
    /// room from its usual height. A room inside a hall opens with the hall round it, and a hall with the rooms in it. An
    /// underground building (a shelter opens whole) also takes the surface away: <see cref="WorldView.Underground"/>, and this
    /// place's surface renderers stop drawing; so does a whole district under the ground (<see cref="PlaceBuilding.Cavern"/>),
    /// whose own buildings open one by one. What lies under the ground, and a map that stands clear over the place, is not drawn
    /// while the player is not in it. Leaving puts everything back. Checked ten times a second.
    /// </summary>
    [DefaultExecutionOrder(-50)]   // before WorldNav, which builds from what is drawn
    public sealed class PlaceInteriors : MonoBehaviour, WorldOrigin.IRebase
    {
        /// <summary>The floating origin's rebase (§19.1): the open building's cut-away box (the shaders' globals) moves with the world.</summary>
        public void OnRebase(Vector3 d)
        {
            if (_owner != this) return;
            var mx = Shader.GetGlobalVector(CutMax);
            if (mx.w <= 0f) return;
            var mn = Shader.GetGlobalVector(CutMin);
            Shader.SetGlobalVector(CutMin, new Vector4(mn.x + d.x, mn.y + d.y, mn.z + d.z, mn.w));
            Shader.SetGlobalVector(CutMax, new Vector4(mx.x + d.x, mx.y + d.y, mx.z + d.z, mx.w));
        }

        public WorldService World;
        /// <summary>How much wall stays standing round the room, metres over its floor.</summary>
        public float CutHeight = 1.2f;

        public PlaceBuilding Inside { get; private set; }

        private static readonly int CutMin = Shader.PropertyToID("_SF_CutMin"), CutMax = Shader.PropertyToID("_SF_CutMax"), CutAt = Shader.PropertyToID("_SF_CutHeight");
        private static PlaceInteriors _owner;
        private PlaceBuilding[] _buildings;
        private float _next;
        /// <summary>The place's surface renderers, off while the player is under it.</summary>
        private readonly System.Collections.Generic.List<Renderer> _surface = new();

        /// <summary>The buildings standing open now: the ones the player is in, and what stands in those.</summary>
        private readonly System.Collections.Generic.List<PlaceBuilding> _open = new(), _opening = new();
        /// <summary>The place's renderers under the ground, not drawn while the player is over it (they stay enabled: the NavMesh
        /// is made of them).</summary>
        private readonly System.Collections.Generic.List<Renderer> _deep = new();
        private bool _below;
        /// <summary>The map standing over the place the player is in (a tower's top; null in none).</summary>
        private PlaceBuilding _aloft;
        private static void Draw(PlaceBuilding whole, bool on) { foreach (var r in whole.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = !on; }

        private void Awake()
        {
            _buildings = GetComponentsInChildren<PlaceBuilding>(true);
            foreach (var b in _buildings)
            {
                if (b.Underground) foreach (var r in b.GetComponentsInChildren<Renderer>(true)) { r.forceRenderingOff = true; _deep.Add(r); }
                else if (b.Cavern) Draw(b, false);
            }
        }

        private Vector3 _from;
        private void Update()
        {
            // (set down somewhere else, a move, a load: at once, before the NavMesh is made round them of what is drawn there)
            if (World == null || (Time.unscaledTime < _next && (World.Focus - _from).sqrMagnitude < 36f)) return;
            _next = Time.unscaledTime + 0.1f;
            _from = World.Focus;
            Refresh();
        }

        private static bool Holds(Bounds b, Vector3 p) => p.x > b.min.x && p.x < b.max.x && p.z > b.min.z && p.z < b.max.z && p.y > b.min.y && p.y < b.max.y;

        /// <summary>Finds the building the focus is in and opens it (closing the one it left). Tests call it directly.</summary>
        public void Refresh()
        {
            if (World == null) return;
            var p = World.Focus;
            PlaceBuilding found = null;
            var below = false;
            var least = float.MaxValue;
            var cut = new Bounds();
            PlaceBuilding aloft = null;
            var lit = 0f;
            _opening.Clear();
            foreach (var b in _buildings)
            {
                var bounds = b.WorldBounds;
                if (!Holds(bounds, p)) continue;
                if (b.Underground) { below = true; lit = Mathf.Max(lit, b.Lit); }
                if (b.Cavern) { if (!b.Underground) aloft = b; continue; }
                if (_opening.Count == 0) cut = bounds; else cut.Encapsulate(bounds);
                _opening.Add(b);
                // (the smallest is the one they are in)
                var area = bounds.size.x * bounds.size.z;
                if (area < least) { least = area; found = b; }
            }
            if (below != _below || (below && lit != WorldView.Lit)) Surface(!below, lit);
            if (aloft != _aloft)
            {
                if (_aloft != null) Draw(_aloft, false);
                if (aloft != null) Draw(aloft, true);
                _aloft = aloft;
            }
            if (found == Inside) return;
            if (found != null)
                foreach (var b in _buildings)
                {
                    if (b.Cavern || b.Underground != found.Underground || _opening.Contains(b)) continue;
                    var c = b.WorldBounds.center;
                    if (Holds(cut, new Vector3(c.x, cut.center.y, c.z)) && Mathf.Abs(b.WorldBounds.min.y - cut.min.y) < 2f) _opening.Add(b);
                }
            foreach (var b in _open) if (!_opening.Contains(b)) Show(b, true);
            foreach (var b in _opening) if (!_open.Contains(b)) Show(b, false);
            _open.Clear(); _open.AddRange(_opening);
            Inside = found;
            if (Inside != null)
            {
                Shader.SetGlobalVector(CutMin, new Vector4(cut.min.x, cut.min.y, cut.min.z, 0));
                Shader.SetGlobalVector(CutMax, new Vector4(cut.max.x, cut.max.y, cut.max.z, 1));
                Shader.SetGlobalFloat(CutAt, Inside.WorldBounds.min.y + 0.5f + CutHeight);
                _owner = this;
            }
            else if (_owner == this)
            {
                Shader.SetGlobalVector(CutMax, Vector4.zero);
                _owner = null;
            }
        }

        private static void Show(PlaceBuilding b, bool on)
        {
            foreach (var t in new[] { b.Roof, b.Fittings })
            {
                if (t == null) continue;
                foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = on ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
            }
        }

        /// <summary>Under the ground: the world view goes below and this place's surface stops drawing (everything not
        /// under an underground building), what is down there starts; back up, all of it returns.</summary>
        private void Surface(bool on, float lit = 0f)
        {
            if (_below == !on) { WorldView.SetUnderground(!on, lit); return; }   // (from one of its maps under the ground to another)
            _below = !on;
            foreach (var r in _deep) if (r != null) r.forceRenderingOff = on;
            if (!on)
            {
                _surface.Clear();
                var deep = new System.Collections.Generic.HashSet<Renderer>(_deep);
                foreach (var r in GetComponentsInChildren<Renderer>())
                {
                    if (deep.Contains(r) || !r.enabled) continue;
                    r.enabled = false;
                    _surface.Add(r);
                }
            }
            else
            {
                foreach (var r in _surface) if (r != null) r.enabled = true;
                _surface.Clear();
            }
            WorldView.SetUnderground(!on, lit);
        }

        private void OnDisable()
        {
            if (_below) Surface(true);
            if (_aloft != null) Draw(_aloft, false);
            _aloft = null;
            foreach (var b in _open) if (b != null) Show(b, true);
            _open.Clear();
            Inside = null;
            if (_owner == this) { Shader.SetGlobalVector(CutMax, Vector4.zero); _owner = null; }
        }
    }
}
