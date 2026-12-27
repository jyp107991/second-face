# Gate batch 4: what each part has to do to land

Written on 2026-12-26, before anything of it was run in Unity. The batch is measured once, over the whole cast, on batch 3's tree with every part in,
and read part by part against batch 3's verdict. The parts act on different cells; where two could, the measure decides (F and K cells of the fifteen
women are the shoes', G cells the garments').

| Part | What it changes | It lands if |
|---|---|---|
| S | fifteen women's high heels made flat work shoes (their `_slim.bytes`) | on those women no F1, F2, F3w, F4, K1 or Kb cell opens in any state |
| G (OUT until cloth pick 4: it goes only with C0, and C0 failed cloth pick 3's rule 3) | garments about the neck cut by smooth lines; the cape open on the arm's inner side and along the ribs (Female_Adult_15's everyday C1, 28 cells); an earpiece drawn into one man's neck | no G1, G2, A4 or C1 cell opens on anybody in any state |
| E (OUT until cloth pick 4, as G) | the arm rule reads a garment's edge on the trunk where it is: a body vertex the hem all but reaches (past the middle of the mesh's edge) counts as under it. It read the skin there, 1.2 to 3 cm inside a jacket's hem or a belt's edge | built in one with G, so read with it: no G1, G2, A1, A2, A4 or C1 cell opens on anybody in any state that G's cut does not explain; and under cloth pick 2's C0 at least 7 of the 13 everyday C1 cells Male_Adult_04 kept in cloth pick 1 close. If not, E comes out alone (one line, `covers`) |
| H | a man holds the two-handed club, while his captured cut plays, as the captured man did: palms 17.6 cm apart (CMU 02_07: 16.9 to 17.8 all through the cut) instead of 9 | of the men's C1 cells failing in `strike2:club2` in batch 3's verdict at least 20 in 26 close (the same share if there are more or fewer), and none opens for a man in `strike2:club2` or `ready:club2` |
| L | the long gun's lowering is left once the gun is down (0.55 of the take, the feet still since 0.3) instead of at 0.92; a reload and hands up begin 0.8 s sooner | at least 4 in 7 of the C1 cells failing in `reload:rifle` close, C1 fails less often in `lower:rifle`, and no cell opens in either or in the ready after them |

- The men's captured punches (docs/qa/picks/fists3.txt, passed on all 54 men, its second rule with nothing to spare): in the batch's verdict `strike:unarmed` A1 fails for at
  most 4 men and no everyday cell opens by them; the ten cells the trial opened are waived by name if they are still open. A man's blow reach with bare hands and the angle he strikes
  at are read again before the batch lands (`StepInPlayTests`).
- The crowd of a place is given faces nobody beside them has while the library lasts (V82). It changes who stands in a place, not how anybody moves: the gate makes its people
  itself, so the verdict must be the same with it.
- A part that misses its line comes out, and the batch is measured again without it. H has been tried once before with the hands apart in the blow alone
  (14 of 26, line 20: out); this is its last trial. Its reason is the capture, not the count.
- H moves the club in the main hand, so WG1 (the main hand on its grip) is read where the hand is meant to hold, that far up the haft; the limit
  (and WG2's for the off hand) is as it was.
- **TAKEN OUT on 2026-12-27, before the verdict was begun: H and L both miss their lines.** Read off this batch's own people and code in every fight state (elbow pick 2's arm T, all 79), which is what the verdict reads:
  H closes 35 of the men's 50 cells in `strike2:club2`; 20 in 26 of them are 39. It was its last trial, so it is not tried again in this form; the cells wait for the cause of what was left (15 men, the left upper arm still 0.6 to
  4.2 cm in the chest with the palms 17.6 cm apart). L's line asks 4 in 7 of the cells failing in `reload:rifle`; batch 3 had already closed six of the seven it was written for, and the one left does not close (1.07 to 1.01 cm). It
  closes 16 of 68 in `lower:rifle`, and that alone was not its line. The lowering is being taken up by itself for another fault (V97: both arms flicker, and the gun dips past the ready and comes back; docs/qa/picks/lower1.txt),
  where its end is chosen again. Neither line is changed. The code is as on main, and so are the lowering's rows (AppliedSteps, root_motion_steps, root_motion_paths) and its twelve exit times in the state machine, main's own.
- The batch as a whole then goes by the waiver policy (CLAUDE.md) like any other.

Added on 2026-12-26, before the batch was run: **V, a blow is struck at its target's line** (`Core/Combat/BlowTurns.cs`, one line of `Battle.Face`). No measure of the gate reads it, for the gate plays
its blows at nobody; the batch's verdict must be the same with it. It is judged by `StepInPlayTests.AtTheBeatTheBlowReachesTheBody`: every blow's point within 8 degrees of the line to its target at the beat
(the man's thrust was 37 off, the woman's thrust and cross 24), and no blow farther from the skin than before.

Added on 2026-12-26, before the batch was run: **B, the thumb of a fist** (`Hand.ThumbOver`, `CombatMotion.Fist`). Every fist in the game had its thumb out: its root was turned by 25 degrees and
nothing folded. It lies over the first two fingers now. It is judged by `FistTests` (its end 0.6 to 3 cm from the middle finger's middle bone on all people, both hands) and by its pictures; and it opens
no cell in the batch's verdict (the hand is part of C1). A miss of either: out.

Taken out on 2026-12-26, before the batch was run: **F, a held foot stands on its ground by its whole sole's skin** (`Fighter.Stand`). Measured by itself on batch 3's tree (feet pick 4,
docs/qa/picks/feet4.txt on wip/pick-feet4; 59 of 79 people read when it was decided), it closed 21 cells and opened 21, nine of them crouch:rifle's F4 and the rest of the feet in cover:
its line here was to open none. That was its last trial. The women's F4 in the crouch is feet pick 5's (the feet set down as they will stand, `Fighter.Settle`): it joins the batch if its
rules there hold (docs/qa/picks/feet5.txt on wip/pick-feet5), and is then read here by the line F had.

Read on 2026-12-26, before the batch was run: **K, the women's feet set down in the crouch as they will stand** (`Fighter.Settle`), holds its trial's four rules (70 cells closed, 12 opened) and is
in the code. Seven of the twelve are of the measures the line above allows none in: Kb of Female_Adult_12 in six states (149 to 152 degrees against 148) and one F4 in cover_up:rifle. **As it is, K
misses this line.** The line stays as it was written: either the cause of those seven is mended before the batch is run, or K comes out of it.
**Taken out on 2026-12-26: K comes out of the batch.** Two mends of it were tried by themselves, each with its rules written before its runs: the foot at its last place as well (feet pick 7, K2) and with it
the hips as high as the knees need (feet pick 8, K3). K3 closed all 8 creeping crouch:rifle feet of the 17 women read and 54 cells in all, folded nobody's knee past 147 degrees, and opened two cells of the
feet in throws (Female_Adult_11 throw_more:rifle F2 6.94 to 7.26, rel_FA06k throw_more:pistol F2 6.58 to 7.12; the line is 7.1), where its rule allowed none (docs/qa/picks/feet8.txt on wip/pick-feet8). The
women's feet that creep as they go down into the crouch stay as they are, a named item for a better take.

Moved on 2026-12-26: **G and E are batch 3's now** (its everyday failures had to fall for it to land), with their lines as they stand above; they are read in batch 3's verdict (`docs/qa/batch3_rules.md`).
What they leave here is only the build: every person's data on this branch is of the same cut.

Read on 2026-12-26: **J, a landed foot stands a quarter of a second before it steps again or turns with the take, and W, no foot sets off for a stance the body will not come to** (`Fighter.StandLeast`,
`Fighter.Passing`) hold feet pick 6's five rules over all 79 people (W closes none and opens 2; J with it closes 32 and opens 4; men giving up in a slip slide in 0 frames at the median, from 3) and are in
the code (the pictures of the first reading were taken with the time stopped and said nothing; taken again with the time running on 2026-12-26 they hold: docs/qa/picks/feet6.txt). They were tried with K in every arm. Their line here is the trial's own: against batch 3's verdict no more than 5 cells of the feet and knees open that K's, K2's or the shoes' lines do not already count.

Read on 2026-12-26 in batch 3's rehearsal, before this batch was run: every woman whose heel stands past F2's line in a throw (17 cells of five women; the waiver F2 combat:throw, due at this batch's verdict) is one
of the fifteen S gives flat shoes. S's line stays what it is; that those cells close is what is expected of it and is read with it, for the waiver blocks the batch if they do not.

Read on 2026-12-26: **UT, a man's hold on the two-handed club goes by the lean of his trunk and hangs from the higher shoulder** (`CombatMotion.Hold`, `Fighter.ReadyHold`), holds club pick 3's four rules on all 54
men (48 cells closed, 1 opened; docs/qa/picks/club3.txt). It goes in once batch 3's code, which has the crouched hold it starts from, is on this branch. Its line here: of the men's C1 cells failing in
`cover_up:club2` in batch 3's verdict at least 3 in 4 close, and no more than 2 people open in any one state and measure of the club that H's line does not already count.

Added on 2026-12-26, before the batch was run: **the pose held while no time passes** (`People/Standstill.cs`). No measure of the gate reads a frame in which no time passes; the batch's verdict must be the same with it.
It is judged by `StandstillTests`: five people, at ease and in a fight's stances, move less than half a millimetre while the time stands, and go on from the same states after.

**Joined on 2026-12-26: batch 3 as its verdict run has it** (wip/batch3, with crouch pick 7's T: a crouched forearm keeps its air over the top of a thigh too; all five rules hold on all 79). Fifteen women's
garment points, the stamps and the controller are batch 4's own files from before the join and are made again, with everybody's, by the generate run this batch needs before its verdict.

Read on 2026-12-26 and in: **N, the foot a throw leaves a person standing on keeps its heading until it steps** (`Fighter.Feet`; docs/qa/picks/feet9.txt, its rules held on all 79: 56 cells closed, 1 opened, none of
the feet's). Its line here: of the women's F4 cells failing in `after_throw` in batch 3's verdict at least 3 in 4 close.
**TAKEN OUT on 2026-12-27, before the verdict was begun: N comes out of this batch and goes with the measure batch.** Read off this batch's own people and code (elbow pick 2's arm T, all 79), it closes 32 of those 67 cells; 51 were
needed. Its trial (56 of 56) was read by the limits as decided on 2026-12-26, a step's first and last frames left out (1 frame in 266 over 10 cm/s where 15 were); by main's, which judge this batch, the same feet stand at 6 frames in 282
where 5 may be (21 before). The line was written here without saying by which limits it had been read. It is not changed now that its result is known. By its trial's rules, which it held on all 79, it belongs to the batch that brings
those limits; feet pick 13 (O), tried on top of it, goes the same way if it holds, and this batch does not wait for it.

Read on 2026-12-26 and in: **P, a man parries with the off arm in his blade guard** (`melee_block_e16_built`, tools/unity/motion/off_arm_guard.py; docs/qa/picks/parry1.txt, its rules held on all 54 men: A2 in
strike:melee_block closed on all 54 by the limits the measure batch brings, 1 cell opened elsewhere). By main's limits, which judge this batch, those cells pass before and after it. Its line here: no cell of
`strike:melee_block` opens on a man against batch 3's verdict.

Read on 2026-12-26 and in: **D for the men, a standing foot keeps its heading going down into a crouch and coming up out of one** (`Fighter.Feet`; docs/qa/picks/feet11.txt: held on all 54 men, 11 F4 cells closed of
11, none of the feet's or knees' opened, 2 others; out on the women). Its line here: of the men's F4 cells failing in `cover` and `crouch:rifle` in batch 3's verdict at least 3 in 4 close.

Written on 2026-12-27, before any of it was measured on the gate: **U, what is worn hides what lies under it** (`RbLayerSet.Cover`, `RocketboxLayers`, Cloth.shader; wip/under, V94). A garment is a copy of the body
pushed out, and the shirt under it came through where the two bent differently. The body's points under a garment are not drawn now, garments whose edges meet are cut on one line, and the points of one place go out
together (they split at hard edges). By the offline count over the 79 people, two outfits, four sides: body cloth through garments 6,798 to 3,703 cm2, gaps between garments 13,833 to 3,043 cm2, no hole.
 - It joins if `LayersHideTests.WhatIsWornHidesWhatIsUnderIt` passes (points opened and holes together no more than one in fifty of those cured) and its pictures, looked at, show nothing worse than before.
   IT JOINED on 2026-12-27 (bc36d4d6): run 52052735476, 3,234 points cured, 5 opened, 45 of holes (64 may be); eleven people looked at from the front and the back in one outfit or the other, nothing worse.
 - Its line in the verdict: the everyday states fail in no more cells than in batch 3's verdict (189), and no G1, G2 or A4 cell opens on anybody in any state. The garments' surfaces moved, so single contacts
   may close and open; the everyday runs on its own tree (AtEase1, AtEase2 on wip/under, the base of cloth pick 6) say which before the verdict is begun.
 - Read on its own tree, 05:45Z on 2026-12-27 (AtEase1 and AtEase2 on wip/under, the second of them run 52053411426; all 79 people): 199 cells fail where batch 3's verdict had 189. Eleven contacts open, all on one man (Construction_Male_03, 0.5 to 1 cm), one
   closes, and nothing of any other measure opens. By itself it would miss the count above; L, below, closes all eleven. No G1, G2 or A4 cell is opened by it.
 - The import's mend that came with it (V95: a body's first slim file reaches its import whatever Library the editor starts from) goes into this batch either way.

Read on 2026-12-27 05:45Z and in: **L, clothes worn against the body give nothing to an arm at rest, a loose cape gives as it did** (`BodySkin.Loose`, `ArmClearance.Give`; docs/qa/picks/cloth6.txt: all four of its rules hold on the 79:
193 of 199 everyday contacts close, one cell opens, nobody's arm hangs further out by more than 1.74 degrees where 2.5 are allowed, the pictures show nothing worse). It is read only of an arm at rest, so no fight state is meant to change by it.
 - Its line in the verdict: of the 189 everyday C1 cells failing in batch 3's verdict at least 4 in 5 close; no more than 6 everyday cells open in all, and no other measure for more than 2 people in a state.
 - One of those is known: A4 of Construction_Male_03 in idle1, 6.25 where 6.0 may be (his arm no longer lies in his vest). It is L's and counts on L's line. U's line, "no A4 cell opens", is read without it: on U's own tree that cell passes, at 2.31.

Out on trial, each by rules written before its runs, to join when it holds (docs/qa/picks/ on the branch named):
| pick | what | cells it is for | branch |
|---|---|---|---|
| feet 14 to 16 | OUT, all of them (pick 16, the last, failed its rules 1, 3 and 4 on 2026-12-27). What is left in cover and coming up from it are two to seven frames as a foot lands or lifts, listed again once the measure batch leaves a step's edges out | cover, cover_up, crouch:rifle F4, the women | none |
| feet 13, O | the first foot out of a throw lands wide (pick 12 closed all 50 cells and missed its rule 2 on three women's high heels; read once more, by the same rules, on this batch's flat shoes) | after_throw F3w, the women | the measure batch, with N (2026-12-27) |
| way 3, WM | W (picks 1 and 2) is OUT: 6 cells of other measures opened, 5 may. WM: last frame's turn counts for as much as the arm has stayed where it was | V75 (a hand that jumps up to 40 cm), and C1 where the arms are free | wip/pick-way3; tried on this batch's own people |
| get-up 5 | a body gets up over the ground, trunk and all, its arms going with the trunk, lifted over the ground before the arm rule takes them out of the body (picks 2 to 4 are out: lifted after it alone, they went back in) | rise C1, V85 | wip/pick-getup4, docs/qa/picks/getup5.txt |
| elbow 2, KB | OUT by its rule 1 (2026-12-27, all 79): of the women's C1 cells with the two-handed club 16 of 34 closed, 17 were needed; the rifle's 14 of 15, one cell opened for 38 closed. What is left is the upper arm along the chest, where the hold itself puts it: with club pick 4's cells it waits for a woman's own hold | none now | none |

**The order of the batches, set on 2026-12-26: batch 3, then this one, then the measure batch of the three limits (`wip/measure-steps`).** The waiver F2 combat:throw (three women's heels in a throw, since main's verdict of
2026-12-26T09:22Z) falls due at the second verdict after it. Batch 3's is the first; this batch's flat shoes are what mends it, so this batch's has to be the second. With the measure batch between them that one would be blocked by it.
So this batch is read by the limits as they stand on main. The men's captured punches hold on all 54 by those too (A2 p98 125.7 against 140.5 where the punches before gave 142.3 to 143.7; A1 82.6 against 88.5), as they do by the
new ones. The parry (parry pick 1) goes in if its rules hold, though it closes nothing here: the measure batch opens its cells. The long gun's ready (rifle pick 16) needs the measure batch and waits for the one after.

**What this batch makes worse, written on 2026-12-27 before its verdict is run.** Read off elbow pick 2's arm T (this batch's own people and code, all 79, the fight states; runs elbow2_1 to 4) against batch 3's verdict:
of 38,269 cells 1,176 fail there and 678 here; 617 close and 119 open. Two of the ratchet's keys come out worse and need a waiver each, or the batch does not land:

1. **F4 combat:cover_up, 91 to about 141.** The sentence above, that the men's captured punches hold on all 54 by main's present limits too, was read on the elbow and the upper arm only and is wrong for the feet. By the limits of
   today the punches' guard opens F4 for 54 men in cover_up:unarmed, 48 in cover:unarmed and 4 in after_throw:unarmed: 4 to 12 frames of a foot landing or lifting where 4 to 7 may be, or a mean of 3.0 to 4.6 cm/s against 3. fists2 had
   said so of the first form (27 of 27 men), and fists3 passed by the limit as decided on 2026-12-26 (a step's landing and lifting are the step's own: 0 and 2 men), which comes with the measure batch, the one after this.
   The punches stay, for they also close A1 and A2 of strike:unarmed for all 54, and F4 combat:cover falls all the same (118 to 66). The waiver: cause, a step's edges counted as a standing foot's slide; fix item, the measure batch
   (`wip/measure-steps`). It is the first verdict after this one; if the key is still over 91 at the second, that batch is blocked, as the policy says.
2. **F3w combat:cover, 0 to 3** (Female_Adult_12 bare-handed and with a blade, Female_Adult_17 with a blade: 18.4 to 18.9 cm in their narrowest 2 % of frames, 18.9 asked). The cause is J: feet pick 4's arm J, by itself on batch 3's tree, read Female_Adult_12
   the same to the hundredth (18.40 cm over 109 frames). A foot that lands short of the stance waits its quarter of a second there before it steps on. Fix item: a foot landed narrower than the least stance may step on at once.

How the lines above are read with this: J's line allows 5 opened cells of the feet and knees that no other line counts. It has 4: the three F3w above and F4 cover_up:club2 on Sports_Female_02 (14.01 cm/s at p98 in feet pick 6's arm WJ and here).
None of these three women is one of the fifteen with flat
shoes, so S's line is not touched by them; on the fifteen no cell of the feet or knees opens in the fight states of this reading, and F2 in the throws falls from 17 cells to none (the waiver F2 combat:throw).
The after_throw:unarmed, cover:unarmed and cover_up:unarmed F4 of the men is the punches'. This is written with those cells known and the verdict not run; nothing here is to be widened after it.

**The numbers above are with H, L and N in; they are out (2026-12-27).** With them out the fight states fail in more cells than the 678 read, by at most 132 as far as that reading can say (H 35, L 16, N the 32 women's and at most the men's
49 of `after_throw` F4), so in some 810 at the most where batch 3's verdict has 1,176. No further key is expected to come out worse than batch 3's: what they closed goes back to what it was there.

**One clip's root is applied, not baked, since those numbers were read (c0b7a6c3, 2026-12-27).** The men's captured one-two came in with its travel baked. The rule for a clip's root (docs/COMBAT.md: whichever leaves the smaller rest wins,
with no threshold) chooses applied, 6.9 cm against 7.2, and `CombatMotionTests.RootMotionAgreesWithEachClipsTravel` failed on it; Core had not been run on this branch since the punches came in. The rule is followed, not a tie allowed. fists3
and the reading above were made with it baked, so the verdict is the first reading of it applied: nothing foretold here covers a cell that only it opens.

## The verdict (2026-12-27, run 52066936689 on 01c7b233, all 79 people, 71,961 cells)

**876 fail where batch 3's verdict had 1,365** (655 closed, 166 opened): everyday 7 where it had 189, fights 869 where it had 1,176. Line by line, by `read_b4.py`, written before the verdict:

| Line | Read | |
|---|---|---|
| S, the flat shoes: no cell of the feet or knees opens on the fifteen women | 0 | holds |
| The waiver F2 combat:throw back at none | 0 (3 before) | paid; `throw_more`'s 14 are gone too |
| UT, the men coming up with the club: 3 in 4 of C1 `cover_up:club2` close, no more than 2 men open in one state | 44 of 51; 1 | holds |
| The men's punches: `strike:unarmed` A1 fails for at most 4 men | 0 of 54 | holds; four of the ten known cells are open (Male_Adult_04 and Male_Adult_09 cover:unarmed F4, cap_Fire_Male_07n after_throw:club2 and throw_more:unarmed C1) |
| P, the parry: no cell of `strike:melee_block` opens on a man | 0 | holds |
| D, the men's standing foot: 3 in 4 of F4 cover and crouch:rifle close | 45 of 45 | holds |
| J and W: at most 5 cells of the feet and knees that no other line counts | 4 (the four foretold) | holds |
| U, the garments: everyday at most 189, no G1, G2 or A4 opened but the one known | 7; 0 | holds |
| The clothes' rule: 4 in 5 of the everyday contacts close, at most 6 everyday cells open, no other measure for more than 2 people in a state | 183 of 189; 1 | holds |

**What came out worse, by the ratchet's keys: six, where two had been foretold.** Each has its row in `motion_waivers.json`:

- F4 combat:cover_up 91 to 141 and F3w combat:cover 0 to 3, as foretold.
- **F4 combat:after_throw 120 to 156, which this file said would not happen.** The preview had N in it, and N was taken out after; without it the longer steps back into the punches' guard fail for 48 men with bare hands. "What they closed goes back to
  what it was" was wrong because the guard they go back to is a new one. N comes with the next batch.
- C1 combat:throw_more 1 to 2 (one of the ten known cells) and A4 0 to 1 (the one man known from the clothes' rule): both named here before the verdict, but not that their keys would come out worse for it.
- C1 combat:rise 1 to 3: chance. No two falls end alike; the last three verdicts have 4, 1 and 3, and none of these three people failed in the two before.

