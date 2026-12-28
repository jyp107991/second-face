"""read_cape9.py <folder with the four parts>: who a cape does not fit (cape9.txt, rules 1 to 3)"""
import json,glob,sys,collections
R={}
for f in glob.glob(sys.argv[1]+'/**/motion_gate_cape9_*_[OC].json',recursive=True):
    for r in json.load(open(f)):
        if 'measure' in r: R[(f[-6],r['person'],r['state'],r['measure'])]=r
who=sorted({k[1] for k in R}); print(len(who),'people,',sum(k[0]=='O' for k in R),'cells without and',sum(k[0]=='C' for k in R),'with a cape; failing',sum(k[0]=='O' and not r['pass'] for k,r in R.items()),sum(k[0]=='C' and not r['pass'] for k,r in R.items()))
if len(who)!=79: print('NOT ALL 79')
L=collections.defaultdict(list)
for (a,p,st,m),r in sorted(R.items()):
    if a!='C': continue
    o=R.get(('O',p,st,m))
    if o is None: print('only with a cape:',p,st,m); continue
    if m in('C1','C2','A1','A2','A3') and not r['pass'] and o['pass']: L[p].append(f"{st} {m} {o['p98']:.2f} -> {r['p98']:.2f}")
    elif m=='C1' and 'idle' in st and r['max']>0.5>=o['max']: L[p].append(f"{st} C1 most {o['max']:.2f} -> {r['max']:.2f}")
    elif not r['pass'] and o['pass']: print('another measure opens with a cape:',p,st,m)
L.setdefault('Female_Adult_07',['by cape pick 8\'s record'])
sex=lambda p: 'f' if 'Female' in p or p.startswith('rel_FA') else 'm'
n=collections.Counter(map(sex,who)); l=collections.Counter(map(sex,L))
for p,v in sorted(L.items()): print(p,v[:3],len(v))
print('1. the list:',len(L)); print('2.',len(L),'where 26 may be'); print('3. women',l['f'],'of',n['f'],', men',l['m'],'of',n['m'],'; holds' if l['f']*2<=n['f'] and l['m']*2<=n['m'] else '; FAILS')
