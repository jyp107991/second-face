import type { TraitDef } from '../../engine/stats/sheet';

/** Character-creation traits. Every trait has a real upside and a real downside. */
export const TRAITS: Record<string, TraitDef> = {
  heavy_handed: {
    id: 'heavy_handed', name: 'Heavy-Handed',
    desc: 'You hit hard and without finesse. +4 melee and unarmed damage, but your critical hits are weaker.',
    mods: [{ target: 'dmg_melee', add: 4 }, { target: 'crit_dmg', mul: 0.7 }],
  },
  twitchy: {
    id: 'twitchy', name: 'Twitchy',
    desc: 'Nerves like a trip-wire. +5 initiative, but -10% to hit with ranged weapons.',
    mods: [{ target: 'derived:initiative', add: 5 }, { target: 'hit_ranged', add: -10 }],
  },
  bookish: {
    id: 'bookish', name: 'Bookish',
    desc: 'You grew up in the Cistern library. +3 skill points per level, but -10% max health.',
    mods: [{ target: 'derived:skillPointsPerLevel', add: 3 }, { target: 'derived:maxHp', mul: 0.9 }],
  },
  sweet_talker: {
    id: 'sweet_talker', name: 'Sweet-Talker',
    desc: 'Words come easy: +15 Speech. But a failed Speech check costs you double, and whoever heard it is harder to talk round from then on.',
    mods: [{ target: 'skill:speech', add: 15 }],
    flags: ['harsh_lie_memory'],
  },
  night_owl: {
    id: 'night_owl', name: 'Night Owl',
    desc: 'You come alive after dark. +1 Senses and Wits at night, -1 during the day.',
    mods: [],
    flags: ['night_owl'],
  },
  glutton: {
    id: 'glutton', name: 'Glutton',
    desc: 'Food does more for you: +50% healing from food. You also need to eat twice as often.',
    mods: [{ target: 'heal_items', mul: 1.5 }],
    flags: ['hungry'],
  },
  cistern_pale: {
    id: 'cistern_pale', name: 'Cistern-Pale',
    desc: 'Born under lamps. +10% to hit and +1 Senses indoors; -1 Senses and Reflex in open daylight.',
    mods: [],
    flags: ['cistern_pale'],
  },
  one_hand: {
    id: 'one_hand', name: 'One-Handed',
    desc: 'You favour one hand. +15% to hit with one-handed weapons, -40% with two-handed weapons.',
    mods: [],
    flags: ['one_hand'],
  },
  old_debts: {
    id: 'old_debts', name: 'Old Debts',
    desc: 'Someone owed you, or you owed someone. Start with extra supplies, but trouble comes looking later.',
    mods: [],
    flags: ['old_debts'],
  },
  fast_metabolism: {
    id: 'fast_metabolism', name: 'Quick Blood',
    desc: 'You heal fast (+2 healing rate), but chems wear off twice as quickly and radiation hits harder.',
    mods: [{ target: 'derived:healRate', add: 2 }, { target: 'derived:radResist', mul: 0.5 }],
    flags: ['short_chems'],
  },
  steady: {
    id: 'steady', name: 'Steady Hands',
    desc: 'Slow and sure. +10% ranged hit chance and +1 crit chance, but -1 AP.',
    mods: [{ target: 'hit_ranged', add: 10 }, { target: 'derived:crit', add: 1 }, { target: 'derived:ap', add: -1 }],
  },
  scrounger: {
    id: 'scrounger', name: 'Scrounger',
    desc: 'You find more in places nobody keeps, but merchants sense your hunger: buying costs 10% more.',
    mods: [{ target: 'price_buy', mul: 1.1 }],
    flags: ['more_loot'],
  },
  cold_heart: {
    id: 'cold_heart', name: 'Cold Heart',
    desc: 'Others\' pain doesn\'t reach you. +10% damage with all weapons; companions trust you more slowly.',
    mods: [{ target: 'dmg_ranged', mul: 1.1 }, { target: 'dmg_melee', mul: 1.1 }],
    flags: ['slow_affection'],
  },
  soft_touch: {
    id: 'soft_touch', name: 'Soft Touch',
    desc: 'People open up to you (+affection gains), but you hesitate to kill: -10% hit chance against humans who are fleeing or begging.',
    mods: [],
    flags: ['fast_affection', 'hesitant'],
  },
};
