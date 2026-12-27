"""read_rifle22.py <folder holding rifle22_1 .. rifle22_4>: rifle pick 22 against its rules (rifle22.txt). Prints; decides nothing else."""
import sys, json, glob, os, csv, collections
D = sys.argv[1]; ARMS = ['R', 'N', 'NT']; HARD = {'C1', 'WG1', 'WG2', 'F1', 'F2', 'F3w', 'F4', 'K1', 'Kb'}
got = {a: {} for a in ARMS}; groups = collections.Counter()
for f in glob.glob(os.path.join(D, 'rifle22_*', '**', 'motion_gate_rifle22_*.json'), recursive=True):
    b = os.path.basename(f)[:-5].split('_')
    if len(b) != 5 or b[4] not in got: continue
    for r in json.load(open(f)):
        if 'measure' in r: got[b[4]][(r['person'], r['state'], r['measure'])] = r
    groups[b[4]] += 1
if any(len({k[0] for k in v}) < 79 for v in got.values()): sys.exit('NOT ALL 79 PEOPLE READ: no result yet')
R = got['R']
print('groups read', dict(groups), 'cells', {a: len(v) for a, v in got.items()}, 'failing', {a: sum(not r['pass'] for r in v.values()) for a, v in got.items()})
name = lambda L: dict(collections.Counter(f"{k[2]} {k[1].replace('combat:', '')}" for k in L).most_common(20))
def against(a):
    T = got[a]; keys = [k for k in R if k in T]
    closed = [k for k in keys if not R[k]['pass'] and T[k]['pass']]; opened = [k for k in keys if R[k]['pass'] and not T[k]['pass']]
    print(f'\n{a} against R: cells in both {len(keys)}; closes {len(closed)} {name(closed)}; opens {len(opened)} {name(opened)}')
    for k in opened: print('  opened', k, {x: T[k].get(x) for x in ('p2', 'p98', 'max', 'mean', 'over')}, 'was', {x: R[k].get(x) for x in ('p2', 'p98', 'max')})
    return T, closed, [k for k in opened if k[2] in HARD], [k for k in opened if k[2] not in HARD]
say = lambda ok: 'holds' if ok else 'FAILS'
T, closed, hard, soft = against('N')
c1 = [k for k in R if k[2] == 'C1' and not R[k]['pass']]; done = [k for k in c1 if k in closed]
print(f'1. contacts: {len(done)} of {len(c1)} close, {len(hard)} of the hard measures open: {say(c1 and 2 * len(done) >= len(c1) and not hard)}')
for k in c1: print('   ', 'closed' if k in closed else 'stays ', k[0], k[1], 'p98', round(R[k]['p98'], 2), '->', round(T[k]['p98'], 2), 'max', round(R[k]['max'], 2), '->', round(T[k]['max'], 2))
print(f'2. others opened: {len(soft)}: {say(len(soft) <= 2)}')
out = {a: {} for a in ARMS}
for f in glob.glob(os.path.join(D, 'rifle22_*', '**', 'rifle22_*_out.csv'), recursive=True):
    for r in csv.DictReader(open(f)): out[r['arm']][r['person'].removeprefix('gate_')] = (float(r['standoff_cm']), float(r['seconds_growing']))
if len(out['N']) < 79: print('3. NOT ALL 79 GUNS READ')
else:
    v = sorted(((o, p) for p, (o, s) in out['N'].items()), reverse=True); at = [p for o, p in v if o >= 9.9]
    turned = [p for p, (o, _) in out['NT'].items() if o >= 9.9]
    print(f"3. at the stop: {len(at)} {at}, turned {len(turned)} {turned}: {say(not at and not turned)}; past the old one {sum(o > 5.001 for o, p in v)}: {[(p, round(o, 1)) for o, p in v if o > 5.001]}")
print('4. the pictures: by eye, before this')
T, closed, hard, soft = against('NT')
ready = [k for k in R if k[1] == 'combat:ready:rifle' and k[2] in ('FY1', 'FY2') and not R[k]['pass']]; done = sum(T[k]['pass'] for k in ready)
print(f"5. the ready's facing: {done} of {len(ready)} close: {say(ready and done >= 0.95 * len(ready))}")
print(f'6. contacts, grips, feet and knees opened: {len(hard)}: {say(not hard)}')
print(f'7. closes {len(closed)}, opens {len(soft)} of the others: {say(len(closed) >= 50 * len(soft))}')
