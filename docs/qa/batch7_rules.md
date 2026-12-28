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
