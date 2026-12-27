"""The world map's sheet without the editor: Editor/Build/MapBake.cs, line for line, in numpy. Run it after tools/unity/world.py:
the notebook's map showed roads where they no longer ran (V150); tests/map_sheet.test.ts compares map_sheet.json with the world's files.

    python3 tools/unity/map_sheet.py [out.jpg]     (default: unity/Assets/SecondFace/UI/Map/world.jpg)
    python3 tools/unity/map_sheet.py --against sheet.jpg [roads.json]     how far a sheet lies from what this draws
"""
import hashlib, json, math, os, sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from railway import Ground, WORLD, ROOT, fbm, smooth

SHEET = os.path.join(ROOT, 'unity', 'Assets', 'SecondFace', 'UI', 'Map', 'world.jpg')
W, H, ACROSS, DEEP = 2048, 1365, 24000.0, 16000.0
PAPER, SEA, RIVER, ROAD, RAIL = (np.array(c) for c in ((.93, .90, .82), (.55, .65, .66), (.42, .55, .58), (.42, .33, .24), (.18, .16, .14)))
BIOMES = dict(sallow=(.85, .75, .56), glass_flats=(.89, .86, .78), rail_corridor=(.80, .72, .56), drowned_shore=(.66, .71, .60), meridian=(.72, .69, .63), teeth=(.56, .61, .48), ashlands=(.45, .42, .40), northern_wet=(.62, .69, .52))
OTHER = (.80, .76, .66)


def stamp(px, x, y, r, colour):
    x0, x1, y0, y1 = math.floor(x - r - 1), math.ceil(x + r + 1), math.floor(y - r - 1), math.ceil(y + r + 1)
    x0, y0, x1, y1 = max(x0, 0), max(y0, 0), min(x1, W - 1), min(y1, H - 1)
    if x1 < x0 or y1 < y0: return
    X, Y = np.meshgrid(np.arange(x0, x1 + 1) + .5 - x, np.arange(y0, y1 + 1) + .5 - y)
    a = np.clip(r + .5 - np.hypot(X, Y), 0, 1)[..., None] * .9
    px[y0:y1 + 1, x0:x1 + 1] += (colour - px[y0:y1 + 1, x0:x1 + 1]) * a


def line(px, way, colour, width, dash=0.0):
    """MapBake.Polyline: a stamp every half pixel along the whole way (rows bottom up)."""
    P = np.array(way['points'], float) / (ACROSS, DEEP) * (W, H)
    gone = np.r_[0, np.cumsum(np.hypot(*np.diff(P, axis=0).T))]
    for d in np.linspace(0, gone[-1], max(2, int(math.ceil(gone[-1] * 2)) + 1)):
        if dash > 0 and (d / dash) % 2 > 1: continue
        stamp(px, np.interp(d, gone, P[:, 0]), np.interp(d, gone, P[:, 1]), width / 2, colour)


def biome(g, x, z):
    """Core ControlMap.Sample: the biome of the nearest texel."""
    n, m = g.control.shape[:2]
    i, j = np.clip(np.rint(x / g.cm).astype(int), 0, m - 1), np.clip(np.rint(z / g.cm).astype(int), 0, n - 1)
    return np.rint(g.control[j, i, 2] * 65535 / 4096).astype(int)


def ground(g):
    mpp = ACROSS / W
    x, y = np.arange(-1, W + 1), np.arange(-1, H + 1)
    X, Z = np.meshgrid((x + .5) / W * ACROSS, DEEP - (y + .5) / H * DEEP)
    h = np.vstack([g.natural(np.clip(a, 0, ACROSS - 1), np.clip(b, 0, DEEP - 1)) for a, b in zip(np.array_split(X, 24), np.array_split(Z, 24))])
    X, Z, e = X[1:-1, 1:-1], Z[1:-1, 1:-1], h[1:-1, 1:-1]
    east, west, north, south = h[1:-1, 2:], h[1:-1, :-2], h[:-2, 1:-1], h[2:, 1:-1]
    sea = g.world['sea']
    wx = X + 260 * fbm(X / 1400, Z / 1400, 31, 3)
    wz = Z + 260 * fbm(X / 1400 + 17, Z / 1400, 32, 3)
    names = g.world['biomes'] if 'biomes' in g.world else []
    table = np.array([BIOMES.get(n, OTHER) for n in names] + [OTHER])
    col, first = np.zeros(e.shape + (3,)), None
    for k in range(4):
        b = biome(g, np.clip(wx + (-70 if k % 2 == 0 else 70), 0, ACROSS - 1), np.clip(wz + (-70 if k < 2 else 70), 0, DEEP - 1))
        b = np.where((b >= 0) & (b < len(names)), b, len(names))
        if first is None: first = b
        col += table[b] * .25
    teeth = (first == names.index('teeth')) if 'teeth' in names else np.zeros(e.shape, bool)
    snow = np.where(teeth, np.clip((e - 260) / 60, 0, 1), 0)[..., None]
    col += (np.array((.95, .95, .92)) - col) * snow
    dx, dz = (east - west) / (2 * mpp), (north - south) / (2 * mpp)
    light = np.array((-1, 1.1, 1)) / math.sqrt(1 + 1.21 + 1)
    shade = np.clip((-dx * light[0] + light[1] - dz * light[2]) / np.sqrt(dx * dx + 1 + dz * dz) / light[1], 0, 1)
    col *= (.62 + (1.14 - .62) * shade)[..., None]
    band = np.floor(e / 50)
    edge = (band != np.floor(east / 50)) | (band != np.floor(south / 50))
    col *= np.where(edge, np.where(band % 5 == 0, .8, .9), 1)[..., None]
    col *= np.where((east < sea) | (south < sea), .78, 1)[..., None]
    wet = (e < sea + .2) | (g.water(X, Z) > .5)
    deep = np.clip((sea - e) / 30, 0, 1)[..., None]
    col = np.where(wet[..., None], SEA + (SEA * .82 - SEA) * deep, col)
    px, py = np.meshgrid(np.arange(W), np.arange(H))
    grain = .97 + .06 * fbm(px / 3, py / 3, 77, 2)
    return (col + (PAPER - col) * .18) * grain[..., None]


def sheet(ways=None):
    g = Ground()
    ways = ways or g.ways
    px = ground(g)[::-1].copy()   # rows bottom up, as the texture's
    mpp = ACROSS / W
    for r in ways['rivers']: line(px, r, RIVER, min(max(r['width'] / mpp, 2.5), 6))
    for r in ways['roads']: line(px, r, ROAD, 1.6, 6 if r['kind'] == 'track' else 0)
    for r in ways['rails']: line(px, r, RAIL, 2.2); line(px, r, PAPER, .8, 5)
    x, y = np.meshgrid(np.arange(W), np.arange(H))
    edge = np.minimum(np.minimum(x, W - 1 - x), np.minimum(y, H - 1 - y)) / (W * .04)
    px *= np.where(edge < 1, .82 + .18 * smooth(edge), 1)[..., None]
    return Image.fromarray((np.clip(px[::-1], 0, 1) * 255 + .5).astype(np.uint8))


if __name__ == '__main__':
    if '--against' in sys.argv:
        a = sys.argv[sys.argv.index('--against') + 1:]
        there = np.asarray(Image.open(a[0]).convert('RGB'), int)
        drawn = np.asarray(sheet(json.load(open(a[1])) if len(a) > 1 else None), int)
        d = np.abs(there - drawn).max(-1)
        print(f'{there.shape[1]} x {there.shape[0]}; off by {d.mean():.2f} of 255 in the middle of all, 99 in 100 within {np.percentile(d, 99):.0f}, at most {d.max()}')
        if len(a) > 2: Image.fromarray(np.clip(d * 8, 0, 255).astype(np.uint8)).save(a[2])
    else:
        out = sys.argv[1] if len(sys.argv) > 1 else SHEET
        sheet().save(out, quality=92, subsampling=2)
        print(out, os.path.getsize(out))
        if os.path.abspath(out) == os.path.abspath(SHEET):
            of = lambda p: hashlib.sha256(open(p, 'rb').read()).hexdigest()[:16]
            with open(os.path.join(ROOT, 'tools', 'unity', 'map_sheet.json'), 'w') as f:
                json.dump({'sheet': of(SHEET), 'drawn_from': {n: of(os.path.join(WORLD, n)) for n in ('control.bin', 'style.bin', 'places.json', 'roads.json')}}, f, indent=1); f.write('\n')
