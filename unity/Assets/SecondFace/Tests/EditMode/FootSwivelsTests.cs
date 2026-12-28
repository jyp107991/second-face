using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Combat;

namespace SecondFace.Tests
{
    /// <summary>What a take still turns a standing foot on its heel (<see cref="FootSwivels"/>, docs/qa/picks/feet26.txt): read off the take by its keys, so the table goes with
    /// that very take; the turn is whole from before it to after it, half in its middle, and none after it or for any other take.</summary>
    public sealed class FootSwivelsTests
    {
        private const string Take = "crouch_down_f_accad";

        [Test]
        public void AFootSetDownBeforeItsTurnLiesAsItWillLie()
        {
            foreach (var left in new[] { true, false })
            {
                var whole = FootSwivels.Ahead(Take, left, 0, 1);
                Assert.That(Math.Abs(whole), Is.InRange(20, 25), "some 22 degrees"); Assert.That(whole < 0, Is.EqualTo(left), "each foot's toes go outward");
                double last = whole, sum = 0;
                for (var i = 0; i < 200; i++)
                {
                    var a = FootSwivels.Ahead(Take, left, i / 200.0, 1); sum += FootSwivels.Ahead(Take, left, i / 200.0, (i + 1) / 200.0);
                    Assert.That(Math.Abs(a), Is.LessThanOrEqualTo(Math.Abs(last) + 1e-9), "less and less is still to come"); last = a;
                }
                Assert.That(sum, Is.EqualTo(whole).Within(1e-9), "piece by piece it is the whole");
                Assert.That(FootSwivels.Ahead(Take, left, 0.25, 1), Is.EqualTo(0).Within(1e-9), "both have turned within the take's first quarter");
                Assert.That(FootSwivels.Ahead(Take, left, 0.5, 0.1), Is.EqualTo(0), "nothing backwards");
            }
            foreach (var other in CombatMotion.States.Where(x => x.ClipFor(true) != Take)) Assert.That(FootSwivels.Ahead(other.ClipFor(true), true, 0, 1), Is.EqualTo(0), other.Name);
            Assert.That(FootSwivels.Ahead(null, true, 0, 1), Is.EqualTo(0));
            Assert.That(CombatMotion.States.Any(x => x.ClipFor(true) == Take), Is.True, "the take is played");
        }

        /// <summary>The table was read from the take's own keys: another take under that name must be read again.</summary>
        [Test]
        public void TheTableIsThisTakes()
        {
            string file = null;
            for (var d = new DirectoryInfo(Environment.CurrentDirectory); d != null && file == null; d = d.Parent)
                foreach (var under in new[] { "", "unity" }) { var f = Path.Combine(d.FullName, under, CombatMotion.Folder, Take + ".fbx"); if (File.Exists(f)) file = f; }
            Assert.That(file, Is.Not.Null, "the take's file");
            using var sha = System.Security.Cryptography.SHA256.Create();
            Assert.That(string.Concat(sha.ComputeHash(File.ReadAllBytes(file)).Select(b => b.ToString("x2"))), Is.EqualTo(FootSwivels.ReadFrom));
        }
    }
}
