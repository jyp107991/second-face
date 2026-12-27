"""clav3's speeds, only while that arm is quiet (its elbow slower against the trunk than a bound): how fast a collar bone comes forward or goes back when the arm holds rather than strikes"""
import sys,glob,numpy as np
sys.path.insert(0,'/home/user/second-face/tools/qa/calibration'); sys.dont_write_bytecode=True
import karate as K
def unit(v): return v/np.linalg.norm(v,axis=-1,keepdims=True)
A=[];E=[]
for f in sorted(glob.glob(sys.argv[1]+'/*.c3d')):
    p,n=K.take(f); cl,st,c7,t10=(p(q) for q in('CLAV','STRN','C7','T10')); up=unit((cl+c7)/2-(st+t10)/2); fw=(cl+st)/2-(c7+t10)/2; fw=unit(fw-(fw*up).sum(-1,keepdims=True)*up); rt=np.cross(fw,up)
    for s,sg in(('L',-1),('R',1)):
        try: el=p(s+'HUO')
        except (ValueError,KeyError): continue
        v=p(s+'SHO')-cl; a=np.degrees(np.unwrap(np.arctan2((v*fw).sum(-1),sg*(v*rt).sum(-1)))); a=np.convolve(a,np.ones(5)/5,'valid')
        w=el-cl; L=np.stack([np.convolve((w*b).sum(-1),np.ones(5)/5,'valid') for b in(rt,fw,up)],-1); A.append(np.abs(np.diff(a))*60); E.append(np.linalg.norm(np.diff(L,axis=0),axis=-1)*60)
A=np.concatenate(A);E=np.concatenate(E); ok=np.isfinite(A)&np.isfinite(E); A,E=A[ok],E[ok]
print('elbow against the trunk, m/s: p50 %.2f p90 %.2f p98 %.2f'%tuple(np.percentile(E,(50,90,98))))
for lo,hi in((0,.1),(.1,.25),(.25,.5),(.5,1),(1,9)):
    k=(E>=lo)&(E<hi); print('elbow %.2f to %.2f m/s: %6d readings; collar deg/s p50 %.0f p90 %.0f p98 %.0f p99.9 %.0f'%(lo,hi,k.sum(),*np.percentile(A[k],(50,90,98,99.9))))
