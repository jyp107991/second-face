import sys; sys.argv=['x']; exec(open('/tmp/claude-0/s/249632833858/scratchpad/hw/men1.py').read().split('cand={}')[0].replace("import json",""))
me='npc_c9_02'; n=npcs[me]; l=n['look']; print(l.get('age'),l.get('ancestry'),n.get('role'))
L={p['id']:p for p in lib if p['male']}
def score(i,f):
    p=L[f]; n=npcs[i]; l=n.get('look') or {}; ppl=c.ALIAS.get(l.get('ancestry'),l.get('ancestry')); age=float(l.get('age') or 35)
    if p['style']=='child' or (p['story'] and not c.shares(ppl,p['people'])): return None
    for b in w:
        for x in w[b]:
            if x not in (me,i,OTHER) and at[x]&at[i] and (c.one(b)==c.one(f) or fam.get(b,b)==fam.get(f,f) or c.root(b)==c.root(f)): return None
    return -4*c.kin(ppl,p['people'])+abs(age-p['age'])/6+(0 if n.get('role') is None or n.get('role') in p['roles'] else 2)+c.unsaid(i,f)
o=[]
for i,b in held.items():
    if i[:4]!='npc_' or b not in L or b in matter or b=='own_P78' or npcs.get(i) is None: continue
    OTHER=i; a,z=score(me,b),score(i,'own_P78')
    if a is None or z is None: continue
    old=score(i,b); o.append((round(a+z-(old if old is not None else 0),1),i,b,round(a,1),round(z,1),old))
for r in sorted(o)[:8]: print(r)
