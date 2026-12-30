"""afro.py <seed> <out prefix> [mm out to the sheet's rim, degrees]: a short natural afro, fuller on top, lower at the sides and nape, out of her own photographed hairline: the shape, its sheet of coils (<out>_sheet.npz, seen from
straight above, sizes true on the head), the head with it (<out>_cap.npz) and the clumps and tufts that break the outline (ball.npz in HAIR_WORK). TOP and SIDE by environment: how far it stands out, mm. FORE: the share of the top's height that is gone at the back of the crown (0: as high there as in front; a tapered cut .5 to .6, or it is a box from the side)."""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); WORK=os.environ['HAIR_WORK']+'/'
import numpy as np
from hairline import *; import groom
rng=np.random.default_rng(int(sys.argv[1])); AM=np.radians(float(sys.argv[3]) if len(sys.argv)>3 else 134); TOP=float(os.environ.get('TOP',23)); SIDE=float(os.environ.get('SIDE',9)); DIP=float(os.environ.get('DIP',1)); FORE=float(os.environ.get('FORE',0)); sm=lambda x:np.clip(x,0,1)**2*(3-2*np.clip(x,0,1))
# her ears stand clear of it: the hair goes down behind them (as in rows.py), the old scalp there deeper still
from scipy.spatial import cKDTree
cf=P[T].mean(1); rr=np.linalg.norm(cf-K.C,axis=1); ear=H&~hair&(np.abs(cf[:,0])>66)&(cf[:,1]>58)&(cf[:,1]<108)&(cf[:,2]<22)&(cf[:,2]>-42)&(rr>f((cf-K.C)/rr[:,None])+2.5); te=cKDTree(K.sample(P,T[ear],20000))
hs_=np.unique(T[H&~hair]); hv_=np.setdiff1d(np.unique(T[H&hair]),hs_); hv_=hv_[cKDTree(P[hs_]).query(P[hv_])[0]>.05]; v_=P[hv_]-K.C; r_=np.linalg.norm(v_,axis=1); v_/=r_[:,None]; P[hv_]-=v_*(9*DIP*np.clip(1-te.query(P[hv_])[0]/22,0,1)**.7)[:,None]
def ears(d): q=d.reshape(-1,3); return te.query(K.C+q*(f(q)+4)[:,None])[0].reshape(d.shape[:-1])
wv=[(rng.normal(size=3)*k,rng.uniform(0,6),a) for k,a in ((3.,.06),(6.,.05),(9.,.035))]
def lift(d,al,th):       # d: directions out of the skull's middle
    e=np.maximum((edge(th)-al)*MM,0); full=SIDE*(.32+.68*sm((d[...,2]+.55)/.6))+(TOP-SIDE)*sm((d[...,2]-.12)/.72)*(1-FORE*sm((d[...,1]+.25)/1.)); w=1+sum(a*np.sin(d@v+p) for v,p,a in wv); n_=ears(d); return .5+1.6*(1-DIP)-6*DIP*np.clip(1-n_/9,0,1)**.7+np.clip((n_-3)/16,0,1)*full*w*(1-(1-np.clip(e/(full*2.1+4),0,1))**1.9)      # it rounds up out of the hairline
def pts(d,s=1.,o=0.):
    q=d.reshape(-1,3); a,t=pol(K.C+q*90); return (K.C+q*(f(q)+lift(q,a,t)*s+o)[:,None]).reshape(d.shape)
def gone(d): a,t=pol(K.C+d.reshape(-1,3)*90); return ((edge(t)-a)*MM).reshape(d.shape[:-1])      # mm in from the hairline
# the surface
A,B=80,22; th=np.linspace(-np.pi,np.pi,A+1); fr=1-(1-np.linspace(0,1,B))**1.35; al=np.radians(.05)+(edge(th)[None]+2.2/MM-np.radians(.05))*fr[:,None]; TH=np.broadcast_to(th,al.shape); d=ray(al,TH); V=K.C+d*(f(d.reshape(-1,3)).reshape(al.shape)+lift(d,al,TH))[...,None]
uv=np.stack([.5+.5*al/AM*np.cos(TH),.5+.5*al/AM*np.sin(TH)],-1); i=np.arange((B-1)*(A+1)).reshape(B-1,A+1)[:,:A].ravel(); F=np.r_[np.c_[i,i+1,i+A+2],np.c_[i,i+A+2,i+A+1]]; v=V.reshape(-1,3); n=np.cross(v[F[0,1]]-v[F[0,0]],v[F[0,2]]-v[F[0,0]]); F=F if n@(v[F[0,0]]-K.C)>0 else F[:,::-1]
# the coils: locks that stand up and curl over every way, single short ones at the hairline
def locks(n,band=None):
    t=rng.uniform(-np.pi,np.pi,n*5); E=edge(t); a=E*np.sqrt(rng.uniform(0,1,len(t))) if band is None else E-band/MM*rng.uniform(0,1,len(t)); a=np.abs(a); k=rng.uniform(0,1,len(t))<(np.sin(np.clip(a,.02,3))/np.maximum(a,.02) if band is None else 1)*np.clip(((E-a)*MM+1.5+1.4*rng.normal(size=len(t)))/9,0,1)**1.2; return t[k][:n],a[k][:n]
def lay(n,band,L,per,rad,pitch,frizz,wr):
    t0,a0=locks(n,band); n=len(t0); m=40; s=np.linspace(0,1,m)[None]; q=rng.uniform(0,6.28,n); bend=rng.normal(0,.9,(n,1)); g=q[:,None]+bend*s; l=rng.uniform(*L,(n,1)); x=np.cumsum(np.cos(g),1)*l/m; y=np.cumsum(np.sin(g),1)*l/m; C=np.stack([x,y,.5+4.5*np.sin(np.pi*.75*s)*rng.uniform(.4,1,(n,1))],-1)
    P_,N,R=groom.flat(groom.coil(C,per,rng.uniform(*rad,n),rng.uniform(*pitch,n),rng,spread=.24,loose=.2,frizz=frizz,phase=.2),wr,wr*.5); own=np.tile(np.arange(n),per); o=np.repeat(own,N); a_=a0[o]+P_[:,0]/MM; t_=t0[o]+P_[:,1]/(np.maximum(np.sin(np.clip(a_,.03,3.1)),.05)*MM); r=a_*MM; return np.stack([r*np.cos(t_),r*np.sin(t_),P_[:,2]],-1),N,R
S_=[lay(5200,None,(9,17),7,(1.2,2.),(2.8,4.4),.22,.085),lay(2600,20.,(5,11),5,(.9,1.6),(2.6,4.),.25,.065),lay(1500,5.,(2.5,6),2,(.7,1.3),(2.4,3.6),.25,.045)]
o=sys.argv[2]; te_=np.linspace(-np.pi,np.pi,721); np.save(o+'_edge.npy',np.stack([edge(te_)*np.cos(te_),edge(te_)*np.sin(te_)],1)/AM); os.environ.get('SHEET')=='0' or np.savez(o+'_sheet.npz',P=np.concatenate([x[0] for x in S_]).astype('f4'),N=np.concatenate([x[1] for x in S_]),R=np.concatenate([x[2] for x in S_]).astype('f4'),half=AM*MM); np.savez(o+'_cap.npz',V=v,F=F,uv=uv.reshape(-1,2),P=P,T=T,UV=UV,H=H,hair=hair)
# clumps that lie on it and tufts that stand out of it (the curls' tiles of tufts.py, as in ball.py)
CL=np.array([[0,704],[320,704],[640,704],[704,0]]); TU=np.array([[704,320],[704,512]]); VV,FF,UU,NN=[],[],[],[]; nv=0
def add(Q,u,Nn,nu,nw):
    global nv
    k=len(Q); VV.append(Q.reshape(-1,3)); UU.append(np.broadcast_to(u,Q.shape[:-1]+(2,)).reshape(-1,2)); NN.append(Nn.reshape(-1,3)); i=np.arange((nu-1)*nw).reshape(nu-1,nw)[:,:nw-1].ravel(); f_=np.r_[np.c_[i,i+1,i+nw+1],np.c_[i,i+nw+1,i+nw]]; FF.append((f_[None]+(np.arange(k)*nu*nw)[:,None,None]+nv).reshape(-1,3)); nv+=k*nu*nw
def tile(k,row,x,y):
    a,w,h=(CL[k%4],320,320) if row else (TU[k%2],320,192); X=(a[:,0][:,None,None]+x*w)/1024; return np.stack([X,np.broadcast_to(1-(a[:,1][:,None,None]+(1-y)*h)/1024,X.shape)],-1)
def frame(d,r): a=np.cross(d,np.where(np.abs(d[:,2:3])<.9,[[0,0,1.]],[[1.,0,0]])); a/=np.linalg.norm(a,axis=1,keepdims=True); b=np.cross(d,a); c,s=np.cos(r)[:,None],np.sin(r)[:,None]; return a*c+b*s,-a*s+b*c
def deep(d):      # a tapered cut: clumps and tufts as small as the hair under them is short, or they stand off the close sides like scales
    if not FORE: return np.ones(len(d))
    a_,t_=pol(K.C+d*90); return np.clip(lift(d,a_,t_)/20,.30,1)
def seeds(n,far): d=groom.fib(n)+rng.normal(0,.05,(n,3)); d/=np.linalg.norm(d,axis=1,keepdims=True); return d[(gone(d)>far)&(ears(d)>far+3)]
def clumps(n,size,s0,s1,dome):
    d=seeds(n,15.); n=len(d); a,b=frame(d,rng.uniform(0,6.28,n)); g=np.linspace(-1,1,4); y,x=np.meshgrid(g,g,indexing='ij'); h=(size*rng.uniform(.86,1.18,n)*np.clip(gone(d)/34,.45,1)*np.maximum(deep(d),.5))[:,None,None,None]/2/105; q=d[:,None,None]+(a[:,None,None]*x[...,None]+b[:,None,None]*y[...,None])*h; q/=np.linalg.norm(q,axis=-1,keepdims=True)
    Q=pts(q,rng.permutation(np.linspace(s0,s1,n))[:,None,None].repeat(16).reshape(-1))+q*(dome*deep(d)[:,None,None]*(1-np.minimum(x**2+y**2,1.6)))[...,None]; add(Q,tile(rng.integers(0,4,n),1,(x*.88+1)/2,(y*.88+1)/2),q,4,4); return n
def tufts(n,L,Wd,s,tilt):
    d=seeds(n,15.); n=len(d); a,b=frame(d,rng.uniform(0,6.28,n)); tl=np.radians(rng.uniform(*tilt,n))[:,None]; up=d*np.cos(tl)+b*np.sin(tl); y,x=np.meshgrid(np.linspace(0,1,2),np.linspace(-1,1,5),indexing='ij'); z=(rng.uniform(.75,1.2,n)*np.clip(np.minimum(gone(d),ears(d))/38,.4,1)*deep(d))[:,None,None,None]; k=rng.integers(0,2,n)
    Q=pts(d,s)[:,None,None]+up[:,None,None]*((y*(.16+.84*(1-np.abs(x)**2.4)))[...,None]*L*z)+a[:,None,None]*(x[...,None]*Wd/2*z)-d[:,None,None]*(x**2)[...,None]*2.; Nn=np.broadcast_to(d[:,None,None],Q.shape); t=tile(k,0,(x*.96+1)/2,.04+.94*y); add(Q,t,Nn,2,5); add(Q[:,:,::-1],t[:,:,::-1],Nn[:,:,::-1],2,5); return n
SHORT=os.environ.get('HEAD')=='close'      # (hair cut close: a tuft that stands up shows from behind as its thin edge, and a few in line read as a crease across the head: there they lie over)
c=clumps(300,40,.96,1.04,2.5),tufts(330,*((9,30,.95,(38,72)) if SHORT else (12,34,.95,(0,42))))
# the front edge: those stop 15 mm short of the hairline, and from above the brow was a smooth dark band, the rim of a cap. Small clumps run up to the line and a little over it here and there (tufts there read as thorns)
if float(os.environ.get('BROW',1)):
    r2=np.random.default_rng(11); big=groom.fib(9000); a_,t_=pol(K.C+big*90); g_=(edge(t_)-a_)*MM; q_=K.C+big*(f(big)+1)[:,None]; fr=((q_[:,1]<74)&(q_[:,2]>16)|SHORT&(q_[:,1]>96)&(q_[:,2]<-10))&(ears(big)>9)
    def pick(lo,hi,gap):      # spread evenly, none closer than `gap` mm to another
        i=np.where(fr&(g_>lo)&(g_<hi))[0]; i=r2.permutation(i); got=[]
        for j in i:
            if all(np.linalg.norm(q_[j]-q_[k])>gap for k in got): got.append(j)
        d=big[got]+r2.normal(0,.008,(len(got),3)); return d/np.linalg.norm(d,axis=1,keepdims=True)
    for lo,hi,gap,size,s_ in ((14.,30.,11.,27.,1.02),(6.5,15.,8.5,21.,1.)):
        d=pick(lo,hi,gap*(1.25 if SHORT else 1)); n=len(d); a,b=frame(d,r2.uniform(0,6.28,n)); g=np.linspace(-1,1,3); y,x=np.meshgrid(g,g,indexing='ij'); h=(size*r2.uniform(.82,1.22,n))[:,None,None,None]/2/105; q=d[:,None,None]+(a[:,None,None]*x[...,None]+b[:,None,None]*y[...,None])*h; q/=np.linalg.norm(q,axis=-1,keepdims=True)
        Q=pts(q,s_)+q*(1.+1.9*(1-np.minimum(x**2+y**2,1.4)/1.4)+r2.uniform(0,.8,n)[:,None,None])[...,None]
        if os.environ.get('NAPE'): m_=pts(d,s_)[:,None,None]; lo_=float(os.environ['NAPE'])-9; Q=m_+(Q-m_)*np.where(Q[...,2]<lo_,np.clip((m_[...,2]-lo_)/np.maximum(m_[...,2]-Q[...,2],1e-3),0,1),1.)[...,None]      # a corner that hangs under the nape's line is drawn back to it
        add(Q,tile(r2.integers(0,4,n),1,(x*.88+1)/2,(y*.88+1)/2),q,3,3); c=c+(n,)
np.savez(WORK+'ball.npz',V=np.concatenate(VV),F=np.concatenate(FF),uv=np.concatenate(UU),N=np.concatenate(NN)); print('clumps, tufts',c,'triangles',len(F)+sum(map(len,FF)),'whole breadth',np.ptp(V[...,0]).round(),'length',np.ptp(V[...,1]).round(),'top',V[...,2].max().round())
