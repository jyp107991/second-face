using UnityEngine;
using UnityEngine.Rendering;

namespace SecondFace.Game.World
{
    /// <summary>
    /// Interiors open instantly (BUILD_PLAN §6.A.5, step 21): when the focus (the player) is inside one of the place's
    /// buildings, its roof and what is kept on it, its doors and shutters stop drawing (doors, shutters and walls keep their
    /// shadow; over the ground the roof's goes with it and is let through in hatches, so that by day the sun lies on the floor
    /// in patches and one lamp's worth of it comes back off them: <see cref="Hatches"/>), and its walls are cut away above <see cref="CutHeight"/> over the floor by SecondFace/Weathered (globals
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
            if (found == Inside) { Bounce(); return; }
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
                Shader.SetGlobalVector(CutMin, new Vector4(cut.min.x, cut.min.y, cut.min.z, Inside.Underground ? 1 : 0));
                Shader.SetGlobalVector(CutMax, new Vector4(cut.max.x, cut.max.y, cut.max.z, 1));
                Shader.SetGlobalFloat(CutAt, Inside.WorldBounds.min.y + 0.5f + CutHeight);
                _owner = this;
            }
            else if (_owner == this)
            {
                Shader.SetGlobalVector(CutMax, Vector4.zero);
                _owner = null;
            }
            Bounce();
        }

        /// <summary>The shade of a roof that has been lifted: its footprint with a hatch in every four metres or so.</summary>
        private readonly System.Collections.Generic.Dictionary<PlaceBuilding, MeshRenderer> _shades = new();
        private Light _bounce;
        private static readonly int NightId = Shader.PropertyToID("_SF_Night");
        /// <summary>A hatch: its breadth and length, and how far one is from the next, metres.</summary>
        private const float HatchWide = 1.3f, HatchLong = 2.4f, HatchStep = 4.2f;

        /// <summary>A lifted roof's shade with its hatches: seen by the sun only.</summary>
        public static Mesh Hatches(Vector4 footprint, float height)
        {
            float x0 = footprint.x - 0.3f, z0 = footprint.y - 0.3f, w = footprint.z - footprint.x + 0.6f, d = footprint.w - footprint.y + 0.6f;
            int n = Mathf.Max(1, Mathf.RoundToInt(w / HatchStep)), m = Mathf.Max(1, Mathf.RoundToInt(d / HatchStep));
            float cw = w / n, cd = d / m, hw = Mathf.Min(HatchWide, cw * 0.4f) / 2, hd = Mathf.Min(HatchLong, cd * 0.6f) / 2;
            var at = new System.Collections.Generic.List<Vector3>(); var ids = new System.Collections.Generic.List<int>();
            void Sheet(float ax, float az, float bx, float bz)
            {
                var k = at.Count;
                at.Add(new Vector3(ax, height, az)); at.Add(new Vector3(ax, height, bz)); at.Add(new Vector3(bx, height, bz)); at.Add(new Vector3(bx, height, az));
                ids.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3, k, k + 2, k + 1, k, k + 3, k + 2 });   // (both faces: the shadow pass culls one)
            }
            for (var i = 0; i < n; i++)
                for (var j = 0; j < m; j++)
                {
                    float ax = x0 + i * cw, az = z0 + j * cd, bx = ax + cw, bz = az + cd, cx = (ax + bx) / 2, cz = (az + bz) / 2;
                    Sheet(ax, az, bx, cz - hd); Sheet(ax, cz + hd, bx, bz); Sheet(ax, cz - hd, cx - hw, cz + hd); Sheet(cx + hw, cz - hd, bx, cz + hd);
                }
            var mesh = new Mesh { name = "roof's shade" };
            mesh.SetVertices(at); mesh.SetTriangles(ids, 0);
            var up = new Vector3[at.Count]; for (var k = 0; k < up.Length; k++) up[k] = Vector3.up;
            mesh.normals = up; mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Lets the day into a building of the ground that stands open, or shuts it out again.</summary>
        private void Daylight(PlaceBuilding b, bool on)
        {
            if (b.Underground || b.Roof == null) return;
            for (var up = b.transform.parent; up != null; up = up.parent) if (up.TryGetComponent<PlaceBuilding>(out _)) return;   // (a map over or under the ground draws its own)
            var roof = b.Roof.GetComponentsInChildren<Renderer>(true);
            if (!_shades.TryGetValue(b, out var shade))
            {
                if (!on || roof.Length == 0) return;
                var go = new GameObject("roof_shade") { hideFlags = HideFlags.DontSave }; go.transform.SetParent(b.transform, false);
                go.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild = true;   // (nobody walks on it)
                go.AddComponent<MeshFilter>().sharedMesh = Hatches(b.Footprint, b.Height);
                shade = go.AddComponent<MeshRenderer>();
                shade.sharedMaterial = roof[0].sharedMaterial; shade.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                _shades[b] = shade;
            }
            shade.forceRenderingOff = !on;   // (not `enabled`, which is the whole surface's: back up from under the ground it stood over a closed roof)
            foreach (var r in roof) if (r != null) r.forceRenderingOff = on;   // (its shadow with it, the sun's mesh of it too)
        }

        /// <summary>What comes back off a sunlit floor: one light without a shadow over the middle of the room, by day.</summary>
        private void Bounce()
        {
            var day = Inside != null && !Inside.Underground ? 1f - Shader.GetGlobalFloat(NightId) : 0f;
            if (day <= 0.02f) { if (_bounce != null) _bounce.enabled = false; return; }
            if (_bounce == null)
            {
                _bounce = new GameObject("daylight") { hideFlags = HideFlags.DontSave }.AddComponent<Light>(); _bounce.transform.SetParent(transform, false);
                _bounce.type = LightType.Point; _bounce.shadows = LightShadows.None; _bounce.color = new Color(1f, 0.93f, 0.82f);
            }
            var box = Inside.WorldBounds; var reach = Mathf.Clamp(Mathf.Max(box.size.x, box.size.z) * 0.75f, 5f, 16f);
            _bounce.enabled = true; _bounce.range = reach; _bounce.intensity = day * (1.2f + reach * 0.45f);
            _bounce.transform.position = new Vector3(box.center.x, box.min.y + 0.5f + Mathf.Clamp(reach * 0.35f, 2.4f, 4.5f), box.center.z);
        }

        /// <summary>What stopped drawing when its building was opened, and whether it was throwing its own shadow.</summary>
        private readonly System.Collections.Generic.Dictionary<Renderer, bool> _lifted = new();

        /// <summary>The map a building stands in is drawn: the one under the ground only from under it, one over the place only from there.</summary>
        private bool Drawn(PlaceBuilding b)
        {
            for (var t = b.transform; t != null; t = t.parent)
                if (t.TryGetComponent<PlaceBuilding>(out var of) && (of.Underground ? !_below : of.Cavern && of != _aloft)) return false;
            return true;
        }

        /// <summary>Opens a building (its roof, doors and shutters are not drawn) or closes it. Its walls, doors and shutters keep
        /// their shadow, which is the place's own (Core SunMesh) and never opens; its roof's own goes with the roof, and the hatched shade
        /// takes its place (<see cref="Daylight"/>). What still throws its shadow itself is left throwing it.</summary>
        private void Show(PlaceBuilding b, bool on)
        {
            foreach (var t in new[] { b.Roof, b.Fittings })
            {
                if (t == null) continue;
                foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                {
                    if (!on && !_lifted.ContainsKey(r) && r.shadowCastingMode != ShadowCastingMode.ShadowsOnly)
                    {
                        var own = r.shadowCastingMode == ShadowCastingMode.On; _lifted[r] = own;
                        if (own) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly; else r.forceRenderingOff = true;
                    }
                    else if (on && _lifted.Remove(r, out var was))
                    {
                        if (was) r.shadowCastingMode = ShadowCastingMode.On; else r.forceRenderingOff = !Drawn(b);
                    }
                }
            }
            Daylight(b, !on);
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

        private void OnDestroy() { foreach (var s in _shades.Values) if (s != null && s.TryGetComponent<MeshFilter>(out var f)) Destroy(f.sharedMesh); }

        private void OnDisable()
        {
            if (_below) Surface(true);
            if (_aloft != null) Draw(_aloft, false);
            _aloft = null;
            foreach (var b in _open) if (b != null) Show(b, true);
            _open.Clear();
            Inside = null; Bounce();
            if (_owner == this) { Shader.SetGlobalVector(CutMax, Vector4.zero); _owner = null; }
        }
    }
}
