using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core.Combat;

namespace SecondFace.Tests
{
    /// <summary>Where a take turns a standing foot on its heel (Core <see cref="FootSwivels"/>; docs/qa/picks/swivel3.txt): what is still to come of the turn at any moment of the take.</summary>
    public class FootSwivelsTests
    {
        private const string Down = "crouch_down_f_accad";

        [Test]
        public void TheToesGoOutByTheTakesOwnTurn()
        {
            // a left foot's toes go out anticlockwise (-), a right foot's clockwise (+)
            Assert.That(FootSwivels.Ahead(Down, true, 0.0, 1.0), Is.EqualTo(-22.0).Within(1e-9));
            Assert.That(FootSwivels.Ahead(Down, false, 0.0, 1.0), Is.EqualTo(22.5).Within(1e-9));
        }

        [Test]
        public void WhatIsPastIsNotTurnedAgain()
        {
            foreach (var left in new[] { true, false })
            {
                Assert.That(FootSwivels.Ahead(Down, left, 0.5, 1.0), Is.EqualTo(0.0).Within(1e-9), "set down after the swivel");
                Assert.That(FootSwivels.Ahead(Down, left, 0.0, 0.02), Is.EqualTo(0.0).Within(1e-9), "a reach that ends before it");
                Assert.That(FootSwivels.Ahead(Down, left, 0.6, 0.1), Is.EqualTo(0.0).Within(1e-9), "no way back");
                // two halves of the way make the whole of it
                for (var m = 0.0; m <= 1.0; m += 0.01)
                    Assert.That(FootSwivels.Ahead(Down, left, 0.0, m) + FootSwivels.Ahead(Down, left, m, 1.0), Is.EqualTo(FootSwivels.Ahead(Down, left, 0.0, 1.0)).Within(1e-9), $"at {m:0.00}");
            }
        }

        [Test]
        public void OnlyTheWomansWayDownHasOne()
        {
            Assert.That(CombatMotion.Clip(Down), Is.Not.Null, "the take is in the set");
            foreach (var c in CombatMotion.Clips.Where(c => c.Name != Down))
                foreach (var left in new[] { true, false })
                    Assert.That(FootSwivels.Ahead(c.Name, left, 0.0, 1.0), Is.EqualTo(0.0), c.Name);
            Assert.That(FootSwivels.Ahead(null, true, 0.0, 1.0), Is.EqualTo(0.0));
        }

        [Test]
        public void TheSharesAreOfTheTakeAsItIsStaged()
        {
            // the table's shares are frames of 107 steps, 108 keys at 30 a second: a take cut anew needs them read anew
            string dir = null;
            foreach (var start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
                for (var d = new DirectoryInfo(start); d != null && dir == null; d = d.Parent)
                    foreach (var rel in new[] { "unity/Assets/SecondFace/Combat/Motion", "Assets/SecondFace/Combat/Motion" })
                        if (Directory.Exists(Path.Combine(d.FullName, rel))) { dir = Path.Combine(d.FullName, rel); break; }
            Assert.That(dir, Is.Not.Null, "Assets/SecondFace/Combat/Motion");
            var side = JObject.Parse(File.ReadAllText(Path.Combine(dir, Down + ".json")));
            Assert.That(side.Value<int>("frames"), Is.EqualTo(108));
        }
    }
}
