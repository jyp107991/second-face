# The fight's states the gate reads since batch 3

`cover`, `cover_up`, `throw_more`, `after_throw` and `lower` were always played by the game and never read by the gate. This is what they
fail by the batch's verdict of 2026-12-27 (run 52027502648 on e36d3933: 79 people, 25 women and 54 men, 71,961 cells, 1,365 failing):
**796 cells** of these states, and 569 of the cells the verdict before had, where it had 961 (406 closed, 14 opened); everyday 189, where it
had 213. (The rehearsal of 2026-12-26, run 51910150996, had 853 and 620; what came since is the long gun's way by depth, the crouched hold
of the club, the crouched forearm over the thigh and the garments' shares.) Not one of the 796 is new in the game.

| What | Cells | Who | Cause | What mends it |
|---|---|---|---|---|
| `after_throw` F4 | 120 | 25 women, 52 men (melee all of them; bare hands women) | Each foot takes one real step back into the stance within the 2.5 s; a step's own first and last frames count as sliding (4 frames of 150 are over the line of 2 %) | The question about step frames, below; women's feet: J, feet pick 6 |
| `cover` F4 | 118 | 21 women, 41 men | The step into the crouch, as above; the women's feet are set down where they will not stay | Feet pick 5 (K), batch 4; then the same question |
| `throw_more` H3 | 104 | 25 women, 54 men | The first frames of the throw are still the guard, whose head is tilted as a guard's may be; the throw's limit judges them | The question about the instants between two states |
| `after_throw` F3w | 102 | 25 women | The throw's last footing, judged by the stance's limit. Read frame by frame on three women with every weapon (2026-12-26): the feet are 15 to 20 cm apart as the throw ends (its own limit allows 13.2, and it passes), stay so for the first 0.05 to 0.4 s, and the first step takes them to 30 to 60 cm, where they stand for the rest. 3 to 25 frames of 150 are under 21.2; 3 are enough to fail | The question about the instants between two states (below). Without it, only a throw that ends on wider feet |
| `cover_up` F4 | 91 | 25 women | As `cover` F4, on the way up | as there |
| `cover_up` C1 | 79 | 15 women, 51 men (66 with the two-handed club) | Left upper arm in the trunk as one rises with the club: the hold hangs from the main shoulder alone, and a man turning as he rises has his other shoulder up to 13 cm over it, so the off hand is drawn down along his side (read from club pick 1's frames, 36 men) | Club pick 3: the upright hold (UT), batch 4 |
| `lower` C1 | 69 | 14 women, 54 men (68 with the long gun) | The left arm goes through the trunk as the gun is let down | Mend L, batch 4 |
| `cover` C1 | 29 | 8 women, 10 men (17 with the club) | Of the 69 of the rehearsal the men's crouched hold of the club (club pick 1, in this batch) closed most; what is left is the women's one hold for standing and crouching, and ten men past it by less | With the women's crouched hold, not begun |
| `cover_up` A2 | 52 | 52 men, bare hands | The last half second is the guard already, its elbow (142.3, allowed there) judged by the rise's provisional 140.7 | The question about the instants between two states |
| `after_throw` C1 | 15 | 5 women, 8 men | Most are the same person's own ready or guard stance, held after the throw, at the same depth as there (club 5, rifle 3, bare hands 6). Two are not: Construction_Male_03 with the pistol, Male_Adult_04 bare-handed | The stances' own mends (the club's hold, the rifle, the guard); the last of the three with his sleeve, below |
| `throw_more` F2 | 14 | 5 women | Heel 7.2 to 7.8 cm over the ball against 7.1, as in `throw` | With the throw's own three cells |
| `throw_more` C1 | 1 | 1 man | cap_Fire_Male_07n with the pistol (0.53). The five of cap_Police_Male_04n are gone: his vest's points now move with all the bones they lie on (N) | His arm's way through the throw |
| `cover` Kb | 2 | 1 woman | Knee folded to 148.4 against 148 | With `crouch` Kb |

**Answered 2026-12-26** (the owner: "apply best practice"): all three are decided on real people and published practice, in a batch of their own after this one (wip/measure-steps;
`docs/PEOPLE_MOTION.md` §4, `docs/qa/motion_calibration.md` §15). This batch is judged by the measures as they were. As they stood:

**Three questions about the measures are the owner's**, and nothing is changed until they are answered: whether a step's lifting off and
landing count as sliding in a state that lasts two or three seconds (about 330 cells here); whose limits judge the instants in which one
state goes over into the next (about 258: 156 of the head and the elbow, 102 of the women's feet after a throw); and the elbow in a punch (108 cells of the older states).

**The older states' fourteen new cells** (the batch's verdict of 2026-12-27 against main's own, person by person):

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
