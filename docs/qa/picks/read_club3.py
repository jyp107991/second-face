"""read_club3.py <folder holding club3_1 .. club3_3>: club pick 3 against its rules (club3.txt), the men alone. Prints; decides nothing else."""
import sys, json, glob, os, collections, csv, statistics as st
D = sys.argv[1]; ARMS = ['A', 'U', 'UT', 'A2']; got = {a: {} for a in ARMS}; parts = collections.Counter()
for f in glob.glob(os.path.join(D, 'club3_*', '**', 'motion_gate_club3_*.json'), recursive=True):
    n = os.path.basename(f)[:-5].split('_')
    if len(n) != 5 or n[4] not in got: continue
    for r in json.load(open(f)):
        if 'measure' in r: got[n[4]][(r['person'], r['state'], r['measure'])] = (r['pass'], r.get('p98'))
    parts[n[4]] += 1
A = got['A']; noise = {k for k in A if k in got['A2'] and A[k][0] != got['A2'][k][0]}
if min(parts[a] for a in ARMS) < 3 or len({k[0] for k in A}) < 54: print('NOT A VERDICT: parts missing')
print('parts read', dict(parts), 'people', len({k[0] for k in A}), 'failing', {a: sum(not v[0] for v in x.values()) for a, x in got.items()}, '; A and A2 differ on (left out)', len(noise))
cover = [k for k in A if k[1:] == ('combat:cover:club2', 'C1') and not A[k][0] and k not in noise]
up = lambda x: sum(not v[0] for k, v in x.items() if k[1:] == ('combat:cover_up:club2', 'C1') and k not in noise)
for a in ('U', 'UT'):
    x = got[a]; keys = [k for k in A if k in x and k not in noise]
    if not x: continue
    closed = [k for k in keys if not A[k][0] and x[k][0]]; opened = [k for k in keys if A[k][0] and not x[k][0]]
    c1 = sum(x[k][0] for k in cover if k in x); per = collections.Counter(k[1:] for k in opened)
    print(f"\n{a}: closes {len(closed)}, opens {len(opened)}")
    rise = [k for k in A if k[1:] == ('combat:cover_up:club2', 'C1') and not A[k][0] and k not in noise]; u1 = sum(x[k][0] for k in rise if k in x)
    print(f"  1. cover_up:club2 C1 closed {u1} of {len(rise)}: {'holds' if rise and u1 >= .75 * len(rise) else 'FAILS'}")
    print(f"  2. most opened in one state and measure {per.most_common(3)}: {'holds' if len(closed) >= 5 * len(opened) and max(per.values(), default=0) <= 2 and not any(k[1] == 'combat:ready:club2' for k in opened) else 'FAILS'}")
    down = lambda y: sum(not v[0] for k, v in y.items() if k[1:] == ('combat:cover:club2', 'C1') and k not in noise)
    print(f"  3. cover:club2 C1 failing {down(x)} against {down(A)} (closed {c1} of {len(cover)}): {'holds' if down(x) <= down(A) else 'FAILS'}")
    for n, l in (('closed', closed), ('opened', opened)): print(f'  {n}:', dict(collections.Counter(f'{k[2]} {k[1][7:]}' for k in l)))
# what the frames say: where in the rise the arms are in, which arm, how high the hips are and how far the trunk leans then
rows = [r for f in glob.glob(os.path.join(D, 'club3_*', '**', 'club3_*_frames.csv'), recursive=True) for r in csv.DictReader(open(f))]
for a in ARMS:
    for s in ('combat:ready:club2', 'combat:cover:club2', 'combat:cover_up:club2'):
        q = [r for r in rows if r['arm'] == a and r['state'] == s]
        if not q: continue
        h = sorted(float(r['hips']) for r in q); bad = [r for r in q if r['c1'] and float(r['c1']) > .5]
        m = lambda k: f"{st.median(float(r[k]) for r in bad):.2f}" if bad else '-'
        print(f"{a:3}{s:24} hips {h[len(h)//50]:.3f} {st.median(h):.3f} {h[-1-len(h)//50]:.3f}; readings over 0.5 cm {len(bad)} of {sum(bool(r['c1']) for r in q)}: hips {m('hips')} lean {m('lean')} deepR {m('deepR')} deepL {m('deepL')}", dict(collections.Counter(r['current'] for r in bad).most_common(3)))
