using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Npc;
using SecondFace.Core.State;
using SecondFace.Core.Stats;

namespace SecondFace.Tests
{
    /// <summary>What a level gives (P12): the character's page (points put in and taken back, perks chosen, kept on closing), and
    /// the companions keeping pace.</summary>
    public class LevelsTests
    {
        [SetUp] public void Load() => ContentFixture.Db();

        private static CharacterSheet At(int level)
        {
            var s = Sheet.Empty("T");
            Sheet.AddXp(s, Rules.XpForLevel(level));
            Assert.That(s.Level, Is.EqualTo(level));
            return s;
        }

        private static IEnumerable<string> Companions() { ContentFixture.Db(); return Registry.Npcs.Values.Where(n => n.Grows != null).Select(n => n.Id).OrderBy(x => x); }

        [Test]
        public void PointsArePutInAndTakenBackAndNothingIsSpentUntilThePageIsClosed()
        {
            var s = At(5); s.Tagged.Add("speech");
            var points = s.UnspentSkill; var was = Sheet.Skill(s, "firearms"); var spoke = Sheet.Skill(s, "speech");
            var d = new SheetDraft(s);
            Assert.That(d.Changed, Is.False);
            Assert.That(d.Raise("firearms", 5), Is.EqualTo(5));
            Assert.That(d.Raise("speech"), Is.EqualTo(1));
            Assert.That(Sheet.Skill(d.Now, "firearms"), Is.EqualTo(was + 5));
            Assert.That(Sheet.Skill(d.Now, "speech"), Is.EqualTo(spoke + 2), "a tagged skill rises by two a point");
            Assert.That(d.Now.UnspentSkill, Is.EqualTo(points - 6));
            Assert.That(s.UnspentSkill, Is.EqualTo(points)); Assert.That(Sheet.Skill(s, "firearms"), Is.EqualTo(was));
            Assert.That(d.Lower("firearms", 99), Is.EqualTo(5)); Assert.That(d.CanLower("firearms"), Is.False);
            Assert.That(d.Now.UnspentSkill, Is.EqualTo(points - 1));
            d.Keep();
            Assert.That(s.UnspentSkill, Is.EqualTo(points - 1)); Assert.That(Sheet.Skill(s, "speech"), Is.EqualTo(spoke + 2));
            Assert.That(d.CanLower("speech"), Is.False, "what is kept is kept");
        }

        [Test]
        public void ThereAreNoMorePointsThanThereAreAndNoSkillPastItsTop()
        {
            var s = At(3);
            var d = new SheetDraft(s);
            Assert.That(d.Raise("melee", 1000), Is.EqualTo(s.UnspentSkill)); Assert.That(d.CanRaise("melee"), Is.False);
            s = At(3); s.UnspentSkill = 500;
            d = new SheetDraft(s); d.Raise("melee", 1000);
            Assert.That(Sheet.Skill(d.Now, "melee"), Is.EqualTo(Rules.SkillMax)); Assert.That(d.Now.UnspentSkill, Is.GreaterThan(400));
        }

        [Test]
        public void APerkIsChosenLeftAgainAndKept()
        {
            var s = At(2);
            Assert.That(s.PendingPerks, Is.EqualTo(1)); Assert.That(SheetDraft.Waiting(s), Is.True);
            var d = new SheetDraft(s);
            Assert.That(SheetDraft.Standing(d.Now, "toughness"), Is.EqualTo(PerkStanding.Open));
            Assert.That(d.Pick("toughness"), Is.True); Assert.That(d.Pick("pack_mule"), Is.False, "one pick, one perk");
            Assert.That(SheetDraft.Standing(d.Now, "toughness"), Is.EqualTo(PerkStanding.Had));
            Assert.That(d.Unpick("toughness"), Is.True); Assert.That(d.Now.PerkRank("toughness"), Is.EqualTo(0));
            Assert.That(d.Pick("pack_mule"), Is.True);
            Assert.That(s.PerkRank("pack_mule"), Is.EqualTo(0));
            d.Keep();
            Assert.That(s.PerkRank("pack_mule"), Is.EqualTo(1)); Assert.That(s.PendingPerks, Is.EqualTo(0));
            Assert.That(d.CanUnpick("pack_mule"), Is.False);
        }

        [Test]
        public void TakingBackThePointsAPerkStoodOnGivesThePickBack()
        {
            var s = At(2); s.UnspentSkill = 60;
            var d = new SheetDraft(s);
            Assert.That(d.Pick("pathfinder"), Is.False);
            d.Raise("survival", 40);
            Assert.That(d.Pick("pathfinder"), Is.True);
            d.Lower("survival", 40);
            Assert.That(d.Now.PerkRank("pathfinder"), Is.EqualTo(0)); Assert.That(d.Now.PendingPerks, Is.EqualTo(1));
            Assert.That(d.Changed, Is.False);
        }

        [Test]
        public void HealthAPerkGivesIsHadAtOnceButNobodyIsRaisedByIt()
        {
            var s = At(6); s.Hp = 10;
            var d = new SheetDraft(s); var max = Sheet.Derived(s).MaxHp;
            Assert.That(d.Pick("lifegiver"), Is.True); d.Keep();
            Assert.That(Sheet.Derived(s).MaxHp, Is.EqualTo(max + 24)); Assert.That(s.Hp, Is.EqualTo(34));
        }

        [Test]
        public void EveryPerkSaysWhatItAsksForAndTheListPutsWhatCanBeTakenFirst()
        {
            var s = At(8);
            var order = SheetDraft.Perks(s);
            Assert.That(order.Count, Is.EqualTo(Registry.Perks.Count));
            var open = order.TakeWhile(p => SheetDraft.Standing(s, p) == PerkStanding.Open).Count();
            Assert.That(open, Is.GreaterThan(5)); Assert.That(order.Skip(open).Any(p => SheetDraft.Standing(s, p) == PerkStanding.Open), Is.False);
            foreach (var p in order) Assert.That(SheetDraft.Needs(s, p).All(n => n.Met), Is.EqualTo(Sheet.PerkAvailable(s, p)), p);
        }

        [Test]
        public void TheMarkIsShownOnlyWhenThereIsSomethingToSpend()
        {
            var s = Sheet.Empty("T"); Assert.That(SheetDraft.Waiting(s), Is.False);
            s = At(2); Assert.That(SheetDraft.Waiting(s), Is.True);
            s.UnspentSkill = 0; s.PendingPerks = 0; Assert.That(SheetDraft.Waiting(s), Is.False);
            var (into, of) = SheetDraft.Progress(At(4)); Assert.That(into, Is.EqualTo(0)); Assert.That(of, Is.EqualTo(4 * Rules.XpStep));
        }

        // ---- companions ------------------------------------------------------------------------------------------------

        [Test]
        public void EverybodyWhoCanTravelGrows()
        {
            var join = ContentFixture.Db().Table("dialogues").ToString();
            var who = System.Text.RegularExpressions.Regex.Matches(join, "\"join\": \"([^\"]+)\"").Select(m => m.Groups[1].Value).Distinct().OrderBy(x => x).ToList();
            Assert.That(who, Is.Not.Empty); Assert.That(Companions(), Is.EquivalentTo(who));
        }

        [TestCaseSource(nameof(Companions))]
        public void ACompanionKeepsPaceByWhatTheyAre(string id)
        {
            var g = States.NewGame("shale", 1, 1);
            Party.Joined(g, id);
            var s = Party.Save(g, id).Sheet; var def = Registry.Npcs[id];
            Assert.That(s.Level, Is.EqualTo(System.Math.Max(def.Level, g.Pc.Sheet.Level)), "nobody goes down a level");
            var best = def.Grows.Skills.OrderByDescending(k => k.Value).First().Key;
            for (var level = def.Level + 1; level <= Rules.LevelCap; level++)
            {
                var hp = Sheet.Derived(s).MaxHp; var skill = Sheet.Skill(s, best);
                Sheet.AddXp(g.Pc.Sheet, Rules.XpForLevel(level) - g.Pc.Sheet.Xp);
                Assert.That(Growth.KeepPace(g), Is.True);
                Assert.That(s.Level, Is.EqualTo(level)); Assert.That(Sheet.Derived(s).MaxHp, Is.GreaterThan(hp)); Assert.That(Sheet.Skill(s, best), Is.GreaterThanOrEqualTo(skill));
                Assert.That(s.Perks.Values.Sum(), Is.EqualTo(level / Rules.PerkEvery), $"a perk at every second level (at {level}: {string.Join(", ", s.Perks.Keys)})");
                Assert.That(s.Hp, Is.EqualTo(Sheet.Derived(s).MaxHp), "the health a level gives is had at once");
                Assert.That(Growth.KeepPace(g), Is.False, "and it is done once");
            }
            Assert.That(Sheet.Skill(s, best), Is.GreaterThanOrEqualTo(90));
            foreach (var p in s.Perks) Assert.That(p.Value, Is.LessThanOrEqualTo(Registry.Perks[p.Key].Ranks ?? 1), p.Key);
        }

        [Test]
        public void WhoeverWaitsCatchesUpWhenTheyAreBackAndTheDownedStayDown()
        {
            var g = States.NewGame("shale", 1, 1);
            var id = Companions().First();
            Party.Joined(g, id); var s = Party.Save(g, id).Sheet; var level = s.Level;
            g.World.Party.Remove(id);
            Sheet.AddXp(g.Pc.Sheet, Rules.XpForLevel(12));
            Growth.KeepPace(g); Assert.That(s.Level, Is.EqualTo(level));
            s.Hp = 0;
            Party.Joined(g, id); Assert.That(s.Level, Is.EqualTo(12)); Assert.That(s.Hp, Is.EqualTo(0));
        }
    }
}
