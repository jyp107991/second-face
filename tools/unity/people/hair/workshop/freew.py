import sys,re,collections
sys.argv=['x']; sys.path.insert(0,'/tmp/claude-0/s/249632833858/scratchpad/n4/tools/unity/people'); import cast_faces as c
lib=c.library(); held=dict(re.findall(r'\["(\w+)"\] = "(\w+)"',open(c.OUT,encoding='utf-8').read())); n=collections.Counter(c.one(b) for i,b in held.items() if i[:4]=='npc_')
matter={r['id'] for r in c.STORY if r.get('whose')}; seen=set()
for p in lib:
    o=c.one(p['id'])
    if p['male'] or p['id'] in matter or o in seen or p['style']=='child' or (not p['story'] and o in c.TAKEN): continue
    seen.add(o)
    if n[o]<5: print(p['id'],n[o],p['people'],p['age'],p['roles'])
