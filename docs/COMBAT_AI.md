# Enemy combat AI: what is wrong, what it has to be, how it is proven

The owner, 2026-12-29: "enemy combat ai is hugely important. you cannot gloss over this." And earlier (CLAUDE.md §2): combat to the standard of the leading turn-based RPGs, with "an AI that uses all of it by type and never plays stupid".
`COMBAT.md` D1 to D5 said **done**. They are not: they say what the code can do, and the audit below read what opponents do with it. **This page stands over those rows.** Status: designed, nothing built (the build is paused).

## 1. The audit (2026-12-29, by reading `Core/Combat/Ai.cs`, `Archetypes.cs`, the content and the tests of `wip/next4-b10`; no fights were run for it)
| | Found | Where |
|---|---|---|
| A1 | **No plan for a turn.** One action is picked at a time and all is weighed afresh after it. Two scorers on two scales ("position", "close in") can want opposite spots, so somebody walks there and back until the points are gone (V215) | `Choose`, `Decide`, `Eval`, `CloseIn` |
| A2 | **A turn is undervalued.** A spot counts one attack from it, however many the points left allow; "shoot, then back behind the wall" is never weighed as one thing, only patched by a penalty and two hard rules | `Eval`, `LockIn`, the hard rules |
| A3 | **Hardly any teamwork.** At every setting they patch up and cover their wounded and their leader. Attacking together (`Coordinate`) is on at the hard setting only, and there it means a quarter more worth for a shared target and a little more for pinning. Nobody holds a spot for himself, nobody goes round while another pins, on purpose. Opponents near each other keep apart or together by a rule of distance | `CombatDifficulty`, `Value` |
| A4 | **Tools nobody has.** Of 566 people in the content none carries a grenade, a fire bottle or smoke. The code for throwing them never runs in the game; the test squads carry them, so its tests pass. 39 of 233 armed people carry anything that heals, food and water counted | `npcs.json`, `CombatArena.Squad` |
| A5 | **Moves they never make.** Shove, hold, disarm, charge, ambush and hiding exist for the player's side and are not in the AI | `Ai.cs` |
| A6 | **Kinds that are not in the game.** Eight ways of fighting are written; by role, faction and team the content's people use the guard, raider, warden, plain fighter and civilian ones. Nobody maps to the animal or the machine: **the three machines the game has are taken for people of their faction**, with a person's nerve, so they can take fright and give up, and cannot be hacked as machines | `Archetypes.OfDef` |
| A7 | **Kinds are only weights.** Within a group everybody of one kind weighs things alike; there is no marksman, rusher, medic or holder by role, only by weapon. **Who somebody is hardly counts:** all 233 armed people have a courage of their own (20 to 95), and it moves only their nerve; skills move only the odds; 61 have the same attributes, skills and courage as somebody else | `Archetypes.Profiles` |
| A8 | **Forty spots, sampled evenly.** Where more can be reached the best one may not be looked at (cover first, then every so many) | `Candidates` |
| A9 | **The story setting plays worse by picking the second best choice** three times in ten, whatever that is, instead of by simpler tactics | `Noise` |
| A10 | **The tests ask the wrong thing.** A turn counts as wasted only if nothing at all was done: walking to and fro passes. The behaviour is tested on invented squads; the story's real fights are tested only for who wins and how hurt | `CheckTurnEnd`, `FightsTests` |
| A11 | **Arms and aim follow the person only in part.** Aim does differ (15 to 75 over 185 people, the middle 52 for wardens, 35 for Rust Dogs), but one skill serves all ten guns; 48 of 233 have no skill written for what they hold; two have a second weapon; three kinds of gun arm 34 of 36 wardens and all 26 of the Concern's | `npcs.json`, `Rules.Breakdown` |

**What is sound and stays:** a fighter knows only what it has seen or last saw, not where everybody is; cover, flanks, height, held shots along a way, fire and the odds are weighed by the game's own rules; nobody shoots through or throws onto his own; nerve, flight and
surrender; the same seed plays the same; a decision takes about 1 ms on the session's machine, so there is room for much more thinking (150 ms are allowed).

## 2. What the leading games do
- **Divinity: Original Sin 2** left scripts for an AI that works out the best way to hurt the player and knows what its throw will set off ([PC Gamer](https://www.pcgamer.com/uk/the-making-of-divinity-original-sin-2)); Larian replaced it during early access with an
  "AI 2.0" ([Prima Games](https://primagames.com/news/divinity-original-sin-2-patch-adds-devious-ai-2-0-system)): it was worth doing twice there too.
- **Gears Tactics** gives the enemies goals by a planner, lets each unit spend its points by its kind, and orders all of it so that nobody's move spoils another's (the one leaving the cover goes before the one taking it); it plans again only from the point where the player
  breaks in; it groups moves so that the player can follow them ([Game Developer](https://www.gamedeveloper.com/design/how-ai-helps-achieve-tactical-clarity-in-gears-tactics), a summary by a third party of the makers' talk).
- **The known cure for dithering** is to judge an action by the whole turn it is part of and to carry the chosen turn through ([GameDev.net](https://gamedev.net/forums/topic/718200-how-to-evaluate-chained-actions-in-turn-based-ai-without-duplicating-logic), a forum, not a study).
- **BATTLETECH** decides by a tree of behaviours that cascades down to a set of orders ([its AI engineer](https://blather-rinse-repeat.blogspot.com/2024/01/battletech-ai-part-2-behavior-trees.html)), and weighs places by adding up factors laid over the map
  ([same author](https://dave-lecompte.gitbook.io/gamedev-book/ai/ai-influence-maps)).
- **XCOM 2** orders behaviours by priority too. A modder who rewrote them calls it a very binary list, where the first thing that can be used is used, and says most enemies hardly look at cover ([Steam](https://steamcommunity.com/workshop/filedetails/discussion/793861140/282992646973104300)). So: a ladder
  to narrow the choice, a score to make it, not a ladder alone.
- **Baldur's Gate 3** gives its fighters archetypes, files of modifiers over one common base ([a mod's documentation](https://www.nexusmods.com/baldursgate3/mods/4351?tab=docs)).
- Not found: how Baldur's Gate 3 or XCOM 2 score a choice, from their makers. Nothing here claims it. What is ours: training as the limit of what somebody knows, temper from the person's own sheet, and thinking again from the step that changed.

## 3. What it has to be
The owner, 2026-12-29: "enemy ai must be heterogeneous reflecting the nature of the character involved in combat and must be intelligently designed with hierarchical/cascading logic that is coherent and realistic and aligned with combat ai design in other leading turn based games".
In one sentence: **who somebody is decides what they want and what they know how to do; a ladder of questions decides what kind of turn it is; a score decides which turn of that kind is best.**

### 3a. Nature: who is fighting (made when the fight begins, from the person)
Five layers, each narrowing or bending the one above. A lower layer never gives what a higher one rules out (no machine takes fright, no clerk knows how to pin a street because he is brave).
| Layer | From | Decides |
|---|---|---|
| 1. Kind | person, machine, animal | what is possible at all: fear, talk, tools, giving up |
| 2. Group | faction, trade, home (`WORLD.md`) | what a fight is for, the usual way of fighting, how closely they work together, what they will not do |
| 3. Training | skills, perks, level | **which tactics they know and how far they think**: instinct · untrained (shoot, hide, run) · practised (cover, flank, hold a shot) · professional (pin and move, trade places, think a turn ahead) |
| 4. Temper | courage, attributes, and for the 80 of `CAST.md` their sheet: want, tie, contradiction | risk, cruelty, greed, patience, loyalty; when they break and into what: flight, giving up, freezing, rage |
| 5. This fight | wounds, who fell, what they saw, what they hold against the player | bends the rest for as long as its cause lasts |
The weapon and the body choose the job within that (marksman, rusher, holder, flanker, medic, thrower, giver of orders). A person's habits are their own and the same in every fight, so that they can be learned; nothing is rolled afresh each time.

**Groups (first draft, from what `WORLD.md` says of them):**
| Group | A fight is for | How they fight | How it can be used against them |
|---|---|---|---|
| Rust Dogs | taking, not dying for it | loud, from several sides, fire bottles, onto the wounded | scatter when the loud one falls; can be bought off |
| Wardens | the rule, alive where possible | warn, pin, move in pairs, arrest | go by the book, so they can be foreseen; do not follow past their line |
| Tollmen | cargo and road; a fight is a cost | hold, keep their distance, fall back on the cargo, offer terms | stop when it costs more than it saves |
| The Concern's security | the contract | the best kit, linked: what one sees all see | cut the link and each is alone |
| The Tenured | being seen to win | pick one opponent, fine chrome, leave the rest to servants | let themselves be provoked and drawn away |
| Gilt | the thrill | chrome used too much, showing off | Drift; run when it truly hurts |
| Pale | no chrome, ever | near, quiet, from ambush, the most chromed first | whom they go for is known beforehand |
| Rustmouths | salvage | after gear, disarm, strip the fallen | stop for loot in the middle of it |
| Saints of Static | what they hear | together at a signal, holding shots towards sounds | noise leads them astray |
| Wheel | kin | on the move, hit and away | come back for their own at any price |
| Towns and militia | home | know the ground, hold doors; nerve very uneven | the frightened go first and take others along |
| Choir, Menders, passers-by | not being here | hide, run, tend the wounded, give up | no threat unless cornered |
| Machines | the programme | no fear, no bluff, exact, the same answer to the same thing | can be hacked, led, foreseen |
Animals get theirs with the open world's; none fight today. Nobody is only their group: among the same raiders one likes it, one freezes, one old shot stays back, one is looking for the way out.

### 3b. The ladder: how a turn is decided (each answer limits the next question)
1. **Body.** Burning, choking, held, bleeding out: what must be done now?
2. **Will.** Do I still want to be in this? By temper and kind: stay, fall back, run, give up, freeze, lose the head.
3. **The side's intent.** Press, hold, go round, fall back, guard somebody, take alive, win time, break off. Set by whoever gives the orders, by the group's way and the fight's aim; without orders each has only their own.
4. **My job in it.** Pin, go round, hold this door, finish that one, bring him out. Taken from the side's common board, so that two do not do the same and nobody takes another's spot. Turns come mixed with the player's, so the board is renewed at each of the side's turns.
5. **The turn.** All whole turns that do this job, with the tactics this person knows (act, walk, act, end, in any order the points allow), by one score whose weights are the person's nature. The best is taken.
6. **Sense.** The hard rules: never through one's own, never into fire without cause, never a turn that achieves nothing. Excused only by a state that shows (panic, rage).
7. **Carry it through.** Thought over again only when something has changed, **and from the step it touches**: the way is shut: 5; the one I pinned is down: 4; the giver of orders falls: 3; I am badly hurt: 2; I burn: 1.
An answer stands until its cause is gone, so nobody changes their mind to and fro. Each turn writes down its chain ("hurt, stays; hold; pins the door; from the wall; two shots"): the tests read it, faults are found by it, and the player's short calls come from it.

### 3c. The same scene, different people
The player stands behind a car, a friend lies bleeding in the open.
| | What they do | Why (the step that decides) |
|---|---|---|
| Rust Dog who likes it | goes for the friend to draw the player out | temper (4), job: bait |
| Rust Dog, nineteen, first fight | fires too early from too far, then runs when the next one falls | training (untrained), will (2) |
| Two wardens | one pins the car, the other goes round, both call to give up | intent: take alive (3), jobs (4) |
| Tollman | closes the way to the cargo and offers to stop | what a fight is for (group) |
| Pale | leaves the friend, goes for whoever has the most chrome | group |
| Machine | takes the best odds, every time, afraid of nothing | kind |

### 3d. For all of them
- **Tools and moves** the player has, for those who would have them: throwables, smoke, dressings, shove, hold, disarm, charge, ambush; few early, more later, within `BALANCE.md`'s budget; what is not used is found on them (`ITEMS.md`). A movement new to a kind of person passes the people's gate.
- **Fair:** nobody knows what they have not seen, heard or been told. Difficulty is how well they work together, how many tools and the settings' numbers; **it never makes a person senseless or takes their nature away.** Today's random second-best choice goes.
- **Seen and understood:** who gives orders, a short call when somebody goes round or pins, the coming target as now; one line a turn at most.
- **The player's companions** on an automatic turn think by the same code, each by their own nature.
- **Building it:** natures are data in the content, so a new group or person needs no new code; the ladder's steps are separate pieces with tests of their own.

### 3e. Arms and aim: what somebody carries and how well they use it
The owner, 2026-12-29: "aim and proficiency with weapons and the types of weapons they have should vary based on npc's profile". It follows from the same five layers as the rest of them, never from a level alone.

**What they carry, and why them**
1. **What their group can get** and holds to be right (the table). 2. **Their trade and past:** a hunter's rifle, a butcher's blade, a deserter's carbine, a debt collector's pistol under the coat. 3. **Their body:** heavy arms need Brawn, a long shot needs Senses, a fast blade Reflex.
4. **Their job in the group:** no five people with the same gun, unless it is their nature to be issued one, and then they differ by job. 5. **The stage of the game** (`ITEMS.md` §4): good arms come later and with those who have earned or stolen them.
| Group | Arms | Aim and handling |
|---|---|---|
| Rust Dogs | whatever was taken: zip guns, sawn-offs, pipes, blades, fire bottles; one good gun, with the one who took it | poor and fast; dangerous near by, wasteful with rounds |
| Wardens | issued: carbines, pumps, pistols, smoke | steady, aimed, one after the other; keep to what they were taught |
| Tollmen | good and looked after: carbines, pumps by the cargo, a pistol with the clerk | even and patient; best at the range of a road |
| The Concern's security | the same clean line for all: SMGs, carbines, arc | trained and linked; weaker when the link is cut |
| The Tenured | a fine pistol or a sabre, one rare thing | very good at one thing, helpless without it |
| Gilt | showy pistols, blades, chrome | brilliant or careless, by the Drift |
| Pale | blades and heavy revolvers, nothing with a chip | near and sure; poor at a distance |
| Rustmouths | sledges, sawn-offs, tools | strong arms, rough aim |
| Wheel | short guns that can be used from a saddle, a hunting rifle | good on the move, poor when they must stand |
| Towns and militia | the hunting rifle, the old revolver, farm tools | from the best shot of the district to one who has never fired at a person |
| Choir, Menders, passers-by | what lay at hand | frightened; may not fire at all |
Only arms the game can already show in a hand (`ITEMS.md`: no new way of holding one).

**How well: four things instead of one number**
- **Aim** is the skill there is today: untrained 15 to 30, practised 35 to 50, professional 55 to 70, a master from 75 (start).
- **At home with it:** each person has one kind of arm they know best, some they can use, and the rest are strange to them (start: 0, -8, -18 to hit, and a point more to reload a strange one). So taking somebody's own gun away counts, and one who picks up a rifle from the ground
  is not a marksman. The same rule holds for companions; the player can use everything, and gets better with a kind by perks and teachers.
- **Steady under fire:** what being hurt, pinned or alone does to their aim, by courage and Grit. Two people of the same skill are not the same after the first hit.
- **Manner:** how they use it: waits for a sure shot or empties the magazine; goes for the legs, the body or the head; near or far; braces or fires from the hip; saves the last round or is caught empty.
Every one of these is a line in the odds the player already sees, with its reason, and shows on the person's card once learned by watching.

**A second arm** for those who would have one: a blade in the boot, a pistol under the coat. Somebody who is empty or disarmed then changes to it instead of to their fists.
**What is seen in the hand is what hits and what is found on them.** A better gun on somebody is a reason to go for them, within `ITEMS.md`'s stages.
**The balance:** people differ around the measure of the fight, not above it. The average aim and damage of a group stay on `BALANCE.md`'s line; a master among them is paid for by weaker ones beside them.

## 4. Proven, or not done
Limits marked (start) are first guesses, to be fixed before the new code is measured and not loosened after.
| | Measure | Limit |
|---|---|---|
| T1 | **Turns that achieve something**, in the story's real fights: harm, a pin, a better spot by the common score, a held shot, help, flight, an aim served. Counted first on the code as it is | with something possible, none achieved: 1 in 100 at most (start); to and fro: none |
| T2 | **How near to the best turn, by their own lights.** A slow search tries every turn this person knows how to make, by their aims and what they have seen; the chosen one is set against it. A frightened clerk who hides is not a fault | half of the turns at 95 % or more of the best, nine in ten at 80 % (start) |
| T3 | **New against old**, mirrored squads, both sides in turn | the new wins 60 % or more (start) |
| T4 | **Teamwork**: two or more work on one target, a pin and a flank in the same round | in at least half of the fights with three or more wardens; clearly less for street people |
| T5 | **The leader's fall shows**: teamwork before and after | falls by half at least (start) |
| T6 | **Tools and moves used** where they can be | each in at least one of twenty fights of those who have it; never twice in vain |
| T7 | **Forty set scenes** with the answers a good player would accept, written down before (two bunched behind a car, a friend bleeding in the open, one held at a door, the last one standing) | all |
| T8 | **The hard rules** as now, on the story's real people too | none broken |
| T9 | **Time** for a decision on the phone | 150 ms at most |
| T10 | **Seen**: ten whole fights in the game, from its own camera, turn by turn, with a written verdict for each opponent's turn: what was it for? | no turn without an answer |
| T11 | **Told apart blind.** Ten turns written down without names, four groups to choose from; the same for four people of one group | four in five right for groups, three in five for people (start) |
| T12 | **Told apart by count.** The same scenes given to every group: how much of what they do differs, pair by pair | a quarter at least (start); people of one group differ too, but less |
| T13 | **Coherent.** Every turn has its chain; no change of intent or job without a cause written down; the same person in the same scene does the same | none without |
| T14 | **True to kind and group:** no machine takes fright, no untrained person pins and flanks, no warden shoots one who has given up | none |
| T15 | **Arms fit the person:** everybody armed has a skill and a home for what they hold, and a cause for it written down | all 233 |
| T16 | **Arms and aim differ:** in each group of five or more, kinds of arm, and the spread of aim | at least three kinds or three jobs; 25 points between the best and the worst (start) |
| T17 | **It is felt:** the same scene, the same gun, a clerk, a raider and a warden: hits, rounds spent, distance kept, aim after a wound | each pair apart in two of the four at least (start) |
| T18 | **Balance held:** a fight's average aim and damage before and after | within 5 % of `BALANCE.md`'s line (start) |
| T19 | **The owner's hands** on the phone | their word |
Then every story fight is balanced again (`npm run fights`): its numbers so far came from weaker opponents and hold no longer.

## 5. The order of work
1. T1, T8 and T12 on the story's real people, on the code as it is: how bad and how alike. The forty scenes are written, with the answer of at least three natures to each.
2. Natures as data, arms and aim among them (§3e), with the ladder's steps in place; the machines set right. 3. The turn as one plan, with the slow search beside it (T2). V215's mend of 78e3208d goes, but for places that could not be reached.
4. The side's board and its giver of orders. 5. Tools and moves; who carries what. 6. The 80's own tempers, with their sheets of `CAST.md`; the calls. 7. T9 and T10 in the game. 8. Balance.
Steps 1 to 4 come before any other new work on the game's content; 5 goes with the weapons and loot (`ITEMS.md`), 6 with the characters. Effort: large, larger than without natures. Two groups come first, rough and whole (Rust Dogs and wardens, the first hour's kinds): if they
cannot be told apart in play the design is wrong and is changed before the others are made.
