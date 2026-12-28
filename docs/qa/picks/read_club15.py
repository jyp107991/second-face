"""read_club15.py <folder with its parts>: club pick 15's rules 1 to 4, each form against K, women and men apart. Written 2026-12-28, before any run of it (club pick 14's reader, its forms, people and counts changed)."""
import sys,glob,csv,json,re,math,collections,statistics
D=sys.argv[1]; ARMS=('K','W45','W60','SW45','SW60'); cells=collections.defaultdict(dict); fr=collections.defaultdict(list)
for f in sorted(set(glob.glob(D+'/**/motion_gate_club15_[1-4][abc]_*.json',recursive=True))):
    m=re.search(r'motion_gate_club15_[1-4][abc]_(K|S?W45|S?W60)\.json$',f); j=json.load(open(f)) if m else None
    if isinstance(j,list):
        for r in j:
            if 'measure' in r and ':club2' in r['state']: cells[m[1]][r['person'],r['state'],r['measure']]=r
for f in sorted(set(glob.glob(D+'/**/club15_[1-4]_frames.csv',recursive=True))):
    for r in csv.DictReader(open(f)): fr[r['arm'],r['person'].removeprefix('gate_')].append(r)
for v in fr.values(): v.sort(key=lambda r:int(r['frame']))
who={a:{k[0] for k in cells[a]} for a in ARMS}; seen={a:{k[1] for k in fr if k[0]==a} for a in ARMS}
need={a:25 if a[0]=='S' else 79 for a in ARMS}
if any(len(who[a])!=need[a] or seen[a]!=who[a] for a in ARMS): sys.exit(f"not whole: people {[len(who[a]) for a in ARMS]}, frames of {[len(seen[a]) for a in ARMS]}: no reading")
bad=lambda r: not r['pass']; woman=lambda p:'Female' in p or 'rel_FA' in p; BLOW=lambda k:k[1].split(':')[1]=='strike2'
HER='Sports_Female_02'; name=lambda p:p.removeprefix('gate_')
at=sum(bad(r) for k,r in cells['K'].items() if k[2]=='C1' and woman(k[0]) and name(k[0])!=HER)
if at<6: sys.exit(f"K has only {at} contacts of the women's without {HER}: not the tree this was written for: no reading")
for a in ARMS: print(a,'failing',sum(bad(r) for r in cells[a].values()),'of',len(cells[a]),collections.Counter((k[1][7:],k[2]) for k,r in cells[a].items() if bad(r)).most_common(8))
def turns(a,p):   # upper arms' steps over 15 and 20 degrees a frame in the blow's state, and how fast the chest turns (degrees a second) in the blow and on the way back from it
    n=collections.Counter(); blow=[]; back=[]; last=None
    for r in fr[a,p]:
        if last and last[4]!=r['state']: last=None
        v=[]
        for s,e in (('sh_','el_'),('msh_','mel_')):
            q=[float(r[e+c])-float(r[s+c]) for c in 'xyz']; m=math.sqrt(sum(x*x for x in q)) or 1.; v.append([x/m for x in q])
        c=[float(r['cq_'+x]) for x in 'xyzw']; t=float(r['t']); on=r['now'].startswith('club2_strike')
        if last and int(r['frame'])-last[0]==1:
            for x,y in zip(v,last[1]):
                d=math.degrees(math.acos(max(-1.,min(1.,sum(i*j for i,j in zip(x,y)))))); n[15]+=d>15; n[20]+=d>20; n['most']=max(n['most'],d)
            w=2*math.degrees(math.acos(min(1.,abs(sum(i*j for i,j in zip(c,last[2])))))); dt=max(1e-4,t-last[3]); (blow if on else back).append(w/dt) if ':strike2:' in r['state'] else None
        last=(int(r['frame']),v,c,t,r['state'])
    return n,blow,back
T={(a,p):turns(a,p) for a in ARMS for p in who[a]}
if any(not T[a,p][2] or not T[a,p][1] for a,p in T): sys.exit('somebody has no frame of the blow or of the way back: no reading')
res={}
for sex in ('women','men'):
    P=sorted(p for p in who['K'] if woman(p)==(sex=='women')); print(f'=== {sex}: {len(P)}')
    for F in ARMS[1:]:
        if sex=='men' and F[0]=='S': continue
        ok={}; print(f'--- {F}')
        def rule(n,good,*say): ok[n]=bool(good); print(f'{n}.',*say,'holds' if good else 'FAILS')
        X={k:r for k,r in cells['K'].items() if k[0] in P}; Y={k:r for k,r in cells[F].items() if k[0] in P}; ks=[k for k in X if k in Y]
        was=[k for k in ks if bad(X[k]) and k[2]=='C1' and name(k[0])!=HER]; cl=[k for k in was if not bad(Y[k])]; op=[k for k in ks if bad(Y[k]) and not bad(X[k])]; oc=[k for k in op if k[2]=='C1']; oo=[k for k in op if k[2]!='C1']; hers=[(k[1][7:],round(X[k]['p98'],2),round(Y[k]['p98'],2)) for k in ks if bad(X[k]) and k[2]=='C1' and name(k[0])==HER]
        rule(1,(len(cl)*3>=len(was)*2 and len(oc)<=1) if sex=='women' else (len(cl)>=1 and not oc),f'of {len(was)} contacts {len(cl)} close; left',[(name(k[0]),k[1][7:],round(X[k]['p98'],2),round(Y[k]['p98'],2)) for k in was if k not in cl],'; contacts open',[(name(k[0]),k[1][7:],round(X[k]['p98'],2),round(Y[k]['p98'],2)) for k in oc])
        if hers: print('   told: hers',hers)
        rule(2,len(oo)<=(1 if sex=='women' else 0) and not any(k[2] in('WG1','WG2') for k in oo),'others open',oo)
        n={a:sum((collections.Counter({l:T[a,p][0][l] for l in (15,20)}) for p in P),collections.Counter()) for a in ('K',F)}
        far=[(name(p),round(T['K',p][0]['most'],1),round(T[F,p][0]['most'],1)) for p in P if T[F,p][0]['most']>T['K',p][0]['most']+6]
        rule(3,all(n[F][l]<=n['K'][l]+max(3,n['K'][l]/20) for l in (15,20)) and not far,'steps of an upper arm over 15 and 20 degrees a frame:',n[F][15],n[F][20],', K',n['K'][15],n['K'][20],'; largest more than 6 over their own',far)
        if F[0]=='S':
            most={a:[max(T[a,p][2]) for p in P] for a in ('K',F)}
            rule(4,max(most[F])<=1.05*max(most['K']) and statistics.median(most[F])<=1.05*statistics.median(most['K']),'the chest on the way back, degrees a second, median and most: %.0f %.0f, K %.0f %.0f'%(statistics.median(most[F]),max(most[F]),statistics.median(most['K']),max(most['K'])))
        res[sex,F]=(all(ok.values()),len(cl)); print('RULES 1 TO 4','HOLD' if all(ok.values()) else 'FAIL')
good=[F for F in ('W45','SW45','W60','SW60') if res['women',F][0]]
best=max(good,key=lambda F:res['women',F][1]) if good else None   # (of equals the narrower, then the one without S: the order of the list)
print('WOMEN (if the pictures hold):',best or 'NONE','; MEN:',(best[-3:] if res['men',best[-3:]][0] else '30') if best else 'the search stays as it is')
