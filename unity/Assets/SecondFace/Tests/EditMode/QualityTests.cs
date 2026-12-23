using System;
using NUnit.Framework;
using SecondFace.Core.Save;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>The grades of the look, which one a phone begins with, and how the resolution follows its pace and its heat (BUILD_PLAN §6.K).</summary>
    public class QualityTests
    {
        [TestCase("Adreno (TM) 830", 11000, Grade.High)]
        [TestCase("Adreno (TM) 750", 7400, Grade.High)]
        [TestCase("Adreno (TM) 740", 5500, Grade.Mid, TestName = "a fast chip with little memory is not asked for everything")]
        [TestCase("Adreno (TM) 810", 7400, Grade.Mid)]
        [TestCase("Adreno (TM) 730", 11000, Grade.Mid)]
        [TestCase("Adreno (TM) 660", 7400, Grade.Mid)]
        [TestCase("Adreno (TM) 619", 7400, Grade.Low)]
        [TestCase("Immortalis-G720 MC12", 11000, Grade.High)]
        [TestCase("Mali-G715-Immortalis MC11", 11000, Grade.High)]
        [TestCase("Mali-G715", 7400, Grade.Mid)]
        [TestCase("Mali-G78 MP14", 7400, Grade.Mid)]
        [TestCase("Mali-G57 MC2", 7400, Grade.Low)]
        [TestCase("Samsung Xclipse 940", 7400, Grade.High)]
        [TestCase("Samsung Xclipse 540", 7400, Grade.Mid)]
        [TestCase("Something New 9000", 15000, Grade.Mid)]
        [TestCase("Something New 9000", 3600, Grade.Low)]
        [TestCase(null, 7400, Grade.Mid)]
        public void APhoneBeginsWithWhatItCarries(string gpu, int memory, Grade grade) => Assert.That(Quality.Pick(gpu, memory, true), Is.EqualTo(grade));

        [Test]
        public void WithoutVulkanTheLeastIsAsked() => Assert.That(Quality.Pick("Adreno (TM) 750", 11000, false), Is.EqualTo(Grade.Low));

        /// <summary>The shadows' reach against the rays through the screen's corners, worked out one by one: every corner of a flat ground has
        /// its shadows whole, and little is spent beyond.</summary>
        [Test]
        public void TheShadowsReachTheScreensCorners()
        {
            double Tan(double d) => Math.Tan(d * Math.PI / 180); double Sin(double d) => Math.Sin(d * Math.PI / 180); double Cos(double d) => Math.Cos(d * Math.PI / 180);
            foreach (var pitch in new[] { 35.0, 42, 50, 62 })
                foreach (var far in new[] { 8.0, 14, 20, 26 })
                {
                    var height = far * Sin(pitch); double most = 0;
                    foreach (var (sx, sy) in new[] { (-1, 1), (1, 1), (1, -1), (-1, -1) })
                    {
                        // the ray through the corner: forward, up and right of the camera
                        double up = sy * Tan(14), right = sx * Tan(14) * 20 / 9;
                        var down = Sin(pitch) - up * Cos(pitch);
                        most = Math.Max(most, height / down * Math.Sqrt(1 + up * up + right * right));
                    }
                    var reach = Quality.Reach(far, pitch, 28, 1000f);
                    Assert.That(reach * 0.9, Is.GreaterThan(most), $"{pitch} degrees, {far} m"); Assert.That(reach, Is.LessThan(most * 1.25), $"{pitch} degrees, {far} m");
                }
            Assert.That(Quality.Reach(20, 50, 28, 30f), Is.EqualTo(30f), "the grade's at the most");
            Assert.That(Quality.Reach(20, 15, 28, 70f), Is.EqualTo(70f), "a camera that looks out over the land");
        }

        [Test]
        public void ThePlayersChoiceStandsOverThePhones()
        {
            Assert.That(Quality.Chosen("auto", Grade.Mid), Is.EqualTo(Grade.Mid));
            Assert.That(Quality.Chosen("low", Grade.High), Is.EqualTo(Grade.Low));
            Assert.That(Quality.Chosen("high", Grade.Low), Is.EqualTo(Grade.High));
            for (var g = Grade.Low; g < Grade.High; g++)
            {
                QualitySteps less = Quality.Of(g), more = Quality.Of(g + 1);
                Assert.That(less.Scale < more.Scale && less.Shadows < more.Shadows && less.Growth < more.Growth && less.Frames <= more.Frames, Is.True, $"{g} asks less than {g + 1}");
            }
        }

        [Test]
        public void TheSettingsKeepOnlyWhatIsOffered()
        {
            var s = Settings.Parse("{\"graphics\":\"ultra\",\"frames\":144}");
            Assert.That(s.Graphics, Is.EqualTo("auto")); Assert.That(s.Frames, Is.EqualTo(0));
            s = Settings.Parse("{\"graphics\":\"mid\",\"frames\":60}");
            Assert.That(s.Graphics, Is.EqualTo("mid")); Assert.That(s.Frames, Is.EqualTo(60));
        }

        /// <summary>Plays seconds of frames that take a time; the steps seen on the way.</summary>
        private static int Play(PaceKeeper p, ref double now, double seconds, double graphics, double frame, double budget, int heat = 0)
        {
            var steps = 0;
            for (var end = now + seconds; now < end; now += frame / 1000) if (p.Frame(now, graphics, frame, budget, heat)) steps++;
            return steps;
        }

        [Test]
        public void ASlowPhoneIsAskedForLessAndOnlyAsMuchLessAsItNeeds()
        {
            var p = new PaceKeeper(); var now = 0.0;
            Play(p, ref now, 60, 20, 22, 16.7);
            Assert.That(p.Step, Is.EqualTo(PaceKeeper.Steps.Length - 1), "graphics that never keep up go down to the last step");
            p = new PaceKeeper(); now = 0;
            // each step down draws fewer dots: the graphics' time falls with them
            for (var i = 0; i < 24; i++) Play(p, ref now, 5, 18.0 * p.Scale * p.Scale, 18, 16.7);
            Assert.That(p.Step, Is.EqualTo(1), "one step was enough, and it stays there");
        }

        [Test]
        public void AFrameHeldUpElsewhereIsNotTheResolutionsFault()
        {
            var p = new PaceKeeper(); var now = 0.0;
            Play(p, ref now, 120, 8, 30, 16.7);
            Assert.That(p.Step, Is.Zero, "the graphics had time to spare");
        }

        [Test]
        public void HeatTakesAStepAndCoolingGivesItBackSlowly()
        {
            var p = new PaceKeeper(); var now = 0.0;
            Play(p, ref now, 12, 8, 16.7, 16.7, 2);
            Assert.That(p.Step, Is.GreaterThan(0)); Assert.That(p.Slowed, Is.False);
            Play(p, ref now, 6, 8, 16.7, 16.7, 3);
            Assert.That(p.Slowed, Is.True, "severe heat halves the frames too");
            var was = p.Step;
            Play(p, ref now, 20, 8, 16.7, 16.7);
            Assert.That(p.Step, Is.EqualTo(was), "not at once");
            Play(p, ref now, 400, 8, 16.7, 16.7);
            Assert.That(p.Step, Is.Zero, "and in the end all of it");
        }

        [Test]
        public void AStepUpTakenBackIsNotTriedAgainSoon()
        {
            var p = new PaceKeeper(); var now = 0.0; var steps = 0;
            // at full resolution too slow, a step down with plenty of room: it would go up and down for ever
            for (var i = 0; i < 120; i++) steps += Play(p, ref now, 5, p.Step == 0 ? 20 : 9, 16.7, 16.7);
            Assert.That(steps, Is.LessThanOrEqualTo(6), "ten minutes, and the picture changes a handful of times");
        }
    }
}
