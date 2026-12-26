"""read_feet11.py <folder holding feet11_w1..w3 and feet11_m1..m4>: feet pick 11 against its rules (feet11.txt). Prints; decides nothing else."""
import sys, json, glob, os, re, collections
D = sys.argv[1]; FEET = {'F1', 'F2', 'F3w', 'F4', 'K1', 'Kb'}
T = collections.defaultdict(dict); parts = collections.Counter()
for f in glob.glob(os.path.join(D, 'feet11_*', '**', 'motion_gate_feet11_*.json'), recursive=True):
    m = re.search(r'motion_gate_feet11_([wm])(\d)_(A2|A|DSR|D)\.json$', f)
    if not m: continue
    parts[m[1] + m[3]] += 1
    for r in json.load(open(f)):
        if 'measure' in r: T[m[3]][(r['person'], r['state'], r['measure'], m[1])] = r
print('parts', dict(parts), '' if parts['wA2'] == 3 and parts['mA2'] == 4 else 'NOT ALL PARTS READ')
A = T['A']; noise = {k for k in A if k in T['A2'] and A[k]['pass'] != T['A2'][k]['pass']}; print('cells A and A2 differ on (left out):', len(noise))
def up(k): return k[2] == 'F4' and k[1].startswith('combat:cover_up:')
def down(k): return k[2] == 'F4' and (k[1].startswith('combat:cover:') or k[1] == 'combat:crouch:rifle')
def read(X, name, who):
    keys = [k for k in A if k in X and k not in noise and k[3] in who]
    cl = [k for k in keys if not A[k]['pass'] and X[k]['pass']]; op = [k for k in keys if A[k]['pass'] and not X[k]['pass']]
    print(f"{name}: people {len({k[0] for k in keys})}, cells {len(keys)}, failing {sum(not A[k]['pass'] for k in keys)} -> {sum(not X[k]['pass'] for k in keys)}, closes {len(cl)} {dict(collections.Counter(k[2] for k in cl))}, opens {len(op)}")
    for k in sorted(op, key=lambda k: (k[2], k[1])): print('    opened', *k[:3], round(A[k]['p98'] or 0, 2), '->', round(X[k]['p98'] or 0, 2), X[k]['why'][:80])
    return keys, cl, op
def share(keys, X, which, n, what):
    c = [k for k in keys if which(k) and not A[k]['pass']]; g = sum(X[k]['pass'] for k in c); by = collections.Counter((k[1][7:], X[k]['pass']) for k in c)
    print(f"  {n}. F4 in {what} closed {g} of {len(c)}:", 'holds' if c and g >= 0.75 * len(c) else 'FAILS', dict(by)); return len(c), g
def side(cl, op):
    fc = sum(k[2] in FEET for k in cl); fo = [k for k in op if k[2] in FEET]; most = max(collections.Counter(k[1:3] for k in fo).values(), default=0); rest = len(op) - len(fo)
    print(f"  3. feet and knees: {fc} closed, {len(fo)} opened, at most {most} people in one state and measure:", 'holds' if len(fo) * 8 <= fc and most <= 2 else 'FAILS'); print(f"  4. others opened {rest}:", 'holds' if rest <= 5 else 'FAILS')
both = [0, 0]
for X, who, name in (('D', 'w', 'D, the women'), ('D', 'm', 'D, the men'), ('DSR', 'w', 'DSR, the women')):
    if not any(k[3] == who for k in T[X]): continue
    k, cl, op = read(T[X], name, who); n, g = share(k, T[X], up, 1, 'cover_up'); share(k, T[X], down, 2, 'cover and crouch:rifle'); side(cl, op)
    if X == 'D': both[0] += n; both[1] += g
print(f'1. D, everybody: cover_up closed {both[1]} of {both[0]}:', 'holds' if both[0] and both[1] >= 0.75 * both[0] else 'FAILS')
