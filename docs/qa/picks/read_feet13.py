"""read_feet13.py <folder holding feet13_w1, w2, feet13_m1 .. m3>: feet pick 13, BO against B, by its rules (feet13.txt). Prints only."""
import sys, json, glob, os, re, collections
D = sys.argv[1]; FEET = {'F1', 'F2', 'F3w', 'F4', 'K1', 'Kb'}; T = collections.defaultdict(dict)
for f in glob.glob(os.path.join(D, 'feet13_*', '**', 'motion_gate_feet13_*.json'), recursive=True):
    m = re.search(r'motion_gate_feet13_([wm])\d\d_(BO|B)\.json$', f)
    if m:
        for r in json.load(open(f)):
            if 'measure' in r: T[m[2]][r['person'], r['state'], r['measure'], m[1]] = r
A, X = T["B"], T["BO"]; keys = [k for k in A if k in X]
if not keys: sys.exit('NOTHING READ: no rule is judged')
P = {s: len({k[0] for k in keys if k[3] == s}) for s in 'wm'}
cl = [k for k in keys if not A[k]['pass'] and X[k]['pass']]; op = [k for k in keys if A[k]['pass'] and not X[k]['pass']]
print('women', P['w'], 'men', P['m'], '' if P == {'w': 25, 'm': 54} else 'NOT ALL READ', '; cells', len(keys), 'failing', sum(not A[k]['pass'] for k in keys), '->', sum(not X[k]['pass'] for k in keys), 'closes', dict(collections.Counter(k[2] for k in cl)))
for k in sorted(op, key=lambda k: (k[2], k[1])): print('    opened', *k[:3], round(A[k]['p98'] or 0, 2), '->', round(X[k]['p98'] or 0, 2), X[k]['why'][:80])
c = [k for k in keys if k[3] == 'w' and k[2] == 'F3w' and k[1].startswith('combat:after_throw') and not A[k]['pass']]; g = sum(X[k]['pass'] for k in c)
print(f'  1. after_throw F3w closed {g} of {len(c)}:', 'holds' if c and g >= .75 * len(c) else 'FAILS', '; p2 in BO', sorted(round(X[k]['p2'], 1) for k in c)[:4], '...', sorted(round(X[k]['p2'], 1) for k in c)[-2:])
fc = sum(k[2] in FEET for k in cl); fo = [k for k in op if k[2] in FEET]; most = max(collections.Counter(k[1:3] for k in fo).values(), default=0)
print(f'  2. feet and knees: {fc} closed, {len(fo)} opened, at most {most} people in one state and measure:', 'holds' if len(fo) * 8 <= fc and most <= 2 else 'FAILS')
print(f'  3. others opened {len(op) - len(fo)}:', 'holds' if len(op) - len(fo) <= 5 else 'FAILS')
