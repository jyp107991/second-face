"""read_even1.py <folder of the runs' folders even_1..even_4>: the bounded correction against docs/qa/picks/even1.txt"""
import sys, json, glob, os, re, collections, csv
D = sys.argv[1]; G = {}; W = {}
for f in glob.glob(os.path.join(D, 'even_*', '**', 'motion_gate_even_*.json'), recursive=True):
    m = re.search(r'motion_gate_even_(\d\d)_(E0|E1)\.json$', f)
    if m:
        for r in json.load(open(f)):
            if 'measure' in r: G.setdefault(m[2], {})[(r['person'], r['state'], r['measure'])] = r
for f in glob.glob(os.path.join(D, 'even_*', '**', 'motion_gate_evensteps_*.csv'), recursive=True):
    for r in csv.DictReader(open(f)): W.setdefault(r['arm'], {})[r['person']] = r
A, B = G['E0'], G['E1']
n = {a: len({k[0] for k in v}) for a, v in G.items()}
print('people', n, 'cells', {a: len(v) for a, v in G.items()}, 'failing', {a: sum(not r['pass'] for r in v.values()) for a, v in G.items()})
whole = min(n.values()) == 79 and all(len(W.get(a, {})) == 79 for a in ('E0', 'E1'))
say = lambda ok: ('holds' if ok else 'FAILS') if whole else 'NOT READ over all 79'
s = lambda a, c: sum(int(r[c]) for r in W[a].values())
print("hand jumps (what is added to a wrist changing in a frame by more than 5, 10, 20 mm):", {a: [s(a, 'fixover' + x) for x in ('5', '10', '20')] for a in ('E0', 'E1')}, 'of', {a: s(a, 'fixframes') for a in W})
mx = sorted(((float(r['fixmaxmm']), p) for p, r in W['E1'].items()), reverse=True)
print(f"1. over 10 mm: {s('E0', 'fixover10')} to {s('E1', 'fixover10')}; the largest left {mx[:4]}: {say(s('E1', 'fixover10') <= 0.1 * s('E0', 'fixover10'))}")
op = [k for k in A if k in B and A[k]['pass'] and not B[k]['pass']]; cl = [k for k in A if k in B and not A[k]['pass'] and B[k]['pass']]
per = collections.Counter(k[1:] for k in op)
print(f"2. {len(op)} open, {len(cl)} close, most in one {per.most_common(5)}: {say(len(op) <= 6 and max(per.values(), default=0) <= 2 and len(op) - len(cl) <= 4)}")
print('   opened', op[:20]); print('   closed', cl[:20])
r = sorted(((float(W['E1'][p]['p99mm']) - float(W['E0'][p]['p99mm']), p) for p in W['E0'] if p in W['E1']), reverse=True)
print(f"3. standing, the 99th percentile of a wrist's straying rises at most {r[:3]}: {say(bool(r) and r[0][0] <= 0.2)}")
