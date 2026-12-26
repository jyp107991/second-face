"""read_feet10.py <folder holding feet10_w1 .. feet10_w3>: feet pick 10 against its rules (feet10.txt). Prints; decides nothing else."""
import sys, json, glob, os, re, collections
D = sys.argv[1]; FEET = {'F1', 'F2', 'F3w', 'F4', 'K1', 'Kb'}
T = collections.defaultdict(dict); parts = collections.Counter()
for f in glob.glob(os.path.join(D, 'feet10_*', '**', 'motion_gate_feet10_*.json'), recursive=True):
    m = re.search(r'motion_gate_feet10_([wm])(\d)_(A2|A|S)\.json$', f)
    if not m: continue
    parts[m[1] + m[3]] += 1
    for r in json.load(open(f)):
        if 'measure' in r: T[m[3]][(r['person'], r['state'], r['measure'], m[1])] = r
print('parts', dict(parts), '' if parts['wA2'] == 3 else 'NOT ALL PARTS READ')
A = T['A']; noise = {k for k in A if k in T['A2'] and A[k]['pass'] != T['A2'][k]['pass']}; print('cells A and A2 differ on (left out):', len(noise))
def crouched(k): return k[2] == 'F4' and (k[1].startswith('combat:cover:') or k[1] == 'combat:crouch:rifle')
def read(X, name, who):
    keys = [k for k in A if k in X and k not in noise and k[3] in who]
    cl = [k for k in keys if not A[k]['pass'] and X[k]['pass']]; op = [k for k in keys if A[k]['pass'] and not X[k]['pass']]
    print(f"{name}: people {len({k[0] for k in keys})}, cells {len(keys)}, failing {sum(not A[k]['pass'] for k in keys)} -> {sum(not X[k]['pass'] for k in keys)}, closes {len(cl)} {dict(collections.Counter(k[2] for k in cl))}, opens {len(op)}")
    for k in sorted(op, key=lambda k: (k[2], k[1])): print('    opened', *k[:3], round(A[k]['p98'] or 0, 2), '->', round(X[k]['p98'] or 0, 2), X[k]['why'][:80])
    return keys, cl, op
def share(keys, X):
    c = [k for k in keys if crouched(k) and not A[k]['pass']]; g = sum(X[k]['pass'] for k in c); by = collections.Counter((k[1], X[k]['pass']) for k in c)
    ok = bool(c) and g >= 0.75 * len(c); print(f"  1. F4 in cover and crouch:rifle closed {g} of {len(c)}:", 'holds' if ok else 'FAILS', dict(by)); return ok
def side(cl, op, a, b):
    fc = sum(k[2] in FEET for k in cl); fo = [k for k in op if k[2] in FEET]; most = max(collections.Counter(k[1:3] for k in fo).values(), default=0); rest = len(op) - len(fo)
    x = len(fo) * 8 <= fc and most <= 2; y = rest <= 5
    print(f"  {a}. feet and knees: {fc} closed, {len(fo)} opened, at most {most} people in one state and measure:", 'holds' if x else 'FAILS'); print(f"  {b}. others opened {rest}:", 'holds' if y else 'FAILS'); return x and y
if T['S']: k, cl, op = read(T['S'], 'S, the women', 'w'); share(k, T['S']); side(cl, op, 2, 3)
