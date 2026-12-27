"""how fast the collar bone comes forward and goes back (deg/s), at 60 readings a second smoothed over 5: 56 takes of 14 fighters; breastbone and spine for the trunk's frame"""
import sys,glob,numpy as np
sys.path.insert(0,'/home/user/second-face/tools/qa/calibration'); sys.dont_write_bytecode=True
import karate as K
def unit(v): return v/np.linalg.norm(v,axis=-1,keepdims=True)
A=[]
for f in sorted(glob.glob(sys.argv[1]+'/*.c3d')):
    p,n=K.take(f); cl,st,c7,t10=(p(q) for q in('CLAV','STRN','C7','T10')); up=unit((cl+c7)/2-(st+t10)/2); fw=(cl+st)/2-(c7+t10)/2; fw=unit(fw-(fw*up).sum(-1,keepdims=True)*up); rt=np.cross(fw,up)
    for s,sg in(('L',-1),('R',1)):
        v=p(s+'SHO')-cl; a=np.degrees(np.unwrap(np.arctan2((v*fw).sum(-1),sg*(v*rt).sum(-1)))); a=np.convolve(a,np.ones(5)/5,'valid'); A.append(np.abs(np.diff(a))*60)
A=np.concatenate(A); print(len(A),'readings; deg/s p50 %.0f p90 %.0f p98 %.0f p99.9 %.0f'%tuple(np.percentile(A,(50,90,98,99.9))))
