"""place.py -- <hair's fbx> <face's fbx> <move.npz> <out fbx>: the hair's head with the person's places, and the bones of their face"""
import bpy,sys,numpy as np
from mathutils import Vector
from mathutils.kdtree import KDTree
hf,ff,mv,out=sys.argv[sys.argv.index('--')+1:][:4]; m=np.load(mv); R,mid,fR,fm=m['R'],m['mid'],m['fR'],m['fmid']
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=ff); a=next(o for o in bpy.data.objects if o.type=='ARMATURE'); FB={b.name:((np.array(a.matrix_world@b.head_local)-fm)@fR.T,(np.array(a.matrix_world@b.tail_local)-fm)@fR.T) for b in a.data.bones}
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=hf); arm=next(o for o in bpy.data.objects if o.type=='ARMATURE'); me=max((o for o in bpy.data.objects if o.type=='MESH'),key=lambda o:len(o.data.vertices)); M=me.matrix_world; Mi=M.inverted()
if me.data.shape_keys: bpy.context.view_layer.objects.active=me; me.shape_key_clear()
new=m['new']/1000@R+mid; assert len(new)==len(me.data.vertices)
for v,p in zip(me.data.vertices,new): v.co=Mi@Vector(p)
if '--rings-off' in sys.argv:      # earrings that came with the head: small loose pieces beside the ears
    import bmesh
    bm=bmesh.new(); bm.from_mesh(me.data); bm.verts.ensure_lookup_table(); pa=list(range(len(bm.verts))); hm=next(i for i,x in enumerate(me.data.materials) if x.name.split('.')[0].endswith('_head'))
    def ra(i):
        while pa[i]!=i: pa[i]=pa[pa[i]]; i=pa[i]
        return i
    k_={}
    for v in bm.verts: pa[ra(v.index)]=ra(k_.setdefault(tuple(np.round(m['new'][v.index],1)),v.index))
    for f in bm.faces:
        for v in f.verts[1:]: pa[ra(v.index)]=ra(f.verts[0].index)
    G={}
    for f in bm.faces:
        if f.material_index==hm or me.data.materials[f.material_index].name.split('.')[0].endswith('_opacity'): G.setdefault(ra(f.verts[0].index),[]).append(f)
    dead=[]
    for g in G.values():
        q=np.array([m['new'][v.index] for f in g for v in f.verts]); 
        if np.abs(q[:,0]).min()>48 and np.ptp(q,axis=0).max()<80 and q[:,2].max()<5: dead+=g
    bmesh.ops.delete(bm,geom=dead,context='FACES_ONLY'); bm.to_mesh(me.data); bm.free(); print('PLACE rings off',len(dead))
if me.data.has_custom_normals: me.data.normals_split_custom_set([(0,0,0)]*len(me.data.loops))
bpy.context.view_layer.objects.active=arm; bpy.ops.object.mode_set(mode='EDIT'); A=arm.matrix_world.inverted(); n=0; head=arm.data.edit_bones['Bip01 Head']; kids=set()
def walk(b):
    for c in b.children: kids.add(c.name); walk(c)
walk(head)
for k in kids:
    if k in FB:
        b=arm.data.edit_bones[k]; h=A@Vector(FB[k][0]@R+mid); 
        if (arm.matrix_world.to_3x3()@(h-b.head)).length<.02: t=b.tail-b.head; b.use_connect=False; b.head=h; b.tail=h+t; n+=1
bpy.ops.object.mode_set(mode='OBJECT'); bpy.ops.object.select_all(action='SELECT'); bpy.ops.export_scene.fbx(filepath=out,use_selection=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP'); print('PLACE done bones',n)
