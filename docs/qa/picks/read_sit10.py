"""read_sit10.py <folder> [<folder> ...]: sit pick 10's rules 1 to 5, 7, 11 and 12 (sit10.txt), read once when all eight parts have ended. Rules 0, 6, 9 and 13 are the pictures', looked at before any count; 8 is read by SitSevenDepth, 10 from sit10_wrists.csv.
Written 2026-12-28 while no part of it had been sent."""
import sys, os, json, csv, re, glob, collections
sys.stdout.reconfigure(encoding='utf-8')
here = os.path.dirname(os.path.abspath(__file__)); core = open(os.path.join(here, '../../../unity/Assets/SecondFace/Core/World/Sitting.cs'), encoding='utf-8').read()
fit = open(os.path.join(here, '../../../unity/Assets/SecondFace/Game/Play/SeatFit.cs'), encoding='utf-8').read()
DEPTH = {a: float(b) for a, b in re.findall(r'\b([A-Za-z]+_[A-Za-z0-9_]+):(\d+\.\d)', core)}
def pelvis(who): return min(15.0, max(5.5, DEPTH[who] - 1.5)) if who in DEPTH else 10.0
# where over the seat this body's pelvis is meant to be: SeatFit's own Along, 10 cm behind the body's place on a chair, at it on a stool (sit1.txt, rule 4's note)
ALONG = {top: float(re.search(r'void On%s\(Animator a\) => On\(a, Sitting\.%sTop, (-?[0-9.]+)f\)' % (k, k), fit).group(1)) * 100 for k, top in (('Chair', '0.48'), ('Stool', '0.44'))}
files = sorted({f for d in sys.argv[1:] for f in glob.glob(os.path.join(d, '**', 'motion_gate_sit10_*'), recursive=True)})
jsons = [f for f in files if re.search(r'motion_gate_sit10_\d\.json$', f)]; seats = [f for f in files if re.search(r'motion_gate_sit10_\d_seat\.csv$', f)]
print(len(jsons), 'measured parts,', len(seats), 'records of the joints')
if len(jsons) != 8 or len(seats) != 8: sys.exit('all eight parts are read together, once')

cells = [r for f in jsons for r in json.load(open(f, encoding='utf-8')) if 'measure' in r]
mine = [r for r in cells if r['state'].startswith(('sit_chair:', 'sit_stool:'))]
people = sorted({r['person'].replace('gate_', '') for r in mine}); states = sorted({r['state'] for r in mine})
print(len(people), 'people,', len(states), 'states:', ' '.join(states)); print(len(mine), 'cells of the seat,', len(cells) - len(mine), 'others in the files (not read)')
FEET = ('F1', 'F2', 'F4'); bad = [r for r in mine if not r['pass']]
way = lambda r: r['state'].split(':')[1] != 'after'
two = [r for r in bad if r['measure'].split('_')[0] in FEET and way(r)]
rest = [r for r in bad if r not in two]; others = [r for r in mine if not (r['measure'].split('_')[0] in FEET and way(r))]

# the joints: person -> seat -> [(frame, stage, in, joint -> (x, y, z))], in the order of the frames
T = collections.defaultdict(lambda: collections.defaultdict(dict))
for f in seats:
    for r in csv.DictReader(open(f, encoding='utf-8')):
        k = T[r['person'].replace('gate_', '')][r['seat']].setdefault(int(r['frame']), [r['stage'], float(r['in']), {}])
        k[2][r['joint']] = (float(r['x_cm']), float(r['y_cm']), float(r['z_cm']))
def far(a, b): return sum((p - q) ** 2 for p, q in zip(a, b)) ** .5
r1, r4h, r4p, r4a, r5s, r5v = [], [], [], [], [], []; worst = collections.defaultdict(float); read = 0
for who, by in sorted(T.items()):
    if len(by) != 2: r1.append((who, 'seats read: %d' % len(by)))
    for top, F in sorted(by.items()):
        read += 1; fr = sorted(F); st = [F[f][0] for f in fr]
        if 'Seated' not in st or 'Up' not in st or 'Down' not in st: r1.append((who, top, 'not every stage was reached')); continue
        a, s, u = st.index('Down'), st.index('Seated'), st.index('Up'); back = next((i for i in range(u, len(fr)) if st[i] == 'None'), None)
        if back is None: r1.append((who, top, 'never stood again')); continue
        # rule 1: by the frames, a sixtieth of a second each: from the first of the steps round to the first seated, from the first of the way up to the first standing
        first = next((i for i in range(a) if st[i] == 'Round'), None)
        if first is None: r1.append((who, top, 'the first frame of the steps round is missing')); continue
        took, rise = (fr[s] - fr[first]) / 60, (fr[back] - fr[u]) / 60
        worst['seated after, s'] = max(worst['seated after, s'], took); worst['up after, s'] = max(worst['up after, s'], rise)
        if took > 5 or rise > 5: r1.append((who, top, round(took, 2), round(rise, 2)))
        # rule 4: the state 'still': from half a second after the seat is reached, eight seconds
        want = float(top) * 100 + pelvis(who) + (0.5 if float(top) >= 0.48 else 0)
        still = [F[fr[i]][2]['Hips'] for i in range(s, u) if 30 <= fr[i] - fr[s] <= 510]
        if not still: r4h.append((who, top, 'no still frame')); continue
        h = max(abs(p[1] - want) for p in still); m = max(((p[0]) ** 2 + (p[2] - (30 - ALONG[top])) ** 2) ** .5 for p in still)
        worst['pelvis height off, cm'] = max(worst['pelvis height off, cm'], h); worst['pelvis off the middle, cm'] = max(worst['pelvis off the middle, cm'], m)
        if h > 1: r4h.append((who, top, round(h, 2)))
        if m > 1.5: r4p.append((who, top, round(m, 2)))
        for j in ('LeftFoot', 'RightFoot'):
            P = [F[fr[i]][2][j] for i in range(a, back)]; d = max(far(P[0], p) for p in P); worst['ankle, cm'] = max(worst['ankle, cm'], d)
            if d > 1: r4a.append((who, top, j, round(d, 2)))
        # rule 5: the frame either side of each seam, one apart; and the pelvis on the way
        for name, i in (('down begins', a), ('seated', s), ('up begins', u), ('stands', back)):
            if i == 0 or fr[i] - fr[i - 1] != 1: r5s.append((who, top, name, 'the frame before it is missing')); continue
            for j, p in F[fr[i]][2].items():
                if j in ('LeftFoot', 'RightFoot'): continue
                d = far(p, F[fr[i - 1]][2][j]); worst['seam, cm'] = max(worst['seam, cm'], d)
                if d > 3: r5s.append((who, top, name, j, round(d, 2)))
        for lo, hi in ((a, s), (u, back)):
            for i in range(lo + 1, hi + 1):
                n = fr[i] - fr[i - 1]; v = far(F[fr[i]][2]['Hips'], F[fr[i - 1]][2]['Hips']) * 60 / 100 / n; worst['pelvis, m/s'] = max(worst['pelvis, m/s'], v)
                if v > 1: r5v.append((who, top, st[i], round(v, 2)))
def say(n, ok, what, rows, most=12):
    print(('RULE %s HOLDS: ' if ok else 'RULE %s FAILS: ') % n + what)
    for r in rows[:most]: print('    ', r)
    if len(rows) > most: print('     and', len(rows) - most, 'more')
print(read, 'sittings of', len(T), 'people read;', '; '.join('%s: %.2f' % x for x in worst.items()))
if read != 2 * len(people): print('  NOT ALL READ: %d people measured' % len(people))
say(1, not r1 and read == 2 * len(people), 'seated and standing again within 5 s each', r1)
say(2, not two, '%d of the feet\'s cells fail on the way and seated' % len(two), [(r['person'], r['state'], r['measure'], r['why']) for r in two])
say(3, len(rest) * 50 <= len(others), '%d of %d other cells fail (%d may)' % (len(rest), len(others), len(others) // 50), [(r['person'], r['state'], r['measure'], r['p98'], r['why']) for r in rest], 200)
say(4, not (r4h or r4p or r4a), '%d heights, %d places, %d ankles past their lines' % (len(r4h), len(r4p), len(r4a)), r4h + r4p + r4a)
say(5, not (r5s or r5v), '%d joints jump at a seam, %d frames of the pelvis too fast' % (len(r5s), len(r5v)), r5s + r5v)
hands = [r for r in mine if r['measure'] == 'A4']; wh = lambda k: [r for r in hands if r['state'].split(':')[1].startswith(k)]
hs, hl = wh('still'), wh('look'); fs, fl = [r for r in hs if not r['pass']], [r for r in hl if not r['pass']]
if len(hs) != 2 * len(people): print('  RULE 7: %d hands\' cells in still, %d expected' % (len(hs), 2 * len(people)))
say(7, not fs and len(hs) == 2 * len(people) and len(fl) * 50 <= len(hl), '%d of %d cells of the hands fail in still, %d of %d in look; the worst 98th %.2f cm' % (len(fs), len(hs), len(fl), len(hl), max((r['p98'] for r in hs + hl), default=-1)), [(r['person'], r['state'], r['p98'], r['why']) for r in fs + fl])
print('by measure and state:', dict(collections.Counter((r['measure'], r['state'].split(':')[1]) for r in bad).most_common(20)))
for n, m, word in ((11, 'T4', 'the trunk over the thighs'), (12, 'A1', "the upper arm's hang")):
    mm = [r for r in mine if r['measure'] == m]; ws = [r for r in mm if r['state'].endswith(':still')]; wl = [r for r in mm if ':look' in r['state']]
    fs, fl = [r for r in ws if not r['pass']], [r for r in wl if not r['pass']]
    say(n, len(ws) == 2 * len(people) and not fs and (len(fl) == 0 if m == 'T4' else len(fl) * 50 <= len(wl)), '%s: %d of %d still cells fail, %d of %d looking' % (word, len(fs), len(ws), len(fl), len(wl)), [(r['person'], r['state'], round(r['p2'], 1), round(r['p98'], 1), r['why']) for r in fs + fl])
# (rule 16: the head's three measures in the seated states)
bad = []; n = 0
for f in jsons:
    for r in json.load(open(f)):
        if r.get('measure') in ('H1', 'H2', 'H3') and r['state'].startswith('sit_'):
            n += 1
            if not r['pass']: bad.append((r['person'], r['state'], r['measure'], r['p2'], r['p98']))
print('rule 16: H1, H2 and H3:', n, 'cells,', len(bad), 'fail', bad[:12])
