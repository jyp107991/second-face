import type { TraitDef } from '../../engine/stats/sheet';

/** Character-creation traits. Every trait has a real upside and a real downside. */
export const TRAITS: Record<string, TraitDef> = {
  heavy_handed: {
    id: 'heavy_handed', name: 'Heavy-Handed',
    desc: '+4 melee and unarmed damage. −30% critical damage.',
    mods: [{ target: 'dmg_melee', add: 4 }, { target: 'crit_dmg', mul: 0.7 }],
  },
  twitchy: {
    id: 'twitchy', name: 'Twitchy',
    desc: '+5 initiative. −10% hit chance with ranged weapons.',
    mods: [{ target: 'derived:initiative', add: 5 }, { target: 'hit_ranged', add: -10 }],
  },
  bookish: {
    id: 'bookish', name: 'Bookish',
    desc: '+3 skill points per level. −10% max HP.',
    mods: [{ target: 'derived:skillPointsPerLevel', add: 3 }, { target: 'derived:maxHp', mul: 0.9 }],
  },
  sweet_talker: {
    id: 'sweet_talker', name: 'Sweet-Talker',
    desc: '+15 Speech. Failed Speech checks have double the penalty, and further checks with that character are harder.',
    mods: [{ target: 'skill:speech', add: 15 }],
    flags: ['harsh_lie_memory'],
  },
  night_owl: {
    id: 'night_owl', name: 'Night Owl',
    desc: '+1 Perception and Intelligence at night. −1 to both during the day.',
    mods: [],
    flags: ['night_owl'],
  },
  glutton: {
    id: 'glutton', name: 'Glutton',
    desc: '+50% healing from food. You use twice as much food when resting.',
    mods: [{ target: 'heal_items', mul: 1.5 }],
    flags: ['hungry'],
  },
  cistern_pale: {
    id: 'cistern_pale', name: 'Cistern-Pale',
    desc: '+10% hit chance and +1 Perception indoors. −1 Perception and Dexterity in daylight.',
    mods: [],
    flags: ['cistern_pale'],
  },
  one_hand: {
    id: 'one_hand', name: 'One-Handed',
    desc: '+15% hit chance with one-handed weapons. −40% with two-handed weapons.',
    mods: [],
    flags: ['one_hand'],
  },
  old_debts: {
    id: 'old_debts', name: 'Old Debts',
    desc: 'Start with extra supplies. Debt collectors will come for you later.',
    mods: [],
    flags: ['old_debts'],
  },
  fast_metabolism: {
    id: 'fast_metabolism', name: 'Fast Metabolism',
    desc: '+2 healing rate. Chems last half as long, and Radiation Resistance is halved.',
    mods: [{ target: 'derived:healRate', add: 2 }, { target: 'derived:radResist', mul: 0.5 }],
    flags: ['short_chems'],
  },
  steady: {
    id: 'steady', name: 'Steady Hands',
    desc: '+10% ranged hit chance and +1% critical chance. −1 AP.',
    mods: [{ target: 'hit_ranged', add: 10 }, { target: 'derived:crit', add: 1 }, { target: 'derived:ap', add: -1 }],
  },
  scrounger: {
    id: 'scrounger', name: 'Scrounger',
    desc: 'Find more loot in ruins. Buying costs 10% more.',
    mods: [{ target: 'price_buy', mul: 1.1 }],
    flags: ['more_loot'],
  },
  cold_heart: {
    id: 'cold_heart', name: 'Cold Heart',
    desc: '+10% damage with all weapons. Companions gain Affection more slowly.',
    mods: [{ target: 'dmg_ranged', mul: 1.1 }, { target: 'dmg_melee', mul: 1.1 }],
    flags: ['slow_affection'],
  },
  soft_touch: {
    id: 'soft_touch', name: 'Soft Touch',
    desc: 'Gain Affection faster. −10% hit chance against humans who are fleeing or surrendering.',
    mods: [],
    flags: ['fast_affection', 'hesitant'],
  },
};
