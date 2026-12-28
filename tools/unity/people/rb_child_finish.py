"""What the outfit bake (rb_outfit.py) leaves to do on the library's three children (V175), on their own photographs and in their own
layout: bare skin the bake took for cloth given back, a brand's line taken off a hem, the clean trainers worn as everybody's are
(shoe_wear.py's dust, mud and scuffs, read from the bake's map in place of the game's mesh). Everything at the installed size, 1024.
Usage: python3 rb_child_finish.py <maps dir> <textures dir (rblib)> <bake dir> <out dir> [id ...]"""
import glob, json, os, shutil, sys
import numpy as np
from PIL import Image
from scipy import ndimage

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from shoe_wear import DUST, MUD, fractal, noise, step

N = 1024
# bare skin the bake cannot tell from cloth (dark skin and its paler palms): boxes of the layout, x0 y0 x1 y1 in shares of it
BARE = {'Male_Child_02': [(0, .60, .345, 1), (.66, .60, 1, 1), (0, .228, .31, .430), (.69, .228, 1, .430)]}
# a maker's line on the cloth: painted over with the cloth round it
MARKS = {'Female_Child_01': [(.560, .700, .625, .738)]}
# the shoes' own cloth and rubber as photographed: how much of its colour and contrast goes (shoe_wear.py's PRINTED)
SHOES = {'Female_Child_01': .8, 'Male_Child_01': .55, 'Male_Child_02': 0}


def read(path, size=N):
    im = Image.open(path)
    return np.stack([np.asarray(c.resize((size, size), Image.LANCZOS), float) for c in im.split()], -1) / 255      # (each channel alone: the mask's alpha is wear)


def box(b): return slice(int(b[1] * N), int(b[3] * N)), slice(int(b[0] * N), int(b[2] * N))


def wear_shoes(col, photo, m, much):
    """shoe_wear.py's paint on the texels the feet carry: al along the foot from its heel, la across it, h over the ground (cm)."""
    P = m['POS'].astype(float); foot = (m['REG'] == 8) & np.isfinite(P[..., 0]); y, x = np.where(foot); p = P[y, x] * 100
    al, la, end = np.zeros(len(p)), np.zeros(len(p)), np.zeros(len(p))
    for o in (p[:, 0] > 0, p[:, 0] < 0):
        q = p[o, :2]; c = q.mean(0); w, v = np.linalg.eigh(np.cov((q - c).T)); f = v[:, 1] * np.sign(v[1, 1])
        a = (q - c) @ f; al[o] = a - a.min(); la[o] = np.abs((q - c) @ np.array([-f[1], f[0]])); end[o] = al[o].max()
    h = p[:, 2]; at = np.c_[al + 40, h, la + 20]; c = col[y, x].copy(); o0 = c.copy()
    skin = step(.03, .10, photo[y, x][:, 0] - photo[y, x][:, 2]) * step(.12, .2, photo[y, x][:, 0]) if much == 0 else np.zeros(len(h))
    if much:
        low = np.stack([ndimage.uniform_filter(col[..., k] * foot, 25) for k in range(3)], -1) / np.maximum(ndimage.uniform_filter(foot.astype(float), 25), 1e-3)[..., None]
        base = low[y, x]; lum = c @ [.3, .55, .15]; g = (base @ [.3, .55, .15])[:, None]
        dull = (g * .75 + base * .25) * np.array([.62, .56, .48]) * (1 + (lum[:, None] - g) * (.35 if much < .8 else .10)); c = c * (1 - much) + dull * much
    lum = c @ [.3, .55, .15]; cap = .40; c = c * np.where(lum > cap, (cap + (lum - cap) * .35) / np.maximum(lum, 1e-3), 1)[:, None]
    n1, n2 = fractal(at, 4.5, 31), fractal(at, 1.3, 37)
    dust = np.clip(.10 + .55 * np.exp(-h / 3.2) * (.45 + .9 * n1) + .22 * (n1 - .45), 0, .72)[:, None] * (1 - .6 * skin)[:, None]; c = c * (1 - dust) + DUST * (.55 + .5 * n2)[:, None] * dust
    scuff = (step(end - 7, end - 1, al) * step(.52, .66, n2) * .5 * (1 - skin))[:, None]; c = c * (1 - scuff) + (c * .4 + .6 * np.array([.42, .36, .30])) * scuff
    mud = (step(2.6, .6, h + 1.6 * (n1 - .5)) * (.45 + .5 * n2) * (1 - .5 * skin))[:, None]; c = c * (1 - mud) + MUD * (.7 + .6 * n2)[:, None] * mud
    on = step(12.2, 10.8, h + 1.2 * (noise(at, 1.1, 3) - .5))[:, None]; col[y, x] = np.clip(o0 * (1 - on) + c * on, 0, 1)
    return len(h)


def main(maps, src, bake, out, ids):
    for id_ in ids or sorted(SHOES):
        m = np.load(f'{maps}/{id_}.npz'); b = str(m['body_mat'][0]); assert m['REG'].shape == (N, N)
        col = read(f'{bake}/{id_}/{b}_color.jpg'); dye = read(f'{bake}/{id_}/{b}_dye.png'); photo = read(f'{src}/{id_}/{b}_color.jpg'); said = []
        for q in BARE.get(id_, ()):
            s = box(q); said.append(int((dye[s][..., :3].max(-1) > .3).sum())); col[s] = photo[s]; dye[s] = 0
        for q in MARKS.get(id_, ()):
            s = box(q); a = col[s]; w = ndimage.uniform_filter(a.mean(-1), 31); odd = ndimage.binary_dilation(np.abs(a.mean(-1) - np.median(a.mean(-1))) > .035, iterations=3)
            keep = (~odd).astype(float); k = np.maximum(ndimage.gaussian_filter(keep, 6), 1e-3)
            fill = np.stack([ndimage.gaussian_filter(a[..., c] * keep, 6) / k for c in range(3)], -1); a[odd] = fill[odd]; col[s] = a; said.append(('mark', int(odd.sum())))
        n = wear_shoes(col, photo, m, SHOES[id_]); os.makedirs(f'{out}/{id_}', exist_ok=True)
        Image.fromarray((col * 255 + .5).astype(np.uint8)).save(f'{out}/{id_}/{b}_color.jpg', quality=95, subsampling=0)
        Image.fromarray((np.clip(dye, 0, 1) * 255 + .5).astype(np.uint8), 'RGBA').save(f'{out}/{id_}/{b}_dye.png', optimize=True)
        shutil.copy(f'{bake}/{id_}/outfit.json', f'{out}/{id_}/outfit.json'); print(id_, 'given back or painted over', said, '; shoe texels', n)


if __name__ == '__main__': main(*sys.argv[1:5], sys.argv[5:])
