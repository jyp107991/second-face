"""rb_uv_islands.py without Blender: each material's triangles in the layout (u, v of the three corners), read from the FBX by fbx_mesh.py.
Usage: python3 rb_uv_islands_np.py <Rocketbox people dir> <out dir> [person ...]"""
import os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbx_mesh

src, out, only = sys.argv[1], sys.argv[2], set(sys.argv[3:]); os.makedirs(out, exist_ok=True)
for person in sorted(os.listdir(src)):
    f = os.path.join(src, person, person + '.fbx')
    if not os.path.isfile(f) or (only and person not in only): continue
    tris = {}
    for m in fbx_mesh.meshes(f):
        for k, name in enumerate(m['mats']):
            q = m['M'] == k
            if q.any(): tris.setdefault(name.split('.')[0], []).append(m['UV'][m['TUV'][q]].astype(np.float32))
    np.savez_compressed(os.path.join(out, person + '.npz'), **{k: np.concatenate(v) for k, v in tris.items()})
    print(person, {k: sum(len(a) for a in v) for k, v in tris.items()})
