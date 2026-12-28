import os,runpy,math,io,contextlib,statistics as st
with contextlib.redirect_stdout(io.StringIO()): g=runpy.run_path(os.path.join(os.path.dirname(os.path.abspath(__file__)),'takeup7_cause.py'))
S,V,sm,fast=g['S'],g['V'],g['sm'],g['fast']; ang=lambda q:math.atan2(q[0],q[2]); rad=lambda q:math.hypot(q[0],q[2])
def way(p,T,out,on,off):
    v,i,k0,_=S[p]; t0=float(v[k0]['t']); p0=V(v[k0],'lh'); r=[]; end=[q for q in v if float(q['t'])>=t0+.9][0]
    for f in v[k0:k0+60]:
        t=float(f['t'])-t0; w=sm(t/T); G=[a+b-c for a,b,c in zip(V(f,'rh'),V(end,'lh'),V(end,'rh'))]
        a0,a1=ang(p0),ang(G); d=(a1-a0+math.pi)%(2*math.pi)-math.pi; a=a0+d*w; share=min(1,abs(d)/math.radians(60)) # (a short way round needs no room)
        R=rad(p0)+(rad(G)-rad(p0))*w+out*sm(w/on)*sm((1-w)/off); r.append((t,[R*math.sin(a),p0[1]+(G[1]-p0[1])*w,R*math.cos(a)]))
    return r
need={p:[(ang(V(r,'lh')),rad(V(r,'lh'))) for r in S[p][0][S[p][2]:S[p][2]+30] if float(r['excess_cm'])>0 or not r['clear'].startswith('1')] for p in S}
def short(p,w): return min([100*(rad(min(w,key=lambda x:abs(ang(x[1])-a))[1])-r) for a,r in need[p]] or [9])
for T in(.55,.6,.65):
    for out in(0,.03,.05,.06,.07,.08):
        for on,off in((.1,.5),(.2,.5)):
            W={p:way(p,T,out,on,off) for p in S}; f=sorted((fast(W[p]),p) for p in S); s=sorted((short(p,W[p]),p) for p in S)
            print(f'T {T} out {out} on {on}: middle {st.median(x[0] for x in f):.2f} most {f[-1][0]:.2f} | inside: {sum(x[0]<0 for x in s)}, by over 1 cm {sum(x[0]<-1 for x in s)}, worst {s[0][0]:.1f} {s[0][1]}')
