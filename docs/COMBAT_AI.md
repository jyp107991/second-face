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
| A6 | **Kinds that are not in the game.** Eight ways of fighting are written; by role, faction and team the content's people use the guard, raider, warden, plain fighter and civilian ones. Nobody maps to the animal or the machine | `Archetypes.OfDef` |
| A7 | **Kinds are only weights.** Within a group everybody of one kind weighs things alike; there is no marksman, rusher, medic or holder by role, only by weapon | `Archetypes.Profiles` |
| A8 | **Forty spots, sampled evenly.** Where more can be reached the best one may not be looked at (cover first, then every so many) | `Candidates` |
| A9 | **The story setting plays worse by picking the second best choice** three times in ten, whatever that is, instead of by simpler tactics | `Noise` |
| A10 | **The tests ask the wrong thing.** A turn counts as wasted only if nothing at all was done: walking to and fro passes. The behaviour is tested on invented squads; the story's real fights are tested only for who wins and how hurt | `CheckTurnEnd`, `FightsTests` |

**What is sound and stays:** a fighter knows only what it has seen or last saw, not where everybody is; cover, flanks, height, held shots along a way, fire and the odds are weighed by the game's own rules; nobody shoots through or throws onto his own; nerve, flight and
surrender; the same seed plays the same; a decision takes about 1 ms on the session's machine, so there is room for much more thinking (150 ms are allowed).

## 2. What the leading games do
- **Divinity: Original Sin 2** left scripts for an AI that works out the best way to hurt the player and knows what its throw will set off ([PC Gamer](https://www.pcgamer.com/uk/the-making-of-divinity-original-sin-2)); Larian replaced it during early access with an
  "AI 2.0" ([Prima Games](https://primagames.com/news/divinity-original-sin-2-patch-adds-devious-ai-2-0-system)): it was worth doing twice there too.
- **Gears Tactics** gives the enemies goals by a planner, lets each unit spend its points by its kind, and orders all of it so that nobody's move spoils another's (the one leaving the cover goes before the one taking it); it plans again only from the point where the player
  breaks in; it groups moves so that the player can follow them ([Game Developer](https://www.gamedeveloper.com/design/how-ai-helps-achieve-tactical-clarity-in-gears-tactics), a summary by a third party of the makers' talk).
- **The known cure for dithering** is to judge an action by the whole turn it is part of and to carry the chosen turn through ([GameDev.net](https://gamedev.net/forums/topic/718200-how-to-evaluate-chained-actions-in-turn-based-ai-without-duplicating-logic), a forum, not a study).
- Not found: how Baldur's Gate 3 or XCOM 2 score their choices, from their makers. Nothing here claims it.

## 3. What it has to be
1. **One turn, one plan.** The turn is chosen whole: act, walk, act, end, in any order the points allow (shoot and go behind the wall; go round, then shoot twice; pin, then hold). Every plan is judged by one score, where the fighter and the fight stand at its end. It is
   carried out, and thought over again only when something has changed: somebody falls, appears or gives up, a held shot lands, the way is shut, the odds are no longer what they were. A place that could not be reached is not tried again that turn.
2. **A side that fights together, at every setting.** Turns come mixed with the player's, so the side keeps a common board, renewed at each of its turns: whom we go for, who pins, who goes round, who holds which spot, who looks after the wounded. How well by who they are:
   wardens closely, guards around what they guard, raiders loosely behind their leader, people of the street hardly. **Somebody gives the orders: when that one falls the board is gone** for a round or for good, and the player can bring that about.
3. **Roles in a group, each with a weakness to find.** Leader, marksman, rusher, holder, flanker, medic, thrower. A role is given by the person's skills and weapon, seen in how they stand, and answered in its own way (a marksman has to be reached, a holder has to be gone round, a rusher
   is met by a held shot). Three to six in a fight have at least two roles.
4. **They use what the player can use.** Shove, hold, disarm, charge, ambush; and throwables, smoke and dressings carried by those who would have them, few early and more later, within `BALANCE.md`'s budget; what is not used can be found on them (`ITEMS.md`). Fire and
   fuel that lie about are used by both sides. Any movement new to a kind of person passes the people's gate.
5. **Aims other than killing.** Hold a door, keep somebody from leaving, get away with something, win time, take alive: a fight's aim is content, and the plans are scored by it.
6. **Seen and understood.** The player can tell what they are up to: who gives orders, a short call when somebody goes round or pins, the coming target as now. No more than one line a turn, none that explains the rules.
7. **Fair.** Nobody knows what they have not seen or heard. No help by hidden dice. Difficulty is how much teamwork, how many tools and the numbers already in the settings; on the easiest they are simpler, never senseless.
8. **The player's companions on an automatic turn** think by the same code.

## 4. Proven, or not done
Limits marked (start) are first guesses, to be fixed before the new code is measured and not loosened after.
| | Measure | Limit |
|---|---|---|
| T1 | **Turns that achieve something**, in the story's real fights: harm, a pin, a better spot by the common score, a held shot, help, flight, an aim served. Counted first on the code as it is | with something possible, none achieved: 1 in 100 at most (start); to and fro: none |
| T2 | **How near to the best turn.** A slow search tries every turn there is; the chosen one is set against it | half of the turns at 95 % or more of the best, nine in ten at 80 % (start) |
| T3 | **New against old**, mirrored squads, both sides in turn | the new wins 60 % or more (start) |
| T4 | **Teamwork**: two or more work on one target, a pin and a flank in the same round | in at least half of the fights with three or more wardens; clearly less for street people |
| T5 | **The leader's fall shows**: teamwork before and after | falls by half at least (start) |
| T6 | **Tools and moves used** where they can be | each in at least one of twenty fights of those who have it; never twice in vain |
| T7 | **Forty set scenes** with the answers a good player would accept, written down before (two bunched behind a car, a friend bleeding in the open, one held at a door, the last one standing) | all |
| T8 | **The hard rules** as now, on the story's real people too | none broken |
| T9 | **Time** for a decision on the phone | 150 ms at most |
| T10 | **Seen**: ten whole fights in the game, from its own camera, turn by turn, with a written verdict for each opponent's turn: what was it for? | no turn without an answer |
| T11 | **The owner's hands** on the phone | their word |
Then every story fight is balanced again (`npm run fights`): its numbers so far came from weaker opponents and hold no longer.

## 5. The order of work
1. T1 and T8 on the story's real people, on the code as it is: how bad is it. The forty scenes are written.
2. The slow search (T2), which is also the first form of the turn as one plan; then the quick one that comes near it. V215's mend of 78e3208d goes, but for places that could not be reached.
3. The side's board and its giver of orders. 4. Roles, tools and moves; who carries what. 5. Aims, calls. 6. T9 and T10 in the game. 7. Balance.
Steps 1 to 3 come before any other new work on the game's content; 4 and 5 go with the weapons and loot (`ITEMS.md`), since they hand out the same things. Effort: large.
