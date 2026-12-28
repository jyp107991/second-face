import csv,math,glob,collections,statistics as st,sys
fr=collections.defaultdict(list)
for f in glob.glob('/tmp/claude-0/s/249632833858/scratchpad/dl/runs/T7F/*/unity/test-results/takeup7_*_frames.csv'):
    for r in csv.DictReader(open(f)):
        if r['arm']=='N': fr[r['person'][5:]].append(r)
sm=lambda x:(lambda x:x*x*(3-2*x))(min(1,max(0,x)))
V=lambda r,h:[float(r[f'{h}_{c}']) for c in 'xyz']
S={}
for p,v in fr.items():
    v.sort(key=lambda r:int(r['frame'])); i=[n for n,(a,b) in enumerate(zip(v,v[1:]),1) if a['in_hand']=='0' and b['in_hand']=='1' and b['now'].startswith('throw')][-1]
    k0=next(k for k in range(i,len(v)) if v[k]['now'].endswith('_idle')); S[p]=(v,i,k0)
# excess: when it is largest (from the draw on)
when=collections.Counter(); big=[]
for p,(v,i,k0) in S.items():
    t0=float(v[k0]['t']); w=[r for r in v[i:k0+60]]; m=max(w,key=lambda r:float(r['excess_cm'])); big.append((round(float(m['excess_cm']),1),round(float(m['t'])-t0,2),p))
    pre=max(float(r['excess_cm']) for r in v[i:k0]); S[p]+=(pre,)
big.sort(reverse=True); print('largest want to sink, cm, s from the ready:',big[:12]); print('over 1 cm:',sum(b[0]>1 for b in big),'before the ready over 0.5:',sorted(((round(S[p][3],1),p) for p in S if S[p][3]>.5),reverse=True)[:10])
def way(p,T,arc):
    v,i,k0,_=S[p]; t0=float(v[k0]['t']); p0=V(v[k0],'lh'); out=[]
    for r in v[k0:k0+60]:
        t=float(r['t'])-t0; s=sm(t/T); end=[r2 for r2 in v if float(r2['t'])>=t0+.9][0]; g=[a+b-c for a,b,c in zip(V(r,'rh'),V(end,'lh'),V(end,'rh'))]
        if not arc: q=[a+(b-a)*s for a,b in zip(p0,g)]
        else:
            a0,a1=math.atan2(p0[0],p0[2]),math.atan2(g[0],g[2]); r0,r1=math.hypot(p0[0],p0[2]),math.hypot(g[0],g[2]); d=(a1-a0+math.pi)%(2*math.pi)-math.pi
            a=a0+d*s; R=r0+(r1-r0)*s; q=[R*math.sin(a),p0[1]+(g[1]-p0[1])*s,R*math.cos(a)]
        out.append((t,q))
    return out
def fast(w): return max(math.dist(a[1],b[1])/(b[0]-a[0]) for a,b in zip(w,w[2:]))
for T in(.5,.6):
    for arc in(0,1):
        f=sorted(fast(way(p,T,arc)) for p in S); print('T',T,'arc' if arc else 'line','middle %.2f most %.2f'%(st.median(f),f[-1]))
for p in('Male_Adult_04','cap_Military_Male_03n','Construction_Male_02','Female_Adult_01','Police_Male_06'):
    v,i,k0,_=S[p]; w=way(p,.5,1); t0=float(v[k0]['t'])
    print(p,'arc / as pushed / shoulder?',[( round(t,2),[round(c,2) for c in q],[round(c,2) for c in V(v[k0+n],'lh')]) for n,(t,q) in enumerate(w) if n%4==0 and n<32])
