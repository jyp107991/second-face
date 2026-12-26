using System;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>The day and the weather as numbers (BUILD_PLAN §6.A.6): the sun's path, a look that changes smoothly
    /// minute by minute, a night that stays readable, weather fixed by region and day, in spells, by climate.</summary>
    public class SkyTests
    {
        [Test]
        public void TheSunRisesAboutHalfPastFiveIsHighAtNoonInTheSouthAndSetsAboutHalfPastSix()
        {
            double Cross(double from, double to)
            {
                for (var h = from; h < to; h += 1 / 60.0)
                    if (Math.Sign(Sky.Sun(h).elevation) != Math.Sign(Sky.Sun(h + 1 / 60.0).elevation)) return h;
                return double.NaN;
            }
            var rise = Cross(3, 9); var set = Cross(15, 21);
            TestContext.WriteLine($"sunrise {rise:0.00} h, sunset {set:0.00} h, noon {Sky.Sun(12).elevation:0.0}° at {Sky.Sun(12).azimuth:0}°");
            Assert.That(rise, Is.InRange(5.0, 6.0));
            Assert.That(set, Is.InRange(18.0, 19.0));
            Assert.That(Sky.Sun(12).elevation, Is.EqualTo(90 - Sky.Latitude + Sky.Declination).Within(0.1));
            Assert.That(Sky.Sun(12).azimuth, Is.EqualTo(180).Within(1), "noon sun in the south");
            Assert.That(Sky.Sun(9).azimuth, Is.LessThan(180), "morning sun in the east");
            Assert.That(Sky.Sun(15).azimuth, Is.GreaterThan(180), "afternoon sun in the west");
            Assert.That(Sky.Sun(0).elevation, Is.LessThan(-20));
        }

        [Test]
        public void TheLookChangesSmoothlyMinuteByMinute()
        {
            foreach (var w in Weather.Kinds)
            {
                var prev = Sky.At(0, w);
                for (var m = 1; m <= 24 * 60; m++)
                {
                    var l = Sky.At(m / 60.0, w);
                    foreach (var (a, b, what) in new[] { (prev.Zenith, l.Zenith, "zenith"), (prev.Horizon, l.Horizon, "horizon"), (prev.AmbientSky, l.AmbientSky, "ambient"), (prev.Fog, l.Fog, "fog"), (prev.LightColour * prev.LightIntensity * 0.5f, l.LightColour * l.LightIntensity * 0.5f, "light") })
                        // dawn and dusk move fastest: 0.04 a game minute is 0.004 an update at the default clock
                        Assert.That(a.MaxDiff(b), Is.LessThan(0.04f), $"{w} {what} jumps at {m / 60.0:0.00} h");
                    Assert.That(Math.Abs(l.LightIntensity - prev.LightIntensity), Is.LessThan(0.05f), $"{w} intensity jumps at {m / 60.0:0.00} h");
                    // the light may turn (sun to moon) only while it is nearly off
                    var turn = l.LightX * prev.LightX + l.LightY * prev.LightY + l.LightZ * prev.LightZ;
                    if (turn < 0.999f) Assert.That(Math.Min(l.LightIntensity, prev.LightIntensity), Is.LessThan(0.15f), $"{w} light turns while bright at {m / 60.0:0.00} h");
                    prev = l;
                }
            }
        }

        [Test]
        public void TheNightIsBlueAndReadableTheDayIsLitAndAStormIsDarkerAndCloser()
        {
            var night = Sky.At(0, WeatherKind.Clear);
            var day = Sky.At(13, WeatherKind.Clear);
            var storm = Sky.At(13, WeatherKind.Storm);
            TestContext.WriteLine($"night ambient {night.AmbientSky} light {night.LightIntensity:0.00}; day ambient {day.AmbientSky} light {day.LightIntensity:0.00}; storm fog {storm.FogDensity:0.0000}");
            Assert.That(night.AmbientSky.Luma, Is.GreaterThan(0.03f), "the night is not black");
            Assert.That(night.AmbientSky.B, Is.GreaterThan(night.AmbientSky.R), "the night is blue");
            Assert.That(night.LightIntensity, Is.GreaterThan(0.2f), "the moon lights the ground");
            Assert.That(night.Stars, Is.GreaterThan(0.75f), "stars on a clear night");
            Assert.That(day.LightIntensity, Is.GreaterThan(2f));
            Assert.That(day.Stars, Is.EqualTo(0f));
            Assert.That(storm.LightIntensity, Is.LessThan(day.LightIntensity * 0.5f));
            Assert.That(storm.FogDensity, Is.GreaterThan(day.FogDensity * 5));
            Assert.That(Sky.At(13, WeatherKind.Rain).Rain, Is.EqualTo(1f));
            Assert.That(Sky.At(13, WeatherKind.Dust).Dust, Is.GreaterThan(1f));
        }

        /// <summary>The picture of a night is lighter than the night is for a guard: the player sees the ground, and a sneak through it is
        /// judged by the dark the sneaking was made for (0.12 of 1 away from lamps: unseen six metres off).</summary>
        [Test]
        public void ANightIsNoBrighterForAGuardThanInThePicture()
        {
            var night = Sky.At(23.5, WeatherKind.Clear);
            Assert.That(night.LightIntensity, Is.LessThan(0.5f), "the moon's, not the sun's (BootTests asks the same of the light itself)");
            Assert.That(night.EyeLight, Is.LessThanOrEqualTo(night.LightIntensity)); Assert.That(night.EyeSky, Is.LessThanOrEqualTo(night.AmbientSky.Luma), "what the player sees by is never less than what a guard does");
            Assert.That(Stealth.Light(night.EyeLight, false, night.EyeSky, 0), Is.EqualTo(0.12).Within(0.02), "dark enough to sneak");
            var noon = Sky.At(12, WeatherKind.Clear);
            Assert.That(noon.EyeLight, Is.EqualTo(noon.LightIntensity).Within(1e-4f)); Assert.That(noon.EyeSky, Is.EqualTo(noon.AmbientSky.Luma).Within(0.01f), "by day they are one");
        }

        private static Rgb Linear(float r, float g, float b) => Sky.Linear(new Rgb(r, g, b));

        /// <summary>What a phone shows of a linear colour, 0 to 255 a channel: the game's look (LookBuild: exposure +0.25, contrast 12 about mid grey in
        /// LogC, saturation 10) and the ACES curve URP draws on Vulkan. Dark tones fall by half in it and the darkest go to
        /// nothing: a night set by the picture without it, as all were before, was nearly black on a phone.</summary>
        private static (double r, double g, double b) Phone(Rgb light, double ar, double ag, double ab)
        {
            double Contrast(double v)
            {
                const double cut = 0.011361, a = 5.555556, b = 0.047996, c = 0.244161, d = 0.386036, e = 5.301883, f = 0.092819, mid = 0.4135884;
                v *= Math.Pow(2, 0.25);
                var l = ((v > cut ? c * Math.Log10(a * v + b) + d : e * v + f) - mid) * 1.12 + mid;
                return Math.Max(0, l > e * cut + f ? (Math.Pow(10, (l - d) / c) - b) / a : (l - f) / e);
            }
            double Curve(double v) => (v * (v + 0.0245786) - 0.000090537) / (v * (0.983729 * v + 0.4329510) + 0.238081);
            double Shown(double l) { l = Math.Clamp(l, 0, 1); return 255 * (l <= 0.0031308 ? l * 12.92 : 1.055 * Math.Pow(l, 1 / 2.4) - 0.055); }
            double r = Contrast(light.R * ar), g = Contrast(light.G * ag), b = Contrast(light.B * ab);
            var y = 0.2126729 * r + 0.7151522 * g + 0.072175 * b;
            r = Math.Max(0, y + (r - y) * 1.1); g = Math.Max(0, y + (g - y) * 1.1); b = Math.Max(0, y + (b - y) * 1.1);
            double x = Curve(0.59719 * r + 0.35458 * g + 0.04823 * b), k = Curve(0.07600 * r + 0.90834 * g + 0.01566 * b), z = Curve(0.02840 * r + 0.13383 * g + 0.83777 * b);
            return (Shown(1.60475 * x - 0.53108 * k - 0.07367 * z), Shown(-0.10208 * x + 1.10813 * k - 0.00605 * z), Shown(-0.00327 * x - 0.07276 * k + 1.07602 * z));
        }

        /// <summary>The ground on a phone (albedo .25 .22 .18, an ordinary earth): its brightness where the sun or the moon falls, and where only the sky does.</summary>
        private static (double lit, double shade) GroundOnAPhone(SkyLook l)
        {
            double Luma((double r, double g, double b) c) => 0.2126 * c.r + 0.7152 * c.g + 0.0722 * c.b;
            return (Luma(Phone(l.AmbientSky + l.LightColour * (l.LightIntensity * l.LightY), 0.25, 0.22, 0.18)), Luma(Phone(l.AmbientSky, 0.25, 0.22, 0.18)));
        }

        [Test]
        public void TheGroundReadsOnAPhoneAtEveryHourInEveryWeatherAndUnderground()
        {
            // the numbers are the phone's: a moonlit ground of the first night build came out at 28 24 34 on Vulkan, and nobody on it could be seen
            var dark = Phone(new Rgb(0, 0, 0), 1, 1, 1);
            Assert.That(dark.r + dark.g + dark.b, Is.LessThan(3), "black is black");
            var grey = Phone(new Rgb(0.18f, 0.18f, 0.18f), 1, 1, 1);
            Assert.That(grey.r, Is.EqualTo(grey.b).Within(1.5), "grey stays grey"); Assert.That(grey.g, Is.InRange(90, 125), "mid grey stays mid grey");
            foreach (var w in Weather.Kinds)
            {
                double least = 999, least2 = 999;
                for (var h = 0.0; h < 24; h += 0.5)
                {
                    var l = Sky.At(h, w); var (lit, shade) = GroundOnAPhone(l);
                    var rough = w == WeatherKind.Storm && Sky.Sun(h).elevation < 0;
                    Assert.That(lit, Is.GreaterThanOrEqualTo(rough ? 45 : 55), $"{w} at {h:0.0} h, in the light");
                    Assert.That(shade, Is.GreaterThanOrEqualTo(rough ? 20 : 25), $"{w} at {h:0.0} h, in shadow");
                    least = Math.Min(least, lit); least2 = Math.Min(least2, shade);
                }
                TestContext.WriteLine($"{w}: the ground on a phone never under {least:0} in the light, {least2:0} in shadow");
            }
            for (var lit = 0f; lit <= 1f; lit += 0.25f)
            {
                var (a, b) = GroundOnAPhone(Sky.Below(lit));
                TestContext.WriteLine($"underground, lit {lit:0.00}: {a:0}, {b:0} in shadow");
                Assert.That(a, Is.GreaterThanOrEqualTo(55), $"under the ground, lit {lit}"); Assert.That(b, Is.GreaterThanOrEqualTo(25), $"under the ground, lit {lit}, in shadow");
            }
            var night = Phone(Sky.At(0, WeatherKind.Clear).AmbientSky, 0.25, 0.22, 0.18);
            Assert.That(night.b, Is.GreaterThan(night.r * 1.3), "the night is blue");
        }

        /// <summary>A ruin's black boards are found one's way over at night: round the player the near light gives as much again as the moon does. By day
        /// there is none of it, and a lamp puts it out (the lamps are laid over the picture and would brighten it with everything else).</summary>
        [Test]
        public void DarkGroundReadsRoundThePlayerAtNight()
        {
            double Luma((double r, double g, double b) c) => 0.2126 * c.r + 0.7152 * c.g + 0.0722 * c.b;
            foreach (var w in Weather.Kinds)
            {
                var l = Sky.At(0, w); var wanted = Sky.NearWanted(l); Assert.That(wanted, Is.GreaterThan(0.9f), $"{w}, midnight");
                var near = Linear(0.90f, 0.93f, 1f) * (Sky.MoonLit * Sky.NearAdds * wanted);
                var without = Luma(Phone(l.AmbientSky + l.LightColour * (l.LightIntensity * l.LightY), 0.10, 0.085, 0.07));
                var with = Luma(Phone(l.AmbientSky + l.LightColour * (l.LightIntensity * l.LightY) + near, 0.10, 0.085, 0.07));
                TestContext.WriteLine($"{w}: black boards at midnight {without:0} without it, {with:0} with it");
                Assert.That(with, Is.GreaterThanOrEqualTo(40), $"{w}, black boards at midnight"); Assert.That(with, Is.LessThan(75), $"{w}: still a night");
                Assert.That(Sky.NearWanted(Sky.At(12, w)), Is.Zero, $"{w}, noon");
            }
            Assert.That(PlaceDress.Lamplit(6f, 1f, 0f, 0f), Is.EqualTo(1f), "under a lamp"); Assert.That(PlaceDress.Lamplit(6f, 1f, 14f, 0f), Is.Zero, "well away from it");
        }

        [Test]
        public void WeatherIsFixedByRegionAndDayRunsInSpellsAndFollowsTheClimate()
        {
            Assert.That(Weather.For("sallow", 12, 3), Is.EqualTo(Weather.For("sallow", 12, 3)));
            // (each playthrough has its own run of weather, the same through its saves; none named: the plain one)
            Assert.That(Weather.SeedOf(null, null), Is.Zero);
            Assert.That(Weather.SeedOf("Ash", "shadow"), Is.EqualTo(Weather.SeedOf("Ash", "shadow")).And.Not.EqualTo(Weather.SeedOf("Ash", "leader")));
            Assert.That(Enumerable.Range(1, 60).Any(d => Weather.For("sallow", d, Weather.SeedOf("Ash", "shadow")) != Weather.For("sallow", d, Weather.SeedOf("Ash", "leader"))), Is.True);
            var days = Enumerable.Range(1, 3000).Select(d => Weather.For("sallow", d)).ToList();
            var clear = days.Count(w => w == WeatherKind.Clear) / (double)days.Count;
            var same = Enumerable.Range(0, days.Count - 1).Count(i => days[i] == days[i + 1]) / (double)(days.Count - 1);
            TestContext.WriteLine($"sallow: clear {clear:0.00}, the next day the same {same:0.00}");
            Assert.That(clear, Is.InRange(0.42, 0.68), "most days in the Sallow are clear");
            Assert.That(same, Is.GreaterThan(0.5), "weather runs in spells");
            Assert.That(days, Has.None.EqualTo(WeatherKind.Snow), "no snow in the Sallow");
            Assert.That(Enumerable.Range(1, 3000).Select(d => Weather.For("teeth", d)), Has.Some.EqualTo(WeatherKind.Snow), "snow in the Teeth");
            Assert.That(Enumerable.Range(1, 3000).Select(d => Weather.For("northern_wet", d)).Count(w => w == WeatherKind.Rain), Is.GreaterThan(400), "the Wet is wet");
        }

        [Test]
        public void TwoLooksBlendHalfway()
        {
            var a = Sky.At(13, WeatherKind.Clear); var b = Sky.At(13, WeatherKind.Rain);
            var m = SkyLook.Lerp(a, b, 0.5f);
            Assert.That(m.FogDensity, Is.EqualTo((a.FogDensity + b.FogDensity) / 2).Within(1e-6f));
            Assert.That(m.Rain, Is.EqualTo(0.5f).Within(1e-6f));
            Assert.That(m.LightX * m.LightX + m.LightY * m.LightY + m.LightZ * m.LightZ, Is.EqualTo(1f).Within(1e-4f));
        }
    }
}
