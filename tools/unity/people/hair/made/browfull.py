# browfull.py <in> <out> <x0,y0,x1,y1;...> <up px> <strength> : a plucked, drawn brow grown back: its own dark line is laid again above itself in fine slanting strokes, thinner towards the tail
import sys,cv2,numpy as np
a=cv2.imread(sys.argv[1]).astype('f4'); o=a.copy(); up,g=float(sys.argv[4]),float(sys.argv[5]); rng=np.random.default_rng(7)
for q,b in enumerate(sys.argv[3].split(';')):
    x0,y0,x1,y1=map(int,b.split(',')); R=24; Y,X=slice(y0-R,y1+R),slice(x0-R,x1+R); c=a[Y,X]; h,w=c.shape[:2]; sk=cv2.GaussianBlur(c,(0,0),13); dk=np.clip(1-c.mean(2)/sk.mean(2)-.05,0,1); box=np.zeros((h,w),'f4'); box[R:h-R,R:w-R]=1; dk*=cv2.GaussianBlur(box,(0,0),3)
    col=dk.max(0); on=np.where(col>.12)[0]; mid=(dk*np.arange(h)[:,None]).sum(0)/np.maximum(dk.sum(0),1e-3); f=np.polyfit(on,mid[on],3,w=col[on]); u=np.linspace(0,1,len(on)); inner=on[::-1] if q==0 else on     # u=0 at the nose
    K=4; ink=np.zeros((h*K,w*K),'f4'); n=int(len(on)*3.2)
    for i in range(n):
        t=rng.uniform(0,1)**1.05; x=inner[min(int(t*len(on)),len(on)-1)]+rng.uniform(-.5,.5); fat=np.interp(t,[0,.12,.55,1],[.55,1,.9,.25]); v=rng.uniform(-.55,.95)*up*fat; y=np.polyval(f,x)-v+1.; out=-1 if q==0 else 1; ang=np.radians(np.interp(t,[0,.3,1],[62,30,6])+rng.normal(0,9)); l=rng.uniform(5,9)*np.interp(t,[0,.2,1],[.8,1,.8])
        p=np.array([x,y]); e=p+l*np.array([out*np.cos(ang),-np.sin(ang)*(.75 if v<.4*up else .2)]); m=np.zeros_like(ink); cv2.line(m,tuple(int(k*K) for k in p),tuple(int(k*K) for k in e),1.,2,cv2.LINE_AA); ink=1-(1-ink)*(1-m*rng.uniform(.25,.6)*g)
    k=cv2.GaussianBlur(cv2.resize(ink,(w,h),interpolation=cv2.INTER_AREA),(0,0),.55); k=np.clip(k,0,.82); o[Y,X]=c*(1-k[...,None])+np.array([30.,36,46])*k[...,None]
cv2.imwrite(sys.argv[2],np.clip(o,0,255).astype('u1'),[1,95])
