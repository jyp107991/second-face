"""read_raise2.py <folder holding raise2_1 .. raise2_4>: raise pick 2 against its rules (raise2.txt). Prints; decides nothing else."""
import sys, json, glob, os, csv, collections, math
D = sys.argv[1]; ARMS = ['NT', 'NTR', 'NTRB']
got = {a: {} for a in ARMS}
for f in glob.glob(os.path.join(D, 'raise2_*', '**', 'motion_gate_raise2_*.json'), recursive=True):
    b = os.path.basename(f)[:-5].split('_')
    if len(b) != 5 or b[4] not in got: continue
    for r in json.load(open(f)):
        if 'measure' in r: got[b[4]][(r['person'], r['state'], r['measure'])] = r
if any(len({k[0] for k in v}) < 79 for v in got.values()): sys.exit('NOT ALL 79 PEOPLE READ: no result yet')
say = lambda ok: 'holds' if ok else 'FAILS'
ang = lambda a, b: math.degrees(math.acos(max(-1.0, min(1.0, sum(x * y for x, y in zip(a, b)) / ((math.hypot(*a) * math.hypot(*b)) or 1)))))
turned = {a: collections.Counter() for a in ARMS}; gun = {a: collections.defaultdict(float) for a in ARMS}; late = {a: {} for a in ARMS}; hand = {a: collections.defaultdict(float) for a in ARMS}; where = {a: collections.Counter() for a in ARMS}
people = {a: set() for a in ARMS}; long = {a: collections.Counter() for a in ARMS}
for f in glob.glob(os.path.join(D, 'raise2_*', '**', 'raise2_*_frames.csv'), recursive=True):
    was = {}
    for r in csv.DictReader(open(f)):
        a, p, n = r['arm'], r['person'].removeprefix('gate_'), int(r['frame']); people[a].add(p)
        arm = [float(r['el_' + c]) - float(r['sh_' + c]) for c in 'xyz']; line = [float(r['gun_' + c]) for c in 'xyz']; hold = float(r['hold']); up = r['now'] == 'rifle_raise'
        hand[a][p] = max(hand[a][p], float(r['off_error']) * 100)
        if up: late[a][p, r['state'], n - 1] = None; long[a][p, r['state']] += 1
        q = was.get((a, p))
        if q and q[0] == n - 1 and q[4] == r['state']:
            t = ang(arm, q[1]); on = 0.001 < hold < 0.999 or 0.001 < q[3] < 0.999 or up
            for lim in (15, 20):
                if t > lim: turned[a]['all', lim] += 1; turned[a]['way', lim] += on
            if t > 20 and on: where[a][r['now']] += 1
            if up: gun[a][p] = max(gun[a][p], ang(line, q[2]))
            if q[5] == 'rifle_raise' and not up: late[a][p] = max(late[a].get(p, 0.0), q[6])   # (how far off the target at the raise's last frame)
        was[a, p] = (n, arm, line, hold, r['state'], r['now'], float(r['aim_off']))
if any(len(v) < 79 for v in people.values()): sys.exit('NOT ALL 79 PEOPLE IN THE FRAMES: no result yet')
print('frames of a raise', {a: sorted(set(v.values())) for a, v in long.items()})
if not all(55 <= n <= 59 for a in ('NTR', 'NTRB') for n in long[a].values()) or not all(33 <= n <= 37 for n in long['NT'].values()): print('THE START IS NOT MENDED, or not in every person: the parts say nothing')
E = got['NT']; print('cells', {a: len(v) for a, v in got.items()}, 'failing', {a: sum(not r['pass'] for r in v.values()) for a, v in got.items()})
mid = lambda v: sorted(v)[len(v) // 2] if v else float('nan')
for a in ('NTRB', 'NTR'):
    T = got[a]; print(f'\n{a} against NT')
    c, e = turned[a], turned['NT']
    if a == 'NTRB': print(f"1. the off arm over 20 degrees a frame on the way into a hold or out of it and in the raise: {e['way', 20]} -> {c['way', 20]}, over 15: {e['way', 15]} -> {c['way', 15]}, over 15 everywhere {e['all', 15]} -> {c['all', 15]}: "
        + say(e['way', 20] > 0 and c['way', 20] <= e['way', 20] / 20 and c['way', 15] <= e['way', 15] and c['all', 15] <= e['all', 15]), dict(where['NT']), '->', dict(where[a]))
    else: print(f"   (the off arm, over 20: {e['way', 20]} -> {c['way', 20]}, {dict(where[a])})")
    print(f"2. the gun's fastest turn in the raise (degrees a frame): the middle person's {mid(gun['NT'].values()):.1f} -> {mid(gun[a].values()):.1f}, the most {max(gun['NT'].values(), default=0):.1f} -> {max(gun[a].values(), default=0):.1f}, people {len(gun[a])}: "
        + say(len(gun[a]) == 79 and mid(gun[a].values()) <= 0.75 * mid(gun['NT'].values()) and max(gun[a].values()) <= 6), sorted(((round(v, 1), p) for p, v in gun[a].items()), reverse=True)[:3])
    L = {p: v for p, v in late[a].items() if isinstance(p, str)}; M = {p: v for p, v in late['NT'].items() if isinstance(p, str)}; bad = [(p, round(v, 1), round(M.get(p, 0), 1)) for p, v in L.items() if v > max(3.0, M.get(p, 0.0))]
    print(f"3. off the target as the raise ends (degrees): the middle person's {mid(M.values()):.1f} -> {mid(L.values()):.1f}, the most {max(M.values(), default=0):.1f} -> {max(L.values(), default=0):.1f}, people {len(L)}: {say(len(L) == 79 and not bad)}", bad[:4])
    keys = [k for k in E if k in T]; cl = [k for k in keys if not E[k]['pass'] and T[k]['pass']]; op = [k for k in keys if E[k]['pass'] and not T[k]['pass']]
    c1c = [k for k in cl if k[2] == 'C1']; c1o = [k for k in op if k[2] == 'C1']; st = collections.Counter(k[1] for k in c1o); other = [k for k in op if k[2] != 'C1']
    print(f'4. C1: closes {len(c1c)} {dict(collections.Counter(k[1] for k in c1c))}, opens {len(c1o)} {[(k[0], k[1], round(T[k]["max"], 2)) for k in c1o]}: {say(len(c1c) >= len(c1o) and max(st.values(), default=0) <= 2)}')
    print(f'5. other measures: closes {len(cl) - len(c1c)}, opens {len(other)} {other}: {say(len(other) <= 3 and not any(k[2] in ("WG1", "WG2") for k in other))}')
    off = [(p, round(v, 1), round(hand['NT'][p], 1)) for p, v in hand[a].items() if v > max(2.0, hand['NT'][p]) + 1e-3]
    print(f'6. the off hand further from its grip than 2 cm and than in NT: {len(off)} {off[:4]}: {say(not off)}')
print('7. the pictures: by eye, before this')
