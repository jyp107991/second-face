"""Walks every road of the world at the jog and times the stretches with no place or ruin beside them (docs/OPEN_WORLD.md).
Use: python3 walk_roads.py <folder with places.json and roads.json> [metres a second, 3.2] [metres counted as beside, 40]"""
import json,math,os,statistics as st,sys
W=sys.argv[1]
def J(n): return json.load(open(os.path.join(W,n+'.json'),encoding='utf8'))
P=J('places'); P=P.get('places',P) if isinstance(P,dict) else P; P=list(P.values()) if isinstance(P,dict) else P
P=[p for p in P if not p['hidden']]
R=J('roads')['roads']; V=float(sys.argv[2]) if len(sys.argv)>2 else 3.2; see=float(sys.argv[3]) if len(sys.argv)>3 else 40.0
def edge(p,x,z):
    dx=max(0,abs(x-p['centre'][0])-p['size'][0]/2); dz=max(0,abs(z-p['centre'][1])-p['size'][1]/2); return math.hypot(dx,dz)
tot=empt=0; longest=[]; gaps=[]; lens=[]
for r in R:
    q=r['points']; run=0; best=0; ln=0
    for a,b in zip(q,q[1:]):
        d=math.dist(a,b); n=max(1,int(d/10))
        for i in range(n):
            t=(i+.5)/n; x=a[0]+(b[0]-a[0])*t; z=a[1]+(b[1]-a[1])*t; s=d/n; ln+=s; tot+=s
            if min(edge(p,x,z) for p in P)<=see:
                if run>0: gaps.append(run)
                run=0
            else: run+=s; empt+=s; best=max(best,run)
    if run>0: gaps.append(run)
    longest.append((best,r['id'])); lens.append(ln)
lb=[b for b,_ in longest]
print('roads',len(R),'km %.1f'%(tot/1000),'walk of a road, median min %.1f max %.1f'%(st.median(lens)/V/60,max(lens)/V/60))
print('share of road with no place or ruin within %d m: %.0f%%'%(see,100*empt/tot),'gaps',len(gaps),'median gap s %.0f'%(st.median(gaps)/V),'longest per road median min %.1f, worst %.1f'%(st.median(lb)/V/60,max(lb)/V/60),'roads with a gap over 40 s: %d'%sum(b/V>40 for b in lb))
print('things needed at one per 30 s over all roads now %.0f, at a third of the length %.0f'%(tot/(V*30),tot/3/(V*30)))
