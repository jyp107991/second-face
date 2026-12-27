using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Npc;

namespace SecondFace.Tests
{
    /// <summary>The player some years on (Core <see cref="Ageing"/>): grey by the age they really are and never before 55, the lines
    /// by their people's own clock, the shape inside the sculptor's limits, and a map of the hair for every head they may be.</summary>
    public sealed class AgeingTests
    {
        private static readonly string[] Peoples = RbPeople.All.Select(p => p.People).Distinct().OrderBy(p => p, StringComparer.Ordinal).ToArray();

        private static List<RbPerson> Choices() =>
            new[] { true, false }.SelectMany(m => Peoples.SelectMany(p => RbPeople.PlayerChoices(m, p))).GroupBy(p => p.Id).Select(g => g.First()).ToList();

        [Test]
        public void NobodyIsGreyBefore55AndNearlyAllAreWhiteFrom75()
        {
            for (var a = 0; a <= 55; a++) Assert.That(Ageing.Grey(a), Is.EqualTo(0), $"at {a}");
            Assert.That(Ageing.Grey(60), Is.InRange(0.05, 0.25)); Assert.That(Ageing.Grey(65), Is.InRange(0.3, 0.55));
            Assert.That(Ageing.Grey(70), Is.InRange(0.6, 0.9)); Assert.That(Ageing.Grey(75), Is.InRange(0.95, 1)); Assert.That(Ageing.Grey(90), Is.EqualTo(1));
            for (var a = 56; a < 90; a++) Assert.That(Ageing.Grey(a), Is.GreaterThanOrEqualTo(Ageing.Grey(a - 1)));
        }

        /// <summary>Whoever of the cast is written with grey hair at 55 or over has it, by half at the least, and nobody is grey before that whatever
        /// is written; nobody has less grey than their age gives.</summary>
        [Test]
        public void WhoeverIsWrittenGreyIsGreyFrom55()
        {
            ContentFixture.Db();
            var (grey, young) = (0, 0);
            foreach (var d in Registry.Npcs.Values.Where(d => d.Look?.Age is not null))
            {
                var (age, white) = (d.Look.Age.Value, Ageing.White(d.Look));
                var colour = d.Look.Over?["hair"]?["color"];
                var written = colour is { Type: Newtonsoft.Json.Linq.JTokenType.Integer } && Bodies.IsGrey((int)colour);
                if (age < Bodies.GreyFrom) { Assert.That(white, Is.EqualTo(0), d.Id); if (written) young++; continue; }
                Assert.That(white, Is.GreaterThanOrEqualTo(Ageing.Grey(age)).And.LessThanOrEqualTo(1), d.Id);
                if (!written) { Assert.That(white, Is.EqualTo(Ageing.Grey(age)), d.Id); continue; }
                grey++;
                Assert.That(white, Is.GreaterThan(0.45), d.Id);
            }
            Assert.That(grey, Is.GreaterThan(50)); Assert.That(young, Is.GreaterThan(0));   // (both kinds are there to be told apart)
            for (var from = 20; from <= 60; from += 10)
                foreach (var white in new[] { 0.0, 0.3, 0.7, 1.0 })
                {
                    var more = Ageing.Whitened(from, white);
                    Assert.That(more, Is.InRange(0f, 1f));
                    if (white >= Ageing.Grey(from)) Assert.That(Ageing.Grey(from) + (1 - Ageing.Grey(from)) * more, Is.EqualTo(white).Within(1e-5), "what the photograph has and what is given make the share asked for");
                }
        }

        [Test]
        public void TheGreyAFaceHasInItsPhotographIsNotGivenTwice()
        {
            foreach (var from in new[] { 24, 35, 50, 60, 70 })
                foreach (var to in new[] { from, from + 1, from + 19, from + 41 })
                {
                    var g = Ageing.Greyed(from, to);
                    Assert.That(g, Is.InRange(0, 1));
                    Assert.That(Ageing.Grey(from) + (1 - Ageing.Grey(from)) * g, Is.EqualTo(Ageing.Grey(to)).Within(1e-6), $"{from} to {to}");
                }
            Assert.That(Ageing.Greyed(60, 40), Is.EqualTo(0)); Assert.That(Ageing.Greyed(90, 95), Is.EqualTo(0));
        }

        [Test]
        public void TheSkinLinesWithTheYearsAndByItsPeoplesClock()
        {
            foreach (var p in Peoples)
                for (var a = 20; a < 95; a++) Assert.That(Ageing.Lines(p, a + 1), Is.GreaterThanOrEqualTo(Ageing.Lines(p, a)), $"{p} at {a}");
            Assert.That(Ageing.Lines("north_european", 22), Is.EqualTo(0)); Assert.That(Ageing.Lines("north_european", 60), Is.EqualTo(1.25).Within(0.01));
            Assert.That(Ageing.Lines("west_african", 60), Is.LessThan(Ageing.Lines("east_asian", 60))); Assert.That(Ageing.Lines("east_asian", 60), Is.LessThan(Ageing.Lines("north_european", 60)));
            Assert.That(Ageing.Skin("north_european", 40, 40), Is.EqualTo(0)); Assert.That(Ageing.Skin("north_european", 40, 41), Is.InRange(0.005, 0.1), "a year is hardly seen");
            Assert.That(Ageing.Skin("north_european", 25, 44), Is.InRange(0.75, 0.95), "nineteen years are"); Assert.That(Ageing.Skin("north_european", 25, 66), Is.InRange(1.2, 1.6));
        }

        [Test]
        public void TheShapeStaysInsideWhatTheSculptorAllowsEachHead()
        {
            var ids = Sculpt.Sliders.Select(s => s.Id).ToHashSet();
            foreach (var id in AgeingData.Moves) Assert.That(ids, Does.Contain(id));
            foreach (var p in Choices())
                foreach (var own in new[] { null, AgeingData.Moves.ToDictionary(k => k, k => 1f), AgeingData.Moves.ToDictionary(k => k, k => -1f) })
                    foreach (var years in new[] { 1, 19, 41 })
                    {
                        var held = RocketboxSculpt.Clamp(p.Id, own ?? new Dictionary<string, float>());
                        var face = Ageing.Face(p.Id, held, years);
                        var again = RocketboxSculpt.Clamp(p.Id, face);
                        foreach (var kv in face)
                        {
                            Assert.That(kv.Value, Is.InRange(-1f, 1f), $"{p.Id} {kv.Key}");
                            Assert.That(again[kv.Key], Is.EqualTo(kv.Value).Within(0.02f), $"{p.Id} {kv.Key} after {years}: already inside the room");
                        }
                    }
            // the sliders the years do not touch stay the player's own
            var one = Choices().First().Id;
            Assert.That(Ageing.Face(one, new Dictionary<string, float> { ["nose-hump"] = 0.1f }, 19)["nose-hump"], Is.EqualTo(RocketboxSculpt.Clamp(one, new Dictionary<string, float> { ["nose-hump"] = 0.1f })["nose-hump"]).Within(1e-5));
        }

        [Test]
        public void EveryHeadThePlayerMayBeHasAMapOfItsHair()
        {
            var dir = Resources();
            var choices = Choices();
            Assert.That(choices.Count, Is.GreaterThan(40));
            foreach (var p in choices)
            {
                Assert.That(AgeingData.Hair.ContainsKey(p.Id), Is.True, p.Id);
                var (head, cards) = AgeingData.HairOf(p.Id);
                Assert.That(head, Is.InRange(0.001f, 0.6f), p.Id); Assert.That(cards, Is.InRange(0.001f, 0.6f), p.Id);
                Assert.That(File.Exists(Path.Combine(dir, p.Id + ".png")), Is.True, p.Id);
                Assert.That(AgeingData.Years.ContainsKey(p.Id), Is.True, p.Id);
                Assert.That(AgeingData.Years[p.Id].Length, Is.EqualTo(AgeingData.Moves.Length + 1), p.Id);
                Assert.That(Ageing.Old(p.Id, 60), Is.InRange(0.5, 1), p.Id); Assert.That(Ageing.Old(p.Id, 19), Is.EqualTo(Ageing.Old(p.Id, 60) / 2).Within(1e-6), p.Id);
            }
            foreach (var f in new[] { "lines_m.png", "lines_f.png" }) Assert.That(File.Exists(Path.Combine(dir, f)), Is.True, f);
        }

        [Test]
        public void EveryHeadInTheLibraryHasAMapAndItsRows()
        {
            var dir = Resources();
            foreach (var p in RbPeople.All)
            {
                Assert.That(File.Exists(Path.Combine(dir, p.Id + ".png")) && File.Exists(Path.Combine(dir, p.Id + ".png.meta")), Is.True, p.Id + ": its map");
                Assert.That(AgeingData.Hair.ContainsKey(p.Id), Is.True, p.Id);
                var (head, cards) = AgeingData.HairOf(p.Id);
                Assert.That(head, Is.InRange(0.001f, 0.6f), p.Id); Assert.That(cards, Is.InRange(0.001f, 0.6f), p.Id);
                Assert.That(AgeingData.Years.ContainsKey(p.Id), Is.True, p.Id);
                var years = AgeingData.Years[p.Id];
                Assert.That(years.Length, Is.EqualTo(AgeingData.Moves.Length + 1), p.Id);
                // a head whose export carries no shapes is aged by its lines and its hair alone: nothing is asked of a shape it has not
                if (p.Face) Assert.That(years[0], Is.InRange(0.5f, 1f), p.Id); else Assert.That(years, Is.All.EqualTo(0f), p.Id);
            }
            var known = RbPeople.All.Select(p => p.Id).ToHashSet();
            foreach (var id in AgeingData.Hair.Keys.Concat(AgeingData.Years.Keys)) Assert.That(known, Does.Contain(id), "a row for nobody");
        }

        private static string Resources()
        {
            foreach (var from in new[] { TestContext.CurrentContext.TestDirectory, Directory.GetCurrentDirectory() })
                for (var d = new DirectoryInfo(from); d != null; d = d.Parent)
                    foreach (var at in new[] { "Assets/SecondFace/Game/Resources/Ageing", "unity/Assets/SecondFace/Game/Resources/Ageing", "tree/unity/Assets/SecondFace/Game/Resources/Ageing" })
                        if (Directory.Exists(Path.Combine(d.FullName, at))) return Path.Combine(d.FullName, at);
            Assert.Fail("Game/Resources/Ageing not found");
            return null;
        }
    }
}
