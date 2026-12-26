import csv, sys, statistics as st, glob
f = sys.argv[1] if sys.argv[1].endswith('.csv') else glob.glob(sys.argv[1] + '/**/lying2.csv', recursive=True)[0]
R = list(csv.DictReader(open(f))); P = lambda v, q: sorted(v)[min(len(v) - 1, int(q * len(v)))]
g = {a: [r for r in R if r['arm'] == a] for a in 'AH'}
for a, v in g.items():
    d = [float(r['deepest_cm']) for r in v]; o = [float(r['over_ground_cm']) for r in v]
    print(a, len(v), 'falls: deepest cm median %.2f p95 %.2f max %.2f' % (st.median(d), P(d, .95), max(d)), '| over the ground max %.2f' % max(o), '| hips up max %.1f' % max(float(r['hips_up_cm']) for r in v),
          '| rest s median %.2f' % st.median(float(r['rest_s']) for r in v), 'never', sum(r['quiet'] == '0' for r in v), '| ms median %.2f' % st.median(float(r['fall_ms']) for r in v))
    by = {}
    for r in v: by.setdefault(r['deepest_part'], []).append(float(r['deepest_cm']))
    print('   deepest part:', ', '.join('%s %d (%.1f)' % (k, len(x), st.median(x)) for k, x in sorted(by.items(), key=lambda t: -len(t[1]))))
A, H = g['A'], g['H']; f = lambda v, k: [float(r[k]) for r in v]
if len(A) < 237 or len(H) < 237: print('NOT COMPLETE:', len(A), len(H), 'of 237'); sys.exit(1)
r1 = st.median(f(H, 'deepest_cm')) <= 1.0 and P(f(H, 'deepest_cm'), .95) <= 2.0
r2 = max(f(H, 'over_ground_cm')) <= .5 and max(f(H, 'hips_up_cm')) <= max(f(A, 'hips_up_cm')) + 5 and st.median(f(H, 'rest_s')) <= st.median(f(A, 'rest_s')) + .5 and sum(r['quiet'] == '0' for r in H) <= sum(r['quiet'] == '0' for r in A)
r3 = st.median(f(H, 'fall_ms')) <= st.median(f(A, 'fall_ms')) + 5
print('rule 1', r1, '| rule 2', r2, '| rule 3', r3, '| rule 4 by eye')
for r in sorted(H, key=lambda r: -float(r['deepest_cm']))[:8]: print('  ', r['id'], r['way'], r['deepest_cm'], r['worst_by_part'])
