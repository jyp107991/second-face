"""read_rim1.py <folder with RimEase1's and RimEase2's results>: rim pick 1's rules 1 to 3 (rim1.txt)"""
import sys, glob, json, re
D = {'A': {}, 'R': {}}; tens = {'A': set(), 'R': set()}
for f in glob.glob(sys.argv[1] + '/**/motion_gate_rim1_*.json', recursive=True):
    m = re.search(r'motion_gate_rim1_(\d)_([AR])\.json$', f)
    if not m: continue
    tens[m[2]].add(int(m[1]))
    for r in json.load(open(f)):
        if 'measure' in r: D[m[2]][(r['person'], r['state'], r['measure'])] = r
if tens['A'] != set(range(8)) or tens['R'] != set(range(8)) or set(D['A']) != set(D['R']): sys.exit(f"NOT READ: tens {sorted(tens['A'])} and {sorted(tens['R'])}, cells {len(D['A'])} and {len(D['R'])}")
A, G = D['A'], D['R']; print(len({k[0] for k in A}), 'people,', len(A), 'cells an arm; failing', sum(not r['pass'] for r in A.values()), 'and', sum(not r['pass'] for r in G.values()))
closed = [k for k in A if not A[k]['pass'] and G[k]['pass']]; opened = [k for k in A if A[k]['pass'] and not G[k]['pass']]
two = [(w, 'idle1') for w in ('Male_Adult_03',)]
one = [any(k[0] == w and k[1] == s and k[2].startswith('C1') for k in closed) for w, s in two]
print('1.', 'HOLDS' if all(one) else 'FAILS', dict(zip([w for w, _ in two], one)), 'closed in all:', closed)
print('2.', 'HOLDS' if not opened else 'FAILS', opened)
hang = sorted(((G[k]['mean'] - A[k]['mean'], k[0], k[1]) for k in A if k[2].startswith('A1') and k[1] in ('idle0', 'idle1', 'idle')), reverse=True)
if not hang: sys.exit('NOT READ: no A1 standing idle')
print('3.', 'HOLDS' if hang[0][0] <= 2.5 else 'FAILS', 'furthest out', [(round(a, 2), w, s) for a, w, s in hang[:4]], 'of', len(hang))
