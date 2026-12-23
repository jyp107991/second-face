using System;
using System.Collections.Generic;

namespace SecondFace.Core.Npc
{
    /// <summary>
    /// (V2, ruled 2026-12-22) The points of a foot that can bear it: of a part of its skin (the foot's own, the toes' own), every vertex
    /// that is the lowest for some way the part can stand, found by looking along every direction of the lower half in steps of
    /// <see cref="Step"/> degrees. About 45 a foot instead of three (heel, ball, tip): those three are the lowest with the foot flat and
    /// stand up to 4 cm over the skin once it is tilted, rolled or bent at the toes, and a foot turned about them went into the floor
    /// (F1, crouch with the rifle: Police_Male_06, Male_Adult_07). Worked out from the foot file (&lt;id&gt;_soles.bytes) when it is
    /// loaded, never typed in; <c>SolePointsTests</c> holds all of the cast to it.
    /// </summary>
    public static class SolePoints
    {
        /// <summary>The fineness of the search (degrees). Not a limit: the convex hull's points follow the skin equally well.</summary>
        public const int Step = 3;

        /// <summary>The vertices of <paramref name="part"/> (indices into <paramref name="at"/>, three numbers each: x, y, z in the
        /// mesh's frame at the bind) that are the lowest along some direction of the lower half, in index order. Up is the mesh's axis
        /// <paramref name="axis"/> (0 to 2) by <paramref name="sign"/>.</summary>
        public static int[] Bearing(float[] at, IReadOnlyList<int> part, int axis, float sign)
        {
            var kept = new SortedSet<int>();
            if (part.Count == 0) return Array.Empty<int>();
            int u = (axis + 1) % 3, v = (axis + 2) % 3, m = part.Count;
            double[] pu = new double[m], pv = new double[m], pw = new double[m];
            for (var i = 0; i < m; i++) { pu[i] = at[3 * part[i] + u]; pv[i] = at[3 * part[i] + v]; pw[i] = at[3 * part[i] + axis]; }
            for (var tilt = 0; tilt <= 90; tilt += Step)
            {
                var t = tilt * Math.PI / 180.0; double c = Math.Cos(t), s = Math.Sin(t);
                var n = Math.Max(1, (int)Math.Round(360.0 * s / Step));
                for (var k = 0; k < n; k++)
                {
                    var a = 2.0 * Math.PI * k / n;
                    double du = s * Math.Cos(a), dv = s * Math.Sin(a), dw = -sign * c;
                    var best = double.MinValue; var id = -1;
                    for (var i = 0; i < pu.Length; i++)
                    {
                        var d = pu[i] * du + pv[i] * dv + pw[i] * dw;
                        if (d > best) { best = d; id = i; }
                    }
                    kept.Add(part[id]);
                }
            }
            var o = new int[kept.Count]; kept.CopyTo(o); return o;
        }

        /// <summary>The mesh's axis, and its sign, along which the calf's joint stands over the ankle at the bind.</summary>
        public static (int Axis, float Sign) Up(float x, float y, float z)
        {
            float ax = Math.Abs(x), ay = Math.Abs(y), az = Math.Abs(z);
            return ax >= ay && ax >= az ? (0, Math.Sign(x)) : ay >= az ? (1, Math.Sign(y)) : (2, Math.Sign(z));
        }
    }
}
