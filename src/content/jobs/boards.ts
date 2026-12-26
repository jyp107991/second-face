import type { JobsDef } from '../../engine/world/jobs';

/** What a region pays (tolls lodged, experience), how good its people are, and how much harder its checks are than the Sallow's. */
export const BANDS: JobsDef['bands'] = {
  sallow: { tolls: [25, 55], xp: [40, 80], level: 3, dc: 0 },
  glass_flats: { tolls: [40, 95], xp: [60, 110], level: 5, dc: 6 },
  rail_corridor: { tolls: [70, 170], xp: [75, 130], level: 7, dc: 10 },
  drowned_shore: { tolls: [75, 180], xp: [90, 160], level: 9, dc: 15 },
  meridian: { tolls: [120, 280], xp: [100, 180], level: 9, dc: 15 },
  northern_wet: { tolls: [70, 170], xp: [110, 190], level: 11, dc: 18 },
  teeth: { tolls: [95, 230], xp: [120, 220], level: 13, dc: 22 },
};

export const BOARDS: JobsDef['boards'] = {
  shale: { settlement: 'shale', called: 'the board by the pump', faction: 'shale_militia', look: 'A door laid on its side and nailed to two posts by the pump, so everyone who wants water has to read it. The papers are held by horseshoe nails. Someone has ruled a line under the ones that are paid.' },
  drywells: { settlement: 'drywells', called: 'the wellhead papers', look: 'The old wellhead is no use for water any more, so they use it for papers: a ring of them, tucked under the iron collar with stones on top.' },
  tollhouse: { settlement: 'tollhouse', called: 'the guild board', faction: 'tollmen', look: 'A slate frame, a brass rail, and the papers squared to its edge. A clerk\'s stamp in the corner of each says the money is lodged. A second stamp says the guild has its tenth.' },
  ninebridge: { settlement: 'ninebridge', called: 'the span board', faction: 'tollmen', look: 'The board hangs from the broken span on two chains and turns a little when the wind gets under it. You read it a side at a time.' },
  openfield: { settlement: 'openfield', called: 'the kitchen board', faction: 'choir', look: 'A cupboard door by the kitchen, with the papers pinned at the height of a child\'s eyes. Several are only a drawing and a number.' },
  sump: { settlement: 'sump', called: 'the bucket list', look: 'There is a bucket on a rope by the winch, and the papers live in it. You haul it up, you read, you let it down again. It is always heavier than paper should be: the stones keep the wind out.' },
  meridian: { settlement: 'meridian', called: 'the market boards', look: 'Three boards deep, papers over papers over papers, under a strip light that has been dying for a week. The top layer is this morning\'s. The layer below it is why nobody takes the top layer first.' },
  skirts: { settlement: 'skirts', called: 'the lamp board', faction: 'the_shift', look: 'The papers hang on the hooks where the lamps should be. Every hook has a shift number under it, and some of the numbers have been scratched out.' },
  fourways: { settlement: 'fourways', called: 'the timetable', look: 'It was a timetable once. The trains it lists stopped ninety years ago; the frame keeps the rain off, so the papers go in it, under the names of towns that are not there.' },
  yard_nine: { settlement: 'yard_nine', called: 'the wagon side', faction: 'tollmen', look: 'The papers are pasted straight onto the side of a wagon that has not moved in years. When they peel, someone pastes the next one over the top.' },
  west_halt: { settlement: 'west_halt', called: 'the ticket window', look: 'The ticket window is boarded up and the boards are papered over. What people here want done and what they owe are pinned side by side, and it is not always clear which is which.' },
  east_halt: { settlement: 'east_halt', called: 'the bench', look: 'There is no board. There is a bench, and the papers are weighted down along it with cups. People sit at the end of it and do not look at you while you read.' },
  hamlet_shore: { settlement: 'hamlet_shore', called: 'the net post', look: 'The papers are oiled and clipped to a drying net with split pegs, between the floats. They smell of fish and so, afterwards, do you.' },
  rigs: { settlement: 'rigs', called: 'the muster panel', look: 'A steel panel with a row of magnets shaped like men, for counting who was aboard. The men hold up papers now.' },
  number_four: { settlement: 'number_four', called: 'the tally hut', look: 'Inside the tally hut the wall is chalk from floor to ceiling, tons and names, with the papers stuck over the oldest names. Nobody has stuck one over the bottom row.' },
  sawtown: { settlement: 'sawtown', called: 'the stump', look: 'A stump as wide as a table, planed flat, with the papers driven into it on fence staples. Two sides of the town share it. They pin at opposite edges.' },
  ashby: { settlement: 'ashby', called: 'the gauge house wall', look: 'The gauge house wall is dry, which is rare enough here that everything worth keeping dry is on it: the level book, a picture of someone\'s mother, and the papers.' },
  low_landing: { settlement: 'low_landing', called: 'the berth list', faction: 'tollmen', look: 'The berth list has a column for boats and a column for everything else. The second column is longer.' },
};

export const MAPS: JobsDef['maps'] = {
  track: 'wild_track', road: 'wild_track', rough: 'wild_rough', glass: 'wild_rough', marsh: 'ds_wade', mountain: 'tm_trail',
  'teeth/track': 'tm_trail', 'teeth/road': 'tm_trail', 'northern_wet/marsh': 'nw_bank', 'northern_wet/track': 'nw_bank',
};

/** What people who mean to use it carry, by how good they are: weapon, rounds for it, what they wear. */
export const ARMS: JobsDef['arms'] = [
  { upTo: 4, kits: [['w_zip38', 'a_38', 8, null], ['w_machete', null, 0, 'r_hood'], ['w_pipe', null, 0, 'r_scrap'], ['w_spear', null, 0, null]] },
  { upTo: 7, kits: [['w_revolver38', 'a_38', 12, 'r_duster'], ['w_sawnoff', 'a_12ga', 8, null], ['w_sledge', null, 0, 'r_scrap'], ['w_pistol9', 'a_9mm', 12, 'r_hood']] },
  { upTo: 10, kits: [['w_pump', 'a_12ga', 10, 'r_duster'], ['w_smg9', 'a_9mm', 30, null], ['w_pistol9', 'a_9mm', 18, 'r_scrap'], ['w_machete', null, 0, 'r_scrap']] },
  { upTo: 99, kits: [['w_bolt308', 'a_308', 10, 'r_duster'], ['w_smg9', 'a_9mm', 40, 'r_riot'], ['w_pump', 'a_12ga', 12, 'r_riot'], ['w_ram', null, 0, 'r_riot'], ['w_filament', null, 0, 'r_riot']] },
];
