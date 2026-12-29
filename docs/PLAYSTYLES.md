# Playstyles: the design (owner, 2026-12-29, binding)

The owner: "yes add the support for diverse playstyles too". Part of v1. Written while the build is paused; nothing of it is built. Numbers marked (start) are first targets.

## 1. What is there today (game's branch, v1.md V220)
- Eight reference builds (`docs/DESIGN.md` §3.8) and 64 perks; the content check only makes sure that each build gets through the main story.
- **Talking carries the quests.** Of 760 checks in conversations 42 per cent are Speech; Survival 14, Science 8, Mechanics 7, Stealth 6, Barter 6, Brawn, Reflex and Security 3 each, Medicine 2, Firearms and Explosives 1 each, Melee none.
- Of the quests' ways through, about a tenth are stealth and under a tenth fighting.

## 2. The rule
Whoever plays one way from the first hour to an ending meets the whole game, does different things from somebody who plays another way, and is never told by a quest that they chose wrong.
- **A way is something done in the world,** another path, scene, risk and consequence; not the same line with another skill's name on it.
- Every way gets the same experience, and a reward of the same worth that suits it (`docs/ITEMS.md` §5).
- No quest forces a fight, a sneak or a speech without another way; a failed try leads somewhere and does not end the quest.
- Mixed builds are normal: two half-skills open doors that one whole skill does not.

## 3. The four families and what each needs
| Family | Builds (DESIGN §3.8) | In quests | In fights | On the road | Weak where |
|---|---|---|---|---|---|
| **Fight** | Gunslinger, Bruiser | clear a place, guard, hunt, duel, frighten, break a way in; what a fighter notices | the strongest | ambushes, bounties | crowds of witnesses, debts, law |
| **Shadow** | Shadow | ways in unseen, theft, papers swapped, listening, sabotage, getting somebody out | first strike, traps, slipping away | scouting round trouble | open ground, machines that see |
| **Craft** | Technician, Survivor-Medic | mend, rewire, dose, read a machine or a wound, ride the grid, turn a warden | gadgets, machines, mending, hazards | salvage, shortcuts, camps | when hurried or without parts |
| **Talk** | Silver Tongue, Leader, Wildcard | bargain, lie, trade favours, set people against each other, bring somebody over | morale, surrender, companions | tolls, travellers, prices | machines, and people who cannot afford to listen |

## 4. Targets (start)
- Every main quest: a way for each of the four families. Every side quest: at least two families, and over all side quests each family has a way in at least six of ten.
- No skill above a quarter of all checks (Speech 42 per cent today); every skill, Melee included, is asked for outside fights in every act.
- Perks: each family has at least three to choose from at each step, one of which changes what the player does and not only a number.
- Items: the ten builds of `docs/ITEMS.md` §6 cover all four families, begun by the end of Act 1.
- At least one companion makes each family stronger, and one covers its weak side.
- Somebody who is no fighter has something worth doing on every turn of a fight.

## 5. What it costs the story
Nothing: plot, endings and what is revealed when stay. New ways lead to the outcomes that exist; a new flag only records which way was taken, so that people can remember it. The new lines are written together with the characters' pass
(`docs/CAST.md`), so that no conversation is rewritten twice.

## 6. Proven, or not done
1. A table of every quest against the four families, made by a script from the content; the targets of §4 are checks that fail the build.
2. The eight reference builds are run through the whole content by script: main story, every ending they qualify for, at least seven side quests in ten, each using its own main skill in at least half of its quests.
3. Four whole runs by script: with Speech at its lowest; killing nobody who can be spared; never sneaking; never touching a machine. All four reach an ending.
4. The fight simulator with each build at each stage (`docs/BALANCE.md` §7).
5. The first hour and one later quest played in the game once for each family, looked at by eye.

## 7. Order of work
The table of gaps; the main story's quests; perks; the side quests by act, with the characters' pass; the runs of §6 after each act.
