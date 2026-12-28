# Gate batch 7: the raise and the off elbow

Begun 00:43Z 2026-12-28, while batch 6's tests run. The tree is batch 6 with the parts below; its lines are written before its own verdict, on the numbers batch 6's verdict gives. No limit and no measure is changed in it.

**What is in it** (each part's rules and readings: `docs/qa/picks/`)

| Part | What it changes | Read on | What it should close |
|---|---|---|---|
| the raise (raise2) | a state that begins within its take begins there: the long gun's raise is the only one, and sets in at 0.42 of its take and not at 0.63 (`Fighter.Issue`); the gun stays in both hands on its way up (V146) | all 79 | 1 (C1 `lower`): what it mends no measure reads, the gun's jump of 15.7 degrees a frame (now 2.5) |
| the off elbow's glide (raise2, club7) | on the way into a hold of both hands and out of it the off elbow goes round evenly from the move's bend to the hold's (V146) | all 79 | 1 (C1 the club's parry): the elbow's snaps of more than 20 degrees a frame, 273 to 5 |
| the two-handed club's hold (club11, over club10) | each elbow on the club keeps its plane until the arm is at the skin, and the club is held 6 cm higher in all its holds, for whom that is not enough up to 6 cm to the off side (`ArmClearance.Job.cs` HeldKeep 2, `Fighter.LearnTheClub`) | all 79 | 23 of the 85 club cells its trial saw fail (21 of 32 outside the blow), 1 opens; steps of an upper arm over 20 degrees a frame 89 to 8 |
| the men's two-handed blow (club13) | a man's blow stops where it lands: he goes back to his guard from 0.63 of the take, which plays on under the way back at half its speed; it lands on its twentieth picture (0.667 s) and not its twenty-first (`MotionState.CutM`, `StopsM`, the men's 24 ways out of the controller) | the 54 men | 48 of the men's 56 club cells its trial saw fail (47 of 47 in the blow), none opens |
| no measure reads it | two people written in a coat and in a smock wear one (V154), and a test asks it of everybody whose outer garment has a colour of its own | the rules' tests | nothing |
| no measure reads it | the guild's officials wear its coat and scarf and boots over what was an office suit, the company's guards a guard's kit, its people off the hill boots and a scarf (V162; `RbWritten`), and the test asks it of everybody of the two groups | the rules' tests | nothing |

**What it lands by** (written 2026-12-28 05:27Z, before its own verdict and not changed after it). Its parts are complete: the blade's trial (`docs/qa/picks/blade2.txt`) still runs, and what it gives goes into batch 8. Batch 6's verdict left 104 failing cells,
and each was looked up in the part of the trial that had what is now in this tree (the club's holds and the women's blow in club pick 11's EU6, the men's blow in club pick 13's S, the long gun and the parry in raise pick 2's NTRB):

| Set | Batch 6 | Left by the parts |
|---|---|---|
| C1 the two-handed club's blow | 58 | 6 (all women) |
| C1 the club's other states: parry 1, up out of cover 14, cover 5, after a throw 6, ready 5 | 31 | 0, 4, 4, 2, 1 |
| C1 the long gun: the burst's aim 1, the lowering 1 | 2 | 0, 1 |
| not touched: the blade's blow 6, two of one woman's step back, two men's feet into cover, everyday 3 | 13 | 13 |
| all | 104 | 31, and one that opens (Construction_Male_03 in cover with the club, 0.6 cm) |

1. About 32 cells fail; more than 42 is found first, before anything lands.
2. Everyday stays at 3 or under, and none opens there.
3. The one waiver is paid: C1 `combat:strike` at 58 or under (about 12).
4. Every key that comes out worse is listed in `motion_waivers.json` with its cause, or as unknown.
5. The rules' tests pass, the picked tests of its parts pass (`CombatMotionPlayTests.TheFightsFeetStandOnTheGroundAndStepBetweenStances` fails as it does on main), and the app builds from this tree.

# The joined tree (batches 7 and 8 in one)

Batch 7 alone was measured whole on 2026-12-28 (06:41:41Z, on 5f5e543e, run 52232925087): **40 cells fail where 104 did**, inside its line of 42. By the waiver policy it may not land: three keys come out worse (C1 `combat:cover` 5 to 6, `combat:lower` 1 to 2, `combat:rise` 0 to 1), and while any key is worse the everyday states must fall, which they do not (3 and 3). The third of those keys the check itself did not see: it took a set of which nothing failed before for one that had not been measured (`tools/qa/gate_ratchet.mjs`, mended with this: the same measures' code measures the same sets).

**What is in the tree** (`wip/prep8`): all of batch 7, and

| Part | What it changes | Read on | What it closes |
|---|---|---|---|
| the blade's blow (blade2, A) | the slash's hand is drawn along its arc within the clearance's step, so that the elbow of the arm that strikes is looked for round it until the arm is clear | all 79 | the 6 of the blade's blow |
| a worn thing's edge (rim1, R) | an arm at rest reads a garment at its full thickness up to the edge where it is cut | all 79, the everyday states | 1 everyday (Male_Adult_03 at ease, his forearm on his belt) |
| the club after a throw (takeup8, B) | the club comes off the back into the main hand, and the off hand goes round the body to it as one hold (V114) | all 79, after a throw | 1 (Police_Male_06 after a throw) |
| no measure reads it | fourteen people wear the coat they are introduced in (V154; `RbWritten`) | the rules' tests | nothing |

**What it lands by** (written 2026-12-28 before its own verdict was sent, and not changed after it):

1. About 32 cells fail (40, less 6, 1 and 1). More than 42 is found first, before anything lands. Two more after a throw (Female_Adult_02, cap_Fire_Male_07n) read nothing in the trial of the club's take-up, with and without it: they hang on what went before and may be there or not.
2. The everyday states fall, to 2 or under, and none opens there. With one key worse and three everyday cells left it does not land.
3. The one waiver is paid: C1 `combat:strike` at 58 or under (about 12: 9 of the women's blow with the club, 3 of one woman's step back).
4. Every key that comes out worse is listed in `motion_waivers.json` with its cause, or as unknown. Expected: C1 `combat:cover`, C1 `combat:lower`, C1 `combat:rise`, one cell each.
5. The rules' tests pass, `CombatMotionPlayTests` and `ClearanceJobTests` pass (`TheFightsFeetStandOnTheGroundAndStepBetweenStances` fails as it does on main), and the app builds from this tree.

## The joined tree's verdict (2026-12-28, run 52280677693 on 7fd2becf, all 79 people, 71,961 cells)

**30 fail where batch 6's verdict had 104** (79 closed, 5 opened): everyday 2 where they were 3, fights 28 where they were 101. They stand on 18 of the 79 people.

| Line | Read | |
|---|---|---|
| 1. About 32 fail; more than 42 is found first | 30 | holds |
| 2. Everyday falls to 2 or under, none opens | 2 (Male_Adult_03's forearm on his belt is closed); none opened | holds |
| 3. The one waiver paid: C1 `combat:strike` at 58 or under | 12: 9 of the women's blow with the club, 3 of one woman's step back | holds |
| 4. Every key that comes out worse is listed | two, each by one cell: C1 `combat:cover` 5 to 6, C1 `combat:lower` 1 to 2, with what is known of the cause and what is not. The third that was expected, C1 `combat:rise`, is not there | holds |
| 5. Its own tests, the build and the rules' tests | the rules' tests 918 of 918 that run (52277887756, on 5090ae61; after it came texts, the ratchet and its test, 21 of 21), `CombatMotionPlayTests` 14 of 15, the one as on main (52277864889, same commit), `ClearanceJobTests` (52275015926, on 6ba34340, before the club's take-up); the whole EditMode suite and the app are sent from this verdict's commit | open |

Five cells opened, all C1 and none deeper than 0.84 cm: Construction_Male_03 and Sports_Female_02 in the crouch with the club, Sports_Female_02 in the step back with it, Male_Adult_07 as the long gun comes down, and cap_MA17k after a throw
(his left forearm at his side, 0.84 cm). That last one no trial had shown and batch 7's own verdict did not have: its cause is not known. After a throw 2 cells fail where 6 did.

Against batch 7's own verdict (40): 11 closed, 1 opened. All six of the blade's blow are closed, as the trial had said.
