# Side quests, activities and what they give: findings and design (2026-12-29)

The owner asked: "what about quality of side quests/optional content, and peripheral activities and how they can reward you financially or skill wise?" And then: "skills can be leveling up attributes/skills or teaching unique things"; "activities - what do you
suggest that is lore consistent". Taken as part of v1 from there; the activities of §4 are a suggestion the owner may change. Nothing is built. Numbers marked (start) are first targets under `docs/BALANCE.md`.

## 1. What is there today (game's branch; `docs/qa/economy.txt`)
- **104 side quests** (and 22 that carry the main story): 2 in Chapter One, 11 in Act 1, 80 in Act 2, 11 in Act 3. The middle one has five stages, four ways through and three endings. Ways: talk, barter and knowledge 62 per cent, tech 11, stealth 10,
  fight 7, survival 6, medicine 2.
- **Built with rules of their own:** dice (Dust), fight pits, camp with hunting and snares, 52 ruins to search, notice-board jobs (7 kinds, 18 boards), crafting, implants, letters. **In the design, and no system found for them:** races, fishing,
  salvage dives with an air meter, sketching, a home of one's own to improve.
- **Where the money comes from,** middle player, whole game: jobs from the boards about 37 per cent, quests 20, things found 17, the fallen 15, sales 10. The generated work pays nearly twice what the written work does. The report names no
  income from dice or pits.
- **Skills come from levels only.** Nothing in the content raises a skill; "training (pay for a skill, capped)" stands in `docs/DESIGN.md` §5 and was not built.
- Quality as writing has been judged only by the one who wrote it. No other person has played it.

## 2. Side quests
1. Each stands on one thing worth an evening: a person, a secret of the place, a choice with two defensible sides, or a rule of the game turned round. One that is only an errand gets a turn or goes.
2. Each leaves something that can be seen later: a person, a price, a door, a place changed.
3. Each has a prize that nothing else gives, named before the end where that is natural: a Unique or a Partner (`docs/ITEMS.md`), a lesson, a way in, a friend, a home, or real money. Never only Tolls and experience.
4. Act 1 gets more of them, about 20 (start), first by moving what fits from Act 2, which is overfull.
5. Pay by effort: an hour of a written quest gives more than an hour at the boards. Boards at most a quarter of the income, quests at least a third (start).

## 3. Two kinds of learning
**Raising** what the player already has:
- a skill: about 12 named teachers, five points each, once, for a favour or for Tolls; about 20 manuals, three points each, once, behind effort 3 or more; the first steps of an activity. Together at most a tenth of a player's skill
  points (about 45 of 450);
- an attribute: one point, rare: at most two in a playthrough (start), each at the end of something long, never for sale. An attribute moves health, action points and what one can say, so it is worth more than any gun.
**Teaching** something that no level and no perk gives: a technique, one at the last step of each activity and from about six people met in the world. It changes what the player can do, not a number, and has a cost or a limit.
Nothing learned can be ground out: every step gives once. All of it counts in the budget of `docs/BALANCE.md` §3.

## 4. Activities that belong to this world (`docs/WORLD.md`)
| Activity | Why it belongs here | What the player does | Money | What it teaches at the end |
|---|---|---|---|---|
| **Machine hunting** (new) | machines still follow orders nobody alive gave; a good controller is a dowry | track hounds, kites and sleeping wardens; destroy them, trap them, or shut them down whole for more | high | shut a machine down by hand, for a turn |
| **Buying debts** (new) | debts are sacred; the Tollmen made them the frontier's law | buy a debt cheap, then collect, sell on, forge or forgive it; people remember which | high, with a price in standing | call in one favour in every settlement |
| **Reveries** (new) | recorded lives, sold in Lantern Row | buy, record and sell memories; live through somebody else's skill | middling | borrow a master's skill for one scene, for Drift |
| **Riding the grid** (new) | each city runs on its own grid; riding the Ledger's is a crime | get in, take what a broker pays for, get out before the trace closes | high, with a bounty behind it | blind the cameras and wardens near by for a turn |
| **Listening** (new) | the Mesh is dead, radios are not | tune old sets from high places, cross two bearings, find where a signal still comes from | small; the finds are the pay | hear trouble on the road before it sees you |
| **The mender's table** (new) | back-street surgeons, a trade with a code | diagnose, choose what to risk, with what is on the shelf | middling | fit chrome with less Drift; raise a fallen friend with more life |
| **Duels in the Crown** (new) | the Tenured fight for sport above people who fight to eat | blades, to first blood, with a wager and a room to win over | high | answer a parried blow with one of one's own |
| **Carrying trade** (new) | towns lack what the next one has; news is slow | buy, choose a road and an escort, sell; prices follow what has happened | middling to high | know the prices of a town before going there |
| **Fight pits** (built) | Lantern Row and the Skirts | unarmed, bets on oneself | middling | throw somebody who misses |
| **Dice** (built) | every saloon | push one's luck against people with habits | small to middling | see once in a talk what the other wants most |
| **Hunting and snares** (built) | food is not certain | track, set, come back | small; food and hides | set a snare in a fight |
| **Ruins, boards, crafting** (built) | salvage is what everybody lives on | search, carry, make | steady | mods and ammunition of one's own |
- Each of the four families has at least two: fighting (machines, duels, pits), shadow (grid, debts by theft, ruins), craft (the mender's table, listening, machines, crafting), talk (debts, trade, dice).
- Each has a ladder of three or more named people or places, an end with a Unique, one tie to a written quest, and a brake: finite purses, injuries, bounties, Drift, days between. All together about 15 per cent of the income (start).
- They stand on what exists: fights, talk, checks, the map, camp. Riding the grid needs one new screen. No new way of moving, so the people's gate stays shut.
- Order: machine hunting, debts, reveries, the grid (they say most about this world); then the mender's table, listening, duels, trade.
- Left until after v1: races, fishing, sketching, and salvage dives (they need swimming). A home of one's own stays in as the place all this comes back to.

## 5. Proven, or not done
`npm run econ` with every activity in it, against the shares above; a test that nothing repeatable gives endless money or any skill; a test that every side quest has a prize of its own and leaves a mark; every side quest read by a critic who did
not write it, against §2, and the owner's or another person's word above that.
