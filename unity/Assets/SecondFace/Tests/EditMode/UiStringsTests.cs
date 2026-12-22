using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Scene;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>
    /// The interface's words (P5.3b): every key the game's code asks the UI table for (Strings.Get / Strings.Bind with a
    /// literal key) is a line of UI/Strings/ui.tsv, and the source has no duplicate keys or empty texts.
    /// </summary>
    public class UiStringsTests
    {
        /// <summary>The project's Assets/SecondFace, found up from the working directory (Unity runs in unity/, dotnet test
        /// in core/'s output): no UnityEngine, so the Core test build compiles this file too.</summary>
        private static string Root
        {
            get
            {
                for (var d = new DirectoryInfo(Directory.GetCurrentDirectory()); d != null; d = d.Parent)
                    foreach (var c in new[] { Path.Combine(d.FullName, "Assets", "SecondFace"), Path.Combine(d.FullName, "unity", "Assets", "SecondFace") })
                        if (Directory.Exists(Path.Combine(c, "UI", "Strings"))) return c;
                throw new DirectoryNotFoundException("Assets/SecondFace (from " + Directory.GetCurrentDirectory() + ")");
            }
        }

        private static Dictionary<string, string> Source(out List<string> duplicates)
        {
            var rows = new Dictionary<string, string>();
            duplicates = new List<string>();
            foreach (var line in File.ReadAllLines(Path.Combine(Root, "UI/Strings/ui.tsv")))
            {
                if (line.Length == 0 || line.StartsWith("#")) continue;
                var tab = line.IndexOf('\t');
                Assert.That(tab, Is.GreaterThan(0), $"no tab in '{line}'");
                var key = line.Substring(0, tab);
                if (key == "key") continue;
                if (rows.ContainsKey(key)) duplicates.Add(key);
                rows[key] = line.Substring(tab + 1);
            }
            return rows;
        }

        /// <summary>The table the game reads is the source's: every key there, its text the same (223 were not, for a month: their
        /// tips and buttons read "No translation found"). `python3 tools/unity/strings_table.py` writes it; an app build does too.</summary>
        [Test]
        public void TheBuiltTableIsTheSources()
        {
            var rows = Source(out _);
            var dir = Path.Combine(Root, "UI", "Localization", "Tables");
            var ids = Regex.Matches(File.ReadAllText(Path.Combine(dir, "UI Shared Data.asset")), @"- m_Id: (\d+)\r?\n    m_Key: (.+?)\r?\n").Cast<Match>()
                .ToDictionary(m => m.Groups[2].Value, m => m.Groups[1].Value);
            var texts = Regex.Matches(File.ReadAllText(Path.Combine(dir, "UI_en.asset")), @"- m_Id: (\d+)\r?\n    m_Localized: ?((?:.*\r?\n)+?)    m_Metadata:").Cast<Match>()
                .ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
            Assert.That(rows.Keys.Where(k => !ids.ContainsKey(k) || !texts.ContainsKey(ids[k])), Is.Empty, "words the table lacks: python3 tools/unity/strings_table.py");
            Assert.That(ids.Keys.Where(k => !rows.ContainsKey(k)), Is.Empty, "words gone from the source: python3 tools/unity/strings_table.py");
            // (letters and digits alone: how a text is quoted and folded is the asset's own affair)
            static string Bare(string s) => Regex.Replace(Regex.Replace(s, @"\\u[0-9a-fA-F]{4}|\\x[0-9a-fA-F]{2}|\\[nt]", ""), @"[^A-Za-z0-9]", "");
            Assert.That(rows.Where(kv => Bare(kv.Value) != Bare(texts[ids[kv.Key]])).Select(kv => kv.Key), Is.Empty, "words changed since: python3 tools/unity/strings_table.py");
        }

        /// <summary>Every class the screens' code gives an element has a rule in the theme (a merge had left the print's and the closing
        /// pages' out: a photograph then lay over the whole screen). Those named here only mark an element out.</summary>
        [Test]
        public void EveryClassGivenHasItsRule()
        {
            var marks = new HashSet<string>
            {
                "sf-combat", "sf-hud", "sf-layer", "sf-loot", "sf-menu", "sf-screen", "sf-photo", "sf-pack__card", "sf-dialogue__passives",
                "sf-creation__swatch--none", "sf-surgery__fit", "sf-safe--no-left", "sf-safe--no-right",
            };
            var theme = File.ReadAllText(Path.Combine(Root, "UI", "Theme", "Theme.uss"));
            var ruled = new HashSet<string>(Regex.Matches(theme, @"\.(sf-[a-z0-9_-]+)").Cast<Match>().Select(m => m.Groups[1].Value));
            var given = Directory.GetFiles(Path.Combine(Root, "Game"), "*.cs", SearchOption.AllDirectories)
                .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"""(sf-[a-z0-9_-]+)""").Cast<Match>().Select(m => m.Groups[1].Value))
                .Distinct().Where(c => !c.EndsWith("-")).ToList();
            Assert.That(given.Count, Is.GreaterThan(200), "the scan found the classes");
            Assert.That(given.Where(c => !ruled.Contains(c) && !marks.Contains(c)), Is.Empty, "classes with no rule in Theme.uss");
        }

        [Test]
        public void EveryKeyUsedIsInTheTable()
        {
            var rows = Source(out var duplicates);
            Assert.That(duplicates, Is.Empty, "duplicate keys");
            Assert.That(rows.Where(kv => string.IsNullOrWhiteSpace(kv.Value)).Select(kv => kv.Key), Is.Empty, "empty texts");
            // a whole literal key (a prefix built on at run time, "verb." + id, is not a key)
            var used = new Regex(@"Strings\.(?:Get|Bind)\((?:[^""()]*,\s*)?""([a-z0-9_.]*[a-z0-9_])""\s*[,)]");
            var keysField = new Regex(@"""((?:compass|hud|title|common)\.[a-z0-9_]+)""");
            var missing = new List<string>();
            var found = 0;
            foreach (var file in Directory.GetFiles(Path.Combine(Root, "Game"), "*.cs", SearchOption.AllDirectories))
            {
                var text = File.ReadAllText(file);
                foreach (Match m in used.Matches(text).Cast<Match>().Concat(keysField.Matches(text).Cast<Match>()))
                {
                    found++;
                    var key = m.Groups[1].Value;
                    if (key.EndsWith(".")) continue;
                    if (!rows.ContainsKey(key)) missing.Add($"{Path.GetFileName(file)}: {key}");
                }
            }
            Assert.That(found, Is.GreaterThan(5), "the scan found the keys in use");
            Assert.That(missing, Is.Empty, "keys used in code but not in UI/Strings/ui.tsv");
        }

        /// <summary>Every way of every map that can be shut has something to say while it is.</summary>
        [Test]
        public void EveryShutWayHasItsLine()
        {
            ContentFixture.Db();
            var rows = Source(out _);
            var none = (from m in Registry.Maps.Values from e in m.Exits ?? new List<ExitDef>() where e.If != null || e.Kind != null
                let line = PlaceExits.ShutLine(e, k => rows.TryGetValue(k, out var s) ? s : null) where string.IsNullOrWhiteSpace(line) select $"{m.Id}: {e.Label}").ToList();
            Assert.That(none, Is.Empty, "ways with nothing to say while they are shut");
            Assert.That(PlaceExits.ShutLine(new ExitDef { Kind = "hatch", Shut = "Its own." }, k => rows[k]), Is.EqualTo("Its own."), "the place's own line goes first");
            Assert.That(PlaceExits.ShutLine(new ExitDef(), k => k), Is.EqualTo("way.shut.road"), "a way of no kind given is a road");
        }
    }
}
