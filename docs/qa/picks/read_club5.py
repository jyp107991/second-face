"""read_club5.py <folder with the four parts>: club pick 5's rules W1, C1 and 2 to 5. Written 2026-12-27, before any run of it."""
import sys,glob,csv,json,re,math,collections
D=sys.argv[1]; cells=collections.defaultdict(dict); fr=collections.defaultdict(list)
for f in sorted(set(glob.glob(D+'/**/motion_gate_club5_[1-4][ab]_*.json',recursive=True))):
    m=re.search(r'motion_gate_club5_[1-4][ab]_(KM|W|WC)\.json$',f); j=json.load(open(f)) if m else None
    if isinstance(j,list):
        for r in j:
            if 'measure' in r and ':club2' in r['state']: cells[m[1]][r['person'],r['state'],r['measure']]=r
for f in sorted(set(glob.glob(D+'/**/club5_[1-4]_frames.csv',recursive=True))):
    for r in csv.DictReader(open(f)): fr[r['arm'],r['person'].removeprefix('gate_')].append(r)   # (the frames name the body in the scene: gate_<person>)
arms=('KM','W','WC'); who={a:{k[0] for k in cells[a]} for a in arms}; seen={a:{p for x,p in fr if x==a} for a in arms}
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
def judge(name,a,b):
    X,Y=cells[a],cells[b]; ks=[k for k in X if k in Y]; c=[k for k in ks if bad(X[k]) and not bad(Y[k])]; o=[k for k in ks if bad(Y[k]) and not bad(X[k])]
    print(f'\n{name}: {b} against {a}: {len(ks)} cells ({len(set(X)^set(Y))} in one arm only), failing {sum(bad(X[k]) for k in ks)} -> {sum(bad(Y[k]) for k in ks)}'); ok=[]
    c1=[k for k in ks if k[2]=='C1']; cc=[k for k in c if k[2]=='C1']; oc=[k for k in o if k[2]=='C1']
    for s in sorted({k[1] for k in c1 if bad(X[k]) or bad(Y[k])}): print('   C1',s,'women',[sum(bad(q[k]) for k in c1 if k[1]==s and woman(k[0])) for q in(X,Y)],'men',[sum(bad(q[k]) for k in c1 if k[1]==s and not woman(k[0])) for q in(X,Y)])
    if name=='W': t=[k for k in c1 if k[1]=='combat:cover:club2' and woman(k[0]) and bad(X[k])]; g=[k for k in t if k in cc]; ok.append(bool(t) and 2*len(g)>=len(t)); print('W1. women in cover close',len(g),'of',len(t),'holds' if ok[-1] else 'FAILS')
    else: t=[k for k in c1 if k[1]=='combat:cover_up:club2' and not woman(k[0]) and bad(X[k])]; g=[k for k in t if k in cc]; ok.append(bool(t) and 2*len(g)>=len(t) and len(cc)>=15); print('C1. men up from cover close',len(g),'of',len(t),'; in all states',len(cc),'holds' if ok[-1] else 'FAILS')
    per=collections.Counter(k[1] for k in oc); ok.append(4*len(oc)<=len(cc) and max(per.values(),default=0)<=2); print('2. C1 opens',len(oc),'closes',len(cc),per.most_common(3),'holds' if ok[-1] else 'FAILS')
    ot=[k for k in o if k[2]!='C1']; ok.append(len(ot)<=3 and not any(k[2] in('WG1','WG2') for k in ot)); print('3. others open',len(ot),ot[:5],'close',len(c)-len(cc),'holds' if ok[-1] else 'FAILS')
    w=[(round(far[b,p],1),round(far[a,p],1),p) for p in sorted(who[a]) if far[b,p]>max(2.,far[a,p])]; ok.append(not w); print('4. off hand further than 2 cm and than before on',len(w),sorted(w)[-4:],'holds' if ok[-1] else 'FAILS')
    n={q:[sum(x>l for p in who[a] for x in T[q,p]) for l in(15,10)] for q in(a,b)}; ok.append(sum(len(T[a,p]) for p in who[a])>2000 and n[b][0]<=n[a][0] and n[b][1]<=1.1*n[a][1]); print('5. frames over 15 and 10 deg',n[a],'->',n[b],'holds' if ok[-1] else 'FAILS')
    print(name,'holds rules 1 to 5' if all(ok) else 'FAILS'); return all(ok)
judge('W','KM','W'); judge('C','W','WC')
print('\ntold, not a rule: the collar stands forward most',max(float(r['collar']) for (a,_),v in fr.items() if a=='WC' for r in v),'deg')
