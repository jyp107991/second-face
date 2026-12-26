using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

namespace SecondFace.EditorTools
{
    /// <summary>
    /// What more than one bundle uses is a bundle of its own. A bundle carries a copy of everything its entries use that is
    /// not an entry itself: with a place a bundle and the same wall, floor and barrel in every one, each carried its own copy
    /// of their textures and meshes (about 18 MB of textures a place), on disk and in memory. Here every texture and model
    /// that two or more bundles of the world's content use is made an entry: a surface's maps together (group
    /// shared-textures, a label a surface), a model by itself (shared-models). The addresses are never asked for by name.
    /// Every shader they use is an entry too, all together (shared-shaders): the pipeline's lie in its package, and with each
    /// library surface a bundle of its own there was a lit shader in every one, each made ready for the screen again as it was
    /// first drawn (620 shaders and 723 MB of them on a phone in the first region, 2026-12-22). A bundle's shader keeps the
    /// variants that what uses it asks for, whichever bundle that lies in.
    /// </summary>
    public static class SharedContent
    {
        public const string Textures = "shared-textures", Models = "shared-models", Shaders = "shared-shaders";

        /// <summary>The groups whose entries are looked through.</summary>
        private static bool World(string group) => group.StartsWith("places-", StringComparison.Ordinal) || group.StartsWith("kits-", StringComparison.Ordinal)
            || group is "nature" or "details" or AddressablesBuild.MaterialsGroup;

        [MenuItem("Second Face/Share what the places share")]
        public static void Build() => Build(AddressableAssetSettingsDefaultObject.GetSettings(true));

        public static void Build(AddressableAssetSettings settings)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var shared = Used(settings, out var own).Where(kv => kv.Value.Count > 1 || Shader(kv.Key)).Select(kv => kv.Key).OrderBy(p => p, StringComparer.Ordinal).ToList();
            var textures = Group(settings, Textures, BundledAssetGroupSchema.BundlePackingMode.PackTogetherByLabel);
            var models = Group(settings, Models, BundledAssetGroupSchema.BundlePackingMode.PackSeparately);
            var shaders = Group(settings, Shaders, BundledAssetGroupSchema.BundlePackingMode.PackTogether);
            var wanted = new HashSet<string>();
            foreach (var path in shared)
            {
                var guid = AssetDatabase.AssetPathToGUID(path);
                if (string.IsNullOrEmpty(guid)) continue;
                var texture = Texture(path);
                var entry = settings.CreateOrMoveEntry(guid, texture ? textures : Shader(path) ? shaders : models, false, false);
                if (entry == null) { Debug.LogError($"SharedContent: {path} cannot be an entry"); continue; }
                entry.address = $"shared/{(path.StartsWith("Assets/", StringComparison.Ordinal) ? path.Substring("Assets/".Length) : path)}";
                if (texture)
                {
                    // a library surface's maps lie in one folder of its name; another texture goes by itself
                    var folder = Path.GetFileName(Path.GetDirectoryName(path));
                    var label = "tex-" + (path.StartsWith("Assets/External/Textures/", StringComparison.Ordinal) ? folder : Path.GetFileNameWithoutExtension(path));
                    settings.AddLabel(label, false);
                    foreach (var old in entry.labels.Where(l => l != label).ToList()) entry.SetLabel(old, false, false, false);
                    entry.SetLabel(label, true, true, false);
                }
                wanted.Add(guid);
            }
            foreach (var group in new[] { textures, models, shaders })
            {
                foreach (var stale in group.entries.Where(e => !wanted.Contains(e.guid)).ToList()) group.RemoveAssetEntry(stale, false);
                EditorUtility.SetDirty(group);
            }
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log($"SharedContent: {textures.entries.Count} textures and {models.entries.Count} models and {shaders.entries.Count} shaders shared between {own} bundles, {clock.Elapsed.TotalSeconds:0.0} s");
        }

        /// <summary>The textures, models and shaders two or more bundles would each carry.</summary>
        public static List<string> Twice(AddressableAssetSettings settings)
        {
            var used = Used(settings, out _);
            return used.Where(kv => kv.Value.Count > 1 && settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(kv.Key)) == null).Select(kv => kv.Key).OrderBy(p => p, StringComparer.Ordinal).ToList();
        }

        /// <summary>Each texture, model and shader the world's entries use → the bundles they are in. What an entry uses through another
        /// entry is that entry's.</summary>
        private static Dictionary<string, HashSet<string>> Used(AddressableAssetSettings settings, out int bundles)
        {
            var all = new HashSet<string>();
            var by = new Dictionary<string, HashSet<string>>();
            var entries = settings.groups.Where(g => g != null && World(g.Name)).SelectMany(g => g.entries.Select(e => (Group: g, Entry: e))).ToList();
            var paths = new HashSet<string>(entries.Select(e => e.Entry.AssetPath));
            foreach (var (group, entry) in entries)
            {
                var together = group.GetSchema<BundledAssetGroupSchema>()?.BundleMode == BundledAssetGroupSchema.BundlePackingMode.PackTogether;
                var bundle = together ? group.Name : entry.AssetPath;
                all.Add(bundle);
                // down through what it uses, stopping at what is an entry itself (a prefab in it is taken apart into its parts:
                // its meshes and materials are looked at from here too)
                var seen = new HashSet<string>(); var open = new Stack<string>();
                open.Push(entry.AssetPath);
                while (open.Count > 0)
                    foreach (var d in AssetDatabase.GetDependencies(open.Pop(), false))
                    {
                        var shader = Shader(d);
                        if (!d.StartsWith("Assets/", StringComparison.Ordinal) && !shader || !seen.Add(d)) continue;
                        if (Texture(d) || Model(d) || shader)
                        {
                            if (!by.TryGetValue(d, out var into)) by[d] = into = new HashSet<string>();
                            into.Add(bundle);
                            if (shader) open.Push(d);   // (what it falls back on, and a terrain's further passes)
                            continue;
                        }
                        if (paths.Contains(d) && !d.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)) continue;
                        open.Push(d);
                    }
            }
            bundles = all.Count;
            return by;
        }

        private static bool Texture(string path) => Path.GetExtension(path).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg" or ".tga" or ".exr" or ".tif" or ".tiff" or ".psd";
        private static bool Shader(string path) => Path.GetExtension(path).ToLowerInvariant() is ".shader" or ".shadergraph";
        private static bool Model(string path) => Path.GetExtension(path).ToLowerInvariant() == ".fbx";

        private static AddressableAssetGroup Group(AddressableAssetSettings settings, string name, BundledAssetGroupSchema.BundlePackingMode mode)
        {
            var group = settings.FindGroup(name) ?? settings.CreateGroup(name, false, false, false, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
            var bundled = group.GetSchema<BundledAssetGroupSchema>();
            bundled.BundleMode = mode;
            bundled.Compression = BundledAssetGroupSchema.BundleCompressionMode.LZ4;
            bundled.BuildPath.SetVariableByName(settings, AddressableAssetSettings.kLocalBuildPath);
            bundled.LoadPath.SetVariableByName(settings, AddressableAssetSettings.kLocalLoadPath);
            return group;
        }
    }
}
