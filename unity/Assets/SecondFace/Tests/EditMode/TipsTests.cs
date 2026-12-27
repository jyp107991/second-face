using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Inventory;
using SecondFace.Core.Save;
using SecondFace.Core.State;
using SecondFace.Core.Stats;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>The one-time tips (each when its thing can first be done, once, none when the player has shown they know) and the
    /// credits (every author a licence asks to be named is on the page).</summary>
    public class TipsTests
    {
        [SetUp] public void Load() => ContentFixture.Db();

        private static string Root(string rel)
        {
            for (var d = new DirectoryInfo(Directory.GetCurrentDirectory()); d != null; d = d.Parent)
                if (File.Exists(Path.Combine(d.FullName, rel))) return Path.Combine(d.FullName, rel);
            throw new FileNotFoundException(rel);
        }

        private static TipFacts Free(GameState g, double walked = 0) => new() { Game = g, Free = true, Walked = walked };

        [Test]
        public void TheFirstStepsAreTold()
        {
            var g = States.NewGame("shale", 0, 0); g.Pc.Inventory.Items.Clear();
            var told = new HashSet<string>();
            Assert.That(Tips.Next(Free(g), told), Is.EqualTo("walk")); told.Add("walk");
            Assert.That(Tips.Next(Free(g, 2), told), Is.Null, "nothing more until they have walked a little");
            Assert.That(Tips.Next(Free(g, 8), told), Is.EqualTo("turn")); told.Add("turn");
            Assert.That(Tips.Next(Free(g, 20), told), Is.EqualTo("touch")); told.Add("touch");
            Assert.That(Tips.Next(Free(g, 20), told), Is.Null);
            Assert.That(Tips.Next(new TipFacts { Game = g, Walked = 500 }, told), Is.Null, "none over an open page");
        }

        [Test]
        public void WhatThePlayerAlreadyDoesIsNotExplained()
        {
            var g = States.NewGame("shale", 0, 0); g.Pc.Inventory.Items.Clear();
            var told = new List<string>();
            var f = Free(g, 13); f.Turned = 200;
            Assert.That(Tips.Next(f, told), Is.Null);
            Assert.That(told, Is.EquivalentTo(new[] { "walk", "turn" }));
        }

        [Test]
        public void AFightHasItsOwnOneAtATime()
        {
            var g = States.NewGame("shale", 0, 0); var told = new HashSet<string>();
            var seen = new List<string>();
            for (var i = 0; i < 4; i++) { var id = Tips.Next(new TipFacts { Game = g, Turn = true }, told); if (id != null) { seen.Add(id); told.Add(id); } }
            Assert.That(seen, Is.EqualTo(new[] { "fight_points", "fight_target", "fight_cover" }));
        }

        [Test]
        public void TroubleIsExplainedWhenItComes()
        {
            var told = new HashSet<string> { "walk", "turn", "touch", "level" };
            var g = States.NewGame("shale", 0, 0); g.Pc.Inventory.Items.Clear(); g.Pc.Inventory.Equipped?.Clear();
            Assert.That(Tips.Next(Free(g), told), Is.Null);
            g.Pc.Sheet.Hp = 1; Assert.That(Tips.Next(Free(g), told), Is.EqualTo("hurt"));
            g.Pc.Sheet.Hp = Sheet.Derived(g.Pc.Sheet).MaxHp; g.Pc.Sheet.Rads = 120; Assert.That(Tips.Next(Free(g), told), Is.EqualTo("rads"));
            Inv.AddItem(g.Pc.Inventory, Inv.MakeItem("j_scrap", 5000)); Assert.That(Tips.Next(Free(g), told), Is.EqualTo("laden"));
        }

        [Test]
        public void EveryTipHasItsWordsAndTheyFitOnTheCard()
        {
            var rows = File.ReadAllLines(Root("unity/Assets/SecondFace/UI/Strings/ui.tsv")).Where(l => l.StartsWith("tip.")).ToDictionary(l => l.Split('\t')[0], l => l.Split('\t')[1]);
            Assert.That(rows.Keys, Is.EquivalentTo(Tips.All.Select(t => "tip." + t.Id)));
            foreach (var r in rows) Assert.That(r.Value.Length, Is.LessThanOrEqualTo(150), r.Key);
            Assert.That(Tips.All.Select(t => t.Id), Is.Unique);
        }

        [Test]
        public void WhatWasToldIsKeptWithTheSettings()
        {
            var s = new Settings(); s.TipsTold.Add("walk");
            var back = Settings.Parse(s.ToJson());
            Assert.That(back.TipsTold, Is.EqualTo(new[] { "walk" })); Assert.That(back.Clone().TipsTold, Is.EqualTo(new[] { "walk" }));
            Assert.That(Settings.Parse("{\"tipsTold\":null}").TipsTold, Is.Empty); Assert.That(Settings.Parse("{}").TipsTold, Is.Empty);
        }

        [Test]
        public void EveryoneALicenceAsksToBeNamedIsOnThePage()
        {
            var page = string.Join("\n", Credits.All.SelectMany(s => s.Lines).Select(l => $"{l.Who} {l.What} {l.Terms}"));
            var doc = File.ReadAllText(Root("docs/CREDITS.md"));
            // the clothing list's handles, each a bullet "- **name**: `asset`"
            var handles = Regex.Matches(doc, @"^- \*\*([^*]+)\*\*: `", RegexOptions.Multiline).Select(m => m.Groups[1].Value).ToList();
            Assert.That(handles.Count, Is.GreaterThan(8));
            foreach (var h in handles) Assert.That(page, Does.Contain(h));
            foreach (var must in new[]
            {
                "Open Motion Project by ACCAD/The Ohio State University is licensed under a Creative Commons Attribution 3.0 Unported License",
                "The data used in this project was obtained from mocap.cs.cmu.edu. The database was created with funding from NSF EIA-0196217.",
                "Rocketbox", "FairFace", "ComplexAce", "Olaf Delgado-Friedrichs", "grinsegold", "Chakra Petch", "Big Shoulders Stencil",
            }) Assert.That(page, Does.Contain(must));
        }

        [Test]
        public void EverySoundALicenceAsksToBeNamedIsOnThePage()
        {
            var page = string.Join("\n", Credits.All.SelectMany(s => s.Lines).Select(l => $"{l.Who} {l.What} {l.Terms}"));
            var doc = File.ReadAllText(Root("docs/CREDITS_AUDIO.md"));
            var asked = doc.Substring(0, doc.IndexOf("## 2. ", System.StringComparison.Ordinal));
            var titles = Regex.Matches(asked, "^- ['\"](.+?)['\"] ", RegexOptions.Multiline).Select(m => m.Groups[1].Value).ToList();
            Assert.That(titles.Count, Is.GreaterThan(30));
            foreach (var t in titles) Assert.That(page, Does.Contain(t));
            foreach (var who in new[] { "Scott Buckley", "Kevin MacLeod (incompetech.com)", "Jason Shaw (audionautix.com)", "Mike Koenig" }) Assert.That(page, Does.Contain(who));
        }
    }
}
