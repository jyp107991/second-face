"""block.py <head npz> <head texture> <out npz>: the moulded hairdo pressed to a skull of real size; zones only, no hair texture"""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); WORK=os.environ['HAIR_WORK']+'/'; HAIR=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+'/'
import sys,numpy as np
import skull as K
from PIL import Image
from scipy.spatial import cKDTree
h=np.load(sys.argv[1]); P,T,UV,mi=h['P'],h['T'],h['UV'],h['mi']; k=K.head_ids(h); im=np.asarray(Image.open(sys.argv[2]).convert('RGB').resize((1024,1024)),float)/255
w=np.array([[1/3]*3,[.6,.2,.2],[.2,.6,.2],[.2,.2,.6]]); q=np.einsum('kj,fjc->fkc',w,UV)%1; col=im[((1-q[...,1])*1023).astype(int),(q[...,0]*1023).astype(int)].mean(1); lum=col@[.2126,.7152,.0722]; cen=P[T].mean(1); H=mi==k
low=q[...,1].mean(1)<.40                                                              # (the lower part of the picture: mouth, eyes, tie, bun)
inside=(cen[:,1]<62)&(cen[:,2]<12)&(np.abs(cen[:,0])<64)
hair=H&~inside&(((lum<.17)&((cen[:,2]>20)|(cen[:,1]>70)))|(low&(cen[:,1]>95))|((lum<.2)&(np.abs(cen[:,0])>84)&(cen[:,1]>36)&(cen[:,2]>-2))|((lum<.13)&(np.abs(cen[:,0])>56)&(cen[:,2]>4)))&(cen[:,2]>-125)
mir=np.array([-1.,1,1]); left=H&~hair&~inside&(cen[:,0]>40); Lp=cen[left]*mir; dm=cKDTree(Lp).query(cen)[0]
hair|=H&~inside&(cen[:,0]<-50)&(cen[:,1]>25)&(cen[:,2]>-4)&(cen[:,2]<60)&(lum<.2)&(dm>3)
skin=H&~hair&~inside; sv=np.unique(T[skin]); hv=np.setdiff1d(np.unique(T[hair]),sv)
# a point sits in the mesh several times (picture seams): what is skin anywhere is skin
t=cKDTree(P[sv]); d,_=t.query(P[hv]); hv=hv[d>.05]
b=np.load(HAIR+'skull.npz'); Q=K.bald(b); BR,LN,TOP=[float(x) for x in (sys.argv[4].split(',') if len(sys.argv)>4 else (150,190,112))]
gl=-h['P'][sv][(np.abs(P[sv][:,0])<5)&(P[sv][:,2]>12)&(P[sv][:,2]<30),1].min(); s=np.array([BR/168,1,TOP/117]); y0=Q[(np.abs(Q[:,0])<6)&(Q[:,2]>12)&(Q[:,2]<30)][:,1].min(); y1=np.percentile(Q[Q[:,2]>0][:,1],99.7); Q=Q*s; Q[:,1]=-gl+(Q[:,1]-y0)*LN/(y1-y0)
f=K.fit(Q); u=(P-K.C); r=np.linalg.norm(u,axis=1); u=u/r[:,None]; base=f(u)
# her own skin near the hairline draws the skull to it, over 2 cm
S_=sv[((P[sv][:,2]>5)&(P[sv][:,1]<75)|(P[sv][:,1]>105)&(P[sv][:,2]>-90))&(P[sv][:,0]>-48)]; Sm=S_[P[S_][:,0]>48]; ref=np.r_[P[S_],P[Sm]*mir]; e=np.clip(np.r_[r[S_]-base[S_],r[Sm]-base[Sm]],-9,9); tr=cKDTree(ref); X=K.C+u[hv]*base[hv][:,None]
for _ in range(3): d,i=tr.query(X,k=12); g=np.exp(-(d/12)**2)+1e-6; own=(g*e[i]).sum(1)/g.sum(1)*np.exp(-(d[:,0]/22)**2); X=K.C+u[hv]*(base[hv]+own)[:,None]
d,i=tr.query(X,k=12); 
lift=.6+4.9*np.clip(d[:,0]/30,0,1)                                                    # pulled-back hair: 2.5 mm at its edge, 5.5 over the crown
new=P.copy(); new[hv]=K.C+u[hv]*(base[hv]+own+lift)[:,None]; m=hv[(P[hv][:,2]<-60)]     # below the skull: onto the nape
# her right ear, temple and sideburn come from the clean left side, mirrored; the skin round them is drawn to meet the patch
UV=UV.copy(); mi=mi.copy()
def box(c,s,g): x0=50-13*np.clip((c[:,2]-26)/18,0,1); return H&(c[:,0]*s>x0-g)&(c[:,1]>38-70*np.clip((c[:,2]-6)/16,0,1)-g)&(c[:,1]<114+g)&(c[:,2]>-44-g)&(c[:,2]<92+g)
cn=new[T].mean(1); g_=box(cn,-1,-2); dv=K.sample(new,T[g_],60000); LF=np.where(H&(cn[:,0]>4)&((cKDTree(dv).query(cn*mir)[0]<np.where(cn[:,2]>24,38,13))|(cKDTree(dv).query(new[T].reshape(-1,3)*mir)[0].reshape(-1,3).min(1)<7))&~(inside&(np.abs(cn[:,0])<50)))[0]; Q2=K.sample(new,T[H&(cn[:,0]>20)],200000)*mir; R=np.unique(T[H]); R=R[new[R][:,0]<-22]; X=new[R]
o=np.maximum.reduce([X[:,0]+50-13*np.clip((X[:,2]-26)/18,0,1),38-70*np.clip((X[:,2]-6)/16,0,1)-X[:,1],X[:,1]-114,-44-X[:,2],X[:,2]-92]); d2,i2=cKDTree(Q2).query(X); w2=(np.clip(2-o/14,0,1)*(d2<20))[:,None]; new[R]=X*(1-w2)+Q2[i2]*w2
gone=box(cn,-1,-2); vs=np.unique(T[LF]); mp=np.full(len(P),-1); mp[vs]=np.arange(len(vs))+len(new); Pm=new[vs]*mir; q_=new[vs]; oo=cKDTree(dv).query(Pm)[0]; v_=Pm-K.C; v_/=np.linalg.norm(v_,axis=1,keepdims=True); Pm=Pm-v_*(.12*np.clip((oo-1)/3,0,1)+.45*np.clip((oo-6)/8,0,1))[:,None];   # its rim lies a hair under the skin round it
new=np.r_[new,Pm]; P=np.r_[P,Pm]; T=np.r_[T,mp[T[LF]][:,::-1]]; uL=UV[LF][:,::-1].copy(); up_=uL[...,1].mean(1)>.53; uL[up_,:,0]=1-uL[up_,:,0]; UV=np.r_[UV,uL]      # the shape is her left side's, the picture her own right side's: the photograph is laid out the same on both sides, so it meets the skin round it
np.save(WORK+'patch_src.npy',vs); hair=np.r_[hair,hair[LF]]; col=np.r_[col,col[LF]]; lum=np.r_[lum,lum[LF]]; cen=np.r_[cen,cen[LF]*mir]; mi=np.r_[mi,mi[LF]]; H=mi==k; gone=np.r_[gone,np.zeros(len(LF),bool)]; print('side patch',len(LF),'faces for',gone.sum())
nL=len(LF); c1=new[T].mean(1); lc=lum[-nL:]; kt=cKDTree(c1[-nL:]); cv=cKDTree(K.sample(new,T[-nL:],120000)); near=np.where(H&~gone&(c1[:,0]<-20)&(np.arange(len(T))<len(T)-nL))[0]; q_=np.concatenate([c1[near][:,None],new[T[near]]],1); cov=cv.query(q_.reshape(-1,3))[0].reshape(-1,4).max(1)<3.5; lp=lc[kt.query(c1[near],k=3)[1]].mean(1)
bad=near[cov&(((c1[near][:,1]>8)&(c1[near][:,2]>-5)&(c1[near][:,2]<32)&(lum[near]<.85*lp))|(hair[near]&(c1[near][:,2]>66)&(c1[near][:,1]<30)))]; gone[bad]=True; print('scraps of the old roll dropped',len(bad)); lock=gone
bright=hair&(col.max(1)>.2)&(cen[:,1]>120); g0=np.where(hair&(lum>.02)&(lum<.06)&(cen[:,1]>120))[0]; 0
if bright.any(): UV[bright]=UV[g0[cKDTree(cen[g0]).query(cen[bright])[1]]]
# the edge of her own skin lies flush on the patch: laid over it with a step, the edge drew a hair-thin dark line by the brow and the cheek
def cloud(X,F,n):
    A,B,C=[X[F[:,i]] for i in range(3)]; N=np.cross(B-A,C-A); ar=np.linalg.norm(N,axis=1); rg=np.random.default_rng(1); j=rg.choice(len(F),n,p=ar/ar.sum()); u=rg.random((n,2)); m=u.sum(1)>1; u[m]=1-u[m]; return A[j]+(B-A)[j]*u[:,:1]+(C-A)[j]*u[:,1:],N[j]/ar[j][:,None]
own_=H&~gone&(np.arange(len(T))<len(T)-nL); key=np.round(new/.05).astype(int); _,wd=np.unique(key,axis=0,return_inverse=True); wd=wd.ravel(); ed=np.sort(wd[T[own_]][:,[[0,1],[1,2],[2,0]]].reshape(-1,2),1); ed=ed[ed[:,0]!=ed[:,1]]; eu,ec=np.unique(ed,axis=0,return_counts=True); rimw=np.unique(eu[ec==1]); vo=np.unique(T[own_]); rim=vo[np.isin(wd[vo],rimw)]
qs,ns=cloud(new,T[-nL:],200000); ks=cKDTree(qs); dr,ir=ks.query(new[rim]); hr=((new[rim]-qs[ir])*ns[ir]).sum(1); side=np.linalg.norm(new[rim]-qs[ir]-ns[ir]*hr[:,None],axis=1); on=(side<1.2)&(np.abs(hr)<4); rim,hr,ir=rim[on],hr[on],ir[on]; print('edge points laid flush',len(rim),'stood off mm: middle, 95th, most',np.percentile(np.abs(hr),[50,95,100]).round(2),'| edge points with no patch under them',int((dr[~on]<9).sum()))
db,ib=cKDTree(new[rim]).query(new[vo],k=4); w=np.exp(-(db/3.)**2); fall=np.clip(1-db[:,0]/9,0,1); fall=fall*fall*(3-2*fall); mv=((w[...,None]*((hr-.04)[ib][...,None]*ns[ir][ib])).sum(1)/np.maximum(w.sum(1),1e-9)[:,None]); near_=db[:,0]<9; new[vo[near_]]-=mv[near_]*fall[near_][:,None]
print('lock faces',lock.sum(),'bright',bright.sum()); np.savez(sys.argv[3],drop=lock,P=new,P0=P,T=T,UV=UV,mi=mi,hair=hair,k=k)
z=new[hv]; print('hair points',len(hv),'pressed by mm: median',np.median(r[hv]-np.linalg.norm(new[hv]-K.C,axis=1)).round(1),'| breadth',np.ptp(z[z[:,2]>25][:,0]).round(),'length',(z[z[:,2]>0][:,1].max()+gl).round(),'top',z[:,2].max().round())
if len(sys.argv)>5:
    m=H&(c1[:,0]<-70)&(c1[:,1]<95)&(c1[:,1]>30)&(c1[:,2]>-8)&(c1[:,2]<50); Lall=cen[H&(cen[:,0]>40)]*mir; dd=cKDTree(Lall).query(c1)[0]
    for i in np.where(m)[0]: print(cen[i].round(0),c1[i].round(0),'hair' if hair[i] else 'SKIN','lum',lum[i].round(2),'dm',dm[i].round(1),'inside' if inside[i] else '')
