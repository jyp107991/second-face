"""ridges.py <own body's folder> [...]: the library's locs (Sports_Male_03's) are photographed so dark that in the game's light their ridges vanish and the front hangs as smooth
lobes (V222). The photograph's own light and dark is kept and spread to what black hair measures (ridges near L* 20, the gaps near 4), and the ridges are written into the head's
normal map, which is flat there. Nothing is drawn. Once per head: a folder done before is left (its mean tells)."""
import sys,glob,os,numpy as np
from PIL import Image
from scipy import ndimage as nd
A=os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../../../unity/Assets/SecondFace/Game/Resources/Ageing'))+'/'
G=nd.gaussian_filter; BASE=np.array([37.,32.,28.5])
def spread(C,w):
    k=C.shape[0]/1024; l=G(C[...,:3].mean(2),.7*k); m=(w>.5).astype(float); low=G(l*m,12*k)/np.maximum(G(m,12*k),1e-3); r=np.clip(l/np.maximum(low,2.),0,2.4)
    hue=C[...,:3]/np.maximum(C[...,:3].mean(2,keepdims=True),4.); hue=.3*hue.clip(.7,1.35)+.7
    out=C.copy(); out[...,:3]=C[...,:3]*(1-w[...,None])+(BASE*hue*(r**1.35)[...,None]).clip(0,120)*w[...,None]; return out,r
for d in sys.argv[1:]:
    i=os.path.basename(d.rstrip('/')); own=glob.glob(d+'/*_hair_color.png')
    if own:      # (lifted: shell and strips in one picture)
        for f in own:
            C=np.asarray(Image.open(f),float); a=C[...,3]>128
            if C[a][:,:3].mean()>22: print('done before',i); continue
            out,_=spread(C,np.ones(C.shape[:2])); Image.fromarray(out.clip(0,255).astype(np.uint8)).save(f,optimize=True); print('RIDGES',i,C[a][:,:3].mean().round(1),'to',out[a][:,:3].mean().round(1))
        continue
    f=glob.glob(d+'/*_head_color.jpg')[0]; C=np.asarray(Image.open(f).convert('RGB'),float); n=C.shape[0]; k=n/1024; yy,xx=np.mgrid[0:n,0:n]/k
    M=np.asarray(Image.open(A+i+'.png').convert('RGB').resize((n,n),1),float)[...,0]/255; e=((xx-512)/246)**2+((yy-461)/317)**2; dark=np.clip((62-G(C.mean(2),1.5*k))/22,0,1)      # (the scalp's hair, not brows and beard)
    w=G(np.clip(M*1.6,0,1)*dark*np.clip((e-.62)/.2,0,1),1.2*k); s=w>.9
    if C[s].mean()>22: print('done before',i); continue
    out,r=spread(C,w); Image.fromarray(out.clip(0,255).astype(np.uint8)).save(f,quality=95,subsampling=0); print('RIDGES',i,C[s].mean().round(1),'to',out[s].mean().round(1),f'{s.mean():.3f} of the picture')
    f=glob.glob(d+'/*_head_normal.jpg')[0]; N=np.asarray(Image.open(f).convert('RGB'),float)/127.5-1; q=N.shape[0]; R=lambda x:np.asarray(Image.fromarray(x.astype(np.float32)).resize((q,q),2)); h=G(R(np.clip(r,0,1.6)),.8*q/512); W=R(w)[...,None]
    x=-nd.sobel(h,1)/8*3.2; y=nd.sobel(h,0)/8*3.2; T=np.stack([N[...,0]+x,N[...,1]+y,np.maximum(N[...,2],.2)],2); T/=np.linalg.norm(T,axis=2,keepdims=True)
    Image.fromarray(((N*(1-W)+T*W)*127.5+127.5).clip(0,255).astype(np.uint8)).save(f,quality=95,subsampling=0)
    for f in glob.glob(d+'/*_opacity_color.png'):
        C=np.asarray(Image.open(f),float); a=C[...,3]>128; out,_=spread(C,np.ones(C.shape[:2])); Image.fromarray(out.clip(0,255).astype(np.uint8)).save(f,optimize=True); print('  strips',C[a][:,:3].mean().round(1),'to',out[a][:,:3].mean().round(1))
