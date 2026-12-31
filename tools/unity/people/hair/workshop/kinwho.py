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
for i in 'npc_bw_s1 npc_rd_05 npc_st_n1 npc_cr_hg3 npc_md_g7'.split():
    print(i,npcs[i]['name'] if 0 else '',end=' ')
    for f in ('own_P72','own_P8','own_P9','own_P16','own_P71'):
        print(f,[(b,x) for b in w if c.root(b)==c.root(f) for x in w[b] if x!=i and at[x]&at[i]],end='; ')
    print()
print({f:(c.root(f),c.one(f)) for f in ('own_P64','own_P10','own_P72','own_P8','own_P9','own_P16','own_F5','own_F6','own_F8')})
