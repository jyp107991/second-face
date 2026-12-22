using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SecondFace.Core.Content;
using SecondFace.Core.Scene;
using SecondFace.Core.Dialogue;

namespace SecondFace.Core.Quest
{
    /// <summary>What a region's ruins hold, and how hard they and their people are.</summary>
    public sealed class RuinBand
    {
        [JsonProperty("tier")] public int Tier;
        /// <summary>What everything in one is worth together, tolls.</summary>
        [JsonProperty("worth")] public int[] Worth;
        [JsonProperty("lock")] public int[] Lock;
        [JsonProperty("level")] public int Level;
        [JsonProperty("dc")] public int Dc;
        [JsonProperty("xp")] public int Xp;
    }

    public sealed class RuinSiteDef
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("region")] public string Region;
        [JsonProperty("name")] public string Name;
        [JsonProperty("plan")] public string Plan;
        [JsonProperty("style")] public string Style;
        /// <summary>The road it stands by (two world-map locations, "a-b"), and how far along it.</summary>
        [JsonProperty("road")] public string Road;
        [JsonProperty("along")] public double Along;
    }

    public sealed class RuinHold { [JsonProperty("table")] public string Table; [JsonProperty("locked")] public bool Locked; }

    /// <summary>A ruin's building, put together when the content was exported.</summary>
    public sealed class RuinMapDef : MapDef
    {
        [JsonProperty("plan")] public string Plan;
        /// <summary>Its containers: which salvage table fills each.</summary>
        [JsonProperty("holds")] public Dictionary<string, RuinHold> Holds = new();
        /// <summary>The prop that has something to say.</summary>
        [JsonProperty("sign")] public string Sign;
    }

    /// <summary>How it was left with somebody: a line they still have to say, or they are gone.</summary>
    public sealed class RuinOutcomeDef { [JsonProperty("after")] public string After; [JsonProperty("gone")] public bool? Gone; }

    /// <summary>Somebody who has got there first (DESIGN §2e): the people and talk of a job's scene, with nobody to report to.</summary>
    public sealed class RuinTenantDef : JobTwistDef
    {
        [JsonProperty("plans")] public List<string> Plans;
        /// <summary>The share of the salvage they have had already.</summary>
        [JsonProperty("had")] public double Had;
        [JsonProperty("outcomes")] public new Dictionary<string, RuinOutcomeDef> Outcomes = new();
    }

    /// <summary>The one thing the place itself has to say.</summary>
    public sealed class RuinFindDef
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("plans")] public List<string> Plans;
        [JsonProperty("name")] public string Name;
        [JsonProperty("people")] public Dictionary<string, JobPersonDef> People = new();
        [JsonProperty("words")] public Dictionary<string, List<string>> Words;
        [JsonProperty("start")] public List<StartDef> Start = new();
        [JsonProperty("nodes")] public JObject Nodes;
    }

    public sealed class RuinsDef
    {
        [JsonProperty("bands")] public Dictionary<string, RuinBand> Bands = new();
        /// <summary>Salvage by kind of container: rows of [item, relative chance, least, most, least tier of region].</summary>
        [JsonProperty("tables")] public Dictionary<string, List<JArray>> Tables = new();
        /// <summary>The chance that there is nobody there.</summary>
        [JsonProperty("empty")] public double Empty;
        /// <summary>Days after the player leaves a ruin they have been through before it is worth another look.</summary>
        [JsonProperty("refillDays")] public int RefillDays = 21;
        /// <summary>What there is each time, as a share of the time before.</summary>
        [JsonProperty("thins")] public double Thins = 0.5;
        [JsonProperty("sites")] public List<RuinSiteDef> Sites = new();
        [JsonProperty("maps")] public Dictionary<string, RuinMapDef> Maps = new();
        [JsonProperty("tenants")] public List<RuinTenantDef> Tenants = new();
        [JsonProperty("finds")] public List<RuinFindDef> Finds = new();
    }

    /// <summary>A ruin as this game has it (saved).</summary>
    public sealed class RuinState
    {
        /// <summary>How many times there has been something in it.</summary>
        public int Count;
        /// <summary>Whoever was there the last time (null: nobody), and the thing the place has to say.</summary>
        public JobPaper Paper;
        public JobPaper Find;
        /// <summary>What was put in its containers the last time, tolls' worth.</summary>
        public int Put;
        /// <summary>The day the player last left it.</summary>
        public int? Left;
    }
}
