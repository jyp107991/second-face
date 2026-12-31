# browgain.py <in> <out> <x0,y0,x1,y1;...> <gain> <under>: a photograph's own thin brows darker: what is darker than the skin round it, gain times as dark, and a soft share (under) of it spread below, as the shorter hairs do
import sys,cv2,numpy as np
a=cv2.imread(sys.argv[1]).astype('f4'); o=a.copy(); g,u=float(sys.argv[4]),float(sys.argv[5]); n=a.shape[0]
for b in sys.argv[3].split(';'):
    x0,y0,x1,y1=map(int,b.split(',')); R=40; Y,X=slice(y0-R,y1+R),slice(x0-R,x1+R); c=a[Y,X]; box=np.zeros(c.shape[:2],'f4'); h,w=y1-y0,x1-x0; box[R:R+h,R:R+w]=1; box=cv2.GaussianBlur(box,(0,0),4)
    sk=cv2.GaussianBlur(c,(0,0),15); lum=c.mean(2); dk=np.clip((sk.mean(2)*1.0-lum)/sk.mean(2),0,1); dk=np.clip(dk-.03,0,1); s=cv2.GaussianBlur(dk,(0,0),2.2); k=np.clip(dk*g+s*u,0,.80)*box; hair=np.array([34.,38,44]); c[:]=c*(1-k[...,None])+hair*k[...,None]; o[Y,X]=c
cv2.imwrite(sys.argv[2],o.clip(0,255).round().astype('u1'),[cv2.IMWRITE_JPEG_QUALITY,96])
