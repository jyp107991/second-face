"""shade.py <head picture> <out jpg> <hair picture>: where the made locks lie on the skin the photograph has neither their shadow nor the short fine hairs that grow before them, so dark hair meets clean
skin along a hard edge, and reads as a wig. Both are laid into the head's picture, from where this head's hair really lies (hair.npz and the alpha the game cuts it with): a soft warm shadow over some 7 mm, and
along the head's own hairline fine hairs, thick at the edge and gone some 6 mm out. It costs the phone nothing."""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import numpy as np, cv2
from hairline import *
from scipy.spatial import cKDTree; from scipy.ndimage import map_coordinates
SHADOW,FUZZ=[float(v) for v in os.environ.get('SHADE','.34,.62').split(',')]
im=cv2.imread(sys.argv[1]).astype('f4'); n,w_=im.shape[:2]; A=cv2.imread(sys.argv[3],cv2.IMREAD_UNCHANGED); h=np.load(WORK+'hair.npz'); V,F,hu=h['V'],h['F'],h['uv']
# the opaque points of the hair that lie within 9 mm of the head
rng=np.random.default_rng(1); f3=F[:,:3]; a_=V[f3]; ar=np.linalg.norm(np.cross(a_[:,1]-a_[:,0],a_[:,2]-a_[:,0]),axis=1); pk=rng.choice(len(f3),700000,p=ar/ar.sum()); r1,r2=np.sqrt(rng.random(len(pk))),rng.random(len(pk)); bc=np.c_[1-r1,r1*(1-r2),r1*r2]
pt=np.einsum('ij,ijk->ik',bc,a_[pk]); u2=np.einsum('ij,ijk->ik',bc,(hu[f3] if len(hu)==len(V) else hu.reshape(len(f3),3,2))[pk]); al=A[np.clip(((1-u2[:,1]%1)*A.shape[0]).astype(int),0,A.shape[0]-1),np.clip((u2[:,0]%1*A.shape[1]).astype(int),0,A.shape[1]-1),3]/255.
P0=np.load(WORK+'pressed.npz')['P']; H=H&(T<len(P0)).all(1); hd=cKDTree(P0[np.unique(T[H])]); pt=pt[al>.35]; pt=pt[hd.query(pt,distance_upper_bound=14)[0]<14]; v=pt-K.C; r=np.linalg.norm(v,axis=1); u=v/r[:,None]; on=r-f(u); pt=(K.C+u*f(u)[:,None])[on<9]
# every pixel's place on the head
h_=np.where(H)[0]; _z=np.load(os.environ['HAIR_WORK']+'/pressed.npz'); _l=np.r_[_z['lent'],np.zeros(len(T)-len(_z['lent']),bool)] if 'lent' in _z else np.zeros(len(T),bool); h_=h_[~_l[h_]]; tri=T[h_]; uv=UV[h_]%1; ok=(np.ptp(uv,axis=1)<.25).all(1); tri,uv=tri[ok],uv[ok]; q=np.stack([uv[...,0]*w_,(1-uv[...,1])*n],-1); X=np.zeros((n,w_,3),'f4'); got=np.zeros((n,w_),bool)
for t,p in zip(q,P0[tri]):
    x0,y0=np.maximum(np.floor(t.min(0)).astype(int),0); x1,y1=np.minimum(np.ceil(t.max(0)).astype(int)+1,[w_,n]); yy,xx=np.mgrid[y0:y1,x0:x1]; b=np.linalg.pinv(np.c_[t,np.ones(3)].T)@np.stack([xx.ravel()+.5,yy.ravel()+.5,np.ones(xx.size)]); i=(b>-.03).all(0); X[yy.ravel()[i],xx.ravel()[i]]=(p.T@b[:,i]).T; got[yy.ravel()[i],xx.ravel()[i]]=True
g_=got&(X[...,1]<118)&(X[...,2]>-60); Y,Z=np.where(g_); x_=X[Y,Z].astype(float); v=x_-K.C; u=v/np.linalg.norm(v,axis=1,keepdims=True); on=K.C+u*f(u)[:,None]; off=np.abs(np.linalg.norm(v,axis=1)-f(u)); kt=cKDTree(pt); c0=im[Y,Z].copy(); d,j=kt.query(on,k=6,distance_upper_bound=16); d=np.where(np.isfinite(d),d,16).mean(1)
ear=np.clip((off-5)/6,0,1); sh=np.exp(-(np.maximum(d-.6,0)/4.2)**1.5)*(1-.6*ear)
# the fine hairs: streaks that run away from the edge, fewer and fewer
an,t_=pol(on); s_=t_*95; no=cv2.GaussianBlur(rng.normal(0,1,(64,4096)).astype('f4'),(0,0),sigmaX=1.0,sigmaY=2.2); no=no/no.std(); th=np.radians(np.arange(-90,271,1.)); rim=cutline(th); fwd=(an-np.interp((t_+np.pi/2)%(2*np.pi)-np.pi/2,th,rim))*MM      # mm in front of where the made hair begins
st=map_coordinates(no,[(fwd*1.1+9*np.sin(s_*.7)+5*np.sin(s_*2.3))%63,((s_+.45*fwd)/.24)%4095],order=1,mode='wrap')
fz=np.maximum(np.clip((st+1.0-fwd/2.4)/1.2,0,1)*np.exp(-(np.maximum(fwd,0)/4.2)**2)*(d<7),np.clip((st+.9-d/1.7)/1.2,0,1)*np.exp(-(d/3.6)**2)*np.clip((17-fwd)/8,0,1))*(1-ear)      # only along the head's own hairline: never down the forehead with a fringe
sh=sh*np.where(fwd>9,.62,1)
import json; soft=float(json.loads(os.environ.get('CUT','{}')).get('sweep',0))>0 or os.environ.get('FRONT')=='soft'; zone=None
if soft:      # hair that leaves the brow for the back shows its line whole, and a line in life is no edge: over the last centimetre the hairs stand fewer and fewer, skin between them, and it wanders by a few millimetres
    zone=(x_[:,1]<74)&(x_[:,2]>12)&(fwd>-16)&(fwd<8)&(off<7); wn=1.5*np.sin(s_*.21+.6)+1.1*np.sin(s_*.47+2)+.8*np.sin(s_*1.13); st2=cv2.GaussianBlur(rng.normal(0,1,(256,4096)).astype('f4'),(0,0),sigmaX=.75,sigmaY=11.); st2/=st2.std(); r_=map_coordinates(st2,[(fwd*3.+40*np.sin(s_*.31))%255,((s_-.18*fwd*np.sign(x_[:,0]))/.21)%4095],order=1,mode='wrap'); cov=np.clip((4.+wn-fwd)/8.5,0,1); from scipy.special import ndtr; hairy_=np.clip((cov-1+ndtr(r_))/.42+.35,0,1)*np.clip(cov/.2,0,1)*np.clip((7-fwd)/3,0,1)
    fs=(fwd>8)&(fwd<15)&(x_[:,1]<80)&(x_[:,2]>8)&(off<7); ks=cKDTree(s_[fs][:,None]); _,js=ks.query(s_[zone][:,None],k=60); skin_=np.median(c0[fs][js],1); grain=c0[fs][js[:,0]]-cv2.blur(im,(9,9))[Y,Z][fs][js[:,0]]; hold=np.clip((x_[zone,2]-12)/14,0,1)*np.clip((74-x_[zone,1])/14,0,1)*np.clip((fwd[zone]+16)/5,0,1)*np.clip((8-fwd[zone])/5,0,1)
hx=A[...,:3][A[...,3]>200].astype('f4'); lum=hx.mean(1); dark=hx[(lum>np.percentile(lum,10))&(lum<np.percentile(lum,45))].mean(0); o=im.copy(); c=im[Y,Z]; tint=np.array([.80,.90,1.0]); c=c*(1-SHADOW*sh[:,None]*(1.12-.35*tint)); c=c+(np.minimum(dark,c)-c)*(FUZZ*fz)[:,None]
if soft: k_=skin_+.7*grain; k_=k_*(1-.10*np.clip((4-fwd[zone])/10,0,1)[:,None]); k_=k_+(dark-k_)*(.86*hairy_[zone])[:,None]; c[zone]=c[zone]+(k_-c[zone])*hold[:,None]
o[Y,Z]=c; m=np.zeros((n,w_),'f4'); m[Y,Z]=1; o=im+(o-im)*cv2.GaussianBlur(m,(0,0),1.2)[...,None]*m[...,None]
cv2.imwrite(sys.argv[2],o.clip(0,255).astype('u1'),[cv2.IMWRITE_JPEG_QUALITY,95]); print('shadow over',int((sh>.3).sum()),'pixels, fine hairs',int((fz>.4).sum()),'the hair dark',dark[::-1].round())
