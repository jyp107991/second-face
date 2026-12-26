using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SecondFace.Core.Sound
{
    /// <summary>The beds, passing sounds and music of one place at one time of day (content/world/sound.ts).</summary>
    public class SceneDef
    {
        /// <summary>[clip, gain 0..1]</summary>
        [JsonProperty("beds")] public List<JArray> Beds = new();
        /// <summary>[clip, times a minute on average]</summary>
        [JsonProperty("spots")] public List<JArray> Spots = new();
        [JsonProperty("music")] public List<string> Music = new();
    }

    public sealed class RoomDef : SceneDef { [JsonProperty("echo")] public string Echo = "none"; }

    public sealed class DayNightDef
    {
        [JsonProperty("day")] public SceneDef Day;
        [JsonProperty("night")] public SceneDef Night;
    }

    public sealed class MoodDef
    {
        [JsonProperty("music")] public double Music = 1;
        [JsonProperty("ambience")] public double Ambience = 1;
        [JsonProperty("effects")] public double Effects = 1;
        /// <summary>How dull the world gets behind it (Hz; null: open).</summary>
        [JsonProperty("dull")] public double? Dull;
    }

    public sealed class ScoreDef
    {
        [JsonProperty("title")] public string Title;
        [JsonProperty("tense")] public List<string> Tense = new();
        [JsonProperty("fight")] public List<string> Fight = new();
        [JsonProperty("loss")] public string Loss;
        [JsonProperty("dawn")] public string Dawn;
        [JsonProperty("credits")] public string Credits;
        [JsonProperty("won")] public string Won;
        [JsonProperty("lost")] public string Lost;
        [JsonProperty("found")] public string Found;
    }

    public sealed class PropSoundDef
    {
        [JsonProperty("loop")] public string Loop;
        [JsonProperty("gain")] public double Gain;
        /// <summary>How far it carries, m.</summary>
        [JsonProperty("reach")] public double Reach;
        /// <summary>Only after dark (a lamp, a barrel somebody lights).</summary>
        [JsonProperty("night")] public bool Night;
    }

    public sealed class WeaponSoundDef
    {
        [JsonProperty("shot")] public string Shot;
        [JsonProperty("reload")] public string Reload;
        [JsonProperty("blow")] public string Blow;
    }

    /// <summary>The whole table (sounds.json).</summary>
    public sealed class SoundsDef
    {
        [JsonProperty("regions")] public Dictionary<string, DayNightDef> Regions = new();
        [JsonProperty("settlements")] public Dictionary<string, DayNightDef> Settlements = new();
        [JsonProperty("places")] public Dictionary<string, DayNightDef> Places = new();
        [JsonProperty("rooms")] public Dictionary<string, RoomDef> Rooms = new();
        [JsonProperty("indoors")] public Dictionary<string, string> Indoors = new();
        [JsonProperty("weather")] public Dictionary<string, List<JArray>> Weather = new();
        [JsonProperty("moods")] public Dictionary<string, MoodDef> Moods = new();
        [JsonProperty("music")] public ScoreDef Music = new();
        [JsonProperty("props")] public Dictionary<string, PropSoundDef> Props = new();
        [JsonProperty("steps")] public Dictionary<string, string> Steps = new();
        [JsonProperty("weapons")] public Dictionary<string, WeaponSoundDef> Weapons = new();
        [JsonProperty("struck")] public Dictionary<string, string> Struck = new();
        [JsonProperty("moments")] public Dictionary<string, string> Moments = new();

        /// <summary>Every recording the table asks for (a name ending in "_": all its numbered takes).</summary>
        public IEnumerable<string> Names()
        {
            IEnumerable<string> Of(SceneDef s)
            {
                if (s == null) yield break;
                foreach (var b in s.Beds) yield return (string)b[0];
                foreach (var b in s.Spots) yield return (string)b[0];
                foreach (var m in s.Music) yield return m;
            }
            foreach (var set in new[] { Regions, Settlements, Places })
                foreach (var d in set.Values) { foreach (var n in Of(d.Day)) yield return n; foreach (var n in Of(d.Night)) yield return n; }
            foreach (var r in Rooms.Values) foreach (var n in Of(r)) yield return n;
            foreach (var w in Weather.Values) foreach (var b in w) yield return (string)b[0];
            foreach (var n in new[] { Music.Title, Music.Loss, Music.Dawn, Music.Credits, Music.Won, Music.Lost, Music.Found }) yield return n;
            foreach (var n in Music.Tense) yield return n;
            foreach (var n in Music.Fight) yield return n;
            foreach (var p in Props.Values) yield return p.Loop;
            foreach (var n in Steps.Values) yield return n;
            foreach (var w in Weapons.Values) foreach (var n in new[] { w.Shot, w.Reload, w.Blow }) if (n != null) yield return n;
            foreach (var n in Struck.Values) yield return n;
            foreach (var n in Moments.Values) yield return n;
        }
    }
}
