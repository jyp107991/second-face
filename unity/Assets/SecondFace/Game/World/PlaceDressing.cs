using System;
using System.Buffers;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using SecondFace.Core.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace SecondFace.Game.World
{
    /// <summary>
    /// What lies about in a place (Core <see cref="PlaceDress"/>), made where the player is: the place's prefab holds the list of
    /// things, ten bytes each, and the cells of it (<see cref="PlaceDress.Cell"/> m) within <see cref="Near"/> of the focus are
    /// made into one mesh each on a worker thread and let go again further off. A cell is at most four draws: the things, what of
    /// them is drawn with holes, the marks on the ground, and at night the light of their lamps. Its shadows are meshes
    /// of their own, a cell each (Shade), and what people walk round is another, never drawn: it stands from the first frame, since
    /// the NavMesh is made of it. The cells themselves are kept out of the NavMesh. One map of a place has one of these; it is drawn while
    /// that map is (its surface over the ground, a cell while the player is in it).
    /// </summary>
    [DefaultExecutionOrder(-60)]   // before PlaceInteriors, which lists what is under the ground, and WorldNav
    public sealed class PlaceDressing : MonoBehaviour
    {
        /// <summary>The things and their boxes as <see cref="PlaceDress"/> packs them.</summary>
        [HideInInspector] public byte[] Things = Array.Empty<byte>(), Boxes = Array.Empty<byte>();
        /// <summary>Its lamps and the map's own lights, in the order in which they know of each other (Core <see cref="PlaceDress.Lamps"/>).</summary>
        [HideInInspector] public byte[] Lamps = Array.Empty<byte>();
        /// <summary>What of it is walked round, as outlines on the ground (Core <see cref="PlaceRound"/>).</summary>
        [HideInInspector] public byte[] Round = Array.Empty<byte>();
        /// <summary>The kits' models the story's own things are of, each with its surfaces' names (the order of its submeshes), and
        /// those things: drawn with the cells, in the place's colours (Core <see cref="DressKit.Stand"/>); their own renderers
        /// draw nothing and stay for the NavMesh.</summary>
        public Kit[] Kits = Array.Empty<Kit>();
        public MeshRenderer[] Given = Array.Empty<MeshRenderer>();
        [HideInInspector] public byte[] GivenKits = Array.Empty<byte>();
        /// <summary>Whose cloths and paints the place has (<see cref="PlaceDress.Palette"/>).</summary>
        public int Palette;
        [Serializable] public struct Kit { public string Name, Slots; public Mesh Mesh; }
        public Material Solid, CutOut, Marks, MarksOn, Light, Shade;
        /// <summary>The parent of the cells: the NavMesh leaves out what is under it.</summary>
        public Transform Holder;

        /// <summary>Cells are made within this of the focus (m, to their edge), and let go this much further out.</summary>
        public const float Near = 32f, Keep = 14f;

        private PlaceInteriors _interiors;
        private PlaceBuilding _whole;
        private readonly Dictionary<(int, int), List<int>> _things = new();
        private readonly Dictionary<(int, int), List<Stood>> _given = new();
        private readonly Dictionary<(int, int), Live> _live = new();
        private readonly List<(int, int)> _gone = new();
        private Material[] _parts;
        private PlaceDress.LampLight[] _lamps;
        private readonly Dictionary<(int, int), List<int>> _lampsIn = new();
        private static readonly int LampAtId = Shader.PropertyToID("_SF_LampAt"), LampTintId = Shader.PropertyToID("_SF_LampTint");
        private bool _lit, _shown = true;
        private float _next;
        private static readonly int NightId = Shader.PropertyToID("_SF_Night");

        private sealed class Live { public Task<Build> Task; public GameObject Go; public Mesh Mesh; public MeshRenderer Renderer; public Material[] Day, Night; public MaterialPropertyBlock Known; public int Solid; }

        /// <summary>One of the story's things as it stands in the place.</summary>
        private struct Stood { public DressKit.Model Model; public Vector3 At, Size; public float Yaw; }
        /// <summary>The kits' models read once for all places.</summary>
        private static readonly Dictionary<(Mesh, string), DressKit.Model> Models = new();
        private Task<List<SunMesh.Part>> _casts;

        /// <summary>Everything about the focus stands (a picture may be taken).</summary>
        public bool Settled { get; private set; }
        /// <summary>The cells standing, their triangles.</summary>
        public int Cells { get; private set; }
        public int Triangles { get; private set; }

        private static readonly List<PlaceDressing> Standing = new();
        private void OnEnable() => Standing.Add(this);
        private void OnDisable() => Standing.Remove(this);

        /// <summary>How far the lamps that burn about a spot light it, 0 to 1 (Core <see cref="PlaceDress.Beside"/>).</summary>
        public static float Lamplight(Vector3 at)
        {
            var most = 0f;
            foreach (var d in Standing)
            {
                if (d == null || !d._shown || d._lamps == null) continue;
                var p = d.transform.InverseTransformPoint(at);
                foreach (var l in d._lamps)
                    if (Mathf.Abs(l.P.Y - p.y) < 8f) most = Mathf.Max(most, PlaceDress.Lamplit(l.P.R, l.P.A, l.P.X - p.x, l.P.Z - p.z));
            }
            return most;
        }

        private DressKit.Solid[] _low;
        /// <summary>Whether somebody standing at a spot has their feet in something low that is not walked round (a stool, an open crate, jars): one goes
        /// through such a thing in passing, but does not stand in it to read a page (V172).</summary>
        public static bool Underfoot(Vector3 feet)
        {
            const float Foot = 0.16f;
            foreach (var d in Standing)
            {
                if (d == null || !d._shown) continue;
                if (d._low == null)
                {
                    var low = new List<DressKit.Solid>();
                    for (var k = 0; k < d.Boxes.Length / PlaceDress.SolidBytes; k++) { var b = PlaceDress.UnpackSolid(d.Boxes, k); if (!b.Walk && !b.Soft) low.Add(b); }
                    d._low = low.ToArray();
                }
                var p = d.transform.InverseTransformPoint(feet);
                foreach (var b in d._low)
                {
                    float foot = b.Y - b.Sy / 2 - p.y, top = b.Y + b.Sy / 2 - p.y;
                    if (foot < 0.5f && top > 0.2f && top < 1.2f && DressKit.Off(b, p.x, p.z) < Foot) return true;
                }
            }
            return false;
        }

        private void Awake()
        {
            _interiors = GetComponentInParent<PlaceInteriors>(true);
            _whole = GetComponent<PlaceBuilding>();
            _parts = new[] { Solid, CutOut, Marks, MarksOn, Light };
            for (var k = 0; k < Things.Length / PlaceDress.ThingBytes; k++)
            {
                var t = PlaceDress.Unpack(Things, k);
                var cell = PlaceDress.CellOf(t.X, t.Z);
                if (!_things.TryGetValue(cell, out var list)) _things[cell] = list = new List<int>();
                list.Add(k);
            }
            _lamps = PlaceDress.UnpackLamps(Lamps);
            for (var k = 0; k < _lamps.Length; k++)
            {
                if (_lamps[k].Given) continue;
                var cell = PlaceDress.CellOf(_lamps[k].P.X, _lamps[k].P.Z);
                if (!_lampsIn.TryGetValue(cell, out var list)) _lampsIn[cell] = list = new List<int>();
                list.Add(k); if (!_things.ContainsKey(cell)) _things[cell] = new List<int>();
            }
            var all = new List<Stood>();
            for (var k = 0; k < Given.Length; k++)
            {
                if (Given[k] == null) continue;
                var t = Given[k].transform; var at = transform.InverseTransformPoint(t.position); var kit = Kits[GivenKits[k]];
                if (Read(kit) is not { } model) continue;
                var s = new Stood { Model = model, At = at, Size = t.lossyScale, Yaw = (Quaternion.Inverse(transform.rotation) * t.rotation).eulerAngles.y };
                all.Add(s);
                var cell = PlaceDress.CellOf(at.x, at.z);
                if (!_given.TryGetValue(cell, out var list)) _given[cell] = list = new List<Stood>();
                list.Add(s);
                if (!_things.ContainsKey(cell)) _things[cell] = new List<int>();
            }
            Walked();
            var boxes = Boxes; if (boxes.Length > 0 || all.Count > 0) _casts = Task.Run(() => Casts(boxes, all));
        }

        /// <summary>A kit's mesh as Core makes things of it (the kits are imported readable, for the NavMesh).</summary>
        private static DressKit.Model Read(Kit kit)
        {
            if (kit.Mesh == null) return null;
            if (Models.TryGetValue((kit.Mesh, kit.Name), out var known)) return known;
            var v = kit.Mesh.vertices; var n = kit.Mesh.normals; var uv = kit.Mesh.uv; var slots = kit.Slots.Split(' ');
            var to = new List<DressKit.Vert>(v.Length); var ix = new List<int>();
            for (var s = 0; s < Mathf.Min(kit.Mesh.subMeshCount, slots.Length); s++)
            {
                var own = new Dictionary<int, int>();
                foreach (var i in kit.Mesh.GetTriangles(s))
                {
                    if (!own.TryGetValue(i, out var o))
                    {
                        own[i] = o = to.Count; var w = uv.Length > i ? uv[i] : Vector2.zero; var q = n.Length > i ? n[i] : Vector3.up;
                        to.Add(new DressKit.Vert { X = v[i].x, Y = v[i].y, Z = v[i].z, Nx = q.x, Ny = q.y, Nz = q.z, U = w.x, V = w.y, Slice = s });
                    }
                    ix.Add(o);
                }
            }
            return Models[(kit.Mesh, kit.Name)] = new DressKit.Model { Name = kit.Name, Slots = slots, V = to.ToArray(), I = ix.ToArray() };
        }

        /// <summary>What the sun sees of the dressing: its boxes and the story's things in their own shapes, a mesh a cell (as the rest of the
        /// place is given it, Core <see cref="SunMesh"/>): of one for the whole place, every triangle was drawn for every view.</summary>
        private static List<SunMesh.Part> Casts(byte[] boxes, List<Stood> all)
        {
            var sun = new SunMesh(0f); var at = new int[8]; var slim = new Dictionary<DressKit.Model, SunMesh.Part>();
            for (var k = 0; k < boxes.Length / PlaceDress.SolidBytes; k++)
            {
                var b = PlaceDress.UnpackSolid(boxes, k); if (b.Unseen) continue;
                var turn = Quaternion.Euler(0f, b.Yaw, 0f); var c = new Vector3(b.X, b.Y, b.Z);
                for (var q = 0; q < 8; q++) { var p = c + turn * Corner(b, q); at[q] = sun.Corner(p.x, p.y, p.z); }
                for (var q = 0; q < Box.Length; q += 3) sun.Face(at[Box[q]], at[Box[q + 1]], at[Box[q + 2]]);
            }
            foreach (var s in all)
            {
                if (!slim.TryGetValue(s.Model, out var part))
                {
                    var own = new SunMesh(0.12f / Mathf.Max(0.01f, s.Size.y)); DressKit.Cast(s.Model, own);
                    slim[s.Model] = part = own.Whole().FirstOrDefault() ?? new SunMesh.Part { V = Array.Empty<float>(), I = Array.Empty<int>() };
                }
                var turn = Quaternion.Euler(0f, s.Yaw, 0f); var ids = new int[part.V.Length / 3];
                for (var q = 0; q < ids.Length; q++) { var p = s.At + turn * Vector3.Scale(s.Size, new Vector3(part.V[q * 3], part.V[q * 3 + 1], part.V[q * 3 + 2])); ids[q] = sun.Corner(p.x, p.y, p.z); }
                for (var q = 0; q < part.I.Length; q += 3) sun.Face(ids[part.I[q]], ids[part.I[q + 1]], ids[part.I[q + 2]]);
            }
            return sun.Cells();
        }

        private static Vector3 Corner(in DressKit.Solid b, int q) => new((q & 1) == 0 ? -b.Sx / 2 : b.Sx / 2, (q & 2) == 0 ? -b.Sy / 2 : b.Sy / 2, (q & 4) == 0 ? -b.Sz / 2 : b.Sz / 2);

        /// <summary>How high what is walked round stands in the NavMesh, over its foot (m): more than an agent climbs (0.75 m, the project's),
        /// or the mesh went up over every crate and sack; and less than an agent is tall, or it lay on the ground inside a
        /// lorry too, an island people were set down on.</summary>
        public const float WalkedTop = 0.95f;

        /// <summary>What is walked round, as the NavMesh takes it in and nothing draws: a wall along each outline and a lid turned
        /// down, so nobody stands on it. There from the first frame, since the NavMesh is made of it.</summary>
        private void Walked()
        {
            var v = new List<Vector3>(); var i = new List<int>();
            foreach (var r in PlaceRound.Unpack(Round))
            {
                int o = v.Count, n = r.P.Length / 2;
                for (var k = 0; k < n; k++) { v.Add(new Vector3(r.P[k * 2], r.Foot, r.P[k * 2 + 1])); v.Add(new Vector3(r.P[k * 2], r.Foot + WalkedTop, r.P[k * 2 + 1])); }
                for (var k = 0; k < n; k++)
                {
                    int a = o + k * 2, b = o + (k + 1) % n * 2;
                    i.Add(a); i.Add(a + 1); i.Add(b); i.Add(b); i.Add(a + 1); i.Add(b + 1);
                    if (k > 1) { i.Add(o + 1); i.Add(a - 1); i.Add(a + 1); }
                }
            }
            if (v.Count > 0) Shades("walked", transform, v.ToArray(), i.ToArray(), false);
        }

        private void Shades(string name, Transform parent, Vector3[] v, int[] i, bool cast)
        {
            var mesh = new Mesh { name = $"dressing_{name}", indexFormat = v.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(v); mesh.SetTriangles(i, 0);
            var go = new GameObject(name) { layer = gameObject.layer };
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Shade; r.shadowCastingMode = cast ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _shades.Add(mesh);
        }
        private readonly List<Mesh> _shades = new();

        private static readonly int[] Box = DressKit.BoxFaces;

        private void Update()
        {
            var night = Shader.GetGlobalFloat(NightId) > 0.02f;
            if (night != _lit) { _lit = night; foreach (var l in _live.Values) if (l.Renderer != null) Dressed(l); }
            if (_casts is { IsCompleted: true })
            {
                if (_casts.IsFaulted) Debug.LogException(_casts.Exception);
                else foreach (var c in _casts.Result) Shades($"shade_{c.X}_{c.Z}", Holder, MemoryMarshal.Cast<float, Vector3>(c.V).ToArray(), c.I, true);
                _casts = null;
            }
            // one cell a frame is handed to the graphics card
            foreach (var kv in _live)
            {
                var l = kv.Value;
                if (l.Task == null || !l.Task.IsCompleted) continue;
                var build = l.Task.IsFaulted ? null : l.Task.Result;
                if (l.Task.IsFaulted) Debug.LogException(l.Task.Exception);
                l.Task = null;
                if (build != null) Stand(kv.Key, l, build);
                break;
            }
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.15f;
            Refresh();
        }

        /// <summary>By night the lamps' light is the last of its materials, and is told which lamps know of each other.</summary>
        private void Dressed(Live l)
        {
            l.Renderer.sharedMaterials = _lit ? l.Night : l.Day;
            if (_lit && l.Known != null) l.Renderer.SetPropertyBlock(l.Known, l.Night.Length - 1);
        }

        private void Refresh()
        {
            var world = _interiors != null ? _interiors.World : null;
            var focus = world != null ? world.Focus : Camera.main != null ? Camera.main.transform.position : transform.position;
            var shown = _whole != null ? _whole.WorldBounds.Contains(focus) : !WorldView.Underground;
            if (shown != _shown) { _shown = shown; Holder.gameObject.SetActive(shown); }
            var p = transform.InverseTransformPoint(focus);
            float Off((int X, int Z) c)
            {
                float x0 = c.X * PlaceDress.Cell, z0 = c.Z * PlaceDress.Cell;
                float dx = Mathf.Max(0f, Mathf.Max(x0 - p.x, p.x - x0 - PlaceDress.Cell)), dz = Mathf.Max(0f, Mathf.Max(z0 - p.z, p.z - z0 - PlaceDress.Cell));
                return Mathf.Sqrt(dx * dx + dz * dz);
            }
            _gone.Clear();
            foreach (var kv in _live) if (kv.Value.Task == null && (!shown || Off(kv.Key) > Near + Keep)) _gone.Add(kv.Key);
            foreach (var c in _gone) { Drop(_live[c]); _live.Remove(c); }
            var busy = 0; Cells = 0; Triangles = 0;
            foreach (var l in _live.Values) { if (l.Task != null) busy++; else if (l.Mesh != null) { Cells++; Triangles += l.Solid; } }
            var wanted = false;
            if (shown)
                while (busy < 2)
                {
                    // the nearest first
                    (int, int) best = default; var least = Near;
                    foreach (var c in _things.Keys) { if (_live.ContainsKey(c)) continue; var d = Off(c); if (d < least) { least = d; best = c; } }
                    if (least >= Near) break;
                    var list = _things[best]; var bytes = Things; _given.TryGetValue(best, out var given); var palette = Palette; var lamps = _lamps; _lampsIn.TryGetValue(best, out var its);
                    _live[best] = new Live { Task = Task.Run(() => Make(bytes, list, given, palette, lamps, its)) };
                    busy++; wanted = true;
                }
            Settled = busy == 0 && !wanted && _casts == null;
        }

        private static void Drop(Live l)
        {
            if (l.Go != null) Destroy(l.Go);
            if (l.Mesh != null) Destroy(l.Mesh);
        }

        private void OnDestroy()
        {
            foreach (var l in _live.Values) Drop(l);
            foreach (var m in _shades) Destroy(m);
        }

        // --- a cell's mesh -----------------------------------------------------------------------------------------------

        /// <summary>28 bytes: see Shaders/Dress.shader.</summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct Vertex { public float X, Y, Z; public sbyte Nx, Ny, Nz, Nw; public byte R, G, B, A; public ushort U, V; public byte Slice, Life, Metal, Smooth; }

        private static readonly VertexAttributeDescriptor[] Layout =
        {
            new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
            new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 2),
            new(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4),
        };

        /// <summary>A cell worked out, in rented arrays.</summary>
        private sealed class Build { public Vertex[] V; public int Nv; public int[] I; public int Ni; public int[] Starts = new int[6]; public Vector3 Min, Max; public Vector4[] LampAt, LampTint; }

        private static Build Make(byte[] bytes, List<int> list, List<Stood> given, int palette, PlaceDress.LampLight[] lamps, List<int> its)
        {
            var m = new DressKit.Made();
            foreach (var k in list) DressKit.Make(PlaceDress.Unpack(bytes, k), m);
            if (given != null) foreach (var s in given) DressKit.Stand(s.Model, s.At.x, s.At.y, s.At.z, s.Yaw, s.Size.x, s.Size.y, s.Size.z, palette, m);
            return Packed(m, lamps, its);
        }

        private static Build Packed(DressKit.Made m, PlaceDress.LampLight[] lamps, List<int> its)
        {
            var shine = its?.Count ?? 0;
            var b = new Build { Nv = m.V.Count + m.CutV.Count + m.Blots.Count * 4 + shine * 8, Ni = m.I.Count + m.CutI.Count + m.Blots.Count * 6 + shine * 36 };
            b.V = ArrayPool<Vertex>.Shared.Rent(b.Nv); b.I = ArrayPool<int>.Shared.Rent(b.Ni);
            b.Min = Vector3.one * 1e6f; b.Max = Vector3.one * -1e6f;
            int nv = 0, ni = 0;
            static byte U(float x) => (byte)Math.Clamp((int)(x * 255f + 0.5f), 0, 255);
            static sbyte S(float x) => (sbyte)Math.Clamp((int)Math.Round(x * 127f), -127, 127);
            void Bound(float x, float y, float z) { b.Min = Vector3.Min(b.Min, new Vector3(x, y, z)); b.Max = Vector3.Max(b.Max, new Vector3(x, y, z)); }
            void Add(List<DressKit.Vert> vs, List<int> ix)
            {
                var first = nv;
                foreach (var v in vs)
                {
                    var skin = DressKit.Skins[(int)v.Slice];
                    b.V[nv++] = new Vertex
                    {
                        X = v.X, Y = v.Y, Z = v.Z, Nx = S(v.Nx), Ny = S(v.Ny), Nz = S(v.Nz), R = U(v.R), G = U(v.G), B = U(v.B), A = U(v.Ao), U = Half(v.U), V = Half(v.V), Slice = (byte)v.Slice,
                        // (its life about the middle: over it glows to 4, under it sways to 12 cm)
                        Life = (byte)(v.Life >= 0 ? 128 + Math.Min(127, (int)(v.Life / 4f * 127f)) : 128 - Math.Min(128, (int)(-v.Life / 0.12f * 128f))), Metal = U(skin.Metal), Smooth = U(0.16f + 0.28f * skin.Smooth * (skin.Metal > 0 ? 1.3f : 0.6f)),
                    };
                    Bound(v.X, v.Y, v.Z);
                }
                foreach (var i in ix) b.I[ni++] = first + i;
            }
            Add(m.V, m.I); b.Starts[1] = ni;
            Add(m.CutV, m.CutI); b.Starts[2] = ni;
            // the marks on the open ground, drawn with it before all that stands there; then those on decks and floors
            for (var on = 0; on < 2; on++, b.Starts[2 + on] = ni) foreach (var q in m.Blots)
            {
                if (q.Y < 0.05f != (on == 0)) continue;
                float c = (float)Math.Cos(q.Yaw * Math.PI / 180), s = (float)Math.Sin(q.Yaw * Math.PI / 180); var cell = (int)q.Mark; var first = nv;
                for (var k = 0; k < 4; k++)
                {
                    float a = k is 2 or 3 ? 1 : 0, d = k is 1 or 2 ? 1 : 0, lx = (a - 0.5f) * q.Sx, lz = (d - 0.5f) * q.Sz;
                    b.V[nv++] = new Vertex
                    {
                        X = q.X + lx * c + lz * s, Y = q.Y + 0.02f, Z = q.Z - lx * s + lz * c, Ny = 127, R = U(q.Tint.R), G = U(q.Tint.G), B = U(q.Tint.B), A = U(q.A),
                        U = Half((cell % 4 + 0.004f + a * 0.992f) / 4f), V = Half((cell / 4 + 0.004f + d * 0.992f) / 4f), Life = 128, Metal = (byte)(q.Y < 0.05f ? 255 : 0), Smooth = q.Mark switch { DressKit.Mark.Puddle => 255, DressKit.Mark.Oil => 150, _ => 0 },
                    };
                    Bound(b.V[nv - 1].X, b.V[nv - 1].Y, b.V[nv - 1].Z);
                }
                foreach (var i in Quad) b.I[ni++] = first + i;
            }
            if (shine > 0) { b.LampAt = new Vector4[PlaceDress.Named]; b.LampTint = new Vector4[PlaceDress.Named]; }
            var named = new Dictionary<int, byte>(); var others = new int[PlaceDress.Others];
            byte Name(int lamp)
            {
                if (lamp < 0) return 255; if (named.TryGetValue(lamp, out var n)) return n; if (named.Count >= PlaceDress.Named) return 255;
                var p = lamps[lamp].P; var c = PlaceDress.Linear(p.Tint); n = (byte)named.Count;
                b.LampAt[n] = new Vector4(p.X, p.Y, p.Z, p.R); b.LampTint[n] = new Vector4(c.R * p.A, c.G * p.A, c.B * p.A, 0); return named[lamp] = n;
            }
            for (var j = 0; j < shine; j++)
            {
                var q = lamps[its[j]].P; var first = nv; PlaceDress.Known(lamps, its[j], others); byte o0 = Name(others[0]), o1 = Name(others[1]), o2 = Name(others[2]), o3 = Name(others[3]);
                for (var k = 0; k < 8; k++)
                {
                    float x = (k & 1) == 0 ? -1 : 1, y = (k & 2) == 0 ? -1 : 1, z = (k & 4) == 0 ? -1 : 1;
                    b.V[nv++] = new Vertex { X = q.X + x * q.R, Y = q.Y + y * q.R, Z = q.Z + z * q.R, Nx = S(x), Ny = S(y), Nz = S(z), R = U(q.Tint.R), G = U(q.Tint.G), B = U(q.Tint.B), A = U(q.A / 4f), U = Half(q.R), Slice = o0, Life = o1, Metal = o2, Smooth = o3 };
                    Bound(b.V[nv - 1].X, b.V[nv - 1].Y, b.V[nv - 1].Z);
                }
                foreach (var i in Box) b.I[ni++] = first + i;
            }
            b.Starts[5] = ni;
            return b;
        }
        private static readonly int[] Quad = { 0, 1, 2, 0, 2, 3 };

        /// <summary>A number in 16 bits (IEEE half; small ones to nothing).</summary>
        private static ushort Half(float v)
        {
            var i = BitConverter.SingleToInt32Bits(v); int s = (i >> 16) & 0x8000, e = ((i >> 23) & 255) - 112, m = (i >> 13) & 0x3ff;
            if (e <= 0) return (ushort)s;
            return e >= 31 ? (ushort)(s | 0x7bff) : (ushort)(s | e << 10 | m);
        }

        private const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;

        /// <summary>A thing the dressing makes, by itself: its mesh about its own middle, which of the materials (as <see cref="Parts"/> has them) each part of it is
        /// drawn with, and its boxes, which throw its shadow.</summary>
        public static Mesh Alone(string kind, int palette, out int[] parts, out Mesh shade)
        {
            var m = new DressKit.Made(); DressKit.Make(new DressKit.Thing { Kind = kind, Scale = 1f, Colours = palette, Seed = kind.Length * 31 }, m);
            var v = new List<Vector3>(); var ix = new List<int>();
            foreach (var b in m.Solids)
            {
                if (b.Unseen) continue;
                var turn = Quaternion.Euler(0f, b.Yaw, 0f); var first = v.Count;
                for (var q = 0; q < 8; q++) v.Add(new Vector3(b.X, b.Y, b.Z) + turn * new Vector3((q & 1) == 0 ? -b.Sx / 2f : b.Sx / 2f, (q & 2) == 0 ? -b.Sy / 2f : b.Sy / 2f, (q & 4) == 0 ? -b.Sz / 2f : b.Sz / 2f));
                foreach (var q in DressKit.BoxFaces) ix.Add(first + q);
            }
            shade = new Mesh { name = kind + "_shade" }; shade.SetVertices(v); shade.SetTriangles(ix, 0); shade.RecalculateBounds(); shade.UploadMeshData(true);
            return MeshOf(Packed(m, null, null), kind, out parts);
        }
        /// <summary>What its cells are drawn with, in order: solid, cut out, marks on the ground, marks on floors, light.</summary>
        public Material[] Parts => new[] { Solid, CutOut, Marks, MarksOn, Light };

        private static Mesh MeshOf(Build b, string name, out int[] parts)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertexBufferParams(b.Nv, Layout);
            mesh.SetVertexBufferData(b.V, 0, 0, b.Nv, 0, Quiet);
            mesh.SetIndexBufferParams(b.Ni, IndexFormat.UInt32);
            mesh.SetIndexBufferData(b.I, 0, 0, b.Ni, Quiet);
            var bounds = new Bounds(); bounds.SetMinMax(b.Min, b.Max);
            // (a part with nothing in it has no material to be drawn with; the light is the last)
            parts = Enumerable.Range(0, 5).Where(s => b.Starts[s + 1] > b.Starts[s]).ToArray();
            mesh.subMeshCount = parts.Length;
            for (var n = 0; n < parts.Length; n++) { var s = parts[n]; mesh.SetSubMesh(n, new SubMeshDescriptor(b.Starts[s], b.Starts[s + 1] - b.Starts[s]) { firstVertex = 0, vertexCount = b.Nv, bounds = bounds }, Quiet); }
            mesh.bounds = bounds;
            mesh.UploadMeshData(true);
            ArrayPool<Vertex>.Shared.Return(b.V); ArrayPool<int>.Shared.Return(b.I);
            return mesh;
        }

        private void Stand((int X, int Z) cell, Live l, Build b)
        {
            var mesh = MeshOf(b, $"dressing_{cell.X}_{cell.Z}", out var parts);
            l.Night = parts.Select(s => _parts[s]).ToArray(); l.Day = parts.Where(s => s < 4).Select(s => _parts[s]).ToArray();
            var go = new GameObject(mesh.name) { layer = gameObject.layer };
            go.transform.SetParent(Holder, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            if (b.LampAt != null && parts.Contains(4)) { l.Known = new MaterialPropertyBlock(); l.Known.SetVectorArray(LampAtId, b.LampAt); l.Known.SetVectorArray(LampTintId, b.LampTint); }
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            l.Go = go; l.Mesh = mesh; l.Renderer = r; Dressed(l);
            l.Solid = b.Starts[2] / 3;   // (counted here: a cell has the parts it needs, one or five)
        }
    }
}
