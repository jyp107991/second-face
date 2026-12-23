using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SecondFace.Core.Dialogue;
using SecondFace.Core.Inventory;
using SecondFace.Core.Npc;
using SecondFace.Core.Quest;
using SecondFace.Core.Stats;
using SecondFace.Core.Scene;
using SecondFace.Core.World;

namespace SecondFace.Core.Content
{
    /// <summary>
    /// The typed registries the rules look things up in (the web game's registerRules/registerChrome/registerItems…).
    /// Filled from a ContentDb; tests and tools may also set them directly. Static because there is one game.
    /// </summary>
    public static class Registry
    {
        public static Dictionary<string, TraitDef> Traits = new();
        public static Dictionary<string, PerkDef> Perks = new();
        public static Dictionary<string, ChromeDef> Chrome = new();
        public static Dictionary<string, OriginDef> Origins = new();
        public static Dictionary<string, ItemDef> Items = new();
        public static Dictionary<string, FactionDef> Factions = new();
        public static Dictionary<string, SettlementDef> Settlements = new();
        public static Dictionary<string, LeadDef> Leads = new();
        public static Dictionary<string, ConclusionDef> Conclusions = new();
        public static Dictionary<string, WorldEventDef> WorldEvents = new();
        public static Dictionary<string, LetterDef> Letters = new();
        /// <summary>The conversations: each is read when it is first asked for.</summary>
        public static Conversations Dialogues = new();
        public static Dictionary<string, QuestDef> Quests = new();
        public static WorldMap WorldMap = new();
        public static Dictionary<string, RegionDef> Regions = new();
        public static Dictionary<string, RoadEncounterDef> RoadEncounters = new();
        public static Dictionary<string, MapDef> Maps = new();
        public static Dictionary<string, NpcDef> Npcs = new();
        public static Dictionary<string, GarmentDef> Garments = new();
        /// <summary>Garment ids in catalogue order (the outfit generator's draw order).</summary>
        public static List<string> GarmentIds = new();
        public static Dictionary<string, RoleDef> OutfitRoles = new();
        public static Sound.SoundsDef Sounds = new();
        public static Dictionary<string, FactionLook> FactionLooks = new();
        public static JobsDef Jobs = new();
        public static RuinsDef Ruins = new();

        public static readonly JsonSerializer Strict = new() { MissingMemberHandling = MissingMemberHandling.Error };
        public static readonly JsonSerializer Lenient = new();

        /// <summary>A registry as a dictionary by id: exported either as an object keyed by id or as a list of entries with ids.</summary>
        public static Dictionary<string, T> Table<T>(ContentDb db, string name, bool strict = false)
        {
            var ser = strict ? Strict : Lenient;
            var tok = Tree(db, name);
            if (tok is not JArray arr) return tok.ToObject<Dictionary<string, T>>(ser);
            var d = new Dictionary<string, T>();
            foreach (var e in arr) d[(string)e["id"]] = e.ToObject<T>(ser);
            return d;
        }

        /// <summary>A registry's tree, for as long as it takes to type it (kept, the trees of the content were some 200 MB of a phone's
        /// memory); what looks like a date stays the text it is.</summary>
        private static JToken Tree(ContentDb db, string name)
        {
            using var r = new JsonTextReader(db.Open(name)) { DateParseHandling = DateParseHandling.None };
            return JToken.Load(r);
        }

        /// <summary>Install every registry the rules need from the loaded content. None of them asks another while it is read, so they are
        /// read side by side, the longest first (one after another they were five seconds of an emulated phone's start).</summary>
        public static void Load(ContentDb db)
        {
            Task.WaitAll(
                Task.Run(() => Maps = Table<MapDef>(db, "maps")),
                Task.Run(() => Npcs = Table<NpcDef>(db, "npcs")),
                Task.Run(() => Quests = Table<QuestDef>(db, "quests")),
                Task.Run(() => Dialogues = new Conversations(db.File("dialogues"))),
                Task.Run(() => Ruins = Tree(db, "ruins").ToObject<RuinsDef>(Strict)),
                Task.Run(() => Jobs = Tree(db, "jobs").ToObject<JobsDef>(Strict)),
                Task.Run(() => Rest(db)));
            foreach (var m in Ruins.Maps) Maps[m.Key] = m.Value;   // (a ruin is a place like any other)
        }

        /// <summary>The small ones, one after another.</summary>
        private static void Rest(ContentDb db)
        {
            Traits = Table<TraitDef>(db, "traits");
            Perks = Table<PerkDef>(db, "perks");
            Chrome = Table<ChromeDef>(db, "chrome");
            Origins = Table<OriginDef>(db, "origins");
            Items = Table<ItemDef>(db, "items");
            Factions = Table<FactionDef>(db, "factions");
            Settlements = Table<SettlementDef>(db, "settlements");
            Leads = Table<LeadDef>(db, "leads");
            Conclusions = Table<ConclusionDef>(db, "conclusions");
            WorldEvents = Table<WorldEventDef>(db, "world_events");
            Letters = Table<LetterDef>(db, "letters");
            WorldMap = Tree(db, "world_map").ToObject<WorldMap>(Lenient);
            Regions = Table<RegionDef>(db, "regions");
            RoadEncounters = Table<RoadEncounterDef>(db, "road_encounters");
            Garments = Table<GarmentDef>(db, "garments");
            GarmentIds = new List<string>(Garments.Keys);   // (as they were read: the file's order)
            var outfits = Tree(db, "outfits");
            OutfitRoles = outfits["roles"].ToObject<Dictionary<string, RoleDef>>(Lenient);
            FactionLooks = outfits["factions"].ToObject<Dictionary<string, FactionLook>>(Lenient);
            Sounds = Tree(db, "sounds").ToObject<Sound.SoundsDef>(Strict);
        }
    }
}
