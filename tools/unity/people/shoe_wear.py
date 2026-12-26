"""Everybody's footwear worn and lore-bound (owner, 2026-10-28: salvaged, patched, layered, taped; no prints or logos, nothing clean but
on the megacity's rich): dust and mud where feet pick them up, the shine and the trainers' prints taken down, bare insteps in open pumps
bound in cloth. Painted on the bases' own body textures, in the shoe's own patch of them and nowhere else; the photograph's leather,
laces and stitching stay under it. The places on the shoe are read from the mesh in the bind pose (flat_shoes.py's soles where they are in use).

    python3 -I tools/unity/people/shoe_wear.py <rocketbox_dir> <dump_dir> <slim_dir or -> <out_dir> [id ...]
"""
import glob, os, struct, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import fbx_mesh
from body_slim import read_dump, weight_on
from flat_shoes import shoe_part

OPEN = {'Business_Female_01', 'Business_Female_03', 'Female_Adult_02', 'Female_Adult_03', 'Female_Adult_05', 'Female_Adult_09', 'Female_Adult_17'}
PRINTED = {'Male_Adult_01': .5, 'Male_Adult_04': .75, 'Male_Adult_06': .4, 'Male_Adult_09': .55, 'Male_Adult_10': .95, 'Male_Adult_12': .75, 'Male_Adult_16': .97,
           'Sports_Male_04': .95, 'Female_Adult_12': .75, 'Sports_Female_02': .6, 'Medical_Male_01': .3, 'Medical_Female_01': .3, 'Male_Adult_20': .3}
DUST = np.array([.44, .37, .29]); MUD = np.array([.21, .165, .12]); CLOTH = np.array([.36, .32, .26])


def noise(p, scale, seed):
    """Smooth noise in space (0..1), the same on both sides of a seam."""
    q = p / scale; i = np.floor(q).astype(np.int64); f = q - i; f = f * f * (3 - 2 * f); out = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                h = (i[:, 0] + dx) * 73856093 ^ (i[:, 1] + dy) * 19349663 ^ (i[:, 2] + dz) * 83492791 ^ seed * 2654435761
                h = (h ^ (h >> 13)) * 1274126177 & 0x7FFFFFFF
                out = out + (h % 10007) / 10006.0 * (f[:, 0] if dx else 1 - f[:, 0]) * (f[:, 1] if dy else 1 - f[:, 1]) * (f[:, 2] if dz else 1 - f[:, 2])
    return out


def fractal(p, scale, seed): return (noise(p, scale, seed) + .5 * noise(p, scale / 2.1, seed + 1) + .25 * noise(p, scale / 4.3, seed + 2)) / 1.75


def step(a, b, x):
    u = np.clip((x - a) / (b - a), 0, 1); return u * u * (3 - 2 * u)


def slim_deltas(path, m):
    D = np.zeros_like(m['P'])
    if path and os.path.exists(path):
        b = open(path, 'rb').read(); n = struct.unpack_from('<i', b, 8)[0]
        a = np.frombuffer(b, dtype=np.dtype([('i', '<i4'), ('d', '<f4', 6)]), offset=12, count=n)
        D[a['i']] = a['d'][:, :3].astype(float) @ np.linalg.inv(m['w2m'][:3, :3]).T
    return D


def texels(uv, W, H):
    """Each triangle's texels with their weights: (triangle, x, y, u, v, w), a texel's margin over its edges for the seams."""
    out = []
    for t, tri in enumerate(uv):
        x, y = tri[:, 0] % 1 * W - .5, (1 - tri[:, 1] % 1) * H - .5
        if np.ptp(x) > W / 2 or np.ptp(y) > H / 2: continue
        d = (y[1] - y[2]) * (x[0] - x[2]) + (x[2] - x[1]) * (y[0] - y[2])
        if abs(d) < 1e-9: continue
        X, Y = np.meshgrid(np.arange(max(0, int(x.min()) - 2), min(W - 1, int(x.max()) + 3) + 1), np.arange(max(0, int(y.min()) - 2), min(H - 1, int(y.max()) + 3) + 1))
        a = ((y[1] - y[2]) * (X - x[2]) + (x[2] - x[1]) * (Y - y[2])) / d; b = ((y[2] - y[0]) * (X - x[2]) + (x[0] - x[2]) * (Y - y[2])) / d; c = 1 - a - b
        # (how far outside, in texels: the barycentric weight over the height of the side)
        L = [np.hypot(x[1] - x[2], y[1] - y[2]), np.hypot(x[2] - x[0], y[2] - y[0]), np.hypot(x[0] - x[1], y[0] - y[1])]
        far = np.maximum.reduce([-a * abs(d) / max(L[0], 1e-6), -b * abs(d) / max(L[1], 1e-6), -c * abs(d) / max(L[2], 1e-6)])
        q = far < 1.6
        out.append(np.c_[np.full(q.sum(), t), X[q], Y[q], a[q], b[q], c[q], far[q]])
    return np.concatenate(out)


def paint(id_, rb, dumps, slims):
    m = max(fbx_mesh.meshes(f'{rb}/{id_}/{id_}.fbx'), key=lambda x: len(x['V'])); V = m['V']
    k = next(j for j, n in enumerate(m['mats']) if n.endswith('_body')); path = glob.glob(f'{rb}/{id_}/*_body_color.jpg')[0]
    img = np.asarray(Image.open(path).convert('RGB')).astype(float) / 255; H, W = img.shape[:2]; new = img.copy()
    meshes, bones = read_dump(f'{dumps}/{id_}.slimdump'); b = next(x for x in meshes if x['body']); D = slim_deltas(slims and f'{slims}/{id_}_slim.bytes', b)
    # the file's vertices are the game's: the same place in the bind pose (centimetres, z up, against metres, y up)
    best = None; low = np.where(b['P'][:, 1] < .32)[0]
    game = np.array([np.concatenate([x['P'] for x in meshes]).min(0), np.concatenate([x['P'] for x in meshes]).max(0)])
    for sx in (1, -1):
        for sz in (1, -1):
            P = np.c_[sx * V[:, 0], V[:, 2], sz * V[:, 1]] / 100; P = P + (game.sum(0) - P.min(0) - P.max(0)) / 2      # (one base's file stands off the origin)
            use = P[:, 1] < .28; near = np.full(len(P), -1); dist = np.zeros(len(P))
            A = P[use]; d2 = ((A[:, None] - b['P'][low][None]) ** 2).sum(-1); near[use] = low[d2.argmin(1)]; dist[use] = np.sqrt(d2.min(1))
            if best is None or dist[use].mean() < best[0]: best = (dist[use].mean(), P, near)
    err, P, near = best; assert err < .004, (id_, err)
    foot = weight_on(b, ['Foot', 'Toe0', 'Calf']) > .5; shoe, _ = shoe_part(b['P'], b['T'], foot)
    inshoe = np.zeros(len(P), bool); inshoe[near >= 0] = shoe[near[near >= 0]]
    T = m['T']; mine = inshoe[T].sum(1) >= 2; q = (m['M'] == k) & (mine | ((id_ in OPEN) & (P[T][:, :, 1].max(1) < .15) & (near[T] >= 0).all(1))); T, uv, mine = T[q], m['UV'][m['TUV'][q]], mine[q]
    moved = P + np.where((near >= 0)[:, None], D[np.maximum(near, 0)], 0)
    tx = texels(uv, W, H); tx = tx[np.argsort(-tx[:, 6], kind='stable')]        # (a texel inside a triangle has the last word)
    t = tx[:, 0].astype(int); x, y = tx[:, 1].astype(int), tx[:, 2].astype(int); w = np.clip(tx[:, 3:6], 0, 1); w /= w.sum(1, keepdims=True)
    p = (moved[T[t]] * w[..., None]).sum(1) * 100; p0 = (P[T[t]] * w[..., None]).sum(1) * 100
    side = np.where(p[:, 0] > 0, 'L', 'R') if bones['Bip01 L Foot'][0] > 0 else np.where(p[:, 0] > 0, 'R', 'L')
    al = np.zeros(len(p)); la = np.zeros(len(p)); end = np.zeros(len(p))
    for s in 'LR':
        f, toe = bones[f'Bip01 {s} Foot'] * 100, bones[f'Bip01 {s} Toe0'] * 100; fw = (toe - f) * [1, 0, 1]; fw /= np.linalg.norm(fw); o = side == s
        al[o] = (p[o] - f) @ fw; la[o] = np.abs((p[o] - f) @ np.cross([0, 1., 0], fw)); end[o] = al[o].max() if o.any() else 0
    # both feet are painted from one patch as a rule: the noise is read on the foot's own axes, so that they agree
    at = np.c_[al + 40, p[:, 1], la + 20]; h = p[:, 1]; c = img[y, x]
    up = 11.0                                                                    # (cm: over the ankle the boot's shaft is the leg's business)
    on = step(up + 1.2, up - .2, p0[:, 1] + 1.2 * (noise(p0, 1.1, 3) - .5))
    lum = c @ [.3, .55, .15]
    # 1. what is printed or brand-new: its contrast and its colour taken down towards the worn material
    k_ = PRINTED.get(id_, 0)
    if k_:
        low_ = np.array(Image.fromarray((img * 255).astype(np.uint8)).resize((W // 24, H // 24), Image.BOX).resize((W, H), Image.BICUBIC)).astype(float) / 255
        base = low_[y, x]; g = (base @ [.3, .55, .15])[:, None]; dull = (g * .75 + base * .25) * np.array([.62, .56, .48]) * (1 + (lum[:, None] - g) * (.35 if k_ < .8 else .10))
        c = c * (1 - k_) + dull * k_
    # 2. the shine and the clean white
    lum = c @ [.3, .55, .15]; cap = .40; c = c * np.where(lum > cap, (cap + (lum - cap) * .35) / np.maximum(lum, 1e-3), 1)[:, None]
    # 3. a bare instep bound in strips of cloth, over the shoe's edge
    if id_ in OPEN:
        o = img[y, x]; skin = step(.03, .10, o[:, 0] - o[:, 2]) * step(.22, .34, o[:, 0]); s_ = (h * .85 - al * .42) / 1.9 + .25 * noise(at, 6, 11); band = s_ - np.floor(s_)
        tone = .82 + .30 * noise(np.c_[np.floor(s_) * 7, np.zeros(len(h)), np.zeros(len(h))], 1.0, 5); weave = .92 + .16 * noise(at * [1, 3, 3], .22, 17)
        edge = 1 - .55 * step(.86, .99, band) - .25 * step(.10, 0, band); wrap = CLOTH * (tone * weave * edge * (.75 + .35 * fractal(at, 3, 23)))[:, None]
        a = skin[:, None]; c = c * (1 - a) + wrap * a
    # 4. dust over all of it, more in the hollows and low down; scuffs at the toe; mud at the sole
    n1, n2 = fractal(at, 4.5, 31), fractal(at, 1.3, 37)
    dust = np.clip(.10 + .55 * np.exp(-h / 3.2) * (.45 + .9 * n1) + .22 * (n1 - .45), 0, .72)[:, None]; c = c * (1 - dust) + DUST * (.55 + .5 * n2)[:, None] * dust
    scuff = (step(end - 7, end - 1, al) * step(.52, .66, n2) * .5)[:, None]; c = c * (1 - scuff) + (c * .4 + .6 * np.array([.42, .36, .30])) * scuff
    mud = (step(2.6, .6, h + 1.6 * (n1 - .5)) * (.45 + .5 * n2))[:, None]; c = c * (1 - mud) + MUD * (.7 + .6 * n2)[:, None] * mud
    bare = step(.03, .10, img[y, x][:, 0] - img[y, x][:, 2]) * step(.22, .34, img[y, x][:, 0]); on = on * np.where(mine[t], 1, bare)      # (off the shoe's own patch only a bare instep is touched)
    on = on[:, None]; new[y, x] = np.clip(img[y, x] * (1 - on) + c * on, 0, 1)
    return path, (new * 255 + .5).astype(np.uint8), err, len(np.unique(y * W + x))


def main(rb, dumps, slims, out, ids):
    os.makedirs(out, exist_ok=True)
    for id_ in ids or sorted(os.path.basename(f)[:-9] for f in glob.glob(dumps + '/*.slimdump')):
        path, new, err, n = paint(id_, rb, dumps, None if slims == '-' else slims)
        os.makedirs(f'{out}/{id_}', exist_ok=True); Image.fromarray(new).save(f'{out}/{id_}/{os.path.basename(path)}', quality=93, subsampling=0)
        print(id_.ljust(24), 'texels', n, 'match', round(err * 1000, 2), 'mm', os.path.getsize(path) // 1024, '->', os.path.getsize(f'{out}/{id_}/{os.path.basename(path)}') // 1024, 'KB')


if __name__ == '__main__':
    a = sys.argv[1:]
    main(a[0], a[1], a[2], a[3], a[4:])
