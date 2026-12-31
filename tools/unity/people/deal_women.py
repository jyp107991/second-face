"""deal_women.py <own ids with a new face,comma> <resting own ids,comma> [move=<npc ids,comma>] [write]
Deals the wearers of the resting women (and the people named by move=) over all the free faces at once, by cast_faces.py's rules: nobody twice in a place, five to a face,
and as few people of one photograph in one place as can be, above all beside somebody who matters. Exchange search, seeds 0 to 5; prints before and after; writes RbCastData.cs only with write."""
import sys,re,os,collections,random
NEW=sys.argv[1].split(','); OUT=sys.argv[2].split(','); WR='write' in sys.argv; MOVE=[a[5:] for a in sys.argv if a[:5]=='move=']; MOVE=MOVE[0].split(',') if MOVE else []; sys.argv=['x']; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); import cast_faces as c
s=open(c.OUT,encoding='utf-8').read(); held={i:b for i,b in re.findall(r'\["(\w+)"\] = "(\w+)"',s) if i[:4]=='npc_'}; npcs,maps,lib=c.load('npcs.json'),c.load('maps.json'),c.library()
at=collections.defaultdict(set); size=collections.Counter(m.get('settlement') for m in maps.values())
for k,m in maps.items():
    for p in m.get('npcs') or []:
        at[p.get('def')].add(k); x=m.get('settlement')
        if x and size[x]<c.CITY: at[p.get('def')].add('town:'+x)
for e in c.load('road_encounters.json').values():
    for n in e.get('npcs') or []: at[n if isinstance(n,str) else n.get('def')].add('road:'+e['id'])
rest={r['id'] for r in c.STORY if r.get('out') and r['id'] not in NEW}|set(OUT); matter={r['id'] for r in c.STORY if r.get('whose')}
LIB={p['id']:p for p in lib if not p['male']}
for r in c.STORY:
    if r['id'] in NEW and r['id'] not in LIB: LIB[r['id']]=dict(id=r['id'],male=False,style='',story=True,people=r['people'],age=r['age'],roles=())
# whose photograph: by the head's picture, so mixes count as people of their own
def root(f): return f if f in NEW else c.root(f)
women=set(LIB)|matter|rest
def pairs(D):
    l=[i for i in D if D[i] in women]; o=[]
    for a in range(len(l)):
        for b in range(a):
            i,j=l[a],l[b]
            if at[i]&at[j] and root(D[i])==root(D[j]): o.append((i,D[i],j,D[j],'MATTERS' if D[i] in matter or D[j] in matter else ''))
    return o
print('now: pairs of one photograph in one place',len(pairs(held)),'with one who matters',sum(1 for p in pairs(held) if p[4]))
todo=[i for i,b in held.items() if b in OUT or i in MOVE]; fixed={i:b for i,b in held.items() if i not in todo}
if not todo: sys.exit('nobody to deal')
cap=collections.Counter(c.one(b) for b in fixed.values()); C={}
for i in todo:
    n=npcs[i]; l=n.get('look') or {}; ppl=c.ALIAS.get(l.get('ancestry'),l.get('ancestry')); age=float(l.get('age') or 35); C[i]={}
    for f,p in LIB.items():
        if f in rest or f in matter or p['style']=='child' or (p['story'] and not c.shares(ppl,p['people'])) or (not p['story'] and c.one(f) in c.TAKEN): continue
        if any(at[j]&at[i] and c.one(b)==c.one(f) for j,b in fixed.items()): continue
        k=sum(6+20*(b in matter) for j,b in fixed.items() if at[j]&at[i] and root(b)==root(f))
        C[i][f]=-4*c.kin(ppl,p['people'])+abs(age-p['age'])/6+(0 if not p['roles'] or n.get('role') in p['roles'] else 2)+c.unsaid(i,f)+k
near={i:[j for j in todo if j!=i and at[i]&at[j]] for i in todo}
def cost(D):
    t=sum(C[i][D[i]] for i in todo); n=collections.Counter(c.one(D[i]) for i in todo); t+=sum(60*max(0,cap[f]+k-5) for f,k in n.items())
    for i in todo:
        for j in near[i]:
            if c.one(D[i])==c.one(D[j]): t+=40
            elif root(D[i])==root(D[j]): t+=3
    return t
best=None
for seed in range(6):
    R=random.Random(seed); D={i:min(C[i],key=C[i].get) for i in todo}; v=cost(D)
    for T in [4*(.9**q) for q in range(60)]:
        for _ in range(120):
            E=dict(D); i=R.choice(todo)
            if R.random()<.4: j=R.choice(todo); a,b=D[i],D[j]; E[i]=b if b in C[i] else a; E[j]=a if a in C[j] else b
            else: E[i]=R.choice(list(C[i]))
            w=cost(E)
            if w<v or R.random()<2.718**((v-w)/max(T,.01)): D,v=E,w
    if best is None or v<best[0]: best=(v,D)
v,D=best; allD={**fixed,**D}; P=pairs(allD); n=collections.Counter(c.one(b) for b in allD.values())
print('wearers',len(todo),'cost',round(v,1),'then: pairs of one photograph in one place',len(P),'with one who matters',sum(1 for p in P if p[4]),'over five',[f for f,k in n.items() if k>5 and any(c.one(x)==f for x in LIB)])
for i in todo: l=npcs[i].get('look') or {}; print(i,held[i],'->',D[i],round(C[i][D[i]],1),l.get('age'),l.get('ancestry'),npcs[i].get('role'),c.SAID.get(i,''))
print('pairs',[p for p in P if p[0] in D or p[2] in D or p[4]])
if WR:
    for i,b in D.items(): s,k=re.subn(r'(\["%s"\] = )"\w+"'%i,r'\1"%s"'%b,s); assert k==1
    open(c.OUT+'.tmp','w',encoding='utf-8').write(s); os.replace(c.OUT+'.tmp',c.OUT); print('written')
