import type { RuinSiteDef } from '../../engine/world/ruins';

/** Every ruin by the road, by its region: what it was, what it is built of, what people call it, and how far along which road. */
const at = (id: string, region: string, name: string, plan: string, style: string, road: string, along: number): RuinSiteDef => ({ id: `ruin_${id}`, region, name, plan, style, road, along });

export const RUIN_SITES: RuinSiteDef[] = [
  at('sl_01', 'sallow', 'Cobb\'s Fill', 'fill', 'brick', 'shale-rustdogs', 0.5),
  at('sl_02', 'sallow', 'Aldine\'s', 'farm', 'wood', 'shale-drywells', 0.36),
  at('sl_03', 'sallow', 'Relift Six', 'pumps', 'concrete', 'shale-drywells', 0.7),
  at('sl_04', 'sallow', 'Long Acre', 'barn', 'wood', 'shale-tollhouse', 0.3),
  at('sl_05', 'sallow', 'Day Ward', 'clinic', 'concrete', 'shale-tollhouse', 0.62),
  at('sl_06', 'sallow', 'Bluebird', 'motel', 'adobe', 'rustdogs-tollhouse', 0.5),
  at('sl_07', 'sallow', 'Tally School', 'school', 'brick', 'tollhouse-junction', 0.25),
  at('sl_08', 'sallow', 'Brine Store', 'cold', 'tin', 'drywells-lm_sallow_02', 0.5),

  at('gf_01', 'glass_flats', 'Last Gallon', 'fill', 'concrete', 'tollhouse-ninebridge', 0.55),
  at('gf_02', 'glass_flats', 'Shed Eleven', 'depot', 'tin', 'ninebridge-openfield', 0.5),
  at('gf_03', 'glass_flats', 'Barrier Up', 'post', 'bunker', 'ninebridge-sump', 0.35),
  at('gf_04', 'glass_flats', 'Long Mast', 'relay', 'concrete', 'openfield-sump', 0.5),
  at('gf_05', 'glass_flats', 'Vacancy', 'motel', 'brick', 'ninebridge-sump', 0.7),
  at('gf_06', 'glass_flats', 'Burns Unit', 'clinic', 'brick', 'openfield-halt_w', 0.25),

  at('rc_01', 'rail_corridor', 'Mile Ninety', 'halt', 'wood', 'junction-halt_e', 0.3),
  at('rc_02', 'rail_corridor', 'Parcels', 'depot', 'concrete', 'junction-depot', 0.5),
  at('rc_03', 'rail_corridor', 'Second Pumps', 'fill', 'brick', 'junction-halt_e', 0.55),
  at('rc_04', 'rail_corridor', 'Bright\'s', 'farm', 'wood', 'openfield-halt_w', 0.8),
  at('rc_05', 'rail_corridor', 'Doubleday Dairy', 'barn', 'tin', 'junction-halt_e', 0.8),
  at('rc_06', 'rail_corridor', 'Little Chairs', 'school', 'wood', 'depot-timber', 0.2),
  at('rc_07', 'rail_corridor', 'Control Four', 'post', 'concrete', 'meridian-halt_w', 0.62),
  at('rc_08', 'rail_corridor', 'Traveller\'s', 'motel', 'wood', 'tollhouse-junction', 0.72),
  at('rc_09', 'rail_corridor', 'Cross Ward', 'clinic', 'brick', 'meridian-halt_w', 0.84),

  at('ds_01', 'drowned_shore', 'Netmaker\'s', 'boats', 'wood', 'meridian-hamlet_shore', 0.78),
  at('ds_02', 'drowned_shore', 'Tide House', 'block', 'brick', 'meridian-hamlet_shore', 0.64),
  at('ds_03', 'drowned_shore', 'Icehouse', 'cold', 'concrete', 'meridian-rigs', 0.62),
  at('ds_04', 'drowned_shore', 'High Water School', 'school', 'brick', 'ninebridge-meridian', 0.76),
  at('ds_05', 'drowned_shore', 'Relift Two', 'pumps', 'brick', 'riverdock-meridian', 0.72),
  at('ds_06', 'drowned_shore', 'Saltings Post', 'post', 'concrete', 'ninebridge-meridian', 0.66),
  at('ds_07', 'drowned_shore', 'Rooms to Let', 'motel', 'wood', 'riverdock-meridian', 0.6),

  at('md_01', 'meridian', 'Cope House', 'block', 'concrete', 'ninebridge-meridian', 0.86),
  at('md_02', 'meridian', 'Outer Parcels', 'depot', 'concrete', 'meridian-halt_w', 0.14),
  at('md_03', 'meridian', 'Fare Stage', 'fill', 'concrete', 'riverdock-meridian', 0.84),
  at('md_04', 'meridian', 'Wallside Clinic', 'clinic', 'brick', 'meridian-halt_w', 0.27),

  at('nw_01', 'northern_wet', 'Upper Saw', 'saw', 'wood', 'timber-dam', 0.3),
  at('nw_02', 'northern_wet', 'Kessel\'s', 'farm', 'wood', 'depot-timber', 0.72),
  at('nw_03', 'northern_wet', 'Relift Nine', 'pumps', 'concrete', 'dam-riverdock', 0.5),
  at('nw_04', 'northern_wet', 'No Wheel', 'saw', 'tin', 'timber-dam', 0.68),
  at('nw_05', 'northern_wet', 'Slipway', 'boats', 'tin', 'dam-riverdock', 0.76),
  at('nw_06', 'northern_wet', 'Reedy Halt', 'halt', 'brick', 'riverdock-meridian', 0.1),
  at('nw_07', 'northern_wet', 'Wet Mast', 'relay', 'tin', 'dam-riverdock', 0.25),

  at('tt_01', 'teeth', 'Number Nine', 'wind', 'tin', 'halt_e-mine_teeth', 0.8),
  at('tt_02', 'teeth', 'Saddle Post', 'post', 'bunker', 'mine_teeth-skirts', 0.24),
  at('tt_03', 'teeth', 'Cold Mast', 'relay', 'concrete', 'mine_teeth-skirts', 0.44),
  at('tt_04', 'teeth', 'Long Saw', 'saw', 'wood', 'halt_e-mine_teeth', 0.6),
  at('tt_05', 'teeth', 'Snow Halt', 'halt', 'wood', 'mine_teeth-skirts', 0.84),
  at('tt_06', 'teeth', 'Widow Head', 'wind', 'bunker', 'mine_teeth-skirts', 0.68),

  at('al_01', 'ashlands', 'Post Nineteen', 'post', 'bunker', 'drywells-lm_ash_01', 0.5),
  at('al_02', 'ashlands', 'Terrace End', 'block', 'brick', 'drywells-lm_ash_01', 0.62),
  at('al_03', 'ashlands', 'Bent Mast', 'relay', 'concrete', 'drywells-lm_ash_01', 0.8),
  at('al_04', 'ashlands', 'Last Shift', 'wind', 'bunker', 'spindle-lm_ash_02', 0.5),
  at('al_05', 'ashlands', 'Stairs', 'block', 'concrete', 'spindle-lm_ash_01', 0.5),
];
