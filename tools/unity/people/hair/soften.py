"""soften.py -- <own fbx> <the library head it was made from> <out fbx> [share]: a reshaped woman's lower face brought back to that of the woman she was made from.
more.py keeps, of hundreds of mixes, the one farthest from every other face, and that lies at the edge of what it may do: a chin 3 to 4 mm lower at the same place of the face on the two looked at (own_P14, P10), a wider jaw, and the lowest point under the chin 6 to 8 mm lower on some fifteen women
(measured 2026-12-30, after the owner's "she has a very masculine face"). Eyes, brows, nose and cheekbones keep their change, which is what tells one person from another; from under the nose down she has the library woman's own length and width.
The two heads are compared at the same places of the photograph, which all the library's women share; everything near (lashes, teeth, hair by the jaw, the bones of the face) goes along, softly."""
import bpy,sys,os,numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
own,base,out=sys.argv[sys.argv.index('--')+1:][:3]; share=float(sys.argv[sys.argv.index('--')+4]) if len(sys.argv)>sys.argv.index('--')+4 else 1.
FACE=os.environ.get('FACE')      # FACE=1: the whole face and not only its lower part; with a share below 0 it goes away from the other woman: what tells the two apart grows (own_F4 from own_F1, whom three readers took for sisters)
G=np.array([(u,v) for v in np.linspace(.44,.86,43) for u in np.linspace(.20,.80,41)])
def load(f):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f); arm=next(o for o in bpy.data.objects if o.type=='ARMATURE'); me=max((o for o in bpy.data.objects if o.type=='MESH'),key=lambda o:len(o.data.vertices))
    if me.data.shape_keys: bpy.context.view_layer.objects.active=me; me.shape_key_clear()
    b=lambda n:np.array(arm.matrix_world@arm.data.bones[n].head_local); eL,eR=b('Bip01 LEye'),b('Bip01 REye'); mid=(eL+eR)/2; xa=(eL-eR)/np.linalg.norm(eL-eR); za=np.array([0,0,1.]); za-=xa*za.dot(xa); za/=np.linalg.norm(za); ya=np.cross(za,xa); hd=mid-b('Bip01 Head'); hd[2]=0
    if hd.dot(-ya)<0: ya=-ya
    R=np.stack([xa,ya,za]); M=np.array(me.matrix_world); c=np.zeros(len(me.data.vertices)*3); me.data.vertices.foreach_get('co',c); P=((c.reshape(-1,3)@M[:3,:3].T+M[:3,3])-mid)@R.T*1000
    me.data.calc_loop_triangles(); uv=me.data.uv_layers[0].data; k=next(n for n,m in enumerate(me.data.materials) if m.name.split('.')[0].endswith('_head')); tr=[t for t in me.data.loop_triangles if t.material_index==k]; T=np.array([t.vertices[:] for t in tr]); V=[Vector((*uv[l].uv[:],0)) for t in tr for l in t.loops]; tree=BVHTree.FromPolygons(V,[(3*n,3*n+1,3*n+2) for n in range(len(T))]); r=np.full((len(G),3),np.nan)
    for n,(u,v) in enumerate(G):
        h=tree.ray_cast(Vector((u,v,1)),Vector((0,0,-1)))
        if h[0] is None: continue
        A=np.array([V[3*h[2]+j][:2] for j in range(3)]); r[n]=np.linalg.lstsq(np.r_[A.T,[[1,1,1]]],np.array([u,v,1]),rcond=None)[0]@P[T[h[2]]]
    return arm,me,mid,R,P,r
B=load(base)[5].copy(); arm,me,mid,R,P,O=load(own); S=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
ok=~np.isnan(B).any(1)&~np.isnan(O).any(1); ok&=(np.linalg.norm(np.nan_to_num(B-O),axis=1)<16)&(O[:,1]<62)&(np.abs(O[:,0])<74)&(O[:,2]<(34 if FACE else 6))&(O[:,2]>-128); Q=O[ok]; D=(B-O)[ok]*share*(S(-26,-58,Q[:,2]) if not FACE else S(34,22,Q[:,2])*S(1.,1.7,np.hypot((np.abs(Q[:,0])-31)/20,Q[:,2]/12))*S(-124,-104,Q[:,2])*S(72,56,np.abs(Q[:,0])))[:,None]
if os.environ.get('MOUTH'):      # MOUTH=<mm>: the corners of the mouth that much higher (with share 0: nothing else moves): a library woman photographed with hers pulled down reads as sour whatever is said to her
    for u in (.456,.545): c=O[np.nanargmin(np.where(np.isnan(O).any(1),9,np.hypot(G[:,0]-u,G[:,1]-.593)))]; w=float(os.environ['MOUTH'])*np.exp(-((Q-c)**2*[1/11.**2,1/16.**2,1/9.**2]).sum(1)); D[:,2]+=w; D[:,1]+=.35*w; D[:,0]+=np.sign(c[0])*.25*w; print('SOFTEN corner of the mouth at',c.round(1))
D[:,0]=(D[:,0]-0)*1.; print('SOFTEN places',ok.sum(),'moved on the mean %.1f mm, at most %.1f; the chin %+.1f mm up'%(np.linalg.norm(D,axis=1).mean(),np.linalg.norm(D,axis=1).max(),D[(np.abs(Q[:,0])<9)&(Q[:,2]<-88)&(Q[:,1]<14)][:,2].mean()))
def field(X):
    o=np.zeros_like(X)
    for s in range(0,len(X),2000):
        x=X[s:s+2000]; d=((x[:,None]-Q[None])**2).sum(2); m=d.min(1); w=np.exp(-(d-m[:,None])/(2*7.**2)); o[s:s+2000]=(w@D)/w.sum(1)[:,None]*np.exp(-m/(2*22.**2))[:,None]
    return o
near=(P[:,2]<(44 if FACE else 0))&(P[:,2]>-190)&(np.abs(P[:,0])<110)&(P[:,1]<100); N=P.copy(); N[near]+=field(P[near]); Mi=me.matrix_world.inverted()
for i in np.nonzero(near)[0]: me.data.vertices[i].co=Mi@Vector(N[i]/1000@R+mid)
bpy.context.view_layer.objects.active=arm; bpy.ops.object.mode_set(mode='EDIT'); A=arm.matrix_world.inverted(); kids=[]; walk=lambda b:[(kids.append(c),walk(c)) for c in b.children]; walk(arm.data.edit_bones['Bip01 Head']); n=0
for b in kids:
    p=((np.array(arm.matrix_world@b.head)-mid)@R.T*1000)[None]; d=field(p)[0] if -190<p[0,2]<0 else np.zeros(3)
    if np.linalg.norm(d)>.05: t=b.tail-b.head; b.use_connect=False; b.head=A@Vector((p[0]+d)/1000@R+mid); b.tail=b.head+t; n+=1
bpy.ops.object.mode_set(mode='OBJECT'); bpy.ops.object.select_all(action='SELECT'); bpy.ops.export_scene.fbx(filepath=out,use_selection=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP'); print('SOFTEN bones of the face',n)
