"""under.py <head picture> <out jpg> [px]: her scalp's photograph taken down to the dark of her own hair behind the hairline, so that where locks part no paler skin looks through. The first 5 mm behind the hairline stay as photographed."""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import json, numpy as np, cv2
from hairline import *
from scipy.spatial import cKDTree
im=cv2.imread(sys.argv[1]); n=im.shape[0]; w_=im.shape[1]; h_=np.where(H)[0]; tri=T[h_]; uv=UV[h_]%1; ok=(np.ptp(uv,axis=1)<.25).all(1); tri,uv=tri[ok],uv[ok]; th=np.radians(np.arange(-90,271,2.)); rim=cutline(th); d=ray(rim,th); line=K.C+d*f(d)[:,None]; kl=cKDTree(line)
P0=np.load(WORK+'pressed.npz')['P']; v=P0-K.C; u=v/np.maximum(np.linalg.norm(v,axis=1),1e-6)[:,None]; on=K.C+u*f(u)[:,None]; an,t_=pol(on); s0=np.interp((t_+np.pi/2)%(2*np.pi)-np.pi/2,th,rim)
deep=kl.query(on)[0]*np.where(an<s0,1,-1); cut=json.loads(os.environ.get('CUT','{}')); deep=deep+(11*np.exp(-((P0[:,0]-cut.get('part',9))/12)**4)*np.clip((48-P0[:,1])/14,0,1)*(deep>-4) if cut.get('fine') and not cut.get('sweep') else 0); k=np.clip((deep-5)/11,0,1); k=k*k*(3-2*k); sb=[float(v) for v in os.environ.get('BURN','6,22').split(',')]; k=k*np.where(P0[:,1]<96,np.clip((P0[:,2]-sb[0])/sb[1],0,1),1) if os.environ.get('MOULD') else k;      # (a man's sideburn stays as photographed)
m=np.zeros((n,w_),'f4'); q=(np.stack([uv[...,0]*w_,(1-uv[...,1])*n],-1)*16).round().astype('i4')
for t,z in zip(q,k[tri]):
    if z.max()<=0: continue
    if np.ptp(z)<.05: cv2.fillConvexPoly(m,t,float(z.mean()),shift=4); continue
    a=(t/16.); x0,y0=np.floor(a.min(0)).astype(int); x1,y1=np.ceil(a.max(0)).astype(int)+1; yy,xx=np.mgrid[max(y0,0):min(y1,n),max(x0,0):min(x1,w_)]; A=np.c_[a,np.ones(3)].T; b=np.linalg.pinv(A)@np.stack([xx.ravel()+.5,yy.ravel()+.5,np.ones(xx.size)]); i=(b>-.04).all(0); m[yy.ravel()[i],xx.ravel()[i]]=np.clip(z@b[:,i],0,1)
m=cv2.GaussianBlur(cv2.dilate(m,np.ones((3,3))),(0,0),n/700); hx=im[m>.8].astype('f4'); lum=hx@[.0722,.7152,.2126]; dark=hx[(lum>np.percentile(lum,8))&(lum<np.percentile(lum,35))].mean(0); dark=np.array([float(v) for v in (os.environ.get('SCALP') or os.environ['ROOT']).split(',')][::-1]) if os.environ.get('SCALP') or os.environ.get('ROOT') else dark; g=im.astype('f4'); det=(g.mean(2)/np.maximum(cv2.GaussianBlur(g.mean(2),(0,0),n/90),8))[...,None]; to=dark*np.clip(det,.6,1.5); out=g+(to-g)*(m*np.where(g.max(2)>1.6*dark.max(),.985,.86))[...,None]
cv2.imwrite(sys.argv[2],out.clip(0,255).astype('u1'),[cv2.IMWRITE_JPEG_QUALITY,95]); print('scalp taken down over',(m>.5).mean().round(3),'of the picture, to',dark[::-1].round())
