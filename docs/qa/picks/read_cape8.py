"""read_cape8.py <folder with CapeEight1's to 4's results> <CapeEightSeen's playmode.log>: cape pick 8's rules 1 to 4 (cape8.txt)"""
import sys, glob, json, re
seen = {}
for l in open(sys.argv[2], errors='replace'):
    m = re.search(r'TEMP cape pick 8 apart \(mm\): (\S+) ([AX]) frames (\d+) (.*)', l)
    if m: w = m[4].split(); seen[(m[1], m[2])] = (int(m[3]), {w[i]: float(w[i + 1]) for i in range(0, 12, 2)})
who = sorted({k[0] for k in seen})
if not who or any((w, a) not in seen or seen[(w, a)][0] < 30 for w in who for a in 'AX') or 'Female_Adult_07' not in who: sys.exit(f"NOT READ: rule 1's figures {[(k, v[0]) for k, v in seen.items()]}")
D = {'A': {}, 'X': {}}; tens = {'A': set(), 'X': set()}
for f in glob.glob(sys.argv[1] + '/**/motion_gate_cape8_*.json', recursive=True):
    m = re.search(r'motion_gate_cape8_(\d)_([AX])\.json$', f)
    if not m: continue
    tens[m[2]].add(int(m[1]))
    for r in json.load(open(f)):
        if 'measure' in r: D[m[2]][(r['person'], r['state'], r['measure'])] = r
if tens['A'] != set(range(8)) or tens['X'] != set(range(8)) or set(D['A']) != set(D['X']): sys.exit(f"NOT READ: tens {sorted(tens['A'])} and {sorted(tens['X'])}, cells {len(D['A'])} and {len(D['X'])}, unlike {sorted(set(D['A']) ^ set(D['X']))[:3]}")
A, G = D['A'], D['X']; print(len({k[0] for k in A}), 'people,', len(A), 'cells an arm; failing', sum(not r['pass'] for r in A.values()), 'and', sum(not r['pass'] for r in G.values()))
up = max(seen[('Female_Adult_07', 'A')][1][p] for p in ('UpperArmL', 'UpperArmR')); far = max((v, w, p) for w in who for p, v in seen[(w, 'X')][1].items())
print('1.', 'HOLDS' if up >= 1 and far[0] <= 0.1 else 'FAILS', f'Female_Adult_07 today {up} mm; furthest in X', far, 'of', len(who), 'people; today', {w: max(seen[(w, 'A')][1].values()) for w in who})
closed = [k for k in A if not A[k]['pass'] and G[k]['pass']]; opened = [k for k in A if A[k]['pass'] and not G[k]['pass']]
one = {w: any(k[0] == w and k[1] == 'idle1' and k[2].startswith('C1') for k in closed) for w in ('Construction_Male_05', 'Female_Adult_02')}
print('2.', 'HOLDS' if all(one.values()) else 'FAILS', one, 'closed in all:', closed)
print('3.', 'HOLDS' if not opened else 'FAILS', [(k, A[k]['p98'], G[k]['p98']) for k in opened])
hang = sorted(((G[k]['mean'] - A[k]['mean'], k[0], k[1]) for k in A if k[2].startswith('A1') and k[1] in ('idle0', 'idle1', 'idle')), reverse=True)
if not hang: sys.exit('NOT READ: no A1 standing idle')
print('4.', 'HOLDS' if hang[0][0] <= 2.5 else 'FAILS', 'furthest out', [(round(a, 2), w, s) for a, w, s in hang[:4]], 'of', len(hang))
