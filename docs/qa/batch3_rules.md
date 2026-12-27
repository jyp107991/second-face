# Gate batch 3: what the parts that came to it late have to do to land

Written on 2026-12-26, before its people were built again and before its verdict. The rehearsal of the landing (the verdict of an earlier tree of the batch, read by the ratchet's own code) showed that
the batch closes 356 cells and opens 15, and yet could not land: every one of them is a fight's, the everyday failures stood at 213 before and after, and a batch that needs a waiver has to bring those
down too. The mend of everyday contact was already built for batch 4. It comes here, with its lines as they were written there before anything of it was run (docs/qa/batch4_rules.md on wip/flat-shoes).

| Part | What it changes | It stays if |
|---|---|---|
| G | garments about the neck cut by smooth lines; the cape open on the arm's inner side and along the ribs (Female_Adult_15's everyday C1, 28 cells over all measures); an earpiece drawn into one man's neck | no G1, G2, A4 or C1 cell opens on anybody in any state |
| E | the arm rule reads a garment's edge on the trunk where it is: a body vertex the hem all but reaches (past the middle of the mesh's edge) counts as under it. It read the skin there, 1.2 to 3 cm inside a jacket's hem or a belt's edge | built in one with G, so read with it: no G1, G2, A1, A2, A4 or C1 cell opens on anybody in any state that G's cut does not explain; and at least 7 of the 13 everyday C1 cells Male_Adult_04 kept in cloth pick 1 close (read in the batch's verdict; cloth pick 2, which was to read it, waits for batch 4). If not, E comes out alone (one line, `covers`) |
| B | a man crouched with the two-handed club holds it higher and further out, at the long gun's crouched grip, and goes over to his standing hold as his hips rise (`CombatMotion.ClubCrouchedM`) | its trial's rules held over the whole cast (club pick 1: 40 of 49 close in `cover:club2`, none opens); club pick 2's forms with a longer rise came to 30 of 47 and 19 of 47 in `cover_up:club2` with 60 of 79 people read, and needed three in four: neither can reach it any more, so B goes in as it is |

- "Opens" is against the verdict of the batch's rehearsal (run 51910150996), whose tree is this one without the long gun's way by depth (rifle pick 14) and these three parts; a cell the way by depth opened
  in its own trial is that part's.
- What the new build changes offline, over all 79 people (the share of a garment's edge that stands more than half a centimetre off the body the arm rule counts): belts 8.0 to 3.0 %, shin wraps 10.9 to
  0.2 %, straps 6.2 to 2.8 %, vests 3.8 to 2.2 %, neck wraps 4.2 to 2.5 %, trousers 1.9 to 0.9 %, jackets 2.1 to 2.0 %, capes 3.7 to 4.0 % (measured on batch 4's build, which has the same cut).
- A part that misses its line comes out, and the batch is measured again without it. The batch as a whole then goes by the waiver policy (CLAUDE.md) like any other.

Added on 2026-12-26, before the batch's people were built again: **cloth pick 3** (`docs/qa/picks/cloth3.txt`): nothing of the clothes is given to an arm at rest (C0, `ArmClearance.GiveMost` 0), four bodies'
sleeves and gear drawn in (S4), and every garment point's shares of its bones made whole (N). Its rules are in that file and are read in this batch's verdict; if one fails C0 and S4 come out, and N stays: it is
a fault mended. G and E go in only together with C0: E without it had already failed its line above (the everyday cells it was to close are held open by the half of the clothes that was given), and is read with it.

Added on 2026-12-26, before any run of it on these people: **crouch pick 6** (`docs/qa/picks/crouch6.txt`), a held gun arm that finds no way clear takes the one least in the body itself (R). Its rules are read in its own
trial on this batch's people, over all 79; the batch's verdict is run with it in at the same time, and is void if it falls.
Read on 2026-12-26 at 18:10Z: it fell (rules 1 and 2). R is out of the batch and the run 51983730816 is no verdict, a rehearsal only. The one crouched cell still past its limit waits for crouch pick 7.

Added on 2026-12-26 at 18:45Z, before any run of it on the whole cast: **crouch pick 7** (`docs/qa/picks/crouch7.txt`), a crouched held arm keeps the same 9 mm over the top of a thigh as everywhere else on the body (T). Its rules are read in its own
four parts beside this batch's verdict; if T falls there, the verdict is void.

Read on 2026-12-26 at 22:30Z: **cloth pick 3 fell by its rule 3** on the batch's second rehearsal (five men's arms hang 2.7 to 5.1 degrees further out at ease, 2.5 allowed). C0 and S4 are out, and G and E with them, as written above. In the batch from
here: what the rehearsal of run 51910150996 had, the long gun's way by depth (rifle pick 14), B, T (crouch pick 7) and N. The verdict running on the tree with all of it (51992488879) lands nothing. The people are built again and a new verdict is run.
What it has to do is the waiver policy's: the failing cells fall overall and at rest (N alone took the everyday cells from 209 to 185 on these bodies), and C1 in combat:crouch is back at none (T; its waiver is due).

Found with it: that rehearsal was stopped by its test's own limit of four hours with nine people to go, and still wrote a verdict that called itself the whole cast's, for a part cut off before it measured anything counted as measured. No verdict that was
ever committed is touched (main's counts 55,845 cells, the sum of its eight parts). Such a part is measured again now, and the whole cast is measured in parts side by side (docs/PEOPLE_MOTION.md §1.9).

Found on 2026-12-26, before the verdict: the build that made the clothes again had also measured everybody's sides and soles again (`_flank.bytes`, the prefabs), which nothing in this batch asks for. Today's code does not give the committed
sides back, and why is not known (docs/qa/v1.md V91); of the 2.7 to 5.1 degrees by which five men's arms hung further out in the rehearsal, the greater part came from that and at most 1.7 from the clothes' rule. For 28 people the
build also takes another point of a flat sole for the ball of the foot. The batch keeps everybody's sides and prefabs as committed; the build measures only a person who has none, or who is named to it (`PEOPLE_FLANKS`). The app and
main's verdict were never touched by it. Cloth pick 3 stays out all the same, by its rule as written: the clothes' rule has a trial of its own on the bodies as committed (cloth pick 4).
