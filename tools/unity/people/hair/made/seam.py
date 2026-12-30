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
        # only straight in or out from the neck's axis: moved to the nearest point, some of the faces folded over, and the game does not draw a face from behind (own_P25: holes at the nape, run 52795315663)
        f=F[keep&(cf[:,1]>70)&(cf[:,2]<-40)&(cf[:,2]>-170)]; s=np.einsum('kj,fjc->fkc',w,X[f]).reshape(-1,3); ax=np.array([0,70.]); pol=lambda p:(np.arctan2(p[:,0],p[:,1]-ax[1])*55,np.hypot(p[:,0],p[:,1]-ax[1]),p[:,2])
        a,r,z=pol(s); av,rv,zv=pol(X[v]); d,i=cKDTree(np.c_[a,z]).query(np.c_[av,zv]); ok=(d<3)&(np.abs(r[i]-rv)<most); Y=X.copy(); k=((r[i]+by)/np.maximum(rv,1))[ok]; Y[v[ok],0]*=k; Y[v[ok],1]=ax[1]+(Y[v[ok],1]-ax[1])*k; return Y,np.abs(r[i]-rv)[ok]
    both=np.intersect1d(up,lo); up,lo=np.setdiff1d(up,both),np.setdiff1d(lo,both)
    X,d1=onto(lo,others(lo),9,-.6); X,d2=onto(up,others(up),9,.1)
    def turned(Z): A=Z[F]; q=np.cross(A[:,1]-A[:,0],A[:,2]-A[:,0]); c=A.mean(1); return (q[:,0]*c[:,0]+q[:,1]*(c[:,1]-70)<0)&(c[:,1]>84)&(c[:,2]<-60)&(c[:,2]>-128)
    X0=np.zeros((n,3)); X0[Q]=P
    if say: print('faces at the nape seen from behind: before',int(turned(X0).sum()),'now',int(turned(X).sum()))
    if say: print('neck seam shut: points of the neck tucked under',len(d1),'by mm, most',d1.max().round(1) if len(d1) else 0,'| of the head laid on',len(d2),d2.max().round(1) if len(d2) else 0)
    return X[Q]
