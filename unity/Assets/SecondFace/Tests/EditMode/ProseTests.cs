using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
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
        public void ASlashBetweenTwoSentencesIsANewParagraph()
        {
            Assert.That(Prose.Rich("It goes home. / In the morning it is back."), Is.EqualTo("It goes home.\n\nIn the morning it is back."));
            Assert.That(Prose.Rich("\"Home,\" she says. \"*Now*.\" / \"No.\" / *All* of it."), Is.EqualTo("\"Home,\" she says. \"<i>Now</i>.\"\n\n\"No.\"\n\n<i>All</i> of it."));
            foreach (var kept in new[] { "WEST RIM / EAST RIM.", "It says 05 / 02.", "I had a hole, / And I a hole within.", "either / or", "The end. /", "/ The end." })
                Assert.That(Prose.Rich(kept), Is.EqualTo(kept), "a slash of its own");
            const string said = "One. / Two.";
            for (var n = 0; n <= said.Length; n++) Assert.That(Prose.Rich(said, n), Does.Not.Contain("/"), $"{n} characters in");
        }

        /// <summary>No text of the game shows the writing's paragraph mark (1,068 stood in the talks as slashes, V119): what is left are
        /// the five slashes that belong to what is read (a verse, a board, a line in chalk, a rank of two names).</summary>
        [Test]
        public void NoTextOfTheGameShowsAParagraphsMark()
        {
            var left = new List<string>();
            var broken = 0;
            foreach (var f in Directory.GetFiles(ContentFixture.ContentDir(), "*.json"))
                foreach (var t in JToken.Parse(File.ReadAllText(f)) is JContainer c ? c.DescendantsAndSelf().OfType<JValue>().Where(v => v.Type == JTokenType.String) : Enumerable.Empty<JValue>())
                {
                    var s = (string)t;
                    if (s.IndexOf(" / ", System.StringComparison.Ordinal) < 0) continue;
                    var shown = Prose.Rich(s);
                    if (shown.IndexOf("\n\n", System.StringComparison.Ordinal) >= 0) broken++;
                    if (shown.IndexOf(" / ", System.StringComparison.Ordinal) >= 0) left.Add($"{Path.GetFileName(f)} {t.Path}");
                }
            Assert.That(broken, Is.GreaterThan(400), "the writing's marks are read");
            Assert.That(left.Count, Is.LessThanOrEqualTo(5), string.Join("; ", left));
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
