using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Dialogue;
using SecondFace.Core.State;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>A page that says it rains is read in the rain (Core <see cref="StoryWeather"/>; docs/qa/v1.md, V186).</summary>
    public class StoryWeatherTests
    {
        [SetUp] public void Load() => ContentFixture.Db();

        /// <summary>Words of the teller that put the reader in rain or snow. What people say in quotes is theirs.</summary>
        private static readonly Regex Falls = new(@"\b(in|out in|into|out of) the (rain|snow)\b|\brain(ing)? (is|has|comes|falls|runs) |\bstarted to (rain|snow)\b|\bkneels in the snow\b", RegexOptions.IgnoreCase);

        /// <summary>Pages that speak of rain or snow somewhere else or some other day, or of what somebody will do.</summary>
        private static readonly Dictionary<string, string> Elsewhere = new()
        {
            ["d_nw_berit"] = "the morning that is told of", ["d_tm_gaspard"] = "a march that is told of", ["d_nw_room"] = "nights to come", ["d_hc_lawal"] = "the pipes of an indoor garden",
        };

        private static IEnumerable<string> Texts(JToken t) => t == null ? Enumerable.Empty<string>() : t.Type == JTokenType.String ? new[] { (string)t } : t.Select(v => (string)v["text"]);

        [Test]
        public void EveryPageThatTellsOfRainOrSnowHasIt()
        {
            var dry = new List<string>();
            var n = 0;
            foreach (var id in Registry.Dialogues.Keys.ToList())
            {
                if (Elsewhere.ContainsKey(id)) continue;
                foreach (var node in Registry.Dialogues[id].Nodes)
                    foreach (var text in Texts(node.Value.Text).Concat(Texts(node.Value.Again)))
                    {
                        var m = Falls.Match(Regex.Replace(text ?? "", "\"[^\"]*\"", "\"\""));
                        if (!m.Success) continue;
                        n++;
                        var told = StoryWeather.Of(id, node.Key, null, null);
                        var snow = m.Value.ToLowerInvariant().Contains("snow");
                        if (told != (snow ? WeatherKind.Snow : WeatherKind.Rain)) dry.Add($"{id}/{node.Key}: {m.Value} ({told?.ToString() ?? "the day's own weather"})");
                    }
            }
            TestContext.WriteLine($"{n} texts tell of rain or snow falling");
            Assert.That(n, Is.GreaterThan(5));
            Assert.That(dry, Is.Empty, string.Join("\n", dry));
        }

        [Test]
        public void ItNamesTalksNodesAndPeopleThatAre()
        {
            foreach (var p in StoryWeather.Pages)
            {
                Assert.That(Registry.Dialogues.ContainsKey(p.Key), Is.True, p.Key);
                foreach (var node in p.Value.Nodes ?? new string[0]) Assert.That(Registry.Dialogues[p.Key].Nodes.ContainsKey(node), Is.True, $"{p.Key}/{node}");
            }
            foreach (var w in StoryWeather.While) Assert.That(Registry.Maps[w.Map].Npcs.Any(x => x.Def == w.Who), Is.True, $"{w.Map}/{w.Who}");
        }

        [Test]
        public void ItComesWithThePageOrWithWhomItIsToldOfAndGoesAgain()
        {
            var g = new GameState();
            Assert.That(StoryWeather.Of("d_nw_inspect", "intro", null, g), Is.EqualTo(WeatherKind.Rain));
            Assert.That(StoryWeather.Of("d_c9_tamsin", "r2", null, g), Is.EqualTo(WeatherKind.Rain));
            Assert.That(StoryWeather.Of("d_c9_tamsin", "camp", null, g), Is.Null, "another node of the same talk");
            Assert.That(StoryWeather.Of(null, null, "nw_dam", g), Is.Null, "nobody has come yet");
            g.Flags["nw_audit"] = true;
            Assert.That(StoryWeather.Of(null, null, "nw_dam", g), Is.EqualTo(WeatherKind.Rain), "while the visitor waits there");
            Assert.That(StoryWeather.Of(null, null, "shale", g), Is.Null, "and nowhere else");
            g.Flags["nw_dam"] = "truth";
            Assert.That(StoryWeather.Of(null, null, "nw_dam", g), Is.Null, "until it is settled");
        }
    }
}
