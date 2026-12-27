"""read_lower5.py <folders,> <lower pick 4's folders,>: lower pick 5's rules 1 to 4, 6 and 7 and way pick 7's rules 3 and 4 on the parts fetched. Written 2026-12-27, before any run of the trial.
frames: $RUNS/<folder>/**/lower5_<part>_frames.csv; cells: motion_gate_lower5_<part>_<arm>.json"""
import sys,glob,csv,json,re,os,collections
D=os.environ.get('RUNS','runs')+'/'; fo=sys.argv[1].split(','); A,R='Ar','Er'; old=sys.argv[2].split(',') if len(sys.argv)>2 else []
fr=collections.defaultdict(list); cells=collections.defaultdict(dict); parts=set()
for d in fo:
    if not os.path.isdir(D+d): sys.exit(f'{d}: not fetched')
    for f in sorted(set(glob.glob(D+d+'/**/lower5_*frames.csv',recursive=True))):
        parts.add(re.search(r'lower\d_(\d+)_',f)[1] if re.search(r'lower\d_(\d+)_',f) else f)
        for x in csv.DictReader(open(f)): fr[x['arm'],x['person']].append((float(x['t']),x['state'],float(x['step_l']),float(x['step_r']),float(x['off_cm']),float(x['gun_pitch'])))
    for f in glob.glob(D+d+'/**/motion_gate_lower5_*.json',recursive=True):
        m=re.search(r'motion_gate_lower5_\d+_(\w+)\.json$',f); j=json.load(open(f))
        if m and isinstance(j,list):
            for r in j:
                if 'measure' in r: cells[m[1]][r['person'],r['state'],r['measure']]=r
who={a:{p for x,p in fr if x==a} for a in(A,R)}; print('parts',sorted(parts),'people',{a:len(w) for a,w in who.items()},'cells',{a:len(c) for a,c in cells.items()})
if not who[A] or who[A]!=who[R]: sys.exit('the two arms do not hold the same people: no reading')
def runs(rows):   # every aim, lowering and first second of the ready after it, in order
    rows=sorted(set(rows)); out=[]; cur=[]
    for r in rows:
        if cur and (r[0]-cur[-1][0]>.1 or (r[1]!='rifle_idle' and cur[-1][1]=='rifle_idle')): out.append(cur); cur=[]
        cur.append(r)
    out.append(cur); return [c for c in out if any(x[1]=='rifle_lower' for x in c)]
res={}
for a in(A,R):
    big=ten=n=0; worst=(0,''); dip=[]; off=[]; cut=0
    for p in sorted(who[a]):
        for c in runs(fr[a,p]):
            n+=1; lo=[x for x in c if x[1]=='rifle_lower']; re_=[x for x in c if x[1]=='rifle_idle' and x[0]>lo[-1][0]]; am=[x for x in c if x[1]=='rifle_aim' and x[0]<lo[0][0]]
            if not re_: cut+=1; continue
            w=lo+[x for x in re_ if x[0]<=lo[-1][0]+.5]
            for x in w:
                s=max(x[2],x[3]); big+=s>15; ten+=s>10; worst=max(worst,(s,p))
            low=min(x[5] for x in lo+re_)-re_[-1][5]; dip.append((round(low,1),p)); o=max(x[4] for x in lo); lim=max(2.,max((x[4] for x in am if x[0]>=lo[0][0]-.5),default=2.)); off.append((round(o-lim,2),round(o,1),p))
    res[a]=(big,ten); print(f'{a}: {n} lowerings ({cut} cut before the ready); frames over 15 deg {big}, over 10 {ten}, most {worst}; furthest under the end of the ready {min(dip) if dip else None}; off hand past its limit {max(off) if off else None}')
    if a==R:
        print('rule 1:','holds' if big==0 and ten<=.1*res[A][1] else 'FAILS'); bad=[d for d in dip if d[0]<-3]; print('rule 2:','holds' if dip and not bad else 'FAILS',bad[:6]); b=[x for x in off if x[0]>0]; print('rule 3:','holds' if off and not b else 'FAILS',len(b),sorted(b)[::-1][:6])
def cmp(a,b,sel=lambda k:True):
    X,Y=cells[a],cells[b]; ks=[k for k in X if k in Y and sel(k)]; f=lambda r: not r['pass']
    return [k for k in ks if f(X[k]) and not f(Y[k])],[k for k in ks if f(Y[k]) and not f(X[k])],[k for k in ks if f(X[k])],len(ks),len(set(X)^set(Y))
st=lambda L: collections.Counter((k[1],k[2]) for k in L)
if cells[A] and cells[R]:
    c,o,was,n,odd=cmp(A,R); lw=[k for k in was if k[1]=='combat:lower:rifle' and k[2]=='C1']; lc=[k for k in c if k in lw]; per=collections.Counter(k[1] for k in {(k[0],k[1]) for k in o}); 
    print(f'rule 4: {n} cells ({odd} in one arm only), {len(was)} fail -> close {len(c)}, open {len(o)}; the lowering\'s clipping {len(lc)} of {len(lw)}; most people opened in a state {per.most_common(3)}:','holds' if lw and len(lc)*2>=len(lw) and (not per or per.most_common(1)[0][1]<=2) and len(o)<=5 else 'FAILS'); print('  opened',[(k[0],k[1].replace('combat:',''),k[2],cells[R][k].get('p98')) for k in o][:14])
else: print('rule 4: NOT READ')
if cells['E'] and cells['EM']:
    c,o,was,n,odd=cmp('E','EM'); c1c,c1o=([k for k in L if k[2]=='C1'] for L in(c,o)); per=collections.Counter(k[1] for k in {(k[0],k[1]) for k in o}); ot=[k for k in o if k[2]!='C1']
    print(f'way pick 7, {n} cells ({odd} in one arm only): C1 closes {len(c1c)}, opens {len(c1o)}; most people opened in a state {per.most_common(3)}; rule 3:','holds' if len(c1c)>=len(c1o) and (not per or per.most_common(1)[0][1]<=2) else 'FAILS',f'| other measures opened {len(ot)}; rule 4:','holds' if len(ot)<=5 else 'FAILS'); print('  opened',[(k[0],k[1].replace('combat:',''),k[2]) for k in o][:14])
# 6. the aim itself
aim={a:[(max(x[2],x[3]),p) for p in who[a] for x in fr[a,p] if x[1]=='rifle_aim'] for a in(A,R)}; big={a:sum(v[0]>15 for v in L) for a,L in aim.items()}; ten={a:sum(v[0]>10 for v in L) for a,L in aim.items()}
print(f'rule 6: while the gun is on its target {A}: over 15 {big[A]}, over 10 {ten[A]}; {R}: over 15 {big[R]}, over 10 {ten[R]}, most {max(aim[R]) if aim[R] else None}:','holds' if aim[R] and big[R]==0 and ten[R]<=.1*ten[A] else 'FAILS')
# 7. everything else, against lower pick 4's K, the same tree but for the memory
for d in old:
    if not os.path.isdir(D+d): sys.exit(f'{d}: not fetched')
    for f in glob.glob(D+d+'/**/motion_gate_lower4_*.json',recursive=True):
        m=re.search(r'motion_gate_lower4_\d+_(Ar|K)\.json$',f)
        if m:
            for r in json.load(open(f)):
                if 'measure' in r: cells['old'+m[1]][r['person'],r['state'],r['measure']]=r
if cells['oldK'] and cells['E']:
    bad=lambda a:{k for k,r in cells[a].items() if not r['pass']}; same=set(cells['oldAr'])==set(cells[A]) and bad('oldAr')==bad(A); print('the comparison: Ar then and now',len(cells['oldAr']),len(cells[A]),'cells, failing',len(bad('oldAr')),len(bad(A)),'the same' if same else 'NOT THE SAME: rule 7 is not read')
    c,o,was,n,odd=cmp('oldK','E'); c1c,c1o=([k for k in L if k[2]=='C1'] for L in(c,o)); per=collections.Counter(k[1] for k in {(k[0],k[1]) for k in o}); ot=[k for k in o if k[2]!='C1']
    print(f'rule 7, {n} cells ({odd} in one only), {len(was)} fail: C1 closes {len(c1c)}, opens {len(c1o)}; most people opened in a state {per.most_common(3)}; other measures close {len(c)-len(c1c)}, open {len(ot)}:','NOT READ' if not same or odd else 'holds' if len(c1c)>=len(c1o) and (not per or per.most_common(1)[0][1]<=2) and len(ot)<=5 else 'FAILS'); print('  opened',sorted(o)[:20])
else: print('rule 7: NOT READ')
