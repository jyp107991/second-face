"""even.py <head colour jpg> [...]: a stain in the middle of a forehead (soot in the library's own photograph, which stands out once the hairline above it is another's clean one) takes the tone
of the forehead round it; the skin's own fine grain stays"""
import sys,numpy as np
from PIL import Image
from scipy import ndimage as nd
for f in sys.argv[1:]:
    C=np.asarray(Image.open(f).convert('RGB'),float); n=C.shape[0]; k=n/1024; yy,xx=np.mgrid[0:n,0:n]/k; G=lambda x,s:nd.gaussian_filter(x,s*k)
    d=np.hypot((xx-512)/112,(yy-212)/42); w=np.clip((1.1-d)/.4,0,1); w=w*w*(3-2*w); brow=236+20*np.clip(1-np.abs(xx-512)/34,0,1); w*=np.clip((brow-yy)/8,0,1)      # (down to the brows, lower between them)
    to=np.median(C[(np.abs(xx-512)<80)&(yy>150)&(yy<172)],0); low=np.stack([G(C[...,c],9) for c in range(3)],2); out=C*(1-w[...,None])+np.clip(C-low,-14,14)*w[...,None]+to*w[...,None]
    Image.fromarray(out.clip(0,255).astype(np.uint8)).save(f,quality=95,subsampling=0); print('EVEN',f,to.round())
