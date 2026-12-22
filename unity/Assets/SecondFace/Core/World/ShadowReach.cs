using System;

namespace SecondFace.Core.World
{
    /// <summary>
    /// How far from a camera the sun's shadows are drawn. One picture of shadows (2048² texels) is laid over all that lies within the
    /// reach, so every metre of it that nobody sees makes the shadows that are seen coarser. Play is watched from above: the frame leaves the
    /// ground some 30 m off, and that is as far as they go; a camera low over the ground, which sees to the horizon, has all that the
    /// phone's grade allows.
    /// </summary>
    public static class ShadowReach
    {
        /// <summary>The share of the reach over which shadows fade out: at its end when it holds all the frame shows (beyond the frame), and
        /// when the grade cuts it short (where the fading is seen).</summary>
        public const float Beyond = 0.05f, Seen = 0.2f;
        /// <summary>The reach goes by steps of this ratio and is kept while it is no more than <see cref="Keep"/> times what is
        /// wanted: turning the camera would otherwise lay the shadows' texels anew every frame, and their edges would crawl.</summary>
        public const float Rung = 1.06f, Keep = 1.25f;

        /// <summary>The furthest ground in the frame (m from the camera): a camera <paramref name="height"/> m over it, how much its
        /// forward, up and right axes rise (their y), and the tangents of half its lens upright and across; infinite when a corner of the
        /// frame looks over the ground's edge.</summary>
        public static float Furthest(float height, float forwardY, float upY, float rightY, float tanV, float tanH)
        {
            if (height <= 0f) return float.PositiveInfinity;
            var least = forwardY + Math.Abs(tanV * upY) + Math.Abs(tanH * rightY);   // (the corner that looks down the least)
            return least > -0.02f ? float.PositiveInfinity : height / -least * (float)Math.Sqrt(1f + tanV * tanV + tanH * tanH);
        }

        /// <summary>The reach for what is wanted, no more than the grade's <paramref name="limit"/>, from the one in use now (0: none).</summary>
        public static float Of(float furthest, float limit, float now)
        {
            var wanted = furthest / (1f - Beyond);
            if (!(wanted < limit)) return limit;
            if (now >= wanted && now <= wanted * Keep && now <= limit) return now;
            return Math.Min(limit, (float)Math.Pow(Rung, Math.Ceiling(Math.Log(Math.Max(1f, wanted)) / Math.Log(Rung))));
        }

        /// <summary>A shadow's texel on what the camera sees (m): the least ball round the frame out to the reach, laid over the
        /// picture's width (as Unity fits it).</summary>
        public static float Texel(float reach, float tanV, float tanH, int across = 2048)
        {
            var spread = tanV * tanV + tanH * tanH;
            return 2f * reach * (spread >= 1f ? (float)Math.Sqrt(spread) : (1f + spread) / 2f) / across;
        }
    }
}
