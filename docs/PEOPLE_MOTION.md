# Humans that look and move like humans — the motion and posture gate (binding)

The owner's rule (the upgrade directive, 2026-10-27): **"humans that look and move like humans"**. On 2026-11-05 the owner
sent a capture of a conversation that broke it: arms held out from the body with the elbows bent, feet on tiptoe and off
the ground, the head turned hard on the neck, the shoulders raised. That pose had been passed, so the owner asked
"why can you not obey this rule? codify it in a more entrenched and detailed way". This document is that codification.
It is binding. It sits beside the face and skin gate (`docs/PEOPLE_QA.md`) and is as strict.

## 0. Why the rule failed (so the gate closes each hole)

| What went wrong | The rule that now closes it |
|---|---|
| The check measured **one** angle (the upper arm from vertical) on two people in a **bare** idle, with the systems that change the pose switched off (gaze, foot planting, hand pose, gestures, arm clearance) | §1.1 game conditions only; §2 every measure, not one |
| The forearm, hands, feet, head and shoulders were **not measured at all** | §2 table: arms, hands, shoulders, head, feet, contact, clipping |
| Captures were reviewed from a **hip-height studio camera**, never from the game's own cameras | §1.4 review at the game's cameras |
| A wrong pose was **explained away** ("a gesture", "the clip") and passed | §1.5 no excuses |
| Nothing measured **motion** (sliding feet, a body spun on the spot, strides that do not match the speed) | §2.3, §2.4 motion measures |
| The person reviewing was also the one who built it, with nothing written down | §1.6 written review, item by item |
| **Second failure (2026-11-06):** with this gate written and red (972 measures past their limits), images of people were still sent to the owner, and new garments were shown that made people look padded and rubbery | §1.8 the lock: nothing with people in it reaches the owner while the gate is red, enforced by `npm run check` and CI, not by intention |
| **Third failure (2026-11-06):** the gate stayed red while other work went on; walking was reported as passing "but for the sneak" when every walk had failed every run (planted soles sliding about 55 cm/s, swinging feet through the floor); a change that made the arms worse (931 → 1100 failures) was committed; the gate had never once been green | §1.9: a verdict counts only for the code it measured (hashed), green only over the whole cast, and no commit makes any measure worse; every report starts with the gate's state |
| Clothes were not measured at all: shells 2-4 cm off the body (a real jacket stands ~1-1.6 cm off), smooth, no seams | §2.6 garments (G1-G4) and checklist item 10 |
| The rule lived only in prose, so it could be talked past | §1.8: a machine check that fails the build |

## 1. The procedure (every build that reaches the owner; every change to people, animation, IK or cameras)

1. **Game conditions only.** People are made by the game's own code path (`PeopleService.Make` for residents,
   `PlayerBody.Base` for the player), with every runtime component the game adds switched on (`Ambient`, `FootPlant`,
   `Gaze`, `ArmClearance`, `HandPose`), the game's controller (`Locomotion.controller`), the game's speeds
   (`Townsfolk.WalkSpeed`, `Walker.WalkSpeed`/`JogSpeed`, `Stealth.SneakSpeed`) and the game's conversation behaviour
   (turning to face, `Walkabout.Face`). The player's body has no `Ambient` in the game, so it is not given one: it
   neither idles by a hash nor gestures. Two settings differ from play and change no pose: every body animates even
   unseen (`AlwaysAnimate`, so every frame is measured), and the random gestures wait (the gate plays each in turn).
   A bare rig, a single clip, a component turned off "to isolate it", or a
   pose set by hand never counts as a pass.
2. **Every state, every frame.** The gate (`Tests/PlayMode/HumanMotionGateTests.cs`) plays each state below and
   measures every rendered frame (the mesh-based measures at 6 Hz or more):
   - standing: each of the four idles, on flat ground and on a 10° slope;
   - looking: a partner's head at 0°, 45°, 90° and 135° off the person's front (the gaze alone, then as the game
     turns them to face);
   - each gesture: talk, talk_b, argue, drink, wave, stretch, yawn, yawn_b, and the 0.6 s after it ends;
   - turning to face someone behind (the conversation turn);
   - walking and jogging at the game's speeds, straight and on a 3 m radius; starting and stopping; sneaking;
   - the conversation pose: two people at the game's talking distance, facing as the game faces them;
   - fighting (§2.7): each weapon's ready stance; a long gun's and a pistol's aim, a shot, a burst, the reload; blows by
     weapon and sex, a block; down into cover and the crouch held; a throw; a crit's stagger; a long gun carried over a
     walk; hands up; a fall and the get-up, each made by the game's own fight view (`CombatViews.ForBody`).
3. **People.** The quick set in every CI run: women and men; slim, broad and heavy; young and old; the player's body.
   The full set (`Category("Heavy")`, before every build to the owner): every Rocketbox person in the catalogue and
   both player bodies.
4. **Review at the game's own cameras.** The gate writes captures from the game camera at its default (pitch 50°,
   20 m) and its closest zoom (8 m), from the conversation view, and from human height (front and side) for detail.
   Reviewing only the human-height views is not a review.
5. **No excuses.** None of these is a pass: "it is a gesture", "it is the clip's own pose", "it is only for a moment",
   "it reads fine at game distance", "the mocap actor did it", "it is within the clip", "a later pass will fix it". A
   pose or movement that looks wrong in review is a finding even if every number passes: it gets a measure added
   here (§4), then a fix.
6. **Written review, item by item.** For each capture the review names every item of §3, says what is seen, and
   compares it with a reference photograph of real people doing the same thing (standing in talk, walking, turning).
   The review goes into the build's QA report (`docs/qa/<build>.md`) before anything reaches the owner.
7. **Severity.** A measure past its limit, or an item of §3 failed, is **S2** (the owner's rule broken, CLAUDE.md §2):
   no build reaches the owner with it open.
8. **The lock (2026-11-06).** While the gate is red, **nothing with a person in it goes to the owner**: no image, no
   capture, no build, no "evidence" sheet; progress is reported in words, with the failing measures listed by name and
   number. The gate writes its verdict to `docs/qa/gates/motion_gate.json` (committed). `tools/qa/people_gate.mjs`, run by
   `npm run check` and by CI, fails when an image of people is added or changed under `docs/evidence/` while that verdict
   is red (red-gate working captures live only under a `_red/` folder and are never sent), and when an evidence folder
   of people has no `REVIEW.md` answering every item of §3 for each of its images; the Android workflow's release job
   runs it with `--release`, so no playable build is published while the verdict is red. A red check is fixed by making
   the people pass, never by moving the images, loosening a limit or skipping the check.
9. **A verdict is only as good as what it measured (2026-11-06).** The gate stamps its verdict with two hashes
   (`docs/qa/gates/motion_gate_inputs.json`): of everything that decides how people look and move (their code, the
   built bodies and layers, the clips and the controller) and of its own measures and limits. A verdict whose hashes
   are not the tree's is **stale and counts as red**: any change to the people is measured again before anything is
   said about them. The gate runs its frames at a fixed 1/60 s of game time (a phone's frame; `Time.captureDeltaTime`),
   whatever the machine takes to draw them, so the same code measures the same run after run and a comparison of
   verdicts compares the people, not the test machine's load (its frames had run 4-131 ms). Its waits and the probe's
   mesh samples count frames, never compare `Time.time` (a float whose size depends on how long the editor took to
   start: a wait by it ended a frame sooner or later from run to run, and the same code's whole-cast verdicts came out
   1073 and 1085, 174 lines apart, 2026-11-07); a check of the gate itself is two runs of the same code, line for line
   the same. **The deterministic regime (2026-12-20; `GateClock`).** In a gate launch (the command line's `-testFilter`
   names the gate's own entries and nothing else) the clock runs at 1/60 s from play mode's first frame, the gate hands
   over at frame 60 and in the physics phase that is class 0 at its first measured frame, and its ground is synced into
   physics as it is built: the same tree gives the same cells, run after run. Only a run in that regime writes a verdict
   (the quick set's or the whole cast's). Run anywhere else (CI's run of every test, a whole suite, the editor's test
   window, after another test in its launch) the gate measures and judges as ever, so it passes or fails on the people
   alone, says in a warning that it is outside the regime, and writes no verdict (its whole-cast chunks carry a stamp of
   their own and never assemble into one); no other test and no Play in the editor ever runs on the gate's clock.
   **The whole cast in parts (2026-12-26).** One launch over all 79 takes 3 h 17 min to over 4 h, by the machine, and one
   was cut off by its own time limit with nine people to go. So the cast's eight parts (ten people each, in the
   catalogue's order, as before) are measured side by side, each in a launch of its own on the gate's clock
   (`EveryPersonPart1`-`8`), and the whole run puts their results together and writes the one verdict (Android's
   workflow, `land: cast`). A part counts only under the hash of the very tree the verdict is of, and only if it was
   measured to its end: one with nothing measured is measured again. Each part of a tree is measured once: it is run again
   only when it did not finish, never for its numbers.
   **Green means the whole cast** (`EveryPersonStandsAndMovesLikePeople`, every body of the
   catalogue, one verdict): the quick ten are a working check and never count as green. **The waiver policy** (owner,
   2026-11-18, replacing "no commit makes people worse"; CLAUDE.md §2): integrate often and never hold a large batch
   uncommitted. A batch commits on a whole-cast verdict of its own tree when (1) its failing cells fall, overall and
   within the everyday states (a total already at nought may stay there; with no key worse the totals cannot rise);
   (2) every key worse than the verdict it replaces (the same set) is listed in `docs/qa/gates/motion_waivers.json`:
   key, `before` (its pre-waiver count), `after` (no less than its count now), `cause` (or "unknown"), `fix` (the item that
   brings it back) and `since` (the date of the verdict it was waived on). An unlisted worse key fails `npm run check` and
   CI. (3) A waived key ratchets from its new value (a rise past `after` fails) and must be back at or below `before`
   within two batches: still above it two verdicts after `since`, it blocks the batch. (4) Tests, the build and CI stay
   green. Since 2026-11-18 the comparison holds when the gate's own
   code changed too (a change of the measures' code is no exemption: only a measure made stricter, named in the inputs'
   `remeasured` with its why, is left out until a verdict on the new code is committed, and wipes no debt: the verdict carries
   its reading before (`oldReadings`), on which no key may be worse and on which the open waivers of its keys stay due; one at
   or below its `before` there is discharged in its row, its new count its baseline: `tools/qa/gate_ratchet.mjs` rule 4, main's
   ruling of 2026-12-22); a set the verdict before did not
   measure at all is not compared. **A fight's state set introduced after a baseline is compared on the set its states
   were measured under there** (the inputs' `aliases`: each measure's failing cells of the new set summed into the
   baseline set's): introduced with combat set v4, whose two-handed blows went to `strike2` and whose slips and ducks to
   `dodge`, each to the limits of real actors of that action (§2.7; `docs/qa/motion_calibration.md` §8). The gate measures
   each person's fight records under the set of the state the table plays for them; both sets were measured under `strike`
   in the baseline (the blows as the strike action, every miss as its block), so both fold into `strike`. A set is aliased only to the one its states were measured under, never to hide a regression. The fold, the
   comparison and the waivers' judgement are `tools/qa/gate_ratchet.mjs` (`judge`), which `npm run check` runs through `people_gate.mjs`; `tests/people_gate_ratchet.test.ts`
   pins them on the inputs' own table (a merged key made worse fails though neither of its sets alone is). Files are added to the inputs
   when they start to decide how people look or move, and never taken out to make a verdict fresh. **Every report
   to the owner starts with the gate's state** as `npm run people-gate` prints it (green, or red with the failing
   measures and their counts, or stale), and never calls people work done while it is not green.

## 2. The measures and their limits

The limit applies to the 98th percentile of a state's frames (2 % may stray, e.g. a blend); the hard cap applies to
every frame. Angles are degrees, distances centimetres. "Down" and "horizon" are the world's.

### 2.1 Standing (any idle, flat and sloped ground, the looking states)

| Id | Measure | How it is measured | Limit (p98) | Hard cap | Basis in real people |
|---|---|---|---|---|---|
| A1 | Upper arm hang | angle of shoulder→elbow from down | ≤ 20 | 28 | relaxed standing: shoulders neutral, arms resting at the side [1] |
| A2 | Elbow bend | angle between upper arm and forearm | 5–35 | 0–50 | neutral standing elbow flexion: median 15.5°, IQR 13–18° [1] |
| A3 | Forearm hang | angle of elbow→wrist from down | ≤ 30 | 40 | follows A1 + A2 and the elbow's carrying angle: with the elbow straight the forearm turns out from the upper arm's line, 15 ± 5° in women and 11 ± 4° in men [15] (a Humanoid elbow is a hinge, so retargeted clips lose it and the game restores it: `ArmClearance`) |
| A4 | Hand at the thigh | gap from the hand's skin to the nearest thigh or hip skin (baked mesh, every vertex of the hand to the nearest point on the hips' and thighs' triangles: on a coarse thigh, vertices 6-7 cm apart, the gap to the nearest vertex read 6 cm for a hand resting 1.5 cm off the skin, 2026-11-08) | ≤ 6 | 10 | the arms hang with the palms towards the thighs [1] |
| A5 | Relaxed fingers | bend at the knuckle and the middle joint, index to little finger | 8–55 | 3–75 | a hand at rest is half-curled: never flat and spread, never a fist |
| A6 | Palms not forward | the angle between the palm's facing and the body's front (0 forward, 90 the thigh, 180 back) | ≥ 50 | ≥ 35 | relaxed arms hang and swing with the palms to the thighs or behind; a palm turned forward or up is a carry, not a rest |
| S1 | Shoulders down | the shoulder's raise above the avatar's neutral (Humanoid "Shoulder Down-Up") | ≤ 6 | 10 | relaxed shoulders; raised ones read as tension or cold |
| H1 | Head level | the face's forward from the horizon (+ up) | −15 to +8 | −25 to +12 | natural head position: the Frankfort plane 2° ± 4° from horizontal, extremes about ±11° [2][3]. Level is the head as the body was bound (ear to eye 15° over the horizontal, the middle of 78 bodies; people's means 4–18° [20]); by Unity's neutral pose, the zero until 2026-12-29, every head stood some 12° back and read as level |
| H2 | Head on the body | yaw of the face relative to the chest | ≤ 30 | 45 | the eyes take a gaze shift up to about 30° and the head joins only beyond about 25° [4][5]; a sustained look further round turns the body |
| H3 | Head upright | roll of the face from vertical | ≤ 10 | 15 | a level head; a tilt is an expression, not a rest pose |
| F1 | Soles on the ground | height of the sole where it bears weight: the lower of the heel's and the ball's lowest skin over the ground under each (baked mesh; since 2026-12-21 the lowest vertex of each part of the foot's skin, the parts fixed on the foot, and only on frames the foot is planted as calibrated, `measures.contacts`), for a foot with some of its sole down (a foot 3 cm up or more is stepping: F5). Since 2026-12-16 (the owner: a raised heel over a planted ball is a planted foot) the lower end only; until then both ends, so a raised heel read as a floating foot. A raised heel is F2's; on raised toes the heel is read | −1.5 to +2.5 | −3 to +4 | standing feet bear weight: no floating, no sinking |
| F2 | Heels down | heel height minus ball height (as F1 reads them; planted frames only since 2026-12-21) | −2 to +2 | −4 to +4 | quiet standing is flat-footed (no tiptoe, no toes in the air) |
| F3 | Stance | heels' width across the body (F3w; since 2026-12-21 across the pelvis's front averaged over 3 s, as calibrated, not the root's); one foot ahead of the other (F3a); each foot's turn out from the body's front (F3s) | 8–32; ≤ 12; ≤ 25 | 5–40; 20; 35 | preferred quiet stance: 17 cm between heel centres, 14° between the feet [6]; self-selected widths 16–18 ± 4–5 cm [7][8]; F3a tightened from ≤ 28 (cap 35) on 2026-11-17: real quiet standing staggers ≤ 6.9 cm at p98 in every one of 14 captured segments (median 2.5) [17] |
| F4 | Standing still | a foot bearing weight, at the point that bears it: the ball while it is the foot's lower end (flat, under a raised heel, or pivoting on it), else the heel (raised toes: heel-only contact); the point within 2 cm of the lowest it has been in that state (the whole state: a foot still in the air, mid-step, when the state begins is not bearing weight, 2026-11-07): that point's horizontal speed (heel and ball sole points rigid on the foot bone until 2026-12-21; since then the lowest vertex of each part of the foot's skin, posed from the bones every frame as the renderer poses it (F1 reads the same parts on the baked mesh), and that vertex's level move since the frame before: its move about the renderer plus the renderer's own move); since 2026-12-21 only on frames the foot is planted as calibrated (`measures.contacts`): a swing's lift-off and landing at speed are not a slide. Since 2026-12-16 (the owner: "a raised heel over a planted ball, and a pivot on the ball, are a planted foot. The ball is checked for sliding, not the ankle"); until then the ankle's speed, so a pivot on a planted ball read as a 20-30 cm/s slide. A flat foot turning on its heel scrubs its ball and fails | mean ≤ 3 cm/s; frames > 10 cm/s ≤ 2 % | — | foot skate is counted above 10 cm/s at contact [9] |
| F5 | Feet down | the share of the standing time a foot is off the ground (a sole 3 cm up or more: a step) | mean ≤ 0.12 | — | quiet standing shifts weight and now and then steps; it does not keep a foot in the air |
| K1 | Standing on straight legs | the straighter knee's bend (the angle between thigh and shin) | ≤ 8 | 12 | in standing the knees are straight, neither bent nor locked back [16]; one leg may rest bent, never both: two bent knees are a crouch (the owner, 2026-11-09: "looks like he needs to urinate") |
| K2 | Straight knees over the feet | a straight leg's (bent under 10°) knee turned in from its hip-to-ankle line, seen from the front (+ in) | ≤ 6 | 10 | the kneecaps face forward over the feet [16]; knees falling in read as a collapse |
| K3 | Pelvis level | the line between the hip joints from the horizontal | ≤ 5 | 8 | in standing the pelvis is level [16]; a weight shift drops it a little, a hip hitched or dropped far is a pose |
| K4 | Hips over the feet | the pelvis's middle past the outer foot across the body (cm, + beyond) | ≤ 2 | 4 | a weight shift brings the hips over the standing foot, not past it: a hip thrown out is a pose (the owner, 2026-11-09) |
| K5 | A bent knee over its foot | a bent leg's (10° or more) knee, seen from above: where it points (from the middle of its hip and ankle) against whichever of the body's front and its foot's line is further in (+ in): so it may point anywhere between the two and 10° beyond (on a turned-out foot, K5 ≤ F3s + 10 measured on the foot's line) | ≤ 10 | 20 | a resting leg's knee bends the way its toes point [16]; a knee turned in across its foot reads as the owner's 'other knee turned in' (2026-11-09). Measured against the foot's own line (≤ 15, cap 25) until 2026-11-17: a real relaxed knee points ahead while the foot turns out 10–28°, so 8 of 13 real quiet-standing captures failed by their toe-out alone [17] |
| C1 | Nothing clips | depth of a hand, forearm or lower upper-arm vertex (the upper arm's third nearest the elbow, which hangs clear of the waist; higher, the arm rests on the side of the chest, a contact both soft tissues take) inside the torso, hip or thigh skin, measured as its distance to the drawn surface: the nearest point on the torso's, hips' and thighs' own triangles (since 2026-11-18; baked mesh: found behind the three nearest skin points' planes, and inside by ray parity, two of three level rays crossing the skin an odd number of times; the planes alone call a point beside the top of a shoulder or below a hem inside, and over-read the depth: see the note under this table) | ≤ 0.5 | 1.5 | the owner's rule: arms, hands and clothing never sink into a body (CLAUDE.md §2) |

**C1 reads what is drawn (the owner's Q7 and Q8, delegated 2026-12-22; the measure batch after LAND7).** The torso's and thighs'
surface is the drawn body as the build files it, by dominant skin weight (RBS6, `Editor/Build/RocketboxLayers.cs`: a vertex is
the body's when the torso or a thigh holds the most of its weight; a triangle when its three corners are), read from `BodySkin`
with an identity check against the build's own triangle count; before, the gate's nearest-bone split of the neutral pose filed
the skin under and behind the armpit as arm, so an arm sinking there read 0. Every worn layer's shell is a surface too (its torso
and thighs by the same rule on the shell's own weights), and a sleeve's or a wrap's points over a hand, forearm or the elbow's
third of an upper arm are arm points: before, C1 saw the bare body under the cloth. A point's depth is the deepest it lies under
any surface it is inside, found and confirmed as below. The reading before is kept beside it as `C1o` (the `_c1v.json` file's
`old_*` fields and the verdict's `oldReadings.C1`), and a measure batch shows it equal to the verdict before's, cell by cell.

**C1 reads the drawn surface (coordinator's decision, 2026-11-18).** Until then C1 was the least of the three nearest body
vertices' plane depths. On a convex hip whose vertices stand 4-7 cm apart a point under the chord between two vertices lies
behind both their planes, so the planes read a penetration the drawn surface does not have. Evidence (`C1ProbeTests`, chunk
0's people, the idles at 10 Hz; `docs/MOTION_ROOT_CAUSE.md` §7): at the gate's worst forearm vertex the planes read 0.53 cm
(Business_Male_02) and 0.71 cm (Business_Female_03); the same vertex is 0.13-0.15 and 0.05-0.12 cm inside the triangles as drawn;
the runtime's `BodySkin.Depth` reads 0.53 and 0.28-0.40 there. The limit stays at 0.5 cm and the runtime keeps its own reading.
**The runtime reads the same surface (2026-11-25).** The least of three planes also under-reads where the skin creases or turns:
forearms resting 0.8-1.2 cm into two men's hips were read 0.2 cm deep by a point on a facet turned 25-40°, under the arm
clearance's resting give. Against the hips and thighs (the band where resting forearms and hands hang) `BodySkin.Depth` reads
whether a point is inside and how deep from the robust implicit surface of its skin points (`BodySkin.Robust`: RIMLS, Öztireli et
al. 2009, each point's tangent plane weighted by its distance, its plane's residual and its normal's agreement; since 2026-11-26,
in place of the plain IMLS of Kolluri 2008, which blurred a belt pouch's corner, and of the nearest-three vote there); the chest
and waist above keep the vote and the least of three (read by the IMLS there too, seven men's everyday cells went 11 -> 38;
`docs/MOTION_ROOT_CAUSE.md` §10). The skin's filled points lie on the drawn triangles with the faces' own normals since 2026-11-26
(on the curved surface of their corners' normals they stood p50 0.6, p90 1.3 cm outside the drawn body; §12).
The depth is `MotionProbe.DrawnDepth` (exact point-to-triangle distance over the triangles the inside test counts), held by
`MotionProbeDepthTests` (known penetrations of 0, 0.3, 0.5, 1 and 2 cm under a convex patch with vertices 8 cm apart and under a
flat one, read within 0.05 cm). The planes' reading is still written beside every report (`<report>_c1v.json`, never judged)
so the cells the change moved are on record, both ways.

### 2.2 Gestures

During a gesture A1–A5 do not apply (the arms move by intent). These do: C1, F1, F2, F4 (gestures never slide the
feet), H1 within −25 to +15, H2, and S1 with a cap of 20 for stretch and yawn (`stretch`, `stretch_m`, `yawn`, `yawn_b`), 10 otherwise. Within 0.6 s after a
gesture ends every §2.1 limit applies again.

### 2.3 Turning to face someone

A person turns by stepping. F4 applies to the turn (a body spun on the spot over planted feet slides them and fails),
F1 and F2 apply to the planted foot, and at the end the chest faces the partner within 20°.

### 2.4 Walking, jogging, sneaking

| Id | Measure | How it is measured | Limit | Basis |
|---|---|---|---|---|
| W1 | No foot skate | a sole point (the heel's, the ball's) within 2.5 cm of the ground two samples running, while its foot bears weight (the foot's slowest sole point under 0.5 m/s, as W6; baked mesh, every frame, from the second frame of a state: the gate sets the person down at the start of each walk, a teleport, not a step): its horizontal speed | mean ≤ 8 cm/s; frames > 15 cm/s ≤ 5 % | foot-skate measures in motion research count sliding above 10 cm/s at contact heights of 2.5–10 cm [9][10]. Weight-bearing only since 2026-11-17: a swing passes 1.3–1.9 cm over the floor at 3–5 m/s (Winter 1992; Moosabhoy et al. 2006), and a real walker failed the old form by that alone [17] |
| W2 | Stride matches speed | a planted foot's speed as a share of the body's (0 when the stride fits the speed) | mean ≤ 0.10 | a stride is the body's speed divided by its cadence; a mismatch slides the planted foot (gliding or treading) |
| W3 | Arm swing | upper arm from down; opposite to the legs | walking ≤ 35 (p98), cap 45; jogging ≤ 55, cap 65 | real walkers 11.5–38.3° at p98 (median 25.2); real joggers at the game's jog pace (2.7–3.4 m/s) 39–52°, runners 43–90° [17] (jogging was ≤ 45, cap 55, unsourced, until 2026-11-17) |
| W4 | Head level | face pitch | −25 to +8 (cap −32 to +12) | looking where they go; real walkers glance down to −25…−34° for moments: −25 agrees with 33 of 34 captured walks' p2 [17] (−20, cap −25, until 2026-11-17) |
| W5 | Head on the body | face yaw on the chest | ≤ 25 | |
| W6 | Stance foot on the ground | the lower sole's height while that foot bears weight: its sole nearly still across the ground (under 0.5 m/s: not in a swing or a jog's flight) and neither rising nor falling (its lowest point's vertical speed under 0.2 m/s: not a toe-off) | −1.5 to +2.5 (cap −3 to +4) | as F1. The vertical test since 2026-11-17: on their own skeletons, in place with their travel added back, real joggers' feet (CMU 35, 16, 09, 141, ACCAD Male2) pass under 0.5 m/s as the heel and then the ball lift and read 3.1–4.5 cm at p98 under the stillness alone (every jog over 2.5, the women's over the cap); with the vertical test 0.2–1.4 cm, and real walkers 0.7–1.3 cm either way (`tools/qa/w6_source.py`) |
| A6 | Palms not forward | as §2.1 | as §2.1 | |
| C1 | Nothing clips | as §2.1 | as §2.1 | |
| P1 | Played at a natural rate | for each person, the rate their gait set's clip is played at to move at the game's speeds (the townsfolk's 1.25 and the walker's 1.4 m/s: "pace:walk"; the jog's 3.2: "pace:jog"), as `Pace` sets it: the clip's speed scaled by the body's hip height over its actor's | 0.8–1.25 | a stride is as long as the legs that take it; a clip hurried or slowed further changes the actor's own cadence past what people do at that speed (T6, 2026-11-17) |
| P2 | Cadence | the steps a minute that rate gives (each gait clip is one stride: two steps) | walking 80–135; jogging 145–200 | comfortable walking 100–125 steps/min, women 5–8 faster [18]; running and jogging 2.2–4.5 m/s, 150–190 [19]; the clip QA's norms (`tools/unity/motion/clip_qa.py`) |

Every captured clip also plays in its capture's own time: the gate checks each clip's length and sampling rate against
its sidecar, and that the sidecar records the source's frame rate (a source read at twice its rate played `idle` and
`stretch` at double speed, found 2026-11-17). K1 applies to the clips themselves as well as to the game: an idle whose
own actor stands with the straighter knee past 8° is not used as an idle (`tools/unity/motion/clip_qa.py`, at staging).

**The clips in use (motion set v6.1, 2026-11-17; each person plays their own sex's captures, and their own gait set among
them by a hash of who they are, `Pace.MenSets` / `WomenSets`; each clip played at the rate its own stride on that body needs,
`Pace.StrideMen` / `StrideWomen`, measured by `PaceCalibrationTests`; each clip retargeted against an avatar configuration
built from its own file's T-pose (the converters' `t_pose_key`), rebuilt whenever the file's bytes change, with the
Humanoid hand on the hand bone itself and the wrist-twist bone an in-between, `MotionImportPostprocessor`, checked by
`MotionImportTests`: until v6.1 each clip kept the configuration of its first export's first key, every limb as captured
(Neck2 6-45° off, two clips of one skeleton 90-160° apart, a jog retargeted from its touchdown), and the CMU clips' hands
lost the captured wrist turn, up to 150° in `wave`, docs/MOTION_ROOT_CAUSE.md §7):** every gait's stance foot planted in the converter (the sole's contact
point held still from the key after touchdown to toe-off) and its speed the one at which that point stands still; men's
walks `walk_slow`, `walk_slow_b`, `walk_d`, `walk`, `walk_b`, `walk_brisk_b` (closed loops, set v4's convention: v5's
open-loop walks put a stance foot 2.7-3.1 cm up on two men, W6, and slid three of seven women's walks); jogs `jog` (CMU
35_17) and `jog_b` (CMU 16_35) and runs `run`, `run_c` (open loops); men's idles `idle_m`, `idle_m_b` (ACCAD Male2, Male1
standing); women's walk `walk_f_b` (the player's 1.4 m/s plays it at about 1.2, a brisk 120 steps a minute: game speed
never depends on sex); women's jog `jog_f` (CMU 141_02, a woman's capture), with `jog` (v6's plant of CMU 35_17, which
retires set v1's `jog_v1`) only for a woman whose legs would play `jog_f` past `RateMax` (P1); women's idles `idle_f`, `idle_f_c`; women's
`stretch`, `yawn`, `yawn_b`, `sit`; everyone's talk, argue, drink, wave, carry, sneak, pickup, sits. Every standing idle
carries the helper's knee-solve correction (the captures' knee centres read 8-24° on straight legs; K1 ≤ 5° after, the feet
kept) and a level head; every clip holds Neck2 and the wrist-twist bones at rest (Unity reports no rig error or in-between
warning on any of them; the clip QA's `configuration` and `mapping` checks read the project's metas). **Out:** `jog_f_b` (CMU 141_03: its stance foot creeps 0.4-0.8 m/s through stance in the
clip itself, so its stride on a woman's body is 0.70 of its speed and the jog would play at a rate of 1.59, P1), `walk_brisk`
(138 steps/min, past real walkers), `walk_c` (walk ratio), `walk_f_n` (its planted feet slide), `jog_c`, `run_b` (CMU 104's
solver turns the feet over 60-160° between frames), `run_f` (no clean loop), the women's slower walks `walk_f`, `walk_f_c`,
`walk_f_long` (they would be played past a natural cadence at the townsfolk's pace), and the old idles `idle`, `idle_b`,
`idle_c`, `idle_d`, `idle_f_b` (their actors' knees bent 20-24°, heads down to −58°). **Open:** the jogs' touchdown. v6.1
holds the contact point still from the key after touchdown, but the touchdown key itself carries the swing's arrival (`jog`
2.79, 1.60, 0.00 m/s key by key), so the game's frame between it and the next key reads 0.4-0.7 m/s on the ground; without
`FootPlant`'s swing clearance (the foot held 3 cm up while it still moves fast, then set down) W1 failed 14 jogs of 13 of
14 people on a pick (5-7 % of frames over 15 cm/s) and three women's sneaks (6-12 %), 2026-11-17. Real CMU 35_17 at 120 Hz shows 0.3-0.45 m/s at +17 ms, and W1 has no
calibration on real joggers: W1 is measured on at least three real joggers' captures at their native rate, the limit or the
clip decided from that, and only then the clearance retired (docs/MOTION_ROOT_CAUSE.md §7). No woman's run yet; `stretch_m` (CMU 143_30, a man's stretch and yawn) is imported but not played: its
actor raises the shoulders 24°, past S1's 20 for a stretch, on every man measured.

### 2.5 Two people talking

The talking distance 0.9–1.6 m between the bodies' centres (Hall's personal-to-social distance, 0.46–1.2 m and 1.2–3.6 m
[11]); each chest faces the other within 20°; H1 and H2 as §2.1 on both; both stand (F1–F4).

### 2.6 Garments (clothes look like cloth on a body)

A garment over the body (the layers, `RbLayerSet`) is held to what real clothes do. Ease (how much larger than the body
a garment is round) is ~5-8 cm round the chest for a fitted shirt, ~6.75 cm (5.2-8.3) for a man's jacket [12] and ~10 cm
for a fitted jacket [13], 3-4 in for an unlined jacket and 4-5 in for a coat [14]: radially (ease / 2π) a shirt stands
0.8-1.3 cm off the body, a jacket 1.1-1.6 cm, a coat 1.6-2.1 cm, and a layer over another garment adds only the
difference.

| Id | Measure | How it is measured | Limit |
|---|---|---|---|
| G1 | Stand-off | each layer's offset from the body's surface (cm), the outermost of each kind | trousers ≤ 0.7; boot foot ≤ 0.5, shaft ≤ 1.3; gaiter ≤ 0.9; jacket ≤ 1.0; vest ≤ 1.4; straps ≤ 1.8; cape ≤ 2.0; belt ≤ 1.8; wraps ≤ 0.4; shin guards ≤ 1.6 |
| G2 | Order | a layer worn over another stands further out than it (straps over the vest, the vest over the jacket, the belt over the trousers and the vest, boots' shafts and shin guards over the trousers) | always |
| G3 | Nothing through | an inner layer's surface (or the body's) through an outer layer in any state of §2 | ≤ 0.3 cm (C1's method on the layer's own mesh) |
| G4 | Cloth, not shells | seams, hems, folds and wear visible at the game camera's closest zoom; no smooth, padded or rubbery surface; colours of the wardrobe rule, not mud | review, §3 item 10 |

### 2.7 Fighting (COMBAT.md A1–A8; added 2026-11-17)

The combat states the game shows, measured on people made as the game makes them and put in a fight's view by the game's own
code (`CombatViews.ForBody`: the fighter on the animator, the weapon from the pack), every runtime system on, every frame,
like the walks. Their limits are real fighters', measured with this gate's own measures on the actors' own skeletons at their
true frame rates and accepted for WP2: **source: `docs/qa/motion_calibration.md` §7** (ACCAD Male2 and Female1, CMU 144,
141_14, 113_13, 13_17, 79_96, 80_03, 77_03/77_09; `motion_calibration_combat.json`), and **§8 for combat set v4** (applied
2026-11-18: the long-gun aim from three actors, CMU 79_96, 80_03 and 100STYLE's Swat_ID, replacing §7's provisional two-actor
column; a two-handed weapon's blows from three, CMU 79, 80 and 124; slips and ducks from four, ACCAD Male2, Male1, Female1 and
CMU 77; the peek, from one actor, stays provisional and is not held). Each limit is the real fighters' p98 (and p2 where a
lower bound applies), each cap their max (and min), the trials of the state pooled.
These limits apply only while the game shows the fight's own stance (the gate's states `combat:<set>:<what>`); quiet
standing's (§2.1) and walking's (§2.4) limits are never loosened by them.

| Measure | Guard | Strike | Strike, two-handed (§8) | Aim, long gun (§8) | Dodge (§8) | Crouch / cover |
|---|---|---|---|---|---|---|
| K1 straighter knee ° | ≤ 67 (81) | ≤ 82 (89) | ≤ 36.1 (39.3) | ≤ 33.5 (34.9) | ≤ 122.6 (124) | 16.7 … 147 (16.1 … 148) |
| Kb more bent knee ° | ≤ 75.5 (94.5) | ≤ 90.5 (97.1) | ≤ 54.9 (57.6) | ≤ 37.2 (38.0) | ≤ 127.9 (129.2) | ≤ 148 (148) |
| H1 head pitch ° | −26.9 … +10.3 (−33.0 … +14.0) | −41.9 … +16.8 (−53.3 … +22.9) | as strike | −7.1 … +0.6 (−7.1 … +1.6) | −47.5 … +3.9 (−54 … +7.9) | −44.7 … +33.8 (−53.3 … +35.4) |
| H2 head yaw on chest ° | ≤ 55.9 (59.5) | ≤ 56.8 (65.9) | as strike | 15.7 … 33.3 (15.1 … 33.7) | ≤ 54.4 (55.4) | ≤ 92.1 (93.2) |
| H3 head roll ° | ≤ 19.5 (21.5) | ≤ 22.1 (25.7) | as strike | 7.9 … 16.3 (7.8 … 16.7) | ≤ 18.2 (21) | ≤ 36.7 (45.6) |
| F2 heel lift, cm | ≤ 9.8 (14.4) | ≤ 13.2 (14.7) | ≤ 15.1 (15.3) | ≤ 1.8 (1.9) | ≤ 6.6 (10.5) | ≤ 17.1 (17.2) |
| F3w stance width, cm | 21.2 … 70.4 (3.9 … 79.2) | 16.4 … 83.2 (1.3 … 90.5) | 23.1 … 66.0 (22.1 … 66.4) | 23.4 … 44.7 (23.3 … 44.7) | 13.2 … 110.8 (7.1 … 139.8) | 18.9 … 50.6 (16.0 … 51.0) |
| A1 upper arm from hanging ° | ≤ 103 (119) | ≤ 88.5 (112) | ≤ 122.5 (129.4) | 54.8 … 86.2 (50.2 … 90.5) | (thrown about) | ≤ 134 (135) |
| A2 elbow bend ° | 112.8 … 146.9 (109.3 … 149.9) | 100.4 … 149.3 (41.1 … 161.3), since 2026-12-26 (calibration §15) | 13.8 … 128.6 (11.6 … 135.2) | 100.3 … 135.7 (100.3 … 135.7), moved per body | (thrown about) | ≤ 140.7 (141.5) |

**The owner's answers of 2026-12-16 (binding).** *The working arm*: a fight's A1 and A2 are judged per frame by the working arm, max(L, R) each, as §7 and §8 calibrated them (`combat_states.per_frame`); standing's stay pooled, as §3.1 calibrated them. *The crouch held*: the Crouch / cover column counts a frame only once the crouch is held, exactly as the calibration defines its crouch (§7: "hips ≤ 0.70 h0, hips moving under 0.2 m/s, both feet down"): the hips at or below 0.70 of their standing height (the bind pose's, over the soles), their height over the ground changing under 0.2 m/s, and each foot's lower sole point (heel or ball; on the foot's skin since 2026-12-21) under 3 cm over the ground; C1, F1, F4, WG1 and WG2 hold over the whole state, the way down included, and a crouch never held fails its held limits. *The throw*: its own limits, PROVISIONAL, from real stepping throws judged on their motion (`docs/qa/motion_calibration.md` §12; three takes, three actors, one woman), in place of the strike's borrowed ones: K1 ≤ 60.4 (63.3), Kb ≤ 105.1 (113.1), H1 −10.5 … +9.1 (−13.0 … +9.5), H2 ≤ 111.9 (115.8), H3 ≤ 8.7 (9.2), F2 ≤ 7.1 (11.3), F3w 4.8 … 88.7 (0.2 … 90.4). *The aim's elbow* (ruled 2026-12-18): the long gun's aim A2 from real shooters at the shot (Wan Din & Rambely 2012, the trigger elbow, 118 ± 8.63°): 100.3 … 135.7, caps the same, for the paper's actor; each body's band moved by its own arm at the paper's shoulder-to-grip distance, and the game holds the butt in each body's own shoulder pocket (`docs/qa/motion_calibration.md` §13). *The feet*: F1 and F4 as §2.1 (the point that bears the weight). `MotionGateRuleTests` holds each on synthetic motion: the pattern the owner named passes, the real faults (a sliding ball, an arm through the body, a clipping hold, a throw past its band) fail.

Limit p2 … p98 (cap min … max). New measures for these states: **Kb**, the more bent knee (the angle between thigh and shin,
as K1 for the straighter); **WG1**, the weapon's main grip from the palm's centre (≤ 1 cm, cap 2: the weapon stays in the hand,
COMBAT.md A1); **WG2**, the off hand's palm from the weapon's `grip_off` (a pistol's support point beside its grip) while it is
held there (≤ 2 cm, cap 3: the fix for the captured long-gun and club takes whose mimed hands drift 5-27 cm apart).

**Facing the target (FY1, FY2; added 2026-11-18, a new measure: `motion_gate_inputs.json` `introduced`).** The pelvis's front
(the hip joints' line, flat) and the chest's (the shoulder joints' line) against the line to what the fighter fights, degrees,
+ clockwise seen from above (to the fighter's right): the gate's fights are all at the body's front (+Z), the game's target.
It closes a hole: combat set v4.1's take-frame clips played with the body 180° from its target and no measure saw it
(`docs/COMBAT_ROOT_CAUSE.md` §11). Limits from the §8 actors (`tools/qa/calibration/facing.py`, `docs/qa/calibration_facing.json`;
`docs/qa/motion_calibration.md` §11), the target read from the action, as no capture records one: the aim's gun line (the main
hand to the off hand; since 2026-12-21 the line the game aims along, from the main shoulder's pocket to the off hand), the
ready's own take's later gun line (the same line since 2026-12-21), each blow's line (the upper chest to the striking hand at its
furthest). Right-handed fighters, as the game's.

| Measure | Aim, long gun (3: CMU 79_96, 80_03, 100STYLE Swat_ID) | Ready, long gun (2: CMU 79_96, 80_03) | Strike (10 takes: ACCAD Male2, CMU 143, 144, 141, 113) |
|---|---|---|---|
| FY1 pelvis yaw ° | 35.9 … 52.2 (35.7 … 52.4) since 2026-12-22, to the palm (to the wrist 38.3 … 57.4 (38.1 … 57.6); 45.3 … 60.4 (44.9 … 68.7) on the hands' line) | 12.4 … 34.0 (12.4 … 34.1) since 2026-12-22, to the palm (to the wrist 14.7 … 39.2 (14.7 … 39.3); 22.3 … 42.4 (22.3 … 42.5)) | −69.5 … +47.6 (−87.2 … +109.5) |
| FY2 chest yaw ° | 48.3 … 63.7 (48.1 … 66.7) since 2026-12-22, to the palm (to the wrist 53.4 … 66.0 (53.4 … 69.3); 56.3 … 76.5 (56.1 … 84.6)) | 5.5 … 35.9 (5.0 … 35.9) since 2026-12-22, to the palm (to the wrist 7.8 … 41.1 (7.3 … 41.1); 15.4 … 44.3 (14.9 … 44.3)) | −64.4 … +50.4 (−80.3 … +99.0) |

Held in the sets `aim` (the long gun's aim, shot and burst), `strike` (blows and a block; a one-handed weapon's blows to the
unarmed fighters', as §8's rule for them) and the long gun's ready (`combat:ready:rifle` only: no pistol's or club's ready
facing is captured). A rifleman blades the body to his right of the gun line; a still ready stands 15-44° off the hands' line the gun
will take (7-41° off the pocket line).

Which limits each state is held to (`HumanMotionGateTests.CombatLimits`), and C1 (nothing clips) in every one:

| Gate set | States | Limits |
|---|---|---|
| guard | the unarmed and one-handed guard | Guard, all of it; F1, F4, WG1 |
| ready | a gun's or a two-handed club's ready stance | Guard's legs, head and feet (the arms are on the weapon); F1, F4, WG1, WG2 |
| strike | blows, a block | Strike, all of it; F1, WG1, WG2 (no F4: fighters pivot and step on their blows, and were not measured for it) |
| strike2 | a two-handed weapon's blows | Strike, two-handed, and the strike's head; F1, WG1, WG2 |
| dodge | a slip or a duck from a blow | Dodge's legs, head and feet; F1 (the arms are thrown about) |
| aim | a long gun's aim, its shot and its burst | Aim, all of it (§8, three actors; A2 from real shooters, calibration §13, moved per body); F1, F4, WG1, WG2 |
| aim_pistol | a pistol's aim and shots (both hands by IK on the long gun's captured stance) | Aim's legs and feet and H1; H2 and H3 as standing (§2.1: no stock at the cheek); F1, F4, WG1, WG2 |
| crouch | down into cover, the crouch held, with a long gun | Crouch / cover, all of it; F1, F4, WG1, WG2 |
| cover | the same with a pistol, a one-handed weapon, bare hands, a two-handed club (read since batch 3, 2026-12-26) | as crouch |
| cover_up | the way up out of cover, every weapon (since batch 3) | K1 ≤ 147 (148), no lower end (it ends straight); Kb ≤ 148 (148); F3w 2.1 … 64.7; A2 ≤ 140.7 (141.5): PROVISIONAL, twelve people rising from a crouch; F1, F4, WG1, WG2 |
| throw_more | the throw with every weapon in hand before it (since batch 3; the long gun's first is `throw`) | as throw |
| after_throw | the stance a throw comes back to, its first 2.5 s (since batch 3) | that stance's own (a guard's, or a weapon's ready's); a guard's A1 and A2 count once the crossfade out of the throw is over, and the guard must be held within 0.80 s (**GH**, the longest of 8 real raises into a guard by 2 women; borrowed for the men) |
| lower | a long gun's or a pistol's aim let down (since batch 3) | F1; C1 |
| reload | a reload | as a gesture (§2.2): F1, F2, F4, H1 −25 … +15, H2, S1 ≤ 10; WG1 |
| yield | hands up | as a gesture (§2.2) with stretch's S1 (≤ 20) |
| hit | a crit's stagger (with the procedural hit on every hit) | Strike's legs, head and feet; F1 (the arms are thrown about) |
| throw | a throw | Its own legs, head and feet from real stepping throws (2026-12-18, provisional, above); F1 (the arms are thrown about) |
| rise | the captured get-up after the ragdoll | C1 only: no real people's limits for rising are measured yet; reviewed by eye at the game's cameras |
| carry | a long gun carried over a walk | §2.4 walking's own limits but W3 and A6 (the arms hold the weapon, as §2.2 frees them for a gesture); WG1, WG2 |

**Sitting (2026-12-28).** Until then no state of the gate had anybody on a seat, and what the seated records judged left out the feet
along the floor, so people passed who dragged them (V208). On a chair and on a stool, everyday states of their own:

| State | What it is | Limits |
|---|---|---|
| `sit_chair:round`, `sit_stool:round` | stepping round until the back is to the seat | a turn's, but for the head's (T1): F1, F2, F4, C1 |
| `:down`, `:up` | the way down onto the seat and up from it | as a gesture (§2.2) |
| `:still`, `:look0`, `:look45`, `:look90`, `:look-45`, `:look-90` | seated, and looking at somebody | C1, F1, F2, F4; H1, H2, H3, S1 and A1 as standing; A4 ≤ 3 cm (5): a hand that rests lies on something; T4, the angle between the trunk and the thighs, 84 to 112° on a stool and 84 to 121° on a chair (5 more to either side at any moment) |
| `:talk`, `:drink` | seated, with the hands | as a gesture |
| `:after` | on their feet again | standing's own |

A1 and T4 were added on 2026-12-29, when the owner found what no measure had read: "they look unnatural sitting leaning forward with arms
held out". The upper arm of somebody at ease hangs by the side whether they stand or sit. T4 is real people's: on a stool 93.4° (men) and
102.4° (women), on an office chair 105.2° and 111.2°, SD 9.6° and 10.2°, thirty healthy adults (Chen and Zhang, Appl. Sci. 2025, 15, 7239,
https://www.mdpi.com/2076-3417/15/13/7239); the limits run from the men's mean on a stool less one SD to the women's on that seat and one
more. The men's sit had 20° of forward lean, some 18° past the lower end.

The other measures of an upright body's arms, legs and stance (A2, A3, A5, A6, K1 to K5, F3) say nothing of a seated one and are not read
there; the height and place of the pelvis over the seat and the feet's rest are read by the sitting trial's own rules (docs/qa/picks/sit1.txt).

**The states added in batch 3 (2026-12-26).** `cover`, `cover_up`, `throw_more`, `after_throw` and `lower` were played by the game
and never read by the gate: its count was too low by what they fail. Each is a set of its own, so no older set's number holds
them; the ratchet first compares them with the verdict after the one that brings them. They are played after everything the gate
played before (`lower` and the long gun's `cover_up` read in waits that were there), so nothing it judged is moved.

While the fight's own stance plays, the standing systems that hold quiet standing's own limits give way to the fight's, as the
foot plant gives way to a fall: the foot plant (it keeps quiet standing's stance width and straight bearing leg) is paused and
the fighter keeps the clip's stance on the ground: the lower foot's lowest sole point on its ground through the hips and a foot
the clip has down on its own ground by the leg (the clips as retargeted stand 2.5-4 cm up), the clip's own planted foot
followed as it creeps (held, a straight standing knee bent 14-22° on a centimetre), and a foot a crossfade between two stances
would slide stepped to its new place, one foot at a time (COMBAT.md, WP2 review, 2026-11-17); the gaze clamps
the head within the stance's own limits (real fighters' p98, a little less); the arms are still kept out of the body
(`ArmClearance`, told the arms hold something: neither rested at the side nor swung); idle gestures wait. The weapon walk
(`combat:carry`) is the people's own locomotion with the fight's arms over it. The gate's captures add the fight at the game
camera (`motion_fight_*`, 8 m and 20 m, pitch 50°): the guard, the long gun's ready stance, its aim, the pistol's aim and the
crouch; each is reviewed in writing like the others (§1.6), the weapon in the hand, the off hand on the weapon, the feet on
the ground, the head on the target.

## 3. The review checklist (each capture, each person, in writing)

1. Arms hang from relaxed shoulders, elbows a little bent, hands resting at the side of the thigh, palms in.
2. Fingers half-curled, the thumb in; no flat spread hand, no claw, no fist at rest.
3. Shoulders down and level; the chest not puffed or caved.
4. The head level on the neck; eyes towards the partner or ahead; no chin up to the ceiling, no head wrenched round
   over a still body.
5. Both feet flat on the ground, heels down, weight borne; a natural stance, toes a little out; no hovering, no
   tiptoe, no foot inside the ground.
6. Standing still means still feet; turning means steps.
7. Walking: feet do not glide; stride and cadence fit the speed; arms swing against the legs.
8. Nothing passes through anything: hands, arms, clothes, hair against the body and each other.
9. Beside a photograph of real people doing the same: would a stranger say this looks like a person?
10. Clothes look like cloth on a body: as thick as real clothes, layered in the right order, with seams, hems, folds
    and wear; not padded, inflated, rubbery or painted on; lore-bound (the wardrobe rule).

## 4. Changes to this gate

2026-12-26, the owner: "apply best practice", said when three questions about the measures had been put in full (`docs/qa/new_states.md`). Read by the main session as
its leave to decide each on real people and published practice; decided the same day, before any run of the game was read by them, and landed as a batch of their own
that changes no person and no motion. (What the game reads by the old limits was known when they were decided: the men's bare-handed blows 142.4 to 143.7 at the 98th
percentile, a step's landing about 4 frames of a 150-frame state. So the numbers here are taken from the people measured, at the stricter end where there was a choice.) The verdict carries every failing cell by the reading before beside the new one (`oldReadings`, "2026-12-26").
- **How far the elbow is bent in a blow** (§2.7, A2): 100.4 … 149.3 (41.1 … 161.3), until then 83.9 … 140.5 (41.1 … 145.7). Twelve of fourteen more real fighters bend it past 140.5
  (`docs/qa/motion_calibration.md` §15). Its lower end is stricter than it was. How high the arm is raised (A1) was read on the same people and stays.
- **A step's landing and lifting off** (F4, in a fight's states only): the first 5 frames of a sixtieth after a foot lands from a step and the last 3 before it lifts into one are
  not a standing foot's, and leave F4. They are the medians of what real feet take (the same §15). A step is a foot that leaves the floor and comes down over 8 cm away. The limit stays.
- **The frames between two moves** (a fight's K1, Kb, H1, H2, H3, F3w, A1, A2): each frame is held to the limits of the moves the animator shows in it. While it shows another move than the
  state's name says, alone or blending with it, a value within that move's own p2 to p98 counts as within. A value neither allows fails as before, no limit is widened, and as many frames are
  judged. **No real people were measured for this one**: it rests on what the frames are, read from the animator itself (its state, and `Animator.IsInTransition`), never from a time chosen by us.
  Contact (C1), the soles (F1, F2), the slide (F4) and the hands on the weapon (WG1, WG2) are held to the state's own limits in every frame.

2026-12-21, the owner's answers of 2026-12-21 (binding; asked as multiple choice, the questions as put to the owner):
- Q3, "The next batch can't land: three waived foot measures from 11-27 must reach 0 failures at the next whole-cast verdict, and on today's measures they can't. One is stance width in the combat crouch. It is measured across the body root's sideways direction, which misreads crouches: all 15 test people fail it. Which direction should stance width be measured across?" The owner: "Across the hips (Recommended)".
- Q4, "Foot height in the combat crouch and kneel is another blocking measure. It reads the heel and the ball of the foot from fixed reference points. In the rifle crouch, the kneeling foot's ball reads 4-5 cm above the floor while its skin touches it. On a raised heel, the ball reads 0.7-1.3 cm up once the skin is grounded. Should the gate read heel and ball contact from the foot's skin?" The owner: "Yes, from the skin (Recommended)".
- Q1, "Should frames where a foot is swinging through the air be left out of the foot-slide and foot-height measures? Those measures are meant to judge a planted foot." The owner: "Yes, leave them out (Recommended)".
- Q6, "The limit on how far a rifleman stands turned from his gun was measured on real shooters along the line between their hands. The gate measures along the line the gun points in the game. The two lines differ by 6-14°. Should the limit and the measure use the same line?" The owner: "Re-derive the limit (Recommended)".
- Q2 (a knee bending backwards as a failure) and Q5 (CI's re-check tests held to the gate's limits) were asked and are UNANSWERED: nothing is changed for them.
Read as the main session ruled the same day: Q3's front is the Hips bone's forward, as the calibration defines the body's front
(`measures.body_front` 'stand'), averaged over 3 s in one continuous run through a fight's states and the frames between them,
broken only where the gate places the person (a standing state's visit is a run of its own, as each still segment is); Q4 covers
every reading of contact from the rigid points (the crouch's hold and F4 as well as F1 and F2), with the heel's and the ball's
parts at the gate's windows as before (the toes are not the ball); Q6's line is the one the game aims along, from the main
shoulder's pocket (`Fighter.Pocket`) to the supporting hand, and the long gun's ready follows the aim (its target was also the
hands' line).
Applied as: F3w across that front, not the root's (§2.1 F3, §2.7); the heel and the ball read on the foot's skin, the lowest
vertex of each part (the vertices the foot bone or a bone beneath it moves at all, within 23 cm of that foot's lowest along the
bind's up: the game's own SoleSkin data, built from the mesh in the editor, which the probe reads; the parts fixed on the foot in the
bind), for F1, F2, F4, F5 and the crouch's "both feet down" (§2.1 F1, F2, F4, F5; §2.7): F1, F2 and F5 on the baked mesh; F4, the
crouch's hold and the stance below on the skin posed from the bones every frame as the renderer poses it; both as offsets from the
renderer's position (each bake compares the two and logs the largest gap over 1e-5 m, "foot skin posed vs baked": a record for
review, not a measure); a foot's frames
outside the calibration's stance (`measures.contacts`: the lower sole point under 2.5 cm and the ankle's level speed under 1 m/s,
3 frames or more, gaps of up to max(1, round(0.025 × fps)) frames joined) leave F1, F2 and F4 (§2.1); the long gun's aim and ready FY1 and FY2 re-derived from
the same captures by the same method along the pocket line (§2.7; `docs/qa/motion_calibration.md` §11). The walk's W1, W2 and W6
keep their own calibrated stance rules. The fights' F2 limits and the crouch's held limits are unchanged: the captures have no
skin, so none can give the skin's reading (`docs/qa/motion_calibration.md` §14).

2026-12-16, the owner's answers of 2026-12-16 (binding): "the crouch counts only once it is held (hips at or below 0.70 of standing height, as the calibration defines it)"; "throws get their own limits, measured from real throwing captures"; "each frame is judged by the working arm, max(L,R), as the limits were calibrated"; "a raised heel over a planted ball, and a pivot on the ball, are a planted foot. The ball is checked for sliding, not the ankle." Applied as §2.1 F1, F4 and §2.7 (the working arm, the crouch held, the throw's own limits, provisional); the evidence and the throw's sources in `docs/qa/motion_calibration.md` §12.

A measure may be added or a limit tightened at any time. A limit is loosened only with a cited source on real people,
written into the table with its date, and never to let a failing build through. Every new kind of fault the owner or a
review finds becomes a measure here before it is fixed, so it cannot come back unnoticed.

## Sources

1. Upright CT of the elbow in neutral standing (arms at the side, shoulders neutral, palms to the trunk): flexion median
   15.5° (IQR 13.2–18.1°). J Orthop Surg Res 2022. https://link.springer.com/content/pdf/10.1186/s13018-022-03113-5.pdf
2. Natural head position (definition; Frankfort plane variation). https://en.wikipedia.org/wiki/Natural_head_position
3. Inclination of craniofacial reference planes to the true horizontal (FH 2.34 ± 4.13°, range −13 to +11°).
   https://journalofkcd.com/kcd/article/view/558
4. Eye-head coordination during large gaze shifts (Tweed, Glenn & Vilis 1995). https://www.sciencegate.app/document/10.1152/jn.1995.73.2.766
5. Freedman & Sparks: the head contributes little below 25°; the eye's part rarely exceeds 35°. https://sites.pitt.edu/~neg8/rajimages/pdf/2001-3295.pdf
6. McIlroy & Maki 1997, preferred placement of the feet during quiet stance (0.17 m between heel centres, 14°), as
   cited in https://pro.univ-lille.fr/fileadmin/user_upload/pages_pros/cedrick_bonnet/2012a_Bonnet.pdf
7. Self-selected stance width in older adults, 17.7 ± 4.7 cm. https://reference-global.com/article/10.37190/abb-02096-2022-06
8. Self-selected stance width in young men, 16.35 ± 4.20 cm. https://www.frontiersin.org/articles/10.3389/fbioe.2025.1538286/full
9. Zhang et al., LEMO (ICCV 2021): skating counted when both foot markers move faster than 10 cm/s below 10 cm height.
   https://arxiv.org/pdf/2108.10399
10. Mir et al. 2023: foot skate as height-weighted toe-vertex speed below H = 2.5 cm. https://arxiv.org/pdf/2304.02061
11. Hall, The Hidden Dimension (1966): proxemic distances (personal 0.46–1.2 m, social 1.2–3.6 m).
12. Preferred chest ease of men's formal jackets, median 6.75 cm (5.2-8.3 cm), Fashion and Textiles 2018.
    https://fashionandtextiles.springeropen.com/articles/10.1186/s40691-018-0165-x/tables/7
13. Ease of fitted jackets for older women, ~10 cm at the bust. https://koreascience.or.kr/article/JAKO200211922012857.page?&lang=en
14. Singer, The Perfect Fit, via Threads: blouse 2.5-3 in, unlined jacket 3-4 in, coat 4-5 in.
16. Kendall, McCreary, Provance, Rodgers & Romani, Muscles: Testing and Function with Posture and Pain (5th ed., 2005), ideal
    alignment in standing: knees in neutral (neither flexed nor hyperextended), kneecaps facing forward, pelvis level. The
    limits' numbers are this standard's, set against the owner's review of the captures (2026-11-09), not a measured norm.
17. `docs/qa/motion_calibration.md` (2026-11-17): the gate's own measures on 104 segments of real captures (CMU, ACCAD
    Open Motion Project), women and men, at their true frame rates; §3 by measure, §4 what the evidence says.
18. Hollman JH et al. (2011) Normative spatiotemporal gait parameters in older adults, Gait Posture 34:111-118; Frimenko R,
    Goodyear C, Bruening D (2015) Interactions of sex and aging on spatiotemporal metrics in non-pathological gait: a
    descriptive meta-analysis, Physiotherapy 101:266-272.
19. Cavanagh PR, Kram R (1989) Stride length in distance running: velocity, body dimensions, and added mass effects, Med Sci
    Sports Exerc 21:467-479; Heiderscheit BC et al. (2011) Effects of step rate manipulation on joint mechanics during
    running, Med Sci Sports Exerc 43:296-302.
15. Elbow carrying angle in healthy adults (600 students, full extension): 10.97 ± 4.27° in men, 15.07 ± 4.95° in women; young adults 9.77 ± 2.82° and 13.94 ± 3.97°. https://mjiri.iums.ac.ir/article-1-1044-en.pdf ; https://svuijm.journals.ekb.eg/article_360976.html
    https://www.threadsmagazine.com/forum/sufficient-ease
20. Sagittal head tilt (canthus of the eye to the tragus of the ear, against the horizontal), standing: 175.6 ± 5.3, 165.2 ± 4.5, 17.6 ± 5.7 and 16.3 ± 5.0° in four studies (39, 15, 275 and 13 people; the first two count from the other side), 157–189° in 160 adults. Singla & Veqar, J Chiropr Med 2017;16(2):131, table 1. https://pmc.ncbi.nlm.nih.gov/articles/PMC5446097
