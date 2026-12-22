import type { RoadEncounterDef } from '../../engine/world/roads';

/**
 * Rare encounters (B7): authored, bound to a region, met once if at all. Each is a small whole story
 * (dialogue/rare.ts); what was done in some of them is still there to be come upon later (the `_after` passing things).
 */
export const RARE_ENCOUNTERS: RoadEncounterDef[] = [
  {
    id: 're_rare_bell', regions: ['sallow'], weight: 1.5, once: true, hours: { from: 6, to: 20 }, map: 'wild_rough', dialogue: 'd_rr_bell',
    npcs: [{ def: 'npc_rr_01', spot: 'ahead', facing: 3 }],
  },
  {
    id: 're_rare_shade', regions: ['sallow'], weight: 1.5, once: true, hours: { from: 10, to: 17 }, map: 'wild_rough', dialogue: 'd_rr_shade',
    npcs: [{ def: 'npc_rr_02', spot: 'ahead', facing: 3 }],
  },
  {
    id: 're_rare_string', regions: ['glass_flats'], weight: 1.5, once: true, hours: { from: 7, to: 20 }, map: 'wild_track', dialogue: 'd_rr_string',
    npcs: [{ def: 'npc_rr_03', spot: 'ahead', facing: 3 }, { def: 'npc_rr_04', spot: 'ahead2', facing: 3 }],
  },
  {
    id: 're_rare_wedding', regions: ['glass_flats'], weight: 1.5, once: true, hours: { from: 9, to: 18 }, map: 'wild_track', dialogue: 'd_rr_wedding',
    npcs: [{ def: 'npc_rr_07', spot: 'ahead', facing: 3 }, { def: 'npc_rr_05', spot: 'ahead2', facing: 3 }, { def: 'npc_rr_06', spot: 'side', facing: 3 }],
  },
  {
    id: 're_rare_post', regions: ['glass_flats'], weight: 1.5, once: true, hours: { from: 7, to: 20 }, map: 'wild_track', dialogue: 'd_rr_post',
    npcs: [{ def: 'npc_rr_09', spot: 'ahead', facing: 3 }],
  },
  {
    id: 're_rare_handcar', regions: ['rail_corridor'], weight: 1.5, once: true, hours: { from: 6, to: 20 }, map: 'wild_track', dialogue: 'd_rr_handcar',
    npcs: [{ def: 'npc_rr_10', spot: 'ahead', facing: 3 }, { def: 'npc_rr_11', spot: 'ahead2', facing: 3 }],
  },
  {
    id: 're_rare_crossing', regions: ['rail_corridor'], weight: 1.5, once: true, hours: { from: 12, to: 16 }, map: 'wild_track', dialogue: 'd_rr_crossing',
    npcs: [{ def: 'npc_rr_12', spot: 'ahead', facing: 3 }],
  },
  {
    id: 're_rare_rope', regions: ['drowned_shore'], weight: 1.5, once: true, hours: { from: 7, to: 19 }, map: 'ds_wade', dialogue: 'd_rr_rope',
    npcs: [{ def: 'npc_rr_13', spot: 'ahead', facing: 3 }],
  },
  {
    id: 're_rare_crabs', regions: ['drowned_shore'], weight: 1.5, once: true, hours: { from: 8, to: 19 }, map: 'ds_wade', dialogue: 'd_rr_crabs',
    npcs: [{ def: 'npc_rr_14', spot: 'ahead', facing: 3 }],
  },
  {
    id: 're_rare_queue', regions: ['meridian'], weight: 1.5, once: true, hours: { from: 7, to: 19 }, map: 'wild_track', dialogue: 'd_rr_queue',
    npcs: [{ def: 'npc_rr_15', spot: 'ahead', facing: 3 }, { def: 'npc_rr_16', spot: 'ahead2', facing: 3 }],
  },
  {
    id: 're_rare_ear', regions: ['meridian'], weight: 1.5, once: true, hours: { from: 7, to: 21 }, map: 'wild_track', dialogue: 'd_rr_ear',
    npcs: [{ def: 'npc_rr_17', spot: 'ahead', facing: 3 }, { def: 'npc_rr_18', spot: 'side', facing: 3 }],
  },
  {
    id: 're_rare_coffin', regions: ['northern_wet'], weight: 1.5, once: true, map: 'nw_bank', dialogue: 'd_rr_coffin',
    npcs: [{ def: 'npc_rr_20', spot: 'ahead', facing: 3 }, { def: 'npc_rr_19', spot: 'boat', facing: 3 }],
  },
  {
    id: 're_rare_table', regions: ['northern_wet'], weight: 1.5, once: true, hours: { from: 14, to: 19 }, map: 'nw_bank', dialogue: 'd_rr_table',
    npcs: [{ def: 'npc_rr_26', spot: 'ahead', facing: 3 }],
  },
  {
    id: 're_rare_horn', regions: ['teeth'], weight: 1.5, once: true, hours: { from: 9, to: 15 }, map: 'tm_trail', dialogue: 'd_rr_horn',
    npcs: [{ def: 'npc_rr_21', spot: 'ahead', facing: 3 }],
  },
  {
    id: 're_rare_door', regions: ['teeth'], weight: 1.5, once: true, hours: { from: 6, to: 16 }, map: 'tm_trail', dialogue: 'd_rr_door',
    npcs: [{ def: 'npc_rr_23', spot: 'ahead', facing: 3 }],
  },
  {
    id: 're_rare_glass', regions: ['ashlands'], weight: 1.5, once: true, hours: { from: 7, to: 19 }, map: 'an_glass', dialogue: 'd_rr_glass',
    npcs: [{ def: 'npc_rr_24', spot: 'ahead', facing: 3 }],
  },
  {
    id: 're_rare_vend', regions: ['ashlands'], weight: 1.5, once: true, map: 'an_glass', dialogue: 'd_rr_vend',
    npcs: [{ def: 'npc_rr_25', spot: 'ahead', facing: 3 }],
  },
  {
    id: 're_rare_bell_after', regions: ['sallow'], weight: 1.5, once: true, hours: { from: 7, to: 9 }, if: { flag: 'rr_bell', eq: 'mended' },
    text: 'A bell, a long way off over the pans: one stroke, then a gap in which you can hear somebody deciding, then a great many all at once, very badly, as if nineteen people had been told they could each have a turn.',
    effects: [{ xp: 20 }],
  },
  {
    id: 're_rare_shade_after', regions: ['sallow'], weight: 1.5, once: true, hours: { from: 10, to: 17 }, if: { flag: 'rr_shade', eq: 'two' },
    text: 'Out on the white, five miles after the first, there is a second umbrella. A boy sits under it on a box, with a box beside him, very straight. "Shade," he calls. "Mr Penhale says you\'re free." You take the hour. It is a different ice cream.',
    effects: [{ time: 60 }, { xp: 15 }],
  },
  {
    id: 're_rare_string_after', regions: ['rail_corridor', 'teeth'], weight: 1.5, once: true, if: { any: [{ flag: 'rr_string', eq: 'round' }, { flag: 'rr_string', eq: 'over' }, { flag: 'rr_string', eq: 'in' }, { flag: 'rr_string', eq: 'paid' }] },
    text: 'There is a string across the way at knee height, pegged every forty paces, dead straight, going up over the hill in front of you and down off the hill behind. On the peg beside the path somebody has tied a scrap of paper: a very long number, and under it, *so far it\'s true*.',
    effects: [{ xp: 20 }],
  },
  {
    id: 're_rare_hut_after', regions: ['teeth'], weight: 1.5, once: true, hours: { from: 16, to: 6 }, if: { flag: 'rr_door', eq: 'carried' },
    text: 'The snow comes on at dusk, and there is a hut, and the hut has a green door with a letterbox. You sleep warm. In the morning you find that others have written on the back of it, under the first line and in different hands. *Did not burn you. Did not burn you. Thought about it.*',
    effects: [{ until: 7 }, { xp: 25 }],
  },
  {
    id: 're_rare_post_after', regions: ['glass_flats', 'rail_corridor'], weight: 1.5, once: true, hours: { from: 7, to: 20 }, if: { flag: 'rr_post', eq: 'round' },
    text: 'A man in a cap goes by on the other side of the road at a great pace, leaning a little to the left. The bag is full. He touches the cap to you and does not stop.',
    effects: [{ xp: 15 }],
  },
  {
    id: 're_rare_rope_after', regions: ['drowned_shore'], weight: 1.5, once: true, hours: { from: 7, to: 20 }, if: { any: [{ flag: 'rr_rope', eq: 'truth' }, { flag: 'rr_rope', eq: 'shown' }] },
    text: 'On a gatepost by the dike hangs a pan, scoured clean, with a rope through the handle. The rope is tied off in a bow. Someone has scratched on the bottom of the pan, *NO HARD FEELINGS. F.* When you pass again in the evening the pan is gone, and the rope is tied in a different knot.',
    effects: [{ xp: 20 }],
  },
];
