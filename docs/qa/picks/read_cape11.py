"""read_cape11.py <folder...>: cape pick 11's rules 1 to 4 (cape11.txt), once all eight parts are there"""
import json,glob,sys
R={}; ARMS=('A','C','B')
for d in sys.argv[1:]:
    for f in glob.glob(d+'/**/motion_gate_cape11_*.json',recursive=True):
        n=f.rsplit('/',1)[1][:-5].split('_')
        if len(n)!=5 or n[4] not in ARMS: continue   # motion_gate_cape11_<ten>_<arm>
        for r in json.load(open(f)):
            if isinstance(r,dict) and 'measure' in r: R[(n[4],r['person'],r['state'],r['measure'])]=r
who=sorted({k[1] for k in R}); print(len(who),'people; cells',{a:sum(k[0]==a for k in R) for a in ARMS})
if len(who)!=79 or len({sum(k[0]==a for k in R) for a in ARMS})!=1: print('NOT ALL 79 ALIKE IN ALL THREE: nothing is read'); sys.exit(1)
bad={a:{k[1:] for k,r in R.items() if k[0]==a and not r['pass']} for a in ARMS}
print('failing',{a:len(bad[a]) for a in ARMS},'; A and B differ in',len(bad['A']^bad['B']))
p98=lambda a,c:round(float(R[(a,)+c]['p98']),2)
two=[('Construction_Male_05','idle1','C1'),('Female_Adult_02','idle1','C1')]; her=('Female_Adult_07','idle1','C1')
print('1.',[(c[0],p98('A',c),p98('C',c),'max',round(float(R[('C',)+c]['max']),2)) for c in two+[her]],'HOLDS' if all(c not in bad['C'] for c in two+[her]) and R[('C',)+her]['max']<=0.5 else 'FAILS')
op=sorted(bad['C']-bad['A']-bad['B']); near=sorted((bad['C']-bad['A']-bad['B'])^(bad['C']-bad['A']))
print('2. opened',len(op),[(o,p98('A',o),p98('B',o),p98('C',o)) for o in op[:14]],'; failing in B too',len(near),near[:5],'HOLDS' if not op else 'FAILS')
out=sorted(((R[('C',p,s,'A1')]['mean']-max(R[('A',p,s,'A1')]['mean'],R[('B',p,s,'A1')]['mean']),p,s) for p in who for s in('idle0','idle1') if ('C',p,s,'A1') in R),reverse=True)
print('3. furthest out',[(round(float(x),2),p,s) for x,p,s in out[:4]],'of',len(out),'HOLDS' if len(out)>=150 and out[0][0]<=2.5 else 'FAILS')
c1=[c for c in bad['A'] if c[2]=='C1']; cl=[c for c in c1 if c not in bad['C']]
print('4. C1 failing in A',len(c1),'closed',len(cl),'left',[(c,p98('A',c),p98('C',c)) for c in sorted(set(c1)-set(cl))[:12]],'HOLDS' if c1 and 2*len(cl)>=len(c1) else 'FAILS')
