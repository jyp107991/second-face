"""
Where each town's board stands, and the caravan's posts (docs/DESIGN.md §2e.7): the paid work of its people, read off whatever that town uses for one
(src/content/jobs/boards.ts says what it is and how it looks). One table, so that no town with work to give is left without a
way to read it: tests/jobs_boards.test.ts holds the two to each other. A generator writes its map through placed() (finds.py),
which adds the board and what it says.

map: (settlement, prop kind, x, y, name)
"""

BOARDS = {
    'shale': ('shale', 'sign', 29, 18, 'The board by the pump'),
    'drywells': ('drywells', 'sign', 26, 20, 'The wellhead papers'),
    'tollhouse': ('tollhouse', 'sign', 24, 26, 'The guild board'),
    'ninebridge': ('ninebridge', 'sign', 28, 22, 'The span board'),
    'openfield': ('openfield', 'sign', 28, 17, 'The kitchen board'),
    'sump': ('sump', 'sign', 19, 20, 'The bucket list'),
    'md_market': ('meridian', 'sign', 38, 28, 'The market boards'),
    'hs_skirts': ('skirts', 'sign', 2, 10, 'Papers on the lamp hooks'),
    'rc_fourways': ('fourways', 'sign', 32, 18, 'The timetable'),
    'rc_yard': ('yard_nine', 'wagon', 46, 15, 'The wagon side'),
    'rc_halt_w': ('west_halt', 'sign', 18, 12, 'The ticket window'),
    'rc_halt_e': ('east_halt', 'table', 21, 12, 'The bench'),
    'ds_stilts': ('hamlet_shore', 'sign', 39, 11, 'The net post'),
    'ds_rigs': ('rigs', 'sign', 47, 11, 'The muster panel'),
    'tm_pit': ('number_four', 'sign', 33, 36, 'The tally hut'),
    'nw_sawtown': ('sawtown', 'table', 42, 30, 'The stump'),
    'nw_dam': ('ashby', 'sign', 10, 17, 'The gauge house wall'),
    'nw_landing': ('low_landing', 'sign', 32, 12, 'The berth list'),
}


# Where the Tollmen's caravan loads (src/content/dialogue/caravan.ts): map: (stop, x, y)
CARAVAN = {
    'shale': ('shale', 57, 31),
    'tollhouse': ('tollhouse', 10, 34),
    'ninebridge': ('ninebridge', 18, 22),
    'md_precinct': ('meridian', 7, 32),
}


def boarded(m):
    """The map with its town's board, and the caravan's post where it calls: each on a tile with nothing on it."""
    def put(id_, kind, x, y, dialogue, name):
        assert not [p for p in m['props'] if (p['x'], p['y']) == (x, y)], f"{m['id']}: something stands at {x},{y}"
        m['props'].append({'kind': kind, 'x': x, 'y': y, 'id': id_})
        m.setdefault('talk', {})[id_] = {'dialogue': dialogue, 'name': name}

    if m['id'] in BOARDS:
        settlement, kind, x, y, name = BOARDS[m['id']]
        put('jobs_board', kind, x, y, 'd_jobs_' + settlement, name)
    if m['id'] in CARAVAN:
        stop, x, y = CARAVAN[m['id']]
        put('caravan_post', 'sign', x, y, 'd_caravan_' + stop, 'The caravan post')
    return m
