"""edge.py <head picture> <hair map> <out>: a close-cropped head whose hair ends in one hard line (the kept men's: the hair under their helmets was laid on in November with a razor's edge)
gets the edge short hair has: over a few millimetres it thins out through stubble in the person's own skin, and the line wanders a little. Nothing new is drawn: the
hair and the skin on either side are carried over the edge from the same photograph, and a grain as fine as the hairs decides which of them shows."""
import sys,zlib,numpy as np,cv2
from scipy import ndimage as nd
f,hm,out=sys.argv[1:4]; C=cv2.imread(f); N=C.shape[0]; k=N/1024; lab=cv2.cvtColor(C.astype(np.float32)/255,cv2.COLOR_BGR2LAB); red=cv2.resize(cv2.imread(hm)[...,2].astype(np.float32)/255,(N,N),interpolation=cv2.INTER_CUBIC)
# the line itself, found in the picture and not in the coarse map: darker than half way from hair to skin, near the map's edge
L=cv2.GaussianBlur(lab[...,0],(0,0),2*k); core=nd.binary_erosion(red>.5,iterations=int(14*k)); far=~nd.binary_dilation(red>.5,iterations=int(14*k)); face=np.zeros((N,N),bool); face[int(.1*N):int(.27*N),int(.2*N):int(.8*N)]=True; face[int(.1*N):int(.36*N),int(.305*N):int(.695*N)]=True      # (the brow and the temples; never the ears)
near=lambda m,s:cv2.GaussianBlur(np.where(m,L,0).astype(np.float32),(0,0),s)/np.maximum(cv2.GaussianBlur(m.astype(np.float32),(0,0),s),1e-3)
hl,sl=near(core,40*k),near(far&face,40*k); hair=np.where(nd.binary_dilation(red>.5,iterations=int(14*k))&~core,L<(hl*.5+sl*.5),red>.5); hair=nd.binary_opening(nd.binary_closing(hair,iterations=int(2*k)),iterations=int(2*k)); hair=cv2.GaussianBlur(hair.astype(np.float32),(0,0),11*k)>.5      # (no corners)
d=nd.distance_transform_edt(hair)-nd.distance_transform_edt(~hair); rng=np.random.default_rng(zlib.crc32(f.split('/')[-2].encode()))
n=lambda s:(lambda a:(a-a.mean())/a.std())(cv2.GaussianBlur(rng.standard_normal((N,N)).astype(np.float32),(0,0),s*k))
W=15*k; w=np.clip((d+2.5*k*n(22)+1.5*k*n(7)+3*k)/W*.5+.5,0,1); w=w*w*(3-2*w); a=np.clip(w+(.17*n(.75)+.06*n(1.8))*4*w*(1-w),0,1)
def carry(ok):    # the picture on one side of the line, carried past it by its mirror image (its own grain, not a smear)
    i=nd.distance_transform_edt(~ok,return_distances=False,return_indices=True); y,x=np.mgrid[:N,:N]; my=np.clip(2*i[0]-y,0,N-1); mx=np.clip(2*i[1]-x,0,N-1); g=ok[my,mx]; q=C[np.where(g,my,i[0]),np.where(g,mx,i[1])].astype(np.float32); return np.where(ok[...,None],C,q)
H=carry(d>5*k); K=carry(d<-5*k); K=np.where((d>-5*k)[...,None],K*.55+cv2.GaussianBlur(K.astype(np.float32),(0,0),3*k)*.45,K); m=(np.clip((1.5*W+10*k-np.abs(d))/(8*k),0,1)*cv2.GaussianBlur(face.astype(np.float32),(0,0),7*k))[...,None]
o=H*a[...,None]+K*(1-a[...,None]); cv2.imwrite(out,np.clip(o*m+C*(1-m),0,255).astype(np.uint8),[1,95]); print('EDGE',f.split('/')[-2],'share of the picture',round(float((m>.5).mean()),3))
