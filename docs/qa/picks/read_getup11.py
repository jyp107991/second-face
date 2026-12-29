"""Reads get-up pick 11 (docs/qa/picks/getup11.txt): python3 -I read_getup11.py <folder of part 1> <folder of part 2>"""
import sys, glob, json, csv, collections
rows, cells = [], []
for d in sys.argv[1:]:
    for f in glob.glob(d + '/**/getup11_[12].csv', recursive=True): rows += list(csv.DictReader(open(f)))
    for f in glob.glob(d + '/**/motion_gate_getup11_*.json', recursive=True):
        if f.endswith('_c1v.json'): continue
        cells += [c for c in json.load(open(f)) if isinstance(c, dict) and 'measure' in c]
people = {r['person'] for r in rows}
print(len(people), 'people,', len(rows), 'falls,', len(cells), 'cells')
if len(people) != 79 or len(rows) != 632: print('NOT ALL THERE: nothing is read'); sys.exit()
v = lambda r, k: float(r[k])
def p98(xs): xs = sorted(xs); return xs[min(len(xs) - 1, int(0.98 * len(xs)))]
for what in ('fall', 'rise'):
    cs = [c for c in cells if c['measure'] == 'C1' and c['state'].startswith(f'combat:{what}:')]
    bad = [(c['person'], c['state'].split(':')[2], round(c['p98'], 2), round(c['max'], 2)) for c in cs if not c['pass']]
    g = [b for b in bad if b[1] == 'guard']; o = [b for b in bad if b[1] != 'guard']
    print(f'1. {what}: {len(cs)} cells, fail from the guard {len(g)} (0 may), else {len(o)} (5 may)', 'HOLDS' if len(cs) == 632 and not g and len(o) <= 5 else 'FAILS', bad[:12])
lows = [min((v(r, k + '_low_cm'), k, r[k + '_low_at']) for k in ('down', 'lies', 'up')) for r in rows]
u = sum(l[0] < 1 for l in lows); print('2. a joint under 1 cm:', u, '(31 may); deepest', min(lows), 'HOLDS' if u <= 31 and min(lows)[0] >= -3 else 'FAILS', collections.Counter((l[1], l[2]) for l in lows if l[0] < 1).most_common(6))
d, w, m = p98([v(r, 'down_ms') for r in rows]), p98([v(r, 'up_ms') for r in rows]), max((v(r, k + '_ms'), r['person'], r['state'], k, r[k + '_ms_at']) for r in rows for k in ('down', 'lies', 'up'))
print(f'3. fastest: down 98th {d:.1f} (12 may), up 98th {w:.1f} (6 may), of all', m, 'HOLDS' if d <= 12 and w <= 6 and m[0] <= 18 else 'FAILS')
l = sum(v(r, 'shortest_limb') < 0.95 or v(r, 'longest_limb') > 1.05 for r in rows); print('4. a limb off its length by over 5 in 100:', l, '(31 may)', 'HOLDS' if l <= 31 else 'FAILS')
a, b = max(v(r, 'down_s') for r in rows), max(v(r, 'up_s') for r in rows); print(f'5. longest down {a} (2.5 may), up {b} (7 may)', 'HOLDS' if a <= 2.5 and b <= 7 else 'FAILS')
n = [(r['person'], r['state'], r['lies_s'], r['head_cm'], r['hips_after_cm']) for r in rows if v(r, 'lies_s') <= 0 or v(r, 'head_cm') > 45 or v(r, 'hips_after_cm') < 75]
print('6. not down, lying or up as asked:', len(n), n[:8], 'HOLDS' if not n else 'FAILS')
