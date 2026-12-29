using System;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>One moment of a seated clip: the trunk's, the arms' and the thighs' turns in the body's own frame (it faces +z), which way each knee
    /// lies from its hip, where each wrist lies on its thigh, and how far the body still is from the seat.</summary>
    internal sealed class SeatPose
    {
        /// <summary>A wrist on its own thigh: along it (0 the hip, 1 the knee), round it (0 on top, outward more; radians), from its line (m), and how much of the
        /// hand lies there (0: it is in the air).</summary>
        public struct Lying { public float Along, Round, Off, W; }

        public readonly Quaternion[] Q = new Quaternion[SeatTracks.Bones];
        public Vector3 KneeL, KneeR;
        public Lying L, R;
        /// <summary>How high the hips still are (1 standing, 0 on the seat), and how far ahead of their seated place (1 over the feet).</summary>
        public float Up, Ahead;

        public void Copy(SeatPose o)
        {
            Array.Copy(o.Q, Q, Q.Length); KneeL = o.KneeL; KneeR = o.KneeR; L = o.L; R = o.R; Up = o.Up; Ahead = o.Ahead;
        }

        /// <summary>This pose taken back towards an earlier one by <paramref name="w"/>.</summary>
        public void Back(SeatPose was, float w)
        {
            if (w <= 0f) return;
            for (var i = 0; i < Q.Length; i++) Q[i] = Quaternion.Slerp(Q[i], was.Q[i], w);
            KneeL = Vector3.Slerp(KneeL, was.KneeL, w); KneeR = Vector3.Slerp(KneeR, was.KneeR, w);
            L = Mix(L, was.L, w); R = Mix(R, was.R, w);
            Up = Mathf.Lerp(Up, was.Up, w); Ahead = Mathf.Lerp(Ahead, was.Ahead, w);
        }

        // (a hand in the air has no place on the thigh: the other moment's place stands for both)
        private static Lying Mix(Lying a, Lying b, float w)
        {
            if (a.W <= 0.01f) { a.Along = b.Along; a.Round = b.Round; a.Off = b.Off; }
            if (b.W <= 0.01f) { b.Along = a.Along; b.Round = a.Round; b.Off = a.Off; }
            return new Lying { Along = Mathf.Lerp(a.Along, b.Along, w), Round = Mathf.Lerp(a.Round, b.Round, w), Off = Mathf.Lerp(a.Off, b.Off, w), W = Mathf.Lerp(a.W, b.W, w) };
        }
    }

    /// <summary>
    /// How people sit down, sit and get up: the seated clips the Microsoft Rocketbox library ships for the very skeletons our people have (MIT licence), women's
    /// and men's apart, baked by <c>tools/unity/motion/seated_bake.mjs</c> into <c>Resources/Seated</c>. Piece 0 is sitting down, 1 getting up, the rest what
    /// somebody does meanwhile: they breathe, shift a hand, look about. All of them set out from one pose, so any may follow any. Seen in a mirror each serves a
    /// second person.
    /// </summary>
    internal sealed class SeatTracks
    {
        /// <summary>The bones, in the file's order: the hips to the head (0 to 5), the left arm from the collarbone to the hand (6 to 9), the right (10 to 13), the thighs.</summary>
        public const int Bones = 16, Chest = 3, Head = 5, ArmL = 6, ArmR = 10, ThighL = 14, ThighR = 15;
        public const int Down = 0, Up = 1, First = 2;
        public static readonly HumanBodyBones[] Of16 = { HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck, HumanBodyBones.Head,
            HumanBodyBones.LeftShoulder, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
            HumanBodyBones.RightShoulder, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg };
        private static readonly int[] Other = { 0, 1, 2, 3, 4, 5, 10, 11, 12, 13, 6, 7, 8, 9, 15, 14 };
        private const int Shorts = Bones * 4 + 16, Knees = Bones * 4, Hands = Knees + 6, Hips = Hands + 8;

        private static SeatTracks _women, _men;
        public static SeatTracks Of(bool woman) => woman ? (_women ??= Read("Seated/seated_f")) : (_men ??= Read("Seated/seated_m"));

        private float _fps; private Quaternion[] _across; private int[] _from, _count; private short[] _d;
        private readonly SeatPose _next = new();

        public int Pieces => _from.Length;
        public float Length(int piece) => (_count[piece] - 1) / _fps;

        private static SeatTracks Read(string name)
        {
            var file = Resources.Load<TextAsset>(name);
            if (file == null) { Debug.LogError("SeatTracks: no " + name); return null; }
            var b = file.bytes; var o = 4;
            int Int() { var v = BitConverter.ToInt32(b, o); o += 4; return v; }
            float Float() { var v = BitConverter.ToSingle(b, o); o += 4; return v; }
            if (b.Length < 20 || b[0] != 'S' || b[1] != 'E' || b[2] != 'A' || b[3] != 'T' || Int() != 1) { Debug.LogError("SeatTracks: " + name + " is not a file of this kind"); return null; }
            var t = new SeatTracks { _fps = Int() }; var bones = Int(); var pieces = Int();
            if (bones != Bones || pieces <= First) { Debug.LogError("SeatTracks: " + name + " has other bones"); return null; }
            t._across = new Quaternion[Bones]; for (var i = 0; i < Bones; i++) t._across[i] = new Quaternion(Float(), Float(), Float(), Float());
            t._from = new int[pieces]; t._count = new int[pieces]; for (var i = 0; i < pieces; i++) { t._from[i] = Int(); t._count[i] = Int(); }
            t._d = new short[(b.Length - o) / 2]; Buffer.BlockCopy(b, o, t._d, 0, t._d.Length * 2);
            return t;
        }

        /// <summary>The pose <paramref name="time"/> seconds into a piece; <paramref name="mirrored"/>: left for right.</summary>
        public void At(int piece, float time, bool mirrored, SeatPose into)
        {
            var f = Mathf.Clamp(time * _fps, 0f, _count[piece] - 1); var k = Mathf.Min((int)f, _count[piece] - 1); var w = f - k;
            Frame(_from[piece] + k, mirrored, into);
            if (w <= 1e-3f || k + 1 >= _count[piece]) return;
            Frame(_from[piece] + k + 1, mirrored, _next); into.Back(_next, w);
        }

        private void Frame(int frame, bool mirrored, SeatPose p)
        {
            var o = frame * Shorts;
            Quaternion Turn(int b) { var i = o + b * 4; return new Quaternion(_d[i], _d[i + 1], _d[i + 2], _d[i + 3]).normalized; }
            Vector3 Way(int i) => new Vector3(_d[o + i], _d[o + i + 1], _d[o + i + 2]) / 32767f;
            SeatPose.Lying Hand(int i) => new() { Along = _d[o + i] / 10000f, Round = _d[o + i + 1] / 10000f, Off = _d[o + i + 2] / 50000f, W = _d[o + i + 3] / 32767f };
            p.Up = _d[o + Hips] / 10000f; p.Ahead = _d[o + Hips + 1] / 10000f;
            if (!mirrored)
            {
                for (var b = 0; b < Bones; b++) p.Q[b] = Turn(b);
                p.KneeL = Way(Knees); p.KneeR = Way(Knees + 3); p.L = Hand(Hands); p.R = Hand(Hands + 4);
                return;
            }
            for (var b = 0; b < Bones; b++) { var q = Turn(Other[b]); p.Q[b] = new Quaternion(q.x, -q.y, -q.z, q.w) * _across[b]; }
            var l = Way(Knees + 3); var r = Way(Knees); p.KneeL = new Vector3(-l.x, l.y, l.z); p.KneeR = new Vector3(-r.x, r.y, r.z);
            p.L = Hand(Hands + 4); p.R = Hand(Hands);
        }
    }
}
