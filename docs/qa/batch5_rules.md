# Gate batch 5: the three decided limits, and the foot a throw leaves someone standing on

Written on 2026-12-27, before anything of this batch was measured over the cast and before batch 4's verdict was in. The tree is batch 4 (wip/batch4) with wip/measure-steps merged
and N put back. Batch 4's verdict is this batch's baseline throughout.

**What is in it**

| Part | What it changes | Where it was decided |
|---|---|---|
| M1 | the punching elbow (A2 in the blows of the bare hands and one hand): 100.4 to 149.3 degrees (caps 41.1 to 161.3), was 83.9 to 140.5 | docs/qa/motion_calibration.md 15: captured karate, by the gate's own rules |
| M2 | a foot's slide while planted (F4), in the fight's states only: the first 5 frames after a step lands and the last 3 before one lifts are left out | the same; Mariani et al. 2013 |
| M3 | the frames between two moves: a measure of the arms, the knees, the head or the stance's width may be within either move's limits, in the fight's states only | the same |
| N | the foot a throw leaves a person standing on keeps its heading until it steps (`Fighter.Feet`) | docs/qa/picks/feet9.txt, its rules held on all 79 by these limits |

The owner's words were "apply best practice" (2026-12-26), after the three questions had been put in full. The limits were written down before anybody was measured by them. No limit moves outside a fight.

**It lands if**

1. **The limits change no reading, only what a reading is held to.** Outside `combat:after_throw:*` (N's), every cell of C1, F1, F2, WG1, WG2, GH, G1, G2, FY1 and FY2 has batch 4's own figures (p2, p98, max) to 0.01.
   A cell that differs means the tree differs by something nobody named: it is found first.
2. **Nothing everyday changes:** the everyday states fail in exactly the cells of batch 4's verdict.
3. **N:** by the reading of F4 before M2 (written beside the verdict, `oldReadings`) at least 2 in 5 of batch 4's F4 cells failing in `combat:after_throw:*` close (it closed 32 of 67 so on batch 4's own people),
   and by the new one at most 4 of the 79 people are left failing there with any weapon. N opens no cell of F1, F2, F3w, C1, K1 or Kb in `after_throw` for more than 2 people in a state.
4. **The two waivers batch 4 needs are paid:** F4 `combat:cover_up` is at or under 91, F3w `combat:cover` at 0. If F3w `combat:cover` is not (three women, a foot landed narrower than the least stance: M3 does not
   reach it, for both moves have a least width), it stays waived for the one batch the policy still allows, and its mend is the next batch's first item.
5. The waiver policy as for any batch. Both counts are told: the failing cells by the reading before, and by the decided limits, side by side, and the report says how many cells pass by a changed limit alone.

**What this batch must not be used for:** no part of the game that fails by these limits is judged again by the old ones, and no limit is touched after the verdict.
