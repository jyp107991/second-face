import type { NpcDef } from '../../engine/npc/defs';

/**
 * The people of the side quests of the road's second half (../quests/sides.ts), each dressed as the place they live in
 * dresses. Story notes: story/P13_SIDES_SECRET.md.
 */
const sleep = (spot: string, from = 22, to = 6) => ({ from, to, spot, activity: 'sleep' as const });
const SAW = { team: 'neutral', settlement: 'sawtown' } as const;
const LINE = { team: 'neutral' } as const;
const SPN = { team: 'neutral', settlement: 'spindle' } as const;
const GARNET = { team: 'concern', faction: 'concern', hostileIf: { flag: 'an_keep_fight' } } as const;
const CAR = { team: 'neutral' } as const;
const POST = { team: 'post_nine', faction: 'tollmen', settlement: 'tollhouse', hostileIf: { flag: 'a3_pay_fight' } } as const;
const RING = { team: 'wheel', settlement: 'wheel', faction: 'wheel' } as const;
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
  // ---------------------------------------------------------------- the Drowned Shore
  {
    // the tide boat's deckhand: calls the marks, as a joke
    id: 'npc_sq_06', name: 'Corrie Straker', look: { seed: 6606, frame: 'narrow', age: 17, ancestry: 'north_european', over: { hair: { style: 'cut_crop', color: 0x8a6a42 }, weathering: 0.35 } }, role: 'fisher',
    level: 2, team: 'neutral', settlement: 'hamlet_shore', courage: 50, dialogue: 'd_sq_corrie', attrs: { reflex: 7, senses: 7 }, skills: { survival: 35 }, tolls: 3, schedule: [],
    barks: ['Third board from the lamp\'s rotten.', 'Bit to port, Mele!', 'Fares first. She taught me that.'],
  },
  {
    // Lean's lamp girl: hears a list of names twice a night
    id: 'npc_sq_07', name: 'Ondine Weir', look: { seed: 6607, frame: 'narrow', age: 12, ancestry: 'north_european', over: { hair: { style: 'cut_crop', color: 0x6a4a2e }, weathering: 0.15 } }, role: 'tech',
    level: 1, team: 'neutral', settlement: 'rigs', courage: 45, dialogue: 'd_sq_ondine', attrs: { wits: 8, senses: 7 }, skills: { science: 20 }, tolls: 0, schedule: [],
    barks: ['Shh. It\'s the names.', 'I\'m Lamp.', 'She\'s on in a minute.'],
  },
  // ---------------------------------------------------------------- the Ashlands
  {
    // came up for one season's glass; has had five other people's children since the spring
    id: 'npc_sq_08', name: 'Sabela Quintero', look: { seed: 6608, frame: 'narrow', age: 26, ancestry: 'latin_american', over: { hair: { style: 'elvs_unkempt_french_braid', color: 0x1e1612 }, weathering: 0.55 } }, role: 'drifter',
    level: 2, ...SPN, courage: 50, dialogue: 'd_sq_sabela', attrs: { grit: 7, presence: 6 }, skills: { survival: 35, speech: 25 }, tolls: 6, schedule: [],
    barks: ['Till supper, they said.', 'Whose shoe is this?', 'Not in the stove. Not in the stove!'],
  },
  {
    // has been Rose since November
    id: 'npc_sq_09', name: 'Tolly', look: { seed: 6609, frame: 'broad', age: 12, ancestry: 'mediterranean', over: { hair: { style: 'paint_buzz', color: 0x2a2018 }, weathering: 0.1 } }, role: 'settler',
    level: 1, ...SPN, courage: 40, dialogue: 'd_sq_tolly', attrs: { wits: 7 }, skills: {}, tolls: 0, schedule: [],
    barks: ['I\'m just early.', 'You\'ve got to stand on the line.', 'I washed them.'],
  },
  {
    // the Concern's Recovery of Property: brings a cloth
    id: 'npc_sq_10', name: 'Ottoline Garnet', look: { seed: 6610, frame: 'narrow', age: 56, ancestry: 'north_european', over: { hair: { style: 'cut_crop', color: 0xaaa69e }, weathering: 0.25 } }, role: 'corp',
    level: 4, ...GARNET, courage: 30, dialogue: 'd_sq_garnet', attrs: { wits: 8, presence: 6 }, skills: { speech: 50, barter: 45, firearms: 20 }, tolls: 35, equip: ['w_pistol9'], inventory: [['a_9mm', 12]], schedule: [],
    barks: ['It\'s only a thing on a list.', 'Do mind the cloth.', 'Page two, I think you\'ll find.'],
  },
  { id: 'npc_sq_11', name: 'Guard', look: { seed: 6611, frame: 'broad', age: 33, ancestry: 'west_african', over: { hair: { style: 'paint_fade', color: 0x120e0b } } }, role: 'guard', minor: true, level: 5, ...GARNET, courage: 55, dialogue: 'd_sq_hands', attrs: { brawn: 7, reflex: 6 }, skills: { firearms: 40 }, equip: ['w_carbine556', 'r_riot'], inventory: [['a_556', 16]], tolls: 20, schedule: [], barks: ['Paid by the day.', 'Thursday, she says.'] },
  { id: 'npc_sq_12', name: 'Guard', look: { seed: 6612, frame: 'broad', age: 29, ancestry: 'southeast_asian', over: { hair: { style: 'cut_crew', color: 0x16120e } } }, role: 'guard', minor: true, level: 4, ...GARNET, courage: 45, dialogue: 'd_sq_hands', attrs: { brawn: 6, reflex: 6 }, skills: { firearms: 35 }, equip: ['w_carbine556', 'r_riot'], inventory: [['a_556', 16]], tolls: 14, schedule: [], barks: ['Is it asleep?', 'I had a dog.'] },
  // ---------------------------------------------------------------- the Teeth
  {
    // Number Four's ropes: counts broken wires, and does not believe the cloth
    id: 'npc_sq_13', name: 'Lubna Sarkis', look: { seed: 6613, frame: 'narrow', age: 48, ancestry: 'mediterranean', over: { hair: { style: 'paint_buzz', color: 0x2a221c }, weathering: 0.6 } }, role: 'labourer',
    level: 3, team: 'neutral', settlement: 'number_four', courage: 60, dialogue: 'd_sq_lubna', attrs: { senses: 8, grit: 7 }, skills: { mechanics: 55 }, tolls: 7, schedule: [],
    barks: ['Four.', 'Mind the chalk.', 'I don\'t believe the cloth.'],
  },
  {
    // the face crew's eldest
    id: 'npc_sq_14', name: 'Emrys Vance', look: { seed: 6614, frame: 'broad', age: 58, ancestry: 'north_european', over: { hair: { style: 'paint_shaved', color: 0x8a857c }, facialHair: 'moustache', weathering: 0.75 } }, role: 'labourer',
    level: 3, team: 'neutral', settlement: 'number_four', courage: 55, dialogue: 'd_sq_emrys', attrs: { brawn: 7, grit: 8 }, skills: { survival: 40, mechanics: 30 }, tolls: 11, schedule: [],
    barks: ['Twenty minutes.', 'She has us on the ladders again.', 'Wet to the neck.'],
  },
  // ---------------------------------------------------------------- the Sallow, once the road has turned home
  {
    // corporal of the gate, nine weeks unpaid: takes the toll in eggs
    id: 'npc_sq_15', name: 'Iskra Dane', look: { seed: 6615, frame: 'narrow', age: 29, ancestry: 'mediterranean', over: { hair: { style: 'elvs_unkempt_french_braid', color: 0x2a1c14 }, weathering: 0.5 } }, role: 'guard',
    level: 6, ...POST, courage: 60, dialogue: 'd_sq_iskra', attrs: { brawn: 6, senses: 6, grit: 7 }, skills: { firearms: 45, melee: 35, speech: 30 }, tolls: 1, equip: ['w_carbine556', 'r_helmet'], inventory: [['a_556', 16]], schedule: [],
    barks: ['Toll\'s a loaf.', 'Or two eggs.', 'Anything hot?'],
  },
  {
    // the grass under the salt wagon
    id: 'npc_sq_16', name: 'Zuri', look: { seed: 6616, frame: 'narrow', age: 9, ancestry: 'west_african', over: { hair: { style: 'coily_twa', color: 0x1a1410 } } }, role: 'settler',
    level: 1, ...RING, courage: 40, dialogue: 'd_sq_zuri', attrs: { senses: 7, wits: 7 }, skills: { survival: 25 }, tolls: 0, schedule: [],
    barks: ['It\'s grown again.', 'Don\'t tread on it.', 'I\'ve been round eleven times.'],
  },
  {
    // the sergeant's sister's boy
    id: 'npc_sq_17', name: 'Milo Ferreira', look: { seed: 6617, frame: 'broad', age: 19, ancestry: 'latin_american', over: { hair: { style: 'cut_messy', color: 0x1e1610 } } }, role: 'guard', minor: true,
    level: 5, ...POST, courage: 35, dialogue: 'd_sq_wall', attrs: { reflex: 6 }, skills: { firearms: 35 }, tolls: 0, equip: ['w_carbine556', 'r_helmet'], inventory: [['a_556', 16]], schedule: [],
    barks: ['I\'m awake.', 'Any word?', 'Is that geese?'],
  },
  {
    id: 'npc_sq_18', name: 'Lotte Achterman', look: { seed: 6618, frame: 'narrow', age: 34, ancestry: 'north_european', over: { hair: { style: 'cut_crop', color: 0x7a6a50 }, weathering: 0.5 } }, role: 'guard', minor: true,
    level: 6, ...POST, courage: 55, attrs: { brawn: 7, grit: 6 }, skills: { firearms: 40, melee: 35 }, tolls: 2, equip: ['w_pump', 'r_helmet'], inventory: [['a_12ga', 10]], schedule: [],
    barks: ['Sixty-three weeks I\'ve been here. And nine for nothing.', 'You can\'t boil a scarf. I\'ve tried.', 'Seventy, he owes me.'],
  },
  // ---------------------------------------------------------------- off the Clover car
  {
    // conductor, twenty-six years: counts them on and counts them off
    id: 'npc_sq_19', name: 'Lorna Greaves', look: { seed: 6619, frame: 'narrow', age: 54, ancestry: 'north_european', over: { hair: { style: 'bob02', color: 0x6a4a34 }, weathering: 0.45 } }, role: 'labourer',
    level: 3, ...CAR, courage: 65, dialogue: 'd_sq_lorna', attrs: { presence: 7, senses: 6, grit: 7 }, skills: { speech: 45, survival: 20 }, tolls: 6, schedule: [],
    barks: ['Move down inside, please.', 'Hold tight.', 'Any more?'],
  },
  {
    // kept the tally at the cold store by ear
    id: 'npc_sq_20', name: 'Istvan Hollo', look: { seed: 6620, frame: 'narrow', age: 71, ancestry: 'mediterranean', over: { hair: { style: 'cut_sidepart', color: 0xc6c0b6 }, facialHair: 'moustache', weathering: 0.6 } }, role: 'settler',
    level: 2, ...CAR, courage: 60, dialogue: 'd_sq_hollo', attrs: { senses: 9, wits: 8 }, skills: { science: 30, speech: 35 }, tolls: 3, schedule: [],
    barks: ['Six poles.', 'Threnody Street.', 'One hears it.'],
  },
  {
    // sluice fitter; sick of being moved
    id: 'npc_sq_21', name: 'Thessaly Boyd', look: { seed: 6621, frame: 'narrow', age: 26, ancestry: 'west_african', over: { hair: { style: 'paint_cornrows', color: 0x120e0b } } }, role: 'tech',
    level: 3, ...CAR, courage: 55, dialogue: 'd_sq_thessaly', attrs: { brawn: 6, wits: 7 }, skills: { mechanics: 60 }, tolls: 4, schedule: [],
    barks: ['Pass us the long one.', 'It\'s not even poorly.', 'Quarter, back.'],
  },
  { id: 'npc_sq_22', name: 'Dilys Monk', look: { seed: 6622, frame: 'narrow', age: 52, ancestry: 'north_european', over: { hair: { style: 'cut_crop', color: 0x8a8076 }, weathering: 0.5 } }, role: 'settler', minor: true, level: 1, ...CAR, courage: 40, skills: { medicine: 20 }, tolls: 2, schedule: [], barks: ['He sings if you leave him.', 'I had a corner.', 'Is this us?'] },
  { id: 'npc_sq_23', name: 'Pascoe Teel', look: { seed: 6623, frame: 'broad', age: 38, ancestry: 'east_african', over: { hair: { style: 'paint_buzz', color: 0x15110e } } }, role: 'labourer', minor: true, level: 2, ...CAR, courage: 45, tolls: 1, schedule: [], barks: ['It\'s my turn for the gloves.', 'He knows it is.'] },
  { id: 'npc_sq_24', name: 'Yann Teel', look: { seed: 6624, frame: 'broad', age: 35, ancestry: 'east_african', over: { hair: { style: 'coily_twa', color: 0x15110e } } }, role: 'labourer', minor: true, level: 2, ...CAR, courage: 45, tolls: 1, schedule: [], barks: ['It isn\'t.', 'We don\'t talk about it.'] },
  { id: 'npc_sq_25', name: 'Huw Abbs', look: { seed: 6625, frame: 'narrow', age: 49, ancestry: 'north_european', over: { hair: { style: 'paint_shaved', color: 0x5a4a3a }, facialHair: 'stubble', weathering: 0.5 } }, role: 'labourer', minor: true, level: 2, ...CAR, courage: 60, skills: { mechanics: 30 }, tolls: 2, schedule: [], barks: ['I just went faster.', 'She never rang it.', 'It\'s me knees.'] },
  // ---------------------------------------------------------------- the plank
  {
    // a Dog of six winters' standing: letting out a coat
    id: 'npc_sq_26', name: 'Tansy', look: { seed: 6626, frame: 'narrow', age: 22, ancestry: 'north_european', over: { hair: { style: 'elvs_unkempt_french_braid', color: 0x7a4a2a } } }, role: 'raider',
    level: 3, team: 'rustdogs', faction: 'rust_dogs', settlement: 'rustdogs', hostileIf: { flag: 'rustdogs_hostile' }, courage: 60, dialogue: 'd_sq_tansy', attrs: { reflex: 7, presence: 6 }, skills: { firearms: 30, melee: 30 }, tolls: 3, equip: ['w_zip38'], inventory: [['a_38', 6]], schedule: [],
    barks: ['He\'s wide. You\'d not think so.', 'Don\'t what?', 'Mind your sleeve.'],
  },
  {
    // eight winters a widow: eleven eggs
    id: 'npc_sq_27', name: 'Wenna Doran', look: { seed: 6627, frame: 'narrow', age: 49, ancestry: 'north_european', over: { hair: { style: 'cut_crop', color: 0x6a5a4c }, weathering: 0.55 } }, role: 'settler',
    level: 1, team: 'neutral', settlement: 'shale', courage: 65, dialogue: 'd_sq_wenna', attrs: { presence: 7, senses: 7 }, skills: { survival: 25 }, tolls: 6, schedule: [],
    barks: ['Eleven eggs.', 'I\'ve had to be polite to people.', 'Somebody left that girl hungry.'],
  },
];
