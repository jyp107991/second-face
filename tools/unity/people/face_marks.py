"""The scars and tattoos a face can wear, as small maps in the texture layout every Rocketbox head shares (1024 x 1024, y down: the eyes at
(444, 291) and (580, 291), the mouth at (512, 419); about 2.2 texels a millimetre; the person's left is the larger x).
Game FaceMarks lays them on a person's own photographed face (Resources AgedFace.shader), so a mark is drawn into their skin and is
nobody's picture. Each map covers its own box of the layout:
  a scar     R  how much lighter or darker than the skin (the logarithm, about 128), G and B the slopes of its relief (about 128),
             A  how much of the skin is scar
  a tattoo   R  how much ink is in the skin
Everything is drawn by rule with a fixed seed: no picture of anybody's scar or tattoo is used.
Usage: python3 face_marks.py <unity/Assets/SecondFace/Game/Resources/Marks> [<sheet.png>]     (writes the maps and Marks.txt, the boxes)"""
import os, sys, zlib
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter as G

SS = 4                                   # drawn four times finer than kept


class Sheet:
    """A box of the layout, drawn at SS times its size; coordinates are the layout's."""
    def __init__(self, name, x, y, w, h):
        self.name, self.x, self.y, self.w, self.h = name, x, y, w, h
        self.X, self.Y = np.meshgrid(x + (np.arange(w * SS) + .5) / SS, y + (np.arange(h * SS) + .5) / SS)
        self.rng = np.random.default_rng(zlib.crc32(name.encode()))

    def noise(self, scale):
        """Smooth noise about 0, one unit of spread, its bumps about `scale` texels across."""
        n = G(self.rng.standard_normal((self.h * SS, self.w * SS)), scale * SS / 2.5, mode='wrap')
        return n / n.std()

    def path(self, pts):
        """The distance from a smooth line through the points, and how far along it the nearest place is (0..1)."""
        p = np.array(pts, float); t = np.linspace(0, 1, len(p)); u = np.linspace(0, 1, 90)
        k = min(3, len(p) - 1); q = np.stack([np.polyval(np.polyfit(t, p[:, i], k), u) for i in (0, 1)], -1)
        d = np.full(self.X.shape, 1e9); s = np.zeros_like(d)
        for i in range(len(q) - 1):
            a, b = q[i], q[i + 1]; ab = b - a
            f = np.clip(((self.X - a[0]) * ab[0] + (self.Y - a[1]) * ab[1]) / max(ab @ ab, 1e-9), 0, 1)
            e = np.hypot(self.X - a[0] - f * ab[0], self.Y - a[1] - f * ab[1]); m = e < d
            d[m] = e[m]; s[m] = (i + f[m]) / (len(q) - 1)
        return d, s

    def keep(self, a):
        return a.reshape(self.h, SS, self.w, SS, *a.shape[2:]).mean((1, 3))


def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def scar(s, tissue, tone, height):
    """tissue 0..1, tone the logarithm of lighter/darker, height in texels (its slopes are what is kept)."""
    gy, gx = np.gradient(height, 1 / SS)
    out = np.stack([128 + np.clip(tone, -1, 1) * 127, 128 + np.clip(-gx, -1, 1) * 127, 128 + np.clip(gy, -1, 1) * 127, np.clip(tissue, 0, 1) * 255], -1)
    out[..., :3] = 128 + (out[..., :3] - 128)
    return s.keep(out)


def cut(s, lines, width, depth=.9, uneven=.3):
    """A healed cut: a pale, slightly sunk line of uneven width between low rims, tapering at its ends."""
    tissue = np.zeros(s.X.shape); height = np.zeros(s.X.shape); tone = np.zeros(s.X.shape)
    wob = s.noise(9); fine = s.noise(2.2)
    for pts, w in lines:
        d, t = s.path(pts)
        d = np.abs(d + wob * .45)
        ww = w * width * np.clip(1 + uneven * s.noise(14), .45, 1.7) * (.25 + .75 * np.minimum(step(0, .16, t), step(0, .2, 1 - t)))
        a = 1 - step(ww * .55, ww * 1.15, d)
        rim = np.exp(-((d - ww * 1.35) / (ww * .55)) ** 2)
        tissue = np.maximum(tissue, a)
        height += depth * (rim * .55 - a * .9) * np.minimum(1, ww / 2)
        tone += a * (.16 + .07 * fine) - rim * .13
    return scar(s, tissue, tone, height)


def burn(s, cx, cy, rx, ry, turn=0.0):
    """An old burn: skin gone to smooth, mottled, drawn tissue with a ragged edge and ropes across it."""
    c, n = np.cos(turn), np.sin(turn)
    u, v = ((s.X - cx) * c + (s.Y - cy) * n) / rx, (-(s.X - cx) * n + (s.Y - cy) * c) / ry
    r = np.hypot(u, v) + .17 * s.noise(26) + .075 * s.noise(9)
    a = 1 - step(.72, 1.02, r)
    ropes = np.abs(s.noise(19)); ropes = np.exp(-(ropes / .3) ** 2) * a
    small = s.noise(4.5)
    tone = a * (.13 * s.noise(17) + .07 * small + .12 * ropes - .02) - np.exp(-((r - .98) / .07) ** 2) * .12
    height = a * (.95 * ropes + .22 * small + .5 * s.noise(17))
    return scar(s, a * (.62 + .3 * np.clip(s.noise(17) * .4 + .5, 0, 1)), tone, height)


def ink(s, draw):
    """Ink put in by hand, years ago: the needle's dots run together, spread a little, unevenly deep."""
    a = draw(s)
    a = G(a, .75 * SS) * np.clip(.86 + .12 * s.noise(3) + .1 * s.noise(11), .45, 1.05)
    return s.keep(np.clip(a, 0, 1) * 255)


def strokes(lines, width):
    def draw(s):
        a = np.zeros(s.X.shape); wob = s.noise(7)
        for pts in lines:
            d, t = s.path(pts); w = width * (1 + .16 * wob)
            a = np.maximum(a, 1 - step(w - .5, w + .5, d + .18 * wob))
        return a
    return draw


def dots(at, radius):
    return lambda s: np.max([1 - step(radius - .7, radius + .7, np.hypot(s.X - x, s.Y - y) + .25 * s.noise(5)) for x, y in at], 0)


def spiral(cx, cy, turns, gap, width):
    th = np.linspace(.7, turns * 2 * np.pi, 150)
    def draw(s):
        a = np.zeros(s.X.shape); p = np.stack([cx + gap * th / (2 * np.pi) * np.cos(th), cy + gap * th / (2 * np.pi) * np.sin(th)], -1)
        for i in range(len(p) - 1):
            ab = p[i + 1] - p[i]; f = np.clip(((s.X - p[i, 0]) * ab[0] + (s.Y - p[i, 1]) * ab[1]) / max(ab @ ab, 1e-9), 0, 1)
            a = np.maximum(a, 1 - step(width - .5, width + .5, np.hypot(s.X - p[i, 0] - f * ab[0], s.Y - p[i, 1] - f * ab[1])))
        return a
    return draw


def band(s):
    """A band across the eyes, temple to temple, its edges uneven; the eyes' own openings are no skin and stay clear."""
    mid = 291 + .00022 * (s.X - 512) ** 2; half = (19 + 2 * s.noise(24)) * (1 - .8 * step(80, 205, np.abs(s.X - 512)))
    a = 1 - step(half - 1.2, half + 1.2, np.abs(s.Y - mid) + .8 * s.noise(4))
    a *= step(300, 312, s.X) * (1 - step(712, 724, s.X))
    for x in (444, 580): a *= step(.92, 1.14, np.hypot((s.X - x) / 31, (s.Y - 291) / 12.5))
    return a * np.clip(.78 + .14 * s.noise(9), .4, 1)


MARKS = {
    'brow_cut': (556, 226, 56, 72, lambda s: cut(s, [([(578, 236), (583, 256), (590, 286)], 1)], 2.5)),
    'cheek_slash': (548, 316, 128, 108, lambda s: cut(s, [([(660, 326), (622, 358), (590, 380), (560, 412)], 1), ([(626, 349), (618, 366)], .55)], 2.7)),
    'lip_split': (508, 372, 36, 84, lambda s: cut(s, [([(521, 380), (526, 404), (522, 424), (527, 446)], 1)], 2.2)),
    'eye_line': (416, 214, 56, 170, lambda s: cut(s, [([(439, 224), (446, 250), (447, 270)], 1), ([(445, 313), (441, 340), (434, 374)], 1)], 2.6)),
    'burn_jaw': (300, 380, 150, 150, lambda s: burn(s, 374, 454, 62, 50, .5)),
    'burn_cheek': (574, 296, 152, 164, lambda s: burn(s, 650, 376, 56, 62, -.2)),
    'chin_nick': (478, 456, 52, 32, lambda s: cut(s, [([(486, 466), (502, 473), (520, 471)], 1)], 2.3)),
    'nose_break': (486, 306, 56, 44, lambda s: cut(s, [([(493, 320), (510, 326), (532, 338)], 1)], 2.4, depth=1.3)),
}
INKS = {
    'nine_neck': (648, 540, 60, 92, strokes([[(692, 564), (680, 552), (666, 564), (678, 580), (692, 564)], [(692, 562), (693, 592), (684, 620)]], 3.0)),
    'tally_cheek': (590, 352, 82, 66, strokes([[(606 + 13 * k, 364), (604 + 13 * k, 402)] for k in range(4)] + [[(597, 398), (655, 370)]], 1.9)),
    'tear': (562, 318, 32, 40, lambda s: np.maximum(1 - step(5.2, 6.4, np.hypot(s.X - 577, s.Y - 342)), (1 - step(-.6, .6, np.abs(s.X - 577) - (s.Y - 325) * .37)) * (s.Y > 325) * (s.Y < 342))),
    'chin_lines': (478, 446, 68, 62, strokes([[(x, 454), (512 + (x - 512) * .93, 500)] for x in (490, 504.7, 519.3, 534)], 2.0)),
    'brow_dots': (548, 212, 74, 40, dots([(559, 233), (574, 227), (589, 226), (604, 230)], 3.7)),
    'temple_spiral': (640, 220, 76, 76, spiral(678, 258, 3.1, 9.2, 1.9)),
    'jaw_stripes': (316, 414, 392, 92, strokes([[(512 + m * (112 + 24 * k), 432 + 2 * k), (512 + m * (92 + 24 * k), 490 - 9 * k)] for m in (-1, 1) for k in range(4)], 3.4)),
    'eye_band': (296, 250, 432, 90, band),
}


def main(out, sheet=None):
    os.makedirs(out, exist_ok=True); rows = []
    for name, (x, y, w, h, f) in list(MARKS.items()) + list(INKS.items()):
        s = Sheet(name, x, y, w, h); a = f(s) if name in MARKS else ink(s, f)
        # nothing at a map's edge: it would show as a straight cut on the face
        edge = np.concatenate([(a[..., 3] if a.ndim == 3 else a)[k] for k in (0, -1)] + [(a[..., 3] if a.ndim == 3 else a)[:, k] for k in (0, -1)])
        assert edge.max() < 9, (name, float(edge.max()))
        Image.fromarray(np.clip(a + .5, 0, 255).astype(np.uint8)).save(os.path.join(out, name + '.png'))
        rows.append((name, x, y, w, h))
    return rows


if __name__ == '__main__':
    for r in main(*sys.argv[1:3]): print(*r)
