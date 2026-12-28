using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Npc;
using SecondFace.Core.Scene;
using SecondFace.Core.State;

namespace SecondFace.Tests
{
    /// <summary>The background people of a place (P4.13 step 5): as many as the content asks, the same every time, each
    /// a person of their own with a trade, a name, talk and a routine that keeps them at their spot through their hours
    /// or about their area.</summary>
    public class ExtrasTests
    {
        [SetUp] public void Load() => ContentFixture.Db();

        [Test]
        public void EveryPlaceGetsTheExtrasItAsksFor()
        {
            var total = 0;
            foreach (var map in Registry.Maps.Values.Where(m => m.Extras != null))
            {
                var extras = Extras.Of(map);
                Assert.That(extras.Count, Is.EqualTo(map.Extras.Sum(e => e.Count)), map.Id);
                Assert.That(extras.Select(x => x.Def.Id).Distinct().Count(), Is.EqualTo(extras.Count), $"{map.Id}: ids unique");
                foreach (var x in extras)
                {
                    Assert.That(string.IsNullOrEmpty(x.Def.Name), Is.False, $"{x.Def.Id}: a name");
                    Assert.That(Outfits.Roles, Does.Contain(x.Def.Role), $"{x.Def.Id}: a trade the outfit rules know");
                    Assert.That(Registry.Dialogues.ContainsKey(x.Def.Dialogue), Is.True, $"{x.Def.Id}: talk ({x.Def.Dialogue})");
                    Assert.That(x.Def.Barks, Is.Not.Empty, $"{x.Def.Id}: barks");
                    Assert.That(Routine.Male(x.Def.Look), Is.EqualTo(x.Male), $"{x.Def.Id}: their sex reads back");
                    Assert.That(x.Spot != null || x.At != null || (map.Extras.All(e => e.Area == null && (e.Spots == null || e.Spots.Count == 0))), Is.True, $"{x.Def.Id}: somewhere to be");
                    if (x.Spot != null) Assert.That(map.Spots != null && map.Spots.ContainsKey(x.Spot), Is.True, $"{x.Def.Id}: spot {x.Spot} on {map.Id}");
                }
                total += extras.Count;
            }
            Assert.That(total, Is.GreaterThanOrEqualTo(200), "the content's extras, all of them");
        }

        /// <summary>Whoever is under sixteen stands in one of the library's children, and it has one girl and two boys (V175): no map has more of
        /// either at a time, its named children among them, so that no two are doubles and none is left without a body.</summary>
        [Test]
        public void APlaceHasNoMoreChildrenThanTheLibraryHasBodies()
        {
            var seen = 0; var wrong = new List<string>();
            try
            {
                foreach (var last in new[] { false, true })
                {
                    var g = States.NewGame("shale", 0, 0);
                    if (last) g.Flags["a3_open"] = true;   // (the last act brings some of them elsewhere)
                    Extras.Playing = () => g;
                    foreach (var map in Registry.Maps.Values)
                    {
                        // (a named one with conditions of their own counts as there: only what is ruled out by the act is not)
                        var named = (map.Npcs ?? new List<NpcPlacement>()).Where(p => p.Def != null && (last || p.If == null || !p.If.ToString().Contains("a3_open")))
                            .Select(p => p.Def).Distinct().Select(id => Registry.Npcs.TryGetValue(id, out var d) ? d : null).Where(d => d?.Look?.Age < 16).Select(d => (d.Id, Male: Routine.Male(d.Look)));
                        var crowd = map.Extras == null ? new List<Extras.Extra>() : Extras.Of(map);
                        var all = named.Concat(crowd.Where(x => x.Def.Look.Age < 16).Select(x => (x.Def.Id, x.Male))).ToList();
                        seen += all.Count;
                        if (all.Count(c => !c.Male) > 1 || all.Count(c => c.Male) > 2) wrong.Add($"{map.Id}{(last ? " in the last act" : "")}: {string.Join(", ", all.Select(c => c.Id + (c.Male ? " (boy)" : " (girl)")))}");
                    }
                }
            }
            finally { Extras.Playing = null; }
            Assert.That(seen, Is.GreaterThan(20), "the places' children, looked at");
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }

        [Test]
        public void TheSamePeopleEveryTime()
        {
            var shale = Registry.Maps["shale"];
            var a = Extras.Of(shale);
            var b = Extras.Of(shale);
            Assert.That(a.Select(x => x.Def.Name + x.Def.Role + x.Look.Stature), Is.EqualTo(b.Select(x => x.Def.Name + x.Def.Role + x.Look.Stature)));
            Assert.That(a.Select(x => x.Def.Name).Distinct().Count(), Is.GreaterThan(a.Count / 2), "names vary");
            // no two of a place's people share a name while their people's names last (P4.15b: three Lias in Shale)
            foreach (var map in Registry.Maps.Values.Where(m => m.Extras != null))
            {
                var x = Extras.Of(map);
                var repeats = x.GroupBy(e => e.Def.Name).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
                Assert.That(repeats.Count, Is.LessThanOrEqualTo(x.Count / 9), $"{map.Id}: names given twice: {string.Join(", ", repeats)}");
            }
            Assert.That(a.Select(e => e.Def.Name).Distinct().Count(), Is.EqualTo(a.Count), "Shale's people, each their own name");
            Assert.That(a.Count(x => x.Male), Is.GreaterThan(0));
            Assert.That(a.Count(x => !x.Male), Is.GreaterThan(0));
        }

        [Test]
        public void NoFaceInTheCrowdCarriesANamedPersonsName()
        {
            var cast = Extras.CastNames();
            Assert.That(cast, Is.Not.Empty, "the named people's first names");
            foreach (var map in Registry.Maps.Values.Where(m => m.Extras != null))
                foreach (var x in Extras.Of(map))
                    Assert.That(cast.Contains(x.Def.Name), Is.False, $"{x.Def.Id} on {map.Id} is called {x.Def.Name}, a named person's name");
        }

        [Test]
        public void TheirHoursKeepThemThereAndAwayAfter()
        {
            var map = Registry.Maps.Values.First(m => m.Extras != null && m.Extras.Any(e => e.Hours != null && e.Spots != null && e.Spots.Count > 0));
            var def = map.Extras.First(e => e.Hours != null && e.Spots != null && e.Spots.Count > 0);
            var x = Extras.Make(map, map.Extras.IndexOf(def), def).First();
            var mid = (def.Hours.From + (def.Hours.To > def.Hours.From ? def.Hours.To : def.Hours.To + 24)) / 2 % 24;
            var on = Routine.Now(x.Placement, x.Def, mid);
            Assert.That(on.Spot, Is.EqualTo(x.Spot));
            Assert.That(Routine.Hidden(on), Is.False);
            var off = Routine.Now(x.Placement, x.Def, (def.Hours.To + 0.5) % 24);
            Assert.That(off.Activity, Is.EqualTo("away"));
            Assert.That(Extras.SpotActivity("stall_0_work"), Is.EqualTo("work"));
            Assert.That(Extras.SpotActivity("deck_pair_a"), Is.EqualTo("trade"));
            Assert.That(Extras.SpotActivity("row_lean"), Is.EqualTo("idle"));
        }

        [Test]
        public void ThoseWhosePlaceHasChangedAreGoneAndTheRestAreWhoTheyWere()
        {
            var asked = Registry.Maps.Values.Where(m => m.Extras != null && m.Extras.Any(e => e.If != null)).ToList();
            Assert.That(asked.Select(m => m.Id), Is.SupersetOf(new[] { "md_docks", "ds_rigs", "hs_skirts", "hc_clinic" }));
            var g = States.NewGame("shale", 0, 0);
            try
            {
                foreach (var (id, flag, value, gone) in new[]
                         { ("md_docks", "dk_hulls", "cleared", 3), ("md_docks", "dk_hulls", "crewed", 0), ("ds_rigs", "ds_hamid", "left", 7), ("hs_skirts", "hs_shift", "won", 4), ("hs_skirts", "hs_shift", "revolt", 4), ("hc_clinic", "hc_clinic", "closed", 1) })
                {
                    var map = Registry.Maps[id];
                    Extras.Playing = null;
                    var all = Extras.Of(map);
                    Extras.Playing = () => g;
                    g.Flags.Remove(flag);
                    Assert.That(Extras.Of(map).Count, Is.EqualTo(all.Count), id + ": everybody, before");
                    g.Flags[flag] = value;
                    var after = Extras.Of(map);
                    Assert.That(all.Count - after.Count, Is.EqualTo(gone), $"{id}, {flag} {value}");
                    foreach (var x in after)
                    {
                        var was = all.Single(y => y.Def.Id == x.Def.Id);
                        Assert.That((x.Def.Name, x.Def.Dialogue, x.Male, x.Def.Look.Age), Is.EqualTo((was.Def.Name, was.Def.Dialogue, was.Male, was.Def.Look.Age)), x.Def.Id);
                    }
                    g.Flags.Remove(flag);
                }
            }
            finally { Extras.Playing = null; }
        }

        [Test]
        public void NeighboursSayTheirOwnWords()
        {
            // a place's own words go to one person each while they last, those for the trade before those for anyone; a place without any
            // has a trade's words for everywhere
            var own = new[] { "d_x_nowhere_settler_0", "d_x_nowhere_settler_1", "d_x_nowhere_any_0" };
            foreach (var id in own) Registry.Dialogues[id] = Registry.Dialogues["d_x_settler"];
            try
            {
                var taken = new System.Collections.Generic.HashSet<string>();
                Assert.That(Enumerable.Range(0, 3).Select(k => Extras.Talk("nowhere", "settler", taken, k)), Is.EqualTo(own));
                Assert.That(own, Does.Contain(Extras.Talk("nowhere", "settler", taken, 3)), "spent: said again, the place's still");
                Assert.That(Extras.Talk("nowhere", "guard", new System.Collections.Generic.HashSet<string>(), 0), Is.EqualTo("d_x_nowhere_any_0"));
                Assert.That(Extras.Talk("elsewhere", "guard", taken, 0), Is.EqualTo("d_x_guard"));
            }
            finally { foreach (var id in own) Registry.Dialogues.Remove(id); }
        }
    }
}
