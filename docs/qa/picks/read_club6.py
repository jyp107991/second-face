"""read_club6.py <folder with the four parts>: club pick 6's rules 1 to 5. Written 2026-12-27, before any run of it."""
import sys,glob,csv,json,re,math,collections
D=sys.argv[1]; cells=collections.defaultdict(dict); fr=collections.defaultdict(list)
for f in sorted(set(glob.glob(D+'/**/motion_gate_club6_[1-4][ab]_*.json',recursive=True))):
    m=re.search(r'motion_gate_club6_[1-4][ab]_(EM|H)\.json$',f); j=json.load(open(f)) if m else None
    if isinstance(j,list):
        for r in j:
            if 'measure' in r and ':club2' in r['state']: cells[m[1]][r['person'],r['state'],r['measure']]=r
for f in sorted(set(glob.glob(D+'/**/club6_[1-4]_frames.csv',recursive=True))):
    for r in csv.DictReader(open(f)): fr[r['arm'],r['person'].removeprefix('gate_')].append(r)   # (the frames name the body in the scene: gate_<person>)
arms=('EM','H'); who={a:{k[0] for k in cells[a]} for a in arms}; seen={a:{p for x,p in fr if x==a} for a in arms}
if any(len(who[a])!=79 or len(seen[a])!=79 for a in arms): sys.exit(f"not whole: people {[len(who[a]) for a in arms]}, frames of {[len(seen[a]) for a in arms]}: no reading")
bad=lambda r: not r['pass']; woman=lambda p: 'Female' in p or p.startswith('rel_F')
def turns(rows):   # how far the off upper arm turns from one frame to the next in the chest's frame, within a state
    out=[]; last=None
    for r in sorted(rows,key=lambda r:(int(r['frame']))):
        v=[float(r['el_'+c])-float(r['sh_'+c]) for c in 'xyz']; n=math.sqrt(sum(x*x for x in v)) or 1.; v=[x/n for x in v]
        if last and int(r['frame'])-last[0]==1 and r['state']==last[1]: out.append(math.degrees(math.acos(max(-1.,min(1.,sum(a*b for a,b in zip(v,last[2])))))))
        last=(int(r['frame']),r['state'],v)
    return out
T={k:turns(v) for k,v in fr.items()}; far={k:max((100*float(r['off_error']) for r in v if float(r['off_error'])>=0),default=None) for k,v in fr.items()}
if any(v is None for v in far.values()): sys.exit(f"no reading of the off hand for {[k for k,v in far.items() if v is None][:4]}: no reading")
X,Y=cells['EM'],cells['H']; ks=[k for k in X if k in Y]; c=[k for k in ks if bad(X[k]) and not bad(Y[k])]; o=[k for k in ks if bad(Y[k]) and not bad(X[k])]; ok=[]
print(f'{len(ks)} cells ({len(set(X)^set(Y))} in one arm only), failing {sum(bad(X[k]) for k in ks)} -> {sum(bad(Y[k]) for k in ks)}')
c1=[k for k in ks if k[2]=='C1']; cc=[k for k in c if k[2]=='C1']; oc=[k for k in o if k[2]=='C1']; hold=lambda k: k[1] not in('combat:strike2:club2','combat:dodge_block:club2')
for s in sorted({k[1] for k in c1 if bad(X[k]) or bad(Y[k])}): print('   C1',s,'women',[sum(bad(q[k]) for k in c1 if k[1]==s and woman(k[0])) for q in(X,Y)],'men',[sum(bad(q[k]) for k in c1 if k[1]==s and not woman(k[0])) for q in(X,Y)])
def rule(n,good,*say): ok.append(bool(good)); print(f'{n}.',*say,'holds' if good else 'FAILS')
t=[k for k in c1 if k[1]=='combat:cover_up:club2' and not woman(k[0]) and bad(X[k])]; g=[k for k in t if k in cc]; h=sum(hold(k) for k in cc)
rule(1,h>=8 and bool(t) and 2*len(g)>=len(t),'C1 in the holds closes',h,'; men up from cover close',len(g),'of',len(t))
per=collections.Counter(k[1] for k in oc); blow=[sum(k[1]=='combat:strike2:club2' for k in q) for q in(cc,oc)]
rule(2,4*len(oc)<=len(cc) and max(per.values(),default=0)<=2 and blow[1]<=blow[0],'C1 opens',len(oc),'closes',len(cc),per.most_common(3),'; in the blow closes, opens',blow)
ot=[k for k in o if k[2]!='C1']; rule(3,len(ot)<=3 and not any(k[2] in('WG1','WG2') for k in ot),'others open',len(ot),ot[:5],'close',len(c)-len(cc))
w=[(round(far['H',p],1),round(far['EM',p],1),p) for p in sorted(who['EM']) if far['H',p]>max(2.,far['EM',p])]; rule(4,not w,'off hand further than 2 cm and than before on',len(w),sorted(w)[-4:])
n={q:[sum(x>l for p in who['EM'] for x in T[q,p]) for l in(15,10)] for q in arms}; few=sum(len(T['EM',p]) for p in who['EM'])<=2000
rule(5,not few and n['H'][0]<=1.05*n['EM'][0] and n['H'][1]<=1.1*n['EM'][1],'frames over 15 and 10 degrees',n)
print('RULES 1 TO 5 HOLD' if all(ok) else 'OUT')
print('\ntold, not a rule: the collar stands forward most',max(float(r['collar']) for (a,_),v in fr.items() if a=='H' for r in v),'deg')
