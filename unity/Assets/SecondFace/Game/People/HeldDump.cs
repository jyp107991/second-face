using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace SecondFace.Game.People
{
    /// <summary>TEMP held (rifle lane 2026-12-22, branch wip/pick-held1 only, never for main): every frame of the held arms' step in the fight, written
    /// small (HeldCodec). On only while the TEMP test runs. It reads transforms and the clearance's arrays; it writes nothing the game reads. The file:
    /// 'HLD1', then records: N (a name: its number, the name), O (a person once: their number, name, the skin's arrays and the bones' lists), F (a frame:
    /// the person's number, then HeldCodec's walk), gzip.</summary>
    public static class HeldDump
    {
        public static bool On; public static BinaryWriter W; private static Stream _file;
        private static readonly Dictionary<string, int> Names = new(); private static string _state = ""; private static int _from; private static bool _kept;
        private static readonly List<ArmClearance> People = new(); public static readonly Dictionary<string, int> Said = new();
        private struct Held1Tail { }
        public static int Name(string s)
        {
            s ??= "";
            if (Names.TryGetValue(s, out var i)) return i;
            Names[s] = i = Names.Count; W.Write((byte)'N'); W.Write(i); W.Write(s); return i;
        }
        public static void State(string state, bool kept) { if (state != null && state != _state) { _state = state; _from = Time.frameCount; } _kept = kept; }
        public static int StateNow => Name(_state);
        public static int Idx => Time.frameCount - _from;
        public static bool Kept => _kept;
        public static void Say(string what) { if (!Said.ContainsKey(what)) Debug.LogError("TEMP held: " + what); Said[what] = Said.TryGetValue(what, out var n) ? n + 1 : 1; }

        public static void Begin(string path, IEnumerable<GameObject> people)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)); Names.Clear(); Said.Clear(); People.Clear(); _state = ""; _from = 0; _kept = false;
            _file = new System.IO.Compression.GZipStream(File.Create(path), System.IO.Compression.CompressionLevel.Optimal);
            W = new BinaryWriter(new BufferedStream(_file, 1 << 16)); W.Write(new[] { (byte)'H', (byte)'L', (byte)'D', (byte)'1' });
            foreach (var g in people) { var c = g.GetComponentInChildren<ArmClearance>(true); if (c == null) Say(g.name + " has no clearance"); else { People.Add(c); c.HeldBegin(g.name.StartsWith("gate_") ? g.name.Substring(5) : g.name, People.Count - 1); } }
            On = true; Hook(true);
        }
        public static void End()
        {
            On = false; Hook(false); foreach (var c in People) if (c != null) c.HeldEnd(); People.Clear();
            if (W != null) { W.Dispose(); W = null; _file = null; }
        }
        private static void Tails() { if (On) foreach (var c in People) if (c != null) c.HeldTail(); }
        private static void Hook(bool on)
        {
            var loop = UnityEngine.LowLevel.PlayerLoop.GetCurrentPlayerLoop();
            for (var i = 0; i < loop.subSystemList.Length; i++)
            {
                if (loop.subSystemList[i].type != typeof(UnityEngine.PlayerLoop.PostLateUpdate)) continue;
                var l = new List<UnityEngine.LowLevel.PlayerLoopSystem>(loop.subSystemList[i].subSystemList ?? new UnityEngine.LowLevel.PlayerLoopSystem[0]);
                l.RemoveAll(s => s.type == typeof(Held1Tail));
                if (on) l.Insert(0, new UnityEngine.LowLevel.PlayerLoopSystem { type = typeof(Held1Tail), updateDelegate = Tails });
                loop.subSystemList[i].subSystemList = l.ToArray();
            }
            UnityEngine.LowLevel.PlayerLoop.SetPlayerLoop(loop);
        }
    }

    public sealed partial class ArmClearance
    {
        private string _hWho; private int _hNo = -1; private HeldCodec _hCodec; private HeldCodec.Frame _hFrame; private Transform[] _hBones; private int[] _hList; private double _hOff; private SecondFace.Game.Fighting.Fighter _hFighter;
        internal void HeldBegin(string who, int no) { _hWho = who; _hNo = no; _hCodec = null; _hFrame = null; }
        internal void HeldEnd() { _hNo = -1; _hCodec = null; _hFrame = null; }
        private static void Raw<T>(BinaryWriter b, NativeArray<T> a) where T : struct
        {
            var size = Unity.Collections.LowLevel.Unsafe.UnsafeUtility.SizeOf<T>(); b.Write(a.Length); b.Write(size);
            if (a.Length > 0) b.Write(a.Reinterpret<byte>(size).ToArray());
        }
        private static void Ints(BinaryWriter b, int[] a) { b.Write(a.Length); foreach (var i in a) b.Write(i); }
        private static double OffSum(BodySkin.SkinK s) { double so = 0; for (var i = 0; i < s.N; i++) so += s.Off[i] * (1 + i % 7); for (var i = 0; i < s.dOff.Length; i++) so += s.dOff[i] * (1 + i % 11); return so; }

        /// <summary>The step's inputs, before the job runs.</summary>
        private void HeldIn(JobData d, K k)
        {
            _hFrame = null;
            if (!HeldDump.On || _hNo < 0) return;
            var any = false; for (var i = 0; i < 5; i++) any |= d.Held[i].On != 0;
            if (!any) return;
            var s = k.Sk;
            if (s.Clock[2] != 1) { HeldDump.Say(_hWho + ": the skin's spacing was not measured yet (the frame left out)"); return; }
            var off = OffSum(s);
            if (_hCodec == null || off != _hOff) { _hOff = off; if (!HeldOnce(d, k)) { _hNo = -1; return; } }
            var tr = transform; var f = new HeldCodec.Frame
            {
                F = Time.frameCount, Gate = HeldDump.StateNow, Idx = HeldDump.Idx, Dt = d.In[0].Dt, Root = F3(tr.position), RootRot = Q4(tr.rotation), Cam = d.In[0].Cam, SkHips = s.Hips, FlankL = s.FlankL, FlankR = s.FlankR, Carrying = s.Carrying,
                M = new float4x4[_hList.Length],
            };
            if (_hFighter == null) { _hFighter = GetComponent<SecondFace.Game.Fighting.Fighter>(); if (_hFighter == null) _hFighter = GetComponentInParent<SecondFace.Game.Fighting.Fighter>(); }
            f.Cur = HeldDump.Name(_hFighter != null ? _hFighter.Current : "");
            var n = d.In[0];
            f.Flags = (n.Again != 0 ? HeldCodec.Again : 0) | (n.HasCam != 0 ? HeldCodec.HasCam : 0) | (n.Holding != 0 ? HeldCodec.Holding : 0) | (n.Gesture != 0 ? HeldCodec.Gesture : 0) | (n.Moving != 0 ? HeldCodec.Moving : 0)
                | (n.Halted != 0 ? HeldCodec.Halted : 0) | (n.NoController != 0 ? HeldCodec.NoController : 0) | (n.SitOrPick != 0 ? HeldCodec.SitOrPick : 0) | (HeldDump.Kept ? HeldCodec.Kept : 0);
            var st = d.State.Reinterpret<int>(Unity.Collections.LowLevel.Unsafe.UnsafeUtility.SizeOf<State>()); if (st.Length != f.State.Length) { HeldDump.Say("the state has " + st.Length + " words"); _hNo = -1; return; }
            for (var i = 0; i < st.Length; i++) f.State[i] = st[i];
            for (var i = 0; i < 5; i++)
            {
                var h = d.Held[i]; if (h.On == 0) continue; var on = h.Mode != 0;
                f.Held[i] = new HeldCodec.HeldSlot { Bits = 1 | (on ? 2 : 0) | (h.HasPole != 0 ? 4 : 0) | (h.Crouched != 0 ? 8 : 0), W = h.W, A = on ? h.WeaponPos : h.Wrist, R = on ? h.WeaponRot : h.Rot, B = h.GripOff, C = h.Pole, D = h.CentreScaled, S = h.PalmInWeapon, T = h.InvFrame };
            }
            for (var i = 0; i < _hList.Length; i++) f.M[i] = _hBones[i].localToWorldMatrix;
            _hFrame = f;
        }
        /// <summary>What the step left, before it is set on the bones.</summary>
        private void HeldDone(JobData d)
        {
            if (_hFrame == null) return;
            for (var i = 0; i < 6; i++) { var n = d.Named[ArmBones[i]]; _hFrame.Lr[i] = n < 0 ? new float4(0f, 0f, 0f, 1f) : d.Rig[n].LR; }
            for (var i = 0; i < 8; i++) _hFrame.Out[i] = d.OutF[OHeld + i];
        }
        /// <summary>The bones as drawn, and the frame written.</summary>
        internal void HeldTail()
        {
            var f = _hFrame; _hFrame = null;
            if (f == null || f.F != Time.frameCount) return;
            f.Tail = new float4x4[_hList.Length]; for (var i = 0; i < _hList.Length; i++) f.Tail[i] = _hBones[i].localToWorldMatrix;
            HeldDump.W.Write((byte)'F'); HeldDump.W.Write((byte)_hNo); _hCodec.Write(HeldDump.W, f);
        }
        private bool HeldOnce(JobData d, K k)
        {
            var s = k.Sk; var need = new HashSet<Transform>();
            for (var i = 0; i < s.UsedBones.Length; i++) need.Add(d.Skel[s.UsedBones[i]]); for (var i = 0; i < s.DBones.Length; i++) need.Add(d.Skel[s.DBones[i]]);
            foreach (var b in d.Bones) need.Add(b);
            var neck = _animator.GetBoneTransform(HumanBodyBones.Neck); var hipsB = _animator.GetBoneTransform(HumanBodyBones.Hips); var own = new[] { _hips, hipsB, neck, _tl, _kl, _tr, _kr };
            foreach (var t in own) if (t != null) need.Add(t);
            need.Remove(null);
            int Deep(Transform t) { var n = 0; for (; t != null; t = t.parent) n++; return n; }
            _hBones = need.OrderBy(Deep).ThenBy(t => t.name, System.StringComparer.Ordinal).ToArray(); var at = new Dictionary<Transform, int>(); for (var i = 0; i < _hBones.Length; i++) at[_hBones[i]] = i;
            var skel = new Dictionary<Transform, int>(); for (var i = 0; i < d.Skel.Length; i++) if (d.Skel[i] != null && !skel.ContainsKey(d.Skel[i])) skel[d.Skel[i]] = i;
            _hList = _hBones.Select(t => skel.TryGetValue(t, out var i) ? i : -1).ToArray();
            var par = _hBones.Select(t => { for (t = t.parent; t != null; t = t.parent) if (at.TryGetValue(t, out var i)) return i; return -1; }).ToArray();
            foreach (var t in _hBones) { var q = t.lossyScale; if (Mathf.Abs(q.x - 1f) > 1e-3f || Mathf.Abs(q.y - 1f) > 1e-3f || Mathf.Abs(q.z - 1f) > 1e-3f) { HeldDump.Say(_hWho + ": " + t.name + " is scaled " + q + " (not recorded)"); return false; } }
            var o = HeldDump.W; o.Write((byte)'O'); o.Write((byte)_hNo); o.Write(_hWho);
            using (var set = new NativeArray<Settings>(1, Allocator.Temp)) { var one = set; one[0] = k.S; Raw(o, one); }
            Raw(o, d.Named); Raw(o, d.Ranges); o.Write(d.SlotLen);
            o.Write(d.Bones.Length); foreach (var t in d.Bones) o.Write(t != null ? t.name : "");
            o.Write(d.Skel.Length); foreach (var t in d.Skel) o.Write(t != null ? t.name : "");
            // (every array the skin's reckonings read, in the get-up dump's order, so that the step can be run again outside Unity)
            foreach (var i in new[] { s.N, s.Body, s.HasW1, s.HasX, s.HasFlank, s.Drawn, s.KMax, s.Clock[2] }) o.Write(i);
            Raw(o, s.P0); Raw(o, s.P1); Raw(o, s.N0); Raw(o, s.N1); Raw(o, s.XP); Raw(o, s.XNo); Raw(o, s.XD); Raw(o, s.D0); Raw(o, s.D1);
            Raw(o, s.W); Raw(o, s.W1); Raw(o, s.XW); Raw(o, s.Off); Raw(o, s.Spacing); Raw(o, s.B0); Raw(o, s.B1); Raw(o, s.XN); Raw(o, s.XB); Raw(o, s.Flank); Raw(o, s.Flags);
            Raw(o, s.Start); Raw(o, s.UsedBones); Raw(o, s.DBones); Raw(o, s.DBind);
            Raw(o, s.dPos); Raw(o, s.dDelta); Raw(o, s.dB); Raw(o, s.dW); Raw(o, s.dK); Raw(o, s.dWeld); Raw(o, s.dFanStart); Raw(o, s.dFan);
            Raw(o, s.hLeft); Raw(o, s.hRight); Raw(o, s.hStart); Raw(o, s.hCount); Raw(o, s.hOrder); Raw(o, s.dFl); Raw(o, s.dFlip); Raw(o, s.dTri); Raw(o, s.dOff);
            o.Write(s.dq.Length); o.Write(s.dM.Length); o.Write(s.hLo.Length);
            Ints(o, _hList); Ints(o, par); Ints(o, d.Bones.Select(t => t != null ? at[t] : -1).ToArray()); Ints(o, Enumerable.Range(0, d.Rig.Length).Select(i => d.Rig[i].Parent).ToArray());
            Ints(o, own.Select(t => t != null ? at[t] : -1).ToArray()); o.Write(_hBones.Length); foreach (var t in _hBones) o.Write(t.name);
            _hCodec = new HeldCodec(par); return true;
        }
    }
}
