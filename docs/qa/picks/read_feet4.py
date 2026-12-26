"""read_feet4.py <folder holding feet4_1 .. feet4_8>: feet pick 4 against its rules (feet4.txt). Prints; decides nothing else."""
import sys, json, glob, os, collections
D = sys.argv[1]; ARMS = ['A', 'F', 'J', 'FJ', 'A2']; FEET = {'F1', 'F2', 'F3w', 'F4', 'K1', 'Kb'}
got = {a: {} for a in ARMS}; parts = collections.Counter()
for f in glob.glob(os.path.join(D, 'feet4_*', '**', 'motion_gate_feet4_*.json'), recursive=True):
    _, _, _, part, arm = os.path.basename(f)[:-5].split('_') if os.path.basename(f).count('_') == 4 else (0, 0, 0, None, None)
    if arm not in got: continue
    for r in json.load(open(f)):
        if 'measure' in r: got[arm][(r['person'], r['state'], r['measure'])] = (r['pass'], r.get('p98'), r.get('mean'), r.get('over'))
    parts[arm] += 1
print('parts read', dict(parts), 'people', len({k[0] for k in got['A']}), 'cells', {a: len(v) for a, v in got.items()})
A = got['A']; noise = {k for k in A if k in got['A2'] and A[k][0] != got['A2'][k][0]}
print('failing', {a: sum(not v[0] for v in x.values()) for a, x in got.items()}, '; cells A and A2 differ on (left out):', len(noise))
for k in sorted(noise)[:12]: print('   noise', *k)
crouch = [k for k in A if k[1] == 'combat:crouch:rifle' and k[2] == 'F4' and not A[k][0] and k not in noise]
print('crouch:rifle F4 failing in A:', len(crouch), [k[0] for k in crouch])
for a in ('F', 'J', 'FJ'):
    x = got[a]
    if not x: continue
    keys = [k for k in A if k in x and k not in noise]
    closed = [k for k in keys if not A[k][0] and x[k][0]]; opened = [k for k in keys if A[k][0] and not x[k][0]]
    c1 = sum(x[k][0] for k in crouch if k in x)
    fc, fo = [k for k in closed if k[2] in FEET], [k for k in opened if k[2] in FEET]
    per = collections.Counter((k[1], k[2]) for k in fo); rest = collections.Counter(k[2] for k in opened if k[2] not in FEET)
    r1 = c1 >= len(crouch) * 10 / 14 if crouch else False
    r2 = len(fc) >= 5 * len(fo) and max(per.values(), default=0) <= 2; r3 = max(rest.values(), default=0) <= 5
    print(f"\n{a}: closes {len(closed)}, opens {len(opened)}")
    print(f"  1. crouch:rifle F4 closed {c1} of {len(crouch)}: {'holds' if r1 else 'FAILS'}")
    print(f"  2. feet and knees: closes {len(fc)}, opens {len(fo)}, most in one state and measure {per.most_common(4)}: {'holds' if r2 else 'FAILS'}")
    print(f"  3. other measures opened {dict(rest)}: {'holds' if r3 else 'FAILS'}")
    if a == 'F': print('  F\'s own line (opens none of F1, F2, F4, K1, Kb):', 'holds' if not [k for k in opened if k[2] in FEET - {'F3w'}] else 'FAILS')
    for n, l in (('closed', closed), ('opened', opened)): print(f'  {n}:', dict(collections.Counter(f'{k[2]} {k[1][7:]}' for k in l).most_common(14)))
