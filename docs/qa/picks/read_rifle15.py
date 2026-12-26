"""read_rifle15.py <folder holding rifle15_1 .. rifle15_4>: rifle pick 15 against its rules (rifle15.txt). Prints; decides nothing else."""
import sys, json, glob, os, collections
D = sys.argv[1]; ARMS = ['A', 'T', 'A2']; HARD = {'C1', 'WG1', 'WG2', 'F1', 'F2', 'F3w', 'F4', 'K1', 'Kb'}
got = {a: {} for a in ARMS}; groups = collections.Counter()
for f in glob.glob(os.path.join(D, 'rifle15_*', '**', 'motion_gate_rifle15_*.json'), recursive=True):
    b = os.path.basename(f)[:-5].split('_')
    if len(b) != 5 or b[4] not in got: continue
    for r in json.load(open(f)):
        if 'measure' in r: got[b[4]][(r['person'], r['state'], r['measure'])] = r
    groups[b[4]] += 1
A, T, B = got['A'], got['T'], got['A2']
print('groups read', dict(groups), 'people', len({k[0] for k in A}), 'cells', {a: len(v) for a, v in got.items()}, 'states', len({k[1] for k in A}))
noise = {k for k in A if k in B and A[k]['pass'] != B[k]['pass']}; print('A and A2 differ on (left out):', len(noise), sorted(noise)[:12])
print('failing', {a: sum(not r['pass'] for r in v.values()) for a, v in got.items()})
keys = [k for k in A if k in T and k not in noise]
closed = [k for k in keys if not A[k]['pass'] and T[k]['pass']]; opened = [k for k in keys if A[k]['pass'] and not T[k]['pass']]
name = lambda L: dict(collections.Counter(f"{k[2]} {k[1].replace('combat:', '')}" for k in L).most_common(20))
ready = [k for k in keys if k[1] == 'combat:ready:rifle' and k[2] in ('FY1', 'FY2') and not A[k]['pass']]; done = sum(T[k]['pass'] for k in ready)
hard = [k for k in opened if k[2] in HARD]; soft = [k for k in opened if k[2] not in HARD]
print(f'closes {len(closed)} {name(closed)}\nopens {len(opened)} {name(opened)}')
for k in opened: print('  opened', k, {x: T[k].get(x) for x in ('p2', 'p98', 'max', 'mean', 'over')}, 'was', {x: A[k].get(x) for x in ('p2', 'p98', 'max')})
print(f"1. the ready's facing: {done} of {len(ready)} close: {'holds' if ready and done >= 0.95 * len(ready) else 'FAILS'}")
print(f"2. contacts, grips, feet and knees opened: {len(hard)}: {'holds' if not hard else 'FAILS'}")
print(f"3. closes {len(closed)}, opens {len(soft)} of the others: {'holds' if len(closed) >= 50 * len(soft) else 'FAILS'}")
print('4. the pictures: by eye. NOT A VERDICT until all eight groups are read')
