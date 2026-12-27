"""read_club7.py <folder with the four parts>: club pick 7's rules 1 to 4 (B against EM) and 6 to 10 (BH against B). Written 2026-12-27, before any run of it."""
import sys,glob,csv,json,re,math,collections
D=sys.argv[1]; ARMS=('EM','B','BH'); cells=collections.defaultdict(dict); T={}; P={}; far={}; seen=collections.defaultdict(set)
for f in sorted(set(glob.glob(D+'/**/motion_gate_club7_[1-4][ab]_*.json',recursive=True))):
    m=re.search(r'motion_gate_club7_[1-4][ab]_(EM|B|BH)\.json$',f); j=json.load(open(f)) if m else None
    if isinstance(j,list):
        for r in j:
            if 'measure' in r and (':club2' in r['state'] or ':rifle' in r['state']): cells[m[1]][r['person'],r['state'],r['measure']]=r
fr=collections.defaultdict(list)
for f in sorted(set(glob.glob(D+'/**/club7_[1-4]_frames.csv',recursive=True))):
    for r in csv.DictReader(open(f)): fr[r['arm'],r['person'].removeprefix('gate_')].append(r)   # (the frames name the body in the scene: gate_<person>)
def turns(rows):   # how far the off upper arm turns from one frame to the next in the chest's frame, within a state: (degrees, in the passage, with the club, state and move)
    out=[]; last=None
    for r in sorted(rows,key=lambda r:int(r['frame'])):
        v=[float(r['el_'+c])-float(r['sh_'+c]) for c in 'xyz']; n=math.sqrt(sum(x*x for x in v)) or 1.; v=[x/n for x in v]; h=float(r['hold'])
        if last and int(r['frame'])-last[0]==1 and r['state']==last[1]:
            out.append((math.degrees(math.acos(max(-1.,min(1.,sum(a*b for a,b in zip(v,last[2])))))),h!=last[3],':club2' in r['state'],r['state']+' '+r['now']))
        last=(int(r['frame']),r['state'],v,h)
    return out
for k,v in fr.items():
    seen[k[0]].add(k[1]); T[k]=turns(v)
    for club in (True,False): far[k+(club,)]=max((100*float(r['off_error']) for r in v if (':club2' in r['state'])==club and float(r['off_error'])>=0),default=None)
who={a:{k[0] for k in cells[a]} for a in ARMS}
if any(len(who[a])!=79 or seen[a]!=who[a] for a in ARMS): sys.exit(f"not whole: people {[len(who[a]) for a in ARMS]}, frames of {[len(seen[a]) for a in ARMS]}: no reading")
if any(v is None for v in far.values()): sys.exit(f"no reading of the off hand for {[k for k,v in far.items() if v is None][:4]}: no reading")
bad=lambda r: not r['pass']; woman=lambda p: 'Female' in p or p.startswith('rel_F'); people=sorted(who['EM']); ok={}
def rule(n,good,*say): ok[n]=bool(good); print(f'{n}.',*say,'holds' if good else 'FAILS')
def change(x,y,club=None):
    X,Y=cells[x],cells[y]; ks=[k for k in X if k in Y and (club is None or (':club2' in k[1])==club)]
    return ks,[k for k in ks if bad(X[k]) and not bad(Y[k])],[k for k in ks if bad(Y[k]) and not bad(X[k])]
def over(a,l,passage=False,club=None): return sum(d>l and (p or not passage) and (club is None or c==club) for w in people for d,p,c,_ in T[a,w])
for a in ARMS: print(a,'failing',sum(bad(r) for r in cells[a].values()),'of',len(cells[a]),'; jumps over 15 by move',collections.Counter(s for w in people for d,_,_,s in T[a,w] if d>15).most_common(5))
print('B against EM')
n={a:[over(a,20,True),over(a,15,True),over(a,15)] for a in ARMS}
rule(1,n['EM'][0]>=100 and 20*n['B'][0]<=n['EM'][0] and n['B'][1]<=n['EM'][1] and n['B'][2]<=n['EM'][2],'in the passages over 20, over 15, and everywhere over 15',n)
ks,c,o=change('EM','B'); oc=[k for k in o if k[2]=='C1']; cc=[k for k in c if k[2]=='C1']; per=collections.Counter(k[1] for k in oc)
rule(2,len(cc)>=len(oc) and max(per.values(),default=0)<=2,'C1 closes',len(cc),'opens',len(oc),per.most_common(4),oc[:6])
ot=[k for k in o if k[2]!='C1']; rule(3,len(ot)<=3 and not any(k[2] in('WG1','WG2') for k in ot),'others open',len(ot),ot[:5],'close',len(c)-len(cc))
def off(x,y): return sorted((round(far[y,p,q],1),round(far[x,p,q],1),p,'club' if q else 'long gun') for p in people for q in ((True,False) if x=='EM' else (True,)) if far[y,p,q]>max(2.,far[x,p,q]))
w=off('EM','B'); rule(4,not w,'off hand further than 2 cm and than before on',len(w),w[-4:])
print('BH against B')
ks,c,o=change('B','BH',True); X,Y=cells['B'],cells['BH']; cc=[k for k in c if k[2]=='C1']; oc=[k for k in o if k[2]=='C1']; hold=lambda k: k[1] not in('combat:strike2:club2','combat:dodge_block:club2','combat:dodge:club2_block')
t=[k for k in ks if k[2]=='C1' and k[1]=='combat:cover_up:club2' and not woman(k[0]) and bad(X[k])]; g=[k for k in t if k in cc]; h=sum(hold(k) for k in cc)
rule(6,h>=8 and bool(t) and 2*len(g)>=len(t),'C1 in the holds closes',h,'; men up from cover close',len(g),'of',len(t))
per=collections.Counter(k[1] for k in oc); blow=[sum(k[1]=='combat:strike2:club2' for k in q) for q in(cc,oc)]
rule(7,4*len(oc)<=len(cc) and max(per.values(),default=0)<=2 and blow[1]<=blow[0],'C1 opens',len(oc),'closes',len(cc),per.most_common(3),'; in the blow closes, opens',blow)
ot=[k for k in o if k[2]!='C1']; rule(8,len(ot)<=3 and not any(k[2] in('WG1','WG2') for k in ot),'others open',len(ot),ot[:5],'close',len(c)-len(cc))
w=off('B','BH'); rule(9,not w,'off hand further than 2 cm and than before on',len(w),w[-4:])
q={a:[over(a,15,club=True),over(a,10,club=True)] for a in ('B','BH')}; rule(10,q['BH'][0]<=1.05*q['B'][0] and q['BH'][1]<=1.1*q['B'][1],'with the club, frames over 15 and 10 degrees',q)
one=all(ok[i] for i in (1,2,3,4)); two=all(ok[i] for i in (6,7,8,9,10)); print('B: RULES 1 TO 4','HOLD' if one else 'FAIL: B AND H ARE OUT','; H: RULES 6 TO 10','HOLD' if two else 'FAIL: H IS OUT')
