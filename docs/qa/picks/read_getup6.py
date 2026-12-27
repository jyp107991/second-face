"""python3 -I read_getup6.py <folder of runs>: get-up pick 6's trial read by get-up pick 3's rules 1 to 5 and 7 (docs/qa/picks/getup6.txt)"""
import json,glob,sys,csv,collections
D=sys.argv[1]; T=collections.defaultdict(dict); W=collections.defaultdict(list); ARMS=('A','VWG')
for f in sorted(glob.glob(D+'/getup6_*/**/motion_gate_getup6_*.json',recursive=True)):
    a=f[:-5].rsplit('_',1)[1]
    if a not in ARMS: continue
    for r in json.load(open(f)):
        if r.get('measure')=='C1': T[a][r['person'],r['state']]=r
for f in glob.glob(D+'/getup6_*/**/getup6_[1-4].csv',recursive=True):
    for r in csv.DictReader(open(f)): W[r['arm']].append(r)
print('falls',{a:(len(T[a]),len(W[a])) for a in ARMS},'' if all(len(T[a])==632==len(W[a]) for a in ARMS) else 'NOT A VERDICT: falls missing')
def q(v,p): v=sorted(v); return v[min(len(v)-1,int(p*len(v)))] if v else float('nan')
F=lambda r,k: float(r[k]); S={}
for a in ARMS:
    w=[r for r in W[a] if int(r['frames'])>0]; bad={k for k in T[a] if not T[a][k]['pass']}; n=max(1,len(w))
    x=dict(c1=len(bad),n=n,under=sum(F(r,'lowest_cm')<1 for r in w),deep=min((F(r,'lowest_cm') for r in w),default=0),p98=q([F(r,'fastest_ms') for r in w],.98),fast=sum(F(r,'fastest_ms')>10 for r in w),
        after=sum(F(r,'after_cm')<1 for r in w),after98=q([F(r,'after_ms') for r in w],.98),trunk=sum(F(r,'trunk_cm')<3 for r in w))
    left=[r for r in w if abs(F(r,'front_up'))<=0.45 and F(r,'right_up')>0]; x['left']=len(left); x['left_c1']=sum((r['person'],r['state']) in bad for r in left); x['left50']=q([F(r,'fastest_ms') for r in left],.5); S[a]=x
    print(a,{k:round(v,2) for k,v in x.items()},'| played',dict(collections.Counter(r['played'] for r in w)),'| lowest',dict(collections.Counter(r['lowest_at'] for r in w if F(r,'lowest_cm')<1).most_common(4)),
          '| after',dict(collections.Counter(r['after_at'] for r in w if F(r,'after_cm')<1).most_common(4)),'| limb',q([F(r,'shortest_limb') for r in w],.02),q([F(r,'longest_limb') for r in w],.98))
A=S['A']
for a in ('VWG',):
    x=S[a]; ok={1:x['c1']<=A['c1']/2,2:x['under']<=x['n']/20 and x['deep']>=-3,3:x['p98']<=A['p98']/2 and x['fast']<=A['fast']/4,4:x['after']<=x['n']/20 and x['after98']<=1.1*A['after98']}
    if False: ok[6]=x['left_c1']<=S['VWG']['left_c1'] and x['left50']<=S['VWG']['left50']
    ok[7]=x['trunk']<=x['n']/20
    print(a,{k:'holds' if v else 'FAILS' for k,v in ok.items()})
