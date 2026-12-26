"""read_crouch7.py <folder holding crouch7_1 .. crouch7_4>: crouch pick 7, T against A over the whole cast. Prints; the rules are in crouch7.txt."""
import sys, json, glob, os, re, csv, collections
D = sys.argv[1]; T = collections.defaultdict(dict); parts = collections.Counter()
for f in glob.glob(os.path.join(D, 'crouch7_[1-4]', '**', 'motion_gate_crouch7_*.json'), recursive=True):
    m = re.search(r'motion_gate_crouch7_([1-4])(\d)_(A|T)\.json$', f)
    if not m: continue
    parts[m[3]] += 1
    for r in json.load(open(f)):
        if 'measure' in r: T[m[3]][r['person'], r['state'], r['measure']] = r
A, X = T['A'], T['T']; keys = [k for k in A if k in X]
print('files', dict(parts), 'people', len({k[0] for k in keys}), 'cells', len(keys), '' if len({k[0] for k in keys}) == 79 else 'NOT ALL PEOPLE READ')
def v(r, n): return round(r[n] or 0, 3)
for a in 'AT': print(a, 'C1 combat:crouch:rifle fails for', [(k[0], v(T[a][k], 'p98'), v(T[a][k], 'max')) for k in keys if k[1:] == ('combat:crouch:rifle', 'C1') and not T[a][k]['pass']])
for a in 'AT': print(a, 'deepest over 0.5 cm in combat:crouch:rifle', len(d := [k[0] for k in keys if k[1:] == ('combat:crouch:rifle', 'C1') and v(T[a][k], 'max') > .5]), d)
bare = lambda k: k[1].endswith(':unarmed') or k[1].count(':') < 2
cl = [k for k in keys if not A[k]['pass'] and X[k]['pass']]; op = [k for k in keys if A[k]['pass'] and not X[k]['pass']]
print('failing', sum(not A[k]['pass'] for k in keys), '->', sum(not X[k]['pass'] for k in keys), 'closed', len(cl), 'opened', len(op))
for n, l in (('closed', cl), ('opened', op)):
    for k in sorted(l, key=lambda k: (k[2], k[1])): print('  ', n, *k, v(A[k], 'p98'), '->', v(X[k], 'p98'), X[k]['why'][:90])
arm = [k for k in op if not bare(k)]; print('opened with a weapon in the hands', len(arm), 'most in one state and measure', collections.Counter(k[1:] for k in arm).most_common(3), '; bare-handed or without a weapon named', len(op) - len(arm), collections.Counter(k[1:] for k in op if bare(k)).most_common(4))
for m in ('A1', 'A2', 'A4', 'C1', 'H1', 'H2', 'H3'):
    d = sorted(((X[k]['mean'] or 0) - (A[k]['mean'] or 0), k) for k in keys if k[2] == m and 'crouch' in k[1])
    if d: print(m, 'crouched: mean moves', round(d[0][0], 2), 'to', round(d[-1][0], 2), 'middle', round(d[len(d)//2][0], 3))
H = collections.defaultdict(lambda: [0, 0, 0])
for f in glob.glob(os.path.join(D, 'crouch7_[1-4]', '**', 'crouch7_*_hops.csv'), recursive=True):
    for r in csv.reader(open(f)):
        if r[0] in 'AT' and len(r) >= 5:
            for i in range(3): H[r[0]][i] += int(r[2 + i])
for a in sorted(H): n = H[a]; print(a, 'arm frames', n[0], 'none clear', round(100 * n[1] / max(1, n[0]), 3), '%, hops', round(100 * n[2] / max(1, n[0]), 4), '%')
