import json,sys,collections,glob
def load(d):
    o={}
    for f in sorted(glob.glob(d+'/**/motion_gate_full_[0-9].json',recursive=True)):
        if f.endswith('_c1v.json'): continue
        for r in json.load(open(f)): o[(r['person'],r['state'],r['measure'])]=r
    return o
NEW=('cover','cover_up','throw_more','after_throw','lower')
def st(s):
    p=s.split(':'); return p[1] if p[0]=='combat' and len(p)>1 else 'everyday'
if __name__=='__main__':
    A,B=load(sys.argv[1]),load(sys.argv[2]); print('cells',len(A),len(B),'failing',sum(not r['pass'] for r in A.values()),sum(not r['pass'] for r in B.values()))
    old=[k for k in B if st(k[1]) not in NEW]
    print('old states failing',sum(not B[k]['pass'] for k in old),'new states failing',sum(1 for k in B if not B[k]['pass'] and st(k[1]) in NEW))
    op=collections.defaultdict(list); cl=collections.Counter()
    for k in old:
        a=A.get(k); b=B[k]
        if a is None:
            if not b['pass']: op[('NOT IN A',k[2],k[1])].append(k[0])
            continue
        if a['pass'] and not b['pass']: op[('open',k[2],k[1])].append((k[0],a['p98'],b['p98']))
        if not a['pass'] and b['pass']: cl[(k[2],st(k[1]))]+=1
    print('closed',sum(cl.values()),dict(cl.most_common())); print('opened',sum(len(v) for v in op.values()))
    for k,v in sorted(op.items(),key=lambda x:-len(x[1])): print(k,len(v),v[:5])
    print('missing in B',len([k for k in A if k not in B]))
    print('--- new states'); c=collections.defaultdict(lambda:[0,0])
    for k in B:
        if st(k[1]) in NEW and not B[k]['pass']: c[(k[1],k[2])]['emale' not in k[0]]+=1
    for k,v in sorted(c.items(),key=lambda x:-sum(x[1])): print(k,'women',v[0],'men',v[1])
