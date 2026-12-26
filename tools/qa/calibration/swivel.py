"""How fast a real fighter's elbow swings round the line from shoulder to wrist (degrees a second), 60 frames a second."""
import collections, glob, os, re, sys
import numpy as np
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); import karate as K
def unit(v): return v/np.linalg.norm(v,axis=-1,keepdims=True)
A=collections.defaultdict(list)
for p in sorted(glob.glob(sys.argv[1]+'/*.c3d')):
    who=re.search(r'B\d{4}',p)[0]; point,n=K.take(p)
    for s in 'LR':
        a,b,c=point(s+'CLO'),point(s+'HUO'),point(s+'RAO'); ax=unit(c-a); e=(b-a)-np.sum((b-a)*ax,-1,keepdims=True)*ax; off=np.linalg.norm(e,axis=-1); e=unit(e)
        x0,x1=ax[:-1],ax[1:]; v=np.cross(x0,x1); d=np.sum(x0*x1,-1,keepdims=True); t=e[:-1]*d+np.cross(v,e[:-1])+v*np.sum(v*e[:-1],-1,keepdims=True)/(1+d)
        w=np.degrees(np.arctan2(np.sum(np.cross(t,e[1:])*x1,-1),np.sum(t*e[1:],-1)))*60
        h=K.speed(c)[1:]; ok=(off[1:]>0.05)&(off[:-1]>0.05); A[who].append(np.stack([np.abs(w),h,off[1:]*100],-1)[ok])
X=np.concatenate([np.concatenate(v) for v in A.values()])
for name,m in (('all',X[:,1]>=0),('hand under 0.5 m/s',X[:,1]<.5),('0.5 to 2',(X[:,1]>=.5)&(X[:,1]<2)),('over 2',X[:,1]>=2)):
    v=X[m,0]; print(f"{name:20s} n {len(v):6d}  p50 {np.percentile(v,50):6.0f}  p90 {np.percentile(v,90):6.0f}  p98 {np.percentile(v,98):6.0f}  p99.9 {np.percentile(v,99.9):6.0f}  max {v.max():6.0f}")
print('a person, p98 over all:',sorted(int(np.percentile(np.concatenate(v)[:,0],98)) for v in A.values()))
