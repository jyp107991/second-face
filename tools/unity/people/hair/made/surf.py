"""surf.py <own head.npz> <the other's head.npz> <the other's picture> <out.jpg> [the other's relief, out]: another head's photograph laid out for one's own, point by point on the surface (both dumped by
dump.py; both stand in the frame of their eyes). For a head that has the other's very shape: skin_of.py alone fits the flat pictures by eyes, nostrils and mouth, and what lies between them goes askew (own_F8's
arched brows became straight ones that fell towards the nose: a scowl). Its output goes into skin_of.py in the other photograph's place. Prints how far apart the two surfaces lie."""
import sys,numpy as np,cv2
from scipy.spatial import cKDTree
A,B=[np.load(p) for p in sys.argv[1:3]]; N=1024
def pts(H,step):      # the points of the head's own material, thick on the surface: place, uv, facing
    T=H['T'][H['mi']==1]; U=H['UV'][H['mi']==1]; P=H['P']; X=P[T]; n=np.cross(X[:,1]-X[:,0],X[:,2]-X[:,0]); L=np.linalg.norm(n,axis=1); n/=np.maximum(L,1e-9)[:,None]; return T,U,X,n,L/2
def raster(H):      # for each texel of the picture: where it is on the head
    T,U,X,n,_=pts(H,0); W=np.full((N,N,3),np.nan,'f4'); F=np.zeros((N,N,3),'f4'); q=np.stack([U[...,0]*N-.5,(1-U[...,1])*N-.5],-1)
    for i in range(len(T)):
        a,b,c=q[i]; x0,y0=np.floor(q[i].min(0)).astype(int); x1,y1=np.ceil(q[i].max(0)).astype(int); x0,y0=max(x0,0),max(y0,0); x1,y1=min(x1,N-1),min(y1,N-1)
        if x1<x0 or y1<y0: continue
        d=(b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1])
        if abs(d)<1e-9: continue
        x,y=np.meshgrid(np.arange(x0,x1+1),np.arange(y0,y1+1)); u=((x-a[0])*(c[1]-a[1])-(c[0]-a[0])*(y-a[1]))/d; v=((b[0]-a[0])*(y-a[1])-(x-a[0])*(b[1]-a[1]))/d; k=(u>=-.02)&(v>=-.02)&(u+v<=1.02)
        W[y[k],x[k]]=X[i,0]+u[k][:,None]*(X[i,1]-X[i,0])+v[k][:,None]*(X[i,2]-X[i,0]); F[y[k],x[k]]=n[i]
    return W,F
Wa,Fa=raster(A); Wb,Fb=raster(B); f=lambda W:np.isfinite(W[...,0])&(W[...,1]<45)&(np.abs(W[...,0])<75)&(W[...,2]>-125)&(W[...,2]<75); ka,kb=f(Wa),f(Wb)
t=cKDTree(np.c_[Wb[kb],Fb[kb]*3]); d,j=t.query(np.c_[Wa[ka],Fa[ka]*3],k=4,workers=-1); w=1/np.maximum(d,.02)**2; w/=w.sum(1,keepdims=True); yb,xb=np.nonzero(kb); mx=np.zeros((N,N),'f4'); my=mx.copy(); far=np.ptp(xb[j],1)+np.ptp(yb[j],1)>12; w[far]=[1,0,0,0]
mx[ka]=(xb[j]*w).sum(1); my[ka]=(yb[j]*w).sum(1); m=ka.astype('u1'); s=np.abs(Wa[ka][:,0])<45; print('SURF apart by mm: middle',np.percentile(d[:,0],[50,90,99]).round(2),'| moved by texels',np.percentile(np.hypot(mx[ka]-np.nonzero(ka)[1],my[ka]-np.nonzero(ka)[0])[s],[50,90,99]).round(1))
# what found the inside of the mouth or the far side of a lid lies out of line with all round it: it goes the way of its neighbours
yy,xx=np.mgrid[0:N,0:N].astype('f4'); dx,dy=np.where(m>0,mx-xx,0).astype('f4'),np.where(m>0,my-yy,0).astype('f4'); c=[cv2.medianBlur(np.clip(v,-60,60).astype('f4'),5) for v in (dx,dy)]; big=[cv2.medianBlur((np.clip(v,-60,60)+128).round().astype('u1'),41).astype('f4')-128 for v in c]
odd=cv2.dilate(((np.hypot(dx-big[0],dy-big[1])>7)&(m>0)&(np.abs(xx-512)<170)&(yy>200)&(yy<480)).astype('u1'),np.ones((5,5))); hold=(m>0)&(odd==0); h=cv2.GaussianBlur(hold.astype('f4'),(0,0),5)+1e-6; dx,dy=[np.where(odd>0,cv2.GaussianBlur(np.where(hold,v,0).astype('f4'),(0,0),5)/h,v) for v in (dx,dy)]; mx,my=xx+dx,yy+dy; print('SURF out of line:',int(odd.sum()),'texels')
q_=Wa[ka]; e_=np.linalg.norm(Wb[kb][j[:,0]]-q_,axis=1); print('SURF apart by mm (half of it, nine tenths):',{n:np.percentile(e_[k],[50,90]).round(2).tolist() for n,k in dict(eyes=(np.abs(np.abs(q_[:,0])-31)<20)&(np.abs(q_[:,2])<14),brows=(np.abs(np.abs(q_[:,0])-31)<24)&(q_[:,2]>14)&(q_[:,2]<34),nose=(np.abs(q_[:,0])<20)&(q_[:,2]<-20)&(q_[:,2]>-50),mouth=(np.abs(q_[:,0])<30)&(q_[:,2]<-55)&(q_[:,2]>-85),chin=(np.abs(q_[:,0])<30)&(q_[:,2]<-85)&(q_[:,2]>-115)).items()})
g=lambda z:cv2.GaussianBlur(z*m,(0,0),1.5)/np.maximum(cv2.GaussianBlur(m.astype('f4'),(0,0),1.5),1e-3); mx=np.where(m>0,g(mx),0); my=np.where(m>0,g(my),0)
for p,o in zip(sys.argv[3::2],sys.argv[4::2]):
    b=cv2.imread(p); b=cv2.resize(b,(N,N),interpolation=cv2.INTER_AREA) if b.shape[0]!=N else b; q=cv2.remap(b,mx.astype('f4'),my.astype('f4'),cv2.INTER_CUBIC,borderMode=cv2.BORDER_REPLICATE); q=np.where(m[...,None]>0,q,b); cv2.imwrite(o,q,[cv2.IMWRITE_JPEG_QUALITY,97,cv2.IMWRITE_JPEG_SAMPLING_FACTOR,cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444])
