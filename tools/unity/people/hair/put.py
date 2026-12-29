"""put.py -- <person fbx> <hair.npz> <out fbx>: takes off the moulded hairdo and the loose wisps (never brows or lashes), puts the style on, held by the head and, low down, the neck and upper back"""
import bpy,bmesh,sys,os,numpy as np
from mathutils import Vector
src,hn,out=sys.argv[sys.argv.index('--')+1:][:3]; h=np.load(hn)
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=src)
arm=next(o for o in bpy.data.objects if o.type=='ARMATURE'); me=max((o for o in bpy.data.objects if o.type=='MESH'),key=lambda o:len(o.data.vertices)); M=me.matrix_world; Mi=M.inverted(); R,mid=h['R'],h['mid']
toe=lambda co:(np.array(M@co)-mid)@R.T*1000
from mathutils.kdtree import KDTree
old,new=h['old'],h['new']/1000@R+mid; kd=KDTree(len(old)); [kd.insert(p,i) for i,p in enumerate(old)]; kd.balance()
names=[m.name for m in me.data.materials]; hm=next(i for i,n in enumerate(names) if n.endswith('_head')); op=next((i for i,n in enumerate(names) if n.endswith('_opacity')),None)
bm=bmesh.new(); bm.from_mesh(me.data); bm.faces.ensure_lookup_table(); dead=[]; moved=0; mvd=set()
seen=set()
for f0 in bm.faces:                       # whole pieces: a pony tail goes with the wisps, brows and lashes stay
    if f0.material_index!=op or f0 in seen: continue
    st=[f0]; seen.add(f0); isl=[]
    while st:
        f=st.pop(); isl.append(f)
        for v in f.verts:
            for g in v.link_faces:
                if g not in seen and g.material_index==op: seen.add(g); st.append(g)
    c=np.array([toe(v.co) for f in isl for v in f.verts]); eye=c[:,2].max()<26 and c[:,2].min()>-26 and c[:,1].max()<30 and np.abs(c[:,0]).max()<62
    if not eye and c[:,2].max()>-300: dead+=isl
bmesh.ops.delete(bm,geom=dead,context='FACES'); hv={v for f in bm.faces if f.material_index==hm for v in f.verts}
for v in hv:
    _,i,d=kd.find(toe(v.co))
    if d<.35: v.co=Mi@Vector(new[i]); moved+=1; mvd.add(v)
# a pony tail moulded into the head: what hangs behind the neck, standing off it, goes, and the nape is closed over it
bm.normal_update(); hv={v for f in bm.faces if f.material_index==hm for v in f.verts}; Q={v:toe(v.co) for v in hv}
tail=set()
if '--tail' in sys.argv:
    lim=float(sys.argv[sys.argv.index('--tail')+1])
    tail={v for v,q in Q.items() if -330<q[2]<-42 and abs(q[0])<60 and q[1]>lim+np.interp(q[2],[-330,-210,-160,-110,-90,-70,-42],[70,30,14,3,12,48,68]) or q[1]>35 and (-130<q[2]<=-28 and np.hypot(q[0],q[1]-62)>84 or -28<q[2]<5 and np.hypot(q[0],q[1]-62)>100)}
    df=[f for f in bm.faces if f.material_index==hm and any(v in tail for v in f.verts)]; bmesh.ops.delete(bm,geom=df,context='FACES'); ed_=[e for e in bm.edges if e.is_boundary and all(-200<toe(v.co)[2]<0 and toe(v.co)[1]>40 for v in e.verts) and any(f.material_index==hm for f in e.link_faces)]
    r=bmesh.ops.holes_fill(bm,edges=ed_,sides=0); uvl=bm.loops.layers.uv.active
    for f in r['faces']:
        f.material_index=hm; f.smooth=True
        for l in f.loops:
            o_=[k for k in l.vert.link_loops if k.face not in r['faces'] and k.face.material_index==hm]
            if o_: l[uvl].uv=o_[0][uvl].uv
    bmesh.ops.triangulate(bm,faces=r['faces']); print('PUT tail off',len(df),'closed by',len(r['faces']))
bm.normal_update(); C=np.array([0,88,18.]); fold=[]
for f in bm.faces:
    if f.material_index==hm and sum(v in mvd for v in f.verts)>=2:
        c=toe(f.calc_center_median()); q=(np.array((M.to_3x3()@f.normal))@R.T); d=(c-C)/np.linalg.norm(c-C); q=q/max(np.linalg.norm(q),1e-9)
        if q@d<-.15 and c[2]>-60: fold.append(f)
bmesh.ops.delete(bm,geom=fold,context='FACES'); print('PUT folded faces off',len(fold))
bm.to_mesh(me.data); bm.free(); print('PUT wisps off',len(dead),'pressed',moved)
if me.data.has_custom_normals: me.data.normals_split_custom_set([(0,0,0)]*len(me.data.loops))
P=h['P']/1000@R+mid; hm_=bpy.data.meshes.new('hair'); hm_.from_pydata([Mi@Vector(p) for p in P],[],[tuple(int(i) for i in f) for f in h['F']]); u=hm_.uv_layers.new(name=me.data.uv_layers[0].name); L=np.array([l.vertex_index for l in hm_.loops]); u.data.foreach_set('uv',h['UV'][L].ravel().astype(np.float32))
o=bpy.data.objects.new('hair',hm_); bpy.context.collection.objects.link(o); o.matrix_world=M; mt=bpy.data.materials.new(names[hm][:-5]+'_hair'); hm_.materials.append(mt); hm_.polygons.foreach_set('use_smooth',[True]*len(hm_.polygons)); NN=h['Nn']@R; Mr=np.array(Mi.to_3x3().normalized()); NN=NN@Mr.T; hm_.normals_split_custom_set_from_vertices([tuple(x/max(np.linalg.norm(x),1e-9)) for x in NN])
z=h['P'][:,2]; s=np.clip((-88-z)/70,0,1); s=s*s*(3-2*s); wb={'Bip01 Head':1-s*.92,'Bip01 Neck':s*.42,'Bip01 Spine2':s*.5}
for b,w in wb.items():
    if b not in arm.data.bones: b='Bip01 Spine1'
    g=o.vertex_groups.get(b) or o.vertex_groups.new(name=b)
    for i,x in enumerate(w):
        if x>.004: g.add([i],float(x),'ADD')
bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); me.select_set(True); bpy.context.view_layer.objects.active=me; bpy.ops.object.join()
import shutil
d=os.path.dirname(os.path.abspath(out)); q=os.path.dirname(os.path.abspath(hn)); shutil.copy(q+'/hair_color.png',f'{d}/{mt.name}_color.png'); t=f'{d}/{names[hm]}_color.jpg'; os.path.lexists(t) and os.path.islink(t) and os.unlink(t); shutil.copy(q+'/head_color.jpg',t); t=t.replace('_color','_normal'); os.path.islink(t) and os.unlink(t); os.path.exists(q+'/head_normal.jpg') and shutil.copy(q+'/head_normal.jpg',t)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.export_scene.fbx(filepath=out,use_selection=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP'); print('PUT done',sum(len(p.vertices)-2 for p in me.data.polygons))
