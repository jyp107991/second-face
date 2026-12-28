# feet pick 27's reader: python3 read_feet27.py <folder with the runs' files> ...   (rules: feet27.txt)
import csv, glob, json, os, sys
arms = ('A', 'S', 'SH'); T = {a: {} for a in arms}; H = {a: {} for a in arms}; parts = {a: set() for a in arms}
for f in sys.argv[1:]:
    for p in glob.glob(os.path.join(f, '**', 'motion_gate_feet27_*_*.json'), recursive=True):
        k, arm = os.path.basename(p)[:-5].split('_')[-2:]
        if arm not in T: continue
        parts[arm].add(k); d = json.load(open(p)); d = d if isinstance(d, list) else d.get('rows', [])
        for r in d:
            if isinstance(r, dict) and 'measure' in r: T[arm][(r['person'], r['state'], r['measure'])] = r
    for p in glob.glob(os.path.join(f, '**', 'feet27_*_hips.csv'), recursive=True):
        arm = os.path.basename(p).split('_')[2]
        for r in csv.DictReader(open(p)): H[arm][(r['person'], r['state'])] = r
print('parts:', {a: ''.join(sorted(parts[a])) for a in arms}, 'people:', {a: len({k[0] for k in T[a]}) for a in arms}, 'cells:', {a: len(T[a]) for a in arms})
bad = {a: {k for k, r in T[a].items() if not r.get('pass')} for a in arms}
two = [k for k in T['A'] if k[0].replace('gate_', '') in ('Male_Adult_10', 'Sports_Male_04') and k[2] == 'F4' and k[1] == 'combat:cover:unarmed']
print('the two cells in A:', [(k[0], round(float(T['A'][k]['mean']), 2), bool(T['A'][k].get('pass'))) for k in two])
def mean(x): return sum(x) / len(x) if x else float('nan')
for a in arms[1:]:
    if not T[a]: continue
    both = set(T['A']) & set(T[a]); opened = sorted(k for k in both if k in bad[a] and k not in bad['A']); closed = sorted(k for k in both if k in bad['A'] and k not in bad[a])
    print(f'\n== {a}: read in both {len(both)}, failing {len(bad["A"] & both)} -> {len(bad[a] & both)}, closed {len(closed)}, opened {len(opened)}')
    for k in closed: print('   closes', *k, T['A'][k].get('why', '')[:80])
    for k in opened: print('   OPENS ', *k, T[a][k].get('why', '')[:110])
    r1 = len(two) == 2 and all(k in bad['A'] and k in both and k not in bad[a] for k in two) and not any(k[2] == 'F4' for k in opened)
    others = [k for k in opened if k[2] != 'F4']
    r2 = len(others) <= 1 and not any(k[2].startswith('WG') for k in opened) and len(bad[a] & both) < len(bad['A'] & both)
    f4 = [k for k in both if k[2] == 'F4' and T['A'][k].get('mean') is not None]; m4 = mean([float(T[a][k]['mean']) for k in f4]) - mean([float(T['A'][k]['mean']) for k in f4])
    f1 = [k for k in both if k[2] == 'F1']; lo = mean([float(T[a][k]['p2']) - float(T['A'][k]['p2']) for k in f1]); hi = mean([float(T[a][k]['p98']) - float(T['A'][k]['p98']) for k in f1])
    r3 = m4 <= 0.02 and abs(lo) <= 0.1 and abs(hi) <= 0.1
    st = sorted(((float(H[a][k]['step_cm']) - float(H['A'][k]['step_cm']), k) for k in H[a] if k in H['A']), reverse=True); r4 = bool(st) and st[0][0] <= 0.5
    held = sorted(((float(r['give_p98_cm']), k) for k, r in H[a].items() if k[1].endswith(('_idle', '_hold', '_aim'))), reverse=True); r5 = bool(held) and held[0][0] <= 1.0
    print('  the two now:', [(k[0], round(float(T[a][k]['mean']), 2)) for k in two if k in T[a]])
    print(f'  F4 mean {m4:+.3f} cm/s over {len(f4)}; F1 low {lo:+.3f} high {hi:+.3f} over {len(f1)}')
    print('  hips, largest step over A:', [(round(x, 2), *k) for x, k in st[:4]]); print('  give in held states, p98:', [(round(x, 2), *k) for x, k in held[:4]])
    print('  largest give:', [(r['give_max_cm'], *k) for k, r in sorted(H[a].items(), key=lambda t: -float(t[1]['give_max_cm']))[:4]])
    print('  RULES', dict(zip('12345', (r1, r2, r3, r4, r5))))
