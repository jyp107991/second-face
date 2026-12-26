"""read_pick14.py <folder holding p14_1 to p14_8> : reads pick 14's eight jobs by rifle14.txt's rules 1 and 2 (3 is TheGripThirteen's, read apart)"""
import glob, collections, sys
B = sys.argv[1].rstrip('/') + '/'
APART = {'combat:rise:unarmed', 'combat:ready:club2', 'combat:strike2:club2'}   # (after a fall by the engine: not repeatable, as in pick 13)
C = collections.defaultdict(dict); jobs = []
ok = lambda v: v[-2] in ('1', 'True', 'true')
for i in range(1, 9):
    fs = [f for f in glob.glob(B + f'p14_{i}/**/fourteen_{i}/cells.csv', recursive=True)]
    if not fs: print(f'job {i}: not in'); continue
    jobs.append(i)
    for l in open(fs[0], encoding='utf-8'):
        p = l.rstrip('\n').split(',', 12)
        if p[0] == 'arm' or len(p) < 13 or p[2] in APART or not p[2].startswith('combat:') or p[-2] == '': continue
        C[p[0]][(p[1], p[2], p[3])] = p[4:]
print('jobs read', jobs, 'people', len({k[0] for k in C['PS']}), 'cells', {a: len(v) for a, v in C.items()}, 'failing', {a: sum(not ok(v) for v in d.values()) for a, d in C.items()})
def against(x, y):
    X, Y = C[x], C[y]; cl = [k for k in X if k in Y and not ok(Y[k]) and ok(X[k])]; op = [k for k in X if k in Y and ok(Y[k]) and not ok(X[k])]
    print(f"{x} against {y}: closes {len(cl)} {dict(collections.Counter(k[2] + ' ' + k[1] for k in cl))}, opens {len(op)}")
    for k in op: print('    opened', k, X[k][1:7], '|', y, Y[k][1:7])
    for k in set(X) ^ set(Y): print('    in one alone', k)
    return set(cl), set(op)
w, wo = against('PSW', 'PS'); v, vo = against('PSV', 'PS'); against('PSV', 'PSW')
print(f"1. PSV opens {len(vo)}, leaves {len(w - v)} of the {len(w)} that PSW closes: {'holds' if not vo and len(w - v) <= 1 else 'FAILS'}")
SLIP = 'combat:dodge:rifle_from_aim'
for f in glob.glob(B + 'p14slip_*/**/slip14_*/cells.csv', recursive=True):   # (the ten parts above do not play the slip for these arms: FourteenSlip_1, _2 do)
    for l in open(f, encoding='utf-8'):
        p = l.rstrip('\n').split(',', 12)
        if len(p) == 13 and p[2] == SLIP and p[-2] != '': C[p[0]][(p[1], p[2], p[3])] = p[4:]
deep = lambda a: {k[0]: float(c[3]) for k, c in C[a].items() if k[1] == SLIP and k[2] == 'C1' and float(c[3]) > 0.5}
n = {a: sum(k[1] == SLIP and k[2] == 'C1' for k in C[a]) for a in ('PS', 'PSW', 'PSV')}; d = {a: deep(a) for a in n}
print('   the slip out of the aim, people read', n, 'C1 p98 over 0.5 cm:', {a: (len(x), sorted(x.items(), key=lambda t: -t[1])[:4]) for a, x in d.items()})
print('2.', 'NOT READ: the slip was not played' if min(n.values()) < 79 else 'holds' if len(d['PSV']) <= len(d['PSW']) + 2 else 'FAILS')
if len(jobs) < 8: print('NOT A VERDICT: jobs missing')
