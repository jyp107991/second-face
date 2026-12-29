"""unhair.py -- <person fbx> <out fbx>: a finished person without the hair we grew, so another can be grown on the same head"""
import bpy,bmesh,sys
f,out=sys.argv[sys.argv.index('--')+1:][:2]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f); n=0
for o in [o for o in bpy.data.objects if o.type=='MESH']:
    i=next((k for k,m in enumerate(o.data.materials) if m and m.name.split('.')[0].endswith('_hair')),None)
    if i is None: continue
    bm=bmesh.new(); bm.from_mesh(o.data); d=[q for q in bm.faces if q.material_index==i]; n+=len(d); bmesh.ops.delete(bm,geom=d,context='FACES'); bm.to_mesh(o.data); bm.free(); o.data.materials.pop(index=i)
if '--flap' in sys.argv:      # a fringe the library laid over a whole forehead: its faces that have the forehead under them go (side, from, to: mm over the eyes)
    import numpy as np; from mathutils import Vector; from mathutils.bvhtree import BVHTree
    k=sys.argv.index('--flap'); g,z0,z1=[float(x) for x in sys.argv[k+1:k+4]]; arm=next(o for o in bpy.data.objects if o.type=='ARMATURE'); me=max((o for o in bpy.data.objects if o.type=='MESH'),key=lambda o:len(o.data.vertices)); b=lambda n:np.array(arm.matrix_world@arm.data.bones[n].head_local)
    eL,eR=b('Bip01 LEye'),b('Bip01 REye'); mid=(eL+eR)/2; xa=(eL-eR)/np.linalg.norm(eL-eR); za=np.array([0,0,1.]); za-=xa*za.dot(xa); za/=np.linalg.norm(za); ya=np.cross(za,xa); hd=mid-b('Bip01 Head'); hd-=xa*hd.dot(xa); hd[2]=0; ya=-ya if hd.dot(-ya)<0 else ya; R=np.stack([xa,ya,za]); M=me.matrix_world; hm=next(i for i,m in enumerate(me.data.materials) if m.name.split('.')[0].endswith('_head'))
    bm=bmesh.new(); bm.from_mesh(me.data); bm.faces.ensure_lookup_table(); F=[f for f in bm.faces if f.material_index==hm]; V=[Vector((np.array(M@v.co)-mid)@R.T*1000) for v in bm.verts]; T=BVHTree.FromPolygons(V,[[v.index for v in f.verts] for f in F]); C=Vector((0,88,18)); dead=[]
    for i,f in enumerate(F):
        q=[V[v.index] for v in f.verts]; c=sum(q,Vector())/len(q)
        if c.x*g>3 and z0<c.z<z1 and c.y<55:
            d=(C-c).normalized(); n=0
            for w in [c]+[c*.4+v*.6 for v in q]:
                l,_,j,t=T.ray_cast(w+d*.04,d,16.); n+=l is not None and j!=i
            if n>=3: dead.append(f)
    bmesh.ops.delete(bm,geom=dead,context='FACES'); bm.to_mesh(me.data); bm.free(); print('UNHAIR fringe faces off',len(dead))
bpy.ops.object.select_all(action='SELECT'); bpy.ops.export_scene.fbx(filepath=out,use_selection=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP'); print('UNHAIR faces off',n)
