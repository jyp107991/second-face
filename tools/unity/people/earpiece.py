"""The coiled wire of a police earpiece taken off a base's neck (the wardrobe is lore-bound: nobody here is on a radio net).

cap_Police_Male_04n's head mesh carries it as two loose strips behind the neck. Each strip is drawn into one point inside the neck, so
nothing of it shows. Written as <id>_slim.bytes, which the import applies (BodySlim.cs; dump and file format of body_slim.py).

    python3 -I tools/unity/people/earpiece.py <dump_dir> <out_dir>
"""
import os, sys
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from body_slim import read_dump, write_bytes

BASE = 'cap_Police_Male_04n'
MOST = 40       # triangles: a loose strip has no more


def pieces(P, T):
    """The connected pieces of the mesh, its points told by where they lie."""
    w = np.unique(np.round(P, 5), axis=0, return_inverse=True)[1].ravel(); t = w[T]; p = np.arange(w.max() + 1)
    while True:
        q = p.copy(); m = p[t].min(1)
        for k in range(3): np.minimum.at(q, t[:, k], m)
        q = q[q]
        if (q == p).all(): return p[w]
        p = q


def main(dump_dir, out_dir):
    meshes, bones = read_dump(os.path.join(dump_dir, BASE + '.slimdump')); m = next(x for x in meshes if x['body'])
    P, T = m['P'], m['T']; of = pieces(P, T); D = np.zeros_like(P); ids, n = np.unique(of[T[:, 0]], return_counts=True)
    top = P[:, 1].max(); done = 0
    for c in ids[n <= MOST]:
        v = np.where(of == c)[0]; Q = P[v]; mid = Q.mean(0)
        if not (0.08 < np.ptp(Q[:, 1]) < 0.12 and np.ptp(Q[:, 0]) < 0.02 and 0.1 < top - mid[1] < 0.26): continue    # upright, thin, behind the neck
        near = (abs(P[:, 1] - mid[1]) < 0.03) & (abs(P[:, 0]) < 0.09) & (of != c); inside = np.array([P[near, 0].mean(), mid[1], (P[near, 2].min() + P[near, 2].max()) / 2])
        D[v] = inside - Q; done += 1; print(f'strip of {n[ids == c][0]} triangles at {mid.round(3)} drawn to {inside.round(3)}')
    assert done == 2, done
    print(write_bytes(os.path.join(out_dir, BASE + '_slim.bytes'), m, D, m['N']), 'points moved')


if __name__ == '__main__': main(*sys.argv[1:3])
