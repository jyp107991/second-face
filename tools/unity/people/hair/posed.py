# posed.py -- <fbx> <out.npz> <yaw> <pitch>: like dump.py, with the head turned so many degrees (yaw to the person's left, pitch down) as the game's Gaze does it: a third by the neck's bone, the rest by the head's.
# Sheets and hair that only meet at rest come apart here (own_P25's nape, run 52795315663)
import bpy,sys,numpy as np
f,out,yaw,pit=sys.argv[sys.argv.index('--')+1:][:4]; yaw,pit=float(yaw),float(pit)
from mathutils import Matrix,Vector
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f)
arm=next(o for o in bpy.data.objects if o.type=='ARMATURE'); me=max((o for o in bpy.data.objects if o.type=='MESH'),key=lambda o:len(o.data.vertices))
bone=lambda n:np.array(arm.matrix_world@arm.data.bones[n].head_local)
eL,eR=bone('Bip01 LEye'),bone('Bip01 REye'); mid=(eL+eR)/2; xa=(eL-eR)/np.linalg.norm(eL-eR); za=np.array([0,0,1.]); za-=xa*za.dot(xa); za/=np.linalg.norm(za)
ya=np.cross(za,xa); hd=mid-bone('Bip01 Head'); hd-=xa*hd.dot(xa); hd[2]=0
if hd.dot(-ya)<0: ya=-ya
R=np.stack([xa,ya,za]); M=np.array(me.matrix_world)
def turn(name,share):
    r=Matrix(R.T.tolist())@Matrix.Rotation(np.radians(yaw*share),3,'Z')@Matrix.Rotation(np.radians(pit*share),3,'X')@Matrix(R.tolist()); b=arm.pose.bones[name]; w=arm.matrix_world@b.matrix; c=w.translation.copy(); b.matrix=arm.matrix_world.inverted()@(Matrix.Translation(c)@r.to_4x4()@Matrix.Translation(-c)@w); bpy.context.view_layer.update()
turn('Bip01 Neck',1/3); turn('Bip01 Head',2/3)
dg=bpy.context.evaluated_depsgraph_get(); ev=me.evaluated_get(dg).data
a=np.zeros(len(me.data.vertices)*3); ev.vertices.foreach_get('co',a); P=((a.reshape(-1,3)@M[:3,:3].T+M[:3,3])-mid)@R.T*1000
me.data.calc_loop_triangles(); uv=me.data.uv_layers[0].data
T=np.array([t.vertices[:] for t in me.data.loop_triangles]); L=np.array([[uv[l].uv[:] for l in t.loops] for t in me.data.loop_triangles]); mi=np.array([t.material_index for t in me.data.loop_triangles])
np.savez(out,P=P,T=T,UV=L,mi=mi,mats=[m.name for m in me.data.materials],R=R,mid=mid,ipd=np.linalg.norm(eL-eR)*1000,head=(bone('Bip01 Head')-mid)@R.T*1000)
