"""bodydump.py -- <body fbx> <out npz>: a library body as the sleeves' and shoes' rules read it (metres, y up)"""
import bpy,sys,numpy as np
f,o=sys.argv[sys.argv.index('--')+1:][:2]; bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f)
arm=next(x for x in bpy.data.objects if x.type=='ARMATURE'); me=max((x for x in bpy.data.objects if x.type=='MESH'),key=lambda x:len(x.data.vertices)); u=lambda p:(-p[0],p[2],-p[1])
P=np.array([u(me.matrix_world@v.co) for v in me.data.vertices]); me.data.calc_loop_triangles(); T=np.array([tuple(t.vertices)[::-1] for t in me.data.loop_triangles]); names=[g.name for g in me.vertex_groups]
I=np.zeros((len(P),4),int); W=np.zeros((len(P),4))
for v in me.data.vertices:
    g=sorted(v.groups,key=lambda g:-g.weight)[:4]; s=sum(x.weight for x in g) or 1
    for k,x in enumerate(g): I[v.index,k]=x.group; W[v.index,k]=x.weight/s
b={x.name:u(arm.matrix_world@x.head_local) for x in arm.data.bones}
uv=me.data.uv_layers[0].data; key={}; new=[]; T2=np.zeros_like(T)
for k,t in enumerate(me.data.loop_triangles):
    for c,(v,l) in enumerate(zip(tuple(t.vertices)[::-1],tuple(t.loops)[::-1])):
        q=(v,round(uv[l].uv[0],5),round(uv[l].uv[1],5),t.material_index); i=key.setdefault(q,len(key)); (i==len(new)) and new.append(v); T2[k,c]=i
src=np.array(new); T=T2; P=P[src]; I=I[src]; W=W[src]
np.savez(o,src=src,P=P,T=T,idx=I,w=W,names=names,bn=list(b),bp=np.array(list(b.values())),mat=np.array([t.material_index for t in me.data.loop_triangles]))
