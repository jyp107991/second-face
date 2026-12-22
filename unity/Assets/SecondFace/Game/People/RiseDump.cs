using System.Collections.Generic;
using UnityEngine;

namespace SecondFace.Game.People
{
    /// <summary>TEMP crouch5 (m3feet 2026-12-22, branch wip/pick-crouch5 only): the fight's dump of the arms' clearance (the get-up dump's recorder without its falls). RiseDump.On only. Records, each: tag (4 ASCII
    /// bytes), frame (int), round (int), person (string), length (int), payload; gzip. CLIN/CLOT (ArmClearance's inputs as the
    /// job gets them / what it leaves, with its stages), SKIP (a frame the clearance did not take, and why), TAIL (the bones as drawn).
    /// Reads transforms and the clearance's arrays; writes nothing the game reads.</summary>
    public static class RiseDump
    {
        public static bool On;         // (set by the TEMP tests alone, while they run)
        public static int Round;
        private static System.IO.Stream _file;
        private static System.IO.BinaryWriter _w;
        private static readonly System.IO.MemoryStream Buf = new();
        private static readonly System.IO.BinaryWriter B = new(Buf);
        private static int _until = -1; private static string _state = ""; private static int _from;
        private static readonly List<(string Who, Transform T, SkinnedMeshRenderer Body, ArmClearance Clear)> People = new();
        /// <summary>Records everybody named at <see cref="Begin"/> from this frame on (<paramref name="state"/>: the gate's state, null as it was) up to frame <paramref name="until"/>.</summary>
        public static void Open(string state, int until) { if (state != null && state != _state) { _state = state; _from = Time.frameCount; } _until = until; }
        private struct Tail_ { }

        public static string Who(Transform t)
        {
            for (; t != null; t = t.parent) if (t.name.StartsWith("gate_")) return t.name.Substring(5);
            return "?";
        }
        public static bool In(string who) => On && _w != null && Time.frameCount <= _until && People.Exists(p => p.Who == who);

        public static void Begin(string path, IEnumerable<GameObject> people)
        {
            if (!On || _w != null) return;
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            _file = new System.IO.Compression.GZipStream(System.IO.File.Create(path), System.IO.Compression.CompressionLevel.Fastest);
            _w = new System.IO.BinaryWriter(_file);
            _w.Write(new[] { (byte)'R', (byte)'I', (byte)'S', (byte)'1' });
            People.Clear(); _until = -1; _state = ""; _from = 0;
            foreach (var g in people)
            {
                var clear = g.GetComponentInChildren<ArmClearance>(true); var skin = g.GetComponentInChildren<BodySkin>(true); var body = skin != null ? skin.Body : null;
                if (clear == null || body == null) { Debug.LogError($"TEMP crouch5: {g.name} has no clearance or no skin; not recorded"); continue; }
                var who = Who(clear.transform); People.Add((who, clear.transform, body, clear));
                var b = Rec(); b.Write(body.bones.Length); foreach (var t in body.bones) b.Write(t != null ? t.name : "");
                Put("BONE", who);
            }
            Hook(true);
        }
        public static void End()
        {
            if (_w == null) return;
            Hook(false);
            _w.Flush(); _file.Dispose(); _w = null; _file = null;
        }
        public static System.IO.BinaryWriter Rec() { Buf.SetLength(0); return B; }
        public static void Put(string tag, string who)
        {
            B.Flush();
            for (var i = 0; i < 4; i++) _w.Write((byte)tag[i]);
            _w.Write(Time.frameCount); _w.Write(Round); _w.Write(who); _w.Write((int)Buf.Length);
            _w.Write(Buf.GetBuffer(), 0, (int)Buf.Length);
        }
        public static void V(System.IO.BinaryWriter b, Vector3 v) { b.Write(v.x); b.Write(v.y); b.Write(v.z); }
        public static void Q(System.IO.BinaryWriter b, Quaternion q) { b.Write(q.x); b.Write(q.y); b.Write(q.z); b.Write(q.w); }
        private static void Tails()
        {
            if (_w == null || Time.frameCount > _until) return;
            foreach (var (who, tr, body, clear) in People)
            {
                if (tr == null || body == null) continue;
                var b = Rec();
                b.Write(_state); b.Write(Time.frameCount - _from);
                V(b, tr.position); Q(b, tr.rotation);
                b.Write(clear != null && clear.isActiveAndEnabled); b.Write(clear != null && clear.Holding);
                var bones = body.bones;
                b.Write(bones.Length);
                foreach (var t in bones)
                {
                    var m = t != null ? t.localToWorldMatrix : Matrix4x4.identity;
                    for (var c = 0; c < 4; c++) for (var k = 0; k < 3; k++) b.Write(m[k, c]);
                }
                Put("TAIL", who);
            }
        }

        private static void Hook(bool on)
        {
            var loop = UnityEngine.LowLevel.PlayerLoop.GetCurrentPlayerLoop();
            for (var i = 0; i < loop.subSystemList.Length; i++)
            {
                if (loop.subSystemList[i].type != typeof(UnityEngine.PlayerLoop.PostLateUpdate)) continue;
                var l = new List<UnityEngine.LowLevel.PlayerLoopSystem>(loop.subSystemList[i].subSystemList ?? new UnityEngine.LowLevel.PlayerLoopSystem[0]);
                l.RemoveAll(s => s.type == typeof(Tail_));
                if (on) l.Insert(0, new UnityEngine.LowLevel.PlayerLoopSystem { type = typeof(Tail_), updateDelegate = Tails });
                loop.subSystemList[i].subSystemList = l.ToArray();
            }
            UnityEngine.LowLevel.PlayerLoop.SetPlayerLoop(loop);
        }
    }
}
