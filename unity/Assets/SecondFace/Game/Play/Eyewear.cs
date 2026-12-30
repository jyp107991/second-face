using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using SecondFace.Core.Npc;
using SecondFace.Game.People;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// The glasses, goggles or mask somebody of the cast is written with (Core <see cref="EyewearOf"/>), on the bone of their head or neck. The shapes are made for each head
    /// offline (tools/unity/people/eyewear.py, Resources/Eyewear.bytes) from between its eyes; where that is on the body, and how large it stands, is read from the
    /// bones of its eyes and its nose.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Eyewear : MonoBehaviour
    {
        /// <summary>The object's name begins so (a name of a layer: whoever looks for the person's own body passes it by).</summary>
        public const string Named = "layer_eyewear_";

        private static readonly int GrimeId = Shader.PropertyToID("_Grime"), WearId = Shader.PropertyToID("_Wear");
        /// <summary>The library's skeleton at rest (m): between the eyes' bones and half of what is between them, the nose's bone from there, and the middle of the
        /// eyes themselves, which the shapes are made from.</summary>
        private const float HalfEyes = 0.0300f, NoseDown = 0.02776f, NoseAhead = 0.03901f, EyesUp = 0.0005f, EyesAhead = 0.0091f;

        private static Dictionary<string, Mesh> _made;
        private static Material _stuff;

        /// <summary>What is worn; null while nothing is.</summary>
        public Renderer Worn { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Fresh() { _made = null; _stuff = null; }

        /// <summary>Puts on what this character is written with; null when that is nothing, or the body is not one it was made for.</summary>
        /// <param name="rb">The library's body that stands for them.</param>
        public static Eyewear Put(GameObject body, string npc, string rb)
        {
            if (body == null || npc == null || !EyewearOf.All.TryGetValue(npc, out var kind)) return null;
            if (body.TryGetComponent<Eyewear>(out var on)) return on.Worn != null ? on : null;
            on = body.AddComponent<Eyewear>();   // (tried once for a body, whatever comes of it)
            if (rb == null || !Read() || !_made.TryGetValue(rb + ":" + kind, out var mesh)) { Debug.LogWarning($"Eyewear: no {kind} for {npc} in the body {rb}"); return null; }
            if (EyewearOf.AtThroat(kind))
            {
                if (!on.Hang(mesh, kind)) Debug.LogWarning($"Eyewear: {npc} has no neck to hang a {kind} at");
                return on.Worn != null ? on : null;
            }
            Transform head = null, left = null, right = null, nose = null;
            foreach (var t in body.GetComponentsInChildren<Transform>(true))
                switch (t.name) { case "Bip01 Head": head = t; break; case "Bip01 LEye": left = t; break; case "Bip01 REye": right = t; break; case "Bip01 MNose": nose = t; break; }
            if (head == null || left == null || right == null || nose == null) { Debug.LogWarning($"Eyewear: {npc} has no bones of a face"); return null; }
            on.Wear(mesh, kind, head, left.position, right.position, nose.position);
            return on;
        }

        /// <summary>What is worn at the throat rides the neck's bone. It is made where it lies on that body at rest (up the second, ahead the third, from the feet); the
        /// body's own mesh, whose bones' poses at rest say where that is on the bone, has up the third and back the second (<see cref="MachineShell"/>).</summary>
        private bool Hang(Mesh mesh, string kind)
        {
            var set = GetComponentInChildren<RbLayerSet>(true); var own = set != null ? set.Body() : null;
            if (own == null || own.sharedMesh == null) return false;
            var bones = own.bones; var rest = own.sharedMesh.bindposes;
            var n = System.Array.FindIndex(bones, b => b != null && b.name == "Bip01 Neck");
            if (n < 0 || n >= rest.Length) return false;
            var turn = Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f)); var at = rest[n] * turn;
            if (kind == EyewearOf.Hung)
            {
                // (what hangs down lies on the chest, and only its strap goes with the neck: on the neck alone the goggles stood a hand before her as soon as it leaned back)
                var chest = System.Array.FindIndex(bones, b => b != null && b.name == "Bip01 Spine2");
                if (chest < 0 || chest >= rest.Length) return false;
                mesh.bindposes = new[] { rest[chest] * turn, at };
                var go = new GameObject(Named + kind) { layer = gameObject.layer };
                go.transform.SetParent(transform, false);
                var r = go.AddComponent<SkinnedMeshRenderer>();
                r.sharedMesh = mesh; r.bones = new[] { bones[chest], bones[n] }; r.rootBone = bones[chest];
                var box = GeometryUtility.CalculateBounds(mesh.vertices, rest[chest] * turn); box.size *= 1.3f; r.localBounds = box;
                r.skinnedMotionVectors = false;
                Dress(r, kind);
                return true;
            }
            var t = Made(mesh, kind).transform;
            t.SetParent(bones[n], false);
            t.localPosition = at.GetColumn(3); t.localRotation = at.rotation; t.localScale = at.lossyScale;
            return true;
        }

        private void Wear(Mesh mesh, string kind, Transform head, Vector3 left, Vector3 right, Vector3 nose)
        {
            var mid = (left + right) * 0.5f;
            var size = Vector3.Distance(left, right) / (2f * HalfEyes);
            var side = (right - left).normalized;
            var down = Vector3.ProjectOnPlane(nose - mid, side).normalized;   // (from the eyes to the nose: ahead and down)
            var over = Vector3.Cross(down, side);
            var a = Mathf.Atan2(NoseDown, NoseAhead);
            var ahead = down * Mathf.Cos(a) + over * Mathf.Sin(a);
            var up = over * Mathf.Cos(a) - down * Mathf.Sin(a);
            var t = Made(mesh, kind).transform;
            t.SetParent(head, false);
            t.SetPositionAndRotation(mid + (up * EyesUp + ahead * EyesAhead) * size, Quaternion.LookRotation(ahead, up));
            var s = head.lossyScale; t.localScale = new Vector3(size / s.x, size / s.y, size / s.z);
        }

        private GameObject Made(Mesh mesh, string kind)
        {
            var go = new GameObject(Named + kind) { layer = gameObject.layer };
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            Dress(go.AddComponent<MeshRenderer>(), kind);
            return go;
        }

        private void Dress(Renderer r, string kind)
        {
            Worn = r;
            Worn.sharedMaterial = _stuff;
            var block = new MaterialPropertyBlock();
            block.SetFloat(GrimeId, kind == EyewearOf.Glasses ? 0.1f : 0.3f); block.SetFloat(WearId, kind == EyewearOf.Glasses ? 0.2f : 0.5f);
            Worn.SetPropertyBlock(block);
        }

        private static bool Read()
        {
            if (_made != null && _stuff != null) return true;
            var data = Resources.Load<TextAsset>("Eyewear"); var shader = Resources.Load<Shader>("MachineSkin");
            if (data == null || shader == null) return false;
            _stuff = new Material(shader) { name = "eyewear" };
            _made = new Dictionary<string, Mesh>();
            using var gz = new GZipStream(new MemoryStream(data.bytes), CompressionMode.Decompress);
            using var r = new BinaryReader(gz);
            if (new string(r.ReadChars(4)) != "EYE1") throw new InvalidDataException("not the cast's eyewear");
            for (var left = r.ReadInt32(); left > 0; left--)
            {
                var id = new string(r.ReadChars(r.ReadByte())); int nv = r.ReadInt32(), nt = r.ReadInt32();
                var at = new Vector3[nv]; var normal = new Vector3[nv]; var colour = new Color32[nv]; var stuff = new Vector3[nv];
                for (var i = 0; i < nv; i++) at[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                for (var i = 0; i < nv; i++) normal[i] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()).normalized;
                for (var i = 0; i < nv; i++) colour[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte());
                for (var i = 0; i < nv; i++) stuff[i] = new Vector3(r.ReadByte(), r.ReadByte(), r.ReadByte()) / 255f;
                var corners = new int[nt];
                for (var i = 0; i < nt; i++) corners[i] = r.ReadUInt16();
                var mesh = new Mesh { name = Named + id };
                mesh.vertices = at; mesh.normals = normal; mesh.colors32 = colour; mesh.SetUVs(0, stuff);
                mesh.SetUVs(1, System.Array.ConvertAll(at, p => EyewearOf.AtThroat(id.Substring(id.IndexOf(':') + 1)) ? p : p + Vector3.up * 1.6f));   // (how high on a person it is: the shader's dirt is heaviest at the feet)
                mesh.triangles = corners; mesh.RecalculateBounds();
                var hung = id.EndsWith(":" + EyewearOf.Hung, System.StringComparison.Ordinal);
                if (hung) mesh.boneWeights = System.Array.ConvertAll(at, p => { var neck = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.02f, -0.08f, p.z)); return new BoneWeight { boneIndex0 = 0, weight0 = 1f - neck, boneIndex1 = 1, weight1 = neck }; });   // (the chest, and the neck from its sides back)
                mesh.UploadMeshData(!hung);   // (the poses of the bones are put to it on the body)
                _made[id] = mesh;
            }
            return true;
        }
    }
}
