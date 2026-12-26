"""
What lies about in the later places for whoever looks: things to open and search among the props the generators set down.
Kept in one table so the economy reads as a whole (docs/qa/economy.txt measures what a playthrough finds). A generator writes
its map through placed(), which gives the prop standing at the tile its id and the map the container of that id.

(prop kind, x, y, id, name, items, tolls, lock)
"""

from boards import boarded

FINDS = {
    'an_glass': [
        ('car_wreck', 18, 7, 'an_gl_car', 'Car Fused Shut', [['w_arc_pistol', 1], ['a_cell', 4]], 0, 75),
        ('debris', 4, 18, 'an_gl_slag', 'Slag', [['j_an_lens', 2]], 0, 0),
    ],
    'an_pemberton': [
        ('crate', 38, 37, 'an_pb_crate', "Surveyor's Crate", [['j_an_lens', 2], ['c_radflush', 1]], 0, 0),
        ('crate', 25, 17, 'an_pb_crate2', 'Wired Crate', [['j_controller', 1], ['a_cell', 6]], 0, 65),
    ],
    'an_saddleback': [
        ('crate', 35, 8, 'an_sb_crate', 'Cable Crate', [['j_an_lens', 1], ['u_powercell', 2], ['c_radflush', 1]], 0, 45),
    ],
    'ds_rigs': [
        ('barrel_rust', 26, 25, 'ds_rg_barrel', 'Oil Barrel', [['j_fuel', 5]], 0, 0),
        ('crate', 56, 30, 'ds_rg_crate', "Diver's Crate", [['t_rebreather', 1], ['j_controller', 1]], 0, 60),
    ],
    'ds_wade': [
        ('wagon', 10, 17, 'ds_wd_wagon', 'Drowned Wagon', [['j_tin', 2], ['c_stillwater', 1], ['c_iodine', 1]], 18, 0),
        ('car_wreck', 27, 18, 'ds_wd_car', 'Car Below the Waterline', [['r_gasmask', 1], ['j_controller', 1]], 0, 55),
    ],
    'hc_board': [
        ('shelf', 10, 3, 'hc_bd_shelf', 'Drinks Shelf', [['c_bitters', 4], ['c_stillwater', 4]], 260, 0),
        ('shelf', 19, 3, 'hc_bd_safe', 'Safe Behind the Books', [['w_arc_pistol', 1], ['a_cell', 8]], 850, 75),
    ],
    'hc_clinic': [
        ('locker', 10, 28, 'hc_cl_locker', 'Staff Locker', [['c_kick', 2], ['c_radflush', 2]], 140, 55),
        ('locker', 21, 28, 'hc_cl_locker2', 'Staff Locker', [['c_knitkit', 2], ['c_dk_inhaler', 1]], 95, 55),
        ('shelf', 41, 12, 'hc_cl_shelf', 'Dispensary Shelf', [['c_iodine', 3], ['c_bandage', 5], ['c_splint', 2]], 0, 50),
    ],
    'hc_terrace': [
        ('crate', 53, 47, 'hc_tr_crate', 'Landing Crate', [['u_powercell', 2], ['c_fruit', 5]], 0, 45),
        ('shelf', 68, 41, 'hc_tr_shelf', 'Guest Shelf', [['c_stillwater', 3], ['c_kick', 1]], 320, 55),
        ('debris', 4, 53, 'hc_tr_drop', 'Something Dropped', [['c_radflush', 1]], 60, 0),
    ],
    'hc_works': [
        ('shelf', 45, 18, 'hc_wk_shelf', 'Controller Shelf', [['j_controller', 3], ['j_electronics', 6], ['u_powercell', 2]], 0, 65),
    ],
    'hs_six': [
        ('crate', 25, 14, 'hs_six_crate', 'Shift Crate', [['c_radflush', 2], ['c_splint', 1]], 0, 40),
        ('crate', 28, 26, 'hs_six_crate2', 'Sealed Crate', [['u_holdfast', 3], ['u_powercell', 2]], 0, 60),
    ],
    'md_crown': [
        ('crate', 46, 39, 'cr_wine', 'Wine Crate', [['c_stillwater', 5]], 0, 35),
        ('shelf', 44, 4, 'cr_shelf', 'Shelf of Favours', [['r_velvet', 1], ['c_kick', 2]], 210, 50),
        ('barrel', 58, 33, 'cr_barrel', 'Kitchen Barrel', [['c_fruit', 6]], 0, 0),
    ],
    'md_spire': [
        ('crate', 39, 23, 'ar_sp_crate', 'Bindery Crate', [['j_cloth', 6], ['c_stillwater', 2]], 0, 40),
        ('shelf', 48, 8, 'ar_sp_shelf', 'Surety Shelf', [], 380, 0),
        ('shelf', 60, 22, 'ar_sp_shelf2', "Warden's Shelf", [['a_556', 24], ['c_knitkit', 2]], 0, 55),
        ('crate', 8, 40, 'ar_sp_crate2', 'Undercroft Crate', [['r_riot', 1], ['a_12ga_slug', 10]], 0, 65),
        ('barrel', 55, 42, 'ar_sp_barrel', 'Barrel by the Steps', [['j_glass', 4]], 18, 0),
    ],
    'md_vault': [
        ('crate', 10, 20, 'md_vt_crate', 'Bonded Crate', [['u_powercell', 4], ['a_556_ap', 16]], 420, 60),
        ('shelf', 46, 12, 'md_vt_shelf', 'Deposit Shelf', [['c_stillwater', 2]], 640, 70),
        ('shelf', 46, 18, 'md_vt_shelf2', 'Deposit Shelf', [['j_an_lens', 2]], 310, 0),
    ],
    'nw_bank': [
        ('wagon', 36, 8, 'nw_bk_wagon', 'Wagon in the Reeds', [['j_pelt', 4], ['c_smoked_fish', 3], ['w_machete', 1]], 24, 0),
        ('debris', 26, 12, 'nw_bk_drift', 'Driftwood', [['c_stillwater', 1], ['j_glass', 3]], 16, 0),
    ],
    'nw_gallery': [
        ('barrel_rust', 20, 5, 'nw_gl_barrel', 'Oil Barrel', [['j_fuel', 4], ['t_repair', 1]], 0, 0),
        ('debris', 4, 7, 'nw_gl_bag', 'Bag Under the Rubble', [['c_knitkit', 1], ['a_9mm', 14]], 55, 0),
    ],
    'nw_sawtown': [
        ('crate', 55, 20, 'nw_st_crate', 'Saw Crate', [['t_repair', 2], ['j_scrap', 6]], 0, 35),
        ('shelf', 54, 8, 'nw_st_shelf', 'Pay Shelf', [], 120, 50),
        ('tent', 4, 27, 'nw_st_tent', 'Empty Tent', [['j_pelt', 2], ['c_meat', 2]], 14, 0),
    ],
    'rc_halt_e': [
        ('crate', 23, 14, 'rc_he_crate', 'Tin Crate', [['j_tin', 4], ['c_jerky', 2]], 0, 30),
        ('shelf', 27, 6, 'rc_he_shelf', 'Ticket Shelf', [['c_bitters', 2], ['j_electronics', 1]], 22, 0),
    ],
    'rc_halt_w': [
        ('locker', 26, 6, 'rc_hw_locker', 'Signal Locker', [['a_38', 18], ['j_wiring', 2], ['c_tin', 1]], 35, 40),
        ('crate', 43, 26, 'rc_hw_crate', 'Track Crate', [['j_scrap', 8], ['j_fuel', 1], ['t_repair', 1]], 0, 0),
    ],
    'rc_kettle': [
        ('crate', 22, 9, 'rc_kt_crate', 'Split Crate', [['j_scrap', 5], ['a_12ga', 6]], 0, 0),
        ('crate', 18, 10, 'rc_kt_strongbox', 'Strongbox', [['c_knitkit', 1]], 85, 55),
    ],
    'rc_yard': [
        ('crate', 16, 4, 'rc_yd_crate', 'Boiler Spares', [['j_electronics', 2], ['j_wiring', 4], ['u_powercell', 1]], 0, 45),
        ('car_wreck', 46, 34, 'rc_yd_car', 'Dining Car', [['c_tin', 3], ['c_bitters', 2], ['t_lamp', 1]], 12, 0),
        ('car_wreck', 10, 34, 'rc_yd_van', "Guard's Van", [['w_revolver38', 1], ['a_38', 12]], 28, 50),
    ],
    'tm_level': [
        ('crate', 12, 10, 'tm_lv_crate', 'Powder Crate', [['j_powder', 5], ['w_frag', 2]], 0, 45),
        ('barrel_rust', 30, 9, 'tm_lv_barrel', 'Dry Barrel', [['t_lamp', 1], ['c_tin', 2], ['a_308', 6]], 0, 0),
    ],
    'tm_pit': [
        ('crate', 62, 27, 'tm_pt_crate', 'Winch Crate', [['t_repair', 1], ['j_fuel', 2]], 0, 35),
        ('crate', 55, 51, 'tm_pt_crate2', 'Blasting Crate', [['w_frag', 2], ['j_powder', 4]], 0, 55),
    ],
    'tm_trail': [
        ('debris', 16, 12, 'tm_tr_cairn', 'Cairn', [['c_kick', 1], ['a_308', 5], ['j_pelt', 2]], 40, 0),
    ],
}


def placed(m):
    """The map with its town's board (boards.py) and its finds: each on a prop that stands there already and has nothing else to it."""
    boarded(m)
    for kind, x, y, id_, name, items, tolls, lock in FINDS.get(m['id'], []):
        there = [p for p in m['props'] if (p['x'], p['y']) == (x, y)]
        assert len(there) == 1 and there[0]['kind'] == kind and 'id' not in there[0], f"{m['id']}: no plain {kind} at {x},{y} for {id_}"
        there[0]['id'] = id_
        box = {'name': name, 'items': items}
        if tolls: box['tolls'] = tolls
        if lock: box['lock'] = lock
        assert id_ not in m.setdefault('containers', {}), id_
        m['containers'][id_] = box
    return m
