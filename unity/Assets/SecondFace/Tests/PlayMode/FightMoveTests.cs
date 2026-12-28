using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SecondFace.Core.Combat;
using SecondFace.Game;
using SecondFace.Game.Play;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SecondFace.Tests
{
    /// <summary>A fight's moves are the battle's (MRC §19.5, 2026-11-28). A watched move once ended with the body 0.4-0.5 m short of its goal
    /// (the routine's stopping distance) and the battle put the unit where the body stopped, so the same fight from the same save and seed
    /// went its own way every time. Now the battle plans from the unit's own place and takes the planned goal, and the body walks all the
    /// way onto it.</summary>
    public class FightMoveTests : IPrebuildSetup
    {
        /// <summary>The places stand as the app has them (run by itself, it played in the committed copies, however old).</summary>
        public void Setup() => new PlacesPlayTests().Setup();

        [UnityTearDown]
        public IEnumerator TearDown() { Combat.Recentres = true; yield return BootTests.Clear(); }

        private static IEnumerator Wait(float s) { var t = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t < s) yield return null; }

        /// <summary>float32's spacing at a coordinate's magnitude (a position rounds to it).</summary>
        private static float FloatStep(float v) { v = Mathf.Abs(v); return v < 1e-30f ? 0f : Mathf.Pow(2f, Mathf.Floor(Mathf.Log(v, 2f)) - 23f); }

        /// <summary>How long a move is watched after its end (s of time, not frames: 30 frames were 1.3 s at the editor's 42-45 ms frames
        /// and ran into the unit's next move), cut short by the same unit's next move (T1, ruled 2026-11-28).</summary>
        private const float AfterSeconds = 0.5f;

        /// <summary>The scatter of a body's step against the speed commanded for it in one frame (m; H1, ruled 2026-12-04): the step read flat,
        /// as the judge reads it, less the commanded speed times the frame's time. Its bound as measured in T55 (relaunch 55): 90 turn steps of
        /// npc_rd_t2's 6 m move, max 7.5 µm, sd 3.7 µm (8-16 float32 steps at 5-6 m from the origin). The synthetic
        /// <see cref="AStepAtAConstantCommandedSpeedIsReadWithinTheJudgesTolerance"/> (T56, relaunch 56) measured the pure scatter over 1000
        /// steps at a constant commanded speed through the game's own chain within 6.27 m of the origin: max 4.04 µm, mean 0.05 µm, sd 2.27 µm.
        /// The bound kept is the real fights' 7.5 µm, above the synthetic's (ruled 2026-12-04, H1 closed). The judge is there to catch a body
        /// visibly braking at a joint: 7.5 µm in a step of 0.14-0.19 m is under 0.01% of the speed, far below anything seen.</summary>
        private const float StepScatter = 7.5e-6f;

        /// <summary>The judge's tolerance on a speed read from one frame's step of time <paramref name="dt"/> against the speed the game
        /// commands (m/s; H1, ruled 2026-12-04): the step's scatter over the frame's time. The judge's turn speed is the game's own (both from
        /// the commanded pace), so no judge-game difference is added (the former JudgeTurnError, 1e-4 m/s, came from the measured approach).</summary>
        private static float SpeedTol(float dt) => StepScatter / Mathf.Max(1e-4f, dt);

        /// <summary>(K2, ruled 2026-12-04) The speed the locomotion's legs play this frame (m/s): each clip the Animator weights on its base
        /// layer at its ground speed on this body at its own cadence (Pace.Nominal's terms: a gait's Speed x its stride x the body's hip over
        /// its actor's; an idle 0), times LocoRate. The clips are told by object, their assets (Motion/&lt;gait&gt;.fbx: every take is named
        /// "Scene"). NaN outside the locomotion (or its fight copy, the stance base), in the base layer's transitions, its own entry and exit, and
        /// whenever the full layer (CombatMotion.FullLayer) weighs anything: then a fight clip is drawn over the legs and its own root motion is
        /// not the legs' speed (O2, ruled 2026-12-04: judged only on frames where the locomotion is what is drawn).</summary>
        private static float Played(Animator a)
        {
            if (a == null || a.runtimeAnimatorController == null || a.IsInTransition(0)) return float.NaN;
            var st = a.GetCurrentAnimatorStateInfo(0);
            if (st.shortNameHash != LocoHash && st.shortNameHash != StanceBaseHash) return float.NaN;
            var full = a.GetLayerIndex(CombatMotion.FullLayer);
            if (full >= 0 && a.GetLayerWeight(full) > 0f) return float.NaN;   // (O2) a fight clip drawn over the locomotion
            var hip = SecondFace.Game.People.Pace.Hip(a); var female = SecondFace.Game.People.Pace.Female(a); var clips = SecondFace.Game.People.Pace.ClipsOf(a);
            var v = 0f;
            foreach (var ci in a.GetCurrentAnimatorClipInfo(0))
            {
                var g = GaitOf(ci.clip); if (g == null) continue;   // an idle
                var c = System.Array.FindIndex(clips, x => x.Name == g);
                if (c < 0) return float.NaN;   // a gait of another set: not this body's blend
                v += ci.weight * clips[c].Speed * SecondFace.Game.People.Pace.Stride(g, female) * Mathf.Max(0.3f, hip) / clips[c].Hip;
            }
            return v * a.GetFloat("LocoRate");
        }
        private static readonly int LocoHash = Animator.StringToHash("Locomotion"), StanceBaseHash = Animator.StringToHash(CombatMotion.StanceBase);
        private static readonly Dictionary<AnimationClip, string> Gaits = new();
        /// <summary>A clip's gait by its asset (Motion/&lt;gait&gt;.fbx), null for any clip that is no gait of any set (an idle).</summary>
        private static string GaitOf(AnimationClip c)
        {
            if (c == null) return null;
            if (Gaits.TryGetValue(c, out var g)) return g;
            var n = System.IO.Path.GetFileNameWithoutExtension(UnityEditor.AssetDatabase.GetAssetPath(c));
            var any = SecondFace.Game.People.Pace.MenSets.Concat(SecondFace.Game.People.Pace.WomenSets).SelectMany(s => s).Any(x => x.Name == n);
            return Gaits[c] = any ? n : null;
        }
        /// <summary>(K2) The judge's bound on the played speed against the body's (m/s): the gate's own per-frame limit on a walking planted
        /// foot's slide (<see cref="HumanMotionGateTests"/>' WalkLimits, W1's Over, cm/s), read from it, not copied: a difference in speed
        /// between the legs and the body is a planted foot sliding at that speed.</summary>
        private static float WalkSlideOver()
        {
            var f = typeof(HumanMotionGateTests).GetField("WalkLimits", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            return ((HumanMotionGateTests.Lim[])f.GetValue(null)).First(l => l.M == "W1").Over / 100f;
        }

        /// <summary>(S3 (ii)) A body's place along the planned path on the ground: the distance along its corners to the nearest point of
        /// their segments.</summary>
        private static float AlongCorners(IReadOnlyList<Vector3> c, Vector3 at)
        {
            float best = float.MaxValue, along = 0f, run = 0f;
            for (var i = 1; i < c.Count; i++)
            {
                var a = new Vector3(c[i - 1].x, 0f, c[i - 1].z); var ab = new Vector3(c[i].x, 0f, c[i].z) - a;
                var t = ab.sqrMagnitude > 1e-12f ? Mathf.Clamp01(Vector3.Dot(at - a, ab) / ab.sqrMagnitude) : 0f;
                var d = (at - (a + ab * t)).magnitude;
                if (d < best) { best = d; along = run + t * ab.magnitude; }
                run += ab.magnitude;
            }
            return along;
        }

        /// <summary>A body's offset from the planned path on the ground (the nearest point of its corners' segments).</summary>
        private static float Lateral(IReadOnlyList<Vector3> c, Vector3 at)
        {
            var best = float.MaxValue;
            for (var i = 1; i < c.Count; i++)
            {
                var a = new Vector3(c[i - 1].x, 0f, c[i - 1].z); var ab = new Vector3(c[i].x, 0f, c[i].z) - a;
                var t = ab.sqrMagnitude > 1e-12f ? Mathf.Clamp01(Vector3.Dot(at - a, ab) / ab.sqrMagnitude) : 0f;
                best = Mathf.Min(best, (at - (a + ab * t)).magnitude);
            }
            return best;
        }

        /// <summary>Each watched move, frame by frame: the body's place on the ground, the frame's time and the locomotion's Speed.</summary>
        private sealed class Move
        {
            /// <summary>(B2) The move's id, from its MoveBegun.</summary>
            public int Id;
            public string Unit; public Vector3 From, Goal; public float Planned; public float Settle = -1f; public bool Done;
            public readonly List<Vector3> At = new(); public readonly List<float> Dt = new(); public readonly List<float> Speed = new(); public readonly List<float> Played = new();
            /// <summary>(L5, ruled 2026-12-04) Each sample's progress along the walk's plan line in force at its frame: the body's place projected
            /// onto the line (<see cref="NearestAlong"/>) less the last sample's on the same line (NaN with no line, or for the first sample).</summary>
            public readonly List<float> Prog = new();
            public Transform Body; public Animator Animator; public int EndAt = -1; public float EndTime = -1f; public bool Cut;
            public readonly List<Vector3> Corners = new();
            /// <summary>F3: walked on into the same unit's next move (<see cref="Next"/>) through its goal, in the frame it ended; its
            /// speed as it began (<see cref="V0"/>: at a joint, the speed it came through it at).</summary>
            public bool Joined; public Move Next; public float V0; public int EndFrame = -1;
            /// <summary>The body's agent's radius and acceleration as the move began (a fallen body may be gone by the judging).</summary>
            public float Radius = 0.28f, TurnAccel = 6f;
            /// <summary>At a joint, the judge's reads of the walkable mesh made in the joint's frame (the mesh the walk found: the carves
            /// change as others move later); the route from its chain's start and that start's speed (as the game plans it).</summary>
            public Dictionary<(Vector3, Vector3), bool> Mesh; public readonly List<Vector3> Route = new(); public float RouteV0;
            /// <summary>The floor of the walk its body plays (<see cref="JudgeFloor"/>, read as it began) and whether it played the sneak
            /// (the animator's Sneak, read each frame of the move), which has none.</summary>
            public float WalkFloor; public bool Sneak;
            /// <summary>The judge's reads of the walkable mesh made as the move began (its turns in place, (a), judged on the mesh it found).</summary>
            public Dictionary<(Vector3, Vector3), bool> BeginMesh;
        }

        /// <summary>The judge's own floor of a body's walk (ruled 2026-12-03, written here apart from Arrival.WalkFloor): the slowest clip of the
        /// walks it plays, at its natural speed on this body (the clip's speed times the body's hip over the clip actor's, times the clip's
        /// stride on the body), times the walk band's floor rate, below which the walk is blended with the idle.</summary>
        private static float JudgeFloor(Animator a)
        {
            if (a == null) return 0f;
            var slowest = SecondFace.Game.People.Pace.ClipsOf(a)[0];
            var scale = Mathf.Max(0.3f, SecondFace.Game.People.Pace.Hip(a)) / slowest.Hip;
            return slowest.Speed * scale * SecondFace.Game.People.Pace.Stride(slowest.Name, SecondFace.Game.People.Pace.Female(a)) * SecondFace.Game.People.Pace.RateMin;
        }
        private static float FloorOf(Move m) => m.Sneak ? 0f : m.WalkFloor;
        private static float PaceOf(Move m) => m.Sneak ? (float)SecondFace.Core.World.Stealth.SneakSpeed : Walker.JogSpeed;
        private static readonly Dictionary<RuntimeAnimatorController, bool> SneakParam = new();
        /// <summary>Whether the animator plays the sneak (its Sneak parameter, where it has one).</summary>
        private static bool Sneaks(Animator a)
        {
            if (a == null || a.runtimeAnimatorController == null) return false;
            if (!SneakParam.TryGetValue(a.runtimeAnimatorController, out var has)) { has = a.parameters.Any(p => p.name == "Sneak" && p.type == AnimatorControllerParameterType.Bool); SneakParam[a.runtimeAnimatorController] = has; }
            return has && a.GetBool("Sneak");
        }

        /// <summary>The judge's own read of the walkable mesh: a straight step from one point to another that meets none of its edges
        /// (NavMesh.Raycast); with <paramref name="seen"/>, answered from a read made there before, else read now (and <paramref name="late"/>
        /// told) and kept.</summary>
        private static System.Func<Vector3, Vector3, bool> Walkable(Dictionary<(Vector3, Vector3), bool> seen, System.Action late = null) =>
            (a, b) =>
            {
                if (seen != null && seen.TryGetValue((a, b), out var known)) return known;
                late?.Invoke();
                var w = !UnityEngine.AI.NavMesh.Raycast(a, b, out _, UnityEngine.AI.NavMesh.AllAreas);
                if (seen != null) seen[(a, b)] = w;
                return w;
            };

        // ---- design (i), written here apart from the game's (Arrival.Plan; ruled 2026-12-02 and 2026-12-03) ---------------------------
        /// <summary>Model A: a turn of cosine <paramref name="cos"/> from the approach <paramref name="approach"/> is taken at approach × (1 - c
        /// (1 - cos θ)/2), no faster than keeps its widest swing, r (1 - cos θ) at r = v²/a, within w: sqrt(a w / (1 - cos θ)).</summary>
        private static float ModelA(float approach, float cos, float a, float w) =>
            Mathf.Min(approach * Mathf.Max(0f, 1f - Arrival.TurnShare * (1f - cos) / 2f), 1f - cos > 1e-6f ? Mathf.Sqrt(a * w / (1f - cos)) : float.PositiveInfinity);

        private static float Bend2(Vector3 a, Vector3 b) => Mathf.Atan2(a.x * b.z - a.z * b.x, a.x * b.x + a.z * b.z);

        /// <summary>The turns of a walk on <paramref name="path"/>: each from its first corner, in two outside arcs (θ + φ, back φ, r = v²/a),
        /// to its end on the last corner's leg; corners of one hand within the turn's radius turned as one (cos φ = (1 + cos θ + e/r)/2, e the
        /// last leg's line's offset outside the first corner); each at model A's speed from its approach (<paramref name="top"/>, or reached
        /// at <paramref name="a"/> from the turn before or <paramref name="v0"/>), no faster than the rest stops from at the stop's
        /// deceleration, nor than lets it end before the next corner (bisected here). With <paramref name="walk"/>, its arcs on the walkable
        /// mesh it reads (ruled 2026-12-03), else its radius, and so its speed, shrunk until they are, to a millimetre: a lone corner down to a
        /// turn in place, corners turned as one down to their single arc, else a corner less. Corners turned as one slower than
        /// <paramref name="floor"/>, the played gait's (ruled 2026-12-03, (a)), are turned a corner less, as on the mesh; a lone corner slower
        /// than it is turned in place, and the corners after it are planned from rest. A
        /// turn of radius over 0 that ends within the distance a stop from <paramref name="pace"/> takes (pace² / (2 x the stop's deceleration);
        /// 0: <paramref name="top"/>) of the walk's end, along the curve, is held to ((b): the walk keeps its speed past it to the stop). Each:
        /// its speed, radius, φ, θ, the straight before it, whether the mesh shrank it, whether it is held to; with <paramref name="ends"/>,
        /// where each lands, along the path's corners.</summary>
        private static List<(float V, float R, float Phi, float Th, float Straight, bool Shrunk, bool Hold)> Turns(IReadOnlyList<Vector3> path, float v0, float top, float a, float w, out float tail,
            System.Func<Vector3, Vector3, bool> walk = null, float floor = 0f, float pace = 0f, List<float> ends = null)
        {
            var res = new List<(float V, float R, float Phi, float Th, float Straight, bool Shrunk, bool Hold)>(); tail = 0f;
            var p = new List<Vector3>(); var hy = new List<float>();
            foreach (var q in path) if (p.Count == 0 || (F(q) - F(p[^1])).sqrMagnitude > 1e-8f) { p.Add(F(q)); hy.Add(q.y); }
            if (p.Count < 2) return res;
            var rest = new float[p.Count]; for (var i = p.Count - 2; i >= 0; i--) rest[i] = rest[i + 1] + (p[i + 1] - p[i]).magnitude;
            var vOut = v0; var at = p[0]; var k = 1;
            while (k < p.Count - 1)
            {
                var d = Bend2(p[k] - p[k - 1], p[k + 1] - p[k]);
                if (Mathf.Abs(d) < 1e-3f) { k++; continue; }
                var approach = Mathf.Min(top, Mathf.Sqrt(vOut * vOut + 2f * a * (p[k] - at).magnitude));
                var stop = Mathf.Sqrt(2f * Arrival.Deceleration * rest[k]);
                float th = Mathf.Abs(d), v = Mathf.Min(ModelA(approach, Mathf.Cos(th), a, w), stop); var j = k;
                while (j + 1 < p.Count - 1)
                {
                    var dn = Bend2(p[j + 1] - p[j], p[j + 2] - p[j + 1]);
                    if (Mathf.Abs(dn) < 1e-3f || Mathf.Sign(dn) != Mathf.Sign(d) || th + Mathf.Abs(dn) > Mathf.PI || rest[k] - rest[j + 1] >= v * v / a) break;
                    j++; th += Mathf.Abs(dn); v = Mathf.Min(ModelA(approach, Mathf.Cos(th), a, w), stop);
                }
                float phi = float.NaN, end = 0f, rr = 0f; var shrunk = false;
                for (; j >= k; j--)
                {
                    var x = (p[k] - p[k - 1]).normalized; var y = new Vector3(-x.z, 0f, x.x) * Mathf.Sign(d); var u = (p[j + 1] - p[j]).normalized; var q = p[j] - p[k];
                    float ct = Mathf.Cos(th), st = Mathf.Sin(th), e = Vector3.Dot(q, x) * st - Vector3.Dot(q, y) * ct, qu = Vector3.Dot(q, u), room = (p[j + 1] - p[j]).magnitude;
                    (float Phi, float End) Of(float r) { var c = (1f + ct + e / r) / 2f; if (c > 1f + 1e-5f || c < -1f) return (float.NaN, float.PositiveInfinity); var f = Mathf.Acos(Mathf.Clamp(c, -1f, 1f)); return (f, r * (2f * Mathf.Sin(f) + st) - qu); }
                    rr = v * v / a; var o = Of(rr);
                    if (float.IsNaN(o.Phi) || o.End > room)
                    {
                        float lo = 0f, hi = rr;
                        for (var it = 0; it < 200 && hi - lo > 1e-7f; it++) { var mid = (lo + hi) / 2f; var mo = Of(mid); if (!float.IsNaN(mo.Phi) && mo.End <= room) lo = mid; else hi = mid; }
                        rr = lo; o = rr > 0f ? Of(rr) : (float.NaN, 0f);
                    }
                    // (the arcs at a radius as the line samples them, every ArcStep or ArcAngle (the body walks the line), at the corner's height,
                    // round the first arc's centre and back round the second's, then on to the last corner where they land behind it: each step read)
                    bool OnMesh(float r, float f, float endAt)
                    {
                        float al = th + f; var c1 = p[k] + y * r; var c2 = c1 + (x * Mathf.Sin(al) - y * Mathf.Cos(al)) * (2f * r);
                        var up = Vector3.up * hy[k]; var prev = p[k] + up;
                        var n1 = Mathf.Max(1, Mathf.Max(Mathf.CeilToInt(r * al / Arrival.Plan.ArcStep), Mathf.CeilToInt(al / Arrival.Plan.ArcAngle)));
                        for (var i = 1; i <= n1; i++) { var ang = al * i / n1; var pt = c1 + (x * Mathf.Sin(ang) - y * Mathf.Cos(ang)) * r + up; if (!walk(prev, pt)) return false; prev = pt; }
                        var n2 = Mathf.Max(1, Mathf.Max(Mathf.CeilToInt(r * f / Arrival.Plan.ArcStep), Mathf.CeilToInt(f / Arrival.Plan.ArcAngle)));
                        for (var i = 1; i <= n2; i++) { var ang = al - f * i / n2; var pt = c2 - (x * Mathf.Sin(ang) - y * Mathf.Cos(ang)) * r + up; if (!walk(prev, pt)) return false; prev = pt; }
                        return endAt >= 0f || walk(prev, p[j] + Vector3.up * hy[j]);
                    }
                    if (!float.IsNaN(o.Phi) || j == k)
                    {
                        phi = float.IsNaN(o.Phi) ? 0f : o.Phi; end = o.End; v = Mathf.Sqrt(rr * a);
                        var fits = walk == null || rr <= 0f || OnMesh(rr, phi, end);
                        if (!fits)
                        {
                            // (off the mesh: shrunk to the largest radius below whose arcs stay on it and end before the next corner, bisected to a
                            // millimetre; a lone corner from 0, a turn in place; corners turned as one from their single arc, r = e / (1 - cos θ))
                            shrunk = true;
                            bool Ok(float r) { var g = Of(r); return !float.IsNaN(g.Phi) && g.End <= room && OnMesh(r, g.Phi, g.End); }
                            float lo2 = j == k ? 0f : e > 0f ? e / (1f - ct) : 0f, hi2 = rr;
                            if (j == k || (lo2 > 0f && lo2 < hi2 && Ok(lo2)))
                            {
                                while (hi2 - lo2 > 0.001f) { var mid = (lo2 + hi2) / 2f; if (Ok(mid)) lo2 = mid; else hi2 = mid; }
                                rr = lo2;
                                if (rr > 0f) { var g2 = Of(rr); phi = g2.Phi; end = g2.End; } else { phi = 0f; end = 0f; }
                                v = Mathf.Sqrt(rr * a);
                                fits = true;
                            }
                        }
                        // (corners turned as one slower than the played gait can render are turned a corner less too, ruled 2026-12-03)
                        if (fits && (v >= floor || j == k)) break;
                    }
                    th -= Mathf.Abs(Bend2(p[j] - p[j - 1], p[j + 1] - p[j])); v = Mathf.Min(ModelA(approach, Mathf.Cos(th), a, w), stop);
                }
                // (a lone corner slower than the played gait can render: turned in place on it)
                if (v < floor) { j = k; th = Mathf.Abs(d); v = 0f; rr = 0f; phi = 0f; end = 0f; }
                res.Add((v, rr, phi, th, (p[k] - at).magnitude, shrunk, false));
                ends?.Add(rest[0] - rest[j] + end);
                at = p[j] + (p[j + 1] - p[j]).normalized * end; vOut = v; k = j + 1;
            }
            tail = (p[^1] - at).magnitude;
            var pc = pace > 0f ? pace : top; var stopDist = pc * pc / (2f * Arrival.Deceleration); var after = tail;
            for (var i = res.Count - 1; i >= 0; i--)
            {
                var t = res[i];
                if (t.R > 0f && after <= stopDist) { t.Hold = true; res[i] = t; }
                after += t.Straight + t.R * (t.Th + 2f * t.Phi);
            }
            return res;
        }

        /// <summary>The planned curve's length (ruled 2026-12-03: the plan is the curve the body walks): the straights and each turn's arcs,
        /// r (θ + 2φ).</summary>
        private static float Curve(IReadOnlyList<Vector3> path, float v0, float top, float a, float w, System.Func<Vector3, Vector3, bool> walk = null, float floor = 0f)
        {
            var len = 0f;
            var turns = Turns(path, v0, top, a, w, out var tail, walk, floor);
            foreach (var t in turns) len += t.Straight + t.R * (t.Th + 2f * t.Phi);
            return len + tail;
        }

        /// <summary>A joint's turns by the judge's own design (i) (F3): from the pace the game commands as the approach into the joint (H1, ruled
        /// 2026-12-04: not the steps' measured top;
        /// no more than it reaches from its start, sqrt(v0² + 2 x 6 m/s² x s)), on the chain's corners ahead as far as they are known, read on
        /// <paramref name="walk"/>, below the floor of the gait it plays turned in place; the walk's top over the move and that reach as well;
        /// and in <paramref name="held"/> the speed of a turn the chain's walk holds to before this joint ((b), the chain's route planned from
        /// its start; none: infinity). The approach no faster than the judge's own route plan brings the walk into the joint from its turn
        /// before it (<see cref="RouteApproach"/>, J1, ruled 2026-12-04).</summary>
        private static List<(float V, float R, float Phi, float Th, float Straight, bool Shrunk, bool Hold)> JointTurns(Move m, System.Func<Vector3, Vector3, bool> walk, out float top, out float reach, out float held)
        {
            var end = Mathf.Clamp(m.EndAt, 1, m.At.Count - 1);
            var walked = 0f; for (var i = 1; i <= end; i++) walked += (m.At[i] - m.At[i - 1]).magnitude;
            // (H1, ruled 2026-12-04) the walk's top and its approach into the joint are the pace the game commands, no more than it reaches
            // from its start: the steps' measured top (3.2001-3.2002 m/s against the pace of 3.2, T55) put the floor above the command
            top = PaceOf(m);
            reach = Mathf.Sqrt(m.V0 * m.V0 + 2f * Walker.Acceleration * walked);
            var approach = Mathf.Min(top, reach);
            var ahead = new List<Vector3> { m.Corners[^2], m.Corners[^1] };
            for (var c = m.Next; c != null; c = c.Joined ? c.Next : null) ahead.AddRange(c.Corners.Skip(1));
            float floor = FloorOf(m), pace = PaceOf(m);
            var route = new List<Vector3>(m.Route); for (var c = m.Next; c != null; c = c.Joined ? c.Next : null) route.AddRange(c.Corners.Skip(1));
            var at = 0f; for (var i = 1; i < m.Route.Count; i++) at += (F(m.Route[i]) - F(m.Route[i - 1])).magnitude;
            var lands = new List<float>(); var rt = Turns(route, m.RouteV0, pace, m.TurnAccel, m.Radius, out _, walk, floor, pace, lands);
            held = float.PositiveInfinity;
            for (var i = 0; i < rt.Count; i++) if (rt[i].Hold && lands[i] <= at + 1e-4f) held = Mathf.Min(held, rt[i].V);
            approach = Mathf.Min(approach, RouteApproach(rt, lands, at, m.TurnAccel));
            return Turns(ahead, approach, approach, m.TurnAccel, m.Radius, out _, walk, floor, pace);
        }

        /// <summary>(J1, ruled 2026-12-04) The speed a walk can bring into its joint by the judge's own route plan (<paramref name="rt"/>, from
        /// the chain's start, with <paramref name="lands"/>: never the game's plan): where the plan has a turn before the joint and its next turn
        /// begins at the joint's corner (<paramref name="at"/> along the route), that earlier turn's speed, on at <paramref name="a"/> over the
        /// joint turn's straight: sqrt(V² + 2 a s), whether the plan turns the joint in an arc or in place. Otherwise (no earlier turn, or
        /// the joint's corner turned as one with corners before it)
        /// infinity, and the approach stays the pace and the reach from the start. Without it the judge took the pace into a joint a body
        /// cannot reach it at: p63t64, 4242A/B npc_rd_t4's 3.41 m move, a 66.4° turn landing at 1.6739 m/s 0.4958 m before the 106.1° joint,
        /// at 6 m/s² sqrt(1.6739² + 2 × 6 × 0.4958) = 2.9583 m/s at most, where the pace's 3.2 needs 0.620 m; the judge's floor there was the
        /// arcs' room's 1.1350, model A from 2.9583 is 1.1027.</summary>
        private static float RouteApproach(List<(float V, float R, float Phi, float Th, float Straight, bool Shrunk, bool Hold)> rt, List<float> lands, float at, float a)
        {
            for (var i = 1; i < rt.Count; i++)
            {
                // (where turn i's first corner stands along the route: the turn before it lands on the leg into that corner, its straight
                // running to it; a turn turned in place lands on its corner)
                var begins = lands[i - 1] + rt[i].Straight;
                if (begins < at - 1e-3f) { if (lands[i] < at - 1e-3f) continue; return float.PositiveInfinity; }
                if (begins > at + 1e-3f) return float.PositiveInfinity;
                return Mathf.Sqrt(rt[i - 1].V * rt[i - 1].V + 2f * a * rt[i].Straight);
            }
            return float.PositiveInfinity;
        }

        private static int NearestSeg(IReadOnlyList<Vector3> c, Vector3 at)
        {
            var best = float.MaxValue; var seg = -1;
            for (var i = 1; i < c.Count; i++)
            {
                var a = F(c[i - 1]); var ab = F(c[i]) - a; var t = ab.sqrMagnitude > 1e-10f ? Mathf.Clamp01(Vector3.Dot(F(at) - a, ab) / ab.sqrMagnitude) : 0f;
                var d = (F(at) - (a + ab * t)).sqrMagnitude; if (d < best) { best = d; seg = i - 1; }
            }
            return seg;
        }

        private static Vector3 Dir(float deg) => new(Mathf.Cos(deg * Mathf.Deg2Rad), 0f, Mathf.Sin(deg * Mathf.Deg2Rad));

        /// <summary>(S2, ruled 2026-12-03 16:25Z and after) A walked-on joint (F3) stepped as the game steps a planned walk (CombatPresenter.Profile
        /// and Step: Arrival.WalkLeft, Top, Plan.Limit, Plan.Stride; the next leg begun at Arrival.AtJoint, the leg the body was on kept as the
        /// presenter keeps it) at frames of 56-83 ms, on no scene: a 7.5 m leg from rest, then a 7° joint before a last leg of 1.5, 1.0 and
        /// 0.8 m, and joints of 120° and 180° before 1.5 m. Every frame the distance left the walk reads is the true remainder from the body's
        /// place (float tolerance; at the joints over 90°, Arrived: a body on the arc outside such a corner has the corner itself as its
        /// nearest point on the path, read as the leg in's end or the last leg's start, 4.9 mm apart offline): the least of the plan's line left and the planned path's, the body's place on the path read forward from
        /// where it was (<see cref="PathAlong"/>). At the 7° joints, the speed of the two steps before the leg's switch
        /// and the two from it is at or above C's floor for each (ruled 2026-12-03): min(the turn's speed, the stop's speed from the step's
        /// true distance left, Arrival.Top), and at or above the walk's own profile at its true place (min(Top at the true remainder, the
        /// plan's Limit, the last step's speed plus the agent's acceleration): an under-read brakes early, before the turn).</summary>
        /// <summary>(S2) The test's own read of a body's place on a planned path, forward from where it was: its nearest points on the path
        /// (within 0.1 mm of the nearest), the first of them not behind <paramref name="from"/> (at a reversal the leg in and the leg out lie on
        /// one line: the body is on the one it has reached).</summary>
        private static float PathAlong(IReadOnlyList<Vector3> path, Vector3 at, float from)
        {
            var c = new List<(float D, float S)>(); var run = 0f;
            for (var i = 1; i < path.Count; i++)
            {
                var a = F(path[i - 1]); var ab = F(path[i]) - a; var len = ab.magnitude;
                var t = len > 1e-6f ? Mathf.Clamp01(Vector3.Dot(F(at) - a, ab) / (len * len)) : 0f;
                c.Add(((F(at) - (a + ab * t)).magnitude, run + t * len)); run += len;
            }
            var best = c.Min(x => x.D);
            var ok = c.Where(x => x.D <= best + 1e-4f && x.S >= from - 1e-5f).Select(x => x.S).DefaultIfEmpty(from).Min();
            return Mathf.Max(from, ok);
        }

        /// <summary>(F2, relaunch 54; C as ruled 2026-12-03 16:45Z) The path a joined walk had left at the START of each step the joint judge
        /// reads: before the joint (the leg in's last two steps) the way from the step's start to the joint plus the rest of the chain
        /// (<paramref name="rest"/>, from the joint); after it (the next leg's first two steps) the rest less the step's start's place along the
        /// next leg's planned path (the previous frame's, read forward). The next leg's first sample is already past the joint (the joint
        /// frame's step crosses it): counted from that sample as if it were the joint, the left read long by that much (0.119 m, T52a).</summary>
        private static List<(string At, int Leg, int I, float Left)> JointLefts(IReadOnlyList<Vector3> atIn, int end, Vector3 goal, float rest,
            IReadOnlyList<Vector3> legOut, IReadOnlyList<Vector3> atOut)
        {
            var r = new List<(string At, int Leg, int I, float Left)>();
            for (var i = Mathf.Max(1, end - 1); i <= end; i++) r.Add(($"step {i - end - 1} before the joint", 0, i, (goal - atIn[i - 1]).magnitude + rest));
            var along = 0f;
            for (var i = 1; i <= 2 && i < atOut.Count; i++)
            {
                along = legOut != null && legOut.Count >= 2 ? PathAlong(legOut, atOut[i - 1], along) : Mathf.Max(along, (F(atOut[i - 1]) - F(goal)).magnitude);
                r.Add(($"step {i} after it", 1, i, Mathf.Max(0f, rest - along)));
            }
            return r;
        }

        /// <summary>(F2, ruled relaunch 54) The joint judge's own read of the path left (C): at each step's start, on a step that crosses a joint.
        /// A 7° joint, the leg out 1.5 m (the rest of the chain); the joint frame's step from 0.05 m before the joint to 0.1188 m past it, so the
        /// next leg's first sample is already past the joint (T52a's case). Before the joint: the way to it plus the rest; after it: the rest less
        /// the step's start's place along the leg out (a body a centimetre off the path read at its nearest point on it).</summary>
        /// <summary>(H1, ruled 2026-12-04) The joint judge's tolerance, measured: one fighter of the seeded tribute fight, freed at its place in
        /// the player's turn, moved at a constant commanded speed (the walk's pace) through the game's own chain as CombatPresenter.Step moves a
        /// planned walk (the agent stopped, its velocity 0, the step s x dt moved at once by NavMeshAgent.Move on the fight's re-centred NavMesh
        /// data), back and forth over a metre of open ground, one step a frame for 1000 frames, the body read flat after every LateUpdate as the
        /// judge reads it. The step's error against s x dt is within <see cref="StepScatter"/> on every step and its mean within a tenth of it
        /// (no bias: the scatter is noise, not braking).</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator AStepAtAConstantCommandedSpeedIsReadWithinTheJudgesTolerance()
        {
            LogAssert.ignoreFailingMessages = true;
            Walkabout walk = null;
            yield return TributeFight(w => walk = w, true, TributeSeeds[0], "the step scatter");
            var c = walk.Combat;
            var t0 = Time.realtimeSinceStartup;
            while (c.Active && !c.PlayersTurn && Time.realtimeSinceStartup - t0 < 300f) yield return null;
            Assert.That(c.PlayersTurn, Is.True, "the player's turn");
            const float s = Walker.JogSpeed, half = 0.5f; const int steps = 1000;
            BattleUnit mover = null; Transform body = null; UnityEngine.AI.NavMeshAgent ag = null; var mid = Vector3.zero; var dir = Vector3.forward;
            // (whoever stands most by themselves: a body that is not on the move is a hole in the walked surface, and one beside the mover's metre may push it off its step. The reading of
            // 2026-12-27 lost three steps of a thousand with a townsperson 1.09 m off; whether that was it is what this tells)
            float Alone(BattleUnit u)
            {
                var b = c.BodyOf(u); if (b == null) return -1f;
                var near = 9f;
                foreach (var x in Object.FindObjectsByType<UnityEngine.AI.NavMeshAgent>(FindObjectsSortMode.None)) if (x.transform != b) near = Mathf.Min(near, F(x.transform.position - b.position).magnitude);
                foreach (var x in Object.FindObjectsByType<UnityEngine.AI.NavMeshObstacle>(FindObjectsSortMode.None)) if (x.transform != b && !x.transform.IsChildOf(b) && x.isActiveAndEnabled) near = Mathf.Min(near, F(x.transform.position - b.position).magnitude);
                return near;
            }
            var alone = 0f;
            foreach (var u in c.Battle.Units.Where(u => u.Alive).OrderByDescending(Alone).ToList())
            {
                alone = Alone(u);
                var bd = c.BodyOf(u); var a = bd != null ? bd.GetComponent<UnityEngine.AI.NavMeshAgent>() : null;
                if (a == null || !a.isActiveAndEnabled || !a.isOnNavMesh) continue;
                yield return Free(c, u);
                var p = bd.position;
                for (var k = 0; k < 8 && mover == null; k++)
                {
                    var d = Quaternion.Euler(0f, 45f * k, 0f) * Vector3.forward;
                    if (!UnityEngine.AI.NavMesh.Raycast(p, p + d * (half + 0.2f), out _, UnityEngine.AI.NavMesh.AllAreas)
                        && !UnityEngine.AI.NavMesh.Raycast(p, p - d * (half + 0.2f), out _, UnityEngine.AI.NavMesh.AllAreas)) { mover = u; body = bd; ag = a; mid = F(p); dir = d; }
                }
                if (mover != null) break;
                Stand(c, u);
            }
            Assert.That(mover, Is.Not.Null, "a fighter with a metre of open ground through its place");
            ag.isStopped = true; ag.velocity = Vector3.zero;
            var reader = new GameObject("step reader").AddComponent<StepReader>(); reader.Body = body;
            var moved = new HashSet<int>(); var clamps = 0; var chainMax = 0.0; var go = dir;
            // (what a frame whose step was lost needs to be understood by: where the Move had put the body, the mesh builds landed so far, who stood nearest; 2026-12-27)
            var after = new Dictionary<int, (Vector3 At, int Builds, string By)>();
            string Nearest()
            {
                UnityEngine.AI.NavMeshAgent one = null; var near = 2f;
                foreach (var x in Object.FindObjectsByType<UnityEngine.AI.NavMeshAgent>(FindObjectsSortMode.None)) { var d = x == ag ? 9f : Vector3.Distance(x.transform.position, body.position); if (d < near) { near = d; one = x; } }
                return one == null ? "nobody within 2 m" : $"{one.name} {near:0.00} m off, its agent {(one.enabled ? "on" : "off")}";
            }
            try
            {
                yield return null;
                while (moved.Count < steps && Time.realtimeSinceStartup - t0 < 1000f)
                {
                    var dt = Time.deltaTime;
                    if (dt > 0f)
                    {
                        var at = F(body.position);
                        if (Vector3.Dot(at - mid, go) + s * dt > half) go = -go;
                        var step = go * (s * dt);
                        ag.Move(step);
                        var took = F(body.position) - at;
                        if ((took - step).magnitude > 1e-4f) clamps++;
                        chainMax = System.Math.Max(chainMax, System.Math.Abs((double)took.magnitude - s * dt));
                        moved.Add(Time.frameCount);
                        after[Time.frameCount] = (F(body.position), walk.Nav.Builds, moved.Count % 20 == 1 ? Nearest() : null);
                    }
                    yield return null;
                }
                yield return null;
                var lost = new List<string>();
                var errs = new List<double>(); var vMax = 0.0; var far = 0f; var dtMin = float.MaxValue; var dtMax = 0f;
                for (var k = 1; k < reader.At.Count; k++)
                {
                    if (!moved.Contains(reader.Frame[k]) || reader.Frame[k - 1] != reader.Frame[k] - 1) continue;
                    var dt = reader.Dt[k]; var e = (double)(reader.At[k] - reader.At[k - 1]).magnitude - (double)(s * dt);
                    errs.Add(e); vMax = System.Math.Max(vMax, System.Math.Abs(e) / dt);
                    if (System.Math.Abs(e) > StepScatter && lost.Count < 8 && after.TryGetValue(reader.Frame[k], out var had))
                    {
                        var by = Enumerable.Range(0, 20).Select(b => after.TryGetValue(reader.Frame[k] - b, out var q) ? q.By : null).FirstOrDefault(q => q != null);
                        lost.Add($"frame {reader.Frame[k]} ({dt * 1000f:0} ms): {e * 1000:0.0} mm; after its Move {(reader.At[k] - had.At).magnitude * 1000f:0.0} mm on, {had.Builds} builds ({(after.TryGetValue(reader.Frame[k] - 1, out var last) ? had.Builds - last.Builds : 0)} new); {by}");
                    }
                    far = Mathf.Max(far, Mathf.Max(Mathf.Abs(reader.At[k].x), Mathf.Abs(reader.At[k].z))); dtMin = Mathf.Min(dtMin, dt); dtMax = Mathf.Max(dtMax, dt);
                }
                var max = errs.Count > 0 ? errs.Max(x => System.Math.Abs(x)) : 0.0; var mean = errs.Count > 0 ? errs.Average() : 0.0;
                var sd = errs.Count > 1 ? System.Math.Sqrt(errs.Sum(x => (x - mean) * (x - mean)) / (errs.Count - 1)) : 0.0;
                var said = $"{errs.Count} steps of {mover.C.Id} ({alone:0.0} m from the nearest other body) at {s} m/s (frames {dtMin * 1000f:0.0}-{dtMax * 1000f:0.0} ms), its place within {far:0.00} m of Unity's origin along x and z: "
                    + $"the step's error against s x dt max {max * 1e6:0.00} µm (the speed's {vMax:0.000000} m/s), mean {mean * 1e6:0.000} µm, sd {sd * 1e6:0.00} µm; at the Move itself max {chainMax * 1e6:0.00} µm; {clamps} step(s) clamped";
                if (lost.Count > 0) said += "; the first past the scatter: " + string.Join("; ", lost);
                Debug.Log("FightMoveTests H1: " + said);
                Assert.That(errs.Count, Is.GreaterThanOrEqualTo(steps), "1000 steps read: " + said);
                Assert.That(clamps, Is.EqualTo(0), "no step clamped by the mesh (else this measures the mesh, not the chain): " + said);
                Assert.That(max, Is.LessThanOrEqualTo(StepScatter), "every step within the judge's scatter: " + said);
                Assert.That(System.Math.Abs(mean), Is.LessThanOrEqualTo(StepScatter / 10.0), "no bias (the mean within a tenth of the scatter): " + said);
            }
            finally { Object.Destroy(reader.gameObject); }
        }

        /// <summary>(H1) A body's place read flat after every LateUpdate, with the frame's time and number.</summary>
        [DefaultExecutionOrder(10000)]
        private sealed class StepReader : MonoBehaviour
        {
            public Transform Body;
            public readonly List<Vector3> At = new(); public readonly List<float> Dt = new(); public readonly List<int> Frame = new();
            private void LateUpdate()
            {
                if (Body == null) return;
                var p = Body.position; At.Add(new Vector3(p.x, 0f, p.z)); Dt.Add(Time.deltaTime); Frame.Add(Time.frameCount);
            }
        }

        /// <summary>(L5) The walks' plan lines in force, by body (<see cref="PlaceholderUnitView.PlanMade"/>).</summary>
        private static readonly Dictionary<Transform, IReadOnlyList<Vector3>> PlanLines = new();
        private static void LineMade(Transform body, IReadOnlyList<Vector3> line) { if (body != null) PlanLines[body] = line; }

        /// <summary>(N3, ruled 2026-12-04) Reads along a line within this (m) of the nearest are one place read on different stretches of the
        /// line (a line folded back on itself at a reversal's joint: its two stretches through the same places).</summary>
        private const float AlongTie = 0.01f;
        /// <summary>(N3, ruled 2026-12-04) The judge's search about the last read along the line (m): back this far, and ahead the body's top
        /// speed over the time since, plus <see cref="AlongMargin"/>.</summary>
        private const float AlongBack = 0.01f, AlongMargin = 0.02f;

        /// <summary>(N3) The line's nearest stretches to a place (flat) between <paramref name="lo"/> and <paramref name="hi"/> along it: each
        /// a least of the distance along the line (a segment's foot of the perpendicular, a corner both its segments end at, or an end of the
        /// span), those within <see cref="AlongTie"/> of the nearest: (distance along, distance off).</summary>
        private static List<(float S, float D)> Nearest(IReadOnlyList<Vector3> line, Vector3 at, float lo, float hi)
        {
            var pieces = new List<(float S, float D, int Where)>();   // where the piece's least is: 0 inside it, -1 at its start, 1 at its end
            var p = F(at); var s = 0f;
            for (var i = 1; i < line.Count; i++)
            {
                var a = F(line[i - 1]); var ab = F(line[i]) - a; var len = ab.magnitude;
                var r0 = Mathf.Max(s, lo); var r1 = Mathf.Min(s + len, hi);
                if (len > 1e-7f && r1 - r0 > 1e-7f)
                {
                    var raw = s + Vector3.Dot(p - a, ab) / len;
                    var where = raw <= r0 ? -1 : raw >= r1 ? 1 : 0;
                    var sm = where < 0 ? r0 : where > 0 ? r1 : raw;
                    pieces.Add((sm, (p - (a + ab * ((sm - s) / len))).magnitude, where));
                }
                s += len;
            }
            var mins = new List<(float S, float D)>();
            for (var k = 0; k < pieces.Count; k++)
            {
                var (sm, d, where) = pieces[k];
                if (where == 0 || (where < 0 && (k == 0 || pieces[k - 1].Where > 0)) || (where > 0 && k == pieces.Count - 1)) mins.Add((sm, d));
            }
            if (mins.Count == 0) return mins;
            var best = mins.Min(m => m.D);
            mins.RemoveAll(m => m.D > best + AlongTie);
            return mins;
        }

        /// <summary>(L5, N3) A place's distance along a line with no read before it on that line (a line new in force: a walk's start, or its
        /// route lengthened by a queued leg, which goes on from where the body is): the nearest, of a fold's stretches the first. A frame's
        /// progress is the difference of two reads on the same line (<see cref="AlongFrom"/>): the chord between two places cut the turn's
        /// arc, 52 um under the line's own length over a step (T57, npc_sh_16), and read a body that did not brake as braking.</summary>
        private static float NearestAlong(IReadOnlyList<Vector3> line, Vector3 at)
        {
            var ms = Nearest(line, at, float.NegativeInfinity, float.PositiveInfinity);
            return ms.Count == 0 ? 0f : ms.Min(m => m.S);
        }

        /// <summary>(N3, ruled 2026-12-04) A place's distance along a line read on from the last read (<paramref name="from"/>,
        /// <paramref name="dt"/> s before), searched only from <see cref="AlongBack"/> behind it to the body's top speed
        /// (<paramref name="top"/>) over dt plus <see cref="AlongMargin"/> ahead, never by the game's Plan.Along; of a fold's stretches
        /// through the place, the nearest ahead of the last read (the line goes forward), else the nearest behind it. The line's nearest
        /// point alone read a body at a reversal's joint on the other stretch (T58: npc_rd_t4, -189 m/s).</summary>
        private static float AlongFrom(IReadOnlyList<Vector3> line, Vector3 at, float from, float top, float dt, out float off, out int stretches)
        {
            var ms = Nearest(line, at, from - AlongBack, from + top * Mathf.Max(0f, dt) + AlongMargin);
            stretches = ms.Count; off = float.NaN;
            if (ms.Count == 0) return from;
            var ahead = ms.Where(m => m.S >= from).ToList();
            var pick = ahead.Count > 0 ? ahead.OrderBy(m => m.S).First() : ms.OrderByDescending(m => m.S).First();
            off = pick.D;
            return pick.S;
        }

        /// <summary>(N3) Each body's last read along its line in force: the judge reads a body once a frame, for every move watching it.</summary>
        private sealed class AlongRead { public IReadOnlyList<Vector3> Line; public Vector3 At; public float S, Time, Prog = float.NaN; public int Frame = -1; public bool Have; public UnityEngine.AI.NavMeshAgent Agent; }
        private static readonly Dictionary<Transform, AlongRead> AlongReads = new();
        /// <summary>(N3) The judge's reads in a fight: those with a fold's two stretches through the place, and those more than 2 cm off the line.</summary>
        private static int AlongFolds, AlongOff; private static float AlongOffMax; private static string AlongOffAt = "";
        /// <summary>(N3) A body's progress along its line in force this frame (NaN with no line, or on its first read on a line).</summary>
        private static float ProgNow(Transform body, Vector3 at)
        {
            if (!AlongReads.TryGetValue(body, out var r)) { r = new AlongRead { Agent = body.GetComponent<UnityEngine.AI.NavMeshAgent>() }; AlongReads[body] = r; }
            if (r.Frame == Time.frameCount) return r.Prog;
            r.Frame = Time.frameCount;
            PlanLines.TryGetValue(body, out var pl);
            var prog = float.NaN;
            if (pl != null && pl.Count >= 2)
            {
                if (r.Have)
                {
                    // (a line new in force: the last place read on it afresh)
                    if (!ReferenceEquals(pl, r.Line)) { r.S = NearestAlong(pl, r.At); r.Line = pl; }
                    var top = Mathf.Max(Walker.JogSpeed, r.Agent != null ? r.Agent.speed : 0f);
                    var s = AlongFrom(pl, at, r.S, top, Time.time - r.Time, out var off, out var n);
                    prog = s - r.S; r.S = s;
                    if (n > 1) AlongFolds++;
                    if (off > 0.02f) { AlongOff++; if (off > AlongOffMax) { AlongOffMax = off; AlongOffAt = $"{body.name} f{Time.frameCount}"; } }
                }
                else { r.Line = pl; r.S = NearestAlong(pl, at); }
            }
            r.Have = pl != null && pl.Count >= 2; r.At = at; r.Time = Time.time; r.Prog = prog;
            return prog;
        }

        /// <summary>(J1, ruled 2026-12-04) The joint judge's floor is no faster than a walk can bring into its joint from the turn before it, by
        /// the judge's own route plan: p63t64's 106.1° joint 0.4958 m after a 66.4° turn landing at 1.6739 m/s (at 6 m/s² 2.9583 m/s at most,
        /// below the pace's 3.2), and sharp joints at other distances after an earlier turn: each joint turn at no more than model A from that
        /// reachable approach (a 110° joint of the other hand, 0.3 to 1.2 m after a 60° turn). A joint with no turn before it keeps the floor from the pace and the reach from the start, as before.</summary>
        [Test]
        public void AJointsFloorIsNoFasterThanTheWalkReachesFromItsTurnBefore()
        {
            const float w = 0.28f, a = 6f, floor = 0.927f;
            var jog = Walker.JogSpeed;
            List<(float V, float R, float Phi, float Th, float Straight, bool Shrunk, bool Hold)> Judge(List<Vector3> inTo, List<Vector3> outOf, out Move m)
            {
                m = new Move { Unit = "j1", V0 = 0f, RouteV0 = 0f, Radius = w, TurnAccel = a, WalkFloor = floor, Sneak = false };
                m.Corners.AddRange(inTo); m.Route.AddRange(inTo); m.At.AddRange(inTo); m.EndAt = inTo.Count - 1;
                var n = new Move { Unit = "j1" }; n.Corners.AddRange(outOf); m.Next = n; m.Joined = true;
                return JointTurns(m, null, out _, out _, out _);
            }
            // p63t64's move and the move after its joint, as recorded
            var t64 = new List<Vector3> { new(-1f, 0f, 3f), new(-3f, 0f, 3.6278f), new(-3.4439f, 0f, 3.4439f), new(-3.9941f, 0f, 2.8117f) };
            var t64n = new List<Vector3> { t64[^1], new(-3.4439f, 0f, 2.5561f), new(0.0974f, 0f, 0.9383f) };
            var cases = new List<(string Name, List<Vector3> In, List<Vector3> Out)> { ("p63t64", t64, t64n) };
            foreach (var s in new[] { 0.3f, 0.5f, 0.8f, 1.2f })
            {
                var c1 = Vector3.zero; var j = c1 + Dir(60f) * s;
                // (the joint of the other hand: corners of one hand this close would be turned as one)
                cases.Add(($"{s} m after a 60° turn", new List<Vector3> { -Dir(0f) * 6f, c1, j }, new List<Vector3> { j, j + Dir(-50f) * 0.6f, j + Dir(-50f) * 0.6f + Dir(-10f) * 3f }));
            }
            foreach (var (name, inTo, outOf) in cases)
            {
                var jt = Judge(inTo, outOf, out var m);
                var route = new List<Vector3>(inTo); route.AddRange(outOf.Skip(1));
                var lands = new List<float>(); var rt = Turns(route, 0f, jog, a, w, out _, null, floor, jog, lands);
                Assert.That(rt.Count, Is.GreaterThanOrEqualTo(2), $"{name}: a turn before the joint and the joint's");
                var reachable = Mathf.Sqrt(rt[0].V * rt[0].V + 2f * a * rt[1].Straight);
                var th = Mathf.Abs(Bend2(inTo[^1] - inTo[^2], outOf[1] - outOf[0]));
                var most = ModelA(Mathf.Min(jog, reachable), Mathf.Cos(th), a, w);
                Debug.Log($"FightMoveTests J1: {name}: the turn before {rt[0].V:0.0000} m/s, {rt[1].Straight:0.0000} m to the joint, reachable {reachable:0.0000} m/s; the joint's floor {jt[0].V:0.0000} (model A from it {most:0.0000})");
                Assert.That(jt[0].V, Is.LessThanOrEqualTo(most + 1e-4f), $"{name}: the joint's floor no faster than model A from the approach reachable from the turn before");
                if (name == "p63t64")
                {
                    Assert.That(rt[0].V, Is.EqualTo(1.6739f).Within(1e-3f), "p63t64: the 66.4° turn's speed");
                    Assert.That(rt[1].Straight, Is.EqualTo(0.4958f).Within(1e-3f), "p63t64: its landing to the joint");
                    Assert.That(reachable, Is.EqualTo(2.9583f).Within(1e-3f), "p63t64: at 6 m/s², sqrt(1.6739² + 2 × 6 × 0.4958)");
                    Assert.That(jt[0].V, Is.EqualTo(1.1027f).Within(1e-3f), "p63t64: model A from 2.9583 (the arcs' room's 1.1350 above it)");
                }
            }
            // no turn before the joint: the approach from the pace and the reach from the start, the floor as before (J1 adds nothing)
            {
                var j = Vector3.zero; var inTo = new List<Vector3> { -Dir(0f) * 6f, j };
                var outOf = new List<Vector3> { j, j + Dir(110f) * 0.6f, j + Dir(110f) * 0.6f + Dir(30f) * 3f };
                var jt = Judge(inTo, outOf, out var m);
                var approach = Mathf.Min(jog, Mathf.Sqrt(2f * Walker.Acceleration * 6f));
                var before = Turns(new List<Vector3> { inTo[^2], inTo[^1], outOf[1], outOf[2] }, approach, approach, a, w, out _, null, floor, jog);
                Debug.Log($"FightMoveTests J1: no turn before: the joint's floor {jt[0].V:0.0000}, the pace's {before[0].V:0.0000}");
                Assert.That(jt[0].V, Is.EqualTo(before[0].V).Within(1e-6f), "no turn before the joint: the floor from the pace and the reach, as before");
            }
        }

        /// <summary>(L5) The judge's progress over a step that straddles a turn's arc is the line's own length between the two places (within
        /// float), where the chord between them is shorter.</summary>
        [Test]
        public void AStepThatStraddlesAnArcIsReadAlongTheLine()
        {
            const float w = 0.28f, a = 6f, jog = Walker.JogSpeed;
            var path = new List<Vector3> { new(-6f, 0f, 0f), Vector3.zero, new(0f, 0f, 6f) };
            var plan = Arrival.Plan.Of(path, jog, jog, a, a, w);
            Assert.That(plan.Turns.Count, Is.EqualTo(1), "one turn");
            var tn = plan.Turns[0];
            Assert.That(tn.S1 - tn.S0, Is.GreaterThan(0.1f), "an arc to straddle");
            Vector3 At(float s)
            {
                var acc = 0f;
                for (var i = 1; i < plan.Line.Count; i++)
                {
                    var len = F(plan.Line[i] - plan.Line[i - 1]).magnitude;
                    if (acc + len >= s) return Vector3.Lerp(F(plan.Line[i - 1]), F(plan.Line[i]), len > 0f ? (s - acc) / len : 0f);
                    acc += len;
                }
                return F(plan.Line[^1]);
            }
            const float step = 0.17f;   // (a frame's step at a jog, about T57's 0.1705 m)
            foreach (var (s0, what) in new[] { (tn.S0 - step / 2f, "over the arc's start"), ((tn.S0 + tn.S1 - step) / 2f, "within the arc"), (tn.S1 - step / 2f, "over the arc's end") })
            {
                var p0 = At(s0); var p1 = At(s0 + step);
                var s0r = NearestAlong(plan.Line, p0); var prog = AlongFrom(plan.Line, p1, s0r, jog, step / jog, out _, out _) - s0r;
                var chord = (p1 - p0).magnitude;
                Debug.Log($"FightMoveTests L5: a step {what}: along the line {step:0.0000000} m, the judge's progress {prog:0.0000000}, the chord {chord:0.0000000} (short by {(step - chord) * 1e6f:0.0} um)");
                Assert.That(prog, Is.EqualTo(step).Within(2e-5f), $"a step {what}: its progress is the line's length between the places");
                Assert.That(chord, Is.LessThan(step), $"a step {what}: the chord cuts the arc");
            }
        }

        /// <summary>(N3, ruled 2026-12-04) A walk that turns back on its own line (a reversal: the line folded at a joint, its two stretches
        /// through the same places) is read along the line through the fold, at 60 and 22 frames a second: each step's progress is the line's
        /// own length walked, where the line's nearest point alone read the way back as the way out.</summary>
        [Test]
        public void AWalkThatTurnsBackOnItsLineIsReadAlongTheLine()
        {
            var o = new Vector3(12f, 0f, -7f); var x = new Vector3(1f, 0f, 0f); var z = new Vector3(0f, 0f, 1f);
            var cases = new (string What, List<Vector3> Line, int Fold)[]
            {
                ("folded at its joint", new List<Vector3> { o, o + 1.56f * x, o }, 1),
                ("folded, its way back 3 mm aside", new List<Vector3> { o, o + 1.56f * x, o + 0.003f * z }, 1),
                ("folded after a bend", new List<Vector3> { o, o + x, o + 1.5f * x + 0.5f * z, o + x, o - 0.2f * z }, 2),
            };
            var nearestWrong = 0;
            foreach (var (what, line, fold) in cases)
            foreach (var dt in new[] { 1f / 60f, 0.045f })
            {
                var len = new List<float> { 0f };
                for (var i = 1; i < line.Count; i++) len.Add(len[^1] + F(line[i] - line[i - 1]).magnitude);
                Vector3 At(float s)
                {
                    for (var i = 1; i < line.Count; i++)
                        if (s <= len[i] || i == line.Count - 1) return Vector3.Lerp(F(line[i - 1]), F(line[i]), Mathf.Clamp01((s - len[i - 1]) / Mathf.Max(1e-7f, len[i] - len[i - 1])));
                    return F(line[^1]);
                }
                // the walk: from rest at 6 m/s² to a jog, stopped on the fold and still there 10 frames (turned in place), then on to the end
                const float acc = 6f, top = Walker.JogSpeed;
                var ss = new List<float> { 0f }; var v = 0f;
                foreach (var goal in new[] { len[fold], len[^1] })
                {
                    while (goal - ss[^1] > 1e-6f)
                    {
                        v = Mathf.Min(Mathf.Min(top, v + acc * dt), Mathf.Sqrt(2f * acc * (goal - ss[^1])));
                        ss.Add(Mathf.Min(goal, ss[^1] + Mathf.Max(v, 1e-3f) * dt));
                    }
                    v = 0f; for (var k = 0; k < 10; k++) ss.Add(goal);
                }
                var read = NearestAlong(line, At(ss[0])); var worst = 0f; var worstAt = 0; var wrong = 0;
                for (var i = 1; i < ss.Count; i++)
                {
                    var now = AlongFrom(line, At(ss[i]), read, top, dt, out _, out _);
                    var err = Mathf.Abs((now - read) - (ss[i] - ss[i - 1]));
                    if (err > worst) { worst = err; worstAt = i; }
                    if (Mathf.Abs(NearestAlong(line, At(ss[i])) - NearestAlong(line, At(ss[i - 1])) - (ss[i] - ss[i - 1])) > 0.01f) wrong++;
                    read = now;
                }
                nearestWrong += wrong;
                Debug.Log($"FightMoveTests N3: {what} at {dt * 1000f:0.0} ms frames: {ss.Count} reads, the judge's worst {worst * 1e6f:0.0} um (read {worstAt}, the fold at {len[fold]:0.000} m), the nearest point alone wrong by over 1 cm on {wrong}");
                Assert.That(worst, Is.LessThan(2e-5f), $"{what} at {dt * 1000f:0.0} ms frames: each step read as the line's length walked");
                Assert.That(Mathf.Abs(read - len[^1]), Is.LessThan(1e-4f), $"{what}: the walk read to the line's end");
            }
            Assert.That(nearestWrong, Is.GreaterThan(0), "the nearest point alone misreads the way back (else the folds prove nothing)");
        }

        [Test]
        public void TheJointJudgeReadsTheLeftAtEachStepsStart()
        {
            const float rest = 1.5f, past = 0.1188f, step = 0.14f, tol = 1e-4f;
            var d = new Vector3(Mathf.Sin(7f * Mathf.Deg2Rad), 0f, Mathf.Cos(7f * Mathf.Deg2Rad));
            var joint = Vector3.zero;
            var legOut = new List<Vector3> { joint, joint + d * rest };
            var atIn = new List<Vector3> { new(0f, 0f, -0.42f), new(0f, 0f, -0.23f), new(0f, 0f, -0.05f), joint + d * past };
            var atOut = new List<Vector3> { joint + d * past, joint + d * (past + step), joint + d * (past + 2f * step) };
            var lefts = JointLefts(atIn, atIn.Count - 1, joint, rest, legOut, atOut);
            var want = new[] { 0.23f + rest, 0.05f + rest, rest - past, rest - past - step };
            Debug.Log("FightMoveTests: the joint judge's lefts " + string.Join("; ", lefts.Select(l => $"{l.At} {l.Left:0.0000}")));
            Assert.That(lefts.Count, Is.EqualTo(want.Length), "two steps before the joint and two after it");
            for (var k = 0; k < want.Length; k++) Assert.That(lefts[k].Left, Is.EqualTo(want[k]).Within(tol), $"{lefts[k].At}: the path left at the step's start");
            Assert.That(lefts[1].I, Is.EqualTo(atIn.Count - 1), "the step that crosses the joint is read from its start before it");
            var side = new Vector3(d.z, 0f, -d.x) * 0.01f;
            var off = JointLefts(atIn, atIn.Count - 1, joint, rest, legOut, new List<Vector3> { atOut[0] + side, atOut[1] + side, atOut[2] });
            Assert.That(off[2].Left, Is.EqualTo(rest - past).Within(tol), "a centimetre off the path: its place along it");
            Assert.That(off[3].Left, Is.EqualTo(rest - past - step).Within(tol), "a centimetre off the path: its place along it");
        }

        [Test]
        public void S2AWalkedOnJointReadsItsTrueRemainderAndKeepsItsSpeed()
        {
            const float w = 0.28f, a = 6f, jog = Walker.JogSpeed, tol = 2e-5f, vTol = 1e-3f;
            var bad = new List<string>(); var reads = 0; var under = 0; var worstLeft = 0f; var brakes = 0; var early = 0;
            var runs = new List<(string Name, System.Func<int, float> Dt)> { ("56 ms", _ => 0.056f), ("83 ms", _ => 0.083f), ("56/83 ms", k => k % 2 == 0 ? 0.056f : 0.083f) };
            foreach (var seed in new[] { 1, 2, 3, 4, 5 })
            {
                var rng = new System.Random(seed); var dts = new float[800];
                for (var i = 0; i < dts.Length; i++) dts[i] = 0.056f + 0.027f * (float)rng.NextDouble();
                runs.Add(($"56-83 ms, seed {seed}", k => dts[k]));
            }
            var summary = new List<string>();
            foreach (var (deg, last) in new[] { (7f, 1.5f), (7f, 1.0f), (7f, 0.8f), (120f, 1.5f), (180f, 1.5f) })
            {
                var leg1 = new List<Vector3> { -Dir(0f) * 7.5f, Vector3.zero };
                var leg2 = new List<Vector3> { Vector3.zero, Dir(deg) * last };
                var route = new List<Vector3>(leg1) { leg2[1] };
                var plan = Arrival.Plan.Of(route, 0f, jog, a, a, w);
                Assert.That(plan.Turns.Count, Is.EqualTo(1), $"the {deg}° joint is one turn");
                var turn = plan.Turns[0];
                var caseUnder = 0; var caseWorst = 0f; var slowest = float.MaxValue; var slowestAt = "";
                foreach (var (name, dtOf) in runs)
                {
                    var who = $"{deg}°, {last} m, {name}";
                    var at = route[0]; float along = 0f, vNow = 0f;
                    IReadOnlyList<Vector3> now = leg1, was = null; var legs = new List<IReadOnlyList<Vector3>> { leg2 };
                    var joined = new List<Vector3>(route);
                    var speeds = new List<float>(); var floors = new List<float>(); var profs = new List<float>(); var switchAt = -1; var onPath = 0f;
                    for (var k = 0; k < 800; k++)
                    {
                        var dt = dtOf(k);
                        if (legs.Count > 0 && (Arrival.AtJoint(now, at, vNow, dt) || Arrival.Left(now, at) <= PlaceholderUnitView.Arrived))
                        {
                            was = now; now = legs[0]; legs.RemoveAt(0);
                            joined = new List<Vector3>(now); foreach (var l in legs) for (var j = 1; j < l.Count; j++) joined.Add(l[j]);
                            switchAt = speeds.Count;
                        }
                        along = plan.Along(at, along);
                        var left = Arrival.WalkLeft(plan, along, ref was, now, joined, at);
                        onPath = PathAlong(route, at, onPath);
                        var path = Arrival.Length(route) - onPath;
                        var truth = Mathf.Min(plan.Length - along, path);
                        reads++;
                        var err = Mathf.Abs(left - truth);
                        if (err > (deg > 90f ? PlaceholderUnitView.Arrived : tol))
                        {
                            under++; caseUnder++; caseWorst = Mathf.Max(caseWorst, err); worstLeft = Mathf.Max(worstLeft, err);
                            if (bad.Count < 24) bad.Add($"{who}, frame {k}{(switchAt == speeds.Count ? " (the next leg begun)" : "")}: left read {left:0.00000} m, the true remainder {truth:0.00000} m ({(left - truth) * 1000f:0.0} mm; the body {Arrival.Left(leg1, at) * 1000f:0.0} mm before the joint)");
                        }
                        if (legs.Count == 0 && plan.Length - along <= 1e-4f) break;
                        var s = Mathf.Min(Arrival.Top(jog, left, dt), plan.Limit(along, jog, dt));
                        var prof = Mathf.Min(Mathf.Min(Arrival.Top(jog, truth, dt), plan.Limit(along, jog, dt)), vNow + a * dt);
                        var m = plan.Stride(at, ref along, s, left, vNow, a, dt);
                        var took = 0f;
                        if (m.HasValue) { at += m.Value; took = new Vector2(m.Value.x, m.Value.z).magnitude; }
                        vNow = took / dt; speeds.Add(vNow); floors.Add(Mathf.Min(turn.V, Arrival.Top(jog, truth, dt))); profs.Add(prof);
                    }
                    Assert.That(switchAt, Is.GreaterThan(1), $"{who}: the joint walked on");
                    if (deg > 10f) continue;
                    for (var i = switchAt - 2; i <= switchAt + 1 && i < speeds.Count; i++)
                    {
                        if (speeds[i] - floors[i] < slowest) { slowest = speeds[i] - floors[i]; slowestAt = $"{name}, step {i - switchAt:+0;-0;0}: {speeds[i]:0.0000} against {floors[i]:0.0000}"; }
                        if (speeds[i] + vTol < profs[i]) { early++; if (bad.Count < 40) bad.Add($"{who}: braked early, step {i - switchAt:+0;-0;0} from the switch at {speeds[i]:0.0000} m/s against the walk's own profile at its true place {profs[i]:0.0000} (C's floor {floors[i]:0.0000})"); }
                        if (speeds[i] + vTol < floors[i]) { brakes++; if (bad.Count < 40) bad.Add($"{who}: braked at its joint, step {i - switchAt:+0;-0;0} from the switch at {speeds[i]:0.0000} m/s against C's floor {floors[i]:0.0000} (the turn's {turn.V:0.0000})"); }
                    }
                }
                summary.Add($"{deg}° {last} m: {caseUnder} reads off (worst {caseWorst * 1000f:0.0} mm){(deg > 10f ? "" : $", the closest over the joint {slowestAt}")}");
            }
            Debug.Log($"S2: {runs.Count} frame sequences x 5 joints, {reads} reads: {under} off the true remainder (worst {worstLeft * 1000f:0.0} mm), {brakes} steps braked under C's floor, {early} under the walk's own profile at its true place. " + string.Join("; ", summary));
            Assert.That(bad, Is.Empty, string.Join("\n", bad));
        }

        /// <summary>Three men of the fight on their feet, enemies first, the one acting left out: those whose slips to either side the battle can
        /// order (a woman's one dodge, the duck, does not move her).</summary>
        private static List<BattleUnit> ThreeMen(Combat c) => c.Battle.Units.Where(x => x.Alive && !x.Female && x != c.Battle.Current && x.C.Stance is null or "stand" or "")
            .OrderByDescending(x => x.Hostile).Take(3).ToList();

        /// <summary>A walk waits for every dodge of a row before it, and goes on over none of them. (It had one bound of 4 s for the whole row, two
        /// and a half seconds each: a man struck at three times walked off in his second dodge, his feet let go of in the middle of it.)</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator AWalkWaitsForEveryDodgeOfTheRowBeforeIt()
        {
            LogAssert.ignoreFailingMessages = true;
            Walkabout walk = null;
            yield return TributeFight(w => walk = w, weak: false, seed: TributeSeeds[0]);
            var c = walk.Combat; var b = c.Battle;
            var t0 = Time.realtimeSinceStartup;
            while (c.Active && !c.PlayersTurn && Time.realtimeSinceStartup - t0 < 300f) yield return null;
            Assert.That(c.PlayersTurn, Is.True, "the player's turn");
            yield return Wait(1.5f);
            var u = ThreeMen(c).First();
            var v = (SecondFace.Game.Fighting.AnimatedUnitView)typeof(Combat).GetMethod("ViewOf", Np).Invoke(c, new object[] { u });
            var f = v.Fighter; var body = v.Body;
            while (Time.realtimeSinceStartup - t0 < 320f && (f.Bound || f.Deferring)) yield return null;
            Assert.That(f.Bound || f.Deferring, Is.False, "at rest");
            var atBound = SecondFace.Game.Fighting.AnimatedUnitView.UnboundAtBound; var begun = 0;
            void Begins(SecondFace.Game.Fighting.Fighter x, string st, string clip) { if (x == f) begun++; }
            SecondFace.Game.Fighting.Fighter.AppliedRootStarted += Begins;
            var t = Time.time;
            try
            {
                for (var k = 0; k < 3; k++) v.OnMiss(body.position + body.forward, true, b.OrderPlay(u, k == 2 ? "miss_right" : "miss_left"));
                // (what else it can be asked, as it stands by itself)
                var unbound = typeof(SecondFace.Game.Fighting.AnimatedUnitView).GetMethod("Unbound", Np);
                yield return walk.StartCoroutine((IEnumerator)unbound.Invoke(v, unbound.GetParameters().Select((arg, at) => at == 0 ? "walk" : arg.DefaultValue).ToArray()));
            }
            finally { SecondFace.Game.Fighting.Fighter.AppliedRootStarted -= Begins; }
            Debug.Log($"A walk waited {Time.time - t:0.0} s for {begun} dodges; {f.BoundWhy}");
            Assert.That(begun, Is.EqualTo(3), "every dodge of the row begun before the walk");
            Assert.That(f.Bound || f.Deferring, Is.False, "and over");
            Assert.That(Time.time - t, Is.GreaterThan(SecondFace.Game.Fighting.Fighter.DeferBound), "a row longer than the bound of one play");
            Assert.That(SecondFace.Game.Fighting.AnimatedUnitView.UnboundAtBound, Is.EqualTo(atBound), "no walk went on at the bound");
        }

        /// <summary>Blows that miss one body faster than it can dodge them: every dodge the battle ordered begins once, in order, each from the
        /// end of the one before; and whoever falls just then falls once they are over, not after the bound. (Three blows inside one dodge lost
        /// the second's, PlayQueue: a fall waited 4.0 s for it, and the next play started away from its pending play's end.)</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator BlowsThatMissOneBodyInsideOneDodgeAreAllSeenInOrder()
        {
            LogAssert.ignoreFailingMessages = true;
            Walkabout walk = null;
            yield return TributeFight(w => walk = w, weak: false, seed: TributeSeeds[0]);
            var c = walk.Combat; var b = c.Battle;
            var t0 = Time.realtimeSinceStartup;
            while (c.Active && !c.PlayersTurn && Time.realtimeSinceStartup - t0 < 300f) yield return null;
            Assert.That(c.PlayersTurn, Is.True, "the player's turn");
            yield return Wait(1.5f);
            var viewOf = typeof(Combat).GetMethod("ViewOf", Np);
            var bad = new List<string>(); var cases = 0;
            foreach (var u in ThreeMen(c))
            {
                if (viewOf.Invoke(c, new object[] { u }) is not SecondFace.Game.Fighting.AnimatedUnitView v || v.Fighter == null || v.Body == null) continue;
                var f = v.Fighter; var body = v.Body; var who = u.C.Id;
                var tRest = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - tRest < 8f && (f.Bound || f.Deferring)) yield return null;
                if (f.Bound || f.Deferring) { bad.Add($"{who}: not at rest after 8 s ({f.BoundWhy})"); continue; }
                cases++;
                var fall = cases == 3;   // (the last one falls right after the third blow)
                var asked = new List<int>(); var begun = new List<int>(); var ended = new List<int>(); var falls = new List<float>();
                int unplayed = SecondFace.Game.Fighting.AnimatedUnitView.Unplayed, mis = c.MisChained, atBound = SecondFace.Game.Fighting.AnimatedUnitView.FallsAtBound;
                void Begins(SecondFace.Game.Fighting.Fighter x, string st, string clip) { if (x == f) begun.Add(f.Ordered?.Index ?? -1); }
                void Ends(Combat.ShiftRecord r) { if (r.Unit == u) ended.Add(r.Play); }
                SecondFace.Game.Fighting.Fighter.AppliedRootStarted += Begins; c.ShiftTaken += Ends;
                try
                {
                    for (var k = 0; k < 3; k++)
                    {
                        // (two to one side: the same state twice, which only the play itself tells apart)
                        var play = b.OrderPlay(u, k == 2 ? "miss_right" : "miss_left");
                        Assert.That(play != null && play.Shifts, Is.True, $"{who}: a dodge the battle ordered");
                        asked.Add(play.Index);
                        v.OnMiss(body.position + body.forward, true, play);
                        if (k < 2) yield return Wait(0.2f);
                    }
                    var t = Time.time;
                    if (fall) { u.C.Sheet.Hp = 0; v.OnFall(body.position + body.forward); }
                    while (Time.time - t < 12f && ended.Count < 3) yield return null;
                    t = Time.time;
                    if (fall) { while (Time.time - t < 6f && f.Current != null) yield return null; falls.Add(Time.time - t); }
                    yield return Wait(0.5f);
                }
                finally { SecondFace.Game.Fighting.Fighter.AppliedRootStarted -= Begins; c.ShiftTaken -= Ends; }
                var line = $"{who}: asked {string.Join(" ", asked)}, begun {string.Join(" ", begun)}, ended {string.Join(" ", ended)}{(fall ? $", falling {falls[0]:0.0} s after the last dodge" : "")}";
                Debug.Log("Dodges: " + line);
                if (!begun.SequenceEqual(asked) || !ended.SequenceEqual(asked)) bad.Add(line);
                if (SecondFace.Game.Fighting.AnimatedUnitView.Unplayed != unplayed) bad.Add($"{line}: {SecondFace.Game.Fighting.AnimatedUnitView.Unplayed - unplayed} never played");
                if (c.MisChained != mis) bad.Add($"{line}: {c.MisChained - mis} started away from the end of the one before");
                if (SecondFace.Game.Fighting.AnimatedUnitView.FallsAtBound != atBound || fall && falls[0] >= 1f) bad.Add($"{line}: the fall waited out the bound");
            }
            Assert.That(cases, Is.EqualTo(3), "three bodies struck at" + (bad.Count > 0 ? ": " + string.Join("; ", bad) : ""));
            Assert.That(bad, Is.Empty, string.Join("\n", bad));
        }

        /// <summary>One who ends his turn on a play the battle ordered is carved at the hand-over like everybody else, on the play's end, so the
        /// next one's way goes round him (two walks of a story's fights went through such a body, and stopped at its hole when the play was
        /// over). In the raiders' fight each of up to three bodies, freed as the one acting is, has a dodge ordered and is stood by the fight's own
        /// Stand, once with the dodge under way and once before it has begun: carved at once on the battle's place, the body not moved by it
        /// and its agent off; the dodge over, the body on that place.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator WhoEndsHisTurnOnAPlayIsCarvedAtItsEndAtOnce()
        {
            LogAssert.ignoreFailingMessages = true;
            Walkabout walk = null;
            yield return TributeFight(w => walk = w, weak: false, seed: TributeSeeds[0]);
            var c = walk.Combat; var b = c.Battle;
            var t0 = Time.realtimeSinceStartup;
            while (c.Active && !c.PlayersTurn && Time.realtimeSinceStartup - t0 < 300f) yield return null;
            Assert.That(c.PlayersTurn, Is.True, "the player's turn");
            yield return Wait(1.5f);
            var viewOf = typeof(Combat).GetMethod("ViewOf", Np);
            var bad = new List<string>(); var cases = 0;
            foreach (var u in ThreeMen(c))
            {
                if (viewOf.Invoke(c, new object[] { u }) is not SecondFace.Game.Fighting.AnimatedUnitView v || v.Fighter == null || v.Body == null) continue;
                var f = v.Fighter; var body = v.Body;
                foreach (var begun in new[] { true, false })
                {
                    var tRest = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - tRest < 8f && (f.Bound || f.Deferring)) yield return null;
                    var who = $"{u.C.Id}, the dodge {(begun ? "under way" : "not begun")}";
                    if (f.Bound || f.Deferring) { bad.Add($"{who}: not at rest after 8 s ({f.BoundWhy})"); continue; }
                    cases++;
                    yield return Free(c, u);
                    var play = b.OrderPlay(u, begun ? "miss_left" : "miss_right");
                    Assert.That(play != null && play.Shifts, Is.True, $"{who}: a dodge the battle ordered");
                    if (begun)
                    {
                        v.OnMiss(body.position + body.forward, true, play);
                        var t = Time.time;
                        while (Time.time - t < 2f && f.Applying == null) yield return null;
                        if (f.Applying == null) { bad.Add($"{who}: never under way"); continue; }
                        yield return Wait(0.1f);
                    }
                    var at = body.position;
                    Stand(c, u);
                    var moved = (body.position - at).magnitude; var ag = body.GetComponent<UnityEngine.AI.NavMeshAgent>();
                    var line = $"{who}: carved {c.Carved(u)}, the body moved {moved * 1000f:0.0} mm by it, its agent {(ag != null && ag.enabled ? "on" : "off")}";
                    if (!c.Carved(u) || moved > 1e-3f || ag != null && ag.enabled) bad.Add(line);
                    if (!begun) v.OnMiss(body.position + body.forward, true, play);
                    var t1 = Time.time;
                    while (Time.time - t1 < 6f && c.Leads(u, out _, out _)) yield return null;
                    yield return Wait(0.3f);
                    var to = SecondFace.Game.World.WorldOrigin.ToUnity(u.PX, body.position.y, u.PZ);
                    var off = new Vector2(body.position.x - to.x, body.position.z - to.z).magnitude;
                    Debug.Log($"FightMoveTests: stood ahead: {line}; the dodge over, the body {off * 1000f:0.0} mm off its place");
                    if (c.Leads(u, out _, out _) || off > 0.01f || !c.Carved(u)) bad.Add($"{who}: the dodge over {!c.Leads(u, out _, out _)}, the body {off * 1000f:0.0} mm off its place, carved {c.Carved(u)}");
                }
            }
            Assert.That(cases, Is.GreaterThanOrEqualTo(4), "bodies stood" + (bad.Count > 0 ? ": " + string.Join("; ", bad) : ""));
            Assert.That(bad, Is.Empty, string.Join("\n", bad));
        }

        /// <summary>(S1, ruled 2026-12-03 16:25Z) The battle's place for an applied play's end is fixed in the frame that play ends, before
        /// any other play can move or turn the body. Constructed in the raiders' fight, in the player's turn, on every fighter: a root-applying
        /// play with a second play deferred over it (miss_right then miss_right; rifle_lower then rifle_raise, played, and asked as the game asks
        /// it, the view's OnAim at a target 60° off), the second asked 3 frames on and 2 frames before the first's cut. For each: the frames of
        /// the deferred play's release, the first play's end and its shift, the body's place and yaw at each; the shift's body within 1 cm and
        /// 0.01° of the first play's end by the clip's data, and no frame between the end and the shift in which the body moved or turned.
        /// (Ruled 2026-12-03 20:20Z) The rifle_lower variants, a play in place since A2 (ii), assert the in-place invariant instead: the body on
        /// its logical place and facing through the lowering, no shift, and the play or turn asked over it applying no root.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator S1AnAppliedPlaysEndIsFixedBeforeAPlayDeferredOverItMovesTheBody()
        {
            LogAssert.ignoreFailingMessages = true;
            Walkabout walk = null;
            // (ruled 2026-12-03 after r51p: unseeded, the fight's Rng came from a new game's clock-seeded state (Rng(): Random ^ TickCount),
            // so the initiative and the whole course differed on every run, and no run could be compared with another; a test that plays a
            // different fight each time is a defect of its own. Seed 7, S4's and OnlyTheFightMoves', fixed in advance, never searched for;
            // from relaunch 51's run on, this seeded fight is its own baseline)
            yield return TributeFight(w => walk = w, weak: false, seed: TributeSeeds[0]);
            var c = walk.Combat; var b = c.Battle;
            var t0 = Time.realtimeSinceStartup;
            while (c.Active && !c.PlayersTurn && Time.realtimeSinceStartup - t0 < 300f) yield return null;
            Assert.That(c.PlayersTurn, Is.True, "the player's turn");
            yield return Wait(1.5f);
            SecondFace.Game.Fighting.Fighter FighterOf(BattleUnit u) { var body = c.BodyOf(u); return body != null ? body.GetComponentInChildren<SecondFace.Game.Fighting.Fighter>() : null; }
            bool Fits(SecondFace.Game.Fighting.Fighter f, string st) { var ms = CombatMotion.State(st); return ms != null && (string.IsNullOrEmpty(ms.Only) || ms.Only == (f.Female ? "f" : "m")); }
            bool Root(SecondFace.Game.Fighting.Fighter f, string st)
            {
                var ms = CombatMotion.State(st); var name = ms?.ClipFor(f.Female); var clip = name != null ? CombatMotion.Clip(name) : null;
                return Fits(f, st) && clip != null && clip.XZ == RootXZ.Apply && !ms.InPlace && AppliedSteps.TryGet(name, st, out var row) && row != null;   // (A2: rifle_lower plays in place)
            }
            var carves = (System.Collections.IDictionary)typeof(Combat).GetField("_carves", Np).GetValue(c);
            var shifting = typeof(Combat).GetMethod("Shifting", Np);
            var viewOf = typeof(Combat).GetMethod("ViewOf", Np);
            var aimingF = typeof(SecondFace.Game.Fighting.AnimatedUnitView).GetField("_aiming", Np);
            var holdingF = typeof(SecondFace.Game.Fighting.AnimatedUnitView).GetField("_holding", Np);
            var subjects = b.Units.Where(x => x.Alive && FighterOf(x) != null).ToList();
            var bad = new List<string>(); var cases = 0; var cutFrames = new Dictionary<(BattleUnit, string), int>();
            // (ruled 2026-12-03 after r46a) the 'play' variant asks rifle_raise on the Fighter directly: it exercises the funnel itself, a play
            // asked at a set frame (3 frames on, 2 before the cut) over a root-applying play; the view's raise (OnAim) comes after its Stood and
            // its turn and cannot be set to a frame, and the 'aim' variant asks it that way, as the game does. The game raises a gun only through
            // the view (OnAim, Hold), which marks it aiming; this direct raise leaves the gun up with the view not aiming, a state of the test's
            // making that the next case's own rifle_lower takes down.
            foreach (var u in subjects)
                foreach (var (first, second, how) in new[] { ("miss_right", "miss_right", "play"), ("rifle_lower", "rifle_raise", "play"), ("rifle_lower", "rifle_raise", "aim") })
                    foreach (var late in new[] { false, true })
                    {
                        var f = FighterOf(u); var body = c.BodyOf(u);
                        var who = $"{u.C.Id} ({(u == c.Acting ? "acting" : "standing")}, carved {carves.Contains(u)}, {f.Arms}) {first} then {second} ({how}, asked {(late ? "2 frames before the cut" : "3 frames on")})";
                        // (ruled 2026-12-03 20:20Z) a first play in place (A2) is not skipped: its case asserts the in-place invariant (below)
                        var inPlace = CombatMotion.State(first)?.InPlace == true;
                        if ((inPlace ? !Fits(f, first) : !Root(f, first)) || !Fits(f, second) || (first.StartsWith("rifle") && f.Arms.ToString() != "Rifle")) { if (!late) Debug.Log($"S1: {who}: skipped (not this body's)"); continue; }
                        if (late && !cutFrames.ContainsKey((u, first))) continue;
                        cases++;
                        // (ruled 2026-12-03 17:45Z (b), restated after r46a) each case isolated from the view's own quiet-timer lowering, which in
                        // r45a played rifle_lower into the next case and was taken for its first play: neither bound nor deferring, and no lowering
                        // pending in the view (the view lowers only while aiming and not holding). Not 'the gun lowered': a held aim (an overwatch,
                        // the game's own rule) and the 'play' variant's direct raise keep the gun up with no lowering to come, and lowering it here
                        // would break the AI's overwatch (r46a: 5 cases never at rest that way).
                        var view = viewOf.Invoke(c, new object[] { u }) as SecondFace.Game.Fighting.AnimatedUnitView;
                        System.Func<bool> noLowering = () => view == null || !((bool)aimingF.GetValue(view) && !(bool)holdingF.GetValue(view));
                        var tRest = Time.realtimeSinceStartup;
                        while (Time.realtimeSinceStartup - tRest < 8f && (f.Bound || f.Deferring || !noLowering())) yield return null;
                        if (f.Bound || f.Deferring || !noLowering()) { bad.Add($"{who}: not at rest after 8 s ({(f.Bound ? f.BoundWhy : "not bound")}, deferring {f.Deferring}, a lowering pending in the view {!noLowering()})"); continue; }
                        if (inPlace)
                        {
                            // (ruled 2026-12-03 20:20Z) a play in place (A2 (ii): rifle_lower). Its premise changed (no longer root-applying), so
                            // the variant asserts the in-place invariant in place of the shift's: the body stays on its logical place (within
                            // OnSpot) and facing (0.01 deg) through the lowering, Shifted is never called for it (no shift, the logical place
                            // kept), and the play or turn asked over it applies no root and takes no shift (the aim's turn turns the body to the
                            // battle's facing, its place kept). Coverage converted, not dropped. The lowering's cut, for the late ask, is read
                            // once on the lowering played alone, which is held to the same invariant.
                            var tol = PlaceholderUnitView.OnSpot + PlaceholderUnitView.StepTolerance;
                            double lx = u.PX, lz = u.PZ; var lf = u.Facing;
                            var shiftsIp = 0;
                            void OnShiftIp(Combat.ShiftRecord r) { if (r.Unit == u) shiftsIp++; }
                            float OffPlace() => FlatTo(body.position, WorldOrigin.ToUnity(u.PX, body.position.y, u.PZ));
                            var p0 = body.position; var y0 = body.eulerAngles.y;
                            float placeMax = OffPlace(), moveMax = 0f, yawMax = 0f, yawStart = double.IsNaN(lf) ? 0f : Mathf.Abs(Mathf.DeltaAngle(y0, (float)lf));
                            int lowerEnd = -1, ipAsk1 = -1, ipAsk2 = -1; var aimDone = how != "aim"; var turning = false;
                            void LookIp()
                            {
                                placeMax = Mathf.Max(placeMax, OffPlace()); moveMax = Mathf.Max(moveMax, FlatTo(body.position, p0));
                                if (!turning) yawMax = Mathf.Max(yawMax, Mathf.Abs(Mathf.DeltaAngle(body.eulerAngles.y, y0)));
                            }
                            IEnumerator AimThen(Vector3 at) { yield return view.OnAim(at); aimDone = true; }
                            c.ShiftTaken += OnShiftIp;
                            try
                            {
                                if (!cutFrames.ContainsKey((u, first)))
                                {
                                    Assert.That(f.Play(first, restart: true), Is.True, $"{who}: {first} played alone");
                                    var a0 = Time.frameCount; var tA = Time.realtimeSinceStartup;
                                    while (Time.realtimeSinceStartup - tA < 6f) { yield return null; LookIp(); if (Time.frameCount > a0 + 1 && !f.Is(first)) break; }
                                    cutFrames[(u, first)] = Time.frameCount - a0;
                                    for (var i = 0; i < 30; i++) { yield return null; LookIp(); }
                                }
                                Assert.That(f.Play(first, restart: true), Is.True, $"{who}: {first} played");
                                ipAsk1 = Time.frameCount;
                                var waitIp = late ? Mathf.Max(1, cutFrames[(u, first)] - 2) : 3;
                                for (var i = 0; i < waitIp; i++) { yield return null; LookIp(); if (lowerEnd < 0 && Time.frameCount > ipAsk1 + 1 && !f.Is(first)) lowerEnd = Time.frameCount; }
                                ipAsk2 = Time.frameCount;
                                if (how == "aim")
                                {
                                    // (as the game asks it, as below: the battle's facing for the aim set and given to the view before OnAim)
                                    var ipAt = body.position + Quaternion.Euler(0f, 60f, 0f) * body.forward * 6f; var ipW = WorldOrigin.ToWorld(ipAt);
                                    view.FaceNext(b.Face(u, ipW.x, ipW.z, aims: true));
                                    turning = true;
                                    walk.StartCoroutine(AimThen(ipAt));
                                }
                                else Assert.That(f.Play(second, restart: true), Is.True, $"{who}: {second} asked");
                                var tB = Time.realtimeSinceStartup;
                                while (Time.realtimeSinceStartup - tB < 6f && !(aimDone && Time.frameCount >= ipAsk2 + 30 && !f.Deferring))
                                {
                                    yield return null; LookIp();
                                    if (lowerEnd < 0 && !f.Is(first)) lowerEnd = Time.frameCount;
                                }
                            }
                            finally { c.ShiftTaken -= OnShiftIp; }
                            var yawEnd = double.IsNaN(u.Facing) ? 0f : Mathf.Abs(Mathf.DeltaAngle(body.eulerAngles.y, (float)u.Facing));
                            var kept = u.PX == lx && u.PZ == lz; var facingKept = u.Facing.Equals(lf);
                            var lineIp = $"{who}: in place (A2): asked f{ipAsk1}/f{ipAsk2}, the lowering left f{lowerEnd} (its cut {cutFrames[(u, first)]} frames on its own); "
                                + $"the body at most {moveMax * 1000f:0.000} mm off its start and {placeMax * 1000f:0.000} mm off its logical place, its yaw {yawStart:0.000} deg off the battle's facing at the start and at most {yawMax:0.000} deg off its start{(how == "aim" ? " until the turn asked" : "")}"
                                + $"{(how == "aim" ? $", the aim {(aimDone ? "done" : "NOT DONE")} and the body {yawEnd:0.000} deg off the battle's facing after it" : "")}; shifts {shiftsIp}; the logical place {(kept ? "kept" : "MOVED")}{(how == "aim" ? "" : facingKept ? ", its facing kept" : ", its facing CHANGED")}";
                            Debug.Log($"S1: {lineIp}");
                            if (moveMax > tol || placeMax > tol || yawMax > 0.01f || yawStart > 0.01f || shiftsIp > 0 || !kept || (how != "aim" && !facingKept) || (how == "aim" && (!aimDone || yawEnd > 0.01f)))
                                bad.Add(lineIp);
                            yield return Wait(2.5f);
                            continue;
                        }
                        int ask1 = -1, ask2 = -1, release = -1, end = -1, shiftF = -1, queued = -1; string cause = null; Combat.ShiftRecord shift = null;
                        Vector3 pRel = default, pEnd = default; float yRel = 0f, yEnd = 0f;
                        var poses = new List<(int F, Vector3 P, float Y, bool Shifted)>();
                        void OnLog(string m, string st, LogType lt)
                        {
                            if (release < 0 && ask2 >= 0 && m.StartsWith($"Fighter: {f.name}'s {second} deferred")) { release = Time.frameCount; pRel = body.position; yRel = body.eulerAngles.y; }
                        }
                        void OnEnd(SecondFace.Game.Fighting.Fighter x, string st, bool intoWalk)
                        {
                            if (x == f && st == first && end < 0 && ask1 >= 0) { end = Time.frameCount; pEnd = body.position; yEnd = body.eulerAngles.y; cause = f.AppliedEndCause; }
                        }
                        void OnShift(Combat.ShiftRecord r) { if (r.Unit == u && r.Why == first && shift == null && end >= 0) { shift = r; shiftF = r.Frame; } }
                        // (A1, Q1 ruled 2026-12-03 20:45Z) a root-applying play is the battle's: ordered at resolution (Battle.OrderPlay, its end
                        // taken then) and played by the view as the fight plays a miss's answer; a play in place is asked of the fighter as before
                        bool Ask(string st)
                        {
                            if (!Root(f, st)) return f.Play(st, restart: true);
                            var ap = b.OrderPlay(u, st);
                            view.OnMiss(body.position + body.forward, true, ap);
                            return ap != null && ap.Shifts;
                        }
                        Application.logMessageReceived += OnLog; SecondFace.Game.Fighting.Fighter.AppliedRootEnded += OnEnd; c.ShiftTaken += OnShift;
                        try
                        {
                            Assert.That(Ask(first), Is.True, $"{who}: {first} played");
                            ask1 = Time.frameCount;
                            var wait = late ? Mathf.Max(1, cutFrames[(u, first)] - 2) : 3;
                            for (var i = 0; i < wait && end < 0; i++) yield return null;
                            ask2 = Time.frameCount;
                            if (how == "aim")
                            {
                                // (ruled 2026-12-03 17:45Z (b)) asked as the game asks it (CombatStage.AttackUnit): the battle's facing for the aim
                                // set (Battle.Face, aims) and given to the view (FaceNext) before OnAim
                                var aimAt = body.position + Quaternion.Euler(0f, 60f, 0f) * body.forward * 6f; var wAt = WorldOrigin.ToWorld(aimAt);
                                view.FaceNext(b.Face(u, wAt.x, wAt.z, aims: true));
                                walk.StartCoroutine(view.OnAim(aimAt));
                            }
                            else Assert.That(Ask(second), Is.True, $"{who}: {second} asked");
                            var t1 = Time.realtimeSinceStartup;
                            while (Time.realtimeSinceStartup - t1 < 6f && (shift == null || Time.frameCount < shiftF + 3))
                            {
                                yield return null;
                                if (queued < 0 && end >= 0 && (bool)shifting.Invoke(c, new object[] { u })) queued = Time.frameCount;
                                if (end >= 0 && poses.Count < 10) poses.Add((Time.frameCount, body.position, body.eulerAngles.y, shift != null));
                            }
                        }
                        finally { Application.logMessageReceived -= OnLog; SecondFace.Game.Fighting.Fighter.AppliedRootEnded -= OnEnd; c.ShiftTaken -= OnShift; }
                        if (!late && end >= 0) cutFrames[(u, first)] = end - ask1;
                        var moved = -1; var movedBy = 0f; var turnedBy = 0f;
                        foreach (var p in poses)
                        {
                            if (p.Shifted) break;
                            var dp = FlatTo(p.P, pEnd); var dy = Mathf.Abs(Mathf.DeltaAngle(p.Y, yEnd));
                            if (dp > 1e-4f || dy > 0.01f) { moved = p.F; movedBy = dp; turnedBy = dy; break; }
                        }
                        var line = $"{who}: asked f{ask1}/f{ask2}, released f{release}{(release >= 0 ? $" (body {pRel.x:0.0000},{pRel.z:0.0000} yaw {yRel:0.000})" : " (never deferred)")}, {first} ended f{end} by {cause} (body {pEnd.x:0.0000},{pEnd.z:0.0000} yaw {yEnd:0.000}), "
                            + $"its clear asked f{queued}, shifted f{shiftF}: {(shift == null ? "no shift" : $"{(shift.Logical ? "logical" : shift.Source)}, the body {shift.Gap * 1000f:0.0} mm and {shift.YawGap:0.000} deg off its place")}"
                            + $"{(moved >= 0 ? $"; the body moved {movedBy * 1000f:0.0} mm and turned {turnedBy:0.000} deg off the end's pose by f{moved}, before the shift" : "")}; poses {string.Join(" ", poses.Select(p => $"f{p.F}:{p.P.x:0.0000},{p.P.z:0.0000},{p.Y:0.000}{(p.Shifted ? "S" : "")}"))}";
                        Debug.Log($"S1: {line}");
                        if (end < 0 || shift == null) bad.Add($"{who}: not all seen (release f{release}, end f{end}, shift {(shift == null ? "none" : $"f{shiftF}")})");
                        else if (!shift.Logical || shift.Gap > 0.01f || shift.YawGap > 0.01f || moved >= 0) bad.Add(line);
                        yield return Wait(2.5f);
                    }
            Debug.Log($"S1: {cases} cases, {bad.Count} failed");
            Assert.That(cases, Is.GreaterThan(0), "a case played");
            Assert.That(bad, Is.Empty, string.Join("\n", bad));
        }

        /// <summary>Design (i), the walked line (ruled 2026-12-02 and 2026-12-03): a lone 44° corner, a 147° one, a chamfer's two 44° corners
        /// 0.1 m apart (turned as one) and a 180° reversal, walked at a jog from a jog with the agent's 6 m/s² and 0.28 m: one turn, at model A's
        /// speed; the line within the width of the path and never inside a corner (inside every leg's line on the turn's hand at once); its
        /// length the curve's, as written here apart. The reversal is also walked (<see cref="WalkAReversal"/>, ruled 2026-12-03).</summary>
        /// <summary>(R2, ruled 2026-12-03) A walk's last arc that ends on its goal (a lone corner whose last leg is shorter than the arc's
        /// landing at the pace, so its radius lands it on the goal) is read to its true remainder: within InPlace of the goal the plan's place
        /// along the line is the body's, not the turn's end (u50x: read passed, the plan's remainder 0 with the body 0.2-0.99 mm short, and the
        /// walk stood there).</summary>
        [Test]
        public void AWalksLastArcEndingOnItsGoalReadsItsTrueRemainder()
        {
            const float w = 0.28f, a = 6f, jog = Walker.JogSpeed;
            var found = 0;
            foreach (var deg in new[] { 30f, 60f, 90f, 120f })
                foreach (var room in new[] { 0.05f, 0.1f, 0.2f, 0.4f })
                {
                    var path = new List<Vector3> { -Dir(0f) * 6f, Vector3.zero, Dir(deg) * room };
                    var plan = Arrival.Plan.Of(path, jog, jog, a, a, w);
                    if (plan.Turns.Count == 0 || plan.Turns[^1].End != plan.Line.Count - 1) continue;
                    found++;
                    foreach (var d in new[] { 0.0002f, 0.0005f, 0.0009f })
                    {
                        var read = plan.Along(plan.At(plan.Length - d), plan.Length - 0.05f);
                        Assert.That(plan.Length - read, Is.EqualTo(d).Within(2e-5f), $"a {deg}° corner, its last leg {room} m: {d * 1000f:0.0} mm short of the goal read {(plan.Length - read) * 1000f:0.000} mm left");
                    }
                }
            Debug.Log($"FightMoveTests: last arcs ending on their goal: {found} of 16");
            Assert.That(found, Is.GreaterThan(0), "a last arc that ends on its goal (none of the cases made one)");
        }

        /// <summary>(R2, ruled 2026-12-03) A turn with a stretch after it is still passed within InPlace of its end (the stall of u39 and u45:
        /// a body released a millimetre short of a corner turned in place, or of an arc's end, reads the turn passed and goes on along the
        /// next stretch): an arc, and a corner turned in place (slower than the gait's floor).</summary>
        [TestCase(44f, 0f), TestCase(120f, 100f)]
        public void ATurnWithAStretchAfterItIsPassedWithinInPlaceOfItsEnd(float deg, float floor)
        {
            const float w = 0.28f, a = 6f, jog = Walker.JogSpeed;
            var path = new List<Vector3> { -Dir(0f) * 6f, Vector3.zero, Dir(deg) * 6f };
            var plan = Arrival.Plan.Of(path, jog, jog, a, a, w, null, floor);
            Assert.That(plan.Turns.Count, Is.EqualTo(1), "one turn");
            var t = plan.Turns[0];
            Assert.That(t.End, Is.LessThan(plan.Line.Count - 1), "a stretch after the turn");
            Assert.That(t.R > 0f, Is.EqualTo(floor <= 0f), floor > 0f ? "turned in place (slower than the floor)" : "an arc");
            foreach (var d in new[] { 0.0002f, 0.0005f, 0.0009f })
            {
                // (an arc: the line's own point d short of its end; a turn in place: on the leg in, d short of the corner)
                var p = t.R > 0f ? plan.At(t.S1 - d) : F(path[1]) - Dir(0f) * d;
                var read = plan.Along(p, Mathf.Max(0f, t.S1 - 0.05f));
                Assert.That(read, Is.GreaterThanOrEqualTo(t.S1), $"{deg}°{(t.R > 0f ? " arc" : " in place")}: {d * 1000f:0.0} mm short of its end not read passed ({read:0.00000} < {t.S1:0.00000})");
            }
        }

        [TestCase(44f, 0f), TestCase(147f, 0f), TestCase(44f, 0.1f), TestCase(180f, 0f)]
        public void AWalkedTurnKeepsOutsideItsCornerWithinTheWidth(float deg, float chamfer)
        {
            const float w = 0.28f, a = 6f, jog = Walker.JogSpeed;
            var path = new List<Vector3> { -Dir(0f) * 6f, Vector3.zero };
            var outDeg = chamfer > 0f ? 2f * deg : deg;
            if (chamfer > 0f) path.Add(Dir(deg) * chamfer);
            path.Add(path[^1] + Dir(outDeg) * 6f);
            var plan = Arrival.Plan.Of(path, jog, jog, a, a, w);
            Assert.That(plan.Turns.Count, Is.EqualTo(1), "one turn (a chamfer's corners as one)");
            var cos = Mathf.Cos(outDeg * Mathf.Deg2Rad);
            Assert.That(plan.Turns[0].V, Is.EqualTo(ModelA(jog, cos, a, w)).Within(1e-4f), "the turn at model A's speed");
            Assert.That(plan.Length, Is.EqualTo(Curve(path, jog, jog, a, w)).Within(2e-3f), "the line as long as the curve");
            var widest = 0f; var inside = 0f;
            foreach (var q in plan.Line)
            {
                widest = Mathf.Max(widest, Lateral(path, q));
                var deep = float.MaxValue;
                for (var i = 1; i < path.Count; i++) { var ab = F(path[i]) - F(path[i - 1]); var ap = F(q) - F(path[i - 1]); deep = Mathf.Min(deep, (ab.x * ap.z - ab.z * ap.x) / ab.magnitude); }
                inside = Mathf.Max(inside, deep);
            }
            Debug.Log($"FightMoveTests: walked turn {deg}° (chamfer {chamfer} m): V {plan.Turns[0].V:0.000} m/s, widest {widest * 1000f:0.0} mm, inside {inside * 1000f:0.00} mm, line {plan.Length:0.000} m");
            Assert.That(widest, Is.LessThanOrEqualTo(w + 1e-4f), "within the width outside the path");
            Assert.That(inside, Is.LessThanOrEqualTo(1e-4f), "never inside a corner");
            if (outDeg < 180f) return;
            // (the return leg on the leg in's line, and 2 cm either side of it, as a battle's path back can lie: u35's npc_rd_t4)
            foreach (var aside in new[] { 0f, 0.02f, -0.02f })
                foreach (var error in new[] { 0f, 0.005f })
                    WalkAReversal(new List<Vector3> { -Dir(0f) * 6f, Vector3.zero, new Vector3(-6f, 0f, aside) }, jog, a, w, error, $"reversal aside {aside * 100f:0} cm, tracking error {error * 1000f:0} mm");
        }

        /// <summary>A reversal walked (ruled 2026-12-03; u35: the read along the line, Plan.Along, took npc_rd_t4 round 1.45 m before its
        /// joint, the return leg as near as the leg in). (1) A body on the leg in, a millimetre either side of it, walked straight to the
        /// joint: never read past the turn while farther than the settle's tolerance from the joint. (2) The presenter's walk, its command
        /// written here apart (CombatPresenter.Profile and Command): every frame toward the line's point a frame's step ahead of the body's
        /// place on it, at the profile's speed (Arrival.Top of the distance left, the plan's Limit, no more than the agent's acceleration
        /// adds), the body off its command by up to <paramref name="error"/> across it each frame (seeded): the body reaches the joint within
        /// the settle's tolerance before it is read past the turn; its place along the line never goes back; the walk completes, with no
        /// frame whose command is nothing (a body held at the joint).</summary>
        private static void WalkAReversal(List<Vector3> path, float jog, float a, float w, float error, string what)
        {
            const float dt = 1f / 60f;
            var plan = Arrival.Plan.Of(path, jog, jog, a, a, w);
            Assert.That(plan.Turns.Count, Is.EqualTo(1), $"{what}: one turn");
            var s1 = plan.Turns[0].S1; var joint = F(path[1]); var tol = PlaceholderUnitView.SettleMax;
            var start = F(path[0]); var dir = (joint - start).normalized; var side = new Vector3(-dir.z, 0f, dir.x); var n = (joint - start).magnitude;
            foreach (var off in new[] { 0.001f, -0.001f })
            {
                var s = 0f;
                for (var x = 0f; x <= n + 1e-4f; x += 0.005f)
                {
                    var p = start + dir * Mathf.Min(x, n) + side * off;
                    var ns = plan.Along(p, s);
                    Assert.That(ns, Is.GreaterThanOrEqualTo(s), $"{what}: the read went back on the leg in");
                    if (ns >= s1) Assert.That((p - joint).magnitude, Is.LessThanOrEqualTo(tol), $"{what}: read past the turn {(p - joint).magnitude:0.000} m before the joint (a body {off * 1000f:0} mm off the leg in)");
                    s = ns;
                }
            }
            var rng = new System.Random(31);
            var body = start; float along = 0f, now = jog, left = plan.Length, passed = float.NaN; int frames = 0, nothing = 0;
            while (frames < 60 * 30)
            {
                frames++;
                var next = plan.Along(body, along);
                Assert.That(next, Is.GreaterThanOrEqualTo(along), $"{what}: the body's place along the line went back at frame {frames}");
                along = next;
                if (float.IsNaN(passed) && along >= s1) passed = (body - joint).magnitude;
                left = plan.Length - along;
                if (left < 1e-3f) break;
                var sp = Mathf.Min(Mathf.Min(Arrival.Top(jog, left, dt), plan.Limit(along, jog)), now + a * dt);
                var d = F(plan.At(along + sp * dt)) - body; var flat = d.magnitude;
                if (flat < 1e-4f) { nothing++; now = 0f; continue; }
                body += d * (sp / flat) * dt; now = sp;
                if (error > 0f) body += new Vector3(-d.z, 0f, d.x) / flat * ((float)(rng.NextDouble() * 2.0 - 1.0) * error);
            }
            Debug.Log($"FightMoveTests: walked reversal ({what}): read past the turn {passed * 1000f:0.0} mm from the joint, {frames * dt:0.00} s, {left:0.000} m left, frames commanded nothing {nothing}");
            Assert.That(passed, Is.LessThanOrEqualTo(tol), $"{what}: turned back {passed:0.000} m from the joint (NaN: never)");
            Assert.That(nothing, Is.EqualTo(0), $"{what}: frames whose command was nothing (held at the joint)");
            Assert.That(left, Is.LessThan(1e-3f), $"{what}: the walk did not complete ({left:0.000} m left after {frames * dt:0.0} s)");
        }

        /// <summary>A move's distance left from <paramref name="at"/> (ruled 2026-11-28, the game's own definition, Arrival.Left, written
        /// here apart): on the ground, from the nearest point of the planned path (the corners the move began with) along its corners
        /// to its end; with no corners, the distance to the goal on the ground.</summary>
        private static float Left(Move m, Vector3 at)
        {
            static Vector3 F(Vector3 v) => new(v.x, 0f, v.z);
            var c = m.Corners;
            if (c.Count < 2) return (F(at) - F(m.Goal)).magnitude;
            float best = float.MaxValue, along = 0f, run = 0f;
            for (var i = 1; i < c.Count; i++)
            {
                var a = F(c[i - 1]); var ab = F(c[i]) - a; var len = ab.magnitude;
                var t = len > 1e-6f ? Mathf.Clamp01(Vector3.Dot(F(at) - a, ab) / (len * len)) : 0f;
                var d = (F(at) - (a + ab * t)).sqrMagnitude;
                if (d < best) { best = d; along = run + t * len; }
                run += len;
            }
            return Mathf.Max(0f, run - along);
        }

        private static Vector3 F(Vector3 v) => new(v.x, 0f, v.z);

        /// <summary>The closest the body's track (the segments between its frames) comes to a point, on the ground.</summary>
        private static float Closest(IEnumerable<Vector3> track, Vector3 p)
        {
            var best = float.MaxValue; Vector3? last = null;
            foreach (var x in track)
            {
                if (last is { } a)
                {
                    var ab = x - a; var t = ab.sqrMagnitude > 1e-12f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
                    best = Mathf.Min(best, (p - (a + ab * t)).magnitude);
                }
                else best = Mathf.Min(best, (p - x).magnitude);
                last = x;
            }
            return best;
        }
        [DefaultExecutionOrder(10000)]
        private sealed class Watch : MonoBehaviour
        {
            public readonly List<Move> Moves = new(); public Move Now;
            /// <summary>(B2) Ends whose id matched no open move of that unit (0 expected).</summary>
            public int Unmatched;
            // (F3: the mover's marks and the rules' height, read from the fight as it runs, by reflection on its private state)
            public Combat C; public readonly List<string> Bad = new(); public int MarkFrames, GoalDiffers, YFrames, YOff;
            public int StandFrames, Pushed; public float StandMax; public string StandWho;
            private const System.Reflection.BindingFlags Np = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            private static readonly System.Reflection.MethodInfo WalkingM = typeof(Combat).GetMethod("Walking", Np);
            private static readonly System.Reflection.FieldInfo MarksAtF = typeof(Combat).GetField("_marksAt", Np), FightersF = typeof(Combat).GetField("_fighters", Np),
                SlotsF = typeof(Combat).GetField("_slots", Np), CountF = typeof(Combat).GetField("_fighterCount", Np), BodiesF = typeof(Combat).GetField("_bodies", Np),
                YsF = typeof(Combat).GetField("_ys", Np), PreviewF = typeof(Combat).GetField("_preview", Np), CarvesF = typeof(Combat).GetField("_carves", Np);
            private void Mover()
            {
                if (C == null || !C.Active || C.Battle?.Current is not { } acting) return;
                if (!(bool)WalkingM.Invoke(C, new object[] { acting }) || PreviewF.GetValue(C) != null) return;
                var bodies = (Dictionary<BattleUnit, Transform>)BodiesF.GetValue(C);
                if (!bodies.TryGetValue(acting, out var body) || body == null) return;
                // the marks: read from the body, never from the goal
                if (MarksAtF.GetValue(C) is Vector3 ma)
                {
                    MarkFrames++;
                    var behind = (F(body.position) - F(ma)).magnitude;
                    if (behind >= (float)Battle.CacheCell + 1e-4f) Bad.Add($"{acting.C.Id}'s marks read {behind:0.000} m behind its body (more than a field cell, {Battle.CacheCell} m)");
                    var fighters = (List<SecondFace.Game.UI.CombatHud.Fighter>)FightersF.GetValue(C); var slots = (List<TurnSlot>)SlotsF.GetValue(C); var count = (int)CountF.GetValue(C);
                    double ax = WorldOrigin.WorldX(ma.x), az = WorldOrigin.WorldZ(ma.z);
                    for (var i = 0; i < count && i < fighters.Count && i < slots.Count; i++)
                    {
                        var u = slots[i].Unit; var f = fighters[i];
                        if (f.Cover == null || u == acting) continue;
                        var cs = C.Battle.CoverAt(acting, ax, az, u, u.PX, u.PZ); var lvl = cs.Level == "half" && cs.HighGround ? "none" : cs.Level;
                        if (f.Cover != lvl) Bad.Add($"{acting.C.Id} walking: {u.C.Id}'s mark {f.Cover}, the cover from the body's place {lvl}");
                        var cg = C.Battle.CoverAt(acting, acting.PX, acting.PZ, u, u.PX, u.PZ); var lg = cg.Level == "half" && cg.HighGround ? "none" : cg.Level;
                        if (lg != lvl) GoalDiffers++;
                    }
                }
                // the rules' height: the NavMesh's at the logical place, whatever the body does (read from the cache the rules read)
                var ys = (System.Collections.IDictionary)YsF.GetValue(C);
                if (ys != null && ys.Contains(acting))
                {
                    var (x, z, y) = ((double X, double Z, float Y))ys[acting];
                    if (x == acting.PX && z == acting.PZ)
                    {
                        YFrames++;
                        var p = WorldOrigin.ToUnity(x, y, z);
                        // (ruled 2026-12-03, P2) a carved unit's height as the rules read it (Combat.PlaceY): its carve's own, kept from before the
                        // carve (inside its own hole the mesh's nearest point is the hole's edge); no wider probe
                        var carves = (System.Collections.IDictionary)CarvesF.GetValue(C);
                        var k = carves != null && carves.Contains(acting) ? carves[acting] : null;
                        if (k != null && (double)k.GetType().GetField("X").GetValue(k) == acting.PX && (double)k.GetType().GetField("Z").GetValue(k) == acting.PZ)
                        {
                            var ky = ((Vector3)k.GetType().GetField("At").GetValue(k)).y;
                            if (Mathf.Abs(ky - y) > 0.002f) Bad.Add($"{acting.C.Id}: the rules' height {y:0.000} is not its carve's {ky:0.000}");
                        }
                        else if (!UnityEngine.AI.NavMesh.SamplePosition(p, out var hit, 0.5f, UnityEngine.AI.NavMesh.AllAreas) || (hit.position - p).magnitude > 0.002f)
                            Bad.Add($"{acting.C.Id}: the rules' height {y:0.000} is not the NavMesh's at its place (nearest mesh point {(hit.hit ? (hit.position - p).magnitude.ToString("0.000") : "none")} m off)");
                        if (Mathf.Abs(body.position.y - y) > 0.02f) YOff++;
                    }
                }
            }
            private void LateUpdate()
            {
                Mover();
                // (2) every standing body on its place (1 cm): nothing pushes it, nothing moves it (the carving build, ruled 2026-12-02)
                if (C != null && C.Active)
                {
                    var (off, who) = C.StandingOff();
                    StandFrames++;
                    if (off > StandMax) { StandMax = off; StandWho = who; }
                    if (off > 0.01f) { Pushed++; Bad.Add($"{who}: a standing body more than 1 cm off its place (pushed or moved)"); }
                }
                foreach (var m in Moves)
                {
                    if (m.Body == null || (m.Done && ((m.Cut && m.At.Count > m.EndAt) || Time.time - m.EndTime > AfterSeconds))) continue;   // (a cut move keeps its end frame)
                    var p = m.Body.position; m.At.Add(new Vector3(p.x, 0f, p.z)); m.Dt.Add(Time.deltaTime);
                    var prNow = ProgNow(m.Body, m.At[^1]); m.Prog.Add(m.At.Count >= 2 ? prNow : float.NaN);   // (L5, N3)
                    m.Speed.Add(m.Animator != null ? m.Animator.GetFloat("Speed") : float.NaN);
                    m.Played.Add(Played(m.Animator));   // (K2)
                    if (!m.Done && Sneaks(m.Animator)) m.Sneak = true;
                }
            }
        }

        /// <summary>Shale's raiders' fight, begun as the same fight's test begins it (the raiders at one hit point, the walker 9 m from
        /// them), without its save: the walkabout once the fight is on.</summary>
        // ---- (S1, ruled 2026-12-03 17:00Z) the body's hold, judged in each fixed fight ---------------------------------------------------
        private static int[] S1Counts()
        {
            var x = new List<int> { SecondFace.Game.Fighting.Fighter.Holds, SecondFace.Game.Fighting.Fighter.HoldsAtBound, SecondFace.Game.Fighting.Fighter.LetGoBound,
                SecondFace.Game.Fighting.Fighter.TurnDeferrals, SecondFace.Game.Fighting.Fighter.HeldMoveBlocked, SecondFace.Game.Fighting.Fighter.GapFrames,
                SecondFace.Game.Fighting.Fighter.GapDeferrals, SecondFace.Game.Fighting.Fighter.RestartsFollowed, SecondFace.Game.Fighting.Fighter.RestartPops,
                SecondFace.Game.Fighting.Fighter.LayerEnds, SecondFace.Game.Fighting.Fighter.HeldApplyingAtShift,
                SecondFace.Game.Fighting.AnimatedUnitView.TurnWaits, SecondFace.Game.Fighting.AnimatedUnitView.TurnWaitFrames, SecondFace.Game.Fighting.AnimatedUnitView.WalkWaits,
                SecondFace.Game.Fighting.AnimatedUnitView.WalkWaitFrames, SecondFace.Game.Fighting.AnimatedUnitView.UnboundAtBound, SecondFace.Game.Fighting.AnimatedUnitView.EndTurnsCancelled };
            x.AddRange(SecondFace.Game.Fighting.Fighter.HoldHist);
            return x.ToArray();
        }

        private static void S1Judge(string tag, int[] a, int[] z, List<string> bad)
        {
            int D(int i) => z[i] - a[i];
            var hist = string.Join(" ", Enumerable.Range(17, 8).Select(i => $"{(i - 17 == 7 ? "7+" : (i - 17).ToString())}:{D(i)}"));
            Debug.Log($"FightMoveTests S1: {tag}: {D(0)} holds (frames {hist}; the game's longest {SecondFace.Game.Fighting.Fighter.HoldMaxFrames} frames, {SecondFace.Game.Fighting.Fighter.HoldMaxSecs * 1000f:0} ms), "
                + $"{D(1)} at the bound; {D(2)} let-go while bound; {D(3)} root plays deferred over a turn; {D(4)} frames held with a root state; cut-to-end gap {D(5)} frames over {D(6)} deferrals; "
                + $"{D(7)} restarts followed, {D(8)} popped; {D(9)} cut by layer; {D(10)} held with a play applying at the shift; turns waited {D(11)} ({D(12)} frames), walks {D(13)} ({D(14)} frames), "
                + $"{D(15)} at the bound; {D(16)} end turns cancelled; hold ends {string.Join(", ", SecondFace.Game.Fighting.Fighter.HoldEnds.Select(kv => $"{kv.Key} {kv.Value}"))}");
            if (D(1) > 0) bad.Add($"{tag}: {D(1)} hold(s) let go at the bound, never shifted (S1)");
            if (D(2) > 0) bad.Add($"{tag}: {D(2)} full-layer let-go(s) while the body was bound (S1, guard 3)");
            if (D(8) > 0) bad.Add($"{tag}: {D(8)} same-state restart(s) popped on their first frame (S1)");
            if (D(9) > 0) bad.Add($"{tag}: {D(9)} play(s) cut by the layer letting go (S1)");
            if (D(10) > 0) bad.Add($"{tag}: {D(10)} held bod(ies) with a play applying at the shift (S1)");
            if (D(15) > 0) bad.Add($"{tag}: {D(15)} turn(s) or walk(s) went on at the bound without their body (S1)");
        }

        /// <summary>(S4, ruled 2026-12-03 16:25Z) The fixed seeds of the fights that were unseeded (a finding in one was not reproducible):
        /// OnlyTheFightMoves... the first, AnAppliedClipsEnd... the second; each logged at its fight's start.</summary>
        private static readonly uint[] TributeSeeds = { 7u, 20261202u };

        internal static IEnumerator TributeFight(System.Action<Walkabout> done, bool weak = true, uint? seed = null, string who = null)
        {
            Bootstrap boot = null;
            yield return BootTests.Boot(x => boot = x);
            var walk = boot.Walkabout;
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            var g = walk.Game;
            if (weak) foreach (var id in new[] { "npc_rd_t1", "npc_rd_t2", "npc_rd_t3", "npc_rd_t4" }) g.Npcs[id] = new SecondFace.Core.State.NpcSave { Hp = 1 };
            g.SetFlag("tribute_day", true);
            walk.Settle();
            var t0 = Time.realtimeSinceStartup;
            Townsperson raider = null;
            while (Time.realtimeSinceStartup - t0 < 60f && (raider = walk.People.StandingPeople.FirstOrDefault(p => p != null && p.Def != null && p.Def.Id == "npc_rd_t1")) == null) { PartyTests.Quiet(walk); yield return null; }
            Assert.That(raider, Is.Not.Null, "the raiders came");
            var near = raider.transform.position + (walk.Walker.transform.position - raider.transform.position).normalized * 9f;
            if (UnityEngine.AI.NavMesh.SamplePosition(near, out var nh, 4f, UnityEngine.AI.NavMesh.AllAreas) && walk.Walker.GoTo(nh.position))
            {
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 60f && walk.Walker.Goal != null) { PartyTests.Quiet(walk); yield return null; }
            }
            yield return Wait(3f);
            PartyTests.Quiet(walk);
            if (seed.HasValue) g.RngState = seed.Value;   // (S4: the fight from a fixed seed)
            g.SetFlag("tribute_fight", true);
            walk.Settle();
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 30f && !walk.Combat.Active) { PartyTests.Quiet(walk); if (!walk.Busy) walk.Combat.Check(true); yield return Wait(0.5f); }
            Assert.That(walk.Combat.Active, Is.True, "the fight began");
            if (seed.HasValue) Debug.Log($"FightMoveTests SEED: {who} fought from the fixed seed {seed.Value}; the fight began at f{Time.frameCount}");
            done(walk);
        }

        // ---- the carving build (ruled 2026-12-02) ------------------------------------------------------------------------------

        private const System.Reflection.BindingFlags Np = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;

        /// <summary>A unit moved out of its turn (the tests' own moves) freed as the fight frees the one acting: its carve cleared, the clear
        /// waited for, its agent back on its place.</summary>
        private static IEnumerator Free(Combat c, BattleUnit u)
        {
            typeof(Combat).GetMethod("Uncarve", Np).Invoke(c, new object[] { u });
            yield return (IEnumerator)typeof(Combat).GetMethod("Unstood", Np).Invoke(c, new object[] { u });
        }

        /// <summary>The unit carved again at its place, as the fight's hand-over carves it.</summary>
        private static void Stand(Combat c, BattleUnit u) => typeof(Combat).GetMethod("Stand", Np).Invoke(c, new object[] { u });

        private static float FlatTo(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return (a - b).magnitude; }

        /// <summary>The carving build's moves (ruled 2026-12-02). (1) A move past a standing fighter goes round its carve on the agent's own
        /// path: the battle's planned corners are the agent's own (1 cm); the body keeps within its own radius of them and never comes closer
        /// to the standing body than their two radii; the metres walked are the planned path's (within 5 %), which the AP spent paid for; the
        /// standing body stays within 1 cm of its place. (5) A melee move to the spot next to a standing enemy succeeds, ending within a
        /// blow's reach of it (Rules.MeleeReach, the fist's) and no closer than their two radii. Both by the fight's own move (Combat.MoveUnit,
        /// by reflection) in the player's turn, for an ally the AI moves, freed and carved again as the fight does.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator AMovePastAStandingFighterGoesRoundItsCarveAndAMeleeMoveEndsInReach()
        {
            LogAssert.ignoreFailingMessages = true;
            Walkabout walk = null;
            yield return TributeFight(w => walk = w);
            var c = walk.Combat;
            var t0 = Time.realtimeSinceStartup;
            while (c.Active && !c.PlayersTurn && Time.realtimeSinceStartup - t0 < 300f) yield return null;
            Assert.That(c.PlayersTurn, Is.True, "the player's turn");
            var b = c.Battle;
            var moveM = typeof(Combat).GetMethod("MoveUnit", Np);
            var controlled = (HashSet<BattleUnit>)typeof(Combat).GetField("_controlled", Np).GetValue(c);
            foreach (var h in b.Units.Where(h => h.Hostile)) h.Watch = null;
            var begun = new List<(BattleUnit U, Vector3 Goal, float Planned, List<Vector3> Corners, int Id)>(); var ended = new List<(BattleUnit U, int Id)>();
            void Begun(BattleUnit u, Transform body, Vector3 from, Vector3 goal, float planned, IReadOnlyList<Vector3> corners, int move) => begun.Add((u, goal, planned, corners.ToList(), move));
            void Ended(BattleUnit u, Transform body, Vector3 goal, int move) => ended.Add((u, move));
            bool EndedOf(BattleUnit u) => ended.Any(x => x.U == u);
            // (B2, ruled 2026-12-03 19:40Z) the begin a unit's end pairs with, by the move's id
            (BattleUnit U, Vector3 Goal, float Planned, List<Vector3> Corners, int Id) Paired(BattleUnit u)
            {
                var id = ended.First(x => x.U == u).Id;
                var bs = begun.Where(x => x.U == u && x.Id == id).ToList();
                Assert.That(bs.Count, Is.EqualTo(1), $"{u.C.Id}'s move end (id {id}) pairs with one begin by its id (B2)");
                return bs[0];
            }
            c.MoveBegun += Begun; c.MoveEnded += Ended;
            var allies = b.Units.Where(u => !u.Hostile && u.InFight && u.Alive && !controlled.Contains(u)).ToList();
            Assert.That(allies.Count, Is.GreaterThanOrEqualTo(1), "an ally the AI moves");
            // (1) the case built (ruled 2026-12-02: u29's fight had no ally with a standing fighter 2-5 m off): an ally and a standing fighter
            // whose spot 3 m from it on the ally's side the ally reaches in one move at its most AP (ruled 2026-12-02 after u31: a band of
            // 1.5-7 m apart found none, the nearest pair 7.83 m); the ally put there by the fight's own move, the goal 2.5 m past the standing
            // fighter on the line from that spot through it (each sampled within 0.5 m, clear of everyone, the straight line between them
            // through the standing fighter's hole); the precondition asserted once the ally stands there
            BattleUnit mover = null, still = null; Vector3 goal = default, setAt = default;
            foreach (var m in allies)
            {
                foreach (var s in b.Units.Where(s => s != m && s.Alive && c.Carved(s)).OrderBy(s => Tactics.Dist(s.PX, s.PZ, m.PX, m.PZ)))
                {
                    var sAt0 = WorldOrigin.ToUnity(s.PX, c.BodyOf(s).position.y, s.PZ);
                    var dir = WorldOrigin.ToUnity(m.PX, sAt0.y, m.PZ) - sAt0; dir.y = 0f; dir.Normalize();
                    if (!UnityEngine.AI.NavMesh.SamplePosition(sAt0 + dir * 3f, out var ph, 0.5f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                    if (!UnityEngine.AI.NavMesh.SamplePosition(sAt0 - dir * 2.5f, out var gh, 0.5f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                    if (SegmentDistance(F(ph.position), F(gh.position), F(sAt0)) >= c.HoleOf(s)) continue;
                    double px = WorldOrigin.WorldX(ph.position.x), pz = WorldOrigin.WorldZ(ph.position.z), gx = WorldOrigin.WorldX(gh.position.x), gz = WorldOrigin.WorldZ(gh.position.z);
                    if (b.Units.Any(o => o != m && o.Alive && (Tactics.Dist(o.PX, o.PZ, px, pz) < 1.2 || Tactics.Dist(o.PX, o.PZ, gx, gz) < 1.2))) continue;
                    // (the set-up move's reach: its path on the battle's field within the metres the ally's most AP walks at its stance)
                    var reachMax = CombatRules.MaxAp(m.C) * Battle.MetresPerAp / Stances.MoveMul(m.C.Stance);
                    var pathTo = b.Field.PathLength(m, px, pz);
                    if (double.IsNaN(pathTo) || pathTo > reachMax) continue;
                    mover = m; still = s; setAt = ph.position; goal = gh.position; break;
                }
                if (mover != null) break;
            }
            Assert.That(mover, Is.Not.Null, "an ally and a standing fighter whose spot 3 m off on the ally's side the ally reaches in one move at its most AP, open ground there and 2.5 m past it, the line between through its hole (else this proves nothing)");
            yield return Free(c, mover);
            mover.C.Ap = CombatRules.MaxAp(mover.C);
            c.StartCoroutine((IEnumerator)moveM.Invoke(c, new object[] { mover, setAt }));
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 15f && !EndedOf(mover)) yield return null;
            Assert.That(EndedOf(mover), Is.True, "the set-up's move ended");
            Stand(c, mover);
            for (var i = 0; i < 3; i++) yield return null;
            ended.Clear(); begun.Clear();
            {
                var mAt = WorldOrigin.ToUnity(mover.PX, goal.y, mover.PZ); var sAt1 = WorldOrigin.ToUnity(still.PX, goal.y, still.PZ);
                var apart = Tactics.Dist(mover.PX, mover.PZ, still.PX, still.PZ); var line = SegmentDistance(F(mAt), F(goal), F(sAt1));
                Debug.Log($"FightMoveTests: carve move's set-up: {mover.C.Id} {apart:0.000} m from {still.C.Id}, the straight line to the goal {line:0.000} m from it (hole {c.HoleOf(still):0.000})");
                Assert.That(apart, Is.InRange(2.5, 3.5), "the precondition: the mover stands about 3 m from the standing fighter");
                Assert.That(line, Is.LessThan(c.HoleOf(still)), "the precondition: the straight line from the mover's place to the goal crosses the standing fighter's hole");
            }
            yield return Free(c, mover);
            mover.C.Ap = CombatRules.MaxAp(mover.C);
            var ap0 = mover.C.Ap;
            var mb = c.BodyOf(mover); var ag = mb.GetComponent<UnityEngine.AI.NavMeshAgent>();
            var sb = c.BodyOf(still); var sAt = WorldOrigin.ToUnity(still.PX, sb.position.y, still.PZ);
            var sAg = sb.GetComponent<UnityEngine.AI.NavMeshAgent>(); var sR = sAg != null ? sAg.radius : 0.3f;
            var track = new List<Vector3>(); var agentPathed = 0; var stillOff = 0f; var mAnim = mb.GetComponentInChildren<Animator>(); var sneaked = false;
            var eye = new GameObject("carve move's watch").AddComponent<EachFrame>();
            eye.Tick = () =>
            {
                if (mb == null) return;
                track.Add(F(mb.position)); if (Sneaks(mAnim)) sneaked = true;
                if (ag.enabled && ag.isOnNavMesh && (ag.hasPath || ag.pathPending)) agentPathed++;
                stillOff = Mathf.Max(stillOff, FlatTo(sb.position, sAt));
            };
            c.StartCoroutine((IEnumerator)moveM.Invoke(c, new object[] { mover, goal }));
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 15f && !EndedOf(mover)) yield return null;
            Object.Destroy(eye.gameObject);
            Assert.That(EndedOf(mover), Is.True, "the move past the standing body ended");
            var mv = Paired(mover);
            var plan = mv.Corners.Select(F).ToList();
            var clear = plan.Count < 2 ? 0f : Enumerable.Range(1, plan.Count - 1).Min(i => SegmentDistance(plan[i - 1], plan[i], F(sAt)));
            Debug.Log($"FightMoveTests: carve move {mover.C.Id} past {still.C.Id}: {plan.Count} planned corners, the agent with a path on {agentPathed} frame(s), the plan {clear:0.000} m from the standing body (hole {c.HoleOf(still):0.000}), planned {mv.Planned:0.00} m");
            Assert.That(plan.Count, Is.GreaterThanOrEqualTo(3), "the planned path bends round the standing body's carve (else this proves nothing)");
            Assert.That(clear, Is.GreaterThanOrEqualTo(c.HoleOf(still) - 0.011f), "the planned path keeps out of the standing body's hole");
            // (S3 (ii), ruled 2026-12-03 20:00Z: a planned walk has no agent path, its plan its only path) the walk follows the battle's plan
            // round the standing fighter: the same property the agent's corners within 1 cm of the plan's asserted, measured on the body. Its
            // place along the planned corners never goes back (1 cm) and reaches the goal (1 cm); with the body within its own radius of them
            // (below) and the plan out of the standing body's hole (above), it goes past the standing fighter on the plan's side
            Assert.That(agentPathed, Is.EqualTo(0), "a planned walk gives its agent no path (S3 (ii))");
            var total = 0f; for (var i = 1; i < plan.Count; i++) total += (plan[i] - plan[i - 1]).magnitude;
            var back = 0f; var far = 0f; var alongMax = 0f;
            foreach (var p in track) { var s = AlongCorners(plan, p); back = Mathf.Max(back, alongMax - s); alongMax = Mathf.Max(alongMax, s); far = s; }
            Debug.Log($"FightMoveTests: carve move: the body's place along the plan went back at most {back * 1000f:0.0} mm, ended {(total - far) * 1000f:0.0} mm short of its {total:0.000} m");
            Assert.That(back, Is.LessThanOrEqualTo(0.01f), "the body's track follows the plan: its place along it never goes back");
            Assert.That(total - far, Is.LessThanOrEqualTo(0.01f), "the body's track follows the plan to its goal, past the standing fighter");
            var walked = 0f; for (var i = 1; i < track.Count; i++) walked += (track[i] - track[i - 1]).magnitude;
            var lateral = track.Max(p => Lateral(plan, p));
            var closest = track.Min(p => (p - F(sAt)).magnitude);
            var spent = ap0 - mover.C.Ap;
            Debug.Log($"FightMoveTests: carve move: walked {walked:0.000} m of {mv.Planned:0.000} planned, {spent} AP ({spent * Battle.MetresPerAp:0.0} m), lateral at most {lateral * 1000f:0} mm (radius {ag.radius:0.00}), the bodies' centres at least {closest:0.000} m apart (radii {ag.radius + sR:0.00}), the standing body {stillOff * 1000f:0.0} mm off its place");
            Assert.That(lateral, Is.LessThanOrEqualTo(ag.radius + 2f * FloatStep(1000f)), "the body keeps within its own radius of the plan");
            Assert.That(closest, Is.GreaterThanOrEqualTo(ag.radius + sR - 0.01f), "the mover never overlaps the standing body");
            // (the plan is the curve the body walks, ruled 2026-12-03: its legs and each turn's two outside arcs, written here apart)
            var curve = Curve(mv.Corners, 0f, Walker.JogSpeed, ag.acceleration, ag.radius, Walkable(null), sneaked ? 0f : JudgeFloor(mAnim));
            Debug.Log($"FightMoveTests: carve move: the planned curve {curve:0.000} m (its corners {mv.Planned:0.000} m)");
            Assert.That(Mathf.Abs(walked - curve), Is.LessThanOrEqualTo(0.05f * curve), "the metres walked are the planned curve's");
            Assert.That(mv.Planned, Is.LessThanOrEqualTo(spent * (float)(Battle.MetresPerAp / Stances.MoveMul(mover.C.Stance)) + 1e-3f), "the AP spent paid for the planned metres (at the stance walked)");
            Assert.That(stillOff, Is.LessThanOrEqualTo(0.01f), "the standing body stayed on its place");
            Stand(c, mover);
            // (5) the melee move: to the spot just outside a standing enemy's hole on the mover's side
            var foe = b.Units.Where(h => h.Hostile && h.Alive && c.Carved(h)).OrderBy(h => Tactics.Dist(h.PX, h.PZ, mover.PX, mover.PZ)).FirstOrDefault();
            Assert.That(foe, Is.Not.Null, "a standing enemy");
            var fAt = WorldOrigin.ToUnity(foe.PX, c.BodyOf(foe).position.y, foe.PZ);
            var toMover = (WorldOrigin.ToUnity(mover.PX, fAt.y, mover.PZ) - fAt); toMover.y = 0f; toMover.Normalize();
            Assert.That(UnityEngine.AI.NavMesh.SamplePosition(fAt + toMover * (c.HoleOf(foe) + 0.05f), out var sh, 0.15f, UnityEngine.AI.NavMesh.AllAreas), Is.True, "the spot next to the enemy on the mesh");
            yield return Free(c, mover);
            mover.C.Ap = CombatRules.MaxAp(mover.C);
            ended.Clear(); begun.Clear();
            c.StartCoroutine((IEnumerator)moveM.Invoke(c, new object[] { mover, sh.position }));
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 15f && !EndedOf(mover)) yield return null;
            Assert.That(EndedOf(mover), Is.True, "the melee move ended");
            var mg = Paired(mover).Goal;
            var reach = CombatRules.MeleeReach(CombatRules.Fist);
            var dist = Tactics.Dist(mover.PX, mover.PZ, foe.PX, foe.PZ);
            var fR = c.BodyOf(foe).GetComponent<UnityEngine.AI.NavMeshAgent>() is { } fa ? fa.radius : 0.3f;
            Debug.Log($"FightMoveTests: melee move {mover.C.Id} to {foe.C.Id}: ended {FlatTo(mb.position, mg) * 1000f:0.0} mm from its goal, {dist:0.000} m from the enemy (reach {reach:0.00}, radii {ag.radius + fR:0.00})");
            Assert.That(FlatTo(mb.position, mg), Is.LessThanOrEqualTo(PlaceholderUnitView.SettleMax + 1e-3f), "the melee move arrived on its goal");
            Assert.That(dist, Is.LessThanOrEqualTo(reach), "the attack position within a blow's reach");
            Assert.That(dist, Is.GreaterThanOrEqualTo(ag.radius + fR - 0.01f), "and no closer than their two radii");
            Stand(c, mover);
            c.MoveBegun -= Begun; c.MoveEnded -= Ended;
        }

        private static float SegmentDistance(Vector3 a, Vector3 b, Vector3 p)
        {
            var ab = b - a; var t = ab.sqrMagnitude > 1e-12f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return (p - (a + ab * t)).magnitude;
        }

        /// <summary>D4 and the carves over a rebuild (ruled 2026-12-02). A standing unit's own walk starts at its hole's edge on the straight
        /// line, and a walk to a standing unit's place ends at its hole's edge on the straight line: each path's length differs from the same
        /// path on the uncarved mesh (its carve cleared) by no more than the hole's own radius. And the mesh built again mid-fight keeps every
        /// carve: the hole reads again at each standing fighter, every carve's change within a frame.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator ACarvedUnitsPathsKeepToTheUncarvedMeshsAndItsCarveSurvivesTheMeshBuiltAgain()
        {
            LogAssert.ignoreFailingMessages = true;
            Walkabout walk = null;
            yield return TributeFight(w => walk = w);
            var c = walk.Combat;
            var t0 = Time.realtimeSinceStartup;
            while (c.Active && !c.PlayersTurn && Time.realtimeSinceStartup - t0 < 300f) yield return null;
            Assert.That(c.PlayersTurn, Is.True, "the player's turn");
            var b = c.Battle; var me = b.Current;
            static double Len(IReadOnlyList<(double X, double Z)> l) { var s = 0.0; for (var i = 1; i < l.Count; i++) s += Tactics.Dist(l[i - 1].X, l[i - 1].Z, l[i].X, l[i].Z); return s; }
            var checkedN = 0;
            foreach (var s in b.Units.Where(u => u != me && u.Alive && c.Carved(u)).OrderBy(u => Tactics.Dist(u.PX, u.PZ, me.PX, me.PZ)).Take(3).ToList())
            {
                var sAt = c.BodyOf(s).position;
                Vector3? dest = null;
                for (var k = 0; k < 16 && dest == null; k++)
                {
                    var ang = k * 22.5f * Mathf.Deg2Rad;
                    if (!UnityEngine.AI.NavMesh.SamplePosition(sAt + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * 5f, out var h, 0.3f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                    double hx = WorldOrigin.WorldX(h.position.x), hz = WorldOrigin.WorldZ(h.position.z);
                    if (b.Units.Any(o => o.Alive && Tactics.Dist(o.PX, o.PZ, hx, hz) < 1.2)) continue;
                    dest = h.position;
                }
                if (dest == null) continue;
                double dx = WorldOrigin.WorldX(dest.Value.x), dz = WorldOrigin.WorldZ(dest.Value.z);
                var hole = c.HoleOf(s);
                b.ClearPaths();
                var from = b.Geometry.Path(s, dx, dz); var into = b.Geometry.Path(me, s.PX, s.PZ);
                Assert.That(from.Count, Is.GreaterThanOrEqualTo(2), $"{s.C.Id}: a whole path from its carved place");
                Assert.That(into.Count, Is.GreaterThanOrEqualTo(2), $"{s.C.Id}: a whole path to its carved place");
                double lc = Len(from), lcTo = Len(into);
                typeof(Combat).GetMethod("Uncarve", Np).Invoke(c, new object[] { s });
                for (var i = 0; i < 3; i++) yield return null;
                b.ClearPaths();
                var fromU = b.Geometry.Path(s, dx, dz); var intoU = b.Geometry.Path(me, s.PX, s.PZ);
                double lu = Len(fromU), luTo = Len(intoU);
                Stand(c, s);
                for (var i = 0; i < 3; i++) yield return null;
                Debug.Log($"FightMoveTests: D4 {s.C.Id} (hole {hole:0.000}): from its place {lc:0.000} m carved, {lu:0.000} uncarved; into it from {me.C.Id} {lcTo:0.000} carved, {luTo:0.000} uncarved");
                Assert.That(fromU.Count, Is.GreaterThanOrEqualTo(2), $"{s.C.Id}: a whole path from its place uncarved");
                Assert.That(System.Math.Abs(lc - lu), Is.LessThanOrEqualTo(hole), $"{s.C.Id}: its own walk's length within its hole's radius of the uncarved mesh's");
                Assert.That(System.Math.Abs(lcTo - luTo), Is.LessThanOrEqualTo(hole), $"{s.C.Id}: a walk to it within its hole's radius of the uncarved mesh's");
                checkedN++;
            }
            Assert.That(checkedN, Is.GreaterThan(0), "a standing unit with open ground 5 m off (else this proves nothing)");
            // (ii) a target beside an obstacle, the straight line from the walker's place crossing it (ruled 2026-12-02): a standing unit moved
            // by the fight's own move to a spot with an obstacle round it, the walker's place put beyond the obstacle (a trial's place)
            {
                var moveM = typeof(Combat).GetMethod("MoveUnit", Np);
                var tgt = b.Units.Where(u => u != me && u.Alive && c.Carved(u) && !u.Hostile).OrderBy(u => Tactics.Dist(u.PX, u.PZ, me.PX, me.PZ)).FirstOrDefault()
                          ?? b.Units.First(u => u != me && u.Alive && c.Carved(u));
                (double X, double Z)? spot = null; Vector3 beyond = default; var tb = c.BodyOf(tgt);
                for (var gx = -6.0; gx <= 6.0 && spot == null; gx += 0.5)
                    for (var gz = -6.0; gz <= 6.0 && spot == null; gz += 0.5)
                    {
                        double x = tgt.PX + gx, z = tgt.PZ + gz;
                        var pieces = b.Geometry.CoverAround(x, z);
                        if (pieces.Count == 0 || b.Units.Any(o => o != tgt && o.Alive && Tactics.Dist(o.PX, o.PZ, x, z) < 1.2)) continue;
                        if (!UnityEngine.AI.NavMesh.SamplePosition(WorldOrigin.ToUnity(x, tb.position.y, z), out var xh, 0.2f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                        foreach (var cp in pieces)
                        {
                            var dir = new Vector3((float)cp.DX, 0f, (float)cp.DZ);
                            if (!UnityEngine.AI.NavMesh.SamplePosition(xh.position + dir * 3f, out var ph, 0.5f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                            if (!UnityEngine.AI.NavMesh.Raycast(ph.position, xh.position, out _, UnityEngine.AI.NavMesh.AllAreas)) continue;   // (the straight line must cross the obstacle)
                            var pp = new UnityEngine.AI.NavMeshPath();
                            if (!UnityEngine.AI.NavMesh.CalculatePath(ph.position, xh.position, UnityEngine.AI.NavMesh.AllAreas, pp) || pp.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) continue;
                            spot = (WorldOrigin.WorldX(xh.position.x), WorldOrigin.WorldZ(xh.position.z)); beyond = ph.position; break;
                        }
                    }
                Assert.That(spot, Is.Not.Null, $"a spot beside an obstacle within 6 m of {tgt.C.Id}, with walkable ground 3 m beyond it whose straight line crosses it (else this proves nothing)");
                yield return Free(c, tgt);
                tgt.C.Ap = CombatRules.MaxAp(tgt.C);
                yield return (IEnumerator)moveM.Invoke(c, new object[] { tgt, WorldOrigin.ToUnity(spot.Value.X, tb.position.y, spot.Value.Z) });
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 12f && c.ViewFor(tgt) is { Moving: true }) yield return null;
                Stand(c, tgt);
                for (var i = 0; i < 3; i++) yield return null;
                double bx = WorldOrigin.WorldX(beyond.x), bz = WorldOrigin.WorldZ(beyond.z), ox = me.PX, oz = me.PZ;
                double Into() { b.BeginTrial(); try { me.Place(bx, bz); return Len(b.Geometry.Path(me, tgt.PX, tgt.PZ)); } finally { me.Place(ox, oz); b.EndTrial(); } }
                var hole = c.HoleOf(tgt);
                var lcTo = Into();
                typeof(Combat).GetMethod("Uncarve", Np).Invoke(c, new object[] { tgt });
                for (var i = 0; i < 3; i++) yield return null;
                var luTo = Into();
                Stand(c, tgt);
                for (var i = 0; i < 3; i++) yield return null;
                Debug.Log($"FightMoveTests: D4 beside an obstacle: {tgt.C.Id} at ({spot.Value.X:0.00},{spot.Value.Z:0.00}) (hole {hole:0.000}), the walker's place 3 m beyond it: into it {lcTo:0.000} m carved, {luTo:0.000} uncarved");
                Assert.That(lcTo, Is.GreaterThan(0.0), "a whole path to the target beside the obstacle, carved");
                Assert.That(luTo, Is.GreaterThan(0.0), "and uncarved");
                Assert.That(System.Math.Abs(lcTo - luTo), Is.LessThanOrEqualTo(hole), "a walk to a target beside an obstacle within its hole's radius of the uncarved mesh's");
            }
            // the mesh built again mid-fight (once no build is under way): every carve reads again
            var nav = walk.Nav;
            var buildF = typeof(WorldNav).GetField("_build", Np);
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 30f && buildF.GetValue(nav) != null) yield return null;
            var builds = nav.Builds; var changes = c.NavChanges; var errors = c.CarveErrors;
            nav.Rebuild(nav.Area.center);
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 30f && nav.Builds == builds) yield return null;
            Assert.That(nav.Builds, Is.GreaterThan(builds), "the mesh built again");
            Assert.That(c.NavChanges, Is.GreaterThan(changes), "the fight heard the mesh change");
            yield return null; yield return null;
            var standing = b.Units.Where(u => u.Alive && c.Carved(u)).ToList();
            var lost = new List<string>();
            foreach (var u in standing)
            {
                var at = WorldOrigin.ToUnity(u.PX, c.BodyOf(u).position.y, u.PZ); var hole = c.HoleOf(u);
                if (UnityEngine.AI.NavMesh.SamplePosition(at, out var h, hole + 0.5f, UnityEngine.AI.NavMesh.AllAreas) && FlatTo(h.position, at) < hole - 0.01f)
                    lost.Add($"{u.C.Id}: the mesh {FlatTo(h.position, at):0.000} m from its place (hole {hole:0.000})");
            }
            Debug.Log($"FightMoveTests: the mesh built again mid-fight: {standing.Count} standing carves read, {lost.Count} lost; carve changes {c.CarveChanges}, the most frames {c.CarveFramesMax}, errors {c.CarveErrors - errors}");
            Assert.That(standing.Count, Is.GreaterThan(0), "standing carves to read");
            Assert.That(lost, Is.Empty, "every carve survives the mesh built again: " + string.Join("; ", lost));
            Assert.That(c.CarveErrors - errors, Is.EqualTo(0), "no carve change unverified in its bound");
            Assert.That(c.CarveFramesMax, Is.LessThanOrEqualTo(1), "every carve made or cleared within a frame");
        }

        /// <summary>During a fight only the fight moves its fighters (ruled 2026-12-02): every townsperson in it stays held from the
        /// fight's start to its end, its end sequence included, and no path reaches a fighter that is not walking a move of the fight's;
        /// once the fight is over their routines have them back. The raiders' fight played out to its end by the player's turn's AI, and
        /// watched to that fight's own end (its Ended), never into a fight begun after it (ruled 2026-12-02, u31).</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator OnlyTheFightMovesItsFightersUntilItHasEnded()
        {
            LogAssert.ignoreFailingMessages = true;
            Walkabout walk = null;
            yield return TributeFight(w => walk = w, seed: TributeSeeds[0], who: "OnlyTheFightMovesItsFightersUntilItHasEnded");
            var c = walk.Combat;
            const System.Reflection.BindingFlags np = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var people = (Dictionary<BattleUnit, Townsperson>)typeof(Combat).GetField("_people", np).GetValue(c);
            var walkingM = typeof(Combat).GetMethod("Walking", np);
            var fighters = people.ToList();
            Assert.That(fighters.Count, Is.GreaterThan(0), "townspeople in the fight");
            var bad = new List<string>(); var frames = 0; var ended = false;
            c.Ended += _ => ended = true;
            var t0 = Time.realtimeSinceStartup;
            while (c.Active && !ended && Time.realtimeSinceStartup - t0 < 600f)
            {
                if (c.PlayersTurn) yield return c.PlayerTurnByAi();
                yield return null;
                if (!c.Active || ended) break;   // (its own fight's end: a fight begun after it is not this one)
                frames++;
                // (2) every standing body on its place (1 cm) all fight: nothing pushes it, nothing moves it
                var (soff, swho) = c.StandingOff();
                if (soff > 0.01f && bad.Count <= 20) bad.Add($"{swho}: standing {soff * 1000f:0.0} mm off its place at frame {Time.frameCount} (pushed or moved)");
                foreach (var (u, p) in fighters)
                {
                    if (p == null || bad.Count > 20) continue;
                    if (!p.Held) bad.Add($"{p.Def?.Id}: not held at frame {Time.frameCount} while the fight is on");
                    var ag = p.Agent;
                    if (ag != null && ag.enabled && ag.isOnNavMesh && (ag.hasPath || ag.pathPending) && u.Alive && !(bool)walkingM.Invoke(c, new object[] { u }))
                        bad.Add($"{p.Def?.Id}: a path of its own at frame {Time.frameCount} while not walking a move of the fight's");
                }
            }
            Assert.That(ended, Is.True, "the fight played out to its end (else this proves nothing)");
            Debug.Log($"FightMoveTests: the fight's people watched for {frames} frames while it was on; {bad.Count} findings; a fight on again after its end: {c.Active}");
            Assert.That(c.Active, Is.False, "no fight on after its end (what follows reads the town after the fight)");
            Assert.That(bad, Is.Empty);
            yield return null;
            Assert.That(fighters.Where(f => f.Value != null).All(f => !f.Value.Held), Is.True, "their routines back once the fight is over");
            // (3) nothing of the carving left: no carve, nobody held off, every living fighter's agent on and on the mesh within 1 cm (a
            // body getting up has its agent back at the get-up's end: waited for)
            Assert.That(c.CarveCount, Is.EqualTo(0), "no carve left after the fight");
            Assert.That(Object.FindObjectsByType<UnityEngine.AI.NavMeshObstacle>(FindObjectsSortMode.None).Count(o => o.name.StartsWith("carve ")), Is.EqualTo(0), "no carve's obstacle left");
            Assert.That(Combat.HeldAgents.Where(a => a != null), Is.Empty, "the fight holds no agent off");
            var living = fighters.Where(f => f.Value != null && f.Key.Alive).Select(f => f.Value).ToList();
            var agents = living.Select(p => p.Agent).Append(walk.Walker.Agent).Where(a => a != null).ToList();
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 20f && agents.Any(a => !a.enabled)) yield return null;
            foreach (var a in agents)
            {
                Assert.That(a.enabled && a.isOnNavMesh, Is.True, $"{a.name}: its agent on and on the mesh after the fight");
                Assert.That(UnityEngine.AI.NavMesh.SamplePosition(a.transform.position, out var ah, 1f, UnityEngine.AI.NavMesh.AllAreas) && FlatTo(ah.position, a.transform.position) <= 0.01f, Is.True, $"{a.name}: on the mesh within 1 cm");
            }
            // (4) the routines resume: a fighter whose routine has them a metre or more off walks there (read after the routine's ticks)
            yield return Wait(1.5f);
            var far = living.Where(p => p != null && p.isActiveAndEnabled && !p.Inside && FlatTo(p.transform.position, p.Target) >= 1f).ToList();
            Debug.Log($"FightMoveTests: after the fight, {living.Count} living fighters, {far.Count} with their routine's place a metre or more off");
            Assert.That(far.Count, Is.GreaterThan(0), "a fighter whose routine has them a metre or more off (else this proves nothing)");
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 90f && !far.Any(p => p != null && FlatTo(p.transform.position, p.Target) <= 0.6f)) yield return null;
            Assert.That(far.Any(p => p != null && FlatTo(p.transform.position, p.Target) <= 0.6f), Is.True, "a fighter walked back to their routine's place");
        }

        /// <summary>(R1, ruled 2026-12-03 21:05Z) What the step judge (<see cref="JudgeSteps"/>) read over a stretch of a fight.</summary>
        private sealed class StepJudged
        {
            public List<string> Bad;
            public List<(BattleUnit U, string State, bool IntoWalk, int Frame)> Ends;
            public List<Combat.ShiftRecord> Shifts;
            public int Frames, Decisions, MoveEnds, GoalsRead, Pushed;
            public float StandMax;
            /// <summary>The ends of clips that applied their root not handed to a walk: what the bodies played.</summary>
            public List<(BattleUnit U, string State, bool IntoWalk, int Frame)> Applied => Ends.Where(e => !e.IntoWalk).ToList();
        }

        /// <summary>The step judge (ruled 2026-12-02; moved out of AnAppliedPlayEndsOnTheBattlesPlaceTakenAtResolution unchanged to serve two
        /// cases, R1 ruled 2026-12-03 21:05Z), read every frame while the fight is on, <paramref name="goOn"/> holds (given the AI's
        /// decisions so far) and <paramref name="limit"/> seconds have not passed; <paramref name="kick"/> runs each frame before it yields
        /// (a case's own play beside the reads, never inside them). (1) Every end of a clip that applied its root (Fighter.AppliedRootEnded) not handed to a walk
        /// is followed by the battle taking the body's place (Combat.ShiftTaken), after which the place is the body's within 1 cm, then and a
        /// frame later (unless another such clip or a walk has begun); a shift taken in the frame of the end, before this test hears of it,
        /// counts. (2) Every standing body is within 1 cm of its place outside those clips, all fight. (b) Every move's end is read
        /// (MoveEnded) before any stance clip starts: no mover is in cover_down then. (c) A move's lead-in is not synced (ruled after u34a):
        /// no shift between a watched move's MoveBegun and its MoveEnded, and at each move's last MoveEnded (no next leg begun at its joint,
        /// Combat.BeginAtJoint) the unit's place is the move's goal (1 cm, read as it ends). A turn played beside the reads is read in every frame
        /// (ruled 2026-12-03). The shifts by state, the snaps and the body's height off the
        /// mesh before it was set are logged for the run's report.</summary>
        private static IEnumerator JudgeSteps(Walkabout walk, StepJudged j, System.Func<int, bool> goOn, System.Action kick, float limit)
        {
            var c = walk.Combat; var b = c.Battle;
            var fighters = new Dictionary<SecondFace.Game.Fighting.Fighter, BattleUnit>();
            foreach (var u in b.Units) { var body = c.BodyOf(u); var f = body != null ? body.GetComponentInChildren<SecondFace.Game.Fighting.Fighter>() : null; if (f != null) fighters[f] = u; }
            Assert.That(fighters.Count, Is.GreaterThan(1), "fighters with the fight's motion");
            var bad = new List<string>();
            var ends = new List<(BattleUnit U, string State, bool IntoWalk, int Frame)>();
            var waiting = new List<(BattleUnit U, string State, int Frame)>();
            var shifts = new List<Combat.ShiftRecord>();
            var later = new List<(Combat.ShiftRecord R, int Frame)>();
            var moveEnds = 0; var decisions = 0;
            var lastShift = new Dictionary<BattleUnit, int>();
            var latency = new List<int>();
            var inMove = new HashSet<BattleUnit>();
            var goalChecks = new List<(BattleUnit U, Vector3 Goal, int Frame, float Off, Vector3 Place)>(); var goalsRead = 0; var goneOn = 0;
            // (A1, ruled 2026-12-03 20:45Z: inverted with the design) the battle takes an ordered play's end at its resolution and the body is put
            // there at the play's end: the place read is the one the fight has shown (the battle's leads it by the plays not yet played)
            float PlaceOff(BattleUnit u, Transform body) { var (sx, sz) = c.ShownPlace(u); return FlatTo(body.position, WorldOrigin.ToUnity(sx, body.position.y, sz)); }
            void End(SecondFace.Game.Fighting.Fighter f, string st, bool intoWalk)
            {
                if (!c.Active || f == null || !fighters.TryGetValue(f, out var u)) return;
                ends.Add((u, st, intoWalk, Time.frameCount));
                if (!intoWalk && !(lastShift.TryGetValue(u, out var lf) && lf == Time.frameCount)) waiting.Add((u, st, Time.frameCount));
            }
            void Took(Combat.ShiftRecord r)
            {
                shifts.Add(r);
                lastShift[r.Unit] = r.Frame;
                if (inMove.Contains(r.Unit) && bad.Count < 30) bad.Add($"{r.Unit.C.Id}: {r.Why} shifted {r.Metres * 1000:0.0} mm during its move (its lead-in or walk)");
                foreach (var x in waiting) if (x.U == r.Unit && x.Frame <= r.Frame) latency.Add(r.Frame - x.Frame);
                waiting.RemoveAll(x => x.U == r.Unit && x.Frame <= r.Frame);
                var off = PlaceOff(r.Unit, r.Body);
                if (off > 0.01f && bad.Count < 30) bad.Add($"{r.Unit.C.Id}: {r.Why} shifted, its place {off * 1000f:0.0} mm from its body");
                // (ruled 2026-12-03: the place from the clip's data; the body, before it is put there, within 1 cm of it)
                if (r.Logical && r.Gap > 0.01f && bad.Count < 30) bad.Add($"{r.Unit.C.Id}: {r.Why} ended {r.Gap * 1000f:0.0} mm from its place by the clip's data{(r.CutShort ? $" (cut short by {r.CutBy})" : "")}");
                later.Add((r, Time.frameCount));
            }
            void MoveBegin(BattleUnit u, Transform body, Vector3 from, Vector3 goal, float metres, IReadOnlyList<Vector3> corners, int move)
            {
                inMove.Add(u);
                // (a next leg begun at its joint, raised from it: not the move's last end. A next move after a separate decision begun in the
                // same frame is a stop and a start: the end is read as any other, ruled 2026-12-03)
                if (c.BeginAtJoint) goalChecks.RemoveAll(x => x.U == u && x.Frame == Time.frameCount);
                // (the next move was decided while the body still walked, and could not be walked on into (its end turn begun, or a shot held for it): the battle took
                // its goal at the decision (F3), before the last move's end, and it begins in the frame of that end. The place read there is
                // then this move's goal, and this move starts from the last one's: both to 1 cm, else the end is read as any other)
                // (or in the frame after it: a body that stops after the waiting move has looked in its frame has its end said in that frame's
                // LateUpdate, Combat.RaiseEnds, and the move goes on in the next: npc_rd_t2 at 1500.0 mm, its next move's one AP, 2026-12-22)
                else goneOn += goalChecks.RemoveAll(x => x.U == u && Time.frameCount - x.Frame <= 1 && x.Off > 0.01f && FlatTo(x.Place, goal) <= 0.01f && FlatTo(from, x.Goal) <= 0.01f);
            }
            void MoveEnd(BattleUnit u, Transform body, Vector3 goal, int move)
            {
                moveEnds++;
                inMove.Remove(u);
                // (the place as the move ends: a next move decided in the same frame (the player's, after a waited walk) takes the place on to
                // its own goal before the frame after, u37t)
                var place = WorldOrigin.ToUnity(u.PX, goal.y, u.PZ);
                goalChecks.Add((u, goal, Time.frameCount, FlatTo(place, goal), place));
                var f = body != null ? body.GetComponentInChildren<SecondFace.Game.Fighting.Fighter>() : null;
                if (f != null && (f.Current == "cover_down" || f.Applying == "cover_down") && bad.Count < 30) bad.Add($"{u.C.Id}: its move's end read with cover_down begun");
            }
            void Grab(string m, string st, LogType t) { if (m.StartsWith("Combat AI:")) decisions++; }
            SecondFace.Game.Fighting.Fighter.AppliedRootEnded += End; c.ShiftTaken += Took; c.MoveEnded += MoveEnd; c.MoveBegun += MoveBegin;
            Application.logMessageReceived += Grab;
            var snaps0 = c.ShiftSnaps; var frames = 0; var pushed = 0; var standMax = 0f;
            var t0 = Time.realtimeSinceStartup;
            try
            {
                while (c.Active && Time.realtimeSinceStartup - t0 < limit && goOn(decisions))
                {
                    kick?.Invoke();
                    yield return null;
                    if (!c.Active) break;
                    frames++;
                    // (2) the standing bodies on their places, outside the clips that apply their root
                    var (soff, swho) = c.StandingOff();
                    standMax = Mathf.Max(standMax, soff);
                    if (soff > 0.01f) { pushed++; if (bad.Count < 30) bad.Add($"{swho}: standing {soff * 1000f:0.0} mm off its place at frame {Time.frameCount}"); }
                    // (1) a frame after each shift: still on its place, unless another applied clip or a walk has begun
                    for (var i = later.Count - 1; i >= 0; i--)
                    {
                        var (r, fr) = later[i];
                        if (Time.frameCount <= fr) continue;
                        later.RemoveAt(i);
                        if (r.Body == null || !r.Unit.Alive || r.Grounded) continue;
                        var f = r.Body.GetComponentInChildren<SecondFace.Game.Fighting.Fighter>();
                        if (f == null || f.Applying != null || f.Moving) continue;
                        var off = PlaceOff(r.Unit, r.Body);
                        if (off > 0.01f && bad.Count < 30) bad.Add($"{r.Unit.C.Id}: a frame after its {r.Why} shift, its place {off * 1000f:0.0} mm from its body");
                    }
                    // (c) each move's last end: the unit's place is its goal (read once the frame after is over, by when a next leg has begun at the
                    // joint and a move that waited has gone on; what is read is the place as the move ended, kept then)
                    foreach (var x in goalChecks.Where(x => Time.frameCount > x.Frame + 1).ToList())
                    {
                        goalChecks.Remove(x); goalsRead++;
                        var off = x.Off;
                        if (off > 0.01f && bad.Count < 30) bad.Add($"{x.U.C.Id}: at its move's end its place {off * 1000f:0.0} mm from the move's goal");
                    }
                    // (1) every end not handed to a walk shifted within the design latency, 2 frames (a standing unit's waits for its clear,
                    // CarveLatencyFrames; ruled 2026-12-03, from 60: the standing judge does not read a body whose end waits, so a slow
                    // shift must show here)
                    foreach (var x in waiting.Where(x => Time.frameCount - x.Frame > 2).ToList())
                    {
                        waiting.Remove(x);
                        if (x.U.Alive && bad.Count < 30) bad.Add($"{x.U.C.Id}: {x.State} ended at frame {x.Frame} and no shift followed in 2 frames (the design latency)");
                    }
                }
            }
            finally
            {
                SecondFace.Game.Fighting.Fighter.AppliedRootEnded -= End; c.ShiftTaken -= Took; c.MoveEnded -= MoveEnd; c.MoveBegun -= MoveBegin;
                Application.logMessageReceived -= Grab;
            }
            Debug.Log($"FightMoveTests STEP: {frames} frames, {decisions} decisions, fight on {c.Active}; applied ends {ends.Count} ({ends.Count(e => e.IntoWalk)} into a walk: "
                      + $"{string.Join(",", ends.Where(e => e.IntoWalk).GroupBy(e => e.State).Select(g => $"{g.Key}:{g.Count()}"))}); shifts {shifts.Count}, "
                      + $"snaps {c.ShiftSnaps - snaps0}, on the ground {shifts.Count(r => r.Grounded)}; moves ended {moveEnds}, their goals read {goalsRead}, the place gone on to a next move already decided {goneOn}; standing frames off over 1 cm {pushed} (most {standMax * 1000f:0.0} mm); "
                      + $"frames from an end to its shift {string.Join(",", latency.GroupBy(x => x).OrderBy(g => g.Key).Select(g => $"{g.Key}:{g.Count()}"))}");
            foreach (var g in shifts.GroupBy(r => r.Why).OrderBy(g => g.Key))
            {
                var st = g.Where(r => !r.Grounded).ToList();
                Debug.Log($"FightMoveTests STEP state {g.Key}: {g.Count()} shifts, {g.Count(r => r.Metres >= Battle.ShiftLogMin)} of 1 mm or more, most {g.Max(r => r.Metres) * 100:0.0} cm, "
                          + $"mean {g.Average(r => r.Metres) * 100:0.0} cm, snaps {g.Count(r => r.Snap > 0f)} (most {g.Max(r => r.Snap) * 1000f:0.0} mm), body dy before set: most "
                          + $"{(st.Count > 0 ? st.Max(r => Mathf.Abs(r.Dy)) * 1000f : 0f):0.0} mm");
            }
            Debug.Log($"FightMoveTests STEP: body height off the mesh before it was set, most {c.ShiftDyMax * 1000f:0.0} mm over the game");
            j.Bad = bad; j.Ends = ends; j.Shifts = shifts; j.Frames = frames; j.Decisions = decisions; j.MoveEnds = moveEnds; j.GoalsRead = goalsRead; j.Pushed = pushed; j.StandMax = standMax;
        }

        /// <summary>(R1, ruled 2026-12-03 21:05Z) The step judge (<see cref="JudgeSteps"/>, unchanged) on a CONSTRUCTED melee fight. Why: the
        /// seeded raiders' fight this test read came to order no root-applying play once rifle_lower plays in place (A2 (ii); r50p: 0 applied
        /// ends, so the judge proved nothing there); that fight is now its own broad case (<see cref="ASeededFightKeepsEveryStandingBodyOnItsPlace"/>).
        /// This one is built so that the battle must order root-applying plays: in the player's turn, the first man of the player's side the
        /// AI moves takes a machete by the game's own equip (Inv.Equip, SyncGear; the view takes a swap up, AnimatedUnitView.Tick); out of
        /// reach of the nearest raider, he is moved by the fight's own move (Combat.MoveUnit) to the spot by it, as many times as the AP
        /// lets each move go (at most 4, each gaining at least 0.5 m, else the set-up fails); he attacks it by the fight's
        /// own attack (Combat.AttackUnit). A one-handed weapon's blows go slash, slash, strike (CombatMotion.Strike), both clips that apply
        /// their root with a step row, so the battle orders them at each resolution (Battle.OrderPlay); a raider's answer (a slip, a heavy
        /// hit) may add more. The raiders' overwatch is cleared, as the carving build's case does, so the set-up moves are not shot at. He is
        /// freed for his moves and blows and carved again after, as the fight's hand-over does for the one acting. Attacks go on until the
        /// battle has ordered 4 root-applying plays over 2 states (counted from its PlayResolved, never from the test's asks), at most 8; the
        /// judge reads 120 frames more for the last ends. The seed fixes the fight for determinism only (no seed search). Precondition, from
        /// what the bodies played (the judge's applied ends): at least 4 over at least 2 distinct root-applying states; then the judge's own
        /// preconditions and its findings, as before.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator AnAppliedPlayEndsOnTheBattlesPlaceTakenAtResolution()
        {
            LogAssert.ignoreFailingMessages = true;
            Walkabout walk = null;
            yield return TributeFight(w => walk = w, weak: false, seed: TributeSeeds[1], who: "AnAppliedPlayEndsOnTheBattlesPlaceTakenAtResolution");
            var c = walk.Combat; var b = c.Battle;
            var t0 = Time.realtimeSinceStartup;
            while (c.Active && !c.PlayersTurn && Time.realtimeSinceStartup - t0 < 300f) yield return null;
            Assert.That(c.PlayersTurn, Is.True, "the player's turn");
            var controlled = (HashSet<BattleUnit>)typeof(Combat).GetField("_controlled", Np).GetValue(c);
            SecondFace.Game.Fighting.Fighter FighterOf(BattleUnit u) { var body = c.BodyOf(u); return body != null ? body.GetComponentInChildren<SecondFace.Game.Fighting.Fighter>() : null; }
            var att = b.Units.FirstOrDefault(u => !u.Hostile && u.InFight && u.Alive && !controlled.Contains(u) && !u.Female && FighterOf(u) != null && !FighterOf(u).Female);
            Assert.That(att, Is.Not.Null, "a man of the player's side the AI moves (else this proves nothing)");
            foreach (var h in b.Units.Where(h => h.Hostile)) h.Watch = null;
            // the machete, by the game's own equip; the battle and the body both take it
            var inv = att.C.Inv;
            SecondFace.Core.Inventory.Inv.AddItem(inv, SecondFace.Core.Inventory.Inv.MakeItem("w_machete"));
            var mi = inv.Items.FindIndex(x => x.Def == "w_machete");
            Assert.That(SecondFace.Core.Inventory.Inv.Equip(inv, mi, "primary"), Is.True, "the machete equipped");
            SecondFace.Core.Inventory.Inv.SyncGear(att.C.Sheet, inv);
            inv.Active = "primary";
            Assert.That(Battle.ArmsOf(att), Is.EqualTo(Arms.Melee), "the battle reads a one-handed weapon");
            var fa = FighterOf(att);
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 5f && fa.Arms != Arms.Melee) yield return null;
            Assert.That(fa.Arms, Is.EqualTo(Arms.Melee), "the body took the machete up");
            var moveM = typeof(Combat).GetMethod("MoveUnit", Np);
            var attackM = typeof(Combat).GetMethod("AttackUnit", Np);
            // (the battle's own count: the root-applying plays it ordered, from its PlayResolved)
            var ordered = new List<AppliedPlay>();
            void Ordered(AppliedPlay p) { if (p != null && p.Shifts) ordered.Add(p); }
            var moved = 0;
            void Ended(BattleUnit u, Transform body, Vector3 goal, int move) { if (u == att) moved++; }
            b.PlayResolved += Ordered; c.MoveEnded += Ended;
            var driving = true; var attacks = 0; var notes = new List<string>(); string setupFail = null;
            IEnumerator Drive()
            {
                try
                {
                    yield return Free(c, att);
                    while (c.Active && att.Alive && attacks < 8 && (ordered.Count < 4 || ordered.Select(p => p.State).Distinct().Count() < 2))
                    {
                        var def = b.Units.Where(h => h.Hostile && h.InFight && h.Alive).OrderBy(h => Tactics.Dist(h.PX, h.PZ, att.PX, att.PZ)).FirstOrDefault();
                        if (def == null) { notes.Add("no raider left"); break; }
                        att.C.Ap = CombatRules.MaxAp(att.C);
                        if (!b.Preview(att, def).Ok)
                        {
                            // (ruled 2026-12-03 after r51p: a move goes only as far as the AP goes, CombatStage.MoveUnit walking as far along
                            // its path as Battle.Reach, so one move stopped short of a raider farther off; the set-up repeats the fight's own
                            // move, the AP refilled before each, until the raider is in reach, at most 4 moves, the distance left logged after
                            // each. A move that gains less than 0.5 m (a blocked path), or the raider still out of reach after 4, fails the
                            // precondition with that move's line)
                            var inReach = false;
                            for (var mv = 1; mv <= 4 && !inReach; mv++)
                            {
                                var dist0 = Tactics.Dist(def.PX, def.PZ, att.PX, att.PZ);
                                var dAt = WorldOrigin.ToUnity(def.PX, c.BodyOf(def).position.y, def.PZ);
                                var toAtt = WorldOrigin.ToUnity(att.PX, dAt.y, att.PZ) - dAt; toAtt.y = 0f; toAtt.Normalize();
                                if (!UnityEngine.AI.NavMesh.SamplePosition(dAt + toAtt * (Mathf.Max(c.HoleOf(def), 0.5f) + 0.05f), out var sh, 0.5f, UnityEngine.AI.NavMesh.AllAreas)) { setupFail = $"set-up move {mv}: no spot on the mesh by {def.C.Id}"; break; }
                                var m0 = moved;
                                att.C.Ap = CombatRules.MaxAp(att.C);
                                yield return (IEnumerator)moveM.Invoke(c, new object[] { att, sh.position });
                                var t1 = Time.realtimeSinceStartup;
                                while (Time.realtimeSinceStartup - t1 < 15f && moved == m0) yield return null;
                                att.C.Ap = CombatRules.MaxAp(att.C);
                                var dist1 = Tactics.Dist(def.PX, def.PZ, att.PX, att.PZ);
                                var pv = b.Preview(att, def);
                                var line = $"set-up move {mv} of {att.C.Id} toward {def.C.Id}: {dist0:0.00} m -> {dist1:0.00} m left ({(pv.Ok ? "in reach" : pv.Reason)})";
                                Debug.Log("FightMoveTests MELEE " + line);
                                notes.Add(line);
                                if (pv.Ok) { inReach = true; break; }
                                if (dist0 - dist1 < 0.5) { setupFail = line + ": it gained less than 0.5 m (a blocked path)"; break; }
                            }
                            if (!inReach) { setupFail ??= $"{def.C.Id} still out of reach after 4 set-up moves"; break; }
                        }
                        attacks++;
                        yield return (IEnumerator)attackM.Invoke(c, new object[] { att, def, null, false, null });
                    }
                    if (att.Alive) Stand(c, att);
                }
                finally { driving = false; }
            }
            var j = new StepJudged(); var after = 0;
            walk.StartCoroutine(Drive());
            try { yield return JudgeSteps(walk, j, _ => driving || ++after <= 120, null, 480f); }
            finally { b.PlayResolved -= Ordered; c.MoveEnded -= Ended; }
            var applied = j.Applied;
            var states = applied.Select(e => e.State).Distinct().OrderBy(x => x, System.StringComparer.Ordinal).ToList();
            Debug.Log($"FightMoveTests MELEE: {att.C.Id} with a machete, {attacks} attack(s); the battle ordered {ordered.Count} root-applying play(s) "
                      + $"({string.Join(",", ordered.GroupBy(p => p.State).Select(g => $"{g.Key}:{g.Count()}"))}); the bodies ended {applied.Count} "
                      + $"({string.Join(",", applied.GroupBy(e => e.State).Select(g => $"{g.Key}:{g.Count()}"))}); {att.C.Id} {(att.Alive ? "alive" : "dead")}"
                      + (notes.Count > 0 ? $"; {string.Join("; ", notes)}" : ""));
            Assert.That(setupFail, Is.Null, $"the set-up: the attacker in reach of a raider by at most 4 of the fight's own moves, each gaining at least 0.5 m ({setupFail})");
            Assert.That(applied.Count, Is.GreaterThanOrEqualTo(4), "applied clips ended in the fight, not handed to a walk: at least 4 (else this proves too little)");
            Assert.That(states.Count, Is.GreaterThanOrEqualTo(2), $"over at least 2 distinct root-applying states (ended: {string.Join(",", states)})");
            Assert.That(j.Shifts.Count, Is.GreaterThan(0), "shifts taken (else this proves nothing)");
            Assert.That(j.MoveEnds, Is.GreaterThan(0), "moves ended (else (b) proves nothing)");
            Assert.That(j.GoalsRead, Is.GreaterThan(0), "moves' last ends read (else (c) proves nothing)");
            Assert.That(j.Bad, Is.Empty);
        }

        /// <summary>(relaunch 53, ruled) A riposte that kills: the attacker's fall begins only after the last of its own rounds' plays has ended.
        /// THE ARRANGEMENT (a test arrangement, never a seed search; no rule changed). The melee fixture of
        /// <see cref="AnAppliedPlayEndsOnTheBattlesPlaceTakenAtResolution"/>: the seeded raiders' fight (TributeSeeds[1]), the player's turn, the
        /// first man of the player's side the AI moves, a machete by the game's own equip, moved into reach by the fight's own moves (at most 4,
        /// each gaining at least 0.5 m). The defender is the raider nearest him at the start: a machete by the game's own equip, and the melee
        /// mastery that answers a missed blow (Riposte, melee's verb at 100: Sheet.SkillBought["melee"] = 100, as the Core arena makes its units).
        /// Before the attack the attacker's HP is set to 1, and the battle's RNG state is chosen at runtime: from the fixed start 1, over at most
        /// 10,000 states, the first for which Core's own rolls (CombatRules.ResolveAttack, the attack and then the riposte, as Battle.Attack makes
        /// them), evaluated on a new Rng at that state against JSON clones of the two combatants with the battle's own options (OptsFor), give
        /// the blow a clean miss (no jam, no fumble) and the riposte a kill; nothing of the battle is touched by the search. Battle.Rng.State is
        /// set to it. None found fails the arrangement (the cap is never widened). Then the fight's own attack (Combat.AttackUnit).
        /// Precondition, from the battle's results: the blow missed and its riposte killed the attacker. The judge, from the ordered plays: each of
        /// the attacker's rounds' plays (the attack's Strikes, ordered at its resolution) ended on its body (Fighter.AppliedRootEnded, exact to
        /// the frame) in a frame before the one in which its fall began (AnimatedUnitView.Down, read in a LateUpdate after every other).</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator ARiposteKillFellsTheAttackerOnlyAfterItsOwnBlowHasEnded()
        {
            LogAssert.ignoreFailingMessages = true;
            Walkabout walk = null;
            yield return TributeFight(w => walk = w, weak: false, seed: TributeSeeds[1], who: "ARiposteKillFellsTheAttackerOnlyAfterItsOwnBlowHasEnded");
            var c = walk.Combat; var b = c.Battle;
            var t0 = Time.realtimeSinceStartup;
            while (c.Active && !c.PlayersTurn && Time.realtimeSinceStartup - t0 < 300f) yield return null;
            Assert.That(c.PlayersTurn, Is.True, "the player's turn");
            var controlled = (HashSet<BattleUnit>)typeof(Combat).GetField("_controlled", Np).GetValue(c);
            SecondFace.Game.Fighting.Fighter FighterOf(BattleUnit u) { var body = c.BodyOf(u); return body != null ? body.GetComponentInChildren<SecondFace.Game.Fighting.Fighter>() : null; }
            var att = b.Units.FirstOrDefault(u => !u.Hostile && u.InFight && u.Alive && !controlled.Contains(u) && !u.Female && FighterOf(u) != null && !FighterOf(u).Female);
            Assert.That(att, Is.Not.Null, "a man of the player's side the AI moves");
            var def = b.Units.Where(h => h.Hostile && h.InFight && h.Alive && FighterOf(h) != null).OrderBy(h => Tactics.Dist(h.PX, h.PZ, att.PX, att.PZ)).FirstOrDefault();
            Assert.That(def, Is.Not.Null, "a raider to answer the blow");
            foreach (var h in b.Units.Where(h => h.Hostile)) h.Watch = null;
            // the machete for both, by the game's own equip; the battle and the bodies take it
            IEnumerator Machete(BattleUnit u)
            {
                var inv = u.C.Inv;
                SecondFace.Core.Inventory.Inv.AddItem(inv, SecondFace.Core.Inventory.Inv.MakeItem("w_machete"));
                var mi = inv.Items.FindIndex(x => x.Def == "w_machete");
                Assert.That(SecondFace.Core.Inventory.Inv.Equip(inv, mi, "primary"), Is.True, $"{u.C.Id}: the machete equipped");
                SecondFace.Core.Inventory.Inv.SyncGear(u.C.Sheet, inv);
                inv.Active = "primary";
                Assert.That(Battle.ArmsOf(u), Is.EqualTo(Arms.Melee), $"{u.C.Id}: the battle reads a one-handed weapon");
                var f = FighterOf(u); var t1 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t1 < 5f && f.Arms != Arms.Melee) yield return null;
                Assert.That(f.Arms, Is.EqualTo(Arms.Melee), $"{u.C.Id}: the body took the machete up");
            }
            yield return Machete(att);
            yield return Machete(def);
            def.C.Sheet.SkillBought["melee"] = 100;
            Assert.That(SecondFace.Core.Stats.Sheet.HasFlag(def.C.Sheet, "m_melee_riposte"), Is.True, "the defender answers a missed blow (Riposte)");
            var moveM = typeof(Combat).GetMethod("MoveUnit", Np);
            var attackM = typeof(Combat).GetMethod("AttackUnit", Np);
            var fa = FighterOf(att);
            var av = c.ViewFor(att) as SecondFace.Game.Fighting.AnimatedUnitView;
            Assert.That(av, Is.Not.Null, "the attacker's view animates");
            var moved = 0;
            void Ended(BattleUnit u, Transform body, Vector3 goal, int move) { if (u == att) moved++; }
            var ordered = new List<AppliedPlay>();
            void Ordered(AppliedPlay p) { if (p != null) ordered.Add(p); }
            var ends = new List<(string State, int Frame)>();
            void AppliedEnded(SecondFace.Game.Fighting.Fighter f, string state, bool intoWalk) { if (f == fa) { ends.Add((state, Time.frameCount)); } }
            var watch = new GameObject("RiposteDownWatch").AddComponent<DownWatch>();
            watch.View = av;
            c.MoveEnded += Ended;
            uint? found = null; var tried = 0; const uint start = 1u; const int cap = 10000;
            var n0 = 0;
            try
            {
                yield return Free(c, att);
                // into reach by the fight's own moves, as the melee fixture
                att.C.Ap = CombatRules.MaxAp(att.C);
                for (var mv = 1; mv <= 4 && !b.Preview(att, def).Ok; mv++)
                {
                    var dist0 = Tactics.Dist(def.PX, def.PZ, att.PX, att.PZ);
                    var dAt = WorldOrigin.ToUnity(def.PX, c.BodyOf(def).position.y, def.PZ);
                    var toAtt = WorldOrigin.ToUnity(att.PX, dAt.y, att.PZ) - dAt; toAtt.y = 0f; toAtt.Normalize();
                    Assert.That(UnityEngine.AI.NavMesh.SamplePosition(dAt + toAtt * (Mathf.Max(c.HoleOf(def), 0.5f) + 0.05f), out var sh, 0.5f, UnityEngine.AI.NavMesh.AllAreas), Is.True, $"set-up move {mv}: a spot on the mesh by {def.C.Id}");
                    var m0 = moved;
                    att.C.Ap = CombatRules.MaxAp(att.C);
                    yield return (IEnumerator)moveM.Invoke(c, new object[] { att, sh.position });
                    var t1 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - t1 < 15f && moved == m0) yield return null;
                    att.C.Ap = CombatRules.MaxAp(att.C);
                    var dist1 = Tactics.Dist(def.PX, def.PZ, att.PX, att.PZ);
                    Debug.Log($"FightMoveTests RIPOSTE set-up move {mv} of {att.C.Id} toward {def.C.Id}: {dist0:0.00} m -> {dist1:0.00} m left");
                    Assert.That(b.Preview(att, def).Ok || dist0 - dist1 >= 0.5, Is.True, $"set-up move {mv} gained at least 0.5 m");
                }
                att.C.Ap = CombatRules.MaxAp(att.C);
                var pv = b.Preview(att, def);
                Assert.That(pv.Ok, Is.True, $"the attacker in reach of {def.C.Id} ({pv.Reason})");
                var dw = CombatRules.WeaponOf(def.C).def;
                Assert.That(CombatRules.IsMelee(dw) && Battle.Distance(att, def) <= CombatRules.MeleeReach(dw) && CombatRules.CanAttack(def.C).Ok, Is.True, "the defender can answer: a blade, the attacker in its reach");
                // THE ARRANGEMENT: the attacker's HP low, then the RNG state from Core's own rolls on clones (no side effects on the battle)
                att.C.Sheet.Hp = 1;
                att.Hidden = false;   // (as Battle.Attack does first)
                var optsA = b.OptsFor(att, def); var optsD = b.OptsFor(def, att);
                var jA = Newtonsoft.Json.JsonConvert.SerializeObject(att.C); var jD = Newtonsoft.Json.JsonConvert.SerializeObject(def.C);
                Combatant Clone(string j) => Newtonsoft.Json.JsonConvert.DeserializeObject<Combatant>(j);
                Assert.That(CombatRules.HitChance(Clone(jA), Clone(jD), optsA), Is.EqualTo(CombatRules.HitChance(att.C, def.C, optsA)), "the clones' blow as the combatants'");
                Assert.That(CombatRules.HitChance(Clone(jD), Clone(jA), optsD), Is.EqualTo(CombatRules.HitChance(def.C, att.C, optsD)), "the clones' riposte as the combatants'");
                for (var i = 0; i < cap && found == null; i++)
                {
                    tried++;
                    var rng = new SecondFace.Core.Rng(start + (uint)i);
                    var A = Clone(jA); var D = Clone(jD);
                    A.Ap -= pv.Ap;
                    var r1 = CombatRules.ResolveAttack(rng, A, D, optsA);
                    if (r1.Jammed || r1.Fumble != null || r1.Hits.Count == 0 || r1.Hits.Any(h => h.Hit)) continue;
                    var r2 = CombatRules.ResolveAttack(rng, D, A, optsD);
                    if (r2.Killed) found = start + (uint)i;
                }
                Assert.That(found, Is.Not.Null, $"the arrangement: no RNG state in {cap} from {start} gives a clean miss and a killing riposte (the cap is never widened)");
                b.Rng.State = found.Value;
                b.PlayResolved += Ordered; SecondFace.Game.Fighting.Fighter.AppliedRootEnded += AppliedEnded;
                n0 = b.History.Count;
                yield return (IEnumerator)attackM.Invoke(c, new object[] { att, def, null, false, null });
                var t2 = Time.realtimeSinceStartup;
                while (watch.Frame < 0 && Time.realtimeSinceStartup - t2 < 10f) yield return null;
                for (var k = 0; k < 30; k++) yield return null;   // (ends read a little past the fall)
            }
            finally
            {
                b.PlayResolved -= Ordered; SecondFace.Game.Fighting.Fighter.AppliedRootEnded -= AppliedEnded; c.MoveEnded -= Ended;
                Object.Destroy(watch.gameObject);
            }
            // precondition, from the battle's results
            var hit = b.History.Skip(n0).LastOrDefault(h => h.Kind == "attack" && h.Attacker == att && h.Defender == def);
            Assert.That(hit, Is.Not.Null, "the attack resolved");
            var rip = hit.Followups.FirstOrDefault(x => x.Kind == "riposte");
            Debug.Log($"FightMoveTests RIPOSTE: RNG state {found} ({tried} tried from {start}); {att.C.Id} (HP 1) at {def.C.Id}: the blow {(hit.Result.Hits.Any(h => h.Hit) ? "HIT" : "missed")}, "
                      + $"the riposte {(rip == null ? "NONE" : rip.Result.Killed ? "killed" : "did not kill")}; {att.C.Id} {(att.Alive ? "alive" : "dead")}; its fall began f{watch.Frame}; "
                      + $"the plays ordered: {string.Join("; ", ordered)}; its ends: {string.Join(", ", ends.Select(e => $"{e.State} f{e.Frame}"))}");
            Assert.That(hit.Result.Hits.Count > 0 && hit.Result.Hits.All(h => !h.Hit) && rip != null && rip.Result.Killed && !att.Alive, Is.True,
                "precondition, from the battle's results: the blow missed and its riposte killed the attacker");
            // the judge, from the ordered plays: each of the attacker's rounds' plays ended before its fall began
            var strikes = hit.Strikes.Where(p => p != null).ToList();
            Assert.That(strikes.Count, Is.GreaterThan(0), "the attacker's rounds ordered its blow");
            Assert.That(strikes.All(p => p.Shifts), Is.True, "its blow's plays apply their root (their ends exact to the frame)");
            Assert.That(watch.Frame, Is.GreaterThanOrEqualTo(0), "the attacker's fall began");
            var used = new HashSet<int>(); var bad = new List<string>();
            foreach (var p in strikes)
            {
                var k = -1;
                for (var i = 0; i < ends.Count; i++) if (!used.Contains(i) && ends[i].State == p.State) { k = i; break; }
                if (k >= 0) used.Add(k);
                var endF = k >= 0 ? ends[k].Frame : -1;
                Debug.Log($"FightMoveTests RIPOSTE: {p}: ended f{endF}, the fall f{watch.Frame} ({(endF >= 0 && endF < watch.Frame ? $"{watch.Frame - endF} frame(s) after" : "NOT AFTER")})");
                if (endF < 0 || endF >= watch.Frame) bad.Add($"{p}: {(endF < 0 ? "never ended" : $"ended f{endF}")}, the fall f{watch.Frame}");
            }
            Assert.That(bad, Is.Empty, "the attacker's fall begins after the last of its rounds' plays has ended");
        }

        /// <summary>(relaunch 53) The frame a view's fall began (<see cref="SecondFace.Game.Fighting.AnimatedUnitView.Down"/>), read in a LateUpdate
        /// after every other (a fall is begun in an Update or a coroutine, before any LateUpdate of its frame).</summary>
        [DefaultExecutionOrder(32000)]
        private sealed class DownWatch : MonoBehaviour
        {
            public SecondFace.Game.Fighting.AnimatedUnitView View;
            public int Frame = -1;
            private void LateUpdate() { if (Frame < 0 && View != null && View.Down) Frame = Time.frameCount; }
        }

        /// <summary>(R1, ruled 2026-12-03 21:05Z) The broad check on the seeded raiders' fight (20261202, at full strength, played by the AI
        /// for 60 decisions or to its end): no standing body more than 1 cm off its place in any frame (the step judge's (2),
        /// <see cref="JudgeSteps"/>). Why its own case: this fight was AnAppliedPlayEndsOnTheBattlesPlaceTakenAtResolution's until A2 (ii) put
        /// rifle_lower in place; it then ordered no root-applying play (r50p: 0 applied ends) and could not prove the applied-end checks, which
        /// moved to a constructed melee fight. Precondition: at least 40 AI decisions. The judge reads all of it as before, and any other
        /// finding it makes still fails this case (nothing it reads is dropped).</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator ASeededFightKeepsEveryStandingBodyOnItsPlace()
        {
            LogAssert.ignoreFailingMessages = true;
            Walkabout walk = null;
            yield return TributeFight(w => walk = w, weak: false, seed: TributeSeeds[1], who: "ASeededFightKeepsEveryStandingBodyOnItsPlace");
            var c = walk.Combat;
            // (the player's turn played as its own coroutine beside the frame-by-frame reads, never inside them: nested, it held every read
            // below for the whole turn, and (c) read a move's end after the turn's next move had taken the place on, u36 and u37t; ruled
            // 2026-12-03. The loop ends between turns, as before)
            var playing = false;
            IEnumerator PlayTurn() { try { yield return c.PlayerTurnByAi(); } finally { playing = false; } }
            var j = new StepJudged();
            yield return JudgeSteps(walk, j, d => d < 60 || playing, () => { if (c.PlayersTurn && !playing) { playing = true; walk.StartCoroutine(PlayTurn()); } }, 480f);
            Assert.That(j.Decisions, Is.GreaterThanOrEqualTo(40), "AI decisions read (else this proves too little)");
            Assert.That(j.Pushed, Is.EqualTo(0), $"frames with a standing body more than 1 cm off its place (most {j.StandMax * 1000f:0.0} mm)");
            Assert.That(j.Bad, Is.Empty);
        }

        /// <summary>(S4, ruled 2026-12-03 16:25Z) A chained move issued during a walk's end turn cancels the turn and walks on. In the raiders'
        /// fight, in the player's turn, an ally the AI moves walks about 3 m, its end turn set 90° off its heading so that one is under way; a
        /// second move (the fight's own, Combat.MoveUnit) is issued the frame it arrives, 2 and 5 frames on. Each: the end turn cancelled
        /// (never reaching its facing), the chained move walking within 3 frames of its issue (the carve's latency; u50b3 paused 2-6 frames
        /// for the end turn, once 68), and the chain's last move's own end turn exact (0.01°). Logged "S4:" with the frames.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator S4AChainedMoveIssuedInAWalksEndTurnCancelsItAndWalksOn()
        {
            LogAssert.ignoreFailingMessages = true;
            Walkabout walk = null;
            yield return TributeFight(w => walk = w);
            var c = walk.Combat;
            var t0 = Time.realtimeSinceStartup;
            while (c.Active && !c.PlayersTurn && Time.realtimeSinceStartup - t0 < 300f) yield return null;
            Assert.That(c.PlayersTurn, Is.True, "the player's turn");
            var b = c.Battle;
            var moveM = typeof(Combat).GetMethod("MoveUnit", Np);
            var views = (System.Collections.IDictionary)typeof(Combat).GetField("_views", Np).GetValue(c);
            var controlled = (HashSet<BattleUnit>)typeof(Combat).GetField("_controlled", Np).GetValue(c);
            foreach (var h in b.Units.Where(h => h.Hostile)) h.Watch = null;
            var allies = b.Units.Where(u => !u.Hostile && u.InFight && u.Alive && !controlled.Contains(u) && views[u] is SecondFace.Game.Fighting.AnimatedUnitView).ToList();
            Assert.That(allies.Count, Is.GreaterThanOrEqualTo(1), "an ally the AI moves");
            var a = allies[0]; var v = (SecondFace.Game.Fighting.AnimatedUnitView)views[a];
            Vector3? Spot(Vector3 from, float metres, int k)
            {
                for (var i = 0; i < 16; i++)
                {
                    var ang = (k * 67f + i * 22.5f) * Mathf.Deg2Rad;
                    if (!UnityEngine.AI.NavMesh.SamplePosition(from + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * metres, out var h, 0.5f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                    var path = new UnityEngine.AI.NavMeshPath();
                    if (!UnityEngine.AI.NavMesh.CalculatePath(from, h.position, UnityEngine.AI.NavMesh.AllAreas, path) || path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) continue;
                    var len = 0f; for (var j = 1; j < path.corners.Length; j++) len += Vector3.Distance(path.corners[j - 1], path.corners[j]);
                    if (len > metres * 1.3f) continue;
                    if (b.Units.Any(o => o != a && o.Alive && new Vector2((float)WorldOrigin.UnityX(o.PX) - h.position.x, (float)WorldOrigin.UnityZ(o.PZ) - h.position.z).magnitude < 1.2f)) continue;
                    return h.position;
                }
                return null;
            }
            var begun = new List<int>(); var turned = new List<(double Facing, float Yaw, int Frame)>();
            void Begun(BattleUnit u, Transform body, Vector3 from, Vector3 goal, float planned, IReadOnlyList<Vector3> corners, int move) { if (u == a) begun.Add(Time.frameCount); }
            void TurnedOn(SecondFace.Game.Fighting.AnimatedUnitView tv, double facing, float yaw) { if (tv == v) turned.Add((facing, yaw, Time.frameCount)); }
            c.MoveBegun += Begun; SecondFace.Game.Fighting.AnimatedUnitView.Turned += TurnedOn;
            var bad = new List<string>(); var exercised = 0;
            try
            {
                foreach (var after in new[] { 0, 2, 5 })
                {
                    yield return Free(c, a);
                    a.C.Ap = CombatRules.MaxAp(a.C);
                    var g1 = Spot(v.Body.position, 3f, after + 1);
                    Assert.That(g1, Is.Not.Null, $"a spot for the first move ({after})");
                    var start = v.Body.position;
                    c.StartCoroutine((IEnumerator)moveM.Invoke(c, new object[] { a, g1.Value }));
                    var tw = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - tw < 5f && !v.Walking) yield return null;
                    // (its end turn 90° off the walk's heading: one under way at the chained move's issue)
                    var heading = F(g1.Value - start); var cancelled = (double)Mathf.Repeat(Quaternion.LookRotation(heading.sqrMagnitude > 1e-4f ? heading : Vector3.forward).eulerAngles.y + 90f, 360f);
                    v.FaceWalk(cancelled);
                    tw = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - tw < 15f && v.Walking) yield return null;
                    var arrived = Time.frameCount;
                    for (var i = 0; i < after; i++) yield return null;
                    var inTurn = v.Moving && !v.Walking;
                    int cancels0 = SecondFace.Game.Fighting.AnimatedUnitView.EndTurnsCancelled, begun0 = begun.Count, turned0 = turned.Count;
                    var g2 = Spot(v.Body.position, 2.5f, after + 7);
                    Assert.That(g2, Is.Not.Null, $"a spot for the chained move ({after})");
                    var issue = Time.frameCount; var p0 = v.Body.position;
                    c.StartCoroutine((IEnumerator)moveM.Invoke(c, new object[] { a, g2.Value }));
                    int walking = -1, moved = -1;
                    tw = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - tw < 15f && (walking < 0 || moved < 0))
                    {
                        if (walking < 0 && v.Walking) walking = Time.frameCount;
                        if (moved < 0 && F(v.Body.position - p0).magnitude > 1e-3f) moved = Time.frameCount;
                        if (walking < 0 || moved < 0) yield return null;
                    }
                    tw = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - tw < 15f && v.Moving) yield return null;
                    var cancels = SecondFace.Game.Fighting.AnimatedUnitView.EndTurnsCancelled - cancels0;
                    var turnsNow = turned.Skip(turned0).ToList();
                    var reachedCancelled = turnsNow.Any(t => System.Math.Abs(Mathf.DeltaAngle((float)t.Facing, (float)cancelled)) < 0.01f && t.Frame < (walking < 0 ? int.MaxValue : walking));
                    var last = turnsNow.Count > 0 ? turnsNow[^1] : default;
                    var lastOff = turnsNow.Count > 0 ? Mathf.Abs(Mathf.DeltaAngle(last.Yaw, (float)last.Facing)) : float.NaN;
                    var line = $"{a.C.Id}: chained move issued {after} frame(s) after its arrival (f{arrived}, issue f{issue}), {(inTurn ? "its end turn under way" : "no end turn under way")}: "
                        + $"cancelled {cancels}, begun {(begun.Count > begun0 ? $"+{begun[begun0] - issue}" : "never")}, walking {(walking >= 0 ? $"+{walking - issue}" : "never")}, moving {(moved >= 0 ? $"+{moved - issue}" : "never")}; "
                        + $"the cancelled facing {(reachedCancelled ? "REACHED" : "not reached")}; the chain's last end turn {(turnsNow.Count > 0 ? $"to {last.Facing:0.000}, {lastOff:0.0000} deg off" : "none")}";
                    Debug.Log($"S4: {line}");
                    if (inTurn) exercised++;
                    if (inTurn && (cancels != 1 || reachedCancelled)) bad.Add($"{line}: its end turn not cancelled");
                    if (walking < 0 || walking - issue > 3) bad.Add($"{line}: not walking within 3 frames of its issue");
                    if (turnsNow.Count == 0 || lastOff > 0.01f) bad.Add($"{line}: the chain's last move's facing not exact");
                    Stand(c, a);
                    yield return Wait(1f);
                }
            }
            finally { c.MoveBegun -= Begun; SecondFace.Game.Fighting.AnimatedUnitView.Turned -= TurnedOn; }
            Debug.Log($"S4: 3 cases, {exercised} with the end turn under way at the issue, {bad.Count} failed");
            Assert.That(exercised, Is.GreaterThan(0), "a chained move issued with the end turn under way");
            Assert.That(bad, Is.Empty, string.Join("\n", bad));
        }

        /// <summary>F3's events at source (ruled 2026-11-29): a move walked on without waiting is said ended only once its body has
        /// arrived, the lead-in before its walk included (a break from cover; a rise from prone), and over a whole chain of legs that the
        /// unit's next action waits for (Arrive's patience is the walk's own); each leg queued onto a walk ends naming its own goal. The
        /// moves are the fight's own (Combat.MoveUnit, by reflection), made for allies the AI moves, in the player's turn (when nobody
        /// else acts), with no held shots (a reaction makes a move waited for).</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator AWalkedOnMoveEndsOnArrivalAndEachLegNamesItsOwnGoal()
        {
            LogAssert.ignoreFailingMessages = true;
            Walkabout walk = null;
            yield return TributeFight(w => walk = w);
            var c = walk.Combat;
            var t0 = Time.realtimeSinceStartup;
            while (c.Active && !c.PlayersTurn && Time.realtimeSinceStartup - t0 < 300f) yield return null;
            Assert.That(c.PlayersTurn, Is.True, "the player's turn");
            var b = c.Battle;
            const System.Reflection.BindingFlags np = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var moveM = typeof(Combat).GetMethod("MoveUnit", np); var arriveM = typeof(Combat).GetMethod("Arrive", np);
            var views = (System.Collections.IDictionary)typeof(Combat).GetField("_views", np).GetValue(c);
            var controlled = (HashSet<BattleUnit>)typeof(Combat).GetField("_controlled", np).GetValue(c);
            foreach (var h in b.Units.Where(h => h.Hostile)) h.Watch = null;
            var begun = new List<(BattleUnit U, Vector3 Goal, int Id)>(); var ended = new List<(BattleUnit U, Vector3 Goal, Vector3 At, bool Moving, int Id)>();
            void Begun(BattleUnit u, Transform body, Vector3 from, Vector3 goal, float planned, IReadOnlyList<Vector3> corners, int move) => begun.Add((u, goal, move));
            void Ended(BattleUnit u, Transform body, Vector3 goal, int move) => ended.Add((u, goal, body.position, views[u] is IUnitView ev && ev.Walking, move));
            c.MoveBegun += Begun; c.MoveEnded += Ended;
            var allies = b.Units.Where(u => !u.Hostile && u.InFight && u.Alive && !controlled.Contains(u) && views[u] is SecondFace.Game.Fighting.AnimatedUnitView).ToList();
            Assert.That(allies.Count, Is.GreaterThanOrEqualTo(3), "three allies the AI moves");
            // a spot about this far on the ground, its way open, clear of everyone's place by the battle's spacing
            Vector3? Spot(BattleUnit u, Vector3 from, float metres, int k)
            {
                for (var i = 0; i < 16; i++)
                {
                    var ang = (k * 67f + i * 22.5f) * Mathf.Deg2Rad;
                    if (!UnityEngine.AI.NavMesh.SamplePosition(from + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * metres, out var h, 0.5f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                    var path = new UnityEngine.AI.NavMeshPath();
                    if (!UnityEngine.AI.NavMesh.CalculatePath(from, h.position, UnityEngine.AI.NavMesh.AllAreas, path) || path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) continue;
                    var len = 0f; for (var j = 1; j < path.corners.Length; j++) len += Vector3.Distance(path.corners[j - 1], path.corners[j]);
                    if (len > metres * 1.3f) continue;
                    if (b.Units.Any(o => o != u && o.Alive && new Vector2((float)WorldOrigin.UnityX(o.PX) - h.position.x, (float)WorldOrigin.UnityZ(o.PZ) - h.position.z).magnitude < 1.2f)) continue;
                    return h.position;
                }
                return null;
            }
            void Arrived(BattleUnit u, string what, int n)
            {
                var bs = begun.Where(x => x.U == u).ToList(); var es = ended.Where(x => x.U == u).ToList();
                Assert.That(es.Count, Is.EqualTo(n), $"{what}: {n} move end(s) said ({bs.Count} begun)");
                Assert.That(bs.Count, Is.EqualTo(n), $"{what}: {n} move(s) begun");
                for (var i = 0; i < n; i++)
                {
                    // (B2, ruled 2026-12-03 19:40Z) each end paired with its begin by the move's id
                    var pb = bs.Where(x => x.Id == es[i].Id).ToList();
                    Assert.That(pb.Count, Is.EqualTo(1), $"{what}: move {i + 1}'s end pairs with one begin by its id (B2)");
                    Assert.That(F(es[i].Goal - pb[0].Goal).magnitude, Is.LessThan(1e-3f), $"{what}: move {i + 1}'s end names its own goal");
                }
                var last = es[^1];
                Assert.That(last.Moving, Is.False, $"{what}: said ended while still under way");
                Assert.That(F(last.At - last.Goal).magnitude, Is.LessThanOrEqualTo(PlaceholderUnitView.SettleMax + 1e-3f), $"{what}: said ended {F(last.At - last.Goal).magnitude:0.000} m from its goal");
            }
            // (1) from cover: the turn to face and the break from cover before the walk. As the game comes to it: crouched in cover, up
            // to walk (the AI's "to walk") and the move in the same frame, so the body is still in cover_hold as its walk is asked for
            var a1 = allies[0]; var v1 = (SecondFace.Game.Fighting.AnimatedUnitView)views[a1];
            // (as the game brings a body into cover, ruled 2026-12-02: crouched, an aim, and the aim lowered with nothing done, the view's own
            // Lower after its quiet; the crouch alone left the body at its idle, u28)
            var was1 = a1.C.Stance; a1.C.Stance = Stances.Crouch; v1.OnStance(Stances.Crouch, b.OrderPlay(a1, Battle.StanceClip(was1, Stances.Crouch)));   // (A1, Q1: the crouch's clip ordered through the battle)
            var foe1 = b.Units.First(h => h.Hostile && h.Alive && c.BodyOf(h) != null);
            yield return v1.OnAim(c.BodyOf(foe1).position);
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 6f && !(v1.Fighter.Current ?? "").StartsWith("cover_hold")) yield return null;
            Assert.That(v1.Fighter.Current, Does.StartWith("cover_hold"), "the first ally crouched in cover (crouch, aim, lower)");
            a1.C.Ap = CombatRules.MaxAp(a1.C);
            yield return Free(c, a1);
            var g1 = Spot(a1, v1.Body.position, 3f, 0);
            Assert.That(g1, Is.Not.Null, "a spot for the move from cover");
            a1.C.Stance = Stances.Stand; v1.OnStance(Stances.Stand);
            Assert.That(v1.Fighter.Current, Does.StartWith("cover_hold"), "still in cover as the walk is asked for");
            c.StartCoroutine((IEnumerator)moveM.Invoke(c, new object[] { a1, g1.Value }));
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 15f && !ended.Any(e => e.U == a1)) yield return null;
            Arrived(a1, "a move from cover", 1);
            Stand(c, a1);
            // (2) from prone: the rise to a crouch before the walk
            var a2 = allies[1]; var v2 = (SecondFace.Game.Fighting.AnimatedUnitView)views[a2];
            a2.C.Stance = Stances.Prone; v2.OnStance(Stances.Prone);
            yield return Wait(1.5f);
            Assert.That(v2.Fighter.Current, Is.EqualTo("prone"), "the second ally lies prone (the rise before its walk follows)");
            a2.C.Ap = CombatRules.MaxAp(a2.C);
            yield return Free(c, a2);
            var g2 = Spot(a2, v2.Body.position, 2f, 3);
            Assert.That(g2, Is.Not.Null, "a spot for the move from prone");
            c.StartCoroutine((IEnumerator)moveM.Invoke(c, new object[] { a2, g2.Value }));
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 20f && !ended.Any(e => e.U == a2)) yield return null;
            Arrived(a2, "a move from prone", 1);
            Stand(c, a2);
            // (3) a chain of four legs, each onto the walk under way, its end waited for as the unit's next action waits (Arrive)
            var a3 = allies[2]; var v3 = (IUnitView)views[a3];
            yield return Free(c, a3);
            var at = v3.Body.position;
            for (var k = 0; k < 4; k++)
            {
                a3.C.Ap = CombatRules.MaxAp(a3.C);
                var g = Spot(a3, at, 3f, k + 1);
                Assert.That(g, Is.Not.Null, $"a spot for leg {k + 1}");
                c.StartCoroutine((IEnumerator)moveM.Invoke(c, new object[] { a3, g.Value }));
                at = WorldOrigin.ToUnity(a3.PX, g.Value.y, a3.PZ);
                yield return null;
            }
            c.StartCoroutine((IEnumerator)arriveM.Invoke(c, new object[] { a3 }));
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 40f && ended.Count(e => e.U == a3) < 4) yield return null;
            Arrived(a3, "a chain of four legs", 4);
            Stand(c, a3);
            c.MoveBegun -= Begun; c.MoveEnded -= Ended;
        }

        /// <summary>F3's marks (ruled 2026-11-28; set up so that it is tested, ruled 2026-11-29): while a watched move's body is on its way,
        /// the mover's marks (the cover each fighter has from it) are read from where its body is, within a field cell, never from the goal
        /// the battle already holds. The fight of the same fight's test met no cover change mid-walk (u22b: the cover from the goal never
        /// differed from the body's), so here the player's walk is chosen for one: a point in reach whose planned path, against some
        /// enemy, is in other cover than its goal for at least a metre.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator AMoversMarksAreReadFromItsBodyAsItPassesCover()
        {
            LogAssert.ignoreFailingMessages = true;
            Walkabout walk = null;
            yield return TributeFight(w => walk = w);
            var t0 = Time.realtimeSinceStartup;
            var c = walk.Combat;
            var walkingM = typeof(Combat).GetMethod("Walking", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var found = false; var tries = 0; var watch = new GameObject("marks' watch").AddComponent<Watch>(); watch.C = c;
            t0 = Time.realtimeSinceStartup;
            while (!found && tries < 3 && c.Active && Time.realtimeSinceStartup - t0 < 400f)
            {
                // to the player's turn (the others' turns played as they come)
                while (c.Active && !c.PlayersTurn && Time.realtimeSinceStartup - t0 < 400f) yield return null;
                if (!c.Active || !c.PlayersTurn) break;
                var b = c.Battle; var me = b.Current;
                var t1 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t1 < 15f && !c.ReachReady) yield return null;
                tries++;
                // (Combat.Marks gives a cover mark only when the acting unit's weapon is not a melee one: the mover given a firearm by the
                // game's own equip, the pack's (ruled 2026-12-02; the player came to u29's fight unarmed and no foe had a mark))
                {
                    var held = CombatRules.WeaponOf(me.C).def;
                    Debug.Log($"FightMoveTests: marks' set-up: {me.C.Id} holds {held.Kind} (melee {CombatRules.IsMelee(held)})");
                    if (CombatRules.IsMelee(held))
                    {
                        SecondFace.Core.Inventory.Inv.AddItem(me.C.Inv, SecondFace.Core.Inventory.Inv.MakeItem("w_pistol9"));
                        var gi = me.C.Inv.Items.FindIndex(x => x.Def == "w_pistol9");
                        Assert.That(SecondFace.Core.Inventory.Inv.Equip(me.C.Inv, gi, "primary"), Is.True, "the firearm equipped");
                        SecondFace.Core.Inventory.Inv.SyncGear(me.C.Sheet, me.C.Inv);
                        me.C.Inv.Active = "primary";
                        typeof(Combat).GetMethod("MarksDirty", Np).Invoke(c, null);
                        yield return null; yield return null;
                    }
                    Assert.That(CombatRules.IsMelee(CombatRules.WeaponOf(me.C).def), Is.False, "the mover holds a firearm (Combat.Marks marks cover for a gun alone)");
                }
                // the walk: in reach; along its planned path, against some enemy, the cover differs from its goal's for the longest stretch
                string Level(double x, double z, BattleUnit e) { var cs = b.CoverAt(me, x, z, e, e.PX, e.PZ); return cs.Level == "half" && cs.HighGround ? "none" : cs.Level; }
                var body = c.BodyOf(me);
                var from = WorldOrigin.ToUnity(me.PX, body.position.y, me.PZ);
                if (UnityEngine.AI.NavMesh.SamplePosition(from, out var fh, 1f, UnityEngine.AI.NavMesh.AllAreas)) from = fh.position;
                var foes = b.Units.Where(u => u.Hostile && u.InFight && u.Alive).ToList();
                // (a foe's cover from the mover changes only where the foe stands by something: one raider first moves, by the fight's
                // own move, to the nearest spot in its reach with cover round it; u27 found the raiders in the open)
                if (tries == 1 && foes.Count > 0)
                {
                    var foe = foes.OrderBy(f => Tactics.Dist(f.PX, f.PZ, me.PX, me.PZ)).First();
                    (double X, double Z)? cover = null; var cd = double.MaxValue;
                    for (var gx = -6.0; gx <= 6.0; gx += 0.5)
                        for (var gz = -6.0; gz <= 6.0; gz += 0.5)
                        {
                            double x = foe.PX + gx, z = foe.PZ + gz; var d = System.Math.Sqrt(gx * gx + gz * gz);
                            if (d < 1.0 || d >= cd || b.Geometry.CoverAround(x, z).Count == 0) continue;
                            if (b.Units.Any(o => o != foe && o.Alive && Tactics.Dist(o.PX, o.PZ, x, z) < 1.2)) continue;
                            if (!UnityEngine.AI.NavMesh.SamplePosition(WorldOrigin.ToUnity(x, body.position.y, z), out var ch, 0.3f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                            cover = (x, z); cd = d;
                        }
                    Debug.Log($"FightMoveTests: marks' set-up: {foe.C.Id} to cover {(cover != null ? $"{cd:0.0} m away" : "none within 6 m")}");
                    if (cover != null)
                    {
                        foe.C.Ap = CombatRules.MaxAp(foe.C);
                        var moveM = typeof(Combat).GetMethod("MoveUnit", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        var fb = c.BodyOf(foe);
                        yield return Free(c, foe);
                        yield return (IEnumerator)moveM.Invoke(c, new object[] { foe, WorldOrigin.ToUnity(cover.Value.X, fb != null ? fb.position.y : body.position.y, cover.Value.Z) });
                        t1 = Time.realtimeSinceStartup;
                        while (Time.realtimeSinceStartup - t1 < 12f && (bool)walkingM.Invoke(c, new object[] { foe })) yield return null;
                        Stand(c, foe);
                        yield return Wait(0.5f);
                    }
                }
                // (only against fighters the HUD gives a cover mark, ruled 2026-12-02: the mover's marks are read for those alone)
                var hudF = (List<SecondFace.Game.UI.CombatHud.Fighter>)typeof(Combat).GetField("_fighters", Np).GetValue(c);
                var hudS = (List<TurnSlot>)typeof(Combat).GetField("_slots", Np).GetValue(c); var hudN = (int)typeof(Combat).GetField("_fighterCount", Np).GetValue(c);
                var marked = new HashSet<BattleUnit>();
                for (var i = 0; i < hudN && i < hudF.Count && i < hudS.Count; i++) if (hudF[i].Cover != null) marked.Add(hudS[i].Unit);
                Debug.Log($"FightMoveTests: marks' foes with a HUD cover mark: {string.Join(", ", foes.Where(marked.Contains).Select(f => f.C.Id))} (of {foes.Count})");
                Vector3 best = default; var bestN = 0; var bestWho = "";
                var cands = c.ReachMap != null ? c.ReachMap.Points.Where(p => p.Ap >= 1 && p.Metres >= 2.0 && p.Metres <= 9.0).OrderBy(p => p.Metres).Take(160).ToList() : new List<ReachPoint>();
                foreach (var p in cands)
                {
                    var to = WorldOrigin.ToUnity(p.X, body.position.y, p.Z);
                    if (!UnityEngine.AI.NavMesh.SamplePosition(to, out var th, 2f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                    var path = new UnityEngine.AI.NavMeshPath();
                    if (!UnityEngine.AI.NavMesh.CalculatePath(from, th.position, UnityEngine.AI.NavMesh.AllAreas, path) || path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) continue;
                    double gx = WorldOrigin.WorldX(th.position.x), gz = WorldOrigin.WorldZ(th.position.z);
                    foreach (var e in foes.Where(marked.Contains))
                    {
                        var atGoal = Level(gx, gz, e); var n = 0;
                        for (var i = 1; i < path.corners.Length; i++)
                        {
                            var a = path.corners[i - 1]; var ab = path.corners[i] - a; var len = new Vector2(ab.x, ab.z).magnitude;
                            for (var d = 0.0; d < len; d += Battle.CacheCell)
                            {
                                var q = a + ab * (float)(d / System.Math.Max(1e-6, len));
                                if (Level(WorldOrigin.WorldX(q.x), WorldOrigin.WorldZ(q.z), e) != atGoal) n++;
                            }
                        }
                        if (n > bestN) { bestN = n; best = th.position; bestWho = $"{e.C.Id} ({atGoal} from the goal)"; }
                    }
                }
                Debug.Log($"FightMoveTests: marks' walk for {me.C.Id}: {bestN} cells of other cover than the goal's against {bestWho}, of {cands.Count} points in reach");
                if (bestN * Battle.CacheCell < 1.0) { yield return c.PlayerTurnByAi(); continue; }
                found = true;
                var ap = me.C.Ap; var frames0 = watch.MarkFrames; var differs0 = watch.GoalDiffers;
                c.CancelPreview();
                c.TapGround(best);
                yield return null;
                c.TapGround(best);
                t1 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t1 < 3f && !(bool)walkingM.Invoke(c, new object[] { me })) yield return null;
                Assert.That((bool)walkingM.Invoke(c, new object[] { me }), Is.True, "the chosen walk began");
                while (Time.realtimeSinceStartup - t1 < 20f && (bool)walkingM.Invoke(c, new object[] { me })) yield return null;
                yield return null;
                Assert.That(me.C.Ap, Is.LessThan(ap), "the walk's AP spent");
                Debug.Log($"FightMoveTests: marks over the walk: {watch.MarkFrames - frames0} frames read from the body, {watch.GoalDiffers - differs0} where the cover from the goal differed");
                Assert.That(watch.MarkFrames - frames0, Is.GreaterThan(0), "the mover's marks were read from its body while it walked");
                Assert.That(watch.GoalDiffers - differs0, Is.GreaterThan(0), "and met a cover change mid-walk (else this proves nothing)");
            }
            Assert.That(found, Is.True, $"a walk past a cover change within reach in {tries} of the player's turns");
            Assert.That(watch.Bad.Where(x => x.Contains("mark")), Is.Empty);
            Object.Destroy(watch.gameObject);
        }

        /// <summary>The same fight (Shale's raiders, from one save and seed) four times, re-centred twice and not twice: the battle's log
        /// alike in all four; and every move the player sees ends with the body on the battle's goal: walked all the way (its length within
        /// 5 % of the path's, never past the goal and back), braking as a walk does (its speed over the last half metre falls, no frame's
        /// step above the walk's own, the locomotion's Speed easing to a stand), the last of it settled by no more than a walking frame's
        /// step (1.4 m/s at 60 fps). A body held off its spot by another's avoidance fails here, with both agents' radii and spacing.</summary>
        [UnityTest, Timeout(3600000)]
        public IEnumerator TheSameFightGoesTheSameWayAndEveryMoveEndsOnItsSpot()
        {
            LogAssert.ignoreFailingMessages = true;
            Bootstrap boot = null;
            yield return BootTests.Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            var g = walk.Game;
            foreach (var id in new[] { "npc_rd_t1", "npc_rd_t2", "npc_rd_t3", "npc_rd_t4" }) g.Npcs[id] = new SecondFace.Core.State.NpcSave { Hp = 1 };
            g.SetFlag("tribute_day", true);
            walk.Settle();
            var t0 = Time.realtimeSinceStartup;
            Townsperson raider = null;
            while (Time.realtimeSinceStartup - t0 < 60f && (raider = walk.People.StandingPeople.FirstOrDefault(p => p != null && p.Def != null && p.Def.Id == "npc_rd_t1")) == null) { PartyTests.Quiet(walk); yield return null; }
            Assert.That(raider, Is.Not.Null, "the raiders came");
            // the fixed town state (ruled 2026-12-02: comparable run to run): the clock at ten in the morning, paused; everyone where the hour
            // has them (snapped, the patrols' turns from a fixed seed); the walker set down 9 m from the first raider towards where it began
            // (placed, not walked: a walk's stop varies with the frames)
            if (boot.Stage.Clock != null) { boot.Stage.Clock.Minutes = System.Math.Floor(boot.Stage.Clock.Minutes / 1440) * 1440 + 600; boot.Stage.Clock.Paused = true; g.Minutes = boot.Stage.Clock.Minutes; }
            Snap(boot);
            yield return null;
            var near = raider.transform.position + (walk.Walker.transform.position - raider.transform.position).normalized * 9f;
            Assert.That(UnityEngine.AI.NavMesh.SamplePosition(near, out var nh, 4f, UnityEngine.AI.NavMesh.AllAreas), Is.True, "a spot 9 m from the raiders");
            walk.Walker.GoTo(walk.Walker.transform.position);
            walk.Walker.Agent.Warp(nh.position);
            yield return Wait(3f);
            PartyTests.Quiet(walk);
            Debug.Log($"FightMoveTests: the fixed town state: minute {g.Minutes:0}, the walker at {walk.Walker.transform.position}, the first raider at {raider.transform.position}");
            Assert.That(boot.Save("fight_moves"), Is.Not.Null, "saved before the fight");
            var logs = new List<(string Tag, List<string> Lines)>();
            // (ruled 2026-12-03) the units' facings at each of the AI's decisions, per fight; each turn onto a facing; each step's place
            var faceLogs = new List<(string Tag, List<string> Lines)>();
            var turns = 0; var turnWorst = 0f; var turnWho = "";
            int stepsData = 0, stepsBody = 0, stepsPhysics = 0, stepsCut = 0, stepsOff = 0; var stepGapMax = 0f; var stepGapWho = "";
            var lateralMax = 0f; var lateralWho = "";
            var k2 = new List<float>(); var k2Worst = 0f; var k2WorstAt = ""; var bad = new List<string>(); var seen = 0; var cut = 0; var joints = 0; var jointsOld = 0; var jointsC = 0; int progLine = 0, progChord = 0; var jointCWorst = float.PositiveInfinity; var jointCWorstAt = ""; int markFrames = 0, goalDiffers = 0, yFrames = 0, yOff = 0; var metres = 0f;
            var plans = new List<(double Ms, int Reads, int Turns, int Shrunk, int InPlace, int Held)>(); var meshLate = 0; var stalls = new List<string>();
            int standFrames = 0, pushed = 0; var standMax = 0f; var standWho = "";
            var carve0 = (Changes: walk.Combat.CarveChanges, Errors: walk.Combat.CarveErrors); walk.Combat.CarveFrames.Clear();
            foreach (var (tag, recentre, seed) in Seeds.SelectMany(s => new[] { ($"{s}A", true, s), ($"{s}B", false, s) }))
            {
                Assert.That(boot.Load("fight_moves"), Is.True, "loaded");
                yield return null;
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 300f && (boot.Walkabout == null || !boot.Walkabout.Ready || !boot.Walkabout.Placed)) yield return null;
                walk = boot.Walkabout; g = walk.Game;
                if (boot.Stage.Clock != null) { boot.Stage.Clock.Minutes = g.Minutes; boot.Stage.Clock.Paused = true; }
                yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 60f && !walk.People.StandingPeople.Any(p => p != null && p.Def != null && p.Def.Id == "npc_rd_t1")) { PartyTests.Quiet(walk); yield return null; }
                Snap(boot);
                yield return Wait(5f);
                PartyTests.Quiet(walk);
                Combat.Recentres = recentre;
                g.RngState = seed;
                var lines = new List<string>();
                void Grab(string msg, string st, LogType lt) { if (msg.StartsWith("Combat AI:") || msg.StartsWith("Combat log:")) lines.Add(System.Text.RegularExpressions.Regex.Replace(msg, @" at [\d.]+s \([\d.]+ ms\)", "")); }
                Application.logMessageReceived += Grab;
                var faces = new List<string>();
                void Faces(string msg, string st, LogType lt)
                {
                    if (!msg.StartsWith("Combat AI:") || walk.Combat.Battle == null) return;
                    faces.Add(string.Join(" ", walk.Combat.Battle.Units.Select(x => $"{x.C.Id} {(double.IsNaN(x.Facing) ? "unset" : x.Facing.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture))}")));
                }
                Application.logMessageReceived += Faces;
                var tagNow = tag;
                var fallbacks0 = PlaceholderUnitView.SettleFallbacks;
                int cutWaits0 = SecondFace.Game.Fighting.Fighter.Deferrals, cutBound0 = SecondFace.Game.Fighting.Fighter.DeferredAtBound;
                var s1a = S1Counts();
                int stepClamps0 = PlaceholderUnitView.StepClamps, stepDrifts0 = PlaceholderUnitView.StepDrifts, stepFrames0 = PlaceholderUnitView.StepFrames;
                void TurnedOn(SecondFace.Game.Fighting.AnimatedUnitView v, double facing, float yaw)
                {
                    turns++;
                    var off = Mathf.Abs(Mathf.DeltaAngle(yaw, (float)facing));
                    if (off > turnWorst) { turnWorst = off; turnWho = $"{tagNow} {v.Unit?.C?.Id}"; }
                    if (off > 0.01f && bad.Count < 60) bad.Add($"{tagNow} {v.Unit?.C?.Id}: turned to {yaw:0.000} deg, {off:0.000} off its facing {facing:0.000}");
                }
                void Stepped(Combat.ShiftRecord r)
                {
                    if (r.Logical) { stepsData++; if (r.CutShort) stepsCut++; if (r.Gap > stepGapMax) { stepGapMax = r.Gap; stepGapWho = $"{tagNow} {r.Unit.C.Id} {r.Why}"; } }
                    else if (r.Source == "physics") stepsPhysics++; else stepsBody++;
                    if (r.Logical && r.Gap > 0.01f && bad.Count < 60) bad.Add($"{tagNow} {r.Unit.C.Id}: {r.Why} ended {r.Gap * 1000f:0.0} mm from its place by the clip's data{(r.CutShort ? $" (cut short by {r.CutBy})" : "")}");
                }
                SecondFace.Game.Fighting.AnimatedUnitView.Turned += TurnedOn;
                var watch = new GameObject("fight moves' watch").AddComponent<Watch>();
                watch.C = walk.Combat;
                void Begun(BattleUnit u, Transform body, Vector3 from, Vector3 goal, float planned, IReadOnlyList<Vector3> corners, int move)
                {
                    var m = new Move { Id = move, Unit = u.C.Id, From = from, Goal = goal, Planned = planned, Body = body, Animator = body.GetComponentInChildren<Animator>() };
                    if (corners != null) m.Corners.AddRange(corners);
                    var mag = body.GetComponent<UnityEngine.AI.NavMeshAgent>();
                    if (mag != null) { var v0 = mag.velocity; v0.y = 0f; m.V0 = v0.magnitude; }
                    // (a joint: the same unit's last move ended in this frame and this one is a queued leg's begin raised from it, walked on,
                    // F3 (Combat.BeginAtJoint). A stop between two separate decisions is a real stop and start, judged by the stop's and the
                    // start's own measures (the arrival profile and the foot slide), not by the joint floor; ruled 2026-12-03)
                    var prev = watch.Moves.LastOrDefault(o => o.Unit == m.Unit && o.Done);
                    if (prev != null && prev.EndFrame == Time.frameCount && walk.Combat.BeginAtJoint) { prev.Joined = true; prev.Next = m; }
                    if (body.GetComponent<UnityEngine.AI.NavMeshAgent>() is { } bag) { m.Radius = bag.radius; m.TurnAccel = bag.acceleration; }
                    m.WalkFloor = JudgeFloor(m.Animator);
                    // (the plan's cost, ruled 2026-12-03: the game's own plan of the route from the chain's start, on the mesh as the walk finds
                    // it, timed with its mesh reads; at a joint, the judge's own turns read on that mesh in this frame, kept for the judging)
                    var joint = prev != null && prev.Next == m;
                    if (joint) { m.Route.AddRange(prev.Route); m.Route.AddRange(m.Corners.Skip(1)); m.RouteV0 = prev.RouteV0; } else { m.Route.AddRange(m.Corners); m.RouteV0 = m.V0; }
                    if (m.Route.Count >= 2)
                    {
                        var reads = 0;
                        var sw = System.Diagnostics.Stopwatch.StartNew();
                        var pl = Arrival.Plan.Of(m.Route, m.RouteV0, Walker.JogSpeed, m.TurnAccel, m.TurnAccel, m.Radius, (a, b) => { reads++; return !UnityEngine.AI.NavMesh.Raycast(a, b, out _, UnityEngine.AI.NavMesh.AllAreas); }, m.WalkFloor);
                        sw.Stop();
                        plans.Add((sw.Elapsed.TotalMilliseconds, reads, pl.Turns.Count, pl.Turns.Count(t => t.Shrunk), pl.Turns.Count(t => t.R <= 0f), pl.Turns.Count(t => t.Hold)));
                    }
                    if (joint && prev.Corners.Count >= 2) { prev.Mesh = new Dictionary<(Vector3, Vector3), bool>(); JointTurns(prev, Walkable(prev.Mesh), out _, out _, out _); }
                    if (m.Route.Count >= 2)
                    {
                        m.BeginMesh = new Dictionary<(Vector3, Vector3), bool>();
                        foreach (var sneak in new[] { false, true })
                            Turns(m.Route, m.RouteV0, sneak ? (float)SecondFace.Core.World.Stealth.SneakSpeed : Walker.JogSpeed, m.TurnAccel, m.Radius, out _, Walkable(m.BeginMesh),
                                sneak ? 0f : m.WalkFloor, sneak ? (float)SecondFace.Core.World.Stealth.SneakSpeed : Walker.JogSpeed);
                    }
                    foreach (var o in watch.Moves) if (o.Unit == m.Unit && o.Done && !o.Cut && Time.time - o.EndTime <= AfterSeconds) o.Cut = true;
                    watch.Moves.Add(m); watch.Now = m;
                }
                void Ended(BattleUnit u, Transform body, Vector3 goal, int move)
                {
                    // (B2, ruled 2026-12-03 19:40Z: the move whose id ended, never the move in hand, which may be another unit's)
                    var mv = watch.Moves.LastOrDefault(o => o.Id == move && o.Unit == u.C.Id && !o.Done);
                    if (mv == null) { watch.Unmatched++; return; }
                    mv.Settle = PlaceholderUnitView.LastSettleAny; mv.EndAt = mv.At.Count; mv.Done = true; mv.EndTime = Time.time; mv.EndFrame = Time.frameCount;
                    if (watch.Now == mv) watch.Now = null;
                }
                g.SetFlag("tribute_fight", true);
                walk.Settle();
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 30f && !walk.Combat.Active) { PartyTests.Quiet(walk); if (!walk.Busy) walk.Combat.Check(true); yield return Wait(0.5f); }
                Assert.That(walk.Combat.Active, Is.True, $"{tag}: the fight began");
                walk.Combat.MoveBegun += Begun; walk.Combat.MoveEnded += Ended; walk.Combat.ShiftTaken += Stepped;
                PlanLines.Clear(); AlongReads.Clear(); AlongFolds = AlongOff = 0; AlongOffMax = 0f; AlongOffAt = ""; PlaceholderUnitView.PlanMade += LineMade;   // (L5, N3)
                var bA1 = walk.Combat.Battle; var unordered0 = walk.Combat.UnorderedRootPlays; var misch0 = walk.Combat.MisChained; var unplayed0 = SecondFace.Game.Fighting.AnimatedUnitView.Unplayed;
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 400f && walk.Combat.Active && lines.Count(l => l.StartsWith("Combat AI:")) < 40)
                {
                    if (walk.Combat.PlayersTurn) yield return walk.Combat.PlayerTurnByAi();
                    yield return null;
                }
                Application.logMessageReceived -= Grab; Application.logMessageReceived -= Faces;
                SecondFace.Game.Fighting.AnimatedUnitView.Turned -= TurnedOn;
                walk.Combat.MoveBegun -= Begun; walk.Combat.MoveEnded -= Ended; walk.Combat.ShiftTaken -= Stepped;
                PlaceholderUnitView.PlanMade -= LineMade;   // (L5)
                stepsOff += walk.Combat.StepStartsOffFacing;
                // (D2, ruled 2026-12-03) every walk of the fixed fights ends on its spot with no warp: the settle's fallback 0 times (its
                // causes logged, "Combat: a walk ended ... off its spot")
                var fallbacks = PlaceholderUnitView.SettleFallbacks - fallbacks0;
                if (fallbacks > 0) bad.Add($"{tag}: {fallbacks} walk(s) ended off their spot, warped there by the settle's fallback (0 expected)");
                // (Q2, ruled 2026-12-03, the single funnel) every whole-body play deferred to a root-applying play's cut, counted at the funnel
                // with its length; one played at the bound fails
                var cutWaits = SecondFace.Game.Fighting.Fighter.Deferrals - cutWaits0;
                var cutBound = SecondFace.Game.Fighting.Fighter.DeferredAtBound - cutBound0;
                Debug.Log($"FightMoveTests Q2: {tag}: {cutWaits} play(s) deferred to an applied play's cut (the longest of the game {SecondFace.Game.Fighting.Fighter.DeferMax * 1000f:0} ms), {cutBound} at the bound; the game's replaced {SecondFace.Game.Fighting.Fighter.DeferReplaced}, dropped {SecondFace.Game.Fighting.Fighter.DeferDropped}");
                if (cutBound > 0) bad.Add($"{tag}: {cutBound} play(s) deferred {SecondFace.Game.Fighting.Fighter.DeferBound:0} s to an applied play's cut (the bound)");
                S1Judge(tag, s1a, S1Counts(), bad);
                // (Q1, ruled 2026-12-03) the planned walks by displacement: the steps the mesh clamped, and frames the body moved between its
                // steps by anything else (0: the agent adds nothing)
                var stepDrifts = PlaceholderUnitView.StepDrifts - stepDrifts0;
                Debug.Log($"FightMoveTests Q1: {tag}: {PlaceholderUnitView.StepFrames - stepFrames0} planned frames by displacement, {PlaceholderUnitView.StepClamps - stepClamps0} clamped by the mesh, {stepDrifts} moved between steps by something else");
                // (B2, ruled 2026-12-03 19:40Z) the ends whose id matched no open move of their unit: 0 expected
                Debug.Log($"FightMoveTests B2: {tag}: {watch.Unmatched} move end(s) matched no open move of their unit by id");
                if (watch.Unmatched > 0) bad.Add($"{tag}: {watch.Unmatched} move end(s) matched no open move of their unit by id (B2)");
                // (A1, ruled 2026-12-03 19:40Z, Q1-Q3 20:45Z) the plays the battle ordered; the ends it snapped (listed: a C4 item for the AI); root
                // plays it did not order (0: each is an error); plays put on their end unplayed (counted; each listed as 'Combat PLAY unplayed')
                var unordered = walk.Combat.UnorderedRootPlays - unordered0; var unplayed = SecondFace.Game.Fighting.AnimatedUnitView.Unplayed - unplayed0;
                Debug.Log($"FightMoveTests A1: {tag}: {bA1?.PlaysOrdered ?? 0} plays ordered, {bA1?.Snaps.Count ?? 0} snapped [{string.Join("; ", (bA1?.Snaps ?? new List<AppliedPlay>()).Select(p => p.ToString()))}], "
                          + $"{unordered} unordered root play(s), {unplayed} put on their end unplayed; ordered ends {walk.Combat.OrderedEnds}, carves moved {walk.Combat.CarvesMoved}, own-hole ends {walk.Combat.OwnHoleEnds} (the game's); "
                          + $"walk field {walk.Combat.WalkTriangles} triangles, {walk.Combat.WalkMs:0.00} ms, {walk.Combat.WalkBytes / 1024.0:0.0} KB by its structure, GC in its frame {walk.Combat.WalkGcFrameBytes / 1024.0:0.0} KB, settle wait {walk.Combat.SettleWaitMs:0.0} ms; "
                          + $"ends off the walkable mesh {walk.Combat.EndsOffWalkable} (own hole {walk.Combat.OwnHoleOffWalkable}), not judged {walk.Combat.EndsUnverified}, on a stale field {walk.Combat.EndsOnStaleField}, "
                          + $"nav rebuilds in fights {walk.Combat.NavRebuildsInFight}; mis-chained {walk.Combat.MisChained - misch0}; most pending {walk.Combat.MostPending}, longest lead {SecondFace.Game.Play.Combat.LeadNow():0.00} s (the game's)");
                if (unordered > 0) bad.Add($"{tag}: {unordered} root-applying play(s) the battle did not order (A1, Q1)");
                if (walk.Combat.MisChained > misch0) bad.Add($"{tag}: {walk.Combat.MisChained - misch0} play(s) not starting on the end of the play pending before them (A1, ruling 1a)");
                logs.Add((tag, lines)); faceLogs.Add((tag, faces));
                // every watched move, judged
                foreach (var m in watch.Moves.Where(m => m.Done && m.At.Count >= 3))
                {
                    seen++;
                    // (the frame it ended in: recorded after the walk's settle, in the watch's LateUpdate of that frame)
                    var end = Mathf.Clamp(m.EndAt, 1, m.At.Count - 1);
                    var stop = m.At[end]; var goal = new Vector3(m.Goal.x, 0f, m.Goal.z);
                    var off = (stop - goal).magnitude;
                    float walked = 0f;
                    for (var i = 1; i <= end; i++)
                    {
                        var st = (m.At[i] - m.At[i - 1]).magnitude; walked += st;
                    }
                    var who = $"{tag} {m.Unit}'s move of {m.Planned:0.00} m";
                    metres += walked;
                    // (a stall, logged (ruled 2026-12-03: the stalls gone): half a second or more under 5 cm/s, from half a second into the move
                    // and more than 10 cm from its goal; counted from 10 cm on from its start, it missed the walk that gave up where it began, u39)
                    var stillFor = 0f; var since = 0f;
                    for (var i = 1; i <= end; i++)
                    {
                        var still = (m.At[i] - m.At[i - 1]).magnitude / Mathf.Max(1e-4f, m.Dt[i]); since += m.Dt[i];
                        if (still < 0.05f && since > 0.5f && (F(m.At[i]) - goal).magnitude > 0.1f) { stillFor += m.Dt[i]; if (stillFor >= 0.5f) { stalls.Add($"{who} at frame {i}"); break; } }
                        else stillFor = 0f;
                    }
                    if (!m.Joined && off > 0.005f)
                    {
                        // (who stood near: another agent's avoidance holding it off its spot)
                        var others = Object.FindObjectsByType<UnityEngine.AI.NavMeshAgent>(FindObjectsSortMode.None).Where(a => a != null && a.transform != m.Body && a.enabled)
                            .Select(a => (a, d: (new Vector3(a.transform.position.x, 0f, a.transform.position.z) - goal).magnitude)).OrderBy(x => x.d).FirstOrDefault();
                        var self = m.Body.GetComponent<UnityEngine.AI.NavMeshAgent>();
                        bad.Add($"{who}: the body stopped {off * 1000f:0.0} mm off the battle's goal" + (others.a != null ? $" (the nearest agent {others.a.name} {others.d:0.00} m from the goal, radius {others.a.radius:0.00}; its own {(self != null ? self.radius.ToString("0.00") : "-")})" : ""));
                    }
                    // the walk keeps to its planned path as F2 holds it: a turn's swing within the body's width (the agent's radius), plus the
                    // float steps at its place; not the path's length (ruled 2026-11-28: F2 was designed on the swing, not on the length)
                    if (m.Corners.Count >= 2)
                    {
                        var rad = m.Radius;
                        var worst = 0f; var worstAt = 0;
                        for (var i = 0; i <= end; i++) { var l = Lateral(m.Corners, m.At[i]); if (l > worst) { worst = l; worstAt = i; } }
                        var lim = rad + 2f * FloatStep(Mathf.Max(Mathf.Abs(m.At[worstAt].x), Mathf.Abs(m.At[worstAt].z)));
                        if (worst > lateralMax) { lateralMax = worst; lateralWho = $"{who} (walked {walked:0.00} m)"; }
                        if (worst > lim) bad.Add($"{who}: {worst * 1000f:0} mm off its planned path at frame {worstAt} (F2 holds a turn within the body's width, {rad * 1000f:0} mm; walked {walked:0.00} m)");
                    }
                    // F3, ruled 2026-11-28: a joint is not a stop. The speed over it stays at or above its floor: the turn's speed by model A
                    // (design (i), ruled 2026-12-03, written here apart: the approach's share 1 - c (1 - cos θ)/2, the approach the pace
                    // the game commands (H1, ruled 2026-12-04), no more than it reaches from its start; within the width, sqrt(a w / (1 - cos θ)); the
                    // corners ahead of one hand within its radius turned with it; over before the next corner), no higher than the walk's own
                    // top, the speed reachable from its start (sqrt(v0² + 2 x 6 m/s² x s)) and the speed the rest of the chain can stop from at
                    // a person's deceleration (sqrt(2 a d)); and the body passes within the width of the goal it walks through. A speed read
                    // from a frame's step is held to its floor within SpeedTol (H1, ruled 2026-12-04: the step's measured scatter over the
                    // frame's time, StepScatter)
                    if (m.Joined)
                    {
                        joints++;
                        var n = m.Next;
                        var width = m.Radius;
                        var inn = F(m.Corners[^1]) - F(m.Corners[m.Corners.Count - 2]);
                        var outn = n.Corners.Count > 1 ? F(n.Corners[1]) - F(n.Corners[0]) : inn;
                        var cosT = inn.sqrMagnitude > 1e-8f && outn.sqrMagnitude > 1e-8f ? Vector3.Dot(inn.normalized, outn.normalized) : 1f;
                        var rest = 0f; for (var c = n; c != null; c = c.Joined ? c.Next : null) rest += c.Planned;
                        var stopFrom = Mathf.Sqrt(2f * Arrival.Deceleration * rest);
                        // (its turns read on the mesh as the walk found it, in the joint's frame; a read not made then is made now, and counted)
                        var jt = JointTurns(m, Walkable(m.Mesh, () => meshLate++), out var top, out var reach, out var held);
                        var vk = jt.Count > 0 && 1f - cosT > 1e-4f ? jt[0].V : float.PositiveInfinity;
                        var floor = Mathf.Min(Mathf.Min(Mathf.Min(vk, top), Mathf.Min(reach, stopFrom)), held);
                        var over = new List<(float V, float Tol)>();
                        for (var i = Mathf.Max(1, end - 1); i <= end; i++) over.Add(((m.At[i] - m.At[i - 1]).magnitude / Mathf.Max(1e-4f, m.Dt[i]), SpeedTol(m.Dt[i])));
                        for (var i = 1; i <= 2 && i < n.At.Count; i++) over.Add(((n.At[i] - n.At[i - 1]).magnitude / Mathf.Max(1e-4f, n.Dt[i]), SpeedTol(n.Dt[i])));
                        var slow = over.OrderBy(o => o.V - o.Tol).First();
                        // (the old judge, reported beside C: its floor took the stop from the joint for every frame read, ruled 2026-12-03 16:45Z)
                        if (slow.V + slow.Tol < floor) { jointsOld++; Debug.Log("FightMoveTests JOINT old: " + ($"{who}: braked at its joint ({slow.V:0.0000} m/s over it, tolerance {slow.Tol:0.0000}, against its floor {floor:0.0000}: F2's corner {vk:0.0000} m/s for {Mathf.Acos(Mathf.Clamp(cosT, -1f, 1f)) * Mathf.Rad2Deg:0}°, top {top:0.0000}, reach {reach:0.0000}, the rest's stop {stopFrom:0.0000}, held to a turn before it {held:0.0000})")); }
                        // (C, ruled 2026-12-03 16:45Z) each frame read against its own floor: min(V, the stop's speed at the distance it had left as its
                        // step began), V the turn's, the walk's top, the reach and the chain's hold; the stop's speed as the game commands it
                        // (Arrival.Top, sqrt(2 a d), from the distance left at the step's start: no frame average, the game uses no Brake)
                        var vC = Mathf.Min(Mathf.Min(vk, top), Mathf.Min(reach, held));
                        var overC = new List<(float V, float Tol, float Floor, float Left, string At)>();
                        // (F2, relaunch 54) each step's left read at its own start (JointLefts): after the joint, the start's place along the next
                        // leg's planned path, not the next leg's first sample taken as the joint
                        foreach (var (jAt, jLeg, jI, jLeft) in JointLefts(m.At, end, goal, rest, n.Corners, n.At))
                        {
                            var jm = jLeg == 0 ? m : n;
                            // (L5, ruled 2026-12-04) the step's progress along the plan's line, never the chord across its arc
                            var jProg = jI < jm.Prog.Count && !float.IsNaN(jm.Prog[jI]) ? jm.Prog[jI] : float.NaN;
                            if (float.IsNaN(jProg)) { progChord++; jProg = (jm.At[jI] - jm.At[jI - 1]).magnitude; } else progLine++;
                            overC.Add((jProg / Mathf.Max(1e-4f, jm.Dt[jI]), SpeedTol(jm.Dt[jI]), Arrival.Top(vC, jLeft, jm.Dt[jI]), jLeft, jAt));
                        }
                        foreach (var o in overC)
                        {
                            var slack = o.V + o.Tol - o.Floor;
                            if (slack < jointCWorst) { jointCWorst = slack; jointCWorstAt = $"{who} {o.At}: {o.V:0.0000} m/s, tolerance {o.Tol:0.0000}, against {o.Floor:0.0000} ({o.Left:0.000} m left)"; }
                        }
                        var badC = overC.Where(o => o.V + o.Tol < o.Floor).ToList();
                        if (badC.Count > 0)
                        {
                            jointsC++;
                            bad.Add($"{who}: braked at its joint under C: " + string.Join("; ", badC.Select(o => $"{o.At} {o.V:0.0000} m/s (tolerance {o.Tol:0.0000}) against its floor {o.Floor:0.0000} = min(V {vC:0.0000}, the stop's speed {o.Left:0.000} m left)")));
                        }
                        var nearGoal = Closest(m.At.Skip(Mathf.Max(0, end - 3)).Take(Mathf.Min(4, end + 1)).Concat(n.At.Skip(1).Take(3)), goal);
                        if (nearGoal > width) bad.Add($"{who}: walked on {nearGoal * 1000f:0} mm from its goal at the joint (more than F2's width, {width * 1000f:0} mm)");
                        continue;
                    }
                    // never past the goal and back: once within half a metre, the distance to it never grows
                    for (var i = 1; i <= end; i++)
                    {
                        float a = (m.At[i - 1] - goal).magnitude, b = (m.At[i] - goal).magnitude;
                        if (a < 0.5f && b > a + 0.002f) { bad.Add($"{who}: past its goal and back ({a * 1000f:0} -> {b * 1000f:0} mm at frame {i})"); break; }
                    }
                    // braking: over the last half metre no frame's step past the stop's own profile at that point (the game's, Arrival: the
                    // least of the speed reachable from the start at the agent's acceleration, sqrt(2 x 6 m/s² x s), and the speed it can
                    // still stop from on the spot, sqrt(2 a d) with a = Arrival.Deceleration; not a margin) times the frame's time, plus the
                    // step's measured scatter against the speed commanded for it (StepScatter, as SpeedTol for the joint judge: the same
                    // measurement chain, the step read flat against the commanded speed times the frame's time, measured in T55 over the
                    // whole chain, so it holds the agent's own error and the float steps already; H1; O1, ruled 2026-12-04); for every move,
                    // a short one peaking inside its last half metre too
                    // (the frame it ended in is the settle's, judged on its own below). The last half metre and d are the distance left
                    // as the game reads it (Left: along the planned path on the ground, ruled 2026-11-28)
                    var last = Enumerable.Range(1, end - 1).Where(i => Left(m, m.At[i]) < 0.5f).ToList();
                    var gone = 0f;
                    for (var i = 1; i <= end; i++)
                    {
                        var st = (m.At[i] - m.At[i - 1]).magnitude; gone += st;
                        if (Left(m, m.At[i]) >= 0.5f || i >= end) continue;
                        var prof = Mathf.Min(Mathf.Sqrt(m.V0 * m.V0 + 2f * Walker.Acceleration * gone), Mathf.Sqrt(2f * Arrival.Deceleration * Left(m, m.At[i - 1])));
                        var allow = prof * m.Dt[i] + StepScatter;
                        if (st > allow) { bad.Add($"{who}: a step of {st * 1000f:0.0} mm in its last half metre, past the stop's profile there ({prof:0.00} m/s x {m.Dt[i] * 1000f:0} ms = {allow * 1000f:0.0} mm; {(st - allow) * 1e6f:0} thousandths of a mm over, at frame {i} of {end}, {Left(m, m.At[i]) * 1000f:0} mm left, {Mathf.Max(Mathf.Abs(m.At[i].x), Mathf.Abs(m.At[i].z)):0.0} m from Unity's origin, where a place is known to {FloatStep(Mathf.Max(Mathf.Abs(m.At[i].x), Mathf.Abs(m.At[i].z))) * 1e6f:0.00} thousandths of a mm)"); break; }
                    }
                    // a rise only after the move's speed peak (ruled 2026-11-28): there it is the defect this was written for, speeding up
                    // again while it should brake. Before the peak a move is still getting up to speed, at the agent's acceleration, which the
                    // profile's own from-the-start term bounds step by step above (sqrt(v0² + 2 x 6 m/s² x s)). From rest the peak is where
                    // sqrt(2 x 6 x s) meets the stop's sqrt(2 a d), at s / (s + d) = a / (a + 6) = 0.38 of the move, so a move shorter than
                    // 0.5 / 0.62 = 0.81 m peaks inside its last half metre (0.7 m peaks 0.43 m from its spot; the pc's 0.61 m moves in u22a,
                    // +0.25-0.31 m/s a frame at 40-50 ms, the agent's 6 m/s², were flagged here before)
                    // After a turn (ruled 2026-12-03), the peak is the one after the last turn's end (the judge's own turns: arcs, and turns in
                    // place, below the floor of the gait played or the mesh's): a stretch walked from a slow turn is a new acceleration
                    // (bell-shaped profile, like any short walk from rest); the rise check catches re-acceleration INTO a stop the body was already
                    // slowing for, not a new start after a turn. A turn held to ((b)) has a check of its own: no rise past it at all, to the end or
                    // to a turn in place after it (a stop on its corner and a start from rest)
                    var fromLast = float.PositiveInfinity; var heldPast = new List<(float From, float To)>();
                    if (m.Route.Count >= 2)
                    {
                        var lands = new List<float>();
                        var tr = Turns(m.Route, m.RouteV0, PaceOf(m), m.TurnAccel, m.Radius, out _, Walkable(m.BeginMesh, () => meshLate++), FloorOf(m), PaceOf(m), lands);
                        var routeLen = 0f; for (var i = 1; i < m.Route.Count; i++) routeLen += (F(m.Route[i]) - F(m.Route[i - 1])).magnitude;
                        for (var i = 0; i < tr.Count; i++) fromLast = Mathf.Min(fromLast, routeLen - lands[i] + 1e-3f);
                        for (var i = 0; i < tr.Count; i++)
                        {
                            if (!tr[i].Hold) continue;
                            var to = float.NegativeInfinity; for (var q = i + 1; q < tr.Count; q++) if (tr[q].R <= 0f) { to = routeLen - lands[q] + 2e-3f; break; }
                            heldPast.Add((routeLen - lands[i] + 1e-3f, to));
                        }
                    }
                    var peakAt = float.IsPositiveInfinity(fromLast) ? 1 : end; var peakV = 0f;
                    for (var i = 1; i <= end; i++) { if (Left(m, m.At[i]) > fromLast) continue; var v = (m.At[i] - m.At[i - 1]).magnitude / Mathf.Max(1e-4f, m.Dt[i]); if (v > peakV) { peakV = v; peakAt = i; } }
                    var speeds = last.Where(i => i >= peakAt).Select(i => (m.At[i] - m.At[i - 1]).magnitude / Mathf.Max(1e-4f, m.Dt[i])).ToList();
                    for (var i = 2; i < speeds.Count; i++)
                        if (speeds[i] > speeds[i - 1] * 1.15f + 0.05f) { bad.Add($"{who}: its speed rises in its last half metre ({speeds[i - 1]:0.00} -> {speeds[i]:0.00} m/s)"); break; }
                    foreach (var h in heldPast)
                    {
                        var hs = Enumerable.Range(1, Mathf.Max(0, end - 1)).Where(i => { var l = Left(m, m.At[i]); return l <= h.From && l > h.To; })
                            .Select(i => (m.At[i] - m.At[i - 1]).magnitude / Mathf.Max(1e-4f, m.Dt[i])).ToList();
                        for (var i = 1; i < hs.Count; i++)
                            if (hs[i] > hs[i - 1] * 1.15f + 0.05f) { bad.Add($"{who}: its speed rises past a turn it holds to ({hs[i - 1]:0.00} -> {hs[i]:0.00} m/s)"); break; }
                    }
                    // (K2, ruled 2026-12-04) the legs cover the ground the body covers: in every frame of the move outside the locomotion's own
                    // entry and exit and with the full layer at weight 0 (Played: NaN there; O2), the speed the Animator plays against the body's own step; a difference is a planted
                    // foot sliding at that speed, judged against the gate's own per-frame limit for a walking foot's slide (W1)
                    var k2Bound = WalkSlideOver(); var k2Over = 0; var k2Max = 0f; var k2At = -1;
                    for (var i = 1; i < Mathf.Min(m.Played.Count, m.At.Count); i++)
                    {
                        if (float.IsNaN(m.Played[i]) || m.Dt[i] <= 0f) continue;
                        var dv = Mathf.Abs(m.Played[i] - (m.At[i] - m.At[i - 1]).magnitude / m.Dt[i]);
                        k2.Add(dv); if (dv > k2Bound) k2Over++;
                        if (dv > k2Max) { k2Max = dv; k2At = i; }
                    }
                    if (k2Max > k2Worst) { k2Worst = k2Max; k2WorstAt = $"{who} frame {k2At} of {m.At.Count} (end {end}): played {m.Played[k2At]:0.000}, Speed {m.Speed[k2At]:0.000}"; }
                    if (k2Over > 0) bad.Add($"{who}: the legs play a speed off the body's by more than a walking foot's slide ({k2Bound:0.00} m/s, the gate's W1) in {k2Over} frames, at most {k2Max:0.000} m/s (frame {k2At}, the move's end {end}; frame: body, legs, Speed: "
                        + string.Join("; ", Enumerable.Range(Mathf.Max(1, k2At - 4), 9).Where(i => i < Mathf.Min(m.Played.Count, m.At.Count) && i < m.Speed.Count).Select(i => $"{i}: {(m.At[i] - m.At[i - 1]).magnitude / Mathf.Max(1e-4f, m.Dt[i]):0.00}, {m.Played[i]:0.00}, {m.Speed[i]:0.00}")) + ")");
                    // the stop: the locomotion's Speed at a stand half a second after it
                    var spFrom = last.Count > 0 ? last[0] : end;
                    var spAt = Enumerable.Range(spFrom, Mathf.Max(0, m.Speed.Count - spFrom)).Where(i => !float.IsNaN(m.Speed[i])).ToList();
                    if (spAt.Count > 2)
                    {
                        if (!m.Cut && m.Speed[spAt[^1]] > 0.15f) bad.Add($"{who}: the locomotion's Speed still {m.Speed[spAt[^1]]:0.00} half a second after the stop");
                        if (m.Cut) cut++;
                    }
                    var frameStep = Walker.WalkSpeed / 60f;
                    if (m.Settle > frameStep) bad.Add($"{who}: settled {m.Settle * 1000f:0.0} mm onto its spot, more than a walking frame's step ({frameStep * 1000f:0.0} mm)");
                }
                bad.AddRange(watch.Bad.Distinct().Select(b => $"{tag} {b}"));
                markFrames += watch.MarkFrames; goalDiffers += watch.GoalDiffers; yFrames += watch.YFrames; yOff += watch.YOff;
                standFrames += watch.StandFrames; pushed += watch.Pushed; if (watch.StandMax > standMax) { standMax = watch.StandMax; standWho = $"{tag} {watch.StandWho}"; }
                Object.Destroy(watch.gameObject);
                if (walk.Combat.Active && walk.Combat.Battle != null) walk.Combat.Battle.Standoff();
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 120f && walk.Combat.Active) { if (walk.Combat.PlayersTurn) yield return walk.Combat.PlayerTurnByAi(); yield return null; }
                Assert.That(walk.Combat.Active, Is.False, $"{tag}: the fight ended before the next load");
            }
            Combat.Recentres = true;
            Debug.Log($"FightMoveTests: the largest offset from a planned path {lateralMax * 1000f:0} mm, {lateralWho}");
            Debug.Log($"FightMoveTests: {logs.Count} fights ({string.Join(", ", logs.Select(l => $"{l.Tag} {l.Lines.Count} lines"))}), {seen} watched moves judged, {metres:0.0} m walked ({cut} with the unit's next move within half a second of the stop); {bad.Count} findings: {(float)bad.Count / System.Math.Max(1, seen):0.000} a move, {bad.Count * 100f / System.Math.Max(1f, metres):0.00} per 100 m");
            var cv = walk.Combat;
            Debug.Log($"FightMoveTests: the standing bodies read in {standFrames} frames, {pushed} frames with one more than 1 cm off its place (at most {standMax * 1000f:0.0} mm, {standWho}); carve changes {cv.CarveChanges - carve0.Changes} verified, frames {string.Join(",", cv.CarveFrames.GroupBy(x => x).OrderBy(x => x.Key).Select(x => $"{x.Key}:{x.Count()}"))}, errors {cv.CarveErrors - carve0.Errors}");
            // (each seed's two fights alike, re-centred and not; the seeds' fights differ as they will)
            for (var i = 0; i + 1 < logs.Count; i += 2)
            {
                var a0 = logs[i].Lines; var (t, l) = logs[i + 1];
                var k = 0; while (k < a0.Count && k < l.Count && a0[k] == l[k]) k++;
                Assert.That(k == a0.Count && k == l.Count, Is.True, $"{t} against {logs[i].Tag}: alike for {k} lines (of {l.Count} and {a0.Count}){(k < a0.Count && k < l.Count ? $": {l[k]} against {a0[k]}" : "")}");
            }
            Debug.Log($"FightMoveTests STEP: {stepsData} steps from the clip's data ({stepsCut} cut short), {stepsPhysics} from a body on the ground (physics), {stepsBody} from the body otherwise; "
                      + $"the body at most {stepGapMax * 1000f:0.0} mm from the data's place ({stepGapWho}); {stepsOff} starts off their facing; {turns} turns onto a facing, the worst {turnWorst:0.0000} deg off ({turnWho}); "
                      + $"{SecondFace.Game.Fighting.AnimatedUnitView.LooseTurns} turns with no facing (from the body's place)");
            for (var i = 0; i + 1 < faceLogs.Count; i += 2)
            {
                var a0 = faceLogs[i].Lines; var (t, l) = faceLogs[i + 1];
                var k = 0; while (k < a0.Count && k < l.Count && a0[k] == l[k]) k++;
                Assert.That(k == a0.Count && k == l.Count, Is.True, $"{t} against {faceLogs[i].Tag}: facings alike for {k} decisions (of {l.Count} and {a0.Count}){(k < a0.Count && k < l.Count ? $": {l[k]} against {a0[k]}" : "")}");
            }
            Assert.That(cv.CarveChanges - carve0.Changes, Is.GreaterThan(0), "carves made and cleared (else the carving checks prove nothing)");
            Assert.That(cv.CarveErrors - carve0.Errors, Is.EqualTo(0), "no carve change unverified within its turn's presentation");
            Assert.That(cv.CarveFrames.DefaultIfEmpty(0).Max(), Is.LessThanOrEqualTo(1), "every carve made or cleared within a frame");
            { var k2s = k2.OrderBy(x => x).ToList();
              Debug.Log($"FightMoveTests K2: the legs' played speed against the body's over {k2s.Count} frames: p98 {(k2s.Count > 0 ? k2s[Mathf.Min(k2s.Count - 1, (int)(0.98f * k2s.Count))] : 0f):0.0000} "
                  + $"max {(k2s.Count > 0 ? k2s[^1] : 0f):0.0000} m/s (at {k2WorstAt}), over the bound {WalkSlideOver():0.00} m/s in {k2s.Count(x => x > WalkSlideOver())}"); }
            Debug.Log($"FightMoveTests C: {joints} joints: {jointsOld} braked under the old judge, {jointsC} under C; C's least slack {jointCWorst:0.0000} m/s at {jointCWorstAt}; C's steps read along the line {progLine}, by the chord (no line) {progChord}; the line's reads with a fold's two stretches {AlongFolds}, more than 2 cm off the line {AlongOff} (most {AlongOffMax:0.000} m at {AlongOffAt})");
            Debug.Log($"FightMoveTests: {joints} joints; the mover's marks read in {markFrames} frames ({goalDiffers} foes' marks the goal's would have got wrong); the rules' height in {yFrames} frames ({yOff} with the body more than 2 cm off its place's height); {bad.Count} findings");
            string Spread(IEnumerable<double> xs) { var l = xs.OrderBy(x => x).ToList(); return l.Count == 0 ? "none" : $"median {l[l.Count / 2]:0.000}, p99 {l[Mathf.Min(l.Count - 1, (int)(0.99 * l.Count))]:0.000}, max {l[^1]:0.000}"; }
            Debug.Log($"FightMoveTests: the plans on the mesh (each move's route from its chain's start, the game's own plan, timed): {plans.Count} plans; ms {Spread(plans.Select(x => x.Ms))}; mesh reads {Spread(plans.Select(x => (double)x.Reads))}; turns {plans.Sum(x => x.Turns)}, shrunk onto the mesh {plans.Sum(x => x.Shrunk)}, in place {plans.Sum(x => x.InPlace)}, held to the stop {plans.Sum(x => x.Held)}; the joints' mesh reads made after their frame {meshLate}");
            Debug.Log($"FightMoveTests: stalls (half a second or more under 5 cm/s mid-move): {stalls.Count}{(stalls.Count > 0 ? ": " + string.Join("; ", stalls) : "")}");
            Assert.That(seen, Is.GreaterThan(0), "some moves were watched");
            Assert.That(bad, Is.Empty, string.Join("\n", bad));
            Assert.That(joints, Is.GreaterThan(0), "some moves walked on through a joint (else the joint checks prove nothing)");
            // (how many marks the goal's place would have got wrong is only logged: it rests on who happens to walk past cover, 1,302, 58 and 0 of them
            // in three runs of 2026-12-22 and 23; AMoversMarksAreReadFromItsBodyAsItPassesCover arranges such a walk and asks for one)
            Assert.That(yOff, Is.GreaterThan(0), "some walking frame with the body's height more than 2 cm off its place's, a slope or a step (else the height check proves nothing)");
        }


        /// <summary>A hypothetical evaluation leaves the fight's shared state as it was (ruled 2026-12-02): an intent's trial moves and a
        /// threat's trial stand (Core PredictIntent, ThreatsAt) put a unit where it is not, and the heights the rules read (Combat's cache of
        /// the units' places) are byte-identical before and after, the trials' own heights asked and not kept.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator AnIntentsTrialMovesLeaveTheHeightsCacheAsItWas()
        {
            LogAssert.ignoreFailingMessages = true;
            Walkabout walk = null;
            yield return TributeFight(w => walk = w);
            var c = walk.Combat;
            var t0 = Time.realtimeSinceStartup;
            while (c.Active && !c.PlayersTurn && Time.realtimeSinceStartup - t0 < 300f) yield return null;
            Assert.That(c.PlayersTurn, Is.True, "the player's turn");
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 15f && !c.ReachReady) yield return null;
            var b = c.Battle; var me = b.Current;
            var placeY = typeof(Combat).GetMethod("PlaceY", Np, null, new[] { typeof(BattleUnit) }, null);
            foreach (var u in b.Units) placeY.Invoke(c, new object[] { u });   // (every unit's real place in the cache first, as the fight reads them)
            var ysF = typeof(Combat).GetField("_ys", Np);
            string Bytes()
            {
                var d = (System.Collections.IDictionary)ysF.GetValue(c);
                var l = new List<string>();
                foreach (System.Collections.DictionaryEntry e in d)
                {
                    var (x, z, y) = ((double X, double Z, float Y))e.Value;
                    l.Add($"{((BattleUnit)e.Key).C.Id}:{System.BitConverter.DoubleToInt64Bits(x):X16}:{System.BitConverter.DoubleToInt64Bits(z):X16}:{System.BitConverter.SingleToInt32Bits(y):X8}");
                }
                l.Sort(System.StringComparer.Ordinal);
                return string.Join("\n", l);
            }
            var before = Bytes(); var trials0 = c.TrialHeights;
            var intents = 0;
            foreach (var foe in b.EnemiesOf(me).Where(f => f.InFight && !f.Surrendered).ToList()) { b.PredictIntent(foe); intents++; }
            var stands = 0;
            if (c.ReachMap != null)
                foreach (var p in c.ReachMap.Points.Where(p => p.Metres >= 2.0).Take(12)) { b.ThreatsAt(me, p.X, p.Z); stands++; }
            var after = Bytes();
            Debug.Log($"FightMoveTests: trials: {intents} intents, {stands} threat stands, {c.TrialHeights - trials0} heights asked at trial places; the cache {before.Split('\n').Length} entries, {(before == after ? "byte-identical" : "CHANGED")}");
            Assert.That(intents, Is.GreaterThan(0), "intents worked out");
            Assert.That(c.TrialHeights - trials0, Is.GreaterThan(0), "heights asked at trial places (else this proves nothing)");
            Assert.That(after, Is.EqualTo(before), "the heights' cache byte-identical after the trials");
        }

        /// <summary>The same fight's fixed seeds (the battle's RNG; ruled 2026-12-02: several, each fight comparable run to run).</summary>
        private static readonly uint[] Seeds = { 7u, 20261202u, 4242u };
        /// <summary>The town's fixed seed (the patrols' turns as everyone is put where the hour has them).</summary>
        private const int TownSeed = 1202;

        /// <summary>Everyone put where the hour has them at once (as a clock jump does), the patrols' turns from a fixed seed.</summary>
        private static void Snap(Bootstrap boot)
        {
            var hour = boot.Stage.Clock != null ? boot.Stage.Clock.Hour : 10.0;
            Random.InitState(TownSeed);
            foreach (var f in Object.FindObjectsByType<Townsfolk>(FindObjectsSortMode.None).OrderBy(f => f.name)) f.Step(hour, true);
        }

        /// <summary>Runs a callback in every frame's LateUpdate, after the fight's own (the test's eyes between its yields).</summary>
        [DefaultExecutionOrder(10000)]
        private sealed class EachFrame : MonoBehaviour
        {
            public System.Action Tick;
            private void LateUpdate() => Tick?.Invoke();
        }

        /// <summary>An unseen walk reads its own path (ruled 2026-11-28). A walk out of the player's sight is not waited for: its body walks
        /// on, its stop's profile reading the move's planned corners every frame (the distance left, the corners ahead), while the next
        /// unit's move and the player's path preview run. Those corners were the turn's one shared buffer, which both refill, so such a walk
        /// could read another move's path. Here the player's side is blinded (the game's own status: none of them sees past 2 m, so the
        /// others' walks go unseen), and in every frame an unseen walk's body still walks the shared buffer is refilled, as the preview
        /// fills it: the corners each unseen walk reads are not that buffer, and stay those it began with until its body stops. The unseen
        /// walk is the test's own: a hostile unseen by the blinded side moved by the fight's own move to a place they do not see either.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator AnUnseenWalkReadsItsOwnPath()
        {
            LogAssert.ignoreFailingMessages = true;
            Bootstrap boot = null;
            yield return BootTests.Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            var g = walk.Game;
            foreach (var id in new[] { "npc_rd_t1", "npc_rd_t2", "npc_rd_t3", "npc_rd_t4" }) g.Npcs[id] = new SecondFace.Core.State.NpcSave { Hp = 1 };
            g.SetFlag("tribute_day", true);
            walk.Settle();
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 60f && !walk.People.StandingPeople.Any(p => p != null && p.Def != null && p.Def.Id == "npc_rd_t1")) { PartyTests.Quiet(walk); yield return null; }
            Assert.That(walk.People.StandingPeople.Any(p => p != null && p.Def != null && p.Def.Id == "npc_rd_t1"), Is.True, "the raiders came");
            yield return Wait(3f);
            PartyTests.Quiet(walk);
            g.SetFlag("tribute_fight", true);
            walk.Settle();
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 30f && !walk.Combat.Active) { PartyTests.Quiet(walk); if (!walk.Busy) walk.Combat.Check(true); yield return Wait(0.5f); }
            Assert.That(walk.Combat.Active, Is.True, "the fight began");
            var shared = typeof(Combat).GetField("_corners", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(walk.Combat) as List<Vector3>;
            Assert.That(shared, Is.Not.Null, "the turn's shared path buffer, the preview's (a private field, read by reflection)");
            foreach (var o in walk.Combat.Battle.Units.Where(o => !o.Hostile && o.InFight)) Status.Add(o.C, Status.Blinded, 99);
            // (its own precondition, ruled 2026-12-02 after u29: blinded, at least one hostile's place unseen by the whole of the player's side,
            // and a walk this test watches is such a hostile's; one within the blinded's 2 m is still seen)
            var seers = walk.Combat.Battle.Units.Where(o => !o.Hostile && o.InFight).ToList();
            var unseenFoes = walk.Combat.Battle.Units.Where(h => h.Hostile && h.InFight && !seers.Any(o => walk.Combat.Battle.SeesPoint(o, h.PX, h.PZ))).Select(h => h.C.Id).ToList();
            Debug.Log($"FightMoveTests: blinded, the hostiles unseen: {string.Join(", ", unseenFoes)}");
            Assert.That(unseenFoes, Is.Not.Empty, "blinded, at least one hostile's place unseen by the player's side (the precondition)");
            var walks = new List<(string Unit, IReadOnlyList<Vector3> Corners, Vector3[] Start, Transform Body, float T0)>();
            var done = new HashSet<int>(); var frames = new Dictionary<int, int>(); var bad = new List<string>(); var overlaps = 0;
            bool Walking(int i) => !done.Contains(i);
            void Unseen(BattleUnit u, Transform body, IReadOnlyList<Vector3> corners)
            {
                if (Enumerable.Range(0, walks.Count).Any(Walking)) overlaps++;
                walks.Add((u.C.Id, corners, corners?.ToArray() ?? new Vector3[0], body, Time.time));
            }
            void Begun(BattleUnit u, Transform body, Vector3 from, Vector3 goal, float planned, IReadOnlyList<Vector3> corners, int move)
            {
                if (Enumerable.Range(0, walks.Count).Any(Walking)) overlaps++;
            }
            var eye = new GameObject("unseen walks' watch").AddComponent<EachFrame>();
            eye.Tick = () =>
            {
                for (var i = 0; i < walks.Count; i++)
                {
                    if (!Walking(i)) continue;
                    var w = walks[i];
                    var ag = w.Body != null ? w.Body.GetComponent<UnityEngine.AI.NavMeshAgent>() : null;
                    var age = Time.time - w.T0;
                    var still = ag == null || !ag.enabled || ag.velocity.magnitude < 0.05f;
                    if (w.Body == null || age > 6.5f || (age > 0.5f && still)) { done.Add(i); continue; }
                    var who = $"{w.Unit}'s unseen walk ({w.Start.Length} corners) at {age:0.00} s";
                    if (ReferenceEquals(w.Corners, shared)) { bad.Add($"{who}: reads the turn's shared buffer"); done.Add(i); continue; }
                    var same = w.Corners != null && w.Corners.Count == w.Start.Length && Enumerable.Range(0, w.Start.Length).All(k => (w.Corners[k] - w.Start[k]).sqrMagnitude < 1e-12f);
                    if (!same) { bad.Add($"{who}: its corners changed while it walked"); done.Add(i); continue; }
                    // the preview's refill, as PreviewWalk makes it (another path's corners)
                    var p = w.Body.position;
                    shared.Clear(); shared.Add(p + new Vector3(3f, 0f, 0f)); shared.Add(p + new Vector3(3f, 0f, 4f)); shared.Add(p + new Vector3(-2f, 0f, 6f));
                    frames[i] = frames.TryGetValue(i, out var n) ? n + 1 : 1;
                }
            };
            walk.Combat.WalkUnseen += Unseen; walk.Combat.MoveBegun += Begun;
            // the walk watched is the test's own (ruled 2026-12-02 after u33a: u33a's AI attacked instead of walking, and no unseen walk
            // came): in the player's turn, a hostile the precondition found unseen is moved by the fight's own move (Combat.MoveUnit, by
            // reflection, as test 1) to a place on the mesh 2.5-4 m off that none of the blinded side sees either, clear of everyone by
            // 1.2 m and within its most AP's reach; its walk asserted unseen (the fight's WalkUnseen named it)
            var c = walk.Combat; var b = c.Battle;
            t0 = Time.realtimeSinceStartup;
            while (c.Active && !c.PlayersTurn && Time.realtimeSinceStartup - t0 < 300f) yield return null;
            Assert.That(c.PlayersTurn, Is.True, "the player's turn");
            BattleUnit foe = null; var to = Vector3.zero;
            foreach (var h in b.Units.Where(h => h.Hostile && h.InFight && h.Alive && unseenFoes.Contains(h.C.Id)))
            {
                var at = WorldOrigin.ToUnity(h.PX, c.BodyOf(h).position.y, h.PZ);
                var reachMax = CombatRules.MaxAp(h.C) * Battle.MetresPerAp / Stances.MoveMul(h.C.Stance);
                foreach (var r in new[] { 3f, 2.5f, 4f })
                    for (var k = 0; k < 8 && foe == null; k++)
                    {
                        var dir = Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward;
                        if (!UnityEngine.AI.NavMesh.SamplePosition(at + dir * r, out var hit, 0.5f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                        double gx = WorldOrigin.WorldX(hit.position.x), gz = WorldOrigin.WorldZ(hit.position.z);
                        if (seers.Any(o => b.SeesPoint(o, gx, gz))) continue;
                        if (b.Units.Any(o => o != h && o.Alive && Tactics.Dist(o.PX, o.PZ, gx, gz) < 1.2)) continue;
                        var pathTo = b.Field.PathLength(h, gx, gz);
                        if (double.IsNaN(pathTo) || pathTo > reachMax) continue;
                        foe = h; to = hit.position;
                    }
                if (foe != null) break;
            }
            Assert.That(foe, Is.Not.Null, "an unseen hostile with a place 2.5-4 m off on the mesh that the blinded side does not see, clear of everyone, within its reach (the precondition)");
            yield return Free(c, foe);
            foe.C.Ap = CombatRules.MaxAp(foe.C);
            Debug.Log($"FightMoveTests: the unseen walk made: {foe.C.Id} to {FlatTo(to, c.BodyOf(foe).position):0.00} m off");
            c.StartCoroutine((IEnumerator)typeof(Combat).GetMethod("MoveUnit", Np).Invoke(c, new object[] { foe, to }));
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 5f && !walks.Any(w => w.Unit == foe.C.Id)) yield return null;
            Assert.That(walks.Any(w => w.Unit == foe.C.Id), Is.True, $"{foe.C.Id}'s move went unseen (the precondition: the fight's WalkUnseen named it)");
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 15f && done.Count < walks.Count) yield return null;
            walk.Combat.WalkUnseen -= Unseen; walk.Combat.MoveBegun -= Begun;
            Object.Destroy(eye.gameObject);
            Stand(c, foe);
            Debug.Log($"FightMoveTests: {walks.Count} unseen walks, {done.Count} watched to their stop, {frames.Values.Sum()} frames with the shared buffer refilled, {overlaps} begun while another walked");
            if (walk.Combat.Active && walk.Combat.Battle != null) walk.Combat.Battle.Standoff();
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 60f && walk.Combat.Active) yield return null;
            Assert.That(walks.Count, Is.GreaterThan(0), "some of the others' walks went unseen (the player's side blinded; else this proves nothing)");
            Assert.That(walks.Any(w => unseenFoes.Contains(w.Unit)), Is.True, $"a watched unseen walk is a hostile's the precondition found unseen ({string.Join(", ", unseenFoes)}; walked: {string.Join(", ", walks.Select(w => w.Unit).Distinct())})");
            Assert.That(Enumerable.Range(0, walks.Count).Where(i => done.Contains(i) && !frames.ContainsKey(i) && !bad.Any(b => b.StartsWith(walks[i].Unit))).Select(i => $"{walks[i].Unit}'s walk at {walks[i].T0:0.0} s"), Is.Empty,
                "the shared buffer refilled while each unseen walk's body walked (else it proves nothing)");
            Assert.That(bad, Is.Empty, "an unseen walk reads its own path: " + string.Join("\n", bad));
        }

        /// <summary>A fight that did not end in a win holds no truce over a load (found 2026-11-28: FightMoveTests' second fight never began,
        /// the first having ended "fled"). Shale's raiders' fight from a save ends at once in a truce; in that game its quiet window holds
        /// the hostiles off (the precondition: else this proves nothing); the save from before the fight is loaded and the same fight begins
        /// again as soon as its people stand.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator AFightNotWonHoldsNoTruceOverALoad()
        {
            Bootstrap boot = null;
            yield return BootTests.Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            var g = walk.Game;
            foreach (var id in new[] { "npc_rd_t1", "npc_rd_t2", "npc_rd_t3", "npc_rd_t4" }) g.Npcs[id] = new SecondFace.Core.State.NpcSave { Hp = 1 };
            g.SetFlag("tribute_day", true);
            walk.Settle();
            var t0 = Time.realtimeSinceStartup;
            Townsperson raider = null;
            while (Time.realtimeSinceStartup - t0 < 60f && (raider = walk.People.StandingPeople.FirstOrDefault(p => p != null && p.Def != null && p.Def.Id == "npc_rd_t1")) == null) { PartyTests.Quiet(walk); yield return null; }
            Assert.That(raider, Is.Not.Null, "the raiders came");
            var near = raider.transform.position + (walk.Walker.transform.position - raider.transform.position).normalized * 9f;
            if (UnityEngine.AI.NavMesh.SamplePosition(near, out var nh, 4f, UnityEngine.AI.NavMesh.AllAreas) && walk.Walker.GoTo(nh.position))
            {
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 60f && walk.Walker.Goal != null) { PartyTests.Quiet(walk); yield return null; }
            }
            yield return Wait(3f);
            PartyTests.Quiet(walk);
            Assert.That(boot.Save("fight_truce"), Is.Not.Null, "saved before the fight");
            // the fight, ended at once in a truce
            g.SetFlag("tribute_fight", true);
            walk.Settle();
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 30f && !walk.Combat.Active) { PartyTests.Quiet(walk); if (!walk.Busy) walk.Combat.Check(true); yield return Wait(0.5f); }
            Assert.That(walk.Combat.Active, Is.True, "the fight began");
            walk.Combat.Battle.Standoff();
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 60f && walk.Combat.Active) yield return null;
            Assert.That(walk.Combat.Active, Is.False, "the fight ended");
            Assert.That(walk.Combat.LastSummary?.Outcome, Is.EqualTo("truce"), "in a truce");
            Assert.That(walk.Combat.TruceSecondsLeft(), Is.GreaterThan(60.0), "in that game the truce holds the hostiles off for over a minute of play (else this proves nothing)");
            // the save from before it: the truce was the last timeline's
            Assert.That(boot.Load("fight_truce"), Is.True, "loaded");
            yield return null;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 300f && (boot.Walkabout == null || !boot.Walkabout.Ready || !boot.Walkabout.Placed)) yield return null;
            walk = boot.Walkabout; g = walk.Game;
            Assert.That(walk.Combat.TruceSecondsLeft(), Is.EqualTo(0.0), "no truce after the load: the save is from before the fight");
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 60f && !walk.People.StandingPeople.Any(p => p != null && p.Def != null && p.Def.Id == "npc_rd_t1")) { PartyTests.Quiet(walk); yield return null; }
            PartyTests.Quiet(walk);
            g.SetFlag("tribute_fight", true);
            walk.Settle();
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 10f && !walk.Combat.Active) { PartyTests.Quiet(walk); if (!walk.Busy) walk.Combat.Check(true); yield return Wait(0.5f); }
            Assert.That(walk.Combat.Active, Is.True, $"the same fight began again after the load (within {Time.realtimeSinceStartup - t0:0.0} s; the truce held 120 s)");
            walk.Combat.Battle.Standoff();
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 60f && walk.Combat.Active) yield return null;
        }
        /// <summary>Who surrendered in a fight that was won has yielded (ruled 2026-12-02 after u31, where the raiders' content still had
        /// them hostile after the victory and the fight began again at once): Shale's raiders' fight, every raider surrendering in the
        /// player's turn, ends in a victory, and each one's save says yielded; ten seconds near them, the fight looked for every half second,
        /// none begins (the precondition: one of them stands within the fight's reach and their content still has them hostile); then the
        /// story's fight with one of them (Combat.Begin with them, as the content's fight event asks) begins with them in it, their yield
        /// over. (The player attacking one who yielded outside a fight ends it too, once the game has such an attack: not yet.)</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator WhoSurrenderedInAFightWonIsNotFoughtAgainUntilTheStoryTurnsThem()
        {
            Walkabout walk = null;
            yield return TributeFight(w => walk = w);
            var c = walk.Combat; var g = walk.Game;
            var t0 = Time.realtimeSinceStartup;
            while (c.Active && !c.PlayersTurn && Time.realtimeSinceStartup - t0 < 300f) yield return null;
            Assert.That(c.PlayersTurn, Is.True, "the player's turn");
            var b = c.Battle;
            var yielding = b.Units.Where(u => u.Hostile && u.InFight && u.Alive).ToList();
            Assert.That(yielding, Is.Not.Empty, "hostiles in the fight");
            foreach (var u in yielding) b.Surrender(u);
            b.CheckEnd();
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 60f && c.Active) yield return null;
            Assert.That(c.Active, Is.False, "the fight ended");
            Assert.That(c.LastSummary?.Outcome, Is.EqualTo("victory"), "in a victory");
            var ids = yielding.Select(u => u.C.Id).ToList();
            foreach (var id in ids) Assert.That(g.Npcs.TryGetValue(id, out var ns) && ns.Yielded == true, Is.True, $"{id}'s save: yielded");
            yield return null;
            var near = walk.People.StandingPeople.Where(p => p != null && p.Def != null && ids.Contains(p.Def.Id) && Combat.Hostile(g, p)
                && (walk.Walker.transform.position - p.transform.position).sqrMagnitude < c.Reach * c.Reach).ToList();
            Debug.Log($"FightMoveTests: yielded {string.Join(", ", ids)}; standing within the fight's reach and hostile by their content: {string.Join(", ", near.Select(p => p.Def.Id))}");
            Assert.That(near, Is.Not.Empty, "the precondition: one who yielded stands within the fight's reach and their content still has them hostile (else this proves nothing)");
            var began = false;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 10f) { PartyTests.Quiet(walk); if (!walk.Busy) began |= c.Check(); began |= c.Active; yield return Wait(0.5f); }
            Assert.That(began, Is.False, "no fight began with those who yielded in ten seconds near them");
            // the story turns one of them: the content's fight with them
            var person = near[0];
            Assert.That(c.Begin(person), Is.True, "the story's fight with one who yielded begins");
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 30f && !(c.Active && c.Battle != null)) yield return null;
            Assert.That(c.Active, Is.True, "the fight is on");
            Assert.That(c.Battle.Units.Any(u => u.C.Id == person.Def.Id && u.Hostile && u.InFight), Is.True, $"{person.Def.Id} in it");
            Assert.That(g.Npcs[person.Def.Id].Yielded, Is.Null, "their yield over");
            c.Battle.Standoff();
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 60f && c.Active) yield return null;
        }

        /// <summary>Who falls in a fight lies where they fell, the unnamed as the named (ruled 2026-12-22): still, in nobody's way, nobody to
        /// talk to and none of the place's people (a dead man's agent went back to his post under the body and stood in the ways of the next
        /// fight); there while the player is about, gone once the player has been far off, and nobody stands up in their stead. One of
        /// Shale's unnamed people, turned on; and one whose death was never shown is not left standing.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator WhoFallsInAFightLiesWhereTheyFell()
        {
            Bootstrap boot = null;
            yield return BootTests.Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            var g = walk.Game; var c = walk.Combat; var dead = walk.Dead;
            var me = walk.Walker.transform.position;
            var them = walk.People.StandingPeople.Where(p => p.Def != null && p.Id.StartsWith("x_") && !p.Inside && p.Agent != null && p.Agent.enabled && p.Agent.isOnNavMesh)
                .OrderBy(p => (p.transform.position - me).sqrMagnitude).Take(2).ToList();
            Assert.That(them.Count, Is.EqualTo(2), "two unnamed people about");
            var who = them[0]; var id = who.Id; var map = Core.World.Here.Map(g);
            PartyTests.Quiet(walk);
            Assert.That(c.Begin(who), Is.True, "a fight with them");
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 300f && !(c.Active && c.PlayersTurn)) yield return null;
            Assert.That(c.PlayersTurn, Is.True, "the player's turn");
            var fell = Vector3.zero; var stamp = WorldOrigin.Stamp;
            foreach (var u in c.Battle.Units.Where(u => u.Hostile))
            {
                var v = c.ViewFor(u);
                if (u.C.Id == who.Def.Id) fell = v.Body.position;
                u.C.Sheet.Hp = 0;
                v.OnFall(walk.Walker.transform.position);
            }
            c.Battle.CheckEnd();
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 60f && c.Active) yield return null;
            Assert.That(c.Active, Is.False, "the fight ended");
            c.Truce(1e6, 0);   // (nobody takes it up again: the bodies are what is tested here)
            Assert.That(Core.Npc.Deaths.Is(g, id), Is.True, $"{id} is dead");
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 30f && !dead.Still(id)) yield return null;
            var body = dead.Of(id);
            Assert.That(body, Is.Not.Null, "they lie there");
            Assert.That(dead.Still(id), Is.True, "their fall is over");
            var hips = body.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Hips);
            fell += WorldOrigin.Since(stamp);
            Assert.That(FlatTo(hips.position, fell), Is.LessThan(2.5f), "where they fell (m off)");
            Assert.That(UnityEngine.AI.NavMesh.SamplePosition(fell, out var ground, 0.3f, UnityEngine.AI.NavMesh.AllAreas), Is.True, "the ground there is walked on: nothing is cut out of it");
            Assert.That(hips.position.y - ground.position.y, Is.LessThan(0.6f), "on the ground (hips over it, m)");
            Assert.That(body.GetComponentsInChildren<Collider>().Where(x => x.enabled), Is.Empty, "nothing solid, and nothing for a finger");
            Assert.That(body.GetComponentsInChildren<Rigidbody>().Where(x => !x.isKinematic), Is.Empty, "no physics");
            Assert.That(body.GetComponentsInChildren<MonoBehaviour>().Where(x => x.enabled), Is.Empty, "nothing of theirs runs");
            Assert.That(body.GetComponentInChildren<UnityEngine.AI.NavMeshAgent>(), Is.Null, "no agent"); Assert.That(body.GetComponentInChildren<UnityEngine.AI.NavMeshObstacle>(), Is.Null, "nothing cut out of the ground");
            Assert.That(body.GetComponentInChildren<Animator>().enabled, Is.False, "no motion");
            Assert.That(walk.People.StandingPeople.Where(p => p.Id == id), Is.Empty, "none of the town's people");
            // still, to the bone
            var bones = body.GetComponentsInChildren<Transform>(); var was = bones.Select(b => b.localRotation).ToList(); var at = hips.position; stamp = WorldOrigin.Stamp;
            // (the player beside them, and the picture)
            var side = at + (walk.Walker.transform.position - at).normalized * 2.5f;
            if (UnityEngine.AI.NavMesh.SamplePosition(side, out var hit, 2f, UnityEngine.AI.NavMesh.AllAreas)) walk.Walker.Agent.Warp(hit.position);
            walk.Rig.View(walk.Rig.Yaw, 45f, 9f);
            yield return Wait(2f);
            yield return ScreenshotTests.Capture("fight_dead", 1600, 720);
            Assert.That(body != null, Is.True, "there while the player is");
            Assert.That(Enumerable.Range(0, bones.Length).Max(i => bones[i] == null ? 0f : Quaternion.Angle(was[i], bones[i].localRotation)), Is.LessThan(0.1f), "a body lies still (a bone's turn, °)");
            Assert.That((hips.position - at - WorldOrigin.Since(stamp)).magnitude, Is.LessThan(0.005f), "and where it is (m)");
            // (a page that opens as the fight ends does not find the player standing in them, V173)
            if (UnityEngine.AI.NavMesh.SamplePosition(hips.position, out hit, 1f, UnityEngine.AI.NavMesh.AllAreas)) walk.Walker.Agent.Warp(hit.position);
            yield return null;
            Assert.That(dead.At(walk.Walker.transform.position), Is.True, "set down in the body");
            var off = walk.Walker.transform.position; stamp = WorldOrigin.Stamp;
            yield return walk.OffTheFallen();
            Assert.That(dead.At(walk.Walker.transform.position), Is.False, "the player stepped off them");
            Assert.That(FlatTo(walk.Walker.transform.position, off + WorldOrigin.Since(stamp)), Is.LessThan(2.5f), "a few steps, no more (m)");
            yield return ScreenshotTests.Capture("fight_dead_clear", 1600, 720);
            // one whose death was never shown
            var other = them[1];
            if (other != null && !other.Inside && other.gameObject.activeInHierarchy && !Core.Npc.Deaths.Is(g, other.Id))
            {
                var second = other.Id;
                Core.Npc.Deaths.Fell(g, other.Def.Id, other.Id, other.Map?.Id); dead.Lay(other);
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 40f && dead.Of(second) != null && !dead.Still(second)) yield return null;
                var lies = dead.Of(second);
                if (lies != null)
                {
                    var low = lies.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Hips).position;
                    Assert.That(Physics.Raycast(low + Vector3.up * 0.1f, Vector3.down, out var under, 3f, ~0, QueryTriggerInteraction.Ignore) && under.distance < 0.7f, Is.True, "nobody dead is left standing");
                }
            }
            // some way off, the player finds them where they were
            yield return Off(walk, () => hips.position, 30f);
            yield return Wait(2f);
            Assert.That(Core.World.Here.Map(g), Is.EqualTo(map)); Assert.That(dead.Of(id), Is.Not.Null, "30 m off they still lie there");
            var there = WorldOrigin.ToWorld(hips.position);
            yield return Off(walk, () => WorldOrigin.ToUnity(there), (float)Core.Npc.Deaths.Far + 15f);
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 5f && dead.Of(id) != null) yield return null;
            Assert.That(dead.Of(id), Is.Null, "gone once the player is far off"); Assert.That(body == null, Is.True, "and out of the world");
            if (UnityEngine.AI.NavMesh.SamplePosition(WorldOrigin.ToUnity(there), out hit, 3f, UnityEngine.AI.NavMesh.AllAreas)) walk.Walker.Agent.Warp(hit.position);
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 6f)
            {
                Assert.That(walk.People.StandingPeople.Where(p => p.Id == id && p.gameObject.activeInHierarchy), Is.Empty, $"{id} stands again");
                yield return null;
            }
        }

        /// <summary>The player set down further and further from a place, over ground that is walked on, until they are so far off it.</summary>
        private static IEnumerator Off(Walkabout walk, System.Func<Vector3> from, float far)
        {
            for (var n = 0; n < 12 && FlatTo(walk.Walker.transform.position, from()) < far; n++)
            {
                var here = walk.Walker.transform.position; var best = here;
                for (var k = 0; k < 16; k++)
                    if (UnityEngine.AI.NavMesh.SamplePosition(here + Quaternion.Euler(0f, k * 22.5f, 0f) * Vector3.forward * 20f, out var h, 4f, UnityEngine.AI.NavMesh.AllAreas) && FlatTo(h.position, from()) > FlatTo(best, from())) best = h.position;
                walk.Walker.Agent.Warp(best);
                yield return Wait(1f);
                for (var t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 30f && !walk.Nav.Settled;) yield return null;
            }
            Assert.That(FlatTo(walk.Walker.transform.position, from()), Is.GreaterThanOrEqualTo(far), "so far off (m)");
        }

        /// <summary>Enemies near are crept past until one of them notices (ruled 2026-12-22: they fell on the player whatever they had made of
        /// them, so nobody could be crept past but the sleeping). Shale's raiders turn on a player who crouches at night too far off to be
        /// made out: no fight in six seconds, and the radial over one of them has the first blow in it and no talk. One of them notices:
        /// the fight begins by itself, the others caught unaware.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator EnemiesAreCreptPastTillOneNotices()
        {
            Bootstrap boot = null;
            yield return BootTests.Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            var g = walk.Game; var c = walk.Combat;
            var ids = new[] { "npc_rd_t1", "npc_rd_t2", "npc_rd_t3", "npc_rd_t4" };
            foreach (var id in ids) g.Npcs[id] = new SecondFace.Core.State.NpcSave { Hp = 1 };
            boot.Stage.Clock.SetHour(23.5);
            boot.Stage.Sky.Apply();
            g.SetFlag("tribute_day", true);
            g.SetFlag("tribute_opened", true);   // (their talk is behind them: until it is, the square calls the player over to it again and again, and no fight begins)
            walk.Settle();
            List<Townsperson> Raiders() => walk.People.StandingPeople.Where(p => p != null && p.Def != null && ids.Contains(p.Def.Id) && !p.Inside).ToList();
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 60f && (Raiders().Count < ids.Length || walk.People.Settling)) { PartyTests.Quiet(walk); yield return null; }
            var them = Raiders();
            Assert.That(them.Count, Is.GreaterThan(1), "the raiders came");
            foreach (var p in them) { p.Held = true; if (p.Agent != null && p.Agent.enabled && p.Agent.isOnNavMesh) p.Agent.ResetPath(); }
            // (farther off than anybody makes out a crouched body under a lamp, and within a fight's reach)
            float Off(Vector3 at) => them.Min(p => Vector3.Distance(p.transform.position, at));
            // (words open are closed, and said to have been: the world's own events wait for them, a fight too)
            bool Hushed()
            {
                if (walk.Conversation == null || !walk.Conversation.IsOpen) return false;
                Debug.Log("FightMoveTests CREEP: words opened and are closed");
                PartyTests.Quiet(walk);
                return true;
            }
            string Standing() => $"busy {walk.Busy}, words {walk.Conversation != null && walk.Conversation.IsOpen}, placed {walk.Placed}, telling {walk.Telling}, settling {walk.People.Settling}, truce {c.TruceSecondsLeft():0} s, "
                                 + $"sneaking {walk.Walker.Sneaking}, active {c.Active}; " + string.Join("; ", them.Select(p => p == null ? "gone" : $"{p.Def.Id}: aware {p.Awareness:0.00}, hostile {Combat.Hostile(g, p)}, inside {p.Inside}, there {p.gameObject.activeInHierarchy}, {Vector3.Distance(p.transform.position, walk.Walker.transform.position):0.0} m"));
            var mid = them.Aggregate(Vector3.zero, (sum, p) => sum + p.transform.position) / them.Count; Vector3? spot = null;
            for (var k = 0; k < 72 && spot == null; k++)
                if (UnityEngine.AI.NavMesh.SamplePosition(mid + Quaternion.Euler(0f, k * 15f, 0f) * Vector3.forward * (18f + k / 24 * 3f), out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas) && Off(hit.position) is > 16f and < 26f) spot = hit.position;
            Assert.That(spot, Is.Not.Null, "somewhere to crouch");
            walk.Walker.Agent.Warp(spot.Value);
            walk.ToggleSneak();
            Assert.That(walk.Walker.Sneaking, Is.True, "in a sneak");
            // (whatever was said on their coming is over)
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 7f) { if (walk.Conversation != null && walk.Conversation.IsOpen) { PartyTests.Quiet(walk); t0 = Time.realtimeSinceStartup; } yield return null; }
            walk.Watch.Calm();
            g.SetFlag("tribute_fight", true);
            walk.Settle();
            Assert.That(them.Count(p => Combat.Hostile(g, p) && Vector3.Distance(p.transform.position, walk.Walker.transform.position) < c.Reach), Is.GreaterThan(1), "enemies within a fight's reach (else this proves nothing)");
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 6f)
            {
                Assert.That(c.Active, Is.False, $"no fight while nobody has noticed (the most aware: {them.Max(p => p.Awareness):0.00})");
                if (Hushed()) t0 = Time.realtimeSinceStartup;   // (a fight waits for the words to end: seconds under a page prove nothing)
                yield return null;
            }
            Debug.Log($"FightMoveTests CREEP: six seconds near them: {Standing()}");
            var ring = walk.Verbs(them[0].GetComponent<Interactable>()).Select(v => v.Id).ToList();
            Assert.That(ring, Does.Contain("attack"), "the first blow is the player's"); Assert.That(ring, Does.Not.Contain("talk"));
            // one of them notices
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 30f && !(c.Active && c.Battle != null)) { Hushed(); them[0].Awareness = SecondFace.Core.World.Stealth.Max; yield return null; }
            Assert.That(c.Active && c.Battle != null, Is.True, $"one has noticed: a fight ({Standing()})");
            var units = c.Battle.Units.Where(u => u.Hostile).ToList();
            Assert.That(units.First(u => u.C.Id == them[0].Def.Id).Surprised, Is.False, "who has noticed is not caught unaware");
            Assert.That(units.Count(u => u.Surprised), Is.GreaterThan(0), "the others are");
            c.Battle.Standoff();
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 60f && c.Active) yield return null;
        }

        /// <summary>A truce the saved moment held holds after the load, for its remaining time only (ruled 2026-11-28): Shale's raiders'
        /// fight ends at once in a truce; some seconds into its quiet window the game is saved; that save loaded, the window ends where
        /// the saved one would have (its remaining time counted from the load, never a fresh two minutes), and no fight starts in it.
        /// A save from before the fight has none (<see cref="AFightNotWonHoldsNoTruceOverALoad"/>).</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator ATruceSavedInsideItsWindowHoldsAfterTheLoad()
        {
            Bootstrap boot = null;
            yield return BootTests.Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            var g = walk.Game;
            foreach (var id in new[] { "npc_rd_t1", "npc_rd_t2", "npc_rd_t3", "npc_rd_t4" }) g.Npcs[id] = new SecondFace.Core.State.NpcSave { Hp = 1 };
            g.SetFlag("tribute_day", true);
            walk.Settle();
            var t0 = Time.realtimeSinceStartup;
            Townsperson raider = null;
            while (Time.realtimeSinceStartup - t0 < 60f && (raider = walk.People.StandingPeople.FirstOrDefault(p => p != null && p.Def != null && p.Def.Id == "npc_rd_t1")) == null) { PartyTests.Quiet(walk); yield return null; }
            Assert.That(raider, Is.Not.Null, "the raiders came");
            var near = raider.transform.position + (walk.Walker.transform.position - raider.transform.position).normalized * 9f;
            if (UnityEngine.AI.NavMesh.SamplePosition(near, out var nh, 4f, UnityEngine.AI.NavMesh.AllAreas) && walk.Walker.GoTo(nh.position))
            {
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 60f && walk.Walker.Goal != null) { PartyTests.Quiet(walk); yield return null; }
            }
            yield return Wait(3f);
            PartyTests.Quiet(walk);
            g.SetFlag("tribute_fight", true);
            walk.Settle();
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 30f && !walk.Combat.Active) { PartyTests.Quiet(walk); if (!walk.Busy) walk.Combat.Check(true); yield return Wait(0.5f); }
            Assert.That(walk.Combat.Active, Is.True, "the fight began");
            walk.Combat.Battle.Standoff();
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 60f && walk.Combat.Active) yield return null;
            Assert.That(walk.Combat.LastSummary?.Outcome, Is.EqualTo("truce"), "in a truce");
            const double rate = 1.0;   // (the play clock's seconds a real second while time runs)
            yield return Wait(8f);
            // the window runs on the game's clock: a pause (time stopped, as the pause screen stops it) holds it
            var beforePause = walk.Combat.TruceSecondsLeft();
            Time.timeScale = 0f;
            yield return Wait(3f);
            var afterPause = walk.Combat.TruceSecondsLeft();
            Time.timeScale = 1f;
            Assert.That(afterPause, Is.EqualTo(beforePause).Within(1e-6), "the truce does not fall while the game is paused");
            var leftAtSave = walk.Combat.TruceSecondsLeft();
            Assert.That(leftAtSave, Is.InRange(30.0 * rate, 115.0 * rate), "saved inside the truce's window, some seconds into it (else this proves nothing)");
            Assert.That(boot.Save("fight_truce_kept"), Is.Not.Null, "saved inside the truce");
            var saved = Saved(boot, "fight_truce_kept")["TruceSecondsLeft"]?.ToObject<double>() ?? 0;
            Assert.That(saved, Is.InRange(leftAtSave - 0.2 * rate, leftAtSave), "the save keeps the truce's time left, in seconds of play");
            // the save loaded: the window's end counted from the load, by the time left at the save
            var loadAt = Time.realtimeSinceStartup;
            Assert.That(boot.Load("fight_truce_kept"), Is.True, "loaded");
            yield return null;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 300f && (boot.Walkabout == null || !boot.Walkabout.Ready || !boot.Walkabout.Placed)) yield return null;
            walk = boot.Walkabout;
            var leftAtLoad = walk.Combat.TruceSecondsLeft();
            Assert.That(leftAtLoad, Is.InRange(saved - (Time.realtimeSinceStartup - loadAt + 0.5) * rate, saved), $"the truce's time left after the load is the saved one's ({saved:0.0} s of play) less what ran since, not a fresh window");
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 10f) { PartyTests.Quiet(walk); if (!walk.Busy) walk.Combat.Check(); yield return Wait(0.5f); }
            Assert.That(walk.Combat.Active, Is.False, "no fight while the saved truce holds");
            Assert.That(walk.Combat.TruceSecondsLeft(), Is.LessThan(leftAtLoad), "and it holds for its remaining time only");
        }

        /// <summary>A save's game state as the save holds it, without the walker's footing and the play time (a placing and the clock
        /// rewrite them; nothing a fight does is in either).</summary>
        private static Newtonsoft.Json.Linq.JObject Saved(Bootstrap boot, string slot)
        {
            var f = boot.Session.Read(slot);
            Assert.That(f?.State, Is.Not.Null, $"the save {slot} read back");
            var j = Newtonsoft.Json.Linq.JObject.FromObject(f.State, Newtonsoft.Json.JsonSerializer.Create(SecondFace.Core.Save.SaveManager.Json));
            j.Remove("Spot"); j.Remove("PlaytimeSec"); j.Remove("Minutes");
            return j;
        }

        /// <summary>A fight left by a load writes nothing into the game loaded (ruled 2026-11-28: the fight ran on over a load, and its end
        /// wrote its deaths and wounds into the loaded game). Shale's raiders' fight from a save runs until someone is down or six of its
        /// actions are taken; the save from before it is loaded mid-fight: the fight is gone in the same call, no hold of it is left on the
        /// floating origin, the loaded game saved again is the save it came from (the walker's footing, the clock and the play time
        /// aside), and the same fight begins again as soon as its people stand.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator AFightLeftByALoadLeavesNothingInTheLoadedGame()
        {
            Bootstrap boot = null;
            yield return BootTests.Boot(b => boot = b);
            var walk = boot.Walkabout;
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            var g = walk.Game;
            foreach (var id in new[] { "npc_rd_t1", "npc_rd_t2", "npc_rd_t3", "npc_rd_t4" }) g.Npcs[id] = new SecondFace.Core.State.NpcSave { Hp = 1 };
            g.SetFlag("tribute_day", true);
            walk.Settle();
            var t0 = Time.realtimeSinceStartup;
            Townsperson raider = null;
            while (Time.realtimeSinceStartup - t0 < 60f && (raider = walk.People.StandingPeople.FirstOrDefault(p => p != null && p.Def != null && p.Def.Id == "npc_rd_t1")) == null) { PartyTests.Quiet(walk); yield return null; }
            Assert.That(raider, Is.Not.Null, "the raiders came");
            var near = raider.transform.position + (walk.Walker.transform.position - raider.transform.position).normalized * 9f;
            if (UnityEngine.AI.NavMesh.SamplePosition(near, out var nh, 4f, UnityEngine.AI.NavMesh.AllAreas) && walk.Walker.GoTo(nh.position))
            {
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 60f && walk.Walker.Goal != null) { PartyTests.Quiet(walk); yield return null; }
            }
            yield return Wait(3f);
            PartyTests.Quiet(walk);
            Assert.That(boot.Save("fight_left"), Is.Not.Null, "saved before the fight");
            var before = Saved(boot, "fight_left");
            // the fight, run until it has done something to the world
            g.SetFlag("tribute_fight", true);
            walk.Settle();
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 30f && !walk.Combat.Active) { PartyTests.Quiet(walk); if (!walk.Busy) walk.Combat.Check(true); yield return Wait(0.5f); }
            Assert.That(walk.Combat.Active, Is.True, "the fight began");
            int acts = 0, downs = 0;
            void Count(string msg, string st, LogType lt) { if (msg.StartsWith("Combat AI:")) acts++; if (msg.StartsWith("Combat log:") && msg.Contains(" is down")) downs++; }
            Application.logMessageReceived += Count;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 120f && walk.Combat.Active && downs == 0 && acts < 6) { if (walk.Combat.PlayersTurn) yield return walk.Combat.PlayerTurnByAi(); yield return null; }
            Application.logMessageReceived -= Count;
            Assert.That(walk.Combat.Active, Is.True, $"the fight still on when the game is loaded ({acts} actions, {downs} down; else this proves nothing)");
            // the save from before it, loaded mid-fight
            Assert.That(boot.Load("fight_left"), Is.True, "loaded");
            Assert.That(walk.Combat.Active, Is.False, "the fight left in the same call as the load");
            yield return null;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 300f && (boot.Walkabout == null || !boot.Walkabout.Ready || !boot.Walkabout.Placed)) yield return null;
            walk = boot.Walkabout; g = walk.Game;
            Assert.That(walk.Combat.Active, Is.False, "no fight on in the game loaded");
            // the round trip at once (ruled 2026-12-02 after u33a: before any world tick; a trigger the walker stands in fired during
            // the town's settling, the world moving on): the game loaded, saved again, is the save it came from
            Assert.That(boot.Save("fight_left_again"), Is.Not.Null, "the game loaded saved again");
            var again = Saved(boot, "fight_left_again");
            var differ = before.Properties().Select(q => q.Name).Union(again.Properties().Select(q => q.Name))
                .Where(k => !Newtonsoft.Json.Linq.JToken.DeepEquals(before[k], again[k])).ToList();
            Assert.That(differ, Is.Empty, "the game loaded is the save it came from; differ: " + string.Join(", ", differ.Select(k => $"{k}: {Clip(before[k])} against {Clip(again[k])}")));
            // the town stood again first (ruled 2026-12-02 after u32: two people stood when these checks and the routines' were read):
            // its precondition, the standing set is the one the schedule and the town's reach make: every resident whose routine has them
            // out at this hour (not asleep indoors, not away, not with the player) and whose place by it lies within the town's reach
            // of the walker (PeopleService.Near), and nobody else
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people after the load");
            {
                var hourAt = walk.Stage != null && walk.Stage.Clock != null ? walk.Stage.Clock.Hour : 12.0;
                var towns = (System.Collections.IDictionary)typeof(PeopleService).GetField("_towns", Np).GetValue(walk.People);
                var expected = new List<Resident>();
                foreach (var tw in towns.Values)
                {
                    var tt = tw.GetType();
                    if (tt.GetField("Place").GetValue(tw) == null || tt.GetField("Folk").GetValue(tw) is not Townsfolk folk) continue;
                    foreach (Resident r in (System.Collections.IEnumerable)tt.GetField("Residents").GetValue(tw))
                    {
                        var e = SecondFace.Core.Npc.Routine.Now(r.Placement, r.Def, hourAt);
                        if (SecondFace.Core.Npc.Routine.Hidden(e) || g.World.Party.Contains(r.Def.Id)) continue;
                        if (FlatTo(folk.Where(r.Map, r.Post, e), walk.People.Focus.position) <= walk.People.Near) expected.Add(r);
                    }
                }
                var standing = walk.People.StandingPeople.ToList();
                var missing = expected.Where(r => r.Person == null || !standing.Contains(r.Person)).Select(r => r.Id).ToList();
                var extra = standing.Where(p => !expected.Any(r => r.Person == p)).Select(p => p.Def?.Id ?? p.name).ToList();
                Debug.Log($"FightMoveTests: after the load the town stood: {standing.Count} standing, {expected.Count} by the schedule at {hourAt:0.000} h");
                Assert.That(expected, Is.Not.Empty, "residents the schedule has out near the walker (else this proves nothing)");
                Assert.That(missing.Concat(extra), Is.Empty, $"the precondition: the town stood as its schedule has it (missing: {string.Join(", ", missing)}; extra: {string.Join(", ", extra)})");
            }
            // (3) nothing of the fight's carving left after the load: no carve, nobody held off, every standing townsperson's agent on and on
            // the mesh within 1 cm (the clears verified first, once the town has settled after the load; a body the fight left on the ground is the fall's)
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 5f && Combat.HeldAgents.Any(a => a != null)) yield return null;
            Assert.That(Combat.HeldAgents.Where(a => a != null), Is.Empty, "the fight left holds no agent off");
            Assert.That(Object.FindObjectsByType<UnityEngine.AI.NavMeshObstacle>(FindObjectsSortMode.None).Count(o => o.name.StartsWith("carve ")), Is.EqualTo(0), "no carve left after the load");
            yield return null;
            var notOn = walk.People.StandingPeople.Where(p => p != null && p.isActiveAndEnabled && !p.Inside && p.Agent != null)
                .Where(p => !(p.GetComponentInChildren<SecondFace.Game.People.Ragdoll>() is { } rg && (rg.Fallen || rg.Blending)))
                .Where(p => !p.Agent.enabled || !p.Agent.isOnNavMesh || !UnityEngine.AI.NavMesh.SamplePosition(p.transform.position, out var ph, 1f, UnityEngine.AI.NavMesh.AllAreas) || FlatTo(ph.position, p.transform.position) > 0.01f)
                .Select(p => p.Def?.Id ?? p.name).ToList();
            Assert.That(notOn, Is.Empty, "every standing townsperson's agent on and on the mesh within 1 cm after the load");
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 5f && walk.People.StandingPeople.Any(p => p != null && p.Held)) yield return null;
            var stillHeld = walk.People.StandingPeople.Where(p => p != null && p.Held).Select(p => p.Def?.Id ?? p.name).ToList();
            Assert.That(stillHeld, Is.Empty, "no resident held after the load (the fight's holds released, ruled 2026-12-02)");
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 5f && SecondFace.Game.World.WorldOrigin.Held) yield return null;
            Assert.That(SecondFace.Game.World.WorldOrigin.Held, Is.False, "no hold of the fight left on the floating origin (its turns hold it 30-60 s)");
            // the town lives after the load (ruled 2026-12-02, u31): a load puts everyone where the hour has them, so only a change of
            // routine walks them. The game's own clock is taken to two minutes before the next change that has a standing townsperson's
            // place a metre and a half or more off (a jump: everyone put where the hour has them now) and runs on over it (no jump:
            // whoever's routine changed walks there); a townsperson walks a metre or more to the place their routine has them
            var clock = walk.Stage != null ? walk.Stage.Clock : null;
            Assert.That(clock, Is.Not.Null, "the game's clock");
            var folks = Object.FindObjectsByType<Townsfolk>(FindObjectsSortMode.None);
            Townsfolk FolkOf(Townsperson p) => folks.FirstOrDefault(f => f != null && f.People.Contains(p));
            var hourNow = clock.Hour; var ahead = double.MaxValue; string whose = null;
            foreach (var p in walk.People.StandingPeople.Where(p => p != null && p.isActiveAndEnabled && !p.Inside && !p.Held && p.Def != null && FolkOf(p) != null))
            {
                var entries = SecondFace.Core.Npc.Routine.Of(p.Placement, p.Def);
                if (entries == null) continue;
                foreach (var e in entries)
                    foreach (var at in new[] { e.From, e.To })
                    {
                        var h = ((at - hourNow) % 24.0 + 24.0) % 24.0;   // (hours ahead)
                        if (h < 3.0 / 60.0 || h >= ahead) continue;
                        var was = SecondFace.Core.Npc.Routine.Now(p.Placement, p.Def, (at - 1.0 / 120.0 + 24.0) % 24.0);
                        var then = SecondFace.Core.Npc.Routine.Now(p.Placement, p.Def, (at + 1.0 / 120.0) % 24.0);
                        if (then == null || then == was || SecondFace.Core.Npc.Routine.Hidden(then) || SecondFace.Core.Npc.Routine.Hidden(was)) continue;
                        if (FlatTo(FolkOf(p).Where(p, then), FolkOf(p).Where(p, was)) < 1.5f) continue;
                        ahead = h; whose = $"{p.Def.Id} at {at:0.00} h ({was?.Activity ?? "placed"} to {then.Activity})";
                    }
            }
            Debug.Log($"FightMoveTests: after the load, the clock at {hourNow:0.000} h; the next change of a routine {(whose != null ? $"{ahead:0.000} h ahead: {whose}" : "none")}");
            Assert.That(whose, Is.Not.Null, "a routine ahead that changes a standing townsperson's place by a metre and a half or more (else this proves nothing)");
            var changeAt = clock.Minutes + ahead * 60.0;
            clock.Minutes = changeAt - 2.0;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 30f && clock.Minutes < changeAt) yield return null;
            Assert.That(clock.Minutes >= changeAt, Is.True, $"the clock ran on over the change (paused {clock.Paused})");
            var startAt = walk.People.StandingPeople.Where(p => p != null && p.isActiveAndEnabled && !p.Inside).ToDictionary(p => p, p => p.transform.position);
            Townsperson went = null;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 90f && went == null)
            {
                went = startAt.Keys.FirstOrDefault(p => p != null && FlatTo(p.transform.position, startAt[p]) >= 1f && FlatTo(p.transform.position, p.Target) <= 0.6f);
                yield return null;
            }
            Debug.Log($"FightMoveTests: after the load, {(went != null ? $"{went.Def?.Id ?? went.name} reached its routine's place in {Time.realtimeSinceStartup - t0:0.0} s" : "nobody reached a routine's place")}");
            Assert.That(went, Is.Not.Null, "a townsperson walked to their routine's place after the load");
            // and the same fight begins again at once
            yield return BootTests.TownSettled(() => walk.Townsfolk, "the town's people");
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 60f && !walk.People.StandingPeople.Any(p => p != null && p.Def != null && p.Def.Id == "npc_rd_t1")) { PartyTests.Quiet(walk); yield return null; }
            PartyTests.Quiet(walk);
            g.SetFlag("tribute_fight", true);
            walk.Settle();
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 10f && !walk.Combat.Active) { PartyTests.Quiet(walk); if (!walk.Busy) walk.Combat.Check(true); yield return Wait(0.5f); }
            Assert.That(walk.Combat.Active, Is.True, "the same fight began again after the load");
            walk.Combat.Battle.Standoff();
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 60f && walk.Combat.Active) yield return null;
        }

        private static string Clip(Newtonsoft.Json.Linq.JToken t) { var x = t == null ? "(none)" : t.ToString(Newtonsoft.Json.Formatting.None); return x.Length > 300 ? x.Substring(0, 300) + "..." : x; }
    }
}
