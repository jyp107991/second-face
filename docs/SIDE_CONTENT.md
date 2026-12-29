# Side quests, activities and what they give: findings and a proposal (2026-12-29)

The owner asked: "what about quality of side quests/optional content, and peripheral activities and how they can reward you financially or skill wise?" **A proposal: not decided by the owner, not on the v1 list until they say so.** Numbers marked
(start) are first targets under `docs/BALANCE.md`.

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

## 3. Learning from people, books and practice
- **Teachers:** about 12 named people each teach one skill, five points, once, for a favour or for Tolls; what they ask suits who they are.
- **Manuals:** about 20, three points, once each, lying behind effort 3 or more.
- **Practice teaches moves, not points:** a grip from the pits, a snare from a hunter, a card-sharp's tell; at set steps of an activity and never by repeating it.
- All of it together at most a tenth of a player's skill points (about 45 of 450), so that nobody has to hunt for them and nothing can be ground out.

## 4. Activities
| Activity | Money | What else it gives | What keeps it in bounds |
|---|---|---|---|
| Dice | small to middling, rises with the table | reading people; losers talk | each purse is finite |
| Fight pits | middling, bets on oneself | an unarmed move at each step; fear and respect | injuries last |
| Hunting and snares | small | food, hides for armour, tracking | days between |
| Searching ruins | middling | materials, manuals, mods | refills slowly and less each time |
| Boards | steady, the floor under a poor player | standing with a place | fewer good papers the more are done |
| Crafting | saves more than it earns | mods, ammunition | parts |
| Salvage dives (new) | high for the risk | machine parts, the rarest materials | air; each wreck once |
| A home (new) | costs money | storage, bench, rest, people who come by | the great sink of the late game |
Each has a ladder of at least three named rivals or places, an end with a Unique, and one tie to a written quest. All of them together about 15 per cent of the income (start). Races, fishing and sketching wait until after v1.

## 5. Proven, or not done
`npm run econ` with dice, pits and dives in it, against the shares above; a test that nothing repeatable gives endless money or any skill; a test that every side quest has a prize of its own and leaves a mark; every side quest read by a critic who did
not write it, against §2, and the owner's or another person's word above that.
