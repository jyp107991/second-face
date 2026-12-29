"""A smooth scalp for a head whose hairdo is moulded into it: which faces are the hairdo, and the skull under it as a radius over every
direction, fitted to the person's own forehead, temples and nape and to a bald Rocketbox head between them."""
import numpy as np
from PIL import Image
C=np.array([0.,88.,18.])                       # the skull's middle in the eyes' frame (mm; x left, y back, z up)
DEG=7
LENGTH=184.
def sh(d):
    x,y,z=d.T; th=np.arccos(np.clip(z,-1,1)); ph=np.arctan2(y,x)
    try:
        from scipy.special import sph_harm_y as Y; f=lambda m,l:Y(l,m,th,ph)
    except ImportError:
        from scipy.special import sph_harm as Y; f=lambda m,l:Y(m,l,ph,th)
    c=[]; deg=[]
    for l in range(DEG+1):
        for m in range(-l,l+1):
            v=f(abs(m),l); c.append(v.real if m>=0 else v.imag); deg.append(l)
    return np.stack(c,1),np.array(deg)
def polar(P): v=P-C; r=np.linalg.norm(v,axis=1); return v/r[:,None],r
def shell_faces(h,tex,dark=.16):
    """faces of the head painted as hair and standing over the scalp: dark in the photograph, joined to the crown"""
    P,T,UV,mi=h['P'],h['T'],h['UV'],h['mi']; hm=[i for i,m in enumerate(h['mats']) if str(m).endswith('_head')][0]
    im=np.asarray(Image.open(tex).convert('RGB').resize((1024,1024)),float)/255
    w=np.array([[1/3]*3,[.7,.15,.15],[.15,.7,.15],[.15,.15,.7]]); q=np.einsum('kj,fjc->fkc',w,UV); q=q%1
    lum=(im[((1-q[...,1])*1023).astype(int),(q[...,0]*1023).astype(int)]@[.2126,.7152,.0722])
    cen=P[T].mean(1); H=mi==hm
    cand=H&(lum.mean(1)<dark)&((cen[:,2]>45)|(cen[:,1]>45))&(cen[:,2]>-130)
    # joined through shared places (the mesh is split at its uv seams)
    key={}; idx=np.empty(len(P),int)
    for i,p in enumerate(np.round(P,1)): idx[i]=key.setdefault(tuple(p),len(key))
    from collections import defaultdict
    at=defaultdict(list)
    for f in np.where(cand)[0]:
        for v in idx[T[f]]: at[v].append(f)
    top=np.where(cand)[0][np.argmax(cen[cand][:,2])]; seen={top}; st=[top]
    while st:
        f=st.pop()
        for v in idx[T[f]]:
            for g in at[v]:
                if g not in seen: seen.add(g); st.append(g)
    out=np.zeros(len(T),bool); out[list(seen)]=True; return out,hm,lum.mean(1)
def ear(P,V):
    s=[]
    for sx in (1,-1):
        q=P[V]; q=q[(q[:,0]*sx>60)&(q[:,1]>55)&(q[:,1]<115)&(q[:,2]>-60)&(q[:,2]<35)]
        s.append(q[np.argsort(-q[:,0]*sx)[:25]].mean(0) if len(q)>25 else np.array([sx*72.,88,-15]))
    return s
def skull(h,bald,shell,hm):
    P=h['P']; T=h['T']; own=np.unique(T[(h['mi']==hm)&~shell]); E=ear(P,own)
    far=lambda Q,EE,r:np.all([np.linalg.norm(Q-e,axis=1)>r for e in EE],0)
    q=P[own]; top=(q[:,2]>22)&(q[:,1]<75); nape=(q[:,1]>95)&(q[:,2]>-110)&(q[:,2]<-20)
    A=q[(top|nape)&far(q,E,34)]
    bm=[i for i,m in enumerate(bald['mats']) if str(m).endswith('_head')][0]; bV=np.unique(bald['T'][bald['mi']==bm]); Q=bald['P'][bV]; EB=ear(bald['P'],bV)
    Q=Q[((Q[:,2]>22)|((Q[:,1]>95)&(Q[:,2]>-110)))&far(Q,EB,34)]
    # the bald skull sized to her: one scale a side-to-side, front-to-back and up, about the eyes, by her own skin's places
    from scipy.optimize import least_squares
    from scipy.spatial import cKDTree
    eb=np.abs(np.array(EB))[:,0].mean(); eo=np.abs(np.array(E))[:,0].mean()
    F=A[A[:,2]>22]
    def res(p):
        s=np.array([p[0],p[1],p[2]]); t=np.array([0,p[3],p[4]]); d,_=cKDTree(Q*s+t).query(F); return np.r_[d,900*(s-s.mean()),200*(s-eo/eb),1.0*t]
    p=least_squares(res,[eo/eb]*3+[0,0]).x; Q2=Q*p[:3]+[0,p[3],p[4]]
    # Rocketbox's bald head is flat behind for her size: the back of the skull at a real length (ANSUR II: women 187 mm, men 199, from the brow)
    y0=40.; back=Q2[:,1].max(); aim=LENGTH+P[own][(np.abs(P[own][:,0])<8)&(P[own][:,2]>15)&(P[own][:,2]<30),1].min(); k=(aim-y0)/(back-y0); Q2=Q2.copy(); m=Q2[:,1]>y0; Q2[m,1]=y0+(Q2[m,1]-y0)*k
    mir=lambda X:np.r_[X,X*[-1,1,1]]
    dA,rA=polar(A); dM,rM=polar(mir(A)); dB,rB=polar(mir(Q2))
    d,_=cKDTree(dM).query(dB); wB=np.clip((d-.05)/.2,0,1)*.6+.02
    D=np.r_[dM,dB]; r=np.r_[rM,rB]; w=np.r_[np.full(len(dM),1.),wB]
    M,deg=sh(D); Wm=np.sqrt(w)[:,None]; reg=np.diag(.02*(deg*(deg+1.)))
    co=np.linalg.lstsq(np.r_[M*Wm,reg],np.r_[r*Wm[:,0],np.zeros(len(deg))],rcond=None)[0]
    # what is left between that even skull and her own skin, carried smoothly over the places round it (about 8 mm)
    q=P[own]; q=q[(q[:,2]>-115)&far(q,E,24)&((q[:,2]>18)|(q[:,1]>60))]; dq,rq=polar(q); e=rq-sh(dq)[0]@co; ok=np.abs(e)<14
    print('skull scale',p.round(3),'back x',round(k,3),'left to her skin mm: mean',np.abs(e[ok]).mean().round(2),'p95',np.percentile(np.abs(e[ok]),95).round(2),'left out',(~ok).sum())
    return dict(co=co,dq=dq[ok],e=e[ok]),E,A,Q2
def radius(K,d,sig=.085):
    b=sh(d)[0]@K['co']; g=np.exp(-((1-d@K['dq'].T)*2)/(2*sig**2)); return b+(g@K['e'])/(g.sum(1)+.35)
if __name__=='__main__':
    import sys
    h=np.load('W5/head.npz'); b=np.load('skull.npz'); sf,hm,l=shell_faces(h,sys.argv[1]); print('hairdo faces',sf.sum(),'of',(h['mi']==hm).sum())
    c=h['P'][h['T'][sf]].mean(1); print('span',c.min(0).round(),c.max(0).round())
    co,E,A,Q=skull(h,b,sf,hm); print('ears',np.round(E,1).tolist())
    for n,d in (('front',[0,-1,.35]),('top',[0,0,1]),('back',[0,1,0]),('left',[1,0,.35]),('right',[-1,0,.35]),('nape',[0,.8,-.6])):
        d=np.array([d],float); d/=np.linalg.norm(d); p=C+d*radius(co,d)[:,None]; print(n,p.round(1)[0].tolist())
