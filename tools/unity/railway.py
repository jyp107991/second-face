#!/usr/bin/env python3
"""The railway's last leg, up the mountain (docs/qa/v1.md V132): its line and its level together.

A way's height follows the ground under it, which a road or a track can live with and a railway cannot: laid nearly
straight, the leg climbed 37 in 100 along 55 metres. Here it is laid as a line is surveyed: the cheapest way over the
game's own ground (a port of Core TerrainGen.Natural and Pad) that never climbs by more than GRADE, held off the ground by
no more than LIMIT metres of cutting or bank, bends no tighter than its headings allow (a sixteenth of a turn in some
80 m), crosses a road at the road's own height and keeps clear of the places, the ruins and the water.

  python3 tools/unity/railway.py            writes tools/unity/railway.json (points: x, z, level), which world.py reads
  python3 tools/unity/railway.py --check    says how the written line lies and fails if it breaks a rule

It needs the world's files as world.py wrote them (their ground does not depend on the line). numpy only.
"""
import json, math, os, sys
import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
WORLD = os.path.join(ROOT, 'unity', 'Assets', 'StreamingAssets', 'world')
OUT = os.path.join(ROOT, 'tools', 'unity', 'railway.json')
GRADE, LIMIT, CELL, SEED = 0.07, 9.0, 40.0, 1909
F = np.float32


# --- the game's ground ------------------------------------------------------------------------------------------
class NetRandom:
    """System.Random with a seed (the Knuth generator .NET keeps for seeded ones): the noise's permutations."""
    M = 2147483647

    def __init__(self, seed):
        a = [0] * 56
        mj = 161803398 - abs(seed)
        a[55] = mj
        mk = 1
        for i in range(1, 55):
            ii = (21 * i) % 55
            a[ii] = mk
            mk = mj - mk
            if mk < 0: mk += self.M
            mj = a[ii]
        for _ in range(4):
            for i in range(1, 56):
                n = i + 30
                if n >= 55: n -= 55
                a[i] = (a[i] - a[1 + n] + 2 ** 31) % 2 ** 32 - 2 ** 31
                if a[i] < 0: a[i] += self.M
        self.a, self.i, self.p = a, 0, 21

    def below(self, top):
        self.i = self.i + 1 if self.i < 55 else 1
        self.p = self.p + 1 if self.p < 55 else 1
        r = self.a[self.i] - self.a[self.p]
        if r == self.M: r -= 1
        if r < 0: r += self.M
        self.a[self.i] = r
        return int(r * (1.0 / self.M) * top)


_perms = {}


def perm(seed):
    if seed not in _perms:
        r, a = NetRandom(seed), list(range(256))
        for i in range(255, 0, -1):
            j = r.below(i + 1)
            a[i], a[j] = a[j], a[i]
        _perms[seed] = np.array(a + a)
    return _perms[seed]


def _grad(h, x, y):
    return np.choose(h & 7, [x + y, -x + y, x - y, -x - y, x, -x, y, -y])


def perlin(x, y, seed):
    p = perm(seed)
    x, y = np.asarray(x, F), np.asarray(y, F)
    xi, yi = np.floor(x).astype(int), np.floor(y).astype(int)
    xf, yf = (x - xi).astype(F), (y - yi).astype(F)
    X, Y = xi & 255, yi & 255
    fade = lambda t: t * t * t * (t * (t * 6 - 15) + 10)
    u, v = fade(xf), fade(yf)
    a, b = _grad(p[p[X] + Y], xf, yf), _grad(p[p[X] + Y + 1], xf, yf - 1)
    x1 = a + u * (_grad(p[p[X + 1] + Y], xf - 1, yf) - a)
    x2 = b + u * (_grad(p[p[X + 1] + Y + 1], xf - 1, yf - 1) - b)
    return x1 + v * (x2 - x1)


def fbm(x, y, seed, octaves):
    s, amp, norm, f = 0, 1.0, 0, 1.0
    for i in range(octaves):
        s = s + amp * perlin(x * F(f), y * F(f), seed + i * 101)
        norm += amp; amp *= 0.5; f *= 2
    return s / norm


def ridged(x, y, seed, octaves):
    s, amp, norm, f = 0, 1.0, 0, 1.0
    for i in range(octaves):
        n = 1 - np.abs(perlin(x * F(f), y * F(f), seed + 7 + i * 131))
        s = s + amp * n * n
        norm += amp; amp *= 0.5; f *= 2
    return s / norm


def _grid(name):
    b = open(os.path.join(WORLD, name), 'rb').read()
    w, h, metres = np.frombuffer(b, '<i4', 3, 8)
    return np.frombuffer(b, '<u2', offset=20).reshape(h, w, 4).astype(F) / F(65535), metres


def _bilinear(grid, metres, x, z):
    fx, fz = np.asarray(x, F) / F(metres), np.asarray(z, F) / F(metres)
    i, j = np.floor(fx).astype(int), np.floor(fz).astype(int)
    tx, tz = (fx - i)[..., None], (fz - j)[..., None]
    H, W = grid.shape[:2]
    g = lambda a, b: grid[np.clip(b, 0, H - 1), np.clip(a, 0, W - 1)]
    return (g(i, j) * (1 - tx) + g(i + 1, j) * tx) * (1 - tz) + (g(i, j + 1) * (1 - tx) + g(i + 1, j + 1) * tx) * tz


def smooth(t):
    t = np.clip(t, 0, 1)
    return t * t * (3 - 2 * t)


class Ground:
    def __init__(self):
        self.control, self.cm = _grid('control.bin')
        self.style, self.sm = _grid('style.bin')
        doc = json.load(open(os.path.join(WORLD, 'places.json')))
        self.world = doc['world']
        self.ways = json.load(open(os.path.join(WORLD, 'roads.json')))
        self.places = [p for p in doc['places'].values() if not p.get('offshore')]
        self.pads = [(p, *self._pad(p)) for p in self.places]

    def water(self, x, z):
        return _bilinear(self.control, self.cm, x, z)[..., 3]

    def natural(self, x, z):
        """Core TerrainGen.Natural."""
        x, z = np.asarray(x, F), np.asarray(z, F)
        c, s = _bilinear(self.control, self.cm, x, z), _bilinear(self.style, self.sm, x, z)
        rough = c[..., 1]
        h = self.world['floor'] + c[..., 0] * self.world['span'] + rough * 120 * fbm(x / 900, z / 900, SEED, 6)
        h = h + np.where(s[..., 1] > .001, s[..., 1] * (110 * ridged(x / 600, z / 600, SEED + 11, 4) + 25 * ridged(x / 130, z / 130, SEED + 12, 3)), 0)
        h = h + np.where(s[..., 0] > .001, s[..., 0] * 5 * ridged(x / 55, z / 140, SEED + 13, 2), 0)
        h = h + np.where(s[..., 2] > .001, s[..., 2] * 22 * smooth((fbm(x / 800, z / 800, SEED + 14, 3) - .22) / .035), 0)
        k = fbm(x / 260, z / 260, SEED + 15, 2)
        h = h - np.where((s[..., 3] > .001) & (k > .3), s[..., 3] * (k - .3) * 90, 0)
        return (h + (.25 + rough) * .6 * fbm(x / 14, z / 14, SEED + 16, 2)).astype(float)

    def _pad(self, p):
        """Core TerrainGen.Pad: a place's level, and how far its ground takes to meet the land."""
        (cx, cz), (w, d) = p['centre'], p['size']
        a, b = np.meshgrid(np.arange(-2, 3), np.arange(-2, 3), indexing='ij')
        level = max(self.world['sea'] + 1, float(self.natural(cx + a * w / 4.5, cz + b * d / 4.5).mean()) + .3)
        t = np.arange(24) / 24 * 2 * np.pi
        worst = np.abs(self.natural(cx + np.cos(t) * (w / 2 + 24), cz + np.sin(t) * (d / 2 + 24)) - level).max()
        return level, float(np.clip(worst * 1.45, 24, 160))

    def pad_at(self, x, z):
        """How far a place's own ground has taken over at a point (0..1), and its level there."""
        share, own = np.zeros(np.shape(x)), np.zeros(np.shape(x))
        for p, level, falloff in self.pads:
            d = np.hypot(np.maximum(0, np.abs(x - p['centre'][0]) - p['size'][0] / 2), np.maximum(0, np.abs(z - p['centre'][1]) - p['size'][1] / 2))
            w = 1 - smooth(d / falloff)
            own, share = np.where(w > share, level, own), np.maximum(w, share)
        return share, own

    def padded(self, x, z):
        """The natural ground with the places' pads on it."""
        x, z = np.asarray(x, float), np.asarray(z, float)
        h = self.natural(x, z)
        for p, level, falloff in self.pads:
            d = np.hypot(np.maximum(0, np.abs(x - p['centre'][0]) - p['size'][0] / 2), np.maximum(0, np.abs(z - p['centre'][1]) - p['size'][1] / 2))
            h = h + (level - h) * (1 - smooth(d / falloff))
        return h


def off(pts, x, z):
    """The distance of points to a polyline."""
    pts, D = np.array(pts, float), np.full(np.shape(x), 1e9)
    for a, b in zip(pts[:-1], pts[1:]):
        if max(a[0], b[0]) < np.min(x) - 200 or min(a[0], b[0]) > np.max(x) + 200 or max(a[1], b[1]) < np.min(z) - 200 or min(a[1], b[1]) > np.max(z) + 200: continue
        v = b - a
        t = np.clip(((x - a[0]) * v[0] + (z - a[1]) * v[1]) / ((v ** 2).sum() or 1), 0, 1)
        D = np.minimum(D, np.hypot(x - a[0] - t * v[0], z - a[1] - t * v[1]))
    return D


# --- the search ---------------------------------------------------------------------------------------------------
MOVES = [(2, 0), (2, 1), (2, 2), (1, 2), (0, 2), (-1, 2), (-2, 2), (-2, 1), (-2, 0), (-2, -1), (-2, -2), (-1, -2), (0, -2), (1, -2), (2, -2), (2, -1)]
OFFS = np.arange(-LIMIT, LIMIT + .1, 1.5)   # how far the line may lie over the ground at a node


def survey(g, a, b, came, roads, rivers):
    """The cheapest line from a to b (value iteration over node, heading and height over the ground)."""
    x0, z0 = min(a[0], b[0]) - 1600, min(a[1], b[1]) - 1600
    x0 += (a[0] - x0) % CELL; z0 += (a[1] - z0) % CELL
    W, H = int((max(a[0], b[0]) + 1600 - x0) / CELL), int((max(a[1], b[1]) + 1600 - z0) / CELL)
    f, n, pad = 10.0, int(CELL / 10), 4
    gx, gz = np.meshgrid(x0 + np.arange((W + 2 * pad) * n) * f - pad * CELL, z0 + np.arange((H + 2 * pad) * n) * f - pad * CELL, indexing='ij')
    fine = g.padded(gx, gz)
    k = np.exp(-.5 * (np.arange(-3, 4) * f / 12) ** 2); k /= k.sum()
    for ax in (0, 1): fine = np.apply_along_axis(lambda v: np.convolve(np.pad(v, 3, 'edge'), k, 'valid'), ax, fine)
    dear, level = np.zeros(gx.shape, F), np.zeros(gx.shape, bool)   # what the ground costs; where a road wants the line at its own height
    for p in g.places:
        if min(math.dist(p['centre'], a), math.dist(p['centre'], b)) < 60: continue   # the two stops themselves
        d = np.hypot(np.maximum(0, np.abs(gx - p['centre'][0]) - p['size'][0] / 2), np.maximum(0, np.abs(gz - p['centre'][1]) - p['size'][1] / 2))
        dear[d < 80] = 1e5
    ends = np.minimum(np.hypot(gx - a[0], gz - a[1]), np.hypot(gx - b[0], gz - b[1])) < 220   # the roads meet at the stops
    for r in roads:
        near = off(r['points'], gx, gz) < 30
        dear += np.where(near & ~ends, 3, 0).astype(F); level |= near & ~ends
    for r in rivers: dear += np.where(off(r['points'], gx, gz) < r['width'] / 2 + 40, 40, 0).astype(F)

    def at(A, ox, oz):
        i, j = pad * n + int(round(ox * n)), pad * n + int(round(oz * n))
        return A[i:i + W * n:n, j:j + H * n:n]
    h0, Q, cost = at(fine, 0, 0), 8, []
    for dx, dz in MOVES:
        L, h1 = math.hypot(dx, dz) * CELL, at(fine, dx, dz)
        along = [(q / Q, at(fine, dx * q / Q, dz * q / Q) - (h0 * (1 - q / Q) + h1 * q / Q), at(dear, dx * q / Q, dz * q / Q), at(level, dx * q / Q, dz * q / Q)) for q in range(1, Q + 1)]
        c = np.empty((len(OFFS), len(OFFS), W, H), F)
        for i, oa in enumerate(OFFS):
            for j, ob in enumerate(OFFS):
                grade, w = np.abs(h1 + ob - h0 - oa) / L, np.zeros((W, H))
                for u, bump, d, road in along:
                    v = np.abs(bump - (oa * (1 - u) + ob * u))
                    w += (v / 3) ** 2 + np.where(v > LIMIT, 50, 0) + d + np.where(road, 8 * v, 0)
                c[i, j] = np.where(grade <= GRADE, L * (1 + w / Q + .3 * (grade / GRADE) ** 2), np.inf)
        cost.append(c)
    node = lambda p: (int(round((p[0] - x0) / CELL)), int(round((p[1] - z0) / CELL)))
    (si, sj), (ti, tj), flat = node(a), node(b), int(np.argmin(np.abs(OFFS)))
    D = np.full((16, len(OFFS), W, H), np.inf, F)
    heading = int(np.argmax([(came[0] * p + came[1] * q) / math.hypot(p, q) for p, q in MOVES]))
    for q in (-1, 0, 1): D[(heading + q) % 16, flat, si, sj] = 0
    start = D.copy()

    def step(r):
        turned = np.minimum(D[r], np.minimum(D[(r - 1) % 16], D[(r + 1) % 16]) + 6)
        V, (dx, dz), Y = (turned[:, None] + cost[r]).min(0), MOVES[r], np.full((len(OFFS), W, H), np.inf, F)
        i0, i1, j0, j1 = max(0, -dx), min(W, W - dx), max(0, -dz), min(H, H - dz)
        Y[:, i0 + dx:i1 + dx, j0 + dz:j1 + dz] = V[:, i0:i1, j0:j1]
        return Y
    while True:
        N = np.minimum(np.stack([step(r) for r in range(16)]), D)
        if np.array_equal(N, D): break
        D = N
    r = int(D[:, flat, ti, tj].argmin())
    if not np.isfinite(D[r, flat, ti, tj]): raise SystemExit('no line keeps the rules')
    o, i, j, way = flat, ti, tj, [(b[0], b[1], h0[ti, tj])]
    while start[r, o, i, j] != 0:
        i, j = i - MOVES[r][0], j - MOVES[r][1]
        _, r, o = min((D[q % 16, p, i, j] + (0 if q == r else 6) + cost[r][p, o, i, j], q % 16, p) for q in (r - 1, r, r + 1) for p in range(len(OFFS)))
        way.append((x0 + i * CELL, z0 + j * CELL, h0[i, j] + OFFS[o]))
    way = np.array(way[::-1], float)
    way[0, :2], way[-1, :2] = a, b
    return way


def rounded(way, times=2):
    """The corners taken off (Chaikin), the ends kept."""
    for _ in range(times):
        a, b = way[:-1], way[1:]
        way = np.vstack([way[:1], np.stack([a * .75 + b * .25, a * .25 + b * .75], 1).reshape(-1, 3)[1:-1], way[-1:]])
    return way


def levelled(g, way, pace=10.0, rise=0.1):
    """The finished line's height, every ten metres: as near the ground as GRADE lets it, and at a place's own level where
    its ground begins (the place's ground is laid over the line's). Then eased over fifty metres, as rails are."""
    S = np.r_[0, np.cumsum(np.hypot(*np.diff(way[:, :2], axis=0).T))]
    s = np.linspace(0, S[-1], int(round(S[-1] / pace)) + 1)
    x, z = np.interp(s, S, way[:, 0]), np.interp(s, S, way[:, 1])
    ground, (share, pad) = g.padded(x, z), g.pad_at(x, z)
    H = np.arange(ground.min() - LIMIT, ground.max() + LIMIT, rise)
    most = int(GRADE * (s[1] - s[0]) / rise + 1e-6)
    cost = lambda i: ((H - ground[i]) / 3) ** 2 + 60 * share[i] * (H - pad[i]) ** 2 + np.where(np.abs(H - ground[i]) > LIMIT, 50, 0)
    best, came = np.where(np.abs(H - pad[0]) < rise, 0, np.inf), []
    for i in range(1, len(s)):
        wide = np.pad(best, most, constant_values=np.inf)
        opts = np.stack([wide[k:k + len(H)] + .02 * (k - most) ** 2 / most ** 2 for k in range(2 * most + 1)])
        came.append(opts.argmin(0)); best = opts.min(0) + cost(i)
    k = int(np.where(np.abs(H - pad[-1]) < rise, best, np.inf).argmin())
    level = [H[k]]
    for c in came[::-1]:
        k += c[k] - most
        level.append(H[k])
    level = np.array(level[::-1])
    for _ in range(2): level = np.convolve(np.pad(level, 2, 'edge'), np.ones(5) / 5, 'valid')
    way = np.stack([x, z, level], 1)
    keep = [0]   # points that say nothing are left out: within 8 cm of the line between their neighbours
    for i in range(1, len(way) - 1):
        p, q = way[keep[-1]], way[i + 1]
        between = way[keep[-1] + 1:i + 1]
        t = np.linalg.norm(between[:, :2] - p[:2], axis=1) / max(1e-9, np.linalg.norm(q[:2] - p[:2]))
        if np.linalg.norm(between - (p + (q - p) * t[:, None]), axis=1).max() > .08: keep.append(i)
    return way[keep + [len(way) - 1]]


def look(g, way, roads, say=True):
    """How the line lies: its climb, its cuttings and banks, its crossings, its nearness to places and to itself."""
    seg = np.hypot(*np.diff(way[:, :2], axis=0).T); S = np.r_[0, np.cumsum(seg)]
    s = np.arange(0, S[-1], 5.0)
    x, z, level = (np.interp(s, S, way[:, k]) for k in range(3))
    v = level - g.padded(x, z)
    share, pad = g.pad_at(x, z)
    laid = level + (pad - level) * share   # what the game lays: the places' ground over the line's
    grade = np.abs(laid[10:] - laid[:-10]) / 50
    head = np.unwrap(np.arctan2(np.gradient(z), np.gradient(x)))
    radius = 1 / max(1e-6, np.abs(head[20:] - head[:-20]).max() / 100)   # over a hundred metres
    a, b = way[0], way[-1]
    clear = min(float(np.hypot(np.maximum(0, np.abs(x - p['centre'][0]) - p['size'][0] / 2), np.maximum(0, np.abs(z - p['centre'][1]) - p['size'][1] / 2)).min())
                for p in g.places if min(math.dist(p['centre'], a[:2]), math.dist(p['centre'], b[:2])) >= 60)
    far = np.abs(s[:, None] - s[None]) > 400
    own = float(np.where(far, np.hypot(x[:, None] - x[None], z[:, None] - z[None]), 1e9).min())
    ends = np.minimum(np.hypot(x - a[0], z - a[1]), np.hypot(x - b[0], z - b[1])) < 220
    cross = [float(np.abs(v[m]).max()) for r in roads for m in [(off(r['points'], x, z) < 8) & ~ends] if m.any()]
    r = dict(points=len(way), km=S[-1] / 1000, grade=grade.max() * 100, cut=-v.min(), bank=v.max(), over3=(np.abs(v) > 3).sum() * 5 / 1000, over6=(np.abs(v) > 6).sum() * 5 / 1000,
             radius=radius, places=clear, itself=own, crossings=len(cross), crossed=max(cross, default=0.0), water=float(g.water(x, z).max()))
    if say:
        print('{points} points, {km:.2f} km; climbs {grade:.1f} in 100 at most (over 50 m, places and all); cut {cut:.1f} m, bank {bank:.1f} m at most, over 3 m on {over3:.2f} km, over 6 on {over6:.2f}'.format(**r))
        print('bends of {radius:.0f} m and more; {places:.0f} m from the nearest place, {itself:.0f} m from itself; {crossings} roads crossed, at most {crossed:.1f} m off their ground; water {water:.2f}'.format(**r))
    return r


def main():
    g = Ground()
    line = g.ways['rails'][0]['points']
    stops = [p['centre'] for p in g.places if p['centre'] in line or [float(v) for v in p['centre']] in line]
    order = sorted(stops, key=line.index)
    a, b = order[-2], order[-1]
    if '--check' in sys.argv:
        r = look(g, np.array(json.load(open(OUT))['points'], float), g.ways['roads'])
        bad = [k for k, ok in dict(grade=r['grade'] <= 8, cut=r['cut'] <= 13, bank=r['bank'] <= 13, places=r['places'] >= 60, itself=r['itself'] >= 60, water=r['water'] < .3, crossed=r['crossed'] <= 2).items() if not ok]
        if bad: raise SystemExit('the line breaks: ' + ', '.join(bad))
        return
    i = line.index(a)
    came = (line[i][0] - line[i - 1][0], line[i][1] - line[i - 1][1])
    way = levelled(g, rounded(survey(g, a, b, came, g.ways['roads'], g.ways['rivers'])))
    look(g, way, g.ways['roads'])
    with open(OUT, 'w') as f:
        f.write('{"about": "the railway\'s last leg: x, z and level in metres (tools/unity/railway.py)",\n "points": [\n  ')
        f.write(',\n  '.join(json.dumps([round(float(v), 1 if k < 2 else 2) for k, v in enumerate(p)]) for p in way))
        f.write('\n ]}\n')


if __name__ == '__main__':
    main()
