"""python3 -I read_club4.py <folder with club4_1, club4_2>: club pick 4 by its rules (docs/qa/picks/club4.txt)."""
import json,sys,os,glob,collections
C={a:{} for a in('A','M','A2')}; groups=set()
for f in glob.glob(os.path.join(sys.argv[1],'club4_*','**','motion_gate_club4_*.json'),recursive=True):
    if f.endswith('_c1v.json'): continue
    g,a=os.path.basename(f)[:-5].split('_')[3:5]; groups.add((g,a))
    for r in json.load(open(f)): C[a][(r['person'].replace(' (player)',''),r['state'],r['measure'])]=(bool(r['pass']),r['p98'])
print('' if len(groups)==9 else f'NOT A VERDICT: {len(groups)} of 9 parts\n','people',len({k[0] for k in C['A']}),{a:sum(not v[0] for v in c.values()) for a,c in C.items()})
K=set(C['A'])&set(C['M'])&set(C['A2']); noise={k for k in K if C['A'][k][0]!=C['A2'][k][0]}; K-=noise; print('cells',len(K),'left out',len(noise))
cl=[k for k in K if not C['A'][k][0] and C['M'][k][0]]; op=[k for k in K if C['A'][k][0] and not C['M'][k][0]]; by=collections.Counter(k[1:] for k in op)
for s in('combat:ready:club2','combat:after_throw:club2'):
    was=[k for k in K if k[1]==s and k[2]=='C1' and not C['A'][k][0]]; print('1.',s,'failing in A',len(was),'closed',sum(k in cl for k in was),[(k[0],round(C['A'][k][1],2),round(C['M'][k][1],2)) for k in was])
print('2. closes',len(cl),'opens',len(op),'most in one',by.most_common(3),'holds' if len(cl)>=5*len(op) and all(n<=1 for n in by.values()) else 'FAILS')
for n,l in(('closed',cl),('opened',op)): print('  ',n,dict(collections.Counter(f'{k[2]} {k[1][7:]}' for k in l).most_common(14)))
