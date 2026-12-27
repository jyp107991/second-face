# The fight's states the gate reads since batch 3

`cover`, `cover_up`, `throw_more`, `after_throw` and `lower` were always played by the game and never read by the gate before batch 3. This is
what they fail by batch 4's verdict of 2026-12-27 (run 52066936689 on 01c7b233: 79 people, 25 women and 54 men, 71,961 cells, 876 failing):
**629 cells** of these states (796 before), and 247 of the cells the gate had always judged (569 before); everyday 7, where it had 189.

| What | Cells (batch 3) | Who | Cause | What mends it |
|---|---|---|---|---|
| `after_throw` F4 | 156 (120) | 25 women, 50 men (a blade 73, bare hands 73, the women also with the pistol and the club) | Each foot takes one real step back into the stance within the 2.5 s; a step's own first and last frames count as sliding. The men's new guard makes the bare-handed step longer | N and the step's edges, both in the measure batch, next |
| `cover_up` F4 | 141 (91) | 25 women, 54 men (bare hands, by the new guard) | As above, on the way up | The step's edges |
| `after_throw` F3w | 80 (102) | 25 women | The throw's last footing, 15 to 20 cm apart as it ends, judged by the stance's limit until the first step takes the feet out | In part the frames between two moves (measure batch); a record of where the feet land is being made (`docs/qa/picks/after1.txt` on `wip/after-throw`) |
| `lower` C1 | 69 (69) | 14 women, 54 men (68 with the long gun) | The game lets go of the aim as the lowering begins, so both arms are the recording's, which goes through this trunk (V97) | Lower pick 2's R: the gun carried down in both hands, being measured |
| `cover` F4 | 66 (118) | 9 women, 48 men (bare hands, by the new guard) | A step's edges, as above | The step's edges |
| `throw_more` H3 | 50 (104) | 25 women | The first frames of the throw are still the guard, whose head is tilted as a guard's may be; the throw's limit judges them. The men's went with their new guard | The frames between two moves (measure batch) |
| `cover_up` C1 | 34 (79) | 14 women, 8 men (20 with the club) | The women's hold of the club from the main shoulder alone; small contacts of a forearm with other weapons | The women's club waits for a woman's own capture of the hold; the rest listed one by one next |
| `cover` C1 | 17 (29) | 7 women, 1 man | The women's one hold of the club for standing and crouching; forearms at a crouching thigh | as above |
| `after_throw` C1 | 9 (15) | 5 women, 4 men | The same person's own ready, held after the throw (club 6, rifle 3) | The stances' own mends |
| `cover` F3w | 3 (0) | 2 women | J: a foot that lands narrower than the least stance stands its quarter of a second there | Such a foot may step on at once |
| `throw_more` C1 | 2 (1) | 1 man | cap_Fire_Male_07n: his upper arm brushes his vest by a centimetre at one instant of every throw | His arm's way through the throw |
| `cover` Kb | 2 (2) | 1 woman | Knee folded to 148.0 against 148 | The frames between two moves (measure batch) |
| `cover_up` A2, `throw_more` F2 | 0 (52, 14) | | | Mended: the men's recorded punches with their guard; the women's flat shoes |

The older states' 247: the long gun's ready turned off its aim (FY1 and FY2, 79 people each: rifle pick 17, after the lowering), the second blow with the
club (C1 `strike2` 54, 49 of them men), `ready` C1 10, `strike` C1 4, `rise`, `hit`, `reload` C1 and `aim` A1 3 each, `aim` C1 and `crouch` Kb 1 each; everyday 7
(one woman, four men).

**Three questions about the measures** were put to the owner on 2026-12-26 ("apply best practice") and are decided in `docs/qa/motion_calibration.md` §15; batch 5 puts them in (`docs/qa/batch5_rules.md`): whether a step's lifting off and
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
