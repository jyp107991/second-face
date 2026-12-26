#!/usr/bin/env python3
"""The leaf cards of the broadleaf and the fir, drawn (ours, seeded): a spray that grows from the card's foot and ends where its
leaves end. The cards cut from the scans (cards.py) were a square out of a crown: every one ended in a straight edge, and leaves of two
centimetres ran together into blobs at the game camera's distance (14 m, some 75 pixels a metre). Here a leaf is 6 to 9 cm and a fir's
needle 3 to 4, three layers deep, the ones behind dark, so a crown has light and shade in it. Same file, size, foot and mean colour as
before: the trees' meshes (trees.py) do not change.

    python3 tools/unity/kits/sprays.py [--only broadleaf_cluster,fir_branch] [--out <dir>]
"""
import json, math, os, sys

import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
TEX = os.path.abspath(os.path.join(HERE, '..', '..', '..', 'unity', 'Assets', 'SecondFace', 'Kits', 'Trees', 'tex'))
SS = 3   # drawn this much larger

# name: the picture's size, metres across and up (card_<name>.json's), the leaf's and the wood's mean colour
SPRAYS = {
    'broadleaf_cluster': dict(size=(847, 1024), metres=(1.199, 1.45), leaf=(86, 111, 58), wood=(92, 74, 58), seed=11),
    'fir_branch': dict(size=(1024, 963), metres=(1.2, 1.129), leaf=(76, 100, 52), wood=(88, 70, 54), seed=23),
}


def shade(rgb, k, tilt=0.0):
    """A colour k times as light; tilt > 0 warms it (light through a leaf), < 0 cools it (the sky on it)."""
    r, g, b = rgb
    return tuple(int(max(0, min(255, v))) for v in (r * k * (1 + 0.22 * tilt), g * k * (1 + 0.06 * tilt), b * k * (1 - 0.25 * tilt)))


class Sheet:
    def __init__(self, spec):
        self.w, self.h = spec['size']
        self.k = self.h * SS / spec['metres'][1]                 # pixels a metre
        self.im = Image.new('RGBA', (self.w * SS, self.h * SS), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.im)
        self.across, self.up = spec['metres']

    def px(self, p):                                             # metres (x from the middle, y from the foot) to pixels
        return (self.w * SS / 2 + p[0] * self.k, self.h * SS - p[1] * self.k)

    def holds(self, pts, m=0.012):
        return all(abs(x) < self.across / 2 - m and m * 0.2 < y < self.up - m for x, y in pts)


def curve(rng, at, angle, length, bend, n=10):
    """A twig's line: from a point at an angle (0 up, + to the right), bending by so much over its length."""
    pts, a = [at], angle
    for _ in range(n):
        a += bend / n + rng.normal(0, 0.05)
        pts.append((pts[-1][0] + math.sin(a) * length / n, pts[-1][1] + math.cos(a) * length / n))
    return pts


def wood(s, pts, r0, r1, rgb):
    for i, (a, b) in enumerate(zip(pts, pts[1:])):
        r = (r0 + (r1 - r0) * i / (len(pts) - 1)) * s.k
        s.d.line([s.px(a), s.px(b)], fill=rgb + (255,), width=max(2, int(2 * r)))


def leaf(s, rng, at, angle, length, k, rgb):
    """A leaf from its stalk: pointed at the tip, foreshortened by how it hangs, its one half darker, its rib pale."""
    wide = length * 0.31 * (0.45 + 0.55 * abs(math.cos(rng.uniform(0, 1.3))))
    ux, uy = math.sin(angle), math.cos(angle)
    def P(t, o): return (at[0] + ux * t * length + uy * o, at[1] + uy * t * length - ux * o)
    prof = [(0.0, 0.05), (0.08, 0.35), (0.2, 0.78), (0.36, 1.0), (0.55, 0.92), (0.72, 0.62), (0.88, 0.25), (1.0, 0.0)]
    droop = rng.normal(0, 0.06) * length
    L = [P(t, o * wide + droop * t * t) for t, o in prof]; R = [P(t, -o * wide + droop * t * t) for t, o in prof]; M = [P(t, droop * t * t) for t, _ in prof]
    if not s.holds(L + R): return False
    tilt = rng.normal(0.1, 0.2)
    if rng.random() < 0.02: rgb = (112, 98, 60)               # (one that has turned)
    s.d.polygon([s.px(p) for p in L + M[::-1]], fill=shade(rgb, k * rng.uniform(1.0, 1.12), tilt) + (255,))
    s.d.polygon([s.px(p) for p in R + M[::-1]], fill=shade(rgb, k * rng.uniform(0.8, 0.94), tilt) + (255,))
    s.d.line([s.px(p) for p in M[:-1]], fill=shade(rgb, k * 1.18, 0.3) + (255,), width=max(1, int(0.0009 * s.k)))
    return True


def broadleaf(spec):
    rng, s = np.random.default_rng(spec['seed']), Sheet(spec)
    layers = [(0.58, 0.92, 0.95), (0.80, 1.0, 0.85), (1.14, 0.98, 0.72)]    # how light, how far it reaches, how thick with leaves
    for light, reach, thick in layers:
        stem = curve(rng, (0.0, 0.0), rng.normal(0, 0.10), 1.12 * reach, rng.normal(0, 0.25), 16)
        wood(s, stem, 0.0085, 0.003, shade(spec['wood'], light))
        twigs = []
        side = 1 if rng.random() < 0.5 else -1
        for i in range(2, 17):
            at = stem[i]; t = i / 16; side = -side
            if rng.random() < 0.12: continue                     # (a gap the light comes through)
            length = (0.66 - 0.30 * t) * reach * rng.uniform(0.7, 1.12) * (0.75 if i < 4 else 1)
            twigs.append(curve(rng, at, side * rng.uniform(0.75, 1.25) * (1 - 0.35 * t), length, -side * rng.uniform(0.1, 0.5)))
        twigs.append(stem[8:])
        for tw in twigs:
            wood(s, tw, 0.0035, 0.0015, shade(spec['wood'], light * 0.95))
            subs = [tw]
            for j in (3, 5, 7):
                if len(tw) > j + 1 and rng.random() < 0.85:
                    dx, dy = tw[j + 1][0] - tw[j][0], tw[j + 1][1] - tw[j][1]
                    subs.append(curve(rng, tw[j], math.atan2(dx, dy) + rng.choice([-1, 1]) * rng.uniform(0.5, 0.95), rng.uniform(0.13, 0.26), 0.0, 6))
            for sub in subs:
                if sub is not tw: wood(s, sub, 0.002, 0.001, shade(spec['wood'], light * 0.9))
                dist = sum(math.dist(a, b) for a, b in zip(sub, sub[1:])); n = max(2, int(dist / 0.030 * thick)); e = 1
                for q in range(n):
                    u = (q + 0.6) / n * (len(sub) - 1); i = min(int(u), len(sub) - 2); f = u - i
                    p = (sub[i][0] + (sub[i + 1][0] - sub[i][0]) * f, sub[i][1] + (sub[i + 1][1] - sub[i][1]) * f)
                    a = math.atan2(sub[i + 1][0] - sub[i][0], sub[i + 1][1] - sub[i][1]); e = -e
                    # (higher on the spray more light comes to it)
                    k = light * (0.84 + 0.26 * p[1] / spec['metres'][1]) * rng.uniform(0.86, 1.14)
                    leaf(s, rng, p, a + e * rng.uniform(0.45, 1.05), rng.uniform(0.050, 0.078), k, spec['leaf'])
                tip = sub[-1]; a = math.atan2(sub[-1][0] - sub[-2][0], sub[-1][1] - sub[-2][1])
                leaf(s, rng, tip, a, rng.uniform(0.065, 0.09), light * 1.05, spec['leaf'])
    return s


def fir(spec):
    rng, s = np.random.default_rng(spec['seed']), Sheet(spec)
    def needled(line, light, dense=0.0055, length=(0.020, 0.029)):
        dist = sum(math.dist(a, b) for a, b in zip(line, line[1:])); n = int(dist / dense)
        for q in range(n):
            u = q / n * (len(line) - 1); i = min(int(u), len(line) - 2); f = u - i
            p = (line[i][0] + (line[i + 1][0] - line[i][0]) * f, line[i][1] + (line[i + 1][1] - line[i][1]) * f)
            a = math.atan2(line[i + 1][0] - line[i][0], line[i + 1][1] - line[i][1])
            for e in (-1, 1, rng.choice([-0.35, 0.35])):
                L = rng.uniform(*length) * (1 - 0.35 * (q / n) ** 3); b = a + e * rng.uniform(0.7, 1.05)
                q1 = (p[0] + math.sin(b) * L, p[1] + math.cos(b) * L)
                if not s.holds([q1]): continue
                k = light * rng.uniform(0.82, 1.2) * (0.86 + 0.24 * p[1] / spec['metres'][1]) * (1.12 if q > n * 0.8 else 1)
                s.d.line([s.px(p), s.px(q1)], fill=shade(spec['leaf'], k, rng.normal(0, 0.35)) + (255,), width=max(2, int(0.0032 * s.k)))
    for light, reach, gaps in ((0.50, 0.97, 0.35), (0.98, 1.0, 0.18)):
        stem = curve(rng, (0.0, 0.0), rng.normal(0, 0.05), 1.04 * reach, rng.normal(0, 0.12), 18)
        wood(s, stem, 0.0075, 0.0025, shade(spec['wood'], light))
        lines = [stem[4:]]
        for i in range(1, 18):
            t = i / 18
            for side in (-1, 1):
                if rng.random() < gaps or (i + (side > 0)) % 2: continue
                length = 0.80 * reach * (1 - 0.70 * t) * min(1, 0.6 + 2.2 * t) * rng.uniform(0.74, 1.08)
                tw = curve(rng, stem[i], side * rng.uniform(0.78, 1.0), length, -side * rng.uniform(0.0, 0.25), 9)
                wood(s, tw, 0.003, 0.0012, shade(spec['wood'], light * 0.95)); lines.append(tw)
                for j in (2, 4, 6):
                    if length < 0.2 or rng.random() < 0.1: continue
                    a = math.atan2(tw[j + 1][0] - tw[j][0], tw[j + 1][1] - tw[j][1])
                    for o in (-1, 1): lines.append(curve(rng, tw[j], a + o * rng.uniform(0.6, 0.85), length * (0.42 - 0.04 * j), 0.0, 5))
        for ln in lines: needled(ln, light)
    return s


def finish(s, spec):
    """Down to size, with the colour of what is drawn carried out under the clear parts (a mip takes its neighbours'), and its mean set."""
    a = np.asarray(s.im, dtype=np.float32) / 255.0
    pre = a.copy(); pre[..., :3] *= a[..., 3:]
    H, W = s.h, s.w
    pre = pre.reshape(H, SS, W, SS, 4).mean((1, 3)); al = pre[..., 3]; rgb = np.where(al[..., None] > 1e-4, pre[..., :3] / np.maximum(al[..., None], 1e-4), 0)
    on = al > 0.5; want = np.array(spec['leaf']) / 255.0; green = on & (rgb[..., 1] > rgb[..., 0] * 1.05)
    rgb *= float(want.sum() / rgb[green].mean(0).sum())
    rgb = rgb.mean(-1, keepdims=True) + (rgb - rgb.mean(-1, keepdims=True)) * 0.82   # (dust on it: less green than a garden's)
    from scipy.ndimage import distance_transform_edt
    i = distance_transform_edt(~on, return_distances=False, return_indices=True); rgb = np.where(on[..., None], rgb, rgb[i[0], i[1]])
    out = np.concatenate([np.clip(rgb, 0, 1), al[..., None]], 2)
    return Image.fromarray((out * 255 + 0.5).astype(np.uint8), 'RGBA'), float(on.mean())


def main():
    args = sys.argv[1:]
    only = args[args.index('--only') + 1].split(',') if '--only' in args else list(SPRAYS)
    out = args[args.index('--out') + 1] if '--out' in args else TEX
    for name in only:
        spec = SPRAYS[name]; im, share = finish({'broadleaf_cluster': broadleaf, 'fir_branch': fir}[name](spec), spec)
        im.save(os.path.join(out, f'card_{name}.png'), optimize=True)
        meta = {'name': name, 'width_m': spec['metres'][0], 'height_m': spec['metres'][1], 'root': 'bottom', 'licence': 'ours (drawn by tools/unity/kits/sprays.py)'}
        with open(os.path.join(out, f'card_{name}.json'), 'w') as f: json.dump(meta, f, indent=1)
        print(f'{name}: {im.size[0]}x{im.size[1]}, {share:.0%} of it leaf or wood')


if __name__ == '__main__': main()
