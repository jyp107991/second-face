# Gate batch 4: what each part has to do to land

Written on 2026-12-26, before anything of it was run in Unity. The batch is measured once, over the whole cast, on batch 3's tree with every part in,
and read part by part against batch 3's verdict. The parts act on different cells; where two could, the measure decides (F and K cells of the fifteen
women are the shoes', G cells the garments').

| Part | What it changes | It lands if |
|---|---|---|
| S | fifteen women's high heels made flat work shoes (their `_slim.bytes`) | on those women no F1, F2, F3w, F4, K1 or Kb cell opens in any state |
| G | garments about the neck cut by smooth lines; an earpiece drawn into one man's neck | no G1, G2, A4 or C1 cell opens on anybody in any state |
| H | a man holds the two-handed club, while his captured cut plays, as the captured man did: palms 17.6 cm apart (CMU 02_07: 16.9 to 17.8 all through the cut) instead of 9 | of the men's C1 cells failing in `strike2:club2` in batch 3's verdict at least 20 in 26 close (the same share if there are more or fewer), and none opens for a man in `strike2:club2` or `ready:club2` |
| L | the long gun's lowering is left once the gun is down (0.55 of the take, the feet still since 0.3) instead of at 0.92; a reload and hands up begin 0.8 s sooner | at least 4 in 7 of the C1 cells failing in `reload:rifle` close, C1 fails less often in `lower:rifle`, and no cell opens in either or in the ready after them |
| F | a held foot stands on its ground by its whole sole's skin as it is drawn, its hanging toes laid with it (`Fighter.Stand`) | at least 10 in 14 of the women's F4 cells failing in `crouch:rifle` close, and no F1, F2, F4, K1 or Kb cell opens for anybody in any state (the fifteen women of S aside: theirs are read on the feet of S alone, so F is judged on the other 64 where a cell of theirs opens) |

- A part that misses its line comes out, and the batch is measured again without it. H has been tried once before with the hands apart in the blow alone
  (14 of 26, line 20: out); this is its last trial. Its reason is the capture, not the count.
- F was tried in pick 12 with the sole read by three marks on the foot's bones: it closed 2 and put 14 of 59 people's feet 1.6 to 3.1 cm into the floor. The skin says where
  the sole is; that is the whole difference, and this is its last trial.
- H moves the club in the main hand, so WG1 (the main hand on its grip) is read where the hand is meant to hold, that far up the haft; the limit
  (and WG2's for the off hand) is as it was.
- The batch as a whole then goes by the waiver policy (CLAUDE.md) like any other.

Added on 2026-12-26, before the batch was run: **V, a blow is struck at its target's line** (`Core/Combat/BlowTurns.cs`, one line of `Battle.Face`). No measure of the gate reads it, for the gate plays
its blows at nobody; the batch's verdict must be the same with it. It is judged by `StepInPlayTests.AtTheBeatTheBlowReachesTheBody`: every blow's point within 8 degrees of the line to its target at the beat
(the man's thrust was 37 off, the woman's thrust and cross 24), and no blow farther from the skin than before.

Added on 2026-12-26, before the batch was run: **B, the thumb of a fist** (`Hand.ThumbOver`, `CombatMotion.Fist`). Every fist in the game had its thumb out: its root was turned by 25 degrees and
nothing folded. It lies over the first two fingers now. It is judged by `FistTests` (its end 0.6 to 3 cm from the middle finger's middle bone on all people, both hands) and by its pictures; and it opens
no cell in the batch's verdict (the hand is part of C1). A miss of either: out.
