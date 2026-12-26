"""read_carry1.py <folder of the runs' folders carry_1..carry_4 and carry_cost>: carry pick 1 against docs/qa/picks/carry1.txt"""
import sys, json, glob, os, re, collections, csv
D = sys.argv[1]; G = {}; W = {}
for f in glob.glob(os.path.join(D, 'carry_*', '**', 'motion_gate_carry_*.json'), recursive=True):
    m = re.search(r'motion_gate_carry_(\d\d)_(K0|K3)\.json$', f)
    if m:
        for r in json.load(open(f)):
            if 'measure' in r: G.setdefault(m[2], {})[(r['person'], r['state'], r['measure'])] = r
for f in glob.glob(os.path.join(D, 'carry_*', '**', 'motion_gate_carrysteps_*.csv'), recursive=True):
    for r in csv.DictReader(open(f)): W.setdefault(r['arm'], {})[r['person']] = r
A, B = G['K0'], G['K3']
print('people', {a: len({k[0] for k in v}) for a, v in G.items()}, 'cells', {a: len(v) for a, v in G.items()}, 'failing', {a: sum(not r['pass'] for r in v.values()) for a, v in G.items()})
op = [k for k in A if k in B and A[k]['pass'] and not B[k]['pass']]; cl = [k for k in A if k in B and not A[k]['pass'] and B[k]['pass']]
per = collections.Counter(k[1:] for k in op)
print(f"2. {len(op)} open, {len(cl)} close, most in one {per.most_common(3)}: {'holds' if len(op) <= 6 and max(per.values(), default=0) <= 2 and len(op) - len(cl) <= 4 else 'FAILS'}")
rise = lambda c: sorted(((float(W['K3'][p][c]) - float(W['K0'][p][c]), p) for p in W['K0'] if p in W['K3']), reverse=True)
a, b = rise('p99mm'), rise('maxmm')
print(f"3. {len(a)} people; the 99th percentile rises at most {a[0]}, the largest {b[:4]}: {'holds' if a[0][0] <= 0.2 and sum(x > 1.0 for x, _ in b) <= 2 else 'FAILS'}")
for f in glob.glob(os.path.join(D, 'carry_cost', '**', 'playmode.log'), recursive=True):
    c = [(int(n), float(x), l.strip()) for l in open(f, errors='replace') for n, x in re.findall(r'TEMP carry cost: CarryFrames (\d): ([0-9.]+) ms', l)]
    for x in c: print('  ', x[2][:220])
    v = [x[1] for x in c]
    if len(v) == 4: print('1.', 'holds' if v[1] <= 0.6 * v[0] and v[3] <= 0.6 * v[2] and all(l.endswith('fell back:') for _, _, l in c) else 'FAILS')
