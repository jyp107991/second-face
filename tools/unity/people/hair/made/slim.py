"""slim.py -- <own fbx> <pressed npz> <out fbx> [share behind and at the sides, share in front]: a moulded hairdo that keeps its photograph and its front but not its bulk (own_N4): every point of it goes that share of the way to close.py's skull of real size.
No hair part, no triangle more than before. CARDS=<mm over the eyes>: loose strands of the library (the head's _opacity part) above that go; lashes stay (own_N2). HAIR_WORK holds head.npz. own_N4: its head as it was before any cut (ae1a9f09), MOULD=154,190,114 POLE=0,128,112 MAP=looks/own_N4_hair.png close.py, then this with .7 .2."""
import bpy,sys,os,numpy as np
src,pr,out,*sh=sys.argv[sys.argv.index('--')+1:]; sb,sf=[float(v) for v in sh] if sh else (.65,.15); z=np.load(pr); D=np.load(os.environ['HAIR_WORK']+'/head.npz'); bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=src)
me=max((o for o in bpy.data.objects if o.type=='MESH'),key=lambda o:len(o.data.vertices)); md=me.data; M=np.array(me.matrix_world); Mi=np.linalg.inv(M); nv=len(md.vertices); assert nv==len(D['P'])==len(z['P'])
P0,T=D['P'],z['T']; s=lambda x:np.clip(x,0,1)**2*(3-2*np.clip(x,0,1)); front=s((52-P0[:,1])/50)*s((P0[:,2]-58)/22); d=z['P']-P0; P=P0+d*(sb+(sf-sb)*front)[:,None]      # front: the hair over the forehead, 5 cm deep
own=lambda X:((X/1000@D['R']+D['mid'])-M[:3,3])@Mi[:3,:3].T; mv=np.linalg.norm(P-P0,axis=1)>.05; H=z['mi']==z['k']
nl=np.zeros(len(md.loops)*3,'f4'); md.corner_normals.foreach_get('vector',nl); nl=nl.reshape(-1,3).copy(); Lv=np.zeros(len(md.loops),'i4'); md.loops.foreach_get('vertex_index',Lv)
fn=np.cross(P[T[H][:,1]]-P[T[H][:,0]],P[T[H][:,2]]-P[T[H][:,0]]); _,w=np.unique(np.round(P/.04).astype(int),axis=0,return_inverse=True); w=w.ravel(); A=np.zeros((w.max()+1,3)); [np.add.at(A,w[T[H][:,i]],fn) for i in range(3)]; N=(A[w]@D['R'])@M[:3,:3]; N/=np.maximum(np.linalg.norm(N,axis=1,keepdims=True),1e-9)
Q=own(P)
for i in np.where(mv)[0]: md.vertices[int(i)].co=Q[i].tolist()
near=mv.copy(); f=T[H]; near[np.unique(f[mv[f].any(1)])]=True; md.normals_split_custom_set([tuple(map(float,x)) for x in np.where(near[Lv][:,None],N[Lv],nl)]); k=H.nonzero()[0]; hp=np.unique(T[k]); hp=hp[P[hp][:,2]>20]
print('SLIM done: points moved',int(mv.sum()),'most mm',np.linalg.norm(P-P0,axis=1).max().round(1),'| breadth',np.ptp(P0[hp][:,0]).round(),'->',np.ptp(P[hp][:,0]).round(),'back',P0[hp][:,1].max().round(),'->',P[hp][:,1].max().round(),'top',P0[hp][:,2].max().round(),'->',P[hp][:,2].max().round())
if os.environ.get('CARDS'):
    import bmesh
    o_=[i for i,m in enumerate(md.materials) if m.name.endswith('_opacity')][0]; at=md.attributes.new('keepn','FLOAT_VECTOR','CORNER'); at.data.foreach_set('vector',np.where(near[Lv][:,None],N[Lv],nl).astype('f4').ravel()); b=bmesh.new(); b.from_mesh(md); b.faces.ensure_lookup_table()
    go=[f_ for f_ in b.faces if f_.material_index==o_ and P0[[v.index for v in f_.verts]][:,2].max()>float(os.environ['CARDS'])]; print('loose strands gone: triangles',len(go)); bmesh.ops.delete(b,geom=go,context='FACES'); b.to_mesh(md); b.free()
    nn=np.zeros(len(md.loops)*3,'f4'); md.attributes['keepn'].data.foreach_get('vector',nn); md.normals_split_custom_set([tuple(map(float,x)) for x in nn.reshape(-1,3)]); md.attributes.remove(md.attributes['keepn'])
bpy.ops.object.select_all(action='SELECT'); bpy.ops.export_scene.fbx(filepath=out,use_selection=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
