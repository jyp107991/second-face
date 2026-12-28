"""read_blade1.py <folder with the four parts>: blade pick 1's rules 1 to 5, M against K. Written 2026-12-28, before any run of it."""
import sys,glob,csv,json,re,math,collections
D=sys.argv[1]; ARMS=('K','M'); cells=collections.defaultdict(dict); fr=collections.defaultdict(list)
for f in sorted(set(glob.glob(D+'/**/motion_gate_blade1_[1-4][ab]_*.json',recursive=True))):
    m=re.search(r'motion_gate_blade1_[1-4][ab]_(K|M)\.json$',f); j=json.load(open(f)) if m else None
    if isinstance(j,list):
        for r in j:
            if 'measure' in r and r['state'].startswith('combat:'): cells[m[1]][r['person'],r['state'],r['measure']]=r
for f in sorted(set(glob.glob(D+'/**/blade1_[1-4]_frames.csv',recursive=True))):
    for r in csv.DictReader(open(f)): fr[r['arm'],r['person'].removeprefix('gate_'),r['state']].append(r)
for v in fr.values(): v.sort(key=lambda r:int(r['frame']))
who={a:{k[0] for k in cells[a]} for a in ARMS}; seen={a:{k[1] for k in fr if k[0]==a} for a in ARMS}
if any(len(who[a])!=79 or seen[a]!=who[a] for a in ARMS): sys.exit(f"not whole: people {[len(who[a]) for a in ARMS]}, frames of {[len(seen[a]) for a in ARMS]}: no reading")
bad=lambda r: not r['pass']; IN=lambda s: s.split(':')[1] in ('strike','dodge')
K,M=cells['K'],cells['M']; ks=[k for k in K if k in M]
for a in ARMS: print(a,'failing',sum(bad(r) for r in cells[a].values()),'of',len(cells[a]),collections.Counter((k[1][7:],k[2]) for k,r in cells[a].items() if bad(r)).most_common(10))
if len(ks)!=len(K) or len(ks)!=len(M): print('cells in one arm only:',len(K)-len(ks),len(M)-len(ks))
was=[k for k in ks if k[2]=='C1' and IN(k[1]) and bad(K[k])]
if len(was)<8: sys.exit(f'K has only {len(was)} contacts: not the tree this was written for: no reading')
# every frame of these states has to have been read, in both arms
got={a:[sum(r['c1_cm']!='' for r in v)/len(v) for k,v in fr.items() if k[0]==a] for a in ARMS}
if any(min(got[a])<.9 for a in ARMS): sys.exit(f"a state with less than nine in ten of its frames read ({[round(min(got[a]),2) for a in ARMS]}): no reading")
ok={}
def rule(n,good,*say): ok[n]=bool(good); print(f'{n}.',*say,'holds' if good else 'FAILS')
cl=[k for k in was if not bad(M[k])]; op=[k for k in ks if bad(M[k]) and not bad(K[k])]; oc=[k for k in op if k[2]=='C1']; oo=[k for k in op if k[2]!='C1']
rule(1,len(cl)*3>=len(was)*2 and len(oc)<=2,f'of {len(was)} contacts {len(cl)} close, open {len(oc)}:',oc)
n={a:sum(float(r['c1_cm'])>.5 for k,v in fr.items() if k[0]==a for r in v if r['c1_cm']) for a in ARMS}
grew=[(k[0],k[1][7:],round(K[k]['max'],2),round(M[k]['max'],2)) for k in ks if k[2]=='C1' and IN(k[1]) and M[k]['max']>K[k]['max']+.3 and M[k]['max']>0.5]
rule(2,2*n['M']<=n['K'] and not grew,f"frames in contact: K {n['K']}, M {n['M']}; deepest grown:",grew)
rule(3,len(oo)<=2 and not any(k[2] in('WG1','WG2') for k in oo),'others open',oo,'; others close',sum(bad(K[k]) and not bad(M[k]) and k[2]!='C1' for k in ks))
def arms(r):
    v=[]
    for s in 'lr':
        q=[float(r[f'el_{s}{c}'])-float(r[f'up_{s}{c}']) for c in 'xyz']; m=math.sqrt(sum(x*x for x in q)) or 1.; v.append([x/m for x in q])
    return v
st={a:collections.Counter() for a in ARMS}; by={a:collections.Counter() for a in ARMS}
for k,v in fr.items():
    last=None
    for r in v:
        w=arms(r)
        if last and int(r['frame'])-last[0]==1:
            for x,y in zip(w,last[1]):
                d=math.degrees(math.acos(max(-1.,min(1.,sum(i*j for i,j in zip(x,y)))))); 
                for l in (10,15,20):
                    if d>l: st[k[0]][l]+=1
                if d>20: by[k[0]][k[1]]+=1
        last=(int(r['frame']),w)
rule(4,all(st['M'][l]<=1.05*st['K'][l] for l in (15,20)),'steps of an upper arm over 10, 15, 20 degrees a frame: K',[st['K'][l] for l in (10,15,20)],'M',[st['M'][l] for l in (10,15,20)],'; more of the last in M:',[(p,by['K'][p],c) for p,c in by['M'].most_common() if c>by['K'][p]][:8])
far=[]; uneven=[]; blows=0
for (a,p,s),v in fr.items():
    if a!='K' or not s.startswith('combat:strike:') or s.endswith('_block'): continue
    u=fr['M',p,s]
    if len(u)!=len(v) or any(x['now']!=y['now'] for x,y in zip(v,u)): uneven.append((p,s,len(v),len(u))); continue
    i=0
    while i<len(v):
        j=i
        while j<len(v) and v[j]['now']==v[i]['now']: j+=1
        if not v[i]['now'].endswith('_idle') and j-i>5:
            z,q,h=max((float(v[x][f'hand_{h}z']),x,h) for x in range(i,j) for h in 'lr'); blows+=1
            d=100*math.dist(*[[float(w[q][f'hand_{h}{c}']) for c in 'xyz'] for w in (v,u)]); far.append((d,p,s[7:],v[q]['now']))
        i=j
far.sort(reverse=True)
if uneven or blows<79*4: print('blows that cannot be laid side by side:',len(uneven),uneven[:5],'; laid side by side',blows)
rule(5,not uneven and blows>=79*4 and far and far[0][0]<=2,f'the striking hand at its farthest, M off K, cm, of {blows} blows the largest:',[(round(d,2),*x) for d,*x in far[:5]])
o={a:collections.Counter() for a in ARMS}
for (a,p,s),v in fr.items():
    for r in v:
        for h in 'lr':
            w,i=float(r['was_'+h]),float(r['is_'+h]); o[a]['deep by its own reading']+=w>.2; o[a]['of them out after more turns']+=w>.2 and i<=.2; o[a]['turns']+=float(r['turns_'+h]); o[a]['frames']+=1
print('   told: the rule itself:',{a:dict(o[a]) for a in ARMS})
print('   told: contacts, deepest, K then M:',[(k[0],k[1][7:],round(K[k]['max'],1),round(M[k]['max'],1)) for k in was])
print('RULES 1 TO 5','HOLD (its pictures decide with them)' if all(ok.values()) else 'FAIL: M IS OUT IN THIS FORM')
