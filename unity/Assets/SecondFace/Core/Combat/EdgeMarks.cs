using System;
using System.Collections.Generic;

namespace SecondFace.Core.Combat
{
    /// <summary>
    /// Threats outside the view (COMBAT.md B12): a foe holding a shot, or the next to act, who is not on screen has a mark at the screen's
    /// edge toward them. Which foes, and where the marks go: on the edge of the safe area where the line from its middle to the foe
    /// leaves it, slid along the edge clear of what stands there (the turn order, the buttons, a card) and of one another.
    /// Panel units throughout, y down.
    /// </summary>
    public static class EdgeMarks
    {
        /// <summary>A mark's side (a thumb's), the room it keeps to the safe area's edge and to its neighbours, and how many there are at most.</summary>
        public const double Size = 64, Margin = 10, Gap = 8;
        public const int Max = 5;

        /// <summary>A mark placed: whose (the place in the list asked for), its middle, and the way it points (degrees clockwise from right).</summary>
        public readonly struct Placed
        {
            public readonly int Id; public readonly double X, Y, Angle;
            public Placed(int id, double x, double y, double angle) { Id = id; X = x; Y = y; Angle = angle; }
        }

        /// <summary>Why a fighter would be marked when out of view: "watching" (a shot held), "next" (theirs is the next turn); null: no
        /// reason. Never one who hides.</summary>
        public static string Threat(IReadOnlyList<TurnSlot> order, int count, int i)
        {
            var s = order[i];
            if (!s.Hostile || s.Unit.Hidden || !s.Unit.InFight || s.Unit.Surrendered) return null;
            if (s.Unit.Watch != null) return "watching";
            // (the first after whoever is acting; whoever acts now has the camera)
            return i == 1 && !s.Current ? "next" : null;
        }

        /// <summary>Places the marks for what lies at <paramref name="at"/> (a point in the panel's units, outside it or behind something), in the
        /// order given while there is room.</summary>
        public static void Place(IReadOnlyList<(int Id, double X, double Y)> at, double width, double height, (double L, double T, double R, double B) safe,
            IReadOnlyList<(double X, double Y, double W, double H)> blocked, List<Placed> into)
        {
            into.Clear();
            double h = Size / 2 + Margin, x0 = safe.L + h, y0 = safe.T + h, w = width - safe.R - h - x0, d = height - safe.B - h - y0;
            if (w <= 0 || d <= 0) return;
            double cx = x0 + w / 2, cy = y0 + d / 2, round = 2 * (w + d);
            foreach (var (id, x, y) in at)
            {
                if (into.Count >= Max) return;
                double dx = x - cx, dy = y - cy;
                if (Math.Abs(dx) < 1e-6 && Math.Abs(dy) < 1e-6) dy = 1;
                var t = Math.Min(Math.Abs(dx) > 1e-9 ? w / 2 / Math.Abs(dx) : double.MaxValue, Math.Abs(dy) > 1e-9 ? d / 2 / Math.Abs(dy) : double.MaxValue);
                var u = Around(cx + dx * t - x0, cy + dy * t - y0, w, d);
                for (var k = 0; k * 4.0 <= round / 2; k++)
                {
                    var placed = false;
                    foreach (var side in k == 0 ? One : Both)
                    {
                        var (px, py) = On((u + side * k * 4 + round) % round, w, d);
                        px += x0; py += y0;
                        if (!Free(px, py, blocked, into)) continue;
                        into.Add(new Placed(id, px, py, Math.Atan2(y - py, x - px) * 180 / Math.PI));
                        placed = true;
                        break;
                    }
                    if (placed) break;
                }
            }
        }

        private static readonly int[] One = { 1 }, Both = { 1, -1 };

        private static bool Free(double x, double y, IReadOnlyList<(double X, double Y, double W, double H)> blocked, List<Placed> into)
        {
            const double half = Size / 2;
            if (blocked != null)
                foreach (var b in blocked)
                    if (x + half + Gap > b.X && x - half - Gap < b.X + b.W && y + half + Gap > b.Y && y - half - Gap < b.Y + b.H) return false;
            foreach (var p in into) if (Math.Abs(p.X - x) < Size + Gap && Math.Abs(p.Y - y) < Size + Gap) return false;
            return true;
        }

        /// <summary>A point on the rectangle's edge as a way round it (clockwise from the top left), and back.</summary>
        private static double Around(double x, double y, double w, double h)
        {
            const double e = 1e-6;
            if (y <= e) return x;
            if (x >= w - e) return w + y;
            if (y >= h - e) return w + h + (w - x);
            return 2 * w + h + (h - y);
        }

        private static (double X, double Y) On(double u, double w, double h) =>
            u < w ? (u, 0) : u < w + h ? (w, u - w) : u < 2 * w + h ? (2 * w + h - u, h) : (0, 2 * (w + h) - u);
    }
}
