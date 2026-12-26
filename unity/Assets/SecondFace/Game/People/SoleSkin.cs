using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using SecondFace.Core.Npc;
using Unity.Mathematics;
using UnityEngine;

namespace SecondFace.Game.People
{
    /// <summary>
    /// (T3, ruled 2026-12-20) Each foot's lowest point of skin now, from the body's own mesh. The foot's vertices (every vertex the
    /// foot or toe bones move at all, within <see cref="Reach"/> of that foot's lowest vertex in the bind pose: the whole foot) are
    /// kept at build time as data (Editor <c>RocketboxSoles</c>, beside the layers: on the phone the meshes are not readable), and
    /// posed every time they are asked for from the bones as the renderer poses them: linear blend skinning at the quality tier's
    /// bone count (BodySkin's rule: the first k weights, renormalised only when cut), the lowest point per foot, in a Burst job.
    /// The fight's feet ground by it (Fighter.Feet) in place of the rigid heel, ball and toe tip, which stood over the real sole where
    /// a foot is turned (the skin under the floor to -3.6 cm in the dodge and the crouch, T3).
    /// The data names the mesh it was built from (its name, vertex count, blend shapes and skin bones, hashed: <see cref="Identity"/>)
    /// and every bone it uses by name. A body that does not match is told in the log, and its feet ground by the rigid points as
    /// before, never silently: an error in the editor and development builds (a test run with the fall-back fails), a warning in a
    /// release build. Its source hash (the model file and its .meta as built: <see cref="SourceHash"/>) is checked against the model
    /// as it is now by SoleSkinTests (the mesh's vertices are not readable at run time, in play mode as on the phone).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SoleSkin : MonoBehaviour
    {
        public const int Version = 1;
        /// <summary>How far above a foot's lowest vertex in the bind pose (m, along the body's bind up) its vertices are kept. T3 (a):
        /// the lowest point of a foot over every combat clip stood at most 22.1 cm above it (a getup's foot on its back), rounded up to
        /// 0.5 cm and 0.5 cm added; on the 15 gate people this keeps every vertex the foot moves (but five of one calf's).</summary>
        public const float Reach = 0.23f;

        /// <summary>The foot vertices (<see cref="Read"/>): "RSS1", the version, the mesh's name, vertex count, blend shape count and
        /// skin bone count, its identity (<see cref="Identity"/>) and source hash (the model file and its .meta, as built:
        /// <see cref="SourceHash"/>),
        /// the reach; the bones used (each one's index among the renderer's bones, its name and bind pose); then per foot (left, right)
        /// a count and per vertex its index in the mesh, its bind place (mesh space), four bone slots (into the bones used) and four
        /// weights, as the mesh has them.</summary>
        public TextAsset Data;
        public SkinnedMeshRenderer Body;
        public int Built;

        private sealed class Set
        {
            public string Mesh, Ident, Content;
            public int Vertices, Shapes, Bones, NL;
            public float Reach;
            public int[] SlotBone;
            public string[] SlotName;
            public float4x4[] SlotBind;
            public int[] Index;
            public float3[] Pos;
            public int4[] Slot;
            public float4[] W;
            public Vector3[][] Bear;   // (V2) SolePoints: the left foot's, its toes', the right foot's, its toes', each in its bone's frame
        }

        private static readonly Dictionary<TextAsset, Set> Cache = new();

        private Set _set;
        private Transform[] _slot;
        private NativeArray<float3> _pos;
        private NativeArray<int4> _slots;
        private NativeArray<float4> _w;
        private NativeArray<float4x4> _m;
        private NativeArray<float> _out;

        public bool Ready => _set != null && _slot != null;
        /// <summary>Why the body's soles are not used (null when they are), as told in the log.</summary>
        public string WhyNot { get; private set; }
        public int Count => _set?.Pos.Length ?? 0;
        public string Content => _set?.Content;
        /// <summary>(V2, ruled 2026-12-22) The points of a foot's skin that can bear it (<see cref="SolePoints"/>), the foot's own in the
        /// foot bone's frame and the toes' in the toes'; null when the body's soles are not used or a bone is missing.</summary>
        public Vector3[] FootL => Bear(0); public Vector3[] ToesL => Bear(1); public Vector3[] FootR => Bear(2); public Vector3[] ToesR => Bear(3);
        private Vector3[] Bear(int i) => Ready && _set.Bear != null ? _set.Bear[i] : null;

        private void Awake() => Bind();
        private void OnDestroy() => Release();

        /// <summary>Reads the data and checks it against this person's own body renderer and its bones.</summary>
        public void Bind()
        {
            Release();
            _set = null; _slot = null; WhyNot = null;
            if (Data == null) { Tell("no foot data (Second Face/Build Rocketbox people's soles)"); return; }
            Set s;
            try { s = Read(Data); }
            catch (System.Exception e) { Tell($"its foot data {Data.name} could not be read ({e.Message})"); return; }
            // this person's own body renderer, never one outside them (as BodySkin finds it)
            if (Body == null || !Body.transform.IsChildOf(transform))
            {
                Body = null;
                foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if (!r.name.StartsWith("layer_") && r.sharedMesh != null && (Body == null || r.sharedMesh.vertexCount > Body.sharedMesh.vertexCount)) Body = r;
            }
            if (Body == null || Body.sharedMesh == null) { Tell("no body renderer"); return; }
            var mesh = Body.sharedMesh; var bones = Body.bones;
            var id = Identity(mesh, bones);
            if (id != s.Ident)
            {
                Tell($"its foot data was built for mesh {s.Mesh} ({s.Vertices} vertices, {s.Shapes} blend shapes, {s.Bones} bones; identity {s.Ident}), " +
                     $"the body is {mesh.name} ({mesh.vertexCount}, {mesh.blendShapeCount}, {bones.Length}; {id})");
                return;
            }
            var slot = new Transform[s.SlotBone.Length];
            for (var i = 0; i < slot.Length; i++)
            {
                var b = s.SlotBone[i];
                var t = b >= 0 && b < bones.Length ? bones[b] : null;
                if (t == null || t.name != s.SlotName[i]) { Tell($"its bone {b} is {(t == null ? "missing" : t.name)} where the foot data has {s.SlotName[i]}"); return; }
                slot[i] = t;
            }
            _set = s; _slot = slot;
            s.Bear ??= Bearing(s, slot, GetComponentInChildren<Animator>(true));
        }

        // (V2) once a foot file, as it is loaded: each vertex goes with the bone that moves it most (its first weight)
        private static Vector3[][] Bearing(Set s, Transform[] slot, Animator a)
        {
            if (a == null || !a.isHuman) return null;
            var at = new float[3 * s.Pos.Length]; var o = new Vector3[4][];
            for (var i = 0; i < s.Pos.Length; i++) { at[3 * i] = s.Pos[i].x; at[3 * i + 1] = s.Pos[i].y; at[3 * i + 2] = s.Pos[i].z; }
            for (var side = 0; side < 2; side++)
            {
                int Slot(HumanBodyBones b) { var t = a.GetBoneTransform(b); return t == null ? -1 : System.Array.IndexOf(slot, t); }
                int foot = Slot(side == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot), toes = Slot(side == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes),
                    calf = Slot(side == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                if (foot < 0 || toes < 0 || calf < 0) return null;
                var up = math.inverse(s.SlotBind[calf]).c3 - math.inverse(s.SlotBind[foot]).c3; var (axis, sign) = SolePoints.Up(up.x, up.y, up.z);
                for (var k = 0; k < 2; k++)
                {
                    var bone = k == 0 ? foot : toes; var part = new List<int>();
                    for (var i = side == 0 ? 0 : s.NL; i < (side == 0 ? s.NL : s.Pos.Length); i++) if (s.Slot[i].x == bone) part.Add(i);
                    var ix = SolePoints.Bearing(at, part, axis, sign); if (ix.Length == 0) return null;
                    var p = o[2 * side + k] = new Vector3[ix.Length];
                    for (var i = 0; i < ix.Length; i++) p[i] = math.transform(s.SlotBind[bone], s.Pos[ix[i]]);
                }
            }
            return o;
        }

        private void Tell(string why)
        {
            WhyNot = why;
            var say = $"SoleSkin {name}: {why}; its feet ground by their rigid sole points";
            if (Debug.isDebugBuild) Debug.LogError(say); else Debug.LogWarning(say);
        }

        /// <summary>The mesh's name, identity and source hash the data was built with (for SoleSkinTests).</summary>
        public static void Stored(TextAsset data, out string mesh, out string ident, out string source)
        {
            var s = Read(data);
            mesh = s.Mesh; ident = s.Ident; source = s.Content;
        }

        /// <summary>The model the mesh is imported from, as files: SHA-256 over the model file's length (8 bytes, little-endian) and
        /// bytes, then its .meta's length and bytes (the import settings), as 64 lowercase hex digits. Written with the data at build
        /// time (Editor RocketboxSoles) and recomputed from the files by SoleSkinTests: a model changed, or imported with other
        /// settings, without its soles built again fails there. (The mesh's vertices are not readable at run time, in play mode as
        /// on the phone, so no test can hash them; ruled 2026-12-20.)</summary>
        public static string SourceHash(byte[] model, byte[] meta)
        {
            using var sha = SHA256.Create();
            void Part(byte[] b)
            {
                var n = System.BitConverter.GetBytes((long)b.Length);
                if (!System.BitConverter.IsLittleEndian) System.Array.Reverse(n);
                sha.TransformBlock(n, 0, n.Length, null, 0);
                sha.TransformBlock(b, 0, b.Length, null, 0);
            }
            Part(model); Part(meta);
            sha.TransformFinalBlock(new byte[0], 0, 0);
            var sb = new StringBuilder(64);
            foreach (var x in sha.Hash) sb.Append(x.ToString("x2"));
            return sb.ToString();
        }

        /// <summary>Each foot's lowest point of skin now (world y), posed from the bones as they stand. False (and NaN) when the body's
        /// soles are not used (<see cref="WhyNot"/>).</summary>
        public bool Lowest(out float left, out float right)
        {
            left = right = float.NaN;
            if (!Ready) return false;
            if (!_pos.IsCreated)
            {
                _pos = new NativeArray<float3>(_set.Pos, Allocator.Persistent); _slots = new NativeArray<int4>(_set.Slot, Allocator.Persistent);
                _w = new NativeArray<float4>(_set.W, Allocator.Persistent); _m = new NativeArray<float4x4>(_slot.Length, Allocator.Persistent);
                _out = new NativeArray<float>(2, Allocator.Persistent);
            }
            for (var i = 0; i < _slot.Length; i++) _m[i] = math.mul((float4x4)_slot[i].localToWorldMatrix, _set.SlotBind[i]);
            // the bones the GPU blends a vertex by: the renderer's own quality, else the project's (the editor's tier 4, the phone's
            // Vulkan tier 2), as BodySkin poses its drawn body
            var q = Body.quality != SkinQuality.Auto ? (int)Body.quality : (int)QualitySettings.skinWeights;
            new LowJob { Pos = _pos, Slot = _slots, W = _w, M = _m, NL = _set.NL, K = Mathf.Clamp(q, 1, 4), Out = _out }.Run();
            left = _out[0]; right = _out[1];
            return true;
        }

        private void Release()
        {
            if (_pos.IsCreated) { _pos.Dispose(); _slots.Dispose(); _w.Dispose(); _m.Dispose(); _out.Dispose(); }
        }

        /// <summary>The mesh as the runtime can see it on the phone (where its vertices are not readable): its name, vertex count, blend
        /// shape count and the names of the renderer's bones in order, hashed (FNV-1a, 64 bits, of their UTF-8), as hex.</summary>
        public static string Identity(Mesh mesh, Transform[] bones)
        {
            var sb = new StringBuilder();
            sb.Append(mesh.name).Append('|').Append(mesh.vertexCount).Append('|').Append(mesh.blendShapeCount).Append('|').Append(bones.Length);
            foreach (var b in bones) sb.Append('|').Append(b != null ? b.name : "");
            var h = 14695981039346656037UL;
            foreach (var c in Encoding.UTF8.GetBytes(sb.ToString())) { h ^= c; h *= 1099511628211UL; }
            return h.ToString("x16");
        }

        private static Set Read(TextAsset data)
        {
            if (Cache.TryGetValue(data, out var s)) return s;
            using var r = new BinaryReader(new MemoryStream(data.bytes));
            if (r.ReadString() != "RSS1") throw new InvalidDataException("not RSS1");
            var v = r.ReadInt32();
            if (v != Version) throw new InvalidDataException($"version {v}, not {Version}");
            s = new Set { Mesh = r.ReadString(), Vertices = r.ReadInt32(), Shapes = r.ReadInt32(), Bones = r.ReadInt32(), Ident = r.ReadString(), Content = r.ReadString(), Reach = r.ReadSingle() };
            var ns = r.ReadInt32();
            s.SlotBone = new int[ns]; s.SlotName = new string[ns]; s.SlotBind = new float4x4[ns];
            for (var i = 0; i < ns; i++)
            {
                s.SlotBone[i] = r.ReadInt32(); s.SlotName[i] = r.ReadString();
                var m = new Matrix4x4();
                for (var e = 0; e < 16; e++) m[e] = r.ReadSingle();
                s.SlotBind[i] = m;
            }
            var idx = new List<int>(); var pos = new List<float3>(); var slot = new List<int4>(); var w = new List<float4>();
            for (var side = 0; side < 2; side++)
            {
                var n = r.ReadInt32();
                if (side == 0) s.NL = n;
                for (var i = 0; i < n; i++)
                {
                    idx.Add(r.ReadInt32());
                    pos.Add(new float3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
                    var a = new int4(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte());
                    for (var k = 0; k < 4; k++) if (a[k] >= ns) throw new InvalidDataException($"slot {a[k]} of {ns}");
                    slot.Add(a);
                    w.Add(new float4(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
                }
            }
            s.Index = idx.ToArray(); s.Pos = pos.ToArray(); s.Slot = slot.ToArray(); s.W = w.ToArray();
            Cache[data] = s;
            return s;
        }

        private static float Y(float4x4 m, float4 b) => m.c0.y * b.x + m.c1.y * b.y + m.c2.y * b.z + m.c3.y;

        // a vertex's height posed: its first k weights (strongest first, as the mesh has them), renormalised only when cut
        private static float Height(NativeArray<float4x4> m, int4 s, float4 w, float3 p, int k)
        {
            var b = new float4(p, 1f);
            var nz = w.w > 0f ? 4 : w.z > 0f ? 3 : w.y > 0f ? 2 : 1; var use = math.min(nz, k);
            var y = w.x * Y(m[s.x], b); var sw = w.x;
            if (use > 1) { y += w.y * Y(m[s.y], b); sw += w.y; }
            if (use > 2) { y += w.z * Y(m[s.z], b); sw += w.z; }
            if (use > 3) { y += w.w * Y(m[s.w], b); sw += w.w; }
            return use < nz && sw > 0f ? y / sw : y;
        }

        [BurstCompile(CompileSynchronously = true, FloatMode = FloatMode.Strict, FloatPrecision = FloatPrecision.Standard)]
        private struct LowJob : IJob
        {
            [ReadOnly] public NativeArray<float3> Pos;
            [ReadOnly] public NativeArray<int4> Slot;
            [ReadOnly] public NativeArray<float4> W;
            [ReadOnly] public NativeArray<float4x4> M;
            public int NL, K;
            public NativeArray<float> Out;

            public void Execute()
            {
                float l0 = float.MaxValue, l1 = float.MaxValue;
                for (var i = 0; i < Pos.Length; i++)
                {
                    var y = Height(M, Slot[i], W[i], Pos[i], K);
                    if (i < NL) l0 = math.min(l0, y); else l1 = math.min(l1, y);
                }
                Out[0] = l0; Out[1] = l1;
            }
        }
    }
}
