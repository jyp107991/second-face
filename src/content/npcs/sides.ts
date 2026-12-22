import type { NpcDef } from '../../engine/npc/defs';

/**
 * The people of the side quests of the road's second half (../quests/sides.ts), each dressed as the place they live in
 * dresses. Story notes: story/P13_SIDES_SECRET.md.
 */
const sleep = (spot: string, from = 22, to = 6) => ({ from, to, spot, activity: 'sleep' as const });
const SAW = { team: 'neutral', settlement: 'sawtown' } as const;
const LINE = { team: 'neutral' } as const;
const LOW = { team: 'neutral', settlement: 'low_landing' } as const;

export const SIDE_NPCS: NpcDef[] = [
  // ---------------------------------------------------------------- the Northern Wet
  {
    // Sawtown's bonesetter: numb in the fingers and has not noticed
    id: 'npc_sq_01', name: 'Marthe Rosvold', look: { seed: 6601, frame: 'narrow', age: 57, ancestry: 'north_european', over: { hair: { style: 'cut_crop', color: 0x9a948c }, weathering: 0.55 } }, role: 'medic',
    level: 3, ...SAW, courage: 55, dialogue: 'd_sq_marthe', attrs: { wits: 8, grit: 6 }, skills: { medicine: 60, speech: 35 }, tolls: 20,
    schedule: [{ from: 6, to: 22, spot: 'marthe', activity: 'work' }, sleep('marthe_sleep')],
    barks: ['Mind the Row.', 'It doesn\'t walk. It sat down.', 'Show me your feet. Everyone else does.'],
  },
  {
    // the mill's head sawyer: gives away what is not his to give
    id: 'npc_sq_02', name: 'Halvard Nygaard', look: { seed: 6602, frame: 'broad', age: 53, ancestry: 'north_european', over: { hair: { style: 'cut_messy', color: 0x9c8a6a }, facialHair: 'full_beard', weathering: 0.6 } }, role: 'labourer',
    level: 3, ...SAW, courage: 40, dialogue: 'd_sq_halvard', attrs: { brawn: 8, presence: 6 }, skills: { mechanics: 50, survival: 35 }, tolls: 9,
    schedule: [{ from: 6, to: 22, spot: 'halvard', activity: 'work' }, sleep('halvard_sleep')],
    barks: ['Are you cold? You look cold.', 'There\'s no charge for warm.', 'Take some. Everybody does.'],
  },
  {
    // the drowned tug captain's daughter
    id: 'npc_sq_03', name: 'Keren Penhallow', look: { seed: 6603, frame: 'narrow', age: 22, ancestry: 'north_european', over: { hair: { style: 'ponytail01', color: 0x5a3a22 }, weathering: 0.4 } }, role: 'fisher',
    level: 3, ...LOW, courage: 55, dialogue: 'd_sq_keren', attrs: { grit: 7, senses: 6 }, skills: { mechanics: 40, survival: 35 }, tolls: 12, schedule: [],
    barks: ['You\'re not river.', 'He never fell off that plank in his life.', 'He went red. That\'s how you knew.'],
  },
  {
    // gone off the guild's winch, and out of the river
    id: 'npc_sq_04', name: 'Lindani Dube', look: { seed: 6604, frame: 'broad', age: 26, ancestry: 'east_african', over: { hair: { style: 'coily_twa', color: 0x120e0b }, facialHair: 'stubble_light', weathering: 0.55 } }, role: 'labourer',
    level: 2, ...LOW, courage: 25, dialogue: 'd_sq_lindani', attrs: { grit: 6, reflex: 6 }, skills: { survival: 25 }, tolls: 0, schedule: [],
    barks: ['Who\'s there?', 'I was only sleeping.'],
  },
  // ---------------------------------------------------------------- the Rail Corridor
  {
    // keeps the halts' savings in a biscuit tin with two locks
    id: 'npc_sq_05', name: 'Perrine Vauclair', look: { seed: 6605, frame: 'narrow', age: 63, ancestry: 'mediterranean', over: { hair: { style: 'cut_crop', color: 0xa8a29a }, weathering: 0.55 } }, role: 'settler',
    level: 2, ...LINE, settlement: 'yard_nine', courage: 45, dialogue: 'd_sq_perrine', attrs: { presence: 7, wits: 5 }, skills: { speech: 45, barter: 30 }, tolls: 4, schedule: [],
    barks: ['A Toll a week, and there\'s January seen to.', 'I know all their mothers.', 'You can\'t be sorry at somebody out of a tin.'],
  },
];
