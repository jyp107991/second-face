"""read_cloth1.py <folder of the runs' folders>: cloth pick 1 against docs/qa/picks/cloth1.txt"""
import sys,json,glob,os,re,collections
D=sys.argv[1]; G={}
for f in glob.glob(os.path.join(D,'cloth_*','**','motion_gate_cloth_*.json'),recursive=True):
    m=re.search(r'motion_gate_cloth_(\d\d)_(A|C2|C0)\.json$',f)
    if not m: continue
    for r in json.load(open(f)):
        if 'measure' in r: G.setdefault(m[2],{})[(r['person'],r['state'],r['measure'])]=r
A=G['A']; print('people',{a:len({k[0] for k in v}) for a,v in G.items()},'cells',{a:len(v) for a,v in G.items()},'failing',{a:sum(not r['pass'] for r in v.values()) for a,v in G.items()})
red=[k for k in A if k[2]=='C1' and not A[k]['pass']]
for a in('C2','C0'):
    if a not in G: continue
    B=G[a]; cl=[k for k in red if k in B and B[k]['pass']]; op=[k for k in A if k in B and A[k]['pass'] and not B[k]['pass']]
    per=collections.Counter(k[1:] for k in op); share=170/213
    print(f"{a}: 1. {len(cl)} of {len(red)} C1 close: {'holds' if len(cl)>=share*len(red) else 'FAILS'}")
    print(f"    2. {len(op)} open in all, {collections.Counter(k[2] for k in op).most_common(8)}, most in one {per.most_common(3)}: {'holds' if len(op)<=6 and max(per.values(),default=0)<=2 else 'FAILS'}")
    d=sorted(((B[k]['mean']-A[k]['mean'],k[0],k[1]) for k in A if k in B and k[2]=='A1' and k[1] in('idle0','idle1')),reverse=True)
    print(f"    3. the upper arm further out at most {d[0]}: {'holds' if d[0][0]<=2.5 else 'FAILS'}; middle {d[len(d)//2][0]:.2f}")
    print('    left', collections.Counter(k[0] for k in red if k in B and not B[k]['pass']).most_common(12), 'opened',sorted(op)[:12])
