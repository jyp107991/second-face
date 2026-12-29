# hashed.py <tree>: paths on stdin; says which are among the motion gate's hashed inputs
import json,sys,re,os
d=json.load(open(sys.argv[1]+'/docs/qa/gates/motion_gate_inputs.json')); pats=d['people']+d['measures']
rx=[re.compile('^'+'[^/]*'.join(re.escape(x) for x in p.split('*'))+'$') for p in pats]
n=h=0
for l in sys.stdin:
    p=l.strip()
    if not p: continue
    n+=1
    if any(r.match(p) for r in rx): h+=1; print('HASHED',p)
print(n,'paths,',h,'hashed,',len(rx),'patterns')
