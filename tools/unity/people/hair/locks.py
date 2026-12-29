"""locks.py: straight, wavy and curly hair for style.py. Flat locks in place of round braids: eight of them drawn hair by hair, root at the top and tips let out at the
foot; the ribbons that carry them; the scalp under them combed the same way in the hair's own colour; and which way hair lies from a parting, from the crown or drawn back."""
import numpy as np, cv2
N=2048; X0,X1=1288,2040; NC=3; NR=2; CW=(X1-X0)//4; RH=N//NR
def noise1(n,s,seed):
    a=np.random.default_rng(seed).standard_normal(n*3); k=np.exp(-.5*(np.arange(-int(4*s),int(4*s)+1)/s)**2); a=np.convolve(a,k,'same')[n:2*n]; return (a-a.mean())/a.std()
def lock(W,H,base,lit,tips,seed,curl=0.,ss=3,n=620,fine=False):
    """one lock: its hairs one over another, the deep ones dark; close at the root, let out at the tips"""
    r=np.random.default_rng(seed); w,h=W*ss,H*ss; im=np.zeros((h,w,3),np.float32)+np.array(base)*.55; al=np.zeros((h,w),np.float32); base,lit,tips=[np.array(c,float) for c in(base,lit,tips)]
    m=40; t=np.linspace(0,1,m); band=noise1(256,5,seed+50); tone=r.uniform(.90,1.10); clump=np.sort(r.uniform(.08,.92,9)); wv=noise1(m,7,seed+9)*.012
    for d in np.sort(r.uniform(0,1,n)):
        u=r.beta(1.15,1.15); u=.04+.92*u; c=clump[np.argmin(np.abs(clump-u))]; e=1-abs(2*u-1); end=(r.uniform(.45,1.0)*(.45+.55*min(1,e*1.6)) if fine else r.uniform(.72,1.0)*(.80+.20*min(1,e*3))); pull=r.uniform(.10,.70)
        x=u+(c-u)*pull*t**2.2+wv+noise1(m,8,int(r.integers(1<<30)))*.008*t+curl*.05*np.sin(2*np.pi*(t*5+.13*seed)+u*2.); y0=r.uniform(0,1)**2*.055; y=y0+t*(end-y0)
        L=(.34+.50*d**1.3)*(1+.13*band[int(u*255)])*r.uniform(.74,1.26)*tone; col=base*(.55+.75*L)+(lit-base)*np.clip(L-.22,0,1)*.95; p=np.stack([x*w,y*h],1)
        for j in range(m-1):
            g=t[j]; cc=(col*(1-g**2*.55)+(col*.35+tips*L*.95)*g**2*.55)*(1. if fine else .80+.20*min(1,g*5)); wd=max(1,int(round((1.25-.55*g)*ss*.75))); a0,a1=tuple(int(v) for v in p[j]),tuple(int(v) for v in p[j+1]); cv2.line(im,a0,a1,tuple(float(v) for v in cc),wd,cv2.LINE_AA); cv2.line(al,a0,a1,1.,wd,cv2.LINE_AA)
    al=np.maximum(al,np.clip(1.25-np.linspace(0,1,h)[:,None]/(.22 if fine else .55),0,1).astype(np.float32)*(np.abs(np.linspace(-1,1,w))[None]<.72)*(np.linspace(0,1,h)[:,None]>.06)); return np.clip(cv2.resize(im,(W,H),interpolation=cv2.INTER_AREA),0,255),cv2.resize(al,(W,H),interpolation=cv2.INTER_AREA)
def sheet(A,st):
    base,lit=st.get('base',(38,26,19)),st.get('lit',(120,86,60)); tips=st.get('tips',lit)
    for i in range(NC*NR):
        g=st.get('grey',0.); q=np.random.default_rng(91+i).random()<g if g else False; k=np.array([128,124,118.]) if q else None; c,a=lock(CW-8,RH-8,base if k is None else k*.62,lit if k is None else k*1.35,tips if k is None else k*1.35,31+i,st.get('curl',0.),fine=st.get('fine',False),n=420 if st.get('fine') else 620); x=X0+(i%NC)*CW+4; y=(i//NC)*RH+4; A[y-4:y+RH-4,x-4:x+CW-4,:3]=np.array(base)*.8; A[y:y+RH-8,x:x+CW-8,:3]=c; A[y:y+RH-8,x:x+CW-8,3]=a*255
def ribbons(L,w,out,taper=None,seed=0,camber=.16,wave=0.,wl=80.,st={}):
    """L: locks x points x 3: a strip three points across that lies flat to what is under it"""
    if st.get('fine'): return fine(L,w,out,seed)
    n,m,_=L.shape; g=np.random.default_rng(seed); w=np.broadcast_to(np.asarray(w,float),(n,)); T=np.gradient(L,axis=1); T/=np.maximum(np.linalg.norm(T,axis=2,keepdims=True),1e-6); O=out-(out*T).sum(2,keepdims=True)*T; O/=np.maximum(np.linalg.norm(O,axis=2,keepdims=True),1e-6); B=np.cross(T,O)
    ln=np.c_[np.zeros(n),np.cumsum(np.linalg.norm(np.diff(L,axis=1),axis=2),1)]
    if wave:
        ph=(L[:,0]@np.array([.021,.033,.017]))*2.2+g.normal(0,st.get('stray',.5),n); am=wave*np.clip((ln-25)/70,0,1); s=2*np.pi*ln/wl+ph[:,None]; L=L+B*(am*np.sin(s))[:,:,None]+O*(am*.45*(1+np.cos(s)))[:,:,None]
    tp=np.interp(np.linspace(0,1,m),[0,.12,.5,1],[.72,1.,1.,.9]) if taper is None else taper; W=w[:,None]*tp[None]; k=np.array([-1.,0,1.]); P=L[:,:,None]+B[:,:,None]*(k[None,None,:,None]*W[:,:,None,None]/2)-O[:,:,None]*(np.abs(k)[None,None,:,None]*W[:,:,None,None]*camber)
    NN=O[:,:,None]+B[:,:,None]*k[None,None,:,None]*st.get('splay',.55); NN/=np.linalg.norm(NN,axis=-1,keepdims=True); i=g.integers(0,NC*NR,n); fl=g.random(n)<.5; x0=X0+(i%NC)*CW+6; dx=CW-12; y0=(i//NC)*RH+6; dy=RH-14; u=np.where(fl[:,None],1-(k+1)/2,(k+1)/2)*dx+x0[:,None]; v=ln/ln[:,-1:]; vv=1-(y0[:,None]+v*dy)/N
    U=np.stack([np.broadcast_to(u[:,None]/N,(n,m,3)),np.broadcast_to(vv[:,:,None],(n,m,3))],-1); q=np.arange(n*m*3).reshape(n,m,3); F=[]
    for c in(0,1): a,b,a2,b2=q[:,:-1,c].ravel(),q[:,:-1,c+1].ravel(),q[:,1:,c].ravel(),q[:,1:,c+1].ravel(); F+=[np.stack([a,b2,b],1),np.stack([a,a2,b2],1)]
    F=np.concatenate(F); Q=P.reshape(-1,3); M=NN.reshape(-1,3); fn=np.cross(Q[F[:,1]]-Q[F[:,0]],Q[F[:,2]]-Q[F[:,0]]); F=F if np.median((fn*M[F].mean(1)).sum(1))>0 else F[:,::-1]
    return Q,F,U.reshape(-1,2),M
def fine(L,w,out,seed):
    """short hair: narrow flat strips, lit by the round of the head and hardly by their own, so that they read as one head of hair"""
    n,m,_=L.shape; g=np.random.default_rng(seed); w=np.broadcast_to(np.asarray(w,float),(n,))*g.uniform(.75,1.25,n); T=np.gradient(L,axis=1); T/=np.maximum(np.linalg.norm(T,axis=2,keepdims=True),1e-6); O=out/np.maximum(np.linalg.norm(out,axis=2,keepdims=True),1e-6); B=np.cross(T,O); B/=np.maximum(np.linalg.norm(B,axis=2,keepdims=True),1e-6); B=B+O*g.normal(0,.28,n)[:,None,None]
    W=w[:,None]*np.interp(np.linspace(0,1,m),[0,.3,1],[.8,1.,.85])[None]; k=np.array([-1.,1.]); P=L[:,:,None]+B[:,:,None]*(k[None,None,:,None]*W[:,:,None,None]/2); NN=np.repeat((O+B*g.normal(0,.10,n)[:,None,None]+T*g.normal(.06,.08,n)[:,None,None])[:,:,None],2,2)+B[:,:,None]*k[None,None,:,None]*.10; NN/=np.linalg.norm(NN,axis=-1,keepdims=True)
    i=g.integers(0,NC*NR,n); fl=g.random(n)<.5; a=g.uniform(0,.45,n); x0=X0+(i%NC)*CW+6+a*(CW-12); dx=(CW-12)*.55; y0=(i//NC)*RH+6; dy=RH-14; u=np.where(fl[:,None],1-(k+1)/2,(k+1)/2)*dx+x0[:,None]; v=np.linspace(0,1,m); vv=1-(y0[:,None]+v[None]*dy)/N
    U=np.stack([np.broadcast_to(u[:,None]/N,(n,m,2)),np.broadcast_to(vv[:,:,None],(n,m,2))],-1); q=np.arange(n*m*2).reshape(n,m,2); a_,b,a2,b2=q[:,:-1,0].ravel(),q[:,:-1,1].ravel(),q[:,1:,0].ravel(),q[:,1:,1].ravel(); F=np.concatenate([np.stack([a_,b2,b],1),np.stack([a_,a2,b2],1)])
    Q=P.reshape(-1,3); M=NN.reshape(-1,3); fn=np.cross(Q[F[:,1]]-Q[F[:,0]],Q[F[:,2]]-Q[F[:,0]]); F=F if np.median((fn*M[F].mean(1)).sum(1))>0 else F[:,::-1]
    return Q,F,U.reshape(-1,2),M
def lie(x,d,side,st):
    """which way the hair lies at a place of the scalp (not yet made to follow its surface)"""
    f=st.get('flow','part')
    if f=='crown':      # short hair: out from the whorl, and on the brow to one side, never down over the eyes
        w=np.array(st.get('whorl',[.18,.62,.76]),float); w/=np.linalg.norm(w); g=d-w; g=g/np.maximum(np.linalg.norm(g,axis=1,keepdims=True),1e-6); k=(np.clip((45-x[:,1])/45,0,1)*np.clip((x[:,2]-28)/30,0,1))[:,None]; g=g*(1-k*.75)+np.array([st.get('swept',1.),.25,-.10])[None]*k; q=(np.clip((np.abs(x[:,0])-38)/14,0,1)*np.clip((62-x[:,1])/25,0,1)*np.clip((62-x[:,2])/22,0,1))[:,None]; return g*(1-q)+np.array([0,.85,-.75])[None]*q
    if f=='back':       # drawn back off the brow and down behind
        up=np.clip(d[:,2],0,1)[:,None]; bk=np.clip((x[:,1]-95)/50,0,1)[:,None]; return np.array([0,1.,.0])[None]*(1-bk)+np.array([0,.1,-1.])[None]*bk+np.array([0,0,-.35])[None]*(1-up)
def flow(H,st):
    """the scalp's colour under the locks: the same hair, combed the way it lies"""
    base,lit=np.array(st.get('base',(38,26,19)),float),np.array(st.get('lit',(120,86,60)),float); a=noise1(4096,2.2,5)*.6+noise1(4096,9,6)*.5; b=noise1(4096,1.1,7); tie=st.get('tie') if st['kind']=='tied' else None; f=st.get('flow','part')
    def way(P,D):
        if tie is not None or f=='crown':
            w=np.array(tie if tie is not None else st.get('whorl',[.18,.62,.76]),float); w/=np.linalg.norm(w); u=np.cross(w,[1.,0,.01]); u/=np.linalg.norm(u); v=np.cross(w,u); q=np.arctan2(D@v,D@u)*340; r=np.arccos(np.clip(D@w,-1,1))*12
        elif f=='back': q=np.arctan2(D[...,0],D[...,2]+.35)*420; r=D[...,1]*14
        else:
            bk=np.clip((P[...,1]-85)/60,0,1); q=np.arctan2(D[...,2],D[...,1])*430*(1-bk)+np.arctan2(D[...,0],D[...,1])*430*bk; r=P[...,0]*.05
        return (q+2.5*np.sin(r)+2000).astype(int)%4096
    c=noise1(4096,1.4,17)*.8+noise1(4096,5,19)*.6
    def at(P,D):
        i=way(P,D); L=np.clip(.50+.07*a[i]+.12*b[i],0.02,1.1)[...,None]; return base*(.55+.75*L)+(lit-base)*np.clip(L-.22,0,1)*.95
    at.hair=lambda P,D:c[way(P,D)]
    return at
