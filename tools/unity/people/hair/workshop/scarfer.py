# scarfer.py -- <p.fbx> <out npz> <ring|tuck|bib> <hex colour>: the scarf layer as RocketboxLayers would cut it, for shot.py's WEAR
import bpy,sys,os,numpy as np
from collections import defaultdict
a=sys.argv[sys.argv.index('--')+1:]; f,out,kind,col=a[:4]; d=os.path.dirname(os.path.abspath(f))
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f)
arm=next(o for o in bpy.data.objects if o.type=='ARMATURE'); J=lambda n:np.array((lambda v:(-v.x,v.z,-v.y))(arm.matrix_world@arm.data.bones[n].head_local))
neck,head=J('Bip01 Neck'),J('Bip01 Head'); ct=min(J('Bip01 Spine2')[1],neck[1]-.06); Nk,NT,NZ,HZ=neck[1],head[1],neck[2],head[2]
def fam(n):
    for k,v in (('Clavicle','S'),('UpperArm','U'),('Neck','N'),('Head','H'),('Spine','T'),('Pelvis','T')):
        if k in n: return v
    return 'H' if any(k in n for k in ('Eye','Lip','Jaw','Cheek','Brow','Tongue','Nose','Mouth','Lid','MMid','MBottom','MUpper')) else 'O'
o=max((o for o in bpy.data.objects if o.type=='MESH'),key=lambda o:len(o.data.vertices)); me=o.data; W=np.array(o.matrix_world); gn=[g.name for g in o.vertex_groups]
co=np.array([v.co for v in me.vertices]); w=(co@W[:3,:3].T)+W[:3,3]; P=np.c_[-w[:,0],w[:,2],-w[:,1]]
F=[fam(gn[max(v.groups,key=lambda g:g.weight).group]) if v.groups else 'O' for v in me.vertices]
me.calc_loop_triangles(); mats=[m.name.split('.')[0] for m in me.materials]; bi=next(i for i,m in enumerate(mats) if m.endswith('_body')); im=bpy.data.images.load('%s/%s_dye.png'%(d,mats[bi])); im.colorspace_settings.name='Non-Color'; iw,ih=im.size; px=np.array(im.pixels[:]).reshape(ih,iw,-1)[...,:3].sum(2)
uv=me.uv_layers.active.data
hairy=[i for i,m in enumerate(mats) if m.endswith(('_hair','_opacity'))]
R=(-np.c_[[0]]) ; tri=[]
for t in me.loop_triangles:
    if t.material_index in hairy: continue
    c=[]
    for v,l in zip(t.vertices,t.loops):
        u=uv[l].uv; sk=t.material_index!=bi or px[int(np.clip(u.y%1*ih,0,ih-1)),int(np.clip(u.x%1*iw,0,iw-1))]<.15; c.append((P[v],F[v],bool(sk)))
    tri.append(c)
def jaw(p): return p[1]<=NT-.042+.03*np.clip((HZ+.07-p[2])/.13,-.5,1.5)
def ofneck(p,f,s):
    if f!='H': return f=='N'
    if not s and p[2]>=NZ: return False
    z=NZ+(HZ-NZ)*(p[1]-Nk)/(NT-Nk); return np.hypot(p[0],p[2]-z)<.10
def line(p,wide,front,back):
    top=Nk+.03; low=front if p[2]>NZ else back; u=np.clip((top-p[1])/max(top-low,.001),0,1); return abs(p[0])<wide*np.sqrt(1-u*u)
w_,fr,bk=[float(x) for x in os.environ.get('RING','.095,.085,.045').split(',')]
def keep(q):
    p,f,s=q
    if kind=='bib': r=ofneck(p,f,s) or (f in 'TS' and line(p,.115,ct-.05,Nk-.045))
    elif kind=='ring': r=ofneck(p,f,s) or (f in 'TS' and line(p,w_,Nk-fr,Nk-bk))
    else: r=s and (ofneck(p,f,s) or f in 'TS') and line(p,w_ if p[1]<Nk+.03 else 9,Nk-fr,Nk-bk)
    return r and (not s or jaw(p))
def mix(a,b,t): c=a if t<.5 else b; return (a[0]+(b[0]-a[0])*t,c[1],c[2])
def cut(a,b):
    lo,hi=0.,1.
    for _ in range(6):
        m=(lo+hi)/2
        if keep(mix(a,b,m)): lo=m
        else: hi=m
    return mix(a,b,lo)
kept=[]
for c in tri:
    k=[keep(x) for x in c]; n=sum(k)
    if n==3: kept.append([x[0] for x in c])
    elif n==1: i=k.index(True); x=c[i]; b1,b2=c[(i+1)%3],c[(i+2)%3]; kept.append([x[0],cut(x,b1)[0],cut(x,b2)[0]])
    elif n==2: i=k.index(False); x=c[i]; b1,b2=c[(i+1)%3],c[(i+2)%3]; p1,p2=cut(b1,x)[0],cut(b2,x)[0]; kept+= [[b1[0],b2[0],p2],[b1[0],p2,p1]]
ids={}; Q=[]; T=[]
for t in kept:
    k=[]
    for p in t:
        q=tuple(np.round(p*1e4).astype(int))
        if q not in ids: ids[q]=len(Q); Q.append(p)
        k.append(ids[q])
    if len(set(k))==3: T.append(k)
Q=np.array(Q); T=np.array(T); fn=np.cross(Q[T[:,1]]-Q[T[:,0]],Q[T[:,2]]-Q[T[:,0]]); N=np.zeros_like(Q)
for i in range(3): np.add.at(N,T[:,i],fn)
N/=np.linalg.norm(N,axis=1,keepdims=True)+1e-12
if ((Q-np.array([0,Nk,NZ]))[:,[0,2]]*N[:,[0,2]]).sum()<0: N=-N

# the room each point has under what the body wears over it: the way out along its normal to the nearest cloth, up to 3 cm
near=[c for c in tri if not (c[0][2] and c[1][2] and c[2][2]) and max(x[0][1] for x in c)>ct-.08 and min(x[0][1] for x in c)<NT+.02 and max(abs(x[0][0]) for x in c)<.2]
A_=np.array([c[0][0] for c in near]).reshape(-1,3); E1=np.array([c[1][0] for c in near]).reshape(-1,3)-A_; E2=np.array([c[2][0] for c in near]).reshape(-1,3)-A_; room=np.full(len(Q),.03)
if kind=='tuck' and len(near):
    for i in range(len(Q)):
        q0=Q[i]+N[i]*.0004; h=np.cross(N[i],E2); de=(E1*h).sum(1); ok=np.abs(de)>1e-12; iv=np.where(ok,1/np.where(ok,de,1),0); s0=q0-A_; u=(s0*h).sum(1)*iv; qv=np.cross(s0,E1); v=(qv@N[i])*iv; t_=(E2*qv).sum(1)*iv
        m=ok&(u>=-.02)&(v>=-.02)&(u+v<=1.02)&(t_>0)&(t_<.03)
        if m.any(): room[i]=t_[m].min()
tight=float(os.environ.get('TIGHT','0')); gone_=(room<tight)[T].any(1); T=T[~gone_]; th=np.clip(room-.002,.0004,.008); O=Q+N*th[:,None]; e=defaultdict(int)
for t in T:
    for i in range(3): a_,b_=t[i],t[(i+1)%3]; e[(min(a_,b_),max(a_,b_))]+=1
H=[]; n=len(Q)
for t in T:
    for i in range(3):
        a_,b_=t[i],t[(i+1)%3]
        if e[(min(a_,b_),max(a_,b_))]==1: H+=[[a_,b_,b_+n],[a_,b_+n,a_+n]]
c=np.array([int(col[i:i+2],16) for i in (0,2,4)])/255.; A=np.r_[O,Q+N*np.minimum(.0015,th*.5)[:,None]]; np.savez(out,P=A.astype('f4'),C=np.tile(c,(len(A),1)).astype('f4'),T=np.array(T.tolist()+H)); ar=.5*np.linalg.norm(fn,axis=1); vis=(room>.0299)[T].all(1); nk=[x for c in tri for x in c if x[1]=='N']; print('SCARF',os.path.basename(os.path.dirname(f)) if '/own_' in f else '',kind,'open cm2 %.0f of %.0f, neck bare %.2f, low %.3f;'%(ar[vis].sum()*1e4,ar.sum()*1e4,sum(x[2] for x in nk)/max(1,len(nk)),Q[:,1].min()-Nk),len(A),'points',len(T)+len(H),'triangles, neck %.3f chest top %.3f'%(Nk,ct))
