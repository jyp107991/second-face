"""tufts.py <seed> <out>: eight tiles of real coils, four clumps seen from above and the same four from the side (tile 44 mm)"""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); WORK=os.environ['HAIR_WORK']+'/'; HAIR=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+'/'
import sys,numpy as np
import groom
rng=np.random.default_rng(int(sys.argv[1])); Ps,Ns,Rs=[],[],[]; W=44.
for i in range(4):
    n=74; d=groom.fib(n*2); d=d[d[:,2]>.02][:n]; d=d+rng.normal(0,.13,d.shape); d/=np.linalg.norm(d,axis=1,keepdims=True); n=len(d); q=rng.uniform(0,6.28,n); st=np.stack([np.cos(q)*3.5,np.sin(q)*3.5,0*q],1)
    end=d*np.array([18.,18.,20.])*(rng.uniform(.62,1.04,n)[:,None]); m=90; t=np.linspace(0,1,m)[None,:,None]; mid=st*1.2+np.array([0,0,11.])+end*.25; C=(1-t)**2*st[:,None]+2*t*(1-t)*mid[:,None]+t*t*end[:,None]+groom.noise1(n,m,5,rng)*1.5*t
    parts=groom.coil(C,13,rng.uniform(1.25,2.0,n),rng.uniform(3.0,4.6,n),rng,spread=.22,loose=.16,frizz=.16,phase=.17); P,N,R=groom.flat(parts,.10,.05)
    top=P+np.array([(i-1.5)*W,W/2,0]); side=np.stack([P[:,0],P[:,2]-19.,-P[:,1]+20],1)+np.array([(i-1.5)*W,-W/2,0])
    # from the side only the near half is wanted
    Ps+= [top,side]; Ns+=[N,N]; Rs+=[R,R]
np.savez(sys.argv[2],P=np.concatenate(Ps).astype('f4'),N=np.concatenate(Ns),R=np.concatenate(Rs).astype('f4'),half=2*W); print(sum(map(len,Ns)),'strands')
