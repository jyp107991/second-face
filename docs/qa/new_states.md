# The fight's states the gate reads since batch 3

`cover`, `cover_up`, `throw_more`, `after_throw` and `lower` were always played by the game and never read by the gate before batch 3. This is
everything that fails by the verdict of batch 9, 2026-12-28 (run 52383223100 on 32544fe8: 79 people, 25 women and 54 men, 71,961 cells, 15 failing where batch 6
had 104): **8 cells** of these states (28 before), 5 of the fight's older states (73) and 2 everyday (3).

| What | Cells (batch 6) | Who | Cause | What mends it |
|---|---|---|---|---|
| `after_throw` C1 | 3 (6) | Business_Male_05, cap_MA17k, rel_MA21pk (club2 3) | 0.84 cm each: an arm that holds a club is kept clear by a stiff turn of its points, which are not where its skin then lies (`docs/qa/picks/turn3.txt`) | Turn pick 3, on trial |
| `rise` C1 | 3 (0) | Medical_Female_02 2.36, Sports_Female_02 2.64, cap_Military_Male_02n 1.68 cm in one frame of 47 (the cap is 1.5) | The trunk goes over an arm on the way up from a fall (V85); about 1 fall in 40, so a matter of the fall | Get-up pick 10, on trial |
| `lower` C1 | 2 (1) | Medical_Male_02 1.49, Male_Adult_07 0.575 (rifle 2) | The body begins to turn while the gun still lies level at the shoulder, and the off arm has no clear way past the trunk (`docs/qa/picks/lower8.txt`) | Lower pick 8: holds, closes both |
| `aim` C1 | 2 (1) | Medical_Male_02 1.58, rel_MA15s 0.535 (rifle_burst 2) | The kick pitches the chest onto the arm (`docs/qa/picks/kickrec1.txt`) | Kick pick 2, on trial |
| `cover` F4 | 2 (2) | Male_Adult_10 3.89, Sports_Male_04 3.80 cm/s where 3 may be (unarmed 2) | As they crouch from the fist guard the take turns the standing foot, tilted onto an edge, by 7 to 40 degrees a second (`docs/qa/picks/feet28.txt`) | Feet pick 28: holds, closes both |
| `cover` C1 | 1 (5) | Construction_Male_03 0.56 (club2 1) | As `after_throw` | Turn pick 3, on trial |
| `everyday` C1 | 2 (3) | Construction_Male_05 1.06, Female_Adult_02 0.77 (idle1) | An upper arm at rest in a shoulder cape | Cape pick 11, on trial |

Closed whole since batch 6: `strike` (67), `cover_up` (14), `ready` (5). Two batches (7 and 8) were joined into this one and never landed by themselves; by their joined verdict 30 failed.
Of those 22 are closed here and 8 are left; 7 opened: the three getting up, two after a throw (Business_Male_05, rel_MA21pk) and the two bursts. All but the getting up had been foreseen in
`docs/qa/batch9_rules.md`.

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
