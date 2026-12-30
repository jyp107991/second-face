"""skin_of.py <head photograph> <another woman's photograph> <out.jpg> [share of her own tone, 0..1]: her face in the skin of another photograph of the library.
For a head whose own photograph has the fringe painted into the brows and hair down the cheeks (Business_Female_03): in the game heavy brows and sideburns, a man's face on a woman's skull.
The library's women share one layout; what is left between two photographs (a few pixels) is taken out by the eyes, the nostrils and the mouth. Tone: brought to her own neck's, so the neck and the body stay hers."""
import sys,numpy as np
from PIL import Image
from scipy import ndimage as nd
from scipy.interpolate import RBFInterpolator
N=1024; a,b=[np.asarray(Image.open(p).convert('RGB').resize((N,N),Image.LANCZOS),float)/255 for p in sys.argv[1:3]]; keep=float(sys.argv[4]) if len(sys.argv)>4 else 1.
def blob(m,box):
    x0,y0,x1,y1=box; q=np.zeros((N,N),bool); q[y0:y1,x0:x1]=m[y0:y1,x0:x1]; l,n=nd.label(nd.binary_opening(q)); s=nd.sum(q,l,range(1,n+1)); l=l==1+int(np.argmax(s)); y,x=np.nonzero(l); return x,y
def marks(i):
    L=i.mean(2); red=i[...,0]-i[...,1]; o=[]
    for box in ((390,255,495,325),(530,255,635,325)):                                 # the holes of the eyes: dark red
        x,y=blob((L<.36)&(red>.08),box); o+=[(x.min(),y[x==x.min()].mean()),(x.max(),y[x==x.max()].mean()),(x.mean(),y.min()),(x.mean(),y.max())]
    for box in ((470,335,512,385),(512,335,556,385)): x,y=blob(L<.22,box); o+=[(x.mean(),y.mean())]      # nostrils
    m=nd.gaussian_filter(red-.35*i[...,1],1.5); w=m[395:455,455:570]; x,y=blob(m>w.min()+.62*(w.max()-w.min()),(440,385,585,465)); o+=[(x.min(),y[x==x.min()].mean()),(x.max(),y[x==x.max()].mean()),(x.mean(),y.min()),(x.mean(),y.max())]
    return np.array(o)
A,B=marks(a),marks(b); d=B-A; print('SKIN marks: apart by',np.round(np.abs(d).mean(0),1),'px, at most',np.round(np.abs(d).max(),1))
R=np.array([(x,y) for x in (250,512,774) for y in (150,560)]+[(230,330),(794,330)]); f=RBFInterpolator(np.r_[A,R],np.r_[d,np.zeros((len(R),2))],kernel='thin_plate_spline',smoothing=20.)
g=np.stack(np.meshgrid(np.arange(0,N,8),np.arange(0,N,8)),-1); D=f(g.reshape(-1,2).astype(float)).reshape(*g.shape[:2],2); D=np.stack([nd.zoom(D[...,k],8,order=1)[:N,:N] for k in (0,1)],-1); D=np.clip(D,-14,14)
if __import__('os').environ.get('LAID'): D=D*0      # LAID=1: the other photograph has been laid on this very head by surf.py, and is taken as it lies
yy,xx=np.mgrid[:N,:N].astype(float); w=np.stack([nd.map_coordinates(b[...,k],[yy+D[...,1],xx+D[...,0]],order=1,mode='nearest') for k in range(3)],-1)
# only the middle of the other face: brows, eyes, nose, cheeks, mouth, chin. (Female_Adult_06 was photographed in a scarf: its edge runs down the temples, light within and brown without.) Temples, jaw and forehead stay the head's own
hw=np.interp(yy[:,0],[200,250,300,360,420,470,505],[70,112,136,126,108,92,70])[:,None]; q=np.clip((hw-np.abs(xx-512))/42,0,1)*np.clip((yy-205)/45,0,1)*np.clip((512-yy)/40,0,1); m=q*q*(3-2*q)
if __import__('os').environ.get('WHOLE'): m=np.ones_like(m)      # WHOLE=1: the other photograph altogether, ears, neck, eyes and teeth too, in its own tone: for a body that is photographed with that very woman (own_F6 on f153)
lin=lambda v:np.clip(v,0,1)**2.2; G=lambda v,s:nd.gaussian_filter(v,s)
# the light of the face is the head's own, the detail the other photograph's (that one is lit in the middle and brown at its edges: worn as it is, a mask): each is divided by its own soft light, read off bare skin only
def soft(i,s=26):
    L=i.mean(2); near=G(L,9); q=((L>.62*nd.median_filter(L[::4,::4],31).repeat(4,0).repeat(4,1))&(i[...,0]-i[...,1]>.03)&(i[...,0]-i[...,1]<.34)&(L>.2)).astype(float); q=nd.binary_erosion(q>0,iterations=3).astype(float)
    q[372:462,430:596]=0; q[232:330,370:654]=0; l=lin(i); d=G(q,s)+1e-4; return np.stack([G(l[...,k]*q,s)/d for k in range(3)],-1),np.clip(G(q,s)*4,0,1)
A0,ca=soft(a); W0,cw=soft(w); k=np.clip(A0/np.maximum(W0,1e-3),.3,2.2); flat=np.median(k[300:470,400:624].reshape(-1,3),0); c=(ca*cw)[...,None]; k=k*c+flat*(1-c); k=flat*(1-keep)+k*keep; print('SKIN tone x',np.round(flat,2))
k=np.ones_like(k) if __import__('os').environ.get('WHOLE') else k; o=lin(a)*(1-m[...,None])+lin(w)*k*m[...,None]
# painted jewels: studs in the lobes, a chain on the neck
from scipy.ndimage import median_filter as mf
for x0,y0,x1,y1,r in () if __import__('os').environ.get('WHOLE') else ((240,375,300,440,23),(724,375,784,440,23),(150,600,874,800,15)):
    s=o[y0:y1,x0:x1]; z=np.stack([mf(s[...,j],r) for j in range(3)],-1); h=np.abs(s-z).mean(2)>.018; h=G(nd.binary_dilation(h,iterations=3).astype(float),1.5)[...,None]; o[y0:y1,x0:x1]=s*(1-h)+z*h
Image.fromarray((np.clip(o,0,1)**(1/2.2)*255+.5).astype('uint8')).save(sys.argv[3],quality=95,subsampling=0)
# NORMAL=<her head's relief>,<the other's>,<out>: the relief goes with the photograph, or the old brows stand above the new ones as a pale smear (own_F8)
import os
if os.environ.get('NORMAL'):
    na,nb,no=os.environ['NORMAL'].split(','); na,nb=[np.asarray(Image.open(p).convert('RGB').resize((N,N),Image.LANCZOS),float)/127.5-1 for p in (na,nb)]
    nb=np.stack([nd.map_coordinates(nb[...,k],[yy+D[...,1],xx+D[...,0]],order=1,mode='nearest') for k in range(3)],-1); v=na*(1-m[...,None])+nb*m[...,None]; v/=np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1e-3)
    Image.fromarray(((v+1)*127.5+.5).clip(0,255).astype('uint8')).save(no,quality=94,subsampling=0); print('SKIN relief too')
