using System;
using System.Collections.Generic;

namespace SecondFace.Core.Combat
{
    /// <summary>
    /// Where a take turns a standing foot on its HEEL: the toes swing out, the heel stays (docs/qa/picks/feet26.txt). The game holds a standing foot by its ball (F4 reads the ball), so such a
    /// foot, set down just before, was turned about its ball instead, its heel came in towards the other's and the stance closed. A foot in the air
    /// turns straight to the heading it lands with (Fighter.TurnAhead), and lies as it landed. Read from the takes' own keys (30 a second) as the straight line through the swivel: of all 301, the woman's way down into a
    /// crouch turns both feet 22 degrees with the heel moving 0.6 cm; no other take that sets a foot down has one.
    /// </summary>
    public static class FootSwivels
    {
        /// <summary>The take the table was read from (its .fbx, SHA-256): another one under its name must be read again.</summary>
        public const string ReadFrom = "fb7dd12af2bbb4b37cd1071802cf4fdc16f9f8c3455f6ca894ee28ac4168c664";

        /// <summary>By take and foot: from and to (shares of the take), and how far the toes go out between them (degrees).</summary>
        private static readonly Dictionary<(string Clip, bool Left), (double From, double To, double Out)> Table = new()
        {
            [("crouch_down_f_accad", true)] = (15.2 / 107, 19.6 / 107, 22.0),
            [("crouch_down_f_accad", false)] = (4.0 / 107, 8.5 / 107, 22.5),
        };

        /// <summary>What a take still turns a foot on its heel between two moments of it (shares of the take): degrees about up, + clockwise from above (a left foot's toes go out anticlockwise).</summary>
        public static double Ahead(string clip, bool left, double now, double then)
        {
            if (clip == null || then <= now || !Table.TryGetValue((clip, left), out var s)) return 0;
            double Done(double t) => Math.Min(1, Math.Max(0, (t - s.From) / (s.To - s.From)));
            return (left ? -1 : 1) * s.Out * (Done(then) - Done(now));
        }
    }
}
