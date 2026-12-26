"""Heads made after the library was measured (the 19 opened from under a cap or a wrap, data/opened_v1.json), measured as the
library's were (rocketbox_features.py's landmarks on each head's own mesh, in its eyes' frame) and put beside them in
rocketbox_features.json, so that the sculptor's sliders know their room too: without it a slider ran to its full unit on
them (a chin 21 mm longer). The library's own spread is left as it was measured. Needs no Blender: the mesh and the eye
bones' bind pose are read straight from the FBX. It first measures heads already recorded and stops if they differ.
Usage: python3 rocketbox_features_add.py <People/Rocketbox> <data/opened_v1.json> <data/rocketbox_features.json>"""
import json, os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import rocketbox_features as rf
from fbx_mesh import read

CHECK = ['Female_Adult_03', 'Business_Female_01', 'Male_Adult_04', 'Business_Male_05', 'Medical_Female_02']


def kids(n, name): return [k for k in n[2] if k[0] == name]


def head(path):
    """The head's vertices (mm, the middle of the eyes at the origin, x to the left eye, y back, z up) and triangles."""
    top = read(path)
    obj = next(t for t in top if t[0] == 'Objects'); con = next(t for t in top if t[0] == 'Connections')
    named = {o[1][0]: (o[0], o[1][1].split(b'\0')[0].decode()) for o in obj[2]}
    under = {}
    for c in con[2]: under.setdefault(c[1][2], []).append(c[1][1])
    best = None
    for g in obj[2]:
        if g[0] != 'Geometry' or g[1][2] != b'Mesh': continue
        V = kids(g, 'Vertices')[0][1][0].reshape(-1, 3)
        if best is None or len(V) > len(best[1]): best = (g, V)
    g, V = best
    model = next(c[1][2] for c in con[2] if c[1][1] == g[1][0])
    mats = [named[x][1] for x in under.get(model, []) if named.get(x, ('',))[0] == 'Material']
    of = kids(kids(g, 'LayerElementMaterial')[0], 'Materials')[0][1][0]
    want = {i for i, m in enumerate(mats) if m.endswith('_head')}
    T, face, p = [], [], 0
    for i in kids(g, 'PolygonVertexIndex')[0][1][0]:
        face.append(~i if i < 0 else i)
        if i < 0:
            if (of[p] if len(of) > 1 else of[0]) in want: T += [(face[0], face[k], face[k + 1]) for k in range(1, len(face) - 1)]
            face = []; p += 1
    eye = {}
    for d in obj[2]:
        if d[0] != 'Deformer' or d[1][2] != b'Cluster': continue
        for b in under.get(d[1][0], []):
            n = named.get(b, ('', ''))[1]
            if n.endswith((' LEye', ' REye')):
                x, y, z = kids(d, 'TransformLink')[0][1][0].reshape(4, 4)[3, :3]
                eye[n[-4]] = np.array([x, -z, y])   # the bones are kept y up, the mesh z up
    a, b = eye['L'], eye['R']
    x = (a - b) / np.linalg.norm(a - b); z = np.array([0, 0, 1.0]); z -= x * z.dot(x); z /= np.linalg.norm(z); y = np.cross(z, x)
    if y[1] < 0: y = -y
    T = np.array(T); used = np.unique(T); back = np.full(len(V), -1); back[used] = np.arange(len(used))
    W = V[used] - (a + b) / 2
    return np.stack([W @ x, W @ y, W @ z], -1).astype(np.float32).astype(float) * 10, back[T]


def limits(own, dist, eff):
    """Each slider's reach on this head (as rocketbox_features.main)."""
    lim = {}
    for sid in rf.SLIDERS:
        r = [-1.0, 1.0]
        for side, by in eff[sid].items():
            units = 1.0
            for f, mm in by.items():
                if abs(mm) < 0.4 or not np.isfinite(own[f]): continue
                lo, hi = dist[f]['lo'], dist[f]['hi']
                if dist[f].get('fixed'): lo, hi = own[f] - 1.645 * dist[f]['sd'], own[f] + 1.645 * dist[f]['sd']
                units = min(units, float(np.clip(((hi if mm > 0 else lo) - own[f]) / mm, 0, 1)))
            r[1 if side == 'incr' else 0] = units if side == 'incr' else -units
        lim[sid] = [round(r[0], 3), round(r[1], 3)]
    return lim


def main(people, opened, out):
    d = json.load(open(out))
    measure = lambda n: rf.Face(*head(os.path.join(people, n, n + '.fbx'))).measures()
    for n in CHECK:
        m, was = measure(n), d['faces'][n]
        off = max(abs(m[k] - v) for k, v in was['features'].items() if np.isfinite(v))
        lim = limits(m, d['sexes'][was['sex']]['features'], d['mm_per_unit'])
        slid = max(abs(a - b) for k in lim for a, b in zip(lim[k], was['limits'][k]))
        assert off <= 0.06 and slid <= 0.002, f'{n}: {off:.2f} mm, {slid:.3f} units from the record'
    for j in json.load(open(opened))['jobs']:
        own = measure(j['name'])
        src = d['faces'].get(j['source_head'])
        far = {k: round(own[k] - v, 1) for k, v in src['features'].items() if abs(own[k] - v) > 2} if src else {}
        d['faces'][j['name']] = {'sex': j['sex'], 'features': {k: round(float(v), 1) for k, v in own.items()},
                                 'limits': limits(own, d['sexes'][j['sex']]['features'], d['mm_per_unit'])}
        print(j['name'], 'over 2 mm from', j['source_head'], far)
    json.dump(d, open(out + '.tmp', 'w'), indent=1); os.replace(out + '.tmp', out)


if __name__ == '__main__': main(*sys.argv[1:4])
