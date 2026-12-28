"""read_club12.py <folder with the four parts>: club pick 12's rules 1 to 4, C against K, men and women apart. Written 2026-12-28, before any run of it."""
import sys,glob,csv,json,re,math,collections,statistics
D=sys.argv[1]; ARMS=('K','C'); cells=collections.defaultdict(dict); fr=collections.defaultdict(list)
for f in sorted(set(glob.glob(D+'/**/motion_gate_club12_[1-4][ab]_*.json',recursive=True))):
    m=re.search(r'motion_gate_club12_[1-4][ab]_(K|C)\.json$',f); j=json.load(open(f)) if m else None
    if isinstance(j,list):
        for r in j:
            if 'measure' in r and ':club2' in r['state']: cells[m[1]][r['person'],r['state'],r['measure']]=r
for f in sorted(set(glob.glob(D+'/**/club12_[1-4]_frames.csv',recursive=True))):
    for r in csv.DictReader(open(f)): fr[r['arm'],r['person'].removeprefix('gate_')].append(r)
for v in fr.values(): v.sort(key=lambda r:int(r['frame']))
who={a:{k[0] for k in cells[a]} for a in ARMS}; seen={a:{k[1] for k in fr if k[0]==a} for a in ARMS}
if any(len(who[a])!=79 or seen[a]!=who[a] for a in ARMS): sys.exit(f"not whole: people {[len(who[a]) for a in ARMS]}, frames of {[len(seen[a]) for a in ARMS]}: no reading")
bad=lambda r: not r['pass']; woman=lambda p:'Female' in p or 'rel_FA' in p; BLOW=lambda k:k[1].split(':')[1]=='strike2'
at=sum(bad(r) for k,r in cells['K'].items() if k[2]=='C1' and BLOW(k))
if at<40: sys.exit(f"K has only {at} contacts in the blow: not the tree this was written for: no reading")
for a in ARMS: print(a,'failing',sum(bad(r) for r in cells[a].values()),'of',len(cells[a]),collections.Counter((k[1][7:],k[2]) for k,r in cells[a].items() if bad(r)).most_common(8))
def turns(a,p):   # upper arms' steps over 15 and 20 degrees a frame in the blow's state, and how fast the chest turns (degrees a second) in the blow and on the way back from it
    n=collections.Counter(); blow=[]; back=[]; last=None
    for r in fr[a,p]:
        if ':strike2:' not in r['state']: last=None; continue
        v=[]
        for s,e in (('sh_','el_'),('msh_','mel_')):
            q=[float(r[e+c])-float(r[s+c]) for c in 'xyz']; m=math.sqrt(sum(x*x for x in q)) or 1.; v.append([x/m for x in q])
        c=[float(r['cq_'+x]) for x in 'xyzw']; t=float(r['t']); on=r['now'].startswith('club2_strike')
        if last and int(r['frame'])-last[0]==1:
            for x,y in zip(v,last[1]):
                d=math.degrees(math.acos(max(-1.,min(1.,sum(i*j for i,j in zip(x,y)))))); n[15]+=d>15; n[20]+=d>20
            w=2*math.degrees(math.acos(min(1.,abs(sum(i*j for i,j in zip(c,last[2])))))); dt=max(1e-4,t-last[3]); (blow if on else back).append(w/dt)
        last=(int(r['frame']),v,c,t)
    return n,blow,back
T={(a,p):turns(a,p) for a in ARMS for p in who[a]}
if any(not T[a,p][2] or not T[a,p][1] for a,p in T): sys.exit('somebody has no frame of the blow or of the way back: no reading')
res={}
for sex in ('men','women'):
    P=sorted(p for p in who['K'] if woman(p)==(sex=='women')); print(f'--- {sex}: {len(P)}'); ok={}
    def rule(n,good,*say): ok[n]=bool(good); print(f'{n}.',*say,'holds' if good else 'FAILS')
    X={k:r for k,r in cells['K'].items() if k[0] in P}; Y={k:r for k,r in cells['C'].items() if k[0] in P}; ks=[k for k in X if k in Y]
    was=[k for k in ks if bad(X[k]) and k[2]=='C1' and BLOW(k)]; cl=[k for k in was if not bad(Y[k])]; op=[k for k in ks if bad(Y[k]) and not bad(X[k])]; oc=[k for k in op if k[2]=='C1']; oo=[k for k in op if k[2]!='C1']; other=[k for k in ks if bad(X[k]) and not bad(Y[k]) and k not in cl]
    if sex=='men': rule(1,len(cl)*3>=len(was)*2 and len(oc)<=2,f'of {len(was)} contacts in the blow {len(cl)} close; contacts open',len(oc),oc)
    else: rule(1,len(cl)>=2 and len(cl)>len(oc) and len(oc)<=1,f'of {len(was)} contacts in the blow {len(cl)} close; contacts open',len(oc),oc)
    rule(2,len(oo)<=(2 if sex=='men' else 1) and not any(k[2] in('WG1','WG2') for k in oo),'others open',oo,'; others close',len(other))
    n={a:sum((T[a,p][0] for p in P),collections.Counter()) for a in ARMS}
    rule(3,all(n['C'][l]<=n['K'][l] for l in (15,20)),'steps of an upper arm over 15 and 20 degrees a frame: C',n['C'][15],n['C'][20],', K',n['K'][15],n['K'][20])
    most={a:[max(T[a,p][2]) for p in P] for a in ARMS}
    rule(4,max(most['C'])<=1.05*max(most['K']) and statistics.median(most['C'])<=1.05*statistics.median(most['K']),'the chest on the way back, degrees a second, median and most: C %.0f %.0f, K %.0f %.0f; in the blow itself K %.0f %.0f'%(statistics.median(most['C']),max(most['C']),statistics.median(most['K']),max(most['K']),statistics.median(max(T['K',p][1]) for p in P),max(max(T['K',p][1]) for p in P)))
    low={a:[] for a in ARMS}
    for a in ARMS:
        for p in P: low[a].append(min(float(r['grip_y'])+.6*float(r['dir_y']) for r in fr[a,p] if ':strike2:' in r['state'] and r['now'].startswith('club2_strike')))
    print('   told: how low the club comes, 60 cm out from the grip, while the blow plays: K %.2f m, C %.2f m (medians)'%(statistics.median(low['K']),statistics.median(low['C'])))
    print('   told: depths of the blow, p98, K then C:',[(round(X[k]['p98'],1),round(Y[k]['p98'],1)) for k in was])
    res[sex]=all(ok.values()); print(f'{sex}: RULES 1 TO 4','HOLD' if res[sex] else 'FAIL: IT IS OUT FOR THEM')
print('GOES IN (if its pictures held):',[s for s in res if res[s]] or 'NOBODY')
