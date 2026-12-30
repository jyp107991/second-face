"""neck_once.py -- <in.fbx> <out.fbx> [beads]: one skin on the neck. A head seated on another person's body (whole.sh) brings pieces of its old neck along; two skins within a millimetre of each other
show as dark cracks and flicker in the game. Every loose piece of the head's material below the chin that lies on a larger piece (three quarters of it within 4 mm) goes, of the others every triangle whose three corners do; `beads` also takes out a necklace of
small separate beads (Female_Party_02 wears nineteen under a collar, 3,600 triangles nobody sees)."""
import bpy,sys,numpy as np,bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree
a=sys.argv[sys.argv.index('--')+1:]; bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=a[0]); arm=next(o for o in bpy.data.objects if o.type=='ARMATURE'); me=max((o for o in bpy.data.objects if o.type=='MESH'),key=lambda o:len(o.data.vertices))
eye=(arm.matrix_world@arm.data.bones['Bip01 LEye'].head_local+arm.matrix_world@arm.data.bones['Bip01 REye'].head_local)/2; M=me.matrix_world; k=next(n for n,m in enumerate(me.data.materials) if m.name.split('.')[0].endswith('_head'))
b=bmesh.new(); b.from_mesh(me.data); b.faces.ensure_lookup_table(); at={}
for f in b.faces:                                  # pieces by place, not by index: a seam of the picture is no gap
    if f.material_index==k:
        for v in f.verts: at.setdefault(tuple(round(c,5) for c in (M@v.co)),[]).append(f.index)
up={f.index:f.index for f in b.faces if f.material_index==k}
def root(i):
    while up[i]!=i: up[i]=up[up[i]]; i=up[i]
    return i
for l in at.values():
    for j in l[1:]: up[root(j)]=root(l[0])
P={}
for i in up: P.setdefault(root(i),[]).append(i)
L=sorted(P.values(),key=len,reverse=True); mm=lambda f:(M@f.calc_center_median()-eye)*1000; gone=set(); beads=0
tree=lambda idx:BVHTree.FromPolygons([M@v.co for i in idx for v in b.faces[i].verts],[tuple(range(s,s+len(b.faces[i].verts))) for i,s in zip(idx,np.cumsum([0]+[len(b.faces[i].verts) for i in idx[:-1]]).tolist())])
T=[]
for n,q in enumerate(L):
    C=[mm(b.faces[i]) for i in q]; low=max(c.z for c in C)<-75; w=max(np.ptp([c[j] for c in C]) for j in range(3))
    if n and low and 'beads' in a[2:] and w<24 and len(q)>8: gone.update(q); beads+=1; continue
    if n and low:
        D=np.array([min((t.find_nearest(M@b.faces[i].calc_center_median())[3] or 9.)*1000 for t in T) for i in q])
        print('NECK piece',len(q),'z %.0f..%.0f'%(min(c.z for c in C),max(c.z for c in C)),'on another %.2f'%(D<4).mean(),'gone' if (D<4).mean()>=.75 else 'stays')
        if (D<4).mean()>=.75: gone.update(q); continue
        cov=[i for i in q if all(min((t.find_nearest(M@v.co)[3] or 9.)*1000 for t in T)<3.5 for v in b.faces[i].verts)]; gone.update(cov); q=[i for i in q if i not in set(cov)]; print('NECK   of it',len(cov),'covered triangles gone')
        if not q: continue
    if n==0 or low: T.append(tree(q))
bmesh.ops.delete(b,geom=[b.faces[i] for i in gone],context='FACES'); b.to_mesh(me.data); b.free(); print('NECK triangles gone',len(gone),'beads',beads,'left',len(me.data.polygons))
bpy.ops.object.select_all(action='SELECT'); bpy.ops.export_scene.fbx(filepath=a[1],use_selection=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
