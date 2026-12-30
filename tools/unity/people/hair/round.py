# round.py -- <p.fbx> <out.fbx> : the head and the hair on it with every edge halved, the new points set on the curve the corners' normals describe (Phong tessellation, .75), so the outline has no corners. Weights, uv and normals are the mean of the two ends'.
import bpy,sys,bmesh,numpy as np
from mathutils import Vector
f,o=sys.argv[sys.argv.index('--')+1:][:2]; bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f)
me=max((x for x in bpy.data.objects if x.type=='MESH'),key=lambda x:len(x.data.vertices)); d=me.data; hm=[i for i,m in enumerate(d.materials) if m.name.split('.')[0].endswith('_head')]
print('ROUND before',len(d.vertices),'verts',len(d.polygons),'faces; head and hair',sum(p.material_index in hm for p in d.polygons))
cn=np.zeros(len(d.loops)*3); d.corner_normals.foreach_get('vector',cn); cn=cn.reshape(-1,3); a=d.attributes.new('cn','FLOAT_VECTOR','CORNER'); a.data.foreach_set('vector',cn.ravel())
bm=bmesh.new(); bm.from_mesh(d); bm.faces.ensure_lookup_table(); L=bm.loops.layers.float_vector['cn']
hf=[x for x in bm.faces if x.material_index in hm]; hs=set(hf)
vn={}
for x in hf:
    for l in x.loops: vn.setdefault(l.vert,Vector((0,0,0))); vn[l.vert]+=l[L]
E=[e for e in {e for x in hf for e in x.edges} if all(x in hs for x in e.link_faces)]      # (the seam with the body keeps its points)
new={}
for e in E:
    (l0,l1)=[next(l for l in v.link_loops if l.face in hs and l.face in e.link_faces) for v in e.verts]; p,q=e.verts[0].co,e.verts[1].co; m=(p+q)/2
    n0=l0[L].normalized(); n1=l1[L].normalized(); c=((m-n0*(m-p).dot(n0))+(m-n1*(m-q).dot(n1)))/2
    if n0.dot(n1)<.2: c=m
    new[(min(e.verts[0].index,e.verts[1].index),max(e.verts[0].index,e.verts[1].index))]=m+(c-m)*.75
r=bmesh.ops.subdivide_edges(bm,edges=E,cuts=1,use_grid_fill=True)
for g in r['geom_inner']:
    if isinstance(g,bmesh.types.BMVert) and len(g.link_edges)>=2:
        old=sorted(v.index for e in g.link_edges for v in [e.other_vert(g)] if 0<=v.index<len(d.vertices)); k=(old[0],old[1]) if len(old)==2 else None
        if k in new: g.co=new[k]
bmesh.ops.triangulate(bm,faces=[x for x in bm.faces if x.material_index in hm and len(x.verts)>3])
bm.to_mesh(d); bm.free(); n=np.zeros(len(d.loops)*3); d.attributes['cn'].data.foreach_get('vector',n); n=n.reshape(-1,3); n/=np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-6); d.normals_split_custom_set([tuple(x) for x in n]); d.attributes.remove(d.attributes['cn'])
print('ROUND after',len(d.vertices),'verts',len(d.polygons),'faces; moved',len(new))
bpy.ops.export_scene.fbx(filepath=o,add_leaf_bones=False,bake_anim=False,mesh_smooth_type='OFF',path_mode='STRIP')
