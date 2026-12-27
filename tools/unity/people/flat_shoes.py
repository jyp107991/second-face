"""High heels made into flat-soled work shoes (owner, 2026-10-28: the wardrobe is lore-bound; nobody walks a wasteland in stilettos).

Rocketbox bakes each base's shoes into the body's own surface, and fifteen of the women stand on heels of 3-7 cm. The skeleton is
the same for all (the ankle 10 cm up), so the foot inside stays as it is and only the shoe changes: the arch's underside is let down
to a flat sole (the welt and the sole's edge with it, the leather between stretched), and the spike is widened to the heel cup's own
outline, a stacked heel as wide as the shoe. Nothing else of the body moves. Written as <id>_slim.bytes, which the import applies
(BodySlim.cs), like the sleeves of the broad men (body_slim.py, whose dump and file format this uses).

    python3 -I tools/unity/people/flat_shoes.py <dump_dir> <out_dir> [id ...]
"""
import os, sys
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from body_slim import read_dump, weight_on, normals_after, write_bytes, smoothstep

BASES = ('Business_Female_01 Business_Female_02 Business_Female_03 Business_Female_04 Female_Adult_02 Female_Adult_04 Female_Adult_05 '
         'Female_Adult_07 Female_Adult_08 Female_Adult_11 Female_Adult_13 Female_Adult_15 Medical_Female_02 rel_FA06k rel_FA10k').split()
NOTCH = 0.6     # cm: the sole's underside between heel and ball, over the ground (a worn stacked heel's edge shows)
FULL = 1.3      # cm: the height over the spike's top at which the heel cup has its full outline
INSET = 0.25    # cm: the heel block inside the cup's outline


TOPS = {'Female_Adult_07': 6.4}     # cm: where the spike meets the cup, for the one heel that is a block already


def islands(n, T):
    """The pieces of the mesh whose corners are shared (cut along the texture's seams)."""
    p = np.arange(n)
    while True:
        q = p.copy(); m = np.minimum(np.minimum(p[T[:, 0]], p[T[:, 1]]), p[T[:, 2]])
        for k in range(3): np.minimum.at(q, T[:, k], m)
        q = q[q]
        if (q == p).all(): return p
        p = q


def shoe_part(P, T, foot):
    """The vertices of the shoe and the foot in it: not a pair of trousers (a piece that reaches the hips), nor the turned hem sewn to it."""
    _, inv = np.unique(np.round(P * 2000).astype(np.int64), axis=0, return_inverse=True); inv = inv.ravel()
    isl = islands(len(P), T); shoe = foot.copy()
    trousers = np.zeros(len(P), bool)
    for k in np.unique(isl[foot]):
        if P[isl == k, 1].max() > 0.60: trousers |= isl == k
    if trousers.any():
        sewn = np.isin(inv, inv[trousers])
        for k in np.unique(isl[foot & ~trousers]):
            on = isl == k
            if P[on, 1].min() > 0.015 and sewn[on].mean() > 0.4: trousers |= on
    return shoe & ~trousers, inv


def cut(Q, T, axis, h):
    y = Q[:, axis] - h; pts = []
    for a, b in ((0, 1), (1, 2), (2, 0)):
        ia, ib = T[:, a], T[:, b]; c = y[ia] * y[ib] < 0
        t = (y[ia][c] / (y[ia][c] - y[ib][c]))[:, None]; pts.append(Q[ia[c]] + t * (Q[ib[c]] - Q[ia[c]]))
    return np.concatenate(pts)


def flatten(m, bones, side, top_at=None):
    """Position deltas (world) for one foot, and what was found."""
    P, T = m['P'], m['T']; D = np.zeros_like(P)
    f, toe = bones[f'Bip01 {side} Foot'], bones[f'Bip01 {side} Toe0']
    fw = (toe - f) * [1, 0, 1]; L = np.linalg.norm(fw) * 100; fw /= np.linalg.norm(fw); lat = np.cross([0, 1.0, 0], fw)
    Q = np.c_[(P - f) @ fw, (P - f) @ lat, P[:, 1]] * 100
    foot = weight_on(m, [f'{side} Foot', f'{side} Toe0', f'{side} Calf']) > 0.5
    shoe, inv = shoe_part(P, T, foot); shoe &= foot
    S = T[shoe[T].all(1)]
    # the spike: from the ground up to where the shoe's under-edge behind the ankle's front is wider than twice the tip
    tip = cut(Q, S, 2, 0.5); tip = tip[tip[:, 0] < 1.5]; tw, tl = np.ptp(tip[:, 1]), np.ptp(tip[:, 0])
    top = 1.0
    for h in np.arange(1.0, 9.0, 0.25):
        c = cut(Q, S, 2, h); c = c[c[:, 0] < tip[:, 0].max() + 0.6]
        if np.ptp(c[:, 1]) > max(1.9 * tw, tw + 1.6) or cut(Q, S, 2, h)[:, 0].min() < tip[:, 0].min() - 1.6: break
        top = h
    if top_at: top = top_at
    front = tip[:, 0].max()                          # the spike's front face
    spike = shoe & (Q[:, 2] < top + 0.35) & (Q[:, 0] < front + 0.8)
    # the cup's outline where the heel has its full width: half-widths by the distance from its back
    c = cut(Q, S, 2, top + FULL + 1.2); c = c[c[:, 0] < 2.5]
    xs = np.linspace(-12.0, 2.0, 57); F = front + 1.0      # (F: how far forward the new heel reaches)
    if len(c) > 5 and c[:, 0].min() < front - 1.5:
        back = c[:, 0].min(); hi, lo = np.zeros(57), np.zeros(57)
        for k, x in enumerate(xs):
            near = c[np.abs(c[:, 0] - max(x, back)) < 0.9]
            near = near if len(near) else c[np.argsort(np.abs(c[:, 0] - x))[:4]]
            hi[k], lo[k] = near[:, 1].max(), near[:, 1].min()
    else:
        # (no cup was modelled: the trousers hang over the heel; an ordinary heel's width about the spike, its back a finger's breadth inside the hem's)
        hem = foot & ~shoe & (Q[:, 2] < top + 3)
        back = max(Q[hem, 0].min() + 1.0, tip[:, 0].min() - 1.6); mid = 0.5 * (tip[:, 1].max() + tip[:, 1].min()); hi, lo = np.full(57, mid + 2.9), np.full(57, mid - 2.9); F = max(F, -0.4)
    # (a rounded back: an ellipse's end over the first three centimetres)
    H, Lw = np.interp(back + 3, xs, hi), np.interp(back + 3, xs, lo); mid = 0.5 * (H + Lw)
    r = np.clip((xs - back) / 3.0, 0, 1); rnd = np.sqrt(1 - (1 - r) ** 2)
    hi = np.where(xs < back + 3, mid + (H - mid) * rnd, hi); lo = np.where(xs < back + 3, mid + (Lw - mid) * rnd, lo)
    R = Q.copy()
    # the arch's underside: its height along the foot, the spike left out; let down with the welt, the side stretched up to the leather
    U = S[~spike[S].any(1)]
    grid = np.arange(back, L + 1.0, 0.25); under = np.full(len(grid), np.nan)
    for k, x in enumerate(grid):
        s = cut(Q, U, 0, x)
        if len(s): under[k] = s[:, 2].min()
    ok = ~np.isnan(under); under = np.interp(grid, grid[ok], under[ok])
    want = NOTCH * (1 - smoothstep(L - 5.0, L - 1.5, grid))
    drop = np.maximum(0, np.interp(Q[:, 0], grid, under) - np.interp(Q[:, 0], grid, want))
    over = Q[:, 2] - np.interp(Q[:, 0], grid, under)
    arch = shoe & ~spike
    # full at the sole and its welt (1.2 cm), gone where the leather is 5.5 cm over the old sole
    R[arch, 2] -= (drop * (1 - smoothstep(1.2, 5.5, over)))[arch]
    R[:, 2] = np.where(arch, np.maximum(R[:, 2], np.minimum(Q[:, 2], np.interp(Q[:, 0], grid, want))), R[:, 2])
    # the heel: every ring of the spike onto the cup's outline, its height kept
    for v in np.where(spike)[0]:
        a, l, y = Q[v]
        ring = spike & (np.abs(Q[:, 2] - y) < 0.45)
        a0, a1 = Q[ring, 0].min(), Q[ring, 0].max(); u = np.clip((a - a0) / max(a1 - a0, 0.3), 0, 1)
        x = back + INSET + u * (F - back - INSET); h_, l_ = np.interp(x, xs, hi) - INSET, np.interp(x, xs, lo) + INSET
        l0, l1 = Q[ring, 1].min(), Q[ring, 1].max(); w = np.clip((l - l0) / max(l1 - l0, 0.3), 0, 1)
        R[v, 0], R[v, 1] = x, l_ + w * (h_ - l_)
    # the cup between: eased out to the same outline, on its own outside only
    cup = shoe & ~spike & (Q[:, 2] < top + FULL + 1.2) & (Q[:, 0] < front + 0.8)
    for v in np.where(cup)[0]:
        a, l, y = Q[v]; ring = shoe & (np.abs(Q[:, 2] - y) < 0.6) & (Q[:, 0] < front + 1.5)
        a0 = Q[ring, 0].min(); u = np.clip((a - a0) / max(F - a0, 0.5), 0, 1); x = back + u * (F - back)
        l0, l1 = Q[ring, 1].min(), Q[ring, 1].max(); w = np.clip((l - l0) / max(l1 - l0, 0.3), 0, 1)
        k = 1 - smoothstep(top + 0.5, top + FULL + 1.2, y)
        R[v, 0] = a + (min(a, x) - a) * k
        R[v, 1] = l + ((np.interp(x, xs, lo) + w * (np.interp(x, xs, hi) - np.interp(x, xs, lo))) - l) * k * (0 if 0.25 < w < 0.75 else 1)
    # the toe: a pointed one rounded, over its last seven centimetres, and up to 1.5 cm shorter
    end = Q[shoe, 0].max(); a0 = end - 7.0; s0 = cut(Q, S, 0, a0); W0 = np.ptp(s0[:, 1]) / 2; c0 = 0.5 * (s0[:, 1].max() + s0[:, 1].min())
    st = np.linspace(a0, end - 0.15, 30); hw, ct = np.zeros(30), np.zeros(30)
    for k, x in enumerate(st):
        s = cut(Q, S, 0, x)
        hw[k], ct[k] = (np.ptp(s[:, 1]) / 2, 0.5 * (s[:, 1].max() + s[:, 1].min())) if len(s) > 1 else (hw[max(k - 1, 0)], ct[max(k - 1, 0)])
    need = W0 * np.maximum(1 - ((st - a0) / (end - a0 + 0.35)) ** 2.6, 0.05) ** 0.5
    wide = np.clip(need / np.maximum(hw, 0.2), 1.0, 2.2); point = float(np.clip((wide[-9:-3].mean() - 1.08) / 0.5, 0, 1))
    toe_v = shoe & (Q[:, 0] > a0); q = Q[toe_v, 0]
    k_ = 1 + (np.interp(q, st, wide) - 1) * min(1.0, 2 * point); c_ = np.interp(q, st, ct)
    R[toe_v, 1] = c_ + (c0 - c_) * 0.25 * point * smoothstep(a0, end, q) + (Q[toe_v, 1] - c_) * k_
    R[toe_v, 0] = q - 1.5 * point * smoothstep(a0, end, q)
    # (corners split for their texture stand on one point: they move as one)
    M = R - Q
    for ax in range(3):
        s = np.bincount(inv, M[:, ax]); n = np.bincount(inv); M[:, ax] = (s / n)[inv]
    M[~shoe] = 0
    D = (M[:, :1] * fw + M[:, 1:2] * lat + M[:, 2:] * [0, 1.0, 0]) / 100
    return D, dict(tip=(round(tl, 1), round(tw, 1)), top=top, back=round(back, 1), front=round(front, 1), shoe=int(shoe.sum()), spike=int(spike.sum()), arch=round(float(np.nanmax(under)), 1), point=round(point, 2))


def main(dump_dir, out_dir, ids):
    os.makedirs(out_dir, exist_ok=True)
    for id_ in ids or BASES:
        meshes, bones = read_dump(os.path.join(dump_dir, id_ + '.slimdump')); body = next(m for m in meshes if m['body'])
        D = np.zeros_like(body['P']); rep = {}
        for s in 'LR':
            d, rep[s] = flatten(body, bones, s, TOPS.get(id_)); D += d
        n = write_bytes(os.path.join(out_dir, id_ + '_slim.bytes'), body, D, normals_after(body, D))
        low = (body['P'] + D)[:, 1].min() * 100
        print(id_.ljust(20), 'moved', n, 'most', round(float(np.linalg.norm(D, axis=1).max()) * 100, 1), 'cm; lowest', round(float(body['P'][:, 1].min()) * 100, 2), '->', round(float(low), 2), rep['L'])


if __name__ == '__main__':
    a = sys.argv[1:]
    main(a[0], a[1], a[2:])
