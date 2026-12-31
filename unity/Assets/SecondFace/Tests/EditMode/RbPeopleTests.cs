using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Npc;

namespace SecondFace.Tests
{
    /// <summary>The Rocketbox people's choice and dyes (L3, the wardrobe rule): office and hospital wear never stand for a
    /// trade they are not, and a person's top and legs never take one colour (head to foot in one dye reads as a suit).</summary>
    public class RbPeopleTests
    {
        [SetUp] public void Load() => ContentFixture.Db();

        private static readonly string[] Trades = { "settler", "labourer", "trader", "drifter", "raider", "guard", "nomad", "tech", "street", "fisher", "pilgrim" };

        [Test]
        public void TradesAreDressedForTheirTrade()
        {
            foreach (var role in Trades)
                foreach (var male in new[] { false, true })
                    for (var i = 0; i < 60; i++)
                    {
                        var p = RbPeople.Pick($"npc_t_{role}_{i}", male, 22 + i % 40, role, i % 3 == 0 ? "west_african" : i % 3 == 1 ? "north_european" : "east_asian");
                        Assert.That(p, Is.Not.Null);
                        Assert.That(p.Style, Is.Not.EqualTo("formal").And.Not.EqualTo("medic"), $"{role} {(male ? "man" : "woman")} {i} as {p.Id}");
                        if (RbPeople.All.Any(q => q.Male == male && q.Roles.Contains(role)))
                            Assert.That(p.Roles, Does.Contain(role), $"{role} {(male ? "man" : "woman")} {i} as {p.Id} ({p.Style})");
                    }
        }

        [Test]
        public void TopAndLegsAreTwoGarments()
        {
            foreach (var role in Trades)
                for (var i = 0; i < 80; i++)
                {
                    var id = $"npc_d_{role}_{i}";
                    var p = RbPeople.Pick(id, i % 2 == 0, 30, role, "mediterranean");
                    var d = RbPeople.DyesFor(p, id, role, null);
                    Assert.That(RbPeople.Apart(d.Top, d.Legs), Is.True, $"{id} as {p.Id}: top {d.Top:x6} legs {d.Legs:x6}");
                }
        }

        [Test]
        public void APlayerIsSomeoneOfTheirOwnSexAndPeople()
        {
            foreach (var male in new[] { false, true })
                foreach (var people in new[] { "west_african", "north_european", "east_asian", "south_asian" })
                {
                    var c = RbPeople.PlayerChoices(male, people);
                    Assert.That(c, Is.Not.Empty, $"{(male ? "men" : "women")} of {people}");
                    Assert.That(c.All(p => p.Male == male && p.Face), Is.True);
                    Assert.That(c.Where(p => p.Style == "formal" || p.Style == "medic").All(p => p.People == Bodies.People(people)), Is.True, "office wear only for a people with nobody else");
                }
            var w = RbPeople.PlayerChoices(false, "west_african");
            Assert.That(w[0].People, Is.EqualTo("west_african"), "their own people first: " + w[0].Id);
        }

        /// <summary>Whatever people and body the player chooses, the faces offered are of that people or of one near it in looks, and
        /// photographed so: nobody of the peoples of Asia or Africa has light eyes (the one who was filed wrongly did).</summary>
        [Test]
        public void ThePlayerIsOfferedOnlyFacesNearTheirPeople()
        {
            var far = new Dictionary<string, string[]>
            {
                ["east_asian"] = new[] { "north_european", "mediterranean", "west_african", "south_asian" },
                ["southeast_asian"] = new[] { "north_european", "mediterranean", "west_african" },
                ["west_african"] = new[] { "north_european", "mediterranean", "east_asian", "southeast_asian" },
                ["east_african"] = new[] { "north_european", "mediterranean", "east_asian", "southeast_asian" },
                ["south_asian"] = new[] { "north_european", "east_asian", "west_african" },
                ["latin_american"] = new[] { "north_european", "east_asian", "west_african" },
                ["indigenous_american"] = new[] { "north_european", "west_african" },
                ["mediterranean"] = new[] { "north_european", "east_asian", "west_african" },
                ["north_european"] = new[] { "east_asian", "west_african", "south_asian" },
            };
            foreach (var (id, _) in Bodies.Clusters)
                foreach (var male in new[] { false, true })
                {
                    var c = PlayerPeople.Of(male, id);
                    var who = $"{(male ? "men" : "women")} of {id}: {string.Join(" ", c.Select(p => p.Id))}";
                    Assert.That(c, Is.Not.Empty, who);
                    Assert.That(c.All(p => p.Male == male && p.Face), Is.True, who);
                    Assert.That(c.Select(p => p.Id), Is.Unique, who);
                    Assert.That(c.Any(p => far[id].Contains(p.People)), Is.False, who);
                    if (RbPeople.All.Any(p => p.Male == male && p.Face && p.People == id)) Assert.That(c[0].People, Is.EqualTo(id), "their own first: " + who);
                }
            Assert.That(RbPeople.Of("Female_Adult_12").People, Is.EqualTo("north_european"), "blue eyes, red-brown hair");
        }

        [Test]
        public void WhoeverIsOlderThanTheirFaceIsDrawnOlderAndNobodyElse()
        {
            var face = RbPeople.All.First(p => p.Age == 30);
            foreach (var (age, years) in new (double?, int)[] { (null, 0), (17, 0), (30, 0), (35, 0), (36, 6), (64, 34), (81.4, 51) }) Assert.That(Ageing.YearsOn(age, face), Is.EqualTo(years), $"{age}");
            Assert.That(Ageing.YearsOn(64, null), Is.EqualTo(0));
            // everybody the content names ends no more than a few years from the age they are
            foreach (var d in Registry.Npcs.Values.Where(d => d.Look?.Age is >= 16))
            {
                var p = RbPeople.Named(d, Routine.Male(d.Look));
                if (p != null) Assert.That(p.Age + Ageing.YearsOn(d.Look.Age, p), Is.GreaterThanOrEqualTo(d.Look.Age.Value - Ageing.Least), d.Id);
            }
        }

        /// <summary>Whom their own talk calls "she" is drawn as a woman, and whom it calls "he" as a man. (The game takes the sex from the build the
        /// content gives, broad or narrow, and thirty-seven people were built against their own words. Seen on a stretch's pictures, 2026-12-27.) Read from "... " she says, in the words of whoever speaks:
        /// two at least, and three times those of the other kind (somebody else in the scene may say a thing too). Three are machines and have none.</summary>
        [Test]
        public void EverybodyIsOfTheSexTheirOwnTalkGivesThem()
        {
            var said = new Regex("[\"\u201d]\\s+(she|he)\\s+(says|said|asks|adds|tells|calls|sighs|grins|shrugs|nods|waits|looks)\\b", RegexOptions.IgnoreCase);
            var words = new Dictionary<string, (int She, int He)>();
            foreach (var tree in Registry.Dialogues.Values)
                foreach (var node in tree.Nodes.Values)
                {
                    var who = node.Speaker ?? tree.Owner;
                    if (who == null || !Registry.Npcs.ContainsKey(who)) continue;
                    foreach (var text in new[] { node.Text, node.Again }.Where(x => x != null).SelectMany(x => x is JContainer c ? c.DescendantsAndSelf() : new[] { x }).OfType<JValue>())
                        foreach (Match m in said.Matches(text.ToString()))
                        {
                            words.TryGetValue(who, out var n);
                            words[who] = m.Groups[1].Value.ToLowerInvariant() == "she" ? (n.She + 1, n.He) : (n.She, n.He + 1);
                        }
                }
            var wrong = words.Where(w => !Machines.Is(w.Key)).Where(w =>
            {
                var male = Routine.Male(Registry.Npcs[w.Key].Look); var (with, against) = male ? (w.Value.He, w.Value.She) : (w.Value.She, w.Value.He);
                return against >= 2 && with * 3 <= against;
            }).Select(w => $"{w.Key} ({w.Value.She} she, {w.Value.He} he)").ToList();
            Assert.That(words.Count, Is.GreaterThan(300), "people whose talk says which they are");
            Assert.That(wrong, Is.Empty, "drawn as the other sex: " + string.Join("; ", wrong));
        }

        /// <summary>The cast's table (tools/unity/people/cast_faces.py) has everybody grown who stands in a place, each with a body there is, of their
        /// own sex, and no two of one place are the same person (nor two companions: the tool's own --check). (Drawn a place at a time, three pairs of the
        /// first hour's people had one face, and the companions fifty doubles; played 2026-12-26.)</summary>
        [Test]
        public void NobodyMeetsTheirDoubleWhereTheyStand()
        {
            var none = new List<string>();
            var twins = new Dictionary<string, string>();   // (two people, however many places they share: the tool counts them so)
            foreach (var map in Registry.Maps.Values.Where(m => m.Npcs != null))
            {
                var by = new Dictionary<string, string>(); var faces = new Dictionary<string, string>();
                foreach (var id in map.Npcs.Where(p => p.Def != null && Registry.Npcs.ContainsKey(p.Def)).Select(p => p.Def).Distinct())
                {
                    var d = Registry.Npcs[id];
                    if ((d.Look?.Age ?? 35.0) < 16) continue;
                    if (!RbCastData.Face.TryGetValue(id, out var face) || RbPeople.Of(face) is not { } body || body.Male != Routine.Male(d.Look)) { none.Add(id); continue; }
                    Assert.That(RbPeople.Named(d, Routine.Male(d.Look)).Id, Is.EqualTo(face), id);
                    if (Machines.Is(id)) continue;   // (no face of theirs is seen)
                    if (by.TryGetValue(face, out var other)) Assert.Fail($"{id} and {other} of {map.Id} are both {face}");
                    by[face] = id;
                    // (nor two bodies with one face: the library's 79 have 53)
                    if (faces.TryGetValue(RbCastData.FaceOf(face), out other)) twins[string.CompareOrdinal(id, other) < 0 ? id + " " + other : other + " " + id] = $"{id} and {other} of {map.Id}"; else faces[RbCastData.FaceOf(face)] = id;
                }
            }
            // (twenty women stand in one place, and the library has nineteen women's faces)
            Assert.That(twins.Count, Is.LessThanOrEqualTo(2), "one face in one place: " + string.Join("; ", twins.Values));
            foreach (var e in Registry.RoadEncounters.Values.Where(e => e.Npcs != null))
                none.AddRange(e.Npcs.Select(n => n.Def).Where(n => n != null && Registry.Npcs.TryGetValue(n, out var d) && (d.Look?.Age ?? 35.0) >= 16 && !RbCastData.Face.ContainsKey(n)));
            Assert.That(none, Is.Empty, "no face in the table for them (run tools/unity/people/cast_faces.py)");
        }

        /// <summary>The machines of the cast stand in the one body their plating is made for, whatever the content says of their build (V125).</summary>
        [Test]
        public void EveryMachineStandsInTheBodyItsPlatingIsMadeFor()
        {
            Assert.That(RbPeople.Of(Machines.Body), Is.Not.Null);
            foreach (var (id, make) in Machines.All)
            {
                Assert.That(Registry.Npcs.TryGetValue(id, out var d), Is.True, id);
                Assert.That(RbPeople.Named(d, Routine.Male(d.Look))?.Id, Is.EqualTo(Machines.Body), id);
                Assert.That(make.Wear, Is.InRange(0.0, 1.0), id); Assert.That(make.Grime, Is.InRange(0.0, 1.0), id);
            }
        }

        /// <summary>No jacket over a child's own heavy sweatshirt (it held the arms out), and something over it all the same.</summary>
        [Test]
        public void NoJacketGoesOverAHeavySweatshirt()
        {
            var jackets = 0;
            foreach (var p in RbPeople.Children)
                for (var k = 0; k < 200; k++)
                {
                    var on = RbPeople.DyesFor(p, $"child_{k}", p.Roles[k % p.Roles.Length], null).Layers;
                    Assert.That(on.Contains("gaiter") || on.Contains("cape") || on.Contains("bomber"), Is.True, $"{p.Id} {k}: something over their own top");
                    if (p.Id == "Male_Child_01") Assert.That(on, Does.Not.Contain("bomber"), $"{p.Id} {k}"); else if (on.Contains("bomber")) jackets++;
                }
            Assert.That(jackets, Is.GreaterThan(40), "the others wear theirs");
        }

        /// <summary>Whoever is written under sixteen stands in one of the library's children, of their own sex, no two of a place in the same one, and
        /// nobody grown does (V175: they stood on the old modelled bodies); over their own clothes no webbing and no plates.</summary>
        [Test]
        public void AChildStandsInAChildsBody()
        {
            var children = RbPeople.Children.Select(p => p.Id).ToHashSet();
            Assert.That(children.Count, Is.EqualTo(3));
            Assert.That(RbPeople.All.Any(p => children.Contains(p.Id)), Is.False, "the children are a list of their own");
            var young = Registry.Npcs.Values.Where(d => d.Look?.Age is < RbPeople.Grown).ToList();
            Assert.That(young.Count, Is.GreaterThan(10), "the named children");
            foreach (var d in young)
            {
                var p = RbPeople.Named(d, Routine.Male(d.Look));
                Assert.That(p, Is.Not.Null, d.Id);
                Assert.That(children, Does.Contain(p.Id), d.Id);
                Assert.That(p.Male, Is.EqualTo(Routine.Male(d.Look)), d.Id);
                Assert.That(Ageing.YearsOn(d.Look.Age, p), Is.EqualTo(0), d.Id);
                var on = RbPeople.DyesFor(p, d.Id, d.Role, null).Layers;
                Assert.That(on, Does.Contain("boots"), d.Id);
                Assert.That(on.Intersect(new[] { "vest", "straps", "shins" }), Is.Empty, d.Id);
                Assert.That(on.Intersect(new[] { "bomber", "cape", "gaiter" }), Is.Not.Empty, d.Id);
            }
            foreach (var map in Registry.Maps.Values.Where(m => m.Npcs != null))
            {
                var here = map.Npcs.Select(n => n.Def).Where(id => id != null).Distinct().Select(id => young.Find(d => d.Id == id)).Where(d => d != null).Select(d => RbPeople.Named(d, Routine.Male(d.Look)).Id).ToList();
                Assert.That(here.Distinct().Count(), Is.EqualTo(here.Count), map.Id);
            }
            foreach (var male in new[] { false, true })
                for (var i = 0; i < 40; i++)
                {
                    Assert.That(children, Does.Not.Contain(RbPeople.Pick($"npc_t_grown_{i}", male, 16 + i, "settler", "north_european").Id));
                    Assert.That(children, Does.Contain(RbPeople.Pick($"npc_t_young_{i}", male, 5 + i % 11, "street", i % 2 == 0 ? "west_african" : "mediterranean").Id));
                }
        }

        /// <summary>The bodies made for the story's own people (tools/unity/people/data/principals.json): whoever one is made for stands in it and nobody else, dressed as is
        /// written of them; the rest go to at most five of the cast; and no stranger and no player is ever offered one. (Owner, 2026-12-29: "the important characters you mention must
        /// have unique faces and designs".)</summary>
        [Test]
        public void AFaceMadeForOneOfTheStoryIsNobodyElses()
        {
            var own = RbPeople.Principals.Select(p => p.Id).ToHashSet();
            Assert.That(own.Count, Is.GreaterThanOrEqualTo(36)); Assert.That(own.Count, Is.EqualTo(RbPeople.Principals.Count));
            Assert.That(RbPeople.All.Any(p => own.Contains(p.Id)), Is.False, "a list of their own");
            Assert.That(own.Where(id => RbPeople.Of(id) == null || !Core.World.Sitting.Knows(id)), Is.Empty, "known, and seated at a depth of their own");
            var whose = new[]
            {
                "npc_hs_01", "npc_rd_03", "npc_dr_02", "npc_wh_02", "npc_tm_02", "npc_rc_18", "npc_md_01", "npc_c9_03", "npc_sq_15", "npc_nb_03",
                "npc_ds_11", "npc_nb_06", "npc_sh_08", "npc_ds_13", "npc_md_12", "npc_rd_02", "npc_kn_factor", "npc_cr_01", "npc_hc_02", "npc_nb_01",
                "npc_a3_u1", "npc_of_02", "npc_kn_dace", "npc_sh_17", "npc_of_03", "npc_cr_03", "npc_rc_10", "npc_st_03", "npc_th_02", "npc_rd_01",
                "npc_sh_04", "npc_hc_01",
            };
            var faces = new HashSet<string>();
            foreach (var id in whose)
            {
                var d = Registry.Npcs[id]; var p = RbPeople.Named(d, Routine.Male(d.Look));
                Assert.That(own, Does.Contain(p.Id), id); Assert.That(p.Male, Is.EqualTo(Routine.Male(d.Look)), id);
                Assert.That(faces.Add(RbCastData.FaceOf(p.Id)), Is.True, id);
                Assert.That(RbCastData.Face.Where(f => f.Value == p.Id).Select(f => f.Key), Is.EquivalentTo(new[] { id }), p.Id);
                Assert.That(RbWritten.Named, Does.Contain(id), "dressed as nobody else is");
            }
            foreach (var g in RbCastData.Face.Where(f => own.Contains(f.Value)).GroupBy(f => f.Value)) Assert.That(g.Count(), Is.LessThanOrEqualTo(5), g.Key);
            foreach (var male in new[] { false, true })
            {
                foreach (var people in new[] { "west_african", "east_african" })
                {
                    Assert.That(PlayerPeople.Of(male, people).Any(p => own.Contains(p.Id)), Is.False, "the player");
                    for (var i = 0; i < 60; i++) Assert.That(own, Does.Not.Contain(RbPeople.Pick($"npc_t_own_{i}", male, 18 + i % 50, Trades[i % Trades.Length], people).Id), "a stranger");
                }
            }
        }

        /// <summary>Somebody of the crowd carries a name of the people they look to be of, one nobody of the story has and nobody beside them.</summary>
        [Test]
        public void TheCrowdsNamesAreOfTheirPeople()
        {
            foreach (var people in Bodies.Clusters.Select(c => c.Id).Append("caribbean"))
                foreach (var male in new[] { false, true })
                {
                    var pool = Extras.NamePools[people == "caribbean" ? "west_african" : people]; var names = male ? pool.M : pool.F;
                    var taken = new HashSet<string>(); var free = names.Count(n => !Extras.CastNames().Contains(n));
                    for (var k = 0; k < free; k++)
                    {
                        var name = Extras.NameFor(people, male, $"x_{k}", taken);
                        Assert.That(names, Does.Contain(name), people);
                        Assert.That(Extras.CastNames().Contains(name), Is.False, name);
                        Assert.That(taken.Add(name), Is.True, $"{name} twice");
                    }
                    Assert.That(names, Does.Contain(Extras.NameFor(people, male, "x_more", taken)), "spent, a name all the same");
                }
            Assert.That(Extras.NameFor("nobody's", true, "x", null), Is.Null);
            foreach (var map in Registry.Maps.Values)
                foreach (var x in Extras.Of(map))
                {
                    Assert.That(x.Def.Look.Ancestry, Is.Not.Null, x.Def.Id);
                    var pool = Extras.NamePools[x.Def.Look.Ancestry];
                    Assert.That(x.Male ? pool.M : pool.F, Does.Contain(x.Def.Name), $"{x.Def.Id}: {x.Def.Look.Ancestry}");
                }
        }

        [Test]
        public void ApartReadsLightnessAndHue()
        {
            Assert.That(RbPeople.Apart(0xc46a2a, 0xc46a2a), Is.False, "one dye");
            Assert.That(RbPeople.Apart(0xc46a2a, 0x2b2621), Is.True, "orange over near black");
            Assert.That(RbPeople.Apart(0x8a3b1e, 0x2f4a73), Is.True, "rust over indigo");
        }

        /// <summary>The wardrobe rule (owner 2026-11-06: "a stroll in california"): every frontier trade wears boots and a piece
        /// over its shirt; raiders and guards gear up, drifters cover up; the megacity's rich and corp wear none; the choice
        /// is the same for the same person, and a crowd of one trade is not all alike.</summary>
        [Test]
        public void EveryFrontierTradeWearsLayers()
        {
            foreach (var trade in Trades)
            {
                var seen = new HashSet<string>();
                for (var k = 0; k < 40; k++)
                {
                    var d = RbPeople.DyesFor(RbPeople.All[k % RbPeople.All.Count], $"{trade}_{k}", trade, null);
                    Assert.That(d.Layers, Does.Contain("boots"), $"{trade} #{k}: boots");
                    Assert.That(d.Layers.Intersect(new[] { "vest", "bomber", "cape", "gaiter" }), Is.Not.Empty, $"{trade} #{k}: something over the shirt");
                    if (d.Layers.Contains("straps")) Assert.That(d.Layers, Does.Contain("vest"), "straps go on a vest");
                    Assert.That(RbPeople.Apart(d.Shell, d.Top) || RbPeople.Apart(d.Shell, d.Legs), Is.True, $"{trade} #{k}: the layer's dye stands apart");
                    seen.Add(string.Join("+", d.Layers));
                    var again = RbPeople.DyesFor(RbPeople.All[k % RbPeople.All.Count], $"{trade}_{k}", trade, null);
                    Assert.That(again.Layers, Is.EqualTo(d.Layers), "the same person, the same layers");
                }
                Assert.That(seen.Count, Is.GreaterThan(6), $"{trade}: a crowd is not all alike ({seen.Count} outfits in 40)");
            }
            foreach (var rich in new[] { "gilded", "corp" })
                Assert.That(RbPeople.DyesFor(RbPeople.All[0], "rich", rich, null).Layers, Is.Empty, rich);
        }

        /// <summary>The megacity's rich alone wear their clothes unworn (V109): Person.shader leaves out the faded knees and the patches up to a wear of 0.04 as it is given it
        /// (RbDress.Apply gives it 0.4 of the person's), and draws them whole from 0.06. Every trade must lie on its own side of that.</summary>
        [Test]
        public void OnlyTheRichWearTheirClothesUnworn()
        {
            foreach (var role in Outfits.Roles)
                for (var k = 0; k < 200; k++)
                {
                    var wear = RbPeople.DyesFor(RbPeople.All[k % RbPeople.All.Count], $"{role}_{k}", role, null).Wear * 0.4;
                    if (role == "gilded" || role == "corp") Assert.That(wear, Is.LessThanOrEqualTo(0.0401), $"{role} #{k}");
                    else Assert.That(wear, Is.GreaterThanOrEqualTo(0.0599), $"{role} #{k}");
                }
        }

        /// <summary>A group's own mark is on everyone of it (V154), and whoever is written in a colour stands in it.</summary>
        [Test]
        public void PeopleWearWhatIsWrittenOfThem()
        {
            static bool Grey(int c) { var (_, a, b) = RbPeople.Lab(c); return System.Math.Sqrt(a * a + b * b) < 9; }
            int choir = 0, guild = 0, grey = 0, greys = 0, town = 0;
            foreach (var n in Registry.Npcs.Values)
            {
                var p = RbPeople.Named(n, Routine.Male(n.Look));
                if (p == null) continue;
                var d = RbPeople.DyesFor(p, n.Id, n.Role, n.Faction);
                if (d.Layers.Contains("straps")) Assert.That(d.Layers, Does.Contain("vest"), $"{n.Id}: straps go on a vest");
                Assert.That(d.Layers, Is.EqualTo(RbLayers.All.Where(l => d.Layers.Contains(l)).ToArray()), $"{n.Id}: put on in their order, once each");
                // (its colour is worn on a jacket or a vest, and a cape hides both)
                if (RbWritten.Coated(n.Id)) Assert.That((d.Layers.Contains("bomber") || d.Layers.Contains("vest")) && !d.Layers.Contains("cape"), Is.True, $"{n.Id}: the coat they are written in: {string.Join(" ", d.Layers)}");
                if (n.Faction == "choir") { choir++; Assert.That(d.Layers.Contains("gaiter") && Grey(d.Accent), Is.True, $"{n.Id}: the grey scarf"); }
                if (n.Faction == "tollmen" && n.Role == "guard")
                {
                    guild++; var (_, a, b) = RbPeople.Lab(d.Accent);
                    Assert.That(d.Layers.Contains("gaiter") && a > 25 && a > b, Is.True, $"{n.Id}: the red scarf");
                }
                // (an office's people outside the hill wear the road's things over it: no bare suit and tie at a post on the salt, V162)
                if (n.Faction == "tollmen" && n.Role is "corp" or "gilded")
                    Assert.That((d.Layers.Contains("bomber") || n.Id == "npc_th_02") && d.Layers.Contains("gaiter") && d.Layers.Contains("boots"), Is.True, $"{n.Id}: the guild's coat and scarf");   // (npc_th_02: a waistcoat and a patched shirt, no suit and no tie, under its scarf)
                if (n.Faction == "concern" && n.Role == "corp" && !n.Id.StartsWith("npc_hc_"))
                    Assert.That(d.Layers.Contains("boots") && d.Layers.Contains("gaiter") && Grey(d.Accent), Is.True, $"{n.Id}: boots and a scarf");
                // (and in the city: its clerks, its accountants and the club's lads; the machines wear nothing)
                if (n.Role == "corp" && (n.Faction == "wardens" || string.IsNullOrEmpty(n.Faction)) && !n.Id.StartsWith("bench_") || n.Faction == "gilt" && n.Role == "gilded")
                {
                    var bare = n.Id is "npc_ar_01" or "npc_md_nine" or "npc_nw_04" or "npc_ar_voice"; town++;
                    Assert.That(d.Layers.Contains("bomber") && d.Layers.Contains("gaiter") && d.Layers.Contains("boots"), Is.EqualTo(!bare), $"{n.Id}: a coat and a scarf over an office's clothes");
                }
                if (n.Faction == "concern" && n.Role == "corp" && n.Name.EndsWith("uard")) { greys++; Assert.That(d.Layers.Contains("vest"), Is.True, $"{n.Id}: a guard's kit"); }
                if ((n.Faction is "wardens" or "concern") && (n.Role is "guard" or "corp") && n.Id != "npc_sq_10") { grey++; Assert.That(Grey(d.Top), Is.True, $"{n.Id}: in grey"); }
            }
            Assert.That(choir, Is.GreaterThan(15)); Assert.That(guild, Is.GreaterThan(25)); Assert.That(grey, Is.GreaterThan(50)); Assert.That(greys, Is.GreaterThan(14)); Assert.That(town, Is.GreaterThan(15));
            foreach (var id in RbWritten.Named) Assert.That(Registry.Npcs.ContainsKey(id), Is.True, $"{id} is of the cast");
        }
    }
}
