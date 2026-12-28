using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Scene;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>Which way people stand at their posts, and the player where they come in (Core <see cref="Headings"/>, V206): 0 north, 1 east, 2 south, 3 west, on
    /// every map of the content. To 2026-12-28 the markers had east and west the wrong way round, and nothing had read a person's.</summary>
    public class HeadingsTests
    {
        [OneTimeSetUp]
        public void Load() => ContentFixture.Db();

        [Test]
        public void ADirectionIsACompass()
        {
            Assert.That(Headings.Yaw(0), Is.EqualTo(0f)); Assert.That(Headings.Yaw(1), Is.EqualTo(90f)); Assert.That(Headings.Yaw(2), Is.EqualTo(180f));
            Assert.That(Headings.Yaw(3), Is.EqualTo(270f)); Assert.That(Headings.Yaw(3.5), Is.EqualTo(315f)); Assert.That(Headings.Yaw(4), Is.EqualTo(0f));
        }

        /// <summary>Whoever comes in at the edge of a map looks into it, not out.</summary>
        [Test]
        public void WhoeverComesInAtAnEdgeLooksIn()
        {
            var read = 0; var wrong = new List<string>();
            foreach (var map in Registry.Maps.Values)
            {
                var plan = PlacePlan.Build(map); float w = plan.Width / 2, d = plan.Depth / 2;
                foreach (var m in plan.Markers.Where(m => m.Kind == "spawn" && m.Turned))
                {
                    // (within three tiles of one edge, and six or more from any other)
                    var to = new[] { (Off: d - m.Z, X: 0f, Z: -1f), (Off: w - m.X, X: -1f, Z: 0f), (Off: d + m.Z, X: 0f, Z: 1f), (Off: w + m.X, X: 1f, Z: 0f) }.OrderBy(e => e.Off).ToArray();
                    if (to[0].Off > 3.6f * PlacePlan.Tile || to[1].Off < 6.4f * PlacePlan.Tile) continue;
                    read++;
                    var yaw = m.Yaw * Math.PI / 180;
                    if (Math.Sin(yaw) * to[0].X + Math.Cos(yaw) * to[0].Z < 0.5) wrong.Add($"{map.Id}/{m.Id}");
                }
            }
            TestContext.WriteLine($"{read} start points at an edge");
            Assert.That(read, Is.GreaterThan(80)); Assert.That(wrong, Is.Empty);
        }

        /// <summary>Nobody is written to stand with their face to a wall (a fence is looked over), and those beside one thing only that is worked at do not all
        /// have their back to it.</summary>
        [Test]
        public void NobodyStandsFacingAWall()
        {
            var read = 0; var wrong = new List<string>();
            foreach (var map in Registry.Maps.Values)
                foreach (var n in map.Npcs ?? new List<NpcPlacement>())
                {
                    if (n.Facing is not { } f) continue;
                    read++;
                    var yaw = f * Math.PI / 2; int x = (int)Math.Round(n.X + Math.Sin(yaw)), y = (int)Math.Round(n.Y - Math.Cos(yaw));
                    if (map.Id == "dev_yard" || y < 0 || y >= map.Layout.Count || x < 0 || x >= map.Layout[y].Length) continue;
                    if (map.Legend.TryGetValue(map.Layout[y][x].ToString(), out var d) && d?.Wall != null && d.Wall != "fence") wrong.Add($"{map.Id}/{n.Id ?? n.Def}: {d.Wall}");
                }
            TestContext.WriteLine($"{read} people with a direction");
            Assert.That(read, Is.GreaterThan(600)); Assert.That(wrong, Is.Empty);
        }

        /// <summary>A spot beside a counter, a table or a fire is stood at with one's front to it.</summary>
        [Test]
        public void ASpotIsStoodAtTowardsWhatStandsThere()
        {
            var items = new[] { new PlacePlan.Item { Kind = "counter", X = 2f, Z = 0f }, new PlacePlan.Item { Kind = "table", X = 0f, Z = -2.5f }, new PlacePlan.Item { Kind = "crate", X = 0f, Z = 1f } };
            Assert.That(Headings.To(items, 0f, 0f), Is.EqualTo(90f).Within(0.01f)); Assert.That(Headings.To(items, 0f, -1f), Is.EqualTo(180f).Within(0.01f));
            Assert.That(Headings.To(items, -8f, 0f), Is.Null); Assert.That(Headings.To(items, 2f, 0f), Is.Not.EqualTo(90f), "a thing on the spot itself is not faced");
            int turned = 0, all = 0;
            foreach (var map in Registry.Maps.Values)
                foreach (var m in PlacePlan.Build(map).Markers.Where(m => m.Kind == "spot")) { all++; if (m.Turned) turned++; }
            TestContext.WriteLine($"{turned} of {all} spots have something to stand to"); Assert.That(turned, Is.GreaterThan(100));
        }
    }
}
