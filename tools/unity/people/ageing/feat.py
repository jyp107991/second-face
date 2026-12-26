"""The aged faces' measured features (tools/unity/people/rocketbox_features.py, mm on the mesh): does the change stay inside the library's
own spread for the sex, and is the aged head still nearest its own young self in those features (each in the library's spread)?"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bake import *; from rocketbox_features import Face; import warnings; warnings.filterwarnings('ignore')
J=json.load(open(TOOLS+'data/rocketbox_features.json')); F={}; bad={}
for n in SELECT:
    h=np.load(A+'heads/'+n+'.npz'); V=h['V'].astype(float)*1000
    try: f=Face(V,h['ht'])
    except Exception as e: print('no landmarks',n,e); continue
    m={0:f.measures()}
    for y in (19,41):
        W=V.copy()
        for k,w in keys(n,y).items():
            if 'key_'+k in h.files: W+=w*h['key_'+k]*1000
        m[y]=f.measures(W)
    F[n]=m
ft=[k for k in next(iter(F.values()))[0] if k not in ('eye_spacing','eye_size')]; D={s:J['sexes'][s]['features'] for s in 'fm'}; out={}
print('feature: change at +19, +41 (mm, median), heads whose aged value is past the library\'s ends and further than their own was (over 1.05 mm)')
for k in ft:
    a=[];o=[]
    for n,m in F.items():
        s='m' if P[n]['male'] else 'f'; q=D[s].get(k); 
        if q is None: continue
        d=[m[y][k]-m[0][k] for y in (19,41)]; a.append(d); lo,hi=q['lo'],q['hi']
        for y in (19,41):
            v=m[y][k]
            if abs(d[0 if y==19 else 1]-np.nanmedian([F[z][y][k]-F[z][0][k] for z in F if P[z]['male']==P[n]['male']]))>4: continue   # (a landmark that jumped)
            past=max(v-max(hi,m[0][k]),min(lo,m[0][k])-v)
            if past>1.05: o.append((n,y,round(float(past),1)))
    if a: a=np.array(a); print(f'{k:18s} {np.nanmedian(a[:,0]):+.1f} {np.nanmedian(a[:,1]):+.1f}   range {D["m"][k]["lo"]:.0f}..{D["m"][k]["hi"]:.0f} m, {D["f"][k]["lo"]:.0f}..{D["f"][k]["hi"]:.0f} f;  past: {len([x for x in o if x[1]==19])} at +19, {len([x for x in o if x[1]==41])} at +41', sorted(o,key=lambda x:-x[2])[:4])
vec=lambda n,y:np.array([(F[n][y][k])/max((D['m' if P[n]['male'] else 'f'][k]['hi']-D['m' if P[n]['male'] else 'f'][k]['lo'])/3.29,1e-3) for k in ft if k in D['m'] and k in D['f']])
dist=lambda a,b:float(np.sqrt(np.nanmean((a-b)**2)))
R=[]; hit={19:0,41:0}
for n in F:
    oth=[m for m in F if m!=n and P[m]['male']==P[n]['male'] and dist(vec(m,0),vec(n,0))>.05]; mn=min((dist(vec(m,0),vec(n,0)),m) for m in oth); s={y:dist(vec(n,0),vec(n,y)) for y in (19,41)}; R.append([mn[0]/s[19],mn[0]/s[41]])
    for y in s: hit[y]+=min(dist(vec(m,0),vec(n,y)) for m in oth)>s[y]
    print(f'{n}: own aged self {s[19]:.2f} {s[41]:.2f}; nearest other {mn[0]:.2f} ({mn[1]})')
R=np.array(R); print('of',len(F),': nearest its own young self',hit,'; nearest other over own: +19 median %.2f min %.2f, +41 median %.2f min %.2f'%(np.median(R[:,0]),R[:,0].min(),np.median(R[:,1]),R[:,1].min()))
