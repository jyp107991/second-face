"""read_feet17.py <folder with the parts of Widens> [part ...]: feet pick 17's rules 1 to 3. Written 2026-12-27, before any run of it. With parts named, only those are asked for: a first look, never the verdict."""
import sys,glob,csv,json,collections,re
D=sys.argv[1]; parts=[int(x) for x in sys.argv[2:]] or list(range(1,9))
C={'A':{},'P':{}}; F=collections.defaultdict(list); have=set()
for f in sorted(set(glob.glob(D+'/**/motion_gate_widens_*_*.json',recursive=True))):
    m=re.search(r'motion_gate_widens_(\d)_([AP])\.json$',f)
    if not m or int(m[1]) not in parts: continue
    have.add((int(m[1]),m[2]))
    for r in json.load(open(f)):
        if 'measure' in r: C[m[2]][r['person'],r['state'],r['measure']]=r
for f in sorted(set(glob.glob(D+'/**/widens_*_frames.csv',recursive=True))):
    m=re.search(r'widens_(\d)_frames\.csv$',f)
    if m and int(m[1]) in parts:
        for r in csv.DictReader(open(f)):
            if ':after_throw:' in r['state'] or r['state'].startswith('combat:after_throw'): F[r['arm'],r['person'],r['state']].append(r)
# (corrected 2026-12-27 after part 1: the recorder keeps a state's name until the next one is named, so the frames ran on past the stance after the throw into the end of the fight and the drawing of the next weapon,
# which are no states of this trial. Read is the stance after the throw alone: until the fighter first leaves it.)
past={'A':set(),'P':set()}
for k,v in F.items():
    e=next((i for i,r in enumerate(v) if r['now']!=v[0]['now']),len(v))
    if any(r['how_l'] in '23' and r['how_r'] in '23' for r in v[e:]): past[k[0]].add(k[1:])
    del v[e:]
A,P=C['A'],C['P']
if have!={(k,a) for k in parts for a in 'AP'} or set(A)!=set(P) or (len(parts)==8 and len({k[0] for k in A})!=79): sys.exit(f'not whole: {sorted(have)}, {len(A)} and {len(P)} cells: no reading')
ok=lambda x:'holds' if x else 'FAILS'
W=lambda p:re.search('Female|rel_F',p) is not None
print(len({k[0] for k in A}),'people,',len(A),'cells an arm; failing',sum(not r['pass'] for r in A.values()),'->',sum(not r['pass'] for r in P.values()))
c=[k for k in A if not A[k]['pass'] and P[k]['pass']]; o=[k for k in A if A[k]['pass'] and not P[k]['pass']]
n=sum(1 for k in A if k[2]=='F3w' and 'after_throw' in k[1] and W(k[0]) and not A[k]['pass']); cl=sum(1 for k in c if k[2]=='F3w' and 'after_throw' in k[1] and W(k[0])); of=[k for k in o if k[2]=='F3w']
print('1. women\'s F3w after the throw:',cl,'of',n,'close; F3w opens',len(of),of[:4],ok((cl>=40 if len(parts)==8 else cl>=.8*n) and not of))
oo=[k for k in o if k[2]!='F3w']; per=collections.Counter(k[1:] for k in oo)
print('2. others open',len(oo),oo[:6],'close',sum(k[2]!='F3w' for k in c),ok(len(oo)<=4 and max(per.values(),default=0)<=2))
both=[]; more=[]; first=collections.defaultdict(collections.Counter)
def steps(v):
    t0=float(v[0]['t']); n=0; was=(False,False); f=None
    for r in v:
        if float(r['t'])-t0>2: break
        up=(r['how_l'] in '23',r['how_r'] in '23')
        for i in(0,1):
            if up[i] and not was[i]: n+=1; f=f or 'LR'[i]
        was=up
    return n,f
for (a,w,s),v in F.items():
    if a!='P': continue
    if any(r['how_l'] in '23' and r['how_r'] in '23' for r in v): both.append((w,s))
    x=F.get(('A',w,s)); 
    if not x: continue
    n1,f1=steps(v); n0,f0=steps(x)
    if n1>n0: more.append((w,s,n0,n1))
    first['women' if W(w) else 'men',s.split(':')[-1]][f'{f0}->{f1}']+=1
was=sum(1 for (a,w,s),v in F.items() if a=='A' and any(r['how_l'] in '23' and r['how_r'] in '23' for r in v))
print('3. both feet up at once with P',len(both),'(A',was,') ; more steps than A',len(more),more[:5],ok(not both and len(more)<=4))
print('told: the foot that goes first, A->P',{' '.join(k):dict(v) for k,v in sorted(first.items())})
print('told: both feet up at once after the stance has ended (the fight\'s end, the next weapon drawn): P',len(past['P']),'A',len(past['A']),'the same people and weapons' if past['A']==past['P'] else 'NOT the same')
