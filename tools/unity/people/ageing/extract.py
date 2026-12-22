"""Every Rocketbox person's head as the game has it, out of their FBX: the head material's triangles (positions, texture coordinates,
corner normals), the cut-out material's triangles near the head (hair, lashes), the eyes' bones, and which shape keys it
carries; the shapes asked for kept as offsets. Usage: blender -b --python extract.py -- <people dir> <out dir> [shape,shape,..] (as listed below)"""
import bpy, sys, os, glob
import numpy as np
SHAPES = ('aged,eye-height2-decr,nose-scale-vert-incr,nose-point-down,ear-scale-incr,mouth-upperlip-volume-decr'
          ',mouth-lowerlip-volume-decr,mouth-angles-down,neck-double-incr,eye-bag-incr,mouth-laugh-lines-out,eyebrows-trans-down'
          ',chin-width-incr,chin-height-incr,nose-scale-depth-decr,mouth-trans-forward,chin-bones-decr,chin-prognathism-incr')
src, out, shapes = (sys.argv[sys.argv.index('--') + 1:] + [SHAPES])[:3]
shapes = shapes.split(',')
for fbx in sorted(glob.glob(os.path.join(src, '*', '*.fbx'))):
    name = os.path.basename(fbx)[:-4]
    dst = os.path.join(out, name + '.npz')
    if os.path.exists(dst): continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=fbx)
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    meshes = [o for o in bpy.data.objects if o.type == 'MESH']
    mesh = max(meshes, key=lambda o: len(o.data.vertices))
    me = mesh.data; M = np.array(mesh.matrix_world)
    def coords(src_):
        a = np.zeros(len(src_) * 3); src_.foreach_get('co', a); return a.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3]
    V = coords(me.vertices)
    bone = lambda n: np.array((arm.matrix_world @ arm.data.bones[n].head_local)[:])
    eL, eR = bone('Bip01 LEye'), bone('Bip01 REye'); mid = (eL + eR) / 2
    me.calc_loop_triangles()
    nt = len(me.loop_triangles)
    tv = np.zeros(nt * 3, int); me.loop_triangles.foreach_get('vertices', tv); tv = tv.reshape(-1, 3)
    tl = np.zeros(nt * 3, int); me.loop_triangles.foreach_get('loops', tl); tl = tl.reshape(-1, 3)
    tm = np.zeros(nt, int); me.loop_triangles.foreach_get('material_index', tm)
    uv = np.zeros(len(me.loops) * 2); me.uv_layers.active.data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
    ln = np.zeros(len(me.loops) * 3); me.corner_normals.foreach_get('vector', ln); ln = ln.reshape(-1, 3) @ np.linalg.inv(M[:3, :3])
    ln /= np.maximum(np.linalg.norm(ln, axis=1, keepdims=True), 1e-9)
    mats = [s.material.name if s.material else '' for s in mesh.material_slots]
    hm = [i for i, n in enumerate(mats) if n.split('.')[0].endswith('_head')]
    om = [i for i, n in enumerate(mats) if n.split('.')[0].endswith('_opacity')]
    h = np.isin(tm, hm); o = np.isin(tm, om) & (V[tv].mean(1)[:, 2] > mid[2] - 0.2)
    keys = [k.name for k in me.shape_keys.key_blocks] if me.shape_keys else []
    used = np.unique(np.concatenate([tv[h].ravel(), tv[o].ravel()]))
    re_ = -np.ones(len(V), int); re_[used] = np.arange(len(used))
    d = {}
    for k in shapes:
        if k in keys: d['key_' + k] = (coords(me.shape_keys.key_blocks[k].data) - V)[used].astype(np.float32)
    np.savez_compressed(dst, V=(V[used] - mid).astype(np.float32), eL=eL - mid, eR=eR - mid, ht=re_[tv[h]].astype(np.int32), huv=uv[tl[h]].astype(np.float32),
                        hn=ln[tl[h]].astype(np.float32), ot=re_[tv[o]].astype(np.int32), ouv=uv[tl[o]].astype(np.float32), on=ln[tl[o]].astype(np.float32),
                        keys=np.array(keys), mats=np.array(mats), meshes=len(meshes), verts=len(V), **d)
    print('HEAD', name, 'meshes', len(meshes), 'verts', len(V), 'head tris', int(h.sum()), 'cards', int(o.sum()), 'keys', len(keys), 'aged' in keys, flush=True)
