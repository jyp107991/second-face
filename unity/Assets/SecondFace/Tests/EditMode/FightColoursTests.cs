using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Combat;
using SecondFace.Core.Save;

namespace SecondFace.Tests
{
    /// <summary>The clearer set of the fight's colours stays told apart by eyes that confuse colours: each pair measured (OKLab
    /// distance, a hundred for black against white) as people without red, green or blue cones see it (Machado, Oliveira and
    /// Fernandes 2009, severity 1), and the theme's rules carry the same values as the marks on the ground.</summary>
    public class FightColoursTests
    {
        private static readonly Dictionary<string, double[]> Eyes = new()
        {
            ["all cones"] = new double[] { 1, 0, 0, 0, 1, 0, 0, 0, 1 },
            ["no red"] = new[] { 0.152286, 1.052583, -0.204868, 0.114503, 0.786281, 0.099216, -0.003882, -0.048116, 1.051998 },
            ["no green"] = new[] { 0.367322, 0.860646, -0.227968, 0.280085, 0.672501, 0.047413, -0.011820, 0.042940, 0.968881 },
            ["no blue"] = new[] { 1.255528, -0.076749, -0.178779, -0.078411, 0.930809, 0.147602, 0.004733, 0.691367, 0.303900 },
        };

        private static double[] Seen(int rgb, double[] m)
        {
            double Lin(int v) { var c = v / 255.0; return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4); }
            var c0 = new[] { Lin(rgb >> 16 & 255), Lin(rgb >> 8 & 255), Lin(rgb & 255) };
            var c = Enumerable.Range(0, 3).Select(i => Math.Clamp(m[i * 3] * c0[0] + m[i * 3 + 1] * c0[1] + m[i * 3 + 2] * c0[2], 0, 1)).ToArray();
            var l = Math.Cbrt(0.4122214708 * c[0] + 0.5363325363 * c[1] + 0.0514459929 * c[2]);
            var a = Math.Cbrt(0.2119034982 * c[0] + 0.6806995451 * c[1] + 0.1073969566 * c[2]);
            var b = Math.Cbrt(0.0883024619 * c[0] + 0.2817188376 * c[1] + 0.6299787005 * c[2]);
            return new[] { 0.2104542553 * l + 0.7936177850 * a - 0.0040720468 * b, 1.9779984951 * l - 2.4285922050 * a + 0.4505937099 * b, 0.0259040371 * l + 0.7827717662 * a - 0.8086757660 * b };
        }

        private static double Apart(int a, int b, double[] eye)
        {
            var x = Seen(a, eye); var y = Seen(b, eye);
            return 100 * Math.Sqrt(Enumerable.Range(0, 3).Sum(i => (x[i] - y[i]) * (x[i] - y[i])));
        }

        [Test]
        public void TheClearerColoursAreToldApartByEveryEye()
        {
            var worst = new Dictionary<bool, double> { [false] = 100, [true] = 100 }; var close = new List<string>();
            foreach (var clear in new[] { false, true })
                foreach (var (what, a, b) in FightColours.Of(clear).Pairs())
                    foreach (var (eye, m) in Eyes)
                    {
                        var d = Apart(a, b, m);
                        worst[clear] = Math.Min(worst[clear], d);
                        if (clear && d < 14) close.Add($"{what}, {eye}: {d:0.0}");
                    }
            TestContext.Out.WriteLine($"the closest pair: usual {worst[false]:0.0}, clearer {worst[true]:0.0}");
            Assert.That(close, Is.Empty, string.Join("; ", close));
            Assert.That(worst[true], Is.GreaterThan(worst[false]));
        }

        [Test]
        public void TheThemeCarriesTheSameColours()
        {
            var css = File.ReadAllText(Path.Combine(ContentFixture.ContentDir(), "..", "..", "SecondFace", "UI", "Theme", "Theme.uss"));
            var missing = new List<string>();
            foreach (var clear in new[] { false, true })
            {
                var c = FightColours.Of(clear); var at = clear ? ".sf-clear " : "";
                void Has(string rule, string prop, int rgb)
                {
                    var line = $"{at}{rule} {{ {prop}: #{rgb:X6}";
                    if (!css.Contains("\n" + line)) missing.Add(line);
                }
                Has(".sf-hud__fill", clear ? "background-color" : "height: 100%; border-radius: 4px; background-color", c.Own);
                Has(".sf-hud__fill--low", "background-color", c.OwnLow);
                Has(".sf-hud__fill--critical", "background-color", c.OwnCritical);
                Has(".sf-combat__float--hostile .sf-hud__fill", "background-color", c.Foe);
                Has(".sf-combat__float--hostile .sf-hud__fill--critical", "background-color", c.FoeCritical);
                Has(".sf-combat__mark--cover", "color", c.Cover); Has(".sf-combat__mark--flank", "color", c.Flank); Has(".sf-combat__mark--eye", "color", c.Eye);
                Has(".sf-combat__num--hit", "color", c.Hit); Has(".sf-combat__num--crit", "color", c.Crit); Has(".sf-combat__num--heal", "color", c.Heal);
                Has(".sf-combat__reason--plus .sf-combat__reason-value", "color", c.Plus); Has(".sf-combat__reason--minus .sf-combat__reason-value", "color", c.Minus);
            }
            Assert.That(missing, Is.Empty, string.Join("; ", missing));
        }

        [Test]
        public void TheSettingIsKept()
        {
            Assert.That(new Settings().ClearColours, Is.False);
            Assert.That(Settings.Parse(new Settings { ClearColours = true }.ToJson()).ClearColours, Is.True);
        }
    }
}
