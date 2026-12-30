"""baby.py <head picture> <out jpg> [seed]: the front centimetre of her hairline hair by hair: single hairs whose roots thin out from the full hair onto the skin, and in front of them the fine short ones that lie as they please, turning down at the temples.
Painted on the head's own picture, where edge_tone.py has just been; the hair itself begins behind."""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import numpy as np,cv2
from hairline import *
from scipy.spatial import cKDTree
rng=np.random.default_rng(int(sys.argv[3]) if len(sys.argv)>3 else 6); im=cv2.imread(sys.argv[1]); h=im.shape[0]; SS=4; tr=np.where(H)[0]; tri=P[T[tr]]; cen=tri.mean(1); kd=cKDTree(cen)
def uv_of(p):
    _,ii=kd.query(p,k=6); best=np.full(len(p),1e9); out=np.zeros((len(p),2)); fid=np.zeros(len(p),int)
    for j in range(6):
        t=tri[ii[:,j]]; a,b,c_=t[:,0],t[:,1],t[:,2]; v0,v1,v2=b-a,c_-a,p-a; d00=(v0*v0).sum(1); d01=(v0*v1).sum(1); d11=(v1*v1).sum(1); d20=(v2*v0).sum(1); d21=(v2*v1).sum(1); de=np.maximum(d00*d11-d01*d01,1e-9); v=(d11*d20-d01*d21)/de; w=(d00*d21-d01*d20)/de; u=1-v-w; bad=np.maximum(0,-np.minimum(np.minimum(u,v),w)); m=bad<best; q=UV[tr[ii[:,j]]]; r=q[:,0]*u[:,None]+q[:,1]*v[:,None]+q[:,2]*w[:,None]; out[m]=r[m]; best[m]=bad[m]; fid[m]=ii[m,j]
    return out,best,fid
deg=np.radians; NH=int(os.environ.get('HAIRS',4200)); front=rng.uniform(-1,1,NH); th=deg(-90+front*np.where(rng.random(NH)<.5,118,118)); n=len(th); kind=rng.random(n)
depth=np.where(kind<.74,rng.gamma(3.0,3.0,n)-2.2,rng.uniform(-7.5,2.5,n)); fine=kind>=.74; keep=np.where(fine,rng.random(n)<.55*(.55+.45*np.sin(th*7+1.3)),rng.random(n)<1.); th,depth,fine=th[keep],depth[keep],fine[keep]; n=len(th)      # depth: mm behind the line
a0=edge(th)-depth/MM; side=np.where(np.cos(th)>0,1.,-1.); off=np.degrees(np.arccos(np.clip(-np.sin(th),-1,1))); temple=np.clip((off-38)/26,0,1)
L=np.where(fine,rng.uniform(4,9.5,n),rng.uniform(6,13,n)); turn=np.where(fine,rng.normal(0,.55,n)+side*temple*rng.uniform(.5,1.5,n)+side*.35,rng.normal(0,.16,n)); bend=np.where(fine,rng.normal(0,.16,n)+side*temple*.10,rng.normal(0,.03,n)); M_=9; A=np.zeros((n,M_)); TT=np.zeros((n,M_)); A[:,0],TT[:,0]=a0,th; ang=turn.copy()
for i in range(1,M_): st=L/(M_-1)/MM; A[:,i]=A[:,i-1]-np.cos(ang)*st; TT[:,i]=TT[:,i-1]+np.sin(ang)*st/np.maximum(np.sin(A[:,i-1]),.2); ang=ang+bend
d=ray(A.reshape(-1),TT.reshape(-1)); q=K.C+d*f(d)[:,None]; uv,bad,fid_=uv_of(q); uv=uv.reshape(n,M_,2); near_=np.linalg.norm(cen[fid_]-q,axis=1).reshape(n,M_); at=q.reshape(n,M_,3); ear=((at[...,1]>60)&(at[...,2]<34)&(at[...,2]>-60)).any(1); ok=~ear&(near_<9).all(1)&(bad.reshape(n,M_)<.35).all(1)&(np.linalg.norm(np.diff(uv,axis=1),axis=2).max(1)<.02); print('hairs',int(ok.sum()),'of',n,'| fine ones',int((ok&fine).sum()))
C=np.zeros((h*SS,h*SS),'f4'); y0=int(max(0,(1-uv[ok][...,1].max())*h-4)); y1=int(min(h,(1-uv[ok][...,1].min())*h+5)); cov=np.zeros(((y1-y0),h),'f4'); buf=np.zeros(((y1-y0)*SS,h*SS),'u1'); trans=np.ones(((y1-y0),h),'f4')
px=1/np.median(np.linalg.norm(np.diff(uv[ok],axis=1),axis=2)/np.maximum(L[ok]/(M_-1),.1)[:,None])/h; groups=np.array_split(rng.permutation(np.where(ok)[0]),48)      # mm on her skin for one point of the picture
for g_ in groups:
    buf[:]=0
    for i in g_: pt=np.stack([uv[i,:,0]*h,(1-uv[i,:,1])*h-y0],1)*SS; cv2.polylines(buf,[np.round(pt*16).astype('i4')],False,int(255 if not fine[i] else 190),1 if fine[i] else 2,cv2.LINE_AA,4)
    trans*=1-cv2.resize(buf,(h,y1-y0),interpolation=cv2.INTER_AREA).astype('f4')/255*.62
# under the first hairs, her own skin, taken from just before the line: the photograph is black right up to it
ah,tv=pol(P); Dv=(edge(tv)-ah)*MM; fr0=np.clip((np.abs(np.degrees(np.arcsin(np.sin(tv))))-24)/14,0,1); uq=UV[tr]; ok_=(np.ptp(uq,axis=1)<.2).all(1)&(np.sin(tv[T[tr]]).max(1)<.25)&(np.abs(Dv[T[tr]]).min(1)<34); Dm=np.full((h,h),99.,'f4'); Fm=np.zeros((h,h),'f4')
for q_,v_,w_ in zip(uq[ok_],Dv[T[tr]][ok_],fr0[T[tr]][ok_]):
    a_=np.stack([q_[:,0]*h,(1-q_[:,1])*h],1); x0,yy0=np.floor(a_.min(0)).astype(int); x1,yy1=np.ceil(a_.max(0)).astype(int)+1; yy,xx=np.mgrid[max(yy0,0):min(yy1,h),max(x0,0):min(x1,h)]
    if xx.size==0: continue
    b=np.linalg.pinv(np.c_[a_,np.ones(3)].T)@np.stack([xx.ravel()+.5,yy.ravel()+.5,np.ones(xx.size)]); i=(b>-.06).all(0); Dm[yy.ravel()[i],xx.ravel()[i]]=v_@b[:,i]; Fm[yy.ravel()[i],xx.ravel()[i]]=w_@b[:,i]
sk=(im/255.).astype('f4')**2.2; m=((Dm<-5.5)&(Dm>-26)).astype('f4'); num=cv2.GaussianBlur(sk*m[...,None],(0,0),h/70); den=cv2.GaussianBlur(m,(0,0),h/70); fill=num/np.maximum(den,1e-4)[...,None]; DEEP=float(os.environ.get('SKINLINE',12)); w=np.clip((DEEP-Dm)/(DEEP-.5),0,1); w=w*w*(3-2*w)*np.clip((Dm+7)/5,0,1)*(den>.02)*np.clip(Fm,0,1); w=cv2.GaussianBlur(w.astype('f4'),(0,0),h/900); grain=np.clip(sk.mean(2)/np.maximum(cv2.GaussianBlur(sk.mean(2),(0,0),h/200),1e-3),.8,1.2)[...,None]; # at the temples, before the line, the photograph keeps the shadow of the roll that was combed over them, with a hard edge: her own skin there too
tmp=(np.clip((P[:,2]-16)/12,0,1)*np.clip((92-P[:,2])/6,0,1)*np.clip((np.abs(P[:,0])-26)/6,0,1)*np.clip((62-P[:,1])/12,0,1)).astype('f4'); Tm=np.zeros((h,h),'f4'); Bm=np.full((h,h),99.,'f4')
for q_,v_,w_ in zip(uq[ok_],Dv[T[tr]][ok_],tmp[T[tr]][ok_]):
    a_=np.stack([q_[:,0]*h,(1-q_[:,1])*h],1); x0,yy0=np.floor(a_.min(0)).astype(int); x1,yy1=np.ceil(a_.max(0)).astype(int)+1; yy,xx=np.mgrid[max(yy0,0):min(yy1,h),max(x0,0):min(x1,h)]
    if xx.size==0: continue
    b=np.linalg.pinv(np.c_[a_,np.ones(3)].T)@np.stack([xx.ravel()+.5,yy.ravel()+.5,np.ones(xx.size)]); i=(b>-.06).all(0); Tm[yy.ravel()[i],xx.ravel()[i]]=w_@b[:,i]
l0=sk.mean(2); clean=((Dm<-3)&(Dm>-34)&(l0>.80*np.median(l0[(Dm<-14)&(Dm>-30)&(Tm>.5)]))).astype('f4'); fl=cv2.GaussianBlur(sk*clean[...,None],(0,0),h/48)/np.maximum(cv2.GaussianBlur(clean,(0,0),h/48),1e-4)[...,None]; dark=np.clip((.92-cv2.GaussianBlur(l0,(0,0),1.2)/np.maximum(fl.mean(2),1e-4))/.22,0,1)*np.clip((Dm+38)/8,0,1)*np.clip((2-Dm)/3,0,1)*np.clip(Tm,0,1); dark=np.clip(cv2.GaussianBlur(cv2.dilate(dark.astype('f4'),np.ones((5,5),'u1')),(0,0),h/500),0,1); sk=sk*(1-.9*dark[...,None])+fl*grain*(.9*dark[...,None]); print('shadow of the old roll cleaned, points of the picture',int((dark>.5).sum()))
im=((sk*(1-.94*w[...,None])+fill*.90*grain*(.94*w[...,None])).clip(0,1)**(1/2.2)*255)
x=(im/255.)**2.2; hr=np.array([.0125,.0118,.0112]); k=(1-trans)[...,None]*float(os.environ.get('BABY',.93)); s=x[y0:y1]; x[y0:y1]=s+(hr*(.75+.5*rng.random(k.shape))-s)*k; cv2.imwrite(sys.argv[2],(x.clip(0,1)**(1/2.2)*255).round().astype('u1'),[cv2.IMWRITE_JPEG_QUALITY,95]); print('one point of the picture is',round(1/px/1,3) if px>9 else round(px,3),'mm; darkened',(k>.3).mean().round(3))
