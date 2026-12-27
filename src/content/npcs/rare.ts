import type { NpcDef } from '../../engine/npc/defs';

/** The people of the rare encounters (B7): each met once, on one road, if at all. */
export const RARE_NPCS: NpcDef[] = [
  {
    id: 'npc_rr_01', name: 'Bettina Marl', look: { seed: 6401, frame: 'narrow', age: 41, ancestry: 'north_european', over: { hair: { style: 'elvs_unkempt_french_braid', color: 0x6a5238 }, weathering: 0.7 } }, role: 'settler',
    team: 'neutral', level: 2, dialogue: 'd_rr_bell', attrs: { brawn: 7 }, skills: { survival: 35 }, tolls: 6,
    barks: ['Don\'t ask me what it\'s for.'],
  },
  {
    id: 'npc_rr_02', name: 'Otis Penhale', look: { seed: 6402, frame: 'narrow', age: 52, ancestry: 'west_african', over: { hair: { style: 'paint_buzz', color: 0x4a4640 }, facialHair: 'short_beard', weathering: 0.6 } }, role: 'trader',
    team: 'neutral', level: 2, dialogue: 'd_rr_shade', attrs: { wits: 6 }, skills: { barter: 40 }, tolls: 14,
    barks: ['Shade. One Toll the hour.'],
  },
  {
    id: 'npc_rr_03', name: 'Sefton Crake', look: { seed: 6403, frame: 'narrow', age: 47, ancestry: 'north_european', over: { hair: { style: 'cut_messy', color: 0x7a6a54 }, facialHair: 'stubble_heavy', weathering: 0.85 } }, role: 'drifter',
    team: 'neutral', level: 2, dialogue: 'd_rr_string', attrs: { grit: 7 }, skills: { survival: 45 }, tolls: 3,
    barks: ['Eleven thousand and six. Eleven thousand and seven.'],
  },
  {
    id: 'npc_rr_04', name: 'Adaeze Brill', look: { seed: 6404, frame: 'narrow', age: 59, ancestry: 'west_african', over: { hair: { style: 'coily_twa', color: 0xa8a49c }, weathering: 0.6 } }, role: 'settler',
    team: 'neutral', level: 2, dialogue: 'd_rr_string', attrs: { presence: 7 }, skills: { speech: 40 }, tolls: 8,
    barks: ['Round. Like a person.'],
  },
  {
    id: 'npc_rr_05', name: 'Perpetua Lunn', look: { seed: 6405, frame: 'narrow', age: 31, ancestry: 'latin_american', over: { hair: { style: 'elvs_unkempt_french_braid', color: 0x1e1612 }, weathering: 0.45 } }, role: 'settler',
    team: 'neutral', level: 1, dialogue: 'd_rr_wedding', attrs: { grit: 6 }, skills: { survival: 25 }, tolls: 5,
    barks: ['Only say something.'],
  },
  {
    id: 'npc_rr_06', name: 'Idris Amery', look: { seed: 6406, frame: 'broad', age: 34, ancestry: 'mediterranean', over: { hair: { style: 'cut_crop', color: 0x241a14 }, facialHair: 'short_beard', weathering: 0.5 } }, role: 'settler',
    team: 'neutral', level: 1, dialogue: 'd_rr_wedding', attrs: { brawn: 6 }, skills: { survival: 25 }, tolls: 5,
    barks: ['Is my hat on?'],
  },
  {
    id: 'npc_rr_07', name: 'Winifred Amery', look: { seed: 6407, frame: 'narrow', age: 61, ancestry: 'mediterranean', over: { hair: { style: 'elvs_unkempt_french_braid', color: 0xb4b0a8 }, weathering: 0.75 } }, role: 'settler',
    team: 'neutral', level: 1, dialogue: 'd_rr_wedding', attrs: { presence: 6 }, skills: { speech: 35 }, tolls: 5,
    barks: ['We thought there\'d be somebody.'],
  },
  {
    id: 'npc_rr_09', name: 'Hollin Pask', look: { seed: 6409, frame: 'narrow', age: 55, ancestry: 'south_asian', over: { hair: { style: 'cut_crop', color: 0x8c8880 }, facialHair: 'moustache', weathering: 0.8 } }, role: 'drifter',
    team: 'neutral', level: 2, dialogue: 'd_rr_post', attrs: { grit: 8 }, skills: { survival: 45 }, tolls: 2,
    barks: ['Fourteen, Marlow Rise.'],
  },
  {
    id: 'npc_rr_10', name: 'Cormac Dray', look: { seed: 6410, frame: 'broad', age: 49, ancestry: 'north_european', over: { hair: { style: 'cut_crop', color: 0x7a4a2c }, facialHair: 'full_beard', weathering: 0.7 } }, role: 'labourer',
    team: 'neutral', level: 2, dialogue: 'd_rr_handcar', attrs: { brawn: 7 }, skills: { mechanics: 40 }, tolls: 7,
    barks: ['Tell him we\'re late.'],
  },
  {
    id: 'npc_rr_11', name: 'Ravi Sunder', look: { seed: 6411, frame: 'narrow', age: 51, ancestry: 'south_asian', over: { hair: { style: 'cut_messy', color: 0x2a2622 }, facialHair: 'moustache', weathering: 0.7 } }, role: 'labourer',
    team: 'neutral', level: 2, dialogue: 'd_rr_handcar', attrs: { senses: 6 }, skills: { mechanics: 40 }, tolls: 7,
    barks: ['Tell him I know.'],
  },
  {
    id: 'npc_rr_12', name: 'Nettie Crossley', look: { seed: 6412, frame: 'narrow', age: 57, ancestry: 'east_asian', over: { hair: { style: 'elvs_unkempt_french_braid', color: 0x9c9890 }, weathering: 0.55 } }, role: 'labourer',
    team: 'neutral', level: 1, dialogue: 'd_rr_crossing', attrs: { grit: 8 }, skills: { survival: 20 }, tolls: 4,
    barks: ['You\'ll wait, please.'],
  },
  {
    id: 'npc_rr_13', name: 'Fergus Tull', look: { seed: 6413, frame: 'broad', age: 44, ancestry: 'north_european', over: { hair: { style: 'cut_messy', color: 0x5a4632 }, facialHair: 'stubble_heavy', weathering: 0.75 } }, role: 'fisher',
    team: 'neutral', level: 2, dialogue: 'd_rr_rope', attrs: { brawn: 7 }, skills: { survival: 45 }, tolls: 5,
    barks: ['She said two pulls.'],
  },
  {
    id: 'npc_rr_14', name: 'Yusra Dene', look: { seed: 6414, frame: 'narrow', age: 26, ancestry: 'mediterranean', over: { hair: { style: 'cut_messy', color: 0x1c1612 }, weathering: 0.55 } }, role: 'fisher',
    team: 'neutral', level: 1, dialogue: 'd_rr_crabs', attrs: { wits: 7 }, skills: { barter: 40 }, tolls: 12,
    barks: ['Two Tolls, evens.'],
  },
  {
    id: 'npc_rr_15', name: 'Priya Lott', look: { seed: 6415, frame: 'narrow', age: 36, ancestry: 'south_asian', over: { hair: { style: 'elvs_unkempt_french_braid', color: 0x181210 }, weathering: 0.3 } }, role: 'street',
    team: 'neutral', level: 1, dialogue: 'd_rr_queue', attrs: { wits: 5 }, skills: { barter: 25 }, tolls: 9,
    barks: ['Back of the line\'s here.'],
  },
  {
    id: 'npc_rr_16', name: 'Anselm Birk', look: { seed: 6416, frame: 'broad', age: 40, ancestry: 'north_european', over: { hair: { style: 'cut_crop', color: 0x4a3a2c }, facialHair: 'stubble', weathering: 0.35 } }, role: 'street',
    team: 'neutral', level: 1, dialogue: 'd_rr_queue', attrs: { grit: 4 }, skills: { speech: 20 }, tolls: 4,
    barks: ['I only stopped to do my boot.'],
  },
  {
    id: 'npc_rr_17', name: 'Dmitri Sallis', look: { seed: 6417, frame: 'narrow', age: 33, ancestry: 'caucasian', over: { hair: { style: 'cut_crop', color: 0x3a2e24 }, facialHair: 'stubble_light', weathering: 0.2 } }, role: 'corp',
    team: 'neutral', level: 2, dialogue: 'd_rr_ear', attrs: { wits: 6 }, skills: { speech: 35 }, tolls: 10,
    barks: ['It says aloud.'],
  },
  {
    id: 'npc_rr_18', name: 'Noor Basset', look: { seed: 6418, frame: 'narrow', age: 45, ancestry: 'mediterranean', over: { hair: { style: 'cut_messy', color: 0x3c342e }, weathering: 0.45 } }, role: 'street',
    team: 'neutral', level: 1, dialogue: 'd_rr_ear', attrs: { grit: 8 }, skills: { speech: 25 }, tolls: 3,
    barks: ['You\'ll have to face me.'],
  },
  {
    id: 'npc_rr_19', name: 'Oyin Fenner', look: { seed: 6419, frame: 'narrow', age: 46, ancestry: 'west_african', over: { hair: { style: 'paint_cornrows', color: 0x1a1614 }, weathering: 0.6 } }, role: 'fisher',
    team: 'neutral', level: 2, dialogue: 'd_rr_coffin', attrs: { presence: 7 }, skills: { speech: 40 }, tolls: 4,
    barks: ['It was all of him, by the end.'],
  },
  {
    id: 'npc_rr_20', name: 'Takumi Reeve', look: { seed: 6420, frame: 'narrow', age: 33, ancestry: 'east_asian', over: { hair: { style: 'cut_crop', color: 0x14100e }, facialHair: 'stubble', weathering: 0.5 } }, role: 'guard',
    team: 'neutral', level: 3, dialogue: 'd_rr_coffin', attrs: { senses: 6 }, skills: { survival: 40 }, tolls: 9,
    barks: ['I\'d as soon he was dead.'],
  },
  {
    id: 'npc_rr_21', name: 'Wystan Cole', look: { seed: 6421, frame: 'broad', age: 56, ancestry: 'north_european', over: { hair: { style: 'none', color: 0xa09c94 }, facialHair: 'full_beard', weathering: 0.9 } }, role: 'labourer',
    team: 'neutral', level: 3, dialogue: 'd_rr_horn', attrs: { senses: 7 }, skills: { survival: 60 }, tolls: 5,
    barks: ['Look twice.'],
  },
  {
    id: 'npc_rr_23', name: 'Ruslan Ferro', look: { seed: 6423, frame: 'broad', age: 38, ancestry: 'caucasian', over: { hair: { style: 'cut_messy', color: 0x2e241c }, facialHair: 'full_beard', weathering: 0.8 } }, role: 'labourer',
    team: 'neutral', level: 3, dialogue: 'd_rr_door', attrs: { brawn: 8 }, skills: { survival: 45 }, tolls: 5,
    barks: ['There\'s a hut at the top.'],
  },
  {
    id: 'npc_rr_24', name: 'Zenobia Cade', look: { seed: 6424, frame: 'narrow', age: 58, ancestry: 'east_african', over: { hair: { style: 'coily_twa', color: 0xa49e94 }, weathering: 0.85 } }, role: 'nomad',
    team: 'neutral', level: 3, dialogue: 'd_rr_glass', attrs: { senses: 8 }, skills: { survival: 55 }, tolls: 2,
    barks: ['Mind the Oakeses.'],
  },
  {
    id: 'npc_rr_25', name: 'Abel Stubbs', look: { seed: 6425, frame: 'narrow', age: 37, ancestry: 'indigenous_american', over: { hair: { style: 'cut_messy', color: 0x1a1512 }, facialHair: 'stubble', weathering: 0.8 } }, role: 'nomad',
    team: 'neutral', level: 3, dialogue: 'd_rr_vend', attrs: { senses: 6 }, skills: { mechanics: 45 }, tolls: 4,
    barks: ['It\'s peaches.'],
  },
  {
    id: 'npc_rr_26', name: 'Philippa Snell', look: { seed: 6426, frame: 'narrow', age: 53, ancestry: 'north_european', over: { hair: { style: 'elvs_unkempt_french_braid', color: 0x8a8278 }, weathering: 0.75 } }, role: 'labourer',
    team: 'neutral', level: 2, dialogue: 'd_rr_table', attrs: { grit: 7 }, skills: { survival: 50 }, tolls: 4,
    barks: ['It won\'t keep.'],
  },
];
