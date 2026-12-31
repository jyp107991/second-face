# colq.py -- <p.fbx> : the body's points behind the neck: which are taken for skin, which the scarf copies whole (so the body's own are not drawn), and how many triangles that hides that the scarf does not lie over
import sys,os
src=open('/tmp/claude-0/s/249632833858/scratchpad/hw/scarfer.py').read().split('kept=[]\n')[0]
a0=sys.argv[sys.argv.index('--')+1:]; sys.argv=[*sys.argv[:sys.argv.index('--')+1],a0[0],'x','tuck','ffffff']
exec(src)
key=lambda p:tuple(np.round(p*1e4).astype(int)); openp=set(); 
K=[[keep(x) for x in c] for c in tri]
for c,k in zip(tri,K):
    if not all(k): openp|={key(x[0]) for x in c}
def nrm(c): n=np.cross(c[1][0]-c[0][0],c[2][0]-c[0][0]); return n/(np.linalg.norm(n)+1e-9)
hid=[];coll=[]
for c,k in zip(tri,K):
    m=np.mean([x[0] for x in c],0)
    if not(m[2]<NZ and abs(m[0])<.09 and Nk-.06<m[1]<NT): continue
    whole=[kk and key(x[0]) not in openp for x,kk in zip(c,k)]
    coll.append((m,sum(x[2] for x in c),sum(k),sum(whole),nrm(c)))
import collections
print('back of neck: triangles',len(coll),'by (points of skin, points kept, points whole):',sorted(collections.Counter((q[1],q[2],q[3]) for q in coll).items()))
# distance from the neck's own axis: a triangle of skin farther out than its neighbours is a collar's inside
far=[(np.hypot(q[0][0],q[0][2]-(NZ+(HZ-NZ)*(q[0][1]-Nk)/(NT-Nk))),q) for q in coll if q[2]==3]
print('kept: distance from the axis cm, quantiles',np.round(np.quantile([f[0] for f in far],[0,.1,.25,.5,.75,.9,1])*100,1)); print('neck',np.round(Nk,3),'head',np.round(NT,3))
for f,q in sorted(far,key=lambda t:-t[0])[:12]: print(np.round(f*100,1),'at',np.round(q[0],3),'normal back',np.round(-q[4][2],2),'whole',q[3])
