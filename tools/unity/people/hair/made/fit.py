"""cap1.py: one smooth skull through her own skin, and her own hairline seen from the tie (sheet coordinates)"""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); WORK=os.environ['HAIR_WORK']+'/'; HAIR=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+'/'
import sys,numpy as np
import skull as K
from scipy.spatial import cKDTree
z=np.load(WORK+'pressed.npz'); P,T,UV,mi,hair,drop=z['P'],z['T'],z['UV'],z['mi'],z['hair'],z['drop']; H=(mi==z['k'])&~drop; c=P[T].mean(1)
b=np.load(HAIR+'skull.npz'); Q=K.bald(b); gl=-P[np.unique(T[H&~hair])]; gl=-min(p[1] for p in P[np.unique(T[H&~hair])] if abs(p[0])<5 and 12<p[2]<30)
y0=Q[(np.abs(Q[:,0])<6)&(Q[:,2]>12)&(Q[:,2]<30)][:,1].min();   # brow to brow, not nose to brow
y1=np.percentile(Q[Q[:,2]>0][:,1],99.7); BR_,LN_,TOP_=z['dims'] if 'dims' in z else (150,190,112); Q=Q*[BR_/168,1,TOP_/117]; Q[:,1]=-gl+(Q[:,1]-y0)*LN_/(y1-y0)
own=c[H&~hair&(((c[:,2]>8)&(c[:,1]<48)&(np.abs(c[:,0])<66)&(c[:,1]>-30))|((c[:,1]>108)&(c[:,2]<-45)&(c[:,2]>-95)))]; own=own[(own[:,2]>28)|(np.abs(own[:,0])>50)|(own[:,2]<-40)]
own=z['own'] if 'own' in z else own; own=np.r_[own,own*[-1,1,1]]; far=cKDTree(own).query(Q)[0]>38; A=np.r_[Q[far],np.repeat(own,max(1,int(1.5*far.sum()/len(own))),0)]; f=K.fit(A,12,1.2e-3)
if 'nape' in z:      # below the back of the skull the surface is the neck, as close.py laid it: a skull drawn on down there runs in under it, and the neck's skin stands out through the hair
    _t=T[(H|z['neck'])&(c[:,1]>84)&(c[:,2]<-40)&(c[:,2]>-128)]; _s=K.sample(P,_t,40000)-K.C; _r=np.linalg.norm(_s,axis=1); _n=cKDTree(_s/_r[:,None]); skull_=f
    def f(u_):
        u_=np.asarray(u_,float); r_=np.asarray(skull_(u_),float); p_=K.C+u_*r_[:,None]; w_=np.clip((-46-p_[:,2])/22,0,1)*np.clip((p_[:,1]-88)/16,0,1); m_=w_>0
        if m_.any(): r_=r_.copy(); R_=_r[_n.query(u_[m_],k=240)[1]]; lo_=np.percentile(R_,4,axis=1)[:,None]; R_=np.where(R_<lo_+18,R_,np.nan); R_=np.where(np.isnan(R_[:,:24]).all(1)[:,None],R_,np.where(np.arange(240)<24,R_,np.nan)); r_[m_]+=w_[m_]*np.maximum(np.nanpercentile(R_,92,axis=1)+.8-r_[m_],0)     # the outer one of the two skins that lie over each other there; not the neck's far lower part, which one line from the middle of the skull meets as well where a neck slopes backward (own_P47's nape was drawn 5 cm down)
        return r_
d=(own-K.C); r=np.linalg.norm(d,axis=1); print('her skin off the skull mm: median, 95th',np.percentile(np.abs(r-f(d/r[:,None])),[50,95]).round(1))
u=np.random.default_rng(0).normal(size=(20000,3)); u/=np.linalg.norm(u,axis=1,keepdims=True); q=K.C+u*f(u)[:,None]; m=q[:,2]>0; print('skull breadth',np.ptp(q[m][:,0]).round(),'length',np.ptp(q[m][:,1]).round(),'top',q[:,2].max().round())
s=q[np.abs(q[:,0])<4]; o=np.argsort(-s[:,2]); fr=s[(s[:,1]<60)&(s[:,2]>20)]; fr=fr[np.argsort(fr[:,2])]; print('midline front (y,z)',[(int(a),int(b_)) for a,b_ in fr[::max(1,len(fr)//12)][:,1:]])
# the sheet: angle from the tie and way round it
TIE=np.array([float(x) for x in os.environ.get('POLE','0,143,92').split(',')]); D0=(TIE-K.C)/np.linalg.norm(TIE-K.C); E1=np.array([1.,0,0]); E2=np.cross(D0,E1)
def pol(p): v=p-K.C; v=v/np.linalg.norm(v,axis=1,keepdims=True); return np.arccos(np.clip(v@D0,-1,1)),np.arctan2(v@E2,v@E1)
def ray(a,t): return (np.cos(a)[...,None]*D0+np.sin(a)[...,None]*(np.cos(t)[...,None]*E1+np.sin(t)[...,None]*E2))
if __name__=='__main__':
    a,t=pol(c[H&hair&(c[:,0]>-2)]); tt=np.arccos(np.clip(np.cos(t),-1,1))*np.sign(t); B=np.arange(-90,91,6); print('edge by way round (deg): angle, place on the skull')
    for b0 in B:
        w=np.abs(np.degrees(tt)-b0)<4
        if w.sum()>3: e=np.percentile(a[w],98); p=K.C+ray(np.array([e]),np.radians([float(b0)]))*f(ray(np.array([e]),np.radians([float(b0)])))[:,None]; print(b0,np.degrees(e).round(),p[0].round())
