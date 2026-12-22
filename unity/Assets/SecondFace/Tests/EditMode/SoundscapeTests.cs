using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Sound;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>What is heard where (B7): every place, hour, weather and mood has its sound, and the score leaves room for quiet.</summary>
    public class SoundscapeTests
    {
        private static SoundsDef D { get { ContentFixture.Db(); return Registry.Sounds; } }
        private static Ear At(string region, double hour = 12, string mood = "explore") => new() { Region = region, Hour = hour, Mood = mood, Weather = WeatherKind.Clear };

        [Test]
        public void EveryRegionAndSettlementAndIndoorPlaceHasItsOwn()
        {
            var d = D;
            Assert.That(d.Regions.Keys, Is.EquivalentTo(Registry.Regions.Keys));
            foreach (var s in Registry.Settlements.Values) Assert.That(d.Settlements.Keys, Does.Contain(s.Type), s.Id);
            foreach (var p in d.Places.Keys.Concat(d.Indoors.Keys)) Assert.That(Registry.Maps.Keys, Does.Contain(p));
            foreach (var r in d.Indoors.Values) Assert.That(d.Rooms.Keys, Does.Contain(r));
            foreach (var m in Registry.Maps.Values) Assert.That(d.Indoors.ContainsKey(m.Id), Is.EqualTo(m.Ambience?.Indoor == true), m.Id);
            foreach (WeatherKind w in Enum.GetValues(typeof(WeatherKind))) Assert.That(d.Weather.Keys, Does.Contain(w.ToString()));
            foreach (var layer in TerrainPaint.Palettes.Values.SelectMany(p => p).Distinct()) Assert.That(d.Steps.Keys, Does.Contain(layer), layer);
            foreach (var f in Registry.Maps.Values.SelectMany(m => m.Legend.Values).Select(t => t.Floor).Where(f => f != null && f != "empty").Distinct()) Assert.That(d.Steps.Keys, Does.Contain(f), f);
            foreach (var w in Registry.Items.Keys.Where(i => i.StartsWith("w_"))) Assert.That(d.Weapons.Keys, Does.Contain(w), w);
            foreach (var w in d.Weapons) Assert.That(w.Value.Shot != null ? w.Value.Reload : w.Value.Blow, Is.Not.Null, w.Key);
        }

        [Test]
        public void NothingAsksForAnUnknownKindOfRecording()
        {
            var kinds = new[] { "bed", "loop", "spot", "step", "mus", "sting", "ui", "shot", "hit", "reload", "door", "lock", "crate", "pickup", "coins", "cloth", "eat", "drink", "bandage", "pills",
                "page", "pen", "tool", "switch", "spark", "trap", "draw", "swing", "throw", "dry", "shell", "body", "explosion", "fire", "gas", "dog", "machine", "armour", "ricochet", "whizz" };
            foreach (var n in D.Names()) { Assert.That(n, Is.Not.Null.And.Not.Empty); Assert.That(kinds, Does.Contain(n.Split('_')[0]), n); }
            foreach (var set in new[] { D.Regions, D.Settlements, D.Places })
                foreach (var s in set.SelectMany(x => new[] { x.Value.Day, x.Value.Night }).Where(s => s != null))
                {
                    foreach (var b in s.Beds) { Assert.That((string)b[0], Does.StartWith("bed_")); Assert.That((double)b[1], Is.InRange(0.05, 1)); }
                    foreach (var b in s.Spots) { Assert.That((string)b[0], Does.StartWith("spot_").And.EndsWith("_")); Assert.That((double)b[1], Is.InRange(0.05, 4)); }
                    foreach (var m in s.Music) Assert.That(m, Does.StartWith("mus_"));
                }
        }

        [Test]
        public void SomethingIsAlwaysHeardAndItIsNeverMoreThanAPhoneCanPlay()
        {
            var d = D;
            var maps = Registry.Maps.Values.Where(m => m.Settlement != null || d.Indoors.ContainsKey(m.Id)).Select(m => (m.Id, m.Settlement)).Append((null, null)).ToList();
            foreach (var region in Registry.Regions.Keys)
                foreach (var (map, town) in maps)
                    foreach (WeatherKind w in Enum.GetValues(typeof(WeatherKind)))
                        for (var h = 0.0; h < 24; h += 1.5)
                            foreach (var inside in new[] { false, true })
                            {
                                var e = At(region, h); e.Map = map; e.Settlement = town; e.Weather = w; e.Force = 0.8; e.Inside = inside;
                                var mix = Soundscape.For(d, e);
                                Assert.That(mix.Beds.Count, Is.InRange(1, Soundscape.MostBeds), $"{region} {map} {h} {w} {inside}: {string.Join(",", mix.Beds.Keys)}");
                                Assert.That(mix.Beds.Values.All(g => g > 0 && g <= Soundscape.MostGain), Is.True);
                                Assert.That(mix.Music, Is.Not.Empty, $"{region} {map} {h}");
                            }
        }

        [Test]
        public void NightComesInWithTheDuskAndTheWeatherStaysOutside()
        {
            var d = D;
            Assert.That(Soundscape.DayShare(12), Is.EqualTo(1)); Assert.That(Soundscape.DayShare(0), Is.EqualTo(0));
            for (var h = 0.0; h < 24; h += 0.05) Assert.That(Math.Abs(Soundscape.DayShare(h) - Soundscape.DayShare(h + 0.05)), Is.LessThan(0.03));
            Assert.That(Soundscape.For(d, At("rail_corridor", 23)).Beds.Keys, Does.Contain("bed_insects_night"));
            Assert.That(Soundscape.For(d, At("rail_corridor", 12)).Beds.Keys, Does.Not.Contain("bed_insects_night"));
            var rain = At("northern_wet"); rain.Weather = WeatherKind.Rain; rain.Force = 0.3;
            Assert.That(Soundscape.For(d, rain).Beds.Keys, Does.Contain("bed_rain_light").And.Not.Contain("bed_rain_heavy"));
            rain.Force = 1; var outside = Soundscape.For(d, rain).Beds["bed_rain_heavy"];
            rain.Inside = true; var under = Soundscape.For(d, rain);
            Assert.That(under.Beds.Values.Max(), Is.LessThanOrEqualTo(0.6)); Assert.That(outside, Is.GreaterThan(0.4)); Assert.That(under.Dull, Is.Not.Null);
            Assert.That(under.Beds.Keys, Does.Not.Contain("bed_pines"));
            rain.Map = "cistern4";
            Assert.That(Soundscape.For(d, rain).Beds.Keys.Any(k => k.Contains("rain")), Is.False, "nobody hears rain underground");
            Assert.That(Soundscape.For(d, rain).Echo, Is.EqualTo("cave"));
        }

        [Test]
        public void TheScoreLeavesRoomForQuiet()
        {
            var d = D;
            var s = new Score(5, _ => 150);
            var heard = 0.0; var pieces = new List<string>(); string was = null;
            s.Want(new[] { "a", "b" }, false);
            for (var t = 0; t < 36000; t++) { s.Tick(0.1 * 10); if (s.Now != null) heard += 1; if (s.Now != was && s.Now != null) pieces.Add(s.Now); was = s.Now; }
            Assert.That(heard / 36000, Is.InRange(0.45, 0.75), "music about half the time out walking");
            for (var i = 1; i < pieces.Count; i++) Assert.That(pieces[i], Is.Not.EqualTo(pieces[i - 1]));
        }

        [Test]
        public void AFightCutsInAndTheRoadTakesUpWhereItLeftOff()
        {
            var s = new Score(3, _ => 200);
            s.Want(new[] { "road" }, false);
            while (s.Now == null) s.Tick(1);
            for (var i = 0; i < 50; i++) s.Tick(1);
            s.Want(new[] { "f1", "f2", "f3" }, true);
            Assert.That(s.Now, Does.StartWith("f")); Assert.That(s.Fade, Is.LessThan(1));
            var first = s.Now; var quiet = false;
            for (var i = 0; i < 201; i++) { s.Tick(1); quiet |= s.Now == null; }
            Assert.That(quiet, Is.False); Assert.That(s.Now, Is.Not.EqualTo(first), "a long fight has more than one piece");
            s.Want(new[] { "road" }, false);
            Assert.That(s.Now, Is.EqualTo("road")); Assert.That(s.At, Is.EqualTo(50).Within(1));
            s.Want(new[] { "f1" }, true);
            for (var i = 0; i < 300; i++) s.Tick(1);
            s.Want(new[] { "road" }, false);
            Assert.That(s.Now, Is.Null, "after a long one there is a breath first");
        }

        [Test]
        public void ANewCountryHasItsOwnMusicAndTheSamePieceIsNotCutForNothing()
        {
            var s = new Score(9, p => p == "missing" ? 0 : 100);
            s.Want(new[] { "a" }, false);
            while (s.Now == null) s.Tick(1);
            s.Want(new[] { "a", "b" }, false); Assert.That(s.Now, Is.EqualTo("a"), "it belongs here too");
            s.Want(new[] { "c", "missing" }, false); Assert.That(s.Now, Is.Null);
            for (var i = 0; i < 60 && s.Now == null; i++) s.Tick(1);
            Assert.That(s.Now, Is.EqualTo("c"));
            s.Want(new[] { "missing" }, true); Assert.That(s.Now, Is.Null, "a recording that is not there is silence, not an error");
        }

        [Test]
        public void PassingSoundsComeAsOftenAsTheyShouldAndNeverOnABeat()
        {
            var p = new Passing(7);
            var rate = new Dictionary<string, double> { ["crow"] = 2, ["owl"] = 0.5 };
            var at = new List<double>(); var n = 0;
            for (var t = 0.0; t < 36000; t += 0.25) foreach (var x in p.Tick(0.25, rate)) { if (x == "crow") at.Add(t); else n++; }
            Assert.That(at.Count / 600.0, Is.EqualTo(2).Within(0.35)); Assert.That(n / 600.0, Is.EqualTo(0.5).Within(0.15));
            var gaps = at.Zip(at.Skip(1), (a, b) => b - a).ToList();
            Assert.That(gaps.Min(), Is.GreaterThan(5)); Assert.That(gaps.Max(), Is.LessThan(95));
            Assert.That(gaps.Select(g => Math.Round(g)).Distinct().Count(), Is.GreaterThan(30));
            var takes = Enumerable.Range(0, 200).Select(_ => p.Take("crow", 3)).ToList();
            Assert.That(takes.Distinct().OrderBy(x => x), Is.EqualTo(new[] { 1, 2, 3 }));
            for (var i = 1; i < takes.Count; i++) Assert.That(takes[i], Is.Not.EqualTo(takes[i - 1]));
        }
    }
}
