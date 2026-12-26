"""python3 -I read_getup1.py <folder of runs>: get-up pick 1 read by docs/qa/picks/getup1.txt"""
import json,glob,sys,csv,collections
D=sys.argv[1]; T=collections.defaultdict(dict); W=collections.defaultdict(list); parts=collections.Counter()
for f in sorted(glob.glob(D+'/getup1_*/**/motion_gate_getup1_*_[ALW].json',recursive=True)):
    a=f[-6]; parts[a]+=1
    for r in json.load(open(f)):
        if r['measure']=='C1': T[a][r['person'],r['state']]=r
for f in glob.glob(D+'/getup1_*/**/getup1_*.csv',recursive=True):
    for r in csv.DictReader(open(f)): W[r['arm']].append(r)
print('parts',dict(parts),'falls',{a:len(T[a]) for a in T},'' if all(len(T[a])==632 for a in 'ALW') else 'NOT A VERDICT: falls missing')
def q(v,p): v=sorted(v); return v[min(len(v)-1,int(p*len(v)))] if v else float('nan')
S={}
for a in 'ALW':
    bad=[k for k in T[a] if not T[a][k]['pass']]; w=[r for r in W[a] if int(r['frames'])>0]
    S[a]=(len(bad),sum(float(r['lowest_cm'])<1 for r in w),q([float(r['fastest_ms']) for r in w],.98),len(w))
    print(a,'C1 fails in',len(bad),'falls of',len({k[0] for k in bad}),'people; deepest',round(max((T[a][k]['max'] or 0) for k in T[a]),2) if T[a] else None,'cm; under the floor in',S[a][1],'of',len(w),
          '; fastest joint p50/p98/most',*(round(q([float(r['fastest_ms']) for r in w],p),2) for p in (.5,.98,1)),'m/s; shortest limb p2',round(q([float(r['shortest_limb']) for r in w],.02),3),'longest p98',round(q([float(r['longest_limb']) for r in w],.98),3))
    print('   what is lowest',dict(collections.Counter(r['lowest_at'] for r in w if float(r['lowest_cm'])<1).most_common(5)))
for a in 'LW':
    if not S[a][3] or not S['A'][3]: continue
    print(a,'1.','holds' if S[a][0]<=S['A'][0]/2 else 'FAILS','2.','holds' if S[a][1]/S[a][3]<=S['A'][1]/S['A'][3]+0.02 else 'FAILS','3.','holds' if S[a][2]<=1.1*S['A'][2] else 'FAILS')
