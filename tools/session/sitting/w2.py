import csv,sys,collections,math
R=list(csv.DictReader(open(sys.argv[1]))); F=lambda r,k:[float(r[k+a]) for a in ('_x','_y','_z')]
for who in sys.argv[2:]:
    rs=[r for r in R if r['person']==who]; runs=[]
    for a,b in zip(rs,rs[1:]):
        if int(b['frame'])-int(a['frame'])!=1: continue
        s=max(math.dist(F(a,h),F(b,h)) for h in 'lr')
        if s>3:
            f=int(b['frame'])
            if runs and f-runs[-1][1]<=2: runs[-1][1]=f; runs[-1][2]=max(runs[-1][2],s); runs[-1][4]=b['free']
            else: runs.append([f,f,s,b['free'],b['free'],b['stage'],b['in']])
    print(who,len(rs),'frames',rs[0]['frame'],'-',rs[-1]['frame']); print('  ',[(a,b,round(m,1),x,y,st,i) for a,b,m,x,y,st,i in runs])
