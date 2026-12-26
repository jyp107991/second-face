using System;
using System.Collections.Generic;
using SecondFace.Core.Inventory;

namespace SecondFace.Core.Combat
{
    /// <summary>What a fighter holds, as the animation sees it (COMBAT.md A1): the grip, the states and the holster.</summary>
    public enum Arms
    {
        /// <summary>Fists (and bolt knuckles): the guard, jabs, crosses, hooks and uppercuts.</summary>
        Unarmed = 0,
        /// <summary>A pistol or revolver: one hand at rest, both on the grip to aim (IK on a captured long-gun stance).</summary>
        Pistol = 1,
        /// <summary>A long gun (rifle, carbine, shotgun, sub-gun): the main hand on the grip, the off hand on its fore-end.</summary>
        Rifle = 2,
        /// <summary>A one-handed blade or club (knife, machete, crowbar, hatchet, wrench).</summary>
        Melee = 3,
        /// <summary>A two-handed club (bat, sledge; the spear's stand-in).</summary>
        Club2 = 4,
        /// <summary>Something thrown (a grenade, a fire bottle, a spike) as the active weapon.</summary>
        Thrown = 5,
    }

    /// <summary>How the hands are placed in a state (COMBAT.md A1, A3, A4; README v3 §2).</summary>
    public enum HandsIk
    {
        /// <summary>The clip's own hands (the weapon rides the main hand); the off hand is the clip's.</summary>
        Clip = 0,
        /// <summary>The clip's main hand; the off hand held on the weapon's <c>grip_off</c> by IK (the fix for the captured
        /// long-gun and club takes whose mimed hands drift apart: clip QA's two-hand check).</summary>
        OffHand = 1,
        /// <summary>Both hands by IK on the line from the eyes to the target (the pistol's aim, on a captured long-gun
        /// stance: README v3 §2).</summary>
        PistolAim = 2,
        /// <summary>The weapon hand by IK along a swing's arc, on a captured hook's body (one-handed slashes: README v3 §2).</summary>
        Arc = 3,
        /// <summary>No weapon in the hands (a reload's off hand at the magazine, a throw's empty off hand, hands up).</summary>
        Free = 4,
        /// <summary>A two-handed weapon's ready hold made for the body (<see cref="CombatMotion.ReadyHold"/>): the weapon's
        /// line set in the chest's frame, its main grip placed where both arms reach it with their elbows bent as a real
        /// hold bends them, the main hand on its grip and the off hand on <c>grip_off</c> by IK. The fix for the authored
        /// low-ready stopgaps (rifle_idle_ual, crouch_rifle_ual), whose arms stand straight (elbow 0-21°, clip QA) at the end
        /// of IK targets they never reached, the right hand turned so a gun on it points 54° across the chest and its
        /// grip_off 71 cm from the left shoulder against an arm of 61 cm on the clip's own skeleton: in game the off hand
        /// stood 26-46 cm from its grip (WG2, 2026-11-17).</summary>
        Hold = 5,
    }

    /// <summary>A clip's root (COMBAT_ASSETS doubt 4; the travel table of combat v2's README §2).</summary>
    public enum RootXZ
    {
        /// <summary>Its travel baked into the pose (it plays in place; the body is where the rules put it).</summary>
        Bake = 0,
        /// <summary>Its travel applied to the body (a get-up rises where it rises; a stumble stumbles; a step-in steps).</summary>
        Apply = 1,
    }

    /// <summary>How a clip's height is kept.</summary>
    public enum RootY
    {
        /// <summary>From the feet (a standing clip: the soles on the root's ground).</summary>
        Feet = 0,
        /// <summary>As captured (a crouch, a get-up, a fall: the hips' height above the floor the capture had).</summary>
        Keep = 1,
    }

    /// <summary>One clip of the combat set as the importer and the controller treat it.</summary>
    public sealed class MotionClip
    {
        public string Name;
        public RootXZ XZ;
        public RootY Y;
        /// <summary>Its root's turn applied to the body (a get-up turns as it rises); otherwise the turn stays in the pose
        /// (a hook's hips, a throw's wind-up), from the body's facing as the clip starts.</summary>
        public bool Turn;
        /// <summary>Its root's turn taken out of the pose and not applied (a stumble that spins round on its capture).</summary>
        public bool DropTurn;
        /// <summary>Played on women (f), men (m) or both, by its capture's own label (combat v2 README §3).</summary>
        public string Set = "both";
        /// <summary>The key (at the clips' 30 fps) at which the action this clip plays resolves (its json's resolve_at: a throw's
        /// release): the projectile leaves, the unit's action ends and the next turn may start; the recovery plays on. -1: none
        /// (the action resolves as before).</summary>
        public int Resolve = -1;
    }

    /// <summary>One state of the fight's Animator layers (built by Editor/Build/CombatAnimatorBuild.cs, played by name by
    /// Game/Fighting/Fighter.cs).</summary>
    public sealed class MotionState
    {
        public string Name;
        public string Layer = CombatMotion.FullLayer;
        /// <summary>(A2, ruled 2026-12-03 19:40Z) Played in place: its clip's travel is never applied, the body held on its place, and it
        /// never reaches the battle. The view's own gun handling (the long gun's lower: the quiet lower, the reload's and the hands-up's),
        /// which the battle never orders: a play the view starts on its own never changes the logic (r48a: F4 0 over 10 cm/s, F1 within
        /// 0.5 cm, the root 0 mm off its place, the arms as the applied play's).</summary>
        public bool InPlace;
        /// <summary>Men's (and everyone's, when <see cref="ClipF"/> is null) clip.</summary>
        public string Clip;
        /// <summary>Women's take (null: the same as the men's).</summary>
        public string ClipF;
        public bool Loop;
        /// <summary>The state's own speed (a long capture played quicker; 0 holds its first frame).</summary>
        public float Speed = 1f;
        /// <summary>Where it is entered (normalized time; a raise played from its second half).</summary>
        public float From;
        /// <summary>The women's own <see cref="From"/> (0: the same; no state that has one plays a clip with a <see cref="MotionClip.Resolve"/> key).</summary>
        public float FromF;
        /// <summary>Where it is entered on a body of that sex.</summary>
        public float FromFor(bool female) => female && FromF > 0f ? FromF : From;
        /// <summary>Where the fight leaves it, crossfading on (normalized; 1: its end). A long cover transition is cut at its
        /// first full stride.</summary>
        public float Cut = 1f;
        /// <summary>Where it goes at its end: <see cref="CombatMotion.ToIdle"/> (the weapon's idle, or its crouch when
        /// crouched), <see cref="CombatMotion.ToCover"/> (the weapon's crouch), or a state's name; null: it holds (a loop).</summary>
        public string Then;
        /// <summary>The crossfade into it (s).</summary>
        public float Fade = 0.2f;
        /// <summary>The crossfade out of it at its end, for everyone and (when above 0) for women (s): the body's way back to the stance it
        /// goes on in. A woman's two-handed cut ends bent well over: lifted back in <see cref="CombatMotion.Back"/> her trunk turned at up to
        /// 239 deg/s, faster than its actor ever moves hers (145), and read as a snap.</summary>
        public float Back = CombatMotion.Back, BackF;
        /// <summary>The way back's time for a body.</summary>
        public float BackFor(bool female) => female && BackF > 0f ? BackF : Back;
        public HandsIk Hands = HandsIk.Clip;
        /// <summary>The motion gate's set it is measured under (docs/PEOPLE_MOTION.md §2.7): guard, strike, aim, aim_pistol,
        /// crouch, reload, yield, hit, throw, rise, carry.</summary>
        public string Gate;
        /// <summary>Played only on men ("m": blows and slips captured from a man only, never picked for a woman) or women
        /// ("f"); null: everyone.</summary>
        public string Only;
        /// <summary>The clip for a body (women's take when there is one).</summary>
        public string ClipFor(bool female) => female && ClipF != null ? ClipF : Clip;
        /// <summary>The Animator state that plays it for a body: one state per clip (the women's take is the state's name
        /// with "_f").</summary>
        public string AnimName(bool female) => female && ClipF != null && ClipF != Clip ? Name + "_f" : Name;
    }

    /// <summary>
    /// The fight's motion (COMBAT.md A1–A8) as data, one source for the editor's build of the Animator layers, the importer's
    /// clip settings and the game's fighters: which captured clip plays in which state, for whom (women's takes where the
    /// combat set has them: combat v2 README §3), with what root motion (the travel table), where each state goes when it
    /// ends (no state is left hanging), how the hands hold each weapon, and which model each weapon of the content is held
    /// as. Clips are the staged combat set v3's (MANIFEST.json: `use`, `use_with_ik`, flagged stopgaps where nothing was
    /// captured); the states with no capture follow its README §2 (a procedural directional hit, a pistol aim by IK on a
    /// captured stance, slashes on the captured hooks' body, a ragdoll fall then the captured get-up for its side, the
    /// crouched walk as the locomotion's captured sneak).
    /// </summary>
    public static partial class CombatMotion
    {
        /// <summary>Bump when the states or their clips change: the editor rebuilds the layers (the controller carries
        /// "combat_v&lt;Version&gt;").</summary>
        public const int Version = 13;   // 13: batch 4: the long gun's lowering left once the gun is down; a man's hands on the club as his captured man's; a man's bare hands on one karate take set (guard_k_m_built, fist_onetwo_m_kyo: jab and cross, one hit) and his hands up on that guard (yield_enter_guard, yield_hold_guard). 12: batch 3: rises by the weapon in hand, a two-handed cut captured (club_cut), the long gun's own throw and hits, the held aim's still stretch (2026-12-26). 11: a woman's throw on CMU 141_11 (7.00 to 10.57 s) with both feet's zero taken from her own standing keys and a planted foot her leg cannot hold with its captured turn set down where it can (throw_full_c_f_cmu; feet_zero.py, plant_reach); her CMU 111_33 throw (throw_full_f_cmu), whose head rolled past the limit on every woman, kept as a spare (2026-12-22). 10: a man's one-handed guard and thrust on one right-lead take set (melee_guard_m_built, melee_thrust_e15_built), and a man's hands up over his slip (yield_enter_slip, yield_hold_slip). 9: a woman's hands up on her guard's stance, yield_enter_guard and yield_hold_guard (Y1 rev 4, 2026-12-21)
        public const string FullLayer = "Combat", ArmsLayer = "CombatArms";
        /// <summary>A one-shot's way back unless its state says otherwise (s).</summary>
        public const float Back = 0.25f;
        public const string ArmsParam = "CombatArms", CrouchParam = "CombatCrouch", RateParam = "CombatRate", SexParam = "Sex";
        public const string None = "none";
        /// <summary>The base layer's state while the fight's stance has the body: the people's locomotion as it is, without
        /// Unity's Foot IK. Unity applies Foot IK by the base layer's state under every layer over it, the fight's too
        /// (whose states are built without it): on the bodies it bent the long gun aim's straight leg from the take's 7.2° to
        /// 17-21° (docs/COMBAT_ROOT_CAUSE.md, 2026-11-18).</summary>
        public const string StanceBase = "fight_stand";
        public const string ToIdle = "@idle", ToCover = "@cover";
        public const string Folder = "Assets/SecondFace/Combat/Motion";
        public const string WeaponFolder = "Assets/SecondFace/Combat/Weapons";

        // ------------------------------------------------------------------------------------------------- the clips

        /// <summary>Every clip the states use, with its root motion (combat v2 README §2's travel table: a one-shot over 15
        /// cm is applied or cut; the rest play in place).</summary>
        public static readonly MotionClip[] Clips =
        {
            // combat set v4 (2026-11-17, staging combat/v4: captured, or built on captured bodies; every clip QA'd against
            // docs/COMBAT_ANIMATION_STANDARD.md): the clips the states play, root motion where the clip travels (its json's
            // "root"), the height as captured for the crouched, lying and rising ones. Root motion by step events (ruled 2026-12-02):
            // the transform marks where the person stands; a clip whose played window has no step event (a foot lifting and landing
            // 1 cm or more from its lift, by the gate's foot contact; the root-motion probe, u32) bakes its travel into the pose
            C("melee_guard_m_built", set: "m"), C("guard_k_m_built", set: "m"), C("guard_f2_built", set: "f"),
            C("pistol_ready_built", set: "m"), C("pistol_ready_f_built", set: "f"), C("rifle_ready_u_built"),
            C("club_ready_u_built"), C("club_ready_f_built", set: "f"),
            // combat set v5.2: a man's guard and blow on Kyokushin B0367-S01-E02-T01; v4.2: the women's on CMU 144_21 (one take, one stance each)
            C("fist_onetwo_m_kyo", set: "m"),
            C("fist_hook_r_accad", RootXZ.Apply, set: "m"), C("fist_cross_c_f_built", set: "f"), C("fist_combo_f_cmu", RootXZ.Apply, set: "f"),
            C("melee_forehand_f2_built", set: "f"), C("melee_thrust_f2_built", set: "f"),
            C("crouch_hold_built", y: RootY.Keep, set: "m"), C("crouch_hold_f_built", y: RootY.Keep, set: "f"),
            C("fist_ready_accad", RootXZ.Apply, set: "m"), C("fist_relax_accad", set: "m"), C("block_mid_r_accad", set: "m"), C("melee_block_e16_built", set: "m"),
            C("melee_thrust_e15_built", RootXZ.Apply, set: "m"), C("melee_forehand_built", RootXZ.Apply, set: "m"),
            // the two-handed cut (CMU 02_07, 0.675 to 1.767 s, mirrored onto the main hand), the feet of each sex on its own club ready's
            C("club_cut_m_cmu", set: "m"), C("club_cut_f_cmu", set: "f"),
            // (no state plays these two any more; they stay the standing reference of their takes' other clips: standing_pools.json, WholeBodyClips)
            C("club_overhead_cmu"), C("club_thrust_f_built", set: "f"),
            C("rifle_raise_cmu"), C("rifle_aim_cmu"), C("rifle_lower_cmu", RootXZ.Apply),
            C("rifle_aim_c_100s"), C("pistol_aim_m_built", set: "m"), C("pistol_aim_c_built", set: "f"),
            C("reload_rifle_u_built"), C("reload_pistol_built", RootXZ.Apply, set: "m"),
            C("reload_pistol_f_built", set: "f"), C("crouch_down_accad", RootXZ.Apply, RootY.Keep, set: "m"), C("crouch_down_f_accad", RootXZ.Apply, y: RootY.Keep, set: "f"),
            C("crouch_rifle_built", y: RootY.Keep, set: "m"), C("crouch_rifle_f_built", y: RootY.Keep, set: "f"), 
            C("stagger_cmu", RootXZ.Apply, RootY.Keep, dropTurn: true, set: "f"), C("stagger_fwd_cmu", RootXZ.Apply, RootY.Keep),
            C("hit_front_torso_built", RootXZ.Apply, set: "m"), C("hit_front_torso_f_built", RootXZ.Apply, set: "f"), C("hit_front_head_built", RootXZ.Apply, set: "m"),
            C("hit_front_head_f_built", RootXZ.Apply, set: "f"), C("hit_front_torso_long_u_built"), C("hit_front_head_long_u_built"), C("dodge_l_accad", RootXZ.Apply, set: "m"), C("dodge_r_accad", RootXZ.Apply, set: "m"),
            C("duck_cmu", y: RootY.Keep),
            C("throw_long_m_cmu", set: "m", resolve: 73),   // (throw_full_m_cmu with an authored end on the long gun's ready: the state throw_long)
            C("getup_back_cmu", RootXZ.Apply, RootY.Keep, turn: true), C("getup_front_cmu", RootXZ.Apply, RootY.Keep, turn: true), C("getup_side_cmu", RootXZ.Apply, RootY.Keep, turn: true),
            C("getup_f_cmu", RootXZ.Apply, RootY.Keep, turn: true, set: "f"), C("getup_to_crouch_accad", RootXZ.Apply, RootY.Keep, turn: true, set: "m"), C("getup_to_crouch_f_accad", RootXZ.Apply, RootY.Keep, turn: true, set: "f"),
            C("prone_hold_accad", y: RootY.Keep, set: "m"), C("prone_hold_f_accad", y: RootY.Keep, set: "f"), C("surrender_enter_built", set: "m"),
            C("surrender_enter_f_built", set: "f"), C("surrender_hold_built", set: "m"), C("surrender_hold_f_built", set: "f"),
            // combat set v4.1 (2026-11-18, staging combat/v4_1: one take per chain, written in its frame, "root_basis": "take")
            C("surrender_enter_u_built"), C("surrender_hold_u_built"), C("surrender_enter_club_u_built"), C("surrender_hold_club_u_built"),
            // a woman's hands up on her guard's stance (staging: tools/unity/motion/combat_v47_jobs.py, chain guard_f, CMU 144_21)
            C("surrender_enter_guard_f_built", set: "f"), C("surrender_hold_guard_f_built", set: "f"),
            // v5.2: a man's on his bare hands' guard (built on guard_k_m_built's own rows)
            C("surrender_enter_guard_k_m_built", set: "m"), C("surrender_hold_guard_k_m_built", set: "m"),
            // v4.9: a man's hands up where his slip leaves him (built on ACCAD Male2_E19_DodgeLeft's own end stance)
            C("surrender_enter_slip_m_built", set: "m"), C("surrender_hold_slip_m_built", set: "m"),
            // combat set v4.4 (staging combat/v4_6, as v4.4 made it): up from each crouched hold on the hold's feet, her duck on her guard's take
            C("rise_m_built", y: RootY.Keep, set: "m"), C("rise_f_built", y: RootY.Keep, set: "f"), C("rise_f2_built", y: RootY.Keep, set: "f"), C("rise_long_m_built", y: RootY.Keep, set: "m"),
            C("rise_pistol_m_built", y: RootY.Keep, set: "m"), C("rise_blade_m_built", y: RootY.Keep, set: "m"),   // (each lands its steps on its own weapon's stance)
            C("rise_long_f_built", y: RootY.Keep, set: "f"), C("duck_f_built", y: RootY.Keep, set: "f"),
            // combat set v4.5 (staging combat/v4_6, as v4.5 made it): the throws from a still stance to a still stance, resolved at the release
            // (resolve_at), and the break from the crouched hold into a run on the hold's feet (its travel applied in the take's frame)
            C("throw_full_m_cmu", set: "m", resolve: 73), C("throw_full_c_f_cmu", set: "f", resolve: 56),
            C("cover_leave_m_built", y: RootY.Keep, set: "m"), C("cover_leave_f_built", RootXZ.Apply, y: RootY.Keep, set: "f"),
            // the re-stance steps (combat sets v4.3 and v4.4, gate "step"): captured from a still stance to the next, played
            // between two states whose stances differ past G13 (ChooseStep), the root by the min-residual rule (docs/COMBAT.md)
            C("step_back_f_7604", RootXZ.Apply, set: "f"), C("step_back_f_76042", RootXZ.Apply, set: "f"), C("step_back_f_76042_mir", RootXZ.Apply, set: "f"), C("step_back_f_7604_mir", RootXZ.Apply, set: "f"), C("step_back_m_14320", RootXZ.Apply, set: "m"), C("step_back_m_14320_mir", RootXZ.Apply, set: "m"), C("step_back_m_m2e2turnar", RootXZ.Apply, set: "m"), C("step_back_u_3301", RootXZ.Apply), C("step_back_u_3301_mir", RootXZ.Apply), C("step_back_u_3401", RootXZ.Apply), C("step_back_u_3401_mir", RootXZ.Apply), C("step_fwd_m_m2e2turnar", RootXZ.Apply, set: "m"), C("step_fwd_m_m2e2turnar2", RootXZ.Apply, set: "m"), C("step_fwd_m_m2e2turnar2_mir", RootXZ.Apply, set: "m"), C("step_fwd_m_m2e2turnar_mir", RootXZ.Apply, set: "m"), C("step_fwd_u_7703"), C("step_fwd_u_7703_mir"), C("step_fwd_u_7717", RootXZ.Apply), C("step_fwd_u_7717_mir", RootXZ.Apply), C("step_left_f_11411", RootXZ.Apply, set: "f"), C("step_left_f_11411_mir", RootXZ.Apply, set: "f"), C("step_left_m_m2e2jabrig", RootXZ.Apply, set: "m"), C("step_left_m_m2e2jabrig_mir", RootXZ.Apply, set: "m"), C("step_left_u_7709", RootXZ.Apply), C("step_narrow_m_14320", RootXZ.Apply, set: "m"), C("step_narrow_m_14320_mir", RootXZ.Apply, set: "m"), C("step_narrow_u_7718", RootXZ.Apply), C("step_narrow_u_7718_mir", RootXZ.Apply), C("step_narrow_u_crouchedid", RootXZ.Apply), C("step_narrow_u_crouchedid_mir", RootXZ.Apply), C("step_right_m_14320", RootXZ.Apply, set: "m"), C("step_right_m_14320_mir", RootXZ.Apply, set: "m"), C("step_turnL45_f_11411", RootXZ.Apply, set: "f"), C("step_turnL45_f_11411_mir", RootXZ.Apply, set: "f"), C("step_turnL45_m_m2e2turnar", RootXZ.Apply, set: "m"), C("step_turnL45_m_m2e2turnar2", RootXZ.Apply, set: "m"), C("step_turnL45_m_m2e2turnar2_mir", RootXZ.Apply, set: "m"), C("step_turnL45_m_m2e2turnar_mir", RootXZ.Apply, set: "m"), C("step_turnL90_m_m2e2turnar", RootXZ.Apply, set: "m"), C("step_turnL90_m_m2e2turnar2", RootXZ.Apply, set: "m"), C("step_turnL90_m_m2e2turnar2_mir", RootXZ.Apply, set: "m"), C("step_turnL90_m_m2e2turnar_mir", RootXZ.Apply, set: "m"), C("step_turnR45_f_11133", RootXZ.Apply, set: "f"), C("step_turnR45_f_11133_mir", RootXZ.Apply, set: "f"), C("step_turnR45_f_11313", RootXZ.Apply, set: "f"), C("step_turnR45_f_11313_mir", RootXZ.Apply, set: "f"), C("step_turnR45_m_m2e1turnar", RootXZ.Apply, set: "m"), C("step_turnR45_m_m2e1turnar2", RootXZ.Apply, set: "m"), C("step_turnR45_m_m2e1turnar2_mir", RootXZ.Apply, set: "m"), C("step_turnR45_m_m2e1turnar_mir", RootXZ.Apply, set: "m"), C("step_widen_f_14426", set: "f"), C("step_widen_f_14426_mir", set: "f"), C("step_widen_m_m2e6quickr", set: "m"), C("step_widen_m_m2e6quickr_mir", RootXZ.Apply, set: "m"), C("step_guardin_f_14413", RootXZ.Apply, set: "f"), C("step_guardin_f_14413_mir", RootXZ.Apply, set: "f"), C("step_guardin_f_14427", RootXZ.Apply, set: "f"), C("step_guardin_f_14427_mir", RootXZ.Apply, set: "f"), C("step_guardout_f_14413", RootXZ.Apply, set: "f"), C("step_guardout_f_14413_mir", RootXZ.Apply, set: "f"), C("step_guardout_f_14421", RootXZ.Apply, set: "f"), C("step_guardout_f_14421_mir", RootXZ.Apply, set: "f"), C("step_pivot_f_11107", set: "f"), C("step_pivot_f_11107_mir", set: "f"), C("step_pivot_u_1323", RootXZ.Apply), C("step_pivot_u_1323_mir", RootXZ.Apply), C("step_pivot_u_swatfw", RootXZ.Apply), C("step_pivot_u_swatfw_mir", RootXZ.Apply), C("step_right_f_11128b", RootXZ.Apply, set: "f"), C("step_right_f_11128b_mir", RootXZ.Apply, set: "f"),
        };

        /// <summary>The clips staged but not played by any state yet (the standard's variety, G2: other takes of the same action,
        /// the footwork, side steps, turns, peeks, crawls, the other reloads and hits), imported with the same rules.</summary>
        public static readonly MotionClip[] Spare =
        {
            // (a man's bare hands before Version 13: CMU 143_23 lands the fist 7-8 cm over his shoulder, A1 past its limit on every man)
            C("guard_m_built", set: "m"), C("fist_jab_m_cmu", set: "m"), C("fist_cross_m_cmu", set: "m"), C("fist_cross_b_m_cmu", set: "m"),
            C("fist_hook_l_m_cmu", set: "m"), C("fist_uppercut_l_b_cmu", set: "m"), C("fist_uppercut_r_b_cmu", set: "m"),
            C("fist_guard_accad", set: "m"), C("melee_thrust_built", RootXZ.Apply, set: "m"),   // (the man's one-handed guard and thrust before Version 10)
            C("throw_full_f_cmu", RootXZ.Apply, set: "f", resolve: 56),   // (the woman's throw before throw_full_c_f_cmu: its head rolled past the limit on every woman)
            C("block_low_r_accad", set: "m"), C("block_mid_l_accad", set: "m"), C("club_guard_cmu"),
            // (v4's takes no chain of v4.1 holds: other actors' stances than their states' chains; alternatives, not played)
            C("rifle_ready_built", set: "m"), C("rifle_ready_f_built", set: "f"), C("club_ready_built", set: "m"), C("rifle_aim_b_cmu"),
            C("pistol_aim_built"), C("reload_rifle_built", set: "m"), C("reload_rifle_f_built", set: "f"),
            C("fist_jab_accad", set: "m"), C("fist_cross_accad", set: "m"), C("fist_hook_l_accad", set: "m"), C("fist_uppercut_l_accad", set: "m"),
            C("fist_uppercut_r_accad", set: "m"), C("fist_jab_f_cmu", set: "f"), C("fist_cross_f_cmu", RootXZ.Apply, set: "f"), C("guard_f_cmu", set: "f"),
            C("melee_forehand_f_built", set: "f"), C("melee_thrust_f_built", RootXZ.Apply, set: "f"), C("ready_crouch_cmu", y: RootY.Keep),
            C("reload_bolt_u_built"), C("reload_break_u_built"),
            C("cower_cmu", RootXZ.Apply, RootY.Keep, set: "f"), C("crawl_accad", RootXZ.Apply, RootY.Keep, set: "m"), C("crawl_b_accad", RootXZ.Apply, RootY.Keep, set: "m"),
            C("crawl_back_accad", RootXZ.Apply, RootY.Keep, set: "m"), C("crawl_f_accad", RootXZ.Apply, RootY.Keep, set: "f"), C("crouch_aim_built", y: RootY.Keep, set: "m"),
            C("crouch_down_b_accad", RootXZ.Apply, RootY.Keep, set: "m"), C("crouch_to_guard_accad", y: RootY.Keep, set: "m"), C("crouch_to_walk_accad", RootXZ.Apply, RootY.Keep, set: "m"),
            C("crouch_to_walk_f_accad", RootXZ.Apply, RootY.Keep, set: "f"), C("crouch_walk_100s", y: RootY.Keep), C("crouch_walk_back_cmu", y: RootY.Keep, set: "m"),
            C("crouch_walk_cmu", y: RootY.Keep, set: "m"), C("crouch_walk_f_built", y: RootY.Keep, set: "f"), C("duck_accad", RootXZ.Apply, RootY.Keep, set: "m"),
            C("duck_r_accad", RootXZ.Apply, RootY.Keep, set: "m"), C("fist_backfist_l_accad", set: "m"), C("fist_backfist_r_accad", set: "m"),
            C("fist_body_cross_f_cmu", set: "f"), C("fist_body_cross_l_accad", set: "m"), C("fist_body_cross_r_accad", set: "m"),
            C("fist_body_hook_l_accad", set: "m"), C("fist_body_hook_r_accad", set: "m"), C("fist_body_jab_l_accad", set: "m"),
            C("fist_body_jab_r_accad", set: "m"), C("fist_cross_b_f_cmu", set: "f"), C("fist_jab_b_f_cmu", set: "f"),
            C("getup_e_f_cmu", RootXZ.Apply, RootY.Keep, turn: true, set: "f"),
            C("getup_ready_back_cmu", RootXZ.Apply, RootY.Keep, turn: true), C("getup_ready_cmu", RootXZ.Apply, RootY.Keep, turn: true), C("guard_advance_accad", RootXZ.Apply, set: "m"),
            C("guard_retreat_accad", RootXZ.Apply, set: "m"), C("guard_side_l_accad", RootXZ.Apply, set: "m"), C("guard_side_r_accad", RootXZ.Apply, set: "m"),
            C("guard_switch_accad", set: "m"), C("guard_to_crouch_accad", y: RootY.Keep, set: "m"), C("hit_arm_l_built", set: "m"),
            C("hit_arm_l_f_built", set: "f"), C("hit_arm_r_built", set: "m"), C("hit_arm_r_f_built", set: "f"),
            C("hit_back_head_built", set: "m"), C("hit_back_head_f_built", set: "f"), C("hit_back_torso_built", set: "m"),
            C("hit_back_torso_f_built", set: "f"), C("hit_left_head_built", set: "m"), C("hit_left_head_f_built", set: "f"),
            C("hit_left_torso_built", set: "m"), C("hit_left_torso_f_built", set: "f"), C("hit_leg_l_built", set: "m"),
            C("hit_leg_l_f_built", set: "f"), C("hit_leg_r_built", set: "m"), C("hit_leg_r_f_built", set: "f"),
            C("hit_right_head_built", set: "m"), C("hit_right_head_f_built", set: "f"), C("hit_right_torso_built", set: "m"),
            C("hit_right_torso_f_built", set: "f"), C("melee_backhand_built", set: "m"), C("melee_overhead_f_built", RootXZ.Apply, set: "f"),
            C("peek_aim_l_built"), C("peek_aim_r_built"), C("peek_lean_l_100s"),
            C("peek_lean_l_back_100s"), C("peek_lean_l_hold_100s"), C("peek_lean_r_100s"),
            C("peek_lean_r_back_100s"), C("peek_lean_r_hold_100s"), C("pistol_aim_b_built"),
            C("prone_down_accad", RootXZ.Apply, RootY.Keep, set: "m"), C("prone_down_f_accad", RootXZ.Apply, RootY.Keep, set: "f"), C("reload_bolt_built", set: "m"),
            C("reload_bolt_f_built", set: "f"), C("reload_break_built", set: "m"), C("reload_break_f_built", set: "f"),
            C("reload_revolver_built", set: "m"), C("reload_revolver_f_built", set: "f"), C("rifle_ready_b_built", set: "m"),
            C("rifle_walk_100s"), C("rifle_walk_back_100s"), C("run_to_crouch_accad", RootXZ.Apply, RootY.Keep, set: "m"),
            C("run_to_crouch_f_accad", RootXZ.Apply, RootY.Keep, set: "f"), C("sidestep_l_f_accad", RootXZ.Apply, set: "f"), C("sidestep_quick_l_accad", RootXZ.Apply, set: "m"),
            C("sidestep_quick_l_b_accad", RootXZ.Apply, set: "m"), C("sidestep_quick_l_f_accad", RootXZ.Apply, set: "f"), C("sidestep_quick_r_accad", RootXZ.Apply, set: "m"),
            C("sidestep_quick_r_b_accad", RootXZ.Apply, set: "m"), C("sidestep_quick_r_f_accad", RootXZ.Apply, set: "f"), C("sidestep_r_f_accad", RootXZ.Apply, set: "f"),
            C("stagger_back_accad", RootXZ.Apply, RootY.Keep, set: "m"), C("stagger_spin_f_cmu", RootXZ.Apply, RootY.Keep, set: "f"), C("surrender_raise_accad", RootXZ.Apply, set: "m"),
            C("throw_overhand_b_f_cmu", RootXZ.Apply, set: "f"), C("throw_overhand_m_b_cmu", RootXZ.Apply, set: "m"), C("throw_overhand_u_b_cmu", RootXZ.Apply),
            C("throw_overhand_u_cmu", RootXZ.Apply), C("throw_underhand_u_cmu", RootXZ.Apply), C("turn_180_b_accad", RootXZ.Apply, set: "m"),
            C("turn_180_f_accad", RootXZ.Apply, set: "f"), C("turn_guard_l_accad", RootXZ.Apply, set: "m"), C("turn_guard_r_accad", set: "m"),
            C("turn_l90_accad", RootXZ.Apply, set: "m"), C("turn_l90_b_accad", RootXZ.Apply, set: "m"), C("turn_l90_f_accad", RootXZ.Apply, set: "f"),
            C("turn_r90_accad", RootXZ.Apply, set: "m"), C("turn_r90_f_accad", RootXZ.Apply, set: "f"),
            // (walk_to_crouch_accad, ACCAD Male2_B24, is out: v4's file has no Spine joint, so Unity builds no avatar from it;
            // Male1's take of the same action, walk_to_crouch_b_accad, stays)
            C("walk_to_crouch_b_accad", RootXZ.Apply, RootY.Keep, set: "m"), C("walk_to_crouch_f_accad", RootXZ.Apply, RootY.Keep, set: "f"),
            // (superseded in their states by v4.5's throws and breaks: v4's throws and crouch-to-runs, v4.4's throws cut to the
            // recovery's end; alternatives, not played)
            C("throw_overhand_m_cmu", RootXZ.Apply, set: "m"), C("throw_overhand_cmu", RootXZ.Apply, set: "f"),
            C("crouch_to_run_accad", RootXZ.Apply, RootY.Keep, set: "m"), C("crouch_to_run_f_accad", RootXZ.Apply, RootY.Keep, set: "f"),
            C("throw_rec_m_cmu", RootXZ.Apply, set: "m"), C("throw_rec_m_b_cmu", RootXZ.Apply, set: "m"), C("throw_rec_f_cmu", RootXZ.Apply, set: "f"),
        };

        private static MotionClip C(string name, RootXZ xz = RootXZ.Bake, RootY y = RootY.Feet, bool turn = false, string set = "both", bool dropTurn = false, int resolve = -1) =>
            new() { Name = name, XZ = xz, Y = y, Turn = turn, Set = set, DropTurn = dropTurn, Resolve = resolve };

        private static Dictionary<string, MotionClip> _clipIndex;
        /// <summary>A clip by name (states' and spares'; null: not in the set).</summary>
        public static MotionClip Clip(string name)
        {
            if (_clipIndex == null)
            {
                var d = new Dictionary<string, MotionClip>();
                foreach (var c in Clips) d[c.Name] = c;
                foreach (var c in Spare) d[c.Name] = c;
                _clipIndex = d;
            }
            return name != null && _clipIndex.TryGetValue(name, out var m) ? m : null;
        }

        // ------------------------------------------------------------------------------------------------ the states

        public static readonly MotionState[] States = BuildStates();

        private static MotionState[] BuildStates()
        {
            var l = new List<MotionState>();
            MotionState S(string name, string clip, string clipF = null, bool loop = false, string then = ToIdle, float speed = 1f,
                          float from = 0f, float cut = 1f, float fade = 0.2f, HandsIk hands = HandsIk.Clip, string gate = null, string layer = FullLayer, string only = null,
                          bool inPlace = false, float backF = 0f, float fromF = 0f)
            {
                var s = new MotionState { Name = name, Clip = clip, ClipF = clipF, Loop = loop, Then = loop ? null : then, Speed = speed, From = from, Cut = cut, Fade = fade, Hands = hands, Gate = gate, Layer = layer, Only = only, InPlace = inPlace, BackF = backF, FromF = fromF };
                l.Add(s);
                return s;
            }
            // idles (the fight's ready stance, per weapon; the women's guard is a man's take until a woman's is captured; a long
            // gun's and a two-handed club's ready hold made for each body on the stopgap's legs and trunk: HandsIk.Hold)
            S("unarmed_idle", "guard_k_m_built", "guard_f2_built", loop: true, fade: 0.35f, gate: "guard");
            S("pistol_idle", "pistol_ready_built", "pistol_ready_f_built", loop: true, fade: 0.35f, gate: "ready");
            S("rifle_idle", "rifle_ready_u_built", loop: true, fade: 0.35f, hands: HandsIk.Hold, gate: "ready");
            S("melee_idle", "melee_guard_m_built", "guard_f2_built", loop: true, fade: 0.35f, gate: "guard");
            S("club2_idle", "club_ready_u_built", "club_ready_f_built", loop: true, fade: 0.35f, hands: HandsIk.Hold, gate: "ready");
            // the long gun: up to the shoulder, the hold, down; the reload, every one of them CMU 79_96's (one take for the
            // chain, both sexes: no woman's long-gun capture exists; combat set v4.1). Its rounds are fired on the hold itself
            // with their recoil at run time (Fighter.Recoil; the standard's S4 layer). A standing long gun reaches the aim only
            // through the raise and leaves it only through the lower (AnimatedUnitView): the take's actor pivots his feet as
            // he blades into the aim, and a crossfade straight between the ready and the aim turned the planted feet 9.8°
            S("rifle_raise", "rifle_raise_cmu", then: "rifle_aim", from: 0.42f, speed: 1.5f, cut: 0.95f, fade: 0.15f, hands: HandsIk.OffHand, gate: "aim");
            S("rifle_aim", "rifle_aim_cmu", loop: true, fade: 0.2f, hands: HandsIk.OffHand, gate: "aim");
            // (left once the gun is down: the actor's hands are there at 0.55 of the take, his feet still since 0.3, and the rest is him standing
            // with his left arm on the side of his trunk, 0.8 s that a reload and hands up waited for: C1 combat:lower 63 of 79, combat:reload 7)
            S("rifle_lower", "rifle_lower_cmu", then: ToIdle, cut: 0.55f, fade: 0.3f, hands: HandsIk.OffHand, gate: "aim", inPlace: true);
            S("rifle_reload", "reload_rifle_u_built", then: ToIdle, cut: 0.95f, fade: 0.2f, hands: HandsIk.Free, gate: "reload");
            // the pistol: its aim on each sex's own ready's stance (ACCAD Male2_A1, Female1_A01: one take a sex, v4.1), both hands
            // by IK (the shot is a recoil on it)
            S("pistol_aim", "pistol_aim_m_built", "pistol_aim_c_built", loop: true, fade: 0.25f, hands: HandsIk.PistolAim, gate: "aim_pistol");
            S("pistol_reload", "reload_pistol_built", "reload_pistol_f_built", then: ToIdle, cut: 0.95f, fade: 0.2f, hands: HandsIk.Free, gate: "reload");
            // unarmed blows (men's and women's takes are different blows: picked by sex, see Strikes)
            // (v5.2: a man's jab and cross with his step in and back, one attack and one hit: the clip's one impact is the cross)
            S("unarmed_onetwo", "fist_onetwo_m_kyo", fade: 0.12f, cut: 0.95f, gate: "strike", only: "m");
            S("unarmed_cross", "fist_cross_c_f_built", fade: 0.12f, cut: 0.9f, gate: "strike", only: "f");
            S("unarmed_hook_r", "fist_hook_r_accad", fade: 0.12f, cut: 0.9f, gate: "strike", only: "m");
            S("unarmed_combo", "fist_combo_f_cmu", fade: 0.12f, cut: 0.92f, gate: "strike", only: "f");
            S("unarmed_block", "block_mid_r_accad", fade: 0.08f, cut: 0.9f, gate: "strike", only: "m");
            S("unarmed_relax", "fist_relax_accad", then: None, cut: 0.8f, fade: 0.2f, gate: "guard", only: "m");
            // one-handed melee: the strike (hand-keyed, passes), and the slash on the captured right hook's body, the weapon
            // hand along an arc
            S("melee_strike", "melee_thrust_e15_built", "melee_thrust_f2_built", fade: 0.12f, cut: 0.92f, gate: "strike");
            S("melee_slash", "melee_forehand_built", "melee_forehand_f2_built", fade: 0.12f, cut: 0.9f, gate: "strike");
            // (the captured block with the off arm as the blade guard holds it: its actor stood with both elbows opener than any of fourteen karate fighters, 2026-12-26)
            S("melee_block", "melee_block_e16_built", fade: 0.08f, cut: 0.9f, gate: "strike", only: "m");
            // two-handed club (captured; the off hand on the handle by IK): a swordsman's downward cut on both sexes; a woman ends it bent over and
            // comes up over 0.45 s (AnimatedUnitView: a walk or a turn for its own sake waits for her)
            S("club2_strike", "club_cut_m_cmu", "club_cut_f_cmu", fade: 0.15f, cut: 0.9f, hands: HandsIk.OffHand, gate: "strike2", backF: 0.45f);
            S("club2_strike_b", "club_cut_m_cmu", "club_cut_f_cmu", fade: 0.15f, cut: 0.9f, hands: HandsIk.OffHand, gate: "strike2", backF: 0.45f);
            // throws (the woman's captured; the man's a flagged hand-keyed stopgap: no man's throw is captured)
            // (combat set v4.5: from a still stance to a still stance; the action resolves at the release, ResolveAt, and the
            // recovery plays on to the still stance, 0.97, unless a new order blends it out)
            S("throw", "throw_full_m_cmu", "throw_full_c_f_cmu", fade: 0.15f, cut: 0.97f, hands: HandsIk.Free, gate: "throw");
            // cover: down into a crouch, held (two hands on a long gun or a club; a wary crouch otherwise), up and away (the
            // run out cut at its first stride, crossfading into the locomotion). The way down holds a two-handed weapon as the
            // stances either side of it do (HandsIk.Hold; a pistol's or a blade's hands stay the clip's): its captures are
            // ACCAD's unarmed crouches, and with the clip's hands the off hand let go of a long gun for the whole crouch
            // (2.4 s, a woman's 3.3 s), the gun hanging from one straight arm, the hold ramping back in once crouched (the
            // crouched elbows CombatMotionPlayTests measured at 15-43° and 2-6°, 2026-11-17)
            // (S, feet pick 11, 2026-12-26: docs/qa/picks/feet11.txt) the woman of ACCAD Female1 A07 stands up straight and turns on the balls of both feet for 0.67 s before she goes down: her
            // take is entered where she begins to go down (key 20 of 107)
            S("cover_down", "crouch_down_accad", "crouch_down_f_accad", then: ToCover, cut: 0.92f, fade: 0.15f, hands: HandsIk.Hold, gate: "crouch", fromF: 20f / 107f);
            S("cover_hold", "crouch_hold_built", "crouch_hold_f_built", loop: true, fade: 0.3f, gate: "crouch");
            S("cover_hold_long", "crouch_rifle_built", "crouch_rifle_f_built", loop: true, fade: 0.3f, hands: HandsIk.Hold, gate: "crouch");
            S("cover_leave", "cover_leave_m_built", "cover_leave_f_built", then: ToIdle, cut: 0.3f, fade: 0.15f, gate: "crouch");
            // up from a crouched hold (combat set v4.4): the hold's own actor's rise on its feet, then the standing state
            // (U, feet pick 15, 2026-12-26: docs/qa/picks/feet15.txt) a woman comes up from the crouch she holds: her own way down backwards (tools/unity/motion/way_up.py). rise_f_built begins as
            // from a seat, hips 62 cm up: she shot up to it, hung there for a second and only then rose
            S("cover_rise", "rise_m_built", "rise_f2_built", then: ToIdle, cut: 0.97f, fade: 0.15f, gate: "crouch");
            S("cover_rise_pistol", "rise_pistol_m_built", "rise_f2_built", then: ToIdle, cut: 0.97f, fade: 0.15f, gate: "crouch");
            S("cover_rise_blade", "rise_blade_m_built", "rise_f2_built", then: ToIdle, cut: 0.97f, fade: 0.15f, gate: "crouch");
            S("cover_rise_long", "rise_long_m_built", "rise_f2_built", then: ToIdle, cut: 0.97f, fade: 0.15f, hands: HandsIk.Hold, gate: "crouch");
            // heavy hits (with the procedural directional hit on every hit): shoved from behind; from the front a woman's
            // captured stagger, a man's hand-keyed stopgaps (no man's stagger is captured)
            S("hit_shove", "stagger_fwd_cmu", cut: 0.33f, fade: 0.08f, gate: "hit");
            S("hit_front", "hit_front_torso_built", "hit_front_torso_f_built", cut: 0.9f, fade: 0.06f, gate: "hit");
            S("hit_head", "hit_front_head_built", "hit_front_head_f_built", cut: 0.9f, fade: 0.06f, gate: "hit");
            // (a long gun's: the same flinch on its own ready, the feet where they stand and both hands on the gun. On the others' stances the feet
            // closed from 36.8 cm to 27.9 at the median, under the limit on all 25 women, and the hands were the clip's)
            S("hit_front_long", "hit_front_torso_long_u_built", cut: 0.9f, fade: 0.06f, hands: HandsIk.Hold, gate: "hit");
            S("hit_head_long", "hit_front_head_long_u_built", cut: 0.9f, fade: 0.06f, hands: HandsIk.Hold, gate: "hit");
            // (a man's throw from behind a long gun: the common one, his two recovery steps turned 10.85 degrees further round onto the long gun's ready
            // (authored, from key 97; captured to there). The common end stands his hips 9.7-12.2 degrees off that ready's, this one 1.3)
            S("throw_long", "throw_long_m_cmu", fade: 0.15f, cut: 0.97f, hands: HandsIk.Free, gate: "throw", only: "m");
            // a blow that misses: slipped (men's captured dodges), or ducked (everyone's captured duck, cut when it is lowest:
            // its take then holds low for seconds)
            S("miss_left", "dodge_l_accad", cut: 1f, fade: 0.08f, gate: "dodge", only: "m");
            S("miss_right", "dodge_r_accad", cut: 0.85f, fade: 0.08f, gate: "dodge", only: "m");
            // (combat set v4.4: left standing again, 0.95, not still crouched; a woman's duck from her own guard's take)
            S("miss_duck", "duck_cmu", "duck_f_built", cut: 0.95f, fade: 0.08f, gate: "dodge");
            // up from the ground (after the ragdoll): the captured get-up for the side the body lies on, quicker than captured
            S("rise_back", "getup_back_cmu", "getup_f_cmu", speed: 1.3f, cut: 0.96f, fade: 0.05f, gate: "rise");
            S("rise_front", "getup_front_cmu", speed: 1.3f, cut: 0.96f, fade: 0.05f, gate: "rise");
            S("rise_side", "getup_side_cmu", speed: 1.3f, cut: 0.96f, fade: 0.05f, gate: "rise");
            S("rise_crouch", "getup_to_crouch_accad", "getup_to_crouch_f_accad", then: ToCover, speed: 1.2f, cut: 0.95f, fade: 0.05f, gate: "rise");
            // prone: the face-down get-up's first frame held (no prone clip is captured)
            S("prone", "prone_hold_accad", "prone_hold_f_accad", loop: true, fade: 0.6f, gate: "rise");
            // hands up
            S("yield_enter", "surrender_enter_built", "surrender_enter_f_built", then: "yield_hold", cut: 0.95f, fade: 0.15f, hands: HandsIk.Free, gate: "yield");
            S("yield_hold", "surrender_hold_built", "surrender_hold_f_built", loop: true, fade: 0.2f, hands: HandsIk.Free, gate: "yield");
            // hands up on the weapon class's own stance (Yield): the long gun's on CMU 79_96's rest (both sexes), a man's
            // two-handed club's on CMU 79_01's (v4.1)
            S("yield_enter_long", "surrender_enter_u_built", then: "yield_hold_long", cut: 0.95f, fade: 0.15f, hands: HandsIk.Free, gate: "yield");
            S("yield_hold_long", "surrender_hold_u_built", loop: true, fade: 0.2f, hands: HandsIk.Free, gate: "yield");
            S("yield_enter_club", "surrender_enter_club_u_built", then: "yield_hold_club", cut: 0.95f, fade: 0.15f, hands: HandsIk.Free, gate: "yield", only: "m");
            S("yield_hold_club", "surrender_hold_club_u_built", loop: true, fade: 0.2f, hands: HandsIk.Free, gate: "yield", only: "m");
            // a woman's hands up on her guard's stance (CMU 144_21, chain guard_f: the stance her fists, a one-handed weapon and a
            // throw stand on), built as the others are on theirs (on her stand's take, stand_f, both her feet had 35-39 cm to go)
            // (v5.2) and a man's on his bare hands' guard: its feet stand 57 cm apart, the common pair's 29
            S("yield_enter_guard", "surrender_enter_guard_k_m_built", "surrender_enter_guard_f_built", then: "yield_hold_guard", cut: 0.95f, fade: 0.15f, hands: HandsIk.Free, gate: "yield");
            S("yield_hold_guard", "surrender_hold_guard_k_m_built", "surrender_hold_guard_f_built", loop: true, fade: 0.2f, hands: HandsIk.Free, gate: "yield");
            // (v4.9) a man's over his slip: he ends it 48 cm wide with both feet where they stood, and the common pair stands 28 cm wide
            S("yield_enter_slip", "surrender_enter_slip_m_built", then: "yield_hold_slip", cut: 0.95f, fade: 0.15f, hands: HandsIk.Free, gate: "yield", only: "m");
            S("yield_hold_slip", "surrender_hold_slip_m_built", loop: true, fade: 0.2f, hands: HandsIk.Free, gate: "yield", only: "m");
            // the weapon carried while walking or jogging (arms only, over the locomotion's legs)
            S("carry_pistol", "pistol_ready_built", "pistol_ready_f_built", loop: true, fade: 0.25f, gate: "carry", layer: ArmsLayer);
            S("carry_long", "rifle_ready_u_built", loop: true, fade: 0.25f, hands: HandsIk.Hold, gate: "carry", layer: ArmsLayer);
            // the re-stance steps, each a one-shot of its own (ChooseStep picks them)
            foreach (var st in Steps) S(StepState(st.Name), st.Name, cut: 1f, fade: 0.1f, gate: "step", only: st.Set == "both" ? null : st.Set);
            return l.ToArray();
        }

        private static Dictionary<string, MotionState> _stateIndex;
        /// <summary>A state by name (null: none).</summary>
        public static MotionState State(string name)
        {
            if (_stateIndex == null)
            {
                var d = new Dictionary<string, MotionState>();
                foreach (var s in States) d[s.Name] = s;
                _stateIndex = d;
            }
            return name != null && _stateIndex.TryGetValue(name, out var m) ? m : null;
        }

        // --------------------------------------------------------------------------------- choosing a state for a beat

        public static string Idle(Arms a) => a switch
        {
            Arms.Pistol => "pistol_idle",
            Arms.Rifle => "rifle_idle",
            Arms.Melee => "melee_idle",
            Arms.Club2 => "club2_idle",
            _ => "unarmed_idle",
        };

        /// <summary>The crouch held behind cover (two hands on a long gun or a two-handed club).</summary>
        public static string Cover(Arms a) => a == Arms.Rifle || a == Arms.Club2 ? "cover_hold_long" : "cover_hold";
        /// <summary>Up out of the crouched hold (combat set v4.4): the hold's own actor's rise, then the standing state. A man's last two steps
        /// land on the stance he rises into, so each stance has a rise of its own (one for all left the feet to slide 5 to 20 cm in the crossfade).</summary>
        public static string StandUp(Arms a) => a == Arms.Rifle || a == Arms.Club2 ? "cover_rise_long" : a == Arms.Pistol ? "cover_rise_pistol" : a == Arms.Melee ? "cover_rise_blade" : "cover_rise";

        /// <summary>The aim hold (null: a melee weapon or fists: the guard is the aim).</summary>
        public static string Aim(Arms a) => a == Arms.Rifle ? "rifle_aim" : a == Arms.Pistol ? "pistol_aim" : null;

        /// <summary>The weapon carried while moving (null: the arms swing with the walk).</summary>
        public static string Carry(Arms a) => a switch
        {
            Arms.Pistol => "carry_pistol",
            Arms.Rifle or Arms.Club2 => "carry_long",
            _ => null,
        };

        public static string Reload(Arms a) => a == Arms.Rifle ? "rifle_reload" : a == Arms.Pistol ? "pistol_reload" : null;

        /// <summary>Hands up, on the weapon class's own stance (the class held as the hands go up): a long gun's on its chain's
        /// rest, a man's two-handed club's on the club's, a man's on his bare hands' guard, a woman's on her guard wherever her
        /// idle is her guard (fists, a one-handed weapon, a throw); a man's over a slip (<paramref name="from"/>: the state he is in) on the slip's own end
        /// stance, whatever he holds; everyone else's (a woman's pistol and club: her stand) the common one. The enter state;
        /// it goes on to its own hold.</summary>
        public static string Yield(Arms a, bool female, string from = null) => !female && from is "miss_left" or "miss_right" ? "yield_enter_slip" : a == Arms.Rifle ? "yield_enter_long" : a == Arms.Club2 && !female ? "yield_enter_club"
            : Idle(a) == "unarmed_idle" || (female && Idle(a) == "melee_idle") ? "yield_enter_guard" : "yield_enter";

        // (v5.2: one blow until another man's passes the strike's limits: B0367's other one-twos and front kicks, B0371's and B0391's one-twos and CMU 143_23's six do not,
        // docs/COMBAT_ASSETS.md; unarmed_hook_r stays in the table but out of the pool)
        private static readonly string[] MenBlows = { "unarmed_onetwo" };
        /// <summary>The women's single blows (the combination is three blows: it is not a single attack's).</summary>
        // (v4.2: her jab shares no take with a still guard; one blow under G2's two takes, flagged)
        private static readonly string[] WomenBlows = { "unarmed_cross" };

        /// <summary>The blow for an attack (<paramref name="n"/>: the fighter's count of blows so far, so they vary).</summary>
        public static string Strike(Arms a, bool female, int n)
        {
            n = Math.Abs(n);
            switch (a)
            {
                // (the slash's body is a man's captured hook on everyone, flagged: no woman's hook is captured)
                case Arms.Melee: return n % 3 == 2 ? "melee_strike" : "melee_slash";
                case Arms.Club2: return n % 2 == 0 ? "club2_strike" : "club2_strike_b";
                default:
                    var pool = female ? WomenBlows : MenBlows;
                    return pool[n % pool.Length];
            }
        }

        /// <summary>A blow that missed this fighter: a block for fists and one-handed weapons every other time, else a slip to
        /// the side away from it (<paramref name="fromLeft"/>: it came from their left; men's captured dodges) or a duck
        /// (women: no woman's dodge is captured).</summary>
        public static string Miss(Arms a, bool female, bool fromLeft, int n)
        {
            // (a block is a man's: no woman's captured block passes the clip QA's timing, combat set v4 §6)
            // (v4.2: a man's unarmed miss slips: no block shares his guard's take; a one-handed weapon's guard stays v4's)
            if (!female && a == Arms.Melee && n % 2 == 0) return "melee_block";
            if (female) return "miss_duck";
            return fromLeft ? "miss_right" : "miss_left";
        }

        /// <summary>A heavy hit's state (a crit): shoved from behind, else from the front by where it struck.</summary>
        /// <summary>(A1) Whether a state's clip for this sex applies its root and has a path row (<see cref="AppliedSteps"/>), and the row: the
        /// plays the battle moves a unit by (the fighter's own test, Fighter.RootRow).</summary>
        public static bool AppliesRoot(string state, bool female, out AppliedSteps.Step row)
        {
            row = null;
            var s = State(state);
            if (s == null || s.InPlace) return false;
            var name = s.ClipFor(female);
            var clip = name != null ? Clip(name) : null;
            return clip != null && clip.XZ == RootXZ.Apply && AppliedSteps.TryGet(name, state, out row) && row != null;
        }

        /// <summary>A throw's state, by what it is thrown from behind: a man's from a long gun comes back to the long gun's ready; everyone else's is the common one.</summary>
        public static string Throw(Arms arms, bool female) => arms == Arms.Rifle && !female ? "throw_long" : "throw";

        /// <summary>A heavy hit's state: a shove from behind; from the front by where it lands, a long gun's own with one in hand.</summary>
        public static string Heavy(Arms arms, bool fromBehind, string zone) =>
            fromBehind ? "hit_shove" : (zone == "head" || zone == "eyes" ? "hit_head" : "hit_front") + (arms == Arms.Rifle ? "_long" : "");

        /// <summary>The get-up for the side the body lies on (the chest's front against up: 1 face up, -1 face down).</summary>
        public static string Rise(double frontUp, bool toCrouch)
        {
            if (toCrouch) return "rise_crouch";
            if (frontUp > 0.45) return "rise_back";
            if (frontUp < -0.45) return "rise_front";
            return "rise_side";
        }

        /// <summary>Where a state goes when it ends, for a weapon and a stance (null: it holds).</summary>
        public static string Next(MotionState s, Arms a, bool crouched)
        {
            if (s == null || s.Then == null) return null;
            if (s.Then == ToIdle) return crouched ? Cover(a) : Idle(a);
            if (s.Then == ToCover) return Cover(a);
            return s.Then;
        }

        /// <summary>The clips' key rate (the converters write every clip at 30 fps).</summary>
        public const double ClipFps = 30.0;

        /// <summary>When a state's action resolves (combat set v4.5, staging combat/v4_5 README §2, the rule `resolve_at`): seconds
        /// after the state starts, at its clip's <see cref="MotionClip.Resolve"/> key (a throw's release: the projectile leaves,
        /// the unit's action ends, the next turn may start, the camera may cut away), played from <see cref="MotionState.From"/> at
        /// its speed and <paramref name="rate"/>. Null: the clip names no such key and the action resolves as before.
        /// <paramref name="clipSeconds"/>: the clip's length.</summary>
        public static double? ResolveAt(MotionState s, bool female, double clipSeconds, double rate = 1.0) =>
            ResolveAt(s, s == null ? null : Clip(s.ClipFor(female)), clipSeconds, rate);

        public static double? ResolveAt(MotionState s, MotionClip c, double clipSeconds, double rate = 1.0)
        {
            if (s == null || c == null || c.Resolve < 0) return null;
            return Math.Max(0.0, c.Resolve / ClipFps - s.From * clipSeconds) / Math.Max(1e-6, s.Speed * rate);
        }

        /// <summary>When the next order for a unit in state <paramref name="s"/> starts its state, the order arriving
        /// <paramref name="orderAt"/> seconds after <paramref name="s"/> began: one that arrives before the action resolves waits
        /// for it; one after starts at once, its state blending the recovery out (the feet by the blend fallback, mid-step). A
        /// state that does not resolve early: at once, as before.</summary>
        public static double OrderStartsAt(MotionState s, MotionClip c, double clipSeconds, double orderAt, double rate = 1.0)
        {
            var r = ResolveAt(s, c, clipSeconds, rate);
            return r.HasValue ? Math.Max(orderAt, r.Value) : orderAt;
        }

        /// <summary>When a one-shot state is left with no new order: at its cut (a throw's recovery played to the still stance),
        /// seconds after it began.</summary>
        public static double LeftAt(MotionState s, double clipSeconds, double rate = 1.0) =>
            s == null || s.Loop ? double.PositiveInfinity : Math.Max(0.0, (s.Cut - s.From) * clipSeconds) / Math.Max(1e-6, s.Speed * rate);

        /// <summary>The rate combat motion plays at for the fight's pace (COMBAT.md B9): the speed setting, held within what
        /// still reads as people (1.6×; 2.5× for the other side's turns when the show is skipped).</summary>
        public static float Rate(CombatPace pace, bool theirs)
        {
            var s = pace.Seconds(1f, theirs);
            var rate = s > 1e-4f ? 1f / s : 1f;
            var max = theirs && pace.Skip ? 2.5f : 1.6f;
            return Math.Max(1f, Math.Min(max, rate));
        }

        // ------------------------------------------------------------------------------------------- the weapons held

        /// <summary>A content weapon as a model: the staged model's name, its lore variant (1 or 2), how it is held, and
        /// whether the model stands in for one not staged yet.</summary>
        public readonly struct Held
        {
            public readonly string Model;
            public readonly int Variant;
            public readonly Arms Arms;
            public readonly bool StandIn;
            public Held(string model, int variant, Arms arms, bool standIn = false) { Model = model; Variant = variant; Arms = arms; StandIn = standIn; }
            public bool Shown => Model != null;
            public override string ToString() => Model == null ? Arms.ToString() : $"{Model} v{Variant} ({Arms}{(StandIn ? ", stand-in" : "")})";
        }

        /// <summary>The content's <c>held</c> key to the staged weapon models (weapons/ README; COMBAT_ASSETS). Stand-ins hold
        /// a model of the nearest kind until one is staged: the spear (a crowbar two-handed), the sledge (the bat), the
        /// sub-gun (the automatic rifle), the pump gun (the sawn-off), the zip and arc pistols (the pistol's second paint).</summary>
        public static readonly Dictionary<string, Held> HeldModels = new()
        {
            ["knife"] = new Held("knife", 1, Arms.Melee),
            ["machete"] = new Held("machete", 1, Arms.Melee),
            ["pipe"] = new Held("crowbar", 1, Arms.Melee),
            ["spear"] = new Held("crowbar", 2, Arms.Club2, true),
            ["sledge"] = new Held("bat", 2, Arms.Club2, true),
            ["knuckles"] = new Held(null, 0, Arms.Unarmed),
            ["pistol"] = new Held("pistol", 1, Arms.Pistol),
            ["zip"] = new Held("pistol", 2, Arms.Pistol, true),
            ["arc"] = new Held("pistol", 2, Arms.Pistol, true),
            ["revolver"] = new Held("revolver", 1, Arms.Pistol),
            ["rifle"] = new Held("rifle_bolt", 1, Arms.Rifle),
            ["carbine"] = new Held("rifle_auto", 1, Arms.Rifle),
            ["smg"] = new Held("rifle_auto", 2, Arms.Rifle, true),
            ["sawnoff"] = new Held("shotgun_sawn", 1, Arms.Rifle),
            ["shotgun"] = new Held("shotgun_sawn", 2, Arms.Rifle, true),
            ["can"] = new Held("grenade_stick", 2, Arms.Thrown),
            ["bottle"] = new Held("bottle", 1, Arms.Thrown),
            ["spike"] = new Held("knife", 2, Arms.Thrown, true),
        };

        /// <summary>Every staged weapon model (Combat/Weapons/&lt;name&gt;).</summary>
        public static readonly string[] Models = { "bat", "bottle", "crowbar", "grenade_stick", "hatchet", "knife", "machete", "pipe_wrench", "pistol", "revolver", "rifle_auto", "rifle_bolt", "shotgun_sawn" };

        /// <summary>How an item is held (its <c>held</c> key; else by its weapon's kind and hands, so a new item shows the
        /// nearest model); null item: fists. A second weapon of the same model in the same fight takes the other paint when
        /// <paramref name="who"/> differs (two raiders' pistols are not the same pistol).</summary>
        public static Held For(ItemDef item, string who = null)
        {
            var w = item?.Weapon;
            Held h;
            if (item == null || w == null) h = new Held(null, 0, w != null && w.Kind == "thrown" ? Arms.Thrown : Arms.Unarmed);
            else if (item.Held != null && HeldModels.TryGetValue(item.Held, out var known)) h = known;
            else h = ByKind(w);
            if (h.Model == null || who == null || h.StandIn) return h;
            // (the paint by who holds it: the same model looks its own in two hands)
            var variant = (Hash(who) & 1) == 0 ? h.Variant : 3 - h.Variant;
            return new Held(h.Model, variant, h.Arms, h.StandIn);
        }

        /// <summary>A weapon with no <c>held</c> key, by its kind.</summary>
        public static Held ByKind(WeaponDef w)
        {
            if (w == null) return new Held(null, 0, Arms.Unarmed);
            switch (w.Kind)
            {
                case "unarmed": return new Held(null, 0, Arms.Unarmed);
                case "pistol": case "arc": return new Held("pistol", 1, Arms.Pistol, w.Kind == "arc");
                case "rifle": case "smg": return new Held("rifle_auto", 1, Arms.Rifle, w.Kind == "smg");
                case "shotgun": return new Held("shotgun_sawn", 1, Arms.Rifle);
                case "thrown": return new Held(w.DmgType == "fire" ? "bottle" : "grenade_stick", 1, Arms.Thrown);
                default:
                    if (w.Hands >= 2) return new Held("bat", 1, Arms.Club2, true);
                    return w.DmgType == "blade" ? new Held("machete", 1, Arms.Melee) : new Held("crowbar", 1, Arms.Melee);
            }
        }

        /// <summary>The model a thrown item flies as (a grenade, a fire bottle, a spike).</summary>
        public static Held Thrown(ItemDef item)
        {
            if (item?.Held != null && HeldModels.TryGetValue(item.Held, out var h) && h.Arms == Arms.Thrown) return h;
            return new Held(item?.Weapon?.DmgType == "fire" ? "bottle" : "grenade_stick", 1, Arms.Thrown);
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

        // ------------------------------------------------------------------------------------------- holding a weapon

        /// <summary>A hand's hold: the palm's directions in the weapon's frame (Unity's: +Z along the barrel or blade, +Y its
        /// top or spine, +X right; origin the main grip), where its centre sits, and how the fingers close.</summary>
        public readonly struct Grip
        {
            /// <summary>Across the knuckles, from the little finger to the index, in the weapon's frame.</summary>
            public readonly (double X, double Y, double Z) Across;
            /// <summary>Out of the palm, in the weapon's frame.</summary>
            public readonly (double X, double Y, double Z) Palm;
            /// <summary>The finger joints' bend (knuckle, middle, tip), the index's own (on a trigger), the thumb's.</summary>
            public readonly double Knuckle, Middle, Tip, Index, Thumb;
            /// <summary>Nothing is held: the thumb lies over the closed fingers.</summary>
            public readonly bool ThumbOver;
            public Grip((double, double, double) across, (double, double, double) palm, double knuckle, double middle, double tip, double index, double thumb, bool thumbOver = false)
            { Across = across; Palm = palm; Knuckle = knuckle; Middle = middle; Tip = tip; Index = index; Thumb = thumb; ThumbOver = thumbOver; }
        }

        /// <summary>A pistol grip (pistol, revolver, a long gun's grip): the barrel along the hand, the handle across the palm,
        /// the index along the trigger guard. Right hand: the palm faces left (-X), the index above the little finger (+Y).</summary>
        public static readonly Grip PistolGrip = new((0, 1, 0), (-1, 0, 0), 78, 88, 48, 40, 35);
        /// <summary>A hammer grip (blades, clubs, a bottle, a grenade): the shaft across the palm out past the index (+Z),
        /// the edge forward of the knuckles; right hand.</summary>
        public static readonly Grip HammerGrip = new((0, 0, 1), (-1, 0, 0), 80, 92, 52, 80, 40);
        /// <summary>The off hand under a long gun's fore-end: palm up, the index towards the muzzle (left hand).</summary>
        public static readonly Grip ForeEnd = new((0, 0, 1), (0, 1, 0), 62, 72, 40, 55, 25);
        /// <summary>The off hand on a two-handed club's handle at the butt, below the main hand (left hand, a hammer grip): as real
        /// right-handed people hold a bat or an axe, the dominant hand toward the head (the bat's sidecar `hands`, 2026-11-18;
        /// until then the off hand above the main one, which no captured swing holds).</summary>
        public static readonly Grip OffHammer = new((0, 0, 1), (1, 0, 0), 80, 92, 52, 80, 40);
        /// <summary>The off hand wrapping a pistol's grip from the left (palm to the grip, the index under the guard).</summary>
        public static readonly Grip PistolSupport = new((0, 1, 0), (1, 0, 0), 70, 78, 42, 70, 20);
        /// <summary>A fist (the guard, a blow).</summary>
        public static readonly Grip Fist = new((0, 1, 0), (-1, 0, 0), 92, 100, 70, 92, 50, thumbOver: true);

        /// <summary>Where a hand holds (the palm's centre, the axis of a handle in a closed hand) from its wrist, in shares of the
        /// hand's length (wrist to the middle finger's knuckle): along the hand towards the knuckles, and out of the palm (a
        /// palm is ~3 cm thick at the metacarpals; handles 3-4 cm across). The game's hands (Game/Fighting/Limbs.cs Hand) are
        /// measured by the same shares.</summary>
        public const double PalmAlong = 0.55, PalmOut = 0.33;

        /// <summary>A grip's palm frame in the weapon's frame as Unity builds it (LookRotation(across, palm)): its right, up and
        /// forward axes.</summary>
        public static ((double X, double Y, double Z) Right, (double X, double Y, double Z) Up, (double X, double Y, double Z) Forward) PalmFrame(Grip g)
        {
            var f = Unit(g.Across);
            var r = Unit(Cross(g.Palm, f));
            return (r, Cross(f, r), f);
        }

        /// <summary>The palm's centre from the wrist, in the weapon's frame, for a hand of <paramref name="hand"/> m (wrist to
        /// the middle knuckle) on a grip: the hand runs along the palm frame's right axis on a left hand and against it on a
        /// right one (the knuckles' line little-to-index is the frame's forward, the palm its up). The IK chain the game solves
        /// ends at the wrist, so this is where it has to reach to put the palm on the grip.</summary>
        public static (double X, double Y, double Z) PalmFromWrist(Grip g, bool left, double hand)
        {
            var (r, u, _) = PalmFrame(g);
            return Add(Mul(r, (left ? 1 : -1) * PalmAlong * hand), Mul(u, PalmOut * hand));
        }

        /// <summary>A long gun's model (a stock and a fore-end: two hands, a butt for the shoulder).</summary>
        public static bool LongGun(string model) => model is "rifle_auto" or "rifle_bolt" or "shotgun_sawn";

        /// <summary>The main hand's grip for a model.</summary>
        public static Grip MainGrip(string model) => model is "pistol" or "revolver" || LongGun(model) ? PistolGrip : HammerGrip;

        /// <summary>The off hand's grip on a model's <c>grip_off</c> (the pistol has none: the support hand wraps the grip).</summary>
        public static Grip OffGrip(string model) => LongGun(model) ? ForeEnd : model is "pistol" or "revolver" ? PistolSupport : OffHammer;

        // ------------------------------------------------------------------------------------------- the ready hold

        /// <summary>
        /// A two-handed weapon's ready hold (<see cref="HandsIk.Hold"/>), made for each body each frame from its own shoulders
        /// and arms, in the shoulders' frame (origin the main shoulder's joint, +X along the shoulders to the main side, +Y up,
        /// +Z ahead of them): the main grip at <see cref="Grip"/> (shares of the main arm's reach, shoulder joint to palm), the
        /// weapon's line tipped <see cref="Pitch"/> below level and turned <see cref="Across"/> across the body toward the
        /// support side, the off hand on grip_off wherever that falls (<see cref="PlaceHold"/> keeps it in the off arm's reach).
        /// Sized by the arms themselves, so the elbows bend as a real hold bends them on every body (a hold made for one rig
        /// puts the hands out of reach on another: the authored stopgap's, on its own rig).
        /// </summary>
        public readonly struct ReadyHold
        {
            /// <summary>Degrees the weapon's +Z (barrel, blade, head) is tipped below level (negative: raised).</summary>
            public readonly double Pitch;
            /// <summary>Degrees it is turned across the body toward the support (left) side (negative: to the main side).</summary>
            public readonly double Across;
            /// <summary>The main grip from the main shoulder's joint, in shares of the main arm's reach (shoulders' frame).</summary>
            public readonly (double X, double Y, double Z) Grip;
            public ReadyHold(double pitch, double across, (double, double, double) grip) { Pitch = pitch; Across = across; Grip = grip; }
        }

        /// <summary>A long gun at the low ready, standing (a patrol ready: the gun across the body, the muzzle 40° below level
        /// and 65° across toward the support side, the main hand on the grip before the lower chest, a little inside the main
        /// shoulder). Sized (tools: a grid over the hold on a body with real proportions, every long gun's sidecar) so the main
        /// elbow bends about 100°, the support elbow 40-65° with its hand on the fore-end, and no part of the gun from the butt
        /// to the fore-end passes within 9 cm of the shoulders' plane in front of the trunk.</summary>
        public static readonly ReadyHold LongGunReady = new(40, 65, (-0.34, -0.36, 0.34));
        /// <summary>A long gun held crouched behind cover: flatter (25° down, its muzzle clear of the knees), further ahead.</summary>
        public static readonly ReadyHold LongGunCrouched = new(25, 60, (-0.34, -0.30, 0.42));
        /// <summary>A two-handed club ready to swing: raised 60° before the main shoulder, both hands together on the handle in
        /// front of the lower chest.</summary>
        public static readonly ReadyHold ClubReady = new(-60, -20, (-0.25, -0.48, 0.40));

        /// <summary>The ready hold for a weapon and stance (null: the clip's own hands).</summary>
        public static ReadyHold? Hold(Arms a, bool crouched) => a switch
        {
            Arms.Rifle => crouched ? LongGunCrouched : LongGunReady,
            Arms.Club2 => ClubReady,
            _ => null,
        };

        /// <summary>How far apart a blow's hands hold a two-handed club while its clip plays (m, palm to palm along the haft; null: as the weapon has
        /// them, 9 cm). The captured man of the men's cut holds his 16.9 to 17.8 cm apart all through it, 17.6 in the middle (CMU 02_07); with the
        /// off hand drawn up to 9 the left upper arm lay on the chest (C1 strike2:club2, 26 men). The women's cut keeps today's.</summary>
        public static double? CutPalms(MotionState s, bool female) => !female && s != null && s.ClipFor(false) == "club_cut_m_cmu" ? 0.176 : null;

        /// <summary>A woman stands with the two-handed club as the swordsman whose cut she plays stood before his blows (CMU 02_07, 17.80-18.77 s,
        /// medians, mirrored onto the main hand), and crouches in the common hold.</summary>
        public static readonly ReadyHold ClubReadyF = new(-60, -23.5, (-0.124, -0.185, 0.797));
        /// <summary>The hips over the ground as a share of the body's humanScale (as <c>StanceWidth</c> weighs them): the lowest of the 25 women in the ready's
        /// loop and the highest in the held crouch's, as the gate recorded them. Between them the hold goes from the one to the other.</summary>
        public const double ClubHipsReadyF = 0.8815, ClubHipsCrouchF = 0.3294;
        /// <summary>A man crouched with the two-handed club: the grip at the long gun's crouched height and reach, the club's own line. One hold for
        /// standing and crouching held the hands at his knees, and in cover the forearm lay in the thigh of 49 of 54 men (club pick 1, 2026-12-26:
        /// 40 of those 49 close, none opens). He goes over to it by how high his hips are, as she does to hers.</summary>
        public static readonly ReadyHold ClubCrouchedM = new(-60, -20, (-0.25, -0.30, 0.42));

        /// <summary>How far the trunk leans (degrees, hips to neck off the vertical) in a man's ready with the club at the least, and in the swordsman's, which the women play, at the most
        /// (2 and 98 in 100 of the frames of their loops).</summary>
        public const double ClubLeanReadyM = 34.2, ClubLeanUpright = 5.5;

        /// <summary>The hold a body wants now, by how high its hips are (<paramref name="hips"/>, a share of its humanScale). The swordsman stood upright:
        /// his guard says nothing of a crouch, where a woman's hold stays the common one. How fast a hold goes over is <see cref="HoldTowards"/>'s alone.
        /// <para>A man's standing hold is made for the lean of his ready, which hangs the arms clear of the trunk; upright, as he comes up from cover, the same hold had the hands at
        /// the belly and the off upper arm along his side (50 of 54 men). So by how far his trunk leans (<paramref name="lean"/>, degrees, hips to neck off the vertical) it goes from
        /// his own to the hold of the swordsman, who stood upright (docs/qa/picks/club3.txt: 48 of 59 failing cells closed, one opened).</para></summary>
        public static ReadyHold? Hold(Arms a, bool crouched, bool female, double hips, double lean = ClubLeanReadyM)
        {
            var h = Hold(a, crouched);
            if (a != Arms.Club2 || h is not { } common) return h;
            var u = female ? 1.0 : Math.Max(0.0, Math.Min(1.0, (ClubLeanReadyM - lean) / (ClubLeanReadyM - ClubLeanUpright)));
            var (low, up) = (female ? common : ClubCrouchedM, Between(common, ClubReadyF, u));
            var k = Math.Max(0.0, Math.Min(1.0, (hips - ClubHipsCrouchF) / (ClubHipsReadyF - ClubHipsCrouchF)));
            return Between(low, up, k);
        }

        private static ReadyHold Between(ReadyHold a, ReadyHold b, double k) =>
            new(a.Pitch + (b.Pitch - a.Pitch) * k, a.Across + (b.Across - a.Across) * k, Add(a.Grip, Mul(Sub(b.Grip, a.Grip), k)));

        /// <summary>A direction in the weapon's frame turned into the shoulders' frame by a hold's line (Unity's turns:
        /// across about +Y toward -X, then the pitch about +X tipping +Z down).</summary>
        public static (double X, double Y, double Z) HoldTurn(ReadyHold h, (double X, double Y, double Z) v)
        {
            double p = h.Pitch * Math.PI / 180.0, a = -h.Across * Math.PI / 180.0;
            // about X by the pitch: y' = c y - s z, z' = s y + c z
            var y1 = Math.Cos(p) * v.Y - Math.Sin(p) * v.Z; var z1 = Math.Sin(p) * v.Y + Math.Cos(p) * v.Z;
            // about Y by the turn: x' = c x + s z, z' = -s x + c z
            return (Math.Cos(a) * v.X + Math.Sin(a) * z1, y1, -Math.Sin(a) * v.X + Math.Cos(a) * z1);
        }

        /// <summary>How fast a ready hold goes over to another one (deg/s): the arm clearance's own rate back (ArmClearance.Release), so that
        /// what the arms do between two holds is one motion. (Before, every change passed in one frame: the gun's 5° step across moved the off
        /// hand 3 cm, the crouched hold for the standing one 17 cm.)</summary>
        public const double HoldRate = 90.0;

        /// <summary>How far apart two holds are (degrees): the largest of the weapon's tip, its turn across, and the swing of the grip's place
        /// about the main shoulder.</summary>
        public static double HoldApart(ReadyHold a, ReadyHold b)
        {
            var c = Dot(a.Grip, b.Grip) / Math.Max(1e-12, Len(a.Grip) * Len(b.Grip));
            return Math.Max(Math.Max(Math.Abs(a.Pitch - b.Pitch), Math.Abs(a.Across - b.Across)), Math.Acos(Math.Max(-1.0, Math.Min(1.0, c))) * 180.0 / Math.PI);
        }

        /// <summary>The hold laid this frame on its way from the last one laid to the one wanted: how far apart they are
        /// (<see cref="HoldApart"/>) goes at <see cref="HoldRate"/>, tip, turn and grip in step. For every change of a hold: the gun's turn
        /// for the off arm's reach (<see cref="PlaceHold"/>), standing to crouched and back, any weapon's.</summary>
        public static ReadyHold HoldTowards(ReadyHold last, ReadyHold wanted, double dt)
        {
            double apart = HoldApart(last, wanted), go = HoldRate * Math.Max(0.0, dt);
            if (apart <= go) return wanted;
            var k = go / apart;
            return new ReadyHold(last.Pitch + (wanted.Pitch - last.Pitch) * k, last.Across + (wanted.Across - last.Across) * k, Add(last.Grip, Mul(Sub(wanted.Grip, last.Grip), k)));
        }

        /// <summary>Where a hold puts the main grip on a body (shoulders' frame, m), and the line it holds the weapon on: its
        /// <see cref="ReadyHold.Grip"/> on this body's main arm (<paramref name="mainReach"/>: shoulder to palm); where the off
        /// hand's wrist, with its palm on grip_off, falls beyond 0.95 of the off arm (<paramref name="offArm"/>: shoulder to
        /// wrist, the chain the IK solves; <paramref name="offPalm"/>: the palm's centre from that wrist in the weapon's frame,
        /// <see cref="PalmFromWrist"/>) (a body whose shoulders stand wide for its arms, a long gun), the weapon turned further
        /// across the body, 5° at a time up to 15° (the fore-end comes in toward the off shoulder, the main hand keeps its bend),
        /// and only then moved (with its grip) just as far as brings that wrist into 0.95 of the arm: the elbow bent about 36°
        /// at the least.
        /// (The reach was the palm's on a straight wrist, shoulder to palm; but a fore-end's grip holds the hand across the
        /// line from the shoulder, palm up, so the palm reaches 6-8 % less: grip_off at 0.95 of that reach put the wrist at or
        /// past the arm's full length and the IK straightened the off arm, 2° (CombatMotionPlayTests, 2026-11-17).)</summary>
        public static ((double X, double Y, double Z) Grip, ReadyHold Line) PlaceHold(ReadyHold h, (double X, double Y, double Z) offShoulder,
            double mainReach, double offArm, (double X, double Y, double Z) gripOff, (double X, double Y, double Z) offPalm, ReadyHold? last = null, double dt = 0.0)
        {
            var grip = Mul(h.Grip, mainReach);
            var most = 0.95 * offArm;
            var wrist = Sub(gripOff, offPalm);
            var line = h;
            for (var extra = 0; extra <= 15; extra += 5)
            {
                line = new ReadyHold(h.Pitch, h.Across + extra, h.Grip);
                if (Len(Sub(Add(grip, HoldTurn(line, wrist)), offShoulder)) <= most) break;
            }
            // (from the hold laid last frame towards this one; none: this one is taken up as it is)
            if (last is { } was) { line = HoldTowards(was, line, dt); grip = Mul(line.Grip, mainReach); }
            var gap = Sub(Add(grip, HoldTurn(line, wrist)), offShoulder);
            var d = Len(gap);
            return (d <= most ? grip : Add(grip, Mul(gap, (most - d) / d)), line);
        }

        private static (double X, double Y, double Z) Add((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        private static (double X, double Y, double Z) Sub((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        private static (double X, double Y, double Z) Mul((double X, double Y, double Z) a, double k) => (a.X * k, a.Y * k, a.Z * k);
        private static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        private static double Len((double X, double Y, double Z) a) => Math.Sqrt(Dot(a, a));
        private static (double X, double Y, double Z) Cross((double X, double Y, double Z) a, (double X, double Y, double Z) b) =>
            (a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        private static (double X, double Y, double Z) Unit((double X, double Y, double Z) a) { var l = Len(a); return l > 1e-12 ? Mul(a, 1.0 / l) : a; }

        /// <summary>Where the support hand's palm sits on a pistol (no <c>grip_off</c> staged): against the grip's left side,
        /// a little below and behind the shooting hand's palm (m, weapon frame).</summary>
        public static readonly (double X, double Y, double Z) PistolSupportAt = (-0.032, -0.018, -0.012);

        /// <summary>Where a weapon rides out of the fight (A1: holstered or slung): the bone it hangs from and its place and
        /// lie in the body's frame (m at a 0.935 m hip height, scaled to the body; +X the body's right, +Y up, +Z its front):
        /// the weapon's +Z (barrel, blade) and +Y (top) directions.</summary>
        public readonly struct Holster
        {
            public readonly string Bone;
            public readonly (double X, double Y, double Z) At, Forward, Up;
            public readonly bool Hidden;
            public Holster(string bone, (double, double, double) at, (double, double, double) forward, (double, double, double) up, bool hidden = false)
            { Bone = bone; At = at; Forward = forward; Up = up; Hidden = hidden; }
        }

        public static Holster HolsterFor(Held h)
        {
            switch (h.Arms)
            {
                case Arms.Pistol:
                    // on the right thigh, muzzle down, the grip forward and up to the hand
                    return new Holster("RightUpperLeg", (0.115, -0.13, 0.0), (0, -1, 0.12), (0, 0.12, 1));
                case Arms.Rifle:
                    // slung across the back, muzzle up over the left shoulder
                    return new Holster("Chest", (0.0, 0.0, -0.17), (-0.42, 0.9, 0), (0, 0, -1));
                case Arms.Club2:
                    // across the back, the head up over the right shoulder
                    return new Holster("Chest", (0.0, -0.05, -0.16), (0.4, 0.9, 0), (0, 0, -1));
                case Arms.Melee:
                    // through the belt at the left hip, blade or head down and a little forward
                    return new Holster("Hips", (-0.17, -0.04, 0.03), (0.05, -1, 0.25), (0, 0.25, 1));
                default:
                    return new Holster("Hips", (0, 0, 0), (0, 0, 1), (0, 1, 0), hidden: true);
            }
        }
    }
}
