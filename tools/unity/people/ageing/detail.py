"""The years in the skin, from Rocketbox's own older people in the textures' shared layout: an older face's fine detail (log of its
colour less its blur: lines, folds, spots; and its normal map's slopes the same way) less the mean of the young of its sex, so what every
face has (nostrils, lids, the mouth's line) cancels and what the years add is left; nothing on the brows, lashes, lips, eyes
and hair. Written as arrays (work/detail_<sex>.npz) and looked at (out/detail.jpg)."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import *; from scipy.ndimage import gaussian_filter as G, zoom
os.makedirs(A+'work',exist_ok=True)
S1,S2=18.0,9.0     # the blur the detail is counted from: colour (px of 1024), slopes (px of 512)
YOUNG=32
def hp(n):
    l=np.log(lin(tex(n))+.004); return l-np.stack([G(l[...,c],S1) for c in range(3)],-1)
def slopes(n):
    t=tex(n,'head_normal')*2-1; z=np.maximum(t[...,2],.3); s=np.stack([t[...,0]/z,t[...,1]/z],-1); return s-np.stack([G(s[...,c],S2) for c in range(2)],-1)
yy,xx=np.mgrid[0:1024,0:1024].astype(np.float32)
def ell(cx,cy,rx,ry,soft): return np.clip((1-np.sqrt(((xx-cx)/rx)**2+((yy-cy)/ry)**2))/soft+1,0,1)   # 1 inside, falling to 0 by `soft` of the radius
def seg(ax,ay,bx,by,r,soft):
    vx,vy=bx-ax,by-ay; t=np.clip(((xx-ax)*vx+(yy-ay)*vy)/(vx*vx+vy*vy),0,1); d=np.hypot(xx-ax-t*vx,yy-ay-t*vy); return np.clip((r-d)/soft+1,0,1)
if __name__=='__main__':
    # where detail may go: the face's skin, not its hair, brows, eyes, nostrils or lips
    face=ell(512,392,215,185,.18)
    no=np.zeros_like(face)
    for m in (1,-1):
        X=lambda x:512+m*(x-512)
        no=np.maximum(no,ell(X(445),310,32,14,.45))                      # the eye's opening and lashes
        no=np.maximum(no,seg(X(408),276,X(440),262,11,9)); no=np.maximum(no,seg(X(440),262,X(478),270,11,9))     # the brow
        no=np.maximum(no,ell(X(497),382,12,8,.6))                        # the nostril
    no=np.maximum(no,ell(512,428,56,17,.35))                             # the lips
    mask=np.clip(face-no,0,1); mask=G(mask,2.0)
    Image.fromarray((mask*255).astype(np.uint8)).save(A+'work/mask.png')
    for sex,male in (('m',True),('f',False)):
        young=[n for n in P if P[n]['male']==male and P[n]['age']<=YOUNG and not n.startswith(('cap_','rel_'))]
        yc=np.mean([hp(n) for n in young],0); yn=np.mean([slopes(n) for n in young],0)
        np.savez_compressed(A+f'work/young_{sex}.npz',c=yc.astype(np.float16),n=yn.astype(np.float16)); print(sex,'young',len(young))
    ims=[]
    for d in ('Business_Male_07','Male_Adult_03','Construction_Male_02','Male_Adult_14','Business_Male_04','Business_Female_02'):
        Y=np.load(A+('work/young_m.npz' if P[d]['male'] else 'work/young_f.npz'))
        c=(hp(d)-Y['c'])*mask[...,None]; n=(slopes(d)-Y['n'])*mask[::2,::2,None]
        print(d,'rms of the lines, log lum',float(np.sqrt((c.mean(-1)[mask>.5]**2).mean()).round(4)),'slopes',float(np.sqrt((n[mask[::2,::2]>.5]**2).mean()).round(4)))
        a=np.clip(.5+c*1.6,0,1)[190:620,290:734]; b=np.clip(.5+np.concatenate([n,np.zeros(n.shape[:2]+(1,))],-1)*1.6,0,1); b=b[95:310,145:367].repeat(2,0).repeat(2,1)
        ims.append(np.concatenate([a,b],0))
    Image.fromarray((np.concatenate(ims,1)*255).astype(np.uint8)).resize((1998,645),Image.LANCZOS).save(A+'out/detail.jpg',quality=90)
