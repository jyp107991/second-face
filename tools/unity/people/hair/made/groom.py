"""Real strands for coily hair (mm, eyes' frame): locks of coils that share their turn, loosened strand by strand."""
import numpy as np
def noise1(n,m,k,rng):           # smooth random walk along a strand: n strands, m points, k knots
    a=rng.normal(size=(n,k,3)); x=np.linspace(0,k-1.001,m); i=x.astype(int); f=(x-i)[None,:,None]; f=f*f*(3-2*f); return a[:,i]*(1-f)+a[:,i+1]*f
def frames(P):
    T=np.gradient(P,axis=1); T/=np.linalg.norm(T,axis=-1,keepdims=True)+1e-9
    U=np.zeros_like(P); u=np.cross(T[:,0],np.where(np.abs(T[:,:1,2])<.9,np.array([[0,0,1.]]),np.array([[1.,0,0]]))); u/=np.linalg.norm(u,axis=1,keepdims=True)
    for j in range(P.shape[1]):
        u=u-T[:,j]*(u*T[:,j]).sum(1,keepdims=True); u/=np.linalg.norm(u,axis=1,keepdims=True)+1e-9; U[:,j]=u
    return T,U,np.cross(T,U)
def coil(C,per,rad,pitch,rng,spread=1.6,loose=.35,frizz=.6,phase=.5):
    """C: lock centres (n,m,3); per: strands in a lock; rad/pitch in mm (n,)"""
    n,m,_=C.shape; T,U,V=frames(C); s=np.r_[0,1]; L=np.concatenate([np.zeros((n,1)),np.cumsum(np.linalg.norm(np.diff(C,axis=1),axis=2),axis=1)],1); out=[]
    ph0=rng.uniform(0,2*np.pi,n); hand=rng.choice([-1,1],n); wob=noise1(n,m,8,rng)[...,0]*.9
    for k in range(per):
        a=ph0[:,None]+hand[:,None]*(2*np.pi*L/pitch[:,None]*(1+rng.normal(0,.03,(n,1)))+wob)+rng.normal(0,phase,(n,1))
        r=rad[:,None]*(1+rng.normal(0,loose,(n,1))*.6)*np.clip(L/12,0,1)
        off=rng.normal(0,spread,(n,1,2))*np.clip(L/15,0,1)[...,None]
        Q=C+U*(np.cos(a)*r+off[...,0])[...,None]+V*(np.sin(a)*r+off[...,1])[...,None]+noise1(n,m,14,rng)*frizz*np.clip(L/20,0,1)[...,None]
        cut=rng.uniform(.82,1,n); out.append((Q,cut))
    return out
def fib(n): i=np.arange(n)+.5; z=1-2*i/n; p=np.pi*(1+5**.5)*i; r=np.sqrt(1-z*z); return np.stack([r*np.cos(p),r*np.sin(p),z],1)
def puff(tie,ax,R,n=700,per=14,seed=1,m=150,rad=(1.7,2.9),pitch=(4.2,6.5),drop=.0):
    """a ball of locks out of a tie: tie point, axis out of the head, half sizes across/out"""
    rng=np.random.default_rng(seed); ax=ax/np.linalg.norm(ax); u=np.cross(ax,[0,0,1.]); u/=np.linalg.norm(u); v=np.cross(u,ax)
    d=fib(int(n*1.18)); d=d[d[:,2]>-.72]; n=len(d); d+=rng.normal(0,.06,d.shape); d/=np.linalg.norm(d,axis=1,keepdims=True)
    lump=1+.05*np.sin(d@rng.normal(size=(3,))*4+1)+.05*np.sin(d@rng.normal(size=(3,))*7)+rng.normal(0,.035,n)
    loc=d*np.array([R[0],R[0]*.94,R[1]])*lump[:,None]; cen=tie+ax*R[1]*.80; end=cen+loc[:,:1]*u+loc[:,1:2]*v+loc[:,2:]*ax
    a=rng.uniform(0,2*np.pi,n); r0=9*np.sqrt(rng.uniform(0,1,n)); st=tie+(np.cos(a)*r0)[:,None]*u+(np.sin(a)*r0)[:,None]*v
    t=np.linspace(0,1,m)[None,:,None]; mid=tie+ax*R[1]*.45+(end-cen)*.35                        # out of the tie, then round to its place
    C=(1-t)**2*st[:,None]+2*t*(1-t)*mid[:,None]+t*t*end[:,None]; C=C+noise1(n,m,6,rng)*3.*np.clip(t*2,0,1); C[...,2]-=drop*(t[...,0]**2)
    return coil(C,per,rng.uniform(*rad,n),rng.uniform(*pitch,n),rng)
def flat(parts,rw=.055,rt=.02):
    P,N,Rr=[],[],[]
    for Q,cut in parts:
        m=Q.shape[1]
        for i in range(len(Q)):
            k=max(6,int(m*cut[i])); P.append(Q[i,:k]); N.append(k); x=np.linspace(0,1,k); Rr.append(rw+(rt-rw)*np.clip((x-.7)/.3,0,1))
    return np.concatenate(P).astype('f4'),np.array(N),np.concatenate(Rr).astype('f4')
def _views():
    out=[]
    for n in ([1,0,0],[-1,0,0],[0,-1,0],[0,1,0],[0,0,1],[0,0,-1],[.7071,-.7071,0],[-.7071,-.7071,0]):
        n=np.array(n,float); up=np.array([0,0,1.]) if abs(n[2])<.9 else np.array([0,1.,0]); u=np.cross(up,n); u/=np.linalg.norm(u); out.append((u.tolist(),np.cross(n,u).tolist(),n.tolist()))
    return out
VIEWS=_views()          # right, up, towards the camera
if __name__=='__main__':
    import sys
    P,N,R=flat(puff(np.zeros(3),np.array([0,.55,.83]),(74,62))); np.savez(sys.argv[1],P=P,N=N,R=R); print(len(N),len(P))
