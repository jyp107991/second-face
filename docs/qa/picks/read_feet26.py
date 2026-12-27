"""read_feet26.py <folder with FeetTwentySix1 to 5's results> [parts, 5]: feet pick 26's rules 1 to 5 (feet26.txt): feet pick 23's, EM against EMLZDUT, both of one launch, and no foot going up at the bottom. Written 2026-12-27, before any run of it."""
import sys,glob,csv,json,collections,re,statistics as st
F=sys.argv[1]; ALL=set(range(1,int(sys.argv[2])+1 if len(sys.argv)>2 else 6)); D=collections.defaultdict(dict); parts=collections.defaultdict(set); fr=collections.defaultdict(list); logs=set()
for f in sorted(set(glob.glob(F+'/**/motion_gate_feet26_*.json',recursive=True))):
    m=re.search(r'motion_gate_feet26_(\d)_(EM|EMLZDUT)\.json$',f)
    if not m: continue
    if int(m[1]) in parts[m[2]]: sys.exit('twice there: '+f)
    parts[m[2]].add(int(m[1]))
    for r in json.load(open(f)):
        if 'measure' in r: D[m[2]][r['person'],r['state'],r['measure']]=r
for f in sorted(set(glob.glob(F+'/**/feet26_[1-5]_frames.csv',recursive=True))):
    logs.add(f)
    for r in csv.DictReader(open(f)): fr[r['arm'],r['person'],r['state']].append(r)
A,S=D['EM'],D['EMLZDUT']; who=[len({k[0] for k in d}) for d in(A,S)]
if parts['EM']!=ALL or parts['EMLZDUT']!=ALL or len(logs)!=len(ALL) or who!=[25,25]: sys.exit(f'not whole: {dict(parts)}, {len(logs)} logs, {who} women: no reading')
bad=lambda r: not r['pass']; fall=lambda k: k[1].startswith('combat:rise'); feet=('F1','F2','F3w','F4','K1','Kb'); ks=[k for k in A if k in S]
print(len(ks),'cells in both arms (',len(set(A)^set(S)),'in one only ), failing',sum(bad(A[k]) for k in ks),'->',sum(bad(S[k]) for k in ks))
cov=[k for k in ks if k[1].startswith('combat:cover:') and k[2]=='F3w']; mid={w:tuple(round(st.median(o[k]['p2'] for k in cov if k[1]==w),1) for o in(A,S)) for w in sorted({k[1] for k in cov})}
f=[sum(bad(o[k]) for k in cov) for o in(A,S)]; print('1. F3w in cover fails',f[0],'->',f[1],'middle',mid,'HOLDS' if cov and f[1]==0 and all(b>=a-.5 for a,b in mid.values()) else 'FAILS')
def extra(rows):   # (four weapons: the long gun's way down is recorded as combat:crouch:rifle and has no frames) whether a foot goes up again within two seconds of both having landed
    t=[float(r['t']) for r in rows]; up=[r['how_l'] in '23' or r['how_r'] in '23' for r in rows]; ev=[i for i in range(1,len(up)) if up[i]!=up[i-1]]; land=[i for i in ev if not up[i] and t[i]-t[0]<=.7]
    return bool(land) and any(up[i] and 0<t[i]-t[land[-1]]<=2. for i in ev)
W={a:{k[1:]:v for k,v in fr.items() if k[0]==a and k[2].startswith('combat:cover:')} for a in('EM','EMLZDUT')}; ea,es=({k for k,v in W[a].items() if extra(v)} for a in('EM','EMLZDUT'))
def late(rows):   # whether a foot goes up later than two seconds after both have landed: at the bottom, as she passes into the held crouch
    t=[float(r['t']) for r in rows]; up=[r['how_l'] in '23' or r['how_r'] in '23' for r in rows]; ev=[i for i in range(1,len(up)) if up[i]!=up[i-1]]; land=[i for i in ev if not up[i] and t[i]-t[0]<=.7]
    return bool(land) and any(up[i] and t[i]-t[land[-1]]>2. for i in ev)
la,ls=({k for k,v in W[a].items() if late(v)} for a in('EM','EMLZDUT'))
print('2. extra step in',len(ea),'of',len(W['EM']),'ways into cover ->',len(es),'of',len(W['EMLZDUT']),'; gone',len(ea-es),'new',len(es-ea),'HOLDS' if ea and len(W['EM'])==len(W['EMLZDUT'])==100 and len(ea-es)>=.75*len(ea) and len(es)<=.25*len(ea) else 'FAILS')
print('2b. a foot up at the bottom in',len(la),'->',len(ls),'HOLDS' if len(ls)<=len(la) else 'FAILS')
c=[k for k in ks if bad(A[k]) and not bad(S[k])]; o=[k for k in ks if bad(S[k]) and not bad(A[k])]; cf,of=([k for k in q if k[2] in feet] for q in(c,o)); per=collections.Counter(k[1:] for k in of)
print('3. feet and knees close',len(cf),'open',len(of),per.most_common(4),'HOLDS' if len(of)<=len(cf) and max(per.values(),default=0)<=2 else 'FAILS')
oo=[k for k in o if k[2] not in feet and not fall(k)]; print('4. others open',len(oo),oo[:6],'close',len([k for k in c if k[2] not in feet and not fall(k)]),'; in the falls open',sum(map(fall,o)),'close',sum(map(fall,c)),'HOLDS' if len(oo)<=5 else 'FAILS')
def ways(a):
    R={}
    for k,rows in fr.items():
        if k[0]!=a or not k[2].startswith('combat:cover_up:'): continue
        runs=[]; was=None
        for r in rows:
            n=int(r['frame']); up=r['now'].startswith('cover_rise')
            if up and (was is None or n-was[0]>3 or not was[1]): runs.append([])
            if up: runs[-1].append((float(r['t']),float(r['hip_y'])))
            was=(n,up)
        for i,w in enumerate(runs):
            if len(w)>5: R[k[1],k[2],i]=push(w)
    return R
def push(w):
    top=max(y for _,y in w); n0=min(range(len(w)),key=lambda n:w[n][1]); lo=w[n0][1]; a=[i for i in range(n0,len(w)) if w[i][1]>lo+.02]
    if not a: return None
    e=next(n for n in range(a[0],len(w)) if w[n][1]>=lo+.9*(top-lo)); slow=most=fast=0.
    for n in range(a[0]+1,e+1):
        dt=w[n][0]-w[n-1][0]
        if dt<=0: continue
        v=(w[n][1]-w[n-1][1])/dt; slow=slow+dt if v<.10 else 0.; most=max(most,slow); fast=max(fast,v)
    return most,fast,w[e][0]-w[a[0]][0]
R={a:ways(a) for a in('EM','EMLZDUT')}
for a in R:
    v=[x for x in R[a].values() if x]
    if v: print(f"   {a}: {len(v)} ways up of {len({k[:2] for k in R[a]})} women and weapons; longest stop {max(x[0] for x in v):.2f} s, fastest {max(x[1] for x in v):.2f} m/s, {sorted(x[2] for x in v)[len(v)//2]:.2f} s in the middle")
seen=len({k[:2] for k,x in R['EM'].items() if x and x[0]>.1}); al=len({k[:2] for k in R['EMLZDUT']}); b=[(k,round(x[0],2),round(x[1],2)) for k,x in R['EMLZDUT'].items() if x and(x[0]>.1 or x[1]>1.5)]
print('5. one push up:','THE READING IS WRONG' if seen<100 or al<125 else 'HOLDS' if not b else 'FAILS',f'the stop found in EM in {seen} of 125; in EMLZDUT {al} read, past a line {len(b)}',b[:6])
deep={a:[] for a in('EM','EMLZDUT')}   # (said besides) the drawn knee past the take's own at the bottom, and the hips' share of it
for (arm,who,state),v in fr.items():
    if arm not in deep or not v or 'clip_l' not in v[0]: continue
    q=[max(float(r['knee_'+s])-float(r['clip_'+s]) for s in 'lr' if r['how_'+s]=='1') for r in v if min(float(r['clip_l']),float(r['clip_r']))>140 and '1' in(r['how_l'],r['how_r'])]
    if q: deep[arm].append((max(q),max(max(float(r['knee_l']),float(r['knee_r'])) for r in v),max(float(r['fold_cm']) for r in v)))
for a,q in deep.items():
    if q: print('  ',a,': the drawn knee past the take\'s by at most',round(max(x[0] for x in q),2),'(middle way',round(st.median(x[0] for x in q),2),'), deepest knee',round(max(x[1] for x in q),1),', the hips up by at most',round(max(x[2] for x in q),2),'cm')
f4={a:{w:sorted((round(r['over']*r['n']) for k,r in D[a].items() if k[2]=='F4' and k[1]==w),reverse=True) for w in('combat:cover:pistol','combat:cover:club2','combat:crouch:rifle')} for a in D}
print('   said besides: frames in which a planted foot slides over 10 cm/s, woman by woman (8 fail):',f4)
def turn(rows,k):   # degrees turned in the last three frames before a foot lands, on the way down
    t0=float(rows[0]['t']); n=[i for i,r in enumerate(rows) if r['how_'+k]!='1' and float(r['t'])-t0<.75]
    if len(n)<4 or n[-1]+1>=len(rows): return None
    h=[float(r['head_'+k]) for r in rows]; return abs((h[n[-1]]-h[n[-1]-3]+180)%360-180)
for a in W:
    v=[x for rows in W[a].values() for k in 'lr' for x in [turn(rows,k)] if x is not None]
    print('   a foot turns in the last three frames before it lands,',a,': middle %.1f, most %.1f degrees'%(st.median(v),max(v)))
