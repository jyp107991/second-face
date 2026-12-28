"""read_takeup6.py <folder with the four parts> [rest]: take-up pick 6's rule 1 for both forms; with rest their rules 3 to 7. Written 2026-12-28, before any run of it."""
import sys,glob,csv,json,re,math,collections,statistics as st
D=sys.argv[1]; ARMS=('K','L','M'); cells=collections.defaultdict(dict); fr=collections.defaultdict(list)
for f in sorted(set(glob.glob(D+'/**/motion_gate_takeup6_[1-4][ab]_*.json',recursive=True))):
    m=re.search(r'motion_gate_takeup6_[1-4][ab]_(K|L|M)\.json$',f); j=json.load(open(f)) if m else None
    if isinstance(j,list):
        for r in j:
            if 'measure' in r: cells[m[1]][r['person'],r['state'],r['measure']]=r
for f in sorted(set(glob.glob(D+'/**/takeup6_[1-4]_frames.csv',recursive=True))):
    for r in csv.DictReader(open(f)): fr[r['arm'],r['person'],r['state'].split(':')[-1]].append(r)
who={a:{k[0] for k in cells[a]} for a in ARMS}; n={a:len([k for k in fr if k[0]==a]) for a in ARMS}
if any(len(who[a])!=79 or n[a]!=79 for a in ARMS): sys.exit(f"not whole: people {[len(w) for w in who.values()]}, person and weapon {n}: no reading")
def read(rows,late_by):   # from the draw to a second into the ready: the weapon's depth, the hands' fastest; the depth held after that; the off hand's error 0.7 s into it (M: 0.85)
    rows.sort(key=lambda r:int(r['frame'])); draw=[i for i,(a,b) in enumerate(zip(rows,rows[1:]),1) if a['in_hand']=='0' and b['in_hand']=='1' and b['now'].startswith('throw')]
    if not draw: return None
    i=draw[-1]; idle=[k for k in range(i,len(rows)) if rows[k]['now'].endswith('_idle')]
    if not idle: return None
    k0=idle[0]; rows=rows[:next((k for k in range(k0,len(rows)) if rows[k]['now']!=rows[k0]['now']),len(rows))]   # (the ready ends where it ends: after it the next weapon or person is put up)
    end=float(rows[k0]['t'])+1.; w=[r for r in rows[i:] if float(r['t'])<=end]; drawn=[r for r in w if r['on_back']=='0']; late=[r for r in rows[i:] if float(r['t'])>end]; v={}
    if len(late)<5 or any(float(r['deep_cm'])<0 for r in drawn+late): return None
    for h in('rh','lh'):
        best=0.
        for x,a in enumerate(w):
            b=next((q for q in w[x+1:] if float(q['t'])-float(a['t'])>=1/30-1e-4),None)
            if b: best=max(best,math.dist([float(a[f'{h}_{c}']) for c in 'xyz'],[float(b[f'{h}_{c}']) for c in 'xyz'])/(float(b['t'])-float(a['t'])))
        v[h]=best
    one=next((q for q in rows[k0:] if float(q['t'])-float(rows[k0]['t'])>=1.),None)   # (the main hand, a second into the ready)
    on=next((q for q in rows[k0:] if float(q['t'])-float(rows[k0]['t'])>=late_by-1e-4),None)
    if one is None or on is None: return None
    return max(float(r['deep_cm']) for r in drawn),max(float(r['deep_cm']) for r in late),v['rh'],v['lh'],float(on['off_error']),[float(one[f'rh_{c}']) for c in 'xyz']
R={k:read(v,.85 if k[0]=='M' else .7) for k,v in fr.items()}
if any(v is None for v in R.values()): sys.exit(f"no draw, no ready or no depth for {[k for k,v in R.items() if v is None][:4]}: no reading")
ok={}
for a in ARMS:
    q=[(k[1:],v) for k,v in R.items() if k[0]==a]; f=sorted((round(v[0],1),round(v[1],1),k) for k,v in q if v[0]>max(1.,v[1]+1e-3)); ok[a]=not f
    print(a,'club deeper than it may be on the way:',len(f),'of',len(q),f[-4:],'; most on the way %.1f cm, most held in the ready %.1f'%(max(v[0] for _,v in q),max(v[1] for _,v in q)))
    back=[sum(x['on_back']=='1' for x in v) for k,v in fr.items() if k[0]==a]; print('   on the back after the draw, frames: least %d, most %d'%(min(back),max(back)))
    if a!='K': print('1.',a,'holds' if ok[a] else 'FAILS')
if 'rest' not in sys.argv[2:]: sys.exit(0)
bad=lambda r: not r['pass']
for a in ARMS:
    q=[v for k,v in R.items() if k[0]==a]; print(a,'fastest m/s, middle and most: main hand %.1f %.1f, off hand %.1f %.1f'%(st.median(v[2] for v in q),max(v[2] for v in q),st.median(v[3] for v in q),max(v[3] for v in q)))
    if a=='K': continue
    U=[(k,v) for k,v in R.items() if k[0]==a]; f=sorted((round(v[3],2),k[1]) for k,v in U if v[3]>3); g=sorted((round(v[2],2),k[1]) for k,v in U if v[2]>3)
    r3=not f and len(g)<=1 and (not g or g[-1][0]<=4.5); print(a,'3.',len(f),'off hands past 3 m/s',f[-4:],len(g),'main hands',g[-4:],'holds' if r3 else 'FAILS')
    f=sorted((round(100*v[4],1),k[1]) for k,v in U if not 0<=v[4]<=.02); r4=not f; print(a,'4.',len(f),'not on it',f[-4:],'holds' if r4 else 'FAILS')
    X,Y=cells['K'],cells[a]; ks=[k for k in X if k in Y]; c=[k for k in ks if bad(X[k]) and not bad(Y[k])]; o=[k for k in ks if bad(Y[k]) and not bad(X[k])]
    print(a,len(ks),'cells (',len(set(X)^set(Y)),'in one arm only ), failing',sum(bad(X[k]) for k in ks),'->',sum(bad(Y[k]) for k in ks))
    cc,oc=([k for k in q if k[2]=='C1'] for q in(c,o)); per=collections.Counter(k[1] for k in oc); r5=len(oc)<=len(cc) and max(per.values(),default=0)<=2; print(a,'5. C1 closes',len(cc),cc[:5],'opens',len(oc),per.most_common(3),oc[:5],'holds' if r5 else 'FAILS')
    ot=[k for k in o if k[2]!='C1']; r6=len(ot)<=3; print(a,'6. others open',len(ot),ot[:5],'close',len(c)-len(cc),'holds' if r6 else 'FAILS')
    d=sorted((round(100*math.dist(v[5],R[('K',)+k[1:]][5]),1),k[1]) for k,v in U); r7=d[-1][0]<=1; print(a,"7. main hand from today's place a second into the ready: middle %.1f cm, most"%st.median(x[0] for x in d),d[-4:],'holds' if r7 else 'FAILS')
    print('==',a,'ALL COUNTED RULES HOLD' if ok[a] and r3 and r4 and r5 and r6 and r7 else 'IS OUT IN THIS FORM')
