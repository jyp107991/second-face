"""read_club8.py <folder with the four parts>: club pick 8's rules 1 to 4 (N against EM). Written 2026-12-27, before any run of it."""
import sys,glob,csv,json,re,math,collections
D=sys.argv[1]; ARMS=('EM','N'); cells=collections.defaultdict(dict); fr=collections.defaultdict(list)
for f in sorted(set(glob.glob(D+'/**/motion_gate_club8_[1-4][ab]_*.json',recursive=True))):
    m=re.search(r'motion_gate_club8_[1-4][ab]_(EM|N)\.json$',f); j=json.load(open(f)) if m else None
    if isinstance(j,list):
        for r in j:
            if 'measure' in r and ':club2' in r['state']: cells[m[1]][r['person'],r['state'],r['measure']]=r
for f in sorted(set(glob.glob(D+'/**/club8_[1-4]_frames.csv',recursive=True))):
    for r in csv.DictReader(open(f)): fr[r['arm'],r['person'].removeprefix('gate_')].append(r)
def turns(rows):   # how far either upper arm turns from one frame to the next in the chest's frame, within a state: (degrees, which arm, the hold whole on both, state, move)
    out=[]; last=None
    for r in sorted(rows,key=lambda r:int(r['frame'])):
        v={}
        for arm,s,e in (('off','sh_','el_'),('main','msh_','mel_')):
            q=[float(r[e+c])-float(r[s+c]) for c in 'xyz']; n=math.sqrt(sum(x*x for x in q)) or 1.; v[arm]=[x/n for x in q]
        h=float(r['hold'])>=.999
        if last and int(r['frame'])-last[0]==1 and r['state']==last[1]:
            for arm in v: out.append((math.degrees(math.acos(max(-1.,min(1.,sum(a*b for a,b in zip(v[arm],last[2][arm])))))),arm,h and last[3],r['state'],r['now']))
        last=(int(r['frame']),r['state'],v,h)
    return out
T={k:turns(v) for k,v in fr.items()}; far={k:max((100*float(r['off_error']) for r in v if float(r['off_error'])>=0),default=None) for k,v in fr.items()}
who={a:{k[0] for k in cells[a]} for a in ARMS}; seen={a:{k[1] for k in fr if k[0]==a} for a in ARMS}
if any(len(who[a])!=79 or seen[a]!=who[a] for a in ARMS): sys.exit(f"not whole: people {[len(who[a]) for a in ARMS]}, frames of {[len(seen[a]) for a in ARMS]}: no reading")
if any(v is None for v in far.values()): sys.exit("no reading of the off hand: no reading")
people=sorted(who['EM']); ok={}; bad=lambda r: not r['pass']
def rule(n,good,*say): ok[n]=bool(good); print(f'{n}.',*say,'holds' if good else 'FAILS')
CR=('combat:cover:club2','combat:cover_up:club2')
def over(a,l,crouch,arm=None): return sum(d>l and (not crouch or (h and s in CR)) and arm in(None,w) for p in people for d,w,h,s,_ in T[a,p])
for a in ARMS: print(a,'failing',sum(bad(r) for r in cells[a].values()),'of',len(cells[a]),'; steps over 15 by move',collections.Counter(s[7:]+' '+n for p in people for d,_,_,s,n in T[a,p] if d>15).most_common(6))
n={a:dict(crouch15=over(a,15,True),crouch10=over(a,10,True),all15=over(a,15,False),main15=over(a,15,True,'main')) for a in ARMS}; e,x=n['EM'],n['N']
if e['crouch15']<50: sys.exit(f"the flicker is not found in EM ({e}): no reading")
per={a:collections.Counter((p,s) for p in people for d,_,h,s,_ in T[a,p] if d>15 and h and s in CR) for a in ARMS}; many={a:sum(v>2 for v in per[a].values()) for a in ARMS}
rule(1,4*x['crouch15']<=e['crouch15'] and not many['N'] and x['all15']<=e['all15'],n,'; people and states with more than two',many,per['N'].most_common(3))
X,Y=cells['EM'],cells['N']; ks=[k for k in X if k in Y]; c=[k for k in ks if bad(X[k]) and not bad(Y[k])]; o=[k for k in ks if bad(Y[k]) and not bad(X[k])]
oc=[k for k in o if k[2]=='C1']; cc=[k for k in c if k[2]=='C1']; per=collections.Counter(k[1] for k in oc)
rule(2,len(cc)>=len(oc) and max(per.values(),default=0)<=2,'C1 closes',len(cc),collections.Counter(k[1] for k in cc).most_common(4),'opens',len(oc),per.most_common(4),oc[:6])
ot=[k for k in o if k[2]!='C1']; rule(3,len(ot)<=3 and not any(k[2] in('WG1','WG2') for k in ot),'others open',len(ot),ot[:5],'close',len(c)-len(cc))
w=sorted((round(far['N',p],1),round(far['EM',p],1),p) for p in people if far['N',p]>max(2.,far['EM',p])); rule(4,not w,'off hand further than 2 cm and than before on',len(w),w[-4:])
print('N: RULES 1 TO 4','HOLD' if all(ok.values()) else 'FAIL: N IS OUT')
