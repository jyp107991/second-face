import type { DialogueDef } from '../../engine/dialogue/dialogue';
import { d_dev_guide } from './dev';
import { ranked } from './ranks';
import { laidOver } from './side_lib';
import { GLASS_LAYS, GLASS_SIDE_DIALOGUES } from './side_glass';
import { HOME_LAYS, HOME_SIDE_DIALOGUES } from './side_home';
import { LINE_LAYS, LINE_SIDE_DIALOGUES } from './side_line';
import { PLANK_LAYS, PLANK_SIDE_DIALOGUES } from './side_plank';
import { POST_LAYS, POST_SIDE_DIALOGUES } from './side_post';
import { SALLOW_LAYS, SALLOW_SIDE_DIALOGUES } from './side_sallow';
import { SHORE_LAYS, SHORE_SIDE_DIALOGUES } from './side_shore';
import { TEETH_LAYS, TEETH_SIDE_DIALOGUES } from './side_teeth';
import { WET_LAYS, WET_SIDE_DIALOGUES } from './side_wet';
import { d_sh_ada, d_sh_calla, d_sh_dov, d_sh_hollis, d_sh_issa, d_sh_jonah, d_sh_mags, d_sh_nell, d_sh_pardo, d_sh_pike, d_sh_pumps, d_sh_room, d_sh_ruth, d_sh_tracks, d_sh_yusra } from './shale';
import { d_rd_brindle, d_rd_cage, d_rd_chest, d_rd_gate, d_rd_jack, d_rd_kessler, d_rd_perpetua, d_rd_table, d_rd_tank, d_rd_teo, d_rd_vasha, d_rd_wren } from './overpass';
import { d_rd_truck, d_tribute } from './tribute';
import { d_map } from './decode';
import { d_th_bikes, d_th_caravan, d_th_clerk, d_th_debtor, d_th_fence, d_th_gate, d_th_ledger, d_th_outrider_a, d_th_outrider_b, d_th_quartermaster, d_th_rates, d_th_sergeant, d_th_terminal } from './tollhouse';
import { d_sg_camp, d_sg_cot, d_sg_gully, d_sg_relay, d_sg_tally } from './signalhill';
import { d_sh_ilya } from './a1_shale';
import { d_re_axle, d_re_caravan, d_re_drifter, d_re_patrol, d_re_scouts, d_re_shakedown, d_re_walker, d_re_wheel } from './wilds';
import { d_wp_marit, d_wp_pump, d_wp_valvehouse } from './landmarks';
import { d_sp_hound, d_sp_truck } from './saltpan';
import { d_or_anselm, d_or_dun, d_or_leavings, d_or_petra, d_or_shrine, d_or_thieves, d_or_well } from './orchard';
import { EXTRA_DIALOGUES } from './extras';
import { SMALLTALK_DIALOGUES } from './smalltalk';
import { WHEEL_DIALOGUES } from './wheel';
import { ACT1_SIDE_DIALOGUES } from './act1_sides';
import { NINEBRIDGE_DIALOGUES } from './ninebridge';
import { OPENFIELD_DIALOGUES } from './openfield';
import { SUMP_DIALOGUES } from './sump';
import { MERIDIAN_DIALOGUES } from './meridian';
import { MARKET_DIALOGUES } from './md_market';
import { SINK_DIALOGUES } from './md_sink';
import { LANTERN_DIALOGUES } from './md_lantern';
import { STACKS_DIALOGUES } from './md_stacks';
import { BRIDGEWARD_DIALOGUES } from './md_bridgeward';
import { CROWN_DIALOGUES } from './md_crown';
import { SPIRE_DIALOGUES } from './md_spire';
import { COURT_DIALOGUES } from './md_court';
import { RING_DIALOGUES } from './md_ring';
import { RAID_DIALOGUES } from './md_raid';
import { SKIRTS_DIALOGUES } from './hs_skirts';
import { PARTS_DIALOGUES } from './hs_parts';
import { KES_DIALOGUES } from './hs_kes';
import { HC_TERRACE_DIALOGUES } from './hc_halcyon';
import { HC_CLINIC_DIALOGUES } from './hc_clinic';
import { HC_BOARD_DIALOGUES } from './hc_board';
import { LINE_DIALOGUES } from './rc_line';
import { CARAVAN_DIALOGUES } from './caravan';
import { FOURWAYS_DIALOGUES } from './rc_fourways';
import { HALTS_DIALOGUES } from './rc_halts';
import { YARD_DIALOGUES } from './rc_yard';
import { STILTS_DIALOGUES } from './ds_stilts';
import { RIGS_DIALOGUES } from './ds_rigs';
import { DOCKS_DIALOGUES } from './md_docks';
import { RIVER_DIALOGUES } from './nw_river';
import { RARE_DIALOGUES } from './rare';
import { PIT_DIALOGUES } from './tm_pit';
import { DAM_DIALOGUES } from './nw_dam';
import { SAWTOWN_DIALOGUES } from './nw_sawtown';
import { LANDING_DIALOGUES } from './nw_landing';
import { SPINDLE_DIALOGUES } from './an_spindle';
import { KELSO_DIALOGUES } from './an_kelso';
import { LONGNIGHT_DIALOGUES } from './ln_longnight';
import { A3_ORDER_DIALOGUES } from './a3_order';
import { A3_MAST_DIALOGUES } from './a3_mast';
import { A3_ROAD_DIALOGUES } from './a3_road';
import { A3_SHALE_DIALOGUES } from './a3_shale';
import { A3_KNOCK_DIALOGUES } from './a3_knock';
import { A3_FORCES_DIALOGUES } from './a3_forces';
import { A3_FIRE_DIALOGUES } from './a3_fire';
import { A3_CISTERN_DIALOGUES } from './a3_cistern';
import { A3_RING_DIALOGUES } from './a3_ring';
import { A3_DOOR_DIALOGUES } from './a3_door';
import { A3_AFTER_DIALOGUES } from './a3_after';
import { A3_CLOSE_DIALOGUES } from './a3_close';
import { A3_READY_DIALOGUES } from './a3_ready';
import { A3_STEPS_DIALOGUES } from './a3_steps';
import { A3_EPILOGUE_DIALOGUES } from './a3_epilogue';
import { A3_VAULT_DIALOGUES } from './a3_vault';
import { A3_END_DIALOGUES } from './a3_ends';
import { d_dw_approach, d_dw_cato, d_dw_clerk, d_dw_console, d_dw_diary_table, d_dw_door, d_dw_juno, d_dw_oriel, d_dw_panel, d_dw_pumps, d_dw_sable, d_dw_valve, d_dw_wick } from './drywells';
import { d_kn_maud, d_kn_hatch, d_kn_linnet, d_kn_buyer, d_kn_factor, d_kn_dace, d_kn_rib, d_kn_mast, d_kn_corin, d_kn_windpump, d_kn_snare, d_kn_postbook, d_kn_door, d_kn_tollsign, d_kn_watch, d_kn_stranger, d_kn_outriders, d_kn_bed, d_kn_linnet_shale, d_kn_afua } from './knock';
import { d_c9_bram, d_c9_ines, d_c9_pell, d_c9_tamsin, d_c9_teague } from './ch1_cistern';

/** Every conversation something in the game opens. (Trees that another carries whole stay in their own files, under it:
 * the Cistern's and Signal Hill's first ones, the Grille; tests/reach.test.ts keeps the list honest.) */
export const DIALOGUES: Record<string, DialogueDef> = ranked(laidOver(Object.fromEntries([
  d_dev_guide, d_kn_maud, d_kn_hatch, d_kn_linnet, d_kn_buyer, d_kn_factor, d_kn_dace, d_kn_rib, d_kn_mast, d_kn_corin, d_kn_windpump, d_kn_snare, d_kn_postbook, d_kn_door, d_kn_tollsign, d_kn_watch, d_kn_stranger, d_kn_outriders, d_kn_bed, d_kn_linnet_shale, d_kn_afua, d_c9_pell, d_c9_ines, d_c9_tamsin, d_c9_bram, d_c9_teague,
  d_sh_mags, d_sh_room, d_sh_pumps, d_sh_nell, d_sh_ada, d_sh_jonah, d_sh_issa, d_sh_pike, d_sh_calla, d_sh_hollis, d_sh_yusra, d_sh_dov, d_sh_pardo, d_sh_ruth, d_sh_tracks,
  d_rd_gate, d_rd_brindle, d_rd_kessler, d_rd_vasha, d_rd_wren, d_rd_teo, d_rd_cage, d_rd_table, d_rd_perpetua, d_rd_jack, d_rd_tank, d_rd_chest, d_tribute, d_rd_truck, d_map,
  d_th_gate, d_th_sergeant, d_th_clerk, d_th_ledger, d_th_terminal, d_th_fence, d_th_rates, d_th_bikes, d_th_outrider_a, d_th_outrider_b, d_th_quartermaster, d_th_debtor, d_th_caravan,
  d_sg_camp, d_sg_gully, d_sg_tally, d_sg_relay, d_sg_cot, d_sh_ilya,
  d_dw_approach, d_dw_sable, d_dw_oriel, d_dw_juno, d_dw_cato, d_dw_wick, d_dw_door, d_dw_console, d_dw_panel, d_dw_valve, d_dw_pumps, d_dw_diary_table, d_dw_clerk,
  d_re_patrol, d_re_drifter, d_re_scouts, d_re_wheel, d_re_walker, d_re_caravan, d_re_axle, d_re_shakedown, d_wp_marit, d_wp_pump, d_wp_valvehouse,
  d_sp_hound, d_sp_truck, d_or_anselm, d_or_petra, d_or_dun, d_or_shrine, d_or_well, d_or_leavings, d_or_thieves,
  ...CARAVAN_DIALOGUES, ...EXTRA_DIALOGUES, ...SMALLTALK_DIALOGUES, ...WHEEL_DIALOGUES, ...ACT1_SIDE_DIALOGUES, ...NINEBRIDGE_DIALOGUES, ...OPENFIELD_DIALOGUES, ...SUMP_DIALOGUES, ...MERIDIAN_DIALOGUES, ...MARKET_DIALOGUES, ...SINK_DIALOGUES, ...LANTERN_DIALOGUES, ...STACKS_DIALOGUES, ...BRIDGEWARD_DIALOGUES, ...CROWN_DIALOGUES, ...SPIRE_DIALOGUES, ...COURT_DIALOGUES, ...RING_DIALOGUES, ...RAID_DIALOGUES, ...SKIRTS_DIALOGUES, ...PARTS_DIALOGUES, ...KES_DIALOGUES, ...LINE_DIALOGUES, ...FOURWAYS_DIALOGUES, ...HALTS_DIALOGUES, ...YARD_DIALOGUES,
  ...STILTS_DIALOGUES, ...RIGS_DIALOGUES, ...DOCKS_DIALOGUES,
  ...RARE_DIALOGUES,
  ...RIVER_DIALOGUES, ...PIT_DIALOGUES, ...DAM_DIALOGUES, ...SAWTOWN_DIALOGUES, ...LANDING_DIALOGUES,
  ...SPINDLE_DIALOGUES, ...KELSO_DIALOGUES, ...LONGNIGHT_DIALOGUES,
  ...A3_ORDER_DIALOGUES,
  ...A3_MAST_DIALOGUES,
  ...A3_ROAD_DIALOGUES,
  ...A3_SHALE_DIALOGUES,
  ...A3_KNOCK_DIALOGUES,
  ...A3_FORCES_DIALOGUES,
  ...A3_FIRE_DIALOGUES,
  ...A3_CISTERN_DIALOGUES,
  ...A3_RING_DIALOGUES,
  ...A3_DOOR_DIALOGUES,
  ...A3_AFTER_DIALOGUES,
  ...A3_CLOSE_DIALOGUES,
  ...A3_READY_DIALOGUES,
  ...A3_STEPS_DIALOGUES,
  ...A3_EPILOGUE_DIALOGUES,
  ...A3_VAULT_DIALOGUES,
  ...A3_END_DIALOGUES,
  ...HC_TERRACE_DIALOGUES, ...HC_CLINIC_DIALOGUES, ...HC_BOARD_DIALOGUES,
  ...WET_SIDE_DIALOGUES, ...LINE_SIDE_DIALOGUES, ...SHORE_SIDE_DIALOGUES, ...GLASS_SIDE_DIALOGUES, ...TEETH_SIDE_DIALOGUES, ...SALLOW_SIDE_DIALOGUES, ...HOME_SIDE_DIALOGUES, ...PLANK_SIDE_DIALOGUES, ...POST_SIDE_DIALOGUES,
].map((d) => [d.id, d])), [...WET_LAYS, ...LINE_LAYS, ...SHORE_LAYS, ...GLASS_LAYS, ...TEETH_LAYS, ...SALLOW_LAYS, ...HOME_LAYS, ...PLANK_LAYS, ...POST_LAYS]));
