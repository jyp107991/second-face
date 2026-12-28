"""python3 -I read_getup8.py <folders of the four parts>: get-up pick 8 read by docs/qa/picks/getup8.txt (once, all four parts)"""
import json,glob,sys,csv,collections,os
D=sys.argv[1:]; ARMS=('A','N','NV','NVG'); T=collections.defaultdict(dict); W=collections.defaultdict(list); N=632
for d in D:
    for f in sorted(glob.glob(d+'/**/motion_gate_getup8_*.json',recursive=True)):
        a=os.path.basename(f)[:-5].rsplit('_',1)[1]
        if a not in ARMS: continue
        for r in json.load(open(f)):
            if isinstance(r,dict) and 'measure' in r: T[a][r['person'],r['state'],r['measure']]=r
    for f in glob.glob(d+'/**/getup8_[1-4].csv',recursive=True):
        for r in csv.DictReader(open(f)): W[r['arm']].append(r)
got={a:(sum(k[2]=='C1' for k in T[a]),len(W[a]),len(T[a])) for a in ARMS}; print('falls read by C1, falls watched, cells',got)
if '--counts' in sys.argv or not all(got[a][0]==N==got[a][1] for a in ARMS) or len({got[a][2] for a in ARMS})>1: sys.exit('NOT A VERDICT: falls missing')
def q(v,p): v=sorted(v); return v[min(len(v)-1,int(p*len(v)))] if v else float('nan')
F=lambda r,k: float(r[k]); S={}
for a in ARMS:
    w=[r for r in W[a] if int(r['frames'])>0]; n=max(1,len(w)); m=collections.Counter(k[2] for k,r in T[a].items() if not r['pass'])
    x=S[a]=dict(c1=m['C1'],n=n,rose=sum(bool(r['played']) for r in W[a]),under=sum(F(r,'lowest_cm')<1 for r in w),deep=min(F(r,'lowest_cm') for r in w),p98=q([F(r,'fastest_ms') for r in w],.98),fast=sum(F(r,'fastest_ms')>10 for r in w),
        after=sum(F(r,'after_cm')<1 for r in w),after98=q([F(r,'after_ms') for r in w],.98),trunk=sum(F(r,'trunk_cm')<3 for r in w)); S[a]['m']=m
    print(a,{k:round(v,2) for k,v in x.items() if k!='m'},'| other measures failing',{k:v for k,v in sorted(m.items()) if k!='C1'})
    print('   played',dict(collections.Counter(r['played'] for r in w)),'| lowest',dict(collections.Counter(r['lowest_at'] for r in w if F(r,'lowest_cm')<1).most_common(4)),'| fastest',dict(collections.Counter(r['fastest_at'] for r in w if F(r,'fastest_ms')>10).most_common(4)),
          '| after',dict(collections.Counter(r['after_at'] for r in w if F(r,'after_cm')<1).most_common(4)),'| limb',q([F(r,'shortest_limb') for r in w],.02),q([F(r,'longest_limb') for r in w],.98))
A=S['A']
for a in ARMS[1:]:
    x=S[a]; o={k for k in {*x['m'],*A['m']} if k!='C1'}
    ok={1:x['c1']<=A['c1']/2,2:x['under']<=x['n']/20 and x['deep']>=-3,3:x['p98']<=A['p98']/2 and x['fast']<=A['fast']/4,4:x['after']<=x['n']/20 and x['after98']<=1.1*A['after98'],
        6:sum(x['m'][k] for k in o)<=sum(A['m'][k] for k in o) and all(x['m'][k]<=A['m'][k]+2 for k in o),7:x['trunk']<=x['n']/20,8:x['rose']==N}
    print(a,{k:'holds' if v else 'FAILS' for k,v in ok.items()},'(rule 5: the pictures)')
