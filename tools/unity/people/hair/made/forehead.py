"""forehead.py -- <in fbx> <out fbx>: a library head whose fringe is moulded into the mesh gets a plain forehead (blender -b --python). Without its hair the fringe's ledge showed as creases over the brow (Sports_Female_02, Female_Adult_03; 2026-12-31).
The clean places of the forehead and their mirror images give one smooth surface; every place between brow and hairline is brought onto it, with its normals, and what was drawn from the hair's part of the picture is drawn from the skin's."""
import bpy,sys,numpy as np
from mathutils import Vector
src,out=sys.argv[sys.argv.index('--')+1:][:2]; bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=src)
arm=next(o for o in bpy.data.objects if o.type=='ARMATURE'); me=max((o for o in bpy.data.objects if o.type=='MESH'),key=lambda o:len(o.data.vertices)); M=me.data
b=lambda n:np.array(arm.matrix_world@arm.data.bones[n].head_local); eL,eR=b('Bip01 LEye'),b('Bip01 REye'); mid=(eL+eR)/2; xa=(eL-eR)/np.linalg.norm(eL-eR); za=np.array([0,0,1.]); za-=xa*za.dot(xa); za/=np.linalg.norm(za); ya=np.cross(za,xa); hd=mid-b('Bip01 Head'); hd[2]=0
if hd.dot(-ya)<0: ya=-ya
R=np.stack([xa,ya,za]); W=np.array(me.matrix_world); c=np.zeros(len(M.vertices)*3); M.vertices.foreach_get('co',c); P=((c.reshape(-1,3)@W[:3,:3].T+W[:3,3])-mid)@R.T*1000      # mm, the front is -y
S=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1)); x,y,z=P.T; k=next(n for n,m in enumerate(M.materials) if m.name.split('.')[0].endswith('_head')); mine=np.zeros(len(P),bool)
F=[p for p in M.polygons if p.material_index==k]
for p in F: mine[list(p.vertices)]=True
near=mine&(z>20)&(z<82)&(np.abs(x)<66)&(y<45); w=np.where(near,S(24,32,z)*S(80,70,z)*S(64,54,np.abs(x)),0)
base=lambda X,Z:np.stack([X**i*Z**j for i in (0,2,4) for j in range(4)],1); s=np.array([60.,60.]); use=np.nonzero(near)[0]; keep=np.ones(len(use),bool)      # (even in x: both halves of a forehead are one)
for _ in range(12):
    q=np.linalg.lstsq(base(x[use][keep]/s[0],z[use][keep]/s[1]),y[use][keep],rcond=None)[0]; r=y[use]-base(x[use]/s[0],z[use]/s[1])@q; keep=(r>-1.0)&(r<2.5)
f=lambda X,Z:base(X/s[0],Z/s[1])@q; e=.5; fx=(f(x+e,z)-f(x-e,z))/(2*e); fz=(f(x,z+e)-f(x,z-e))/(2*e); N=np.stack([fx,-np.ones(len(x)),fz],1); N/=np.linalg.norm(N,axis=1)[:,None]; print('FOREHEAD places',len(use),'clean',keep.sum(),'moved at most %.1f mm'%np.abs((f(x,z)-y)*w).max())
P[:,1]+=(f(x,z)-y)*w; # the temples: the old hair stood 4 to 5 mm off them, a step beside the eye once it is skin; brought in to where the temple lies
th=np.degrees(np.arctan2(np.abs(P[:,0]),-(P[:,1]-75))); ra=np.hypot(P[:,0],P[:,1]-75); rt=np.interp(th,[45,55,62,75,92],[88,84,81,79,82])-np.clip(z-45,0,40)*.12; side=np.where(mine&(z<78)&(th<100),S(47,56,th)*S(11,19,z),0); k_=1-np.clip(ra-rt,0,9)*side/np.maximum(ra,1); print('FOREHEAD temples brought in at most %.1f mm'%((1-k_)*ra).max()); P[:,0]*=k_; P[:,1]=75+(P[:,1]-75)*k_
L=np.linalg.inv(W); C=(P/1000@R+mid)@L[:3,:3].T+L[:3,3]
uv=M.uv_layers[0].data; clean=np.zeros(len(P),bool); clean[use[keep]]=True; ob=W[:3,:3]/np.linalg.norm(W[:3,:3],axis=0); cn=np.array([l.vector[:] for l in M.corner_normals]); A=[];U=[]
for p in F:
    v=list(p.vertices)
    if clean[v].all():
        for l in p.loop_indices: i=M.loops[l].vertex_index; A.append(i); U.append(uv[l].uv[:])
A,U=np.array(A),np.array(U); g=lambda i:np.stack([(x[i]/60)**a*(z[i]/60)**b for a in range(5) for b in range(4) if a+b<5],1); med=np.median(U,0); ok=np.linalg.norm(U-med,axis=1)<.22
for _ in range(6): h=np.linalg.lstsq(g(A[ok]),U[ok],rcond=None)[0]; d=np.linalg.norm(U-g(A)@h,axis=1); ok=d<max(.008,2*np.median(d))
n=0
for p in F:
    v=np.array(p.vertices)
    if (w[v]>.35).all():
        t=g(v)@h
        if max(np.linalg.norm(np.array(uv[l].uv[:])-t[j]) for j,l in enumerate(p.loop_indices))>.02:
            n+=1
            for j,l in enumerate(p.loop_indices): uv[l].uv=t[j]
    for l in p.loop_indices:
        i=M.loops[l].vertex_index
        if w[i]>0: a=cn[l]*(1-w[i])+(N[i]@R)@ob*w[i]; cn[l]=a/np.linalg.norm(a)
M.vertices.foreach_set('co',C.ravel()); M.update(); vn=np.array([v.normal[:] for v in M.vertices])
for p in F:
    for l in p.loop_indices:
        i=M.loops[l].vertex_index
        if side[i]>0 and k_[i]<1: a=cn[l]*(1-side[i])+vn[i]*side[i]; cn[l]=a/np.linalg.norm(a)
M.normals_split_custom_set([Vector(a) for a in cn]); print('FOREHEAD faces drawn from the hair, now from the skin',n)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.export_scene.fbx(filepath=out,use_selection=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
