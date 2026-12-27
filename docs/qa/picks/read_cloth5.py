"""read_cloth5.py <base folder,folder> <form folder,folder>: AtEase1 and AtEase2 of wip/under, then of wip/pick-cloth5: cloth pick 5's rules 1 to 3 (docs/qa/picks/cloth5.txt). Rule 4 is the pictures'."""
import sys, os, re, json, glob, collections
def rows(folders, name):
    o = {}
    for d in folders:
        for f in glob.glob(os.path.join(d, '**', '*.json'), recursive=True):
            if not re.fullmatch(name, os.path.basename(f)): continue
            for r in json.load(open(f)):
                if 'measure' in r and not r['state'].startswith('combat:'): o[(r['person'], r['state'], r['measure'])] = r
    return o
NAME = r'motion_gate_(cloth4|full)_\d\.json'; A, B = (rows(x.split(','), NAME) for x in sys.argv[1:3])
pa, pb = ({k[0] for k in x} for x in (A, B))
print(f'the base: {len(pa)} people, {len(A)} everyday cells; the form: {len(pb)} people, {len(B)} cells')
if len(pa) != 79 or len(pb) != 79: sys.exit('NOT READ: 79 people are needed on both sides')
only = [k for k in A if k not in B] + [k for k in B if k not in A]
print(f'cells on one side alone: {len(only)}', collections.Counter((k[1], k[2]) for k in only).most_common(4))
fail = lambda x, k: k in x and not x[k]['pass']
ka = [k for k in A if fail(A, k)]; kb = [k for k in B if fail(B, k)]
c1 = [k for k in ka if k[2] == 'C1']; closed = [k for k in c1 if k in B and B[k]['pass']]
opened = [k for k in kb if not fail(A, k)]; shut = [k for k in ka if k in B and B[k]['pass']]
print(f'everyday cells failing: {len(ka)} -> {len(kb)}; closed {len(shut)}, opened {len(opened)}')
r1 = bool(c1) and len(closed) >= 0.8 * len(c1); print(f"1. C1: {len(closed)} of {len(c1)} close ({100 * len(closed) / max(1, len(c1)):.0f} in 100; 80 needed): {'holds' if r1 else 'FAILS'}")
per = collections.defaultdict(set)
for k in opened:
    if k[2] != 'C1': per[(k[1], k[2])].add(k[0])
worst = max((len(v) for v in per.values()), default=0); r2 = worst <= 2 and len(opened) <= 6
print(f"2. opened: {len(opened)} in all (6 allowed), another measure for at most {worst} people in a state (2 allowed): {'holds' if r2 else 'FAILS'}")
for k in opened: print('     ', *k, f"{A[k]['p98']:.2f} -> {B[k]['p98']:.2f}" if k in A else 'new', B[k].get('why', '')[:80])
turn = sorted(((B[k]['mean'] - A[k]['mean'], k[0], k[1], A[k]['mean'], B[k]['mean']) for k in A if k[2] == 'A1' and k[1] in ('idle0', 'idle1') and k in B), reverse=True)
r3 = len(turn) >= 158 and turn[0][0] <= 2.5
print(f"3. the furthest an arm hangs further out: {turn[0][0]:.2f} degrees, {turn[0][1]} in {turn[0][2]} ({len(turn)} read; 2.5 allowed): {'holds' if r3 else 'FAILS'}" if turn else '3. nothing read: FAILS')
for d, p, s, a, b in turn[:6]: print(f'      {p} {s}: {a:.2f} -> {b:.2f} ({d:+.2f})')
left = [k for k in kb if k[2] == 'C1']; print('C1 left:', len(left), collections.Counter(k[0] for k in left).most_common(8))
print('left by measure:', collections.Counter(k[2] for k in kb).most_common(10))
print('RULES 1 TO 3', 'HOLD: the pictures decide' if r1 and r2 and r3 else 'DO NOT ALL HOLD: the form is out')
