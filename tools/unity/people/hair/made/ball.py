"""ball.py <seed> <out npz> : the puff as cards over a dark core. uv in the tuft picture (4 x 4 tiles, the middle two rows used)"""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); WORK=os.environ['HAIR_WORK']+'/'; HAIR=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+'/'
import sys,numpy as np
import groom
rng=np.random.default_rng(int(sys.argv[1])); TIE=np.array([0,143,92.]); AX=np.array([0,.72,.69]); AX/=np.linalg.norm(AX); R=np.array([69.,64.,50.]); cen=TIE+AX*R[2]*.62; U=np.array([1.,0,0]); Vv=np.cross(AX,U)
M=np.stack([U,Vv,AX]); lp=[(rng.normal(size=3)*k,rng.uniform(0,6),a) for k,a in ((1.7,.065),(3.1,.055),(5.5,.04),(9.,.022))]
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
    d=groom.fib(int(n*1.12)); d=d+rng.normal(0,.09,d.shape); d/=np.linalg.norm(d,axis=1,keepdims=True); d=d[d[:,2]>-.8]; n=len(d); a,b=frame(d,rng.uniform(0,6.28,n)); tl=np.radians(rng.uniform(*tilt,n))[:,None]; up=d*np.cos(tl)+b*np.sin(tl); y,x=np.meshgrid(np.linspace(0,1,2),np.linspace(-1,1,5),indexing='ij'); sz=rng.uniform(.8,1.2,n)[:,None,None,None]
    base=d*R*(rad(d)*s)[:,None]; arch=.16+.84*(1-np.abs(x)**2.4); P=base[:,None,None]+up[:,None,None]*((y*arch)[...,None]*L*sz)+a[:,None,None]*(x[...,None]*Wd/2*sz)-d[:,None,None]*(x**2)[...,None]*4.; q=P/R; N=q/np.linalg.norm(q,axis=-1,keepdims=True)
    k_=rng.integers(0,2,n); add(cen+P@M,tile(k_,0,(x*.96+1)/2,.04+.94*y),N@M,2,5); add((cen+P@M)[:,:,::-1],tile(k_,0,(x*.96+1)/2,.04+.94*y)[:,:,::-1],(N@M)[:,:,::-1],2,5)      # both sides: the game draws a face from its front alone
def ribbons(m,L,s,seg=24):
    """the soft outline: rings right round the ball, each a length of fine coils that runs on without a break, standing out of it; from every side some of them make the edge"""
    ax_=groom.fib(2*m)[:m]; ax_=ax_+rng.normal(0,.12,ax_.shape); ax_/=np.linalg.norm(ax_,axis=1,keepdims=True)
    for k_ in range(m):
        a,b=frame(ax_[k_:k_+1],rng.uniform(0,6.28,1)); w=np.linspace(0,2*np.pi,seg+1); off=rng.uniform(-.55,.55); c0,s0=np.cos(off),np.sin(off); d=ax_[k_]*s0+c0*(np.cos(w)[:,None]*a+np.sin(w)[:,None]*b); L_=L*rng.uniform(.8,1.15)*(1+.28*np.sin(3*w+rng.uniform(0,6))+.18*np.sin(5*w+rng.uniform(0,6))); lean=ax_[k_]*np.tan(rng.choice([-1,1])*rng.uniform(.35,.95)); y=np.array([-.05,.45,1.])
        P=(d*R*(rad(d)*s)[:,None])[None]+(d+lean)[None]/np.linalg.norm(d+lean,axis=1)[None,:,None]*(y[:,None]*L_[None])[...,None]; q=P/R; N=q/np.linalg.norm(q,axis=-1,keepdims=True); tiles=max(2,round(2*np.pi*c0*62/44/2)*2); x=np.abs(((w/(2*np.pi)*tiles+1)%2)-1); X=np.broadcast_to(.01+.98*x,(3,seg+1)); t_=tile(np.array([k_%2]),0,X,np.broadcast_to(np.array([.03,.45,.97])[:,None],X.shape))
        for o_ in (1,-1): add((cen+P@M)[None][:,:,::o_],t_[:,:,::o_],(N@M)[None][:,:,::o_],3,seg+1)      # both sides: the game draws a face from its front alone
# the core: a closed ball of curls, every patch the thick middle of a clump, so that a gap between the scales shows curls and never a hole
nu,nw=13,21; ph=np.linspace(.02,np.pi-.02,nu); th=np.linspace(0,2*np.pi,nw)
def core(s):
    A,B=np.meshgrid(np.arange(nu-1),np.arange(nw-1),indexing='ij'); A,B=A.ravel(),B.ravel(); i=np.stack([np.stack([A,B],-1),np.stack([A,B+1],-1),np.stack([A+1,B],-1),np.stack([A+1,B+1],-1)],1).reshape(-1,2,2,2)
    PH,TH=ph[i[...,0]],th[i[...,1]]; d=np.stack([np.sin(PH)*np.cos(TH),np.sin(PH)*np.sin(TH),np.cos(PH)],-1); n=len(d); k=rng.integers(0,4,n); w=np.maximum(np.sin(PH),.15)
    x=(i[...,1]-B[:,None,None]-.5)*2*w; y=(i[...,0]-A[:,None,None]-.5)*2; add(surf(d,s),tile(k,1,.5+.18*x,.5+.18*y),d@M,2,2)
core(.915); core=len(FF[0])
clumps(120,38,.93,1.0,3.); tufts(120,13,36,.94,(0,40)); ribbons(6,13,.955)
V=np.concatenate(VV); np.savez(sys.argv[2],V=V,F=np.concatenate(FF),uv=np.concatenate(UU),N=np.concatenate(NN)); print('faces',sum(map(len,FF)),'size',np.ptp(V,axis=0).round())
