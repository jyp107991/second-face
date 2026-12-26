import type { MapDef } from '../../engine/data/types';

/**
 * The lockers and shelves a rank opens (DESIGN §2d): map, container and the access id of the rank whose people it is for. For them it
 * is not locked and what they take is not stolen; for everybody else it is as it was. A rank that is lost locks it again.
 */
const STORES: Record<string, Record<string, string>> = {
  shale: { militia_locker: 'shale_armoury', mender_shelf: 'mender_shelf' },
  overpass: { hall_crate: 'overpass_gate', jack_shelf: 'overpass_bus' },
  tollhouse: { bunk_locker: 'guild_lockers' },
  ninebridge: { nb_toll_locker: 'guild_lockers', nb_vault: 'exchange_vault' },
  rc_fourways: { rc_fw_berth_locker: 'line_firstclass' },
  openfield: { of_yard_crate: 'choir_store', of_store_locker: 'openfield_halls' },
  md_precinct: { md_booth_locker: 'precinct_station', md_clinic_locker: 'precinct_station', md_armoury: 'precinct_armoury' },
  md_spire: { ar_sp_shelf2: 'precinct_armoury' },
  md_crown: { cr_kitchen_locker: 'crown_salons', cr_wine: 'crown_salons', cr_shelf: 'crown_terraces' },
  md_lantern: { lr_bar_stash: 'gilt_stash' },
  md_bridgeward: { bw_hall_locker: 'rustmouth_hall', bw_chop_locker: 'rustmouth_shop' },
  hs_six: { hs_six_crate: 'shift_hall' },
  hc_terrace: { hc_tr_crate: 'halcyon_gardens', hc_tr_shelf: 'halcyon_board' },
  hc_clinic: { hc_cl_shelf: 'halcyon_clinic' },
};

/** The maps with their stores open to those they are kept for. */
export function stored(maps: Record<string, MapDef>): Record<string, MapDef> {
  const out = { ...maps };
  for (const [id, stores] of Object.entries(STORES)) {
    const m = maps[id];
    if (!m) throw new Error(`stores: no map ${id}`);
    const containers = { ...m.containers };
    for (const [c, access] of Object.entries(stores)) {
      const d = containers[c];
      if (!d) throw new Error(`stores: no container ${id}/${c}`);
      containers[c] = { ...d, yoursIf: d.yoursIf ? { any: [d.yoursIf, { access }] } : { access } };
    }
    out[id] = { ...m, containers };
  }
  return out;
}
