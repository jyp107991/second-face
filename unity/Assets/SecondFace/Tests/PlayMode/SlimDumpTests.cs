using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>TEMP, a pick only, never to land: every base's meshes in the bind pose as the game imports them, written once by
    /// the editor's own BodySlim.Dump before play mode (unity/test-results/slim/&lt;id&gt;.slimdump, taken up with the run's
    /// results), for the shoes' deltas worked out offline. It reads the project and changes nothing in it; it judges nobody.</summary>
    public sealed class SlimDumpTests
    {
        private static string Folder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "test-results", "slim"));

        /// <summary>The fifteen women's bases that stand in heels: without these the run is of no use.</summary>
        private static readonly string[] Heeled =
        {
            "Business_Female_01", "Business_Female_02", "Business_Female_03", "Business_Female_04", "Female_Adult_02", "Female_Adult_04", "Female_Adult_05", "Female_Adult_07",
            "Female_Adult_08", "Female_Adult_11", "Female_Adult_13", "Female_Adult_15", "Medical_Female_02", "rel_FA06k", "rel_FA10k"
        };

        /// <summary>The editor's part, before play mode: the tests' assembly does not see the editor's, so by name.</summary>
        public sealed class Dump : IPrebuildSetup
        {
            public void Setup()
            {
#if UNITY_EDITOR
                Environment.SetEnvironmentVariable("SLIM_DUMP", null);   // every base
                Environment.SetEnvironmentVariable("SLIM_OUT", Folder);
                var t = Type.GetType("SecondFace.EditorTools.BodySlim, SecondFace.Editor");
                if (t == null) { Debug.LogError("TEMP slim dump: no BodySlim in SecondFace.Editor"); return; }
                t.GetMethod("Dump").Invoke(null, null);
#endif
            }
        }

        [Test, PrebuildSetup(typeof(Dump))]
        public void EveryBaseIsDumped()
        {
            Assert.That(Directory.Exists(Folder), Is.True, "TEMP slim dump: nothing was written");
            var files = Directory.GetFiles(Folder, "*.slimdump").OrderBy(f => f, StringComparer.Ordinal).ToArray();
            Debug.Log($"TEMP slim dump: {files.Length} bases, {files.Sum(f => new FileInfo(f).Length) / 1048576f:0.0} MB");
            foreach (var id in Heeled)
            {
                var f = Path.Combine(Folder, id + ".slimdump");
                Assert.That(File.Exists(f), Is.True, "TEMP slim dump: " + id + " is not there");
                using var r = new BinaryReader(File.OpenRead(f));
                Assert.That(new string(r.ReadChars(4)), Is.EqualTo("RBD1"), id);
                Assert.That(r.BaseStream.Length, Is.GreaterThan(100000L), id + " is cut short");
            }
        }
    }
}
