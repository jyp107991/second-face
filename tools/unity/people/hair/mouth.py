"""mouth.py <head texture>...: the inside of a mouth in its own shade. A scan with lips not quite shut shows its teeth as bright specks along the lip line,
since the game's light does not know they lie behind the lips. All the library's heads keep the mouth in one corner of the texture; it is darkened there, once."""
import sys, numpy as np, cv2
from PIL import Image
for p in sys.argv[1:]:
    im=np.asarray(Image.open(p).convert('RGB'),float); h,w=im.shape[:2]; m=np.zeros((h,w),np.float32); m[int(.602*h):,:int(.196*w)]=1; m=cv2.GaussianBlur(m,(0,0),w/512.)[...,None]
    a=im[int(.62*h):,:int(.18*w)]; top=np.percentile(a.max(2),99)
    skin=np.median(im[int(.33*h):int(.39*h),int(.39*w):int(.43*w)].max(2)); to=min(62,.42*skin)   # (on a dark face one shade for all still read as a light line)
    if top<to*1.5: print('dark already',p); continue
    Image.fromarray((im*(1-m)+im*m*(to/top)).astype(np.uint8)).save(p,quality=93); print('shaded',p,int(top),int(to))
