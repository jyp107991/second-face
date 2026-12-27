using System;
using NUnit.Framework;
using SecondFace.Core.Combat;

namespace SecondFace.Tests
{
    /// <summary>How far the collar bone goes with an arm across the chest (Core <see cref="CombatMotion.CollarForward"/>; docs/qa/picks/club5.txt).</summary>
    public class CollarTests
    {
        [Test]
        public void NothingUntilTheArmComesRound()
        {
            for (var raised = 0.0; raised <= 90.0; raised += 5.0)
                for (var round = -60.0; round <= 72.0; round += 4.0)
                    Assert.That(CombatMotion.CollarForward(round, raised), Is.EqualTo(0.0), $"{round} round, {raised} raised");
            // an arm that hangs has no direction round the trunk worth the name
            Assert.That(CombatMotion.CollarForward(110.0, 0.0), Is.EqualTo(0.0));
        }

        [Test]
        public void AsFarAsTheFightersOwn()
        {
            Assert.That(CombatMotion.CollarForward(100.0, 35.0), Is.InRange(6.8, 11.0), "an arm raised 20 to 55, straight across at 100");
            Assert.That(CombatMotion.CollarForward(100.0, 67.0), Is.EqualTo(1.6).Within(0.1), "raised 55 to 80");
        }

        [Test]
        public void NeverPastWhereTheyWentAndNeverAJump()
        {
            double most = 0.0, step = 0.0;
            for (var raised = 0.0; raised <= 120.0; raised += 1.0)
                for (var round = 0.0; round <= 179.0; round += 1.0)
                {
                    var a = CombatMotion.CollarForward(round, raised);
                    Assert.That(a, Is.GreaterThanOrEqualTo(0.0));
                    most = Math.Max(most, a);
                    step = Math.Max(step, Math.Max(Math.Abs(CombatMotion.CollarForward(round + 1.0, raised) - a), Math.Abs(CombatMotion.CollarForward(round, raised + 1.0) - a)));
                }
            Assert.That(most, Is.EqualTo(0.32 * (125.0 - 72.0)).Within(1e-9));
            Assert.That(step, Is.LessThan(1.0), "a degree of the arm never moves the collar bone by a whole degree");
        }
    }
}
