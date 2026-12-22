using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace SecondFace.EditorTools
{
    /// <summary>
    /// What each Rocketbox body's built bytes were made from: &lt;id&gt;_layers.bytes and &lt;id&gt;_skin.bytes (RocketboxLayers) and
    /// &lt;id&gt;_soles.bytes (RocketboxSoles), recorded by RocketboxPeopleBuild as it builds them (BuildSkins, Build) in
    /// <see cref="ManifestPath"/>, one entry a body: the content hash of the body's mesh as imported (<see cref="Content"/>: its
    /// vertices, weights and bind poses, the flank correctives and slimming in),
    /// the hashes of its source files (the FBX and its .meta, the flank and slim bytes, the dye masks), the hash of the code that
    /// makes the bytes (<see cref="BuilderFiles"/>) and the three files' own hashes. <see cref="Stale"/> lists every body whose
    /// bytes are not what its current import, sources and code make: DerivedAssetTests fails on any, and
    /// tools/qa/derived_guard.mjs repeats every check but the import's content hash in `npm run check`, where no editor runs.
    /// The same class of defect as a controller left behind its sidecars: bodies re-rigged after their soles were built were
    /// measured on soles of their old mesh. The record sits beside the bytes, so their format and their readers stay as they are,
    /// and it reads nothing inside them (the soles' own header may change without touching the check).
    /// Hashes: SHA-256, the first 16 hex digits; a text file (.cs, .meta, .txt, .json) without its carriage returns, so a
    /// checkout's line ends do not count.
    /// </summary>
    public static class SkinStamps
    {
        public const string ManifestPath = RocketboxImportPostprocessor.People + "SkinStamps.json";
        public const int Version = 1;
        /// <summary>The built files, each &lt;id&gt; + suffix in the body's folder.</summary>
        public static readonly string[] Products = { "_layers.bytes", "_skin.bytes", "_soles.bytes" };
        /// <summary>The code that makes the three files (the builders, the import that makes the mesh they read, and the game's
        /// constants they use): a change to any means building them again (the bytes may come out the same; the record then
        /// only moves on). The Unity version is in it because the import is.</summary>
        public static readonly string[] BuilderFiles =
        {
            "Assets/SecondFace/Editor/Build/RocketboxLayers.cs",
            "Assets/SecondFace/Editor/Build/RocketboxSoles.cs",
            "Assets/SecondFace/Editor/Build/RocketboxPeopleBuild.cs",
            "Assets/SecondFace/Editor/Build/RocketboxImportPostprocessor.cs",
            "Assets/SecondFace/Editor/Build/BodyCorrectives.cs",
            "Assets/SecondFace/Editor/Build/BodySlim.cs",
            "Assets/SecondFace/Game/People/BodySkin.cs",
            "Assets/SecondFace/Game/People/RbLayerSet.cs",
            "Assets/SecondFace/Game/People/SoleSkin.cs",
            "Assets/SecondFace/Game/People/ArmClearance.cs",
            "ProjectSettings/ProjectVersion.txt",
        };

        public sealed class Entry
        {
            public string Builder, Content;
            public SortedDictionary<string, string> Sources = new(System.StringComparer.Ordinal), Products = new(System.StringComparer.Ordinal);
        }

        private static SortedDictionary<string, Entry> _pending;

        // ------------------------------------------------------------------------------------------- hashes

        private static readonly string[] TextExt = { ".cs", ".meta", ".txt", ".json" };

        /// <summary>A file's hash ("missing" when there is none).</summary>
        public static string Hash(string file)
        {
            if (!File.Exists(file)) return "missing";
            var b = File.ReadAllBytes(file);
            if (TextExt.Contains(Path.GetExtension(file).ToLowerInvariant())) b = b.Where(x => x != (byte)'\r').ToArray();
            return Hex(b);
        }

        private static string Hex(byte[] b)
        {
            using var sha = SHA256.Create();
            return System.BitConverter.ToString(sha.ComputeHash(b)).Replace("-", "").Substring(0, 16).ToLowerInvariant();
        }

        /// <summary>The code's hash: each of <see cref="BuilderFiles"/> in order, "path:hash;", hashed.</summary>
        public static string Builder(string root = "") =>
            Hex(Encoding.UTF8.GetBytes(string.Concat(BuilderFiles.Select(f => $"{f}:{Hash(root + f)};"))));

        /// <summary>A body's source files in its folder <paramref name="dir"/> (an asset path), by name: its FBX and .meta, its
        /// flank and slim bytes where it has them, every dye mask.</summary>
        public static SortedDictionary<string, string> Sources(string dir, string id, string root = "")
        {
            var d = new SortedDictionary<string, string>(System.StringComparer.Ordinal);
            foreach (var n in new[] { $"{id}.fbx", $"{id}.fbx.meta" }) d[n] = Hash($"{root}{dir}/{n}");
            foreach (var n in new[] { $"{id}_flank.bytes", $"{id}_slim.bytes" }) if (File.Exists($"{root}{dir}/{n}")) d[n] = Hash($"{root}{dir}/{n}");
            if (Directory.Exists(root + dir))
                foreach (var f in Directory.GetFiles(root + dir, "*_dye.png")) d[Path.GetFileName(f)] = Hash(f);
            return d;
        }

        public static SortedDictionary<string, string> ProductsOf(string dir, string id, string root = "")
        {
            var d = new SortedDictionary<string, string>(System.StringComparer.Ordinal);
            foreach (var s in Products) d[id + s] = Hash($"{root}{dir}/{id}{s}");
            return d;
        }

        /// <summary>The body's mesh as the builders read it (the largest skinned mesh not a worn layer's): its vertices, bone
        /// weights and bind poses as imported, hashed (null when there is none). The editor only: the import made it, and
        /// npm run check has no import.</summary>
        public static string Content(GameObject go)
        {
            var smr = go == null ? null : go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh != null && !r.name.StartsWith("layer_"))
                .OrderByDescending(r => r.sharedMesh.vertexCount).FirstOrDefault();
            if (smr == null) return null;
            var m = smr.sharedMesh;
            using var ms = new MemoryStream();
            using (var wr = new BinaryWriter(ms))
            {
                foreach (var p in m.vertices) { wr.Write(p.x); wr.Write(p.y); wr.Write(p.z); }
                foreach (var w in m.boneWeights)
                {
                    wr.Write(w.boneIndex0); wr.Write(w.weight0); wr.Write(w.boneIndex1); wr.Write(w.weight1);
                    wr.Write(w.boneIndex2); wr.Write(w.weight2); wr.Write(w.boneIndex3); wr.Write(w.weight3);
                }
                foreach (var b in m.bindposes) for (var i = 0; i < 16; i++) wr.Write(b[i]);
            }
            return Hex(ms.ToArray());
        }

        // ------------------------------------------------------------------------------------------- the record

        private static SortedDictionary<string, Entry> Pending() => _pending ??= Read(ManifestPath) ?? new SortedDictionary<string, Entry>(System.StringComparer.Ordinal);

        /// <summary>A body's three files just built from its FBX as imported (&lt;dir&gt;/&lt;id&gt;.fbx, the mesh read from the model
        /// asset, as <see cref="Stale"/> reads it): recorded (written by <see cref="Save"/>).</summary>
        public static void Record(string dir, string id) =>
            Pending()[id] = new Entry { Builder = Builder(), Content = Content(AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/{id}.fbx")), Sources = Sources(dir, id), Products = ProductsOf(dir, id) };

        /// <summary>A body whose build failed: its record dropped, so it reads stale until it is built.</summary>
        public static void Forget(string id) => Pending().Remove(id);

        /// <summary>The record written (sorted, LF, the same entries give the same bytes) and imported.</summary>
        public static void Save()
        {
            if (_pending == null) return;
            var sb = new StringBuilder();
            void Line(string s) => sb.Append(s).Append('\n');
            string Q(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
            void Map(string key, SortedDictionary<string, string> d, bool comma)
            {
                Line($"      {Q(key)}: {{");
                var i = 0;
                foreach (var kv in d) Line($"        {Q(kv.Key)}: {Q(kv.Value)}{(++i < d.Count ? "," : "")}");
                Line("      }" + (comma ? "," : ""));
            }
            Line("{");
            Line($"  \"version\": {Version},");
            Line("  \"builderFiles\": [");
            for (var i = 0; i < BuilderFiles.Length; i++) Line($"    {Q(BuilderFiles[i])}{(i + 1 < BuilderFiles.Length ? "," : "")}");
            Line("  ],");
            Line("  \"people\": {");
            var n = 0;
            foreach (var kv in _pending)
            {
                var e = kv.Value;
                Line($"    {Q(kv.Key)}: {{");
                Line($"      \"builder\": {Q(e.Builder ?? "")},");
                Line($"      \"content\": {Q(e.Content ?? "")},");
                Map("sources", e.Sources, true);
                Map("products", e.Products, false);
                Line("    }" + (++n < _pending.Count ? "," : ""));
            }
            Line("  }");
            Line("}");
            var bytes = new UTF8Encoding(false).GetBytes(sb.ToString());
            if (!File.Exists(ManifestPath) || !File.ReadAllBytes(ManifestPath).SequenceEqual(bytes))
            {
                File.WriteAllBytes(ManifestPath, bytes);
                AssetDatabase.ImportAsset(ManifestPath);
            }
            Debug.Log($"SkinStamps: {_pending.Count} bodies recorded in {ManifestPath}");
            _pending = null;
        }

        /// <summary>The record as written (null: none).</summary>
        public static SortedDictionary<string, Entry> Read(string path)
        {
            if (!File.Exists(path)) return null;
            var j = JObject.Parse(File.ReadAllText(path));
            if ((int?)j["version"] != Version) return null;
            var d = new SortedDictionary<string, Entry>(System.StringComparer.Ordinal);
            if (j["people"] is JObject people)
                foreach (var p in people.Properties())
                {
                    var e = new Entry { Builder = (string)p.Value["builder"], Content = (string)p.Value["content"] };
                    if (p.Value["sources"] is JObject s) foreach (var x in s.Properties()) e.Sources[x.Name] = (string)x.Value;
                    if (p.Value["products"] is JObject o) foreach (var x in o.Properties()) e.Products[x.Name] = (string)x.Value;
                    d[p.Name] = e;
                }
            return d;
        }

        // ------------------------------------------------------------------------------------------- the check

        /// <summary>The bodies (folders of <see cref="RocketboxImportPostprocessor.People"/> holding &lt;id&gt;/&lt;id&gt;.fbx), by id.</summary>
        public static List<string> Bodies(string root = "")
        {
            var people = root + RocketboxImportPostprocessor.People.TrimEnd('/');
            if (!Directory.Exists(people)) return new List<string>();
            return Directory.GetDirectories(people).Select(Path.GetFileName).Where(id => File.Exists($"{people}/{id}/{id}.fbx"))
                .OrderBy(x => x, System.StringComparer.Ordinal).ToList();
        }

        /// <summary>Every body whose built bytes are not what its sources and the code make now, one line each with what differs
        /// (empty: all current). <paramref name="root"/> reads a copy of the project's files instead ("" the project);
        /// <paramref name="import"/> also compares each body's mesh as imported now (the project only); <paramref name="only"/>
        /// limits it to those bodies.</summary>
        public static List<string> Stale(string root = "", bool import = true, ICollection<string> only = null)
        {
            const string Fix = "build them again: tools/unity/editor.sh run SecondFace.EditorTools.DerivedAssets.BuildSkins";
            var wrong = new List<string>();
            var rec = Read(root + ManifestPath);
            if (rec == null) { wrong.Add($"{ManifestPath}: no record of version {Version} ({Fix})"); return wrong; }
            var builder = Builder(root);
            var bodies = Bodies(root).Where(id => only == null || only.Contains(id)).ToList();
            foreach (var id in bodies)
            {
                var dir = RocketboxImportPostprocessor.People + id;
                if (!rec.TryGetValue(id, out var e)) { wrong.Add($"{id}: not recorded ({Fix})"); continue; }
                var why = new List<string>();
                if (e.Builder != builder) why.Add($"built by other code ({e.Builder}, now {builder}: {string.Join(", ", BuilderFiles)})");
                var src = Sources(dir, id, root);
                foreach (var k in src.Keys.Union(e.Sources.Keys).OrderBy(x => x, System.StringComparer.Ordinal))
                    if (!src.TryGetValue(k, out var now) || !e.Sources.TryGetValue(k, out var was) || now != was)
                        why.Add($"{k} {(e.Sources.TryGetValue(k, out var w) ? w : "unrecorded")} -> {(src.TryGetValue(k, out var cur) ? cur : "gone")}");
                var prod = ProductsOf(dir, id, root);
                foreach (var k in prod.Keys)
                    if (!e.Products.TryGetValue(k, out var was) || prod[k] != was) why.Add($"{k} is not the file built ({(e.Products.TryGetValue(k, out var w) ? w : "unrecorded")}, on disk {prod[k]})");
                if (import && string.IsNullOrEmpty(root))
                {
                    var now = Content(AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/{id}.fbx"));
                    if (now != e.Content) why.Add($"its mesh as imported is not the one built from (content {e.Content}, now {now ?? "no body"})");
                }
                if (why.Count > 0) wrong.Add($"{id}: {string.Join("; ", why)} ({Fix})");
            }
            if (only == null)
                foreach (var id in rec.Keys.Except(bodies)) wrong.Add($"{id}: recorded, but no such body in {RocketboxImportPostprocessor.People}");
            return wrong;
        }
    }
}
