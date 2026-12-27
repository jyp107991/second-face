# The motion gate calibrated on real people (T1, 2026-11-17)

Gate: **red, 55** (verdict 63a0e244; this work changes no limit and no file the gate hashes). Track T1 of
`docs/MOTION_ROOT_CAUSE.md`: every gate measure that can be read on a skeleton (A1-A3, H1-H3, K1-K5, F3, F4, W3-W5, and
proxies for F1, F2, F5, W1, W2, W6) run on the source captures, **on the actors' own skeletons, at their real frame
rates**, women and men, and compared with the limits of `docs/PEOPLE_MOTION.md` §2. Numbers: `docs/qa/motion_calibration.json`
(every segment's verdict per measure, its gait, and the summary). Code: `tools/qa/calibration/` (`skel.py` readers,
`measures.py` the gate's definitions, `calibrate.py` the trials and the summary).

**Nothing here moves a limit.** Section 5 proposes; the main session decides, and any change goes into
`docs/PEOPLE_MOTION.md` with its source.

## 1. Who was measured

| Source | Licence | Person (sex as the database records it) | Rate (basis) | Takes used |
|---|---|---|---|---|
| ACCAD Open Motion Project, Female1 | CC BY 3.0 | a woman | 30 fps (file; gravity on her jump 30.9, skipping 30.0) | Stand, Wait, Sway, Look; Stand-to-walk, Walk-to-stand, Walk (long steps); Run, Walk-to-run |
| ACCAD Male1, Male2 | CC BY 3.0 | two men | 30 fps (file; Male2's B3 walk and A4 at 120) | Stand, Sway, Look around; Walk, Stand-to-walk; Run |
| CMU 113 / 111 / 114 | CMU (free for all uses) | one woman after pregnancy (113) and pregnant (111, 114) | 120 (listed) | 113_21 standing, 113_25 walk; 111_28, 111_34, 114_13 (reported apart as `f-preg`) |
| CMU 141 (= 106) | CMU | a woman: subject 106 is titled "Female General Subject" and its files are **byte for byte subject 141's** | **60** (listed 120; gravity on its own jumps 04-06 fits 56-60 fps, and its runs read at 120 would be 335-354 steps/min) | 141_01-03 run, 141_19/25 walk (curved paths) |
| CMU 104 | CMU | a man ("neutral Male walk") | 120 | 104_02/19/35 walks, 104_01/37 jog and run |
| CMU 07, 08, 35, 16, 09, 12, 69, 02, 82, 77, 140, 40, 137, 143 | CMU | **sex not recorded** (`u`) | 120 listed; 77 at 60 (listed); **143 at 60** (listed 120; its jumps fit 58-61) | the game's own sources among them (07_01/04/12, 08_01, 35_17, 16_35, 09_01, 77_02, 82_08) |

Statures are not recorded by either database; each trial's json row carries an estimate from the leg bones (Drillis &
Contini: hip joint 0.530 H, ankle 0.039 H), within about 5 %. Segments: standing = the hips nearly still (< 0.15 m/s) in
windows of up to 8 s; **quiet standing** = those whose wrists stay below the hip joints (+5 cm) 95 % of the time (arms
hanging: the rest pose the standing limits are written for); moving = the steady stretch between the first and last heel
strike. 32 standing segments (14 quiet), 7 looking, 34 walking, 21 jogging/running, from 12 named subjects and 16 unnamed.

How the source differs from the game, and why it does not bias the comparison: the body's front is the pelvis's forward
averaged over 3 s standing and the travel over a stride moving (the converter turns a clip to the same); the face's frame
is the head bone's rest frame, which the converted clip's T-pose maps onto the avatar's neutral head (so a capture's H1 is
what the game's H1 would read from that clip before Gaze); ACCAD Male1/Male2 keep MotionBuilder's local axes, relabelled
to the body's frame by one of the 24 axis permutations (never a fitted angle). Posture measures are read at the
capture's rate; speeds and soles at the game's (the converter's 30 fps keys sampled at 60 Hz).

## 2. Frame rates (a finding beyond the one already known)

- CMU **77** at 60 (listed): the game's `idle` played at twice its speed (known; re-exported at 60 in staging).
- CMU **141 / 106** at **60**, listed 120. Gravity fitted to the pelvis in the flight of its broad jumps, side jumps and
  jump twists reads 39-45 m/s² at 120, i.e. 56-60 fps; its runs at 120 would be 5.8 m/s at 354 steps/min (beyond any
  sprinter), at 60 a 2.9 m/s jog at 177. **The game's `stretch` (141_13) has also played at twice its speed**, and it is a
  woman's capture playing on every man.
- CMU **143** at **60**, listed 120 (jumps 05-06: 58-61 fps). Not used by the game.
- CMU 13 at 120 confirmed (its jumps: 118-119 fps). ACCAD Female1 at 30 confirmed (her jump 30.9, her skipping 30.0).
- The method's bias: the pelvis is not the centre of mass, so a run reads 1-15 % fast (CMU's 120 fps runs: 121-138); it
  tells 60 from 120, not 110 from 120. `tools/unity/motion/clip_qa.py` runs it on every clip's source.

## 3. How real people score, by measure

Per segment the gate's own verdict (p2, p98, the caps, the mean and the share over); "per-segment p98" is min / median /
max over segments. All groups pooled (`all` = women, men and not recorded; the pregnant woman apart); by sex in the json.

### 3.1 Quiet standing (14 segments: ACCAD Female1 ×3, Male1 ×4, Male2 ×1, CMU 113 ×2, 77 ×3, 82 ×1)

| Measure | Real: pooled p2 / p50 / p98 / max | Per-segment p98 (min / med / max) | Gate limit | Real segments failing |
|---|---|---|---|---|
| A1 upper arm from down | 0.7 / 6.6 / 18.9 / 42.5 | 4.7 / 13.6 / 22.1 | p98 ≤ 20 (cap 28) | 1 / 14 |
| A2 elbow bend | 10.4 / 21.5 / 33.2 / 62.0 | 16.3 / 21.6 / 37.6 | 5–35 (cap 0–50) | 2 / 14 |
| A3 forearm from down | 5.2 / 19.2 / 28.1 / 40.3 | 8.1 / 18.5 / 30.9 | ≤ 30 (cap 40) | 2 / 14 |
| H1 head pitch | −58.1 / −6.2 / 11.0 / 12.0 | −53.8 / −3.0 / 11.7 | −15 to +8 (cap −25 to +12) | 7 / 14 |
| H2 head yaw on the chest | 0.4 / 22.9 / 88.2 / 131.8 | 1.3 / 21.0 / 127.9 | ≤ 30 (cap 45) | 5 / 14 |
| H3 head roll | 0.3 / 4.0 / 37.3 / 47.1 | 1.5 / 8.4 / 46.8 | ≤ 10 (cap 15) | 4 / 14 |
| F3w heel width | 14.9 / 22.0 / 30.9 / 31.1 | 15.0 / 22.9 / 31.1 | 8–32 | 0 |
| F3a stagger | 0.0 / 1.1 / 6.2 / 6.9 | 1.1 / 2.5 / 6.9 | ≤ 28 (cap 35) | 0 |
| F3s toe-out | 0.5 / 14.2 / 25.6 / 28.1 | 4.5 / 13.6 / 27.9 | ≤ 25 (cap 35) | 3 / 14 |
| **K1 straighter knee** | 0.0 / 17.5 / 23.1 / 33.5 | **7.6 / 15.2 / 33.5** | **≤ 8 (cap 12)** | **13 / 14** |
| K2 straight knee in | −3.6 / −0.8 / 0.1 / 0.2 | −1.7 / −0.6 / 0.2 | ≤ 6 | 0 |
| K3 pelvis level | 0.1 / 1.2 / 11.1 / 12.6 | 0.4 / 2.9 / 12.5 | ≤ 5 (cap 8) | 4 / 14 (all CMU 113, 77) |
| K4 hips past the foot | −14.7 / −8.8 / 0.0 / 2.5 | −12.7 / −7.0 / 2.5 | ≤ 2 (cap 4) | 1 / 14 |
| **K5 bent knee over its foot** | −23.6 / 16.1 / 25.7 / 26.6 | −11.3 / **16.6** / 26.5 | **≤ 15 (cap 25)** | **8 / 13** |
| F4 standing feet (cm/s) | mean per segment 1.3 / 3.2 / 18.9 | | mean ≤ 3; ≤ 2 % over 10 | 2 / 14 |
| F5 a foot up | 0 in every segment | | mean ≤ 0.12 | 0 |

By sex (quiet): women's A1 per-segment p98 7.1-22.1 (median 13.6), men's 14.2-18.8 (17.3); K1 women 7.6-33.5 (22.1),
men 8.6-16.4 (14.3). All standing (with arms folded, on the hips, at the face; 32 segments): A1 p98 up to 166, A2 to 149,
H1 −54 to +62: what people do while waiting, which the gate treats as gestures, not rest.

### 3.2 Walking (34 segments) and jogging/running (21)

| Measure | Real walking: per-segment p98 (min / med / max) | Failing | Real jogging/running | Failing | Gate limit |
|---|---|---|---|---|---|
| W3 arm swing (upper arm from down) | 11.5 / 25.2 / 38.3 | 4 / 34 | **30.3 / 49.7 / 90.5** | **15 / 21** | walk ≤ 35 (cap 45); jog ≤ 45 (cap 55) |
| W4 head pitch | p2: −25.1 / −9.0 / 11.0 | 12 / 34 | p2: −18.4 / −4.8 / 5.8 | 4 / 21 | −20 to +8 |
| W5 head yaw on the chest | 3.4 / 9.3 / 57.6 | 3 / 34 | 7.9 / 13.8 / 39.4 | 1 / 21 | ≤ 25 (cap 35) |
| W1 sole skate, as defined | 21.6 / 365.6 / 546.3 (p98, cm/s) | 33 / 34 | | 21 / 21 | mean ≤ 8; ≤ 5 % over 15 |
| W1, only while the ankle is slow (< 1 m/s) | 21.6 / 54.1 / 99.0 | 32 / 34 | | | (diagnostic) |

Jogging at the game's jog pace (CMU 35 and 16, 2.7-3.4 m/s): W3 p98 39-52. Running (3.5-4.9 m/s): 43-90.

## 4. What the evidence says, measure by measure

**Limits real people break**
- **K1 (≤ 8°)** fails 13 of 14 quiet-standing segments: real actors' straighter knee reads 7.6-33.5° (median 15.2) on their
  own skeletons, women and men alike, and so do the game's idles' sources (77_02: 11-18; 82_08: 22; 113_21: 20-24).
  Anatomy says the standing knee is straight, 0-5° (Kendall 2005, the gate's own source [16]); the gap is the captures'
  joint-centre solve (markers on soft tissue, a knee centre placed off the bones' axes), not people. Consequence: every
  idle the game plays brings 10-24° knees from its capture, which the runtime then has to straighten.
- **K5 (≤ 15°)** fails 8 of 13: a real relaxed knee points ahead while the foot turns out (F3s 10-28°), so measured
  against the foot's own line the knee reads "in" by about the toe-out angle (CMU 77: F3s 25-28, K5 23-27; ACCAD Male1: F3s
  8-15, K5 16-20). K5 penalises normal toe-out.
- **W1 as defined** counts the swing foot: real walkers' toes pass the floor by 1.29 ± 0.45 cm in mid-swing (Winter 1992)
  or 1.9 ± 0.5 cm (Moosabhoy et al. 2006), inside the gate's 2.5 cm, for 2-3 samples at 60 Hz, moving at 3-5 m/s. A
  real walker fails W1 by that alone (pooled p98 384 cm/s). Even restricted to the stance (ankle < 1 m/s), the fixed heel
  and ball points of a rolling foot move 50-100 cm/s at heel strike and toe-off on these skeletons (the proxy; see below).
- **W3 for jogging (≤ 45°)** fails 15 of 21 jog/run segments and half of those at the game's jog pace (39-52°).
- **W4's lower bound (−20°)** fails 12 of 34 walking segments (walkers look 20-34° down for moments: CMU 69, 104_02, 82_11).

**Limits much looser than real people**
- **F3a (stagger ≤ 28 cm)**: real quiet standing p98 ≤ 6.9 cm in every segment (median 2.5); all standing incl. weight
  shifts ≤ 25. The limit admits a stagger four times what any actor held at rest.
- **A1 (≤ 20°)** is not loose: real quiet p98 4.7-22.1 (median 13.6); 1 of 14 over. It sits at real people's top.
- **K2 (≤ 6°)**: real straight knees never turn in (p98 ≤ 0.2): could be tighter, but nothing fails it.
- **F3w (8-32 cm)** matches real people (15-31).

**Limits that match** A2, A3 (1-2 of 14 just over), H2/H3 in quiet standing with the head ahead (ACCAD: H2 ≤ 11, H3 ≤ 8),
K3, K4, F4, F5, W3 for walking (4 of 34 just over: 36-38), W5.

**Head pitch (H1) is a clip problem, not a limit problem**: the game's main idle, CMU 77_02, holds the head 35-42° down
for its whole length (the actor in "careful actions" looks at the ground); ACCAD's quiet stands sit at −3 to −6.

**Cannot be calibrated on a skeleton**: F1, F2, F5, W2, W6 and W1's magnitude are mesh measures (the sole's skin over the
ground). The proxies here (rigid heel and ball points, floor = the median contact height) measure capture noise, not
people: F1/F2 p98 ≤ 2.4 / 1.4 cm in quiet standing (inside the limits), W6 per-segment p98 0.3-3.9 cm. A4, A5, A6, S1, C1,
G1-G4 need the mesh or the fingers and were not attempted.

## 5. Proposals for the main session (not applied)

1. **K1**: keep the anatomical standard for the game (straight knees read as straight), but hold the **clips** to it too:
   `clip_qa.py` should fail an idle whose own skeleton's K1 p98 is over 8°, and idles should be chosen whose actors stand
   straight (ACCAD Female1 Stand: K1 p98 8; Male2 Stand: 9). If the owner prefers the limit to agree with captures
   instead, real quiet standing reads ≤ 16° at the median segment's p98 (by these 14 segments), with Kendall's 0-5° as the
   anatomical bound: a raise needs both written down.
2. **K5**: measure the bent knee against the body's front, or allow the knee to point between the body's front and the
   foot's line (K5 ≤ F3s + 10°): real people break the current form by their toe-out alone.
3. **W1**: count a sole point as on the ground only while its foot bears weight (as W6 already does: the foot's slowest
   sole point under 0.5 m/s), so a swing passing 1-2 cm over the floor (Winter 1992; Moosabhoy 2006) is not a skate.
   The skate itself then needs a mesh calibration (T3/T6 on the editor side).
4. **W3 jog**: a sourced limit from these captures: jog (≤ 3.4 m/s) p98 ≤ 55, cap 65 (real 39-52, the run at 3.5-4.9
   m/s 43-90); it is "no sourced limit yet" in §2.4.
5. **W4**: real walkers glance down to −25…−34°; a lower bound of −25 (cap −32) agrees with 33 of 34 segments' p2.
6. **F3a**: tighten to p98 ≤ 12 cm (cap 20): real quiet standing ≤ 6.9 everywhere.
7. **Timing (T6)**: add playback speed against the source's real time (the rate check above) and cadence per clip; both
   are in `clip_qa.py` and caught `idle` and `stretch` at double speed.

## 6. Timing by sex (T6's offline measures)

Steady walking (per segment, min / median / max):

| Group | n | Speed m/s | Cadence steps/min | Step m | Walk ratio (m per step/min) | Step width cm | Pelvic obliquity range ° | Arm swing range ° |
|---|---|---|---|---|---|---|---|---|
| Women (ACCAD F1, CMU 113, 141*) | 6 | 0.82 / 0.98 / 1.07 (the 4 straight) | 84 / 89 / 97 | 0.59 / 0.62 / 0.72 | 0.0065-0.0081 (straight) | 3.5 / 6.9 / 10.5 | 11 / 14 / 16 | 14 / 31 / 43 |
| Men (ACCAD M1, M2, CMU 104) | 7 | 0.77 / 1.13 / 1.65 | 77 / 100 / 119 | 0.57 / 0.68 / 0.84 | 0.0059-0.0078 | 9.3 / 15.8 / 16.1 | 8 / 12 / 25 | 22 / 33 / 43 |
| Not recorded (CMU) | 21 | 0.89 / 1.23 / 1.95 | 83 / 105 / 135 | 0.55 / 0.71 / 0.87 | 0.0056-0.0082 | 6.1 / 8.7 / 12.9 | 7 / 12 / 16 | 7 / 30 / 70 |

\* 141's walks are on a curved path; their speed is not a straight-line speed. Published: comfortable speed 1.31-1.39 m/s
for women and 1.36-1.43 for men of 20-59 (Bohannon & Williams Andrews 2011); men take longer steps, women a higher
cadence, and a speed difference is mostly size (Frimenko et al. 2015, meta-analysis); women's pelvic obliquity range is
larger (Suner-Keklik et al. 2023); the walk ratio is 0.0060 ± 0.0007 at preferred speed, invariant with speed (Bogen et
al. 2018). **The free women's captures walk slowly** (ACCAD Female1 0.82-1.07 m/s at 84-97 steps/min, CMU 113 1.00 m/s):
the game's walk (1.25-1.4 m/s) asks them to be sped up 15-50 %, the edge of `Pace.RateMax` (1.25). Too few subjects
(two women walking straight, three men) to set sex-specific limits; the clips' sex is now recorded, so the editor can play
each sex its own.

## 7. Combat states on real fighters (2026-11-17; limits accepted for WP2, not applied yet)

COMBAT_ASSETS doubt 3: the gate has no combat states, and fighting stances break quiet standing's limits. Measured here are
the same measures on real people fighting, by `tools/qa/calibration/combat_states.py` (`motion_calibration_combat.json`).
The people are mocap actors, not competitive fighters: ACCAD Male2 (a man; the martial-arts series E1-E21, D1-D4, crouches
A7/A10/B25/C26/C27), ACCAD Female1 (a woman; crouches A07/A10/B24/B25/C26/C27), CMU 144 ("punching female": left and right
punch sequences, left and right blocks), CMU 141_14 and 113_13 (women: punch and kick), CMU 13_17 (boxing, sex not
recorded), CMU 79_96 and 80_03 (a long gun mimed, sex not recorded) and CMU 77_03/77_09 (wary crouch, duck). Every rate comes
from the capture itself: the CMU trials' C3D headers (60 fps for 77, 79, 80, 141; 120 for the rest), ACCAD's BVH frame times.

States are found frame by frame within the trials captured for them (thresholds on the trial's own standing hip height h0):
**guard** (hips ≥ 0.85 h0, both wrists up by the head, both hands under 1 m/s, both feet down), **strike** (hips ≥ 0.75 h0,
a hand over 2 m/s, both feet down), **crouch** (hips ≤ 0.70 h0, hips under 0.2 m/s, both feet down), **aim** (the aim-hold
stretches). CMU's head segment carries a per-subject offset (its quiet stance reads 20-26° down and 17-31° turned on the
chest), so a CMU trial's head is measured against the actor's own relaxed stance at the take's start (13_17 and 80_03 have
none and give no head measures). Head yaw (H2) is not counted while the face or the chest points within 30° of straight down.

Real fighters, p2 / p50 / p98 (K: knee flexion °; H1 pitch, H2 yaw on the chest, H3 roll °; F2h the more lifted weight-bearing
heel over its ball, cm; F3w stance width, cm; A1 upper arm from hanging °; A2 elbow bend °):

| State | Who (trials, frames) | K1 straighter knee | K more bent | H1 | H2 | H3 | F2h | F3w | A2 |
|---|---|---|---|---|---|---|---|---|---|
| guard | men (8, 351) | 15 / 26 / 42 | 28 / 40 / 53 | −32 / −18 / +5 | 7 / 21 / 50 | 0 / 3 / 15 | −1 / 0 / 7.6 | 39 / 51 / 67 | 112 / 121 / 135 |
| guard | women (5, 1048) | 0 / 15 / 57 | 25 / 46 / 70 | −19 / −4 / +11 | 1 / 24 / 58 | 1 / 12 / 20 | −2 / 0 / 6.5 | 34 / 44 / 55 | 120 / 138 / 145 |
| guard | all (14, 2193) | 0 / 28 / 67 | 27 / 49 / 76 | −27 / −6 / +10 | 1 / 22 / 56 | 1 / 9 / 20 | −1 / 1 / 9.8 | 21 / 46 / 70 | 113 / 137 / 147 |
| strike | men (10, 82) | 5 / 24 / 37 | 21 / 37 / 50 | −31 / −12 / +12 | 1 / 16 / 42 | 0 / 4 / 21 | 0 / 4 / 9.7 | 6 / 58 / 71 | 44 / 112 / 137 |
| strike | women (7, 1856) | 0 / 10 / 83 | 21 / 45 / 92 | −42 / −4 / +17 | 1 / 22 / 57 | 0 / 13 / 22 | 0 / 0 / 8.7 | 14 / 48 / 56 | 88 / 134 / 138 |
| aim | not recorded (2, 306) | 0 / 0 / 2 | 4 / 19 / 20 | −3 / −2 / +1 | 15 / 20 / 22 | 11 / 14 / 17 | −1 / 1 / 1.9 | 23 / 30 / 33 | 120 / 135 / 143 |
| crouch | men (5, 300) | 25 / 129 / 130 | 27 / 144 / 144 | −17 / −12 / +34 | 23 / 26 / 56 | 1 / 3 / 37 | 0 / 0 / 1.4 | 17 / 28 / 30 | 29 / 39 / 135 |
| crouch | women (6, 251) | 17 / 136 / 148 | 25 / 137 / 148 | −49 / −22 / −7 | 2 / 7 / 93 | 1 / 7 / 34 | −1 / 0 / 17 | 21 / 42 / 43 | 3 / 14 / 137 |

What this says against doubt 3 ("both knees bent 14-42°, the head turned 45-90° on the chest, heels lifted"):
- **Knees**: the man's guard bends both knees (K1 15-42°, as doubt 3 says), but the women's does not have to: in a bladed
  stance one leg is straight (K1 p2 0°), the other bent 25-70°. A guard limit must allow a straight leg and a bent one.
- **Head**: real fighters turn the head on the chest up to 50-58° (p98), not 90°. A guard turns the head 21-24° (median)
  because the stance blades the chest away from the opponent while the eyes stay on them. The man tucks his chin (H1 −32
  to +5°, median −18°).
- **Heels**: a weight-bearing heel rises up to 7-10 cm over its ball in the guard (the rear foot on its ball), up to 13 in a
  strike, and up to 17 in a deep crouch. Quiet standing's F2 (±2 cm, cap 4) cannot hold there.
- **Aim**: legs straight (K1 ≤ 2°), the head down to the sights only relative to the chest. It is turned 15-22° and rolled
  11-17° by the cheek on the stock. That is 2 actors with a mimed gun, so it is the thinnest evidence here.

**Accepted (2026-11-17) as the combat-state limits for WP2** (the editor owner applies them when combat states are added to
the gate; not applied now). Each limit is the real fighters' p98 (and p2 where a lower bound applies), each cap their max
(and min), from all the trials of the state pooled. They apply only while the game shows that state, and quiet standing's
limits are never loosened for them. Values: limit p2 … p98 (cap min … max):

| Measure | Guard (14 trials) | Strike (18, caps matter most) | Aim, long gun (**provisional**: 2 actors, mimed gun) | Crouch / cover (12) |
|---|---|---|---|---|
| K1 straighter knee ° | ≤ 67 (81); no lower bound | ≤ 82 (89) | ≤ 2.2 (2.5) | 16.7 … 147 (16.1 … 148) |
| K more bent ° | ≤ 75.5 (94.5) | ≤ 90.5 (97.1) | ≤ 20.4 (20.7) | ≤ 148 (148) |
| H1 head pitch ° | −26.9 … +10.3 (−33.0 … +14.0) | −41.9 … +16.8 (−53.3 … +22.9) | −3.0 … +1.2 (−3.0 … +1.6) | −44.7 … +33.8 (−53.3 … +35.4) |
| H2 head yaw on chest ° | ≤ 55.9 (59.5) | ≤ 56.8 (65.9) | 15.2 … 22.2 (15.1 … 22.9) | ≤ 92.1 (93.2) |
| H3 head roll ° | ≤ 19.5 (21.5) | ≤ 22.1 (25.7) | 10.6 … 16.6 (10.4 … 16.7) | ≤ 36.7 (45.6) |
| F2 heel lift, cm | ≤ 9.8 (14.4) | ≤ 13.2 (14.7) | ≤ 1.9 (1.9) | ≤ 17.1 (17.2) |
| F3w stance width, cm | 21.2 … 70.4 (3.9 … 79.2) | 16.4 … 83.2 (1.3 … 90.5) | 23.3 … 32.8 (23.3 … 33.0) | 18.9 … 50.6 (16.0 … 51.0) |
| A1 upper arm from hanging ° | ≤ 103 (119) | ≤ 88.5 (112) | 53.2 … 88.8 (50.2 … 90.5) | ≤ 134 (135) |
| A2 elbow bend ° | 112.8 … 146.9 (109.3 … 149.9) | 83.9 … 140.5 (41.1 … 145.7) | 119.6 … 143.0 (119.5 … 146.6) | ≤ 140.7 (141.5) |

The aim column rests on two actors miming a gun (CMU 79_96, 80_03; the head only from 79_96): it is to be replaced when a
captured long-gun take with a real weapon is found. The by-sex numbers above show where the pooled limits come from (the
women's bladed guard sets the guard's K1 bound, the men's tucked chin its H1). The combat set's own stance values are in
each clip's `stance` (combat `clip_qa.json`) for the same comparison.

## 8. Combat v4: the gate's combat states re-derived on real actors (2026-11-17; proposals, none applied)

`docs/COMBAT_ANIMATION_STANDARD.md` §5 asks the gate's owner to re-derive the provisional aim limits from at least three actors,
to give strikes limits per weapon class, and to measure the states the gate does not hold yet (dodge, peek, full cover, prone and
crawl, turn, fall and death, rise). Measured here by `tools/unity/motion/combat_v4_calib.py` (the gate's own definitions, through
`tools/qa/calibration/combat_states.py`; staged as `combat/v4/calibration_v4.json` with every trial's own p50/p98), on the
captures at their true rates (CMU's C3D header rates, ACCAD's and 100STYLE's BVH frame times), the cuts being combat set v4's.
New here: **100STYLE** (Ian Mason, CC BY 4.0; Xsens at 60 fps, one actor of 182 cm, sex not recorded); CMU 143 (labelled Male1 by
its own capture file), 80_71, 124_07, 90_16/18, 111, 114, 77_16; ACCAD Male1 and Female1 lying, crawling, side-stepping and turning,
ACCAD Male2's footwork. A CMU or 100STYLE head is read against the actor's own relaxed stance in the same take (CMU 80_03,
79_01, 80_71 and 124_07 have none and give no head measures); TL is the trunk's (upper chest's) lean from the vertical, Hy the hips'
height over the floor. Values: p2 … p98 (min … max), all the state's frames pooled; the number of actors in brackets.

**Aim, long gun: three actors now.** CMU 79_96 (head and knees: K1 0-0, H2 20-22, H3 14-17), CMU 80_03 (K1 1.4-2.3, no head)
and 100STYLE `Swat_ID` (K1 32-34, Kmax 36-38, H1 −4…−3, H2 33, H3 8-9, F3w 43-45, TL 11-17). The provisional column of §7
(K1 ≤ 2.2) is two actors who stood straight; the third bends both knees as real shooters do (the isosceles reference
15 ± 10° and the trunk 10 ± 5° forward [R8 of the standard]; the fighter stance [R7]).

| Measure | aim (3) | strike, unarmed (5) | strike, two-handed (3) | guard (3) | dodge (4) |
|---|---|---|---|---|---|
| K1 straighter knee ° | 0 … 33.5 (0 … 34.9) | 0 … 85.8 (0 … 89.3) | 0.1 … 36.1 (0 … 39.3) | 0 … 68.3 (0 … 81.1) | 9.4 … 122.6 (4.3 … 124) |
| K more bent ° | 4 … 37.2 (3.2 … 38) | 18.7 … 93.4 (8.8 … 97.1) | 0.7 … 54.9 (0.4 … 57.6) | 27.5 … 77.7 (24.2 … 94.5) | 12.3 … 127.9 (4.5 … 129.2) |
| H1 head pitch ° | −7.1 … 0.6 (−7.1 … 1.6) | −52.3 … 7.9 (−53.3 … 10.1) | - | −27.9 … 9.8 (−33 … 10.7) | −47.5 … 3.9 (−54 … 7.9) |
| H2 head yaw on chest ° | 15.7 … 33.3 (15.1 … 33.7) | 0.7 … 58.8 (0.1 … 65.9) | - | 0.4 … 49.1 (0 … 52.2) | 1.2 … 54.4 (0 … 55.4) |
| H3 head roll ° | 7.9 … 16.3 (7.8 … 16.7) | 1.2 … 20.6 (0 … 22.4) | - | 0.5 … 19.1 (0.1 … 20.1) | 0.2 … 18.2 (0 … 21) |
| F2 heel lift, cm | −0.4 … 1.8 (−0.7 … 1.9) | 0 … 11.9 (−1 … 14.3) | −0.4 … 15.1 (−0.9 … 15.3) | −1.5 … 10.4 (−1.8 … 14.4) | −0.8 … 6.6 (−1.9 … 10.5) |
| F3w stance width, cm | 23.4 … 44.7 (23.3 … 44.7) | 13.7 … 62.6 (6.7 … 70.8) | 23.1 … 66 (22.1 … 66.4) | 19 … 71.1 (3.9 … 79.2) | 13.2 … 110.8 (7.1 … 139.8) |
| A1 upper arm from hanging ° | 54.8 … 86.2 (50.2 … 90.5) | 23.7 … 80.2 (16 … 93.9) | 28.5 … 122.5 (17.7 … 129.4) | 19.6 … 58 (12.3 … 68.8) | 11.4 … 78.1 (10.4 … 104.5) |
| A2 elbow bend ° | 119.7 … 146.1 (119.5 … 146.6) | 91.4 … 138.8 (53.3 … 145.4) | 13.8 … 128.6 (11.6 … 135.2) | 112.7 … 147.1 (111.7 … 149.9) | 16.6 … 134.4 (14.3 … 134.7) |
| TL trunk lean ° | 2 … 16.9 (1.3 … 17.8) | 4.7 … 40.9 (0.9 … 43.6) | 8.7 … 39.9 (3.6 … 48.2) | 2.1 … 32 (0.5 … 42.5) | 2.7 … 80.2 (1.2 … 81.7) |
| Hy hips height, cm | 92.8 … 97.6 | 66 … 94 | 95.2 … 98.9 | 76.1 … 102.7 | 47.3 … 110.3 |

| Measure | peek (1) | full cover (3) | prone (3) | crawl (3) | turn (3) | fall (4) | rise (7) |
|---|---|---|---|---|---|---|---|
| K1 straighter knee ° | 7.3 … 10.2 | 6.5 … 11.8 (6 … 11.9) | 10.8 … 29.2 (10 … 29.3) | 11.2 … 77.7 (8.3 … 85.3) | 5.3 … 39.9 (1.9 … 48) | 0 … 152.6 | 0 … 141.5 (0 … 152.2) |
| K more bent ° | 8.2 … 11 | 6.9 … 13.4 | 17.5 … 30.5 | 18.9 … 134.4 (18.2 … 143.7) | 11.9 … 68.7 (3.8 … 74.7) | 17.1 … 155.1 | 33.7 … 155.7 (24.5 … 160.2) |
| H1 head pitch ° | −27.3 … 30.8 | −4.9 … 5.2 (−5 … 5.5) | −65.3 … −32.5 (−69.6 … −32.1) | −58.2 … 36.2 | −35.2 … 4.3 (−40.6 … 7.8) | −10 … 31.6 | −10.3 … 39.7 |
| H2 head yaw on chest ° | 2.7 … 19.9 | 0.2 … 11 | 1.4 … 25.2 (0.1 … 32.2) | 0.4 … 31.1 (0.1 … 35) | 0.5 … 50.5 (0 … 64.1) | 0.1 … 92.1 | 2 … 97.7 |
| H3 head roll ° | 47.4 … 53.9 | 0.6 … 4 | 0.5 … 39.4 (0.1 … 43.2) | 0.1 … 28.8 (0 … 42.2) | 0.1 … 8 (0 … 14.7) | 0.8 … 55.7 | 1 … 80.7 |
| F2 heel lift, cm | 0 … 0.4 | −0.1 … 0.2 | −0.1 … 8 | −5.6 … 14.1 | −1.5 … 11.6 (−3.8 … 15.4) | −2.1 … 9.5 | −2.9 … 15.1 (−9.5 … 17.2) |
| F3w stance width, cm | 31.1 … 32.2 | 14.8 … 27.7 | 18.7 … 53.7 | 24.2 … 64.6 | 1.9 … 49.7 (0 … 52) | 0.2 … 75.4 | 1.3 … 46.1 |
| A1 upper arm from hanging ° | 41.5 … 47.6 | 12.5 … 17.9 | 69.7 … 129.3 | 38.7 … 116.4 (31.3 … 135.1) | 12.7 … 51.6 (11.5 … 54.7) | 7 … 124.3 | 10.9 … 117.6 |
| A2 elbow bend ° | 20.2 … 32.3 | 16.2 … 27.4 | 95.4 … 142 (95.1 … 149.4) | 81.9 … 157.1 (55.7 … 158.4) | 13.8 … 112.5 (10.6 … 119.2) | 11.5 … 143.6 | 20.3 … 125.4 |
| TL trunk lean ° | 38.9 … 48 (38.3 … 48.1) | 1.1 … 4.1 | 4.5 … 22.8 (from horizontal: lying) | 2.5 … 28.3 | 0.8 … 10.2 (0.1 … 14.1) | 2.9 … 97 | 4.8 … 93.3 |
| Hy hips height, cm | 97.9 … 98.1 | 92.2 … 105.6 | 5.9 … 8.2 | 6.8 … 28.7 (6.7 … 31.1) | 89.4 … 110.2 | 5.5 … 152.3 | 4.2 … 98 |
| TR turn rate °/s (0.3 s) | - | - | - | - | 82.6 … 169.7 (8 turns) | - | - |
| HL head lead over pelvis ° | - | - | - | - | 12.9 … 54.7 (8 turns) | - | - |
| FT release to impact, s | - | - | - | - | - | 0.48 … 0.67 (5 falls) | - |
| EL elbow bend at impact ° | - | - | - | - | - | 71.5 … 139.8 | - |

Actors: aim CMU 79, 80, 100STYLE; strike, unarmed ACCAD Male2, CMU 143 (men), 144, 141, 113 (women); strike, two-handed CMU 79, 80,
124 (sex not recorded); guard ACCAD Male2, CMU 144, CMU 13; dodge ACCAD Male2, Male1, Female1, CMU 77; peek 100STYLE (left and right
leans: the only free capture of a full-cover lean); full cover the standing holds of ACCAD Male1, Male2, Female1; prone and crawl
and turn ACCAD Male1, Male2, Female1 (turns: two guard turn-rounds, six walking turns of 78-189°); fall CMU 90 (an acrobat: a
fall on the face 0.53 s, a rug-pull backward 0.48 s) and the three ACCAD drops to prone (0.57-0.67 s); rise CMU 140, 77, 111,
113, 114, ACCAD Male2, Female1.

What it says:
- **Aim**: knees bent up to 34° are real (100STYLE's shooter), and so is a straight leg (CMU); the head is turned onto the stock
  15-33° and rolled 8-16° by every actor whose head can be read; the trunk leans forward 2-17° (R8's 10 ± 5°).
- **Two-handed strikes are not punches**: the arms rise far higher (A1 to 122°) and the elbows open (A2 down to 14°), the trunk
  bends 9-40° into the blow, and the batter's stance is wider (to 66 cm). Holding club strikes to the unarmed limits is the
  cause the standard named for strike's A1/A2 failures (§5.2 of the standard).
- **Peek and full cover** (one actor for the lean): the lean holds the trunk 39-48° off the vertical over feet 31-32 cm apart,
  knees near straight (7-11°), the head rolled with the trunk (47-54°); the hold before it is quiet standing.
- **Turn**: the head leads the pelvis by 13-55° (R32: healthy adults turn head-first); the pelvis turns at 83-170°/s.
- **Fall**: 0.48-0.67 s from release to impact (R24's 0.6-0.8 s for forward falls; the acrobat falls faster), the elbows at
  impact bent 72-140° (R24: about 129° of extension, i.e. a bend of about 51°, in a conscious forward fall; the drops to prone
  land on bent arms).

**Proposals for the gate's owner** (none applied; each limit the real actors' p98 and p2 where a lower bound applies, each cap
their max and min; quiet standing's limits never loosened for them; applied only while the game shows the state):
1. `aim` (long gun) replaces §7's provisional column: K1 ≤ 33.5 (cap 34.9), Kmax ≤ 37.2 (38.0), H1 −7.1 … +0.6 (−7.1 … +1.6),
   H2 15.7 … 33.3 (15.1 … 33.7), H3 7.9 … 16.3 (7.8 … 16.7), F2 ≤ 1.8 (1.9), F3w 23.4 … 44.7, A1 54.8 … 86.2 (50.2 … 90.5),
   A2 119.7 … 146.1 (119.5 … 146.6), TL ≤ 16.9 (17.8). `aim_pistol` takes the same legs and trunk (K1, Kmax, F3w, TL) and the
   standing head (no stock: H2, H3 as quiet standing).
2. `strike` per weapon class: unarmed as §7's strike column (the five actors here agree with it: K1 ≤ 85.8, A1 ≤ 80.2, A2
   91.4 … 138.8); two-handed: K1 ≤ 36.1 (39.3), Kmax ≤ 54.9 (57.6), F2 ≤ 15.1 (15.3), F3w 23.1 … 66.0 (22.1 … 66.4), A1 ≤ 122.5
   (129.4), A2 13.8 … 128.6 (11.6 … 135.2), TL ≤ 39.9 (48.2), the head as unarmed until a two-handed actor's head can be read;
   one-handed weapons: no capture holds one, so the unarmed limits hold the built one-handed clips (their bodies are captured
   blows) until one is captured.
3. `guard` as §7 (Male2, CMU 144 and 13 agree: K1 ≤ 68.3, H2 ≤ 49.1, A2 112.7 … 147.1).
4. New states: `dodge` K1 ≤ 122.6 (124), Kmax ≤ 127.9 (129.2), H1 −47.5 … +3.9, H2 ≤ 54.4, F3w ≤ 110.8 (139.8), TL ≤ 80.2 (81.7);
   `peek` TL 38.9 … 48.0 (38.3 … 48.1) over F3w 31-32 with K1 ≤ 10.2 (one actor: provisional), the head's roll with the trunk;
   `cover_full` (the hold) quiet standing's limits as they are, with C1 against the cover; `prone` Hy ≤ 8.2 (8.3), K1 10.8 … 29.2,
   A2 95.4 … 142.0, TL (from horizontal) ≤ 22.8 (25.9); `crawl` Hy ≤ 28.7 (31.1), A2 81.9 … 157.1; `turn` the head leading the
   pelvis (HL p2 12.9 > 0) and the pelvis at most 169.7°/s, stepping (F4 as standing); `fall` FT 0.48 … 0.80 s (the capture's
   0.48, R24's 0.8) with C1 and the soles at contact by eye; `death` C1 of the resting pose (no capture: physics); `rise` C1 as
   now, with K, A and TL bounded by the seven actors' caps (Kmax ≤ 160.2, TL ≤ 102.1).
5. The clips' own figures against these are in each v4 clip's `stance` (combat v4 `clip_qa.json`), for the same comparison as §7.

## 9. The upper arm's hang by build (2026-11-18; applied, the coordinator's decision on `docs/qa/arm_build_evidence.md`)

Standing, a man's A1 limit is **20 + 0.37·e** (the cap stays 28): e = max(0, his trunk's breadth at the hanging elbow − ANSUR
II men's median at his stature), held to 9 cm, the edge of the data. Women keep 20 until a woman's reference exists.
- **The breadth** is the game's own: each man's `TorsoProfile` (the body and what it wears) at the hanging elbow's height
  (the shoulder joints less the upper arm), 2·Rx. **The median** is 0.18588 of the stature (the median of waist breadth over
  stature among ANSUR II's 4,082 men, scaled to the stature as `docs/qa/body_geometry_audit.md` scales them: 33.5 cm at 180,
  34.2 at 184). Both are computed by the gate for each body and written to the verdict (`buildCm`).
- **k**, the outward arm per cm of breadth past the median, is the conservative end of the evidence. The evidence's centre is
  0.75° per cm (Cau 0.61, the clearance geometry 0.75, Shewhorak 0.86); its only formal interval is 0.43-1.29 (Shewhorak's).
  Quiet standing's A1 p98 rises by 0.87 of the geometry's rise, and 0.87 × 0.43 = 0.37.
- **Consistency:** the game's push raises A1 from the slim actor's 16.4° to 20.0-22.6° on the five broad men, a rise of
  3.6-6.2°. The rise the evidence predicts for real men that broad is 4.2-5.7°.
- **W3 is not changed:** no study shows heavier people swing further, and the frontal part is the push's (ArmClearance turns
  a walking swing toward the sagittal plane before it turns the arm out).
- **Code and hash:** `HumanMotionGateTests` (`A1PerCm`, `AnsurWaistShare`, `BuildMaxCm`, `Build`), a gate input (measures).
- **Sources:** `docs/qa/arm_build_evidence.md` (Cau et al.; Shewhorak; ANSUR II, Gordon et al. 2014).

## 11. Facing the target in a fight (2026-11-18; applied as FY1/FY2, the coordinator's decision closing a gate hole)

`tools/qa/calibration/facing.py` (numpy, the §8 loaders; `docs/qa/calibration_facing.json`): the pelvis's (hip joints' line) and
the chest's (shoulder joints' line) front against the target's line, + clockwise from above, the target read from the action:
the aim's gun line (main hand to off hand), the ready's own take's later median gun line over its frames before the gun comes up,
each blow's line (upper chest to the striking hand at its furthest, combat_states' strike frames, one run a blow).
- **Aim** (CMU 79_96, 80_03, 100STYLE Swat_ID): pelvis p2 … p98 45.3 … 60.4 (44.9 … 68.7), chest 56.3 … 76.5 (56.1 … 84.6); per
  actor pelvis p50 47.9, 49.7, 59.4, chest 69.6, 57.3, 63.9: every one bladed to his right of the gun line.
- **Ready, long gun** (CMU 79_96 for 1.83 s, 80_03 for 1.85 s before the raise): pelvis 22.4 and 41.9, chest 15.5 and 44.1, each
  nearly still. 100STYLE's actor walks and turns into his aim (81° off its line before it): no ready, left out.
- **Strike** (ACCAD Male2 jab, cross, hooks, body cross; CMU 143_23, 144_13, 144_20, 141_14, 113_13; 89 blows): pelvis −69.5 …
  +47.6 (−87.2 … +109.5), chest −64.4 … +50.4 (−80.3 … +99.0); a jab blades the lead side on (Male2's +74), a cross turns square
  or past (−1 … −37), hooks swing through.
- **Re-derived 2026-12-21 (the owner: "Re-derive the limit"; the main session's rulings the same day: the runtime pocket, and the
  ready follows)**: the gate measures FY1/FY2 against the target's direction (+Z, `HumanMotionGateTests` FaceTarget), the line the
  game aims along: from the butt in the shoulder pocket (§13: the main shoulder joint plus 8 cm ahead along the shoulders' level
  front, scaled by the body's hip height over 0.935 m; `Fighter.Pocket`, Fighter.cs:2363-2376) to the target. This section's target
  was the hands' line (main hand to off hand), 2.1-15.6° from the pocket line on these captures. Re-derived from the same captures,
  the same frames and the same reading (`facing.py`'s pelvis and chest lines, percentiles over the pooled frames), along the line from
  the pocket to the supporting hand: **aim** (606 frames: 168 + 138 + 300) **pelvis 38.3 … 57.4 (38.1 … 57.6), chest 53.4 … 66.0
  (53.4 … 69.3)**; **ready** (221 frames: 110 + 111, against the later aim's median pocket line, as before against its hands' line)
  **pelvis 14.7 … 39.2 (14.7 … 39.3), chest 7.8 … 41.1 (7.3 … 41.1)**. The same script reproduces this section's hands' line
  exactly, aim and ready (45.3 … 60.4 (44.9 … 68.7), 56.3 … 76.5 (56.1 … 84.6); 22.3 … 42.4 (22.3 … 42.5), 15.4 … 44.3 (14.9 …
  44.3)) (M1's `fy_q6.py`).
- **The line ended on the palm (2026-12-22)**: the ruling of 2026-12-21 is the line from the pocket to the supporting hand; the derivation ended it at the
  hand's WRIST joint, the game lays its gun through the supporting PALM (`Hand.Centre`: 0.55 of the wrist-to-knuckle length along the hand, 0.33 into the
  palm). Same captures, frames, percentiles and pocket, the palm on the capture's own hand rotation, the length 0.1049 of the actor's hip height (the 79
  bodies' mean): **aim pelvis 35.9 … 52.2 (35.7 … 52.4), chest 48.3 … 63.7 (48.1 … 66.7); ready pelvis 12.4 … 34.0 (12.4 … 34.1), chest 5.5 … 35.9
  (5.0 … 35.9)**. The same script gives the wrist's limits above to the digit. With the clip builder's palm (7.5 cm along, 2 cm in) the ready's floors are
  the same. The ready's floor is CMU 79_96's own rest (p2 12.42, p50 12.51), the actor of the game's ready (`tools/qa/calibration/long_gun_facing.py`).
- Not measured: a pistol's aim or ready, a two-handed weapon's ready (no capture holds one facing a known line).

## 12. The owner's answers of 2026-12-16: the crouch held, the working arm, the contact point, the throw's own limits

The owner's answers of 2026-12-16 (binding): "the crouch counts only once it is held (hips at or below 0.70 of standing height, as the calibration defines it)"; "throws get their own limits, measured from real throwing captures"; "each frame is judged by the working arm, max(L,R), as the limits were calibrated"; "a raised heel over a planted ball, and a pivot on the ball, are a planted foot. The ball is checked for sliding, not the ankle."

- **The crouch held.** §7's crouch is "hips ≤ 0.70 h0, hips moving under 0.2 m/s, both feet down"; the gate counted every frame of its
  crouch state, the way down included (K1 read 2-16° there against 16.7 … 147). The gate now counts a crouch's calibrated limits (K1, Kb,
  H1-H3, F2, F3w, A1, A2) only on the frames §7 calibrated them on, by its three clauses (`combat_states.per_frame`): the hips at or below
  0.70 of their standing height; the hips' height changing under 0.2 m/s (vertical, as `hv`); both feet down, each foot's lower sole
  point (heel or ball, rigid on the foot; on the foot's skin since 2026-12-21, `docs/PEOPLE_MOTION.md` §4) under 3 cm over the ground. Two readings differ only as the game must: h0 is the body's own
  standing hips over its soles (the bind pose; the calibration estimates its actor's as the take's p90, the takes starting or ending
  standing), and the speed is taken from the frame before (the calibration's central gradient needs the frame after). C1, F1, F4, WG1 and WG2 are not calibrated on held crouches and hold over the whole state; a crouch never held fails.
- **The working arm.** §7 and §8 take A1 and A2 per frame as max(L, R) (`combat_states.per_frame`), §3.1 pooled both arms
  (`measures.stand_measures`). A fight's A1 and A2 are now the frame's max(L, R); standing's stay pooled.
- **The contact point.** F1 reads the lower of the heel's and the ball's skin (the point that bears the weight); F4 the horizontal speed of
  the ball while it is the foot's lower end, else the heel's (raised toes), each point rigid on the foot bone (on the foot's skin since 2026-12-21, `docs/PEOPLE_MOTION.md` §4), down within 2 cm of its
  lowest in the state. Neither reads the ankle. A raised heel stays F2's.
- **The throw's own limits (PROVISIONAL: three takes, three actors, one woman; to be widened when more stepping throws turn up, as §7
  treated the aim).** The class rule was set before any take was measured (2026-12-18): the game's throw is a FULL throw, overhand at a
  distance with a step; anything else (a toss, a lob) leaves this band. It is judged on each take's own MOTION, alike for every
  candidate, because CMU's descriptions are wrong about its football takes (standing tosses): the release is the throwing hand's fastest
  speed (at least 3 m/s), overhand is the wrist over its shoulder joint at that frame, a step is either ankle 20 cm or more from
  where it was at the cut's start (a crow-hop counts). One throw per take: the combat set v4 S19 cut where it has one, else the game's
  own cut placed on the take's release (143_20's: 0.88 s before, 0.92 s after). Never the game's own throws (CMU 143_20, the men's;
  111_33, the women's). Measured by this document's method (`tools/qa/calibration/combat_states.per_frame`; each take at its C3D
  header's rate; a CMU head against the actor's own still start). Sources (CMU Graphics Lab Motion Capture Database, mocap.cs.cmu.edu,
  fetched 2026-12-16/18; release speed, the wrist over its shoulder at the release, step):
  FULL: 124_01 baseball pitch (sex not recorded; 11.1 m/s, +7.6 cm, 167 cm), 143_22 football throw (a man by his file's label, the
  men's game actor in another take; 3.9, +15.7, 62), 113_24 overhand throw with a rear-foot crow-hop (a woman; 3.6, +7.0, 48). 672 frames.
  TOSS / LOB: 124_02 (a pitch whose wrist is 15.5 cm under the shoulder at the release), 33_01, 34_01 (football tossed standing: wrist
  −42/−27 cm, feet 7/1 cm), 33_02 (run and jump: wrist −29), 34_02 (step 14 cm), 141_11 (16 cm), 141_28 (2.6 m/s), 124_12 (underhand
  toss); by what they are: 124_04, 124_09, 124_13, 141_10, 22/23 keys and wallet.
  Left out: 15_12 (its throw cannot be told from the basketball pass and lay-up in the same take).

| Measure | p2 / p50 / p98 (min … max) | the strike's, borrowed until now |
|---|---|---|
| K1 straighter knee ° | 0.0 / 28.8 / 60.4 (0.0 … 63.3) | ≤ 82 (89) |
| Kb more bent knee ° | 27.1 / 46.1 / 105.1 (24.1 … 113.1) | ≤ 90.5 (97.1) |
| H1 head pitch ° | −10.5 / +1.2 / +9.1 (−13.0 … +9.5) | −41.9 … +16.8 (−53.3 … +22.9) |
| H2 head yaw on chest ° | 1.3 / 18.3 / 111.9 (0.0 … 115.8) | ≤ 56.8 (65.9) |
| H3 head roll ° | 0.1 / 3.6 / 8.7 (0.0 … 9.2) | ≤ 22.1 (25.7) |
| F2 heel lift, cm | −1.3 / 0.5 / 7.1 (−3.2 … 11.3) | ≤ 13.2 (14.7) |
| F3w stance width, cm | 4.8 / 16.5 / 88.7 (0.2 … 90.4) | 16.4 … 83.2 (1.3 … 90.5) |
| (A1 working arm °, not held) | 10.1 / 50.4 / 109.0 (9.7 … 119.7) | - |
| (A2 working arm °, not held) | 22.8 / 75.7 / 142.3 (21.4 … 144.0) | - |

The throw's limits: K1 ≤ 60.4 (63.3), Kb ≤ 105.1 (113.1), H1 −10.5 … +9.1 (−13.0 … +9.5), H2 ≤ 111.9 (115.8), H3 ≤ 8.7 (9.2), F2 ≤ 7.1 (11.3), F3w 4.8 … 88.7 (0.2 … 90.4), the strike's measures with the throwers' own values (the arms, thrown about, stay unheld).
The pitch (CMU 124_01, 288 of the 672 frames) sets the long stride and the head held on the target while the chest turns.

**Against published throwing** (cross-check, not adjusted): professional pitchers (Oi, Yoshiya, Slowik, Diffendaffer, Takagi, Tanaka,
Nobuhara & Fleisig 2019, Orthop J Sports Med 7(2):2325967119825625, Table 2; 19 Japanese and 19 American) stride 86 ± 5 and 82 ± 6 % of
height (ankle centres at lead foot contact), lead knee flexion 48 ± 9 and 45 ± 10° at foot contact, 45 ± 16 and 38 ± 13° at release.
The three takes: lead knee 60, 34, 42° at contact and 56, 37, 36° at release, inside those ranges; the strides 63, 21, 31 % of height
(stature estimated from the skeleton), SHORTER than professional pitchers' (flagged, not adjusted). The published set is maximal-effort
professional pitching, so a shorter stride on recreational and combat throws is expected; this is a note, not a reason to change the
band. No grenade-throw kinematics were found in the time.

**Its weight on the gate**: the game's throws as the whole-cast verdict of 2026-11-28 measured them (79 people, 553 throw cells of the
legs and head) fail 50 cells by these limits (F3w 25, H3 25), 79 by the strike's borrowed ones (F3w); on the 15 picked people (values
of 2026-12-04, measures unchanged since) 21 (all women's: F3w 9, the feet passing under 4.8 cm; H3 9; F2 3) and 15.

## 13. The long gun's aim elbow from real shooters (2026-12-18; applied, the owner's answer as ruled)

The aim's A2 (the elbow's bend, judged as the working arm, max(L, R)) was §8's three actors' (119.7 … 146.1, caps 119.5 …
146.6), whose hands mimed a gun. It now comes from real shooters holding a real rifle: Wan Din & Rambely 2012 (ISBS Proc. 30,
339-342): ten male military trainers (31 ± 6.2 y, 166.3 ± 5.9 cm, 71.6 kg), an M16 (4 kg, unloaded), the standing aim, Vicon
with 39 markers (Plug-in-Gait), 50 Hz. Table 1, at the shot: the trigger (right) elbow 118 ± 8.63° of flexion, the support
(left) 103 ± 10.62. Their elbow angle is flexion from full extension (0 straight), the same angle as the gate's A2.

- **Limits**: the trigger elbow's normal p2/p98, 118 ∓ 2.054 × 8.63 = **100.3 … 135.7** (the paper gives the mean and SD
  only). The two arms are tied by one rigid rifle, so their elbows correlate highly (rho). The gate judges a fight's A2 as
  max(L, R). Its p2 by Monte Carlo (seed 20261218) is a sensitivity only, not used to choose: 100.3 at rho 1, 100.8 at 0.5,
  102.9 at 0; the p98 is 135.7-135.9.
- **Caps = the limits**, 100.3 … 135.7.
  - The upper: Figure 2 is clipped at its top (122.4), so nothing above it can be read, and none is invented.
  - The lower: Figure 2's right-elbow points are not Table 1's variable (the trigger elbow at the shot). The caption reads
    "angles for all subjects during aiming phase". The text combines 60 frames of every trial: the first 30 are the getting
    ready, and the aim comes at 0.69. The points read off the vector figure are time series: 293 points over 59 time columns,
    at most 6 in a column (not 10 shooters, 30 shots or 45 trials; the rest run off the clipped top). So its lowest point
    (97.7) is not a shooter at the shot, and the lower cap stays the limit.
- **Each body's band** (the paper's is its mean actor's: a man of 166.3 cm with an M16):
  - A rigid rifle fixes the distance d from the shoulder joint to the grip, so each body's trigger elbow bends by its own arm.
  - d from the actor: Drillis & Contini 1966's segments at 166.3 cm (upper arm 0.186 H = 30.93 cm; forearm 0.146 H = 24.28;
    hand 0.108 H = 17.96) and the grip's place in the hand from ANSUR 1988's men (Gordon et al. 1989: wrist to the centre of
    grip 6.97 cm over hand length 19.38 cm = 0.360). That gives elbow to grip 30.74 cm, and 118° of flexion puts the grip
    **d = 31.76 cm** from the shoulder joint. A grip share of 0.30 or 0.42 would give 31.23 or 32.33.
  - Each body: its own upper arm (shoulder joint to elbow), and its elbow to its own grip point on a straight wrist, both from
    its bones. The grip point is the game's `Hand.Centre`, the handle's axis in a closed hand: 0.64 of the wrist-to-knuckle
    length from the wrist, about 0.36 of a hand, ANSUR's share.
  - Its flexion θ at d comes from the law of cosines; its limits and caps move by Δ = θ − 118
    (`HumanMotionGateTests.AimDelta`; held on synthetic arms by `MotionGateRuleTests.TheAimsElbowMovesWithEachBody`).
  - The game rifle's own distance is never used: with it the check would be the IK's own.
  - An arm that cannot reach d is reported and its cell fails; it is never clamped.
  - For a body that is the actor scaled, Δ is about +0.4° per cm of stature (150 cm −7.6, 163 −1.4, 176 +3.8, 185 +6.8).
    The cast's own (`TheAimBandMovesWithEachBody`, test-results/aim_shift.json, 2026-12-18): every man's arm is the same bones
    (upper arm 28.6 cm, elbow to grip 33.2), θ 118.7, **Δ +0.7** (54 men); every woman's the same (25.3, 30.0), θ 110.5,
    **Δ −7.5** (25 women); every arm reaches d. The cast's bases share one skeleton a sex, so the move is in effect by sex:
    men 101.0 … 136.4, women 92.8 … 128.2 (caps the same).
- **A1 stays §8's**: the paper's shoulder flexion is sagittal, not A1.
- **The rifle's difference**, noted and not folded in: the M16's length of pull and grip place, against the game's long guns
  (butt to main grip 0.29 m `rifle_auto`, 0.30 m `rifle_bolt`, 0.17 m `shotgun_sawn`).
- **Women**: no shooter data. The same band, moved by each woman's own arm.
- **The game's hold** (`Fighter.AimHold`):
  - The butt sits in each body's own shoulder pocket: 8 cm ahead of the main shoulder's joint along the shoulders' front
    (the middle of the 6-10 cm a stock resting there lies ahead of it), level with the joint. It is not moved across the
    shoulder: no measure of the pocket's place across the shoulder was found.
  - The gun lies on the line from the pocket to the target. The main hand's palm reaches its grip by IK, in the take's own
    elbow plane, and the off hand goes on grip_off.
  - Only near the aim: fully within 12° of the target, none past 24°, so the raise and the lower stay the take's.
  - The gate logs the butt's distance from the pocket for each person ("HumanMotionGate stock"). It is a check, not a
    measure.

## 14. The foot measures' limits against the owner's answers of 2026-12-21 (information; not applied)

The owner's Q1 (a swinging foot leaves the feet's slide and height) and Q4 (contact read on the foot's skin) change how the gate
reads F1, F2, F4 and F5 and the crouch's "both feet down". Where a limit of theirs came from captures, it was re-derived by the
calibration's own scripts on the same captures (local copies; the loaders' folders pointed at them, nothing else changed):
- **Reproduced exactly first.** `combat_states.py` gives back `motion_calibration_combat.json` whole (14 state pools, 38 trial
  rows); `throw_states.py` gives back `calibration_throw.json` whole; `combat_v4_calib.py` gives back §8's tables (416 numbers),
  except `rise` (one take of seven, CMU 111_06, not on hand; rise holds only C1) and `fall`'s FT (the table quotes the falls' own
  values, two decimals). Every capture-derived F2 limit is reproduced: guard ≤ 9.8 (14.4), n 2191 frames; strike ≤ 13.2 (14.7),
  2411; crouch ≤ 17.1 (17.2), 857; aim ≤ 1.8 (1.9), 606; two-handed strike ≤ 15.1 (15.3), 356; dodge ≤ 6.6 (10.5), 988; throw
  ≤ 7.1 (11.3), 669.
- **Q4 cannot be re-derived.** The captures have no skin: the calibration reads rigid heel and ball points as their stand-in
  (`measures.py` :13-17). That reading enters F2 in every state (the heel over the ball, `combat_states.py` :82-85) and every
  limit of the crouch, whose frames are chosen by both feet down on those points (:82, :91, :99; the gate's hold: K1, Kb, H1, H2,
  H3, F2, F3w, A1, A2). No capture gives the skin's reading, so no limit is derived for it; these limits stay as calibrated. The
  guard's and the strike's frames are chosen by the same "both feet down", but the gate reads no contact there.
- **Q1 alone, for information.** The same scripts with F2h counting a foot only while it is planted (`measures.contacts`, the
  rigid points as the calibration reads them): guard ≤ 6.5 (14.2), n 2074; strike ≤ 12.2 (14.6), 2383; crouch, aim and the
  two-handed strike unchanged; dodge ≤ 6.0 (8.0), 982; throw ≤ 4.9 (6.6), 666. Not applied: the gate reads these feet on the skin.
- **Not from captures.** Standing's F1 (−1.5 … 2.5, cap −3 … 4), F2 (±2, cap ±4), F4 (mean ≤ 3 cm/s, ≤ 2 % over 10) and F5 (mean
  ≤ 0.12) are sourced (`docs/PEOPLE_MOTION.md` §2.1) and §4 found F1, F2 and F5 not calibratable on a skeleton; the fights borrow
  standing's F1 and F4. Nothing to re-derive.

## 15. A blow's elbow and a step's landing, from fourteen more fighters (2026-12-26; applied, the owner: "apply best practice")

**Who.** Szczesna A, Blaszczyszyn M, Pawlyta M (2021), Optical motion capture dataset of selected techniques in beginner and advanced
Kyokushin karate athletes, Sci Data 8, doi 10.1038/s41597-021-00801-5; data figshare 10.6084/m9.figshare.12315629.v1 (Karate.zip, file
24601187, **CC0**), published 2021-01-11, fetched 2026-12-26 by `tools/qa/calibration/karate_fetch.py`: 56 takes of 14 people (B0367 to B0380), the
first session's techniques E01 and E02, both blows of the hand (read off the motion: the hand passes 5 to 9 m/s, the ankle no more than 4).
**Transformations.** The marker files' own joint centres and foot markers, 200 Hz, gaps bridged straight, read at 60 frames a second, millimetres to
metres. **Measures.** The gate's own, by `tools/qa/calibration/karate.py`; every number below is in `motion_calibration_karate.json`.

| Working arm, p2 … p98 (min … max) | A2 elbow bend ° | their own p98 over today's 140.5 | A1 upper arm ° | over today's 88.5 |
|---|---|---|---|---|
| §7's strike (a hand over 2 m/s, both feet down), 4,775 frames | 42.3 … 155.4 (19.2 … 161.0) | 12 of 14 | 27.8 … 90.4 (12.6 … 124.9) | 6 of 14 |
| the whole blow, half a second each side of the hand's peak, 10,434 frames | 105.9 … 155.2 (64.6 … 161.3) | 12 of 14 | 23.6 … 88.8 (14.2 … 101.6) | 7 of 14 |
| §7's guard, 4,907 frames | 119.6 … 148.4 (111.3 … 157.9) | 9 of 14 | 21.2 … 63.2 (14.3 … 71.1) | 0 of 14 |

**The elbow, applied:** a blow's A2 **100.4 … 149.3 (41.1 … 161.3)**, until now 83.9 … 140.5 (41.1 … 145.7). 100.4 and 149.3 are the p2 and p98 of
these people pooled with §8's over the same moments, as first read on 2026-12-23 and put to the owner; that pooled reading's other captures are not on
hand, so it is not reproduced here. It is the stricter of the two readings: these fourteen alone give 155 by either row. The cap below stays; the
cap above is their largest single frame. **Not applied:** the arm's height, A1. Its p98 here is within 2° of today's 88.5, on either side of it by the frames
taken, so it stays, and a blow of the game that lifts the arm past it is the game's to mend. The guard's own A2 (≤ 146.9) stays too.

**A step's landing.** F4 was written for a foot that stands (`docs/PEOPLE_MOTION.md` §2.1: mean ≤ 3 cm/s, at most 2 in 100 frames over 10). A state of a
fight that holds one real step breaks it on the step's own ends, because a foot that has touched down is still coming to rest. These people's steps (the foot leaves the
floor and comes down over 8 cm away, then stands for a third of a second or more), counted in frames of a sixtieth still over 10 cm/s while planted by the calibration's rule:

| | n | p10 | p25 | p50 | p75 | p90 | p98 | cm gone in them, p50 / p90 / p98 |
|---|---|---|---|---|---|---|---|---|
| landing | 123 | 3 | 4 | **5** | 7 | 9 | 18 | 4.0 / 6.3 / 17.0 |
| before lifting | 103 | 1 | 2 | **3** | 5 | 7 | 12 | 1.9 / 3.9 / 8.4 |

Gait research reads the stance the same way: foot-flat is a phase of its own between the landing and the heel's rise, not the whole time of contact (Mariani et al. 2013).
**Applied:** in a fight's states F4 leaves out the first 5 frames after such a step lands and the last 3 before one lifts: the medians, so half of the real steps would
still have frames counted. F4's limit does not move, nor does it anywhere outside a fight. A foot that slides on after those frames, one that only
flickers off the floor and one dragged along it are read as before.

**What these numbers are not.** One dataset, one style (Kyokushin), blows of the hand alone, sex not used; the joint centres are the marker model's, not a game skeleton's.

## 10. Sources

- Mariani B, Rouhani H, Crevoisier X, Aminian K (2013) Quantitative estimation of foot-flat and stance phase of gait using foot-worn
  inertial sensors. Gait Posture 37:229-234.
- Winter DA (1992) Foot trajectory in human gait: a precise and multifactorial motor control task. Phys Ther 72:45-56
  (minimum toe clearance 1.29 cm). https://consensus.app/papers/details/w:233e28a0-4591-4a8b-9b7e-0ceb2f9be716/
- Moosabhoy MA, Gard SA (2006) Methodology for determining the sensitivity of swing leg toe clearance and leg length to
  swing leg joint angles during gait. Gait Posture (1.9 ± 0.5 cm). https://consensus.app/papers/details/w:4f522819-0bae-41e2-baee-229d4a739b24/
- Bogen BE et al. (2018) The walk ratio: invariance across walking conditions and gender. Gait Posture.
  https://consensus.app/papers/details/w:b3bac4f4-7544-4100-93ce-66788abe24a2/
- Frimenko RE et al. (2015) Interactions of sex and aging on spatiotemporal metrics in non-pathological gait: a descriptive
  meta-analysis. Physiotherapy. https://consensus.app/papers/details/w:beb096ad-1f83-4f28-9cf7-b66177101f69/
- Suner-Keklik S et al. (2023) Gender differences in gait parameters of healthy adult individuals. J Basic Clin Health Sci.
  https://consensus.app/papers/details/w:895f735b-41d2-497b-9fea-b3e8cdaf7ec0/
- Bohannon RW, Williams Andrews A (2011) Normal walking speed: a descriptive meta-analysis. Physiotherapy 97:182-189.
- Kendall FP et al. (2005) Muscles: Testing and Function with Posture and Pain, 5th ed. (`docs/PEOPLE_MOTION.md` [16]).
- Drillis R, Contini R (1966) Body segment parameters (segment lengths as shares of stature).
- Wan Din WR, Rambely AS (2012) A shooter's posture in handling a rifle while aiming at a target in standing position. ISBS
  Proc. 30 (Melbourne) 339-342. https://ojs.ub.uni-konstanz.de/cpa/article/view/5344
- Gordon CC et al. (1989) 1988 Anthropometric Survey of U.S. Army Personnel: Summary Statistics, Interim Report (wrist-center
  of grip length, hand length; men N 1,774, women N 2,208).
- CMU Graphics Lab Motion Capture Database, mocap.cs.cmu.edu (the FAQ's units; the subject index's frame rates; each trial's
  C3D header, 1 KB read, for its capture rate: 60 fps for 77, 79, 80, 106, 141, 143, 120 for every other trial used, which
  confirms §2's gravity fits).
- ACCAD Open Motion Project, accad.osu.edu (CC BY 3.0; the subjects' take lists).
- 100STYLE: Mason I, Starke S, Komura T (2022) Real-time style modelling of human locomotion via feature-wise transformations
  and local motion phases. "The 100STYLE Dataset - Ian Mason", CC BY 4.0. https://www.ianxmason.com/100style/
- The combat standard's references (docs/COMBAT_ANIMATION_STANDARD.md §7): R7 Brown et al. 2018 (stance and shooting), R8 Mishra
  et al. 2026 (isosceles baselines), R24 Borrelli et al. 2023 (fall timing and arm extension at impact), R32 Leveridge et al.
  2026 (head-first turning).
