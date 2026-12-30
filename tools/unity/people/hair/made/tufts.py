"""tufts.py <seed> <out>: eight tiles of real coils, four clumps seen from above, and two lengths of the soft outline (fine coils standing side by side along a line, the ends of a length meeting) (tile 44 mm)"""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); WORK=os.environ['HAIR_WORK']+'/'; HAIR=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+'/'
import sys,numpy as np
import groom
rng=np.random.default_rng(int(sys.argv[1])); Ps,Ns,Rs=[],[],[]; W=44.
for i in range(4):
    n=74; d=groom.fib(n*2); d=d[d[:,2]>.02][:n]; d=d+rng.normal(0,.13,d.shape); d/=np.linalg.norm(d,axis=1,keepdims=True); n=len(d); q=rng.uniform(0,6.28,n); st=np.stack([np.cos(q)*3.5,np.sin(q)*3.5,0*q],1)
    end=d*np.array([18.,18.,20.])*(rng.uniform(.62,1.04,n)[:,None]); m=90; t=np.linspace(0,1,m)[None,:,None]; mid=st*1.2+np.array([0,0,11.])+end*.25; C=(1-t)**2*st[:,None]+2*t*(1-t)*mid[:,None]+t*t*end[:,None]+groom.noise1(n,m,5,rng)*1.5*t
    parts=groom.coil(C,13,rng.uniform(1.25,2.0,n),rng.uniform(3.0,4.6,n),rng,spread=.22,loose=.16,frizz=.16,phase=.17); P,N,R=groom.flat(parts,.10,.05)
    top=P+np.array([(i-1.5)*W,W/2,0])
    Ps+= [top]; Ns+=[N]; Rs+=[R]
for i in range(2):
    n=330; x0=np.sort(rng.uniform(-W/2-3,W/2+3,n)); u=2*np.pi*x0/W; cl=.62+.20*np.sin(3*u+i*2.1)+.13*np.sin(7*u+i)+.08*np.sin(13*u+2*i); ln=(6+13*cl)*rng.uniform(.45,1.08,n)**.8; tl=rng.normal(0,.38,n); m=80; t=np.linspace(0,1,m)[None,:,None]; st=np.stack([x0,0*x0-1.,rng.uniform(-4,4,n)],1); dr=np.stack([np.sin(tl),np.cos(tl),rng.normal(0,.25,n)],1); C=st[:,None]+dr[:,None]*ln[:,None,None]*t+groom.noise1(n,m,5,rng)*1.3*t
    P,N,R=groom.flat(groom.coil(C,8,rng.uniform(.8,1.5,n),rng.uniform(2.6,4.0,n),rng,spread=.25,loose=.2,frizz=.28,phase=.22),.075,.03); P=P.reshape(-1,3); own=np.repeat(np.arange(len(N)),N); 
    keep=np.abs(P[:,0])<W/2-.1; first=np.r_[0,np.cumsum(N)[:-1]]; ok=np.minimum.reduceat(keep.astype(int),first)>0; k_=ok[own]; Ps+=[P[k_]*[1,1,1]+np.array([(i-1.5)*W,-W+1.,0])]; Ns+=[N[ok]]; Rs+=[R[k_]]
np.savez(sys.argv[2],P=np.concatenate(Ps).astype('f4'),N=np.concatenate(Ns),R=np.concatenate(Rs).astype('f4'),half=2*W); print(sum(map(len,Ns)),'strands')
