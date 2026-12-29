"""Tries smaller worlds: road times, how full it gets, which towns must be moved. Use: python3 try_sizes.py <folder with places.json and roads.json>"""
import json,math,sys
import numpy as np
W=sys.argv[1]; P=json.load(open(W+'/places.json'))['places']; P=list(P.values()) if isinstance(P,dict) else P; R=json.load(open(W+'/roads.json'))
T=[p for p in P if p['kind']!='ruin']; U=[p for p in P if p['kind']=='ruin']; C=np.array([p['centre'][:2] for p in T],float); Z=np.array([p['size'][:2] for p in T],float); n=len(T)
def gap(c):
    dx=np.abs(c[:,None,0]-c[None,:,0])-(Z[:,None,0]+Z[None,:,0])/2; dy=np.abs(c[:,None,1]-c[None,:,1])-(Z[:,None,1]+Z[None,:,1])/2
    g=np.maximum(dx,dy); np.fill_diagonal(g,1e9); return g
g0=gap(C); print('gaps now under 150 m:',int((g0<150).sum()/2),'pairs'); 
# places that touch or nearly touch stay together as one rigid group
lab=list(range(n))
for i in range(n):
    for j in range(n):
        if g0[i,j]<60:
            a,b=lab[i],lab[j]; lab=[a if l==b else l for l in lab]
G=[np.flatnonzero(np.array(lab)==l) for l in sorted(set(lab))]; print('rigid groups',len(G),'largest',max(map(len,G)))
L=np.array([sum(math.dist(a,b) for a,b in zip(r['points'][:-1],r['points'][1:])) for r in R['roads']]); LAND=361
for s in (1,.75,.6,.5,.4,.33):
    c=C.copy()
    for q in G: m=C[q].mean(0); c[q]=C[q]-m+m*s
    start=c.copy(); clash=int((gap(c)<120).sum()/2)
    for _ in range(4000):
        g=gap(c); i,j=np.unravel_index(np.argmin(np.where([[lab[a]==lab[b] for b in range(n)] for a in range(n)] if _==0 else same,1e9,g)),g.shape) if _==0 else np.unravel_index(np.argmin(np.where(same,1e9,g)),g.shape)
        if _==0: same=np.array([[lab[a]==lab[b] for b in range(n)] for a in range(n)])
        if g[i,j]>=120: break
        v=c[i]-c[j]; v=v/(np.hypot(*v)+1e-9); k=(120-g[i,j])/2+2; qi=np.flatnonzero(np.array(lab)==lab[i]); qj=np.flatnonzero(np.array(lab)==lab[j]); c[qi]+=v*k; c[qj]-=v*k
    mv=np.hypot(*(c-start).T); l=L*s; land=LAND*s*s
    print('x%.2f  %.0f x %.0f km  land %.0f km2 | road between towns: middle %.1f min, longest %.1f, all %.0f km | towns too close %d pairs, moved over 20 m: %d (most %.0f m) | places/10km2 %.0f quests/10km2 %.0f | road minutes per place %.1f'%(s,24*s,16*s,land,np.median(l)/3.2/60,l.max()/3.2/60,l.sum()/1000,clash,(mv>20).sum(),mv.max(),92/land*10,126/land*10,l.sum()/3.2/60/92))
