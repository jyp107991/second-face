using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SecondFace.Core.Dialogue;

namespace SecondFace.Core.Quest
{
    /// <summary>What work pays in a region, and how hard its people hit.</summary>
    public sealed class JobBand
    {
        [JsonProperty("tolls")] public int[] Tolls;
        [JsonProperty("xp")] public int[] Xp;
        /// <summary>Level of the people met on a job here.</summary>
        [JsonProperty("level")] public int Level;
        /// <summary>How much harder its checks are than the content writes them (written for the Sallow).</summary>
        [JsonProperty("dc")] public int Dc;
    }

    /// <summary>A place where papers are pinned.</summary>
    public sealed class JobBoardDef
    {
        /// <summary>The settlement it belongs to.</summary>
        [JsonProperty("settlement")] public string Settlement;
        /// <summary>What the player sees on walking up to it.</summary>
        [JsonProperty("look")] public string Look;
        /// <summary>What it is called in a sentence ("the board by the pump").</summary>
        [JsonProperty("called")] public string Called;
        /// <summary>Whose good opinion the work earns, when the place has a faction behind it.</summary>
        [JsonProperty("faction")] public string Faction;
    }

    /// <summary>Someone a job needs: rolled into a person when the paper goes up.</summary>
    public sealed class JobPersonDef
    {
        [JsonProperty("role")] public string Role;
        /// <summary>"m", "f" or either.</summary>
        [JsonProperty("sex")] public string Sex;
        [JsonProperty("ages")] public int[] Ages;
        /// <summary>Above or below the region's level.</summary>
        [JsonProperty("level")] public int Level;
        [JsonProperty("equip")] public List<string> Equip;
        /// <summary>Pairs of [item id, count].</summary>
        [JsonProperty("inventory")] public List<JArray> Inventory;
        [JsonProperty("courage")] public int? Courage;
        /// <summary>Turns on the player when the scene comes to a fight.</summary>
        [JsonProperty("fights")] public bool? Fights;
        /// <summary>Where they stand on the roadside map; someone who is only spoken of has none.</summary>
        [JsonProperty("spot")] public string Spot;
        [JsonProperty("barks")] public List<string> Barks;
    }

    /// <summary>What the player can say when they come back with it.</summary>
    public sealed class JobTellDef
    {
        [JsonProperty("text")] public string Text;
        [JsonProperty("if")] public JObject If;
        [JsonProperty("check")] public CheckDef Check;
        [JsonProperty("result")] public string Result;
        [JsonProperty("fail")] public string Fail;
    }

    /// <summary>How it went, out there.</summary>
    public sealed class JobOutcomeDef
    {
        [JsonProperty("journal")] public string Journal;
        /// <summary>What the client says when the player walks up.</summary>
        [JsonProperty("asked")] public string Asked;
        [JsonProperty("tells")] public List<JobTellDef> Tells;
        /// <summary>Settled on the spot, with nobody to tell.</summary>
        [JsonProperty("result")] public string Result;
    }

    /// <summary>How it is settled: what is said, what it pays, what people make of it.</summary>
    public sealed class JobResultDef
    {
        [JsonProperty("said")] public string Said;
        [JsonProperty("journal")] public string Journal;
        /// <summary>Share of the lodged pay (always inside the region's band); none when nothing is paid.</summary>
        [JsonProperty("pay")] public double? Pay;
        [JsonProperty("xp")] public double Xp;
        /// <summary>What the place thinks of it: news there, -100..100.</summary>
        [JsonProperty("standing")] public double? Standing;
        [JsonProperty("news")] public string News;
        /// <summary>Respect with the faction behind the board.</summary>
        [JsonProperty("respect")] public double? Respect;
        [JsonProperty("effects")] public JArray Effects;
        /// <summary>"done" or "failed".</summary>
        [JsonProperty("end")] public string End;
    }

    /// <summary>What the paper did not say. A scene on the way, its people, and how it can go.</summary>
    public class JobTwistDef
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("weight")] public double Weight = 1;
        [JsonProperty("regions")] public List<string> Regions;
        [JsonProperty("terrain")] public List<string> Terrain;
        [JsonProperty("people")] public Dictionary<string, JobPersonDef> People = new();
        /// <summary>Words of its own, on top of the template's.</summary>
        [JsonProperty("words")] public Dictionary<string, List<string>> Words;
        [JsonProperty("start")] public List<StartDef> Start = new();
        /// <summary>Dialogue nodes. Besides the usual effects: {outcome: id} and {fight: true}.</summary>
        [JsonProperty("nodes")] public JObject Nodes;
        [JsonProperty("outcomes")] public Dictionary<string, JobOutcomeDef> Outcomes = new();
        [JsonProperty("results")] public Dictionary<string, JobResultDef> Results = new();
        /// <summary>Outcomes when the fight is won, when it is lost, and when someone who was not fighting is killed.</summary>
        [JsonProperty("won")] public string Won;
        [JsonProperty("lost")] public string Lost;
        [JsonProperty("dead")] public string Dead;
    }

    /// <summary>A kind of work, and everything that can be wrong with it.</summary>
    public sealed class JobTemplateDef
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("weight")] public double Weight = 1;
        [JsonProperty("regions")] public List<string> Regions;
        /// <summary>Settled where the work leads (a delivery) rather than back at the board it came from.</summary>
        [JsonProperty("settledThere")] public bool? SettledThere;
        [JsonProperty("titles")] public List<string> Titles;
        /// <summary>What the paper says.</summary>
        [JsonProperty("briefs")] public List<string> Briefs;
        [JsonProperty("goal")] public string Goal;
        [JsonProperty("words")] public Dictionary<string, List<string>> Words = new();
        [JsonProperty("client")] public JobPersonDef Client;
        [JsonProperty("twists")] public List<JobTwistDef> Twists = new();
    }

    public sealed class JobArms
    {
        /// <summary>For people up to this level.</summary>
        [JsonProperty("upTo")] public int UpTo;
        /// <summary>Kits: [weapon, ammo or null, rounds, armour or null].</summary>
        [JsonProperty("kits")] public List<JArray> Kits;
    }

    /// <summary>Paid work for strangers (P12): the boards, what a region pays, the kinds of work.</summary>
    public sealed class JobsDef
    {
        /// <summary>Papers on a board at a time.</summary>
        [JsonProperty("papers")] public int Papers = 3;
        /// <summary>Days before a taken paper's place is filled. A paper nobody takes stays up.</summary>
        [JsonProperty("refillDays")] public int RefillDays = 3;
        /// <summary>How the lodged pay thins with each job done in the region (towards the band's floor).</summary>
        [JsonProperty("thins")] public double Thins = 0.97;
        [JsonProperty("bands")] public Dictionary<string, JobBand> Bands = new();
        [JsonProperty("boards")] public Dictionary<string, JobBoardDef> Boards = new();
        /// <summary>The roadside map a scene plays on, by "region/terrain", else by terrain.</summary>
        [JsonProperty("maps")] public Dictionary<string, string> Maps = new();
        [JsonProperty("arms")] public List<JobArms> Arms = new();
        [JsonProperty("templates")] public List<JobTemplateDef> Templates = new();
    }

    /// <summary>A person rolled for a job (saved, so a content change never swaps them under the player).</summary>
    public sealed class JobPerson
    {
        public string Name;
        public bool Male;
        public int Age;
        public int Seed;
        public int Level;
        public string Role;
        public List<string> Equip;
        public List<JArray> Inventory;
    }

    /// <summary>A job as it was rolled. Everything the game needs is built from it and the content.</summary>
    public sealed class JobPaper
    {
        public string Id;
        public string Template;
        public string Twist;
        /// <summary>The board it was pinned on, and the place its road leads to (world-map locations' settlements).</summary>
        public string Board;
        public string Far;
        /// <summary>The road: world-map locations, and how far along it the scene lies (0 to 1).</summary>
        public string From;
        public string To;
        public double Along;
        public string Region;
        public int Pay;
        /// <summary>What the player got them to pay against what was lodged, when they asked for more as they took it (null: nothing).</summary>
        public double? Raise;
        public int Xp;
        public string Title;
        public string Brief;
        public Dictionary<string, string> Words = new();
        public Dictionary<string, JobPerson> People = new();
    }

    /// <summary>A nail on a board: the paper on it, or the day it was taken down.</summary>
    public sealed class JobNail
    {
        public JobPaper Paper;
        public int? TakenDay;
        /// <summary>How many papers have hung here.</summary>
        public int Count;
    }
}
