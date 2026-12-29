using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace SecondFace.Game.People
{
    // ArmClearance's step with the body's skin as one Burst job a person (docs/qa/gates/motion_waivers.json failing_tests, the
    // people's cost: 3-7 ms a person a frame in the editor, the main thread's, 2026-11-28). The step's own code, statement for
    // statement, over NativeArrays: the arm's bones as a small hierarchy of their own (each bone's local place, turn and scale,
    // its world place, turn and matrix kept as Unity keeps them: a turn set in the world sets the local one under the parent,
    // and the bones under it follow), the skin as BodySkin.SkinK reckons it. ClearanceSystem gathers, schedules every person's
    // job together across the worker threads, completes them and applies. The managed Step stays as the reference (ManagedStep)
    // and for what the job does not take (counted, with the reason, Fallbacks).
    public sealed partial class ArmClearance
    {
        /// <summary>The managed Step, not the job (the reference the job is checked against; tests only).</summary>
        public static bool ManagedStep;
        /// <summary>Why the last frame's step was the managed one (null: the job's).</summary>
        [System.NonSerialized] public string FallbackWhy;
        /// <summary>Every fall back to the managed step since the start, by reason (tests read it).</summary>
        public static readonly System.Collections.Generic.Dictionary<string, int> Fallbacks = new();

        internal struct Settings
        {
            public float RestGap, RestMax, RestRate, Margin;
            public float SkinMargin, MoveMargin, AimAir, RestGive, SkinGap, SkinRange, Release, FlankFull, FlankNone, SwingFull, SwingNone, RestFlex, RestFront,
                RestIn, RestOut2, RestReachMax, AbdMin, AbdMax, AbdStart, AbdRate, UpperForward, BackMax, BackRate, BendMin, BendMax, HandHang, HandTaper,
                SetMax, HandInMax, HandInGap, BendFloor, HangMax, PoleOut, FlexMore, ElbowRest, UpperAim, PoleIn, UpperMax, RestFrontMax, FrontRate,
                ClothGive, SleeveGive, UpperGive, SwingSoft, SwingKeep, PushRetry, OutRetryIn, PalmMax, PalmRate, MoveElbowMax, ElbowHandGrow, ElbowMargin, RestCap;
            public int SwingFirst, StrideEnd, OutRetry, RestOutRetry, KeepHand, ElbowFirst, ElbowForearm, TraceStages, HeldKeep;
        }

        internal struct State
        {
            public float Clock, MovedAt, RestW, FlexVar, FrontVar, AdaptL, AdaptR, WantGapL, WantGapR, FrontL, FrontR, AbdL, AbdR, BackL, BackR,
                PoleOutL, PoleOutR, FlexAddL, FlexAddR, PalmL, PalmR, AngleL, AngleR, NeedDepth, FirstDepth, PushFwd, CarryL, CarryR, RestL, RestR;
            public float3 AxisL, AxisR, RestAxisL, RestAxisR;
            public int ElbowTurnedL, ElbowTurnedR, GapArm, GapBody, NeedAt, NeedFirst, PushMode, DiagResting;
            /// <summary>The hold each held arm was solved for last frame (its place in the order, from 1; 0: none) and how far its elbow's plane was turned off the natural one (degrees).</summary>
            public int HeldAtL, HeldAtR; public float HeldPlaneL, HeldPlaneR;
            /// <summary>A free arm's whole turn off the clip's last frame: degrees, and its axis in the body's own directions (right, up, ahead); none: 0 (<see cref="StepJob.Warm"/>).</summary>
            public float4 WarmL, WarmR;
            /// <summary>Where the clip had that arm's elbow and hand last frame, seen from the shoulder, in the body's own directions; none: 0 (<see cref="StepJob.Fade"/>).</summary>
            public float3 ClipUpL, ClipUpR, ClipHandL, ClipHandR;
        }

        /// <summary>What the main thread reads for the job each frame (what a job cannot ask: the animator, the camera, the
        /// foot plant).</summary>
        internal struct Inputs
        {
            public float Dt, UnscaledDt, ScaleY, LossyY;
            /// <summary>(L4) The first frame drawn again after frames the Animator did not write (1): every eased state at its target.</summary>
            public int Again;
            public float4 HipsRot;
            public float3 Forward, Right, Cam, Hips, Neck, TL, KL, TR, KR;
            public int HasCam, Holding, Gesture, Moving, Halted, NoController, SitOrPick, HasNeck, HasLegsL, HasLegsR;
        }

        /// <summary>(item 3a, ruled 2026-12-19) An arm held by IK this frame (a fighter's hold, built at order 8), solved in the batch
        /// against the body as posed now: the wrist and the hand bone's rotation (Mode 0), or (Mode 1) the off hand on the main hand's
        /// weapon (the weapon's pose under the main hand bone, its grip, the palm's frame on it, the hand's frame inverse and its palm's
        /// centre off the wrist, scaled); blended from the pose by W, as Limbs.cs Hand.Reach_.</summary>
        internal struct HeldReq
        {
            public int On, Mode, HasPole, Crouched;
            public float W, Aims;   // (Aims: how much of a long gun's aim there still is in a ready's hold, while the gun is lowered)
            public float3 Wrist, Pole, WeaponPos, GripOff, CentreScaled;
            public float4 Rot, WeaponRot, PalmInWeapon, InvFrame;
        }

        internal struct RigBone
        {
            public int Parent, Skel;
            public float3 LP, LS, WP;
            public float4 LR, WR;
            public float4x4 WM;
        }

        // the named bones' places in the rig (-1: none)
        internal const int NLU = 0, NLL = 1, NLH = 2, NRU = 3, NRL = 4, NRH = 5, NLIdx = 6, NLMid = 7, NLLit = 8, NLMidD = 9, NRIdx = 10, NRMid = 11, NRLit = 12, NRMidD = 13, NCount = 14;

        /// <summary>The outputs the gate's report and trace read, as one block (offsets below).</summary>
        internal const int ODiag = 0, OHandDepth = 20, OForearmDepth = 32, OStageA1 = 44, OHold = 58, OHoldFlank = 66, OPushDeg = 68, ORestDepth = 70,
            ORestBodyY = 72, ORestDeg = 74, OPushDepth = 76, OSwingDeg = 78, OSwingTrace = 80, ORestOutDeg = 100, OOutRetryCm = 102, OStrideEndDeg = 104,
            OFlank = 106, OHeld = 108, ODrapeDeg = 116, OFloats = 118;
        internal const int IDiagAt = 0, IPushPart = 8, IRestPart = 10, IRestBody = 12, IHeld = 14, IInts = 16;

        [BurstCompile(CompileSynchronously = true, FloatMode = FloatMode.Strict, FloatPrecision = FloatPrecision.Standard)]
        internal struct StepJob : IJob
        {
            public K Kernel;
            public void Execute()
            {
                ClearanceMarker.Step.Begin();
                Kernel.Run();
                ClearanceMarker.Step.End();
            }
        }

        /// <summary>The step, over the person's arrays.</summary>
        internal struct K
        {
            public Settings S;
            public NativeArray<State> StateIO;
            public NativeArray<Inputs> In;
            public BodySkin.SkinK Sk;
            public NativeArray<RigBone> Rig;
            public NativeArray<int> Named, Ranges;   // Ranges: left subtree [0, 1), right [2, 3)
            public NativeArray<float> OutF;
            public NativeArray<int> OutI;
            public NativeArray<float3> OutPushAt;
            public NativeArray<float3> KeptP, KeptN;   // 5 slots of the arm's points, each SlotLen long
            public NativeArray<float4> KeptRot;          // 5 slots x (upper, lower)
            public NativeArray<HeldReq> Held;            // (3a) the held arms: right 0-2, left 3-4, in the order they apply
            public int SlotLen;

            private State St;
            private Inputs I;
            /// <summary>(L4) An eased state's step this frame: unbounded on the first frame drawn again (at its target at once), else its rate's.</summary>
            private float Ease(float step) => I.Again != 0 ? float.PositiveInfinity : step;

            // ---------------------------------------------------------------- the rig
            private float3 Pos(int b) => Rig[b].WP;
            private float4 Rot(int b) => Rig[b].WR;
            private int Bone(int n) => Named[n];

            /// <summary>Transform.rotation = q: the local turn under the parent, and the bones under it after it.</summary>
            private void SetRot(int b, float4 q)
            {
                var r = Rig[b];
                var par = Rig[r.Parent];
                r.LR = CM.QNormalize(CM.QMul(CM.Inverse(par.WR), q));
                r.WR = CM.QMul(par.WR, r.LR);
                var wp = r.WP;
                r.WM = CM.MatMul(par.WM, CM.TRS(r.LP, r.LR, r.LS));
                r.WM.c3 = new float4(wp, 1f);
                Rig[b] = r;
                if (r.Skel >= 0) Sk.M[r.Skel] = r.WM;
                // (the bones after it in its side's range that hang from it)
                var end = b < Ranges[1] ? Ranges[1] : Ranges[3];
                var dirty = new FixedList4096Bytes<int>();
                dirty.Add(b);
                for (var j = b + 1; j < end; j++)
                {
                    var c = Rig[j];
                    var under = false;
                    for (var k = 0; k < dirty.Length; k++) if (dirty[k] == c.Parent) { under = true; break; }
                    if (!under) continue;
                    var p = Rig[c.Parent];
                    c.WR = CM.QMul(p.WR, c.LR);
                    c.WM = CM.MatMul(p.WM, CM.TRS(c.LP, c.LR, c.LS));
                    c.WP = c.WM.c3.xyz;
                    Rig[j] = c;
                    if (c.Skel >= 0) Sk.M[c.Skel] = c.WM;
                    if (dirty.Length < dirty.Capacity) dirty.Add(j);
                }
            }

            private float3 Outward(int side) => CM.Mul(I.Right, side);

            // ---------------------------------------------------------------- outputs
            private void Diag(int i, float v) => OutF[ODiag + i] = v;
            private float DiagGet(int i) => OutF[ODiag + i];
            private void DiagAt(int i, int v) => OutI[IDiagAt + i] = v;

            public void Run()
            {
                St = StateIO[0];
                I = In[0];
                Step();
                StateIO[0] = St;
                Sk.Clock[3] = Sk.Near;
            }

            // ---------------------------------------------------------------- ArmClearance.Step (the skin path)
            private bool Striding()
            {
                if (I.Holding != 0) return false;
                if (I.Gesture != 0) return false;
                if (I.Moving != 0) St.MovedAt = St.Clock;
                return St.Clock - St.MovedAt < 0.8f;
            }

            private bool Resting()
            {
                if (I.Holding != 0 || I.NoController != 0) return false;
                if (I.Moving != 0 && I.Halted == 0) return false;
                if (I.Gesture != 0) return false;
                return I.SitOrPick == 0;
            }

            private void Step()
            {
                St.Clock += I.Dt;
                Flank();
                var dt = I.Dt > 0f ? I.Dt : I.UnscaledDt;
                var resting = Resting();
                St.DiagResting = resting ? 1 : 0;
                Diag(16, 0f); Diag(17, 0f); Diag(18, 0f); Diag(19, 0f);
                // (Near: within SkinRange of the camera; the system takes only people with the skin and near)
                St.RestW = CM.MoveTowards(St.RestW, resting ? 1f : 0f, Ease(dt / (resting ? S.RestIn : S.RestOut2)));
                Sk.Rim = St.RestW;
                Sk.Pose();
                RestArm(-1, BodySkin.Part.UpperArmL, St.RestW);
                RestArm(1, BodySkin.Part.UpperArmR, St.RestW);
                Diag(1, HandGap(BodySkin.Part.UpperArmL)); Diag(3, HandGap(BodySkin.Part.UpperArmR));
                Diag(0, 0f); Diag(2, 0f);
                Stage(BodySkin.Part.UpperArmL, 0); Stage(BodySkin.Part.UpperArmR, 0);
                // (3a) a held arm is solved against the body after the clip's arms (HeldSolve, below). ((a') item 2, ruled 2026-12-19)
                // Below the hold's full weight (0.99) the clip's arm is still part of the pose: it is cleared first, as any arm is, and
                // the held solve then blends from the cleared arm to its target by the weight; at full weight it is not pushed here.
                var heldL = HeldOn(3, 4); var heldR = HeldOn(0, 2);
                var clipL = !heldL || HeldW(3, 4) < 0.99f; var clipR = !heldR || HeldW(0, 2) < 0.99f;
                if (clipL) SkinClear(BodySkin.Part.UpperArmL, true, dt);
                if (clipR) SkinClear(BodySkin.Part.UpperArmR, false, dt);
                if (St.RestW > 0.99f)
                {
                    Drape(BodySkin.Part.UpperArmL); Drape(BodySkin.Part.UpperArmR);
                    SetHand(BodySkin.Part.UpperArmL, St.RestW, Outward(-1));
                    SetHand(BodySkin.Part.UpperArmR, St.RestW, Outward(1));
                    Stage(BodySkin.Part.UpperArmL, 4); Stage(BodySkin.Part.UpperArmR, 4);
                    KeepHang(BodySkin.Part.UpperArmL);
                    KeepHang(BodySkin.Part.UpperArmR);
                    HandIn(BodySkin.Part.UpperArmL);
                    HandIn(BodySkin.Part.UpperArmR);
                    Stage(BodySkin.Part.UpperArmL, 5); Stage(BodySkin.Part.UpperArmR, 5);
                }
                if (Striding()) { Swing(BodySkin.Part.UpperArmL); Swing(BodySkin.Part.UpperArmR); }
                if (S.ElbowFirst != 0 && St.RestW < 0.99f) { if (clipL) MoveElbowClear(BodySkin.Part.UpperArmL); if (clipR) MoveElbowClear(BodySkin.Part.UpperArmR); }
                // (3a) the held arms, the main hand first (the off hand's grip follows its weapon as the batch leaves it)
                if (heldL || heldR)
                {
                    ClearanceMarker.Held.Begin();
                    SolveSide(BodySkin.Part.UpperArmR, 0, 2, 0, clipR, dt);
                    SolveSide(BodySkin.Part.UpperArmL, 3, 4, 1, clipL, dt);
                    ClearanceMarker.Held.End();
                }
                LateTrace();
                Diag(6, St.CarryL); Diag(7, St.AngleL); Diag(8, St.CarryR); Diag(9, St.AngleR);
            }

            private int U(BodySkin.Part first) => Bone(first == BodySkin.Part.UpperArmL ? NLU : NRU);
            private int Lo(BodySkin.Part first) => Bone(first == BodySkin.Part.UpperArmL ? NLL : NRL);
            private int H(BodySkin.Part first) => Bone(first == BodySkin.Part.UpperArmL ? NLH : NRH);

            // ---------------------------------------------------------------- the held arms (item 3a, ruled 2026-12-19)
            private bool HeldOn(int a, int b) { for (var s = a; s <= b; s++) if (Held[s].On != 0 && Held[s].W > 1e-4f) return true; return false; }
            /// <summary>((a') item 2) A side's holds' share of its pose: each request blends from the pose the one before leaves by its
            /// weight, so the clip's arm keeps the product of (1 - W) (one request: its W).</summary>
            private float HeldW(int a, int b) { var keep = 1f; for (var s = a; s <= b; s++) if (Held[s].On != 0 && Held[s].W > 1e-4f) keep *= 1f - CM.Clamp01(Held[s].W); return 1f - keep; }

            /// <summary>A held arm's wrist and hand bone's rotation this frame: as given (Mode 0), or the off hand's palm on the main hand's
            /// weapon's grip (Mode 1: Fighter.OffPoint and Hand.BoneFor, from the main hand as the batch leaves it).</summary>
            private bool HeldTarget(in HeldReq q, out float3 wrist, out float4 rot)
            {
                wrist = q.Wrist; rot = q.Rot;
                if (q.Mode != 1) return true;
                var rh = Bone(NRH);
                if (rh < 0) return false;
                var r = Rig[rh];
                var wPos = CM.Point(r.WM, q.WeaponPos);
                var wRot = CM.QMul(r.WR, q.WeaponRot);
                var centre = CM.Add(wPos, CM.Rotate(wRot, q.GripOff));
                rot = CM.QMul(CM.QMul(wRot, q.PalmInWeapon), q.InvFrame);
                wrist = CM.Sub(centre, CM.Rotate(rot, q.CentreScaled));
                return true;
            }

            /// <summary>One side's held requests in the order the fight applies them (Limbs.cs Hand.Reach_ each: TwoBone.Solve from the
            /// shoulder to the wrist, blended from the pose by the weight, the hand turned to its grip); the last one's elbow on the
            /// natural plane (its pole's, else the pose's) first, then turned about the shoulder-wrist line by 5, -5, 10 .. -30 degrees,
            /// the first plane whose arm clears the body as posed now (Deep) taken, else the least deep one (counted).
            /// <paramref name="cleared"/>: the clip's arm was cleared this frame (the hold under its full weight).</summary>
            private void SolveSide(BodySkin.Part first, int a, int b, int side, bool cleared, float dt)
            {
                int upper = U(first), lower = Lo(first), hand = H(first);
                if (upper < 0 || lower < 0 || hand < 0) return;
                var last = -1;
                for (var s = a; s <= b; s++) if (Held[s].On != 0 && Held[s].W > 1e-4f) last = s;
                if (last < 0) return;
                for (var s = a; s < last; s++)
                {
                    var q0 = Held[s];
                    if (q0.On == 0 || q0.W <= 1e-4f) continue;
                    if (!HeldTarget(q0, out var w0, out var r0)) return;
                    ReachArm(first, upper, lower, hand, w0, r0, q0, 0f);
                }
                var q = Held[last];
                if (!HeldTarget(q, out var wrist, out var rot)) return;
                int from = Sk.Begin(first), to = Sk.End(first + 2);
                Keep(upper, lower, from, to, 2);
                var h0 = Rot(hand);
                var best = float.MaxValue; var bestDeg = 0f; var tried = 0; var found = false; var deg = 0f; var deep = 0f;
                // (2026-12-27, docs/qa/picks/lower6.txt) A long gun's hold that goes on: its elbow goes on from the plane it had. Looked for afresh every frame, the nearest clear plane to the natural one was now on the one side of the body's bulge and now on
                // the other: a man taking aim had his elbow thrown round by 28 degrees and back once in every breath, twelve others by 10 to 40, and one by 48 as he let his gun down.
                var at = side == 0 ? St.HeldAtR : St.HeldAtL; var was = side == 0 ? St.HeldPlaneR : St.HeldPlaneL;
                var goesOn = S.HeldKeep != 0 && I.Again == 0 && at > last;
                // (the hold above it has gone: this one was solved under it, in its natural plane)
                if (goesOn && at > last + 1) was = 0f;
                if (goesOn && S.HeldKeep == 2)
                {
                    // (club pick 11, docs/qa/picks/club11.txt) On the two-handed club: the search asks for 9 mm of air, and where no plane has them, or now one side has and now the other, a hair threw the elbow
                    // from one end of the search to the other, frame by frame. It goes on from the plane it had and keeps it as long as the arm is not at the skin: air is not worth a move that is seen.
                    deg = was; deep = Plane(first, upper, lower, hand, from, to, h0, wrist, rot, q, was, ref tried);
                    if (deep <= 0f)
                    {
                        // all the air there is: back towards the natural plane, as a push is let go of, as long as that has it too
                        if (was != 0f)
                        {
                            var back = CM.MoveTowards(was, 0f, S.Release * dt); var d = Plane(first, upper, lower, hand, from, to, h0, wrist, rot, q, back, ref tried);
                            if (d <= 0f) { deg = back; deep = d; } else deep = Plane(first, upper, lower, hand, from, to, h0, wrist, rot, q, was, ref tried);
                        }
                    }
                    else if (deep > HeldGive)
                    {
                        // at the skin: to the nearest plane that is not, the natural side first; if there is none, to the least deep, and only for what flesh and cloth do not give anyway
                        var want = was; var least = deep; var near = false; var home = was > 0f ? -1f : 1f; var no = was;
                        for (var k = 1; k <= 2 * (int)(ClubWide / 2.5f); k++)
                        {
                            var by = ((k & 1) == 1 ? home : -home) * 5f; var before = was + by * ((k + 1) / 2 - 1); var g = before + by;
                            if (CM.Abs(g) > ClubWide) { if (CM.Abs(before) >= ClubWide) continue; g = CM.Clamp(g, -ClubWide, ClubWide); }
                            var d = Plane(first, upper, lower, hand, from, to, h0, wrist, rot, q, g, ref tried);
                            if (d <= HeldGive) { want = g; no = before; near = true; break; }
                            if (d < least) { least = d; want = g; }
                        }
                        for (var k = 0; near && k < 2; k++)
                        {
                            var half = (want + no) * 0.5f;
                            if (Plane(first, upper, lower, hand, from, to, h0, wrist, rot, q, half, ref tried) <= HeldGive) want = half; else no = half;
                        }
                        // (a near one is reached with the hands, which are fast in a blow; a far one, and the least deep, at the long gun's pace: a reading that is wrong for a frame moves it by 5 degrees)
                        var pace = near ? (CM.Abs(want - was) <= 15f ? ClubRate : HeldRate) : deep - least > ClubLeast ? HeldRate : 0f;
                        deg = CM.MoveTowards(was, want, pace * dt); deep = Plane(first, upper, lower, hand, from, to, h0, wrist, rot, q, deg, ref tried);
                    }
                    found = deep <= HeldGive;
                }
                else if (goesOn)
                {
                    deg = was; deep = Plane(first, upper, lower, hand, from, to, h0, wrist, rot, q, was, ref tried);
                    if (deep <= 0f)
                    {
                        // clear: back towards the natural plane, as a push is let go of, as long as that is clear too
                        found = true;
                        if (was != 0f)
                        {
                            var back = CM.MoveTowards(was, 0f, S.Release * dt); var d = Plane(first, upper, lower, hand, from, to, h0, wrist, rot, q, back, ref tried);
                            if (d <= 0f) { deg = back; deep = d; } else deep = Plane(first, upper, lower, hand, from, to, h0, wrist, rot, q, was, ref tried);
                        }
                    }
                    else
                    {
                        // not clear: to the clear plane nearest to where it was, the natural side first; if there is none, to the least deep, at an easy pace where that is only a hair less
                        var want = was; var least = deep; var clear = false; var home = was > 0f ? -1f : 1f; var no = was;
                        for (var k = 1; k <= 24; k++)
                        {
                            var by = ((k & 1) == 1 ? home : -home) * 5f; var before = was + by * ((k + 1) / 2 - 1); var g = before + by;
                            if (CM.Abs(g) > 30f) { if (CM.Abs(before) >= 30f) continue; g = CM.Clamp(g, -30f, 30f); }   // (the last step ends at the search's own bound)
                            var d = Plane(first, upper, lower, hand, from, to, h0, wrist, rot, q, g, ref tried);
                            if (d <= 0f) { want = g; no = before; clear = true; break; }
                            if (d < least) { least = d; want = g; }
                        }
                        // (no more of the last step than it needs)
                        for (var k = 0; clear && k < 2; k++)
                        {
                            var half = (want + no) * 0.5f;
                            if (Plane(first, upper, lower, hand, from, to, h0, wrist, rot, q, half, ref tried) <= 0f) want = half; else no = half;
                        }
                        deg = CM.MoveTowards(was, want, (clear || deep - least > WayKeep ? HeldRate : S.Release) * dt); deep = Plane(first, upper, lower, hand, from, to, h0, wrist, rot, q, deg, ref tried); found = deep <= 0f;
                    }
                }
                else for (var k = 0; k < (S.HeldKeep == 2 ? 19 : 13); k++)   // (to 30 degrees either side; on the club to ClubWide)
                {
                    deg = k == 0 ? 0f : ((k + 1) / 2) * 5f * ((k & 1) == 1 ? 1f : -1f);
                    deep = Plane(first, upper, lower, hand, from, to, h0, wrist, rot, q, deg, ref tried);
                    if (deep <= 0f) { found = true; break; }
                    if (deep < best) { best = deep; bestDeg = deg; }
                }
                if (!found)
                {
                    if (!goesOn)
                    {
                        Back(upper, lower, from, to, 2); SetRot(hand, h0);
                        ReachArm(first, upper, lower, hand, wrist, rot, q, bestDeg);
                        deg = bestDeg; deep = best;
                    }
                    // (a hold on its way, 2026-12-26) A hold coming on or going off is a blend of two poses, each clear of the body; the way between them
                    // need not be, and no plane of the elbow clears it: a woman taking her long gun back after a throw had her elbow 1.5-2.5 cm in her
                    // side for two to four frames (docs/COMBAT_ROOT_CAUSE.md 29). Until the hand is on its grip the arm gives way as any other does,
                    // less and less over the last quarter.
                    if (q.W < 0.9999f)
                    {
                        var share = CM.Clamp01((1f - q.W) * 4f);
                        // (it gives way to the body, not to the margin of air round it: whole from the depth flesh and cloth give, less above; pick 14)
                        share *= CM.Clamp01((deep + HeldAir) / 0.005f);
                        for (var pass = 0; pass < 3; pass++)
                        {
                            var r = SkinNeed(upper, first);
                            if (r.x <= 0.01f) break;
                            TurnArm(upper, first, r.x * share, r.yzw);
                        }
                    }
                }
                var o = OHeld + side * 4;
                OutF[o] = tried; OutF[o + 1] = deg; OutF[o + 2] = found ? 1f : 0f; OutF[o + 3] = deep * 100f;
                OutI[IHeld + side] = 1;
                if (side == 0) { St.HeldAtR = last + 1; St.HeldPlaneR = deg; } else { St.HeldAtL = last + 1; St.HeldPlaneL = deg; }
                // (no push of the clip's arm carried over a full hold; under it the clip's arm was cleared this frame, its push carried as any arm's)
                if (!cleared) { if (side == 0) St.AngleR = 0f; else St.AngleL = 0f; }
            }

            /// <summary>How fast a held elbow may leave the place it had (degrees/s): one step of the search in a sixtieth of a second.</summary>
            private const float HeldRate = 300f;
            // (the two-handed club, club pick 11) m of the 9 mm of air a held arm may use up before its elbow moves (3 are left to the skin); m deeper than the least deep plane; deg/s
            private const float HeldGive = 0.006f, ClubLeast = 0.005f, ClubRate = 900f;
            // (club pick 16) and how far to either side of its natural plane the elbow is looked for there (degrees)
            private const float ClubWide = 45f;

            /// <summary>The held arm with its elbow's plane turned by <paramref name="deg"/>, from the pose it was found in, and how deep it is there.</summary>
            private float Plane(BodySkin.Part first, int upper, int lower, int hand, int from, int to, float4 h0, float3 wrist, float4 rot, in HeldReq q, float deg, ref int tried)
            {
                if (tried > 0) { Back(upper, lower, from, to, 2); SetRot(hand, h0); }
                ReachArm(first, upper, lower, hand, wrist, rot, q, deg);
                tried++;
                return Deep(first, q.Crouched != 0, q.W < 0.9999f);
            }

            /// <summary>The clear air a held arm's search asks for: <see cref="ArmClearance.AimAir"/> as far as a long gun's aim is held (its raise, aim,
            /// shot, burst and lower: the aim hold's own weight, and on the way down what is left of it), the moving arm's margin in every other hold.</summary>
            private float HeldAir => CM.Lerp(S.SkinMargin + S.MoveMargin, S.AimAir, Held[2].On != 0 ? CM.Clamp01(Held[2].W) : Held[0].On != 0 ? CM.Clamp01(Held[0].Aims) : 0f);

            /// <summary>((a') item 1, ruled 2026-12-19) How far the arm stands past the clearance's margin in the body as posed now (m;
            /// <= 0 clear), read over the arm the gate's C1 reads (MotionProbe: the hand, the forearm and the upper arm's part by the
            /// elbow, from 0.65 of the way from the shoulder in the avatar's neutral pose, the gate's own exclusion; the same points
            /// chosen once a person the same way, BodySkin.ArmLowFlag) at every one of the arm's skin points (no sampling), against
            /// the body's drawn surface (BodySkin's depth: the torso's and thighs' own triangles, RBS6, the gate's).
            /// <paramref name="withHand"/> false at the hold's full weight: ReachArm then puts the hand on its target whatever the
            /// plane, so no plane moves it (its depth is the target's, a hold's). Crouched, a point on a thigh's top (its normal up
            /// past 0.5) keeps the skin's and the movement's margin, taking aim too: let sit at the surface (until 2026-12-26, the triceps
            /// on the knee) the forearm was called clear and drawn up to 1.2 cm in the thigh (docs/qa/picks/crouch7.txt).</summary>
            private float Deep(BodySkin.Part first, bool crouched, bool withHand)
            {
                int from = Sk.Begin(first), to = withHand ? Sk.End(first + 2) : Sk.Begin(first + 2), fore = Sk.Begin(first + 1);
                Sk.DepthRange(from, to);
                var worst = float.MinValue;
                for (var i = from; i < to; i++)
                {
                    if (i < fore && (Sk.Flags[i] & BodySkin.ArmLowFlag) == 0) continue;
                    if (!Sk.Got(i, out var d, out var n)) continue;
                    var limit = -HeldAir;
                    if (crouched && n.y > 0.5f) { var bp = Sk.PartOf(Sk.Near); if (bp == BodySkin.Part.ThighL || bp == BodySkin.Part.ThighR) limit = -(S.SkinMargin + S.MoveMargin); }
                    if (d - limit > worst) worst = d - limit;
                }
                return worst == float.MinValue ? -1f : worst;
            }

            /// <summary>Limbs.cs TwoBone.Solve and Hand.Reach_ on the rig (the arm's skin points turned with it), the elbow's plane
            /// turned by <paramref name="planeDeg"/> about the shoulder-wrist line.</summary>
            private void ReachArm(BodySkin.Part first, int upper, int lower, int hand, float3 target, float4 handRot, in HeldReq q, float planeDeg)
            {
                float3 a = Pos(upper), b = Pos(lower), c = Pos(hand);
                var lab = CM.Mag(CM.Sub(b, a)); var lbc = CM.Mag(CM.Sub(c, b));
                if (lab < 1e-5f || lbc < 1e-5f) return;
                var to = CM.Sub(target, a);
                var dist = CM.Clamp(CM.Mag(to), CM.Abs(lab - lbc) + 1e-4f, lab + lbc - 1e-4f);
                var dir = CM.SqrMag(to) > 1e-10f ? CM.Norm(to) : CM.Norm(CM.Sub(c, a));
                var cosA = CM.Clamp((lab * lab + dist * dist - lbc * lbc) / (2f * lab * dist), -1f, 1f);
                var along = lab * cosA; var height = lab * CM.Sqrt(CM.Max(0f, 1f - cosA * cosA));
                var bend = CM.ProjectOnPlane(CM.Sub(q.HasPole != 0 ? q.Pole : b, a), dir);
                if (CM.SqrMag(bend) < 1e-8f) bend = CM.ProjectOnPlane(CM.Sub(b, a), dir);
                if (CM.SqrMag(bend) < 1e-8f) bend = CM.ProjectOnPlane(new float3(0f, -1f, 0f), dir);
                bend = CM.Norm(bend);
                if (planeDeg != 0f) bend = CM.Rotate(CM.AngleAxis(planeDeg, dir), bend);
                var elbow = CM.Add(CM.Add(a, CM.Mul(dir, along)), CM.Mul(bend, height));
                float4 u0 = Rot(upper), l0 = Rot(lower);
                var qU = CM.FromToRotation(CM.Sub(b, a), CM.Sub(elbow, a));
                var uS = CM.QMul(qU, u0);
                var nb = CM.Add(a, CM.Rotate(qU, CM.Sub(b, a))); var nc = CM.Add(a, CM.Rotate(qU, CM.Sub(c, a)));
                var lS = CM.QMul(CM.FromToRotation(CM.Sub(nc, nb), CM.Sub(CM.Add(a, CM.Mul(dir, dist)), nb)), CM.QMul(qU, l0));
                var uF = q.W < 0.9999f ? CM.Slerp(u0, uS, q.W) : uS;
                var lF = q.W < 0.9999f ? CM.Slerp(l0, lS, q.W) : lS;
                // (2026-12-28, docs/qa/picks/turn3.txt) On the club the arm's skin is read where these bones have it. Until then each bone took the points filed under it along, stiffly: from the
                // clip's arm to the hold's an elbow bends by tens of degrees, its corner hangs from both bones, and a point there was believed up to 2.7 cm from where it is drawn.
                // Every other hold (a long gun's above all) was measured and set by the stiff reading and keeps it: read as drawn, two men's elbows rose past the limit in the aim (turn2.txt).
                if (S.HeldKeep == 2)
                {
                    SetRot(upper, uF); SetRot(lower, lF); SetRot(hand, CM.Slerp(Rot(hand), handRot, q.W));
                    Sk.PoseArm(first);
                    return;
                }
                SetRot(upper, uF); Sk.Turn(Sk.Begin(first), Sk.End(first + 2), a, CM.QMul(uF, CM.Inverse(u0)));
                var l1 = Rot(lower);
                SetRot(lower, lF); Sk.Turn(Sk.Begin(first + 1), Sk.End(first + 2), Pos(lower), CM.QMul(lF, CM.Inverse(l1)));
                var h1 = Rot(hand); var hF = CM.Slerp(h1, handRot, q.W);
                SetRot(hand, hF); Sk.Turn(Sk.Begin(first + 2), Sk.End(first + 2), Pos(hand), CM.QMul(hF, CM.Inverse(h1)));
            }

            // ---------------------------------------------------------------- Flank (the weights; the blend shapes are the main thread's)
            private void Flank()
            {
                int lu = Bone(NLU), ll = Bone(NLL), ru = Bone(NRU), rl = Bone(NRL);
                // (none set: Flank returns before it sets the skin's or the renderers' weights)
                if (I.HasNeck == 0 || lu < 0 || ll < 0 || ru < 0 || rl < 0) { OutF[OFlank] = -1f; OutF[OFlank + 1] = -1f; return; }
                var down = CM.Norm(CM.Sub(I.Hips, I.Neck));
                var ahead = CM.ProjectOnPlane(I.Forward, down);
                ahead = CM.SqrMag(ahead) > 1e-6f ? CM.Norm(ahead) : I.Forward;
                var wl = FlankWeight(Pos(lu), Pos(ll), down, ahead); var wr = FlankWeight(Pos(ru), Pos(rl), down, ahead);
                Sk.FlankL = wl; Sk.FlankR = wr;
                OutF[OFlank] = wl; OutF[OFlank + 1] = wr;
            }
            private float FlankWeight(float3 u, float3 l, float3 down, float3 ahead)
            {
                var arm = CM.Sub(l, u);
                var w = 1f - CM.SmoothStep(0f, 1f, CM.InverseLerp(S.FlankFull, S.FlankNone, CM.Angle(arm, down)));
                var swing = CM.Abs(CM.Atan2(CM.Dot(arm, ahead), CM.Max(1e-4f, CM.Dot(arm, down))) * CM.Rad2Deg);
                return w * (1f - CM.SmoothStep(0f, 1f, CM.InverseLerp(S.SwingFull, S.SwingNone, swing)));
            }

            // ---------------------------------------------------------------- the turns
            private void TurnArm(int upper, BodySkin.Part first, float degrees, float3 axis)
            {
                if (CM.Abs(degrees) <= 0.001f || CM.SqrMag(axis) < 1e-8f) return;
                var q = CM.AngleAxis(degrees, CM.Norm(axis));
                SetRot(upper, CM.QMul(q, Rot(upper)));
                Sk.Turn(Sk.Begin(first), Sk.End(first + 2), Pos(upper), q);
            }
            private void TurnForearm(int lower, BodySkin.Part first, float degrees, float3 axis)
            {
                if (CM.Abs(degrees) <= 0.001f || CM.SqrMag(axis) < 1e-8f) return;
                var q = CM.AngleAxis(degrees, CM.Norm(axis));
                SetRot(lower, CM.QMul(q, Rot(lower)));
                Sk.Turn(Sk.Begin(first + 1), Sk.End(first + 2), Pos(lower), q);
            }

            // ---------------------------------------------------------------- Keep / Back
            /// <summary>(<see cref="ArmClearance.LooseHang"/>)</summary>
            private void Drape(BodySkin.Part first)
            {
                int upper = U(first), lower = Lo(first);
                if (S.TraceStages != 0) OutF[ODrapeDeg + (first == BodySkin.Part.UpperArmL ? 0 : 1)] = 0f;
                if (upper < 0 || lower < 0 || Sk.CutOn == 0) return;
                var down = new float3(0f, -1f, 0f);
                var ua = CM.Sub(Pos(lower), Pos(upper)); var over = CM.Angle(ua, down) - LooseHang; var ax = CM.Cross(ua, down);
                if (over <= 0f || CM.SqrMag(ax) < 1e-8f) return;
                int from = Sk.Begin(first), to = Sk.End(first + 2);
                Sk.CutOn = 0; Sk.Forget(from, to); Keep(upper, lower, from, to, 2);
                for (var k = 0; k < 4; k++)
                {
                    TurnArm(upper, first, over * (1f - 0.25f * k), ax);
                    if (SkinNeed(upper, first, false, true, S.ElbowFirst != 0 && S.ElbowForearm != 0).x <= 0.01f) { if (S.TraceStages != 0) OutF[ODrapeDeg + (first == BodySkin.Part.UpperArmL ? 0 : 1)] = over * (1f - 0.25f * k); break; }
                    Back(upper, lower, from, to, 2);
                }
                Sk.CutOn = 1; Sk.Forget(from, to);
            }

            private void Keep(int upper, int lower, int from, int to, int slot)
            {
                KeptRot[slot * 2] = Rot(upper); KeptRot[slot * 2 + 1] = Rot(lower);
                var n = to - from;
                for (var i = 0; i < n && i < SlotLen; i++) { KeptP[slot * SlotLen + i] = Sk.P[from + i]; KeptN[slot * SlotLen + i] = Sk.Nn[from + i]; }
            }
            private void Back(int upper, int lower, int from, int to, int slot)
            {
                SetRot(upper, KeptRot[slot * 2]); SetRot(lower, KeptRot[slot * 2 + 1]);
                var n = to - from;
                for (var i = 0; i < n && i < SlotLen; i++) { Sk.P[from + i] = KeptP[slot * SlotLen + i]; Sk.Nn[from + i] = KeptN[slot * SlotLen + i]; }
            }

            // ---------------------------------------------------------------- Gap, Give, HandGap
            private float Gap(int from, int to, int stride, float far, bool hasWithin = false, float3 within = default, float radius = 0f, float soft = 0f)
            {
                var gap = float.MaxValue;
                St.GapArm = St.GapBody = -1;
                Sk.DepthRange(from, to, stride);
                for (var i = from; i < to; i += stride)
                {
                    if (hasWithin && CM.SqrMag(CM.Sub(Sk.P[i], within)) > radius * radius) continue;
                    if (!Sk.Got(i, out var d, out var cn)) continue;
                    var g = -d + (soft > 0f ? Give(i, cn, soft, S.SleeveGive) : 0f);
                    if (g < gap) { gap = g; St.GapArm = i; St.GapBody = Sk.Near; }
                }
                return gap == float.MaxValue ? far : gap;
            }
            private float Give(int i, float3 n, float cloth, float sleeve)
            {
                var g = 0f;
                var near = Sk.Near;
                if (cloth > 0f && near >= 0) g += cloth * Sk.OffAt(near) * CM.Max(0f, CM.Dot(Sk.Nn[near], n));
                var s = -CM.Dot(Sk.Nn[i], n);
                if (sleeve > 0f) g += Sk.OffAt(i) * (s >= 0f ? sleeve * s : s);
                return CM.Min(g, Sk.Loose(i) || near >= 0 && Sk.Loose(near) ? Sk.CutOn == 0 ? float.MaxValue : LooseMost : 0f);
            }
            private float HandGap(BodySkin.Part first)
            {
                var g = Gap(Sk.Begin(first + 2), Sk.End(first + 2), 2, float.MaxValue);
                var left = first == BodySkin.Part.UpperArmL;
                DiagAt(left ? 2 : 6, St.GapArm); DiagAt(left ? 3 : 7, St.GapBody);
                return g < float.MaxValue ? g : -1f;
            }

            // ---------------------------------------------------------------- RestArm (UpperFirst)
            private bool Place(int side, BodySkin.Part first, float front, float3 S_, float l2, float reach, float3 outward, float3 hipP, float3 leg, BodySkin.Part thigh,
                bool fromElbow, float3 elbowPlaced, out float3 at, out float off)
            {
                var dir = CM.Norm(CM.Rotate(CM.AngleAxis(-side * front, new float3(0f, 1f, 0f)), outward));
                var wristY = fromElbow ? elbowPlaced.y - l2 * 0.97f : S_.y - reach * 0.985f;
                at = float3.zero; off = float.MaxValue;
                var any = false;
                for (var pass = 0; pass < 2; pass++)
                {
                    var t = CM.Clamp01((wristY - 0.08f - hipP.y) / CM.Min(-1e-3f, leg.y));
                    var axis = CM.Add(hipP, CM.Mul(leg, t));
                    var surf = float.MinValue;
                    surf = Look(Sk.Begin(thigh), Sk.End(thigh), false, wristY, axis, dir, outward, surf);
                    surf = Look(Sk.Begin(BodySkin.Part.Torso), Sk.End(BodySkin.Part.Torso), true, wristY, axis, dir, outward, surf);
                    if (surf == float.MinValue) break;
                    any = true;
                    var adapt = side < 0 ? St.AdaptL : St.AdaptR;
                    Diag(side < 0 ? 4 : 10, adapt * 100f); Diag(side < 0 ? 5 : 11, surf * 100f);
                    var flat = CM.Add(new float3(axis.x, 0f, axis.z), CM.Mul(dir, surf + 0.015f + S.SkinGap + adapt));
                    if (fromElbow)
                    {
                        float hx = flat.x - elbowPlaced.x, hz = flat.z - elbowPlaced.z;
                        var he = CM.Sqrt(hx * hx + hz * hz);   // (Vector2.magnitude)
                        var heMax = l2 * CM.Sin(S.HangMax * CM.Deg2Rad);
                        if (he > heMax) { var ef = new float3(elbowPlaced.x, 0f, elbowPlaced.z); flat = CM.Add(ef, CM.Mul(CM.Norm(CM.Sub(flat, ef)), heMax)); he = heMax; }
                        wristY = elbowPlaced.y - CM.Sqrt(CM.Max(0.2f * l2 * l2, l2 * l2 - he * he));
                        at = new float3(flat.x, wristY, flat.z);
                        off = he;
                        continue;
                    }
                    float sx = flat.x - S_.x, sz = flat.z - S_.z;
                    var h = CM.Sqrt(sx * sx + sz * sz);   // (Vector2.magnitude)
                    var hMax = reach * CM.Sin(S.RestReachMax * CM.Deg2Rad);
                    if (h > hMax) { var sf = new float3(S_.x, 0f, S_.z); flat = CM.Add(sf, CM.Mul(CM.Norm(CM.Sub(flat, sf)), hMax)); h = hMax; }
                    wristY = S_.y - CM.Sqrt(CM.Max(0.04f * reach * reach, reach * reach - h * h));
                    at = new float3(flat.x, wristY, flat.z);
                    off = h;
                }
                return any;
            }
            private float Look(int lo, int hi, bool lowOnly, float wristY, float3 axis, float3 dir, float3 outward, float surf)
            {
                for (var i = lo; i < hi; i++)
                {
                    if (lowOnly && !Sk.Low(i)) continue;
                    var p = Sk.P[i];
                    if (p.y > wristY + 0.02f || p.y < wristY - 0.19f) continue;
                    var o = CM.Sub(p, axis); o.y = 0f;
                    if (CM.Dot(o, dir) <= 0f || CM.Dot(o, outward) < -0.02f) continue;
                    surf = CM.Max(surf, CM.Dot(o, dir));
                }
                return surf;
            }

            private void RestArm(int side, BodySkin.Part first, float w)
            {
                int upper = U(first), lower = Lo(first), hand = H(first);
                if (w <= 0.001f || upper < 0 || lower < 0 || hand < 0) return;
                var hasLeg = side < 0 ? I.HasLegsL : I.HasLegsR;
                if (hasLeg == 0) return;
                var hipP = side < 0 ? I.TL : I.TR; var kneeP = side < 0 ? I.KL : I.KR;
                if (float.IsNaN(St.FlexVar)) return;   // (set on the main thread from the person's name, as the managed step does)
                var S_ = Pos(upper); var E = Pos(lower); var W_ = Pos(hand);
                var l1 = CM.Mag(CM.Sub(E, S_)); var l2 = CM.Mag(CM.Sub(W_, E));
                if (l1 < 0.05f || l2 < 0.05f) return;
                int lu = Bone(NLU), ru = Bone(NRU);
                var yaw = lu >= 0 && ru >= 0 ? CM.SignedAngle(I.Right, CM.ProjectOnPlane(CM.Sub(Pos(ru), Pos(lu)), new float3(0f, 1f, 0f)), new float3(0f, 1f, 0f)) : 0f;
                var turn = CM.AngleAxis(CM.Clamp(yaw, -45f, 45f), new float3(0f, 1f, 0f));
                var fwd = CM.Rotate(turn, I.Forward); var outward = CM.Rotate(turn, Outward(side));
                var poleOut = side < 0 ? St.PoleOutL : St.PoleOutR;
                var flexAdd = side < 0 ? St.FlexAddL : St.FlexAddR;
                var flex = CM.Clamp(S.RestFlex + St.FlexVar + flexAdd, 6f, 32f) * CM.Deg2Rad;
                var reach = CM.Sqrt(l1 * l1 + l2 * l2 + 2f * l1 * l2 * CM.Cos(flex));
                var leg = CM.Sub(kneeP, hipP);
                var thigh = side < 0 ? BodySkin.Part.ThighL : BodySkin.Part.ThighR;
                var baseFront = CM.Clamp(S.RestFront + St.FrontVar, 0f, 30f);
                var frontNow = side < 0 ? St.FrontL : St.FrontR;
                if (float.IsNaN(frontNow)) frontNow = baseFront;
                var best = frontNow; var bestH = Place(side, first, frontNow, S_, l2, reach, outward, hipP, leg, thigh, false, float3.zero, out _, out var hNow) ? hNow : float.MaxValue;
                for (var c = 0; c < 3; c++)
                {
                    var cand = CM.Min(S.RestFrontMax, baseFront + c * 30f);
                    if (CM.Abs(cand - frontNow) < 1f) continue;
                    if (Place(side, first, cand, S_, l2, reach, outward, hipP, leg, thigh, false, float3.zero, out _, out var hc) && hc < bestH - 0.005f) { best = cand; bestH = hc; }
                }
                frontNow = CM.MoveTowards(frontNow, best, Ease(S.FrontRate * I.Dt));
                if (side < 0) { St.FrontL = frontNow; St.WantGapL = S.SkinGap; } else { St.FrontR = frontNow; St.WantGapR = S.SkinGap; }
                var found = Place(side, first, frontNow, S_, l2, reach, outward, hipP, leg, thigh, false, float3.zero, out _, out _);
                if (!found) { StorePole(side, poleOut, flexAdd); return; }
                var abd = side < 0 ? St.AbdL : St.AbdR;
                var back = side < 0 ? St.BackL : St.BackR;
                if (float.IsNaN(abd)) abd = S.AbdStart;
                var ua = UpperDir(abd, back, fwd, outward);
                var elbowPlaced = CM.Add(S_, CM.Mul(ua, l1));
                if (!Place(side, first, frontNow, S_, l2, reach, outward, hipP, leg, thigh, true, elbowPlaced, out var wristE, out _))
                { StoreAbd(side, abd, back); StorePole(side, poleOut, flexAdd); return; }
                var bendNow = CM.Angle(ua, CM.Sub(wristE, elbowPlaced));
                var bendWant = CM.Max(S.BendMin, CM.Min(S.BendMax - 4f, S.RestFlex + St.FlexVar - 5f));
                if (w > 0.99f)
                {
                    if (bendNow < bendWant) back = CM.Min(S.BackMax, back + S.BackRate * I.Dt);
                    else if (bendNow > bendWant + 4f) back = CM.Max(0f, back - S.BackRate * I.Dt);
                }
                StoreAbd(side, abd, back);
                UpperFirstArm(upper, lower, hand, side, first, w, S_, E, l1, l2, wristE, fwd, outward, ua, ref abd);
                StoreAbd(side, abd, back);
                Diag(side < 0 ? 4 : 10, back);
                StorePole(side, poleOut, flexAdd);
            }
            private void StoreAbd(int side, float abd, float back) { if (side < 0) { St.AbdL = abd; St.BackL = back; } else { St.AbdR = abd; St.BackR = back; } }
            private void StorePole(int side, float poleOut, float flexAdd) { if (side < 0) { St.PoleOutL = poleOut; St.FlexAddL = flexAdd; } else { St.PoleOutR = poleOut; St.FlexAddR = flexAdd; } }

            private float3 UpperDir(float abd, float back, float3 fwd, float3 outward)
            {
                var ra = abd * CM.Deg2Rad; var rf = (S.UpperForward - back) * CM.Deg2Rad;
                var ua = CM.Add(CM.Mul(new float3(0f, -1f, 0f), CM.Cos(ra)), CM.Mul(outward, CM.Sin(ra)));
                return CM.Norm(CM.Add(CM.Mul(ua, CM.Cos(rf)), CM.Mul(fwd, CM.Sin(rf))));
            }

            private void UpperFirstArm(int upper, int lower, int hand, int side, BodySkin.Part first, float w,
                float3 S_, float3 E, float l1, float l2, float3 wrist, float3 fwd, float3 outward, float3 ua, ref float abd)
            {
                var elbowAt = CM.Add(S_, CM.Mul(ua, l1));
                var fa = CM.Sub(wrist, elbowAt);
                fa = CM.SqrMag(fa) > 1e-6f ? CM.Norm(fa) : new float3(0f, -1f, 0f);
                var bendMin = CM.Max(S.BendMin, CM.Min(S.BendMax - 4f, S.RestFlex + St.FlexVar - 5f));
                var fwdPerp = CM.Norm(CM.ProjectOnPlane(fwd, ua));
                var backNow = side < 0 ? St.BackL : St.BackR;
                if (backNow >= S.BackMax - 0.01f)
                    for (var k = 0; k < 40 && CM.Angle(ua, fa) < bendMin; k++) fa = CM.Norm(CM.RotateTowards(fa, fwdPerp, CM.Deg2Rad, 0f));
                var bend = CM.Angle(ua, fa);
                if (bend > S.BendMax) fa = CM.Norm(CM.RotateTowards(fa, ua, (bend - S.BendMax) * CM.Deg2Rad, 0f));
                if (CM.Angle(fa, new float3(0f, -1f, 0f)) > S.HangMax) fa = CM.Norm(CM.RotateTowards(new float3(0f, -1f, 0f), fa, S.HangMax * CM.Deg2Rad, 0f));
                var dU = CM.Slerp(CM.Identity, CM.FromToRotation(CM.Sub(E, S_), CM.Sub(elbowAt, S_)), w);
                CM.ToAngleAxis(dU, out var aU, out var axU);
                if (aU > 0.01f && CM.SqrMag(axU) > 0.5f) TurnArm(upper, first, aU, axU);
                var E2 = Pos(lower); var W2 = Pos(hand);
                var dL = CM.Slerp(CM.Identity, CM.FromToRotation(CM.Sub(W2, E2), CM.Mul(fa, l2)), w);
                CM.ToAngleAxis(dL, out var aL, out var axL);
                if (aL > 0.01f && CM.SqrMag(axL) > 0.5f) TurnForearm(lower, first, aL, axL);
                PalmIn(lower, hand, side, first, w);
                HangHand(hand, side, first, w, fwd, outward);
                SetHand(first, w, outward);
                if (w < 0.99f) return;
                var gapU = Gap(Sk.Begin(first), Sk.End(first), 1, 0.08f, false, default, 0f, S.ClothGive);
                int holdArm = St.GapArm, holdBody = St.GapBody;
                var gapF = Gap(Sk.Begin(first + 1), Sk.End(first + 1), 1, 0.08f, true, Pos(lower), 0.08f, S.ClothGive);
                if (gapU <= gapF) { St.GapArm = holdArm; St.GapBody = holdBody; }
                var gapE = CM.Min(gapU, gapF);
                if (S.TraceStages != 0) HoldDiag(side, S_, Pos(lower), gapE);
                var dt = I.Dt;
                if (gapE < S.ElbowRest) abd = CM.Min(S.AbdMax, abd + S.AbdRate * dt);
                else if (gapE > S.ElbowRest + 0.01f) abd = CM.Max(S.AbdMin, abd - 0.5f * S.AbdRate * dt);
                Diag(side < 0 ? 12 : 13, abd); Diag(side < 0 ? 14 : 15, CM.Angle(CM.Sub(Pos(hand), Pos(lower)), new float3(0f, -1f, 0f)));
            }

            private void HoldDiag(int side, float3 shoulder, float3 elbow, float gap)
            {
                var o = side < 0 ? 0 : 4;
                if (St.GapArm < 0 || St.GapBody < 0) { OutF[OHold + o] = -1f; OutF[OHold + o + 1] = -1f; OutF[OHold + o + 2] = 0f; OutF[OHold + o + 3] = gap * 100f; return; }
                var p = Sk.P[St.GapArm];
                var part = Sk.PartOf(St.GapArm);
                var ua = CM.Sub(elbow, shoulder);
                OutF[OHold + o] = part == BodySkin.Part.UpperArmL || part == BodySkin.Part.UpperArmR
                    ? CM.Clamp01(CM.Dot(CM.Sub(p, shoulder), ua) / CM.Max(1e-6f, CM.SqrMag(ua)))
                    : 1f + CM.Clamp01(CM.Mag(CM.Sub(p, elbow)) / 0.27f);
                var bp = Sk.PartOf(St.GapBody);
                OutF[OHold + o + 1] = bp == BodySkin.Part.Torso ? 0f : bp == BodySkin.Part.ThighL ? 1f : bp == BodySkin.Part.ThighR ? 2f : 3f;
                OutF[OHold + o + 2] = (Sk.P[St.GapBody].y - I.Hips.y) * 100f;
                OutF[OHold + o + 3] = gap * 100f;
                OutF[OHoldFlank + (side < 0 ? 0 : 1)] = Sk.FlankMove(St.GapBody) * 100f;
            }

            // ---------------------------------------------------------------- PalmIn, HangHand
            private void PalmIn(int lower, int hand, int side, BodySkin.Part first, float w)
            {
                int idx = Bone(side < 0 ? NLIdx : NRIdx), mid = Bone(side < 0 ? NLMid : NRMid), lit = Bone(side < 0 ? NLLit : NRLit), midD = Bone(side < 0 ? NLMidD : NRMidD);
                var now = side < 0 ? St.PalmL : St.PalmR;
                if (idx < 0 || mid < 0 || lit < 0) return;
                var n = CM.Cross(CM.Norm(CM.Sub(Pos(lit), Pos(idx))), CM.Norm(CM.Sub(Pos(mid), Pos(hand))));
                if (CM.SqrMag(n) < 1e-8f) return;
                n = CM.Norm(n);
                var probe = midD >= 0 ? Pos(midD) : CM.Add(Pos(mid), n);
                if (CM.Dot(CM.Sub(probe, Pos(mid)), n) < 0f) n = CM.Neg(n);
                var axis = CM.Sub(Pos(hand), Pos(lower));
                if (CM.SqrMag(axis) < 1e-6f) return;
                axis = CM.Norm(axis);
                var a = CM.ProjectOnPlane(n, axis); var b = CM.ProjectOnPlane(CM.Sub(CM.Mul(CM.Neg(Outward(side)), 0.8f), CM.Mul(I.Forward, 0.6f)), axis);
                if (CM.SqrMag(a) < 1e-6f || CM.SqrMag(b) < 1e-6f) return;
                var want = CM.Clamp(CM.SignedAngle(a, b, axis), -S.PalmMax, S.PalmMax) * w;
                now = CM.MoveTowards(now, want, Ease(S.PalmRate * I.Dt));
                if (side < 0) St.PalmL = now; else St.PalmR = now;
                if (CM.Abs(now) < 0.01f) return;
                TurnForearm(lower, first, 0.5f * now, axis);
                var q = CM.AngleAxis(0.5f * now, axis);
                SetRot(hand, CM.QMul(q, Rot(hand)));
                Sk.Turn(Sk.Begin(first + 2), Sk.End(first + 2), Pos(hand), q);
            }

            private void HangHand(int hand, int side, BodySkin.Part first, float w, float3 fwd, float3 outward)
            {
                if (S.HandHang <= 0f) return;
                var mid = Bone(side < 0 ? NLMid : NRMid);
                if (mid < 0) return;
                var hd = CM.ProjectOnPlane(CM.Sub(Pos(mid), Pos(hand)), fwd);
                var want = CM.ProjectOnPlane(CM.Sub(CM.Mul(new float3(0f, -1f, 0f), CM.Cos(S.HandTaper * CM.Deg2Rad)), CM.Mul(outward, CM.Sin(S.HandTaper * CM.Deg2Rad))), fwd);
                if (CM.SqrMag(hd) < 1e-6f || CM.SqrMag(want) < 1e-6f) return;
                var a = CM.Clamp(CM.SignedAngle(hd, want, fwd), -S.HandHang, S.HandHang) * w;
                if (CM.Abs(a) < 0.01f) return;
                var q = CM.AngleAxis(a, fwd);
                SetRot(hand, CM.QMul(q, Rot(hand)));
                Sk.Turn(Sk.Begin(first + 2), Sk.End(first + 2), Pos(hand), q);
            }

            // ---------------------------------------------------------------- SetHand, KeepHang, HandIn
            private void SetHand(BodySkin.Part first, float w, float3 outward)
            {
                if (w < 0.99f) return;
                int lower = Lo(first), hand = H(first), upperB = U(first);
                for (var pass = 0; pass < 2; pass++)
                {
                    var g = HandGap(first);
                    var far = g <= -0.5f;
                    var gapWant = (first == BodySkin.Part.UpperArmL ? St.ElbowTurnedL : St.ElbowTurnedR) != 0 ? CM.Max(S.SkinGap, S.ElbowMargin) : S.SkinGap;
                    var move = far ? -S.SetMax : CM.Clamp(gapWant - g, -S.SetMax, S.SetMax);
                    if (CM.Abs(move) < 0.002f) return;
                    var dir = outward;
                    if (!far && St.GapBody >= 0) { var n = Sk.Nn[St.GapBody]; n.y = 0f; if (CM.SqrMag(n) > 0.09f) dir = CM.Norm(n); }
                    var E = Pos(lower); var W_ = Pos(hand);
                    var upperDir = CM.Sub(E, Pos(upperB));
                    var moved = false;
                    var inBefore = SkinNeed(lower, first, true).x;
                    for (var si = 0; si < 3; si++)
                    {
                        var share = si == 0 ? 1f : si == 1 ? 0.5f : 0.25f;
                        var to = CM.Add(W_, CM.Mul(dir, move * share));
                        var q = CM.FromToRotation(CM.Sub(W_, E), CM.Sub(to, E));
                        CM.ToAngleAxis(q, out var a, out var ax);
                        if (a < 0.01f || CM.SqrMag(ax) < 0.5f) return;
                        if (CM.Angle(CM.Rotate(q, CM.Sub(W_, E)), new float3(0f, -1f, 0f)) > S.HangMax + 3f && CM.Angle(CM.Rotate(q, CM.Sub(W_, E)), new float3(0f, -1f, 0f)) > CM.Angle(CM.Sub(W_, E), new float3(0f, -1f, 0f))) return;
                        var bendTo = CM.Angle(upperDir, CM.Rotate(q, CM.Sub(W_, E)));
                        if (bendTo > S.BendMax + 5f && bendTo > CM.Angle(upperDir, CM.Sub(W_, E))) return;
                        if (bendTo < S.BendFloor && bendTo < CM.Angle(upperDir, CM.Sub(W_, E))) return;
                        TurnForearm(lower, first, a, ax);
                        var inAfter = SkinNeed(lower, first, true).x;
                        if (inAfter > CM.Min(0.5f, inBefore + 0.01f)) { TurnForearm(lower, first, -a, ax); continue; }
                        inBefore = inAfter;
                        moved = true;
                        break;
                    }
                    if (!moved) return;
                }
            }

            private void KeepHang(BodySkin.Part first)
            {
                int upper = U(first), lower = Lo(first), hand = H(first);
                if (upper < 0 || lower < 0 || hand < 0) return;
                var S_ = Pos(upper); var E = Pos(lower); var Hh = Pos(hand);
                var fa = CM.Sub(Hh, E); var l1 = CM.Mag(CM.Sub(E, S_)); var l2 = CM.Mag(fa);
                if (l1 < 0.05f || l2 < 0.05f) return;
                var hang = CM.Angle(fa, new float3(0f, -1f, 0f));
                var max = S.HangMax + 3f;
                if (hang <= max) return;
                var lean = new float3(fa.x, 0f, fa.z);
                if (CM.SqrMag(lean) < 1e-6f) return;
                var move = l2 * (CM.Sin(hang * CM.Deg2Rad) - CM.Sin(max * CM.Deg2Rad));
                var axis = CM.Cross(CM.Sub(E, S_), CM.Norm(lean));
                if (CM.SqrMag(axis) < 1e-8f) return;
                var turn = CM.Min(10f, move / l1 * CM.Rad2Deg);
                var inBefore = SkinNeed(upper, first, false, true, true).x;
                TurnArm(upper, first, turn, axis);
                var E2 = Pos(lower); var W2 = Pos(hand);
                CM.ToAngleAxis(CM.FromToRotation(CM.Sub(W2, E2), CM.Sub(Hh, E2)), out var a, out var ax);
                if (a > 0.01f && CM.SqrMag(ax) > 0.5f) TurnForearm(lower, first, a, ax);
                if (CM.Angle(CM.Sub(Pos(lower), Pos(upper)), CM.Sub(Pos(hand), Pos(lower))) < S.BendFloor
                    || SkinNeed(upper, first, false, true, true).x > inBefore + 0.05f)
                {
                    if (a > 0.01f && CM.SqrMag(ax) > 0.5f) TurnForearm(lower, first, -a, ax);
                    TurnArm(upper, first, -turn, axis);
                }
            }

            private void HandIn(BodySkin.Part first)
            {
                var hand = H(first);
                if (S.HandInMax <= 0f || hand < 0) return;
                var done = 0f;
                for (var pass = 0; pass < 2 && done < S.HandInMax; pass++)
                {
                    var g = HandGap(first);
                    if (g < 0f || g <= S.HandInGap || St.GapArm < 0 || St.GapBody < 0) return;
                    var r = CM.Sub(Sk.P[St.GapArm], Pos(hand));
                    if (CM.SqrMag(r) < 0.0009f) return;
                    var axis = CM.Cross(r, CM.Neg(Sk.Nn[St.GapBody]));
                    if (CM.SqrMag(axis) < 1e-8f) return;
                    var full = CM.Min(S.HandInMax - done, CM.Atan2(g - S.HandInGap, CM.Mag(r)) * CM.Rad2Deg);
                    if (full < 0.2f) return;
                    var a = 0f;
                    for (var si = 0; si < 3; si++)
                    {
                        var share = si == 0 ? 1f : si == 1 ? 0.5f : 0.25f;
                        var q = CM.AngleAxis(full * share, CM.Norm(axis));
                        SetRot(hand, CM.QMul(q, Rot(hand)));
                        Sk.Turn(Sk.Begin(first + 2), Sk.End(first + 2), Pos(hand), q);
                        var into = false;
                        Sk.DepthRange(Sk.Begin(first + 2), Sk.End(first + 2));
                        for (int i = Sk.Begin(first + 2), to = Sk.End(first + 2); i < to && !into; i++)
                            if (Sk.Got(i, out var d, out _) && d > 0f) into = true;
                        if (!into) { a = full * share; break; }
                        var back = CM.Inverse(q);
                        SetRot(hand, CM.QMul(back, Rot(hand)));
                        Sk.Turn(Sk.Begin(first + 2), Sk.End(first + 2), Pos(hand), back);
                    }
                    if (a <= 0f) return;
                    done += a;
                }
            }

            // ---------------------------------------------------------------- SkinNeed, SkinNeedAbout, InDepth
            /// <summary>(angle, axis) as float4: x the angle, yzw the axis.</summary>
            private float4 SkinNeed(int upper, BodySkin.Part first, bool lowerOnly = false, bool noHand = false, bool nearElbow = false)
            {
                var shoulder = Pos(upper);
                var best = 0f; var axis = float3.zero; St.NeedAt = -1;
                var from = Sk.Begin(lowerOnly ? first + 1 : first); var to = noHand ? Sk.Begin(first + 2) : Sk.End(first + 2);
                var hand = Sk.Begin(first + 2);
                var lowerArm = Lo(first);
                var elbowAt = lowerArm >= 0 ? Pos(lowerArm) : Pos(upper);
                var forearm = Sk.Begin(first + 1);
                var upperLen = CM.Mag(CM.Sub(elbowAt, shoulder));
                var striding = St.RestW < 0.01f && Striding();
                Sk.DepthRange(from, to);
                for (var i = from; i < to; i++)
                {
                    var p = Sk.P[i];
                    if (nearElbow && i >= forearm && CM.SqrMag(CM.Sub(p, elbowAt)) >= 0.0144f) continue;
                    if (!Sk.Got(i, out var d, out var n)) continue;
                    if (St.RestW > 0.99f && i < hand && Sk.Near >= 0) d -= Give(i, n, S.ClothGive, S.SleeveGive);
                    var high = i < forearm && CM.Dot(CM.Sub(p, shoulder), CM.Sub(elbowAt, shoulder)) < 0.65f * upperLen * upperLen && (Sk.Flags[i] & BodySkin.SleeveLowFlag) == 0;
                    if (high && St.RestW < 0.99f) continue;
                    if (high) d -= S.UpperGive;
                    var m = i >= forearm ? CM.Lerp(S.SkinMargin + S.MoveMargin, -S.RestGive * CM.Clamp01(-CM.Dot(Sk.Nn[i], n)), St.RestW) : CM.Lerp(S.SkinMargin + S.MoveMargin, 0f, St.RestW);
                    if (d + m <= 0f) continue;
                    var arm = CM.Sub(p, shoulder);
                    var a = CM.Atan2(d + m, CM.Mag(arm)) * CM.Rad2Deg;
                    if (a <= best) continue;
                    var pushTo = n;
                    if (CM.Abs(CM.Dot(CM.Norm(arm), n)) > 0.6f)
                    {
                        var nh = new float3(n.x, 0f, n.z);
                        pushTo = CM.SqrMag(nh) > 0.09f ? CM.Norm(nh) : Outward(first == BodySkin.Part.UpperArmL ? -1 : 1);
                    }
                    if (striding && St.PushMode == 2) pushTo = Outward(first == BodySkin.Part.UpperArmL ? -1 : 1);
                    else if (striding && St.PushMode == 0)
                    {
                        var o = Outward(first == BodySkin.Part.UpperArmL ? -1 : 1);
                        var axN = CM.Cross(arm, pushTo); var axO = CM.Cross(arm, o);
                        if (CM.SqrMag(axN) > 1e-8f && CM.SqrMag(axO) > 1e-8f)
                            if (After(axO, arm, n, d + m, CM.Sub(elbowAt, shoulder)) < After(axN, arm, n, d + m, CM.Sub(elbowAt, shoulder))) pushTo = o;
                    }
                    var ax = CM.Cross(arm, pushTo);
                    if (CM.SqrMag(ax) < 1e-8f) continue;
                    best = a; axis = CM.Norm(ax); St.NeedAt = i; St.NeedDepth = d + m; St.PushFwd = CM.Dot(pushTo, I.Forward);
                    var left = first == BodySkin.Part.UpperArmL;
                    DiagAt(left ? 0 : 4, i); DiagAt(left ? 1 : 5, Sk.Near);
                    OutPushAt[left ? 0 : 1] = p;
                }
                return new float4(best, axis);
            }
            private static float After(float3 turnAx, float3 arm, float3 n, float dm, float3 upperVec)
            {
                turnAx = CM.Norm(turnAx);
                var mv = CM.Dot(CM.Cross(turnAx, arm), n);
                if (mv <= 1e-4f) return float.MaxValue;
                var deg = CM.Atan2(dm, mv) * CM.Rad2Deg;
                return CM.Angle(CM.Rotate(CM.AngleAxis(deg, turnAx), upperVec), new float3(0f, -1f, 0f));
            }

            private float4 SkinNeedAbout(float3 pivot, int from, int to, BodySkin.Part first)
            {
                var best = 0f; var axis = float3.zero;
                var hand = Sk.Begin(first + 2);
                Sk.DepthRange(from, to);
                for (var i = from; i < to; i++)
                {
                    var p = Sk.P[i];
                    var arm = CM.Sub(p, pivot);
                    if (CM.SqrMag(arm) < 0.0144f) continue;
                    if (!Sk.Got(i, out var d, out var n)) continue;
                    if (i < hand && Sk.Near >= 0 && CM.SqrMag(arm) < 0.0064f) d -= Give(i, n, S.ClothGive, 0f);
                    if (d + S.ElbowMargin <= 0f) continue;
                    var a = CM.Atan2(d + S.ElbowMargin, CM.Mag(arm)) * CM.Rad2Deg;
                    if (a <= best) continue;
                    var nh = new float3(n.x, 0f, n.z);
                    var side = Outward(first == BodySkin.Part.UpperArmL ? -1 : 1);
                    var pushTo = CM.SqrMag(nh) > 0.09f ? CM.Norm(CM.Add(CM.Norm(nh), side)) : side;
                    var ax = CM.Cross(arm, pushTo);
                    if (CM.SqrMag(ax) < 1e-8f) continue;
                    best = a; axis = CM.Norm(ax);
                }
                return new float4(best, axis);
            }

            private float InDepth(int upper, BodySkin.Part first)
            {
                var lowerArm = Lo(first);
                var shoulder = Pos(upper); var elbowAt = lowerArm >= 0 ? Pos(lowerArm) : shoulder;
                var upperLen2 = CM.SqrMag(CM.Sub(elbowAt, shoulder)); var forearm = Sk.Begin(first + 1);
                int from = Sk.Begin(first), to = Sk.End(first + 2);
                Sk.DepthRange(from, to);
                var deep = 0f;
                for (var i = from; i < to; i++)
                {
                    if (i < forearm && CM.Dot(CM.Sub(Sk.P[i], shoulder), CM.Sub(elbowAt, shoulder)) < 0.65f * upperLen2 && (Sk.Flags[i] & BodySkin.SleeveLowFlag) == 0) continue;
                    if (Sk.Got(i, out var d, out _) && d > deep) deep = d;
                }
                return deep;
            }

            // ---------------------------------------------------------------- SkinClear
            private float Margin3 => CM.Lerp(S.SkinMargin + S.MoveMargin, -S.RestGive, St.RestW);

            private void Angles(int upper, int lower, out float a, out float sag, out float side)
            {
                var dir = CM.Norm(CM.Sub(Pos(lower), Pos(upper)));
                a = CM.Angle(dir, new float3(0f, -1f, 0f));
                sag = CM.Atan2(CM.Dot(dir, I.Forward), CM.Max(1e-4f, -dir.y)) * CM.Rad2Deg;
                side = CM.Asin(CM.Clamp(CM.Abs(CM.Dot(dir, I.Right)), 0f, 1f)) * CM.Rad2Deg;
            }
            private void TraceAngles(int st, int k, int upper, int lower)
            {
                Angles(upper, lower, out var a, out var sg, out var sd);
                OutF[OSwingTrace + st + k] = a; OutF[OSwingTrace + st + k + 1] = sg; OutF[OSwingTrace + st + k + 2] = sd;
            }

            // (SkinClear's local Push and its captured state)
            private float _need; private float3 _dir; private float _ang; private float3 _ax; private float _pushed; private bool _forUpper;

            private void Push(int how, int upper, int lower, int handT, BodySkin.Part first, bool elbowFirst, bool elbowForearm, float dt, float3 wrist0)
            {
                St.PushMode = how;
                if (how != 0) { var r = SkinNeed(upper, first, false, elbowFirst, elbowForearm); _need = r.x; _dir = r.yzw; }
                St.NeedFirst = _need > 0f ? St.NeedAt : -1; St.FirstDepth = St.NeedDepth;
                _forUpper = St.NeedAt >= Sk.Begin(first) && St.NeedAt < Sk.Begin(first + 1);
                if (_need > 0f) _ax = _dir;
                _ang = _need >= _ang ? _need : CM.MoveTowards(_ang, _need, Ease(S.Release * dt));
                _pushed = 0f;
                if (_ang > 0.01f)
                {
                    TurnArm(upper, first, _ang, _ax);
                    _pushed += _ang;
                    for (var pass = 0; pass < 2; pass++)
                    {
                        var r = SkinNeed(upper, first, false, elbowFirst, elbowForearm);
                        if (r.x <= 0.01f) break;
                        TurnArm(upper, first, r.x, r.yzw);
                        _pushed += r.x;
                    }
                    if (S.KeepHand != 0 && _forUpper && St.RestW >= 0.99f && lower >= 0 && handT >= 0) KeepHandAt(upper, lower, handT, first, wrist0);
                }
                St.PushMode = 0;
            }

            private void SkinClear(BodySkin.Part first, bool left, float dt)
            {
                var upper = U(first);
                if (upper < 0) return;
                var lower = Lo(first); var handT = H(first);
                var elbowFirst = S.ElbowFirst != 0 && St.RestW > 0.99f && lower >= 0 && handT >= 0;
                var wrist0 = handT >= 0 ? Pos(handT) : float3.zero;
                var elbowForearm = elbowFirst && S.ElbowForearm != 0;
                var st = left ? 0 : 10;
                if (S.TraceStages != 0 && lower >= 0) { TraceAngles(st, 0, upper, lower); for (var q = 3; q < 10; q++) OutF[OSwingTrace + st + q] = 0f; }
                var r0 = SkinNeed(upper, first, false, elbowFirst, elbowForearm); _need = r0.x; _dir = r0.yzw;
                var swung = 0f;
                if (S.SwingFirst != 0 && _need > 0f && lower >= 0 && St.RestW < 0.01f && Striding())
                {
                    var side = left ? -1f : 1f;
                    var rightAx = I.Right; rightAx.y = 0f; rightAx = CM.SqrMag(rightAx) > 1e-6f ? CM.Norm(rightAx) : new float3(1f, 0f, 0f);
                    var fwdAx = I.Forward; fwdAx.y = 0f; fwdAx = CM.SqrMag(fwdAx) > 1e-6f ? CM.Norm(fwdAx) : new float3(0f, 0f, 1f);
                    var ua = CM.Sub(Pos(lower), Pos(upper)); var h = new float3(ua.x, 0f, ua.z);
                    var across = -side * CM.Dot(h, rightAx);
                    var along = CM.Dot(h, fwdAx);
                    if (across > 0.005f && CM.Abs(along) > 0.01f)
                    {
                        var full = CM.SignedAngle(h, CM.Mul(fwdAx, CM.Sign(along)), new float3(0f, 1f, 0f));
                        var done = 0f;
                        for (var si = 0; si < 4; si++)
                        {
                            var share = si == 0 ? 0.25f : si == 1 ? 0.5f : si == 2 ? 0.75f : 1f;
                            TurnArm(upper, first, full * share - done, new float3(0f, 1f, 0f));
                            done = full * share;
                            var r = SkinNeed(upper, first, false, elbowFirst, elbowForearm); _need = r.x; _dir = r.yzw;
                            if (_need <= 0.01f) break;
                        }
                        swung = CM.Abs(done);
                    }
                }
                if (S.TraceStages != 0) { OutF[OSwingDeg + (left ? 0 : 1)] = swung; if (lower >= 0) OutF[OSwingTrace + st + 3] = CM.Angle(CM.Sub(Pos(lower), Pos(upper)), new float3(0f, -1f, 0f)); }
                _ang = left ? St.AngleL : St.AngleR; _ax = left ? St.AxisL : St.AxisR;
                _pushed = 0f; _forUpper = false;
                if (S.StrideEnd != 0 && _need > 0f && lower >= 0 && St.RestW < 0.01f && Striding())
                {
                    int from = Sk.Begin(first), to = Sk.End(first + 2);
                    Keep(upper, lower, from, to, 2);
                    var ang0 = _ang; var ax0 = _ax;
                    Push(1, upper, lower, handT, first, elbowFirst, elbowForearm, dt, wrist0);
                    Keep(upper, lower, from, to, 3);
                    var angN = _ang; var axN = _ax; var pushedN = _pushed; var nfN = St.NeedFirst; var fdN = St.FirstDepth; var fuN = _forUpper;
                    Swing(first);
                    var endN = CM.Angle(CM.Sub(Pos(lower), Pos(upper)), new float3(0f, -1f, 0f));
                    var inN = InDepth(upper, first);
                    Back(upper, lower, from, to, 2);
                    _ang = ang0; _ax = ax0;
                    Push(2, upper, lower, handT, first, elbowFirst, elbowForearm, dt, wrist0);
                    Keep(upper, lower, from, to, 4);
                    Swing(first);
                    var endO = CM.Angle(CM.Sub(Pos(lower), Pos(upper)), new float3(0f, -1f, 0f));
                    var inO = InDepth(upper, first);
                    if (CM.Abs(inN - inO) > 0.001f ? inN < inO : endN <= endO) { Back(upper, lower, from, to, 3); _ang = angN; _ax = axN; _pushed = pushedN; St.NeedFirst = nfN; St.FirstDepth = fdN; _forUpper = fuN; }
                    else Back(upper, lower, from, to, 4);
                    if (S.TraceStages != 0) OutF[OStrideEndDeg + (left ? 0 : 1)] = endO - endN;
                }
                else if (S.OutRetry != 0 && lower >= 0 && St.RestW < 0.01f && (_need > 0f || _ang > 0.01f && !Striding()))
                {
                    int from = Sk.Begin(first), to = Sk.End(first + 2);
                    Keep(upper, lower, from, to, 2);
                    // (way picks 1 and 3, 2026-12-26) An arm goes on from where it was put last frame: put anew each frame from the clip's pose, two ways round a thigh came out nearly as good and a breath
                    // chose between them, and a hand went from one side of the knee to the other and back, up to 40 cm between two frames (docs/qa/picks/way1.txt, way3.txt). Chosen anew only where that leaves
                    // the arm in the body, and taken then only where the new way is clearly better.
                    var clip0 = Rot(upper); var ax00 = _ax; var inW = 0f; var settled = false; var on = !Striding();
                    if (on)
                    {
                        Fade(upper, lower, handT, left);
                        Warm(upper, lower, from, to, first, elbowFirst, elbowForearm, left, dt);
                        inW = InDepth(upper, first);
                        settled = inW <= S.OutRetryIn || _need <= 0f;
                        if (!settled) { Keep(upper, lower, from, to, 4); Back(upper, lower, from, to, 2); _ang = 0f; _ax = ax00; }
                    }
                    var inN = 0f;
                    if (!settled)
                    {
                        Push(0, upper, lower, handT, first, elbowFirst, elbowForearm, dt, wrist0);
                        inN = InDepth(upper, first);
                    }
                    if (!settled && inN > S.OutRetryIn)
                    {
                        Keep(upper, lower, from, to, 3);
                        var angN = _ang; var axN = _ax; var pushedN = _pushed; var nfN = St.NeedFirst; var fdN = St.FirstDepth; var fuN = _forUpper;
                        Back(upper, lower, from, to, 2);
                        var o = Outward(left ? -1 : 1);
                        var sideAx = CM.Cross(CM.Sub(Pos(lower), Pos(upper)), o);
                        _pushed = 0f;
                        if (CM.SqrMag(sideAx) > 1e-8f)
                        {
                            _ax = CM.Norm(sideAx); _ang = _need;
                            TurnArm(upper, first, _ang, _ax);
                            _pushed += _ang;
                            for (var pass = 0; pass < 2; pass++)
                            {
                                var more = SkinNeed(upper, first, false, elbowFirst, elbowForearm).x;
                                if (more <= 0.01f) break;
                                var sa = CM.Cross(CM.Sub(Pos(lower), Pos(upper)), o);
                                if (CM.SqrMag(sa) < 1e-8f) break;
                                TurnArm(upper, first, more, sa);
                                _pushed += more;
                            }
                        }
                        var inO = InDepth(upper, first);
                        if (S.TraceStages != 0) OutF[OOutRetryCm + (left ? 0 : 1)] = (inN - inO) * 100f;
                        if (CM.SqrMag(sideAx) <= 1e-8f || inO + 0.001f >= inN) { Back(upper, lower, from, to, 3); _ang = angN; _ax = axN; _pushed = pushedN; St.NeedFirst = nfN; St.FirstDepth = fdN; _forUpper = fuN; }
                    }
                    if (on)
                    {
                        if (!settled && InDepth(upper, first) + WayKeep >= inW) Back(upper, lower, from, to, 4);
                        CM.ToAngleAxis(CM.QMul(Rot(upper), CM.Inverse(clip0)), out var aW, out var xW);
                        if (aW > 180f) { aW = 360f - aW; xW = CM.Mul(xW, -1f); }
                        var warm = default(float4);
                        if (aW <= 0.01f || CM.SqrMag(xW) < 0.5f) _ang = 0f;
                        else { _ang = aW; _ax = xW; warm = new float4(aW, CM.Dot(xW, I.Right), xW.y, CM.Dot(xW, I.Forward)); }
                        if (left) St.WarmL = warm; else St.WarmR = warm;
                    }
                }
                else { Push(0, upper, lower, handT, first, elbowFirst, elbowForearm, dt, wrist0); if (left) { St.WarmL = default; St.ClipUpL = St.ClipHandL = default; } else { St.WarmR = default; St.ClipUpR = St.ClipHandR = default; } }
                if (left) { St.AngleL = _ang; St.AxisL = _ax; } else { St.AngleR = _ang; St.AxisR = _ax; }
                if (S.TraceStages != 0 && lower >= 0)
                {
                    TraceAngles(st, 4, upper, lower);
                    OutF[OSwingTrace + st + 7] = St.PushFwd;
                }
                Stage(first, 1);
                if (S.TraceStages != 0)
                {
                    var k = left ? 0 : 1;
                    OutF[OPushDeg + k] = _pushed;
                    OutF[OPushDepth + k] = _need > 0f ? St.FirstDepth * 100f : 0f;
                    if (_pushed <= 0.01f || St.NeedFirst < 0) OutI[IPushPart + k] = -1;
                    else if (St.NeedFirst >= Sk.Begin(first + 2)) OutI[IPushPart + k] = 3;
                    else if (St.NeedFirst >= Sk.Begin(first + 1)) OutI[IPushPart + k] = 2;
                    else OutI[IPushPart + k] = lower >= 0 && CM.Mag(CM.Sub(Sk.P[St.NeedFirst], Pos(lower))) > CM.Mag(CM.Sub(Pos(lower), Pos(upper))) / 3f ? 0 : 1;
                }
                if (left) St.ElbowTurnedL = 0; else St.ElbowTurnedR = 0;
                Diag(left ? 5 : 11, _pushed);
                if (!elbowFirst) return;
                for (var ePass = 0; ePass < 2; ePass++)
                {
                    var rE = SkinNeedAbout(Pos(lower), Sk.Begin(elbowForearm ? first + 1 : first + 2), Sk.End(first + 2), first);
                    var nE = rE.x; var axE = rE.yzw;
                    if (nE <= 0.01f) break;
                    var eUa = CM.Norm(CM.Sub(Pos(lower), Pos(upper)));
                    var eFa0 = CM.Sub(Pos(handT), Pos(lower));
                    var eTurned = false;
                    var gh0 = elbowForearm ? HandGap(first) : 0f;
                    for (var si = 0; si < 3; si++)
                    {
                        var eShare = si == 0 ? 1f : si == 1 ? 0.5f : 0.25f;
                        var eFa = CM.Rotate(CM.AngleAxis(nE * eShare, axE), eFa0);
                        var eHang = CM.Angle(eFa, new float3(0f, -1f, 0f)); var eBend = CM.Angle(eUa, eFa);
                        if (eHang > S.HangMax + 3f && eHang > CM.Angle(eFa0, new float3(0f, -1f, 0f))) continue;
                        if (eBend > S.BendMax + 4f || eBend < S.BendFloor) continue;
                        TurnForearm(lower, first, nE * eShare, axE);
                        if (elbowForearm && gh0 > -0.5f)
                        {
                            var gh1 = HandGap(first);
                            if (gh1 <= -0.5f || gh1 > CM.Max(gh0, 0f) + S.ElbowHandGrow) { TurnForearm(lower, first, -nE * eShare, axE); continue; }
                        }
                        eTurned = true;
                        if (left) St.ElbowTurnedL = 1; else St.ElbowTurnedR = 1;
                        break;
                    }
                    if (!eTurned) break;
                }
                Stage(first, 2);
                var restDone = 0f;
                if (S.TraceStages != 0) { var k0 = left ? 0 : 1; OutI[IRestPart + k0] = -1; OutF[ORestDeg + k0] = 0f; OutF[ORestDepth + k0] = 0f; OutI[IRestBody + k0] = -1; OutF[ORestBodyY + k0] = 0f; }
                int rFrom = Sk.Begin(first), rTo = Sk.End(first + 2);
                var tryOut = S.RestOutRetry != 0 && lower >= 0;
                if (tryOut) Keep(upper, lower, rFrom, rTo, 2);
                restDone = RestPasses(false, upper, lower, first, left);
                if (tryOut)
                {
                    var remN = SkinNeed(upper, first).x;
                    if (remN > 0.01f)
                    {
                        Keep(upper, lower, rFrom, rTo, 3);
                        var doneN = restDone;
                        Back(upper, lower, rFrom, rTo, 2);
                        var doneO = RestPasses(true, upper, lower, first, left);
                        var remO = SkinNeed(upper, first).x;
                        if (S.TraceStages != 0) OutF[ORestOutDeg + (left ? 0 : 1)] = remN - remO;
                        if (remO + 0.01f >= remN) { Back(upper, lower, rFrom, rTo, 3); restDone = doneN; }
                        else restDone = doneO;
                    }
                }
                Diag(left ? 5 : 11, _pushed + restDone);
                if (S.TraceStages != 0) OutF[ORestDeg + (left ? 0 : 1)] = restDone;
                Stage(first, 3);
            }

            /// <summary>How much less deep (m) an arm must come to lie another way round the body for it to leave the way it has (way pick 1).</summary>
            internal const float WayKeep = 0.003f;
            /// <summary>Last frame's turn was made for the place the arm was in then, so it is worth as much less as the clip's own arm has moved since (degrees, the elbow's or the hand's way round the
            /// shoulder, the further of the two, in the body's own directions). An arm held still keeps it whole; a blow, which goes that far in a frame or two, begins anew; and the letting go moves a hand
            /// no further in a frame than its own movement does (way pick 3).</summary>
            private void Fade(int upper, int lower, int hand, bool left)
            {
                var up = InBody(CM.Sub(Pos(lower), Pos(upper))); var ha = hand >= 0 ? InBody(CM.Sub(Pos(hand), Pos(upper))) : up;
                var up0 = left ? St.ClipUpL : St.ClipUpR; var ha0 = left ? St.ClipHandL : St.ClipHandR;
                if (CM.SqrMag(up0) > 1e-8f && CM.SqrMag(ha0) > 1e-8f)
                {
                    var moved = CM.Max(CM.Angle(up0, up), CM.Angle(ha0, ha));
                    if (left) St.WarmL.x = CM.Max(0f, St.WarmL.x - moved); else St.WarmR.x = CM.Max(0f, St.WarmR.x - moved);
                    _ang = CM.Max(0f, _ang - moved);   // (the same turn as the older rule carries it: where none is kept, Warm and Push begin from this one)
                }
                if (left) { St.ClipUpL = up; St.ClipHandL = ha; } else { St.ClipUpR = up; St.ClipHandR = ha; }
            }
            private float3 InBody(float3 v) => new float3(CM.Dot(v, I.Right), v.y, CM.Dot(v, I.Forward));

            /// <summary>The arm set where it was put last frame (its shoulder's whole turn off the clip's arm, in the body's own directions). In the body there: pushed on from there, by the nearest way out.
            /// Clear there: let back towards the clip as far as it stays clear.</summary>
            private void Warm(int upper, int lower, int from, int to, BodySkin.Part first, bool elbowFirst, bool elbowForearm, bool left, float dt)
            {
                var kept = left ? St.WarmL : St.WarmR; var a0 = kept.x;
                var x0 = CM.Norm(CM.Add(CM.Add(CM.Mul(I.Right, kept.y), new float3(0f, kept.z, 0f)), CM.Mul(I.Forward, kept.w)));
                if (a0 <= 0.01f) { a0 = _ang; x0 = _ax; }
                if (a0 > 0.01f) TurnArm(upper, first, a0, x0);
                var r = SkinNeed(upper, first, false, elbowFirst, elbowForearm);
                if (r.x <= 0.01f)
                {
                    if (a0 <= 0.01f) return;
                    var less = CM.MoveTowards(a0, 0f, Ease(S.Release * dt));
                    Keep(upper, lower, from, to, 3); Back(upper, lower, from, to, 2);
                    if (less > 0.01f) TurnArm(upper, first, less, x0);
                    if (SkinNeed(upper, first, false, elbowFirst, elbowForearm).x > 0.01f) Back(upper, lower, from, to, 3);
                    return;
                }
                for (var pass = 0; pass < 3 && r.x > 0.01f; pass++)
                {
                    TurnArm(upper, first, r.x, r.yzw); _pushed += r.x;
                    r = SkinNeed(upper, first, false, elbowFirst, elbowForearm);
                }
            }

            private float RestPasses(bool outSide, int upper, int lower, BodySkin.Part first, bool left)
            {
                var done = 0f;
                for (var rPass = 0; rPass < 3 && done < S.RestCap; rPass++)
                {
                    var r = SkinNeed(upper, first);
                    var rest = r.x; var dirR = r.yzw;
                    if (rest <= 0.01f) break;
                    if (outSide)
                    {
                        var sa = CM.Cross(CM.Sub(Pos(lower), Pos(upper)), Outward(left ? -1 : 1));
                        if (CM.SqrMag(sa) < 1e-8f) break;
                        dirR = CM.Norm(sa);
                    }
                    if (!outSide && S.TraceStages != 0 && rPass == 0 && St.NeedAt >= 0)
                    {
                        var k0 = left ? 0 : 1;
                        OutI[IRestPart + k0] = St.NeedAt >= Sk.Begin(first + 2) ? 3 : St.NeedAt >= Sk.Begin(first + 1) ? 2
                            : lower >= 0 && CM.Mag(CM.Sub(Sk.P[St.NeedAt], Pos(lower))) > CM.Mag(CM.Sub(Pos(lower), Pos(upper))) / 3f ? 0 : 1;
                        OutF[ORestDepth + k0] = St.NeedDepth * 100f;
                        var nb = Sk.Near;
                        if (nb >= 0) { var bp = Sk.PartOf(nb); OutI[IRestBody + k0] = bp == BodySkin.Part.Torso ? 0 : bp == BodySkin.Part.ThighL ? 1 : bp == BodySkin.Part.ThighR ? 2 : 3; OutF[ORestBodyY + k0] = (Sk.P[nb].y - I.Hips.y) * 100f; }
                    }
                    rest = CM.Min(rest, S.RestCap - done);
                    TurnArm(upper, first, rest, dirR);
                    done += rest;
                }
                return done;
            }

            private void KeepHandAt(int upper, int lower, int handT, BodySkin.Part first, float3 wrist0)
            {
                var E = Pos(lower); var cur = CM.Sub(Pos(handT), E); var want = CM.Sub(wrist0, E);
                if (CM.SqrMag(cur) < 1e-6f || CM.SqrMag(want) < 1e-6f) return;
                var ua = CM.Norm(CM.Sub(E, Pos(upper)));
                var fa = CM.Norm(want);
                var bend = CM.Angle(ua, fa);
                if (bend > S.BendMax + 4f) fa = CM.Norm(CM.RotateTowards(fa, ua, (bend - S.BendMax - 4f) * CM.Deg2Rad, 0f));
                if (CM.Angle(fa, new float3(0f, -1f, 0f)) > S.HangMax + 3f) fa = CM.Norm(CM.RotateTowards(new float3(0f, -1f, 0f), fa, (S.HangMax + 3f) * CM.Deg2Rad, 0f));
                CM.ToAngleAxis(CM.FromToRotation(cur, CM.Mul(fa, CM.Mag(cur))), out var aK, out var axK);
                if (aK > 0.01f && CM.SqrMag(axK) > 0.5f) TurnForearm(lower, first, aK, axK);
                if (SkinNeed(upper, first, true).x > 0.01f) TurnForearm(lower, first, -aK, axK);
            }

            private void MoveElbowClear(BodySkin.Part first)
            {
                var lower = Lo(first);
                if (lower < 0) return;
                for (var pass = 0; pass < 2; pass++)
                {
                    var r = SkinNeedAbout(Pos(lower), Sk.Begin(first + 1), Sk.End(first + 2), first);
                    if (r.x <= 0.01f) return;
                    TurnForearm(lower, first, CM.Min(r.x, S.MoveElbowMax), r.yzw);
                }
            }

            // ---------------------------------------------------------------- Swing, EaseOut
            private void Swing(BodySkin.Part first)
            {
                int upper = U(first), lower = Lo(first);
                if (upper < 0 || lower < 0) return;
                var dir = CM.Norm(CM.Sub(Pos(lower), Pos(upper)));
                var a = CM.Angle(dir, new float3(0f, -1f, 0f));
                if (a <= S.SwingSoft) return;
                var want = S.SwingSoft + (a - S.SwingSoft) * S.SwingKeep;
                var fwd = I.Forward; var right = I.Right;
                var sag = CM.Atan2(CM.Dot(dir, fwd), CM.Max(1e-4f, -dir.y)) * CM.Rad2Deg;
                var side = CM.Asin(CM.Clamp(CM.Abs(CM.Dot(dir, right)), 0f, 1f)) * CM.Rad2Deg;
                var keep = CM.Sqrt(CM.Max(0f, want * want - side * side));
                if (CM.Abs(sag) <= keep) return;
                var turn = sag - CM.Sign(sag) * keep;
                var left = first == BodySkin.Part.UpperArmL;
                Diag(left ? 16 : 17, turn);
                if (S.TraceStages != 0) OutF[OSwingTrace + (left ? 0 : 10) + 8] = turn;
                int from = Sk.Begin(first), to = Sk.End(first + 2);
                Keep(upper, lower, from, to, 0);
                var aFull = EaseOut(upper, lower, first, turn, right, left, out var pushed);
                if (pushed <= S.PushRetry) return;
                Keep(upper, lower, from, to, 1);
                Back(upper, lower, from, to, 0);
                var aHalf = EaseOut(upper, lower, first, turn * 0.5f, right, left, out _);
                if (aHalf >= aFull) Back(upper, lower, from, to, 1);
            }

            private float EaseOut(int upper, int lower, BodySkin.Part first, float turn, float3 right, bool left, out float pushed)
            {
                TurnArm(upper, first, turn, right);
                var elbow = Pos(lower);
                var best = 0f; var ax = float3.zero;
                Sk.DepthRange(Sk.Begin(first + 1), Sk.End(first + 2));
                for (int i = Sk.Begin(first + 1), to = Sk.End(first + 2); i < to; i++)
                {
                    var p = Sk.P[i];
                    if (!Sk.Got(i, out var d, out var n) || d + Margin3 <= 0f) continue;
                    var arm = CM.Sub(p, elbow);
                    if (CM.SqrMag(arm) < 0.0025f) continue;
                    var ang = CM.Atan2(d + Margin3, CM.Mag(arm)) * CM.Rad2Deg;
                    if (ang <= best) continue;
                    var c = CM.Cross(arm, n);
                    if (CM.SqrMag(c) < 1e-8f) continue;
                    best = ang; ax = CM.Norm(c);
                }
                if (best > 0.01f) TurnForearm(lower, first, CM.Min(best, 30f), ax);
                var r = SkinNeed(upper, first); var more = r.x; var dir2 = r.yzw;
                var outward = false;
                if (more > 0.01f)
                {
                    TurnArm(upper, first, more, dir2);
                    var aBack = CM.Angle(CM.Sub(Pos(lower), Pos(upper)), new float3(0f, -1f, 0f));
                    TurnArm(upper, first, -more, dir2);
                    var sideAx = CM.Cross(CM.Sub(Pos(lower), Pos(upper)), Outward(left ? -1 : 1));
                    TurnArm(upper, first, more, sideAx);
                    var r3 = SkinNeed(upper, first); var rest = r3.x; var dir3 = r3.yzw;
                    if (rest > 0.01f) TurnArm(upper, first, rest, dir3);
                    var aOut = CM.Angle(CM.Sub(Pos(lower), Pos(upper)), new float3(0f, -1f, 0f));
                    if (aOut + 0.5f < aBack) outward = true;
                    else
                    {
                        if (rest > 0.01f) TurnArm(upper, first, -rest, dir3);
                        TurnArm(upper, first, -more, sideAx);
                        TurnArm(upper, first, more, dir2);
                    }
                }
                Diag(left ? 18 : 19, (outward ? -more : more) + best * 0.001f);
                pushed = more;
                return CM.Angle(CM.Sub(Pos(lower), Pos(upper)), new float3(0f, -1f, 0f));
            }

            private void LateTrace()
            {
                if (S.TraceStages == 0) return;
                int lu = Bone(NLU), ll = Bone(NLL), ru = Bone(NRU), rl = Bone(NRL);
                if (lu >= 0 && ll >= 0) OutF[OSwingTrace + 9] = CM.Angle(CM.Sub(Pos(ll), Pos(lu)), new float3(0f, -1f, 0f));
                if (ru >= 0 && rl >= 0) OutF[OSwingTrace + 19] = CM.Angle(CM.Sub(Pos(rl), Pos(ru)), new float3(0f, -1f, 0f));
            }

            // ---------------------------------------------------------------- Stage (the gate's trace)
            private void Stage(BodySkin.Part first, int step)
            {
                if (S.TraceStages == 0) return;
                var l = first == BodySkin.Part.UpperArmL;
                int up = U(first), lo = Lo(first);
                if (up >= 0 && lo >= 0) OutF[OStageA1 + (l ? 0 : 7) + 1 + step] = CM.Angle(CM.Sub(Pos(lo), Pos(up)), new float3(0f, -1f, 0f));
                var deep = -1f;
                for (int i = Sk.Begin(first + 2), to = Sk.End(first + 2); i < to; i++)
                    if (Sk.Depth(Sk.P[i], out var d, out _)) deep = CM.Max(deep, d);
                OutF[OHandDepth + (l ? 0 : 6) + step] = deep;
                var deepF = -1f;
                for (int i = Sk.Begin(first + 1), to = Sk.End(first + 1); i < to; i++)
                    if (Sk.Depth(Sk.P[i], out var d, out _)) deepF = CM.Max(deepF, d);
                OutF[OForearmDepth + (l ? 0 : 6) + step] = deepF;
            }
        }
            // ======================================================================================== the torso's sections (no skin)
        [BurstCompile(CompileSynchronously = true, FloatMode = FloatMode.Strict, FloatPrecision = FloatPrecision.Standard)]
        internal struct SectionsJob : IJob
        {
            public KP Kernel;
            public void Execute()
            {
                ClearanceMarker.Step.Begin();
                Kernel.Run();
                ClearanceMarker.Step.End();
            }
        }

        /// <summary>The step without the body's skin (ArmClearance.Step's other branch: the stride's ease, Rest and Clear on the
        /// torso's sections and the thighs' widths, TorsoProfile), over the person's arrays.</summary>
        internal struct KP
        {
            public Settings S;
            public NativeArray<State> StateIO;
            public NativeArray<Inputs> In;
            public NativeArray<RigBone> Rig;
            public NativeArray<int> Named, Ranges;
            public NativeArray<float> OutF;
            // the profile: its sections (Cx, Cz, Rx, Rz a bin), the worn widths, each shape's widths and weight now, the thighs' widths
            public NativeArray<float> Cx, Cz, Rx, Rz, WornRx, WornRz, ShapeRx, ShapeRz, ShapeW, ThighL, ThighR;
            public int Bins, HasWorn, Shapes, ThighLLen, ThighRLen, HasThighL, HasThighR, HasProfile;
            public float Bottom, Step_, Fork;
            public float4 HipsRest;
            private State St;
            private Inputs I;
            /// <summary>(L4) An eased state's step this frame: unbounded on the first frame drawn again (at its target at once), else its rate's.</summary>
            private float Ease(float step) => I.Again != 0 ? float.PositiveInfinity : step;

            private float3 Pos(int b) => Rig[b].WP;
            private float4 Rot(int b) => Rig[b].WR;
            private int Bone(int n) => Named[n];
            private void SetRot(int b, float4 q)
            {
                var r = Rig[b];
                var par = Rig[r.Parent];
                r.LR = CM.QNormalize(CM.QMul(CM.Inverse(par.WR), q));
                r.WR = CM.QMul(par.WR, r.LR);
                var wp = r.WP;
                r.WM = CM.MatMul(par.WM, CM.TRS(r.LP, r.LR, r.LS));
                r.WM.c3 = new float4(wp, 1f);
                Rig[b] = r;
                var end = b < Ranges[1] ? Ranges[1] : Ranges[3];
                var dirty = new FixedList4096Bytes<int>();
                dirty.Add(b);
                for (var j = b + 1; j < end; j++)
                {
                    var c = Rig[j];
                    var under = false;
                    for (var k = 0; k < dirty.Length; k++) if (dirty[k] == c.Parent) { under = true; break; }
                    if (!under) continue;
                    var pr = Rig[c.Parent];
                    c.WR = CM.QMul(pr.WR, c.LR);
                    c.WM = CM.MatMul(pr.WM, CM.TRS(c.LP, c.LR, c.LS));
                    c.WP = c.WM.c3.xyz;
                    Rig[j] = c;
                    if (dirty.Length < dirty.Capacity) dirty.Add(j);
                }
            }

            public void Run()
            {
                St = StateIO[0];
                I = In[0];
                St.Clock += I.Dt;
                Flank();
                var dt = I.Dt > 0f ? I.Dt : I.UnscaledDt;
                var resting = Resting();
                St.DiagResting = resting ? 1 : 0;
                OutF[ODiag + 16] = 0f; OutF[ODiag + 17] = 0f; OutF[ODiag + 18] = 0f; OutF[ODiag + 19] = 0f;
                // the stride's swing eased far off too
                if (Striding()) { SwingFar(Bone(NLU), Bone(NLL), true); SwingFar(Bone(NRU), Bone(NRL), false); }
                if (HasProfile != 0 && Bins >= 2)
                {
                    var rl = St.RestL; var al = St.RestAxisL; Rest(Bone(NLU), Bone(NLL), Bone(NLH), ref rl, ref al, resting, dt); St.RestL = rl; St.RestAxisL = al;
                    var rr = St.RestR; var ar = St.RestAxisR; Rest(Bone(NRU), Bone(NRL), Bone(NRH), ref rr, ref ar, resting, dt); St.RestR = rr; St.RestAxisR = ar;
                    var gl = St.AngleL; var xl = St.AxisL; Clear(Bone(NLU), Bone(NLL), Bone(NLH), true, ref gl, ref xl, dt); St.AngleL = gl; St.AxisL = xl;
                    var gr = St.AngleR; var xr = St.AxisR; Clear(Bone(NRU), Bone(NRL), Bone(NRH), false, ref gr, ref xr, dt); St.AngleR = gr; St.AxisR = xr;
                }
                StateIO[0] = St;
            }

            private bool Striding()
            {
                if (I.Holding != 0) return false;
                if (I.Gesture != 0) return false;
                if (I.Moving != 0) St.MovedAt = St.Clock;
                return St.Clock - St.MovedAt < 0.8f;
            }
            private bool Resting()
            {
                if (I.Holding != 0 || I.NoController != 0) return false;
                if (I.Moving != 0 && I.Halted == 0) return false;
                if (I.Gesture != 0) return false;
                return I.SitOrPick == 0;
            }

            private void Flank()
            {
                int lu = Bone(NLU), ll = Bone(NLL), ru = Bone(NRU), rl = Bone(NRL);
                if (I.HasNeck == 0 || lu < 0 || ll < 0 || ru < 0 || rl < 0) { OutF[OFlank] = -1f; OutF[OFlank + 1] = -1f; return; }
                var down = CM.Norm(CM.Sub(I.Hips, I.Neck));
                var ahead = CM.ProjectOnPlane(I.Forward, down);
                ahead = CM.SqrMag(ahead) > 1e-6f ? CM.Norm(ahead) : I.Forward;
                OutF[OFlank] = W(Pos(lu), Pos(ll), down, ahead); OutF[OFlank + 1] = W(Pos(ru), Pos(rl), down, ahead);
            }
            private float W(float3 u, float3 l, float3 down, float3 ahead)
            {
                var arm = CM.Sub(l, u);
                var w = 1f - CM.SmoothStep(0f, 1f, CM.InverseLerp(S.FlankFull, S.FlankNone, CM.Angle(arm, down)));
                var swing = CM.Abs(CM.Atan2(CM.Dot(arm, ahead), CM.Max(1e-4f, CM.Dot(arm, down))) * CM.Rad2Deg);
                return w * (1f - CM.SmoothStep(0f, 1f, CM.InverseLerp(S.SwingFull, S.SwingNone, swing)));
            }

            /// <summary>Swing(upper, lower, first, skin: false).</summary>
            private void SwingFar(int upper, int lower, bool left)
            {
                if (upper < 0 || lower < 0) return;
                var dir = CM.Norm(CM.Sub(Pos(lower), Pos(upper)));
                var a = CM.Angle(dir, new float3(0f, -1f, 0f));
                if (a <= S.SwingSoft) return;
                var want = S.SwingSoft + (a - S.SwingSoft) * S.SwingKeep;
                var fwd = I.Forward; var right = I.Right;
                var sag = CM.Atan2(CM.Dot(dir, fwd), CM.Max(1e-4f, -dir.y)) * CM.Rad2Deg;
                var side = CM.Asin(CM.Clamp(CM.Abs(CM.Dot(dir, right)), 0f, 1f)) * CM.Rad2Deg;
                var keep = CM.Sqrt(CM.Max(0f, want * want - side * side));
                if (CM.Abs(sag) <= keep) return;
                var turn = sag - CM.Sign(sag) * keep;
                OutF[ODiag + (left ? 16 : 17)] = turn;
                if (S.TraceStages != 0) OutF[OSwingTrace + (left ? 0 : 10) + 8] = turn;
                SetRot(upper, CM.QMul(CM.AngleAxis(turn, right), Rot(upper)));
            }

            private void Rest(int upper, int lower, int hand, ref float angle, ref float3 axis, bool resting, float dt)
            {
                if (upper < 0 || lower < 0 || hand < 0) return;
                var need = 0f;
                if (resting)
                {
                    var along = CM.Sub(Pos(hand), Pos(lower));
                    var p = CM.Add(Pos(hand), CM.Mul(CM.Norm(along), 0.08f));
                    if (Gap(p, out var gap, out var inward) && gap > S.RestGap)
                    {
                        var arm = CM.Sub(p, Pos(upper));
                        var ax = CM.Cross(arm, inward);
                        if (CM.SqrMag(ax) > 1e-8f)
                        {
                            need = CM.Min(S.RestMax, CM.Atan2(gap - S.RestGap, CM.Mag(arm)) * CM.Rad2Deg);
                            axis = CM.Norm(ax);
                        }
                    }
                }
                angle = CM.MoveTowards(angle, need, Ease(S.RestRate * dt));
                if (angle > 0.01f && CM.SqrMag(axis) > 0.5f) SetRot(upper, CM.QMul(CM.AngleAxis(angle, axis), Rot(upper)));
            }

            private float4 HipsFrame() => CM.QMul(I.HipsRot, CM.Inverse(HipsRest));

            /// <summary>TorsoProfile.Sample, with what it adds over the bare sections (the worn widths, the shapes by their weights).</summary>
            private bool Sample(float y, out float cx, out float cz, out float rx, out float rz)
            {
                cx = cz = rx = rz = 0f;
                if (Bins < 2) return false;
                var f = (y - Bottom) / Step_;
                if (f < 0f || f > Bins - 1) return false;
                var i = math.min((int)f, Bins - 2);
                var t = f - i;
                cx = Lerp(Cx[i], Cx[i + 1], t); cz = Lerp(Cz[i], Cz[i + 1], t);
                rx = Lerp(Rx[i], Rx[i + 1], t); rz = Lerp(Rz[i], Rz[i + 1], t);
                if (HasWorn != 0) { rx += Lerp(WornRx[i], WornRx[i + 1], t); rz += Lerp(WornRz[i], WornRz[i + 1], t); }
                for (var sh = 0; sh < Shapes; sh++)
                {
                    var w = ShapeW[sh];
                    if (w == 0f) continue;
                    rx += w * Lerp(ShapeRx[sh * Bins + i], ShapeRx[sh * Bins + i + 1], t);
                    rz += w * Lerp(ShapeRz[sh * Bins + i], ShapeRz[sh * Bins + i + 1], t);
                }
                return rx > 0.02f && rz > 0.02f;
            }
            private static float Lerp(float a, float b, float t) => a + (b - a) * CM.Clamp01(t);

            private bool ThighGap(float3 p, bool left, out float gap, out float3 outward)
            {
                gap = float.MaxValue; outward = float3.zero;
                var has = left ? (I.HasLegsL != 0 && HasThighL != 0) : (I.HasLegsR != 0 && HasThighR != 0);
                var len = left ? ThighLLen : ThighRLen;
                if (!has || len < 2 || HasProfile == 0) return false;
                var hip = left ? I.TL : I.TR; var knee = left ? I.KL : I.KR;
                var axis = CM.Sub(knee, hip);
                var len2 = CM.SqrMag(axis);
                if (len2 < 1e-6f) return false;
                var t = CM.Dot(CM.Sub(p, hip), axis) / len2;
                if (t < -0.05f || t > 1f) return false;
                t = CM.Clamp01(t);
                var off = CM.Sub(p, CM.Add(hip, CM.Mul(axis, t)));
                var d = CM.Mag(off);
                if (d < 1e-5f) { off = I.Right; d = 1e-5f; }
                float r;
                const int stations = TorsoProfile.ThighStations;
                if (len == stations * 4)
                {
                    var lo = CM.Rotate(CM.Inverse(HipsFrame()), off);
                    var th = CM.Atan2(lo.z, lo.x);
                    float c = CM.Cos(th), sn = CM.Sin(th);
                    var f = t * (stations - 1);
                    var i = math.min((int)f, stations - 2);
                    r = CM.Lerp(R(left, i, c, sn), R(left, i + 1, c, sn), f - i);
                }
                else
                {
                    var f = t * (len - 1);
                    var i = math.min((int)f, len - 2);
                    r = CM.Lerp(Rad(left, i), Rad(left, i + 1), f - i);
                }
                r *= CM.Max(0.01f, I.LossyY);
                gap = d - r;
                outward = CM.Div(off, d);
                return true;
            }
            private float Rad(bool left, int i) => left ? ThighL[i] : ThighR[i];
            private float R(bool left, int st, float c, float sn) => Rad(left, st * 4 + 0) * CM.Max(0f, c) * CM.Max(0f, c) + Rad(left, st * 4 + 1) * CM.Max(0f, sn) * CM.Max(0f, sn)
                + Rad(left, st * 4 + 2) * CM.Max(0f, -c) * CM.Max(0f, -c) + Rad(left, st * 4 + 3) * CM.Max(0f, -sn) * CM.Max(0f, -sn);

            /// <summary>ArmClearance.Gap(p, out gap, out inward).</summary>
            private bool Gap(float3 p, out float gap, out float3 inward)
            {
                gap = 0f; inward = float3.zero;
                var best = float.MaxValue;
                for (var leg = 0; leg < 2; leg++)
                    if (ThighGap(p, leg == 0, out var g, out var o) && g < best)
                    {
                        best = g;
                        var flat = new float3(-o.x, 0f, -o.z);
                        inward = CM.SqrMag(flat) > 1e-8f ? CM.Norm(flat) : CM.Neg(o);
                    }
                var rot = HipsFrame();
                var scale = CM.Max(0.01f, I.LossyY);
                var local = CM.Div(CM.Rotate(CM.Inverse(rot), CM.Sub(p, I.Hips)), scale);
                var thighs = HasThighL != 0 && local.y < Fork;
                if (thighs || !Sample(local.y, out var cx, out var cz, out var rx, out var rz))
                {
                    if (best == float.MaxValue || best <= 0f) return false;
                    gap = best;
                    return true;
                }
                var dx = (local.x - cx) / rx;
                var dz = (local.z - cz) / rz;
                var q = CM.Sqrt(dx * dx + dz * dz);
                if (q <= 1f) return false;
                float ddx = local.x - cx, ddz = local.z - cz;
                var dmag = CM.Sqrt(ddx * ddx + ddz * ddz);
                var sectionGap = dmag * (1f - 1f / q) * scale;
                if (sectionGap < best) { best = sectionGap; inward = CM.Rotate(rot, CM.Norm(new float3(-ddx, 0f, -ddz))); }
                if (best <= 0f) return false;
                gap = best;
                return true;
            }

            /// <summary>ArmClearance.Inside.</summary>
            private bool Inside(float3 p, float margin, out float3 push)
            {
                push = float3.zero;
                for (var leg = 0; leg < 2; leg++)
                    if (ThighGap(p, leg == 0, out var g, out var o) && g < margin && (margin - g) > CM.Mag(push))
                        push = CM.Mul(o, margin - g);
                var rot = HipsFrame();
                var scale = CM.Max(0.01f, I.LossyY);
                var local = CM.Div(CM.Rotate(CM.Inverse(rot), CM.Sub(p, I.Hips)), scale);
                if (HasThighL != 0 && local.y < Fork) return CM.SqrMag(push) > 0f;
                if (!Sample(local.y, out var cx, out var cz, out var rx, out var rz)) return CM.SqrMag(push) > 0f;
                rx += margin / scale; rz += margin / scale;
                var dx = (local.x - cx) / rx;
                var dz = (local.z - cz) / rz;
                var q = CM.Sqrt(dx * dx + dz * dz);
                if (q >= 1f) return CM.SqrMag(push) > 0f;
                float wx, wz;
                if (q > 0.05f) { wx = dx / q; wz = dz / q; } else { wx = local.x >= cx ? 1f : -1f; wz = 0f; }
                float ex = cx + wx * rx, ez = cz + wz * rz;
                float mx = ex - local.x, mz = ez - local.z;
                var section = CM.Mul(CM.Rotate(rot, new float3(mx, 0f, mz)), scale);
                if (CM.SqrMag(section) > CM.SqrMag(push)) push = section;
                return true;
            }

            /// <summary>ArmClearance.Need.</summary>
            private float4 Need(int upper, int lower, int hand, bool left, float margin)
            {
                var shoulder = Pos(upper); var elbow = Pos(lower); var wrist = Pos(hand);
                var along = CM.Sub(wrist, elbow);
                var best = 0f; var axis = float3.zero;
                int knuckle = Bone(left ? NLMid : NRMid), tip = Bone(left ? NLMidD : NRMidD);
                var handDir = knuckle >= 0 ? CM.Norm(CM.Sub(Pos(knuckle), wrist)) : CM.Norm(along);
                var end = tip >= 0 ? Pos(tip) : CM.Add(wrist, CM.Mul(handDir, 0.16f));
                var size = CM.Max(0.5f, I.LossyY);
                for (var k = 0; k < 6; k++)
                {
                    var skin = size * (k == 0 ? 0.045f : k == 1 ? 0.04f : k == 2 ? 0.03f : k == 3 ? 0.02f : k == 4 ? 0.015f : 0.01f);
                    float3 p;
                    if (k == 0) p = elbow;
                    else if (k == 1) p = new float3(elbow.x + (wrist.x - elbow.x) * 0.5f, elbow.y + (wrist.y - elbow.y) * 0.5f, elbow.z + (wrist.z - elbow.z) * 0.5f);
                    else if (k == 2) p = wrist;
                    else if (k == 3) p = CM.Add(wrist, CM.Mul(handDir, 0.08f));
                    else if (k == 4) p = knuckle >= 0 ? Pos(knuckle) : CM.Add(wrist, CM.Mul(handDir, 0.1f));
                    else p = end;
                    if (!Inside(p, margin + skin, out var push)) continue;
                    var arm = CM.Sub(p, shoulder);
                    var a = CM.Atan2(CM.Mag(push), CM.Mag(arm)) * CM.Rad2Deg;
                    if (a <= best) continue;
                    var ax = CM.Cross(arm, push);
                    if (CM.SqrMag(ax) < 1e-8f) continue;
                    best = a;
                    axis = CM.Norm(ax);
                }
                return new float4(best, axis);
            }

            private void Clear(int upper, int lower, int hand, bool left, ref float angle, ref float3 axis, float dt)
            {
                if (upper < 0 || lower < 0 || hand < 0) return;
                var r = Need(upper, lower, hand, left, S.Margin);
                if (r.x > 0f) axis = r.yzw;
                angle = r.x >= angle ? r.x : CM.MoveTowards(angle, r.x, Ease(S.Release * dt));
                if (angle <= 0.01f) return;
                SetRot(upper, CM.QMul(CM.AngleAxis(angle, axis), Rot(upper)));
                var r2 = Need(upper, lower, hand, left, S.Margin);
                if (r2.x > 0.01f) SetRot(upper, CM.QMul(CM.AngleAxis(r2.x, r2.yzw), Rot(upper)));
            }
        }
    }
}
