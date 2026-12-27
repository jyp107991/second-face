"""read_takeup1.py <folder with the two parts>: take-up pick 1's rules 1 to 4. Written 2026-12-27, before any run of it."""
import sys,glob,csv,json,re,math,collections,statistics as st
D=sys.argv[1]; cells=collections.defaultdict(dict); fr=collections.defaultdict(list)
for f in sorted(set(glob.glob(D+'/**/motion_gate_takeup1_[12][a-d]_*.json',recursive=True))):
    m=re.search(r'motion_gate_takeup1_[12][a-d]_(KM|KMU)\.json$',f); j=json.load(open(f)) if m else None
    if isinstance(j,list):
        for r in j:
            if 'measure' in r: cells[m[1]][r['person'],r['state'],r['measure']]=r
for f in sorted(set(glob.glob(D+'/**/takeup1_[12]_frames.csv',recursive=True))):
    for r in csv.DictReader(open(f)): fr[r['arm'],r['person'],r['state'].split(':')[-1]].append(r)
who={a:{k[0] for k in cells[a]} for a in('KM','KMU')}; n={a:len([k for k in fr if k[0]==a]) for a in who}
if any(len(who[a])!=79 or n[a]!=158 for a in who): sys.exit(f"not whole: people {[len(w) for w in who.values()]}, person and weapon {n}: no reading")
def read(rows):   # the fastest either hand goes from the draw to half a second into the ready; the off hand's error in the ready's first frame
    rows.sort(key=lambda r:int(r['frame'])); draw=[i for i,(a,b) in enumerate(zip(rows,rows[1:]),1) if a['in_hand']=='0' and b['in_hand']=='1']
    if not draw: return None
    i=draw[-1]; idle=[k for k in range(i,len(rows)) if rows[k]['now'].endswith('_idle')]
    if not idle: return None
    k0=idle[0]; end=float(rows[k0]['t'])+.5; w=[r for r in rows[i:] if float(r['t'])<=end]; v={}
    for h in('rh','lh'):
        best=0.
        for x,a in enumerate(w):
            b=next((q for q in w[x+1:] if float(q['t'])-float(a['t'])>=1/30-1e-4),None)
            if b: best=max(best,math.dist([float(a[f'{h}_{c}']) for c in 'xyz'],[float(b[f'{h}_{c}']) for c in 'xyz'])/(float(b['t'])-float(a['t'])))
        v[h]=best
    return v['rh'],v['lh'],float(rows[k0]['off_error'])
R={k:read(v) for k,v in fr.items()}
if any(v is None for v in R.values()): sys.exit(f"no draw or no ready for {[k for k,v in R.items() if v is None][:4]}: no reading")
for a in('KM','KMU'):
    for w in sorted({k[2] for k in R}): q=[v for k,v in R.items() if k[0]==a and k[2]==w]; print(a,w,'fastest m/s, middle and most: main hand %.1f %.1f, off hand %.1f %.1f; off hand from its grip as the ready begins, most %.1f cm, not yet on it %d'%(st.median(x[0] for x in q),max(x[0] for x in q),st.median(x[1] for x in q),max(x[1] for x in q),100*max(x[2] for x in q),sum(x[2]<0 for x in q)))
U=[(k,v) for k,v in R.items() if k[0]=='KMU']; f=[(round(max(v[:2]),2),k[1:]) for k,v in U if max(v[:2])>3]; print('1.',len(f),'past 3 m/s',sorted(f)[-4:],'holds' if not f else 'FAILS')
f=[(round(100*v[2],1),k[1:]) for k,v in U if not 0<=v[2]<=.02]; print('2.',len(f),'not on it',sorted(f)[-4:],'holds' if not f else 'FAILS')
X,Y=cells['KM'],cells['KMU']; ks=[k for k in X if k in Y]; bad=lambda r: not r['pass']; c=[k for k in ks if bad(X[k]) and not bad(Y[k])]; o=[k for k in ks if bad(Y[k]) and not bad(X[k])]
print(len(ks),'cells (',len(set(X)^set(Y)),'in one arm only ), failing',sum(bad(X[k]) for k in ks),'->',sum(bad(Y[k]) for k in ks),collections.Counter(k[1] for k in ks).most_common(9))
cc,oc=([k for k in q if k[2]=='C1'] for q in(c,o)); per=collections.Counter(k[1] for k in oc); print('3. C1 closes',len(cc),'opens',len(oc),per.most_common(3),oc[:5],'holds' if len(oc)<=len(cc) and max(per.values(),default=0)<=2 else 'FAILS')
ot=[k for k in o if k[2]!='C1']; print('4. others open',len(ot),ot[:5],'close',len(c)-len(cc),'holds' if len(ot)<=3 else 'FAILS')
