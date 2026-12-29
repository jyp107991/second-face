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
if '--hull' in sys.argv:      # a hairdo moulded round the head, neck and all: its lower part (hair by the head's greying map, lower than this under the eyes, mm) stands off the neck as flaps
    import numpy as np
    k=sys.argv.index('--hull'); im=bpy.data.images.load(sys.argv[k+1]); W,H=im.size; px=np.array(im.pixels[:]).reshape(H,W,-1)[...,0]; z0=float(sys.argv[k+2]); arm=next(o for o in bpy.data.objects if o.type=='ARMATURE'); b_=lambda n:np.array(arm.matrix_world@arm.data.bones[n].head_local)
    eL,eR=b_('Bip01 LEye'),b_('Bip01 REye'); mid=(eL+eR)/2; xa=(eL-eR)/np.linalg.norm(eL-eR); za=np.array([0,0,1.]); za-=xa*za.dot(xa); za/=np.linalg.norm(za); ya=np.cross(za,xa); hd=mid-b_('Bip01 Head'); hd-=xa*hd.dot(xa); hd[2]=0; ya=-ya if hd.dot(-ya)<0 else ya; R=np.stack([xa,ya,za])   # (left, back, up, from between the eyes)
    me=max((o for o in bpy.data.objects if o.type=='MESH'),key=lambda o:len(o.data.vertices)); M=me.matrix_world; hm=next(i for i,m in enumerate(me.data.materials) if m.name.split('.')[0].endswith('_head')); unit=1000 if abs(mid[2])<10 else 1
    bm=bmesh.new(); bm.from_mesh(me.data); uv=bm.loops.layers.uv.active; dead=[]
    for f in bm.faces:
        x_,y_,h_=(np.array(M@f.calc_center_median())-mid)@R.T*unit
        if f.material_index!=hm or h_>z0: continue
        if y_>45 and -170<h_<-48 and (x_/(56+max(0,-h_-130)*.7))**2+((y_-88)/(54+max(0,-h_-130)*.7))**2>1 or abs(x_)>70 and h_>-170: dead.append(f); continue      # (whatever stands off the neck; and out beyond any jaw)
        c=sum((l[uv].uv for l in f.loops),f.loops[0][uv].uv*0)/len(f.loops); dead+=[f] if px[min(max(int(c.y*H),0),H-1),min(max(int(c.x*W),0),W-1)]>.5 else []
    if '--press' in sys.argv:      # a lock moulded out from the cheek in front of the ears: laid along the side of the head, so that neither a flap nor a hole shows between the hair and the cheek
        n_=0; Mi=M.inverted()
        for v in {v for f in bm.faces if f.material_index==hm for v in f.verts}:
            q=R@(np.array(M@v.co)-mid)*unit; lim=61+max(0,q[1]-20)*.2
            if 12<q[1]<54 and -78<q[2]<12 and abs(q[0])>lim: q[0]=np.sign(q[0])*lim; v.co=Mi@type(v.co)((mid+R.T@(q/unit)).tolist()); n_+=1
        print('UNHAIR lock pressed, points',n_)
    bmesh.ops.delete(bm,geom=dead,context='FACES'); bm.to_mesh(me.data); bm.free(); print('UNHAIR hull faces off',len(dead))
bpy.ops.object.select_all(action='SELECT'); bpy.ops.export_scene.fbx(filepath=out,use_selection=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP'); print('UNHAIR faces off',n)
