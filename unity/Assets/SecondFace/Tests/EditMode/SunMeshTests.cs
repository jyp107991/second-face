using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.World;

namespace SecondFace.Tests
{
    /// <summary>What the sun sees of a place (Core <see cref="SunMesh"/>) and how far its shadows reach (<see cref="ShadowReach"/>).</summary>
    public class SunMeshTests
    {
        /// <summary>A box's six faces, two triangles each, wound outwards; each face with corners of its own, as a drawn mesh has them.</summary>
        private static void Box(SunMesh sun, float x, float y, float z, float sx, float sy, float sz)
        {
            var faces = new[] { new[] { 0, 2, 3, 1 }, new[] { 5, 7, 6, 4 }, new[] { 4, 6, 2, 0 }, new[] { 1, 3, 7, 5 }, new[] { 2, 6, 7, 3 }, new[] { 4, 0, 1, 5 } };
            foreach (var f in faces)
            {
                var c = f.Select(q => sun.Corner(x + ((q & 1) - 0.5f) * sx, y + ((q >> 1 & 1) - 0.5f) * sy, z + ((q >> 2 & 1) - 0.5f) * sz)).ToArray();
                sun.Face(c[0], c[1], c[2]); sun.Face(c[0], c[2], c[3]);
            }
        }

        /// <summary>The share of the ground (a point every 5 cm of 12 × 12 m) that a light keeps off it, and which points.</summary>
        private static bool[] Shade(IEnumerable<SunMesh.Part> parts, float lx, float ly, float lz)
        {
            const int n = 240; var dark = new bool[n * n];
            foreach (var p in parts)
                for (var t = 0; t < p.I.Length; t += 3)
                {
                    // each corner thrown on the ground along the light
                    var q = new (float X, float Z)[3];
                    for (var k = 0; k < 3; k++) { var o = p.I[t + k] * 3; q[k] = (p.V[o] - lx / ly * p.V[o + 1], p.V[o + 2] - lz / ly * p.V[o + 1]); }
                    int i0 = Math.Max(0, (int)((q.Min(c => c.X) + 6) * 20) - 1), i1 = Math.Min(n - 1, (int)((q.Max(c => c.X) + 6) * 20) + 1), j0 = Math.Max(0, (int)((q.Min(c => c.Z) + 6) * 20) - 1), j1 = Math.Min(n - 1, (int)((q.Max(c => c.Z) + 6) * 20) + 1);
                    float E((float X, float Z) a, (float X, float Z) b, float x, float z) => (b.X - a.X) * (z - a.Z) - (b.Z - a.Z) * (x - a.X);
                    for (var j = j0; j <= j1; j++) for (var i = i0; i <= i1; i++)
                    {
                        float x = (i + 0.5f) / 20f - 6f, z = (j + 0.5f) / 20f - 6f, a = E(q[0], q[1], x, z), b = E(q[1], q[2], x, z), c = E(q[2], q[0], x, z);
                        if (a >= 0 && b >= 0 && c >= 0 || a <= 0 && b <= 0 && c <= 0) dark[j * n + i] = true;
                    }
                }
            return dark;
        }

        [Test]
        public void ItThrowsTheShadowTheThingsThrow()
        {
            // a hut, its roof over it, a wall, a crate and a jar
            var things = new[] { (0f, 1.2f, 0f, 3f, 2.4f, 2.4f), (0f, 2.5f, 0f, 3.4f, 0.2f, 2.8f), (-3f, 0.6f, 1f, 0.2f, 1.2f, 4f), (3f, 0.4f, -2f, 0.8f, 0.8f, 0.8f) };
            var sun = new SunMesh(); var all = new SunMesh(0f);
            foreach (var t in things) { Box(sun, t.Item1, t.Item2, t.Item3, t.Item4, t.Item5, t.Item6); Box(all, t.Item1, t.Item2, t.Item3, t.Item4, t.Item5, t.Item6); }
            Box(sun, 4f, 0.1f, 4f, 0.2f, 0.2f, 0.2f);
            var parts = sun.Cells();
            Assert.That(sun.LeftOut, Is.EqualTo(things.Length * 2 + 12), "the undersides, and the jar");
            Assert.That(parts.Sum(p => p.V.Length / 3), Is.EqualTo(things.Length * 8), "a corner once");
            foreach (var (el, az) in new[] { (70f, 215f), (42f, 215f), (6f, 100f) })
            {
                var (x, y, z) = Sky.Direction(el, az);
                Assert.That(Shade(parts, x, y, z), Is.EqualTo(Shade(all.Whole(), x, y, z)), $"the light at {el}°");
            }
        }

        [Test]
        public void ItIsPartedByCellsAndNothingIsLost()
        {
            var sun = new SunMesh(); var r = new Random(7); var n = 0;
            for (var k = 0; k < 9000; k++) { Box(sun, (float)r.NextDouble() * 90 - 45, 1f, (float)r.NextDouble() * 60 - 30, 0.5f, 2f, 0.5f); n++; }
            Box(sun, 0f, 3f, 0f, 100f, 0.2f, 0.4f); n++;   // (a cable tray through all of them)
            var parts = sun.Cells();
            Assert.That(parts.Sum(p => p.I.Length / 3), Is.EqualTo(n * 10));
            Assert.That(parts.All(p => p.V.Length / 3 <= SunMesh.Most && p.I.All(i => i < p.V.Length / 3)), "its indices fit in two bytes");
            foreach (var p in parts)
                for (var k = 0; k < p.V.Length; k += 3)
                    if (p.V[k + 1] < 2.5f) Assert.That(Math.Abs(p.V[k] - (p.X + 0.5f) * SunMesh.Cell), Is.LessThan(SunMesh.Cell / 2 + 0.3f), "a thing is in the cell it stands in");
            Assert.That(sun.Whole().Count, Is.EqualTo(2), "a roof is one, or as many as it must be");
        }

        // the game camera's lens (OrbitRig: 28° upright) on a phone's screen, 20:9
        private static readonly float V = (float)Math.Tan(14 * Math.PI / 180), H = V * 20f / 9f;
        private static float Far(float pitch, float distance)
        {
            var p = pitch * Math.PI / 180; return ShadowReach.Furthest(1.3f + distance * (float)Math.Sin(p), -(float)Math.Sin(p), (float)Math.Cos(p), 0f, V, H);
        }

        [TestCase(50f, 20f, 40f, TestName = "as one arrives")]
        [TestCase(50f, 8f, 18f, TestName = "nearest")]
        [TestCase(62f, 26f, 44f, TestName = "furthest, steepest")]
        [TestCase(35f, 26f, 65f, TestName = "furthest, flattest")]
        public void TheReachHoldsTheFrameAndNoMore(float pitch, float distance, float most)
        {
            var far = Far(pitch, distance); var high = Quality.Of(Grade.High).Shadows; var reach = ShadowReach.Of(far, high, 0f);
            Assert.That(reach * (1f - ShadowReach.Beyond), Is.GreaterThanOrEqualTo(far - 0.01f), "all the ground in the frame has its shadows, unfaded");
            Assert.That(reach, Is.LessThan(most));
            // it was two steps out to the grade's 70 m, the first to 21 m, on half of the picture each: the middle of the frame against the one it lay in
            float r1 = high * 0.3f, s = V * V + H * H, c = (high + r1) / 2f * (1f + s), second = 2f * (float)Math.Sqrt((high - c) * (high - c) + high * high * s) / 1024f, first = ShadowReach.Texel(r1, V, H, 1024);
            float was = distance < r1 ? first : second, now = ShadowReach.Texel(reach, V, H);
            TestContext.WriteLine($"pitch {pitch}°, {distance} m: the ground to {far:0.0} m, reach {reach:0.0} m, a texel {now * 100:0.0} cm (was {first * 100:0.0} cm to 21 m, {second * 100:0.0} cm beyond)");
            Assert.That(now, Is.LessThan(was), "and they are sharper than they were");
        }

        [Test]
        public void ALowCameraHasAllThatTheGradeAllowsAndTheReachDoesNotCrawl()
        {
            Assert.That(ShadowReach.Of(ShadowReach.Furthest(1.6f, -0.05f, 1f, 0f, V, H), 70f, 0f), Is.EqualTo(70f), "a corner over the ground's edge");
            foreach (var g in new[] { Grade.Low, Grade.Mid, Grade.High }) Assert.That(ShadowReach.Of(Far(35f, 26f), Quality.Of(g).Shadows, 0f), Is.LessThanOrEqualTo(Quality.Of(g).Shadows));
            // a slow turn up and down: the reach changes a few times, not every frame, and always holds the frame
            var now = 0f; var changes = 0;
            for (var k = 0; k <= 400; k++)
            {
                var far = Far(50f + 6f * (float)Math.Sin(k * Math.PI / 100), 20f); var next = ShadowReach.Of(far, 70f, now);
                Assert.That(next * (1f - ShadowReach.Beyond), Is.GreaterThanOrEqualTo(far - 0.01f));
                if (next != now) changes++; now = next;
            }
            Assert.That(changes, Is.LessThan(20));
        }
    }
}
