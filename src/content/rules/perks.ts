import type { PerkDef } from '../../engine/stats/sheet';

/**
 * Perks, one pick every 2 levels. Prefer perks that unlock new verbs (flags handled by systems)
 * over flat bonuses.
 */
export const PERKS: Record<string, PerkDef> = {
  // --- Combat
  quick_draw: { id: 'quick_draw', name: 'Quick Draw', desc: 'Swapping weapons and reloading cost 1 AP less.', req: { level: 2, attrs: { reflex: 5 } }, flags: ['quick_draw'] },
  marksman: { id: 'marksman', name: 'Marksman', desc: '+4 m effective range.', ranks: 2, req: { level: 2, attrs: { senses: 6 } }, mods: [{ target: 'derived:sightRange', add: 4 }] },
  brute: { id: 'brute', name: 'Brute', desc: '+3 melee damage. Unlocks Knock Down (2 AP).', ranks: 2, req: { level: 2, attrs: { brawn: 6 } }, mods: [{ target: 'dmg_melee', add: 3 }], flags: ['shove'] },
  bonebreaker: { id: 'bonebreaker', name: 'Bonebreaker', desc: 'Melee and unarmed attacks are twice as likely to cripple limbs.', req: { level: 6, skills: { melee: 60 } }, flags: ['easy_cripple_melee'] },
  sniper_eye: { id: 'sniper_eye', name: 'Eye for Weakness', desc: '+5% critical chance on aimed shots.', ranks: 2, req: { level: 6, attrs: { senses: 7, fortune: 4 } }, flags: ['aimed_crit'] },
  mechanics_eye: { id: 'mechanics_eye', name: "Mechanic's Eye", desc: "Shows the condition of enemy weapons. Aimed shots can jam worn weapons.", req: { level: 6, skills: { mechanics: 60 } }, flags: ['see_condition', 'jam_shot'] },
  gunslinger: { id: 'gunslinger', name: 'Gunslinger', desc: 'Pistol shots cost 1 AP less.', req: { level: 10, skills: { firearms: 75 } }, flags: ['pistol_ap'] },
  hold_the_line: { id: 'hold_the_line', name: 'Hold the Line', desc: '+3 Armour while in cover.', req: { level: 10, attrs: { grit: 6 } }, flags: ['cover_dt'] },
  last_stand: { id: 'last_stand', name: 'Last Stand', desc: 'Below 25% HP: +2 AP and +10% hit chance.', req: { level: 14, attrs: { grit: 5 } }, flags: ['last_stand'] },
  overwatch: { id: 'overwatch', name: 'Overwatch', desc: 'End your turn with 4 or more AP to go on Overwatch and shoot the first enemy that moves in sight.', req: { level: 14, attrs: { senses: 6, reflex: 6 } }, flags: ['overwatch'] },
  // --- Survival / exploration
  pathfinder: { id: 'pathfinder', name: 'Pathfinder', desc: 'Travel is 25% faster, and you detect ambushes more often.', req: { level: 2, skills: { survival: 40 } }, flags: ['fast_travel', 'spot_ambush'] },
  pack_mule: { id: 'pack_mule', name: 'Pack Mule', desc: '+25 kg carry weight.', ranks: 2, req: { level: 2, attrs: { brawn: 5 } }, mods: [{ target: 'derived:carry', add: 25 }] },
  rad_eater: { id: 'rad_eater', name: 'Rad-Eater', desc: '+25% Radiation Resistance. Irradiated food gives half as much radiation.', req: { level: 6, attrs: { grit: 6 } }, mods: [{ target: 'derived:radResist', add: 25 }], flags: ['rad_food'] },
  field_medic: { id: 'field_medic', name: 'Field Medic', desc: 'Healing items restore 40% more HP. Treat crippled limbs without a Doctor\'s Bag.', req: { level: 6, skills: { medicine: 60 } }, mods: [{ target: 'heal_items', mul: 1.4 }], flags: ['field_surgery'] },
  ghost_step: { id: 'ghost_step', name: 'Ghost Step', desc: 'Sneak at almost walking speed. In combat, enter stealth when no enemy can see you (1 AP).', req: { level: 10, skills: { stealth: 70 } }, flags: ['fast_sneak', 'combat_sneak'] },
  handloader: { id: 'handloader', name: 'Handloader', desc: 'Craft ammunition from scrap and powder at camp.', req: { level: 6, skills: { mechanics: 50 } }, flags: ['handload'] },
  scavenger: { id: 'scavenger', name: 'Scavenger', desc: 'Find more ammunition and scrap in ruins.', req: { level: 2, attrs: { fortune: 6 } }, flags: ['more_loot'] },
  // --- Social / mind
  confessor: { id: 'confessor', name: 'Confessor', desc: 'Each character with Trust 50 or higher tells you one secret: a hidden location or useful information.', req: { level: 6, attrs: { presence: 6 } }, flags: ['confessor'] },
  silver_tongue: { id: 'silver_tongue', name: 'Silver Tongue', desc: '+10 Speech. Failed Speech checks can be retried once.', req: { level: 2, attrs: { presence: 6 } }, mods: [{ target: 'skill:speech', add: 10 }], flags: ['speech_retry'] },
  haggler: { id: 'haggler', name: 'Haggler', desc: 'Buy for 10% less and sell for 10% more.', req: { level: 2, skills: { barter: 40 } }, mods: [{ target: 'price_buy', mul: 0.9 }, { target: 'price_sell', mul: 1.1 }] },
  cold_reader: { id: 'cold_reader', name: 'Cold Reader', desc: 'Shows each character\'s Trust, Affection and grudges. Perception and Intelligence checks in dialogue are 3 easier.', req: { level: 6, attrs: { wits: 6, senses: 5 } }, flags: ['see_mood', 'detect_lies'] },
  leader: { id: 'leader', name: 'Leader', desc: '+1 party size. Companions gain +1 AP.', req: { level: 10, attrs: { presence: 7 } }, mods: [{ target: 'derived:companions', add: 1 }], flags: ['leader'] },
  terrifying: { id: 'terrifying', name: 'Terrifying', desc: 'Enemies lose 50% more morale when you damage them or demand surrender.', req: { level: 10, attrs: { brawn: 6 } }, flags: ['terrifying'] },
  // --- Science / tech
  hacker: { id: 'hacker', name: 'Hacker', desc: '+1 hacking attempt. Terminals show hints.', req: { level: 2, skills: { science: 50 } }, flags: ['hack_hint'] },
  chemist: { id: 'chemist', name: 'Chemist', desc: 'Chems last twice as long. Craft chems at camp.', req: { level: 6, skills: { science: 60 } }, flags: ['long_chems', 'brew'] },
  old_world_scholar: { id: 'old_world_scholar', name: 'Old-World Scholar', desc: 'Read damaged pre-Burn records. Discoveries give more XP.', req: { level: 6, attrs: { wits: 7 } }, flags: ['scholar'] },
  // --- Fortune
  strange_luck: { id: 'strange_luck', name: 'Strange Luck', desc: 'Rare random encounters occur more often.', req: { level: 2, attrs: { fortune: 7 } }, flags: ['odd_encounters'] },
  better_criticals: { id: 'better_criticals', name: 'Mean Streak', desc: 'Critical hits deal 50% more damage.', req: { level: 10, attrs: { fortune: 6, senses: 6 } }, mods: [{ target: 'crit_dmg', mul: 1.5 }] },
  // --- General
  toughness: { id: 'toughness', name: 'Toughness', desc: '+2 Armour and +10% Damage Resistance.', ranks: 3, req: { level: 2 }, mods: [{ target: 'derived:dt', add: 2 }, { target: 'derived:dr', add: 10 }] },
  quick_learner: { id: 'quick_learner', name: 'Quick Learner', desc: '+10% XP.', ranks: 2, req: { level: 2, attrs: { wits: 5 } }, mods: [{ target: 'xp', mul: 1.1 }] },
  lifegiver: { id: 'lifegiver', name: 'Second Wind', desc: '+4 max HP per level, including past levels.', ranks: 2, req: { level: 6, attrs: { grit: 4 } }, flags: ['lifegiver'] },
  educated: { id: 'educated', name: 'Educated', desc: '+2 skill points per level.', req: { level: 2, attrs: { wits: 6 } }, mods: [{ target: 'derived:skillPointsPerLevel', add: 2 }] },
  // --- Gunplay (verbs)
  double_tap: { id: 'double_tap', name: 'Double Tap', desc: 'After you hit with a pistol or rifle, your next shot at the same target costs 2 AP less.', req: { level: 4, skills: { firearms: 45 } }, flags: ['double_tap'] },
  suppressing_fire: { id: 'suppressing_fire', name: 'Suppressing Fire', desc: 'Unlocks Suppressive Fire: the target loses 2 AP next turn and will not leave cover.', req: { level: 6, skills: { firearms: 55 } }, flags: ['suppress'] },
  trick_shot: { id: 'trick_shot', name: 'Trick Shot', desc: 'Ricochet shots off hard surfaces to hit enemies in full cover (−25% hit chance).', req: { level: 10, skills: { firearms: 75 }, attrs: { senses: 7 } }, flags: ['ricochet'] },
  fan_the_hammer: { id: 'fan_the_hammer', name: 'Fan the Hammer', desc: 'Fire every round in a revolver at one target in a single action, with reduced accuracy.', req: { level: 8, skills: { firearms: 60 }, attrs: { reflex: 7 } }, flags: ['fan_fire'] },
  // --- Close quarters
  cleave: { id: 'cleave', name: 'Follow-Through', desc: 'Killing an enemy in melee grants a free attack on an adjacent enemy.', req: { level: 6, skills: { melee: 55 } }, flags: ['cleave'] },
  grappler: { id: 'grappler', name: 'Grappler', desc: 'Unlocks Grapple: hold an adjacent enemy. They cannot act and serve as a human shield until they break free.', req: { level: 8, skills: { melee: 60 }, attrs: { brawn: 6 } }, flags: ['grab'] },
  charge: { id: 'charge', name: 'Charge', desc: 'Move and attack in one action. Damage increases with distance covered.', req: { level: 4, attrs: { brawn: 6, reflex: 5 } }, flags: ['charge'] },
  // --- Explosives
  demolitions: { id: 'demolitions', name: 'Demolitions', desc: '+25% explosive damage and +1.5 m blast radius.', ranks: 2, req: { level: 4, skills: { explosives: 45 } }, flags: ['demolitions'] },
  cook_off: { id: 'cook_off', name: 'Cook-Off', desc: 'Your grenades explode in the air and ignore cover.', req: { level: 8, skills: { explosives: 60 } }, flags: ['airburst'] },
  mine_layer: { id: 'mine_layer', name: 'Mine Layer', desc: 'Place mines and traps in combat (3 AP).', req: { level: 6, skills: { explosives: 50 } }, flags: ['combat_mines'] },
  // --- Tech
  machine_tongue: { id: 'machine_tongue', name: 'Machine Tongue', desc: 'Science and Mechanics checks on terminals, machines and AIs are 15 easier.', req: { level: 6, skills: { science: 55 } }, flags: ['machine_talk'] },
  arc_tuner: { id: 'arc_tuner', name: 'Arc Tuner', desc: 'Energy weapons ignore 5 Armour and have a higher critical chance.', req: { level: 6, skills: { arc: 55 } }, flags: ['arc_tuned'] },
  salvager_perk: { id: 'salvager_perk', name: 'Dismantler', desc: 'Dismantle weapons and armour at camp for scrap. Items in good condition also yield a repair kit, and energy weapons yield cells.', req: { level: 4, skills: { mechanics: 40 } }, flags: ['robot_salvage'] },
  // --- Stealth
  shadow_strike: { id: 'shadow_strike', name: 'Shadow Strike', desc: 'Attacks from stealth are always critical hits.', req: { level: 8, skills: { stealth: 60 } }, flags: ['sneak_crit'] },
  light_step: { id: 'light_step', name: 'Light Step', desc: 'Your movement makes 50% less noise.', req: { level: 4, attrs: { reflex: 6 } }, flags: ['light_step'] },
  quick_fingers: { id: 'quick_fingers', name: 'Quick Fingers', desc: 'Only characters within 3 m can notice you stealing.', req: { level: 10, skills: { stealth: 70 } }, flags: ['steal_equipped'] },
  // --- Social
  interrogator: { id: 'interrogator', name: 'Interrogator', desc: 'Use Strength ×10 in place of Speech in checks. Slightly lowers Trust.', req: { level: 4, attrs: { brawn: 6 } }, flags: ['brawn_intimidate'] },
  peacemaker: { id: 'peacemaker', name: 'Peacemaker', desc: 'Once per combat, negotiate with the enemy (Speech check against their morale).', req: { level: 8, skills: { speech: 65 } }, flags: ['parley'] },
  charmer: { id: 'charmer', name: 'Charmer', desc: 'Gain 50% more Trust and Affection. Affection counts towards Trust requirements.', req: { level: 2, attrs: { presence: 6 } }, flags: ['charm'] },
  negotiator: { id: 'negotiator', name: 'Negotiator', desc: 'Negotiate higher quest rewards. Contracts pay 25% more.', req: { level: 6, skills: { barter: 55 } }, flags: ['negotiate'] },
  liar: { id: 'liar', name: 'Practised Liar', desc: 'Speech checks are 5 easier. Failing them never lowers Trust, approval or reputation.', req: { level: 4, skills: { speech: 45 } }, flags: ['liar'] },
  // --- Survival
  forager: { id: 'forager', name: 'Forager', desc: 'Find food and water while travelling. Resting at camp uses no supplies.', req: { level: 2, skills: { survival: 35 } }, flags: ['forage'] },
  beast_friend: { id: 'beast_friend', name: 'Beast Friend', desc: 'Hunting is easier and always yields extra meat and a hide. Snares catch more.', req: { level: 6, skills: { survival: 55 } }, flags: ['beast_friend'] },
  tough_as_nails: { id: 'tough_as_nails', name: 'Tough as Nails', desc: 'Ignore the first crippling hit in each combat.', req: { level: 6, attrs: { grit: 7 } }, flags: ['cripple_shrug'] },
  night_walker: { id: 'night_walker', name: 'Night Walker', desc: 'Darkness penalties are halved. +15 Stealth at night.', req: { level: 4, attrs: { senses: 6 } }, flags: ['night_walker'] },
  // --- Leadership
  inspiring: { id: 'inspiring', name: 'Inspiring', desc: 'Companions gain +10% hit chance and never flee while you are conscious.', req: { level: 6, attrs: { presence: 6 } }, flags: ['inspire'] },
  tactician: { id: 'tactician', name: 'Tactician', desc: 'Companions act first in the opening round and gain +4 AP that round.', req: { level: 10, attrs: { presence: 6, wits: 6 } }, flags: ['tactician'] },
  loyalty: { id: 'loyalty', name: 'Loyalty', desc: 'Companions lose approval half as fast and forgive one unacceptable act.', req: { level: 8, attrs: { presence: 7 } }, flags: ['bonds'] },
  // --- Fortune
  lucky_find: { id: 'lucky_find', name: 'Lucky Find', desc: 'One container in each location holds a rare item.', req: { level: 4, attrs: { fortune: 6 } }, flags: ['lucky_find'] },
  second_chance: { id: 'second_chance', name: 'Second Chance', desc: 'Once per day, survive a lethal hit with 1 HP.', req: { level: 10, attrs: { fortune: 7 } }, flags: ['not_today'] },
  // --- Body
  iron_stomach: { id: 'iron_stomach', name: 'Iron Stomach', desc: 'Eat spoiled or irradiated food without harm.', req: { level: 2, attrs: { grit: 5 } }, flags: ['iron_stomach'] },
  adrenaline: { id: 'adrenaline', name: 'Adrenaline', desc: 'Each hit you take gives +1 AP next turn (maximum +2).', req: { level: 6, attrs: { grit: 6, reflex: 5 } }, flags: ['adrenaline'] },
};
