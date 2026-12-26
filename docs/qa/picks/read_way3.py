"""read_way3.py <folder holding way3t_1, way3t_2 (the held stances) and way3_g1 .. way3_g8 (the gate), all on batch 4's own people>: way pick 3 by its rules (way3.txt). Prints only."""
import sys, os, re, csv, json, glob, collections
D = sys.argv[1]; J = collections.defaultdict(lambda: [0, 0.0, 0]); who = set()
for f in glob.glob(os.path.join(D, 'way3t_[12]', '**', 'way1_[12].csv'), recursive=True):
    for r in csv.DictReader(open(f)):
        n = int(r['jumps_r']) + int(r['jumps_l']); j = J[r['arm']]; j[0] += n; j[1] = max(j[1], float(r['most_cm'])); j[2] += n > 0; who.add(r['person'])
if not who: print('the held stances: NOTHING READ, rules 1 and 2 are not judged')
print('the held stances:', len(who), 'people' + ('' if len(who) == 79 else ' NOT ALL READ'))
for a in ('A', 'WM') if who else ():
    n, far, st = J[a]
    print(f'  {a}: {n} jumps in {st} stances, the furthest {far:.1f} cm', '' if a == 'A' else ('1 ' + ('holds' if n * 10 <= J["A"][0] else 'FAILS') + ', 2 ' + ('holds' if far <= J["A"][1] else 'FAILS')))
T = collections.defaultdict(dict)
for f in glob.glob(os.path.join(D, 'way3_g[1-8]', '**', 'motion_gate_way3_*.json'), recursive=True):
    m = re.search(r'motion_gate_way3_[1-8]_(A|WM)\.json$', f)
    if m:
        for r in json.load(open(f)):
            if 'measure' in r: T[m[1]][r['person'], r['state'], r['measure']] = r
A, W = T['A'], T['WM']; keys = [k for k in A if k in W]
if not keys: print('the gate: NOTHING READ, rules 3 and 4 are not judged')
if keys:
    P = len({k[0] for k in keys}); cl = [k for k in keys if not A[k]['pass'] and W[k]['pass']]; op = [k for k in keys if A[k]['pass'] and not W[k]['pass']]
    print('the gate:', P, 'people' + ('' if P == 79 else ' NOT ALL READ'), len(keys), 'cells, only in one', len(A) + len(W) - 2 * len(keys), '; failing', sum(not A[k]['pass'] for k in keys), '->', sum(not W[k]['pass'] for k in keys))
    for n, l in (('closed', cl), ('opened', op)):
        for k in sorted(l, key=lambda k: (k[2], k[1])): print('  ', n, *k, round(A[k]['p98'] or 0, 2), '->', round(W[k]['p98'] or 0, 2), (W if n == 'opened' else A)[k]['why'][:90])
    c, o = [k for k in cl if k[2] == 'C1'], [k for k in op if k[2] == 'C1']; most = max(collections.Counter(k[1] for k in o).values(), default=0); rest = [k for k in op if k[2] != 'C1']
    print(f'  3. C1 closes {len(c)}, opens {len(o)}, at most {most} in one state:', 'holds' if len(c) >= len(o) and most <= 2 else 'FAILS')
    print(f'  4. others opened {len(rest)}:', 'holds' if len(rest) <= 5 else 'FAILS')
