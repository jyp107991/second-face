import json,re,sys
C='/tmp/claude-0/s/249632833858/scratchpad/n4/unity/Assets/StreamingAssets/content/'
L=lambda n:json.load(open(C+n,encoding='utf-8'))
N=L('npcs.json'); N=N if isinstance(N,dict) else {x['id']:x for x in N}
D=L('dialogues.json'); D=D if isinstance(D,dict) else {x['id']:x for x in D}
cast=dict(re.findall(r'\["(npc_\w+)"\] = "(\w+)"',open(C+'../../SecondFace/Core/Npc/RbCastData.cs',encoding='utf-8').read()))
own={}
for i,n in N.items():
    d=n.get('dialogue') or n.get('dialogueId')
    if d: own.setdefault(d if isinstance(d,str) else str(d),[]).append(i)
W=re.compile(r"[^.!?\"]*\b(hair|braid\w*|bald|shaven?|cropped|ponytail|bun|curls|locs|plait\w*|spectacles|glasses|goggles|fringe|grey-haired|stubble|skin|beard\w*|moustache|dark-skinned|freckle\w*|eyebrows|eyes)\b[^.!?\"]*",re.I)
def walk(o):
    if isinstance(o,dict):
        for k,v in o.items(): yield from walk(v)
    elif isinstance(o,list):
        for v in o: yield from walk(v)
    elif isinstance(o,str) and ' ' in o: yield o
male=lambda n:(n.get('look') or {}).get('frame')=='broad'
for d,ids in own.items():
    if d not in D: continue
    for t in walk(D[d]):
        for m in W.finditer(t):
            for i in ids: print(i,'M' if male(N[i]) else 'F',N[i]['look'].get('age'),cast.get(i),'|',m[0].strip()[:170])
