using UnityEngine;

namespace SecondFace.Game.People
{
    /// <summary>
    /// The locomotion's pace for a body moving at a speed (docs/PEOPLE_MOTION.md W1, W2). A retargeted stride is as long as
    /// the legs that take it, so each captured clip moves this body at its own speed times this body's hips over the
    /// subject's. One clip plays at a time, the one whose cadence needs the least change, sped up or slowed to the pace
    /// ("LocoRate" on the locomotion state): two captured strides blended (a long-legged man's walk fell between the slow
    /// walk and the walk, his jog between the brisk walk and the jog) put the planted foot of neither on the ground and slid
    /// it at up to 4 m/s, 2026-11-06. Below the slowest walk's range the walk blends with the idle (setting off, stopping).
    /// Everything that moves a person sets the pace here (the walker, the townsfolk, the gate).
    /// </summary>
    public static class Pace
    {
        private static readonly int SpeedId = Animator.StringToHash("Speed"), SneakRateId = Animator.StringToHash("SneakRate"),
            RateId = Animator.StringToHash("LocoRate"), SexId = Animator.StringToHash("Sex"), GaitId = Animator.StringToHash("Gait");
        /// <summary>The captured sneak's own speed (Motion/sneak.json), m/s, and its subject's hip height, m.</summary>
        public const float SneakSpeed = 0.780f, SneakHip = 0.9411f;
        /// <summary>The men's moving clips, by gait set, each slowest first (Motion/&lt;clip&gt;.json: their speed, m/s, and their
        /// subject's hip height, m; LocomotionBuild puts them at these speeds in the men's trees; the gate checks the two agree).
        /// Each man walks one set, by a hash of who he is (<see cref="SetSex"/>), so a crowd does not move in step; a set mixes
        /// subjects but plays one clip at a time. Motion set v6 (2026-11-17, docs/MOTION_ROOT_CAUSE.md §7): every gait's stance
        /// feet planted in the converter (the sole's contact point held still from touchdown to toe-off by leg IK) and its speed
        /// the one at which that point stands still; walks closed loops (v4's convention: v5's open walks lifted a stance foot
        /// 2.7-3.1 cm on two men in the game, W6), jogs and runs open (v5's); men's walks from CMU 07, 08, 104 and ACCAD
        /// Male1/Male2, jogs CMU 35_17 (`jog`) and 16_35 (`jog_b`); out: `walk_brisk` (138 steps/min at 1.97 m/s, past real
        /// walkers' 135), `walk_c` (its walk ratio past real people's), `jog_c` and `run_b` (CMU 104's runs: the capture's
        /// solver turns the feet over 60-160° between frames).</summary>
        public static readonly (string Name, float Speed, float Hip)[][] MenSets =
        {
            new[] { ("walk_slow", 0.959f, 0.9317f), ("walk", 1.356f, 0.9317f), ("jog", 3.119f, 1.0002f), ("run", 3.261f, 0.9924f) },
            new[] { ("walk_slow_b", 0.880f, 0.9337f), ("walk_d", 1.310f, 0.9859f), ("walk_brisk_b", 1.663f, 0.9082f), ("jog_b", 2.729f, 0.9684f), ("run_c", 3.726f, 0.9082f) },
            // (walk_b alone after the slow walk left the townsfolk's 1.25 m/s between the two, played at 0.78: P1)
            new[] { ("walk_slow", 0.959f, 0.9317f), ("walk", 1.356f, 0.9317f), ("walk_b", 1.567f, 0.8998f), ("jog", 3.119f, 1.0002f), ("run", 3.261f, 0.9924f) },
        };
        /// <summary>The women's (one set: the free captures hold one woman's normal walk and one usable jog): ACCAD Female1's
        /// walk (B13, 1.15 m/s, set v4's cut; the player's 1.4 m/s plays it at about 1.2, a brisk 120 steps a minute, the
        /// townsfolk's 1.25 at about 1.09: game speed never depends on sex) and CMU 141_02's jog (`jog_f`, a woman's capture, an
        /// open loop), with `jog` (CMU 35_17, set v6's plant of the take set v1's retired `jog_v1` cut) after it only for a woman
        /// whose legs would play `jog_f` past <see cref="RateMax"/> (P1). Her slower walks (`walk_f`, `walk_f_c`, `walk_f_long`, 0.96-1.08 m/s) would be picked at the townsfolk's pace
        /// past a natural cadence; `walk_f_n` fails the clip QA's slide check; `jog_f_b` (CMU 141_03) creeps through its stance
        /// in the clip itself, so its stride is 0.70 of its speed and it would play at 1.59 (P1).</summary>
        public static readonly (string Name, float Speed, float Hip)[][] WomenSets =
        {
            new[] { ("walk_f_b", 1.110f, 0.8747f), ("jog_f", 2.063f, 0.8433f), ("jog", 3.119f, 1.0002f) },
        };
        /// <summary>Every moving clip any set holds (the gate checks each against its sidecar).</summary>
        public static readonly (string Name, float Speed, float Hip)[] Clips =
            System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Distinct(System.Linq.Enumerable.SelectMany(System.Linq.Enumerable.Concat(MenSets, WomenSets), x => x)));

        /// <summary>A woman's body (the controller's "Sex" set to 1 by <see cref="SetSex"/>).</summary>
        public static bool Female(Animator a) => a != null && Has(a, SexId) && a.GetFloat(SexId) > 0.5f;
        /// <summary>Gives a body its sex's clips (the locomotion's "Sex": 0 the men's trees, 1 the women's) and its own gait set
        /// among them ("Gait", by a hash of <paramref name="key"/>, the person's id; their object's name when none).</summary>
        public static void SetSex(Animator a, bool male, string key = null)
        {
            if (a == null) return;
            if (Has(a, SexId)) a.SetFloat(SexId, male ? 0f : 1f);
            if (Has(a, GaitId)) a.SetFloat(GaitId, Hash(key ?? a.gameObject.name) % (uint)(male ? MenSets : WomenSets).Length);
        }
        /// <summary>The moving clips this body's locomotion plays (its sex's, its gait set).</summary>
        public static (string Name, float Speed, float Hip)[] ClipsOf(Animator a)
        {
            var sets = Female(a) ? WomenSets : MenSets;
            var i = a != null && Has(a, GaitId) ? Mathf.Clamp(Mathf.RoundToInt(a.GetFloat(GaitId)), 0, sets.Length - 1) : 0;
            return sets[i];
        }
        private static readonly System.Collections.Generic.Dictionary<(RuntimeAnimatorController, int), bool> HasParam = new();
        private static bool Has(Animator a, int id)
        {
            var c = a.runtimeAnimatorController;
            if (c == null) return false;
            if (HasParam.TryGetValue((c, id), out var has)) return has;
            has = false;
            foreach (var p in a.parameters) if (p.nameHash == id) has = true;
            HasParam[(c, id)] = has;
            return has;
        }
        private static uint Hash(string s)
        {
            unchecked
            {
                var h = 2166136261u;
                foreach (var c in s) h = (h ^ c) * 16777619u;
                return h;
            }
        }

        /// <summary>The cadence a clip may be played at before the next (faster) clip takes over, as a share of its own.</summary>
        public const float RateMin = 0.8f, RateMax = 1.25f;

        /// <summary>This body's hip height, m (the foot plant measures it; the captured walkers' when it cannot).</summary>
        public static float Hip(Animator a) => a != null && a.TryGetComponent<FootPlant>(out var fp) ? FootPlant.SourceHip / Mathf.Max(0.01f, fp.PaceScale) : FootPlant.SourceHip;

        /// <summary>The "Speed" and "LocoRate" for a body with hips <paramref name="hip"/> m high moving at
        /// <paramref name="speed"/> m/s.</summary>
        public static (float Speed, float Rate) For(float speed, float hip) => For(speed, hip, MenSets[0], false);

        /// <summary>The stride each clip takes on a body, as a share of what its speed scaled by the body's hip height over its
        /// actor's gives: measured on the sole's contact points at their lowest (in contact in the capture), the clip played
        /// in place at its own cadence on bodies as the game makes them (PaceCalibrationTests: the same to three decimals on
        /// every body of a sex). Measured on motion set v6.1's planted gaits, each retargeted from its own file's T-pose
        /// (2026-11-17, Business_Female_01, Female_Adult_07, Construction_Male_02, Male_Adult_11: test-results/pace_calibration.txt;
        /// the clips' own factor is 1.000, so what is left is the retarget to the body; retargeted from configurations of the
        /// takes' first keys instead, as Unity fills them, they read up to 0.07 apart). Before it, the men's clips were played 4-13 % faster than their strides covered the ground and the
        /// women's jog 9 %: the planted foot ran back under a held foot, at a woman's jog's touchdown 0.3-0.45 m/s before the
        /// hold took it (W1 0 → 13 over the cast, docs/MOTION_ROOT_CAUSE.md §7). Measured again on 2026-11-18 (Business_Female_01,
        /// Construction_Male_02) with the T-poses stood on their ground (docs/MOTION_ROOT_CAUSE.md §9: each clip's as its actor
        /// stands in the take, the bodies' on their root, their humanScale 2.6 % smaller): 2-4 % shorter. 1 where unmeasured.</summary>
        public static readonly System.Collections.Generic.Dictionary<string, float> StrideMen = new()
        {
            ["walk_slow"] = 1.097f, ["walk_slow_b"] = 1.114f, ["walk_d"] = 1.008f, ["walk"] = 1.100f, ["walk_b"] = 1.102f, ["walk_brisk_b"] = 1.017f,
            ["jog"] = 1.085f, ["jog_b"] = 1.092f, ["run"] = 1.129f, ["run_c"] = 0.983f
        };
        public static readonly System.Collections.Generic.Dictionary<string, float> StrideWomen = new()
        {
            ["walk_f_b"] = 0.989f, ["jog_f"] = 1.068f, ["jog"] = 1.044f
        };
        public static float Stride(string clip, bool female) => (female ? StrideWomen : StrideMen).TryGetValue(clip, out var k) ? k : 1f;

        /// <summary>The same, over a set of clips (<see cref="ClipsOf"/>), for a body with no gait in hand (setting off): the gait
        /// <see cref="Set"/> starts from (R4, ruled 2026-12-03; the gate's pace cells read it).</summary>
        public static (float Speed, float Rate) For(float speed, float hip, (string Name, float Speed, float Hip)[] Clips, bool female)
        {
            hip = Mathf.Max(0.3f, hip);
            var c = Pick(speed, hip, Clips, female, -1, out _);
            return (Param(c, speed, hip, Clips, female), Mathf.Clamp(RateOf(c, speed, hip, Clips, female), 0.5f, 1.6f));
        }

        // ---- the gait (R4, ruled 2026-12-03) -------------------------------------------------------------------------------------------
        // One clip at a time, always, rate-fitted; a blend only ever as a change of gait. Within a family (the walks; the jogs and runs) the
        // clip in hand is kept while its rate stays within RateMin-RateMax and changed only when it leaves (the bands' overlap is the
        // hysteresis: no change at a steady pace). Between the families at the walk-run transition, Froude 0.5: v = sqrt(0.5 g h), h the hip
        // height (gaits are dynamically similar at equal u²/gh, Alexander 1984, IJRR 3(2); the transition at about 0.5, Alexander 1989,
        // Physiol Rev 69; people's preferred transition 2.06 m/s, Hreljac 1993, MSSE 25(10); it is a sudden change of phasing, with
        // hysteresis, Diedrich & Warren 1995). Every change is a crossfade of one step, from a foot's contact to the next, the clips aligned
        // at the build so every clip's left touchdown is the tree's time 0 (LocomotionBuild.Offsets, from the converter's contacts, the
        // StepRecord), the Speed set straight (no damp drags it through a blend). Where no clip of the family fits its band (a gap the
        // library leaves: a short woman's walk at the player's 1.4 m/s), the family's clip nearest in cadence plays beyond its band; the
        // farthest any body went is kept (<see cref="Beyond"/>). Below the slowest walk's band the walk blends with the idle (setting off,
        // stopping) in the continuous form: the walk's weight w at the rate 1 - (1 - RateMin) w, its stride covering the pace exactly, the
        // idle at its own rate at a stand, the walk alone at RateMin at the band's floor.
        /// <summary>The walk-run transition's Froude number.</summary>
        public const float TransitionFroude = 0.5f;
        /// <summary>The walk-run transition for a body with hips <paramref name="hip"/> m high (m/s).</summary>
        public static float Transition(float hip) => Mathf.Sqrt(TransitionFroude * 9.81f * Mathf.Max(0.3f, hip));
        /// <summary>Whether a clip is of the running family (a jog or a run).</summary>
        public static bool Runs(string clip) => clip.StartsWith("jog") || clip.StartsWith("run");
        /// <summary>The farthest past its band a clip has been played in a gap (its rate; 1 for none), and by which clip at what speed.</summary>
        public static float Beyond { get; private set; } = 1f;
        public static string BeyondWho { get; private set; }

        /// <summary>A clip's pace at its own cadence on this body (m/s).</summary>
        private static float U(int i, float hip, (string Name, float Speed, float Hip)[] Clips, bool female) => Clips[i].Speed * hip * Stride(Clips[i].Name, female) / Clips[i].Hip;
        private static bool Idle(int c, float speed, float hip, (string Name, float Speed, float Hip)[] Clips, bool female) => c == 0 && !Runs(Clips[0].Name) && speed < U(0, hip, Clips, female) * RateMin;
        /// <summary>The walk's weight in the idle blend (the continuous form above).</summary>
        private static float IdleW(float speed, float hip, (string Name, float Speed, float Hip)[] Clips, bool female)
        {
            var k = 1f - RateMin; var x = Mathf.Max(0f, speed) / U(0, hip, Clips, female);
            return Mathf.Clamp01((1f - Mathf.Sqrt(Mathf.Max(0f, 1f - 4f * k * x))) / (2f * k));
        }
        /// <summary>The tree's Speed for clip <paramref name="c"/> at a pace (its threshold; in the idle blend, the walk's weight times it).</summary>
        private static float Param(int c, float speed, float hip, (string Name, float Speed, float Hip)[] Clips, bool female) =>
            Idle(c, speed, hip, Clips, female) ? IdleW(speed, hip, Clips, female) * Clips[0].Speed : Clips[c].Speed;
        /// <summary>The cadence clip <paramref name="c"/> plays at for a pace (unclamped).</summary>
        private static float RateOf(int c, float speed, float hip, (string Name, float Speed, float Hip)[] Clips, bool female) =>
            Idle(c, speed, hip, Clips, female) ? 1f - (1f - RateMin) * IdleW(speed, hip, Clips, female) : speed / U(c, hip, Clips, female);

        /// <summary>The clip a body at a pace plays, given the one in hand (<paramref name="cur"/>, -1: none); <paramref name="beyond"/>
        /// the rate when it plays past its band in a gap (0: within).</summary>
        public static int Pick(float speed, float hip, (string Name, float Speed, float Hip)[] Clips, bool female, int cur, out float beyond)
        {
            beyond = 0f;
            var runs = speed >= Transition(hip);
            bool Fits(int i) { var r = speed / U(i, hip, Clips, female); return Runs(Clips[i].Name) == runs && r >= RateMin && r <= RateMax; }
            if (!runs && Idle(0, speed, hip, Clips, female)) return 0;
            if (cur >= 0 && cur < Clips.Length && Fits(cur)) return cur;
            for (var i = 0; i < Clips.Length; i++) if (Fits(i)) return i;
            var best = -1; var bestD = float.MaxValue;
            for (var i = 0; i < Clips.Length; i++)
            {
                if (Runs(Clips[i].Name) != runs) continue;
                var d = Mathf.Abs(Mathf.Log(Mathf.Max(1e-4f, speed / U(i, hip, Clips, female))));
                if (d < bestD) { bestD = d; best = i; }
            }
            if (best < 0) return cur >= 0 && cur < Clips.Length ? cur : 0;
            beyond = speed / U(best, hip, Clips, female);
            return best;
        }

        private sealed class Gait
        {
            public (string Name, float Speed, float Hip)[] Set;
            public int Clip = -1, To = -1;
            public bool Waiting, Fading;
            public float Last = float.NaN, P0, P1;
        }
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Animator, Gait> Gaits = new();
        private static readonly int LocomotionId = Animator.StringToHash("Locomotion");

        /// <summary>A clip's contacts in the tree's time (its left touchdown at 0, by the build's offsets) and its loop (s), from the
        /// game's record of contact; (0, 0.5, 1) where it holds none.</summary>
        private static (float Right, float Length) Contacts(string clip)
        {
            var rec = StepRecord.Loaded;
            if (rec != null && rec.Clips != null)
                foreach (var c in rec.Clips)
                    if (c != null && c.Name == clip && c.DownL != null && c.DownL.Length >= 2 && c.DownR != null && c.DownR.Length >= 2)
                    { var r = c.DownR[0] - c.DownL[0]; return (r - Mathf.Floor(r), Mathf.Max(0.05f, c.Length)); }
            return (0.5f, 1f);
        }

        /// <summary>Sets "Speed" and "LocoRate" (and "SneakRate" when sneaking) for a body moving at <paramref name="speed"/> m/s: the gait
        /// above, a change of clip crossfaded over one step; <paramref name="damp"/> smooths the cadence only.</summary>
        public static void Set(Animator a, float speed, bool sneaking = false, float damp = 0.12f, float dt = -1f)
        {
            if (a == null) return;
            if (dt < 0f) dt = Time.deltaTime;
            var hip = Mathf.Max(0.3f, Hip(a)); var clips = ClipsOf(a); var fem = Female(a);
            var g = Gaits.GetValue(a, _ => new Gait());
            if (g.Set != clips || g.Clip < 0 || g.Clip >= clips.Length) { g.Set = clips; g.Clip = Pick(speed, hip, clips, fem, -1, out _); g.Waiting = g.Fading = false; g.Last = float.NaN; }
            var t = Pick(speed, hip, clips, fem, g.Clip, out var beyond);
            if (beyond > 0f && Mathf.Abs(Mathf.Log(beyond)) > Mathf.Abs(Mathf.Log(Beyond))) { Beyond = beyond; BeyondWho = $"{clips[t].Name} at {speed:0.00} m/s, hips {hip:0.000} m"; }
            // the tree's time: a change of clip waits for a foot's contact and takes the step to the next (out of the locomotion, at once)
            var info = a.GetCurrentAnimatorStateInfo(0);
            var inLoco = info.shortNameHash == LocomotionId && !a.IsInTransition(0);
            var now = info.normalizedTime;
            if (!inLoco || float.IsNaN(g.Last) || now < g.Last)
            {
                // (out of the locomotion, or its time begun again: a crossfade in hand is finished, the gait taken at once)
                if (g.Fading) { g.Clip = g.To; g.Fading = false; }
                if (!inLoco && t != g.Clip) { g.Clip = t; g.Waiting = false; }
                g.Last = now;
            }
            if (!g.Fading)
            {
                if (t == g.Clip) g.Waiting = false;
                else if (inLoco)
                {
                    g.To = t; g.Waiting = true;
                    // the contacts crossed since the last frame (left at whole cycles, right at the clip's own phase)
                    var (r, _) = Contacts(clips[g.Clip].Name);
                    var k = Mathf.Floor(g.Last);
                    foreach (var p in new[] { k, k + r, k + 1f, k + 1f + r })
                        if (p > g.Last && p <= now)
                        {
                            var left = Mathf.Abs(p - Mathf.Round(p)) < 1e-4f;
                            g.P0 = p; g.P1 = left ? p + Contacts(clips[g.To].Name).Right : Mathf.Floor(p) + 1f;
                            if (g.P1 <= g.P0 + 0.05f) g.P1 = g.P0 + 0.5f;
                            g.Fading = true; g.Waiting = false; break;
                        }
                }
            }
            g.Last = now;
            float param, rate;
            var rc = RateOf(g.Clip, speed, hip, clips, fem);
            if (g.Fading)
            {
                var w = Mathf.Clamp01((now - g.P0) / Mathf.Max(1e-3f, g.P1 - g.P0));
                var to = g.To;
                param = Mathf.Lerp(Param(g.Clip, speed, hip, clips, fem), Param(to, speed, hip, clips, fem), w);
                var rt = RateOf(to, speed, hip, clips, fem);
                if (Idle(g.Clip, speed, hip, clips, fem) || Idle(to, speed, hip, clips, fem)) rate = Mathf.Lerp(rc, rt, w);
                else
                {
                    // the blended stride covers the pace: the cycle the tree plays, over the ground the two strides cover in it
                    float cc = Contacts(clips[g.Clip].Name).Length, ct = Contacts(clips[to].Name).Length;
                    float uc = U(g.Clip, hip, clips, fem), ut = U(to, hip, clips, fem);
                    rate = speed * ((1f - w) * cc + w * ct) / Mathf.Max(1e-4f, (1f - w) * uc * cc + w * ut * ct);
                }
                if (w >= 1f) { g.Clip = to; g.Fading = false; }
            }
            else { param = Param(g.Clip, speed, hip, clips, fem); rate = rc; }
            rate = Mathf.Clamp(rate, 0.5f, 1.6f);
            a.SetFloat(SpeedId, param);
            if (damp > 0f) a.SetFloat(RateId, rate, damp, dt); else a.SetFloat(RateId, rate);
            if (sneaking) a.SetFloat(SneakRateId, Mathf.Clamp(speed * SneakHip / (hip * SneakSpeed), 0f, 1.6f), 0.1f, dt);
        }
    }
}
