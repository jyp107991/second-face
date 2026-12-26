"""read_feet6.py <folder holding feet6_1 .. feet6_8>: feet pick 6 against its rules (feet6.txt). Prints; decides nothing else."""
import sys, json, glob, os, collections, statistics as st
D = sys.argv[1]; ARMS = ['A', 'W', 'WJ', 'A2']; FEET = {'F1', 'F2', 'F3w', 'F4', 'K1', 'Kb'}; got = {a: {} for a in ARMS}; parts = collections.Counter()
for f in glob.glob(os.path.join(D, 'feet6_*', '**', 'motion_gate_feet6_*.json'), recursive=True):
    n = os.path.basename(f)[:-5].split('_')
    if len(n) != 5 or n[4] not in got: continue
    for r in json.load(open(f)):
        if 'measure' in r: got[n[4]][(r['person'], r['state'], r['measure'])] = (r['pass'], r.get('over') or 0, r.get('n') or 0)
    parts[n[4]] += 1
A, W, J, A2 = (got[a] for a in ARMS); noise = {k for k in A if k in A2 and A[k][0] != A2[k][0]}
print('parts read', dict(parts), 'people', len({k[0] for k in A}), 'failing', {a: sum(not v[0] for v in x.values()) for a, x in got.items()}, '; A and A2 differ on (left out)', len(noise))
def diff(x, y):
    ks = [k for k in x if k in y and k not in noise]
    return [k for k in ks if not x[k][0] and y[k][0]], [k for k in ks if x[k][0] and not y[k][0]]
def show(n, l): print(f'  {n} {len(l)}:', dict(collections.Counter(f'{k[2]} {k[1][7:]}' for k in l).most_common(16)))
c, o = diff(A, W); print('\nW against A'); show('closed', c); show('opened', o); print('  1.', 'holds' if len(o) <= 2 else 'FAILS')
men = [k for k in A if k[1:] == ('combat:yield:unarmed', 'F4') and k in W and 'Female' not in k[0] and not k[0].startswith('rel_FA')]
fr = lambda x: [x[k][1] * x[k][2] for k in men]
if men: print('  2. men, sliding frames at the median', round(st.median(fr(A)), 1), '->', round(st.median(fr(W)), 1), 'holds' if st.median(fr(W)) <= 1.01 else 'FAILS')
c, o = diff(W, J); print('\nWJ against W'); show('closed', c); show('opened', o)
fc, fo = [k for k in c if k[2] in FEET], [k for k in o if k[2] in FEET]; per = collections.Counter(k[1:] for k in fo); rest = collections.Counter(k[2] for k in o if k[2] not in FEET)
print('  3. feet and knees: closes', len(fc), 'opens', len(fo), per.most_common(3), 'holds' if len(fc) >= 5 * len(fo) and max(per.values(), default=0) <= 2 else 'FAILS')
print('  4. others opened', dict(rest), 'holds' if max(rest.values(), default=0) <= 5 else 'FAILS')
