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
import json
OUT='own_P29 own_P56 own_P39 own_P49 own_P81'.split(); matter={r['id'] for r in c.STORY if r.get('whose')}
MOVE=[i for f in OUT for i in w[f]]; one=collections.Counter()
for b,l in w.items(): one[c.one(b)]+=len([i for i in l if i not in MOVE])
fam={'own_P27':'q','own_P55':'q','own_M8':'m','own_M11':'m','own_M6':'s','own_P23':'s','own_P50':'t','own_P51':'t'}
cand={}
for i in MOVE:
    n=npcs[i]; l=n.get('look') or {}; ppl=c.ALIAS.get(l.get('ancestry'),l.get('ancestry')); age=float(l.get('age') or 35); o=[]
    for p in lib:
        if not p['male'] or p['id'] in OUT or p['id'] in matter or p['style']=='child' or one[c.one(p['id'])]>=5 or (p['story'] and not c.shares(ppl,p['people'])) or (not p['story'] and c.one(p['id']) in c.TAKEN): continue
        hit=[x for b in w for x in w[b] if x!=i and x not in MOVE and at[x]&at[i] and (c.one(b)==c.one(p['id']) or fam.get(b,b)==fam.get(p['id'],p['id']))]
        if hit: continue
        kin=any(x!=i and x not in MOVE and at[x]&at[i] for b in w if c.root(b)==c.root(p['id']) for x in w[b])
        fit=n.get('role') is None or n.get('role') in p['roles']
        o.append((round(-4*c.kin(ppl,p['people'])+abs(age-p['age'])/6+(0 if fit else 2)+(3 if kin else 0)+c.unsaid(i,p['id']),1),p['id'],p['people'][:12],5-one[c.one(p['id'])],'kin' if kin else ''))
    cand[i]=sorted(o); print(held[i],i,int(age),ppl,n.get('role'),c.SAID.get(i,''),'|',' '.join('%s:%.1f:%s%s'%(b[4:] if b.startswith('own_') else b,s,q[:7],'*' if k else '') for s,b,q,r,k in cand[i][:6]))
json.dump({'cand':cand,'at':{i:sorted(map(str,at[i])) for i in MOVE},'free':{p['id']:[c.one(p['id']),5-one[c.one(p['id'])]] for p in lib}},open('men.json','w'))
