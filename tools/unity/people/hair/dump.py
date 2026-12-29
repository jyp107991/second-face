# the head's mesh in the eyes' frame (mm): vertices, triangles, their uv, material -> npz
import bpy,sys,numpy as np
f,out=sys.argv[sys.argv.index('--')+1:][:2]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f)
arm=next(o for o in bpy.data.objects if o.type=='ARMATURE'); me=max((o for o in bpy.data.objects if o.type=='MESH'),key=lambda o:len(o.data.vertices))
bone=lambda n:np.array(arm.matrix_world@arm.data.bones[n].head_local)
eL,eR=bone('Bip01 LEye'),bone('Bip01 REye'); mid=(eL+eR)/2; xa=(eL-eR)/np.linalg.norm(eL-eR); za=np.array([0,0,1.]); za-=xa*za.dot(xa); za/=np.linalg.norm(za)
ya=np.cross(za,xa); hd=mid-bone('Bip01 Head'); hd-=xa*hd.dot(xa); hd[2]=0
if hd.dot(-ya)<0: ya=-ya
R=np.stack([xa,ya,za]); M=np.array(me.matrix_world)
a=np.zeros(len(me.data.vertices)*3); me.data.vertices.foreach_get('co',a); P=((a.reshape(-1,3)@M[:3,:3].T+M[:3,3])-mid)@R.T*1000
me.data.calc_loop_triangles(); uv=me.data.uv_layers[0].data
T=np.array([t.vertices[:] for t in me.data.loop_triangles]); L=np.array([[uv[l].uv[:] for l in t.loops] for t in me.data.loop_triangles]); mi=np.array([t.material_index for t in me.data.loop_triangles])
np.savez(out,P=P,T=T,UV=L,mi=mi,mats=[m.name for m in me.data.materials],R=R,mid=mid,ipd=np.linalg.norm(eL-eR)*1000,head=(bone('Bip01 Head')-mid)@R.T*1000)
