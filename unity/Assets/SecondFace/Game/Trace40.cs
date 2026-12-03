// TEMP diagnostic trace (u49): never committed.
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace SecondFace.Game
{
    public static class Trace40
    {
        public static readonly HashSet<Animator> Watch = new();
        private static readonly StringBuilder B = new();
        public static string File40 => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results", "trace40.txt"));
        public static void L(string s) { B.Append(s).Append('\n'); if (B.Length > (1 << 20)) Flush(); }
        public static void Flush()
        {
            if (B.Length == 0) return;
            try { File.AppendAllText(File40, B.ToString()); } catch (System.Exception e) { Debug.LogWarning("Trace40: " + e.Message); }
            B.Clear();
        }
    }
}
