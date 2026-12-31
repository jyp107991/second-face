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
print('md_precinct',[(i,held[i],(npcs[i].get('look') or {}).get('age'),(npcs[i].get('look') or {}).get('ancestry')) for i in at if i in held and 'md_precinct' in at[i]])
F=[b for b in w if c.root(b) in ('Male_Adult_09','Business_Male_02','Male_Adult_10')]
for b in sorted(F): print(b,[(i,(npcs.get(i,{}).get('look') or {}).get('age'),(npcs.get(i,{}).get('look') or {}).get('ancestry'),npcs.get(i,{}).get('role'),sorted(map(str,at[i]))[:3]) for i in w[b] if i in npcs])
