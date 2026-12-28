"""The outfit bake's view of a Rocketbox body without Blender (rb_outfit_map.py's twin, read from the FBX itself by fbx_mesh.py):
for every texel of the body texture, where on the body it lies (POS), which way it faces (NRM), which part carries it (REG) and
which piece of the layout it is on (ISL). Checked against bodies the Blender script made: see data/rb_outfit_map_check.txt.
Usage: python3 rb_outfit_map_np.py <person fbx> <out npz> [size, default 1024]"""
import os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbx_mesh as F

REGIONS = ['torso', 'neck', 'upperarm', 'forearm', 'hand', 'hip', 'thigh', 'calf', 'foot', 'head']


def region_of(bone):
    b = bone.lower()
    if any(k in b for k in ('head', 'eye', 'jaw', 'lip', 'brow', 'cheek', 'tongue')): return 9
    if 'neck' in b: return 1
    if 'finger' in b or 'hand' in b: return 4
    if 'forearm' in b: return 3
    if 'upperarm' in b or 'clavicle' in b: return 2
    if 'toe' in b or 'foot' in b: return 8
    if 'calf' in b: return 7
    if 'thigh' in b: return 6
    if 'pelvis' in b: return 5
    return 0


def body(path):
    top = F.read(path); obj = F.find(top, 'Objects')[0][2]; con = F.find(top, 'Connections')[0][2]
    models = {k[1][0]: k[1][1].split(b'\0')[0].decode('latin1') for k in F.find(obj, 'Model')}
    below = {}
    for c in con: below.setdefault(c[1][2], []).append(c[1][1])
    geo = max((g for g in F.find(obj, 'Geometry') if F.find(g[2], 'PolygonVertexIndex')), key=lambda g: len(F.find(g[2], 'Vertices')[0][1][0]))
    mesh = max(F.meshes(path), key=lambda m: len(m['V']))
    n = len(mesh['V'])
    RW = np.zeros((n, len(REGIONS)), np.float64); head = {}; world = None
    skins = [x for x in below.get(geo[1][0], []) if any(d[1][0] == x and d[1][2] == b'Skin' for d in F.find(obj, 'Deformer'))]
    for d in F.find(obj, 'Deformer'):
        if d[1][2] != b'Cluster' or not any(d[1][0] in below.get(s, []) for s in skins): continue
        bone = next((models[x] for x in below.get(d[1][0], []) if x in models), None)
        link = F.find(d[2], 'TransformLink')[0][1][0].reshape(4, 4); tr = F.find(d[2], 'Transform')[0][1][0].reshape(4, 4)
        head[bone] = link[3, :3]
        if world is None: world = tr @ link            # (row vectors: the mesh in the bone's frame, then the bone in the world)
        ix = F.find(d[2], 'Indexes')
        if ix: np.add.at(RW, (ix[0][1][0], region_of(bone)), F.find(d[2], 'Weights')[0][1][0])
    return mesh, RW / np.maximum(RW.sum(1, keepdims=True), 1e-6), head, world


def main(path, out, N=1024):
    mesh, RW, head, world = body(path)
    root_ = next(b for b in head if b.endswith(' Pelvis'))[:-len(' Pelvis')]      # (Bip01, or a child's Bip02)
    head = {b.replace(root_, 'Bip01', 1): v for b, v in head.items()}
    Pw = mesh['V'] @ world[:3, :3] + world[3, :3]
    up = head['Bip01 Head'] - head['Bip01 Pelvis']; k = int(np.argmax(np.abs(up))); za = np.zeros(3); za[k] = np.sign(up[k])
    hl, hr = head['Bip01 L Thigh'], head['Bip01 R Thigh']
    xa = hl - hr; xa -= za * (xa @ za); xa /= np.linalg.norm(xa); ya = np.cross(za, xa)
    toe = head.get('Bip01 L Toe0', head['Bip01 L Foot'])
    if (toe - head['Bip01 L Foot']) @ ya < 0: ya, xa = -ya, -xa
    c = (hl + hr) / 2
    P = np.stack([(Pw - c) @ xa, (Pw - c) @ ya, Pw @ za], 1) / 100.0; P[:, 2] -= P[:, 2].min(); height = float(P[:, 2].max())
    T, TUV, UV = mesh['T'], mesh['TUV'], mesh['UV']
    keep = np.array([mesh['mats'][m].endswith('_body') for m in range(len(mesh['mats']))])[mesh['M']]
    fn = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); fu = fn / np.maximum(np.linalg.norm(fn, axis=1, keepdims=True), 1e-12)
    VN = np.zeros_like(P)                                  # (each corner's turn weighs its face, as Blender's vertex normals)
    for a in range(3):
        u = P[T[:, (a + 1) % 3]] - P[T[:, a]]; v = P[T[:, (a + 2) % 3]] - P[T[:, a]]
        ang = np.arccos(np.clip((u * v).sum(1) / np.maximum(np.linalg.norm(u, axis=1) * np.linalg.norm(v, axis=1), 1e-12), -1, 1))
        np.add.at(VN, T[:, a], fu * ang[:, None])
    VN /= np.maximum(np.linalg.norm(VN, axis=1, keepdims=True), 1e-9)
    T, TUV = T[keep], TUV[keep]
    root = np.arange(len(T))

    def find(i):
        while root[i] != i: root[i] = root[root[i]]; i = root[i]
        return i
    edge = {}
    for f in range(len(T)):
        for a in range(3):
            i, j = T[f, a], T[f, (a + 1) % 3]; p, q = UV[TUV[f, a]], UV[TUV[f, (a + 1) % 3]]
            if i > j: i, j, p, q = j, i, q, p
            for g, p2, q2 in edge.get((i, j), ()):
                if np.abs(p - p2).sum() < 1e-5 and np.abs(q - q2).sum() < 1e-5:
                    ra, rb = find(f), find(g)
                    if ra != rb: root[ra] = rb
            edge.setdefault((i, j), []).append((f, p, q))
    POS = np.full((N, N, 3), np.nan, np.float32); NRM = np.zeros((N, N, 3), np.float32)
    REG = np.full((N, N), 255, np.uint8); ISL = np.full((N, N), -1, np.int32); ids = {}
    for f in range(len(T)):
        iid = ids.setdefault(find(f), len(ids)); uv = UV[TUV[f]]; vi = T[f]
        px = uv[:, 0] * N; py = (1 - uv[:, 1]) * N
        x0, x1 = int(max(px.min() - 1, 0)), int(min(px.max() + 2, N)); y0, y1 = int(max(py.min() - 1, 0)), int(min(py.max() + 2, N))
        if x1 <= x0 or y1 <= y0: continue
        d = (px[1] - px[0]) * (py[2] - py[0]) - (px[2] - px[0]) * (py[1] - py[0])
        if abs(d) < 1e-12: continue
        gx, gy = np.meshgrid(np.arange(x0, x1) + 0.5, np.arange(y0, y1) + 0.5)
        w1 = ((gx - px[0]) * (py[2] - py[0]) - (px[2] - px[0]) * (gy - py[0])) / d
        w2 = ((px[1] - px[0]) * (gy - py[0]) - (gx - px[0]) * (py[1] - py[0])) / d
        w0 = 1 - w1 - w2; ins = (w0 >= -0.01) & (w1 >= -0.01) & (w2 >= -0.01)
        if not ins.any(): continue
        W = np.stack([w0[ins], w1[ins], w2[ins]], 1); yy, xx = gy[ins].astype(int), gx[ins].astype(int)
        POS[yy, xx] = W @ P[vi]; n = W @ VN[vi]; NRM[yy, xx] = n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
        REG[yy, xx] = np.argmax(W @ RW[vi], 1).astype(np.uint8); ISL[yy, xx] = iid
    mats = [m for m in mesh['mats'] if m.endswith('_body')]
    np.savez_compressed(out, POS=POS.astype(np.float16), NRM=(NRM * 127).astype(np.int8), REG=REG, ISL=ISL, height=height,
                        regions=np.array(REGIONS), body_mat=np.array(mats))
    print('outfit map', os.path.basename(path), N, 'px;', len(ids), 'pieces; height', round(height, 3), 'm; texels', int((REG != 255).sum()),
          '; parts', {REGIONS[r]: int((REG == r).sum()) for r in range(10)})


if __name__ == '__main__': main(sys.argv[1], sys.argv[2], int(sys.argv[3]) if len(sys.argv) > 3 else 1024)
