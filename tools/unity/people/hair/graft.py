"""graft.py -- <person fbx> <hair.npz> <out fbx>: takes the hair grown for this head off (the slot _hair) and puts the lifted hair on (lift.py), held by the head and, low down, the neck and back"""
import bpy,bmesh,sys,os,shutil,numpy as np
from mathutils import Vector
src,hn,out=sys.argv[sys.argv.index('--')+1:][:3]; h=np.load(hn); bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=src)
arm=next(o for o in bpy.data.objects if o.type=='ARMATURE'); me=max((o for o in bpy.data.objects if o.type=='MESH'),key=lambda o:len(o.data.vertices)); M=me.matrix_world; Mi=M.inverted(); R,mid=h['R'],h['mid']
names=[m.name for m in me.data.materials]; hm=next(i for i,n in enumerate(names) if n.endswith('_head')); slot=names[hm][:-5]+'_hair'; gi=[i for i,n in enumerate(names) if n.endswith('_hair')]
if gi:
    B=[p.index for p in me.data.polygons if p.material_index in gi]; nn=[tuple(me.data.corner_normals[l].vector) for p in me.data.polygons if p.material_index not in gi for l in p.loop_indices]
    bm=bmesh.new(); bm.from_mesh(me.data); bm.faces.ensure_lookup_table(); bmesh.ops.delete(bm,geom=[bm.faces[i] for i in B],context='FACES'); bm.to_mesh(me.data); bm.free(); me.data.normals_split_custom_set(nn); me.data.materials.pop(index=gi[0]); print('GRAFT grown hair off',len(B))
P=h['P']/1000@R+mid; q=bpy.data.meshes.new('hair'); q.from_pydata([Mi@Vector(p) for p in P],[],[tuple(int(i) for i in f) for f in h['F']]); u=q.uv_layers.new(name=me.data.uv_layers[0].name); L=np.array([l.vertex_index for l in q.loops]); u.data.foreach_set('uv',h['UV'][L].ravel().astype(np.float32))
o=bpy.data.objects.new('hair',q); bpy.context.collection.objects.link(o); o.matrix_world=M; mt=bpy.data.materials.get(slot) or bpy.data.materials.new(slot); mt.name=slot; q.materials.append(mt); q.polygons.foreach_set('use_smooth',[True]*len(q.polygons)); NN=h['Nn']@R@np.array(Mi.to_3x3().normalized()).T; q.normals_split_custom_set_from_vertices([tuple(x/max(np.linalg.norm(x),1e-9)) for x in NN])
z=h['P'][:,2]; s=np.clip((-88-z)/70,0,1); s=s*s*(3-2*s)
for b,w in {'Bip01 Head':1-s*.92,'Bip01 Neck':s*.42,'Bip01 Spine2':s*.5}.items():
    b=b if b in arm.data.bones else 'Bip01 Spine1'; g=o.vertex_groups.get(b) or o.vertex_groups.new(name=b)
    for i,x in enumerate(w):
        if x>.004: g.add([i],float(x),'ADD')
bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); me.select_set(True); bpy.context.view_layer.objects.active=me; bpy.ops.object.join(); d=os.path.dirname(os.path.abspath(out)); shutil.copy(os.path.dirname(os.path.abspath(hn))+'/hair_color.png',f'{d}/{slot}_color.png')
bpy.ops.object.select_all(action='SELECT'); bpy.ops.export_scene.fbx(filepath=out,use_selection=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP'); print('GRAFT done',sum(len(p.vertices)-2 for p in me.data.polygons),[m.name for m in me.data.materials])
