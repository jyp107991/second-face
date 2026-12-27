"""read_cape7.py <folder with CapeEase1's and CapeEase2's results>: cape pick 7's rules 1 to 3 (cape7.txt)"""
import sys, glob, json, re
D = {'A': {}, 'G': {}}; tens = {'A': set(), 'G': set()}
for f in glob.glob(sys.argv[1] + '/**/motion_gate_cape7_*.json', recursive=True):
    m = re.search(r'motion_gate_cape7_(\d)_([AG])\.json$', f)
    if not m: continue
    tens[m[2]].add(int(m[1]))
    for r in json.load(open(f)):
        if 'measure' in r: D[m[2]][(r['person'], r['state'], r['measure'])] = r
if tens['A'] != set(range(8)) or tens['G'] != set(range(8)) or set(D['A']) != set(D['G']): sys.exit(f"NOT READ: tens {sorted(tens['A'])} and {sorted(tens['G'])}, cells {len(D['A'])} and {len(D['G'])}")
A, G = D['A'], D['G']; print(len({k[0] for k in A}), 'people,', len(A), 'cells an arm; failing', sum(not r['pass'] for r in A.values()), 'and', sum(not r['pass'] for r in G.values()))
closed = [k for k in A if not A[k]['pass'] and G[k]['pass']]; opened = [k for k in A if A[k]['pass'] and not G[k]['pass']]
two = [(w, 'idle1') for w in ('Construction_Male_05', 'Female_Adult_02')]
one = [any(k[0] == w and k[1] == s and k[2].startswith('C1') for k in closed) for w, s in two]
print('1.', 'HOLDS' if all(one) else 'FAILS', dict(zip([w for w, _ in two], one)), 'closed in all:', closed)
print('2.', 'HOLDS' if not opened else 'FAILS', opened)
hang = sorted(((G[k]['mean'] - A[k]['mean'], k[0], k[1]) for k in A if k[2].startswith('A1') and k[1] in ('idle0', 'idle1', 'idle')), reverse=True)
if not hang: sys.exit('NOT READ: no A1 standing idle')
print('3.', 'HOLDS' if hang[0][0] <= 2.5 else 'FAILS', 'furthest out', [(round(a, 2), w, s) for a, w, s in hang[:4]], 'of', len(hang))
