#!/usr/bin/env python3
"""Textures the places' dressing and ground are drawn with, made here (no download): run once, the PNGs are committed.

    python3 tools/unity/dress_textures.py            writes unity/Assets/SecondFace/Textures/Dress/*.png

ground.png   512, tiles: R broad patches, G cracks, B stains, A grit (Shaders/Ground.shader: slabs, cracks, stains, wear)
marks.png    1024, 4 x 4 cells in the order of Core DressKit.Mark: RGB shade (half grey: the mark's own tint), A shape
plain, print, carton, net, grass, leaf   512: the slices of the dressing's surfaces no library texture gives
             (PlaceBuilder.Dressing's DressSlices lays them with the library's in one array); neutral grey, half linear on average: the vertex
             colour tints them; net, grass and leaf are cut out by their alpha (grass, leaf: four plants, 2 x 2)
Everything comes from the seeds below.
"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', '..', 'unity', 'Assets', 'SecondFace', 'Textures', 'Dress')
SEED = 20261222


def field(n, lo, hi, seed, power=1.0):
    """Tileable noise, 0..1: random waves between lo and hi cycles a tile, falling off by power."""
    rng = np.random.default_rng(seed)
    f = np.fft.fftfreq(n) * n
    r = np.hypot(*np.meshgrid(f, f))
    amp = np.where((r >= lo) & (r <= hi), 1.0 / np.maximum(r, 1) ** power, 0)
    z = np.fft.ifft2(amp * np.exp(2j * np.pi * rng.random((n, n)))).real
    z = np.argsort(np.argsort(z.ravel())).reshape(n, n) / (n * n - 1)
    return z


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def cracks(n, cells, seed, width, keep=0.5):
    """Tileable cracks: the edges between scattered points' cells, wavering, gone where a broad field says."""
    rng = np.random.default_rng(seed)
    p = rng.random((cells, 2)) * n
    p = np.concatenate([p + np.array([i, j]) * n for i in (-1, 0, 1) for j in (-1, 0, 1)])
    y, x = np.mgrid[0:n, 0:n].astype(np.float64)
    wx = (field(n, 2, 24, seed + 1, 1.7) - 0.5) * n * 0.06; wy = (field(n, 2, 24, seed + 2, 1.7) - 0.5) * n * 0.06
    from scipy.spatial import cKDTree
    d, _ = cKDTree(p).query(np.stack([x + wx, y + wy], -1).reshape(-1, 2), k=2)
    e = (d[:, 1] - d[:, 0]).reshape(n, n)
    line = 1 - smooth(0, width, e)
    from scipy.ndimage import grey_opening, grey_dilation
    line = np.clip(line - 1.5 * grey_dilation(grey_opening(line, 7, mode='wrap'), 5, mode='wrap'), 0, 1)   # (no blots where cells run along each other)
    return line * smooth(1 - keep, 1 - keep + 0.12, field(n, 1, 5, seed + 3, 0.8)) * (0.6 + 0.4 * field(n, 4, 30, seed + 4, 0.6))


def png(name, rgba, size=None):
    a = np.clip(rgba * 255 + 0.5, 0, 255).astype(np.uint8)
    im = Image.fromarray(a, 'RGBA')
    if size: im = im.resize((size, size), Image.LANCZOS)
    im.save(os.path.join(OUT, name + '.png'), optimize=True)


def ground():
    n = 512
    r = field(n, 1, 9, SEED, 0.9)
    g = np.maximum(cracks(n, 14, SEED + 10, 2.4, 0.62), 0.75 * cracks(n, 60, SEED + 20, 1.8, 0.33))
    b = smooth(0.62, 0.92, field(n, 2, 14, SEED + 30, 1.1)) * (0.6 + 0.4 * field(n, 10, 60, SEED + 31, 0.6))
    a = field(n, 24, 200, SEED + 40, 0.3)
    png('ground', np.dstack([r, g, b, a]))


# --- the marks -----------------------------------------------------------------------------------------------------------

def disc(n, seed, rough=0.35, soft=0.35):
    """A blob in a cell of n: 1 inside, falling off, its edge ragged."""
    y, x = (np.mgrid[0:n, 0:n] + 0.5) / n * 2 - 1
    r = np.hypot(x, y)
    w = field(n, 1, 7, seed, 0.9) - 0.5
    return 1 - smooth(1 - soft - 0.08, 0.96, r + w * rough * smooth(0.1, 0.7, r) + rough * 0.12)


def marks():
    n = 256; y, x = (np.mgrid[0:n, 0:n] + 0.5) / n * 2 - 1
    r = np.hypot(x, y); edge = (1 - smooth(0.86, 0.98, np.maximum(abs(x), abs(y))))
    half = np.full((n, n), 0.735); cells = []
    grain = field(n, 8, 90, SEED + 50, 0.5); broad = field(n, 1, 6, SEED + 51, 0.9)
    def add(shade, alpha): cells.append((np.clip(shade, 0, 1), np.clip(alpha, 0, 1) * edge))
    # contact: a soft box of shade
    b = np.maximum(abs(x), abs(y)); box = (1 - smooth(0.45, 0.97, (np.abs(x) ** 4 + np.abs(y) ** 4) ** 0.25)) ** 1.4
    add(half, box)
    add(half, disc(n, SEED + 60, 0.5, 0.5) * (0.5 + 0.5 * broad))                                                # stain
    add(half * (0.8 + 0.4 * grain), disc(n, SEED + 61, 0.3, 0.6) ** 0.8 * (0.7 + 0.3 * broad))   # oil: soaked in, no rim
    add(half, (1 - smooth(0.1, 0.95, r + (broad - 0.5) * 0.4)) * (0.65 + 0.35 * grain))                          # soot
    add(half, disc(n, SEED + 62, 0.32, 0.22))                                                         # puddle
    c = cracks(n, 9, SEED + 63, 4.0, 0.8); add(half, np.maximum(c, 0.5 * cracks(n, 34, SEED + 64, 2.5, 0.6)) * (1 - smooth(0.55, 0.95, r)))   # cracks
    add(half * (0.9 + 0.2 * grain), disc(n, SEED + 65, 0.7, 0.7) * smooth(0.25, 0.75, broad * 0.6 + grain * 0.4) * 1.1)   # drift
    # gravel: small stones, thinner towards the edge
    im = Image.new('LA', (n * 3, n * 3), (0, 0)); d = ImageDraw.Draw(im); rng = np.random.default_rng(SEED + 70)
    for _ in range(620):
        a = rng.random() * 6.283; q = rng.random() ** 0.75 * 1.3 * n; s = rng.uniform(4, 17) * (1.15 - 0.6 * q / (1.3 * n)); px, py = n * 1.5 + np.cos(a) * q, n * 1.5 + np.sin(a) * q; g = int(rng.uniform(120, 245))
        pts = [(px + np.cos(t + rng.uniform(-.3, .3)) * s * rng.uniform(.7, 1.1), py + np.sin(t) * s * rng.uniform(.6, 1)) for t in np.linspace(0, 6.283, 7)[:-1]]
        d.polygon([(u + 3, v + 4) for u, v in pts], fill=(40, 170)); d.polygon(pts, fill=(g, 255))
    q = np.asarray(im.resize((n, n), Image.LANCZOS)) / 255.0; add(q[..., 0], np.maximum(q[..., 1], 0.45 * disc(n, SEED + 71, 0.6, 0.6)))
    wear = smooth(0.25, 0.55, grain * 0.55 + broad * 0.45)
    add(half, ((x + y) * 2.4 % 1.0 < 0.5) * (abs(y) < 0.92) * (abs(x) < 0.92) * wear)                              # stripes
    ar = ((abs(x) < 0.16) & (y > -0.2) & (y < 0.9)) | ((y <= -0.2) & (abs(x) < (y + 0.9) * 0.72) & (y > -0.9))
    add(half, ar * wear)                                                                                         # arrow
    im = Image.new('L', (n, n), 0); d = ImageDraw.Draw(im); d.rectangle((40, 30, 216, 226), outline=255, width=16); d.rectangle((96, 66, 118, 190), fill=255); d.rectangle((138, 66, 178, 86), fill=255); d.rectangle((158, 86, 178, 190), fill=255); d.rectangle((138, 170, 178, 190), fill=255)
    add(half, np.asarray(im) / 255.0 * wear)                                                                     # number
    im = Image.new('LA', (n * 3, n * 3), (0, 0)); d = ImageDraw.Draw(im)
    for _ in range(230):
        a = rng.random() * 6.283; q = rng.random() ** 0.6 * 1.3 * n; px, py = n * 1.5 + np.cos(a) * q, n * 1.5 + np.sin(a) * q; t = rng.random() * 3.14; s = rng.uniform(12, 24); g = int(rng.uniform(110, 240))
        u, v = np.cos(t), np.sin(t); d.polygon([(px - u * s, py - v * s), (px - v * s * .4, py + u * s * .4), (px + u * s, py + v * s), (px + v * s * .4, py - u * s * .4)], fill=(g, 255))
    q = np.asarray(im.resize((n, n), Image.LANCZOS)) / 255.0; add(q[..., 0], q[..., 1])                           # leaves
    add(half, np.maximum(disc(n, SEED + 72, 0.4, 0.6) * (0.55 + 0.45 * smooth(0.3, 0.6, field(n, 3, 14, SEED + 73, 0.7))), 0) * 0.9)   # splash
    tr = np.maximum(1 - smooth(0.05, 0.16, abs(abs(x) - 0.55)), 0) * (0.5 + 0.5 * grain) * smooth(0.2, 0.5, broad + 0.1); add(half, tr * (1 - smooth(0.7, 0.98, abs(y))))   # track: two ruts
    tread = (1 - smooth(0.20, 0.26, abs(x))) * (((y * 9 + abs(x) * 5) % 1.0) < 0.55); add(half, tread * wear * (1 - smooth(0.7, 0.98, abs(y))))   # tread
    add(half * (0.8 + 0.4 * grain), disc(n, SEED + 75, 0.9, 0.7) * smooth(0.35, 0.65, field(n, 5, 40, SEED + 76, 0.6)))   # moss
    sheet = np.zeros((n * 4, n * 4, 4))
    for k, (s, a) in enumerate(cells):
        j, i = divmod(k, 4)
        # (Unity's v runs up: cell 0 is at the bottom left)
        sheet[(3 - j) * n:(4 - j) * n, i * n:(i + 1) * n] = np.dstack([s, s, s, a])
    assert len(cells) == 16
    png('marks', sheet)


# --- the dressing's own surfaces ------------------------------------------------------------------------------------------

def norm(l):
    """Linear shade scaled to half on average, then sRGB."""
    l = np.clip(l * 0.5 / max(1e-4, l.mean()), 0, 1)
    return np.where(l <= 0.0031308, l * 12.92, 1.055 * l ** (1 / 2.4) - 0.055)


def grey(s, a=None):
    return np.dstack([s, s, s, np.ones_like(s) if a is None else a])


def plain():
    n = 512
    l = 0.5 + 0.08 * (field(n, 2, 12, SEED + 80, 0.9) - 0.5) + 0.05 * (field(n, 40, 200, SEED + 81, 0.2) - 0.5) - 0.10 * smooth(0.86, 0.98, field(n, 6, 60, SEED + 82, 0.8))
    png('plain', grey(norm(l)))


def glyphs(d, x, y, w, h, rng, ink, rows, big=False):
    """Lines of writing nobody reads: blocks in the rhythm of words."""
    rh = h / rows
    for r in range(rows):
        at = x; end = x + w * (1 if r < rows - 1 else rng.uniform(.4, .8))
        while at < end - rh * 0.3:
            ww = min(end - at, rh * (rng.uniform(.5, .8) if big else rng.uniform(.6, 2.6)))
            if big:
                t = rh * 0.16; k = rng.integers(0, 5); X0, Y0, X1, Y1 = at, y + r * rh, at + ww * .85, y + r * rh + rh * .74
                d.rectangle((X0, Y0, X0 + t, Y1), fill=ink)
                if k != 1: d.rectangle((X0, Y0, X1, Y0 + t), fill=ink)
                if k in (0, 2, 3): d.rectangle((X0, (Y0 + Y1 - t) / 2, X1, (Y0 + Y1 + t) / 2), fill=ink)
                if k in (0, 1, 4): d.rectangle((X0, Y1 - t, X1, Y1), fill=ink)
                if k in (2, 4): d.rectangle((X1 - t, Y0, X1, Y1), fill=ink)
            else: d.rectangle((at, y + r * rh, at + ww * .9, y + r * rh + rh * .5), fill=ink)
            at += ww + rh * 0.22


def printed():
    """Four prints: bottom left a page, top left a bill, both dark on light; right, signs light on dark (lit ones glow)."""
    q = 1024; rng = np.random.default_rng(SEED + 90); im = Image.new('L', (q, q), 215); d = ImageDraw.Draw(im); h = q // 2
    # (image rows run down, v up: the bottom half of the image is v < 0.5)
    glyphs(d, 50, h + 50, 400, 60, rng, 70, 1, True); glyphs(d, 50, h + 130, 410, 330, rng, 110, 15)
    glyphs(d, 40, 40, 430, 150, rng, 50, 1, True); d.rectangle((40, 210, 300, 440), fill=130); d.ellipse((110, 250, 230, 400), fill=60); glyphs(d, 320, 215, 150, 220, rng, 90, 9)
    d.rectangle((h, 0, q, q), fill=22)
    glyphs(d, h + 60, h + 60, 400, 390, rng, 250, 2, True)
    d.ellipse((h + 130, 60, h + 380, 310), outline=250, width=26); d.polygon([(h + 255, 105), (h + 330, 235), (h + 180, 235)], fill=235); glyphs(d, h + 70, 350, 380, 110, rng, 230, 1, True)
    l = np.asarray(im.resize((512, 512), Image.LANCZOS)) / 255.0
    l = l * (1 - 0.18 * smooth(0.6, 0.95, field(512, 3, 40, SEED + 91, 0.8))) + 0.03 * (field(512, 60, 200, SEED + 92, 0.2) - 0.5)
    png('print', grey(np.clip(l * 0.9, 0, 1)))


def carton():
    n = 512; y, x = np.mgrid[0:n, 0:n] / n
    l = 0.5 + 0.03 * np.sin(x * 2 * np.pi * 64) + 0.10 * (field(n, 2, 14, SEED + 100, 0.9) - 0.5) + 0.06 * (field(n, 40, 200, SEED + 101, 0.3) - 0.5)
    l += 0.14 * ((y > 0.44) & (y < 0.56)); l -= 0.12 * smooth(0.8, 0.95, field(n, 2, 9, SEED + 102, 0.8))
    png('carton', grey(norm(l)))


def net():
    n = 512; y, x = np.mgrid[0:n, 0:n] / n; k = 8
    w = 0.02 * np.sin(2 * np.pi * (x * 3 + y)); a = (x + y + w) * k % 1.0; b = (x - y + w) * k % 1.0
    t = 0.12; line = np.maximum(1 - smooth(t * 0.6, t, np.minimum(a, 1 - a)), 1 - smooth(t * 0.6, t, np.minimum(b, 1 - b)))
    knot = np.maximum(line, 1 - smooth(0.12, 0.2, np.hypot(np.minimum(a, 1 - a), np.minimum(b, 1 - b))))
    png('net', grey(norm(0.4 + 0.3 * field(n, 20, 120, SEED + 110, 0.4)), knot))


def plants(name, draw):
    """Four plants, 2 x 2, each its feet at the bottom of its cell, drawn at three times the size."""
    n = 512; k = 3; c = n * k // 2; im = Image.new('LA', (n * k, n * k), (128, 0))
    for q in range(4):
        cell = Image.new('LA', (c, c), (128, 0)); draw(ImageDraw.Draw(cell), np.random.default_rng(SEED + 120 + q + len(name) * 10), c); im.paste(cell, (q % 2 * c, (1 - q // 2) * c))
    a = np.asarray(im.resize((n, n), Image.LANCZOS)) / 255.0
    shade, alpha = a[..., 0], a[..., 1]
    # (the colour runs on under the cut edge, so no pale rim shows)
    solid = Image.fromarray((np.where(alpha > 0.5, shade, 0) * 255).astype(np.uint8)); wide = np.asarray(solid.filter(ImageFilter.MaxFilter(9))) / 255.0
    shade = np.where(alpha > 0.5, shade, np.where(wide > 0, wide * 0.9, shade[alpha > 0.5].mean()))
    png(name, grey(np.clip(shade, 0, 1), np.clip(alpha * 1.15, 0, 1)))


def grass():
    def one(d, rng, c):
        mid = c / 2; tall = rng.uniform(.75, .97)
        for b in range(58):
            f = rng.normal(0, 0.07) * c; lean = np.clip(f * 2.2 + rng.normal(0, .15) * c, -.46 * c, .46 * c); H = c * tall * rng.uniform(.3, 1.0) * (1 - 0.45 * abs(lean) / (.46 * c)); th = rng.uniform(5, 10); g = int(rng.uniform(120, 235))
            pts = [(mid + f + (lean - f) * t ** 1.9, c - H * (t - 0.18 * t ** 3 * abs(lean) / (.46 * c))) for t in np.linspace(0, 1, 9)]
            left = [(px - th * (1 - i / 8), py) for i, (px, py) in enumerate(pts)]; right = [(px + th * (1 - i / 8), py) for i, (px, py) in enumerate(pts)]
            d.polygon(left + right[::-1], fill=(g, 255))
            if rng.random() < 0.25:   # a seed head
                px, py = pts[-1]
                for e in range(5): d.ellipse((px - 7, py + e * 11, px + 7, py + e * 11 + 15), fill=(min(255, g + 20), 255))
    plants('grass', one)


def leaf():
    """A bush's spray: stems fanning out of one foot, the back ones dark, narrow leaves in pairs along them and air between (a round of loose
    leaves ran together a few steps off, and a ring of such cards was a cabbage)."""
    def one(d, rng, c):
        mid = c / 2; n = 9
        order = sorted(range(n), key=lambda _: rng.random())
        for m, q in enumerate(order):
            dark = 0.55 + 0.45 * m / (n - 1); a = (q - (n - 1) / 2) / n * 1.75 + rng.normal(0, .07); H = c * rng.uniform(.62, .93) * (1 - 0.30 * abs(a)); bend = rng.normal(0, .22) + 0.25 * a
            pts = [(mid, c)]; b = a * 0.75
            for _ in range(12): b += bend / 12; pts.append((pts[-1][0] + np.sin(b) * H / 12, pts[-1][1] - np.cos(b) * H / 12))
            pts = [(min(c - 30, max(30, x)), y) for x, y in pts]
            for t in range(12): d.line([pts[t], pts[t + 1]], fill=(int(95 * dark), 255), width=max(3, 9 - t // 2))
            for e in range(4, 25):
                f = e / 2; t = min(11, int(f)); x = pts[t][0] + (pts[t + 1][0] - pts[t][0]) * (f - t); y = pts[t][1] + (pts[t + 1][1] - pts[t][1]) * (f - t)
                along = np.arctan2(pts[t + 1][0] - pts[t][0], pts[t][1] - pts[t + 1][1])
                for side in (-1, 1):
                    if rng.random() < .12: continue
                    L = c * rng.uniform(.085, .125) * (1.1 - 0.45 * f / 12); W = L * rng.uniform(.13, .2); u = along + side * rng.uniform(.55, 1.0); ux, uy = np.sin(u), -np.cos(u)
                    g = min(250, int((120 + 95 * f / 12 + rng.uniform(-22, 22)) * dark)); tip = (x + ux * L, y + uy * L); half = (x + ux * L * .42, y + uy * L * .42)
                    if not (4 < tip[0] < c - 4 and 4 < tip[1] < c - 2): continue
                    d.polygon([(x, y), (half[0] - uy * W, half[1] + ux * W), tip], fill=(g, 255)); d.polygon([(x, y), (half[0] + uy * W, half[1] - ux * W), tip], fill=(int(g * .84), 255))
    plants('leaf', one)


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    for make in (ground, marks, plain, printed, carton, net, grass, leaf): make()
    for f in sorted(os.listdir(OUT)):
        if f.endswith('.png'): print(f, os.path.getsize(os.path.join(OUT, f)) // 1024, 'KB')
