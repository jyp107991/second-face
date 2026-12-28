"""read_cape10.py <folder...>: cape pick 10's rules 1 to 4 (cape10.txt), once all eight parts are there"""
import json,glob,sys,collections
R={}
for d in sys.argv[1:]:
    for f in glob.glob(d+'/**/motion_gate_cape10_*.json',recursive=True):
        n=f.rsplit('/',1)[1][:-5].split('_')
        if len(n)!=5 or n[4] not in('A','L','LX'): continue   # motion_gate_cape10_<ten>_<arm>
        for r in json.load(open(f)):
            if isinstance(r,dict) and 'measure' in r: R[(n[4],r['person'],r['state'],r['measure'])]=r
who=sorted({k[1] for k in R}); print(len(who),'people; cells',{a:sum(k[0]==a for k in R) for a in('A','L','LX')},'failing',{a:sum(k[0]==a and not r['pass'] for k,r in R.items()) for a in('A','L','LX')})
if len(who)!=79: print('NOT ALL 79: nothing is read'); sys.exit(1)
bad={a:{k[1:] for k,r in R.items() if k[0]==a and not r['pass']} for a in('A','L','LX')}
two=[('Construction_Male_05','idle1','C1'),('Female_Adult_02','idle1','C1')]; her=('Female_Adult_07','idle1','C1')
print('in A:',[(c[0],round(R[('A',)+c]['p98'],2)) for c in two+[her]])
for a in('L','LX'):
    print('==',a)
    miss=[k for k in R if k[0]=='A' and (a,)+k[1:] not in R]
    if miss: print('cells missing in',a,len(miss))
    print('1.',[(c[0],round(R[(a,)+c]['p98'],2),round(R[(a,)+c]['max'],2)) for c in two+[her]],'HOLDS' if all(c not in bad[a] for c in two+[her]) and R[(a,)+her]['max']<=0.5 else 'FAILS')
    op=sorted(bad[a]-bad['A']); print('2. opened',len(op),[(o,round(R[('A',)+o]['p98'],2),round(R[(a,)+o]['p98'],2)) for o in op[:12]],'HOLDS' if not op else 'FAILS')
    out=sorted(((R[(a,p,s,'A1')]['mean']-R[('A',p,s,'A1')]['mean'],p,s) for p in who for s in('idle0','idle1') if (a,p,s,'A1') in R and ('A',p,s,'A1') in R),reverse=True)
    print('3. furthest out',[(round(x,2),p,s) for x,p,s in out[:4]],'of',len(out),'HOLDS' if out and out[0][0]<=2.5 else 'FAILS')
    c1=[c for c in bad['A'] if c[2]=='C1' and c[0]!='Male_Adult_07']; cl=[c for c in c1 if c not in bad[a]]; print('4. C1 failing in A but his',len(c1),'closed',len(cl),'left',sorted(set(c1)-set(cl))[:10],'HOLDS' if 2*len(cl)>=len(c1) else 'FAILS')
