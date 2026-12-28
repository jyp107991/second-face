using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.State;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>A place goes by several names (its own in the open world, its map's, its town's): what the content asks of
    /// one holds there.</summary>
    public class HereTests
    {
        [SetUp] public void Load() { ContentFixture.Db(); }

        private static GameState At(string place, string map = null) { var g = States.NewGame("shale", 1, 1); Here.Enter(g, place, map); return g; }

        [Test]
        public void APlaceIsItsMapItsRoomsAreTheirOwnAndTheTownIsAllOfThem()
        {
            Assert.That(Here.Is(At("skirts"), "hs_skirts"), Is.True, "the place by its map");
            Assert.That(Here.Is(At("skirts"), "skirts"), Is.True, "and by its own name");
            var under = At("skirts", "hs_six");
            Assert.That(Here.Is(under, "hs_six"), Is.True); Assert.That(Here.Is(under, "hs_skirts"), Is.False, "under the town is not the street"); Assert.That(Here.Is(under, "skirts"), Is.True);
            var clinic = At("halcyon", "hc_clinic");
            Assert.That(Here.Is(clinic, "hc_terrace"), Is.False); Assert.That(Here.Is(clinic, "hc_clinic"), Is.True); Assert.That(Here.Is(clinic, "halcyon"), Is.True);
            Assert.That(Here.Is(At("site_md_docks"), "md_docks"), Is.True); Assert.That(Here.Is(At("site_md_docks"), "meridian"), Is.True); Assert.That(Here.Is(At("site_md_docks"), "md_precinct"), Is.False);
            Assert.That(Here.Is(At("cistern9"), "c9_mouth"), Is.True); Assert.That(Here.Is(At("cistern9"), "cistern9"), Is.False, "outside the door is not inside");
            Assert.That(Here.Is(At("cistern9", "cistern9"), "cistern9"), Is.True);
            Assert.That(Here.Is(At("rustdogs"), "overpass"), Is.True); Assert.That(Here.Is(At("shale"), "drywells"), Is.False);
            var g = At("halcyon", "hc_clinic");
            Assert.That(Here.Enter(g, "halcyon", "hc_terrace"), Is.True); Assert.That(g.MapId, Is.Null); Assert.That(Here.Enter(g, "halcyon", null), Is.False);
        }

        /// <summary>Every place has a name to show, a city's districts too (their ids stood on the screen, V120).</summary>
        [Test]
        public void EveryPlaceIsCalledByAName()
        {
            foreach (var place in Registry.WorldMap.Locations.Keys.Concat(Registry.Maps.Keys).Concat(Registry.Maps.Keys.Where(m => m.StartsWith("md_")).Select(m => "site_" + m)))
                foreach (var road in new[] { false, true })
                {
                    var name = Here.Name(place, road);
                    Assert.That(name, Is.Not.Empty.And.Not.EqualTo(place), place);
                    Assert.That(name, Does.Not.Contain("_"), place);
                }
            Assert.That(Here.Name("site_md_docks"), Is.EqualTo(Registry.Maps["md_docks"].Name));
            Assert.That(Here.Name("cistern9"), Is.EqualTo(Registry.Maps["c9_mouth"].Name), "the place by the map it stands on");
            Assert.That(Here.Name(null), Is.Empty);
        }

        /// <summary>The screen is headed with where the player walks: a storey or a room by its own name, a place by its map's.</summary>
        [Test]
        public void AStoreyIsHeadedByItsOwnName()
        {
            Assert.That(Here.Walked(At("meridian", "md_sink")), Is.EqualTo(Registry.Maps["md_sink"].Name), "under the street");
            Assert.That(Here.Walked(At("meridian")), Is.EqualTo(Registry.Maps["md_precinct"].Name), "on it");
            Assert.That(Here.Walked(At("cistern9", "cistern9")), Is.EqualTo(Registry.Maps["cistern9"].Name)); Assert.That(Here.Walked(At("cistern9")), Is.EqualTo(Registry.Maps["c9_mouth"].Name));
        }

        /// <summary>Every place a condition or a world event names is one the player can stand in, by the names the open world gives.</summary>
        [Test]
        public void EveryPlaceTheContentNamesCanBeStoodIn()
        {
            var db = ContentFixture.Db();
            var names = new HashSet<string>();
            foreach (var t in new[] { "dialogues", "quests", "world_events", "npcs", "maps", "leads", "letters" })
                foreach (var o in ((JContainer)db.Table(t)).DescendantsAndSelf().OfType<JObject>())
                {
                    if (o.Count == 1 && o["at"] is JValue { Type: JTokenType.String } at) names.Add((string)at);
                    if (o["where"] is JValue { Type: JTokenType.String } w && o["hour"] != null) names.Add((string)w);
                }
            Assert.That(names.Count, Is.GreaterThan(30));
            var places = Registry.WorldMap.Locations.Keys.Concat(Registry.Maps.Keys.Where(m => m.StartsWith("md_")).Select(m => "site_" + m)).ToList();
            var spots = places.Select(p => At(p)).Concat(Registry.Maps.Keys.Select(m => At("shale", m))).ToList();
            // (open country is not a place: a condition that names it stands beside the places of the region)
            var nowhere = names.Where(n => !n.StartsWith("wild:") && !spots.Any(g => Here.Is(g, n))).ToList();
            Assert.That(nowhere, Is.Empty);
        }

        [Test]
        public void AnEventWaitingInAPlaceHappensThere()
        {
            var e = Registry.WorldEvents.Values.First(x => x.At.Where == "ds_stilts");
            var g = At("shale"); var list = new Dictionary<string, WorldEventDef> { [e.Id] = new() { Id = e.Id, At = e.At } };
            Frontier.RunWorldEvents(g, list); g.Minutes += 2 * 1440;
            Assert.That(Frontier.RunWorldEvents(g, list), Is.Empty, "not from afar");
            Here.Enter(g, "hamlet_shore", null);
            Assert.That(Frontier.RunWorldEvents(g, list), Is.EqualTo(new[] { e.Id }));
        }
    }
}
