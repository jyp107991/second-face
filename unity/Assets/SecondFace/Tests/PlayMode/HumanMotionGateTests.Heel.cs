// TEMP heel (m4after, 2026-12-22; a pick only, never for main). It writes no verdict. PREREG_HEEL.
// The writers of patch 40's arm, in every tree: *_f4.csv.gz (every F4 sample after a throw, and every one over 10 cm/s elsewhere in the fight:
// frame, foot, end, speed, heights) and *_heel.csv.gz (where a foot was kept by its heel: person, state, foot, frames, times taken).
// The switch is the tree line "heel" (Fighter.HeelOn, Getup.cs): u2 = u1's lines and "heel". The lines of u1, n1 and m1 are m3feet's to set, the three alike.
#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using SecondFace.Game.Fighting;
using UnityEngine.TestTools;
using NUnit.Framework;

namespace SecondFace.Tests
{
    public partial class HumanMotionGateTests
    {
        // the launch's own noise: twenty people through the same tree twice (n1 and m1 are u1 under other names)
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(GetupSetup))] public IEnumerator Heeln_1() => Pick3Run(1, "n1", "m1");
        [UnityTest, Timeout(Pick3Min), PrebuildSetup(typeof(GetupSetup))] public IEnumerator Heeln_2() => Pick3Run(5, "n1", "m1");
    }

    public sealed partial class MotionProbe
    {
        /// <summary>Every F4 sample of every visit, with the frame, the foot and the end it was read at (the gate's own sampler, asked once more).</summary>
        public readonly List<(string State, List<(int I, int Side, bool Ball, float V, float Hh, float Bh)> S)> F4All = new(); private float _f4Fps;
        public void F4Keep()
        {
            if (_f4Now.Count == 0 || string.IsNullOrEmpty(_minState)) return;
            var w = new List<(int I, int Side, bool Ball, float V, float Hh, float Bh)>(); F4Samples(_f4Now, new List<float>(), _f4Fps, w); F4All.Add((_minState, w));
        }
    }

    public sealed partial class Pick3Tree
    {
        private readonly StringBuilder _f4 = new("person,state,visit,frame,foot,end,cm_s,heel_cm,ball_cm\n");
        /// <summary>One person's F4 samples as the gate judged them, visit by visit, before its table is made.</summary>
        public void F4Of(MotionProbe p)
        {
            p.F4Keep(); var c = CultureInfo.InvariantCulture; var visit = new Dictionary<string, int>();
            foreach (var (state, s) in p.F4All)
            {
                visit.TryGetValue(state, out var n); visit[state] = n + 1;
                var all = state.EndsWith("_thrown");
                foreach (var q in s)
                    if (all || q.V > 10f && state.StartsWith("combat:"))
                        _f4.Append(p.Person).Append(',').Append(state).Append(',').Append(n).Append(',').Append(q.I).Append(q.Side == 0 ? ",L," : ",R,").Append(q.Ball ? "ball," : "heel,").Append(q.V.ToString("0.00", c)).Append(',').Append((q.Hh * 100f).ToString("0.00", c)).Append(',').Append((q.Bh * 100f).ToString("0.00", c)).Append('\n');
            }
        }

        private sealed class Kept { public int Seen, N, Times; public bool Was; }
        private readonly Dictionary<(string Person, string State, bool Measured, bool Left), Kept> _kept = new();
        /// <summary>One person's frame: which feet are kept by the heel.</summary>
        public void Heel(string person, string state, bool measured, Fighter f)
        {
            if (f == null) return;
            for (var s = 0; s < 2; s++)
            {
                var on = s == 0 ? f.HeelL : f.HeelR; var k = (person, state, measured, s == 0);
                if (!_kept.TryGetValue(k, out var u)) _kept[k] = u = new Kept();
                u.Seen++; if (on) { u.N++; if (!u.Was) u.Times++; }
                u.Was = on;
            }
        }
        private void HeelOut()
        {
            Gz("_f4.csv.gz", _f4.ToString());
            var sb = new StringBuilder("person,state,measured,foot,frames,on_heel,times\n");
            foreach (var kv in _kept.Where(x => x.Value.N > 0).OrderBy(x => x.Key.Person, StringComparer.Ordinal).ThenBy(x => x.Key.State, StringComparer.Ordinal))
                sb.Append(kv.Key.Person).Append(',').Append(kv.Key.State).Append(kv.Key.Measured ? ",1," : ",0,").Append(kv.Key.Left ? "L," : "R,").Append(kv.Value.Seen).Append(',').Append(kv.Value.N).Append(',').Append(kv.Value.Times).Append('\n');
            Gz("_heel.csv.gz", sb.ToString());
        }
        private void Gz(string end, string text)
        {
            using var o = File.Create(Path.Combine(Dir, _file + end)); using var z = new GZipStream(o, CompressionMode.Compress); var by = Encoding.UTF8.GetBytes(text); z.Write(by, 0, by.Length);
        }
    }
}
#endif
