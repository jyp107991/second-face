import type { ChromeDef } from '../../engine/stats/chrome';
import type { Cond } from '../../engine/world/logic';

/**
 * The chrome a playthrough can find or buy (~10–14 placed in the world; DESIGN §2c.1). Prices are street
 * prices in Tolls. Abilities are verbs systems check with hasFlag ('chrome_*').
 */
const C: ChromeDef[] = [
  // Eyes
  { id: 'ch_eye_scope', name: 'Scope Eye', desc: 'A salvaged military optic. Finds the gap in any armour and the tremble in any hand.', slot: 'eyes', grade: 'old', drift: 9, price: 1400, visible: true,
    mods: [{ target: 'hit_ranged', add: 8 }, { target: 'derived:sightRange', add: 4 }], abilities: ['chrome_weakpoint_optics'], surgery: { hours: 6, difficulty: 55 } },
  { id: 'ch_eye_heat', name: 'Ember Eyes', desc: 'Mender-built thermal lenses. Bodies glow through thin walls; the world looks like a fever.', slot: 'eyes', grade: 'dark', drift: 12, price: 900, visible: true,
    abilities: ['chrome_heat_vision'], upkeep: { item: 'u_powercell', everyDays: 10 }, surgery: { hours: 5, difficulty: 45 } },
  { id: 'ch_eye_concern', name: 'Clearsight', desc: 'Concern optics: perfect vision, face recognition, a quiet overlay of names and debts.', slot: 'eyes', grade: 'concern', drift: 8, price: 3200, visible: false, networked: true,
    mods: [{ target: 'skill:speech', add: 5 }, { target: 'hit_ranged', add: 5 }], abilities: ['chrome_face_recall', 'chrome_weakpoint_optics'], surgery: { hours: 4, difficulty: 70 } },
  // Neural
  { id: 'ch_neural_reflex', name: 'Kick Wiring', desc: 'Reflex boosters spliced into the spine’s top. Time stutters; you do not.', slot: 'neural', grade: 'dark', drift: 16, price: 2200, visible: false,
    mods: [{ target: 'derived:initiative', add: 6 }], abilities: ['chrome_reflex_burst'], upkeep: { item: 'u_holdfast', everyDays: 5 }, surgery: { hours: 10, difficulty: 70 } },
  { id: 'ch_neural_link', name: 'Gridjack', desc: 'A neural port and interface. In a city, the grid answers when you think at it.', slot: 'neural', grade: 'old', drift: 10, price: 2600, visible: true,
    mods: [{ target: 'skill:science', add: 10 }], abilities: ['chrome_grid_link'], surgery: { hours: 8, difficulty: 65 } },
  // Arms
  { id: 'ch_arm_breaker', name: 'Breaker Arm', desc: 'A hydraulic forearm. Doors, plating and bones are all just resistance.', slot: 'armR', grade: 'dark', drift: 14, price: 1800, visible: true,
    mods: [{ target: 'dmg_melee', add: 6 }, { target: 'attr:brawn', add: 2 }], abilities: ['chrome_breaker_arm'], upkeep: { item: 'u_powercell', everyDays: 7 }, surgery: { hours: 9, difficulty: 50 } },
  { id: 'ch_arm_contract', name: 'Contract Arm', desc: 'Company issue fitted at Halcyon’s gate: a carbon forearm with a lift at the elbow, the kind the pay office puts on debtors who carry. Strong and tireless, and switched off from the hill if the pay office says so.', slot: 'armR', grade: 'concern', drift: 8, price: 2200, visible: true, networked: true,
    mods: [{ target: 'dmg_melee', add: 4 }, { target: 'attr:brawn', add: 1 }, { target: 'derived:carry', add: 15 }], abilities: ['chrome_breaker_arm'], surgery: { hours: 7, difficulty: 60 } },
  { id: 'ch_arm_steady', name: 'Gyro Hand', desc: 'A stabilised pre-Burn surgical hand. Never shakes, never tires.', slot: 'armL', grade: 'old', drift: 7, price: 1100, visible: true,
    mods: [{ target: 'skill:medicine', add: 10 }, { target: 'skill:mechanics', add: 5 }, { target: 'hit_ranged', add: 4 }], surgery: { hours: 7, difficulty: 50 } },
  // Legs
  { id: 'ch_legs_spring', name: 'Spring Legs', desc: 'Sprung shins and reinforced knees. Rooftops are just another floor.', slot: 'legs', grade: 'dark', drift: 13, price: 1600, visible: true,
    mods: [{ target: 'derived:ap', add: 1 }], abilities: ['chrome_spring_legs'], upkeep: { item: 'u_holdfast', everyDays: 7 }, surgery: { hours: 12, difficulty: 55 } },
  { id: 'ch_legs_strider', name: 'Strider Frames', desc: 'Concern carbon frames. Carry a mule’s load; walk all day.', slot: 'legs', grade: 'concern', drift: 9, price: 2800, visible: false, networked: true,
    mods: [{ target: 'derived:carry', add: 50 }, { target: 'derived:ap', add: 1 }], surgery: { hours: 10, difficulty: 70 } },
  { id: 'ch_neural_lattice', name: 'Lattice Port', desc: 'Concern work: a port at the nape and a lattice down the top of the spine, the kind the pay office fits its grid-hands. Halcyon’s grid answers when you think at it, and so does Halcyon.', slot: 'neural', grade: 'concern', drift: 9, price: 3000, visible: true, networked: true,
    mods: [{ target: 'skill:science', add: 8 }, { target: 'skill:security', add: 5 }], abilities: ['chrome_grid_link'], surgery: { hours: 6, difficulty: 65 } },
  { id: 'ch_neural_regent', name: 'Board Lattice', desc: 'The Board’s own work, never sold below the rim: a lattice down the whole of the spine that runs a second, faster mind beside yours. A moment comes apart into steps you can choose between. It is the best chrome in the Reach, and it reports everything.', slot: 'neural', grade: 'concern', drift: 18, price: 7800, visible: true, networked: true,
    mods: [{ target: 'derived:ap', add: 2 }, { target: 'derived:initiative', add: 8 }, { target: 'skill:science', add: 10 }, { target: 'skill:speech', add: 5 }], abilities: ['chrome_reflex_burst', 'chrome_grid_link'], surgery: { hours: 16, difficulty: 85 } },
  // Spine
  { id: 'ch_spine_hauler', name: 'Hauler Spine', desc: 'Company issue for the pits: a braced spine with a lift-assist at the hips. It carries a cart’s load, never tires, and reports every load to the pay office.', slot: 'spine', grade: 'concern', drift: 7, price: 1600, visible: true, networked: true,
    mods: [{ target: 'derived:carry', add: 45 }, { target: 'derived:maxHp', add: 5 }], abilities: ['chrome_heavy_bearer'], surgery: { hours: 8, difficulty: 55 } },
  { id: 'ch_spine_load', name: 'Loadbearer Spine', desc: 'A braced spine from a dead labour gang. Heavy weapons stop being heavy.', slot: 'spine', grade: 'old', drift: 8, price: 1300, visible: true,
    mods: [{ target: 'derived:carry', add: 40 }, { target: 'derived:maxHp', add: 5 }], abilities: ['chrome_heavy_bearer'], surgery: { hours: 12, difficulty: 60 } },
  // Skin
  { id: 'ch_skin_plate', name: 'Subdermal Plate', desc: 'Ceramic scales under the skin. Shows at the knuckles and collarbones.', slot: 'skin', grade: 'dark', drift: 11, price: 1500, visible: true,
    mods: [{ target: 'derived:dt', add: 3 }, { target: 'derived:dr', add: 10 }], surgery: { hours: 14, difficulty: 50 } },
  { id: 'ch_skin_weave', name: 'Silkweave', desc: 'Concern dermal mesh: stops a knife, passes for perfect skin.', slot: 'skin', grade: 'concern', drift: 7, price: 3500, visible: false, networked: true,
    mods: [{ target: 'derived:dr', add: 15 }, { target: 'skill:speech', add: 3 }], surgery: { hours: 12, difficulty: 75 } },
  // Organs
  { id: 'ch_org_lungs', name: 'Filter Lungs', desc: 'Scrubber lungs. Dust storms, spores and gas are just weather.', slot: 'organs', grade: 'old', drift: 6, price: 1200, visible: false,
    mods: [{ target: 'derived:radResist', add: 20 }, { target: 'derived:poisonResist', add: 30 }], abilities: ['chrome_filter_lungs'], surgery: { hours: 10, difficulty: 60 } },
  { id: 'ch_org_heart', name: 'Second Heart', desc: 'A backup pump that kicks when the first one stops. Once a day.', slot: 'organs', grade: 'dark', drift: 10, price: 2400, visible: false,
    abilities: ['chrome_backup_heart'], upkeep: { item: 'u_holdfast', everyDays: 10 }, surgery: { hours: 14, difficulty: 75 } },
  { id: 'ch_org_voice', name: 'Echo Larynx', desc: 'A voice box that can wear anyone’s voice it has heard long enough.', slot: 'organs', grade: 'concern', drift: 9, price: 3000, visible: false, networked: true,
    mods: [{ target: 'skill:speech', add: 5 }], abilities: ['chrome_mimic_voice'], surgery: { hours: 6, difficulty: 70 } },
];

export const CHROME: Record<string, ChromeDef> = Object.fromEntries(C.map((c) => [c.id, c]));

/** Wearing any Concern piece (networked): the Leash can see you (B4). A flag-free expression of the backdoor in every
 * Concern implant, read by the Skirts' and Halcyon's content (the greys' lens, Kes, the gate). */
export const LEASHED: Cond = { any: C.filter((c) => c.networked).map((c) => ({ chrome: c.id })) };
