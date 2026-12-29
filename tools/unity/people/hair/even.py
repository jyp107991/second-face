"""even.py <head colour jpg> [...]: a stain in the middle of a forehead (soot in the library's own photograph, which stands out once the hairline above it is another's clean one) takes the tone
of the forehead round it; the skin's own fine grain stays.
even.py --cheeks <head colour jpg> [...]: a whole forehead that kept the tone of the head its hairline came from takes the tone of the person's own cheeks, from the brows up to the hair"""
import sys,numpy as np
from PIL import Image
from scipy import ndimage as nd
def cheeks(f):
    C=np.asarray(Image.open(f).convert('RGB'),float); n=C.shape[0]; k=n/1024; yy,xx=np.mgrid[0:n,0:n]/k; G=lambda x,s:nd.gaussian_filter(x,s*k)
    to=np.median(C[(yy>318)&(yy<372)&(np.abs(np.abs(xx-512)-105)<38)],0)
    box=(yy<262)&(yy>95)&(np.abs(xx-512)<200); red=G(C[...,0]-C[...,2],2); lum=G(C.mean(2),2); mid=(yy>190)&(yy<225)&(np.abs(xx-512)<70)      # skin: as red, and near as light, as the middle of the forehead
    skin=box&(red>.55*np.median(red[mid]))&(lum>.68*np.median(lum[mid])); lab,_=nd.label(skin); skin=lab==np.bincount(lab[mid&skin]).argmax()
    m=skin.astype(float); low=np.stack([G(C[...,c]*m,11)/np.maximum(G(m,11),1e-3) for c in range(3)],2)
    w=np.clip(nd.distance_transform_edt(skin)/(9*k),0,1)*np.clip((250-yy)/45,0,1); w=G(w*w*(3-2*w),2)*skin
    Image.fromarray((C+(to-low)*w[...,None]*.85).clip(0,255).astype(np.uint8)).save(f,quality=95,subsampling=0); print('CHEEKS',f,np.median(C[mid],0).round(),'to',to.round())
if sys.argv[1]=='--cheeks':
    for f in sys.argv[2:]: cheeks(f)
    sys.exit()
for f in sys.argv[1:]:
    C=np.asarray(Image.open(f).convert('RGB'),float); n=C.shape[0]; k=n/1024; yy,xx=np.mgrid[0:n,0:n]/k; G=lambda x,s:nd.gaussian_filter(x,s*k)
    d=np.hypot((xx-512)/112,(yy-212)/42); w=np.clip((1.1-d)/.4,0,1); w=w*w*(3-2*w); brow=236+20*np.clip(1-np.abs(xx-512)/34,0,1); w*=np.clip((brow-yy)/8,0,1)      # (down to the brows, lower between them)
    to=np.median(C[(np.abs(xx-512)<80)&(yy>150)&(yy<172)],0); low=np.stack([G(C[...,c],9) for c in range(3)],2); out=C*(1-w[...,None])+np.clip(C-low,-14,14)*w[...,None]+to*w[...,None]
    Image.fromarray(out.clip(0,255).astype(np.uint8)).save(f,quality=95,subsampling=0); print('EVEN',f,to.round())
