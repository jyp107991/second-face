# Balanced power: the rule over levels, loot, perks, implants, companions and enemies (owner, 2026-12-29, binding)

The owner: "it is not just more power later, it is about balancing power scaling". Part of v1. Written while the build is paused; nothing new here is built. Numbers marked (start) are first targets; the simulator settles them.

## 1. What is there today (`docs/DESIGN.md` §3.5, §3.6)
- Health = 15 + 2 x Brawn + 3 x Grit + Grit/2 a level. Skill past 30 adds one per cent of damage a point, on both sides. Levels: 5 at the end of Chapter One, 12 at the end of Act 1, 20 at the end of Act 2, 26 to 30 at the end.
- Places have a level of their own and never follow the player. `npm run fights` plays every story fight with a party of the level at which the player gets there: none unwinnable, no stalemates, the late large ones cost 12 to 45 per
  cent of the party's health.
- **Missing:** nothing adds up all the sources of power. By hand, from the end of Chapter One to the finale: a weapon from 2.2 to 6.0 damage an AP and a skill from 45 to 100 make about four times the damage; what an opponent can take
  rises about 3.7 times (health 50 to 165, armour from a duster to a riot vest). So levels and guns alone are about level, and **every perk, implant, companion and synergy comes on top**: a few that multiply each other would make the last
  third of the game trivial. This is the usual way such games break, and the drafts of `docs/ITEMS.md` would have done it.

## 2. What balance means here
The player grows against the world they have already seen, and stays tested by what lies in front of them.
- **What is held steady is how a fight feels, not the numbers.** On Normal, with a party of the place's stage and ordinary gear (start):
| Fight | Rounds | Costs the party's health |
|---|---|---|
| Skirmish | 2 to 3 | 5 to 20 per cent |
| Story fight | 3 to 5 | 15 to 40 |
| Hard, by choice | 4 to 6 | 35 to 60 |
| Boss | 5 to 8 | 40 to 70, and can be lost |
- **It breathes.** A strong find gives a stretch of ease that is felt; the next stage answers it. Never a flat line, never a wall: from one story fight to the next the cost may not jump by more than 15 points (start).

## 3. The budget
- Growth over the game comes about 40 per cent from levels and skills, 35 from gear, 25 from perks, implants and synergies (start). No one source carries more than half, so a poor find or an odd perk never ruins a game.
- **Bonuses of one kind add up; only different kinds multiply;** and all that depends on a condition (burning, from hiding, low health) together at most doubles a blow (start).
- Turns are the strongest thing in a turn-based fight: extra AP, extra attacks and turns taken from others have one common limit a round, and nothing gives back more AP than it costs.
- Armour, dodging and critical chance have a ceiling short of certainty.
- **What is strong costs something to use:** rare rounds, noise, wear, weight, Drift, money, a turn to prepare.

## 4. Between players
- The best build that can be made is at most half as strong again as an ordinary one of the same level, and a careless one at least four fifths of it (start): clever play is rewarded, nobody is punished for not reading a guide.
- **Main story only, or everything:** the first is hard and can be won, the second is easier and never empty. Optional places pay sideways (new tools) more than upward, and the late ones have a late stage.
- The four families of `docs/PLAYSTYLES.md` finish the same content at about the same cost; the cost is of another kind (health, supplies, time, favours).
- Difficulty settings change how well opponents aim, hit and think, never their health or the loot.

## 5. Opponents answer
Every strong thing a player can do meets somebody who makes it costly, never useless: smoke against marksmen, spread-out groups against blasts, lights and hounds against sneaking, plate against small arms, somebody who will not be talked
to. They come in after the player has had the thing for a while, not before.

## 6. Checks outside fights
The same holds for skills: a specialist passes most of what their stage asks and not all of it, somebody half-trained about half, and difficulty rises with the stage. Most checks sit at 40 to 45 from first to last act today, which a
specialist outgrows early; they are set again by stage.

## 7. Proven, or not done
1. A script adds up every source of power by stage for the eight builds and shows the shares of §3.
2. `npm run fights` holds the table of §2 for every fight, by stage, with: ordinary gear, the best that can be had, the worst; the main story only, and everything; alone and with companions.
3. A search tries combinations of items, perks and implants for the strongest; whatever breaks the limit of §4 is changed at its source.
4. `npm run econ`: what is strong stays paid for; ammunition, healing and repairs matter to the last act.
5. Played by hand at each stage: a simulator measures cost, not fun.
Every later change to an item, perk, implant or opponent runs 1 to 3 again.
