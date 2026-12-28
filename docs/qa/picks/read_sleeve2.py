# sleeve pick 2's rules 1 to 4 (docs/qa/picks/sleeve2.txt): python3 read_sleeve2.py <the run's test-results folder>
import sys, json, csv, glob, math, collections
D = sys.argv[1]
def table(arm):
    t = {}
    for kind in ('', 'calm_'):
        f = glob.glob(D + '/**/motion_gate_sleeve2_%s%s.json' % (kind, arm), recursive=True); assert len(f) == 1, (kind, arm, f)
        for x in json.load(open(f[0])):
            if 'measure' in x:
                key = (x['person'].replace('gate_', ''), x['state'], x['measure']); assert key not in t, key; t[key] = x
    return t
K, C = table('K'), table('D'); W = 'Sports_Female_02'
print('people', sorted({k[0] for k in K}), 'cells', len(K), len(C), 'only in one:', len(set(K) ^ set(C)))
bad = lambda m, q: {k for k in m if m[k]['pass'] is False and q(k)}
a, b = bad(K, lambda k: k[2] == 'C1'), bad(C, lambda k: k[2] == 'C1')
blow = {k for k in a if k[0] == W and k[1].startswith('combat:strike2')}; hers = {k for k in a if k[0] == W and k[1].startswith('combat:')} - blow; shut = hers - b; opened = b - a
print('1. K fails on her', len(hers), 'closed', len(shut), 'left', sorted((k[1], round(C[k]['p98'], 2)) for k in hers & b), '| opened', sorted((k, round(K[k]['p98'], 2) if k in K else None, round(C[k]['p98'], 2)) for k in opened))
print('   the blow, told only:', [(k[1], round(K[k]['p98'], 2), round(C[k]['p98'], 2)) for k in blow], '| everyday cells of C1 failing: K', len([k for k in a if not k[1].startswith('combat:')]), 'D', len([k for k in b if not k[1].startswith('combat:')]))
print('   ->', 'no reading' if len(hers) < 6 else 'holds' if len(shut) >= len(hers) - 1 and not opened else 'FAILS')
o = bad(C, lambda k: k[2] != 'C1') - bad(K, lambda k: k[2] != 'C1'); s = bad(K, lambda k: k[2] != 'C1') - bad(C, lambda k: k[2] != 'C1')
print('2. other measures opened', sorted(o), 'closed', sorted(s), '->', 'FAILS' if o else 'holds')
deep = [(k, round(K[k]['max'], 2), round(C[k]['max'], 2)) for k in K if k[2] == 'C1' and k in C and C[k]['max'] - K[k]['max'] > .3]
f = glob.glob(D + '/**/sleeve2_frames.csv', recursive=True); assert len(f) == 1, f
steps = {x: collections.defaultdict(list) for x in 'KD'}; last = {}
for r in csv.DictReader(open(f[0])):
    who, t = r['person'], int(r['frame'])
    for side in 'lr':
        d = [float(r['el_%s%s' % (side, c)]) - float(r['up_%s%s' % (side, c)]) for c in 'xyz']; n = math.sqrt(sum(x * x for x in d)) or 1; d = [x / n for x in d]
        key = (r['arm'], who, side); p = last.get(key)
        if p and p[0] == t - 1 and p[2] == r['state']: steps[r['arm']][who].append((math.degrees(math.acos(max(-1, min(1, sum(x * y for x, y in zip(d, p[1])))))), side, r['state'], t))
        last[key] = (t, d, r['state'])
ok = True
for g in (15, 20):
    n = {x: sum(1 for w in steps[x].values() for v in w if v[0] > g) for x in 'KD'}; fine = n['D'] <= n['K'] + max(3, n['K'] / 20); ok &= fine
    print('3. steps over', g, n, 'of', {x: sum(map(len, steps[x].values())) for x in 'KD'}, '' if fine else 'TOO MANY')
for w in sorted(steps['K']):
    m = {x: max(steps[x][w]) for x in 'KD'}; fine = m['D'][0] <= m['K'][0] + 6; ok &= fine
    print('   largest', w, {x: (round(m[x][0], 1),) + m[x][1:3] for x in 'KD'}, '' if fine else 'TOO MUCH')
print('   ->', 'holds' if ok else 'FAILS')
print('4. deeper by more than 3 mm:', deep, '->', 'FAILS' if deep else 'holds')
