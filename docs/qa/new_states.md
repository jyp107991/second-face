# The fight's states the gate reads since batch 3

`cover`, `cover_up`, `throw_more`, `after_throw` and `lower` were always played by the game and never read by the gate before batch 3. This is
everything that fails by the verdict of batches 7 and 8 in one, 2026-12-28 (run 52280677693 on 7fd2becf: 79 people, 25 women and 54 men, 71,961 cells, 30 failing where batch 6
had 104): **15 cells** of these states (28 before), 13 of the fight's older states (73 before) and 2 everyday (3).

| What | Cells (batch 6) | Who | Cause | What mends it |
|---|---|---|---|---|
| `strike2` C1 | 9 (58) | 9 women (club2 9) | The end of the blow itself: after the club has landed the recorded swing goes on through air and draws the off arm into her side, until the take is left (`docs/qa/picks/club14.txt`; that it was the guard, as said here before, was true before club pick 11): 1.02 to 1.09 m up, 0.6 to 4.3 cm, under a cape, a vest or a gaiter; on one of them her jacket's sleeve | Club pick 16, in batch 9: the blow stops where it lands, as the men's does; the sleeve with sleeve pick 2 |
| `cover` C1 | 6 (5) | 4 women, 2 men (club2 6) | The crouch with the club: elbows on thighs (four, 0.50 to 1.35 cm), one man's arm at his side (0.97), one woman's sleeve (0.59) | One by one; the sleeve apart |
| `cover_up` C1 | 3 (14) | 3 women (club2 3) | Two of these women's elbows and the one sleeve, on the way up | with `cover` |
| `dodge` C1 | 3 (3) | Sports_Female_02 (unarmed_block 1, club2_block 1, melee_block 1) | Her jacket's sleeve: one point just past the line from which the check counts, 3.7 cm short of the nearest point the game keeps clear (0.5 to 0.8 cm) | The game keeps the arm clear from a little above the line: a trial to be registered |
| `after_throw` C1 | 2 (6) | Sports_Female_02, cap_MA17k (club2 2) | The same sleeve (0.83 cm); a forearm at his side (0.84), new, cause not known | The sleeve; one by one |
| `cover` F4 | 2 (2) | Male_Adult_10, Sports_Male_04 (unarmed 2) | One or two frames of a foot's quick step out of the fist guard count as planted | To be traced |
| `lower` C1 | 2 (1) | Medical_Male_02, Male_Adult_07 (rifle 2) | Arm wraps under a vest (1.3 cm) and at a cape (0.58) as the gun comes down | One trial for both |
| `everyday` C1 | 2 (3) | Construction_Male_05, Female_Adult_02 | An upper arm at rest in a shoulder cape (1.0 and 0.8 cm) | The capes' mends are out (`docs/qa/picks/cape7.txt`, `cape8.txt`); no form |
| `ready` C1 | 1 (5) | Sports_Female_02 (club2 1) | The same sleeve (0.54 cm) | The sleeve |

Closed whole: `strike` C1 (6, the blade's blow) and `aim` C1 (1). Eight of the 30 are the one point of the one woman's sleeve.

**Three questions about the measures** were put to the owner on 2026-12-26 ("apply best practice") and were decided in `docs/qa/motion_calibration.md` §15; batch 5 put them in (`docs/qa/batch5_rules.md`): whether a step's lifting off and
landing count as sliding in a state that lasts two or three seconds (about 330 cells here); whose limits judge the instants in which one
state goes over into the next (about 258: 156 of the head and the elbow, 102 of the women's feet after a throw); and the elbow in a punch (108 cells of the older states).

**The older states' fourteen new cells of batch 3** (that batch's verdict of 2026-12-27 against main's own, person by person):

- **Eight are the same movement met on other frames**: C1 `guard:unarmed` 3 (Construction_Male_05, cap_Military_Male_03n, Male_Adult_12),
  `strike:unarmed` 1 (rel_MA15s) and `strike:melee` 4 (cap_Military_Male_03n, Medical_Female_03, Medical_Male_02, Police_Male_06). In these
  three states every reading of the arms, the head, the hands and the stance's width was the same on all 79 people in the rehearsal and in
  main's verdict; contact alone is read on every few frames, and its first frame fell elsewhere. Construction_Male_05's contact was there
  before at the same depth (its largest 1.42 cm, now 1.46) and fell outside the 98 in 100. So the contacts are real and were always there.
- **Two are the reload** (`reload:pistol`: cap_Fire_Male_07n 0.93, Sports_Female_02 0.79) and **two the bare-handed parry**
  (`dodge:unarmed_block`: Medical_Female_03 0.58, Sports_Female_02 0.51): each is read on one frame more than before; whether the contact is
  new or newly met is not known.
- **Two are everyday**, by the garments' shares made whole (N), which moved a little cloth on everybody: `turn` (Female_Adult_08, 0.46 to
  0.59 cm) and `after:yawn_b` (Sports_Female_02, 0.49 to 0.51), against 26 everyday cells that N closed.
- The men's new rise, which had opened three in the rehearsal, opens none: one of the state's four cells of before is left.
