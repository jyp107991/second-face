# necks pick 1, rule 1 as its words have it, each edge against its OWN plane (an edge is a run of joined pieces; one that closes a side or the open front is another edge than the one round the neck): only edge points that lie on bare skin: on a triangle of the body whose three corners are skin, and at least 2 mm from any border of the bare skin (the body's own collar, hair, the mesh's end)
src=open('/tmp/claude-0/s/249632833858/scratchpad/look/throat/necks_built.py').read().split('R=collections')[0]; exec(src)
def seg(p,a,b):
    d=b-a; t=np.clip(((p[:,None]-a)*d).sum(2)/np.maximum((d*d).sum(1),1e-12),0,1); return np.linalg.norm(p[:,None]-(a+t[...,None]*d),axis=2).min(1)
R=collections.defaultdict(list)
for b in sorted(os.listdir(D)):
    if not os.path.exists(D+'/%s/%s_layers.bytes'%(b,b)): continue
    P,N,F,T,T3,j,sk=get(b); near=(P[:,1]>j['neck']-.1)&(P[:,1]<j['neck']+.2); q0=np.round(P*5000).astype(int); _,w=np.unique(q0,axis=0,return_inverse=True); w=np.asarray(w).ravel(); pos={}; [pos.setdefault(k,i) for i,k in enumerate(w)]
    c=collections.Counter()
    for t in T[sk[T].all(1)&near[T].any(1)]:
        for x,y in((0,1),(1,2),(2,0)): c[tuple(sorted((w[t[x]],w[t[y]])))]+=1
    bd=[k for k,n in c.items() if n==1]; Ea=np.array([P[pos[x]] for x,_ in bd]); Eb=np.array([P[pos[y]] for _,y in bd])
    tc=T[near[T].any(1)]; ct=P[tc].mean(1); tk=cKDTree(ct); allsk=sk[tc].all(1)
    sleeve1010.P=D2+'/%s/%s_layers.bytes'; L=sleeve1010.rd(b)[1]
    for l,th in(('gaiter',.008),('bomber',.009),('cape',.019)):
        V,W,G=L[l]; X,e=edge(V,G)
        if not len(X) or X[:,1].max()>3 or X[:,1].max()<.8: R[l].append((-1,b,0)); continue
        q=np.array([(X[x]+X[y])/2 for x,y in e]).reshape(-1,3); q=q[(q[:,1]>j['neck']-.05)&(np.hypot(q[:,0],q[:,2]-j['nz'])<.11+th)]
        if len(q): d,i=tk.query(q); q=q[allsk[i]]
        if len(q): q=q[seg(q,Ea,Eb)>th+.002]
        if len(q)<6: R[l].append((0,b,len(q))); continue
        par=list(range(len(X)))
        def of(i):
            while par[i]!=i: par[i]=par[par[i]]; i=par[i]
            return i
        keepq={tuple(np.round(p*1e5).astype(int)) for p in q}; es=[(x,y) for x,y in e if tuple(np.round((X[x]+X[y])/2*1e5).astype(int)) in keepq]
        for x,y in es: par[of(x)]=of(y)
        ch=collections.defaultdict(list)
        for x,y in es: ch[of(x)].append((X[x]+X[y])/2)
        dev=[]; big=[]
        for m in ch.values():
            m=np.array(m)
            if len(m)<4: dev+=[0.]*0; big.append(len(m)); continue
            A=np.c_[m[:,0],m[:,2],np.ones(len(m))]; s=np.linalg.lstsq(A,m[:,1],rcond=None)[0]; dev+=list(abs(A@s-m[:,1])/np.sqrt(1+s[0]**2+s[1]**2))
        R[l].append((100*np.percentile(dev,90) if dev else 0,b,(len(dev),len(ch),sum(big))))
for k,v in R.items():
    g=[x for x in v if x[0]>=0]; print(k,'read',len(g),'| fewer than 6 points on bare skin:',sum((x[2] if isinstance(x[2],int) else x[2][0])<6 for x in g),'| within 0.3:',sum(x[0]<=.3 for x in g),'| over:',[(b,round(float(x),2),n) for x,b,n in sorted(g)[::-1] if x>.3])
