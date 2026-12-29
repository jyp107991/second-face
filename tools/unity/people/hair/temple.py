"""temple.py <head texture>...: the pale band an older, thicker head of hair left on a toned skin at the temples, evened out: no broad patch of the face's edge is lighter than the
cheek beside it. Only broad light is changed (some 25 points of 1024 and wider); pores, scars and stubble stay as photographed."""
import sys, numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter as G
yy, xx = np.mgrid[0:1024, 0:1024].astype(np.float32); r = np.hypot((xx - 512) / 200, (yy - 330) / 215); ring = np.clip((r - .62) / .16, 0, 1) * np.clip((1.22 - r) / .12, 0, 1) * np.clip((360 - yy) / 50, 0, 1)
for p in sys.argv[1:]:
    im = Image.open(p).convert('RGB'); s = im.size; a = (np.asarray(im.resize((1024, 1024), 1), np.float32) / 255) ** 2.2; l = a @ np.array([.2126, .7152, .0722]); cheek = np.median(np.r_[a[345:395, 400:440].reshape(-1, 3), a[345:395, 584:624].reshape(-1, 3)], 0); cl = float(cheek @ np.array([.2126, .7152, .0722]))
    skin = (l > cl * .45).astype(np.float32); broad = np.stack([G(a[..., c] * skin, 12) for c in range(3)], -1) / np.maximum(G(skin, 12), .05)[..., None]; bl = broad @ np.array([.2126, .7152, .0722])
    k = np.clip((bl / cl - 1.0) / .12, 0, 1) * ring * skin; to = a * (cheek / np.maximum(broad, 1e-4)); a = a * (1 - k[..., None]) + to * k[..., None]
    Image.fromarray((np.clip(a, 0, 1) ** (1 / 2.2) * 255 + .5).astype(np.uint8)).resize(s, 1).save(p, quality=93); print(p.split('/')[-1], 'cheek %.3f' % cl, 'points evened', int((k > .3).sum()))
