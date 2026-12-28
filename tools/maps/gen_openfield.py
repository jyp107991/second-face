#!/usr/bin/env python3
"""Generates src/content/maps/openfield.ts — Openfield, the Choir's farming commune on the Glass Flats
(DESIGN §13b: commune — fields, long halls, shrines, open-sky burial grounds; healers, communal law).

A dirt lane runs west→east through the middle. North of it: the fields in rows, the sky-shrine, the seed store and
the Elder's house round the well. South: two long timber halls (the common hall; the sick hall), the threshing
yard, the refugees' tents. East: the open-sky burial ground under a dead windpump.
    python3 tools/maps/gen_openfield.py
"""
import json, os, re
from finds import placed

ROOT = os.path.join(os.path.dirname(__file__), '..', '..')
W, H = 64, 56


def ts(obj):
    s = json.dumps(obj, indent=2)
    s = re.sub(r'"([A-Za-z_][A-Za-z0-9_]*)":', r'\1:', s)
    s = re.sub(r'"hex:(0x[0-9a-fA-F]+)"', r'\1', s)
    return s


g = [[','] * W for _ in range(H)]


def fill(x0, y0, x1, y1, ch):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            g[y][x] = ch


def building(x0, y0, x1, y1, wall, floor, doors):
    fill(x0, y0, x1, y1, wall)
    fill(x0 + 1, y0 + 1, x1 - 1, y1 - 1, floor)
    for (x, y) in doors:
        g[y][x] = floor


# rock rim with the lane cut through east and west
fill(0, 0, W - 1, 0, 'R'); fill(0, H - 1, W - 1, H - 1, 'R'); fill(0, 0, 0, H - 1, 'R'); fill(W - 1, 0, W - 1, H - 1, 'R')
fill(0, 26, 0, 29, 'l'); fill(W - 1, 26, W - 1, 29, 'l')
# the glass crust beyond the fields, north and south edges
fill(1, 1, W - 2, 1, 'g'); fill(1, H - 2, W - 2, H - 2, 'g')
fill(1, 2, 4, 12, 'g'); fill(59, 2, 62, 10, 'g'); fill(1, 44, 5, 54, 'g'); fill(58, 48, 62, 54, 'g')
# the lane
fill(1, 26, 62, 29, 'l')
# the fields: tilled rows north of the lane (blighted rows marked for the props)
fill(6, 3, 56, 13, 'd')
# the village green round the well
fill(26, 18, 38, 25, 'd')
fill(31, 21, 33, 23, 'c')
# the sky-shrine: a timber deck north of the green
fill(29, 14, 35, 17, 'w')
# the seed store (timber, door south) and the Elder's house (timber, door south)
building(17, 17, 24, 23, 'W', 'w', [(21, 23)])
building(40, 17, 47, 24, 'W', 'w', [(43, 24)])
# the son's hut, west
building(8, 19, 13, 24, 'W', 'w', [(11, 24)])
# the common hall and the sick hall, south of the lane
building(12, 32, 29, 40, 'W', 'w', [(20, 32), (20, 40)])
building(34, 32, 48, 38, 'W', 'w', [(41, 32)])
# the threshing yard and the refugees' camp
fill(14, 43, 28, 50, 'c')
fill(50, 38, 60, 48, 'd')
# the burial ground, east of the green
fill(49, 12, 60, 24, 'd')

rows = [''.join(r) for r in g]

# planted rows: a planter every other tile on the even rows; the blighted rows (4, 8, 12) are thin and dead
props = []
for y in (4, 6, 8, 10, 12):
    for x in range(7, 56, 2):
        if y in (4, 8, 12):
            if (x // 2) % 3 == 0: props.append({'kind': 'planter', 'x': x, 'y': y})
            elif (x // 2) % 3 == 1: props.append({'kind': 'debris', 'x': x, 'y': y})
        else:
            props.append({'kind': 'planter', 'x': x, 'y': y})
props += [
    # the well on its pad; the green: a wagon, a water barrel, a notice post
    {'kind': 'pump', 'x': 32, 'y': 22, 'id': 'of_well'}, {'kind': 'barrel', 'x': 34, 'y': 23}, {'kind': 'barrel', 'x': 30, 'y': 23}, {'kind': 'sign', 'x': 27, 'y': 20, 'rot': 1, 'id': 'of_board'},
    {'kind': 'wagon', 'x': 36, 'y': 19, 'rot': 0}, {'kind': 'crate', 'x': 28, 'y': 24}, {'kind': 'blanket', 'x': 35, 'y': 24},
    # the well post (the city's order is nailed to it on the Long Night) and the store's door board (the guild's notice over it)
    {'kind': 'sign', 'x': 33, 'y': 24, 'rot': 0, 'id': 'ln_order_post'}, {'kind': 'sign', 'x': 22, 'y': 24, 'rot': 0, 'id': 'ln_store_notice'},
    # the sky-shrine: the fire, benches, the sign of the open sky
    {'kind': 'campfire', 'x': 32, 'y': 15, 'id': 'of_sky_fire'}, {'kind': 'chair', 'x': 30, 'y': 16, 'rot': 1}, {'kind': 'chair', 'x': 34, 'y': 16, 'rot': 3}, {'kind': 'chair', 'x': 30, 'y': 14, 'rot': 1}, {'kind': 'chair', 'x': 34, 'y': 14, 'rot': 3},
    {'kind': 'sign', 'x': 32, 'y': 13, 'rot': 2, 'id': 'of_shrine_sign'},
    # the seed store: shelves, the seed crates, a table with the tally
    {'kind': 'shelf', 'x': 18, 'y': 18, 'rot': 0}, {'kind': 'shelf', 'x': 19, 'y': 18, 'rot': 0}, {'kind': 'shelf', 'x': 23, 'y': 19, 'rot': 3}, {'kind': 'shelf', 'x': 23, 'y': 20, 'rot': 3},
    {'kind': 'crate', 'x': 18, 'y': 21, 'id': 'of_seed_crate'}, {'kind': 'crate', 'x': 19, 'y': 21}, {'kind': 'crate', 'x': 18, 'y': 22, 'id': 'of_seed_crate_b'}, {'kind': 'table', 'x': 21, 'y': 19, 'id': 'of_tally'}, {'kind': 'locker', 'x': 23, 'y': 22, 'id': 'of_store_locker'},
    # the Elder's house: a bed, a table, the shelf of books, a stove
    {'kind': 'bed', 'x': 41, 'y': 18, 'rot': 1}, {'kind': 'table', 'x': 43, 'y': 20, 'id': 'of_mason_table'}, {'kind': 'chair', 'x': 43, 'y': 21, 'rot': 0}, {'kind': 'chair', 'x': 44, 'y': 20, 'rot': 3},
    {'kind': 'shelf', 'x': 46, 'y': 18, 'rot': 3}, {'kind': 'shelf', 'x': 46, 'y': 19, 'rot': 3}, {'kind': 'stove', 'x': 41, 'y': 23}, {'kind': 'locker', 'x': 46, 'y': 23, 'id': 'of_mason_locker'},
    # the son's hut: a cot, a bench, and under the bench what he keeps
    {'kind': 'cot', 'x': 9, 'y': 20, 'rot': 1}, {'kind': 'table', 'x': 12, 'y': 21, 'id': 'of_tobias_bench'}, {'kind': 'crate', 'x': 12, 'y': 22, 'id': 'of_tobias_crate'}, {'kind': 'barrel', 'x': 9, 'y': 23},
    # the common hall: long tables, benches, cots at the west end, the stove, the hatch to the cellar at the far west
    {'kind': 'table', 'x': 22, 'y': 35, 'id': 'of_hall_table'}, {'kind': 'table', 'x': 23, 'y': 35}, {'kind': 'table', 'x': 24, 'y': 35}, {'kind': 'table', 'x': 25, 'y': 35},
    {'kind': 'chair', 'x': 22, 'y': 34, 'rot': 2}, {'kind': 'chair', 'x': 24, 'y': 34, 'rot': 2}, {'kind': 'chair', 'x': 23, 'y': 36, 'rot': 0}, {'kind': 'chair', 'x': 25, 'y': 36, 'rot': 0},
    {'kind': 'cot', 'x': 14, 'y': 33, 'rot': 1}, {'kind': 'cot', 'x': 14, 'y': 36, 'rot': 1}, {'kind': 'cot', 'x': 17, 'y': 33, 'rot': 1}, {'kind': 'cot', 'x': 17, 'y': 36, 'rot': 1},
    {'kind': 'stove', 'x': 27, 'y': 33}, {'kind': 'barrel', 'x': 27, 'y': 38}, {'kind': 'shelf', 'x': 28, 'y': 36, 'rot': 3},
    {'kind': 'vault_door', 'x': 13, 'y': 39, 'rot': 0, 'id': 'of_cellar'},
    # the sick hall: cots, the healer's table, shelves
    {'kind': 'cot', 'x': 36, 'y': 34, 'rot': 1, 'id': 'of_cot_a'}, {'kind': 'cot', 'x': 36, 'y': 36, 'rot': 1, 'id': 'of_cot_b'}, {'kind': 'cot', 'x': 46, 'y': 34, 'rot': 3, 'id': 'of_cot_c'}, {'kind': 'cot', 'x': 46, 'y': 36, 'rot': 3},
    {'kind': 'table', 'x': 41, 'y': 35, 'id': 'of_healer_table'}, {'kind': 'shelf', 'x': 35, 'y': 33, 'rot': 1}, {'kind': 'shelf', 'x': 47, 'y': 33, 'rot': 3}, {'kind': 'stove', 'x': 47, 'y': 37}, {'kind': 'barrel', 'x': 35, 'y': 37},
    # the threshing yard: a wagon, barrels, a horse line, a tank
    {'kind': 'wagon', 'x': 17, 'y': 46, 'rot': 1}, {'kind': 'horse', 'x': 24, 'y': 45, 'rot': 0}, {'kind': 'horse', 'x': 26, 'y': 45, 'rot': 0}, {'kind': 'barrel', 'x': 15, 'y': 44}, {'kind': 'barrel', 'x': 15, 'y': 45},
    {'kind': 'crate', 'x': 27, 'y': 49}, {'kind': 'crate', 'x': 26, 'y': 49, 'id': 'of_yard_crate'}, {'kind': 'tank', 'x': 20, 'y': 49}, {'kind': 'fence_post', 'x': 22, 'y': 44}, {'kind': 'fence_post', 'x': 28, 'y': 44},
    # the refugees' camp: tents, a fire, a blanket
    {'kind': 'tent', 'x': 52, 'y': 40, 'rot': 1}, {'kind': 'tent', 'x': 52, 'y': 45, 'rot': 1}, {'kind': 'tent', 'x': 58, 'y': 42, 'rot': 3}, {'kind': 'campfire', 'x': 55, 'y': 43, 'id': 'of_camp_fire'},
    {'kind': 'blanket', 'x': 56, 'y': 46}, {'kind': 'crate', 'x': 59, 'y': 46, 'id': 'of_camp_crate'}, {'kind': 'barrel', 'x': 50, 'y': 47},
    # the burial ground: cairns in rows, a dead tree, the fresh grave, the dead windpump above it
    {'kind': 'rock_small', 'x': 50, 'y': 14}, {'kind': 'rock_small', 'x': 52, 'y': 14}, {'kind': 'rock_small', 'x': 54, 'y': 14}, {'kind': 'rock_small', 'x': 56, 'y': 14}, {'kind': 'rock_small', 'x': 58, 'y': 14},
    {'kind': 'rock_small', 'x': 50, 'y': 17}, {'kind': 'rock_small', 'x': 52, 'y': 17}, {'kind': 'rock_small', 'x': 54, 'y': 17}, {'kind': 'rock_small', 'x': 56, 'y': 17}, {'kind': 'rock_small', 'x': 58, 'y': 17},
    {'kind': 'rock_small', 'x': 50, 'y': 20}, {'kind': 'rock_small', 'x': 52, 'y': 20}, {'kind': 'rock_small', 'x': 54, 'y': 20}, {'kind': 'rock_small', 'x': 58, 'y': 20},
    {'kind': 'debris', 'x': 56, 'y': 20, 'id': 'of_fresh_grave'}, {'kind': 'dead_tree', 'x': 60, 'y': 13}, {'kind': 'sign', 'x': 49, 'y': 23, 'rot': 1, 'id': 'of_burial_sign'},
    {'kind': 'windpump', 'x': 59, 'y': 4, 'id': 'of_windpump'},
    # the lane: a sign at each end, a lamp post by the green
    {'kind': 'sign', 'x': 3, 'y': 25, 'rot': 1}, {'kind': 'sign', 'x': 60, 'y': 30, 'rot': 3}, {'kind': 'lamp_post', 'x': 30, 'y': 25}, {'kind': 'lamp_post', 'x': 20, 'y': 30}, {'kind': 'lamp_post', 'x': 41, 'y': 30},
    {'kind': 'dead_tree', 'x': 5, 'y': 16}, {'kind': 'cactus', 'x': 2, 'y': 40}, {'kind': 'rock', 'x': 61, 'y': 50}, {'kind': 'rock_small', 'x': 3, 'y': 6},
]

# the Long Night (B5d): from the call to its dawn the envoys are here and the usual day is not; after it, Openfield is what
# the night left (dialogue/ln_longnight.ts; story/B5d_NOTES_SECRET.md)
LN_ON = {'all': [{'flag': 'ln_called'}, {'not': {'flag': 'ln_done'}}]}
OF_IS = lambda *v: {'any': [{'flag': 'ln_openfield', 'eq': x} for x in v]}
# after an eviction that took the Choir's people away (relocated on schedule, or removed as property), their houses are empty
CHOIR_STAYS = {'not': {'any': [{'flag': 'ln_people', 'eq': 'removed'}, {'flag': 'ln_people', 'eq': 'relocated'}]}}
MASON_HERE = {'all': [{'not': LN_ON}, {'not': {'any': [{'flag': 'ks_mason', 'eq': 'dead'}, {'flag': 'ks_mason', 'eq': 'exiled'}]}}, {'not': OF_IS('evicted', 'guild')}]}
# as gen_knock.py's UNWRITTEN_HERE: down at Knock's apron with the lamp and the oil, those nights
UNWRITTEN_AT_KNOCK = {'any': [{'all': [{'flag': 'a3_open'}, {'hour': {'from': 21, 'to': 4}}, {'any': [{'not': {'flag': 'a3_unwritten'}}, {'all': [{'flag': 'a3_unwritten', 'eq': 'burning'}, {'not': {'event': 'a3_burning'}}]}]},
                                      {'not': {'any': [{'flag': 'a3_c9', 'eq': 'opened'}, {'flag': 'a3_c9', 'eq': 'relocated'}]}}]},
                              {'all': [{'flag': 'a3_uw_fight'}, {'not': {'flag': 'a3_unwritten'}}]}]}
PETRA_HERE = {'all': [{'not': LN_ON}, {'not': {'flag': 'ln_petra_taken'}}, {'not': OF_IS('evicted', 'guild')}, {'not': {'dead': 'npc_of_02'}}, {'not': {'flag': 'a3_unwritten', 'eq': 'with_you'}}, {'not': UNWRITTEN_AT_KNOCK}]}  # B6g: not once killed at Knock; B6l: gone east to the Spire once turned
CAR_CARRICK = {'all': [{'flag': 'rc_line', 'eq': 'guild'}, {'not': {'flag': 'rc_pilot'}}, {'not': {'flag': 'rc_box_nospare'}}]}
LN_ARRIVE = {'all': [{'flag': 'ln_called'}, {'not': {'flag': 'ln_calla_taken'}}, {'not': {'flag': 'ln_done'}}]}
CAME = lambda f: {'all': [LN_ON, {'flag': f}]}
# the night goes on after a fight at midnight once the other side's three are down (the trigger must not reopen the night mid-fight)
OUT3 = lambda a, b, c: {'all': [{'out': a}, {'out': b}, {'out': c}]}
LN_FIGHT_OVER = {'any': [{'not': {'flag': 'ln_midnight_fought'}}, {'all': [{'flag': 'ln_riders_fight'}, OUT3('npc_ln_r1', 'npc_ln_r2', 'npc_ln_r3')]}, {'all': [{'flag': 'ln_wardens_fight'}, OUT3('npc_ln_w1', 'npc_ln_w2', 'npc_ln_w3')]}]}
LN_ARRIVE_TEXT = 'Openfield, on the eve of its Long Night. On the lane east, the guild\'s wagons drawn up in a line with their beds empty, riders on bikes, and in the lee of them a folding chair with an old woman on it under a rug. At the west end, a line of wardens in the Precinct\'s grey, very straight, and a captain by the well, where a paper with the city\'s seal is nailed to the post. And on the green, as you come, the wardens reading the first name off the paper aloud, CALLA, SISTER, OF SHALE, and two of them walking a woman in a grey scarf out of the shrine with her bag still on her shoulder, toward a cart on the west track. She sees you and shakes her head, once: don\'t. The Choir is sitting down in front of the seed store, the old ones in front.'
LN_ARRIVE_FX = [{'set': 'ln_calla_taken'}, {'set': 'ln_at_openfield'}, {'quest': 'q_a2_longnight', 'start': True}, {'quest': 'q_ln_calla', 'start': True}, {'learn': 'ln_calla_west'},
                {'decision': {'id': 'ln_calla_taken_first', 'text': 'At Openfield, on the eve of its Long Night, the city\'s wardens read Sister Calla\'s name off their order first and took her west to the Line.'}}]

openfield = {
    'id': 'openfield', 'name': 'Openfield', 'seed': 37, 'settlement': 'openfield',
    'layout': rows,
    'legend': {
        ',': {'floor': 'dirt'}, 'd': {'floor': 'dirt'}, 'l': {'floor': 'dirt'}, 'g': {'floor': 'rubble'}, 'c': {'floor': 'concrete'}, 'w': {'floor': 'wood'},
        'R': {'wall': 'rock', 'floor': 'rubble', 'wallHeight': 2.4},
        'W': {'wall': 'wood', 'floor': 'wood', 'wallHeight': 2.6},
    },
    'props': props,
    # the guild's wagons drawn up on the lane east, while the guild is there (V205)
    'stands': [{'id': 'of_wagon_' + k, 'x': x, 'y': 30.3, 'rot': 0, 'if': {'any': [LN_ON, OF_IS('guild')]}} for k, x in (('a', 49.6), ('b', 53.2), ('c', 56.8))],
    'lights': [
        {'x': 30, 'y': 25, 'height': 3.0, 'color': 'hex:0xffe0b0', 'intensity': 2.2, 'range': 9}, {'x': 20, 'y': 30, 'height': 3.0, 'color': 'hex:0xffe0b0', 'intensity': 2.2, 'range': 9}, {'x': 41, 'y': 30, 'height': 3.0, 'color': 'hex:0xffe0b0', 'intensity': 2.2, 'range': 9},
        {'x': 32, 'y': 15, 'height': 0.7, 'color': 'hex:0xffa050', 'intensity': 2.6, 'range': 8, 'flicker': 0.3}, {'x': 55, 'y': 43, 'height': 0.6, 'color': 'hex:0xff9a40', 'intensity': 2.0, 'range': 6, 'flicker': 0.35},
        {'x': 21, 'y': 36, 'height': 2.3, 'color': 'hex:0xffd8a0', 'intensity': 1.8, 'range': 8, 'flicker': 0.1}, {'x': 41, 'y': 35, 'height': 2.3, 'color': 'hex:0xffd8a0', 'intensity': 1.8, 'range': 7, 'flicker': 0.1},
        {'x': 43, 'y': 20, 'height': 2.2, 'color': 'hex:0xffd8a0', 'intensity': 1.6, 'range': 6}, {'x': 21, 'y': 20, 'height': 2.2, 'color': 'hex:0xffd8a0', 'intensity': 1.4, 'range': 5},
        {'x': 10, 'y': 22, 'height': 2.0, 'color': 'hex:0xffc890', 'intensity': 1.2, 'range': 4, 'flicker': 0.2},
    ],
    'spawns': [
        {'id': 'start', 'x': 2, 'y': 27, 'facing': 1}, {'id': 'from_ninebridge', 'x': 2, 'y': 28, 'facing': 1},
        {'id': 'from_meridian', 'x': 61, 'y': 27, 'facing': 3}, {'id': 'from_halt_w', 'x': 61, 'y': 28, 'facing': 3},
        {'id': 'green', 'x': 32, 'y': 25, 'facing': 0},
    ],
    'exits': [
        {'x': 0, 'y': 26, 'w': 1, 'h': 4, 'to': {'worldMap': True}, 'label': 'The track to Ninebridge'},
        {'x': 63, 'y': 26, 'w': 1, 'h': 4, 'to': {'worldMap': True}, 'label': 'The track on, to the city'},
    ],
    'talk': {
        'of_well': {'dialogue': 'd_of_well', 'name': 'The well'},
        'of_board': {'dialogue': 'd_of_board', 'name': 'The notice post'},
        'of_shrine_sign': {'dialogue': 'd_of_shrine', 'name': 'The sign of the open sky'},
        'of_tally': {'dialogue': 'd_of_tally', 'name': 'The seed tally'},
        'of_cellar': {'dialogue': 'd_of_cellar', 'name': 'The hatch'},
        'of_fresh_grave': {'dialogue': 'd_of_grave', 'name': 'A fresh grave'},
        'of_burial_sign': {'dialogue': 'd_of_burial', 'name': 'The burial ground'},
        'of_tobias_bench': {'dialogue': 'd_of_bench', 'name': 'The bench'},
        'of_windpump': {'dialogue': 'd_of_windpump', 'name': 'The dead windpump'},
        'ln_order_post': {'dialogue': 'd_ln_order', 'name': 'The well post'},
        'ln_store_notice': {'dialogue': 'd_ln_notice', 'name': 'The store door'},
        'of_hall_table': {'dialogue': 'd_ln_table', 'name': 'The long table'},
    },
    'containers': {
        'of_seed_crate': {'name': 'Seed Crate', 'items': [['c_fruit', 2]], 'lock': 30},
        'of_seed_crate_b': {'name': 'Seed Crate (short)', 'items': [['c_algae', 1]], 'lock': 30},
        'of_store_locker': {'name': 'Store Locker', 'items': [['t_repair', 1], ['j_cloth', 2]], 'lock': 25},
        'of_mason_locker': {'name': 'The Elder\'s Locker', 'items': [['k_mason_letter', 1], ['c_bitters', 1]], 'lock': 45},
        'of_tobias_crate': {'name': 'Tobias\'s Crate', 'items': [['k_tobias_sheet', 1], ['j_powder', 1], ['c_iodine', 1]], 'lock': 35},
        'of_yard_crate': {'name': 'Yard Crate', 'items': [['j_hide', 2], ['c_jerky', 2]], 'lock': 15},
        'of_camp_crate': {'name': 'Camp Crate', 'items': [['c_dirtywater', 2], ['j_cloth', 1]]},
    },
    'spots': {
        'well': {'x': 32, 'y': 24}, 'well_n': {'x': 32, 'y': 20}, 'green_pair_a': {'x': 29, 'y': 19}, 'green_pair_b': {'x': 30, 'y': 19}, 'green_sit': {'x': 35, 'y': 25},
        'shrine': {'x': 32, 'y': 16}, 'shrine_w': {'x': 31, 'y': 16}, 'shrine_e': {'x': 33, 'y': 16}, 'shrine_sit': {'x': 31, 'y': 14},
        'field_a_work': {'x': 10, 'y': 5}, 'field_b_work': {'x': 22, 'y': 7}, 'field_c_work': {'x': 38, 'y': 9}, 'field_d_work': {'x': 50, 'y': 11}, 'field_e_work': {'x': 30, 'y': 5}, 'field_lean': {'x': 16, 'y': 11},
        'store': {'x': 21, 'y': 20}, 'store_door': {'x': 21, 'y': 24},
        'mason_table': {'x': 42, 'y': 20}, 'mason_bed': {'x': 42, 'y': 18}, 'mason_door': {'x': 43, 'y': 25},
        'tobias_hut': {'x': 10, 'y': 22}, 'tobias_cot': {'x': 10, 'y': 20}, 'tobias_field': {'x': 10, 'y': 9},
        'hall_table': {'x': 23, 'y': 37}, 'hall_cot_a': {'x': 15, 'y': 33}, 'hall_cot_b': {'x': 15, 'y': 36}, 'hall_cot_c': {'x': 18, 'y': 33}, 'hall_cot_d': {'x': 18, 'y': 36}, 'hall_stove': {'x': 26, 'y': 33}, 'hall_door': {'x': 20, 'y': 31},
        'hatch': {'x': 14, 'y': 38},
        'sick_table': {'x': 41, 'y': 36}, 'sick_cot_a_sit': {'x': 37, 'y': 34}, 'sick_cot_b_sit': {'x': 37, 'y': 36}, 'sick_cot_c_sit': {'x': 45, 'y': 34}, 'sick_door': {'x': 41, 'y': 31},
        'yard': {'x': 21, 'y': 46}, 'yard_work': {'x': 18, 'y': 48}, 'yard_lean': {'x': 23, 'y': 48},
        'camp_fire': {'x': 54, 'y': 44}, 'camp_tent_a': {'x': 53, 'y': 41}, 'camp_tent_b': {'x': 53, 'y': 46}, 'camp_tent_c': {'x': 57, 'y': 43}, 'camp_sit': {'x': 56, 'y': 44},
        'grave': {'x': 56, 'y': 21}, 'grave_dig': {'x': 55, 'y': 21}, 'burial_walk': {'x': 52, 'y': 22}, 'burial_sit': {'x': 51, 'y': 16},
        'lane_w': {'x': 8, 'y': 27}, 'lane_e': {'x': 56, 'y': 28},
    },
    'npcs': [
        {'def': 'npc_of_01', 'x': 42, 'y': 21, 'facing': 0, 'if': MASON_HERE},
        {'def': 'npc_of_02', 'x': 32, 'y': 17, 'facing': 2, 'if': PETRA_HERE},
        {'def': 'npc_of_03', 'x': 55, 'y': 21, 'facing': 1, 'if': {'any': [{'not': {'flag': 'ash_joined'}}, {'all': [{'any': [{'flag': 'ash_left'}, {'flag': 'ash_gone'}]}, {'not': {'inParty': 'npc_of_03'}}]}]}},
        {'def': 'npc_of_04', 'x': 10, 'y': 9, 'facing': 2, 'if': {'all': [CHOIR_STAYS, {'not': {'flag': 'of_tobias_gone'}}]}},   # (his father walked him to the track, or his sister took him in)
        {'def': 'npc_of_05', 'x': 41, 'y': 36, 'facing': 0, 'if': CHOIR_STAYS},
        {'def': 'npc_of_06', 'x': 21, 'y': 20, 'facing': 2, 'if': CHOIR_STAYS},
        {'def': 'npc_of_07', 'x': 22, 'y': 7, 'facing': 2, 'if': CHOIR_STAYS},
        {'def': 'npc_of_08', 'x': 18, 'y': 48, 'facing': 0},
        {'def': 'npc_of_09', 'x': 37, 'y': 34, 'facing': 1, 'if': CHOIR_STAYS},
        {'def': 'npc_of_10', 'x': 45, 'y': 34, 'facing': 3, 'if': CHOIR_STAYS},
        {'def': 'npc_of_11', 'x': 56, 'y': 28, 'facing': 3, 'if': {'not': {'flag': 'of_corso_gone'}}},
        # the orchard's two thieves, if they went to the Choir (q_orchard), live in the tents now
        {'def': 'npc_or_04', 'id': 'of_kip', 'x': 54, 'y': 44, 'facing': 0, 'schedule': [{'from': 7, 'to': 18, 'spot': 'field_d_work', 'activity': 'work'}, {'from': 18, 'to': 22, 'spot': 'camp_sit', 'activity': 'idle'}, {'from': 22, 'to': 7, 'spot': 'camp_tent_a', 'activity': 'sleep'}], 'dialogue': 'd_of_kip', 'if': {'flag': 'or_thieves_choir'}},
        # the Long Night (B5d): the Elder at the store's door, his daughter at the shrine, the guild and the Concern on the lane, the
        # city at the well and the west end, and whoever came for the player's side
        {'def': 'npc_of_01', 'id': 'ln_mason', 'x': 22, 'y': 25, 'facing': 2, 'schedule': [], 'dialogue': 'd_ln_mason', 'if': LN_ON},
        {'def': 'npc_of_02', 'id': 'ln_petra', 'x': 31, 'y': 16, 'facing': 2, 'schedule': [], 'dialogue': 'd_ln_petra', 'if': {'all': [LN_ON, {'not': {'flag': 'ln_petra_taken'}}]}},
        {'def': 'npc_nb_01', 'id': 'ln_sarr', 'x': 53, 'y': 27, 'facing': 3, 'schedule': [], 'dialogue': 'd_ln_sarr', 'if': {'all': [LN_ON, {'not': {'flag': 'ln_sarr', 'eq': 'dead'}}]}},
        {'def': 'npc_dk_05', 'id': 'ln_roux', 'x': 53, 'y': 29, 'facing': 3, 'schedule': [], 'dialogue': 'd_ln_roux', 'if': LN_ON},
        {'def': 'npc_ln_r1', 'x': 57, 'y': 26, 'facing': 3, 'if': {'any': [LN_ON, OF_IS('guild')]}},
        {'def': 'npc_ln_r2', 'x': 57, 'y': 28, 'facing': 3, 'if': {'any': [LN_ON, OF_IS('guild')]}},
        {'def': 'npc_ln_r3', 'x': 58, 'y': 27, 'facing': 3, 'if': LN_ON},
        {'def': 'npc_md_01', 'id': 'ln_lowe', 'x': 31, 'y': 25, 'facing': 1, 'schedule': [], 'dialogue': 'd_ln_lowe', 'if': LN_ON},
        {'def': 'npc_ln_w1', 'x': 8, 'y': 26, 'facing': 1, 'if': {'any': [LN_ON, OF_IS('evicted')]}},
        {'def': 'npc_ln_w2', 'x': 8, 'y': 28, 'facing': 1, 'if': {'any': [LN_ON, OF_IS('evicted')]}},
        {'def': 'npc_ln_w3', 'x': 9, 'y': 27, 'facing': 1, 'if': LN_ON},
        {'def': 'npc_rc_02', 'id': 'ln_chela', 'x': 16, 'y': 28, 'facing': 1, 'schedule': [], 'dialogue': 'd_ln_chela', 'if': {'all': [CAME('ln_came_halts'), {'not': {'flag': 'rc_kettle_fight'}},
         {'not': {'all': [{'flag': 'rc_kettle_run'}, {'not': {'flag': 'rc_bandits'}}]}}, *[{'not': {'flag': 'rc_chela', 'eq': v}} for v in ('off', 'stocks')]]}},
        {'def': 'npc_rc_11', 'id': 'ln_yaw', 'x': 19, 'y': 24, 'facing': 2, 'schedule': [], 'dialogue': 'd_ln_yaw', 'if': CAME('ln_came_twelve')},
        {'def': 'npc_tm_02', 'id': 'ln_desmond', 'x': 24, 'y': 28, 'facing': 0, 'schedule': [], 'dialogue': 'd_ln_desmond', 'if': CAME('ln_came_four')},
        {'def': 'npc_hs_02', 'id': 'ln_maren', 'x': 26, 'y': 27, 'facing': 0, 'schedule': [], 'dialogue': 'd_ln_maren', 'if': CAME('ln_came_shift')},
        {'def': 'npc_hs_03', 'id': 'ln_rafe', 'x': 12, 'y': 30, 'facing': 1, 'schedule': [], 'dialogue': 'd_ln_rafe', 'if': CAME('ln_came_shift_armed')},
        {'def': 'npc_rd_02', 'id': 'ln_vasha', 'x': 59, 'y': 28, 'facing': 3, 'schedule': [], 'dialogue': 'd_ln_vasha', 'if': {'all': [LN_ON, {'any': [{'flag': 'ln_came_vasha'}, {'flag': 'ln_against_vasha'}]}, {'not': {'flag': 'rustdogs_hostile'}}]}},
        {'def': 'npc_sh_05', 'id': 'ln_calla_of', 'x': 33, 'y': 16, 'facing': 2, 'schedule': [], 'dialogue': 'd_ln_calla', 'if': {'all': [LN_ON, {'flag': 'ln_calla', 'eq': 'freed'}, {'not': OF_IS('evicted', 'guild')}]}},
        {'def': 'npc_sh_05', 'id': 'npc_sh_05_of', 'x': 33, 'y': 16, 'facing': 2, 'schedule': [{'from': 22, 'to': 5, 'spot': 'hall_door', 'activity': 'sleep'}], 'dialogue': 'd_ln_calla', 'if': {'all': [{'not': LN_ON}, {'flag': 'ln_calla', 'eq': 'freed'}, {'not': OF_IS('evicted', 'guild')}]}},
        {'def': 'npc_or_05', 'id': 'of_mote', 'x': 56, 'y': 45, 'facing': 0, 'schedule': [{'from': 7, 'to': 18, 'spot': 'field_d_work', 'activity': 'work'}, {'from': 18, 'to': 22, 'spot': 'camp_fire', 'activity': 'idle'}, {'from': 22, 'to': 7, 'spot': 'camp_tent_b', 'activity': 'sleep'}], 'dialogue': 'd_of_mote', 'if': {'flag': 'or_thieves_choir'}},
    ],
    'triggers': [
        {'id': 'arrive_w', 'x': 1, 'y': 24, 'w': 6, 'h': 8, 'text': 'Openfield. Rows and rows of green in the glass, which is a thing you have seen once before in your life, on a smaller scale, north of Shale; two long timber halls; a well with a wheel on it; and people in grey scarves bending to the soil who straighten as you come, and look at the sky, and go back to it.', 'effects': [{'learn': 'seen_openfield'}, {'learn': 'loc_openfield'}]},
        {'id': 'arrive_e', 'x': 57, 'y': 24, 'w': 6, 'h': 8, 'text': 'Openfield, from the city side: a burial ground of cairns under a dead windpump, and past it the green rows the Choir has coaxed out of the glass.', 'effects': [{'learn': 'seen_openfield'}, {'learn': 'loc_openfield'}]},
        {'id': 'fields', 'x': 6, 'y': 3, 'w': 51, 'h': 11, 'text': 'The fields. Every third row is grey: leaves curled and spotted, stalks gone soft at the root, the smell of something sweet going wrong. The rows between are green and do not know yet.', 'effects': [{'learn': 'seen_blight'}]},
        {'id': 'burial', 'x': 49, 'y': 12, 'w': 12, 'h': 13, 'text': 'The burial ground: cairns in rows under the open sky, no names on them, a dead windpump turning for nobody. One grave is new.', 'effects': [{'learn': 'seen_burial_ground'}]},
        {'id': 'ln_arrive', 'x': 1, 'y': 18, 'w': 62, 'h': 14, 'if': {'all': [LN_ARRIVE, {'not': CAR_CARRICK}]}, 'text': LN_ARRIVE_TEXT, 'effects': [{'set': 'ln_car', 'value': 'west_halt'}] + LN_ARRIVE_FX},
        {'id': 'ln_arrive_through', 'x': 1, 'y': 18, 'w': 62, 'h': 14, 'if': {'all': [LN_ARRIVE, CAR_CARRICK]}, 'text': LN_ARRIVE_TEXT, 'effects': [{'set': 'ln_car', 'value': 'carrick'}] + LN_ARRIVE_FX},
        {'id': 'ln_back', 'x': 1, 'y': 18, 'w': 62, 'h': 14, 'once': False, 'if': {'all': [{'flag': 'ln_called'}, {'flag': 'ln_calla_taken'}, {'not': {'flag': 'ln_at_openfield'}}]}, 'effects': [{'set': 'ln_at_openfield'}]},
        {'id': 'ln_night', 'x': 1, 'y': 1, 'w': 62, 'h': 54, 'once': False, 'if': {'all': [{'flag': 'ln_mustered'}, {'not': {'flag': 'ln_done'}}, {'hour': {'from': 21, 'to': 5}}, LN_FIGHT_OVER]}, 'effects': [{'event': 'dialogue', 'data': {'tree': 'd_ln_night', 'name': 'The Long Night'}}]},
        {'id': 'ln_after_stands', 'x': 1, 'y': 18, 'w': 62, 'h': 14, 'if': {'all': [{'flag': 'ln_done'}, OF_IS('stands')]}, 'text': 'Openfield after its Long Night: the rows green, the store\'s door with the Choir\'s tally board back on it, the order still nailed to the well where nobody has bothered to take it down, and children playing a game on the green in which half of them sit and the other half ride round them.'},
        {'id': 'ln_after_scorched', 'x': 1, 'y': 18, 'w': 62, 'h': 14, 'if': {'all': [{'flag': 'ln_done'}, OF_IS('scorched')]}, 'text': 'Openfield after its Long Night: half its rows black to the root where they were burned, the other half green, the halls standing, and people on their knees in the ash already, turning it in.'},
        {'id': 'ln_after_guild', 'x': 1, 'y': 18, 'w': 62, 'h': 14, 'if': {'all': [{'flag': 'ln_done'}, OF_IS('guild')]}, 'text': 'Openfield after its Long Night: the guild\'s half-moon on the store, the Concern\'s stencil on every crate in the yard, guild riders on the lane, and the young ones working the rows in new grey with a number on the back.'},
        {'id': 'ln_after_evicted', 'x': 1, 'y': 18, 'w': 62, 'h': 14, 'if': {'all': [{'flag': 'ln_done'}, OF_IS('evicted')]}, 'text': 'Openfield after its Long Night: empty. The store under the city\'s seal, the halls shut, the green trodden flat by carts, two wardens at the west end keeping a holding that has nobody on it to keep.'},
        {'id': 'ln_after_burned', 'x': 1, 'y': 18, 'w': 62, 'h': 14, 'if': {'all': [{'flag': 'ln_done'}, OF_IS('burned')]}, 'text': 'Openfield after its Long Night: the store and the long hall burned to their footings, the rows black, the well standing in the middle of it with the city\'s order still on its post, exactly right.'},
        {'id': 'hatch', 'x': 13, 'y': 38, 'w': 2, 'h': 1, 'once': False, 'if': {'not': {'flag': 'of_cellar_open'}}, 'effects': [{'event': 'dialogue', 'data': {'tree': 'd_of_cellar', 'name': 'The hatch'}}]},
    ],
    'extras': [
        {'count': 4, 'roles': ['pilgrim', 'settler', 'labourer'], 'faction': 'choir', 'area': {'x': 6, 'y': 3, 'w': 51, 'h': 11}, 'spots': ['field_a_work', 'field_b_work', 'field_c_work', 'field_e_work', 'field_lean'], 'hours': {'from': 6, 'to': 19}, 'barks': ["Mind your feet. There's glass.", 'More for the bucket.', "Sing or don't. The beans don't mind.", "Who's got the good hoe?", "It'll be cooler in an hour."]},
        {'count': 2, 'roles': ['pilgrim', 'settler'], 'faction': 'choir', 'ages': [6, 14], 'area': {'x': 26, 'y': 18, 'w': 13, 'h': 8}, 'spots': ['green_pair_a', 'green_pair_b', 'green_sit', 'shrine_sit'], 'hours': {'from': 7, 'to': 20}, 'barks': ['I can see the planks from here!', "You're standing on a bean.", 'I counted nine lizards.', "It's my go with the bucket!"], 'own': [{'k': 0, 'male': True}, {'k': 1, 'male': True}]},
        {'count': 2, 'roles': ['pilgrim', 'drifter'], 'life': 'hard', 'area': {'x': 50, 'y': 38, 'w': 11, 'h': 11}, 'spots': ['camp_sit', 'camp_fire'], 'barks': ['They fed us first. First!', 'Is that bread?', 'I could sleep standing up.', "Take your boots off. Nobody'll take them."]},
    ],
    'ambience': {'indoor': False, 'fogColor': 'hex:0xc2c4a6', 'fogDensity': 0.012, 'dust': 0.15, 'grade': 0.4, 'mood': 'peaceful', 'sound': 'birds'},
}

HEADER = "import type { MapDef } from '../../engine/data/types';\n\n// Generated by tools/maps/gen_openfield.py — edit the generator, then re-run it.\n"
with open(os.path.join(ROOT, 'src', 'content', 'maps', 'openfield.ts'), 'w') as f:
    f.write(f"{HEADER}export const openfield: MapDef = {ts(placed(openfield))};\n")
print('openfield', W, 'x', H)
