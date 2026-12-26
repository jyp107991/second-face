"""read_pick13.py <folder of the jobs' artifacts> : reads pick 13's eight jobs by its rules Q0 to Q6 (rifle13.txt)"""
import glob,collections,sys,statistics
B=sys.argv[1].rstrip('/')+'/'; pre='p13_'; sub='thirteen_'
LATE={'combat:dodge:club2_block','combat:hit:rifle_head','combat:throw:rifle_out','combat:ready:rifle_thrown'}
APART={'combat:rise:unarmed','combat:ready:club2','combat:strike2:club2'}
C=collections.defaultdict(dict); raise_=collections.defaultdict(dict); jobs=[]
ok=lambda v:v[-2] in('1','True','true')
for i in range(1,9):
    fs=glob.glob(B+f'{pre}{i}/**/{sub}{i}/cells.csv',recursive=True)
    if not fs: print(f'job {i}: no cells.csv'); continue
    J=collections.defaultdict(dict); seq=[]
    for l in open(fs[0],encoding='utf-8'):
        p=l.rstrip('\n').split(',',12)
        if p[0]=='arm' or len(p)<13: continue
        if p[0]=='A' and p[2] not in seq: seq.append(p[2])
        J[p[0]][(p[1],p[2],p[3])]=p[4:]
    a,b=J['A'],J.get('A2',{})
    before={s for s in seq if s.startswith('combat:') and s not in APART and s not in LATE}; bad=[k for k in a if k[1] in before and k in b and a[k]!=b[k]]
    flips=[k for k in a if k in b and k[1] not in APART and a[k][-2]!=b[k][-2]]
    late=max([abs(float(x)-float(y)) for k in a if k in b and k[1] not in APART and k[1] not in before for x,y in zip(a[k][1:7],b[k][1:7]) if x and y] or [0])
    read=len(b)>0 and not bad and not flips
    print(f"job {i}: A {len(a)} A2 {len(b)} cells; differ before the fall {len(bad)}, pass/fail flips {len(flips)}, largest after it {late:.4f} -> {'READ' if read else 'NOT READ'}; arms {sorted((k,len(v)) for k,v in J.items())}")
    if not read: print('    states',dict(collections.Counter(k[1] for k in bad)),'flips',flips[:5]); continue
    jobs.append(i)
    for arm,d in J.items():
        for k,v in d.items():
            if k[1]=='pick5:raise' and k[2]=='rS': raise_[arm][k[0]]=float(v[5])
            if k[1].startswith('combat:') and k[1] not in APART and v[-2]!='': C[arm][k]=v
A=C['A']; print('people read',len({k[0] for k in A}),'A fails',sum(not ok(v) for v in A.values()))
R={}
for arm in C:
    if arm=='A': continue
    X=C[arm]; cl=[k for k in X if k in A and not ok(A[k]) and ok(X[k])]; op=[k for k in X if k in A and ok(A[k]) and not ok(X[k])]
    R[arm]=(cl,op); g=lambda L:dict(collections.Counter(k[2]+' '+k[1].replace('combat:','') for k in L).most_common(20))
    q=[raise_[arm][p]/raise_['A'][p] for p in raise_[arm] if raise_['A'].get(p)]
    print(f"\n== {arm}: closed {len(cl)} opened {len(op)}; raise's shoulder peak of A's: median {statistics.median(q):.3f} max {max(q):.3f}\n  closed {g(cl)}\n  opened {g(op)}")
    for k in op: print('    opened',k,X[k][1:7],X[k][-1][:120],'| A',A[k][1:7])
HARD=('C1','WG1','WG2','F1','F2','Kb','K1')
def against(x,y):
    X,Y=C[x],C[y]; cl=[k for k in X if k in Y and not ok(Y[k]) and ok(X[k])]; op=[k for k in X if k in Y and ok(Y[k]) and not ok(X[k])]
    print(f"\n{x} against {y}: closed {len(cl)} {dict(collections.Counter(k[2]+' '+k[1] for k in cl))} opened {len(op)} {dict(collections.Counter(k[2]+' '+k[1] for k in op))}")
    for k in op: print('    opened',k,X[k][1:7],'|',y,Y[k][1:7])
    return cl,op
def turn(arm):
    cl,op=R[arm]; hard=[k for k in op if k[2] in HARD]; soft=len(op)-len(hard); q=[raise_[arm][p]/raise_['A'][p] for p in raise_[arm] if raise_['A'].get(p)]
    good=len(cl)>=230 and not hard and len(cl)>=50*soft and statistics.median(q)<=1.10 and max(q)<=1.20
    print(f"Q2 {arm}: closed {len(cl)} (230) opened hard {len(hard)} others {soft}; raise median {statistics.median(q):.3f} (1.10) max {max(q):.3f} (1.20) -> {'PASS' if good else 'FAIL'}")
dodge=lambda arm:{k for k,v in C[arm].items() if k[1]=='combat:dodge:rifle_from_aim' and k[2]=='C1' and not ok(v)}
print('\njobs read',jobs)
for arm in ('PS','PSW'):
    if arm in R: print(f"Q1 {arm}: closed {len(R[arm][0])} opened {len(R[arm][1])} (S or UN closed in pick 12: compare by rifle11_12.txt; 95 % of it)")
for arm in ('PST','PSTW'):
    if arm in R: turn(arm)
for x,y in (('PSW','PS'),('PSTW','PST'),('PSTR','PST')):
    if x in C and y in C: against(x,y)
if 'PSTW' in C and 'PSTR' in C:
    t,r,w=dodge('PST'),dodge('PSTR'),dodge('PSTW'); print(f"\nQ6 the slip out of the aim, C1 failing: A {len(dodge('A'))} PST {len(t)} PSTR {len(r)} PSTW {len(w)}; r closes that w leaves: {len((t-r)&w)}")
