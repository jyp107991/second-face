"""cap2.py <seed> <out prefix>: the cap of hair pulled to the tie: its surface, its sheet of strands (flat, mm), and the old hair laid under it"""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); WORK=os.environ['HAIR_WORK']+'/'; HAIR=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+'/'
import sys,numpy as np
from fit import *; import groom
from scipy.ndimage import gaussian_filter1d
rng=np.random.default_rng(int(sys.argv[1])); MM=95.; AM=np.radians(float(sys.argv[3]) if len(sys.argv)>3 else 138)                    # sheet: AM out to its rim
a,t=pol(c[H&hair&(c[:,0]>-2)]); tt=np.arccos(np.clip(np.cos(t),-1,1))*np.sign(t); g=np.radians(np.arange(-90,91,3)); e=np.array([np.percentile(a[np.abs(tt-x)<.07],97) if (np.abs(tt-x)<.07).sum()>3 else np.nan for x in g])
e=np.interp(g,g[~np.isnan(e)],e[~np.isnan(e)]); ear=np.exp(-(np.degrees(g)/13)**4); e=np.minimum(e,np.radians(106)*ear+9*(1-ear)); e=gaussian_filter1d(e,1.1,mode='nearest'); dg=np.degrees(g); e=e+(4.2*np.exp(-((dg+90)/44)**4)+1.5*np.exp(-((dg+42)/14)**2))/MM
np.savez(WORK+'edge.npz',g=g,e=e)
def edge(th): s=np.arcsin(np.sin(th)); return np.interp(s,g,e)+(1.1*np.sin(th*9+.7)+.8*np.sin(th*17+2)+.5*np.sin(th*31))/MM
def lift(al,th):
    d=(edge(th)-al)*MM; k=np.clip(d/34,0,1); k=k*k*(3-2*k); n=np.clip(1-al/np.radians(17),0,1); fr_=np.exp(-((np.degrees(np.arcsin(np.sin(th)))+90)/40)**4); return .45+4.3*k+6*n*n
# the surface
A,B=88,18; th=np.linspace(-np.pi,np.pi,A+1); fr=np.linspace(0,1,B)**.85; al=np.radians(3)+(edge(th)[None]+2.2/MM-np.radians(3))*fr[:,None]; TH=np.broadcast_to(th,al.shape); d=ray(al,TH); V=K.C+d*(f(d.reshape(-1,3)).reshape(al.shape)+lift(al,TH))[...,None]
uv=np.stack([.5+.5*al/AM*np.cos(TH),.5+.5*al/AM*np.sin(TH)],-1); i=np.arange((B-1)*(A+1)).reshape(B-1,A+1)[:,:A].ravel(); F=np.r_[np.c_[i,i+1,i+A+2],np.c_[i,i+A+2,i+A+1]]
n=np.cross(V.reshape(-1,3)[F[0,1]]-V.reshape(-1,3)[F[0,0]],V.reshape(-1,3)[F[0,2]]-V.reshape(-1,3)[F[0,0]]); F=F if n@(V.reshape(-1,3)[F[0,0]]-K.C)>0 else F[:,::-1]
# the old hair goes under it
hv=np.unique(T[H]); ah,th_=pol(P[hv]); D=(edge(th_)-ah)*MM; p_=P[hv]; only=np.isin(hv,np.setdiff1d(np.unique(T[H&hair]),np.unique(T[H&~hair]))); ff=np.clip((46-p_[:,1])/26,0,1)*np.clip((p_[:,2]-12)/22,0,1); ff=ff*ff*(3-2*ff); face=(ff>0)&~(only&(D>-11)); ok=np.where(face,D>-16,only&(D>-11))     # all of the scalp and the last of the skin before it lie on the one skull
w=np.clip((D+16)/14,0,1); w=w*w*(3-2*w); w=np.where(face,w*ff,1.); dp=np.clip((D+1)/7,0,1); dh=p_-K.C; r=np.linalg.norm(dh,axis=1); dh/=r[:,None]; P=P.copy(); fr0=f(dh); rn=r+(np.minimum(fr0-1.2*dp,1e9)-r)*w; print('skin moved mm: 95th, most',np.percentile(np.abs(rn-r)[ok&(D<0)],[95,100]).round(1)); P[hv[ok]]=K.C+dh[ok]*rn[ok][:,None]
# strands: roots, then in to the tie
def roots(n,band=None):
    th=rng.uniform(-np.pi,np.pi,n*4); E=edge(th)*MM; R=E*np.sqrt(rng.uniform(0,1,len(th))) if band is None else E-band*rng.uniform(0,1,len(th)); k=(rng.uniform(0,1,len(th))<(np.clip((E+(1.5+1.6*np.exp(-((np.degrees(np.arcsin(np.sin(th)))+90)/50)**4))*rng.normal(size=len(th))-R)/(9+5*np.exp(-((np.degrees(np.arcsin(np.sin(th)))+90)/50)**4)),0,1)**1.3))&(R>14); return th[k][:n],R[k][:n]
t1,R1=roots(24000); t2,R2=roots(22000,17.); th0=np.r_[t1,t2]; R0=np.r_[R1,R2]; n=len(th0); m=44; s=np.linspace(0,1,m)[None]; L=np.minimum(R0-7,rng.uniform(70,170,n)); R=R0[:,None]-L[:,None]*s; x=L[:,None]*s
nc=340; ce=np.sort(np.linspace(-np.pi,np.pi,nc,endpoint=False)+rng.uniform(-.3,.3,nc)*6.283/nc); k=np.clip(np.searchsorted(ce,th0+rng.normal(0,.009,n)),0,nc-1); dt=(ce[k]-th0); pull=.42*np.clip(x/40,0,1)*rng.uniform(.2,1,(n,1))
ph=rng.uniform(0,6.28,nc)[k][:,None]; lam=(rng.uniform(13,26,nc)[k]*rng.uniform(.93,1.07,n))[:,None]; wave=(.42*np.sin(6.283*R/lam+ph+rng.normal(0,.5,(n,1)))+.16*np.sin(6.283*R/(lam*.37)+2*ph+rng.normal(0,.9,(n,1))))*np.clip(x/10,0,1); fz=groom.noise1(n,m,16,rng)
lat=wave+fz[...,0]*.42*np.clip(x/8,0,1)+rng.normal(0,.6,(n,1))*np.clip(x/12,0,1); thm=th0[:,None]+dt[:,None]*pull+lat/np.maximum(R,10)
z_=.15+.9*np.clip(x/25,0,1)*rng.uniform(.2,1,(n,1))+.7*np.cos(np.clip((thm-ce[k][:,None])*np.maximum(R,20)/2.4,-1.5,1.5))*np.clip(x/20,0,1)+fz[...,1]*.15
Pn=np.stack([R*np.cos(thm),R*np.sin(thm),z_],-1); thin=np.clip((edge(th0)*MM-R0)/9,.35,1); rad=.060*thin[:,None]*np.clip(.45+x/7,0,1)*np.ones((n,m))
# baby hair: a few fine short ones laid along the edge at the temples and corners
q=260; bt=rng.choice([-1,1],q)*0+np.where(rng.random(q)<.5,rng.uniform(np.radians(-72),np.radians(-20),q),rng.uniform(np.radians(-160),np.radians(-108),q)); br=edge(bt)*MM-rng.uniform(-2.5,4,q); sg=np.where(np.abs(bt)<np.pi/2,1,-1); xs=s*rng.uniform(7,17,(q,1)); cur=rng.uniform(.6,1.3,(q,1)); ang=1.1*xs/12*cur
bR=br[:,None]-xs*np.sin(.35+ang*.6)*.75; bT=bt[:,None]+sg[:,None]*xs*np.cos(.35+ang)*.55/np.maximum(bR,30); Bn=np.stack([bR*np.cos(bT),bR*np.sin(bT),.2+0*bR],-1); brd=.034*np.clip(1.15-s,.25,1)*np.ones((q,m))
o=sys.argv[2]; np.savez(o+'_sheet.npz',P=np.r_[Pn.reshape(-1,3),Bn.reshape(-1,3)].astype('f4'),N=np.full(n+q,m),R=np.r_[rad.ravel(),brd.ravel()].astype('f4'),half=AM*MM)
np.savez(o+'_cap.npz',V=V.reshape(-1,3),F=F,uv=uv.reshape(-1,2),P=P,T=T,UV=UV,H=H,hair=hair); print('strands',n,'cap faces',len(F),'whole breadth',np.ptp(V[...,0]).round(),'front edge z',V[-1,A//4,2].round(1))
