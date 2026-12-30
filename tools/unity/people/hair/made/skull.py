"""The skull under a moulded hairdo: the library's bald head without its ears, sized to the person's own forehead, temples and nape, its width and length held to real heads."""
import numpy as np
C=np.array([0.,86.,22.])
def head_ids(h): return [i for i,m in enumerate(h['mats']) if str(m).endswith('_head')][0]
def sample(P,T,n,seed=0):
    rng=np.random.default_rng(seed); a,b,c=P[T[:,0]],P[T[:,1]],P[T[:,2]]; ar=np.linalg.norm(np.cross(b-a,c-a),axis=1); k=rng.choice(len(T),n,p=ar/ar.sum()); u=rng.random((n,2)); f=u.sum(1)>1; u[f]=1-u[f]
    return a[k]+(b-a)[k]*u[:,:1]+(c-a)[k]*u[:,1:]
def bald(b,W=70.):
    T=b['T'][b['mi']==head_ids(b)]; P=b['P']; c=P[T].mean(1); T=T[(P[T][:,:,2].min(1)>-70)&~((np.abs(P[T][:,:,0]).max(1)>W)&(c[:,2]<36)&(c[:,1]>40)&(c[:,1]<140))]
    Q=sample(P,T,30000); v=Q-C; r=np.linalg.norm(v,axis=1); u=v/r[:,None]                       # only the outermost surface along each way
    key=np.round(u*14).astype(int)@np.array([1,100,10000]); o=np.argsort(-r); _,i=np.unique(key[o],return_index=True); top=dict(zip(key[o][i],r[o][i])); keep=r>np.array([top[k] for k in key])-9; Q=Q[keep]; return Q*[1,1,1]
def fit(Q,deg=8,lam=2e-3):                              # one smooth closed surface: spherical harmonics, the ears' holes bridged
    from scipy.special import sph_harm_y as Y
    def B(d):
        th=np.arccos(np.clip(d[:,2],-1,1)); ph=np.arctan2(d[:,1],d[:,0]); o=[]; g=[]
        for l in range(deg+1):
            for m in range(-l,l+1): v=Y(l,abs(m),th,ph); o.append(v.real if m>=0 else v.imag); g.append(l)
        return np.stack(o,1),np.array(g,float)
    Q=np.r_[Q,Q*[-1,1,1]]; v=Q-C; r=np.linalg.norm(v,axis=1); A,g=B(v/r[:,None]); co=np.linalg.solve(A.T@A/len(A)+np.diag(lam*(g*(g+1))**2*1e-2),A.T@r/len(A)); return lambda d:B(d)[0]@co
