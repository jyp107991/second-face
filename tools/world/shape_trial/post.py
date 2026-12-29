# glow round what is bright, as the phone does it in one pass; colour strength
import os,sys,numpy as np
from PIL import Image,ImageFilter
D=os.environ['OUT'].rstrip('/')+'/'
for a in sys.argv[1:]:
    n,k,s=(a.split(':')+['.35','1.1'])[:3]; im=Image.open(D+n+'.jpg').convert('RGB'); x=np.asarray(im,np.float32)/255; l=x.max(2,keepdims=True); b=x*np.clip((l-.78)/.22,0,1); B=lambda r:np.asarray(Image.fromarray((np.clip(b,0,1)*255).astype('uint8')).filter(ImageFilter.GaussianBlur(r)),np.float32)/255
    y=1-(1-x)*(1-np.clip(float(k)*(B(5)+B(16)+B(40)*.8),0,.9)); g=y.mean(2,keepdims=True); y=np.clip(g+(y-g)*float(s),0,1); Image.fromarray((y*255).astype('uint8')).save(D+n+'_p.jpg',quality=92)
