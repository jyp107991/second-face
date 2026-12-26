using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json.Linq;

namespace SecondFace.Core.Content
{
    /// <summary>
    /// The content registries exported from the TypeScript source of truth (tools/port/export.ts) as JSON:
    /// maps, npcs, dialogues, quests, items, perks, traits, origins, chrome, leads, conclusions, settlements,
    /// regions, world_map, world_events, road_encounters, factions, letters, sites, garments, outfits, builds.
    /// Holds each file as it was read (UTF-8). The typed views (<see cref="Registry"/>) read those bytes themselves; a
    /// JSON tree is only made for a table somebody asks for by name (<see cref="Table"/>: tests, tools), as the trees of
    /// all of them take some 200 MB. The game lets the whole of it go once the registry has it.
    /// </summary>
    public sealed class ContentDb
    {
        public static readonly string[] Registries =
        {
            "maps", "npcs", "dialogues", "quests", "items", "perks", "traits", "origins", "chrome", "leads", "conclusions",
            "settlements", "regions", "world_map", "world_events", "road_encounters", "factions", "letters", "sites",
            "garments", "outfits", "builds", "place_levels", "jobs", "ruins", "sounds",
        };

        private readonly Dictionary<string, byte[]> _files = new();
        private readonly Dictionary<string, JToken> _tables = new();

        /// <summary>Install one registry from its JSON text.</summary>
        public void Load(string name, string json) => Load(name, string.IsNullOrEmpty(json) ? null : Encoding.UTF8.GetBytes(json));

        /// <summary>Install one registry from its file as it was read (UTF-8).</summary>
        public void Load(string name, byte[] json)
        {
            if (json == null || json.Length == 0) throw new ArgumentException($"Empty content registry {name}");
            _files[name] = json;
            _tables.Remove(name);
        }

        public bool Has(string name) => _files.ContainsKey(name);

        /// <summary>A registry's file as it was read.</summary>
        public byte[] File(string name) => _files.TryGetValue(name, out var b) ? b : throw new KeyNotFoundException($"Content registry {name} not loaded");

        /// <summary>A reader over a registry's text.</summary>
        public TextReader Open(string name) => new StreamReader(new MemoryStream(File(name), false), Encoding.UTF8);

        /// <summary>A registry as a JSON tree (made the first time it is asked for).</summary>
        public JToken Table(string name)
        {
            if (_tables.TryGetValue(name, out var t)) return t;
            using var r = Open(name);
            return _tables[name] = JToken.Parse(r.ReadToEnd());
        }

        /// <summary>Number of entries in a keyed registry (maps, npcs, …).</summary>
        public int Count(string name) => Table(name) is JObject o ? o.Count : Table(name) is JArray a ? a.Count : 0;

        /// <summary>One entry of a keyed registry, or null.</summary>
        public JObject Entry(string name, string id) => Table(name) is JObject o && o.TryGetValue(id, out var v) ? v as JObject : null;

        public IEnumerable<string> Ids(string name) => Table(name) is JObject o ? Names(o) : Array.Empty<string>();

        private static IEnumerable<string> Names(JObject o) { foreach (var p in o.Properties()) yield return p.Name; }

        /// <summary>True when every registry the game needs is present.</summary>
        public bool Complete
        {
            get { foreach (var r in Registries) if (!_files.ContainsKey(r)) return false; return true; }
        }
    }
}
