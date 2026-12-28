"""python3 -I read_getup10.py <folders of the four parts>: get-up pick 10 read by docs/qa/picks/getup10.txt (once, all four parts)"""
import json,glob,sys,csv,collections,os
D=[a for a in sys.argv[1:] if a[:2]!='--']; ARMS=('A','P','PG'); T=collections.defaultdict(dict); W=collections.defaultdict(list); N=632
for d in D:
    for f in sorted(glob.glob(d+'/**/motion_gate_getup10_*.json',recursive=True)):
        a=os.path.basename(f)[:-5].rsplit('_',1)[1]
        if a not in ARMS: continue
        for r in json.load(open(f)):
            if isinstance(r,dict) and 'measure' in r: T[a][r['person'],r['state'].split(':')[-1],r['measure']]=r
    for f in glob.glob(d+'/**/getup10_[1-4].csv',recursive=True):
        for r in csv.DictReader(open(f)): W[r['arm']].append(r)
up=lambda k: k[1].startswith('unarmed_')
got={a:(sum(k[2]=='C1' and up(k) for k in T[a]),len(W[a]),sum(k[2]=='C1' and k[1].startswith('gather_') for k in T[a]),sum(k[2]=='C1' and k[1].startswith('lay_') for k in T[a])) for a in ARMS}
print('falls read by C1, falls watched, gatherings read, lyings read',got)
if '--counts' in sys.argv or not all(got[a][:2]==(N,N) for a in ARMS) or not all(got[a][2]==N==got[a][3] for a in ARMS[1:]): sys.exit('NOT A VERDICT: falls missing')
def q(v,p): v=sorted(v); return v[min(len(v)-1,int(p*len(v)))] if v else float('nan')
F=lambda r,k: float(r[k]); S={}
low=lambda r: min(F(r,'lowest_cm'),F(r,'gather_cm') if int(r['gather_frames']) else 9e9)
fast=lambda r: max(F(r,'fastest_ms'),F(r,'gather_ms'))
for a in ARMS:
    w=[r for r in W[a] if int(r['frames'])>0]; n=max(1,len(w)); m=collections.Counter(k[2] for k,r in T[a].items() if up(k) and not r['pass'])
    deep=sum(1 for k,r in T[a].items() if k[1].startswith('gather_') and k[2]=='C1' and r['p98']>T[a][k[0],k[1].replace('gather','lay'),'C1']['p98']+0.5)
    x=S[a]=dict(c1=m['C1'],n=n,rose=sum(bool(r['played']) for r in W[a]),under=sum(low(r)<1 for r in w),deep=min(low(r) for r in w),p98=q([fast(r) for r in w],.98),fast=sum(fast(r)>10 for r in w),
        after=sum(F(r,'after_cm')<1 for r in w),after98=q([F(r,'after_ms') for r in w],.98),trunk=sum(F(r,'trunk_cm')<3 for r in w),into=deep); S[a]['m']=m
    print(a,{k:round(v,2) for k,v in x.items() if k!='m'},'| other measures failing',{k:v for k,v in sorted(m.items()) if k!='C1'})
    print('   played',dict(collections.Counter(r['played'] for r in w)),'| short (deg) p50, p90',q([F(r,'short_deg') for r in w],.5),q([F(r,'short_deg') for r in w],.9),
          '| fastest gathering',dict(collections.Counter(r['gather_ms_at'] for r in w if F(r,'gather_ms')>10).most_common(3)),'going over',dict(collections.Counter(r['fastest_at'] for r in w if F(r,'fastest_ms')>10).most_common(3)),
          '| lowest gathering',dict(collections.Counter(r['gather_at'] for r in w if int(r['gather_frames']) and F(r,'gather_cm')<1).most_common(3)),'going over',dict(collections.Counter(r['lowest_at'] for r in w if F(r,'lowest_cm')<1).most_common(3)))
A=S['A']
for a in ARMS[1:]:
    x=S[a]; o={k for k in {*x['m'],*A['m']} if k!='C1'}
    ok={1:x['c1']<=A['c1']/2,2:x['under']<=x['n']/20 and x['deep']>=-3,3:x['p98']<=A['p98']/2 and x['fast']<=A['fast']/4,4:x['after']<=x['n']/20 and x['after98']<=1.1*A['after98'],
        6:sum(x['m'][k] for k in o)<=sum(A['m'][k] for k in o),7:x['trunk']<=x['n']/20,8:x['rose']==N,9:x['into']<=N/20}
    print(a,{k:'holds' if v else 'FAILS' for k,v in ok.items()},'(rule 5: the pictures)')
