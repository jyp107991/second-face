# Side quests, activities and what they give: findings and design (2026-12-29)

The owner asked: "what about quality of side quests/optional content, and peripheral activities and how they can reward you financially or skill wise?" And then: "skills can be leveling up attributes/skills or teaching unique things"; "activities - what do you
suggest that is lore consistent". Taken as part of v1 from there; the activities of §4 are the second suggestion, not yet agreed. Nothing is built. Numbers marked (start) are first targets under `docs/BALANCE.md`.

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

## 4. Activities: fun first, and ours
The first list (machine hunting, reveries, riding the grid, the mender's table, listening, duels, trade, debts as a business) is **withdrawn**. The owner, 2026-12-29: "seems too derivative of fallout and cyberpunk, you have gone too hard on
lore consistency", thinking "solely around fallout and cyberpunks worlds rather than our own world and also from a players perspective what is fun/rewarding".
**Three questions, in this order, and one no is enough:**
1. Would a player do it a second time if it paid nothing? Say in one sentence what the fun is.
2. Is the reward something they would tell a friend about: a place that treats them differently, a move, a thing that is theirs? Not only Tolls or points.
3. Could it be lifted into Fallout or Cyberpunk without changing it? Then it is not ours.
The world gives an activity its rules and its flavour, never its reason. Few and good, each another kind of fun.

| Activity | The fun | What the player does | The reward | Only here because |
|---|---|---|---|---|
| **Being somebody else** | bluffing | take the name of somebody a town has only heard of; live up to it as people ask, from what the notebook holds; push it further or get out in time | doors, prices, jobs and secrets meant for another; names kept and worn again | no papers and no pictures; news walks |
| **The Ledger's court** | outwitting | the judge cannot be bribed or moved, only out-argued by its own rules, however absurd; find the rule nobody read | a fee, and **the rule stays changed for the whole city**, for the player and one day against them | a city run to the letter by a machine |
| **Standing for somebody** | fights with a twist | two people bring a quarrel to the square; hear both, choose whom to stand for, fight by that town's rules (one blow each, knee-deep in water, tied by a rope) | the town keeps to the result; a move learned from each champion beaten | disputes are settled by whoever is present |
| **Old orders** | working it out | watch a machine until it is clear which order it still follows, then use that: feed it, fool it, or give it another | a machine that now works for a town or for the player: a bridge, water, a guard at home | they never stopped, and nobody remembers why |
| **Glass sailing** | speed | race and roam the Glass Flats in a cart with a sail, by wind and nerve | a cart of one's own, faster ways across the land, a name among the crews | a plain of glass, always wind, hardly any fuel |
| **A place that fills with people** | seeing it grow | people helped along the way come to live there, each with something to offer | a cook, a teacher, a workshop, a doctor; evenings with something new to hear | everything else comes home to it |

- For v1: the first four and the place. Glass sailing is the most fun to look forward to and the dearest to build (a moving vehicle, somebody seated in it, animation under the people's gate): first after v1, unless the owner wants it sooner.
- The fight pits become "standing for somebody"; dice stay, with cheating and catching cheats; hunting, ruins, boards and crafting stay as they are. Debts are material for quests, not a business.
- What exists already: a trial with evidence and precedents, conclusions drawn in the notebook, gossip that travels, fights with rules of their own.
- **Rough first:** each is made in its plainest form and played for ten minutes by the owner before it is made properly. If it is not fun plain, it goes. The builder cannot judge fun.

## 5. Proven, or not done
`npm run econ` with every activity in it, against the shares above; a test that nothing repeatable gives endless money or any skill; a test that every side quest has a prize of its own and leaves a mark; every side quest read by a critic who did
not write it, against §2, and the owner's or another person's word above that.
