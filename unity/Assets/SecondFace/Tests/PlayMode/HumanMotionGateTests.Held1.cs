// TEMP held (rifle lane, 2026-12-22; branch wip/pick-held1 only, never for main). Today's game, nothing switched: the gate's own fight with the long gun
// and the two-handed club (and the pistol for two groups), and every frame of the held arms' step written down small (Game/People/HeldDump.cs), so that a
// rule for the held arm's search, and a hold made for each body, can be tried outside Unity on the game's own frames. It writes no verdict.
//   Held1_1 .. Held1_8: the whole cast, the verdict's own groups of ten.
#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Newtonsoft.Json;
using NUnit.Framework;
using SecondFace.Game.People;
using SecondFace.Game.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    public partial class HumanMotionGateTests
    {
        private static string[] HeldArms;
        private const int HeldMost = 120 * 60 * 1000;
        [UnityTest, Timeout(HeldMost)] public IEnumerator Held1_1() => HeldRun(1, "rifle", "pistol", "club2");
        [UnityTest, Timeout(HeldMost)] public IEnumerator Held1_2() => HeldRun(2, "rifle", "club2");
        [UnityTest, Timeout(HeldMost)] public IEnumerator Held1_3() => HeldRun(3, "rifle", "club2");
        [UnityTest, Timeout(HeldMost)] public IEnumerator Held1_4() => HeldRun(4, "rifle", "club2");
        [UnityTest, Timeout(HeldMost)] public IEnumerator Held1_5() => HeldRun(5, "rifle", "pistol", "club2");
        [UnityTest, Timeout(HeldMost)] public IEnumerator Held1_6() => HeldRun(6, "rifle", "club2");
        [UnityTest, Timeout(HeldMost)] public IEnumerator Held1_7() => HeldRun(7, "rifle", "club2");
        [UnityTest, Timeout(HeldMost)] public IEnumerator Held1_8() => HeldRun(8, "rifle", "club2");

        private static string HeldDir { get { var d = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "test-results")); Directory.CreateDirectory(d); return d; } }
        private static string HeldFile(string report) => Path.Combine(HeldDir, report + ".hld.gz");
        private static void HeldBegin(string report, IEnumerable<GameObject> people) => HeldDump.Begin(HeldFile(report), people);
        private static void HeldEnd() => HeldDump.End();
        private static void HeldNow(string state, bool kept) { if (HeldDump.On) HeldDump.State(state, kept); }

        private IEnumerator HeldRun(int chunk, params string[] arms)
        {
            LogAssert.ignoreFailingMessages = true;   // (an error line is counted by the reader, never the end of the run)
            var cat = AssetDatabase.LoadAssetAtPath<RocketboxCatalog>("Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset");
            var all = cat.People.Where(e => e != null && e.Prefab != null).Select(e => e.Id).OrderBy(s => s).ToArray();   // (EveryPerson's order)
            var ids = all.Skip((chunk - 1) * 10).Take(10).ToArray(); var name = $"motion_gate_held1_{chunk}";
            HeldArms = arms; UnityEngine.Random.InitState(20261222);
            Debug.Log($"TEMP held: group {chunk} of {all.Length} people begins at frame {Time.frameCount}: {string.Join(", ", ids)}");
            var inner = Fixed(Gate(ids, name, captures: false, assert: false));
            try { while (inner.MoveNext()) yield return inner.Current; }
            finally { HeldDump.End(); HeldArms = null; }
            foreach (var f in new[] { name + ".json", name + "_c1v.json", name + "_trace.csv", name + "_m_trace.csv" })
            {
                var from = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results", f)); if (!File.Exists(from)) continue;
                using var i = File.OpenRead(from); using var o = File.Create(Path.Combine(HeldDir, f + ".gz")); using var z = new GZipStream(o, CompressionMode.Compress); i.CopyTo(z);
            }
            File.WriteAllText(Path.Combine(HeldDir, name + "_said.json"), JsonConvert.SerializeObject(new { chunk, cast = all.Length, people = ids.Select(i => new { id = i, female = Female(i) }), arms, said = HeldDump.Said }, Formatting.Indented));
            var bin = new FileInfo(HeldFile(name)); Debug.Log($"TEMP held: group {chunk} done at frame {Time.frameCount}; the record {(bin.Exists ? bin.Length : 0)} bytes");
            Assert.That(bin.Exists && bin.Length > 1000000 && HeldDump.Said.Count == 0, "TEMP held: the record is whole: " + string.Join("; ", HeldDump.Said.Keys.Take(6)));
        }
    }
}
#endif
