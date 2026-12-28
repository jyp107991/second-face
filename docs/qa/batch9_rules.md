# Gate batch 9: the club in the women's hands, one jacket's sleeve, and garments that are whole

Begun 2026-12-28 over the joined tree of batches 7 and 8 (`docs/qa/batch7_rules.md`), while that tree's last tests ran. No limit and no measure is changed in it.

**The joined tree lands inside this batch and not before it** (2026-12-28 14:20Z). Its verdict stands at 30 of 71,961 and its app builds, but the editor's own suite on it (run 52291278175) has three failures that are not listed as known, and by the waiver policy tests stay green: the bodies' skin data were built before the last change of `ArmClearance.cs` (two tests; this batch's clothes build makes them anew, and its own verdict is read on them), and the record of standing feet still named seven clips no state has played since batch 4 (made again by its tool; 77 pools and 140 members, the ones the bake formed before, so no foot changes). What `main` is compared with is therefore batch 6's verdict: 104 cells, everyday 3, C1 `combat:cover` 5, C1 `combat:lower` 1.

**What is in it** (each part's rules and readings: `docs/qa/picks/`)

| Part | What it changes | Read on | What it closed there |
|---|---|---|---|
| the sleeve's edge (sleeve2, D) | the arms' clearance reads a sleeve where its cloth is: the points of an arm that lie just above the line from which the gate counts are kept clear too (`BodySkin.SleeveLow`) | the four people it touches | 7 of one woman's 7 contacts outside the blow |
| the women's two-handed blow (club16, U6) | it stops where it lands, as the men's does since batch 7: back to the guard from 0.63 of the take; it lands on its twentieth picture (0.667 s); the club is 6 cm higher in a woman's crouch | the 25 women | 11 of 11 |
| the club's elbows (club16, U6 and W45) | the plane of an elbow is looked for 45 degrees to either side and not 30 | all 79 | 2 of the men's 4 |
| what hides what (strips3, necks2) | what is worn over hides what is worn under, by the order in which people put clothes on and not by which cloth is the thicker (`RbLayerSet.Over`); webbing and belts are cut along their own lines; a scarf's top edge is one ring | all 79, the clothes built anew | no measure reads it: straps, belts and scarves with holes (V187, V98's neck) |
| six dye masks (V195) | cloth that was dyed as skin, and skin that was dyed as cloth, on six bodies' cuffs and knees (`tools/unity/people/rb_marks.py`) | their pictures | no measure reads it |

**The thirty cells of the joined tree's verdict, looked up one by one in the parts' trials** (the form that goes in against the same people without it):

| Set | Joined tree | Left by the parts |
|---|---|---|
| C1 the two-handed club's blow, the women | 9 | 0 |
| C1 into cover with the club and up again | 9 | 1 (Construction_Male_03) |
| C1 after a throw with the club | 2 | 0 or 1 (cap_MA17k: one frame of 271; it read nothing in the trial, with and without the form) |
| C1 one woman's step back, and her ready | 4 | 0 |
| C1 the long gun's way down | 2 | 2 (a record of their poses runs: `docs/qa/picks/lastrec2.txt`) |
| C1 at ease, an arm in the side of a shoulder cape | 2 | 2 (cape pick 9 asks whom a cape fits) |
| F4 two men's feet into cover from the fists | 2 | 2 (a record of them runs: `docs/qa/picks/lastrec3.txt`) |
| all | 30 | 7 or 8 |

Two more may be there. Construction_Male_06 in cover with the club read 0.69 cm in the club's trial, with and without the form, and is not among the thirty. rel_MA15s aiming a burst opened in the strips' trial (0.48 to 0.54 cm; most likely his forearm on webbing that is whole now, not shown).

**What it lands by** (written before its own verdict is sent, and not changed after it):

1. About 8 cells fail; more than 12 is found first, before anything lands.
2. The everyday states stand at 2 or under, and none opens there. (By the waiver policy they must fall if any key comes out worse.)
3. The two waived keys: C1 `combat:cover` back at 5 or under (about 1), and C1 `combat:lower` at 2 or under, due back at 1 with the verdict after this one.
4. Every key that comes out worse is listed in `motion_waivers.json` with its cause, or as unknown.
5. The rules' tests pass, `CombatMotionPlayTests`, `ClearanceJobTests` and `LayersHideTests` pass but for what `failing_tests` lists, the editor's tests pass but for the same, and the app builds from this tree.
