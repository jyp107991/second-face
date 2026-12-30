"""fade.py <head picture in> <out jpg>: a head kept from before has a flat grey cap painted where its hair was (one colour, no hair in it). Under coils nobody sees it; beside locs tied back over cropped sides, or between rows
and an ear, it is a smooth plate. Here that cap becomes hair cropped short, grown from the head's own photographed crop at the nape. It is picture alone and costs the phone nothing."""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import numpy as np, cv2
from hairline import *
im=cv2.imread(sys.argv[1]).astype('f4'); n,w_=im.shape[:2]; rng=np.random.default_rng(3); P0=np.load(WORK+'pressed.npz')['P']
h_=np.where(H)[0]; tri=T[h_]; uv=UV[h_]%1; ok=(np.ptp(uv,axis=1)<.25).all(1); tri,uv=tri[ok],uv[ok]; q=np.stack([uv[...,0]*w_,(1-uv[...,1])*n],-1); X=np.zeros((n,w_,3),'f4'); got=np.zeros((n,w_),bool)
for t,p in zip(q,P0[tri]):
    x0,y0=np.maximum(np.floor(t.min(0)).astype(int),0); x1,y1=np.minimum(np.ceil(t.max(0)).astype(int)+1,[w_,n]); yy,xx=np.mgrid[y0:y1,x0:x1]; b=np.linalg.pinv(np.c_[t,np.ones(3)].T)@np.stack([xx.ravel()+.5,yy.ravel()+.5,np.ones(xx.size)]); i=(b>-.03).all(0); X[yy.ravel()[i],xx.ravel()[i]]=(p.T@b[:,i]).T; got[yy.ravel()[i],xx.ravel()[i]]=True
sat=im.max(2)-im.min(2); cap=got&(sat<12)&(im.mean(2)>20)&(im.mean(2)<62); cap=cv2.morphologyEx(cap.astype('u1'),cv2.MORPH_OPEN,np.ones((5,5),'u1')); cap=cv2.dilate(cap,np.ones((9,9),'u1')); w=np.clip(cv2.GaussianBlur(cap.astype('f4'),(0,0),3.)*1.25,0,1)
# the hair itself is the head's own, from where it was photographed cropped (behind the ears and over the nape): pieces of it laid over one another at random, each fading into the next, so that nothing repeats
S=44; src=got&(cap==0)&(X[...,1]>104)&(X[...,2]<-4)&(X[...,2]>-60)&(im.mean(2)<60); ii=cv2.boxFilter(src.astype('f4'),-1,(S,S)); cy,cx=np.where(ii>.985); assert len(cy)>60,'no cropped hair on this picture to grow from'
g_=np.hanning(S+2)[1:-1]; win=np.outer(g_,g_)[...,None].astype('f4'); mean=im[src].mean(0); acc=np.zeros_like(im); wt=np.zeros((n,w_,1),'f4'); sq=np.zeros((n,w_,1),'f4')
for y in range(-S//2,n,S//3):
    for x in range(-S//2,w_,S//3):
        ys,xs=y+int(rng.integers(-5,6)),x+int(rng.integers(-5,6)); y0,x0,y1,x1=max(ys,0),max(xs,0),min(ys+S,n),min(xs+S,w_)
        if y1<=y0 or x1<=x0 or w[y0:y1,x0:x1].max()<.02: continue
        k=int(rng.integers(len(cy))); p=im[cy[k]-S//2:cy[k]+S//2,cx[k]-S//2:cx[k]+S//2]; p=p[:,::-1] if rng.random()<.5 else p; p=(p-p.mean((0,1)))+mean*.4+p.mean((0,1))*.6; b=win[y0-ys:y1-ys,x0-xs:x1-xs]; acc[y0:y1,x0:x1]+=(p[y0-ys:y1-ys,x0-xs:x1-xs]-mean)*b; wt[y0:y1,x0:x1]+=b; sq[y0:y1,x0:x1]+=b*b
new=mean+acc/np.maximum(np.sqrt(sq),1e-3)*np.where(wt>0,1,0)      # (divided by the root of the squares: the grain keeps its strength where pieces overlap)
new=new*float(os.environ.get('LIFT','1')); o=im+(new-im)*w[...,None]
cv2.imwrite(sys.argv[2],o.clip(0,255).astype('u1'),[cv2.IMWRITE_JPEG_QUALITY,95]); print('cap made cropped hair: pixels',int((w>.5).sum()),'places to take from',len(cy),'its mean',mean[::-1].round())
