"""seam.py: where a head's mesh and its neck are two sheets that overlap at the nape (the heads shaped after the men the owner kept: own_P25, P51), the neck's upper edge stood 2 to 3 mm outside the head and drew a dark line across the back of
the neck. shut(P, T, H): the points with the neck's edge tucked just under the head's sheet and the head's edge laid onto the neck's. A head whose mesh is whole comes back as it was."""
import numpy as np
from scipy.spatial import cKDTree
def shut(P,T,H,say=True):
    Q=np.unique(P.round(2),axis=0,return_inverse=True)[1].ravel(); X=np.zeros((Q.max()+1,3)); X[Q]=P; F=Q[T[H]]; n=len(X)
    E=np.sort(np.concatenate([F[:,[0,1]],F[:,[1,2]],F[:,[2,0]]]),axis=1); of=np.tile(np.arange(len(F)),3); u,inv,c=np.unique(E,axis=0,return_inverse=True,return_counts=True); be=np.where(c[inv.ravel()]==1)[0]; ed,fa=E[be],of[be]
    mid=X[ed].mean(1); cf=X[F].mean(1); m=(mid[:,1]>84)&(mid[:,2]<-60)&(mid[:,2]>-128); up=np.unique(ed[m&(cf[fa][:,2]>mid[:,2]+.4)]); lo=np.unique(ed[m&(cf[fa][:,2]<mid[:,2]-.4)])
    if len(up)<6 or len(lo)<6: return P
    def others(v,rings=3):      # the head's faces but those round v
        a=np.zeros(n,bool); a[v]=True
        for _ in range(rings): a[F[a[F].any(1)]]=True
        return ~a[F].any(1)
    w=np.array([(i,j,12-i-j) for i in range(13) for j in range(13-i)],float)/12
    def onto(v,keep,most,by):
        f=F[keep&(cf[:,1]>70)&(cf[:,2]<-40)&(cf[:,2]>-170)]; s=np.einsum('kj,fjc->fkc',w,X[f]).reshape(-1,3); d,i=cKDTree(s).query(X[v]); ok=d<most; o=X[v]-np.array([0,70.,0]); o[:,2]=0; o/=np.linalg.norm(o,axis=1)[:,None]; Y=X.copy(); Y[v[ok]]=s[i[ok]]+by*o[ok]; return Y,d[ok]
    both=np.intersect1d(up,lo); up,lo=np.setdiff1d(up,both),np.setdiff1d(lo,both)
    X,d1=onto(lo,others(lo),9,-.6); X,d2=onto(up,others(up),9,.1)
    if say: print('neck seam shut: points of the neck tucked under',len(d1),'by mm, most',d1.max().round(1) if len(d1) else 0,'| of the head laid on',len(d2),d2.max().round(1) if len(d2) else 0)
    return X[Q]
