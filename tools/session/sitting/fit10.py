# the pitch of each head in the side pictures against its file's own pose: the head's outline turned and scaled onto the picture's
import sys,json,numpy as np
S='/tmp/claude-0/s/249632833858/scratchpad'; sys.path[:0]=[S,S+'/head5']
import fbx; from seen import line,P; from multiprocessing import Pool
R='/home/user/second-face/unity/Assets/SecondFace/People/Rocketbox/'; D=S+'/dl/runs/S10N'
LM=json.load(open(S+'/head5/lm.json'))
def pts(i):
    m=max((x for x in fbx.meshes(f'{R}{i}/{i}.fbx') if len(x['mats'])>=2),key=lambda x:len(x['T']))
    V=m['V'].astype(float); T,M=m['T'],m['M']; n=[x.split('_')[-1] for x in m['mats']]; t=T[M==n.index('head')]
    a=V[t]; out=[]
    for u in np.linspace(0,1,8):
        for (p,q) in((0,1),(1,2),(2,0)): out.append(a[:,p]*(1-u)+a[:,q]*u)
    Q=np.concatenate(out); e=LM[i]['eye']; Q=Q[(np.abs(Q[:,0])<2.5)&(Q[:,1]<2)]
    return np.stack([-(Q[:,1]-e[1]),Q[:,2]-e[2]],1)      # ahead, up, from the eye
def fit(i):
    Q=pts(i); r=[]
    for v in('stool','chair'):
        for s in('side1','side5'):
            top,ex=line(f'{D}/seen_sit10_{v}_{i}_{s}.jpg'); y=np.arange(len(ex)); best=(9e9,)
            for sc in np.arange(2.1,3.7,0.1):                       # px a cm
                for a in np.arange(-20,30,1.0):
                    c,d=np.cos(np.radians(a)),np.sin(np.radians(a)); X=(Q[:,0]*c-Q[:,1]*d)*sc; Z=(Q[:,0]*d+Q[:,1]*c)*sc   # + a: face up
                    lo=int(-8*sc); hi=int(2.5*sc); b=np.round(Z).astype(int); k=(b>=lo)&(b<=hi); pr=np.full(hi-lo+1,-1e9); np.maximum.at(pr,b[k]-lo,X[k])
                    pr=pr[::-1]                                       # from up to down
                    for y0 in range(20,50):                          # the eye's row under the crown
                        z=ex[y0-hi:y0-lo+1].astype(float) if y0-hi>=0 and y0-lo+1<=len(ex) else None
                        if z is None: continue
                        e=z-pr; e-=np.median(e); q=np.minimum(np.abs(e),3).mean()
                        if q<best[0]: best=(q,a,sc,y0)
            r.append((v,s)+tuple(round(float(x),2) for x in best))
    return i,r
if __name__=='__main__':
    with Pool(4) as p:
        for i,r in p.imap(fit,P): print(i[:20].ljust(20),' | '.join(f'{v[0]}{s[-1]} {a:+.0f}° (off {q}, {sc} px, {y})' for v,s,q,a,sc,y in r))
