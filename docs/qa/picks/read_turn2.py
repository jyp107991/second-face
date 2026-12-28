"""read_turn1.py <folder>...: turn pick 2 by its rules 2, 3 and 4 (docs/qa/picks/turn2.txt). Written before its runs."""
import collections, csv, glob, json, os, sys
cells = {'A': {}, 'H': {}}; steps = {'A': [], 'H': []}; people = {'A': set(), 'H': set()}
for d in sys.argv[1:]:
    for f in glob.glob(os.path.join(d, '**', 'motion_gate_turn2_[0-7]_[AH].json'), recursive=True):
        arm = f[-6]
        for r in json.load(open(f)):
            if isinstance(r, dict) and 'measure' in r: cells[arm][(r['person'], r['state'], r['measure'])] = r; people[arm].add(r['person'])
    for f in glob.glob(os.path.join(d, '**', 'turn2_[0-7]_[AH]_steps.csv'), recursive=True):
        for r in csv.DictReader(open(f)):
            if r['step'] and r['person'] != 'bones counted': steps[r['arm']].append((r['person'], r['state'], float(r['step'])))
A, T = cells['A'], cells['H']; print('people', {k: len(v) for k, v in people.items()}, 'cells', len(A), len(T), 'the same cells', set(A) == set(T))
bad = lambda c: {k for k, r in c.items() if not r['pass']}
fa, ft = bad(A), bad(T); closed, opened = fa - ft, ft - fa; c1 = lambda s: sorted(k for k in s if k[2] == 'C1'); fight = lambda k: k[1].startswith('combat')
show = lambda ks: [f"{p} {s} {m} {A.get((p, s, m), {}).get('p98')} -> {T.get((p, s, m), {}).get('p98')}" for p, s, m in sorted(ks)]
print('failing A', len(fa), 'H', len(ft), '| C1 A', len(c1(fa)), 'H', len(c1(ft)))
print('C1 closed', show(c1(closed))); print('C1 opened', show(c1(opened)))
other = {k for k in opened if k[2] != 'C1'}; print('others closed', show({k for k in closed if k[2] != 'C1'})); print('others opened', show(other))
three = [k for k in A if k[2] == 'C1' and (k[0].replace('gate_', ''), k[1]) in (('cap_MA17k', 'combat:after_throw:club2'), ('Construction_Male_03', 'combat:cover:club2'), ('Construction_Male_06', 'combat:cover:club2'))]
print('the three', show(three), 'failing in A', len([k for k in three if k in fa]), 'left in H', len([k for k in three if k in fa and k in ft]))
r2 = len(three) == 3 and len(c1(ft)) < len(c1(fa)) and 2 * len(c1(opened)) <= len(c1(closed)) and len([k for k in three if k in fa and k in ft]) <= 1
r3 = len(other) <= 2 and not [k for k in other if k[2].startswith('WG')] and len(ft) < len(fa)
r4 = True
for lim in (15, 20):
    a, t = (sum(1 for x in steps[k] if x[2] > lim) for k in 'AH'); print(f'steps over {lim}:', a, t); r4 &= t <= a + max(3, a / 20)
most = {k: collections.defaultdict(float) for k in 'AH'}
for k in 'AH':
    for p, s, v in steps[k]: most[k][p] = max(most[k][p], v)
over = sorted(((round(v - most['A'][p], 1), p, round(v, 1)) for p, v in most['H'].items() if v >= 15 and v - max(most['A'][p], 10) > 6), reverse=True); print('largest step over their own in A by more than 6', over[:8]); r4 &= not over
near = sorted((round(T[k]['p98'], 3), k[0], k[1], round(A[k]['p98'], 3)) for k in T if k[2] == 'C1' and k in A and 0.4 < (T[k]['p98'] or 0) <= 0.5); print('C1 just under its limit in H', near[-6:])
print('RULES', {'2': r2, '3': r3, '4': r4}, 'whole cast' if len(people['A']) == len(people['H']) == 79 else 'NOT THE WHOLE CAST')
