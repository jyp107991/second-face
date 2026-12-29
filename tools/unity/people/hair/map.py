"""map.py <hair npz> <head texture> <out png> [threshold]: where a head of the library that has no map wears its hair: darker than the skin round it, above and behind the face, in one piece"""
import sys,numpy as np
from PIL import Image
from scipy import ndimage as nd
import runpy
a=sys.argv; h=np.load(a[1]); n=512; th=float(a[4]) if len(a)>4 else .5
m=[str(x).split('.')[0] for x in h['mats']]; i=next(k for k,x in enumerate(m) if x.endswith('_head')); s=h['mi']==i; P=h['P'][h['T'][s]]; U=h['UV'][s]%1.0000001; o=np.full((n,n,3),np.nan)
for p,u in zip(P,U):
    x=u[:,0]*(n-1); y=(1-u[:,1])*(n-1); x0,x1,y0,y1=int(x.min()),int(np.ceil(x.max())),int(y.min()),int(np.ceil(y.max()))
    if x1-x0>n*.4 or y1-y0>n*.4: continue
    gx,gy=np.meshgrid(np.arange(x0,min(n,x1+1)),np.arange(y0,min(n,y1+1))); d=(y[1]-y[2])*(x[0]-x[2])+(x[2]-x[1])*(y[0]-y[2])
    if abs(d)<1e-9: continue
    l0=((y[1]-y[2])*(gx-x[2])+(x[2]-x[1])*(gy-y[2]))/d; l1=((y[2]-y[0])*(gx-x[2])+(x[0]-x[2])*(gy-y[2]))/d; l2=1-l0-l1; q=(l0>-.05)&(l1>-.05)&(l2>-.05); o[gy[q],gx[q]]=l0[q][:,None]*p[0]+l1[q][:,None]*p[1]+l2[q][:,None]*p[2]
C=np.asarray(Image.open(a[2]).convert('RGB').resize((n,n),1),float); L=C@[.2126,.7152,.0722]; X,Y,Z=[np.nan_to_num(o[...,k],nan=v) for k,v in ((0,0),(1,-99),(2,-999))]
ch=(Z<-14)&(Z>-45)&(np.abs(X)>28)&(np.abs(X)<55)&(Y<25); sk=np.median(L[ch]); top=(Z>75)|((Y>95)&(Z>-20)); hr=np.median(L[top]); t=np.clip((sk-L)/max(sk-hr,8),0,1.2); t=nd.gaussian_filter(t,1.2)
where=(Z>30)|((Y>28)&(Z>-130))|(np.abs(X)>72); g=(t>th)&where; g=nd.binary_closing(g,iterations=3)&where; lb,k=nd.label(g); z=nd.sum(g,lb,range(1,k+1)); g=np.isin(lb,[i+1 for i,q in enumerate(z) if q>.05*max(z)]); g=nd.binary_fill_holes(g)
Image.fromarray((np.dstack([np.clip(nd.gaussian_filter(g*1.,1.),0,1)*255,np.zeros((n,n,2))])).astype(np.uint8)).resize((256,256),1).save(a[3]); print(a[3],'skin',round(sk),'hair',round(hr),'share',round(float(g.mean()),2))
