"""the collar bone's turn forward against the arm's plane round the trunk, each fighter against his own arm ahead (plane 45 to 80), by how high the arm is; the line fitted with each person left out in turn"""
import numpy as np
A=np.load('/tmp/claude-0/s/249632833858/scratchpad/kyo/clav_rows.npy'); W,pro,ele,elev,pl=A[:,0],A[:,1],A[:,2],A[:,3],A[:,4]
for lo,hi in((20,80),(20,55),(55,80)):
    print('raised',lo,hi)
    rel=[]
    for w in np.unique(W):
        m=(W==w)&(elev>=lo)&(elev<hi); b=m&(pl>=45)&(pl<80)
        if b.sum()<30: continue
        base=np.median(pro[b]); 
        for a,c in((60,70),(70,80),(80,90),(90,100),(100,110),(110,125)):
            k=m&(pl>=a)&(pl<c)
            if k.sum()>=5: rel.append((w,(a+c)/2,np.median(pro[k])-base,k.sum(),np.median(pl[k])))
    rel=np.array(rel)
    for x in np.unique(rel[:,1]): v=rel[rel[:,1]==x]; print('  plane %5.1f: %2d people, their middles: middle %.1f (from %.1f to %.1f), readings %d'%(x,len(v),np.median(v[:,2]),v[:,2].min(),v[:,2].max(),v[:,3].sum()))
    # the line from where it starts: least squares over people's middles of slope*max(0,plane-start)
    def fit(r):
        best=None
        for st in range(50,101,2):
            x=np.maximum(0,r[:,4]-st); s=(x*r[:,2]).sum()/max(1e-9,(x*x).sum()); e=((r[:,2]-s*x)**2).sum()
            if best is None or e<best[0]: best=(e,st,s)
        return best
    if len(rel): 
        b=fit(rel); print('  line: from %d deg, %.2f deg a deg, rms %.1f'%(b[1],b[2],np.sqrt(b[0]/len(rel))),'at 100: %.1f'%(b[2]*max(0,100-b[1])),'| one left out: at 100',' '.join('%.1f'%(lambda q:q[2]*max(0,100-q[1]))(fit(rel[rel[:,0]!=w])) for w in np.unique(rel[:,0])))
