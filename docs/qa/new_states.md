# The fight's states the gate reads since batch 3

`cover`, `cover_up`, `throw_more`, `after_throw` and `lower` were always played by the game and never read by the gate before batch 3. This is
everything that fails by batch 6's verdict of 2026-12-28 (run 52198957617 on 1a760030: 79 people, 25 women and 54 men, 71,961 cells, 104 failing where batch 5
had 478): **28 cells** of these states (233 before), 73 of the fight's older states (238 before) and 3 everyday (7).

| What | Cells (batch 5) | Who | Cause | What mends it |
|---|---|---|---|---|
| `strike2` C1 | 58 (54) | 9 women, 49 men (club2 58) | Once the blow is spent the off arm reaches straight across the chest (0.98 of its length and more), with no elbow left to clear it; nothing tried on the arm, the chest or the grip alone closes it (`docs/qa/picks/clubcut1.txt`) | The body goes back to the guard as the club lands (club pick 12, on trial) |
| `cover_up` C1 | 14 (34) | 7 women, 7 men (club2 14) | The two-handed club on the way up: women's off arm in a burst 0.4 to 0.8 s after the word, seven men's over the second half of the way (`docs/qa/picks/club9.txt`); with other weapons a forearm, small | An elbow that holds still until the skin itself is near, and a hold 6 cm higher (club pick 11, on trial) |
| `after_throw` C1 | 6 (9) | 5 women, 1 man (club2 6) | The same person's own ready, held after the throw | as `ready` |
| `strike` C1 | 6 (4) | 2 women, 4 men (melee 6) | An upper arm brushes a vest, a cape or a gaiter at one or two instants of a blade's blow, 1.6 to 3.3 cm where the cap is 1.5 (on two women the striking arm's, as it crosses the chest) | The arms' way in that blow, a trial of its own |
| `cover` C1 | 5 (17) | 4 women, 1 man (club2 5) | The two-handed club in the crouch: both arms over the thighs | as above |
| `ready` C1 | 5 (10) | 5 women (club2 5) | The two-handed club held close in front of a vest or a cape | as above |
| `everyday` C1 | 3 (6) | 1 woman, 2 men | An upper arm at rest in a shoulder cape (two), a hand or forearm in a belt (one, 0.56 cm where 0.5 may be) | The capes: picks 7 to 10 are out, pick 11 (the arm told of the cape's true edge) on trial since 2026-12-28; the belt's closes with the cloth of batches 7 and 8; batch 9's whole belts opened 13 on another man: his wraps' end is on trial (`edge3.txt`) |
| `dodge` C1 | 3 (0) | Sports_Female_02, cap_Fire_Male_07n (unarmed_block 1, club2_block 1, melee_block 1) | An arm at a vest and a sleeve at its own jacket, in one of 16 readings of the step back (0.5 to 0.8 cm) | Small contacts, one by one |
| `cover` F4 | 2 (3) | Male_Adult_10, Sports_Male_04 (unarmed 2) | The mean slide of the feet, 3.8 and 3.9 cm/s where 3 may be: one or two frames of a foot's quick step out of the fist guard count among some 240 | To be traced |
| `lower` C1 | 1 (69) | Medical_Male_02 (rifle 1) | Wraps under a vest touch as the gun comes down (1.3 cm) | One by one |
| `aim` C1 | 1 (1) | Medical_Male_02 (rifle_burst 1) | Wraps against the body during the burst (0.6 cm) | Found 2026-12-28 (`docs/qa/picks/kickrec1.txt` on wip/pick-kick2): the kick itself, mostly the shoulder's own turn on the chest; a kick taken by the whole body, as real shooters take it, is on trial (`kick2.txt`) |

Closed whole by batch 6: `ready` FY1 (79), `ready` FY2 (79), `after_throw` F3w (50), `cover_up` F4 (44), `aim` A1 (3), `reload` C1 (3), `hit` C1 (3), `cover` F3w (3), `cover` Kb (2), `throw_more` C1 (2), `crouch` Kb (1), `rise` C1 (1), `everyday` A4 (1).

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
