# Gate batch 10: what batch 9 leaves, the children, and people who sit

Begun 2026-12-28 23:02Z over batch 9's measured tree (`docs/qa/batch9_rules.md`: 15 of 71,961 cells, 2 of them everyday; `main` 104 and 3). Batches 7, 8 and 9 land inside it. No limit and no measure is changed in it.

**What is in it** (each part's rules and readings: `docs/qa/picks/`). A part on trial goes in only if all its rules hold; one that does not is struck out here with its paper named.

| Part | What it changes | Where it stands |
|---|---|---|
| the three children (V175) | bodies of the library's own for those written as 9 to 13, measured by the adults' limits; the cast is 82 | in; 1 of their 1,185 everyday cells fails (Female_Child_01's arm under her cape, 0.55 cm) |
| the long gun coming down (lower8, B) | the gun goes out ahead from the first frame of its way down while the elbow finds no clear way | in; closes both men's cells on all 79 |
| the crouch's standing foot (feet28, C) | it turns about the point of its toes it stands on | in; closes both men's F4 |
| the shoulder cape (cape12) | the arm reads a cape never less than before and hangs no further out for it than 19 degrees | on trial |
| the club's held arm (turn3, H) | the points of the arm go as its skin does | in; all five rules hold on all 79 (Construction_Male_03's crouched hold 0.58 to 0.0 cm, nothing opens, 0.03 % dearer); that it closes the cells after a throw no trial has shown |
| the long gun's kick (kick2, K) | the kick moves the body back and turns the trunk, by a measured shooter's shares | in: all six rules hold |
| getting up from a fall (getup10, P or PG) | the physics gathers the lying body before the animation has it | on trial |
| sitting down, sitting, getting up (V208, sit5) | feet planted, the pelvis on the seat, hands on one's own thighs; a new state of the gate for everybody, on a chair and on a stool | on trial |

**What batch 9 leaves, and what is to close it**

| Cells | Set | Closed by |
|---|---|---|
| 2 | C1 at ease, an arm in the side of a shoulder cape (Construction_Male_05, Female_Adult_02): the everyday ones | cape12 |
| 2 | C1 the long gun's way down (Medical_Male_02, Male_Adult_07) | lower8 |
| 2 | F4 into cover from the fists (Male_Adult_10, Sports_Male_04) | feet28 |
| 2 | C1 aiming a burst (Medical_Male_02, rel_MA15s) | kick2 |
| 4 | C1 the club in the crouch and after a throw (Construction_Male_03, Business_Male_05, cap_MA17k, rel_MA21pk) | turn3 |
| 3 | C1 getting up from a fall, by the chance of the fall | getup10; without it about 2 of 79 falls show it in any verdict |

**What it lands by** (written before its verdict is sent, and not changed after it):

1. The total falls below 15 over the cells batch 9's verdict has, and more than 6 failing in all is found first, one by one, before anything lands.
2. The everyday states fall below 2 if any key comes out worse than in batch 9's verdict; at 2 they may stay only if none does. The new states (the children's, sitting) are read apart as well: a cell that fails there is listed by name whatever the count.
3. The waived keys: C1 `combat:lower` is due and has to be back at 1 or under. C1 `combat:aim` (0), `combat:after_throw` (2) and `combat:rise` (0) are due with the verdict after this one and are expected back in this one, the last by chance unless a form of the getting up is in.
4. Every key that comes out worse is listed in `motion_waivers.json` with its cause, or as unknown.
5. The parts' own tests pass, `CombatMotionPlayTests`, `ClearanceJobTests` (with two people in a cape), `HeldSkinTests`, `LayersHideTests` and `SittersTests` pass but for what `failing_tests` lists, the editor's tests pass but for the same, every test's own result is read, and the app builds from this tree.
6. The clothes' data are built once, after the last change to what they are stamped with, and `stampcheck` finds none out of date before the verdict is sent.
7. `npm run check` on the full checkout says no more than that the gate is red, or nothing.

**Batch 9's own two results that came after its paper was written:** its app builds (run 52385615462, 2026-12-28 22:45Z). The editor's suite (run 52389302481, ended 2026-12-28 23:51Z, every test's own result read): 965 passed, 5 skipped, 1 failed, `CombatHarnessTests.ADecisionIsQuick`, which `failing_tests` lists.
