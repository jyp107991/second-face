# Weapons, armour and loot: the design (owner, 2026-12-29, binding)

The owner: "weapons and loot must be distinctive and follow established best practices in scaling, proportionate reward to effort/ingenuity, serving different roles (some are great for sell value, some support
entire playstyles), synergies between items etc". Part of v1. Written while the build is paused; nothing of it is built. The numbers marked (start) are first targets, settled by the simulator, not by taste.

## 1. What is there today (read from the game's branch, 5749306e)
- 22 weapons, 8 pieces of armour or clothing, 19 implants, 64 perks. No upgrades, no mods. In its data a weapon has damage, AP, range, damage type, magazine, noise and wear, and some a burst, an area or a better critical; none has an ability of its own.
- Steps too small to feel: the Service Pistol does 4.5 per cent more a hit than the Six-Shooter. Prices that do not follow use: the Arc Pistol costs 1,200 for 3.8 damage an AP, the Bolt Rifle 650 for 5.8.
- **Reward does not follow effort.** 139 of 197 containers are locked, and 12 of the 197 hold a weapon, 4 a piece of armour. Nearly every good weapon comes from whoever carried it into a fight, so fighting pays and
  picking a lock, searching, stealing and talking hardly do.

- **Power comes too early.** The Bolt Rifle, 5.8 damage an AP where the best weapon does 6.0, is carried by people from level 4 on (the middle carrier is level 5); the Pump Shotgun from level 3, the Patrol Carbine from level 4,
  in a game whose people go up to level 26. After the first act there is little better left to find.

## 2. Principles, and where they come from
1. **Few, distinct, made by hand.** No random stats. Larian gave up random loot after Original Sin 2 as "frequently confusing" and made Baldur's Gate 3's by hand
   (https://www.gamesradar.com/games/rpg/larian-learned-divinity-original-sins-random-loot-is-frequently-confusing-and-didnt-save-us-much-time-which-is-why-baldurs-gate-3-and-now-divinity-are-handcrafted).
2. **Big or not at all.** Larian's head of production: "We go for 50 [percent] or 100 [percent]"; a 4.5 per cent bonus is "not cool"
   (https://gamedeveloper.com/design/baldur-s-gate-3-s-item-balancing-went-big-because-small-stat-changes-are-not-cool-). Here: no bonus under 25 per cent is made; big ones hang on a condition or a cost, and how they add up is limited (`docs/BALANCE.md` §3).
3. **Sideways more than up.** Power still rises from act to act, but most finds give another way to play, not a bigger number (both kinds: https://gamedeveloper.com/design/the-fundamentals-of-game-progression).
   An item of Act 1 may meet its partner in Act 3.
4. **Loot and enemies are balanced together** (https://www.gamedeveloper.com/design/the-devil-is-in-the-details-of-action-rpgs---part-one-the-logistics-of-loot).
5. **Our own rules stand** (`docs/DESIGN.md` §5): scarce early, never a flood; no loot scaled to the player's level, a place's danger decides it; the wealth curve; what is found by hand never comes back.

## 3. Every item has one role, written in its data
| Role | What it is for | Rule |
|---|---|---|
| Workhorse | the plain, dependable weapon or coat of its act | cheap to feed and mend; still worth carrying when something rarer turns up |
| Build-maker | changes how the player fights, sneaks, talks or travels | named, one of a kind, one strong effect with a cost |
| Partner | makes a build-maker stronger | useful alone, clearly better with one of its tags |
| Answer | solves one kind of trouble (plate, crowds, machines, the dark) | best in the game at that, poor elsewhere |
| Tactical | used up: thrown, drunk, placed | worth a turn; never hoarded because it is too precious to use |
| Valuable | carried to be sold | the best Tolls for its weight, no other use; one buyer or faction pays much more, some are hot goods |
| Material | feeds mods, repairs and ammunition | few kinds, each needed |
Whatever has no role is taken out. The card says the role by its icon.

## 4. Scaling: balanced, stage by stage
The owner, 2026-12-29: "i meant scaling as in powerful items coming as the game plays out further with tougher challenges etc."; "it is not just more power later, it is about balancing power scaling".
**`docs/BALANCE.md` stands over this section:** gear is about a third of the player's growth, how bonuses add up is limited there, and the figures below are changed until its tests hold, never the other way round.
| Stage | The challenge | What can be found | Workhorse, damage an AP (start) |
|---|---|---|---|
| 1. Chapter One | few, badly armed, frightened people | worn, home-made, few rounds | 2.2 |
| 2. Act 1 | gangs with cover and a leader | the first real gun, first mods, the first pieces of a build | 2.8 |
| 3. Act 2, first half | trained people, armour, machines | military and city goods, a build that works | 3.6 |
| 4. Act 2, second half | mixed groups that work together, heavy armour, chrome | rare goods, both halves of a build | 4.6 |
| 5. Act 3 | the hardest of every kind, bosses with rules of their own | the strongest Uniques, builds complete | 6.0 |
- **Both sides rise together.** Each stage's workhorse is at least 25 per cent over the last one's, and enemies rise in health, armour, numbers, equipment and above all in what they do: a new kind of trouble at each stage, not the same
  people with more health.
- **The strongest things lie behind the hardest challenges** of their stage, never on the way there. Whoever beats something a stage above them gets a thing of that stage: going early is a gamble with a real prize.
- **Nothing is scaled to the player's level,** neither loot nor enemies: a place has a stage, and it can be seen from outside how dangerous it is. Coming back stronger is meant to feel stronger.
- Ordinary people carry nothing above their place's stage. The Bolt Rifle, Pump Shotgun and Patrol Carbine leave the hands of the early ones, who get plain guns of stage 1 and 2 (a single-shot hunting rifle, a worn shotgun).
- The last great finds come with enough game left to use them: none of the strongest later than nine tenths of the way (start).
- An old favourite stays in the race by mods, up to one stage above its own, never to the top.
- Four rarities in the genre's own words: Common, Uncommon, Rare, Unique. Rarity says how much an item changes play; its stage says how strong it is.
- A Unique is best in its role and not in everything. **No item may be worse than another in every way that counts at the same stage and price.** Price follows stage, use and rarity by one formula; what breaks from it does so on purpose
  (Valuables).

## 5. Reward for effort and ingenuity
Each place where something is found, won or given gets an effort from 1 to 5; its reward is budgeted from that and the place's danger.
| Effort | Examples | At least |
|---|---|---|
| 1 | in plain sight | consumables, material |
| 2 | locked, guarded, a detour | something the player uses or a Valuable; **a lock never holds only junk** |
| 3 | hidden, hard lock, theft from under somebody's eyes, a fight above the area's level | an Uncommon, a mod, or a good Valuable |
| 4 | a puzzle of several steps, a clever way round, an optional boss | a Rare |
| 5 | the end of a long side quest, a place few will find | a Unique |
- **The clever way never pays less than the fight.** Where a fight's winner takes a weapon, whoever talks, sneaks or hacks past gets something of the same worth that suits how they did it.
- What was earned can be seen for what it is: a Unique is named, is told of before it is found (a rumour, a picture, somebody carrying it) and has a line of history.

## 6. Synergies
- Effects carry **tags**, all already in the fight's rules: bleeding, burning, shocked, prone, suppressed, blinded, crippled, critical, first strike from hiding, overwatch, low health, Drift.
- A build is an item that **causes** a tag, one that **pays** for it, and something that **stretches** it, across weapons, armour, mods, implants and perks. At least ten builds (start), at least two each for fighting at close
  quarters, shooting, sneaking and gadgets, and one each for talking and trading; each has pieces in every act and can be begun by the end of Act 1.
- Example: a coat that makes fire harmless to its wearer (causes nothing, lets the player stand in it), a shotgun that does double to whoever burns (pays), an igniter mod for the firebottle that spreads the flames (stretches).
- Companions can carry half a build (one sets alight, one pays).

## 7. How much of it (start)
- Weapons 22 to about 40 kinds, and about 24 Uniques. **All in the movements that exist** (fists, blade, club, pistol, long gun, thrown): no new way of holding, so the people's gate is not opened again.
- Mods: about 20, one or two slots a weapon, each a choice between two ways to play; fitted and taken off at a bench by Mechanics or for Tolls.
- Armour and clothing 8 to about 24, about 8 of them Unique, from the layers people already wear on screen; lore-bound, faces never hidden.
- Valuables: about 20. Junk kinds are not added to.
- On the page: compare with what is worn, sort by role, mark as goods to sell, tags shown and named in one line each. Words from `docs/TERMS.md`; names that feel found; one plain line of description.

## 8. Proven, or not done
1. A test compares every item with every other of its act: none is beaten in everything.
2. **The curve:** a script lists every weapon, armour and mod by the earliest point it can be had; its power must rise with the stage, nothing may sit more than one stage early, and only behind a challenge of that stage. The simulator
   plays each stage's fights with that stage's gear, with the last one's (hard, not hopeless) and with the next one's (easier, not free).
   It also plays each build against each act's fights: every build wins within a set distance of the middle one, and each plays differently (other actions, other ranges).
3. A test reads every container, quest and fight: reward against effort and danger (§5); no lock with only junk; the way round against the way through.
4. `npm run econ` meets the wealth curve with the Valuables in, and without selling weapons (its margin in the middle of Act 2 is thin today).
5. A synergy test: every build-maker has at least two partners, one of them from another act.
6. Played by hand: by the end of the first hour the player has had to choose between two good things.

## 9. Order of work
Tags and effects in Core with tests; the roles, prices and formula over what exists; mods and the bench; build-makers and partners, act by act; armour; Valuables and their buyers; the placing by effort; the page; the simulator last and again after
every act.

**Who carries what** (owner, 2026-12-29): arms and aim follow the person who has them: `COMBAT_AI.md` §3e. The stages above decide when a weapon can be met at all, the person decides who has it.
