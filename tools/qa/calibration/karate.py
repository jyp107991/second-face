"""What real fighters do in the two things the motion gate asked of the game's and had no wide enough evidence for: how far the elbow is
bent in a blow (A2), and how long a foot still moves once it is down from a step, and before it lifts into one (F4's frames).

    python3 -I tools/qa/calibration/karate.py <folder of .c3d files> [<out.json>]

Source: Szczesna A, Blaszczyszyn M, Pawlyta M (2021), Optical motion capture dataset of selected techniques in beginner and
advanced Kyokushin karate athletes, Sci Data 8, doi 10.1038/s41597-021-00801-5; data figshare 10.6084/m9.figshare.12315629.v1 (Karate.zip,
file 24601187, CC0), published 2021-01-11, fetched 2026-12-26 in parts by karate_fetch.py: the first session's techniques E01 and E02,
56 takes of 14 people. Which are the hand techniques was read off the motion (the hand passes 5 to 9 m/s, the ankle no more than 4).

Transformations: the marker files' own joint centres (shoulder CLO, elbow HUO, wrist RAO, foot FOO, toe TOO, pelvis PELO, head HEDO) and the heel's and
toe's markers, 200 Hz, millimetres; gaps bridged straight; read at 60 frames a second as the gate reads the game; z up. The measures and
the states' rules are the gate's: measures.py (soles, contacts) and combat_states.py (guard, strike).
"""
import collections, glob, json, os, re, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import c3d

FPS = 60.0
STEP = 0.08          # m between where a foot left and where it came down: a step, not a shuffle
SLIDE = 10.0         # cm/s, F4's line for one frame


def angle(a, b):
    return np.degrees(np.arccos(np.clip(np.sum(a * b, -1) / np.linalg.norm(a, axis=-1) / np.linalg.norm(b, axis=-1), -1, 1)))


def speed(p):
    return np.linalg.norm(np.gradient(p, axis=0), axis=-1) * FPS


def take(path):
    d = c3d.load(path)
    at = {name.split(':')[-1]: i for i, name in enumerate(d['labels'])}
    xyz, t = d['xyz'] / 1000.0, np.arange(d['n']) / d['rate']
    T = np.arange(0, t[-1], 1 / FPS)

    def point(label):
        v = xyz[:, at[label]]; ok = ~np.isnan(v[:, 0])
        if ok.mean() < 0.9: raise ValueError(f'{path}: {label} is missing in {100 * (1 - ok.mean()):.0f} % of the frames')
        return np.stack([np.interp(T, t[ok], v[ok, k]) for k in range(3)], -1)
    return point, len(T)


def arms(point):
    """The working arm, per frame the larger of the two, as the gate judges a fight: A1 from hanging, A2 the elbow's bend; and the hands."""
    down = np.array([0, 0, -1.0]); a1, a2, hands = [], [], []
    for s in 'LR':
        shoulder, elbow, wrist = point(s + 'CLO'), point(s + 'HUO'), point(s + 'RAO')
        a1.append(angle(elbow - shoulder, np.broadcast_to(down, elbow.shape))); a2.append(angle(elbow - shoulder, wrist - elbow)); hands.append(wrist)
    return np.maximum(*a1), np.maximum(*a2), hands


def feet(point):
    """Each foot's heel and ball, rigid on the foot from the frame it stands flat (measures.soles), their heights and speeds, and the spans in which the
    foot is planted (measures.contacts: the lower one under 2.5 cm, the ankle under 1 m/s, 3 frames or more, gaps of 2 joined)."""
    out, lows = {}, []
    for s in 'LR':
        ankle, heel, toe = point(s + 'FOO'), point(s + 'HEE'), point(s + 'TOE')
        axes = [point(s + 'FO' + a) - ankle for a in 'APL']
        R = np.stack([v / np.linalg.norm(v, axis=-1, keepdims=True) for v in axes], -1)
        v = np.linalg.norm(np.gradient(ankle[:, :2], axis=0), axis=-1) * FPS
        still = v < 0.10
        if still.sum() < 5: still = v <= np.percentile(v, 20)
        idx = np.where(still)[0]; pitch = (toe - heel)[idx, 2]; ref = idx[np.argsort(pitch)[len(idx) // 2]]
        fwd = (toe - heel)[ref] * [1, 1, 0]; fwd /= np.linalg.norm(fwd); low = min(heel[ref][2], toe[ref][2])
        h0 = np.array([ankle[ref][0], ankle[ref][1], low]) - 0.04 * fwd; b0 = np.array([toe[ref][0], toe[ref][1], low])
        H = ankle + np.einsum('nij,j->ni', R, R[ref].T @ (h0 - ankle[ref])); B = ankle + np.einsum('nij,j->ni', R, R[ref].T @ (b0 - ankle[ref]))
        out[s] = {'H': H, 'B': B, 'ankle': v}; lows.append(np.minimum(H[:, 2], B[:, 2])[still])
    floor = float(np.median(np.concatenate(lows)))
    for f in out.values():
        f['hh'], f['bh'] = (f['H'][:, 2] - floor) * 100, (f['B'][:, 2] - floor) * 100
        level = lambda p: np.concatenate([[0], np.linalg.norm(np.diff(p[:, :2], axis=0), axis=-1)]) * FPS * 100
        # the point that bears the weight: the ball, the heel while the toes are raised
        f['v'] = np.where(f['hh'] < f['bh'] - 2, level(f['H']), level(f['B']))
        on = (np.minimum(f['hh'], f['bh']) < 2.5) & (f['ankle'] < 1.0); spans = []; i = 0
        while i < len(on):
            j = i
            while j < len(on) and on[j]: j += 1
            if j > i:
                if spans and i - spans[-1][1] <= 2: spans[-1][1] = j
                else: spans.append([i, j])
            i = max(j, i + 1)
        f['planted'] = [(a, b) for a, b in spans if b - a >= 3]
    return out


def steps(foot, landing, lifting):
    """For every span of a third of a second or more in which the foot comes to rest: the frames over F4's line after it lands from a step, and
    before it lifts into one, with the way it goes in them (cm)."""
    sp = foot['planted']
    for i, (a, b) in enumerate(sp):
        if b - a < 20: continue
        v = foot['v'][a:b]
        if np.median(v[len(v) // 4:3 * len(v) // 4]) > 5: continue   # slid or turned on purpose: says nothing of landing
        rest = np.where(v < SLIDE)[0]
        # a step: it left the floor in between (its lower point over the planted 2.5 cm) and came down elsewhere
        low = np.minimum(foot['hh'], foot['bh'])
        step = lambda x, y: low[y + 1:x].max(initial=-9) >= 2.5 and np.linalg.norm(foot['B'][x, :2] - foot['B'][y, :2]) > STEP
        if i > 0 and step(a, sp[i - 1][1] - 1): landing.append((int(rest[0]), float(v[:rest[0]].sum() / FPS)))
        if i + 1 < len(sp) and step(sp[i + 1][0], b - 1): lifting.append((int(len(v) - 1 - rest[-1]), float(v[rest[-1] + 1:].sum() / FPS)))


def five(x):
    x = np.asarray(x, float)
    return {'p2': round(float(np.percentile(x, 2)), 1), 'p50': round(float(np.percentile(x, 50)), 1), 'p98': round(float(np.percentile(x, 98)), 1),
            'min': round(float(x.min()), 1), 'max': round(float(x.max()), 1), 'n': int(len(x))}


def main():
    files = sorted(glob.glob(os.path.join(sys.argv[1], '*.c3d')))
    if not files: sys.exit(f'no .c3d files in {sys.argv[1]}')
    frames = {k: collections.defaultdict(list) for k in ('strike', 'guard', 'whole blow')}
    landing, lifting, who_steps = [], [], collections.Counter()
    for path in files:
        who = re.search(r'B\d{4}', path)[0]
        point, n = take(path)
        a1, a2, hands = arms(point); foot = feet(point)
        hip, head = point('PELO')[:, 2], point('HEDO'); h0 = np.percentile(hip, 90)
        fast = np.maximum(*[speed(h) for h in hands])
        both = np.all([np.minimum(foot[s]['hh'], foot[s]['bh']) < 3.0 for s in 'LR'], axis=0)
        up = np.all([(h[:, 2] >= head[:, 2] - 0.30) & (np.linalg.norm((h - head)[:, :2], axis=-1) <= 0.40) for h in hands], axis=0)
        # the whole blow: half a second each side of each peak of the hand over 4 m/s, what the gate's state of a blow holds
        blow, peaks = np.zeros(n, bool), []
        for i in np.argsort(-fast):
            if fast[i] < 4: break
            if all(abs(i - j) > 45 for j in peaks): peaks.append(int(i)); blow[max(0, i - 30):i + 31] = True
        for k, m in (('strike', (hip >= 0.75 * h0) & (fast > 2) & both), ('guard', (hip >= 0.85 * h0) & up & (fast < 1) & both), ('whole blow', blow & (hip >= 0.75 * h0))):
            if m.any(): frames[k][who].append(np.stack([a1[m], a2[m]], -1))
        before = len(landing)
        for s in 'LR': steps(foot[s], landing, lifting)
        who_steps[who] += len(landing) - before
    res = {'takes': len(files), 'people': len({re.search(r'B\d{4}', p)[0] for p in files}), 'states': {}}
    for k, people in frames.items():
        each = {w: np.concatenate(v) for w, v in people.items()}; x = np.concatenate(list(each.values()))
        res['states'][k] = {'people': len(each), 'A1': five(x[:, 0]), 'A2': five(x[:, 1]),
                            'people whose own p98 of A2 is over 140.5': int(sum(np.percentile(v[:, 1], 98) > 140.5 for v in each.values() if len(v) >= 20)),
                            'people whose own p98 of A1 is over 88.5': int(sum(np.percentile(v[:, 0], 98) > 88.5 for v in each.values() if len(v) >= 20))}
    for k, d in (('landing', landing), ('lifting', lifting)):
        f, cm = np.array([x[0] for x in d]), np.array([x[1] for x in d])
        res[k] = {'n': len(d), 'frames of a sixtieth over 10 cm/s': {f'p{q}': float(np.percentile(f, q)) for q in (10, 25, 50, 75, 90, 98)},
                  'cm gone in them': {f'p{q}': round(float(np.percentile(cm, q)), 1) for q in (50, 90, 98)}}
    res['landings a person'] = dict(sorted(who_steps.items()))
    text = json.dumps(res, indent=1)
    print(text)
    if len(sys.argv) > 2: open(sys.argv[2], 'w').write(text + '\n')


if __name__ == '__main__':
    main()
