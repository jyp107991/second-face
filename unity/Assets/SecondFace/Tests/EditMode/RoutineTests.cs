using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Npc;
using SecondFace.Core.Scene;
using SecondFace.Core.State;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>P6.2: the people's days: whose routine, the entry at an hour, out of sight when away or asleep, sex from
    /// the look, a body each by sex and age.</summary>
    public class RoutineTests
    {
        [SetUp] public void Load() => ContentFixture.Db();

        [Test]
        public void ShaleKeepsItsHours()
        {
            var map = Registry.Maps["shale"];
            var ada = map.Npcs.First(p => p.Def == "npc_sh_01");
            var def = Registry.Npcs["npc_sh_01"];
            Assert.That(Routine.Of(ada, def), Is.SameAs(def.Schedule), "the person's own routine when the placement has none");
            Assert.That(Routine.Now(ada, def, 7).Spot, Is.EqualTo("street_c"));
            Assert.That(Routine.Now(ada, def, 7).Activity, Is.EqualTo("patrol"));
            Assert.That(Routine.Now(ada, def, 12).Spot, Is.EqualTo("sheriff_desk"));
            Assert.That(Routine.Now(ada, def, 23).Activity, Is.EqualTo("sleep"));
            Assert.That(Routine.Hidden(Routine.Now(ada, def, 23)), Is.True, "asleep at home");
            Assert.That(Routine.Hidden(Routine.Now(ada, def, 12)), Is.False);
            Assert.That(Routine.Now(ada, def, 30).Spot, Is.EqualTo("street_c"), "hours past a day wrap");
            var pike = Registry.Npcs["npc_sh_04"];
            Assert.That(Routine.Now(map.Npcs.First(p => p.Def == "npc_sh_04"), pike, 23).Activity, Is.EqualTo("away"));
            // who sleeps is about again when their day begins, and nobody who is about is waited for
            Assert.That(Routine.Back(ada, def, 12), Is.Null);
            foreach (var p in map.Npcs)
                for (var h = 0.25; h < 24; h += 0.5)
                {
                    var d = Registry.Npcs[p.Def];
                    if (!(Routine.Back(p, d, h) is { } back)) continue;
                    Assert.That(Routine.Hidden(Routine.Now(p, d, h)), Is.True, $"{p.Def} at {h}");
                    Assert.That(Routine.Hidden(Routine.Now(p, d, back)), Is.False, $"{p.Def} at {h}: about at {back}");
                    var wait = (back - h + 24) % 24;
                    for (var g = 0.0; g < wait - 0.01; g += 0.25) Assert.That(Routine.Hidden(Routine.Now(p, d, h + g)), Is.True, $"{p.Def} at {h}: about before {back}");
                }
            Assert.That(Routine.Back(ada, def, 23), Is.Not.Null);
            // every spot the routine of one of Shale's own (always there) names is one of the map's spots; a visitor
            // (a placement with a condition) may name another map's, and stays where placed
            foreach (var p in map.Npcs.Where(p => p.If == null))
                foreach (var e in Routine.Of(p, Registry.Npcs[p.Def]) ?? new List<Core.Npc.ScheduleEntry>())
                    if (e.Spot != null) Assert.That(map.Spots.ContainsKey(e.Spot), Is.True, $"{p.Def}: {e.Spot}");
            // a tile in the place's own metres, as the plan has it
            var plan = PlacePlan.Build(map);
            Assert.That(PlacePlan.TileCentre(map, 12, 7), Is.EqualTo(plan.Centre(12, 7)));
        }

        /// <summary>What the player was given, its owner wears no longer (V180).</summary>
        [Test]
        public void WhatWasGivenAwayIsWornNoLonger()
        {
            var g = new GameState();
            Assert.That(Core.Npc.EyewearOf.Has("npc_kn_stranger", g), Is.True, "his until then"); Assert.That(Core.Npc.EyewearOf.Has("npc_nb_03", g), Is.True);
            g.Flags["c9_pack_given"] = true;
            Assert.That(Core.Npc.EyewearOf.Has("npc_kn_stranger", g), Is.False, "the player has it"); Assert.That(Core.Npc.EyewearOf.Has("npc_nb_03", g), Is.True, "hers for good");
            Assert.That(Core.Npc.EyewearOf.Has("nobody", g), Is.False); Assert.That(Core.Npc.EyewearOf.Has(null, g), Is.False);
        }

        /// <summary>Who is dead in the game being played keeps no hours, an unnamed one as a named one; and only they.</summary>
        [Test]
        public void TheDeadKeepNoHours()
        {
            var map = Registry.Maps.Values.First(m => m.Extras is { Count: > 0 } && m.Npcs is { Count: > 0 } && Extras.Of(m).Count > 1);
            var them = Extras.Of(map); var dead = them[0]; var other = them[1];
            var named = map.Npcs.First(p => Registry.Npcs.ContainsKey(p.Def));
            var g = new GameState();
            try
            {
                Extras.Playing = () => g;
                bool Gone(NpcPlacement p, NpcDef d) => Enumerable.Range(0, 24).All(h => Routine.Now(p, d, h)?.Activity == "away");
                Assert.That(Gone(dead.Placement, dead.Def), Is.False, "alive, they have their day");
                Deaths.Fell(g, dead.Def.Id, dead.Def.Id, map.Id); Deaths.Fell(g, named.Def, named.Id, map.Id);
                Assert.That(Gone(dead.Placement, dead.Def), Is.True, "an unnamed one killed is gone at every hour");
                Assert.That(Gone(named, Registry.Npcs[named.Def]), Is.True, "a named one as well");
                Assert.That(Gone(other.Placement, other.Def), Is.False, "nobody else is");
            }
            finally { Extras.Playing = null; }
        }

        /// <summary>Whoever a place opens a talk through is up for it at any hour while it can still open, at the post of their day's end; once it has been
        /// had they sleep as before (V155: a gate's sergeant slept in the booth while her words came up over the empty yard).</summary>
        [Test]
        public void NobodySleepsThroughATalkThePlaceOpens()
        {
            var slept = 0; var free = 0; var bad = new List<string>();
            try
            {
                foreach (var id in KeptUp.All.OrderBy(x => x, StringComparer.Ordinal))
                    foreach (var map in Registry.Maps.Values.Where(m => m.Npcs != null && m.Npcs.Any(p => p.Def == id)))
                    {
                        var p = map.Npcs.First(x => x.Def == id); var def = Registry.Npcs[id]; var g = new GameState();
                        Extras.Playing = null;
                        var beds = Enumerable.Range(0, 24).Where(h => Routine.Now(p, def, h)?.Activity == "sleep").ToList();
                        if (beds.Count == 0) continue;
                        Extras.Playing = () => g;
                        if (KeptUp.Is(id, g))
                        {
                            slept++;
                            foreach (var h in beds)
                            {
                                var e = Routine.Now(p, def, h);
                                if (Routine.Hidden(e)) bad.Add($"{id} on {map.Id}: out of sight at {h}");
                                else if (!Routine.Of(p, def).Contains(e)) bad.Add($"{id} on {map.Id}: an entry of nobody's day at {h}");
                                else if (!ReferenceEquals(e, Routine.Now(p, def, h))) bad.Add($"{id} on {map.Id}: another entry each time at {h}");
                            }
                        }
                        // every talk that opens but once has been had
                        foreach (var m in Registry.Maps.Values) foreach (var t in m.Triggers ?? new List<TriggerDef>()) g.Flags[$"trg.{m.Id}.{t.Id}"] = true;
                        if (KeptUp.Is(id, g)) continue;   // (one that opens again and again)
                        free++;
                        foreach (var h in beds) if (Routine.Now(p, def, h)?.Activity != "sleep") bad.Add($"{id} on {map.Id}: still up at {h} with nothing left to say");
                    }
            }
            finally { Extras.Playing = null; }
            Assert.That(bad, Is.Empty, string.Join("; ", bad));
            Assert.That(slept, Is.GreaterThan(0), "somebody a place speaks through at the very start would have slept");
            Assert.That(free, Is.GreaterThan(0), "somebody has said what they had to say");
        }

        /// <summary>Who fell in a fight lies there until nobody is looking: the player far off or elsewhere, and in a place where people live by
        /// the next morning (in sight only when the clock has jumped over it); at most twelve, the oldest out of sight going first.</summary>
        [Test]
        public void TheDeadLieUntilNobodyIsLooking()
        {
            const double day = 1440, evening = 3 * day + 20 * 60, morning = 4 * day + 6 * 60;
            bool Goes(double away = 10, bool elsewhere = false, bool seen = false, bool kept = false, double now = evening + 10, bool jumped = false) =>
                Deaths.Goes(away, elsewhere, seen, kept, evening, now, jumped);
            Assert.That(Goes(), Is.False, "near, out of sight"); Assert.That(Goes(away: 60), Is.False); Assert.That(Goes(now: evening + 9 * day), Is.False, "in the wild they lie for days");
            Assert.That(Goes(away: 61), Is.True, "far off"); Assert.That(Goes(elsewhere: true), Is.True, "in another place");
            Assert.That(Goes(away: 61, seen: true) || Goes(elsewhere: true, seen: true), Is.False, "never in sight");
            Assert.That(Deaths.Cleared(evening), Is.EqualTo(morning)); Assert.That(Deaths.Cleared(3 * day + 5 * 60), Is.EqualTo(3 * day + 6 * 60), "one of the small hours");
            Assert.That(Goes(kept: true, now: morning - 1), Is.False); Assert.That(Goes(kept: true, now: morning), Is.True, "a town clears its dead");
            Assert.That(Goes(kept: true, seen: true, now: morning + 60), Is.False, "not before the player's eyes"); Assert.That(Goes(kept: true, seen: true, now: morning + 60, jumped: true), Is.True, "over a night's rest");
            Assert.That(Deaths.TooMany(new bool[12]), Is.Empty);
            var seen = new bool[15]; seen[0] = seen[2] = true;
            Assert.That(Deaths.TooMany(seen), Is.EqualTo(new[] { 1, 3, 4 }), "the oldest out of sight first");
            Assert.That(Deaths.TooMany(Enumerable.Repeat(true, 15).ToArray()), Is.Empty, "none before the player's eyes");
        }

        /// <summary>Where four people or more stand against the player, one in four of them are up at any hour, and where the others sleep whoever
        /// comes in by the road comes to one who is up first (ruled 2026-12-22: two camps slept from ten to six to a man).</summary>
        [Test]
        public void ACampOfEnemiesKeepsAWatch()
        {
            static IEnumerable<string> Flags(JToken t) => t switch
            {
                JObject o => (o["flag"] is JValue { Value: string f } ? new[] { o["eq"] != null ? f + "=" + o["eq"] : f } : new string[0]).Concat(o.Properties().Where(p => p.Name != "not").SelectMany(p => Flags(p.Value))),
                JArray a => a.SelectMany(Flags), _ => new string[0],
            };
            var wrong = new List<string>(); var camps = 0; var watched = new HashSet<string>();
            foreach (var m in Registry.Maps.Values.Where(m => m.Npcs != null))
            {
                var people = m.Npcs.Where(p => Registry.Npcs.ContainsKey(p.Def)).Select(p => (Post: p, Def: Registry.Npcs[p.Def]))
                    .Concat(m.Extras != null ? Extras.Of(m).Select(x => (Post: x.Placement, x.Def)) : new (NpcPlacement, NpcDef)[0]).Where(x => x.Def.HostileIf != null).ToList();
                foreach (var flag in people.SelectMany(x => Flags(x.Def.HostileIf)).Distinct())
                {
                    var g = States.NewGame(m.Id, 1, 1); var eq = flag.IndexOf('=');
                    if (eq > 0) g.SetFlag(flag.Substring(0, eq), flag.Substring(eq + 1)); else g.SetFlag(flag, true);
                    // (each once, by the post they have when this alone has come about, else by their first)
                    var them = people.Where(x => Logic.Test(x.Def.HostileIf, g)).GroupBy(x => x.Def.Id)
                        .Select(t => t.OrderBy(x => x.Post.If == null || Logic.Test(x.Post.If, g) ? 0 : 1).First()).ToList();
                    if (them.Count < 4) continue;
                    camps++;
                    for (var hour = 0.0; hour < 24; hour += 0.5)
                    {
                        var now = them.Select(x => (x.Post, Entry: Routine.Now(x.Post, x.Def, hour)))
                            .Select(x => (Up: !Routine.Hidden(x.Entry), At: (x.Entry != null ? Schedule.TileOf(x.Entry, m.Spots) : null) ?? new Tile(x.Post.X, x.Post.Y))).ToList();
                        var up = now.Where(x => x.Up).ToList(); var down = now.Where(x => !x.Up).ToList();
                        if (up.Count * 4 < them.Count) { wrong.Add($"{m.Id} {flag} at {hour}: {up.Count} of {them.Count} up"); continue; }
                        if (down.Count == 0) continue;
                        foreach (var x in m.Exits ?? new List<ExitDef>())
                        {
                            double Off(Tile t) => Math.Max(Math.Max(x.X - t.X, t.X - x.X - (x.W ?? 1) + 1), 0) + Math.Max(Math.Max(x.Y - t.Y, t.Y - x.Y - (x.H ?? 1) + 1), 0);
                            if (up.Min(u => Off(u.At)) <= down.Min(d => Off(d.At))) watched.Add(m.Id + " " + x.Label);
                            else wrong.Add($"{m.Id} {flag} at {hour}: asleep nearer to '{x.Label}' than whoever is up");
                        }
                    }
                }
            }
            Assert.That(camps, Is.GreaterThan(15), "camps");
            Assert.That(watched.Count, Is.GreaterThan(5), "ways in where some sleep");
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
            // (the camp under the highway, whose tents are far from both its ways in: somebody walks at each)
            var o = Registry.Maps["overpass"];
            foreach (var x in o.Exits)
                for (var hour = 0; hour < 24; hour++)
                    Assert.That(o.Npcs.Where(p => p.If == null).Select(p => Routine.Now(p, Registry.Npcs[p.Def], hour)).Any(e => !Routine.Hidden(e) && Schedule.TileOf(e, o.Spots) is { } t
                        && Math.Abs(t.X - Math.Clamp(t.X, x.X, x.X + (x.W ?? 1) - 1)) + Math.Abs(t.Y - Math.Clamp(t.Y, x.Y, x.Y + (x.H ?? 1) - 1)) <= 15), Is.True, $"{x.Label} at {hour}:00");
        }

        [Test]
        public void WhoeverTheContentStagesStaysWhereItPutsThem()
        {
            // an empty list of hours is not none: it says "here at every hour" (102 people of the story's scenes went home at night, or
            // off to their everyday spots, because it was read as none)
            var staged = 0;
            foreach (var map in Registry.Maps.Values)
                foreach (var p in map.Npcs ?? new())
                {
                    if (p.Schedule == null || p.Schedule.Count > 0) continue;
                    if (Registry.Npcs.TryGetValue(p.Def, out var def) && def.Schedule is { Count: > 0 }) staged++;
                    for (var h = 0; h < 24; h++) Assert.That(Routine.Now(p, def, h), Is.Null, $"{map.Id}: {p.Id ?? p.Def} at {h}:00");
                }
            Assert.That(staged, Is.GreaterThan(50));
        }

        [Test]
        public void EachPersonWearsABodyOfTheirSexAndNearestAge()
        {
            Assert.That(Routine.Male(Registry.Npcs["npc_sh_01"].Look), Is.False, "the sheriff, narrow");
            Assert.That(Routine.Male(Registry.Npcs["npc_sh_04"].Look), Is.True, "the factor, broad");
            Assert.That(Routine.Male(Registry.Npcs["npc_sh_20"].Look), Is.True, "a beard says a man, whatever the frame");
            var bodies = new List<CastBody>
            {
                new() { Id = "f30", Male = false, Age = 30 }, new() { Id = "f50", Male = false, Age = 50 },
                new() { Id = "m25", Male = true, Age = 25 }, new() { Id = "m60", Male = true, Age = 60 },
            };
            var people = new List<(string, bool, double, string)> { ("a", false, 48, "guard"), ("b", false, 47, "trader"), ("c", true, 70, "elder"), ("d", true, 66, "elder"), ("e", false, 20, "") };
            var got = Routine.Assign(people, bodies);
            Assert.That(got["a"], Is.EqualTo("f50"), "nearest age");
            Assert.That(got["b"], Is.EqualTo("f30"), "the nearest one left");
            Assert.That(got["c"], Is.EqualTo("m60"));
            Assert.That(got["d"], Is.EqualTo("m25"), "the one left of that sex");
            Assert.That(got["e"], Is.EqualTo("f30"), "then again, the nearest age");
        }
    }
}
