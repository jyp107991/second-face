"""read_seat2.py <folder with seat.csv> <N|NM: which one is judged (seat2.txt: NM if WM is in batch 6, N if not)>: seat pick 2's rules 1 to 3 on the chair and the stool; the other arm and the ground are told. The pictures (rule 4) are judged before this is run. Written 2026-12-27, before any run of it."""
import sys,glob,csv,collections
f=sorted(set(glob.glob(sys.argv[1]+'/**/seat.csv',recursive=True))); J=sys.argv[2] if len(sys.argv)>2 else None
if len(f)!=1 or J not in('N','NM'): sys.exit(f'one seat.csv and N or NM: {len(f)} found, {J}: no reading')
T=collections.defaultdict(dict)
for r in csv.DictReader(open(f[0])): T[r['sit'],r['arm']][r['person']]=r
n={k:len(v) for k,v in T.items()}; want=[(s,a) for s in('sit','sit_stool','sit_ground') for a in('N','NM')]
if any(n.get(k)!=79 for k in want): sys.exit(f'not whole: {n}: no reading')
def rules(a,sits):
    q=[(s,p,r) for s in sits for p,r in T[s,a].items()]; F=lambda r,k: float(r[k])
    was=[x for x in q if F(x[2],'deepA')>1.2]; cured=[x for x in was if F(x[2],'deep')<=1.2]; opened=[x for x in q if F(x[2],'deepA')<=1.2<F(x[2],'deep')]
    out=[]; out.append(('1.',not opened and len(cured)>=.9*len(was),f'over 1.2 cm today {len(was)}, cured {len(cured)}, opened {len(opened)}',[(s,p,F(r,'deepA'),F(r,'deep')) for s,p,r in opened][:4]))
    m=[(max(F(r,'movedL'),F(r,'movedR')),F(r,'deepA'),s,p) for s,p,r in q]; far=[x for x in m if x[0]>x[1]+2]
    out.append(('2.',len(far)<=.05*len(q) and max(x[0] for x in m)<=8,f'wrists further than 2 cm over the depth {len(far)} of {len(q)}, furthest {max(x[0] for x in m):.1f} cm',sorted(far)[-3:]))
    j=sorted(((round(F(r,'fast')-F(r,'fastA'),2),s,p) for s,p,r in q if F(r,'fast')-F(r,'fastA')>1),reverse=True); out.append(('3.',not j,f'steps over 1 cm further in a frame than today {len(j)}',j[:4]))
    return out
for a in('N','NM'):
    print(a,'JUDGED' if a==J else 'told')
    for k,ok,what,who in rules(a,('sit','sit_stool')): print('  ',k,('holds' if ok else 'FAILS') if a==J else ('would hold' if ok else 'would fail'),what,who)
for a in('N','NM'): print('the ground, told',a,[x[2] for x in rules(a,('sit_ground',))])
