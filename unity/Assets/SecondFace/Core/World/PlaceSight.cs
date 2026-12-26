using System;
using System.Collections.Generic;
using System.Linq;

namespace SecondFace.Core.World
{
    /// <summary>
    /// What the overhead camera sees from where one comes into a place. It stands 13 m behind the player and 15 m up, and where a five-storey
    /// front stands closer than that behind them, a whole arrival was a wall with a hole in it. How much of the view is shut at each heading is
    /// reckoned from the plan when the place is built (<see cref="Shut"/>, kept on its spawn markers), and the view turns from where it would
    /// look to the nearest heading that is open (<see cref="Open"/>): the game's first look, the night lamps' and the pictures' alike.
    /// </summary>
    public static class PlaceSight
    {
        /// <summary>The headings, from north by the clock, 15 degrees apart.</summary>
        public const int Steps = 24;
        private const float Turn = 360f / Steps, Pitch = 50f, Far = 20f, Lens = 28f, Wide = 16f / 9f;

        /// <summary>Something that stands up: its footprint, foot and top.</summary>
        public readonly struct Tall
        {
            public readonly float X0, Z0, X1, Z1, Foot, Top;
            public Tall(float x0, float z0, float x1, float z1, float foot, float top) { X0 = Math.Min(x0, x1); Z0 = Math.Min(z0, z1); X1 = Math.Max(x0, x1); Z1 = Math.Max(z0, z1); Foot = foot; Top = top; }
            public Tall By(float x, float z) => new(X0 + x, Z0 + z, X1 + x, Z1 + z, Foot, Top);
            public float Off(float x, float z) => Math.Max(Math.Max(X0 - x, x - X1), Math.Max(Z0 - z, z - Z1));
        }

        /// <summary>The fronts of a district as its kit raises them (the plan knows the ground storey only; a wall along the edge has storeys on it too).</summary>
        public static IEnumerable<Tall> Fronts(CityKit.City city)
        {
            foreach (var p in city.Pieces)
            {
                if (p.Cell < 0 || Math.Abs(p.Pitch) > 0.3f || p.Y1 - p.Y0 < 0.3f || p.Y1 < 2f || Math.Max(p.SX, p.SZ) < 0.7f) continue;
                double a = p.Yaw * Math.PI / 180; float c = (float)Math.Abs(Math.Cos(a)), s = (float)Math.Abs(Math.Sin(a)), hx = (p.SX * c + p.SZ * s) / 2, hz = (p.SX * s + p.SZ * c) / 2;
                yield return new Tall(p.X - hx, p.Z - hz, p.X + hx, p.Z + hz, p.Y0, p.Y1);
            }
        }

        /// <summary>What stands up about a point, but the building one stands in there, which opens.</summary>
        private static List<Tall> Talls(PlacePlan plan, CityKit.City city, float x, float z)
        {
            const float About = 26f; var all = new List<Tall>(); var inside = plan.Rooms.Where(r => x > r.X0 && x < r.X1 && z > r.Z0 && z < r.Z1).ToList();
            void Add(Tall t)
            {
                if (t.Off(x, z) > About || t.Off(x, z) <= 0) return;
                float mx = (t.X0 + t.X1) / 2, mz = (t.Z0 + t.Z1) / 2; if (!inside.Any(r => mx > r.X0 - 0.5f && mx < r.X1 + 0.5f && mz > r.Z0 - 0.5f && mz < r.Z1 + 0.5f)) all.Add(t);
            }
            if (city != null) { foreach (var t in Fronts(city)) Add(t); foreach (var t in city.Beside) Add(t); return all; }
            foreach (var room in plan.Rooms) if (room.Roof != "none") Add(new Tall(room.X0, room.Z0, room.X1, room.Z1, 0f, room.Height + (room.Roof is "tin" or "pitched" ? 0.8f : 0.2f)));
            foreach (var w in plan.Walls) if (w.Height > 1.5f && (w.Room < 0 || plan.Rooms[w.Room].Roof == "none")) Add(new Tall(Math.Min(w.Ax, w.Bx) - 0.15f, Math.Min(w.Az, w.Bz) - 0.15f, Math.Max(w.Ax, w.Bx) + 0.15f, Math.Max(w.Az, w.Bz) + 0.15f, 0f, w.Height));
            foreach (var m in plan.Masses) Add(new Tall(m.X0, m.Z0, m.X1, m.Z1, 0f, m.Height));
            return all;
        }

        /// <summary>Of the view from behind someone at a point, the share (0-255) that something tall stands before, at each heading.</summary>
        public static byte[] Shut(PlacePlan plan, CityKit.City city, float x, float z)
        {
            var talls = Talls(plan, city, x, z); var shut = new byte[Steps];
            double p = Pitch * Math.PI / 180, half = Math.Tan(Lens / 2 * Math.PI / 180);
            for (var s = 0; s < Steps; s++)
            {
                double y = s * Turn * Math.PI / 180, fx = Math.Sin(y) * Math.Cos(p), fy = -Math.Sin(p), fz = Math.Cos(y) * Math.Cos(p), rx = Math.Cos(y), rz = -Math.Sin(y), ux = Math.Sin(y) * Math.Sin(p), uy = Math.Cos(p), uz = Math.Cos(y) * Math.Sin(p);
                double ex = x - fx * Far, ey = 1.2 - fy * Far, ez = z - fz * Far; double sum = 0, all = 0;
                for (var j = -3; j <= 3; j++)
                    for (var i = -3; i <= 3; i++)
                    {
                        // (the middle of the view counts most)
                        double a = i / 3.2 * half * Wide, b = j / 3.2 * half, dx = fx + rx * a + ux * b, dy = fy + uy * b, dz = fz + rz * a + uz * b, w = 1.0 / (1 + (i * i + j * j) * 0.12); all += w;
                        // to a metre over the ground there: a roof further off, seen past the player, is part of the place
                        var far = (1.0 - ey) / dy; if (talls.Any(t => Hit(t, ex, ey, ez, dx, dy, dz, far))) sum += w;
                    }
                shut[s] = (byte)Math.Round(255 * sum / all);
            }
            return shut;
        }

        /// <summary>The line from the camera enters it before it is down, and what it hides lies beyond it.</summary>
        private static bool Hit(Tall t, double ex, double ey, double ez, double dx, double dy, double dz, double far)
        {
            double from = 0, to = far;
            void Slab(double e, double d, double lo, double hi) { if (Math.Abs(d) < 1e-9) { if (e < lo || e > hi) to = -1; return; } double a = (lo - e) / d, b = (hi - e) / d; if (a > b) (a, b) = (b, a); from = Math.Max(from, a); to = Math.Min(to, b); }
            Slab(ex, dx, t.X0, t.X1); Slab(ez, dz, t.Z0, t.Z1); Slab(ey, dy, t.Foot, t.Top);
            if (from >= to) return false;
            double gx = ex + dx * far, gz = ez + dz * far; return gx < t.X0 || gx > t.X1 || gz < t.Z0 || gz > t.Z1;
        }

        /// <summary>The share of the view that is shut at a heading, 0..1.</summary>
        public static float At(byte[] shut, double yaw) { var a = ((yaw / Turn) % Steps + Steps) % Steps; int i = (int)a % Steps, j = (i + 1) % Steps; var f = (float)(a - Math.Floor(a)); return (shut[i] * (1 - f) + shut[j] * f) / 255f; }

        /// <summary>Where to look: the heading meant if it is open (a sixth of the view may be wall), else the one nearest it that shows most.</summary>
        public static double Open(byte[] shut, double yaw)
        {
            if (shut == null || shut.Length != Steps) return yaw;
            var best = yaw; var least = double.MaxValue;
            for (var k = 0; k <= Steps; k++)
            {
                var off = (k + 1) / 2 * (double)Turn * (k % 2 == 0 ? 1 : -1); if (Math.Abs(off) > 150) continue;
                var cost = Math.Max(0, At(shut, yaw + off) - 0.16) * 2.2 + Math.Abs(off) / 180 * 0.7;
                if (cost < least - 1e-6) { least = cost; best = yaw + off; }
            }
            return best;
        }
    }
}
