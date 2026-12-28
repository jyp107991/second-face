"""read_edge3.py <run folder names...>: edge pick 3 (docs/qa/picks/edge3.txt), written before its runs were sent. A: motion_gate_edge2_{calm,own}<d>_<k>_A.json (edge pick 2's launches, batch 9 as it was); R: motion_gate_edge3_..._R.json."""
import glob, json, os, re, sys, collections
D='/tmp/claude-0/s/249632833858/scratchpad/dl/runs/'
C=collections.defaultdict(dict); files=collections.Counter()
for d in sys.argv[1:]:
    for f in glob.glob(D+d+'/**/motion_gate_edge[23]_*.json', recursive=True):
        m=re.search(r'motion_gate_(?:edge2_(?=\w+_A\.)|edge3_(?=\w+_R\.))(calm|own)(\d+)_(\d+)_([AR])\.json$', f)
        if not m: continue
        files[m[1]+' '+m[4]]+=1
        for r in json.load(open(f)):
            if isinstance(r,dict) and 'measure' in r: C[m[1],m[4]][(r['person'],r['state'],r['measure'])]=r
print('files',dict(files)); short=lambda k,r:(k[0],k[1],k[2],round(float(r['p98']),2))
for what in ('own','calm'):
    A,E=C[what,'A'],C[what,'R']; both=A.keys()&E.keys()
    print(f"== {what}: {len({k[0] for k in A})} and {len({k[0] for k in E})} people, {len(A)} and {len(E)} cells, {len(both)} in both")
    if not both: continue
    for name,sel in (('everyday',lambda k:not k[1].startswith('combat:')),('fights',lambda k:k[1].startswith('combat:'))):
        ks=[k for k in both if sel(k)]
        if not ks: continue
        op=sorted(k for k in ks if A[k]['pass'] and not E[k]['pass']); cl=sorted(k for k in ks if not A[k]['pass'] and E[k]['pass'])
        for c1 in (True,False):
            o=[k for k in op if (k[2]=='C1')==c1]; c=[k for k in cl if (k[2]=='C1')==c1]
            print(f" {name}, {'C1' if c1 else 'the rest'}: {len(ks)} cells; A fails {sum(not A[k]['pass'] and (k[2]=='C1')==c1 for k in ks)}, R {sum(not E[k]['pass'] and (k[2]=='C1')==c1 for k in ks)}; closed {len(c)}, opened {len(o)}")
            if o: print('   opened',[short(k,E[k]) for k in o][:16]); print('   by state',dict(collections.Counter(k[1] for k in o)))
            if c and len(c)<20: print('   closed',[short(k,A[k])+(round(float(E[k]['p98']),2),) for k in c])
    if what=='own':
        belt=sorted(k for k in both if k[0].endswith('Male_Adult_07') and k[2]=='C1' and not k[1].startswith('combat:') and not A[k]['pass'])
        print(' the belt man: A fails',len(belt),'everyday C1 cells; R fails',sum(not E[k]['pass'] for k in belt),'of them;',[(k[1],round(float(A[k]['p98']),2),round(float(E[k]['p98']),2)) for k in belt])
    d=[float(E[k]['p98'])-float(A[k]['p98']) for k in both if k[2]=='C1' and E[k].get('p98') is not None and A[k].get('p98') is not None]
    if d: print(' C1 p98, R less A: mean %.4f, from %.3f to %.3f cm; %d of %d cells moved'%(sum(d)/len(d),min(d),max(d),sum(abs(x)>1e-6 for x in d),len(d)))
