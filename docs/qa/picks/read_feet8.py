"""read_feet8.py <folder holding feet8_w1 .. feet8_w3, feet8_m1 .. feet8_m4>: feet pick 8 against its rules (feet8.txt). Prints; decides nothing else."""
import sys, json, glob, os, re, collections
D = sys.argv[1]; FEET = {'F1', 'F2', 'F3w', 'F4', 'K1', 'Kb'}
W = {a: {} for a in ('A', 'K3', 'A2')}; M = {a: {} for a in ('A', 'R')}; parts = collections.Counter()
for f in glob.glob(os.path.join(D, 'feet8_*', '**', 'motion_gate_feet8_*.json'), recursive=True):
    m = re.search(r'motion_gate_feet8_([wm])(\d)_(A2|A|K3|R)\.json$', f)
    if not m: continue
    parts[m[1] + m[3]] += 1
    for r in json.load(open(f)):
        if 'measure' in r: (W if m[1] == 'w' else M)[m[3]][(r['person'], r['state'], r['measure'])] = r
print('parts', dict(parts), 'women', len({k[0] for k in W['A']}), 'men', len({k[0] for k in M['A']}), '' if parts['wK3'] == 3 and parts['mR'] == 4 else 'NOT ALL PARTS READ')
def read(A, X, noise, name):
    keys = [k for k in A if k in X and k not in noise]
    cl = [k for k in keys if not A[k]['pass'] and X[k]['pass']]; op = [k for k in keys if A[k]['pass'] and not X[k]['pass']]
    print(f"{name}: cells {len(keys)}, failing {sum(not A[k]['pass'] for k in keys)} -> {sum(not X[k]['pass'] for k in keys)}, closes {len(cl)} {dict(collections.Counter(k[2] for k in cl))}, opens {len(op)}")
    for k in op: print('    opened', *k, round(A[k]['p98'] or 0, 2), '->', round(X[k]['p98'] or 0, 2), X[k]['why'][:70])
    return cl, op
A = W['A']; noise = {k for k in A if k in W['A2'] and A[k]['pass'] != W['A2'][k]['pass']}; print('cells A and A2 differ on (left out):', len(noise))
if W['K3']:
    cl, op = read(A, W['K3'], noise, 'K3, the women'); c = [k for k in A if k[1] == 'combat:crouch:rifle' and k[2] == 'F4' and not A[k]['pass'] and k not in noise]; n = sum(W['K3'][k]['pass'] for k in c if k in W['K3'])
    rest = collections.Counter(k[2] for k in op if k[2] not in FEET)
    print(f"  1. crouch:rifle F4 closed {n} of {len(c)}:", 'holds' if c and n >= len(c) * 10 / 14 else 'FAILS'); print('  2. feet and knees opened', sum(k[2] in FEET for k in op), 'holds' if not any(k[2] in FEET for k in op) else 'FAILS')
    print('  3. others opened', dict(rest), 'holds' if max(rest.values(), default=0) <= 5 else 'FAILS')
    kb = [r['p98'] for k, r in W['K3'].items() if k[2] == 'Kb']; print('  the furthest fold', max(kb), 'without', max(r['p98'] for k, r in A.items() if k[2] == 'Kb'))
if M['R']:
    cl, op = read(M['A'], M['R'], set(), 'R, the men'); print('  5.', 'holds' if len(op) <= 5 and not any(k[2] in FEET for k in op) else 'FAILS')
