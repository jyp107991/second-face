import sys,re,collections
A=sys.argv[1:]; sys.argv=['x']; sys.path.insert(0,'/tmp/claude-0/s/249632833858/scratchpad/n4/tools/unity/people'); import cast_faces as c
npcs,maps,lib=c.load('npcs.json'),c.load('maps.json'),c.library()
held=dict(re.findall(r'\["(\w+)"\] = "(\w+)"',open(c.OUT,encoding='utf-8').read())); w=collections.defaultdict(list); [w[b].append(i) for i,b in held.items()]
at=collections.defaultdict(set); size=collections.Counter(m.get('settlement') for m in maps.values())
for k,m in maps.items():
    for p in m.get('npcs') or []:
        at[p.get('def')].add(k); x=m.get('settlement')
        if x and size[x]<c.CITY: at[p.get('def')].add('town:'+x)
for e in c.load('road_encounters.json').values():
    for n in e.get('npcs') or []: at[n if isinstance(n,str) else n.get('def')].add('road:'+e['id'])
one=collections.Counter()
for b,l in w.items(): one[c.one(b)]+=len(l)
me='npc_hc_13'; bald={c.one(x) for x in c.BALD.split()}
F=[b for b in set(list(w)+[r['id'] for r in c.STORY]) if c.root(b) in bald]; print(F)
for b in sorted(F):
    for i in w.get(b,[]):
        l=(npcs.get(i) or {}).get('look') or {}; print(b,i,l.get('age'),l.get('ancestry'),(npcs.get(i) or {}).get('role'),c.SAID.get(i),sorted(map(str,at[i]))[:3])
