# lay_in.py -- take <finished fbx> <hair npz> | put <finished fbx> <new npz> <out fbx>: the hair of a finished model in the eyes' frame (mm), and new strips laid into the same model; nothing else in it changes
import bpy,sys,numpy as np
from mathutils import Vector
from mathutils.kdtree import KDTree
a=sys.argv[sys.argv.index('--')+1:]; nrm=lambda v:v/np.maximum(np.linalg.norm(v,axis=1,keepdims=True),1e-9)
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=a[1])
arm=next(o for o in bpy.data.objects if o.type=='ARMATURE'); me=max((o for o in bpy.data.objects if o.type=='MESH'),key=lambda o:len(o.data.vertices)); d=me.data; bone=lambda n:np.array(arm.matrix_world@arm.data.bones[n].head_local)
eL,eR=bone('Bip01 LEye'),bone('Bip01 REye'); mid=(eL+eR)/2; xa=(eL-eR)/np.linalg.norm(eL-eR); za=np.array([0,0,1.]); za-=xa*za.dot(xa); za/=np.linalg.norm(za); ya=np.cross(za,xa); hd=mid-bone('Bip01 Head'); hd-=xa*hd.dot(xa); hd[2]=0
ya=-ya if hd.dot(-ya)<0 else ya; R=np.stack([xa,ya,za]); W=np.array(me.matrix_world); hm=next(i for i,m in enumerate(d.materials) if m.name.split('.')[0].endswith('_hair'))
q=np.zeros(len(d.vertices)*3); d.vertices.foreach_get('co',q); P=((q.reshape(-1,3)@W[:3,:3].T+W[:3,3])-mid)@R.T*1000; n=np.zeros(len(d.loops)*3); d.corner_normals.foreach_get('vector',n); n=n.reshape(-1,3)
if a[0]=='take':
    d.calc_loop_triangles(); uv=np.zeros(len(d.loops)*2); d.uv_layers[0].data.foreach_get('uv',uv); uv=uv.reshape(-1,2); lv=np.zeros(len(d.loops),'i4'); d.loops.foreach_get('vertex_index',lv); L=np.array([t.loops[:] for t in d.loop_triangles if t.material_index==hm]); key=np.c_[lv,np.round(uv*1e5)][L.ravel()]; _,i,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); l=L.ravel()[i]
    np.savez(a[2],V=P[lv[l]],F=inv.reshape(-1,3),uv=uv[l]); print('LAYIN took',len(l),'points',len(L),'triangles of hair')
else:
    g=np.load(a[2])
    use=sorted({v for p in d.polygons if p.material_index==hm for v in p.vertices}); kd=KDTree(len(use)); [kd.insert(P[i],i) for i in use]; kd.balance(); name=d.uv_layers[0].name; Mi=np.linalg.inv(W); own=lambda X:((X/1000@R+mid)-W[:3,3])@Mi[:3,:3].T; tl=lambda X:nrm((X@R)@W[:3,:3])
    import bmesh; b=bmesh.new(); b.from_mesh(d); b.verts.ensure_lookup_table(); dl=b.verts.layers.deform.verify(); ul=b.loops.layers.uv[name]; co=own(g['V']); vs=[]; wt=[dict(b.verts[kd.find(x)[1]][dl].items()) for x in g['V']]
    for i,x in enumerate(co):
        v=b.verts.new(x); vs.append(v)
        for k,y in wt[i].items(): v[dl][k]=y
    b.verts.ensure_lookup_table(); N2=[]; nn=tl(g['N'])
    for t in g['F']:
        f=b.faces.new([vs[i] for i in t]); f.material_index=hm; f.smooth=True; N2+=[nn[i] for i in t]
        for l,i in zip(f.loops,t): l[ul].uv=g['uv'][i]
    b.to_mesh(d); b.free(); d.normals_split_custom_set([Vector(x).normalized() for x in np.r_[n,np.array(N2)]]); bpy.ops.object.select_all(action='SELECT'); bpy.ops.export_scene.fbx(filepath=a[3],use_selection=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP'); print('LAYIN laid in',len(g['F']),'triangles, now',len(d.polygons))
