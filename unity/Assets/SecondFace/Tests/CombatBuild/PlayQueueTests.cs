using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Combat;
using SecondFace.Game.Fighting;

namespace SecondFace.Tests
{
    /// <summary>The plays that wait for a bound body (<see cref="PlayQueue"/>).</summary>
    public class PlayQueueTests
    {
        private static PlayQueue.Ask Ordered(string state, int index, float at) => new(state, null, true, null, new AppliedPlay { State = state, Index = index, Shifts = true }, at, 0);
        private static PlayQueue.Ask Chosen(string state, float at) => new(state, null, false, null, null, at, 0);

        /// <summary>A body that takes <paramref name="dodge"/> s to each play and one blow every <paramref name="every"/> s, by the fighter's own
        /// rule: played at once when free with none waiting, else from the queue. What it plays, and the longest wait.</summary>
        private static (List<int> Played, float Longest) Struck(int blows, float every, float dodge)
        {
            var q = new PlayQueue(); var played = new List<int>(); var free = 0f; var longest = 0f; var n = 0;
            for (var t = 0f; t < 60f && (n < blows || q.Any); t += 1f / 60f)
            {
                if (n < blows && t >= n * every)
                {
                    n++;
                    if (t < free || q.Any) q.Add(Ordered(n % 2 == 0 ? "miss_left" : "miss_right", n, t));
                    else { played.Add(n); free = t + dodge; }
                }
                if (!q.Any || t < free) continue;
                longest = System.Math.Max(longest, q.Waited(t));
                played.Add(q.Take(t).Ordered.Index); free = t + dodge;
            }
            return (played, longest);
        }

        [Test]
        public void ThreeBlowsInsideOneDodgeAreEachDodgedOnceAndInOrder()
        {
            var (played, longest) = Struck(3, 0.3f, 1f);
            Assert.That(played, Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(longest, Is.LessThan(1.1f), "nobody waits longer than the play before their own");
        }

        [Test]
        public void HoweverManyWaitEachHasItsBoundFromItsOwnTurn()
        {
            var (played, longest) = Struck(12, 0.55f, 1f);
            Assert.That(played, Is.EqualTo(Enumerable.Range(1, 12)));
            Assert.That(longest, Is.LessThan(Fighter.DeferBound));
        }

        [Test]
        public void OnlyWhatTheViewChoseGivesWayToTheNext()
        {
            var q = new PlayQueue();
            Assert.That(q.Add(Chosen("rifle_raise", 0f)), Is.False);
            Assert.That(q.Add(Chosen("rifle_lower", 1f)), Is.True, "the view's last word");
            Assert.That(q.Waited(1.5f), Is.EqualTo(1.5f).Within(1e-5f), "its wait counts on");
            Assert.That(q.Add(Ordered("miss_left", 7, 2f)), Is.True, "the battle's comes over it");
            Assert.That(q.Add(Ordered("miss_left", 8, 2.1f)), Is.False);
            Assert.That(q.Add(Chosen("rifle_raise", 2.2f)), Is.False, "and gives way to nothing");
            Assert.That(q.HasOrdered && q.Has("rifle_raise") && !q.Has("rifle_lower"), Is.True);
            Assert.That(new[] { q.Take(3f).Ordered.Index, q.Take(4f).Ordered.Index }, Is.EqualTo(new[] { 7, 8 }));
            Assert.That(q.HasOrdered, Is.False);
            Assert.That(q.Take(5f).State, Is.EqualTo("rifle_raise"));
            Assert.That(q.Any, Is.False);
        }

        [Test]
        public void WhatIsDroppedIsAllHandedBack()
        {
            var q = new PlayQueue();
            q.Add(Ordered("miss_left", 1, 0f)); q.Add(Ordered("miss_left", 2, 0.1f)); q.Add(Chosen("rifle_aim", 0.2f));
            Assert.That(q.Clear().Where(a => a.Ordered != null).Select(a => a.Ordered.Index), Is.EqualTo(new[] { 1, 2 }));
            Assert.That(q.Any, Is.False);
        }
    }
}
