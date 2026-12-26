"""Two painted faults of the bases' head pictures mended (docs/qa/v1.md, V52).

1. The construction men were photographed for a hard hat: over one line all round the head everything is darker by one share, which showed as a hard
   step across a bare forehead. The line is followed (the best smooth path of steps, first on the bald man, where it is plain, then near it on the
   others), the share measured on either side of it and undone, and what is left of the edge itself levelled.
2. cap_Police_Male_04n's long top ended on clipped sides in one line: a barber's fade instead, the clipped hair's shade running out over a hand's breadth.

Works on the pictures as Rocketbox shipped them (commit a938d80f and before): python3 -I head_mends.py <Rocketbox dir> <out dir>
"""
import glob, os, sys
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter as gf, gaussian_filter1d as g1, median_filter, uniform_filter1d as uf

HATS = {'Construction_Male_02': 4, 'Construction_Male_05': 10, 'Construction_Male_06': 10, 'Construction_Male_07': 10, 'Construction_Male_03': 10}
FADE = 'cap_Police_Male_04n'


def pic(root, i): return [x for x in glob.glob(os.path.join(root, i, '*_head_color.*')) if not x.endswith('.meta')][0]
def read(root, i): return np.asarray(Image.open(pic(root, i)).convert('RGB')).astype(np.float32)


def path(L,lo=170,hi=330,w=12,g=3):
    c=np.cumsum(np.pad(L,((1,0),(0,0))),0); up=lambda y:(c[y-g]-c[y-g-w])/w; dn=lambda y:(c[y+g+w]-c[y+g])/w
    E=np.stack([dn(y)-up(y) for y in range(lo,hi)]); E=uf(E,9,axis=1); E=np.clip(E,-.1,.35); n,W=E.shape
    D=E.copy(); K=np.zeros_like(E,int); mv=range(-2,3)
    for x in range(1,W):
        b=np.full(n,-1e9); k=np.zeros(n,int)
        for s in mv:
            q=np.full(n,-1e9); a=np.arange(n)+s; ok=(a>=0)&(a<n); q[ok]=D[a[ok],x-1]-.02*abs(s); m=q>b; b[m]=q[m]; k[m]=a[m]
        D[:,x]=E[:,x]+b; K[:,x]=k
    y=np.zeros(W,int); y[-1]=D[:,-1].argmax()
    for x in range(W-1,0,-1): y[x-1]=K[y[x],x]
    return y+lo,E[y,np.arange(W)]


def near(L,p,r,w=10,g=2,sm=15):
    H,W=L.shape; b=None; o=np.zeros(W); E=[]
    for s in range(-r,r+1):
        y=np.round(p+s).astype(int); up=np.mean([L[y-g-k,np.arange(W)] for k in range(1,w+1)],0); dn=np.mean([L[y+g+k,np.arange(W)] for k in range(1,w+1)],0); E.append(uf(dn-up,sm))
    E=np.clip(np.array(E),-.1,.3); n=len(E); D=E.copy(); K=np.zeros_like(E,int)
    for x in range(1,W):
        c=np.stack([np.concatenate([np.full(1,-1e9),D[:-1,x-1]-.03]),D[:,x-1],np.concatenate([D[1:,x-1]-.03,np.full(1,-1e9)])]); m=c.argmax(0); D[:,x]=E[:,x]+c.max(0); K[:,x]=np.arange(n)+m-1
    s=np.zeros(W,int); s[-1]=D[:,-1].argmax()
    for x in range(W-1,0,-1): s[x-1]=K[s[x],x]
    return p+s-r


def undo(A, p0, r):
    H,W,_=A.shape; x=np.arange(W); s=np.log(A+2); y=g1(near(np.log(A.mean(2)+4),p0,r),2); yi=np.round(y).astype(int)
    a=np.median([s[yi-6-k,x] for k in range(8)],0); b=np.median([s[yi+6+k,x] for k in range(8)],0); g=np.median((b-a)[400:624],0)
    # the share, from skin where the brow is bare and eased to the whole head's beside it
    up=np.median([s[yi-5-k,x] for k in range(8)],0); dn=np.median([s[yi+5+k,x] for k in range(8)],0); st=np.clip(dn-up,g*.55,g*1.45)
    loc=np.stack([g1(median_filter(st[:,c],61,mode='wrap'),25,mode='wrap') for c in range(3)],1)
    w=np.clip((abs(x-511.5)-120)/60,0,1)[:,None]; G=loc*(1-w)+(.5*g+.5*loc)*w
    Y=np.arange(H)[:,None]; m=1/(1+np.exp(np.clip((Y-y[None])/.9,-60,60))); s2=s+m[...,None]*G[None]
    # what is left of the edge itself: the band's own mean along the line, against the straight way from one side to the other
    ds=np.arange(-9,10); B=np.stack([s2[np.clip(yi+d,0,H-1),x] for d in ds]); B=np.stack([g1(B[...,c],18,axis=1,mode='wrap') for c in range(3)],2)
    t=np.linspace(0,1,len(ds))[:,None,None]; base=B[:2].mean(0)*(1-t)+B[-2:].mean(0)*t; R=(B-base)
    for k,d in enumerate(ds): s2[np.clip(yi+d,0,H-1),x]-=R[k]
    return np.clip(np.exp(s2)-2,0,255).astype(np.uint8)


def fade(A):
    L=A.mean(2); H,W=L.shape
    B=gf(L,3); y=np.zeros(W)
    for x in range(W):
        c=B[120:330,x]; dark=np.where(c<62)[0]; dark=dark[dark<108]; y[x]=120+(dark.max() if len(dark) else 0)
    y=g1(median_filter(y,41,mode='wrap'),6,mode='wrap'); side=np.clip((abs(np.arange(W)-511.5)-150)/45,0,1)   # from the temples back, not over the brow
    Y=np.arange(H)[:,None].astype(float); d=Y-y[None]
    r=np.random.default_rng(11); n=gf(r.standard_normal((H,W)),(3.2,.8)); n/=n.std(); m=gf(r.standard_normal((H,W)),(10,14)); m/=m.std()
    s=np.where(d<0,1.,np.exp(-np.maximum(d,0)/52.))*(1+.16*n+.05*m); s=np.clip(s*.86,0,.93)
    s=s*side[None]*np.clip((d+14)/14,0,1)          # the top itself stays as it is
    hair=np.array([38,33,31.]); s2=np.log(A+2); hl=np.log(hair+2); o=np.exp(s2*(1-s[...,None])+hl*s[...,None])-2
    ear=np.clip((Y-332)/14,0,1); o=o*(1-ear[...,None])+A*ear[...,None]
    return np.clip(o,0,255).astype(np.uint8)


def main(root, to):
    A=read(root,'Construction_Male_02'); p0,_=path(np.log(A.mean(2)+4)); p0=(p0+p0[::-1])/2.
    made={i: undo(read(root,i),p0,r) for i,r in HATS.items()}; made[FADE]=fade(read(root,FADE))
    for i,o in made.items():
        f=os.path.join(to,i,os.path.basename(pic(root,i))); os.makedirs(os.path.dirname(f),exist_ok=True)
        Image.fromarray(o).save(f+'.tmp','JPEG',quality=95,subsampling=0); os.replace(f+'.tmp',f); print(f)


if __name__=='__main__': main(*sys.argv[1:3])
