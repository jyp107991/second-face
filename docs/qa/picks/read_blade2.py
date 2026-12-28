"""read_blade2.py <folder with the four parts>: blade pick 2's rules 1 to 5, A and G each against K. Written 2026-12-28, before any run of it."""
import sys,glob,csv,json,re,math,collections
D=sys.argv[1]; ARMS=('K','A','G'); cells=collections.defaultdict(dict); fr=collections.defaultdict(list); SL='combat:strike:melee'
for f in sorted(set(glob.glob(D+'/**/motion_gate_blade2_[1-4][ab]_*.json',recursive=True))):
    m=re.search(r'motion_gate_blade2_[1-4][ab]_(K|A|G)\.json$',f); j=json.load(open(f)) if m else None
    if isinstance(j,list):
        for r in j:
            if 'measure' in r and r['state'].startswith('combat:'): cells[m[1]][r['person'],r['state'],r['measure']]=r
for f in sorted(set(glob.glob(D+'/**/blade2_[1-4]_frames.csv',recursive=True))):
    for r in csv.DictReader(open(f)): fr[r['arm'],r['person'].removeprefix('gate_'),r['state']].append(r)
for v in fr.values(): v.sort(key=lambda r:int(r['frame']))
who={a:{k[0] for k in cells[a]} for a in ARMS}; seen={a:{k[1] for k in fr if k[0]==a} for a in ARMS}
if any(len(who[a])!=79 or seen[a]!=who[a] for a in ARMS): sys.exit(f"not whole: people {[len(who[a]) for a in ARMS]}, frames of {[len(seen[a]) for a in ARMS]}: no reading")
got={a:min(sum(r['c1_cm']!='' for r in v)/len(v) for k,v in fr.items() if k[0]==a) for a in ARMS}
if min(got.values())<.9: sys.exit(f"a state with less than nine in ten of its frames read ({got}): no reading")
bad=lambda r: not r['pass']; IN=lambda s: s.split(':')[1] in ('strike','dodge'); K=cells['K']
for a in ARMS: print(a,'failing',sum(bad(r) for r in cells[a].values()),'of',len(cells[a]),collections.Counter((k[1][7:],k[2]) for k,r in cells[a].items() if bad(r)).most_common(8))
was=[k for k in K if k[2]=='C1' and k[1]==SL and bad(K[k])]
if len(was)<6: sys.exit(f'K has only {len(was)} contacts in the blade\'s blow: no reading')
def step(a,p):
    out=[]; last=None
    for r in fr[a,p,SL]:
        q=[float(r['el_r'+c])-float(r['up_r'+c]) for c in 'xyz']; m=math.sqrt(sum(x*x for x in q)) or 1.; w=[x/m for x in q]
        if last and int(r['frame'])-last[0]==1 and r['now']=='melee_slash': out.append(math.degrees(math.acos(max(-1.,min(1.,sum(i*j for i,j in zip(w,last[1])))))))
        last=(int(r['frame']),w)
    return out
steps={(a,p):step(a,p) for a in ARMS for p in who[a]}; over=lambda a,l: sum(x>l for p in who[a] for x in steps[a,p])
deep={a:sum(float(r['c1_cm'])>.5 for k,v in fr.items() if k[0]==a and k[2]==SL for r in v if r['c1_cm']) for a in ARMS}
if min(len(steps['K',p]) for p in who['K'])<20: sys.exit('somebody with no slash: no reading')
for X in ('A','G'):
    M=cells[X]; ks=[k for k in K if k in M]; ok={}
    def rule(n,good,*say): ok[n]=bool(good); print(f' {n}.',*say,'holds' if good else 'FAILS')
    print(X,'against K' + ('' if len(ks)==len(K)==len(M) else f': cells in one arm only {len(K)-len(ks)} {len(M)-len(ks)}'))
    cl=[k for k in was if not bad(M[k])]; op=[k for k in ks if bad(M[k]) and not bad(K[k])]; oc=[k for k in op if k[2]=='C1']; oo=[k for k in op if k[2]!='C1']
    rule(1,len(cl)*6>=len(was)*5 and not oc,f"of {len(was)} contacts in the blade's blow {len(cl)} close (left {[(k[0],round(M[k]['max'],2)) for k in was if bad(M[k])]}), open {len(oc)}:",oc)
    grew=[(k[0],k[1][7:],round(K[k]['max'],2),round(M[k]['max'],2)) for k in ks if k[2]=='C1' and IN(k[1]) and M[k]['max']>K[k]['max']+.3 and M[k]['max']>0.5]
    rule(2,5*deep[X]<=deep['K'] and not grew,f"frames in contact: K {deep['K']}, {X} {deep[X]}; deepest grown:",grew)
    rule(3,not oo,'others open',oo,'; others close',sum(bad(K[k]) and not bad(M[k]) and k[2]!='C1' for k in ks))
    big=sorted(((round(max(steps[X,p])-max(steps['K',p]),1),p,round(max(steps['K',p]),1),round(max(steps[X,p]),1)) for p in who['K']),reverse=True)
    rule(4,all(over(X,l)<=1.05*over('K',l) for l in (15,20)) and big[0][0]<=6,'steps of the striking upper arm over 10, 15, 20 degrees a frame: K',[over('K',l) for l in (10,15,20)],X,[over(X,l) for l in (10,15,20)],'; largest step grown most:',big[:4])
    far=[]; uneven=[]; blows=0
    for (a,p,s),v in fr.items():
        if a!='K' or not s.startswith('combat:strike:') or s.endswith('_block'): continue
        u=fr[X,p,s]
        if len(u)!=len(v) or any(x['now']!=y['now'] for x,y in zip(v,u)): uneven.append((p,s,len(v),len(u))); continue
        i=0
        while i<len(v):
            j=i
            while j<len(v) and v[j]['now']==v[i]['now']: j+=1
            if not v[i]['now'].endswith('_idle') and j-i>5:
                z,q,h=max((float(v[x][f'hand_{h}z']),x,h) for x in range(i,j) for h in 'lr'); blows+=1
                far.append((100*math.dist(*[[float(w[q][f'hand_{h}{c}']) for c in 'xyz'] for w in (v,u)]),p,s[7:],v[q]['now']))
            i=j
    far.sort(reverse=True)
    rule(5,not uneven and blows>=79*4 and far[0][0]<=2,f'the striking hand at its farthest, {X} off K, cm, of {blows} blows the largest:',[(round(d,2),*x) for d,*x in far[:3]],'; blows that cannot be laid side by side',len(uneven),uneven[:3])
    h=[r for (a,p,s),v in fr.items() if a==X and s==SL for r in v if float(r['h_tried'])>0]
    print('   told: frames the arc was solved in',len(h),', clear in',sum(float(r['h_clear'])>0 for r in h),', the elbow turned by, degrees, at most',max((abs(float(r['h_deg'])) for r in h),default=0))
    if not h: ok[0]=False; print('   THE ARC WAS NEVER SOLVED IN THE STEP: no reading of this form')
    print(X,'RULES 1 TO 5','HOLD (its pictures decide with them)' if all(ok.values()) else 'FAIL: IT IS OUT IN THIS FORM')
