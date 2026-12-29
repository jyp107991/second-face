#!/usr/bin/env python3
# viewcheck.py <tree>: every name the tests ask of a fighter (x.Fighter.NAME, Fighter.NAME) must be declared in one of Fighter's own files; reads what is committed or on disk
import sys,re,subprocess
t=sys.argv[1]
def sh(*a): return subprocess.run(['git','-C',t,*a],capture_output=True,text=True).stdout
def text(p):
    try: return open(t+'/'+p,encoding='utf-8').read()
    except FileNotFoundError: return sh('show','HEAD:'+p)
files=[f for f in sh('ls-files','unity/Assets/SecondFace').split('\n') if f.endswith('.cs')]
own={}
want=('Fighter','ArmClearance','MotionProbe','StanceWidth','HeldTargets','FighterLegs')
src={f:text(f) for f in files if '/Game/' in f or '/Tests/PlayMode/' in f or '/Editor/' in f}
for c in want:
    d=''.join(x for x in src.values() if re.search(r'\bpartial class '+c+r'\b|\bclass '+c+r'\b',x)); own[c]=set(re.findall(r'\b([A-Z_]\w*)\b(?=\s*(?:\(|=|;|\{|,|<))',d))
base={'name','transform','gameObject','enabled','GetComponent','TryGetComponent','GetComponentInChildren','GetComponentsInChildren','isActiveAndEnabled','GetInstanceID','GetType','Equals','ToString','StartCoroutine'}
bad=0
for f,x in src.items():
    for c in want:
        for m in re.finditer(r'(?<![\w])(?:\w+\.)?'+c+r'\??\.([A-Za-z_]\w*)',x):
            n=m.group(1)
            if n in own[c] or n in base or n[0].islower(): continue
            line=x.count('\n',0,m.start())+1
            s=x.split('\n')[line-1].strip()
            if s.startswith('//') or 'cref' in s: continue
            bad+=1; print(f.split('/')[-1],line,c+'.'+n)
print(t.split('/')[-1],bad,'names not found')
