"""eyewear_head.py: a head for eyewear.py out of a person's FBX (head, hair and lashes; points, normals, triangles) in its frame: from between the eyes, x to the body's left hand
minus, y up, z ahead (m), where Game/Play/Eyewear.cs finds it from the bones of the eyes (the eyes' middle lies 0.5 mm over their bones and 9.1 mm before them).
    blender -b --python tools/unity/people/eyewear_head.py -- <out.npz> <id>=<fbx> [...]
    SKIN=own_F3      whose loose hair is left out: the arms of glasses go under it"""
import bpy, sys, os, numpy as np
out, *who = sys.argv[sys.argv.index('--') + 1:]; Z = {}; SKIN = os.environ.get('SKIN', '').split(',')
for a in who:
    i, f = a.split('=', 1); bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f)
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); me = max((o for o in bpy.data.objects if o.type == 'MESH'), key=lambda o: len(o.data.vertices)); d = me.data; d.calc_loop_triangles()
    b = {n: np.array(arm.matrix_world @ arm.data.bones[n].head_local) for n in ('Bip01 LEye', 'Bip01 REye', 'Bip01 MNose')}; mid = (b['Bip01 LEye'] + b['Bip01 REye']) / 2; left = b['Bip01 LEye'] - b['Bip01 REye']; assert left[0] > .05, left
    M = np.array(me.matrix_world); names = [m.name.split('.')[0] for m in d.materials]; use = [k for k, n in enumerate(names) if not n.endswith('_body') and not (i in SKIN and n.endswith('_hair'))]      # (SKIN: made hair stands clear of the temples, and the arms of her glasses run between it and her skin)
    T = np.array([t.vertices for t in d.loop_triangles if t.material_index in use]); V = np.array([v.co for v in d.vertices]) @ M[:3, :3].T + M[:3, 3]; N = np.array([v.normal for v in d.vertices]) @ np.linalg.inv(M[:3, :3]); N /= np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9)
    ix, inv = np.unique(T, return_inverse=True); f_ = lambda q: np.stack([-q[:, 0], q[:, 2], -q[:, 1]], 1)
    # as the game puts it on (Eyewear.cs, Wear): sized by how far apart the eyes' bones are, tilted by where the nose's bone lies. Without this a strap was 8 % too small for a face with its eyes close together, and sank into the hair
    size = np.linalg.norm(left) / .06; o = f_((b['Bip01 MNose'] - mid)[None])[0]; g = np.arctan2(-o[1], o[2]) - np.arctan2(.02776, .03901); c, s = np.cos(g), np.sin(g); R = np.array([[1, 0, 0], [0, c, s], [0, -s, c]])      # (nose further down than the library's: the frame leans forward by g)
    print('frame', i, 'size', round(size, 4), 'lean', round(float(np.degrees(g)), 2))
    Z[i + '_P'] = (f_(V[ix] - mid) @ R.T / size - [0, .0005, .0091]).astype('f4'); Z[i + '_N'] = (f_(N[ix]) @ R.T).astype('f4'); Z[i + '_T'] = inv.reshape(-1, 3)[:, ::-1].astype('i4')
    print('HEAD', i, len(ix), len(T), Z[i + '_P'].min(0).round(4), Z[i + '_P'].max(0).round(4))
np.savez_compressed(out, **Z)
