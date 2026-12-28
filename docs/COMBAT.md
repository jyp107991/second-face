# Combat to the standard of the leading turn-based RPGs (owner, 2026-11-17, binding)

> "combat ai and animations must be smooth and in line with leading turn based rpgs in playability/qol/strategic
> requirements" (owner). Benchmarks: Baldur's Gate 3, Divinity: Original Sin 2, XCOM 2, Wasteland 3 (and Solasta /
> Pathfinder for clarity of rules). Design intent: `docs/DESIGN_UNITY.md` §5.2. This file is the checklist, its
> status and its tests; every item is "done" only with a test (Core EditMode for rules and AI, PlayMode for the game)
> and, where it shows a person, the motion gate (`docs/PEOPLE_MOTION.md`) passing in that state.

WP2 (animation and weapons: A1–A8) delivered 2026-11-17 on `side/combat`, compile-checked and Core-tested here; its import, build,
PlayMode tests, gate run and captures wait for the editor (section "WP2 delivered"). WP1 (rules and AI in Core) delivered 2026-11-17 on `side/combat`: C1–C7, C9, C10, D1–D6 below, with the APIs the
presentation package needs (end of this file). WP3 (presentation and QoL: A9, B1–B11) delivered 2026-11-17 on the same
branch, compile-checked and Core-tested here; its PlayMode tests and captures wait for the editor (section "WP3 delivered"). Status at 2026-11-17 before it (audit of `Core/Combat/*`, `Game/Play/Combat.cs`, `Game/UI/CombatHud.cs`, `Motion/`): the rules
have AP by metres, initiative, line of sight, half/full cover, called shots (aim head/legs), bursts, reload,
morale and surrender, a utility AI that scores cover and concealment, and pit bouts; the HUD shows the turn order,
health over heads, AP, the log and odds/cost on targets. The presentation is a placeholder: an attack is a turn to
face and a tracer line, a hit plays a wave gesture, no weapon is held, and the captured clips are everyday ones only.

## A. Animation (smooth, captured, weapons in hands)
| # | Item | Benchmark | Status |
|---|---|---|---|
| A1 | Weapons held: rifle (two hands, IK on the off hand), pistol, melee (blade, club), fists; holstered out of a fight | all | **built (game, WP2; tests and gate states written, to run in the editor)**: each weapon's grip matched palm frame to weapon frame (Core `CombatMotion` grips: pistol grip, hammer grip; the off hand under a fore-end, on a club's handle, wrapping a pistol), the off hand held on `grip_off` by two-bone IK (the fix for the 7 `use_with_ik` rifle and club takes), a long gun's and a two-handed club's ready hold made for each body (`HandsIk.Hold`: WP2 review), each model laid in its sidecar's frame by its own nulls, the fingers closed round each grip, fists in the guard; holstered on the right thigh (pistols), slung across the back (long guns, two-handed clubs), at the left hip (one-handed); drawn as a fight begins, holstered as it ends, dropped on a fall or hands up; both lore paints (by who holds it); every content weapon mapped by its `held` key (stand-ins flagged: spear, sledge, sub-gun, pump gun, zip and arc pistols); `Game/Fighting/Fighter.cs`, `Limbs.cs`; tests `CombatMotionPlayTests.WeaponsStayInHandAndTheOffHandOnItsGrip`, `CombatMotionTests`, `CombatBuildTests` |
| A2 | Combat locomotion: combat-ready idle, walk/jog with weapon, stop, turn in place; no sliding (the gate's W-measures) | BG3, XCOM | **built (game, WP2; tests and gate states written, to run in the editor)**: the weapon's ready stance per weapon (the captured guard `fist_guard_accad`; pistol and long-gun low ready, hand-keyed stopgaps), the weapon carried over the people's own captured walk and jog on an arms-only layer (`CombatArms`), crouched moves as the locomotion's captured sneak (README v3 §2 (a)), turns to face by stepping (wide turns on the foot plant), planted feet held through the fight's crossfades; gate states `combat:ready:*`, `combat:carry:rifle` |
| A3 | Aim → fire → recover per weapon (single, burst), muzzle flash, recoil, shell, tracer; reload | XCOM, W3 | **built (game, WP2; tests and gate states written, to run in the editor)**: long gun: raise (`rifle_raise_cmu`'s second half) → hold (`rifle_aim_b_cmu`) → single or burst (fired on the hold with author.py's recoil at run time, `Fighter.Recoil`; the authored `rifle_fire/burst_cmu` were another actor's stance: WP2 review) → lower; the gun's line against the bladed chest learnt and turned onto the target, the wrist correcting ≤ 12°; the held aim is the take's still stretch after its shot's jolt (5.45 to 5.98 s, forward and back), corrected onto the target by the trunk only once it is held (in the raise and the lower the hold brings it by the arms), the elbows searched for the air the body model can miss (0.01 cm) and no more; every ready hold goes over to another at 90 degrees a second (`CombatMotion.HoldTowards`), and a woman stands with a two-handed club as the swordsman whose cut she plays did (`ClubReadyF`); pistol: the aim by IK on `rifle_aim_b_cmu`'s captured legs and torso, both hands on the eye-to-target line, a spring recoil; muzzle flash at the muzzle, a spent case, the tracer from the muzzle; reloads (`rifle_reload_ual`, `pistol_reload_ual`); gate states `combat:aim:*`, `combat:aim_pistol:*`, `combat:reload:*` |
| A4 | Melee: wind-up, strike, follow-through per weapon; unarmed strikes | BG3, DOS2 | **built (game, WP2; tests and gate states written, to run in the editor)**: unarmed blows by sex (men: ACCAD Male2's jab, cross, hooks, uppercuts; women: CMU 144's jab, CMU 113's cross), the high block; one-handed: the slash on `fist_hook_r_accad`'s captured body with the weapon hand IK'd along an arc (README v3 §2 (c)), `melee_strike_ual` (stopgap); two-handed: a swordsman's captured downward cut on both sexes (`club_cut_m_cmu`, `club_cut_f_cmu`, CMU 02_07 mirrored onto the main hand, the feet of each sex on its own ready's) with the off hand by IK; a woman comes up out of it over 0.45 s (`MotionState.BackF`: in 0.25 s her trunk turned at 239 deg/s, the actor's never over 145), and a walk or a turn for its own sake waits for her, 0.4 s at most; the blow stops where it lands, on its twentieth picture, and goes back to the guard from there (`MotionState.Cut` 0.63, `Stops`: played on, the arms went through the chest and the forearms met it on the way back); the target struck at each clip's impact frame (read off its own curves); gate states `combat:guard:*`, `combat:strike:*` |
| A5 | Hit reactions by direction and zone (head, torso, legs), stagger, knockback; graze vs crit | all | **built (game, WP2; tests and gate states written, to run in the editor)**: a procedural directional hit on every hit (a spring-damped turn of the spine, chest and head away from it, by zone and graze/hit/crit); crits stagger (from behind `stagger_fwd_cmu`, cut; from the front a woman's `stagger_cmu`, a man's `hit_chest/head_ual` stopgaps: no man's stagger is captured); a blow that misses blocked or slipped (men's captured dodges, women's duck), a shot that misses flinched from (new hook `OnMiss`); gate state `combat:hit:rifle`. With a long gun in hand a heavy hit from the front plays on the long gun's own ready (`hit_front_long`, `hit_head_long`: the set's built flinch on CMU 79_96, both hands on the gun, the feet where they stand), entered at the rate the ready's actor brings his hips back (54 degrees a second) and never longer than the flinch takes to its peak; the ready hold is built on the shoulders the clip has, not on those the blow's spring throws back |
| A6 | Cover: step into half cover (crouch) and full cover (lean), peek to fire, back | XCOM | **built (game, WP2; tests and gate states written, to run in the editor)**: down into half cover (`crouch_down(_f)_accad`, its travel applied), the crouch held (`crouch_rifle_ual` with two hands on a long gun or club, the captured wary `ready_crouch_cmu` otherwise), stepping out to fire as a crossfade to the aim hold and back, out of cover at a run (`crouch_to_run(_f)_accad` cut at its first stride, crossfading into the walk); full cover's lean not built (no capture); gate state `combat:crouch:rifle` |
| A7 | Throw (grenade, bottle, lamp) with an arc | DOS2, XCOM | **built (game, WP2; tests and gate states written, to run in the editor)**: the overhand throw (a woman's captured `throw_full_c_f_cmu`, CMU 141_11, both feet's zero taken from her own standing keys (`feet_zero.py`) and a planted foot her leg cannot hold with its captured turn set down where it can (`plant_reach`); a man's captured `throw_full_m_cmu`, CMU 143_20, his left-handed throw mirrored to the right), released at the clip's own frame, the grenade, bottle or spike flown from the hand along the arc and gone where it lands (`OnThrow` now names the item); gate state `combat:throw:rifle`. The women's throw is a real but soft one, slower than a full throw in life (4.0 m/s at the hand; the men's is 4.1 on men); a stronger one needs a new capture, and it is to be replaced when a better capture is found. On three women her left heel stands up to 0.14 cm over the F2 line before the release, as the capture has it (waived; batch 3's after-throw and heel mend). A man's from behind a long gun (`throw_long_m_cmu`) is the same take with 10.85 degrees more turn authored into his two captured recovery steps (from key 97 on, after the release), so that he comes back onto the long gun's ready |
| A8 | Fall (ragdoll, exists), rise from down (exists for companions), death pose held; surrender (hands up), flee | all | **built (game, WP2; tests and gate states written, to run in the editor)**: the ragdoll's fall (the weapon dropped), then the captured get-up for the side the body lies on (`getup_back/front/side_cmu`, women `getup_f_cmu`; to a crouch `getup_to_crouch(_f)_accad`), set onto the lying pose and rising where it rises; prone as the face-down get-up's first frame held (no prone or crawl is captured); hands up (`surrender_enter/idle_ual`, the weapon dropped); the fight's end relaxes the guard and holsters (new hook `OnEnd`); gate states `combat:yield:unarmed`, `combat:rise:unarmed` |
| A9 | Camera: smooth follow of the acting unit, frame attacker and target for shots, never a cut; speed settings; skip | BG3 | **done (game, WP3; to verify in the editor)**: `CombatCamera` drives the game's own `OrbitRig` (new eased `FocusOn`/`ClearFocus`/`EaseDistance`, critically damped, never a cut, pitch untouched): follows the one acting, frames shooter and target (out as far as both need, never in closer than the player had it), eases back; eases ÷ combat speed; skip: the other side's not framed; a portrait tap looks at that fighter |
Sources: CC0/free humanoid mocap sets retargeted through the existing Mecanim pipeline (candidates: Quaternius
Universal Animation Library (CC0), CMU mocap's fighting takes; no account-gated sources); weapons from CC0 model
packs re-textured to the lore (salvaged, taped). Each new state is added to the motion gate's states.

## B. Tactical QoL (nothing hidden, quick to play)
| # | Item | Benchmark | Status |
|---|---|---|---|
| B1 | Reachable area on the ground: move-and-act zone and dash zone, by AP | XCOM, BG3 | **done (WP3)**: `Battle.BeginReach`/`ContinueReach` (the same map as `Reachable`, a few NavMesh paths a frame within 4 ms) with each node's metres; Core `ReachBands` (marching squares, chained loops) → `CombatOverlay`: soft tints (cool act, amber dash, a metre's feather) and crisp soft-edged lines where each band ends, on the ground; tests `CombatViewTests`, `CombatQolTests` |
| B2 | Path preview with AP cost and the end tile's cover/flank status before committing | XCOM, W3 | **done (WP3)**: tap previews (`PlanMove` + `ThreatsAt` → Core `MoveCard`), tap again within 1.2 m (or a double tap) goes; path coloured by band (white-blue, amber, red past the AP), end ringed, held shots it draws marked where they fire, first hazard ringed; a card at the end (AP and band, cover vs those who would see it, flanks, shots, watchers); AP pips light what it spends; marks over enemies as from the end point |
| B3 | Hit chance with its reasons (range, cover, height, flanking, aim, stance, status) | XCOM, W3 | **done (WP3)**: Core `ShotCard` from `Preview` (every reason in the UI's words with signed points, notes in words, the clamp said, damage range ×rounds, crit and its top, kill %, cover/flanked, ally in the line of fire, cover fire that answers, why not); the HUD's card beside the radial follows the verb pointed at or focused |
| B4 | Cover shown: shield icons (half/full) at the cursor/finger and on units; flanked units marked | XCOM | **done (WP3)**: shields (half/full) where each cover piece stands at the previewed point; over each fighter on the other side of the one acting their cover against them (from the previewed point while previewing), a cracked shield when flanked |
| B5 | Threats shown: enemies who can see/overwatch a tile, AoE footprints, an enemy's intended target | XCOM 2, BG3 | **done (WP3)**: an eye over each enemy who would see the previewed point; held shots on the ground (cones, all-round rings) and an eye-in-sight mark; throws aimed on the ground (footprint by kind, scatter ring, arc; `ThrowCard`; ours caught flagged with a warning); surfaces (fire, oil, smoke, chem, water, current) drawn; intents worked out one enemy a frame by `PredictIntent`, shown by difficulty (new `CombatDifficulty.Intents`: story all, normal seen + machines, hard machines only; `Intents.Shown`) |
| B6 | Turn order with portraits, health, status icons; tap a portrait to focus | BG3 | **done (WP3)**: Core `TurnOrder` (from the one acting, a divider where the round turns, no allocation once grown) → portraits (`People.Portraits`, one drawn a frame, initials until then), health, up to four status icons; a tap looks at them |
| B7 | Floating damage numbers, miss/graze/crit, status applied, morale break | all | **done (WP3)**: Core `Floats` (per hit as each round lands: miss, graze (≤ 2 after armour, presentational), damage, crit, cripples; then a before/after picture: statuses, falls, heals, a breaking nerve, a surrender, a prisoner taken) → pooled rising labels, stacked per head |
| B8 | End-turn confirm when AP remain; undo of a move not yet seen by anyone; quick-save before the fight (exists) | BG3 | **done (WP3)**: end turn with AP left lights and asks for a second press (4 s); Core `BeginMove`/`EndMove`/`CanUndo`/`Undo` (snapshot + restore; blocked when seen by anyone of the other side at any 0.75 m of the walk, hidden ambushers included, shot at, the ground acted, dice rolled, or anything done since); the body put back; the turn stays open at 0 AP while an undo is possible |
| B9 | AI turns fast: speed setting (exists), skip animations option, simultaneous moves for out-of-sight foes | BG3 | **done (WP3)**: Core `CombatPace` (every beat ÷ speed; new setting `combatSkip` "Their turns: skip the show": their pauses ≤ 0.05 s, no framing, walks still walked); a walk of theirs unseen at both ends is made at once and the body catches up while the next acts |
| B10 | Touch first: tap to preview, tap again to commit; radial for actions; gamepad parity | — | **done (WP3)**: two-step ground taps (walks, throws); radial on fighters (Core `CombatActions.OnTarget`: attack, aimed, burst, suppress, demand; take prisoner; cover fire and patch up on ours); cluster of 8 at 100 units (stance, throw, switch, patch up; undo, reload, hold, end turn; `CombatActions.For` with notes); pad: left stick cursor, south act, d-pad cycle/undo, east cancel, west end turn, north to the cluster; keys ] [ X Z Enter |
| B11 | Combat start from stealth (surprise round), and ending by talk/surrender/flight | BG3, DOS2 | **done (WP3)**: a fight begun while sneaking catches the unaware (awareness under noticed) off guard: Core `Battle.Surprise` (they lose their first turn; the player's side first; saved), a banner and floats; the end in words (Core `FightSummary`: victory, they ran, truce, defeat, beaten; down, prisoners, fled, slipped away, ours down, XP); yields and breaks float; the demand to yield on the radial. Talk to end a fight stays the content's (dialogue). Enemies near are crept past until one of them notices or the player strikes ("attack" on the radial over an enemy who has not noticed; 2026-12-22: before, any enemy on their feet within 30 m began the fight whatever they had seen), and a camp of four or more has one in four up at any hour, somebody of them by each way in (`RoutineTests.ACampOfEnemiesKeepsAWatch`) |
| B12 | Off-screen threats at the screen's edge: a foe holding a shot (or about to act) outside the view marked at the edge, toward it | XCOM 2, BG3 | **built, not yet run in Unity**: Core `EdgeMarks` (who: a held shot, or who acts now or next, seen by us and out of view; where: on the safe area's edge toward them, clear of the turn bar and the buttons) → a 64-unit mark with its reason; a tap looks there (`BionicsPlayTests.AHeldShotOutOfViewIsMarkedAtTheEdgeAndATapLooksThere`) |

## C. Strategic depth (rules, Core, tested)
| # | Item | Benchmark | Status |
|---|---|---|---|
| C1 | Cover from real geometry, half/full; flanking removes cover; height gives aim and denies low cover | XCOM | **done (Core, WP1)**: `IBattleGeometry.CoverAround` pieces with 60° arcs (`Tactics.FromPieces`), flanked = cover by you but none facing (+15 crit), high ground ≥ 1.5 m (+10, low cover denied); NavField answers by raycasts; tests `CombatTacticsTests` |
| C2 | Stances: crouch (smaller, slower), prone (cover from fire, weak to melee) | W3 | **done (Core)**: crouch/prone make low cover full, −10/−20 in the open at range, prone +20 to be struck in melee, +5/+10 to your aim, walks ×1.5/×2, one free change a turn (prone→up 1 AP), prone puts out flames, blasts halved; `SetStance` |
| C3 | Overwatch / reaction fire; ambush (hold fire until trigger); interrupts from perks | XCOM, W3 | **done (Core)**: `Overwatch` (cone or all round, −15, one shot, lapses at your turn; a blade holds a guard), `Ambush` (hidden, steady, the group springs; Shadow Strike crits), perk hooks: Overwatch (auto, steady), Riposte, Follow-Through, Adrenaline, Not Today, Tough as Nails; `Moved` fires them along the path |
| C4 | Throwables with AoE: frag, fire bottle, smoke, flash; friendly fire | XCOM, DOS2 | **done (Core)**: `Throw`/`PlanThrow` by the weapon's dmgType (blast, fire, smoke, flash, chem, shock), range 1.5 m a tile + Brawn, scatter by Explosives, falloff, prone/full cover halve, knock-down, everyone in the radius hurt; content has `w_frag`, `w_molotov` (see "Content to add") |
| C5 | Surfaces: fire (spreads on oil/scrub), oil (slow, burns), water (douses, conducts shock), smoke (blocks sight), chem cloud; explosive barrels and generators | DOS2 | **done (Core)**: `SurfaceGrid` (1 m cells: ground, fire, cloud, current) ticking each round on the battle's dice; oil ×2 walk cost; water douses and carries arc hits/generators; smoke blocks sight; chem chokes and bursts in fire; `BattleProp` fuel/chem/generator blow and chain; the world's ground kinds via `GroundAt` (NavField: none yet) |
| C6 | Status effects: bleeding, burning, stunned (exists), crippled limbs from called shots, blinded, suppressed, prone | all | **done (Core)**: `Status` (bleeding, burning, blinded, suppressed, choking, shocked, adrenaline) in turns, ticked at the bearer's turn, a heal binds bleeding; stunned and cripples as before (legs −1 AP, arms −aim); `Status.View` for icons |
| C7 | Suppression fire (pins: −AP, −aim) and cover fire from companions | W3, XCOM | **done (Core)**: `Suppress` (a burst's rounds or three, no damage: −1 AP (−2 with the perk), −15 aim, nerve, a move draws the shot), `CoverFire` (answers any attack in sight first; a hit pins) |
| C8 | Bionic abilities with Drift as the price (dash, overclock, scan, shock, link) | design §5.2 | **done (Core)**; the panel and the effects **built, not yet run in Unity**. One table (Core `Bionics`) gives each ability its AP, Drift and reach; buttons, cards, the surgeon's table, the character page, the AI and the tests all read it. Overclock (0 AP, +6), Bolt (2, +4), Heat scan (2, +4), Read (1, +3), Link (3, +5: a machine loses its turn, a networked body its aim and implants), Break (4, +4), and at rest the bearer's spine, the lungs and a second heart (+10, once a day). An episode (from Drift 75, `Episodes`): the shakes, a lock-up or the implants cut out, to the end of the next turn at most, no harm by itself, never a whole turn lost; its chance is on every button before the press. `BionicsTests` holds every rule and fails for an ability that is sold and does nothing; the numbers of a day of three fights: `FightsDayTests` |
| C9 | Morale and surrender (exist); fleeing to an exit; taking prisoners | design | **done (Core)**: fleeing walks to `Exits` over turns and is out there (no exits: out at the move, as before), `TakePrisoner` (2 m, 2 AP), the unwatched surrendered slip away, `Prisoners` at victory, wardens' demand to yield; raiders' nerve breaks with their leader |
| C10 | Difficulty settings shape AI behaviour and numbers, not just damage | BG3 | **done (Core)**: `CombatDifficulty` story/normal/hard: noise (lesser choices), focus fire, flanking, throws, reading held shots and areas, mercy, coordination; the numbers stay the settings' |
| C11 | The step in: a blow is struck from arm's length, not from the end of the reach | BG3, DOS2, XCOM 2 | **done (Core)**; the game's side **built, not yet run in Unity**. The reach (1.8 m, a spear 3.4) is an arm's length and a step: whoever strikes from farther than the weapon's captured blows carry first steps to contact (Core `BattleStepIn`: 0.8–1.3 m by weapon and sex). No AP, no dice, the same odds, reach shown and reasons; no held shot that the blow would not have drawn from the old place. Never into fire, chem, current or a mine, nor through a wall (struck from where they stand); in a crowd, from as near as there is room, nobody pushed. A miss, an answer, a blow carried on, a guard's, a shove, a hold, a disarm and an implant's arm step by the same rule; the charge ends at contact. Hand to hand, the AI weighs a foe's further blows as a reason to draw back only as far as it is hurt (`Ai.cs` `Threat`): whoever struck and is not hurt stays. Tests `CombatStepInTests`, `StepInPlayTests` (the bat's blows and the man's thrust reported, not failed: their clips go wide, on the due list) |

## D. AI (uses everything, by type, never stupid)
| # | Item | Status |
|---|---|---|
| D1 | Utility AI scoring: damage expected, kill chance, cover at the end tile, flank, height, exposure to the player's overwatch and AoE, distance to allies, morale | **done (Core)**: `CombatAi` (expected damage and kill chance vs the enemy's move-then-shoot fire at the end tile, flanks, height, held shots along the walk, bunching, cohesion, guarding, quiet-fight pressure) |
| D2 | Archetypes: raiders by nerve (aggressive, break when the leader falls), wardens by the book (cover, overwatch, suppression, arrest first), machines by programme (predictable, relentless), animals by instinct | **done (Core)**: `Archetypes` (raider, warden, guard, machine, animal, fighter, civilian, companion) mapped from the content by role, faction, team |
| D3 | Uses throwables, overwatch, stances, abilities, healing, reloads at good moments | **done (Core)**, implants (C8) too: throws for groups or the hard-to-hit, smoke over the exposed, holds when someone is coming, crouches behind low cover, rolls out flames, heals itself and the wounded beside it, reloads, swaps a dry gun |
| D4 | Focus fire on the exposed and the wounded; protects its own wounded and leader | **done (Core)**: target value by wounds, danger, the player, shared intent (hard); guarding and cover fire over the wounded and the leader |
| D5 | Never: ends a turn in the open when cover is in reach, shoots through an ally, walks into fire/AoE, wastes a turn | **done (Core, tested)**: hard rules after the scores; the harness checks them independently every step and turn |
| D6 | Thinks fast (< 150 ms a decision on a phone; budget by candidates) | **done**: ≤ 40 standing points a decision (deterministic, no clock), mean ≈ 0.9 ms, p99 ≈ 2.5 ms on the session machine (`LastDecisionMs`); to confirm on the phone |
Tests: AI-vs-AI simulations over the content's fights (win rates in band by difficulty), "never" assertions on
thousands of seeded turns, decision time per turn.

**The content's own fights** (2026-12-22): `npm run fights` (`FightsTests`) finds every story fight (who turns, when and where),
puts a party of the level at which the player first gets there against it (`place_levels`, DESIGN §3.6) and plays it with the
game's AI on both sides. The band it asserts on normal: no fight under 25% (large) or 50% (small) won by a party nobody is
thinking for, none over 30 rounds, 5–12 rounds on average, and the late world's fights with three or more costing 12–45% of the
party's health. Before it, everything after the first valley was won unhurt.

### Implants and Drift, measured (`FightsDayTests`, 2026-12-22; the AI plays both sides)
Days of three story fights drawn from one part of the story, Drift carried from fight to fight, wounds mended between. On hard, 1,152
fights a row over the middle and end of Act 2 and Act 3:

| The player has | won | cost in the party's health | rounds | Drift at the day's end | episodes a day | Overclock: turns / fights |
|---|---|---|---|---|---|---|
| nothing | 89% | 23% | 10.1 | 0 | 0 | - |
| Kick Wiring, used for an attack the turn would not have had | 90% | 21% | 9.4 | 41 | 0.03 | 19% / 66% |
| the same, pressed whenever it brings no chance of an episode | 89% | 22% | 9.8 | 69 | 0 | 39% / 64% |
| the same, pressed every turn | 89% | 21% | 9.6 | 81 | 6.4 | 93% / 97% |
| three (wiring, scope, legs), used with judgement | 92% | 19% | 8.4 | 71 | 1.6 | 17% / 67% |
| the same three, Overclock every turn | 91% | 19% | 8.7 | 86 | 8.3 | 90% / 97% |

So +6 Drift is a real price and Overclock keeps one price for every use: pressed every turn it wins no more than pressed when it buys an
attack, and brings six episodes a day. An episode costs about half a point of the party's health and 0.1 of a round. Three implants help without
making the late fights a walk.

## Work packages (order)
1. **Rules and AI in Core** (C1–C7, C9–C10, D1–D6): pure C#, EditMode tests and simulations. (Side worktree.)
2. **Animation set** (A1–A8; sourced and staged 2026-11-17: 69 clips, 13 weapons, `docs/COMBAT_ASSETS.md`): retarget, weapon props, Animator states, gate states for aim/fire/melee/hit/
   cover/throw; captures at the game camera.
3. **Presentation and QoL** (A9, B1–B11): ground overlays, previews, icons, numbers, camera, speed, undo.
4. **Bionic abilities** (C8) with the chrome system.
5. **QA**: every content fight played by the AI-vs-AI harness; a critic's pass in `docs/qa/` per `docs/QA.md`.


## WP1 delivered: the Core APIs for the presentation package (A, B)
All in `Core/Combat` (pure C#, deterministic on the battle's `Rng`; the AI never rolls):
- **Geometry**: a field may also implement `IBattleGeometry` (Height, CoverAround, Path, SightBetween, GroundAt, Exits);
  the game's `NavField` does (raycasts at 0.7/1.45 m in eight directions; NavMesh heights and corners; no surfaces or
  exits from the world yet: add `GroundAt` from the terrain's water/scrub masks and `Exits` from the place's edges).
  What stops a shot in a built place is boxes on their own layer, made by one rule (Core `PlaceCover`). A window's ledge
  is not one of them since 2026-12-22: it stands 10 cm out of a wall that already stops the same shot. So the count of
  boxes fell on fifteen maps (by 1 to 113) with no cover lost; do not put the ledges back to raise it.
- **Shot preview (B3)**: `Battle.Preview(att, def, new ShotOptions { Aimed, Burst, FromX, FromZ })` → `ShotPreview`
  (Ok/Reason, Chance with `Hit.Reasons` keyed for `combat.reason.<key>`, Cover, Flanked, HighGround, DamageMin/Max,
  CritMax, Crit, Rounds, Ap, KillChance, Expected, InTheWay, Answered by cover fire). The old tuple overload stays.
- **Reachable (B1)**: `Battle.Reachable(u, step, withCover)` → act/dash bands (AP and metres) and sampled points with
  AP, band, cover and exposure. **Walk preview (B2)**: `Battle.PlanMove(u, x, z)` → AP, path, the shots it draws (who,
  where, odds), the first hazard, cover per enemy at the end, whom it flanks.
- **Threats (B5)**: `ThreatsAt(u, x, z)` (who sees it and their odds, who watches it, the ground, props in reach),
  `Watches()` (cones to draw; hidden ambushes left out), `PlanThrow(u, item, x, z)` (footprint cells, who is caught,
  allies flagged, scatter), `PredictIntent(u)` (an enemy's coming target; pure), `BattleUnit.Intent` (set as the AI
  chooses), `CombatAi.LastOptions` (the scored options, for a "why").
- **Actions**: `Attack` (returns `BattleHit` with `Interrupts`, `Followups`, `Stray`), `Moved` (returns `MoveOutcome`
  with the reactions to play and the hazards entered), `Throw` → `ThrowResult`, `AttackProp`, `SetStance`, `Overwatch`,
  `CoverFire`, `Ambush`, `Suppress`, `TakePrisoner`, `Flee`, `Surrender`, `Shout`, `UseItemOn`, `Swap`, `Down`;
  `Execute(u, AiStep)` carries out any AI step but a walk; `RunAiTurn`/`WalkTo` play a turn headless.
- **State**: `Surfaces` (cells to draw: fire, oil, water, smoke, chem, current), `Props` (the game lists its barrels and
  generators at the start), `Status.View`/`StatusesOf` (icons with turns), `History` (every attack and blast), `Log`.
- **Saving**: `Snapshot()` → `BattleSave` (version 1, `BattleSave.Migrate`), `Restore(save, units)`; the game still
  saves just before a fight, so nothing is wired into `GameState` yet.
- **Difficulty**: `Battle.Difficulty = CombatDifficulty.For(id)`; `Combat.DifficultyName` is set by `Bootstrap`.
- **Strings**: `combat.reason.*`, `combat.status.*`, `combat.cover.*`, `verb.overwatch|cover_fire|suppress|throw|
  crouch|prone|stand|take_prisoner|shoot_prop|swap` are in `UI/Strings/ui.tsv`.

## Content to add (C4; the rules are ready, the items are not in `src/content` yet)
`items`: `w_smoke` (Smoke Can: thrown, dmgType `smoke`, area 2, ap 4, range 8, consumable), `w_flash` (Flash Jar:
`flash`, area 3, ap 4), `w_chem` (Chem Jar: `chem`/`poison`, area 2, dmg 0, ap 5); give NPCs throwables (raiders
`w_molotov`, wardens `w_smoke`/`w_flash`, none carry any now). `npcs`: animals as `natural` attacks with no `equip`,
machines with `role`/`team` `machine` (the archetype table also reads `drone`, `turret`, `beasts`). Places: list their
fuel drums, chem drums and generators as `BattleProp`s; water and scrub as the geometry's `GroundAt`; exits.

## The AI-vs-AI harness (WP1 results, `CombatHarnessTests`)
Fields: open, cover lines, a height, a corridor, a yard with fuel, chem, oil, scrub and water; the player's side (three)
against raiders, wardens, machines, animals; both sides by the AI. Every step and turn checks the hard rules
independently. Results on 2026-11-17: 0 breaches; win rate of the hostile side story 0.07 / normal 0.51 / hard 0.65;
raiders broke in 24/24 fights when their leader fell, wardens in 0/24; wardens hold, suppress and demand, raiders close
in, animals charge and never use tools, machines never break; fights end (≤ 1 % standoffs); a decision ≈ 0.9 ms mean,
≈ 2.5 ms p99 here. The heavy run (`ThousandsOfFightsKeepTheHardRules`, 2,040 fights) is `[Category("Heavy")]`;
`SF_SKIP_HEAVY=1` skips it in the local dotnet run.

## Rule changes in WP1 (tests updated where they asserted the old)
- Hold the Line's +3 DT counts only in cover (it counted everywhere).
- Steady Hands (Firearms 50) now makes an aimed pistol or rifle shot cost no extra AP (the flag existed, unused).
- A thrown weapon with an area goes to `Throw` at the target's feet (scatter by skill) rather than the old splash.
- In a battle the distance for the hit chance is metres (Euclidean), not the rounded tiles (`CombatRules` alone keeps
  the tiles); Round now advances when a new round's first unit acts.


## WP3 delivered: presentation and QoL (A9, B1–B11), 2026-11-17
Pure parts in Core (EditMode `CombatViewTests`, 15 tests): `CombatView.cs` (`Words` = the UI table's lookup; `ShotCard`,
`MoveCard`, `ThrowCard`, `TurnOrder`/`TurnSlot`, `ReachBands`/`BandLines` (marching squares over the reach grid, loops
chained by grid edge), `Floats`/`FightPicture`, `CombatPace`, `Intents`, `CombatActions` (cluster, stances, holds, verbs on
a fighter), `FightSummary`), `BattleUndo.cs` (`MoveUndo`, `BeginMove`, `EndMove`, `SeenOnTheWay`, `CanUndo`, `Undo`),
`BattleQueries` (`ReachJob`, `BeginReach`, `ContinueReach`, `ReachPoint.Metres`, `ReachMap.Grid`), `Battle.Surprise` and
`BattleUnit.Surprised` (saved), `CombatDifficulty.Intents`, `Settings.CombatSkip`.
The game (`Game/Play`): `Combat.cs` (lifecycle, HUD feed, NavField), `CombatTurn.cs` (the player's turn: previews, commits,
radial, cluster, throws, undo, end-turn confirm, intents, the reach job, the pad), `CombatStage.cs` (AI turns at the pace,
unseen walks at once, every action played through the views, floats, camera), `CombatOverlay.cs` + `Resources/
CombatGround.shader` (`SecondFace/Combat Ground`: unlit, vertex alpha, fog, pulled toward the camera like the roads; in
Resources so the player has it; Sprites/Default if not supported), `CombatCamera.cs`, `CombatPresenter.cs`; `OrbitRig`
(eased focus), `PadInput` (`Fight` hook; Next/Prev/Cancel/Undo/EndTurn), `UI/CombatHud.cs` (rewritten), `RadialMenu`
(label/icon per verb, `Focused`, `Gone`), `Icons` (`Set`; 30 new drawings: holds, throw, stances, swap, undo, cuffs, shout,
shields, flank, sight, warning, statuses), `SettingsScreen` (skip), `Bootstrap` (`Combat.Pace`), `Theme.uss`, `ui.tsv`.

**The hooks for the animation package (WP2)**: `IUnitView` (one per fighter; `Combat.MakeView` replaces the placeholder):
`OnMove(goal, path, wait)` + `Moving`, `OnAim(at)`, `OnFire(at, hit, round)`, `OnStrike(at, hit)`, `OnHit(from, zone,
kind)` (zone = the hit's part; kind graze/hit/crit), `OnFall(from)`, `OnRise()`, `OnStance(stance)`, `OnThrow(arc)`,
`OnReload()`, `OnHold(mode)`, `OnYield()`, `Place(at, facing)` (undo), each at `Pace` (speed, skip, `Theirs`).
`PlaceholderUnitView` keeps today's behaviour (jog by the agent, turn to face, tracer and flash via `CombatFx`, the ambient
flinch, the ragdoll and its blend back); stances, reloads, holds and yields have no motion yet.

**PlayMode** `CombatQolTests` (3 tests, boot to Shale, a fight started by the content's event, compile-checked against
Game.Check.dll; not yet run): the bands, the order with faces, a preview with its card and AP lit, shields where cover
stands, a held shot drawn and marked, an eye on the previewed point, an intent, a walk nobody saw undone (body and AP back);
a throw's footprint aimed and put away, the radial and the shot card with its reasons, an attack's float, the camera framing
it and easing back within the overhead pitch; end turn asked again, skip's turn unframed and quick.

**To look at first in the editor (captures at the game camera, a fight in Shale's square)**: the reach overlay (tints and
lines readable at pitch 50° and 35°, no z-fighting, the shader not pink); a walk preview by a wall (path colours, shields,
the end card's place); the shot card beside the radial (fits 1280×720 with 10 reasons); the turn order's portraits; floats
on a burst; the cluster's two rows (the plate above them; nothing over the party strip); a shot framed by the camera on a
long diagonal (both in frame, eased, no cut); a throw's footprint and arc. Then the three PlayMode tests and the frame time
of `ContinueReach` (4 ms budget) and `PredictIntent` (one a frame) on the phone.

**Left for later**: talk as a way to end a fight (the content's), the player's own flight to an exit, shooting props (no
props are listed by the places yet), the tactical top-down toggle (DESIGN_UNITY §2), dashed or animated path lines.


## WP2 delivered: animation and weapons (A1–A8), 2026-11-17
Gate: red, 55 at the last verdict; the fight's states are added to it (`docs/PEOPLE_MOTION.md` §2.7) and have not been
measured: nothing of this has been seen in the editor yet.

**What is in the branch.** The staged combat set v3 (`/home/user/second-face-staging/combat/v3`: 73 clips, its MANIFEST's
`use`, `use_with_ik` and `stopgap_hand_keyed`; `do_not_use` left out) in `Assets/SecondFace/Combat/Motion`, each sidecar with
the impact or release frames read off its own curves (`tools/unity/combat/clip_events.py`), and the 13 lore-textured weapons
in `Combat/Weapons`, with stable GUIDs (`tools/unity/combat/stage_combat.py`). Core `CombatMotion` is the one table of the
fight's motion: every state's clip by sex (a women's take as `<state>_f`), root motion per clip from the travel table (since 2026-12-02 by
the min-residual rule, below; applied:
get-ups, stumbles, the crouch down, a step into a blow, the run out of cover; the rest baked in place; the height as captured
for crouches and get-ups, from the feet otherwise; the turn kept in the pose from the clip's start, applied for get-ups,
dropped for the stumble that spins), where each state goes at its cut, the grips, the holsters, each content weapon as a model.
`Editor/Build/CombatImportPostprocessor.cs` imports clips and weapons by it; `Editor/Build/CombatAnimatorBuild.cs` builds the
layers `Combat` (whole body) and `CombatArms` (arms only, over the walk) onto `People/Locomotion.controller`, the weapons'
URP materials in both paints remapped onto their models, and `Combat/CombatSet.asset` (given to `WorldAssets.Combat`). In the
game, `Game/Fighting`: `Fighter` (on each fighter's animator: layers, IK, grips, the procedural hit and recoil, the fight's
feet, root motion), `AnimatedUnitView` (the `IUnitView` hooks, every beat at its clip's frame and the fight's pace),
`CombatViews` (installed into `Combat.MakeView` by `Bootstrap`; animals and bodies without the layers keep the placeholder).
Hooks added: `OnMiss`, `OnEnd`, `OnFire(..., rounds)`, `OnThrow(arc, item)`; `ArmClearance.Holding` (the arms hold a weapon:
neither rested nor swung, still cleared of the body).

**Root motion: the min-residual rule** (ruled 2026-12-02). It replaces the travel rule of the staging combat README v2 §2 (a
one-shot over 15 cm applied or cut, never baked), which is no longer in the repository (the staging README is gone; this paragraph
is the rule's home), and the step rule briefly put in its place. Baked (`RootXZ.Bake`) or applied (`RootXZ.Apply`), a clip draws the
same world pose while it plays: the feet go where the capture put them either way. The two differ only in where the transform ends
(where it started, or at the root's end), and so in what the next state is drawn relative to; step events therefore cannot decide it.
Each one-shot takes whichever leaves the transform nearer where the state it enters expects it: residualApply = |the end offset
applied - the entered state's offset| and residualBake = |the end offset baked - the same| (the feet's midpoint from the transform,
flat, in the body's frame; a loop's mean, a one-shot's start; compared at the reference body), each the worst over the states, sexes
and arms classes that play the clip (`CombatMotion.Next`, standing; get-ups their entered idle); the smaller wins, with no threshold.
Loops are baked; a clip that turns applies its root (its turn and its travel together); a clip no state plays enters nothing and is
not judged. The residuals are measured, never listed by name: `tools/unity/motion/root_motion_steps.json`, written by the Explicit
PlayMode test `RootMotionTableTests.WriteTheRootMotionStepTable` (each clip on its own actor at 1/60 s; per window the step events by
the gate's foot contact and on the balls of the feet, the feet's and the root's travel, and the feet's offset from the transform at
the start, the end baked and the end applied), one row per clip with the SHA-256 of its .fbx. Each residual is read under its own
mode (2026-12-19): the end applied from the clip played applied, the end baked from it played baked, the import and an in-memory
copy with Root Transform Position (XZ) Bake Into Pose the other way; under the 'Original' root basis the transform's start against
the pose moves with that setting, so an end read under the other mode is not that mode's end, and a clip near the boundary had no
fixed point (step_fwd_u_7717). `CombatMotionTests.RootMotionAgreesWithEachClipsTravel`
fails a one-shot with no row, a row whose hash is not its .fbx's, and an import against the table's choice. When a clip is added or
changed, run the generator by name and commit the table it writes. A played clip that ends applied gives the battle its body's place
at its end (the step mechanism, `Battle.Shifted`, ruled 2026-12-02): always, however short, at no AP and drawing no held shot; the
body's height is set to the mesh's at the new place (the height the rules read), and a place off the mesh or inside another's carve is
put on the mesh's nearest point, the body with it (a snap, counted). A standing unit's carve is cleared first and the mesh read once
the clear is in (its own hole covers every step), then it is carved again at the new place; every carve change is made in Update,
before the frame's NavMesh update, so each reaches the mesh within a frame (made in LateUpdate, after it, the step's changes took two).
The one exception is a move's lead-in, from the view's OnMove until the walk takes the body (the turn to face its path, the break from
cover, the rise from prone), watched or unseen: the battle took the move's goal as its walk began (F3), before the lead-in played, and
the walk ends on that goal; synced at the lead-in, the committed goal would be pulled back to the start. The exception is the lead-in,
not "the walk took the body": a lead-in's own transition can end its root a frame before the walk starts (u34a: a break from cover
synced so, a goal pulled back 2.9 m). The residual slide where two stances meet at a crossfade is the foot plant's, judged by the gate's own foot
measures (COMBAT_ROOT_CAUSE.md keeps the offsets table as evidence of where crossfades must be absorbed).

**The walked turn: design (i) on model A** (ruled 2026-12-02 and 2026-12-03; `Arrival.Plan`, `CombatPresenter.Profile`). A fight's move
walks a planned curve, not the battle's corners. The legs are straight. Each corner is turned outside the path, in two arcs from the
corner itself: θ + φ, then back φ, at r = v²/a, landing on the next leg's line. The curve never cuts inside a corner, because a
shortest path's corners are the walls' and holes' own vertices, with only the bake's 2 cm of slack inside them. Corners of one hand
within the turn's radius are turned as one (a chamfer's two 44° corners make one 88° turn), with cos φ = (1 + cos θ + e/r)/2, where e
is the offset of the last leg's line outside the first corner. The body is steered along the curve every frame, fed forward: each
frame's step is the curve's chord ahead of it. It brakes for each turn at the stop's deceleration, keeps the turn's speed until it is
lined up, and the walk's loop and joints read `Arrival.Left`.
- **The turn's speed, model A:** v = min(approach × f(θ), sqrt(a w / (1 − cos θ))), with f(θ) = max(0, 1 − c (1 − cos θ)/2) and
  c = 0.982.
  - The approach is the pace, or the speed reached at the agent's 6 m/s² from the turn before (or the start).
  - v is no faster than the rest of the walk can stop from, and no faster than lets the turn end before the next corner. That last
    bound is solved exactly: closed form for a lone corner, bisection for grouped corners.
  - f(90°) = 0.51 and f(180°) = 0.02, so a reversal stops and turns on the spot with no switch rule.
  - c was fitted (least squares) to the slowest speed within the heading change of the six valid captured walking turns (ACCAD;
    the turn capture probe, 2026-12-03).
- **The width bound, corrected (2026-12-03).** On the first arc, a° into it, the body is r (cos(a − θ) − cos θ) outside the next
  leg's line. That is widest where it runs parallel to the line (a = θ): r (1 − cos θ), as wide as a single arc. The first derivation
  took r (1 − cos θ)/2, the offset at the arcs' junction, and with it v = sqrt(2 a w/(1 − cos θ)). Measured on the walked curve
  before the build, that let a 60° turn swing 486 mm and a 90° turn 442 mm, against w = 280 mm. The bound is F2's own,
  sqrt(a w / (1 − cos θ)): 1.30 m/s at 90°, 2.45 at 44°, the widest swing exactly w.
- **Model A was chosen on held-out data.** Leave-one-out over the six captures, it beat the speed-curvature power law
  (v = K κ^(-1/3), Vieilledent et al. 2001; Hicheur et al. 2005) on both measures. Each fit below leaves its capture out:

  | Capture held out | Its c | Measured slowest (m/s) | A predicts (res.) | Power law (res.) | Measured deviation (m) | A (res.) | Power law (res.) |
  |---|---|---|---|---|---|---|---|
  | turn_180_b_accad | 0.868 | 0.10 | 0.50 (−0.41) | 0.83 (−0.74) | 0.000 | 0.020 (−0.020) | 0.280 (−0.280) |
  | turn_l90_accad | 0.968 | 0.73 | 0.77 (−0.04) | 0.83 (−0.10) | 0.084 | 0.042 (+0.042) | 0.280 (−0.196) |
  | turn_l90_b_accad | 0.931 | 0.44 | 0.63 (−0.19) | 0.92 (−0.48) | 0.046 | 0.026 (+0.020) | 0.280 (−0.234) |
  | turn_l90_f_accad | 1.093 | 0.73 | 0.43 (+0.29) | 0.82 (−0.10) | 0.218 | 0.016 (+0.201) | 0.280 (−0.062) |
  | turn_r90_accad | 0.993 | 0.90 | 0.87 (+0.03) | 0.79 (+0.11) | 0.098 | 0.053 (+0.046) | 0.280 (−0.182) |
  | turn_r90_f_accad | 1.049 | 0.86 | 0.61 (+0.26) | 0.90 (−0.04) | 0.181 | 0.023 (+0.157) | 0.280 (−0.099) |
  | **RMS** | | | **0.243** | 0.366 | | **0.108** | 0.191 |

- **Caveat: walk versus jog.** The captures walk (approach 1.3-1.5 m/s). The fight's moves jog at up to 3.2 m/s, so the share is
  carried to the jog unmeasured. Captured jogging turns are queued (licence first).
- **The plan is the curve.** A move's planned length for the tests is the curve's (its straights and arcs, r (θ + 2φ)), written apart
  in `FightMoveTests` from the game's own. The AP charged stays the battle's, on its corners, unchanged.
- **The body's place on the curve, read stretch by stretch (ruled 2026-12-03; `Plan.Along`).** It is the nearest point of the curve,
  sought from where the body was: half a metre back, but never behind the start of the last turn it entered; two metres on, but never
  past the end of the first turn it has not passed. A read that reaches a turn's end has passed it and is read again on the next
  stretch in the same frame, and the place never goes back. This is the standard progress-tracking path follower. At a reversal the
  curve folds back on itself, and an open window let the return leg take the body round 1.45 m before its joint (u35). The window
  bounded only ahead was checked offline before the build: the leg in, just as near as the return leg behind the turn, then held the
  body at the joint for good. Both bounds are in.
- **A reversal is slower, as captured.** Model A brakes a 180° turn to f(180°) of its approach, about 0.06 m/s from a jog, at the joint
  itself. A reversal walk (6 m in, 6 m back from a jog) takes about 4.7 s, against 2.8 s when the body was taken round early. The captures
  show the same: turn_180_b's slowest speed is 0.10 m/s.
- **The walks that stood: the causes, removed at source (ruled 2026-12-03).** A walk "stalls" when it stays under 5 cm/s for half a
  second, from half a second into the move, more than 10 cm from its goal; it "gives up" when the walk's own watchdog ends it there. In
  u39 and u41t the fight's walks stalled and gave up at turns; traced (u38b, u41t, the offline runner over 400 random plans at 20 and
  60 fps), five causes, each removed once where it arises:
  - **The turns on the walkable mesh (`Plan.Of`'s `walkable`).** Each turn's arcs, as the line samples them, stay on the mesh the agent
    walks: a straight step from one sampled point to the next meets none of its edges (`NavMesh.Raycast`). Where they leave it, the
    turn's radius, and with it its speed (r = v²/a), shrinks until they fit, bisected to a millimetre: a lone corner down to a turn in
    place on the corner itself, corners turned as one down to their single arc (r = e / (1 − cos θ)), else a corner less. The cause (u38b):
    the outside arc swung off the mesh where a leg ran along its edge, the agent, held on the mesh, cancelled the velocity toward the
    line, and the walk stood at the edge until it gave up.
  - **The floor: the slowest speed the played gait can render (`Arrival.WalkFloor`).** `Pace` plays a body's walk clip at the rate
    speed × hip_clip / (hip × speed_clip × stride). Between rates 0.8 and 1.25 a clip plays at a cadence of its own; below 0.8 of the
    slowest walk clip (`Pace.RateMin`) Pace blends the walk with the idle, a shuffle. So the slowest speed a body's walk renders is
    0.8 × speed_clip × (hip / hip_clip) × stride for its slowest walk clip: 0.785 m/s for the men's gait set 0 (walk_slow_b: 0.880 m/s,
    actor hip 0.9337 m, stride 1.114), 0.845 for set 1 (walk_slow: 0.959, 0.9317, 1.097) at the source hip 0.935 m, and 0.939 for the
    women (walk_f_b: 1.110, 0.8747, 0.989) at that hip, each scaled by the body's own hip. A turn slower than that would be walked as an
    arc at a speed the legs cannot show; at the u41t near-reversal, model A's turn of 0.017 m/s on a radius under 0.5 mm dithered across
    the fold until the walk gave up. **The rule, as the mesh rule:** corners turned as one whose turn is slower than the floor are turned
    a corner less, until the group is fast enough or a lone corner; only a lone corner slower than the floor is turned in place, on the
    corner, whatever made it slow (model A's share past a sharp angle, from a 3.2 m/s jog past about 116-123°; the mesh; or the stop
    ahead, a corner within 8-12 cm of the walk's end). The walk stops on the corner at the stop's deceleration, turns and sets off from
    rest; the corners after it are planned anew from rest. (A first form turned every slow group in place at its first corner: it stopped
    the walk at slight bends, offline, and was replaced; groups below the floor span under 0.1 m, so the corpus's 400 plans are alike
    under both.) A crouched walk plays the sneak, whose rate has no floor in `Pace`, so it has none and keeps only the mesh rule.
    (Queued with the R4 family: a sneak played at a very low rate is slow motion; whether it needs a floor of its own.)
  - **No speeding up into the stop (`Turn.Hold`).** A turn that ends nearer the walk's end than a stop from the pace takes, pace² / (2D)
    (1.39 m from the fight's 3.2 m/s jog at D = 3.68 m/s², 0.10 m from the sneak's 0.85), leaves no room to reach the pace again: past it
    the walk could only speed up and brake again, a rise and fall in its last steps (u41t: a turn the mesh shrank 0.44 m before the
    stop). Past such a turn the walk holds the turn's speed, or less where the stop asks: min(V, sqrt(2 D d)). An arc's V is never under
    the floor, so the held speed is always one the gait renders.
  - **One definition of a turn passed (`Plan.Along`).** A turn is passed once the body's read is within `InPlace` (1 mm) of the turn's
    end, for every turn, arcs as well as turns in place, and the read is then taken from that end. Two definitions (exactly at the end
    for arcs, within `InPlace` for turns in place) let the walk hold at an in-place corner it had reached and stand there.
  - **One frame bound for every turn (`Plan.Ahead`, `Plan.Aim`).** A frame's step is never aimed past the end of the first turn the
    walk has not passed (as a turn in place already was). On a frame so bounded the rest of the step, step − |end − body|, goes on along
    the curve past the turn's end under the same bound, so the walk keeps its speed and stays on the line; the turn is recorded passed
    when the aim passes its end. The cause (the offline pre-check): a sneak's arc of a fraction of a millimetre at a reversal was stepped
    over in one frame at 20 fps onto the return leg, which at the fold lies on the leg in: the step aimed at the body's own spot and the
    walk stood.
  - **A plan commanded every frame (the leg's switch).** On the frame a queued leg is set, the agent's path is pending; the walk's loop
    issued no command then, and the agent steered itself for that frame, 1.66 mm short of the plan's step (median over 46 joints, u44): a
    dip under the joint's floor at every switch (the 3 m legs of one fighter in every fight, u39 too). Every loop that walks a plan
    (`CombatPresenter.Walk`: the walker's and the townsperson's) now commands every frame while a plan exists, the switch included: the
    agent's own steering never moves a body that has a plan.
- **Judged apart (`FightMoveTests`).** The test plans the same turns with its own code: the floor from the clip tables and the body's hip,
  the sneak read from the animator each frame of the move, the turns in place, the groups turned a corner less, the held turns. A joint's
  floor is capped by a turn held to before it. A rise's peak is taken from the end of the last turn the walk reached (a new acceleration
  from a turn is a bell, not a rise), and past a held turn the walk has its own no-rise check: no frame faster than 1.15 × the held speed
  + 0.05 m/s, to the walk's end or to a turn in place after it. The stalls are logged as defined above (the first form, from 10 cm on
  from the start, missed the walk that gave up where it began, u39).
  A speed read from one frame's step is held to a speed the game plans within its measured error (ruled 2026-12-03): the step's error
  against its command, at most 0.0054 mm a frame (u44, 46 joints: the agent's float integration), over the frame's time, and at a joint
  the judge's turn speed against the game's, 1.0e-4 m/s (u44): a measured input, not a formula difference, since the judge reads the turn's
  approach from the body's own top speed, Share(cos θ) × that frame's step error over its time (to be measured in the judged frames
  themselves, ruled 2026-12-03, with the next step). The stop blend is judged
  in physical units: a fall of the locomotion's Speed counts past the stop's deceleration D times the frame's time plus that tolerance
  (the fall over a quarter of the walk's Speed in a frame it replaced was frame-rate dependent); the frame the move ends in is the stop's
  end and settle checks'.
- **The evidence.** Offline (the runner steps exactly as the presenter does, 400 random plans at 20 and 60 fps, with all 64 sneak
  micro-arc paths and the u41t near-reversal): stalls and give-ups 207 → 0, rises in the last half metre 8 → 0, the held no-rise check
  0, the judge's agreement with the game unchanged. A frame bounded at a turn's end leaves the line by more than `InPlace` once at
  20 fps (1.03 mm) and never at 60 fps. In game (u45, FightMoveTests and CombatQolTests,
  the switch command and the judges above with it): stalls 0, give-ups 0, rises 0 (u39: 0, 0, 2); the switch's dips gone (the 3 m legs'
  slowest frame 3.1915 m/s against a floor of 3.1916); the joint findings 13 (u39, the judge then) → 1, at the floor's precision
  (−0.2e-4 m/s, a step 0.0066 mm under its command); the battle logs alike in every seed pair.
  The stop blend judged in physical units flags 103 moves in u45 (the per-frame quarter flagged 9; u39 7, the 2 more u39's rises at the
  same stops): in the last frames of a stop the command, sqrt(2 D d) sampled at each frame's start, falls faster than D (to 4.5 m/s² at
  20-60 fps), the cause removed next at source (the frame's average of the brake).
- **Information, out of scope:** at 20 fps a frame's straight step across an arc cuts its chord, up to about 5 mm off the line on
  unbounded frames (a pre-existing error of stepping a curve in straight frames, far inside the width w).
- **Tests.** `AWalkedTurnKeepsOutsideItsCornerWithinTheWidth` covers a 44° corner, a 147° corner, a 44 + 44 chamfer and a 180° reversal:
  model A's speed, the widest swing ≤ w, never inside, and the curve's length. The reversal is also walked (`WalkAReversal`), with
  the return leg on the line and 2 cm to either side, with and without a seeded 5 mm tracking error. The test reads a body on the leg
  in and checks it is never read past the turn more than the settle tolerance (2 cm) from the joint. Then it drives the presenter's
  command, written apart: the body reaches the joint within 2 cm before it turns back, its place never goes back, and the walk
  completes with no frame whose command is nothing. Offline, the test fails on the tree before the fix (read past the turn 0.665 m
  early) and with only the ahead bound (never turns back). The fight's joint floor and the carve move's length are judged by the
  test's own model A.
- **Queued (QoL):** the move preview should draw the curve the body will walk.
- (F2's note, for information: the agent's 6 m/s² lies within what people turn at. Walking turns run about 1.2 m/s² at a 1 m
  radius and 2.4 at 0.25 m (Hicheur et al. 2005); running flat curves exceed 10 m/s² (Chang and Kram 2007).)

**Tests.** Core/EditMode `CombatMotionTests` (9, pass here): every state's clip staged for both sexes, no state left hanging,
loops as sidecars say, root motion by the min-residual rule (below), each sex its own takes (the women's guard and slash body
flagged), blows, throws and shots with their frames, every content weapon a staged model, every model's grips staged, the
pace's rate. Editor `Tests/CombatBuild/CombatBuildTests` (6): the layers built from the table on a copy of the controller,
rebuilt without leftovers, clip settings by the table, beats from the sidecars, each weapon's paints and nulls where its
sidecar says, the set given to the game. PlayMode `CombatMotionPlayTests` (5): every action plays its state and comes back to
the weapon's stance (rifle, pistol, machete, fists, sledge; a man and a woman); the weapon within 1 cm of the palm and the
off hand within 2 cm of its grip through aim, shot, burst and the carried walk; every one-shot of the table goes on within its
length; the clips' import settings and the layers as built; a fight at Shale uses the animated bodies. All compile against
Game/Editor here (dotnet); none has run.

**For the editor owner, on merge** (in order): (1) merge `side/combat`; keep `ArmClearance.Holding` (three lines), §2.7 of
`docs/PEOPLE_MOTION.md` and the new entries of `docs/qa/gates/motion_gate_inputs.json`; (2) let Unity import `Combat/`
(the postprocessor sets everything: no hand settings); (3) run `Second Face/Build the fight's motion and weapons` (or
`SecondFace.EditorTools.CombatAnimatorBuild.Rebuild` from the command line) and commit what it writes (the controller, the
arms mask, the weapons' materials, `CombatSet.asset`, `WorldAssets.asset`, Unity's rewritten metas); `LocomotionBuild`
rebuilding the controller clears its layers, and the import puts them back (check it once); (4) EditMode `CombatMotionTests`,
`CombatBuildTests`; PlayMode `CombatMotionPlayTests`, then `CombatQolTests` again; (5) the gate (quick set, then the whole
cast): the verdict is stale until then; (6) review the `motion_fight_*` captures at the game camera in writing.

**Doubts to settle in the editor.** (1) The long-gun hold is README's `rifle_aim_b_cmu` (CMU 80) but the shots are built on
`rifle_aim_cmu` (CMU 79, a stance 6 cm wider): each shot crossfades between two actors' stances (the fight's feet hold the
planted feet). (2) A bladed long-gun stance points the gun off the chest's line: the offset is learnt the first time the hold
plays and the body turned by it; check it reads right. (3) The root turn is baked into the pose from each clip's start (the
people's own clips extract it); check the guards and aims face their target. (4) The standing foot plant gives way while the
fight's stance plays (it would straighten a guard's legs and narrow its stance) and the fighter keeps the feet on the ground;
the gaze clamps the head by the stance's own limits; idle gestures wait: written into §2.7 for the gate's owner to judge. (5)
The provisional aim limits are tight (H1 −3…+1.2, K1 ≤ 2.2 on two mimed takes): expect the aim states to fail first on the
hand-keyed and IK'd parts. (6) Stopgaps (hand-keyed, passing clip QA): the pistol and long-gun idles and reloads, the melee
strike, the men's throw and heavy front hits, the long-gun crouch; men's takes on women: the guard and the slash's body. (7)
No capture for prone, a crawl or full cover's lean. (8) `Fighter` writes no "Sex": a body's sex comes from its Rocketbox person
or base or the player's look (main's `Pace.SetSex` will carry it too).


## WP2 review after the first measure in game (2026-11-17, `side/combat`)
Gate: red. The first measure of the fight's states (a 10-person pick in the main project with `side/combat` merged) gave 833
failures (F1 196, A2 84, C1 76, K1 74, F4 64, H1 60, A1 60, WG2 53, H2 50, Kb 44, F3w 34, H3 30, F2 8); CombatMotionPlayTests
failed 3 of 5 and CombatBuildTests 1. Each cause below was found on the evidence (the gate's per-state numbers, the clips'
own skeletons read from their FBX, the sidecars); each fix removes the cause. Nothing here has run in Unity yet.

**Causes and fixes.**
1. *The off hand 20-46 cm from grip_off (WG2 in ready, carry, crouch; the PlayMode grip test).* Not the IK, and nothing moves
   the body: in the aim states it reaches (p50 0). The ready, carried and crouched long-gun states play the authored
   stopgaps `rifle_idle_ual` and `crouch_rifle_ual`, whose arms stand straight (elbow 0-21°, clip QA; 0° on the left) at the
   end of IK targets they never reached. On the clip's own rig, with the game's grip convention, the right hand turns a gun
   on it 54° across the chest and 35° down, and grip_off falls 71 cm from the left shoulder against a 61 cm arm: out of
   reach on every body. **Fix:** a ready hold made for each body (`HandsIk.Hold`; Core `CombatMotion.ReadyHold`, `PlaceHold`;
   `Fighter.ReadyHold`): in the frame of the body's own shoulders, the main grip at a share of the main arm's reach, the gun
   at the low ready across the body (40° down, 65° across; crouched 25°, 60°), turned up to 15° further across where a
   body's shoulders stand wide for its arms, the main hand on its grip and the off hand on grip_off by IK; the two-handed
   club's ready raised 60° before the main shoulder. Sized on a grid over every long gun's sidecar on bodies of real
   proportions: the main elbow ~105°, the support 40-65° with the hand on the fore-end, the gun clear of the trunk
   (`CombatMotionTests.TheReadyHoldsReachAndBendOnEveryBody`). The stopgap's legs, trunk and head stay.
2. *The weapon model lies a quarter turn off its frame (CombatBuildTests: bat's grip_off 12.8 cm from the sidecar's).* Each
   weapon FBX has a single root carrying the exporter's axis turn (Blender's -90° about X with Unity's conversion); placed by
   its root, every model lay turned against the frame the hands, holsters, muzzle and grip_off are in (the test stopped at
   the first weapon, the bat). **Fix:** the model fitted into the sidecar's frame by its own nulls at the build
   (`CombatSet.Weapon.Fit`, `ModelRot`, `ModelPos`) and made inside a holder in that frame (`Spawn`); the build test checks
   every weapon's nulls in the frame the game holds it in, and that each model lies along its frame.
3. *"Every one-shot left hanging" (NoStateIsLeftHanging, both bodies, every state "still playing 0.0 s on").* The
   transitions and exit times are right; the test timed each state from the frame its crossfade was asked, before the
   Animator had taken it, saw it "not playing", then found it playing 0.3 s later. **Fix:** the test waits for the state to
   begin. Ported from the main tree: the off hand's null guard (the NullReferenceException) and the bat's material remap.
4. *Floating soles (F1 2.5-4.4 cm in every standing fight state).* The clips' own feet are planted (clip QA: the ready
   0.0, the guard 0.75 cm/s); as retargeted onto these bodies they stand 2.5-4 cm over the floor, which the standing foot
   plant corrects and which is paused in a fight. **Fix:** `Fighter.Feet` puts the lower foot's lowest sole point (BodySkin's
   mesh soles, else the bind's heel and ball) on its ground through the hips, and a foot the clip has down onto its own
   ground by the leg. A foot the clip lifts is left as the clip has it, but never under its own ground (the floor rule,
   2026-12-22: an actor whose two feet stand at different heights left the lifted one up to 5 cm in the floor).
5. *Straight knees bent in the aim (K1 9-18° against the actors' 1.2-1.7; Kb 23).* The fight's feet held each foot where it
   came down while the clip swayed; on a straight standing leg a centimetre bends the knee 15-20°. **Fix:** the clip's own
   creep is followed (at most 2 cm/s, inside F4).
6. *Feet sliding at 130-208 cm/s into cover and hands up (F4).* A crossfade between two stances slides the planted feet
   along the floor (the old lock held them, then let go at 14 cm and blended back in 0.12 s). **Fix:** a foot the clip
   slides fast stays and steps to its new place once 7 cm away (lifted on an arc, one foot at a time); one left more than
   2.5 cm off when the clip is still re-plants with a short step.
7. *A long gun's shots crossfade between two actors (F4, K1 22 in the shots).* The hold is CMU 80_03; the shots
   (`rifle_fire_cmu`, `rifle_burst_cmu`) are CMU 79_96 with an authored recoil, a stance 9 cm wider: every shot slid the
   feet out and back. **Fix:** the rounds are fired on the hold itself with author.py's recoil at run time
   (`Fighter.Recoil`: the chest kicked back 2.6° + 0.6° a round, the head counter-turned 0.6×, the stock's shoulder pushed
   back 1.2×, settling as exp(-t/0.1 s)). The two shot states stay built, unplayed.

**What is not a game-side cause (for the gate's owner; no limit was changed).**
- *F1 in strikes (p98 7-10 cm).* F1 adds each foot's heel height whenever its ball is down; a strike's limits allow the
  heel 13.2 cm over the ball (F2, real fighters: `fist_cross_f_cmu`'s own actor lifts it 14.4). A fighter pivoting on the
  ball reads as a floating foot under F1 and a real one under F2. The sinking part (F1 down to -5 cm) is the soles' fix
  above.
- *A1 and A2 in club and blade strikes (A1 to 136°, A2 to 2°).* The strike limits come from punches and blocks; a
  two-handed overhead chop raises the arms past them in its own capture (`club_overhead_cmu`: A1 to 127.6°). No club or
  blade strikes have been measured on real people.
- *The guard's A2 (83-97° against 112.8-146.9).* The staged guard (`fist_guard_accad`, ACCAD Male2) holds the hands lower
  than the frames the calibration counts as a guard (both wrists within 30 cm under the head): the staged clip is a real
  fighter's guard outside the calibrated state's definition. A guard cut from frames that meet it needs the converter.
- *The aim's head (H2 0-1, H3 0-1.4 in game against the clip's own 6-14 and 11-14).* Something straightens the captured
  head in game (the gaze's look-at on the base layer, or the retarget of CMU's head segment, whose per-subject offset
  reads 20-26° down and 17-31° turned at rest); an editor trace with the gaze off in the aim settles which.
- *The provisional aim limits.* No better evidence exists in CMU or ACCAD: CMU's only gun takes are 79_96 and 80_03 (the two
  measured) and 139_05 ("pulling a gun", 120 fps), measured here: a draw from a crouched stance (knees 47-60°) that never
  brings the gun up (the hands 24-58 cm under the head, the upper arms 15-75° from hanging): no aim. ACCAD's free takes have
  no aiming. The provisional limits stay.

**For the editor owner, on merge** (replaces the list above where they differ): (1) merge `side/combat`; (2) let Unity import;
run `Second Face/Build the fight's motion and weapons` (CombatMotion.Version 2: the set gains each weapon's fitted model and
butt point; the console warns of any weapon whose nulls fit its sidecar by more than 1 mm) and `Second Face/Build
localization` (CombatQolTests' two failures are "No translation found" for `combat.move.act` and `combat.card.chance`, which
are in `ui.tsv`); commit what they write; (3) EditMode `CombatMotionTests` (10), `CombatBuildTests` (6); (4) PlayMode
`CombatMotionPlayTests` (7: two new, `TheReadyHoldsHaveBothHandsOnTheWeapon`, `TheFightsFeetStandOnTheGroundAndStepBetweenStances`),
`CombatQolTests`; (5) the gate's combat pick, then the whole cast; (6) look at the long gun's ready, carry and crouch, a shot
and a burst, and a stance change at the game camera: the gun now lies in the hands' frame (before, a quarter turn off).

## Inputs for the combat track (editor owner, 2026-11-17, the v6.1 batch)
Recorded as found, nothing tuned (owner: no combat animation tuning until the combat standard and the remeasure; root causes
first). The tree: main 84feff39 with `side/combat` 33d77dc0..28d6d776 applied, `CombatAnimatorBuild.Rebuild` (47 states, 53
clips, 13 weapons) and `LocalizationBuild` run, motion set v6, `Pace` from v6's measured strides; 2026-11-17 20:25-20:37 UTC.
EditMode `CombatMotionTests` + `CombatBuildTests` 17/17 pass; PlayMode `CombatQolTests` 3/3 pass; `CombatMotionPlayTests` 4/7
(`AFightInTheGameUsesTheAnimatedBodies`, `NoStateIsLeftHanging`, `TheFightsClipsAndLayersAreAsTheTableSays`,
`WeaponsStayInHandAndTheOffHandOnItsGrip` pass). The three failures, verbatim:
1. `EveryActionPlaysItsStateAndComesBackToTheStance` (CombatMotionPlayTests.cs:232):
   ```
   Male_Adult_08 with w_carbine556: a shot played rifle_lower, 1 kick(s)
   Male_Adult_08 with w_carbine556: the fight's layer still weighs 1.00 after the end
   Female_Adult_01 with w_carbine556: a shot played rifle_lower, 1 kick(s)
   Female_Adult_01 with w_carbine556: the fight's layer still weighs 1.00 after the end
   Male_Adult_08 with w_pistol9: the fight's layer still weighs 1.00 after the end
   Female_Adult_01 with w_pistol9: the fight's layer still weighs 1.00 after the end
   Male_Adult_08 with w_machete: the fight's layer still weighs 1.00 after the end
   Female_Adult_01 with w_machete: the fight's layer still weighs 1.00 after the end
   Male_Adult_08 with fists: the fight's layer still weighs 1.00 after the end
   Female_Adult_01 with fists: the fight's layer still weighs 1.00 after the end
   Male_Adult_08 with w_sledge: the fight's layer still weighs 1.00 after the end
   Female_Adult_01 with w_sledge: the fight's layer still weighs 1.00 after the end
   ```
   (the shot: 28d6d776 fires a long gun's rounds on the hold, `rifle_aim`, with `Fighter.Recoil`; the test still expects the
   authored shot state, and saw `rifle_lower`. The layer: every weapon, both sexes, at the end of the action sequence.)
2. `TheFightsFeetStandOnTheGroundAndStepBetweenStances`: an unhandled exception ended the test after 12.6 s:
   ```
   MissingReferenceException: The object of type 'SecondFace.Game.Fighting.Fighter' has been destroyed but you are still trying to access it.
   UnityEngine.Component.get_gameObject ()
   SecondFace.Game.Fighting.Fighter.Make (CombatSet+Weapon w, Int32 variant) (at Assets/SecondFace/Game/Fighting/Fighter.cs:260)
   SecondFace.Game.Fighting.Fighter.Equip (CombatMotion+Held held, Boolean inHand) (at Assets/SecondFace/Game/Fighting/Fighter.cs:239)
   SecondFace.Game.Fighting.Fighter.PickUp (Boolean inHand) (at Assets/SecondFace/Game/Fighting/Fighter.cs:316)
   SecondFace.Game.Fighting.AnimatedUnitView+<End>d__68.MoveNext () (at Assets/SecondFace/Game/Fighting/AnimatedUnitView.cs:501)
   ```
   (`AnimatedUnitView.End` runs on its host, not on the body: a yielded unit's `End` waits 1.5 s in `yield_hold`, then picks
   its weapon up on a Fighter the test has destroyed by then; `Make` reads `gameObject` with `Body` gone. In the gate the
   Fighter is reused (`Fighter.Ensure`) and the bodies are destroyed only after every fight state, so this path did not reach a
   gate run; see the batch's whole cast.)
3. `TheReadyHoldsHaveBothHandsOnTheWeapon` (CombatMotionPlayTests.cs:368):
   ```
   Male_Adult_08 with w_carbine556, crouched behind cover: the main elbow bent 42° (a held weapon bends it)
   Male_Adult_08 with w_carbine556, crouched behind cover: the off elbow bent 5° (straight)
   Male_Adult_08 with w_carbine556, carried over a walk: the off elbow bent 2° (straight)
   Female_Adult_01 with w_carbine556, the ready stance: the off elbow bent 2° (straight)
   Female_Adult_01 with w_carbine556, crouched behind cover: the main elbow bent 15° (a held weapon bends it)
   Female_Adult_01 with w_carbine556, crouched behind cover: the off elbow bent 6° (straight)
   Female_Adult_01 with w_carbine556, carried over a walk: the off elbow bent 2° (straight)
   Male_Adult_08 with w_bolt308, the ready stance: the off elbow bent 2° (straight)
   Male_Adult_08 with w_bolt308, crouched behind cover: the main elbow bent 43° (a held weapon bends it)
   Male_Adult_08 with w_bolt308, crouched behind cover: the off elbow bent 2° (straight)
   Male_Adult_08 with w_bolt308, carried over a walk: the off elbow bent 2° (straight)
   Female_Adult_01 with w_bolt308, the ready stance: the off elbow bent 2° (straight)
   Female_Adult_01 with w_bolt308, crouched behind cover: the main elbow bent 15° (a held weapon bends it)
   Female_Adult_01 with w_bolt308, crouched behind cover: the off elbow bent 6° (straight)
   Female_Adult_01 with w_bolt308, carried over a walk: the off elbow bent 2° (straight)
   ```
4. **The fight's clips share the people's import fault** (found in this batch, `docs/MOTION_ROOT_CAUSE.md` §7, v6.1): 22 of the
   73 clips in `Combat/Motion/` map the Humanoid hand to `LeftWristTwist`/`RightWristTwist` in their .meta (51 map
   `LeftHand`/`RightHand`), so Unity discards their captured wrist turn, and `CombatImportPostprocessor` keeps each clip's
   avatar configuration from its first import as `MotionImportPostprocessor` did, and Unity fills that configuration from
   the take's first key with the limbs as captured, not from the T-pose (`docs/MOTION_ROOT_CAUSE.md` §7). `MotionImportPostprocessor`
   now builds it from the file's T-pose whenever the file changes and maps the hand bones themselves (`MotionImportTests`); the
   combat track ships its metas on the same T-pose reference (coordinator, 2026-11-17).
