using System;
using System.IO;
using Unity.Mathematics;

namespace SecondFace.Game.People
{
    /// <summary>TEMP held (rifle lane 2026-12-22, branch wip/pick-held1 only, never for main): one person's frame of the held arms' step, small enough to
    /// keep the whole cast. The same walk over the values writes and reads them: whole numbers, each as its change from that person's frame before. A
    /// bone is kept as its turn and place under its parent as the reader will have it, so nothing adds up along the chain (turn 0.003 degrees, place 0.005 mm).</summary>
    public sealed class HeldCodec
    {
        public sealed class Frame
        {
            public int F, Gate, Cur, Idx, Flags;       // the frame, the gate's state, the fighter's state (names by number), frames since the gate's state began; bits below
            public float Dt; public float3 Root, Cam, SkHips; public float4 RootRot; public float FlankL, FlankR, Carrying;
            public int[] State = new int[50];           // ArmClearance.State's own bits, as the step got it
            public HeldSlot[] Held = new HeldSlot[5];
            public float4x4[] M, Tail;                  // the listed bones as the step got them, and as drawn
            public float4[] Lr = new float4[6];         // the six arm bones' turns as the step left them
            public float[] Out = new float[8];          // the search's own report: planes tried, plane, clear, depth (right, left)
        }
        public struct HeldSlot { public int Bits; public float W; public float3 A, B, C, D; public float4 R, S, T; }   // (Bits: 1 on, 2 the off hand on the weapon, 4 a pole, 8 crouched)
        public const int Again = 1, HasCam = 2, Holding = 4, Gesture = 8, Moving = 16, Halted = 32, NoController = 64, SitOrPick = 128, Kept = 256, LooksOn = 512;

        private readonly int[] _par, _prev = new int[4096]; private readonly float4[] _qa, _qb; private readonly float4x4[] _wa, _wb; private int _k; private BinaryWriter _w; private BinaryReader _r;
        /// <summary><paramref name="parents"/>: each listed bone's parent in the list, before it (-1: under the person's root).</summary>
        public HeldCodec(int[] parents) { _par = parents; var n = parents.Length; _qa = new float4[n]; _qb = new float4[n]; _wa = new float4x4[n]; _wb = new float4x4[n]; }

        private int I(int v)
        {
            var k = _k++;
            if (_w != null)
            {
                var d = unchecked(v - _prev[k]); var z = unchecked((uint)((d << 1) ^ (d >> 31)));
                while (z >= 128) { _w.Write((byte)(z | 128)); z >>= 7; }
                _w.Write((byte)z);
            }
            else
            {
                uint z = 0; var s = 0; while (true) { var b = _r.ReadByte(); z |= (uint)(b & 127) << s; if (b < 128) break; s += 7; }
                v = unchecked(_prev[k] + ((int)(z >> 1) ^ -(int)(z & 1)));
            }
            _prev[k] = v; return v;
        }
        private float V(float v, float scale) => I((int)math.round(math.clamp(v * scale, -2e9f, 2e9f))) / scale;
        private float3 P(float3 v, float scale = 1e5f) => new(V(v.x, scale), V(v.y, scale), V(v.z, scale));
        private float4 Q(float4 q, float scale) { var r = new float4(V(q.x, scale), V(q.y, scale), V(q.z, scale), V(q.w, scale)); var l = math.length(r); return l > 1e-6f ? r / l : new float4(0f, 0f, 0f, 1f); }
        private int Bits(float v) => I(math.asint(v));

        private static float4 Turn(float4x4 m) => new quaternion(new float3x3(m.c0.xyz, m.c1.xyz, m.c2.xyz)).value;
        private static float4x4 Place(float3 p, float4 q) => new(new quaternion(q), p);
        private static float4x4 Under(float4x4 par, float4x4 m) { var t = math.transpose(new float3x3(par.c0.xyz, par.c1.xyz, par.c2.xyz)); var r = math.mul(t, new float3x3(m.c0.xyz, m.c1.xyz, m.c2.xyz)); return new float4x4(r, math.mul(t, m.c3.xyz - par.c3.xyz)); }

        private void Bones(ref float4x4[] m, float4x4 root, float4[] last, float4x4[] w)
        {
            var n = _par.Length; m ??= new float4x4[n];
            for (var i = 0; i < n; i++)
            {
                var par = _par[i] < 0 ? root : w[_par[i]]; float3 p = default; var q = new float4(0f, 0f, 0f, 1f);
                if (_w != null) { var l = Under(par, m[i]); p = l.c3.xyz; q = Turn(l); if (math.dot(q, last[i]) < 0f) q = -q; }
                p = P(p); q = Q(q, 20000f); last[i] = q;
                w[i] = math.mul(par, Place(p, q)); if (_r != null) m[i] = w[i];
            }
        }

        private void Walk(Frame f)
        {
            _k = 0;
            f.F = I(f.F); f.Gate = I(f.Gate); f.Cur = I(f.Cur); f.Idx = I(f.Idx); f.Flags = I(f.Flags); f.Dt = math.asfloat(Bits(f.Dt));
            f.Root = P(f.Root); f.RootRot = Q(f.RootRot, 1e6f); f.Cam = P(f.Cam, 1e3f); var root = Place(f.Root, f.RootRot);
            f.SkHips = P(f.SkHips - f.Root) + f.Root; f.FlankL = V(f.FlankL, 1e5f); f.FlankR = V(f.FlankR, 1e5f); f.Carrying = V(f.Carrying, 1e4f);
            for (var i = 0; i < f.State.Length; i++) f.State[i] = I(f.State[i]);
            for (var i = 0; i < 5; i++)
            {
                _k = Slots + i * 32;   // (each slot at a fixed place: one turned off leaves the numbers after it where they were)
                var h = f.Held[i]; h.Bits = I(h.Bits); h.W = math.asfloat(Bits(h.W)); var on = (h.Bits & 1) != 0;
                if (on)
                {
                    // (a wrist and a pole are places in the world, kept from the root; a weapon's under the hand as they are)
                    var off = (h.Bits & 2) != 0; h.A = off ? P(h.A, 1e6f) : P(h.A - f.Root) + f.Root; h.R = Q(h.R, 1e5f); if ((h.Bits & 4) != 0) h.C = P(h.C - f.Root) + f.Root; else h.C = float3.zero;
                    if (off) { h.B = P(h.B, 1e6f); h.S = Q(h.S, 1e5f); h.T = Q(h.T, 1e5f); h.D = P(h.D, 1e6f); }
                }
                f.Held[i] = h;
            }
            _k = Slots + 5 * 32;
            Bones(ref f.M, root, _qa, _wa);
            Bones(ref f.Tail, root, _qb, _wb);
            for (var i = 0; i < 6; i++) f.Lr[i] = Q(f.Lr[i], 1e5f);
            for (var i = 0; i < 8; i++) f.Out[i] = V(f.Out[i], 1000f);
        }
        private const int Slots = 128;
        public void Write(BinaryWriter w, Frame f) { _w = w; _r = null; Walk(f); }
        public Frame Read(BinaryReader r) { _w = null; _r = r; var f = new Frame(); Walk(f); return f; }
    }
}
