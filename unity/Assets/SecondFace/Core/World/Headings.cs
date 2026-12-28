using System;
using System.Collections.Generic;

namespace SecondFace.Core.World
{
    /// <summary>Which way somebody stands who is at their post or at a spot of the place (V206). The maps write it for a post in quarter turns, as
    /// on a compass: 0 north, 1 east, 2 south, 3 west, and what lies between. A spot has none written: whoever works, waits or drinks there
    /// stands to the counter, the table or the fire beside it.</summary>
    public static class Headings
    {
        /// <summary>How far off the middle of a thing may be for one to stand at it (m): the next tile, a corner's included.</summary>
        public const float Beside = 2.9f;

        /// <summary>What is stood at.</summary>
        private static readonly HashSet<string> StoodAt = new() { "counter", "table", "stove", "terminal", "campfire", "fire_barrel", "pump" };

        /// <summary>The heading (degrees from north, clockwise from above) of a written direction.</summary>
        public static float Yaw(double facing) => (float)(((facing * 90) % 360 + 360) % 360);

        /// <summary>The heading from a point to the nearest thing one stands at beside it; null where there is none.</summary>
        public static float? To(IEnumerable<PlacePlan.Item> items, float x, float z)
        {
            float? yaw = null; var near = Beside * Beside;
            foreach (var i in items)
            {
                if (!StoodAt.Contains(i.Kind)) continue;
                float dx = i.X - x, dz = i.Z - z, d = dx * dx + dz * dz;
                if (d < 0.3f * 0.3f || d >= near) continue;
                near = d; yaw = (float)((Math.Atan2(dx, dz) * 180 / Math.PI + 360) % 360);
            }
            return yaw;
        }
    }
}
