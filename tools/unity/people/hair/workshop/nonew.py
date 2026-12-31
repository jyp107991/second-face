import sys,re
sys.argv=['x']; sys.path.insert(0,'/tmp/claude-0/s/249632833858/scratchpad/n4/tools/unity/people'); import cast_faces as c
npcs=c.load('npcs.json'); L={p['id']:p for p in c.library()}; held=dict(re.findall(r'\["(\w+)"\] = "(\w+)"',open(c.OUT,encoding='utf-8').read())); matter={r['id'] for r in c.STORY if r.get('whose')}
base=set(open('/tmp/claude-0/s/249632833858/scratchpad/hw/mv.txt').read().strip().split(','))
more=[i for i,b in held.items() if i[:4]=='npc_' and b in L and not L[b]['male'] and b not in matter and i in npcs and not (npcs[i].get('look') or {}).get('ancestry') and L[b]['people'] in('north_european','mediterranean') and i not in base]
print(','.join(sorted(base|set(more)))); print(len(more),file=sys.stderr)
