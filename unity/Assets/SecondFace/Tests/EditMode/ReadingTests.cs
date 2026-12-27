using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>
    /// What the world says in passing can be read: a text stands for the time a slow reader needs, a long one comes a part at a time,
    /// cut where a sentence ends and with nothing lost; and the quests' objectives say where they are met, in places and people the
    /// game has.
    /// </summary>
    public class ReadingTests
    {
        [Test]
        public void ATextStandsForTheTimeItTakesToRead()
        {
            Assert.That(Reading.Seconds("Locked."), Is.EqualTo(4.0), "a word or two is noticed first");
            Assert.That(Reading.Seconds(new string('a', 300)), Is.EqualTo(22.0).Within(0.01));
            ContentFixture.Db();
            foreach (var m in Registry.Maps.Values.Where(m => m.Triggers != null))
                foreach (var t in m.Triggers.Where(t => !string.IsNullOrEmpty(t.Text)))
                {
                    var words = t.Text.Split(' ').Length;
                    var shown = Reading.Cut(t.Text).Sum(Reading.Seconds);
                    Assert.That(words / shown, Is.LessThanOrEqualTo(3.5), $"{m.Id}.{t.Id}: {words} words in {shown:0} s");
                }
        }

        [Test]
        public void ALongTextIsCutWhereASentenceEndsAndNothingIsLost()
        {
            ContentFixture.Db();
            foreach (var m in Registry.Maps.Values.Where(m => m.Triggers != null))
                foreach (var t in m.Triggers.Where(t => !string.IsNullOrEmpty(t.Text)))
                {
                    var parts = Reading.Cut(t.Text);
                    Assert.That(parts, Is.Not.Empty, $"{m.Id}.{t.Id}");
                    Assert.That(parts.All(p => p.Length <= Reading.Card * 7 / 6 && p.Trim() == p && p.Length > 0), Is.True, $"{m.Id}.{t.Id}: the length of a part");
                    static string Bare(string s) => new(s.Where(c => !char.IsWhiteSpace(c)).ToArray());
                    Assert.That(Bare(string.Concat(parts)), Is.EqualTo(Bare(t.Text)), $"{m.Id}.{t.Id}: every word of it");
                }
            Assert.That(Reading.Cut("One. Two.\n\nThree."), Is.EqualTo(new[] { "One. Two.", "Three." }), "a short one stays whole, a paragraph is a part");
            Assert.That(Reading.Cut("A hangar with its door blown in, a tower with glass in it, and a long grey field beyond", 50),
                Is.EqualTo(new[] { "A hangar with its door blown in,", "a tower with glass in it, and a long grey field beyond" }), "a sentence too long for one breaks at a comma");
            Assert.That(Reading.Cut("a hangar with its door blown in and a tower with glass", 30)[0], Is.EqualTo("a hangar with its door blown"), "with none, between two words");
            Assert.That(Reading.Cut(""), Is.Empty);
        }

        [Test]
        public void ObjectivesSayWhereTheyAreMet()
        {
            ContentFixture.Db();
            int all = 0, placed = 0, people = 0;
            foreach (var q in Registry.Quests.Values)
                foreach (var s in q.Stages.Values.Where(s => s.Objectives != null))
                    foreach (var o in s.Objectives)
                    {
                        all++;
                        if (o.At == null) continue;
                        placed++;
                        Assert.That(Registry.Maps.ContainsKey(o.At.Map), Is.True, $"{q.Id}.{o.Id}: the map {o.At.Map}");
                        if (o.At.Npc == null) continue;
                        people++;
                        Assert.That(Registry.Maps[o.At.Map].Npcs.Exists(p => p.Def == o.At.Npc), Is.True, $"{q.Id}.{o.Id}: {o.At.Npc} is on {o.At.Map}");
                    }
            TestContext.Out.WriteLine($"{placed} of {all} objectives have a place, {people} a person");
            Assert.That(placed, Is.GreaterThan(all * 0.65), $"{placed} of {all}");
        }
    }
}
