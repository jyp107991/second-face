using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Content.Model;
using SecondFace.Core.Inventory;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>The content's words as they are printed, and what of the story's no trader takes.</summary>
    public sealed class ProseTests
    {
        [OneTimeSetUp] public void Load() => ContentFixture.Db();

        [Test]
        public void AStressedWordIsSetInItalics()
        {
            Assert.That(Prose.Rich("\"Then *why*?\" she says. *All* of it."), Is.EqualTo("\"Then <i>why</i>?\" she says. <i>All</i> of it."));
            Assert.That(Prose.Rich("Three * four."), Is.EqualTo("Three * four."), "an asterisk by itself is one");
            Assert.That(Prose.Rich("*One"), Is.EqualTo("*One"));
            Assert.That(Prose.Rich("Plain."), Is.EqualTo("Plain."));
            Assert.That(Prose.Rich(null), Is.EqualTo(""));
        }

        [Test]
        public void AsALineIsWrittenOutNoMarkShows()
        {
            const string said = "No. *That* one, and *not the other*.";
            for (var n = 0; n <= said.Length + 2; n++)
            {
                var shown = Prose.Rich(said, n);
                Assert.That(shown, Does.Not.Contain("*"), $"{n} characters in");
                Assert.That(shown.Split(new[] { "<i>" }, System.StringSplitOptions.None).Length, Is.EqualTo(shown.Split(new[] { "</i>" }, System.StringSplitOptions.None).Length), "every slope is closed: " + shown);
            }
            Assert.That(Prose.Rich(said, 7), Is.EqualTo("No. <i>Th</i>"));
        }

        [Test]
        public void NoTextOfTheGameShowsAnAsterisk()
        {
            var dir = ContentFixture.ContentDir();
            var bad = new List<string>();
            var marked = 0;
            foreach (var f in Directory.GetFiles(dir, "*.json"))
                foreach (var t in JToken.Parse(File.ReadAllText(f)) is JContainer c ? c.DescendantsAndSelf().OfType<JValue>().Where(v => v.Type == JTokenType.String) : Enumerable.Empty<JValue>())
                {
                    var s = (string)t;
                    if (s.IndexOf('*') < 0) continue;
                    marked++;
                    if (Prose.Rich(s).IndexOf('*') >= 0) bad.Add($"{Path.GetFileName(f)} {t.Path}");
                }
            Assert.That(marked, Is.GreaterThan(1000), "the writing's marks are read");
            Assert.That(bad, Is.Empty);
        }

        [Test]
        public void NobodyTradesInTheStorysThings()
        {
            var story = Registry.Items.Values.Where(i => i.Category is "key" or "note").ToList();
            Assert.That(story, Is.Not.Empty);
            var anything = new MerchantDef(null, 5000, 3);
            Assert.That(anything.BuysAll, Is.True);
            foreach (var i in story)
                foreach (var c in new[] { default(PriceContext), new PriceContext { Anything = true } })
                    Assert.That(Barter.MerchantBuys(anything, i.Id, c), Is.False, i.Id);
            Assert.That(Barter.MerchantBuys(anything, Registry.Items.Values.First(i => i.Category == "junk").Id), Is.True, "and in all else");
        }
    }
}
