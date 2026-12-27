using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using SecondFace.Core.Npc;
using SecondFace.Game.People;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// A machine's body over the one that stands and moves for it (Core <see cref="Machines"/>): its plating, its cased head with the lens and the dark
    /// sheath under them, on the same bones, drawn in place of the man's skin, hair and clothes. Made once from Resources/Machine.bytes
    /// (tools/unity/people/machine.py, from that very body, so it fits it) and shared by all of them.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MachineShell : MonoBehaviour
    {
        /// <summary>The renderers' names begin so (a name of a layer: whoever looks for the person's own body passes them by).</summary>
        public const string Named = "layer_machine_";

        private static readonly int GrimeId = Shader.PropertyToID("_Grime"), WearId = Shader.PropertyToID("_Wear");
        private static Dictionary<string, Mesh> _pieces;
        private static Material _stuff;
        private static int _bones;

        private readonly List<SkinnedMeshRenderer> _worn = new();
        public IReadOnlyList<SkinnedMeshRenderer> Worn => _worn;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Fresh() { _pieces = null; _stuff = null; }

        /// <summary>Puts the plating on the body that stands for this character; null when the character is no machine, or the body is not the one it was made for.</summary>
        public static MachineShell Put(GameObject body, string npc)
        {
            if (body == null || npc == null || !Machines.All.TryGetValue(npc, out var make)) return null;
            if (!body.TryGetComponent<MachineShell>(out var shell))
            {
                var set = body.GetComponentInChildren<RbLayerSet>(true);
                var own = set != null ? set.Body() : null;
                if (own == null || !Read()) return null;
                var bones = own.bones;
                if (bones.Length != _bones) { Debug.LogWarning($"MachineShell: {npc} stands in a body of {bones.Length} bones, the plating is for {_bones}"); return null; }
                shell = body.AddComponent<MachineShell>();
                shell.Wear(own, bones, make);
            }
            shell.Hide();
            return shell;
        }

        private void Wear(SkinnedMeshRenderer own, Transform[] bones, Machines.Make make)
        {
            var block = new MaterialPropertyBlock();
            block.SetFloat(GrimeId, (float)make.Grime); block.SetFloat(WearId, (float)make.Wear);
            Piece("body");
            foreach (var p in make.Pieces) Piece(p);

            void Piece(string id)
            {
                if (!_pieces.TryGetValue(id, out var mesh)) return;
                var go = new GameObject(Named + id) { layer = own.gameObject.layer };
                var t = go.transform; var at = own.transform;
                t.SetParent(at.parent, false);
                t.localPosition = at.localPosition; t.localRotation = at.localRotation; t.localScale = at.localScale;
                var r = go.AddComponent<SkinnedMeshRenderer>();
                r.sharedMesh = mesh; r.bones = bones; r.rootBone = own.rootBone; r.localBounds = own.localBounds;
                r.updateWhenOffscreen = own.updateWhenOffscreen; r.skinnedMotionVectors = false;
                r.sharedMaterial = _stuff;
                r.SetPropertyBlock(block);
                _worn.Add(r);
            }
        }

        /// <summary>The man under it is not drawn, nor what he has on since (his clothes are made anew when he is dressed again).</summary>
        public void Hide()
        {
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (!r.name.StartsWith(Named, System.StringComparison.Ordinal)) r.forceRenderingOff = true;
        }

        private static Vector3 Laid(Vector3 p) => new(p.x, -p.z, p.y);

        private static bool Read()
        {
            if (_pieces != null && _stuff != null) return true;
            var data = Resources.Load<TextAsset>("Machine"); var shader = Resources.Load<Shader>("MachineSkin");
            if (data == null || shader == null) { Debug.LogWarning("MachineShell: no plating in this build"); return false; }
            _stuff = new Material(shader) { name = "machine" };
            _pieces = new Dictionary<string, Mesh>();
            using var gz = new GZipStream(new MemoryStream(data.bytes), CompressionMode.Decompress);
            using var r = new BinaryReader(gz);
            if (new string(r.ReadChars(4)) != "MCH1") throw new InvalidDataException("not a machine's plating");
            var bind = new Matrix4x4[r.ReadInt32()];
            for (var b = 0; b < bind.Length; b++) { var m = new Matrix4x4(); for (var k = 0; k < 16; k++) m[k] = r.ReadSingle(); bind[b] = m; }
            _bones = bind.Length;
            for (var left = r.ReadInt32(); left > 0; left--)
            {
                var id = new string(r.ReadChars(r.ReadByte())); int nv = r.ReadInt32(), nt = r.ReadInt32();
                var at = new Vector3[nv]; var normal = new Vector3[nv]; var colour = new Color32[nv]; var stuff = new Vector3[nv]; var weights = new BoneWeight[nv];
                for (var i = 0; i < nv; i++) at[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                for (var i = 0; i < nv; i++) normal[i] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()).normalized;
                for (var i = 0; i < nv; i++) colour[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte());
                for (var i = 0; i < nv; i++) stuff[i] = new Vector3(r.ReadByte(), r.ReadByte(), r.ReadByte()) / 255f;
                for (var i = 0; i < nv; i++) weights[i] = new BoneWeight { boneIndex0 = r.ReadByte(), boneIndex1 = r.ReadByte(), boneIndex2 = r.ReadByte(), boneIndex3 = r.ReadByte() };
                for (var i = 0; i < nv; i++)
                {
                    var w = weights[i];
                    (w.weight0, w.weight1, w.weight2, w.weight3) = (r.ReadByte() / 255f, r.ReadByte() / 255f, r.ReadByte() / 255f, r.ReadByte() / 255f);
                    weights[i] = w;
                }
                var corners = new int[nt];
                for (var i = 0; i < nt; i++) corners[i] = r.ReadUInt16();
                var mesh = new Mesh { name = Named + id };
                // (it is written as a person stands, up the second and ahead the third; the body's own mesh, whose bones it hangs on, has up the third and
                // back the second: put on as written, it lay two metres off, face down, 2026-12-27)
                mesh.vertices = System.Array.ConvertAll(at, Laid); mesh.normals = System.Array.ConvertAll(normal, Laid); mesh.colors32 = colour; mesh.SetUVs(0, stuff);
                mesh.SetUVs(1, at);   // (where it is on the body at rest: the dirt and the rust stay in their place as it moves)
                mesh.boneWeights = weights; mesh.bindposes = bind; mesh.triangles = corners;
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                _pieces[id] = mesh;
            }
            return true;
        }
    }
}
