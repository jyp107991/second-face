# visor_off.py -- <in.fbx> <out.fbx>: takes a clear visor out of a head's see-through part (the lashes' material, Fire_Male_04's): every loose piece of it reaching more than 25 mm before the nose's root
import bpy,sys,bmesh
i,o=sys.argv[sys.argv.index('--')+1:][:2]; bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=i); n=0
for m in [x for x in bpy.data.objects if x.type=='MESH']:
    k=[j for j,s in enumerate(m.material_slots) if 'opacity' in s.name]; 
    if not k: continue
    b=bmesh.new(); b.from_mesh(m.data); b.verts.ensure_lookup_table(); W=m.matrix_world; f=[x for x in b.faces if x.material_index in k]; left=set(f)
    big=[]
    while left:
        q=[left.pop()]; piece=[q[0]]
        while q:
            for v in q.pop().verts:
                for g in v.link_faces:
                    if g in left: left.discard(g); q.append(g); piece.append(g)
        z=[W@v.co for g in piece for v in g.verts]; w=max(p.x for p in z)-min(p.x for p in z); h=max(p.z for p in z)-min(p.z for p in z); s=.01 if max(abs(p.z) for p in z)>10 else 1
        print('PIECE',len(piece),'faces, wide',round(w*s,3),'high',round(h*s,3))
        if h*s>.05: big+=piece
    n+=len(big); bmesh.ops.delete(b,geom=big,context='FACES'); lone=[v for v in b.verts if not v.link_faces]; bmesh.ops.delete(b,geom=lone,context='VERTS'); b.to_mesh(m.data)
    for j in sorted(k,reverse=True):      # (nothing left of that part: the empty part goes too)
        if not any(q.material_index==j for q in m.data.polygons): m.data.materials.pop(index=j)
assert n,'no visor'; print('PIECE visor off,',n,'faces')
bpy.ops.export_scene.fbx(filepath=o,add_leaf_bones=False,bake_anim=False,path_mode='STRIP',mesh_smooth_type='OFF')
