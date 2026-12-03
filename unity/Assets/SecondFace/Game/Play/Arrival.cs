using System.Collections.Generic;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// How a body comes to a stop on a spot (F1, ruled 2026-11-28): at a person's own deceleration, never at the agent's. The
    /// NavMeshAgent slows only within about two of its radii of its destination whatever its speed, so a fight's jog (3.2 m/s)
    /// stopped at 9-14 m/s² in its last 0.4 m, stepped past the spot and back at the editor's 45-100 ms frames, or stopped dead
    /// from 1.6-2.6 m/s in one frame while the legs, eased from its speed, still walked (the fight-move trace, u9, MRC §19.5).
    /// <para>The deceleration is a jog's comfortable stop over two to three of its steps (2.5): preferred running, 2.9 m/s at 172.6
    /// steps a minute (Heiderscheit et al. 2011, Med Sci Sports Exerc 43(2):296-302), so 2.5 steps take 0.87 s and a 3.2 m/s jog
    /// sheds its speed at 3.68 m/s². For scale: a maximal-effort stop from a run takes 0.72 s over 2.89 m (Cesar and Sigward 2015,
    /// Hum Mov Sci 43:138-145), about 11 m/s² from its approach; a walk stops in under two steps (Hase and Stein 1998,
    /// J Neurophysiol 80:255-261), which this deceleration does from 1.4 m/s in 0.38 s, within one.</para>
    /// </summary>
    public static class Arrival
    {
        /// <summary>A jog's step rate (steps a minute; Heiderscheit et al. 2011, preferred running at 2.9 ± 0.5 m/s).</summary>
        public const float JogStepsPerMinute = 172.6f;
        /// <summary>A comfortable stop from a jog, in its steps (two to three).</summary>
        public const float StopSteps = 2.5f;
        /// <summary>The deceleration of a stop (m/s²): the fight's jog shed over <see cref="StopSteps"/> of its steps, 3.68.</summary>
        public static readonly float Deceleration = Walker.JogSpeed / (StopSteps * 60f / JogStepsPerMinute);

        /// <summary>The fastest a body <paramref name="left"/> metres from its spot may go in the next frame's step: no faster than
        /// <paramref name="top"/>; slow enough to stop on the spot at <see cref="Deceleration"/> from here (sqrt(2 a d)); and no further
        /// in a frame of the last frame's time <paramref name="dt"/> than what is left (it never steps past the spot while the frames
        /// hold their length). The command acts on the next step: a fight's move sets it as the agent's velocity, which the agent
        /// applies in its next step (CombatPresenter.Profile). Set as the agent's speed alone it acted two frames late and then at
        /// the agent's acceleration (the bare-agent probe, u19), so the stops ran 0.0-3.3 mm past this profile, and F1's look-ahead
        /// of one frame, from that diagnosis, was short of the lag (MRC §19.6).</summary>
        public static float Top(float top, float left, float dt)
        {
            left = Mathf.Max(0f, left); dt = Mathf.Max(1e-4f, dt);
            return Mathf.Min(top, Mathf.Min(Mathf.Sqrt(2f * Deceleration * left), left / dt));
        }

        /// <summary>
        /// The share c of its approach speed a body sheds over a turn, per unit of (1 - cos θ)/2 (model A, ruled 2026-12-03): at the slowest of a
        /// turn a body keeps f(θ) = max(0, 1 - c (1 - cos θ)/2) of its approach (<see cref="Share"/>). c was fitted, least squares, to the
        /// slowest speed within the heading change of the six valid captured walking turns (ACCAD's turn_180_b, turn_l90, turn_l90_b, turn_l90_f,
        /// turn_r90 and turn_r90_f; the turn capture probe, 2026-12-03): f(90°) 0.51, f(180°) 0.02, so a reversal all but stops and turns on the
        /// spot, with no switch rule. Held out one capture at a time it predicted the slowest speed at an RMS of 0.243 m/s and the path's widest
        /// deviation at 0.108 m, against 0.366 and 0.191 for the speed-curvature power law (v = K κ^(-1/3): Vieilledent et al. 2001, Neurosci
        /// Lett; Hicheur et al. 2005, Exp Brain Res). The captures walk (approach 1.3-1.5 m/s) and the fight's moves jog at up to 3.2 m/s: the
        /// share is carried to the jog unmeasured (captured jogging turns are queued: docs/COMBAT.md).
        /// </summary>
        public const float TurnShare = 0.982f;

        /// <summary>The share f(θ) of its approach speed a body keeps through a turn whose angle has the cosine <paramref name="cosT"/>.</summary>
        public static float Share(float cosT) => Mathf.Max(0f, 1f - TurnShare * (1f - cosT) * 0.5f);

        /// <summary>The fastest a body turning at its lateral limit <paramref name="turnAccel"/> takes a turn whose angle has the cosine
        /// <paramref name="cosT"/> and swings no wider than <paramref name="width"/> outside the planned line (F2 re-derived for the walked turn,
        /// ruled 2026-12-03): the outside two-arc turn from the corner, θ + φ and back φ at r = v²/turnAccel with cos φ = (1 + cos θ)/2, lands on
        /// the next leg's line; on its first arc, a° into it, it is r (cos(a - θ) - cos θ) outside that line, widest where it runs parallel
        /// to it (a = θ), r (1 - cos θ), as wide as a single arc (not the r (1 - cos θ)/2 at the arcs' junction first derived, corrected
        /// 2026-12-03 when the walked line was measured), so v = sqrt(turnAccel width / (1 - cos θ)): a right angle at 6 m/s² within 0.28 m,
        /// 1.30 m/s; 44°, 2.45 m/s. (The agent's 6 m/s² lies within what people turn at: walking turns, about 1.2 m/s² at a 1 m radius
        /// and 2.4 at 0.25 m, Hicheur et al. 2005, Exp Brain Res 162:145-154; running flat curves at maximal effort, over 10 m/s² on circles
        /// of 1-6 m, Chang and Kram 2007, J Exp Biol 210:971-982.)</summary>
        public static float Swing(float cosT, float turnAccel, float width) =>
            1f - cosT > 1e-6f ? Mathf.Sqrt(turnAccel * width / (1f - cosT)) : float.PositiveInfinity;

        /// <summary>A turn's speed (model A, ruled 2026-12-03): its approach's times <see cref="Share"/>, no faster than <see cref="Swing"/>
        /// keeps it within the width.</summary>
        public static float TurnSpeed(float approach, float cosT, float turnAccel, float width) =>
            Mathf.Min(approach * Share(cosT), Swing(cosT, turnAccel, width));

        /// <summary>A turn of a <see cref="Plan"/>: where on its line it starts (its first corner, S0) and ends, lined up on the next leg (S1);
        /// its speed V and its approach; the cosine of its angle; its radius R; the path's corners it turns (First to Last).</summary>
        /// <summary>Shrunk: the walkable mesh shrank its radius, and with it its speed; a radius of 0 is a turn in place at its corner (the mesh's,
        /// or a lone corner slower than the played gait can render). Hold: it ends nearer the walk's end than a stop from the pace takes, so the walk holds
        /// its speed past it, never speeding up again into the stop (<see cref="Plan.Limit"/>).</summary>
        /// <summary>A turn of a walk's plan: from S0 to S1 along its line, at V; its path corners First..Last; End, the index in the line of
        /// its end's point (the line's last point when the turn ends on the walk's goal, ruled 2026-12-03, R2).</summary>
        public struct Turn { public float S0, S1, V, Approach, CosT, R; public int First, Last, End; public bool Shrunk, Hold; }

        /// <summary>The slowest speed a body's walk can render (ruled 2026-12-03): its slowest walk clip's natural speed on this body, the
        /// clip's speed scaled by the body's hip height over its actor's and by the clip's stride on the body, as <see cref="SecondFace.Game.People.Pace"/> plays
        /// it, times the walk band's floor rate (<see cref="SecondFace.Game.People.Pace.RateMin"/>, 0.8): below it Pace no longer plays the clip at a cadence of
        /// its own but blends it with the idle, a shuffle, not a walk. A walk's lone corner slower than this is turned in place, and corners
        /// turned as one slower than it a corner less (<see cref="Plan.Of"/>).
        /// It is the floor of the walk band alone: a crouched walk plays the sneak, whose rate has no floor, and has none.</summary>
        public static float WalkFloor(Animator a)
        {
            var c = SecondFace.Game.People.Pace.ClipsOf(a)[0];
            var hip = Mathf.Max(0.3f, SecondFace.Game.People.Pace.Hip(a));
            return SecondFace.Game.People.Pace.RateMin * c.Speed * hip / c.Hip * SecondFace.Game.People.Pace.Stride(c.Name, SecondFace.Game.People.Pace.Female(a));
        }

        /// <summary>
        /// The line a fight's move walks (design (i), ruled 2026-12-02 and 2026-12-03). The battle's planned path, its legs walked straight and
        /// each corner turned outside it, in two arcs from the corner itself (θ + φ, then back φ, at r = v²/turnAccel), landing on the next
        /// leg's line: never inside a corner, since a shortest path's corners are the walls' and the holes' own vertices, with the bake's 2 cm of
        /// slack and then the wall inside them. Corners turning the same way within the turn's radius of the first are turned as one, landing on
        /// the last one's leg (a chamfer's two 44° corners, one of 88°): cos φ = (1 + cos θ + e/r)/2, e the offset of that leg's line outside
        /// the first corner (0 for a lone corner). Each turn's speed is <see cref="TurnSpeed"/> of its approach (the pace, or what the walk
        /// reaches at its acceleration from the turn before or from its start), no faster than the rest of the walk can stop from at
        /// <see cref="Deceleration"/>, and no faster than lets the turn be over before the next corner (the fastest that does, solved exactly:
        /// in closed form for a lone corner, by bisection to the float's step for corners turned as one). The walk is steered along the line
        /// (CombatPresenter: the plan's heading, fed forward) and braked for each turn ahead (<see cref="Limit"/>), at the turn's speed until it
        /// is lined up.
        /// <para>Each turn's arcs stay on the walkable mesh (ruled 2026-12-03): where they leave it, its radius, and with it its speed
        /// (r = v²/turnAccel), shrinks until they fit, to a millimetre (<see cref="MeshStep"/>): a lone corner down to a turn in place on the corner
        /// itself (radius and speed 0: the walk stops on the corner and goes on from rest), corners turned as one down to their single arc, else
        /// turned a corner less. The outside arc swung off the mesh where a leg ran along its edge, and the agent, held on the mesh, cancelled
        /// the velocity toward the line: the walk stood at the edge until it gave up (the stall trace, u38b: the line 0.06 and 0.25 m off the
        /// mesh, no agent or obstacle near).</para>
        /// </summary>
        public sealed class Plan
        {
            /// <summary>The line, sampled (the arcs every <see cref="ArcStep"/> or <see cref="ArcAngle"/>), at the corners' heights.</summary>
            public readonly List<Vector3> Line = new();
            /// <summary>The turns, in order along the line.</summary>
            public readonly List<Turn> Turns = new();
            private readonly List<float> _s = new();
            /// <summary>The arcs' sampling: every <see cref="ArcStep"/> metres or <see cref="ArcAngle"/> radians (10°), the finer.</summary>
            public const float ArcStep = 0.02f, ArcAngle = 0.1745329f;
            /// <summary>The line's length on the ground.</summary>
            public float Length => _s.Count > 0 ? _s[^1] : 0f;
            /// <summary>The radius's precision when a turn is shrunk onto the mesh (m).</summary>
            public const float MeshStep = 0.001f;
            /// <summary>How near its end a turn is passed (m), arcs and in place: there a turn in place goes on from rest.</summary>
            public const float InPlace = 0.001f;

            private void Add(Vector3 p)
            {
                if (Line.Count > 0 && Flat(p - Line[^1]).sqrMagnitude < 1e-10f) return;
                _s.Add(Line.Count == 0 ? 0f : _s[^1] + Flat(p - Line[^1]).magnitude);
                Line.Add(p);
            }

            /// <summary>The plan of a walk on <paramref name="path"/> from the speed <paramref name="v0"/>, at most <paramref name="top"/>,
            /// speeding up at <paramref name="accel"/>, turning at <paramref name="turnAccel"/> within <paramref name="width"/>, its turns on
            /// the mesh <paramref name="walkable"/> reads (a straight step from one point to another on it; none: everywhere); corners turned as
            /// one slower than <paramref name="floor"/>, the slowest the played gait can render (<see cref="WalkFloor"/>; 0: none), turned a corner
            /// less, as on the mesh, and a lone corner slower than it turned in place on that corner, the walk stopping there and going on from
            /// rest (ruled 2026-12-03: a group put in place on its first corner stopped the walk at a slight bend; whatever made it slow, model A, the mesh or the stop
            /// ahead; at near a reversal model A's turn of a few cm/s on a radius under a millimetre was walked as an arc and dithered across the
            /// fold until the walk gave up, the stall trace u41t); and each turn over within a stop's distance from the pace of the walk's end,
            /// top² / (2 <see cref="Deceleration"/>), held to (<see cref="Turn.Hold"/>).</summary>
            public static Plan Of(IReadOnlyList<Vector3> path, float v0, float top, float accel, float turnAccel, float width,
                System.Func<Vector3, Vector3, bool> walkable = null, float floor = 0f)
            {
                var plan = new Plan();
                var pts = new List<Vector3>();
                if (path != null) foreach (var q in path) if (pts.Count == 0 || Flat(q - pts[^1]).sqrMagnitude > 1e-8f) pts.Add(q);
                if (pts.Count == 0) return plan;
                plan.Add(pts[0]);
                var n = pts.Count;
                var cum = new float[n];
                for (var i = 1; i < n; i++) cum[i] = cum[i - 1] + Flat(pts[i] - pts[i - 1]).magnitude;
                var vOut = Mathf.Max(0f, v0);
                var k = 1;
                while (k < n - 1)
                {
                    var dk = Bend(pts, k);
                    if (Mathf.Abs(dk) < 1e-3f || turnAccel <= 0f || width <= 0f) { k++; continue; }
                    var hand = Mathf.Sign(dk);
                    var approach = Mathf.Min(top, Mathf.Sqrt(vOut * vOut + 2f * accel * Flat(pts[k] - plan.Line[^1]).magnitude));
                    var stop = Mathf.Sqrt(2f * Deceleration * (cum[n - 1] - cum[k]));
                    // (the corners turned as one: of the same hand, within the turn's radius of the first, half a turn at most)
                    var j = k; var theta = Mathf.Abs(dk);
                    var v = Speed(approach, theta, turnAccel, width, stop);
                    while (j + 1 < n - 1)
                    {
                        var dn = Bend(pts, j + 1);
                        if (Mathf.Abs(dn) < 1e-3f || Mathf.Sign(dn) != hand || theta + Mathf.Abs(dn) > Mathf.PI || cum[j + 1] - cum[k] >= v * v / turnAccel) break;
                        j++; theta += Mathf.Abs(dn);
                        v = Speed(approach, theta, turnAccel, width, stop);
                    }
                    // (landing on the last corner's leg, over before the next corner; a group that cannot is turned a corner less)
                    Geometry g; var shrunk = false;
                    while (true)
                    {
                        while (!Solve(pts, k, j, hand, theta, v, turnAccel, out v, out g) && j > k) { theta -= Mathf.Abs(Bend(pts, j)); j--; v = Speed(approach, theta, turnAccel, width, stop); }
                        // (its arcs on the walkable mesh, else shrunk onto it; corners turned as one that cannot be, or that are slower than the
                        // played gait can render, are turned a corner less)
                        if (walkable == null || Walks(pts, k, j, g, walkable)) { if (v >= floor || j == k) break; }
                        else { shrunk = true; if (Shrink(pts, k, j, hand, theta, turnAccel, walkable, ref v, ref g) && (v >= floor || j == k)) break; }
                        theta -= Mathf.Abs(Bend(pts, j)); j--; v = Speed(approach, theta, turnAccel, width, stop);
                    }
                    // (a lone corner slower than the played gait can render: turned in place on it; the corners after it planned from rest)
                    if (v < floor) { j = k; theta = Mathf.Abs(dk); v = 0f; g = new Geometry { R = 0f, TEnd = 0f, Points = new List<Vector3>() }; }
                    plan.Add(pts[k]);
                    var t = new Turn { S0 = plan.Length, V = v, Approach = approach, CosT = Mathf.Cos(theta), R = g.R, First = k, Last = j, Shrunk = shrunk };
                    foreach (var q in g.Points) plan.Add(q);
                    t.S1 = plan.Length; t.End = plan.Line.Count - 1;
                    plan.Turns.Add(t);
                    vOut = v; k = j + 1;
                }
                plan.Add(pts[n - 1]);
                // (no speeding up into the stop, ruled 2026-12-03: past a turn over within the distance a stop from the pace takes, the walk
                // could only speed up to brake again, a rise and a fall in its last steps; it holds the turn's speed, or less where the stop asks)
                var hold = top * top / (2f * Deceleration);
                for (var i = 0; i < plan.Turns.Count; i++) { var t = plan.Turns[i]; if (t.R > 0f && plan.Length - t.S1 <= hold) { t.Hold = true; plan.Turns[i] = t; } }
                return plan;
            }

            private static float Speed(float approach, float theta, float turnAccel, float width, float stop) =>
                Mathf.Min(TurnSpeed(approach, Mathf.Cos(theta), turnAccel, width), stop);

            /// <summary>The path's signed bend at corner <paramref name="k"/> on the ground (radians; positive one hand, negative the other).</summary>
            private static float Bend(List<Vector3> pts, int k)
            {
                var a = Flat(pts[k] - pts[k - 1]); var b = Flat(pts[k + 1] - pts[k]);
                return Mathf.Atan2(a.x * b.z - a.z * b.x, a.x * b.x + a.z * b.z);
            }

            private struct Geometry { public float R, TEnd; public List<Vector3> Points; }

            /// <summary>The fastest speed up to <paramref name="top"/> at which the turn from corner <paramref name="k"/> lands on the leg after
            /// corner <paramref name="j"/> and is over before that leg's end, in <paramref name="v"/>, its arcs in <paramref name="g"/>; false when
            /// none does. The turn's end along that leg grows with its radius r = v²/turnAccel: for a lone corner it is r (2 sin φ + sin θ), so
            /// r = room / (2 sin φ + sin θ); for corners turned as one, φ moves with r, and r is bisected down to the float's step.</summary>
            private static bool Solve(List<Vector3> pts, int k, int j, float hand, float theta, float top, float turnAccel, out float v, out Geometry g)
            {
                v = top;
                var room = Flat(pts[j + 1] - pts[j]).magnitude;
                if (!Fit(pts, k, j, hand, theta, top, turnAccel, out g)) return false;
                if (g.TEnd <= room) return true;
                float rTop = Mathf.Max(1e-4f, top * top / turnAccel), r;
                if (j == k)
                {
                    var phi = Mathf.Acos(Mathf.Clamp((1f + Mathf.Cos(theta)) * 0.5f, -1f, 1f));
                    r = Mathf.Min(rTop, room / (2f * Mathf.Sin(phi) + Mathf.Sin(theta)));
                }
                else
                {
                    float lo = 0f, hi = rTop;
                    while (hi - lo > 4f * float.Epsilon * Mathf.Max(1f, hi))
                    {
                        var mid = 0.5f * (lo + hi);
                        if (mid <= lo || mid >= hi) break;
                        if (Fit(pts, k, j, hand, theta, Mathf.Sqrt(mid * turnAccel), turnAccel, out var gm) && gm.TEnd <= room) lo = mid; else hi = mid;
                    }
                    r = lo;
                    if (r <= 0f) return false;
                }
                v = Mathf.Sqrt(r * turnAccel);
                return Fit(pts, k, j, hand, theta, v, turnAccel, out g);
            }

            /// <summary>The two arcs of a turn of <paramref name="theta"/> from corner <paramref name="k"/> at <paramref name="v"/>, landing on
            /// the line of the leg after corner <paramref name="j"/> (in the turn's own frame: x along the leg into k, y to the turn's hand);
            /// false when that line lies farther out than the arcs reach. TEnd: how far past corner j along its leg the turn ends.</summary>
            private static bool Fit(List<Vector3> pts, int k, int j, float hand, float theta, float v, float turnAccel, out Geometry g)
            {
                g = new Geometry { Points = new List<Vector3>() };
                var r = Mathf.Max(1e-4f, v * v / turnAccel); g.R = r;
                var p = pts[k]; var x = Flat(pts[k] - pts[k - 1]).normalized; var y = new Vector3(-x.z, 0f, x.x) * hand;
                var q = Flat(pts[j] - p); float qx = Vector3.Dot(q, x), qy = Vector3.Dot(q, y);
                float ct = Mathf.Cos(theta), st = Mathf.Sin(theta);
                var e = qx * st - qy * ct;
                var cphi = (1f + ct + e / r) * 0.5f;
                if (cphi > 1f + 1e-5f || cphi < -1f) return false;
                var phi = Mathf.Acos(Mathf.Clamp(cphi, -1f, 1f)); var alpha = theta + phi;
                var n1 = Mathf.Max(1, Mathf.Max(Mathf.CeilToInt(r * alpha / ArcStep), Mathf.CeilToInt(alpha / ArcAngle)));
                for (var i = 1; i <= n1; i++) { var a = alpha * i / n1; g.Points.Add(p + x * (r * Mathf.Sin(a)) + y * (r * (1f - Mathf.Cos(a)))); }
                float cx = 2f * r * Mathf.Sin(alpha), cy = r * (1f - 2f * Mathf.Cos(alpha));
                var n2 = Mathf.Max(1, Mathf.Max(Mathf.CeilToInt(r * phi / ArcStep), Mathf.CeilToInt(phi / ArcAngle)));
                for (var i = 1; i <= n2; i++) { var h = alpha - phi * i / n2; g.Points.Add(p + x * (cx - r * Mathf.Sin(h)) + y * (cy + r * Mathf.Cos(h))); }
                g.TEnd = Vector3.Dot(Flat(g.Points[^1] - pts[j]), Flat(pts[j + 1] - pts[j]).normalized);
                return true;
            }

            /// <summary>Whether a turn's arcs <paramref name="g"/> from corner <paramref name="k"/>, as the line samples them, stay on the mesh
            /// <paramref name="walkable"/> reads, and, where they land on the last corner's leg behind that corner, the stretch on to it.</summary>
            private static bool Walks(List<Vector3> pts, int k, int j, Geometry g, System.Func<Vector3, Vector3, bool> walkable)
            {
                var a = pts[k];
                foreach (var q in g.Points) { if (!walkable(a, q)) return false; a = q; }
                return g.TEnd >= 0f || walkable(a, pts[j]);
            }

            /// <summary>The turn from corner <paramref name="k"/> to the leg after corner <paramref name="j"/> shrunk onto the mesh: the largest
            /// radius below the one solved (in <paramref name="g"/>) at which its arcs stay on it and it is over before that leg's end, bisected
            /// to <see cref="MeshStep"/>, its speed sqrt(r turnAccel) in <paramref name="v"/>. A lone corner always fits, at worst turned in place
            /// (radius and speed 0, no arcs); corners turned as one go no smaller than their single arc (φ = 0, r = e / (1 - cos θ)), and false
            /// when that leaves the mesh too.</summary>
            private static bool Shrink(List<Vector3> pts, int k, int j, float hand, float theta, float turnAccel, System.Func<Vector3, Vector3, bool> walkable,
                ref float v, ref Geometry g)
            {
                var room = Flat(pts[j + 1] - pts[j]).magnitude;
                bool Fits(float r, out Geometry gr) => Fit(pts, k, j, hand, theta, Mathf.Sqrt(r * turnAccel), turnAccel, out gr) && gr.TEnd <= room && Walks(pts, k, j, gr, walkable);
                float lo = 0f, hi = g.R;
                var best = new Geometry { R = 0f, TEnd = 0f, Points = new List<Vector3>() };
                if (j > k)
                {
                    var x = Flat(pts[k] - pts[k - 1]).normalized; var y = new Vector3(-x.z, 0f, x.x) * hand; var q = Flat(pts[j] - pts[k]);
                    var e = Vector3.Dot(q, x) * Mathf.Sin(theta) - Vector3.Dot(q, y) * Mathf.Cos(theta);
                    lo = e > 0f ? e / (1f - Mathf.Cos(theta)) : 0f;
                    if (!(lo > 0f) || lo >= hi || !Fits(lo, out best)) return false;
                }
                while (hi - lo > MeshStep) { var mid = 0.5f * (lo + hi); if (Fits(mid, out var gm)) { lo = mid; best = gm; } else hi = mid; }
                g = best; v = lo > 0f ? Mathf.Sqrt(lo * turnAccel) : 0f;
                return true;
            }

            /// <summary>The fastest a body <paramref name="s"/> metres along the line may go for the turns ahead, at most
            /// <paramref name="top"/>: braking to each at <see cref="Deceleration"/>, at its speed from its start until it is lined up; to a turn
            /// in place, a stop on its corner, never past it in a frame of <paramref name="dt"/> (0: unbounded), and on from rest once within
            /// <see cref="InPlace"/> of it; past a turn held to (<see cref="Turn.Hold"/>), at its speed to the end (the caller's stop profile below
            /// it, <see cref="Top"/>: min(V, the stop)).</summary>
            public float Limit(float s, float top, float dt = 0f)
            {
                var lim = top;
                foreach (var t in Turns)
                {
                    if (s > t.S1) { if (t.Hold) lim = Mathf.Min(lim, t.V); continue; }
                    if (t.R <= 0f)
                    {
                        var gap = t.S0 - s;
                        if (gap <= InPlace) continue;
                        lim = Mathf.Min(lim, Mathf.Sqrt(2f * Deceleration * gap));
                        if (dt > 0f) lim = Mathf.Min(lim, gap / dt);
                        continue;
                    }
                    lim = Mathf.Min(lim, s >= t.S0 ? t.V : Mathf.Sqrt(t.V * t.V + 2f * Deceleration * (t.S0 - s)));
                }
                return lim;
            }

            /// <summary>Where a body at <paramref name="at"/> is along the line, read stretch by stretch (ruled 2026-12-03): its nearest point's
            /// distance along it, sought from where it was, <paramref name="from"/>, half a metre back but never behind the start (S0) of the last
            /// turn it entered, and two metres on but never past the end (S1) of the first turn it has not passed; a read within
            /// <see cref="InPlace"/> of that end has passed the turn and is read again on the next stretch from that end, in the same frame; and
            /// never behind where it was. (At a reversal the line folds back on itself: with the window reaching past the turn, the return leg, as near as the leg in, took the body
            /// round 1.45 m before the joint, u35; with the window reaching behind the turn, the leg in, as near as the return leg, held the body at
            /// the joint. Past is one definition for every turn, arcs and in place (ruled 2026-12-03), the one <see cref="Limit"/> releases a
            /// turn in place by: with a read that had to reach the end exactly, a body released a millimetre short of a corner turned in place
            /// set off on the next leg, which, at a turn over a right angle, reads back behind that end, so the turn was never passed and the walk
            /// took no step again, the give-up of u39.)</summary>
            public float Along(Vector3 at, float from)
            {
                while (true)
                {
                    float ahead = from + 2f, entered = float.NegativeInfinity; bool bounded = false, last = false;
                    foreach (var tn in Turns) if (tn.S1 > from) { if (tn.S1 <= ahead) { ahead = tn.S1; bounded = true; last = tn.End == Line.Count - 1; } break; }
                    foreach (var tn in Turns) { if (tn.S0 > from) break; entered = tn.S0; }
                    float best = float.MaxValue, along = from;
                    for (var i = 1; i < Line.Count; i++)
                    {
                        if (_s[i] < from - 0.5f || _s[i] <= entered) continue;
                        if (_s[i - 1] > from + 2f || _s[i - 1] >= ahead) break;
                        var a = Flat(Line[i - 1]); var ab = Flat(Line[i]) - a; var len = _s[i] - _s[i - 1];
                        var t = len > 1e-6f ? Mathf.Clamp01(Vector3.Dot(Flat(at) - a, ab) / (len * len)) : 0f;
                        var d = (Flat(at) - (a + ab * t)).sqrMagnitude;
                        if (d < best) { best = d; along = t >= 1f ? _s[i] : _s[i - 1] + t * len; }
                    }
                    var next = Mathf.Max(from, along);
                    // (a turn whose end is the line's last point has no stretch after it to read on from: it ends on the walk's spot, read as
                    // it is, ruled 2026-12-03, R2; passed within InPlace of it, the plan's remainder read 0 with the body 0.2-0.99 mm short of
                    // the goal and the walk stood there, the 8 "no closer" ends of u50b and u50x)
                    if (!bounded || last || next < ahead - InPlace) return next;
                    from = Mathf.Max(next, ahead);
                }
            }

            /// <summary>Where a frame's step aims, along the line: <paramref name="step"/> metres on from <paramref name="s"/>, but never past
            /// the end (S1) of the first turn not yet passed (ruled 2026-12-03: one frame bound for every turn, arcs and in place, as a turn in
            /// place is never stepped past in a frame, <see cref="Limit"/>); the next frame reads that turn passed (<see cref="Along"/>) and goes
            /// on. (A sneak's arc of a fraction of a millimetre at a reversal was stepped over in one frame at 20 fps onto the return leg, which
            /// at the fold lies on the leg in: the step aimed at the body's own spot and the walk stood, the stall of the offline pre-check.)</summary>
            public float Ahead(float s, float step)
            {
                var to = s + step;
                foreach (var t in Turns) if (t.S1 > s) { to = Mathf.Min(to, t.S1); break; }
                return to;
            }

            /// <summary>Where a frame's step from a body at <paramref name="at"/>, read <paramref name="s"/> metres along, goes (ruled 2026-12-03:
            /// the step follows the line): to the line's point <paramref name="step"/> metres on, never past the end of the first turn not yet
            /// passed (<see cref="Ahead"/>); where that end is nearer the body than the step, the rest of the step, the step less the straight
            /// distance to that end, goes on along the line from it, under the same bound, and the turn is passed: <paramref name="passed"/> is
            /// the last end so passed (else NaN), which the walker records as its read (at a fold the body's place cannot tell the leg in from
            /// the return leg). The point is never further from the body than the step (the straight distance to an end and the line on from
            /// it are at least the straight distance to the point), so a step straight to it runs past nothing. (A straight step of the full
            /// length aimed at an end nearer than it ran past it: up to 7 mm off the line at 20 fps, 4 mm past a fold's tip, the offline
            /// pre-check.)</summary>
            public Vector3 Aim(Vector3 at, float s, float step, out float passed)
            {
                passed = float.NaN; float from = s, rem = step;
                while (true)
                {
                    var to = Ahead(from, rem); var p = At(to);
                    if (to >= from + rem - 1e-6f) return p;
                    var rest = step - Flat(p - at).magnitude;
                    if (rest <= 0f) return p;
                    passed = to; from = to; rem = rest;
                }
            }

            /// <summary>One frame's step of a planned walk (CombatPresenter.Step): the command <paramref name="s"/> held to what the body's
            /// last step <paramref name="vNow"/> reaches at <paramref name="accel"/> over <paramref name="dt"/>, min(left, s x dt) metres along
            /// the line (<see cref="Aim"/>; a turn's end passed is read as <paramref name="along"/>); the move to make, or null under 0.1 mm.</summary>
            public Vector3? Stride(Vector3 at, ref float along, float s, float left, float vNow, float accel, float dt)
            {
                s = Mathf.Min(s, vNow + accel * dt);
                var step = Mathf.Max(0f, Mathf.Min(left, s * dt));
                var d = Aim(at, along, step, out var passed) - at; d.y = 0f;
                if (!float.IsNaN(passed)) along = Mathf.Max(along, passed);
                var flat = new Vector2(d.x, d.z).magnitude;
                if (flat < 1e-4f) return null;
                // (a step that follows the line past a turn's end goes straight to its point, never over the step)
                return d * ((float.IsNaN(passed) ? step : Mathf.Min(step, flat)) / flat);
            }

            /// <summary>The line's point <paramref name="s"/> metres along it.</summary>
            public Vector3 At(float s)
            {
                if (Line.Count == 0) return Vector3.zero;
                if (s <= 0f) return Line[0];
                for (var i = 1; i < Line.Count; i++)
                    if (_s[i] >= s) { var len = _s[i] - _s[i - 1]; return len > 1e-6f ? Vector3.Lerp(Line[i - 1], Line[i], (s - _s[i - 1]) / len) : Line[i]; }
                return Line[^1];
            }
        }

        /// <summary>
        /// The distance a body at <paramref name="at"/> has left to walk on a planned path (ruled 2026-11-28): on the ground, from the
        /// body's nearest point on the path along the path's corners to its end. It is the one definition of a fight move's distance left,
        /// read by the stop's profile (<see cref="Top"/>, <see cref="Legs"/>, through CombatPresenter) and, in its own code, by the fight's
        /// move tests' judge. The agent's remainingDistance is not it: that is the length of the agent's own path in 3D, longer on a slope
        /// and round corners, and with the game braking on it and the judge reading the straight distance to the goal on the ground, 33 of
        /// 72 moves stepped 0.1-4 mm past the profile the judge read in their last half metre (u14).
        /// </summary>
        public static float Left(IReadOnlyList<Vector3> path, Vector3 at)
        {
            if (path == null || path.Count == 0) return 0f;
            if (path.Count == 1) return (Flat(path[0]) - Flat(at)).magnitude;
            var along = Along(path, at, out var total);
            return Mathf.Max(0f, total - along);
        }

        /// <summary>Where a body is along a planned path, on the ground: the distance along it to the path's nearest point to
        /// <paramref name="at"/>; <paramref name="total"/>, the path's own length on the ground.</summary>
        public static float Along(IReadOnlyList<Vector3> path, Vector3 at, out float total)
        {
            float best = float.MaxValue, along = 0f, run = 0f;
            for (var i = 1; i < path.Count; i++)
            {
                var a = Flat(path[i - 1]); var ab = Flat(path[i]) - a; var len = ab.magnitude;
                var t = len > 1e-6f ? Mathf.Clamp01(Vector3.Dot(Flat(at) - a, ab) / (len * len)) : 0f;
                var d = (Flat(at) - (a + ab * t)).sqrMagnitude;
                if (d < best) { best = d; along = run + t * len; }
                run += len;
            }
            total = run;
            return along;
        }

        /// <summary>The distance a planned walk reads as left (CombatPresenter.Profile): the least of the plan's line left from its read
        /// <paramref name="along"/> and, with a present leg <paramref name="now"/>, the joined path's length less the body's place along that
        /// leg (<paramref name="joined"/>: the present leg, then each queued leg after its first point); <paramref name="was"/>, the leg the
        /// body was walking when the present one was begun (null: none or left; dropped here once the body has left it).</summary>
        public static float WalkLeft(Plan plan, float along, ref IReadOnlyList<Vector3> was, IReadOnlyList<Vector3> now, IReadOnlyList<Vector3> joined, Vector3 at)
        {
            var left = plan.Length - along;
            if (now == null || now.Count < 2) { was = null; return left; }
            // (S2, ruled 2026-12-03) the body's place on the whole planned path. A next leg is begun up to a step before its joint (AtJoint), the
            // body still on the leg it was walking <was>: read on the next leg from its start, what is left was short by the body's distance to
            // the joint (u50b3: up to 0.26 m at 83 ms frames). While the body has not left that leg (its place there short of the joint, and no
            // further from it than from the next leg, within InPlace), what is left is its remainder there plus the joined path; once left, the leg is dropped
            // and never read again (at a reversal the two legs lie on one line: the body is held on the corner, within InPlace, before it turns)
            var on = was != null && was.Count >= 2 && Left(was, at) > 0f && Off(was, at) <= Off(now, at) + Plan.InPlace;
            var path = on ? Left(was, at) + Length(joined) : Length(joined) - Along(now, at, out _);
            if (!on || Left(was, at) <= Plan.InPlace) was = null;
            return Mathf.Min(left, Mathf.Max(0f, path));
        }

        /// <summary>A body's distance on the ground from a path (its nearest point on any of the path's stretches).</summary>
        public static float Off(IReadOnlyList<Vector3> path, Vector3 at)
        {
            if (path == null || path.Count == 0) return float.MaxValue;
            if (path.Count == 1) return (Flat(path[0]) - Flat(at)).magnitude;
            var best = float.MaxValue;
            for (var i = 1; i < path.Count; i++)
            {
                var a = Flat(path[i - 1]); var ab = Flat(path[i]) - a; var len = ab.magnitude;
                var t = len > 1e-6f ? Mathf.Clamp01(Vector3.Dot(Flat(at) - a, ab) / (len * len)) : 0f;
                best = Mathf.Min(best, (Flat(at) - (a + ab * t)).sqrMagnitude);
            }
            return Mathf.Sqrt(best);
        }

        /// <summary>A walk's next leg is begun (CombatPresenter.AtJoint): what is left of the present leg <paramref name="now"/> is within
        /// the next frame's step at <paramref name="speed"/> over <paramref name="dt"/>.</summary>
        public static bool AtJoint(IReadOnlyList<Vector3> now, Vector3 at, float speed, float dt) => Left(now, at) <= speed * dt + PlaceholderUnitView.Arrived;

        /// <summary>A planned path's length on the ground.</summary>
        public static float Length(IReadOnlyList<Vector3> path)
        {
            var run = 0f;
            if (path != null) for (var i = 1; i < path.Count; i++) run += (Flat(path[i]) - Flat(path[i - 1])).magnitude;
            return run;
        }

        private static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

        /// <summary>The speed a body's legs are given while it stops (the locomotion's Speed is eased over <paramref name="damp"/>
        /// seconds behind it): the profile's speed that far ahead, so the eased legs come to a stand with the body rather than
        /// <paramref name="damp"/> after it; while it is not braking, its own speed <paramref name="speed"/>.</summary>
        public static float Legs(float speed, float left, float damp) =>
            Mathf.Min(speed, Mathf.Sqrt(2f * Deceleration * Mathf.Max(0f, left - speed * damp)));
    }
}
