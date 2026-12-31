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
im0=im      # (the pieces are taken from the picture as it was)
if os.environ.get('MASK'):      # MASK=<hair mask, red = hair>: the crop goes over the whole hairdo, not only over a painted cap (GROW=1 in braids.sh, own_N14); brows and beard stay as they are
    m_=cv2.resize(cv2.imread(os.environ['MASK'])[...,2],(w_,n),interpolation=cv2.INTER_CUBIC).astype('f4')/255; zone=got&((X[...,2]>34)|(X[...,1]>52)); G=cv2.GaussianBlur; k=n/1024
    if os.environ.get('DOWN'):      # the hairline of the forehead brought down by so many mm (hairline.py)
        f_=got&(X[...,2]>50)&(X[...,1]<40)&(np.abs(X[...,0])<62); d_=X[1:,:,2]-X[:-1,:,2]; mm_=abs(np.median(d_[f_[1:]&f_[:-1]])); h_=int(round(float(os.environ['DOWN'])/mm_)); s_=np.zeros_like(m_); s_[h_:]=m_[:-h_]; m_=np.maximum(m_,s_*G(f_.astype('f4'),(0,0),5*k)*f_)
    e_=G(m_*zone,(0,0),7*k)/np.maximum(G(zone.astype('f4'),(0,0),7*k),.05); fine=G(rng.normal(size=(n,w_)).astype('f4'),(0,0),.8*k); fine/=fine.std(); wide_=G(m_*zone,(0,0),17*k)/np.maximum(G(zone.astype('f4'),(0,0),17*k),.05); front=np.clip((X[...,2]-46)/22,0,1)*np.clip((66-np.abs(X[...,0]))/14,0,1); front=G(front.astype('f4'),(0,0),4*k)
    ln_=np.clip((e_+.10*fine-.42)/.24,0,1); sd_=np.clip((wide_+.20*fine*np.clip((.92-wide_)/.2,0,1)-.44)/.40,0,1)*np.clip((e_+.12*fine-.34)/.3,0,1); w=(ln_*front+sd_*(1-front))*G(zone.astype('f4'),(0,0),2*k)      # stippled hair by hair: crisp across the forehead, thinning out over a centimetre and a half at the temples, round the ears and at the nape; the photograph's own edge was blotched like spilt paint
    blot=(zone&((e_<.52)|((w<.97)&(wide_<.84)))&(m_>.06)).astype('u1'); blot=cv2.dilate(blot,np.ones((5,5),'u1'))*((e_<.56)|((w<.99)&(wide_<.86)))*zone; sk_=cv2.inpaint(im.clip(0,255).astype('u1'),(((e_>=.36)&zone)|(blot>0)).astype('u1'),int(7*k)|1,cv2.INPAINT_TELEA).astype('f4'); im=im+(sk_+fine[...,None]*1.6-im)*G(blot.astype('f4'),(0,0),1.6*k)[...,None]
if os.environ.get('MASK') and os.environ.get('ABOVE'):      # ABOVE=<mm over the eyes>: sides photographed short stay as they are, only the crown above them is grown (own_N2; fair hair also needs CROPLUM, how light the crop to take from may be)
    up_=np.clip((X[...,2]-float(os.environ['ABOVE']))/14+.5,0,1); up_=G((up_*got).astype('f4'),(0,0),3*k); im=im0+(im-im0)*up_[...,None]; w=w*up_
    top_=cv2.dilate((got&(X[...,2]>76)).astype('u1'),np.ones((9,9),'u1')).astype('f4'); w=np.maximum(w,top_)      # (up to the picture's own edge: its old hair showed as a dark line down the crown)
if os.environ.get('PALE'):      # PALE=<mm behind the eyes>[,<mm over them>]: the photograph stays, hairline and all, and only the pale scalp that shows at a splayed whorl or a parting behind there is covered with the crop (own_N2)
    y_,z_=[float(v) for v in (os.environ['PALE']+',10').split(',')[:2]]; k=n/1024; G=cv2.GaussianBlur; im=im0; m_=cv2.resize(cv2.imread(os.environ['MASK'])[...,2],(w_,n)).astype('f4')/255; hz=(got&((m_>.5)|(X[...,1]>y_+20))&(X[...,2]>z_)).astype('f4'); l_=G(im0.mean(2),(0,0),2.2*k); av=G(im0.mean(2)*hz,(0,0),34*k)/np.maximum(G(hz,(0,0),34*k),.05)
    p_=((l_-av>9)*hz).astype('u1'); p_=cv2.morphologyEx(p_,cv2.MORPH_CLOSE,np.ones((int(15*k)|1,)*2,'u1')); p_=cv2.dilate(p_,np.ones((int(11*k)|1,)*2,'u1')).astype('f4'); w=np.clip(G(p_,(0,0),6*k)*1.3,0,1)*np.clip((X[...,1]-y_)/14,0,1)*np.clip((X[...,2]-z_)/12,0,1)*got
# the hair itself is the head's own, from where it was photographed cropped (behind the ears and over the nape): pieces of it laid over one another at random, each fading into the next, so that nothing repeats
S=44; src=got&(cap==0)&(X[...,1]>104)&(X[...,2]<-4)&(X[...,2]>-60)&(im0.mean(2)<float(os.environ.get('CROPLUM','60'))); ii=cv2.boxFilter(src.astype('f4'),-1,(S,S)); cy,cx=np.where(ii>.985); assert len(cy)>60,'no cropped hair on this picture to grow from'
g_=np.hanning(S+2)[1:-1]; win=np.outer(g_,g_)[...,None].astype('f4'); mean=im0[src].mean(0); acc=np.zeros_like(im); wt=np.zeros((n,w_,1),'f4'); sq=np.zeros((n,w_,1),'f4')
for y in range(-S//2,n,S//3):
    for x in range(-S//2,w_,S//3):
        ys,xs=y+int(rng.integers(-5,6)),x+int(rng.integers(-5,6)); y0,x0,y1,x1=max(ys,0),max(xs,0),min(ys+S,n),min(xs+S,w_)
        if y1<=y0 or x1<=x0 or w[y0:y1,x0:x1].max()<.02: continue
        k=int(rng.integers(len(cy))); p=im0[cy[k]-S//2:cy[k]+S//2,cx[k]-S//2:cx[k]+S//2]; p=p[:,::-1] if rng.random()<.5 else p; p=(p-p.mean((0,1)))+mean*.4+p.mean((0,1))*.6; b=win[y0-ys:y1-ys,x0-xs:x1-xs]; acc[y0:y1,x0:x1]+=(p[y0-ys:y1-ys,x0-xs:x1-xs]-mean)*b; wt[y0:y1,x0:x1]+=b; sq[y0:y1,x0:x1]+=b*b
new=mean+acc/np.maximum(np.sqrt(sq),1e-3)*np.where(wt>0,1,0)      # (divided by the root of the squares: the grain keeps its strength where pieces overlap)
new=new*float(os.environ.get('LIFT','1')); o=im+(new-im)*w[...,None]
cv2.imwrite(sys.argv[2],o.clip(0,255).astype('u1'),[cv2.IMWRITE_JPEG_QUALITY,95]); print('cap made cropped hair: pixels',int((w>.5).sum()),'places to take from',len(cy),'its mean',mean[::-1].round())
