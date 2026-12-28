import csv,collections,math,sys
def planted(low,an,fps=60):
    n=len(low); on=[False]*n
    for i in range(n):
        a,b=max(0,i-1),min(n-1,i+1)
        sp=math.dist(an[a],an[b])/(b-a)*fps if b>a else 0
        on[i]=low[i]<.025 and sp<1
    gap=max(1,round(.025*fps)); sp=[]; i=0
    while i<n:
        if not on[i]: i+=1; continue
        j=i
        while j<n and on[j]: j+=1
        if sp and i-sp[-1][1]<=gap: sp[-1]=(sp[-1][0],j)
        else: sp.append((i,j))
        i=j
    k=[False]*n
    for a,b in sp:
        if b-a>=3:
            for i in range(a,b): k[i]=True
    return k
def edges(pl,an,low,fps=60):
    n=len(pl); e=[False]*n; end=-1; land,lift=5,3
    for i in range(n):
        if not pl[i]: continue
        off=end>=0 and any(low[j]>=.025 for j in range(end+1,i))
        if off and math.dist(an[i],an[end])>.08:
            j=i
            while j<n and j<i+land and pl[j]: e[j]=True; j+=1
            j=end
            while j>=0 and j>end-lift and pl[j]: e[j]=True; j-=1
        end=i
    return e
R=list(csv.DictReader(open(sys.argv[1])))
by=collections.defaultdict(lambda: ([],[]))
for r in R: by[r['person']][int(r['side'])].append(r)
for w,(a,b) in by.items():
    S=[]
    for side,v in enumerate((a,b)):
        low=[float(r['low_m']) for r in v]; an=[(float(r['ankle_x']),float(r['ankle_z'])) for r in v]
        p=planted(low,an); e=edges(p,an,low); h=[float(r['heel_m']) for r in v]; bb=[float(r['ball_m']) for r in v]; h0,b0=min(h),min(bb)
        for i,r in enumerate(v):
            if not p[i] or e[i]: continue
            if bb[i]<=b0+.02 and bb[i]<=h[i]+.02: S.append((float(r['ball_cms']),side,i,round(bb[i]*100,2)))
            elif h[i]<=h0+.02 and h[i]<=bb[i]+.02: S.append((float(r['heel_cms']),side,i,round(h[i]*100,2)))
    m=sum(s[0] for s in S)/len(S)
    print(f"{w:18} n {len(S)} mean {m:.2f} over {sum(s[0]>10 for s in S)}",[(f'{s[0]:.0f}',s[1],s[2],s[3]) for s in sorted(S,reverse=True)[:7]])
