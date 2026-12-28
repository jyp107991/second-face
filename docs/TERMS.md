# TERMS: the words of the menus, the items and the rules

The owner's rule (2026-12-28, binding): menus, item categories and every other game term use the standard words of the genre,
consistently, everywhere. The models are BG3, Divinity: Original Sin 2, Wasteland 3, XCOM 2 and Cyberpunk 2077. The story's own
text (dialogue, journal entries, letters, item descriptions) keeps its voice; this file is not about it.

## Rules
1. **One thing, one word.** The word in the table below is used on every page, button, tip, perk and requirement.
2. **A label is a noun or a verb, not a sentence.** "Difficulty", not "How hard a fight is". Labels, buttons and tabs in Title Case.
3. **An effect is a number first.** "+5 Medicine", "−1 AP", "+10% hit chance". No image in place of the rule.
4. **A refusal says what is required.** "Requires Security 60% (you have 45%)." "Not enough AP."
5. **A message says what happened, in the past or as a state.** "Game saved." "Quest completed."
6. **No terms that belong to one other game** ("tagged skills", "karma", "V.A.T.S.", "Pip-").
7. British spelling. No em dash.
8. Labels must fit: measure them in the real font at the largest text size, or let the row wrap.

## The words
| Thing | Word | Never |
|---|---|---|
| Pages | Journal, Inventory, Character, Map, Settings | Notebook, Pack, You |
| Journal's tabs | Quests, Clues, Characters, Letters, Decisions | Leads, People |
| Two clues put together | Combine Clues; Conclusion | |
| Item categories | Weapons, Apparel, Consumables, Ammo, Materials, Documents, Quest Items, Misc | Wear, Aid, Papers, Other |
| An item's kind | Weapon, Apparel, Ammunition, Consumable, Tool, Implant, Material, Document, Quest Item, Misc | |
| Item actions | Equip, Unequip, Use, Read, Drop, Dismantle, Repair, Craft, Modify | Take off, Strip, Mend, Load, Brew |
| Weapon slots | Primary, Secondary | In hand, Slung |
| Weight | Weight, Carry Weight, over-encumbered | Carrying, laden |
| Life | HP, Max HP, Heal | health back, mend |
| Attributes | Strength, Perception, Constitution, Charisma, Intelligence, Dexterity, Luck | Brawn, Senses, Grit, Presence, Wits, Reflex, Fortune (these stay as ids in the code) |
| Chosen skills | Proficiency, Proficient | Tagged |
| `dt`, `dr` | Armour, Damage Resistance | Threshold |
| Energy weapons | Energy Weapons | Arc weapons (an item's own name may hold "Arc") |
| Built into a body | Implant; Install, Remove, Maintenance | chrome, piece, fit, upkeep (people may say "chrome") |
| What implants do to the mind | Drift; Episode | |
| Standing | Reputation (faction or town), Trust and Affection (a person), Approval (a companion) | regard, well thought of |
| A rank's reward | +N Skill; Access to…; N% discount; Nearby … join your side in combat | |
| In a fight | Move, Attack, Aimed Shot, Burst Fire, Suppressive Fire, Covering Fire, Overwatch, Reload, Switch Weapon, Throw, Heal, Negotiate, Demand Surrender, End Turn, Undo | Hold, Patch up |
| Cover | No Cover, Half Cover, Full Cover, Flanked, High Ground | |
| After a fight | Victory, Defeat, Enemies Fled, Truce | |
| Death | You Died; Retry Combat; Load Game; Main Menu | You went down; To the title |
| Saving | Save Game, Load Game, Autosave, Quicksave, Checkpoint | |
| Graphics | Brightness, Graphics Quality, Frame Rate | |
| Sound | Master Volume, Music, Ambience, Sound Effects | |
| Resting | Camp, Campfire, Rest, Cook, Hunt | |

## Where they are
`unity/Assets/SecondFace/UI/Strings/ui.tsv` (then `python3 tools/unity/strings_table.py`), `Core/Stats/Rules.cs` (attributes, skills,
masteries), `src/content/rules/` (perks, traits) and `src/content/factions/` (ranks; then `npm run export`).
The combat log is written in the code (`Core/Combat/Battle*.cs`, `Statuses.cs`, `Rules.cs`): who does what to whom, then the number
("X takes 6 fire damage."), in the same names as the buttons ("X uses Covering Fire.").
`tests/terms.test.ts` holds the words that must not come back.
