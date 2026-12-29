import sys,re,os,itertools
sys.argv=['',sys.argv[1],sys.argv[2]]
t,m=sys.argv[1:3]
A=open(f'{t}/unity/Assets/SecondFace/Combat/CombatSet.asset',encoding='utf-8').read()
c=[];sk={};cur=None
for l in A[A.index('\n  Clips:'):].split('\n'):
    x=re.match(r'  - (?:Name|Clip): (\S+)',l)
    if x: cur=x[1]
    x=re.match(r'\s+-? ?Skeleton: (\S+)',l)
    if x: sk.setdefault(x[1],[]).append(cur)
print({k:len(v) for k,v in sk.items()})
clips=sorted({x for v in sk.values() for x in v},key=lambda s:s.encode('utf-16-be'))
F='unity/Assets/SecondFace/Combat/Motion'; clips=[c for c in clips if os.path.exists(f'{m}/{F}/{c}.fbx')]; P=0xFFFFFFFFFFFFFFFF
def run(h,b):
    for c in b:
        if c!=13: h=((h^c)*1099511628211)&P
    return h
for name,root in(('b7',t),('main',m)):
    h=run(14695981039346656037,b'turns v11;')
    miss=[]
    for c in clips:
        h=run(h,(c+':').encode())
        for e in('.fbx','.fbx.meta','.json'):
            p=f'{root}/{F}/{c}{e}'
            if not os.path.exists(p): p=f'{m}/{F}/{c}{e}'
            if os.path.exists(p): h=run(h,open(p,'rb').read())
            else: miss.append(c+e)
        h=run(h,b';')
    tail=open(f'{t}/tools/unity/motion/standing_pools.json','rb').read()
    ks=sorted(sk)
    for r in range(1,len(ks)+1):
        for q in itertools.combinations(ks,r):
            g=h
            for k in q: g=run(g,(k+';').encode())
            g=run(run(run(g,b'pools:'),tail),b';')
            if r==len(ks): print(name,len(ks),'%016x'%g)
    print(name,'done',len(clips),miss[:3])
