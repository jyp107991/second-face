# Progress log (spoiler-free) — READ FIRST, every session

This file is the single source of truth for where the project stands. Update it, run `npm run check`,
commit and push after every step. Another model with no memory of past sessions must be able to continue
from here without guessing. Story-sensitive detail lives only in `story/` (never here).

## 0. How to resume
1. Read this file top to bottom, then `CLAUDE.md`, `docs/DESIGN.md`, `docs/WORLD.md`, `docs/ROADMAP.md`,
   and everything in `story/` (secret; never quote to the owner).
2. Find the first unticked step in §2/§3 below (steps are ordered). Its line says what it is and, where
   needed, how to do it. "Half-finished work" (§5) says what is mid-flight.
3. Work in small steps (≤ ~1 h). After each: `npm run check` → tick/update here → commit → `git push origin main`.
4. Visual work needs the dev server: run `npx vite --port 5173 --host 127.0.0.1` as a **background task
   with the longest timeout** (it dies after 2 h; restart it). Headless Chromium is ~2 fps (swiftshader):
   fine for screenshots and draw-call counts, useless for frame-time; measure frame time on a real device.
5. Render QA scripts (Playwright, node) are in the session scratchpad and may be gone — recreate from
   `tools/qa/` (committed copies, see §4) when needed.

## 0a. STOPPED BY THE OWNER, 2026-12-31 ~07:24 UTC, until they say to go on; ONE EXCEPTION, the same morning: the eleven women who can join or be loved are redesigned ("The eleven women" below)
**Do no work on the game until the owner says to go on** ("make note of where build stands and what it outstanding until fully playable complete v1, then pause build until further notice as i have other things to use usage
for"). No runs, no batches, no check-ins. The one exception of 2026-12-29 (the faces, hair and designs of the important characters) **ended on 2026-12-31: "stop all work, mark it on the master to do list after saving progress".** Nothing is running: the data build then under way (run 52922758332) was cancelled. This stands above CLAUDE.md §0 rule 6 ("never stop the work") until they lift it. When they do, follow "The one list" below, from A; the faces and hair are E's first item, "Where the faces and hair stopped" further down says where to take them up. Ask the owner which of the two comes first if they have not said.

### Where the build stands
- **Gate: red, 104 of 71,961 cells on `main`** (verdict of 2026-12-28 03:00 UTC, 3 of them everyday). `wip/batch9` (7f3c2ad3) holds a whole-cast verdict of **15**, 2 of them everyday. It is not landed: by the waiver policy it goes in only
  together with batch 10. No build has gone to the owner while the gate is red.
- **The game itself is written and joined on `wip/next4-b10` (6482b0f5), not on `main`:** the story from the opening to every ending (64 maps, 1,375 conversations, 126 quests), fights, trade, camp, perks, bionics, jobs, ruins,
  saves, sound, all pages, the endings. Its story stretches all passed in Unity on 2026-12-28. Findings and what each needs: `docs/qa/v1.md` ON THAT BRANCH (V1 to V216).
- **Batch 10 is `wip/batch10b` (142041b8)**, built over batch 9: the three children, the long gun's lowering, the feet out of cover, the club's turn, the gun's kick. Its landing lines: `docs/qa/batch10_rules.md`.
- **An early test build was offered on 2026-12-28 21:05 UTC** (the game as it stands, with its known faults, before the gate is green). The owner has not answered. Only their yes lifts the lock for that one build.

### The one list to v1 (2026-12-29; everything, in the order of work; it stands over the orders of the two lists after it, which hold the details)
A. **Enemy AI** (`COMBAT_AI.md`, steps 1 to 4; Rust Dogs and wardens first). L
B. **Finish and join:** sitting, getting up, capes, cloth, heads, children; batch 10; the game's branch into `main` (items 1 to 7). M, hard to foresee
C. **The open world and immersion, one block over the whole map** (**§2n stands over all that follows: one street of Old Market first, shown to the owner; the square grid stays; 12 people near; about 18 of the 64 maps in full care, the rest clean; 16 written places; zoom 6.5 to 45 m**; a card for a place and the measure against ATOM, which we do not yet pass: §2m; `OPEN_WORLD.md` §2g; the owner, 2026-12-29: "should be done together not spaced"): the land at 9.6 x 6.4 km; **every place laid out again from ways and plots instead of rectangles, at a phone's cost (§2i)**, **with buildings of this world, rich and poor mixed in Meridian, all alike in Halcyon, to the scale of people (§2j)**; **§2k (its review) stands over all of these: one street of Old Market is the gate, turned houses and cut-away houses are engine jobs of their own, people are counted by the picture**; **§2l: the look follows wealth: calm futuristic buildings for the rich, today's America in four states of decay for the poor, hand-built wood for the poorest**; the regions' look, weather and rules, seeing far; **the two great cities made into cities (§2h)**, 40 written places, the towns; people, meetings on foot, what is remembered, animals; poker, six named quarry, cage fighting; the first hour made clear, its fight that restarts. L, the largest
D. **Balance, weapons, armour, loot, once, on the finished world** (`BALANCE.md`, then `ITEMS.md`), with teachers and manuals, what enemies carry (`COMBAT_AI.md` step 5), what exists put where it is earned. L
E. **Characters: no cliff in depth, over everybody (`CAST.md` §9 and §10 stand over what follows; talk in proportion, nobody is the chosen one; the words and the order are in §10h; how dialogue is written, how long it may be, and what narration leaves to the picture: `DIALOGUE.md` (main story and opponents are cut first: 58 % of the opponents' texts are over 60 words); **12 companions and 16 loves with their own reasons and their own will, how deep it gets made by who the player is, did and says: `COMPANIONS.md`, some 103,000 words and an engine part (M) on top;** **their faces first (the owner, 2026-12-29: "fix the important characters right now"), STOPPED 2026-12-31 by the owner, unfinished: where it stands and the next steps are in "Where the faces and hair stopped" below, which stands over the states that follow. State of 2026-12-30 00:45 UTC, all of it on `wip/main-faces`, nothing on `main`: 120 people of our own, each one whole head of the library or a face the owner kept, with the hair it was photographed with (40 for the people who matter, the eleven Black faces the owner kept among them; 80 for the towns; `data/owner_kept.json` and `tests/owner_kept.test.ts` fail while a kept one is missing); 470 named people deal some 150 faces, at most five to a face, never two in one town. Seen in the game's own pictures (run 52641867038): soft hair edges work. Mended since and still to be seen there: heads without corners (all 120), the hair the map left out on 16 heads (the back of it shone like glass, Paloma's worst), sitting depths. Open: a dark spike under one townsman's chin (own_P26). **The library's haircuts are rejected by the owner (2026-12-30: "these are middle aged suburban haircuts, not modern or young or cyberpunk/postapocalypse"), dyed or not. Nothing is bought (owner, 2026-12-30); new cuts are made with our own tools, study first, in the artists' order: a skull of real size, the shape in grey, the hairline, dense hair, strays (`tools/unity/people/hair/README.md`, "How a new haircut is made"), on the trial branch `wip/made-hair`: 23 heads have one, and what fails the owner's bar in the game's own pictures comes out again.** **State of 2026-12-31 05:00 UTC, on `wip/made-hair` (3c1fc17e; everything about it, each way that lost included, is in that branch's `tools/unity/people/hair/README.md`): most of the 120 have a cut of their own; braids, twists, locs and crops stand at 3 to 3.5 of 5 with fresh readers, loose hair at 2 to 2.5, and four other ways of building it read worse or no better (out). The owner is asked whether loose hair is good enough for v1 or is worked on until it is closer to Cyberpunk: no answer yet. Seen in the game (run 52901206633): long hair lies right behind, five townsmen have a face of their own, three loves look nearer their written age. Not yet seen there: crowns closed on nine heads, own_F2's hair laid over their vest, a layer without folds taken off five people (`RbWritten.cs`: npc_kn_dace, npc_th_02, npc_hs_01, npc_wh_02, npc_rc_10). (Its data build and pictures are done since.) When everything on the list below is through, `owner_kept.test.ts` names the cuts that passed and the branch joins `wip/main-faces`. Before it can land:** the people's gate has not measured the new bodies, nor has `npm run check` run on them; two old fight-AI tests fail there since `wip/next4-b10` (`ADecisionIsPureAndTheIntentIsTrue`, `ThousandsOfFightsKeepTheHardRules`: they go with A); each own body is some 3 MB in the app (120: some 360 MB), so bodies must share their textures (I); **seven kept faces and twelve town faces come from Ava-256, whose licence forbids commercial use: to be replaced or licensed before the game is ever sold** (`COMPANIONS.md` §2, CLAUDE.md §2);** **replies that fit who the player has become, and moods for everybody of weight: `DIALOGUE.md` §9, about 80 talks of the full kind, after the small engine change in §9e;** the samples `evidence/cast/four_people.html`, `evidence/cast/june.html` and `evidence/cast/porch.html` are with the owner, whose word on them comes before the method is spread; written place by place together with C's place cards)** (the companions and the 30) **with the missing ways through the main quests** (`CAST.md`, `PLAYSTYLES.md`), the tempers of enemies (`COMBAT_AI.md` step 6), a second way through each side quest, the 50 lesser people, the quest under a false name, three machine puzzles, people who join the camp. L
F. **The machine judge**, if its paper test holds. L
G. **Sound:** a pass, and a person's ear. S
H. **Faults, the whole game tested, the owner's phone** (items 13, 14): the whole game is handed over, no region alone. L
I. **Store release** (item 15).
After E every fight and the money are balanced again. If it has to be shorter: F, then the second ways through side quests, then animals go to after v1.
(The letters in what follows and in the other design notes are those of the list before this one: C first hour, D balance, E and H open world, F characters, G poker and quarry, I side quests, J cage, K judge.)

### The eleven women (the owner, 2026-12-31: "redesign each of these particular females"; IN WORK, the only thing that is)
The owner's words on each are in CLAUDE.md §2. What was measured on the models that morning, on `wip/made-hair`:
- **Bodies:** all eleven stand on one skeleton: 172 to 174 cm in their footwear, shoulder joints 34.4 cm apart, legs of one length (92 to 93 cm); only the torso differs. Named people are not scaled in the game (`PlayerBody.RbScale` is the player's alone).
- **Lips:** the red of both lips together is 12.6 to 16.2 mm high on the eight who are not Black. All the library's photographs lie in one layout, so every mouth has the same place and nearly the same shape.
- **Tamsin:** the thinnest lips of all (12.6 mm) over a long chin (47 mm from mouth to chin), and the lower lip only 1.7 mm behind the upper one, where most have about 3: that is what looks like an underbite.
- **Wren, Kes, Nkechi** wear one photograph (Business_Female_01). **Hair:** five of the light-skinned women who matter are blonde (two of these eleven, three others in the story), one is grey, none has red hair.
**The brief (heights barefoot; faces keep their photographs unless named; lips: both together, in mm):**

| | People | Height | Build | Face and hair |
|---|---|---|---|---|
| Tamsin | north European | 164 | slim, a waist, small bust | shorter, narrower chin, lower lip behind the upper; lips 17; the one blonde |
| Wren | **north European** (was West African) | 165 | lean and straight, narrow hips | Sports_Female_01's photograph; auburn, rough; lips 13; keeps the burn |
| Kes | West African, the one Black woman | 160 | compact and strong, a waist, full thighs | as she is; lips 21 |
| Iskra | Mediterranean | 169 | strong, broad shoulders | dark brown hair, no bleach; lips 15 |
| Odile | Mediterranean | 158 | a woman of 55: soft, a full waist, fuller bust | silver; lips 10 |
| Leila | Mediterranean | 159 | slight | hair whose ends lie in to the neck; lips 19 |
| Amity | South Asian | 163 | full hourglass | lips 20 |
| Yusra | Mediterranean | 167 | long-legged, slender | lips 14 |
| Nkechi, new first name **Tala** (Bello stays) | **Southeast Asian, Filipina** (was West African) | 166 | an athlete's: shoulders over narrow hips | Female_Adult_03's photograph, her eye shadow taken off; a cut of her own, black; lips 18 |
| Sun-hee | East Asian | 154 | petite, hips over a narrow top | **Sports_Female_02's photograph**; full black hair, a low hairline; lips 16 |
| Paloma | Latin American | 172, the tall one | solid, muscular | lips 17 |

Heights are baked into the bodies (the head scaled less than the body, as in life), so nothing in the game's code changes. Order: the reshaping tool; the eight who keep their heads; Sun-hee; Wren; Tala; then one data build, pictures, readers.
**Done when:** each of the owner's points is seen to be mended in the game's own pictures; no two of the eleven share a photograph, a height or a build; a fresh reader tells each for a woman of her people and age at a glance; then the marked sheet goes to the owner.

**Where it stands (2026-12-31, usage nearly spent; saved after every step; `wip/made-hair` at e535801f, all pushed).** All eleven exist in the workshop; **none is installed in the game yet**, so nothing has been seen in the game's own pictures. How to make each again: `tools/unity/people/bodies/README.md` there.
- The eight who keep their heads: shapes settled in `data/women_shapes.json`, looked at once from the front and the side; Tamsin's chin 42 mm from the mouth (was 47) and her lower lip 3.7 mm behind the upper (was 1.7); Iskra dark brown; Leila's ends drawn in to the neck. No fresh reader has seen these eight yet.
- Wren: read as a woman (93 %), about 28, from north-west Europe. Tala: a woman (92 %), about 28, from the Philippines or Vietnam. Sun-hee: a woman (92 %), about 30, read as Vietnamese or Filipina before Chinese; her tone, lips and face were moved towards Korea after that, not read again. The hair of these three got 1.5 to 2.5 of 5 beside Cyberpunk, for the hard hairline: **below the owner's bar, like all our loose hair.**
**The next action, in this order:**
1. Sun-hee: a small step in the skin at her left temple by the eyebrow (the old hair's shape under the new); then one fresh reader. The three women's hands and arms still to be brought to their faces' tone (`hair/hands.py` leaves them as they are; Sun-hee's arms are yellower than her face).
2. Install: for the eight `reshape.py` on the committed model, then `hair/install.py`; own_F7 with its new slot f013 (the old f011 files leave the index); own_F16 and own_F17 as new people: rows in `principals.json` (own_F16 for npc_rd_03, body Female_Adult_04; own_F17 for npc_dr_02, body Medical_Female_03), `whole.txt`, `switches.py`, `greying.py`, `rb_principals.py`, `rb_gen_core.py`. own_W6 goes to a townswoman (a kept face stays in the game); own_W7 rests, the owner having said it looks like a man: note it in `owner_kept.json`.
3. Refit eyewear (`eyewear.py`, WHO): own_F3's glasses, own_W5's goggles, and Wren's hung goggles from own_W6 to own_F16. Wren's burn is not on the new face yet.
4. Content and docs: the two women's ancestry and any words on skin and hair (`src/content/npcs`), Nkechi to Tala (13 places in 5 files), `docs/COMPANIONS.md`, the export. See that no townswoman with Sports_Female_02's or Female_Adult_03's photograph shares a place with Sun-hee or Tala (`deal_women.py`).
5. A belt or a closer cut for Kes, Yusra, Tala and Sun-hee, whose shape their clothes hide; Odile's face to look 55.
6. The data build, the pictures, the tests, readers, the marked sheet for the owner.

### Where the faces and hair stopped (2026-12-31 07:25 UTC; line E's first item)
All of it is on the trial branch **`wip/made-hair`**, pushed; nothing of it is on `main` or in the game's branch. What was done and every way that lost: `tools/unity/people/hair/README.md` there; the working scripts and each cut's settings: `tools/unity/people/hair/workshop/` there.
**Seen in the game** (run 52916788632, of fc230c9c): scarves tucked in at the neck instead of bibs on everybody's front (108 people), folds back in five people's clothes, new faces for townspeople who were an important person over again.
**In the branch, not yet seen in the game:** collars that go with the neck (`RocketboxImportPostprocessor.CollarWithTheNeck`: the nape came out through shirt collars; looked at in Blender on eight bodies, **not yet compiled by Unity**), own_P39 a man of his own instead of own_P42 twice, own_P60 resting (55 % read her as a woman), twenty townswomen dealt again, own_P21's and own_P68's hair lit as one mass.
**To take it up again, in this order:**
1. The data build of the branch's head (`workshop/go15.sh`; no other Unity job beside it or within 15 minutes before it; some 20 to 25 minutes). If it does not compile, `CollarWithTheNeck` is the first place to look. Bring it in with `bring.py <zip> write set layers` (every body's clothes files change), `switches.py`, the pelvis check, the three tests (hair_switches, faces, owner_kept: W5, W6, W7 fail there as they should). Needs about 350 MB of free disk.
2. The pictures with the clothes' test (`pic9.sh`) and the Core tests (last: 985 passed, the two known fight tests failed, 4 skipped, on fc230c9c; not run since). Look at every collar and neck, own_P39, own_P21, own_P68.
3. **Owed to the owner:** the before-and-after sheet of scarves, collars and new faces, marked with the gate's state (`workshop/own19.py`).
4. **The owner's answers, asked and open:** is loose hair good enough for v1, or worked on until closer to Cyberpunk (it stands at 2 to 2.75 of 5 with fresh readers; the builder's advice: leave it until v1 is playable); may Dace be written 30 instead of 26 (he reads 32 to 33).
5. Left: thirteen town faces rest and want other photographs or shapes (own_P10 P14 P19 P34 P35 P38 P48 P59 P64 P66 P67 P77 P81; own_P60 makes fourteen); all fourteen made Black women come from one photograph, three townswomen share a place with an important woman made from it; everyone stands in the same pose and women's figures hardly show under clothes; the small faults by name in the hair README; the phone's cost of finer heads and of cuts over 10,000 triangles; hair and faces side by side with Cyberpunk and Fallout once more.
6. Then the branch joins `wip/main-faces` and the game, after the people's gate has measured it and `npm run check` is green on it.

### Two judgements on the plan (2026-12-29, asked for by the owner; proposals, theirs to decide)
**The open world: E and H fill a map that is too large for what is in it.** (Measured and worked out since in `OPEN_WORLD.md`, a draft that stands over this paragraph.) 92 places on 24 x 16 km: 6 % of the map lies within 300 m of a place's middle, 39 % more than 2 km from any (sea and mountains counted in). And the camera looks down (35 to 62 degrees), so no far landmark ever
draws the player on, as in games seen from behind the shoulder: whatever invites has to be on the screen or be heard, told of or marked. Proposed, before E: (1) **draw the places together** (the ways between neighbours to about half), the empty rest cut or left as a view on the
map; it changes BUILD_PLAN's default of 24 x 16 km and the length of journeys; (2) a measure by the screen, not by the kilometre: something to see, meet or take at least every 20 to 30 seconds of walking (start); (3) things that invite from beyond the screen's edge: smoke, lights
at night, sounds, tracks, what people tell; (4) each region played differently, by one rule of its own; (5) places that change by what the player did (`prosperity` is stored and read by nothing).
**People: F is a plan for writing, not for dealing with them.** In talk they are strong: 1,375 conversations, half of them with 25 conditions or more, companions who put in a word, theft that is seen. Outside of talk little happens: 359 of 566 keep hours, 186 of them two stops a day; what they say as one
goes by is two or three fixed lines that nothing changes; nothing was found that has people talk to each other as one walks by; what the game notes down about the player (390 places) is asked for in 47, in 8 conversations. Proposed for F: (1) lines in passing that follow what happened, in their own words; (2) what they remember is used: at
least one thing the player did comes back from each of the 30; (3) people with each other: the ties of `CAST.md` seen as short scenes (a quarrel, a meal, a debt called in); (4) companions who speak on the road, about places, about each other, and come to the player by themselves; (5) more to do with a person than
talk, trade and look: show something, ask about somebody, warn, bribe, threaten, ask for help, for all of the 80 and by one set of rules; (6) consequences that are lived: somebody moves, shuts the shop, comes looking for the player.

### What is outstanding until a complete, playable v1: the details
1. **Sitting (V208; the owner: "they look unnatural sitting leaning forward with arms held out").** At rest it is right now (the library's own seated animations). Left: the women's elbows on the way down, and two men's arms while they
   talk on a chair. The mend is worked out and tried offline: end of `docs/qa/picks/sit10.txt` on `wip/pick-sit10`. Next: write it as sit pick 11, register, pictures first, then its measured parts.
2. **Getting up after a fight (V85, V212).** Recorded fall, lying and getting up are written on `wip/pick-getup11` (bd186e94) with their rules (`docs/qa/picks/getup11.txt`); Core tests pass, Unity has not compiled it yet. Next:
   `HumanMotionGateTests.GetUpElevenSeen` (pictures), then `GetUpEleven1` and `2`, then rule 7's tests.
3. **Capes (V202).** Pick 13 closes all 13 failing cells of its 21 people and opens none, but the test that the arm code's two copies agree failed with it (end of `docs/qa/picks/cape13.txt` on `wip/pick-cape13`). Next: find why, on
   `wip/batch10-cape` (ced37505), which also holds the untested mend for two people of the opening in one body (V213).
4. **Clothes that look like cloth, not smooth shells (V214).** Written on `wip/garment-look` (f9a6dae6), Core tests pass. Its data build is run 52435873894 (artifact LAND8-generate; if it has expired, build again). Next: take the data,
   check that shapes and `_skin.bytes` are unchanged, then `GarmentClothTests` and its pictures.
5. **The heads' true zero (V216):** its rule holds on two rounds of pictures; goes in with the sitting (needs a section in `docs/MOTION_ROOT_CAUSE.md`).
6. **Land batch 10:** the forms that hold go into `wip/batch10b`; one clothes data build; stamps 0; whole-cast verdict in nine parts (below 15 in all, below 2 everyday if any key is worse); the app builds; the editor's tests; then `main`.
   What still fails after it, if anything, has to be closed before the gate is green.
7. **Join the game:** `wip/batch10b` into `wip/next4-b10`, a stamp-only data build, its Unity tests, then `main`.
8. **The open world (owner, 2026-12-29: "open world must be improved"; v1.md V217, S2).** Found by reading the game's branch that day: 92 places on 24 x 16 km of streamed land, the nearest one typically 470 m off edge to edge (one in ten
   over 870 m), about two and a half minutes at a jog, with terrain, plants, roads and 52 ruins between and nobody on the roads; the 78 road encounters are rolled only by a journey on the map (`Journey`, `RoadStops`), never on foot;
   no animals; the places are the old maps' rectangles (128 x 88 m in the middle) on level pads. "Extras for the roads" stood in BUILD_PLAN P4 as planned and was not built. To build, in this order:
   (a) people on the roads: travellers, caravans, patrols, of the factions whose road it is, walking between real places; (b) the encounters met on foot, and new small ones; (c) things to find off the road, so that no walk between
   neighbours is empty; (d) the places' edges: outskirts, tracks, fields, wrecks, fences, uneven outlines, no visible pad; (e) animals and birds. **Measured first:** a test walks every road between neighbours and writes the
   longest stretch without anything to see, meet or take; its limit is set from what leading open-world games do, with the source, before anything is built. Within the frame budget; every picture looked at from the game's camera.
9. **Weapons, armour and loot (owner, 2026-12-29; v1.md V219, S2):** the design, its limits, its tests and the order of work are in `docs/ITEMS.md`; over it stands `docs/BALANCE.md` (one budget for all sources of power), whose measuring script and fight table are built first. Nothing is built yet. It adds no new way of holding a weapon, so the people's gate stays shut.
10. **Characters who differ as people (owner, 2026-12-29; v1.md V218, S2):** about 30 main people with a way of speaking of their own, about 50 lesser ones with a history, a want and a tie; every difference with a cause in this world.
   The design, its limits and its tests are in `docs/CAST.md`. Nothing is built yet. Plot, flags, checks and ids do not move.
11. **Diverse playstyles (owner, 2026-12-29; v1.md V220, S2):** a way for fighting, stealth, craft and talking through every main quest and at least two of them through every side quest; Speech from 42 per cent of the checks to a quarter
   at most. Design, targets and tests in `docs/PLAYSTYLES.md`; its lines are written in the same pass as item 10. Nothing is built yet.
12. **Side quests and activities (owner, 2026-12-29; v1.md V221, S2):** written quests pay more than the boards; teachers, manuals, rare attribute points and techniques nothing else gives; four activities after three adversarial reviews (poker, cage fighting, named quarry, the machine judge if its paper test holds), smaller than first drawn, rough versions first: §4a there. Design and
   tests in `docs/SIDE_CONTENT.md`. Nothing is built yet.
13. **Quality passes on that build** (`docs/QA.md`): as a player (first half hour by the minute), as a critic, the report's §3 and §4. No S1 or S2 may be open. Open S2 now: V1, V85, V114, V146, V175, V187, V208, V212, V214, V215, V216, V217
   (V215, opponents who walk to and fro: its mend breaks two Core tests, see below; V1, V114, V146, V175 and V187 close with batch 10 and being seen). Also to do there: the cast's pictures again in the new cloth, 17 "cut" rows in `pages.csv`.
14. **The app to the owner's phone:** frame rate, heat and readability can only be judged there; then what that shows is mended. That is "playable v1".
15. **For a store release only:** the owner's signing key as GitHub secrets, a closed test with at least 12 testers for 14 days (`docs/STORE.md`).

### The order of work: most gained for the least effort (2026-12-29, the owner's question; the numbers above only name the items)
Scores out of 10 are the builder's own guesses against the leading games; nobody has played it. Effort: S, M, L against each other, no dates.
**Has to be done whatever it scores:** 1, 2, 3, 5, 6, 7 (people's movement to a green gate, one joined build), then 13 and 14. No more is spent on movement than the gate asks.
| Order | Work | Effort | Moves |
|---|---|---|---|
| 1 | **The opponents' AI (`docs/COMBAT_AI.md`, steps 1 to 4): fighting by who they are, a ladder of decisions, whole turns planned, a side that fights together**; the fight in the first hour that restarts | L | enemy AI 3 to 6, combat 5 to 6.5; before 5, since stronger opponents move the balance. First in spite of its size: the owner, "hugely important" |
| 2 | The first hour: always clear where to go and why | S | first hour 5 to 7 |
| 3 | What exists, put where it is earned: good things behind locks and effort, strong guns later, written quests above the boards (`ITEMS.md` §5, `SIDE_CONTENT.md` §2) | S | loot 2 to 4, side quests 5 to 6 |
| 4 | The 78 road encounters met on foot, people on the roads (item 8 a, b) | M | open world 4 to 6 |
| 5 | The balance script and the fight table (`BALANCE.md` §7, 1 and 2) | S | balance 6 to 7; needed by 6 |
| 6 | Weapon abilities, mods, Uniques, armour; teachers, manuals, techniques | M | weapons 3 to 6, loot 4 to 6, building a character 6 to 7 |
| 7 | Cloth that looks like cloth (item 4, nearly done) and a pass over sound | S to M | looks and sound 3 to 4 |
| 8 | Voices of the seven companions and the 30 main people, with the missing ways through the main quests in the same pass | M to L | cast 5 to 7, dialogue 5 to 6, depth of playstyles 4 to 6 |
| 9 | Poker | M | activities 4 to 6 |
| 10 | Six named quarry, carrying the new Uniques | M | combat to 7, activities |
| 11 | Things to find between places, their edges, animals (item 8 c, d, e) | L | open world 6 to 7 |
| 12 | Ways through the side quests; the 50 lesser people; the small quests and camp guests | L | depth of playstyles 6 to 7, side quests 6 to 7 |
| 13 | Cage fighting (about six recorded blows first) | L | activities 6 to 7 |
| 14 | The machine judge, after its paper test | L | originality 6 to 7 |
If it has to be shorter: 14, then 12, then animals go to after v1.

**V215 is a fault of design, not a slip:** opponents pick one action at a time and keep no plan. The whole audit (ten findings), the design and its tests are in `docs/COMBAT_AI.md`; its steps 5 and 6 (tools, tempers) go with rows 6 and 8 and bring the enemy AI to 7. The mend of 78e3208d is not kept.

The dates told to the owner on 2026-12-28 (a build between 1 and 5 January) no longer hold: they counted on no pause.

### The two runs that were still going when the work was paused (both ended 2026-12-29)
- 52435873894, the clothes' data build on `wip/garment-look`: success. Its data (LAND8-generate) is not taken yet; artifacts last 14 days, then build again.
- 52434680571, Core on `wip/next4-b10` 78e3208d: **984 passed, 2 failed, both by the mend for opponents who walk to and fro (V215), so that mend is not good yet.** `ADecisionIsPureAndTheIntentIsTrue`: the same state asked twice gives two
  choices (the mend remembers where somebody walked while it is only being asked: `Walked(u)` in `Ai.Choose`, `Core/Combat/Ai.cs`). `ThousandsOfFightsKeepTheHardRules`: one turn wasted with 7 AP where none may be (seed "R5 height raider
  hard 1018"). To be mended before item 7: remember on the move that is made, not in the choosing.
Results that must stay unread or are void are named in each pick's paper.

### To start again on a fresh machine
- Unity, Blender and dotnet are not installed anywhere any more: everything is built and tested on GitHub's runners (`gh api` REST; how: `docs/PORT.md`). The session's own scripts (queue, watcher, checkers, readers, offline previews) are on
  the branch **`wip/session-tools`**, `tools/session/README.md`.
- Each trial's paper is in `docs/qa/picks/` on its own branch. What is out is not registered again as it is; no limit is loosened; each part of a verdict is measured once.
- Asked for and refused, not to be tried again by another way: attaching the public copy of the CMU motion library, CharMorph's code, sites that refuse robots.

## 1a. NOW (2026-12-27): two lanes to v1 — read this first
**The machine was replaced on 2026-12-26.** Whatever had not been pushed is gone: Unity with its licence, Blender, the helpers' folders, the
lane logs. Everything on GitHub is safe, and Unity runs there only: `gh api -X POST .../actions/workflows/<id>/dispatches` with
`inputs[what]=tests|build|all`, `inputs[filter]=...` (docs/PORT.md). Push every step the hour it is made.

**Lane 1, the people (the motion gate).** `main` holds the verdict of **batch 6** (2026-12-28): red, **104 failing cells of 71,961, where batch 5 had 478**; everyday states 3, where they were 7.
What is left, group by group with its cause and what mends it, is in `docs/qa/new_states.md`; how each part read against its line, in `docs/qa/batch6_rules.md`. The three waivers of before are paid. One new row stands in
`motion_waivers.json` (C1 combat:strike, 58 to 67: the club's blow, the blade's blow and the step back together): **it has to be back at 58 by the second verdict from this one (batch 8's), or that batch does not land.**

The whole cast is measured in eight parts side by side (`land=cast`, a little over an hour) and each part is measured once.

**Next, batch 7 (`wip/batch7`), out of what holds its own rules** (each part's text in `docs/qa/picks/` on its branch):
- in it, in final form: a weapon comes up at the pace its table says, and the off arm's elbow goes round evenly instead of jumping (V146, raise pick 2);
- on trial: the two-handed club's elbow holds still until the skin is near, with the hold as it is or 6 cm higher (`club11.txt`, 30 cells); the blow comes down into the guard as the club lands (`club12.txt`, 58 cells);
  after them the club taken up in both hands after a throw (V114);
- no form yet: an arm in the blade's blow (6 cells) and in the step back (3), an arm at rest in a cape or a belt (3), two men's feet out of the fist guard (2), one man's wraps at the long gun (2);
- later: the garments' edges (V98), seated on the ground (V127).

**Lane 2, the game (`wip/v1-int`).** Everything of P10–P13 that touches no file the gate's verdict covers
(`docs/qa/gates/motion_gate_inputs.json`; check with `git diff --name-only main...wip/v1-int` before a merge). It is merged into
`main` when its Unity tests pass on GitHub. In it:
- **The whole story can be finished** (P10, P11): a bot plays sixteen characters from the opening to the credits by the game's own
  rules (`StoryWalk`, `PacingTests`), the endings are shown (slides, a photograph, credits), about 20 world events that could never happen now do
  (their places were named as maps: Core `Here`). By the pacing table (sixteen simulated players, reading speed and minutes a fight
  assumed, not measured on a person) one playthrough with two or three companions and their own stories is about 65 hours (62 to 68) with half the
  ruins, thirty jobs and half the meetings on the road; the story and what it leads to alone, 47 (45 to 51).
  Three things that held content back were mended on 12-22: nothing told the game that the party was at its fire (no companion's own story
  could begin), nothing let the player put leads together (all 60 conclusions), and three scenes of the night belonged to people the game puts to bed
  (`tests/reach.test.ts` holds all three).
- **Every place is built** (P10): 39 places of the story, 16 rooms and halls inside them, 52 ruins (`PlaceBuilder`, `PlaceWorks`,
  `PlaceCells`, `CityKit`, `RegionKit`). The generated prefabs are not committed: the app's build and `PlacesPlayTests` make what changed.
  Their first pictures (2026-12-22) are not good enough: bare ground, flat concrete, nights near black, 86 of 272 views over 150 draw
  calls, 14 markers nobody can walk to. `wip/dress` dresses, lights and thins them, place by place (worked groups in place of strewn
  things). On 12-23 59 of its 67 tests passed; two of the rest are its own (shadows at the feet, the light a sneaker hides in) and are being
  mended before it is merged. The story's places (`wip/camps`) come in the same way: deep water closed, fords built, the fallen searched.
- **Systems that did nothing until now** (P12): levels can be spent (the character page), all perks, masteries, traits and faction
  ranks act, wounds and chems wear off, companions keep pace. A part of the perks needs files the gate covers and waits for a batch.
- **The day goes on while the player walks** (72 real minutes a day, held in talks, pages and fights) and the weather is the regions' own;
  until 2026-12-22 the clock stood and the sky was held clear.
- **P12**: generated work, ruins with something in them, encounters on the road, sound and music everywhere, tips, credits.
- **P13**: economy and every story fight balanced by simulation (`npm run econ`, `FightsTests`), saves that survive a cut-off write
  (`Saves`), a record of what went wrong that the player can send (`RunRecord`, `Troubles`), clearer fight colours, an icon, one signing
  key, a store bundle on demand, the old bodies left out of the app (`RetiredBodies`).

**The story plays through in Unity** (`StoryPlayTests`, two plans in ten stretches, each played once by 12-23): five without a difference, the
others with one to three, mostly the game's clock standing ten minutes behind (mended). All ten are to pass on one commit.

**Quality** is kept in `docs/qa/v1.md`: each thing found, how bad, and where its mend stands. Both code reviews of 12-23 are worked in.

**Left for v1**: the gate green; `wip/v1-int` proven in Unity and merged; the dressed places looked at; the profiler pass on a phone; the owner's signing key (GitHub secrets `ANDROID_KEYSTORE_BASE64`,
`ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS`); a full play-through by `docs/QA.md`; the tag.

**The built app is played on an emulated phone** (`wip/phone`: `phone/play.sh`, `phone/taps.txt`; Android 35 and 36 on a server; it says
whether the app works, not how fast it is). It takes an app built with `emulator` = true (a PC's processor). On 12-23, by OpenGL: title to character
creation, 1,334 MB (1,994 the day before); by Vulkan (Android 16, the emulator's lavapipe): title, creation, the world, left and come back
to, 1,171 MB. The emulator's own SwiftShader does not do for Vulkan: it cannot read our compressed pictures, and the app stands at its splash.

**GitHub runs Unity** (`.github/workflows/android.yml`, by dispatch): `what` = tests, build or all; `filter` = Unity test names;
`development` for the profiler; `package` = apk or store. The core's 848 tests run in `core.yml`.
Every job signs in to the one Unity account, and a dozen at once are refused: start few at a time (jobs take turns and try again by themselves).

## 1. Where the web game stood (one paragraph)
Engine is substantial (render, iso camera, turn-based combat + AI, stats/perks/chrome with a surgery screen, inventory,
dialogue, quests, world logic, local reputation/news/leads/events, scheduled events that wait for the player, settlement
types, world-map travel with a moving camp, human figures with layered garments, equipment and chrome shown on the body,
camp, letters, Dust, weather and mood, real buildings with roofs that hide when you enter). Content: **Chapter One and
all of Act 1 are playable end to end** — the Cistern, Shale, the overpass, Tollhouse 9, Signal Hill, Jonah's month, the
wilds, Dry Wells, the Mender's table, the Wheel, the escort, four Act 1 side lines (16 maps, ~85 NPCs, 114 dialogues,
22 quests, 104 items); three companions can join. Character creation has a rolled start (owner's reroll request).
**Act 1 is cut as a playtest version** (frozen branch `act1-test-1`, see §2b and `docs/PLAYTEST.md`; the owner installed
the Pages workflow). **Act 2 part 1 is under way**: Ninebridge, Openfield, the Sump and Cistern 4, Meridian's gate, the
Precinct, Old Market, the Sink, Lantern Row, the Stacks, Bridgeward and the Crown are playable (29 maps, 347 dialogues, 54 quests,
147 items;
six companions can join; a flat in the Stacks is a safehouse; four gangs joinable one at a time; the Crown has five ways in).
**Content building is PAUSED. Owner decision 2026-10-28: the game is being PORTED TO UNITY 6 (URP, Android first) —
plan and rules in `docs/PORT.md` (§2d below). The web engine is frozen as the reference (U1–U4.1 done in it). The
upgrade list `docs/UPGRADE.md` U4.2–U8 is carried out in Unity; then B3.11.** Still open from the presentation
pass: A5.9's remaining items (combat hover card, crowd yielding, indoor sound, camera ease, Tab reveal) — fold them in
as B3 touches the same code. Binding owner rules: see `CLAUDE.md` §2 (no time limits; spoiler rule; not a Fallout
clone; cyberpunk fusion).

## 2. PHASE A — quality and depth pass
### A0 Plan
- [x] A0 This plan written; old milestone logs compressed into §6.

### A1 Grounded world and coherent story
- [x] A1.1 History rework (public `docs/WORLD.md` §1, §4): the Burn follows from real trends — compute/chip
      race between blocs, AI-administered charter cities, automation and autonomous weapons, surveillance
      scoring, climate stress, supply-chain autarky, geopolitical fragmentation. Add "remnant machines"
      (autonomous machines that outlived their owners) to the world and the bestiary.
- [x] A1.2 Secret history and plot consolidated (`story/WORLD_SECRET.md`, `story/STORY_PLAN_SECRET.md`
      rewritten as a clean v3; superseded passes removed; change log kept).
- [x] A1.3 Character bible (`story/CHARACTERS_SECRET.md`): companions and key NPCs with wants, fears,
      contradictions, voice, secrets, opinions of each other, arc stages, red lines, romance notes.
- [x] A1.4 Coherence audit of existing content (dialogue, quests, items, leads, origins, perks/traits text)
      → fixes committed; findings log in `story/AUDIT_SECRET.md`.
- [x] A1.5 Hard-choice review rule applied to every major choice listed in the plan (no dominant option);
      delayed/distant consequence list ≥30% (tracked in the secret plan).

### A2 Play like the best RPGs
- [x] A2.1 DESIGN §2d–§2h: joinable factions (membership, initiation, ranks, politics, perks, gear, base,
      conflicts, infiltration/betrayal), side-quest standard, side activities (each with mechanics + reward
      loop), nonlinearity rules (entry routes, region order, tiered loot), QoL list.
- [x] A2.2 Engine: faction membership model (`world/factions.ts`, content `content/factions/`, 14 factions, save v5) (`world/factions.ts`: ranks, conditions `member`, effects
      `join`/`rank`/`expel`, conflicts), validator + tests.
- [x] A2.3 Engine: companions core (`npc/party.ts` + game: party spawns with you, follows, fights as allies,
      goes down and gets up wounded, sheets/packs kept across maps, dismissed companions wait where left;
      approval toasts) + camp scene (`ui/camp.ts`: rest with water/food costs, talk, cook `cookTo`, mend with
      repair kits, write letters; `game.openCamp()`, campfire props, HUD △). Banter is content-driven at camp
      (dialogue starts can test flag `at_camp`).
- [~] A2.4 Engine: barter DONE (`inventory/barter.ts` pricing by Barter/standing/membership, saturation,
      merchant cash + restock; `ui/barter.ts` screen; NpcDef.merchant; dialogue effect `{event:'barter'}`).
      TODO: economy sim script.
- [x] A2.5 Engine: NPC schedules (`npc/schedule.ts`, NpcDef.schedule + MapDef.spots, 'away' leaves the
      map) + barks (NpcDef.barks as floating text near the player).
- [~] A2.6 Activities v1: DONE Dust dice (`minigames/dust.ts` + `ui/dust.ts`; dialogue `{event:'dust', data:{stake}}`),
      letters (`world/letters.ts`, content `content/world/letters.ts`, replies via timers, notebook Letters view,
      HUD unread badge). TODO with their content slices: fight pit (B3), hunting/trapping + fishing + animals (B2),
      reverie vignettes (B3), safehouses (B1 Shale room), races/dives/escort/court/heists (B2–B4).
- [x] A2.7 QoL: undo last move (HUD ↶ / key), take-all (existing), equip comparison in Pack, quest pins (HUD
      objective line), dialogue Log view, Skip ▸▸ through heard lines, text size + high contrast, ✓/✗ glyphs on
      checks, remappable keys (`ui/settings.ts`), difficulty (enemy aim/damage only), combat speed, one-time
      tips, settings persisted. Smoke test: `node tools/qa/smoke.cjs <outdir>`.
- [x] A3.1 Clothing (`data/garments.ts` cull + elite retags, `assets/human/cloth.ts` dye/fade/dirt/patches/stains,
      `assets/human/gear.ts` procedural respirator/goggles/bandana/headwrap/neck wrap/plates/harness, `data/outfits.ts`
      `dressFor(seed, role, fit, faction)` + FACTION_LOOK): cull out-of-place garments (dresses, florals, clean fashion → restricted to the Crown/
      Halcyon or removed); gritty retexture pass (worn canvas/leather/synthetic atlases, patches, stains);
      new procedural pieces (poncho, duster, hood/wrap, scrap plates, harness/webbing, respirator, goggles
      strap); faction/gang looks (colours, markers) recognisable at iso distance. CREDITS kept complete.
- [x] A3.2 Bodies (`data/appearance.ts` lean distributions, LIFE table, BODY_VARIATION, ASYMMETRY, posture;
      `assets/humanoid.ts` applies them): lean/wiry/gaunt defaults, rare heavy (rich or specific); proportion variation (limb
      length, shoulder/hip, neck, posture slouch) via MakeHuman measure/torso/armslegs modifiers + anim.
- [x] A3.3 Faces (`assets/human/skin.ts` 8 skin variants + weathering paint, `figure.ts` eye clearcoat,
      community skins 13 entries in `tools/mh/build_human.py`, hair contexts + RICH_DYES in `appearance.ts`;
      **face pass v2 after owner feedback 2026-10-26**: `randomAppearance` uses one head-shape target + bounded
      FACE_SCALE/FACE_FEATURES/DISTINCTIVE tables (stacked ±0.6 modifiers had made alien skulls), textured
      brows only, weathering/grime low-frequency and faint, regrade K 0.72, matte skin material, softer
      portrait rig (key 1.9 + fill 0.55); procedural neck wrap/headwrap/bandana removed from role pools —
      library face masks instead; poncho without collar ring): research + adopt better open resources (community skin packs skins01/02/03 full diffuse
      variety, asymmetry via l-/r- modifiers, weathering/sun damage/chapped lips, eye wetness/lip spec,
      ageing wrinkle strength, female-specific shape variation, world-fitting hairstyles only).
- [x] A3.4 (portrait sheets for faces/bodies + crowd iso sheets `tools/qa/crowd.cjs`; sent to owner 2026-10-26) Before/after comparison sheets (portrait + iso) for each of A3.1–A3.3, judged honestly; revert
      regressions; sheets sent to owner.

### A4 Technology and performance
- [x] A4.1 `docs/TECH_EVALUATION.md`: Godot 4, Bevy, Babylon.js, PlayCanvas, three.js WebGPU, pipelines
      (glTF+meshopt/Draco, KTX2/Basis, baked lighting, instancing, LOD/impostors, forward+, AgX tonemap,
      GTAO, volumetric fog, decals) — quality ceiling, mobile perf, Pages deploy, migration cost, risk;
      recommendation; owner asked (no migration without approval).
- [x] A4.2 (`game.perf()` snapshot + DEV overlay line, `bench_crowd` map + 40 bench NPCs, `tools/qa/bench.cjs`,
      baseline in `docs/PERF.md`) Perf overlay (frame ms, draws, tris, textures MB, geometry MB, load ms) + benchmark scenes
      (`bench_crowd` 40 NPCs, `bench_combat`, world map) + `tools/qa/bench.cjs` recording numbers to
      `docs/PERF.md`.
- [~] A4.3 DONE step 1 (`docs/PERF.md`): decimated iso LOD (`tools/mh/decimate.mjs`, `npm run decimate`,
      `_index_lo` views), plane brows at iso, 512² iso skins, frustum culling → crowd −83 % tris, −31 % draws,
      −44 % tex MB, −68 % geo MB. Remaining (do when a real town exists to measure, B1/B8): PERF.md backlog.
      Pareto improvements measured one by one: skin texture cache/hash + smaller iso skins, worker
      thread for skin compositing, KTX2 for static textures, atlas merge of static props, LOD distances,
      shader simplification at low tier, lazy chunks (code splitting), adaptive resolution tiers.
      Numbers before/after in `docs/PERF.md`.

### A5 — second immersion & aesthetics sweep (owner feedback, after B2.5; runs before B2.6)
Owner verdicts, binding: masks are not a motif (people wear dust masks when the wind is up; no faction mask culture;
disguise = hood, scarf, dirt); men and women must differ clearly in face and body, women generally somewhat shorter
with far more variable proportions; movement must be fluid and natural; idle motion loops everywhere people stand;
crowds must look like crowds and places must feel alive (more people, some with shallow talk); buildings must stop
reading as blocks; the world must not be uniformly gloomy (sun, bustle, peace); conversations stay in the world
view with a portrait beside the panel; bionics look futuristic (Cyberpunk 2077 as the reference); a second sweep of
such presentation decisions against modern CRPG practice. Each step: evidence sheet in `docs/evidence/a5/`, check, commit.
- [x] A5.1 **Conversations in the world** (~1.5 h): no black close-up; the scene stays, the camera eases to frame the
      two of you, the panel gets a live portrait (`FigureView`, head-and-shoulders) on its left; the speaker's head
      turns to the player. Sunglasses come off indoors and in talk.
- [x] A5.2 **Masks out of the lore** (~1 h): content and docs rewritten (the stranger keeps his single dust mask with
      its painted sign; the Choir has no rite masks; "masked traveller" → "the old man"; the hide-your-face mechanic
      becomes hood/scarf); the story plan's mask motif replaced (secret file; spoiler-free summary here only).
- [x] A5.3 **Dimorphism and body variety** (~2 h): gender-conditioned face biases (jaw, chin, brow, cheek, lips, eyes,
      neck), women's height distribution ~7% lower with wider spread, hip/shoulder/waist/bust/limb ratios varying
      independently and more widely, stronger macro gender weight; before/after portrait and silhouette sheets.
- [x] A5.4 **Fluid movement and idle loops** (~3 h): speed-ramped stride with distance-driven phase (no sliding),
      hip sway and torso counter-rotation, arm swing with elbow bend, foot lift, smooth turning; idle loops by
      activity (breath, weight shift, look-around, fidgets, arms-crossed, lean, sit, work loops: hammer, sweep,
      dig); a crowd no longer stands with its hands out. Mocap import (CMU/ACCAD BVH → our rig) evaluated and
      noted as a follow-up if procedural still reads stiff.
- [x] A5.5 **Alive places** (~3 h): `MapDef.extras` → generated background people (looks, routes between spots,
      pauses, short generic talk, barks), clusters of two or three talking, vendors behind counters, sitters on
      crates and steps, children; the crowd bench becomes a real market (stalls, awnings, goods, a well, a queue).
- [x] A5.6 **Weather and mood** (~2 h): `engine/world/weather.ts` — one weather kind per region per day (clear /
      haze / dust / storm, in spells, fixed by seed so a save reloads the same sky; `weatherFor`, `skyLook`); a true
      clear noon (whiter sun, blue fill from above so shadows go cool, far fog, thin dust); `AmbienceDef.mood`
      (bright / peaceful / bustling / haze / grim) sets grade, exposure, tint and fog (grim = darker, colder, closer);
      dust thins or thickens with weather (`uDensity`); sound bed follows mood and hour (`birds` and `murmur` beds
      synthesised in `audio.ts`; storm/dust fall back to wind). Dev: `game.weatherOverride`. Evidence
      `docs/evidence/a5/{shale_clear_noon,shale_dust_noon,shale_storm_evening,orchard_peaceful_morning,windpumps_bright,
      overpass_grim_haze}.png` via `tools/qa/weather.cjs`. Moods set per map in the generators.
- [x] A5.7 **Buildings that read as buildings** (~4 h): `engine/scene/buildings.ts` — `detectBuildings` finds the
      rooms the walls enclose (doorways = gaps of 1–2 tiles in a wall, alley mouths excluded; yards with sand floors
      are not rooms; `TileDef.roof` overrides); walls rebuilt at a real thickness (0.4–0.9 m) with faces by material
      (adobe: plaster, rounded cap, vigas, base splash; brick: band course, coping, missing bricks; concrete: panel
      seams, rebar, spall; wood: studs, rails; metal: ribs, bolts; scrap: leaning panel collage on posts); doors get
      lintel, jambs, threshold and a canvas/tin awning; long runs get through-wall windows (shutters, bars or boards);
      sand drifts at the foot outside. Roofs per kind — flat slab behind a parapet with clutter (tank, tarp, vent,
      aerial, cracked solar panel), pitched with gables and a chimney, lean-to tin with tyres and rocks — carry a
      per-vertex building id and are discarded (shadow too, `roofDepthMaterial`) while the player is in that room
      (`roofUniforms.uHideBld`, set in `Game.frame`). Lights inside a roofed room are kept under the roof. New
      `adobe` wall kind + `adobe`/`tin` surfaces; Shale's homes are adobe and its wells are a real `pump` prop.
      Evidence `docs/evidence/a5_before/{shale_bld_2,tollhouse_bld_1}.png` → `docs/evidence/a5/bld_*.png`
      (`tools/qa/buildings.cjs`: Shale sheriff/homes/saloon (+inside)/pumps/mender, the fort (+inside), the overpass
      shed, the orchard house, Dry Wells hall and sheds). Tests `tests/buildings.test.ts`. Draw calls unchanged
      (roofs merge into ~6 buckets). Known: the wall cutaway can open a dark hole into a roofed room when the player
      stands against its outer corner — tighten the cut cylinder in A5.9.
- [x] A5.8 **Bionics that look like the future** (~2.5 h): `assets/human/gear.ts` chrome cases redrawn — matte
      polymer plating in the make's finish (gunmetal old / matte black Mender / pearl Concern) over a dark under-layer,
      brushed-steel seams and collars, a lit accent line that dims as condition falls (amber / red / cyan): segmented
      forearm sleeves (a hydraulic ram on Mender arms), knee dome + shin and calf plates, an optic housing with a lit
      iris ring and brow plates (both eyes for Concern optics), a hexagonal temple port with lit data pins and a cable
      channel, a nape port over a vertebra ridge, steel collarbone seams and sternum hex plates. `wardrobe.ts` passes
      plating/accent/grade/wear per piece. Evidence `docs/evidence/a5_before/chrome_*` → `docs/evidence/a5/chrome_*`
      (`tools/qa/chrome.cjs`).
- [~] A5.9 **Immersion sweep 2** (~3 h): `docs/IMMERSION_AUDIT.md` written (seven areas against Disco Elysium / BG3 /
      Pillars / Wasteland 3 / Rogue Trader, ten fixes ranked). DONE of the ten: #1 hover label (name · verb) with a
      brighter, larger cursor ring on people, things and exits (`Game.describeAt`, HUD `.hover-label`; hidden on
      touch); #2 head-turn — standing people within ~3 m turn head and a little shoulder to the player
      (`Humanoid.lookTarget`, `Actor.lookAt`); #4 being hit — red pulse at the edges (`PostFX.hurt`), a shake;
      #5 lamps come on at dusk and go out after dawn (`LightSource.lamp`); #6 panels arrive with a 160 ms rise/settle.
      Evidence `docs/evidence/a5/imm_*.png` (`tools/qa/immersion.cjs`). #7 half-done: a walk that someone steps into
      no longer stops dead — the player waits a beat and paths round them to the same goal (`Game.walkTo`,
      `resumeWalk`; `Actor.onPathDone(blocked)`; found by the Act 1 runner at the orchard); people stepping aside for
      the player is still to do. LEFT for after the playtest cut: #3 combat hover card, #7 crowd yields (the other
      half), #8 indoor reverb + distance attenuation, #9 camera ease/lead, #10 Tab reveals interactables.
Total ~22 h. Then B2.6. v1 estimate = this + the Phase B remainder (~66 h) ≈ 90 h of build sessions.

## 2b. OWNER REQUEST (2026-10-27, binding): standalone Act 1 test version
The owner road-tests Act 1 while the build continues. Plan:
- [x] **Reroll first.** DONE: character creation's Attributes tab has *Roll your start* — `rollAttributes` (sheet.ts)
  rolls each attribute base + a small weighted roll (pool above base averages ~12.6, 0–28, 18+ about one roll in
  thirty), Roll / Keep this roll / Recall kept / Standard start; points move between attributes within the roll's
  pool (`CharacterSheet.creationPool`, validation honours it). Tests `tests/creation.test.ts`; evidence
  `docs/evidence/a5/creator_attributes_{standard,rolled}.png` (`tools/qa/creator.cjs`).
- [x] **Then finish Act 1**: B2.6 (the Mender and chrome surgery, the Wheel, caravan escort basics) and B2.7 (faction
  lines to Act 1 end, side quests, the end-to-end Act 1 smoke) DONE, with A5.8 (bionics) and five of A5.9's ten
  (hover labels, head-turns, hit feedback, lamps by hour, panel motion) folded in; the other five wait (§2 A5.9).
- [x] **Act 1 end-to-end smoke** (`tools/qa/act1.sh` against a frozen `vite preview` build on :4173, 2026-10-27): all nine
  green — ch1 (19 checks), tollhouse (5), signalhill (6), month (6), drywells (9), wilds (13), wheel (9), surgery,
  act1_sides (10); logs in `docs/evidence/act1/*.log`. ch1 and signalhill had first failed only on walking/arrival waits
  under CPU load (longer waits); wilds had found a real bug — a villager on her night schedule stepped into the player's
  path and the walk stopped dead — fixed in the engine (A5.9 #7, blocked walks re-path). The runner's pictures are
  not tracked (regenerated each run).
- [x] **Then cut the test version** DONE 2026-10-27: frozen branch `act1-test-1` at 27a976d (a branch, not a tag: this
  session's tokens cannot push tags; the branch is never moved), built by the Pages workflow (`tools/ci/pages.yml`; the
  owner copies it to `.github/workflows/pages.yml` once — the tokens cannot write workflow files either) into its own
  path `/second-face/act1/` with its own save namespace (`VITE_SAVE_NS=act1`, saves under `sf.act1.save.*`), so it
  never conflicts with `main`'s deploy at `/second-face/` or its saves. `docs/PLAYTEST.md` tells the owner how to play,
  what is in, what to report. Later test versions are new branches (`act1-test-2`, …); the newest number wins, the old
  stays until replaced. Owner feedback is folded in as it arrives (fixes land on `main`; a new branch when a batch is
  worth re-testing).
- [ ] **Then straight on** to Act 2 (B3) without waiting for feedback; feedback is folded in as it arrives. NEXT.

### B2.6 plan (written before coding; spoiler-free)
- [x] **B2.6a Chrome surgery** DONE (engine + content; `world/surgery.ts` rules, `ui/surgery.ts` screen, `tests/surgery.test.ts`, smoke `tools/qa/surgery.cjs`, evidence `docs/evidence/b26/surgery_*.png`): `NpcDef.surgeon { stock: chromeId[], fee }`; dialogue effect
  `{ event: 'surgery' }` opens `ui/surgery.ts`: left the patient's eight slots (piece, make, condition, upkeep due;
  Repair / Remove), right what can be fitted (the surgeon's stock to buy-and-fit, boxed pieces in the pack to fit) with
  price, fee, risk % (`surgeryRisk`), hours, Drift it adds, what it gives, upkeep. Fit → roll (`installChrome`) →
  clean / complication / rejected (fee lost, piece kept), time passes, a title line. Chrome pieces exist as items
  (`ItemDef.chrome`) so they can be found, bought, carried, removed. Yusra fits; the Signal Hill chrome route and a
  Mender stock piece give the first ones. Tests + a smoke (`tools/qa/surgery.cjs`).
- [x] **B2.6b The Wheel** DONE (`LocationDef.moves` + `placeMoving`/`Game.placeCamps`, `flags.wheel_near`; `gen_wheel.py`, props `wagon`/`horse`/`blanket`; cast `npcs/wheel.ts`, talk `dialogue/wheel.ts`; Ruth at Shale's caravan post says where it is camped): world location `wheel` (kind camp) that moves between four Sallow waypoints every few days
  (position from the day; a lead or news tells where it is camped); map `gen_wheel.py` (wagons in a ring — new prop
  `wagon` — tents, a horse line — new prop `horse` — a fire, trade blankets), cast: the caravan-mother, her son, a
  horse-master, a trader; nomad extras; faction `wheel` standing (guest → road-kin); trade; shallow talk about the
  road; the escort job (B2.6c) offered here too.
- [x] **B2.6c Caravan escort basics** DONE (`q_a1_escort` from Ruth or Sefa; `re_escort_axle` and `re_escort_shakedown` fire on Sallow legs while `escort_active` is set, one per trip; the gate pays 60 and standing; smoke `tools/qa/wheel.cjs`, evidence `docs/evidence/b26/wheel_*.png`): `q_a1_escort` from Shale's caravan post keeper or the Wheel: ride with a caravan
  to Tollhouse 9 or the Wheel's next camp; while escorting (`flag escort_active`) two authored road encounters can
  fire (a broken axle: mechanics or hours; a shakedown: talk, pay or fight); arrival pays Tolls and standing. Then the
  flag clears. Repeatable once per Act.

## 2c. OWNER DIRECTIVE (2026-10-27, pass 5, binding): aesthetics and ONE OPEN WORLD — see `docs/UPGRADE.md`
The owner judged the Act 2 build (blocky, barren, dark and dusty, square maps with loading screens, people who do not
look or move like people, puzzle ground, cursive, dungarees, flat names, looping talk, two-finger camera, timid
rerolls, slow portraits) and ordered a dramatic upgrade, actioned sequentially in logical order, before content
continues. Engine decision: stay on three.js and upgrade renderer, world model and assets (reasons in UPGRADE §1).
Steps (each a commit with `npm run check` green and screenshots under `docs/evidence/u*/`):
- [x] U1 Foundation DONE 2026-10-27: CC0 asset pipeline (`tools/assets/materials.py`), PBR material library, blended
      terrain ground per map (no tile seams), real wall/roof materials, re-lit sun/sky/fog (lit palette; dust and sepia
      only as weather/mood), soft shadows; typefaces (no cursive), default outfit, reroll variance, portrait
      pre-warming (evidence `docs/evidence/u1/`). AO moved to U3 (with the renderer restructuring for streaming).
- [ ] U2 Open world (IN PROGRESS): world coordinates, continuous terrain by region climate, places stamped at their
      positions, roads/rails, chunk streaming with detail rings, pathfinding over terrain, persistence, instant
      interiors, world map as a map, vehicles as fast travel, save migration. No exits, no loading screens.
      - [x] U2a DONE 2026-10-27: one world grid, places stamped in (`src/content/world/sites.ts`), streaming
            (`src/engine/scene/stream.ts`), world-wide pathing (`src/engine/world/worldGrid.ts`), flat region terrain
            chunks (`src/engine/world/terrain.ts`), cells for interiors, map-local persistence (save v6), QA smokes on
            place-local helpers, evidence `docs/evidence/u2/` + `tools/qa/openworld.cjs`.
      - [x] U2b.1 DONE 2026-10-27: one world surface array, weight-only splat with per-mesh slot tables, places
            feathered into the terrain, stochastic tiling (no repeat), skirt gone (`wild.cjs`, `edges.cjs`).
      - [x] U2b.2 DONE 2026-10-27: heightfield (`src/engine/world/height.ts`): region relief at three scales, places
            on pads, true normals + curvature shading + terrain shadows, water level and slope walkability, actors
            and overlays on the ground, terrain-ray tap pick, streaming on the real clock (`relief.cjs`).
      - [x] U2b.3 DONE 2026-10-27: ways (`src/engine/world/ways.ts`): roads, tracks, rails with sleepers and rails
            laid, the river carved to the sea, the sea west of the coast, walkability along ways, a far ground ring
            (`ways.cjs`).
      - [x] U2b.4a DONE 2026-10-27: the field map drawn from the world (`src/engine/ui/mapImage.ts`: relief, sea,
            river, the Line, wandering roads, "you are here" from the player's tile) (`fieldmap.cjs`).
      - [x] U2b.4b DONE 2026-10-27: travel from the map — "Walk there" walks the ways (one game minute a real
            second; discoveries and trouble per leg; a tap ends it), vehicles board at their stops with fare and
            time (`journey.cjs`). Taps work in the open country.
      - [ ] U2c (after U3): detail rings/LOD, memory and draw-call budget, phone profiling.

- [x] U3 Living world DONE 2026-10-27: biome vegetation and surviving greenery, rocks, real props, water and shores,
      weather by region, background life.
      - [x] U3.1 DONE 2026-10-27: CC0 model library (`tools/assets/models.py`, 25 plants/rocks, phone-sized),
            `src/engine/assets/models.ts`, `src/engine/world/flora.ts` (regional rules, patches, exclusions,
            instancing within 120 m, obstacles); trees as eight-view impostor cards baked from the full models
            (`tools/assets/impostors.py`, `src/engine/world/impostors.ts`). Tune densities with eyes on a phone.
      - [x] U3.2 DONE 2026-10-27: rippled water surface with a glint; waterline on the ground (wet band, foam line,
            drowned tint); far ring fixed on slopes.
      - [x] U3.3 DONE 2026-10-27: 22 CC0 prop models; `src/engine/assets/propModels.ts` maps built box props to
            them; places merge their model props by material (`props.cjs`). Roadside detail along the ways folds
            into U3.4.
      - [x] U3.4 DONE 2026-10-27: rain, fog and snow by region with their skies and sound; rain and snow particles;
            smoke from fires; birds and dust devils (`src/engine/render/life.ts`); open-country sound bed
            (`sky.cjs`). Grass LOD and roadside detail deferred to U2c/the content pass.
- [~] U4 People: captured motion retargeted to the human rig, locomotion blending, skin/cloth/hair materials, close
      LOD, outfits per role/region, visual variance, cached portraits.
      - [x] U4.1 DONE 2026-10-27: real captured motion on every figure. `tools/assets/motion/cmu.mjs` turns CMU
            mocap trials (ASF/AMC, free for all uses) into 28 clips (`public/assets/human/anim/clips.bin` + index,
            615 KB): walks at four paces, jogs, a run, a carry and a sneak (one stride cut and seam-blended, each
            with its true speed), four standing idles, three sitting idles, two conversations and a quarrel, a
            drink, a wave, sweeping, a guard stance, a stretch and two yawns, a pick-up and a fall (unused yet).
            `assets/human/motion.ts` loads and samples them; `Humanoid` plays them by aligning each bone's rest
            direction to the capture's (any build), picks the gait by the pace the walk is heading for and runs
            it at the actor's speed (no foot sliding), cross-fades between clips keeping the stride phase, blends
            the aimed arm, the head turn, flinches and the procedural fall over them, and plays a stretch or a
            yawn now and then over a standing idle. NPCs walk (1.7 m/s), the player jogs (3.2), companions match
            the player. Portraits stay procedural (a steady face). Evidence `docs/evidence/u4/clips/clip_*.png`
            (every clip front and side on the stage, `tools/qa/clips.cjs`) and `docs/evidence/u4/motion_*.png`
            (`tools/qa/motion.cjs`). Left for U4.2+: a captured death (CMU has only stunt falls; the procedural
            fall stays), getting up, turns in place, the UAL2 (CC0) gesture set if needed.
      - [ ] U4.2 Skin/cloth/hair materials and a sharper close LOD.
      - [ ] U4.3 Outfits per role and region, visual variance pass.
- [ ] U5 Camera and touch: one-finger turn, tap move, pinch zoom, two-finger pan, compass/recentre.
- [ ] U6 Naming bible and rename pass (ids stay; names change everywhere the player reads them).
- [ ] U7 Conversation system: memory, exhaustion, state-aware greetings, interjections, no loops; pass over trees.
- [ ] U8 Characters and relationships: motive bibles, arcs, romances rewritten; natural talk over exposition.
- Then B3.11+ resumes (the content tracker below is unchanged; the maps become places in the one world).

### 2e. THE DRIVE TO v1 (owner, 2026-11-05, binding: "lock in aesthetics and then go fully autonomous into building to v1")
The people are locked (the gate, `docs/PEOPLE_QA.md`; the 19 opened faces approved "good enough"). The owner's one
objection: **outfits are lore-inconsistent** (Rocketbox ships suits, police, pilot, military, fire, medical, sports and
party clothes). Then the game is built to v1 without waiting; every build goes through `docs/QA.md` (played as a player,
tested, reviewed as a critic) before it is handed over. Order (each line is several steps; tick as done):
- **Done so far (2026-11-05):** L1 outfit bake built and run on the whole library (`rb_outfit_map.py` maps each body
  texel to the body; `rb_outfit.py` keeps skin, splits garments by colour within body parts merging soft-edged shading,
  paints out prints, insignia, name tapes, stripes, argyle and camouflage, writes neutral cloth + a dye mask with wear and
  patches); before/after sheets `docs/evidence/unity/p4/outfits/{as_shipped,rebaked}_*.jpg`. L2 catalogue
  `tools/unity/people/data/rb_bodies.json` (`rb_bodies.py`: 79 usable people, 25 women and 54 men; costumes, swimwear,
  sportswear, dungarees, face-hiding gear and religious dress out with reasons; capped originals replaced by their opened
  faces) and Core `RbPeople` (pick per person by sex, trade style, people and age, no repeats in a place; dyes from the
  trade/faction palettes). L3 code: `SecondFace/Person` shader (dye mask, wear, grime by body height), importer v2,
  `RocketboxPeopleBuild` (prefabs + `RocketboxCatalog`), `PeopleService` stands the Rocketbox person when a catalogue is
  built. G2 started: Core `Combat/Battle.cs` (the web encounter + utility AI in pure C#, AP by metres, stepwise for the
  Unity side; `BattleTests` green). Next: `rb_install.py` (disk!) → editor import → prefabs → Shale capture; then the
  combat scene layer (P6.4), then the opening (G1).
- **Done 2026-11-05 (later):** the 79 people installed and built (prefabs, catalogue); in-engine review found and fixed
  the dye masks undyed wherever cloth had no wear (`rb_install.py` resized RGBA premultiplied: now per channel), a
  blazer body on a hamlet's people (`Female_Adult_05` is office wear now), one dye head to foot (legs now apart from the
  top, `RbPeople.Apart`), bodies picked for trades their clothes are not (`RbPeople.Pick` is strict while one fits).
  G1/G2 in Unity: map triggers (`Triggers`, re-tested while the player stands inside), the turn-based fight in the
  open world (`Combat`, allies from 80 m), people reconciled when the story moves on instead of all re-made (a fight
  waits for them: `PeopleService.Settling`), the overpass built as a place. Tests: `KnockTests` (PlayMode: home at
  seven, Maud's talk, the watch, the stranger, the fight), `KnockFlowTests` (the whole opening on Core with the export),
  `RbPeopleTests`, `RocketboxLineupTests` (idle measured; dyed lineup sheets `rb_lineup_*`). Content: three men given
  the broad frame (sex follows the frame), Shale and the overpass speak of the player's home as Knock.
  **Next:** composite UI captures (the panel drawn over the camera), the fight re-run with Corin, the Knock square's
  density, the Chapter One flow in Unity (Knock → Shale → overpass → the map), then the play-ch1 QA report.
- **Done 2026-11-05 (evening), the owner's "humans that look and move like humans" and "overhead like BG3/DOS2":**
  the rule is now a measured gate (`docs/PEOPLE_MOTION.md`, CLAUDE.md §2, QA.md): `HumanMotionGateTests` +
  `MotionProbe` measure every frame, on people made by `PeopleService.Animate` / `Walker.Animate`, arms, elbows, hands to
  thighs, fingers, shoulders, head (pitch, turn on the chest, roll), soles (baked mesh), stance, sliding feet, walking
  skate and stance height, clipping (hand/forearm inside torso or thigh), the conversation turn and two people talking;
  writes `unity/test-results/motion_gate.{json,md}` and captures at the game camera. It found and fixed: **no captured
  clip ever looped** (settings set at OnPreprocessModel, where Unity has no clips: walks froze after a stride and were
  dragged; now `OnPreprocessAnimation` + `OnPostprocessAnimation`, height baked from the feet, turn and travel left as
  unapplied root motion; `TheCapturedClipsLoopAsTheirSidecarsSay`), claw hands (`HandPose` sets an absolute relaxed bend),
  heads wrenched round and tilted (`Gaze` holds yaw 24°, pitch, and levels roll), idle_c out (hands held up in front).
  Conversations stay overhead (`ConversationCamera` rewritten: one view at 48° pitch, 9 m, no cuts; tests updated).
  In progress: `FootPlant` rewritten as a bone-level two-bone leg solve after the animation (Unity's humanoid foot goals
  were missed by 4-7 cm), feet planted, flat, narrowed, stepping on turns; `ArmClearance` rest pull and per-thigh
  surfaces (`TorsoProfile.ThighL/R`, measured in `TorsoMeasure` from `RocketboxPeopleBuild`). **Next:** run the gate
  (`tools/unity/editor.sh test playmode "HumanMotionGateTests.PeopleStandAndMoveLikePeople"`) until it is green; then
  the full set (`EveryPersonStandsAndMovesLikePeople`, Heavy); the waiter-palms arm swing in the walk (forearm twist);
  then KnockTests/ChapterOneTests with the looping clips, and the play-ch1 report.
- **2026-11-06, the people gate (read `npm run people-gate` first; it is RED and has never been green).** The owner
  asked again why "humans that look and move like humans" is not obeyed. Honest state: the people do not pass; an earlier
  note here said walking passed "but for the sneak": wrong, every walk failed every run. Entrenched
  (`docs/PEOPLE_MOTION.md` §1.8-1.9, CLAUDE.md §2): the lock (no image, capture, build or sheet of people to the owner
  while red; `--release` refuses a playable build), verdicts hashed against the people's code and data and the gate's
  measures (`docs/qa/gates/motion_gate_inputs.json`: stale = red), green only over the whole cast, no commit may make a
  measure worse, every report opens with the gate's state. Found and fixed so far: the stride tool measured the feet on
  the capture room's z (the sneak cut at half a stride; `cmu2fbx.py`, sneak re-exported 39 frames); arms tested against
  the real skin (`BodySkin`, points from each body's mesh, posed every frame, searched as the gate searches) instead of
  ellipses; the elbow's carrying angle restored (a Humanoid elbow is a hinge); three arm holds that each own one joint
  (elbow to the waist at the shoulder, hand forward off the buttock, hand off the thigh at the elbow) replacing two that
  fought; the head's turn on the chest held to 26° (H2 now passes); `FootPlant` keeps the body's height on each foot's
  lowest sole point and lifts a foot the clip puts into the floor (heels went 2-3 cm through at every heel strike, 11 cm
  in the jog). **Next:** read the gate's result, fix what is left by measure (A1/A3/A4/C1 arms; F1/F4/F5 standing feet;
  W1/W2/W6 walking; T1, A6, W3), never committing a worse verdict; then the whole cast (`EveryPersonStandsAndMovesLikePeople`).
- **2026-11-06 (later), the gate's work so far** (red: 1070 of 4220 at 06:44Z; `npm run people-gate`). Found and fixed:
  the sneak clip played only its first 15 of 39 frames (a stale range in the .meta; `MotionImportPostprocessor` v6 takes
  the whole take, the clip test checks lengths); a retargeted stride is as long as the legs (`Pace`: the speed scaled by
  each body's leg length); the gate's C1 called points beside a shoulder or under a hem inside (now confirmed by ray
  parity on the baked mesh) and the game's skin test likewise (now over the skin, not beside it); the gate's skin-fit
  check (the game's skin points lie on the mesh, mean under 0.1 cm); A4 now over every vertex; walking: swinging feet
  held clear until they slow, planted feet locked on the point they stand on (heel, ball, toe as they roll); standing:
  hips low enough for both feet. Diagnosed: at rest the clips put the lower upper arm 2-4 cm into these bodies' waists,
  so the arm is pushed out; the hand-gap reading was wrong (a plane, not a patch) and turned forearms out: fixed.
  **Open:** the sneak still slides (its body faces away from its travel in Unity although not in the FBX: find why, or
  re-cut another forward sneak, CMU 142_22 or 139_31); A1/A3 after the hand fix; F4 (the turn steps); W1/W6 in the jog.
- **2026-11-06 (08:40Z), the gate's work, cont.** (red; quick set 624 → 440 past limits, not yet recorded: a verdict is
  committed only when no measure is worse than the committed one). Found by logging where each arm and sole touches:
  the elbows really rest on the waist (the shoulder hold is right) but the clips hang the bent forearm 15-23° out, hands
  12-17 cm off the thigh: a fourth arm hold, the upper arm's inward roll (`ArmClearance.TwistMax` 50°), brought them to
  2-5 cm; the upper arm held within 4° of the vertical at rest (A1). The body skin took garment linings (jacket hems'
  inside faces) for the body's surface and read a hand 4-5 cm into the thigh as outside: the builder leaves points whose
  normals face their bone out (C1 110 → ~55). Walking: the plant blended planted feet back to the clip on setting off
  (1 m/s drag) and locked a heel only once slow (3-4 frames of slide each strike): now feet that were down stay held
  and heels lock as they land; the soles come from each body's own mesh (`BodySkin.SoleL/R`: the ankle-based guess sat
  1-2.5 cm over the real heel); the pace plays one captured stride at a time at a cadence scaled to the body's legs
  (`Pace`, "LocoRate"; blending two subjects' strides slid men's feet at up to 4 m/s), the slowest gait that reaches
  the pace; townsfolk now set their pace through `Pace` as the walker does (they bypassed it). The gate no longer counts
  its own teleport between walks as a skate. **Open:** A4 (hands' p98 in idle_b), A1 (men), C1, W1/W6 (start/stop and
  heel strike residue), the sneak (still slides: re-cut), F4 (turn), T1; then the whole cast.
- **2026-11-06 (09:55Z), resting arms by reach** (red; committed quick-set verdict 437; runs since at 323-352). The four
  resting holds are replaced (`ArmClearance.RestReach`): the hand is placed beside the thigh's widest along its own
  height, `SkinGap` off the skin, a little forward, at the height the arm reaches with the elbow bent ~15° (each person's
  bend and forward vary by name), the arm solved to it (two bones, the elbow back), the place nudged each frame by the
  hand's real gap, and the elbow swung off the waist about the shoulder-wrist line (the hand stays). A2 and A3 now pass;
  A4 151 → 85, C1 → 55. Also: the pace picks the slowest gait that reaches the pace (the run's arms swung past W3's cap);
  a moving arm's swing is eased forward and back past 33° after the clearance. **Open:** A1 (~86), A4 (~85), W1/W6
  (start, stop, heel strike), the sneak, F4 (turn), T1; then the whole cast.
- **2026-11-06 (12:20Z), arms on the skin, steps in the turn** (red; committed quick-set verdict 304; runs since at
  231-256). The resting arm's controller bends the elbow first and only then stands it out (out first stood broad men's
  upper arms 19-28° off the vertical, A1), lets an arm at rest press half a garment's thickness into canvas and webbing
  (`ClothGive`, never the bare skin), and straightens the elbow when the forearm passes 28° (A3). The body skin's builder
  had left out the chest's own points (it judged torso faces against the shoulder's bone, not the spine's) and its depth
  test looked in 3 cm cells (a hand deep in a thigh read as outside): both fixed. The stride's swing is eased only while
  striding (it was easing waves and shrugs), and also past the skin's range; the skin itself now holds the arms out to
  60 m, as far as people are fully animated (far walkers clipped their chests, C1 50 → 39). Turning in place, each
  step lifts, crosses and sets down (it followed the turning body to its last frame: 10-16 cm/s slides as it touched,
  F4) and lands on the frame that would take it past its end (the first and last frames stood the foot 2.5-3 cm up at
  any frame rate, F1). **Open:** A1 (~85), A4 (~44), C1 (~39: gesture hands into the thighs), W1/W6, the sneak, then
  the whole cast.
- **2026-11-06 (13:30Z), what the game's skin got wrong** (red; committed 304; runs at 238-413 while finding it). Logged
  where the game pushes an arm and what it pushes against: (1) a lone skin point on the upper back, 17 cm from its
  neighbours, stood for a 17 cm patch and read arms 14 cm out to the side as inside the torso, so they were pushed
  out (A1 79-88 → 28 with the patch capped; `BodySkin.PatchMax` 6 cm, as 4 lost real hand clips); (2) the chest's side
  under the arm had no skin points at all (nearest 5.5-7.6 cm off): the builder told parts apart by the nearest bone in
  the bind pose, where the arms stand out and the chest's side lies nearer the upper arm's line; now by what carries
  each vertex (people rebuilt). Feet: held feet are set down on the ground and get no swing clearance (W6 26 → 10);
  the swing clearance is keyed to the clip's lowest sole point, the point the gate measures (W6), and a released foot
  rises before it slides back; turn steps lift, cross and set down (F1, F4 → 0). Gait clips re-cut keeping each
  stride's own heading, surge and sway (`cmu2fbx.py`, baked into the pose on import). The resting hand is placed no
  further out than a hanging arm reaches (a few-frame glitch threw arms to 31-41°). The forearm held within 25° (A3).
  **Open:** the jog's and the sneak's W1/W2, C1 after the rebuild, then the whole cast.
- **2026-11-06 (16:10Z), verdict 304 → 196, no measure worse** (red; committed `9f9f7b9`). The body skin's parts are
  now told apart as the gate tells them, in the Humanoid's neutral pose (the builder poses a copy; people rebuilt), so the
  chest's side under the arm is in the game's skin (C1 back under 50 with arms closer in). Feet: a held foot is caught
  at 2.5 cm (where the gate counts a sole as down), stands on its ball rather than its toe's tip, and its pivot moves to
  whichever sole point is lowest; a foot near the ground with its ankle low is pointed no more than 25° toes-down and
  its toes are straightened (the jog retargeted onto broad men landed with the toe tip 14 cm under the ground and was
  held up on it); a landing foot gets no swing clearance, a released one rises at once; standing steps 0.28 s. Arms:
  a stride's ease that pushes the hand into the body is tried at half. The gate's soles trace now starts afresh each run
  (it was appended to: earlier analyses mixed runs). **Open:** A1 61 (men's upper arms against the chest's side), W1 30
  (jog and sneak), W6 23, A4 21, C1 47, W2 10 (sneak), T1 3; then the whole cast.
- **2026-11-06 (later), the arms off the chest's sides, the feet on the capture's own path** (red; committed 196; runs
  g76-g81 while finding it). Arms: the vest's, bomber's and straps' side panels under the arms are thin (RBS2 skin: a
  side share per point, the layer 4 mm there), the torso's and thighs' sides sampled at 1.5 cm; the skin's depth test
  takes a deep armpit contact (DeepAcross) and calls a point inside when two of its three nearest planes agree; walkers
  keep their skin clearance at any range (C1 47 → 16, A4 21 → 13). Feet: walking, each foot now goes along the ground
  where the captured subject's ankle went (the clip's own foot goal, scaled to the body), not where the retargeted leg
  puts it: a leg of other proportions bent to the clip's angles drifted through every stance, 12 cm in the sneak's
  crouch (W2 10 → 1, W1 30 → 21); a foot let go gets its swing clearance that same frame; the landing pitch limit is off
  again (it turned feet up about the ankle and stood the jog's stance foot 3-8 cm up, W6). g80: 137, but W6 24 and F5 1
  (each one worse than the committed verdict), so not committed. Then: a foot let go lifts to its swing clearance at once
  only while the other foot is down too (lifted when it was the last foot down, slow, it stood 3 cm up bearing the
  weight, W6); the soles' points are chosen as the gate chooses its own (its parts, not each vertex's bone; people
  rebuilt); a held foot keeps the heading it came down with. **g84 committed: 196 → 132, no measure worse** (A1 59, W1
  21, C1 17, W6 17, A4 15, F4 1, T1 1, W2 1). **Open:** W1 (the jog: a held flat foot's other sole point still moves
  0.16-0.19 m/s; next, a held foot keeps its roll too and takes only the clip's pitch), W6 (the sneak, the jog), A1 (men's
  upper arms on the chest's side), C1, A4; then the whole cast.
- **2026-11-06 (evening), the feet solved in the quick set; the gate made reproducible** (red; committed 132; runs
  g85-g96). Feet: a held foot keeps the turn and roll it came down with and takes only the clip's pitch (its sole kept at
  its height through that turn); walking, the last foot down stays down until the other is (no flight in a walk); a foot
  let go lifts at once, and takes the swing's full clearance, only while the other foot is down; the game's turn to face
  someone 1.05 s for 180°. W1 21 → 0, W2 1 → 0, W6 17 → 13, T1 → 0. Arms: at rest the hand rests beside the thigh or on
  its front, whichever hangs nearer under the shoulder (a lean took the shoulder 13 cm in from its hip); an elbow pushed
  by the body stands out only while the upper arm is within 17°; the belt 1.1 cm off the skin (people rebuilt); moving
  arms 6 mm further off the body (a uniformed man's swing). **The gate now runs at a fixed 1/60 s of game time**
  (`Time.captureDeltaTime`; the test machine's frames had run 4-131 ms and the same code's verdicts differed by 3-6 a
  measure), documented in `docs/PEOPLE_MOTION.md` §1.9. g95: 95, all better but A4 16 (one cell at exactly 6.0 cm).
  **Open:** A1 54 (broad and uniformed men's arms stand out over their waists at rest; looks), A4 (men's resting hands
  6-14 cm off the thigh), C1 12 (one uniformed man: the game's skin stands about 1 cm under his uniform's surface at
  the chest's side), W6 13 (the jog's push-off); then the whole cast.
- **2026-11-06 (late), quick set 132 → 94 → 82 committed** (red). g96: a resting hand 6 mm off the clothes (A4); g98:
  the resting palm turns in and a little back, thumb forward, at most 35°, half in the forearm and half at the wrist (a
  relaxed hand hangs palm in; the clips' hung palm back, their width across the leg; turned fully in, the curled fingers
  pointed at the thigh and stood the arm out, A1 +4). Tried and reverted: choosing the hand's place by the solved upper
  arm's angle (A1 54 → 86: the place jumped about); the elbow kept at the skin with the clothes giving 30 % (C1 better,
  A1 54 → 67). **Seen in the gate's own captures (for later, S2):** white streaks on the side of an older man's head
  (hair cards); his left knee bent inward at rest; the vest layer reads as a stiff slab; a business blazer (lore: only the
  megacity's rich) whose stiff hem stands his hands out. **Open:** A1 54 (four broad or uniformed men, 20-25°, in every
  standing state), W6 13, A4 9, C1 5, F4 1; the whole cast running now.
- **2026-11-06 (night), the whole cast measured** (red; whole-cast verdict committed `60642cc1`). 79 people at the fixed
  step: **1513** past their limits — A1 742, A4 511, W6 116, C1 90, A3 33, W3 10, F4 7, F5 2, F1 1, F2 1; **W1 and W2
  none** (the feet's slide and pace are solved across the cast). The resting arms are 83 % of it, almost all men: every
  family of men fails A1 (cap_* 222 in 14 people, Male_Adult 146 in 15, Construction_Male 81, Business_Male 69, Medical
  86, rel_* 50, Police 28), women hardly (Female_Adult 9 in 4). 28 people fail A1 in all 17 standing states, mostly
  uniformed or coated bodies whose Rocketbox outfit carries stiff gear in the body mesh (duty belts, lab coats, a
  blazer's flared hem). Traced (`_x`, Male_Adult_12): the elbow on the side the idle leans toward is pushed out by the
  waist at elbow height (lean 0.5-0.8, bend at its most), the other arm hangs at 9-14°. Tried: counting only the upper
  arm's lower part as touching (A1 54 → 29 on the quick set but C1 5 → 61, the elbow sinking into the waist; told as
  the gate tells it, A1 57: reverted). **The conflict is geometric** (waist and stiff clothes beside the elbow wider
  than an arm hanging within 20° allows, the gate counting a sunken elbow as C1). **Next:** (1) the off-lore stiff
  outfits (uniforms, lab coats, blazers: lore allows suits only on the megacity's rich) reworked or kept to roles where
  they fit, a cast decision to put to the owner in words; (2) for the men in plain clothes, the elbow's response to the
  waist in the leaning idles; then W6 116 (the jog's and sneak's stance), C1 90, A3 33.
- **2026-11-07, the resting arms' real cause, and the flank correctives** (red). The resting arm is now placed upper arm
  first (`ArmClearance.UpperFirst`: the upper arm hangs from the shoulder, out only as far as its contact needs, 3-17°;
  the forearm reaches the hand's place beside the thigh from the elbow so placed; the elbow's bend held 10-28°, since a
  hand straight under a hanging upper arm left women's arms 1-4° from straight, A2); a push that clears the upper arm off
  the body keeps the hand where it was placed (the forearm turned back at the elbow: turned out at the shoulder, the
  whole arm had carried the hand 5-9 cm off the thigh, A4); a foot pushing off into a jog's flight lets go at 1.2 cm
  (held to 3 cm it rose slow and still, W6). Quick set g103 152 → g104 92 → g105 80 (A1 36, A4 27, C1 7, W6 9, F4 1)
  against the committed 82 (A4 and C1 still worse: not committed). **The cause:** in the whole cast's contact log every
  upper-arm contact that holds an arm out is the arm 18-21 cm below the shoulder against the chest's side, 30-40 cm
  above the hips, never the waist: a skinned mesh does not give there as flesh does. **The fix, built:** flank
  correctives (`Editor/Build/BodyCorrectives.cs`): per person, with the arm hung 6° from the torso's line, the two
  surfaces' overlap (+3 mm) taken 60 % by the chest's side (pressed in toward the spine, at most 1.2 cm) and 40 % by the
  arm's inner side (at most 7 mm), smoothed and welded, written beside the FBX (`<id>_flank.bytes`); the importer adds
  them to the body's mesh as `sf_flank_L/R`, the shells cut from it take them (RBL2) and the game's skin points too
  (RBS3); `ArmClearance.Flank()` weighs them every frame (full while the upper arm hangs within 25° of the torso's line,
  none past 45°).
- **2026-11-07 (later), the whole cast with the correctives** (red, not committed: five measures worse). 1513 → **1387**:
  A1 742 → 595, W6 116 → 52, W3 10 → 9 better; A4 511 → 564, C1 90 → 101, A3 33 → 51, F4 7 → 10, F5 2 → 3 worse.
  Quick set g106 60 (A1 54 → 18 with the correctives), g109 60. The contacts across the cast are two kinds: the upper
  arm against the chest's side 30 cm above the hips (the uniformed, coated and broad men: their overlap with the arm
  hung at 6° is 3.5-8.6 cm, more than the correctives' 1.9 cm) and the hand against the thigh 10-20 cm under the hips
  (everyone): placed into the thigh in some frames and pushed out of it at the shoulder, the hand hung 6-9 cm off it
  in others (A4). Tried and kept: the hand turned at the wrist to hang along the leg, the elbow's bend from the upper
  arm tilted back; neither moved A4. **Next (building):** the hand set at its gap on its own points within the frame,
  turned at the elbow (the slow nudge of its place switched off); the correctives' caps 2.5 cm (chest) and 1.5 cm (arm),
  taken over seven places of the arm where it really rests; then the quick set and the whole cast.
- **2026-11-07 (morning), whole cast 1513 → 1215** (red, not committed: A2 and C1 worse). A1 742 → 596, A4 511 → 283,
  A3 33 → 2, W6 116 → 59, F5 2 → 1; **A2 0 → 152** (the uniformed and coated men's elbows bent past 35°: the hand drawn in
  to the thigh from an elbow out over a duty belt) and **C1 90 → 103** (two men: a forearm's inner side between the
  game's points, 3 cm apart, 1.7 cm into the hip; an upper arm's top band missed). Kept since the last entry: the hand
  set at its gap within the frame along the leg's own facing, twice (before and after the arm is cleared of the body);
  the forearm's corrections within 28° of the vertical and out of the hip; a forearm hanging past 28° brought back by
  the elbow; a push off a surface facing along the arm goes sideways; the game's skin points posed by every bone that
  moves them (RBS4: the hips' points had stood up to 2.5 cm off the skin; now 0.0) and every 1.5 cm on the hips'
  up-facing tops. **Next:** the hand's correction kept within the elbow's bend (33°); the arms' points every 1.8 cm;
  the people rebuilt; the quick set, then the whole cast.
- **2026-11-07 (late morning), whole cast 1215 → 1081 → 1146 → 1073** (red, not committed). The best (full7, `ed2d4f8b`):
  A1 742 → 605, A4 511 → 310, A3 33 → 2-5, C1 90 → 73, W6 116 → 54, W3 10 → 9, A2 0; **still worse only F1 1 → 2,
  F4 7 → 10, F5 2 → 4** (standing feet after a gesture: a weight-bearing foot sliding past 10 cm/s in 2-5 % of the frames,
  a foot up 13 % of the time against 12 %). Tried: standing feet let go of a hold slowly (W6 54 → 101, F4 unchanged:
  reverted); a landing foot held down at once only on the move (kept). Nothing changed since the committed verdict
  touches the standing feet, and two runs differing only by a diagnostic differed by 3-9 failures on the arms' measures:
  **the same code is run again now (full8) to measure the gate's run-to-run spread** before more is changed for F1/F4/F5.
- **2026-11-07 (afternoon), the gate made deterministic; whole cast 1105** (full9, red, not committed: F4 7 → 13 and
  W1 0 → 6 worse). The run-to-run spread was the gate's own timing (waits and mesh bakes on the editor's clock, people
  made in a frame timed from another pose, clocks from differences of the absolute time): now frame-counted, two fixed
  warm-up frames, the probe's and the arm clearance's own clocks from 0; two runs of the same code give the same
  failures. full9 against the committed 1513: A1 742 → 602, A4 511 → 327, A3 33 → 4, C1 90 → 80, W6 116 → 59, W3 10,
  F1 1, F2 1, F5 2, A2 0. Since: the jogging foot let go of at 2.5 cm and kept from locking again until it leaves the
  ground or swings (the women's jog W1 gone; the men's walk W1 came back and is fixed by the swing); **F4 traced**: the
  standing feet's slides after a yawn and in a look were a foot still in the air, mid-step, when the state began, taken
  for one bearing weight against its lowest so far: the probe now judges it against its lowest in the whole state, as
  the measure's definition says (docs/PEOPLE_MOTION.md F4); **W6 in the jog traced**: the foot let go of into the
  flight crept at 0.4-0.5 m/s as the clip lifted it 4-5 cm in a frame. Then, quick set by quick set (41 in the
  deterministic baseline → 47 → 44 → 37 → 36 → 38 → **35**, W1 0): a foot lifted into a jog's flight goes with the clip
  at once (eased out over 0.05 s, one let go of on the ground as a jog set off was carried along it at 4.7 m/s); any
  foot let go of while jogging locks again only once it has left the ground (its ankle runs ahead as the heel rises
  and read as a swing); and **the player's body gets up to pace and stops at 6 m/s², as the townsfolk do** (at 10 it
  jogged from standing in one step, the strides lagged the body by up to 1.2 m/s and the planted foot slid; people take
  two or three steps to get up to a jog). The gate's walks take the walker's own value. **Whole cast 1513 → 1053,
  committed** (full10, no measure worse): A1 742 → 604, A4 511 → 328, W6 116 → 23, A3 33 → 5, C1 90 → 79, F4 7 → 0;
  W3 10, F1 1, F2 1, F5 2 as they were; W1 0, A2 0. Still red.
- **2026-11-07 (late afternoon), the arms.** What holds a resting arm out, counted over the whole cast's contacts (the
  push that turns the arm, per state and side): the hand on the thigh 1830, the forearm on the thigh 521, the upper arm on
  the chest's side 238. Tried: the flank correctives' caps to 5/2.5 cm for the men whose padded jackets and vests are in
  the body's mesh (overlap 6-10 cm): 1053 -> 1030 with A3 worse, reverted (their arms are held by gear at the torso's
  side and back, the belt and the thighs); the correctives weighed off as the arm swings forward or back (kept, 1051, A1
  +2); the hand and forearm turned out of the thigh and hip at the elbow before the shoulder: A1 604 -> 518 but A4 328 ->
  492 and A3 5 -> 17 (for the forearm's own contacts the hand swung off the thigh). Now: the elbow-first turn for the
  hand's contacts only, within the forearm's 25°; then, run by run (a picked set, GATE_PEOPLE, reproduces the whole
  cast's people exactly in a quarter of the time): the shoulder turned first for the upper arm and forearm only, then
  the hand at the elbow, then the shoulder again for what is left, repeated (once, a hand 5 cm into the thigh was left
  1 cm in it: the trace now carries each hand's depth at every step of the clearance), at most 12° in all (a gear-held
  man's forearm stood 60-67° off the vertical); the forearm's hang kept by up to 10° at the shoulder; resting hands
  4 mm off the body. **Whole cast 1053 -> 977, committed** (full18, no measure worse): A1 604 -> 578, A4 328 -> 312,
  C1 79 -> 45, A3 5, W6 23, W3 10, F1 1, F2 1, F5 2. Then a resting hand off the thigh curls in at the wrist toward
  it (as a relaxed hand's fingers rest on the leg though the wrist stands out over a hip or a pocket), at most 20°, to
  1.5 cm off the body by the game's points, never into it: **whole cast 977 -> 848, committed** (full20): A4 312 -> 190,
  C1 45 -> 42, A1 578 -> 574, the rest as they were. Tried and not kept: the elbow's turn past the forearm's resting
  hang (no change); the elbow for the forearm's outer half (A1 down, A4 93 -> 125 on the picked ten). Still red.
- **2026-11-08 (night), the arms again.** Kept: moving or gesturing, the forearm's outer half and the hand are turned
  out of the body at the elbow (at most 20°), before the shoulder, as a person moving keeps a hand off the hip: C1
  42 -> 31 over the whole cast (full22, 838), but A4 191, one worse than the verdict, so not committed. The cloth
  between a resting arm and the body may give 50 % of its thickness (85 %: a gear-held man's A3 and C1 worse; 70 %: A4
  190 -> 178 and C1 32 but one woman's resting hand was placed 3.4 cm into the thigh through her trousers, standing
  her arm 31-41° off the vertical in five states, A1 +1; 60 %: no A4 gain). Tried and reverted, each by a picked set:
  the upper arm back in at 4 mm (A4 worse); the forearm's line rate-limited at 90°/s and the hand drawn in at 1 cm a
  pass (the spikes come from the rest arm's own placement, unchanged); the curl to 1.3 cm off the body (A4 192). Now
  the wrist's curl tries the whole turn, then half, then a quarter, before none, so a hand that one full curl would
  press into the leg still curls part of the way: **whole cast 848 -> 837, committed** (full25, no measure worse): C1 42
  -> 31, A4 190, A1 574, A3 5, W6 23, W3 10, F1 1, F2 1, F5 2. What holds the men's arms out, from the trace (it now
  carries the point that holds each resting elbow): the elbow itself rests on the waist 32-37 cm above the hips, the
  upper arm's third nearest it on the torso (the out-angle 13-17°, its most 17°, and still 2-7 mm in; a gear-heavy man
  3.3 cm), and on top the shoulder's pushes, median 3-5°, p98 10-14°, for the forearm on the hip (14-28 states a man).
  Now: at rest the forearm's outer part (12 cm and more from the elbow) is turned out of the hip at the elbow before the
  shoulder, and the hand drawn back to the thigh after it whole, else half, else a quarter; on the picked ten 182 -> 150
  (A1 150 -> 122, A4 23 -> 21, A3 2 -> 1, C1 1 -> 0). full26 (816) not kept: A1 574 -> 523 but A4 209 (one man's
  hand turned 10 cm off the thigh with the forearm: the elbow's turn now keeps the hand within 2 cm of where it hung,
  else a smaller share, else the shoulder) and C1 43.
- **2026-11-08 (morning), the game's skin.** The C1 that rose with the arms brought in were the game's own blind spots
  (a diagnostic in the baker, SKIN_DIAG, names each clip's vertex and the points about it): (1) coarse bodies' vertices
  stand 3-6 cm apart on the hips, thighs and the torso's side, and a hand over a triangle's middle lay 1.7 cm in while
  the nearest game point, 4.4 cm off, read it outside: the torso's and thighs' triangles are now filled with points every
  2.5 cm where no vertex stands within 2 cm, skinned by their corners' weights and set on the curved surface the
  corners' normals make (Phong; on the flat triangle a thigh's point lay up to 0.4 cm under the planes the gate measures
  by); (2) the hands' points every 1.2 cm (at 2 cm fingers between them lay 0.8-1.1 cm in the thigh); (3) the skin under
  a garment of the body's own mesh (a skirt's, a coat's, trousers') left out: its points lay nearer a pressed hand than
  the garment's and read it outside; (4) the soles' points from the mesh's own vertices again (filled points on a foot
  moved its heel and ball: W1, W6). full27 (fill only, 512: A1 313, A4 56, A3 0, C1 94) showed the arms' gain; the picked
  eleven with all four: 106 -> 68 (C1 5 -> 3, A1 74 -> 53, A4 15 -> 3, A3 2 -> 0). full28 running. Cost: the skin points
  about 3x (16 MB of skin data in all), the gate's whole cast 35 -> about 70 min: to trim (task H3c: the fill only within
  the arms' reach; the spacing computed in the baker; the pose in Burst jobs).
  full28 (562, every measure better: A1 446, A4 77, C1 9, A3 0, W6 19, W3 8, F5 1) was NOT committed: the test was stopped
  at its 2 h limit in its last batch and still wrote a verdict, of 70 of the 79, as the cast's. Now the whole cast's test
  runs to 4 h, the verdict records the people it measured and the cast, and `tools/qa/people_gate.mjs` holds one short of
  the cast red (INCOMPLETE). The cost, measured (the report carries each stage's): the arm clearance 12-14 ms a person a
  frame in the editor, 7-8 thousand skin asks; the skin's pose under 1 ms. A second, finer filing did not help (reverted);
  a range of points asked at once in a Burst job (`BodySkin.DepthRange`, the same reckoning as `Depth`; `SKIN_CHECK=1`
  compares every answer) took it to 7.4-10.2 ms with the same verdict on the picked three (24 past their limits; two
  cells differ in their last digit: Mono's and Burst's float rounding). **Whole cast 837 -> 592, committed** (full29, all
  79 measured, 93 min, no measure worse): A1 574 -> 462, A4 190 -> 83, C1 31 -> 11, A3 5 -> 1, W3 10 -> 8, W6 23, F1 1,
  F2 1, F5 2. Still red.
  **Next:** A1 462 (the men whose elbow rests on the waist at the out-angle's most, and the gear-held men); A4 83; W6 23
  (the women's jog); C1 11; then the clearance's cost on device budgets (task H3c).
  Since: the broad men's resting arms traced (the out-angle at its most, 17°, the elbow still 0.2-2.6 cm into the waist at
  its side, the shoulder's pushes 2-7° on top: at the correctives' reference the elbow lay 6-8 cm into the waist, a
  jacket's with it): the flank correctives to 4 cm on the chest's side and 2 cm on the arm's (A1 0.5-0.8° lower on those
  men, the picked twelve's cells as they were: the cells near 20° will tell); the elbow's turn from 6 cm from it (no change,
  reverted). The women's jog (W6) traced: slowing from a jog both feet were up at a walk's pace, the last foot down let go
  as a jog's and rising with the clip, still; now below 2.4 m/s a slowing body walks (its last foot down waits for the
  other), and a sole nearly still in the air with the other up is set down by the hips (by the soles as last shown):
  the picked nine 10 -> 5, the rest at the cap's edge but for the bend's push-off (a foot held down while the clip lifted
  it, let go 5.4 cm up with its heel slow: to look at). full30 (569: A1 451, W6 11, C1 9) not kept: A4 83 -> 85 on the
  gear-held men whose deeper correctives changed (their hands 6.0-6.3 cm off the thigh): the correctives back to 2.5 and
  1.5 cm. **Whole cast 592 -> 580, committed** (full31, all 79, no measure worse): W6 23 -> 11, the rest as they were
  (A1 462, A4 83, C1 11, W3 8, F5 2, F1 1, F2 1, A3 1). Still red.
  **Next:** the deeper correctives only where they do not move the hands (A1 451 there); the bend's push-off (W6); A4 83;
  C1 11.
  Since: the chest's side given 4 cm from 2 cm under the elbow up and 2.5 below it, the arm's 2 cm (people rebuilt); the
  forearm's aim at rest to 27° (no change in the pick: taken back). The gear-held men's A4 traced with the gate's worst
  hand per state (its hand and body vertices, the game's own points then): the game's skin had the hand 0.5-1.7 cm off
  the thigh where the gate read 6.0-6.4 cm, because the gate measured to the thigh's nearest *vertex* and these thighs'
  vertices stand 6-7 cm apart. **The gate's A4 now measures to the hips' and thighs' surface** (the nearest point on
  their triangles; never more than the vertex's gap, so no hand reads nearer than it is; `docs/PEOPLE_MOTION.md` A4):
  the picked two's A4 9 -> 1 (the one left real: Police_Male_06 on the slope, 10.6 cm off for a sample, the arm pushed
  out to 24.6°). **Whole cast 580 -> 532, committed** (full32, all 79, no measure worse): A1 462 -> 451, A4 83 -> 48,
  C1 11 -> 9; A3 1, W3 8, W6 11, F5 2, F1 1, F2 1 as they were. Still red.
  **Next:** the two gear-held men whose arms stand far out (cap_Military_Male_03n and cap_Police_Male_03n: 73 of the 532,
  A1 33-48°, A4 11-19 cm, W3 in the walk; a back-facing point of the chest's gear at the side holds the upper arm out),
  traced; then the broad men at 21-25° (A1), the bend's push-off (W6), C1 9.
  Since: the two traced. Their avatars are a true T-pose like every Rocketbox man's (rig report), and their flank
  correctives are at full weight at rest; their elbows lay 2-4.5 cm into the vests at the out-angle's most. The
  correctives' caps raised for the gear-held men (the arm's side 4 cm, the chest's 6 by the elbow, each its share of the
  overlap; 16 bodies rebuilt): A1 on three broad men 51 -> 37, the outliers unmoved, W3 +1. The report now names the three
  skin points that judged each push's arm point inside, and their verdicts: points 6-10 cm away, 2.5-6 cm behind their
  planes and 5-8.5 cm across, read as under because the depth test let a patch reach 3x the depth across, unbounded.
  Capped at 4 cm (the case it was for: 1.6 deep, 3.2 across): on the gear-held men and the clip-prone women (20 picked,
  one listed twice) A1 221 -> 206, A4 39 -> 25, C1 9 -> 4, W3 8 -> 6, nothing worse; cap_Military_Male_03n 37-44° -> 24-29°.
  cap_Police_Male_03n stays at 31-35° on real contact (his vest's side 2 cm from the arm's line). full33 stopped (the
  owner asked for pictures as the work goes, 2026-11-08: progress pictures go to him marked with the gate's state).
  **A1, found at last by measuring each step** (the trace now records the upper arm's angle after each step of the
  resting clearance, its lean out and forward, and how far the corrective moves the point that holds the elbow): the
  out-angle controller stops at its 17° with the elbow still 1-2.6 cm in, and the shoulder's push adds 2-7°; all of it
  sideways. Every Rocketbox man has the same skeleton (shoulder joints 21.4 cm out): the slim men's chests stand 3-7 cm
  inside the joints under the arm, the broad and jacketed men's 0-1. Four faults, each fixed in the build: (1) the
  correctives' smoothing left the coarse jackets' dents a third deep (the chest moved 0.3-0.7 cm where 2-4 were needed):
  never shallower than needed now; (2) they measured the arm unrolled, while at rest it is rolled in up to 65°: the
  sleeve's widest at each length now; (3) skin points were given to the arm by place alone: a point the arm's bones do not
  move is the torso's (31-79 a body); (4) the jacket's webbing under the arm, which the arm moves, lies 10 cm in from its
  bone and is dragged into the chest as the arm hangs: arm points past 8 cm (forearm 7) off the bone are left out (to
  run). Also the forearm by the elbow in the correctives, and the waist's cap to 6 cm. Male_Adult_05 17 -> 8 cells.
  full34 (the whole cast on 1-3) running.
  **Whole cast 532 -> 233, committed** (full34: A1 451 -> 185, A4 48 -> 22, C1 9 -> 8, W3 8 -> 3, A3 1 -> 0). The webbing
  filter (4) was tried and taken back: the far points were the bulky sleeves' own surface (A1 100 -> 22 on seven men, but
  C1 0 -> 112); the correctives fold far sleeve points and the forearm's bulk instead (full35: 201, but A4 22 -> 35 on
  cap_DM01s, whose hand the game holds off gear 3 cm out from his thigh: not committed, to fix).
  **The owner's review of two standing men (2026-11-09): "looks like he needs to urinate" (a crouch on knees bent and falling
  in) and a hip thrown out with the other knee turned in. The gate passed both: it did not measure the legs or the pelvis.**
  Now it does (K1 the straighter knee's bend, K2 a straight knee turned in from the front, K3 pelvis tilt, K4 hips past the
  outer foot, K5 a bent knee pointing in from its foot; `docs/PEOPLE_MOTION.md`). The cause: the idles leave the feet 3-6.5 cm
  up on these bodies and the foot planting lowered the hips by the higher foot's need, folding the standing knee 25-35°;
  the leg solve kept the clip's knee plane (turned in); the idles tilt the pelvis 7-8°. Now, standing: the hips lowered
  just enough for the more stretched leg to stand straight (0.9995 of its length) to its planted place, the other bent; a
  standing knee bent over its foot; the pelvis levelled to within 4° holding the chest (the thighs hang from the spine on
  these rigs). Tried and taken back: the lower foot's leg alone (heels 2-3 cm up, F1 93), drawing the far foot in (it slid,
  F4 130). On five people the leg measures 208 -> 16. full36 (the whole cast, 518; not committed: A4 30, W6 19, F5 3 worse
  than 233's) showed what was left, each fixed and checked on seven people (pick78-82; K1 22 -> 0, K4 6 -> 0, K5 5 -> 0):
  crouched to sneak the legs stay the clip's (straightened, the first strides floated a foot 8.7 cm, W6); the legs' needs
  read the ground under the planted place (the slope); a weight-bearing foot steps after 0.05 s of the weight going over to
  the other leg, the hips rising onto it at 60/s (lifted at once, the other knee stood bent 30-50° for the step's first
  frames, K1; waited 0.12 s, the foot hung and slid, F1/F4); a stepping foot lands within its leg's reach; a planted foot
  out of reach rises straight up; a bent knee aims over the foot as planted (K5); the outer foot steps out under hips a
  gesture swayed past it (K4, the owner's thrown hip). Pictures to the owner (marked red). Left on the seven: A4 on
  cap_DM01s (hand 6-7 cm off his thigh: the forearm held off his hip by the clearance, new since the stance work; testing
  the pelvis levelling as its cause) and Police_Male_06 (his vest holds both elbows out, A1/A4, as in 233); F1 2.5-2.9 in
  the turn. Then the whole cast again, committed only if no measure of 233's is worse.
  full37 (stopped after two batches) showed the turn's F1 on four more men: turning, the bearing leg's planted foot fell out
  of its reach as the body turned over it and hung 1-3 cm up while the hips came down at 25/s; now while a foot steps the
  hips follow the bearing leg at 120/s both ways and the weight goes over in 0.034 s (eight people: F1 in the turn 5 -> 0,
  K1 20 -> 1). The clip's foot goals are read in the IK pass (read in LateUpdate, Unity warned every frame: 16-40 thousand
  stack traces, hundreds of MB of log, slower runs; measures unchanged). cap_DM01s's A4 (hand 6-7 cm off the thigh) traced:
  SetHand refuses every inward move because the forearm would sink into his jacket's wide hem at the hip (letting moves
  through that leave the forearm no deeper made it 10 cm, taken back). full38 (whole cast): 230 (A1 155, A4 36, F1 7,
  F5 6, K4 5, K1 2; not committed: A4, F1, F5 worse than 233's). Then: a step begun this frame moves the hips onto the leg
  that stays in that same frame (no wait: the waiting foot rose out of reach, F1; Wood_Male_01's foot hung up 44 % of the
  time, F5/K4); a hand past the skin's reach of the thigh is drawn in all the same (Male_Adult_02 A4 7 -> 3); the flank
  correctives give the torso 75 % of the overlap up to 8 cm (gear-held men A1 96 -> 89). full39: **199** (A1 136, A4 30,
  C1 6, F1 9, F2 1, F3w 1, F5 1, K1 1, W3 3, W6 11); not committed: A4 30 > 22, F1 9 > 1, F3w 1 > 0. F1 is the step's
  first frame (the hips rose onto the other leg in that frame while the foot's lift was still nought: 2.8-3 cm, neither
  down nor stepping): the step now starts a frame into its lift; F3w: the sway step held to the stance's width.
  **The gear-held men's A1, traced step by step** (ten men): every one rests at the upper arm's 17° cap (AbdMax) with the
  elbow still 0.5-2 cm into the vest or jacket, then is turned out to 21-23° by the shoulder's hold; the line from the elbow
  to a hand at the thigh passes through the gear's bulge. More corrective room barely moves them: the gear itself has to
  lie closer at the sides (Police_Male_06's vest and holster are in his body mesh, no material of their own).
  Since: a step starts a frame into its lift with the hips all the way onto the leg that stays in that frame (ten people:
  F1 8 -> 0, K1 spikes gone); the sway step held to the stance's width (F3w 1 -> 0); the flank correctives make room at
  the waist for the forearm leaning 10-20° in from the elbow toward the thigh, as a resting arm's does (ten gear-held men:
  A1 89 -> 78, cap_DM01s A4 13 -> 7). Police_Male_06's right arm is held at the lower third of the upper arm against the
  vest's side at chest height, swung 10° forward (outside the correctives' sweep): his A1 17 and A4 12 stay. full40: 171
  (A4 27 the only measure over 233's). A resting forearm may now press into the clothes by ClothGive's share along its whole
  length (given by the elbow only, a hand that would come in pressed the forearm's lower half into the hip's clothes and was
  refused: Male_Adult_02 A4 7 -> 1).
  **Whole cast 233 -> 165, committed** (full41, 2de9a4e2: A1 185 -> 118, A4 22 -> 21, F5 2 -> 1, C1 8, F1 1, F2 1, W3 3,
  W6 11; the legs measured: K1 1, K2-K5 0).
  **Next:** A1 118 (the gear-held men: Police_Male_06, cap_Police_Male_03n, Construction_Male_02, rel_MA15s,
  Business_Male_06, cap_Military_Male_02n: the upper arm against the vest's or jacket's side, the gear itself to lie closer at
  the sides, or the correctives' sweep to cover the arm swung forward); A4 21 (Police_Male_06 12, cap_DM01s 8); W6 11 (the
  women's jog); C1 8 (cap_Fire_Male_07n's gestures, borderline 0.5-0.6 by the waist); W3 3 (cap_Police_Male_03n's walk).
  Measured (RigReport): every man's shoulder joint stands 21.4 cm out; Police_Male_06's torso 20 cm under it is 20.6 cm out
  (0.8 inside the joint's line), cap_Police_Male_03n's 1.4-2.5 inside, Male_Adult_05's at it. Tried and taken back: the
  correctives' sweep widened to 8° out and 12° forward and back (ten gear-held men A1 78 -> 73, but Police_Male_06's A4
  12 -> 15: the whole cast's A4 would pass 21).
  **Next:** the arms that remain (A1 574, A4 190): the gear-held men (cap_Military, cap_Police, cap_Fire, Medical) and
  the broad-hipped men whose forearm already hangs at its 25° beside the thigh; the jog's W6 23; C1 42.
  Earlier note: the upper arm's
  peaks of 23-25° (A1) are the skin push for the upper arm against the chest's side in the idles' weight shifts, at
  once and released at 90°/s, while the controller's own abduction stays 8-12°.
- **2026-12-22, the fight's batch 2 landed: a man's one-handed guard and thrust on one take set, his hands up over a
  slip, the feet patch, and the rifle let go from the hand and its burst's recoil (LAND7 `l7e, its verdict landed by l7f3`; main commits).** Gate: red, 720 (the whole cast, 2026-12-22T17:36:53Z; 79 people,
  55,845 cells).
  - Whole cast 1,172 -> 720 failing cells; as judge() counts them: 1,172 -> 720 overall, everyday 0 -> 0.
  - What lands: the guard and the E15 thrust for a man (the old guard and thrust kept as spare clips), the slip yield pair, the
    held foot turning on its ball, a long gun put away let go from where the hand held it and the burst's recoil a nod without
    a lean, the fight's table at version 10, and the clip builder's fixes (rebuilds at 0.0); patches: m1melee:1, m1melee:4, m1melee:5a, m1melee:5b, m1melee:5c, m1melee:5d, m1melee:5e, m3feet:6, m2rifle:11-rifle, m3feet:7, m3feet:8, m3feet:9a, m3feet:9b, m3feet:10, KM:11-km, KM:12, m3feet:B1, KM:13.
  - The standing-foot pool record is generated again (141 clips): one old pool moves, unarmed_relax's (fist_relax_accad alone in
    its trial's pool, since the old guard leaves it); the thrust's trial gets its own pool; the old thrust's goes.
  - The four new clips' stance-width blocks: made by StanceWidthBuild.Capture in run l7e (the build's own playback; the tree's stance_sidecar.py block and place); controls fist_guard_accad and melee_thrust_built reproduced byte for byte from the same capture.
  - The thrust on the first capture: the thrust's travel along the root's forward, per man (his largest strike; cm): hips max 27.6, median 27.6; A1 combat:strike:melee (men): max 77.1 deg, p98 max 76.6, failing 0 of 6 (expected near 77 against the limit 88.5; no bar).
  - Keys worse than the verdict before, each in `docs/qa/gates/motion_waivers.json` with its cause and fix item: C1 combat:crouch 0 -> 3 (a new row); C1 combat:hit 27 -> 28 (a new row); Kb combat:crouch 1 -> 6 (a new row).
  - **Next:** the fight's remaining gate groups by count, each traced to its cause and removed there (docs/COMBAT_ROOT_CAUSE.md).
- **2026-12-22, the gate batch landed under the waiver policy: the merged landing tree measured on the whole cast (editor owner;
  LAND6 `l6a` placed it; LAND6V measured it after a disk stop at l6a's verdict; LAND6T `l6tw` put the same tree back with that
  verdict; main commits after the
  owner's Q9 = A and Core CI on `wip/gate-batch`).** Gate: red, 1,172
  (the whole cast, 2026-12-22T12:09:23Z; 79 people, 55,845 cells).
  - Whole cast 3,351 -> 1,172 failing cells. As `tools/qa/gate_ratchet.mjs` judge() counts them (the remeasured F1, F2, F3w,
    F4 and F5 left out while the measures' code changes): 2,449 -> 968 overall, everyday 1 -> 0.
  - What lands (the tree the landing-code proof lc3 passed on 2026-12-21): the fight's clips and the gaits placed and configured;
    their sidecars with the stance-width block and the plant record; the foot plant and the stance width at run time; the
    skin-sole grounding; the body/arm split with the knee tie and every body's skin bytes rebuilt; the gate's fixed clock and its
    hand-over (GateClock); the controller and Pace's speeds generated from the sidecars, with their guards; the root-motion step
    table and the aim blades (measured again on this tree), and Core's AppliedSteps.cs and AimBlades.cs generated from them;
    the root-motion table's generator fixed (RootMotionTableTests.cs: each clip measured alone with its in-memory twin, a
    window its clip's first pass, so a row, a window and a path depend on their own clip alone; TD `tda` proved it
    deterministic, and this landing's table equals TD's measured one, dates aside);
    the women's yield from the guard (Y1 rev 4: a heel-down enter and hold pair, the fight's table at version 9, the
    controller's fight layers rebuilt from it) on the standing-pool record (rev 3: `tools/unity/motion/standing_pools.json`).
    `motion_gate_inputs.json`'s people add AppliedSteps.cs, AimBlades.cs, Battle.cs, CombatCarve.cs and standing_pools.json.
  - Keys worse than on 2026-11-28 00:54, each in `docs/qa/gates/motion_waivers.json` with its cause and fix item: C1 combat:throw 53 -> 78 (its after raised); H3 combat:aim 1 -> 9 (its after raised); H3 combat:throw 0 -> 25 (a new row).
  - F4 yield: 79 (pre-waiver 61, since 2026-11-28T00:54:41Z, kept); the yield's matched pair (Y1 rev 4) is in this landing.
  - F2 combat:yield: its waiver renewed with the owner's approval (2026-12-22, for two verdicts): since 2026-12-22T12:09:23Z, pre-waiver
    0 kept, after 2 (this verdict's count; the row had after 25, since 2026-11-27T04:34:21Z); cause the yield's entry step, fix lane m3feet's.
  - The collar re-base changed the legs of 27 clips; their knee swivel against the capture is closer on 17 and farther on 9 (7 of them by
    at most 0.05; club_overhead 1.82 -> 2.01, step_guardout_f_14413_mir 6.57 -> 7.03 at a straight knee): rifle_lower_cmu, rifle_raise_cmu, rifle_ready_u_built, surrender_hold_u_built, reload_rifle_u_built, reload_break_u_built, reload_bolt_u_built, rifle_aim_cmu, surrender_enter_u_built, club_overhead_cmu, surrender_hold_club_u_built, surrender_enter_club_u_built, club_ready_u_built, cover_leave_f_built, step_pivot_f_11107, step_pivot_f_11107_mir, cover_leave_m_built, duck_f_built, step_widen_f_14426_mir, step_widen_f_14426, step_guardout_f_14413, step_guardout_f_14413_mir, melee_thrust_f2_built, melee_forehand_f2_built, fist_cross_c_f_built, guard_f2_built, fist_cross_m_cmu.
  - Every Unity launch re-imports the 83 Rocketbox FBX; the cause is not yet known (open item O15; it costs time, not correctness).
  - The gate's harness (HumanMotionGateTests.cs with the new GateClock.cs, both gate-hashed) gains a determinism fix: (a) the ground is
    synced into physics as soon as it is built (Physics.SyncTransforms), so no foot raycast sees it at the origin for a frame; (b) the gate
    runs on a fixed 1/60 s clock from play mode's first frame and the hand-over waits (to frame 60, then at most 6 frames) for the same
    physics phase, so every run measures from the same state. Limits and measures unchanged; it removes run-to-run noise (rise:unarmed
    differed on every run). Disclosed: main's message of 2026-12-22, after l6a's T5.
  - Due at the next whole-cast verdict (back at or under the pre-waiver value, or that batch is blocked): C1 combat:rise (pre-waiver 2): 3; C1 combat:throw (pre-waiver 48): 78; H3 combat:aim (pre-waiver 0): 9; F4 combat:yield (pre-waiver 61): 79.
  - **Next:** the fight's remaining gate groups by count, each traced to its cause and removed there (docs/COMBAT_ROOT_CAUSE.md).
- **2026-12-02, the fight's moves continued: causes found and removed at their sources (editor owner; in the uncommitted batch,
  backed up on `wip/gate-batch`).** Gate: red, 3,351 (unchanged: the batch cannot commit until the owner's answers let the
  waived keys clear). Details and evidence: `docs/COMBAT_ROOT_CAUSE.md` 23-24.
  - Removed at source, with tests:
    - the fight's ground height read from the NavMesh itself, by iterating to the mesh;
    - chained moves ending on arrival (a fixed walk deadline);
    - a move's lead-in counted as moving;
    - each queued leg naming its own goal;
    - the end of a fight handing the routines back only after its own end;
    - a load mid-fight releasing everyone it held, so the town lives on;
    - the AI's trial moves no longer writing the shared height cache.
  - Standing fighters are carved into the NavMesh, and only the mover's agent is on. In the measured fights:
    - no standing body is pushed (0 of 7,000 frames off its place before the root-motion find below);
    - every carve change is verified within 1 frame;
    - bystanders inside the fight's area are held.
  - Found by the tests:
    - under the batchmode test runner nothing is "visible", so a CullCompletely Animator never runs. On a device the same freeze
      hits any fighter off the screen, and the fight read its frozen state back (a crouch that never showed). Fighters now use
      CullUpdateTransforms for the fight: +0.010 ms per fighter on the editor's main thread, against AlwaysAnimate's +0.031. A
      fall that starts off the screen is to be posed once at the event;
    - the motion gate never measured a frozen body: its harness forces AlwaysAnimate;
    - with the animators running, standing fighters drift by up to 12 cm under the root motion of some combat clips. This was a
      real defect on a device. Each clip is being measured on its own actor: one that really travels moves the battle's place
      with it; one whose root motion is an extraction artefact is fixed in its import.
  - Open, in order:
    - the per-clip root-motion table;
    - why the D4 edge's start lands off the mesh (8,911 of 9,000 calls);
    - a surrendered foe restarting the fight;
    - the outside two-arc turn, with F2 re-derived for it (the joint braking and lateral findings are its work);
    - the AI's path-dependent scoring together with D5 (held: its outcome check did not show "no weaker").
- **2026-11-28, CI's four timing failures on 71ce5403 traced; the tests wait for what they wait for, and the people's cost has a
  test of its own (editor owner).** Gate: red, 3,351 (unchanged: no people input touched).
  - Cause A (all four): the batch's Gaze fix (correct) put the people of places away from the origin where they stand; until
    then their bodies were 16 km off and ArmClearance's skin path (managed, 3-7 ms a person a frame in the test editor) ran
    for almost no one in a town. Bisected: dc6f4a4b's code with 71ce5403's Gaze.cs alone gives 71ce5403's frame times (Party's
    fight 19 -> 104 ms; LateUpdate 14.5 -> 96 ms, ArmClearance 103 of it). Fix: the Burst pass over the same points, rule and
    passes (in the batch: it changes people inputs, so it waits for the batch's whole cast).
  - Cause B (Knock): Fighter.Springs' explicit step diverges on frames over 40 ms; on the slow fight frames a pistol's kick
    went to NaN and its next aim asserted in TwoBone. Fix: the springs stepped exactly (in the batch).
  - Fix C (this commit, tests only): BootTests.PeopleComeAndGoWithTheWalker and TheWalkerSneaksPastInTheDark wait for the town
    to settle (its count held through a whole look of PeopleService) and for the walker's animator to stand in the sneak;
    KnockTests waits for the fight; PartyTests measures each step against what the follower's top speed walks in that frame.
    New: `PeopleCostTests.TheArmsClearanceFitsItsShareOfTheFrame`, 0.167 ms a person a frame (8 ms Mid main thread,
    BUILD_PLAN §6.K / a quarter, a design choice open to the owner / 12 close figures, PORT §4), in Shale and in the raiders'
    fight: 7.36 and 4.07 ms on main (fails, listed in `motion_waivers.json` failing_tests with Knock). Measured in the test
    editor: Release code, the Mono debugger agent attached, Burst safety checks, leak detection and the jobs debugger on; 5.2-6.3 ms a person a frame in Shale as the editor runs, 3.7 ms with those checks off: the best proxy we have, no device measured (2026-11-28).
  - Fix C, the pad (tests only, 2026-11-28; CI run 46117850298): BootTests.PhotoModeAndThePad held the right stick for 20 frames,
    which turned the view by its rate × their time: on CI's slow frames 232°, read back as -127.5° across the wrap. Its walk,
    stick turn, settle and quarter turn now hold for their condition within a time bound, each turn summed frame by frame.
    Verified locally with frames slowed by 80 ms: the old checks fail as on CI (the stick's 20 frames turned the view 671.7°, read back as -48.3°), the new pass (turned 35.6°, a quarter turn of 90.00°, walked 0.84 m),
    and pass as they run. The other play tests' frame-count loops swept: none else can fail on frame time within any margin
    seen (the pinch's 60 frames, the reveal's 3 frames at 20 characters a second, the patrol's 5 frames: listed, not changed).
  - The fight screen's repeatability measured (MOTION_ROOT_CAUSE §18): the noise band per key (C1 rise 3, Kb strike 2, the
    rest 0); the ragdoll's hand-back phase; the rifle states' two variants follow the capture's start clock (Time.time 0.227-0.271
    s at frame 15, set by play mode's first real-time frames). For the owner as gate determinism, not built.
- **2026-11-27/28, the gate batch committed under the waiver policy: the fight's clips turned back onto their actors, a person made
  anywhere keeps their body and face, the sits turned too, the foot plant's catch on the body's present pace (editor owner).**
  Gate: red, 3,351 (the whole cast, 2026-11-28 00:54; 71ba0e5b's 3,351, with FY1/FY2 now counted: 4,018).
  - Whole cast 4,018 -> 3,351 failing cells, counted alike (FY1/FY2 now count; the 04:34 verdict's "3,351" left out its 667 FY
    cells). Without FY: 3,351 -> 2,707. Everyday 2 -> 1 (MF01 W6 fixed at its source; FA01 W1 waived).
  - Whole cast of the batch's tree, 79 people: failing cells 4,018 -> 3,351, the everyday states 2 -> 1 (Female_Adult_01's jog
    W1, later item 7; Medical_Female_01's jog W6 passes, the catch below). By key against 71ba0e5b: F1 strike 422 -> 238, Kb
    strike 154 -> 6, F4 guard 104 -> 0, F1 guard 84 -> 0, F1 ready 54 -> 0, A1 strike 162 -> 110, FY1 aim 189 -> 141, F2 strike
    75 -> 43, Kb crouch 54 -> 25, C1 ready 80 -> 75, F2 crouch 2 -> 0, W6 1 -> 0. Ten keys stand worse, listed with their causes
    and fix items in `docs/qa/gates/motion_waivers.json`: C1 crouch 68 -> 79 (waived at 04:34, its "after" raised) and nine new
    (since 2026-11-28 00:54): FY2 aim 212 -> 237, F4 yield 61 -> 79, C1 yield 0 -> 8, C1 strike 120 -> 125, C1 throw 48 -> 53,
    C1 rise 2 -> 4, C1 guard, F1 hit and H3 aim 0 -> 1, all with the fight's clips turned back onto their actors (the first four
    measured so on the fight screen before the gate, `docs/COMBAT_ROOT_CAUSE.md` 19).
  - **Hard deadline: the next batch.** Every key waived on the 04:34 verdict must be back at or under its pre-waiver value on
    the next batch's whole-cast verdict (the second since 04:34), or that batch is blocked (`tools/qa/gate_ratchet.mjs`, rule 3).
    Key: pre-waiver value, at 04:34 -> on this cast:
    W1 0: 1 -> 1; W6 0: 1 -> 0 (back); A2 aim 76: 237 -> 237; C1 crouch 1: 68 -> 79; F2 crouch 0: 2 -> 0 (back); F2 strike 3:
    75 -> 43; F2 yield 0: 25 -> 25; F3w aim_pistol 0: 75 -> 75; F3w crouch 0: 79 -> 79; F3w ready 0: 50 -> 50; F3w throw 25:
    79 -> 79; F4 guard 0: 104 -> 0 (back); K1 strike 25: 54 -> 54; Kb crouch 25: 54 -> 25 (back); Kb strike 104: 154 -> 6 (back).
    Ten still over: W1, A2 aim, C1 crouch, F2 strike, F2 yield, the four F3w keys and K1 strike; the next batch must bring each
    of them back. The nine keys waived on this verdict are due by the batch after next.
  - Causes found and removed at their sources: the fight's whole skeleton stood 2-19° turned from the clips' actors and the thighs
    2-64° more on the CMU actors (Unity's humanoid on the Biped hierarchy, `docs/MOTION_ROOT_CAUSE.md` §16): the turn baked per
    clip and skeleton and put back first in the frame (`docs/COMBAT_ROOT_CAUSE.md` 19; a compensating bake, not a cure: §16 (a)
    removes it); the same for the base layer's sits (the walker's foot on a chair 0.32 -> 0.05 m); the record's lifted foot left
    to the clip (fix A); LegNeed taken out (it folded the planted leg). Gaze's neutral face was read by a pose round trip on the
    live body, which put a person made away from the world's origin 15 km off their own feet (Shale's townsfolk invisible and
    frozen) and read a turned person's face off by the turn; and the players' MakeHuman models, bound facing away from their root,
    had the back of the head for a face (the walking player's head twisted 20-33°): `Gaze.Neutral` (§17). The sits were never
    tagged (since b2a82298): tagged "sit". The quick gate test destroyed the partners its conversation capture frames (it threw
    on CI before its verdict): deactivated for the fight instead. FeetMeetASlope's stale layer count (it failed before measuring
    since the fight's layers went on the controller): checked by name. The foot plant's catch (the hips set down onto a slow
    lower foot, both feet up) read the body's pace smoothed over a tenth of a second, 0.43 m/s behind a jog's stop: it now reads
    the slower of this frame's and the smoothed (Medical_Female_01's jog W6 max 4.4 -> 1.3 cm on the fifteen; §17).
  - Tests, new: `APersonMadeAnywhereKeepsTheirBodyAndFace` (fails on 71ba0e5b's Gaze, passes now), `SeatedArmsStayOutOfTheBody`
    (fails: below), `TheSeatsTurnsAreBakedFromTheSitsAndSkeletonsThereAre`; `CapturedMotionHoldsHumanPosesWhenBuilt` reads after the
    frame's LateUpdate and the hands from the hip joints, and asserts Gaze's face and the eyes' agree; the crossfade test covers the
    sits. `CombatSet.asset` is a gate input now; FY1/FY2 are compared as any measure (out of "introduced").
  - **Next batch, first: the trunk convention.** Every clip's configured T-pose trunk (MotionImportPostprocessor) and the players'
    on Unity's humanoid convention (the spine's, chest's and neck's segments vertical), both ends of the retarget at once; with it
    Unity's full human reference for the face (the body square to the root: moves the cast's face reference by its bound pitch,
    5.4° on the men, 7.6° on the women; a gate definition change, MotionProbe and Gaze together, `Gaze.Neutral`). The configured
    trunks now are tabled in `docs/MOTION_ROOT_CAUSE.md` §17 (the cast's Biped segments vertical; the players' curved, player_m
    -8.3 / -8.7 / +16.2 / +19.4°, player_f -9.7 / +2.9 / -5.1 / +21.1°; the clips' between -14 and +29°, 26 distinct trunks over
    the everyday clips and 24 over the fight's). Then CapturedMotion's player_f walk 0 hand (below).
  - **Later items, in order:**
    1. A seated arm clearance that holds the hands on the lap's surface: seated, the walker's arm clearance is off
       (`Walker.Planting(false)`), and the sits' own hands sink into the drawn thighs (`SeatedArmsStayOutOfTheBody`: the ground sit
       7.0-7.1 cm, the chair 0.7-2.2 cm, the stool 0.0-0.1; visible in play).
    2. The gate's people stand where and as the game places them (far from the origin, turned): the cast stands at the origin
       square to the world, which is why Gaze's round trip went unseen; MotionProbe's own round trip has the same yaw hole (not
       exercised on the cast). Not changed in this batch; `APersonMadeAnywhereKeepsTheirBodyAndFace` covers the class meanwhile.
    3. Sitting into the gate (the sits measured like the everyday states).
    4. The rig's re-parent at import (§16 (a)): the bake must then read about nought on every clip, and goes.
    5. FourChunks: the streaming test's in-flight preparations are not cancelled when it ends (an owner question is open).
    6. The landings' early contact (`docs/MOTION_ROOT_CAUSE.md` §17: the foot within 0.5 cm of the ground up to 12 frames before
       the take's recorded touchdown, at 2-5 m/s), from three sources: (a) the takes' unequal stance floors, which the converter
       keeps (`plant.py` plants each sole point on its own floor; levelling them needs Blender, an open question for the owner);
       (b) cause B in locomotion (the base layer has no `ClipTurn`: the stance floors' left-right moved by -3.7 to +1.7 cm against
       the actors', the same on every body of a skeleton; item 4 removes it at its source); (c) the hips' sink, keyed on the
       ankles' lower envelope, not the soles (a sink keyed on the soles was simulated and floats the stance contact, p98 +2.2 to
       +4.0 cm: not an answer on its own).
    7. The push-off (`docs/MOTION_ROOT_CAUSE.md` §17): the forefoot rocker (`FootPlant`, kept aside: it cures the push-off scrape,
       the held contact's own speed p90 43 -> 6.0 cm/s and its share over 15 cm/s 28.7 -> 1.6 %, Female_Adult_01's jog W1 5.8 ->
       2.7 %) needs three decisions first: (i) a skinned sole: the plant reads its sole and hull points by linear blend skinning
       with their full bone weights (the GPU's own sum over the few hundred baked points), not rigid in one frame (mixed foot and
       toe weights under a bent toe: mesh less model p99.9 0.11 -> 0.73 cm); (ii) toe-off from the joint's own range: the hold
       lets go at a published MTP extension, the source named with its numbers (walking: a mean first-MTP dorsiflexion of 42° in
       gait, Nawoczenski, Baumhauer and Umberger 1999, J Bone Joint Surg Am 81(3):370-376; running: a peak MTP extension of
       24.8 ± 4.1° to 27.0 ± 4.6° in shod running, Cigoja, Fletcher and Nigg 2022, J Sport Health Sci 11(3); the two differ: held
       to the clip's lift, the joint reached 64-77° at the p98); (iii) an open question for the owner: with the hold on the toe
       joint, the gate's metatarsal-row ball stands 3.3 cm behind the joint and 2.0-2.4 cm up as the foot pitches, moving 16-18
       cm/s, and the gate counts it as bearing weight (Male_Adult_03's jog W1 1.9 -> 5.4 %). The gate is unchanged.
    8. The walk's and the jog's starts and stops: the stop's blend from the jog lands the foot slow and 4 cm up (the catch now
       sets the hips down onto it, §17), the same kind of event as the walk's start and stop blends, where no clip's record
       applies: the blend's own landing, at its source.
    9. W1 and W6 on navigation agents in the game's own conditions: no test measures them (`PartyTests` jogs the company 30 m and
       stops it, and its catch fires on the same 138 frames under the old and the new pace; neither W1 nor W6 is measured there).
    10. The arm clearance's branch flips (`docs/MOTION_ROOT_CAUSE.md` §19, item (iv)): its choices (the deepest point, a pass's
        choice) are not continuous in their inputs, so a rounding-sized change flips them for a frame and the hand snaps out and
        back (0.1 mm twins: 0.82 cm, 0.99°; the job against managed: 2.17 cm, 16.8°; at Shale: 5.3 cm, 9.5°; H3's limit is 10°).
        A defect of the algorithm, managed and job alike: the choices exposed and made continuous, with gate evidence. Not built.
    11. People who fall back to the MakeHuman bases in play (found 2026-11-28; owner questions; nothing changed). The player is a
        Rocketbox person (the creation sets `Look.rb`; `PlayerBody.Base`), but `PeopleService.AssignPeople` leaves on the player's two
        MakeHuman bases (made to their look) anyone `RbPeople.Pick` gives no free Rocketbox person: (a) everyone under 16 (12 of the
        content's 425 named people, and extras whose ages are set under 16): the built catalogue is the library's 79 adults, while
        Rocketbox's own library has four children (Female_Child_01/02, Male_Child_01/02), not installed; (b) adults past the free pool:
        none at a new game's start; with every condition true, 6, all women and all visiting extras (4 in Shale, one each in two of
        Meridian's districts), against a built pool of 54 men and 25 women. The probe (2026-11-28, edit mode, `AssignPeople` over the 13
        places and Meridian's 13 maps from their data): 479 people at the start and 519 with every condition true; 19 children fall back
        in both (7 named, 12 extras, in 5 places and 4 of Meridian's maps).
        Their fight and sit poses are uncorrected (no `ClipTurn` or `SeatTurn` for the bases' skeletons: hips up to 9-14°, shanks and
        feet 5-17° off the actors in most clips, the sits' hips 18°), and the gate's cast does not hold them. Companions always get a
        Rocketbox person (`PartyFollowers.Make`), but a child. The variation route (`tools/unity/people/rb_variations.py`) needs Blender.
    12. Old saves without a Rocketbox look load the player on the MakeHuman bases: `Saves.Migrations` is at version 1 with no step
        for it, and `PlayerLook.From` leaves `Rb` null. The owner's two releases, play-walkabout and play-people (both 2026-10-29),
        predate the Rocketbox look (`Look.rb`, 2026-11-05, 79360eaf); the save module dates from 2026-10-28 (4a5c7e94). A migration
        (the nearest of `RbPeople.PlayerChoices`) only if a save from them is kept. Low priority.
    13. A captured walk-to-stand and jog-to-stand (CMU or ACCAD, the licence checked before use): the locomotion has no captured
        stop, so the idle's crossfade starts after the body stops and the feet slide (`docs/MOTION_ROOT_CAUSE.md` §19.6; with the
        fight's stop profile 21.3 % of a stop's frames still slide over 15 cm/s, a look). Goes with item 8.
    14. Every NavMeshAgent stops dead on its arrival frame (§19.6): the companions, the townsfolk and the walker's GoTo stop from
        1.3-2.3 m/s in one frame. The fight's moves have their own profile (`Arrival`); one profile shared by every agent, with a
        test that no arrival frame decelerates faster than `Arrival.Deceleration`, is to be proposed.
    15. The walker turning back into a companion shoves it at up to 4.5 m/s on contact (§19.6, the agents' avoidance): to trace
        and fix at its source.
  - The arm clearance's level of detail stays as it is (the perf item below).
- **2026-11-27, the gate batch committed under the waiver policy: the runtime reads the drawn body (editor owner).**
  Gate: red, 3,351 (the whole cast, 2026-11-27 04:34; dfc732a4's 6,460; the fight's new FY1/FY2, 667, exempt as introduced).
  - Whole cast of the batch's tree, 79 people: failing cells 6,460 -> 3,351, the everyday states 4 -> 2 (Female_Adult_01's jog W1,
    Medical_Female_01's jog W6: both known, carried to the next batch). By measure against dfc732a4: F1 1,511 -> 743, C1 614 -> 416,
    K1 578 -> 133, F4 499 -> 165, A1 474 -> 322, H1 474 -> 237, WG2 414 -> 54, H2 395 -> 54. Fifteen keys stand worse, every one
    but Kb in the strikes (129 -> 154) at its count on cast 3's tree before this round: listed with their causes and fix items in
    `docs/qa/gates/motion_waivers.json` (with `TheFightsFeetStandOnTheGroundAndStepBetweenStances`, still failing).
  - Causes found and removed at their sources (`docs/MOTION_ROOT_CAUSE.md` §15, `docs/COMBAT_ROOT_CAUSE.md` 17): the runtime's
    skin reading under-read a concave waist (the least of three points' planes; every reading of a point cloud errs at concave or
    sharp places): the skin now carries the body's own torso and thigh triangles, posed as the mesh is drawn, and an arm's depth
    is read against them, within 0.002 cm of the gate's own reading (the push's direction stays the outer skin points', since the
    nearest drawn triangle can be a pouch's back or a covered layer); the stride's push chosen by the angle it alone left (now by
    what the stride's ease leaves: the arm less in, then nearer the vertical); a moving push that carried the arm back through
    the body, and resting passes that slid a forearm along the hip instead of out (each now tried straight out to the side as
    well, the better kept); the fight's trunk corrections turned the bone the legs hang from, and the fight's hips were set for
    the lower sole alone (now the bones above the legs, and each planted leg's reach).
  - Tried and reverted: arm satellites (the drawn vertices each skin point stands for: no push happened there at all); a held
    foot's toes laid down (passed one flat forefoot's jog, broke another's). Refuted: the arm's third by the elbow filed live.
  - Cost (the editor, all 79): the drawn reading 0.9 ms a person a frame at the median (max 2.8), the arm clearance 4.6 ms.
  - Next: the fight's cells clip by clip (`docs/COMBAT_ROOT_CAUSE.md` 18): every failing key grouped by (state, sex), most of them
    79, 54 or 25 cells (the whole cast, every man, every woman alike: a cause per clip, retarget or pipeline, not per body); each
    group's clip measured on its own actor against the same limit before the runtime is touched (clip, then retarget, runtime,
    prop, state machine), biggest first (the aim's A2/H1/FY2/FY1/A1, the strike's A2/F1/A1, the dodge's F1 then F2/Kb/C1, the
    second strike, then the keys on all 79: crouch, throw, ready); Kb in the strikes (154, this round's one key made worse) back to
    129 or under within two batches, settled first by an A/B of item 17's hips rule; the fixes batched, the fight screened on the
    79 at the fixed step, then the whole cast under the same waiver rules (never a commit on picks). Then the two everyday cells.
  - Perf item (not a gate item): the arm clearance costs about 4.6 ms a person a frame in the editor (median over the 79), too much
    for crowds on Android. To add: a clearance level of detail (in full only near the camera or in conversation, at a reduced
    rate or skipped for people far off), measured in a later batch, and never changing the gate's own measurements.
- **2026-11-26 (later), the gate batch: the striding push, the give's share, the robust reading's reach, the arms' seams (editor
  owner; not committed, the batch on `wip/gate-batch`).**
  Gate: red, 6460 (dfc732a4).
  - Causes found and removed at their sources (`docs/MOTION_ROOT_CAUSE.md` §13): a striding arm pushed along the contact's normal
    swung further along its own swing (the women's walks, W3); the cloth and sleeve give granted whole where the sleeve was not
    between the arm and the body, and the contact's normal at a pouch's bevel (C1); the robust reading extrapolated past its
    bandwidth of the surface (false insides, and most of its cost); a sleeve's seam between the arm's sampled points (C1).
  - On the 18-person pick: everyday cells 17 -> 3, fight cells about level; the arm clearance 13.5 -> 9.8 ms a person a frame in
    the editor's idles (7.9 before the robust reading: still over, open).
  - The whole cast's first chunk found a new everyday failure outside the pick (one man's forearm by the elbow 0.6 cm into the hip
    in eleven resting states: an oblique contact between the arm's points, the resting give set for readings §12 corrected);
    the cast was stopped there, nothing committed. The resting give taken only for the face-to-face share of a contact brought him
    0.6 -> 0.53 (nine cells left); with him the pick reads everyday 12. Next: that contact's remaining cause (§13), then the
    pick, then the whole cast.
    Tried and reverted: the toes held on the ground at push-off (W1 passed, W6 failed in 16 of 18 people).
- **2026-11-26, the gate batch: the skin's filled points on the drawn surface, the hips read by a robust surface (editor owner;
  not committed, the batch on `wip/gate-batch`).**
  Gate: red, 6460 (dfc732a4).
  - Whole cast of the batch's tree before this round (hash 8d5742a5): overall 6460 -> 3815 (the fight's states), but the everyday
    states 4 -> 22 (W3 12 in the walks, C1 5 on one man's hip pouch, A1 2, A4 1, W1 1, W6 1): the waiver rule needs both to fall.
  - Causes found and removed at their sources (`docs/MOTION_ROOT_CAUSE.md` §12): the skin's filled points stood off the drawn body
    (p50 0.6, p90 1.3 cm; now on the drawn triangles, every person's skin points rebuilt with `RocketboxPeopleBuild.BuildSkins`);
    the hips and thighs read by the robust implicit surface (RIMLS) where the nearest-three vote and the IMLS failed at a belt
    pouch's facets.
  - On a pick of 18 people (the failing ones and controls) everyday 22 -> 17 and fight 896 -> 722; open, traced, with their
    source items in §12: one man's forearm through his pouch at rest (C1), the women's walking right arm through the back flank
    (W3, not the gaze: A/B), one woman's right foot held by a pivot off its hinge in the jog (W1). The arm clearance's cost about
    doubled in the editor (the robust reading near the hips): to bring down before the whole cast.
- **2026-11-25, resume after a usage pause: the container was rebuilt from scratch.**
  Gate: red, 6460 (dfc732a4; nothing of the batch committed).
  - Lost with the old container: the local Unity editor and its Library, dotnet, the scratchpad tools (runfull.sh,
    gcmp.py, v42_patch.py, the editor hand-off notes), the staging folder (`second-face-staging`: combat v4–v4.6 stages,
    the raw CMU/ACCAD/100STYLE downloads) and the session's Blender. Nothing committed or pushed was lost.
  - The batch survives as `wip/gate-batch` 16e8a386 (main 27135d80 is its ancestor). Restore it into a fresh clone with
    `git fetch origin wip/gate-batch && git read-tree -u --reset FETCH_HEAD && git reset -q` (HEAD stays on main).
  - State of the batch at the last backup: combat v4.6 imported in place of v4.1–v4.5 (the take frames' half turn fixed
    at the source; clip_qa facing check), Core `ChooseStep` (15 cases) and `resolve_at`, the cover_leave importer
    exception, C1 measured on the drawn surface (`MotionProbe.DrawnDepth`), the facing measure FY1/FY2 (declared
    `introduced`), A1 by build, the waiver policy in the ratchet, the resumable whole cast.
  - Open, in order: the C1 traces (a gap in one man's torso/thigh triangle set; one real runtime under-read 0.4 cm off
    the contact); the combat EditMode/PlayMode re-measure on the healthy controller; chunk 0 against dfc732a4; then the
    whole cast and the waiver judgement.
  - Blocked: the editor is not installed in the new container and installing it needs the owner's permission.
- **2026-11-18, the gate batch with combat v4: causes fixed, not committed (WIP `wip/gate-batch`, the coordinator's backups).**
  Gate: red, 6460 (dfc732a4; the tree unmeasured on the whole cast).
  - In the tree: the stood T-poses and grounded bodies (MOTION_ROOT_CAUSE §9), FootPlant's underside hull, ArmClearance's
    resting give, combat v4 imported.
  - Causes fixed this round (COMBAT_ROOT_CAUSE 5-9; MOTION_ROOT_CAUSE §9):
    - Unity's Foot IK applied by the base layer under the fight's layer (the base state `fight_stand`);
    - `AimFix` steering a long gun by the main wrist (now by the trunk, near the aim only);
    - the gaze turning the trunk (`Gaze.BodyWeight` 0);
    - the gate's fight records named by the action, not the state played (now per person by the state's gate; the `dodge`
      alias is `strike`);
    - the hands-up test window, `walk_to_crouch_accad` (no Spine), the beats' range.
  - The ratchet is `tools/qa/gate_ratchet.mjs` with `tests/people_gate_ratchet.test.ts`.
  - Garments at real thickness on six broad bases (`BodySlim`: jacket ease 1.0 cm, flank gear drawn in;
    `docs/qa/body_geometry_audit.md` §6).
  - Picks against dfc732a4 (existing states, base 4): v4a 26, v4b 26 (fight keys under their own sets). v4c (the garments)
    is measuring.
  - **Open:**
    - the long-gun chain's two actors' stances (the coordinator's helper is re-staging it as combat v4_1, one actor per sex);
    - the women's duck Kb 152.7 against its actor's 129.2 (the runtime adds 23°);
    - the guard's F1/F4, C1 rise, H2 strike;
    - the broad men's A1 after the garments.
  - Later the same day:
    - combat v4.1 imported (take-basis importer, the 79_96 long-gun chain, per-class hands up, routing);
    - the waiver policy in `gate_ratchet.mjs` (13 tests);
    - A1 by build (e from the body's breadth less the baked top's allowance; `motion_build_tops.json`);
    - the walking swing turned sagittal first;
    - the whole cast made resumable by chunk (`HumanMotionGateTests.Chunks`, hash-stamped).
    The 07:14 whole cast found the people's controller emptied by a rebuild (COMBAT_ROOT_CAUSE item 10); fixed, and
    re-running.
  - **Next:**
    - the whole cast's verdict and the waiver judgement;
    - then v4.2-v4.5 together (patch for v4.2 prepared; v4.3 ChooseStep and v4.5 resolve_at to implement in Core with
      their case tables);
    - then the resumable whole cast.
- **2026-11-17 (night), the v6.1 batch: measured, not committed (WIP `wip/gate-batch` 5e87de78).** Gate: red, 6460
  (dfc732a4; the tree unmeasured). In the batch: motion set v6.1 imported (38 clips, same GUIDs); `MotionImportPostprocessor`
  v12 builds each clip's avatar configuration from its own file's T-pose (first import without the take, then the explicit
  mapping with the hands on `LeftHand`/`RightHand`), checked by the new EditMode `MotionImportTests` (2/2); `Pace`'s strides
  re-measured on it; side/combat's runtime fixes (9c8d1db0) applied file by file. Found (docs/MOTION_ROOT_CAUSE.md §7): Unity
  fills a clip's configuration from the take's first key, so every clip had been retargeted from wherever its cut began;
  the T-pose reference reproduces the captures on the bodies (A1 within 0.7°), and the 14-person pick's 87 failures
  (against 4) are the runtime's compensations tuned on the old reference: ArmClearance's legitimate push on the broad men
  (hands 2.8-4.0 cm inside the hip, T4) and FootPlant's flat-foot ankle rule (jog soles 0.6-1.5 cm in the ground). Also open:
  the jog's touchdown frame (W1 without the lift-and-drop) until W1 is calibrated on ≥ 3 real joggers. **Next:** FootPlant's
  moving rule on the soles' own points, ArmClearance against real penetration only (T4 for the broad men), the pick, chunk 0
  against dfc732a4 (no measure worse), the whole cast, then combat v4 (staged, READY).
- **2026-11-17 (evening), gate batch: stride Pace, motion set v5's jogs, the combat merge; the whole cast committed.**
  Gate: red, 6460 (the states measured before: W3 2, A4 1, C1 1; the fight's states 6456), whole cast on this commit; against the committed 55: A1 25 → 0, W6 11 → 0, C1 8 → 1, A4 4 → 1, W3 3 → 2, F1/F2/F5/K1 1 → 0, W1 0, no measure worse. The fight's states
  (side/combat's §2.7, merged here, head 33d77dc0) are measured for the first time and keyed apart in the verdict
  ("<measure> combat:<set>"): aim 1923, strike 1748, aim_pistol 675, ready 510, crouch 342, throw 289, guard 254, reload 227, hit 183, yield 157, carry 144, rise 4 (docs/MOTION_ROOT_CAUSE.md §7, by measure). What went in: (1) `Pace` plays each clip at the rate its own stride on the body needs
  (`Pace.StrideMen`/`StrideWomen`, measured in the game by `PaceCalibrationTests`: the same to three decimals on every body of a
  sex); the women's W1 13 was that mismatch. (2) Motion set v5 for the jogs, runs, idles and gestures (open loops, Neck2 at
  rest: no in-between warning left); men jog on v5's `jog`/`jog_b` (`jog_v1` retired for them), women on `jog_f` (a woman's
  capture) with `jog_v1` only past its RateMax; `jog_f_b` out. The walks stay set v4's cut: v5's open walks failed W1 on three
  women and W6 on two men in a pick where v4's passed. (3) cap_Police_Male_03n's sleeve slimmed (`BodySlim`, his files only;
  least hang 17.5 → 16.7°): it does not fix his W3, whose cause is the arm held out (abduction p50 16-21° against real
  walkers' 6.7°): the next item for T3. (4) FootPlant's swing clearance kept exactly as committed: removed, W1 went 0 → 14 on
  a pick, from the clips' own touchdown skim (docs/MOTION_ROOT_CAUSE.md §7, the frames); it goes with motion set v6, which
  plants each stance foot in the converter (staged, READY). (5) side/combat merged (rules, AI, presentation, the fight's
  motion and weapons): `CombatAnimatorBuild` run (47 states, 53 clips, 13 weapons), localization built (798 strings), merge
  fixes: `Fighter.OffHand` null guard, the weapons' material remap by the FBX's own names, the test's sex argument. Tests:
  CombatMotionTests + CombatBuildTests 15/16 (bat's grip_off 12.8 cm from its sidecar: fixed on side/combat since);
  CombatMotionPlayTests 2/5 and CombatQolTests 1/3 before the localization build (states left hanging, the off hand off the
  carbine: fixed on side/combat since). **Next:** the v6 batch with side/combat 28d6d776 (one whole cast for both), the
  clearance retired, the coordinator's gate items (a)-(d) for the fight's states.
- **2026-11-17 (late), the motion gate's root causes, and a plan by cause.** Gate: red, 55. The owner asked why the
  gate is still red after 26 rounds. The answer is that the method is wrong, not the tuning. `docs/MOTION_ROOT_CAUSE.md`
  sets out the evidence (3,173 lines of post-animation corrections fighting each other; 21 of A1's 25 on three broad-waisted
  men; all W6 women jogging on men's captures; a pregnant woman's idle on every man; `idle` at double speed from a misread
  60 fps; a gate never run on real people), five root causes (R1-R5) and seven tracks (T1-T7: calibrate the gate on real
  captures; a clip QA gate and sex-matched source motion; one contact-preserving retarget baked per body in place of the
  heuristic stack; derived soft-tissue contact; a geometry audit against ANSUR II; measures of speed, cadence and gait by sex;
  a fast offline loop), with contingencies and what "done" means. Owners: an offline helper (T1, T2, T5 measures, T6
  offline) and the gate agent in the editor (T3, T4, T6 in-gate, imports).
- **2026-11-17 (later), where everything is (read this to resume).** Gate: red, 55 (63a0e244: A1 25, W6 11, C1 8,
  A4 4, W3 3, F1/F2/F5/K1 1). On main: `side/core`'s first part merged (e3b3aefd: party followers, crowd names, the
  content's eight events — PlayMode PartyTests + ContentEventsTests 7/7) and a fight held active until wholly over
  (d08b2157); Act 2 content complete but the parked arcology slice (B5a–d, the Docks; exported 509c1181); B6 plan
  (`story/B6_NOTES_SECRET.md`) and B6a–B6e written. **Branches not yet on main (merge each when the editor is free,
  then run its checks):** `side/core` after e3b3aefd — the megacity kit (`CityKit`, `PlaceBuilder.City`, City shader,
  `PlaceReveal`; head 1eb8539a); `side/combat` — combat rules and AI (WP1, 0d7dc82e) and presentation/QoL (WP3,
  c0bf48c3), `docs/COMBAT.md` status; `wip/gate-batch` — the gate helper's work in progress (followers' pacing, arm
  depth, a "following" gate state; commit only after a whole-cast run with no measure worse). Combat assets staged
  outside the repo in `/home/user/second-face-staging/combat/` (69 clips, 13 weapons re-textured to the lore;
  `docs/COMBAT_ASSETS.md`). **The editor queue, in order:** (1) the gate to green (helper running); (2) merge
  `side/combat`, run ContentEvents/Knock/Party tests, captures of a fight (overlay, cards, shields, camera), CombatQolTests;
  (3) merge the megacity kit: `ShaderTests`, Build places, PlacePlayTests for the five districts, captures; (4) world
  layout: `npm run export` then `python3 -I tools/unity/world.py` (adds the Spire close, the Dead Ring, B5 places; tested in
  a side checkout: 37 places, no overlap) and PlaceBuilder ids for every new place (frontier kit for B5, city kit for
  districts; cells as interiors); (5) WP2 combat animation integration (weapons in hands, clips, combat states in the
  gate with limits from real fighters, per-clip root-motion flags in the importer, a procedural directional hit); (6)
  combat content (throwables and loadouts, archetype fields, props/exits for the field); (7) CI: put the place tests in
  a job of their own (PlayMode limit raised to 330 min meanwhile); the BootTests arm regression (with the gate);
  Ninebridge's empty tiles and grey concrete; the arrival view. Content lanes: B6f (lane 1, then B6g–B6k in order) and
  an independent later slice (lane 2). B6s needs a "met" condition for people. The parked arcology slice waits for the
  owner's decision on its darkest material.
- **2026-11-17, B5a and B5b in; the Unity runtime's gaps found and being filled on `side/core`.** Gate: red, 89. The
  editor is held by the A1 work (flank correctives re-baked at the real resting angle; WIP on `wip/gate-batch`, committed
  only after a whole-cast run with no measure worse than 89). Meanwhile Unity-side code is written and compile-checked in a
  sparse side worktree (`git worktree add`; `/home/user/sf-core`, branch `side/core`; `unity/Library` symlinked read-only;
  `dotnet build core/Game.Check.csproj`, `dotnet test core/SecondFace.Core.Tests`) so the running editor is never touched.
  Content (main): B5a the Rail Corridor (921366ba) and B5b the Drowned Shore (7b9a6884); two companions who leave for good
  are found at home again (8c101604). On `side/core`, not yet run in the editor: (1) crowd names never take a named
  person's first name (`Extras.CastNames`; eight clashes found); (2) **party followers** (`Game/Play/PartyFollowers.cs`):
  companions who join were never shown in Unity at all — now they follow on the NavMesh with the townsfolk's locomotion at
  the gate's speeds, wait where dismissed (`CompanionSave.WaitingAt`, saved), leave for good, fight as allies, show in the
  HUD (`Tests/PlayMode/PartyTests.cs`); (3) in progress: the **content events** the Unity game ignored (`goto` 71 uses,
  `combat` 41, `dust` 10, `reverie` 9, `title` 8, `surgery` 8, `fight` 7, `dialogue` 2; only camp, barter, heal, talk and
  map were handled). CI run 425 (25a97b61): APK built; PlayMode 6 of 82 failed — three BootTests in Shale with "not close
  enough to the NavMesh" (walker on the mesh after 27 s; c2947ca4's pad wait may fix them: read run 426), the quick motion
  gate, KnockTests' fight (line 167) and the shelter's path (PathPartial, PlacePlayTests line 225).
  **Next, when the editor is free (in order):** merge `side/core` into main; EditMode suite; PlayMode PartyTests and the
  content-events test (check first: followers' Speed above 1 in batch mode, no visible jumps, the raid fight starts, a
  waiting companion is back after a load, a ragdoll's stand-up re-enables the agent); add `Game/Play/PartyFollowers.cs`
  and `Game/Play/Townsfolk.cs` to the gate's inputs (they decide how people move) with a "following" state in the gate,
  then a whole-cast run; `npm run export` (B3.11 to B5 are not exported yet; `places.json` still names "the Junction" and
  "the Depot" where the content has Four Ways and Yard Nine); PlaceBuilder for the new places (Meridian's districts need a
  city kit); Ninebridge's empty tiles (`V`, a gap in the bridge deck) read as flat ground: lower the pad there and put water
  below; its concrete roads read as flat grey slabs; the arrival view frames bare ground; CI's six failures above.
- **2026-11-17 (day), the companion's following measured; agents stand on the ground; the gaze's and the idle's findings.**
  Gate: red, 55 (A1 25, W6 11, C1 8, A4 4, W3 3, F1/F2/F5/K1 1), the whole cast measured again on this commit: every
  measure as it was. Committed: `PartyFollowers.cs`, `Townsfolk.cs` and `World/PlaceNav.cs` are
  gate inputs (they decide how people move); the fixes below; `BootTests` and `ArmClearance.DepthWhere` name the deepest arm
  point (its part, sleeve and the body's clothes). **The following state** (`follow:walk`, `follow:jog`: a walk, a jog, from
  the companion's first step to their halt; `after:follow_walk`, `after:follow_jog`: standing from 0.6 s after it) is written
  and measured on picks but **not yet in the gate**: its jog still slides the soles at the stop (W1 5-10 % of frames over
  15 cm/s on most people picked, against 5 %), and a state that fails cannot go in without making W1 worse than the
  committed verdict. It is on branch `wip/follow-state` (`HumanMotionGateTests.Following`): the companion on the party's own
  NavMeshAgent (`PartyFollowers.Configure`), paced as the townsfolk are (`Townsperson`), sent by the party's own step (the
  follow logic made static and shared: `PartyFollowers.Pursue`, `Stand`, `SlotPoint`, `Heading`). What it found, fixed and
  committed: (1) **the agents stood on polygons 5-6 cm over flat ground** (no height mesh): their hips sank that far and the
  bent strides slid the held feet (W1 8-10 % of a jog's frames for most men): `PlaceNav.Settings` builds the height mesh
  (the places' NavMeshes and the world's); (2) **a halt in one frame** while the stride's eased pace ran on 0.25 s: a body
  that was moving and has halted stands (`FootPlant.HaltSpeed`, `Halted`), and its arms come to rest from then
  (`ArmClearance.Resting`: the hands hung 6.4-7.9 cm off the thighs a second after a stop, A4); (3) **the stop's plant took
  the walking clip's foot places**, 5-9 cm from where the feet stood: the feet settle from where they were shown, each
  straight down; (4) **a jogging companion aimed a metre past their slot** ran past it as the player stopped, turned about
  and walked back: they aim ahead by the player's own pace; (5) an agent's pace is eased over 0.06 s, not the walker's 0.12
  (`Townsperson.AgentDamp`; 0.03 slid the women's jog stops more). Tried and taken back: easing the pace faster as it slows
  (the gate's jog stops skated), the cadence matched to the clips blended (the women's jog starts skated, W1 2.8 → 13 %), the
  resting push tried straight back and forward of the waist (no gain for the two men it was for, a C1 contact for another).
  **Open, the follow jog:** at the stop a held foot is let go by its reach while the body slows from a jog (the stride runs
  0.06 s behind the agent) and slides 1-2 m/s for 2-3 frames, and the landing foot glides in 0.5-2 cm up at 0.5 m/s.
  **`BootTests.ArmsStayOutOfTheBody`** (townsfolk's arms ≤ 1.2 cm into their bodies, real time, whoever is in view): on the
  same code it read 0.7, 1.3, 1.0, 1.1, 1.9 and 1.3 cm over six runs. The failing readings: Female_Adult_07 (the upper arm by
  the elbow against a 1.9 cm garment, no sleeve there), Female_Adult_11 (the upper arm by the elbow, no sleeve, the body's
  clothes 1.0 cm: 1.9 cm, past anything the clearance allows there), Construction_Male_03 and Male_Adult_05 (the forearm, no
  sleeve, 0.6-1.1 cm of clothes). Not caused by `SleeveGive` (no sleeve at any failing contact) nor by `OutMax` (none of them
  is one of its seven bodies). Measured in the gate's fixed states (`tools/qa/patches/arm_depth_diag.py`) the same reading is
  0.7-0.9 cm for Female_Adult_07 and 1.2-4.5 cm for broad men, almost all at the upper arm's top against the chest's side at
  armpit height (120-133 cm), where a resting arm may press 2.5 cm (`UpperGive`, 4020fea5) and which the gate's C1 leaves
  out; the elbow and forearm readings past their allowance are the game's skin points reading a contact the mesh does not
  (as the gaze's C1 below). Fixed in part: `KeepHang`'s turn at the shoulder may no longer take the arm back into the body
  the clearance had just cleared. **Still red; the fixes that cost no A1:** the flank correctives baked up to the armpit, and
  the skin's coverage where it misreads (next).
  **Measured, not committed:** (6) **the look's chest turn holds the arms out**: the resting upper arm's p98 is 12.5° looking
  ahead and 15.3-15.5° looking 45-135° aside across the cast (the gaze gives the body a quarter of its 20°): 13 of the 25 A1
  and 2 of the 4 A4. `Gaze.BodyWeight` 0.25 → 0.1 fixed 10 A1, 3 A4, 1 F5, 3 C1 in three batches of a whole-cast run but
  brought 13 new C1 (0.5-0.8 cm: arms hanging nearer met the body where the game's skin points read them 1-2.5 cm clear: an
  upper arm against the chest's side at 1.23 m, a forearm against the top of the thigh at 1.01 m) and two W6 spikes in a jog:
  the skin's coverage there first, then the gaze. (7) **The idle played at twice its speed** (CMU 77 at 60 fps, read at 120): re-exported at its true rate it holds the
  weight shifts' extremes twice as long, and on a pick of ten A1 +5, K1 +3, C1 +1, A4 +1; the motion tool and the clips now
  belong to the offline helper (T2, `docs/MOTION_ROOT_CAUSE.md` §7), staged for import.
  **Next (the root-cause plan, `docs/MOTION_ROOT_CAUSE.md`, binding):** no more rounds of caps, gives, shares or pushes;
  import the helper's sex-matched clips (LocomotionBuild and `Pace.Clips` by sex, the ACCAD mapping, the new `idle`'s
  length, credits); slim the five broad bases' baked sleeves and gear to a real garment's stand-off (T5's remedy); the
  limit decisions of §7 in the gate's code and `docs/PEOPLE_MOTION.md` together; picks, then a whole-cast run; T3 (one
  contact-preserving solve baked per body, design in §8) prototyped on the remaining contact failures; the following
  state into the gate once its jog's stop passes.
- **2026-11-17, gate 89 → 55: A1's remainder was two false readings, not too little room.** Gate: red, 55 (A1 25, A4 4,
  C1 8, W6 11, W3 3, F1/F2/F5/K1 1), committed with its verdict (full44). The diagnosis's plan (bake the flank correctives at
  the arms' real 17°) was tried and taken back: the sweep widened to 17° added almost nothing (the 3-10° poses already
  over-dented those points), and re-centring the correctives on each arm's own rest (the least angle at which the elbow
  overlaps the waist by no more than 2-3 cm) left the real-contact men 0.4-1.2 cm deeper at 17°. Two new tools showed why:
  `tools/qa/patches/push_why.py` (after `push_diag.py`: the three body points that judged each side's first push) and
  `Editor/FlankProbe.cs` (`Run`: each arm posed as the game rests it over the idles, depth by the game's own `BodySkin.Depth`
  at 6-17° with and without the correctives; `Moves`: torso points a corrective moves out from the spine).
  (1) **False contacts.** All of Police_Male_06's frames past 20° (947 of 947) and most of cap_Military_Male_03n's were
  judged by points facing front, up or down (the chest's front, the armpit's floor, a rig's lower edge), 4-6 cm away and read
  3-4 cm "inside" within the skin's 4 cm across, while his arm at 17° cleared the side on bare skin. The corrective's smoothing
  and seam welding had moved those up-facing points **out**, 1.6-1.9 cm toward the arm. Fix (`BodyCorrectives.OutMax`): a
  torso point is moved at most 1 cm out from the spine's line (the outward part of a larger move taken off); 7 bodies re-baked
  (Police_Male_06/07, rel_MA19k, Male_Adult_03/06, cap_Fire_Male_07n, cap_Military_Male_03n). Tried and taken back: the moves
  turned in toward the spine, and every small outward part taken off too (both deepened the dents: two men's resting arms
  0.3 cm into their sides, C1 +2 on a pick).
  (2) **Clothes on both sides.** The real contacts (cap_Police_Male_03n's forearm by the elbow, Construction_Male_02's and
  Business_Male_06's lower upper arm) cleared on bare skin at 17° within 0.3 cm and were held 1-2 cm off through a shirt:
  every skin point stands out by its layers, the sleeve too, but at rest only the body's side was given. Fix
  (`ArmClearance.SleeveGive` 0.5): the arm's own sleeve gives by the same share, in the elbow's gap and the push (C1 is skin
  on skin).
  Picks reproduce the whole cast's counts for the same people. **Whole cast 89 → 55, no measure worse** (A1 50 → 25:
  Police_Male_06 17 → 0, cap_Police_Male_03n 11 → 7, cap_Police_Male_01n and cap_Security_Male_01n 2 → 0; A4 13 → 4:
  Police_Male_06 5 → 0, cap_DM01s 7 → 3; C1 8, W6 11, W3 3, F1/F2/F5/K1 1 unchanged).
  **Next:** A1 25: Construction_Male_02 10 (his bare lower upper arm 1-1.5 cm on the waist at the 17° cap, the idles leaning
  the torso 3° toward that arm), cap_Police_Male_03n 7 (forearm by the elbow, still 1 cm after the sleeve's give),
  cap_Military_Male_03n 4 (false contacts on the rig's lower edge, normals facing down: the skin's depth test, not the
  corrective: a resting arm's contact might need one judge facing the side), Business_Male_06 2, cap_PM02m 1, Male_Adult_05 1;
  A4 4 (cap_DM01s 3, Male_Adult_02 1); W6 11 (the women's jog); C1 8; W3 3 (cap_Police_Male_03n's walk).
- **2026-11-16 (late), A1's remainder diagnosed.** Gate: red, 89. A pick of the six worst (Police_Male_06,
  cap_Police_Male_03n, Construction_Male_02, cap_Military_Male_03n, Business_Male_06, cap_DM01s) with the push's body
  point traced (`tools/qa/patches/push_diag.py` adds `pbH/pbOff/pbD/pbPart` to the gate trace; apply it, run a pick with
  GATE_TRACE, take it back before committing — the measures are hashed): the frames past 20° are the elbow (the upper
  arm's third by it, part 1, or the forearm by the elbow, part 2) pressing 1.5-2.2 cm into the bare waist, 26-37 cm
  above the hips (clothes there under 1 cm: not gear), and the shoulder's first push turning the arm out 3.5-9°. These
  are broad-waisted men whose waist stands nearly as far out as the shoulder joint. The flank corrective
  (`BodyCorrectives`, baked into `_flank.bytes`) already reaches 14 cm under the elbow and gives up to 8 cm, but its
  reference arm is 6° out (`RestAbd`) while these arms rest at 17°: the waist gives where the elbow would be at 6°, not
  where it is. **Next for A1:** bake the correctives at the arms' real resting angle (a second reference at ~17°, or
  `RestAbd` per body from the held angle), re-bake the 79 `_flank.bytes`, a pick, then the whole cast.
- **2026-11-16 (late), P8 step 1 done: ten more places built and walkable.** Gate: red, 89. Committed (c2947ca4): the
  Sallow's and the Glass Flats' places (tollhouse, signalhill, drywells, orchard, wheel, salt pan, windpumps, Ninebridge,
  Openfield, the Sump + Cistern 4); `PlacePlayTests` 13/13 (every post reached on foot from the arrival with the game's
  NavMesh) and Chapter One's road pass. Causes found and fixed: (a) a place's NavMesh was built before its pad was in the
  terrain (PlaceNav now waits; WorldNav rebuilds when ground or a place comes in under it, which also protects the
  walker in play); (b) scrap and metal walls stood a frame post in their doorways (PlaceBuilder). Critic's notes on the
  captures (P8 polish, next): Ninebridge's empty tiles ('V', the river) render as flat grey slabs (should be water or a
  drop); the arrival view at 22 m looks at bare ground before the place (Tollhouse) — frame the place, not the feet.
- **2026-11-16 (night), gate 165 → 89; U7 and U8 done in content; ten places built.** Gate: red, 89 (A1 50, A4 13,
  C1 8, W6 11, W3 3, F1/F2/F5/K1 1), committed with its verdict (4020fea5, full43). Done and committed:
  (1) **the gate batch** (A1's upper arm keeps its hang; leg-solve guards; layers; portrait framing) measured whole;
  (2) **U7 part 2 over the whole game**: Chapter One, Act 1 and Act 2 conversations have `again` lines (~550), companions'
  interjections (~190), services `repeat`; ~30 rewards that paid again on each talk now pay once;
  (3) **one name per person**: 66 display names renamed (ids unchanged), `src/content/rules/families.ts` + a validator
  rule (shared surnames only for kin, no given name that is someone's surname, no shared given name in a region); ten
  bodies drawn as the wrong sex fixed (frame matches the text);
  (4) **U8, all six companions + the seventh in the opening**: camp stages by milestone and approval, approval with
  visible reasons, conflicts between companions, romances (opt-in, ask every step, can fail, `romance_partner` one at a
  time, never gifts), red lines/breaks/floors with ways back, personal quests `q_comp_{nine,wren,ilya,odile,ash,tamsin}`;
  Tamsin now joins (a letter answered or asked at the Grille; she waits at Mags's in Shale; event `tamsin_out`); plans in
  `story/U8_*_SECRET.md`; exported, EditMode 257 pass (every conversation walked);
  (5) **arrivals face the place** (T43; ChapterOneTests asserts it); tests that boot the game now tear it down (they left
  WorldNav on, which turned off every later test's place NavMesh: the cause of Shale's intermittent CI failure).
  **In hand (uncommitted, on `wip/gate-batch`):** `PlaceBuilder.Ids` + 10 places built (tollhouse, signalhill, drywells,
  orchard, wheel, lm_sallow_01/02, ninebridge, openfield, sump+cistern4); `PlacePlayTests.EachPlaceStandsAndIsWalkable`
  (on its pad, NavMesh, every post reached from the arrival, captures + a top-down NavMesh picture `place_<id>_nav.png`).
  Openfield passes; the others have posts cut off. PlaceYardsTests proves the yards are not the cause (the maps' grids
  connect). The pictures show: Tollhouse's raised building floors and fenced yards do not join the road (doorways /
  gates); Signal Hill's arrival strip is cut off from the rest; Ninebridge's asphalt / wood / metal outdoor floors carry
  no NavMesh. **Next:** fix those in PlaceBuilder (thresholds and gates as ramps the NavMesh crosses; outdoor hard floors
  as meshes or terrain the NavMesh reads), rerun the test, commit the places. Then A1 (diagnostic patch ready:
  `$scratchpad/patches/push_diag.py` adds the push's body point to the trace; a pick of the gear-held men with
  GATE_TRACE), W6 (traces of two jogging women in full43), A4, C1. Also: `Core/Npc/Extras.cs` crowd names must leave out
  the cast's names; a companion who leaves for good should despawn (it still waits where left); B3.12 must place Vasha
  and set `bw_raid` (two companions' beats wait on it); `q_a2_longnight` should read the companions' stage flags.
- **2026-11-16 (evening), A1's real cause found; Chapter One's conversations to U7.** Gate: red, 165 committed. The
  stage trace (`saR0..5`) showed the resting arm placed at 17° by `RestArm` and pushed to 22-25° by `SkinClear`'s first
  turn: the whole upper arm was kept out of the chest's side, a contact C1 itself leaves out. The two earlier fixes went
  into `SkinRest`, which resting arms never run (`RestReach` on): taken back (pitfall in BUILD_PLAN §8). Fix: at rest the
  upper arm above its third by the elbow may press `UpperGive` (2.5 cm) into the chest's side before the shoulder turns it
  out. Pick of the 12 worst: A1 88 → 44, A4 22 → 13, C1 2, W3 3 (115 → 62). The trace now names what each push is for
  (`pushPart`, `pushDeg`). The gate batch (leg solve guards, layers, trace folder, portrait framing, this) is parked on
  branch `wip/gate-batch` and measured whole (full43) before it can go to main.
  Content: U7 part 2 for Chapter One (93 `again` lines, 30 interjections from Wren, Ilya and Tamsin, 19 services
  `repeat`; two gifts that came again on every talk now come once), exported; ConversationTests pass. Act 1's files next.
  Ready, waiting on the editor: arrivals face where the place's people are (`WorldStage.Heart`, `Walkabout.Place`;
  `ChapterOneTests` asserts it and captures the game's own arrival view, T43); ten more places built (`PlaceBuilder.Ids`:
  the Sallow's tollhouse, signal hill, Dry Wells, orchard, the Wheel, the salt pan, the windpumps; the Glass Flats'
  Ninebridge, Openfield, the Sump with Cistern 4 below) — P8's first step.
  **Next:** full43's verdict (commit the batch if no measure is worse than 165); the places built and captured at the
  game camera; ChapterOneTests; then the rest of A1 (the gear side's forearm and lower upper arm, by `pushPart`), W6.
- **2026-11-16 (later), Chapter One's QA findings worked through; U6 and U7 begun.** Gate: red, 165 committed. The people's part of the morning's fixes (the leg solve's guards, the gate's trace folder, the clothes' layers: gate-hashed files) is held back: the whole cast measured on them (full42) came to 166, A1 118 = 118, A4 21 → 23 (Police_Male_06 after the stretch, cap_Fire_Male_07n talking), C1 8 → 7; it goes in with the next gate batch (A1's hang held under 18° out and back together, the portrait's framing), measured whole. Done:
  (1) **the fight on the HUD** (T44): `CombatHud`: the turn order under the top row (who acts, how hurt), a health bar over
  every fighter's head that follows them on screen, the action points and the fight's last lines on a plate between the
  party and the buttons, the turn's buttons (patch up, reload, end turn, drawn icons) in the action cluster's place while
  the walkabout's give way; each attack in the ring shows its odds and cost ("62% · 4 AP"); KnockTests asserts it;
  (2) **places dressed** (T43): `PlaceYards` (Core, seeded) finds open ground off the ways people walk and fills it with
  small scenes (cook fire and stools, work corner, kitchen garden, water point, junk, generator, stores, a bench, a barrel
  stove), 26 to a place, built by `PlaceBuilder` from 49 CC0 Poly Haven props baked for the phone (`models_bake.py` now
  joins a prop's parts, applies the file's own unit scale, and survives instanced parts and shape keys);
  (3) **cloth without blotches** (T42): the outfit textures kept the photographed original in the gutters round their UV
  islands and filtering bled it across the seams; `rb_uv_islands.py` + `rb_pad.py` pad colour, dye mask and normal map
  out from the islands (395 textures, 79 bodies);
  (4) **the conversation camera** (T45, T47) stands back as far as both heads need to fit beside the page and eases
  after the pair when they move (never a cut);
  (5) **U7, conversations that never loop** (DESIGN_UNITY §5.3): spent topics close, a hub is never said twice (its
  `again` line or "Maud waits."), the next talk opens with a greeting from state, travelling companions interject; four
  EditMode tests, every conversation in the game walked without a line said twice;
  (6) **U6, the naming bible** (DESIGN_UNITY §8.1) and its validator rule; 61 display names renamed (ids unchanged);
  (7) a portrait test that finds a speaker's face from the drawn body (T41's diagnosis).
  Tests: EditMode 296 passed; PlayMode: the opening played on foot (310 s), Chapter One's road, the conversation camera,
  the shelter, the UI suite, Boot's town and walker tests pass; a held townsperson now stops where they stand (they
  finished their walk, 0.66 m); the photo test lets the stick's turn settle before the bumper's quarter turn. Shale's
  road-to-road NavMesh failed once in the long run and passed alone (order-dependent: watch it in CI).
  **A1 diagnosed (pick of the 12 worst, the stage trace of Police_Male_06):** the arm held from the frames before hangs
  15-17° off the vertical; `SkinRest` (the hand set beside the thigh) then stands the gear side's arm out to 22-24° mean,
  32° at worst (the left 16-18°): the hand is placed outside what the belt carries on that hip, and the upper arm follows
  it. A cap on the resting direction (`UpperDir`) changed nothing (A1 88 = 88 on the pick) and was taken back. The fix
  belongs in `SkinRest`: the hand rests in front of the hip's gear, or the gear gives (a corrective like the flank's),
  so the upper arm keeps its hang. The mechanism: `SkinRest`'s `wantIn` turns the upper arm by the gap `gapE`, the
  smaller of the upper arm's (`gapU`) and the forearm's by the elbow (`gapF`, within 8 cm of it) to the body's skin; on
  the gear side `gapF` meets the hip's gear and `wantIn` goes out to `-RestOut`. Every degree out, or forward, counts in
  A1 (the whole angle off the vertical), so the forearm must clear the gear by the elbow's bend instead (A2 5-35°, A3 to
  30°): when `gapF` binds, flex the elbow and carry the hand to the thigh's front, the upper arm held within ~17°.
  The pick with the held-back people fixes: A1 88, A4 22 (full42 23), C1 2 (1), W3 3.
  **Next:** the gate batch (A1 cap + T41 framing + the held-back people fixes): a pick of the eleven gear-held men, then
  the whole cast; commit only with no measure worse than 165. Then W6 (women's jog stance), T43's arrivals, play-ch1.
- **2026-11-16, the drive to v1 resumed (owner: "finish v1. do not stall.").** Gate: red, 165 (A1 118, A4 21, W6 11,
  C1 8, W3 3, F1/F2/F5/K1 1). CI's last Android run (42660600365) was red: 22 of 80 PlayMode tests. Found and fixed:
  (1) 16 tests failed by their log: the leg solve was handed a foot target whose height was not a number (a planted place
  kept from a frame with no ground under it) and `Quaternion.FromToRotation` asserted every frame after (also seen locally
  in KnockTests); now the planted place falls back to the clip's foot for that frame and the solve checks its inputs,
  naming the first bad one in a warning; (2) the gate's trace wrote into a folder CI does not have; (3) the belt (1.1 cm)
  lay under the vest it is worn over (G2): 1.4 cm; (4) the slope test compared planted feet with the clip's unplanted ones
  (3-6 cm up): now with the same person planted; (5) the shelter test expected rooms under the mouth: the new opening
  seals that door (no way down in the content), so Knock's home-to-road path is tested instead; (6) the town is given a
  minute to stand five people (CI's slower frames); (7) Chapter One's trip from Knock was refused as busy while a
  trigger's talk was open: the test reads the talk to its end, then asserts the trip. Also: `core/*.Check.csproj` get
  Unity.Mathematics, Burst and Collections (the compile checks had failed on BodySkin since the Burst job). The gate's
  inputs gain `BodyCorrectives.cs` and `*_flank.bytes` (they shape how people stand). Chapter One QA (docs/qa/play-ch1.md
  T28-T36): character creation kept the face on the stage when a people was chosen (T29, fixed), garment edges are cut
  along whole triangles and show as stair-steps at the throat in close views (T30, border triangles now cut along the
  layer's own line), the HUD named every place "Shale" (T35, fixed; the world map calls the home Knock), the HUD's portrait
  was a letter (T36, the player's face). The gear-held men's A1: the armpit's seam (moved by chest and arm together) was
  the torso's in the game's skin but no part's in the correctives, so it gave no room; now the torso's there too (pick of
  the eleven men running).
- **L1 Outfit bake** (`tools/unity/people/rb_outfit.py`): per Rocketbox body, the cloth made neutral (luminance only, its
  prints, insignia, badges, stripes and logos painted out), garment masks (up to four dye groups) and a wear map (knees,
  elbows, hems, shoulders' sun) from each texel's place on the body. Judged on full-body renders with dyes applied.
- **L2 Body catalogue and palettes** (`data/rb_bodies.json`, `data/outfits_rb.json`): which bodies each role and region
  may wear (work, casual, coats; suits only for the megacity's corp and rich), the dye palettes of `docs/WARDROBE.md`.
- **L3 Rocketbox in Unity** (RB1): people as FBX + textures → prefabs, the `SecondFace/Person` shader (skin, hair
  cut-out, dyed garments from the masks, wear and grime), Mesh LODs; the faces carried onto lore-bodied bases where
  their own body's clothes cannot be made lore-bound.
- **L4 The cast and the player on Rocketbox**: the game's people (named and extras) mapped to Rocketbox people and
  outfits; the player from Rocketbox bases with the sculptor's shapes (RB2), hair, skin and clothing colours.
- **G1 The new opening** (owner notes D, `docs/OPENINGS.md`; story in `story/` only).
- **G2 Combat** (P6, DESIGN_UNITY §5.2) · **G3 Chapter One on the phone** (P7) → build `play-ch1`, QA, hand over.
- **G4…** P8 → P13 as `docs/BUILD_PLAN_V1.md` §5, each playable build through `docs/QA.md`.

### 2d. The Unity game (owner decisions 2026-10-28; `docs/PORT.md` is the plan — read it)
**Pass 7 (owner, 2026-10-28): a redesign, not a port.** Keep only the narrative/thematic layer; rebuild the world,
every asset, the people, camera, UI, audio and the play systems to the highest aesthetic and functional standard a
modern Android phone runs (DOS2/BG3/Cyberpunk aspirational; Android the primary console). CLAUDE.md §2 has the
words; PORT.md §1 what is kept/redesigned, §4 the standard, device targets and asset strategy, §4a the phases.
P1 is closed as the narrative core (86 tests green). P2 in progress: P2.1 `docs/DESIGN_UNITY.md` written (the
redesigned game: camera, world, people, play systems, UI, audio, art direction, architecture; four spoiler-free
decisions listed for the owner in its §11). P2.2 done in the repo: the package set (Cinemachine, AI Navigation, Animation Rigging, Addressables,
Adaptive Performance, Localization, VFX Graph, Shader Graph, Timeline, Burst, Mathematics, Collections, Splines,
Cloud Diagnostics), the PlayMode screenshot tests (`Tests/PlayMode/ScreenshotTests.cs` → `unity/Screenshots/*.png`
uploaded by CI as the `Unity-screenshots` artifact), the CC0 texture library fetched by manifest
(`tools/unity/assets.py` → `unity/Assets/External/`, 31 materials at 2 K with stable GUID metas; not committed, CI
caches it), the code-built terrain test scene (`Editor/Build/TerrainTestScene.cs`: the Sallow's layers on a 512 m
terrain, captured as `terrain_iso` and `terrain_wide`), Blender 4.5 in the session scratch for the kit and people
pipelines. **Waiting on the owner:** copy `tools/ci/android.yml` over `.github/workflows/android.yml` again (it
adds the fetch step and the tests-and-screenshots job). P2.3 started: the shelter kit builder (`tools/unity/kits/{kitlib,shelter}.py`, 20 pieces as FBX with
stable metas, material slots bound to the library by `KitImportPostprocessor`), the material library builder and
sheet (`Editor/Build/{MaterialLibrary,MaterialSheetScene}.cs` → `materials_sheet`), the shelter corridor, bunk room
and cistern ring hall assembled in code (`Editor/Build/ShelterTestScene.cs` → `place_shelter_*`). The CC0 MakeHuman
data repositories are cloned in the session scratch for the people bake-off. People pipeline candidate A is built (`tools/unity/people/mh_build.py`: six bake-off people as Humanoid FBX with 69 face
and expression blend shapes each, eyes/brows/lashes/hair fitted from the MakeHuman proxies, textures beside them) and
all 28 captured clips are converted (`tools/unity/motion/cmu2fbx.py` → `Motion/*.fbx` Humanoid clips with loop and
root sidecars). The frontier kit (22 pieces) and the well-town street scene (`Test_Frontier`, three captures) join
the shelter kit. Run 6 (packages) and run 7 (people, motion, kits) build the APK.
Local Cycles sanity renders live in the session scratch (not the engine; geometry and fit checks only).
Run 8 (frontier kit, all clips) built the APK. P2.4: the owner's **wardrobe rule** (all clothing lore-consistent:
post-apocalyptic, cyberpunk, anarchistic) is recorded in CLAUDE.md §2 and DESIGN_UNITY §4; the bake-off people are
dressed from curated silhouettes and every garment texture is baked by our pipeline (`bake_cloth` in
`mh_build.py`: re-dyed, grimed, faded, patched, taped). The CC0 nature models are baked to phone budgets by
`tools/unity/models_bake.py` and committed as `.glb` under `Models/Nature/` (26; conifers become card trees in P3);
`Editor/Build/VegetationTestScene.cs` scatters them over the Sallow (`vegetation_iso` capture).
Run 9 (wardrobe, baked models, vegetation scene) built the APK. The owner's **hair rule** (gritty, functional,
no styled cuts or product) is recorded in CLAUDE.md §2 and DESIGN_UNITY §4. **`docs/BUILD_PLAN_V1.md` is the
binding hand-off plan to the v1 app** (written 2026-10-28 so the build continues at the same standard in any
session): the architecture to follow, every phase step by step, the hard parts specified (streaming terrain,
people, hair, wardrobe, motion, touch camera, combat, saves, shaders, performance, card trees), the verification
protocol, the pitfall log, the owner's open decisions and the next twenty steps. Also in: foliage cards baked
from the conifer and broadleaf scans (`tools/unity/kits/cards.py` → `Kits/Trees/tex/card_*.png`, root at the
bottom), `card:<name>` materials in the kit library, bark textures in the texture library, the people
postprocessor's slot-prefix fix, `docs/evidence/unity/` (Cycles renders of the bake-off).
**Local editor:** the owner has a Unity Personal licence. Once `UNITY_EMAIL` and `UNITY_PASSWORD` are set in the cloud environment (a Personal licence file is machine-bound and refused here),
every session runs the real editor with `tools/unity/editor.sh` (BUILD_PLAN §7.1a) and stops guessing through CI.
First use: `tools/unity/editor.sh test all`, read every capture, fix, then push.
**Local editor live (2026-10-28):** the owner's Unity account activates the editor in the session (Personal seat);
`tools/unity/editor.sh test all` runs the whole suite in about 3 minutes once the Library exists (first import
about 12). First local run fixed: people untextured (slot-name parsing), kit pieces lying flat (axis conversion),
three terrain scenes unbuilt (a partial texture fetch had emptied the manifest). All 87 EditMode and 8 PlayMode
tests pass locally with 23 captures. Known from the captures, to fix in the people and vegetation passes: eyes render
as pale blanks (cornea/iris material), hair breaks the hair rule (step 2), leaves render near-black and multi-variant
scans scatter as rows of identical plants (split the scans into variants in `models_bake.py`), the vegetation
camera sees the terrain edge.
**Unity practices (2026-10-28):** `docs/UNITY_PRACTICES.md` distils Unity's own documentation for this project
(headless editor, tests and captures, the import pipeline, textures, glTF, version control, URP mobile tiers,
terrain, streaming, characters, agent tooling) with sources, and is required reading after the plan. Applied at once:
every import post-processor has a `GetVersion`; test scenes load additively with teardown; captures use URP render
requests; the walking capture plays by state (it was frozen); kit meshes uncompressed; CI skips the Heavy category.
The plan's §6.Q lists the corrections that land in later phases (Vulkan/GLES tiers, 4 terrain layers per tile, one
skinned mesh per NPC, nature models to FBX).
**Plan revised for the in-session editor (2026-10-28):** `docs/BUILD_PLAN_V1.md` now has the working loop every
step follows (§7.0: compile checks → Blender if an asset changed → `tools/unity/editor.sh test all` → read the
full log → open every changed capture and judge it against §6.N → commit metas with the change → push; CI only
confirms and builds the APK), the machine's disk budget (§7.1), the current state (§2), the remaining P2 steps
(§5) and the next 24 steps to the end of P3 in order (§10). `editor.sh test <mode> <filter>` runs one test
class. The eyes' cause is found (the cornea shell maps onto a tiny transparent patch that mipmaps blur opaque;
fix in `mh_build.py`, §6.B.3). CI run 40663317991 showed the test job had run **0 tests** (GameCI passed the
`"!Heavy"` category with its quotes; plan §8): the workflow fix (unquoted category, a zero-test guard, the check
permission) is verified locally and pushed. **Run 40665386414 (8f0d8f6) is the first truly green CI run:** 87
EditMode + 7 PlayMode tests executed and passed (Heavy skipped), APK built in 7 minutes from the Library cache.
**Hair rule applied (plan §10 step 2, 2026-10-28):** p1 a dense crop and p5 a buzz, p3 balding (grey horseshoe, his
beard), all three painted into the person's own skin (`bake_scalp`); p2 a dull auburn work braid and p4 a tidy bun
(the rich), both re-coloured by `bake_hair`; p6 keeps her hair under a dust hood. Rejected after seeing them in the
engine: a messy crop whose fringe hangs over the eyes, long hair that pokes through the hood, a braid bun with a
styled sweep (plan §6.C.1). People textures 134 → 104 MB. Seen for later steps: p6's skin has bright red lips and her
mouth sits open (step 4, skin), eyes still blank (step 3).
**Eyes fixed (plan §10 step 3, 2026-10-28):** the cornea shell is dropped in `mh_build.py` (490 faces); people import
Blender's normals (Unity's recalculated ones turned the recessed pupil and the strand brows grey); eye material opaque,
smoothness 0.7; generated people materials are re-configured on every build. Portraits now show irises, pupils, dark
brows and lashes. Seen for later steps: in `people_motion_*` only p6 walks, p1–p5 stay in T-pose (check each avatar's
Humanoid mapping with `Diagnostics.Report`; a P2 fix before the verdict); p1's crop is glossy like wet skin (step 4:
matte stubble); p6's lips are bright red and her mouth sits open (step 4).
**Skin weathered (plan §10 step 4, 2026-10-28):** `bake_skin` gives each of the six their own 2 K skin with sun,
dirt in the creases, chapped desaturated lips, beard stubble and painted scalps, smoothness in the alpha (matte stubble).
Found on the way: every generated texture meta said "no alpha", so hair cards were solid sheets and skins read fully
glossy; the people and kit importers now take the alpha from the file. Still open for later: p6's mouth sits open (her
face shape; the red is the inside of the mouth), scars and tattoos (not built), the T-pose in `people_motion_*`.
**Walk captures fixed (2026-10-28):** five of six stood in T-pose because the scene builder recreated the animator
controller per person (each creation destroyed the previous one); all six walk now. Seen: the captured walk holds the
forearms raised in front (a retarget fault; plan §2 list, P4.4 at the latest).
**People weight (plan §10 step 5, 2026-10-28):** 102 → 66 MB (shared 1 K garment normals, normals 1 K, no sculptor
shapes on NPCs); per person in the build 7.8–10.6 MB + 5 MB shared, the rest is mesh (LODs in P4.1). Found and fixed
on the way: every mouth gaped once all animated (the rig's Jaw; merged into Head), every avatar then failed on the
stale bone map in the metas (now re-mapped every import; `editor.sh` prints `LOG PROBLEM` lines), portraits lost the
head (pose now held). MakeHuman ships 5 of the 14 expression units the plan wanted (P4 face work).
**Nature models and kits fixed (plan §10 step 6, 2026-10-28):** the 27 nature models are FBX now, 75 variants (from
the scans' own objects, rows cut at their gaps), our materials (leaves lit, not black), glTFast removed; sources live in
`.scans/` outside the Unity project. Found on the way: every kit piece and nature model lay on its side (the Blender
export's compensating root rotation, overwritten by every builder; an earlier "fix" never worked): fixed with
`bake_space_transform`, and the frontier town finally stands up in its captures.
**Scatter rules (plan §10 step 7, 2026-10-28):** the placement rules live in Core (`Core/World/Scatter.cs`: biome ×
slope × height × wash × noise, deterministic per seed) with 7 tests that run in both .NET and the editor; the vegetation
scene uses them (same scene as before). The eye-level capture no longer sits inside rising ground. The plants are still
sparse and small from the overview: density and clumping are P3.4's tuning.
**Card pines (plan §10 step 8, 2026-10-28):** `tools/unity/kits/trees.py` grows pines with Blender's Sapling (trunk
and branches) dressed in branch cards from the pine scan: three seeds, 1.8–1.9 K triangles each, 10.5–14 m. The
branch cards themselves were wrong (root at the top, dead wood in them: the black curls of the first preview) and are
re-baked for all four cards by a rewritten `cards.py`. The vegetation scene has a second tile, the Teeth, with pines
on the upper slopes from Core scatter rules; `vegetation_teeth` shows a pine clump with shadows from the game camera.
Open: per-tree hue variation (P3.4); a needle-litter ground texture for the Teeth (P3.2: the library's `forest` scan
is orange broadleaf litter).
**Playable builds** (owner asked 2026-10-28): `play-walkabout` → `play-ch1` → `play-act1` → `play-act2a` → `play-voices` →
`play-act2` → `play-story` (beta) → v1; the table with what each holds is in `docs/BUILD_PLAN_V1.md` §1.
**Fir, broadleaf and tree LODs (plan §10 step 9, 2026-10-29):** `trees.py` grows three species (pine, fir, broadleaf),
three seeds each, 1.4–2.4 K triangles; every tree is one FBX with three levels (the tree; the trunk and half the cards;
a crossed impostor of its own render) and Unity builds the LODGroup from their names. The broadleaf card was re-baked
smaller (the first one stuck out of the crown as sheets). A trees test scene shows the nine side by side and each
species' three levels (`trees_lineup`, `trees_lod`); `TreeAssetTests` checks the levels, budgets and textures.
**Addressables skeleton (plan §10 step 11, 2026-10-29):** five content groups (three kits, nature, materials) of
bound prefabs built before every player build; the bound prefabs and library materials are now committed (stable
GUIDs) and rebuild without a diff; smoke tests load a kit piece by address and the trees by label. Kit bundles hold
meshes only (textures once each, per material); library textures are 1K on Android.
**P2 closed (2026-10-29):** the verdict is in `docs/PORT.md` §5 and the evidence in `docs/evidence/unity/p2/`. People:
candidate A, whose faces pass; the hair and garment assets that fail (a braid that reads as a fringe, a hood that reads
as a cap, hair cards that read as shells up close) are P4's. Terrain tiling is P3.2's, scatter density P3.4's. The
Unity CLI was evaluated and not adopted (`editor.sh` stays).
**P3 started — the world's map (plan §10 step 13, 2026-10-29):** `tools/unity/world.py` turns the content's world map
into the 24 × 16 km world (32 m to the km): a control map of base height, roughness, biome and water (sea along the
west, the Wet's river), 32 places with footprints and elevations, the roads, the Line and the river. Core reads it
(`WorldGrid`, `ControlMap`, `WorldLayout`, 7 tests on the real files); the game's `WorldService` loads it from
StreamingAssets.
**Runtime terrain (plan §10 step 14, 2026-10-29):** chunks are generated from the world data on a worker thread and
written to Unity terrains once: ridged mountains in the Teeth, dunes and mesas in the Sallow, roads levelled along the
ground, places on pads cut into the land; chunks meet without seams. The relief styles are a second control map
(`style.bin`) blended across region borders. Known faults, next for step 17: the ground textures tile visibly, the
Teeth palette reads as sand, and the palette changes at biome-changing chunk edges.
**Streaming (plan §10 step 15, 2026-10-29):** the world streams round a moving focus: 5 × 5 chunks built, the ring
beyond prepared on worker threads, terrains pooled and created ahead, one chunk written a frame (median 10.5 ms in the
editor). Chunk terrains have no collider yet (the terrain physics module is added when walking needs it).
**Rendering tiers (plan §10 step 16, 2026-10-29):** Vulkan phones get Forward+ and the GPU Resident Drawer, GLES3
phones plain Forward, chosen at boot by graphics API; the editor and CI render the GLES3 tier.
**Terrain surfaces (plan §10 step 17, 2026-10-29):** the ground no longer tiles: the terrain uses our own copy of
URP's terrain shader that reads each texture twice (turned and rescaled) and varies the ground's brightness in broad
patches, and the texture tool takes the large blotches out of every ground texture and grades the warm ones, so the
Sallow is pale straw rather than orange. Biome borders blend softly across chunk edges (no seam; up to eight layers on
a border chunk). New sources for sand, snow and rock and a stony ground for the Teeth. Captures near and mid in
`docs/evidence/unity/p3/`. Roads still carry no surface (step 17b).
**Road surfaces (plan §10 step 17b, 2026-10-29):** roads, tracks and the Line now carry a surface: strip meshes laid
on the levelled ground with ragged verges; the old asphalt is broken in patches where the sand shows through; tracks
are stony trails. Road cuts through the Sallow's dunes are gentler (no more cliff-painted banks along every road).
**Day and weather (plan §10 step 18, 2026-10-29):** a world clock (a day in 24 real minutes), the sun on its path
and the moon at night as the one shadow-casting light, a procedural sky (gradient, sun, stars, moon, drifting clouds)
whose horizon fades into the fog so the edge of the streamed land never shows, and weather by region and day (clear
most days in the Sallow; haze, dust, storms, rain, fog and snow where the climate gives them) with rain, snow and
blown dust in the air. Regions' weather blends across borders; a change of weather comes in before dawn. Captures at
7:00, 13:00, 19:00, night, in dust and in rain in `docs/evidence/unity/p3/`.
**Props (plan §10 step 19a, 2026-10-29):** the land round the player now carries its trees, boulders, dead wood and
big bushes, placed per chunk by biome rules (clear of roads and towns) and streamed in over a few frames; the Teeth
are wooded with pines and firs. The Sallow still looks bare: its cover is scrub and stones, which come next as
terrain details.
**Small scatter (plan §10 step 19b, 2026-10-29):** stones, pebbles, twigs, dry grass and ferns now lie on the ground
as instanced terrain details (tens of thousands a chunk, drawn within 75 m); grass and leaf scans keep their cut-out
alpha (the fetch had lost it). From the game camera they are still too thin to read: the Sallow needs real bushes.
**Low vegetation (plan §10 step 19c, 2026-10-29):** the Sallow now reads as a scrub desert from the game camera:
grey-olive saltbush and grey-green needle bushes in clumps a metre or two apart (lumpy mounds made of leaf cards, each
plant a little different in colour), bigger dark bushes in the washes, dry grass tufts between them, all swaying a
little in the wind and drawn out to 150 m (the scrub used to stop in a line across the top of the frame). A new
foliage shader shades each bush as one mound and darkens its heart and base. From the 200 m view the ground is still
bare past the drawn range (a far representation is a follow-up). Captures `world_scatter_sallow`, `_close`,
`world_scatter_teeth` in `docs/evidence/unity/p3/`.
**The first town (plan §10 step 20, 2026-10-29):** Shale now stands in the streamed world, built in code from its
layout: fourteen buildings (adobe houses with parapets, vigas and spouts; the timber saloon with a patchwork tin gable
and a porch; scrap sheds of mismatched sheets under lean-tos; the brick lock-up with its cell; the concrete hall),
doors (some ajar) and windows with shutters, patched flat roofs with barrels, crates and a tank on them, fences with
gates, beaten-earth streets, the map's props from a new furnishing kit (bar counters, beds, cots, shelves, sandbags, a
hand pump, tents, a car hulk and more), clutter against the walls, awnings over street doors, its lights and every
marker the game needs. Walls and roofs show grime from the ground, streaks and sand on their tops. The town is put in
by address when the player comes within 600 m, and its walking mesh is built on the spot: a walker crosses from road
to road and goes in through the saloon's door to the bar. Roads now stop at the town's edge instead of running to its
centre. Captures in `docs/evidence/unity/p3/place_shale_street_square_wide.jpg`. Still to do: the town is sparse in
its open ground, it costs too many draw calls for the older phones (merge on measurement, step 24), roads should come
in at its exits, lights on at dusk.
**Interiors open (plan §10 step 21a, 2026-10-29):** walking into a building opens it at once: its roof, doors and
shutters stop drawing (their shade stays, so sunlight falls through the windows onto the floor) and its walls are cut
away to about a metre, with dark tops where they are cut, so the room is seen from the usual camera; walking out
closes it again. Capture `place_shale_saloon` in `docs/evidence/unity/p3/`.
**The shelter under the ground (plan §10 step 21b, 2026-10-29):** Cistern 9 now lies ten metres under its mouth: the
door in the mouth's concrete front opens onto a ramp tunnel that runs down to the vault door and the shelter's halls,
built from its map. Stepping inside opens the whole shelter: the surface (ground, roads, plants, the mouth itself)
goes away and the rooms are seen from above against the dark, ceilings off and walls cut low. The ground is cut away
over the tunnel's mouth. A walker goes from the commons up the tunnel to the road out. The rock round the mouth is now
a heap of real boulders, and walls two tiles thick are solid blocks. Captures `place_c9_mouth_shelter_hall.jpg` in
`docs/evidence/unity/p3/`.
**Water (plan §10 step 22, 2026-10-29):** the sea now lies along the whole west coast and the Wet's river runs from
above the timber town down past the dam and the river landing to the sea: murky olive-grey water, clearer in the
shallows where the bed shows through, teal where it is deep, rippling and drifting downstream, the sky and the sun
glinting in it, a thin lace of foam where the sea runs up the sand. The river falls steadily in a bed cut for it; its
banks bend and its width changes along the way; it starts as a stream. Nothing grows in the water. The water is
hidden with the ground while the player is under it. Captures `world_water_*.jpg` in `docs/evidence/unity/p3/`. Still
to do: bridges or fords where roads cross the river (a road dips into the water today), the flooded under-city's water
(with that place), wet sand at the waterline.
**The world in the app, with a measuring overlay (plan §10 step 23, 2026-10-29):** the app no longer stops at its title
card: after loading it raises the world round Shale (ground, plants, props, water, the town, the sky) and the game
camera tours four views for 20 seconds each, turning slowly: the main street and the square from the widest zoom,
inside the saloon (opened), and the town's edge over the scrub. A three-finger tap shows or hides the measuring
overlay (shown at start in this development build): frame time, CPU and GPU time, draw calls, triangles, memory, what
is loaded, the rendering tier, the phone, and a table with each view's mean, 95th-percentile and worst frame and its
draw calls. The APK is now a development build. **For the owner (step 24):** install the APK from the latest green
Android run, let it run one full lap (about a minute and a half after the world appears), take a screenshot with the
overlay showing and send it (on Vulkan, the default; the tier line says which).
**The walkabout (plan §10 step 25, 2026-10-29; playable build `play-walkabout`):** the app now sets you down at the
edge of Shale as a stand-in (one of the trial people, in a long coat) and you can walk: drag one finger to turn the
camera round (it keeps turning a little when you let go), pinch to come closer or pull back, two fingers to look
across the ground, tap the ground to walk there (far taps jog), double-tap your figure to bring the view back to
them. Walking into a building opens it. The other five trial people stand about the town, idling. The world streams
round you as you walk. The measuring tour is now a button under the overlay ("measure (tour)", then "walk" to come
back). **For the owner:** install `play-walkabout` (the release page of the tag, or the APK from its Android run),
walk round Shale and out into the scrub, and send impressions and the overlay's tour table (three-finger tap, the
button, wait for a full lap of about 80 s, screenshot). Known gaps: the people are the trial models without their
final hair and clothes (P4), no long-press pin or compass yet, you can wade the river.
**People with levels of detail (P4.1a, 2026-10-29):** the trial people were far too heavy for a phone (95–141 thousand
triangles each; their eyebrows and eyelashes alone were tens of thousands of hair strands). Each now comes in three
levels: the full person for close-ups, a ~6 thousand triangle version for the game camera and a ~2 thousand one far
off, switched by how big they are on screen. The people descriptions are now data files the pipeline reads.
**The cast (P4.1b, 2026-10-29):** 32 people built from a data file of roles and regions (labourers, raiders, a
deputy, rail crews, salt workers, fishers, timber and dam people, miners, scavengers, Tollmen, the Choir, a mender, the
megacity's poor and rich, a rider of the Wheel), each with the three levels of detail and about 6.7 MB on disk. Garments
whose own textures carried prints or logos are washed plain in the bake (wardrobe rule); robes hide the skin under them;
hats get hair that fits under them. Ten of them now stand about Shale in the walkabout instead of the trial people. CI
run 54 failed two world tests because the Boot screenshot test left the app running into later tests; every test that
boots the app now clears it (pitfall logged).
**The player's face (P4 step 2, 2026-10-29):** the player now has two bases, each carrying the face sculptor's 35
sliders (head shape, brows, eyes, nose, cheeks, mouth, chin, ears, neck) and an "aged" version of the same face for the
photograph. Hair, brows, eyelashes, eyes and collars follow the face as it changes, at close range and at the game
camera. A reroll draws a face with six to ten strong features and always lands visibly far from the last one. The
sculptor screen itself comes with the other screens (P5). Hair seen up close showed two braids sweeping a fringe over
the forehead (against the hair rule), and eight of the cast had them: re-haired (tied back or buzzed). Our own hair
for the rule's other forms (work braids, rough buns, uneven crops) is a follow-up.
**The player's wardrobe (P4 step 3, 2026-10-29):** the player's clothes are now separate pieces put on and taken off
while the game runs (a top, trousers, boots, a long cardigan over them, a knitted hat), one per slot, each following
the body, its levels of detail and the sculpted face; the skin under them is hidden so nothing pokes through, a hat
takes the hair off, and a garment can be dyed. Seen in `docs/evidence/unity/p4/people_wardrobe.jpg`. Still to come:
grime and wear changing at runtime, body-shape sliders, and NPC outfits merged for speed.
**People that stand on the ground and live a little (P4 step 4, 2026-10-29):** each person now idles their own way
(four captured idles), and now and then gestures (talks, argues, drinks, waves, stretches, yawns) while standing; feet
meet sloped and uneven ground instead of sinking or floating (`docs/evidence/unity/p4/people_motion_slope.jpg`: in
front planted, behind not). The townsfolk in Shale and the walker carry both. Still to come: turning on the spot and
side-steps (no clips yet).
**Falling (P4 step 5, 2026-10-29):** people can now fall as a body (a push, a blow, a death), land on the ground and
lie there, and get back up (`docs/evidence/unity/p4/people_ragdoll.jpg`). The getting up is a quick blend for now;
a captured get-up motion comes later.
**Portraits (P4 step 6, 2026-10-29):** anyone's portrait is now drawn in the game under a steady studio light, kept, and
shown at once when asked again (`docs/evidence/unity/p4/people_portraits.jpg`). Seen in them: the one hair left that
the hair rule allows is a neat bun from behind (not rough), eyebrows read as dotted, darker lips come out lilac, and
the aged face needs aged skin. Those are the people's next quality items.
**Hair of our own (P4 step 7, 2026-10-29):** the game now makes its own hair in the hair rule's forms: a rough bun,
a work braid, an uneven crop, and long hair matted under a wrap. Each is a layer lying on the scalp whose hairline breaks
up into strands, with locks, a knot or a plait on top. It fits any head the face sculptor makes. Eight of the cast and
both player bases wear it now (`docs/evidence/unity/p4/people_hair.jpg`); one of the found buns is kept. The dark
triangle seen under one eye in the hair test was the nose's shadow from a sun at the side, not a fault in the face.
**Natural motion (P4.8, 2026-10-29, the owner's report: "arm motions look so unnatural, along with general body
positions"):** the captured motion itself was fine; the way it was converted for the game's skeleton was not. Every
large turn of a joint was being split into angles in the wrong order (arms reached forward, walks held the forearms up),
each clip measured itself against its own first frame instead of a standard standing pose (a walk against a stride), and
the people's joints had no twist spread. All three fixed and the 28 clips rebuilt: standing people let their arms hang,
walkers swing them low, the hands rest relaxed (`docs/evidence/unity/p4/people_motion_frames.jpg`). People now keep
their heads level instead of gazing up, and their feet sit on the ground instead of 1-2 cm above it.
**Faces (P4.9, 2026-10-29):** eyebrows are painted into the skin (the thin strand brows read as black dots and are
gone), lips take their colour from the person's own skin (no more lilac lips on darker skin), and the player's face has
an aged look for the photograph: lines, creases, tired eyes, spots, greying brows and stubble, and greyed hair, blended
in as the face is aged (`docs/evidence/unity/p4/people_portraits.jpg`).
**The interface begins (P5.3a, 2026-10-29):** the game's own interface now exists on the phone: a field-notebook look
(paper, ink, a rust mark), two typefaces (Barlow for the controls, Literata for the notebook), plates of dark glass for
what sits over the world, buttons sized for a thumb, and everything kept clear of the notch and the gesture bar. Screens
stack (a question over a page, back closes the top one) and a finger on the interface never moves the camera. The start
card is drawn with it. Seen in `docs/evidence/unity/p5/ui_foundation.jpg` and `ui_modal.jpg`.
**Words and the HUD (P5.3b, 2026-10-29):** the interface's words now come from a string table (English; another
language is a column away), and the walkabout has its HUD: where and when and what to do next at top left, a compass at
top right that turns with the camera, the party's faces and health at bottom left, and under the right thumb the notebook,
the map and the pack (hidden until those screens exist). Seen in `docs/evidence/unity/p5/ui_hud.jpg` and
`ui_hud_quiet.jpg` (nothing tracked, turned round).
**Acting on people and things (P5.3c, 2026-10-29):** a tap on a person or a thing now opens a ring of what can be
done with it (talk, look, take, use, steal, give, attack, as the game allows; what cannot be done now shows dimmed),
named at its centre and kept on screen whatever corner was tapped. In the walkabout the townsfolk answer it: talk and
the stand-in walks over, the person turns and talks; look and they meet each other's eyes and the person waves. Seen in
`docs/evidence/unity/p5/ui_radial.jpg` and `ui_radial_corner.jpg`.
**Conversations (P5.3d, 2026-10-29):** talking to someone now opens a page at the right of the screen with the
scene still beside it: their portrait and name, the line written out the first time (whole when heard before), what
your skills notice, and your choices with any skill check shown up front, met or not; what was said scrolls up as a
log. In the walkabout, talk to one of the townsfolk and their real conversation from the game opens. Seen in
`docs/evidence/unity/p5/ui_dialogue.jpg` and `ui_dialogue_log.jpg`.
**Conversations as scenes (P5.3e, 2026-10-29):** when a conversation opens the camera glides from the game view into
the scene: over your shoulder at the person you are talking to, then close on them as they speak, framed in the part
of the screen the page leaves free, never behind a wall; it glides back when you are done, and the HUD steps aside
meanwhile. Seen in `docs/evidence/unity/p5/conversation_twoshot.jpg`, `conversation_other.jpg` and
`conversation_player.jpg`.
**The notebook (P5.3f, 2026-10-29):** the field notebook is open: your quests (what to do next ticked off or not,
the journal under it), the leads and what they add up to, the people you have met, letters and the decisions you have
made, as a book on a dark desk. Track a quest from it and the HUD shows its next step. In the walkabout, talking to the
townsfolk can now start the game's real quests, which then appear in the notebook and on the HUD. Seen in
`docs/evidence/unity/p5/ui_notebook.jpg` and `ui_notebook_leads.jpg`.
**The map (P5.3g, 2026-10-29):** the world now has a real map, painted from the same ground you walk on: a
surveyor's sheet on paper with the regions in muted colours, the hills shaded, contours, the sea, the river, the roads
and the rail line. Open it from the HUD: drag and pinch it, see where you stand and which way you face, tap a place you
know for how long the journey there would take. Seen in `docs/evidence/unity/p5/map_sheet.jpg`, `ui_map.jpg` and
`ui_map_card.jpg`. Still to come: the local map of the place you are in, pins, and the journeys themselves (with the
systems, P6).
**The pack and barter (P5.3h, 2026-10-29):** open the pack from the HUD and your character stands on the left in a
pool of light, wearing what you wear: put on the leather duster and the coat is on them at once; drag across them to
turn them. Everything you carry is drawn in ink on the pages beside, by section, with how many and how worn; tap one
for its card, its figures set against what you have in hand or on your back (better in green, worse in red), and
equip, sling or use it. Stall-keepers in the walkabout can be traded with: their goods and yours priced on either
side, their face across the table, and a haggle you can see before you try it (your Barter against what it takes,
what you would win, what a refusal costs, the odds; once a day each). Seen in `docs/evidence/unity/p5/ui_pack.jpg`,
`ui_pack_worn.jpg`, `ui_pack_figure.jpg`, `ui_barter.jpg` and `ui_barter_haggle.jpg`. Still to come: things drawn
from real models once there are things to pick up (P6), and the wraps, goggles, plates and weapon in hand shown on the
figure.
**Clothes in layers (P4.10, 2026-10-29):** the player's clothes have a shader of their own: a coat now sits over the
shirt under it instead of the shirt showing through in patches, and each garment can be dirtied (most at the hem) and
sun-faded as the game describes it. Seen in `docs/evidence/unity/p4/people_wardrobe.jpg` and
`docs/evidence/unity/p5/ui_pack_figure.jpg`.
**Character creation (P5.3i, part 1, 2026-10-29):** the creation screen is in: pick one of the four Cistern origins or
make someone of your own, a name and pronouns; shape the face with the sculptor (35 sliders in nine groups, with the
face filling the frame, or roll another face); pick the body type, the height and the dyes of your clothes; take the
standard start or roll your attributes the old way (roll, keep, recall, then move points); tag three skills and take
up to two traits; begin. Seen in `docs/evidence/unity/p5/ui_create_who.jpg`, `ui_create_face.jpg`,
`ui_create_body.jpg`, `ui_create_attributes.jpg` and `ui_create_skills.jpg`.
**The look (P5.3i part 2, 2026-10-29):** a Look page in creation: the skin lighter or darker, rosier or warmer,
freckles; the hair's colour (dull, dusty, sun-bleached or greying); the eyes'; a scar (eight, from a split brow to a
burn on the jaw) and a tattoo (eight, from a Cistern number on the neck to a tally on the cheek), all on the live face.
Seen in `docs/evidence/unity/p5/ui_create_look.jpg` and `ui_create_look_face.jpg`.
**Body and hair (P5.3i part 3, 2026-10-29):** creation is complete: the Body page has leaner or heavier and softer or
harder worked (the clothes and the hair follow the body), and the Look page has five hairs (shaved, cropped short,
tied in a bun, a work braid, matted), each recoloured by the hair colour and greyed in the photograph. Seen in
`docs/evidence/unity/p5/ui_create_body.jpg`, `ui_create_look.jpg` and `ui_create_hair.jpg` (every hair on both bodies).
**Title, settings, saves and pause (P5.3j, 2026-10-29):** the app now opens on a title over the world as it comes
in: continue (your last save, who, where and which day), a new game (character creation, then you are set down in
Shale in the body you made, dressed as you dyed them), load, settings. Settings: four text sizes that re-set every word,
high contrast, how far and which way a drag turns the camera, difficulty (enemy aim and damage only), combat speed,
skipping lines already heard, autosave. Saves: an autosave as a game begins and whenever the app goes to the background,
a quicksave and three slots by hand, each with a picture of the scene; loading puts you back where you stood with the
camera as it was. The menu button (top right, under the compass) or the back gesture pauses: time stops; save, load,
settings, or back to the title. Seen in `docs/evidence/unity/p5/ui_title.jpg`, `ui_settings.jpg`,
`ui_settings_large.jpg`, `ui_saves_load.jpg`, `ui_saves.jpg`, `ui_saves_overwrite.jpg`, `ui_pause.jpg` and
`walkabout_player.jpg`. The measuring tour (step 24) now runs from inside a game: begin one (or continue), then the
three-finger tap and its button as before.
**Photo mode and the pad (P5.3l, 2026-10-29):** photo mode, from the pause (or P): the world stops, the camera is free
round you (closer, lower and higher than in play, a wider or longer lens, on your face or the whole of you), you can
set the hour for the light, make a face (still, half a smile, a grin, hard, wary, worn out, a sneer, a squint), frame
it (the screen, wide, upright, square) and take it: the picture is kept at 2560 px across with your photographs (on the
phone, in its gallery). A gamepad now plays: the left stick walks, the right turns the camera, the triggers zoom, the
bumpers turn the view a quarter, A acts on who is near, Y the pack, X the map, the view button the notebook, start
pauses; the keyboard too (WASD, Q/E, R/F, Space, I, M, Tab, P, F5/F9). Seen in `docs/evidence/unity/p5/ui_photo.jpg`,
`ui_photo_upright.jpg`, and two pictures photo mode kept, `photo_face.jpg` (evening light, half a smile) and
`photo_upright.jpg`.
**The town's things (P6.1 part 1, 2026-10-29):** the crates, shelves and lockers of Shale can be opened: tap one, you
walk over, and its things lie beside your pack; tap to take or put back, or take all. A locked one needs your Locks
(each try takes two minutes; picked, it stays open and earns XP; if it holds, the HUD says how far short you are).
What you leave stays there. The pumps, the signposts and the back room's bed say their piece when you look at them.
Seen in `docs/evidence/unity/p6/ui_loot.jpg` and `ui_loot_taken.jpg`.
**The camp (P6.1 part 2a, 2026-10-29):** make camp at any fire (Shale has four: tap one, you walk over), anywhere
under the open sky (the new camp button after the pack, K, or the pad's d-pad down), or in a bed of your own (the back
room, once it is yours). The notebook's camp page opens beside you and the world waits: rest an hour, four, a night, or
until evening (by day) or morning (at night), each rest wanting water and a long one food; hunt and set snares where
there is game (they keep, for days, where you set them); cook what is raw, mend what is worn with a repair kit, and in
a town write a letter to someone you have met. Each thing says what came of it, and the hour on the HUD and the sky move
on with it. Seen in `docs/evidence/unity/p6/ui_camp.jpg`, `ui_camp_done.jpg`, `ui_camp_write.jpg`,
`walkabout_camp.jpg` and the HUD with its camp button, `p5/ui_hud.jpg`.
**Things on the ground (P6.1 part 2b, 2026-10-29):** in the pack, choose something and drop it (one, or the whole
stack; keys and papers stay with you): it lies at your feet in a tied sack, where it stays (saved with the game), and
another thing dropped near it joins the same sack. Tap the sack to take from it: you walk over, stoop for it, and its
things lie beside your pack; empty it and it is gone. Seen in `docs/evidence/unity/p6/walkabout_ground.jpg`.
**Sitting (P6.1 part 2c, 2026-10-29):** tap a chair (the saloon has a few) and sit: you walk to it, turn and sit down
with your feet on the floor; walk anywhere and you get up first. When you make camp out of doors you sit on the ground,
facing the fire if there is one, and get up when you break camp. Seen in `docs/evidence/unity/p6/walkabout_sit.jpg` and
`walkabout_camp.jpg`.
**Bodies (P4.11, 2026-10-29, the owner's note on dimorphism and shape):** women and men now differ as they do in
life (women narrower in the shoulder with wider hips and a waist, slighter necks, wrists and hands; men broader in the
shoulder, narrower in the hip), and the cast spreads over real builds and heights (gaunt, wiry, lanky, stocky, broad,
pear, hourglass, a few heavier among the comfortable; men 162 to 189 cm, women 151 to 176), most of them lean. Your own
body starts from the same baseline. Seen in `docs/evidence/unity/p4/people_bodies.jpg` (every body front-on, before and
after), `people_cast_lineup.jpg` and `people_wardrobe.jpg`.
**Shale keeps its hours (P6.2 part 1, 2026-10-29):** the town's people now live by their routines on the world's
clock: each walks to where the hour has them (the sheriff patrols the street in the morning and keeps her desk at noon,
the factor his counter, the barkeep the bar into the night), goes home and in to sleep, or is away, and comes out again
in the morning; after a rest everyone is where the hour has them. Each wears a body of their own sex and near their age
from the cast (18 people, 18 bodies). Someone you talk to waits for you. Doorways are a little wider, and the rooms of
the town can now be walked into from the street (they could not before: a second, unjoined walking mesh). Seen in
`docs/evidence/unity/p6/walkabout_town_noon.jpg` (the sheriff at her desk) and `walkabout_town_night.jpg` (the bar).
**People come and go with you (P6.2 part 2, 2026-10-29):** every place now brings its own people, not only Shale:
Cistern 9's shelter folk are there when you come to it. People far from you are kept as plain records of where their
day has them; within about 120 m they step into the world, the nearest first, and within 60 m you see them in full
(their gestures, glances, feet on the ground); walk away and they quietly go again, always where the hour has them
when you come back. This keeps the phone's work to the people near you. Seen in
`docs/evidence/unity/p6/walkabout_people_shelter.jpg`.
**Sneaking (P6.3 part 1, 2026-10-29):** you can sneak now (the new button by the camp button, Ctrl, or pressing the
pad's left stick): you crouch low and go slowly, in captured motion. The people about see by the light that is
really on you: in the noon sun they see you from far off, under a roof or at night only close up, and a lamp gives you
away; nobody sees behind them or through a wall, and running is heard. Someone growing wary turns their head to
look at you, and the eye at the top of the screen fills as they notice, turning red when you have been seen. Also
fixed: nights in the game were secretly lit like day; now they are moonlit. Seen in
`docs/evidence/unity/p6/walkabout_sneak.jpg`.
**Whose things are whose (P6.3 part 2, 2026-10-29):** the town's crates, shelves and lockers now belong to whoever
keeps the room they stand in (the barkeep's shelf, the sheriff's locker, the factor's crate), and the loot screen
says whose a thing is and who can see you. Take from it while nobody watches and the owner only finds it gone; take
from it in front of someone and they remember, trust you less, and word of a thief goes round the town and down its
roads. The back room's locker becomes yours once the room is.
**Arms clear of the body (P4.12, 2026-10-29, the owner's note):** the hands no longer sink into the hips. Every body
is measured when the game is built, and after each frame's animation the arms are kept just outside the body and its
clothes, standing, sneaking and walking, for you and everyone near (6 cm in before; none now). Seen in
`docs/evidence/unity/p4/people_arms.jpg` (before | after).
**A new opening, designed (2026-10-29, the owner's note):** `docs/OPENINGS.md` studies how the great games open and
sets the rules for ours; the new beginning itself is written in the secret story plan (you no longer begin inside a
shelter: you begin with a home, a trade and people of your own). It is built into the content as P7's first step.
**Bodies as varied as in life (P4.13 steps 1-2, 2026-10-29, the owner's note):** people can now be made from two base
bodies and their own measurements, so the game can have as many people as it needs without a model each (the
townsfolk move over to it in the next steps; the creation and the lineup use it now). A woman's
bust runs from small to full and its lift falls with the years; seats, hips, waists, thighs, shoulders, chests, arms and
bellies vary; men and women are as tall as real people are (most men 168-182 cm, women 156-168, with the short and the
tall); bodies stay lean unless their owner is comfortable (merchants, the megacity's rich), and muscle comes with hard
work. Ancestry, age, skin, hair and greying follow who a person is. The arms stay clear of every one of these bodies.
Character creation gained the same body sliders. Seen in `docs/evidence/unity/p4/people_bodies_*.jpg` (front, side,
close). Also fixed: skin no longer shows through a sweater on a fuller figure.
**Everyone dressed for their trade (P4.13 steps 3-4, 2026-10-29):** every garment the game's people wear (117
pieces: shirts, sweaters, coveralls, robes, coats, boots, hats, hoods, masks, goggles, gloves) now fits both base bodies
and follows every body's shape, so anyone can wear anything that suits them. The townsfolk are now made this way:
each has their own body, face and stature, dressed by their trade and faction (a guard's vest and gloves, a pilgrim's
robe and sandals, the rich in silk and dark glasses), dyed and worn. Arms stay clear of the clothes too. Seen in
`docs/evidence/unity/p4/people_cast_wardrobe.jpg` and Shale in `docs/evidence/unity/p6/walkabout_town_bases.jpg`.
**Places alive with their own people (P4.13 step 5, 2026-10-29):** besides the named people, every place now has
its background people at their work: traders at their stalls, porters and settlers about the streets, the Choir's
novices in the orchard rows, scavengers among the fallen windpumps, salt cutters on the salt pan, gang hangers-on,
the megacity's crowds. Each has a first name, a face and body of their own, clothes for their trade, a spot or a
stretch of ground, hours (most go home at night) and a few words to say. Shale went from 18 people to 32. Seen in
`docs/evidence/unity/p6/walkabout_town_crowd.jpg`.
**One way to make everyone (P4.13 step 6, 2026-10-30):** the 32 old one-off character models are gone (214 MB
lighter); every person in the game is now made from the two base bodies with their own measurements, face and
clothes, and keeps whatever the story fixes about their look (hair, scars, skin, eyes). Sixty of them side by side:
`docs/evidence/unity/p4/people_sixty.jpg` (men 163-189 cm, women 146-178 cm, every build and trade). Still to polish:
undyed clothes look too clean and pale in a crowd, dirt on clothes barely shows, and the men have no beards yet.
**Owner's notes (2026-10-30, binding):** too much grey; no masks, sacks or headsets hiding faces; a cyberpunk
wardrobe from real research; women not all pear-shaped and real breasts; men's shirts must not read as breasts; push
Unity's graphics; far more difference between peoples. The Shale showcase (`docs/evidence/unity/p4/shale/`, every
resident in their outfit) is the yardstick, re-rendered after each step.
**P4.14 in progress (2026-10-30, WIP checkpoint):** steps 1-4 are written and the two base bodies are being rebuilt
with the new shapes. Done in code: 24 pieces retired from the wardrobe (every mask, sack, gas mask, plague mask, goggles
over the eyes, opaque glasses, closed helmet, the headset, both chest-pocket shirts, the printed suits, the costume
pieces; `garments.ts` says why for each, and the Unity project no longer receives them); children are children (a
child's body shape, statures by a growth chart, no beard, no bust); ancestry comes in clusters (most people mostly one
ancestry, every place with its own community mix), with skin from very fair to very dark, hair and eye colours as found
in each ancestry; colour palettes by trade and faction from the research (`docs/WARDROBE.md`), dye chances raised,
nothing grey by default; women's figures of the five real types at their real shares, breasts varying in set, spacing,
shape and fullness, tops draping over them (a cone-tent filter in the garment refit) instead of shrink-wrapping; men's
chests as pectorals; a woman's face never a man's (the reroll keeps jaw, chin, neck, brow in the sex's range); hands at
rest (fingers curled; they stood flat and spread in the mesh's bind pose because no clip drives them); the showcase now
renders people as the game poses them. The owner's screenshot (a woman with a square jaw, flat spread hands, a sleeve
the arm came through) is the check: a close-up render of that resident must be clean before the next sheet goes out.
The close-up found the cause of the owner's "weird arm and hand position": the showcase froze a culled Animator on
its first blended frame (a test fault; the game's pose was right), and the "limbs through clothing" was the trousers'
waistband through the sweater, now clipped by a cover mask under outer garments; tops now drape over the bust at rest
too, and the skin ages with the years. Rendered and sent (2026-10-30): `docs/evidence/unity/p4/shale/shale_p414_{1,2,3}.jpg` (every Shale resident, whole,
in colour, no faces hidden, children as children, ancestries apart), `closeup_mags.jpg` (the resident from the owner's
screenshot: a woman's jaw, hands curled at her sides, nothing through the cloth), `kit_generated.jpg` (the ten generated
pieces on both bases). Step 5's first batch is in: ten pieces cut from the helper meshes (`GENERATED_GARMENTS`).
**Owner's notes (2026-10-30, pass 8, binding; CLAUDE.md §2):** faces, hair and skin variety far behind BG3 / CP2077 /
KCD2; far from photorealism (Unity can do more, even on a phone); some have no eyebrows, faces incoherent, dimorphism
not clear enough; people do not look their age, and the world's life expectancy is shorter; use the best free assets.
This supersedes the P4.14 step 6 plan: the people are rebuilt on the best free pipeline found by a bake-off
(`docs/PEOPLE_RESEARCH.md`), with coherent faces from phenotype presets, ages that show, brows always, a skin shader
with subsurface scattering, better hair, and the look (ACES, grading, SSAO).
**Owner's notes (2026-10-30, pass 9, binding; CLAUDE.md §2):** characters not differentiated enough by ancestry; faces
must come from defined archetypes, coherent bundles of features that go together probabilistically by ancestry, sex,
age and build, not a reroll of independent sliders; the owner's examples are illustrative, the regularities are to be
worked out from the real world. **P4.15a (in progress):** the catalogue of regularities with sources is
`docs/PEOPLE_RESEARCH.md` §6; the model is in Core (`Faces`: archetype faces; `Peoples`: stature, legs, hair form,
greying, balding, beards, brows, figures and fat by people; `Bodies.For` assembles everyone from both; the random reroll
is gone; creation picks "your people" first). The skin shader draws the brows (they vanished on fair skins), recolours
the shaved scalp to the hair and recedes the hairline by Norwood's order. The base decision: MakeHuman topology stays
(Reom rendered and compared, §5), with 21 more face targets. Tests: `FacesTests`, `PeoplesTests` (Core 203 pass).
Done since: the bases rebuilt with the 21 face targets and two coily hair styles (`sf_coils`, `sf_cornrows`,
`hairgen.py` v17); the skin's head frame fixed (it lay on its side in the mesh's own space, so every mark drawn in it,
beards, scars, tattoos, freckles and the brows, landed rotated: BUILD_PLAN §8); brows drawn after the tone; beards drawn as
strands over shadowed skin; the bald scalp duller; the look profile's folder created; the base assets force-reimported
after a disk-full import (`Diagnostics.ReimportPeople`); the lineup made resumable (`SF_LINEUP_SINCE`) because the
headless editor's software GL faults now and then. P4.15a done (lineup sheets in `docs/evidence/unity/p4/peoples/`).
**P4.15b, Shale's residents with the archetype people:** the first render showed five women topless, men barefoot and
a fin of cloth beside some legs. Causes and fixes (BUILD_PLAN §8): empty `.meta` files and broken imports from the
disk-full import dropped garments from the sets (restored; `npm run check` now fails on an empty meta; `WardrobeBuild`
errors on a missing garment; the Dresser takes a stand-in); a garment's own LOD group took its renderers out of the
person's, so all three levels drew at once (fixed in `Wardrobe.Put`); Blender's decimation left slivers in coarse
levels (`mh_build` now checks each level against the whole surface; bases rebuilt). Tests: `WardrobeSetTests`. The
Shale test also captures each face (`shale_face_NN`, `SF_SHALE_ONLY` for a few); `tools/unity/people/shale_sheet.py`
builds both sheets. From the faces: the hoods that hid a face, the superhero cowl and the stethoscope (a grey neck
ring) retired; the men's bronzed bake balanced to the women's (`_BakeBalance`, measured by `WardrobeBuild`); the fair
end rosier; a place's extras each their own name; beards redrawn (the owner's screenshot: a beard on the nose, blond
brows and beard on a brown man; BUILD_PLAN §8): masks on measured landmarks, salt and pepper hair by hair, brows that
keep their colour, greying by a personal pace. Tests: `PeoplesTests.AnAuthoredGreySaysHowGreyNotWhatColour`,
`ExtrasTests` (names). P4.15b done (`docs/evidence/unity/p4/shale/shale_p415_*`).
**P4.16, the hairline (the owner: "the hairline looks awful"; use the best free hair; the owner chose Unity's Defender
demo grooms, personal non-commercial use, credited in `docs/CREDITS.md`):** the grooms are read at build time
(`SF_GROOMS` = the demo's "Hair Files"; `tools/unity/people/tfx.py`, `groom.py`) and turned into our cards. The hairline
is measured from their roots (`hairgen.HAIRLINE_*`, the Skin shader's `Hairline()`: lower at the temples, the
sideburns and behind the ears), the shell is cut along a smooth contour, the grooms' baby hairs and front wisps lie
along it on the bun, the matted hair and the crop, `sf_braid` is now the Loose groom's crown braids into a plait, the
crop's cards are narrow and lie flat, and hair keeps its scalp layer at the game camera's levels (it had been dropped:
everyone's hair from play distance was a dozen locks over painted stubble; BUILD_PLAN §8). Bases rebuilt
(`hairgen.py` v18); sheets `shale_p416_*` and `hairline_p416_before_after.jpg`. P4.16b: the harness vest, which read as
bare skin under straps (runtime dye on a tight piece; its UVs ~60 x 40 pixels of the bake), is olive canvas in its own
colour with straps and a waist band; every generated garment's UVs now fill its texture; the crop's edge fades over
1.5 cm (`hairgen.py` v19; `vest_p416b.jpg`, `hair_p416b.jpg`). Open: the women's crop still reads as a thin cap; white
dyes on the generated bomber and cargo read as a unitard. P4.15c done: the skin's main light by pre-integrated
scattering (`Shaders/Skin/skin_lut.png`), pores over the bake (`skin_pores_n.png`, depth 0.5), a faint second specular
lobe (0.04: at 0.15 foreheads shone like oil), a soft Kajiya-Kay band along the hair (`_HairSheen`); the materials get
them in `PeopleImportPostprocessor` (`skin_p415c.jpg`). **Owner pass 10 (2026-10-30, binding): the people are judged
against real people from now on** (`docs/PEOPLE_REALISM.md`: the diagnosis, the plausibility gate, steps R1-R6; CLAUDE.md
§2). R1 done: the gate (`tools/unity/people/gate/`, README there; `PeopleGateTests`), baseline 0 of 252 pass
(`docs/PEOPLE_REALISM.md` §7, `docs/evidence/unity/p4/realism/`). R2 done: Core `Proportions` draws each adult's head and
neck measures from ANSUR II and face proportions from FairFace and solves the shapes to them, then checks the result
against every real range and redraws if it falls outside; menton re-measured (it had been the throat), women's vault 10 mm
too tall found and held by two new ANSUR measures, stature scale allows for neck and head shapes, women's brows raised;
**206 of 252 pass** (`docs/PEOPLE_REALISM.md` §8, `gate_r2.txt`, `board_r2_*.jpg`). Grey hair only from 55 (Core
`Bodies.GreyFrom`; authored greys under 55 dropped). R5 part 1 done: beards as hair cards (four styles, the male base's
`beard` slot), grey from 55 coming in over ten years, a skull-width shape, the gate's distinct-people rule, the face
measured bare of its beard, looks fitted when first shown; **190 of 252 pass** with real variety (`docs/PEOPLE_REALISM.md`
§9, `board_r5a_*.jpg`). R4 part 1: an apparent-age estimator against FairFace's bands (ours read the old a decade young)
and the years in the skin's relief (`Skin.shader` `WrinkleAt`; §10). R5 part 2: the hair grows from the head (no bald band:
the layer starts at the painted line, roots tinted under it), strands and locks instead of a plastic shell, grey as salt
and pepper (`PlayerLook.HairBase`), no dark holes in grey hair; close-ups by `PeopleGateTests.HairCloseups`; **184 of 252**
(§11, `hair_r5b_closeups.jpg`, `board_r5b_old.jpg`); part 3: sparse light stubble, finer full beards, **186 of 252**
(`beards_r5c_closeups.jpg`). Apparent age and sex by real-photo networks (`gate/apparent.py`, §12): our women are read as
men twice as often as real women (inner face alone), our over-58s twelve years young with the head and neck in frame
(the inner face reads its age). The sexes' cues tried (`SexCues`: faces pushed to each sex's side inside its range, finest
and heaviest brows): the network barely moves, so its gap lies in makeup or rendering, not shape (§12). R5 part 4: the
square notch at the front of every hairline (a rule against the face cut the forehead's bulge) is gone; fewer women
cropped; **188 of 252** (`hair_r5d_closeups.jpg`, `board_r5d_shale.jpg`). The skin's colour zones are in
(`Skin.shader` `Zones`; 185 of 252). **R3 done (2026-10-30): faces from real faces, and the gate calibrated on real
people** (`docs/PEOPLE_REALISM.md` §13). The old gate failed most real people (one check per measure: 54 % of ANSUR's, 36 %
of FairFace's faces passed), so it is now joint regions that pass 97.5 % of real people (3D: head and neck given stature;
2D: proportions, whole shape and apparent age at one coverage), plus a population check of each age class's apparent age.
Every adult's face is three real FairFace faces of their people, sex and decade blended with the real spread kept (Core
`RealFaces`, `FacesData`; `gate/fairface_shapes.py`, `faces_fit.py`), picked for the body's fullness, the striking nearer
the middle; head and neck drawn given the body's mass (ANSUR); depth sliders never set from photographs; brows, chin and
nose reach further (`Sculpt.Extended`); the chin finder fixed (it took a larynx for a chin) and the response models
refitted; Core tests hold dimorphism, ancestry and age against real faces within sampling error. **245 of 252** pass
person by person (`gate_r3.txt`, `board_r3_shale.jpg`), **but the gate fails as a whole and the boards fail by eye**: our
50-69s read 10-13 years young, three in four women are read as men (real 37 %), and two pairs share real faces.
**R4 part 1 in progress** (`docs/PEOPLE_REALISM.md` §14): facial contrast measured against FairFace (`gate/contrast.py`);
lash lines, lips by sex and years, the eye's white and iris, per-vertex occlusion in; lips now near real, the eyes not yet
(ours as light as the skin, real a third darker). The GLES3 tier has no post-process data (every editor and CI capture,
and GLES3 phones, ungraded since the tiers were split; given it, the editor's software GL crashed, so the gate studio grades
on readback instead, and GLES3 phones are open for a device); contrast is
compared by people; brows and lips' darkness now real, eyes near real on white men, still wrong on dark skin; age and sex
reads barely moved (§14, `gate_r4a.txt`). CI's Unity test job had been cut off at 40 min since P4.15c without testing anything (a Library cache saved only on
success, so every run imported from scratch): the cache now saves always and the limit is 150 min; first green run to
confirm. Locally the full suite (Heavy included) crashes the software GL driver in `PeoplesLineup` after the people's
renders; alone it passes. **R4c done** (`docs/PEOPLE_REALISM.md` §15): the skin's colour is measured (Core `SkinColour`:
tone to the cheek's CIELAB from dermatology's spectrophotometer readings by people, tested per people; `_ToneMul` over the
balanced bake; the aged bake balanced to the young bake's colour, `_AgedBalance`); the eye against it (`Looks.EyeWhite`
by the skin's pigment, brown eyes' shade by pigment `Bodies.DarkEyes`, the iris a cornea's catchlight with the room's
reflection occluded, men's lash lines lighter, brows dense at the core); the gate studio meters faces as a camera
(`Studio.Meter`); `contrast.py` reports the eye region by parts and people; `ShaderTests.OurShadersCompile` in CI. Eyes now
near real for most peoples; **apparent age still far young** (58+ read 28, real 49) and the sex read short (women as men 55
%, men as women 20 %; real 37 % and 3 %): the boards show smooth faces without the soft tissue's years, white hair as a cap
and white beards as teeth. CI's Android workflow no longer cancels a running test job on a push (run 128 the first to run
the full suite; read it). **R4d in progress** (§16): the age reader keys on the skin's surface detail (sharpening +6 years, colour and eyes under 2);
the lines start at 25 and read stronger, the aged bake is whole by 62: 45-58 read 27 and 58+ 33 (real 37 and 49; were 22.5
and 28), the 30-45s still 23 (real 30). Holding head-age to the years cost the sex read (it carries a sex difference in the
fits) and was reverted. **R5 beards**: moustache cards end at the lip (hairgen v32); they still read as a bright fringe.
**CI**: run 128 was the first test run to finish (2 h 19 min): the Unity job now runs PlayMode only (the Core workflow
runs EditMode with .NET), UI tests have 15 min each, the wardrobe test checks a hat that hides; nine of ten hats hide no
skin under them (no delete list in their proxies: a poke-through risk, owed). **Sexes' cues (R4, rounds 24-26)**: men's brows denser,
women's finer, lips' red to real by sex; the sex read barely moved (women as men 58 %, men as women 15 %); the lips' darkness (0.136 against men's 0.052) does not
answer the lightening term, the mouths being closed (to trace). **Look-alikes (#112) done**: Core `Cast` draws everyone named
in one order, each leaving out the real faces of those before who share any map with them; no two people of a place share a
real face (`CastTests`, every map). **Lips traced (#115, §16)**: the masks round the mouth follow each base's mouth (the men's
sits 0.08 lower: `_Mouth`, `WardrobeBuild.MouthLine`), the lips' occlusion floored; men's lips' red near real, darkness
0.099 against 0.044 (the line and the shade under the lower lip; the gate studio's 28 degree key lights from higher than the
photographs, and a lower key moved the eyes', brows' and sex read's calibration away: a studio fitted to the photographs is
owed). **Faces' spread (#116)**: ours varied 0.57-0.74 of real people's in the face's width, the eyes' spacing and the nose
because each head's measures (ANSUR) and face (FairFace) were drawn apart and the solver split the difference; the face is
now solved first and the head drawn given it as loosely as its own spread (`Proportions.Fit`; response models refitted),
rendered 0.71-0.76 in the face's width over height (0.60-0.62 before) and the heads' measures at real people's spread; **gate
249 of 252** (no look-alike pair; 1 head, 1 age, 1 proportions). The photograph's last steps (224 px, JPEG 75) applied to
ours read the same ages: the years are in the faces. **CI run 138** (PlayMode only, 1 h 50 min): 71 of 73 pass, the hair capture skipped (local), the radial
UI test over its 15 min (17 min: UI frames on the runner are minutes each, the 3D tests 1-4 min; why is open): UI tests 30
min. **R4d, what the readers answer to (§16)**: the gate's age reading had real faces framed in black (its crop reaches past
FairFace's photographs) and ours in the studio; framed alike, ours read young at the gate's crop (58+ 31.6, real 49.2)
but their years in the photograph's own frame (39.1, real 38.3): the skin carries the years, the coarse shape and the hair
do not. The sex read is the hair: our women with hair drawn back read as men 75-80 %, with long matted hair 44 % (real
women 37 %). Strands loose round the face were tried and reverted (single hairs did not show; clumps showed as tape): the
drawn-back hair itself renders as a thin striped cap (`hair_strays_r35.jpg`). **CI run 148 green** (the first full Android run with PlayMode tests to pass: APK, 73 tests, UI tests at 30 min each).
**Latest (2026-11-05, owner: "fix everything; do not return until all the realism checks are complete"):** the 20 locked faces (5 under religious dress, 15 under caps, helmets and masks) are open: 19 people, every one through the written gate (`docs/PEOPLE_QA.md`, re-measured with the final measures and the re-measured reference) and the look (front, three-quarter, profile at 250 %). Fire_Female_03's head is a man's face, the same as Military_Male_03's, so it opens no woman. Ten heads take their gear off as loose pieces (crowns, bands, glasses, a visor; one beret with a donor's photographed scalp), their coarse crowns rounded; four welded caps and the five religious faces are carried onto whole Rocketbox heads of their people. Fixed on the way (`docs/PEOPLE_RESEARCH.md` §7 "The locked faces opened", causes 1-13): sunk lips, askew mouths, beards cut short of the ear, a lone sideburn block, pale bands at the temples, cap-rim lines, faceted crowns and a temple crease, carried skin more orange than its photograph, a base's moustache paling carried lips, a white line in a lip slit, gelled hair cards; the gate's lip measures no longer read a moustache or reddish cheek as lip. Jobs: `tools/unity/people/data/opened_v1.json`; sheet: `docs/evidence/unity/p4/research/qa_opened_v1.jpg`. Next: the owner's verdict; the kept people into Unity; the game resumes (P6). Previous: **Latest (2026-11-03, owner round 6: "humans do not have random vertices on the top of the hairline; it should be straight"):** the front of the men's hairline now runs dead level out to where the forehead turns into the temple, and the corner turns on the side of the head (the cut had begun above the outer iris, a kink in the front view); the line's slow wander is cut to 0.2 mm. All eight men re-made (`tools/unity/people/data/black_picks_v6.json`, sheet `docs/evidence/unity/p4/research/qa_black_men_v6.jpg`; `docs/PEOPLE_RESEARCH.md` §7). Next: the owner's verdict; the kept people into Unity; the game resumes (P6). Previous: **Latest (2026-11-03, owner round 5: "the hairline is just two perpendicular lines and it sits too high; look at real humans"):** the men's hairline is now drawn from real hairline anatomy (hairline-design landmarks, Garg; the 5A5P method; Kenyan and African American facial norms): a lower front at a real forehead height (53-57 mm from the glabella, was the photographed 75-92 mm above the eyes), a 45-degree corner cut back into the temple recession, the temporal line down to a forward temporal point about 2 cm behind the brow's tail, the sideburn dropping in front of the ear; hair and skin laid in patches from the head's own hair and forehead (no smearing along the line), the edge following the coils; recession kept moderate on the coarse capped heads (a broad facet shows as a pale sheen). Checked in front, three-quarter and profile views. Method `docs/PEOPLE_RESEARCH.md` §7 "The owner's fifth round"; jobs `tools/unity/people/data/black_picks_v5.json`; sheet `docs/evidence/unity/p4/research/qa_black_men_v5.jpg`. Sent one by one. Next: the owner's verdict; the kept people into Unity; the game resumes (P6). Previous: **Latest (2026-11-03, owner round 4: "eyes weirdly high, pasted on an eyeless face; messy side stubble"; "a semicircle hairline from ear to ear is not how human hair grows"):** the scanned faces are fitted so their own eyes land on the Rocketbox eyes (eye centres as heavy landmarks) and each eye's zone (eye, lids, crease to the brow's lower edge) is one photograph; the hairline is rebuilt from a man's hairline anatomy (a nearly flat front, corners at the temples with an optional M recession, the temple's own line down to the sideburn), worked on a seam-free map round the head, which also clears the temples' sparse stubble. Method `docs/PEOPLE_RESEARCH.md` §7 "The owner's fourth round"; jobs `tools/unity/people/data/black_picks_v4.json`; sheets `docs/evidence/unity/p4/research/qa_black_{men,women}_v4.jpg`, `qa_black_hairline_shape_v4.jpg`. Sent one by one, single versions only. Next: the owner's verdict; the kept people into Unity; the game resumes (P6). Previous: **Latest (2026-11-02, owner round 3: "Black men's hairlines still are messy"; "the creases above his eyes make it obvious this is an artificial head with eyes pasted on"):** judged at the owner's zoom (renders at 250 %): every Black man on a truly buzzed Rocketbox head (Military_Male_01, Military_Male_06 cap off; M1's own face carried across), his line tidied and set at his own height on that head's own photographed scalp (`hairline_tidy.py`), hair shaded matte (`studio_render.py`; the game's skin shader needs the same mask, RB1), and round each eye the base's own fine detail so the lids' folds match the lids (`ffhq_bake_finish.py` FFHQ_ORBIT, brows kept the person's own). Method: `docs/PEOPLE_RESEARCH.md` §7 "The owner's third round". Jobs: `tools/unity/people/data/black_picks_v3.json`. Next: the owner's verdict person by person; then the kept ones into Unity and the game resumes (P6). Previous: **Latest (2026-11-02, owner round 2 on the Black picks: "uneven skin tone plagues all your new Black people; men need hairline adjustments (height, tidying, no face/hair seams); M8 and M11 leathery and grafted on like a mask; finish the men in hats"):** all nine new Black people re-made and the two locked Black men opened (method `docs/PEOPLE_RESEARCH.md` §7 "The owner's second round"): broad skin colour from each Rocketbox base's own photograph scaled to the face, fine detail kept (`ffhq_bake_finish.py` `FFHQ_LF_BASE`), the surrounding skin in the same transform (no temple band); men's scalps and hairlines from a buzzed Rocketbox head's photograph and normal map, each man's line at its own height (`scalp_photo.py`); Military_Male_06's cap off (`rocketbox_gear_off.py` loose_crown); Male_Adult_18's face, whose head ends at his hood, carried onto a whole Rocketbox head (`rb_face_source.py` + `ava_internalise.py` AVA_FRAMED). Jobs: `tools/unity/people/data/black_picks_v2.json`. Being sent to the owner one by one. Next: the owner's verdict on each; the same scalp and face-carrying methods then open the other 24 locked faces (PEOPLE_PLAN step 5) and give every man his own hairline; the game build resumes (P6). Previous: **Latest (2026-11-02, owner: "show me all base faces in game with a clear plan to make every character a distinct person; hair and facial hair a key part"):** the plan is `docs/PEOPLE_PLAN.md` (proposed, awaiting the owner's decisions listed at its end); the catalogue of every distinct base face, usable first and locked ones last, is `docs/evidence/unity/p4/research/base_faces_{women,men}.jpg` (`tools/unity/people/qa_base_catalogue.py`): 59 usable Rocketbox faces, 11 new Black people pending the owner, 26 locked under hats or religious dress. Next: the owner's verdicts, then the plan's steps as a side track (bald caps, hairstyles v1 with the first five shown, facial hair overlays, locked faces opened, ageing, gap scans, cast into Unity) while the game build resumes with P6. Previous: **Latest (2026-11-02, the owner's picks from the Black shortlist, built):** eleven people (sheet `docs/evidence/unity/p4/research/qa_black_picks_v1.jpg`, jobs `tools/unity/people/data/black_picks_v1.json`, method `docs/PEOPLE_RESEARCH.md` §7 "The owner's picks, built"): W2 and W4 re-baked with Business_Female_01's hair, hairline and lips; seven Ava-256 scans (W5-W7, M6, M8, M10, M11) internalised onto Rocketbox heads by `tools/unity/people/ava/ava_internalise.py`; M1 and M2 with fuller lips and sharper faces. Sent to the owner one by one for the verdict. Next: the owner's verdict on each; then the kept ones into Unity with the rest of the people, and the game resumes (P6). Previous: **Course correction proposed (2026-11-02, owner: "reflect on what you are doing so badly that faces have stalled the build for days"; awaiting the owner's yes):** since 10-30 about 125 commits went to people and none to gameplay; P6 (systems and combat) and P7 (Chapter One on the phone) have not moved. Cause: faces were treated as a research problem (about ten pipelines in five days, each invented from scratch, each judged by the owner after it failed), on the critical path, without a locked visual target, a timebox or a check at the game's own camera distance. Proposed, in line with how studios run character art: (1) people frozen at Rocketbox as shipped, all 83 adult faces, varied only by what is already Rocketbox's (its hair, clothes, accessories), named Black characters given the library's Black faces first; (2) P6 and P7 resume now with those people; (3) faces become a parallel art track with one target image signed off by the owner, one candidate at a time, at most a day each, judged in the isometric view and the dialogue close-up before the owner sees it; (4) the one decision that would end the shortage of faces is the owner's: a free account for an industry face library (MetaHuman or a scan store), or accept Rocketbox's range for v1 and revisit after Chapter One. Previous: **Latest (2026-11-02, owner: "the men are all the same guy, the women the same woman, the hair bizarre; find more real Black assets; restore the best Black faces from this project's history beside Rocketbox's and the new external ones; Black people only"):** sheets `docs/evidence/unity/p4/research/qa_black_sources_{women,men}.jpg` (`tools/unity/people/qa_black_sources.py`): Rocketbox as shipped (1 woman's face, 2 men's), the best earlier drafts chosen by eye (four photographed-face bakes, three darkened Rocketbox men incl. two older, three variations), VALID's six, and the new external source, **Meta's Ava-256** (CC BY-NC 4.0, public, no account: real people captured in 3D; 20 dark-skinned people fetched by byte range, 7 Black women and 9 Black men kept; `tools/unity/people/ava/`). Also searched and ruled out: Unity SyntheticHumans (tinted grey skins), Multiface (no Black subjects), deep3dstudio and Digital Reality Lab scans (login or e-mail). Findings: `docs/PEOPLE_RESEARCH.md` §7. Next: the owner's choice of sources; if Ava-256, each chosen capture is carried onto a rigged Rocketbox head (its eyes, teeth, body, hair) with the capture's own shape and texture, one person first for the owner's verdict; the hair grafts stay withdrawn. Previous: **Latest (2026-11-01, owner: "show me all Black people models; review them against photos of real Black people AND against other races' Rocketbox models"):** the 20 variations reviewed (`tools/unity/people/qa_review.py`; sheets `docs/evidence/unity/p4/research/qa_variations_black_v1.jpg`, `qa_west_african_vs_real.jpg`, `qa_west_african_vs_rocketbox.jpg`, `qa_black_hair_grafts_fail.jpg`; findings `docs/PEOPLE_RESEARCH.md` §7). Photorealism and coherence with Rocketbox hold (the textures are Rocketbox's own; proportions fall outside real people as often as Rocketbox's own). Men pass. Women pass one by one but are all one woman (the library's only Black woman's face; 1.7 against 4.0 real standard deviations apart; all her light skin); the female-side lip and chin bias pushes her past real ranges and is to come off for her; women's hair grafts fail and are withdrawn. Next: the owner's choice for Black women (accept few, stretch her further and judge by eye, or another source); then the same review for every people. Previous: **Latest (2026-11-01, owner, binding: the real-face bakes are rejected, "photo 3 [Business_Female_01 as shipped] is the only human looking model; make variations off the Rocketbox / photo 3 base; do not make your own assets from scratch; leave other races alone"):** the FFHQ-UV track is stopped (its tools stay as a record; verdict and why in `docs/PEOPLE_RESEARCH.md` §7, rule in `CLAUDE.md` §2). People are now variations off Rocketbox's own bases of their people with the bases' photographed textures kept: `tools/unity/people/rb_variations.py` plans them (own slider draw at half reach, female side for women; every other person a 0.3-0.55 share of one VALID person's proportions; a small tone shift on the base's own photograph, `retone.py` tone 'own', hair and irises untouched; hair own, cropped, rarely a small afro), `harmonise_batch.py run` builds them, `qa_sheets.variations` lays them beside the base. First sheet: `docs/evidence/unity/p4/research/qa_variations_black_v1.jpg` (10 women off Business_Female_01, 10 men off Male_Adult_12 / Military_Male_01). Next: (1) the owner's verdict on the sheet (which of the three variation sources hold up: sliders alone, a VALID share, the tone shift); (2) if they hold, the same for every people from its own bases, and the distinctness gate; (3) afro-textured styles to Rocketbox's standard (rare); (4) the people into Unity, and the build (P6/P7) resumes. Previous: **Latest (2026-11-01, owner: "your Black people look horrible; find real-looking assets; represent real human faces"):** the faces now come from photographs of real people: FFHQ-UV (MIT; 54,165 real-photo face textures on the HiFi3D++ head, fetched by byte range from its 1 GB archives with little disk, scanned by skin tone, the Black faces chosen by eye: 36 adults so far) baked into each Rocketbox head's own texture through a landmark fit of the carrier head (`ffhq_bake.py`, `ffhq_bake_finish.py`, `ffhq_plan.py`, `ffhq_tools/`), harmonised to Rocketbox's colour and shading, the scalp above the photograph's hairline painted as cropped hair, hair grafted true to the people. First sheet: `docs/evidence/unity/p4/research/qa_real_black_women_v1.jpg` (23 Black women, each a different real face); the men are being made again without bearded bases, then 41 more people (79 Black faces chosen so far). Method and pitfalls: `docs/PEOPLE_RESEARCH.md` §7 "Real faces". Next: (1) QA the 36 by eye beside their photographs, fix what fails; (2) the same for every other people (scan more archives: FFHQ has few Black faces, 36 in 3,000, but many of every other kind); (3) afro-textured hairstyles to Rocketbox's standard (the one afro shows a hard front edge at full volume); (4) the real-faced people into Unity. Previous: **Latest (2026-11-01, owner: "blend etc to create variation; hair consistent with race; ditch all the Islamic clothing; search harder for more models"):** searched (no account-free library like Rocketbox exists beyond VALID; details and sources in `docs/PEOPLE_RESEARCH.md` §7); VALID's 35 people usable one by one as blend targets (`harmonise.py` spec `V.Black_F_2`); no religious dress on any base (5 people out until a scalp graft); hair true to ancestry made binding (CLAUDE.md §2) and built: `hair_graft.py` rebuilds a Rocketbox scalp (hair told from skin by texture, skull sized from visible skin) and fits a donor's hairstyle (volume adjustable), `scalp_paint.py` repaints the scalp, the batch has a hair step; first sheet `docs/evidence/unity/p4/research/qa_black_hair_v1.jpg` (20 Black people, no European hairstyles left). Next: (1) hairline feathering (square patches at some hairlines), the afro's front band; (2) afro-textured styles to Rocketbox's standard (braids, locs, twists, cornrows) so Black people do not share one afro; (3) the variation pipeline: many distinct people per base (VALID-person blends, hair swaps across the library, full slider draws, skin detail, age) with a distinctness gate (two people from one base must differ as two real faces of that group do); (4) the scalp graft for the five bases in religious dress and the 12 long-haired women. Previous: **Latest (2026-11-01, owner: "you can't make Latin Americans a variant of Black; use more from Rocketbox/VALID; show me much more so I can QA how your edits affect other demographics"):** Latin Americans now come from CANDELA's measured per-country mixtures on Latin and Mediterranean bases; the whole library rendered as it ships, 60 harmonised people across seven peoples beside the faces they come from, and the calibrated sliders on more people, all as QA sheets (`docs/evidence/unity/p4/research/qa_*.jpg`). Found and fixed on the way (details in `docs/PEOPLE_RESEARCH.md` §7): Rocketbox dresses some faces more than once (48 people share 21 faces: 83 distinct adult faces; `rocketbox_identities.py`, a face is one base); bases are given out own people first (`harmonise_batch.plan`); helmets and loose goggles come off (`rocketbox_gear_off.py`: two more usable faces, one a Black man); irises found by the shared eye-texture layout and made dark brown; lids and orbits held and retoned as skin (no staring, no eyeliner); grey hair only from 55, and blonde bases only for light-haired peoples (`rocketbox_hair.py`). Open, for the owner's QA: a face serving two related peoples gives two people who look like one (to change: one people per face); Black people made from European faces take VALID's wider nose but not fuller lips (VALID's own Black avatars have thin lips) and keep straight European hair, so they read as darker Europeans or mixed; the library has one usable Black woman's face, two Black men's, one Mediterranean woman's, no South Asian, no Pacific Islander woman. Next: (1) the owner's verdict on the sheets; (2) lips from Rocketbox's own group differences as a bias on each person's slider draw; (3) hair cards moved from the library's own Black, Asian and Latin people onto new heads; (4) the harmonised people into Unity. Previous: **(owner: "harmonise across the two: fill archetype gaps and increase diversity across and within groups, keeping Rocketbox's house style"):** VALID's group differences (exact means on its shared mesh, `valid_groups.py`) carried onto real Rocketbox heads (`harmonise.py`: landmarks + near-interpolating warp + closest-point binding, face only, eyeballs untouched, lids held, into the mesh and every sculptor key) and skin/lips/hair/irises retoned to Core's measured peoples on Rocketbox's own texture scale (`retone.py`, `data/rocketbox_cheeks.json`). First set of nine: `docs/evidence/unity/p4/research/harmonised_v1.jpg` (method and findings in `docs/PEOPLE_RESEARCH.md` §7). Next: (1) choose each new person's base as the Rocketbox head nearest the target (group and skin; never lighten a dark texture by more than a third), dim the eyes' whites with dark skin; (2) RB1: the whole library's textures (only four people have them in the repo) so every base is available; (3) the new people into Unity (FBX + textures under ThirdParty/Rocketbox/Derived, probe renders); (4) fix the nose-wing detection that reads the cheek's edge on some heads (Female_Adult_07's nose width is recorded as 50 mm, which also skews its nose-width limits). Previous: **(owner: "use VALID, compare consistency first"):** VALID's 35 validated faces measured exactly as Rocketbox's and rendered in one studio beside Rocketbox's four (`tools/unity/people/valid_compare.py`, `studio_render.py`; `data/valid_compare.json`; evidence `valid_vs_rocketbox.jpg`, `valid_all.jpg`; findings in `docs/PEOPLE_RESEARCH.md` §7). Verdict: proportions mostly compatible, but VALID's faces are smooth averaged game avatars (half the face texture detail, solid-shell hair, all young; same-group faces differ by 0.26-0.63 of real people's spread against Rocketbox's ~1.0; weak face-width dimorphism): not consistent enough to stand beside Rocketbox as people. Proposed (awaiting the owner): VALID's group shapes only, carried onto Rocketbox heads as an ancestry direction, spread by published real variation. VALID files: `/home/user/xrtlab/...valid` (git objects; 35 casual FBX extracted to the scratchpad `valid/fbx`). Previous: **(owner: "B, but be sure and evidence based"; "do we have enough as a base for every ancestry/sex/age?"):** feature ranges widened to real adults' spreads where the library is narrower, only where a published measurement has our landmarks and only as far as both readings of it agree (`tools/unity/people/data/published_face_norms.json`: 3D Facial Norms via FaceBase, Arnett 1999; rule and results in `docs/PEOPLE_RESEARCH.md` §7; rendered `docs/evidence/unity/p4/research/rocketbox_limits_widened.jpg`; Core data regenerated, `RocketboxSculptTests` green). Coverage: the library does NOT cover the game's people (`data/rocketbox_ancestry.json`, by eye: 64 of 111 north European, no South Asian, East African or Indigenous American, one woman past 50, no children; 37 of 54 ancestry x sex x age groups empty). Next (after the owner's answer): (1) VALID (MIT, 42 validated faces in 7 groups) rendered beside Rocketbox to judge whether it meets the bar; (2) new faces by blending real faces of the same group in the registered layout; (3) ageing from the library's older men and published ageing data. Disk: ~270 MB free; `/home/user/xrtlab/validated-avatar-library-for-inclusion-and-diversity---valid` (1.2 GB, VALID's files fetched by accident while listing it; the safety check stopped its deletion) is for the owner to delete or keep as the VALID source. Previous: **(owner: "each major feature should be distinctly calibrated"): the sculptor's sliders on Rocketbox heads are calibrated feature by feature, in millimetres, on the library's own meshes** (`docs/PEOPLE_RESEARCH.md` §7, "Each major feature calibrated on its own"). `rocketbox_surface.py` exports each head's exact triangles and face bones in its eyes' frame; `rocketbox_features.py` finds the profile's turning points and the widths by cutting the mesh, measures 24 features on 110 heads (spread per sex) and what one unit of each of 20 sliders does to them (on the four sculpted heads, which agree), and writes each face's limits (`tools/unity/people/data/rocketbox_features.json`). The transfer (`rocketbox_sculpt.py`) now pins 28 measured landmarks (before, on the men the chin's shapes moved the throat). Core: `RocketboxSculpt` (limits per head and slider; `Clamp` holds sliders sharing a feature jointly) from generated `RocketboxSculptData.cs` (`rocketbox_gen_core.py`), `RocketboxSculptTests` green (Core 218/222: the four failures are the old calibration-era FacesTests, unchanged). Rendered at every limit: `docs/evidence/unity/p4/research/rocketbox_limits_*.jpg`. Finding for the owner: the library varies little in some features (a woman's chin length 39-44 mm across the middle 90 %, against 21 mm per unit of chin-height), so those sliders keep only a tenth to a third of a unit. Next: (1) the owner's verdict on the sheets (and whether to widen features the library barely varies to published real-world spreads); (2) the remaining sliders measured the same way (head outline, ears, neck, lids, nose tip and bridge, mouth corners); (3) the sculpt probe's blue hair patches (the sculpt FBX's hair material); (4) ageing from the library (form, tone, greying); (5) RB1 the library imported and FaceSculpt on Rocketbox renderers through `RocketboxSculpt.Clamp`. Previous: **the sliders' reach and the years come from the Rocketbox library itself** (`docs/PEOPLE_RESEARCH.md` §7 end): 110 heads registered to one layout (`rocketbox_register.py`), each face in slider units (`rocketbox_calibrate.py` -> `tools/unity/people/data/rocketbox_calibration.json`: per sex each slider's reach, each face's own place, each slider's change per year), the skin's years from the textures resampled into one layout (`rocketbox_skin_years.py`: older faces carry more fine texture and forehead lines; men's beards confound the jaw, to be masked). Next: (a) the age overlay baked into each face's own texture layout and the years' slider slopes applied, rendered 35 against 65 for the owner; (b) Core data from the calibration (slider ranges per face, the years) and FaceSculpt on Rocketbox renderers; (c) RB1, the library imported (disk: keep textures as rocketbox_textures.py writes them). Earlier note: **Next action (owner, 2026-10-31, overrides everything below): people from Microsoft Rocketbox (MIT, 115 photographed people), with substantial but realistic customisation on top** (`docs/PEOPLE_RESEARCH.md` §7; tasks RB1-RB4). Done: four avatars in `unity/Assets/ThirdParty/Rocketbox` (scoped importer `RocketboxImportPostprocessor`, textures re-encoded), rendered by `PeopleGateTests.RocketboxProbe`; RB2 prototype: our sculptor's 139 face shapes carried onto each head by `tools/unity/people/rocketbox_sculpt.py` (Blender; landmarks + thin-plate warp + binding), `<name>_sculpt.fbx`, rendered at full reach on all four (`docs/evidence/unity/p4/research/rocketbox_sculpt_4.jpg`). Next, in order: (1) the hair's blue fringes (pad the opacity texture's colour into its transparent texels) and the blue cast on dark lips; (2) natural ranges for the shapes on these heads (the jaw and the long face go too far at full reach, the chin's skin stretches); (3) RB1: the whole adult library (disk: about 0.6 GB free; textures as `RocketboxProbe` expects, 3.4 MB an avatar; the clone `/home/user/microsoft/microsoft-rocketbox` holds 0.26 GB the safety check will not let a session delete); (4) FaceSculpt and LookView on Rocketbox renderers, then RB3 (skin tone, ageing from their wrinkle maps, beards, scars, build) and RB4 (lore-bound clothes). The MakeHuman people (O1-O7) are superseded; four Core checks written for the calibration still fail (commit 754b7c6) and are to be rewritten or retired with the move. Older note: **Next action (owner, 2026-10-31, overrides the plan below):** the people overhaul, `docs/PEOPLE_REALISM.md` §17: features as coherent natural bundles, structure solved to real measures, judged by eye beside real photographs first (the gate only guards). Steps O1-O7. O1-O3 are in Core (§17.1: natural ranges, features from calibrated archetypes, the bases corrected to real people, the head's allometry; Core 218/218, commit 5aff030); now: round 40 rendered with them and judged by eye on boards beside real photographs (`$S/gate_round.sh`, then `board.py`), anything that reads non-human fixed at its source, then O4 (skin, lips, eyes, resting face). Round 39's hair work is parked on branch `wip/people-round39-hair` (its atlas compositing fix to be ported in O5). **Next action:** keep CI green (UI
tests 30 min); hair's pale flecks fixed (the near-white sheen band out, §16 round 37); **tied hair by another technique** (a layer under cards reads as a cap whatever its numbers, §16 round 36):
a bake-off on close-ups between tied styles made from a real groom's strands (combed back to a knot or plait as the loose
styles are) and free hair-card assets (licence fit, mobile cost), then `apparent.py` by hair; then the coarse years (soft
tissue's descent, §16 round 38: the years at a speaking distance are in the face's form, not its lines, hair or
surroundings: blend shapes for hollowing cheeks and temples, deepening folds, hooding lids, sagging jowls and neck, from
measured ageing of real faces' 3D form; research a licence-fit source first: FLAME and the Basel Face Model are
non-commercial research only, so authored ourselves). **The soft-tissue shape (`face-years`, §16 round 39) is in**: authored in `face_years.py`, a shape key on both sculpt bases (at most 4.3 mm at seventy-five; at twice that a caricature on a raking light), driven by Core `body-faceage` from the years shown; responses measured and refitted; Core 218 pass. It adds about 2.5 years at 65 at the gate's crop (women 30.2, men 38.3; real 47.5). 2D probes: the face's forms shaded harder add 7.5 years to ours and 2.8 to real faces, and the studio's light is near real photographs' (coarse form shading 0.24-0.25 against 0.27-0.28): the gap is mostly the face's form. Owed for the coarse years: the eyes' ageing (hooding, the lids' aperture), the midface's descent at a larger scale, the studio fitted to the photographs' spread of light. **Tied hair from the groom (round 39, in progress)**: `groom.combed` combs the Loose groom's real roots over the skull to the gather point with a stacked volume (`gen_bun_groom`, `gen_braid_groom`; not yet in `generators()`); preview in Blender (`$scratchpad/tied/gen.py`, `render.py`) before it replaces the drawn-back styles. Then the beards' and white hair's shading (a bright fringe, a cap: shade between strands, no paper white),
then the 30-45s' years (what reads 23 at 37: the face's fullness, the eyes, the brows' thinning), each measured with
`apparent.py` and judged on the boards. Then, as below:
R4 and the sexes' cues together, measured on the population with `apparent.py` and judged on the boards:
what ages a face beyond its outline (skin, eyelids, the jaw's and neck's soft tissue, thinning hair) and what people read
sex by beyond proportions (hair round the face, brows' and lashes' darkness, lip colour, skin, the cheeks' soft tissue);
then no shared real face within a place; then the studio's post-processing, beards from real grooms and R6. Each ends with the gate and the boards. Refit after any shape or render change with every round in `$scratchpad/gate_iter/*` as `--extra` (2D: only
rounds rendered as now, from round 10). Loop: `PeopleGateTests.MeasureThePeople` -> `faces2d.py` -> `gate.py`
-> `board.py`; after shape changes `response.py`/`response2d.py` -> `gen_core.py`. Parked until the gate is
green: travellers on the roads (git stash "wip: travellers on the roads"; `WayPath`, `Extras.FirstName/BarksOf`), the
new opening (owner note D), P6 step 4 (combat). (Superseded record of P4.15c's plan:
the patch is drafted (pre-integrated scattering from `tools/unity/people/skin_lut.py`, pores from
`tools/unity/people/skin_detail.py`, a second sharper specular lobe, a faint Kajiya-Kay band on hair); copy the lookup
and pore textures to `Assets/SecondFace/Shaders/Skin/`, apply, rebuild the wardrobes, render before and after.)
**Next action (superseded by the note above; kept for the record):** P4.14 step 5 polish and step 6: dye as a colour, not a tint (the cloth shader colourises by
luminance when dyed, so a blue dye reads blue, not khaki-blue); retire the boxy tactical vests and the cyborg suit (the
generated harness vest and base layer take their place); the duster's front cut cleaned of its hanging strips; hide
lists for every tight garment from its nearest body vertices (the buttock through the cargo pants); straps, zips,
pockets, plates drawn into the generated pieces' bakes; then the graphics pass (skin, hair, cloth, lighting rig, post)
and the sheet again. Then travellers on the roads (P4.13 5b). Then Then
P7's first step, the new opening, in the content. Then P6 step 4, combat. P6.3 left for later: shade outdoors by a
shadow ray (with the places' colliders, P6.4), noise by the ground, sight cones shown while sneaking, a crouched idle,
the steal verb on people. P6.2 left for later: the townsfolk sitting at their seats and sleeping in their beds (seats
and beds with owners), crowds yielding to the walker, doors that open for whoever walks through, the cast loaded per
region (Addressables), people on the roads. P6.1 left for later: doors that lock (with the door models), a share of a
stack by a long press, the search of the fallen (with combat). Blender and the MakeHuman assets are in the session
scratchpad, `blender/` and `mhc/`; if a fresh session lacks them, see `tools/unity/people/`. **`play-people` is released**
(2026-10-29, commit a62d94d: the natural motion, the generated hair, the faces;
https://github.com/jyp107991/second-face/releases/tag/play-people, `SecondFace.apk`, 338 MB development build).
Step 24 (the owner's measurement) waits on the screenshot (record it in PORT.md §5, then fix until Mid ≥ 30 fps).
Later playable builds: run the Android workflow by hand with `release: play-<name>` (its release job waits for that
run's tests and APK, then makes the tag and the release page; this session's git proxy refuses tag pushes; release
runs have their own concurrency group, so a push does not cancel them). P4 follow-ups, folded into later steps: NPC
outfits merged into one renderer (crowd cost), body sliders (with the sculptor, P5.3i), the cloth shader for the
cast (the player's garments have it, P4.10: layers, grime, wear); garment models import as people (Humanoid) and log "Invalid Avatar Rig Configuration" (harmless: the wardrobe
rebinds their bones by name; import them without an avatar); per-person walk variety (two captured walks). P5 (camera,
touch and UI) is under way, the road to `play-ch1`.
- [x] P0 Foundation (APK built by CI, run 5): decision recorded (CLAUDE.md, UPGRADE.md, PORT.md); .NET SDK in the session; content export
      tool (`npm run export`); `unity/` project (6000.3.27f1, URP mobile settings from Unity's own template,
      landscape only, immersive, IL2CPP arm64, Vulkan+GLES3); `Core` (pure C#: Rng matching the web sequence,
      ContentDb over the exported JSON), `Game` (Bootstrap: full screen, loads content, title card), `Editor`
      (ProjectSetup: creates the Boot scene, URP asset and player settings in code on load); `core/` .NET build
      + NUnit tests green locally; `core/Game.Check.csproj` compiles the Game assembly against the editor's
      UnityEngine DLLs (extracted from the Unity Linux archive into the session scratch space);
      `core/Editor.Check.csproj` does the same for the Editor assembly (URP types stubbed in `core/stubs/`).
      Owner did: workflows copied into `.github/workflows/`, licence secrets added. CI: Core green; Android
      run 1 stopped at the licence (expected), run 2 reached Unity's compiler (three fixes), run 3 failed on
      one missing `using UnityEditor.Build` in ProjectSetup (fixed, now caught locally by the Editor check); run 4
      got through compilation and failed on "Cannot build untitled scene": in batch mode `EditorApplication.delayCall`
      never fires before `-executeMethod`, so ProjectSetup's scene creation never ran. Fixed by committing the Boot
      scene as an asset (`Assets/SecondFace/Scenes/Boot.unity`, adapted from Unity's URP template: iso ortho camera,
      sun, the Bootstrap object), listing it in `EditorBuildSettings.asset`, committing `.meta` files for every asset
      (stable GUIDs), a `BuildGuard` pre-build check, and a malformed `applicationIdentifier` block in
      ProjectSettings repaired. **Run 5 (e775f3c) built the first APK**: artifact `SecondFace-Android-APK` on the
      Android workflow run (GitHub → Actions → Android → the run → Artifacts); sideload `SecondFace.apk` on the phone
      (allow installs from the browser/file manager). It shows the title card with the loaded content counts, full
      screen, landscape. P0 closes when the owner has it running.
- [~] P1 Core (pure C#) with ported tests. Done: P1.1 stats — `Core/Stats/{Rules,Sheet,Chrome}.cs`, the rules/
      chrome content model, `Content/Registry.cs` (typed registries from the JSON, strict-deserialisation check);
      the web stats, creation and chrome suites ported (18 tests green with `dotnet test core/...`).
      Also done: P1.2 items/inventory/barter/schedules; P1.3 game state, Cond/Effect logic over JSON, news and
      standing, leads, world events, factions, letters; P1.4 dialogue runner + checks + quest engine (every
      authored conversation opens on a fresh game: 347 trees, 54 quests, strict deserialisation); P1.5 world
      travel (moving camps, timetables, Dijkstra trips, discoveries) and saves (slots, atomic file backend,
      migrations v1). 54 tests green locally (NUnit pinned near Unity's 3.5 so API gaps show here first).
      CI: Core green; the first licensed Android build reached Unity's compiler and failed on three things now
      fixed (Input System 1.20.1 for Unity 6.3, the test assembly's Newtonsoft reference, NUnit `Is.AnyOf`/
      `ContainKey` not in Unity's NUnit). P1.6 combat rules (`Core/Combat/Rules.cs`: hit/crit chances,
      attack resolution, armour, turn order, morale, kill XP) and P1.7 roads and hunting (`Core/World/Roads.cs`:
      encounter eligibility and rolls, discoveries on a leg, hunts, trap yields) with their tests: 66 green.
      P1.8 the map model (`Content/Model/MapsModel.cs`, every authored map deserialises strictly) and the tile grid
      (`Core/Scene/Grid.cs`: walkable/opaque/cover from legend and props, rim stripping, A* with corner rules, line
      of sight); P1.9 the NPC model, outfits (`Core/Npc/Outfits.cs`: the role/faction dresser with the web game's
      exact random sequence), party helpers and NPC sheet/pack building (`Core/Npc/{Party,Outfits}.cs`): 86 tests
      green, every one of the 268 people builds a sheet and pack. Items' worn visuals are typed (`WearVisual`).
      The wardrobe and appearance-generator ports are paused: they describe the web figure, and the people
      pipeline is chosen in P2. **P1 is the narrative core and is closed**, except for rule changes the redesign
      asks for later.
- [ ] The remaining Unity phases are numbered and specified in `docs/BUILD_PLAN_V1.md` §5 (P2 bake-off closing, then
      P3 world, P4 people, P5 camera/touch/UI, P6 systems and combat, P7 Chapter One on the phone, P8 Act 1 and the
      megacity, P9 names/conversation/characters (U6–U8), P10 Act 2 completed (B3.11–B5), P11 Act 3 and the endings
      (B6), P12 systemic depth (B7), P13 release hardening (B8) = v1). **Owner 2026-10-28: v1 is the complete game**,
      so the Phase B slices below are built in Unity as P10–P13 (content still written in `src/content/`, exported).
      An older numbering here (P2 World … P5 Gameplay) is superseded.

## 3. PHASE B — build the complete game to a playable v1 (vertical slices)
Each slice ends playable and polished before the next starts. Definition of v1 done: creation → every
ending without dev tools; ~60+ h; validate + per-quest route tests green; saves migrate; perf budget on a
mid-range Android phone; deployed to Pages.
- [~] B1 **Chapter One slice** (B1.1 DONE: `maps/cistern9` + `maps/c9_mouth` from `tools/maps/gen_ch1.py`, MOTHER
      terminal/Archive door/hatch/body as prop dialogues (`MapDef.talk`), tile `triggers`, conditional exits and
      placements, `hostileIf`, dialogue events `fight`/`map`, new game starts in the Cistern with q_ch1_door;
      smoke `tools/qa/c9.cjs`. B1.2 DONE: `maps/shale` from `tools/maps/gen_shale.py`, 16 NPCs (`npcs/shale.ts`) with
      schedules/barks/merchants, first conversations + services (`dialogue/shale.ts`: room via `d_sh_room` → camp,
      Dust at the bar, healer event `heal`), 3 letters, Shale leads/conclusions. B1.3 DONE: `q_ch1_shale` (5 routes,
      tests). B1.6a DONE: field map `ui/worldmap.ts` (known places = visited + `loc_<id>` knowledge; trip planner;
      `Game.travelTo` passes time, runs timers/events, arrives at `from_<origin>` spawn; HUD ⌖ / key M; smoke
      `tools/qa/travel.cjs`). B1.4 DONE: `maps/overpass` (`tools/maps/gen_overpass.py`), 13 Rust Dogs (`npcs/rustdogs.ts`,
      camp-wide `hostileIf`), gate trigger conversation, `q_ch1_map` with 8 routes (buy/rifle/wager with a Dust prize/
      fear/terms/Wren steals/lift at night/Vasha's coup/exodus), `q_sh_prisoner` (Teo: pay/terms/pick/fight; comes home to
      the bar), Wren joins as companion; tests. B1.5 DONE: scheduled events `tribute_day`/`tribute_settled` (day 5; default
      outcome if absent), the party placed in Shale by condition, `d_tribute` (terms accepted / talk down / truck cut at the
      overpass / pay / sheriff pays / fight with the militia as `ally` units), Ada's terms + exodus decisions; tests;
      smoke `tools/qa/tribute.cjs`. B1.6b DONE: `q_ch1_name` — the map is read from the pack (`ItemDef.read` → notebook
      Read button opens a tree dialogue), four ways into the cipher (Science with cribs / origin / a key bought from
      Pike / Hollis), a 30-day timer the Act 1 slice resolves, HUD title card (`title` event) closes Chapter One;
      tests. B1.7 DONE: `tools/qa/ch1.cjs` plays the whole chapter through the real UI (clinic → Elder → door → mouth →
      field map → Shale → sheriff → overpass gate → Kessler paid route → Wren → Pike's key → Read from the pack → title
      card → Tribute Day paid → save/load round trip; ALL PASS, 0 page errors). Fixes from it: Escape leaves a
      conversation (first exit option), `MapDef.interior` (no setting out from inside the Cistern), map/notebook refuse
      to open over a conversation, chapter card waits for the conversation to close and sits on a dark band, audio
      ignores non-finite gain/pan. B1.8 DONE (owner request): equipment is visual — every item has an ink-sketch icon
      (`ui/icons.ts`, recipes inferred from held/wear/icon; validator requires weapons `held` and armour `wear`), worn
      armour and the active weapon change the body (`inventory/wardrobe.ts` builds the outfit from inventory + chrome;
      `Game.refreshPlayerLook` rebuilds the world figure when the wardrobe key changes; NPCs get the same at spawn),
      held weapons are procedural meshes in a closed fist (`assets/human/weapons.ts`), new gear kinds (hard hat,
      scrap plates, chrome: eye/neural/forearms/legs/spine/skin) sit on the measured body (`HumanFigure.metrics`), a
      live draggable figure sits beside the Pack and Self tabs (`render/figureView.ts`, own renderer), the Self tab
      lists chrome by slot; smoke `tools/qa/wardrobe.cjs`. NEXT: B2 Act 1 (below).)
- [~] B2 **Act 1** (B2.1 DONE: Tollhouse 9 — toll-fort map `tools/maps/gen_tollhouse.py`, 11 Tollmen (`npcs/tollhouse.ts`),
      `q_a1_tollhouse` with six ways through the wall (pay / courier contract with a nine-day timer / forged pass from Teo or
      Perpetua / the chain-link at night / the gate terminal / Vasha's raid with Dogs placed as allies), `q_a1_ledger` (the
      ledger page → Ada or Pike), the outriders' confession, the debtor's cage, the caravan master; Act 1 starts when the
      first name is read (title card on a timer); `MapDef` exits take `if`; smoke `tools/qa/tollhouse.cjs`; tests
      `tests/a1.test.ts`. B2.2 DONE: Signal Hill — hill map `tools/maps/gen_signalhill.py` (track, terraces, a gully
      round the camp, the station, the mast), the Hollow (3), `q_a1_signal` (pay / board / speech / Wren / gully / fight;
      the relay's log, an identity choice, a grid-link route for `ch_neural_link`; `RouteKind` gains `chrome`),
      `q_a1_broadcast` (silence or amplify the voice that reads the second name; news reaches the overpass), the
      stranger's cot, the mast view discovers two places; smoke `tools/qa/signalhill.cjs`; tests. B2.3 DONE: the month —
      `q_a1_jonah` resolves on day thirty through the quest engine (three authored ways, each blocked by changing its
      conditions via Jonah/Dov/Issa/Nell/the Mender; the first unblocked one fires; all blocked = the first broken
      forecast; title cards; Ada and Jonah react after), the thirty-day timer now lives on the quest stage every decode
      route reaches, `q_sh_drills` (three days, pairs on the street), Ilya Strand (`npc_sh_17`, `dialogue/a1_shale.ts`:
      shame him sober, outshoot him, or talk him east; third companion), companions survive placement syncs, clothing
      sets replace covered layers; smoke `tools/qa/month.cjs`; tests. B2.4 DONE: Dry Wells — pump-station map
      `tools/maps/gen_drywells.py` (the track in, three dry wells, the water tower, scrap shacks, the pump hall with its
      bypass valve, a locked control room), the family in the shacks (`npcs/drywells.ts`, 5 + one guild engineer who
      appears after one outcome), `dialogue/drywells.ts` (13 trees: the rifle on the approach with six ways past, the
      matriarch and her key, the door, the console, the pressure panel, the valve, the diary), `q_a1_drywells` = the Act 1
      finale (restore by science or by the pump man's credential / break the governor / sell to Pike / leave it; each
      outcome changes Shale's pumps, Ada, news, rep, and who will walk you east; end card), `q_dw_ghosts` (Ada's yes or
      no, the road, or leave them), the Pump Hand origin's thread pays off at the console, `PassiveDef` takes `if`;
      smoke `tools/qa/drywells.cjs`; tests. **No day limits (owner)**: the month resolves when the finale does (no
      thirty-day timer), the courier packet has no clock, drills put pairs on the street at once, Tribute Day waits for
      the player (`WorldEventDef.at: { hour, where }`), all day-count wording rewritten. B2.5a DONE: the road —
      road encounters (`engine/world/roads.ts`, `content/world/encounters.ts`: ten for the Sallow, four passing things and
      six that stop the trip on a roadside map `tools/maps/gen_wilds.py` → `wild_track`/`wild_rough`, the cast in
      `npcs/wilds.ts`, the talks in `dialogue/wilds.ts`; `Game.travelTo` rolls each leg, `world.trip` holds the rest of
      the trip and the roadside map's exit continues it; `game.forceEncounter` for smokes), discoveries on foot (hidden
      landmarks near a leg found by Survival, DC by distance), camp hunting and trap lines (`engine/world/hunting.ts`,
      `MapDef.hunting`, items `c_meat`/`j_hide`), the windpump graveyard map `tools/maps/gen_windpumps.py` with its
      scavenger and valve house (`npcs/landmarks.ts`, `dialogue/landmarks.ts`); smoke `tools/qa/wilds.cjs`; tests
      `tests/roads.test.ts`, `tests/wilds.test.ts`. B2.5b+c DONE: the salt-pan wreck (`tools/maps/gen_saltpan.py`: the truck,
      the locked cab, the ring, the dormant machine as a new prop kind `hound_dormant`; `dialogue/saltpan.ts`; `q_sw_wreck`
      with wake-for-Shale / sell to Pike / keep; Ada reacts; Pike buys), the burnt orchard (`tools/maps/gen_orchard.py`,
      a world-map place north of Shale learned on arriving in Shale or from Calla; `npcs/orchard.ts` 5; `dialogue/orchard.ts`
      7; `q_orchard` Orchard Thieves: the wall, a night stake-out, four outcomes; Wren knows their names), the windpumps got
      a real `windpump` prop (lattice tower, vane, tail); the roadside spots sit in the arrival view; smoke `tools/qa/wilds.cjs`
      covers the patrol stop and trip continuation, a passing thing, a discovery, a hunt and traps, the machine, the stake-out.
      NEXT: B2.6 the Mender + chrome surgery, the Wheel, caravan escort basics.) B2.6 DONE (see §2b plan: the surgeon's
      table, the Wheel, the escort). B2.7 DONE: four Act 1 side lines — *Seed at Any Price* (`q_a1_seed`: Pike's errand,
      the Elder's vault or her trust, sell to the guild or plant it with the Choir), *The Choir Tent* (`q_a1_tents`: three
      patients on cots in Shale's mission, medicine or water and a splint, a secret on one of them that can be kept or
      reported to the sheriff, lay-healer rank), *Mags's Ledger* (`q_a1_books`: a readable item, a Barter passive finds
      what the second book hides, expose / squeeze / help / clean), *A Letter for Bram* (`q_a1_bram`: carried from the
      Cistern to Shale, answered by a daughter, three ways back). Engine: `Game.logicHost` now routes quest effects (road
      encounters, timers, dev runs), `game.devApply` for QA. Smokes: `tools/qa/act1_sides.cjs`; `tools/qa/act1.sh`
      runs every Act 1 smoke in order against one server (`SF_URL`), evidence under `docs/evidence/act1/`.
- [~] B3 **Act 2 part 1 — the road east and Meridian** (~20 h). Ordered as the player meets it (the Glass Flats
      beats come before the city on the critical path, so the next test version can be "Act 2 opening"; the other
      Act 2 wilds stay in B5). Each slice ends playable, validated, with a smoke; engine additions are listed where a
      slice needs them (content must not need engine changes otherwise).
      - [x] B3.1 **Ninebridge** DONE 2026-10-27: `tools/maps/gen_ninebridge.py` → `maps/ninebridge.ts` (72×44: the deck
            over a dry gorge with stalls along both parapets, the Span bar in a scrap hull, two container berths, the
            Exchange hall with its office and vault, the fallen ninth span crossed on planks, the toll post and porters'
            camp on the west bank, the auction block and cage on the east); cast `npcs/ninebridge.ts` (the Grand Factor,
            the auctioneer, the toll-warden, the porters' chief, the floor clerk, the deck captain, lot four, three
            stall-keepers, four guards, extras); `dialogue/ninebridge.ts` (27 trees); `quests/a2.ts` — the Exchange beat
            `q_a2_ninebridge` *Paper Futures* (started by every Act 1 finale outcome; five routes: buy the line, talk the
            Grand Factor into it, the ledgers by night or under the clerk's nose, the board, or the trader's word), sides
            *Lot Four* (`q_nb_auction`: bid, talk the room down, the auctioneer's box after dark, free / keep / resell /
            let go; a companion recognises her) and *Straps Off* (`q_nb_strike`: break it for eighty, carry alone, put the
            guild's own forecast in the porters' hands, or pay the tenth; sets the bridge rate); the fourth companion
            (an ex-trader at the Span: joins, reads two map names a night at camp, her own trade to unwind later);
            Tollmen ticket from the packet, hand from breaking the strike or selling the clerk; the packet is now
            readable (and opening it costs); berth A rents as a safehouse; Dust at the Span; items `items/story_a2.ts`;
            six leads. Tests `tests/a2.test.ts` (10). Smoke `tools/qa/ninebridge.cjs`, evidence `docs/evidence/b31/`.
            Perf note: ~265 draws with 25 people on the deck (Shale ~200); the budget pass in B8 must merge crowd
            figures or cap extras per map — logged in §6 backlog.
      - [x] B3.2 **Openfield** DONE 2026-10-27: `tools/maps/gen_openfield.py` → `maps/openfield.ts` (64×56: planted rows
            with every third row dying, the well on the green, the sky-shrine, seed store, the Elder's house and his
            son's hut, two long timber halls — the common hall with a hatch at its west end, the sick hall — the
            threshing yard, the refugees' tents, the open-sky burial ground under a dead windpump); cast
            `npcs/openfield.ts` (the Elder, his daughter at the shrine, his son in the rows, the healer, the
            seed-keeper, an old farmer, a yard hand from the Sump, two sick, the guild's buyer on the lane; the
            orchard's two thieves live in the tents if they went to the Choir); `dialogue/openfield.ts` (23 trees);
            `quests/a2.ts` — the beat `q_a2_openfield` *Every Third Row* (started when the Exchange beat ends; the
            Elder asks; five ways to the cause: the healer's diagnosis, a trough test, the night tracks, the old
            farmer's word, a stake-out at the well; then four ways to settle it — tell the father, keep the son's
            secret, hand him to his sister's people, or steel; the well runs clean after), sides *A Crate a Night*
            (`q_of_seed`: the tally, the yard key, the guild's buyer; expose, a cut, send the buyer packing, or dead
            seed sold at a living price) and *The Sky Rite* (`q_of_rite`: raise a cairn for someone lost → Choir
            rank 2 and a stone); the hatch under the common hall opens to the dead man's word (Door Watch origin)
            or to a sibling the daughter trusts — a cellar scene that names the stranger and what his people are;
            the fifth companion (the brother digging at the burial ground: joins with the Elder's blessing or after
            the rite, refuses if the son died; camp talk seeds his own road). Items (a worn forecast sheet, a cairn
            stone, dead seed, the Elder's letter); six leads. Tests `tests/a2.test.ts` (+8). Smoke
            `tools/qa/openfield.cjs`, evidence `docs/evidence/b32/`.
      - [x] B3.3 **Cistern 4 and the Sump** DONE 2026-10-27: `gen_sump.py` → `maps/sump.ts` (52×40: a drained concrete
            bowl over the storm tunnels, scrap cabins on the west rim, tents on the east, the guild runner's container
            on the south rim, the tunnel mouth under sandbags at the bowl's north end — an exit into Cistern 4);
            `gen_cistern4.py` → `maps/cistern4.ts` (46×31, the Cistern 9 plan forty years dead: collapses, dry
            hydroponics, the clinic, the council room with its Archive standing open, the dormitory and its cots, the
            commons, the pump room where the tunnel comes up; no living cast); `npcs/sump.ts` (two clan chiefs, the
            guild's runner, a child who knows a drain, guards and diggers for both rims); `dialogue/sump.ts` (23 trees:
            the mouth, the chiefs, the runner, the child; below, the great door, a crank generator and the caretaker
            terminal FOUR, the Archive, the diary, the clinic table, the supply pipe, the ration board, the cots, the
            council table); `quests/a2.ts` — the beat `q_a2_cistern4` *The Fourth Door* (started by every Openfield
            ending; down the tunnel by a chief's leave, the family name the Dry Wells people carry, coin, the drain a
            child knows, the dark, or force; proof by the caretaker, the order or the diary), sides *Two Clans, One
            Purse* (`q_sp_feud`: the runner's ledger; unite the rims, skim the purse, or take a side) and *To Whoever
            Comes* (`q_c4_diary`: carried for the city; completes in B3.4). Settlement `sump` (salvage camp) with the
            map; routes Ninebridge/Openfield ↔ Sump. Items (the runner's ledger, the relocation order, the diary, a
            real photograph); four leads and a notebook conclusion. The stilted-freeway landmark is deferred to B5.
            Tests `tests/a2.test.ts` (+7). Smoke `tools/qa/sump.cjs`, evidence `docs/evidence/b33/`.
      - [x] B3.4 **Meridian: the gate and the Precinct** DONE 2026-10-27: ENGINE — a `goto` dialogue event
            (`{ event: 'goto', data: { location, spawn, minutes } }`) moves between a place's district maps; districts
            are maps under the one world place (`world.at` stays `meridian`); the Loop is a platform prop whose board
            lists districts with fares and sends the tram by `goto` (only the Precinct exists yet; the rest read WORKS
            until their slices land). `gen_md_precinct.py` → `maps/md_precinct.ts` (72×60: the approach and the
            refugees' line outside a five-storey Wall, the gate booth and its lens, the avenue with a tram rail, the
            warden station with two cells, the records office, the hearing room, a licensed shop and clinic, two
            tenement blocks round a square with the curfew bell and the water post, the Loop platform, a storm drain
            under the Wall to a back lane); cast `npcs/meridian.ts` (the warden captain, the assessor unit, the gate
            sergeant, the booth clerk, a licensed doctor and shopkeeper, an old citizen, a woman in the line, wardens);
            `dialogue/meridian.ts` (21 trees); `quests/a2.ts` — the beat `q_a2_precinct` *The Face at the Gate*
            (started by the fourth-door proof; the lens knows the face and the file calls it something the clerk has
            never seen; six ways in: let the file admit you, stand the hearing with evidence (the dead doctor's
            letter cuts the check by 25), edit the file at the booth, the drain after dark, push with the crowd, or
            the cells — bail, serve, the file, or the captain's grey), sides *The Citizenship Exam* (`q_md_exam`: five
            questions, three right) and *Unpaid Fines* (`q_md_fines`: fined in advance for three forecast offences;
            pay or contest for the Court); *To Whoever Comes* completes at the assessor's desk; the sixth companion
            (the assessor and its unlawful log of the Plan's errors: joins after the diary or the order; camp talk
            seeds its deed). Wardens rank 1 'citizen' by card. Water rationing shows if the Sallow's pumps were
            changed. Items (citizen papers, a provisional pass, the fine notice and receipt); five leads. Tests
            `tests/a2.test.ts` (+8). Smoke `tools/qa/meridian.cjs`, evidence `docs/evidence/b34/`. Backlog: the
            assessor wears a sealed helm and grey skinsuit; a true machine skin for the humanoid rig is still to do.
      - [x] B3.5 **Old Market + the Brokers' board** DONE 2026-10-27: bazaar map `md_market` (the dead mall's court,
            the east street, the standpipe square, the Loop stop); the Precinct opened east to it, and both Loop boards
            sell seats both ways by `goto`. The Broker's hatch and the gigs board with five authored gigs (a case for
            the Exchange clerk, knit kits for Openfield's healer, lot seven off the block, a letter the captain refuses,
            a box in the Tanners' locker that Hesk can be paid to open), each delivered inside the existing trees and
            paid through the hatch. *The Haunted Kiosk* (wire / the boy / sell the tap / cut), *Old Market Riot*
            (talk / the captain turns the dial / stand with the queue / loot), Sato's forged card, chrome (Kuhn) and
            gun (Galt) merchants; ten named NPCs + extras. No engine work was needed: the board is a dialogue and the
            gigs are quests. Deferred to §6: templated gigs and a notebook gig tab. Tests `tests/a2.test.ts` (+10).
            Smoke `tools/qa/market.cjs`, evidence `docs/evidence/b35/`.
      - [x] B3.6 **The Sink** DONE 2026-10-27: ENGINE — a `water` floor kind (dark, glossy, scummed; deep water is a
            legend tile with `blocks`). Flooded under-city map `md_sink` under the Precinct (a dry shelf with the tally
            wall, the basin with grate stilt-walks, the pump house on its pad, the clinic on the south shore, the organ
            broker's container, the Pale's hold, shanties on stilts), reached by stairs from the Precinct's back lane
            and Old Market's square. Ocho's free clinic (surgeon; the Menders' Code is joinable by holding a clamp
            steady through a fitting). *High Water*: the relief schedule and the spring line; resolved by a variance
            (the assessor in the party, or the captain with the schedule in hand), by retiming the dial (the keeper's
            leave, a warden's card or a sneak at the count), or by taking the pump house with the Pale. The flood
            itself, if nothing is done, resolves on a later story milestone (no day limit). *Organ Run*: a heart from
            Vash's cold box, from the Pale's cold store (paid open or picked), or a dark-chrome Second Heart; Ocho asks
            where it came from, the patient decides. Fifteen named NPCs + extras. Tests `tests/a2.test.ts` (+10).
            Smoke `tools/qa/sink.cjs`, evidence `docs/evidence/b36/`.
      - [x] B3.7 **Lantern Row** DONE 2026-10-27: ENGINE — pit bouts on the real combat system
            (`{ event: 'fight', data: { pit: { win, lose } } }`: you and the other fighter only, fists and blades only,
            nobody dies; both stand back up and the stake pays by effects; crowd morale deferred) and reveries
            (`{ event: 'reverie', data: { tree } }` plays a memory as a dialogue tree with a cold, washed, grainy picture
            until it ends). Map `md_lantern` on the canal (the Loop stop, the Gilt's bar, the Dust hall, the Velvet, the
            reverie den, the pit in its fence ring, two bridges and a boat), reached from Old Market's east street and
            the Loop (all three boards now sell seats). *The Pit*: the fixed undercard, Anvil against all comers, the
            house's dive. *Reverie of a Stranger*: the evidence reel (bought, traded for a memory of your own, or picked
            from the locker) and a playable memory scrubbed for three leads and a conclusion. Dust at the hall; a Masque
            chit in the house cage (B3.10 hook); the Gilt's invitation (B3.9 hook). Twelve named NPCs + extras. Tests
            `tests/a2.test.ts` (+8). Smoke `tools/qa/lantern.cjs` (fights the bout headless), evidence `docs/evidence/b37/`.
      - [x] B3.8 **The Stacks** DONE 2026-10-27: ENGINE — a bed of your own lets you camp indoors (`openCamp(force)` from
            the dialogue `camp` event). Three linked maps: `md_stacks` (the canyon street between two megablocks, the
            Loop stop, Block Seven's lobby with its market, committee office and stair cage), `md_stacks_9` (floor nine:
            the corridor ring round the dead lifts, flats, the laundry, the hermit in the shaft room, and 9-14) and
            `md_stacks_roof` (the tank, the Nines' allotments, the Twelves' hydroponic deck, the whole city in haze
            below). *A Flat in the Stacks*: key money, earned by settling the roof, or the seal broken and the committee
            faced after; the flat is a safehouse (rest, locker, letters, the Loop downstairs). *Rooftop Gardens*: the
            keeper's log, Lio's hours and the committee's signature (shared), the valve reset (shared), the pump's fuse
            or the valve wired west (the beds), the Twelves' case carried to the committee (the trays, with a Concern
            card as a hook), or the trays burned with Ren. The lifts' two-o'clock check and the warm shaft seed a lead.
            All four Loop boards now sell seats to each other. Thirteen named NPCs + extras. Tests `tests/a2.test.ts`
            (+8). Smoke `tools/qa/stacks.cjs`, evidence `docs/evidence/b38/`.
      - [x] B3.9 **Bridgeward and Turf** DONE 2026-10-27: map `md_bridgeward` (the chain from Lantern Row, the street of
            chop-shops, the toll chain and the Tenured's booth, the bridge deck ending in air over the dry river with
            the Docks across it, the Saints' mast and shrine of dead radios, the Rust Dogs' boarded garage, the Pale's
            hatch, the Rustmouths' hall); reached by the chain and the Loop (all five boards now sell seats to each
            other). The four gangs are joinable one at a time (the engine's group expulsion): the Rustmouths by tithe
            or a haul cut at the chop-shop, the Gilt by the warden-stamped ledger carried to Pip, the Pale by a vow
            that needs no chrome in any slot, the Saints by a vigil in the small hours. *Turf*: hold the chain for the
            Rustmouths (a word to Jax, or iron), pull it down with the Gilt, or a sit-down under the mast that splits
            it three ways before the Crown takes the near end. *Static*: the girl who says the city's lines; kept with
            Verity, or given to the captain (Precinct), sold to the Exchange (Ninebridge) or to the Concern's man (the
            Stacks). *The Old Haunt*: Fenn, the wall of names, the cache under the bench (Wren in the party, a word, or
            a pick), and the chalk that says the Dogs mean to come back. Seventeen named NPCs + extras. Tests
            `tests/a2.test.ts` (+9, 231 total). Smoke `tools/qa/bridgeward.cjs` all green, evidence `docs/evidence/b39/`
            (headless perf: 165 draws, over the ~150 budget by the barrels and lamps; for the B8 draw-call pass).
      - [x] B3.10 **The Crown and the Masque** DONE 2026-10-27: map `md_crown` (the invitation car's lobby with a lens and a
            sergeant, the terraces under glass with a reflecting pool, House Vane's Masque hall, House Ashby-Crane's salon,
            Halden's portrait studio, the kitchens and the service lift down to Old Market, the parapet over the whole
            city). Heist-lite in content + one engine cond (`wearing`): five ways past the lens (a chit from the Row, a
            kitchen pass or the Concern's card or Exchange standing, the Velvet's clothes with a Speech check, the lens
            itself if it has filed your face, or over the wardens, which rings the bell and turns the houses' guards);
            conditional placements move the sergeant and the duellist once a door is open. *The Masque*: the Committee's
            Chair decided at the toast by a word at the lectern (Speech, with the lens, a house's clientage and House
            Lorne's word as mods), by a duel for either house (pit bouts, sabres), by a reel played to the room (the
            Crown turns on you), sold to the house or the Concern, or by a cup at the toast. *The Kidnapping*: a Broker
            gig off the Old Market board; the daughter paid; down the lift to the Velvet (she is placed there after),
            sold back to the house, or the marriage talked off. *Photographer's Studio*: the renderer and its queue; a
            print to keep, burn or hang (hung, the houses court a designate). The Madame dresses you; the den plays the
            reel. Thirteen named NPCs + wardens, guards and extras. Tests `tests/a2.test.ts` (+9, 240 total). Smoke
            `tools/qa/crown.cjs` all green, evidence `docs/evidence/b310/` (169 draws headless; B8 budget pass). The map is
            lit as an interior (its own ambient under the domes, no weather) so the terraces read at any hour.
      - [x] B3.11 **Archive Spire and the Court of Accounts** DONE 2026-11-16 (content; the Unity place build and the
            on-device playtest are P10 work): `tools/maps/gen_md_spire.py` → `maps/md_spire.ts` (64×56, north of the
            Precinct by a lane from the Loop platform: the Spire's steps and works, the Court of Accounts in one wing, the
            catalogue in the other) and `maps/md_spire_top.ts` (40×32, an upper floor); cast `npcs/md_spire.ts` (ids
            `npc_ar_*`, seven named + wardens); `dialogue/md_spire.ts` (21 trees) and `dialogue/md_court.ts` (the Court as
            one tree built by `courtCase()`: claim, evidence offered once each on the rail as modifiers of a check, a ruling
            that sets precedent flags `prec_*`, `ca_*` that later content reads); quests `q_a2_calendar` (6 routes),
            `q_a2_spire` (8 routes, none needing violence), `q_ca_court`, `q_ca_squatter` (5 outcomes); 7 items, 12 leads +
            3 conclusions, 1 world event; companions' interjections; `tests/b311.test.ts` (38). No engine change.
      - [x] B3.12 **Dead Ring, races, wrap** DONE 2026-11-16 (content; the Unity place build and the on-device playtest are
            P10 work): `tools/maps/gen_md_ring.py` → `maps/md_ring.ts` (72×56, outside the Wall: the Loop's last halt with a
            turnstile and a lens, the gate road down the Wall, a circuit on an old interchange's ramps with a cut across its
            infield, the stands and a slate booth, pit row and a mechanic's shed, a squatted tower, a salvage yard, dead
            towers), reached on foot north along the Wall from the Precinct's gate road (no papers) and by the Loop. **The Loop
            complete**: six stops, every board lists them all (the stale chalk is gone; the far bank stays NO BRIDGE); the
            Ring's turnstile lets back in anyone the city has counted in. Cast `npcs/md_ring.ts` (ids `npc_dr_*`, seven named
            + a warden + extras). `dialogue/md_ring.ts` (20 trees): **buggy races** as a service (`repeat`): a heat at dusk,
            one a night, three segments each push / hold / cut (Reflex, no check, Senses; Grit on the last), crash risk, the
            hired buggy's repairs and tuning (Mechanics or paid), purses in the Act 2 band that shorten for a regular
            winner; a rivalry that posts a final after two heats (it waits for the player), with a complication to find before
            it (Mechanics, a witness, or a word) and a prize to decide; a buggy of your own at the end (`dr_buggy`).
            *Racing at Clover* (`q_dr_clover`, 6 routes) and *Fire at Leven* (`q_dr_leven`, 6 routes, four outcomes).
            `dialogue/md_raid.ts`: a night scene at Bridgeward's bridgehead that two companions' lines were waiting on (four
            approaches, the odds a check the player can read from the city's state, two outcomes); its reactions in
            Bridgeward (the chain, the wall, the old garage, the turf quest).
            Items 3, leads 5 + 2 conclusions, world event 1 (`leven_fire`, waits for the player). Companions' interjections
            and approval for visible reasons throughout. Fix: the Precinct's warden station door opened into the gate
            booth's wall (station sealed in the grid); moved. `tests/b312.test.ts` (34: the places and the Loop, the races
            and every way the final ends, the tower's four outcomes, the night scene's odds and outcomes, and Meridian end to end from the
            gate to the Spire's verdict through every district on the Loop). No engine change.
            Left for later: a second test version (`act2-test-1`) when the owner's Act 1 notes are folded in; the web smoke
            `tools/qa/act2.sh` is not written (the web runtime is frozen; the headless test stands in for it).
- [x] B4 **Halcyon & the Skirts**: arcology, Skirts, the Shift, Contract, Spare Parts, the Leash, the
      Long-Lived; Concern chrome; 7th companion. ~10 h. Built in two halves; the plan for both is in the story plan's
      "Build notes — B4".
      - [x] B4a **the Skirts** DONE 2026-11-17 (content; the Unity place build and the on-device playtest are P10 work;
            `npm run export` has not been run for it): `tools/maps/gen_hs_skirts.py` → `maps/hs_skirts.ts` (80×60, the
            town under the arcology's rim at the Teeth's `skirts` location: the Line's last halt, a stepped market street,
            a pithead with a cage, a union hall, the funicular's valley station with a contract office and a fence, a pay
            office, a company store, an intake clinic, three rows of shacks, a dry reservoir for bouts) and `maps/hs_six.ts`
            (48×32, a cell under the pithead, reached by the cage). Settlement `skirts` (gossip road to Meridian), the world
            location bound to its map, sites `hs_skirts` (open) and `hs_six` (cell). Cast `npcs/hs_skirts.ts` (ids
            `npc_hs_*`: 17 named + 5 security; flags `hs_*`) and 7 extras groups. Dialogue `dialogue/hs_skirts.ts`,
            `hs_parts.ts`, `hs_kes.ts` (40 trees, every node with a return line). Quests `quests/b4_skirts.ts`: beat 16
            opened (`q_a2_halcyon`, started when the Spire beat ends or on arrival; its last stage is a stub B4b replaces),
            `q_hs_cavein` (side, 5 routes), `q_hs_shift` (6 routes, three endings), `q_hs_parts` (7 routes, three endings),
            `q_hs_scrip` (side, 5 routes). The seventh companion `npc_hs_01` (U8: four camp stages, approval, exchanges with
            two companions, a romance on the shared `romance_partner` flag, a red line, leaving and one win-back) and her
            own quest `q_comp_kes` (4 routes, registered). Two Concern chrome pieces and a `LEASHED` condition in
            `chrome/catalogue.ts`; items `items/story_b4.ts` (9); 17 leads + 4 conclusions; 3 world events that wait for the
            player. Activities: Dust, bouts, a shack to rent (safehouse), two surgeons (dark and Concern chrome), a company
            store. Faction `the_shift` has its initiation quest. Companions' interjections throughout.
            `tests/b4a.test.ts` (45). No engine change.
      - [x] B4b **Halcyon** DONE 2026-11-17 (content; the Unity place build and the on-device playtest are P10 work;
            `npm run export` has not been run for it): `tools/maps/gen_hc_halcyon.py` → `maps/hc_terrace.ts` (72×56, open,
            at the Teeth's `halcyon` location: the top station and the gate, the service yard and the gardeners' tunnel, the
            concourse and the registry, the gardens under glass, the citizens' terraces, the lifts), `hc_clinic.ts`,
            `hc_board.ts`, `hc_works.ts` (cells, reached by the lifts). Settlement `halcyon` (road to the Skirts), the world
            location bound to its map, four sites. Cast `npcs/hc_halcyon.ts` (ids `npc_hc_*`: 18 named + 9 security; flags
            `hc_*`); people from earlier places appear by what the player did there. Dialogue `dialogue/hc_halcyon.ts`,
            `hc_clinic.ts`, `hc_board.ts` (58 trees, every node with a return line, all seven companions speak), and a few
            lines added to the Skirts' trees (the car up, the Contract Office's terms, the Window's exchange, two people's
            reactions). Quests `quests/b4_halcyon.ts`: beat 16 inside the gate (`q_a2_halcyon`'s `inside` stub replaced by
            its stages: four ways in, the offer, three answers; entering sets `hc_inside`, which arms the strike's default),
            the Contract (`q_hc_contract`, 5 routes; the Concern's initiation), the Leash (`q_hc_leash`, 6 routes), the
            Long-Lived (`q_hc_longlived`, 7 routes), and four side quests: *Clinic Floor Nine* (6 routes), *A Contract for
            Kes* (4), *Garden Heist* (6; the naming rule drops the article), *Funicular Pass* (6). Kes inside (her own hub
            in the arcology). Two Concern chrome pieces; items in `items/story_b4.ts` (16 more); 10 leads + 3 conclusions
            (`world/hc_halcyon.ts`). Nothing resolves on a date: the one milestone up the hill waits for the player.
            `tests/b4b.test.ts` (48: every route, each refusal, a save round-trip, Act 3's reads); `tests/a3_fixture.ts`
            finishes the beat at its new end stages. No engine change.
- [x] B5 **Act 2 wilds**: Glass Flats (Ninebridge, Openfield, the Sump, Cistern 4), Rail Corridor (the
      Line, Junction, halts, rail bandits), Drowned Shore (stilt villages, Rigs, salvage dives), Teeth
      mines, Northern Wet (barges, Dam, timber), Ashlands (remnant machines); Long Night alliance. ~12 h.
      Built in four parts (the Glass Flats were B3.1–B3.3); the plan for all four is in the story plan's "Build notes — B5".
      All four parts DONE 2026-11-17 in content (Unity place builds, `npm run export` and the on-device playtest are P10 work).
      - [x] B5a **the Rail Corridor** DONE 2026-11-17 (content; the Unity place build and the on-device playtest are P10
            work; `npm run export` has not been run for it): `tools/maps/gen_rc_corridor.py` (walkability and reachability
            checked) → `maps/rc_fourways.ts` (80×60, Four Ways, the Junction: the station under its clock, the ticket hall,
            the signal box, the platforms, a market, sleeper-car berths on a dead siding, a handcar course, the road south to
            Tollhouse 9), `rc_halt_w.ts` and `rc_halt_e.ts` (48×36 each), `rc_yard.ts` (64×44, Yard Nine, the depot), and
            `rc_kettle.ts` (48×28, a cutting, the new hidden landmark `lm_rc_kettle` with tracks to West Halt and Yard Nine).
            The four corridor locations bound to their maps; settlements `fourways`, `yard_nine`, `west_halt`, `east_halt`
            (rail halts; gossip rides the Line both ways to Tollhouse 9, Openfield, Meridian and the Skirts); five open sites.
            Cast `npcs/rc_corridor.ts` (ids `npc_rc_*`: 20 named, 4 guards and watch, 2 track gangers; one family). **The
            Line as transport** (`net_line` unchanged): a ticket point at every stop built by one function (`lineBoard()`:
            25 a leg, the wait for the seven o'clock and the legs' hours, the ride narrated, the stop's map, the field map
            through the engine's own planner), and the Skirts' board opens its own; other ways on: a Line pass, a guild hand's
            exemption, the footplate at Yard Nine, hopping the night freight on Yard Nine's curve, West Halt's handcar.
            Dialogue `rc_line.ts`, `rc_fourways.ts`, `rc_halts.ts`, `rc_yard.ts` (59 trees, 253 nodes, every node with a
            return line). Quests `quests/b5_corridor.ts`: the rail bandits' line `q_rc_kettle` (five ends: fight, knowledge,
            tech, talk, barter; three without violence) and the follow-on `q_rc_abe` (four ends), and three side lines
            `q_rc_stock` (four ends), `q_rc_engine` (three ends), `q_rc_east` (five ends), each with hook, investigation, turn,
            choice and a visible outcome. Rail bandits as an encounter family on the corridor's roads (8 road encounters).
            Items `items/story_b5.ts` (11); 18 leads + 7 conclusions; 5 world events that wait for the player; activities:
            handcar sprints, a rented berth (safehouse), three merchants. Companions' interjections throughout (all seven).
            `tests/b5a.test.ts` (39). No engine change.
      - [x] B5b **the Drowned Shore** DONE 2026-11-17 (content; the Unity place build and the on-device playtest are P10
            work; `npm run export` has not been run for it): `tools/maps/gen_ds_shore.py` (walkability and reachability
            checked) → `maps/ds_stilts.ts` (80×60, Gull Stilts: a stilt village over a drowned town, boardwalks for streets,
            a grounded ferry where the village's court sits, a trading post on a pontoon, net lofts, a smokehouse, a dive
            stage, old steps where the dead go out on the ebb, a drowned hotel's roof, the sea wall east), `ds_rigs.ts`
            (64×48, the Rigs: a working platform, a dead one carrying the shore's light, a third with only its legs),
            `ds_rig_leg.ts` (40×30, a flooded leg; a cell), `ds_terminal.ts` (48×36, Blackcap, a drowned tank: the new hidden
            landmark `lm_shore_01`) and `ds_wade.ts` (40×26, a dike road across the delta for encounters; a cell).
            `hamlet_shore` and `rigs` bound to their maps; settlements `hamlet_shore` (stilt village) and `rigs`; three open
            sites, two cells; a route along the sea wall. Transport: the tide boat (`net_tide`: Meridian, Gull Stilts, the
            Rigs; fast travel on the field map), boat rides in the village to the Rigs and Blackcap, the platform's launch,
            the sea wall walkable at low water, a borrowed skiff. Cast `npcs/ds_shore.ts` (ids `npc_ds_*`: 19 named, 3
            minor; three families). Dialogue `dialogue/ds_stilts.ts`, `ds_rigs.ts` (50 trees, 246 nodes, every node with a
            return line; 39 companion interjections across all seven). Quests `quests/b5b_shore.ts`: the shore's line
            `q_ds_sheen` (seven routes; six ends, three without violence), side lines `q_ds_court` (four ends) and
            `q_ds_light` (four ends), each with hook, investigation, turn, choice and a visible outcome, and the dives
            `q_ds_dives`. Activities: salvage dives in three bands (slack water only; three finds each, then a thin base
            yield; your own diving gear lowers the cost and the DC), fishing at dawn, a cabin to rent (safehouse), five
            merchants. Items `items/ds_shore.ts` (9); 16 leads + 4 conclusions; 5 world events that wait for the player;
            6 road and water encounters (4 passing, 2 on the dike map). Reads `prec_unrecorded` and `rc_line`.
            `tests/b5b.test.ts` (41). No engine change.
            **Meridian's Docks DONE 2026-11-17** (same terms: P10 place build, no export run): `tools/maps/gen_md_docks.py`
            (walkability and reachability checked) → `maps/md_docks.ts` (80×60, Carrick: a Meridian district across the dry
            river from Bridgeward: the Line's terminus under a freight shed, a turntable and yard throat, the guild's warehouse
            and weighbridge, a fenced bonded yard, the harbour office where a court sits on the steps, the dawn hiring line,
            cranes along a tidal basin, a barge quay, fish steps, the water stairs, a fuel berth, stacked containers lived in,
            and stranded ships on the dry riverbed below the wall; a site beside Bridgeward). It is the Line's real Meridian
            stop (`lineBoard()`'s Meridian stop and its own ticket window; `net_line` unchanged), the tide boat's city landing
            (from the water stairs to the shore and the Rigs, and up from both), and the barges' city quay (B5c's board, both
            ways). Joined to the city: a river road round by the Wall to the Precinct's gate (exits both ways; the field map's
            Line and shore arrivals now come in by it), a quay tram to the Loop's last halt, an answer to NO BRIDGE on every
            Loop board, and a night crossing to Bridgeward's drop. Cast `npcs/md_docks.ts` (ids `npc_dk_*`: 14 named, 7 guards
            and hired hands; one family). Dialogue `dialogue/md_docks.ts` (44 trees, 227 nodes, every node with a return line;
            53 companion interjections across all seven). Quests `quests/b5b_docks.ts`: the district's line `q_dk_crane` (five
            ends, one with two outcomes; four without violence) and side lines `q_dk_girl` (five ends) and `q_dk_far` (four
            ends), each with hook, investigation, turn, choice and a visible outcome. Activities: the dawn call-on (a day's
            wage), fishing off the basin wall, a bunk (safehouse), four merchants. Items `items/md_docks.ts` (9); 14 leads + 4
            conclusions; 2 world events that wait for the player. Reads `rc_line`, `rc_pilot`, `rc_derailed`, `rc_stock`,
            `dr_leven`, `bw_dogs_hold`, `ds_barge`, `ds_rig`, `ds_thorne`, `prec_unrecorded`. `tests/b5b_docks.test.ts` (34).
            No engine change.
      - [x] B5c **the Teeth mines and the Northern Wet** DONE 2026-11-17 (content; the Unity place build and the on-device
            playtest are P10 work; `npm run export` has not been run for it; build notes `story/B5c_NOTES_SECRET.md`):
            `tools/maps/gen_tm_teeth.py` and `tools/maps/gen_nw_wet.py` (walkability and reachability checked) →
            `maps/tm_pit.ts` (72×56, Number Four: a pit camp under a headframe, the col path and its hut, the bucket line's
            top station), `tm_level.ts` (48×30 cell, the old level and the drift to the col), `tm_trail.ts` (mountain
            roadside cell), `nw_sawtown.ts` (72×52, Sawtown: the boom's pens on the water, the mill, the cookhouse, the two
            crews' grounds, the landing, the north track's railhead), `nw_dam.ts` (64×44, Ashby Dam: the crest, the lock, the
            gatehouse, the gauge-well hut), `nw_gallery.ts` (44×14 cell, inside the dam), `nw_landing.ts` (72×48, Low
            Landing: the quay, three barges and a hulk, the guild's winch house and office, the chandler), `nw_bank.ts`
            (riverbank roadside cell). The four existing world locations bound to their maps; settlements `number_four`,
            `sawtown`, `ashby`, `low_landing` (gossip two-way to East Halt, the Skirts, Yard Nine and Meridian); four open
            sites and four cells. Cast `npcs/tm_teeth.ts`, `npcs/nw_wet.ts` (23 named, 6 guards and boatmen, 3 road
            people; four families). **Ways about:** `net_barge` now runs every morning (a landing board at each river stop
            built by one function, `bargeBoard()`: 10 a reach, the wait, the ride narrated, the field map; a free ride for a
            turn at the sweeps or on a bargewoman's token); the north track from Yard Nine carries a timber train only while
            the depot's second engine runs (reads `rc_engine`; a sign added at Yard Nine through B5a's generator); the old
            aerial ropeway between the pit and East Halt's cutting (a sign added there); the old drift under the mountain.
            Dialogue `nw_river.ts`, `tm_pit.ts`, `nw_dam.ts`, `nw_sawtown.ts`, `nw_landing.ts` (84 trees, 332 nodes, every
            node with a return line; 88 companion interjections, all seven). Quests `quests/b5c_wilds.ts`: the mines' line
            `q_tm_path` (four ends: knowledge, talk, barter, fight; two without violence; plus the family by path, drift or
            fight) and `q_tm_digger` (three ends); the Wet's line `q_nw_dam` (four ends: talk, tech, barter, fight; two
            without violence); side lines `q_nw_feud` (four ends) and `q_nw_run` (three ends, none violent), each with hook,
            investigation, turn, choice and visible outcome. Items `items/b5c_wilds.ts` (9); 23 leads + 11 conclusions
            (`world/b5c_wilds.ts`); 3 world events that wait for the player; 12 road encounters (8 passing, 4 on the
            roadside maps). Activities: shifts at the face in three bands, three trap lines, a day on the boom, riding the
            drive, the winch, eels at the tailrace; three rooms to rent (safehouses); five merchants; hunting 0.7/0.6.
            Reads `hs_shift`, `ks_maren`, `hs_gate_shut`, `hs_car_down`, `hs_parts`, `sk_pumps`, `rc_engine`.
            `tests/b5c.test.ts` (43). No engine change.
      - [x] B5d **the Ashlands and the Long Night** DONE 2026-11-17 (content; the Unity place build and the on-device
            playtest are P10 work; `npm run export` has not been run for it; build notes `story/B5d_NOTES_SECRET.md`):
            `tools/maps/gen_an_ashlands.py` (walkability and reachability checked) → `maps/an_spindle.ts` (64×48, Spindle:
            a pickers' camp in a pre-war school and a laager of dead convoy trucks under a bladeless turbine tower, the
            weigher's table and the board, the doctor's shack, a hound-keeper's yard), `an_kelso.ts` (72×52, Kelso: a
            cratered army depot, its apron, tower, hangar, motor pool and engine shed), `an_hall.ts` (40×24 cell, the hall
            under its apron), `an_pemberton.ts` (56×40, Pemberton: a solar farm on the glass and its inverter house),
            `an_saddleback.ts` (44×28, a ridge and a spotter's hide) and `an_glass.ts` (40×26 roadside cell). `lm_ash_01`
            renamed Kelso and bound to its map; three new locations (`spindle`, `lm_ash_02`, `lm_ash_03`) and five routes
            from Dry Wells onto the glass; settlement `spindle` (gossip two-way to Dry Wells); four open sites, two cells.
            Cast `npcs/an_ashlands.ts` (9 named, 2 hired guns; one family), `npcs/ln_longnight.ts` (8 wardens and guild
            riders); the Long Night also places 12 people from earlier slices at Openfield, West Halt and Carrick
            (`gen_openfield.py`, `gen_rc_corridor.py`, `gen_md_docks.py`, each regenerated). Dialogue `an_spindle.ts`,
            `an_kelso.ts`, `ln_longnight.ts` (65 trees, 284 nodes, every node with a return line; 102 companion
            interjections, all seven). Quests `quests/b5d_ashlands.ts`: the Ashlands' line `q_an_kelso` (four ends:
            talk, tech, fight, barter; two without violence; plus three ways with the man who wants the job done), side
            lines `q_an_kite` (four ends) and `q_an_board` (three ends; finishes Yard Nine's open route, `rc_engine` =
            ashlands, a stage added to `q_rc_engine` and a line to Ida at Yard Nine), **beat 17 `q_a2_longnight`**
            (critical; the act's exclusive alliance: four sides or none, a table that needs two favours owed and Speech 75,
            who comes at dusk read from Act 2's flags across every region (26 world events that wait for the player at
            Openfield), the night as one chain with the player's own act at midnight, eleven ends by side and strength,
            companions' red lines) and a side line on the Line itself (eight ways, by who holds which section). Act 2 closes at the night's dawn
            (`act2_done`). Items `items/b5d_ashlands.ts` (8); 16 leads + 6 conclusions (`world/b5d_ashlands.ts`); 29 world
            events; 12 road encounters (remnant machines on the glass: 7 passing, 3 on the roadside cell; 2 on the Flats'
            roads while the Long Night is called). Activities: picking runs in three bands, a room to rent (safehouse), four
            merchants. The flags B6 reads are listed in the notes. `tests/b5d.test.ts` (32: the places, every end of every
            Ashlands line, and the alliance played strong, mixed, thin, as a truce, failed and as none). No engine change.
- [x] B6 **Act 3 + endings**: return, lockdown, Spire, finale, endings A–E + modifiers, epilogue slides.
      - [x] B6a **Act 3's groundwork** DONE 2026-11-17 (content; no engine change; not exported): `world/a3_conds.ts` (the
            shared conditions every Act 3 slice reads: the Long Night read only through aliases, now reconciled to the flags
            B5d writes; the arcology slice's flags read only here, each with an Act 3 alternate; the five gates and their
            keys; seven modifiers with `modValue()`; the muster's needs, the readiness acts, the clauses; the registry of
            Act 3's flags), `quests/a3.ts` (10 quest skeletons, 4 critical with routes, build coverage at level 24),
            `items/story_a3.ts` (6), `world/a3_events.ts` (3 world events, each armed by a flag and waiting for its hour,
            none on a date), `dialogue/a3_order.ts` (1 read tree: every node with a return line, all seven companions
            speak). The shared fixture `tests/a3_fixture.ts` (`actThree(preset, over)`: 7 presets, the night's three bands,
            8 companion states and 3 company sets, the arcology hook on or off, three points into the act, save and load
            through the real codec, the B5 tests' headless helpers). `tests/b6a.test.ts` (40). Next: B6b.
      - [x] B6b **the Precinct and the Court in Act 3** DONE 2026-11-17 (content; no engine change; not exported):
            `npcs/a3.ts` (3: a courier, two wardens), `dialogue/a3_order.ts` (+3 trees: 27 nodes, every one with a return
            line), `dialogue/a3_court.ts` (2 cases on the Court's existing bench, built by `courtCase()`: 7 grounds, 6
            rulings), placements and a gate trigger in the Precinct, one placement each at the Ring and the Docks
            (generators re-run: additions only). A side quest with eight answers (most need no check, one is a fight),
            playable at the gate, by post or at the Court. `tests/b6b.test.ts` (32). Next: B6c.
      - [x] B6d **Signal Hill in Act 3** DONE 2026-11-17 (content; no engine change; not exported; built alongside B6b,
            ahead of B6c): `dialogue/a3_mast.ts` (5 trees, every node with a return line, all seven companions speak; the
            hill's two props keep their Act 1 scenes before Act 3), Signal Hill's map (Act 3 placements for the camp, a new
            prop, an arrival trigger; generator re-run), the Wheel's map (one placement condition; its generator first made
            to reproduce the committed map), one world event (a letter by post, armed by a flag, on no date). A side quest
            with six routes (none violent, three with no check), four ends. `tests/b6d.test.ts` (24). Next: B6c, then B6e.
      - [x] B6c **the road home and the muster** DONE 2026-11-17 (content; no engine change; no map change; not
            exported): `dialogue/a3_road.ts` (8 trees: four rides home and four meetings on the road, one of them a fifth ride; every node with a
            return line, all seven companions speak), `world/a3_letters.ts` (16 letters: one or more per ally the player
            can call by post, each offered only with that ally's own local need, the reply a duration, never a deadline),
            `world/a3_roads.ts` (6 world events, each armed by a flag and waiting for its hour; 5 road encounters), 5 people.
            Each ride is offered by post and taken from someone the player can always find (one small hook each in four
            existing trees); every way home, the player's own feet included, ends at home. `tests/b6c.test.ts` (29). Next:
            B6e.
      - [x] B6e **Shale in Act 3** DONE 2026-11-17 (content; no engine change; not exported; built alongside B6c):
            `dialogue/a3_shale.ts` (10 trees, every node with a return line, all seven companions speak; Shale's own trees
            carried whole after their Act 3 entries, so nothing changes before Act 3), 4 people, 1 item, Shale's map (Act 3
            placements, two new props, four triggers; its generator first made to reproduce the committed map). A side quest
            that waits for the player, with seven routes (five without a fight) and five ends, each shown in the town.
            `tests/b6e.test.ts` (21). Next: B6f.
      - [x] B6f **Knock in Act 3** DONE 2026-11-17 (content; no engine change; not exported): `dialogue/a3_knock.ts` (12
            trees, every node with a return line, all seven companions speak; the Grille's opening scenes carried whole after
            its Act 3 entries, so nothing changes before Act 3), `dialogue/a3_forces.ts` (three first meetings the next slice
            fills), 9 people (`npcs/a3_knock.ts`), Knock's map (the opening's people step aside in Act 3 and their Act 3
            selves take their places, newcomers by the stand, three triggers on the walk home; its generator first made to
            reproduce the committed map). The first walk home plays however the player came. `tests/b6f.test.ts` (34).
            Next: B6g.
      - [x] B6g **Knock at night** DONE 2026-11-17 (content; no engine change; not exported): `dialogue/a3_forces.ts`
            written whole over the three first meetings (7 conversations, 81 nodes, every node with a return line, all seven
            companions speak): the night visitors at the home hamlet and the guild's people at the stand; a side quest with
            four ends and five ways to reach them (two talked, one sneaked, one fought, one allowed), one world event that waits
            for the player, one paper, Knock's map (placements and three triggers; its generator first confirmed to reproduce the
            committed map) and one condition on another place's map (likewise confirmed). `tests/b6g.test.ts` (33).
            Next: B6h.
      - [x] B6h **inside, for the first time** DONE 2026-11-17 (content; no engine change; not exported; built alongside
            B6i): `dialogue/a3_cistern.ts` (18 conversations, about 109 nodes, every node with a return line, all seven
            companions speak): five ways into the interior from the home hamlet, each with its refusals (two talked or
            technical, one survival, one a companion's knack, one an old favour repaid), the first meeting face to face, a
            caretaker's question, a letter, a record room, the residents; the interior's map (its people in Act 3, its props'
            Act 3 trees, a way in and out; its generator first confirmed to reproduce the committed map); an Act 1 side
            quest's open end closed. `tests/b6h.test.ts` (40).
      - [x] B6i **the council inside** DONE 2026-11-17 (content; no engine change; not exported; built alongside B6h):
            `dialogue/a3_ring.ts` (one conversation at a council table, 32 nodes, every node with a return line, all seven
            companions speak): the residents decide what they will do, with four ways to move them and a vote; one talk prop
            on the interior's map (its generator first confirmed to reproduce the committed map). `tests/b6i.test.ts` (31).
      - [x] B6j **the door** DONE 2026-11-17 (content; no engine change; not exported): `dialogue/a3_door.ts` (two
            conversations, 60 nodes, about 13,000 words as written, every node with a return line, all seven companions
            speak): the act's standoff at the home hamlet settled with the player present, by about a dozen roads (talked, by
            the record, technical, medical, fought, bargained, and the residents' own choice), each with its refusals and
            failed checks, and nothing settling until the player says so; companions' existing leaving rules honoured in their
            own trees; four people; the home hamlet's map (placements and five triggers) and one condition on another town's
            map, each generator first confirmed to reproduce the committed map. `tests/b6j.test.ts` (37). Next: B6k.
      - [x] B6k **after the door** DONE 2026-11-17 (content; no engine change; not exported; first lane, alongside B6l):
            `dialogue/a3_after.ts` (eight conversations plus after-the-door nodes in the home hamlet's and the interior's
            existing trees, every node with a return line, all seven companions speak): a scene at the docks' railhead with
            three ways through and a refusal, waiting on the player and settling nothing unasked; the home hamlet and the
            interior after the standoff, by how it was settled; people placed where it left them; one Act 2 conversation now
            reads an earlier answer. Two maps' placements and triggers (each generator first confirmed to reproduce the
            committed map). `tests/b6k.test.ts` (33). Next: B6m.
      - [x] B6n **the last night before the final climb** DONE 2026-11-17 (content; no engine change; not exported; built
            ahead of B6f–B6m in a second lane, needing nothing from them): `dialogue/a3_fire.ts` (one tree at a fire on the
            Spire close, 99 nodes, every node with a return line, all seven companions speak): a last conversation with each
            of four companions, by where things stand between them and the player; two companions' existing leaving rules
            carried into Act 3 in their own trees; one prop on the Spire close (its generator first confirmed to reproduce
            the committed map). `tests/b6n.test.ts` (29). Next in this lane: B6o.
      - [x] B6o **the last night before the final climb, II** DONE 2026-11-17 (content; no engine change; no map change; not
            exported; second lane, alongside the Knock lane): `dialogue/a3_fire_ii.ts` (69 nodes, every node with a return
            line, built into B6n's fire tree): a last conversation with each of the other three companions, by where things
            stand between them and the player; a quarrel between two companions at the first camp in the home hamlet, once;
            two more companions' existing leaving rules carried into Act 3 in their own trees and at the fire.
            `tests/b6o.test.ts` (26). Next in this lane: the first slice whose reads are met.
      - [x] B6l **the gathering before the final climb** DONE 2026-11-17 (content; no engine change; not exported; second
            lane, alongside B6k): `dialogue/a3_close.ts` (14 conversations plus nodes in four existing trees, 97 nodes, about
            11,000 words counting every variant, every node with a return line, all seven companions speak): who gathers on the
            Spire close, each by what the player's road decided (companions, an officer with an offer, a captain, envoys of
            the allies called, and others who were asked); an offer that can be taken, carried or refused, with a second
            chance elsewhere; a lost book recoverable three ways; one Court case that opens only when it should; four new
            people; placements, one trigger and one prop on the Spire close, and five other maps' placements stepped aside
            while their people are on the close (each generator first confirmed to reproduce the committed map).
            `tests/b6l.test.ts` (37). Next in this lane: B6m.
      - [x] B6m **readiness and the last step before the final climb** DONE 2026-11-17 (content; no engine change; not exported):
            `dialogue/a3_ready.ts` (three conversations, every node with a return line, all seven companions speak): a table on
            the Spire close where the people who came are each asked once for the night after; an item made from what the player
            carries, three ways; a set of letters with their replies; the notebook's tracker page filled with what the player holds
            (never naming a way to finish); and the point of no return at the foot of the steps, signposted three ways, warned once
            in plain words, with a named save kept before it and nothing changing on "not yet". One prop, one placement and one
            trigger on the Spire close and one placement condition elsewhere (each generator first confirmed to reproduce the
            committed map). `tests/b6m.test.ts` (28). Next: B6p.
      - [x] B6p **the final climb** DONE 2026-11-17 (content; no engine change; not exported): `dialogue/a3_steps.ts` (two
            conversations, every node with a return line, all seven companions speak): the scene on the Spire's steps that the
            point of no return now opens, a choice offered there, one more hearing, a question from a companion, and a
            companion's and a stranger's beats that play out by earlier choices, each with several routes and one fight; nothing
            resolves unasked. Placements and two triggers on the Spire close from the climb on (the generator first confirmed to
            reproduce the committed map). `tests/b6p.test.ts` (32). Next: B6q.
      - [x] B6s **the epilogue's builder and its first six pages** DONE 2026-11-17 (content; no engine change; no map change; not
            exported; built alongside B6p): the closing sequence is now built from slide data (`dialogue/a3_epilogue_kit.ts`, a
            builder later slices add pages to without engine changes; `dialogue/a3_epilogue.ts`, the assembly) and its first six
            pages are written (`dialogue/a3_epilogue_open.ts`): each page a still in the world and a short text by what the player
            did, shown only for subjects the player met, skippable, ending in the credits. `tests/b6s.test.ts` (15). Next: B6q.
      - [x] B6t **the epilogue's pages seven to twelve** DONE 2026-11-17 (content; no engine change; no map change; not exported;
            built alongside B6q and B6v): six more pages, each a still and a short text in several versions by what the player did
            and the end reached (`dialogue/a3_epilogue_city.ts`: the merchant guild's bridge town, the Choir's farm, the city's
            court, the under-city, the hill houses and the streets, the city's edges), each shown only if the player met it, with
            short lines for the people of each place and its word on the player. `tests/b6t.test.ts` (14) and a shared test helper
            for the epilogue (`tests/epilogue_fixture.ts`). Next: B6u.
      - [x] B6q **the last room and the last choice** DONE 2026-11-17 (content; no engine change; not exported; built alongside
            B6t and B6v): a new interior under a city landmark (`tools/maps/gen_md_vault.py`, checked for reachability; one spawn added
            on the square above), a door on that square that opens on it once the climb is done, and `dialogue/a3_vault.ts` (three
            conversations, every node with a return line, all seven companions speak): a last conversation where each question is
            asked once, the cost of each choice told before it is made, and a choice offering exactly the ways the player's road has
            earned, each asked twice and each refusable; nothing resolves unasked. `tests/b6q.test.ts` (24). Next: B6r.
      - [x] B6u **the epilogue's pages thirteen to nineteen** DONE 2026-11-17 (content; no engine change; no map change; not
            exported; built alongside B6r and B6v): seven more pages (`dialogue/a3_epilogue_wilds.ts`: the arcology and the town
            under it, the railway and its halts, the shore village, the hill mine, the dam and the river, the travelling caravan,
            the eastern wastes), each a still and a short text in several versions by what the player did and the end reached,
            shown only if the player met it, with short lines for the people of each place and its word on the player; pages that
            read an optional earlier slice show its lines only when it was played. The pass also finished B6t (a still's people
            never depend on the end; two pages made to agree with the first pages). `tests/b6u.test.ts` (12). Next: B6r, B6v, B6w.
      - [x] B6v **the epilogue's last eight pages** DONE 2026-11-17 (content; no engine change; no map change; not exported;
            built alongside B6t and B6u): a page for each companion by where their life went, and a closing page
            (`dialogue/a3_epilogue_people.ts`), each a still and a short text in several versions by what the player did and the
            end reached, shown only for companions the player met, with short lines for what was between them and their last
            evening. `tests/b6v.test.ts` (11). Next: B6r, B6w.
      - [x] B6r **the ends played out** DONE 2026-11-17 (content; no engine change; not exported; not committed): what happens
            after the last choice, for every way it can go (`dialogue/a3_ends.ts`: five conversations, every node with a return
            line, all seven companions speak), each ending in the closing pages and the credits; three fights, each with a way
            round it; companions leaving where the choice breaks their line; nothing resolves unasked and every beat can be
            left and resumed. Seven new background people, placements and triggers on the last room and the square above (both
            generators first confirmed to reproduce the committed maps); two earlier pages and one line made to agree with the
            new scenes. `tests/b6r.test.ts` (32). Next: B6w.
      - [x] B6w **the ending playtests and the no-lockout proof: Act 3 complete** DONE 2026-11-17 (tests; three small content fixes;
            no engine change; not exported; not committed): every ending played headless from the earliest Act 3 save through the
            act's own scenes to the named save before the final climb, then from the loaded save through its climax and every closing
            page to the credits, on a thorough game and on the worst plausible one, every route and failed check, a save at every
            beat; the "no ending locked out by earlier choices" promise checked key by key (one gap found in one rare history,
            reported in the story notes); no conversation in the game that cannot be left; every flag read is written.
            `tests/b6w.test.ts` (16), `tests/b6w_routes.test.ts` (22 + 1 known gap), `tests/b6w_fixture.ts`. Next: B7.
- [ ] B7 **Systemic depth + presentation**: ruins templates, bounty/gig templates, rare encounters, music
      and ambience, title art, menus, credits, settings, tips.
- [ ] B8 **Balance, performance, deploy**: economy sim pass, difficulty, accessibility, Android perf
      budget verified, Pages deploy, v1 tag. (Now BUILD_PLAN P13: the release is the Android app, not Pages.)

### Content tracker (spoiler-free counts; update as slices land)
| Area | Maps | NPCs | Dialogues | Quests | Status |
|---|---|---|---|---|---|
| Cistern 9 | 2/2 | 10/10 | 10/10 | 1/1 | playable; shaft + door routes |
| Shale | 1/1 | 16/16 | 16/16 | 3/5 | playable; arrival, Tribute Day, the first name |
| Rust Dogs camp | 1/1 | 13/13 | 13/13 | 2/2 | playable; The Paper, Teo |
| Tollhouse 9 | 1/1 | 11/11 | 13/13 | 2/2 | playable; six ways through |
| Signal Hill | 1/1 | 3/3 | 7/7 | 2/2 | playable; relay, voice, gully |
| Dry Wells | 1/1 | 6/6 | 13/13 | 2/2 | playable; the Act 1 finale, the family |
| Act 1 wilds | 5/5 | 15/15 | 17/17 | 2/2 | playable; ten road encounters, discoveries on foot, hunting and traps, the windpumps, the wreck, the orchard |
| Meridian | 13/14 | 142/145 | 250/255 | 32/33 | the gate, the Precinct, Old Market, the Sink, Lantern Row, the Stacks (three floors), Bridgeward, the Crown, the Archive Spire (the close and landing ninety-one), the Court of Accounts and the Dead Ring written; the Docks across the dry river written (B5b, Carrick: the Line's end, the tide boat's and the barges' landing, the district's line and two side lines); the Loop joins six stops (one outside the Wall), stairs the Sink, the chain Bridgeward, the invitation car the Crown, a lane the Spire close, the gate road the Ring, the river road and the quay tram the Docks, and every board answers NO BRIDGE. Loose ends: Unity sites for the Spire close, the Ring and the Docks (P10 place build); vehicle travel reading the buggy flag (P12); the Spire beat's end now opens beat 16 (B4a) |
| Halcyon/Skirts | 6/6 | 49/40 | 98/55 | 13/12 | the Skirts written (B4a): the town under the arcology and a gallery under its pit; the Line's last stop; beat 16 opened; the seventh companion joins here. Halcyon written (B4b): the top station and gate, the gardens and terraces, the Clinic floors, the Board's floor, the works; beat 16 inside and the offer; the Contract, the Leash, the Long-Lived; four side quests; Kes inside. Loose ends: Unity place builds and export (P10); the Long Night's envoy reading the offer (B5d hook, not wired) |
| Act 2 wilds | 28/28 | 137/137 | 322/322 | 28/28 | Ninebridge, Openfield, the Sump and Cistern 4 playable; the Rail Corridor written (B5a): Four Ways, both halts, Yard Nine and Kettle Cut, the Line ridden from every stop, the rail bandits' line and four side lines; the Drowned Shore written (B5b): Gull Stilts, the Rigs, Blackcap and the dike road, the tide boat, the shore's line, two side lines and the dives in three bands; the Teeth mines and the Northern Wet written (B5c): Number Four and its old level, Sawtown, Ashby Dam and its gallery, Low Landing, two roadside maps, the barges from every river stop, the north track, the ropeway, the mines' line and the Wet's line and three side lines, activities in bands; the Ashlands and the Long Night written (B5d): Spindle, Kelso and its hall, Pemberton, Saddleback and a roadside map, the remnant machines on the glass, the Ashlands' line and two side lines, picking runs in bands, the act's alliance at Openfield and a side line on the Line. Act 2's wilds complete in content (counts approximate; Meridian's Docks are counted under Meridian) |
| Act 3/endings | 0/1 (+5 reused; +6 with Act 3 placements) | 21 | 43/~50 (+2 Court cases) | 10/10 skeletons (3 side quests and 1 critical quest playable) | B6a: the act's groundwork (shared conditions, quest skeletons, papers, events, the shared test fixture); B6b: the Precinct and the Court in Act 3 (a courier, two wardens, a side quest with eight answers, two Court cases); B6d: Signal Hill in Act 3 (a side quest with six routes and four ends, a letter by post); B6c: the road home (three rides offered by post and the player's own buggy, five road encounters with one more ride among them, five people, sixteen letters); B6e: Shale in Act 3 (a side quest with seven routes and five ends, four people); B6n: the last night before the final climb (a fire on the Spire close, four companions' last conversations); B6o: the same fire, the other three companions' last conversations, and one quarrel between two companions in the home hamlet; B6f: Knock in Act 3 (the home hamlet's people, the newcomers camped by the stand, the Grille; nine people, fifteen conversations); B6g: Knock at night (the night visitors and the guild's people written in full: seven conversations, a side quest with four ends, one world event, one paper) |
| Companions | — | 7/7 | 0/7 arcs | 0/7 | Tamsin, Wren, Ilya, Odile, Ash, Nine can join; Kes joins in the Skirts (B4a, with her arc and quest); arcs later |
| Factions joinable | — | — | — | 0/9 | design pending |

## 4. Conventions and tools (keep current)
- Engine `src/engine/**`; content `src/content/**` (typed data; adding content never needs engine changes).
- Content registry `src/content/index.ts`; validator `scripts/validate.ts` → `src/engine/data/validate.ts`
  (every cross-reference, map walkability, build coverage via `content/rules/builds.ts`).
- Narrative data language: `world/logic.ts` (`Cond`/`Effect`), dialogue `dialogue/dialogue.ts`, quests
  `quest/quest.ts` (state-based objectives + `routes` for coverage), frontier systems `world/frontier.ts`
  (news, standing, leads/conclusions, scheduled events), chrome `stats/chrome.ts`, travel `world/travel.ts`,
  settlement types `world/settlementTypes.ts`, outfits `data/outfits.ts` + `data/garments.ts`.
- Humans: MakeHuman CC0 + community packs → `tools/mh/fetch_makehuman.sh`, `tools/mh/fetch_community.sh`,
  `python3 -I tools/mh/build_human.py <mh_data> public/assets/human <community_root>` (garments are lazy
  per-piece files under `public/assets/human/proxy/`), **then `npm run decimate`** (iso LOD indices; the
  runtime falls back to full meshes if they are missing). Credits in `docs/CREDITS.md`.
- Perf: `node tools/qa/bench.cjs <low|medium|high>` → numbers into `docs/PERF.md` before/after any perf change.
- Tests `tests/*.test.ts` (vitest). Scripted playthroughs: `tests/ch1.test.ts` pattern (`talk()` helper).
- QA renders: `tools/qa/*.cjs` (Playwright against the dev server; see file headers). Dev helpers on
  `window.SF` and `window.game` (see `src/main.ts`).
- Save format versioned in `src/engine/save/migrations.ts` (bump + migrate on any GameState change).

## 5. Half-finished work
(none) — the machine from the pan is not yet modelled in Shale's yard when it is sent there (flags and talk only);
add a conditional prop placement when props take `if` (A4 backlog).
## 6. History (compressed; details in git log)
M0 foundations · M1 systems I (stats, creation, inventory, combat, AI, audio) · M1.10 realistic humans
(MakeHuman pipeline, skin/hair/beard work, ancestry presets, haircuts as cards, community packs) ·
G1–G5 research-driven design + dialogue/quest engines + Cistern 9 opening · F1–F5 frontier systems + field
notebook UI · W1–W5 worldbuilding (cities, chrome, settlement types, world map/travel) + NPC variance
(layered garments, outfit roles, cloth shader, merged low-LOD clothes).
Engine polish backlog: tall interior walls hide a lot (consider wall fade); bundle ~1.1 MB (split later, PERF.md);
derive gossip road days from the world map in B2; draw calls over the mobile budget on crowded maps (Shale ~200,
Ninebridge ~265 at 25 people) — merge extras into instanced low-LOD figures or cap crowds by quality setting (B8).
Content backlog: templated gigs (couriers/bounties/rescues from a generator) and a notebook gig tab — the Broker's
board is five authored gigs for now (B3.5); an NPC handing over what sits in a container needs a `container` effect
(Hesk works round it with the engine's `unlocked:<map>/<container>` flag).

## 7. Notes for owner (how to run/test)
- Run locally: `npm install` then `npm run dev`, open the printed URL (add `?dev` on a deployed build for
  the DEV console).
- Deploy: add `tools/ci/pages.yml` as `.github/workflows/pages.yml` via the GitHub web UI; Settings → Pages →
  Source: GitHub Actions. It deploys `main` to `/second-face/` and the newest `act1-test-*` branch to `/second-face/act1/`
  (details in `docs/PLAYTEST.md`).
