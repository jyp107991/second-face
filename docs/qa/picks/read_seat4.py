"""read_seat4.py <folder with seat.csv>: seat pick 4's rules 0 to 4 (H) on the chair and the stool; NM and the ground are told. The pictures (rule 5) are judged before. Written 2026-12-27, before any run of it."""
import sys,glob,csv,collections
f=sorted(set(glob.glob(sys.argv[1]+'/**/seat.csv',recursive=True)))
if len(f)!=1: sys.exit(f'one seat.csv: {len(f)} found: no reading')
T=collections.defaultdict(dict)
for r in csv.DictReader(open(f[0])): T[r['sit'],r['arm']][r['person']]=r
n={k:len(v) for k,v in T.items()}
if any(n.get(('sit',a),0)!=25 or n.get(('sit_stool',a),0)!=54 or n.get(('sit_ground',a),0)!=79 for a in('NM','H')): sys.exit(f'not whole: {n}: no reading')
F=lambda r,k: float(r[k])
def rules(a,sits):
    q=[(s,p,r) for s in sits for p,r in T[s,a].items()]; out=[]
    was=[x for x in q if F(x[2],'deepA')>1.2]; cured=[x for x in was if F(x[2],'deep')<=1.2]; opened=[x for x in q if F(x[2],'deepA')<=1.2<F(x[2],'deep')]
    out.append(('1.',not opened and len(cured)>=.9*len(was),f'over 1.2 cm deep today {len(was)}, cured {len(cured)}, opened {len(opened)}',[(s,p,F(r,'deepA'),F(r,'deep')) for s,p,r in opened][:4]))
    h=[(F(r,'hangA'+x),F(r,'hang'+x),s,p,x) for s,p,r in q for x in 'LR']; high=[x for x in h if x[0]>1.5]; down=[x for x in high if x[1]<=1.5]; up=[x for x in h if x[0]<=1.5<x[1]]
    out.append(('2.',not up and len(down)>=.95*len(high),f'hands hanging over 1.5 cm today {len(high)} (highest {max([x[0] for x in high],default=0):.1f}), lie now {len(down)}, hang now that did not {len(up)}; over no thigh today {sum(x[0]<0 for x in h)} of {len(h)}',[x for x in high if x[1]>1.5][:4]+up[:3]))
    m=sorted((max(F(r,'levelL'),F(r,'levelR')),s,p) for s,p,r in q); far=[x for x in m if x[0]>3]
    out.append(('3.',len(far)<=.05*len(q) and m[-1][0]<=6,f'wrists further than 3 cm on the level {len(far)} of {len(q)}, furthest {m[-1][0]:.1f} cm',far[-3:]))
    j=sorted(((round(F(r,'fast')-F(r,'fastA'),2),s,p) for s,p,r in q if F(r,'fast')-F(r,'fastA')>1),reverse=True); out.append(('4.',not j,f'steps over 1 cm further in a frame than today {len(j)}',j[:4]))
    return out
q=[(s,p,r) for s in('sit','sit_stool') for p,r in T[s,'H'].items()]; deep=sorted(((F(r,'deepA'),s,p) for s,p,r in q),reverse=True); hang=sorted(((max(F(r,'hangAL'),F(r,'hangAR')),s,p) for s,p,r in q),reverse=True)
print('0. today, chair and stool: over 1.2 cm deep',sum(x[0]>1.2 for x in deep),deep[:4],'| hanging over 1.5 cm',sum(x[0]>1.5 for x in hang),hang[:4],'->','NOTHING NEEDED' if deep[0][0]<=1.2 and hang[0][0]<=1.5 else 'the rules decide')
for a in('H','NM'):
    print(a,'JUDGED' if a=='H' else 'told')
    for k,ok,what,who in rules(a,('sit','sit_stool')): print('  ',k,('HOLDS' if ok else 'FAILS') if a=='H' else ('would hold' if ok else 'would fail'),what,who)
for a in('NM','H'): print('the ground, told',a,[x[2] for x in rules(a,('sit_ground',))])
