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
    /// The gait sets are named here; each gait's own speed and its subject's hip height are its sidecar's (Motion/&lt;clip&gt;.json),
    /// written into Pace.Clips.g.cs (this class's other part) by LocomotionBuild.Derive from the same sidecars it builds the
    /// controller's thresholds from, in one pass (MotionImportPostprocessor.ConfigureAll). Until 2026-12 the speeds were copied
    /// here by hand and a sidecar's new speed left the copy behind (the women's jog_f, B100); DerivedAssetTests and
    /// tools/qa/derived_guard.mjs fail while Pace.Clips.g.cs is not what the sidecars make.
    /// </summary>
    public static partial class Pace
    {
        private static readonly int SpeedId = Animator.StringToHash("Speed"), SneakRateId = Animator.StringToHash("SneakRate"),
            RateId = Animator.StringToHash("LocoRate"), SexId = Animator.StringToHash("Sex"), GaitId = Animator.StringToHash("Gait");

        /// <summary>A captured gait as its sidecar has it (Pace.Clips.g.cs): its name, its own speed, m/s, and its subject's hip
        /// height, m. A name the sidecars do not hold is an error (its speed and hip read 0).</summary>
        public static (string Name, float Speed, float Hip) Captured(string name)
        {
            float speed = 0f, hip = 0f;
            var found = false;
            Sidecar(name, ref speed, ref hip, ref found);
            if (!found) Debug.LogError($"Pace: no sidecar speed for the gait {name} in Pace.Clips.g.cs (MotionImportPostprocessor.ConfigureAll writes it from Motion/{name}.json)");
            return (name, speed, hip);
        }

        /// <summary>Pace.Clips.g.cs's lookup (generated from the sidecars; left as it is when the gait is not there).</summary>
        static partial void Sidecar(string name, ref float speed, ref float hip, ref bool found);

        private static (string Name, float Speed, float Hip)[][] Sets(string[][] names) =>
            System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(names, set => System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(set, n => Captured(n)))));

        private static readonly (string Name, float Speed, float Hip) Sneak = Captured("sneak");
        /// <summary>The captured sneak's own speed (Motion/sneak.json), m/s, and its subject's hip height, m.</summary>
        public static readonly float SneakSpeed = Sneak.Speed, SneakHip = Sneak.Hip;
        /// <summary>The men's moving clips, by gait set, each slowest first (Motion/&lt;clip&gt;.json: their speed, m/s, and their
        /// subject's hip height, m; LocomotionBuild puts them at these speeds in the men's trees; the gate checks the two agree).
        /// Each man walks one set, by a hash of who he is (<see cref="SetSex"/>), so a crowd does not move in step; a set mixes
        /// subjects but plays one clip at a time. Motion set v6 (2026-11-17, docs/MOTION_ROOT_CAUSE.md §7): every gait's stance
        /// feet planted in the converter (the sole's contact point held still from touchdown to toe-off by leg IK) and its speed
        /// the one at which that point stands still; walks closed loops (v4's convention: v5's open walks lifted a stance foot
        /// 2.7-3.1 cm on two men in the game, W6), jogs and runs open (v5's); men's walks from CMU 07, 08, 104 and ACCAD
        /// Male1/Male2, jogs CMU 35_17 (`jog`) and 16_35 (`jog_b`); out: `walk_brisk` (138 steps/min at 1.97 m/s, past real
        /// walkers' 135), `walk_c` (its walk ratio past real people's), `jog_c` and `run_b` (CMU 104's runs: the capture's
        /// solver turns the feet over 60-160° between frames).
        /// The sets by name (tools/qa/locomotion_guard.mjs reads them here, one set a line); the numbers their sidecars'.</summary>
        public static readonly string[][] MenGaits =
        {
            new[] { "walk_slow", "walk", "jog", "run" },
            new[] { "walk_slow_b", "walk_d", "walk_brisk_b", "jog_b", "run_c" },
            // (walk_b alone after the slow walk left the townsfolk's 1.25 m/s between the two, played at 0.78: P1)
            new[] { "walk_slow", "walk", "walk_b", "jog", "run" },
        };
        public static readonly (string Name, float Speed, float Hip)[][] MenSets = Sets(MenGaits);
        /// <summary>The women's (one set: the free captures hold one woman's normal walk and one usable jog): ACCAD Female1's
        /// walk (B13, 1.15 m/s, set v4's cut; the player's 1.4 m/s plays it at about 1.2, a brisk 120 steps a minute, the
        /// townsfolk's 1.25 at about 1.09: game speed never depends on sex) and CMU 141_02's jog (`jog_f`, a woman's capture, an
        /// open loop), with `jog` (CMU 35_17, set v6's plant of the take set v1's retired `jog_v1` cut) after it only for a woman
        /// whose legs would play `jog_f` past <see cref="RateMax"/> (P1). Her slower walks (`walk_f`, `walk_f_c`, `walk_f_long`, 0.96-1.08 m/s) would be picked at the townsfolk's pace
        /// past a natural cadence; `walk_f_n` fails the clip QA's slide check; `jog_f_b` (CMU 141_03) creeps through its stance
        /// in the clip itself, so its stride is 0.70 of its speed and it would play at 1.59 (P1).
        /// The set by name, as the men's.</summary>
        public static readonly string[][] WomenGaits =
        {
            new[] { "walk_f_b", "jog_f", "jog" },
        };
        public static readonly (string Name, float Speed, float Hip)[][] WomenSets = Sets(WomenGaits);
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

        /// <summary>Below this hip height (m) a body is a child's: the grown people's stand at 0.89 and over, the children's (V175) at 0.75 to 0.76.</summary>
        public const float ChildHip = 0.82f;
        /// <summary>The walking pace of a body whose hips stand <paramref name="hip"/> m high where a grown person walks at
        /// <paramref name="pace"/>: a child's is slower by the square root of the legs' length (walkers of different sizes move alike at the
        /// same Froude number, v² / g h). At the grown people's 1.25 m/s the girl's only walk was hurried to 1.31 of its own cadence, where
        /// 1.25 may be (P1, 2026-12-28); at her own 1.12 m/s it plays at 1.19.</summary>
        public static float Own(float pace, float hip) => hip >= ChildHip ? pace : pace * Mathf.Sqrt(hip / FootPlant.SourceHip);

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
        /// stands in the take, the bodies' on their root, their humanScale 2.6 % smaller): 2-4 % shorter.
        /// Again on 2026-12-19, the clavicles hung from the chest: humanScale women 1.0077 -> 1.0066, men 1.0164 -> 1.0166. 1 where unmeasured.</summary>
        public static readonly System.Collections.Generic.Dictionary<string, float> StrideMen = new()
        {
            ["walk_slow"] = 1.098f, ["walk_slow_b"] = 1.114f, ["walk_d"] = 1.009f, ["walk"] = 1.100f, ["walk_b"] = 1.102f, ["walk_brisk_b"] = 1.017f,
            ["jog"] = 1.085f, ["jog_b"] = 1.092f, ["run"] = 1.129f, ["run_c"] = 0.983f
        };
        public static readonly System.Collections.Generic.Dictionary<string, float> StrideWomen = new()
        {
            ["walk_f_b"] = 0.988f, ["jog_f"] = 1.067f, ["jog"] = 1.042f
        };
        public static float Stride(string clip, bool female) => (female ? StrideWomen : StrideMen).TryGetValue(clip, out var k) ? k : 1f;

        /// <summary>The same, over a set of clips (<see cref="ClipsOf"/>).</summary>
        public static (float Speed, float Rate) For(float speed, float hip, (string Name, float Speed, float Hip)[] Clips, bool female)
        {
            hip = Mathf.Max(0.3f, hip);
            float Rate(int i) => speed * Clips[i].Hip / (hip * Clips[i].Speed * Stride(Clips[i].Name, female));
            // the slowest gait that reaches the pace without hurrying past RateMax (people do not break into a run while a
            // jog will do: the run's arms swung past their cap at a jogging pace, W3, 2026-11-06)
            var best = Clips.Length - 1;
            for (var i = 0; i < Clips.Length; i++) if (Rate(i) <= RateMax) { best = i; break; }
            var rate = Rate(best);
            // slower than the slowest walk is played at its own cadence: blended with the idle
            if (best == 0 && rate < RateMin) return (speed * Clips[0].Hip / (hip * Stride(Clips[0].Name, female)), 1f);
            // between two gaits' ranges: the nearer cadence
            if (best > 0 && rate < RateMin && Mathf.Abs(Mathf.Log(Rate(best - 1))) < Mathf.Abs(Mathf.Log(rate))) { best--; rate = Rate(best); }
            return (Clips[best].Speed, Mathf.Clamp(rate, 0.5f, 1.6f));
        }

        /// <summary>The fastest the legs' cadence goes (a share of a gait's own): past it the body outruns its legs (the gait above takes
        /// over well before, at <see cref="RateMax"/>).</summary>
        public const float RateCap = 1.6f;

        /// <summary>(K2) The ground speed, on a body with hips <paramref name="hip"/> m high, of the locomotion blend at the selector's
        /// value <paramref name="p"/>, each clip at its own cadence: the Animator's own Simple1D weights over the set's thresholds as the
        /// controller is built (LocomotionBuild: the idle at 0, each gait at its sidecar speed, which is this set's Speed) times each gait's
        /// stride speed on the body (its Speed x <see cref="Stride"/> x the body's hip over its actor's, as <see cref="For"/>'s rate).</summary>
        public static float Nominal(float p, float hip, (string Name, float Speed, float Hip)[] clips, bool female)
        {
            hip = Mathf.Max(0.3f, hip);
            float V(int i) => i < 0 ? 0f : clips[i].Speed * Stride(clips[i].Name, female) * hip / clips[i].Hip;
            float T(int i) => i < 0 ? 0f : clips[i].Speed;
            if (p <= 0f) return 0f;
            for (var i = 0; i < clips.Length; i++)
                if (p <= T(i)) return Mathf.Lerp(V(i - 1), V(i), (p - T(i - 1)) / Mathf.Max(1e-4f, T(i) - T(i - 1)));
            return V(clips.Length - 1);
        }

        /// <summary>Sets "Speed" and "LocoRate" (and "SneakRate" when sneaking) for a body moving at <paramref name="speed"/> m/s, from one
        /// source, the body's own speed (K2, ruled 2026-12-04). The gait selector ("Speed") is eased over <paramref name="damp"/> only for a
        /// switch between gaits; from the idle to the slowest gait it follows the body's speed at once (at the gait's own cadence), so the
        /// walk's weight falls with the speed and no stride is held at a stop. The cadence ("LocoRate") is the body's speed over the ground
        /// speed of the blend the Animator plays at the selector's value on this body (<see cref="Nominal"/>), each frame and not eased: the
        /// legs cover the ground the body covers. (Both eased before, each lagging a slowing body: the played stride 0.19 m/s over the body's
        /// in a fight's last half metre, 1.29 times it in the last 10 cm, T56.)</summary>
        public static void Set(Animator a, float speed, bool sneaking = false, float damp = 0.12f, float dt = -1f)
        {
            if (a == null) return;
            if (dt < 0f) dt = Time.deltaTime;
            var hip = Hip(a); var clips = ClipsOf(a); var female = Female(a);
            var (s, rate) = For(speed, hip, clips, female);
            var slowest = clips[0].Speed;   // (the set's gaits in ascending order of speed, as For reads them)
            if (damp > 0f && (s > slowest || a.GetFloat(SpeedId) > slowest)) a.SetFloat(SpeedId, s, damp, dt);
            else a.SetFloat(SpeedId, s);
            var nominal = Nominal(a.GetFloat(SpeedId), hip, clips, female);
            rate = nominal > 0.05f ? Mathf.Clamp(speed / nominal, 0f, RateCap) : 1f;
            a.SetFloat(RateId, rate);
            if (sneaking) a.SetFloat(SneakRateId, Mathf.Clamp(speed * SneakHip / (hip * SneakSpeed), 0f, 1.6f), 0.1f, dt);
        }
    }
}
