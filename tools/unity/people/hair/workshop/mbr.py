import bpy,sys,numpy as np,os
for i in sys.argv[sys.argv.index('--')+1:]:
    f=f'/tmp/claude-0/s/249632833858/scratchpad/n4/unity/Assets/SecondFace/People/Rocketbox/{i}/{i}.fbx'
    if not os.path.exists(f): print('NONE',i); continue
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f)
    me=max((o for o in bpy.data.objects if o.type=='MESH'),key=lambda o:len(o.data.vertices)); md=me.data; M=me.matrix_world; k=[j for j,m in enumerate(md.materials) if m.name.endswith('_head')][0]
    ids={v for p in md.polygons if p.material_index==k for v in p.vertices}; P=np.array([M@md.vertices[v].co for v in ids]); top=P[:,2].max(); q=P[P[:,2]>top-.085]; print('MB',i,'breadth',round(float(np.ptp(q[:,0]))*1000),'length',round(float(np.ptp(q[:,1]))*1000))
