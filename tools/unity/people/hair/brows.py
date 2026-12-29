"""brows.py <base head texture> <toned head texture> [...more toned copies]: the brows of a head whose skin was toned. The skin step keeps hair as photographed and leaves
a rim of the old skin round each brow, so a brow on a deeper skin came out pale (seen 2026-12-29). Here every point of a brow is as much darker than the skin about it as it is
in the photograph, on the new skin."""
import sys,numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter as G
yy,xx=np.mgrid[0:1024,0:1024].astype(np.float32)
def seg(ax,ay,bx,by,w,s):
    dx,dy=bx-ax,by-ay; t=np.clip(((xx-ax)*dx+(yy-ay)*dy)/(dx*dx+dy*dy),0,1); d=np.hypot(xx-ax-t*dx,yy-ay-t*dy); return 1/(1+np.exp(np.clip((d-w)/s*4,-40,40)))
Z=np.zeros((1024,1024),np.float32)
for m in (1,-1):
    X=lambda x:512+m*(x-512); Z=np.maximum(Z,np.maximum(seg(X(380),284,X(432),250,26,7),seg(X(432),250,X(496),262,26,7)))
def load(p):
    im=Image.open(p).convert('RGB'); s=im.size; a=np.asarray(im.resize((1024,1024),1) if s!=(1024,1024) else im,np.float32)/255; return a**2.2,s
def field(a):    # the skin about the brow, as if the brow were not there
    w=(1-np.clip(Z*1.6,0,1)); 
    w=w*(yy<330)*(1-np.clip(sum(np.exp(-(((xx-(512+m*68))/52)**2+((yy-295)/20)**2)) for m in(1,-1))*1.5,0,1)); l=a@np.array([.21,.72,.07],np.float32); m=np.median(l[200:240,470:554]); w=w*np.clip((l/m-.45)/.2,0,1)+1e-4   # (nor the eye, nor hair at the temples)
    return np.stack([G(a[...,k]*w,22) for k in range(3)],-1)/G(w,22)[...,None]
def mend(base,outs,deep=1.1):
    b,_=load(base); r=np.clip(b/np.maximum(field(b),1e-4),.05,1.25)
    for o in outs:
        a,s=load(o); n=np.clip(field(a)*r**deep,0,1); c=a*(1-Z[...,None])+n*Z[...,None]; c8=(np.clip(c,0,1)**(1/2.2)*255+.5).astype(np.uint8)
        if s!=(1024,1024):   # (laid into the larger picture by its change alone)
            big=np.asarray(Image.open(o).convert('RGB'),np.float32); d=np.stack([np.asarray(Image.fromarray((c[...,k]**(1/2.2)-a[...,k]**(1/2.2)).astype(np.float32)).resize(s,1)) for k in range(3)],-1)*255; c8=np.clip(big+d+.5,0,255).astype(np.uint8)
        Image.fromarray(c8).save(o,quality=95,subsampling=0)
if __name__=='__main__': mend(sys.argv[1],sys.argv[2:],1.35 if '/kW' in sys.argv[1] else 1.1)
