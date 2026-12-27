"""read_feet20.py <folder with FeetTwenty1 to 3's results>: feet pick 20's rules 1 to 3 (feet20.txt)"""
import sys, glob, json, re, csv, collections
D = {'EML': {}, 'EMLU': {}}; parts = {'EML': set(), 'EMLU': set()}
for f in glob.glob(sys.argv[1] + '/**/motion_gate_feet20_*.json', recursive=True):
    m = re.search(r'motion_gate_feet20_(\d)_(EML|EMLU)\.json$', f)
    if not m: continue
    parts[m[2]].add(int(m[1]))
    for r in json.load(open(f)):
        if 'measure' in r: D[m[2]][(r['person'], r['state'], r['measure'])] = r
frames = {}
for f in glob.glob(sys.argv[1] + '/**/feet20_*_frames.csv', recursive=True): frames[f] = list(csv.DictReader(open(f)))
if parts['EML'] != {1, 2, 3} or parts['EMLU'] != {1, 2, 3} or len(frames) != 3 or set(D['EML']) != set(D['EMLU']): sys.exit(f"NOT READ: parts {parts}, frames {len(frames)}, cells {len(D['EML'])} and {len(D['EMLU'])}")
A, U = D['EML'], D['EMLU']; people = {k[0] for k in A}
print(len(people), 'women,', len(A), 'cells an arm; failing', sum(not r['pass'] for r in A.values()), 'and', sum(not r['pass'] for r in U.values()))
# rule 1: every way up, a run of frames in a state cover_rise*
ways = collections.defaultdict(list)
for rows in frames.values():
    was = {}
    for r in rows:
        if not r['state'].startswith('combat:cover_up:'): continue   # (the gate records the way up under this name with every weapon; corrected before any run: 'combat:cover:' is the way down)
        k = (r['arm'], r['person'], r['state']); f = int(r['frame']); up = r['now'].startswith('cover_rise')
        p = was.get(k)
        if up and (p is None or f - p[0] > 3 or not p[1]): ways[k].append([])
        if up: ways[k][-1].append((float(r['t']), float(r['hip_y'])))
        was[k] = (f, up)
def read(w):
    t0, y0 = w[0]; top = max(y for _, y in w); lo = min(y for _, y in w); a = [i for i, (_, y) in enumerate(w) if y > lo + 0.02 and i >= min(range(len(w)), key=lambda n: w[n][1])]
    if not a: return None
    i = a[0]; e = next(n for n in range(i, len(w)) if w[n][1] >= lo + 0.9 * (top - lo)); slow = most = fast = 0.0
    for n in range(i + 1, e + 1):
        dt = w[n][0] - w[n - 1][0]
        if dt <= 0: continue
        v = (w[n][1] - w[n - 1][1]) / dt; slow = slow + dt if v < 0.10 else 0.0; most = max(most, slow); fast = max(fast, v)
    return most, fast, w[e][0] - w[i][0], lo, top
R = {a: {(k[1], k[2], n): read(w) for k, ws in ways.items() if k[0] == a for n, w in enumerate(ws) if len(w) > 5} for a in D}
for a in D:
    v = [x for x in R[a].values() if x]
    if not v: sys.exit('NOT READ: no way up in ' + a)
    print(f"   {a}: {len(v)} ways up of {len({(k[0], k[1]) for k in R[a]})} women and weapons; slower than 10 cm/s for over 0.1 s in {sum(x[0] > 0.1 for x in v)} (longest {max(x[0] for x in v):.2f} s); fastest {max(x[1] for x in v):.2f} m/s; takes {sorted(x[2] for x in v)[len(v) // 2]:.2f} s in the middle; hips from {min(x[3] for x in v):.2f} to {max(x[4] for x in v):.2f} m")
seen = len({(k[0], k[1]) for k, x in R['EML'].items() if x and x[0] > 0.1}); all125 = len({(k[0], k[1]) for k in R['EMLU']})
bad = [(k, round(x[0], 2), round(x[1], 2)) for k, x in R['EMLU'].items() if x and (x[0] > 0.1 or x[1] > 1.5)]
print('1.', 'THE READING IS WRONG' if seen < 100 or all125 < 125 else 'HOLDS' if not bad else 'FAILS', f'the stop found in EML in {seen} of 125; in EMLU {all125} read, past a line {len(bad)}', bad[:6])
closed = [k for k in A if not A[k]['pass'] and U[k]['pass']]; opened = [k for k in A if A[k]['pass'] and not U[k]['pass']]
feet = lambda k: re.match(r'(F1|F2|F3w|F4|K1|Kb)\b', k[2]); fo = [k for k in opened if feet(k)]; fc = [k for k in closed if feet(k)]; oo = [k for k in opened if not feet(k)]
two = collections.Counter((k[1], k[2]) for k in fo); w = [k for k in fo if k[2].startswith('F3w') and k[1].startswith('combat:cover:')]
print('2.', 'HOLDS' if len(fo) <= len(fc) and max(two.values(), default=0) <= 2 and not w else 'FAILS', f'feet and knees: closed {len(fc)}, opened {len(fo)}, most people in one state and measure {max(two.values(), default=0)}, F3w in cover {len(w)}', two.most_common(4))
print('3.', 'HOLDS' if len(oo) <= 5 else 'FAILS', f'others: closed {len(closed) - len(fc)}, opened {len(oo)}', oo[:8])
