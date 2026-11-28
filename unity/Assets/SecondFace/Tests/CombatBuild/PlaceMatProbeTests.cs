using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SecondFace.Game.World;
using UnityEditor;
using UnityEngine;

namespace SecondFace.Tests
{
    /// <summary>TEMP (relaunch 18, never committed; approved 2026-11-28 ~19:35Z): Shale's building shells' material slots as committed,
    /// then straight out of the same prebuild PlacePlayTests runs ("Build terrain layers", sky, scatter, detail meshes, "Build places"):
    /// every slot that comes out null, with the material path it had in the committed prefab; and what the builder had to make it with
    /// (the local External library, the Weathered shader, MaterialLibrary's answer for the key). The chain restores the assets after.</summary>
    public class PlaceMatProbeTests
    {
        private const string Shale = "Assets/SecondFace/Prefabs/places/shale.prefab";

        private static List<(string Building, int Slot, string Path)> Slots()
        {
            var root = PrefabUtility.LoadPrefabContents(Shale);
            try
            {
                var list = new List<(string, int, string)>();
                var buildings = root.transform.Find("buildings");
                if (buildings == null) return list;
                foreach (Transform b in buildings)
                {
                    var mr = b.Find("shell")?.GetComponent<MeshRenderer>();
                    if (mr == null) { list.Add((b.name, -1, "no shell")); continue; }
                    var mats = mr.sharedMaterials;
                    for (var i = 0; i < mats.Length; i++) list.Add((b.name, i, mats[i] != null ? AssetDatabase.GetAssetPath(mats[i]) : null));
                }
                return list;
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        [Test]
        public void ShalesShellMaterialsOutOfThePrebuild()
        {
            var lines = new List<string>();
            var before = Slots();
            lines.Add($"committed: {before.Count} shell slots, {before.Count(s => s.Path == null)} null");
            var lib = TextureLibrary.Load();
            lines.Add($"the local External library: {(Directory.Exists(TextureLibrary.Root) ? "present" : "ABSENT")} ({TextureLibrary.Root}), library.json entries {lib.Count}; the Weathered shader {(Shader.Find("SecondFace/Weathered") != null ? "found" : "missing")}");
            foreach (var item in new[] { "Second Face/Build terrain layers", "Second Face/Build sky assets", "Second Face/Build scatter catalog", "Second Face/Build detail meshes", "Second Face/Build places" })
                lines.Add($"{item}: {(EditorApplication.ExecuteMenuItem(item) ? "ran" : "NOT FOUND")}");
            AssetDatabase.SaveAssets();
            var after = Slots();
            var nulls = after.Where(s => s.Path == null).ToList();
            lines.Add($"after the prebuild: {after.Count} shell slots, {nulls.Count} null");
            var keys = new SortedSet<string>();
            foreach (var s in nulls)
            {
                var was = before.FirstOrDefault(x => x.Building == s.Building && x.Slot == s.Slot).Path ?? "(no such slot committed)";
                lines.Add($"  null: {s.Building} slot {s.Slot}; committed {was}");
                if (was.EndsWith(".mat")) keys.Add(Path.GetFileNameWithoutExtension(was));
            }
            foreach (var k in keys)
                lines.Add($"  key {k}: in the library {(lib.ContainsKey(k) ? "yes" : "no")}; its base map {(File.Exists(TextureLibrary.MapPath(k, "d")) ? "present" : "absent")} ({TextureLibrary.MapPath(k, "d")}); the committed library material {(File.Exists($"Assets/SecondFace/Materials/Library/{k}.mat") ? "present" : "absent")}");
            var changed = after.Where(s => s.Path != null && before.FirstOrDefault(x => x.Building == s.Building && x.Slot == s.Slot).Path != s.Path).Take(10).ToList();
            lines.Add($"slots bound to another material than committed: {after.Count(s => s.Path != null && before.FirstOrDefault(x => x.Building == s.Building && x.Slot == s.Slot).Path != s.Path)}" +
                      (changed.Count > 0 ? " (" + string.Join("; ", changed.Select(s => $"{s.Building} {s.Slot} {s.Path}")) + ")" : ""));
            var outDir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "test-results");
            Directory.CreateDirectory(outDir);
            File.WriteAllText(Path.Combine(outDir, "place_mat_probe.txt"), string.Join("\n", lines) + "\n");
            Debug.Log("PlaceMatProbeTests:\n" + string.Join("\n", lines));
        }
    }
}
