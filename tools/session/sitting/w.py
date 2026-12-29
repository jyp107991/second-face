import csv,sys,collections
f=sys.argv[1]; R=list(csv.DictReader(open(f))); by=collections.defaultdict(list)
for r in R: by[r['person']].append(r)
import math
F=lambda r,k:[float(r[k+a]) for a in ('_x','_y','_z')]
print(len(R),collections.Counter(r['stage'] for r in R))
out=[]
for p,rs in by.items():
    # settled: Seated and in 1 and free 0
    st=[r for r in rs if r['stage']=='Seated' and float(r['in'])>=0.999]
    for h in 'lr':
        d=[math.dist(F(r,h),F(r,'s'+h)) for r in st if float(r['free'])<0.01]
        d.sort(); out.append((p,h,len(d),d[len(d)//2] if d else -1,d[int(len(d)*.98)] if d else -1,d[-1] if d else -1))
    # steps of a wrist between frames
    big=[]
    for a,b in zip(rs,rs[1:]):
        if int(b['frame'])-int(a['frame'])!=1 or a['stage']!=b['stage']: continue
        for h in 'lr':
            s=math.dist(F(a,h),F(b,h))
            if s>3: big.append((round(s,1),b['stage'],h,int(b['frame']),b['free']))
    if big: print(p,len(big),sorted(big,reverse=True)[:3])
print('settled: wrist against where it was laid (cm): person hand n median p98 max'); 
for o in sorted(out,key=lambda o:-o[4])[:10]: print(o[0],o[1],o[2],*('%.2f'%x for x in o[3:]))
