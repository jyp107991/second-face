"""read_kick2.py <the folders of the four parts>: kick pick 2's rules 1 to 4 (kick2.txt). Written 2026-12-28, before any run of it."""
import sys,glob,csv,json,re,math,collections,statistics as st
C=collections.defaultdict(dict); W=collections.defaultdict(list); got=set()
for d in sys.argv[1:]:
    for f in sorted(glob.glob(d+'/**/motion_gate_kick2_*_*.json',recursive=True)):
        m=re.search(r'kick2_(\d)_([AKB])\.json$',f)
        if not m: continue
        for r in json.load(open(f)):
            if 'measure' in r: C[m[2]][r['person'].replace('gate_',''),r['state'],r['measure']]=r
    for f in sorted(glob.glob(d+'/**/kick2_*_frames.csv',recursive=True)):
        got.add(re.search(r'kick2_(\d_[AKB])',f)[1])
        for r in csv.DictReader(open(f)): W[r['arm'],r['person']].append(r)
who={a:{k[0] for k in C[a]} for a in 'AKB'}
if len(got)!=24 or any(len(who[a])!=79 for a in 'AKB') or any(len({p for x,p in W if x==a})!=79 for a in 'AKB'):
    sys.exit(f"not whole: {len(got)} of 24 files, people {[len(who[a]) for a in 'AKB']}: no reading")
bad=lambda a,k: not C[a][k]['pass']; ks=[k for k in C['A'] if k in C['K'] and k in C['B']]
print(len(ks),'cells in all three;',len(set(C['A'])^set(C['K'])),'in one of A and K only; failing A',sum(bad('A',k) for k in ks),'K',sum(bad('K',k) for k in ks),'B',sum(bad('B',k) for k in ks))
op=[k for k in ks if bad('K',k) and not bad('A',k) and not bad('B',k)]; cl=[k for k in ks if not bad('K',k) and bad('A',k) and bad('B',k)]
P=lambda k,a='K': f"{k[0]} {k[1]} {k[2]} p98 {float(C['A'][k]['p98']):.2f} -> {float(C[a][k]['p98']):.2f}"
aim=lambda k: k[1].startswith('combat:aim'); H={}
f=[k for k in ks if k[2]=='C1' and aim(k) and bad('K',k)]; o=[k for k in op if k[2]=='C1' and not aim(k)]
H[1]=not f and len(o)<=1; print('1. C1 failing in the aim in K',[P(k) for k in f],'(in A',sum(bad('A',k) for k in ks if k[2]=='C1' and aim(k)),'); opened elsewhere',[P(k) for k in o],'; closed',[P(k) for k in cl if k[2]=='C1'])
o=[k for k in op if k[2]!='C1']; per=collections.Counter(k[2] for k in o)
H[2]=len(o)<=2 and not any(k[2] in('WG1','WG2') for k in o) and max(per.values(),default=0)<=1 and sum(bad('K',k) for k in ks)<=max(sum(bad(a,k) for k in ks) for a in 'AB')
print('2. others opened',len(o),[P(k) for k in o][:8],'closed',len([k for k in cl if k[2]!='C1']))
v=lambda s:[float(x) for x in s.split(';')]; E=math.exp(1/6); slip={}; back=collections.defaultdict(list); hip=collections.defaultdict(list)
for (a,p),R in W.items():
    R.sort(key=lambda r:int(r['frame'])); worst=0.
    for i in range(1,len(R)):
        b,c=R[i-1],R[i]; up=float(c['recoil'])*E-float(b['recoil'])
        if int(c['frame'])-int(b['frame'])!=1 or up<2: continue   # (a round fired in this frame: the degrees added)
        g,h=(-(v(c[x])[2]-v(b[x])[2])*100 for x in('gun','hips'))
        d=float(c['recoil'])*E-float(b['recoil'])*E   # the pose's own degrees, this frame less the last
        if d>1: back[a,p].append(g/d); hip[a,p].append(h/d)
        for r in R[i:i+19]:
            if int(r['frame'])-int(c['frame'])>18: break
            for foot in('footL','footR'): worst=max(worst,math.dist(v(r[foot]),v(b[foot])))
    slip[a,p]=worst*1000
if any(len(back[a,p])<3 for a in 'AKB' for p in who['A']): sys.exit('fewer than three of the four rounds read of somebody: no reading')
f=sorted((round(slip['K',p]-max(slip['A',p],slip['B',p]),1),p) for p in who['A']); H[3]=f[-1][0]<=2; print('3. an ankle further than in A and B, mm, most:',f[-3:],'; most in A %.1f, K %.1f'%(max(slip['A',p] for p in who['A']),max(slip['K',p] for p in who['A'])))
M={a:sorted((st.median(back[a,p]),p) for p in who['A']) for a in 'AK'}; sh=[st.median(hip['K',p])/st.median(back['K',p]) for p in who['A']]
m=st.median(x for x,_ in M['K']); H[4]=.33<=m<=.39 and M['K'][0][0]>=.27 and M['K'][-1][0]<=.45 and .66<=st.median(sh)<=.86
print('4. gun back a degree, cm: A middle %.3f (%.3f to %.3f), K middle %.3f (%.3f %s to %.3f %s); the hips\' share in K %.2f (%.2f to %.2f)'%(st.median(x for x,_ in M['A']),M['A'][0][0],M['A'][-1][0],m,*M['K'][0],*M['K'][-1],st.median(sh),min(sh),max(sh)))
print({k:'holds' if x else 'FAILS' for k,x in H.items()})
