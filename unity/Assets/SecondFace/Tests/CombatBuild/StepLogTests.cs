using System;
using System.Linq;
using NUnit.Framework;
using SecondFace.Game.Play;

namespace SecondFace.Tests
{
    /// <summary>What a fight says of steps that did not go as planned (<see cref="StepLog"/>).</summary>
    public class StepLogTests
    {
        /// <summary>A step of a jog taken as the mesh takes it: the place read, moved and written on a grid counted from <paramref name="far"/>
        /// metres off. The most it comes out off its mark, over <paramref name="n"/> steps in every direction.</summary>
        private static float WorstOff(float far, int n)
        {
            var rnd = new Random(7); var worst = 0.0;
            for (var i = 0; i < n; i++)
            {
                double Off(double step)
                {
                    var at = (float)(far + rnd.NextDouble() * 40 - 40) - far;   // (a place near the walker's zero, as the mesh gives it)
                    return (float)(far + (double)(float)(at + step)) - (double)far - at - step;
                }
                var turn = rnd.NextDouble() * 2 * Math.PI;
                double x = Off(0.0533 * Math.Cos(turn)), z = Off(0.0533 * Math.Sin(turn));
                worst = Math.Max(worst, Math.Sqrt(x * x + z * z));
            }
            return (float)worst;
        }

        [Test]
        public void TheMeshesRoundingIsNeverSaidHoweverFarTheWalkerHasGone([Values(0f, 160f, 1500f, 3000f, 9000f, 20000f)] float far)
        {
            var bound = StepLog.Rounding(far); var worst = WorstOff(far, 20000);
            Assert.That(worst, Is.LessThanOrEqualTo(Math.Max(bound, StepLog.Harmless)), $"rounding at {far} m");
            if (far >= 1000f) Assert.That(worst, Is.GreaterThan(bound * 0.3f), "and the bound is not a loose one");
            var log = new StepLog();
            for (var i = 0; i < 1000; i++) foreach (StepLog.Kind k in Enum.GetValues(typeof(StepLog.Kind))) Assert.That(log.Says(k, worst, bound), Is.False);
            Assert.That(log.Walked(), Is.Null);
        }

        [Test]
        public void AStepReallyOffIsSaidOncePerBodyAndKind()
        {
            StepLog one = new(), other = new(); const float grid = 0.0002f;
            int Said(StepLog l, StepLog.Kind k, float off, int n) => Enumerable.Range(0, n).Count(_ => l.Says(k, off, grid));
            Assert.That(Said(one, StepLog.Kind.Clamped, 0.0149f, 64), Is.EqualTo(1));
            Assert.That(Said(one, StepLog.Kind.Refused, 0.0017f, 262), Is.EqualTo(1), "another kind has its own say");
            Assert.That(Said(other, StepLog.Kind.Clamped, 0.0149f, 330), Is.EqualTo(1), "and so has another body");
            Assert.That(one.Walked(), Is.EqualTo("262 refused (the most 1.7 mm), 64 clamped (the most 14.9 mm)"));
            Assert.That(one.Walked(), Is.Null, "a walk's sum is its own");
            Assert.That(Said(one, StepLog.Kind.Clamped, 0.02f, 3), Is.EqualTo(0), "said in this fight already");
            Assert.That(one.Walked(), Is.EqualTo("3 clamped (the most 20.0 mm)"));
        }
    }
}
