"""clump.py <photograph> <out npz> <x0,y0,x1,y1,row,locks> ...: photographed hair combed straight, for its lights and darks and its colours. The strands' own direction is read
from the picture, lines are followed along it up and down from one row, and the picture is laid out along those lines: across = strand beside strand, down = root to tip.
Each stretch gives so many locks. Out: d = brightness of each lock (log, its broad shading taken off), pal = the hair's colours from dark to light (linear). locktone.py lays them under the drawn strands (CLUMP=)."""
import sys,cv2,numpy as np
from scipy.ndimage import map_coordinates as mc
im=cv2.imread(sys.argv[1])[:,:,::-1].astype('f4')/255
lin=np.where(im<=.04045,im/12.92,((im+.055)/1.055)**2.4).astype('f4'); l=(lin@np.array([.2126,.7152,.0722],'f4')); g=np.log(np.maximum(l,4e-3))
gx,gy=cv2.Sobel(g,cv2.CV_32F,1,0,ksize=5),cv2.Sobel(g,cv2.CV_32F,0,1,ksize=5); b=lambda a:cv2.GaussianBlur(a,(0,0),7); a_,b_,c_=b(gx*gx),b(gx*gy),b(gy*gy)
t=.5*np.arctan2(2*b_,a_-c_)+np.pi/2; vx,vy=np.cos(t),np.sin(t); s=np.where(vy<0,-1,1); vx,vy=vx*s,vy*s      # along the strands, downward
vx,vy=vx*.65+b(vx)*.35,vy*.65+b(vy)*.35; q=np.hypot(vx,vy); vx,vy=vx/q,vy/q; at=lambda a,X,Y,o=1:mc(a,[Y,X],order=o,mode='nearest')
f=lambda a,sx,sy:cv2.GaussianBlur(a.astype('f4'),(0,0),sigmaX=sx,sigmaY=sy); D=[]; C=[]
for a in sys.argv[3:]:
    x0,y0,x1,y1,y,n=[int(v) for v in a.split(',')]; sd=np.arange(x0,x1,.5)
    def walk(sg,m):
        px,py=sd.astype(float).copy(),np.full(len(sd),float(y)); o=[]
        for _ in range(m):
            u,v=at(vx,px,py),at(vy,px,py); mx,my=px+sg*u/2,py+sg*v/2; u,v=at(vx,mx,my),at(vy,mx,my); px,py=px+sg*u,py+sg*v; o.append((px,py))
        return o
    P=np.array(walk(-1,y-y0)[::-1]+[(sd,np.full(len(sd),float(y)))]+walk(1,y1-y)); X,Y=P[:,0],P[:,1]; r=at(g,X,Y,3); d=r-f(r,60,70); d/=d.std(); C.append(np.stack([at(lin[...,k],X[::3,::3],Y[::3,::3]) for k in range(3)],-1).reshape(-1,3))
    D+=[cv2.resize(p.astype('f4'),(192,768),interpolation=cv2.INTER_CUBIC) for p in np.array_split(d,n,1)]
C=np.concatenate(C); o=np.argsort(C@np.array([.2126,.7152,.0722])); o=o[int(len(o)*.01):int(len(o)*.995)]; pal=np.stack([C[q].mean(0) for q in np.array_split(o,256)]); pal=cv2.GaussianBlur(pal[None].astype('f4'),(0,0),3)[0]
np.savez(sys.argv[2],d=np.array(D,'f2'),pal=pal.astype('f4')); print('locks',len(D),'dark, middle, light',(pal[[12,128,243]]**(1/2.2)*255).round().tolist()); cv2.imwrite(sys.argv[2][:-4]+'.jpg',(np.clip(np.concatenate(D,1)*.18+.5,0,1)*255).astype('u1'))
