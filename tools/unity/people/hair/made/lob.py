"""lob.py: hair to the shoulders that hangs as a shell round a whole neck (LOB=1; own_P11, P31, P74, P15, P58: two surfaces from z -95 down, 4 to 9 cm apart). Where a neck lies inside it the shell is left out; between the skull
and the neck it is folded onto the line that joins them; its front ends beside the throat, dark and with skin inside them, go too.
lift(P, T, H, cen, lum, inside, f, keep): the faces to leave out, the points folded, and where to. f = how far the skull stands out in a direction, keep = points of her own skin that stay."""
import numpy as np, skull as K
AX=70.
ang=lambda X:np.degrees(np.arctan2(np.abs(X[...,0]),X[...,1]-AX)); rad=lambda X:np.hypot(X[...,0],X[...,1]-AX)
def covers(P,T,H,cen,ci):      # which of these faces have another face of the head 4 to 60 mm inside them (seen level, toward the axis; beside the ears straight in)
    F=np.where(H)[0]; A=P[T[F][:,0]]; e1=P[T[F][:,1]]-A; e2=P[T[F][:,2]]-A; out=np.zeros(len(ci),bool)
    for n,i in enumerate(ci):
        O=cen[i]; D=np.array([-O[0],0 if O[2]>-58 else AX-O[1],0.]); D/=np.linalg.norm(D); p=np.cross(D,e2); det=(e1*p).sum(1); ok=np.abs(det)>1e-9; inv=np.where(ok,1/np.where(ok,det,1),0); t0=O-A; u=(t0*p).sum(1)*inv; q=np.cross(t0,e1); v=(q@D)*inv; t=(e2*q).sum(1)*inv; hit=ok&(u>=0)&(v>=0)&(u+v<=1)&(t>4)&(t<60)
        if hit.any(): Y=O+D*t[hit][:,None]; out[n]=((Y[:,0]*O[0]>0)&(np.abs(Y[:,0])>25)).any() if O[2]>-58 else (rad(Y)>25).any()
    return out
def lift(P,T,H,cen,lum,inside,f,keep):
    ab=np.arange(0,121,10.); hs=K.sample(P,T[H],400000); hs=hs[(hs[:,2]<-96)&(hs[:,2]>-128)&(rad(hs)>25)]
    Rn=np.array([np.percentile(rad(hs[np.abs(ang(hs)-a_)<6]),3) for a_ in ab]); Rn=np.convolve(np.pad(Rn,1,'edge'),[.25,.5,.25],'valid'); neck=lambda X:np.interp(ang(X),ab,Rn)
    def head(X,z=-44.):      # how far out the skull stands at that height, in the direction of X
        a_=np.arctan2(X[:,0],X[:,1]-AX); lo_,hi_=np.full(len(X),20.),np.full(len(X),130.)
        for _ in range(24): md=(lo_+hi_)/2; Y=np.c_[np.sin(a_)*md,AX+np.cos(a_)*md,np.full(len(X),z)]-K.C; n_=np.linalg.norm(Y,axis=1); in_=n_<f(Y/n_[:,None]); lo_=np.where(in_,md,lo_); hi_=np.where(in_,hi_,md)
        return lo_
    shell=H&(ang(cen)<112)&(cen[:,2]<-88)&(rad(cen)>neck(cen)+11+np.clip((-128-cen[:,2])*.45,0,30))
    side=np.where(shell&(ang(cen)>82))[0]; shell[side[~covers(P,T,H,cen,side)]]=False      # beside the neck the line above cuts into her own skin (two small holes on own_P15): there a face goes only when another lies inside it
    cand=H&~shell&~inside&(((lum<.24)&(ang(cen)>66)&(ang(cen)<172)&(cen[:,2]<-58)&(cen[:,2]>-136)&(np.abs(cen[:,0])>28))|((np.abs(cen[:,0])>56)&(cen[:,1]>36)&(cen[:,1]<132)&(cen[:,2]>-64)&(cen[:,2]<22))); ci=np.where(cand)[0]; ends=np.zeros(len(T),bool); ends[ci[covers(P,T,H&~shell,cen,ci)]]=True; shell=shell|ends
    from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components
    pl=np.unique(P.round(2),axis=0,return_inverse=True)[1].ravel(); part=lambda m:connected_components(coo_matrix((np.ones(2*m.sum()),(np.r_[pl[T[m][:,0]],pl[T[m][:,1]]],np.r_[pl[T[m][:,1]],pl[T[m][:,2]]])),(pl.max()+1,)*2),directed=False)[1]
    was,now=part(H),part(H&~shell); f0=pl[T[:,0]]; nb=np.bincount(was[f0[H]],minlength=was.max()+1); nn=np.bincount(now[f0[H&~shell]],minlength=now.max()+1); crumb=H&~shell&(nn[now[f0]]<60)&(nb[was[f0]]>2000); shell=shell|crumb      # what the cut leaves hanging loose goes with it
    fv=np.setdiff1d(np.unique(T[H&~shell&(ang(cen)<112)&(cen[:,2]<-40)&(cen[:,2]>-104)]),keep); X=P[fv]; s_=np.clip((-44-X[:,2])/46,0,1); s_=s_*s_*(3-2*s_); to=head(X)*(1-s_)+(neck(X)+1.2)*s_; out=(rad(X)>to+1)&(X[:,2]<-44); X=X[out]; to=to[out]; k_=(to/rad(X))[:,None]
    # where the old hair covers the ears there are none: behind the cheek only the hair's own surface, up to 4 cm out. It is laid on the skull, and the new hair has to cover the place
    ev=np.setdiff1d(np.unique(T[H&~shell&(np.abs(cen[:,0])>50)&(cen[:,1]>60)&(cen[:,2]>-50)&(cen[:,2]<30)]),keep); d=P[ev]-K.C; r=np.linalg.norm(d,axis=1); d/=r[:,None]; to2=f(d)+2.; on=(r>to2+1)&(P[ev][:,2]>=-44)
    print('lob: crumbs',int(crumb.sum()),'faces left out',int(shell.sum()),'of them beside the throat and over the ears',int(ends.sum()),'| points folded onto the neck',int(out.sum()),'and over the ears onto the skull',int(on.sum()),'| neck from the axis, behind to the side',Rn[[0,3,6,9]].round().tolist())
    return shell,np.r_[fv[out],ev[on]],np.r_[np.c_[X[:,:1]*k_,AX+(X[:,1:2]-AX)*k_,np.maximum(X[:,2:],-97)],K.C+d[on]*to2[on][:,None]]
