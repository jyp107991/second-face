using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SecondFace.Core;
using SecondFace.Core.Combat;

namespace SecondFace.Tests
{
    /// <summary>TEMP (branch wip/fists-balance; never to land): what the men's punch struck from 1.22 m, where it was 0.80 m, does to who wins. The same
    /// fights by the same seeds with either reach. It always fails, with the figures.</summary>
    public class FistReachTests
    {
        [SetUp] public void Load() { ContentFixture.Db(); Arena.Kit(); }
        [TearDown] public void Clean() => Arena.Forget("w_smoke_t", "w_flash_t");

        private static string Fight(uint seed, string field, string foes)
        {
            Arena.Context = $"{field} fists {foes ?? "fists"} {seed}";
            var us = new List<BattleUnit>();
            for (var i = 0; i < 3; i++) { us.Add(Arena.Unit($"p{i}", 12.5, 10.5 + 4 * i, false, null, skill: 60)); us.Add(Arena.Unit($"h{i}", 26.5, 10.5 + 4 * i, true, foes, skill: 60)); }
            us[0].C.IsPlayer = true;
            var b = Arena.New(Arena.Field(field), seed);
            b.Start(us);
            return Arena.Play(b, 40, null, false).Outcome;
        }

        private static void Compare(string foes)
        {
            var reach = (Dictionary<string, (double Man, double Woman)>)typeof(Battle).GetField("BlowReach", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            var now = reach["fists"]; var won = new int[2]; var lost = new int[2]; var changed = 0; var n = 0; var clock = Stopwatch.StartNew();
            try
            {
                for (uint seed = 1; seed <= 2000 && clock.Elapsed.TotalMinutes < 4; seed++, n++)
                {
                    var r = new string[2];
                    for (var k = 0; k < 2; k++)
                    {
                        reach["fists"] = k == 0 ? (0.76, now.Woman) : now;
                        r[k] = Fight(seed, seed % 2 == 0 ? "open" : "cover", foes);
                        if (r[k] == "victory") won[k]++; else if (r[k] == "defeat") lost[k]++;
                    }
                    if (r[0] != r[1]) changed++;
                }
            }
            finally { reach["fists"] = now; }
            double Share(int k) => 100.0 * won[k] / System.Math.Max(1, won[k] + lost[k]);
            Assert.Fail($"MEASURED fists against {foes ?? "fists"}: {n} fights an arm; at 0.76 m won {won[0]} lost {lost[0]} = {Share(0):0.0} %; at {now.Man:0.00} m won {won[1]} lost {lost[1]} = {Share(1):0.0} %; {changed} ended another way");
        }

        [Test] public void AgainstFists() => Compare(null);
        [Test] public void AgainstAKnife() => Compare("w_shiv");
        [Test] public void AgainstAMachete() => Compare("w_machete");
    }
}
