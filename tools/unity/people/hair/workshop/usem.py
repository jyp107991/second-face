import sys,re,collections
sys.argv=['x']; sys.path.insert(0,'/tmp/claude-0/s/249632833858/scratchpad/n4/tools/unity/people'); import cast_faces as c
npcs=c.load('npcs.json'); lib=c.library()
held=dict(re.findall(r'\["(\w+)"\] = "(\w+)"',open(c.OUT,encoding='utf-8').read())); n=collections.Counter(b for i,b in held.items() if i[:4]=='npc_')
g=collections.defaultdict(list)
for p in lib:
    if p['male']: g[c.one(p['id'])].append(p)
for k,l in sorted(g.items()):
    if any(p['id'] in c.FULL or p['age']>=45 for p in l): print(k,sum(n[p['id']] for p in l),' '.join('%s:%d(%s %d%s)'%(p['id'],n[p['id']],p['people'][:10],p['age'],' beard' if p['id'] in c.FULL else '') for p in l))
