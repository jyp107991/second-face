"""ball.py <seed> <out npz> : the puff as cards over a dark core. uv in the tuft picture (4 x 4 tiles, the middle two rows used)"""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); WORK=os.environ['HAIR_WORK']+'/'; HAIR=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+'/'
import sys,numpy as np
import groom
rng=np.random.default_rng(int(sys.argv[1])); TIE=np.array([0,143,92.]); AX=np.array([0,.72,.69]); AX/=np.linalg.norm(AX); R=np.array([66.,63.,54.]); cen=TIE+AX*R[2]*.86; U=np.array([1.,0,0]); Vv=np.cross(AX,U)
M=np.stack([U,Vv,AX]); lp=[(rng.normal(size=3)*k,rng.uniform(0,6),a) for k,a in ((2.2,.045),(3.5,.04),(6,.028))]
def rad(d): return 1+sum(a*np.sin(d@w+p) for w,p,a in lp)
def surf(d,s=1.): return cen+((d*R*(rad(d)*s)[...,None])@M)
VV,FF,UU,NN=[],[],[],[]; nv=0
def add(P,uv,N,nu,nw):
    global nv
    k=len(P); VV.append(P.reshape(-1,3)); UU.append(np.broadcast_to(uv,P.shape[:-1]+(2,)).reshape(-1,2)); NN.append(N.reshape(-1,3)); i=np.arange((nu-1)*nw).reshape(nu-1,nw)[:,:nw-1].ravel(); f=np.r_[np.c_[i,i+1,i+nw+1],np.c_[i,i+nw+1,i+nw]]; FF.append((f[None]+(np.arange(k)*nu*nw)[:,None,None]+nv).reshape(-1,3)); nv+=k*nu*nw
def frame(d,roll): 
    a=np.cross(d,np.where(np.abs(d[:,2:3])<.9,[[0,0,1.]],[[1.,0,0]])); a/=np.linalg.norm(a,axis=1,keepdims=True); b=np.cross(d,a); c,s=np.cos(roll)[:,None],np.sin(roll)[:,None]; return a*c+b*s,-a*s+b*c
CL=np.array([[0,704],[320,704],[640,704],[704,0]]); TU=np.array([[704,320],[704,512]])     # left, top (pixels)
def tile(k,row,x,y):
    if row: a=CL[k%4]; w,h_=320,320
    else: a=TU[k%2]; w,h_=320,192
    X=(a[:,0][:,None,None]+x*w)/1024; return np.stack([X,np.broadcast_to(1-(a[:,1][:,None,None]+(1-y)*h_)/1024,X.shape)],-1)          # row 1 clumps from above, row 0 from the side
def world(v): return v@M
# clumps laid on the ball
def clumps(n,size,s0,s1,dome):
    """scales on the ball: every one follows its surface at a height of its own, so that only curls cross curls"""
    d=groom.fib(int(n*1.10)); d=d+rng.normal(0,.045,d.shape); d/=np.linalg.norm(d,axis=1,keepdims=True); d=d[d[:,2]>-.88]; n=len(d); a,b=frame(d,rng.uniform(0,6.28,n)); g=np.linspace(-1,1,4); y,x=np.meshgrid(g,g,indexing='ij'); h=size*rng.uniform(.88,1.18,n)[:,None,None,None]/2
    q=d[:,None,None]+(a[:,None,None]*x[...,None]+b[:,None,None]*y[...,None])*h/R; q/=np.linalg.norm(q,axis=-1,keepdims=True); s=rng.permutation(np.linspace(s0,s1,n))[:,None,None]; r2=np.minimum(x**2+y**2,1.6)
    P=q*R*(rad(q)*s)[...,None]+q*(dome*(1-r2))[...,None]; add(cen+P@M,tile(rng.integers(0,4,n),1,(x*.88+1)/2,(y*.88+1)/2),q@M,4,4)
def tufts(n,L,Wd,s,tilt):
    d=groom.fib(int(n*1.12)); d=d+rng.normal(0,.09,d.shape); d/=np.linalg.norm(d,axis=1,keepdims=True); d=d[d[:,2]>-.8]; n=len(d); a,b=frame(d,rng.uniform(0,6.28,n)); tl=np.radians(rng.uniform(*tilt,n))[:,None]; up=d*np.cos(tl)+b*np.sin(tl); g=np.linspace(0,1,3); y,x=np.meshgrid(g,np.linspace(-1,1,3),indexing='ij'); sz=rng.uniform(.8,1.2,n)[:,None,None,None]
    base=d*R*(rad(d)*s)[:,None]; P=base[:,None,None]+up[:,None,None]*(y[...,None]*L*sz)+a[:,None,None]*(x[...,None]*Wd/2*sz)-d[:,None,None]*(x**2)[...,None]*2.5; q=P/R; N=q/np.linalg.norm(q,axis=-1,keepdims=True)
    k_=rng.integers(0,2,n); add(cen+P@M,tile(k_,0,(x*.96+1)/2,.04+.94*y),N@M,3,3); add((cen+P@M)[:,:,::-1],tile(k_,0,(x*.96+1)/2,.04+.94*y)[:,:,::-1],(N@M)[:,:,::-1],3,3)      # both sides: the game draws a face from its front alone
# the core: a plain dark ball, its picture the middle of a clump
nu,nw=11,19; ph=np.linspace(.02,np.pi-.02,nu); th=np.linspace(0,2*np.pi,nw); PH,TH=np.meshgrid(ph,th,indexing='ij'); d=np.stack([np.sin(PH)*np.cos(TH),np.sin(PH)*np.sin(TH),np.cos(PH)],-1); add(surf(d,.85)[None],np.stack([(160+34*np.sin(TH*3))/1024,1-(864+34*np.cos(PH*5))/1024],-1)[None],(d@M)[None],nu,nw); core=len(FF[0])
clumps(60,50,.85,.90,2.); clumps(104,38,.90,.97,3.); tufts(170,14,34,.93,(0,42)); tufts(56,18,30,.93,(0,30))
V=np.concatenate(VV); np.savez(sys.argv[2],V=V,F=np.concatenate(FF),uv=np.concatenate(UU),N=np.concatenate(NN)); print('faces',sum(map(len,FF)),'size',np.ptp(V,axis=0).round())
