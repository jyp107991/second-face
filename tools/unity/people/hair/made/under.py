"""under.py <head picture> <out jpg> [px]: her scalp's photograph taken down to the dark of her own hair behind the hairline, so that where locks part no paler skin looks through. The first 5 mm behind the hairline stay as photographed."""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import json, numpy as np, cv2
from hairline import *
from scipy.spatial import cKDTree
im=cv2.imread(sys.argv[1]); n=im.shape[0]; w_=im.shape[1]; h_=np.where(H&(T<len(np.load(WORK+'pressed.npz')['P'])).all(1))[0]; _z=np.load(WORK+'pressed.npz'); h_=h_[~_z['lent'][h_]] if 'lent' in _z else h_; tri=T[h_]; uv=UV[h_]%1; ok=(np.ptp(uv,axis=1)<.25).all(1); tri,uv=tri[ok],uv[ok]; th=np.radians(np.arange(-90,271,2.)); rim=cutline(th); d=ray(rim,th); line=K.C+d*f(d)[:,None]; kl=cKDTree(line)
P0=np.load(WORK+'pressed.npz')['P']; v=P0-K.C; u=v/np.maximum(np.linalg.norm(v,axis=1),1e-6)[:,None]; on=K.C+u*f(u)[:,None]; an,t_=pol(on); s0=np.interp((t_+np.pi/2)%(2*np.pi)-np.pi/2,th,rim)
deep=kl.query(on)[0]*np.where(an<s0,1,-1); cut=json.loads(os.environ.get('CUT','{}')); deep=deep+(11*np.exp(-((P0[:,0]-cut.get('part',9))/12)**4)*np.clip((48-P0[:,1])/14,0,1)*(deep>-4) if cut.get('fine') and not cut.get('sweep') else 0); k=np.clip((deep-(1 if os.environ.get('FAIR') else 5))/(8 if os.environ.get('FAIR') else 11),0,1); k=k*k*(3-2*k); sb=[float(v) for v in os.environ.get('BURN','6,22').split(',')]; k=k*np.where(P0[:,1]<96,np.clip((P0[:,2]-sb[0])/sb[1],0,1),1) if os.environ.get('MOULD') else k;      # (a man's sideburn stays as photographed)
z_=np.load(WORK+'pressed.npz')
if 'nape' in z_ and len(z_['nape']): k=k*np.clip((cKDTree(P0[z_['nape']]).query(P0)[0]-3)/11,0,1)      # the scalp's dark ends before the edge where the head's mesh meets the neck
q=(np.stack([uv[...,0]*w_,(1-uv[...,1])*n],-1)*16).round().astype('i4')
def lay(val):
  m=np.zeros((n,w_),'f4')
  for t,z in zip(q,val[tri]):
    if z.max()<=0: continue
    if np.ptp(z)<.05: cv2.fillConvexPoly(m,t,float(z.mean()),shift=4); continue
    a=(t/16.); x0,y0=np.floor(a.min(0)).astype(int); x1,y1=np.ceil(a.max(0)).astype(int)+1; yy,xx=np.mgrid[max(y0,0):min(y1,n),max(x0,0):min(x1,w_)]; A=np.c_[a,np.ones(3)].T; b=np.linalg.pinv(A)@np.stack([xx.ravel()+.5,yy.ravel()+.5,np.ones(xx.size)]); i=(b>-.04).all(0); m[yy.ravel()[i],xx.ravel()[i]]=np.clip(z@b[:,i],0,1)
  return m
if os.environ.get('TRIM'):      # TRIM=<from,over>: a long side lock photographed before the ear ends as a soft sideburn, thinning strand by strand: below `from` (mm above the eyes) it gives way to the skin beside it
    tr=[float(v) for v in os.environ['TRIM'].split(',')]; at=lay(np.clip((tr[0]-P0[:,2])/tr[1],0,1)*((np.abs(P0[:,0])>44)&(P0[:,1]>28)&(P0[:,1]<84)&(P0[:,2]>-60))); at=cv2.GaussianBlur(at,(0,0),n/500); lu=cv2.GaussianBlur(im,(0,0),n/700).astype('f4').mean(2); far=np.median(lu[(at>.9)&(lu>90)]); hairy=((at>.02)&(lu<far*.88)).astype('u1'); hairy=cv2.dilate(hairy,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(9,9))); skin=cv2.inpaint(im,hairy,7,cv2.INPAINT_TELEA).astype('f4'); no=np.random.default_rng(3).normal(0,1,(n,w_)).astype('f4'); skin+=(cv2.GaussianBlur(no,(0,0),1.)*4)[...,None]*(hairy>0)[...,None]; st=cv2.GaussianBlur(np.random.default_rng(5).normal(0,1,(n,w_)).astype('f4'),(0,0),sigmaX=n/1100,sigmaY=n/130); st=np.clip(.5+st/st.std()*.28,0,1); a_=cv2.GaussianBlur((hairy>0).astype('f4'),(0,0),1.5)*np.clip((at*1.9-.9*st)/.55,0,1); im=(im+(skin-im)*a_[...,None]).clip(0,255).astype('u1'); print('side lock trimmed over',int((a_>.5).sum()),'pixels')
if os.environ.get('EAR'):      # EAR=1: hair photographed over the top of the ear lies on the ear as a grey scrap once the hair is cut otherwise: there the ear gets the skin of its own lower half
    r_=np.linalg.norm(v,axis=1)-f(u); pin=lay(np.clip((r_-6)/3,0,1)*((np.abs(P0[:,0])>74)&(P0[:,1]>46)&(P0[:,1]<112)&(P0[:,2]>-60)&(P0[:,2]<16))); pin=cv2.GaussianBlur(cv2.dilate(pin,np.ones((3,3))),(0,0),n/900); g=cv2.GaussianBlur(im,(0,0),n/900).astype('f4'); lu=g@np.array([.0722,.7152,.2126],'f4'); xx_=np.arange(w_)[None]<w_/2; new=im.astype('f4'); rn=np.random.default_rng(4).normal(0,1,(n,w_)).astype('f4')
    for half in (xx_,~xx_):
        inn=(pin>.5)&half; ref=np.percentile(lu[inn],80); ok=(inn&(lu>.62*ref)).astype('f4'); ok=cv2.erode(ok,np.ones((3,3))); w9=cv2.GaussianBlur(ok,(0,0),n/34)+1e-6; sk=np.stack([cv2.GaussianBlur(new[...,c]*ok,(0,0),n/34)/w9 for c in range(3)],-1)*.93+(cv2.GaussianBlur(rn,(0,0),1.)*5)[...,None]; dark_=cv2.GaussianBlur((lu<.60*ref).astype('f4'),(0,0),n/450); yy_=np.where(inn)[0]; top_=yy_.min(); up_=np.clip((top_+.52*np.ptp(yy_)-np.arange(n)[:,None])/(.10*np.ptp(yy_)),0,1); a_=np.clip(dark_*1.6,0,1)*np.clip(pin*1.4,0,1)*up_*half; new=new+(sk-new)*a_[...,None]; print('ear bared over',int((a_>.5).sum()),'pixels, to',sk[inn].mean(0)[::-1].round())
    im=new.clip(0,255).astype('u1')
m=lay(k)
m=cv2.GaussianBlur(cv2.dilate(m,np.ones((3,3))),(0,0),n/700); hx=im[m>.8].astype('f4'); lum=hx@[.0722,.7152,.2126]; dark=hx[(lum>np.percentile(lum,8))&(lum<np.percentile(lum,35))].mean(0); dark=np.array([float(v) for v in (os.environ.get('SCALP') or os.environ['ROOT']).split(',')][::-1]) if os.environ.get('SCALP') or os.environ.get('ROOT') else dark; g=im.astype('f4'); det=(g.mean(2)/np.maximum(cv2.GaussianBlur(g.mean(2),(0,0),n/90),8))[...,None]; to=dark*np.clip(det,.6,1.5); out=g+(to-g)*(m*np.where(g.max(2)>1.6*dark.max(),.985,.86))[...,None]
cv2.imwrite(sys.argv[2],out.clip(0,255).astype('u1'),[cv2.IMWRITE_JPEG_QUALITY,95]); print('scalp taken down over',(m>.5).mean().round(3),'of the picture, to',dark[::-1].round())
