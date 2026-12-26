"""What each shape does to the measured features (rocketbox_features.py), mm for the whole of the shape, by sex: work/effect.npz."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bake import *; from rocketbox_features import Face; import warnings; warnings.filterwarnings('ignore')
E={}; ft=None
for n in SELECT:
    h=np.load(A+'heads/'+n+'.npz'); V=h['V'].astype(float)*1000; f=Face(V,h['ht']); b=f.measures(); ft=list(b)
    for k in (q[4:] for q in h.files if q.startswith('key_')):
        m=f.measures(V+h['key_'+k]*1000*.5); E.setdefault(k,{'m':[],'f':[]})['m' if P[n]['male'] else 'f'].append([(m[q]-b[q])*2 for q in ft])
np.savez(A+'work/effect.npz',ft=np.array(ft),**{k+'|'+s:np.array(v[s]) for k,v in E.items() for s in 'mf'})
for k in E:
    print(k)
    for s in 'mf':
        a=np.array(E[k][s]); q=np.nanmedian(a,0); d=np.nanpercentile(a,90,0)-np.nanpercentile(a,10,0); print('  ',s,' '.join(f'{f}:{v:+.1f}(±{e/2:.1f})' for f,v,e in zip(ft,q,d) if abs(v)>=.4))
